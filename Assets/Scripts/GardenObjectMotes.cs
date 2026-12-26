using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GardenObjectMotes : MonoBehaviour
{
    public static readonly Color WarmGold = new(1f,.78f,.36f);

    [System.Serializable]
    public struct Emitter
    {
        public Vector3 center;
        public Vector3 spread;
        [ColorUsage(false, true)] public Color tint;
        [Min(0)] public int count;

        public Emitter(Vector3 center, Vector3 spread, Color tint, int count)
        {
            this.center = center;
            this.spread = spread;
            this.tint = tint;
            this.count = count;
        }
    }

    [SerializeField] private Material moteMaterial;
    [SerializeField] private Emitter[] emitters;

    private Mesh particles;

    public static void Attach(Transform parent, Material material, params Emitter[] emitters)
    {
        if (!material || emitters.Length == 0) return;
        var floatingLight = new GameObject("浮光粒子") { layer = 4 };
        floatingLight.transform.SetParent(parent,false);
        floatingLight.AddComponent<GardenObjectMotes>().Bind(material,emitters);
    }

    public void Bind(Material material, Emitter[] emitters)
    {
        moteMaterial = material;
        this.emitters = emitters;
        if (Application.isPlaying && isActiveAndEnabled) Rebuild();
    }

    private void OnEnable() => Rebuild();

    private void Rebuild()
    {
        ReleaseMesh();
        if (!moteMaterial || emitters == null || emitters.Length == 0) return;

        var filter = GetComponent<MeshFilter>();
        var drawing = GetComponent<MeshRenderer>();
        drawing.sharedMaterial = moteMaterial;
        drawing.shadowCastingMode = ShadowCastingMode.Off;
        drawing.receiveShadows = false;
        particles = BuildMesh();
        filter.sharedMesh = particles;
    }

    private Mesh BuildMesh()
    {
        int count = 0;
        foreach (Emitter emitter in emitters) count += Mathf.Max(0, emitter.count);
        if (count == 0) return null;

        var centers = new List<Vector3>(count * 4);
        var corners = new List<Vector2>(count * 4);
        var offsets = new List<Vector4>(count * 4);
        var motion = new List<Vector4>(count * 4);
        var colors = new List<Color>(count * 4);
        var triangles = new List<int>(count * 6);
        Vector2[] quad = { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) };
        var random = new System.Random(187);
        var bounds = new Bounds();

        foreach (Emitter emitter in emitters)
        {
            if (emitter.count <= 0) continue;
            Vector3 spread = new(Mathf.Abs(emitter.spread.x), Mathf.Abs(emitter.spread.y), Mathf.Abs(emitter.spread.z));
            // Include the complete drift envelope and the camera-facing quad.
            Vector3 halfSize = spread * 1.15f + Vector3.one * .052f;
            if (centers.Count == 0) bounds = new Bounds(emitter.center, halfSize * 2);
            else
            {
                bounds.Encapsulate(emitter.center - halfSize);
                bounds.Encapsulate(emitter.center + halfSize);
            }

            for (int i = 0; i < emitter.count; i++)
            {
                float elevation = (float)random.NextDouble() * 2 - 1;
                float azimuth = (float)random.NextDouble() * 2 * Mathf.PI;
                float radius = Mathf.Pow((float)random.NextDouble(), 1f / 3);
                float horizontal = Mathf.Sqrt(1 - elevation * elevation);
                Vector3 offset = new Vector3(horizontal * Mathf.Cos(azimuth), elevation,
                    horizontal * Mathf.Sin(azimuth)) * radius;
                var phase = new Vector4(offset.x, offset.y, offset.z, (float)random.NextDouble());
                var drift = new Vector4(spread.x, spread.y, spread.z, (float)random.NextDouble());
                int start = centers.Count;
                foreach (Vector2 corner in quad)
                {
                    centers.Add(emitter.center);
                    corners.Add(corner);
                    offsets.Add(phase);
                    motion.Add(drift);
                    colors.Add(emitter.tint);
                }

                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        var mesh = new Mesh { name = "Garden object motes" };
        if (centers.Count > ushort.MaxValue) mesh.indexFormat = IndexFormat.UInt32;
        mesh.SetVertices(centers);
        mesh.SetUVs(0, corners);
        mesh.SetUVs(1, offsets);
        mesh.SetUVs(2, motion);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0, false);
        mesh.bounds = bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }

    private void OnDisable() => ReleaseMesh();

    private void ReleaseMesh()
    {
        if (!particles) return;
        GetComponent<MeshFilter>().sharedMesh = null;
        Destroy(particles);
        particles = null;
    }
}
