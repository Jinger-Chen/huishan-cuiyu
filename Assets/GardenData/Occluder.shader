Shader "Garden/Occluder"
{
 SubShader
 {
  Tags { "Queue"="Geometry-25" "RenderType"="Opaque" }
  Pass
  {
   ColorMask 0
   ZWrite On
   Cull Back
  }
 }
}
