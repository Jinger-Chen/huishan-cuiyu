using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class GardenWaterSparks : MonoBehaviour
{
    [SerializeField] private Material sparkMaterial;
    [SerializeField, Range(0, 2)] private float brightness = 1.06f;
    private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");
    private Mesh particles, fallSurface;

    public void Bind(Material material) => sparkMaterial = material;

    public void SetGuideBrightness(float amount)
    {
        brightness = amount;
        var state = new MaterialPropertyBlock();
        MeshRenderer drawing = GetComponent<MeshRenderer>();
        drawing.GetPropertyBlock(state);
        state.SetFloat(BrightnessId, amount);
        drawing.SetPropertyBlock(state);
    }

    private static void SetPath(Renderer drawing)
    {
        var state = new MaterialPropertyBlock();
        drawing.GetPropertyBlock(state);
        state.SetFloat("_StreamLength",GardenFallSurface.Length);
        state.SetFloat("_LipDistance",GardenFallSurface.LipDistance);
        state.SetVector("_Impact",GardenFallSurface.Impact);
        state.SetVector("_Spring",GardenFallSurface.Eye);
        drawing.SetPropertyBlock(state);
    }

    private void Start()
    {
        if (!sparkMaterial) return;
        MeshRenderer drawing = GetComponent<MeshRenderer>();
        drawing.sharedMaterial = sparkMaterial;
        drawing.shadowCastingMode = ShadowCastingMode.Off;
        drawing.receiveShadows = false;
        SetPath(drawing);
        SetGuideBrightness(brightness);
        particles = MakeWaterMesh();
        GetComponent<MeshFilter>().sharedMesh = particles;
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        foreach (MeshRenderer candidate in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (!candidate.sharedMaterial || candidate.sharedMaterial.shader.name != "Huishan/Falls") continue;
            fallSurface = GardenFallSurface.Create();
            candidate.GetComponent<MeshFilter>().sharedMesh = fallSurface;
            candidate.gameObject.layer = gameObject.layer;
            SetPath(candidate);
            Debug.Log($"WATER CONTINUOUS STREAM: {GardenFallSurface.RowCount} rows, lip {GardenFallSurface.LipDistance:F3}, length {GardenFallSurface.Length:F3}");
            return;
        }
        Debug.LogWarning("Missing waterfall backing in the water garden.");
    }

    private static Mesh MakeWaterMesh()
    {
        const int strands = 16;
        int rows = GardenFallSurface.RowCount;
        var random = new System.Random(48);
        float Random01() => (float)random.NextDouble();
        // Only a few glints at the eye; keep the splash and low eddies at the foot.
        int[] counts = { 14, 196, 128 };
        int capacity = 4*(counts[0]+counts[1]+counts[2]) + 2*rows*strands;
        var positions = new List<Vector3>(capacity);
        var tangents = new List<Vector3>(capacity);
        var corners = new List<Vector2>(capacity);
        var seeds = new List<Vector4>(capacity);
        var variants = new List<Vector4>(capacity);
        var indices = new List<int>();
        Vector2[] quad = { new(-1,-1), new(1,-1), new(1,1), new(-1,1) };
        for (int group = 0; group < counts.Length; group++)
        for (int i = 0; i < counts[group]; i++)
        {
            int first = positions.Count;
            var seed = new Vector4(Random01(),Random01(),Random01(),Random01());
            var variant = new Vector4(group+1,i,Random01(),Random01());
            foreach (var corner in quad)
            {
                positions.Add(group == 0 ? GardenFallSurface.Eye : GardenFallSurface.Impact);
                tangents.Add(Vector3.up);
                corners.Add(corner);
                seeds.Add(seed);
                variants.Add(variant);
            }
            indices.Add(first); indices.Add(first+1); indices.Add(first+2);
            indices.Add(first); indices.Add(first+2); indices.Add(first+3);
        }

        // A line is a single strip, not two strokes meeting at the lip. Use the
        // arc coordinate for animation; keep small natural gaps between bundles.
        var line = new Vector3[rows];
        for (int strand = 0; strand < strands; strand++)
        {
            float lane = Mathf.Lerp(-.93f,.93f,(strand+.48f*Random01())/(strands-.52f));
            lane += .024f*Mathf.Sin(lane*11);
            var seed = new Vector4(Random01(),lane,Random01(),Random01());
            var variant = new Vector4(4,strand,0,Random01());
            for (int row = 0; row < rows; row++)
            {
                float d = GardenFallSurface.Distance(row);
                float curl = .014f*Mathf.Sin(3*d + lane*4 + seed.x*2);
                line[row] = GardenFallSurface.Point(row,lane+curl,.015f+seed.z*.011f);
            }
            for (int row = 0; row < rows; row++)
            {
                int first = positions.Count;
                float d = GardenFallSurface.Distance(row);
                Vector3 tangent = (line[Mathf.Min(rows-1,row+1)]-line[Mathf.Max(0,row-1)]).normalized;
                for (int side = -1; side <= 1; side+=2)
                {
                    positions.Add(line[row]); tangents.Add(tangent);
                    corners.Add(new Vector2(side,d)); seeds.Add(seed); variants.Add(variant);
                }
                if (row == 0) continue;
                indices.Add(first-2); indices.Add(first-1); indices.Add(first+1);
                indices.Add(first-2); indices.Add(first+1); indices.Add(first);
            }
        }
        var mesh = new Mesh { name = "Spring · unbroken silk currents and pool spray" };
        mesh.SetVertices(positions);
        mesh.SetNormals(tangents);
        mesh.SetUVs(0,corners);
        mesh.SetUVs(1,seeds);
        mesh.SetUVs(2,variants);
        mesh.SetTriangles(indices,0,false);
        Vector3 lower = GardenFallSurface.Impact + new Vector3(-1.65f,-.16f,-2.1f);
        Vector3 upper = GardenFallSurface.Eye + new Vector3(1.95f,.58f,.55f);
        mesh.bounds = new Bounds((lower+upper)*.5f,upper-lower);
        mesh.UploadMeshData(true);
        return mesh;
    }

    private void OnDestroy()
    {
        if (particles) Destroy(particles);
        if (fallSurface) Destroy(fallSurface);
    }
}
