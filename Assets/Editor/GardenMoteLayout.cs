using System.Collections.Generic;
using UnityEngine;
using Emitter = GardenObjectMotes.Emitter;

internal static class GardenMoteLayout
{
    private static readonly Color Cool = new(.49f,.91f,1f);
    private static readonly Color Jade = new(.54f,1f,.81f);

    internal static void Collect(Mesh mesh, string label, List<Emitter> sources, List<Vector3> minerals)
    {
        if (label.StartsWith("Fish | ") || label.StartsWith("Glow | "))
        {
            bool fish = label.StartsWith("Fish | ");
            foreach (Component part in Components(mesh))
            {
                if (fish && part.VertexCount < 100) continue;
                Bounds bounds = part.Bounds;
                Vector3 spread = fish
                    ? new Vector3(bounds.extents.x+.24f,.14f,bounds.extents.z+.22f)
                    : new Vector3(.22f,.15f,.22f);
                Color tint = !fish && part.Color.g > part.Color.r ? Jade * .88f : GardenObjectMotes.WarmGold;
                sources.Add(new Emitter(bounds.center+Vector3.up*(fish ? .10f : .065f),spread,tint,fish ? 13 : 2));
            }
        }
        else if (label.StartsWith("Rock | "))
        {
            Vector3[] vertices = mesh.vertices;
            Color[] colors = mesh.colors;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i+1], c = triangles[i+2];
                if (!PaleCut(colors[a]) || !PaleCut(colors[b]) || !PaleCut(colors[c])) continue;
                Vector3 normal = Vector3.Cross(vertices[b]-vertices[a],vertices[c]-vertices[a]);
                if (normal.sqrMagnitude < .001f) continue;
                Vector3 center = (vertices[a]+vertices[b]+vertices[c])/3 + normal.normalized*.092f + Vector3.up*.05f;
                bool nearby = false;
                foreach (Vector3 previous in minerals)
                {
                    if ((previous-center).sqrMagnitude >= .42f) continue;
                    nearby = true;
                    break;
                }
                if (nearby) continue;
                minerals.Add(center);
                sources.Add(new Emitter(center,new Vector3(.26f,.18f,.26f),Jade,7));
            }
        }
    }

    internal static Emitter Cave(Vector3 light) => new(light+new Vector3(0,-.02f,-.16f),
        new Vector3(.50f,.43f,.37f), Cool, 14);

    // The export splits color boundaries, so match coincident positions before
    // using connected triangles to find each fish body or small light bead.
    private static IEnumerable<Component> Components(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;
        Color[] colors = mesh.colors;
        var parent = new int[vertices.Length];
        var firstAt = new Dictionary<Vector3Int,int>();
        for (int i = 0; i < vertices.Length; i++)
        {
            parent[i] = i;
            Vector3Int key = Vector3Int.RoundToInt(vertices[i]*100000);
            if (firstAt.TryGetValue(key,out int first)) Join(parent,i,first);
            else firstAt.Add(key,i);
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            Join(parent,triangles[i],triangles[i+1]);
            Join(parent,triangles[i],triangles[i+2]);
        }

        var components = new Dictionary<int,Component>();
        for (int i = 0; i < vertices.Length; i++)
        {
            int root = Find(parent,i);
            if (!components.TryGetValue(root,out Component component))
            {
                component = new Component { Bounds = new Bounds(vertices[i],Vector3.zero), Color = colors[i] };
                components.Add(root,component);
            }
            component.Bounds.Encapsulate(vertices[i]);
            component.VertexCount++;
        }
        return components.Values;
    }

    private static bool PaleCut(Color color) => color.r > .75f && color.g > .9f && color.b > .70f;

    private static int Find(int[] parent,int id)
    {
        while (parent[id] != id)
        {
            parent[id] = parent[parent[id]];
            id = parent[id];
        }
        return id;
    }

    private static void Join(int[] parent,int first,int second) => parent[Find(parent,first)] = Find(parent,second);

    private sealed class Component
    {
        internal Bounds Bounds;
        internal Color Color;
        internal int VertexCount;
    }
}
