Shader "Huishan/ObjectMotes"
{
    Properties
    {
        _Brightness ("Light strength", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent+22" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex MoteVertex
            #pragma fragment MoteFragment
            #include "UnityCG.cginc"

            half _Brightness;

            struct Mote
            {
                float4 center : POSITION;
                float2 corner : TEXCOORD0;
                float4 offset : TEXCOORD1;
                float4 motion : TEXCOORD2;
                half4 tint : COLOR;
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 corner : TEXCOORD0;
                half3 light : TEXCOORD1;
            };

            Varyings MoteVertex(Mote mote)
            {
                float seed = mote.motion.w;
                float phase = mote.offset.w;
                float age = frac(_Time.y / lerp(3.3, 6.7, seed) + phase);
                float sway = phase*6.283185 + _Time.y*lerp(.45,.86,seed);
                float3 drift = float3(.20*sin(sway), .25*(age-.5)+.11*cos(sway*.83), .19*cos(sway));
                float3 local = mote.center.xyz + (mote.offset.xyz*lerp(.57,.86,age)+drift)*mote.motion.xyz;
                float3 world = mul(unity_ObjectToWorld,float4(local,1)).xyz;
                float3 across = UNITY_MATRIX_V[0].xyz;
                float3 up = UNITY_MATRIX_V[1].xyz;
                float size = lerp(.012,.035,seed*seed);
                world += (across*mote.corner.x + up*mote.corner.y)*size;

                half fade = smoothstep(.03,.24,age)*(1-smoothstep(.62,.98,age));
                half pulse = .79h+.21h*sin(sway*2.8+seed*5.1);
                Varyings output;
                output.clip = UnityWorldToClipPos(world);
                output.corner = mote.corner;
                output.light = mote.tint.rgb * (_Brightness*fade*pulse*lerp(.73h,2.1h,seed*seed));
                return output;
            }

            half4 MoteFragment(Varyings input) : SV_Target
            {
                half radius = length(input.corner);
                half core = 1-smoothstep(.12h,.53h,radius);
                half halo = saturate(1-radius);
                return half4(input.light*(core+.34h*halo*halo),0);
            }
            ENDCG
        }
    }
}
