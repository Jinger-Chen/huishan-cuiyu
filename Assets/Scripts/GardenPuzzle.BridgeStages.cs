using UnityEngine;

public sealed partial class GardenPuzzle
{
    // The seal belongs to the book. Only this visit's physical crossing can
    // unlock the far side, even when the seal has already been collected.
    private const int FishEastGate = 17;
    private const int FishWestWaterGate = 18;
    private bool BridgeDeckReady => keeperSpoken && solved && zhiyuCrossing.Ready && islandStage >= 2 && !growingIsland;
    private bool EastStepsReady => BridgeDeckReady && stamped && islandStage == 3;

    private bool BridgeAllowsPath(Path path) => path.gate switch
    {
        FishApproachGate or FishWestWaterGate => keeperSpoken || fishSwimUnlocked,
        FishCrossingGate => BridgeDeckReady,
        FishEastGate => EastStepsReady,
        _ => !path.locked
    };

    private void BuildBridgeStages()
    {
        // ConfigureZhiyuCrossing has already cut the main span. Its moving
        // children stay attached to the near bank, under WaterGap's control.
        bridgeTerraces = new BridgeTerraces(rises[3],BridgeRipple());
        // This mesh contains only the four stone slabs of the willow landing.
        // Its exported Water layer prevents taps, floor snapping and footsteps.
        var paving = stageFloorRoot.Find("Water | 06｜北汀回游与柳荫");
        if (paving && paving.GetComponent<MeshCollider>()) paving.gameObject.layer = 0;
        ShadeBridgeCave();
        StageIsland(BridgePart,bridgeTerraces);
        StageObject(transform.Find("主橋 · 魚紋"), 2);
        StageObject(transform.Find("東岸臨池石欄"), 2);
        StageObject(transform.Find("池邊石階護欄"), 2);
        // Only the two hand-built shore rails carry colliders on the drawing
        // objects themselves. Keep them off until the new stonework settles.
        SetShoreRailContacts(false);
        UpdateFishRoutes();
    }

    private BridgeTerraces bridgeTerraces;

    // A single short wake below the inlay. It never registers as a walk target.
    private LightCue BridgeRipple()
    {
        var points = new Vector3[49];
        for (int i = 0; i < points.Length; ++i)
        {
            float a = 2 * Mathf.PI * i / (points.Length - 1);
            points[i] = new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        }
        LightCue wake = AddCue(points,new Color(.73f,1f,.96f),.026f,.65f);
        wake.line.useWorldSpace = false;
        wake.Position = new Vector3(stops[stamp].position.x,-.125f,-.58f);
        wake.Visible(false);
        return wake;
    }

    // The rock beds meet first. The shader seats the separate stone treads
    // only once their respective bed has reached its final position.
    private sealed class BridgeTerraces
    {
        private const int East = 10, North = 11, West = 12, High = 13;
        public const float SillTime = 1.08f, JoinTime = 2.04f, SummitTime = 2.78f;
        public const float NorthBed = 1.09f, WestBed = 1.18f, UpperBed = 1.90f;
        private readonly IslandRise rise;
        private readonly LightCue wake;
        public readonly Transform walk, west, summit;

        public BridgeTerraces(IslandRise rise, LightCue wake)
        {
            this.rise = rise;
            this.wake = wake;
            walk = new GameObject("北汀 · 回折石徑").transform;
            west = new GameObject("西岸 · 柳下石階").transform;
            summit = new GameObject("背山 · 三段回游").transform;
            walk.SetParent(rise.rock,false);
            west.SetParent(rise.rock,false);
            summit.SetParent(rise.rock,false);
        }

        public int Section(string name, Bounds bounds)
        {
            // Cut at the joints between whole pieces, including the western
            // landing at x = -1.19. Do not cut through the steps or balusters.
            if (name.Contains("知鱼桥东岸叠阶与回转台") || name.Contains("统一尺度石阶") ||
                name.Contains("北汀回游与柳荫"))
            {
                if (bounds.Equals(default(Bounds))) return -1;
                Vector3 c = bounds.center;
                if (c.z > 3.9f) return High;
                if (c.x < -1.19f) return West;
                return c.x > 4.58f ? East : North;
            }
            if (name.Contains("背岸三段回游石阶") || name.Contains("东峰背岩小洞") ||
                name.Contains("贴合旧岩的背坡") || name.Contains("背坡岩床与石台收边") ||
                name.Contains("石阶、转台与外侧石栏")) return High;
            return North;
        }

        public bool Place(Transform part, int section)
        {
            Transform parent = section switch {
                East => rise.path, North => walk, West => west, High => summit, _ => null
            };
            if (!parent) return false;
            part.SetParent(parent,true);
            return true;
        }

