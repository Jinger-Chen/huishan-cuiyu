using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const string WaterCoupletAnswer = "泉";
    private const string WaterCoupletLine = "風送岩□潤墨池";
    private const string WaterCoupletCompleteLine = "風送岩泉潤墨池";
    private const string WaterCoupletHint = "聽聲音，去石後看看水從哪兒來。";
    private const string WaterCoupletField = "WaterCoupletGlyph";
    private static readonly string[] WaterCoupletChoices = { "雨", WaterCoupletAnswer, "風" };
    private static bool waterCoupletSolved;

    private bool waterCoupletOpen, waterCoupletUsingKeys, waterCoupletWrong;
    private int waterCoupletChoice;
    private string waterCoupletGlyph;
    private GUIStyle waterCoupletEntry;

    // Isolated rehearsal: ordinary launches and the saved book never enter here.
    private System.Collections.IEnumerator PreviewWaterCouplet(string directory)
    {
        if (directory != null) System.IO.Directory.CreateDirectory(directory);
        yield return new WaitForSecondsRealtime(.85f);
        if (!GoTo(station)) { Fail("Couplet preview could not reach the pond"); yield break; }
        yield return new WaitWhile(() => moving);
        TriggerWaterFish();
        yield return FilmWait(() => PavilionReady && waterFrontGap.Ready && waterUpperGap.Ready,
            "Couplet preview could not open the pavilion stairs");
        if (!GoTo(2)) { Fail("Couplet preview could not reach the stair landing"); yield break; }
        yield return new WaitWhile(() => moving);
        if (!GoTo(stamp)) { Fail("Couplet preview could not reach the keeper"); yield break; }
        yield return new WaitWhile(() => moving);
        if ((!keeperDialogueOpen && !BeginKeeperDialogue()) || !ChooseKeeperTopicOption(WaterKeeperTopics.Length) || !waterCoupletOpen)
        { Fail("Couplet preview could not open the couplet blank"); yield break; }
        Debug.Log("GARDEN COUPLET PREVIEW READY");
        if (directory == null) yield break;

        yield return new WaitForSecondsRealtime(1.05f);
        yield return SaveImage(directory, "01_水乐幻境_楹联缺字");
        CloseWaterCouplet();
        if (!GoTo(waterBack)) { Fail("Couplet preview could not reach the rock spring"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.68f);
        yield return SaveImage(directory, "02_水乐幻境_背坡线索");
        viewRig.SetStationView(WaterRockSpring + new Vector3(.37f, -.015f, -.12f), -43, .76f, -14, 2.6f);
        yield return new WaitForSecondsRealtime(.95f);
        yield return SaveImage(directory, "02b_水乐幻境_岩缝泉水近景");
        if (!GoTo(stamp)) { Fail("Couplet preview could not return to the keeper"); yield break; }
        yield return new WaitWhile(() => moving);
        if (!BeginKeeperDialogue() || !ChooseKeeperTopicOption(WaterKeeperTopics.Length) || !waterCoupletOpen)
        { Fail("Couplet preview could not reopen the blank"); yield break; }
        waterCoupletGlyph = WaterCoupletAnswer;
        yield return new WaitForSecondsRealtime(.96f);
        yield return SaveImage(directory, "03_水乐幻境_填入泉字");
        if (!SubmitWaterCouplet(WaterCoupletAnswer) || !stamped)
        { Fail("Couplet preview did not award the seal"); yield break; }
        yield return new WaitForSecondsRealtime(1.16f);
        yield return SaveImage(directory, "04_水乐幻境_声趣签入册与亭后白点");
        if (!GoTo(waterRearCrossing)) { Fail("Couplet preview could not reach the listening terrace"); yield break; }
        yield return new WaitWhile(() => moving);
        yield return FilmWait(() => visibleWater == WaterLayer.Falls && !unveilingWater,
            "Couplet preview did not reveal the waterfall");
        yield return new WaitForSecondsRealtime(.80f);
        yield return SaveImage(directory, "05_水乐幻境_亭后听泉与后山展开");
        ToggleBook();
        yield return new WaitForSecondsRealtime(.86f);
        yield return SaveImage(directory, "06_水乐幻境_游园册完整楹联");
        Debug.Log("GARDEN COUPLET CAPTURES COMPLETE");
        Application.Quit();
    }

    private bool OpenWaterCouplet()
    {
        if (Chapter != 0 || at != stamp || moving || waterCoupletSolved || waterCoupletOpen)
            return false;

        waterCoupletOpen = true;
        waterCoupletWrong = waterCoupletUsingKeys = false;
        waterCoupletChoice = 0;
        waterCoupletGlyph = string.Empty;
        return true;
    }

    private bool SubmitWaterCouplet(string glyph)
    {
        if (!waterCoupletOpen || waterCoupletSolved) return false;

        waterCoupletGlyph = glyph;
        waterCoupletWrong = glyph != WaterCoupletAnswer;
        if (waterCoupletWrong) return false;

        waterCoupletSolved = true;
        waterCoupletOpen = false;
        CompleteWaterCouplet();
        return true;
    }

    private void CloseWaterCouplet()
    {
        waterCoupletOpen = false;
        LeaveWaterCouplet();
    }

    private void HandleWaterCoupletKey(Event input)
    {
        if (input.type != EventType.KeyDown || !string.IsNullOrEmpty(Input.compositionString)) return;

        bool editing = GUI.GetNameOfFocusedControl() == WaterCoupletField;
        switch (input.keyCode)
        {
            case KeyCode.Escape:
                CloseWaterCouplet();
                break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                if (editing && waterCoupletGlyph.Length == 1) SubmitWaterCouplet(waterCoupletGlyph);
                else if (!editing && waterCoupletUsingKeys) SubmitWaterCouplet(WaterCoupletChoices[waterCoupletChoice]);
                break;
            case KeyCode.Space:
                if (editing) return;
                if (waterCoupletUsingKeys) SubmitWaterCouplet(WaterCoupletChoices[waterCoupletChoice]);
                break;
            case KeyCode.LeftArrow:
            case KeyCode.RightArrow:
                if (editing) return;
                int direction = input.keyCode == KeyCode.LeftArrow ? -1 : 1;
                int count = WaterCoupletChoices.Length;
                waterCoupletChoice = waterCoupletUsingKeys ? (waterCoupletChoice + direction + count) % count : 0;
                waterCoupletUsingKeys = true;
                break;
            default:
                return;
        }
        input.Use();
    }

    private void DrawWaterCouplet(float width, float height)
    {
        const float x = 38;
        float y = height * .14f;
        float columnWidth = Mathf.Min(352, width * .42f);
        WriteKeeperText(new Rect(x, y, columnWidth, 29), "守境人 · 楹聯", emphasized);
        y += 39;
        DrawWaterCoupletLine(x, y, columnWidth);
        if (!waterCoupletOpen) return;
        y += 51;

        WriteKeeperText(new Rect(x, y, columnWidth, 48), WaterCoupletHint, body);
        y += 49;

        for (int choice = 0; choice < WaterCoupletChoices.Length; choice++)
        {
            if (!KeeperTextButton(new Rect(x + choice * 51, y, 42, 32), WaterCoupletChoices[choice],
                waterCoupletUsingKeys && waterCoupletChoice == choice)) continue;
            waterCoupletUsingKeys = false;
            if (SubmitWaterCouplet(WaterCoupletChoices[choice])) return;
        }
        y += 39;
        if (waterCoupletWrong)
        {
            WriteKeeperText(new Rect(x, y, columnWidth, 29), "這字不合，再聽聽水聲。", action);
            y += 28;
        }
        if (KeeperTextButton(new Rect(x, y, 42, 32), "←")) CloseWaterCouplet();
    }

    private void DrawWaterCoupletLine(float x, float y, float width)
    {
        string prefix = WaterCoupletLine[..3];
        float prefixWidth = heading.CalcSize(new GUIContent(prefix)).x / uiScale;
        float glyphWidth = heading.CalcSize(new GUIContent("□")).x / uiScale;
        var field = new Rect(x + prefixWidth, y, glyphWidth, 40);
        WriteKeeperText(new Rect(x, y, prefixWidth, 40), prefix, heading);
        WriteKeeperText(new Rect(field.xMax, y, width - prefixWidth - glyphWidth, 40), WaterCoupletLine[4..], heading);

        waterCoupletEntry ??= Typeface(TextAnchor.MiddleCenter);
        waterCoupletEntry.fontSize = heading.fontSize;
        bool editing = GUI.GetNameOfFocusedControl() == WaterCoupletField;
        if (waterCoupletGlyph.Length == 0 && (!editing || string.IsNullOrEmpty(Input.compositionString)))
            WriteKeeperText(field, "□", waterCoupletEntry);

        GUI.SetNextControlName(WaterCoupletField);
        string typed = GUI.TextField(Pixels(field), waterCoupletGlyph, 1, waterCoupletEntry);
        if (typed != waterCoupletGlyph)
        {
            waterCoupletGlyph = typed;
            waterCoupletWrong = false;
        }
        if (waterCoupletGlyph.Length == 1 &&
            KeeperTextButton(new Rect(field.xMax + glyphWidth * 3 + 12, y + 4, 40, 30), "→"))
            SubmitWaterCouplet(waterCoupletGlyph);
    }
}
