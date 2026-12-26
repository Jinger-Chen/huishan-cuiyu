Shader "Huishan/Island"
{
    Properties
    {
        [Toggle] _MatteStone ("Natural stone without emission", Float) = 0
        _Plant ("Plant family", Float) = 0
        _Relief ("Relief light", Range(0,1)) = .11
        _Crest ("Small cut-face glow", Range(0,1)) = 0
        _FishGlow ("Fish back and fin light", Range(0,2)) = 0
        _JadeGlow ("Jade mineral light", Range(0,1)) = 0
        _WaterfallBed ("Wet stone under the water", Range(0,1)) = 0
        _CaveShade ("Shaded rock at the Poetry Path cave", Range(0,1)) = 0
        _PoetryCliffs ("Sunlit stone of the Poetry Path", Range(0,1)) = 0
        _AmberRecess ("Warm stone inside the Poetry Path alcoves", Range(0,1)) = 0
        _Pavilion ("Pavilion color and relief", Range(0,1)) = 0
        _PavilionRoof ("Slate tile cobalt glaze", Range(0,1)) = 0
        _PavilionBlueOnly ("Glaze blue pigments only", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Cull", Float) = 2
        _TurfBlade ("Grass blade shading", Float) = 0
        _Canopy ("Tree canopy mask", Float) = 0
        _Chroma ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]
        LOD 190
        CGPROGRAM
        #pragma surface surf Lambert addshadow fullforwardshadows nofog vertex:GardenBreeze
        #pragma target 3.0
        #include "IslandSurface.cginc"
        half _MatteStone;
        void surf(Input i, inout SurfaceOutput o)
        {
            IslandSurface(i,o);
            if (_MatteStone > .5h)
            {
                o.Albedo = i.color.rgb * _Chroma.rgb;
                o.Emission = 0;
            }
        }
        ENDCG
    }
    Fallback "Diffuse"
}
