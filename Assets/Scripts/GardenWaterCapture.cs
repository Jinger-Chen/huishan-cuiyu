using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public sealed class GardenWaterCapture : MonoBehaviour
{
    public float surfaceY;
    private static readonly int OpaqueId = Shader.PropertyToID("_GardenOpaque");
    private static readonly int ReflectionId = Shader.PropertyToID("_GardenReflection");
    private static readonly int ReflectionViewProjectionId = Shader.PropertyToID("_GardenReflectionViewProjection");
    private Camera view, reflected;
    private CommandBuffer opaqueCopy;
    private RenderTexture reflection;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        view.depthTextureMode |= DepthTextureMode.Depth;
        opaqueCopy = new CommandBuffer { name = "Garden water refraction" };
        opaqueCopy.GetTemporaryRT(OpaqueId, -1, -1, 0, FilterMode.Bilinear, view.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default);
        opaqueCopy.Blit(BuiltinRenderTextureType.CurrentActive, OpaqueId);
        opaqueCopy.SetGlobalTexture(OpaqueId, OpaqueId);
        view.AddCommandBuffer(CameraEvent.BeforeForwardAlpha, opaqueCopy);
        var release = new CommandBuffer { name = "Release garden refraction" };
        release.ReleaseTemporaryRT(OpaqueId);
        view.AddCommandBuffer(CameraEvent.AfterForwardAlpha, release);
        releaseCopy = release;

        reflected = new GameObject("Garden pool · reflected camera", typeof(Camera)).GetComponent<Camera>();
        reflected.gameObject.hideFlags = HideFlags.HideAndDontSave;
        reflected.enabled = false;
    }

    private CommandBuffer releaseCopy;

    private void OnPreCull()
    {
        float aspect = view.aspect;
        const int longSide = 960;
        int width = Mathf.RoundToInt(longSide * Mathf.Min(1, aspect));
        int height = Mathf.RoundToInt(longSide * Mathf.Min(1, 1 / aspect));
        if (!reflection || reflection.width != width || reflection.height != height)
        {
            if (reflection) Destroy(reflection);
            reflection = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = "Garden pool reflection", hideFlags = HideFlags.HideAndDontSave,
                antiAliasing = 1, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            reflection.Create();
        }

        reflected.CopyFrom(view);
        reflected.enabled = false;
        reflected.targetTexture = reflection;
        reflected.rect = new Rect(0, 0, 1, 1);
        reflected.clearFlags = CameraClearFlags.SolidColor;
        reflected.backgroundColor = new Color(.035f, .076f, .116f);
        reflected.cullingMask = view.cullingMask & ~(1 << 4) & ~(1 << 28);
        reflected.allowMSAA = false;
        reflected.depthTextureMode = DepthTextureMode.None;

        Matrix4x4 mirror = Matrix4x4.Scale(new Vector3(1, -1, 1));
        mirror.m13 = 2 * surfaceY;
        reflected.transform.position = mirror.MultiplyPoint(view.transform.position);
        Matrix4x4 reflectedView = view.worldToCameraMatrix * mirror;
        reflected.worldToCameraMatrix = reflectedView;
        reflected.projectionMatrix = view.projectionMatrix;
        Vector3 clipPoint = reflectedView.MultiplyPoint(new Vector3(0, surfaceY, 0));
        Vector3 clipNormal = reflectedView.MultiplyVector(Vector3.up).normalized;
        reflected.projectionMatrix = reflected.CalculateObliqueMatrix(new Vector4(
            clipNormal.x, clipNormal.y, clipNormal.z, -Vector3.Dot(clipNormal, clipPoint)));

        bool original = GL.invertCulling;
        try
        {
            GL.invertCulling = !original;
            reflected.Render();
        }
        finally { GL.invertCulling = original; }
        Shader.SetGlobalTexture(ReflectionId, reflection);
        Shader.SetGlobalMatrix(ReflectionViewProjectionId, reflected.projectionMatrix * reflectedView);
    }

    private void OnDisable()
    {
        if (view != null)
        {
            view.RemoveCommandBuffer(CameraEvent.BeforeForwardAlpha, opaqueCopy);
            view.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha, releaseCopy);
        }
        opaqueCopy?.Release();
        releaseCopy?.Release();
        if (reflection) Destroy(reflection);
        if (reflected) Destroy(reflected.gameObject);
    }
}
