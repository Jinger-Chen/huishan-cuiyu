using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The source stays outside Assets. Only the six folded pieces and their shared
// paper material are needed in a player, not a second copy of the FBX or GLB.
public static class CuiyuImport
{
    private const string Source = "Art/Models/PaperChick/PaperChick.glb";
    private const string Prefab = "Assets/GardenData/Cuiyu/Cuiyu.prefab";
    private const string Output = "Assets/GardenData/PaperChick";
    // Keep the paper head at 1.04 units. Two folded tips rise another 0.10 above it.
    private const float BirdHeight = 1.14f;

#pragma warning disable 0649
    [Serializable] private class Model { public Node[] nodes; public Part[] meshes; public Accessor[] accessors; public BufferView[] bufferViews; }
    [Serializable] private class Node { public string name; public int mesh; public int[] children; public float[] translation, rotation, scale, matrix; }
    [Serializable] private class Part { public Primitive[] primitives; }
    [Serializable] private class Primitive { public Attributes attributes; public int indices; }
    [Serializable] private class Attributes { public int POSITION, NORMAL, COLOR_0; }
    [Serializable] private class Accessor { public int bufferView, byteOffset, count, componentType; public string type; public bool normalized; }
    [Serializable] private class BufferView { public int byteOffset, byteLength, byteStride; }
#pragma warning restore 0649

    private static Material Paper()
    {
        const string path = Output + "/IvoryPaper.mat";
        Shader shader = Shader.Find("Huishan/Ivory Paper");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Ivory Paper shader unavailable.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }

    [MenuItem("Garden/Update PaperChick from GLB")]
    public static void Install()
    {
        using var f = new BinaryReader(File.OpenRead(Path.Combine(Application.dataPath, "..", Source)));
        if (f.ReadUInt32() != 0x46546c67 || f.ReadInt32() != 2 || f.ReadInt32() != f.BaseStream.Length)
            throw new InvalidDataException("PaperChick must be a glTF 2 binary.");
        int n = f.ReadInt32();
        if (f.ReadUInt32() != 0x4e4f534a) throw new InvalidDataException("No GLB JSON.");
        var src = JsonUtility.FromJson<Model>(System.Text.Encoding.UTF8.GetString(f.ReadBytes(n)));
        n = f.ReadInt32();
        if (f.ReadUInt32() != 0x004e4942 || f.BaseStream.Position + n != f.BaseStream.Length)
            throw new InvalidDataException("No GLB mesh buffer.");
        long data = f.BaseStream.Position;
        int Seek(int slot, int format, string type, int bytes)
        {
            var a = src.accessors[slot]; var v = src.bufferViews[a.bufferView];
            if (a.componentType != format || a.type != type || v.byteStride != 0 ||
                v.byteOffset + (long)v.byteLength > n || a.byteOffset + (long)bytes*a.count > v.byteLength)
                throw new InvalidDataException($"Unexpected PaperChick accessor {slot}.");
            f.BaseStream.Position = data + v.byteOffset + a.byteOffset;
            return a.count;
        }
        Vector3 Vertex() => new(-f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
        // Blender exports PaperTint as normalized linear RGBA per face corner.
        // Reuse the same paper draw for the ink dots, folded beak and crest.
        Color32[] PaperTint(int slot, int count)
        {
            if (slot == 0 && src.accessors[0].type == "VEC3") return null; // untinted original
            var attribute = src.accessors[slot];
            if (!attribute.normalized || Seek(slot, 5123, "VEC4", 8) != count)
                throw new InvalidDataException("Expected one normalized unsigned-short PaperTint per vertex.");
            byte Channel() => (byte)((f.ReadUInt16() + 128) / 257);
            var tint = new Color32[count];
            for (int i = 0; i < count; i++) tint[i] = new Color32(Channel(), Channel(), Channel(), Channel());
            return tint;
        }
        // The six children in this export are siblings with authored local
        // hinges. Reflect X and reverse winding to keep the beak along +Z.
        var rig = src.nodes.Single(node => node.name == "PaperChick");
        string[] names = { "Body", "Head", "Leg.L", "Leg.R", "Wing.L", "Wing.R" };
        var nodes = rig.children.Select(i => src.nodes[i]).ToDictionary(node => node.name);
        bool Unbaked(Node node) => node.rotation?.Length > 0 || node.scale?.Length > 0 || node.matrix?.Length > 0;
        if (nodes.Count != names.Length || names.Any(name => !nodes.ContainsKey(name)) ||
            Unbaked(rig) || nodes.Values.Any(node => Unbaked(node) || node.translation?.Length != 3))
            throw new InvalidDataException("Expected the six PaperChick parts with applied rotation and scale.");
        if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/GardenData", "PaperChick");
        var paper = Paper();
        var root = new GameObject("Cuiyu");
        try
        {
            var scaled = new GameObject("模型比例").transform;
            scaled.SetParent(root.transform, false);
            Transform body = null;
            var bounds = new Bounds();
            bool first = true;
            foreach (string name in names)
            {
                Node node = nodes[name];
                var t = node.translation;
                Vector3 pivot = new(-t[0], t[1], t[2]);
                var p = src.meshes[node.mesh].primitives.Single();
                var points = new Vector3[Seek(p.attributes.POSITION, 5126, "VEC3", 12)];
                for (int i = 0; i < points.Length; i++)
                {
                    points[i] = Vertex();
                    if (first) { bounds = new Bounds(points[i] + pivot, Vector3.zero); first = false; }
                    else bounds.Encapsulate(points[i] + pivot);
                }
                var normals = new Vector3[Seek(p.attributes.NORMAL, 5126, "VEC3", 12)];
                if (normals.Length != points.Length) throw new InvalidDataException("GLB normals.");
                for (int i = 0; i < normals.Length; i++) normals[i] = Vertex().normalized;
                var triangles = new int[Seek(p.indices, 5123, "SCALAR", 2)];
                if (triangles.Length % 3 != 0) throw new InvalidDataException("Expected triangles.");
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    triangles[i] = f.ReadUInt16();
                    triangles[i + 2] = f.ReadUInt16();
                    triangles[i + 1] = f.ReadUInt16();
                }
                string path = $"{Output}/{name}.asset";
                Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                bool exists = mesh;
                if (exists) mesh.Clear(); else mesh = new Mesh { name = name };
                mesh.vertices = points;
                mesh.normals = normals;
                mesh.colors32 = PaperTint(p.attributes.COLOR_0, points.Length);
                mesh.triangles = triangles;
                if (!exists) AssetDatabase.CreateAsset(mesh, path);
                EditorUtility.SetDirty(mesh);

                // Keep the unique object names used by the four scene references.
                var piece = new GameObject(name.Replace("Leg.", "Foot.")) { layer = 2 };
                piece.transform.SetParent(body ? body : scaled, false);
                piece.transform.localPosition = body ? pivot - body.localPosition : pivot;
                if (name == "Body") body = piece.transform;
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = piece.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = paper;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            body.localPosition -= Vector3.up * bounds.min.y;
            scaled.localScale = Vector3.one * (BirdHeight / bounds.size.y);
            // Unity retains matching Transform file IDs when overwriting the shared prefab.
            PrefabUtility.SaveAsPrefabAsset(root, Prefab, out bool saved);
            if (!saved) throw new IOException(Prefab);
            AssetDatabase.SaveAssets();
            Debug.Log($"PAPER CHICK: {names.Length} articulated parts, height {BirdHeight}, scale {scaled.localScale.x:F3}");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    public static void BuildMac()
    {
        Install();
        BuildLightGuide.Mac();
    }
}
