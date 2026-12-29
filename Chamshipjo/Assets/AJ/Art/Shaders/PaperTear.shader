// 찢어진 종이. _TearTex 의 R = 찢긴 선까지의 거리(0~1, _Range 배), G = 찢긴 시각, B = 덧댄 종이에 덮임.
// 틈(책상) → 뜯긴 흰 종이 결과 말린 조각 → 들뜬 그림자 순으로 바깥으로 그린다.
Shader "Chamshipjo/Paper Tear"
{
    Properties
    {
        [HideInInspector] _TearTex ("Tear Field", 2D) = "white" {}
        _DeskColor ("Desk", Color) = (0.34,0.21,0.12,1)
        _DeskDark ("Desk Shade", Color) = (0.13,0.07,0.04,1)
        _PaperColor ("Torn Fiber", Color) = (1,0.98,0.93,1)
        _PaperShade ("Fiber Shade", Color) = (0.72,0.68,0.62,1)
        _Graphite ("Graphite", Color) = (0.16,0.16,0.18,1)
        _PixelsPerUnit ("Pixels Per Unit (0 = smooth)", Float) = 18
        _GapWidth ("Gap Half Width", Float) = 0.135
        _Fiber ("Fiber Width", Float) = 0.085
        _Flap ("Flap Size", Float) = 0.26
        _Shadow ("Shadow Width", Float) = 0.17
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
                half4 _DeskColor, _DeskDark, _PaperColor, _PaperShade, _Graphite;
                float _GapWidth, _Fiber, _Flap, _Shadow, _Jag;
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
                if (d > _Range * 0.97 || field.b > 0.5) discard;   // b = 덧댄 종이에 덮인 곳

                float2 p = i.world;
                // 찢는 순간 "쩍" 하고 벌어졌다가 살짝 되돌아온다.
                float age = max(0, _Now - field.g);
                float open = saturate(age / 0.14) + 0.35 * sin(saturate(age / 0.32) * 3.14159);

                float n1 = Noise(p * 3.1), n2 = Noise(p * 10.0), n3 = Noise(p * 31.0);
                // 높은 주파수를 크게 흔들면 가장자리가 끊어져 부식처럼 보이므로 작게 둔다.
                float jag = ((n1 - 0.5) * 0.17 + (n2 - 0.5) * 0.04 + (n3 - 0.5) * 0.012) * _Jag;
                // 틈 양쪽이 서로 다른 모양으로 뜯기도록 뾰족한 이빨을 더한다.
                float teeth = (Teeth(p * 5.0) - 0.55) * 0.085 + (Teeth(p * 13.0) - 0.55) * 0.026;
                float dj = d + (jag + teeth * _Jag);

                float gap = _GapWidth * open * _Widen * (0.5 + Noise(p * 1.7 + 3.0));
                // 뜯겨 말린 조각: 이빨 모양으로 튀어나온다.
                float flapMask = smoothstep(0.52, 0.8, Noise(p * 2.4 + 17.0)) * (0.6 + 0.4 * Teeth(p * 4.0 + 5.0));
                float flap = flapMask * _Flap * saturate(open);
                float fiber = gap + _Fiber * (0.45 + 1.1 * n2) * saturate(open) + flap;
                float shadowEdge = fiber + _Shadow * (0.6 + flapMask);

                // 선에서 바깥을 향하는 방향. 빛은 왼쪽 위에서 온다.
                float2 t = _TearTex_TexelSize.xy * 1.5;
                float2 grad = float2(Distance(i.uv + float2(t.x, 0)) - Distance(i.uv - float2(t.x, 0)),
                                     Distance(i.uv + float2(0, t.y)) - Distance(i.uv - float2(0, t.y)));
                float2 outward = grad / max(length(grad), 1e-4);
                float facing = dot(outward, normalize(float2(-0.6, 0.8)));

                if (dj < gap)
                {
                    float grain = Noise(float2(p.x * 2.0, p.y * 26.0)) * 0.6 + Noise(p * 8.0) * 0.4;
                    half3 desk = lerp(_DeskColor.rgb * 0.75, _DeskColor.rgb * 1.25, grain);
                    // 종이 두께 때문에 빛 쪽 가장자리 아래에 그늘이 진다.
                    float rim = 1 - saturate((gap - dj) / 0.11);
                    desk = lerp(desk, _DeskDark.rgb, rim * saturate(0.45 + facing));
                    // 연필이 지나간 흑연 가루
                    float smear = step(0.62, n3) * saturate(1 - d / max(gap, 0.01));
                    desk = lerp(desk, _Graphite.rgb, smear * 0.7);
                    return half4(desk, 1);
                }

                if (dj < fiber)
                {
                    float across = saturate((dj - gap) / max(fiber - gap, 1e-4));
                    // 결: 찢긴 방향에 수직으로 뻗은 가는 섬유
                    float2 along = float2(-outward.y, outward.x);
                    float strand = Noise(float2(dot(p, along) * 38.0, dot(p, outward) * 7.0));
                    half3 paper = lerp(_PaperColor.rgb, _PaperShade.rgb, saturate(-facing * 0.7 + 0.25));
                    paper *= 0.86 + 0.24 * strand;
                    // 말려 올라간 조각은 끝으로 갈수록 뒷면이 보이며 어두워진다.
                    paper = lerp(paper, _PaperShade.rgb * 0.85, flapMask * smoothstep(0.35, 0.95, across));
                    paper = lerp(paper, _Graphite.rgb, (1 - smoothstep(0.0, 0.22, across)) * 0.65);
                    // 흰 시험지 위에서도 보이게 바깥에 얇은 선
                    float edge = smoothstep(0.8, 1.0, across);
                    paper = lerp(paper, half3(0.24, 0.2, 0.17), edge);
                    // 말린 조각이 접힌 금
                    float fold = flapMask * (1 - smoothstep(0.0, 0.07, abs(across - 0.45)));
                    paper = lerp(paper, half3(0.45, 0.41, 0.36), fold * 0.8);
                    return half4(paper, 1);
                }

                float alpha = 0;
                if (dj < shadowEdge)
                    alpha = (1 - (dj - fiber) / max(shadowEdge - fiber, 1e-4)) * saturate(0.55 - facing * 0.4) * saturate(open);

                // 찢기며 주위 종이가 구겨진 음영 (밝은 면과 어두운 면)
                float near = (1 - saturate((dj - fiber) / 0.32)) * saturate(open);
                float crease = Noise(float2(dot(p, float2(3.1, 1.7)), dot(p, float2(-1.2, 2.3))) + Noise(p * 1.9) * 2.0);
                alpha = max(alpha, smoothstep(0.55, 0.6, crease) * near * 0.13);

                // 그림자도 계단으로 끊어 도트 그림처럼
                if (_PixelsPerUnit > 0) alpha = floor(alpha * 4 + 0.5) / 4;
                return half4(0.12, 0.1, 0.09, alpha);
            }
            ENDHLSL
        }
    }
}
