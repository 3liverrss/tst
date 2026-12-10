using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class NightCall : MonoBehaviour
{
    public AudioSource callSource;
    public AudioClip[] nightCalls;
    [TextArea(2, 6)] public string[] nightSubtitles;

    public TMP_Text subtitleText;
    public Button muteButton;

    public float callDelay = 3f;
    public float defaultDuration = 8f;

    private TemperatureManager temperatureManager;
    private float delayTimer = 0f;
    private float callTimer = 0f;
    private bool callStarted = false;
    private bool callActive = false;

    void Start()
    {
        temperatureManager = FindFirstObjectByType<TemperatureManager>();

        delayTimer = callDelay;

        if (muteButton != null)
            muteButton.onClick.AddListener(MuteCall);

        ShowCallUI(false);
    }

    void Update()
    {
        if (!callStarted)
        {
            delayTimer -= Time.deltaTime;

            if (delayTimer <= 0f)
                BeginCall();

            return;
        }

        if (!callActive)
            return;

        if (temperatureManager != null && temperatureManager.isFrozen)
        {
            MuteCall();
            return;
        }

        callTimer -= Time.deltaTime;

        if (callTimer <= 0f)
            EndCall();
    }

    void BeginCall()
    {
        callStarted = true;

        int i = NightManager.CurrentNight - 1;

        AudioClip clip = null;
        string subtitle = "";

        if (nightCalls != null && i >= 0 && i < nightCalls.Length)
            clip = nightCalls[i];

        if (nightSubtitles != null && i >= 0 && i < nightSubtitles.Length)
            subtitle = nightSubtitles[i];

        if (clip == null && string.IsNullOrEmpty(subtitle))
            return;

        callActive = true;
        callTimer = clip != null ? clip.length : defaultDuration;

        if (clip != null && callSource != null)
        {
            callSource.clip = clip;
            callSource.Play();
        }

        if (subtitleText != null)
            subtitleText.text = subtitle;

        ShowCallUI(true);
    }

    public void MuteCall()
    {
        if (callSource != null)
            callSource.Stop();

        EndCall();
    }

    void EndCall()
    {
        callActive = false;
        ShowCallUI(false);
    }

    void ShowCallUI(bool show)
    {
        if (subtitleText != null)
            subtitleText.gameObject.SetActive(show);

        if (muteButton != null)
            muteButton.gameObject.SetActive(show);
    }
}