using UnityEngine;

internal sealed class GardenMusic : MonoBehaviour
{
    private const string Preference = "huishan.light-guide.music";
    private const float Volume = .17f;
    private const float CaveVolume = .13f;
    private static GardenMusic active;
    private float chapterVolume;
    private AudioSource source;
    private bool musicEnabled, paused, audit, rememberPreference;

    internal static bool DebugMuted => active && active.source && active.source.mute;
    internal static bool IsEnabled => active && active.musicEnabled;
    internal static AudioSource Playback => active ? active.source : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() => active = null;

    internal static void Enter(bool audit, bool freshPreview, bool quietCave)
    {
        float target = quietCave ? CaveVolume : Volume;
        if (active)
        {
            active.chapterVolume = target;
            return;
        }
        AudioClip score = Resources.Load<AudioClip>("Audio/HuishanGardenLoop");
        if (!score)
        {
            Debug.LogError("Huishan background music could not be loaded.");
            return;
        }

        var root = new GameObject("園中配樂");
        DontDestroyOnLoad(root);
        active = root.AddComponent<GardenMusic>();
        active.chapterVolume = target;
        active.Bind(score, audit, freshPreview);
    }

    internal static void Toggle()
    {
        if (!active || DebugMuted) return;
        active.musicEnabled = !active.musicEnabled;
        if (!active.rememberPreference) return;
        PlayerPrefs.SetInt(Preference, active.musicEnabled ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void Bind(AudioClip score, bool audited, bool freshPreview)
    {
        audit = audited;
        string[] args = System.Environment.GetCommandLineArgs();
        bool recording = audit && System.Array.IndexOf(args, "-garden-record-chapters") >= 0;
        bool muteForDebug = (audit && !recording) || freshPreview || Application.isEditor ||
            System.Array.IndexOf(args, "-garden-mute-music") >= 0;
        rememberPreference = !muteForDebug && !recording;
        musicEnabled = !muteForDebug && (recording || PlayerPrefs.GetInt(Preference, 1) != 0);

        source = gameObject.AddComponent<AudioSource>();
        source.mute = muteForDebug;
        source.clip = score;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0;
        source.dopplerLevel = 0;
        source.priority = 180;
        source.volume = 0;
        if (musicEnabled) source.Play();
        if (audit) Debug.Log($"GARDEN MUSIC: {score.name}, {score.length:F1}s, {score.channels} channels, enabled={musicEnabled}");
    }

    private void Update()
    {
        if (!audit && Input.GetKeyDown(KeyCode.M)) Toggle();

        if (musicEnabled && !source.isPlaying)
        {
            if (paused) source.UnPause();
            else source.Play();
            paused = false;
        }

        float destination = musicEnabled ? chapterVolume : 0;
        source.volume = Mathf.MoveTowards(source.volume, destination, .24f * Time.unscaledDeltaTime);
        if (!musicEnabled && source.volume == 0 && source.isPlaying)
        {
            source.Pause();
            paused = true;
        }
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }
}
