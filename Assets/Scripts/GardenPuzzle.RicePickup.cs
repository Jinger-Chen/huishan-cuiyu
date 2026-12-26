using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GardenPuzzle
{
    private const float RiceLands = .48f, RiceReturns = 1.07f, RiceDuration = 1.42f;
    private GardenRiceGrain presentedRice;
    private bool ShowingRice => presentedRice != null;
    private Vector2 riceOrigin;
    private float riceAge, riceStartSize;
    private bool riceChimed, riceFastForward;
    private Camera riceLens;
    private GardenRiceFrost riceFrost;
    private RenderTexture ricePortrait;
    private CommandBuffer riceDraw;
    private GUIStyle riceTitle;

    private void BeginRicePickup(GardenRiceGrain grain)
    {
        // Transfer this grain from the path to a close-up. The book has already
        // been saved, so skipping the animation never changes the inventory.
        Vector3 projected = View.WorldToViewportPoint(grain.Position);
        riceOrigin = projected.z > 0 ? new(Mathf.Clamp01(projected.x), Mathf.Clamp01(1 - projected.y))
                                     : new(.5f,.62f);
        riceStartSize = .51f / (2 * Mathf.Max(.5f,View.orthographicSize));
        presentedRice = grain;
        grain.gameObject.SetActive(false);
        riceAge = 0;
        riceChimed = riceFastForward = false;
        scenePressed = false;
        viewRig.showingPickup = true;
        if (!riceLens) CreateRiceLens();
        RenderRice(0);
    }

    private void TickRicePickup()
    {
        // Consume the press here and play the remaining motion faster so that
        // even an early skip keeps the same continuous path to the counter.
        if (!verify && riceAge > .12f && (Input.GetMouseButtonDown(0) ||
            Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape)))
            riceFastForward = true;
        riceAge += Time.unscaledDeltaTime * (riceFastForward ? 5f : 1f);
        float age = riceAge;
        if (!riceChimed && age >= RiceLands)
        {
            riceChimed = true;
            PlayChime(2);
        }
        if (age < RiceDuration)
        {
            RenderRice(age);
            return;
        }
        riceFrost.SetStrength(0);
        riceDraw.Clear();
        Destroy(presentedRice.gameObject);
        presentedRice = null;
        viewRig.showingPickup = false;
        if (verify) Debug.Log($"RICE PRESENTED {Chapter + 5}: {ChapterGrainCount(Chapter)}/{GrainsPerChapter}");
    }

    private void CreateRiceLens()
    {
        riceFrost = View.gameObject.AddComponent<GardenRiceFrost>();

        // A small transparent portrait, rendered only during pickups. No scene
        // layers, extra light, animation prefab or copy of the grain are needed.
        ricePortrait = new RenderTexture(384,384,16,RenderTextureFormat.ARGB32)
        {
            name = "米粒 · 特寫", antiAliasing = 4, wrapMode = TextureWrapMode.Clamp
        };
        riceLens = new GameObject("米粒 · 特寫鏡頭").AddComponent<Camera>();
        riceLens.enabled = false;
        riceLens.clearFlags = CameraClearFlags.SolidColor;
        riceLens.backgroundColor = Color.clear;
        riceLens.cullingMask = 0;
        riceLens.orthographic = true;
        riceLens.orthographicSize = .255f;
        riceLens.nearClipPlane = .05f;
        riceLens.farClipPlane = 3f;
        riceLens.allowHDR = false;
        riceLens.targetTexture = ricePortrait;
        riceLens.aspect = 1;
        riceDraw = new CommandBuffer { name = "米粒 · 金色切面" };
        riceLens.AddCommandBuffer(CameraEvent.AfterForwardOpaque,riceDraw);
    }

    private static float RiceEase(float start, float end, float age) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,age));

    private static float RiceBlur(float age) =>
        RiceEase(0,.32f,age) * (1 - RiceEase(RiceReturns,RiceDuration,age));

    private void RenderRice(float age)
    {
        riceFrost.SetStrength(RiceBlur(age));
        float rise = RiceEase(0, RiceLands, age);
        float turn = RiceEase(.12f, RiceReturns, age);
        float home = RiceEase(RiceReturns, RiceDuration, age);
        float settle = Mathf.Sin(Mathf.PI * RiceEase(.32f,.77f,age));
        float sweep = Mathf.Lerp(-.18f, 1.18f, RiceEase(.38f,.86f,age));
        Quaternion rotation = Quaternion.AngleAxis(-31 + 12*settle + 3*turn - 14*home,Vector3.forward) *
                              Quaternion.Euler(-8 + 13*rise - 8*turn, -12 + 144*rise + 74*turn + 68*home, 0);
        riceDraw.Clear();
        presentedRice.DrawPortrait(riceDraw,rotation,sweep);
        riceLens.Render();
    }

    private void DrawRicePickup(Rect viewport, Rect hud)
    {
        if (Event.current.type != EventType.Repaint) return;
        float age = riceAge;
        float rise = RiceEase(0,RiceLands,age);
        float home = RiceEase(RiceReturns,RiceDuration,age);
        float lettering = RiceEase(.24f,.48f,age) * (1 - RiceEase(1,1.22f,age));
        float stampIn = RiceEase(RiceLands,RiceLands+.23f,age);
        float accent = Mathf.Sin(Mathf.PI * stampIn);
        float w = viewport.width, h = viewport.height;
        float unit = Mathf.Min(h,w)/770f;
        Vector2 start = Vector2.Scale(riceOrigin,new Vector2(w,h));
        Vector2 focus = new(w*.5f,h*.44f);
        Vector2 end = Pixels(hud).center;
        // Pick up from the path, settle briefly, then arc toward the counter.
        float lift = Mathf.Sin(Mathf.PI*rise), arc = Mathf.Sin(Mathf.PI*home);
        float settle = Mathf.Sin(Mathf.PI*RiceEase(.30f,.65f,age));
        float drift = Mathf.Sin(Mathf.PI*RiceEase(.62f,RiceReturns,age));
        Vector2 center = Vector2.Lerp(Vector2.Lerp(start,focus,rise),end,home);
        center.x += unit * ((start.x < focus.x ? 25 : -25)*lift + (end.x < focus.x ? 43 : -43)*arc);
        center.y -= unit * (37*lift + 6*settle + 4*drift + 24*arc);
        float size = Mathf.Lerp(Mathf.Lerp(h*riceStartSize,216*unit,rise) + 13*unit*settle,15*unit,home);
        int count = ChapterGrainCount(Chapter);
        Color old = GUI.color;
        void Grain(Vector2 pos,float diameter,Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(new Rect(pos.x-diameter*.5f,pos.y-diameter*.5f,diameter,diameter),ricePortrait);
        }
        // No full-screen wash or halo. If blur isn't supported, keep the scene clear.
        Grain(center,size,new(1,1,1,1-RiceEase(1.34f,RiceDuration,age)));
        if (lettering > 0)
        {
            riceTitle ??= Typeface(TextAnchor.MiddleCenter);
            riceTitle.fontSize = Mathf.Max(13,Mathf.RoundToInt(25*unit));
            float baseline = focus.y + (154 + 9*(1-lettering))*unit;
            // Reverse only the type on bright garden palettes. No panel behind it.
            bool bright = GardenLook.LightBackground;
            Color ink = new(.065f,.17f,.17f,1f);
            Color pearl = new(1,.99f,.94f,1f);
            Color shade = bright ? pearl : ink;
            shade.a = (bright ? .54f : .74f)*lettering;
            GUI.color = shade;
            GUI.Label(new Rect(0,baseline-25*unit+1.2f*unit,w,50*unit),"金色米粒",riceTitle);
            Color title = bright ? ink : pearl;
            title.a = lettering;
            GUI.color = title;
            GUI.Label(new Rect(0,baseline-25*unit,w,50*unit),"金色米粒",riceTitle);
            for (int i=0; i<GrainsPerChapter; ++i)
            {
                float appear = RiceEase(.22f+.045f*i,.40f+.045f*i,age);
                float light = i < count-1 ? 1 : i == count-1 ? stampIn : 0;
                float pulse = i == count-1 ? accent : 0;
                Vector2 mark = new(w*.5f+(i-1)*27*unit,baseline+(39+7*(1-appear)-5*pulse)*unit);
                float diameter = (20 + 7*pulse)*unit*appear;
                float opacity = lettering*appear;
                float offset = light*1.7f*unit;
                Grain(mark + Vector2.down*offset,diameter*(1+.11f*light),new(.08f,.20f,.22f,(.56f+.16f*light)*opacity));
                if (light > 0) Grain(mark,diameter,new(1,1,1,opacity*light));
            }
        }
        GUI.color = old;
        if (home > .5f) Write(hud,$"米粒 {count}/{GrainsPerChapter}",rightAction,.88f*(home*2-1));
    }

    private void DisposeRiceLens()
    {
        if (riceFrost) Destroy(riceFrost);
        if (riceLens)
        {
            riceLens.RemoveCommandBuffer(CameraEvent.AfterForwardOpaque,riceDraw);
            riceLens.targetTexture = null;
            Destroy(riceLens.gameObject);
        }
        riceDraw?.Release();
        if (ricePortrait) Destroy(ricePortrait);
    }
}
