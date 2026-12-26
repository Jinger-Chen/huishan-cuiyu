using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class GardenPuzzle
{
    private static readonly string[] BookChapters = { "水乐幻境", "知鱼幻境", "寻诗幻境", "涵光幻境" };
    private static readonly string[] BookNotes =
    {
        "無錫惠山以泉聞名，登臨試泉也是這裡的風雅。",
        "橋名取自〈秋水〉篇裡的濠梁觀魚故事。",
        "八景題詠寫下了曲徑旁的方塘、石欄和煙雲。",
        "《御製惠山圖八景詩圖》冊以詩與畫記下了惠山八景。"
    };

    public Font interfaceFont;

    private GUIStyle display, heading, body, action, emphasized, rightAction, rightEmphasized;
    private float uiScale, enteredAt = -1, endingAt = -1;
    private bool bookOpen, showBookHint, showBookNote, mechanismCaptured, scenePressed, endingDismissed, bookKeyHeld;
    private bool atmosphereMenuOpen, atmosphereKeyHeld;
    private int bookPage;

    private bool GardenUiOpen => waterCoupletOpen || keeperDialogueOpen || bookOpen || (finished && !endingDismissed);

    private void PrepareStyles()
    {
        if (display == null)
        {
            display = Typeface();
            heading = Typeface();
            body = Typeface(TextAnchor.UpperLeft, true);
            action = Typeface();
            emphasized = Typeface(bold: true);
            rightAction = Typeface(TextAnchor.MiddleRight);
            rightEmphasized = Typeface(TextAnchor.MiddleRight, bold: true);
        }

        display.fontSize = FontPixels(34);
        heading.fontSize = FontPixels(24);
        body.fontSize = FontPixels(17);
        action.fontSize = emphasized.fontSize = rightAction.fontSize = rightEmphasized.fontSize = FontPixels(15);
    }

    private int FontPixels(int size) => Mathf.Max(10, Mathf.RoundToInt(size * uiScale));

    private GUIStyle Typeface(TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false, bool bold = false)
    {
        var style = new GUIStyle
        {
            font = interfaceFont,
            alignment = align,
            wordWrap = wrap,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
        };
        style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = Color.white;
        return style;
    }

    private void OnGUI()
    {
        if (captureLandscape || !chicken || !View) return;
        Rect viewport = View.pixelRect;
        if (viewport.width < 1 || viewport.height < 1) return;

        uiScale = Mathf.Min(viewport.height / 770f, viewport.width / 850f);
        PrepareStyles();
        float width = viewport.width / uiScale;
        float height = viewport.height / uiScale;
        const float margin = 38;
        Rect toggle = new(width - margin - 108, 29, 108, 34);
        Rect soundTest = new(toggle.x - 52, toggle.y, 45, toggle.height);
        Rect music = new(soundTest.x - 100, toggle.y, 90, toggle.height);
        Rect atmosphereToggle = new(music.x - 173, toggle.y, 155, toggle.height);
        Rect lookToggle = new(atmosphereToggle.x - 111, toggle.y, 102, toggle.height);
        Rect grainHud = new(lookToggle.x - 98, toggle.y, 88, toggle.height);
        Rect column = new(margin, height * .16f, Mathf.Min(480, width * .39f - margin), height * .77f);

        Event input = Event.current;
        int captureControl = GUIUtility.GetControlID(FocusType.Passive);
        if (viewRig && viewRig.FishEyeActive && !GardenUiOpen)
        {
            GUI.BeginGroup(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height));
            DrawFishControls(height);
            GUI.EndGroup();
            return;
        }
        // Suppress the regular controls until the pickup has left the frame.
        if (ShowingRice)
        {
            GUI.BeginGroup(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height));
            DrawRicePickup(viewport,grainHud);
            GUI.EndGroup();
            return;
        }
        bool blockedBefore = GardenUiOpen;
        Vector2 screen = Input.mousePosition;
        if (mechanismCaptured && input.button == 0 &&
            (input.rawType == EventType.MouseDrag || input.rawType == EventType.MouseUp))
        {
            bool released = input.rawType == EventType.MouseUp;
            HandleGardenPointer(screen, released ? 2 : 1);
            if (released)
            {
                mechanismCaptured = false;
                GUIUtility.hotControl = 0;
            }
            input.Use();
        }

        if (enteredAt < 0) enteredAt = Time.unscaledTime;
        HandleAtmosphereKey(input);
        var look = View.GetComponent<GardenLook>();
        if (look && !GardenUiOpen && input.type == EventType.KeyDown && input.keyCode == KeyCode.V)
        {
            look.Cycle(remember: !verify);
            input.Use();
        }
        if (waterCoupletOpen) HandleWaterCoupletKey(input);
        else
        {
            HandleKeeperKeys(input);
            if (!keeperDialogueOpen) HandleBookKey(input);
        }
        GUI.BeginGroup(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height));
        bool overToggle = Hover(toggle);
        bool overSound = !GardenUiOpen && Hover(soundTest);
        bool overMusic = !GardenUiOpen && Hover(music);
        bool inputAllowed = !chicken.IsOrbitDragging && !mechanismCaptured;
        bool overView = false;
        if (waterCoupletOpen)
            DrawWaterCouplet(width, height);
        else if (keeperDialogueOpen)
            DrawKeeperDialogue(viewport, width, height);
        else if (finished && !endingDismissed && !bookOpen)
            DrawEnding(column);
        else if (bookOpen)
            DrawBook(column);
        else
        {
            DrawSceneName(margin);
            if (viewRig) overView = DrawViewControls(margin, height, inputAllowed);
            if (AtCaveFork) overView |= DrawCaveFork(width, height, inputAllowed);
            else DrawRouteFeedback(width, height);
            string musicLabel = GardenMusic.IsEnabled ? "音樂 開  M" : "音樂 關  M";
            if (inputAllowed)
            {
                if (TextControl(soundTest, "試聽", right: true)) TestRouteSound();
                if (TextControl(music, musicLabel, right: true)) GardenMusic.Toggle();
            }
            else
            {
                Write(soundTest, "試聽", rightAction);
                Write(music, musicLabel, rightAction);
            }
            if (look && !GardenUiOpen)
            {
                string lookLabel = $"{GardenLook.Label}  V";
                overToggle |= Hover(lookToggle);
                if (inputAllowed && TextControl(lookToggle, lookLabel, right: true)) look.Cycle(remember: !verify);
                else if (!inputAllowed) Write(lookToggle, lookLabel, rightAction);
            }
            if (!GardenUiOpen)
                Write(grainHud, $"米粒 {ChapterGrainCount(Chapter)}/{GrainsPerChapter}", rightAction, .88f);
        }

        if (!keeperDialogueOpen && inputAllowed && TextControl(toggle, GardenUiOpen ? "關閉  H" : "遊園冊  H", right: true))
            ToggleBook();
        else if (!inputAllowed && !keeperDialogueOpen)
            Write(toggle, "遊園冊  H", rightAction);
        var atmosphere = View.GetComponent<GardenAtmosphere>();
        if (atmosphere && !GardenUiOpen)
            overToggle |= DrawAtmosphereChoices(atmosphere, atmosphereToggle, inputAllowed);
        else atmosphereMenuOpen = false;
        if (filming) DrawRecordingCues(viewport, width, height);
        GUI.EndGroup();

        if (Chapter is 0 or 1 or 2 && CanLeave)
        {
            if (input.type == EventType.Repaint && exitSince >= 0)
            {
                Color prior = GUI.color;
                float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - exitSince) / WaterCaveFadeSeconds));
                GUI.color = new Color(.033f, .044f, .11f, fade);
                GUI.DrawTexture(new Rect(viewport.x, Screen.height - viewport.yMax, viewport.width, viewport.height),
                    Texture2D.whiteTexture);
                GUI.color = prior;
            }
            return;
        }
        if (verify || finished || growingIsland || unveilingWater || waterFishDiving || blockedBefore || GardenUiOpen || overToggle || overSound || overMusic ||
            overView || !inputAllowed || input.button != 0)
        {
            if (input.rawType == EventType.MouseUp) scenePressed = false;
            return;
        }

        if (input.type == EventType.MouseDown && viewport.Contains(screen))
        {
            scenePressed = true;
            if (!HandleGardenPointer(screen, 0)) return;
            mechanismCaptured = true;
            scenePressed = false;
            GUIUtility.hotControl = captureControl;
            input.Use();
        }
        else if (input.type == EventType.MouseUp && scenePressed)
        {
            scenePressed = false;
            if (!viewport.Contains(screen)) return;
            if (!TryWalkToSurface(screen) && !ReportBlockedPointer(screen)) return;
            input.Use();
        }
    }

    private bool DrawAtmosphereChoices(GardenAtmosphere atmosphere, Rect toggle, bool inputAllowed)
    {
        string label = $"氛圍  {GardenAtmosphere.Label(GardenAtmosphere.Selected)}  F";
        bool overToggle = Hover(toggle);
        if (!inputAllowed)
        {
            Write(toggle, label, rightAction);
            return overToggle;
        }
        if (TextControl(toggle, label, right: true, selected: atmosphereMenuOpen))
        {
            atmosphereMenuOpen = !atmosphereMenuOpen;
            return true;
        }
        if (!atmosphereMenuOpen) return overToggle;

        const float rowHeight = 32;
        Rect choices = new(toggle.x, toggle.yMax + 4, toggle.width, rowHeight * GardenAtmosphere.Count);
        for (int i = 0; i < GardenAtmosphere.Count; i++)
        {
            var mode = (GardenAtmosphere.Mode)i;
            Rect row = new(choices.x, choices.y + rowHeight * i, choices.width - 15, rowHeight);
            if (!TextControl(row, GardenAtmosphere.Label(mode), right: true, selected: mode == GardenAtmosphere.Selected))
                continue;
            atmosphere.Select(mode);
            atmosphereMenuOpen = false;
            return true;
        }
        bool overChoices = Hover(choices);
        if (Event.current.type == EventType.MouseDown && !overToggle && !overChoices)
            atmosphereMenuOpen = false;
        return overToggle || overChoices;
    }

    private void HandleAtmosphereKey(Event input)
    {
        if (input.type == EventType.Repaint && !Input.GetKey(KeyCode.F)) atmosphereKeyHeld = false;
        if (input.type == EventType.KeyUp && input.keyCode == KeyCode.F) atmosphereKeyHeld = false;
        if (input.type != EventType.KeyDown || GardenUiOpen || mechanismCaptured) return;
        if (input.keyCode == KeyCode.F)
        {
            if (!atmosphereKeyHeld) atmosphereMenuOpen = !atmosphereMenuOpen;
            atmosphereKeyHeld = true;
            input.Use();
        }
        else if (input.keyCode == KeyCode.Escape && atmosphereMenuOpen)
        {
            atmosphereMenuOpen = false;
            input.Use();
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (focused || !mechanismCaptured) return;
        HandleGardenPointer(Input.mousePosition, 3);
        mechanismCaptured = false;
        scenePressed = false;
        GUIUtility.hotControl = 0;
    }

    private void HandleBookKey(Event input)
    {
        if (input.type == EventType.Repaint && !Input.GetKey(KeyCode.H) && !Input.GetKey(KeyCode.Escape))
            bookKeyHeld = false;
        if (input.type == EventType.KeyUp && (input.keyCode == KeyCode.H || input.keyCode == KeyCode.Escape))
        {
            bookKeyHeld = false;
            return;
        }
        if (input.type != EventType.KeyDown || mechanismCaptured) return;
        if (input.keyCode != KeyCode.H && (input.keyCode != KeyCode.Escape || !GardenUiOpen)) return;
        if (!bookKeyHeld)
        {
            bookKeyHeld = true;
            ToggleBook();
        }
        input.Use();
    }

    private void ToggleBook()
    {
        if (finished && !endingDismissed && !bookOpen)
        {
            endingDismissed = true;
            return;
        }

        bookOpen = !bookOpen;
        if (bookOpen) SelectBookPage(Chapter);
    }

    private void SelectBookPage(int page)
    {
        bookPage = page;
        showBookHint = showBookNote = false;
    }

    private void DrawSceneName(float margin)
    {
        float age = Time.unscaledTime - enteredAt;
        if (age >= 2.9f) return;
        float opacity = Mathf.SmoothStep(0, 1, age / .25f) * (1 - Mathf.SmoothStep(0, 1, (age - 2.45f) / .45f));
        Write(new Rect(margin, 23, 178, 48), BookChapters[Chapter], heading, opacity);
    }

    private bool DrawViewControls(float margin, float height, bool enabled)
    {
        const float width = 56;
        const float gap = 9;
        Rect smaller = new(margin, height - 61, width, 38);
        Rect larger = new(smaller.xMax + gap, smaller.y, width, smaller.height);
        Rect reset = new(larger.xMax + gap, smaller.y, width, smaller.height);
        Rect turnLeft = new(reset.xMax + gap, smaller.y, 62, smaller.height);
        Rect turnRight = new(turnLeft.xMax + gap, smaller.y, turnLeft.width, smaller.height);
        Rect drag = new(turnRight.xMax + gap, smaller.y, 115, smaller.height);
        if (enabled)
        {
            if (TextControl(smaller, "縮小")) viewRig.ChangeZoom(-1);
            if (TextControl(larger, "放大")) viewRig.ChangeZoom(1);
            if (TextControl(reset, "復位")) viewRig.ResetView();
            if (TextControl(turnLeft, "左轉 Q")) viewRig.Rotate(-1);
            if (TextControl(turnRight, "右轉 E")) viewRig.Rotate(1);
        }
        else
        {
            Write(smaller, "縮小", action);
            Write(larger, "放大", action);
            Write(reset, "復位", action);
            Write(turnLeft, "左轉 Q", action);
            Write(turnRight, "右轉 E", action);
        }
        Write(drag, "右鍵拖曳旋轉", action, .75f);
        if (!moving && CanRideFish)
        {
            Rect replay = new(drag.xMax + gap, drag.y, 118, drag.height);
            if (enabled && TextControl(replay, "魚的視角")) RideFish();
            if (Hover(replay) || viewRig.FishEyeActive) return true;
        }
        return Hover(smaller) || Hover(larger) || Hover(reset) || Hover(turnLeft) || Hover(turnRight);
    }

    private void DrawBook(Rect column)
    {
        float y = column.y;
        Write(new Rect(column.x, y, column.width, 50), "遊園冊", display);
        y += 63;
        int unlocked = Mathf.Max(currentChapter, Chapter);
        if (unlocked > 0)
        {
            float item = Mathf.Min(75, (column.width - 2) / (unlocked + 1));
            for (int i = 0; i <= unlocked; i++)
            {
                Rect tab = new(column.x + item * i, y, item, 30);
                if (TextControl(tab, BookChapters[i], selected: bookPage == i)) SelectBookPage(i);
            }
            y += 55;
        }
        else
        {
            Write(new Rect(column.x, y, column.width, 34), BookChapters[bookPage], heading);
            y += 49;
        }
        y = DrawPageText(column, y);
        if (bookPage != Chapter &&
            TextControl(new Rect(column.x, y, 82, 33), "回到此景"))
            SceneManager.LoadScene(bookPage);
        if (bookPage != Chapter) y += 42;

        float next = column.x;
        if (bookPage == Chapter && !finished)
        {
            if (TextControl(new Rect(next, y, 82, 33), showBookHint ? "收起提示" : "提示"))
            {
                showBookHint = !showBookHint;
                showBookNote = false;
            }
            next += 94;
        }
        if (TextControl(new Rect(next, y, 82, 33), showBookNote ? "收起典故" : "典故"))
        {
            showBookNote = !showBookNote;
            showBookHint = false;
        }

        if (finished && TextControl(new Rect(next + 94, y, 90, 33), "重看結尾"))
        {
            bookOpen = false;
            endingDismissed = false;
            endingAt = Time.unscaledTime - 1;
        }
        if (showBookHint || showBookNote)
            WriteFlow(column, y + 45, showBookHint ? CurrentHint() : BookNotes[bookPage]);
    }

    private float DrawPageText(Rect column, float y)
    {
        switch (bookPage)
        {
            case 0 when (collected & 1) != 0:
                y = WriteFlow(column, y, "我在惠山試過泉。你記下了它的聲音。");
                y = WriteFlow(column, y + 12, "聲趣籤已收錄");
                break;
            case 0 when waterMemories != 0:
                if ((waterMemories & 1) != 0) y = WriteFlow(column, y, "已記下池岸泉聲");
                if ((waterMemories & 2) != 0) y = WriteFlow(column, y, "已記下背坡泉影");
                break;
            case 1:
                y = WriteFlow(column, y, (keeperVisits & 2) != 0 ? "一、濠梁問答 · 橋額「知魚」已收錄" : "一、濠梁問答 · 待拜訪莊子解橋額");
                y = WriteFlow(column, y + 8, bridgeFishMemory ? "二、橋下魚影 · 已收錄" : "二、橋下魚影 · 待到斷口隨魚游");
                y = WriteFlow(column, y + 8, (collected & 2) != 0 ? "三、魚趣籤 · 已收錄" : "三、魚趣籤 · 待過橋踏上魚紋");
                break;
            case 2 when Poems != 0 || poetryBlankSolved:
                y = DrawPoems(column, y);
                break;
            case 3:
                y = WriteFlow(column, y, "沿石徑走進涵光洞，轉過石壁，便見一線天光。");
                if (caveBlankSolved) y = WriteFlow(column, y + 12, "光涵千舍利");
                break;
            default:
                y = WriteFlow(column, y, "尚未收錄");
                break;
        }
        if (bookPage == 0)
        {
            if (waterCoupletSolved) y = WriteFlow(column, y + 12, WaterCoupletCompleteLine);
            if (waterFishStarCollected) y = WriteFlow(column, y + 12, "池岸小星星已收錄");
        }
        y = WriteFlow(column, y + 12, $"發光米粒 · 已收集 {ChapterGrainCount(bookPage)}/{GrainsPerChapter}（全卷 {TotalGrainCount()}/{GrainsPerChapter * 4}）");
        return y + 30;
    }

    private float DrawPoems(Rect column, float y)
    {
        if (poetryBlankSolved)
            y = WriteFlow(column, y, "春水漾方塘");
        if ((Poems & 1) != 0)
            y = WriteFlow(column, y + (poetryBlankSolved ? 12 : 0), "石孔裡，藏著一方水。");
        if ((Poems & 2) != 0)
            y = WriteFlow(column, y + ((Poems & 1) != 0 || poetryBlankSolved ? 12 : 0), "回頭，白雲又落回竹影裡。");
        return y;
    }

    private void DrawEnding(Rect column)
    {
        if (endingAt < 0) endingAt = Time.unscaledTime;
        float age = Time.unscaledTime - endingAt;
        float reveal = Mathf.SmoothStep(0, 1, age / .36f);
        float y = column.y;
        Write(new Rect(column.x, y, column.width, 52), "惠山遊園冊", display, reveal);
        y = WriteFlow(column, y + 77, "泉聲、魚影與洞中天光，都留在了卷上。", reveal);
        if ((Poems & (PondPage | CloudPage)) == (PondPage | CloudPage))
            y = WriteFlow(column, y + 14, "方塘與乘雲的詩，也各留了一句。", reveal);
        if (age > .36f && TextControl(new Rect(column.x, y + 33, 94, 35), "翻看遊園冊"))
        {
            endingDismissed = true;
            ToggleBook();
        }
    }

    private float WriteFlow(Rect area, float y, string text, float opacity = 1)
    {
        float pixels = Mathf.Max(body.lineHeight, body.CalcHeight(new GUIContent(text), area.width * uiScale));
        float height = pixels / uiScale + 2;
        Write(new Rect(area.x, y, area.width, height), text, body, opacity);
        return y + height;
    }

    private Rect Pixels(Rect area) => new(area.x * uiScale, area.y * uiScale, area.width * uiScale, area.height * uiScale);
    private bool Hover(Rect area) => Pixels(area).Contains(Event.current.mousePosition);

    private bool TextControl(Rect area, string text, bool right = false, bool selected = false)
    {
        bool active = Hover(area) || selected;
        GUIStyle style = right ? (active ? rightEmphasized : rightAction) : (active ? emphasized : action);
        Write(area, text, style);
        return GUI.Button(Pixels(area), GUIContent.none, GUIStyle.none);
    }

    private void Write(Rect area, string text, GUIStyle style, float opacity = 1)
    {
        if (Event.current.type != EventType.Repaint || opacity <= 0) return;
        Color previousColor = GUI.color;
        Color previousContent = GUI.contentColor;
        GUI.color = Color.white;
        GUI.contentColor = new Color(1, 1, 1, opacity);
        Rect pixels = Pixels(area);
        if (GardenLook.LightBackground || GardenAtmosphere.Selected is GardenAtmosphere.Mode.Mist or GardenAtmosphere.Mode.Rain)
        {
            GUI.contentColor = new Color(.14f, .25f, .30f, opacity * .79f);
            GUI.Label(new Rect(pixels.x + 1, pixels.y + 1.5f, pixels.width, pixels.height), text, style);
            GUI.contentColor = new Color(1, 1, 1, opacity);
        }
        GUI.Label(pixels, text, style);
        GUI.contentColor = previousContent;
        GUI.color = previousColor;
    }
}
