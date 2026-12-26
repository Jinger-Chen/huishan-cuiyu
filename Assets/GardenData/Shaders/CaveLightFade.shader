Shader "Huishan/Cave Light Fade"
{
    Properties
    {
        _Tint ("Stone tint", Color) = (1,1,1,1)
        _Opacity ("Opacity", Range(0,1)) = 1
        _Shimmer ("Light in stone", Range(0,1)) = 0
        _BeamGlow ("Air glow", Range(0,1)) = .66
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ CAVE_SPOT_BEAM
            #include "UnityCG.cginc"
            struct v2f { float4 pos : SV_POSITION; float4 color : COLOR; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; float2 uv : TEXCOORD2; float stepPhase : TEXCOORD3; };
            float4 _Tint;
            float _Opacity, _Shimmer, _BeamGlow;
            v2f vert(appdata_full v)
            {
                v2f o;
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                float progress = saturate((worldPos.z - 4.88) / 2.28);
                #if !defined(CAVE_SPOT_BEAM)
                float reveal = smoothstep(progress * 0.58, progress * 0.58 + 0.42, _Opacity);
                float lift = (1.0 - reveal);
                // Slower, deeper rise from below with a gentle settle
                float bounce = sin(reveal * 3.14159265) * (1.0 - reveal) * 0.068;
                v.vertex.y += -lift * lift * 0.68 + bounce;
                worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                #endif
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = worldPos;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = v.texcoord.xy;
                o.stepPhase = progress;
                return o;
            }
            float4 frag(v2f i, fixed facing : VFACE) : SV_Target
            {
                #if defined(CAVE_SPOT_BEAM)
                clip(facing);
                float3 sight = unity_OrthoParams.w > .5 ? normalize(UNITY_MATRIX_V[2].xyz) : normalize(_WorldSpaceCameraPos - i.world);
                float core = pow(saturate(abs(dot(normalize(i.normal), sight))), 2.2);
                float topFade = smoothstep(0, .14, i.uv.y);
                float bottomFade = 1 - smoothstep(.52, 1.0, i.uv.y);
                float taper = topFade * bottomFade * bottomFade;
                return float4(1, .86, .63, core * taper * _BeamGlow * .52);
                #endif
                clip(facing);
                float stepReveal = smoothstep(i.stepPhase * 0.58, i.stepPhase * 0.58 + 0.42, _Opacity);
                // Match Architecture Glow porcelain stone palette during materialization
                float3 n = normalize(i.normal);
                float key = saturate((saturate(.50 + .50 * dot(n, normalize(float3(-.45, .72, -.53)))) - .12) * 2.10);
                float3 shade = float3(.16, .52, .78);
                float3 lit = float3(.97, 1.0, 1.0);
                float3 porcelain = lerp(shade, lit, saturate(.06 + .96 * key * key));
                float rim = 1.0 - saturate(abs(dot(n, normalize(UNITY_MATRIX_V[2].xyz))));
                float waveFront = exp(-pow((stepReveal - 0.55) * 3.6, 2.0)) * step(0.01, _Opacity) * step(_Opacity, 0.995);
                float3 warmGold = float3(1.0, .89, .58);
                float3 cyanRim = float3(.65, .91, 1.0) * pow(rim, 2.4) * 0.65;
                float3 finalRgb = porcelain * (0.98 + 0.24 * key) + cyanRim + warmGold * (waveFront * 0.28 + _Shimmer * 0.14);
                return float4(finalRgb, 1.0);
            }
            ENDCG
        }
    }
}
