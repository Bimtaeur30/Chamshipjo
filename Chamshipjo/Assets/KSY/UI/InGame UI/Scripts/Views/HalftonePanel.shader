Shader "KSY/UI/HalftonePanel"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Dots ("Dot distance", 2D) = "white" {}
        _Spacing ("Spacing", Float) = 24
        _Velocity ("Velocity", Vector) = (-9,-7,0,0)
        _Intensity ("Intensity", Float) = 0.45
        _HitTime ("Last hit", Float) = -1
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

            sampler2D _Dots;
            float _Spacing, _Intensity, _HitTime;
            float4 _Velocity;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings vert(float4 vertex : POSITION, half4 color : COLOR)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(vertex);
                float2 p = (vertex.xy - _Velocity.xy * _Time.y) / _Spacing;
                o.uv = float2(p.x + p.y, p.y - p.x) * 0.70710678;
                o.color = color;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float d = tex2D(_Dots, i.uv).a;
                float2 cell = floor(i.uv);
                float wave = sin(dot(cell, float2(0.31, 0.19)));
                float pulse = 1 - smoothstep(0, 0.28, _Time.y - _HitTime);
                float radius = (0.155 + 0.065 * wave) * (1 + 0.55 * pulse);
                float edge = max(fwidth(d) * 0.55, 0.005);
                float dots = 1 - smoothstep(radius - edge, radius + edge, d);
                return half4(i.color.rgb * (1 + dots * _Intensity), i.color.a);
            }
            ENDCG
        }
    }
}
