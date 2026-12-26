using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // The final mesh is never edited. Only the temporary drawing copy gets
    // roots (UV1) and movement on the growth timeline (UV2).
    private static readonly int GrowthTime = Shader.PropertyToID("_GrowthTime");
    private readonly List<Material> arrivalMaterials = new();
    // Begin once the rock supports the plinth, alongside the willow and treads.
    private const float PavilionStart = 2.04f;
    private const float PavilionEnd = 3.72f;
    private const float WaterTrailDuration = (PavilionEnd + .20f) / TrailRevealSpeed;
    private const float WaterFallEnd = 4.95f;
    private const float RearTrailDuration = WaterFallEnd / TrailRevealSpeed;
    private enum Bud { Shelf, Branch, Stair, Willow, Paving }

    private static Mesh PrepareGrowth(Mesh source, string name, bool rear)
    {
        if (rear && name.StartsWith("Solid |"))
        {
            if (name.Contains("瀑后小山洞")) return PaveStones(source,PavingRun.FallsExit);
            if (name.Contains("三折背山阶") || name.Contains("石阶、转台与外侧石栏") ||
                name.Contains("背坡岩床与石台收边")) return PaveStones(source,PavingRun.Spring);
        }

        Mesh animated = Instantiate(source);
        var points = source.vertices;
        var roots = new Vector4[points.Length];
        var motions = new Vector4[points.Length];
        var pivot = Vector3.zero;

        void Whole(float y, float start, float duration, Bud kind)
        {
            pivot.y = y;
            var root = new Vector4(pivot.x, pivot.y, pivot.z, start);
            var movement = new Vector4(duration, (int)kind, 0, 0);
            for (int j = 0; j < points.Length; ++j)
            {
                roots[j] = root;
                motions[j] = movement;
            }
        }

        // The fronts of the stairs advance along their actual treads. An
        // edge across the path stays a line until it reaches that step.
        void Flight(int j, Vector3 from, Vector3 along, float grade, float speed, float start)
        {
            float run = Vector3.Dot(points[j]-from, along);
            Vector3 line = points[j];
            if (along.x != 0) line.x = from.x;
            else line.z = from.z;
            roots[j] = new Vector4(line.x, from.y, line.z, start);
            motions[j] = new Vector4(.16f, (int)Bud.Stair, Mathf.Max(0,run)/speed, run*grade);
        }

        void Part(int j, Bounds b)
        {
            Vector3 c = b.center;
            float top = b.max.y;
            void Plant(Vector3 foot, float start, float duration, Bud kind = Bud.Shelf)
            {
                roots[j] = new Vector4(foot.x, foot.y, foot.z, start);
                motions[j] = new Vector4(duration, (int)kind, 0, 0);
            }
            if (name.Contains("崖邊草") || name.Contains("山植"))
            {
                Plant(new(c.x, b.min.y, c.z), (rear ? 2.65f : 1.93f) + .07f*c.y + .04f*c.z, .47f, Bud.Branch);
            }
            else if (!rear && name.StartsWith("Rock |"))
            {
                float lift = Mathf.InverseLerp(2.2f,4.30f,top);
                float delay = c.x < -3.35f ? .23f : .08f;
                Plant(new(c.x,.07f,Mathf.Min(1.6f,c.z)), .19f + delay + .44f*lift, 1.15f + .11f*lift);
            }
            else if (rear)
            {
                if (name.Contains("05.3 "))
                {
                    if (b.min.y > 1.5f) Plant(new(4.14f,2.22f,3.06f), 1.40f, 1.09f);
                    else Plant(new(c.x,.05f,2.06f), top < 2.6f ? .26f : .54f, 1.35f);
                }
                else if (name.StartsWith("Rock |") && name.Contains("背山阶"))
                    Plant(new(-.94f,.46f,3.38f), .38f + .12f*top, 1.44f);
                else if (name.StartsWith("Rock |"))
                    Plant(new(-1.5f,.28f,3.38f), .59f, 1.54f);
                else if (name.Contains("瀑后小山洞") || name.Contains("洞底石徑"))
                    Plant(new(3.13f,1.06f,5.79f), 3.91f,.73f);
                else Plant(new(c.x, b.min.y-.15f, c.z), 2.24f,.58f);
            }
            else if (name.Contains("背坡斷橋"))
                Plant(new(-3.13f,.49f,-2.84f), .89f,.55f);
            else if (name.Contains("归合阶") && c.x > -1.2f)
                Flight(j,new(.94f,1.38f,-.55f),Vector3.left,.612f,3.15f,1.16f);
            else if (name.Contains("统一尺度") || name.Contains("池岸斷橋") || name.Contains("亭側斷橋"))
            {
                if (c.z < .04f) Flight(j,new(.94f,1.31f,-.55f),Vector3.left,.612f,3.15f,1.02f);
                else if (c.z < 1.55f) Flight(j,new(-2.85f,2.46f,.19f),Vector3.forward,.559f,3.72f,1.97f);
                else if (c.z < 3.22f) Flight(j,new(-2.86f,3.17f,2.15f),Vector3.forward,.548f,3.61f,2.45f);
                else Flight(j,new(-2.525f,3.74f,3.65f),Vector3.right,.618f,3.53f,2.87f);
            }
            else if (c.z < 1.35f)
            {
                if (c.x < -3.55f) Plant(new(-4.54f,2.04f,-.54f),1.52f,.56f);
                else Flight(j,new(-.94f,2.37f,-.43f),Vector3.left,0,5.95f,1.62f);
            }
            else if (c.z < 2.6f) Plant(new(-2.85f,3.06f,1.865f),2.24f,.36f);
            else if (c.x < -2.30f) Plant(new(-2.84f,3.63f,3.65f),2.66f,.39f);
            else Plant(new(-1.43f,4.23f,3.65f),2.94f,.46f);
        }

        if (name.Contains("山徑垂柳"))
            Whole(0,1.73f,1.85f,Bud.Willow);
        else if (rear && (name.Contains("岩潭") || name.Contains("泉槽")))
        {
            pivot = new(2.62f,5.86f,3.33f);
            Whole(5.86f,2.55f,.52f,Bud.Shelf);
        }
        else if (rear && (name.Contains("05.2 ") || name.Contains("山體與內壁") ||
                 (name.StartsWith("Rock |") && name.Contains("瀑后小山洞"))))
        {
            pivot = new(1.94f,.21f,2.53f);
            Whole(.21f,.87f,1.77f,Bud.Shelf);
        }
        else
        {
            // Hard-edge duplicates share the pivot of the connected part.
            VisitWaterParts(source, (box,a,b,c) =>
            {
                if (motions[a].x == 0) Part(a,box);
                if (motions[b].x == 0) Part(b,box);
                if (motions[c].x == 0) Part(c,box);
            });
        }
        animated.SetUVs(1,roots);
        animated.SetUVs(2,motions);
        Bounds volume = source.bounds;
        volume.Expand(9);
        animated.bounds = volume;
        return animated;
    }

    // Compute the welded bounds and upload the two animation channels
    // during scene setup, so the dive and the camera move stay continuous.
    private readonly Dictionary<MeshFilter,Mesh> waterGrowth = new();

    private HashSet<Renderer> GrowthSurfaces(Transform ridge, WaterLayer stage, bool show)
    {
        var draws = new HashSet<Renderer>(ridge.GetComponentsInChildren<Renderer>(true));
        if (stage == WaterLayer.Pavilion)
        {
            // The complete pavilion uses its original materials and one shared scale.
            draws.RemoveWhere(surface => surface.transform.IsChildOf(waterPavilion));
            waterFrontGap.PreviewTreads(draws,show);
            waterBackGap.PreviewTreads(draws,show);
            waterUpperGap.PreviewTreads(draws,show);
        }
        return draws;
    }

    private void PrepareWaterGrowth()
    {
        foreach (WaterLayer stage in new[]{WaterLayer.Pavilion, WaterLayer.Falls})
        {
            bool rear = stage == WaterLayer.Falls;
            foreach (Renderer surface in GrowthSurfaces(waterLand[(int)stage],stage,false))
            {
                Material mat = surface.sharedMaterial;
                if (!mat || mat.shader.name != "Huishan/Island") continue;
                var filter = surface.GetComponent<MeshFilter>();
                if (!filter || !filter.sharedMesh || waterGrowth.ContainsKey(filter)) continue;
                var mesh = PrepareGrowth(filter.sharedMesh,surface.name,rear);
                mechanismMeshes.Add(mesh);
                mesh.UploadMeshData(false);
                waterGrowth.Add(filter,mesh);
            }
        }
        Debug.Log($"WATER GROWTH PREPARED: {waterGrowth.Count} surfaces");
    }

    // The slope and the stone covering it can have the same asset label.
    // The mountain pine is also stored as a rock mesh in the original scene.
    private static bool WaterTrailPart(string name)
    {
        if (name.Contains("山植") || name.Contains("崖邊草") || name.Contains("山徑垂柳")) return true;
        if (name.StartsWith("Rock |")) return false;
        return IsWaterGapStone(name) || name.Contains("斷橋") || name.Contains("望柱") ||
            name.Contains("轉臺踏石") || name.Contains("三折背山阶") || name.Contains("石阶、转台") ||
            name.Contains("背坡岩床与石台收边") || name.Contains("瀑后小山洞") || name.Contains("洞底石徑");
    }

    private IEnumerator RevealWaterLayer(WaterLayer next)
    {
        int i = (int)next;
        bool rear = next == WaterLayer.Falls;
        unveilingWater = true;
        viewRig.EaseIntoView(rear ? 2.08f : 1.22f);
        var ridge = waterLand[i];
        var internalFloors = ridge.GetComponentsInChildren<Collider>(true);
        foreach (var floor in internalFloors) floor.enabled = false;

        var draws = GrowthSurfaces(ridge,next,true);
        var pieces = new List<(Renderer surface, Material finish, MeshFilter filter, Mesh original,
            Mesh animated, Material growing, bool trail)>();
        var streams = new List<Renderer>();
        var state = new MaterialPropertyBlock();
        var growth = Shader.Find("Hidden/Huishan/Island Growth");
        foreach (var drawing in draws)
        {
            var finish = drawing.sharedMaterial;
            if (!drawing.enabled || !finish) continue;
            if (finish.shader.name != "Huishan/Island")
            {
                drawing.enabled = false;
                streams.Add(drawing);
                continue;
            }
            var filter = drawing.GetComponent<MeshFilter>();
            if (!filter || !filter.sharedMesh) continue;

            var original = filter.sharedMesh;
            if (!waterGrowth.TryGetValue(filter,out var animated))
            {
                animated = PrepareGrowth(original,drawing.name,rear);
                mechanismMeshes.Add(animated);
            }
            waterGrowth.Remove(filter);
            filter.sharedMesh = animated;
            var growing = new Material(growth);
            growing.CopyPropertiesFromMaterial(finish);
            growing.renderQueue = 2000;
            arrivalMaterials.Add(growing);
            drawing.sharedMaterial = growing;
            pieces.Add((drawing,finish,filter,original,animated,growing,WaterTrailPart(drawing.name)));
        }

        var water = rear ? waterfallEffects.GetComponentsInChildren<Renderer>(true) : null;
        var lights = new List<(Light lamp, float power)>();
        if (rear)
            foreach (var lamp in waterfallEffects.GetComponentsInChildren<Light>(true))
                lights.Add((lamp,lamp.intensity));

        if (next == WaterLayer.Pavilion)
        {
            // The keeper and the underlighting move with the whole structure.
            foreach (var lamp in keeperModel.GetComponentsInChildren<Light>(true))
            {
                lights.Add((lamp,lamp.intensity));
                lamp.intensity = 0;
            }
        }

        float duration = rear ? RearTrailDuration : WaterTrailDuration;
        // First tread toward the pavilion, then the first turn behind the falls.
        float harpAt = rear ? 2.72f : 1.02f;
        Debug.Log($"WATER GROWTH: {next} ({pieces.Count} opaque surfaces, {streams.Count} springs)");
        ridge.gameObject.SetActive(true);
        for (float elapsed = 0; ; elapsed += Time.deltaTime)
        {
            float t = Mathf.Min(elapsed,duration);
            if (!rear)
            {
                ExtendBank(Ease(.20f,1.05f,t));
                if (t > PavilionStart)
                {
                    float scale = Ease(PavilionStart,PavilionEnd,t);
                    waterPavilion.localScale = Vector3.one * scale;
                    if (!waterPavilion.gameObject.activeSelf) waterPavilion.gameObject.SetActive(true);
                    foreach (var light in lights) light.lamp.intensity = light.power * scale * scale;
                }
            }
            float trailTime = t * TrailRevealSpeed;
            if (trailTime >= harpAt)
            {
                PlayHarp(rear ? harpFlourish : harpRise, rear ? .37f : .39f, rear ? "falls" : "pavilion");
                harpAt = float.PositiveInfinity;
            }
            foreach (var piece in pieces)
                piece.growing.SetFloat(GrowthTime,piece.trail ? trailTime : t);
            foreach (var stream in streams) stream.enabled = t >= (rear ? 3.1f : 2.15f);

            // Only water keeps its own transparent material.
            if (rear && t >= 3.12f)
            {
                if (!waterfallEffects.gameObject.activeSelf) waterfallEffects.gameObject.SetActive(true);
                float basin = Ease(3.12f,3.96f,t);
                float pour = Mathf.InverseLerp(3.40f,4.74f,t);
                float front = pour*(.32f+.68f*pour);
                foreach (var drawing in water)
                {
                    var mat = drawing.sharedMaterial;
                    if (!mat) continue;
                    drawing.GetPropertyBlock(state);
                    if (mat.HasProperty("_FallFront")) state.SetFloat("_FallFront",front);
                    else if (mat.HasProperty("_Opacity")) state.SetFloat("_Opacity",mat.GetFloat("_Opacity")*basin);
                    else if (mat.HasProperty("_Brightness")) state.SetFloat("_Brightness",mat.GetFloat("_Brightness")*basin);
                    drawing.SetPropertyBlock(state);
                }
                foreach (var light in lights) light.lamp.intensity = light.power*basin;
                SetWaterImpact(Ease(4.62f,WaterFallEnd,t));
            }
            if (t>=duration) break;
            yield return null;
        }

        foreach (var piece in pieces)
        {
            piece.surface.sharedMaterial = piece.finish;
            piece.filter.sharedMesh = piece.original;
            mechanismMeshes.Remove(piece.animated);
            Destroy(piece.animated);
        }
        foreach (var mat in arrivalMaterials) Destroy(mat);
        arrivalMaterials.Clear();
        foreach (var floor in internalFloors) floor.enabled = true;
        waterFloor[i].gameObject.SetActive(true);
        visibleWater = next;
        unveilingWater = false;
        UpdateWaterRoutes(true);
        Physics.SyncTransforms();
        Debug.Log($"WATER LAYER READY: {next} ({pieces.Count} surfaces, {duration:F2}s)");

        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
    }
}
