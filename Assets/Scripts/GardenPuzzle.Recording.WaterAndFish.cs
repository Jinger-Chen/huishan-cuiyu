using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private IEnumerator FilmWaterPavilion()
    {
        filmCaption = $"{BookChapters[0]} · 沿池邊尋泉";
        yield return FilmWait(2.3f);
        yield return FilmWalk(station, "點池邊白點，走近流水", () => AuditRouteDot(station, waterNearStep));
        yield return FilmWait(.9f);
        yield return FilmClick(() => springFish.Target, "點發光小魚，柳徑與亭子一同升起", () => waterFishDiving || waterFishTriggered);
        yield return FilmWait(() => waterFrontGap.Ready && waterFishStar && waterFishStar.CanCollect,"Waiting for the star above the shore");
        filmCaption = "石階接好了，沿白點上山";
        yield return FilmWait(1.1f);
        if (!IsPavilionStage() || !waterFrontGap.Ready || !waterFishStar || !waterFishStar.CanCollect)
        {
            Fail("The filmed fish click did not open the stone stair and release its star");
            yield break;
        }
        yield return FilmClick(() => waterFishStar.Target, "點金色星星，收入遊園冊", () => waterFishStarCollected);
        yield return FilmWait(.7f);
        yield return FilmWalk(2, "走到石階盡頭的白點", () => AuditRouteDot(2, waterFrontStep));
        filmCaption = "轉臺通往亭子和背坡";
        yield return FilmWait(.85f);
        yield return FilmWalk(stamp, "循亭邊白點去見守境人", () => AuditRouteDot(stamp, keeperLight));

        if (!BeginKeeperDialogue())
        {
            Fail("The filmed conversation with the water keeper did not open");
            yield break;
        }
        filmCaption = "向守境人請教楹聯的線索";
        yield return FilmWait(1.65f);
        yield return FilmBridgeKeeperTopic(2, 2.8f);
        if (!ChooseKeeperTopicOption(WaterKeeperTopics.Length) || !waterCoupletOpen)
        {
            Fail("The filmed hint did not lead to the couplet");
            yield break;
        }
        filmCaption = "楹聯留了一個空格";
        yield return FilmWait(1.85f);
        CloseWaterCouplet();
        yield return FilmWait(.7f);
        yield return FilmWalk(waterBack, "循白點去背坡，聽岩縫裡的水聲", () => AuditRouteDot(waterBack, waterReflection));
        filmCaption = "看見泉水從岩縫間流出";
        yield return FilmWait(2.3f);
        yield return FilmWalk(stamp, "帶著泉水的線索回到亭邊", () => AuditRouteDot(stamp, keeperLight));
        if (!BeginKeeperDialogue() || !ChooseKeeperTopicOption(WaterKeeperTopics.Length) || !waterCoupletOpen)
        {
            Fail("The filmed return visit could not reopen the water keeper's couplet");
            yield break;
        }
        filmCaption = "選「泉」，完成風送岩泉潤墨池";
        waterCoupletChoice = 1;
        waterCoupletUsingKeys = true;
        yield return FilmWait(1.5f);
        if (!SubmitWaterCouplet("泉") || !stamped)
        {
            Fail("The filmed couplet did not award the sound seal");
            yield break;
        }
        filmCaption = "楹聯補好了，亭後亮起一個白點";
        yield return FilmWait(1.82f);
        if (!TerraceReadyForWalk()) { Fail("No listening point after the couplet."); yield break; }
        yield return FilmClick(waterRearCrossingDot.Position, "點一下白點，繞到亭後聽泉", () => moving && !unveilingWater);
        yield return FilmWait(() => at == waterRearCrossing && !moving, "Cannot reach the listening point");
        filmCaption = "踏上石臺，後山升起，泉水落入池中";
        yield return FilmWait(() => visibleWater == WaterLayer.Falls && !unveilingWater,"Waiting for the falls");
        yield return FilmWait(3.35f);
        ToggleBook();
        filmCaption = "遊園冊已收錄聲趣籤和池岸小星星";
        yield return FilmWait(2.0f);
        ToggleBook();
        yield return FilmWait(.65f);

        yield return FilmWalk(waterCaveMouth, "沿背山石階拾取山後米粒（3/3），前往瀑後洞口", () => AuditRouteDot(waterCaveMouth, WaterCaveNextDot()));
        yield return FilmWait(1.3f);
        yield return FilmWalk(exit, $"循洞道前往{BookChapters[1]}", () => AuditRouteDot(exit, WaterCaveNextDot()));
        if (!waterCaveTraversed || !CanLeave)
        {
            Fail("The filmed water pavilion did not reach the cave transition");
            yield break;
        }
        exitSince = Time.unscaledTime;
        yield return FilmWait(WaterCaveFadeSeconds + .25f);
    }

    private IEnumerator FilmFishBridge()
    {
        filmCaption = $"{BookChapters[1]} · 主橋有一節沉入水中";
        yield return FilmWait(1.4f);
        yield return FilmClick(() => chapterRiceGrains[0].Position, "拾取橋頭的發光米粒（1/3）",
            () => (collectedRiceGrains & ChapterGrainBit(0)) != 0);
        yield return FilmWait(.6f);
        yield return FilmWalk(observation, "在橋心見守境人", () => AuditRouteDot(observation, keeperLight));
        if (!BeginKeeperDialogue())
        {
            Fail("The filmed conversation with the bridge keeper did not open");
            yield break;
        }
        filmCaption = "聽守境人講濠梁觀魚的典故";
        yield return FilmWait(1.75f);
        yield return FilmBridgeKeeperTopic(0, 3.05f);
        filmCaption = "問守境人怎麼通過斷橋";
        yield return FilmBridgeKeeperTopic(2, 2.9f);
        if (!ChooseKeeperTopicOption(FishKeeperTopics.Length) || riddlePage != RiddlePage.Choose || keeperSpoken || solved)
        {
            Fail("The filmed dialogue did not open the fish bridge plaque");
            yield break;
        }
        filmCaption = "補出橋額「知□」缺的一字";
        yield return FilmWait(2.6f);
        if (!HandleKeeperTopicKey(KeyCode.Alpha2) || !fishPlaqueSolved || riddlePage != RiddlePage.Solved)
        {
            Fail("The filmed fish riddle did not accept 魚");
            yield break;
        }
        filmCaption = "正是「知魚」，下水去體會小魚的樂趣";
        yield return FilmWait(2.6f);
        AdvanceKeeperDialogue();
        if (!keeperSpoken || keeperDialogueOpen || solved)
        {
            Fail("The filmed dialogue bypassed the main bridge mechanism");
            yield break;
        }
        yield return FilmWait(.65f);
        yield return FilmWalk(WestWater, "走下西岸石階拾取米粒（2/3）並隨魚游", () => AuditRouteDot(WestWater, westWaterDot));
        filmCaption = null;
        yield return FilmWait(() => !viewRig.FishEyeActive, "Waiting for the western swimmer");
        if ((collectedRiceGrains & ChapterGrainBit(1)) == 0 && chapterRiceGrains[1])
            yield return FilmClick(() => chapterRiceGrains[1].Position, "拾取西岸的發光米粒（2/3）",
                () => (collectedRiceGrains & ChapterGrainBit(1)) != 0);
        yield return FilmWalk(station, "走到主橋斷口，化作小魚觀察橋底", () => AuditRouteDot(station, fishStationLight));
        filmCaption = null;
        yield return FilmWait(() => !viewRig.FishEyeActive && bridgeDiveThisVisit, "Waiting for the fish to return");
        filmCaption = "橋下魚影已入冊";
        yield return FilmWait(1.2f);
        yield return FilmClick(fishCatch.position, "點白玉扣，橋板與對岸的石坊一同升起",
            () => solved && zhiyuCrossingOpened && growingIsland);
        yield return FilmWait(() => BridgeDeckReady && fishDock.Showing, "Waiting for the gateway and bridge deck");
        if (islandStage != 2 || FindPath(stamp) == null || FindPath(exit) != null)
        {
            Fail("The filmed copper catch did not restore the main bridge alone");
            yield break;
        }
        yield return FilmWait(.8f);
        yield return FilmWalk(stamp, "循白點過橋，走到魚紋旁", () => AuditRouteDot(stamp, fishDock));
        filmCaption = "魚趣籤入冊，東岸石階與背山升起";
        yield return FilmWait(() => EastStepsReady && fishExitLight.Showing, "Waiting for the east stair");
        yield return FilmWait(1.1f);
        ToggleBook();
        filmCaption = "魚趣籤已收入遊園冊";
        yield return FilmWait(1.8f);
        ToggleBook();
        yield return FilmWait(.65f);
        yield return FilmWalk(exit, $"拾取東岸米粒（3/3），沿石階前往{BookChapters[2]}", () => AuditRouteDot(exit, fishExitLight));
        if (!CanLeave) Fail("The filmed bridge route did not reach its exit");
        yield return FilmWait(1.0f);
    }

    private IEnumerator FilmBridgeKeeperTopic(int topic, float readingTime)
    {
        keeperTopicChoice = topic;
        keeperUsingKeys = true;
        yield return FilmWait(.55f);
        if (!ChooseKeeperTopicOption(topic) || keeperLines == null)
        {
            Fail("The filmed dialogue could not select the chosen topic");
            yield break;
        }
        int lines = keeperLines.Length;
        for (int i = 0; i < lines; i++)
        {
            yield return FilmWait(readingTime);
            AdvanceKeeperDialogue();
        }
        yield return FilmWait(.55f);
    }
}
