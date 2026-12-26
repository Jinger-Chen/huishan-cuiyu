using UnityEngine;
using UnityEngine.Rendering;

// A little luminous fish swims just at the surface so its silhouette can be read from the shore.
public sealed class SpringPuzzleFish : MonoBehaviour
{
    private const float Surface = 1.39f;
    private const float SwimRate = .87f;
    private const float SplashAt = .24f;
    private const float SplashDuration = .80f;
    internal const string BridgeBakedBodies = "Fish | 06 知鱼桥｜鱼群与游纹";
    internal const string BridgeBakedEyes = "Solid | 06 知鱼桥｜鱼群与游纹";
    private Material flank, back, fins, eye, shine, rippleInk;
    private Material redFlank, redBack, redFins;
    private readonly (Transform fish, Transform tail)[] shoal = new (Transform, Transform)[3];
    private Color flankLight = new(.37f,.87f,.96f), backLight = new(.69f,.98f,.98f);
    private GameObject body;
    private readonly Mesh[] meshes = new Mesh[6];
    private readonly LineRenderer[] ripples = new LineRenderer[2];
    private readonly MaterialPropertyBlock rippleLook = new();
    private LineRenderer guideRing;
    private Transform tail;
    private float born, dived = float.NegativeInfinity, guideStrength;
    private bool splashStarted;
    private Vector3 splash;

    internal Vector3 Target => transform.position + transform.forward * .047f;

    private void Awake()
    {
        born = Time.time;
        flank = Finish("鱼身 · 月白", new Color(.23f,.63f,.68f), flankLight);
        back = Finish("鱼背 · 青白", new Color(.45f,.82f,.83f), backLight);
        fins = Finish("鱼鳍 · 青蓝", new Color(.11f,.48f,.52f), new Color(.17f,.57f,.61f));
        eye = Finish("鱼眼 · 靛青", new Color(.019f,.070f,.094f), Color.black);
        shine = Finish("瞳光 · 冷白", new Color(.68f,.88f,.96f), new Color(.55f,.85f,1f));
        body = new GameObject("小鱼与游动的鳍") { layer = 2 };
        body.transform.SetParent(transform, false);
        body.transform.localScale = Vector3.one * 1.14f;
        BuildBody(body.transform);
        BuildFins(body.transform);
        bool pond = pondIndex >= 0;
        for (int side = -1; side <= 1; side += 2)
        {
            MarkEye(side, .044f, eye, pond ? new Vector3(.082f,.025f,.167f) : new Vector3(.0636f,.009f,.127f));
            MarkEye(side, .018f, shine, pond ? new Vector3(.098f,.035f,.174f) : new Vector3(.0667f,.016f,.125f));
        }
        if (pond)
        {
            UseVermilion();
            SwimPond(0);
            return;
        }
        if (bridgeIndex >= 0)
        {
            UseBridgePalette(bridgeFish[bridgeIndex].tone);
            foreach (Material paint in new[] { flank, back, fins, eye, shine })
            {
                paint.DisableKeyword("_EMISSION");
                paint.SetColor("_EmissionColor",Color.black);
            }
            ownParts = body.GetComponentsInChildren<MeshRenderer>();
            EyeMount = new GameObject("魚眼 · 第一人稱").transform;
            EyeMount.SetParent(body.transform, false);
            EyeMount.localPosition = new Vector3(0, .009f, .127f);
            EyeMount.localRotation = Quaternion.Euler(-11f, 0, 0);

            SwimBridge(0);
            return;
        }
        Shader rippleShader = Shader.Find("Huishan/Route Light");
        rippleInk = new Material(rippleShader) { name = "池鱼 · 水纹" };
        rippleInk.SetColor("_Tint", new Color(.53f,.87f,1f));

        guideRing = BuildRipple("引路水紋", .026f);
        for (int i = 0; i < ripples.Length; i++) ripples[i] = BuildRipple($"潛水波紋 {i + 1}", .018f);
        Swim(0);
    }

