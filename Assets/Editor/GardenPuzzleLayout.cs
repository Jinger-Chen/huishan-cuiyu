using UnityEditor;
using UnityEngine;

public static class GardenPuzzleLayout
{
    private static GardenPuzzle.Stop Stop(string label, float x, float y, float z) =>
        new() { label = label, position = new Vector3(x, y, z) };
    private static Vector3 P(float x, float y, float z) => new(x, y, z);
    private static GardenPuzzle.Path Walk(int from, int to, params Vector3[] bends) =>
        new() { from = from, to = to, bends = bends };
    private static GardenPuzzle.Path Open(int from, int to, params Vector3[] bends) =>
        new() { from = from, to = to, bends = bends, locked = true };
    private static GardenPuzzle.Question Ask(string line, int correct, params string[] answers) =>
        new() { line = line, correct = correct, answers = answers };

    public static void Add(ChickenWalk chicken, int chapter, string materials, Material motes)
    {
        var puzzle = new GameObject("惠山 · 关卡与趣签").AddComponent<GardenPuzzle>();
        puzzle.chicken = chicken;
        puzzle.interfaceFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Typography/HuiwenMinchoGBK.ttf");
        if (!puzzle.interfaceFont)
            throw new System.InvalidOperationException("The Huiwen interface font is missing.");
        chicken.guided = true;
        Material stone = MakeMaterial(materials, "机栝 · 青灰石", new Color32(161, 180, 193, 255), Color.black);
        Material gold = MakeMaterial(materials, "机栝 · 金线", new Color32(205, 174, 107, 255), new Color(.59f, .37f, .067f));
        switch (chapter)
        {
            case 0: Water(puzzle, stone, gold); break;
            case 1: Fish(puzzle, stone, gold); break;
            case 2: Poetry(puzzle, stone, gold); break;
            case 3: Cave(puzzle); break;
        }
        if (puzzle.stonework) puzzle.stonework.motes = motes;
        if (puzzle.bridge) puzzle.bridge.motes = motes;
    }

    private static void Water(GardenPuzzle level, Material stone, Material gold)
    {
        level.nameLine = "水乐幻境";
        level.instruction = "點一下水池裡發光的小魚。";
        level.afterSolve = "收下聲趣籤，前往知鱼幻境。";
        level.inscription = "守境人把聲趣籤交給小雞。";
        level.sealMask = 1;
        level.station = 1; level.stamp = 3; level.exit = 4;
        level.questions = System.Array.Empty<GardenPuzzle.Question>();
        level.stops = new[] {
            Stop("", -.13f,.64f,-2.88f), Stop("听泉", .96f,1.37f,-.88f),
            Stop("亭前石阶", -1.53f,2.53f,-.76f), Stop("饮绿亭", -1.83f,4.56f,2.32f),
            Stop("亭后北肩", -2.06f,4.48f,2.93f),
            Stop("西侧回望台", -2.16f,.64f,-2.88f)
        };
        level.paths = new[] {
            Walk(0,1,P(1.28f,.64f,-2.56f),P(1.28f,.64f,-2.32f),P(1.28f,.89f,-1.92f),P(1.12f,1.13f,-1.52f),P(.96f,1.38f,-1.20f)),
            Walk(1,2,P(.40f,1.77f,-.88f),P(.08f,1.98f,-.88f),P(-.55f,2.34f,-.88f),P(-.91f,2.56f,-.88f)),
            Walk(2,3,P(-2.64f,2.53f,-.08f),P(-2.64f,2.88f,.72f),P(-2.64f,3.12f,1.20f),P(-2.80f,3.24f,2f),P(-2.96f,3.47f,2.48f),P(-2.64f,3.70f,2.8f),P(-2.4f,3.94f,3.28f),P(-2.08f,4.19f,3.28f),P(-2,4.52f,2.80f)),
            Walk(3,4), Walk(0,5)
        };
    }

