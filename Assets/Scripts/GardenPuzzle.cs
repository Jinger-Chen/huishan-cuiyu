using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(10)]
public sealed partial class GardenPuzzle : MonoBehaviour
{
    [Serializable] public sealed class Stop
    {
        public string label;
        public Vector3 position;
    }

    [Serializable] public sealed class Path
    {
        public int from, to;
        public Vector3[] bends = Array.Empty<Vector3>();
        public bool locked, onMechanism;
        // Nonzero only when two consecutive points are in separate chambers.
        [NonSerialized] public int portalSegment;
        public int gate;
    }

    [Serializable] public sealed class Question
    {
        public string line;
        public string[] answers;
        public int correct;
    }

    public ChickenWalk chicken;
    public TurningGardenBridge bridge;
    public GardenStonework stonework;
    public Stop[] stops;
    public Path[] paths;
    public Question[] questions;
    public int station, stamp, exit;
    public int observation = -1;
    public string nameLine, instruction, afterSolve, inscription;
    public int sealMask, requiredSeals;

    private const string BookKey = "huishan.water-stages.book.v1";
    private const int CalligrapherStory = 1 << 22;
    private const int PreviousWaterFishStory = 1 << 24;
    private const int WaterFrontStairsStory = 1 << 25;
    private const int WaterFishStarStory = 1 << 26;
    private const int WaterCoupletStory = 1 << 27;
    private const int ZhiyuCrossingStory = 1 << 28;
    private const int ZhiyuFishMemoryStory = 1 << 29;
    private const int FishPlaqueStory = 1 << 30;
    private const int PoetryBlankStory = unchecked((int)(1u << 31));
    private const int CaveBlankStory = 1 << 23;
    private static bool waterFishTriggered;
    private static bool freshPreview;
    // A regular launch starts a new session without erasing the existing book.
    private static bool sessionOnly;
    private static int collected, currentChapter, Progress, Poems, activeChapter, keeperVisits, waterMemories;
    private static int legacyDeskSeals; // Preserve older saves without using seal placement in the cave.
    private static bool started;
    private static string auditDirectory;
    private int at;
    private bool solved, stamped, moving, finished, verify, observed, keeperSpoken;
    private float exitSince = -1;
    private Coroutine travel;
    private AudioSource audioSource;
    private AudioClip[] chimes;
    private Camera View => chicken.view;
    private GardenOrbit viewRig;
    private int Chapter => chicken.garden;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ReadBook()
    {
        started = false;
        collected = currentChapter = Progress = Poems = legacyDeskSeals = activeChapter = keeperVisits = waterMemories = 0;
        waterFishTriggered = waterFishStarCollected = waterCoupletSolved = fishPlaqueSolved = poetryBlankSolved = caveBlankSolved = zhiyuCrossingOpened = bridgeFishMemory = false;
        string[] args = Environment.GetCommandLineArgs();
        freshPreview = Array.IndexOf(args, "-garden-fresh-preview") >= 0;
        int index = Array.IndexOf(args, "-garden-audit");
        auditDirectory = index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        sessionOnly = freshPreview || auditDirectory != null || Array.IndexOf(args, "-garden-resume") < 0;
        if ((auditDirectory != null || freshPreview) &&
            Array.IndexOf(args, "-garden-record-from-bridge") >= 0)
        {
            collected = 1;
            currentChapter = activeChapter = 1;
            keeperVisits = 1;
            waterCoupletSolved = true;
        }
        if (auditDirectory != null && Array.IndexOf(args, "-garden-audit-poetry") >= 0 ||
            freshPreview && Array.IndexOf(args, "-garden-preview-poetry") >= 0)
        {
            collected = 3;
            Progress = 3;
            currentChapter = activeChapter = 2;
            keeperVisits = 3;
            waterCoupletSolved = fishPlaqueSolved = true;
        }
        if (auditDirectory != null && Array.IndexOf(args, "-garden-audit-cave") >= 0 ||
            freshPreview && Array.IndexOf(args, "-garden-preview-cave") >= 0)
        {
            collected = 3;
            Progress = 5;
            Poems = 3;
            currentChapter = activeChapter = 3;
            keeperVisits = 7;
            waterMemories = 3;
            waterCoupletSolved = fishPlaqueSolved = poetryBlankSolved = true;
            if (Array.IndexOf(args, "-garden-cave-revisit") >= 0)
            {
                collected |= 4;
                Progress |= 8;
                keeperVisits = 15;
                legacyDeskSeals = 7;
                caveBlankSolved = true;
            }
        }
        if (auditDirectory != null && Array.IndexOf(args, "-garden-island-revisit") >= 0)
        {
            currentChapter = 3; activeChapter = 1;
            collected = legacyDeskSeals = 7;
            Poems = 3; Progress = keeperVisits = 15;
            waterCoupletSolved = fishPlaqueSolved = poetryBlankSolved = caveBlankSolved = zhiyuCrossingOpened = bridgeFishMemory = true;
        }
        if (sessionOnly || !PlayerPrefs.HasKey(BookKey))
        {
            ReadRiceGrains(false);
            return;
        }
        ReadRiceGrains(true);
        int saved = PlayerPrefs.GetInt(BookKey);
        collected = saved & 7;
        currentChapter = (saved >> 3) & 3;
        Progress = (saved >> 5) & 15;
        Poems = (saved >> 9) & 3;
        legacyDeskSeals = ((saved >> 11) & 7) & collected;
        activeChapter = Mathf.Min((saved >> 14) & 3, currentChapter);
        keeperVisits = (saved >> 16) & 15;
        if ((saved & CalligrapherStory) == 0) keeperVisits &= ~(1 << 3);
        waterMemories = (saved >> 20) & 3;
        waterFishTriggered = (saved & WaterFrontStairsStory) != 0;
        waterFishStarCollected = (saved & WaterFishStarStory) != 0;
        waterCoupletSolved = (saved & WaterCoupletStory) != 0;
        fishPlaqueSolved = (saved & FishPlaqueStory) != 0 || (collected & 2) != 0;
        poetryBlankSolved = (saved & PoetryBlankStory) != 0 || Poems != 0;
        caveBlankSolved = (saved & CaveBlankStory) != 0 || (keeperVisits & 8) != 0;
        zhiyuCrossingOpened = (saved & ZhiyuCrossingStory) != 0;
        // An existing fish seal is sufficient evidence of a prior crossing in older saves.
        bridgeFishMemory = (saved & ZhiyuFishMemoryStory) != 0 || (collected & 2) != 0;
    }

