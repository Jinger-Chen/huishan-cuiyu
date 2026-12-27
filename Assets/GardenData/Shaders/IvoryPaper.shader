Shader "Huishan/Ivory Paper"
{
    Properties
    {
        _Color ("Uncoated ivory", Color) = (0.982,0.957,0.887,1)
        _Fibre ("Paper grain", Range(0,.18)) = .085
        [HideInInspector] _Glossiness ("Mist smoothness", Range(0,1)) = .04
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Cull Off
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            half4 _Color;
            half _Fibre, _GardenLook;
            struct PaperVertex
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                half4 tint : COLOR;
            };
            struct Varying
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float2 sheet : TEXCOORD1;
                half3 tint : COLOR;
            };
            Varying vert(PaperVertex v)
            {
                Varying o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.tint = v.tint.rgb;
                o.normal = UnityObjectToWorldNormal(v.normal);
                // The folds have no UVs. Project along the local face's strongest axis
                // so the grain follows each sheet when the wings and legs turn.
                float3 a = abs(v.normal);
                o.sheet = a.z >= max(a.x,a.y) ? v.vertex.xy : (a.x > a.y ? v.vertex.zy : v.vertex.xz);
                return o;
            }
            float hash(float2 p)
            {
                float3 v = frac(p.xyx * float3(.1031,.11369,.13787));
                v += dot(v, v.yzx + 19.19);
                return frac((v.x + v.y) * v.z);
            }
            float fibre(float2 p)
            {
                float2 a = floor(p), s = frac(p);
                s = s*s*(3-2*s);
                float g = lerp(lerp(hash(a),hash(a+float2(1,0)),s.x),
                               lerp(hash(a+float2(0,1)),hash(a+1),s.x),s.y);
                // Fade subpixel fibres at garden scale to avoid crawling on the stairs.
                float2 footprint = fwidth(p);
                return (g-.5) * (1-smoothstep(.55,1.65,max(footprint.x,footprint.y)));
            }
            half4 frag(Varying i, float side : VFACE) : SV_Target
            {
                half3 n = normalize(i.normal) * (side < 0 ? -1 : 1);
                half diffuse = dot(n, _WorldSpaceLightPos0.xyz);
                half sky = n.y * .5h + .5h;
                half fold = saturate(.408h + .51h*diffuse + .29h*sky);
                half night = 1-step(.5,abs(_GardenLook-2));
                half3 indirect = lerp(half3(.35,.329,.31),half3(.287,.308,.386),night);
                half3 light = lerp(half3(1,1,1),saturate(_LightColor0.rgb),.19h);
                half3 tone = lerp(indirect,light,fold);
                tone *= half3(1,1.008,1.035);
                // Matte fibre and a slight diffuse lift on thin, backlit edges.
                half edge = 1-saturate(abs(dot(n,UNITY_MATRIX_V[2].xyz)));
                tone += .068h * edge * edge;
                float2 q = i.sheet;
                float grain = fibre(q*880) + .65*fibre(float2(q.x+.41*q.y,q.y-.41*q.x)*float2(240,1560));
                grain += .38*fibre(q*218);
                return half4(_Color.rgb * i.tint * tone * (1 + _Fibre*grain), 1);
            }
            ENDCG
        }
        // The bridge halo, water and exit lights read the camera depth map.
        // Include both sides of the folds, even though the contact is a separate blob.
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            CGPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"
            struct DepthOut { V2F_SHADOW_CASTER; };
            DepthOut depthVert(appdata_base v)
            {
                DepthOut o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 depthFrag(DepthOut i) : SV_Target { SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    Fallback Off
}
