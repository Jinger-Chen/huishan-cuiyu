using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private const int PondPage = 1;
    private const int CloudPage = 2;
    private const int PersistCloud = 1 << 2;
    private const int PoetryEntranceLook = 2;
    private const int PoetryFork = 10;
    private const int PoetryPond = 11;
    private const int CloudShoulder = 12;
    private const int CloudLookout = 13;
    private const int CaveRearTurn = 14;
    private const int PoetryGalleryTurn = 15;
    private const int PoetryGallery = 16;
    private const int PoetryLowTurn = 17;
    private const int PoetryEastTerrace = 18;
    private static readonly Color CloudWhite = new(.80f, .94f, 1f);
    private static readonly Color PondWarm = new(1f, .89f, .67f);

    private Transform cloudAssembly;
    private Path cloudRail;
    private Material cloudSurface;
    private Mesh ruyi;
    private GameObject poetryPaper;
    private GardenOrbit poetryOrbit;
    private LightCue poetryForkCue, poetryWaterCue, poetryShoulderCue, poetryCaveCue;
    private LightCue cloudNearCue, cloudFarCue, poetryDeskCue, poetryExitCue;
    private LightCue poetryEntryMark, poetryPondOuterMark, poetryPondInnerMark, poetryCloudMark;
    private Vector3 poetryEntryGlyph, poetryPondGlyph, poetryCloudGlyph;
    private int poemObservations, poetryLastStop, poetryView, pressedPoetryMarker, cloudDock;
    private bool pressedCloud, ridingCloud, poetrySeenCloud;
    private float cloudHeight;
    private float poetryPaperReveal;

    private void ConfigurePoetry()
    {
        if (!cloudAssembly)
        {
            poetryOrbit = View.GetComponent<GardenOrbit>();
            if (stonework) Destroy(stonework.gameObject);
            stonework = null;

            Path entryStair = paths[0];
            Path lowerAscent = paths[1];
            // Follow the actual tread centres. The last flight opens onto the
            // side of the pavilion, on the same axis as the writing table.
            stops[PoetryEntranceLook].position = new Vector3(-3.56f, 2.84f, .66f);
            stops[stamp].position = new Vector3(-1.10f, 4.23f, 3.46f);
            Path oldRear = paths[5];
            Path oldCave = paths[6];
            var newStops = new List<Stop>(stops);
            Vector3 far = new(-1.55f, 4.23f, 3.46f);
            newStops.Add(new Stop { label = "石径分岔", position = new Vector3(-3.56f, 3.47f, 2.81f) });
            newStops.Add(new Stop { label = "方塘观景点", position = new Vector3(-3.29f, 3.47f, 2.91f) });
            newStops.Add(new Stop { label = "石坪候云", position = new Vector3(-3.97f, 3.47f, 3.46f) });
            newStops.Add(new Stop { label = "诗亭门前", position = far });
            newStops.Add(new Stop { label = "背岚石梯转折", position = oldCave.bends[2] });
            newStops.Add(new Stop { label = "岩廊分岔", position = lowerAscent.bends[2] });
            newStops.Add(new Stop { label = "方塘水台", position = new Vector3(-4.621f, .362f, -1.065f) });
            newStops.Add(new Stop { label = "山腰分岔", position = entryStair.bends[4] });
            newStops.Add(new Stop { label = "东崖洞台", position = new Vector3(5.52f, .81f, -1.04f) });
            stops = newStops.ToArray();

            var newPaths = new List<Path>
            {
                paths[4], paths[7], paths[8],
                PoetryTrail(0, PoetryLowTurn, entryStair.bends[..4]),
                PoetryTrail(PoetryLowTurn, 1, entryStair.bends[5..]),
                PoetryTrail(PoetryLowTurn, PoetryEastTerrace, new Vector3(.72f, .91f, -2.05f),
                    new Vector3(.753f, .913f, -1.59f), new Vector3(.66f, 1.028f, -.245f),
                    new Vector3(1.46f, 1.094f, .17f), new Vector3(2.694f, 1.102f, -.075f),
                    new Vector3(3.78f, 1.132f, -.382f)),
                PoetryTrail(1, PoetryGalleryTurn, lowerAscent.bends[..2]),
                PoetryTrail(PoetryGalleryTurn, 2, new Vector3(-1.45f, 2.14f, .66f),
                    new Vector3(-2.70f, 2.84f, .66f)),
                PondPassage(),
                PoetryTrail(2, PoetryFork, new Vector3(-3.56f, 2.84f, 1.417f),
                    new Vector3(-3.56f, 3.47f, 2.64f)),
                PoetryTrail(PoetryFork, PoetryPond),
                PoetryTrail(PoetryPond, CloudShoulder, new Vector3(-3.65f, 3.47f, 3.14f)),
                PoetryTrail(PoetryFork, CloudShoulder),
                PoetryTrail(CloudLookout, stamp),
                PoetryTrail(CloudLookout, 6, new Vector3(-1.81f, 4.23f, 3.46f),
                    new Vector3(-1.82f, 4.23f, 4.38f), new Vector3(-2f, 4.23f, 4.77f),
                    oldRear.bends[4], oldRear.bends[5]),
                PoetryTrail(6, CaveRearTurn, oldCave.bends[0], oldCave.bends[1]),
                PoetryTrail(CaveRearTurn, 7, oldCave.bends[3..]),
            };
            Path outTrail = paths[3];
            outTrail.bends = new[] { new Vector3(-.66f, 4.23f, 3.02f), new Vector3(-.64f, 4.22f, 2.10f) };
            outTrail.locked = true;
            outTrail.gate = 2;
            newPaths.Add(outTrail);
            cloudRail = PoetryTrail(CloudShoulder, CloudLookout);
            cloudRail.onMechanism = true;
            newPaths.Add(cloudRail);
            paths = newPaths.ToArray();

            BuildCloud();
            BuildPoetryCues();
            pondSchool = SpringPuzzleFish.School(GameObject.Find("Garden · real-time island geometry").transform);
            passageFade = chicken.body.gameObject.AddComponent<PoetryPassageFade>();
            passageFade.Bind(chicken);
            upperRipple = PassageRipple(new Vector3(-.949f, 2.17f, 1.081f), .24f);
            poolRipple = PassageRipple(new Vector3(-4.649f, .387f, -.81f), .105f);
        }

        poemObservations = (Progress & PersistCloud) != 0 ? CloudPage & ~Poems : 0;
        poetrySeenCloud = false;
        poetryLastStop = -1;
        pressedPoetryMarker = -1;
        pressedCloud = ridingCloud = false;
        stamped = Poems != 0;
        poetryDeskCue.Stay(false);
        poetryExitCue.Stay(stamped);
        poetryPaper.SetActive(false);
        poetryPaperReveal = 0;
        SetPoetryView(0);
        cloudHeight = cloudDock = 0;
        SetCloudPose(LowerMooring);
    }

    private static Path PoetryTrail(int from, int to, params Vector3[] bends) =>
        new() { from = from, to = to, bends = bends };

    // A foot may straddle the bevel of a tread. Seek a flat contact within
    // the same footprint before using the interpolated rail elevation.
    private static bool PoetrySupport(Vector3 point, out RaycastHit hit)
    {
        Vector3 start = point + Vector3.up*.19f;
        if (!Physics.Raycast(start, Vector3.down, out hit, .39f, 1, QueryTriggerInteraction.Ignore))
            return false;
        if (hit.normal.y > .60f) return true;
        Vector3 along = Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized * .018f;
        return (Physics.Raycast(start-along,Vector3.down,out hit,.39f,1,QueryTriggerInteraction.Ignore) && hit.normal.y > .60f)
            || (Physics.Raycast(start+along,Vector3.down,out hit,.39f,1,QueryTriggerInteraction.Ignore) && hit.normal.y > .60f);
    }

    private SpringPuzzleFish[] pondSchool;
    private PoetryPassageFade passageFade;
    private bool crossingPool;
    private LightCue upperRipple, poolRipple;

    private Path PondPassage()
    {
        Path passage = PoetryTrail(PoetryGalleryTurn, PoetryGallery,
            new Vector3(-.824f, 2.143f, .447f), new Vector3(-.973f, 2.143f, 1.26f),
            new Vector3(-1.133f, 2.274f, 2.342f),
            new Vector3(-4.787f, .584f, .50f), new Vector3(-4.69f, .396f, -.42f),
            new Vector3(-4.655f, .362f, -.74f));
        passage.portalSegment = 4;
        return passage;
    }

    // Both apertures live in the cliff mesh. Intersect their local planes
    // so a click on the warm interior works, even high above the treads.
    private bool PondPassageHit(Vector2 screen, bool pond)
    {
        if (!View.pixelRect.Contains(screen)) return false;
        Vector3 origin = pond ? new Vector3(-4.685f,.326f,-.466f) : new Vector3(-.994f,2.148f,1.415f);
        Vector3 normal = pond ? new Vector3(.105f,0,-.9945f) : new Vector3(.24f,0,-.97077f);
        float radius = pond ? .92f : .73f;
        Ray ray = View.ScreenPointToRay(screen);
        float denom = Vector3.Dot(ray.direction, normal);
        if (denom > -.09f) return false;
        float depth = Vector3.Dot(origin-ray.origin,normal) / denom;
        if (depth <= 0) return false;
        Vector3 local = ray.GetPoint(depth)-origin;
        float h = Mathf.Max(0,local.y - (pond ? .573f : .66f));
        float u = Vector3.Dot(local, Vector3.Cross(normal, Vector3.up));
        if (local.y < -.02f || u*u+h*h > radius*radius) return false;
        return !Physics.Raycast(ray, depth-.09f, 1, QueryTriggerInteraction.Ignore);
    }

    private LightCue PassageRipple(Vector3 center, float angle)
    {
        Vector3 n = new Vector3(angle, 0, -Mathf.Sqrt(1-angle*angle));
        Vector3 side = Vector3.Cross(n,Vector3.up);
        var points = new Vector3[21];
        for (int j = 0; j < points.Length; j++)
        {
            float t = (j-10)*.1f;
            points[j] = center + side*(t*.24f) + n*(.049f*Mathf.Sin(2*Mathf.PI*t));
        }
        return AddCue(points, new Color(.78f,1f,.93f),.026f,.24f);
    }

    // Swap chambers only after reaching the deepest step. The space between
    // the two real stairways is never traversed, clicked or used as a floor.
    private IEnumerator WalkPoolPassage(WalkLeg leg)
    {
        crossingPool = true;
        bool towardPond = leg.end > leg.start;
        int seam = leg.rail.path.portalSegment;
        float a = leg.rail.metres[seam-1], b = leg.rail.metres[seam];
        float distance = leg.start;
        SetPoetryView(6);
        LightCue entry = towardPond ? upperRipple : poolRipple;
        LightCue arrival = towardPond ? poolRipple : upperRipple;
        entry.Stay(false);
        arrival.Stay(false);
        entry.Pulse();
        for (int half=0; half<2; half++)
        {
            float end = half == 1 ? leg.end : towardPond ? a : b;
            while (distance != end)
            {
                // Slow the last steps inside the arch; keep walking as the light falls.
                float remaining = half == 0 ? Mathf.Abs(end-distance) : Mathf.Abs(distance-(towardPond ? b : a));
                float pace = Mathf.Lerp(1.10f, 2.18f, Mathf.SmoothStep(0,1,(remaining-.28f)/.98f));
                float dt = Mathf.Min(Time.deltaTime,.052f);
                float next = Mathf.MoveTowards(distance,end,dt*pace);
                Vector3 before = leg.rail.Sample(distance);
                Vector3 step = leg.rail.Sample(next);
                cursor = new WalkSpot(leg.rail,next);
                chicken.PlaceOnRoute(WalkFloor(step,false),(step-before).normalized,dt);
                float inner = half == 0 ? end : towardPond ? b : a;
                float visibility = Mathf.SmoothStep(0,1,Mathf.Abs(next-inner)/1.025f);
                passageFade.Apply(visibility,(half == 0) != towardPond);
                distance = next;
                yield return null;
            }
            if (half == 1) break;
            // The body, its shadow and all animated parts have reached zero opacity.
            // Relocate only now, between two fully occluded frames.
            PlayChime(1);
            arrival.Pulse();
            yield return new WaitForSecondsRealtime(.19f);
            distance = towardPond ? b : a;
            Vector3 forward = towardPond ? new Vector3(.105f,0,-.9945f) : new Vector3(.15f,0,-.989f);
            chicken.transform.rotation = Quaternion.LookRotation(forward);
            chicken.PlaceOnRoute(WalkFloor(leg.rail.Sample(distance),false),Vector3.zero,1);
            passageFade.Apply(0,towardPond);
            yield return null;
        }
        passageFade.Apply(1,towardPond);
        crossingPool = false;
    }

    // One movable platform. The anchor is the point under the bird's feet.
    // All drift, rocking and the change in height share this single world-space frame.
    private void BuildCloud()
    {
        cloudAssembly = new GameObject("寻诗径 · 渡云").transform;
        cloudAssembly.SetParent(transform, false);
        var carving = new GameObject("如意双尾 · 乘云").transform;
        carving.SetParent(cloudAssembly, false);
        carving.localScale = new Vector3(1.34f, .82f, 1.63f);
        carving.localPosition = new Vector3(.073f, -.057f, .012f);
        ruyi = ReadRuyiCloud(Resources.Load<TextAsset>("RuyiCloud"));
        mechanismMeshes.Add(ruyi);
        cloudSurface = new Material(Resources.Load<Shader>("RuyiCloudSurface")) { name = "如意云 · 素白折面" };
        carving.gameObject.AddComponent<MeshFilter>().sharedMesh = ruyi;
        carving.gameObject.AddComponent<MeshRenderer>().sharedMaterial = cloudSurface;
        Debug.Log($"GARDEN RUYI one moving cloud, {ruyi.triangles.Length/3} triangles.");
    }

    // The original flight was centred at z=3.46. Rise clear of the lip
    // of the cliff before drifting across the last stretch to the gate.
    private static readonly Vector3 LowerMooring = new(-3.155f, 3.70f, 3.46f);
    private static readonly Vector3 UpperMooring = new(-2.36f, 4.38f, 3.46f);
    private static Vector3 CloudPosition(float height)
    {
        float arc = 4f * height * (1f - height);
        return Vector3.Lerp(LowerMooring, UpperMooring, height) +
            new Vector3(-.064f, .123f, -.040f) * arc;
    }

    private void SetCloudPose(Vector3 point, float bank = 0)
    {
        cloudAssembly.SetPositionAndRotation(point, Quaternion.Euler(-6, 150 + bank * 2, bank));
    }

    private void FloatAtDock()
    {
        // Arriving on foot by the other route calls the same unoccupied cloud.
        if (at == CloudLookout) cloudDock = 1;
        if (at == CloudShoulder) cloudDock = 0;
        cloudHeight = Mathf.MoveTowards(cloudHeight, cloudDock, Time.deltaTime * .74f);
        float t = Time.time * 1.83f;
        Vector3 drift = new(.014f * Mathf.Sin(.5f*t), .031f * Mathf.Sin(t), .022f * Mathf.Cos(t));
        SetCloudPose(CloudPosition(Mathf.SmoothStep(0, 1, cloudHeight)) + drift, .84f * Mathf.Sin(t));
        cloudSurface.SetFloat("_Joined", TouchesCloud(Input.mousePosition) ? 1 : 0);
    }

    private IEnumerator StepAcross(Vector3 from, Vector3 to, bool boarding)
    {
        const float seconds = .46f;
        Vector3 cloudAtStart = cloudAssembly.position;
        for (float elapsed = 0; elapsed < seconds; elapsed += Time.deltaTime)
        {
            float t = elapsed / seconds;
            float stride = Mathf.SmoothStep(0, 1, t);
            if (boarding) SetCloudPose(Vector3.Lerp(cloudAtStart, to, stride));
            Vector3 foot = Vector3.Lerp(from, to, stride) + Vector3.up * (.075f * Mathf.Sin(t * Mathf.PI));
            chicken.PlaceOnRoute(foot, to - from, Time.deltaTime);
            yield return null;
        }
        if (boarding) SetCloudPose(to);
        chicken.PlaceOnRoute(to, Vector3.zero, Time.deltaTime);
    }

    private IEnumerator RideCloud(WalkLeg leg)
    {
        ridingCloud = true;
        bool rising = leg.end > leg.start;
        int source = rising ? CloudShoulder : CloudLookout;
        int target = rising ? CloudLookout : CloudShoulder;
        bool reframing = poetryView != 8;
        SetPoetryView(8);
        cloudDock = rising ? 0 : 1;
        cloudSurface.SetFloat("_Joined", 1);
        Vector3 board = CloudPosition(cloudDock);
        Vector3 start = cloudAssembly.position;
        float wait = Mathf.Max(reframing ? .76f : .18f, Mathf.Abs(cloudHeight - cloudDock) * 1.32f);
        float oldHeight = cloudHeight;
        for (float elapsed = 0; elapsed < wait; elapsed += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0, 1, elapsed / wait);
            cloudHeight = Mathf.Lerp(oldHeight, cloudDock, t);
            SetCloudPose(CloudPosition(Mathf.SmoothStep(0, 1, cloudHeight)) +
                (start - CloudPosition(Mathf.SmoothStep(0, 1, oldHeight))) * (1 - t));
            yield return null;
        }
        yield return StepAcross(stops[source].position, board, true);
        cloudDock = 1 - cloudDock;
        PlayChime(rising ? 0 : 1);
        const float settle = .32f, flight = 2.28f;
        Quaternion heading = chicken.transform.rotation;
        Vector3 stepOff = stops[target].position - CloudPosition(cloudDock);
        Quaternion landing = Quaternion.LookRotation(Vector3.ProjectOnPlane(stepOff, Vector3.up));
        for (float elapsed = 0; elapsed < settle + flight; elapsed += Time.deltaTime)
        {
            // Sink under the new weight and rebound, then glide in a shallow bow.
            float t = Mathf.Clamp01((elapsed - settle) / flight);
            float ease = t * t * (3 - 2 * t);
            cloudHeight = rising ? ease : 1 - ease;
            float dip = .071f * (elapsed < settle ? Mathf.SmoothStep(0, 1, elapsed/settle)
                : 1 - Mathf.SmoothStep(0, 1, t * 4));
            float crest = .021f * Mathf.Sin(t * Mathf.PI * 2) * Mathf.Sin(t * Mathf.PI);
            SetCloudPose(CloudPosition(cloudHeight) + Vector3.up * (crest - dip),
                (rising ? 1 : -1) * 1.48f * Mathf.Sin(2 * Mathf.PI * ease));
            chicken.PlaceOnRoute(cloudAssembly.position, Vector3.zero, Time.deltaTime);
            // Turn towards the open garden as the cloud lifts, then face the doorway.
            float glance = rising ? -31f * Mathf.Sin(Mathf.PI * ease) : 0f;
            chicken.transform.rotation = Quaternion.AngleAxis(glance, Vector3.up) *
                Quaternion.Slerp(heading, landing, Mathf.SmoothStep(0, 1, (t - .72f) / .28f));
            yield return null;
        }
        cloudHeight = cloudDock;
        SetCloudPose(CloudPosition(cloudHeight));
        PlayChime(rising ? 1 : 0);
        yield return StepAcross(cloudAssembly.position, stops[target].position, false);
        ridingCloud = false;
        // Bring one image to the desk per ascent. The pond path and direct
        // boarding share the same carrier, and a return trip never awards a page.
        if (rising && (poemObservations & PondPage & ~Poems) == 0 && (Progress & PersistCloud) == 0)
        {
            Progress |= PersistCloud;
            ObservePoem(CloudPage);
            SaveBook();
        }
    }

    private static Mesh ReadRuyiCloud(TextAsset data)
    {
        if (!data) throw new System.IO.FileNotFoundException("Missing RuyiCloud.bytes");
        using var reader = new System.IO.BinaryReader(new System.IO.MemoryStream(data.bytes, false));
        int vertexCount = reader.ReadInt32(), indexCount = reader.ReadInt32();
        if (vertexCount != 2196 || indexCount != 2196 || reader.BaseStream.Length != 8 + 36*vertexCount + 4*indexCount)
            throw new System.IO.InvalidDataException("Invalid RuyiCloud mesh data.");
        Vector3 ReadVector() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        var positions = new Vector3[vertexCount];
        var normals = new Vector3[vertexCount];
        var colors = new Color[vertexCount];
        var indices = new int[indexCount];
        for (int i=0; i<vertexCount; ++i)
        {
            positions[i] = ReadVector();
            normals[i] = ReadVector();
            colors[i] = new Color(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), 1f);
        }
        for (int i=0; i<indexCount; ++i)
            indices[i] = reader.ReadInt32();
        var mesh = new Mesh { name = "祥云 · 三卷双尾", vertices = positions, normals = normals, colors = colors, triangles = indices };
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Material PoetryMaterial(string name, Color tint, Color emission)
    {
        var material = new Material(Shader.Find("Standard")) { name = name, color = tint };
        material.SetFloat("_Glossiness", .21f);
        material.EnableKeyword("_EMISSION");
        material.SetColor("_EmissionColor", emission);
        return material;
    }

    private static Vector3[] CloudScrollPoints(float radius)
    {
        const int stitches = 24;
        var line = new Vector3[stitches + 3];
        line[0] = Vector3.left * radius * 1.6f;
        line[1] = Vector3.left * radius * .75f;
        for (int i = 0; i <= stitches; i++)
        {
            float t = i / (float)stitches;
            float angle = -Mathf.PI * .63f + t * Mathf.PI * 2.02f;
            float arc = radius * (1 - t * .76f);
            line[i + 2] = new Vector3(Mathf.Sin(angle) * arc, 0, Mathf.Cos(angle) * arc);
        }
        return line;
    }

    private void BuildPoetryCues()
    {
        Vector3 fork = stops[PoetryFork].position;
        Vector3 riverView = stops[PoetryPond].position;
        Vector3 near = stops[CloudShoulder].position;
        Vector3 far = stops[CloudLookout].position;
        Vector3 bend = stops[CaveRearTurn].position;
        const float inset = .042f;
        poetryForkCue = AddCue(new[] { stops[2].position + Vector3.up * inset,
            new Vector3(-3.56f, 3.107f, 1.76f), new Vector3(-3.56f, 3.315f, 2.23f),
            fork + Vector3.up * inset }, PondWarm, .028f, .24f);
        poetryWaterCue = AddCue(new[] { riverView + new Vector3(-.21f, .049f, -.20f),
            riverView + new Vector3(-.21f, .049f, .19f), riverView + new Vector3(.07f, .049f, .24f),
            riverView + new Vector3(.20f, .049f, .13f) }, PondWarm, .041f, .29f);
        poetryShoulderCue = AddCue(new[] { fork + new Vector3(-.08f, .06f, .11f),
            new Vector3(-3.74f, 3.53f, 3.13f), near + new Vector3(.07f, .07f, -.17f) },
            CloudWhite, .033f, .27f);
        BuildPoetryForkMarks();
        poetryCaveCue = AddCue(new[] { bend + Vector3.up * .06f, new Vector3(-2.56f, 3.01f, 7.44f),
            new Vector3(-1.43f, 2.63f, 7.45f), new Vector3(-.5f, 2.34f, 7.44f),
            new Vector3(.5f, 1.92f, 7.42f), stops[7].position + Vector3.up * .05f,
            stops[8].position + Vector3.up * .05f }, CloudWhite, .025f, .15f);
        cloudNearCue = AddCue(CloudGroove(near, -.04f), CloudWhite, .031f, .35f);
        cloudFarCue = AddCue(CloudGroove(far, -.09f), CloudWhite, .031f, .35f);

        Vector3 desk = stops[stamp].position;
        poetryDeskCue = AddCue(new[] { desk + new Vector3(-.23f, .08f, .13f), desk + new Vector3(.02f, .08f, .31f),
            desk + new Vector3(.25f, .08f, .13f) }, PondWarm, .027f, .14f);
        BuildPoetryRoute();
        poetryPaper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        poetryPaper.name = "守境人 · 入册的诗页";
        poetryPaper.transform.SetParent(transform, false);
        poetryPaper.transform.SetPositionAndRotation(desk + new Vector3(.13f, .26f, .26f), Quaternion.Euler(8, 38, -9));
        poetryPaper.transform.localScale = new Vector3(.14f, .024f, .23f);
        poetryPaper.GetComponent<Renderer>().sharedMaterial = PoetryMaterial("浅金诗页",
            new Color(.90f, .84f, .66f), new Color(.24f, .17f, .07f));
        Destroy(poetryPaper.GetComponent<Collider>());
    }

    private void BuildPoetryForkMarks()
    {
        // Place the selectable symbol on the exposed side of the stone
        // instead of behind the front rail in the default oblique view.
        poetryEntryGlyph = stops[PoetryEntranceLook].position + new Vector3(.44f, .055f, .30f);
        poetryPondGlyph = stops[PoetryPond].position + new Vector3(-.060f, .075f, -.025f);
        poetryCloudGlyph = stops[CloudShoulder].position + new Vector3(.355f, .072f, .54f);

        Vector3 chevron = poetryEntryGlyph;
        poetryEntryMark = AddCue(new[]
        {
            chevron + new Vector3(.19f, 0, -.19f), chevron + new Vector3(-.04f, 0, -.19f),
            chevron + new Vector3(-.16f, 0, .03f), chevron + new Vector3(.07f, 0, .03f),
            chevron + new Vector3(-.06f, 0, .23f)
        }, PondWarm, .036f, .51f);
        poetryPondOuterMark = AddCue(RingPoints(poetryPondGlyph, .245f, 24), PondWarm, .036f, .53f);
        poetryPondInnerMark = AddCue(RingPoints(poetryPondGlyph, .118f, 20), PondWarm, .032f, .48f);

        Vector3[] scroll = CloudScrollPoints(.205f);
        for (int i = 0; i < scroll.Length; i++) scroll[i] += poetryCloudGlyph;
        poetryCloudMark = AddCue(scroll, CloudWhite, .042f, .60f);
    }

    private static Vector3[] CloudGroove(Vector3 at, float inset) => new[]
    {
        at + new Vector3(inset, .05f, -.20f), at + new Vector3(inset, .05f, -.07f),
        at + new Vector3(inset + .10f, .05f, .02f), at + new Vector3(inset + .10f, .05f, .13f),
        at + new Vector3(inset + .03f, .05f, .19f), at + new Vector3(inset - .05f, .05f, .13f)
    };

    private void PoetryArrival(int stop)
    {
        if ((stop == PoetryEntranceLook && islandStage == 1) || (stop == CloudLookout && islandStage == 2))
        {
            poetryLastStop = stop;
            poetryEntryMark.Visible(false);
            poetryPondOuterMark.Visible(false);
            poetryPondInnerMark.Visible(false);
            poetryCloudMark.Visible(false);
            RiseTo(islandStage + 1);
            return;
        }
        if (islandStage == 3) routeFeedbackUntil = 0;
        if (stop == PoetryEntranceLook && poetryLastStop == PoetryGalleryTurn)
            SetPoetryView(1);
        else if (stop == PoetryGalleryTurn && poetryLastStop == PoetryGallery)
            SetPoetryView(6);
        switch (stop)
        {
            case PoetryFork:
                poetryWaterCue.Pulse();
                poetryShoulderCue.Pulse();
                break;
            case PoetryPond:
                ObservePoem(PondPage);
                break;
            case CloudShoulder when !poetrySeenCloud:
                poetrySeenCloud = true;
                cloudNearCue.Pulse();
                cloudFarCue.Pulse();
                break;
            case 6:
            case CaveRearTurn:
                poetryCaveCue.Pulse();
                break;
        }

        int pagesToGive = poemObservations & ~Poems;
        if (stop == stamp && pagesToGive != 0 && poetryBlankSolved)
        {
            AwardPoetryPages();
        }
        poetryLastStop = stop;
    }

    private void AwardPoetryPages()
    {
        int pagesToGive = poemObservations & ~Poems;
        if (pagesToGive == 0) return;
        Poems |= pagesToGive;
        stamped = true;
        SaveBook();
        poetryDeskCue.Stay(false);
        poetryExitCue.Pulse();
        poetryPaper.SetActive(true);
        poetryPaperReveal = Time.unscaledTime + 1.25f;
        PlayChime(2);
    }

    private void ObservePoem(int page)
    {
        poemObservations |= page;
        if ((Poems & page) == 0) poetryDeskCue.Pulse();
    }

    private void PoetryTick()
    {
        if (growingIsland) return;
        if (poetryPaperReveal > 0)
        {
            float remaining = Mathf.Clamp01((poetryPaperReveal - Time.unscaledTime) / 1.25f);
            Vector3 page = stops[stamp].position + new Vector3(.13f, .26f + Mathf.Sin(remaining * Mathf.PI) * .42f, .26f);
            poetryPaper.transform.position = page;
            if (remaining <= 0) poetryPaperReveal = 0;
        }

        if (islandStage >= 2 && !ridingCloud) FloatAtDock();
        if (!moving && at == CloudShoulder)
            chicken.transform.rotation = Quaternion.RotateTowards(chicken.transform.rotation, Quaternion.LookRotation(Vector3.right), 320 * Time.deltaTime);
        if (!moving && at >= 0)
        {
            if (at == PoetryEntranceLook || at == PoetryFork || at == PoetryPond)
                SetPoetryView(1);
            else if (at == CloudLookout)
                SetPoetryView(UpperView);
            else if (at == CloudShoulder)
                SetPoetryView(8);
            else if (at is RearLanding or CaveRearTurn or RearFoot)
                SetPoetryView(RearView);
            else if (at is RearMouth or RearCave)
                SetPoetryView(MouthView);
            else if (at == stamp)
                SetPoetryView(7);
            else if (at == PoetryGalleryTurn)
                SetPoetryView(6);
            else if (at == PoetryGallery)
                SetPoetryView(4);
            else if (at == PoetryEastTerrace)
                SetPoetryView(5);
            else
                SetPoetryView(0);
        }
        if (!moving)
        {
            bool pair = PondPassageHit(Input.mousePosition, false) || PondPassageHit(Input.mousePosition, true);
            upperRipple.Stay(pair);
            poolRipple.Stay(pair || at == PoetryGallery);
        }
        UpdatePoetryForkMarks();
        UpdatePoetryRoute();
    }

    private bool PoetryMarkerAvailable(int destination)
    {
        if (moving || finished || growingIsland) return false;
        return destination == PoetryEntranceLook ? poetryView == 0 || poetryView == 6 :
            islandStage >= 2 && (poetryView == 1 || poetryView == 8);
    }

    private int PoetryMarkerAt(Vector2 screen)
    {
        if (PoetryMarkerClicked(PoetryEntranceLook, poetryEntryGlyph, screen)) return PoetryEntranceLook;
        if (PoetryMarkerClicked(PoetryPond, poetryPondGlyph, screen)) return PoetryPond;
        if (PoetryMarkerClicked(CloudShoulder, poetryCloudGlyph, screen)) return CloudShoulder;
        return -1;
    }

    private bool PoetryMarkerClicked(int destination, Vector3 glyph, Vector2 screen)
    {
        if (at == destination || !PoetryMarkerAvailable(destination) || !NearPointer(screen, glyph, destination == PoetryPond && poetryView == 8 ? .20f : .29f))
            return false;
        Ray ray = View.ScreenPointToRay(View.WorldToScreenPoint(glyph));
        float depth = Vector3.Dot(glyph - ray.origin, ray.direction);
        return !Physics.Raycast(ray, depth - .19f, 1, QueryTriggerInteraction.Ignore);
    }

    private void UpdatePoetryForkMarks()
    {
        poetryEntryMark.Visible(poetryView == 0 || poetryView == 6);
        bool forkFramed = islandStage >= 2 && (poetryView == 1 || poetryView == 8);
        poetryPondOuterMark.Visible(forkFramed);
        poetryPondInnerMark.Visible(forkFramed);
        poetryCloudMark.Visible(forkFramed);

        int target = PoetryMarkerAt(Input.mousePosition);
        poetryEntryMark.Stay(target == PoetryEntranceLook);
        poetryPondOuterMark.Stay(target == PoetryPond);
        poetryPondInnerMark.Stay(target == PoetryPond);
        poetryCloudMark.Stay(target == CloudShoulder);
    }

    private void SetPoetryView(int frame)
    {
        if (!poetryOrbit || poetryView == frame) return;
        poetryView = frame;
        if (frame == 0) poetryOrbit.ClearStationView();
        else if (frame == 1)
            poetryOrbit.SetStationView(new Vector3(-2.57f, 3.64f, 2.65f), 60, 3.78f, 23);
        else if (frame == 8)
            poetryOrbit.SetStationView(new Vector3(-2.79f, 4.16f, 3.46f), 198, 1.69f, 18);
        else if (frame == UpperView)
            poetryOrbit.SetStationView(new Vector3(-1.48f,4.27f,3.93f),198,2.82f,19);
        else if (frame == RearView)
            poetryOrbit.SetStationView(new Vector3(-.25f,3.04f,6.02f),-125,3.58f,18);
        else if (frame == MouthView)
            poetryOrbit.SetStationView(new Vector3(1.61f,2.32f,6.05f),-142,1.98f);
        else if (frame == 4)
            poetryOrbit.SetStationView(new Vector3(-4.55f, .81f, -1.35f), 32, 2.36f, -4);
        else if (frame == 6)
            poetryOrbit.SetStationView(new Vector3(-2.89f, 1.75f, .24f), 21, 3.18f, -3);
        else if (frame == 7)
            poetryOrbit.SetStationView(new Vector3(-1.16f,4.48f,3.32f),136,3.02f,13);
        else
            poetryOrbit.SetStationView(new Vector3(3.24f, 1.38f, -.94f), -12, 3.79f, -2);
    }

    private bool TouchesCloud(Vector2 screen)
    {
        if (islandStage < 2 || growingIsland || moving || finished || (poetryView != 8 && poetryView != 1 && poetryView != 7 && poetryView != UpperView) ||
            !View.pixelRect.Contains(screen)) return false;
        // Test on the moving plane, including the open scrolls. No solid invisible
        // steps in the scene, and the surrounding stone paths remain selectable.
        Ray ray = View.ScreenPointToRay(screen);
        if (!new Plane(cloudAssembly.up, cloudAssembly.position).Raycast(ray, out float depth)) return false;
        Vector3 p = cloudAssembly.InverseTransformPoint(ray.GetPoint(depth));
        float body = Mathf.Pow((p.x + .095f) / .54f, 2) + Mathf.Pow(p.z / .44f, 2);
        bool tail = p.x > .24f && p.x < .79f && Mathf.Abs(p.z) < .23f;
        return (body < 1 || tail) && !Physics.Raycast(ray, depth - .17f, 1, QueryTriggerInteraction.Ignore);
    }

    private int CloudDestination => at == CloudLookout || at == stamp ||
        at < 0 && cloudDock == 1 && poetryView != 1 ? CloudShoulder : CloudLookout;

    private bool PoetryPointer(Vector2 screen, int phase)
    {
        if (phase == 0)
        {
            if (moving) return false;
            pressedPoetryMarker = PoetryMarkerAt(screen);
            pressedCloud = pressedPoetryMarker < 0 && TouchesCloud(screen);
            return pressedCloud || pressedPoetryMarker >= 0;
        }
        if (pressedCloud)
        {
            if (phase == 2 && TouchesCloud(screen)) GoTo(CloudDestination);
            if (phase >= 2) pressedCloud = false;
            return true;
        }
        if (pressedPoetryMarker < 0) return false;
        if (phase == 2 && PoetryMarkerAt(screen) == pressedPoetryMarker)
            GoTo(pressedPoetryMarker);
        if (phase >= 2) pressedPoetryMarker = -1;
        return true;
    }

    private string PoetryHint()
    {
        if (at == PoetryGallery) return "再點水邊洞階，回到詩亭下的轉臺。";
        if (at == PoetryGalleryTurn) return "入洞可到方塘水邊，沿左側石階可到紋樣轉臺。";
        if (islandStage == 1) return "循石階走到紋樣轉臺，喚出山上的詩亭。";
        if (ridingCloud) return string.Empty;
        if (at == CloudShoulder) return "點一下祥雲，乘雲到詩亭。";
        if (islandStage == 3 && poetryView is UpperView or 7 or RearView or MouthView) return PoetryRearHint();
        if (at == PoetryPond) return "點祥雲，把方塘所見帶到詩亭。";
        if (at == stamp && !poetryBlankSolved) return "與守境人對話，補全碑詩「春水漾方□」。";
        if ((poemObservations & ~Poems) != 0) return "到詩亭，把所見交給守境人。";
        if (stamped) return "從詩亭側臺離開，也可以折返走另一條路。";
        return poetryView == 1 || poetryView == 8 ? "點水紋看方塘，或點雲紋候雲。" : "沿石階上行，點選亮著紋樣的轉臺。";
    }

    private void PoetryBlocked()
    {
        if (islandStage == 1) poetryEntryMark.Pulse();
        else if (at == CloudShoulder) cloudFarCue.Pulse();
        else if (at == CloudLookout) cloudNearCue.Pulse();
        else if ((poemObservations & ~Poems) != 0)
            poetryDeskCue.Pulse();
        else if (!stamped)
            poetryWaterCue.Pulse();
    }

    private IEnumerator AuditPoetry(string directory)
    {
        if (Poems != 0 || (Progress & PersistCloud) != 0)
        {
            Fail("Poetry QA requires a fresh book.");
            yield break;
        }
        if (islandStage != 1 || FindPath(PoetryEntranceLook) == null || FindPath(PoetryGallery) == null ||
            FindPath(PoetryEastTerrace) == null || FindPath(PoetryFork) != null || FindPath(stamp) != null ||
            FindPath(6) != null || FindPath(exit) != null || cloudAssembly.gameObject.activeInHierarchy ||
            GameObject.Find(KeeperModels[Chapter]) || poetryCaveCue.Showing || poetryDeskCue.Showing || poetryExitCue.Showing)
        { Fail("The gallery must open without the cloud, pavilion, or rear staircase."); yield break; }

        yield return AuditFrontGallery(directory);
        if (islandStage != 1 || !AuditPoetryMarker(PoetryEntranceLook, poetryEntryGlyph) || growingIsland)
        { Fail("The engraved landing must trigger growth on arrival, not on click."); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return new WaitForSecondsRealtime(1.05f);
        if (at != PoetryEntranceLook || islandStage != 2 || !GameObject.Find(KeeperModels[Chapter]) ||
            !cloudAssembly.gameObject.activeInHierarchy || cloudAssembly.GetComponentsInChildren<MeshRenderer>().Length != 1 ||
            FindPath(CloudLookout)?.Contains(cloudRail) != true || FindPath(PoetryPond)?.Contains(cloudRail) != false ||
            FindPath(6) != null || FindPath(exit) != null || poetryCaveCue.Showing || poetryPaper.activeSelf)
        { Fail("The engraved landing must open both branches and the whole pavilion, not the rear stair."); yield break; }
        Debug.Log("GARDEN POETRY FORK READY: two choices, whole pavilion and single carrier.");
        yield return CaptureGardenStage(directory, 2);
        yield return AuditWalker(directory);
        poetryOrbit.SetStationView(new Vector3(-2.05f, 3.741f, 2.56f), 18, 3.87f, 7);
        yield return new WaitForSecondsRealtime(.85f);
        yield return CapturePoetryView(directory, "07-terrace");
        poetryView = -1;
        SetPoetryView(1);
        yield return new WaitForSecondsRealtime(.85f);
        AuditPoetryTreads(PoetryFork, PoetryPond, CloudShoulder, stamp);
        // Test the opening and the solid floors at both endpoints independently of the route graph.
        foreach (int dock in new[]{CloudShoulder, CloudLookout})
        {
            Vector3 foot = stops[dock].position;
            if (!PoetrySupport(foot, out RaycastHit hit) || Mathf.Abs(hit.point.y - foot.y) > .027f ||
                Physics.CheckCapsule(foot+Vector3.up*.21f, foot+Vector3.up*.55f, .165f, 1, QueryTriggerInteraction.Ignore))
            { Fail("The landing isn't on clear, level stone: " + dock); yield break; }
        }
        for (int i=0; i<7; ++i)
        {
            var probe = new Vector3(-3.22f+i*.20f, 4.29f, 3.46f);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit h, 1.1f, 1) && h.collider.name.Contains("统一尺度石阶"))
            { Fail("A removed stair still has a collider."); yield break; }
        }
        for (int i=0; i<=48; ++i)
        {
            Vector3 foot = CloudPosition(i/48f);
            if (Physics.CheckCapsule(foot+Vector3.up*.205f, foot+Vector3.up*.60f, .17f, 1, QueryTriggerInteraction.Ignore))
            { Fail("Obstruction in passenger space at " + foot); yield break; }
        }
        Debug.Log("GARDEN MOORING both landings clear, seven probes through the former stairway and 49 cloud samples.");
        yield return SaveImage(directory, "07-branch-sight");
        if (at != PoetryEntranceLook || PoetryMarkerAt(View.WorldToScreenPoint(poetryPondGlyph)) != PoetryPond)
        {
            Fail("The pond choice is hidden in the initial fork view.");
            yield break;
        }
        yield return SaveImage(directory, "07-poetry-fork");
        if (!AuditPoetryMarker(CloudShoulder, poetryCloudGlyph))
        {
            Fail($"The cloud branch cannot be selected at the fork. {PoetryMarkerAt(View.WorldToScreenPoint(poetryCloudGlyph))}");
            yield break;
        }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.46f);
        if (at != CloudShoulder) { Fail("Poetry shoulder is unreachable."); yield break; }
        yield return CapturePoetryView(directory, "07-cloud-dock");
        if (!AuditCloudTap()) { Fail("The cloud didn't answer a single tap."); yield break; }
        while (moving && cloudHeight < .47f) yield return null;
        if (islandStage != 2 || growingIsland || !ridingCloud || (Progress & PersistCloud) != 0 || poemObservations != 0 ||
            (chicken.transform.position - cloudAssembly.position - Vector3.up*.025f).sqrMagnitude > .0001f ||
            GoTo(PoetryFork) || TryWalkToSurface(View.WorldToScreenPoint(stops[stamp].position)))
        { Fail("Cloud lift lost its passenger, allowed a detour or gave credit early."); yield break; }
        yield return CapturePoetryView(directory, "07-ruyi");
        yield return new WaitWhile(() => moving || growingIsland);
        yield return new WaitForSecondsRealtime(1.05f);
        if (islandStage != 3 || FindPath(6) == null || FindPath(9) == null || FindPath(stamp) == null)
        { Fail("Only disembarking at the upper landing may open the rear stairs."); yield break; }
        Debug.Log("GARDEN POETRY REAR READY: upper landing, return cloud, and rear cave.");
        if ((chicken.transform.position - stops[CloudLookout].position - Vector3.up*.025f).sqrMagnitude > .0001f ||
            at != CloudLookout || ridingCloud || poemObservations != CloudPage || Poems != 0 ||
            FindPath(exit) != null || (Progress & PersistCloud) == 0)
        { Fail("Disembarking must reward one observation, not open the exit."); yield break; }
        yield return CapturePoetryView(directory, "07-cloud-arrival");
        if (!GoTo(9)) { Fail("Cannot follow the cave branch."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.46f);
        yield return SaveImage(directory, "07-poetry-cave");
        if (at != 9 || !GoTo(8)) { Fail("Could not retrace the cave via its mouth."); yield break; }
        yield return new WaitWhile(() => moving);
        if (!GoTo(stamp)) { Fail("Cannot bring the cloud observation to the poetry keeper."); yield break; }
        yield return new WaitWhile(() => moving);
        if (Poems != 0 || FindPath(exit) != null)
        {
            Fail("Poetry pages should wait for the keeper riddle.");
            yield break;
        }
        yield return AuditCompleteKeeperDialogue();
        if (Poems != CloudPage || FindPath(exit) == null)
        {
            Fail("The cloud page alone should open the exit.");
            yield break;
        }
        if (!GoTo(CloudLookout)) { Fail("Could not return to the fork via the upper cloud landing."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.78f);
        if (!AuditCloudTap()) { Fail("Cannot board from the upper terrace."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.60f);
        if (at != CloudShoulder || cloudHeight != 0 || Poems != CloudPage || !AuditPoetryMarker(PoetryPond, poetryPondGlyph))
        {
            Fail("The pond branch cannot be selected after returning to the fork.");
            yield break;
        }
        yield return new WaitWhile(() => moving);
        if (at != PoetryPond || poemObservations != (PondPage | CloudPage))
        {
            Fail("Clicking the pond glyph did not reach and record the observation.");
            yield break;
        }
        yield return SaveImage(directory, "07-poetry-pond");
        yield return new WaitForSecondsRealtime(.77f);
        if (!AuditCloudTap()) { Fail("The pond observation cannot be carried up by cloud."); yield break; }
        yield return new WaitWhile(() => moving);
        if (islandStage != 3 || growingIsland || at != CloudLookout || Poems != CloudPage || !TryWalkToSurface(View.WorldToScreenPoint(stops[stamp].position)))
        { Fail("Cannot walk through the open side of the pavilion after alighting."); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != stamp) { Fail("Tapping the desk did not reach the poetry keeper."); yield break; }
        Debug.Log("GARDEN PAVILION ENTRY the second ascent ends at the open side door.");
        yield return new WaitForSecondsRealtime(.85f);
        yield return CapturePoetryView(directory, "07-pavilion-door");
        if (Poems != (PondPage | CloudPage)) { Fail("Both poetry pages were not recorded."); yield break; }
        yield return SaveImage(directory, "07-poetry-pavilion");
        if (!TryWalkToSurface(View.WorldToScreenPoint(stops[exit].position))) { Fail("The pavilion side exit is unreachable."); yield break; }
        yield return new WaitWhile(() => moving);
        if (!CanLeave) { Fail("Both poetry pages were recorded but the scene cannot advance."); yield break; }
        Debug.Log("Poetry QA passed: one cloud, round trip with passenger, no mid-flight diversion, pond and cave returns, two distinct pages.");
    }

    private bool AuditPoetryMarker(int stop, Vector3 glyph)
    {
        Vector2 screen = View.WorldToScreenPoint(glyph);
        return PoetryMarkerAt(screen) == stop && HandleGardenPointer(screen, 0) &&
            HandleGardenPointer(screen, 2) && moving;
    }

    private bool AuditCloudTap()
    {
        Vector2 point = View.WorldToScreenPoint(cloudAssembly.position);
        int marker = PoetryMarkerAt(point);
        Debug.Log($"GARDEN BOARD from {at}, marker={marker}, height={cloudHeight:F2}, selected={TouchesCloud(point)}");
        return marker < 0 && TouchesCloud(point) && HandleGardenPointer(point, 0) && HandleGardenPointer(point, 2) && moving;
    }
}
