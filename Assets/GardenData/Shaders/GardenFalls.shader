Shader "Huishan/Falls"
{
    Properties
    {
        _Opacity ("Water translucency", Range(0,1)) = .34
        _FlowSpeed ("Flow speed", Range(0,4)) = 1
        _FallFront ("Spring advance", Float) = 1
        _StreamLength ("Eye to pool", Float) = 6.24
        _LipDistance ("Eye to crest", Float) = 1.62
    }
    SubShader
    {
        Tags { "Queue"="Transparent+8" "RenderType"="Transparent" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Opacity, _FlowSpeed, _GardenLook, _FallFront;
            float _StreamLength, _LipDistance;
            sampler2D _GardenOpaque;
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float4 screen : TEXCOORD0;
                float2 stream : TEXCOORD1;
            };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.clip = UnityObjectToClipPos(input.vertex);
                o.screen = ComputeScreenPos(o.clip);
                o.stream = input.texcoord.xy;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float u = i.stream.x, d = i.stream.y;
                float down = max(0,d-_LipDistance);
                float travel = min(d,_LipDistance) + 2*(sqrt(1+down)-1);
                float along = travel*7.4-_Time.y*_FlowSpeed*5.5;
                float shelf = 1-smoothstep(_LipDistance-.12,_LipDistance+.28,d);
                float lanes = sin(u*85 + .41*sin(along+u*7));
                float light = .5+.5*sin(along+sin(u*27)*2);
                half edge = smoothstep(0,.105,min(u,1-u));
                half ribs = smoothstep(.40,.98,lanes)*(.25+.75*light);
                half foot = smoothstep(_StreamLength-.34,_StreamLength,d);
                bool blue = _GardenLook > 1.5 && _GardenLook < 2.5;
                half3 jade = blue ? half3(.021,.28,.58) : half3(.022,.36,.34);
                half3 silk = blue ? half3(.26,.95,1.26) : half3(.54,.96,.87);
                float2 screen = i.screen.xy/i.screen.w;
                half3 behind = tex2D(_GardenOpaque,saturate(screen + float2(lanes,light-.5)*.0017)).rgb;
                // A shallow jade bed masks the bright grass under the outlet. Keep
                // the falling section translucent, with no colour step at the bend.
                float bed = smoothstep(.09,.60,d)*(1-smoothstep(_LipDistance+.04,_LipDistance+.64,d));
                float middle = 1-abs(2*u-1);
                half3 channel = jade * (.63+.25*middle+.05*lanes);
                half3 tint = lerp(lerp(behind,jade,.68+.22*shelf),channel,bed);
                tint = lerp(tint,silk,.19*ribs+.24*foot+.06*light);
                // The front shares its distance coordinate with the white strands.
                float tip = _FallFront*(_StreamLength+.46)-.15;
                float fill = smoothstep(-.06,.19,tip-d);
                float opacity = lerp(_Opacity*(1.02+.98*shelf+.18*light+.25*ribs),.94,bed);
                return half4(tint,saturate(opacity)*smoothstep(0,.13,d)*edge*fill);
            }
            ENDCG
        }
    }
}
