using UnityEngine;

public class PanelReveal : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform content;

    private Vector2 restPosition;
    private Vector3 restScale;
    private float elapsed;

    void Awake()
    {
        restPosition = content.anchoredPosition;
        restScale = content.localScale;
    }

    void OnEnable()
    {
        elapsed = 0f;
        group.alpha = 0f;
        content.anchoredPosition = restPosition - Vector2.up * 18f;
        content.localScale = restScale * 0.98f;
    }

    void Update()
    {
        if (elapsed >= 0.25f)
            return;

        elapsed += Time.unscaledDeltaTime;
        float reveal = Mathf.SmoothStep(0f, 1f, elapsed / 0.25f);
        group.alpha = reveal;
        content.anchoredPosition = restPosition - Vector2.up * (18f * (1f - reveal));
        content.localScale = restScale * Mathf.Lerp(0.98f, 1f, reveal);
    }

    void OnDisable()
    {
        group.alpha = 1f;
        content.anchoredPosition = restPosition;
        content.localScale = restScale;
    }
}
