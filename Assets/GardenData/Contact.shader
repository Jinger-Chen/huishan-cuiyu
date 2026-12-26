Shader "Garden/Contact"
{
 Properties { _Visibility ("Contact visibility", Range(0,1)) = 1 }
 SubShader
 {
  Tags { "Queue"="Transparent" }
  Pass
  {
   ZWrite Off Cull Off
   Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   half _Visibility;
   struct Interpolators { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
   Interpolators vert(appdata_base v)
   {
    Interpolators o;
    o.position = UnityObjectToClipPos(v.vertex);
    o.uv = v.texcoord;
    return o;
   }
   fixed4 frag(Interpolators i) : SV_Target
   {
    float radius = length(i.uv * 2 - 1);
    return fixed4(.018, .026, .078, (1-smoothstep(.15, 1, radius))*.5*_Visibility);
   }
   ENDCG
  }
 }
}
