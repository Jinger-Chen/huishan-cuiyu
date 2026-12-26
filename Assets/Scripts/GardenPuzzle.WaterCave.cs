using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private static readonly Color WaterCavePaving = new(.402f, .503f, .584f);
    private static readonly Color WaterCaveStone = new(.266f, .347f, .429f);

    private void ConfigureWaterCaveGeometry()
    {
        const string terrace = "Solid | 石阶、转台与外侧石栏";
        const string ridge = " | 05.2 亭瀑共脊 · 岩肩与泉领";
        const string flank = " | 05.3 方塘外山 · 斜切片岩";
        Transform drawings = GameObject.Find("Garden · real-time island geometry").transform;
        Transform solids = GameObject.Find("Garden · original collision mesh").transform;

        // Cut the original cliff only where it crosses the turn. The new rock surface
        // joins the remaining cliff and the corridor together across the cut.
        var sideOpening = new WaterGap(new Vector3(3.77f, 2.19f, 4.067f), Vector3.right,
            .43f, .372f, -.604f, .70f, 0, 0);
        RemoveWaterCaveSection(drawings.Find("Rock" + ridge), solids.Find("Solid" + ridge), sideOpening);
        RemoveWaterCaveSection(drawings.Find("Rock" + flank), solids.Find("Solid" + flank), sideOpening);

        Vector3[] tunnel =
        {
            new(3.03f,1.59f,5.04f), new(3.03f,1.59f,4.69f), new(3.25f,1.59f,4.29f),
            new(3.58f,1.59f,4.14f), new(3.90f,1.59f,4.09f)
        };
        Material stone = drawings.Find(terrace).GetComponent<MeshRenderer>().sharedMaterial;
        var floor = new WaterCaveSurface();
        floor.Slab(new[]
        {
            tunnel[0], tunnel[1], tunnel[2], tunnel[3], tunnel[4], new Vector3(4.34f,1.59f,4.09f)
        }, .93f, .17f);
        AddWaterCaveSurface("瀑後山洞 · 洞底石徑", stone, floor);

        var openings = new WaterCaveSurface();
        openings.CavePassage(tunnel);
        Material rock = drawings.Find("Rock" + ridge).GetComponent<MeshRenderer>().sharedMaterial;
        AddWaterCaveSurface("瀑後山洞 · 山體與內壁", rock, openings);
    }

    private void RemoveWaterCaveSection(Transform drawing, Transform solid, WaterGap gap)
    {
        if (drawing && drawing.TryGetComponent(out MeshFilter filter) &&
            SplitWaterGapMesh(filter.sharedMesh, drawing, gap, false, out Mesh carved, out _))
            filter.sharedMesh = carved;
        if (solid && solid.TryGetComponent(out MeshCollider collider) &&
            SplitWaterGapMesh(collider.sharedMesh, solid, gap, false, out Mesh stable, out _))
            collider.sharedMesh = stable;
    }

    private void AddWaterCaveSurface(string label, Material material, WaterCaveSurface surface)
    {
        Mesh mesh = surface.Build(label);
        var piece = new GameObject(label);
        piece.transform.SetParent(transform, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        piece.AddComponent<MeshRenderer>().sharedMaterial = material;
        piece.AddComponent<MeshCollider>().sharedMesh = mesh;
        mechanismMeshes.Add(mesh);
    }

    private sealed class WaterCaveSurface
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int> indices = new();
        private readonly List<Color> colors = new();

        internal void Slab(Vector3[] points, float width, float depth)
        {
            Vector3 left = Vector3.zero, right = Vector3.zero;
            Vector3 down = Vector3.down * depth;
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 offset = EdgeOffset(points, i, width * .5f);
                Vector3 nextLeft = points[i] - offset;
                Vector3 nextRight = points[i] + offset;
                if (i == 0)
                    Quad(nextLeft, nextRight, nextRight + down, nextLeft + down, WaterCaveStone);
                else
                {
                    Quad(left, nextLeft, nextRight, right, WaterCavePaving);
                    Quad(left, left + down, nextLeft + down, nextLeft, WaterCaveStone);
                    Quad(right, nextRight, nextRight + down, right + down, WaterCaveStone);
                    Quad(right + down, nextRight + down, nextLeft + down, left + down, WaterCaveStone);
                }
                if (i == points.Length - 1)
                    Quad(nextRight, nextLeft, nextLeft + down, nextRight + down, WaterCaveStone);
                left = nextLeft;
                right = nextRight;
            }
        }

        private static Vector3 EdgeOffset(Vector3[] points, int index, float distance)
        {
            Vector3 prior = (points[index] - points[Mathf.Max(index - 1, 0)]).normalized;
            Vector3 after = (points[Mathf.Min(index + 1, points.Length - 1)] - points[index]).normalized;
            Vector3 normal = Vector3.Cross(Vector3.up, (prior + after).normalized);
            Vector3 edge = Vector3.Cross(Vector3.up, index == 0 ? after : prior);
            return normal * (distance / Vector3.Dot(normal, edge));
        }

        internal void CavePassage(Vector3[] axis)
        {
            Vector2[] profile =
            {
                new(-.43f,-.21f), new(-.51f,.54f), new(-.40f,.92f), new(-.15f,1.25f),
                new(.13f,1.19f), new(.35f,.95f), new(.43f,.55f), new(.44f,-.21f)
            };
            Vector3[] rearShoulder =
            {
                new(2.24f,1.15f,4.91f), new(2.10f,2.10f,5.02f), new(2.22f,3.04f,5.09f),
                new(2.61f,3.62f,4.91f), new(3.19f,3.72f,4.83f), new(3.60f,3.31f,4.78f),
                new(3.88f,2.38f,4.75f), new(3.80f,1.16f,4.65f)
            };
            Vector3[] sideShoulder =
            {
                new(3.70f,1.03f,3.40f), new(3.87f,2.00f,3.32f), new(3.93f,2.94f,3.45f),
                new(3.82f,3.43f,3.76f), new(3.77f,3.40f,4.20f), new(3.61f,3.15f,4.54f),
                new(3.68f,2.42f,4.77f), new(3.49f,1.04f,4.73f)
            };
            Color navy = new(.021f,.026f,.091f);
            var sections = new Vector3[axis.Length][];
            for (int section = 0; section < axis.Length; section++)
            {
                Vector3 side = -EdgeOffset(axis, section, 1).normalized;
                sections[section] = new Vector3[profile.Length];
                for (int face = 0; face < profile.Length; face++)
                {
                    Vector2 point = profile[face];
                    float width = section == 2 ? .94f : 1;
                    float height = point.y + ((section is 1 or 3) && (face is 3 or 4) ? -.07f : 0);
                    Vector3 vertex = axis[section] + side * (point.x * width) + Vector3.up * height;
                    if (section == 0) vertex.z -= face >= 4 ? .09f : .015f;
                    sections[section][face] = vertex;
                }
            }

            void Shoulder(Vector3[] outline, Vector3[] opening, bool reverse)
            {
                for (int face = 0; face < outline.Length - 1; face++)
                {
                    Color stone = navy * (face is 1 or 5 ? .71f : face is 0 or 6 ? .83f : 1.15f);
                    Quad(outline[face], outline[face + 1], opening[face + 1], opening[face], stone, reverse);
                }
            }

            Shoulder(rearShoulder, sections[0], true);
            Shoulder(sideShoulder, sections[^1], false);
            for (int section = 1; section < sections.Length; section++)
            for (int face = 0; face < profile.Length - 1; face++)
            {
                Vector3[] previous = sections[section - 1], current = sections[section];
                Color wall = navy * (face is 0 or 6 ? .81f : .60f);
                if (section is 2 or 3) wall *= .70f;
                Quad(previous[face], current[face], current[face + 1], previous[face + 1], wall);
            }

            // The outlet ledge grows out of the lower flank instead of hanging in front of it.
            Vector3 footA = new(4.32f,1.42f,3.62f), footB = new(4.32f,1.42f,4.55f);
            Vector3 heelA = new(3.90f,.72f,3.53f), heelB = new(3.77f,.68f,4.56f);
            Quad(footA, heelA, heelB, footB, navy * .77f);
            Quad(sideShoulder[0], heelA, footA, sections[^1][0], navy * .80f);
            Quad(sections[^1][^1], footB, heelB, sideShoulder[^1], navy * .67f);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, bool reverse = false)
        {
            int start = vertices.Count;
            vertices.AddRange(new[] { a, b, c, d });
            for (int i = 0; i < 4; i++) colors.Add(color);
            if (reverse) indices.AddRange(new[] { start, start + 2, start + 1, start, start + 3, start + 2 });
            else indices.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
        }

        internal Mesh Build(string label)
        {
            var mesh = new Mesh { name = label };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
