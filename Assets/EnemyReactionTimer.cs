using UnityEngine;
using UnityEngine.UI;

public class EnemyReactionTimer : MonoBehaviour
{
    public DrunkTeacher teacher;
    public HomelessEyes eyes;
    public Camera viewCamera;
    public Canvas display;
    public Image fill;

    private static readonly Color SafeColor = new Color(0.64f, 0.79f, 0.88f);
    private static readonly Color WarningColor = new Color(0.96f, 0.75f, 0.31f);
    private static readonly Color DangerColor = new Color(0.95f, 0.38f, 0.36f);

    private RectTransform fillRect;
    private Transform cameraTransform;

    void Awake()
    {
        fillRect = fill.rectTransform;
        cameraTransform = viewCamera.transform;
        display.enabled = false;
    }

    void LateUpdate()
    {
        bool active = teacher != null
            ? teacher.isActiveAndEnabled && teacher.IsReactionActive
            : eyes.isActiveAndEnabled && eyes.IsReactionActive;
        display.enabled = active;
        if (!active)
            return;

        float progress = teacher != null ? teacher.ReactionProgress : eyes.ReactionProgress;
        transform.rotation = cameraTransform.rotation;
        fillRect.anchorMax = new Vector2(progress, 1f);
        fill.color = progress > 0.5f
            ? Color.Lerp(WarningColor, SafeColor, (progress - 0.5f) * 2f)
            : Color.Lerp(DangerColor, WarningColor, progress * 2f);
    }

    void OnDisable()
    {
        display.enabled = false;
    }
}
