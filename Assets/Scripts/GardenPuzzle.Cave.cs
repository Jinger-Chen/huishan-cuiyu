using System;
using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const int UpperEave = 2;
    private const int LowerEave = 6;
    private const int CaveBend = 7;

    private static readonly Color CaveWhite = new(.67f, .89f, .99f);
    private LightCue caveApproach;
    private LightCue caveBendLanding, caveFinalLanding;
    private LightCue caveTowerDot, caveReturnDot;
    private bool TowerRiceLeft => (collectedRiceGrains & ChapterGrainBit(1)) == 0;
    private GameObject caveSlit, caveBenchLight;
    private GardenOrbit caveOrbit;
    private int caveWalkTarget = -1;
    private Vector2 cavePressPoint;

    private void ConfigureCave()
    {
        caveOrbit = View.GetComponent<GardenOrbit>();
        BuildCave();
        ShowRouteMark(caveDeskStep, true);
        caveApproach.Pulse();
        caveBenchLight.SetActive(false);
    }

    private void BuildCave()
    {
        // Tower galleries are ordinary walkable viewpoints, not progression conditions.
        Path tower = Array.Find(paths, link => link.from == station && link.to == UpperEave);
        Path passage = Array.Find(paths, link => link.from == station && link.to == exit);
        Vector3 lower = tower.bends[8];
        Vector3 bend = stops[exit].position;
        Array.Resize(ref stops, 8);
        stops[UpperEave].label = "瞩新楼近台";
        stops[station].label = "守境人守候的石坪";
        stops[LowerEave] = new Stop { label = "下层檐廊", position = lower };
        stops[CaveBend] = new Stop { label = "天光折处", position = bend };
        stops[exit] = new Stop { label = "洞内止步台", position = new Vector3(-2.06f, 4.40f, 6.91f) };
        tower.to = LowerEave;
        Vector3[] towerBends = tower.bends;
        tower.bends = towerBends[..8];
        passage.to = CaveBend;
        Array.Resize(ref paths, paths.Length + 2);
        var rise = new Path { from = LowerEave, to = UpperEave, bends = towerBends[9..] };
        var turn = new Path {
            from = CaveBend, to = exit,
            bends = new[] { new Vector3(-1.52f, 4.00f, 6f), new Vector3(-1.53f, 4.10f, 6.20f),
                new Vector3(-1.62f, 4.21f, 6.55f), new Vector3(-1.82f, 4.30f, 6.72f) }
        };
        paths[^2] = rise;
        paths[^1] = turn;
        caveStairPath = passage;
        caveInnerPath = turn;

        Path bank = Array.Find(paths, link => link.from == 0 && link.to == 1);
        Path ascent = Array.Find(paths, link => link.from == 1 && link.to == station);
        Vector3[] approach = CaveRail(bank, .058f), steps = CaveRail(ascent, .058f);
        Array.Resize(ref approach, approach.Length + steps.Length - 1);
        Array.Copy(steps, 1, approach, approach.Length - steps.Length + 1, steps.Length - 1);
        caveDeskStep = AddWayfindingDot(StoneMarkPosition(stops[station].position), CaveWhite, flat: true);
        caveApproach = AddCue(approach, CaveWhite, .047f, .15f);
        caveTowerDot = AddStopDot(UpperEave, CaveWhite);
        caveReturnDot = AddStopDot(station, CaveWhite);
        caveBendLanding = AddWayfindingDot(StoneMarkPosition(new Vector3(-1.38f, 3.85f, 5.48f)), CaveWhite, flat: false);
        caveFinalLanding = AddWayfindingDot(StoneMarkPosition(stops[exit].position) + Vector3.up * .11f, CaveWhite, flat: false);
        caveSlit = AddCaveLight("洞内天光", new Vector3(-1.38f, 5.55f, 5.55f), CaveWhite, 2.4f, .42f);
        caveBenchLight = AddCaveLight("洞内石坪的反光", new Vector3(-1.02f, 5.21f, 5.65f), CaveWhite, 2.1f, .63f);
        var oldLight = GameObject.Find("Cool light inside Hanguang Cave");
        if (oldLight && oldLight.TryGetComponent(out Light glow)) glow.intensity = .47f;
    }

    private Vector3[] CaveRail(Path path, float lift)
    {
        var points = new Vector3[path.bends.Length + 2];
        points[0] = RaisedStop(path.from, lift);
        for (int i = 0; i < path.bends.Length; i++) points[i + 1] = path.bends[i] + Vector3.up * lift;
        points[^1] = RaisedStop(path.to, lift);
        return points;
    }

    private GameObject AddCaveLight(string label, Vector3 position, Color tint, float range, float power)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.transform.SetParent(transform);
        light.transform.position = position;
        light.type = LightType.Point;
        light.color = tint;
        light.range = range;
        light.intensity = power;
        return light.gameObject;
    }

    private void CaveArrival(int stop)
    {
        switch (stop)
        {
            case UpperEave:
                caveOrbit.SetStationView(new Vector3(1.68f, 3.62f, 4.27f), 0, 3.08f, 9);
                caveOrbit.EaseIntoView(.56f);
                routeFeedbackUntil = 0;
                break;
            case LowerEave:
                caveOrbit.SetStationView(new Vector3(1.50f, 3.49f, 4.02f), -10, 3.45f);
                break;
            case CaveBend:
                caveRoadKept = true;
                caveOrbit.SetStationView(new Vector3(-1.70f, 4.79f, 6.05f), 34, 1.42f);
                UpdateCaveLightMarks();
                routeFeedbackUntil = 0;
                break;
            case 0 or 1 or 5:
                caveOrbit.ClearStationView();
                if (islandStage == 1) caveApproach.Pulse();
                break;
            default:
                if (stop == station) AtCaveTerrace();
                break;
        }
    }

    private void ViewCaveMouth() =>
        caveOrbit.SetStationView(new Vector3(-1.70f, 4.03f, 4.64f), 32, 2.48f, 12);

    private void FrameCaveWalk(WalkLeg leg)
    {
        Path path = leg.rail.path;
        if (path.to == LowerEave || path.from == LowerEave)
        {
            caveOrbit.SetStationView(new Vector3(.66f, 3.56f, 3.72f), 12, 3.18f);
            caveOrbit.EaseIntoView(.7f);
        }
        else if (path == caveStairPath)
        {
            ViewCaveMouth();
            caveOrbit.EaseIntoView(.55f);
        }
    }

    // The bright opening has no collider. Project its lit face and the top
    // flight, so the rock lip and the skylight cannot steal the last click.
    private bool CaveExitHit(Vector2 screen)
    {
        if (at != CaveBend || !ExitPathOpen) return false;
        Vector3 sill = View.WorldToScreenPoint(stops[exit].position);
        if (sill.z <= 0) return false;
        float scale = View.pixelHeight / (2f * View.orthographicSize);
        Vector2 top = View.WorldToScreenPoint(stops[exit].position + Vector3.up * .52f);
        Vector2 delta = screen - top;
        float radius = Mathf.Max(32, .63f * scale);
        if (delta.sqrMagnitude <= radius * radius) return true;
        Vector2 flight = (Vector2)View.WorldToScreenPoint(stops[CaveBend].position) - (Vector2)sill;
        float t = Mathf.Clamp01(Vector2.Dot(screen - (Vector2)sill, flight) / Mathf.Max(1, flight.sqrMagnitude));
        return Vector2.Distance(screen, (Vector2)sill + flight * t) <= Mathf.Max(28, .43f * scale);
    }

    private bool CavePointer(Vector2 screen, int phase)
    {
        if (caveBeamHeld) return CaveBeamPointer(screen, phase);
        if (caveWalkTarget >= 0)
        {
            if (phase == 1 && (screen - cavePressPoint).magnitude >= 14f && CaveBeamHit(cavePressPoint))
            {
                caveWalkTarget = -1;
                if (CaveBeamPointer(cavePressPoint, 0))
                    return CaveBeamPointer(screen, 1);
            }
            if (phase >= 2)
            {
                int target = caveWalkTarget;
                caveWalkTarget = -1;
                if (phase == 2 && (screen - cavePressPoint).magnitude < 24) GoTo(target);
            }
            return true;
        }
        if (phase != 0 || !View.pixelRect.Contains(screen)) return false;
        int suggested = at == CaveBend ? exit : caveDeskStep.Showing ? station : CaveBend;
        if (at != suggested && FindPath(suggested) != null)
        {
            Vector3 landmark = View.WorldToScreenPoint(CaveLandmark(suggested));
            bool hitDot = landmark.z > 0 && Vector2.Distance(screen, landmark) <= Mathf.Max(28, View.pixelHeight * .042f);
            bool hitStairs = suggested == exit ? CaveExitHit(screen) :
                suggested == CaveBend && CaveStairsReady &&
                caveStairContact.Raycast(View.ScreenPointToRay(screen), out _, View.farClipPlane);
            if (hitDot || hitStairs)
            {
                caveWalkTarget = suggested;
                cavePressPoint = screen;
                return true;
            }
        }
        return CaveBeamPointer(screen, phase);
    }

    private Vector3 CaveLandmark(int stop) => stop == station ? caveDeskStep.Position :
        stop == CaveBend ? caveBendLanding.Position : caveFinalLanding.Position;

    private bool AtCaveFork => Chapter == 3 && at == CaveBend && !moving && !finished && ExitPathOpen;

    private bool WalkFromCaveFork(bool returnForRice) =>
        AtCaveFork && (!returnForRice || TowerRiceLeft) && GoTo(returnForRice ? UpperEave : exit);

    private bool DrawCaveFork(float width, float height, bool inputAllowed)
    {
        Rect onward = new(width - 150, height - 112, 112, 40);
        Rect back = new(onward.x - 156, onward.y, 146, onward.height);
        bool over = Hover(onward) || TowerRiceLeft && Hover(back);
        if (TowerRiceLeft && TextControl(back, "← 回矚新樓拾米", right: true) && inputAllowed)
            WalkFromCaveFork(true);
        if (TextControl(onward, "循光出洞 →", right: true) && inputAllowed)
            WalkFromCaveFork(false);
        return over;
    }

    private string CaveHint()
    {
        if (islandStage == 1) return "沿石階走到守境人所在的石坪。";
        if (islandStage == 2) return "守境人身後的洞道正在展開。";
        if (at == CaveBend) return TowerRiceLeft ? "點亮處出洞，也可先回矚新樓拾米。" : "點前方亮處，走到止步臺。";
        if (at == UpperEave) return "點廊橋上的白點，沿原路回洞口。";
        if (at == LowerEave || cursor.rail?.path.to is LowerEave or UpperEave)
            return "點樓前白點登樓，或沿廊橋回洞口。";
        if (at == exit) return null;
        if (at != station) return "點石坪上的白點回到洞口。";
        if (!caveBlankSolved) return "點守境人，補全洞詩「□涵千舍利」。";
        if (TowerRiceLeft) return CaveStairsReady ? "點石階進洞，或點右側廊橋白點拾米。" : "點右側廊橋白點拾米，或將光束拖向守境人。";
        return CaveStairsReady ? "石階已顯，點擊石階或白點上階。" : "按住光束向守境人方向拖動，照亮石階。";
    }

    private void CaveBlocked()
    {
        if (islandStage == 1) caveApproach.Pulse();
        else if (islandStage == 3 && !keeperSpoken && CaveStairsReady)
        {
            keeperLight.Pulse();
            ShowRouteFeedback(CaveHint(), 3.5f);
        }
    }

    private IEnumerator AuditCaveTreads(string directory, bool opening)
    {
        float deadline = Time.realtimeSinceStartup + CaveStairRevealDuration + .65f;
        bool pictures = Array.IndexOf(Environment.GetCommandLineArgs(), "-garden-audit-cave") >= 0;
        var checkpoints = opening ? new[] {.06f, .24f, .43f, .62f, .79f} : new[] {.44f};
        foreach (float point in checkpoints)
        {
            while (opening ? caveStepState.Weight < point : caveStepState.Weight > point)
            {
                if (Time.realtimeSinceStartup > deadline) { Fail("Cave step animation stalled."); yield break; }
                yield return null;
            }
            if (caveTreads.Count != 9 || !caveMovingFlight || !caveStairs.enabled ||
                caveFlight.sharedMesh != caveMovingFlight || caveStairContact.enabled)
            { Fail("The cave must show only the sliced, non-walkable treads during the reveal."); yield break; }

            int first = 0, visible = 0;
            foreach (var tread in caveTreads)
            {
                if (caveDrawnWeight > tread.start) ++visible;
                else for (int i = first; i < tread.end; ++i)
                    if (caveFramePoints[i] != tread.pivot)
                    { Fail("A hidden tread still contributes geometry to the glow mask."); yield break; }
                first = tread.end;
            }
            Debug.Log($"CAVE TREADS opening={opening} progress={caveDrawnWeight:F3} visible={visible}/9");
            if (pictures)
            {
                string label = opening ? "open" : "close";
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory, $"cave-{label}-{Mathf.RoundToInt(point*100):00}.png"));
            }
        }
    }

    private IEnumerator AuditCave(string directory)
    {
        if (!GameObject.Find(KeeperModels[3]) || stops[station].label != "守境人守候的石坪" ||
            stonework || questions.Length != 0 || islandStage != 1 || !caveDeskStep.Showing ||
            FindPath(station) == null || FindPath(UpperEave) != null || FindPath(CaveBend) != null)
        { Fail("The cave should start on the bank with a keeper, no seal puzzle and no hidden routes reachable."); yield break; }
        int previousCollection = collected, previousDeskSeals = legacyDeskSeals;
        if (!CaveClickLanding(station)) { Fail("Cannot click the terrace approach"); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return null; // One idle update publishes the gallery dots after the last stride.
        if (at != station || islandStage != 3 || !caveSlit.activeInHierarchy ||
            caveBendLanding.Showing || FindPath(UpperEave) == null || FindPath(CaveBend) != null || FindPath(exit) != null ||
            !caveStairContact || caveStairContact.enabled || !caveStairs || caveStairs.enabled ||
            collected != previousCollection || legacyDeskSeals != previousDeskSeals || !caveTowerDot.Showing)
        { Fail("The tower must remain open while unlit stairs are invisible and non-walkable."); yield break; }
        yield return new WaitForSeconds(.8f);
        if (GoTo(CaveBend) || GoTo(exit) || CaveStairsReady || !caveBeam.gameObject.activeInHierarchy || caveSun.type != LightType.Spot)
        { Fail("At rest the spotlight must be visible, but not the stairs."); yield break; }
        if (!CheckExitLight(false)) yield break;
        yield return SaveImage(directory, "cave-shadow");
        if (!keeperSpoken)
        {
            yield return AuditCompleteKeeperDialogue();
            yield return new WaitForSeconds(.55f);
        }
        string[] args = Environment.GetCommandLineArgs();
        bool direct = Array.IndexOf(args, "-garden-cave-direct") >= 0;
        bool late = Array.IndexOf(args, "-garden-cave-late") >= 0;
        if (ChapterGrainCount(3) != 1 || !TowerRiceLeft)
        { Fail("Expected only the bank grain on arrival."); yield break; }
        yield return SaveImage(directory, "cave-gallery-choice");
        if (!direct && !late)
        {
            if (!AuditCaveDot(UpperEave, caveTowerDot)) { Fail("Cannot click the gallery from the terrace"); yield break; }
            yield return AuditTowerReturn(directory, 2);
        }
        if (!DragCaveBeamTo(CaveStepFocus)) { Fail("The visible beam must accept a direct mouse drag."); yield break; }
        yield return AuditCaveTreads(directory, true);
        yield return new WaitForSecondsRealtime(.56f);
        if (caveFlight.sharedMesh != caveWholeFlight || (caveStairShardRoot && caveStairShardRoot.gameObject.activeSelf))
        { Fail("The restored flight must be a single original mesh with no loose shards."); yield break; }
        if (!CaveStairsReady || !caveStairContact.enabled || !caveStairs.enabled || !caveBendLanding.Showing ||
            FindPath(CaveBend) == null || caveFinalLanding.Showing)
        { Fail($"The centered spotlight must reveal and restore the original flight (angle {caveSunAngle:F1}, length {caveBeamLength:F2}, lit {caveStepState.Lit}, contact {caveStairContact.enabled})."); yield break; }
        yield return SaveImage(directory, "cave-lit-stairs");
        if (!DragCaveBeamTo(CaveStepFocus + 8f)) { Fail("Cannot drag the lit beam off the stairs."); yield break; }
        yield return AuditCaveTreads(directory, false);
        yield return new WaitForSecondsRealtime(.52f);
        if (!CheckExitLight(false)) yield break;
        if (caveStairs.enabled || caveStairContact.enabled || FindPath(CaveBend) != null)
        { Fail("A misaligned beam must hide the stairs and remove contact."); yield break; }
        if (!DragCaveBeamTo(CaveStepFocus)) { Fail("Cannot re-aim the spotlight."); yield break; }
        yield return new WaitForSecondsRealtime(CaveStairRevealDuration + .40f);
        Vector2 stairScreen = View.WorldToScreenPoint(CaveStepProbe);
        if (!HandleGardenPointer(stairScreen, 0) || caveWalkTarget != CaveBend || !HandleGardenPointer(stairScreen, 2) || !moving)
        { Fail("Clicking the revealed stairs directly must start climbing."); yield break; }
        yield return new WaitWhile(() => moving);
        if (finished || at != CaveBend || !caveFinalLanding.Showing || FindPath(exit) == null || FindPath(station) == null)
        { Fail("The same spotlight must allow the return and onward routes with no second gate."); yield break; }
        yield return new WaitForSeconds(.58f);
        if (!CheckExitLight(true)) yield break;
        yield return SaveImage(directory, "cave-open-turn");
        if (!AtCaveFork || !AuditCaveExitTargets())
        { Fail("The bright opening, upper stair or white dot failed to accept a tap"); yield break; }
        if (late)
        {
            if (ChapterGrainCount(3) != 2 || !WalkFromCaveFork(true))
            { Fail("Cannot go back for the missing tower grain"); yield break; }
            yield return AuditTowerReturn(directory, 3);
            if (!CaveStairsReady || !CaveClickLanding(CaveBend))
            { Fail("Cannot return up the illuminated stairs after retrieving rice"); yield break; }
            yield return new WaitWhile(() => moving);
            yield return new WaitForSeconds(.65f);
            yield return SaveImage(directory, "cave-return-complete");
        }
        int expectedGrains = direct ? 2 : GrainsPerChapter;
        if (!AtCaveFork || ChapterGrainCount(3) != expectedGrains || TowerRiceLeft != direct)
        { Fail("Wrong grain count at the final turn"); yield break; }
        Vector2 glow = View.WorldToScreenPoint(stops[exit].position + Vector3.up * .71f);
        bool exited = direct ? WalkFromCaveFork(false) : late ? CaveClickLanding(exit) :
            HandleGardenPointer(glow, 0) && caveWalkTarget == exit && HandleGardenPointer(glow, 2) && moving;
        if (!exited) { Fail("Cannot leave the cave"); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != exit || !CanLeave || springAudio || backSpringAudio || harpSource && harpSource.isPlaying)
        { Fail("The final stop must allow the ending without seals or automatic water-like sound effects."); yield break; }
        Debug.Log($"CAVE RICE PASSED: {ChapterGrainCount(3)}/3 late={late} direct={direct} exit={at}");
        Debug.Log("CAVE SPOTLIGHT PASSED: drag, narrow activation, full concealment, no barrier, quiet route and ending");
    }

    private bool AuditCaveDot(int stop, LightCue dot)
    {
        Vector3 p = View.WorldToScreenPoint(dot.Position);
        Debug.Log($"CAVE DOT target={stop} hit={RouteDotAt(p)} visible={dot.Showing} screen={p} world={dot.Position}");
        return dot.Showing && View.pixelRect.Contains(p) && AuditRouteDot(stop, dot);
    }

    private IEnumerator AuditTowerReturn(string directory, int count)
    {
        yield return new WaitWhile(() => moving);
        yield return new WaitForSeconds(.72f);
        yield return SaveImage(directory, "cave-tower");
        if (at != UpperEave || TowerRiceLeft || ChapterGrainCount(3) != count ||
            !AuditCaveDot(station, caveReturnDot))
        { Fail("The tower grain or the return dot was unreachable"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSeconds(.7f);
        if (at != station) Fail("Did not return to the terrace");
    }

    private bool AuditCaveExitTargets()
    {
        Vector3 foot = stops[exit].position;
        foreach (Vector3 sample in new[] { caveFinalLanding.Position, foot + Vector3.up * .71f,
            foot + Vector3.up * .42f - View.transform.right * .38f,
            Vector3.Lerp(foot, stops[CaveBend].position, .54f) })
        {
            Vector3 p = View.WorldToScreenPoint(sample);
            if (!View.pixelRect.Contains(p) || !HandleGardenPointer(p, 0) || caveWalkTarget != exit ||
                !HandleGardenPointer(p, 3) || moving) return false;
        }
        return !CaveExitHit(View.pixelRect.min + Vector2.one * 12);
    }

    private bool DragCaveBeamTo(float angle)
    {
        Vector2 start = CaveBeamPoint(caveSunAngle, caveBeamLength * .28f);
        if (!HandleGardenPointer(start, 0)) return false;
        if (!caveBeamHeld)
        {
            float distance = Mathf.Min(caveBeamLength * .88f, 2.64f);
            Vector2 tangent = CaveBeamPoint(caveSunAngle + 1, distance) - CaveBeamPoint(caveSunAngle - 1, distance);
            caveBeamDragAxis = tangent.sqrMagnitude > .25f ? tangent.normalized : new Vector2(-.85f, -.52f).normalized;
            caveDegreesPerPixel = 2f / Mathf.Clamp(tangent.magnitude, View.pixelHeight / 250f, View.pixelHeight / 85f);
            caveBeamPressAngle = caveSunAngle;
        }
        Vector2 end = start + caveBeamDragAxis * ((angle - caveBeamPressAngle) / caveDegreesPerPixel);
        return HandleGardenPointer(end, 1) && HandleGardenPointer(end, 2) && !caveBeamHeld && !moving;
    }

    private bool CaveClickLanding(int stop)
    {
        Vector3 screen = View.WorldToScreenPoint(CaveLandmark(stop));
        return HandleGardenPointer(screen, 0) && caveWalkTarget == stop && HandleGardenPointer(screen, 2) && moving;
    }
}
