Shader "KTJ/Title Icon Scroll"
{
    Properties
    {
        [PerRendererData] _MainTex ("Icon", 2D) = "white" {}
        _Speed ("Speed (X, Y)", Vector) = (15, 10, 0, 0)
        _Spacing ("Spacing", Range(48, 240)) = 128
        _Size ("Icon Size", Range(8, 96)) = 32
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize, _Speed;
            float _Spacing, _Size;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 tile : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                // Match the 1280 x 720 Expand canvas at any aspect ratio.
                float scale = min(_ScreenParams.x / 1280, _ScreenParams.y / 720);
                float2 canvasPos = (v.texcoord.xy - 0.5) * _ScreenParams.xy / scale;
                o.tile = (canvasPos - _Time.y * _Speed.xy) / _Spacing;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 tile = i.tile;
                tile.x += floor(tile.y) * 0.5;
                float2 aspect = _MainTex_TexelSize.zw / max(_MainTex_TexelSize.z, _MainTex_TexelSize.w);
                float2 uv = (frac(tile) - 0.5) * _Spacing / (min(_Size, _Spacing) * aspect) + 0.5;
                clip(0.5 - abs(uv - 0.5));
                return tex2D(_MainTex, uv) * i.color;
            }
            ENDCG
        }
    }
}
