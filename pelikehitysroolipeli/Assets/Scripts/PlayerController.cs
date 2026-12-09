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
    PlayerWeaponManager weaponManager;

    [Header("Audio")]
    [Tooltip("Pelaajan oma äänilähde jatkuville äänille (kävely)")]
    public AudioSource footstepSource;
    public Transform inventoryContent;
    public GameObject inventoryItemPrefab;
    public GameObject InventoryPanel;
    Button inventoryButton;



    void Start()
    {
        lastMovement = Vector2.zero;
        rb = GetComponent<Rigidbody2D>();
        weaponManager = GetComponent<PlayerWeaponManager>();
        if (footstepSource == null) footstepSource = GetComponent<AudioSource>();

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

            Vector3 mousePos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            mousePos.z = 0;

            // Hyökkäys hoidetaan valitulla aseella
            if (weaponManager != null)
            {
                weaponManager.Attack(mousePos);
            }
        }
    }

    private void FixedUpdate()  
    {
        rb.MovePosition(rb.position + lastMovement * moveSpeed * Time.fixedDeltaTime);

        // Kävelyääni soi kun pelaaja liikkuu
        if (AudioManager.Instance != null && footstepSource != null)
        {
            if (lastMovement.sqrMagnitude > 0.01f) AudioManager.Instance.PlayLoop(SoundEffect.Footsteps, footstepSource);
            else if (footstepSource.isPlaying) AudioManager.Instance.StopLoop(footstepSource);
        }
    }

    private void OnDisable()
    {
        if (AudioManager.Instance != null && footstepSource != null) AudioManager.Instance.StopLoop(footstepSource);
    }

    // Pelaaja törmää seinään (tai muuhun kiinteään esteeseen, joka ei ole vihollinen)
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (lastMovement.sqrMagnitude < 0.01f) return;
        if (collision.collider.GetComponentInParent<IDamageable>() != null) return;
        if (collision.collider.CompareTag("Item")) return;

        AudioManager.Play(SoundEffect.PlayerHitWall);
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
                    AudioManager.Play(SoundEffect.MerchantFound);
                }
            }
        }
        else if (other.CompareTag("Item"))
        {
            Tavara item = other.GetComponent<Tavara>();

            // Lennossa olevaa nuolta ei voi poimia
            ProjectileController flyingArrow = other.GetComponent<ProjectileController>();
            if (flyingArrow != null && flyingArrow.IsFlying)
                return;

            if (item != null)
            {
                if (playerReppu.AddItem(item))
                {
                    Debug.Log("Picked up: " + item.itemName);
                    AudioManager.Play(SoundEffect.ItemPickup);

                    PlayerDataManager.Instance.KeepItem(item);

                    // Ensimmäinen löydetty ase otetaan heti käyttöön
                    if (item is Weapon weapon && weaponManager != null && weaponManager.CurrentWeapon == null)
                    {
                        weaponManager.SetWeapon(weapon);
                    }

                    UpdateInventoryUI();
                }
                else
                {
                    Debug.Log("Inventory full!");
                    AudioManager.Play(SoundEffect.InvalidAction);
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

    /// <summary>
    /// Ottaa repusta nuolen ammuttavaksi: nuoli poistetaan repusta, tuodaan kenttään
    /// annettuun kohtaan ja aktivoidaan. Palauttaa null jos nuolia ei ole.
    /// </summary>
    public Nuoli TakeArrow(Vector3 position)
    {
        Nuoli arrow = GetArrowToShoot();
        if (arrow == null)
        {
            return null;
        }

        playerReppu.RemoveItem(arrow);
        GameObject arrowObj = arrow.gameObject;
        arrowObj.transform.SetParent(null);
        SceneManager.MoveGameObjectToScene(arrowObj, SceneManager.GetActiveScene());
        arrowObj.transform.position = position;
        arrowObj.SetActive(true);

        // Valitaan automaattisesti seuraava samanlainen nuoli
        if (chosenArrow == arrow)
        {
            chosenArrow = FindArrow(arrow.ArrowType);
        }

        UpdateInventoryUI();
        return arrow;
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
        AudioManager.Play(SoundEffect.PlayerHurt);
        PlayerDataManager.Instance.RemoveHealth(amount);
    }

    public UnityEvent GetDeathEvent()
    {
        return PlayerDataManager.Instance.GetDeathEvent();
    }
}