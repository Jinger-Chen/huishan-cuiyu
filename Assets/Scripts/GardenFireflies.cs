using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class GardenFireflies : MonoBehaviour
{
    private const string FireflyShader = "Huishan/Fireflies";

    private readonly struct Cluster
    {
        internal readonly Vector3 Center, Spread;
        internal readonly int Count;

        internal Cluster(Vector3 center, Vector3 spread, int count)
        {
            Center = center;
            Spread = spread;
            Count = count;
        }
    }

    // Each cluster hovers above a planted bank or ledge measured in its own garden.
    private static readonly Cluster[][] PerGarden =
    {
        new Cluster[]
        {
            new(new(2.08f, .99f, -3.70f), new(.61f, .28f, .55f), 6),
            new(new(.73f, 1.98f, -.30f), new(.49f, .36f, .42f), 5),
            new(new(-2.26f, 1.86f, -1.74f), new(.64f, .33f, .42f), 6),
            new(new(-4.29f, 4.24f, 1.34f), new(.61f, .30f, .49f), 4)
        },
        new Cluster[]
        {
            new(new(4.04f, .55f, -3.34f), new(.62f, .26f, .50f), 6),
            new(new(-4.62f, .65f, -3.25f), new(.49f, .24f, .48f), 6),
            new(new(-3.93f, 1.44f, 1.82f), new(.78f, .38f, .57f), 5),
            new(new(5.72f, 4.14f, 5.35f), new(.43f, .30f, .48f), 4)
        },
        new Cluster[]
        {
            new(new(2.42f, 1.18f, -4.76f), new(.60f, .31f, .53f), 5),
            new(new(-3.72f, .72f, -1.96f), new(.52f, .27f, .67f), 6),
            new(new(-4.72f, 3.40f, .99f), new(.68f, .32f, .55f), 6),
            new(new(3.68f, 4.25f, 2.04f), new(.58f, .34f, .43f), 4)
        },
        new Cluster[]
        {
            new(new(-.65f, 1.49f, -2.62f), new(.61f, .37f, .50f), 6),
            new(new(3.90f, 3.80f, 4.13f), new(.49f, .27f, .45f), 5),
            new(new(-4.14f, 5.14f, 2.55f), new(.52f, .33f, .47f), 5),
            new(new(3.31f, 2.73f, 7.32f), new(.52f, .23f, .54f), 4)
        }
    };

    private static readonly Vector2[] Corners = { new(-1, -1), new(1, -1), new(1, 1), new(-1, 1) };
    private MeshRenderer drawing;
    private Mesh cloud;
    private Material lightMaterial;
    private bool requested;

    internal bool FirefliesVisible => drawing && drawing.enabled;

    internal void SetFireflies(bool show)
    {
        requested = show;
        bool visible = requested && isActiveAndEnabled;
        if (visible && !drawing) BuildDrawing();
        if (drawing) drawing.enabled = visible;
    }

    private void OnEnable() => SetFireflies(requested);

    private void OnDisable()
    {
        if (drawing) drawing.enabled = false;
    }

    private void BuildDrawing()
    {
        Scene garden = gameObject.scene;
        int chapter = garden.buildIndex;
        if (chapter < 0 || chapter >= PerGarden.Length) return;
        Shader shader = Shader.Find(FireflyShader);
        if (!shader || !shader.isSupported) return;

        // Water's mirrored camera excludes layer 4, as it does for the other floating particles.
        var world = new GameObject("流螢 · 鄰水植被") { layer = 4 };
        SceneManager.MoveGameObjectToScene(world, garden);
        cloud = BuildMesh(PerGarden[chapter], chapter);
        lightMaterial = new Material(shader) { name = "Firefly light" };
        world.AddComponent<MeshFilter>().sharedMesh = cloud;
        drawing = world.AddComponent<MeshRenderer>();
        drawing.sharedMaterial = lightMaterial;
        drawing.shadowCastingMode = ShadowCastingMode.Off;
        drawing.receiveShadows = false;
    }

    private static Mesh BuildMesh(Cluster[] clusters, int chapter)
    {
        int count = 0;
        foreach (Cluster cluster in clusters) count += cluster.Count;
        var vertices = new Vector3[count * 4];
        var uv = new Vector2[vertices.Length];
        var motion = new Vector4[vertices.Length];
        var triangles = new int[count * 6];
        var random = new System.Random(910 + chapter * 137);
        var bounds = new Bounds(clusters[0].Center, Vector3.zero);
        int fly = 0;
        foreach (Cluster cluster in clusters)
        {
            Vector3 margin = cluster.Spread + Vector3.one * .36f;
            bounds.Encapsulate(cluster.Center - margin);
            bounds.Encapsulate(cluster.Center + margin);
            for (int i = 0; i < cluster.Count; i++, fly++)
            {
                float y = (float)random.NextDouble() * 2 - 1;
                float azimuth = (float)random.NextDouble() * Mathf.PI * 2;
                float horizontal = Mathf.Sqrt(1 - y * y);
                float radius = Mathf.Pow((float)random.NextDouble(), 1f / 3);
                Vector3 sample = new(horizontal * Mathf.Cos(azimuth), y, horizontal * Mathf.Sin(azimuth));
                Vector3 center = cluster.Center + Vector3.Scale(sample, cluster.Spread) * radius;
                Vector4 flutter = new((float)random.NextDouble(), (float)random.NextDouble(),
                    (float)random.NextDouble(), (float)random.NextDouble());
                int vertex = fly * 4;
                for (int corner = 0; corner < Corners.Length; corner++)
                {
                    vertices[vertex + corner] = center;
                    uv[vertex + corner] = Corners[corner];
                    motion[vertex + corner] = flutter;
                }
                int triangle = fly * 6;
                triangles[triangle] = vertex;
                triangles[triangle + 1] = vertex + 1;
                triangles[triangle + 2] = vertex + 2;
                triangles[triangle + 3] = vertex;
                triangles[triangle + 4] = vertex + 2;
                triangles[triangle + 5] = vertex + 3;
            }
        }

        var mesh = new Mesh { name = "Fireflies on the planted banks" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.SetUVs(1, motion);
        mesh.SetTriangles(triangles, 0, false);
        mesh.bounds = bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }

    private void OnDestroy()
    {
        if (drawing) Destroy(drawing.gameObject);
        if (cloud) Destroy(cloud);
        if (lightMaterial) Destroy(lightMaterial);
    }
}