    // The spring fish and the pond school use the same geometry, light pulse,
    // and articulated tail. The pond has its own palette, swim path and scale.
    private int pondIndex = -1;
    private static readonly Vector2[] channel = {
        new(-4.12f,-2.10f), new(-3.05f,-2.10f), new(-2.06f,-2.14f),
        new(-1.65f,-2.72f), new(-2.38f,-3.16f), new(-3.04f,-3.73f),
        new(-3.60f,-4.23f), new(-4.13f,-3.98f), new(-4.48f,-3.24f),
        new(-4.41f,-2.61f)
    };
    private static readonly float[] offsets = { 9.68f, 1.18f, 3.34f, 6.86f };
    private static readonly float[] sizes = { .85f, .69f, .76f, .65f };
    internal float TailAngle => Mathf.DeltaAngle(0,tail.localEulerAngles.y);
    internal bool HasSharedFishShape => meshes[0] && meshes[0].vertexCount == 24 &&
        meshes[1] && meshes[1].vertexCount == 48 && meshes[2] && meshes[2].vertexCount == 18 &&
        meshes[3] && meshes[3].vertexCount == 12 && meshes[4] && meshes[4].vertexCount == 12 &&
        meshes[5] && meshes[5].vertexCount == 36;

    private int bridgeIndex = -1;
    internal Transform EyeMount { get; private set; }
    private MeshRenderer[] ownParts;
    private float glide, glideSpeed;
    private bool riding;

    internal void SetRiding(bool active)
    {
        riding = active;
        // Hide only this fish's skin. The camera is between the two eyes, inside the head.
        foreach (var part in ownParts) part.forceRenderingOff = active;
    }
    private enum BridgeTone { Teal, Amber, Orange, Gold }
    // Positions, headings, size order and color families come from the seven baked fish.
    private static readonly (Vector3 center, float yaw, float size, BridgeTone tone)[] bridgeFish =
    {
        (new(-1.067f,-.139f, 1.791f),145.2f,.69f,BridgeTone.Teal),
        (new( .479f,-.136f,-.760f),-26.0f,1.03f,BridgeTone.Teal),
        (new(-.314f,-.137f,-2.866f),106.9f,.89f,BridgeTone.Amber),
        (new(-2.444f,-.134f,-1.642f), 86.9f,1.20f,BridgeTone.Orange),
        (new(-1.407f,-.136f,-2.167f), 52.9f,1.02f,BridgeTone.Gold),
        (new(1.589f,-.137f,-2.400f),-52.2f,.89f,BridgeTone.Orange),
        (new(2.411f,-.138f,-1.638f),-47.5f,.75f,BridgeTone.Gold)
    };

    internal static SpringPuzzleFish[] BridgeSchool(Transform island)
    {
        var school = new GameObject("知魚橋 · 池中游魚").transform;
        school.SetParent(island, false);
        school.gameObject.SetActive(false);
        var fish = new SpringPuzzleFish[bridgeFish.Length];
        for (int i = 0; i < fish.Length; i++)
        {
            var member = new GameObject($"知魚橋 · 游魚 {i+1}");
            member.transform.SetParent(school, false);
            var swimmer = member.AddComponent<SpringPuzzleFish>();
            swimmer.bridgeIndex = i;
            swimmer.transform.localScale = Vector3.one * bridgeFish[i].size;
            fish[i] = swimmer;
        }
        foreach (string label in new[] { BridgeBakedBodies, BridgeBakedEyes })
            if (island.Find(label) is Transform old && old.TryGetComponent<MeshRenderer>(out var renderer))
                renderer.enabled = false;
        school.gameObject.SetActive(true);
        return fish;
    }

