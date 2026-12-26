using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const int WaterTerraceGate = 16;
    private const int WaterRearExitGate = 14;
    private bool TerraceOpen => PavilionReady && solved && stamped && keeperSpoken && waterCoupletSolved;
    private bool AwaitingWaterfall => visibleWater == WaterLayer.Pavilion && TerraceOpen && !unveilingWater;
    private const float WaterCaveFadeSeconds = .72f;
    private int waterRearCrossing, waterCaveMouth;
    private bool waterCaveTraversed;
    private LightCue waterRearCrossingDot, waterCaveMouthDot;
    private LightCue waterPavilionReturnDot;

    private bool AtWaterRear => at == waterRearCrossing || at == waterCaveMouth || at == exit;
    private bool NeedsWaterPavilionReturn => TerraceOpen && !AtWaterRear && at != stamp &&
        cursor.rail?.path.gate != WaterTerraceGate;

    private void ConfigureWaterRearExploration()
    {
        waterCaveMouth = stops.Length;
        var positions = new List<Stop>(stops)
        {
            new() { label = "瀑後洞口", position = new Vector3(3.03f, 1.47f, 5.32f) }
        };
        // This stone belongs to the pavilion. The next slab at z=4.42
        // is part of the waterfall ridge and has no support until it grows.
        positions[waterRearCrossing] = new Stop { label = "亭後聽泉臺", position = new Vector3(-.78f, 4.45f, 3.70f) };
        positions[exit] = new Stop { label = "山洞深處", position = new Vector3(3.58f, 1.59f, 4.14f) };
        stops = positions.ToArray();

        var rails = new List<Path>(paths);
        rails.Add(new Path { from = waterRearCrossing, to = waterCaveMouth, gate = WaterRearExitGate, bends = new[]
        {
            new Vector3(-.74f,4.45f,4.42f), new Vector3(-.72f,4.45f,5.29f), new Vector3(-.70f,4.45f,5.61f),
            new Vector3(-.63f,4.45f,6.23f), new Vector3(-.98f,4.45f,6.33f),
            new Vector3(-1.25f,4.45f,6.33f), new Vector3(-1.50f,4.343f,6.33f),
            new Vector3(-1.82f,4.236f,6.33f), new Vector3(-2.14f,4.022f,6.41f),
            new Vector3(-2.46f,3.915f,6.41f), new Vector3(-2.78f,3.808f,6.65f),
            new Vector3(-3.10f,3.594f,6.89f), new Vector3(-3.42f,3.487f,6.97f),
            new Vector3(-3.66f,3.38f,7.21f), new Vector3(-3.58f,3.38f,7.53f),
            new Vector3(-3.26f,3.277f,7.77f), new Vector3(-2.94f,3.173f,7.77f),
            new Vector3(-2.62f,3.07f,7.69f), new Vector3(-2.30f,2.967f,7.69f),
            new Vector3(-1.98f,2.76f,7.69f), new Vector3(-1.66f,2.657f,7.69f),
            new Vector3(-1.34f,2.553f,7.69f), new Vector3(-1.02f,2.449f,7.61f),
            new Vector3(-.70f,2.243f,7.61f), new Vector3(-.38f,2.14f,7.61f),
            new Vector3(-.06f,2.14f,7.45f), new Vector3(.26f,2.14f,7.45f),
            new Vector3(.58f,2.14f,7.21f), new Vector3(.90f,2.04f,6.97f),
            new Vector3(1.22f,1.84f,6.81f), new Vector3(1.54f,1.64f,6.57f),
            new Vector3(1.86f,1.54f,6.33f), new Vector3(2.18f,1.34f,6.17f),
            new Vector3(2.50f,1.24f,6.09f), new Vector3(2.82f,1.14f,6.01f),
            new Vector3(3.03f,1.14f,5.91f), new Vector3(3.03f,1.25f,5.74f),
            new Vector3(3.03f,1.36f,5.53f)
        } });
        rails.Add(new Path { from = waterCaveMouth, to = exit, gate = WaterRearExitGate, bends = new[]
        {
            new Vector3(3.03f,1.59f,5.04f), new Vector3(3.03f,1.59f,4.69f), new Vector3(3.25f,1.59f,4.29f)
        } });
        paths = rails.ToArray();
        ConfigureWaterCaveGeometry();
    }

    private void ConfigureWaterRearLandmarks()
    {
        waterRearCrossingDot = AddStopDot(waterRearCrossing, FishLight, .19f);
        waterCaveMouthDot = AddStopDot(waterCaveMouth, FishLight, .19f);
        waterPavilionReturnDot = AddStopDot(stamp, FishLight);
        // The cave action stays on the entry tread, to one side of the chicken.
        waterExitStep.Position = StoneMarkPosition(new Vector3(2.73f, 1.59f, 4.94f));
    }

    private int WaterCaveNextStop()
    {
        if (NeedsWaterPavilionReturn) return stamp;
        if (at == waterRearCrossing) return waterCaveMouth;
        if (at == waterCaveMouth) return exit;
        return waterRearCrossing;
    }

    private LightCue WaterCaveNextDot()
    {
        int next = WaterCaveNextStop();
        if (next == stamp) return waterPavilionReturnDot;
        if (next == waterCaveMouth) return waterCaveMouthDot;
        if (next == exit) return waterExitStep;
        return waterRearCrossingDot;
    }

    private string WaterCaveHint()
    {
        if (NeedsWaterPavilionReturn) return "循白點上亭，再繞到亭後。";
        if (AwaitingWaterfall) return "點亭後的白點，走到石臺上聽泉。";
        if (at == waterRearCrossing) return "沿背山石階下行，去瀑後的洞口。";
        if (at == waterCaveMouth) return $"點洞口的白光，循洞道去{BookChapters[1]}。";
        return "循白點直接穿過亭後平台。";
    }

    private void UpdateWaterRearExploration()
    {
        bool followCave = TerraceOpen && (visibleWater == WaterLayer.Falls || AwaitingWaterfall) && at != exit;
        int next = WaterCaveNextStop();
        ShowRouteMark(waterPavilionReturnDot, followCave && next == stamp && at != station);
        ShowRouteMark(waterRearCrossingDot, followCave && next == waterRearCrossing);
        ShowRouteMark(waterCaveMouthDot, followCave && visibleWater == WaterLayer.Falls && next == waterCaveMouth);
        ShowRouteMark(waterExitStep, followCave && next == exit);
    }

    private bool ArriveAtWaterRear(int stop)
    {
        if (stop == waterRearCrossing)
        {
            if (AwaitingWaterfall)
            {
                StartCoroutine(RaiseWaterfallAtTerrace());
                return true;
            }
            viewRig.SetStationView(new Vector3(-.21f,2.92f,5.94f), 218, 4.28f, 7);
            ShowRouteFeedback("循白點沿背山石階下到瀑後。", 4.2f);
            return true;
        }
        if (stop == waterCaveMouth)
        {
            viewRig.SetStationView(new Vector3(3.03f,2.10f,4.90f), 221, 1.8f, -14);
            ShowRouteFeedback($"點洞口的白光，循洞道去{BookChapters[1]}。", 4.2f);
            return true;
        }
        if (stop == exit)
        {
            waterCaveTraversed = true;
            return true;
        }
        if (stop != stamp) return false;
        ShowWaterRearView();
        return true;
    }

}
