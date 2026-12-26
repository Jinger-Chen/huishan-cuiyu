using UnityEngine;

public sealed partial class GardenPuzzle
{
    private void BuildPoemStages()
    {
        StageIsland(PoemPart);
        StageObject(cloudAssembly, 8);
        // The book persists, the island starts at the foot of the path each visit.
        ShowPoemCues(1);
    }

    private int PoemPart(string name, Bounds b)
    {
        // Keep the four architectural meshes, writing table and the keeper in one
        // rigid assembly. The rear stonework has a separate landing and clock.
        if (name.Contains("兰亭｜") || name.Contains("点笔诗案") || name.Contains("07 守境人"))
            return 4;
        if (name.Contains("兰亭背崖三折石阶") || name.Contains("寻诗径背山石阶") ||
            name.Contains("背岚短石梯与小山洞") || name.Contains("松肩接坪与背崖石作"))
            return 3;
        if (name.StartsWith("園植"))
            return b.center.z > 1.5f ? 6 : 1;
        // The last flight starts at z=1.42, beyond the first engraved landing.
        // Split on connected pieces so the steps never lose their balustrades.
        if (name.Contains("平台与六折石阶") || name.Contains("转台铺石与坡栏收口") ||
            name.Contains("阶石、台沿与透孔石栏") || name.Contains("统一尺度石阶"))
            return b.size == Vector3.zero ? -1 : b.center.z > 1.5f ? 2 : 1;
        // The front gallery also seals the top of the island. Only the loose
        // crown above the perforated rock rises with the rock below.
        if (name.Contains("方塘与折径一体地貌"))
            return b.size == Vector3.zero ? -1 : b.min.y > 5f ? 2 : 1;
        if (name.Contains("透石松丘与岸边野草"))
            return b.size == Vector3.zero ? -1 : b.center.z > 1.5f ? 2 : 1;
        return 1;
    }

    private bool PoemAllowsPath(Path path)
    {
        int StageOf(int stop)
        {
            if (stop == stamp || stop == exit || stop is 6 or 7 or 8 or 9 or CaveRearTurn) return 3;
            return stop is PoetryFork or PoetryPond or CloudShoulder or CloudLookout ? 2 : 1;
        }
        return islandStage >= StageOf(path.from) && islandStage >= StageOf(path.to);
    }

    private void ShowPoemCues(int stage)
    {
        bool fork = stage >= 2;
        poetryForkCue.Visible(fork);
        poetryWaterCue.Visible(fork);
        poetryShoulderCue.Visible(fork);
        cloudNearCue.Visible(fork);
        cloudFarCue.Visible(fork);
        poetryDeskCue.Visible(stage >= 3);
        poetryExitCue.Visible(stage >= 3 && stamped);
        poetryCaveCue.Visible(stage >= 3);
        if (keeperLight != null) keeperLight.Visible(stage >= 3 && !keeperSpoken);
        UpdatePoetryForkMarks();
    }

    private void PoemStageReady(int stage)
    {
        // Reframe the actual landing after the overview, including after a
        // camera orbit, without changing the poem or the position of the cloud.
        poetryView = -1;
        SetPoetryView(stage == 2 ? 1 : UpperView);
        ShowPoemCues(stage);
        if (stage == 2)
        {
            poetryForkCue.Pulse();
            poetryPondOuterMark.Pulse();
            poetryPondInnerMark.Pulse();
            poetryCloudMark.Pulse();
            ShowRouteFeedback("點水紋看方塘，或循雲紋去候雲。", 4.2f);
        }
        else
        {
            poetryPaper.SetActive(stamped);
            if ((poemObservations & ~Poems) != 0) poetryDeskCue.Pulse();
            poetryCaveCue.Pulse();
            ShowRouteFeedback("亭後石階已開。點詩案旁的白點見守境人，或先去探洞。", 4.2f);
        }
    }
}
