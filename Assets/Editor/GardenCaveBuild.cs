using UnityEngine;

internal static class GardenCaveBuild
{
    internal const string RearCliff = "07 新建｜兰亭背崖三折石阶";

    private static readonly Vector2[] OriginalEdge =
    {
        new(1.206f, 1.86f), new(1.142f, 2.52f), new(1.170f, 3.14f),
        new(1.311f, 3.37f), new(1.7035f, 3.485f), new(2.096f, 3.60f),
        new(2.213f, 3.42f), new(2.211f, 2.59f), new(2.153f, 1.86f)
    };

    private static readonly Vector2[] CutEdge =
    {
        new(1.206f, 1.86f), new(1.206f, 2.52f), new(1.206f, 3.244f),
        new(1.284f, 3.322f), new(1.675f, 3.322f), new(2.075f, 3.322f),
        new(2.153f, 3.244f), new(2.153f, 2.59f), new(2.153f, 1.86f)
    };

    // Straighten the lip in the cliff's own mesh, on both the drawn and
    // collision surfaces. The adjustment falls away along the short recess.
    internal static void ShapeOpening(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 source = vertices[i];
            if (source.z < 5.74f || source.z > 6.69f ||
                source.x < 1.11f || source.x > 2.23f ||
                source.y < 1.90f || source.y > 3.63f) continue;

            var point = new Vector2(source.x, source.y);
            float nearest = .024f * .024f;
            Vector2 offset = Vector2.zero;
            for (int edge = 0; edge < OriginalEdge.Length - 1; edge++)
            {
                Vector2 start = OriginalEdge[edge];
                Vector2 span = OriginalEdge[edge + 1] - start;
                float portion = Mathf.Clamp01(Vector2.Dot(point - start, span) / span.sqrMagnitude);
                Vector2 oldPoint = start + span * portion;
                float error = (oldPoint - point).sqrMagnitude;
                if (error >= nearest) continue;
                nearest = error;
                offset = Vector2.Lerp(CutEdge[edge], CutEdge[edge + 1], portion) - oldPoint;
            }

            float depth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.74f, 6.21f, source.z));
            float sill = Mathf.InverseLerp(1.90f, 2.06f, source.y);
            offset *= depth * sill;

            // Keep the exposed edge on the slanted cliff plane. The deeper
            // profile sits at fixed depth inside the rock.
            float cliff = 6.36f + .245f * (source.y - 2f) - .08f * (source.x - 1.675f);
            float atFace = 1 - Mathf.InverseLerp(.012f, .050f, Mathf.Abs(source.z - cliff));
            vertices[i] = source + new Vector3(offset.x, offset.y, atFace * (.245f * offset.y - .08f * offset.x));
        }

        mesh.vertices = vertices;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
