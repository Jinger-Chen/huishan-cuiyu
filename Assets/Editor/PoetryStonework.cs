using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PoetryStonework
{
    public static void BakeAndBuild()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/07 寻诗径.unity");
        var island = GameObject.Find("Garden · real-time island geometry").transform;
        var ground = GameObject.Find("Garden · original collision mesh").transform;
        // The four swimming fish are built by SpringPuzzleFish at runtime.
        var baked = island.Find("Solid | 07 方塘｜小鱼与游纹");
        if (baked) UnityEngine.Object.DestroyImmediate(baked.gameObject);
        GardenBuilder.ReadMeshes("Orbit2", (label, mesh) => Update(island, label, mesh, true), true);
        GardenBuilder.ReadMeshes("Garden2", (label, mesh) => Update(ground, label, mesh, false));
        var stair = island.Find("Solid | 07 重建｜山腰洞阶与石径").GetComponent<Renderer>();
        var exterior = island.Find("Solid | 07｜统一尺度石阶").GetComponent<Renderer>();
        if (!exterior.sharedMaterial) throw new InvalidOperationException("Missing stair stone");
        stair.sharedMaterial = exterior.sharedMaterial;
        Debug.Log($"GARDEN SHARED TREAD MATERIAL: {stair.sharedMaterial.name}");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        BuildLightGuide.Mac();
    }

    private static void Update(Transform root, string label, Mesh mesh, bool visible)
    {
        bool rearSteps = visible && label == "Solid | 07 新建｜背岚短石梯与小山洞";
        if (rearSteps) GardenCaveStoneFinish.Apply(mesh);
        if (!rearSteps && !label.Contains("07 重建｜") && !label.EndsWith("方塘与折径一体地貌 · 重建", StringComparison.Ordinal)
            && !label.EndsWith("07 新建｜寻诗径背山石阶", StringComparison.Ordinal))
        {
            UnityEngine.Object.DestroyImmediate(mesh);
            return;
        }
        Transform target = root.Find(label);
        Debug.Log($"Poetry island {label}: {mesh.triangles.Length / 3} triangles / visible {visible}");
        if (target != null)
        {
            Mesh original = visible ? target.GetComponent<MeshFilter>().sharedMesh
                : target.GetComponent<MeshCollider>().sharedMesh;
            EditorUtility.CopySerialized(mesh,original);
            EditorUtility.SetDirty(original);
            UnityEngine.Object.DestroyImmediate(mesh);
            return;
        }
        throw new InvalidOperationException("Missing island mesh " + label);
    }
}
