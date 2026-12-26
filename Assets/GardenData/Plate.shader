Shader "Garden/Backdrop"
{
 Properties { _MainTex ("Blender render", 2D) = "white" {} }
 SubShader
 {
  Tags { "Queue"="Background" }
  Cull Off ZWrite Off ZTest Always
  Pass
  {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   struct Interpolators { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
   Interpolators vert(appdata_base v)
   {
    Interpolators o;
    o.position = UnityObjectToClipPos(v.vertex);
    o.uv = v.texcoord;
    return o;
   }
   fixed4 frag(Interpolators i) : SV_Target { return tex2D(_MainTex, i.uv); }
   ENDCG
  }
 }
}
