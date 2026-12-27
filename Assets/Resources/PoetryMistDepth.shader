Shader "Huishan/Poetry Mist Depth"
{
    Properties { _Visibility("Visibility", Range(0,1)) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent-33" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Pass
        {
            ColorMask 0
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Visibility;
            float4 vert(float4 vertex:POSITION):SV_POSITION { return UnityObjectToClipPos(vertex); }
            half4 frag():SV_Target { clip(_Visibility-.0001); return 0; }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct v2f { V2F_SHADOW_CASTER; };
            float _Visibility;
            v2f vert(appdata_base v) {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i) : SV_Target {
                float threshold = frac(52.982 * frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                clip(_Visibility - max(.0001,threshold));
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
    Fallback Off
}
