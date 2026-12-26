Shader "Huishan/Spring"
{
    Properties
    {
        _Vent ("Spring eye center (UV)", Vector) = (.5,.76,0,0)
        _Opacity ("Basin water opacity", Range(0,1)) = .42
        _WaterTint ("Dark jade water", Color) = (.038,.13,.11,1)
        _RippleTint ("Ripple tint", Color) = (.15,.26,.21,1)
        _FlowSpeed ("Ripple movement", Range(0,3)) = .72
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        ZTest LEqual
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _Opacity, _FlowSpeed, _GardenLook;
            float4 _Vent;
            half4 _WaterTint, _RippleTint;

            struct Varyings
            {
                float4 clip : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings output;
                output.clip = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord.xy;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float time = _Time.y * _FlowSpeed;
                // Quiet, translucent shallows beside the continuous central current.
                float s = 1-input.uv.y;
                float across = (input.uv.x-_Vent.x) / lerp(.37,1,smoothstep(.10,.82,s));
                float streak = .5+.5*sin(across*46 + .38*sin(s*9-time*3));
                float side = smoothstep(.01,.16,min(input.uv.x,1-input.uv.x));
                float seam = smoothstep(0,.33,input.uv.y) * (1-smoothstep(.88,1,input.uv.y));
                bool blue = _GardenLook > 1.5 && _GardenLook < 2.5;
                half3 shade = blue ? half3(.018,.26,.46) : half3(.027,.29,.27);
                half3 tint = lerp(_WaterTint.rgb,shade,.69) + .07*streak*_RippleTint.rgb;
                return half4(tint,_Opacity*.65*side*seam);
            }
            ENDCG
        }
    }
}
