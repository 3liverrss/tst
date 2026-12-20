using UnityEngine;
using UnityEngine.UI;

public class PhoneEffects : MonoBehaviour
{
    public Image flashOverlay;
    public Image photoOverlay;

    public Color flashColor = Color.white;
    public Color photoColor = Color.black;

    [Range(0f, 1f)] public float flashPeak = 1f;
    [Range(0f, 1f)] public float photoPeak = 0.85f;

    public float flashFadeTime = 0.4f;
    public float photoFadeTime = 0.2f;

    private float flashAlpha = 0f;
    private float photoAlpha = 0f;

    void OnEnable()
    {
        PhoneManager.OnFlash += HandleFlash;
        PhoneManager.OnPhoto += HandlePhoto;
    }

    void OnDisable()
    {
        PhoneManager.OnFlash -= HandleFlash;
        PhoneManager.OnPhoto -= HandlePhoto;
    }

    void Start()
    {
        Apply();
    }

    void Update()
    {
        if (flashAlpha > 0f)
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, flashPeak / Mathf.Max(0.01f, flashFadeTime) * Time.unscaledDeltaTime);

        if (photoAlpha > 0f)
            photoAlpha = Mathf.MoveTowards(photoAlpha, 0f, photoPeak / Mathf.Max(0.01f, photoFadeTime) * Time.unscaledDeltaTime);

        Apply();
    }

    void HandleFlash()
    {
        flashAlpha = flashPeak;
    }

    void HandlePhoto()
    {
        photoAlpha = photoPeak;
    }

    void Apply()
    {
        if (flashOverlay != null)
            flashOverlay.color = new Color(flashColor.r, flashColor.g, flashColor.b, flashAlpha);

        if (photoOverlay != null)
            photoOverlay.color = new Color(photoColor.r, photoColor.g, photoColor.b, photoAlpha);
    }
}