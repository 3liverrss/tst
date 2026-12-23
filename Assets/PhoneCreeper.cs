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
    public float watchedSpeedMultiplier = 1f;
    public float travelTime = 30f;
    public float finalStandTime = 8f;
    public float firstAppearMin = 15f;
    public float firstAppearMax = 30f;
    public float cooldownMin = 20f;
    public float cooldownMax = 45f;
    public bool facePlayer = true;
    public float maxClickDistance = 50f;

    [Range(0f, 1f)] public float sirenPushBackFraction = 0.3f;
    [Range(0f, 1f)] public float wrongAlarmAdvanceFraction = 0.2f;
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
    public float stepInterval = 0.8f;
    public float minStepVolume = 0.2f;
    [Min(0f)] public float audibleApproachTime = 10f;

    public Animator animator;
    public string movingParameter = "Moving";

    public UnityEvent onSolved;
    public UnityEvent onWrongAlarm;
    public UnityEvent onCaught;

    private TemperatureManager temperatureManager;
    private Renderer[] renderers;
    private State state = State.Dormant;
    private int currentSide = -1;
    private int lastSide = -1;
    private float[] segmentLengths = new float[0];
    private float totalLength = 0f;
    private float distance = 0f;
    private float waitTimer = 0f;
    private float finalTimer = 0f;
    private float lockTimer = 0f;
    private float stepTimer = 0f;
    private bool approachAudioStarted = false;
    private bool animatorReady = false;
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
        SetupAnimator();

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
            float multiplier = IsWatched() ? watchedSpeedMultiplier : 1f;
            float speed = travelTime > 0f ? totalLength / travelTime : totalLength;

            distance += speed * multiplier * Time.deltaTime;

            if (distance >= totalLength)
            {
                distance = totalLength;
                EnterFinal();
            }
            else
            {
                HandleFootsteps(speed * multiplier);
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

        ApplyPosition();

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

        if (!PathIsValid(path))
        {
            Debug.LogWarning("Side " + next + " needs a path with no empty slots");
            waitTimer = 5f;
            return;
        }

        currentSide = next;
        lastSide = next;
        lockTimer = 0f;
        distance = 0f;
        stepTimer = stepInterval;
        approachAudioStarted = false;

        BuildPath(path);
        SetVisible(true);

        state = State.Approaching;

        if (totalLength <= 0f)
            EnterFinal();
        else
            SetMoving(true);

        ApplyPosition();

        Debug.Log(gameObject.name + " appeared on side " + currentSide);
    }

    bool PathIsValid(Transform[] path)
    {
        if (path == null || path.Length == 0)
            return false;

        foreach (Transform point in path)
        {
            if (point == null)
                return false;
        }

        return true;
    }

    void BuildPath(Transform[] path)
    {
        segmentLengths = new float[Mathf.Max(0, path.Length - 1)];
        totalLength = 0f;

        for (int i = 0; i < segmentLengths.Length; i++)
        {
            segmentLengths[i] = Vector3.Distance(path[i].position, path[i + 1].position);
            totalLength += segmentLengths[i];
        }
    }

    Vector3 PositionAt(Transform[] path, float dist)
    {
        float d = Mathf.Clamp(dist, 0f, totalLength);

        for (int i = 0; i < segmentLengths.Length; i++)
        {
            if (d <= segmentLengths[i] || i == segmentLengths.Length - 1)
            {
                float t = segmentLengths[i] > 0f ? Mathf.Clamp01(d / segmentLengths[i]) : 1f;
                return Vector3.Lerp(path[i].position, path[i + 1].position, t);
            }

            d -= segmentLengths[i];
        }

        return path[path.Length - 1].position;
    }

    void ApplyPosition()
    {
        Transform[] path = sides[currentSide].path;
        Vector3 position = PositionAt(path, distance);

        transform.position = position;

        Vector3 direction;

        if (facePlayer && cameraPivot != null)
        {
            direction = cameraPivot.position - position;
        }
        else
        {
            direction = PositionAt(path, Mathf.Min(distance + 0.1f, totalLength)) - position;

            if (direction.sqrMagnitude < 0.0001f)
                direction = position - PositionAt(path, Mathf.Max(distance - 0.1f, 0f));
        }

        direction.y = 0f;

        if (direction.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(direction);
    }

    void HandleFootsteps(float speed)
    {
        if (speed <= 0f || (totalLength - distance) / speed > audibleApproachTime)
            return;

        if (!approachAudioStarted)
        {
            // Delay the arrival cue as well as the repeated breathing until the warning window.
            PlaySfx(appearClip, 1f);
            approachAudioStarted = true;
        }

        stepTimer -= Time.deltaTime;

        if (stepTimer <= 0f)
        {
            stepTimer = stepInterval;
            PlayStep();
        }
    }

    void EnterFinal()
    {
        state = State.Final;
        finalTimer = finalStandTime;
        SetMoving(false);
    }

    void HandleSiren()
    {
        if (caught || state == State.Dormant || sirenPushBackFraction <= 0f || totalLength <= 0f)
            return;

        distance = Mathf.Max(0f, distance - totalLength * sirenPushBackFraction);

        if (state == State.Final)
        {
            state = State.Approaching;
            SetMoving(true);
        }

        ApplyPosition();

        Debug.Log(gameObject.name + " was pushed back");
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
        sides[alarm].alarmObject.GetComponent<AlarmVisualFeedback>().Play();
        state = State.Dormant;
        waitTimer = Random.Range(cooldownMin, cooldownMax);
        lockTimer = 0f;

        SetMoving(false);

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
            distance += totalLength * wrongAlarmAdvanceFraction;

            if (distance >= totalLength)
            {
                distance = totalLength;
                EnterFinal();
            }
        }
        else
        {
            finalTimer -= wrongAlarmPenalty;
        }
    }

    void PlayStep()
    {
        if (stepClip == null)
            return;

        float t = totalLength > 0f ? distance / totalLength : 1f;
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

    void SetMoving(bool moving)
    {
        if (animatorReady)
            animator.SetBool(movingParameter, moving);
    }

    void SetupAnimator()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        if (animator == null || animator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == movingParameter && p.type == AnimatorControllerParameterType.Bool)
                animatorReady = true;
        }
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
