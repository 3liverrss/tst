using UnityEngine;
using UnityEngine.UI;
using TMPro;

[System.Serializable]
public class NightCallText
{
    [TextArea(2, 6)] public string[] pages;
}

public class NightCall : MonoBehaviour
{
    private static readonly string[][] defaultCalls = new string[][]
    {
        new string[]
        {
            "Hey, it's me. Listen, I don't have long. You're going to be out there until morning, so here's what you need to know.",
            "To turn around, move your mouse to the edge of the screen. Press Space to open your phone.",
            "There's a guy sitting right in front of you. Don't stare at him. Every time you look away and look back, his eyes change colour, and that tells you what to do.",
            "Black means he's asleep. Leave him alone and don't touch your phone. White means look away, fast.",
            "Red means hit the camera button on your phone. Yellow means hit the flash button. You've only got a few seconds, so don't freeze up.",
            "And it's freezing out there. When you get cold, hold space for the blanket. You can't see while it's on, so don't stay under it too long.",
            "Your battery's dying too. Turn around and look at the charger to top it up.",
            "Just make it to the morning. Good luck."
        },
        new string[]
        {
            "It's me again. You made it, good. But there's another one tonight.",
            "There's a teacher on your left and he's drunk. When he wakes up, he'll show you a maths problem with three bottles, and each one has an answer.",
            "Click the bottle with the right answer to smash it. Smash the wrong one, or take too long, and he'll get you. You've only got about ten seconds.",
            "Don't forget the first guy. He's still watching your eyes. Keep an eye on both of them, and keep warm. See you at tomorrow."
        },
        new string[]
        {
            "Okay, this is the bad one.",
            "There's something in there you can't see. Open your phone and tap the ghost button. Everyone else disappears and you'll see him, but only through the phone.",
            "He comes from the left or the right and creeps closer whenever you're not watching him.",
            "Listen for his footsteps to tell you which side he's on. Then click the alarm on that side. Not the other one. If you click the wrong one, the alarms jam for a few seconds and he gets closer.",
            "The siren will push him back if you're desperate, but the ghost view eats your battery, so don't leave it on.",
            "Don't forget the other two. Keep going."
        }
    };

    public GameObject dialoguePanel;
    public TMP_Text dialogueText;
    public Button nextButton;
    public Button skipButton;

    public NightCallText[] customCalls;

    public bool pauseGame = true;
    public float callDelay = 1f;
    public float charsPerSecond = 40f;
    public KeyCode advanceKey = KeyCode.Return;
    public KeyCode skipKey = KeyCode.Escape;

    private string[] pages;
    private int pageIndex = 0;
    private float shown = 0f;
    private float delayTimer = 0f;
    private bool callStarted = false;
    private bool callActive = false;
    private bool pausedByCall = false;

    void Start()
    {
        if (pauseGame)
            Time.timeScale = 1f;

        delayTimer = callDelay;

        if (nextButton != null)
            nextButton.onClick.AddListener(Advance);

        if (skipButton != null)
            skipButton.onClick.AddListener(EndCall);

        ShowUI(false);
    }

    void OnDisable()
    {
        Resume();
    }

    void OnDestroy()
    {
        Resume();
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

        TypeText();

        if (Input.GetKeyDown(advanceKey))
            Advance();

        if (Input.GetKeyDown(skipKey))
            EndCall();
    }

    string[] GetPages(int night)
    {
        int i = night - 1;

        if (customCalls != null && i >= 0 && i < customCalls.Length && customCalls[i] != null)
        {
            if (customCalls[i].pages != null && customCalls[i].pages.Length > 0)
                return customCalls[i].pages;
        }

        if (i >= 0 && i < defaultCalls.Length)
            return defaultCalls[i];

        return null;
    }

    void BeginCall()
    {
        callStarted = true;

        pages = GetPages(NightManager.CurrentNight);

        if (pages == null || pages.Length == 0 || dialogueText == null)
            return;

        callActive = true;
        pageIndex = 0;

        ShowPage();
        ShowUI(true);

        if (pauseGame)
        {
            Time.timeScale = 0f;
            pausedByCall = true;
        }
    }

    void ShowPage()
    {
        shown = 0f;

        dialogueText.text = pages[pageIndex];
        dialogueText.maxVisibleCharacters = charsPerSecond > 0f ? 0 : 99999;
    }

    void TypeText()
    {
        if (charsPerSecond <= 0f)
            return;

        int length = pages[pageIndex].Length;

        if (dialogueText.maxVisibleCharacters >= length)
            return;

        shown += charsPerSecond * Time.unscaledDeltaTime;
        dialogueText.maxVisibleCharacters = Mathf.Min(Mathf.FloorToInt(shown), length);
    }

    public void Advance()
    {
        if (!callActive)
            return;

        int length = pages[pageIndex].Length;

        if (dialogueText.maxVisibleCharacters < length)
        {
            shown = length;
            dialogueText.maxVisibleCharacters = length;
            return;
        }

        pageIndex++;

        if (pageIndex >= pages.Length)
            EndCall();
        else
            ShowPage();
    }

    public void EndCall()
    {
        callActive = false;

        ShowUI(false);
        Resume();
    }

    void Resume()
    {
        if (!pausedByCall)
            return;

        Time.timeScale = 1f;
        pausedByCall = false;
    }

    void ShowUI(bool show)
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(show);
    }
}