Shader "Huishan/WaterSparks"
{
    Properties
    {
        _Impact ("Impact center", Vector) = (3.05,1.391,1.902,0)
        _Spring ("Spring eye", Vector) = (2.92,6.113,3.93,0)
        _Brightness ("Light strength", Range(0,2)) = 1
        _FallFront ("Spring advance", Float) = 1
        _StreamLength ("Eye to pool", Float) = 6.24
        _LipDistance ("Eye to crest", Float) = 1.62
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend One One
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SparkVertex
            #pragma fragment SparkFragment
            #include "UnityCG.cginc"
            float4 _Impact, _Spring;
            float _StreamLength, _LipDistance;
            half _Brightness, _FallFront, _GardenLook;
            struct Particle
            {
                float4 pointOS : POSITION;
                float3 tangentOS : NORMAL;
                float2 corner : TEXCOORD0;
                float4 seed : TEXCOORD1;
                float4 variant : TEXCOORD2;
            };
            struct Spark
            {
                float4 clip : SV_POSITION;
                float2 corner : TEXCOORD0;
                half3 light : TEXCOORD1;
                half softness : TEXCOORD2;
            };
            half3 Hue(float variation)
            {
                bool blue = _GardenLook > 1.5 && _GardenLook < 2.5;
                return blue ? lerp(half3(.02,.51,1.25),half3(.28,1.16,1.7),variation)
                    : lerp(half3(.36,.86,.77),half3(.95,1.07,.92),variation);
            }
            Spark Strand(Particle p)
            {
                float d = p.corner.y;
                float down = max(0,d-_LipDistance);
                float depth = saturate(down/(_StreamLength-_LipDistance));
                float spread = smoothstep(0,.98,d);
                // Projected normal of this particular line, even at the curved lip.
                float3 tangent = UnityObjectToWorldDir(p.tangentOS);
                float3 side = cross(UNITY_MATRIX_V[2].xyz,tangent);
                side *= rsqrt(max(.0001,dot(side,side)));
                float width = lerp(.012,.024,p.seed.w)*lerp(.36,1,spread)*(1+.12*depth);
                float3 world = mul(unity_ObjectToWorld,p.pointOS).xyz + side*p.corner.x*width;
                // Integrated travel time is C1 continuous when the flow starts to fall.
                float travel = min(d,_LipDistance) + 2*(sqrt(1+down)-1);
                float phase = travel*7.4 - _Time.y*5.5 + p.seed.x*6.283185;
                float flow = .5 + .5*sin(phase);
                float slow = .5 + .5*sin(phase*.49+p.seed.w*4.7);
                float light = (.26 + .43*flow*flow + .16*slow)*lerp(.82,1.1,p.seed.z);
                float fade = smoothstep(.008,.19,d)*lerp(.82,1,spread)*(1-.62*smoothstep(.94,1,depth));
                float tip = _FallFront*(_StreamLength+.46)-.15;
                Spark o;
                o.clip = UnityWorldToClipPos(world);
                o.corner = p.corner;
                o.light = Hue(p.variant.w)*(light*fade*_Brightness*smoothstep(-.06,.19,tip-d));
                o.softness = -1;
                return o;
            }
            Spark SparkVertex(Particle p)
            {
                float4 s = p.seed;
                float region = p.variant.x;
                if (region > 3.5) return Strand(p);
                float duration = region < 1.5 ? lerp(.72,1.16,s.w) : region < 2.5 ? lerp(.49,1.03,s.w) : lerp(1.46,2.78,s.w);
                float age = frac(_Time.y/duration+s.x);
                float width = lerp(.010,.031,pow(s.z,1.7));
                float fade = smoothstep(0,.10,age)*(1-smoothstep(.79,1,age));
                float energy = lerp(.52,1.16,s.w*s.w);
                float3 center;
                if (region < 1.5)
                {
                    center = _Spring.xyz + float3((s.y-.5)*.21,.016,-.065*age);
                    center.y += 4*lerp(.018,.070,s.z)*age*(1-age);
                    energy *= .56;
                    width *= .68;
                }
                else if (region < 2.5)
                {
                    float angle = lerp(.10,3.04,s.y);
                    float2 fan = float2(cos(angle),-sin(angle))*lerp(.16,.90,s.z);
                    center = _Impact.xyz + float3((p.variant.z-.5)*.69,.028,-.04);
                    center.xz += fan*age;
                    center.y += 4*lerp(.043,.33,s.w*s.w)*age*(1-age);
                }
                else
                {
                    float angle = lerp(.08,3.06,s.y)+.31*age;
                    float radius = lerp(.14,lerp(.55,1.51,s.w),age);
                    center = _Impact.xyz + float3(.16,.041,-.13);
                    center.xz += float2(cos(angle),-sin(angle))*radius+float2(.17*age,-.25*age);
                    center.y += .019*sin(angle*5.3+age*17.8);
                    width *= .78;
                    energy *= .68;
                }
                float3 world = mul(unity_ObjectToWorld,float4(center,1)).xyz;
                world += (UNITY_MATRIX_V[0].xyz*p.corner.x+UNITY_MATRIX_V[1].xyz*p.corner.y)*width;
                float tip = _FallFront*(_StreamLength+.46)-.15;
                float running = region < 1.5 ? smoothstep(.12,.34,tip) : smoothstep(_StreamLength-.02,_StreamLength+.24,tip);
                Spark o;
                o.clip = UnityWorldToClipPos(world);
                o.corner = p.corner;
                o.light = Hue(p.variant.w)*(energy*fade*_Brightness*running);
                o.softness = lerp(.18,.83,p.variant.w);
                return o;
            }
            half4 SparkFragment(Spark input) : SV_Target
            {
                if (input.softness < 0)
                {
                    half across = abs(input.corner.x);
                    half core = 1-smoothstep(.14h,.61h,across);
                    half fringe = 1-smoothstep(.30h,1.0h,across);
                    return half4(input.light*(.79h*core+.21h*fringe),0);
                }
                half r = length(input.corner);
                half core = 1-smoothstep(.13h,.48h+input.softness*.22h,r);
                half halo = max(0,1-r);
                return half4(input.light*(core+.38h*halo*halo),0);
            }
            ENDCG
        }
    }
}
