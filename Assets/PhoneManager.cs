using UnityEngine;
using UnityEngine.UI;

public class PhoneManager : MonoBehaviour
{
    public static event System.Action OnFlash;
    public static event System.Action OnPhoto;
    public static event System.Action OnSiren;

    public static bool CameraViewOn { get; private set; }
    public static bool GhostViewOn { get; private set; }

    private enum ViewMode
    {
        Off,
        Camera,
        Ghost
    }

    public GameObject phoneUI;
    public RectTransform phoneBody;
    public CanvasGroup phoneBodyGroup;
    public Image batteryFill;
    public Image ghostModeIcon;
    public Slider batteryBar;
    public Button flashButton;
    public Button photoButton;
    public Button sirenButton;
    public Button cameraModeButton;
    public Button ghostModeButton;

    public RawImage cameraImage;
    public Camera phoneCamera;
    public Camera mainCamera;
    public Color ghostTint = new Color(0.6f, 0.8f, 1f, 1f);
    public string phoneOnlyLayer = "PhoneOnly";
    public string ghostOnlyLayer = "GhostOnly";
    public string homelessLayer = "Homeless";
    public GameObject[] hiddenInGhostView;
    public int renderWidth = 512;
    public int renderHeight = 288;
    public float cameraDrainRate = 0.03f;
    public float ghostDrainRate = 0.04f;

    public float batteryDrainRate = 0.01f;
    public float chargeRate = 0.05f;

    public Light flashLight;
    public float flashIntensity = 12f;
    public float flashDuration = 0.08f;
    public float flashBatteryCost = 0.02f;

    public float photoBatteryCost = 0.03f;

    public AudioSource sirenSource;
    public AudioClip sirenClip;
    public float sirenBatteryCost = 0.05f;
    public float sirenCooldown = 10f;

    public AudioSource uiSource;
    public AudioClip openClip;
    public AudioClip closeClip;
    public AudioClip flashClip;
    public AudioClip photoClip;
    public AudioClip ghostOnClip;
    public AudioClip ghostOffClip;
    public AudioClip cameraModeClip;
    public AudioClip lowBatteryClip;
    public AudioClip batteryDeadClip;
    public float lowBatteryLevel = 0.2f;

    public KeyCode toggleKey = KeyCode.Tab;
    public Transform cameraPivot;
    public Transform charger;
    public float lookThreshold = 15f;

    private float battery = 1f;
    private float sirenTimer = 0f;
    private bool phoneActive = false;
    private bool isCharging = false;
    private bool lowBatteryPlayed = false;
    private int cameraMask = -1;
    private int ghostMask = -1;
    private Color baseImageColor = Color.white;
    private ViewMode viewMode = ViewMode.Off;
    private RenderTexture phoneTexture;
    private TemperatureManager temperatureManager;
    private Vector2 phoneRestPosition;
    private Vector2 phoneHiddenPosition;
    private Color ghostIconRestColor;
    private float phoneReveal;

    void Awake()
    {
        phoneRestPosition = phoneBody.anchoredPosition;
        phoneHiddenPosition = phoneRestPosition - Vector2.up * (phoneRestPosition.y + phoneBody.rect.height * 0.5f + 24f);
        phoneBody.anchoredPosition = phoneHiddenPosition;
        phoneBodyGroup.alpha = 0f;
        ghostIconRestColor = ghostModeIcon.color;
    }

    void Start()
    {
        temperatureManager = FindFirstObjectByType<TemperatureManager>();

        CameraViewOn = false;
        GhostViewOn = false;

        if (flashButton != null)
            flashButton.onClick.AddListener(TriggerFlash);

        if (photoButton != null)
            photoButton.onClick.AddListener(TriggerPhoto);

        if (sirenButton != null)
            sirenButton.onClick.AddListener(TriggerSiren);

        if (cameraModeButton != null)
            cameraModeButton.onClick.AddListener(ToggleCameraView);

        if (ghostModeButton != null)
            ghostModeButton.onClick.AddListener(ToggleGhostView);

        SetupPhoneCamera();

        UpdateBatteryUI();
        SetPhoneActive(false);

        if (flashLight != null)
            flashLight.intensity = 0f;
    }

    void OnDestroy()
    {
        if (phoneTexture != null)
            phoneTexture.Release();
    }

