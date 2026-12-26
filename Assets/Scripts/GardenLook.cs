using System;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class GardenLook : MonoBehaviour
{
    private const string PreferencePrefix = "huishan.island-look.scene.";
    private const int Gold = 0, Blue = 1, Jade = 2, Sunlit = 3;
    private static readonly int Look = Shader.PropertyToID("_GardenLook");
    private static readonly int ArchitectureShadowSaturation = Shader.PropertyToID("_ArchitectureShadowSaturation");
    private static readonly string[] Labels = { "金秋", "藍晶", "青玉", "晴翠" };
    private static readonly int[] ChapterPalettes = { Sunlit, Jade, Gold, Blue };
    private static int manualPreview;
    private static bool audit;
    private static int selected;
    private string preference;
    internal static string Label => Labels[selected];
    internal static bool LightBackground => selected != Blue;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Setup()
    {
        string[] args = Environment.GetCommandLineArgs();
        audit = Array.IndexOf(args, "-garden-audit") >= 0;
        int index = Array.IndexOf(args, "-garden-look");
        manualPreview = index >= 0 && index + 1 < args.Length
            ? args[index + 1] switch { "gold" => Gold, "blue" => Blue, "jade" => Jade, "sunlit" => Sunlit, _ => -1 }
            : -1;
        SceneManager.sceneLoaded -= Bind;
        SceneManager.sceneLoaded += Bind;
    }

    private static void Bind(Scene scene, LoadSceneMode mode)
    {
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (!root.TryGetComponent<GardenOrbit>(out _)) continue;
            var look = root.AddComponent<GardenLook>();
            look.preference = PreferencePrefix + scene.name;
            int defaultPalette = DefaultPalette(scene.buildIndex);
            selected = manualPreview >= 0 ? manualPreview : audit ? defaultPalette :
                Mathf.Clamp(PlayerPrefs.GetInt(look.preference, defaultPalette), 0, Labels.Length - 1);
            // GardenPuzzle grows grass on the terrain of each visible stage.
            look.Apply();
            break;
        }
    }

    private static int DefaultPalette(int chapter) =>
        chapter >= 0 && chapter < ChapterPalettes.Length ? ChapterPalettes[chapter] : Sunlit;

    internal void SelectChapterPalette(int chapter)
    {
        selected = DefaultPalette(chapter);
        Apply();
    }

    internal void Cycle(bool remember = true)
    {
        selected = (selected + 1) % Labels.Length;
        if (remember && !audit && manualPreview < 0)
        {
            PlayerPrefs.SetInt(preference, selected);
            PlayerPrefs.Save();
        }
        Apply();
    }

    private void Apply()
    {
        Shader.SetGlobalFloat(Look, selected + 1);
        // All four gardens use the same stronger cyan separation for the
        // porcelain architecture, while keeping their own lighting palettes.
        Shader.SetGlobalFloat(ArchitectureShadowSaturation, 1.30f);
        bool warm = selected == Gold;
        bool blue = selected == Blue;
        bool sunlit = selected == Sunlit;
        RenderSettings.ambientLight = warm ? new Color(.69f,.59f,.60f)
            : blue ? new Color(.43f,.48f,.74f) : sunlit ? new Color(.54f,.55f,.42f) : new Color(.61f,.73f,.69f);
        foreach (Light light in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.gameObject.scene != gameObject.scene) continue;
            if (light.type == LightType.Directional)
            {
                bool key = light.name.StartsWith("Soft moonlight", StringComparison.Ordinal);
                light.color = key ? (warm || sunlit ? new Color(1,.91f,.77f) : blue ? new Color(.69f,.83f,1) : new Color(.91f,1,.90f))
                    : (warm ? new Color(.91f,.83f,1) : blue ? new Color(.36f,.66f,1) : new Color(.73f,.97f,1));
                light.intensity = key ? (sunlit ? 1.2f : warm ? .98f : .83f) : (blue ? .48f : .33f);
                if (key) light.shadowStrength = blue || sunlit ? .65f : .48f;
            }
            else if (light.name.StartsWith("Waterfall", StringComparison.Ordinal) ||
                     light.name.StartsWith("Spring eye", StringComparison.Ordinal))
                light.color = warm ? new Color(.68f,.96f,.84f) : blue ? new Color(.22f,.78f,1) : new Color(.46f,1,.80f);
        }
        if (TryGetComponent(out GardenGlow glow)) glow.strength = warm ? .27f : blue ? .84f : .49f;
    }
}