    private static void SaveBook()
    {
        if (sessionOnly) return;
        int saved = collected | (currentChapter << 3) | (Progress << 5) |
            (Poems << 9) | (legacyDeskSeals << 11) | (activeChapter << 14) |
            (keeperVisits << 16) | (waterMemories << 20) | CalligrapherStory |
            ((Progress & 1) != 0 ? PreviousWaterFishStory : 0) |
            (waterFishTriggered ? WaterFrontStairsStory : 0) |
            (waterFishStarCollected ? WaterFishStarStory : 0) |
            (waterCoupletSolved ? WaterCoupletStory : 0) |
            (zhiyuCrossingOpened ? ZhiyuCrossingStory : 0) |
            (bridgeFishMemory ? ZhiyuFishMemoryStory : 0) |
            (fishPlaqueSolved ? FishPlaqueStory : 0) |
            (poetryBlankSolved ? PoetryBlankStory : 0) |
            (caveBlankSolved ? CaveBlankStory : 0);
        PlayerPrefs.SetInt(BookKey, saved);
        PlayerPrefs.Save();
    }

    private void Start()
    {
        if (!started && !Application.isEditor && Chapter == 0 && activeChapter != 0)
        {
            started = true;
            SceneManager.LoadScene(activeChapter);
            enabled = false;
            return;
        }
        started = true;
        activeChapter = Chapter;
        currentChapter = Mathf.Max(currentChapter, Chapter);
        SaveBook();
        verify = auditDirectory != null;
        GardenMusic.Enter(verify, freshPreview, quietCave: Chapter == 3);
        keeperSpoken = (keeperVisits & (1 << Chapter)) != 0;
        nameLine = BookChapters[Chapter];

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        PrepareHarp();
        chimes = new[] { Chime(392), Chime(523.25f), Chime(659.25f) };
        viewRig = View.GetComponent<GardenOrbit>();
        if (viewRig) viewRig.ShowDistantIslands(Chapter);
        if (viewRig) viewRig.ShowFragments(Chapter);
        switch (Chapter)
        {
            case 0: SplitWaterIsland(); ConfigureWater(); break;
            case 1: ConfigureFish(); break;
            case 2: ConfigurePoetry(); break;
            case 3: ConfigureCave(); break;
        }
        var keeper = GameObject.Find(KeeperModels[Chapter]);
        if (keeper && Chapter != 1) PaperMoteHalo.Attach(keeper.transform);
        if (HasKeeperDialogue) ConfigureKeeperDialogue();
        if (Chapter == 0)
        {
            BuildWaterRockSpring();
            OpenWaterPond();
            UpdateWaterRoutes();
        }
        else BuildIslandStages();
        ResetWalk();
        BuildChapterRiceGrains();
        BuildExitLight();
        chicken.PlaceOnRoute(stops[0].position, Vector3.zero, 1);
        if (Chapter == 0 && !solved) StartCoroutine(FirstSpringSound());
        string[] args = Environment.GetCommandLineArgs();
        if (Chapter == 0 && (verify || freshPreview) && Array.IndexOf(args, "-garden-preview-couplet") >= 0)
            StartCoroutine(PreviewWaterCouplet(auditDirectory));
        else if (verify)
            StartCoroutine(Array.IndexOf(args, "-guardian-render") >= 0
                ? CaptureGuardianPortraits(auditDirectory)
                : Array.IndexOf(args, "-garden-record-chapters") >= 0
                    ? RecordChapter(auditDirectory) : CheckGame(auditDirectory));
    }