    private void UseBridgePalette(BridgeTone tone)
    {
        (Color top, Color side, Color fin, Color light) = tone switch
        {
            BridgeTone.Teal => (new Color(.24f,.43f,.43f), new Color(.15f,.31f,.34f),
                new Color(.10f,.24f,.28f), new Color(.086f,.159f,.178f)),
            BridgeTone.Amber => (new Color(.86f,.58f,.22f), new Color(.66f,.36f,.12f),
                new Color(.54f,.34f,.12f), new Color(.41f,.25f,.078f)),
            BridgeTone.Orange => (new Color(.98f,.57f,.24f), new Color(.80f,.31f,.075f),
                new Color(.67f,.19f,.066f), new Color(.60f,.22f,.065f)),
            _ => (new Color(1f,.78f,.45f), new Color(.85f,.58f,.25f),
                new Color(.66f,.46f,.18f), new Color(.65f,.42f,.16f))
        };
        back.color = top;
        flank.color = side;
        fins.color = fin;
        backLight = light;
        flankLight = light * .62f;
        fins.SetColor("_EmissionColor", light * .34f);
    }

    private void SwimBridge(float time)
    {
        var fish = bridgeFish[bridgeIndex];
        float cycle = bridgeIndex * 1.71f;
        float phase = time * (.75f + bridgeIndex * .031f) + cycle;
        var heading = Quaternion.Euler(0, fish.yaw, 0);
        Vector3 drift = heading * new Vector3(.076f * Mathf.Sin(phase * 1.08f),
            .008f * Mathf.Sin(phase * 2.1f), .11f * Mathf.Sin(phase));
        // Glide out from the resting spot and turn along the water. This
        // animation drives the actual swimmer; the camera has no world path.
        glide = Mathf.SmoothDamp(glide, riding ? 1f : 0f, ref glideSpeed, riding ? 4.6f : 1.6f);
        float turn = (bridgeIndex == 3 ? -32f : 29f) * glide;
        drift += heading * Quaternion.Euler(0, turn * .5f, 0) * Vector3.forward * (.98f * glide);
        transform.SetLocalPositionAndRotation(fish.center + drift, heading * Quaternion.Euler(0,turn,0) *
            Quaternion.Euler(2f * Mathf.Sin(phase), 8f * Mathf.Sin(phase * 1.08f), 2f * Mathf.Cos(phase)));
        PaintSwimmer(time + cycle, 0);
    }

    internal static SpringPuzzleFish[] School(Transform island)
    {
        var school = new GameObject("方塘 · 朱紅游魚").transform;
        school.SetParent(island, false);
        // Set the pond variant before Awake builds the eyes, layer and fins.
        school.gameObject.SetActive(false);
        var fish = new SpringPuzzleFish[offsets.Length];
        for (int i = 0; i < fish.Length; ++i)
        {
            var member = new GameObject($"方塘紅魚 {i+1}");
            member.transform.SetParent(school, false);
            var swimmer = member.AddComponent<SpringPuzzleFish>();
            swimmer.transform.localScale = Vector3.one * sizes[i];
            swimmer.pondIndex = i;
            fish[i] = swimmer;
        }
        school.gameObject.SetActive(true);
        return fish;
    }

    // The light pulse reads these per-fish colors every frame. Keep the spring's blue guide independent.
    private void UseVermilion()
    {
        back.name = "鱼背 · 朱红";
        back.color = new Color(.98f,.155f,.063f);
        backLight = new Color(.79f,.036f,.009f);
        flank.name = "鱼身 · 丹红";
        flank.color = new Color(.80f,.048f,.028f);
        flankLight = new Color(.53f,.008f,.004f);
        fins.name = "鱼鳍 · 绛红";
        fins.color = new Color(.59f,.018f,.026f);
        fins.SetColor("_EmissionColor", new Color(.36f,.005f,.008f));
    }

    internal bool HasPalette(bool red)
    {
        static bool Matches(Color c, bool warm) => warm
            ? c.r > Mathf.Max(c.g,c.b) * 2f
            : c.b > c.r && c.g > c.r;
        bool Check(Material m) => Matches(m.color, red) && Matches(m.GetColor("_EmissionColor"), red);
        return Check(back) && Check(flank) && Check(fins);
    }

