using UnityEngine;

[RequireComponent(typeof(ParticleSystem))]
public class SnowManager : MonoBehaviour
{
    [Header("Налаштування снігу")]
    [Range(0f, 300f)]
    public float intensity = 60f;
    public Vector2 sizeRange = new Vector2(0.1f, 0.25f);

    [Header("Вітер та коливання")]
    public Vector3 windDirection = new Vector3(1f, 0f, 0.5f);
    [Range(0f, 15f)]
    public float windStrength = 1.5f;
    [Range(0f, 3f)]
    public float swayStrength = 0.5f;

    [Header("Плавність зміни")]
    public float transitionSpeed = 2f;

    private ParticleSystem ps;
    private ParticleSystem.MainModule mainModule;
    private ParticleSystem.EmissionModule emissionModule;
    private ParticleSystem.VelocityOverLifetimeModule velocityModule;
    private ParticleSystem.NoiseModule noiseModule;

    private float targetIntensity;
    private float targetWindStrength;
    private float targetSwayStrength;

    void Awake()
    {
        ps = GetComponent<ParticleSystem>();
        mainModule = ps.main;
        emissionModule = ps.emission;
        velocityModule = ps.velocityOverLifetime;
        noiseModule = ps.noise;

        velocityModule.enabled = true;
        noiseModule.enabled = true;

        targetIntensity = intensity;
        targetWindStrength = windStrength;
        targetSwayStrength = swayStrength;
    }

    void Update()
    {
        intensity = Mathf.Lerp(intensity, targetIntensity, Time.deltaTime * transitionSpeed);
        windStrength = Mathf.Lerp(windStrength, targetWindStrength, Time.deltaTime * transitionSpeed);
        swayStrength = Mathf.Lerp(swayStrength, targetSwayStrength, Time.deltaTime * transitionSpeed);

        ApplySettings();
    }

    private void ApplySettings()
    {
        emissionModule.rateOverTime = intensity;
        mainModule.startSize = new ParticleSystem.MinMaxCurve(sizeRange.x, sizeRange.y);

        Vector3 wind = windDirection.normalized * windStrength;
        velocityModule.x = wind.x;
        velocityModule.y = wind.y;
        velocityModule.z = wind.z;

        noiseModule.strength = swayStrength;
    }

    void OnValidate()
    {
        if (ps == null) ps = GetComponent<ParticleSystem>();
        mainModule = ps.main;
        emissionModule = ps.emission;
        velocityModule = ps.velocityOverLifetime;
        noiseModule = ps.noise;

        targetIntensity = intensity;
        targetWindStrength = windStrength;
        targetSwayStrength = swayStrength;

        ApplySettings();
    }

    public void SetCalmSnow()
    {
        targetIntensity = 40f;
        targetWindStrength = 0.5f;
        targetSwayStrength = 0.4f;
    }

    public void SetBlizzard()
    {
        targetIntensity = 250f;
        targetWindStrength = 8.0f;
        targetSwayStrength = 1.8f;
    }

    public void StopSnow()
    {
        targetIntensity = 0f;
    }
}