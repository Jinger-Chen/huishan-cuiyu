Shader "Huishan/Wayfinding Dot"
{
    Properties
    {
        _Tint("Halo tint", Color) = (0.72, 0.94, 1.0, 1.0)
        _InkEdge ("Contrast on pale stone", Range(0,1)) = 0
        _Base("Idle intensity", Float) = 0.4
        _Pulse("Pulse intensity", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+40" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "UnityCG.cginc"

            float4 _Tint;
            float _Base, _Pulse, _InkEdge;

            struct Vertex
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Vertex Vert(appdata_img v)
            {
                Vertex o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 Frag(Vertex i) : SV_Target
            {
                float radius = length(i.uv * 2.0 - 1.0);
                float body = 1.0 - smoothstep(0.38, 0.52, radius);
                float halo = pow(saturate(1.0 - radius), 2.15);
                float light = sqrt(saturate(_Base + _Pulse * 0.90));
                float3 color = lerp(_Tint.rgb, float3(1.0, 1.0, 1.0), body);
                float opacity = saturate((body + halo * 0.72) * light);
                if (_InkEdge > 0.5)
                {
                    // Keep a thin ink rim even against the bright stone and roof.
                    float edge = smoothstep(0.49, 0.64, radius);
                    color = lerp(float3(1.0,1.0,1.0), float3(0.018,0.095,0.092),edge);
                    opacity = (1.0-smoothstep(.70,.88,radius)) * (1.0-.10*edge) * light;
                }
                return fixed4(color, opacity);
            }
            ENDCG
        }
    }
}
