Shader "Exam/RingGauge"
{
    // 답 원의 테두리가 스킬 쿨타임처럼 12시부터 시계 방향으로 바뀌는 게이지. 확정되면 바깥으로 퍼지며 사라진다.
    // 정사각형 스프라이트에 쓰며, 크기 값은 모두 스프라이트 중심에서 변까지를 1로 본 비율이다.
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}

        _StartColor ("차오르기 시작할 때 색", Color) = (1, 0.816, 0.18, 1)
        _EndColor ("다 찼을 때 색", Color) = (0.941, 0.345, 0.11, 1)

        _Radius ("테두리 반지름", Range(0, 1)) = 0.569
        _Thickness ("테두리 두께", Range(0, 0.3)) = 0.07
        _Pixels ("가로로 나눈 픽셀 수. 48이면 번호 글자와 픽셀 크기가 같다.", Float) = 48
        _BurstSize ("확정될 때 퍼지는 크기", Range(0, 0.5)) = 0.35

        // RingGauge 컴포넌트가 넣는 값
        [HideInInspector] _Progress ("Progress", Range(0, 1)) = 0
        [HideInInspector] _Burst ("Burst", Range(0, 1)) = 0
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
                half4 _StartColor;
                half4 _EndColor;
                float _Radius;
                float _Thickness;
                float _Pixels;
                float _BurstSize;
                float _Progress;
                float _Burst;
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
                // 픽셀 폰트와 어울리도록 칸마다 한 가지 색으로 칠한다. 칸 하나의 중심이 원의 중심에 온다.
                float2 p = round((input.uv - 0.5) * _Pixels) * 2 / _Pixels;
                float r = length(p);
                float turn = frac(atan2(p.x, p.y) / TWO_PI); // 12시 = 0, 시계 방향으로 한 바퀴 = 1

                // 테두리. 확정되면 바깥으로 퍼지며 사라진다.
                float radius = _Radius * (1 + _BurstSize * _Burst);
                float ring = step(abs(r - radius), _Thickness * 0.5) * (1 - _Burst);

                // 시곗바늘이 지나간 만큼만 보인다.
                if (_Progress < 1) ring *= step(turn, _Progress);

                // 찰수록 테두리 전체의 색이 진해진다.
                return half4(lerp(_StartColor.rgb, _EndColor.rgb, _Progress), ring);
            }
            ENDHLSL
        }
    }
}