    void PlayUI(AudioClip clip)
    {
        if (clip == null)
            return;

        AudioSource source = uiSource != null ? uiSource : sirenSource;

        if (source != null)
            source.PlayOneShot(clip);
    }

    int LayerBit(string layerName)
    {
        int layer = LayerMask.NameToLayer(layerName);

        if (layer < 0)
        {
            Debug.LogWarning("Layer '" + layerName + "' does not exist. Add it in Tags and Layers.");
            return 0;
        }

        return 1 << layer;
    }

    void SetupPhoneCamera()
    {
        if (phoneCamera != null)
        {
            phoneCamera.gameObject.tag = "Untagged";

            AudioListener listener = phoneCamera.GetComponent<AudioListener>();

            if (listener != null)
                listener.enabled = false;
        }

        if (mainCamera == null)
            mainCamera = Camera.main;

        int phoneBit = LayerBit(phoneOnlyLayer);
        int ghostBit = LayerBit(ghostOnlyLayer);
        int homelessBit = LayerBit(homelessLayer);

        if (mainCamera != null)
            mainCamera.cullingMask &= ~(phoneBit | ghostBit);

        cameraMask = ~ghostBit;
        ghostMask = ~(homelessBit | phoneBit);

        ApplyHomelessLayer();

        if (phoneCamera != null)
        {
            phoneTexture = new RenderTexture(renderWidth, renderHeight, 16);
            phoneCamera.targetTexture = phoneTexture;
            phoneCamera.cullingMask = cameraMask;
            phoneCamera.enabled = false;

            if (cameraImage != null)
                cameraImage.texture = phoneTexture;
        }

        if (cameraImage != null)
        {
            baseImageColor = cameraImage.color;
            cameraImage.gameObject.SetActive(false);
        }
    }

