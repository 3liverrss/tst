using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[System.Serializable]
public class GhostSide
{
    public Transform[] path;
    public GameObject alarmObject;
}

public class PhoneCreeper : MonoBehaviour
{
    private enum State
    {
        Dormant,
        Approaching,
        Final
    }

    public Camera playerCamera;
    public Transform cameraPivot;
    public GhostSide[] sides;
    public string ghostLayerName = "GhostOnly";

    public float lookAngle = 30f;
    public float firstAppearMin = 15f;
    public float firstAppearMax = 30f;
    public float moveIntervalMin = 6f;
    public float moveIntervalMax = 12f;
    public float finalStandTime = 8f;
    public float cooldownMin = 20f;
    public float cooldownMax = 45f;
    public int sirenPushBack = 2;
    public float maxClickDistance = 50f;

    public int wrongAlarmSteps = 1;
    public float wrongAlarmPenalty = 3f;
    public float alarmLockoutTime = 4f;
    public bool wrongAlarmCatches = false;

    public AudioSource sfxSource;
    public AudioClip appearClip;
    public AudioClip disappearClip;
    public AudioClip stepClip;
    public AudioClip alarmClip;
    public AudioClip wrongAlarmClip;
    public AudioClip lockedClip;
    public float minStepVolume = 0.2f;

    public UnityEvent onSolved;
    public UnityEvent onWrongAlarm;
    public UnityEvent onCaught;

    private TemperatureManager temperatureManager;
    private Renderer[] renderers;
    private State state = State.Dormant;
    private int currentSide = -1;
    private int lastSide = -1;
    private int index = 0;
    private float waitTimer = 0f;
    private float moveTimer = 0f;
    private float finalTimer = 0f;
    private float lockTimer = 0f;
    private bool caught = false;

    void OnEnable()
    {
        PhoneManager.OnSiren += HandleSiren;
    }

    void OnDisable()
    {
        PhoneManager.OnSiren -= HandleSiren;
    }

    void Start()
    {
        temperatureManager = FindFirstObjectByType<TemperatureManager>();

        if (playerCamera == null)
            playerCamera = Camera.main;

        renderers = GetComponentsInChildren<Renderer>(true);

        SetupLayerAndColliders();

        if (sides == null || sides.Length == 0)
        {
            Debug.LogWarning(gameObject.name + " needs at least 1 side");
            enabled = false;
            return;
        }

        SetVisible(false);

        waitTimer = Random.Range(firstAppearMin, firstAppearMax);
    }

    void Update()
    {
        if (caught)
            return;

        if (temperatureManager != null && temperatureManager.isFrozen)
            return;

        if (lockTimer > 0f)
            lockTimer -= Time.deltaTime;

        if (state == State.Dormant)
        {
            waitTimer -= Time.deltaTime;

            if (waitTimer <= 0f)
                Appear();

            return;
        }

        if (state == State.Approaching)
        {
            if (!IsWatched())
            {
                moveTimer -= Time.deltaTime;

                if (moveTimer <= 0f)
                    Advance();
            }
        }
        else
        {
            finalTimer -= Time.deltaTime;

            if (finalTimer <= 0f)
            {
                Catch("alarm was not used in time");
                return;
            }
        }

        if (Input.GetMouseButtonDown(0))
            HandleClick();
    }

    void Appear()
    {
        int next;
        int tries = 0;

        do
        {
            next = Random.Range(0, sides.Length);
            tries++;
        }
        while (next == lastSide && sides.Length > 1 && tries < 20);

        Transform[] path = sides[next].path;

        if (path == null || path.Length == 0)
        {
            Debug.LogWarning("Side " + next + " has no path");
            waitTimer = 5f;
            return;
        }

        currentSide = next;
        lastSide = next;
        index = 0;
        lockTimer = 0f;

        ApplyPosition();
        SetVisible(true);

        state = State.Approaching;
        ResetMoveTimer();

        if (path.Length == 1)
            EnterFinal();

        PlaySfx(appearClip, 1f);

        Debug.Log(gameObject.name + " appeared on side " + currentSide);
    }

    void Advance()
    {
        Transform[] path = sides[currentSide].path;

        index = Mathf.Min(index + 1, path.Length - 1);

        ApplyPosition();
        PlayStep();

        if (index >= path.Length - 1)
            EnterFinal();
        else
            ResetMoveTimer();
    }

    void EnterFinal()
    {
        state = State.Final;
        finalTimer = finalStandTime;
    }

    void HandleSiren()
    {
        if (caught || state == State.Dormant || sirenPushBack <= 0)
            return;

        index = Mathf.Max(0, index - sirenPushBack);

        ApplyPosition();

        if (index < sides[currentSide].path.Length - 1)
        {
            state = State.Approaching;
            ResetMoveTimer();
        }

        Debug.Log(gameObject.name + " was pushed back to step " + index);
    }

