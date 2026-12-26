using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class GardenOrbit : MonoBehaviour
{
    public Vector3 islandCenter;
    public Transform walker;
    public Transform sky;
    public float overviewSize = 7;
    public float arm = 30;
    public Vector3[] outline;
    public bool IsDragging { get; private set; }
    internal bool reading, showingPickup;
    private float easeTime, easeLength;
    internal void EaseIntoView(float seconds)
    {
        easeLength = seconds;
        easeTime = 0;
    }

    private Camera view;
    private Renderer skyDrawing;
    private MaterialPropertyBlock skyState;
    private float initialYaw, initialPitch, targetYaw, targetPitch, zoom = 1;
    private Vector2 lastPointer;
    private Vector2 overviewOrbit, stationOrbit;
    private bool close;
    private Vector3 focus;
    private float stationSize;
    private float stationDistance, cameraDistance;
    private Vector3 stationFocus;
    private float keeperSize;
    private Vector3 keeperFocus;
    private float keeperYaw, keeperPitch;
    private DistantGardenIslands distant;
    private float readingComposition;
    private Transform originalParent;
    private SpringPuzzleFish rider;
    private Vector2 glance;
    private float savedFov, savedNear;
    private Quaternion savedRotation;
    internal bool FishEyeActive { get; private set; }

    internal int VisibleDistantIslands => distant ? distant.VisibleModels : 0;
    private bool CanRotate => !reading && keeperSize <= 0 && !FishEyeActive;

    internal void ShowDistantIslands(int garden)
    {
        distant = gameObject.AddComponent<DistantGardenIslands>();
        distant.Bind(view, garden);
    }

    private GardenFragments fragments;

    internal void ShowFragments(int chapter)
    {
        fragments = gameObject.AddComponent<GardenFragments>();
        fragments.Bind(view, chapter);
    }

    internal void RevealFragmentsWith(Transform architecture)
    {
        if (fragments) fragments.RevealWith(architecture);
    }

    private void Awake()
    {
        view = GetComponent<Camera>();
        skyDrawing = sky.GetComponent<Renderer>();
        skyState = new MaterialPropertyBlock();
        initialYaw = targetYaw = transform.eulerAngles.y;
        initialPitch = targetPitch = Signed(transform.eulerAngles.x);
        focus = islandCenter;
        cameraDistance = arm;
        Apply(1);
    }

    private void LateUpdate()
    {
        if (showingPickup) return;
        if (FishEyeActive)
        {
            if (!rider || !rider.isActiveAndEnabled) ClearFishEye();
            else
            {
                // The fish hierarchy supplies the entire base pose, including roll.
                Vector2 pointer = Input.mousePosition;
                if (Input.GetMouseButtonDown(1)) lastPointer = pointer;
                if (Input.GetMouseButton(1))
                {
                    Vector2 motion = (pointer - lastPointer) * (105f / Mathf.Max(400, view.pixelHeight));
                    glance.x = Mathf.Clamp(glance.x + motion.x, -82, 82);
                    glance.y = Mathf.Clamp(glance.y - motion.y, -38, 28);
                    lastPointer = pointer;
                }
                else glance = Vector2.Lerp(glance, Vector2.zero, 1 - Mathf.Exp(-3f * Time.unscaledDeltaTime));
                transform.localRotation = Quaternion.Euler(glance.y, glance.x, 0);
                DrawSky(sky.localPosition.z * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f), transform.eulerAngles.y);
                return;
            }
        }
        UpdateViewInput();
        float delta = Time.unscaledDeltaTime;
        if (IsDragging || reading || Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)
            || Input.GetKeyDown(KeyCode.Home) || Mathf.Abs(Input.mouseScrollDelta.y) > .001f)
            easeLength = 0;
        if (easeTime < easeLength)
        {
            // Integrate a smoothstep using the part of the journey still left.
            float from = Mathf.SmoothStep(0,1,easeTime/easeLength);
            easeTime += delta;
            float to = Mathf.SmoothStep(0,1,easeTime/easeLength);
            Apply(easeTime >= easeLength ? 1 : (to-from)/Mathf.Max(1e-6f,1-from));
        }
        else Apply(1 - Mathf.Exp(-(IsDragging ? 19 : 9) * delta));
    }

    private void UpdateViewInput()
    {
        if (!CanRotate || Input.GetMouseButton(0))
        {
            IsDragging = false;
            return;
        }

        Vector2 pointer = Input.mousePosition;
        if (view.pixelRect.Contains(pointer) && (Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)))
        {
            IsDragging = true;
            lastPointer = pointer;
        }
        if (IsDragging && (Input.GetMouseButton(1) || Input.GetMouseButton(2)))
        {
            Vector2 motion = (pointer - lastPointer) * (900f / Mathf.Max(500, view.pixelHeight));
            RotateBy(new Vector2(-motion.x * .24f, motion.y * .20f));
            lastPointer = pointer;
        }
        else IsDragging = false;

        if (Input.GetKeyDown(KeyCode.Q)) Rotate(-1);
        if (Input.GetKeyDown(KeyCode.E)) Rotate(1);
        if (Input.GetKeyDown(KeyCode.Home)) ResetView();
        if (Input.GetKeyDown(KeyCode.Tab)) { close = !close; zoom = 1; }
        if (!Mathf.Approximately(Input.mouseScrollDelta.y, 0))
            zoom = ScaleZoom(Input.mouseScrollDelta.y * .105f);
    }

    private void Apply(float blend)
    {
        Vector3 current = transform.eulerAngles;
        Vector2 orbit = stationSize > 0 ? stationOrbit : overviewOrbit;
        float yaw = Mathf.LerpAngle(current.y, keeperSize > 0 ? keeperYaw : targetYaw + orbit.x, blend);
        float pitch = Mathf.LerpAngle(current.x, keeperSize > 0 ? keeperPitch : targetPitch + orbit.y, blend);
        var rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 center = keeperSize > 0 ? keeperFocus : stationSize > 0 ? stationFocus :
            close && walker ? Vector3.Lerp(islandCenter, walker.position + Vector3.up*.48f, .82f) : islandCenter;
        view.ResetAspect();
        float aspect = view.aspect;
        float size = overviewSize;
        if (keeperSize > 0)
            size = keeperSize * Mathf.Max(1, 1.38f / aspect);
        else if ((reading || stationSize <= 0 && !close) && outline != null)
        {
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            float fitX = 0, fitY = 0;
            foreach (Vector3 vertex in outline)
            {
                Vector3 position = vertex - islandCenter;
                fitX = Mathf.Max(fitX, Mathf.Abs(Vector3.Dot(right, position)) / aspect);
                fitY = Mathf.Max(fitY, Mathf.Abs(Vector3.Dot(up, position)));
            }
            if (reading)
            {
                size = Mathf.Max(size, fitX / .49f, fitY * 1.12f);
                center = islandCenter - right * (size * aspect * .45f);
            }
            else size = Mathf.Max(size, Mathf.Max(fitX, fitY) * 1.08f);
        }
        else if (stationSize > 0)
        {
            size = stationSize * Mathf.Max(1, 1.36f / aspect);
        }
        else
        {
            size *= .59f * Mathf.Max(1, 1.48f / aspect);
        }
        focus = Vector3.Lerp(focus, center, blend);
        float distance = !reading && keeperSize <= 0 && stationDistance > 0 && stationOrbit == Vector2.zero
            ? stationDistance : arm;
        cameraDistance = Mathf.Lerp(cameraDistance, distance, blend);
        transform.SetPositionAndRotation(focus - rotation * Vector3.forward * cameraDistance, rotation);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, size * (reading || keeperSize > 0 ? 1 : zoom), blend);
        DrawSky(view.orthographicSize, yaw);
        if (distant)
        {
            readingComposition = Mathf.Lerp(readingComposition, reading ? 1 : 0, blend);
            distant.Compose(readingComposition);
        }
    }

    internal void Frame(float angle, bool near, float pitchOffset = 0)
    {
        targetYaw = Mathf.Repeat(initialYaw + angle, 360);
        targetPitch = pitchOffset == 0 ? initialPitch : Mathf.Clamp(initialPitch + pitchOffset, 15, 68);
        overviewOrbit = stationOrbit = Vector2.zero;
        close = near;
        zoom = 1;
        Apply(1);
    }

    // Audit photos temporarily use a common overview without disturbing the
    // authored camera and its pending easing at the next interaction.
    internal System.Collections.IEnumerator CaptureOverview(Vector3 center, float size,
        Vector3[] points, (float yaw, float pitch)[] views,
        System.Func<int, System.Collections.IEnumerator> photograph)
    {
        var framing = (islandCenter, overviewSize, outline);
        var controls = (keeperSize, stationSize, stationDistance, reading, overviewOrbit,
            stationOrbit, close, zoom, targetYaw, targetPitch);
        var motion = (easeTime, easeLength, focus, cameraDistance, readingComposition,
            transform.rotation, view.orthographicSize);
        try
        {
            (islandCenter, overviewSize, outline) = (center, size, points);
            ClearKeeperView();
            ClearStationView();
            reading = false;
            easeLength = 0;
            for (int i = 0; i < views.Length; i++)
            {
                Frame(views[i].yaw, false, views[i].pitch);
                yield return photograph(i + 1);
            }
        }
        finally
        {
            (islandCenter, overviewSize, outline) = framing;
            (keeperSize, stationSize, stationDistance, reading, overviewOrbit,
                stationOrbit, close, zoom, targetYaw, targetPitch) = controls;
            (easeTime, easeLength, focus, cameraDistance, readingComposition,
                transform.rotation, view.orthographicSize) = motion;
            Apply(0);
        }
    }

    internal void SetStationView(Vector3 point, float offset, float size, float pitchOffset = 0, float distance = 0)
    {
        float yaw = Mathf.Repeat(initialYaw + offset, 360);
        float pitch = Mathf.Clamp(initialPitch + pitchOffset, 15, 68);
        if (stationFocus != point || stationSize != size || targetYaw != yaw || targetPitch != pitch)
            stationOrbit = Vector2.zero;
        stationFocus = point;
        stationSize = size;
        stationDistance = distance;
        targetYaw = yaw;
        targetPitch = pitch;
        zoom = 1;
    }

    private void DrawSky(float halfHeight, float yaw)
    {
        sky.localScale = new Vector3(halfHeight * view.aspect * 2.01f, halfHeight * 2.01f, 1);
        skyState.SetFloat("_Azimuth", yaw * Mathf.Deg2Rad);
        skyState.SetFloat("_Aspect", view.aspect);
        skyDrawing.SetPropertyBlock(skyState);
    }

    internal void SetFishEye(SpringPuzzleFish fish)
    {
        if (!fish || FishEyeActive || !fish.EyeMount) return;
        savedFov = view.fieldOfView;
        savedNear = view.nearClipPlane;
        savedRotation = transform.rotation;
        originalParent = transform.parent;
        rider = fish;
        FishEyeActive = true;
        IsDragging = false;
        glance = Vector2.zero;
        easeLength = 0;
        rider.SetRiding(true);
        // Keep world scale at one even though each swimmer is a different size.
        transform.SetParent(fish.EyeMount, true);
        transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        view.orthographic = false;
        view.nearClipPlane = .012f;
        view.fieldOfView = 75f;
        DrawSky(sky.localPosition.z * Mathf.Tan(view.fieldOfView * Mathf.Deg2Rad * .5f), transform.eulerAngles.y);
    }

    internal void ClearFishEye()
    {
        if (!FishEyeActive) return;
        FishEyeActive = false;
        transform.SetParent(originalParent, true);
        transform.rotation = savedRotation;
        if (rider) rider.SetRiding(false);
        rider = null;
        view.orthographic = true;
        view.fieldOfView = savedFov;
        view.nearClipPlane = savedNear;
        Apply(1);
    }

    internal void ClearStationView()
    {
        ClearFishEye();
        stationSize = 0;
        stationDistance = 0;
        stationOrbit = Vector2.zero;
        targetYaw = initialYaw;
        targetPitch = initialPitch;
        zoom = 1;
    }

    internal void ChangeZoom(int step) => zoom = ScaleZoom(step * .20f);

    internal void Rotate(int step)
    {
        if (CanRotate) RotateBy(new Vector2(step * 45f, 0));
    }

    private void RotateBy(Vector2 degrees)
    {
        if (degrees == Vector2.zero) return;
        bool atStation = stationSize > 0;
        Vector2 angle = (atStation ? stationOrbit : overviewOrbit) + degrees;
        angle.x = Signed(angle.x);
        angle.y = Mathf.Clamp(targetPitch + angle.y, 15, 68) - targetPitch;
        if (atStation) stationOrbit = angle;
        else overviewOrbit = angle;
    }

    internal void SetKeeperView(Vector3 point, float size, float yawOffset = 0, float pitchOffset = 0,
        bool useOverviewAngles = false)
    {
        keeperFocus = point;
        keeperSize = size;
        keeperYaw = (useOverviewAngles ? initialYaw : targetYaw) + yawOffset;
        keeperPitch = Mathf.Clamp((useOverviewAngles ? initialPitch : targetPitch) + pitchOffset, 10, 65);
    }

    internal void ClearKeeperView() => keeperSize = 0;

    internal void ResetView()
    {
        overviewOrbit = stationOrbit = Vector2.zero;
        ResetZoom();
    }

    internal void ResetZoom()
    {
        close = false;
        zoom = 1;
    }

    private float ScaleZoom(float amount) => Mathf.Clamp(zoom * Mathf.Exp(-amount), .50f, 1.42f);

    private static float Signed(float degrees) => Mathf.DeltaAngle(0, degrees);
}
