// 맞은 쪽 가장자리만 빛나는 비네트. KTJ 의 피격 비네트와 같은 4x4 디더를 써서 한 그림처럼 보인다.
Shader "Chamshipjo/UI/Hit Direction Glow"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Color ("Red", Color) = (1,0.03,0.07,1)
        _Grid ("Pixel grid", Vector) = (480,270,0,0)
        _Direction ("Direction (xy)", Vector) = (0,-1,0,0)
        _Strength ("Strength", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float4 _Grid, _Direction;
            float _Strength;
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Output vert(appdata_full v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }

            float bayer2(float2 p)
            {
                return 2*p.x + 3*p.y - 4*p.x*p.y;
            }

            fixed4 frag(Output i) : SV_Target
            {
                float2 cell = floor(i.uv * _Grid.xy);
                float2 p = (cell + .5) / _Grid.xy * 2 - 1;
                float radius = sqrt(sqrt(dot(p*p, p*p)));
                // 맞은 쪽으로 갈수록 1
                float side = smoothstep(.3, .9, dot(p, _Direction.xy) / max(length(p), .001));
                float threshold = (4*bayer2(fmod(cell, 2)) + bayer2(fmod(floor(cell*.5), 2)) + .5)/16;

                // 세기가 줄면 반투명해지지 않고 안쪽부터 도트가 성겨진다.
                float glow = smoothstep(lerp(.75, .3, _Strength), lerp(1.1, .8, _Strength), radius) * side * saturate(_Strength * 1.6);
                clip(glow - threshold);
                return fixed4(_Color.rgb, 1);
            }
            ENDCG
        }
    }
}
