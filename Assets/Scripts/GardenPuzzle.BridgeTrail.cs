using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // Keep the six original stops and the old east stair (including its rice slot).
    // The ridge is a loop: both sides meet at the top of the cave steps.
    private const int FishEastLanding = 6, FishFork = 7, FishWillowFork = 8, FishWestBend = 9,
        FishLowBend = 10, FishRearLanding = 11, FishRidge = 12, FishLookout = 13,
        FishCaveSteps = 14, FishCaveMouth = 15;
    private LightCue[] fishTrailDots;

    private void ConfigureBridgeTrail()
    {
        var nodes = new List<Stop>(stops);
        var routes = new List<Path>(paths);
        void Landing(int id, string label, Vector3 position)
        {
            if (nodes.Count != id) throw new System.InvalidOperationException("Unexpected bridge stop order at " + label);
            nodes.Add(new Stop { label = label, position = position });
        }
        void Link(int from, int to, params Vector3[] bends) =>
            routes.Add(new Path { from = from, to = to, gate = FishEastGate, bends = bends });

        Landing(FishFork, "東岸岔臺", new(2.21f,2.22f,3.29f));
        Landing(FishWillowFork, "北汀岔臺", new(-1.96f,1.73f,3.16f));
        Landing(FishWestBend, "柳下回臺", new(-4.82f,1.29f,3.12f));
        Landing(FishLowBend, "背岸低臺", new(-4.13f,.94f,5.96f));
        Landing(FishRearLanding, "背山折臺", new(-1f,1.85f,6.49f));
        Landing(FishRidge, "山脊轉臺", new(2.21f,2.75f,5.11f));
        Landing(FishLookout, "東峰望臺", new(5.00f,3.69f,5.11f));
        Landing(FishCaveSteps, "洞前石階", new(2.36f,2.75f,6.46f));
        Landing(FishCaveMouth, "東峰背岩洞口", new(4.49f,1.79f,5.64f));

        // Front walk and the two ways up to the ridge.
        Link(FishEastLanding, FishFork, new(4.70f,1.52f,3.29f), new(4.50f,1.62f,3.29f),
            new(3.12f,2.22f,3.29f));
        Link(FishFork, FishRidge, new(2.21f,2.22f,3.58f), new(2.21f,2.326f,3.73f),
            new(2.21f,2.75f,4.53f));
        Link(FishFork, FishWillowFork, new(-.17f,2.22f,3.31f), new(-1.08f,1.828f,3.31f),
            new(-1.31f,1.73f,3.28f));
        Link(FishWillowFork, FishRidge, new(-1.96f,1.73f,3.67f), new(-1.96f,1.822f,3.84f),
            new(-1.96f,2.10f,4.60f), new(-1.94f,2.10f,5.17f), new(-1.35f,2.10f,5.17f),
            new(-1.18f,2.193f,5.17f), new(.73f,2.75f,5.17f));
        Link(FishRidge, FishLookout, new(2.74f,2.75f,5.11f), new(2.89f,2.854f,5.11f),
            new(4.61f,3.69f,5.11f));
        Link(FishRidge, FishCaveSteps);

        // The western stairs reconnect to the starting bank only after the
        // fish inlay has raised the whole mountain on this visit.
        Link(FishWillowFork, FishWestBend, new(-3.39f,1.73f,3.12f), new(-4.10f,1.40f,3.12f),
            new(-4.30f,1.29f,3.12f));
        Link(0, FishWestBend, new(-3.98f,.79f,.47f), new(-5.08f,.79f,.68f),
            new(-5.08f,.79f,1.10f), new(-5.08f,.89f,1.29f), new(-4.98f,1.29f,2.18f));
        Link(FishWestBend, FishLowBend, new(-4.85f,1.29f,3.74f), new(-4.81f,1.29f,4.01f),
            new(-4.42f,1.028f,5.08f), new(-4.34f,.94f,5.34f));
        Link(FishLowBend, FishRearLanding, new(-3.53f,.94f,6.10f), new(-3.33f,1.041f,6.14f),
            new(-1.59f,1.85f,6.54f));
        Link(FishRearLanding, FishCaveSteps, new(-.46f,1.85f,6.51f), new(-.29f,1.95f,6.51f),
            new(1.74f,2.75f,6.51f));

        // Descend diagonally to the threshold below the summit lookout.
        Link(FishCaveSteps, FishCaveMouth, new(2.81f,2.75f,6.52f), new(3.03f,2.75f,6.40f),
            new(3.16f,2.63f,6.33f), new(4.24f,1.79f,5.765f));
        stops = nodes.ToArray();
        paths = routes.ToArray();
        exit = FishCaveMouth;
        fishTrailDots = new LightCue[stops.Length];
        for (int i = FishEastLanding; i <= exit; ++i)
            fishTrailDots[i] = AddStopDot(i, FishLight);
    }

    // Offer the neighbouring landings. The player can also pick any exposed
    // stretch of stone directly or retrace a previous section.
    private int FishTrailNext => at switch
    {
        0 => FishWestBend,
        FishEastLanding => FishFork,
        FishFork => FishWillowFork,
        FishWillowFork => FishWestBend,
        FishWestBend => FishLowBend,
        FishLowBend => FishRearLanding,
        FishRearLanding or FishRidge => FishCaveSteps,
        FishLookout => FishRidge,
        FishCaveSteps => exit,
        FishCaveMouth => -1,
        _ => FishEastLanding
    };

    private void ShowBridgeTrail(bool enabled)
    {
        int next = FishTrailNext;
        int alternate = at switch
        {
            FishFork or FishWillowFork => FishRidge,
            FishRidge => FishLookout,
            _ => -1
        };
        for (int i = FishEastLanding; i <= exit; ++i)
            ShowRouteMark(fishTrailDots[i], enabled && (i == next || i == alternate));
    }

    private string BridgeTrailHint() => at switch
    {
        0 => "可從西岸石階上山，沿柳岸繞到東峰背面。",
        FishEastLanding => "沿石階再上一層，走到岔臺。",
        FishFork or FishWillowFork => "可沿柳岸繞行，也可登上山脊。洞口在東峰背面。",
        FishWestBend or FishLowBend or FishRearLanding => "沿背山石徑，走向東峰的洞口。",
        FishRidge => "繞到山背下石階，或先登東峰看橋。",
        FishLookout => "洞口在望臺下方。先回山脊，再繞到山背。",
        FishCaveSteps => "沿石階下行，走到洞口。",
        FishCaveMouth => $"穿過東峰，前往{BookChapters[2]}。",
        _ => "循白點登上東岸，從山背洞口離開。"
    };

    // Darken just the recess behind the white dot, on runtime copies of
    // the existing rock and paving. No extra surface covers the entrance.
    private void ShadeBridgeCave()
    {
        Vector3 inward = new Vector3(.89f,0,-.46f).normalized;
        Vector3 across = Vector3.Cross(inward,Vector3.up);
        foreach (string label in new[] { "Rock | 06｜知鱼桥东岸叠阶与回转台", "Solid | 06 新建｜东峰背岩小洞" })
        {
            var part = stageIslandRoot.Find(label);
            if (!part || !part.TryGetComponent(out MeshFilter filter)) continue;
            var source = filter.sharedMesh;
            var points = source.vertices;
            var colors = source.colors;
            if (colors.Length != points.Length) continue;
            for (int i = 0; i < points.Length; ++i)
            {
                Vector3 delta = part.TransformPoint(points[i]) - stops[exit].position;
                if (delta.y < -.1f || delta.y > 1.46f || Mathf.Abs(Vector3.Dot(delta,across)) > .75f) continue;
                float depth = Vector3.Dot(delta,inward);
                if (depth < -.1f || depth > 1.13f) continue;
                float shade = Mathf.SmoothStep(1,.12f,Mathf.InverseLerp(-.1f,.66f,depth));
                colors[i] *= new Color(shade,shade,shade,1);
            }
            var mesh = Instantiate(source);
            mesh.colors = colors;
            mechanismMeshes.Add(mesh);
            filter.sharedMesh = mesh;
        }
    }

    private void FrameBridgeTrail(int stop)
    {
        // The two stone levels overlap in the opening view. Round the ridge
        // before showing the lower flight so the player can see its entrance.
        if (stop == FishCaveSteps || stop == exit)
            viewRig.SetStationView(new(3.65f,2.39f,5.85f),184,2.14f,-5);
        else if (stop == FishLookout)
            viewRig.SetStationView(new(1.65f,2.12f,3.15f),153,4.28f,-3);
        else if (stop == FishRidge)
            viewRig.SetStationView(new(.9f,2.35f,4.88f),163,4.60f,11);
        else if (stop == FishWillowFork || stop == FishWestBend || stop == FishLowBend || stop == FishRearLanding)
            viewRig.SetStationView(new(.17f,2.05f,4.88f),184,4.95f,16);
        else
            viewRig.SetStationView(new(.06f,1.91f,3.12f),24,4.95f,17);
        viewRig.EaseIntoView(1.05f);
        ShowRouteFeedback(BridgeTrailHint(),3.8f);
    }
}
