using UnityEngine;

public sealed partial class GardenPuzzle
{
    private void BuildFishShoreRailing()
    {
        // Footings follow the outside edges of the baked east approach and pool stairs.
        BuildFishRailing("東岸臨池石欄",
            new(5.18f, .694f, -.665f), new(5.125f, .654f, -.94f),
            new(5.04f, .614f, -1.18f), new(4.94f, .677f, -1.45f));
        BuildFishRailing("池邊石階護欄",
            new(4.925f, .617f, -1.84f), new(4.68f, .617f, -1.95f),
            new(4.445f, .498f, -1.99f), new(4.18f, .378f, -2.11f),
            new(3.96f, .259f, -2.22f), new(3.72f, .14f, -2.32f),
            new(3.46f, .14f, -2.45f), new(3.33f, .14f, -2.17f));

    }

    private void BuildFishRailing(string label, params Vector3[] feet)
    {
        var group = new GameObject(label).transform;
        group.SetParent(transform, false);
        Color stone = new(.54f, .64f, .74f);
        Vector3 postSize = new(.078f, .259f, .078f);
        foreach (Vector3 foot in feet)
        {
            Vector3 local = group.InverseTransformPoint(foot);
            DressedStone("柱礎", group, local + Vector3.up * .022f,
                new Vector3(.109f, .052f, .109f), .014f, stone);
            Transform post = DressedStone("望柱", group, local + Vector3.up * .145f, postSize, .011f, stone);
            post.gameObject.AddComponent<BoxCollider>().size = postSize;
            DressedStone("柱帽", group, local + Vector3.up * .292f,
                new Vector3(.109f, .043f, .109f), .018f, stone);
        }

        for (int i = 1; i < feet.Length; i++)
        {
            Vector3 from = feet[i - 1];
            Vector3 to = feet[i];
            Vector3 delta = to - from;
            var section = new GameObject("透孔欄段").transform;
            section.SetParent(group, false);
            section.SetPositionAndRotation((from + to) * .5f, Quaternion.LookRotation(delta));
            Vector3 railSize = new(.052f, .049f, delta.magnitude);
            Vector3 up = section.InverseTransformDirection(Vector3.up);
            Transform rail = DressedStone("扶手", section, up * .240f, railSize, .009f, stone);
            rail.gameObject.AddComponent<BoxCollider>().size = railSize;
            DressedStone("下橫欄", section, up * .096f,
                new Vector3(.043f, .040f, delta.magnitude), .008f, stone);
        }
    }
}
