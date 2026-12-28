// 찢어진 종이 (카툰). _TearTex 의 R = 찢긴 선까지의 거리(0~1, _Range 배), G = 찢긴 시각.
// 바깥으로: 진한 외곽선 → 뜯긴 흰 종이 → 외곽선 → 책상(빛 쪽 가장자리에 그늘 한 단) → 납작한 그림자.
// 그라데이션 없이 단색만 쓴다.
Shader "Chamshipjo/Paper Tear"
{
    Properties
    {
        [HideInInspector] _TearTex ("Tear Field", 2D) = "white" {}
        _PixelsPerUnit ("Pixels Per Unit (0 = smooth)", Float) = 18
        _DeskColor ("Desk", Color) = (0.45,0.28,0.15,1)
        _DeskDark ("Desk Shade", Color) = (0.24,0.13,0.08,1)
        _PaperColor ("Torn Paper", Color) = (1,0.97,0.88,1)
        _PaperShade ("Paper Shade", Color) = (0.86,0.76,0.6,1)
        _Outline ("Outline", Color) = (0.19,0.1,0.07,1)
        _OutlineWidth ("Outline Width (units)", Float) = 0.065
        _GapWidth ("Gap Half Width", Float) = 0.14
        _Fiber ("Paper Rim Width", Float) = 0.12
        _Flap ("Flap Size", Float) = 0.2
        _Shadow ("Shadow Width", Float) = 0.11
        _Jag ("Jaggedness", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_TearTex);
            SAMPLER(sampler_TearTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _TearTex_TexelSize;
                half4 _DeskColor, _DeskDark, _PaperColor, _PaperShade, _Outline;
                float _OutlineWidth, _GapWidth, _Fiber, _Flap, _Shadow, _Jag;
                float _Range, _Now, _Widen, _PixelsPerUnit;
                float4 _Area;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.uv = v.uv;
                o.world = world.xy;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            // 삼각파에 가까운 뾰족한 이빨
            float Teeth(float2 p) { return 1 - abs(Noise(p) * 2 - 1); }

            float Distance(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_TearTex, sampler_TearTex, uv, 0).r * _Range; }

            half4 Frag(Varyings i) : SV_Target
            {
                // 월드 좌표를 픽셀 격자에 맞춰 끊는다. 도트가 종이에 붙어 있어서 원근에도 같이 기울어진다.
                if (_PixelsPerUnit > 0)
                {
                    i.world = (floor(i.world * _PixelsPerUnit) + 0.5) / _PixelsPerUnit;
                    i.uv = (i.world - _Area.xy) / _Area.zw;
                }
                float4 field = SAMPLE_TEXTURE2D_LOD(_TearTex, sampler_TearTex, i.uv, 0);
                float d = field.r * _Range;
                if (d > _Range * 0.97) discard;

                float2 p = i.world;
                // 찢는 순간 "쩍" 하고 벌어졌다가 살짝 되돌아온다.
                float age = max(0, _Now - field.g);
                float open = saturate(age / 0.14) + 0.35 * sin(saturate(age / 0.32) * 3.14159);
                if (open <= 0.02) discard;

                // 카툰은 큼직한 톱니로. 잔무늬는 넣지 않는다.
                float wobble = (Noise(p * 2.6) - 0.5) * 0.12;
                float teeth = (Teeth(p * 4.2) - 0.55) * 0.13 + (Teeth(p * 8.0 + 31.0) - 0.55) * 0.04;
                float dj = d + (wobble + teeth) * _Jag;

                float line0 = _OutlineWidth;
                float gap = _GapWidth * open * _Widen * (0.65 + 0.7 * Noise(p * 1.4 + 3.0));
                float flapOn = step(0.62, Noise(p * 1.9 + 17.0));
                float rim = gap + _Fiber * open + flapOn * _Flap * open * Teeth(p * 3.5 + 5.0);

                // 선에서 바깥을 향하는 방향. 빛은 왼쪽 위에서 온다.
                float2 t = _TearTex_TexelSize.xy * 2;
                float2 grad = float2(Distance(i.uv + float2(t.x, 0)) - Distance(i.uv - float2(t.x, 0)),
                                     Distance(i.uv + float2(0, t.y)) - Distance(i.uv - float2(0, t.y)));
                float facing = dot(grad / max(length(grad), 1e-4), normalize(float2(-0.6, 0.8)));

                if (dj < gap)
                {
                    if (dj > gap - line0) return _Outline;
                    // 빛 쪽 가장자리 아래에 그늘 한 단
                    bool shade = dj > gap - line0 - 0.14 && facing > -0.1;
                    // 책상 나뭇결: 드문 짧은 줄
                    bool grain = Noise(float2(p.x * 1.6, p.y * 11.0)) > 0.72;
                    return shade || grain ? _DeskDark : _DeskColor;
                }

                if (dj < rim)
                {
                    // 빛을 등진 쪽과 접힌 조각의 끝은 한 단 어둡게
                    bool dark = facing < -0.25 || (flapOn > 0 && dj > gap + (rim - gap) * 0.55);
                    return dark ? _PaperShade : _PaperColor;
                }

                if (dj < rim + line0) return _Outline;

                // 빛 반대쪽에만 납작한 그림자
                if (dj < rim + line0 + _Shadow && facing < 0.15) return half4(_Outline.rgb, 0.28);

                discard;
                return 0;
            }
            ENDHLSL
        }
    }
}
