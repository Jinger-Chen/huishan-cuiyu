using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

internal static class GardenSpringBuild
{
    private static readonly Vector2 Source = new(2.92f, 3.93f);

    internal static void Add(string folder, Material stone, Material surface)
    {
        Transform spring = new GameObject("泉源 · 岩底泉眼、蓄水岩潭、溢流").transform;
        var ledge = new StoneMesh();
        ledge.AddBasinFloor();
        ledge.AddBank();
        ledge.AddBoulder(new Vector3(2.31f,5.99f,3.73f), new Vector3(.25f,.26f,.33f), .36f);
        ledge.AddBoulder(new Vector3(3.47f,5.98f,3.55f), new Vector3(.22f,.17f,.29f), .91f);
        ledge.AddBoulder(new Vector3(3.51f,6.015f,3.99f), new Vector3(.17f,.16f,.27f), .37f);
        ledge.AddBoulder(new Vector3(2.64f,6.18f,4.26f), new Vector3(.32f,.31f,.23f), .53f);
        ledge.AddBoulder(new Vector3(2.87f,6.17f,4.41f), new Vector3(.26f,.23f,.17f), .83f);
        Save(folder, spring, "岩潭与水下石隙", ledge.ToMesh(), stone, true);
        Save(folder, spring, "泉潭与浅槽水面", Channel(), surface, false);
    }

    // Water broadens in the rock hollow, then turns around the right bank to the existing spillway.
    private static Mesh Channel()
    {
        Vector4[] rows = {
            new(4.26f,6.059f,2.95f,.21f),
            new(4.19f,6.064f,2.89f,.39f),
            new(4.07f,6.064f,2.88f,.49f),
            new(3.94f,6.064f,2.91f,.51f),
            new(3.82f,6.063f,2.95f,.55f),
            new(3.71f,6.061f,2.97f,.52f),
            new(3.59f,6.056f,3.00f,.45f),
            new(3.47f,6.045f,3.03f,.44f),
            new(3.35f,6.038f,3.04f,.48f),
            new(3.27f,6.032f,3.03f,.46f)
        };
        const int columns = 10;
        var vertices = new List<Vector3>(rows.Length * columns);
        var uv = new List<Vector2>(vertices.Capacity);
        var indices = new List<int>();
        foreach (Vector4 row in rows)
        {
            for (int column = 0; column < columns; column++)
            {
                float u = column / (float)(columns - 1);
                float crossStream = u * 2 - 1;
                float z = row.x + .042f * crossStream * Mathf.Sin(row.x*8.4f);
                vertices.Add(new Vector3(row.z + row.w * crossStream, row.y, z));
                uv.Add(new Vector2(u, Mathf.InverseLerp(3.27f, 4.26f, row.x)));
                int index = vertices.Count - 1;
                if (index < columns || column == 0) continue;
                indices.Add(index-columns-1); indices.Add(index-columns); indices.Add(index-1);
                indices.Add(index-1); indices.Add(index-columns); indices.Add(index);
            }
        }
        return SurfaceMesh(vertices, uv, indices);
    }

