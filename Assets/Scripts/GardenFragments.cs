using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Flat shards drift through the air around the garden. In the reference the
// ruin is ringed by tumbling white planes: irregular polygons with sharp
// broken edges, a few big ones and many small ones, catching the same
// porcelain light as the buildings. They are deliberately plain geometry,
// not modelled architecture — the shapes are the point, not the detail.
internal sealed class GardenFragments : MonoBehaviour
{
    // World-space envelopes matched to the exported architecture (not the
    // highest mesh, which can be a tree or the cave ridge).
    private static readonly FragmentLayout[] Layouts =
    {
        new(new Vector3(-.47f, 7.48f, 1.985f), 48, 2.64f, 2.64f, 1.18f, -2.45f, .22f, 1.25f, 2.26f),
        new(new Vector3(.28f, 1.03f, .42f), 46, 6.05f, 1.55f, 1.02f, .05f, 1.56f, .23f, .68f),
        new(new Vector3(.12f, 8.05f, 3.46f), 48, 2.97f, 2.38f, 1.08f, -3.10f, .16f, 1.25f, 2.24f),
        new(new Vector3(3.04f, 5.50f, 5.46f), 40, 1.92f, 1.62f, .94f, -1.90f, .16f, .86f, 1.44f),
    };
    private readonly struct FragmentLayout
    {
        public readonly Vector3 pivot;
        public readonly int count;
        public readonly float width, depth, spread, low, high, fadeStart, fadeEnd;

        public FragmentLayout(Vector3 pivot, int count, float width, float depth, float spread,
            float low, float high, float fadeStart, float fadeEnd)
        {
            this.pivot = pivot;
            this.count = count;
            this.width = width;
            this.depth = depth;
            this.spread = spread;
            this.low = low;
            this.high = high;
            this.fadeStart = fadeStart;
            this.fadeEnd = fadeEnd;
        }
    }

    private FragmentLayout layout;
    private int chapter;
    private readonly List<Transform> transforms = new();
    private readonly List<Vector3> origins = new();
    private readonly List<float> phases = new();
    private readonly List<float> spins = new();
    private readonly List<float> sizes = new();
    private Camera view;
    private Material material;
    private Transform rig;
    private Transform revealRoot;
    private float clock;

    internal void Bind(Camera camera, int garden)
    {
        view = camera;
        chapter = garden;
        layout = Layouts[chapter];
        Shader shader = Shader.Find(ArchitectureLook.ShaderName);
        if (!shader) throw new System.InvalidOperationException("The architecture glow shader is missing.");
        material = new Material(shader) { name = "Fragments · porcelain" };
        // Draw the opaque chips immediately after the porcelain capture.
        material.renderQueue = (int)RenderQueue.Geometry + 451;
        material.SetFloat("_IsFragment", 1f);
        material.SetFloat("_FragmentChroma", chapter == 0 ? 1.30f : 1f);
        var holder = new GameObject("碎片 · 殘構群");
        holder.layer = gameObject.layer;
        rig = holder.transform;
        rig.SetPositionAndRotation(layout.pivot, Quaternion.identity);
        // The broken bridge has residual masonry even before its span rises.
        // The water pavilion and later halls wait until their architecture appears.
        holder.SetActive(chapter == 1);
        for (int i = 0; i < layout.count; i++)
        {
            float height = Mathf.Lerp(layout.low, layout.high, Mathf.Repeat(i * .438579f + .23f, 1f));
            float spread = layout.spread * Mathf.Repeat(i * .7548777f + .17f, 1f);
            float angle = i * 2.399963f;
            Vector3 local;
            if (chapter == 1)
            {
                // Two offset lanes span the length of the low bridge, with a
                // few chips extending beyond each landing, not over the deck.
                float along = Mathf.Repeat((i / 2) * .618034f + (i % 2) * .21f, 1f);
                local = new Vector3(Mathf.Lerp(-layout.width, layout.width, along), height,
                    (i % 2 == 0 ? -1f : 1f) * (layout.depth + spread));
            }
            else
            {
                local = new Vector3(Mathf.Cos(angle) * (layout.width + spread), height,
                    Mathf.Sin(angle) * (layout.depth + spread));
            }
            var piece = new GameObject($"碎片 · 殘構 {i + 1:00}");
            piece.layer = gameObject.layer;
            piece.transform.SetParent(rig, false);
            piece.transform.localPosition = local;
            piece.transform.localRotation = Quaternion.Euler(
                (i * 47) % 360, (i * 73) % 360, (i * 29) % 360);
            // A few shards are large enough to read as a broken slab; most are
            // small chips that catch the light as they tumble.
            float size = i % 9 == 0 ? .38f : .13f + .035f * (i % 5);
            if (chapter == 3) size *= .80f;
            piece.transform.localScale = Vector3.one * size;
            piece.AddComponent<MeshFilter>().sharedMesh = BuildShard(i);
            var drawing = piece.AddComponent<MeshRenderer>();
            drawing.sharedMaterial = material;
            drawing.shadowCastingMode = ShadowCastingMode.Off;
            drawing.receiveShadows = false;
            drawing.lightProbeUsage = LightProbeUsage.Off;
            drawing.reflectionProbeUsage = ReflectionProbeUsage.Off;
            transforms.Add(piece.transform);
            origins.Add(local);
            phases.Add((i * 1.7f) % (Mathf.PI * 2f));
            spins.Add(.08f + .06f * (i % 4));
            sizes.Add(size);
        }
    }

