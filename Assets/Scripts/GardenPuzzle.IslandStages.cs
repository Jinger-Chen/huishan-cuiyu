using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Chapters 06–08 share a three-stage island. Each chapter chooses which complete
// connected parts belong to a rise, and which arrival actually triggers it.
public sealed partial class GardenPuzzle
{
    private const float IslandRevealDuration = 3.22f / TrailRevealSpeed;
    private int islandStage = 1;
    private bool growingIsland;
    private IslandRise[] rises;
    private Transform stageIslandRoot, stageFloorRoot;
    private Vector3 fullIslandCenter;
    private float fullIslandSize;
    private Vector3[] fullIslandOutline;

    private sealed class IslandRise
    {
        public Transform rock, path, hall, landings, floor, planting;
        public readonly List<(Transform root, Vector3 size, float delay)> trees = new();
        public readonly List<(Light light, float energy)> lamps = new();
        public Vector3 anchor, hallBase;
        private readonly bool wholeRidge;

        public IslandRise(int number, Transform island, Transform ground, Vector3 origin, Vector3 footing, bool wholeRidge = false)
        {
            this.wholeRidge = wholeRidge;
            anchor = origin;
            hallBase = footing;
            Transform Root(string name, Transform parent)
            {
                var node = new GameObject((number == 2 ? "二 · " : "三 · ") + name).transform;
                node.SetParent(parent,false);
                return node;
            }
            rock = Root("山石",island);
            path = Root("徑與石欄",island);
            hall = Root("整座建築",island);
            planting = Root("草木",island);
            landings = Root("落點與機關",island);
            floor = Root("可行走表面",ground);
        }

        public void Hide()
        {
            foreach (Transform root in new[] {rock,path,hall,planting,landings,floor})
                root.gameObject.SetActive(false);
            foreach (Light lamp in hall.GetComponentsInChildren<Light>(true))
                lamps.Add((lamp,lamp.intensity));
        }

        // The parent starts and ends in identity space. A single transform, including
        // the translation about its footing, preserves every joint in a building.
        public static void ScaleAround(Transform root, Vector3 pivot, Vector3 amount)
        {
            if (amount.y <= 0) return;
            root.localScale = amount;
            root.localPosition = pivot - Vector3.Scale(pivot,amount);
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
        }

