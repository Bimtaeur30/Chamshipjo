Shader "Exam/RingGauge"
{
    // 바깥에서 흐리게 나타난 원이 답 원으로 조여들며 또렷해지는 조준원 게이지. 확정되면 그 자리에서 두꺼워지며 사라진다.
    // 정사각형 스프라이트에 쓰며, 크기 값은 모두 스프라이트 중심에서 변까지를 1로 본 비율이다.
    Properties
    {
        [HideInInspector] _MainTex ("Sprite", 2D) = "white" {}

        _RingColor ("색", Color) = (0.839, 0.251, 0.251, 1)
        _StartAlpha ("조여들기 시작할 때 진하기", Range(0, 1)) = 0.35

        _StartRadius ("조여들기 시작할 때 반지름. 키우면 아래 답 글자와 겹친다.", Range(0, 1)) = 0.917
        _Radius ("다 조여들었을 때 반지름 (답 원)", Range(0, 1)) = 0.6
        _Thickness ("두께", Range(0, 0.3)) = 0.0833
        _Pixels ("가로로 나눈 픽셀 수. 48이면 번호 글자와 픽셀 크기가 같다.", Float) = 48
        _BurstThickness ("확정될 때 두께", Range(0, 0.5)) = 0.1667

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
                half4 _RingColor;
                float _StartAlpha;
                float _StartRadius;
                float _Radius;
                float _Thickness;
                float _Pixels;
                float _BurstThickness;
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

                // 찰수록 답 원으로 조여들고, 확정되면 두꺼워진다.
                float radius = lerp(_StartRadius, _Radius, _Progress);
                float thickness = _Burst > 0 ? _BurstThickness : _Thickness;
                float ring = step(abs(r - radius), thickness * 0.5);

                // 찰수록 또렷해지고, 확정되면 사라진다.
                float alpha = lerp(_StartAlpha, 1, _Progress) * (1 - _Burst);
                return half4(_RingColor.rgb, ring * alpha);
            }
            ENDHLSL
        }
    }
}
