Shader "Exam/RingGauge"
{
    // 답 원의 테두리가 스킬 쿨타임처럼 12시부터 시계 방향으로 바뀌는 게이지. 안쪽은 확정될 때만 검게 마킹된다.
    // 정사각형 스프라이트에 쓰며, 크기 값은 모두 스프라이트 중심에서 변까지를 1로 본 비율이다.
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}

        _Color ("차오르는 색", Color) = (0.5, 0.5, 0.5, 1)
        _MarkColor ("확정된 마킹 색", Color) = (0.1, 0.1, 0.1, 1)

        _Radius ("테두리 반지름", Range(0, 1)) = 0.569
        _Thickness ("테두리 두께", Range(0, 0.3)) = 0.07
        _BurstSize ("확정될 때 퍼지는 크기", Range(0, 0.5)) = 0.35

        // RingGauge 컴포넌트가 넣는 값
        [HideInInspector] _Progress ("Progress", Range(0, 1)) = 0
        [HideInInspector] _Marked ("Marked", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _MarkColor;
                float _Radius;
                float _Thickness;
                float _BurstSize;
                float _Progress;
                float _Marked;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                float pixel = fwidth(p.x);
                float r = length(p);
                float turn = frac(atan2(p.x, p.y) / TWO_PI); // 12시 = 0, 시계 방향으로 한 바퀴 = 1

                // 테두리. 확정되면 바깥으로 퍼지며 사라진다.
                float band = abs(r - _Radius * (1 + _BurstSize * _Marked)) - _Thickness * 0.5;
                float ring = saturate(0.5 - band / pixel) * (1 - _Marked);

                // 시곗바늘이 지나간 만큼만 보인다. 양 끝은 중심을 향해 반듯하게 잘린다.
                if (_Progress < 1)
                    ring *= saturate(min(turn, _Progress - turn) * TWO_PI * r / pixel + 0.5);

                // 마킹. 확정된 순간 가운데에서 테두리까지 빠르게 칠해진다.
                float rest = 1 - _Marked;
                float markRadius = (_Radius + _Thickness * 0.5) * (1 - rest * rest * rest);
                float mark = _Marked > 0 ? saturate((markRadius - r) / pixel + 0.5) : 0;

                return mark >= ring ? half4(_MarkColor.rgb, mark) : half4(_Color.rgb, ring);
            }
            ENDHLSL
        }
    }
}
