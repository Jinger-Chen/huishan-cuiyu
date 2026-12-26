Shader "Huishan/RiceGrain"
{
    Properties
    {
        [HideInInspector] _Portrait ("Close-up", Float) = 0
        [HideInInspector] _Sweep ("Portrait glint", Float) = -1
        _Glow ("Glow intensity", Range(0.5, 2.5)) = 1.05
    }
    SubShader
    {
        Tags { "Queue"="Geometry+460" "RenderType"="Opaque" }
        Cull Back
        ZWrite On

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            half _Glow, _Portrait, _Sweep;

            struct AppData
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                fixed4 color : COLOR;
            };

            struct Varyings
            {
                float4 pos : SV_POSITION;
                half height : TEXCOORD0;
                half3 viewNormal : TEXCOORD1;
                half3 color : COLOR;
            };

            Varyings Vert(AppData v)
            {
                Varyings o;
                o.pos = UnityObjectToClipPos(v.vertex);
                // Use the full vertex range so the reflection crosses facets smoothly.
                o.height = .5h + v.vertex.y / .45h + v.vertex.x * .55h;
                o.viewNormal = normalize(mul((float3x3)UNITY_MATRIX_IT_MV, v.normal));
                o.color = v.color.rgb;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 vn = normalize(i.viewNormal);
                // Key light from upper-left front in camera space, matching the reference illustration
                half3 keyDir = normalize(half3(-0.62h, 0.58h, 0.52h));
                half3 shadowDir = normalize(half3(0.68h, -0.45h, 0.58h));
                half key = saturate(dot(vn, keyDir));
                half shadowSide = saturate(dot(vn, shadowDir));

                // Distinct low-poly facet palette from the reference illustration:
                // 1) Deep rich orange-amber on lower-right / back-turned facets
                // 2) Warm golden-amber on mid-tone facets
                // 3) Bright buttery yellow on upper-left facets
                // 4) Luminous cream-gold highlight on the top-left crown facet
                half3 deepAmber   = half3(0.95h, 0.52h, 0.08h);
                half3 midAmber    = half3(0.98h, 0.65h, 0.14h);
                half3 warmGold    = half3(1.00h, 0.78h, 0.24h);
                half3 brightCrown = half3(1.00h, 0.94h, 0.58h);

                // Combine camera-space normal key with baked per-facet variation in i.color.r
                // so every adjacent triangle has a crisp, distinct facet value and never clips to flat white.
                half facetTone = saturate(key * 0.76h + i.color.r * 0.28h - shadowSide * 0.22h);

                half3 body;
                if (facetTone < 0.36h)
                    body = lerp(deepAmber, midAmber, saturate(facetTone / 0.36h));
                else if (facetTone < 0.72h)
                    body = lerp(midAmber, warmGold, saturate((facetTone - 0.36h) / 0.36h));
                else
                    body = lerp(warmGold, brightCrown, saturate((facetTone - 0.72h) / 0.28h));

                // Subtle warm rim glisten on the lower-right edge as seen in the reference image
                half edgeSpark = pow(saturate(1.0h - abs(vn.z)), 2.4h) * shadowSide;
                body += half3(1.00h, 0.82h, 0.32h) * (edgeSpark * 0.24h);

                // Keep the same ivory-gold facets on the path and in the pickup portrait.
                body = lerp(body, half3(1,.985h,.94h), .19h);
                body *= lerp(.91h,1.02h,smoothstep(0,.92h,facetTone));
                half3 lit = body * _Glow;
                // A single reflection travels over the actual facets. Leave
                // the path grain and all pixels outside its silhouette alone.
                if (_Portrait > .5h)
                {
                    half band = 1 - smoothstep(.015h,.135h,abs(i.height - _Sweep));
                    half turn = saturate(.45h + .55h * vn.x);
                    lit *= 1 - .18h * smoothstep(.58h,.95h,abs(vn.x));
                    lit = lerp(lit, half3(1,1,.99h), band * (.16h + .49h * turn));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                    // The portrait goes through an sRGB render texture and IMGUI.
                    // Match that extra transfer on the path so pickup doesn't change hue.
                    if (_Portrait < 0.5h)
                        lit = LinearToGammaSpace(saturate(lit));
                #endif
                return half4(lit, 1.0h);
            }
            ENDCG
        }
    }
}
