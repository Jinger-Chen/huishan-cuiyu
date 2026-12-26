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
    private Texture2D riceLight;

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

        const int size = 96;
        riceLight = new Texture2D(size,size,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
        for (int y=0; y<size; ++y)
        for (int x=0; x<size; ++x)
        {
            float r = new Vector2(x+.5f-size/2f,y+.5f-size/2f).magnitude / (size/2f);
            riceLight.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-r*r),4)));
        }
        riceLight.Apply(false,true);
    }

    private static float RiceEase(float start, float end, float age) =>
        Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,age));

    private static float RiceVeil(float age) =>
        RiceEase(0,.32f,age) * (1 - RiceEase(RiceReturns,RiceDuration,age));

    private void RenderRice(float age)
    {
        riceFrost.SetStrength(RiceVeil(age));
        float reveal = RiceEase(0,RiceLands,age);
        float turn = RiceEase(.04f,1.24f,age);
        float glint = Mathf.Exp(-Mathf.Pow((age-RiceLands)*8,2));
        Quaternion rotation = Quaternion.AngleAxis(-31 + 7*reveal - 4*turn,Vector3.forward) *
                              Quaternion.Euler(-8+10*reveal, -12 + 148*reveal + 66*turn,0);
        riceDraw.Clear();
        presentedRice.DrawPortrait(riceDraw,rotation,glint);
        riceLens.Render();
    }

    private void DrawRicePickup(Rect viewport, Rect hud)
    {
        if (Event.current.type != EventType.Repaint) return;
        float age = riceAge;
        float rise = RiceEase(0,RiceLands,age);
        float home = RiceEase(RiceReturns,RiceDuration,age);
        float veil = RiceVeil(age);
        float lettering = RiceEase(.22f,.46f,age) * (1 - RiceEase(1,1.22f,age));
        float stampIn = RiceEase(RiceLands,RiceLands+.16f,age);
        float accent = Mathf.Sin(Mathf.PI*stampIn);
        float w = viewport.width, h = viewport.height;
        float unit = Mathf.Min(h,w)/770f;
        Vector2 start = Vector2.Scale(riceOrigin,new Vector2(w,h));
        Vector2 focus = new(w*.5f,h*.44f);
        Vector2 end = Pixels(hud).center;
        Vector2 center = Vector2.Lerp(Vector2.Lerp(start,focus,rise),end,home);
        center.y -= unit * (40*Mathf.Sin(Mathf.PI*rise) + 21*Mathf.Sin(Mathf.PI*home));
        float size = Mathf.Lerp(Mathf.Lerp(h*riceStartSize,216*unit,rise) + 8*unit*accent,15*unit,home);
        int count = ChapterGrainCount(Chapter);
        Color old = GUI.color;
        void ImageAt(Texture image,Vector2 pos,float diameter,Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(new Rect(pos.x-diameter*.5f,pos.y-diameter*.5f,diameter,diameter),image);
        }
        if (!riceFrost.isActiveAndEnabled)
        {
            // Retain contrast on devices that cannot run the filter.
            GUI.color = new Color(.025f,.084f,.102f,.83f*veil);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);
        }
        ImageAt(riceLight,center,size*1.92f,new(1,.94f,.76f,.15f*veil));
        ImageAt(ricePortrait,center,size,new(1,1,1,1-RiceEase(1.33f,RiceDuration,age)));
        if (lettering > 0)
        {
            riceTitle ??= Typeface(TextAnchor.MiddleCenter);
            riceTitle.fontSize = Mathf.Max(13,Mathf.RoundToInt(25*unit));
            float baseline = focus.y + (154 + 9*(1-lettering))*unit;
            GUI.color = new Color(1,.97f,.88f,lettering);
            GUI.Label(new Rect(0,baseline-25*unit,w,50*unit),"金色米粒",riceTitle);
            for (int i=0; i<GrainsPerChapter; ++i)
            {
                float light = i < count-1 ? 1 : i == count-1 ? stampIn : 0;
                float pulse = i == count-1 ? accent : 0;
                Vector2 mark = new(w*.5f+(i-1)*26*unit,baseline+39*unit);
                if (pulse > 0) ImageAt(riceLight,mark,48*unit,new(1,.93f,.72f,pulse*.38f));
                ImageAt(ricePortrait,mark,(19+6*pulse)*unit,new(1,1,1,lettering*Mathf.Lerp(.25f,1,light)));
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
        if (riceLight) Destroy(riceLight);
    }
}