    private static void Fish(GardenPuzzle level, Material stone, Material gold)
    {
        level.nameLine = "知鱼幻境";
        level.instruction = "从西岸上桥，与守境人说话，再到主桥断口。";
        level.afterSolve = "桥板接齐后，走过主桥，沿东岸石阶继续。";
        level.inscription = "「知鱼」。守境人留下鱼趣签，小鸡从东岸继续游园。";
        level.sealMask = 2;
        level.station = 2; level.stamp = 3; level.exit = 4; level.observation = 1;
        level.questions = System.Array.Empty<GardenPuzzle.Question>();
        level.stops = new[] {
            Stop("",-3.16f,.86f,.42f), Stop("桥心观鱼",.30f,.95f,.42f),
            Stop("转桥石座",4.65f,.677f,-1.55f), Stop("观鱼台",2.46f,.689f,-1.95f),
            Stop("向东岸出",5.14f,.79f,.45f), Stop("西岸临水台",-4.96f,.25f,-2.48f)
        };

        // The original shore tread meets the circular bearing before the movable span.
        Vector3 bearing = P(4.25f,.689f,-1.54f);
        GardenPuzzle.Path crossing = Open(2,3,bearing);
        crossing.onMechanism = true;
        level.paths = new[] {
            Walk(0,5,P(-3.52f,.826f,.24f),P(-3.76f,.826f,0),P(-4.24f,.786f,-.4f),
                P(-4.40f,.693f,-.72f),P(-4.48f,.60f,-1.04f),P(-4.64f,.60f,-1.36f),
                P(-4.64f,.425f,-1.84f),P(-4.72f,.25f,-2.24f)),
            Walk(0,1,P(-1.58f,.93f,.42f)), Walk(1,4,P(2.63f,.89f,.42f), P(3.92f,.78f,.42f)),
            Walk(4,2,P(5.12f,.79f,.24f), P(4.96f,.79f,.08f), P(4.96f,.79f,-.16f), P(4.96f,.746f,-.40f), P(4.88f,.746f,-.48f), P(4.88f,.532f,-.64f), P(4.80f,.532f,-.88f), P(4.72f,.532f,-1.28f), P(4.64f,.677f,-1.44f)), crossing
        };
        level.bridge = new GameObject("旋桥 · 接池心观鱼台").AddComponent<TurningGardenBridge>();
        level.bridge.Configure(level.stops[2].position, bearing, level.stops[3].position, .46f, -.34f, stone, gold);
    }

    private static void Poetry(GardenPuzzle level, Material stone, Material gold)
    {
        level.nameLine = "寻诗幻境";
        level.instruction = "沿方塘南面的折阶上山，到透景石前回望水池。";
        level.afterSolve = "补上「塘」，透景石旁的景框亮了。沿诗径去亭侧收下诗页。";
        level.inscription = "春水漾方塘。守境人把这句记入锦囊。";
        level.station = 2; level.stamp = 3; level.exit = 4;
        level.questions = new[] { Ask("透过石孔回望，山下水面有四角。\n「春水漾方□」", 2, "台", "山", "塘") };
        level.stops = new[] {
            Stop("",.89f,.37f,-4.76f), Stop("方塘上阶",-1.04f,1.24f,-1.84f),
            Stop("透景石",-3.12f,2.84f,.96f), Stop("诗亭侧台",-1.36f,4.22f,2.08f),
            Stop("拾级出园",-.24f,4.11f,1.76f), Stop("方塘南台",.26f,.372f,-5.28f),
            Stop("亭背石阶",1.33f,4.23f,6.41f), Stop("背岚转台",1.675f,1.56f,7.42f),
            Stop("背岚洞口",1.675f,2f,6.05f), Stop("背岚小洞",1.675f,2f,4.95f)
        };
        level.paths = new[] {
            Walk(0,1,P(.88f,.37f,-4.26f),P(.88f,.59f,-3.84f),P(.88f,.8f,-3.44f),P(.72f,.91f,-3.2f),P(.4f,.91f,-2.48f),P(.08f,1.24f,-2.48f),P(-1.12f,1.24f,-2.32f)),
            Walk(1,2,P(-1.04f,2.03f,-.48f),P(-.88f,2.14f,-.24f),P(-.8f,2.14f,.24f),P(-1.68f,2.14f,.32f),P(-2.16f,2.61f,.48f),P(-2.56f,2.84f,.64f)),
            Open(2,3,P(-3.12f,3.07f,1.76f),P(-3.12f,3.29f,2.24f),P(-3.12f,3.48f,2.80f),
                P(-2.96f,3.47f,2.96f),P(-2.96f,3.69f,3.04f),P(-2.80f,3.80f,3.04f),P(-2.64f,3.90f,3.04f),
                P(-2.40f,4.01f,3.04f),P(-2.24f,3.81f,3.04f),P(-2f,3.95f,2.72f),P(-1.92f,4.21f,2.56f),
                P(-1.76f,4.22f,2.40f)),
            Walk(3,4,P(-.64f,4.22f,2.08f)), Walk(0,5,P(.56f,.372f,-5.12f)),
            // The branch begins beyond the poem stair gate and follows the original landing and stair centerlines.
            Walk(3,6,P(-1.82f,4.23f,2.10f),P(-1.82f,4.23f,3.38f),P(-2f,4.23f,3.78f),
                P(-2f,4.23f,4.88f),P(-1.81f,4.23f,5.13f),P(1.33f,4.23f,5.13f)),
            Walk(6,7,P(.74f,4.23f,6.41f),P(-2.14f,2.98f,6.41f),P(-2.56f,2.98f,6.41f),
                P(-2.56f,2.98f,7.46f),P(-2.14f,2.98f,7.47f),P(1.28f,1.56f,7.42f)),
            Walk(7,8,P(1.675f,1.56f,6.985f),P(1.675f,2f,6.135f)), Walk(8,9)
        };
        var poetryTreads = new Vector3[6];
        for (int i = 0; i < poetryTreads.Length; i++)
            poetryTreads[i] = P(-3.12f, 2.973f + .105f * i, 1.543f + .222f * i);
        level.stonework = Pieces("显影 · 诗径石阶", stone, gold, poetryTreads,
            new Vector3(.74f,.112f,.204f), new Vector3(0,-.21f,0), 0);
    }

