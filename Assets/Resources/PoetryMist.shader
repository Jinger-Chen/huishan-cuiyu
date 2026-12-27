Shader "Huishan/Poetry Mist"
{
    Properties
    {
        _Color ("Feathers", Color) = (1,1,1,1)
        _Glossiness ("Smoothness", Range(0,1)) = .23
        _Visibility ("Visibility", Range(0,1)) = 1
        _IntoCave ("Direction into cave", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent-32" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        CGPROGRAM
        #pragma surface surf Standard alpha:fade fullforwardshadows nofog
        #pragma target 3.0
        struct Input { float3 worldPos; float4 tint : COLOR; };
        half4 _Color;
        half _Glossiness, _Visibility;
        float4 _IntoCave;
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            // The nose enters the warm haze first. The same depth gradient
            // reveals it first when the bird walks out facing the other way.
            float depth = dot(IN.worldPos,_IntoCave.xyz) - _IntoCave.w;
            half inMist = 4 * _Visibility * (1 - _Visibility);
            half amount = saturate(_Visibility - inMist * .54 * depth);
            o.Albedo = _Color.rgb * IN.tint.rgb * lerp(half3(1,1,1),half3(.92,.73,.58),inMist);
            o.Smoothness = _Glossiness;
            o.Emission = half3(.23,.109,.04) * inMist;
            o.Alpha = amount;
        }
        ENDCG
    }
    Fallback Off
}
