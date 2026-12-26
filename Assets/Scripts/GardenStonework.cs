using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Small moving stone pieces share the existing garden's depth buffer.
public sealed class GardenStonework : MonoBehaviour
{
    public Material stone, inlay, motes;
    public Vector3[] positions;
    public Vector3 dimensions = new(.7f, .2f, .55f);
    public Vector3 closedOffset = new(0, -.45f, 0);
    public float heading;
    private readonly List<Mesh> meshes = new();
    private Transform[] pieces;
    private float amount, target;
    private bool gate;
    public bool Ready => target > .5f && amount > .995f;

    private void Awake()
    {
        gate = dimensions.y > Mathf.Max(dimensions.x, dimensions.z);
        pieces = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var piece = new GameObject("机关石 " + (i + 1)).transform;
            piece.SetParent(transform, false);
            piece.rotation = Quaternion.Euler(0, heading, 0);
            pieces[i] = piece;
            if (gate) BuildGate(piece);
            else BuildTread(piece, i == 0 || i == positions.Length - 1);
        }
        Pose();
    }

    private void BuildTread(Transform piece, bool marked)
    {
        var courses = new GardenStoneMesh();
        var cap = new GardenStoneMesh();
        var marks = new GardenStoneMesh();
        GardenStoneMesh.Tread(courses, cap, Vector3.zero, dimensions);
        marks.CrossInlay(new Vector3(0, 0, dimensions.z * .23f), dimensions.x);
        meshes.Add(courses.Render(piece, "收边石基", stone, GardenStoneMesh.CourseTint));
        meshes.Add(cap.Render(piece, "倒角踏面", stone, Color.white));
        if (marked && inlay)
        {
            meshes.Add(marks.Render(piece, "嵌金线", inlay, Color.white));
            GardenObjectMotes.Attach(piece,motes,new GardenObjectMotes.Emitter(
                new Vector3(0,.075f,dimensions.z*.23f),new Vector3(dimensions.x*.48f,.09f,.14f),
                GardenObjectMotes.WarmGold,8));
        }
    }

    private void BuildGate(Transform piece)
    {
        var body = new GardenStoneMesh();
        var face = new GardenStoneMesh();
        var marks = new GardenStoneMesh();
        float front = -dimensions.z * .5f;
        body.Prism(Vector3.down * dimensions.y * .5f, dimensions, .028f, .012f);
        face.Prism(new Vector3(0, -dimensions.y * .5f, front), new Vector3(
            dimensions.x * .76f, dimensions.y * .78f, .031f), .015f, .005f);
        marks.Prism(new Vector3(0, -dimensions.y * .5f, front - .018f),
            new Vector3(.025f, dimensions.y * .49f, .010f), .003f);
        marks.Prism(new Vector3(0, -dimensions.y * .25f, front - .018f),
            new Vector3(dimensions.x * .23f, .026f, .010f), .003f);
        meshes.Add(body.Render(piece, "闸板石基", stone, GardenStoneMesh.CourseTint));
        meshes.Add(face.Render(piece, "浅浮雕闸面", stone, Color.white));
        if (inlay)
        {
            meshes.Add(marks.Render(piece, "闸面金线", inlay, Color.white));
            GardenObjectMotes.Attach(piece,motes,new GardenObjectMotes.Emitter(
                new Vector3(0,-dimensions.y*.43f,front-.11f),new Vector3(.18f,dimensions.y*.34f,.14f),
                GardenObjectMotes.WarmGold,10));
        }
    }

    public void SetOpen(bool open, bool instant)
    {
        target = open ? 1 : 0;
        if (!instant) return;
        amount = target;
        Pose();
    }

    public void SetOpen(bool open) => SetOpen(open, false);

    private void Update()
    {
        if (amount == target) return;
        amount = Mathf.MoveTowards(amount, target, Time.deltaTime * 1.45f);
        Pose();
    }

    private void Pose()
    {
        for (int i = 0; i < pieces.Length; i++)
        {
            float stagger = i * .18f / Mathf.Max(1, pieces.Length - 1);
            float local = Mathf.InverseLerp(stagger, .82f + stagger, amount);
            pieces[i].position = positions[i] + Vector3.Lerp(closedOffset, Vector3.zero, Mathf.SmoothStep(0, 1, local));
        }
    }

    public bool TryTreadHeight(Vector3 foot, out float height)
    {
        height = float.NegativeInfinity;
        if (gate || !Ready) return false;
        foreach (Transform step in pieces)
        {
            Vector3 offset = step.InverseTransformPoint(foot);
            if (Mathf.Abs(offset.x) >= dimensions.x * .5f ||
                Mathf.Abs(offset.z) >= dimensions.z * .5f || Mathf.Abs(offset.y) > .22f) continue;
            height = Mathf.Max(height, step.position.y);
        }
        return !float.IsNegativeInfinity(height);
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in meshes) Destroy(mesh);
    }
}

