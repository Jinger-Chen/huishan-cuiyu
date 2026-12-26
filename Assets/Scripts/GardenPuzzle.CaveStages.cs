using UnityEngine;

public sealed partial class GardenPuzzle
{
    private LightCue caveDeskStep;

    private void BuildCaveStages()
    {
        StageIsland(CavePart);
        BuildCaveSun();
        StageObject(caveSlit.transform, 9);
        var light = GameObject.Find("Cool light inside Hanguang Cave");
        if (light) StageObject(light.transform, 9);
    }

    private int CavePart(string name, Bounds b)
    {
        // Keep the stone gallery, the upper and lower storeys and the tiled roof
        // fixed to one another. The rocky support beneath them gets its own rise.
        if (name.Contains("01 两层石台"))
            return name.StartsWith("Rock |") ? 2 : 4;
        if (name.Contains("02 廊柱") || name.Contains("03 明间门") ||
            name.Contains("04 卷棚歇山") || name.Contains("瞩新楼｜原型"))
            return 4;
        if (name.Contains("沿右岩肩")) return 2;
        if (name.Contains("園植 · 石蕨7")) return 6;
        if (name.Contains("園植 · 石蕨8")) return 7;
        if (name.Contains("浮光粒子")) return 9;

        // Only the deck at the very front of the tunnel is already present.
        // This includes the stone at y=3.51 beneath the keeper's feet.
        if (name.Contains("涵光洞穿山岩腔"))
        {
            if (b.size == Vector3.zero) return -1;
            return b.max.y <= 3.52f && b.min.z < 4.40f ? 1 : 3;
        }
        if (name.Contains("08 新建") || name.Contains("08 精修") ||
            name.Contains("08 背山") || name.Contains("08 背阶")) return 3;

        if (name.Contains("统一尺度石阶") || name.Contains("涵光洞阶沿") ||
            name.Contains("涵光洞石栏斜接"))
        {
            if (b.size == Vector3.zero) return -1;
            // The outside stair runs between the two storeys. Include it with
            // the tower, not with the earlier approach from the painting desk.
            if (b.min.x > 3.60f && b.min.z > 4.80f) return 4;
            return b.max.x > .92f && b.center.z > 2.7f ? 2 : 1;
        }
        if (name.Contains("涵光洞青岩宽面") || name.Contains("青岩与苔坡收尾"))
        {
            if (b.size == Vector3.zero) return -1;
            if (b.center.z > 4 && b.max.y > 4) return 3;
            return b.center.x > 1.9f && b.center.z > 1.8f ? 2 : 1;
        }
        // The moss is baked into world-space meshes, unlike the rooted ferns.
        // It travels with its ledge instead of scaling from the world origin.
        if (name.Contains("低矮苔丛"))
        {
            if (b.size == Vector3.zero) return -1;
            if (b.center.y > 4.95f) return 3;
            return b.center.x > 2 && b.center.z > 1.6f ? 2 : 1;
        }
        return 1;
    }

    private bool CaveAllowsPath(Path path)
    {
        // Both segments share the original stone flight, with no second puzzle at the bend.
        if (path == caveStairPath || path == caveInnerPath) return islandStage >= 3 && keeperSpoken && CaveStairsReady;
        if (path.from == LowerEave || path.to == LowerEave) return islandStage >= 2;
        return true;
    }

    private void AtCaveTerrace()
    {
        caveApproach.Visible(false);
        ShowRouteMark(caveDeskStep, false);
        if (islandStage == 1)
        {
            ShowRouteFeedback("石徑向右延伸，矚新樓從岩肩升起。", IslandRevealDuration);
            RiseTo(2);
        }
        else if (islandStage == 3) ShowCaveEntrance();
    }

    private void CaveStageReady(int stage)
    {
        if (stage == 2)
        {
            ShowRouteFeedback("守境人身後的洞道逐漸展開。", IslandRevealDuration);
            RiseTo(3);
        }
        else
        {
            caveBenchLight.SetActive(true);
            // Wait for the gallery colliders to settle before placing its two directions.
            caveTowerDot.Position = StoneMarkPosition(new Vector3(-.38f, 3.34f, 3.84f)) + Vector3.up * .055f;
            caveReturnDot.Position = StoneMarkPosition(new Vector3(1.34f, 3.39f, 3.20f)) + Vector3.up * .04f;
            if (keeperLight != null) keeperLight.Visible(!keeperSpoken);
            ShowCaveEntrance();
            // Drop the rise announcement so the HUD can follow the current light state.
            routeFeedbackUntil = 0;
        }
    }

    private void ShowCaveEntrance()
    {
        UpdateCaveLightMarks();
        ViewCaveMouth();
    }
}
