using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GardenPuzzle
{
    private const float CaveSunMin = 78f, CaveSunMax = 116f, CaveSunHome = 87f;
    private const float CaveBeamHalfAngle = 4.2f;
    private const float CaveStepTolerance = 5.2f;
    private const float HoleLeft = -1.89f, HoleRight = -.99f, HoleFront = 5.39f, HoleBack = 6.47f;
    private const float HoleBase = 5.32f;
    private const string CaveBodyName = "涵光洞穿山岩腔";
    private static readonly Vector3 CaveBeamSource = new(-1.28f, 6.42f, 5.905f);
    private static readonly Vector3 CaveStepProbe = new(-1.28f, 3.74f, 5.12f);
    private static readonly float CaveStepFocus = 90 + Mathf.Atan2(CaveBeamSource.z - CaveStepProbe.z,
        CaveBeamSource.y - CaveStepProbe.y) * Mathf.Rad2Deg;
    private static readonly int CaveTint = Shader.PropertyToID("_Tint"), CaveOpacity = Shader.PropertyToID("_Opacity"),
        CaveShimmer = Shader.PropertyToID("_Shimmer"), CaveBeamGlow = Shader.PropertyToID("_BeamGlow"),
        CaveReveal = Shader.PropertyToID("_CaveReveal");
    private Light caveSun;
    private Material caveFade, caveBeamMaterial, caveStone, cavePorcelainStone, caveStairShardMaterial, caveStairMoteMaterial;
    private MaterialPropertyBlock caveSurfaceState;
    private Transform caveBeam, caveStairShardRoot;
    private GameObject caveStairMotes;
    private readonly List<Collider> caveOccluders = new();
    private readonly List<(Transform piece, Vector3 rest, Vector3 drift, float phase, float spin, float size, float stepOrder)> caveStairShards = new();
    private Renderer caveStairs;
    private MeshFilter caveFlight;
    private Mesh caveWholeFlight, caveMovingFlight;
    private Vector3[] caveRestPoints, caveFramePoints;
    private readonly List<(int end, Vector3 pivot, Vector3 side, float start)> caveTreads = new();
    private float caveDrawnWeight = -1f;
    private Collider caveStairContact;
    private Path caveStairPath, caveInnerPath;
    private float caveSunAngle = CaveSunHome, caveSunTarget = CaveSunHome;
    private readonly CaveLightState caveStepState = new(false);
    private bool caveBeamHeld, caveRoadKept, caveStairsWereLit;
    private Vector2 caveBeamPress, caveBeamDragAxis;
    private float caveBeamPressAngle, caveDegreesPerPixel, caveBeamLength;
    private bool CaveControls => Chapter == 3 && caveSun && islandStage == 3 && !growingIsland && !finished && !caveRoadKept;

    // Complete the last tread at the same instant the path becomes walkable.
    private const float CaveReadyWeight = .86f;
    private const float CaveTreadSpan = .17f;
    private const float CaveStairRevealDuration = 1.45f / TrailRevealSpeed;

    private sealed class CaveLightState
    {
        private bool candidate;
        private float held;
        internal bool Lit { get; private set; }
        internal float Weight { get; private set; }
        internal CaveLightState(bool initial) { candidate = Lit = initial; Weight = initial ? 1 : 0; }
        internal void Update(bool exposed, float dt)
        {
            if (candidate != exposed) { candidate = exposed; held = 0; }
            else held += dt;
            if (held >= .12f) Lit = candidate;
            float duration = Lit ? CaveStairRevealDuration : .68f;
            Weight = Mathf.MoveTowards(Weight, Lit ? 1 : 0, dt / duration);
        }
    }

    private void BuildCaveSun()
    {
        caveFade = new Material(Shader.Find("Huishan/Cave Light Fade"));
        caveBeamMaterial = new Material(caveFade) { renderQueue = (int)RenderQueue.Transparent + 8 };
        caveBeamMaterial.EnableKeyword("CAVE_SPOT_BEAM");
        caveSurfaceState = new MaterialPropertyBlock();
        caveSun = new GameObject("天窗 · 可拖動的聚光").AddComponent<Light>();
        caveSun.transform.SetParent(rises[3].landings, false);
        caveSun.transform.SetLocalPositionAndRotation(CaveBeamSource, Quaternion.Euler(CaveSunHome, 0, 0));
        caveSun.type = LightType.Spot;
        caveSun.spotAngle = 11.5f;
        caveSun.innerSpotAngle = 4.2f;
        caveSun.range = 6.2f;
        caveSun.color = new Color(1f, .86f, .65f);
        caveSun.intensity = 1.9f;
        caveSun.shadows = LightShadows.Soft;
        caveSun.shadowStrength = .9f;
        caveSun.shadowNormalBias = .25f;
        caveSun.enabled = false;

        Shader porcelainShader = Shader.Find(ArchitectureLook.ShaderName);
        if (porcelainShader)
        {
            cavePorcelainStone = new Material(porcelainShader) { name = "Cave stairs · porcelain" };
            cavePorcelainStone.SetFloat("_Part", (float)ArchitectureLook.Part.Stone);
            cavePorcelainStone.SetFloat("_InnerLight", 1f);
            cavePorcelainStone.SetFloat("_EdgeLight", 1f);
            cavePorcelainStone.SetFloat("_Translucency", 0f);
            cavePorcelainStone.SetFloat("_HaloStrength", .65f);
            cavePorcelainStone.SetFloat("_LitEmissionScale", .70f);
            cavePorcelainStone.SetFloat("_IsFragment", 0f);
            cavePorcelainStone.SetFloat(CaveReveal, 1f);

            caveStairShardMaterial = new Material(porcelainShader) { name = "Cave stair shards · porcelain" };
            caveStairShardMaterial.renderQueue = (int)RenderQueue.Geometry + 451;
            caveStairShardMaterial.SetFloat("_Part", (float)ArchitectureLook.Part.Stone);
            caveStairShardMaterial.SetFloat("_IsFragment", 1f);
            caveStairShardMaterial.SetFloat("_FragmentChroma", 1f);
        }

        foreach (MeshFilter filter in rises[3].path.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!filter.name.Contains(CaveBodyName)) continue;
            var stairs = SeparateCaveStairs(filter.sharedMesh, out Mesh rest);
            if (!stairs) continue;
            caveStone = cavePorcelainStone ? cavePorcelainStone : filter.GetComponent<Renderer>().sharedMaterial;
            filter.sharedMesh = rest;
            var child = NewPiece(filter.transform, true);
            child.name = "天光 · 原石階";
            caveFlight = child.GetComponent<MeshFilter>();
            caveFlight.sharedMesh = caveWholeFlight = stairs;
            PrepareCaveTreads(stairs);
            caveStairs = child.GetComponent<Renderer>();
            caveStairs.sharedMaterial = caveStone;
            caveStairs.shadowCastingMode = ShadowCastingMode.Off;
            caveStairs.enabled = false;
            break;
        }
        foreach (MeshFilter filter in rises[3].rock.GetComponentsInChildren<MeshFilter>(true))
            if (filter.name.Contains(CaveBodyName)) filter.sharedMesh = CutCaveRoof(filter.sharedMesh);

        foreach (MeshCollider stone in rises[3].floor.GetComponentsInChildren<MeshCollider>(true))
        {
            if (stone.name.Contains(CaveBodyName))
            {
                // Remove the original tread contact, not just its renderer. Keep a
                // separate collider for the treads and the cut shell for sunlight.
                var stairs = SeparateCaveStairs(stone.sharedMesh, out Mesh rest);
                if (stairs)
                {
                    var part = NewPiece(stone.transform, false);
                    part.name = "天光 · 石階接觸面";
                    var contact = part.GetComponent<MeshCollider>();
                    contact.sharedMesh = stairs;
                    contact.enabled = false;
                    caveStairContact = contact;
                }
                stone.sharedMesh = CutCaveRoof(rest ? rest : stone.sharedMesh);
                caveOccluders.Add(stone);
                continue;
            }
        }

        var ray = new GameObject("天窗 · 窄光錐");
        caveBeam = ray.transform;
        caveBeam.SetParent(caveSun.transform, false);
        var volume = MakeCaveBeam();
        mechanismMeshes.Add(volume);
        ray.AddComponent<MeshFilter>().sharedMesh = volume;
        var beamRenderer = ray.AddComponent<MeshRenderer>();
        beamRenderer.sharedMaterial = caveBeamMaterial;
        beamRenderer.shadowCastingMode = ShadowCastingMode.Off;
        beamRenderer.receiveShadows = false;
        ray.SetActive(false);
        BuildCaveStairMotes();
        BuildCaveStairShards();
        if (!caveStairs || !caveStairContact) Debug.LogError("CAVE LIGHT: original stair geometry was not found.");
    }

    // The porcelain and the glow mask must use the same geometry. Partition
    // once along the real flight axis, including the risers and bevels. The
    // unsliced mesh is kept for the final pose and never drawn underneath.
    private void PrepareCaveTreads(Mesh stairs)
    {
        Vector3[] points = stairs.vertices, normals = stairs.normals;
        Color[] colors = stairs.colors;
        var faces = new List<int>(stairs.triangles);
        var tops = TreadTops(points, faces);
        if (tops.Count < 2 || !IsFlight(tops))
        {
            Debug.LogWarning("Cave treads not found. Showing the complete flight only at the walking threshold.");
            return;
        }
        GapVertex Vertex(int i) => new(points[i], points[i], normals[i],
            colors.Length == points.Length ? colors[i] : Color.white, Vector2.zero);
        var pieces = SliceTreads(faces, tops, Vertex);
        var result = new GapBuffer();
        var times = new List<Vector2>();
        for (int i = 0; i < pieces.Length; ++i)
        {
            var center = tops[i].center;
            var stride = i == 0 ? tops[1].center - center : center - tops[i-1].center;
            var edge = center - new Vector3(.5f * stride.x, stride.y, .5f * stride.z);
            float start = (CaveReadyWeight - CaveTreadSpan) * i / (pieces.Length - 1);
            result.Append(pieces[i]);
            var side = Vector3.Cross(Vector3.up, stride).normalized;
            caveTreads.Add((result.Count, edge, side, start));
            while (times.Count < result.Count) times.Add(new Vector2(start, CaveTreadSpan));
        }
        caveMovingFlight = result.Make("天光 · 逐級鋪石");
        caveMovingFlight.SetUVs(1, times);
        caveMovingFlight.MarkDynamic();
        mechanismMeshes.Add(caveMovingFlight);
        caveRestPoints = caveMovingFlight.vertices;
        caveFramePoints = new Vector3[caveRestPoints.Length];
    }

    private void PoseCaveTreads(float raw)
    {
        float phase = Mathf.Min(raw, CaveReadyWeight);
        if (phase == caveDrawnWeight) return;
        caveDrawnWeight = phase;
        bool whole = phase >= CaveReadyWeight;
        caveStairs.enabled = whole || (phase > 0 && caveMovingFlight);
        if (whole || !caveStairs.enabled)
        {
            caveFlight.sharedMesh = caveWholeFlight;
            if (cavePorcelainStone) cavePorcelainStone.SetFloat(CaveReveal, 1f);
            return;
        }

        // Grow flat treads out of the preceding lip. All vertices of an
        // unopened stone coincide. Reversing the light retraces the same pose.
        int first = 0;
        Vector3 lip = caveTreads[0].pivot;
        for (int index = 0; index < caveTreads.Count; ++index)
        {
            var tread = caveTreads[index];
            float t = Mathf.Clamp01((phase - tread.start) / CaveTreadSpan);
            // Spread the leading edge across the flight first, then lay the
            // stone away from that edge. Keep adjacent slabs in contact even
            // while the preceding stone is still extending or withdrawing.
            float depth = Mathf.SmoothStep(0, 1, t);
            if (t >= 1f)
                Array.Copy(caveRestPoints, first, caveFramePoints, first, tread.end - first);
            else if (t <= 0f)
                Array.Fill(caveFramePoints, tread.pivot, first, tread.end - first);
            else
            {
                float width = Mathf.SmoothStep(0, 1, t * 2f);
                for (int i = first; i < tread.end; ++i)
                {
                    Vector3 delta = caveRestPoints[i] - tread.pivot;
                    Vector3 across = tread.side * Vector3.Dot(delta, tread.side);
                    caveFramePoints[i] = lip + delta * depth + across * (width - depth);
                }
            }
            if (index + 1 < caveTreads.Count)
            {
                Vector3 next = caveTreads[index + 1].pivot;
                lip = t >= 1f ? next : lip + (next - tread.pivot) * depth;
            }
            first = tread.end;
        }
        caveMovingFlight.SetVertices(caveFramePoints);
        if (caveFlight.sharedMesh != caveMovingFlight) caveFlight.sharedMesh = caveMovingFlight;
        if (cavePorcelainStone) cavePorcelainStone.SetFloat(CaveReveal, phase);
    }

    private void BuildCaveStairShards()
    {
        if (!caveStairShardMaterial) return;
        var holder = new GameObject("天光 · 石階殘構碎片");
        caveStairShardRoot = holder.transform;
        caveStairShardRoot.SetParent(transform, false);
        const int count = 26;
        for (int i = 0; i < count; i++)
        {
            float stepOrder = i / (float)(count - 1);
            float z = Mathf.Lerp(4.92f, 6.76f, stepOrder);
            float baseY = Mathf.Lerp(3.52f, 4.34f, stepOrder);
            float centerX = Mathf.Lerp(-1.26f, -1.78f, stepOrder);
            float side = (i % 2 == 0 ? -1f : 1f) * (.26f + .24f * Mathf.Repeat(i * .618f, 1f));
            float heightOffset = .06f + .36f * Mathf.Repeat(i * .438f + .19f, 1f);
            Vector3 rest = new(centerX + side, baseY + heightOffset, z + (Mathf.Repeat(i * .37f, 1f) - .5f) * .18f);
            Vector3 drift = new(side * .36f, -.06f, (Mathf.Repeat(i * .73f, 1f) - .5f) * .18f);
            float size = .045f + .012f * (i % 4);
            var piece = new GameObject($"石階碎片 {i + 1:00}");
            piece.transform.SetParent(caveStairShardRoot, false);
            piece.transform.localPosition = rest;
            piece.transform.localRotation = Quaternion.Euler((i * 53) % 360, (i * 79) % 360, (i * 31) % 360);
            piece.transform.localScale = Vector3.zero;
            var shardMesh = GardenFragments.BuildShard(i + 11);
            mechanismMeshes.Add(shardMesh);
            piece.AddComponent<MeshFilter>().sharedMesh = shardMesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = caveStairShardMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            caveStairShards.Add((piece.transform, rest, drift, (i * 1.63f) % (Mathf.PI * 2f), .12f + .07f * (i % 4), size, stepOrder));
        }
        holder.SetActive(false);
    }

    private void BuildCaveStairMotes()
    {
        Shader shader = Shader.Find("Huishan/ObjectMotes");
        if (!shader) return;
        caveStairMoteMaterial = new Material(shader) { name = "Cave stair reveal motes" };
        caveStairMoteMaterial.SetFloat("_Brightness", 0f);
        GardenObjectMotes.Attach(rises[3].landings, caveStairMoteMaterial,
            new GardenObjectMotes.Emitter(new Vector3(-1.32f, 3.72f, 5.18f), new Vector3(.34f, .24f, .34f), GardenObjectMotes.WarmGold, 10),
            new GardenObjectMotes.Emitter(new Vector3(-1.42f, 3.92f, 5.65f), new Vector3(.36f, .28f, .42f), new Color(.52f, .92f, 1f), 10),
            new GardenObjectMotes.Emitter(new Vector3(-1.52f, 4.14f, 6.18f), new Vector3(.36f, .26f, .42f), GardenObjectMotes.WarmGold, 8));
        Transform motes = rises[3].landings.Find("浮光粒子");
        if (motes)
        {
            motes.name = "天光 · 石階微光點";
            caveStairMotes = motes.gameObject;
            caveStairMotes.SetActive(false);
        }
    }

    private Mesh SeparateCaveStairs(Mesh mesh, out Mesh rest)
    {
        var stairFaces = new List<int>();
        var otherFaces = new List<int>();
        VisitWaterParts(mesh, (bounds, a, b, c) => {
            bool staircase = Mathf.Abs(bounds.min.z - 4.92f) < .045f &&
                Mathf.Abs(bounds.max.z - 7.15f) < .045f && Mathf.Abs(bounds.max.y - 4.40f) < .035f;
            var faces = staircase ? stairFaces : otherFaces;
            faces.Add(a); faces.Add(b); faces.Add(c);
        });
        rest = null;
        if (stairFaces.Count == 0) return null;
        rest = Piece(otherFaces);
        return Piece(stairFaces);

        Mesh Piece(List<int> faces)
        {
            Mesh copy = Instantiate(mesh);
            copy.SetTriangles(faces, 0);
            mechanismMeshes.Add(copy);
            return copy;
        }
    }

    // Carve the same opening in rendered rock and the original collision mesh.
    // Partition triangles against the sides of the open prism, retaining the outside.
    private Mesh CutCaveRoof(Mesh mesh)
    {
        var positions = mesh.vertices;
        var pigments = mesh.colors;
        bool hasPigment = pigments.Length == positions.Length;
        var vertices = new List<Vector3>();
        var colors = new List<Color>();
        var indices = new List<int>();
        var triangles = mesh.triangles;
        var bounds = new[] { HoleLeft, -HoleRight, HoleBase, HoleFront, -HoleBack };
        for (int i = 0; i < triangles.Length; i += 3)
        {
            var polygon = new List<(Vector3 p, Color c)>(3);
            for (int j = 0; j < 3; ++j)
            {
                int k = triangles[i + j];
                polygon.Add((positions[k], hasPigment ? pigments[k] : Color.white));
            }
            for (int side = 0; side < bounds.Length && polygon.Count >= 3; side++)
            {
                Add(Clip(polygon, side, false));
                polygon = Clip(polygon, side, true);
            }
        }
        var cut = new Mesh { name = mesh.name + " · 天窗" };
        cut.SetVertices(vertices);
        cut.SetColors(colors);
        cut.SetTriangles(indices, 0);
        cut.RecalculateNormals();
        cut.RecalculateBounds();
        mechanismMeshes.Add(cut);
        return cut;

        float Distance(Vector3 p, int side) => (side switch { 0 => p.x, 1 => -p.x, 2 => p.y, 3 => p.z, _ => -p.z }) - bounds[side];
        List<(Vector3 p, Color c)> Clip(List<(Vector3 p, Color c)> input, int side, bool inside)
        {
            var result = new List<(Vector3 p, Color c)>(5);
            var previous = input[^1];
            float old = Distance(previous.p, side);
            foreach (var next in input)
            {
                float value = Distance(next.p, side);
                bool keep = inside ? value >= 0 : value < 0;
                if (keep != (inside ? old >= 0 : old < 0))
                {
                    float t = old / (old - value);
                    result.Add((Vector3.LerpUnclamped(previous.p, next.p, t), Color.LerpUnclamped(previous.c, next.c, t)));
                }
                if (keep) result.Add(next);
                old = value;
                previous = next;
            }
            return result;
        }
        void Add(List<(Vector3 p, Color c)> poly)
        {
            for (int j = 1; j + 1 < poly.Count; j++)
            {
                if (Vector3.Cross(poly[j].p - poly[0].p, poly[j + 1].p - poly[0].p).sqrMagnitude < 1e-11f) continue;
                foreach (var v in new[] { poly[0], poly[j], poly[j + 1] })
                {
                    indices.Add(vertices.Count); vertices.Add(v.p); colors.Add(v.c);
                }
            }
        }
    }

    private bool CaveSunReaches(Vector3 probe)
    {
        Vector3 towardsSource = caveSun.transform.position - probe;
        float distance = towardsSource.magnitude;
        Vector3 reverse = towardsSource / distance;
        // Reverse raycast toward the skylight source: if the beam cone covers the probe
        // and the cut cave ceiling does not block the reverse ray, the stairs are lit.
        if (distance > caveSun.range || Vector3.Dot(-reverse, caveSun.transform.forward) <
            Mathf.Cos(CaveStepTolerance * Mathf.Deg2Rad)) return false;
        var ray = new Ray(probe + reverse * .018f, reverse);
        foreach (var rock in caveOccluders)
            if (rock && rock.enabled && rock.gameObject.activeInHierarchy &&
                rock.Raycast(ray, out var hit, distance - .018f) && hit.point.y > 4.65f)
                return false;
        return true;
    }

    private float CaveBeamFloorDistance(Ray ray)
    {
        // Extend the soft volumetric cone well down through the cavern so it fades out
        // smoothly in space without any visible mid-air cutoff.
        return (ray.origin.y - 2.35f) / Mathf.Max(.15f, -ray.direction.y);
    }

    private void SetCaveSun(float angle)
    {
        float clamped = Mathf.Clamp(angle, CaveSunMin, CaveSunMax);
        if (Mathf.Abs(clamped - CaveStepFocus) <= 2.4f)
            clamped = Mathf.Lerp(clamped, CaveStepFocus, .55f);
        caveSunTarget = clamped;
    }

    private void TickCaveSun()
    {
        if (!caveSun || islandStage != 3 || growingIsland || finished) return;
        float dt = Time.unscaledDeltaTime;
        if (CaveControls && !verify && !GardenUiOpen && !moving && !atmosphereMenuOpen && !chicken.IsOrbitDragging && !caveBeamHeld)
        {
            float key = 0f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.UpArrow)) key += 1f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.DownArrow)) key -= 1f;
            if (key != 0f) SetCaveSun(caveSunTarget + key * dt * 26f);
        }
        caveSunAngle = Mathf.MoveTowards(caveSunAngle, caveSunTarget, dt * 130f);
        caveSun.transform.localRotation = Quaternion.Euler(caveSunAngle, 0f, 0f);
        Vector3 direction = caveSun.transform.forward;
        var currentPath = cursor.rail?.path;
        bool onStairs = moving && (currentPath == caveStairPath || currentPath == caveInnerPath);
        bool atInner = at == CaveBend || at == exit || caveRoadKept;
        bool wasReady = CaveStairsReady;
        caveStepState.Update(CaveSunReaches(CaveStepProbe) || onStairs || atInner, dt);
        TickCaveHarp(dt);
        if (caveStepState.Lit != caveStairsWereLit)
            caveStairsWereLit = caveStepState.Lit;
        if (!wasReady && CaveStairsReady && caveBendLanding != null) caveBendLanding.Pulse();
        if (caveStairContact) caveStairContact.enabled = CaveStairsReady;
        if (caveStairs)
        {
            float raw = caveStepState.Weight;
            float weight = Mathf.SmoothStep(0, 1, raw);
            PoseCaveTreads(raw);
            Material mat = caveStone ? caveStone : caveFade;
            if (caveStairs.sharedMaterial != mat) caveStairs.sharedMaterial = mat;
            float crest = Mathf.Sin(raw * Mathf.PI);
            if (mat == caveFade)
                CaveShadeSurface(caveStairs, Color.white, raw, .32f * weight + .65f * crest);
            else
                caveStairs.SetPropertyBlock(null);
            if (caveStairMotes && caveStairMoteMaterial)
            {
                float moteGlow = Mathf.Clamp01(crest * 1.15f + weight * .28f);
                caveStairMotes.SetActive(moteGlow > .02f);
                caveStairMoteMaterial.SetFloat("_Brightness", moteGlow * .72f);
            }
            UpdateCaveStairShards(raw);
        }
        var beamRay = new Ray(caveSun.transform.position, direction);
        caveBeamLength = CaveBeamFloorDistance(beamRay);
        caveBeam.localScale = Vector3.one * caveBeamLength;
        caveSun.enabled = true;
        caveBeam.gameObject.SetActive(true);
        caveBeamMaterial.SetFloat(CaveBeamGlow, caveBeamHeld ? .92f : CaveStairsReady ? .82f : .68f);
        UpdateCaveLightMarks();
    }

    private bool CaveStairsReady => caveStairContact && caveStepState.Lit && caveStepState.Weight >= CaveReadyWeight;

    private void CaveShadeSurface(Renderer surface, Color tint, float alpha, float shimmer)
    {
        caveSurfaceState.Clear();
        caveSurfaceState.SetColor(CaveTint, tint);
        caveSurfaceState.SetFloat(CaveOpacity, alpha);
        caveSurfaceState.SetFloat(CaveShimmer, shimmer);
        surface.SetPropertyBlock(caveSurfaceState);
    }

    private void UpdateCaveStairShards(float raw)
    {
        if (!caveStairShardRoot) return;
        bool visible = raw > .005f && raw < CaveReadyWeight;
        if (caveStairShardRoot.gameObject.activeSelf != visible)
            caveStairShardRoot.gameObject.SetActive(visible);
        if (!visible) return;
        float t = Time.unscaledTime;
        for (int i = 0; i < caveStairShards.Count; i++)
        {
            var shard = caveStairShards[i];
            float start = shard.stepOrder * (CaveReadyWeight - CaveTreadSpan);
            float localReveal = Mathf.SmoothStep(0f, 1f, (raw - start) / CaveTreadSpan);
            if (localReveal <= 0 || localReveal >= 1)
            {
                shard.piece.localScale = Vector3.zero;
                continue;
            }
            float transitionSwirl = Mathf.Sin(localReveal * Mathf.PI);
            Vector3 bob = new(
                Mathf.Sin(t * .42f + shard.phase) * .08f,
                Mathf.Sin(t * .65f + shard.phase * 1.5f) * .11f + transitionSwirl * .14f,
                Mathf.Cos(t * .36f + shard.phase) * .08f);
            shard.piece.localPosition = Vector3.Lerp(shard.rest + shard.drift, shard.rest, localReveal) + bob;
            shard.piece.localScale = Vector3.one * (shard.size * transitionSwirl);
            float spinRate = shard.spin * (1f + transitionSwirl * 2.4f);
            shard.piece.localRotation = Quaternion.Euler(
                (i * 53 + t * spinRate * 32f) % 360f,
                (i * 79 + t * spinRate * 48f) % 360f,
                (i * 31 + t * spinRate * 20f) % 360f);
        }
    }

    private static Mesh MakeCaveBeam()
    {
        const int sides = 40;
        var vertices = new Vector3[sides * 2];
        var uv = new Vector2[vertices.Length];
        var normals = new Vector3[vertices.Length];
        var triangles = new int[sides * 6];
        float spread = Mathf.Tan(CaveBeamHalfAngle * Mathf.Deg2Rad);
        for (int i = 0; i < sides; i++)
        {
            float angle = i * 2 * Mathf.PI / sides;
            var radial = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0);
            vertices[i] = radial * .003f + Vector3.forward * .025f;
            vertices[sides + i] = radial * spread + Vector3.forward;
            normals[i] = normals[sides + i] = radial;
            uv[i] = Vector2.zero;
            uv[sides + i] = Vector2.up;
            int next = (i + 1) % sides, t = i * 6;
            triangles[t] = i; triangles[t + 1] = next; triangles[t + 2] = i + sides;
            triangles[t + 3] = next; triangles[t + 4] = next + sides; triangles[t + 5] = i + sides;
        }
        var mesh = new Mesh { name = "天窗 · 柔邊光錐", vertices = vertices, normals = normals, uv = uv, triangles = triangles };
        mesh.RecalculateBounds();
        return mesh;
    }

    private Vector3 CaveBeamPoint(float angle, float distance) =>
        View.WorldToScreenPoint(caveSun.transform.position + Quaternion.Euler(angle, 0f, 0f) * Vector3.forward * distance);

    private bool CaveBeamHit(Vector2 screen)
    {
        if (!CaveControls || !caveBeam.gameObject.activeSelf || !View.pixelRect.Contains(screen)) return false;
        Vector3 start = CaveBeamPoint(caveSunAngle, .12f);
        Vector3 end = CaveBeamPoint(caveSunAngle, caveBeamLength * .82f);
        if (start.z <= 0 || end.z <= 0) return false;
        Vector2 shaft = (Vector2)(end - start);
        float t = Mathf.Clamp01(Vector2.Dot(screen - (Vector2)start, shaft) / Mathf.Max(1, shaft.sqrMagnitude));
        float radius = Mathf.Max(38f, View.pixelHeight * .068f);
        return Vector2.Distance(screen, (Vector2)start + shaft * t) <= radius;
    }

    private bool CaveBeamPointer(Vector2 screen, int phase)
    {
        if (caveBeamHeld)
        {
            if (phase == 1 || phase == 2)
            {
                Vector2 delta = screen - caveBeamPress;
                float along = Vector2.Dot(delta, caveBeamDragAxis);
                float fallback = (-delta.x * .85f - delta.y * .45f);
                float pixels = Mathf.Abs(along) >= Mathf.Abs(fallback) * .45f ? along : fallback;
                SetCaveSun(caveBeamPressAngle + pixels * caveDegreesPerPixel);
            }
            if (phase >= 2) caveBeamHeld = false;
            return true;
        }
        if (phase != 0 || !CaveBeamHit(screen)) return false;
        float distance = Mathf.Min(caveBeamLength * .88f, 2.64f);
        Vector2 tangent = CaveBeamPoint(caveSunAngle + 1, distance) - CaveBeamPoint(caveSunAngle - 1, distance);
        caveBeamDragAxis = tangent.sqrMagnitude > .25f ? tangent.normalized : new Vector2(-.85f, -.52f).normalized;
        caveDegreesPerPixel = 2f / Mathf.Clamp(tangent.magnitude, View.pixelHeight / 250f, View.pixelHeight / 85f);
        caveBeamPress = screen;
        caveBeamPressAngle = caveSunAngle;
        caveBeamHeld = true;
        return true;
    }

    private void UpdateCaveLightMarks()
    {
        bool inner = at == CaveBend || at == exit;
        bool idle = !moving && !growingIsland && !GardenUiOpen && !finished && islandStage == 3;
        bool gallery = at is LowerEave or UpperEave || cursor.rail?.path.to is LowerEave or UpperEave;
        ShowRouteMark(caveTowerDot, idle && (at == station || gallery && at != UpperEave));
        ShowRouteMark(caveReturnDot, idle && gallery);
        ShowRouteMark(caveDeskStep, idle && !inner && at != station && !gallery);
        // Let the illuminated geometry teach the interaction; no floating ribbons.
        ShowRouteMark(caveBendLanding, keeperSpoken && CaveStairsReady && !inner);
        ShowRouteMark(caveFinalLanding, at == CaveBend && CaveStairsReady);
    }
}
