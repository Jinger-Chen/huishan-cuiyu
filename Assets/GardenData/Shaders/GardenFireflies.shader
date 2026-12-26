Shader "Huishan/Fireflies"
{
    SubShader
    {
        Tags { "Queue"="Transparent+25" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            struct Particle
            {
                float4 center : POSITION;
                float2 corner : TEXCOORD0;
                float4 random : TEXCOORD1;
            };

            struct Varyings
            {
                float4 clip : SV_POSITION;
                half2 corner : TEXCOORD0;
                half2 flash : TEXCOORD1;
            };

            Varyings Vertex(Particle particle)
            {
                float time = _Time.y;
                float phase = particle.random.x * 6.283185;
                float sway = time * lerp(.32, .79, particle.random.y) + phase;
                float3 drift = float3(
                    .15 * sin(sway) + .055 * sin(sway * 1.73 + phase),
                    .105 * sin(sway * .82 + phase) + .025 * sin(sway * 1.92),
                    .17 * cos(sway * .76) + .043 * sin(sway * 1.41 - phase));
                float pulse = frac(time / lerp(3.5, 6.1, particle.random.z) + particle.random.x);
                float glimmer = smoothstep(.03, .10, pulse) * (1 - smoothstep(.16, .26, pulse));
                float echo = smoothstep(.29, .34, pulse) * (1 - smoothstep(.38, .47, pulse));
                half intensity = .078h + glimmer * 1.08h + echo * .37h;

                float radius = lerp(.065, .109, particle.random.w) * (.91 + .09 * glimmer);
                float3 world = mul(unity_ObjectToWorld, float4(particle.center.xyz + drift, 1)).xyz;
                world += radius * (UNITY_MATRIX_V[0].xyz * particle.corner.x + UNITY_MATRIX_V[1].xyz * particle.corner.y);

                Varyings output;
                output.clip = UnityWorldToClipPos(world);
                output.corner = particle.corner;
                output.flash = half2(intensity, particle.random.w);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half radius = length(input.corner);
                half core = 1 - smoothstep(.08h, .34h, radius);
                half glow = 1 - smoothstep(.13h, 1.0h, radius);
                half3 hue = lerp(half3(.54h, .87h, .14h), half3(.96h, .68h, .14h), input.flash.y);
                half3 light = core * half3(1.07h, 1.03h, .72h) + .40h * glow * glow * hue;
                return half4(light * input.flash.x, 0);
            }
            ENDCG
        }
    }
}
