using UnityEngine;

internal static class GardenCaveStoneFinish
{
    internal static void Apply(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        Vector3[] normals = mesh.normals;
        Color[] colors = mesh.colors;

        for (int i = 0; i < colors.Length; i++)
        {
            // The approach steps already carry the exact stone colours used on
            // the exterior stair. Confine the alcove tint to the floor behind them.
            if (vertices[i].z >= 6.139f) continue;
            Color pigment = colors[i];
            float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(4.62f, 6.43f, vertices[i].z));
            float top = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .93f, normals[i].y));
            float value = .2126f * pigment.r + .7152f * pigment.g + .0722f * pigment.b;

            // Keep the variation from bevels and paving joints in the source
            // colors. The treads pick up more neutral light at the entrance.
            Color slate = Color.Lerp(pigment, new Color(value, value, value, pigment.a), daylight * (.24f + .18f * top));
            float exposure = Mathf.Lerp(.56f, 1.035f + .085f * top, daylight);
            slate.r *= exposure * Mathf.Lerp(.82f, 1.045f, daylight);
            slate.g *= exposure * Mathf.Lerp(.92f, 1.015f, daylight);
            slate.b *= exposure;
            colors[i] = slate;
        }

        mesh.colors = colors;
    }
}