    void ApplyHomelessLayer()
    {
        int layer = LayerMask.NameToLayer(homelessLayer);

        if (layer < 0 || hiddenInGhostView == null)
            return;

        foreach (GameObject target in hiddenInGhostView)
        {
            if (target == null)
                continue;

            foreach (Transform t in target.GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }
    }

    void Update()
    {
        if (temperatureManager != null && temperatureManager.isFrozen)
        {
            SetPhoneActive(false);
            UpdatePhoneReveal();

            if (flashLight != null)
                flashLight.intensity = 0f;

            return;
        }

        if (sirenTimer > 0f)
            sirenTimer -= Time.deltaTime;

        HandleToggle();
        CheckIfLookingAtCharger();
        HandleBattery();
        UpdateButtons();
        UpdatePhoneReveal();
    }

    void HandleToggle()
    {
        if (Input.GetKeyDown(toggleKey) && battery > 0)
            SetPhoneActive(!phoneActive);
    }

    void SetPhoneActive(bool on)
    {
        bool changed = phoneActive != on;

        phoneActive = on;
        phoneUI.SetActive(on || phoneReveal > 0f);
        phoneBodyGroup.interactable = on;
        phoneBodyGroup.blocksRaycasts = on;

        if (!on)
            SetViewMode(ViewMode.Off);

        if (changed)
            PlayUI(on ? openClip : closeClip);
    }

    void SetViewMode(ViewMode mode)
    {
        if (!phoneActive)
            mode = ViewMode.Off;

        viewMode = mode;

        CameraViewOn = mode == ViewMode.Camera;
        GhostViewOn = mode == ViewMode.Ghost;
        ghostModeIcon.color = GhostViewOn ? new Color(0.42f, 1f, 0.72f) : ghostIconRestColor;

        if (phoneCamera != null)
        {
            phoneCamera.enabled = mode != ViewMode.Off;
            phoneCamera.cullingMask = mode == ViewMode.Ghost ? ghostMask : cameraMask;
        }

        if (cameraImage != null)
        {
            cameraImage.gameObject.SetActive(mode != ViewMode.Off);
            cameraImage.color = mode == ViewMode.Ghost ? ghostTint : baseImageColor;
        }
    }

    public void ToggleCameraView()
    {
        if (!phoneActive || battery <= 0f)
            return;

        SetViewMode(viewMode == ViewMode.Camera ? ViewMode.Off : ViewMode.Camera);

        PlayUI(cameraModeClip);
    }

    public void ToggleGhostView()
    {
        if (!phoneActive || battery <= 0f)
            return;

        bool turningOn = viewMode != ViewMode.Ghost;

        SetViewMode(turningOn ? ViewMode.Ghost : ViewMode.Off);

        PlayUI(turningOn ? ghostOnClip : ghostOffClip);
    }

    void CheckIfLookingAtCharger()
    {
        if (cameraPivot == null || charger == null) return;

        Vector3 dirToCharger = (charger.position - cameraPivot.position).normalized;
        float angle = Vector3.Angle(cameraPivot.forward, dirToCharger);
        isCharging = angle < lookThreshold;
    }

    void HandleBattery()
    {
        if (!isCharging)
        {
            if (phoneActive)
                battery -= batteryDrainRate * Time.deltaTime;

            if (viewMode == ViewMode.Camera)
                battery -= cameraDrainRate * Time.deltaTime;
            else if (viewMode == ViewMode.Ghost)
                battery -= ghostDrainRate * Time.deltaTime;
        }
        else
        {
            battery += chargeRate * Time.deltaTime;
        }

        battery = Mathf.Clamp01(battery);
        UpdateBatteryUI();

        if (battery <= lowBatteryLevel && battery > 0f && !lowBatteryPlayed)
        {
            lowBatteryPlayed = true;
            PlayUI(lowBatteryClip);
        }
        else if (battery > lowBatteryLevel + 0.05f)
        {
            lowBatteryPlayed = false;
        }

        if (battery <= 0 && phoneActive)
        {
            SetPhoneActive(false);
            PlayUI(batteryDeadClip);
        }
    }

    void UpdateButtons()
    {
        bool hasBattery = battery > 0f;

        if (flashButton != null)
            flashButton.interactable = hasBattery;

        if (photoButton != null)
            photoButton.interactable = hasBattery;

        if (cameraModeButton != null)
            cameraModeButton.interactable = hasBattery;

        if (ghostModeButton != null)
            ghostModeButton.interactable = hasBattery;

        if (sirenButton != null)
            sirenButton.interactable = hasBattery && sirenTimer <= 0f;
    }

    public void TriggerFlash()
    {
        if (!phoneActive || battery <= 0f)
            return;

        if (flashLight != null)
        {
            flashLight.intensity = flashIntensity;
            CancelInvoke(nameof(ResetFlash));
            Invoke(nameof(ResetFlash), flashDuration);
        }

        UseBattery(flashBatteryCost);

        PlayUI(flashClip);

        OnFlash?.Invoke();
    }

    public void TriggerPhoto()
    {
        if (!phoneActive || battery <= 0f)
            return;

        UseBattery(photoBatteryCost);

        PlayUI(photoClip);

        OnPhoto?.Invoke();
    }

    public void TriggerSiren()
    {
        if (!phoneActive || battery <= 0f || sirenTimer > 0f)
            return;

        if (sirenSource != null && sirenClip != null)
            sirenSource.PlayOneShot(sirenClip);

        sirenTimer = sirenCooldown;
        UseBattery(sirenBatteryCost);

        OnSiren?.Invoke();
    }

    void UseBattery(float amount)
    {
        battery -= amount;
        battery = Mathf.Clamp01(battery);
        UpdateBatteryUI();
    }

    void ResetFlash()
    {
        if (flashLight != null)
            flashLight.intensity = 0f;
    }

    void UpdateBatteryUI()
    {
        if (batteryBar != null)
            batteryBar.value = battery;

        Color color = battery > 0.5f
            ? new Color(0.38f, 0.85f, 0.61f)
            : battery > 0.2f ? new Color(0.96f, 0.75f, 0.31f) : new Color(0.95f, 0.38f, 0.36f);
        float brightness = isCharging ? 0.88f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f) : 1f;
        batteryFill.color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1f);
    }

    void UpdatePhoneReveal()
    {
        float target = phoneActive ? 1f : 0f;
        if (phoneReveal == target)
            return;

        phoneReveal = Mathf.MoveTowards(phoneReveal, target, Time.unscaledDeltaTime / 0.22f);
        float reveal = Mathf.SmoothStep(0f, 1f, phoneReveal);
        phoneBody.anchoredPosition = Vector2.Lerp(phoneHiddenPosition, phoneRestPosition, reveal);
        phoneBodyGroup.alpha = reveal;
        if (phoneReveal == 0f)
            phoneUI.SetActive(false);
    }
}
