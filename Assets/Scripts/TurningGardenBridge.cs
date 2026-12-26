using System.Collections.Generic;
using UnityEngine;

/// <summary>A rotating stone span. The route controller enables crossing when Ready is true.</summary>
[DisallowMultipleComponent]
public sealed class TurningGardenBridge : MonoBehaviour
{
    private const float TurntableRadius = .355f;
    private const float FirstJoint = .42f;
    private const float DockHalfDepth = .43f;
    private const float DockWidth = .86f;

    [SerializeField] private Vector3 approach;
    [SerializeField] private Vector3 anchor;
    [SerializeField] private Vector3 destination;
    [SerializeField] private Material stone;
    [SerializeField] private Material trim;
    public Material motes;
    [SerializeField, Min(.25f)] private float width = .62f;
    [SerializeField] private float seatBase;
    [SerializeField] private float pondBed;
    [SerializeField, Range(-180, 180)] private float closedAngle = 35f;
    [SerializeField] private bool startOpen;

    private readonly List<Mesh> meshes = new();
    private Transform assembly;
    private Transform rotor;
    private Quaternion openRotation;
    private Material fallbackStone;
    private float angle;
    private float travelFrom;
    private float elapsed;
    private float duration;

    public bool Active { get; private set; }
    public bool IsMoving => elapsed < duration;
    public bool Ready => rotor && Active && !IsMoving;
    internal Vector3 Pivot => anchor;

    internal Vector3 Grip(bool aligned)
    {
        Vector3 direction = Vector3.ProjectOnPlane(destination - anchor, Vector3.up).normalized;
        return anchor + Quaternion.AngleAxis(aligned ? 0 : closedAngle, Vector3.up) * direction * 1.42f;
    }

    internal void Preview(float fraction)
    {
        if (rotor && !IsMoving) ApplyAngle(Mathf.Lerp(closedAngle, 0, fraction));
    }

    public void Configure(Vector3 approach, Vector3 anchor, Vector3 destination,
        float seatBase, float pondBed, Material stone, Material trim)
    {
        this.approach = approach;
        this.anchor = anchor;
        this.destination = destination;
        this.seatBase = seatBase;
        this.pondBed = pondBed;
        this.stone = stone;
        this.trim = trim;
        if (Application.isPlaying) Rebuild();
    }

    public void SetActive(bool active, bool instant = false)
    {
        if (!Application.isPlaying || !rotor)
        {
            startOpen = active;
            Active = active;
            return;
        }

        if (Active == active && !instant) return;
        Active = active;
        travelFrom = angle;
        elapsed = 0;
        float target = active ? 0 : closedAngle;
        duration = instant ? 0 : Mathf.Abs(target - angle) / 105;
        if (duration <= .0001f)
        {
            elapsed = duration;
            ApplyAngle(target);
        }
    }

    private void Awake()
    {
        if ((destination - anchor).sqrMagnitude > .01f) Rebuild();
    }

    private void Update()
    {
        if (!IsMoving) return;
        elapsed = Mathf.Min(elapsed + Time.deltaTime, duration);
        ApplyAngle(Mathf.SmoothStep(travelFrom, Active ? 0 : closedAngle, elapsed / duration));
    }

    private void ApplyAngle(float value)
    {
        angle = value;
        rotor.rotation = Quaternion.AngleAxis(angle, Vector3.up) * openRotation;
    }

