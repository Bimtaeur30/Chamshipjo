Shader "CHG/PixelStarTransition"
{
    // 씬 전환의 별 구멍을 도트 그래픽처럼 그린다. StarTransitionMotion의 Shape Shader에 넣어 쓴다.
    // 별의 크기, 회전, 휘어짐은 TransitionsPlus의 Shape.shader와 똑같이 계산하고, 칸마다 한 가지 색으로 칠한다.
    Properties
    {
        [HideInInspector] _MainTex ("Texture", 2D) = "white" {}

        _PixelRows ("세로로 나눈 픽셀 수. 180이면 1080p에서 한 칸이 6픽셀이다.", Float) = 180

        // StarTransitionMotion이 넣는 값
        [HideInInspector] _T ("Progress", Range(0, 1)) = 0
        [HideInInspector] _MaskTex ("Star", 2D) = "white" {}
        [HideInInspector] _Color ("Color", Color) = (0, 0, 0, 1)
        [HideInInspector] _Rotation ("Rotation", Float) = 0
        [HideInInspector] _Distortion ("Distortion", Float) = 0
        [HideInInspector] _Center ("Center", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Splits ("Splits", Float) = 1

        // 공용 계산이 쓰는 값
        [HideInInspector] _AspectRatio ("Aspect Ratio", Float) = 1
        [HideInInspector] _RotationMultiplier ("Rotation Multiplier", Float) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Assets/TransitionsPlus/Runtime/Resources/Shaders/TransitionsCommon.cginc"

            float _PixelRows;

            // 화면 한가운데를 기준으로 칸을 나누고, 그 칸의 중심 위치를 돌려준다.
            float2 SnapToPixel(float2 uv)
            {
                // 칸 크기가 들쭉날쭉하지 않도록 화면 픽셀의 정수배로 맞춘다.
                float size = max(1.0, round(_ScreenParams.y / _PixelRows));
                float2 middle = floor(_ScreenParams.xy * 0.5);
                float2 cell = floor((uv * _ScreenParams.xy - middle) / size) + 0.5;
                return (cell * size + middle) / _ScreenParams.xy;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = SnapToPixel(i.uv) - _Center;

                float aspect = GetAspectRatio();
                uv.x = 0.5 + (uv.x - 0.5) * aspect;
                uv.y = 0.5 + (uv.y - 0.5) / aspect;
                RotateUV(uv);

                float2 multiplier = lerp(1, _MaskTex_TexelSize.xy, saturate(_T - 0.5) * 2.0);
                uv = saturate(0.5 + (uv - 0.5) * _T * 2.0 / multiplier);

                // 별 안쪽은 뚫리고 바깥쪽은 덮인다. 경계를 흐리지 않는다.
                bool covered = _T >= 1.0 || tex2D(_MaskTex, uv).a < 0.5;
                return fixed4(_Color.rgb, covered ? _Color.a : 0.0);
            }
            ENDCG
        }
    }
}
