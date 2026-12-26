using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

internal sealed class GardenGrass : MonoBehaviour
{
    private Mesh blades;
    private Material finish;

    internal void Grow(Transform island)
    {
        var points = new List<Vector3>();
        var indices = new List<int>();
        var colors = new List<Color>();
        var occupied = new HashSet<Vector2Int>();
        var random = new System.Random(418);
        Shader shader = null;
        var borders = new Dictionary<(Vector3Int, Vector3Int), (Vector3 A, Vector3 B, Vector3 Inside, int Visits)>();
        foreach (MeshFilter filter in island.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.name.StartsWith("Rock | ", StringComparison.Ordinal)) continue;
            // Below the first pond the exposed island surface is the riverbed.
            if (filter.name.StartsWith("Rock | 05.3 ") && filter.sharedMesh.bounds.max.y < 1.5f) continue;
            Mesh mesh = filter.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            shader = filter.GetComponent<Renderer>().sharedMaterial.shader;
            Vector3[] vertices = mesh.vertices;
            Color[] pigments = mesh.colors;
            int[] faces = mesh.triangles;
            if (pigments.Length != vertices.Length) continue;
            for (int i = 0; i < faces.Length; i += 3)
            {
                int ia = faces[i], ib = faces[i + 1], ic = faces[i + 2];
                Color pigment = (pigments[ia] + pigments[ib] + pigments[ic]) / 3;
                if (pigment.g < .31f || pigment.g - pigment.r < .24f) continue;
                Vector3 a = filter.transform.TransformPoint(vertices[ia]);
                Vector3 b = filter.transform.TransformPoint(vertices[ib]);
                Vector3 c = filter.transform.TransformPoint(vertices[ic]);
                Vector3 surface = Vector3.Cross(b - a, c - a);
                if (surface.y < .005f || surface.normalized.y < .74f) continue;
                NoteEdge(a,b,c);
                NoteEdge(b,c,a);
                NoteEdge(c,a,b);
                int count = Mathf.Min(12, Mathf.FloorToInt(surface.y * 3.8f + (float)random.NextDouble()));
                for (int sample = 0; sample < count; ++sample)
                {
                    // Bias patches towards polygon edges, leaving open areas between them.
                    float distance = Mathf.Lerp(.08f, .94f, (float)random.NextDouble());
                    float inward = Mathf.Lerp(.025f, .23f, (float)random.NextDouble());
                    Vector3 ground = Vector3.Lerp(Vector3.Lerp(a, b, distance), c, inward);
                    var cell = Vector2Int.RoundToInt(new Vector2(ground.x, ground.z) * 3.8f);
                    if (occupied.Contains(cell)) continue;
                    if (Physics.Raycast(ground + Vector3.up * .21f, Vector3.down, out RaycastHit hit,
                        .18f, 1, QueryTriggerInteraction.Ignore) && hit.point.y > ground.y + .064f) continue;
                    occupied.Add(cell);
                    float size = Mathf.Lerp(.054f,.15f,(float)random.NextDouble());
                    for (int blade = 0; blade < 5; ++blade)
                    {
                        float angle = blade * 2.39996f + ground.x;
                        Vector3 outward = new(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        Vector3 side = new(-outward.z, 0, outward.x);
                        Vector3 root = ground + outward * (size * .32f) - Vector3.up * .013f;
                        Vector3 bend = root + outward * size * .28f + Vector3.up * size * .51f;
                        Vector3 tip = bend + outward * size * .36f + Vector3.up * size * (.43f + .13f * (blade % 3));
                        float width = size * (.088f + .024f * (blade % 3));
                        int start = points.Count;
                        points.Add(transform.InverseTransformPoint(root - side * width));
                        points.Add(transform.InverseTransformPoint(root + side * width));
                        points.Add(transform.InverseTransformPoint(bend - side * width * .63f));
                        points.Add(transform.InverseTransformPoint(bend + side * width * .63f));
                        points.Add(transform.InverseTransformPoint(tip));
                        float variation = Mathf.Lerp(.62f, 1f, (float)random.NextDouble());
                        var dark = new Color(variation * .55f,0,0,1);
                        var mid = new Color(variation * .81f,0,0,1);
                        colors.Add(dark);
                        colors.Add(dark);
                        colors.Add(mid);
                        colors.Add(mid);
                        colors.Add(new Color(variation,0,0,1));
                        indices.AddRange(new[] { start,start+2,start+1, start+1,start+2,start+3, start+2,start+4,start+3 });
                    }
                }
            }
        }
        // Keep the cut stone and the soffits free of downward hanging grass.
        if (island.gameObject.scene.name != "07 寻诗径")
        foreach (var border in borders.Values)
        {
            if (border.Visits != 1) continue;
            Vector3 edge = border.B - border.A;
            Vector3 outside = Vector3.Cross(Vector3.up,edge.normalized);
            if (Vector3.Dot(outside,border.Inside-border.A) > 0) outside = -outside;
            float length = edge.magnitude;
            if (length < .14f || Mathf.Abs(edge.y) > length*.42f) continue;
            int count = Mathf.RoundToInt(length * 12f);
            for (int i = 0; i < count; ++i)
            {
                float step = (i + Mathf.Lerp(.19f,.78f,(float)random.NextDouble())) / count;
                Vector3 root = border.A + edge * step;
                if (Physics.Raycast(root + Vector3.up * .18f, Vector3.down, .115f, 1, QueryTriggerInteraction.Ignore)) continue;
                float size = Mathf.Lerp(.057f,.146f,(float)random.NextDouble());
                Vector3 side = edge.normalized * size * .24f;
                int start = points.Count;
                points.Add(transform.InverseTransformPoint(root - side - outside * .011f + Vector3.up*.009f));
                points.Add(transform.InverseTransformPoint(root + side - outside * .011f + Vector3.up*.009f));
                points.Add(transform.InverseTransformPoint(root + outside * size * .27f - Vector3.up * size));
                colors.Add(new Color(.82f,0,0,1));
                colors.Add(new Color(.73f,0,0,1));
                colors.Add(new Color(.59f,0,0,1));
                indices.Add(start);
                indices.Add(start + 1);
                indices.Add(start + 2);
            }
        }
        if (!shader || points.Count == 0) return;
        blades = new Mesh { name = "Grass blades on turf ledges", indexFormat = IndexFormat.UInt32 };
        blades.SetVertices(points);
        blades.SetColors(colors);
        blades.SetTriangles(indices, 0);
        blades.RecalculateNormals();
        finish = new Material(shader) { name = "Grass that follows the island palette" };
        finish.SetFloat("_TurfBlade", 1);
        finish.SetFloat("_Cull", (float)CullMode.Off);
        gameObject.AddComponent<MeshFilter>().sharedMesh = blades;
        MeshRenderer drawing = gameObject.AddComponent<MeshRenderer>();
        drawing.sharedMaterial = finish;
        drawing.shadowCastingMode = ShadowCastingMode.Off;

        void NoteEdge(Vector3 a, Vector3 b, Vector3 inside)
        {
            Vector3Int qa = Vector3Int.RoundToInt(a*140);
            Vector3Int qb = Vector3Int.RoundToInt(b*140);
            bool swap = qa.x > qb.x || qa.x == qb.x && (qa.y > qb.y || qa.y == qb.y && qa.z > qb.z);
            var key = swap ? (qb,qa) : (qa,qb);
            if (borders.TryGetValue(key,out var previous))
                borders[key] = (previous.A,previous.B,previous.Inside,previous.Visits+1);
            else
                borders.Add(key,(a,b,inside,1));
        }
    }

    private void OnDestroy()
    {
        if (blades) Destroy(blades);
        if (finish) Destroy(finish);
    }
}