    private void Rebuild()
    {
        ReleaseGeometry();
        duration = elapsed = 0;
        Active = startOpen;

        Vector3 offset = destination - anchor;
        Vector3 run = Vector3.ProjectOnPlane(offset, Vector3.up);
        if (run.sqrMagnitude < .01f) return;

        openRotation = Quaternion.LookRotation(run);
        assembly = Child("Stone pivot", transform);
        assembly.SetPositionAndRotation(anchor, openRotation);
        rotor = Child("Rotating span", assembly);
        ApplyAngle(Active ? 0 : closedAngle);

        float horizontalDepth = run.magnitude - DockHalfDepth;
        float length = new Vector2(horizontalDepth, offset.y).magnitude;
        float rise = Mathf.Atan2(offset.y, horizontalDepth) * Mathf.Rad2Deg;
        Transform deck = Child("Bridge deck", rotor);
        deck.localRotation = Quaternion.Euler(-rise, 0, 0);

        Material surface = stone;
        if (!surface)
        {
            var shader = Shader.Find("Standard");
            if (shader) surface = fallbackStone = new Material(shader) { color = new Color(.50f, .57f, .62f) };
        }
        BuildSpan(deck, length, surface);
        BuildBearing(surface);
        BuildDock(surface);
    }

    private void BuildSpan(Transform deck, float length, Material surface)
    {
        var core = new GardenStoneMesh();
        var slabs = new GardenStoneMesh();
        var inlay = new GardenStoneMesh();

        slabs.Profile(TurntableOutline(), 0, .122f, .009f);
        float beamStart = .24f;
        core.Prism(new Vector3(0, -.141f, (length + beamStart) * .5f),
            new Vector3(width * .91f, .13f, length - beamStart), .033f);
        core.Prism(new Vector3(0, -.220f, (length + beamStart) * .5f),
            new Vector3(width * .74f, .045f, length - beamStart - .027f), .023f);

        float span = length - FirstJoint;
        int tileCount = Mathf.Clamp(Mathf.RoundToInt(span / .245f), 2, 32);
        float spacing = span / tileCount;
        for (int i = 0; i < tileCount; i++)
        {
            Vector3 top = new(0, 0, FirstJoint + (i + .5f) * spacing);
            slabs.Prism(top + Vector3.down * .048f,
                new Vector3(width, .096f, spacing - .007f), .014f, .005f);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float edge = width * .465f * side;
            core.Prism(new Vector3(edge, .026f, FirstJoint + span * .5f),
                new Vector3(.048f, .066f, span - .075f), .014f, .007f);
        }
        inlay.CrossInlay(new Vector3(0, 0, length - .072f), width);

        meshes.Add(core.Render(deck, "Dark courses", surface, GardenStoneMesh.CourseTint));
        meshes.Add(slabs.Render(deck, "Cut stone", surface, Color.white));
        if (trim)
        {
            meshes.Add(inlay.Render(deck, "Inlaid marker", trim, Color.white));
            GardenObjectMotes.Attach(deck,motes,new GardenObjectMotes.Emitter(
                new Vector3(0,.08f,length-.072f),new Vector3(width*.47f,.11f,.16f),
                GardenObjectMotes.WarmGold,9));
        }
    }