    private static Vector2 Channel(float at)
    {
        int n = channel.Length;
        float phase = Mathf.Repeat(at,n);
        int i = Mathf.FloorToInt(phase);
        float f = phase-i;
        Vector2 a = channel[(i+n-1)%n], b = channel[i%n], c = channel[(i+1)%n], d = channel[(i+2)%n];
        return b + .5f*f*((c-a)+f*((2*a-5*b+4*c-d)+f*(-a+3*b-3*c+d)));
    }

    private void SwimPond(float time)
    {
        float cycle = pondIndex * 1.69f;
        float s = offsets[pondIndex] + time * .554f + .112f * Mathf.Sin(time*.95f + cycle);
        Vector2 p = Channel(s);
        Vector2 forward = (Channel(s+.065f)-Channel(s-.065f)).normalized;
        Vector2 lateral = new(-forward.y,forward.x);
        p += lateral * (.048f*Mathf.Sin(time*1.31f+cycle));
        float bob = .009f*Mathf.Sin(2.48f*time+cycle);
        transform.position = new Vector3(p.x,.135f + .024f*sizes[pondIndex] + bob,p.y);
        transform.rotation = Quaternion.LookRotation(new Vector3(forward.x,0,forward.y)) *
            Quaternion.Euler(2.1f*Mathf.Sin(2.48f*time+cycle), 2.7f*Mathf.Sin(6.2f*time+cycle), 0);
        PaintSwimmer(time+cycle, 0);
    }

    private void PaintSwimmer(float time, float rush)
    {
        tail.localRotation = Quaternion.Euler(0, Mathf.Sin(time*(8.9f + rush*2.1f))*27f, 0);
        if (bridgeIndex >= 0) return;
        float pulse = .5f + .5f * Mathf.Sin(time * 3.85f);
        float glow = .94f + pulse * .122f + rush * .43f + guideStrength * pulse * .22f;
        back.SetColor("_EmissionColor", backLight*glow);
        flank.SetColor("_EmissionColor", flankLight*(glow * .85f));
    }

    internal void Bind(Transform parent)
    {
        transform.SetParent(parent, true);
        // The baked ornament is one draw containing just the three red fish.
        // Clone the blue fish's mesh hierarchy only, leaving its guide, dive
        // and pointer handling on the single original SpringPuzzleFish.
        Transform island = GameObject.Find("Garden · real-time island geometry")?.transform;
        Transform school = island ? island.Find("Solid | 05 方塘｜小鱼与游纹") : null;
        if (!school || !school.TryGetComponent<MeshRenderer>(out var baked) || shoal[0].fish) return;
        redFlank = Finish("红鱼 · 朱砂", new Color(.94f,.145f,.057f), new Color(.21f,.012f,.003f));
        redBack = Finish("红鱼 · 珊瑚", new Color(1f,.33f,.13f), new Color(.28f,.047f,.009f));
        redFins = Finish("红鱼 · 绯鳍", new Color(.74f,.073f,.042f), new Color(.11f,.004f,.002f));
        for (int i = 0; i < shoal.Length; i++)
        {
            Transform fish = Instantiate(body.transform, school, false);
            fish.name = $"方塘 · 红鱼 {i+1}";
            fish.localScale = Vector3.one * (1f - i * .11f);
            foreach (var part in fish.GetComponentsInChildren<MeshRenderer>())
            {
                Material paint = part.sharedMaterial;
                if (paint == back) part.sharedMaterial = redBack;
                else if (paint == flank) part.sharedMaterial = redFlank;
                else if (paint == fins) part.sharedMaterial = redFins;
            }
            shoal[i] = (fish, fish.Find(tail.name));
        }
        baked.enabled = false;
        SwimShoal(0);
    }

