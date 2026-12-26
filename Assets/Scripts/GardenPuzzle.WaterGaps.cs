using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GardenPuzzle
{
    private WaterGap waterFrontGap, waterBackGap, waterUpperGap;

    private void ConfigureWaterGaps()
    {
        // The longitudinal cuts land in the seams between whole treads.
        // Widths include the full stair and the rail attached to the moving span.
        waterFrontGap = CutWaterGap("池岸斷橋", new Vector3(.657f, 1.610f, -.558f), Vector3.right,
            .282f, .665f, -.36f, .43f, -.621f, .37f);
        waterBackGap = CutWaterGap("背坡斷橋", new Vector3(-3.1345f, .890f, -2.84f), Vector3.left,
            .2075f, .63f, -.33f, .43f, .485f, .34f);
        waterUpperGap = CutWaterGap("亭側斷橋", new Vector3(-2.845f, 2.766f, .615f), Vector3.forward,
            .212f, .61f, -.35f, .42f, .562f, .295f);
        ClearWaterLookoutInlays();
    }

    private void UpdateWaterGaps(bool immediate = false)
    {
        bool connected = solved && visibleWater != WaterLayer.Pond;
        waterFrontGap.SetConnected(connected, immediate);
        waterBackGap.SetConnected(connected, immediate);
        waterUpperGap.SetConnected(connected, immediate);
    }

    private void TickWaterGaps()
    {
        bool frontWasReady = waterFrontGap.Ready;
        const float stepSpeed = 1.46f * TrailRevealSpeed;
        waterFrontGap.Tick(stepSpeed);
        if (!frontWasReady && waterFrontGap.Ready)
        {
            UpdateWaterRoutes();
            if (at == station) ShowRouteFeedback("池岸石階接好了。循白點往上走。", 3.3f);
        }
        waterBackGap?.Tick(stepSpeed);
        waterUpperGap?.Tick(stepSpeed);
    }

    private sealed class WaterGap
    {
        internal readonly Vector3 Center;
        private readonly List<GameObject> drawn = new();
        private readonly List<MeshCollider> solid = new();
        private readonly List<Transform> roots = new();
        private readonly Vector3 along, across;
        private readonly Vector3 lower, upper;
        private readonly float grade, testWidth;
        private float progress, target;
        private bool wasReady;

        internal WaterGap(Vector3 center, Vector3 forward, float length, float width, float low, float high,
            float grade, float testWidth)
        {
            Center = center;
            along = forward.normalized;
            across = Vector3.Cross(Vector3.up, along);
            lower = new Vector3(-length, low, -width);
            upper = new Vector3(length, high, width);
            this.grade = grade;
            this.testWidth = testWidth;
        }

        internal bool Ready => target > .5f && progress >= 1f && solid.Count != 0;

        internal Vector3 Project(Vector3 world)
        {
            Vector3 point = world - Center;
            float run = Vector3.Dot(point, along);
            return new Vector3(run, point.y - run * grade, Vector3.Dot(point, across));
        }

        internal Vector3 Outward(int plane)
        {
            Vector3 axis = (plane / 2) switch
            {
                0 => along,
                1 => (Vector3.up - along * grade).normalized,
                _ => across
            };
            return plane % 2 == 0 ? -axis : axis;
        }

        internal bool Overlaps(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 first = Vector3.Min(a, Vector3.Min(b, c));
            Vector3 last = Vector3.Max(a, Vector3.Max(b, c));
            return first.x < upper.x && first.y < upper.y && first.z < upper.z &&
                last.x > lower.x && last.y > lower.y && last.z > lower.z;
        }

        internal float SignedDistance(Vector3 point, int plane)
        {
            int axis = plane / 2;
            return plane % 2 == 0 ? point[axis] - lower[axis] : upper[axis] - point[axis];
        }

        internal void Add(GameObject piece, MeshCollider collider)
        {
            roots.Add(piece.transform);
            if (collider) solid.Add(collider);
            else drawn.Add(piece);
        }

        // Some missing treads belong to the old bank. Include just their
        // visible halves in the new layer. Contact stays off until Ready.
        internal void PreviewTreads(HashSet<Renderer> draws, bool show = true)
        {
            foreach (var slab in drawn)
            {
                if (show)
                {
                    slab.transform.localPosition = Vector3.zero;
                    slab.SetActive(true);
                }
                draws.Add(slab.GetComponent<MeshRenderer>());
            }
        }

        internal void SetConnected(bool value, bool immediate)
        {
            target = value ? 1 : 0;
            if (immediate) progress = target;
            Paint();
        }

        internal void Tick(float speed = 2.7f)
        {
            if (progress == target) return;
            progress = Mathf.MoveTowards(progress, target, speed * Time.deltaTime);
            Paint();
        }

        private void Paint()
        {
            Vector3 offset = Vector3.down * ((1 - Mathf.SmoothStep(0,1,progress)) * .91f);
            foreach (Transform piece in roots) piece.localPosition = offset;
            foreach (GameObject piece in drawn) piece.SetActive(progress > .008f);
            bool ready = Ready;
            if (wasReady == ready) return;
            wasReady = ready;
            foreach (MeshCollider collider in solid) collider.enabled = ready;
        }

        internal bool HasSupport(bool expectedOpen)
        {
            if (solid.Count == 0 || Ready != expectedOpen || drawn.Count == 0) return false;
            Physics.SyncTransforms();
            for (int side = -1; side <= 1; side++)
            {
                const float treadOffset = -.075f;
                Vector3 point = Center + across * (testWidth * side) + along * treadOffset + Vector3.up * (grade * treadOffset);
                bool hasFloor = Physics.Raycast(point + Vector3.up * .10f, Vector3.down,
                    out RaycastHit hit, .20f, 1, QueryTriggerInteraction.Ignore);
                if (expectedOpen ? !hasFloor || hit.normal.y < .65f ||
                    hit.collider is not MeshCollider slab || !solid.Contains(slab) : hasFloor && hit.normal.y > .65f)
                {
                    Debug.LogError($"GARDEN BRIDGE at {Center}: edge {side}, connected={expectedOpen}, support={hit.collider}, point={hit.point:F3}, normal={hit.normal:F3}");
                    return false;
                }
            }
            return true;
        }
    }

    private static bool IsWaterGapStone(string label) =>
        label == "Solid | 05｜统一尺度石阶" || label == "Solid | 05 上下山径 · 暖石折阶" ||
        label == "Solid | 05 归合阶｜随踏宽调整的透孔栏" ||
        label == "Solid | 转台侧收边" || label == "Solid | 转台与踏步拼缝";

    private WaterGap CutWaterGap(string name, Vector3 center, Vector3 direction,
        float halfLength, float halfWidth, float bottom, float top, float grade, float testWidth,
        System.Predicate<string> includesStone = null)
    {
        includesStone ??= IsWaterGapStone;
        var gap = new WaterGap(center, direction, halfLength, halfWidth, bottom, top, grade, testWidth);
        Transform renderGroup = GameObject.Find("Garden · real-time island geometry").transform;
        Transform physicsGroup = GameObject.Find("Garden · original collision mesh").transform;
        foreach (Transform source in renderGroup)
        {
            if (!includesStone(source.name) || !source.TryGetComponent(out MeshFilter filter) ||
                !source.TryGetComponent(out MeshRenderer renderer) ||
                !SplitWaterGapMesh(filter.sharedMesh, source, gap, true, out Mesh stable, out Mesh moving)) continue;
            var slab = new GameObject(name + " · 活動石面") { layer = source.gameObject.layer };
            slab.transform.SetParent(source, false);
            slab.AddComponent<MeshFilter>().sharedMesh = moving;
            var drawing = slab.AddComponent<MeshRenderer>();
            drawing.sharedMaterials = renderer.sharedMaterials;
            drawing.shadowCastingMode = renderer.shadowCastingMode;
            drawing.receiveShadows = renderer.receiveShadows;
            filter.sharedMesh = stable;
            gap.Add(slab, null);
        }
        foreach (Transform source in physicsGroup)
        {
            if (!includesStone(source.name) || !source.TryGetComponent(out MeshCollider origin) ||
                !SplitWaterGapMesh(origin.sharedMesh, source, gap, false, out Mesh stable, out Mesh moving)) continue;
            var slab = new GameObject(name + " · 踏面碰撞") { layer = source.gameObject.layer };
            slab.transform.SetParent(source, false);
            var collision = slab.AddComponent<MeshCollider>();
            collision.enabled = false;
            collision.cookingOptions = origin.cookingOptions;
            collision.sharedMesh = moving;
            origin.sharedMesh = stable;
            gap.Add(slab, collision);
        }
        return gap;
    }

    private void ClearWaterLookoutInlays()
    {
        Transform drawings = GameObject.Find("Garden · real-time island geometry").transform;
        // Both stone meshes contribute thin raised lines on the same lookout floor.
        RemoveWaterLookoutInlays(drawings.Find("Solid | 石阶、转台与外侧石栏"), new[]
        {
            LookoutInlay(-1.067f, -.143f, 4.9575f, 4.9635f),
            LookoutInlay(-.6989f, -.6929f, 4.144f, 5.777f),
            LookoutInlay(-.3858f, -.3798f, 4.144f, 5.777f)
        });
        RemoveWaterLookoutInlays(drawings.Find("Solid | 05 精修｜背坡岩床与石台收边"), new[]
        {
            LookoutInlay(-1.078f, -.132f, 4.85386f, 4.86086f),
            LookoutInlay(-1.078f, -.132f, 5.43832f, 5.44532f),
            LookoutInlay(-.5681f, -.5611f, 4.132f, 5.44182f)
        });
    }

    private static Bounds LookoutInlay(float minX, float maxX, float minZ, float maxZ)
    {
        var bounds = new Bounds();
        bounds.SetMinMax(new Vector3(minX, 4.444f, minZ), new Vector3(maxX, 4.4516f, maxZ));
        bounds.Expand(.0004f);
        return bounds;
    }

    private void RemoveWaterLookoutInlays(Transform source, Bounds[] inlays)
    {
        if (!source || !source.TryGetComponent(out MeshFilter filter)) return;
        Mesh original = filter.sharedMesh;
        Vector3[] positions = original.vertices;
        int[] triangles = original.triangles;
        var kept = new List<int>(triangles.Length);
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            bool inlay = false;
            foreach (Bounds strip in inlays)
            {
                if (!strip.Contains(positions[a]) || !strip.Contains(positions[b]) || !strip.Contains(positions[c]))
                    continue;
                inlay = true;
                break;
            }
            if (inlay) continue;
            kept.Add(a);
            kept.Add(b);
            kept.Add(c);
        }
        if (kept.Count == triangles.Length) return;
        Mesh cleaned = Instantiate(original);
        cleaned.SetTriangles(kept, 0);
        filter.sharedMesh = cleaned;
        mechanismMeshes.Add(cleaned);
    }

    private bool SplitWaterGapMesh(Mesh mesh, Transform from, WaterGap gap, bool capCuts, out Mesh stable, out Mesh moving)
    {
        stable = moving = null;
        if (!mesh || !mesh.isReadable || mesh.subMeshCount != 1) return false;
        Vector3[] vertices = mesh.vertices, normals = mesh.normals;
        Color[] colors = mesh.colors;
        Vector2[] uv = mesh.uv;
        if (Chapter == 1 && from.name == "Solid | 06 建筑 · 知鱼石桥") SeatBridgePiers(vertices);
        var points = new GapVertex[vertices.Length];
        for (int i = 0; i < points.Length; i++)
        {
            Vector3 position = vertices[i];
            points[i] = new GapVertex(position, gap.Project(from.TransformPoint(position)),
                normals.Length == points.Length ? normals[i] : Vector3.up,
                colors.Length == points.Length ? colors[i] : Color.white,
                uv.Length == points.Length ? uv[i] : Vector2.zero);
        }

        var kept = new GapBuffer();
        var sliced = new GapBuffer();
        // End faces are reconstructed from the clipped surface edges, sharing the baked geometry's color.
        GapSection[] sections = capCuts ? new[] { new GapSection(), new GapSection(), new GapSection(),
            new GapSection(), new GapSection(), new GapSection() } : null;
        var inside = new List<GapVertex>(10);
        var outside = new List<GapVertex>(10);
        var joined = new List<GapVertex>(10);
        int[] faces = mesh.triangles;
        for (int index = 0; index < faces.Length; index += 3)
        {
            GapVertex a = points[faces[index]], b = points[faces[index + 1]], c = points[faces[index + 2]];
            if (!gap.Overlaps(a.projected, b.projected, c.projected))
            {
                kept.Face(a, b, c);
                continue;
            }
            inside.Clear();
            inside.Add(a);
            inside.Add(b);
            inside.Add(c);
            for (int plane = 0; plane < 6 && inside.Count > 2; plane++)
            {
                outside.Clear();
                joined.Clear();
                GapVertex last = inside[^1];
                float d = gap.SignedDistance(last.projected, plane);
                foreach (GapVertex next in inside)
                {
                    float e = gap.SignedDistance(next.projected, plane);
                    if ((d < 0) != (e < 0))
                    {
                        GapVertex crossing = GapVertex.Blend(last, next, d / (d - e));
                        outside.Add(crossing);
                        joined.Add(crossing);
                    }
                    if (e < 0) outside.Add(next);
                    else joined.Add(next);
                    last = next;
                    d = e;
                }
                kept.Polygon(outside);
                (inside, joined) = (joined, inside);
            }
            sliced.Polygon(inside);
            if (sections == null || inside.Count < 3) continue;
            for (int plane = 0; plane < sections.Length; plane++)
            {
                for (int j = 0; j < inside.Count; j++)
                {
                    GapVertex start = inside[j], end = inside[(j + 1) % inside.Count];
                    if (Mathf.Abs(gap.SignedDistance(start.projected, plane)) < .00008f &&
                        Mathf.Abs(gap.SignedDistance(end.projected, plane)) < .00008f)
                        sections[plane].Edge(start, end);
                }
            }
        }
        if (sliced.Count == 0) return false;

        if (sections != null)
            for (int plane = 0; plane < sections.Length; plane++)
                sections[plane].Cap(kept, sliced, from.InverseTransformDirection(gap.Outward(plane)));

        stable = kept.Make(mesh.name + " · 固定");
        moving = sliced.Make(mesh.name + " · 收放");
        mechanismMeshes.Add(stable);
        mechanismMeshes.Add(moving);
        return true;
    }

    private readonly struct GapVertex
    {
        internal readonly Vector3 point, projected, normal;
        internal readonly Color color;
        internal readonly Vector2 uv;

        internal GapVertex(Vector3 point, Vector3 projected, Vector3 normal, Color color, Vector2 uv)
        {
            this.point = point;
            this.projected = projected;
            this.normal = normal;
            this.color = color;
            this.uv = uv;
        }

        internal GapVertex EndFace(Vector3 facing) => new(point, projected, facing,
            new Color(color.r * .83f, color.g * .83f, color.b * .83f, color.a), uv);

        internal static GapVertex Blend(GapVertex a, GapVertex b, float t) =>
            new(Vector3.LerpUnclamped(a.point,b.point,t), Vector3.LerpUnclamped(a.projected,b.projected,t),
                Vector3.LerpUnclamped(a.normal,b.normal,t).normalized, Color.LerpUnclamped(a.color,b.color,t),
                Vector2.LerpUnclamped(a.uv,b.uv,t));
    }

    private sealed class GapSection
    {
        private readonly Dictionary<(Vector3Int, Vector3Int), (GapVertex from, GapVertex to)> edges = new();

        private static Vector3Int Key(GapVertex v) => Vector3Int.RoundToInt(v.projected * 8000f);

        internal void Edge(GapVertex from, GapVertex to)
        {
            Vector3Int a = Key(from), b = Key(to);
            if (a == b) return;
            if (edges.Remove((b, a))) return;
            edges.TryAdd((a, b), (from, to));
        }

        internal void Cap(GapBuffer kept, GapBuffer moving, Vector3 normal)
        {
            var pending = new List<(GapVertex from, GapVertex to)>(edges.Values);
            Vector3 reference = Mathf.Abs(normal.y) > .8f ? Vector3.forward : Vector3.up;
            Vector3 right = Vector3.Cross(reference, normal).normalized;
            Vector3 up = Vector3.Cross(normal, right);
            while (pending.Count > 0)
            {
                var first = pending[^1];
                pending.RemoveAt(pending.Count - 1);
                var contour = new List<GapVertex> { first.from };
                Vector3Int start = Key(first.from);
                GapVertex end = first.to;
                while (Key(end) != start)
                {
                    contour.Add(end);
                    Vector3Int point = Key(end);
                    int next = pending.FindIndex(edge => Key(edge.from) == point || Key(edge.to) == point);
                    if (next < 0) break;
                    var edge = pending[next];
                    pending.RemoveAt(next);
                    end = Key(edge.from) == point ? edge.to : edge.from;
                }
                if (Key(end) == start && contour.Count >= 3) Fill(contour, kept, moving, normal, right, up);
            }
        }

        private static void Fill(List<GapVertex> contour, GapBuffer kept, GapBuffer moving, Vector3 normal,
            Vector3 right, Vector3 up)
        {
            var points = new List<Vector2>(contour.Count);
            foreach (GapVertex vertex in contour)
                points.Add(new Vector2(Vector3.Dot(vertex.point, right), Vector3.Dot(vertex.point, up)));
            float area = 0;
            for (int i = 0; i < points.Count; i++)
                area += Cross(points[i], points[(i + 1) % points.Count]);
            if (Mathf.Abs(area) < .000001f) return;
            if (area < 0)
            {
                contour.Reverse();
                points.Reverse();
            }

            while (points.Count > 2)
            {
                bool clipped = false;
                for (int i = 0; i < points.Count; i++)
                {
                    int previous = (i + points.Count - 1) % points.Count;
                    int next = (i + 1) % points.Count;
                    Vector2 a = points[previous], b = points[i], c = points[next];
                    float turn = Cross(b - a, c - b);
                    if (turn < -.0000001f) continue;
                    if (turn > .0000001f)
                    {
                        bool occupied = points.Exists(p => p != a && p != b && p != c &&
                            Cross(b - a, p - a) > .0000001f && Cross(c - b, p - b) > .0000001f &&
                            Cross(a - c, p - c) > .0000001f);
                        if (occupied) continue;
                        GapVertex v = contour[previous], w = contour[i], x = contour[next];
                        moving.Face(v.EndFace(normal), w.EndFace(normal), x.EndFace(normal));
                        kept.Face(x.EndFace(-normal), w.EndFace(-normal), v.EndFace(-normal));
                    }
                    points.RemoveAt(i);
                    contour.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }

    private sealed class GapBuffer
    {
        private readonly List<Vector3> positions = new(), normals = new();
        private readonly List<Vector2> uvs = new();
        private readonly List<Color> colors = new();
        private readonly List<int> faces = new();
        internal int Count => faces.Count;

        internal void Append(GapBuffer part)
        {
            int start = positions.Count;
            positions.AddRange(part.positions);
            normals.AddRange(part.normals);
            colors.AddRange(part.colors);
            uvs.AddRange(part.uvs);
            foreach (int index in part.faces) faces.Add(start + index);
        }

        internal void Polygon(List<GapVertex> polygon)
        {
            for (int i = 1; i < polygon.Count - 1; i++) Face(polygon[0], polygon[i], polygon[i+1]);
        }

        private void Vertex(GapVertex v)
        {
            faces.Add(positions.Count);
            positions.Add(v.point);
            normals.Add(v.normal);
            colors.Add(v.color);
            uvs.Add(v.uv);
        }

        internal void Face(GapVertex a, GapVertex b, GapVertex c)
        {
            if (Vector3.Cross(b.point-a.point,c.point-a.point).sqrMagnitude < 1e-12f) return;
            Vertex(a);
            Vertex(b);
            Vertex(c);
        }

        internal Mesh Make(string name)
        {
            var mesh = new Mesh { name = name, indexFormat = positions.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(positions);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