    private static void Cave(GardenPuzzle level)
    {
        level.nameLine = "涵光幻境";
        level.instruction = "从云岸走到守境人所在的石坪，再沿微光走进涵光洞。";
        level.station = 3; level.exit = 4;
        level.questions = System.Array.Empty<GardenPuzzle.Question>();
        level.stops = new[] {
            Stop("",.98f,.26f,-4.28f), Stop("沿崖转台",.73f,1.05f,0),
            Stop("瞩新楼",3.2f,3.22f,4.72f), Stop("洞前石坪",-2.40f,3.34f,2.76f),
            Stop("洞内长卷",-1.52f,3.91f,5.84f), Stop("临崖小平台",1.68f,1.05f,-.48f)
        };
        level.paths = new[] {
            Walk(0,1,P(.96f,.26f,-3.60f),P(.8f,.60f,-2.88f),P(.8f,.94f,-2.16f),P(.8f,1.05f,-2.08f),P(.72f,1.05f,-1.36f),P(.48f,1.05f,-.88f)),
            Walk(3,2,P(-2.4f,3.34f,3.44f),P(-1.68f,3.34f,3.84f),P(-.40f,3.34f,3.68f),P(.64f,3.34f,3.60f),P(.88f,3.24f,3.36f),P(1.20f,3.46f,3.20f),P(1.60f,3.22f,3.20f),P(1.92f,2.95f,3.44f),P(2.32f,2.95f,3.68f),P(2.64f,2.95f,3.84f),P(2.96f,3.26f,3.92f),P(2.88f,3.13f,4.32f)),
            Walk(1,3,P(-.32f,1.62f,0),P(-1.36f,2.2f,-.16f),P(-2.64f,2.2f,.08f),P(-2.64f,2.2f,.8f),P(-2.72f,2.31f,.96f),P(-2.72f,3.34f,2.88f)),
            Walk(3,4,P(-2.4f,3.34f,3.44f),P(-1.68f,3.34f,3.84f),P(-1.04f,3.43f,4.32f),P(-1.20f,3.51f,5.04f)),
            Walk(1,5,P(1.12f,1.05f,-.40f),P(1.52f,1.05f,-.48f))
        };
    }

    private static GardenStonework Pieces(string name, Material stone, Material gold,
        Vector3[] positions, Vector3 dimensions, Vector3 offset, float heading)
    {
        var assembly = new GameObject(name).AddComponent<GardenStonework>();
        assembly.stone = stone;
        assembly.inlay = gold;
        assembly.positions = positions;
        assembly.dimensions = dimensions;
        assembly.closedOffset = offset;
        assembly.heading = heading;
        return assembly;
    }

    private static Material MakeMaterial(string directory, string name, Color tint, Color emission)
    {
        var material = new Material(Shader.Find("Standard")) { name = name, color = tint };
        material.SetFloat("_Glossiness", .16f);
        if (emission != Color.black)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }
        AssetDatabase.CreateAsset(material, $"{directory}/{name}.mat");
        return material;
    }
}
