using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class CuiyuImport
{
    private const string Source = "Assets/Editor/Cuiyu.glb.bytes";
    private const string Output = "Assets/GardenData/Cuiyu";
    private const string Prefab = Output + "/Cuiyu.prefab";
    private const float BirdHeight = 1.04f;

#pragma warning disable 0649
    [Serializable] private class Model { public Node[] nodes; public Part[] meshes; public Surface[] materials; public Accessor[] accessors; public BufferView[] bufferViews; }
    [Serializable] private class Node { public string name; public int mesh; public int[] children; public float[] translation, rotation, scale; }
    [Serializable] private class Part { public Primitive[] primitives; }
    [Serializable] private class Primitive { public Attributes attributes; public int indices, material; }
    [Serializable] private class Attributes { public int POSITION, NORMAL; }
    [Serializable] private class Surface { public string name; public Pbr pbrMetallicRoughness; public float[] emissiveFactor; public Extensions extensions; }
    [Serializable] private class Pbr { public float[] baseColorFactor; public float metallicFactor, roughnessFactor; }
    [Serializable] private class Extensions { public Emission KHR_materials_emissive_strength; }
    [Serializable] private class Emission { public float emissiveStrength; }
    [Serializable] private class Accessor { public int bufferView, byteOffset, count, componentType; public string type; }
    [Serializable] private class BufferView { public int byteOffset, byteLength, byteStride; }
#pragma warning restore 0649

    private sealed class Geometry
    {
        public readonly List<Vector3> points = new(), normals = new();
        public readonly List<int> triangles = new();
    }

    private static Vector3 Vector(float[] a, Vector3 fallback) => a != null && a.Length == 3
        ? new Vector3(a[0], a[1], a[2]) : fallback;
    private static Color ColorFrom(float[] a) => new(a[0], a[1], a[2], a.Length == 4 ? a[3] : 1);

    private static void Import()
    {
        if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/GardenData", "Cuiyu");
        using var f = new BinaryReader(File.OpenRead(Source));
        if (f.ReadUInt32() != 0x46546c67 || f.ReadInt32() != 2 || f.ReadInt32() != f.BaseStream.Length)
            throw new InvalidDataException("Cuiyu must be a glTF 2 binary.");
        int n = f.ReadInt32();
        if (f.ReadUInt32() != 0x4e4f534a) throw new InvalidDataException("No GLB JSON.");
        var src = JsonUtility.FromJson<Model>(System.Text.Encoding.UTF8.GetString(f.ReadBytes(n)));
        n = f.ReadInt32();
        if (f.ReadUInt32() != 0x004e4942 || f.BaseStream.Position + n != f.BaseStream.Length)
            throw new InvalidDataException("No GLB mesh buffer.");
        long data = f.BaseStream.Position;
        if (src == null || src.nodes.Length == 0 || src.nodes[^1].name != "Cuiyu")
            throw new InvalidDataException("Cuiyu's root and authored pivots are required.");
        var materials = src.materials.Select((s, i) =>
        {
            string path = $"{Output}/Pigment-{i:D2}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.name = s.name;
            m.color = ColorFrom(s.pbrMetallicRoughness.baseColorFactor).gamma;
            m.SetFloat("_Metallic", s.pbrMetallicRoughness.metallicFactor);
            m.SetFloat("_Glossiness", 1 - s.pbrMetallicRoughness.roughnessFactor);
            if (s.emissiveFactor != null && s.emissiveFactor.Length == 3)
            {
                m.SetColor("_EmissionColor", (ColorFrom(s.emissiveFactor) * (s.extensions?.KHR_materials_emissive_strength?.emissiveStrength ?? 1)).gamma);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
            return m;
        }).ToArray();
        int Seek(int slot, int format, string type, int bytes)
        {
            var a = src.accessors[slot]; var v = src.bufferViews[a.bufferView];
            if (a.componentType != format || a.type != type || v.byteStride != 0 || a.byteOffset + bytes * a.count > v.byteLength)
                throw new InvalidDataException($"Unexpected GLB accessor {slot}.");
            f.BaseStream.Position = data + v.byteOffset + a.byteOffset;
            return a.count;
        }
        Vector3 Vertex() => new(-f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
        var root = new GameObject("翠羽 · Cuiyu");
        var grouped = new Dictionary<Transform, Dictionary<int, Geometry>>();
        var bounds = new Bounds();
        bool includes = false;
        void Visit(int index, Transform parent, Matrix4x4 baked)
        {
            var node = src.nodes[index];
            var pos = Vector(node.translation, Vector3.zero); pos.x = -pos.x;
            var q = node.rotation;
            var rot = q != null && q.Length == 4 ? new Quaternion(q[0], -q[1], -q[2], q[3]) : Quaternion.identity;
            var scale = Vector(node.scale, Vector3.one);
            if (node.children != null && node.children.Length != 0)
            {
                Transform joint = parent;
                if (node.name != "Cuiyu")
                {
                    joint = new GameObject(node.name).transform;
                    joint.SetParent(parent, false);
                    joint.localPosition = pos; joint.localRotation = rot; joint.localScale = scale;
                }
                foreach (int child in node.children) Visit(child, joint, Matrix4x4.identity);
                return;
            }
            var matrix = baked * Matrix4x4.TRS(pos, rot, scale);
            var normalMatrix = matrix.inverse.transpose;
            if (!grouped.TryGetValue(parent, out var byMaterial)) grouped.Add(parent, byMaterial = new());
            foreach (var p in src.meshes[node.mesh].primitives)
            {
                if (!byMaterial.TryGetValue(p.material, out var part)) byMaterial.Add(p.material, part = new());
                int offset = part.points.Count;
                int vertices = Seek(p.attributes.POSITION, 5126, "VEC3", 12);
                for (int i = 0; i < vertices; i++)
                {
                    var v = matrix.MultiplyPoint3x4(Vertex());
                    part.points.Add(v);
                    var world = parent.TransformPoint(v);
                    if (!includes) { bounds = new Bounds(world, Vector3.zero); includes = true; }
                    else bounds.Encapsulate(world);
                }
                if (Seek(p.attributes.NORMAL, 5126, "VEC3", 12) != vertices) throw new InvalidDataException("GLB normals.");
                for (int i = 0; i < vertices; i++) part.normals.Add(normalMatrix.MultiplyVector(Vertex()).normalized);
                bool indexed = src.accessors[p.indices].type == "SCALAR";
                int count = indexed ? Seek(p.indices, 5123, "SCALAR", 2) : vertices;
                if (count % 3 != 0) throw new InvalidDataException("Expected GLB triangles.");
                for (int i = 0; i < count; i += 3)
                {
                    int a = indexed ? f.ReadUInt16() : i;
                    int b = indexed ? f.ReadUInt16() : i + 1;
                    int c = indexed ? f.ReadUInt16() : i + 2;
                    part.triangles.Add(offset + a);
                    part.triangles.Add(offset + c);
                    part.triangles.Add(offset + b);
                }
            }
        }

        try
        {
            Visit(src.nodes.Length - 1, root.transform, Matrix4x4.identity);
            float factor = BirdHeight / bounds.size.y;
            foreach (var joint in grouped)
                foreach (var (pigment, part) in joint.Value)
                {
                    string name = $"{joint.Key.name}-{pigment:D2}";
                    string path = $"{Output}/{name}.asset";
                    Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                    bool exists = mesh;
                    if (exists) mesh.Clear(); else mesh = new Mesh();
                    mesh.name = name;
                    mesh.indexFormat = part.points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                    mesh.SetVertices(part.points); mesh.SetNormals(part.normals); mesh.SetTriangles(part.triangles, 0);
                    if (!exists) AssetDatabase.CreateAsset(mesh, path);
                    EditorUtility.SetDirty(mesh);
                    var piece = new GameObject(materials[pigment].name) { layer = 2 };
                    piece.transform.SetParent(joint.Key, false);
                    piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var renderer = piece.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = materials[pigment];
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            root.transform.GetChild(0).localPosition -= Vector3.up * bounds.min.y;
            // Scale the internal root; keep the prefab's instance transform canonical.
            var scaled = new GameObject("模型比例").transform;
            scaled.SetParent(root.transform, false);
            root.transform.GetChild(0).SetParent(scaled, false);
            scaled.localScale = Vector3.one * factor;
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
            AssetDatabase.SaveAssets();
            Debug.Log($"CUIYU MODEL: {src.meshes.Length} supplied meshes, {grouped.Sum(g => g.Value.Count)} render parts, bounds {bounds.size}, floor {bounds.min.y:F3}.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    [MenuItem("Garden/Install Cuiyu in the four gardens")]
    public static void Install()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Import();
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Take(4).ToArray();
        if (scenes.Length != 4) throw new InvalidOperationException("Expected four garden scenes.");
        foreach (var entry in scenes)
        {
            var scene = EditorSceneManager.OpenScene(entry.path);
            var walker = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ChickenWalk>(true)).Single();
            var body = walker.body;
            if (body.GetComponentInChildren<Collider>(true) || walker.contact.IsChildOf(body))
                throw new InvalidOperationException("The visual rig may not own the controller or the ground contact.");
            for (int i = body.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(body.GetChild(i).gameObject);
            body.localScale = Vector3.one;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, body);
            var pivots = instance.transform.Find("模型比例/Body");
            walker.leftFoot = pivots.Find("Foot.L");
            walker.rightFoot = pivots.Find("Foot.R");
            walker.cuiyuLeftWing = pivots.Find("Wing.L");
            walker.cuiyuRightWing = pivots.Find("Wing.R");
            if (!walker.leftFoot || !walker.rightFoot || !walker.cuiyuLeftWing || !walker.cuiyuRightWing)
                throw new InvalidDataException("Cuiyu foot/wing pivots are missing.");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
            Debug.Log($"CUIYU INSTALLED: {scene.name}");
        }
        EditorSceneManager.OpenScene(scenes[0].path);
    }

    public static void BuildMac()
    {
        Install();
        BuildLightGuide.Mac();
    }
}
