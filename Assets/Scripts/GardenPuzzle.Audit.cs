using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private static AudioSource auditMusicSource;
    private static GardenAtmosphere.Mode? expectedAtmosphere;
    private static readonly (float yaw, float pitch)[] StageViews = { (0, 0), (68, 14) };

    private bool CheckExitLight(bool lit)
    {
        bool Ready(Transform sill) => sill && sill.gameObject.activeInHierarchy == lit &&
            !sill.GetComponent<Collider>() && sill.GetComponent<MeshRenderer>().sharedMaterial == exitLight;
        if (exitLight && exitLight.shader.isSupported && Ready(exitThreshold) &&
            (Chapter != 2 || Ready(secondThreshold)) && (lit ? exitIllumination > .5f : exitIllumination == 0))
            return true;
        Fail($"Exit light mismatch, expected lit={lit} at {at}, reveal={exitIllumination:F2}");
        return false;
    }

    // Also check persistent sources after a chapter switch, and again after
    // interactions. Only music, harp and short UI/collection cues may remain.
    private bool CheckQuietScene()
    {
        if (Chapter == 0) return true;
        foreach (var source in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (source == GardenMusic.Playback || source == audioSource || source == harpSource) continue;
            Fail($"Unexpected audio source in {Chapter + 5}: {source.name} / {source.clip}");
            return false;
        }
        Debug.Log($"QUIET SCENE {Chapter + 5}: no spring or route noise source");
        return true;
    }

    // Use gameplay pace, including a U-turn and sub-centimetre last steps.
    // Fixed simulation deltas only apply to this isolated, save-free audit.
    private IEnumerator AuditFacing(string directory)
    {
        int toward = Chapter switch { 0 => station, 1 => observation, 2 => PoetryLowTurn, _ => 1 };
        WalkRail road = System.Array.Find(walkRails, r => r.path.from == 0 && r.path.to == toward);
        if (road == null) { Fail("Missing entrance route"); yield break; }
        Transform bird = chicken.transform;
        Vector3 first = Vector3.ProjectOnPlane(road.points[1] - road.points[0], Vector3.up);
        float entrance = Vector3.Angle(bird.forward, first);
        var sheet = chicken.leftFoot.parent;
        var head = sheet ? sheet.Find("Head") : null;
        var pieces = chicken.body.GetComponentsInChildren<MeshRenderer>(true);
        if (!head || pieces.Length != 6 || sheet.Find("Foot.L") != chicken.leftFoot ||
            sheet.Find("Foot.R") != chicken.rightFoot || !chicken.cuiyuLeftWing || !chicken.cuiyuRightWing ||
            sheet.Find("Wing.L") != chicken.cuiyuLeftWing || sheet.Find("Wing.R") != chicken.cuiyuRightWing ||
            Vector3.Dot((head.position - sheet.position).normalized, bird.forward) < .4f ||
            System.Array.Exists(pieces, part => !part.sharedMaterial ||
                part.sharedMaterial.shader.name != "Huishan/Ivory Paper" || !part.sharedMaterial.shader.isSupported))
        { Fail($"PaperChick rig mismatch: head={head}, pieces={pieces.Length}, parent={sheet}, left wing={chicken.cuiyuLeftWing}"); yield break; }
        Debug.Log($"PAPER CHICK {Chapter+5}: six paper folds and four hinges verified");
        Debug.Log($"FACING ENTRY {Chapter+5}: angle={entrance:F2}, forward={bird.forward}, road={first.normalized}");
        yield return SaveImage(directory, $"entry-{Chapter+5}");
        filming = true;
        captureLandscape = true;
        // Close-ups use the actual chapter light and route orientation.
        float angle = Mathf.DeltaAngle(View.transform.eulerAngles.y, bird.eulerAngles.y);
        float side = Chapter switch { 0 => -117, 1 => 135, 2 => 68, _ => -68 };
        viewRig.SetKeeperView(bird.position + Vector3.up*.51f, .98f, angle + side, Chapter == 1 ? -12f : 3f, true);
        yield return new WaitForSecondsRealtime(.85f);
        yield return SaveImage(directory, $"paper-{Chapter+5}");
        viewRig.ClearKeeperView();
        captureLandscape = false;
        foreach (int rate in new[] { 30, 60, 120, 144 })
        {
            Time.captureDeltaTime = 1f / rate;
            yield return null;
            int samples = 0, strides = 0;
            float worst = 0;
            foreach (bool returning in new[] { false, true })
            {
                float reach = Chapter is 2 or 3 ? 1.07f : .53f;
                if (!BeginWalk(PlanWalk(new WalkSpot(road, returning ? .043f : reach))))
                { Fail("Cannot test the entrance walk"); yield break; }
                int frames = 0;
                while (moving)
                {
                    if (++frames > rate * 2) { Fail("Turn did not finish"); yield break; }
                    Vector3 before = bird.position;
                    yield return null;
                    Vector3 step = Vector3.ProjectOnPlane(bird.position - before, Vector3.up);
                    if (step.sqrMagnitude < 1e-9f) continue;
                    worst = Mathf.Max(worst, Vector3.Angle(bird.forward, step));
                    samples++;
                    if (chicken.body.localPosition.y > .001f) strides++;
                }
            }
            Debug.Log($"FACING {Chapter+5} {rate}Hz: max={worst:F1} moving={samples} stride={strides}");
            if (entrance > 1f || worst > 46f || strides == 0)
            { Fail("Cuiyu faces away from the route or has no walking gait"); yield break; }
        }
        Time.captureDeltaTime = 0;
        filming = false;
        if (Chapter < 3) UnityEngine.SceneManagement.SceneManager.LoadScene(Chapter + 1);
        else
        {
            Debug.Log("FACING ALL CHAPTERS PASSED");
            Application.Quit();
        }
    }

    private IEnumerator CheckGame(string directory)
    {
        if (!interfaceFont || !interfaceFont.HasCharacter('遊') || !interfaceFont.HasCharacter('冊') ||
            !interfaceFont.HasCharacter('籤') || !interfaceFont.HasCharacter('矚') || !interfaceFont.HasCharacter('簷') ||
            System.Array.IndexOf(interfaceFont.fontNames, "Huiwen-MinchoGBK") < 0)
        {
            Fail("The embedded Huiwen interface font was not loaded");
            yield break;
        }
        Debug.Log($"GARDEN FONT {Chapter + 5}: {interfaceFont.name} ({string.Join(", ", interfaceFont.fontNames)})");
        Directory.CreateDirectory(directory);
        yield return new WaitForSecondsRealtime(1);
        if (!CheckExitLight(false) || !CheckQuietScene()) yield break;
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-facing") >= 0)
        {
            yield return AuditFacing(directory);
            yield break;
        }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-poetry-route") >= 0)
        {
            if (Chapter == 3)
            {
                if (Poems == 0 || !poetryBlankSolved || (keeperVisits & 4) == 0 || at != 0)
                { Fail("Unexpected state after the poetry crossing"); yield break; }
                yield return SaveImage(directory,"08-arrived");
                Debug.Log("POETRY ENTERED 08");
                Application.Quit();
            }
            else yield return AuditPoetryRoute(directory);
            yield break;
        }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-rice") >= 0)
        {
            yield return AuditRicePickup(directory);
            yield break;
        }
        if (!viewRig || viewRig.VisibleDistantIslands != 3)
        {
            Fail("Three distant islands should be inside the camera's far viewing range");
            yield break;
        }
        AudioSource music = GardenMusic.Playback;
        if (!music || !music.clip || !music.loop || music.isPlaying || music.volume > .001f ||
            GardenMusic.IsEnabled || !GardenMusic.DebugMuted ||
            Chapter != 0 && auditMusicSource && auditMusicSource != music)
        { Fail("The debug score must remain loaded, silent and stopped across scene changes"); yield break; }
        auditMusicSource = music;
        Debug.Log($"GARDEN MUSIC OFF {Chapter + 5}: muted, stopped and at zero volume");
        if (Chapter > 0)
        {
            for (int i=2; i<=3; i++)
            {
                var r = rises[i];
                if (islandStage != 1 || r.floor.gameObject.activeInHierarchy || r.hall.gameObject.activeInHierarchy ||
                    r.rock.gameObject.activeInHierarchy || r.planting.gameObject.activeInHierarchy ||
                    r.path.gameObject.activeInHierarchy || r.landings.gameObject.activeInHierarchy)
                { Fail("The opening contains later terrain."); yield break; }
            }
            yield return CapturePoetryView(directory,$"0{Chapter+5}-rise-1");
            yield return CaptureGardenStage(directory, 1);
        }
        CaptureStart(directory);
        if (Chapter == 0) yield return new WaitForSecondsRealtime(.45f);
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-palettes") >= 0)
            yield return AuditPalettes(directory);
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-atmosphere") >= 0)
            yield return AuditAtmospheres(directory);
        if (Chapter == 2 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-poetry") >= 0)
        {
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-pool-film") >= 0)
                yield return FilmPoolPassage(directory);
            else if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-cloud-film") >= 0)
                yield return FilmRuyi(directory);
            else yield return AuditPoetry(directory);
            yield return null;
            Debug.Log("GARDEN ARCH VIEW TEST FINISHED");
            Application.Quit();
            yield break;
        }
        if (Chapter == 1 || Chapter == 3) yield return AuditWalker(directory);
        if (Chapter is 1 or 2 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-island-revisit") >= 0)
            yield return AuditIslandReturn();
        else switch (Chapter)
        {
            case 0: yield return AuditWater(directory); break;
            case 1: yield return AuditFish(directory); break;
            case 2: yield return AuditPoetry(directory); break;
            case 3: yield return AuditCave(directory); break;
        }
        if (Chapter == 0 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-pond-quick") >= 0)
            yield break;
        if (Chapter > 0 && islandStage != 3) { Fail("The final rise was missed."); yield break; }
        if (!CheckExitLight(true) || !CheckQuietScene()) yield break;
        if (!CanLeave) { Fail("Cannot leave after completing the route"); yield break; }
        if (!GardenMusic.DebugMuted || music.isPlaying || !AuditBuildingSurfaces())
        { Fail("The completed scene has an unexpected finish or debug music"); yield break; }
        Debug.Log($"GARDEN PASS {Chapter + 5}: seals={collected}, mechanisms={Progress}, poems={Poems}, legacyDesk={legacyDeskSeals}");
        yield return CaptureGardenStage(directory, 3);
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-gallery") >= 0)
            yield return CaptureGardenGallery(directory);
        if (Chapter == 1 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-bridge-only") >= 0)
        {
            Application.Quit();
            yield break;
        }
        Continue();
        if (Chapter != 3) yield break;
        if (!finished) { Fail("Reached the final landing without the ending"); yield break; }
        yield return new WaitForSecondsRealtime(1.4f);
        yield return SaveImage(directory, "ending");
        ToggleBook();
        ToggleBook();
        SelectBookPage(2);
        if (!endingDismissed || !bookOpen || bookPage != 2)
        { Fail("Could not open the poetry page from the ending"); yield break; }
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "journal-poetry");
        ToggleBook();
        Debug.Log("GARDEN ALL CHAPTERS PASSED");
        Application.Quit();
    }

    private IEnumerator CaptureGardenStage(string directory, int stage)
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-stage-gallery") < 0)
            yield break;
        bool settled = Chapter == 0
            ? !unveilingWater && visibleWater == (WaterLayer)(stage - 1) && WaterLayerActive(visibleWater)
            : !growingIsland && islandStage == stage;
        if (!settled) { Fail($"Cannot photograph unsettled stage {Chapter + 5}/{stage}"); yield break; }

        // Keep the same scale and angle across the three stages. The empty
        // space in early stages shows exactly where the island grows later.
        Vector3 center = Chapter == 0 ? originalWaterCenter : fullIslandCenter;
        float size = Chapter == 0 ? originalWaterScale : fullIslandSize;
        Vector3[] points = Chapter == 0 ? originalWaterOutline : fullIslandOutline;
        yield return viewRig.CaptureOverview(center, size, points, StageViews,
            view => CapturePoetryView(directory, $"stage-{Chapter + 5}-{stage}-{view:00}"));
        Debug.Log($"GARDEN STAGE GALLERY {Chapter + 5}/{stage}: {StageViews.Length} views");
    }

    // Photograph the fully revealed gardens without HUD. The normal player
    // and ordinary audit never enter this camera sequence.
    private IEnumerator CaptureGardenGallery(string directory)
    {
        bool restoreEnding = endingDismissed;
        if (finished) endingDismissed = true;
        viewRig.ClearKeeperView();
        viewRig.ClearStationView();
        viewRig.ResetView();
        viewRig.reading = false;
        int id = Chapter + 5;
        // Normal overview framing fits the island outline at every heading.
        // Do not use station framing: a closer target would crop the island.
        (float yaw, float pitch)[] views = { (0, 0), (68, 2), (145, 0), (236, -4), (308, 20) };
        for (int i = 0; i < views.Length; i++)
        {
            viewRig.Frame(views[i].yaw, false, views[i].pitch);
            yield return CapturePoetryView(directory, $"gallery-{id}-{i+1:00}");
        }
        viewRig.ClearStationView();
        viewRig.Frame(0, false);
        endingDismissed = restoreEnding;
    }

    private bool AuditBuildingSurfaces()
    {
        var island = GameObject.Find("Garden · real-time island geometry");
        var pieces = new System.Collections.Generic.HashSet<string>();
        int stairs = 0;
        int matte = 0;
        foreach (var surface in island.GetComponentsInChildren<MeshRenderer>())
        {
            var mat = surface.sharedMaterial;
            if (!mat) continue;
            string label = surface.name;
            if (label == "知魚橋 · 活動橋段 · 活動石面") label = surface.transform.parent.name;
            var part = ArchitectureLook.Identify(label);
            if (Chapter == 1 && ArchitectureLook.IsShoreStone(label))
            {
                if (mat.shader.name != "Huishan/Island" || mat.GetFloat("_MatteStone") != 1)
                { Debug.LogError("Unexpected shore finish on " + label); return false; }
                matte++;
            }
            bool glazed = mat.shader.name == ArchitectureLook.ShaderName;
            if (part.HasValue != glazed || glazed && mat.GetFloat("_Part") != (float)part.Value)
            { Debug.LogError("Unexpected building finish on " + label); return false; }
            if (glazed) pieces.Add(label);
            if (!label.Contains("统一尺度石阶")) continue;
            if (mat.shader.name != "Huishan/Island")
            { Debug.LogError("Unexpected stair finish on " + label); return false; }
            stairs++;
        }
        // 水乐亭 leaves its stone platform and balustrade on the original
        // material, so chapter 0 finishes five meshes rather than seven.
        int expected = Chapter switch { 0 => 5, 1 => 2, 2 => 4, _ => 5 };
        if (Chapter == 3 && pieces.Contains("天光 · 原石階")) expected = 6;
        if (Chapter == 1)
        {
            foreach (var surface in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                var material = surface.sharedMaterial;
                if (!material || material.shader.name != ArchitectureLook.ShaderName) continue;
                // Restored floating masonry uses the same shader, but does not glaze the shore.
                if (material.GetFloat("_IsFragment") > .5f && surface.transform.parent &&
                    surface.transform.parent.name == "碎片 · 殘構群") continue;
                string label = surface.name == "知魚橋 · 活動橋段 · 活動石面" ? surface.transform.parent.name : surface.name;
                if (!ArchitectureLook.IsZhiyuGlow(label))
                { Debug.LogError("Unexpected porcelain outside the bridge: " + label); return false; }
            }
            Debug.Log($"ZHIYU SHADE: {matte} matte shore sections, porcelain only on bridge and gate");
            if (matte < 11) return false;
        }
        string finish = Chapter == 1 ? "matte" : "original";
        Debug.Log($"GARDEN ARCHITECTURE {Chapter+5}: {pieces.Count}/{expected} finished meshes, {stairs} {finish} stair sections");
        return pieces.Count == expected && stairs > 0;
    }

    private IEnumerator AuditPoetryRoute(string directory)
    {
        bool viaSide = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-poetry-side") >= 0;
        if (Chapter != 2 || Poems != 0 || ChapterGrainCount(2) != 0 ||
            !AuditPoetryMarker(PoetryEntranceLook,poetryEntryGlyph))
        { Fail("Expected a fresh poetry entrance"); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return new WaitForSecondsRealtime(1.06f);
        if (!AuditPoetryMarker(CloudShoulder,poetryCloudGlyph))
        { Fail("Could not approach the cloud"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.94f);
        if (!AuditCloudTap()) { Fail("Could not ride the cloud"); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return new WaitForSecondsRealtime(1.05f);

        IEnumerator Tap(int destination, LightCue dot, string name)
        {
            yield return SaveImage(directory,"07-"+name);
            Vector3 screen = View.WorldToScreenPoint(dot.Position);
            int hit = RouteDotAt(screen);
            foreach (var (node, mark) in routeDots)
                if (mark.Showing && RouteDotAt(View.WorldToScreenPoint(mark.Position)) != node)
                { Fail($"Occluded poetry dot {name} at node {node}"); yield break; }
            Debug.Log($"POETRY DOT {name} from={at} screen={screen:F0} shown={dot.Showing} hit={hit} goal={destination}");
            if (!AuditRouteDot(destination,dot))
            { Fail("Cannot tap the visible poetry dot "+name); yield break; }
            yield return new WaitWhile(() => moving || growingIsland);
            yield return new WaitForSecondsRealtime(.95f);
            if (at != destination) Fail("Wrong destination "+name);
        }
        IEnumerator Rear(string prefix)
        {
            yield return Tap(RearLanding,rearStart,prefix+"-start");
            yield return Tap(CaveRearTurn,rearTurn,prefix+"-bend");
            if (viaSide)
            {
                yield return Tap(RearLanding,backToLanding,"retraced");
                yield return Tap(CaveRearTurn,rearTurn,"bend-again");
            }
            yield return Tap(RearFoot,rearFoot,prefix+"-foot");
            if (PoetryExitOpen) yield return Tap(RearCave,rearDoor,prefix+"-door");
            else yield return Tap(RearMouth,caveThreshold,prefix+"-threshold");
        }
        if (viaSide)
        {
            yield return Rear("early");
            if (!CheckExitLight(false)) yield break;
            if (CanLeave || PoetryExitOpen) { Fail("Bypassed the keeper"); yield break; }
            yield return Tap(stamp,backFromCave,"return");
        }
        else yield return Tap(stamp,keeperLight,"keeper");
        yield return AuditCompleteKeeperDialogue();
        yield return new WaitForSecondsRealtime(.96f);
        if (!PoetryExitOpen || !poetryExitCue.Showing) { Fail("Side exit did not open"); yield break; }
        if (!CheckExitLight(true)) yield break;
        if (viaSide) yield return Tap(exit,poetryExitCue,"exit");
        else yield return Rear("late");
        if (!CanLeave) { Fail("Unable to leave poetry"); yield break; }
        Debug.Log($"POETRY CROSSING side={viaSide} pages={Poems} grains={ChapterGrainCount(2)}");
        Continue();
    }

    private IEnumerator AuditRicePickup(string directory)
    {
        var grain = chapterRiceGrains[0];
        if (!grain || !grain.CanCollect || ChapterGrainCount(Chapter) != 0)
        { Fail("First grain is not available"); yield break; }
        yield return SaveImage(directory,"rice-before");
        Vector2 hit = View.WorldToScreenPoint(grain.Position);
        if (!HandleGardenPointer(hit,0) || !HandleGardenPointer(hit,2) || !ShowingRice ||
            !ricePortrait.IsCreated() || ChapterGrainCount(Chapter) != 1)
        { Fail("Tap did not open the rice portrait or save the grain"); yield break; }

        Vector3 feet = chicken.transform.position;
        CollectRiceGrain(0);
        foreach (float t in new[] { .24f,.48f,.60f,.80f,1.23f,1.35f })
        {
            while (riceAge < t && ShowingRice) yield return null;
            if (!ShowingRice || !riceFrost.isActiveAndEnabled || chicken.transform.position != feet || ChapterGrainCount(Chapter) != 1)
            { Fail("Missing blurred portrait, extra collection or movement during presentation"); yield break; }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory,$"rice-{Mathf.RoundToInt(t*100):D3}.png"));
        }
        yield return new WaitWhile(() => ShowingRice);
        if (!riceChimed || riceFrost.enabled || viewRig.showingPickup || chapterRiceGrains[0] || ChapterGrainCount(Chapter) != 1)
        { Fail("Grain did not settle in the book"); yield break; }
        yield return SaveImage(directory,"rice-after");
        if (Chapter == 1)
        {
            // The second grain unlocks after speaking with the keeper.
            if (chapterRiceGrains[1].CanCollect || !AuditRouteDot(observation, keeperLight))
            { Fail("Unexpected access on the west shore or blocked route"); yield break; }
            yield return new WaitWhile(() => moving);
            yield return AuditCompleteKeeperDialogue();
            yield return new WaitForSecondsRealtime(.85f);
            CollectRiceGrain(1);
            if (!ShowingRice || ChapterGrainCount(Chapter) != 2)
            { Fail("The second grain did not get its own presentation"); yield break; }
            yield return new WaitForSecondsRealtime(.18f);
            riceFastForward = true;
            float deadline = Time.unscaledTime + .65f;
            while (ShowingRice && Time.unscaledTime < deadline) yield return null;
            if (ShowingRice || riceFrost.enabled || !riceChimed || viewRig.showingPickup || ChapterGrainCount(Chapter) != 2)
            { Fail("Skipping pickup lost a grain or left movement blocked"); yield break; }
            Debug.Log("RICE SKIP PASSED");
        }
        Debug.Log("RICE TAP PASSED");
        Application.Quit();
    }

    private IEnumerator AuditIslandReturn()
    {
        if (!stamped || FindPath(exit) != null || islandStage != 1)
        { Fail("An existing bookmark skipped the opening."); yield break; }
        if (Chapter == 1)
        {
            if (!keeperSpoken || solved || !AuditRouteDot(station,fishStationLight))
            { Fail("The returning visitor cannot reach the copper catch."); yield break; }
            yield return new WaitWhile(() => moving);
            yield return AuditSwimmer(auditDirectory, 5, false);
            Vector2 button = View.WorldToScreenPoint(fishCatch.position);
            if (!HandleGardenPointer(button,0) || !HandleGardenPointer(button,2) || !growingIsland)
            { Fail("The saved bridge could not be raised."); yield break; }
            yield return new WaitWhile(() => growingIsland);
            if (FindPath(exit) != null || !AuditRouteDot(stamp,fishDock))
            { Fail("The saved fish seal skipped the inlay."); yield break; }
            yield return new WaitWhile(() => moving);
            if (!EastStepsReady || !GoTo(station)) { Fail("The crossing cannot be retraced."); yield break; }
            yield return new WaitWhile(() => moving);
            if (!GoTo(stamp)) { Fail("Cannot cross to the inlay again."); yield break; }
            yield return new WaitWhile(() => moving);
        }
        else
        {
            if (poetryPaper.activeInHierarchy || !AuditPoetryMarker(PoetryEntranceLook,poetryEntryGlyph))
            { Fail("Entering with saved poetry exposed the paper early."); yield break; }
            yield return new WaitWhile(() => moving);
            yield return new WaitForSeconds(1.08f);
            if (islandStage != 2 || FindPath(exit) != null || !AuditPoetryMarker(PoetryPond,poetryPondGlyph))
            { Fail("The returning visitor cannot choose the pond first."); yield break; }
            yield return new WaitWhile(() => moving);
            yield return new WaitForSeconds(.82f);
            if (!AuditCloudTap()) { Fail("The return journey cannot board the cloud."); yield break; }
            yield return new WaitWhile(() => moving);
            if (Poems != 3 || !poetryPaper.activeInHierarchy || !GoTo(stamp))
            { Fail("Saved poetry did not reappear at the poetry keeper's table."); yield break; }
            yield return new WaitWhile(() => moving);
        }
        if (Chapter == 1) yield return AuditBridgeTrail(auditDirectory, true);
        else
        {
            if (islandStage != 3 || !GoTo(exit)) { Fail("The exit is closed on a return journey."); yield break; }
            yield return new WaitWhile(() => moving);
        }
        if (CanLeave) Debug.Log($"ISLAND REVISIT PASSED {Chapter+5}");
    }

    private IEnumerator AuditPalettes(string directory)
    {
        int[] shadesByChapter = { 3, 2, 0, 1 };
        string[] shades = { "金秋", "藍晶", "青玉", "晴翠" };
        int expected = shadesByChapter[Chapter];
        if (!View.TryGetComponent(out GardenLook look) || GardenLook.Label != shades[expected] ||
            Shader.GetGlobalFloat("_GardenLook") != expected + 1)
        { Fail($"The scene did not start in its default {shades[expected]} palette"); yield break; }
        Debug.Log($"GARDEN DEFAULT PALETTE {Chapter + 5}: {GardenLook.Label}");
        if (Chapter != 0) yield break;

        var atmosphere = GardenAtmosphere.Selected;
        for (int index = 0; index < shades.Length; index++)
        {
            look.Cycle(remember: false);
            if (GardenLook.Label != shades[index] || Shader.GetGlobalFloat("_GardenLook") != index + 1 ||
                GardenAtmosphere.Selected != atmosphere)
            { Fail($"The {shades[index]} palette did not apply independently of the weather"); yield break; }
            yield return new WaitForSecondsRealtime(.26f);
            yield return SaveImage(directory, $"palette-5-{index}");
        }
        Debug.Log("GARDEN PALETTES: all four original render presets passed");
    }

    private IEnumerator AuditAtmospheres(string directory)
    {
        if (!View.TryGetComponent(out GardenAtmosphere atmosphere) ||
            !View.TryGetComponent(out GardenAirWeather weather) ||
            !View.TryGetComponent(out GardenFireflies fireflies))
        { Fail("The ambience options are missing from the scene camera"); yield break; }

        bool Active(GardenAtmosphere.Mode mode) => GardenAtmosphere.Selected == mode &&
            weather.IsWeatherVisible == (mode is GardenAtmosphere.Mode.Mist or GardenAtmosphere.Mode.Rain) &&
            fireflies.FirefliesVisible == (mode == GardenAtmosphere.Mode.Fireflies);

        if (Chapter != 0 && expectedAtmosphere.HasValue && !Active(expectedAtmosphere.Value))
        { Fail("The atmosphere was not carried into the next scene"); yield break; }
        string palette = GardenLook.Label;
        for (int index = 0; index < GardenAtmosphere.Count; index++)
        {
            var mode = (GardenAtmosphere.Mode)index;
            atmosphere.Select(mode, remember: false);
            yield return new WaitForSecondsRealtime(.36f);
            if (!Active(mode) || GardenLook.Label != palette)
            { Fail($"The {GardenAtmosphere.Label(mode)} atmosphere is missing"); yield break; }
            yield return SaveImage(directory, $"atmosphere-{Chapter + 5}-{index}");
            if (Chapter == 0 && mode == GardenAtmosphere.Mode.Rain)
                yield return SaveImage(directory, "atmosphere-rain-motion");
        }

        if (Chapter == 0)
        {
            atmosphereMenuOpen = true;
            yield return SaveImage(directory, "atmosphere-choices");
            atmosphereMenuOpen = false;
        }
        var throughChapter = (GardenAtmosphere.Mode)((Chapter + 1) % GardenAtmosphere.Count);
        atmosphere.Select(throughChapter, remember: false);
        expectedAtmosphere = throughChapter;
        Debug.Log($"GARDEN ATMOSPHERE {Chapter + 5}: all four active states verified in the updated scene");
    }

    private void CaptureStart(string directory)
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-frames") >= 0)
            StartCoroutine(SaveImage(directory, "start-" + (Chapter + 5)));
    }

    private IEnumerator AuditWalker(string directory)
    {
        var actor = GameObject.Find(KeeperModels[Chapter]);
        if (!actor || !actor.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh ||
            filter.sharedMesh.name != "PaperWalker" || filter.sharedMesh.vertexCount != 1155 ||
            filter.sharedMesh.GetIndexCount(0) != 1314u || !actor.TryGetComponent(out MeshRenderer body) ||
            !body.enabled || body.sharedMaterial.shader.name != "Huishan/Paper Wanderer" ||
            body.sharedMaterial.renderQueue < 3000 || body.sharedMaterial.GetFloat("_InnerLight") <= 0 ||
            body.sharedMaterial.GetFloat("_Opacity") is <= 0 or >= 1)
        { Fail("Missing translucent paper wanderer in chapter " + (5 + Chapter)); yield break; }
        var lamps = actor.GetComponentsInChildren<Light>(true);
        var key = System.Array.Find(lamps, lamp => lamp.transform.localPosition.y > .6f);
        if (!key || !key.isActiveAndEnabled || key.type != LightType.Point || key.intensity <= 0 ||
            !body.bounds.Contains(key.transform.position) || (key.cullingMask & 1) == 0)
        { Fail("The paper light must be inside the robe and illuminate nearby stone."); yield break; }
        if (Chapter == 1)
        {
            var hem = System.Array.Find(lamps, lamp => lamp.transform.localPosition.y < .4f);
            Color transmitted = body.sharedMaterial.GetColor("_LightColor");
            if (!hem || !hem.isActiveAndEnabled || !Mathf.Approximately(hem.intensity, .32f) ||
                !Mathf.Approximately(key.intensity, .56f) ||
                !Mathf.Approximately(body.sharedMaterial.GetFloat("_InnerLight"), .68f) ||
                !Mathf.Approximately(body.sharedMaterial.GetFloat("_Opacity"), .72f) ||
                !Mathf.Approximately(transmitted.r, .65f) || !Mathf.Approximately(transmitted.g, 1f) ||
                !Mathf.Approximately(transmitted.b, .97f))
            { Fail("The bridge keeper is not using the fish-view reference paper and lights."); yield break; }
            Debug.Log("ZHIYU PAPER REFERENCE PASSED: translucent cyan paper and both authored lights");
        }
        Debug.Log($"PAPER LIGHT: {actor.name}, emission {body.sharedMaterial.GetFloat("_InnerLight"):F2}, opacity {body.sharedMaterial.GetFloat("_Opacity"):F2}");
        Debug.Log($"WALKER PRESENT: {actor.name}, height {body.bounds.size.y:F3}");
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-frames") < 0) yield break;
        float yaw = Chapter switch { 0 => 50, 1 => 70, 2 => 58, _ => 13 };
        viewRig.SetKeeperView(body.bounds.center, body.bounds.size.y*.78f, yaw, -10, true);
        yield return new WaitForSecondsRealtime(.85f);
        if (Chapter != 1 && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-light-check") >= 0)
        {
            var original = body.sharedMaterial;
            var dark = new Material(original);
            dark.SetFloat("_InnerLight",0);
            body.sharedMaterial = dark;
            foreach (var lamp in lamps) lamp.enabled = false;
            yield return null;
            yield return CapturePoetryView(directory,"unlit-" + (Chapter+5));
            body.sharedMaterial = original;
            Destroy(dark);
            foreach (var lamp in lamps) lamp.enabled = true;
            yield return null;
        }
        yield return CapturePoetryView(directory,"walker-" + (Chapter+5));
        viewRig.ClearKeeperView();
        yield return new WaitForSecondsRealtime(.80f);
    }

    private bool WaterLayerActive(WaterLayer stage) =>
        waterLand[(int)stage].gameObject.activeInHierarchy && waterFloor[(int)stage].gameObject.activeInHierarchy;
    private bool WaterLayerHidden(WaterLayer stage) =>
        !waterLand[(int)stage].gameObject.activeInHierarchy && !waterFloor[(int)stage].gameObject.activeInHierarchy;
    private bool IsPavilionStage() => !unveilingWater && visibleWater == WaterLayer.Pavilion &&
        WaterLayerActive(WaterLayer.Pavilion) && waterPavilion.localScale == Vector3.one &&
        keeperModel.transform.IsChildOf(waterPavilion) && keeperModel.gameObject.activeInHierarchy &&
        waterFrontGap.Ready && waterBackGap.Ready && waterUpperGap.Ready &&
        WaterLayerHidden(WaterLayer.Falls) && !waterfallEffects.gameObject.activeInHierarchy &&
        FindPath(stamp) != null && (FindPath(waterRearCrossing) != null) == TerraceOpen && FindPath(exit) == null;

    private bool TerraceReadyForWalk()
    {
        if (at != stamp || !AwaitingWaterfall || !WaterLayerHidden(WaterLayer.Falls) ||
            waterfallEffects.gameObject.activeInHierarchy || !waterRearCrossingDot.Showing ||
            waterCaveMouthDot.Showing || waterExitStep.Showing || FindPath(waterRearCrossing) == null ||
            FindPath(waterCaveMouth) != null || FindPath(exit) != null) return false;
        Vector3 p = stops[waterRearCrossing].position;
        Vector3 dot = View.WorldToScreenPoint(waterRearCrossingDot.Position);
        if (!Physics.Raycast(p + Vector3.up*.15f,Vector3.down,out RaycastHit floor,.26f,1) ||
            Mathf.Abs(floor.point.y-p.y)>.035f || floor.normal.y<.90f ||
            Physics.CheckCapsule(p+Vector3.up*.225f,p+Vector3.up*.62f,.16f,1) ||
            !floor.transform.IsChildOf(waterFloor[(int)WaterLayer.Pavilion]))
        { Debug.LogError("The marker needs a solid, unobstructed pavilion floor: " + floor.collider); return false; }
        int back = StopInDirection(Vector2.left), front = StopInDirection(Vector2.right);
        Debug.Log($"WATER TERRACE {floor.collider.name} at {floor.point:F3} dot={RouteDotAt(dot)} left={back} right={front}");
        return RouteDotAt(dot) == waterRearCrossing && back == waterRearCrossing && front == 2;
    }

    private IEnumerator AuditWater(string directory)
    {
        if (stonework || FindPath(exit) != null || FindPath(stamp) != null || FindPath(2) != null ||
            FindPath(waterBack) != null || FindPath(waterRearCrossing) != null || !springFish ||
            !waterFrontGap.HasSupport(false) || !waterBackGap.HasSupport(false) || !waterUpperGap.HasSupport(false))
        { Fail("The initial water step openings must match the route graph and physical collision"); yield break; }
        if (!springFish.HasPalette(red: false))
        { Fail("The spring guide must keep its original blue palette."); yield break; }
        Debug.Log("GARDEN SPRING FISH original blue palette verified.");
        if (visibleWater != WaterLayer.Pond || !WaterLayerActive(WaterLayer.Pond) ||
            !WaterLayerHidden(WaterLayer.Pavilion) || !WaterLayerHidden(WaterLayer.Falls) ||
            waterfallEffects.gameObject.activeInHierarchy || !keeperModel || keeperModel.gameObject.activeInHierarchy ||
            KeeperHit(View.WorldToScreenPoint(keeperPivot + Vector3.up*.60f)) || keeperLight.Showing ||
            Physics.Raycast(new Vector3(2.92f,8,3.93f),Vector3.down,5,1))
        { Fail("The opening leaked later terrain, a route or a keeper."); yield break; }
        yield return CapturePoetryView(directory,"05-pond");
        yield return CaptureGardenStage(directory, 1);
        viewRig.Frame(175,false);
        yield return SaveImage(directory,"05-pond-reverse");
        viewRig.Frame(0,false);
        yield return new WaitForSecondsRealtime(.42f);
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-pond-quick") >= 0)
        {
            bool revisit = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-test-revisit") >= 0;
            if (revisit)
            {
                stamped = keeperSpoken = waterCoupletSolved = waterFishStarCollected = true;
                waterMemories = 3;
            }
            var fish = View.WorldToScreenPoint(springFish.Target);
            if (!HandleGardenPointer(fish,0) || !HandleGardenPointer(fish,2))
            { Fail("Opening fish cannot be clicked."); yield break; }
            for (int tick=0; tick<45; tick++)
            {
                yield return new WaitForSeconds(.15f);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory,$"rise-{tick:D2}.png"));
            }
            if (revisit)
            {
                float readyBy = Time.time + 8;
                while (!PavilionReady && Time.time < readyBy) yield return null;
                if (!IsPavilionStage() || !waterFrontStep.Showing || waterFishStar || !GoTo(5))
                { Fail("A saved couplet must keep the pavilion phase until the rear terrace."); yield break; }
                yield return new WaitWhile(() => moving);
                if (!GoTo(waterBack)) { Fail("The returning player cannot use the back path."); yield break; }
                yield return new WaitWhile(() => moving);
                if (!IsPavilionStage() || !waterPavilionReturnDot.Showing || !GoTo(2))
                { Fail("The rear approach to the landing is blocked."); yield break; }
                yield return new WaitWhile(() => moving);
                float deadline = Time.time + 8;
                while (unveilingWater && Time.time < deadline) yield return null;
                if (!AwaitingWaterfall || !WaterLayerHidden(WaterLayer.Falls) ||
                    !waterPavilionReturnDot.Showing || !stamped || !waterFishStarCollected || FindPath(exit) != null ||
                    !AuditRouteDot(stamp,waterPavilionReturnDot))
                { Fail("Revisiting must keep the waterfall hidden and offer the pavilion approach."); yield break; }
                yield return new WaitWhile(() => moving);
                yield return new WaitForSecondsRealtime(1.22f);
                if (!TerraceReadyForWalk() || !AuditRouteDot(waterRearCrossing,waterRearCrossingDot))
                { Fail("Revisit cannot select the rear listening point."); yield break; }
                yield return new WaitWhile(() => moving);
                yield return new WaitForSecondsRealtime(RearTrailDuration + 1.20f);
                if (!WaterLayerActive(WaterLayer.Falls) || !waterCaveMouthDot.Showing || FindPath(exit)==null)
                { Fail("Revisiting from the back path lost the cave route."); yield break; }
                if (!GoTo(stamp)) { Fail("Cannot return to the keeper."); yield break; }
                yield return new WaitWhile(() => moving);
                if (!GoTo(waterRearCrossing)) { Fail("Cannot return to the new terrace."); yield break; }
                yield return new WaitWhile(() => moving);
                if (unveilingWater || !WaterLayerActive(WaterLayer.Falls))
                { Fail("Returning to the terrace repeated the reveal."); yield break; }
                Debug.Log("WATER REVISIT AND REVERSE APPROACH PASSED");
                Application.Quit();
                yield break;
            }
            float limit = Time.realtimeSinceStartup + 5;
            while ((!waterFrontGap.Ready || !waterFishStar || !waterFishStar.CanCollect) && Time.realtimeSinceStartup < limit)
                yield return null;
            if (!IsPavilionStage() || !waterFrontGap.Ready || at != station ||
                !waterFishStar || !waterFishStar.CanCollect || FindPath(2)==null ||
                RouteDotAt(View.WorldToScreenPoint(waterFrontStep.Position)) != 2)
            { Fail($"Direct click failed: stage={visibleWater} station={at} stairs={waterFrontGap.Ready}"); yield break; }
            yield return SaveImage(directory,"05-direct-result");
            Debug.Log("WATER DIRECT FISH PASSED");
            if (!AuditRouteDot(2, waterFrontStep) || !IsPavilionStage())
            { Fail("Clicking the landing changed the pavilion stage."); yield break; }
            yield return new WaitWhile(() => moving);
            if (at != 2 || !PavilionReady || !keeperLight.Showing || !keeperModel.gameObject.activeInHierarchy ||
                !WaterLayerHidden(WaterLayer.Falls) || FindPath(stamp)==null || waterFishStarCollected)
            { Fail("The pavilion should open without collecting the star"); yield break; }
            Debug.Log("WATER WALK TO LANDING PASSED WITHOUT STAR");
            yield return SaveImage(directory,"05-landing");
            yield return AuditWalker(directory);
            Application.Quit();
            yield break;
        }
        float springDeadline = Time.realtimeSinceStartup + 1.4f;
        while ((!springAudio || !springAudio.isPlaying) && Time.realtimeSinceStartup < springDeadline)
            yield return new WaitForEndOfFrame();
        if (!springAudio || !springAudio.isPlaying || !springAudio.clip ||
            springAudio.clip.name != "SpringAmbience")
        {
            string audioState = springAudio ? $"clip={springAudio.clip}, playing={springAudio.isPlaying}" : "no source";
            Fail($"The selected pond recording is not playing at the spring ({audioState})");
            yield break;
        }
        // Allow the opening camera to settle after the reverse-angle shot.
        yield return new WaitForSecondsRealtime(1.12f);
        if (!GardenMusic.DebugMuted || auditMusicSource.isPlaying)
        { Fail("Opening the garden started the debug score"); yield break; }

        float originalSize = View.orthographicSize;
        viewRig.ChangeZoom(1);
        yield return new WaitForSecondsRealtime(.4f);
        if (View.orthographicSize >= originalSize * .9f) { Fail("Zoom in did not change the view"); yield break; }
        viewRig.ChangeZoom(-1);
        viewRig.ChangeZoom(-1);
        yield return new WaitForSecondsRealtime(.4f);
        if (View.orthographicSize <= originalSize * 1.1f) { Fail("Zoom out did not change the view"); yield break; }
        viewRig.ResetZoom();
        yield return new WaitForSecondsRealtime(.46f);
        if (Mathf.Abs(View.orthographicSize - originalSize) > .05f)
        { Fail("Reset did not restore the original view"); yield break; }

        float initialYaw = View.transform.eulerAngles.y;
        float entranceSpringVolume = springAudio.volume;
        viewRig.Rotate(1);
        yield return new WaitForSecondsRealtime(.52f);
        if (Mathf.Abs(Mathf.DeltaAngle(initialYaw, View.transform.eulerAngles.y) - 45) > 3f)
        { Fail("Rotating the camera did not turn the island"); yield break; }
        if (Mathf.Abs(entranceSpringVolume - springAudio.volume) > .012f)
        { Fail("Camera motion changed the distance-based pond volume"); yield break; }
        yield return SaveImage(directory, "05-camera-orbit");
        viewRig.ResetView();
        yield return new WaitForSecondsRealtime(.52f);
        if (Mathf.Abs(Mathf.DeltaAngle(initialYaw, View.transform.eulerAngles.y)) > 2f)
        { Fail("Reset did not restore the authored island angle"); yield break; }

        Vector2 target = View.WorldToScreenPoint(springFish.Target);
        // The old offset can land exactly on the valid bank dot as the fish
        // swims. Check a fixed patch of open sky and the live fish separately.
        Vector2 prior = target + Vector2.left * View.pixelWidth * .14f;
        Debug.Log($"WATER PICK TEST: old offset {prior} nearest dot={RouteDotAt(prior)} station={station}");
        Vector2 elsewhere = View.ViewportToScreenPoint(new Vector3(.50f,.81f,0));
        if (HandleGardenPointer(elsewhere, 0))
        { Fail("An empty part of the sky captured the pointer"); yield break; }
        if (!HandleGardenPointer(target, 0))
        { Fail($"Cannot click the lit fish from the opening at {target}"); yield break; }
        HandleGardenPointer(elsewhere, 2);
        if (stamped || CanLeave) { Fail("Dragging away from the fish collected a seal"); yield break; }
        if (!HandleGardenPointer(target, 0)) { Fail("The fish was not selectable after a missed release"); yield break; }
        HandleGardenPointer(target, 3);
        if (stamped) { Fail("Cancelled click collected a seal"); yield break; }

        viewRig.SetStationView(new Vector3(2.57f, 1.40f, .61f), 0, 2.32f, 8);
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "05-fish-approach");
        yield return SaveImage(directory, "05-fish-swimming");
        viewRig.SetStationView(new Vector3(-1.20f, 2.15f, -1.20f), 0, 4.28f, 17);
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "05-stairs-before");
        viewRig.ClearStationView();
        yield return new WaitForSecondsRealtime(.62f);
        if (!AuditRouteDot(station, waterNearStep))
        { Fail("The initial white dot must work without first clicking the fish"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.62f);
        Path front = System.Array.Find(paths, path => path.gate == 10);
        if (at != station || solved || waterFishTriggered || waterMemories != 1 || Passable(front) ||
            waterFishStar || waterFishStarCollected || !waterFrontGap.HasSupport(false) || !waterBackGap.HasSupport(false) ||
            GameObject.Find("碎片 · 殘構群"))
        { Fail("The shore dot activated the fish mechanism without the player clicking the fish"); yield break; }
        if (springAudio.volume < entranceSpringVolume * 1.5f || springAudio.volume < .45f)
        { Fail("The recording did not get louder as the chicken approached the pond"); yield break; }
        float bankSpringVolume = springAudio.volume;
        Debug.Log($"GARDEN POND GAIN: entrance={entranceSpringVolume:F3}, bank={bankSpringVolume:F3}");
        yield return AuditPondPlayback();
        yield return SaveImage(directory, "05-fish-ready");
        viewRig.SetStationView(new Vector3(4.15f,1.38f,.29f),0,2.10f,15);
        yield return new WaitForSecondsRealtime(.72f);
        yield return CapturePoetryView(directory,"05-red-fish");
        viewRig.SetStationView(new Vector3(2.57f,1.4f,.61f),0,2.55f,8);
        yield return new WaitForSecondsRealtime(.72f);
        Vector2 liveFish = View.WorldToScreenPoint(springFish.Target);
        if (!HandleGardenPointer(liveFish, 0) || !HandleGardenPointer(liveFish, 2))
        { Fail("The glowing fish could not be selected at the bank"); yield break; }
        yield return new WaitForSecondsRealtime(.46f);
        yield return SaveImage(directory, "05-fish-dive");
        float mountainLimit = Time.time + 8;
        bool sawWholePavilion = false;
        while ((visibleWater != WaterLayer.Pavilion || !waterFrontGap.Ready || !waterBackGap.Ready || !waterUpperGap.Ready) && Time.time < mountainLimit)
        {
            if (waterPavilion.gameObject.activeInHierarchy)
            {
                float scale = waterPavilion.localScale.x;
                if (waterPavilion.localScale != Vector3.one*scale || waterPavilion.childCount < 8 ||
                    !keeperModel.gameObject.activeInHierarchy || FindPath(stamp) != null)
                { Fail("The pavilion must grow as one assembly before the walkway opens."); yield break; }
                if (!sawWholePavilion && scale > .55f && scale < .90f)
                {
                    sawWholePavilion = true;
                    Debug.Log($"WATER WHOLE PAVILION: {waterPavilion.childCount} parts at common scale {scale:F3}");
                    yield return CapturePoetryView(directory,"05-whole-pavilion");
                }
            }
            yield return null;
        }
        if (!sawWholePavilion) { Fail("The intact pavilion never passed through a partial scale."); yield break; }
        if (!IsPavilionStage() || !GameObject.Find("碎片 · 殘構群"))
        { Fail("The fish should reveal the willow trail, the pavilion and the water keeper in one continuous rise."); yield break; }
        if (at != station || !solved || !waterFishTriggered || waterMemories != 1 || !Passable(front) ||
            FindPath(2) == null || FindPath(stamp) == null || stamped || CanLeave ||
            !waterFrontGap.HasSupport(true) || !waterBackGap.HasSupport(true))
        { Fail("The fish did not restore a walkable pond stair"); yield break; }
        float starDeadline = Time.realtimeSinceStartup + 1.5f;
        while ((!waterFishStar || !waterFishStar.CanCollect) && Time.realtimeSinceStartup < starDeadline)
            yield return new WaitForEndOfFrame();
        if (!waterFishStar || !waterFishStar.CanCollect || waterFishStarCollected)
        { Fail("The fish's star did not fly to a collectible state"); yield break; }
        yield return SaveImage(directory, "05-fish-star");
        Vector2 star = View.WorldToScreenPoint(waterFishStar.Target);
        if (!HandleGardenPointer(star, 0) || !HandleGardenPointer(star, 2) || !waterFishStarCollected || stamped)
        { Fail("The star must be collected separately from the water keeper's seal"); yield break; }
        viewRig.ClearStationView();
        yield return new WaitForSecondsRealtime(.75f);
        if (!IsPavilionStage()) { Fail("Collecting the star changed the pavilion stage."); yield break; }
        yield return CapturePoetryView(directory,"05-trail");
        viewRig.SetStationView(waterFrontStep.Position,0,1.68f);
        yield return new WaitForSecondsRealtime(.80f);
        yield return CapturePoetryView(directory,"05-white-dot");
        viewRig.ClearStationView();
        viewRig.Frame(148,false);
        yield return SaveImage(directory,"05-trail-reverse");
        viewRig.Frame(0,false);
        viewRig.ClearStationView();
        yield return new WaitForSecondsRealtime(.72f);
        if (!AuditRouteDot(2, waterFrontStep))
        { Fail("The flat cue on the new pond stair is not selectable"); yield break; }
        if (!IsPavilionStage()) { Fail("The pavilion must already exist at the pond."); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != 2 || !IsPavilionStage() || !keeperLight.Showing)
        { Fail("The landing must offer the pavilion without triggering more growth."); yield break; }
        Debug.Log("WATER COMBINED PAVILION AND TRAIL PASSED");
        yield return new WaitForSecondsRealtime(.56f);
        yield return CapturePoetryView(directory,"05-landing");
        yield return AuditWalker(directory);
        viewRig.ClearStationView();
        viewRig.Frame(0,false);
        yield return CapturePoetryView(directory,"05-pavilion");
        yield return CaptureGardenStage(directory, 2);
        viewRig.SetStationView(new Vector3(-1.87f,3.95f,.64f),0,4.91f);
        yield return new WaitForSecondsRealtime(.75f);
        if (at != 2 || waterMemories != 1 || FindPath(stamp) == null || waterReflection.Showing ||
            !CurrentHint().Contains("楹聯"))
        { Fail("The restored steps must guide the player to the keeper without revealing the source clue"); yield break; }
        if (!AuditRouteDot(stamp, keeperLight)) { Fail("Cannot click the next dot to reach the water keeper"); yield break; }
        yield return new WaitWhile(() => moving);
        if (FindPath(exit) != null || stamped)
        { Fail("The exit or seal bypasses the dialogue"); yield break; }
        yield return new WaitForSecondsRealtime(.38f);
        if (springAudio.volume > bankSpringVolume * .40f)
        { Fail("The pond sound stayed loud after the chicken climbed away"); yield break; }
        Debug.Log($"GARDEN POND GAIN: pavilion={springAudio.volume:F3}");
        yield return AuditCompleteKeeperDialogue();
        if (!waterCoupletOpen || !AuditWaterKeeperComposition())
        { Fail("The couplet close-up did not show both the water keeper and the chicken"); yield break; }
        float keeperYaw = View.transform.eulerAngles.y;
        yield return SaveImage(directory, "05-couplet-blank");
        if (SubmitWaterCouplet("雨") || !waterCoupletOpen || waterCoupletSolved || stamped || FindPath(exit) != null)
        { Fail("A wrong couplet glyph progressed the puzzle"); yield break; }
        yield return SaveImage(directory, "05-couplet-wrong");
        CloseWaterCouplet();
        yield return new WaitForSecondsRealtime(.59f);
        if (!keeperSpoken || keeperDialogueOpen || waterCoupletOpen || FindPath(exit) != null ||
            !AuditRouteDot(waterBack, waterReflection))
        { Fail("Leaving the unsolved couplet must allow investigating the spring but keep the exit locked"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.68f);
        if (at != waterBack || waterMemories != 3 || !backSpringAudio || backSpringAudio.volume < .13f)
        { Fail("The back rock does not reveal a localized spring clue"); yield break; }
        yield return SaveImage(directory, "05-couplet-clue");
        if (!AuditRouteDot(stamp, keeperLight))
        { Fail("The marker does not return the player from the spring to the water keeper"); yield break; }
        yield return new WaitWhile(() => moving);

        ShowWaterRearView();
        viewRig.Rotate(1);
        yield return new WaitForSecondsRealtime(.57f);
        if (!BeginKeeperDialogue()) { Fail("Could not reopen the couplet after finding the spring"); yield break; }
        yield return new WaitForSecondsRealtime(1.15f);
        yield return SaveImage(directory, "05-keeper-revisit");
        if (Mathf.Abs(Mathf.DeltaAngle(keeperYaw, View.transform.eulerAngles.y)) > 3f || !AuditWaterKeeperComposition())
        { Fail($"Reopening the water keeper's dialogue obscures the pair (first yaw {keeperYaw:F2}, second yaw {View.transform.eulerAngles.y:F2})"); yield break; }
        if (!ChooseKeeperTopicOption(WaterKeeperTopics.Length) || !waterCoupletOpen || !SubmitWaterCouplet("泉") ||
            waterCoupletOpen || keeperDialogueOpen || !waterCoupletSolved)
        { Fail("Filling the blank with 泉 should finish the couplet and close the conversation"); yield break; }
        // A correct answer opens only the short walk, even after waiting.
        yield return new WaitForSecondsRealtime(1.24f);
        yield return SaveImage(directory, "05-listen-guide");
        yield return CapturePoetryView(directory, "05-listen");
        if (!TerraceReadyForWalk() || !AuditRouteDot(waterRearCrossing, waterRearCrossingDot) || unveilingWater)
        { Fail("The answer must guide the walker onto the existing stone before growing the rear mountain."); yield break; }
        while (moving)
        {
            if (unveilingWater || !WaterLayerHidden(WaterLayer.Falls) || FindPath(exit) != null)
            { Fail("The rear mountain opened before reaching the dot."); yield break; }
            yield return null;
        }
        if (at != waterRearCrossing || !unveilingWater || FindPath(waterCaveMouth) != null ||
            waterRearCrossingDot.Showing || (chicken.transform.position-stops[waterRearCrossing].position).magnitude > .052f)
        { Fail("The waterfall should start with both feet on the terrace and the final path locked."); yield break; }
        Debug.Log("WATER TERRACE ARRIVAL TRIGGER PASSED");
        for (int tick=0; tick<33 && visibleWater != WaterLayer.Falls; tick++)
        {
            yield return new WaitForSeconds(.174f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory,$"fall-{tick:D2}.png"));
        }
        float fallsLimit = Time.time + 6;
        while (visibleWater != WaterLayer.Falls && Time.time < fallsLimit) yield return null;
        yield return new WaitForSecondsRealtime(2.75f);
        if (visibleWater != WaterLayer.Falls || !WaterLayerActive(WaterLayer.Falls) ||
            !waterfallEffects.gameObject.activeInHierarchy)
        { Fail("Reaching the listening point did not complete the mountain."); yield break; }
        viewRig.ClearStationView();
        viewRig.Frame(0,false);
        yield return new WaitForSecondsRealtime(.75f);
        yield return CapturePoetryView(directory,"05-complete");
        viewRig.SetStationView(new Vector3(3.04f, 5.76f, 3.53f), 0, 1.54f, 12);
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "05-source-lines");
        bool springGallery = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-spring-gallery") >= 0;
        if (springGallery)
        {
            yield return CapturePoetryView(directory,"spring-lip");
            viewRig.SetStationView(new Vector3(3.02f,5.66f,3.14f), 69, 1.44f, 18);
            yield return new WaitForSecondsRealtime(.82f);
            yield return CapturePoetryView(directory,"spring-turn");
            viewRig.SetStationView(new Vector3(3.04f, 5.76f, 3.53f), 0, 1.54f, 12);
            yield return new WaitForSecondsRealtime(.82f);
        }
        string frames = System.IO.Path.Combine(directory, "spring-motion");
        Directory.CreateDirectory(frames);
        for (int frame = 0; frame < 24; frame++)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(frames, $"{frame:D2}.png"));
            yield return new WaitForSecondsRealtime(.064f);
        }
        viewRig.SetStationView(new Vector3(2.65f, 3.62f, 2.12f), 0, 3.42f);
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "05-linear-fall");
        if (springGallery) yield return CapturePoetryView(directory,"spring-waterfall");
        ArriveAtWaterRear(waterRearCrossing);
        yield return new WaitForSecondsRealtime(.83f);
        if (!stamped || (collected & 1) == 0 || FindPath(waterCaveMouth) == null || !waterCaveMouthDot.Showing ||
            !System.Array.Exists(paths, path => path.from == stamp && path.to == waterRearCrossing && Passable(path)) ||
            CanLeave || waterCaveTraversed)
        { Fail("Arrival should reveal the route, without skipping the cave."); yield break; }

        bookOpen = true;
        bookPage = Chapter;
        showBookHint = true;
        yield return new WaitForSecondsRealtime(.62f);
        yield return SaveImage(directory, "journal");
        bookOpen = false;
        yield return new WaitForSecondsRealtime(.52f);
        yield return SaveImage(directory, "05-rear-corridor");
        if (at != waterRearCrossing || CanLeave || waterCaveTraversed)
        { Fail("The rear terrace led out of the chapter before the cave"); yield break; }
        yield return SaveImage(directory, "05-cave-approach");
        if (!AuditRouteDot(waterCaveMouth, WaterCaveNextDot()))
        { Fail("The back stair route did not lead to a selectable cave entrance"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.58f);
        if (at != waterCaveMouth || CanLeave || waterCaveTraversed)
        { Fail("Arriving at the cave mouth incorrectly completed the chapter"); yield break; }

        Vector3 inside = stops[exit].position;
        if (!Physics.Raycast(inside + Vector3.up * .20f, Vector3.down, out RaycastHit caveFloor,
                .42f, 1, QueryTriggerInteraction.Ignore) || caveFloor.normal.y < .60f ||
            !Physics.Raycast(inside + Vector3.up * .50f, Vector3.up, 2.2f, 1, QueryTriggerInteraction.Ignore))
        { Fail("The cave passage does not have a walkable floor and a rock ceiling"); yield break; }
        if (!AuditCaveFooting()) yield break;
        for (int side = -1; side <= 1; side++)
        {
            Vector3 eye = new(3.03f + side * .14f, 2.02f, 5.16f);
            if (Physics.Raycast(eye, Vector3.back, 1.5f, 1, QueryTriggerInteraction.Ignore)) continue;
            Fail($"The waterfall is visible straight through the cave entrance at x={eye.x:F2}");
            yield break;
        }
        if (!CheckExitLight(true)) yield break;
        yield return SaveImage(directory, "05-cave-mouth");
        viewRig.Rotate(1);
        yield return new WaitForSecondsRealtime(.64f);
        yield return SaveImage(directory, "05-cave-mouth-oblique");
        viewRig.ResetView();
        yield return new WaitForSecondsRealtime(.64f);
        if (!AuditRouteDot(exit, WaterCaveNextDot()))
        { Fail("The cave crossing prompt is not selectable"); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != exit || !waterCaveTraversed || !CanLeave || stops[exit].position.x >= 3.90f)
        { Fail("The chapter should finish inside the cave, before the outside ledge"); yield break; }
        yield return SaveImage(directory, "05-cave-transition");
    }

    private bool AuditWaterKeeperComposition()
    {
        if (!keeperModel) return false;
        return InKeeperFrame(chicken.transform.position + Vector3.up * .64f) &&
            InKeeperFrame(keeperModel.bounds.center + Vector3.up * .22f);
    }

    private bool InKeeperFrame(Vector3 point)
    {
        Vector3 projected = View.WorldToViewportPoint(point);
        if (projected.x < .32f || projected.x > .93f || projected.y < .12f || projected.y > .88f) return false;
        Ray sightline = View.ViewportPointToRay(projected);
        float distance = Vector3.Dot(point - sightline.origin, sightline.direction);
        return distance > 0 && !Physics.Raycast(sightline, distance - .25f, 1, QueryTriggerInteraction.Ignore);
    }

    private bool AuditCaveFooting()
    {
        foreach (WalkRail rail in walkRails)
        {
            if (rail.path.from != waterCaveMouth || rail.path.to != exit) continue;
            for (float metres = .06f; metres < rail.Length; metres += .10f)
            {
                Vector3 point = rail.Sample(metres);
                Vector3 horizontal = Vector3.ProjectOnPlane(rail.Sample(metres + .05f) -
                    rail.Sample(metres - .05f), Vector3.up).normalized;
                Vector3 shoulder = Vector3.Cross(Vector3.up, horizontal);
                Vector3 origin = point + Vector3.up * .21f;
                if (!Physics.Raycast(origin, Vector3.down, out RaycastHit floor, .41f, 1,
                        QueryTriggerInteraction.Ignore) || floor.normal.y < .60f ||
                    Physics.Raycast(floor.point + Vector3.up * .45f, shoulder, .164f, 1,
                        QueryTriggerInteraction.Ignore) ||
                    Physics.Raycast(floor.point + Vector3.up * .45f, -shoulder, .164f, 1,
                        QueryTriggerInteraction.Ignore))
                {
                    Fail($"The cave path has an unsupported tread or a pinched turn at {point:F2}");
                    return false;
                }
            }
        }
        return true;
    }

    private bool AuditRouteDot(int stop, LightCue mark)
    {
        Vector2 screen = View.WorldToScreenPoint(mark.Position);
        return mark.Flat && RouteDotAt(screen) == stop && HandleGardenPointer(screen, 0) &&
            HandleGardenPointer(screen, 2) && moving;
    }

    private IEnumerator AuditSwimmer(string directory, int index, bool returnEarly)
    {
        var eye = bridgeSchool[index].EyeMount;
        Transform cam = View.transform;
        bool Mounted() => viewRig.FishEyeActive && !View.orthographic && cam.parent == eye &&
            eye.IsChildOf(bridgeSchool[index].transform) && Vector3.Distance(cam.position,eye.position) < .0001f &&
            Vector3.Dot(cam.forward, eye.forward) > .9999f;
        yield return new WaitForEndOfFrame();
        if (!Mounted() || HandleGardenPointer(Vector2.zero, 0) || TryWalkToSurface(Vector2.zero))
        { Fail("Fish camera not mounted or shore input leaked"); yield break; }
        Vector3 start = cam.position;
        string tag = index == 3 ? "west" : "bridge";
        yield return new WaitForSecondsRealtime(.64f);
        yield return SaveImage(directory, "06-eye-" + tag);
        yield return new WaitForSecondsRealtime(.91f);
        if (!Mounted() || Vector3.Distance(start,cam.position) < .015f)
        { Fail("Fish and camera did not swim together"); yield break; }
        if (returnEarly) ReturnToBank();
        else
        {
            yield return new WaitForSecondsRealtime(2.12f);
            yield return SaveImage(directory, "06-eye-" + tag + "-middle");
            yield return new WaitForSecondsRealtime(1.74f);
            yield return SaveImage(directory, "06-eye-" + tag + "-late");
            float timeout = Time.unscaledTime + 4;
            while (viewRig.FishEyeActive && Time.unscaledTime < timeout) yield return null;
        }
        yield return null;
        if (viewRig.FishEyeActive || !View.orthographic || cam.parent || solved || moving ||
            Mathf.Abs(View.nearClipPlane - .1f) > .001f || (at == station && !HitsFishCatch(View.WorldToScreenPoint(fishCatch.position))))
        { Fail("Fish view did not restore the playable bank camera"); yield break; }
        Debug.Log($"GARDEN FISH EYE PASS {tag} swimmer={index+1} early={returnEarly} restored");
    }

    private IEnumerator AuditFish(string directory)
    {
        bool HasBridgeFloor(int stop)
        {
            Physics.SyncTransforms();
            return Physics.Raycast(stops[stop].position + Vector3.up*.10f, Vector3.down,
                out RaycastHit hit, .21f, 1, QueryTriggerInteraction.Ignore) && hit.normal.y > .65f;
        }
        if (islandStage != 1 || growingIsland || FindPath(stamp) != null || FindPath(exit) != null ||
            FindPath(station) != null || HasBridgeFloor(stamp) || HasBridgeFloor(exit) ||
            fishDock.Showing || fishTrailDots[FishEastLanding].Showing || zhiyuCrossing.Ready || !zhiyuCrossing.HasSupport(false))
        { Fail("The main bridge must have a real, impassable gap at entry"); yield break; }
        Transform island = stageIslandRoot;
        if (bridgeSchool == null || bridgeSchool.Length != 7 ||
            island.Find(SpringPuzzleFish.BridgeBakedBodies).GetComponent<MeshRenderer>().enabled ||
            island.Find(SpringPuzzleFish.BridgeBakedEyes).GetComponent<MeshRenderer>().enabled ||
            !System.Array.TrueForAll(bridgeSchool, f => f && f.isActiveAndEnabled && f.HasSharedFishShape))
        { Fail("The bridge pond must show seven spring-shaped fish without the two baked draws"); yield break; }
        var fragments = GameObject.Find("碎片 · 殘構群");
        if (!fragments || fragments.transform.childCount != 46 || fragments.GetComponentInChildren<Collider>())
        { Fail("The opening bridge must have 46 decorative, non-colliding shards"); yield break; }
        if (westWaterDot.Showing || FindPath(WestWater) != null || GoTo(WestWater) || CanRideFish)
        { Fail("The western water route must be locked before dialogue"); yield break; }
        int priorStop = at;
        at = WestWater;
        RideFish();
        at = priorStop;
        if (viewRig.FishEyeActive || bridgeFishMemory)
        { Fail("Direct fish entry bypassed the conversation gate"); yield break; }
        float tailBefore = bridgeSchool[0].TailAngle;
        Vector3 positionBefore = bridgeSchool[0].transform.position;
        if (!AuditRouteDot(observation, keeperLight)) { Fail("The bridge dot does not lead to the bridge keeper"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return AuditCompleteKeeperDialogue();
        if (!keeperSpoken || (keeperVisits & 2) == 0 || bridgeFishMemory || !westWaterDot.Showing ||
            FindPath(WestWater) == null || FindPath(station) == null)
        { Fail("A completed conversation must record the first point and open both swims"); yield break; }
        // The dialogue camera takes a moment to pull back to the island framing.
        yield return new WaitForSecondsRealtime(.85f);
        if (!AuditRouteDot(WestWater, westWaterDot))
        { Fail($"The unlocked west marker is not clickable: hit={RouteDotAt(View.WorldToScreenPoint(westWaterDot.Position))}, stop={WestWater}"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return AuditSwimmer(directory, 3, true);
        RideFish();
        yield return new WaitForSecondsRealtime(.3f);
        if (!viewRig.FishEyeActive || View.transform.parent != bridgeSchool[3].EyeMount)
        { Fail("Could not replay the unlocked western fish"); yield break; }
        ReturnToBank();
        if (bridgeDiveThisVisit || bridgeFishMemory || stamped)
        { Fail("The optional west swim must not complete a main collection point"); yield break; }
        if (Mathf.Abs(bridgeSchool[0].TailAngle - tailBefore) < .01f ||
            (bridgeSchool[0].transform.position - positionBefore).sqrMagnitude < .000001f)
        { Fail("The bridge fish and its forked tail should move while the player walks"); yield break; }
        Debug.Log("GARDEN BRIDGE FISH: seven shared spring silhouettes with articulated tails; original draws hidden");
        if (islandStage != 1 || growingIsland || stamped || (collected & 2) != 0 ||
            FindPath(stamp) != null || FindPath(exit) != null)
        { Fail("Speaking to the bridge keeper must leave the physical crossing unsolved"); yield break; }
        if (!AuditRouteDot(station, fishStationLight)) { Fail("The main bridge marker does not lead to the copper catch"); yield break; }
        yield return new WaitWhile(() => moving);
        if (bridgeDiveThisVisit || bridgeFishMemory || fishCatchGlow.Showing ||
            FishPointer(View.WorldToScreenPoint(fishCatch.position), 0))
        { Fail("The catch must remain locked until the bridge swim has returned"); yield break; }
        yield return AuditSwimmer(directory,5,false);
        if (!bridgeDiveThisVisit || !bridgeFishMemory || stamped)
        { Fail("Returning from the bridge swim must add only the second collection point"); yield break; }
        Debug.Log("GARDEN ZHIYU GATES PASSED: dialogue unlocks both swims; only bridge swim records point two");
        if (!CheckQuietScene()) yield break;
        if (FishBridgeStone.shader.name != ArchitectureLook.ShaderName ||
            fishCatch.GetComponent<MeshRenderer>().sharedMaterial != stonePuzzleMaterial ||
            fishCatchBase.GetComponent<MeshRenderer>().sharedMaterial != stonePuzzleMaterial || !fishCatchGlow.Showing)
        { Fail("The catch must be matte stone and retain its interaction dot"); yield break; }
        yield return SaveImage(directory, "06-main-bridge-gap");
        if (TryWalkToSurface(View.WorldToScreenPoint(stops[stamp].position)) || moving)
        { Fail("Clicking the far bank incorrectly bypassed the bridge gap"); yield break; }

        Vector2 button = View.WorldToScreenPoint(fishCatch.position);
        if (!HandleGardenPointer(button, 0)) { Fail("The copper catch is not reachable at the bridge edge"); yield break; }
        HandleGardenPointer(button + Vector2.right * View.pixelHeight * .10f, 2);
        if (solved || FindPath(stamp) != null)
        { Fail("Releasing away from the copper catch still opened the bridge"); yield break; }
        if (!HandleGardenPointer(button, 0) || !HandleGardenPointer(button, 2) || !solved ||
            !zhiyuCrossingOpened || !growingIsland || FindPath(stamp) != null || fishDock.Showing)
        { Fail("Clicking the copper catch must start the opposite bank without unlocking the walk"); yield break; }
        yield return new WaitForSeconds(1.93f);
        yield return SaveImage(directory, "06-main-bridge-rising");
        float deadline = Time.unscaledTime + 8;
        while (growingIsland && Time.unscaledTime < deadline)
        {
            if (FindPath(stamp) != null || FindPath(exit) != null || fishDock.Showing || fishTrailDots[FishEastLanding].Showing)
            { Fail("The bridge became walkable before the whole gateway was in place"); yield break; }
            yield return null;
        }
        if (islandStage != 2 || !BridgeDeckReady || !zhiyuCrossing.HasSupport(true) || !HasBridgeFloor(stamp) ||
            HasBridgeFloor(exit) || FindPath(stamp) == null || FindPath(exit) != null || fishTrailDots[FishEastLanding].Showing || stamped)
        { Fail("The bridge should reach the fish inlay, but the east stair must still be hidden"); yield break; }
        yield return SaveImage(directory, "06-main-bridge-connected");
        yield return CaptureGardenStage(directory, 2);
        if (!AuditRouteDot(stamp, fishDock) || growingIsland || islandStage != 2 || stamped)
        { Fail("Clicking the fish seal should start a walk, not raise the hill"); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return new WaitForSecondsRealtime(.55f);
        if (at != stamp || !EastStepsReady || (collected & 2) == 0 || !HasBridgeFloor(exit) ||
            FindPath(exit) == null || !fishTrailDots[FishEastLanding].Showing || !zhiyuCrossing.HasSupport(true))
        { Fail("Arriving at the fish inlay should collect the seal and reveal the east stair"); yield break; }
        Debug.Log("GARDEN BRIDGE STAGES PASSED: copper catch, whole gateway, fish inlay, east stair");
        yield return SaveImage(directory, "06-main-bridge-far-bank");
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-bridge-school") >= 0)
        {
            viewRig.SetStationView(new Vector3(-.35f, -.05f, -1.31f), -8, 2.48f, 9);
            yield return new WaitForSecondsRealtime(.85f);
            yield return SaveImage(directory, "知鱼幻境_小鱼同款造型实机图");
            viewRig.SetStationView(new Vector3(-1.59f, -.13f, -1.99f), -8, 1.04f, 15);
            yield return new WaitForSecondsRealtime(.85f);
            yield return SaveImage(directory, "知鱼幻境_小鱼造型近景");
            viewRig.ClearStationView();
            yield return new WaitForSecondsRealtime(.85f);
        }
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audit-fish-stairs") >= 0)
        {
            viewRig.SetStationView(new Vector3(-3.12f, .61f, -.70f), 0, 3.45f, 4);
            yield return new WaitForSecondsRealtime(.85f);
            yield return CapturePoetryView(directory, "知鱼幻境_楼梯白玉材质实机图");
            viewRig.ClearStationView();
            yield return new WaitForSecondsRealtime(.85f);
        }
        yield return AuditBridgeTrail(directory, false);
    }

    private IEnumerator AuditBridgeTrail(string directory, bool revisit)
    {
        Physics.SyncTransforms();
        foreach (var rail in walkRails)
        {
            if (rail.path.to <= FishEastLanding) continue;
            bool Supported(float distance)
            {
                Vector3 p = rail.Sample(Mathf.Clamp(distance, 0, rail.Length));
                return Physics.Raycast(p + Vector3.up*.18f, Vector3.down, out RaycastHit hit, .37f,
                    1, QueryTriggerInteraction.Ignore) && hit.normal.y > .60f;
            }
            // Allow for the bevel between adjacent stone treads.
            for (float d = 0; d < rail.Length; d += .08f)
                if (!Supported(d) && !Supported(d+.025f) && !Supported(d-.025f))
                { Fail($"Missing bridge floor {rail.path.from}-{rail.path.to} at {rail.Sample(d):F3}"); yield break; }
        }

        var order = revisit
            ? new[] { FishEastLanding, FishFork, FishRidge, FishLookout, FishRidge, FishCaveSteps, FishCaveMouth }
            : new[] { FishEastLanding, FishFork, FishWillowFork, FishWestBend, FishLowBend,
                      FishRearLanding, FishCaveSteps, FishCaveMouth };
        yield return new WaitForSecondsRealtime(1.15f);
        foreach (int stop in order)
        {
            var dot = fishTrailDots[stop];
            Vector2 screen = View.WorldToScreenPoint(dot.Position);
            Debug.Log($"TRAIL walk {at}->{stop} shown={dot.Showing} screen={screen} hit={RouteDotAt(screen)}");
            if (CanLeave || !dot.Showing || RouteDotAt(screen) != stop ||
                !(revisit && stop == FishCaveMouth ? TryWalkToSurface(screen) && moving : AuditRouteDot(stop,dot)))
            { Fail($"Bridge trail tap failed at {at}->{stop}"); yield break; }
            yield return new WaitWhile(() => moving);
            if (at != stop || CanLeave != (stop == FishCaveMouth))
            { Fail($"Incorrect bridge exit at {at} after selecting {stop}"); yield break; }
            if (stop == FishCaveMouth)
            {
                if (!CheckExitLight(true)) yield break;
                yield return SaveImage(directory,"06-cave-arrival");
                break;
            }
            yield return new WaitForSecondsRealtime(1.1f);
            yield return SaveImage(directory,"06-trail-" + stop);
            if (stop == FishWillowFork)
            {
                if (!AuditRouteDot(FishRidge,fishTrailDots[FishRidge]))
                { Fail("Cannot take the cross-stair from the willow landing"); yield break; }
                yield return new WaitWhile(() => moving);
                if (at != FishRidge || CanLeave || !GoTo(FishWillowFork))
                { Fail("Cannot retrace the cross-stair"); yield break; }
                yield return new WaitWhile(() => moving);
                yield return new WaitForSecondsRealtime(1.1f);
            }
            if (stop == FishWestBend)
            {
                if (!GoTo(0)) { Fail("Cannot descend to the west bank"); yield break; }
                yield return new WaitWhile(() => moving);
                yield return new WaitForSecondsRealtime(1.15f);
                if (at != 0 || CanLeave || !AuditRouteDot(FishWestBend,fishTrailDots[FishWestBend]))
                { Fail("Cannot rejoin the trail from the west bank"); yield break; }
                yield return new WaitWhile(() => moving);
                yield return new WaitForSecondsRealtime(1.1f);
            }
        }
        Debug.Log($"TRAIL PASSED revisit={revisit}, cave={at}");
    }

    private bool AuditSelectStop(int stop)
    {
        Vector2 basePoint = View.WorldToScreenPoint(RaisedStop(stop));
        float step = View.pixelHeight / 225f;
        for (int y = -2; y <= 2; y++)
        for (int x = -2; x <= 2; x++)
        {
            Vector2 screen = basePoint + new Vector2(x * step, y * step);
            if (TryProjectWalkTarget(screen, out WalkSpot hit) && hit.stop == stop && TryWalkToSurface(screen))
                return true;
        }
        return false;
    }
}
