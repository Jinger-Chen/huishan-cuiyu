using System.Collections;
using UnityEngine;

public sealed partial class GardenPuzzle
{
    private IEnumerator FilmRuyi(string directory)
    {
        if(!GoTo(PoetryEntranceLook)){ Fail("The engraved landing is not accessible.");yield break;}
        yield return new WaitWhile(()=>moving || growingIsland);
        yield return FilmWait(1.05f);
        if(islandStage!=2 || !GoTo(CloudShoulder)){ Fail("The cloud landing is not accessible.");yield break;}
        yield return new WaitWhile(()=>moving);
        yield return FilmWait(.87f);
        yield return CapturePoetryView(directory,"cloud-before");
        filming=true;captureLandscape=true;
        var cameraRecorder=View.gameObject.AddComponent<GardenGameplayRecorder>();
        cameraRecorder.Begin(System.IO.Path.Combine(directory,"07"));
        yield return FilmWait(1.12f);
        if(!AuditCloudTap()){ Fail("Cannot select the cloud at the bamboo path.");yield break;}
        yield return new WaitWhile(()=>moving || growingIsland);
        yield return FilmWait(1.12f);
        if(islandStage!=3 || at!=CloudLookout || !AuditCloudTap()){ Fail("Cannot return by cloud.");yield break;}
        yield return new WaitWhile(()=>moving);
        yield return FilmWait(1.02f);
        cameraRecorder.End();
        filming=captureLandscape=false;
        if(at!=CloudShoulder || (Progress & PersistCloud)==0 || (poemObservations & CloudPage)==0)
        { Fail("The cloud did not complete a round trip."); yield break; }
        Debug.Log("GARDEN RUYI FILM: one cloud carried the bird up and back, and the cloud verse was seen.");
    }
}
