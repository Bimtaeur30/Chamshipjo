Shader "KTJ/Pixel Exam Desk"
{
    Properties
    {
        [PerRendererData] _MainTex ("Desk", 2D) = "white" {}
        _Steps ("Shade Levels", Range(8, 48)) = 20
        _Grid ("Pixel columns and rows", Vector) = (216, 156, 0, 0)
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
            float _Steps;
            float4 _Grid;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            fixed4 frag(Varyings i) : SV_Target
            {
                float2 uv = (floor(i.uv * _Grid.xy) + .5) / _Grid.xy;
                float4 c = tex2D(_MainTex, uv);
                clip(c.a - 0.5);
                // Step brightness as a unit so the wood keeps its original hue.
                float value = max(max(c.r, c.g), c.b);
                float shade = round(value * _Steps) / _Steps;
                return float4(c.rgb * (shade / max(value, 0.001)), 1) * i.color;
            }
            ENDCG
        }
    }
}
