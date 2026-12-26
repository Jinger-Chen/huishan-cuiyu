using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const string KeeperTitle = "守境人";
    private static readonly string[] KeeperModels =
    {
        $"Solid | 05 {KeeperTitle} · 纸行客",
        $"Solid | 06 {KeeperTitle} · 纸行客",
        $"Solid | 07 {KeeperTitle} · 纸行客",
        $"Solid | 08 {KeeperTitle} · 纸行客"
    };
    private static readonly (string Question, string[] Replies)[] WaterKeeperTopics =
    {
        ("水乐幻境為甚麼叫「水樂」？", new[]
        {
            "舊文裡記過錢塘水樂洞。泉水流過空巖，「皆自然宮商」，像是山石自己奏起了樂。",
            "這座亭子的題詠也引過這句話。你在池邊聽見水落，繞到背坡又聽見回響。同一股泉，換個地方，聲音就不同。"
        }),
        ("詩裡的「第二泉」在哪裡？", new[]
        {
            "在無錫惠山。從前有人帶了小龍團茶，特地用那裡的泉水來煮。",
            "詩裡說：「獨攜天上小團月，來試人間第二泉。」小團月，說的就是那團圓圓的茶。"
        }),
        ("楹聯缺的字怎麼找？", new[]
        {
            WaterCoupletHint
        })
    };

    private static readonly (string Question, string[] Replies)[] FishKeeperTopics =
    {
        ("濠梁上，人們怎麼談起魚樂？", new[]
        {
            "兩人在濠水橋上散步。一人見魚游得從容，便說牠們快樂；另一人反問：「子非魚，安知魚之樂？」",
            "那人也反問：你又不是我，怎知我不懂魚的快樂？說到最後，他答：「我知之濠上也。」"
        }),
        ("這裡就是當年的濠梁嗎？", new[]
        {
            "濠梁是濠水上的橋。〈秋水〉裡那段問答便發生在那裡。眼前這座橋的原型在頤和園的諧趣園。",
            "那座園子原叫惠山園，仿無錫寄暢園而建。石坊上的題額，借的就是那段橋上的問答。"
        }),
        ("前面的主橋怎麼過？", new[]
        {
            "主橋有一節石板沉進水裡了。到斷口隨小魚游一趟，切身體會小魚的樂趣，看看水下的橋腳。",
            "補好橋額「知□」後再回橋上按白玉扣。等橋面接齊，走到東岸的魚紋旁，就能收下魚趣籤。"
        })
    };

    private static readonly (string Question, string[] Replies)[] PoetryKeeperTopics =
    {
        ("這裡為何叫「尋詩徑」？", new[]
        {
            "曲徑沿山折上，竹影、方塘與石欄皆可入詩。乾隆〈尋詩徑〉詩說：「自然成迥句，底用錦為囊。」",
            "不必刻意去囊中覓句，只要沿階駐足，眼前所見便成詩意。"
        }),
        ("碑詩「春水漾方□」缺的字從哪兒找？", new[]
        {
            "站在山腰的透景石前或方塘觀景點回望山下，可見一面四角齊整的水池。",
            "春水微漾其中，四圍如畫框般規整，正是那個「方□」字。"
        }),
        ("怎麼把詩頁收進遊園冊？", new[]
        {
            "沿水紋去望過方塘，或乘祥雲上到詩亭前，再回到案前把碑詩補全，詩頁便會收入冊中。"
        })
    };

    private static readonly (string Question, string[] Replies)[] CaveKeeperTopics =
    {
        ("涵光洞為甚麼叫「涵光」？", new[]
        {
            "山石外實內虛，洞頂留有一方天窗。天光照進幽深的石洞，像把清光含蓄在石壁裡。",
            "乾隆〈題惠山園八景 · 涵光洞〉曾詠：「窈窕神仙府，青削萬芙蓉。光涵千舍利，雲林秀以重。」"
        }),
        ("洞口的光束怎麼照亮石階？", new[]
        {
            "按住天窗垂落的窄光束，朝石壁後的洞道方向輕輕拖動。",
            "只有天光落在對的角度，隱沒在陰影裡的石階才會慢慢顯形。"
        }),
        ("旁邊那座樓閣是甚麼地方？", new[]
        {
            "那是矚新樓，原名就雲樓，依山勢建在涵光洞旁的岩肩上，也是惠山八景之一。"
        })
    };

    private readonly struct KeeperRiddle
    {
        internal readonly string Header;
        internal readonly string Prompt;
        internal readonly string Prefix;
        internal readonly string Suffix;
        internal readonly string Answer;
        internal readonly string[] Options;
        internal readonly string SolvedReply;
        internal readonly string WrongReply;
        internal readonly string ExploreLabel;

        internal KeeperRiddle(string header, string prompt, string prefix, string suffix,
            string answer, string[] options, string solvedReply, string wrongReply, string exploreLabel)
        {
            Header = header;
            Prompt = prompt;
            Prefix = prefix;
            Suffix = suffix;
            Answer = answer;
            Options = options;
            SolvedReply = solvedReply;
            WrongReply = wrongReply;
            ExploreLabel = exploreLabel;
        }
    }

    private static readonly KeeperRiddle FishRiddle = new(
        "守境人 · 橋額",
        "請你去水邊隨小魚游一趟，切身體會小魚的樂趣；想一想當年莊子和惠子在濠梁爭論的是水裡的誰？",
        "知", "", "魚", new[] { "月", "魚", "泉" },
        "正是「知魚」。莊子答「我知之濠上也」，如今你也去水中體會這份濠梁之樂吧。",
        "這字不合，想一想當年莊子和惠子爭論的是水裡的誰。",
        "先去隨魚游 →");

    private static readonly KeeperRiddle PoetryRiddle = new(
        "守境人 · 碑詩",
        "透過山腰的透景石孔回望山下，水池四角齊整、春水微漾，試著補全這句碑詩。",
        "春水漾方", "", "塘", new[] { "台", "塘", "山" },
        "正是「春水漾方塘」。方塘水影與山中詩意已合，這便為你收錄詩頁。",
        "這字不合，再想想山下方正微漾的水面。",
        "← 暫先回望方塘");

    private static readonly KeeperRiddle CaveRiddle = new(
        "守境人 · 洞詩",
        "洞頂天窗垂落一線清照，使萬千微塵生輝。試著補全乾隆〈涵光洞〉詩句，再去拖動光束照亮石階。",
        "", "涵千舍利", "光", new[] { "月", "光", "雲" },
        "正是「光涵千舍利」。現在按住洞口的光束朝石壁後拖動，讓天光照亮石階吧。",
        "這字不合，想想洞名「涵光」與天窗垂落的是甚麼。",
        "← 暫先試拖光束");

    private Renderer keeperModel;
    private Vector3 keeperPivot, keeperRestPosition;
    private Quaternion keeperRestRotation;
    private LightCue keeperLight;
    private Vector2 keeperPointerDown;
    private bool keeperDialogueOpen, keeperKeyHeld, keeperVisitRequested;
    private bool waterKeeperOpenedOnArrival, fishKeeperOpenedOnArrival, poetryKeeperOpenedOnArrival, caveKeeperOpenedOnArrival;
    private bool KeeperCapturing { get; set; }
    private string[] keeperLines;
    private int keeperLine;
    private int keeperTopicChoice;
    private bool keeperUsingKeys, fishKeeperHeardTopic;
    private static bool fishPlaqueSolved, poetryBlankSolved, caveBlankSolved;
    private bool fishSwimUnlocked;
    private enum RiddlePage { None, Choose, Solved }
    private RiddlePage riddlePage;
    private int riddleChoice;
    private bool riddleWrong, riddleUsingKeys;
    private string riddleGlyph = string.Empty;
    private GUIStyle riddleEntryStyle;
    private const string RiddleField = "KeeperRiddleGlyph";
    private bool HasKeeperDialogue => true;
    private (string Question, string[] Replies)[] KeeperTopics => Chapter switch
    {
        0 => WaterKeeperTopics,
        1 => FishKeeperTopics,
        2 => PoetryKeeperTopics,
        _ => CaveKeeperTopics
    };
    private bool KeeperTopicMenuOpen => keeperLines == null;
    private int KeeperStop => Chapter switch
    {
        1 => observation,
        3 => station,
        _ => stamp
    };
    private bool ChapterRiddleSolved => Chapter switch
    {
        0 => waterCoupletSolved,
        1 => fishPlaqueSolved,
        2 => poetryBlankSolved,
        _ => caveBlankSolved
    };
    private KeeperRiddle CurrentRiddle => Chapter switch
    {
        1 => FishRiddle,
        2 => PoetryRiddle,
        _ => CaveRiddle
    };

    private void ConfigureKeeperDialogue()
    {
        GameObject actor = GameObject.Find(KeeperModels[Chapter]);
        if (actor && actor.TryGetComponent(out keeperModel))
        {
            keeperPivot = actor.transform.position;
            keeperRestPosition = actor.transform.position;
            keeperRestRotation = actor.transform.rotation;
        }
        else
        {
            keeperPivot = stops[KeeperStop].position + Vector3.forward * .65f;
        }

        keeperLight = AddStopDot(KeeperStop, Chapter == 1 ? FishLight : new Color(1f, .91f, .72f), .36f);
        keeperLight.Visible(!keeperSpoken && Chapter == 1);
    }

    private void KeeperTick()
    {
        if (verify || moving || finished || bookOpen || keeperDialogueOpen) return;
        if (at != KeeperStop)
        {
            keeperVisitRequested = false;
            waterKeeperOpenedOnArrival = false;
            fishKeeperOpenedOnArrival = false;
            poetryKeeperOpenedOnArrival = false;
            caveKeeperOpenedOnArrival = false;
            return;
        }
        if (!keeperVisitRequested)
        {
            if (Chapter == 0 && (waterKeeperOpenedOnArrival || waterCoupletSolved)) return;
            if (Chapter == 1 && (fishKeeperOpenedOnArrival || keeperSpoken)) return;
            if (Chapter == 2 && (islandStage < 3 || growingIsland || poetryKeeperOpenedOnArrival || keeperSpoken)) return;
            if (Chapter == 3 && (islandStage < 3 || growingIsland || caveKeeperOpenedOnArrival || keeperSpoken)) return;
        }
        keeperVisitRequested = false;
        BeginKeeperDialogue();
    }

    private bool KeeperPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            if (keeperDialogueOpen || !KeeperHit(screen))
                return false;
            keeperPointerDown = screen;
            KeeperCapturing = true;
            return true;
        }
        if (!KeeperCapturing) return false;
        if (phase < 2) return true;

        KeeperCapturing = false;
        float drift = View.pixelHeight * .024f;
        if (phase != 2 || (screen - keeperPointerDown).sqrMagnitude > drift * drift || !KeeperHit(screen))
            return true;

        if (at == KeeperStop)
            BeginKeeperDialogue();
        else if (GoTo(KeeperStop))
            keeperVisitRequested = true;
        else
            keeperLight.Pulse();
        return true;
    }

    private bool KeeperHit(Vector2 screen)
    {
        if (Chapter == 0 && (!PavilionReady || unveilingWater)) return false;
        if (Chapter >= 2 && (islandStage < 3 || growingIsland)) return false;
        if (!View.pixelRect.Contains(screen)) return false;
        // The returning ribbon encloses empty space above the path. Use a
        // body-sized target for conversation so a tap there can still move.
        float height = keeperModel ? keeperModel.bounds.size.y : 1.1f;
        Bounds bounds = new Bounds(keeperPivot + Vector3.up * (.5f * height),
            new Vector3(.48f, 1, .48f) * height);
        bounds.Expand(.12f);
        Ray ray = View.ScreenPointToRay(screen);
        return bounds.IntersectRay(ray, out float distance) &&
            !Physics.Raycast(ray, Mathf.Max(0, distance - .03f), 1, QueryTriggerInteraction.Ignore);
    }

    private bool BeginKeeperDialogue()
    {
        if (Chapter == 0 && (!PavilionReady || unveilingWater)) return false;
        if (Chapter >= 2 && (islandStage < 3 || growingIsland)) return false;
        if (!HasKeeperDialogue || moving || at != KeeperStop || keeperDialogueOpen || bookOpen || finished)
            return false;
        keeperLines = null;
        fishKeeperHeardTopic = false;
        keeperTopicChoice = 0;
        keeperUsingKeys = false;
        keeperLine = 0;
        keeperKeyHeld = false;
        keeperDialogueOpen = true;
        riddlePage = RiddlePage.None;
        riddleWrong = riddleUsingKeys = false;
        riddleChoice = 0;
        riddleGlyph = string.Empty;
        if (Chapter == 0) waterKeeperOpenedOnArrival = true;
        else if (Chapter == 1) fishKeeperOpenedOnArrival = true;
        else if (Chapter == 2) poetryKeeperOpenedOnArrival = true;
        else caveKeeperOpenedOnArrival = true;
        keeperLight.Visible(false);
        Vector3 feet = chicken.transform.position - Vector3.up * .025f;
        // Give the two silhouettes room on the bridge without moving the player's stop.
        Vector3 standingKeeper = Chapter == 1 ? keeperPivot + Vector3.left * .56f : keeperPivot;
        Vector3 towardKeeper = Vector3.ProjectOnPlane(standingKeeper - feet, Vector3.up);
        chicken.PlaceOnRoute(feet, towardKeeper, 1);
        if (keeperModel && towardKeeper.sqrMagnitude > .001f)
        {
            // The shared model faces local -Z.
            keeperModel.transform.SetPositionAndRotation(standingKeeper, Quaternion.LookRotation(towardKeeper, Vector3.up));
        }
        if (viewRig) FrameKeeperDialogue(feet, standingKeeper, towardKeeper.magnitude);
        return true;
    }

    private void FrameKeeperDialogue(Vector3 feet, Vector3 keeper, float separation)
    {
        Vector3 focus = Vector3.Lerp(feet + Vector3.up * .4f, keeper + Vector3.up * .65f, .5f);
        (Vector3 shift, float yaw, float pitch, bool useOverview) = Chapter switch
        {
            0 => (new Vector3(-1.11f, .18f, .46f), 64f, 0f, true),
            1 => (new Vector3(-.81f, .18f, -.89f), -15f, -16f, false),
            2 => (new Vector3(-.65f, .18f, .70f), 94f, 4f, true),
            _ => (new Vector3(-.92f, .24f, -.06f), 32f, -4f, true)
        };
        float size = Chapter switch
        {
            2 => Mathf.Max(2.35f, separation * 1.15f),
            3 => Mathf.Max(2.45f, separation * 1.05f),
            _ => Mathf.Max(2.30f, separation * 1.10f)
        };
        viewRig.SetKeeperView(focus + shift, size, yaw, pitch, useOverviewAngles: useOverview);
    }

    private void AdvanceKeeperDialogue()
    {
        if (!keeperDialogueOpen) return;
        if (riddlePage == RiddlePage.Choose)
        {
            bool editing = GUI.GetNameOfFocusedControl() == RiddleField;
            if (editing && riddleGlyph.Length == 1) ChooseRiddleGlyph(riddleGlyph);
            else if (riddleUsingKeys) ChooseRiddleOption(riddleChoice);
            return;
        }
        if (riddlePage == RiddlePage.Solved)
        {
            riddlePage = RiddlePage.None;
            CloseKeeperDialogue();
            return;
        }
        if (KeeperTopicMenuOpen)
        {
            ChooseKeeperTopicOption(keeperTopicChoice);
            return;
        }
        if (++keeperLine < keeperLines.Length) return;

        if (Chapter == 1) fishKeeperHeardTopic = true;
        keeperLines = null;
        keeperLine = 0;
        keeperTopicChoice++;
    }

    private void CloseKeeperDialogue(bool continueToCouplet = true)
    {
        if (continueToCouplet && Chapter == 0 && !waterCoupletSolved)
        {
            OpenWaterCouplet();
            return;
        }
        keeperDialogueOpen = false;
        riddlePage = RiddlePage.None;
        if (keeperModel)
            keeperModel.transform.SetPositionAndRotation(keeperRestPosition, keeperRestRotation);
        if (viewRig) viewRig.ClearKeeperView();
        if (Chapter != 0 && !ChapterRiddleSolved)
        {
            if (Chapter == 1)
            {
                fishSwimUnlocked = true;
                keeperLight.Visible(true);
                UpdateFishRoutes();
                ShowRouteFeedback("去水邊隨小魚游一趟，再回來補上橋額「知□」。", 3.8f);
            }
            else if (Chapter == 2)
            {
                keeperLight.Visible(islandStage >= 3);
                ShowRouteFeedback(PoetryHint(), 3.8f);
            }
            else
            {
                keeperLight.Visible(islandStage >= 3);
                ShowRouteFeedback("按住光束向石階方向拖動，看清後再回來補全洞詩。", 3.8f);
            }
            return;
        }
        if (!keeperSpoken || Chapter == 0) CompleteKeeperDialogue();
    }

    private void LeaveWaterCouplet() => CloseKeeperDialogue(continueToCouplet: false);

    private void CompleteWaterCouplet()
    {
        CloseKeeperDialogue(continueToCouplet: false);
        ShowRouteFeedback("聲趣籤已入冊。點白點，走到亭後聽泉。", 4.3f);
    }

    private bool ChooseKeeperTopicOption(int choice)
    {
        if (!keeperDialogueOpen || riddlePage != RiddlePage.None || !KeeperTopicMenuOpen || choice < 0) return false;
        var topics = KeeperTopics;
        if (choice < topics.Length)
        {
            keeperTopicChoice = choice;
            keeperLines = topics[choice].Replies;
            keeperLine = 0;
            return true;
        }
        if (choice != topics.Length) return false;
        if (Chapter == 1 && !keeperSpoken && !fishSwimUnlocked && !fishKeeperHeardTopic) return false;
        if (Chapter != 0 && !ChapterRiddleSolved)
        {
            OpenKeeperRiddle();
            return true;
        }
        CloseKeeperDialogue();
        return true;
    }

    private void OpenKeeperRiddle()
    {
        riddlePage = RiddlePage.Choose;
        riddleChoice = 0;
        riddleWrong = riddleUsingKeys = false;
        riddleGlyph = string.Empty;
    }

    private bool ChooseRiddleOption(int choice)
    {
        var riddle = CurrentRiddle;
        if (!keeperDialogueOpen || Chapter == 0 || riddlePage != RiddlePage.Choose ||
            choice < 0 || choice >= riddle.Options.Length) return false;
        riddleChoice = choice;
        return ChooseRiddleGlyph(riddle.Options[choice]);
    }

    private bool ChooseRiddleGlyph(string glyph)
    {
        if (!keeperDialogueOpen || Chapter == 0 || riddlePage != RiddlePage.Choose) return false;
        var riddle = CurrentRiddle;
        riddleGlyph = glyph;
        riddleWrong = glyph != riddle.Answer;
        if (riddleWrong) return false;
        if (Chapter == 1) fishPlaqueSolved = true;
        else if (Chapter == 2) poetryBlankSolved = true;
        else caveBlankSolved = true;
        riddlePage = RiddlePage.Solved;
        SaveBook();
        PlayChime(1);
        return true;
    }

    private bool HandleRiddleKey(Event input)
    {
        if (input.type != EventType.KeyDown || !string.IsNullOrEmpty(Input.compositionString)) return false;
        bool editing = GUI.GetNameOfFocusedControl() == RiddleField;
        KeyCode key = input.keyCode;
        if (key == KeyCode.Escape)
        {
            riddlePage = RiddlePage.None;
            return true;
        }
        if (riddlePage != RiddlePage.Choose) return false;
        if (key is KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow)
        {
            if (editing) return false;
            int direction = key is KeyCode.LeftArrow or KeyCode.UpArrow ? -1 : 1;
            int count = CurrentRiddle.Options.Length;
            riddleChoice = riddleUsingKeys ? (riddleChoice + direction + count) % count : 0;
            riddleUsingKeys = true;
            return true;
        }
        if (editing) return false;
        int option = (int)key - (int)KeyCode.Alpha1;
        if (option < 0 || option >= CurrentRiddle.Options.Length) return false;
        riddleUsingKeys = true;
        ChooseRiddleOption(option);
        return true;
    }

    private void HandleKeeperKeys(Event input)
    {
        if (!keeperDialogueOpen) return;
        if (input.type == EventType.Repaint &&
            !Input.GetKey(KeyCode.Space) && !Input.GetKey(KeyCode.Return) && !Input.GetKey(KeyCode.KeypadEnter))
            keeperKeyHeld = false;
        bool editingRiddle = riddlePage == RiddlePage.Choose && GUI.GetNameOfFocusedControl() == RiddleField;
        bool advance = input.keyCode is KeyCode.Return or KeyCode.KeypadEnter ||
            (!editingRiddle && input.keyCode == KeyCode.Space);
        if (input.type == EventType.KeyUp && advance)
        {
            keeperKeyHeld = false;
            input.Use();
        }
        else if (input.type == EventType.KeyDown)
        {
            if (advance)
            {
                if (!keeperKeyHeld)
                {
                    keeperKeyHeld = true;
                    AdvanceKeeperDialogue();
                }
                input.Use();
            }
            else if (riddlePage != RiddlePage.None ? HandleRiddleKey(input) : HandleKeeperTopicKey(input.keyCode))
            {
                input.Use();
            }
            else if (!editingRiddle && input.keyCode is KeyCode.H or KeyCode.Escape)
            {
                input.Use();
            }
        }
    }

    private bool HandleKeeperTopicKey(KeyCode key)
    {
        if (riddlePage != RiddlePage.None)
        {
            if (key == KeyCode.Escape)
            {
                riddlePage = RiddlePage.None;
                return true;
            }
            if (riddlePage != RiddlePage.Choose) return false;
            if (key is KeyCode.LeftArrow or KeyCode.RightArrow or KeyCode.UpArrow or KeyCode.DownArrow)
            {
                int direction = key is KeyCode.LeftArrow or KeyCode.UpArrow ? -1 : 1;
                int count = CurrentRiddle.Options.Length;
                riddleChoice = riddleUsingKeys ? (riddleChoice + direction + count) % count : 0;
                riddleUsingKeys = true;
                return true;
            }
            int option = (int)key - (int)KeyCode.Alpha1;
            if (option < 0 || option >= CurrentRiddle.Options.Length) return false;
            riddleUsingKeys = true;
            ChooseRiddleOption(option);
            return true;
        }
        if (key == KeyCode.Escape)
        {
            if (!KeeperTopicMenuOpen) keeperLines = null;
            else if (Chapter == 0 || Chapter == 1 && fishSwimUnlocked || Chapter >= 2)
                CloseKeeperDialogue(continueToCouplet: false);
            else if (keeperSpoken) CloseKeeperDialogue();
            return true;
        }
        if (!KeeperTopicMenuOpen) return false;
        var topics = KeeperTopics;
        if (key is KeyCode.UpArrow or KeyCode.DownArrow)
        {
            int choices = topics.Length + (Chapter == 1 && !keeperSpoken && !fishSwimUnlocked && !fishKeeperHeardTopic ? 0 : 1);
            int direction = key == KeyCode.UpArrow ? -1 : 1;
            keeperTopicChoice = (keeperTopicChoice + direction + choices) % choices;
            keeperUsingKeys = true;
            return true;
        }

        int topic = (int)key - (int)KeyCode.Alpha1;
        if (topic < 0 || topic >= topics.Length) return false;
        keeperUsingKeys = true;
        return ChooseKeeperTopicOption(topic);
    }

    private void DrawKeeperDialogue(Rect viewport, float width, float height)
    {
        if (!keeperDialogueOpen || viewport.width <= 0) return;
        if (riddlePage != RiddlePage.None)
        {
            DrawKeeperRiddle(width, height);
            return;
        }
        const float margin = 38;
        float y = height * .14f;
        float columnWidth = Mathf.Min(352, width * .35f);
        Rect column = new(margin, y, columnWidth, 130);
        bool chooser = KeeperTopicMenuOpen;
        string speaker = chooser ? "機械小雞" : KeeperTitle;
        WriteKeeperText(new Rect(column.x, y, column.width, 29), speaker, emphasized);
        y += 34;

        if (chooser)
        {
            var topics = KeeperTopics;
            for (int topic = 0; topic < topics.Length; topic++)
            {
                Rect row = new(column.x, y, column.width, 34);
                if (KeeperTextButton(row, topics[topic].Question, keeperUsingKeys && keeperTopicChoice == topic))
                {
                    keeperUsingKeys = false;
                    ChooseKeeperTopicOption(topic);
                    return;
                }
                y += 34;
            }
            if (Chapter == 1 && !keeperSpoken && !fishSwimUnlocked && !fishKeeperHeardTopic)
                WriteKeeperText(new Rect(column.x, y + 6, column.width, 34), "先聽完一段問答，再解橋額或下水。", body);
            else
            {
                string next = Chapter switch
                {
                    0 => waterCoupletSolved ? "結束對話 →" : "補楹聯「風送岩□潤墨池」 →",
                    1 => fishPlaqueSolved ? "結束對話 →" : "補橋額「知□」 →",
                    2 => poetryBlankSolved ? "結束對話 →" : "補碑詩「春水漾方□」 →",
                    _ => caveBlankSolved ? "結束對話 →" : "補洞詩「□涵千舍利」 →"
                };
                if (KeeperTextButton(new Rect(column.x, y + 3, 250, 34), next,
                    keeperUsingKeys && keeperTopicChoice == topics.Length))
                    ChooseKeeperTopicOption(topics.Length);
            }
            return;
        }

        string words = keeperLines[keeperLine];
        float lineHeight = Mathf.Max(body.lineHeight, body.CalcHeight(new GUIContent(words), column.width * uiScale)) / uiScale;
        WriteKeeperText(new Rect(column.x, y, column.width, lineHeight + 2), words, body);
        if (KeeperTextButton(new Rect(column.x, Mathf.Min(y + lineHeight + 8, height - 50), 42, 34), "→"))
            AdvanceKeeperDialogue();
    }

    private void DrawKeeperRiddle(float width, float height)
    {
        const float x = 38;
        float y = height * .14f;
        float column = Mathf.Min(356, width * .38f);
        var riddle = CurrentRiddle;
        bool answered = riddlePage == RiddlePage.Solved;
        WriteKeeperText(new Rect(x, y, column, 29), riddle.Header, emphasized);
        y += 39;
        DrawRiddleInscriptionLine(x, y, column, riddle, answered);
        y += 51;

        string promptText = answered ? riddle.SolvedReply : riddle.Prompt;
        float promptHeight = Mathf.Max(46, body.CalcHeight(new GUIContent(promptText), column * uiScale) / uiScale + 4);
        WriteKeeperText(new Rect(x, y, column, promptHeight), promptText, body);
        y += promptHeight + 12;

        if (answered)
        {
            string continueLabel = Chapter == 1 ? "去水邊隨魚游 →" : Chapter == 2 ? "收下詩頁 →" : "去照亮石階 →";
            if (KeeperTextButton(new Rect(x, y, 180, 32), continueLabel)) AdvanceKeeperDialogue();
            return;
        }
        for (int i = 0; i < riddle.Options.Length; i++)
        {
            if (!KeeperTextButton(new Rect(x + i * 51, y, 42, 32), riddle.Options[i],
                riddleUsingKeys && riddleChoice == i)) continue;
            riddleUsingKeys = false;
            ChooseRiddleOption(i);
            return;
        }
        y += 39;
        if (riddleWrong)
        {
            WriteKeeperText(new Rect(x, y, column, 29), riddle.WrongReply, action);
            y += 30;
        }
        if (KeeperTextButton(new Rect(x, y, 108, 32), "← 回到對話")) riddlePage = RiddlePage.None;
        if (KeeperTextButton(new Rect(x + 124, y, 150, 32), riddle.ExploreLabel))
            CloseKeeperDialogue(continueToCouplet: false);
    }

    private void DrawRiddleInscriptionLine(float x, float y, float column, KeeperRiddle riddle, bool answered)
    {
        string displayLine = riddle.Prefix + (answered ? riddle.Answer : "□") + riddle.Suffix;
        if (answered)
        {
            WriteKeeperText(new Rect(x, y, column, 40), displayLine, heading);
            return;
        }
        float curX = x;
        if (riddle.Prefix.Length > 0)
        {
            float pw = heading.CalcSize(new GUIContent(riddle.Prefix)).x / uiScale;
            WriteKeeperText(new Rect(curX, y, pw, 40), riddle.Prefix, heading);
            curX += pw;
        }
        float gw = heading.CalcSize(new GUIContent("□")).x / uiScale;
        var field = new Rect(curX, y, gw, 40);
        riddleEntryStyle ??= Typeface(TextAnchor.MiddleCenter);
        riddleEntryStyle.fontSize = heading.fontSize;
        Color ink = Chapter == 1 ? Color.black : Color.white;
        riddleEntryStyle.normal.textColor = riddleEntryStyle.hover.textColor =
            riddleEntryStyle.active.textColor = riddleEntryStyle.focused.textColor = ink;
        bool editing = GUI.GetNameOfFocusedControl() == RiddleField;
        if (riddleGlyph.Length == 0 && (!editing || string.IsNullOrEmpty(Input.compositionString)))
            WriteKeeperText(field, "□", riddleEntryStyle);
        GUI.SetNextControlName(RiddleField);
        string typed = GUI.TextField(Pixels(field), riddleGlyph, 1, riddleEntryStyle);
        if (typed != riddleGlyph)
        {
            riddleGlyph = typed;
            riddleWrong = false;
        }
        curX += gw;
        if (riddle.Suffix.Length > 0)
        {
            float sw = heading.CalcSize(new GUIContent(riddle.Suffix)).x / uiScale;
            WriteKeeperText(new Rect(curX, y, sw, 40), riddle.Suffix, heading);
            curX += sw;
        }
        if (riddleGlyph.Length == 1 &&
            KeeperTextButton(new Rect(curX + 12, y + 4, 40, 30), "→"))
            ChooseRiddleGlyph(riddleGlyph);
    }

    private bool KeeperTextButton(Rect area, string words, bool selected = false)
    {
        WriteKeeperText(area, words, selected || Hover(area) ? emphasized : action);
        return GUI.Button(Pixels(area), GUIContent.none, GUIStyle.none);
    }

    private void WriteKeeperText(Rect area, string words, GUIStyle style)
    {
        if (Event.current.type != EventType.Repaint) return;
        Rect position = Pixels(area);
        Rect shadow = new(position.x + 1, position.y + 1, position.width, position.height);
        Color previousColor = GUI.color;
        Color previousContent = GUI.contentColor;
        GUI.color = Color.white;
        bool zhiyuDialogue = Chapter == 1;
        if (!zhiyuDialogue || !GardenLook.LightBackground)
        {
            GUI.contentColor = zhiyuDialogue ? new Color(1, 1, 1, .86f) : new Color(.025f, .039f, .075f, .91f);
            GUI.Label(shadow, words, style);
        }
        GUI.contentColor = zhiyuDialogue ? Color.black : Color.white;
        GUI.Label(position, words, style);
        GUI.contentColor = previousContent;
        GUI.color = previousColor;
    }

    private IEnumerator AuditCompleteKeeperDialogue()
    {
        if (moving || at != KeeperStop || keeperSpoken || keeperDialogueOpen || !BeginKeeperDialogue())
        {
            Fail("Keeper dialogue could not start in person at the appropriate stop");
            yield break;
        }
        yield return new WaitForSecondsRealtime(.52f);
        yield return SaveImage(auditDirectory, $"keeper-{Chapter + 5}");
        yield return AuditKeeperTopics();
    }

    private IEnumerator AuditKeeperTopics()
    {
        var topics = KeeperTopics;
        string keeper = KeeperTitle;
        if (Chapter == 1 && (ChooseKeeperTopicOption(topics.Length) || !keeperDialogueOpen || keeperSpoken))
        {
            Fail("The first bridge dialogue must not unlock swimming without a full topic");
            yield break;
        }
        HandleKeeperTopicKey(KeyCode.DownArrow);
        AdvanceKeeperDialogue();
        if (KeeperTopicMenuOpen || keeperTopicChoice != 1 || keeperLines != topics[1].Replies)
        {
            Fail($"{keeper}: keyboard selection did not open the second topic");
            yield break;
        }
        yield return SaveImage(auditDirectory, $"keeper-{Chapter + 5}-choice");
        HandleKeeperTopicKey(KeyCode.Escape);
        if (!KeeperTopicMenuOpen || keeperSpoken || stamped)
        {
            Fail($"{keeper}: leaving a reply early finished the conversation");
            yield break;
        }
        for (int topic = 0; topic < topics.Length; topic++)
        {
            if (!ChooseKeeperTopicOption(topic) || keeperLines != topics[topic].Replies)
            {
                Fail($"{keeper}: could not open each distinct topic from the menu");
                yield break;
            }
            if (Chapter == 1 && topic == 0) yield return SaveImage(auditDirectory, "keeper-6-fish-story");
            for (int page = 0; page < topics[topic].Replies.Length; page++) AdvanceKeeperDialogue();
            if (!KeeperTopicMenuOpen || keeperSpoken || stamped)
            {
                Fail($"{keeper}: topic failed to return to the menu without awarding progress");
                yield break;
            }
        }
        // The arrow works immediately on a first visit, before a topic has been selected.
        // After exercising the replies, restore the same untouched menu state in this audit.
        keeperTopicChoice = 0;
        keeperUsingKeys = false;
        if (!ChooseKeeperTopicOption(topics.Length))
        {
            Fail($"{keeper}: the skip arrow could not be selected");
            yield break;
        }
        if (Chapter == 0)
        {
            if (!waterCoupletOpen || !keeperDialogueOpen || keeperSpoken || stamped)
                Fail("Skipping the water keeper's topics should open the couplet without awarding the seal");
            yield break;
        }
        yield return AuditKeeperRiddle();
    }

    private IEnumerator AuditKeeperRiddle()
    {
        var topics = KeeperTopics;
        if (riddlePage != RiddlePage.Choose || ChapterRiddleSolved || keeperSpoken || stamped)
        {
            Fail($"Chapter {Chapter + 5}: continuing from topics must open the fill-in-the-blank riddle");
            yield break;
        }
        AdvanceKeeperDialogue(); // No answer is preselected.
        if (riddleWrong || riddlePage != RiddlePage.Choose || ChapterRiddleSolved)
        {
            Fail($"Chapter {Chapter + 5}: riddle must not preselect an answer");
            yield break;
        }
        yield return SaveImage(auditDirectory, $"0{Chapter + 5}-riddle-question");
        if (ChooseRiddleOption(0) || !riddleWrong || ChapterRiddleSolved || keeperSpoken || stamped)
        {
            Fail($"Chapter {Chapter + 5}: wrong riddle answer must allow retry without progressing");
            yield break;
        }
        yield return SaveImage(auditDirectory, $"0{Chapter + 5}-riddle-wrong");
        if (!HandleKeeperTopicKey(KeyCode.Alpha2) || !ChapterRiddleSolved || riddlePage != RiddlePage.Solved || keeperSpoken)
        {
            Fail($"Chapter {Chapter + 5}: choosing the right glyph did not solve the riddle");
            yield break;
        }
        yield return SaveImage(auditDirectory, $"0{Chapter + 5}-riddle-solved");
        AdvanceKeeperDialogue();
        bool expectedStamped = Chapter == 2;
        if (keeperDialogueOpen || !keeperSpoken || stamped != expectedStamped)
        {
            Fail($"Chapter {Chapter + 5}: finishing the solved riddle did not update keeper state");
            yield break;
        }
        if (!BeginKeeperDialogue() || !ChooseKeeperTopicOption(topics.Length) || keeperDialogueOpen ||
            !keeperSpoken || stamped != expectedStamped)
            Fail($"Chapter {Chapter + 5}: repeat conversation could not be closed safely");
    }
}
