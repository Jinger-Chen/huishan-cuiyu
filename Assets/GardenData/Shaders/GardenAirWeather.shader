Shader "Huishan/Air Weather"
{
    Properties { _MainTex ("Scene", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert_img
            #pragma fragment Fragment
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float3 _WeatherEye, _WeatherRight, _WeatherUp, _WeatherForward;
            float4 _WeatherIsland, _WeatherSetup;

            float Hash(float2 value)
            {
                float3 p = frac(value.xyx * float3(.1031, .0973, .1099));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float Field(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                float2 t = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), t.x),
                    lerp(Hash(i + float2(0, 1)), Hash(i + 1), t.x), t.y);
            }

            float Radial(float2 position, float innerRadius, float outerRadius)
            {
                float2 delta = (position - _WeatherIsland.xz) * float2(1, .86);
                return 1 - smoothstep(innerRadius, outerRadius, dot(delta, delta));
            }

            float Mist(float3 origin, float depth)
            {
                float3 ray = _WeatherForward;
                float vertical = min(-.03, ray.y);
                float high = (_WeatherIsland.w + 1.17 - origin.y) / vertical;
                float low = (_WeatherIsland.w - .72 - origin.y) / vertical;
                float enter = max(_WeatherSetup.x, high);
                float stepLength = max(0, min(low, depth) - enter) / 5;
                if (stepLength <= 0) return 0;

                float density = 0;
                [unroll] for (int index = 0; index < 5; index++)
                {
                    float3 p = origin + ray * (enter + (index + .5) * stepLength);
                    float2 drift = p.xz - _WeatherSetup.w * float2(.034, .019);
                    float contour = Field(drift * .32);
                    float height = p.y - _WeatherIsland.w - (contour - .5) * .62;
                    float band = smoothstep(-.68, -.13, height) * (1 - smoothstep(.06, .91, height));
                    float rolls = .29 + .71 * Field(drift * float2(.68, .45) + 7.6);
                    density += band * rolls * Radial(p.xz, 12, 76);
                }
                return min(.53, 1 - exp(-.55 * density * stepLength));
            }

            float Shower(float3 origin, float depth, float offset, float2 tile, float seed, float rate)
            {
                float centre = dot(_WeatherIsland.xyz - origin, _WeatherForward);
                float plane = centre + offset;
                float visible = smoothstep(plane - .10, plane + .16, depth);
                float3 p = origin + _WeatherForward * plane;
                float mask = Radial(p.xz, 25, 121) * smoothstep(-2.2, -.4, p.y - _WeatherIsland.w)
                    * (1 - smoothstep(3.4, 6.8, p.y - _WeatherIsland.w));
                float2 q = float2(dot(p, normalize(_WeatherRight)), dot(p, normalize(_WeatherUp)));
                q.x += .19 * q.y;
                float2 grid = q * tile + float2(seed, .9 * seed + _WeatherSetup.w * rate);
                float2 cell = floor(grid), f = frac(grid);
                float seedValue = Hash(cell + seed);
                float dropX = .15 + .7 * Hash(cell + float2(12.2, -5.8) + seed);
                float distanceToStem = abs(f.x - dropX);
                float aa = max(.018, fwidth(grid.x) * .60);
                float stem = 1 - smoothstep(.010, .010 + aa, distanceToStem);
                float length = .25 + .28 * Hash(cell + float2(-8.2, 4.1));
                float tip = smoothstep(.08, .15, f.y) * (1 - smoothstep(length, length + .12, f.y));
                return stem * tip * step(.88, seedValue) * visible * mask;
            }

            half4 Fragment(v2f_img i) : SV_Target
            {
                half4 scene = tex2D(_MainTex, i.uv);
                float2 sampleUV = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) sampleUV.y = 1 - sampleUV.y;
                #endif
                float raw = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, sampleUV);
                #if defined(UNITY_REVERSED_Z)
                raw = 1 - raw;
                #endif
                // The island camera is orthographic, so device depth is already linear.
                float depth = lerp(_WeatherSetup.x, _WeatherSetup.y, raw);
                float2 filmPoint = sampleUV * 2 - 1;
                float3 origin = _WeatherEye + _WeatherRight * filmPoint.x + _WeatherUp * filmPoint.y;

                if (_WeatherSetup.z < 1.5)
                {
                    float amount = Mist(origin, depth);
                    scene.rgb = lerp(scene.rgb, half3(.64, .71, .71), amount);
                }
                else
                {
                    float front = Shower(origin, depth, -6.6, float2(5.4, 1.8), 36.2, 11.9);
                    float farther = Shower(origin, depth, -1.5, float2(8.0, 2.4), 76.6, 12.9);
                    half lum = saturate(dot(scene.rgb, half3(.2126, .7152, .0722)));
                    half3 overcast = scene.rgb * half3(.76h, .87h, .96h) + half3(.018h, .028h, .040h);
                    scene.rgb = lerp(scene.rgb, overcast, .64h);
                    half3 tint = lerp(half3(.65, .78, .82), half3(.46, .55, .59), smoothstep(.40, .83, lum));
                    scene.rgb = lerp(scene.rgb, tint, saturate(front * .41 + farther * .29));
                }
                return scene;
            }
            ENDCG
        }
    }
    Fallback Off
}
