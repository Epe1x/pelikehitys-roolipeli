using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class PlayerController : MonoBehaviour, IDamageable
{
    [Header("Movement")]
    Vector2 lastMovement;
    Rigidbody2D rb;
    [SerializeField]
    float moveSpeed;

    [Header("Door Interaction")]
    DoorController currentDoor;
    public GameObject doorUI;

    [Header("Merchant Interaction")]
    private Merchant currentMerchant;
    private MerchantInteraction merchantInteraction;

    public Reppu playerReppu => PlayerDataManager.Instance.reppu;

    public Nuoli chosenArrow
    {
        get => PlayerDataManager.Instance.chosenArrow;
        set => PlayerDataManager.Instance.chosenArrow = value;
    }
    public Tavara chosenWeapon;
    public Transform inventoryContent;
    public GameObject inventoryItemPrefab;
    public GameObject InventoryPanel;
    Button inventoryButton;

    [Header("Shooting")]
    float lastShotTime = -100f;
    public float shootCooldown = 0.4f;
    public float fireDistance = 0.6f;
    public Transform firePoint;


    void Start()
    {
        lastMovement = Vector2.zero;
        rb = GetComponent<Rigidbody2D>();

        merchantInteraction = FindFirstObjectByType<MerchantInteraction>();
        if (merchantInteraction == null)
        {
            Debug.LogError("No MerchantInteraction found in scene!");
        }

        Button openbutton = GameObject.Find("OpenButton").GetComponent<Button>();
        openbutton.onClick.AddListener(OnOpenButton);

        Button closebutton = GameObject.Find("CloseButton").GetComponent<Button>();
        closebutton.onClick.AddListener(OnCloseButton);

        Button unlockbutton = GameObject.Find("UnlockButton").GetComponent<Button>();
        unlockbutton.onClick.AddListener(OnUnlockButton);

        Button lockbutton = GameObject.Find("LockButton").GetComponent<Button>();
        lockbutton.onClick.AddListener(OnLockButton);

        inventoryButton = GameObject.Find("InventoryButton").GetComponent<Button>();
        inventoryButton.onClick.AddListener(ToggleInventory);

        doorUI.SetActive(false);
        InventoryPanel.SetActive(false);

        UpdateInventoryUI();
    }

    void Update()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (Time.time < lastShotTime + shootCooldown)
                return;

            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            mousePos.z = 0;

            ShootArrow(mousePos);
        }
    }

    private void FixedUpdate()  
    {
        rb.MovePosition(rb.position + lastMovement * moveSpeed * Time.fixedDeltaTime);
    }

    void OnOpenButton()
    {
        if (currentDoor != null)
            currentDoor.ReceiveAction(DoorController.Toiminto.avaa);
    }

    void OnCloseButton()
    {
        if (currentDoor != null)
            currentDoor.ReceiveAction(DoorController.Toiminto.sulje);
    }

    void OnUnlockButton()
    {
        if (currentDoor != null)
            currentDoor.ReceiveAction(DoorController.Toiminto.avaalukko);
    }

    void OnLockButton()
    {
        if (currentDoor != null)
            currentDoor.ReceiveAction(DoorController.Toiminto.lukitse);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Door"))
        {
            currentDoor = other.GetComponent<DoorController>();
            doorUI.SetActive(true);
        }
        else if (other.CompareTag("Merchant"))
        {
            Merchant merchant = other.GetComponentInParent<Merchant>();
            if (merchant != null)
            {
                currentMerchant = merchant;

                if (merchantInteraction != null)
                {
                    merchantInteraction.SetCurrentMerchant(currentMerchant);
                    merchantInteraction.OpenMerchantUI();
                }
            }
        }
        else if (other.CompareTag("Item"))
        {
            Tavara item = other.GetComponent<Tavara>();

            // Lennossa olevaa nuolta ei voi poimia
            ArrowController flyingArrow = other.GetComponent<ArrowController>();
            if (flyingArrow != null && flyingArrow.IsFlying)
                return;

            if (item != null)
            {
                if (playerReppu.AddItem(item))
                {
                    Debug.Log("Picked up: " + item.itemName);

                    PlayerDataManager.Instance.KeepItem(item);

                    UpdateInventoryUI();
                }
                else
                {
                    Debug.Log("Inventory full!");
                }
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Door"))
        {
            currentDoor = null;
            doorUI.SetActive(false);
        }

        if (other.CompareTag("Merchant"))
        {
            Merchant merchant = other.GetComponentInParent<Merchant>();
            if (merchant == currentMerchant)
            {
                if (merchantInteraction != null)
                    merchantInteraction.CloseMerchantUI();

                currentMerchant = null;
            }
        }
    }

    void OnMoveAction(InputValue value)
    {
        lastMovement = value.Get<Vector2>();
    }

    public void Buy()
    {
        if (currentMerchant == null) return;

        if (currentMerchant.merchantType == MerchantType.Arrow)
        {
            merchantInteraction.BuyArrowFromDropdown();
        }
        else
        {
            merchantInteraction.BuyFoodFromDropdown();
        }
    }

    public void UseFirstItem()
    {
        if (playerReppu.GetItems().Count > 0)
        {
            Tavara item = playerReppu.GetItems()[0];
            UseItem(item);
        }
    }

    public void UseItem(Tavara item)
    {
        bool success = item.Use(this);

        if (success)
    {
        if (item is Ateria || item is Vesi)
        {
            playerReppu.RemoveItem(item);
        }

        UpdateInventoryUI();
    }
    }

    public void UpdateInventoryUI()
    {
        foreach (Transform child in inventoryContent)
        {
            Destroy(child.gameObject);
        }
        foreach(Tavara item in playerReppu.GetItems())
        {
            GameObject obj = Instantiate(inventoryItemPrefab, inventoryContent);
            InventoryItemUI ui = obj.GetComponent<InventoryItemUI>();
            ui.Setup(item, this);
        }
    }
    public void ToggleInventory()
    {
        InventoryPanel.SetActive(!InventoryPanel.activeSelf);
    }

    public void ShootArrow(Vector3 target)
    {
        Nuoli arrow = GetArrowToShoot();
        if (arrow == null)
        {
            Debug.Log("Ei nuolia! Poimi tai osta nuolia.");
            return;
        }

        lastShotTime = Time.time;

        Vector2 direction = ((Vector2)(target - transform.position)).normalized;
        if (direction == Vector2.zero)
            direction = Vector2.right;

        Vector3 spawnPosition = transform.position + (Vector3)(direction * fireDistance);
        if (firePoint != null)
        {
            firePoint.position = spawnPosition;
            firePoint.right = direction;
        }

        playerReppu.RemoveItem(arrow);
        GameObject arrowObj = arrow.gameObject;
        arrowObj.transform.SetParent(null);
        SceneManager.MoveGameObjectToScene(arrowObj, SceneManager.GetActiveScene());
        arrowObj.transform.position = spawnPosition;
        arrowObj.SetActive(true);

        arrowObj.GetComponent<ArrowController>().Launch(direction, transform);

        if (chosenArrow == arrow)
        {
            chosenArrow = FindArrow(arrow.ArrowType);
        }

        UpdateInventoryUI();
    }

    Nuoli GetArrowToShoot()
    {
        if (chosenArrow != null && playerReppu.GetItems().Contains(chosenArrow))
            return chosenArrow;

        chosenArrow = FindArrow(null);
        return chosenArrow;
    }

    Nuoli FindArrow(ArrowType? type)
    {
        foreach (Tavara item in playerReppu.GetItems())
        {
            if (item is Nuoli nuoli && (type == null || nuoli.ArrowType == type))
                return nuoli;
        }
        return null;
    }

    public void TakeDamage(int amount)
    {
        PlayerDataManager.Instance.RemoveHealth(amount);
    }

    public UnityEvent GetDeathEvent()
    {
        return PlayerDataManager.Instance.GetDeathEvent();
    }
}