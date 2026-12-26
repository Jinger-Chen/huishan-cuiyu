using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class PaperWalkerImport
{
    private const string Folder = "Assets/GardenData/";
    public const string AssetPath = Folder + "PaperWalker.asset";
    private const string FabricPath = Folder + "PaperWalker.mat";

    // Each garden instance shares a single editable mesh and material.
    // Keep the pivot at the hem for both the rise and the turn during dialogue.
    private static readonly Vector3[] Feet =
    {
        new(-.36f,4.573f,1.0f), new(.1399f,.956f,.0731f),
        new(.2481f,4.231f,2.6973f), new(-2.15f,3.51f,4.38f)
    };
    private static readonly Vector3[] Facing =
    {
        new(-.47f,0,-.88f), new(-.65f,0,-.76f), new(-.39f,0,-.92f), new(.55f,0,-.84f)
    };
    private static readonly float[] Height = {1.31f,1.25f,1.523f,1.296f};

    // The supplied GLB has six translation-only nodes, flat normals and linear
    // 16-bit vertex colours. Read them directly; keep the authored hem pivot.
#pragma warning disable 0649
    [Serializable] private class Model
    {
        public Node[] nodes;
        public Part[] meshes;
        public Accessor[] accessors;
        public View[] bufferViews;
    }
    [Serializable] private class Node { public int mesh; public float[] translation; public int[] children; }
    [Serializable] private class Part { public Primitive[] primitives; }
    [Serializable] private class Primitive { public Attributes attributes; public int indices; }
    [Serializable] private class Attributes { public int POSITION, NORMAL, COLOR_0; }
    [Serializable] private class Accessor { public int bufferView, byteOffset, count, componentType; public string type; }
    [Serializable] private class View { public int byteOffset, byteLength; }
#pragma warning restore 0649

    private static void Import()
    {
        using var f = new BinaryReader(File.OpenRead("Assets/Editor/PaperWalker.glb.bytes"));
        if (f.ReadUInt32() != 0x46546c67 || f.ReadInt32() != 2 || f.ReadInt32() != f.BaseStream.Length)
            throw new InvalidDataException("Expected the Paper Wanderer glTF 2 binary.");
        int size = f.ReadInt32();
        if (f.ReadUInt32() != 0x4e4f534a) throw new InvalidDataException("Missing JSON.");
        var src = JsonUtility.FromJson<Model>(System.Text.Encoding.UTF8.GetString(f.ReadBytes(size)));
        int length = f.ReadInt32();
        if (f.ReadUInt32() != 0x004e4942 || f.BaseStream.Position+length != f.BaseStream.Length)
            throw new InvalidDataException("Missing GLB geometry.");
        var bufferStart = f.BaseStream.Position;
        int Seek(int slot, int format, string type, int bytes)
        {
            var a = src.accessors[slot];
            var v = src.bufferViews[a.bufferView];
            if (a.componentType != format || a.type != type || a.byteOffset + bytes*a.count != v.byteLength)
                throw new InvalidDataException("Unexpected paper mesh layout at accessor " + slot);
            f.BaseStream.Position = bufferStart + v.byteOffset + a.byteOffset;
            return a.count;
        }
        Vector3 Vector() => new(f.ReadSingle(),f.ReadSingle(),-f.ReadSingle());
        var points = new System.Collections.Generic.List<Vector3>();
        var normals = new System.Collections.Generic.List<Vector3>();
        var colors = new System.Collections.Generic.List<Color>();
        var parts = new System.Collections.Generic.List<Vector2>();
        var indices = new System.Collections.Generic.List<int>();
        foreach (var node in src.nodes)
        {
            if (node.children != null && node.children.Length > 0) continue;
            float[] p = node.translation;
            var shift = p == null || p.Length == 0 ? Vector3.zero : new Vector3(p[0],p[1],-p[2]);
            var primitive = src.meshes[node.mesh].primitives[0];
            var attributes = primitive.attributes;
            int first = points.Count;
            int n = Seek(attributes.POSITION,5126,"VEC3",12);
            for (int i=0; i<n; i++)
            {
                points.Add(shift+Vector());
                parts.Add(new Vector2(node.mesh,0));
            }
            if (Seek(attributes.NORMAL,5126,"VEC3",12) != n) throw new InvalidDataException("Normals");
            for (int i=0; i<n; i++) normals.Add(Vector());
            if (Seek(attributes.COLOR_0,5123,"VEC4",8) != n) throw new InvalidDataException("Pigments");
            float Channel() => f.ReadUInt16()/65535f;
            for (int i=0; i<n; i++) colors.Add(new Color(Channel(),Channel(),Channel(),Channel()));
            int count = Seek(primitive.indices,5123,"SCALAR",2);
            for (int i=0; i<count; i+=3)
            {
                // Mirror Z into Unity's coordinate system and flip winding with it.
                int a=f.ReadUInt16(), b=f.ReadUInt16(), c=f.ReadUInt16();
                indices.Add(first+a); indices.Add(first+c); indices.Add(first+b);
            }
        }
        if (points.Count!=1155 || indices.Count!=1314)
            throw new InvalidDataException($"Incomplete model: {points.Count} vertices and {indices.Count} indices");
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
        bool exists = mesh;
        if (!exists) mesh = new Mesh();
        mesh.Clear();
        mesh.name = "PaperWalker";
        mesh.SetVertices(points);
        mesh.SetColors(colors);
        mesh.SetNormals(normals);
        mesh.SetUVs(0,parts);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateBounds();
        if (!exists) AssetDatabase.CreateAsset(mesh,AssetPath);
        EditorUtility.SetDirty(mesh);
        var shader = Shader.Find("Huishan/Paper Wanderer");
        if (!shader || ShaderUtil.ShaderHasError(shader)) throw new InvalidDataException("Missing paper shader.");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(FabricPath);
        if (!mat) AssetDatabase.CreateAsset(new Material(shader) {name="PaperWalker"}, FabricPath);
        else if (mat.shader != shader) {mat.shader = shader; EditorUtility.SetDirty(mat);}
        AssetDatabase.SaveAssets();
    }

    // The two old light sockets are repurposed; the paper lights its immediate
    // surroundings. Its own transmission is computed in local space in the shader.
    private static void LightPaper(Transform actor)
    {
        actor.gameObject.layer = 26;
        void Bounce(string previous, string label, Vector3 position, float range, float intensity, Color tint)
        {
            Transform mount = actor.Find(label);
            if (!mount) mount = actor.Find(previous);
            if (!mount)
            {
                mount = new GameObject(label).transform;
                mount.SetParent(actor,false);
            }
            mount.name = label;
            mount.localPosition = position;
            mount.localRotation = Quaternion.identity;
            if (!mount.TryGetComponent<Light>(out var light)) light = mount.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = range * actor.localScale.y;
            light.intensity = intensity;
            light.color = tint;
            light.cullingMask = 1 << 0;
            light.renderMode = LightRenderMode.ForcePixel;
            light.shadows = LightShadows.None;
        }
        Bounce("衣袍 · 下方柔光","紙衣 · 內光",new Vector3(0,.83f,0),1.68f,.56f,new Color(.65f,1f,.97f));
        Bounce("腳邊 · 石面反光","衣襬 · 石面反光",new Vector3(0,.24f,0),1.08f,.32f,new Color(.55f,.95f,.91f));
    }

    public static void Place(Transform island,int index)
    {
        if (!AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath)) Import();
        Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(AssetPath);
        foreach (Transform person in island)
        {
            string keeperPrefix = $"Solid | {index+5:D2} 守境人";
            if (!person.name.StartsWith(keeperPrefix, StringComparison.Ordinal)) continue;
            person.name = $"{keeperPrefix} · 纸行客";
            person.GetComponent<MeshFilter>().sharedMesh = mesh;
            var body = person.GetComponent<MeshRenderer>();
            body.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(index == 1 ? "Assets/GardenData/ZhiyuPaper.mat" : FabricPath);
            body.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            body.receiveShadows = false;
            person.localPosition = Feet[index];
            person.localRotation = Quaternion.LookRotation(-Facing[index].normalized,Vector3.up);
            person.localScale = Vector3.one * (Height[index] / mesh.bounds.size.y);
            LightPaper(person);
            foreach (var lamp in person.GetComponentsInChildren<Light>(true)) lamp.enabled = true;
            Debug.Log($"PAPER WALKER INSTALLED: {person.name} at {person.position}");
            return;
        }
        throw new InvalidOperationException("Missing garden keeper at index " + index);
    }

    [MenuItem("Garden/Install paper wanderer in four scenes")]
    public static void Install()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Import();
        var scenes = EditorBuildSettings.scenes;
        for (int i=0; i<4; ++i)
        {
            var scene = EditorSceneManager.OpenScene(scenes[i].path);
            Place(GameObject.Find("Garden · real-time island geometry").transform,i);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException(scene.path);
        }
        EditorSceneManager.OpenScene(scenes[0].path);
    }
}
