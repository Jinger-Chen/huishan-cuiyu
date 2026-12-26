using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private IEnumerator FilmPoetryPath()
    {
        filmCaption = $"{BookChapters[2]} · 方塘與岩廊";
        yield return FilmWait(1.4f);
        yield return FilmClick(() => chapterRiceGrains[0].Position, "拾取方塘畔的發光米粒（1/3）",
            () => (collectedRiceGrains & ChapterGrainBit(0)) != 0);
        yield return FilmWait(.5f);
        yield return FilmWalk(PoetryEastTerrace, "往東崖洞台拾取第二枚米粒（2/3）");
        yield return FilmWalk(PoetryLowTurn, "折返山腰石階");
        yield return FilmWalk(PoetryEntranceLook,"走到紋樣轉臺，竹徑與蘭亭一同長出",
            () => AuditPoetryMarker(PoetryEntranceLook,poetryEntryGlyph));
        yield return FilmWalk(CloudShoulder,"循雲紋走到候雲石坪", () => AuditPoetryMarker(CloudShoulder,poetryCloudGlyph));
        yield return FilmWait(.45f);
        yield return FilmWalk(CloudLookout,"乘雲抵達亭前，背山石階隨之展開",AuditCloudTap);
        yield return FilmWait(.62f);
        yield return FilmWalk(stamp,"入亭見守境人，交上乘雲詩頁");
        if (!BeginKeeperDialogue())
        {
            Fail("The filmed conversation with the poetry keeper did not open");
            yield break;
        }
        filmCaption = "與守境人對話，補全碑詩「春水漾方□」";
        yield return FilmWait(1.6f);
        if (!ChooseKeeperTopicOption(PoetryKeeperTopics.Length) || riddlePage != RiddlePage.Choose)
        {
            Fail("The filmed poetry dialogue did not open the stele riddle");
            yield break;
        }
        yield return FilmWait(2.2f);
        if (!HandleKeeperTopicKey(KeyCode.Alpha2) || !poetryBlankSolved || riddlePage != RiddlePage.Solved)
        {
            Fail("The filmed poetry riddle did not accept 塘");
            yield break;
        }
        filmCaption = "正是「春水漾方塘」，詩頁收入遊園冊";
        yield return FilmWait(2.2f);
        AdvanceKeeperDialogue();
        yield return FilmWait(1.0f);
        yield return FilmWalk(7, "循亭背石階拾取山後米粒（3/3）");
        yield return FilmWalk(stamp, "回到詩亭前");
        yield return FilmWalk(exit, $"循石階前往{BookChapters[3]}");
    }

    private IEnumerator FilmLightCave()
    {
        filmCaption = $"{BookChapters[3]} · 循雲岸石階上行";
        yield return FilmWait(1.2f);
        yield return FilmWalk(5, "先到臨崖小平台拾取第一枚米粒（1/3）");
        yield return FilmWalk(station, "沿石階來到石坪，矚新樓與涵光洞依次展開。", () => CaveClickLanding(station));
        yield return FilmWait(() => islandStage == 3 && !growingIsland, "Waiting for the grotto");
        yield return FilmWalk(LowerEave, "沿岩肩踏訪下層檐廊，拾取第二枚米粒（2/3）");
        yield return FilmWalk(station, "回到洞前石坪見守境人");
        if (!BeginKeeperDialogue())
        {
            Fail("The filmed conversation with the cave keeper did not open");
            yield break;
        }
        filmCaption = "與守境人對話，補全洞詩「□涵千舍利」";
        yield return FilmWait(1.6f);
        if (!ChooseKeeperTopicOption(CaveKeeperTopics.Length) || riddlePage != RiddlePage.Choose)
        {
            Fail("The filmed cave dialogue did not open the poem riddle");
            yield break;
        }
        yield return FilmWait(2.2f);
        if (!HandleKeeperTopicKey(KeyCode.Alpha2) || !caveBlankSolved || riddlePage != RiddlePage.Solved)
        {
            Fail("The filmed cave riddle did not accept 光");
            yield break;
        }
        filmCaption = "正是「光涵千舍利」，拖動天光束照亮石階";
        yield return FilmWait(2.2f);
        AdvanceKeeperDialogue();
        yield return FilmWait(1.0f);
        filmCaption = "拖動洞口的光束，讓天光照亮石階。";
        yield return FilmWait(2f);
        if (!DragCaveBeamTo(CaveStepFocus)) { Fail("Cannot start a drag on the cave beam"); yield break; }
        yield return FilmWait(() => CaveStairsReady, "The skylight did not reveal the original stairs");
        yield return FilmWait(2f);
        yield return FilmWalk(CaveBend, "點白色落點，拾階進洞並拾取第三枚米粒（3/3）。", () => CaveClickLanding(CaveBend));
        yield return FilmWalk(exit, "循著白點走向止步臺。", () => CaveClickLanding(exit));
        filmCaption = null;
        if (!GardenMusic.IsEnabled || !GardenMusic.Playback.isPlaying || springAudio || backSpringAudio || routeAudio && routeAudio.isPlaying)
            Fail("The cave recording should contain music without automatic route or spring effects");
    }
}
