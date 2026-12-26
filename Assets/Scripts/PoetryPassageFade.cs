using UnityEngine;

// Fade the assembled bird as one silhouette, keeping the feet, comb and
// eyes occluded by the body. Restore the original materials on the landing.
internal sealed class PoetryPassageFade : MonoBehaviour
{
    private static readonly int Visibility = Shader.PropertyToID("_Visibility");
    private static readonly int IntoCave = Shader.PropertyToID("_IntoCave");
    private readonly MaterialPropertyBlock values = new();
    private MeshRenderer[] pieces;
    private Material[][] usual, mist;
    private Material depth;
    private Renderer contact;
    private Transform bird;
    private bool installed;
    internal float Opacity { get; private set; } = 1;

    internal void Bind(ChickenWalk walker)
    {
        bird = walker.transform;
        pieces = walker.body.GetComponentsInChildren<MeshRenderer>(true);
        contact = walker.contact.GetComponent<Renderer>();
        depth = new Material(Resources.Load<Shader>("PoetryMistDepth"));
        Shader fog = Resources.Load<Shader>("PoetryMist");
        usual = new Material[pieces.Length][];
        mist = new Material[pieces.Length][];
        for (int i = 0; i < pieces.Length; i++)
        {
            usual[i] = pieces[i].sharedMaterials;
            Material source = usual[i][0];
            var feathers = new Material(fog) { color = source.color, name = source.name+" · 洞内柔光" };
            feathers.SetFloat("_Glossiness",source.GetFloat("_Glossiness"));
            // All parts run their depth pass before any part blends with the cave.
            mist[i] = new[] { depth, feathers };
        }
    }

    private System.Collections.IEnumerator Start()
    {
        // Prepare the Metal pipelines with an opaque bird before play begins,
        // so first-time shader compilation cannot skip the middle of a fade.
        Apply(1,false,true);
        yield return new WaitForEndOfFrame();
        if (Opacity >= 1) Restore();
    }

    internal void Apply(float opacity, bool pond, bool warmup = false)
    {
        Opacity = Mathf.Clamp01(opacity);
        if (Opacity >= 1 && !warmup) { Restore(); return; }
        Vector3 axis = pond ? new Vector3(-.105f,0,.9945f) : new Vector3(-.15f,0,.989f);
        values.SetVector(IntoCave,new Vector4(axis.x,0,axis.z,Vector3.Dot(axis,bird.position)));
        values.SetFloat(Visibility,Opacity);
        for (int i = 0; i < pieces.Length; i++)
        {
            if (!installed) pieces[i].sharedMaterials = mist[i];
            pieces[i].SetPropertyBlock(values);
        }
        installed = true;
        contact.SetPropertyBlock(values);
    }

    private void Restore()
    {
        if (!installed) return;
        for (int i = 0; i < pieces.Length; i++)
        {
            if (!pieces[i]) continue;
            pieces[i].sharedMaterials = usual[i];
            pieces[i].SetPropertyBlock(null);
        }
        if (contact) contact.SetPropertyBlock(null);
        installed = false;
        Opacity = 1;
    }

    private void OnDisable() => Restore();

    private void OnDestroy()
    {
        if (mist != null) foreach (var pair in mist) if (pair != null) Destroy(pair[1]);
        if (depth) Destroy(depth);
    }
}
