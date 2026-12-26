using System;
using System.IO;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class GardenBuilder
{
    private const string Source = "Assets/GardenData/";
    private const string Output = "Assets/Scenes/";
    [Serializable] private class ViewData { public float[] position, forward, up; public float width; }
    [Serializable] private class Part { public string name; public float[] position, color; }
    [Serializable] private class ChickenData { public Part[] parts; }
    private static readonly Vector3[] OrbitCenters = {
        new(.7f, 1.9f, 1.2f), new(.15f, 1.35f, .8f),
        new(-.15f, 1.85f, .6f), new(.1f, 2.5f, 1.1f)
    };
    private static readonly Vector3[] Starts = {
        new Vector3(-.13f,.64f,-2.88f), new Vector3(-3.16f,.86f,.42f),
        new Vector3(.89f,.37f,-4.76f), new Vector3(.98f,.26f,-4.28f)
    };
    private static readonly Vector2[][] Checkpoints = {
        new[] { new Vector2(-1.3f,-2.88f), new Vector2(.55f,-2.88f) },
        new[] { new Vector2(-1f,.42f), new Vector2(1.4f,.42f), new Vector2(3.1f,.42f) },
        new[] { new Vector2(1.04f,-4.32f), new Vector2(1.06f,-3.93f) },
        new[] { new Vector2(.98f,-3.92f), new Vector2(.98f,-4.59f) }
    };
    private const string CaveRock = "Rock | " + GardenCaveBuild.RearCliff;
    private const string CaveCollider = "Solid | " + GardenCaveBuild.RearCliff;
    private const string CaveStone = "Solid | 07 新建｜背岚短石梯与小山洞";
    private const string PoetryLandform = "07 寻诗径｜方塘与折径一体地貌 · 重建";
    private const string PoetrySideCliff = "07 新建｜寻诗径背山石阶";
    private const string PoetryRecess = "Solid | 07 重建｜岩室内壁与层理";
    private static bool IsPoetryFrontRock(string label) =>
        label == "Rock | " + PoetryLandform || label == "Rock | " + PoetrySideCliff ||
        label is "Rock | 07 重建｜寻诗径正面岩廊" or "Rock | 07 寻诗径｜透石松丘与岸边野草";

    private static Vector3 Point(float[] v) => new Vector3(v[0], v[1], v[2]);

    internal static void ReadMeshes(string file, Action<string, Mesh> add, bool color = false)
    {
        using var stream = File.OpenRead(Source + file + ".bytes");
        using var data = new BinaryReader(stream);
        while (stream.Position < stream.Length)
        {
            int nameSize = data.ReadInt32();
            int vertexCount = data.ReadInt32();
            int indexCount = data.ReadInt32();
            string label = Encoding.UTF8.GetString(data.ReadBytes(nameSize));
            var vertices = new Vector3[vertexCount];
            var indices = new int[indexCount];
            Color[] pigment = color ? new Color[vertexCount] : null;
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = new Vector3(data.ReadSingle(), data.ReadSingle(), data.ReadSingle());
                if (color) pigment[i] = new Color(data.ReadSingle(), data.ReadSingle(), data.ReadSingle(), 1);
            }
            for (int i = 0; i < indexCount; i++) indices[i] = data.ReadInt32();
            var mesh = new Mesh { name = label, indexFormat = vertexCount > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.vertices = vertices;
            mesh.triangles = indices;
            if (color) mesh.colors = pigment;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            add(label, mesh);
        }
    }

    private sealed class IslandOutline
    {
        private readonly List<Vector3> axes = new();
        private readonly List<Vector3> outer = new();
        private readonly List<float> distances = new();

        public IslandOutline()
        {
            for (int yaw = 0; yaw < 360; yaw += 30)
            {
                axes.Add(Quaternion.Euler(0, yaw, 0) * Vector3.right);
                foreach (int pitch in new[] { 15, 31, 47, 63 })
                {
                    Vector3 high = Quaternion.Euler(pitch, yaw, 0) * Vector3.up;
                    axes.Add(high);
                    axes.Add(-high);
                }
            }
            for (int i = 0; i < axes.Count; i++)
            {
                outer.Add(Vector3.zero);
                distances.Add(float.NegativeInfinity);
            }
        }

        public void Add(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            for (int i = 0; i < axes.Count; i++)
            {
                Vector3 axis = axes[i];
                foreach (Vector3 vertex in vertices)
                {
                    float score = Vector3.Dot(axis, vertex);
                    if (score <= distances[i]) continue;
                    distances[i] = score;
                    outer[i] = vertex;
                }
            }
        }

        public Vector3[] Points => outer.ToArray();
    }

    private static Material SaveMaterial(string directory, string name, string shader)
    {
        var material = new Material(Shader.Find(shader)) { name = name };
        AssetDatabase.CreateAsset(material, directory + "/" + name + ".mat");
        return material;
    }

    private static GameObject Quad(string name, Material material)
    {
        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = name;
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.GetComponent<Renderer>().sharedMaterial = material;
        return quad;
    }

    [MenuItem("Garden/Generate scenes")]
    public static void Generate()
    {
        AssetDatabase.DeleteAsset("Assets/Scenes");
        AssetDatabase.DeleteAsset("Assets/Generated");
        AssetDatabase.CreateFolder("Assets", "Scenes");
        AssetDatabase.CreateFolder("Assets", "Generated");
        var terrain = SaveMaterial("Assets/Generated", "Island stone and foliage", "Huishan/Island");
        var shoreStone = AssetDatabase.LoadAssetAtPath<Material>(ArchitectureLook.ShoreStone);
        var porcelain = new Dictionary<ArchitectureLook.Part, Material>();
        foreach (ArchitectureLook.Part part in Enum.GetValues(typeof(ArchitectureLook.Part)))
            porcelain[part] = AssetDatabase.LoadAssetAtPath<Material>(ArchitectureLook.Asset(part));
        var rock = SaveMaterial("Assets/Generated", "Emerald cliffs and bright facets", "Huishan/Island");
        rock.SetFloat("_Relief", .10f);
        rock.SetFloat("_Crest", .27f);
        rock.SetFloat("_JadeGlow", .36f);
        var waterfallRock = SaveMaterial("Assets/Generated", "Water-polished cliff", "Huishan/Island");
        waterfallRock.CopyPropertiesFromMaterial(rock);
        waterfallRock.SetFloat("_WaterfallBed", 1);
        var poetryRock = SaveMaterial("Assets/Generated", "Poetry Path shaded rock", "Huishan/Island");
        poetryRock.CopyPropertiesFromMaterial(rock);
        poetryRock.SetFloat("_CaveShade", 1);
        var frontRock = SaveMaterial("Assets/Generated", "Poetry Path sunlit cliffs", "Huishan/Island");
        frontRock.CopyPropertiesFromMaterial(poetryRock);
        frontRock.SetFloat("_PoetryCliffs", 1);
        var amber = SaveMaterial("Assets/Generated", "Poetry Path warm recesses", "Huishan/Island");
        amber.CopyPropertiesFromMaterial(terrain);
        amber.SetFloat("_AmberRecess", 1);
        var fish = SaveMaterial("Assets/Generated", "Luminous fish of Zhiyu Bridge", "Huishan/Island");
        fish.SetFloat("_FishGlow", 1.28f);
        var glow = SaveMaterial("Assets/Generated", "Lanterns and glints", "Huishan/Island");
        glow.SetFloat("_Relief", .62f);
        var motes = SaveMaterial("Assets/Generated", "Floating particles around luminous objects", "Huishan/ObjectMotes");
        motes.SetFloat("_Brightness",1.22f);
        var fall = SaveMaterial("Assets/Generated", "Falling water", "Huishan/Falls");
        var night = SaveMaterial("Assets/Generated", "Night sky", "Huishan/Night");
        var contact = SaveMaterial("Assets/Generated", "Contact shadow", "Garden/Contact");
        var chicken = JsonUtility.FromJson<ChickenData>(File.ReadAllText(Source+"Chicken.json"));
        var paths = new EditorBuildSettingsScene[4];

        for (int i = 0; i < paths.Length; i++)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string name = "Garden" + i;
            string folder = "Assets/Generated/" + name;
            AssetDatabase.CreateFolder("Assets/Generated", name);
            var viewData = JsonUtility.FromJson<ViewData>(File.ReadAllText(Source + name + ".json"));
            var camera = new GameObject("Orbit camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.SetPositionAndRotation(Point(viewData.position), Quaternion.LookRotation(Point(viewData.forward), Point(viewData.up)));
            camera.orthographic = true;
            camera.orthographicSize = viewData.width / 3.2f;
            camera.nearClipPlane = .1f;
            camera.farClipPlane = 150;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.008f,.012f,.035f);
            camera.allowHDR = true;
            var halo = camera.gameObject.AddComponent<GardenGlow>();
            halo.Bind(Shader.Find("Hidden/Huishan/SelectiveGlow"));
            halo.strength = i == 0 ? .66f : .48f;
            camera.allowMSAA = true;
            camera.renderingPath = RenderingPath.Forward;

            var sky = Quad("Night sky · procedural", night);
            sky.layer = 28;
            sky.transform.SetParent(camera.transform, false);
            sky.transform.localPosition = Vector3.forward * 105;
            var orbit = camera.gameObject.AddComponent<GardenOrbit>();
            orbit.sky = sky.transform;
            orbit.islandCenter = OrbitCenters[i];
            orbit.overviewSize = camera.orthographicSize;

            var island = new GameObject("Garden · real-time island geometry");
            int meshNumber = 0;
            var outline = new IslandOutline();
            var luminousObjects = new List<GardenObjectMotes.Emitter>();
            var mineralCenters = new List<Vector3>();
            Material water = null;
            var liquidHeight = new[] { 1.390f, -.156f, .135f };
            var basins = new[] { new Vector4(4.25f, .35f, 2.25f, 2.07f),
                new Vector4(-.28f, -.83f, 4.61f, 3.61f), new Vector4(-3.46f, -3.32f, 2.42f, 1.89f) };
            if (i < liquidHeight.Length)
            {
                water = SaveMaterial(folder, "Clear garden pool", "Huishan/Water");
                water.SetVector("_Basin", basins[i]);
                water.SetFloat("_Surface", liquidHeight[i]);
                if (i == 1) water.SetFloat("_ShoreGlow", 0);
                if (i == 0) water.SetVector("_Impact", new Vector4(3.05f, 1.39f, 1.93f, .48f));
                camera.gameObject.AddComponent<GardenWaterCapture>().surfaceY = liquidHeight[i];
            }
            ReadMeshes("Orbit" + i, (label, mesh) =>
            {
                if (i == 0 && label == "Solid | 水乐亭｜落泉薄沫和静水")
                {
                    UnityEngine.Object.DestroyImmediate(mesh);
                    return;
                }
                if (i == 2 && label == CaveRock) GardenCaveBuild.ShapeOpening(mesh);
                if (i == 2 && label == CaveStone) GardenCaveStoneFinish.Apply(mesh);
                AssetDatabase.CreateAsset(mesh, $"{folder}/Surface-{meshNumber++}.asset");
                var piece = new GameObject(label);
                piece.transform.SetParent(island.transform, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                bool liquid = label.StartsWith("Water") || label.StartsWith("Fall");
                if (label.StartsWith("Water"))
                {
                    piece.layer = 4;
                    GardenShoreBuild.Bake(folder,mesh,water);
                }
                ArchitectureLook.Part? architecturePart = ArchitectureLook.Identify(label);
                bool usePorcelain = architecturePart.HasValue &&
                    (i != 1 || ArchitectureLook.IsZhiyuGlow(label));
                renderer.sharedMaterial = label.StartsWith("Water") ? water : label.StartsWith("Fall") ? fall :
                    i == 1 && (ArchitectureLook.IsShoreStone(label) || label.StartsWith("Glow") || label.StartsWith("Fish")) ? shoreStone :
                    label.StartsWith("Glow") ? glow : label.StartsWith("Fish") ? fish :
                    i == 0 && label.StartsWith("Rock | 05.2 ") ? waterfallRock :
                    usePorcelain ? porcelain[architecturePart.Value] :
                    i == 2 && IsPoetryFrontRock(label) ? frontRock :
                    i == 2 && label == PoetryRecess ? amber :
                    label.StartsWith("Rock") ? (i == 2 ? poetryRock : rock) : terrain;
                renderer.shadowCastingMode = liquid || label.StartsWith("Glow") || label.StartsWith("Fish")
                    ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = !liquid;
                if (i == 1 && label.StartsWith("Glow")) renderer.enabled = false;
                if (!liquid && !label.StartsWith("Glow")) outline.Add(mesh);
                GardenMoteLayout.Collect(mesh,label,luminousObjects,mineralCenters);
            }, color: true);
            orbit.outline = outline.Points;

            var ground = new GameObject("Garden · original collision mesh");
            ReadMeshes(name, (label, mesh) =>
            {
                if (label.StartsWith("Decor")) { UnityEngine.Object.DestroyImmediate(mesh); return; }
                if (i == 2 && label == CaveCollider) GardenCaveBuild.ShapeOpening(mesh);
                AssetDatabase.CreateAsset(mesh, $"{folder}/Collision-{meshNumber++}.asset");
                var piece = new GameObject(label);
                piece.transform.SetParent(ground.transform, false);
                if (label.StartsWith("Water")) piece.layer = 4;
                piece.AddComponent<MeshCollider>().sharedMesh = mesh;
            });

            var actor = new GameObject("方块小鸡");
            actor.layer = 2;
            orbit.walker = actor.transform;
            actor.transform.position = Starts[i];
            var capsule = actor.AddComponent<CharacterController>();
            capsule.height = .65f;
            capsule.center = new Vector3(0,.325f,0);
            capsule.radius = .17f;
            capsule.skinWidth = .025f;
            capsule.stepOffset = .255f;
            capsule.slopeLimit = 52;
            capsule.minMoveDistance = 0;

            var body = new GameObject("Walking animation").transform;
            body.SetParent(actor.transform, false);
            body.localScale = Vector3.one * .41f;
            var behavior = actor.AddComponent<ChickenWalk>();
            behavior.body = body;
            ReadMeshes("Chicken", (label, mesh) =>
            {
                Part data = Array.Find(chicken.parts, part => part.name == label);
                AssetDatabase.CreateAsset(mesh, $"{folder}/Chicken-{meshNumber++}.asset");
                Material material = SaveMaterial(folder, label, "Standard");
                var color = data.color;
                material.color = new Color(color[0], color[1], color[2]).gamma;
                material.SetFloat("_Glossiness", .23f);
                var part = new GameObject(label);
                part.transform.SetParent(body, false);
                Vector3 position = Point(data.position);
                part.transform.localPosition = new Vector3(-position.x, position.y, -position.z);
                part.transform.localRotation = Quaternion.Euler(0,180,0);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = material;
                if (label == "左脚爪") behavior.leftFoot = part.transform;
                if (label == "右脚爪") behavior.rightFoot = part.transform;
            });

            var shadow = Quad("Ground contact", contact);
            shadow.transform.rotation = Quaternion.Euler(90, 0, 0);
            shadow.transform.localScale = new Vector3(.56f,.48f,1);
            behavior.contact = shadow.transform;
            behavior.view = camera;
            behavior.garden = i;
            behavior.fullSize = camera.orthographicSize;
            behavior.spawn = Starts[i];
            behavior.checkpoints = Checkpoints[i];

            GardenPuzzleLayout.Add(behavior, i, folder, motes);
            camera.gameObject.AddComponent<AudioListener>();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.49f,.54f,.66f);
            var key = new GameObject("Soft moonlight · chicken").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(.83f,.92f,1);
            key.intensity = .91f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = .65f;
            key.shadowBias = .04f;
            key.shadowNormalBias = .18f;
            key.transform.rotation = Quaternion.LookRotation(new Vector3(.44f,-.62f,.65f), Vector3.up);
            var fill = new GameObject("Warm bounce · chicken").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(.70f,.79f,1);
            fill.intensity = .46f;
            fill.transform.rotation = Quaternion.Euler(21,137,0);

            if (i == 0)
            {
                var flow = SaveMaterial(folder, "Spring · rock channel water", "Huishan/Spring");
                flow.SetVector("_Vent", new Vector4(.51f,.67f,0,0));
                GardenSpringBuild.Add(folder,terrain,flow);
                AddFallLight("Spring eye · light in the hollow", new Vector3(2.93f,6.30f,3.88f),1.12f,1.54f);
                var sparks = new GameObject("泉流 · 涌泉、落瀑、溅光").AddComponent<GardenWaterSparks>();
                sparks.gameObject.layer = 4;
                sparks.Bind(SaveMaterial(folder, "Spring stream particles", "Huishan/WaterSparks"));
                AddFallLight("Waterfall · green spill", new Vector3(3.10f, 3.55f, 1.94f), 1.65f, .78f);
                AddFallLight("Waterfall · light at the pool", new Vector3(3.05f, 1.56f, 1.93f), 1.46f, 1.12f);
            }
            if (i == 3)
            {
                var caveLight = new GameObject("Cool light inside Hanguang Cave").AddComponent<Light>();
                caveLight.type = LightType.Point;
                caveLight.transform.position = new Vector3(-1.50f, 4.72f, 4.22f);
                caveLight.color = new Color(.48f, .83f, 1f);
                caveLight.range = 2.1f;
                caveLight.intensity = 1.65f;
                luminousObjects.Add(GardenMoteLayout.Cave(caveLight.transform.position));
            }
            if (i != 1) GardenObjectMotes.Attach(island.transform,motes,luminousObjects.ToArray());

            string[] sceneNames = { "05 水乐亭", "06 知鱼桥", "07 寻诗径", "08 涵光洞" };
            string path = Output + sceneNames[i] + ".unity";
            PaperWalkerImport.Place(island.transform, i);
            GardenPlanting.Place(i,island.transform,ground.transform);
            EditorSceneManager.SaveScene(scene, path);
            paths[i] = new EditorBuildSettingsScene(path, true);
        }

        EditorBuildSettings.scenes = paths;
        EditorSceneManager.OpenScene(paths[0].path);
        PlayerSettings.productName = "Huishan Geometric Caves";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "cn.huishan.geometriccaves");
        PlayerSettings.companyName = "Huishan";
        PlayerSettings.defaultScreenWidth = 1440;
        PlayerSettings.defaultScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.macRetinaSupport = true;
        QualitySettings.antiAliasing = 8;
        QualitySettings.shadows = ShadowQuality.All;
        QualitySettings.shadowResolution = ShadowResolution.High;
        QualitySettings.shadowCascades = 4;
        QualitySettings.shadowDistance = 48;
        QualitySettings.pixelLightCount = 4;
        AssetDatabase.SaveAssets();
    }

    private static void AddFallLight(string label, Vector3 position, float distance, float power)
    {
        var light = new GameObject(label).AddComponent<Light>();
        light.type = LightType.Point;
        light.transform.position = position;
        light.color = new Color(.765f, .973f, .29f);
        light.range = distance;
        light.intensity = power;
    }

    public static void BuildMac()
    {
        Generate();
        string[] args = Environment.GetCommandLineArgs();
        int output = Array.IndexOf(args, "-garden-build");
        string path = output >= 0 && output + 1 < args.Length ? args[output+1]
            : Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Huishan Geometric Caves.app"));
        // Keep the shipped product name, so a regenerated build is still the
        // same 惠山 app the rest of the pipeline expects.
        PlayerSettings.productName = "Huishan Light Guide";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "cn.huishan.waterstages");
        PlayerSettings.SetArchitecture(UnityEditor.Build.NamedBuildTarget.Standalone, 1);
        var report = BuildPipeline.BuildPlayer(EditorBuildSettings.scenes, path, BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
    }
}
