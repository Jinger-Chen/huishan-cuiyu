using UnityEngine;

public sealed partial class GardenPuzzle
{
    private WaterGap zhiyuCrossing;

    private void ConfigureZhiyuCrossing()
    {
        // Cut between two complete end posts, across the full width of the bridge.
        // The original molds, paving, and both stone rails then rise as one span.
        zhiyuCrossing = CutWaterGap("知魚橋 · 活動橋段", new Vector3(2.175f, .913f, .42f), Vector3.right,
            .620f, 1.16f, -1.44f, .63f, -.034f, .61f, IsZhiyuSpanStone);
        UpdateZhiyuCrossing(true);
    }

    private static bool IsZhiyuSpanStone(string name) => ArchitectureLook.IsZhiyuGlow(name);

    // The five pier shoes originally ended at y=0, above the pond (-.156).
    // Extend only their bottom bevels on the runtime draw and collision copies.
    private static void SeatBridgePiers(Vector3[] vertices)
    {
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = vertices[i];
            if (p.y >= -.001f && p.y <= .036f && Mathf.Abs(p.z - .42f) < .93f)
                vertices[i].y -= .38f;
        }
    }

    private float bridgeLiftTime;

    private void UpdateZhiyuCrossing(bool immediate = false)
    {
        // The complete span, including both balustrades, rises only once the
        // opposite footing has begun to emerge. The route stays shut until both finish.
        bridgeLiftTime = Time.time + 1.4f;
        zhiyuCrossing.SetConnected(solved, immediate);
    }

    private void FishTick()
    {
        if (!solved || zhiyuCrossing.Ready || Time.time < bridgeLiftTime) return;
        zhiyuCrossing.Tick(.86f);
    }
}
