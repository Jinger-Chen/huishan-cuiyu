using UnityEngine;

public sealed partial class GardenPuzzle
{
    // First side route in scene 06 ends at the western viewing steps.
    private int WestWater => paths[0].to;
    private LightCue westWaterDot;
    private float fishReturnTime;
    private bool bridgeDiveThisVisit;
    private static bool bridgeFishMemory;
    private bool CanRideFish => Chapter == 1 && (keeperSpoken || fishSwimUnlocked) && !keeperDialogueOpen &&
        !growingIsland && !viewRig.FishEyeActive && (at == WestWater || at == station && !solved);

    private void RideFish()
    {
        if (!CanRideFish) return;
        // Both orange fish face across open water. The teal fish directly
        // under the deck faces into the stone pier at this point in the walk.
        var swimmer = bridgeSchool[at == WestWater ? 3 : 5];
        viewRig.ClearStationView();
        if (!swimmer || !swimmer.EyeMount) return;
        Debug.Log($"ZHIYU FISH VIEW: {swimmer.name}, stop={at}");
        scenePressed = false;
        atmosphereMenuOpen = false;
        fishReturnTime = Time.unscaledTime + 8f;
        viewRig.SetFishEye(swimmer);
        keeperLight.Visible(false);
        UpdateFishRoutes();
    }

    private void ReturnToBank()
    {
        if (!viewRig.FishEyeActive) return;
        // Restore the clickable bridge view before accepting any route input.
        if (at == station && !solved)
            viewRig.SetStationView(new Vector3(1.90f,1.12f,.42f), -8, 2.24f, 6);
        else viewRig.ResetView();
        viewRig.ClearFishEye();
        bool newMemory = at == station && !bridgeFishMemory;
        if (at == station)
        {
            bridgeDiveThisVisit = true;
            if (newMemory)
            {
                bridgeFishMemory = true;
                SaveBook();
                PlayChime(1);
            }
        }
        keeperLight.Visible(!keeperSpoken);
        UpdateFishRoutes();
        ShowRouteFeedback(newMemory
            ? (keeperSpoken ? "橋下魚影已入冊。點白玉扣接通主橋。" : "橋下魚影已入冊。回橋上向守境人補全「知□」。")
            : FishHint(), 3.2f);
    }

    private void DrawFishControls(float height)
    {
        Rect strip = new(32, height - 78, 299, 42);
        Color prior = GUI.color;
        GUI.color = new Color(.025f,.11f,.14f,.68f);
        GUI.DrawTexture(Pixels(strip), Texture2D.whiteTexture);
        GUI.color = prior;
        Write(new Rect(47,strip.y,132,42), "右鍵拖曳環顧", action, .90f);
        var back = new Rect(177,strip.y,148,42);
        if (TextControl(back, at == station ? "回到橋上  空格" : "回到岸上  空格") && !verify)
            ReturnToBank();
    }
}