        public bool InSequence(float t)
        {
            static bool Correct(Transform part, float time, float start, float end) =>
                part.childCount > 0 && part.gameObject.activeInHierarchy == (time > start) &&
                (time < end || part.localScale == Vector3.one && part.localPosition == Vector3.zero);
            return Correct(rise.path,t,0,0) && Correct(walk,t,.26f,NorthBed) &&
                Correct(west,t,.38f,WestBed) && Correct(summit,t,1.02f,UpperBed);
        }

        public void Grow(float t)
        {
            float Ease(float a, float b) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
            if (!rise.rock.gameObject.activeSelf)
            {
                walk.gameObject.SetActive(false);
                west.gameObject.SetActive(false);
                summit.gameObject.SetActive(false);
                rise.rock.gameObject.SetActive(true);
                wake.Visible(true);
            }
            if (wake.Showing)
            {
                float wave = Mathf.Clamp01(t/.92f);
                wake.line.transform.localScale = Vector3.one * (.12f + 1.17f * wave);
                wake.line.widthMultiplier = .034f * (1f - wave * wave);
                if (wave >= 1) wake.Visible(false);
            }

            // The east bank is already in place. Never slide these stairs
            // through that fixed slope, even in the first frame of the reveal.
            if (t > 0 && !rise.path.gameObject.activeSelf) rise.path.gameObject.SetActive(true);

            // Meet from both banks so the west flight never sweeps through
            // the mature willow or the fixed parapet beside the gateway.
            float across = Ease(.26f,NorthBed);
            float depth = Ease(.26f,.94f);
            IslandRise.ScaleAround(walk,new Vector3(4.60f,1.52f,3.29f),
                new Vector3(across,depth,depth));
            float westRun = Ease(.38f,1.01f);
            IslandRise.ScaleAround(west,new Vector3(-5.04f,.79f,1.14f),
                new Vector3(Ease(.38f,WestBed),westRun,westRun));
            float back = Ease(1.02f,UpperBed);
            IslandRise.ScaleAround(summit,new Vector3(2.21f,2.22f,3.69f),
                new Vector3(Ease(1.02f,1.81f),back,back));
            rise.GrowTrees(t,SummitTime,3.14f,.25f);
        }
    }

    private void SetShoreRailContacts(bool enabled)
    {
        foreach (var box in rises[2].path.GetComponentsInChildren<BoxCollider>(true))
            box.enabled = enabled;
    }

    private int BridgePart(string name, Bounds b)
    {
        // Keep the western walk, keeper, pond, lilies and fish from the start.
        if (name.Contains("石門疏柳")) return 6;
        if (name.Contains("北岸垂柳") || name.Contains("遠汀細柳")) return 7;
        if (name.Contains("东峰背岩小洞") || name.Contains("背岸三段回游石阶") ||
            name.Contains("背坡岩床与石台收边") || name.Contains("北汀回游与柳荫") ||
            name.Contains("贴合旧岩的背坡") || name.Contains("石阶、转台与外侧石栏"))
            return 3;
        if (name.Contains("北汀与临池台阶")) return 2;

        // The render and collision assets share names but not vertex order.
        // Test connected parts against the same seams in world space.
        bool split = b.Equals(default(Bounds));
        Vector3 c = b.center;
        if (IsZhiyuSpanStone(name))
        {
            if (split) return -1;
            if (c.x <= zhiyuCrossing.Center.x) return 1;
            // Both original meshes contain parts of the gateway. Leave its
            // posts, inscription and roof as one unit; the deck, fish inlay
            // and bridge railings settle first, ahead of the moving span.
            bool gateway = name.Contains("知鱼石桥")
                ? b.max.y > 1.5f : c.x > 4.5f || b.max.y > 1.5f;
            return gateway ? 4 : 2;
        }
        if (name.Contains("知鱼桥东岸叠阶与回转台"))
            return split ? -1 : c.z < 2f ? 2 : 3;
        if (name.Contains("统一尺度石阶"))
            return split ? -1 : c.z > .55f ? 3 : c.x > 0 ? 2 : 1;
        if (name.Contains("两岸石径"))
            return split ? -1 : c.x > 3 ? 2 : 3;
        if (name.Contains("浮水盆缘") || name.Contains("两端层台和北岸石景") ||
            name.Contains("水岸疏柳") || name.Contains("水色、阶沿与池岸植物"))
        {
            if (split) return -1;
            if (c.x > 6 || c.x > 3 && b.max.y > 0) return 2;
            if (c.z > 2.5f && b.max.y > .5f) return 3;
        }
        return 1;
    }

    private void BridgeStageReady(int stage)
    {
        if (stage == 2)
        {
            if (!zhiyuCrossing.Ready) UpdateZhiyuCrossing(true);
            SetShoreRailContacts(true);
        }
        UpdateFishRoutes();
        (stage == 2 ? fishDock : fishTrailDots[FishEastLanding]).Pulse();
        ShowRouteFeedback(FishHint(), 3.5f);
    }
}
