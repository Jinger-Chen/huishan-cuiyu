using System;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const string RiceGrainsKey = "huishan.rice-grains.v1";
    private const int GrainsPerChapter = 3;
    private static int collectedRiceGrains;
    private readonly GardenRiceGrain[] chapterRiceGrains = new GardenRiceGrain[GrainsPerChapter];
    private int pressedRiceGrain = -1;
    private Vector2 riceGrainPressPoint;

    private static void ReadRiceGrains(bool allowSaved)
    {
        collectedRiceGrains = allowSaved && PlayerPrefs.HasKey(RiceGrainsKey)
            ? PlayerPrefs.GetInt(RiceGrainsKey) & 0xFFF
            : 0;
    }

    private static void SaveRiceGrains()
    {
        if (auditDirectory != null || freshPreview) return;
        PlayerPrefs.SetInt(RiceGrainsKey, collectedRiceGrains & 0xFFF);
        PlayerPrefs.Save();
    }

    private static void ResetRiceGrains()
    {
        collectedRiceGrains = 0;
        SaveRiceGrains();
    }

    private int ChapterGrainBit(int index) => 1 << (Chapter * GrainsPerChapter + index);

    private static int ChapterGrainCount(int chapter)
    {
        int mask = (collectedRiceGrains >> (chapter * GrainsPerChapter)) & 7;
        return (mask & 1) + ((mask >> 1) & 1) + ((mask >> 2) & 1);
    }

    private static int TotalGrainCount()
    {
        int total = 0;
        for (int c = 0; c < 4; c++) total += ChapterGrainCount(c);
        return total;
    }

    private void BuildChapterRiceGrains()
    {
        pressedRiceGrain = -1;
        for (int i = 0; i < GrainsPerChapter; i++)
        {
            if (chapterRiceGrains[i]) Destroy(chapterRiceGrains[i].gameObject);
            chapterRiceGrains[i] = null;
        }

        (Vector3 position, Func<bool> visibleRule)[] specs = Chapter switch
        {
            0 => new (Vector3, Func<bool>)[]
            {
                (new Vector3(-3.20f, 2.53f + .64f, -.88f),
                    () => !GardenUiOpen),
                (stops[waterBack].position + new Vector3(.14f, .64f, .10f),
                    () => !GardenUiOpen && PavilionReady && !unveilingWater),
                (new Vector3(.10f, 2.14f + .64f, 7.45f),
                    () => !GardenUiOpen && visibleWater == WaterLayer.Falls && !unveilingWater)
            },
            1 => new (Vector3, Func<bool>)[]
            {
                (stops[0].position + new Vector3(.38f, .62f, -.36f),
                    () => !GardenUiOpen && !viewRig.FishEyeActive),
                (stops[WestWater].position + new Vector3(.22f, .64f, .18f),
                    () => !GardenUiOpen && !viewRig.FishEyeActive),
                (new Vector3(5.14f, .79f + .64f, .45f),
                    () => !GardenUiOpen && !viewRig.FishEyeActive && islandStage >= 2 && !growingIsland)
            },
            2 => new (Vector3, Func<bool>)[]
            {
                (stops[5].position + new Vector3(0f, .62f, .14f),
                    () => !GardenUiOpen && !ridingCloud && !crossingPool),
                (stops[PoetryEastTerrace].position + new Vector3(-.18f, .64f, .12f),
                    () => !GardenUiOpen && !ridingCloud && !crossingPool),
                (stops[7].position + new Vector3(-.16f, .64f, -.14f),
                    () => !GardenUiOpen && !ridingCloud && !crossingPool && islandStage >= 3 && !growingIsland)
            },
            _ => new (Vector3, Func<bool>)[]
            {
                (stops[5].position + new Vector3(0f, .62f, .12f),
                    () => !GardenUiOpen),
                (stops[LowerEave].position + new Vector3(-.16f, .64f, -.14f),
                    () => !GardenUiOpen && islandStage >= 2 && !growingIsland),
                (stops[CaveBend].position + new Vector3(.26f, .62f, -.18f),
                    () => !GardenUiOpen && islandStage >= 3 && !growingIsland && CaveStairsReady)
            }
        };

        for (int i = 0; i < GrainsPerChapter; i++)
        {
            if ((collectedRiceGrains & ChapterGrainBit(i)) != 0) continue;
            string label = $"{BookChapters[Chapter]} · 懸浮發光米粒 {i + 1}";
            int grainIndex = Chapter * GrainsPerChapter + i;
            Func<bool> rule = specs[i].visibleRule;
            chapterRiceGrains[i] = GardenRiceGrain.Spawn(transform, View, grainIndex, label, specs[i].position, rule);
        }
    }

    private void TickRiceGrains()
    {
        if (!chicken || finished || GardenUiOpen || (viewRig && viewRig.FishEyeActive)) return;
        Vector3 walkerPos = chicken.transform.position + Vector3.up * .42f;
        for (int i = 0; i < GrainsPerChapter; i++)
        {
            GardenRiceGrain grain = chapterRiceGrains[i];
            if (!grain || !grain.CanCollect) continue;
            Vector3 delta = grain.Position - walkerPos;
            float planarSq = delta.x * delta.x + delta.z * delta.z;
            if (planarSq <= .48f * .48f && Mathf.Abs(delta.y) <= .75f)
                CollectRiceGrain(i);
        }
    }

    private bool RiceGrainPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            pressedRiceGrain = -1;
            for (int i = 0; i < GrainsPerChapter; i++)
            {
                GardenRiceGrain grain = chapterRiceGrains[i];
                if (!grain || !grain.Hit(View, screen)) continue;
                pressedRiceGrain = i;
                riceGrainPressPoint = screen;
                return true;
            }
            return false;
        }
        if (pressedRiceGrain < 0) return false;
        if (phase == 1) return true;
        int targetIndex = pressedRiceGrain;
        pressedRiceGrain = -1;
        float tolerance = Mathf.Max(18f, View.pixelHeight * .032f);
        if (phase == 2 && (screen - riceGrainPressPoint).sqrMagnitude <= tolerance * tolerance)
        {
            GardenRiceGrain grain = chapterRiceGrains[targetIndex];
            if (grain && grain.Hit(View, screen))
                CollectRiceGrain(targetIndex);
        }
        return true;
    }

    private void CollectRiceGrain(int index)
    {
        if (index < 0 || index >= GrainsPerChapter) return;
        GardenRiceGrain grain = chapterRiceGrains[index];
        if (!grain || grain.Collected) return;
        collectedRiceGrains |= ChapterGrainBit(index);
        grain.Gather(chicken ? chicken.transform : transform);
        SaveRiceGrains();
        PlayChime(2);
        int chapterCollected = ChapterGrainCount(Chapter);
        ShowRouteFeedback($"收下發光米粒（{chapterCollected}/{GrainsPerChapter}）", 2.4f);
    }
}
