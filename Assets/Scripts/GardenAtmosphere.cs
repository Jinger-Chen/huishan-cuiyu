using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Camera))]
internal sealed class GardenAtmosphere : MonoBehaviour
{
    internal enum Mode { Original, Mist, Rain, Fireflies }

    private const string Preference = "huishan.island-atmosphere";
    private static readonly string[] Labels = { "原景", "薄霧", "細雨", "流螢" };
    private static Mode selected;
    private GardenAirWeather weather;
    private GardenFireflies fireflies;

    internal static Mode Selected => selected;
    internal static int Count => Labels.Length;
    internal static string Label(Mode mode) => Labels[(int)mode];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Setup()
    {
        selected = (Mode)Mathf.Clamp(PlayerPrefs.GetInt(Preference), 0, Count - 1);
        SceneManager.sceneLoaded -= Bind;
        SceneManager.sceneLoaded += Bind;
    }

    private static void Bind(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (!root.TryGetComponent<GardenOrbit>(out _)) continue;
            var atmosphere = root.AddComponent<GardenAtmosphere>();
            atmosphere.weather = root.AddComponent<GardenAirWeather>();
            atmosphere.fireflies = root.AddComponent<GardenFireflies>();
            atmosphere.Apply();
            break;
        }
    }

    internal void Select(Mode mode, bool remember = true)
    {
        if (selected == mode) return;
        selected = mode;
        Apply();
        if (!remember) return;
        PlayerPrefs.SetInt(Preference, (int)mode);
        PlayerPrefs.Save();
    }

    private void Apply()
    {
        int weatherMode = selected is Mode.Mist or Mode.Rain ? (int)selected : 0;
        weather.SetWeather(weatherMode);
        fireflies.SetFireflies(selected == Mode.Fireflies);
    }
}
