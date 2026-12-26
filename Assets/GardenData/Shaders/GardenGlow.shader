Shader "Hidden/Huishan/SelectiveGlow"
{
    Properties { _MainTex ("Source", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _SelectiveHalo, _ArchitectureMask, _ArchitectureInnerHalo, _ArchitectureOuterHalo;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float4 _MainTex_TexelSize;
        float2 _BlurDirection;
        half _HaloAmount, _ArchitectureHaloAmount;

        struct MaskVertex
        {
            float4 vertex : SV_POSITION;
            float4 screen : TEXCOORD0;
            float distance : TEXCOORD1;
        };

        MaskVertex SilhouetteVertex(appdata_base v)
        {
            MaskVertex o;
            o.vertex = UnityObjectToClipPos(v.vertex);
            o.screen = ComputeScreenPos(o.vertex);
            o.distance = -UnityObjectToViewPos(v.vertex).z;
            return o;
        }

        half4 Silhouette(MaskVertex i) : SV_Target
        {
            float raw = SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture, UNITY_PROJ_COORD(i.screen));
            #if defined(UNITY_REVERSED_Z)
            float orthoDepth = lerp(_ProjectionParams.z, _ProjectionParams.y, raw);
            #else
            float orthoDepth = lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
            #endif
            float depth = lerp(LinearEyeDepth(raw), orthoDepth, unity_OrthoParams.w);
            clip(depth + .035 - i.distance);
            return 1;
        }

        half3 Extract(half3 hdr)
        {
            half peak = max(hdr.r,max(hdr.g,hdr.b));
            half excess = max(0, peak - 1.12h);
            return hdr * (min(excess,1.14h) / max(peak,.01h));
        }

        half4 Bright(v2f_img i) : SV_Target
        {
            float2 d = _MainTex_TexelSize.xy * 1.4;
            half3 a = Extract(tex2D(_MainTex, i.uv + d).rgb);
            half3 b = Extract(tex2D(_MainTex, i.uv - d).rgb);
            half3 c = Extract(tex2D(_MainTex, i.uv + d*float2(-1,1)).rgb);
            half3 e = Extract(tex2D(_MainTex, i.uv + d*float2(1,-1)).rgb);
            return half4((a+b+c+e)*.25h,1);
        }

        half4 Blur(v2f_img i) : SV_Target
        {
            float2 d = _BlurDirection;
            half3 mid = tex2D(_MainTex, i.uv).rgb * .227027h;
            mid += .316216h * (tex2D(_MainTex,i.uv+d*1.384615).rgb + tex2D(_MainTex,i.uv-d*1.384615).rgb);
            mid += .070270h * (tex2D(_MainTex,i.uv+d*3.230769).rgb + tex2D(_MainTex,i.uv-d*3.230769).rgb);
            return half4(mid,1);
        }

        half4 Composite(v2f_img i) : SV_Target
        {
            half4 world = tex2D(_MainTex, i.uv);
            world.rgb += tex2D(_SelectiveHalo, i.uv).rgb * _HaloAmount;
            if (_ArchitectureHaloAmount > 0)
            {
                float2 uv = i.uv;
                #if UNITY_UV_STARTS_AT_TOP
                if (_MainTex_TexelSize.y < 0) uv.y = 1 - uv.y;
                #endif
                half outside = 1 - tex2D(_ArchitectureMask, uv).r;
                half near = tex2D(_ArchitectureInnerHalo, uv).r;
                half far = tex2D(_ArchitectureOuterHalo, uv).r;
                half fringe = outside * _ArchitectureHaloAmount;
                // Cool near-white along the edge, then a broader teal falloff.
                world.rgb += fringe * (near * half3(.89,1.06,1.12) + far * half3(.23,.59,.68));
            }
            return world;
        }
        ENDCG
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Bright
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Blur
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment Composite
            ENDCG
        }
        Pass
        {
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex SilhouetteVertex
            #pragma fragment Silhouette
            ENDCG
        }
    }
}
