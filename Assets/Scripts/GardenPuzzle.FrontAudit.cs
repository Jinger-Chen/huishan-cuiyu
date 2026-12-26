using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private IEnumerator AuditFrontGallery(string directory)
    {
        if (pondSchool == null || pondSchool.Length != 4 || GameObject.Find("Solid | 07 方塘｜小鱼与游纹"))
        { Fail("The static fish must be replaced with four spring fish."); yield break; }
        Vector3[] first = System.Array.ConvertAll(pondSchool,f => f.transform.position);
        float[] tails = System.Array.ConvertAll(pondSchool,f => f.TailAngle);
        bool[] flick = new bool[4];
        float startTime = Time.time;
        do
        {
            for (int i=0; i<4; i++)
            {
                var fish = pondSchool[i];
                if (!fish.HasPalette(red: true))
                { Fail("Pond fish lost its vermilion body or light pulse."); yield break; }
                flick[i] |= Mathf.Abs(fish.TailAngle - tails[i]) > 3;
                if (fish.GetComponentsInChildren<MeshRenderer>().Length != 9)
                { Fail("Fish anatomy is incomplete."); yield break; }
            }
            yield return null;
        } while (Time.time - startTime < .42f);
        for (int i=0; i<4; i++)
            if (!flick[i] || (first[i]-pondSchool[i].transform.position).sqrMagnitude < .0004f)
            { Fail("A spring fish did not swim and wag its tail."); yield break; }
        Debug.Log("GARDEN POND FISH 4/4 vermilion SpringPuzzleFish moving and tails animated; no static fish.");
        var ground = GameObject.Find("Garden · real-time island geometry").transform;
        var active = ground.GetComponentsInChildren<MeshFilter>();
        var stair = System.Array.Find(active, f => f.name.Contains("山腰洞阶与石径"));
        var exterior = System.Array.Find(active, f => f.name.Contains("统一尺度石阶"));
        if (!stair || !exterior || stair.GetComponent<Renderer>().sharedMaterial != exterior.GetComponent<Renderer>().sharedMaterial)
        {
            Fail("The gallery and outdoor steps must share a single material.");
            yield break;
        }
        var exteriorColours = new System.Collections.Generic.HashSet<Color>(exterior.sharedMesh.colors);
        var treads = stair.sharedMesh;
        foreach (var colour in treads.colors)
        {
            if (exteriorColours.Contains(colour)) continue;
            Fail("Gallery stone differs from the main stair palette.");
            yield break;
        }
        Debug.Log($"GARDEN STONE FINISH all {treads.vertexCount} gallery vertices match the exterior palette and material.");
        yield return CapturePoetryView(directory, "07-landscape");
        poetryOrbit.SetStationView(new Vector3(.645f,1.51f,-1.44f), 25f, 1.98f, -3f);
        yield return new WaitForSecondsRealtime(.96f);
        yield return CapturePoetryView(directory, "07-arch");
        poetryOrbit.SetStationView(new Vector3(1.48f,1.49f,-.36f), 4f, 3.68f, 1f);
        yield return new WaitForSecondsRealtime(.85f);
        yield return CapturePoetryView(directory, "07-approach");
        poetryOrbit.ClearStationView();
        yield return new WaitForSecondsRealtime(.95f);
        AuditPoetryTreads(PoetryGallery, PoetryEastTerrace, PoetryEntranceLook);
        Vector2 west = View.WorldToScreenPoint(new Vector3(.742f,.914f,-1.53f));
        if (!TryProjectWalkTarget(west, out WalkSpot entrance) || entrance.rail?.path.to != PoetryEastTerrace)
        {
            Fail("The first exposed stone step does not lead to the east.");
            yield break;
        }
        Debug.Log("GARDEN ARCH ENTRANCE first stone step targets the tunnel.");
        Vector2 east = View.WorldToScreenPoint(new Vector3(5.26f,.881f,-.94f));
        if (!TryWalkToSurface(east)) { Fail("The exposed east steps cannot be clicked."); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != PoetryEastTerrace) { Fail("The walker did not emerge on the east terrace."); yield break; }
        yield return new WaitForSecondsRealtime(.66f);
        yield return CapturePoetryView(directory, "07-east-stair");
        Vector2 returnToPath = View.WorldToScreenPoint(new Vector3(4.96f,.92f,-.83f));
        if (!TryWalkToSurface(returnToPath)) { Fail("Cannot walk back from the east terrace."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.68f);
        if (at != PoetryLowTurn) { Fail("The east tunnel did not return to the first terrace."); yield break; }
        Vector2 gallery = View.WorldToScreenPoint(new Vector3(-1.01f,2.189f,1.59f));
        if (!TryWalkToSurface(gallery)) { Fail("Cannot click into the upper gallery."); yield break; }
        yield return AuditPondFade();
        yield return new WaitWhile(() => moving);
        if (at != PoetryGallery || Vector3.Distance(chicken.transform.position,stops[PoetryGallery].position) > .08f
            || !chicken.body.gameObject.activeSelf || crossingPool)
        { Fail("The upper stairs did not deliver the player to the pond."); yield break; }
        yield return new WaitForSecondsRealtime(.86f);
        yield return CapturePoetryView(directory, "07-pond-mouth");
        Vector2 pond = View.WorldToScreenPoint(new Vector3(-4.685f,.93f,-.466f));
        if (!PondPassageHit(pond,true) || !TryWalkToSurface(pond)) { Fail("Cannot re-enter the pond mouth."); yield break; }
        yield return AuditPondFade();
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.86f);
        if (at != PoetryGalleryTurn || !chicken.body.gameObject.activeSelf || crossingPool)
        { Fail("The pond mouth did not return the player to the turn."); yield break; }
        yield return CapturePoetryView(directory, "07-linked");
        Vector2 top = View.WorldToScreenPoint(new Vector3(-.994f,2.75f,1.415f));
        if (!PondPassageHit(top,false) || !TryWalkToSurface(top)) { Fail("Upper arch is not clickable."); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != PoetryGallery) { Fail("Upper arch did not lead to the pond."); yield break; }
        yield return new WaitForSecondsRealtime(.77f);
        if (!TryWalkToSurface(View.WorldToScreenPoint(new Vector3(-4.68f,.39f,-.56f))))
        { Fail("Cannot tap the pond tread."); yield break; }
        yield return new WaitWhile(() => moving);
        if (at != PoetryGalleryTurn || Poems != 0 || poemObservations != 0 || stamped)
        { Fail("The return trip changed the poetry puzzle."); yield break; }
        Debug.Log("GARDEN POND PASSAGE two return journeys via apertures and steps. No puzzle state changed.");
        poetryOrbit.SetStationView(new Vector3(-1.16f, 2.77f, 1.07f), 34, 2.65f, -4);
        yield return new WaitForSecondsRealtime(.88f);
        yield return CapturePoetryView(directory, "07-front-stone-gallery");
        GoTo(0);
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.65f);
        yield return SaveImage(directory, "07-front-overview");
    }

    private void AuditPoetryTreads(params int[] goals)
    {
        foreach (int goal in goals)
        {
            WalkRail entry = System.Array.Find(walkRails, candidate =>
                candidate.path.to == goal);
            if (entry == null)
            {
                Fail("The front gallery does not have a walkable branch.");
                return;
            }
            int count = Mathf.CeilToInt(entry.Length / .07f);
            int floors = 0, free = 0, visible = 0;
            for (int i = 1; i <= count; i++)
            {
                Vector3 p = entry.Sample(i * entry.Length / count);
                if (PoetrySupport(p, out RaycastHit floor))
                {
                    floors++;
                    if (!Physics.CheckCapsule(floor.point + Vector3.up * .269f,
                            floor.point + Vector3.up * .48f, .15f, 1, QueryTriggerInteraction.Ignore))
                        free++;
                    else Debug.LogWarning($"Narrow step at {p}, hit {floor.collider.name}.");
                }
                else Debug.LogWarning($"Missing flat tread at {p}, normal {floor.normal}");
                Vector3 pointer = View.WorldToScreenPoint(p);
                if (TryProjectWalkTarget(pointer, out WalkSpot next) &&
                    (next.rail == entry || next.stop == goal))
                    visible++;
            }
            Debug.Log($"GARDEN FRONT GALLERY {goal} {floors}/{count} supported, {free}/{count} clear, {visible} matching walk targets.");
            if (floors != count || free != count || (visible == 0 && (goal == PoetryGallery || goal == PoetryEastTerrace)))
            {
                Fail("The new stone path lacks support, clearance or click access.");
                return;
            }
        }
    }

    private IEnumerator AuditPondFade()
    {
        while (moving && !crossingPool) yield return null;
        int entering = 0, leaving = 0;
        bool hidden = false;
        float previous = 1, largestStep = 0;
        Vector3 last = chicken.transform.position;
        while (crossingPool)
        {
            float light = passageFade.Opacity;
            if (!chicken.body.gameObject.activeSelf || !chicken.contact.gameObject.activeSelf ||
                ((chicken.transform.position-last).magnitude > 2f && (previous > .001f || light > .001f)))
            { Fail("The bird jumped while visible or a body part was disabled."); yield break; }
            if (light > 0 && light < 1) { if (hidden) leaving++; else entering++; }
            if (light == 0) hidden = true;
            largestStep = Mathf.Max(largestStep,Mathf.Abs(light-previous));
            previous = light;
            last = chicken.transform.position;
            yield return null;
        }
        Debug.Log($"GARDEN SOFT CROSSING {entering} fade-out frames, {leaving} fade-in frames, seam hidden: {hidden}, maximum opacity change {largestStep:F3}.");
        if (entering < 10 || leaving < 10 || largestStep > .155f || !hidden || passageFade.Opacity != 1)
            Fail("The passage did not fade out and back in smoothly.");
    }

    // Preserve the actual spring fish surfaces, colours and hinge for Blender.
    private void ExportPondFish(string directory)
    {
        Transform root = pondSchool[0].transform;
        using var data = new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(directory,"pond-fish.bin")));
        foreach (var piece in root.GetComponentsInChildren<MeshFilter>())
        {
            bool hinged = piece.transform.parent.name == "摆尾";
            Transform basis = hinged ? piece.transform.parent : root;
            Matrix4x4 toLocal = basis.worldToLocalMatrix * piece.transform.localToWorldMatrix;
            Vector3[] vertices = piece.sharedMesh.vertices;
            var indices = piece.sharedMesh.triangles;
            var label = System.Text.Encoding.UTF8.GetBytes(piece.name);
            data.Write(label.Length);
            data.Write(label);
            data.Write(hinged);
            data.Write(vertices.Length);
            data.Write(indices.Length);
            Material finish = piece.GetComponent<Renderer>().sharedMaterial;
            foreach (var tint in new[] {finish.color,finish.GetColor("_EmissionColor")})
            { data.Write(tint.r); data.Write(tint.g); data.Write(tint.b); }
            foreach (var local in vertices)
            {
                Vector3 point = toLocal.MultiplyPoint3x4(local);
                data.Write(point.x); data.Write(point.y); data.Write(point.z);
            }
            foreach (int index in indices) data.Write(index);
        }
    }

    private IEnumerator FilmPoolPassage(string directory)
    {
        View.GetComponent<GardenLook>().SelectChapterPalette(Chapter);
        View.GetComponent<GardenAtmosphere>().Select(GardenAtmosphere.Mode.Original, remember: false);
        if (!GoTo(PoetryGalleryTurn)) { Fail("Could not reach the upper landing."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return new WaitForSecondsRealtime(.95f);
        ExportPondFish(directory);
        filming = captureLandscape = true;
        var recorder = View.gameObject.AddComponent<GardenGameplayRecorder>();
        recorder.Begin(System.IO.Path.Combine(directory,"07"));
        yield return FilmWait(.85f);
        if (!TryWalkToSurface(View.WorldToScreenPoint(new Vector3(-.994f,2.75f,1.415f))))
        { Fail("Could not select upper passage."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return FilmWait(2.98f);
        if (at != PoetryGallery || !TryWalkToSurface(View.WorldToScreenPoint(new Vector3(-4.685f,.93f,-.466f))))
        { Fail("Could not return from the pool."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return FilmWait(.76f);
        if (at != PoetryGalleryTurn || !GoTo(PoetryEntranceLook))
        { Fail("Could not reach stone stair."); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return FilmWait(1.05f);
        if (islandStage != 2 || !AuditPoetryMarker(PoetryPond, poetryPondGlyph))
        { Fail("Could not choose the water glyph."); yield break; }
        yield return new WaitWhile(() => moving);
        yield return FilmWait(.53f);
        if (!AuditCloudTap()) { Fail("Cannot board with the pond poem."); yield break; }
        yield return new WaitWhile(() => moving || growingIsland);
        yield return FilmWait(1.05f);
        if (islandStage != 3 || at != CloudLookout || !GoTo(stamp))
        { Fail("Could not enter the poetry pavilion from the upper dock."); yield break; }
        yield return new WaitWhile(() => moving);
        if (!poetryBlankSolved && BeginKeeperDialogue())
        {
            yield return FilmWait(.6f);
            if (ChooseKeeperTopicOption(PoetryKeeperTopics.Length) &&
                HandleKeeperTopicKey(KeyCode.Alpha2))
            {
                yield return FilmWait(.6f);
                AdvanceKeeperDialogue();
            }
        }
        yield return FilmWait(1.43f);
        recorder.End();
        filming = captureLandscape = false;
        if (at != stamp || Poems != PondPage) { Fail("The water route should deliver a single pond page."); yield break; }
        Debug.Log("GARDEN POND FILM: both apertures, the pond poem and cloud entry to the pavilion verified.");
    }

    private bool captureLandscape;

    private IEnumerator CapturePoetryView(string directory, string name)
    {
        captureLandscape = true;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(directory, name + ".png"), 2);
        yield return new WaitForSecondsRealtime(.40f);
        captureLandscape = false;
    }
}
