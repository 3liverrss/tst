using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public enum NightState
{
    Running,
    Won,
    Lost
}

public class NightGameManager : MonoBehaviour
{
    private static bool skipMenuOnLoad = false;

    [Min(1f)] public float nightDuration = 180f;
    public int forceNight = 0;
    public string menuScenePath = "Assets/Scenes/Menu.unity";
    public GameObject startPanel;
    public UnityEngine.UI.Button startButton;
    public GameObject nightHUD;
    public TMP_Text timerText;
    public GameObject resultPanel;
    public TMP_Text resultTitle;
    public TMP_Text resultDescription;
    public UnityEngine.UI.Button restartButton;
    public Behaviour[] gameplayBehaviours;
    public GameObject[] gameplayUI;

    public NightState State { get; private set; } = NightState.Running;
    public bool NightStarted { get; private set; }

    private float elapsedTime;
    private int displayedSeconds = -1;
    private bool loadingScene;
    private bool[] behaviourWasEnabled;
    private bool[] uiWasActive;

    void Awake()
    {
        NightManager.Load(forceNight);
    }

    void Start()
    {
        resultPanel.SetActive(false);
        RememberGameplayState();
        UpdateTimer();

        if (startPanel != null && !skipMenuOnLoad)
        {
            ShowMenu();
            return;
        }

        skipMenuOnLoad = false;
        BeginNight();
    }

    void Update()
    {
        if (State != NightState.Running)
        {
            if (Input.GetKeyDown(KeyCode.R))
                Restart();
            return;
        }

        if (!NightStarted)
            return;

        elapsedTime += Time.deltaTime;
        UpdateTimer();

        if (elapsedTime >= nightDuration)
            FinishNight(NightState.Won, "NIGHT SURVIVED", "You made it to morning.");
    }

    public void StartNight()
    {
        if (NightStarted || State != NightState.Running)
            return;

        BeginNight();
    }

    public void LoseToEyes()
    {
        FinishNight(NightState.Lost, "YOU WERE CAUGHT", "The watcher caught you before dawn.");
    }

    public void LoseToTeacher()
    {
        FinishNight(NightState.Lost, "YOU WERE CAUGHT", "The teacher caught you before dawn.");
    }

    public void LoseToGhost()
    {
        FinishNight(NightState.Lost, "YOU WERE CAUGHT", "The ghost caught you before dawn.");
    }

    public void LoseToCold()
    {
        FinishNight(NightState.Lost, "YOU FROZE", "You could not stay warm until morning.");
    }

    public void Restart()
    {
        if (loadingScene)
            return;

        loadingScene = true;
        skipMenuOnLoad = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    public void ReturnToMenu()
    {
        if (loadingScene)
            return;

        loadingScene = true;

        if (startPanel != null)
        {
            skipMenuOnLoad = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().path);
        }
        else
        {
            SceneManager.LoadScene(menuScenePath);
        }
    }

    private void RememberGameplayState()
    {
        behaviourWasEnabled = new bool[gameplayBehaviours.Length];
        uiWasActive = new bool[gameplayUI.Length];

        for (int i = 0; i < gameplayBehaviours.Length; i++)
            behaviourWasEnabled[i] = gameplayBehaviours[i] != null && gameplayBehaviours[i].enabled;

        for (int i = 0; i < gameplayUI.Length; i++)
            uiWasActive[i] = gameplayUI[i] != null && gameplayUI[i].activeSelf;
    }

    private void SetGameplay(bool on)
    {
        for (int i = 0; i < gameplayBehaviours.Length; i++)
        {
            if (gameplayBehaviours[i] != null)
                gameplayBehaviours[i].enabled = on && behaviourWasEnabled[i];
        }

        for (int i = 0; i < gameplayUI.Length; i++)
        {
            if (gameplayUI[i] != null)
                gameplayUI[i].SetActive(on && uiWasActive[i]);
        }
    }

    private void ShowMenu()
    {
        NightStarted = false;

        SetGameplay(false);
        nightHUD.SetActive(false);
        startPanel.SetActive(true);

        if (startButton != null)
        {
            startButton.onClick.RemoveListener(StartNight);
            startButton.onClick.AddListener(StartNight);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }
    }

    private void BeginNight()
    {
        NightStarted = true;

        if (startPanel != null)
            startPanel.SetActive(false);

        SetGameplay(true);
        nightHUD.SetActive(true);
        UpdateTimer();
    }

    private void UpdateTimer()
    {
        int seconds = Mathf.CeilToInt(Mathf.Max(0f, nightDuration - elapsedTime));
        if (seconds == displayedSeconds)
            return;

        displayedSeconds = seconds;
        timerText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    private void FinishNight(NightState state, string title, string description)
    {
        if (State != NightState.Running || !NightStarted)
            return;

        State = state;

        if (state == NightState.Won)
        {
            Debug.Log("Night " + NightManager.CurrentNight + " survived");
            NightManager.CompleteNight();
        }

        foreach (Behaviour behaviour in gameplayBehaviours)
        {
            if (behaviour != null)
                behaviour.enabled = false;
        }

        foreach (GameObject root in gameplayUI)
        {
            if (root != null)
                root.SetActive(false);
        }

        nightHUD.SetActive(false);
        resultTitle.text = title;
        resultTitle.color = state == NightState.Won
            ? new Color(0.85f, 0.91f, 0.74f)
            : new Color(0.95f, 0.65f, 0.60f);
        resultDescription.text = description;
        resultPanel.SetActive(true);
        restartButton.GetComponentInChildren<TMP_Text>().text = state == NightState.Won ? "NEXT NIGHT" : "TRY AGAIN";
        EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }
}