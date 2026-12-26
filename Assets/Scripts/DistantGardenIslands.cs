using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class DistantGardenIslands : MonoBehaviour
{
    private readonly Mesh[] meshes = new Mesh[3];
    private readonly Transform[] islands = new Transform[3];
    private readonly MeshRenderer[] drawings = new MeshRenderer[3];
    private readonly MaterialPropertyBlock[] pigment = new MaterialPropertyBlock[3];
    private Material material;
    private Camera view;
    private int chapter;
    private float initialHeading, initialPitch;
    private static readonly int Atmosphere = Shader.PropertyToID("_Atmosphere");

    // Each row is arranged around the main island's full view. The third island is the farthest.
    private static readonly Vector2[,] Positions =
    {
        { new(.128f,.680f), new(.872f,.595f), new(.765f,.814f) },
        { new(.123f,.702f), new(.880f,.785f), new(.455f,.885f) },
        { new(.113f,.663f), new(.876f,.655f), new(.746f,.854f) },
        { new(.133f,.697f), new(.884f,.779f), new(.119f,.853f) }
    };
    private static readonly Vector2[] ReadingPositions = { new(.43f,.736f), new(.925f,.704f), new(.823f,.900f) };
    private static readonly float[] Sizes = { .087f, .111f, .054f };
    private static readonly float[] Opacity = { .57f, .63f, .41f };

    internal int VisibleModels
    {
        get
        {
            int count = 0;
            foreach (MeshRenderer drawing in drawings)
            {
                if (!drawing || !drawing.sharedMaterial) continue;
                Vector3 point = view.WorldToViewportPoint(drawing.bounds.center);
                if (point.z > 60 && point.z < 105 && point.x > 0 && point.x < 1 && point.y > 0 && point.y < 1)
                    count++;
            }
            return count;
        }
    }

    internal void Bind(Camera camera, int current)
    {
        view = camera;
        chapter = current;
        initialHeading = camera.transform.eulerAngles.y;
        initialPitch = camera.transform.eulerAngles.x;
        Shader shader = Shader.Find("Huishan/Distant Islands");
        if (!shader) throw new System.InvalidOperationException("The distant islands shader is missing.");
        material = new Material(shader) { name = "Far islands · atmospheric color" };
        for (int i = 0; i < islands.Length; i++)
        {
            // Show the other three gardens as miniature silhouettes, with a distinct landmark on each one.
            int garden = (chapter + i + 1) % 4;
            var silhouette = new GameObject(new[] { "遠島 · 水樂亭", "遠島 · 知魚橋", "遠島 · 尋詩徑", "遠島 · 涵光洞" }[garden]);
            silhouette.layer = 28;
            silhouette.transform.SetParent(transform, false);
            islands[i] = silhouette.transform;
            meshes[i] = BuildIsland(garden);
            silhouette.AddComponent<MeshFilter>().sharedMesh = meshes[i];
            MeshRenderer drawing = silhouette.AddComponent<MeshRenderer>();
            drawings[i] = drawing;
            drawing.sharedMaterial = material;
            drawing.shadowCastingMode = ShadowCastingMode.Off;
            drawing.receiveShadows = false;
            drawing.lightProbeUsage = LightProbeUsage.Off;
            drawing.reflectionProbeUsage = ReflectionProbeUsage.Off;
            pigment[i] = new MaterialPropertyBlock();
        }
        Compose(0);
    }

    internal void Compose(float reading)
    {
        if (!view) return;
        Transform rig = view.transform;
        float yaw = Mathf.DeltaAngle(initialHeading, rig.eulerAngles.y) * Mathf.Deg2Rad;
        float pitch = Mathf.DeltaAngle(initialPitch, rig.eulerAngles.x) * Mathf.Deg2Rad;
        for (int i = 0; i < islands.Length; i++)
        {
            float softness = i == 2 ? .57f : 1;
            Vector2 position = Vector2.Lerp(Positions[chapter,i], ReadingPositions[i], reading);
            position.x += .034f * Mathf.Sin(yaw) * softness;
            position.y += .054f * Mathf.Sin(pitch) * softness;
            Transform island = islands[i];
            island.localPosition = new Vector3((position.x * 2 - 1) * view.aspect * view.orthographicSize,
                (position.y * 2 - 1) * view.orthographicSize, 73 + 9 * i);
            island.localScale = Vector3.one * (view.orthographicSize * Sizes[i] * Mathf.Min(1, view.aspect / 1.37f));
            island.rotation = Quaternion.Euler(0, initialHeading + (i * 27 + 12) + Mathf.Sin(yaw) * 17, 0);
            pigment[i].SetFloat(Atmosphere, Opacity[i] * Mathf.Lerp(1, .86f, reading));
            drawings[i].SetPropertyBlock(pigment[i]);
        }
    }

    private static Mesh BuildIsland(int garden)
    {
        var shape = new Profiles();
        Vector3[] rim =
        {
            new(-1.08f,.04f,-.12f), new(-.72f,.02f,-.56f), new(-.07f,-.055f,-.62f),
            new(.54f,0,-.52f), new(1.01f,.11f,-.23f), new(.84f,.14f,.34f),
            new(.26f,.13f,.57f), new(-.60f,.075f,.42f)
        };
        Vector3[] slope = new Vector3[rim.Length];
        for (int i = 0; i < rim.Length; i++)
        {
            Vector3 edge = rim[i];
            edge.x *= 1 + .12f * Mathf.Sin((i + garden) * 2.2f);
            edge.y += Mathf.Sin(i * 2.5f + garden * .8f) * .065f;
            rim[i] = edge;
            slope[i] = new Vector3(edge.x * .77f + .03f, -.31f - .08f * Mathf.Cos(i * 2.1f), edge.z * .74f);
        }
        Vector3 crest = new(-.12f,.27f,.13f);
        Vector3 tip = new(.16f,-.79f - (garden % 2) * .15f,.12f);
        for (int i = 0; i < rim.Length; i++)
        {
            int next = (i + 1) % rim.Length;
            shape.Face(crest, rim[next], rim[i], i % 3 == 1 ? Profiles.HighRock : Profiles.UpperRock);
            shape.Face(rim[i], rim[next], slope[i], i % 3 == 0 ? Profiles.UpperRock : Profiles.Rock);
            shape.Face(slope[i], rim[next], slope[next], i % 3 == 1 ? Profiles.Rock : Profiles.DarkRock);
            shape.Face(slope[i], slope[next], tip, i % 3 == 2 ? Profiles.Rock : Profiles.DarkRock);
        }
        if (garden == 0)
        {
            shape.Pavilion(new Vector3(-.21f,.17f,.08f), .50f);
            shape.Pine(new Vector3(.58f,.15f,.18f), .82f);
        }
        else if (garden == 1)
        {
            shape.Block(new Vector3(-.18f,.26f,.04f), new Vector3(1.07f,.10f,.31f), Profiles.Masonry);
            for (int i = -2; i <= 2; i++)
                shape.Block(new Vector3(i*.20f-.18f,.36f,-.09f), new Vector3(.049f,.16f,.05f), Profiles.Masonry);
            shape.Block(new Vector3(-.18f,.39f,-.09f), new Vector3(1.07f,.04f,.058f), Profiles.Masonry);
            shape.Pine(new Vector3(.64f,.18f,.22f), .72f);
        }
        else if (garden == 2)
        {
            shape.Pavilion(new Vector3(.30f,.18f,.12f), .52f);
            shape.Pine(new Vector3(-.56f,.18f,.03f), 1);
        }
        else
        {
            shape.Arch(new Vector3(-.13f,.12f,.10f));
            shape.Pavilion(new Vector3(.57f,.13f,.11f), .30f);
        }
        return shape.Finish();
    }

    private sealed class Profiles
    {
        internal static readonly Color HighRock = Pigment(78, 126, 150);
        internal static readonly Color UpperRock = Pigment(61, 103, 138);
        internal static readonly Color Rock = Pigment(48, 79, 116);
        internal static readonly Color DarkRock = Pigment(27, 44, 85);
        internal static readonly Color Masonry = Pigment(80, 107, 146);
        private static readonly Color Roof = Pigment(63, 103, 159);
        private static readonly Color Tree = Pigment(61, 104, 120);
        private readonly List<Vector3> points = new();
        private readonly List<Color> colors = new();

        private static Color Pigment(byte r, byte g, byte b) => ((Color)new Color32(r,g,b,255)).linear;

        internal void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            points.Add(a); points.Add(b); points.Add(c);
            colors.Add(color); colors.Add(color); colors.Add(color);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Face(a,b,c,color);
            Face(a,c,d,color);
        }

        internal void Block(Vector3 center, Vector3 size, Color top)
        {
            Vector3 r = size * .5f;
            Vector3 a = center + new Vector3(-r.x,r.y,-r.z);
            Vector3 b = center + new Vector3(r.x,r.y,-r.z);
            Vector3 c = center + new Vector3(r.x,r.y,r.z);
            Vector3 d = center + new Vector3(-r.x,r.y,r.z);
            Vector3 down = Vector3.down * size.y;
            Quad(a,b,c,d,top);
            Quad(a,b,b+down,a+down,Color.Lerp(top,Rock,.35f));
            Quad(b,c,c+down,b+down,DarkRock);
            Quad(c,d,d+down,c+down,Rock);
            Quad(d,a,a+down,d+down,Color.Lerp(top,Rock,.55f));
        }

        internal void Pavilion(Vector3 foot, float width)
        {
            Block(foot+Vector3.up*.045f, new Vector3(width,.11f,width*.63f), Masonry);
            for (int x = -1; x <= 1; x+=2)
            for (int z = -1; z <= 1; z+=2)
                Block(foot+new Vector3(x*width*.31f,.217f,z*width*.23f),new Vector3(.07f,.33f,.07f),Masonry);
            Vector3 eave = foot + Vector3.up * .374f;
            Vector3 a = eave + new Vector3(-width*.65f,.022f,-width*.45f);
            Vector3 b = eave + new Vector3(width*.65f,.022f,-width*.45f);
            Vector3 c = eave + new Vector3(width*.65f,.022f,width*.45f);
            Vector3 d = eave + new Vector3(-width*.65f,.022f,width*.45f);
            Vector3 left = eave + new Vector3(-width*.31f,width*.36f,0);
            Vector3 right = eave + new Vector3(width*.31f,width*.36f,0);
            Quad(a,b,right,left,Roof);
            Face(b,c,right,Rock);
            Quad(c,d,left,right,Roof);
            Face(d,a,left,Masonry);
        }

        internal void Pine(Vector3 foot, float size)
        {
            Block(foot + new Vector3(0,.24f,0)*size, new Vector3(.068f,.53f,.065f)*size, DarkRock);
            Block(foot + new Vector3(.05f,.48f,.015f)*size, new Vector3(.36f,.108f,.25f)*size, Tree);
            Block(foot + new Vector3(-.09f,.59f,.015f)*size, new Vector3(.27f,.093f,.19f)*size, UpperRock);
        }

        internal void Arch(Vector3 center)
        {
            for (int i = 0; i < 7; i++)
            {
                float start = Mathf.PI * i / 7;
                float end = Mathf.PI * (i+1) / 7;
                Vector3 a = new(Mathf.Cos(start), Mathf.Sin(start), 0);
                Vector3 b = new(Mathf.Cos(end), Mathf.Sin(end), 0);
                Vector3 front = center + Vector3.back * .12f;
                Vector3 back = center + Vector3.forward * .12f;
                Quad(front+a*.45f, front+b*.45f, front+b*.27f, front+a*.27f, i%2==0?HighRock:UpperRock);
                Quad(front+a*.45f, back+a*.45f, back+b*.45f, front+b*.45f, Rock);
                Quad(front+a*.27f, back+a*.27f, back+b*.27f, front+b*.27f, DarkRock);
            }
        }

        internal Mesh Finish()
        {
            var mesh = new Mesh { name = "Distant island silhouette" };
            mesh.SetVertices(points);
            mesh.SetColors(colors);
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }

    private void OnDestroy()
    {
        foreach (Mesh mesh in meshes)
            if (mesh) Destroy(mesh);
        if (material) Destroy(material);
    }
}
