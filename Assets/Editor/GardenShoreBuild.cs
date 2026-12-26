using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

internal static class GardenShoreBuild
{
    internal static void Bake(string folder, Mesh mesh, Material water)
    {
        float level = water.GetFloat("_Surface");
        Vector4 basin = water.GetVector("_Basin");
        Vector2 origin = new(basin.x, basin.y);
        Vector2 radius = new(basin.z * 1.06f, basin.w * 1.06f);
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        var edgeUse = new Dictionary<(Vector2 start, Vector2 end), int>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Vector3 a = vertices[triangles[i]];
            Vector3 b = vertices[triangles[i+1]];
            Vector3 c = vertices[triangles[i+2]];
            if (Mathf.Abs(a.y-level) > .001f || Mathf.Abs(b.y-level) > .001f || Mathf.Abs(c.y-level) > .001f)
                continue;
            Count(edgeUse, a, b);
            Count(edgeUse, b, c);
            Count(edgeUse, c, a);
        }

        var rim = new List<(Vector2 start, Vector2 end)>();
        foreach (var entry in edgeUse)
            if (entry.Value == 1) rim.Add(entry.Key);
        if (rim.Count == 0) return;

        const int resolution = 384;
        const float range = .58f;
        var pixels = new Color32[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            Vector2 coordinates = new(
                origin.x + radius.x*((x+.5f)*2/resolution-1),
                origin.y + radius.y*((y+.5f)*2/resolution-1));
            float nearest = range*range;
            foreach (var segment in rim)
            {
                Vector2 span = segment.end-segment.start;
                Vector2 local = coordinates-segment.start;
                float along = Mathf.Clamp01(Vector2.Dot(local,span)/span.sqrMagnitude);
                nearest = Mathf.Min(nearest,(local-span*along).sqrMagnitude);
            }
            byte shade = (byte)Mathf.RoundToInt(Mathf.Sqrt(nearest)/range*255);
            pixels[y*resolution+x] = new Color32(shade,shade,shade,255);
        }

        var texture = new Texture2D(resolution,resolution,TextureFormat.RGBA32,false,true)
        {
            name = "Distance to the water rim",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false,false);
        AssetDatabase.CreateAsset(texture, $"{folder}/Shore rim.asset");
        water.SetTexture("_ShoreRim",texture);
        water.SetFloat("_ShoreRimRange",range);
        water.SetVector("_ShoreRimMap",new Vector4(origin.x,origin.y,radius.x,radius.y));
    }

    private static void Count(Dictionary<(Vector2,Vector2),int> edges, Vector3 a, Vector3 b)
    {
        Vector2 first = new(a.x,a.z);
        Vector2 last = new(b.x,b.z);
        if ((first-last).sqrMagnitude < .00000001f) return;
        var edge = first.x < last.x || (first.x == last.x && first.y < last.y)
            ? (first,last) : (last,first);
        edges.TryGetValue(edge,out int count);
        edges[edge] = count+1;
    }
}
