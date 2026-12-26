using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // A seamless mono edit of the supplied alex_jauk-water-flow-sound-200050.mp3.
    private const string SpringAmbience = "HuishanAudio/SpringAmbience";
    private AudioSource springAudio, backSpringAudio;
    private float nextSpringCheck;
    private int springSample, backSpringSample;
    private bool springOutputChanged;

    // Pre-stretched offline with the original pitch. The high notes peak
    // 1.16 s (glissando) and 1.37 s (flourish) after the sound starts.
    private const float GlissandoPeak = 1.16f;
    private const float FlourishPeak = 1.37f;
    private AudioSource harpSource;
    private AudioClip harpRise, harpFlourish;
    private bool auditionFlourish, caveHarpPlayed;

    private void PrepareHarp()
    {
        harpRise = Resources.Load<AudioClip>("HuishanAudio/HarpGlissando");
        harpFlourish = Resources.Load<AudioClip>("HuishanAudio/HarpFlourish");
        if (!harpRise || !harpFlourish)
        {
            Debug.LogError("Missing stair harp effects");
            return;
        }
        harpSource = NewRouteAudioSource();
        harpSource.loop = false;
    }

    private void PlayHarp(AudioClip clip, float gain, string cue)
    {
        if (!harpSource || !clip) return;
        harpSource.Stop();
        harpSource.clip = clip;
        harpSource.volume = gain;
        harpSource.Play();
        if (verify && !filming) StartCoroutine(AuditHarp(clip, cue));
    }

    private void AuditionHarp()
    {
        if (!harpSource) return;
        if (growingIsland || unveilingWater || moving ||
            Chapter == 3 && caveStepState.Lit && !CaveStairsReady) return;
        PlayHarp(auditionFlourish ? harpFlourish : harpRise, .38f, "preview");
        ShowRouteFeedback(auditionFlourish ? "夢幻短奏" : "上行滑奏", harpSource.clip.length);
        auditionFlourish = !auditionFlourish;
    }

    private void TickCaveHarp(float dt)
    {
        if (!harpSource || caveRoadKept) return;
        // Ignore a quick sweep across the sensor. Re-arm only after the whole
        // flight has withdrawn, not on every small correction to the beam.
        float start = Mathf.Max(.10f, CaveReadyWeight - FlourishPeak / CaveStairRevealDuration);
        if (caveStepState.Lit && caveStepState.Weight >= start && !caveHarpPlayed)
        {
            caveHarpPlayed = true;
            PlayHarp(harpFlourish, .31f, "skylight");
        }
        else if (!caveStepState.Lit && caveHarpPlayed)
        {
            harpSource.volume = Mathf.MoveTowards(harpSource.volume, 0, dt * 2.4f);
            if (harpSource.volume == 0 && harpSource.isPlaying) harpSource.Stop();
            if (caveStepState.Weight == 0 && harpSource.volume == 0) caveHarpPlayed = false;
        }
    }

    private IEnumerator AuditHarp(AudioClip clip, string cue)
    {
        float expected = clip == harpRise ? 3.04f : 3.44f;
        if (Mathf.Abs(clip.length - expected) > .04f || !Mathf.Approximately(harpSource.pitch, 1f))
        { Fail($"Wrong stair tempo or pitch: {cue}"); yield break; }
        var samples = new float[1024];
        harpSource.GetOutputData(samples, 0);
        float peak = 0;
        int first = harpSource.timeSamples;
        for (int w = 0; w < 5; w++)
        {
            yield return new WaitForSecondsRealtime(.07f);
            if (harpSource.clip != clip || !harpSource.isPlaying) break;
            harpSource.GetOutputData(samples, 0);
            foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
        }
        if (clip.loadState != AudioDataLoadState.Loaded || harpSource.timeSamples <= first || peak < .0001f)
            Fail($"Silent harp: {cue} {clip.name}, peak {peak:F4}");
        else Debug.Log($"HARP {Chapter + 5} {cue}: {clip.name}, length={clip.length:F2} peak={peak:F4}");
    }

    private IEnumerator FirstSpringSound()
    {
        if (verify || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audio-proof") < 0)
            yield break;
        yield return new WaitForSecondsRealtime(2.6f);
        AuditionHarp();
    }

    private AudioSource NewRouteAudioSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.dopplerLevel = 0;
        return source;
    }

    private void LateUpdate()
    {
        // The water is a clue exclusive to the Sound riddle in the pavilion.
        if (Chapter == 0 && chicken && View && walkRails != null && !finished)
            TickSpringBed();
    }

    private void TickSpringBed()
    {
        if (!springAudio)
        {
            AudioClip clip = Resources.Load<AudioClip>(SpringAmbience);
            springAudio = NewRouteAudioSource();
            springAudio.clip = clip;
            springAudio.loop = true;
            springAudio.priority = 90;
            springAudio.volume = 0;

            if (clip)
            {
                AudioSettings.OnAudioConfigurationChanged += SpringAudioConfigurationChanged;
                RestartSpringLoop(springAudio, springSample);
                nextSpringCheck = Time.unscaledTime + .55f;
                backSpringAudio = NewRouteAudioSource();
                backSpringAudio.clip = clip;
                backSpringAudio.loop = true;
                backSpringAudio.volume = 0;
                backSpringSample = Mathf.RoundToInt(clip.samples * .37f);
                RestartSpringLoop(backSpringAudio, backSpringSample);
            }
            else Debug.LogError("The pond spring audio recording could not be loaded.");
        }
        if (!springAudio.clip) return;
        CheckSpringPlayback();

        Vector3 listener = chicken.transform.position;
        Vector3 pool = new(Mathf.Clamp(listener.x, 2.035f, 6.465f), 1.39f, Mathf.Clamp(listener.z, -1.685f, 2.385f));
        Vector3 toPool = pool - listener;
        const float falloff = 1.72f;
        float level = 1f / (1 + toPool.sqrMagnitude / (falloff * falloff));
        springAudio.volume = Mathf.Lerp(springAudio.volume, level, 1 - Mathf.Exp(-9f * Time.unscaledDeltaTime));
        float pan = .40f * Vector3.Dot(View.transform.right, toPool.normalized);
        springAudio.panStereo = Mathf.Lerp(springAudio.panStereo, pan, 1 - Mathf.Exp(-3f * Time.unscaledDeltaTime));

        if (!backSpringAudio) return;
        Vector3 toRock = WaterRockSpring - listener;
        float rockGain = .30f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.48f, 1.95f, toRock.magnitude)));
        backSpringAudio.volume = Mathf.Lerp(backSpringAudio.volume, rockGain, 1 - Mathf.Exp(-8f * Time.unscaledDeltaTime));
        float rockPan = .78f * Vector3.Dot(View.transform.right, toRock.normalized);
        backSpringAudio.panStereo = Mathf.Lerp(backSpringAudio.panStereo, rockPan, 1 - Mathf.Exp(-6f * Time.unscaledDeltaTime));
    }

    private void SpringAudioConfigurationChanged(bool _) => springOutputChanged = true;

    private void CheckSpringPlayback()
    {
        if (AudioListener.pause || Time.unscaledTime < nextSpringCheck) return;
        nextSpringCheck = Time.unscaledTime + .55f;
        bool rebind = springOutputChanged;
        springOutputChanged = false;
        CheckSpringLoop(springAudio, ref springSample, rebind);
        if (backSpringAudio) CheckSpringLoop(backSpringAudio, ref backSpringSample, rebind);
    }

    private static void CheckSpringLoop(AudioSource source, ref int lastSample, bool rebind)
    {
        int sample = source.timeSamples;
        if (rebind || !source.isPlaying || source.volume > .02f && sample == lastSample)
        {
            RestartSpringLoop(source, sample > 0 ? sample : lastSample);
            sample = source.timeSamples;
        }
        lastSample = sample;
    }

    private static void RestartSpringLoop(AudioSource source, int sample)
    {
        source.Stop();
        source.timeSamples = Mathf.Clamp(sample, 0, source.clip.samples - 1);
        source.Play();
    }

    private IEnumerator AuditPondPlayback()
    {
        if (!springAudio || !springAudio.clip || springAudio.clip.loadState != AudioDataLoadState.Loaded ||
            !springAudio.loop || !springAudio.isPlaying)
        {
            Fail("The supplied pond recording is not loaded and looping");
            yield break;
        }

        // Read the player mix with other voices muted so music or step cues cannot mask a missing loop.
        AudioSource[] otherVoices = { GardenMusic.Playback, backSpringAudio, audioSource, harpSource };
        var previouslyMuted = new bool[otherVoices.Length];
        for (int i = 0; i < otherVoices.Length; i++)
        {
            if (!otherVoices[i]) continue;
            previouslyMuted[i] = otherVoices[i].mute;
            otherVoices[i].mute = true;
        }

        var output = new float[1024];
        float energy = 0;
        int windows = 0;
        bool advancing = false;
        try
        {
            AudioListener.GetOutputData(output, 0);
            springAudio.Stop();
            SpringAudioConfigurationChanged(true);
            float deadline = Time.unscaledTime + 1.4f;
            while (!springAudio.isPlaying && Time.unscaledTime < deadline) yield return null;
            if (springAudio.isPlaying)
            {
                int sample = springAudio.timeSamples;
                int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
                for (int window = 0; window < 5; window++)
                {
                    yield return new WaitForSecondsRealtime(.083f);
                    for (int i = 0; i < channels; i++)
                    {
                        AudioListener.GetOutputData(output, i);
                        foreach (float value in output) energy += value * value;
                        windows++;
                    }
                }
                advancing = springAudio.isPlaying && springAudio.timeSamples != sample;
            }
        }
        finally
        {
            for (int i = 0; i < otherVoices.Length; i++)
                if (otherVoices[i]) otherVoices[i].mute = previouslyMuted[i];
        }

        float rms = Mathf.Sqrt(energy / (Mathf.Max(1, windows) * output.Length));
        Debug.Log($"GARDEN POND MIX {Chapter + 5}: {springAudio.clip.name}, gain {springAudio.volume:F3}, " +
            $"isolated RMS {rms:F4}, restarting and advancing {advancing}");
        if (!advancing || rms < .014f) Fail("The pond loop did not return an audible signal after interruption");
    }

    private void DisposeRouteSounds()
    {
        AudioSettings.OnAudioConfigurationChanged -= SpringAudioConfigurationChanged;
    }
}
