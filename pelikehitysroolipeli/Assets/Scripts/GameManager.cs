using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // Pelin tilat
    public enum GameState
    {
        MainMenu,  
        Playing, 
        Paused,
        Victory    
    }

    [Header("Game State")]
    [SerializeField]
    private GameState currentState = GameState.MainMenu;
    public GameState CurrentState => currentState;

    [Tooltip("Missä tilassa peli alkaa kun Play-nappia painetaan")]
    public GameState startState = GameState.MainMenu;

    [Tooltip("Näytä tilan vaihto -testinapit (OnGUI)")]
    public bool showDebugButtons = true;

    [Header("Levels")]
    public string levelNamePrefix = "Level_";
    public int firstLevelNumber = 1;

    private VictoryScreen victoryScreen;
    private MainMenuScreen mainMenuScreen;
    private PauseScreen pauseScreen;
    private bool restarting = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.activeSceneChanged += OnActiveSceneChanged;
    }

    private void Start()
    {
        if (Instance != this) return;

        ConnectLevelEvents();

        currentState = startState;
        Debug.Log("[GameManager] Pelin tila alussa: " + currentState);
        ApplyState(currentState);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.activeSceneChanged -= OnActiveSceneChanged;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }

    private void Update()
    {
        // Esc vaihtaa pelin ja tauon välillä
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (currentState == GameState.Playing)
                ChangeState(GameState.Paused);
            else if (currentState == GameState.Paused)
                ChangeState(GameState.Playing);
        }
    }

    // ---------------- Tilan hallinta ----------------

    public void ChangeState(GameState newState)
    {
        if (newState == currentState) return;

        GameState oldState = currentState;
        currentState = newState;
        Debug.Log($"[GameManager] Pelin tila vaihtui: {oldState} -> {newState}");

        ApplyState(newState);
    }

    private void ApplyState(GameState state)
    {
        switch (state)
        {
            case GameState.MainMenu:
                SetGameRunning(false);
                HidePauseScreen();
                ShowMainMenu();
                break;

            case GameState.Playing:
                HideMainMenu();
                HidePauseScreen();
                SetGameRunning(true);
                break;

            case GameState.Paused:
                SetGameRunning(false);
                HideMainMenu();
                ShowPauseScreen();
                break;

            case GameState.Victory:
                SetGameRunning(false);
                HideMainMenu();
                HidePauseScreen();
                break;
        }
    }

    private void SetGameRunning(bool running)
    {
        Time.timeScale = running ? 1f : 0f;

        // Tauolla musiikki hiljenee ja ääniefektit pysähtyvät
        if (AudioManager.Instance != null) AudioManager.Instance.SetPaused(!running);
        else AudioListener.pause = !running;

        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            player.enabled = running;
        }
    }

    private void ShowMainMenu()
    {
        if (mainMenuScreen != null) return;
        // Valikko on GameManagerin lapsi, joten se säilyy kentän vaihtuessa
        bool hasSave = PlayerDataManager.Instance != null && PlayerDataManager.Instance.HasSaveFile;
        mainMenuScreen = MainMenuScreen.Create(transform, RestartGame, hasSave ? LoadGame : null, QuitGame);
    }

    private void HideMainMenu()
    {
        if (mainMenuScreen != null)
        {
            Destroy(mainMenuScreen.gameObject);
            mainMenuScreen = null;
        }
    }

    private void ShowPauseScreen()
    {
        if (pauseScreen != null) return;
        pauseScreen = PauseScreen.Create(transform,
            () => ChangeState(GameState.Playing),
            SaveGame,
            LoadGame,
            () => ChangeState(GameState.MainMenu));
    }

    public void SaveGame()
    {
        bool saved = PlayerDataManager.Instance != null && PlayerDataManager.Instance.SaveData();
        string message = saved ? "Peli tallennettu" : "Tallennus epäonnistui";
        AudioManager.Play(saved ? SoundEffect.GameSaved : SoundEffect.InvalidAction);
        if (pauseScreen != null) pauseScreen.SetMessage(message);
        else Toast.Show(message);
    }

    public void LoadGame()
    {
        bool loading = PlayerDataManager.Instance != null && PlayerDataManager.Instance.LoadData();
        if (!loading)
        {
            string message = "Tallennusta ei löytynyt";
            AudioManager.Play(SoundEffect.InvalidAction);
            if (pauseScreen != null) pauseScreen.SetMessage(message);
            else Toast.Show(message);
        }
    }

    private void HidePauseScreen()
    {
        if (pauseScreen != null)
        {
            Destroy(pauseScreen.gameObject);
            pauseScreen = null;
        }
    }

    public void QuitGame()
    {
        Debug.Log("[GameManager] Lopetetaan peli");
#if UNITY_EDITOR 
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }


    private void OnGUI()
    {
        if (!showDebugButtons) return;

        const int width = 170;
        const int height = 30;
        int x = Screen.width - width - 10;
        int y = 10;

        GUI.Box(new Rect(x - 5, y - 5, width + 10, height * 4 + 25), "");
        GUI.Label(new Rect(x, y, width, height), "Tila: " + currentState);

        if (GUI.Button(new Rect(x, y += height, width, height), "MainMenu"))
            ChangeState(GameState.MainMenu);

        if (GUI.Button(new Rect(x, y += height + 2, width, height), "Playing"))
            ChangeState(GameState.Playing);

        if (GUI.Button(new Rect(x, y += height + 2, width, height), "Paused"))
            ChangeState(GameState.Paused);
    }

    private void OnActiveSceneChanged(Scene oldScene, Scene newScene)
    {
        ConnectLevelEvents();
        ApplyState(currentState);
    }

    private void ConnectLevelEvents()
    {
        foreach (LevelExit exit in FindObjectsByType<LevelExit>(FindObjectsSortMode.None))
        {
            exit.onPlayerEntered.RemoveListener(GoToNextLevel);
            exit.onPlayerEntered.AddListener(GoToNextLevel);
        }

        foreach (VictoryGoal goal in FindObjectsByType<VictoryGoal>(FindObjectsSortMode.None))
        {
            goal.onPlayerEntered.RemoveListener(ShowVictoryScreen);
            goal.onPlayerEntered.AddListener(ShowVictoryScreen);
        }
    }

    public void GoToNextLevel()
    {
        Scene current = SceneManager.GetActiveScene();
        string[] nameparts = current.name.Split("_");

        int levelNumber = 0;
        if (nameparts.Length < 2 || !int.TryParse(nameparts[1], out levelNumber))
        {
            Debug.LogError($"Kentän nimestä '{current.name}' ei voi lukea numeroa. Nimeä kenttä muotoon {levelNamePrefix}1");
            return;
        }

        string nextSceneName = $"{levelNamePrefix}{levelNumber + 1}";

        if (!Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError($"Kenttää '{nextSceneName}' ei löydy. Onko se lisätty Scene List -listaan (File > Build Profiles)?");
            return;
        }

        SceneManager.LoadScene(nextSceneName);
    }

    public void ShowVictoryScreen()
    {
        if (victoryScreen != null) return;

        ChangeState(GameState.Victory);
        victoryScreen = VictoryScreen.Create(RestartGame);

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopMusic();
            AudioManager.Instance.PlaySound(SoundEffect.Victory);
        }
    }

    public void RestartGame()
    {
        if (restarting) return;
        restarting = true;

        Debug.Log("[GameManager] Uusi peli: aloitetaan");
        StartCoroutine(RestartRoutine());
    }

    private IEnumerator RestartRoutine()
    {
        ChangeState(GameState.Playing);
        yield return null;

        Debug.Log("[GameManager] Uusi peli: nollataan pelaajan tiedot");
        if (PlayerDataManager.Instance != null)
        {
            PlayerDataManager.Instance.ResetPlayer();
        }

        string firstLevel = $"{levelNamePrefix}{firstLevelNumber}";
        Debug.Log("[GameManager] Uusi peli: ladataan " + firstLevel);
        AsyncOperation loading = SceneManager.LoadSceneAsync(firstLevel);
        if (loading == null)
        {
            Debug.LogError($"Kenttää '{firstLevel}' ei voitu ladata. Onko se Scene List -listassa?");
            restarting = false;
            yield break;
        }

        while (!loading.isDone)
        {
            yield return null;
        }

        restarting = false;
        Debug.Log("[GameManager] Uusi peli: " + firstLevel + " ladattu");
    }
}