    internal void RevealWith(Transform building) => revealRoot = building;

    private void LateUpdate()
    {
        if (!view || !rig) return;
        float reveal = chapter == 1 ? 1f : revealRoot && revealRoot.gameObject.activeInHierarchy
            ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.42f, 1f, revealRoot.localScale.y)) : 0f;
        if (rig.gameObject.activeSelf != (reveal > 0f)) rig.gameObject.SetActive(reveal > 0f);
        if (reveal <= 0f) return;
        // The ring stays in world space as the camera orbits. Only its scale
        // eases in during the building's reveal, so it cannot cover the path.
        clock += Time.unscaledDeltaTime;
        Vector3 right = view.transform.right;
        Vector3 forward = view.transform.forward;
        for (int i = 0; i < transforms.Count; i++)
        {
            Transform piece = transforms[i];
            float phase = phases[i];
            // Each shard drifts on its own slow cycle and turns a little, so
            // the field never looks like a static prop placement.
            Vector3 origin = origins[i];
            Vector3 moved = origin + new Vector3(
                Mathf.Sin(clock * .21f + phase) * .12f,
                Mathf.Sin(clock * .33f + phase * 1.7f) * .16f,
                Mathf.Cos(clock * .18f + phase) * .12f);
            piece.localPosition = moved;
            // Keep the centre of the composition clear in foreground views.
            // For the bridge, protect the middle by the keeper but retain each bank.
            float side = Mathf.Abs(Vector3.Dot(right, moved));
            float depth = forward.x * moved.x + forward.z * moved.z;
            float visible = depth < 0 ? Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(layout.fadeStart, layout.fadeEnd, side)) : 1f;
            piece.localScale = Vector3.one * (sizes[i] * reveal * visible);
            piece.localRotation = Quaternion.Euler(
                (i * 47 + clock * spins[i] * 30f) % 360,
                (i * 73 + clock * spins[i] * 44f) % 360,
                (i * 29 + clock * spins[i] * 16f) % 360);
        }
    }

    // A shard is one irregular flat polygon with a broken edge, given just
    // enough thickness to catch a rim of light along its border.
    internal static Mesh BuildShard(int seed)
    {
        var shape = new Shards();
        int corners = 3 + seed % 4;
        float radius = .5f;
        var outline = new Vector3[corners];
        for (int i = 0; i < corners; i++)
        {
            float angle = i / (float)corners * Mathf.PI * 2f + (seed % 5) * .21f;
            // Each corner sits at its own distance, so the polygon reads as a
            // shape broken off a larger surface rather than a regular chip.
            float r = radius * (.52f + .62f * Mathf.Abs(Mathf.Sin(seed * 2.7f + i * 1.9f)));
            outline[i] = new Vector3(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r * .78f, 0);
        }
        shape.Plane(outline, seed);
        return shape.Finish();
    }

    private sealed class Shards
    {
        private static readonly Color Porcelain = Pigment(232, 241, 250);
        private static readonly Color PorcelainShade = Pigment(186, 205, 230);
        private static readonly Color PorcelainDeep = Pigment(142, 166, 202);
        private readonly List<Vector3> points = new();
        private readonly List<Color> colors = new();

        private static Color Pigment(byte r, byte g, byte b) => ((Color)new Color32(r, g, b, 255)).linear;

        private void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            points.Add(a); points.Add(b); points.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Face(a, b, c, color);
            Face(a, c, d, Color.Lerp(color, PorcelainDeep, .28f));
        }

        // The broken face of the shard, seen edge on. It is the surface that
        // gives the flat plane its thickness.
        internal void Plane(Vector3[] outline, int seed)
        {
            int count = outline.Length;
            float depth = .07f + .03f * (seed % 3);
            Vector3 centre = Vector3.zero;
            for (int i = 0; i < count; i++) centre += outline[i];
            centre /= count;
            // The front face is a fan from the middle, so the flat side keeps
            // one clean plane and one colour.
            for (int i = 0; i < count; i++)
            {
                int n = (i + 1) % count;
                Face(centre, outline[i], outline[n], Porcelain);
            }
            // The back face, turned away and a shade deeper.
            for (int i = 0; i < count; i++)
            {
                int n = (i + 1) % count;
                Face(centre - Vector3.forward * depth, outline[n] - Vector3.forward * depth,
                    outline[i] - Vector3.forward * depth, PorcelainShade);
            }
            // The rim shows the break: a narrow band of fresh, bright stone.
            for (int i = 0; i < count; i++)
            {
                int n = (i + 1) % count;
                Quad(outline[i], outline[n],
                    outline[n] - Vector3.forward * depth, outline[i] - Vector3.forward * depth,
                    PorcelainShade);
            }
        }

        internal Mesh Finish()
        {
            var mesh = new Mesh { name = "Fragment" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    private void OnDestroy()
    {
        foreach (Transform piece in transforms)
            if (piece) Destroy(piece.GetComponent<MeshFilter>()?.sharedMesh);
        if (rig) Destroy(rig.gameObject);
        if (material) Destroy(material);
    }
}