    private void SwimShoal(float time)
    {
        // A slanted loop across the front of the pool leaves the blue fish's
        // orbit clear. The tangent sets the heading even on the tight turns.
        for (int i = 0; i < shoal.Length; i++)
        {
            var (fish, fin) = shoal[i];
            if (!fish) continue;
            float pace = .73f * time + i * 2.1f;
            float angle = 2.64f - 1.41f * i - .46f * time + .12f * Mathf.Sin(pace);
            float s = Mathf.Sin(angle), c = Mathf.Cos(angle);
            float beat = time * (7.4f + i * .47f) + i * 2.4f - .64f * Mathf.Sin(pace);
            float y = Surface + .008f + .008f * Mathf.Sin(angle * 3f + i);
            Vector3 center = new(4.96f + .95f*c + .23f*s, y, -.36f + .42f*c - .65f*s);
            Vector3 direction = new(.95f*s - .23f*c, 0, .42f*s + .65f*c);
            fish.SetPositionAndRotation(center, Quaternion.LookRotation(direction, Vector3.up) *
                Quaternion.Euler(0, 2.2f * Mathf.Sin(beat), 3f * Mathf.Sin(pace)));
            fin.localRotation = Quaternion.Euler(0, 27f * Mathf.Sin(beat - .62f), 0);
        }
    }

    internal bool Hit(Camera camera, Vector2 screen)
    {
        if (!camera || !isActiveAndEnabled || !camera.pixelRect.Contains(screen)) return false;
        Vector3 center = camera.WorldToScreenPoint(Target);
        if (center.z <= camera.nearClipPlane) return false;
        float pixelScale = camera.pixelHeight / (2f * camera.orthographicSize);
        float radius = Mathf.Clamp(pixelScale * .36f, 22f, 36f);
        if (((Vector2)center - screen).sqrMagnitude > radius * radius) return false;
        Ray ray = camera.ScreenPointToRay(center);
        float distance = Vector3.Dot(Target - ray.origin, ray.direction);
        return !Physics.Raycast(ray, Mathf.Max(0, distance - .085f), 1, QueryTriggerInteraction.Ignore);
    }

    internal void ShowGuide(bool visible, bool nearby) =>
        guideStrength = !visible ? 0 : nearby ? .87f : .68f;

    internal void Dive()
    {
        dived = Time.time;
        splashStarted = false;
    }

    private void Update() => Swim(Time.time - born);

    private void Swim(float time)
    {
        if (pondIndex >= 0) { SwimPond(time); return; }
        if (bridgeIndex >= 0) { SwimBridge(time); return; }
        SwimShoal(time);
        float age = Time.time - dived;
        float rush = 1 - Mathf.SmoothStep(0, 1, age / 1.28f);
        float angle = time * SwimRate;
        if (!float.IsNegativeInfinity(dived)) angle += .48f * Mathf.SmoothStep(0, 1, age / .58f);
        float z = .53f + .47f * Mathf.Sin(angle);
        float x = 3.04f + .40f * Mathf.Cos(angle) + .055f * Mathf.Sin(angle * 2f);
        float rise = .067f * Mathf.Sin(Mathf.Clamp01(age / .28f) * Mathf.PI);
        float submerge = Mathf.SmoothStep(0, 1, (age - .13f) / .24f);
        float returnUp = Mathf.SmoothStep(0, 1, (age - .63f) / .45f);
        float bob = .011f * Mathf.Sin(angle * 3f) + rise - .32f * submerge * (1 - returnUp);
        Vector3 fishPosition = new(x, Surface + .060f + bob, z);
        transform.position = fishPosition;
        Vector3 direction = new(-.4f*Mathf.Sin(angle) + .11f*Mathf.Cos(angle*2f), 0, .47f*Mathf.Cos(angle));
        float pitch = 34f * Mathf.Sin(submerge * Mathf.PI) - 18f * Mathf.Sin(returnUp * Mathf.PI);
        transform.rotation = Quaternion.LookRotation(direction, Vector3.up) * Quaternion.Euler(pitch, 0, 0);
        PaintSwimmer(time, rush);
        float pulse = .5f + .5f * Mathf.Sin(time * 3.85f);
        guideRing.enabled = guideStrength > 0;
        if (guideRing.enabled) PaintRipple(guideRing, fishPosition, .39f + .11f * pulse,
            guideStrength * (.45f + .55f * pulse));

        if (!splashStarted && age >= SplashAt && age < SplashAt + SplashDuration)
        {
            splash = fishPosition;
            splashStarted = true;
        }
        for (int i = 0; i < ripples.Length; i++)
        {
            LineRenderer ring = ripples[i];
            float progress = (age - SplashAt - .16f * i) / SplashDuration;
            ring.enabled = splashStarted && progress is >= 0 and < 1;
            if (ring.enabled) PaintRipple(ring, splash, .18f + progress * .53f, (1 - progress) * .82f);
        }
    }

