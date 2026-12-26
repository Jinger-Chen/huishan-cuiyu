using System;
using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private bool filming, filmClickVisible;
    private string filmCaption;
    private Vector2 filmClick;
    private Texture2D filmCursor;

    private IEnumerator RecordChapter(string directory)
    {
        View.GetComponent<GardenLook>().SelectChapterPalette(Chapter);
        View.GetComponent<GardenAtmosphere>().Select(GardenAtmosphere.Mode.Original, remember: false);
        Debug.Log($"GARDEN RECORDING LOOK {Chapter + 5}: {GardenLook.Label}, {GardenAtmosphere.Selected}");
        filming = true;
        enteredAt = Time.unscaledTime;
        var recorder = View.gameObject.AddComponent<GardenGameplayRecorder>();
        string chapterDirectory = System.IO.Path.Combine(directory, (Chapter + 5).ToString("D2"));
        recorder.Begin(chapterDirectory);
        yield return new WaitForSecondsRealtime(1.1f);
        if (Chapter == 0 && chicken.cuiyuLeftWing)
        {
            // A capture-only introduction: the normal game camera and scene are unchanged.
            viewRig.SetKeeperView(chicken.transform.position + Vector3.up * .52f, .92f, -8f, -12f, useOverviewAngles: true);
            viewRig.EaseIntoView(.8f);
            yield return FilmWait(3f);
            viewRig.ClearKeeperView();
            viewRig.EaseIntoView(1.25f);
            yield return FilmWait(1.4f);
        }
        if (Chapter == 0) yield return FilmWaterPavilion();
        else if (Chapter == 1) yield return FilmFishBridge();
        else if (Chapter == 2) yield return FilmPoetryPath();
        else yield return FilmLightCave();

        if (!CanLeave)
        {
            recorder.End();
            Fail("The filmed route did not reach the chapter exit");
            yield break;
        }
        if (ChapterGrainCount(Chapter) != GrainsPerChapter)
        {
            recorder.End();
            Fail($"The filmed route only collected {ChapterGrainCount(Chapter)}/{GrainsPerChapter} rice grains in chapter {Chapter}");
            yield break;
        }
        filmCaption = null;
        if (Chapter == 3) Continue();
        yield return new WaitForSecondsRealtime(Chapter == 3 ? 7.0f : Chapter == 0 ? .25f : .8f);
        yield return new WaitForEndOfFrame();
        recorder.End();
        filming = false;
        Debug.Log($"GARDEN RECORDING COMPLETE {Chapter + 5}: rice {ChapterGrainCount(Chapter)}/{GrainsPerChapter}");
        bool firstOnly = Chapter == 0 && Array.IndexOf(Environment.GetCommandLineArgs(), "-garden-record-first-only") >= 0;
        bool bridgeOnly = Chapter == 1 && Array.IndexOf(Environment.GetCommandLineArgs(), "-garden-record-bridge-only") >= 0;
        if (Chapter == 3 || firstOnly || bridgeOnly) Application.Quit();
        else Continue();
    }

    private static WaitForSecondsRealtime FilmWait(float seconds) => new(seconds);

    private IEnumerator FilmClick(Vector3 point, string caption, Func<bool> accepted) =>
        FilmClick(() => point, caption, accepted);

    private IEnumerator FilmClick(Func<Vector3> point, string caption, Func<bool> accepted)
    {
        filmCaption = caption;
        filmClickVisible = true;
        float clickAt = Time.unscaledTime + .76f;
        do
        {
            filmClick = View.WorldToScreenPoint(point());
            yield return null;
        } while (Time.unscaledTime < clickAt);

        filmClick = View.WorldToScreenPoint(point());
        if (!HandleGardenPointer(filmClick, 0) || !HandleGardenPointer(filmClick, 2) || !accepted())
        { Fail($"The filmed click did not register: {caption}"); yield break; }
        yield return FilmWait(.28f);
        filmClickVisible = false;
    }

    private IEnumerator FilmWalk(int destination, string caption, Func<bool> click = null)
    {
        filmCaption = caption;
        yield return new WaitForSecondsRealtime(.55f);
        if (!(click?.Invoke() ?? GoTo(destination)))
        { Fail($"Cannot film the walk to {stops[destination].label}"); yield break; }
        yield return FilmWait(() => !moving, "The filmed walk did not finish");
        if (at != destination) Fail($"The filmed walk missed {stops[destination].label}");
        yield return new WaitForSecondsRealtime(1.05f);
    }

    private IEnumerator FilmWait(Func<bool> complete, string error)
    {
        float deadline = Time.unscaledTime + 26;
        while (!complete() && Time.unscaledTime < deadline) yield return null;
        if (!complete()) Fail(error);
    }

    private void DrawRecordingCues(Rect viewport, float width, float height)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (!string.IsNullOrEmpty(filmCaption))
        {
            Rect text = new(38, height - 84, width - 76, 38);
            Color previous = GUI.color;
            GUI.color = new Color(.064f, .092f, .118f, .78f);
            GUI.DrawTexture(Pixels(new Rect(text.x - 12, text.y, Mathf.Min(text.width, action.CalcSize(new GUIContent(filmCaption)).x / uiScale + 28), text.height)), Texture2D.whiteTexture);
            GUI.color = previous;
            Write(text, filmCaption, action);
        }
        if (!filmClickVisible) return;
        if (!filmCursor)
        {
            const int size = 64;
            filmCursor = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x + .5f - 32, y + .5f - 32).magnitude;
                byte alpha = (byte)(255 * Mathf.Clamp01(1 - Mathf.Abs(radius - 24) / 3f));
                pixels[y * size + x] = new Color32(255, 230, 163, alpha);
            }
            filmCursor.SetPixels32(pixels);
            filmCursor.Apply(false, true);
        }
        float radiusPixels = 16 * uiScale;
        GUI.DrawTexture(new Rect(filmClick.x - viewport.x - radiusPixels, viewport.yMax - filmClick.y - radiusPixels,
            radiusPixels * 2, radiusPixels * 2), filmCursor);
    }
}
