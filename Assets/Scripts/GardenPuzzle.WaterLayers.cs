using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // Only the water pavilion uses staged geometry. Each part and its collision
    // twin are classified from the same world-space measurements, before the
    // moving slabs and the cave are cut. No dependency on Unity's triangle order.
    private enum WaterLayer { Pond, Pavilion, Falls }
    private const int LayerCount = (int)WaterLayer.Falls + 1;
    private bool PavilionReady => visibleWater is WaterLayer.Pavilion or WaterLayer.Falls;
    private readonly Dictionary<Transform,WaterLayer> waterParts = new();
    private readonly Transform[] waterLand = new Transform[LayerCount];
    private readonly Transform[] waterFloor = new Transform[LayerCount];
    private Transform waterfallEffects;
    private Transform waterPavilion;
    private readonly List<Transform> pavilionParts = new();
    private Renderer waterPoolSurface;
    private WaterLayer visibleWater;
    private bool unveilingWater;
    private Vector3 originalWaterCenter;
    private float originalWaterScale;
    private Vector3[] originalWaterOutline;


    private void SplitWaterIsland()
    {
        Scan(GameObject.Find("Garden · real-time island geometry").transform, true);
        Scan(GameObject.Find("Garden · original collision mesh").transform, false);

        void Scan(Transform container, bool drawn)
        {
            int count = container.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform node = container.GetChild(i);
                string label = node.name;
                int separator = label.IndexOf(" | ", StringComparison.Ordinal);
                string id = separator < 0 ? label : label.Substring(separator+3);
                if (label.StartsWith("園植 · "))
                {
                    waterParts[node] = label.Contains("山徑垂柳") ? WaterLayer.Pavilion : WaterLayer.Pond;
                    continue;
                }
                if (node.GetComponent<GardenObjectMotes>())
                {
                    waterParts[node] = WaterLayer.Falls;
                    continue;
                }
                if (id.StartsWith("05 泉水") || id.StartsWith("05 方塘") || id.StartsWith("05.1 "))
                {
                    waterParts[node] = WaterLayer.Pond;
                    if (drawn && label.StartsWith("Water |")) waterPoolSurface = node.GetComponent<Renderer>();
                    continue;
                }
                // Classify the visible model and the collider under the same
                // rule. The trail and pavilion share one rise and one walkable state.
                if (id.StartsWith("05 正景") || id.StartsWith("01 台明") || id.StartsWith("02 外檐") ||
                    id.StartsWith("03 檐下") || id.StartsWith("04 楣子") || id.StartsWith("05 灰筒瓦") ||
                    id.StartsWith("06 朱板") || id.StartsWith("05 守境人"))
                {
                    waterParts[node] = WaterLayer.Pavilion;
                    if (drawn) pavilionParts.Add(node);
                    continue;
                }
                Func<Bounds, WaterLayer> classify = null;
                // The lowest folded stone of the outer bank is the pool itself.
                if (id.StartsWith("05.3 "))
                    classify = b => b.max.y < 1.5f ? WaterLayer.Pond : WaterLayer.Falls;
                else if (id.StartsWith("05.2 "))
                    classify = b => b.max.y < 4.5f ? WaterLayer.Pavilion : WaterLayer.Falls;
                else if (id.StartsWith("05.4 "))
                    classify = b => b.max.y < 2.5f && b.center.z < 0 ? WaterLayer.Pond : WaterLayer.Pavilion;
                else if (id.StartsWith("05 山植"))
                    classify = b => b.center.x > 5 ? WaterLayer.Falls :
                        b.center.y < 1.6f && b.center.z < -1.2f ? WaterLayer.Pond : WaterLayer.Pavilion;
                else if (id.Contains("统一尺度石阶"))
                    classify = b => b.center.z < -1.04f || b.center.x < -3.35f
                        ? WaterLayer.Pond : WaterLayer.Pavilion;
                else if (id.StartsWith("05 上下山径") || id.StartsWith("转台"))
                    classify = b => b.max.y < 2.18f ? WaterLayer.Pond : WaterLayer.Pavilion;
                else if (id.StartsWith("望柱"))
                    classify = b => b.max.y < 1.88f ? WaterLayer.Pond : WaterLayer.Pavilion;

                if (classify == null)
                {
                    bool rear = id.Contains("背山阶") || id.Contains("瀑后小山洞") || id.Contains("背坡岩床") ||
                        id.Contains("石阶、转台") || id.Contains("月夜灯光") || id.Contains("泉槽") ||
                        id.Contains("落泉薄沫") || id.Contains("贴合旧岩");
                    waterParts[node] = rear ? WaterLayer.Falls : WaterLayer.Pavilion;
                    continue;
                }
                var source = drawn ? node.GetComponent<MeshFilter>().sharedMesh : node.GetComponent<MeshCollider>().sharedMesh;
                var groups = WaterIslands(source, classify);
                // Keep the later piece on the original transform. The cave cutter
                // looks up this exact transform to hollow out the waterfall ridge.
                bool first = true;
                for (int phase = LayerCount - 1; phase >= 0; phase--)
                {
                    var faces = groups[phase];
                    if (faces.Count == 0) continue;
                    Transform piece = first ? node : Instantiate(node, container, false);
                    piece.name = label;
                    first = false;
                    waterParts[piece] = (WaterLayer)phase;
                    Mesh mesh = Instantiate(source);
                    mesh.name = label + " · " + (WaterLayer)phase;
                    mesh.SetTriangles(faces, 0);
                    mechanismMeshes.Add(mesh);
                    if (drawn)
                    {
                        piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                        var state = new MaterialPropertyBlock();
                        node.GetComponent<Renderer>().GetPropertyBlock(state);
                        piece.GetComponent<Renderer>().SetPropertyBlock(state);
                    }
                    else piece.GetComponent<MeshCollider>().sharedMesh = mesh;
                }
            }
        }
    }

    private static List<int>[] WaterIslands(Mesh mesh, Func<Bounds, WaterLayer> classify)
    {
        var faces = new List<int>[LayerCount];
        for (int i=0; i<LayerCount; ++i) faces[i] = new List<int>();
        VisitWaterParts(mesh, (box, a, b, c) =>
        {
            var result = faces[(int)classify(box)];
            result.Add(a);
            result.Add(b);
            result.Add(c);
        });
        return faces;
    }

    private static void VisitWaterParts(Mesh mesh, Action<Bounds,int,int,int> visit)
    {
        // The imported faceted meshes duplicate vertices at hard edges. Weld
        // only for identifying whole parts, retaining the actual baked normals.
        var positions = mesh.vertices;
        var triangles = mesh.triangles;
        int[] parent = new int[positions.Length];
        var weld = new Dictionary<Vector3Int,int>();
        int Root(int a)
        {
            while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; }
            return a;
        }
        for (int i = 0; i < positions.Length; ++i)
        {
            var point = Vector3Int.RoundToInt(positions[i]*5000);
            if (!weld.TryGetValue(point, out int index)) weld[point] = index = i;
            parent[i] = index;
        }
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = Root(triangles[i]);
            parent[Root(triangles[i+1])] = a;
            parent[Root(triangles[i+2])] = a;
        }
        var bounds = new Dictionary<int,Bounds>();
        foreach (int idx in triangles)
        {
            int key = Root(idx);
            if (!bounds.TryGetValue(key,out var box)) box = new Bounds(positions[idx], Vector3.zero);
            else box.Encapsulate(positions[idx]);
            bounds[key] = box;
        }
        for (int i = 0; i < triangles.Length; i += 3)
            visit(bounds[Root(triangles[i])], triangles[i], triangles[i+1], triangles[i+2]);
    }

    private void OpenWaterPond()
    {
        const int pond = (int)WaterLayer.Pond, pavilion = (int)WaterLayer.Pavilion, falls = (int)WaterLayer.Falls;
        Transform island = GameObject.Find("Garden · real-time island geometry").transform;
        Transform ground = GameObject.Find("Garden · original collision mesh").transform;
        string[] names = { "一 · 池岸", "二 · 柳徑與水樂亭", "三 · 瀑後山路" };
        for (int i = 0; i < LayerCount; i++)
        {
            waterLand[i] = new GameObject(names[i]).transform;
            waterLand[i].SetParent(island,false);
            waterFloor[i] = new GameObject(names[i]).transform;
            waterFloor[i].SetParent(ground,false);
        }
        waterfallEffects = new GameObject("瀑布 · 泉眼、水幕與飛沫").transform;
        foreach (var pair in waterParts)
        {
            Transform node = pair.Key;
            int i = (int)pair.Value;
            bool effect = node.name.StartsWith("Fall |") || node.name.StartsWith("Glow |") || node.GetComponent<GardenObjectMotes>();
            node.SetParent(effect ? waterfallEffects : node.parent == island ? waterLand[i] : waterFloor[i], false);
        }
        waterParts.Clear();

        // The floor, columns, railings, eaves, roof and keeper keep their authored
        // spacing. One transform, anchored on the rock below the ridge, scales all
        // of them together. The separate walking mesh stays at full size and off.
        waterPavilion = new GameObject("水樂亭 · 整亭").transform;
        waterPavilion.SetParent(waterLand[pavilion],false);
        waterPavilion.position = new Vector3(-.47f,4.24f,1.985f);
        foreach (var piece in pavilionParts) piece.SetParent(waterPavilion, true);
        pavilionParts.Clear();
        waterPavilion.gameObject.SetActive(false);
        if (viewRig) viewRig.RevealFragmentsWith(waterPavilion);
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            if (root.name.StartsWith("泉源 ·") || root.GetComponent<GardenWaterSparks>() ||
                root.name.StartsWith("Waterfall ·") || root.name.StartsWith("Spring eye ·"))
                root.transform.SetParent(waterfallEffects, true);
        for (int i = transform.childCount-1; i >= 0; i--)
        {
            var node = transform.GetChild(i);
            if (node.name.StartsWith("瀑後山洞")) node.SetParent(waterLand[falls],true);
            else if (node.name is "水樂亭外廊轉臺踏石" or "背坡石縫 · 泉水")
                node.SetParent(waterLand[pavilion],true);
        }

        foreach (var rock in waterfallEffects.GetComponentsInChildren<MeshRenderer>(true))
            if (rock.name == "岩潭与水下石隙") rock.transform.SetParent(waterLand[falls],true);

        AddPondRim(waterLand[pond]);
        FoldBank(waterLand[pond],waterFloor[pond]);
        for (int i = LayerCount - 1; i >= 0; i--)
        {
            var lawn = new GameObject("崖邊草葉").transform;
            lawn.SetParent(waterLand[i],false);
            lawn.gameObject.AddComponent<GardenGrass>().Grow(waterLand[i]);
            if (i == pond) foldedLawn = lawn.gameObject;
            waterFloor[i].gameObject.SetActive(i == pond);
            waterLand[i].gameObject.SetActive(i == pond);
        }
        waterfallEffects.gameObject.SetActive(false);
        SetWaterImpact(0);
        PrepareWaterGrowth();

        originalWaterCenter = viewRig.islandCenter;
        originalWaterScale = viewRig.overviewSize;
        originalWaterOutline = viewRig.outline;
        viewRig.islandCenter = new Vector3(-.58f,1.77f,.74f);
        viewRig.overviewSize = 5.87f;
        // Don't frame an invisible pavilion or the far end of a hidden path.
        var edge = new HashSet<Vector3>();
        foreach (var filter in waterLand[pond].GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.name.StartsWith("Rock |")) continue;
            var mesh = filter.sharedMesh;
            var vertices = mesh.vertices;
            foreach (int idx in mesh.triangles) edge.Add(vertices[idx]);
        }
        viewRig.outline = new List<Vector3>(edge).ToArray();
        viewRig.Frame(0,false);
        Physics.SyncTransforms();
        Debug.Log($"WATER POND READY: {waterLand[pond].childCount} view groups, {waterFloor[pond].childCount} contact groups");
    }

    // The back of the original plinth was a lawn under the pavilion. Draw
    // just the front shelf at first, then extend the same rock under the hill.
    private readonly List<(MeshFilter filter, Mesh full, Mesh folded, Vector3[] from, Vector3[] to, Vector3[] current)> foldedBank = new();
    private readonly List<(MeshCollider wall, Mesh full)> foldedFloor = new();
    private GameObject foldedLawn, pondCap;

    private void FoldBank(Transform island, Transform ground)
    {
        foreach (Transform part in island)
        {
            bool baseRock = part.name.StartsWith("Rock | 05.1 ");
            if (!baseRock && !part.name.StartsWith("Rock | 05.4 ")) continue;
            var filter = part.GetComponent<MeshFilter>();
            Mesh original = filter.sharedMesh;
            Mesh folded = Instantiate(original);
            mechanismMeshes.Add(folded);
            var end = original.vertices;
            var start = (Vector3[])end.Clone();
            for (int j = 0; j < start.Length; ++j)
            {
                var p = start[j];
                if (baseRock) p.z -= .42f * Mathf.Max(0,p.z);
                else if (p.x < -4.94f && p.z > -2.16f && p.y > 1)
                    p.y -= .27f * Mathf.InverseLerp(1,1.43f,p.y);
                else if (p.x > -3.36f && p.x < -1f && p.y > 2.17f && p.z < .68f)
                {
                    p.y += .13f;
                    if (p.x < -2.8f) p.x -= .19f;
                }
                start[j] = p;
            }
            folded.vertices = start;
            folded.RecalculateNormals();
            folded.RecalculateBounds();
            filter.sharedMesh = folded;
            foldedBank.Add((filter,original,folded,start,end,new Vector3[start.Length]));
            var wall = ground.Find(part.name.Replace("Rock |","Solid |")).GetComponent<MeshCollider>();
            foldedFloor.Add((wall,wall.sharedMesh));
            Mesh shape = Instantiate(folded);
            mechanismMeshes.Add(shape);
            wall.sharedMesh = shape;
        }
    }

    private void ExtendBank(float t)
    {
        if (t <= 0 || foldedBank.Count == 0) return;
        if (foldedLawn && t>=1) { foldedLawn.SetActive(false); Destroy(foldedLawn); foldedLawn = null; }
        if (pondCap)
        {
            pondCap.transform.localPosition = Vector3.down * (.46f*t);
            if (t >= 1) pondCap.SetActive(false);
        }
        foreach (var item in foldedBank)
        {
            if (t >= 1) { item.filter.sharedMesh = item.full; continue; }
            for (int j = 0; j < item.current.Length; ++j)
                item.current[j] = Vector3.Lerp(item.from[j],item.to[j],t);
            item.folded.vertices = item.current;
            item.folded.RecalculateBounds();
        }
        if (t < 1) return;
        foreach (var item in foldedFloor) item.wall.sharedMesh = item.full;
        foldedBank.Clear();
        foldedFloor.Clear();
        var lawn = new GameObject("池岸草葉").transform;
        lawn.SetParent(waterLand[0],false);
        lawn.gameObject.AddComponent<GardenGrass>().Grow(waterLand[0]);
    }

    private void AddPondRim(Transform pond)
    {
        var stone = new GardenStoneMesh();
        stone.Prism(new(2.025f,1.569f,2.38f),new(.174f,.364f,.176f),.018f,.01f);
        stone.Prism(new(2.025f,1.761f,2.38f),new(.196f,.058f,.196f),.02f,.012f);
        // Continue the low pierced stone balustrade to the water's edge.
        for (int j = 0; j < 3; j++)
        {
            float z = .708f + .785f*j;
            stone.Prism(new(1.98f,1.533f,z),new(.106f,.292f,.106f),.01f,.008f);
            stone.Prism(new(1.98f,1.683f,z),new(.132f,.048f,.132f),.016f,.009f);
            stone.Prism(new(1.98f,1.723f,z),new(.084f,.044f,.084f),.028f,.012f);
            stone.Prism(new(1.98f,1.618f,z-.393f),new(.071f,.057f,.789f),.01f,.008f);
            stone.Prism(new(1.98f,1.472f,z-.393f),new(.062f,.045f,.789f),.01f,.008f);
        }
        var mesh = stone.Render(pond,"方塘 · 西北望柱",pond.Find("Solid | 05 泉水 · 高台飞瀑入方塘").GetComponent<Renderer>().sharedMaterial,Color.white);
        var pigment = new Color[mesh.vertexCount];
        var normal = mesh.normals;
        for (int i=0; i<pigment.Length; i++)
            pigment[i] = normal[i].y>.65f ? new Color(.46f,.57f,.64f) : new Color(.31f,.40f,.48f);
        mesh.colors = pigment;
        mechanismMeshes.Add(mesh);
        pondCap = pond.GetChild(pond.childCount-1).gameObject;
    }

    private void SetWaterImpact(float amount)
    {
        var state = new MaterialPropertyBlock();
        waterPoolSurface.GetPropertyBlock(state);
        var splash = waterPoolSurface.sharedMaterial.GetVector("_Impact");
        splash.w *= amount;
        state.SetVector("_Impact",splash);
        waterPoolSurface.SetPropertyBlock(state);
    }
}
