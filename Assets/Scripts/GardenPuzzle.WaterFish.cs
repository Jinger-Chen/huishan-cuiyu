using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private static readonly Color FishLight = new(.64f, .96f, .96f);
    private static readonly Color WarmStone = new(.64f, .74f, .72f);
    private static readonly Color CutStone = new(.24f, .38f, .41f);
    private readonly List<Mesh> mechanismMeshes = new();
    private const int FishApproachGate = 9;
    private const int FishCrossingGate = 13;
    private static bool zhiyuCrossingOpened;
    private Transform fishCatch, fishCatchBase;
    private LightCue fishCatchGlow, fishStationLight, fishDock;
    private Material FishBridgeStone => GameObject.Find("Garden · real-time island geometry").transform
        .Find("Solid | 06 建筑 · 知鱼石桥").GetComponent<MeshRenderer>().sharedMaterial;
    private Vector2 fishCatchPress;
    private SpringPuzzleFish springFish;
    private SpringPuzzleFish[] bridgeSchool;
    private SpringFishStar waterFishStar;
    private static bool waterFishStarCollected;
    private GardenWaterSparks waterSource;
    private Vector2 waterPointerDown;
    private Coroutine waterFishApproach;
    private bool waterFishDiving, waterStarPressed;
    private int waterBack;
    private LightCue waterReflection, waterNearStep, waterFrontStep, waterExitStep;

    private void ConfigureWater()
    {
        stamped = (collected & 1) != 0;
        // Replay the fish and the stairs on each visit while keeping the book's rewards.
        solved = false;
        if (stonework)
        {
            stonework.gameObject.SetActive(false);
            Destroy(stonework.gameObject);
            stonework = null;
        }

        foreach (Path path in paths)
        {
            int other = OtherEnd(path, station);
            if (other == 2) path.gate = 10;
            if (OtherEnd(path, stamp) == 2) path.gate = 12;
            if (OtherEnd(path, exit) == stamp) path.gate = WaterTerraceGate;
        }
        waterRearCrossing = exit;
        waterBack = stops.Length;
        exit = waterBack + 1;
        var waterStops = new List<Stop>(stops)
        {
            new() { label = "背坡泉影", position = new Vector3(-4.24f,1.55f,-2.08f) },
            new() { label = "側崖洞口" }
        };
        stops = waterStops.ToArray();
        var walks = new List<Path>(paths)
        {
            new() { from = 5, to = waterBack, gate = 11, bends = new[]
            {
                new Vector3(-2.56f,.64f,-2.72f), new Vector3(-2.80f,.74f,-2.72f),
                new Vector3(-2.96f,.84f,-2.64f), new Vector3(-3.20f,.94f,-2.56f),
                new Vector3(-3.52f,1.04f,-2.56f), new Vector3(-3.84f,1.24f,-2.56f),
                new Vector3(-4.0f,1.34f,-2.40f), new Vector3(-4.24f,1.44f,-2.40f)
            } },
            new() { from = waterBack, to = 2, gate = 15, bends = new[]
            {
                new Vector3(-4.24f,1.76f,-1.76f), new Vector3(-4.24f,1.97f,-1.44f),
                new Vector3(-4.24f,2.07f,-1.12f), new Vector3(-4.08f,2.19f,-.96f),
                new Vector3(-3.76f,2.30f,-.96f), new Vector3(-3.44f,2.53f,-.96f),
                new Vector3(-3.20f,2.53f,-.88f), new Vector3(-2.48f,2.53f,-.88f),
                new Vector3(-1.92f,2.53f,-.88f)
            } }
        };
        paths = walks.ToArray();
        ConfigureWaterRearExploration();
        CenterWaterTreads();

        ConfigureWaterGaps();
        waterFrontStep = AddStopDot(2, FishLight);
        waterFrontStep.Position = StoneMarkPosition(new Vector3(-1.44f, 2.53f, -.45f));
        waterNearStep = AddStopDot(station, FishLight, .36f);
        waterReflection = AddStopDot(waterBack, FishLight);
        waterExitStep = AddStopDot(exit, FishLight);
        ConfigureWaterRearLandmarks();
        springFish = new GameObject("水樂亭 · 發光小魚").AddComponent<SpringPuzzleFish>();
        springFish.Bind(transform);
        waterSource = FindAnyObjectByType<GardenWaterSparks>();
        if (waterSource) waterSource.SetGuideBrightness(solved ? 1.02f : .83f);
        UpdateWaterRoutes(true);
    }

    private bool WaterAllowsPath(Path path) => visibleWater != WaterLayer.Pond && (path.gate switch
    {
        10 => solved && waterFrontGap.Ready,
        11 => solved && waterBackGap.Ready,
        15 => waterFrontGap.Ready,
        12 => PavilionReady && solved && waterUpperGap.Ready,
        WaterTerraceGate => TerraceOpen,
        WaterRearExitGate => visibleWater == WaterLayer.Falls && TerraceOpen,
        _ => false
    });

    private void UpdateWaterRoutes(bool immediate = false)
    {
        UpdateWaterGaps(immediate);
        bool approachPool = !solved || (waterMemories & 1) == 0;
        bool needCouplet = PavilionReady && !waterCoupletSolved;
        bool findReflection = needCouplet && keeperSpoken && (waterMemories & 2) == 0;
        ShowRouteMark(waterNearStep, approachPool && at != station);
        springFish.ShowGuide(!solved && !waterFishDiving, at == station);
        ShowRouteMark(waterFrontStep, waterFrontGap.Ready && at == station);
        ShowRouteMark(waterReflection, findReflection && (at == 2 || at == stamp));
        if (keeperLight != null) ShowRouteMark(keeperLight, needCouplet && (at == 2 || at == waterBack));
        UpdateWaterRearExploration();
    }

    private void WaterArrival(int stop)
    {
        if (stop == station)
        {
            bool followingFish = waterFishApproach != null && waterFishApproach == travel;
            waterFishApproach = null;
            RecordWaterMemory(1);
            if (!solved)
            {
                if (followingFish) TriggerWaterFish();
                else
                {
                    viewRig.SetStationView(new Vector3(2.57f,1.40f,.61f), 0, 2.55f, 8);
                    ShowRouteFeedback(WaterHint(), 4.2f);
                }
            }
            else if (!keeperSpoken) viewRig.ClearStationView();
        }
        else if (stop == waterBack)
        {
            ShowWaterInvestigationView();
            RecordWaterMemory(2);
            ShowRouteFeedback("看清了，泉水是從岩石縫裡湧出的。", 4.5f);
        }
        else if (stop == 2 && solved)
        {
            viewRig.SetStationView(new Vector3(-1.87f,3.95f,.64f),0,4.91f);
            ShowRouteFeedback(WaterHint(), 4.0f);
        }
        else if (stop == stamp && !waterCoupletSolved) ShowWaterInvestigationView();
        else if (!keeperSpoken || !ArriveAtWaterRear(stop))
            viewRig.ClearStationView();
        UpdateWaterRoutes();
    }

    private void ShowWaterInvestigationView() => viewRig.SetStationView(new Vector3(-3.10f, 2.76f, .01f), 0, 3.86f);

    private void ShowWaterRearView()
    {
        // A preceding orbit during the clue search must not hide the new dot behind the roof.
        viewRig.ResetView();
        viewRig.SetStationView(new Vector3(-.42f,4.52f,3.88f),183,2.85f,12);
    }

    private void RecordWaterMemory(int bit)
    {
        if ((waterMemories & bit) != 0) return;
        waterMemories |= bit;
        SaveBook();
    }

    private IEnumerator RaisePavilionAfterDive()
    {
        yield return new WaitForSeconds(.24f);
        waterFishDiving = false;
        solved = waterFishTriggered = true;
        Progress |= 1;
        SaveBook();
        if (waterSource) waterSource.SetGuideBrightness(1.02f);
        viewRig.islandCenter = originalWaterCenter;
        viewRig.overviewSize = originalWaterScale;
        viewRig.outline = originalWaterOutline;
        viewRig.ClearStationView();
        viewRig.ResetView();
        ShowRouteFeedback("柳徑漸長，亭子隨山勢升起。", WaterTrailDuration);
        PlayRouteSound(RouteSound.Stone, waterFrontGap.Center);
        yield return RevealWaterLayer(WaterLayer.Pavilion);
        if (!waterFishStarCollected)
        {
            Vector3 release = springFish.Target;
            release.y = Mathf.Max(release.y, 1.49f);
            Vector3 shore = stops[station].position + new Vector3(.64f, .70f, .17f);
            waterFishStar = new GameObject("水樂亭 · 泉星").AddComponent<SpringFishStar>();
            waterFishStar.Launch(transform, View, release, shore);
        }
        UpdateWaterRoutes();
        ShowRouteFeedback("池岸石階接好了。循白點往上走。", 2.6f);
    }

    private IEnumerator RaiseWaterfallAtTerrace()
    {
        unveilingWater = true;
        ShowRouteMark(waterRearCrossingDot, false);
        ShowRouteFeedback("泉聲漸近，亭後的山路展開了。", 3.6f / TrailRevealSpeed);
        // Hold on the footfall briefly, then open the view along the water.
        yield return new WaitForSeconds(.28f);
        viewRig.ResetView();
        viewRig.SetStationView(new Vector3(.69f, 3.1f, 2.40f), -38, 6.44f, 5);
        PlayRouteSound(RouteSound.Stone, stops[waterRearCrossing].position);
        yield return RevealWaterLayer(WaterLayer.Falls);
        yield return new WaitForSeconds(.88f);
        if (at == waterRearCrossing && !moving && !GardenUiOpen)
        {
            ArriveAtWaterRear(waterRearCrossing);
            viewRig.EaseIntoView(1.64f);
        }
    }

    private string WaterHint()
    {
        if (unveilingWater) return visibleWater == WaterLayer.Pond
            ? "柳徑漸長，亭子隨山勢升起。" : "亭後的山路正在展開。";
        if (waterFishDiving) return "等小魚潛入水中。";
        if (!solved) return at == station
            ? "點青色水紋裡的小魚，喚出山路。"
            : "點池中的發光小魚，或先循白點走到池邊。";
        if ((waterMemories & 1) == 0) return "點池邊的白點，去聽泉。";
        bool starAvailable = waterFishStar && waterFishStar.CanCollect;
        if (at == station) return waterFrontGap.Ready
            ? starAvailable ? "循白點登上轉臺，也可以先收下泉星。" : "循白點踏過接好的池岸石階。"
            : "等池岸石階接好，再往上走。";
        if (!waterCoupletSolved)
        {
            bool sourceSeen = (waterMemories & 2) != 0;
            if (!keeperSpoken) return at == stamp ? "點守境人，補全楹聯「風送岩□潤墨池」。" : "循白點到亭邊，向守境人請教楹聯。";
            if (at == stamp) return sourceSeen ? "點守境人，繼續補楹聯。" : "循白點去背坡，看看泉水從哪裡冒出來。";
            if (at == waterBack || sourceSeen) return "點亭邊的白點，去見守境人。";
            return at == 2 ? "可上亭見守境人，也可去背坡看看泉水的出處。" : "循石階上亭，或先去背坡找到泉水的出處。";
        }
        return WaterCaveHint();
    }

    private void WaterBlocked()
    {
        if ((!solved || !waterFrontGap.Ready) && at == station) ShowRouteFeedback(WaterHint(), 2.0f);
        else if (at == station) waterFrontStep.Pulse();
        else if (!solved || (waterMemories & 1) == 0) waterNearStep.Pulse();
        else if (!waterCoupletSolved)
        {
            if (waterReflection.Showing) waterReflection.Pulse();
            if (keeperLight.Showing) keeperLight.Pulse();
            ShowRouteFeedback(WaterHint(), 2.0f);
        }
        else WaterCaveNextDot().Pulse();
    }

    private bool WaterPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            waterStarPressed = waterFishStar && waterFishStar.Hit(View, screen);
            if (!waterStarPressed && (solved || waterFishDiving || !springFish || !springFish.Hit(View, screen))) return false;
            waterPointerDown = screen;
            return true;
        }
        if (phase == 1) return true;
        bool starClick = waterStarPressed;
        waterStarPressed = false;
        float tolerance = Mathf.Max(16f, View.pixelHeight * .031f);
        if (phase != 2 || (screen - waterPointerDown).sqrMagnitude > tolerance * tolerance) return true;
        if (starClick)
        {
            if (!waterFishStarCollected && waterFishStar && waterFishStar.Hit(View, screen))
            {
                waterFishStarCollected = true;
                waterFishStar.Gather(chicken.transform.position + Vector3.up * .65f);
                SaveBook();
                PlayChime(2);
                ShowRouteFeedback("泉星已收進遊園冊。", 2.5f);
            }
            return true;
        }
        if (at == station) TriggerWaterFish();
        else if (GoTo(station))
        {
            waterFishApproach = travel;
            ShowRouteFeedback("小雞循著小魚的水紋走到池邊。", 2.1f);
        }
        return true;
    }

    private void TriggerWaterFish()
    {
        if (solved || waterFishDiving || at != station) return;
        waterFishDiving = true;
        springFish.Dive();
        springFish.ShowGuide(false, true);
        StartCoroutine(RaisePavilionAfterDive());
    }

    private void ConfigureFish()
    {
        // Re-enter through the near bank without erasing the dialogue or seal.
        solved = false;
        stamped = (collected & 2) != 0;
        BuildFishShoreRailing();
        if (bridge) bridge.gameObject.SetActive(false);
        ConfigureZhiyuCrossing();
        bridgeSchool = SpringPuzzleFish.BridgeSchool(GameObject.Find("Garden · real-time island geometry").transform);

        int eastBank = exit;
        stops[observation] = new Stop { label = "守境人 · 橋上", position = new(.30f, .95f, .70f) };
        stops[station] = new Stop { label = "主橋斷口", position = new(1.12f, .945f, .49f) };
        stops[stamp] = new Stop { label = "對岸橋段", position = new(2.98f, .861f, .42f) };
        var allStops = new List<Stop>(stops)
        {
            new() { label = "東岸石階", position = new(4.91f, 1.52f, 3.01f) }
        };
        stops = allStops.ToArray();
        paths[0].gate = FishWestWaterGate;
        paths = new Path[]
        {
            paths[0],
            new() { from = 0, to = observation, bends = new Vector3[] { new(-1.58f,.93f,.42f), new(-.55f,.95f,.70f) } },
            new() { from = observation, to = station, gate = FishApproachGate,
                bends = new Vector3[] { new(.72f,.95f,.68f) } },
            new() { from = station, to = stamp, gate = FishCrossingGate, bends = new Vector3[]
                { new(1.53f,.9315f,.42f), new(2.17f,.913f,.42f), new(2.79f,.8895f,.42f) } },
            new() { from = stamp, to = eastBank, gate = FishEastGate, bends = new Vector3[] { new(3.92f,.82f,.42f) } },
            new() { from = eastBank, to = FishEastLanding, gate = FishEastGate, bends = new Vector3[]
            {
                new(5.12f,.79f,.86f), new(5.12f,.89f,1.12f), new(5.12f,1.0f,1.36f),
                new(5.12f,1.10f,1.68f), new(5.12f,1.21f,1.92f), new(5.12f,1.31f,2.16f),
                new(5.12f,1.42f,2.40f), new(5.12f,1.52f,2.71f), new(5.10f,1.52f,2.84f)
            } }
        };

        westWaterDot = AddStopDot(WestWater, FishLight);
        fishStationLight = AddStopDot(station, FishLight);
        fishDock = AddStopDot(stamp, FishLight);
        ConfigureBridgeTrail();
        Vector3 mounting = StoneMarkPosition(new Vector3(1.25f, .945f, .88f));

        fishCatchBase = DressedStone("白玉扣 · 石底座", transform, mounting + Vector3.up * .014f,
            new Vector3(.26f, .055f, .26f), .027f, CutStone);
        fishCatch = DressedStone("白玉扣 · 橋板", transform, mounting + Vector3.up * .05f,
            new Vector3(.20f, .060f, .18f), .032f, WarmStone);
        fishCatchGlow = AddWayfindingDot(fishCatch.position + Vector3.up * .036f, FishLight, flat: true);
        AddBridgeFishInlay();
        UpdateFishRoutes();
    }

    private void AddBridgeFishInlay()
    {
        Vector3 center = stops[stamp].position + new Vector3(.25f, 0, -.08f);
        Vector3 OnPaving(float x, float z) => StoneMarkPosition(center + new Vector3(x, 0, z));
        var mesh = new Mesh { name = "主橋 · 魚紋" };
        mesh.vertices = new[]
        {
            OnPaving(.158f,0), OnPaving(.016f,-.091f), OnPaving(-.118f,0), OnPaving(.016f,.091f),
            OnPaving(-.099f,0), OnPaving(-.208f,-.077f), OnPaving(-.208f,.077f)
        };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
        mesh.RecalculateNormals();
        mechanismMeshes.Add(mesh);
        var mark = new GameObject(mesh.name);
        mark.transform.SetParent(transform, false);
        mark.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = mark.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = stonePuzzleMaterial;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var properties = new MaterialPropertyBlock();
        properties.SetColor("_Color", new Color(.67f, .53f, .31f));
        renderer.SetPropertyBlock(properties);
    }

    private void UpdateFishRoutes()
    {
        bool ashore = !viewRig.FishEyeActive;
        bool allowSwim = ashore && (keeperSpoken || fishSwimUnlocked);
        ShowRouteMark(westWaterDot, allowSwim && !growingIsland && at != WestWater &&
            (at == 0 || at == observation || at == stamp));
        bool findCatch = ashore && !solved;
        ShowRouteMark(fishStationLight, allowSwim && !solved && at != station);
        ShowRouteMark(fishCatchGlow, findCatch && keeperSpoken && at == station && bridgeDiveThisVisit);
        ShowRouteMark(fishDock, ashore && BridgeDeckReady && at != stamp &&
            (!EastStepsReady || at == observation || at == station || at == 0 || at == WestWater));
        ShowBridgeTrail(ashore && EastStepsReady);
    }

    private void FishArrival(int stop)
    {
        routeFeedbackUntil = 0;
        if (CanRideFish && (stop == WestWater || !bridgeDiveThisVisit))
            RideFish();
        else if (stop >= FishEastLanding && EastStepsReady) FrameBridgeTrail(stop);
        else viewRig.ClearStationView();

        if (stop == stamp && BridgeDeckReady && islandStage == 2)
        {
            bool firstVisit = !stamped;
            Collect();
            RiseTo(3);
            ShowRouteFeedback(firstVisit ? "魚趣籤已入冊。東岸的石階正沿山展開。" : "踏上魚紋，東岸的石階再度展開。", IslandRevealDuration);
        }
        UpdateFishRoutes();
    }

    private string FishHint()
    {
        if (!keeperSpoken && !fishSwimUnlocked) return "先點橋上的白點，與莊子對話。";
        if (!keeperSpoken) return "隨小魚游一趟體會樂趣，再回橋上找守境人補全「知□」。";
        if (growingIsland) return islandStage == 1 ? "對岸的石坊與橋面正從水中升起。" : "東岸的石階正沿山展開。";
        if (EastStepsReady) return BridgeTrailHint();
        if (BridgeDeckReady) return "點魚紋旁的白點，過橋收下魚趣籤。";
        if (at == station) return bridgeDiveThisVisit ? "點斷口旁的白玉扣，升起橋板和石坊。" : "點「魚的視角」，隨魚去看看橋底。";
        return bridgeDiveThisVisit ? "回主橋斷口，點白玉扣接通橋面。" : "循橋上的白點到斷口，化作小魚看看橋底。";
    }

    private void FishBlocked()
    {
        if (growingIsland) return;
        if (!keeperSpoken) keeperLight.Pulse();
        else if (!solved && at == station) fishCatchGlow.Pulse();
        else if (!solved) fishStationLight.Pulse();
        else if (!EastStepsReady) fishDock.Pulse();
        else if (FishTrailNext >= 0) fishTrailDots[FishTrailNext].Pulse();
        ShowRouteFeedback(FishHint(), 2.5f);
    }

    private bool FishPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            if (!keeperSpoken || !bridgeDiveThisVisit || solved || !AtReach(stops[station].position, .55f) || !HitsFishCatch(screen))
                return false;
            fishCatchPress = screen;
            return true;
        }

        if (phase == 2 && (screen - fishCatchPress).magnitude <= View.pixelHeight * .024f && HitsFishCatch(screen))
        {
            solved = zhiyuCrossingOpened = true;
            Progress |= 2;
            SaveBook();
            UpdateZhiyuCrossing();
            PlayRouteSound(RouteSound.Stone, zhiyuCrossing.Center);
            RiseTo(2);
            UpdateFishRoutes();
            ShowRouteFeedback(FishHint(), 3.2f);
        }
        return true;
    }

    private bool HitsFishCatch(Vector2 screen)
    {
        if (!View.pixelRect.Contains(screen) || !NearPointer(screen, fishCatch.position, .16f)) return false;
        Ray ray = View.ScreenPointToRay(View.WorldToScreenPoint(fishCatch.position));
        float distance = Vector3.Dot(fishCatch.position - ray.origin, ray.direction);
        return distance > 0 && !Physics.Raycast(ray, distance - .065f, 1, QueryTriggerInteraction.Ignore);
    }

    private Transform DressedStone(string label, Transform parent, Vector3 localPosition, Vector3 size, float cut,
        Color pigment, Material finish = null)
    {
        if (!finish)
        {
            if (!stonePuzzleMaterial)
            {
                stonePuzzleMaterial = new Material(Shader.Find("Standard"));
                stonePuzzleMaterial.SetFloat("_Glossiness", .21f);
            }
            finish = stonePuzzleMaterial;
        }
        var part = new GardenStoneMesh();
        part.Prism(Vector3.zero, size, cut, Mathf.Min(.014f, size.y * .27f));
        Mesh mesh = part.Render(parent, label, finish, pigment);
        mechanismMeshes.Add(mesh);
        Transform node = parent.GetChild(parent.childCount - 1);
        node.localPosition = localPosition;
        return node;
    }

    private sealed class RouteLatch
    {
        internal Transform arm;
        internal Quaternion closed, open;
        internal bool passable;

        internal void Open(bool value, bool immediate = false)
        {
            passable = value;
            if (immediate) arm.rotation = value ? open : closed;
        }

        internal void Tick()
        {
            arm.rotation = Quaternion.RotateTowards(arm.rotation, passable ? open : closed, Time.deltaTime * 185);
        }
    }

    private RouteLatch MakeRouteLatch(Vector3 center, Vector3 along, float width, string label)
    {
        Vector3 cross = Vector3.Cross(Vector3.up, along);
        var root = new GameObject(label).transform;
        root.SetParent(transform, false);
        root.position = center - cross * width * .5f;
        DressedStone("石柱", root, Vector3.up * .17f, new Vector3(.14f,.34f,.14f), .025f, CutStone);
        DressedStone("石柱帽", root, Vector3.up * .36f, new Vector3(.19f,.068f,.19f), .024f, WarmStone);
        var arm = new GameObject("轉向欄").transform;
        arm.SetParent(root, false);
        arm.localPosition = Vector3.up * .23f;
        DressedStone("欄杆", arm, Vector3.forward * width * .47f,
            new Vector3(.088f,.099f,width), .024f, WarmStone);
        return new RouteLatch { arm = arm, closed = Quaternion.LookRotation(cross), open = Quaternion.LookRotation(-along) };
    }

}
