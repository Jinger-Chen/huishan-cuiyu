Shader "Huishan/Paper Wanderer"
{
    Properties
    {
        _Opacity ("Paper opacity", Range(.20,.95)) = .72
        _InnerLight ("Light inside the paper", Range(0,2)) = .68
        [HDR] _LightColor ("Transmitted light", Color) = (.65,1,.97,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        half _Opacity, _InnerLight, _GardenLook;
        half4 _LightColor;

        struct vertex
        {
            float4 position : POSITION;
            float3 normal : NORMAL;
            half4 tint : COLOR;
            float2 part : TEXCOORD0;
        };
        struct pixel
        {
            float4 position : SV_POSITION;
            float3 local : TEXCOORD0;
            half3 normal : TEXCOORD1;
            half3 paper : COLOR;
            float id : TEXCOORD2;
        };
        pixel Vert(vertex v)
        {
            pixel o;
            o.position = UnityObjectToClipPos(v.position);
            o.local = v.position.xyz;
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.paper = v.tint.rgb;
            o.id = v.part.x;
            return o;
        }
        half4 Depth(pixel i) : SV_Target { return 0; }

        // Project the view ray through a soft ellipsoid inside the paper.
        // The brightest point stays inside the robe as the camera turns.
        float transmission(float3 p, float3 ray, float3 center, float3 span)
        {
            float3 d = (p-center)/span;
            float3 v = normalize(ray/span);
            float3 radial = d - v*dot(d,v);
            return exp2(-1.8*dot(radial,radial));
        }

        half4 Paper(pixel i) : SV_Target
        {
            float3 V = normalize(UNITY_MATRIX_V[2].xyz);
            float3 ray = normalize(mul((float3x3)unity_WorldToObject,V));
            half3 n = normalize(i.normal);
            half key = saturate(dot(n,normalize(half3(-.47,.74,-.50)))*.50+.50);
            half facet = .31 + .80*key;
            half edge = 1.0 - saturate(abs(dot(n,V)));
            half robe = 1 - step(.5,abs(i.id-4));
            half ribbon = step(4.5,i.id);
            half hat = 1-step(.5,i.id);
            half face = saturate(1-robe-ribbon-hat);
            half alpha = saturate(_Opacity + .13*edge + .14*hat + .16*face - .06*ribbon);
            half3 fibre = i.paper * half3(.24,.81,.85);
            half3 surface = fibre * facet * (1.0 - .18*face);
            // Pale paving transmits more light than the night sky. Keep enough
            // headroom on jade and sunlit backgrounds to resolve the creases.
            half night = 1-step(.5,abs(_GardenLook-2));
            half day = step(2.5,_GardenLook);
            half core = transmission(i.local,ray,float3(0,.83,0),float3(.191,.358,.191));
            half lower = transmission(i.local,ray,float3(0,.27,0),float3(.351,.40,.351));
            half crown = transmission(i.local,ray,float3(0,1.665,0),float3(.158,.178,.158));
            half radiance = robe*(.070 + (.44 + .105*night - .072*day)*core + .084*lower)
                          + hat*(.082 + .092*crown) + face*(.042+.064*crown) + .095*ribbon;
            half rim = pow(saturate(edge), 1.65h);
            // A broad blue-green glow separates the folded paper from pale stone.
            half3 sky = _LightColor.rgb * half3(.26,1,1.10);
            half3 glow = sky * _InnerLight * (.64 + radiance*.54 + rim*.28 + .22*night)
                       * (.37+.63*facet);
            glow += _InnerLight * half3(.76,1,1) * (robe*.42*lower + hat*.09*crown);
            return half4(surface * alpha + glow, alpha);
        }
        ENDCG

        // Blend the nearest sheet once, regardless of overlapping back faces
        // or the order of the folded collar, hat, ribbon and robe triangles.
        Pass
        {
            Name "Front sheet"
            ZWrite On
            ColorMask 0
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma target 3.0
            ENDCG
        }
        Pass
        {
            Name "Illuminated paper"
            ZWrite Off
            ZTest Equal
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Paper
            #pragma target 3.0
            ENDCG
        }
    }
    Fallback Off
}
