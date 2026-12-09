using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using TMPro;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class PlayerDataManager : MonoBehaviour, IDamageable
{
    public static PlayerDataManager Instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance !=this)
        {
            Instance.experienceText = experienceText;
            Instance.coinText = coinText;
            Instance.hitpointText = hitpointText;
            Instance.UpdateUI();

            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        startExperience = experience;
        startMoney = money;
        startHealth = health;
    }

    private int startExperience;
    private int startMoney;
    private int startHealth;

    public Reppu reppu = new Reppu();
    [HideInInspector]
    public Nuoli chosenArrow;
    [HideInInspector]
    public Weapon equippedWeapon;   // Valittu ase säilyy kentästä toiseen

    public void KeepItem(Tavara item)
    {
        item.gameObject.SetActive(false);
        item.transform.SetParent(transform);
    }

    public void ResetPlayer()
    {
        experience = startExperience;
        money = startMoney;
        health = startHealth;

        ClearInventory();
        UpdateUI();
    }

    private void ClearInventory()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            GameObject child = transform.GetChild(i).gameObject;
            child.transform.SetParent(null);
            Destroy(child);
        }
        reppu = new Reppu();
        chosenArrow = null;
        equippedWeapon = null;
    }

    [Header("Save Game")]
    [Tooltip("Kaikki tavaraprefabit, jotta tallennetut tavarat voidaan luoda uudelleen ladattaessa")]
    public List<GameObject> itemPrefabs = new List<GameObject>();
    public string saveFileName = "savegame.json";
    public string SaveFilePath => Path.Combine(Application.persistentDataPath, saveFileName);
    public bool HasSaveFile => File.Exists(SaveFilePath);
    public bool SaveData()
    {
        SaveGameData data = new SaveGameData();
        data.playerName = playerName;
        data.experience = experience;
        data.money = money;
        data.health = health;
        data.sceneName = SceneManager.GetActiveScene().name;
        data.saveTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            data.positionX = player.transform.position.x;
            data.positionY = player.transform.position.y;
        }

        List<Tavara> items = reppu.GetItems();
        foreach (Tavara item in items)
        {
            data.items.Add(item.itemName);
        }
        data.chosenArrowIndex = chosenArrow != null ? items.IndexOf(chosenArrow) : -1;
        data.equippedWeaponIndex = equippedWeapon != null ? items.IndexOf(equippedWeapon) : -1;

        try
        {
            File.WriteAllText(SaveFilePath, JsonUtility.ToJson(data, true));
            Debug.Log("[PlayerDataManager] Peli tallennettu: " + SaveFilePath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[PlayerDataManager] Tallennus epäonnistui: " + e.Message);
            return false;
        }
    }

    public bool LoadData()
    {
        if (!HasSaveFile)
        {
            Debug.Log("[PlayerDataManager] Tallennusta ei löytynyt: " + SaveFilePath);
            return false;
        }

        SaveGameData data;
        try
        {
            data = JsonUtility.FromJson<SaveGameData>(File.ReadAllText(SaveFilePath));
        }
        catch (Exception e)
        {
            Debug.LogError("[PlayerDataManager] Tallennuksen lukeminen epäonnistui: " + e.Message);
            return false;
        }

        if (data == null || !Application.CanStreamedLevelBeLoaded(data.sceneName))
        {
            Debug.LogError("[PlayerDataManager] Tallennus on viallinen tai kenttää ei löydy");
            return false;
        }

        playerName = data.playerName;
        experience = data.experience;
        money = data.money;
        health = data.health;

        ClearInventory();
        foreach (string itemName in data.items)
        {
            GameObject prefab = FindItemPrefab(itemName);
            if (prefab == null)
            {
                Debug.LogWarning("[PlayerDataManager] Tavaralle '" + itemName + "' ei löydy prefabia (itemPrefabs-lista)");
                continue;
            }

            Tavara item = Instantiate(prefab).GetComponent<Tavara>();
            if (reppu.AddItem(item))
                KeepItem(item);
            else
                Destroy(item.gameObject);
        }

        List<Tavara> items = reppu.GetItems();
        if (data.chosenArrowIndex >= 0 && data.chosenArrowIndex < items.Count)
        {
            chosenArrow = items[data.chosenArrowIndex] as Nuoli;
        }
        if (data.equippedWeaponIndex >= 0 && data.equippedWeaponIndex < items.Count)
        {
            equippedWeapon = items[data.equippedWeaponIndex] as Weapon;
        }

        UpdateUI();
        Debug.Log("[PlayerDataManager] Ladataan tallennus (" + data.saveTime + "), kenttä " + data.sceneName);

        StartCoroutine(LoadLevelRoutine(data.sceneName, new Vector2(data.positionX, data.positionY)));
        return true;
    }

    private GameObject FindItemPrefab(string itemName)
    {
        foreach (GameObject prefab in itemPrefabs)
        {
            if (prefab == null) continue;
            Tavara tavara = prefab.GetComponent<Tavara>();
            if (tavara != null && tavara.itemName == itemName)
                return prefab;
        }
        return null;
    }

    private IEnumerator LoadLevelRoutine(string sceneName, Vector2 position)
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ChangeState(GameManager.GameState.Playing);
        }
        yield return null;

        AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
        while (!loading.isDone)
        {
            yield return null;
        }

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            if (rb != null) rb.position = position;
            player.transform.position = position;
            player.UpdateInventoryUI();
        }
        Debug.Log("[PlayerDataManager] Tallennus ladattu");
    }

    [Header("Player Values")]
    public string playerName = "Pelaaja";
    public int experience = 0;
    public int money = 0;
    public int health = 100;

    [Header("UI Elements")]
    public TMP_Text experienceText;
    public TMP_Text coinText;
    public TMP_Text hitpointText;

    void Start()
    {
        if (Instance != this) return;
        UpdateUI();
    }

    public void AddExperience(int amount)
    {
        experience += Mathf.Max(0, amount);
        UpdateUI();
    }

    public void AddHealth(int amount)
    {
        health += Mathf.Max(0, amount);
        UpdateUI();
    }

    public int RemoveHealth(int damageAmount)
    {
        bool wasAlive = health > 0;
        health -= Mathf.Max(0, damageAmount);
        health = Mathf.Max(0, health);

        UpdateUI();

        if (wasAlive && health <= 0)
            deathEvent.Invoke();

        return health;
    }

    public int AddCoins(int coinAmount)
    {
        money += Mathf.Max(0, coinAmount);
        UpdateUI();
        return money;
    }

    public bool TakeCoins(int coinAmount)
    {
        if (money < coinAmount)
            return false;

        money -= coinAmount;
        UpdateUI();
        return true;
    }

    public void TakeDamage(int amount)
    {
        RemoveHealth(amount);
    }

    private UnityEvent deathEvent = new UnityEvent();

    public UnityEvent GetDeathEvent()
    {
        return deathEvent;
    }

    void UpdateUI()
    {
        if (experienceText != null)
            experienceText.text = "XP: " + experience;

        if (coinText != null)
            coinText.text = "Coins: " + money;

        if (hitpointText != null)
            hitpointText.text = "HP: " + health;
    }

    void OnGUI()
    {
        int x = 10;
        int y = 200;
        int w = 150;
        int h = 30;

        if (GUI.Button(new Rect(x, y, w, h), "Add XP"))
            AddExperience(10);

        if (GUI.Button(new Rect(x, y += 35, w, h), "Take damage"))
            RemoveHealth(10);

        if (GUI.Button(new Rect(x, y += 35, w, h), "Heal"))
            AddHealth(10);

        if (GUI.Button(new Rect(x, y += 35, w, h), "Add coins"))
            AddCoins(5);

        if (GUI.Button(new Rect(x, y += 35, w, h), "Spend coins"))
            TakeCoins(5);
    }

    void Update()
    {
        
    }
}

// Tallennustiedoston sisältö. JsonUtility muuttaa tämän JSON-tekstiksi ja takaisin.
[Serializable]
public class SaveGameData
{
    public string playerName;
    public int experience;
    public int money;
    public int health;

    public string sceneName;      // Missä kentässä pelaaja on
    public float positionX;       // Missä kohdassa kenttää
    public float positionY;

    public List<string> items = new List<string>();   // Repun tavarat (itemName)
    public int chosenArrowIndex = -1;
    public int equippedWeaponIndex = -1;   // Valittu ase (indeksi repussa)

    public string saveTime;
}
