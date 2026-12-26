Shader "Huishan/Route Light"
{
    Properties
    {
        _Tint ("Tint", Color) = (1,1,1,1)
        _Base ("Steady light", Float) = .2
        _Travel ("Pulse position", Float) = -2
        _Pulse ("Pulse strength", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+25" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Tint;
            float _Base, _Travel, _Pulse;
            Output vert(Input i)
            {
                Output o;
                o.position = UnityObjectToClipPos(i.vertex);
                o.uv = i.uv;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float edge = 1 - smoothstep(.26, .5, abs(i.uv.y - .5));
                float head = _Pulse * (1 - smoothstep(.02, .22, abs(i.uv.x - _Travel)));
                return float4(lerp(_Tint.rgb, float3(1, 1, .94), head * .6),
                    edge * saturate(_Base + head) * _Tint.a);
            }
            ENDCG
        }
    }
}
