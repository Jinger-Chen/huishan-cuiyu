using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private enum RouteSound { Stone = 0, Wind = 1, Terraces = 2, Test = 3 }

    // A seamless mono edit of the supplied alex_jauk-water-flow-sound-200050.mp3.
    private const string SpringAmbience = "HuishanAudio/SpringAmbience";
    private readonly AudioClip[] routeSounds = new AudioClip[(int)RouteSound.Test + 1];
    private AudioSource routeAudio, springAudio, backSpringAudio;
    private Vector3 routeAudioPosition;
    private float nextGuideAt, nextSpringCheck;
    private int guideStage = -1, routePlayback, springSample, backSpringSample;
    private bool routeAudioProof, testSoundPlaying, springOutputChanged, auditPondOutput;

    // These are short interaction cues. Keep the music loop, the stone impacts
    // and the harp on separate voices so they cannot interrupt one another.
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
        nextGuideAt = Mathf.Max(nextGuideAt, Time.unscaledTime + clip.length + .15f);
        if (verify && !filming) StartCoroutine(AuditHarp(clip, cue));
    }

    private void AuditionHarp()
    {
        if (!harpSource) { TestRouteSound(); return; }
        if (growingIsland || unveilingWater || moving ||
            Chapter == 3 && caveStepState.Lit && !CaveStairsReady) return;
        PlayHarp(auditionFlourish ? harpFlourish : harpRise, .38f, "preview");
        ShowRouteFeedback(auditionFlourish ? "夢幻短奏" : "上行滑奏", 2.4f);
        auditionFlourish = !auditionFlourish;
    }

    private void TickCaveHarp(float dt)
    {
        if (!harpSource || caveRoadKept) return;
        // Ignore a quick sweep across the sensor. Re-arm only after the whole
        // flight has withdrawn, not on every small correction to the beam.
        if (caveStepState.Lit && caveStepState.Weight >= .10f && !caveHarpPlayed)
        {
            caveHarpPlayed = true;
            PlayHarp(harpFlourish, .31f, "skylight");
        }
        else if (!caveStepState.Lit && caveHarpPlayed)
        {
            harpSource.volume = Mathf.MoveTowards(harpSource.volume, 0, dt * 2.4f);
            if (harpSource.volume == 0) harpSource.Stop();
            if (caveStepState.Weight == 0 && harpSource.volume == 0) caveHarpPlayed = false;
        }
    }

    private IEnumerator AuditHarp(AudioClip clip, string cue)
    {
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
        TestRouteSound();
    }

    private void CreateRouteAudio()
    {
        routeAudio = NewRouteAudioSource();
        routeAudioProof = verify || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-garden-audio-proof") >= 0;
        if (routeAudioProof)
        {
            var warmup = new float[1024];
            AudioListener.GetOutputData(warmup, 0);
            if (AudioSettings.speakerMode != AudioSpeakerMode.Mono) AudioListener.GetOutputData(warmup, 1);
            Debug.Log($"GARDEN AUDIO DEVICE: {AudioSettings.speakerMode}, {AudioSettings.outputSampleRate} Hz, " +
                $"listener {AudioListener.volume:F2}, paused {AudioListener.pause}, audit {verify}");
        }
    }

    private AudioSource NewRouteAudioSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.dopplerLevel = 0;
        return source;
    }

    private void TestRouteSound()
    {
        if (AudioListener.pause) AudioListener.pause = false;
        if (AudioListener.volume <= .001f) AudioListener.volume = 1;
        if (audioSource) audioSource.mute = false;
        if (springAudio) springAudio.mute = false;
        if (backSpringAudio) backSpringAudio.mute = false;
        PlayRouteSound(RouteSound.Test, View.ViewportToWorldPoint(new Vector3(.5f, .5f, View.nearClipPlane + 1)));
    }

    private void PlayRouteSound(RouteSound sound, Vector3 position)
    {
        if (!routeAudio) CreateRouteAudio();
        if (testSoundPlaying && routeAudio.isPlaying && sound != RouteSound.Test) return;
        int index = (int)sound;
        if (!routeSounds[index]) routeSounds[index] = MakeRouteSound(sound);
        routeAudioPosition = position;
        testSoundPlaying = sound == RouteSound.Test;
        routeAudio.mute = false;
        routeAudio.volume = testSoundPlaying ? 1 : .88f;
        PanRouteSound();
        routeAudio.clip = routeSounds[index];
        routeAudio.Play();
        nextGuideAt = Mathf.Max(nextGuideAt, Time.unscaledTime + 4.6f);
        int playback = ++routePlayback;
        if (routeAudioProof) StartCoroutine(AuditRouteMix(routeAudio.clip, playback));
    }

    private IEnumerator AuditRouteMix(AudioClip clip, int playback)
    {
        var left = new float[1024];
        var right = new float[1024];
        bool stereo = AudioSettings.speakerMode != AudioSpeakerMode.Mono;
        float leftEnergy = 0, rightEnergy = 0, peak = 0;
        int windows = 0;
        for (int window = 0; window < 9; window++)
        {
            yield return new WaitForSecondsRealtime(.085f);
            if (!routeAudio.isPlaying || routePlayback != playback) break;
            AudioListener.GetOutputData(left, 0);
            if (stereo) AudioListener.GetOutputData(right, 1);
            for (int i = 0; i < left.Length; i++)
            {
                float r = stereo ? right[i] : left[i];
                leftEnergy += left[i] * left[i];
                rightEnergy += r * r;
                peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(left[i]), Mathf.Abs(r)));
            }
            windows++;
        }
        if (windows == 0) yield break;
        int frames = windows * left.Length;
        Debug.Log($"GARDEN AUDIO {Chapter + 5}: {clip.name}, pan {routeAudio.panStereo:F2}, " +
            $"L/R RMS {Mathf.Sqrt(leftEnergy / frames):F4}/{Mathf.Sqrt(rightEnergy / frames):F4}, peak {peak:F3}");
    }

    private float RoutePan(Vector3 position)
    {
        Vector3 projected = View.WorldToViewportPoint(position);
        return .80f * Mathf.Clamp((2f * projected.x - 1f) * 1.38f, -1f, 1f);
    }

    private void PanRouteSound()
    {
        routeAudio.panStereo = testSoundPlaying ? 0 : RoutePan(routeAudioPosition);
    }

    private void LateUpdate()
    {
        if (!chicken || !View || walkRails == null || finished || Chapter == 3) return;
        if (routeAudio && routeAudio.isPlaying) PanRouteSound();
        if (Chapter <= 1) TickSpringBed();
        if (auditPondOutput || GardenUiOpen || pointerCaptured || at < 0 || viewRig.FishEyeActive) return;

        int target = GuideStop(out RouteSound sound);
        if (target != guideStage)
        {
            guideStage = target;
            nextGuideAt = Mathf.Max(nextGuideAt, Time.unscaledTime + .32f);
        }
        if (Time.unscaledTime < nextGuideAt || routeAudio && routeAudio.isPlaying || target < 0) return;
        Vector3 anchor = RaisedStop(target, .13f);
        if (target != at)
        {
            WalkPlan route = PlanWalk(new WalkSpot(target));
            if (route == null || route.legs.Count == 0) return;
            WalkLeg next = route.legs[0];
            int landing = next.rail.Endpoint(next.end);
            if (landing >= 0) anchor = RaisedStop(landing, .10f);
        }
        PlayRouteSound(sound, anchor);
        nextGuideAt = Time.unscaledTime + 7.4f;
    }

    private int GuideStop(out RouteSound sound)
    {
        sound = RouteSound.Stone;
        if (growingIsland) return -1;
        switch (Chapter)
        {
            case 0:
                if (!solved || unveilingWater) return -1;
                if (at == station) return 2;
                if (!waterCoupletSolved)
                    return keeperSpoken && at == stamp && (waterMemories & 2) == 0 ? waterBack : stamp;
                if (!keeperSpoken) return stamp;
                return WaterCaveNextStop();
            case 1:
                if (!keeperSpoken) return observation;
                if (!solved) return station;
                return EastStepsReady ? FishTrailNext : stamp;
            case 2:
                sound = RouteSound.Wind;
                if (stamped && at == stamp) return exit;
                if ((poemObservations & ~Poems) != 0) return stamp;
                if (at == CloudShoulder) return CloudLookout;
                return at == 0 ? PoetryEntranceLook : -1;
            default: return -1;
        }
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
            }
            else Debug.LogError("The pond spring audio recording could not be loaded.");
            if (Chapter == 0 && clip)
            {
                backSpringAudio = NewRouteAudioSource();
                backSpringAudio.clip = clip;
                backSpringAudio.loop = true;
                backSpringAudio.volume = 0;
                backSpringSample = Mathf.RoundToInt(clip.samples * .37f);
                RestartSpringLoop(backSpringAudio, backSpringSample);
            }
        }
        if (!springAudio.clip) return;
        CheckSpringPlayback();

        Vector3 listener = chicken.transform.position;
        // Match each baked water surface rather than anchoring the recording to the camera.
        Vector3 pool = Chapter == 0
            ? new Vector3(Mathf.Clamp(listener.x, 2.035f, 6.465f), 1.39f, Mathf.Clamp(listener.z, -1.685f, 2.385f))
            : new Vector3(Mathf.Clamp(listener.x, -4.89f, 4.34f), -.156f, Mathf.Clamp(listener.z, -4.44f, 2.79f));
        Vector3 toPool = pool - listener;
        float falloff = Chapter == 0 ? 1.72f : 1.26f;
        float nearVolume = Chapter == 0 ? 1f : .86f;
        float level = nearVolume / (1 + toPool.sqrMagnitude / (falloff * falloff));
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
        AudioSource[] otherVoices = { GardenMusic.Playback, backSpringAudio, routeAudio, audioSource, harpSource };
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
        auditPondOutput = true;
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
            auditPondOutput = false;
            for (int i = 0; i < otherVoices.Length; i++)
                if (otherVoices[i]) otherVoices[i].mute = previouslyMuted[i];
        }

        float rms = Mathf.Sqrt(energy / (Mathf.Max(1, windows) * output.Length));
        Debug.Log($"GARDEN POND MIX {Chapter + 5}: {springAudio.clip.name}, gain {springAudio.volume:F3}, " +
            $"isolated RMS {rms:F4}, restarting and advancing {advancing}");
        if (!advancing || rms < .014f) Fail("The pond loop did not return an audible signal after interruption");
    }

    private static AudioClip MakeRouteSound(RouteSound sound)
    {
        const int rate = 24000;
        float duration = sound switch
        {
            RouteSound.Stone => 1.32f,
            RouteSound.Terraces => BridgeTerraces.SummitTime / TrailRevealSpeed + .38f,
            RouteSound.Test => 2.50f, _ => 1.58f
        };
        var samples = new float[Mathf.RoundToInt(rate * duration)];
        var random = new System.Random(4118 + (int)sound);
        float texture = 0, low = 0;
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            float grain = (float)(random.NextDouble() * 2 - 1);
            texture += (grain - texture) * .21f;
            low += (grain - low) * .038f;
            samples[i] = sound switch
            {
                RouteSound.Stone => .19f * (texture - low) * SoundEnvelope(t, .035f, 4.5f)
                    + .22f * Tap(t, 405) + .15f * Tap(t - .34f, 488) + .13f * Tap(t - .68f, 447),
                // Rock friction follows the mountain. Shift only the onsets of
                // the three knocks with the paving, preserving pitch and decay.
                RouteSound.Terraces => (.36f * low + .09f * texture) *
                    (SoundEnvelope(t,.25f,3.1f) + SoundEnvelope(t-.87f,.35f,2.7f) +
                     SoundEnvelope(t-1.88f,.30f,3.4f)) +
                    .17f * Tap(t-BridgeTerraces.SillTime / TrailRevealSpeed,293) +
                    .19f * Tap(t-BridgeTerraces.JoinTime / TrailRevealSpeed,245) +
                    .21f * Tap(t-BridgeTerraces.SummitTime / TrailRevealSpeed,208),
                RouteSound.Test => .36f * AuditionTone(t, 620) + .35f * AuditionTone(t - .55f, 825) +
                    .34f * AuditionTone(t - 1.18f, 1040) + .25f * AuditionTone(t - 1.69f, 825),
                _ => (1.20f * low + .35f * texture + .05f * Sine(t, 370 + 30 * t))
                    * (SoundEnvelope(t, .15f, 2.5f) + .72f * SoundEnvelope(t - .65f, .16f, 3.2f))
            } * Mathf.Clamp01((duration - t) / .075f);
        }

        if (sound == RouteSound.Terraces) return RouteClip("Bridge terraces",samples,rate,.054f,.34f);
        float level = sound switch { RouteSound.Test => .20f, RouteSound.Stone => .105f, _ => .16f };
        return RouteClip(sound.ToString(), samples, rate, level, sound == RouteSound.Stone ? .46f : .76f);
    }

    private static AudioClip RouteClip(string label, float[] samples, int rate, float targetRms, float peakLimit = .76f)
    {
        float energy = 0, peak = 0;
        foreach (float value in samples)
        {
            energy += value * value;
            peak = Mathf.Max(peak, Mathf.Abs(value));
        }
        float gain = Mathf.Min(targetRms / Mathf.Max(.001f, Mathf.Sqrt(energy / samples.Length)),
            peakLimit / Mathf.Max(.001f, peak));
        for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
        AudioClip clip = AudioClip.Create(label, samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static float AuditionTone(float t, float frequency) =>
        (Sine(t, frequency) + .22f * Sine(t, frequency * 2)) * SoundEnvelope(t, .018f, 3.7f);

    private static float Tap(float t, float frequency) =>
        (Sine(t, frequency) + .20f * Sine(t, frequency * 1.65f)) * SoundEnvelope(t, .020f, 12f);

    private static float SoundEnvelope(float t, float attack, float decay) =>
        t < 0 ? 0 : Mathf.Clamp01(t / attack) * Mathf.Exp(-Mathf.Max(0, t - attack) * decay);

    private static float Sine(float t, float frequency) => Mathf.Sin(t * frequency * 2 * Mathf.PI);

    private void DisposeRouteSounds()
    {
        AudioSettings.OnAudioConfigurationChanged -= SpringAudioConfigurationChanged;
        foreach (AudioClip clip in routeSounds)
            if (clip) Destroy(clip);
    }
}