    private static Mesh SurfaceMesh(List<Vector3> vertices, List<Vector2> uv, List<int> indices)
    {
        var mesh = new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uv);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void Save(string folder, Transform root, string name, Mesh mesh, Material material, bool shadows)
    {
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, $"{folder}/{name}.asset");
        var piece = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        piece.transform.SetParent(root, false);
        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        renderer.receiveShadows = shadows;
    }

    private sealed class StoneMesh
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<Color> shades = new();
        private readonly Color dry = ((Color)new Color32(45,113,101,255)).linear;
        private readonly Color crest = ((Color)new Color32(71,146,127,255)).linear;
        private readonly Color wet = ((Color)new Color32(23,62,58,255)).linear;
        private readonly Color silt = ((Color)new Color32(31,92,78,255)).linear;
        private readonly Color dark = ((Color)new Color32(8,21,30,255)).linear;

        internal void AddBasinFloor()
        {
            // Two weathered shelves surround a slit below the liquid surface.
            Vector4[] section = {
                new(3.49f,2.57f,3.44f,3.02f),
                new(3.66f,2.46f,3.49f,3.01f),
                new(3.78f,2.42f,3.55f,2.99f),
                new(3.91f,2.40f,3.48f,2.92f),
                new(4.04f,2.40f,3.41f,2.80f),
                new(4.16f,2.51f,3.31f,2.79f),
                new(4.27f,2.66f,3.22f,2.85f)
            };
            var floor = new Vector3[section.Length, 5];
            for (int i = 0; i < section.Length; i++)
            {
                Vector4 p = section[i];
                float rim = 5.994f + .012f*Mathf.Sin(i*1.2f);
                float gap = (.074f+.020f*Mathf.Sin(i*1.43f))*Mathf.Sin(i*Mathf.PI/(section.Length-1));
                floor[i,0] = new Vector3(p.y,rim,p.x);
                floor[i,1] = new Vector3(p.w-gap,rim-.048f,p.x);
                floor[i,2] = new Vector3(p.w,5.911f,p.x);
                floor[i,3] = new Vector3(p.w+gap,rim-.041f,p.x);
                floor[i,4] = new Vector3(p.z,rim+.009f,p.x);
                if (i == 0) continue;
                for (int facet = 0; facet < 4; facet++)
                {
                    Color stone = facet == 1 || facet == 2 ? dark : Color.Lerp(wet,silt,.34f+.31f*Mathf.Sin(i*2.74f+facet));
                    Quad(floor[i-1,facet],floor[i,facet],floor[i,facet+1],floor[i-1,facet+1],stone,stone,Vector3.up);
                }
            }
        }

        internal void AddBank()
        {
            // Each section runs from the submerged edge out across the irregular rim.
            Vector3[] edge = {
                new(2.55f,6.011f,3.41f), new(2.56f,6.009f,3.59f), new(2.41f,6.018f,3.78f),
                new(2.43f,6.009f,3.97f), new(2.39f,6.009f,4.14f), new(2.64f,6.017f,4.22f),
                new(2.76f,6.009f,4.33f), new(2.99f,6.009f,4.27f), new(3.16f,6.009f,4.23f),
                new(3.32f,6.021f,4.17f), new(3.40f,6.009f,3.99f), new(3.49f,6.009f,3.84f),
                new(3.45f,6.009f,3.63f), new(3.50f,6.011f,3.46f)
            };
            float[] heights = { .063f,.103f,.08f,.25f,.31f,.20f,.35f,.27f,.22f,.128f,.171f,.085f,.133f,.067f };
            var ledge = new Vector3[edge.Length, 5];
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 inner = edge[i];
                Vector3 outward = new Vector3(inner.x-Source.x,0,inner.z-Source.y).normalized;
                float height = heights[i];
                float width = .75f + .36f*Mathf.Sin(i*2.4f) + .14f*Mathf.Cos(i*1.17f);
                ledge[i,0] = inner - outward*.044f;
                ledge[i,1] = inner + outward*.028f + Vector3.up*(height*.59f);
                ledge[i,2] = inner + outward*(.12f+.085f*width) + Vector3.up*height;
                ledge[i,3] = inner + outward*(.22f+.11f*width) + Vector3.up*(height*.58f);
                Vector3 foot = inner + outward*(.28f+.125f*width) - Vector3.up*.207f;
                foot.x = Mathf.Min(foot.x,3.60f);
                foot.z = Mathf.Min(foot.z,4.47f);
                ledge[i,4] = foot;
                if (i == 0) continue;
                for (int side = 0; side < 4; side++)
                {
                    Color slope = side == 0 ? wet : dry;
                    Color cap = side == 1 ? Color.Lerp(dry,crest,.38f+.34f*Mathf.Sin(i*1.57f)) : slope;
                    Vector3 normalHint = side < 2 ? Vector3.up-outward*.42f : Vector3.up+outward*.68f;
                    Quad(ledge[i-1,side],ledge[i,side],ledge[i,side+1],ledge[i-1,side+1],
                         cap, Color.Lerp(slope,cap,.68f),normalHint);
                }
            }
        }

        internal void AddBoulder(Vector3 center, Vector3 size, float phase)
        {
            const int sides = 6;
            var baseRing = new Vector3[sides];
            var topRing = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i*2*Mathf.PI/sides+phase;
                float x = Mathf.Cos(a), z = Mathf.Sin(a);
                baseRing[i] = center + new Vector3(x*size.x,-.58f*size.y,z*size.z);
                topRing[i] = center + new Vector3((x*.78f-.07f)*size.x,
                    (.33f+.28f*Mathf.Sin(a*2.2f))*size.y,.76f*z*size.z);
            }
            Vector3 crown = center + Vector3.up*(size.y*.69f);
            for (int i = 0; i < sides; i++)
            {
                int next = (i+1)%sides;
                Vector3 outer = (topRing[i]+topRing[next])*.5f-center;
                Quad(baseRing[i],topRing[i],topRing[next],baseRing[next],dry,wet,outer);
                Face(topRing[i],crown,topRing[next],i%3==1 ? crest : dry,Vector3.up);
            }
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color shadeA, Color shadeB, Vector3 normalHint)
        {
            Face(a,b,c,shadeA,normalHint);
            Face(a,c,d,shadeB,normalHint);
        }

        private void Face(Vector3 a, Vector3 b, Vector3 c, Color tint, Vector3 normalHint)
        {
            if (Vector3.Dot(Vector3.Cross(b-a,c-a),normalHint)<0) (b,c)=(c,b);
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            shades.Add(tint); shades.Add(tint); shades.Add(tint);
        }

        internal Mesh ToMesh()
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetColors(shades);
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
