Shader "Huishan/Ruyi Cloud"
{
    Properties { _Joined ("Aligned",Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Joined;
            struct Out { float4 pos:SV_POSITION; half3 color:COLOR; };
            Out vert(appdata_full v)
            {
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                half3 n=UnityObjectToWorldNormal(v.normal);
                half sky=saturate(.5h+.5h*n.y);
                half light=saturate(dot(n,normalize(half3(-.43,.72,-.49))));
                half3 ink=lerp(half3(.53,.68,.83),half3(.96,.98,1),sky);
                half3 stone=v.color.rgb*(.78h+.12h*sky+.18h*light);
                o.color=lerp(stone*ink,half3(.86,.97,1),_Joined*.115);
                return o;
            }
            fixed4 frag(Out i):SV_Target{return fixed4(i.color,1);}
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
