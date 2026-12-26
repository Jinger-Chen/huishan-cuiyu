using System.Collections.Generic;
using UnityEngine;

internal static class GardenFallSurface
{
    // One cross-section per station: x, y, z and half-width. Both the water
    // body and individual silk lines share the same path, including the turn.
    private static readonly Vector4[] Sections =
    {
        new(2.86f,6.096f,4.13f,.079f), new(2.89f,6.111f,4.035f,.138f),
        new(2.92f,6.113f,3.93f,.186f), new(2.95f,6.108f,3.81f,.255f),
        new(2.99f,6.098f,3.67f,.324f), new(3.02f,6.089f,3.50f,.382f),
        new(3.04f,6.080f,3.31f,.415f), new(3.05f,6.073f,3.12f,.427f),
        new(3.05f,6.067f,2.94f,.438f), new(3.05f,6.059f,2.78f,.438f),
        new(3.05f,6.051f,2.69f,.431f), new(3.05f,6.034f,2.61f,.426f),
        new(3.05f,6.004f,2.54f,.421f), new(3.05f,5.958f,2.485f,.416f),
        new(3.05f,5.898f,2.446f,.411f), new(3.04f,5.80f,2.404f,.408f),
        new(3.04f,5.61f,2.354f,.40f), new(3.04f,5.15f,2.261f,.39f),
        new(3.04f,4.53f,2.191f,.39f), new(3.04f,3.79f,2.121f,.39f),
        new(3.05f,3.03f,2.061f,.395f), new(3.05f,2.34f,2.001f,.40f),
        new(3.05f,1.80f,1.931f,.42f), new(3.05f,1.391f,1.902f,.46f)
    };

    internal static readonly Vector3 Eye = (Vector3)Sections[2];
    internal static readonly Vector3 Impact = (Vector3)Sections[Sections.Length-1];
    private static readonly List<Vector4> Rows = new();
    private static readonly List<float> Arc = new();
    internal static int RowCount => Rows.Count;
    internal static float Distance(int row) => Arc[row];
    internal static float Length => Arc[Arc.Count-1];
    internal static float LipDistance { get; }

    static GardenFallSurface()
    {
        Rows.Add(Sections[0]);
        Arc.Add(0);
        for (int i = 1; i < Sections.Length; i++)
        {
            Vector4 a = Sections[i-1], b = Sections[i];
            float length = Vector3.Distance((Vector3)a,(Vector3)b);
            int steps = Mathf.CeilToInt(length/.095f);
            for (int j = 1; j <= steps; j++)
            {
                Rows.Add(Vector4.Lerp(a,b,j/(float)steps));
                Arc.Add(Length + length/steps);
            }
            if (i == 12) LipDistance = Length;
        }
    }

    internal static Vector3 Point(int row, float lane, float offset = 0)
    {
        Vector4 section = Rows[row];
        float d = Arc[row];
        float bend = Mathf.SmoothStep(0,1,Mathf.InverseLerp(LipDistance-.19f,LipDistance+.24f,d));
        float fold = .006f*Mathf.Sin(lane*15 + d*.82f);
        // This normal rotates with the current: up at the eye, outward on the cliff.
        float angle = bend * (Mathf.PI*.5f);
        float crest = offset + fold - .009f*lane*lane;
        return new Vector3(section.x + lane*section.w,
            section.y + crest*Mathf.Cos(angle), section.z - crest*Mathf.Sin(angle));
    }

    internal static Mesh Create()
    {
        const int columns = 21;
        var vertices = new List<Vector3>(RowCount*columns);
        var uv = new List<Vector2>(vertices.Capacity);
        var triangles = new List<int>();
        for (int row = 0; row < RowCount; row++)
        for (int col = 0; col < columns; col++)
        {
            float u = col/(float)(columns-1);
            vertices.Add(Point(row,u*2-1));
            uv.Add(new Vector2(u,Arc[row]));
            int i = vertices.Count-1;
            if (row == 0 || col == 0) continue;
            triangles.Add(i-columns-1); triangles.Add(i-columns); triangles.Add(i-1);
            triangles.Add(i-columns); triangles.Add(i); triangles.Add(i-1);
        }
        var mesh = new Mesh { name = "Spring · eye to pool" };
        mesh.SetVertices(vertices);
        mesh.SetUVs(0,uv);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
