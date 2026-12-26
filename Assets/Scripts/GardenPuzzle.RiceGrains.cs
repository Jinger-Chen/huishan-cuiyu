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

        // Each saved slot belongs to a different stretch of the walk. Distances
        // follow the tread centres, including all bends, rather than a straight chord.
        switch (Chapter)
        {
            case 0:
                PlaceGrain(0, 0, station, .57f);                       // 池岸上行
                PlaceGrain(1, waterBack, 2, .30f);                    // 西坡回折
                PlaceGrain(2, waterRearCrossing, waterCaveMouth, .56f); // 瀑后长阶
                break;
            case 1:
                PlaceGrain(0, 0, observation, .54f);                   // 主桥西段
                PlaceGrain(1, 0, WestWater, .76f);                     // 西岸临水阶
                PlaceGrain(2, 4, FishEastLanding, .48f);                         // 东岸上山
                break;
            case 2:
                PlaceGrain(0, PoetryEntranceLook, PoetryFork, .58f);   // 透景石上方
                PlaceGrain(1, PoetryLowTurn, PoetryEastTerrace, .81f); // 东崖岩廊
                PlaceGrain(2, CaveRearTurn, 7, .40f);                 // 背岚折阶
                break;
            case 3:
                PlaceGrain(0, 0, 1, .45f);                            // 云岸石阶
                PlaceGrain(1, LowerEave, UpperEave, .47f);             // 瞩新楼廊阶
                PlaceGrain(2, station, CaveBend, .94f);                // 天光照亮的洞阶
                break;
        }
    }

    private void PlaceGrain(int index, int from, int to, float fraction)
    {
        if ((collectedRiceGrains & ChapterGrainBit(index)) != 0) return;
        WalkRail rail = Array.Find(walkRails, r => OtherEnd(r.path, from) == to);
        if (rail == null)
        {
            Debug.LogError($"Missing rice route in scene {Chapter + 5}: {from} → {to}");
            return;
        }

        float along = rail.path.from == from ? fraction : 1f - fraction;
        Vector3 position = rail.Sample(rail.Length * along) + Vector3.up * .64f;
        // Use the same gates as the walker, including the bridge, rising
        // terrain and skylight. A closed path cannot offer a remote pickup.
        bool Visible() => !GardenUiOpen && !unveilingWater && !growingIsland &&
            !viewRig.FishEyeActive && !ridingCloud && !crossingPool && Passable(rail.path);

        string label = $"{BookChapters[Chapter]} · 懸浮發光米粒 {index + 1}";
        int slot = Chapter * GrainsPerChapter + index;
        chapterRiceGrains[index] = GardenRiceGrain.Spawn(transform, View, slot, label, position, Visible);
        if (verify) Debug.Log($"RICE ROUTE {Chapter + 5}/{index + 1}: {from}->{to}, {fraction:P0}, {position:F3}");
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
        if (verify) Debug.Log($"RICE PICKUP {Chapter + 5}/{index + 1}: feet={chicken.transform.position:F3}, grain={grain.Position:F3}");
        grain.Gather(chicken ? chicken.transform : transform);
        SaveRiceGrains();
        PlayChime(2);
        int chapterCollected = ChapterGrainCount(Chapter);
        ShowRouteFeedback($"收下發光米粒（{chapterCollected}/{GrainsPerChapter}）", 2.4f);
    }
}
