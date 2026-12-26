using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System;
using Object=UnityEngine.Object;

internal static class GardenPlanting
{
    private const string Folder = "Assets/GardenData/Planting";
    private const string Prefix = "園植 · ";
    [MenuItem("Garden/Rebuild four planting groups")]
    internal static void Install()
    {
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        var setup=EditorSceneManager.GetSceneManagerSetup();
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/GardenData","Planting");
        for(int i=0;i<4;i++)
        {
            var scene=EditorSceneManager.OpenScene(EditorBuildSettings.scenes[i].path);
            var island=GameObject.Find("Garden · real-time island geometry").transform;
            var ground=GameObject.Find("Garden · original collision mesh").transform;
            Place(i,island,ground);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception(scene.path);
        }
        AssetDatabase.SaveAssets();
        if(!Application.isBatchMode)EditorSceneManager.RestoreSceneManagerSetup(setup);
    }
    private static Material Fabric(string label,float kind)
    {
        string path=Folder+"/"+label+".mat";
        Material mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat)
        {
            mat=new Material(Shader.Find("Huishan/Island")){name=label};
            AssetDatabase.CreateAsset(mat,path);
        }
        mat.SetFloat("_Plant",kind);
        EditorUtility.SetDirty(mat);
        return mat;
    }
    internal static void Place(int chapter,Transform island,Transform ground)
    {
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/GardenData","Planting");
        foreach(Transform target in new[]{island,ground})
        for(int i=target.childCount-1;i>=0;i--)
        {
            var t=target.GetChild(i);
            if(t.name.Contains("Low Poly 树木") || t.name.StartsWith(Prefix) ||
              (chapter==2 && t.name=="Solid | 07 方塘｜小鱼与游纹"))
                Object.DestroyImmediate(t.gameObject);
        }
        var group=new GameObject(Prefix+new[]{"池岸 · 柳荷","橋畔 · 柳萍","山徑 · 竹楓","岩隙 · 苔蕨"}[chapter]).transform;
        group.SetParent(island,false);
        var willow=Fabric("岸柳",1);var herb=Fabric("水草與山花",2);var crown=Fabric("山楓與竹枝",3);
        var stone=Fabric("苔石",4);
        int count=0;
        void Add(string name,Mesh mesh,Material mat,Vector3 position,float yaw=0,float scale=1,bool stage=false)
        {
            count++;
            string path=$"{Folder}/{5+chapter:D2}-{name}.asset";
            mesh.name=name;
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved)
            {
                EditorUtility.CopySerialized(mesh,saved);
                EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(mesh);
            }
            else {saved=mesh; AssetDatabase.CreateAsset(saved,path);}
            var t=new GameObject(Prefix+name).transform;
            t.SetParent(stage ? island : group,false);
            t.localPosition=position;
            t.localRotation=Quaternion.Euler(0,yaw,0);
            t.localScale=Vector3.one*scale;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=saved;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
        }
        void Lotus(float x,float z,float size,float yaw,bool flower=true) =>
            Add("荷叢"+count,new ShorePlants(521+count).Lotus(flower),herb,new(x,chapter==0?1.39f:-.156f,z),yaw,size);
        void Float(float x,float z,float size,float yaw) =>
            Add("浮萍"+count,new ShorePlants(610+count).Duckweed(),herb,new(x,-.156f,z),yaw,size);
        void Bamboo(float x,float y,float z,float h,int seed) =>
            Add("竹影"+count,PoetryBamboo.Grove(h,seed),crown,new(x,y-.092f,z),seed%240);
        void Moss(float x,float y,float z,float size,float yaw=0,bool fern=false,bool spill=false) =>
            Add((fern?"石蕨":"苔斑")+count,new ShorePlants(862+count).Moss(fern,spill),stone,new(x,y,z),yaw,size);
        if(chapter==0)
        {
            Add("柳根岸石",new ShorePlants(51).Bank(),stone,new(6.74f,1.44f,.62f));
            Add("池柳",WeepingWillow.Create(2.52f,51),willow,new(6.74f,1.295f,.63f),-131);
            Add("山徑垂柳",WeepingWillow.Create(3.24f,55),willow,new(-4.47f,3.38f,1.57f),164,1,true);
            Lotus(2.70f,-1.06f,1.04f,44);
            Lotus(3.39f,-1.30f,.56f,12,false);
            Lotus(4.45f,1.57f,1.19f,-14);
            Lotus(5.21f,1.81f,.84f,12,false);
            Lotus(6.11f,1.16f,.57f,87,false);
        }
        else if(chapter==1)
        {
            Add("西岸老柳",WeepingWillow.Create(3.10f,104),willow,new(-4.53f,.31f,1.77f),164);
            Add("石門疏柳",WeepingWillow.Create(2.06f,101),willow,new(4.67f,.32f,-2.39f),-51);
            Add("北岸垂柳",WeepingWillow.Create(2.33f,106),willow,new(5.48f,3.32f,5.78f),14);
            Add("遠汀細柳",WeepingWillow.Create(1.81f,102),willow,new(-3.16f,1.05f,3.82f),51);
            Lotus(-2.61f,-3.51f,.81f,72,false);
            Lotus(-3.48f,-1.60f,.78f,4,false);
            Lotus(2.54f,-3.62f,.85f,-27,false);
            Lotus(2.94f,1.72f,.98f,51,false);
            Lotus(-2.49f,1.86f,.87f,13,false);
            Float(-1.32f,-4.07f,1.05f,8);
            Float(.82f,-4.11f,.95f,-7);
            Float(1.8f,-3.84f,.79f,-16);
            Float(-3.43f,-2.17f,.75f,77);
            Float(3.62f,-2.13f,.75f,52);
            Float(-1.25f,1.99f,.84f,-10);
            Float(1.66f,2.08f,.93f,3);
        }
        else if(chapter==2)
        {
            Add("石環山楓",PoetryBamboo.Tree(3.64f,732),crown,new(-6.86f,2.62f,2.96f),151);
            Add("東崖小楓",PoetryBamboo.Tree(1.84f,749),crown,new(4.17f,2.65f,.18f),-21);
            Bamboo(-6.65f,2.69f,.86f,1.97f,751);
            Bamboo(-6.62f,.02f,-2.24f,1.38f,740);
            Bamboo(-5.02f,3.24f,4.44f,2.05f,741);
            Bamboo(3.54f,2.80f,2.38f,3.20f,726);
            Bamboo(4.29f,2.77f,2.65f,2.28f,742);
            Bamboo(2.57f,2.75f,1.17f,2.17f,731);
            Bamboo(3.91f,1.06f,-3.07f,1.35f,727);
            Moss(-6.45f,.023f,-2.32f,.70f,83);
            Moss(2.15f,2.56f,-.59f,1.03f,-12);
            Moss(3.6f,2.76f,.24f,1.32f,-7);
            Moss(3.96f,1.03f,-3.14f,.94f,25);
            Moss(-5.05f,3.23f,4.4f,.85f,75);
            Moss(-6.63f,2.65f,.92f,1.09f,80);
            Moss(2.61f,2.73f,1.01f,.96f,13);
            // Stagger the outside of each stand, leaving the central path and arch clear.
            Bamboo(3.6f,2.79f,1.70f,2.62f,813);
            Bamboo(3.2f,2.71f,3.20f,3.42f,815);
            Bamboo(4.30f,2.73f,3.30f,2.82f,821);
            Bamboo(-6.58f,2.66f,.44f,1.48f,827);
            Bamboo(-6.66f,.01f,-2.75f,1.16f,833);
            Bamboo(-5.60f,2.83f,3.91f,2.58f,847);
            Bamboo(4.50f,1.10f,-2.80f,1.70f,853);
        }
        else
        {
            Moss(-4.84f,4.46f,2.57f,1.37f,5,true,true);
            Moss(-5.46f,4.46f,2.90f,.91f,-24,true);
            Moss(-5.64f,2.35f,.48f,1.02f,20,true,true);
            Moss(-3.49f,2.02f,-1.17f,.89f,-35,true);
            Moss(-.65f,.44f,-2.55f,.86f,35,true);
            Moss(2.91f,.16f,-2.45f,.98f,28,true);
            Moss(.15f,2.12f,2.14f,1.08f,4,true,true);
            Moss(3.73f,2.67f,4.35f,1.02f,32,true);
            Moss(.69f,5.22f,5.96f,1.23f,26,true,true);
        }
        Debug.Log($"GARDEN BOTANY {chapter+5} {group.name} pieces={count}");
    }
}
