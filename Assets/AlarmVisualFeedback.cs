using UnityEngine;

public class AlarmVisualFeedback : MonoBehaviour
{
    public Transform pushButton;
    public Renderer indicator;

    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private Vector3 restPosition;
    private MaterialPropertyBlock properties;
    private Color restColor;
    private Color restEmission;
    private float elapsed = 1f;

    void Awake()
    {
        restPosition = pushButton.localPosition;
        restColor = indicator.sharedMaterial.GetColor(BaseColor);
        restEmission = indicator.sharedMaterial.GetColor(EmissionColor);
        properties = new MaterialPropertyBlock();
    }

    public void Play()
    {
        elapsed = 0f;
    }

    void Update()
    {
        if (elapsed >= 0.45f)
            return;

        elapsed += Time.unscaledDeltaTime;
        float press = Mathf.Sin(Mathf.Clamp01(elapsed / 0.22f) * Mathf.PI);
        pushButton.localPosition = restPosition - Vector3.forward * (press * 0.055f);
        float flash = 1f - Mathf.SmoothStep(0f, 1f, elapsed / 0.45f);
        properties.SetColor(BaseColor, Color.Lerp(restColor, new Color(0.42f, 1f, 0.66f), flash));
        properties.SetColor(EmissionColor, Color.Lerp(restEmission, new Color(0.30f, 1.2f, 0.50f), flash));
        indicator.SetPropertyBlock(properties);
    }

    void OnDisable()
    {
        pushButton.localPosition = restPosition;
        indicator.SetPropertyBlock(null);
        elapsed = 1f;
    }
}
