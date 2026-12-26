using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class GardenGlow : MonoBehaviour
{
    [SerializeField] private Shader shader;
    [Range(0, 1)] public float strength = .38f;
    [Range(0, 1)] public float architectureHalo = .68f;
    private Material filter;
    private Camera view;
    private CommandBuffer capture;
    private RenderTexture architectureMask;
    private readonly List<Renderer> architecture = new();
    private float scanAgain;
    private static readonly int Direction = Shader.PropertyToID("_BlurDirection");
    private static readonly int Halo = Shader.PropertyToID("_SelectiveHalo");
    private static readonly int Amount = Shader.PropertyToID("_HaloAmount");
    private static readonly int Mask = Shader.PropertyToID("_ArchitectureMask");
    private static readonly int InnerHalo = Shader.PropertyToID("_ArchitectureInnerHalo");
    private static readonly int OuterHalo = Shader.PropertyToID("_ArchitectureOuterHalo");
    private static readonly int ArchitectureAmount = Shader.PropertyToID("_ArchitectureHaloAmount");
    private static readonly int IsFragment = Shader.PropertyToID("_IsFragment");

    public void Bind(Shader source) => shader = source;

    private bool PrepareFilter()
    {
        if (!shader || !shader.isSupported) return false;
        if (!filter) filter = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    private void OnPreCull()
    {
        capture?.Clear();
        if (architectureHalo <= 0 || !PrepareFilter()) return;
        if (!view) view = GetComponent<Camera>();
        view.depthTextureMode |= DepthTextureMode.Depth;
        if (capture == null)
        {
            capture = new CommandBuffer { name = "Visible porcelain silhouette" };
            view.AddCommandBuffer(CameraEvent.AfterForwardAlpha, capture);
        }

        int width = Mathf.Max(8, view.scaledPixelWidth / 3);
        int height = Mathf.Max(8, view.scaledPixelHeight / 3);
        if (!architectureMask || architectureMask.width != width || architectureMask.height != height)
        {
            if (architectureMask) Destroy(architectureMask);
            architectureMask = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                name = "Porcelain silhouette", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave,
            };
        }

        // Staged gardens split some meshes after loading. Refresh the list to
        // include the new pieces, but ignore the clouds, original stone and shards.
        if (Time.unscaledTime >= scanAgain)
        {
            scanAgain = Time.unscaledTime + .75f;
            architecture.Clear();
            foreach (var renderer in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (renderer.gameObject.scene != gameObject.scene) continue;
                var material = renderer.sharedMaterial;
                if (material && material.shader.name == ArchitectureLook.ShaderName && material.GetFloat(IsFragment) < .5f)
                    architecture.Add(renderer);
            }
        }

        capture.SetRenderTarget(architectureMask);
        capture.ClearRenderTarget(false, true, Color.clear);
        foreach (var renderer in architecture)
            if (renderer && renderer.enabled && renderer.gameObject.activeInHierarchy)
                capture.DrawRenderer(renderer, filter, 0, 3);
        capture.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!PrepareFilter() || (strength <= 0 && architectureHalo <= 0))
        {
            Graphics.Blit(source, destination);
            return;
        }

        int width = Mathf.Max(8, source.width / 4);
        int height = Mathf.Max(8, source.height / 4);
        RenderTexture horizontal = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGBHalf);
        RenderTexture vertical = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGBHalf);
        horizontal.filterMode = vertical.filterMode = FilterMode.Bilinear;
        horizontal.wrapMode = vertical.wrapMode = TextureWrapMode.Clamp;
        RenderTexture inner = null, outer = null, scratch = null;
        try
        {
            Graphics.Blit(source, horizontal, filter, 0);
            filter.SetVector(Direction, new Vector4(1.25f / width, 0, 0, 0));
            Graphics.Blit(horizontal, vertical, filter, 1);
            filter.SetVector(Direction, new Vector4(0, 1.25f / height, 0, 0));
            Graphics.Blit(vertical, horizontal, filter, 1);
            filter.SetTexture(Halo, horizontal);
            filter.SetFloat(Amount, strength);
            bool drawArchitecture = architectureMask && architectureHalo > 0;
            filter.SetFloat(ArchitectureAmount, drawArchitecture ? architectureHalo : 0f);
            if (drawArchitecture)
            {
                int w = architectureMask.width, h = architectureMask.height;
                // Radius is relative to output size, so a preview reduction
                // does not collapse the light fringe into a bright hairline.
                inner = MaskBuffer(w, h);
                outer = MaskBuffer(w, h);
                scratch = MaskBuffer(w, h);
                BlurMask(architectureMask, scratch, inner, .0032f * source.height);
                BlurMask(architectureMask, scratch, outer, .0072f * source.height);
                filter.SetTexture(Mask, architectureMask);
                filter.SetTexture(InnerHalo, inner);
                filter.SetTexture(OuterHalo, outer);
            }
            Graphics.Blit(source, destination, filter, 2);
        }
        finally
        {
            if (scratch) RenderTexture.ReleaseTemporary(scratch);
            if (outer) RenderTexture.ReleaseTemporary(outer);
            if (inner) RenderTexture.ReleaseTemporary(inner);
            RenderTexture.ReleaseTemporary(vertical);
            RenderTexture.ReleaseTemporary(horizontal);
        }
    }

    private static RenderTexture MaskBuffer(int width, int height)
    {
        var buffer = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
        buffer.filterMode = FilterMode.Bilinear;
        buffer.wrapMode = TextureWrapMode.Clamp;
        return buffer;
    }

    private void BlurMask(RenderTexture source, RenderTexture temp, RenderTexture destination, float radius)
    {
        float step = radius / 3f; // Mask runs at one third of the camera resolution.
        filter.SetVector(Direction, new Vector4(step / source.width, 0, 0, 0));
        Graphics.Blit(source, temp, filter, 1);
        filter.SetVector(Direction, new Vector4(0, step / source.height, 0, 0));
        Graphics.Blit(temp, destination, filter, 1);
    }

    private void OnDisable()
    {
        if (capture != null)
        {
            if (view) view.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, capture);
            capture.Release();
            capture = null;
        }
        if (architectureMask) Destroy(architectureMask);
        architectureMask = null;
    }

    private void OnDestroy()
    {
        if (filter) Destroy(filter);
    }
}
