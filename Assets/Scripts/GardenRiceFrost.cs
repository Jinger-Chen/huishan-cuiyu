using UnityEngine;

// The garden camera finishes first. The rice and the type are drawn later
// by OnGUI, so neither passes through the glass.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class GardenRiceFrost : MonoBehaviour
{
    private static readonly int SoftScene = Shader.PropertyToID("_SoftScene");
    private static readonly int Strength = Shader.PropertyToID("_Strength");
    private Material filter;

    private void Awake()
    {
        Shader shader = Resources.Load<Shader>("RiceFrost");
        if (shader && shader.isSupported)
            filter = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        enabled = false;
    }

    internal void SetStrength(float strength)
    {
        enabled = filter && strength > 0;
        if (enabled) filter.SetFloat(Strength, strength);
    }

    private static RenderTexture Buffer(RenderTexture source, int divisor)
    {
        var buffer = RenderTexture.GetTemporary(Mathf.Max(1,source.width / divisor),
            Mathf.Max(1,source.height / divisor), 0, RenderTextureFormat.ARGB32);
        buffer.wrapMode = TextureWrapMode.Clamp;
        buffer.filterMode = FilterMode.Bilinear;
        return buffer;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        // Keep the blur width proportional to the window. Reuse the smaller
        // surfaces on the way back up, then blend with the original in one pass.
        var quarter = Buffer(source,4);
        var eighth = Buffer(source,8);
        var small = Buffer(source,16);
        try
        {
            Graphics.Blit(source, quarter, filter, 0);
            Graphics.Blit(quarter, eighth, filter, 0);
            Graphics.Blit(eighth, small, filter, 0);
            Graphics.Blit(small, eighth, filter, 0);
            Graphics.Blit(eighth, quarter, filter, 0);
            filter.SetTexture(SoftScene, quarter);
            Graphics.Blit(source, destination, filter, 1);
        }
        finally
        {
            filter.SetTexture(SoftScene, null);
            RenderTexture.ReleaseTemporary(small);
            RenderTexture.ReleaseTemporary(eighth);
            RenderTexture.ReleaseTemporary(quarter);
        }
    }

    private void OnDestroy()
    {
        if (filter) Destroy(filter);
    }
}