    private void PaintRipple(LineRenderer ring, Vector3 center, float radius, float opacity)
    {
        rippleLook.SetFloat("_Base", opacity);
        ring.SetPropertyBlock(rippleLook);
        for (int point = 0; point < ring.positionCount; point++)
        {
            float angle = 2f * Mathf.PI * point / (ring.positionCount - 1);
            ring.SetPosition(point, new Vector3(center.x + Mathf.Cos(angle) * radius, Surface + .014f,
                center.z + Mathf.Sin(angle) * radius));
        }
    }

    private void BuildBody(Transform parent)
    {
        Vector3 head = new(0,-.007f,.254f);
        Vector3 neck = new(0,.002f,-.197f);
        var broad = new Vector3[6];
        var narrow = new Vector3[6];
        for (int i = 0; i < broad.Length; i++)
        {
            float angle = i*Mathf.PI/3f;
            broad[i] = new Vector3(.100f*Mathf.Sin(angle), .098f*Mathf.Cos(angle), .077f);
            narrow[i] = new Vector3(.075f*Mathf.Sin(angle), .073f*Mathf.Cos(angle), -.080f);
        }

        var bright = new Facets();
        var sides = new Facets();
        for (int i = 0; i < broad.Length; i++)
        {
            int next = (i + 1) % broad.Length;
            Facets face = i == 0 || i == broad.Length-1 ? bright : sides;
            face.Face(head, broad[next], broad[i]);
            face.Face(broad[i], narrow[next], narrow[i]);
            face.Face(broad[i], broad[next], narrow[next]);
            face.Face(narrow[i], narrow[next], neck);
        }
        meshes[0] = Install(parent, "肩背的亮鳞", bright, back);
        meshes[1] = Install(parent, "鱼身侧面", sides, flank);
    }

    private void BuildFins(Transform parent)
    {
        var fixedFins = new Facets();
        fixedFins.Sheet(new Vector3(0,.081f,.073f),new Vector3(0,.167f,-.047f),new Vector3(0,.044f,-.166f));
        for (int side = -1; side <= 1; side += 2)
        {
            fixedFins.Sheet(new Vector3(side*.078f,0,.096f),new Vector3(side*.168f,.010f,-.096f),
                new Vector3(side*.092f,-.048f,-.060f));
        }
        meshes[2] = Install(parent, "背鳍与胸鳍", fixedFins, fins);
        tail = new GameObject("摆尾") { layer = 2 }.transform;
        tail.SetParent(parent, false);
        tail.localPosition = new Vector3(0,.008f,-.185f);
        var darkTail = new Facets();
        var tailTips = new Facets();
        Vector3 root = new(0,.002f,.019f);
        Vector3 fork = new(.004f,.010f,-.160f);
        Vector3 upperRidge = new(.02f,.052f,-.119f), lowerRidge = new(-.02f,-.026f,-.119f);
        Vector3 upperTip = new(.059f,.099f,-.246f), lowerTip = new(-.046f,-.063f,-.233f);
        darkTail.Sheet(root,upperRidge,fork);
        darkTail.Sheet(root,fork,lowerRidge);
        tailTips.Sheet(fork,upperRidge,upperTip);
        tailTips.Sheet(fork,lowerTip,lowerRidge);
        meshes[3] = Install(tail, "分叉尾鳍", darkTail, fins);
        meshes[4] = Install(tail, "尾鳍浅边", tailTips, flank);
    }

