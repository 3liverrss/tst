using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;

public class NightManager : MonoBehaviour
{
    public static int CurrentNight { get; private set; } = 1;
    public static float Difficulty { get; private set; } = 1f;

    public TMP_Text clockText;
    public TMP_Text nightText;
    public GameObject winPanel;

    public float nightLengthSeconds = 360f;
    public float difficultyPerNight = 0.15f;
    public int forceNight = 0;

    public UnityEvent onNightStart;
    public UnityEvent onNightWin;

    private const string NightKey = "Night";

    private TemperatureManager temperatureManager;
    private float elapsed = 0f;
    private bool running = true;

    void Awake()
    {
        CurrentNight = forceNight > 0 ? forceNight : PlayerPrefs.GetInt(NightKey, 1);
        Difficulty = 1f + (CurrentNight - 1) * difficultyPerNight;
    }

    void Start()
    {
        temperatureManager = FindFirstObjectByType<TemperatureManager>();

        if (winPanel != null)
            winPanel.SetActive(false);

        if (nightText != null)
            nightText.text = "Night " + CurrentNight;

        UpdateClock();

        onNightStart.Invoke();
    }

    void Update()
    {
        if (!running)
            return;

        if (temperatureManager != null && temperatureManager.isFrozen)
            return;

        elapsed += Time.deltaTime;

        if (elapsed >= nightLengthSeconds)
        {
            elapsed = nightLengthSeconds;
            UpdateClock();
            WinNight();
            return;
        }

        UpdateClock();
    }

    void UpdateClock()
    {
        float fraction = nightLengthSeconds > 0f ? elapsed / nightLengthSeconds : 1f;
        int hour = Mathf.Min(6, Mathf.FloorToInt(fraction * 6f));
        int shown = hour == 0 ? 12 : hour;

        if (clockText != null)
            clockText.text = shown + " AM";
    }

    void WinNight()
    {
        running = false;

        PlayerPrefs.SetInt(NightKey, CurrentNight + 1);
        PlayerPrefs.Save();

        if (winPanel != null)
            winPanel.SetActive(true);

        Debug.Log("Survived night " + CurrentNight);

        onNightWin.Invoke();
    }

    public void StopNight()
    {
        running = false;
    }

    public void RestartScene()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void ResetProgress()
    {
        PlayerPrefs.DeleteKey(NightKey);
    }
}