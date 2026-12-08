using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

public class TemperatureManager : MonoBehaviour
{
    public Image coldOverlay;
    public Image blanketOverlay;
    public Image warmthFill;
    public TMP_Text warmthText;
    public TMP_Text blanketHint;
    public CanvasGroup blanketDetails;

    public KeyCode blanketKey = KeyCode.S;
    public float delayBeforeCold = 20f;
    public float freezeTime = 90f;
    public float warmRate = 0.3f;
    [Min(0.01f)] public float blanketRaiseTime = 0.65f;
    [Min(0.01f)] public float blanketLowerTime = 0.4f;
    public Color blanketColor = new Color(0.16f, 0.27f, 0.44f, 1f);

    public bool isFrozen = false;
    public UnityEvent onFrozen = new UnityEvent();

    public bool IsBlanketRaised { get { return blanketProgress > 0f; } }
    public bool IsViewBlocked { get { return blanketProgress >= 0.5f; } }

    private float temperature = 1f;
    private float blanketProgress;
    private float timePassed;
    private int displayedWarmth = -1;
    private RectTransform blanketRect;
    private RectTransform blanketParent;

    void Start()
    {
        coldOverlay.gameObject.SetActive(true);

        Color coldColor = coldOverlay.color;
        coldColor.a = 0f;
        coldOverlay.color = coldColor;

        blanketRect = blanketOverlay.rectTransform;
        blanketParent = (RectTransform)blanketRect.parent;
        blanketOverlay.gameObject.SetActive(true);
        if (blanketHint != null)
            blanketHint.text = "HOLD S TO WARM UP";
        UpdateBlanketVisual();
        UpdateWarmthUI();
    }

    void Update()
    {
        if (isFrozen)
            return;

        timePassed += Time.deltaTime;

        bool blanketOn = Input.GetKey(blanketKey);
        float animationTime = blanketOn ? blanketRaiseTime : blanketLowerTime;
        blanketProgress = Mathf.MoveTowards(blanketProgress, blanketOn ? 1f : 0f, Time.deltaTime / animationTime);
        UpdateBlanketVisual();

        if (blanketProgress >= 1f)
            temperature += warmRate * Time.deltaTime;
        else if (timePassed > delayBeforeCold)
            temperature -= Time.deltaTime / freezeTime;

        temperature = Mathf.Clamp01(temperature);

        Color coldColor = coldOverlay.color;
        coldColor.a = Mathf.SmoothStep(0f, 0.75f, Mathf.InverseLerp(0.65f, 0f, temperature));
        coldOverlay.color = coldColor;
        UpdateWarmthUI();

        if (temperature <= 0f)
            FreezePlayer();
    }

    private void UpdateBlanketVisual()
    {
        float coverage = Mathf.SmoothStep(0f, 1f, blanketProgress);
        float darkness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.65f, 1f, coverage));
        blanketRect.anchoredPosition = new Vector2(0f, blanketParent.rect.height * (1f - coverage));
        blanketRect.localRotation = Quaternion.Euler(0f, 0f, -1.2f * Mathf.Sin(coverage * Mathf.PI));
        blanketOverlay.color = Color.Lerp(blanketColor, Color.black, darkness);

        if (blanketDetails != null)
            blanketDetails.alpha = 1f - darkness;
    }

    private void UpdateWarmthUI()
    {
        if (warmthFill != null)
            warmthFill.rectTransform.anchorMax = new Vector2(temperature, 1f);

        int percent = Mathf.CeilToInt(temperature * 100f);
        if (warmthText != null && percent != displayedWarmth)
        {
            displayedWarmth = percent;
            warmthText.text = "WARMTH  " + percent + "%";
        }
    }

    void FreezePlayer()
    {
        isFrozen = true;

        Color coldColor = coldOverlay.color;
        coldColor.a = 1f;
        coldOverlay.color = coldColor;

        blanketOverlay.color = new Color(0f, 0f, 0f, 0f);
        onFrozen.Invoke();
    }
}