    private void MarkEye(int side, float size, Material material, Vector3 point)
    {
        GameObject mark = new("眼睛") { layer = 2 };
        mark.transform.SetParent(body.transform, false);
        mark.transform.localPosition = new Vector3(point.x*side,point.y,point.z);
        mark.transform.localRotation = Quaternion.LookRotation(pondIndex >= 0
            ? new Vector3(.68f*side, .12f, .34f) : new Vector3(side, 0, .4893f));
        mark.transform.localScale = Vector3.one * size;
        if (meshes[5] == null)
        {
            var face = new Facets();
            Vector3[] corners = { new(-.5f,0,0),new(-.26f,.43f,0),new(.26f,.43f,0),new(.5f,0,0),
                new(.26f,-.43f,0),new(-.26f,-.43f,0) };
            for (int i = 0; i < corners.Length; i++) face.Sheet(Vector3.zero, corners[i], corners[(i+1)%corners.Length]);
            meshes[5] = face.Mesh("六边形眼纹");
        }
        mark.AddComponent<MeshFilter>().sharedMesh = meshes[5];
        Draw(mark, material);
    }

    private LineRenderer BuildRipple(string label, float width)
    {
        var ring = new GameObject(label) { layer = 4 };
        ring.transform.SetParent(transform, false);
        LineRenderer line = ring.AddComponent<LineRenderer>();
        line.positionCount = 26;
        line.useWorldSpace = true;
        line.sharedMaterial = rippleInk;
        line.widthMultiplier = width;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;
        return line;
    }

    private static Material Finish(string name, Color baseColor, Color emission)
    {
        var material = new Material(Shader.Find("Standard")) { name = name, color = baseColor };
        material.SetFloat("_Glossiness", .32f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        return material;
    }

    private Mesh Install(Transform parent, string name, Facets shape, Material material)
    {
        var mesh = shape.Mesh(name);
        var piece = new GameObject(name) { layer = 2 };
        piece.transform.SetParent(parent, false);
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        Draw(piece, material);
        return mesh;
    }

    private void Draw(GameObject piece, Material material)
    {
        // Keep the spring shoal off its planar mirror. The poetry pond uses
        // the regular fish layer so its reflections match the gallery scene.
        if (pondIndex < 0) piece.layer = 4;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void OnDestroy()
    {
        foreach (var member in shoal) if (member.fish) Destroy(member.fish.gameObject);
        if (redFlank) Destroy(redFlank);
        if (redBack) Destroy(redBack);
        if (redFins) Destroy(redFins);
        foreach (Mesh mesh in meshes) if (mesh) Destroy(mesh);
        Destroy(flank);
        Destroy(back);
        Destroy(fins);
        Destroy(eye);
        Destroy(shine);
        if (rippleInk) Destroy(rippleInk);
    }

    private sealed class Facets
    {
        private readonly System.Collections.Generic.List<Vector3> vertices = new();
        internal void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        internal void Sheet(Vector3 a, Vector3 b, Vector3 c)
        {
            Face(a,b,c);
            Face(a,c,b);
        }

        internal Mesh Mesh(string label)
        {
            Mesh mesh = new() { name = label };
            mesh.SetVertices(vertices);
            int[] faces = new int[vertices.Count];
            for (int i = 0; i < faces.Length; i++) faces[i] = i;
            mesh.SetTriangles(faces, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
