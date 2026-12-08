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
    [Min(1f)] public float nightDuration = 180f;
    public GameObject nightHUD;
    public TMP_Text timerText;
    public GameObject resultPanel;
    public TMP_Text resultTitle;
    public TMP_Text resultDescription;
    public UnityEngine.UI.Button restartButton;
    public Behaviour[] gameplayBehaviours;
    public GameObject[] gameplayUI;

    public NightState State { get; private set; } = NightState.Running;

    private float elapsedTime;
    private int displayedSeconds = -1;
    private bool loadingScene;

    void Start()
    {
        resultPanel.SetActive(false);
        nightHUD.SetActive(true);
        UpdateTimer();
    }

    void Update()
    {
        if (State != NightState.Running)
        {
            if (Input.GetKeyDown(KeyCode.R))
                Restart();
            return;
        }

        elapsedTime += Time.deltaTime;
        UpdateTimer();

        if (elapsedTime >= nightDuration)
            FinishNight(NightState.Won, "NIGHT SURVIVED", "You made it to morning.");
    }

    public void LoseToEyes()
    {
        FinishNight(NightState.Lost, "YOU WERE CAUGHT", "The watcher caught you before dawn.");
    }

    public void LoseToTeacher()
    {
        FinishNight(NightState.Lost, "YOU WERE CAUGHT", "The teacher caught you before dawn.");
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
        SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }

    public void ReturnToMenu()
    {
        if (loadingScene)
            return;

        loadingScene = true;
        SceneManager.LoadScene("Assets/Scenes/Menu.unity");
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
        // The first outcome wins when several threats resolve during the same frame.
        if (State != NightState.Running)
            return;

        State = state;
        foreach (Behaviour behaviour in gameplayBehaviours)
            behaviour.enabled = false;
        foreach (GameObject root in gameplayUI)
            root.SetActive(false);

        nightHUD.SetActive(false);
        resultTitle.text = title;
        resultTitle.color = state == NightState.Won
            ? new Color(0.85f, 0.91f, 0.74f)
            : new Color(0.95f, 0.65f, 0.60f);
        resultDescription.text = description;
        resultPanel.SetActive(true);
        restartButton.GetComponentInChildren<TMP_Text>().text = state == NightState.Won ? "PLAY AGAIN" : "TRY AGAIN";
        EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }
}
