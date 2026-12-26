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
            float2 d = _MainTex_TexelSize.xy * (.34 + .37 * _Strength);
            float2 e = float2(d.x,-d.y);
            // Limit very bright reflections before averaging the water and sky.
            half3 color = saturate(tex2D(_MainTex,i.uv+d).rgb) + saturate(tex2D(_MainTex,i.uv-d).rgb)
                        + saturate(tex2D(_MainTex,i.uv+e).rgb) + saturate(tex2D(_MainTex,i.uv-e).rgb);
            return half4(.25h * color,1);
        }

        half4 Frost(v2f_img i) : SV_Target
        {
            half4 scene = tex2D(_MainTex,i.uv);
            half3 soft = tex2D(_SoftScene,i.uv).rgb;
            // A translucent blue-green wash and fixed, fine grain. Keeping the
            // grain in screen space avoids shimmer as the garden moves behind it.
            float3 p = frac(i.pos.xyx * float3(.1031,.1030,.0973));
            p += dot(p, p.yzx + 33.33);
            float grain = frac((p.x + p.y) * p.z) - .5;
            half2 offset = i.uv - .5h;
            half transmission = .138h + .086h * smoothstep(.01h,.23h,dot(offset,offset));
            half3 glass = half3(.023h,.063h,.075h) + soft * transmission + grain * .016h;
            return half4(lerp(scene.rgb, glass, _Strength), scene.a);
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
