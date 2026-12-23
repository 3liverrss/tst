using UnityEngine;

public class GhostVisualMotion : MonoBehaviour
{
    public Transform visuals;
    public Transform reachingArm;
    public Transform restingArm;

    private Vector3 restPosition;
    private Quaternion restRotation;
    private Quaternion reachingRotation;
    private Quaternion restingRotation;
    private float elapsed;

    void Awake()
    {
        restPosition = visuals.localPosition;
        restRotation = visuals.localRotation;
        reachingRotation = reachingArm.localRotation;
        restingRotation = restingArm.localRotation;
    }

    void LateUpdate()
    {
        elapsed += Time.deltaTime;
        float phase = elapsed * 2.4f;
        visuals.localPosition = restPosition + Vector3.up * (Mathf.Sin(phase) * 0.06f);
        visuals.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(phase * 0.7f) * 1.2f, 0f, Mathf.Sin(phase * 0.55f) * 1.8f);
        reachingArm.localRotation = reachingRotation * Quaternion.Euler(Mathf.Sin(phase) * 2f, 0f, 0f);
        restingArm.localRotation = restingRotation * Quaternion.Euler(0f, 0f, Mathf.Sin(phase + 0.8f) * 2.5f);
    }

    void OnDisable()
    {
        visuals.localPosition = restPosition;
        visuals.localRotation = restRotation;
        reachingArm.localRotation = reachingRotation;
        restingArm.localRotation = restingRotation;
    }
}
