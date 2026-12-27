using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class ChickenWalk : MonoBehaviour
{
    public Camera view;
    public Transform body, leftFoot, rightFoot, contact;
    [HideInInspector] public Transform cuiyuLeftWing, cuiyuRightWing;
    public int garden;
    public Vector3 spawn;
    public float fullSize;
    public Vector2[] checkpoints;
    public bool guided;

    private CharacterController controller;
    private GardenOrbit orbit;
    public bool IsOrbitDragging => orbit && orbit.IsDragging;
    private Vector3 leftRest, rightRest;
    private Quaternion leftFootRest, rightFootRest, leftWingRest, rightWingRest;
    private bool visualReady;
    private float gait, fallSpeed;
    private bool zoom, hud = true, verification;
    private Vector3 cameraHome, cameraTarget;
    private const float Aspect = 1.6f;
    private const int GroundMask = 1;

    private void Awake()
    {
        leftRest = leftFoot.localPosition;
        rightRest = rightFoot.localPosition;
        leftFootRest = leftFoot.localRotation;
        rightFootRest = rightFoot.localRotation;
        if (cuiyuLeftWing && cuiyuRightWing)
        {
            leftWingRest = cuiyuLeftWing.localRotation;
            rightWingRest = cuiyuRightWing.localRotation;
        }
        visualReady = true;
    }

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        orbit = view.GetComponent<GardenOrbit>();
        cameraHome = cameraTarget = view.transform.position;
        // In guided scenes the first walkable path owns both spawn and yaw.
        if (guided) controller.enabled = false;
        else ResetPosition();
        string[] args = Environment.GetCommandLineArgs();
        int flag = Array.IndexOf(args, "-garden-qa");
        verification = flag >= 0 && flag + 1 < args.Length;
        if (verification) StartCoroutine(Verify(args[flag + 1]));
    }

    private void ResetPosition()
    {
        controller.enabled = false;
        Vector3 start = spawn;
        if (Physics.Raycast(spawn + Vector3.up * .55f, Vector3.down, out RaycastHit landing, 1.15f, GroundMask))
            start.y = landing.point.y + .025f;
        transform.position = start;
        controller.enabled = true;
        Vector3 facing = view.transform.position - start;
        facing.y = 0;
        transform.rotation = Quaternion.Euler(0, -29, 0) * Quaternion.LookRotation(facing);
        fallSpeed = 0;
    }

    private void Update()
    {
        if (orbit && guided) return;
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        view.rect = aspect > Aspect ? new Rect((1 - Aspect/aspect)*.5f, 0, Aspect/aspect, 1)
            : new Rect(0, (1 - aspect/Aspect)*.5f, 1, aspect/Aspect);
        view.aspect = Aspect;

        if (verification) return;
        if (guided)
        {
            if (Input.GetKeyDown(KeyCode.Tab)) zoom = !zoom;
            UpdateCamera();
            return;
        }
        for (int i = 0; i < 4; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) && garden != i) { SceneManager.LoadScene(i); return; }
        if (Input.GetKeyDown(KeyCode.R)) ResetPosition();
        if (Input.GetKeyDown(KeyCode.Tab)) zoom = !zoom;
        if (Input.GetKeyDown(KeyCode.H)) hud = !hud;
        if (Input.GetKeyDown(KeyCode.Escape)) Application.Quit();

        float x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
        Vector3 forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        Walk(Vector3.ClampMagnitude(view.transform.right*x + forward*y, 1), Time.deltaTime);
        UpdateCamera();
    }

    private void Walk(Vector3 direction, float dt)
    {
        if (direction.sqrMagnitude > .01f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 850 * dt);

        Vector3 before = transform.position;
        fallSpeed = controller.isGrounded ? -2f : fallSpeed - 16f * dt;
        controller.Move((direction * 2.05f + Vector3.up * fallSpeed) * dt);
        bool grounded = Physics.Raycast(transform.position + Vector3.up * .10f, Vector3.down,
            out RaycastHit ground, .48f, GroundMask);
        bool aboveWater = Physics.Raycast(transform.position + Vector3.up * .05f, Vector3.down,
            out RaycastHit water, .39f, 1 << 4);
        if ((!grounded && transform.position.y < spawn.y - 5f) ||
            (aboveWater && (!grounded || water.point.y > ground.point.y + .035f)))
        {
            ResetPosition();
            return;
        }

        contact.gameObject.SetActive(grounded && transform.position.y - ground.point.y < .15f);
        if (contact.gameObject.activeSelf)
            contact.position = ground.point + Vector3.up * .014f;

        Animate(transform.position - before, dt);
    }

    private void SetRouteFloor(Vector3 floor)
    {
        transform.position = floor + Vector3.up * .025f;
        contact.gameObject.SetActive(true);
        contact.position = floor + Vector3.up * .018f;
    }

    // Placement, conversations and riding a platform do not count as strides.
    internal void PlaceOnRoute(Vector3 floor, Vector3 facing = default)
    {
        Vector3 heading = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
        if (heading != Vector3.zero) transform.rotation = Quaternion.LookRotation(heading);
        SetRouteFloor(floor);
        Animate(Vector3.zero, 0);
    }

    // The caller advances its route cursor only once the feet actually move.
    internal bool TryStepOnRoute(Vector3 floor, float dt)
    {
        Vector3 step = Vector3.ProjectOnPlane(floor - transform.position, Vector3.up);
        // A normal 120 Hz stride is only about 2 cm, even less on stairs.
        // Compare direction, never the length of a frame's travel.
        Vector3 heading = step.normalized;
        if (heading != Vector3.zero)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(heading), 900f * dt);
            // Round small corners while walking. Plant both feet on a U-turn.
            if (Vector3.Dot(transform.forward, heading) < .8660254f) // 30 degrees
            {
                Animate(Vector3.zero, dt);
                return false;
            }
        }
        SetRouteFloor(floor);
        Animate(step, dt);
        return true;
    }

    private void Animate(Vector3 delta, float dt)
    {
        float distance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
        float stride = Mathf.Clamp01(distance / Mathf.Max(.001f, dt * 1.7f));
        gait = Mathf.Repeat(gait + distance * 3.45f, 2 * Mathf.PI);
        float step = Mathf.Sin(gait);
        float bodyRise = .5f - .5f * Mathf.Cos(2 * gait);
        if (!visualReady) return;
        body.localPosition = Vector3.up * (bodyRise * .023f * stride);
        if (!cuiyuLeftWing || !cuiyuRightWing)
        {
            leftFoot.localPosition = leftRest + new Vector3(0, Mathf.Max(0, step)*.067f, step*.12f) * stride;
            rightFoot.localPosition = rightRest + new Vector3(0, Mathf.Max(0, -step)*.067f, -step*.12f) * stride;
            return;
        }
        // PaperChick has long folded toes. Limit hip pitch so the lowest tip
        // clears the tread, and rock the open wings gently around their own folds.
        float pitch = 11f * step * stride;
        leftFoot.localRotation = leftFootRest * Quaternion.Euler(pitch, 0, 0);
        rightFoot.localRotation = rightFootRest * Quaternion.Euler(-pitch, 0, 0);
        float lift = 3f * Mathf.Sin(2 * gait - .55f);
        cuiyuLeftWing.localRotation = leftWingRest * Quaternion.Euler(0, 0, (-lift - 2 * step) * stride);
        cuiyuRightWing.localRotation = rightWingRest * Quaternion.Euler(0, 0, (lift - 2 * step) * stride);
    }

    private void UpdateCamera()
    {
        float goalSize = fullSize * (zoom ? .63f : 1);
        if (zoom)
        {
            Vector3 delta = transform.position + Vector3.up * .45f - cameraHome;
            float padding = fullSize - goalSize;
            cameraTarget = cameraHome
                + view.transform.right * Mathf.Clamp(Vector3.Dot(delta, view.transform.right), -padding*Aspect, padding*Aspect)
                + view.transform.up * Mathf.Clamp(Vector3.Dot(delta, view.transform.up), -padding, padding);
        }
        else cameraTarget = cameraHome;
        float follow = 1 - Mathf.Exp(-6 * Time.deltaTime);
        view.transform.position = Vector3.Lerp(view.transform.position, cameraTarget, follow);
        view.orthographicSize = Mathf.Lerp(view.orthographicSize, goalSize, follow);
    }

    private void OnGUI()
    {
        if (!hud || verification || guided) return;
        Rect area = view.pixelRect;
        float scale = Mathf.Clamp(area.height / 900f, .73f, 1.4f);
        GUI.matrix = Matrix4x4.TRS(new Vector3(area.x + 24*scale, Screen.height - area.y - 49*scale, 0), Quaternion.identity, Vector3.one*scale);
        var style = new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleLeft, padding = new RectOffset(13, 13, 2, 2), fontSize = 14
        };
        string[] places = { "Shuile Pavilion", "Zhiyu Bridge", "Poetry Path", "Hanguang Cave" };
        GUI.Box(new Rect(0, 0, 535, 31), $"{places[garden]}     WASD  Move     1–4  Scenes     Tab  Zoom     R  Reset     H  Hide", style);
    }

    private IEnumerator Verify(string path)
    {
        Directory.CreateDirectory(path);
        for (int i = 0; i < 20; i++) { Walk(Vector3.zero, .02f); yield return null; }
        Vector3 origin = transform.position;
        Vector3 framePoint = view.WorldToViewportPoint(origin + Vector3.up * .45f);
        if (!controller.isGrounded || framePoint.x < .04f || framePoint.x > .96f || framePoint.y < .04f || framePoint.y > .96f)
            {
            Debug.LogError($"Invalid start in scene {garden+1}: {origin}, {framePoint}");
            Application.Quit(1);
            yield break;
        }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(path, $"scene-{garden+1}.png"));
        if (garden == 0)
        {
            zoom = true;
            for (int i = 0; i < 30; i++) { UpdateCamera(); yield return null; }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(path, "zoom.png"));
        }
        foreach (Vector2 checkpoint in checkpoints)
        {
            Vector3 goal = new Vector3(checkpoint.x, 0, checkpoint.y);
            for (int step = 0; step < 250; step++)
            {
                Vector3 delta = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
                if (delta.magnitude < .10f) break;
                Walk(delta.normalized, .016f);
            }
            if (Vector3.ProjectOnPlane(goal - transform.position, Vector3.up).magnitude > .17f)
                {
                Debug.LogError($"Route blocked in scene {garden+1}: {transform.position} → {goal}");
                Application.Quit(1);
                yield break;
            }
        }
        Debug.Log($"Garden QA: {garden+1}, start {origin}, route reached {transform.position}");
        yield return new WaitForSeconds(.35f);
        if (garden < 3) SceneManager.LoadScene(garden + 1);
        else Application.Quit();
    }
}
