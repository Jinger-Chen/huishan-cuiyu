using UnityEngine;

public sealed partial class GardenPuzzle
{
    private string routeFeedback;
    private float routeFeedbackUntil;

    private void ShowRouteFeedback(string message, float seconds)
    {
        routeFeedback = message;
        routeFeedbackUntil = Time.unscaledTime + seconds;
    }

    private void DrawRouteFeedback(float width, float height)
    {
        float remaining = routeFeedbackUntil - Time.unscaledTime;
        string message = remaining > 0 ? routeFeedback : null;
        float opacity = Mathf.Clamp01(remaining / .45f);
        if (message == null && !moving && !growingIsland && (Chapter != 2 || islandStage < 3))
        {
            message = Chapter switch { 0 => WaterHint(), 1 => FishHint(), 2 => PoetryHint(), _ => CaveHint() };
            opacity = Mathf.Clamp01((Time.unscaledTime - enteredAt - .72f) / .45f);
        }
        if (message == null || opacity <= 0) return;

        float baseline = Chapter == 0 && !solved && width > 1000f ? 61f : 108f;
        Write(new Rect(38, height - baseline, width - 76, 33), message, rightAction, opacity);
    }
}
