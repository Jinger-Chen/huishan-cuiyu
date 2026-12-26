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
        StageIsland(BridgePart);
        StageObject(transform.Find("主橋 · 魚紋"), 2);
        StageObject(transform.Find("東岸臨池石欄"), 2);
        StageObject(transform.Find("池邊石階護欄"), 2);
        // Only the two hand-built shore rails carry colliders on the drawing
        // objects themselves. Keep them off until the new stonework settles.
        SetShoreRailContacts(false);
        UpdateFishRoutes();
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
        (stage == 2 ? fishDock : fishExitLight).Pulse();
        ShowRouteFeedback(FishHint(), 3.5f);
    }
}
