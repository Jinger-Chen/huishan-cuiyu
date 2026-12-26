Shader "Hidden/Huishan/Rice Frost"
{
    Properties { _MainTex ("Garden", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _SoftScene;
        float4 _MainTex_TexelSize;
        half _Strength;

        half4 Soften(v2f_img i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * (.32 + .26 * _Strength);
            float2 e = float2(d.x,-d.y);
            // Equal weights preserve flat colors and brightness, including HDR.
            half3 color = tex2D(_MainTex,i.uv+d).rgb + tex2D(_MainTex,i.uv-d).rgb
                        + tex2D(_MainTex,i.uv+e).rgb + tex2D(_MainTex,i.uv-e).rgb;
            return half4(.25h * color,1);
        }

        half4 Frost(v2f_img i) : SV_Target
        {
            half4 scene = tex2D(_MainTex,i.uv);
            half3 soft = tex2D(_SoftScene,i.uv).rgb;
            return half4(lerp(scene.rgb, soft, _Strength), scene.a);
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Soften
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frost
            ENDCG
        }
    }
}
