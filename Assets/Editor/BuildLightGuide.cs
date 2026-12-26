using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildLightGuide
{
    [MenuItem("Garden/Build light guide for Mac")]
    public static void Mac()
    {
        string[] args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-garden-build");
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds"));
        string path = output >= 0 && output + 1 < args.Length ? args[output + 1]
            : Path.Combine(root, "Huishan Light Guide.app");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var target = UnityEditor.Build.NamedBuildTarget.Standalone;
        PlayerSettings.productName = "Huishan Light Guide";
        PlayerSettings.SetApplicationIdentifier(target, "cn.huishan.waterstages");
        PlayerSettings.SetArchitecture(target, 1);
        var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
        SerializedProperty included = graphics.FindProperty("m_AlwaysIncludedShaders");
        foreach (string name in new[] { "Huishan/Route Light", "Huishan/Exit Light", "Huishan/Distant Islands", "Huishan/Wayfinding Dot", "Huishan/Cave Light Fade", "Huishan/Air Weather", "Huishan/Fireflies", "Huishan/RockSpring", "Huishan/Architecture Glow", "Huishan/RiceGrain", "Hidden/Huishan/Island Growth" })
        {
            Shader shader = Shader.Find(name);
            if (!shader) throw new InvalidOperationException($"The {name} shader is missing.");
            bool found = false;
            for (int i = 0; i < included.arraySize; i++)
                found |= included.GetArrayElementAtIndex(i).objectReferenceValue == shader;
            if (found) continue;
            included.InsertArrayElementAtIndex(included.arraySize);
            included.GetArrayElementAtIndex(included.arraySize - 1).objectReferenceValue = shader;
        }
        graphics.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        if (!File.Exists(PaperWalkerImport.AssetPath)) PaperWalkerImport.Install();
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception(report.summary.result.ToString());
    }
}