        public void Grow(float t, int chapter)
        {
            static float Ease(float a, float b, float time) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,time));
            // The first bridge reveal includes the moving span. Keep its
            // existing alignment with the stone gate.
            if (chapter == 1)
            {
                float width = Ease(.14f,1.48f,t);
                ScaleAround(rock,anchor,new Vector3(width,Ease(.14f,1.88f,t),width));
                ScaleAround(path,anchor,new Vector3(width,Ease(.84f,2.08f,t),width));
            }
            else
            {
                // Tunnel mouths and their rock beds share a pivot. The paving
                // remains invisible until that support is at full size.
                float ready = wholeRidge ? (chapter == 2 ? PoemBed : CaveBed) : ApproachBed;
                Vector3 extent = Vector3.one * Ease(wholeRidge ? .20f : .14f,ready,t);
                ScaleAround(rock,anchor,extent);
                ScaleAround(path,anchor,extent);
            }
            float building = Ease(1.56f,3.14f,t);
            ScaleAround(hall,hallBase,Vector3.one * building);
            foreach (var item in lamps) item.light.intensity = item.energy * building * building;
            GrowTrees(t, hall.childCount == 0 ? 2.48f : 1.84f);
        }

        public void GrowTrees(float t, float sprout, float end = 2.95f, float stagger = 1f)
        {
            t *= TrailRevealSpeed;
            if (t < sprout) return;
            foreach (var tree in trees)
            {
                float delay = tree.delay * stagger;
                float leaf = Mathf.SmoothStep(0,1,Mathf.InverseLerp(sprout + delay,end + delay,t));
                tree.root.localScale = tree.size * leaf;
            }
            if (!planting.gameObject.activeSelf) planting.gameObject.SetActive(true);
        }
    }

    private void BuildIslandStages()
    {
        fullIslandCenter = viewRig.islandCenter;
        fullIslandSize = viewRig.overviewSize;
        fullIslandOutline = viewRig.outline;
        stageIslandRoot = GameObject.Find("Garden · real-time island geometry").transform;
        stageFloorRoot = GameObject.Find("Garden · original collision mesh").transform;
        Vector3 hall = Chapter switch {
            1 => new Vector3(4.93f,.75f,.42f), 2 => new Vector3(.12f,3.93f,3.46f),
            _ => new Vector3(2.86f,3.10f,5.47f)
        };
        Vector3 near = Chapter switch {
            1 => new Vector3(3.55f,-.28f,.42f), 2 => new Vector3(-1.45f,2.58f,2.15f),
            _ => new Vector3(1.48f,1.39f,3.31f)
        };
        Vector3 far = Chapter switch {
            1 => new Vector3(1.46f,-.48f,2.31f), 2 => new Vector3(-.25f,1.50f,4.95f),
            // Keep the growing lip of the arch behind the keeper's hat and ribbon.
            _ => new Vector3(-4.50f,2.18f,5.20f)
        };
        rises = new IslandRise[] { null,null,
            new(2, stageIslandRoot,stageFloorRoot,near,hall),
            new(3, stageIslandRoot,stageFloorRoot,far,far,wholeRidge: Chapter != 1) };
        switch (Chapter)
        {
            case 1: BuildBridgeStages(); break;
            case 2: BuildPoemStages(); break;
            case 3: BuildCaveStages(); break;
        }
        PreparePaving();
        for (int i = 2; i <= 3; i++)
        {
            IslandRise r = rises[i];
            if (i == 3 && bridgeTerraces != null)
            {
                Sow(bridgeTerraces.walk);
                Sow(bridgeTerraces.west);
                Sow(bridgeTerraces.summit);
            }
            else Sow(r.rock);
            r.Hide();
            if (i == 3 && bridgeTerraces != null)
                Debug.Log($"BRIDGE TERRACES: east={r.path.childCount} north={bridgeTerraces.walk.childCount-1} west={bridgeTerraces.west.childCount-1} high={bridgeTerraces.summit.childCount-1} colliders={r.floor.childCount}");
            else Debug.Log($"ISLAND {Chapter+5} GROUP {i}: rocks={r.rock.childCount-1} paving={r.path.childCount} whole={r.hall.childCount} plants={r.trees.Count} colliders={r.floor.childCount}");
        }
        viewRig.RevealFragmentsWith(rises[2].hall);
        Physics.SyncTransforms();
        Sow(stageIslandRoot);
        FrameIslandOpening();

        static void Sow(Transform parent)
        {
            var grass = new GameObject("崖邊草葉");
            grass.transform.SetParent(parent,false);
            grass.AddComponent<GardenGrass>().Grow(parent);
        }
    }

    private void FrameIslandOpening()
    {
        // Compute the silhouette from visible triangles only. Split meshes retain
        // the full vertex buffer, so their bounds also contain invisible peaks.
        var outline = new HashSet<Vector3>();
        foreach (MeshFilter filter in stageIslandRoot.GetComponentsInChildren<MeshFilter>())
        {
            if (!filter.name.StartsWith("Rock |")) continue;
            Mesh m = filter.sharedMesh;
            if (!m || !m.isReadable) continue;
            Vector3[] v = m.vertices;
            foreach (int i in m.triangles) outline.Add(filter.transform.TransformPoint(v[i]));
        }
        if (outline.Count != 0) viewRig.outline = new List<Vector3>(outline).ToArray();
        (viewRig.islandCenter,viewRig.overviewSize) = Chapter switch {
            1 => (new Vector3(-1f,.02f,-.3f), 5.95f),
            2 => (new Vector3(-.48f,1.68f,-.36f), 6.85f),
            _ => (new Vector3(-.63f,1.88f,.51f), 6.52f)
        };
        viewRig.Frame(0,false);
    }

    // 1 is the opening. Pairs 2/3, 4/5, 6/7 and 8/9 denote terrain, one complete
    // building, individual plants and mechanisms for the second/third stage.
    private void StageObject(Transform node, int group)
    {
        if (!node || group == 1) return;
        IslandRise r = rises[2 + group%2];
        Transform parent = group switch {
            2 or 3 => node.name.StartsWith("Rock |") ? r.rock : r.path,
            4 or 5 => r.hall, 6 or 7 => r.planting, 8 or 9 => r.landings,
            _ => throw new ArgumentOutOfRangeException(nameof(group),node.name)
        };
        node.SetParent(parent,true);
        if (parent == r.planting)
            r.trees.Add((node,node.localScale,Mathf.Repeat(.13f*node.position.x+.24f*node.position.z,1)*.28f));
    }

    private void StageIsland(Func<string,Bounds,int> classify, BridgeTerraces terraces = null)
    {
        Scan(stageIslandRoot,true);
        Scan(stageFloorRoot,false);

        void Scan(Transform container, bool visual)
        {
            // Split only the drawings into animation units. The immutable ground
            // still uses the original groups and comes online in one operation.
            int Group(string name, Bounds bounds)
            {
                int stage = classify(name,bounds);
                return visual && terraces != null && stage == 3 ? terraces.Section(name,bounds) : stage;
            }
            var nodes = new List<Transform>();
            foreach (Transform node in container)
            {
                if (node.name.StartsWith("園植") && !node.GetComponent<MeshFilter>())
                {
                    foreach (Transform plant in node) nodes.Add(plant);
                }
                else nodes.Add(node);
            }
            foreach (Transform node in nodes)
            {
                bool planted = node.name.StartsWith("園植");
                int group = Group(node.name,planted ? new Bounds(node.position,Vector3.one*.01f) : default);
                if (group >= 1) { Move(node,group); continue; }
                Mesh mesh = visual ? node.GetComponent<MeshFilter>()?.sharedMesh : node.GetComponent<MeshCollider>()?.sharedMesh;
                if (mesh == null) throw new InvalidOperationException("Cannot partition " + node.name);
                var parts = new SortedDictionary<int,List<int>>();
                VisitWaterParts(mesh, (bounds,a,b,c) => {
                    int id = Group(node.name,bounds);
                    if (id < 1) throw new InvalidOperationException("Missing island stage for " + node.name);
                    if (!parts.TryGetValue(id,out var indices)) parts.Add(id,indices = new List<int>());
                    indices.Add(a); indices.Add(b); indices.Add(c);
                });
                bool first = true;
                foreach (var piece in parts)
                {
                    // Never clone the moving bridge section, the original's children,
                    // or a script that applies to the whole object.
                    Transform branch = first ? node : NewPiece(node,visual);
                    if (parts.Count > 1)
                    {
                        var partMesh = Instantiate(mesh);
                        mechanismMeshes.Add(partMesh);
                        partMesh.name = node.name + " · " + piece.Key;
                        partMesh.SetTriangles(piece.Value,0);
                        if (visual) branch.GetComponent<MeshFilter>().sharedMesh = partMesh;
                        else branch.GetComponent<MeshCollider>().sharedMesh = partMesh;
                    }
                    Move(branch,piece.Key);
                    first = false;
                }
            }
            void Move(Transform part, int group)
            {
                if (group == 1) return;
                if (visual && terraces != null && terraces.Place(part,group)) return;
                if (visual) StageObject(part,group);
                else part.SetParent(rises[2 + group%2].floor,true);
            }
        }
    }

    private static Transform NewPiece(Transform source, bool visual)
    {
        var node = new GameObject(source.name) {layer=source.gameObject.layer};
        node.transform.SetParent(source.parent,false);
        node.transform.localPosition = source.localPosition;
        node.transform.localRotation = source.localRotation;
        node.transform.localScale = source.localScale;
        if (visual)
        {
            node.AddComponent<MeshFilter>();
            var original = source.GetComponent<MeshRenderer>();
            var copy = node.AddComponent<MeshRenderer>();
            copy.sharedMaterials = original.sharedMaterials;
            copy.shadowCastingMode = original.shadowCastingMode;
            copy.receiveShadows = original.receiveShadows;
            var properties = new MaterialPropertyBlock();
            original.GetPropertyBlock(properties);
            copy.SetPropertyBlock(properties);
        }
        else
        {
            var original = source.GetComponent<MeshCollider>();
            var copy = node.AddComponent<MeshCollider>();
            copy.sharedMaterial = original.sharedMaterial;
            copy.cookingOptions = original.cookingOptions;
            copy.enabled = original.enabled;
        }
        node.SetActive(source.gameObject.activeSelf);
        return node.transform;
    }

    private void RiseTo(int target)
    {
        if (growingIsland || target != islandStage+1 || target > 3) return;
        growingIsland = true;
        StartCoroutine(GrowIsland(target));
    }

    private IEnumerator GrowIsland(int target)
    {
        var rise = rises[target];
        viewRig.islandCenter = fullIslandCenter;
        viewRig.overviewSize = fullIslandSize;
        viewRig.outline = fullIslandOutline;
        viewRig.ResetView();
        viewRig.ClearStationView();
        if (Chapter == 2 && target == 3)
            viewRig.SetStationView(new Vector3(.2f,3.7f,5.25f),214,5.3f,5);
        else if (Chapter == 3 && target == 2)
            viewRig.SetStationView(new Vector3(.26f,3.03f,3.65f),0,4.73f,3);
        else if (Chapter == 1 && target == 2)
            viewRig.SetStationView(new Vector3(.15f,.46f,.05f),0,5.86f,7);
        viewRig.EaseIntoView(Chapter == 2 && target == 2 ? 1.40f : 1.02f);
        bool raisingBridgeSteps = target == 3 && bridgeTerraces != null;
        if (raisingBridgeSteps)
            PlayRouteSound(RouteSound.Terraces,stops[stamp].position);
        else if (Chapter != 3 && (Chapter != 1 || target != 2))
            PlayRouteSound(RouteSound.Stone,rise.anchor);

        bool auditRise = verify && !filming;
        // Follow the same local clock as the advancing treads. The bridge
        // deck and the cave scenery stay quiet until actual stairs appear.
        float harpAt = raisingBridgeSteps ? BridgeTerraces.JoinTime :
            Chapter == 2 ? (target == 2 ? ApproachBed + .05f : PoemBed + .06f) : float.PositiveInfinity;
        bool mid = false, low = false, firstSteps = false;
        string tag = $"0{Chapter+5}-rise-{target}";
        Debug.Log($"ISLAND GROW {tag} stop={at} trail={TrailRevealSpeed:P0} duration={IslandRevealDuration:F3}s");
        for (float t=0; ; t+=Time.deltaTime)
        {
            float trailTime = t * TrailRevealSpeed;
            if (trailTime >= harpAt)
            {
                if (raisingBridgeSteps) PlayHarp(harpRise, .43f, "summit");
                else if (target == 2) PlayHarp(harpRise, .34f, "pond");
                else PlayHarp(harpFlourish, .36f, "poem");
                harpAt = float.PositiveInfinity;
            }
            PlayPaving(target,trailTime);
            if (raisingBridgeSteps) bridgeTerraces.Grow(t);
            else rise.Grow(t,Chapter);
            if (auditRise && raisingBridgeSteps &&
                (EastStepsReady || fishTrailDots[FishEastLanding].Showing || rise.floor.gameObject.activeSelf ||
                 !bridgeTerraces.InSequence(t)))
                Fail("The east stair unlocked early or a bridge terrace moved out of sequence.");
            if (auditRise && raisingBridgeSteps && !firstSteps && trailTime>.45f)
            {
                firstSteps = true;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(auditDirectory,tag+"-treads.png"));
            }
            if (auditRise && !low && trailTime>1.42f)
            {
                low = true;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(auditDirectory,tag+"-base.png"));
            }
            if (auditRise && !mid && trailTime>2.46f)
            {
                mid = true;
                if (rise.floor.gameObject.activeInHierarchy || islandStage != target-1 ||
                    rise.hall.localScale != Vector3.one * rise.hall.localScale.x)
                    Fail("The island unlocked while growing or the building proportions changed.");
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(auditDirectory,tag+"-mid.png"));
            }
            if (t>=IslandRevealDuration) break;
            yield return null;
        }
        FinishPaving(target);
        rise.landings.gameObject.SetActive(true);
        rise.floor.gameObject.SetActive(true);
        Physics.SyncTransforms();
        if (auditRise)
        {
            yield return CapturePoetryView(auditDirectory,tag);
            if (target == 3 && Chapter == 2)
            {
                viewRig.ClearStationView();
                viewRig.Frame(0,false);
                yield return CapturePoetryView(auditDirectory,"07-complete");
            }
        }
        else yield return new WaitForSeconds(Chapter == 3 && target == 2 ? 1.22f : .44f);
        islandStage = target;
        growingIsland = false;
        Debug.Log($"ISLAND READY {tag}: {rise.floor.childCount} floors, {rise.hall.childCount} parts together");
        switch (Chapter)
        {
            case 1: BridgeStageReady(target); break;
            case 2: PoemStageReady(target); break;
            case 3: CaveStageReady(target); break;
        }
        if (!growingIsland) viewRig.EaseIntoView(.9f);
    }
}
