using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GardenPuzzle
{
    private readonly List<LightCue> cues = new();
    private readonly List<(int stop, LightCue dot)> routeDots = new();
    private Material cueMaterial, stonePuzzleMaterial, dotMaterial;
    private Mesh dotMesh;
    private int pressedRouteDot = -1;

    private sealed class LightCue
    {
        internal readonly LineRenderer line;
        private readonly Renderer renderer;
        private readonly Camera camera;
        private readonly bool flat;
        private readonly MaterialPropertyBlock properties = new();
        private readonly Color color;
        private readonly float idle;
        private float pulseTime = float.NegativeInfinity;
        private bool steady;
        private bool visible = true;
        internal bool Showing => renderer.enabled;
        internal bool Flat => flat;
        internal Vector3 Position { get => renderer.transform.position; set => renderer.transform.position = value; }

        internal LightCue(Renderer renderer, Color color, float idle, Camera camera = null, bool flat = false)
        {
            this.renderer = renderer;
            line = renderer as LineRenderer;
            this.camera = camera;
            this.flat = flat;
            this.color = color;
            this.idle = idle;
            Update();
        }

        internal void Outline() => properties.SetFloat("_InkEdge",1f);
        internal void Pulse() => pulseTime = Time.unscaledTime;
        internal void Stay(bool value) => steady = value;
        internal void Visible(bool value) { visible = value; Update(); }

        internal void Update()
        {
            float t = (Time.unscaledTime - pulseTime) / 1.25f;
            renderer.enabled = visible && (idle > 0 || steady || t < 1);
            if (!renderer.enabled) return;
            if (camera)
            {
                float size = 2 * camera.orthographicSize * (flat ? 32f : 23f) / 900f;
                if (!flat) renderer.transform.rotation = camera.transform.rotation;
                renderer.transform.localScale = Vector3.one * (flat ? Mathf.Min(size, .34f) : size);
            }
            properties.SetColor("_Tint", color);
            properties.SetFloat("_Base", steady ? .83f : idle);
            properties.SetFloat("_Travel", t < 1 ? Mathf.Lerp(-.18f, 1.18f, t) : -2);
            properties.SetFloat("_Pulse", t < 1 ? Mathf.Clamp01(Mathf.Min(t * 9, (1 - t) * 12)) : 0);
            renderer.SetPropertyBlock(properties);
        }
    }

    private LightCue AddWayfindingDot(Vector3 position, Color color, float idle = 0, bool flat = false)
    {
        if (!dotMaterial)
        {
            dotMaterial = new Material(Shader.Find("Huishan/Wayfinding Dot"));
            if (Chapter == 2) dotMaterial.SetFloat("_InkEdge",1f);
            dotMesh = new Mesh { name = "Wayfinding dot" };
            dotMesh.vertices = new Vector3[] { new(-.5f, -.5f), new(-.5f, .5f), new(.5f, .5f), new(.5f, -.5f) };
            dotMesh.uv = new Vector2[] { new(0, 0), new(0, 1), new(1, 1), new(1, 0) };
            dotMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        }
        var mark = new GameObject(flat ? "石面光點" : "實心路標光點");
        mark.transform.SetParent(transform, false);
        mark.transform.SetPositionAndRotation(position, flat ? Quaternion.Euler(90, 0, 0) : Quaternion.identity);
        mark.AddComponent<MeshFilter>().sharedMesh = dotMesh;
        MeshRenderer renderer = mark.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = dotMaterial;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var cue = new LightCue(renderer, color, idle, View, flat);
        cues.Add(cue);
        return cue;
    }

    private LightCue AddStopDot(int stop, Color color, float idle = 0)
    {
        var dot = AddWayfindingDot(StoneMarkPosition(stops[stop].position), color, idle, flat: true);
        routeDots.Add((stop, dot));
        return dot;
    }

    private static void ShowRouteMark(LightCue mark, bool active)
    {
        mark.Stay(active);
        mark.Visible(active);
    }

    private static Vector3 StoneMarkPosition(Vector3 surface)
    {
        if (Physics.Raycast(surface + Vector3.up * .12f, Vector3.down, out RaycastHit hit, .25f,
            1, QueryTriggerInteraction.Ignore) && hit.normal.y > .60f)
            surface.y = hit.point.y;
        return surface + Vector3.up * .012f;
    }

    private bool RouteDotPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            pressedRouteDot = RouteDotAt(screen);
            return pressedRouteDot >= 0;
        }
        if (pressedRouteDot < 0) return false;
        if (phase < 2) return true;
        int stop = pressedRouteDot;
        pressedRouteDot = -1;
        if (phase == 2 && RouteDotAt(screen) == stop) GoTo(stop);
        return true;
    }

    private int RouteDotAt(Vector2 screen)
    {
        if (!View.pixelRect.Contains(screen)) return -1;
        int best = -1;
        float radius = Mathf.Max(12, View.pixelHeight * .019f);
        foreach (var (stop, dot) in routeDots)
        {
            if (!dot.Showing || stop == at) continue;
            Vector3 projected = View.WorldToScreenPoint(dot.Position);
            float distance = Vector2.Distance(screen, projected);
            if (projected.z <= 0 || distance >= radius || FindPath(stop) == null) continue;
            Ray ray = View.ScreenPointToRay(projected);
            float depth = Vector3.Dot(dot.Position - ray.origin, ray.direction);
            if (Physics.Raycast(ray, depth - (dot.Flat ? .023f : .10f), 1, QueryTriggerInteraction.Ignore)) continue;
            best = stop;
            radius = distance;
        }
        return best;
    }

    private LightCue AddCue(Vector3[] points, Color color, float width = .035f, float idle = .2f)
    {
        if (!cueMaterial) cueMaterial = new Material(Shader.Find("Huishan/Route Light"));
        var line = new GameObject("场景光提示").AddComponent<LineRenderer>();
        line.transform.SetParent(transform);
        line.sharedMaterial = cueMaterial;
        line.useWorldSpace = true;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.widthMultiplier = width;
        line.numCapVertices = 3;
        line.numCornerVertices = 2;
        line.textureMode = LineTextureMode.Stretch;
        line.positionCount = points.Length;
        line.SetPositions(points);
        var cue = new LightCue(line, color, idle);
        cues.Add(cue);
        return cue;
    }

    private void UpdateCues()
    {
        foreach (LightCue cue in cues) cue.Update();
    }

    private Transform PuzzleStone(string label, Vector3 position, Vector3 size, Color color)
    {
        if (!stonePuzzleMaterial)
        {
            stonePuzzleMaterial = new Material(Shader.Find("Standard"));
            stonePuzzleMaterial.SetFloat("_Glossiness", .19f);
        }
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = label;
        body.transform.SetParent(transform);
        body.transform.position = position;
        body.transform.localScale = size;
        Destroy(body.GetComponent<Collider>());
        Renderer draw = body.GetComponent<Renderer>();
        draw.sharedMaterial = stonePuzzleMaterial;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", color);
        draw.SetPropertyBlock(properties);
        return body.transform;
    }

    private Vector3 RaisedStop(int id, float height = .035f) => stops[id].position + Vector3.up * height;

    private static Vector3[] RingPoints(Vector3 center, float radius, int sides = 16)
    {
        var points = new Vector3[sides + 1];
        for (int i = 0; i <= sides; i++)
        {
            float a = Mathf.PI * 2 * i / sides;
            points[i] = center + new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
        }
        return points;
    }

}
