using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    // One local clock for foliage, treads and their trim. This scales both the
    // interval between adjacent steps and the motion of each individual slab.
    private const float TrailRevealSpeed = .80f;

    // Times are local to the existing reveal. Distances are measured on the
    // original model, so the order is independent of camera orbit and frame rate.
    private enum PavingRun { Spring, FallsExit, East, North, West, Ridge, EastGrotto,
        Pond, Poem, PoetryGrotto, Eaves, Cave }
    private const float ApproachBed = 1.49f, PoemBed = 1.34f, CaveBed = 1.65f;
    private const float SlabTime = .22f, TrimTime = .17f;

    private readonly List<(int stage, MeshFilter filter, Renderer renderer, Mesh model, Mesh stones,
        Material finish, Material moving)> pavingDraws = new();

    private void PreparePaving()
    {
        var shader = Shader.Find("Hidden/Huishan/Island Growth");
        void Prepare(Transform section, int stage, PavingRun run)
        {
            foreach (MeshFilter filter in section.GetComponentsInChildren<MeshFilter>(true))
            {
                string label = filter.name;
                if (!label.StartsWith("Solid |") || !filter.sharedMesh || !filter.sharedMesh.isReadable) continue;
                if (run == PavingRun.Cave && !(label.Contains("背阶") || label.Contains("后洞背山石阶") ||
                    label.Contains("台沿和铺石"))) continue;
                if (label.Contains("野草") || label.Contains("苔丛") || label.Contains("池岸植物") ||
                    label.Contains("水岸疏柳")) continue;
                var renderer = filter.GetComponent<Renderer>();
                if (!renderer || !renderer.enabled || !renderer.sharedMaterial ||
                    renderer.sharedMaterial.shader.name != "Huishan/Island") continue;
                var model = filter.sharedMesh;
                var sectionRun = label.Contains("背岩小洞") ? PavingRun.EastGrotto :
                    label.Contains("背岚短石梯") ? PavingRun.PoetryGrotto : run;
                var stones = PaveStones(model,sectionRun);
                stones.UploadMeshData(true);
                mechanismMeshes.Add(stones);
                var finish = renderer.sharedMaterial;
                var moving = new Material(shader);
                moving.CopyPropertiesFromMaterial(finish);
                arrivalMaterials.Add(moving);
                pavingDraws.Add((stage,filter,renderer,model,stones,finish,moving));
            }
        }
        if (Chapter == 1)
        {
            Prepare(rises[3].path,3,PavingRun.East);
            Prepare(bridgeTerraces.walk,3,PavingRun.North);
            Prepare(bridgeTerraces.west,3,PavingRun.West);
            Prepare(bridgeTerraces.summit,3,PavingRun.Ridge);
        }
        else
        {
            Prepare(rises[2].path,2,Chapter == 2 ? PavingRun.Pond : PavingRun.Eaves);
            Prepare(rises[3].path,3,Chapter == 2 ? PavingRun.Poem : PavingRun.Cave);
        }
    }

    private void PlayPaving(int stage,float time)
    {
        foreach (var draw in pavingDraws)
        {
            if (draw.stage != stage) continue;
            if (time == 0)
            {
                draw.filter.sharedMesh = draw.stones;
                draw.renderer.sharedMaterial = draw.moving;
            }
            draw.moving.SetFloat(GrowthTime,time);
        }
    }

    private void FinishPaving(int stage)
    {
        for (int i=pavingDraws.Count-1; i>=0; i--)
        {
            var draw = pavingDraws[i];
            if (draw.stage != stage) continue;
            draw.filter.sharedMesh = draw.model;
            draw.renderer.sharedMaterial = draw.finish;
            mechanismMeshes.Remove(draw.stones);
            arrivalMaterials.Remove(draw.moving);
            Destroy(draw.stones);
            Destroy(draw.moving);
            pavingDraws.RemoveAt(i);
        }
    }

    private static float StoneTime(PavingRun run, Vector3 p, bool trim)
    {
        static float Along(float a, float b, float value) => Mathf.InverseLerp(a,b,value);
        switch (run)
        {
            case PavingRun.Spring:
                // From the pavilion, turn left across the falls, double back,
                // then descend to the cave. A long rail seats after its flight.
                if (p.z < 5.9f) return trim ? 2.91f : 2.31f + .36f*Along(3.8f,7.6f,
                    p.z + Mathf.Max(0,p.x+2.72f));
                if (p.x < -3.54f) return trim ? 3.45f : 3.18f;
                if (p.x < -.5f && p.z < 7.36f)
                    return trim ? 3.43f : 2.72f + .45f*Along(-1.08f,-3.54f,p.x);
                if (p.x < -.5f) return trim ? 4.06f : 3.24f + .55f*Along(-3.54f,-.5f,p.x);
                if (p.x < .45f && p.y > 3f) return trim ? 3.06f : 2.65f;
                return trim ? 4.60f : 3.85f + .50f*Along(.35f,2.74f,p.x);
            case PavingRun.FallsExit:
                return trim ? 4.74f : 4.41f + .22f*Along(5.85f,5f,p.z);
            case PavingRun.East:
                return trim ? BridgeTerraces.SillTime-TrimTime : .10f + .58f*Along(1.02f,2.86f,p.z);
            case PavingRun.North:
                return trim ? BridgeTerraces.JoinTime-TrimTime :
                    BridgeTerraces.NorthBed + .02f + .53f*Along(4.62f,-1.19f,p.x);
            case PavingRun.West:
                return trim ? BridgeTerraces.JoinTime-TrimTime :
                    BridgeTerraces.WestBed + .02f + .44f*Along(0,5.1f,p.z-1.14f + p.x+5.04f);
            case PavingRun.Ridge:
                // Two short climbs at the front. Follow the rear path from
                // the west bend toward the grotto, then finish the east peak.
                if (trim) return 2.81f;
                float foot = BridgeTerraces.UpperBed + .02f;
                if (p.x < -3.6f) return foot + .14f*Along(3.7f,5.9f,p.z);
                if (p.z > 5.88f) return foot + .17f + .31f*Along(-3.45f,2.4f,p.x);
                if (p.x < 1.65f) return foot + .30f*Along(0,4.5f,p.z-3.75f + p.x+1.96f);
                if (p.x < 2.8f) return foot + .22f*Along(3.60f,5.1f,p.z);
                return foot + .26f + .38f*Along(2.85f,5.35f,p.x);
            case PavingRun.EastGrotto:
                return trim ? 2.89f : 2.40f + .26f*Along(2.80f,4.82f,p.x);
            case PavingRun.Pond:
                return trim ? 2.39f : ApproachBed + .05f + .62f*Along(1.42f,3.35f,p.z);
            case PavingRun.Poem:
                // The player has just arrived by cloud. Pave away from the
                // high landing, following the two descending switchbacks.
                if (trim) return 2.79f + .16f*Along(4.25f,1f,p.y);
                if (p.z < 5.8f)
                {
                    if (p.x < 2.75f) return PoemBed + .06f;
                    if (p.x < 4.52f) return 1.48f + .26f*Along(2.8f,4.5f,p.x);
                    return 1.77f + .35f*Along(5.1f,2.62f,p.z);
                }
                if (p.y > 2.92f && p.z < 7.10f) return 1.56f + .46f*Along(1.3f,-2.65f,p.x);
                return 2.04f + .62f*Along(-2.14f,4.96f,p.x);
            case PavingRun.PoetryGrotto:
                return trim ? 2.93f : 2.42f + .24f*Along(6.91f,6.12f,p.z);
            case PavingRun.Eaves:
                return trim ? 2.35f : ApproachBed + .06f +
                    .55f*Along(0,2.8f,p.x-.90f + Mathf.Max(0,p.z-3.53f));
            default:
                // Only the exposed back path. The light puzzle owns the
                // concealed stair and its contact mesh inside Hanguang Cave.
                return trim ? 2.80f + .12f*Along(4.4f,1.25f,p.y) :
                    CaveBed + .05f + 1.04f*Along(4.42f,1.25f,p.y);
        }
    }

    // These are temporary render meshes. Reuse the bridge cutter's face
    // interpolation and end caps. No extra GameObjects or moving colliders.
    private static Mesh PaveStones(Mesh source, PavingRun run)
    {
        var points = source.vertices;
        var normals = source.normals;
        var colors = source.colors;
        var parts = new Dictionary<Bounds,List<int>>();
        VisitWaterParts(source,(box,a,b,c) => {
            if (!parts.TryGetValue(box,out var indices)) parts.Add(box,indices = new List<int>());
            indices.Add(a); indices.Add(b); indices.Add(c);
        });
        var output = new GapBuffer();
        var roots = new List<Vector4>();
        var motions = new List<Vector4>();
        int steps = 0;
        GapVertex Vertex(int i) => new(points[i],points[i],normals[i],colors[i],Vector2.zero);
        void Stamp(Vector3 center, bool trim)
        {
            float start = StoneTime(run,center,trim);
            var root = new Vector4(center.x,center.y,center.z,start);
            var motion = new Vector4(trim ? TrimTime : SlabTime,(int)Bud.Paving,trim ? .13f : .255f,trim ? 1 : 0);
            while (roots.Count < output.Count) { roots.Add(root); motions.Add(motion); }
        }
        foreach (var part in parts)
        {
            Bounds box = part.Key;
            List<int> faces = part.Value;
            var treads = TreadTops(points, faces);
            if (treads.Count >= 3 && IsFlight(treads))
            {
                var slabs = SliceTreads(faces,treads,Vertex);
                for (int i=0; i<slabs.Length; i++)
                {
                    output.Append(slabs[i]);
                    Stamp(treads[i].center,false);
                }
                steps += slabs.Length;
            }
            else
            {
                for (int k=0; k<faces.Count; k+=3)
                    output.Face(Vertex(faces[k]),Vertex(faces[k+1]),Vertex(faces[k+2]));
                // Long connected rails can also have broad horizontal caps.
                bool trim = treads.Count == 0 || box.size.y > .4f ||
                    Mathf.Min(box.size.x,box.size.z) < .1f;
                var center = box.center;
                center.y = box.max.y;
                Stamp(center,trim);
            }
        }
        var result = output.Make(source.name + " · " + run);
        result.SetUVs(1,roots);
        result.SetUVs(2,motions);
        var bounds = result.bounds;
        bounds.Expand(.65f);
        result.bounds = bounds;
        if (steps > 0) Debug.Log($"PAVING {run}: {steps} treads on {source.name}");
        return result;
    }

    private static List<Bounds> TreadTops(Vector3[] points, List<int> faces)
    {
        // Each real tread has a broad horizontal top with two triangles.
        // Bevels, perforated rails and fine inlay never qualify as treads.
        var tops = new SortedDictionary<int,Bounds>();
        for (int k=0; k<faces.Count; k+=3)
        {
            Vector3 a = points[faces[k]], b = points[faces[k+1]], c = points[faces[k+2]];
            if (Mathf.Abs(b.y-a.y) > .001f || Mathf.Abs(c.y-a.y) > .001f ||
                Vector3.Cross(b-a,c-a).y < .055f) continue;
            int level = Mathf.RoundToInt(a.y*1000);
            if (!tops.TryGetValue(level,out Bounds top)) top = new Bounds(a,Vector3.zero);
            top.Encapsulate(a); top.Encapsulate(b); top.Encapsulate(c);
            tops[level] = top;
        }
        return new List<Bounds>(tops.Values);
    }

    private static bool IsFlight(List<Bounds> tops)
    {
        for (int i=1; i<tops.Count; i++)
        {
            var delta = tops[i].center - tops[i-1].center;
            if (delta.y < .045f || delta.y > .22f || delta.magnitude > .55f) return false;
        }
        return true;
    }

    private static GapBuffer[] SliceTreads(List<int> faces, List<Bounds> tops, System.Func<int,GapVertex> vertex)
    {
        var blocks = new GapBuffer[tops.Count];
        var cuts = new Plane[tops.Count-1];
        var caps = new GapSection[cuts.Length];
        for (int i=0; i<blocks.Length; i++)
        {
            blocks[i] = new GapBuffer();
            if (i == 0) continue;
            Vector3 a = tops[i-1].center, b = tops[i].center;
            Vector3 axis = Vector3.ProjectOnPlane(b-a,Vector3.up).normalized;
            // Bias just into the lower bevel so the riser travels with the
            // upper tread and never becomes a separate wafer of stone.
            cuts[i-1] = new Plane(axis,(a+b)*.5f-axis*.003f);
            caps[i-1] = new GapSection();
        }
        var rest = new List<GapVertex>(6);
        var low = new List<GapVertex>(6);
        var high = new List<GapVertex>(6);
        for (int k=0; k<faces.Count; k+=3)
        {
            rest.Clear();
            rest.Add(vertex(faces[k])); rest.Add(vertex(faces[k+1])); rest.Add(vertex(faces[k+2]));
            for (int i=0; i<cuts.Length && rest.Count>=3; i++)
            {
                low.Clear(); high.Clear();
                GapVertex last = rest[^1];
                float d = cuts[i].GetDistanceToPoint(last.point);
                foreach (var next in rest)
                {
                    float e = cuts[i].GetDistanceToPoint(next.point);
                    if ((d<0) != (e<0))
                    {
                        GapVertex hit = GapVertex.Blend(last,next,d/(d-e));
                        low.Add(hit); high.Add(hit);
                    }
                    (e<0 ? low : high).Add(next);
                    last = next; d = e;
                }
                blocks[i].Polygon(low);
                if (high.Count >= 3 && low.Count >= 3)
                    for (int j=0; j<low.Count; j++)
                    {
                        GapVertex a=low[j], b=low[(j+1)%low.Count];
                        if (Mathf.Abs(cuts[i].GetDistanceToPoint(a.point)) < .00005f &&
                            Mathf.Abs(cuts[i].GetDistanceToPoint(b.point)) < .00005f) caps[i].Edge(a,b);
                    }
                (rest,high) = (high,rest);
            }
            blocks[^1].Polygon(rest);
        }
        for (int i=0; i<cuts.Length; i++) caps[i].Cap(blocks[i+1],blocks[i],cuts[i].normal);
        return blocks;
    }
}
