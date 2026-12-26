Shader "Huishan/RockSpring"
{
    Properties
    {
        _Opacity ("Mist opacity", Range(0,1)) = .19
        _FlowSpeed ("Mist drift", Range(0,4)) = .72
        _DeepTint ("Jade in shadow", Color) = (.075,.22,.14,1)
        _SilkTint ("Diffuse mist tint", Color) = (.24,.39,.15,1)
        _Foot ("Pool contact height", Float) = 1.4
        _Lip ("Source lip height", Float) = 5.99
        _CenterX ("Cross-stream center", Float) = 3.04
        _HalfWidth ("Body half-width", Float) = .49
    }
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            half _Opacity;
            float _FlowSpeed, _Foot, _Lip, _CenterX, _HalfWidth;
            half4 _DeepTint, _SilkTint;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.world = mul(unity_ObjectToWorld,input.vertex).xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 p = input.world;
                float time = _Time.y * _FlowSpeed;
                float overLip = smoothstep(_Lip-.55,_Lip+.02,p.y);
                float towardSpring = overLip * smoothstep(3.22,3.67,p.z);
                float towardPool = 1-smoothstep(_Foot+.016,_Foot+.36,p.y);
                float along = p.y + overLip * max(0,p.z-2.51);
                float center = _CenterX + .044*sin(along*1.7) + .022*sin(along*3.2-time);
                float across = abs(p.x-center) / max(.04,_HalfWidth);
                float taper = 1-smoothstep(.18,1.0,across);

                // Slow, broad variations give the falling particles depth and leave the rocks visible.
                float breath = .50+.28*sin(along*2.4+time*1.11) + .17*sin(along*4.4+time*1.52+across*2.2);
                half3 tint = lerp(_DeepTint.rgb,_SilkTint.rgb,saturate(breath*.51+towardPool*.24));
                half opacity = _Opacity * (.65+.21*breath+.14*towardPool) * taper * (1-towardSpring);
                return half4(tint,saturate(opacity));
            }
            ENDCG
        }
    }
}