    private List<Vector2> TurntableOutline()
    {
        float halfWidth = Mathf.Min(width * .5f, TurntableRadius * .95f);
        float corner = Mathf.Acos(halfWidth / TurntableRadius);
        var outline = new List<Vector2> { new(halfWidth, FirstJoint), new(-halfWidth, FirstJoint) };
        for (int i = 0; i <= 20; i++)
        {
            float angle = Mathf.Lerp(Mathf.PI - corner, 2 * Mathf.PI + corner, i / 20f);
            outline.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * TurntableRadius);
        }
        return outline;
    }

    private void BuildBearing(Material surface)
    {
        var pedestal = new GardenStoneMesh();
        var collar = new GardenStoneMesh();
        float bottom = Mathf.Min(-.174f, seatBase - anchor.y);
        pedestal.Profile(Ring(.293f, 12), -.143f, -.143f - bottom, .009f);
        pedestal.Profile(Ring(.329f, 12), bottom + .056f, .079f, .009f);
        collar.Profile(Ring(.316f, 16), -.126f, .056f, .006f);
        meshes.Add(pedestal.Render(assembly, "围合石轴基", surface, GardenStoneMesh.CourseTint));
        meshes.Add(collar.Render(assembly, "转轴承环", surface, Color.white));

        // The fixed tongue follows the last original stair, under the turning disk's lip.
        Vector3 shoreDirection = Vector3.ProjectOnPlane(approach - anchor, Vector3.up).normalized;
        Transform abutment = Child("岸边接台", assembly);
        abutment.SetPositionAndRotation(anchor + shoreDirection * .398f + Vector3.down * .007f,
            Quaternion.LookRotation(shoreDirection));
        var bed = new GardenStoneMesh();
        var cap = new GardenStoneMesh();
        GardenStoneMesh.Tread(bed, cap, Vector3.zero, new Vector3(.55f, .155f, .32f));
        meshes.Add(bed.Render(abutment, "接台石基", surface, GardenStoneMesh.CourseTint));
        meshes.Add(cap.Render(abutment, "接台踏面", surface, Color.white));
    }

    private void BuildDock(Material surface)
    {
        Transform dock = Child("池心观鱼台", assembly);
        dock.SetPositionAndRotation(destination, openRotation);
        var footing = new GardenStoneMesh();
        var courses = new GardenStoneMesh();
        var cap = new GardenStoneMesh();
        var marker = new GardenStoneMesh();
        GardenStoneMesh.Tread(courses, cap, Vector3.zero, new Vector3(DockWidth, .184f, DockHalfDepth * 2));
        float bottom = pondBed - destination.y;
        float supportTop = -.15f;
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .21f;
            footing.Prism(new Vector3(x, (bottom + supportTop) * .5f, .03f),
                new Vector3(.28f, supportTop - bottom, .46f), .034f);
            courses.Prism(new Vector3(x, bottom + .077f, .03f), new Vector3(.35f, .154f, .56f), .044f);
            courses.Prism(new Vector3(x, supportTop - .047f, .03f), new Vector3(.34f, .120f, .55f), .036f);
        }
        // Back curb keeps the fish-viewing ledge legible when seen from behind.
        courses.Prism(new Vector3(0, .043f, DockHalfDepth - .063f),
            new Vector3(DockWidth - .084f, .100f, .083f), .022f, .012f);
        marker.CrossInlay(new Vector3(0, 0, -DockHalfDepth + .068f), width);
        meshes.Add(footing.Render(dock, "落入池底的双石桩", surface, GardenStoneMesh.CourseTint));
        meshes.Add(courses.Render(dock, "观鱼台垒石", surface, GardenStoneMesh.CourseTint));
        meshes.Add(cap.Render(dock, "观鱼台踏面", surface, Color.white));
        if (trim)
        {
            meshes.Add(marker.Render(dock, "观鱼台铜扣", trim, Color.white));
            GardenObjectMotes.Attach(dock,motes,
                new GardenObjectMotes.Emitter(new Vector3(0,.08f,-DockHalfDepth+.068f),
                    new Vector3(width*.47f,.11f,.16f),GardenObjectMotes.WarmGold,8),
                new GardenObjectMotes.Emitter(new Vector3(0,bottom+.24f,.03f),
                    new Vector3(.49f,.087f,.39f),GardenObjectMotes.WarmGold,14));
        }
    }

    private static List<Vector2> Ring(float radius, int segments)
    {
        var outline = new List<Vector2>(segments);
        for (int i = 0; i < segments; i++)
        {
            float angle = i * 2 * Mathf.PI / segments;
            outline.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
        return outline;
    }

    private static Transform Child(string label, Transform parent)
    {
        Transform child = new GameObject(label).transform;
        child.SetParent(parent, false);
        return child;
    }

    private void OnDestroy() => ReleaseGeometry();

    private void ReleaseGeometry()
    {
        if (assembly)
        {
            assembly.gameObject.SetActive(false);
            Destroy(assembly.gameObject);
        }
        foreach (Mesh mesh in meshes) Destroy(mesh);
        meshes.Clear();
        if (fallbackStone) Destroy(fallbackStone);
        assembly = rotor = null;
        fallbackStone = null;
    }
}
