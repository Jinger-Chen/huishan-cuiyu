using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const int RearLanding = 6, RearFoot = 7, RearMouth = 8, RearCave = 9;
    private const int RearView = 2, MouthView = 3, UpperView = 9;
    private LightCue rearStart, rearTurn, rearFoot, rearDoor, caveThreshold;
    private LightCue backToDesk, backToLanding, backToTurn, backFromCave;

    private bool PoetryExitOpen => islandStage == 3 && stamped && keeperSpoken && poetryBlankSolved;
    private bool InPoetryCave => Chapter == 2 && at == RearCave && PoetryExitOpen;

    private void BuildPoetryRoute()
    {
        // At a bend, mark the exposed first tread in the direction of travel.
        // The walk itself follows the authored path all the way to the landing.
        LightCue Mark(int stop, Vector3 point)
        {
            var dot = AddStopDot(stop, CloudWhite);
            dot.Position = StoneMarkPosition(point) + Vector3.up * .055f;
            dot.Visible(false);
            return dot;
        }

        poetryExitCue = Mark(exit, new Vector3(-1.06f,4.23f,2.74f));
        rearStart = Mark(RearLanding, new Vector3(-1.65f,4.23f,4.32f));
        rearTurn = Mark(CaveRearTurn, stops[CaveRearTurn].position);
        rearFoot = Mark(RearFoot, new Vector3(1.675f,1.56f,7.19f));
        Vector3 doorstep = new(1.675f,2.0f,6.14f);
        rearDoor = Mark(RearCave, doorstep);
        caveThreshold = Mark(RearMouth, doorstep);
        backToDesk = Mark(stamp, new Vector3(1.33f,4.23f,5.75f));
        backToLanding = Mark(RearLanding, stops[RearLanding].position);
        backToTurn = Mark(CaveRearTurn, new Vector3(-2.52f,2.98f,7.42f));
        backFromCave = Mark(stamp, new Vector3(1.675f,1.82f,6.57f));
    }

    private void UpdatePoetryRoute()
    {
        bool idle = islandStage == 3 && !moving && !growingIsland && !GardenUiOpen && !CanLeave;
        // A free click on a flight may stop between nodes. Offer both ends.
        Path rail = at < 0 ? cursor.rail?.path : null;
        bool upper = idle && (at == stamp || at == CloudLookout || rail?.to == stamp || rail?.to == exit);
        ShowRouteMark(poetryExitCue, upper && at != CloudLookout && PoetryExitOpen);
        ShowRouteMark(rearStart, upper || idle && rail?.to == RearLanding);
        ShowRouteMark(rearTurn, idle && (at == RearLanding || rail?.to == CaveRearTurn));
        ShowRouteMark(rearFoot, idle && (at == CaveRearTurn || rail?.to == RearFoot));
        bool approach = idle && (at == RearFoot || rail?.to is RearMouth or RearCave);
        ShowRouteMark(caveThreshold, approach && !PoetryExitOpen);
        ShowRouteMark(rearDoor, PoetryExitOpen && (approach || idle && at == RearMouth));
        ShowRouteMark(backToDesk, idle && (at == RearLanding || rail?.to == RearLanding));
        ShowRouteMark(backToLanding, idle && (at == CaveRearTurn || rail?.to == CaveRearTurn));
        ShowRouteMark(backToTurn, idle && (at == RearFoot || rail?.to == RearFoot));
        ShowRouteMark(backFromCave, idle && (at == RearCave || at == RearMouth || rail?.to == RearCave || rail?.to == RearMouth));
        if (islandStage == 3)
            ShowRouteMark(keeperLight, upper && at != stamp && rail?.to != exit);
    }

    private void FramePoetryWalk(WalkLeg leg)
    {
        if (islandStage < 3) return;
        Path path = leg.rail.path;
        int frame = path.to switch
        {
            RearLanding => leg.end > leg.start ? RearView : UpperView,
            CaveRearTurn or RearFoot => RearView,
            RearMouth or RearCave => leg.end > leg.start ? MouthView : RearView,
            _ => -1
        };
        if (frame < 0) return;
        // Re-centre once on departure. Manual orbit is still available during a walk.
        poetryOrbit.ResetView();
        if (poetryView == frame) return;
        SetPoetryView(frame);
        poetryOrbit.EaseIntoView(.82f);
    }

    private string PoetryRearHint()
    {
        if (CanLeave) return string.Empty;
        if (at == RearCave || at == RearMouth && !PoetryExitOpen) return "還缺詩頁。點洞外白點，沿原路回亭見守境人。";
        if (at == RearMouth || at == RearFoot)
            return PoetryExitOpen ? "點洞口白點，穿過背嵐小洞前往涵光洞。" : "前方是背嵐小洞。先回詩亭補詩，才能穿洞離開。";
        if (at == RearLanding || at == CaveRearTurn || poetryView == RearView)
            return "循白點下背嵐石階，或沿上行的白點回亭。";
        if (at == CloudLookout && PoetryExitOpen) return "點案前白點回亭出園，或沿亭後白點下山穿洞。";
        if (at == stamp && !poetryBlankSolved) return "點守境人，補全碑詩「春水漾方□」。";
        if (at == stamp && PoetryExitOpen) return "詩頁已入冊。點竹林一側的白點前往涵光洞，或沿亭後石階探洞。";
        if (PoetryExitOpen) return "點亭側白點前往涵光洞，也可沿背山石階穿洞。";
        return "點詩案旁的白點見守境人，或沿亭後白點探洞。";
    }
}
