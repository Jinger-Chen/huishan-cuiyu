Shader "Huishan/Distant Islands"
{
    Properties
    {
        _Atmosphere ("Atmospheric veil", Range(0,1)) = .5
    }
    SubShader
    {
        Tags { "Queue"="Geometry-50" "RenderType"="Transparent" }
        Cull Off
        Pass
        {
            ZWrite On
            ColorMask 0
        }
        Pass
        {
            ZWrite Off
            ZTest Equal
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Atmosphere, _GardenLook;

            struct Vertex
            {
                float4 position : POSITION;
                fixed4 color : COLOR;
            };

            struct Varying
            {
                float4 position : SV_POSITION;
                fixed4 color : COLOR;
            };

            Varying vert(Vertex vertex)
            {
                Varying o;
                o.position = UnityObjectToClipPos(vertex.position);
                o.color = vertex.color;
                return o;
            }

            fixed4 frag(Varying i) : SV_Target
            {
                if (_GardenLook >= 3.5)
                {
                    fixed relief = saturate(i.color.g * 2.75);
                    fixed3 amberGreen = lerp(fixed3(.104,.295,.313), fixed3(.285,.445,.40), relief);
                    return fixed4(amberGreen, _Atmosphere * .63);
                }
                return fixed4(i.color.rgb, _Atmosphere);
            }
            ENDCG
        }
    }
}
