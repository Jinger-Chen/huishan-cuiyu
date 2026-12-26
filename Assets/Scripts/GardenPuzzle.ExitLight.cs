using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GardenPuzzle
{
    private Material exitLight;
    private Transform exitThreshold, secondThreshold;
    private float exitIllumination;

    // Use this visit's actual path gates. In particular, visiting the rear grotto
    // early, or moving the sun off the cave steps, must not promise an exit.
    private bool ExitPathOpen => Chapter switch
    {
        0 => TerraceOpen && visibleWater == WaterLayer.Falls && !unveilingWater,
        1 => EastStepsReady,
        2 => PoetryExitOpen && !growingIsland,
        3 => islandStage == 3 && keeperSpoken && CaveStairsReady,
        _ => false
    };

    private void BuildExitLight()
    {
        var shader = Shader.Find("Huishan/Exit Light");
        var box = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        if (!box || !shader || !shader.isSupported)
        {
            Debug.LogError("Missing exit light shader or volume mesh.");
            return;
        }
        View.depthTextureMode |= DepthTextureMode.Depth;
        exitLight = new Material(shader) { name = "出口 · 透光" };

        // Local +Z points into the passage. The origin sits on the sill, which
        // can be well in front of the route's final (hidden) stop.
        Transform Sill(string label, Vector3 foot, Vector3 inward, float radius,
            float height, float approachSlope, LightCue dot, bool openAir = false)
        {
            // The reflected water camera has no depth texture and excludes layer 28.
            var volume = new GameObject("出口光 · " + label) { layer = 28 };
            volume.SetActive(false);
            var t = volume.transform;
            t.SetParent(transform, false);
            t.SetPositionAndRotation(foot + Vector3.up * (.36f * height), Quaternion.LookRotation(inward));
            t.localScale = new Vector3(3.2f * radius, 2.4f * height, 3.2f);
            volume.AddComponent<MeshFilter>().sharedMesh = box;
            var draw = volume.AddComponent<MeshRenderer>();
            draw.sharedMaterial = exitLight;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            draw.receiveShadows = false;
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Slope", approachSlope / height);
            properties.SetFloat("_OpenAir", openAir ? 1f : 0f);
            draw.SetPropertyBlock(properties);
            dot.Outline();
            return t;
        }

        switch (Chapter)
        {
            case 0:
                exitThreshold = Sill("瀑後", new(3.03f,1.59f,5.00f), Vector3.back, .48f,1.22f,-.50f,waterExitStep);
                waterCaveMouthDot.Outline();
                break;
            case 1:
                exitThreshold = Sill("東峰", stops[exit].position, new(.89f,0,-.46f), .49f,1.10f,.55f,fishTrailDots[exit]);
                break;
            case 2:
                exitThreshold = Sill("亭側", new(-1.06f,4.23f,2.78f), Vector3.right, .46f,1.57f,0,poetryExitCue,true);
                secondThreshold = Sill("背嵐", stops[RearMouth].position + Vector3.forward * .15f,
                    Vector3.back,.50f,1.34f,-.48f,rearDoor);
                break;
            case 3:
                exitThreshold = Sill("涵光", stops[exit].position, new(-.54f,0,.84f), .60f,1.32f,-.43f,caveFinalLanding);
                break;
        }
    }

    private void TickExitLight()
    {
        if (!exitLight) return;
        float target = ExitPathOpen ? 1 : 0;
        if (exitIllumination == target) return;
        exitIllumination = Mathf.MoveTowards(exitIllumination, target, Time.unscaledDeltaTime * (target > 0 ? 1.6f : 4f));
        bool lit = exitIllumination > 0;
        if (exitThreshold.gameObject.activeSelf != lit)
        {
            exitThreshold.gameObject.SetActive(lit);
            if (secondThreshold) secondThreshold.gameObject.SetActive(lit);
        }
        exitLight.SetFloat("_Reveal", Mathf.SmoothStep(0,1,exitIllumination));
    }
}
