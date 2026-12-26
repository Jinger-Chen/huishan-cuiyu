using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed partial class GardenPuzzle
{
    // Command-line portrait pass. It deliberately uses the live game scene so
    // the Paper Walker shader, its two socket lights and the procedural night
    // sky are the same ones used by the game.
    private IEnumerator CaptureGuardianPortraits(string directory)
    {
        Directory.CreateDirectory(directory);
        GameObject actor = null;
        foreach (Transform candidate in Resources.FindObjectsOfTypeAll<Transform>())
        {
            if (candidate.gameObject.scene == gameObject.scene && candidate.name == KeeperModels[Chapter])
            {
                actor = candidate.gameObject;
                break;
            }
        }
        // Chapter 05 and the early stages of the later scenes keep the keeper
        // under a hidden growing island. Activate only its ancestor chain. The
        // renderer pass below still removes every other visible mesh.
        for (Transform parent = actor ? actor.transform : null; parent; parent = parent.parent)
            parent.gameObject.SetActive(true);
        if (!actor || !actor.TryGetComponent(out Renderer body) || !viewRig)
        {
            Debug.LogError("GUARDIAN PORTRAIT FAILED: missing keeper, renderer or orbit camera");
            Application.Quit(2);
            yield break;
        }
        body.enabled = true;

        var hidden = new List<Renderer>();
        foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            bool isSky = renderer.transform.IsChildOf(View.transform) &&
                renderer.gameObject.name.StartsWith("Night sky", StringComparison.Ordinal);
            if (renderer.transform.IsChildOf(actor.transform) || isSky)
                continue;
            if (!renderer.enabled) continue;
            renderer.enabled = false;
            hidden.Add(renderer);
        }

        Material originalBodyMaterial = body.sharedMaterial;
        Material portraitBodyMaterial = new Material(originalBodyMaterial)
        {
            name = "PaperWalker · portrait exposure"
        };
        // Keep the shipped material and lights untouched, while letting the
        // night sky read through the authored paper layers and ribbons.
        portraitBodyMaterial.SetFloat("_Opacity", .50f);
        portraitBodyMaterial.SetFloat("_InnerLight", .18f);
        portraitBodyMaterial.SetColor("_LightColor", new Color(.28f, .66f, .72f, 1f));
        body.sharedMaterial = portraitBodyMaterial;
        var keeperLamps = actor.GetComponentsInChildren<Light>(true);
        var lampIntensities = new float[keeperLamps.Length];
        for (int i = 0; i < keeperLamps.Length; i++)
        {
            lampIntensities[i] = keeperLamps[i].intensity;
            keeperLamps[i].intensity *= .42f;
        }
        GardenGlow glow = View.GetComponent<GardenGlow>();
        float originalGlow = glow ? glow.strength : 0;
        if (glow) glow.strength = Mathf.Min(originalGlow, .20f);

        // The existing audit angles point at each keeper's authored front. Four
        // offsets make the resulting set useful for checking the silhouette.
        float baseYaw = Chapter switch { 0 => 50, 1 => 70, 2 => 58, _ => 13 };
        float[] offsets = { -42, -14, 14, 42 };
        string[] labels = { "左前", "正面", "右前", "侧后" };
        try
        {
            captureLandscape = true;
            for (int index = 0; index < offsets.Length; index++)
            {
                viewRig.SetKeeperView(body.bounds.center, body.bounds.size.y * .78f,
                    baseYaw + offsets[index], -8, true);
                yield return new WaitForSecondsRealtime(.92f);
                foreach (Renderer renderer in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                {
                    bool isSky = renderer.transform.IsChildOf(View.transform) &&
                        renderer.gameObject.name.StartsWith("Night sky", StringComparison.Ordinal);
                    if (renderer && renderer.enabled && !renderer.transform.IsChildOf(actor.transform) && !isSky)
                    {
                        renderer.enabled = false;
                        if (!hidden.Contains(renderer)) hidden.Add(renderer);
                    }
                }
                yield return CapturePoetryView(directory,
                    $"守境人_{Chapter + 5:D2}_{labels[index]}");
            }
            Debug.Log($"GUARDIAN PORTRAITS COMPLETE {Chapter + 5}: {offsets.Length} views");
        }
        finally
        {
            viewRig.ClearKeeperView();
            captureLandscape = false;
            // Scene transitions can destroy renderers that were hidden in the
            // previous scene before the coroutine's finally block runs.
            // Ignore those stale references while restoring the survivors.
            foreach (Renderer renderer in hidden)
                if (renderer) renderer.enabled = true;
            if (body) body.sharedMaterial = originalBodyMaterial;
            for (int i = 0; i < keeperLamps.Length; i++)
                if (keeperLamps[i]) keeperLamps[i].intensity = lampIntensities[i];
            if (glow) glow.strength = originalGlow;
            Destroy(portraitBodyMaterial);
        }

        if (Chapter < 3)
        {
            SceneManager.LoadScene(Chapter + 1);
            yield break;
        }
        Application.Quit();
    }
}