    private void OnDestroy()
    {
        DisposeRiceLens();
        DisposeRouteSounds();
        if (caveFade) Destroy(caveFade);
        if (caveBeamMaterial) Destroy(caveBeamMaterial);
        if (cavePorcelainStone) Destroy(cavePorcelainStone);
        if (caveStairShardMaterial) Destroy(caveStairShardMaterial);
        if (caveStairMoteMaterial) Destroy(caveStairMoteMaterial);
        if (exitLight) Destroy(exitLight);
        if (cueMaterial) Destroy(cueMaterial);
        if (filmCursor) Destroy(filmCursor);
        if (dotMaterial) Destroy(dotMaterial);
        if (dotMesh) Destroy(dotMesh);
        if (stonePuzzleMaterial) Destroy(stonePuzzleMaterial);
        if (cloudSurface) Destroy(cloudSurface);
        if (waterRockSpringMaterial) Destroy(waterRockSpringMaterial);
        foreach (Material mat in arrivalMaterials) Destroy(mat);
        foreach (Mesh mesh in mechanismMeshes) Destroy(mesh);
        if (chimes == null) return;
        foreach (AudioClip chime in chimes) Destroy(chime);
    }

    private void Update()
    {
        if (ShowingRice)
        {
            TickRicePickup();
            return;
        }
        if (viewRig) viewRig.reading = GardenUiOpen && !keeperDialogueOpen;
        if (!verify && Input.GetKeyDown(KeyCode.R) && !GardenUiOpen)
        {
            SceneManager.LoadScene(Chapter);
            return;
        }
        if (!verify && !GardenUiOpen && !finished)
        {
            for (int i = 0; i <= currentChapter; i++)
            {
                if (!Input.GetKeyDown(KeyCode.Alpha1 + i) || Chapter == i) continue;
                SceneManager.LoadScene(i);
                return;
            }
        }
        if (Chapter == 1 && viewRig.FishEyeActive)
        {
            if (GardenUiOpen || Time.unscaledTime >= fishReturnTime ||
                !verify && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
                ReturnToBank();
            return;
        }
        TickExitLight();
        UpdateCues();
        TickRiceGrains();
        if (ShowingRice) return;
        if (Chapter == 0) TickWaterGaps();
        switch (Chapter)
        {
            case 1: FishTick(); break;
            case 2: PoetryTick(); break;
            case 3: TickCaveSun(); break;
        }

        if (HasKeeperDialogue) KeeperTick();
        if (verify || GardenUiOpen) return;
        if (CanLeave)
        {
            if (exitSince < 0) exitSince = Time.unscaledTime;
            if (Time.unscaledTime > exitSince + (Chapter is 0 or 1 or 2 ? WaterCaveFadeSeconds : .54f)) Continue();
            return;
        }
        exitSince = -1;
        if (moving || finished || pointerCaptured || growingIsland || unveilingWater || waterFishDiving) return;
        Vector2 direction = Vector2.zero;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) direction.y = 1;
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) direction.y = -1;
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) direction.x = -1;
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) direction.x = 1;
        if (direction == Vector2.zero) return;
        int destination = StopInDirection(direction);
        if (destination >= 0) GoTo(destination);
        else Blocked();
    }

    private bool Passable(Path path)
    {
        if (Chapter == 0 && path.gate >= 10) return WaterAllowsPath(path);
        if (Chapter == 1) return BridgeAllowsPath(path);
        if (Chapter == 2 && !PoemAllowsPath(path)) return false;
        if (Chapter == 3 && !CaveAllowsPath(path)) return false;
        if (path.gate == 2) return stamped;
        if (path.gate == 3) return stamped && solved && (!bridge || bridge.Ready);
        return !path.locked || (solved && (!bridge || bridge.Ready) && (!stonework || stonework.Ready));
    }

    private static int OtherEnd(Path path, int origin) =>
        path.from == origin ? path.to : path.to == origin ? path.from : -1;

    private bool GoTo(int destination)
    {
        if (growingIsland || finished || !moving && destination == at) return false;
        WalkPlan route = PlanWalk(new WalkSpot(destination));
        if (route == null) { Blocked(); return false; }
        return BeginWalk(route);
    }

    private void ArriveAt(int stop)
    {
        at = stop;
        switch (Chapter)
        {
            case 0: WaterArrival(stop); break;
            case 1: FishArrival(stop); break;
            case 2: PoetryArrival(stop); break;
            case 3: CaveArrival(stop); break;
        }
    }

    private void Collect()
    {
        if (stamped) return;
        stamped = true;
        if ((collected & sealMask) != 0) return;
        collected |= sealMask;
        PlayChime(2);
        SaveBook();
    }

    private void CompleteKeeperDialogue()
    {
        keeperSpoken = true;
        keeperVisits |= 1 << Chapter;
        if (Chapter == 0)
        {
            if (waterCoupletSolved && solved)
            {
                Collect();
                ShowWaterRearView();
                viewRig.EaseIntoView(.96f);
            }
            else ShowWaterInvestigationView();
            UpdateWaterRoutes();
            if (!unveilingWater) WaterCaveNextDot().Pulse();
            ShowRouteFeedback(WaterHint(), 3.5f);
        }
        if (Chapter == 1)
        {
            keeperLight.Visible(false);
            UpdateFishRoutes();
            ShowRouteFeedback("知魚題額已補好。循白點到主橋斷口下水。", 3.5f);
        }
        if (Chapter == 2)
        {
            keeperLight.Visible(false);
            AwardPoetryPages();
        }
        if (Chapter == 3)
        {
            keeperLight.Visible(false);
            UpdateCaveLightMarks();
            ShowRouteFeedback(CaveHint(), 4.2f);
        }
        SaveBook();
    }

    private bool CanLeave => !finished && !moving && (at == exit || InPoetryCave) && (Chapter == 3 ||
        stamped && (!HasKeeperDialogue || keeperSpoken) &&
        (Chapter != 0 || waterCoupletSolved && waterCaveTraversed) &&
        (Chapter != 1 || EastStepsReady) && (Chapter == 2 ? PoetryExitOpen : solved) && (collected & requiredSeals) == requiredSeals);

    private void Continue()
    {
        if (!CanLeave) return;
        if (Chapter == 3)
        {
            finished = true;
            return;
        }
        currentChapter = Mathf.Max(currentChapter, Chapter + 1);
        activeChapter = Chapter + 1;
        SaveBook();
        SceneManager.LoadScene(Chapter + 1);
    }

    private void RestartBook()
    {
        collected = currentChapter = Progress = Poems = legacyDeskSeals = activeChapter = keeperVisits = waterMemories = 0;
        waterFishTriggered = waterFishStarCollected = waterCoupletSolved = fishPlaqueSolved = poetryBlankSolved = caveBlankSolved = zhiyuCrossingOpened = bridgeFishMemory = false;
        ResetRiceGrains();
        SaveBook();
        SceneManager.LoadScene(0);
    }

    private string CurrentHint() => Chapter switch
    {
        0 => WaterHint(), 1 => FishHint(), 2 => PoetryHint(), _ => CaveHint()
    };

    private void Blocked()
    {
        switch (Chapter)
        {
            case 0: WaterBlocked(); break;
            case 1: FishBlocked(); break;
            case 2: PoetryBlocked(); break;
            case 3: CaveBlocked(); break;
        }
    }

    private bool ReportBlockedPointer(Vector2 screen)
    {
        if (walkRails == null || finished) return false;
        if ((Chapter != 0 ? islandStage == 3 : visibleWater == WaterLayer.Falls) && NearPointer(screen, stops[exit].position, .41f))
        {
            Blocked();
            return true;
        }
        foreach (WalkRail rail in walkRails)
        {
            if (Passable(rail.path)) continue;
            if (Chapter == 2 && !PoemAllowsPath(rail.path) || Chapter == 3 && !CaveAllowsPath(rail.path) ||
                Chapter == 1 && rail.path.gate == FishEastGate && !EastStepsReady) continue;
            if (Chapter == 0 && (visibleWater == WaterLayer.Pond ||
                rail.path.gate == WaterRearExitGate && visibleWater != WaterLayer.Falls ||
                rail.path.gate == WaterTerraceGate && !PavilionReady)) continue;
            for (int i = 1; i < rail.points.Count; i++)
            {
                Vector2 a = View.WorldToScreenPoint(rail.points[i - 1]);
                Vector2 b = View.WorldToScreenPoint(rail.points[i]);
                Vector2 segment = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(screen - a, segment) / Mathf.Max(1, segment.sqrMagnitude));
                if ((screen - (a + segment * t)).sqrMagnitude > Mathf.Pow(25f * View.pixelHeight / 900f, 2)) continue;
                Blocked();
                return true;
            }
        }
        return false;
    }

    private bool pointerCaptured;

    private bool HandleGardenPointer(Vector2 screen, int phase)
    {
        if (viewRig.FishEyeActive || finished || phase != 0 && !pointerCaptured) return false;
        if (phase == 0 && (moving || growingIsland)) return false;
        bool used = KeeperCapturing ? KeeperPointer(screen, phase) : LevelPointer(screen, phase);
        if (HasKeeperDialogue && !used && phase == 0) used = KeeperPointer(screen, phase);
        if (phase == 0) pointerCaptured = used;
        else if (phase >= 2) pointerCaptured = false;
        return used;
    }

    private bool LevelPointer(Vector2 screen, int phase) =>
        RiceGrainPointer(screen, phase) || (Chapter switch
        {
            0 => RouteDotPointer(screen, phase) || WaterPointer(screen, phase),
            1 => RouteDotPointer(screen, phase) || FishPointer(screen, phase),
            2 => RouteDotPointer(screen, phase) || PoetryPointer(screen, phase),
            _ => RouteDotPointer(screen, phase) || CavePointer(screen, phase)
        });

    private bool NearPointer(Vector2 screen, Vector3 world, float metreRadius)
    {
        Vector3 p = View.WorldToScreenPoint(world);
        float radius = Mathf.Max(14 * View.pixelHeight / 900f, metreRadius * View.pixelHeight / (2 * View.orthographicSize));
        return p.z > 0 && (screen - (Vector2)p).sqrMagnitude <= radius * radius;
    }

    private bool AtReach(Vector3 point, float distance) =>
        (chicken.transform.position - point).sqrMagnitude <= distance * distance;

    private static AudioClip Chime(float frequency)
    {
        const int sampleRate = 24000;
        var samples = new float[sampleRate / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)sampleRate;
            float phase = 2 * Mathf.PI * frequency * t;
            samples[i] = Mathf.Min(1, t * 230) * Mathf.Exp(-t * 9) *
                (.8f * Mathf.Sin(phase) + .2f * Mathf.Sin(phase * 2.43f));
        }
        AudioClip clip = AudioClip.Create("击石", samples.Length, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void PlayChime(int tone)
    {
        if (audioSource && chimes != null) audioSource.PlayOneShot(chimes[tone], .24f);
    }

    private static IEnumerator SaveImage(string directory, string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory, name + ".png"));
        yield return new WaitForSecondsRealtime(.22f);
    }

    private void Fail(string cause)
    {
        Debug.LogError($"Garden audit {Chapter + 5}: {cause}");
        Application.Quit(1);
    }
}
