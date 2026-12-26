Shader "Huishan/Exit Light"
{
    Properties
    {
        _Reveal ("Opening", Range(0,1)) = 0
        _Slope ("Approach slope", Float) = 0
        _OpenAir ("Pavilion", Float) = 0
    }
    SubShader
    {
        // Before the walker and route markers. No shadow, depth or collider.
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Pass
        {
            Cull Back ZWrite Off ZTest LEqual
            Blend One OneMinusSrcAlpha
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float _Reveal, _Slope, _OpenAir;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 screen : TEXCOORD0;
                float3 local : TEXCOORD1;
                float eye : TEXCOORD2;
            };

            Varyings Vert(appdata_base v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.screen = ComputeScreenPos(o.position);
                o.local = v.vertex.xyz;
                o.eye = -UnityObjectToViewPos(v.vertex).z;
                return o;
            }

            // Measure x in half-widths, y in door heights and z in metres.
            float3 Passage(float3 box)
            {
                float3 p = box * float3(3.2,2.4,3.2);
                p.y += .36 - _Slope * max(0,-p.z-.16);
                return p;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // All four garden cameras are orthographic. Stop each ray at
                // the first visible rock face or stair, even during an orbit.
                float depth = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen));
                #if defined(UNITY_REVERSED_Z)
                    depth = 1-depth;
                #endif
                float stone = lerp(_ProjectionParams.y, _ProjectionParams.z, depth) - i.eye;
                float3 ray = mul((float3x3)unity_WorldToObject, -UNITY_MATRIX_V[2].xyz);
                float3 sides = (.5 - sign(ray)*i.local) / max(abs(ray),.00001);
                float reach = min(stone,min(sides.x,min(sides.y,sides.z)));
                clip(reach-.0001);

                float t = _Time.y;
                float breathe = .97 + .03*sin(t*1.38);
                float3 floorPoint = Passage(i.local + ray * stone);
                float trail = saturate(-floorPoint.z / 1.32);
                float ax = abs(floorPoint.x);
                float edge = 1-smoothstep(.62,1.1,ax/(1+.18*trail));
                float distanceFade = smoothstep(-1.38,.23,floorPoint.z) * (1-smoothstep(.64,1.23,floorPoint.z));
                float tread = 1-smoothstep(.07,.27,abs(floorPoint.y));
                float slit = smoothstep(.52,.68,ax)*(1-smoothstep(.7,.82,ax));
                float spill = edge*distanceFade*tread*(1-.32*slit);
                float wall = (1-smoothstep(.82,1.36,ax)) * smoothstep(-.14,.46,floorPoint.z)
                    * (1-smoothstep(.6,1.27,floorPoint.z)) * (1-smoothstep(.62,1.15,floorPoint.y))
                    * smoothstep(-.22,.06,floorPoint.y) * (1-_OpenAir);

                // Integrate only this short segment. The brightest air is a
                // little behind the sill, with a lower, wider veil over the steps.
                const int samples = 12;
                float2 sum = 0;
                float3 stepRay = ray * (reach / samples);
                [unroll] for (int j=0; j<samples; j++)
                {
                    float3 p = Passage(i.local + stepRay * (j+.5));
                    float rim = abs(p.x) + .56*max(p.y-.54,0);
                    float arch = (1-smoothstep(.46,1.05,rim)) * (1-smoothstep(.38,1.01,p.y));
                    float core = smoothstep(-.21,.35,p.z)*(1-smoothstep(.52,1.09,p.z));
                    float veil = smoothstep(-1.14,.08,p.z)*(1-smoothstep(.02,.69,p.y-.38*p.z));
                    // The open pavilion receives two shafts through the eaves.
                    float lattice = p.x-.46*p.y;
                    float sun = 1-smoothstep(.16,.54,abs(lattice-.10));
                    float glint = 1-smoothstep(.02,.18,abs(lattice+.56));
                    float sky = (1-smoothstep(.08,.54,abs(p.z-.19*p.y))) *
                        (1-smoothstep(.48,1.14,p.y)) * (sun + .61*glint);
                    float field = lerp(arch * (core + .32*veil), sky, _OpenAir);
                    float stripe = p.x - p.y*.37 + p.z*.07 + .035*sin(t*.83);
                    float shafts = .64 + .36*smoothstep(-.18,-.07,stripe)*(1-smoothstep(.38,.46,stripe))
                        + .21*(1-smoothstep(.04,.09,abs(stripe+.55)));
                    float density = field * shafts * smoothstep(-.15,.015,p.y);
                    sum += float2(density,density*smoothstep(.03,.54,p.y));
                }
                float air = sum.x * (reach / samples);
                float glow = (air*2.65 + .68*spill + .48*wall) * breathe * _Reveal;
                float opacity = 1-exp2(-glow);
                // Cool reflected light on the floor, warmer suspended light above.
                // Keep a little of the existing rock in the brightest part.
                float warmth = sum.y / max(.001,sum.x);
                float3 pearl = lerp(float3(.54,.90,.85),float3(1.08,.94,.58),warmth);
                pearl = lerp(pearl,float3(1.06,1.04,.97),smoothstep(.34,.91,opacity));
                // On white paving the shaft needs colour as well as luminance.
                float3 sunbeam = lerp(float3(.32,.93,.87),float3(1.36,1.04,.46),smoothstep(.10,.52,warmth));
                sunbeam += float3(.44,.24,.52)*smoothstep(.32,.96,air);
                return half4(lerp(pearl,sunbeam,_OpenAir)*opacity,opacity);
            }
            ENDCG
        }
    }
}
