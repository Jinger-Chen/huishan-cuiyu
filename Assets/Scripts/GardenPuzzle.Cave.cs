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
                caveOrbit.SetStationView(new Vector3(2.33f, 3.62f, 4.27f), 0, 2.79f);
                break;
            case LowerEave:
                caveOrbit.SetStationView(new Vector3(1.50f, 3.49f, 4.02f), -10, 3.45f);
                break;
            case CaveBend:
                caveRoadKept = true;
                caveOrbit.SetStationView(new Vector3(-1.70f, 4.79f, 6.05f), 34, 1.42f);
                UpdateCaveLightMarks();
                ShowRouteFeedback(CaveHint(), 4.2f);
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
        caveOrbit.SetStationView(new Vector3(-1.70f, 4.17f, 4.64f), 32, 2.40f);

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
        int suggested = islandStage == 1 ? station : at == CaveBend ? exit : CaveBend;
        if (at != suggested && FindPath(suggested) != null)
        {
            Vector3 landmark = View.WorldToScreenPoint(CaveLandmark(suggested));
            bool hitDot = landmark.z > 0 && Vector2.Distance(screen, landmark) <= Mathf.Max(28, View.pixelHeight * .042f);
            bool hitStairs = false;
            if (!hitDot && CaveStairsReady)
            {
                Ray ray = View.ScreenPointToRay(screen);
                if (suggested == CaveBend && caveStairContact)
                    hitStairs = caveStairContact.Raycast(ray, out _, View.farClipPlane);
                else if (suggested == exit)
                {
                    if (Physics.Raycast(ray, out RaycastHit hit, View.farClipPlane, 1, QueryTriggerInteraction.Ignore))
                        hitStairs = hit.point.z > 5.45f && hit.point.y > 3.75f;
                }
            }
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

    private string CaveHint()
    {
        if (islandStage == 1) return "沿石階走到守境人所在的石坪。";
        if (islandStage == 2) return "守境人身後的洞道正在展開。";
        if (at == CaveBend) return "石階已顯，點前方白點或石階走向洞內。";
        if (at != station) return null;
        if (!caveBlankSolved) return "點守境人，補全洞詩「□涵千舍利」。";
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

    private IEnumerator AuditCave(string directory)
    {
        if (!GameObject.Find(KeeperModels[3]) || stops[station].label != "守境人守候的石坪" ||
            stonework || questions.Length != 0 || islandStage != 1 || !caveDeskStep.Showing ||
            FindPath(station) == null || FindPath(UpperEave) != null || FindPath(CaveBend) != null)
        { Fail("The cave should start on the bank with a keeper, no seal puzzle and no hidden routes reachable."); yield break; }
        int previousCollection = collected, previousDeskSeals = legacyDeskSeals;
        if (!CaveClickLanding(station)) { Fail("Cannot click the terrace approach"); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        if (at != station || islandStage != 3 || !caveSlit.activeInHierarchy ||
            caveBendLanding.Showing || FindPath(UpperEave) == null || FindPath(CaveBend) != null || FindPath(exit) != null ||
            !caveStairContact || caveStairContact.enabled || !caveStairs || caveStairs.enabled ||
            collected != previousCollection || legacyDeskSeals != previousDeskSeals || cues.Count != 5)
        { Fail("The tower must remain open while unlit stairs are invisible and non-walkable."); yield break; }
        yield return new WaitForSeconds(.8f);
        if (GoTo(CaveBend) || GoTo(exit) || CaveStairsReady || !caveBeam.gameObject.activeInHierarchy || caveSun.type != LightType.Spot)
        { Fail("At rest the spotlight must be visible, but not the stairs."); yield break; }
        if (!CheckExitLight(false)) yield break;
        yield return SaveImage(directory, "cave-shadow");
        if (previousDeskSeals != 0)
        {
            if (!GoTo(UpperEave)) { Fail("The optional tower viewpoint is unreachable"); yield break; }
            yield return new WaitWhile(() => moving);
            yield return new WaitForSeconds(.7f);
            yield return SaveImage(directory, "cave-tower");
            if (at != UpperEave || !GoTo(station)) { Fail("Cannot return from the optional tower viewpoint"); yield break; }
            yield return new WaitWhile(() => moving);
            yield return new WaitForSeconds(.7f);
        }
        if (!keeperSpoken)
        {
            yield return AuditCompleteKeeperDialogue();
            yield return new WaitForSeconds(.55f);
        }
        if (!DragCaveBeamTo(CaveStepFocus)) { Fail("The visible beam must accept a direct mouse drag."); yield break; }
        yield return new WaitForSecondsRealtime(CaveStairRevealDuration + .40f);
        if (!CaveStairsReady || !caveStairContact.enabled || !caveStairs.enabled || !caveBendLanding.Showing ||
            FindPath(CaveBend) == null || caveFinalLanding.Showing)
        { Fail($"The centered spotlight must reveal and restore the original flight (angle {caveSunAngle:F1}, length {caveBeamLength:F2}, lit {caveStepState.Lit}, contact {caveStairContact.enabled})."); yield break; }
        yield return SaveImage(directory, "cave-lit-stairs");
        if (!DragCaveBeamTo(CaveStepFocus + 8f)) { Fail("Cannot drag the lit beam off the stairs."); yield break; }
        yield return new WaitForSecondsRealtime(.95f);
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
        if (!CaveClickLanding(exit)) { Fail("Cannot click the final cave stop"); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != exit || !CanLeave || springAudio || backSpringAudio || routeAudio && routeAudio.isPlaying)
        { Fail("The final stop must allow the ending without seals or automatic water-like sound effects."); yield break; }
        Debug.Log("CAVE SPOTLIGHT PASSED: drag, narrow activation, full concealment, no barrier, quiet route and ending");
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
