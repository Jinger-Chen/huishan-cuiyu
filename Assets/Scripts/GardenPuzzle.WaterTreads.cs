using System;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // Measured from the baked stone meshes. Riser transitions are given their own
    // intermediates so a repositioned walk cannot cut across the inside of a turn.
    private void CenterWaterTreads()
    {
        stops[station].position = new Vector3(1.11f, 1.38f, -.88f);
        stops[2].position = new Vector3(-1.54f, 2.53f, -.58f);
        stops[waterBack].position = new Vector3(-4.24f, 1.5486f, -2.08f);
        stops[stamp].position = new Vector3(-2.135f, 4.533f, 2.18f);
        AddWaterPavilionTurningTread();

        SetWaterBends(0, station,
            new(.60f,.64f,-2.72f), new(.94f,.64f,-2.55f), new(1.11f,.64f,-2.36f),
            new(1.20f,.763f,-2.18f), new(1.23f,.887f,-2f), new(1.23f,1.01f,-1.76f),
            new(1.18f,1.012f,-1.63f), new(1.15f,1.133f,-1.47f), new(1.15f,1.257f,-1.31f),
            new(1.11f,1.38f,-1.15f));
        SetWaterBends(station, 2,
            new(.94f,1.438f,-.80f), new(.82f,1.495f,-.80f), new(.63f,1.61f,-.80f),
            new(.44f,1.725f,-.80f), new(.25f,1.84f,-.80f), new(.07f,1.955f,-.80f),
            new(-.13f,2.07f,-.80f), new(-.32f,2.185f,-.80f), new(-.51f,2.30f,-.80f),
            new(-.70f,2.415f,-.80f), new(-.90f,2.53f,-.80f), new(-1.08f,2.53f,-.76f));
        SetWaterBends(2, stamp,
            new(-2.10f,2.53f,-.35f), new(-2.50f,2.53f,-.04f), new(-2.63f,2.59f,.20f),
            new(-2.64f,2.77f,.58f), new(-2.65f,3.003f,.93f), new(-2.67f,3.204f,1.32f),
            new(-2.74f,3.24f,1.68f), new(-2.80f,3.24f,2.03f), new(-2.79f,3.354f,2.32f),
            new(-2.73f,3.58f,2.67f), new(-2.60f,3.696f,2.91f), new(-2.52f,3.81f,3.07f),
            new(-2.45f,3.81f,3.193f), new(-2.44f,3.938f,3.218f), new(-2.36f,3.938f,3.23f),
            new(-2.27f,4.066f,3.344f), new(-2.14f,4.066f,3.39f), new(-2.04f,4.194f,3.39f),
            new(-2.04f,4.324f,3.29f), new(-2.095f,4.324f,3.21f), new(-2.112f,4.45f,3.15f),
            new(-2.12f,4.45f,2.66f), new(-2.125f,4.533f,2.48f));

        SetWaterBends(5, waterBack,
            new(-2.44f,.64f,-2.78f), new(-2.67f,.64f,-2.73f), new(-2.84f,.74f,-2.71f),
            new(-3.04f,.84f,-2.62f), new(-3.23f,.94f,-2.61f), new(-3.41f,1.04f,-2.61f),
            new(-3.61f,1.14f,-2.61f), new(-3.84f,1.24f,-2.56f), new(-4.04f,1.34f,-2.45f),
            new(-4.12f,1.34f,-2.41f), new(-4.18f,1.444f,-2.39f), new(-4.22f,1.444f,-2.34f),
            new(-4.24f,1.5486f,-2.25f));
        SetWaterBends(waterBack, 2,
            new(-4.24f,1.653f,-1.92f), new(-4.24f,1.757f,-1.8f), new(-4.24f,1.861f,-1.62f),
            new(-4.24f,1.966f,-1.40f), new(-4.24f,2.07f,-1.02f), new(-4.22f,2.07f,-.99f),
            new(-4.16f,2.13f,-.986f), new(-4.08f,2.185f,-.96f), new(-3.92f,2.299f,-.80f),
            new(-3.76f,2.30f,-.72f), new(-3.60f,2.415f,-.72f), new(-3.44f,2.53f,-.72f),
            new(-3.08f,2.53f,-.72f), new(-2.84f,2.53f,-.68f), new(-1.94f,2.53f,-.68f));

        SetWaterBends(stamp, waterRearCrossing,
            new(-2.125f,4.533f,2.48f), new(-2.12f,4.45f,2.66f), new(-2.12f,4.45f,2.94f),
            new(-2.112f,4.45f,3.15f), new(-2.085f,4.324f,3.24f), new(-1.94f,4.324f,3.299f),
            new(-1.88f,4.322f,3.302f), new(-1.77f,4.322f,3.37f), new(-1.61f,4.45f,3.38f),
            new(-1.45f,4.45f,3.45f), new(-1.04f,4.45f,3.63f));
    }

    private void AddWaterPavilionTurningTread()
    {
        Transform geometry = GameObject.Find("Garden · real-time island geometry")?.transform;
        Transform stairs = geometry ? geometry.Find("Solid | 05｜统一尺度石阶") : null;
        if (!stairs || !stairs.TryGetComponent(out MeshRenderer renderer)) return;

        // The outer landing is two risers above the adjacent stair. Continue the middle
        // tread sideways to meet it, leaving the blue columns inside the walking line.
        var tread = new GardenStoneMesh();
        tread.Prism(new Vector3(-2.06f, 4.190f, 3.233f), new Vector3(.34f, .268f, .17f), .018f, .007f);
        Mesh mesh = tread.Render(transform, "水樂亭外廊轉臺踏石", renderer.sharedMaterial, Color.white);
        Vector3[] normals = mesh.normals;
        var stone = new Color[normals.Length];
        for (int i = 0; i < stone.Length; i++)
            stone[i] = normals[i].y > .68f ? new Color(.4508f,.5582f,.6171f) : new Color(.2549f,.3553f,.4437f);
        mesh.colors = stone;
        transform.GetChild(transform.childCount - 1).gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        mechanismMeshes.Add(mesh);
    }

    private void SetWaterBends(int from, int to, params Vector3[] bends)
    {
        Path path = Array.Find(paths, candidate => OtherEnd(candidate, from) == to);
        if (path == null) return;
        if (path.from != from) Array.Reverse(bends);
        path.bends = bends;
    }
}