    bool IsWatched()
    {
        return PhoneManager.GhostViewOn && IsPlayerLookingAtMe();
    }

    bool IsPlayerLookingAtMe()
    {
        Vector3 toMe = transform.position - cameraPivot.position;
        toMe.y = 0f;

        Vector3 forward = cameraPivot.forward;
        forward.y = 0f;

        if (toMe.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
            return false;

        return Vector3.Angle(forward, toMe) < lookAngle;
    }

    void HandleClick()
    {
        if (playerCamera == null || PointerOverButton())
            return;

        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;

        if (!Physics.Raycast(ray, out hit, maxClickDistance))
            return;

        int alarm = GetAlarmIndex(hit.transform);

        if (alarm < 0)
            return;

        if (lockTimer > 0f)
        {
            PlayAt(lockedClip, sides[alarm].alarmObject.transform.position);
            return;
        }

        if (alarm == currentSide)
            Solve(alarm);
        else
            WrongAlarm(alarm);
    }

    int GetAlarmIndex(Transform hitTransform)
    {
        for (int i = 0; i < sides.Length; i++)
        {
            if (sides[i].alarmObject == null)
                continue;

            Transform t = sides[i].alarmObject.transform;

            if (hitTransform == t || hitTransform.IsChildOf(t))
                return i;
        }

        return -1;
    }

    bool PointerOverButton()
    {
        if (EventSystem.current == null)
            return false;

        PointerEventData data = new PointerEventData(EventSystem.current);
        data.position = Input.mousePosition;

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, results);

        foreach (RaycastResult r in results)
        {
            if (r.gameObject.GetComponentInParent<Button>() != null)
                return true;
        }

        return false;
    }

    void Solve(int alarm)
    {
        state = State.Dormant;
        waitTimer = Random.Range(cooldownMin, cooldownMax);
        lockTimer = 0f;

        PlaySfx(disappearClip, 1f);
        PlayAt(alarmClip, sides[alarm].alarmObject.transform.position);

        SetVisible(false);

        Debug.Log(gameObject.name + " was driven off and will be back in " + waitTimer.ToString("F1") + "s");

        onSolved.Invoke();
    }

    void WrongAlarm(int alarm)
    {
        PlayAt(wrongAlarmClip, sides[alarm].alarmObject.transform.position);

        Debug.Log("Wrong alarm, " + gameObject.name + " is on side " + currentSide);

        onWrongAlarm.Invoke();

        if (wrongAlarmCatches)
        {
            Catch("pressed the wrong alarm");
            return;
        }

        lockTimer = alarmLockoutTime;

        if (state == State.Approaching)
        {
            int steps = wrongAlarmSteps;

            while (steps > 0 && state == State.Approaching)
            {
                Advance();
                steps--;
            }
        }
        else
        {
            finalTimer -= wrongAlarmPenalty;
        }
    }

    void ApplyPosition()
    {
        Transform point = sides[currentSide].path[index];

        if (point != null)
            transform.SetPositionAndRotation(point.position, point.rotation);
    }

    void ResetMoveTimer()
    {
        moveTimer = Random.Range(moveIntervalMin, moveIntervalMax);
    }

    void PlayStep()
    {
        if (stepClip == null)
            return;

        Transform[] path = sides[currentSide].path;

        float t = path.Length > 1 ? (float)index / (path.Length - 1) : 1f;
        float volume = Mathf.Lerp(minStepVolume, 1f, t);

        PlaySfx(stepClip, volume);
    }

    void PlaySfx(AudioClip clip, float volume)
    {
        if (clip == null)
            return;

        if (sfxSource != null)
            sfxSource.PlayOneShot(clip, volume);
        else
            AudioSource.PlayClipAtPoint(clip, transform.position, volume);
    }

    void PlayAt(AudioClip clip, Vector3 position)
    {
        if (clip != null)
            AudioSource.PlayClipAtPoint(clip, position);
    }

    void SetVisible(bool visible)
    {
        foreach (Renderer r in renderers)
        {
            if (r != null)
                r.enabled = visible;
        }
    }

    void SetupLayerAndColliders()
    {
        int layer = LayerMask.NameToLayer(ghostLayerName);

        if (layer < 0)
            Debug.LogWarning("Layer '" + ghostLayerName + "' does not exist. Add it in Tags and Layers.");
        else
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = layer;
        }

        foreach (Collider c in GetComponentsInChildren<Collider>(true))
            c.enabled = false;
    }

    void Catch(string reason)
    {
        if (caught)
            return;

        caught = true;

        Debug.LogWarning(gameObject.name + " caught you: " + reason);

        onCaught.Invoke();
    }
}