using UnityEngine;

// A few restrained cyan motes complete the quiet spirit silhouette from the
// reference. They are sparse and slow, so they read as atmosphere around the
// mentor instead of a particle effect covering the character.
internal sealed class PaperMoteHalo : MonoBehaviour
{
    private static readonly Color Cyan = new(.34f, 1f, .94f, .72f);

    private Material material;
    private void OnDestroy() { if (material) Destroy(material); }

    internal static void Attach(Transform parent)
    {
        if (!parent || parent.Find("纸行客 · 微光点")) return;
        Shader shader = Shader.Find("Huishan/ObjectMotes");
        if (!shader) return;
        var material = new Material(shader) { name = "Paper wanderer cyan motes" };
        parent.gameObject.AddComponent<PaperMoteHalo>().material = material;
        material.SetFloat("_Brightness", .38f);
        GardenObjectMotes.Attach(parent, material,
            new GardenObjectMotes.Emitter(new Vector3(-.22f, .74f, .02f),
                new Vector3(.12f, .15f, .12f), Cyan, 2),
            new GardenObjectMotes.Emitter(new Vector3(.18f, 1.14f, .01f),
                new Vector3(.11f, .13f, .11f), Cyan, 2),
            new GardenObjectMotes.Emitter(new Vector3(-.06f, 1.72f, .00f),
                new Vector3(.10f, .10f, .10f), Cyan, 2));
        Transform motes = parent.Find("浮光粒子");
        if (motes) motes.name = "纸行客 · 微光点";
    }
}