// The moving steps, turntable bridge and collecting platform use the same dressed stone profile.
internal sealed class GardenStoneMesh
{
    internal static readonly Color CourseTint = new(.76f, .83f, .89f);
    private readonly List<Vector3> vertices = new();
    private readonly List<int> triangles = new();

    internal static void Tread(GardenStoneMesh courses, GardenStoneMesh cap, Vector3 top, Vector3 size)
    {
        float lip = Mathf.Min(.075f, size.y * .42f);
        float bed = size.y - lip;
        courses.Prism(top + Vector3.down * (lip + bed * .5f),
            new Vector3(size.x * .94f, bed, size.z * .95f), .032f);
        cap.Prism(top + Vector3.down * (lip * .5f), new Vector3(size.x, lip, size.z), .032f,
            Mathf.Min(.014f, lip * .3f));
    }

    internal void CrossInlay(Vector3 top, float treadWidth)
    {
        Prism(top + Vector3.up * .004f, new Vector3(treadWidth * .55f, .008f, .034f), .008f);
    }

    internal void Prism(Vector3 center, Vector3 size, float corner, float bevel = 0)
    {
        Vector3 half = size * .5f;
        float cut = Mathf.Min(corner, Mathf.Min(half.x, half.z) * .92f);
        Vector2[] rim =
        {
            new(-half.x + cut, -half.z), new(half.x - cut, -half.z),
            new(half.x, -half.z + cut), new(half.x, half.z - cut),
            new(half.x - cut, half.z), new(-half.x + cut, half.z),
            new(-half.x, half.z - cut), new(-half.x, -half.z + cut)
        };

        float reducedX = 1 - bevel / half.x;
        float reducedZ = 1 - bevel / half.z;
        Vector3 roof = center + Vector3.up * half.y;
        Vector3 foot = center + Vector3.down * half.y;
        for (int i = 0; i < rim.Length; i++)
        {
            Vector2 a = rim[i];
            Vector2 b = rim[(i + 1) % rim.Length];
            Vector3 lowerA = foot + new Vector3(a.x, 0, a.y);
            Vector3 lowerB = foot + new Vector3(b.x, 0, b.y);
            Vector3 wallA = roof + new Vector3(a.x, -bevel, a.y);
            Vector3 wallB = roof + new Vector3(b.x, -bevel, b.y);
            Vector3 upperA = roof + new Vector3(a.x * reducedX, 0, a.y * reducedZ);
            Vector3 upperB = roof + new Vector3(b.x * reducedX, 0, b.y * reducedZ);
            Face(lowerA, wallA, wallB, lowerB);
            if (bevel > 0) Face(wallA, upperA, upperB, wallB);
            Face(roof, upperB, upperA);
            Face(foot, lowerA, lowerB);
        }
    }

    internal void Profile(IReadOnlyList<Vector2> outline, float top, float thickness, float bevel)
    {
        Vector3 roof = Vector3.up * top;
        Vector3 foot = roof - Vector3.up * thickness;
        for (int i = 0; i < outline.Count; i++)
        {
            Vector2 a = outline[i];
            Vector2 b = outline[(i + 1) % outline.Count];
            Vector2 insetA = Vector2.MoveTowards(a, Vector2.zero, bevel);
            Vector2 insetB = Vector2.MoveTowards(b, Vector2.zero, bevel);
            Vector3 lowerA = foot + new Vector3(a.x, 0, a.y);
            Vector3 lowerB = foot + new Vector3(b.x, 0, b.y);
            Vector3 wallA = roof + new Vector3(a.x, -bevel, a.y);
            Vector3 wallB = roof + new Vector3(b.x, -bevel, b.y);
            Vector3 upperA = roof + new Vector3(insetA.x, 0, insetA.y);
            Vector3 upperB = roof + new Vector3(insetB.x, 0, insetB.y);
            Face(lowerA, wallA, wallB, lowerB);
            if (bevel > 0) Face(wallA, upperA, upperB, wallB);
            Face(roof, upperB, upperA);
            Face(foot, lowerA, lowerB);
        }
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c)
    {
        int start = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(start);
        triangles.Add(start + 1);
        triangles.Add(start + 2);
    }

    private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        Face(a, b, c);
        Face(a, c, d);
    }

    internal Mesh Render(Transform parent, string label, Material material, Color tint)
    {
        var child = new GameObject(label);
        child.transform.SetParent(parent, false);
        var mesh = new Mesh { name = label };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = child.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        if (material && material.HasProperty("_Color") && tint != Color.white)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", material.color * tint);
            renderer.SetPropertyBlock(properties);
        }
        return mesh;
    }
}
