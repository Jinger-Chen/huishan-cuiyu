using UnityEngine;

[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class GardenAirWeather : MonoBehaviour
{
    private const string ShaderName = "Huishan/Air Weather";
    private static readonly int Eye = Shader.PropertyToID("_WeatherEye");
    private static readonly int Right = Shader.PropertyToID("_WeatherRight");
    private static readonly int Up = Shader.PropertyToID("_WeatherUp");
    private static readonly int Forward = Shader.PropertyToID("_WeatherForward");
    private static readonly int Island = Shader.PropertyToID("_WeatherIsland");
    private static readonly int Setup = Shader.PropertyToID("_WeatherSetup");

    private Camera view;
    private Material filter;
    private Vector3 island;
    private float baseHeight;
    private int mode;
    private bool addedDepth;

    internal bool IsWeatherVisible => mode != 0 && isActiveAndEnabled && filter;

    private void Awake()
    {
        view = GetComponent<Camera>();
        island = TryGetComponent(out GardenOrbit orbit) ? orbit.islandCenter : Vector3.zero;
        baseHeight = TryGetComponent(out GardenWaterCapture pool) ? pool.surfaceY + .25f : island.y - 1.12f;
        enabled = false;
    }

    internal void SetWeather(int selection)
    {
        mode = Mathf.Clamp(selection, 0, 2);
        if (mode == 0)
        {
            enabled = false;
            return;
        }
        if (!filter)
        {
            Shader shader = Shader.Find(ShaderName);
            if (shader && shader.isSupported)
                filter = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        enabled = view.orthographic && filter;
    }

    private void OnEnable()
    {
        if ((view.depthTextureMode & DepthTextureMode.Depth) != 0) return;
        view.depthTextureMode |= DepthTextureMode.Depth;
        addedDepth = true;
    }

    private void OnDisable()
    {
        if (!addedDepth || !view) return;
        view.depthTextureMode &= ~DepthTextureMode.Depth;
        addedDepth = false;
    }

    private void OnRenderImage(RenderTexture source, RenderTexture destination)
    {
        if (!IsWeatherVisible)
        {
            Graphics.Blit(source, destination);
            return;
        }

        Transform cameraPose = view.transform;
        float height = view.orthographicSize;
        filter.SetVector(Eye, cameraPose.position);
        filter.SetVector(Right, cameraPose.right * (height * view.aspect));
        filter.SetVector(Up, cameraPose.up * height);
        filter.SetVector(Forward, cameraPose.forward);
        filter.SetVector(Island, new Vector4(island.x, island.y, island.z, baseHeight));
        filter.SetVector(Setup, new Vector4(view.nearClipPlane, view.farClipPlane, mode, Time.unscaledTime));
        Graphics.Blit(source, destination, filter);
    }

    private void OnDestroy()
    {
        if (filter) Destroy(filter);
    }
}
