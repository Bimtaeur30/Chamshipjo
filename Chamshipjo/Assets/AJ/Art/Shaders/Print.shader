// 스프라이트 모양 그대로 종이가 파인 자국 (카툰). 진한 외곽선 + 그늘 벽 + 납작한 바닥 + 밝은 벽, 모두 단색.
// 팔은 _CutY 아래를 잘라 손만 남긴다.
Shader "Chamshipjo/Print"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Ink ("Shadow Color", Color) = (0.36,0.17,0.15,1)
        _Depth ("Depth (texels)", Float) = 42
        [Toggle] _Toon ("Cartoon (pencil dent)", Float) = 0
        _Floor ("Floor", Color) = (0.83,0.79,0.7,1)
        _Light ("Lit Wall", Color) = (1,0.98,0.92,1)
        _Outline ("Outline", Color) = (0.19,0.1,0.07,1)
        _Jag ("Jagged Edge (texels)", Float) = 20
        _Fade ("Fade", Range(0,1)) = 1
        _PixelsPerUnit ("Pixels Per Unit (0 = smooth)", Float) = 18
        _CutY ("Arm Cut (uv.y)", Range(0,1)) = 0.5

        [HideInInspector] _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _AlphaTex ("External Alpha", 2D) = "white" {}
        [HideInInspector] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags {"Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
                half4 _Ink, _Color, _Floor, _Light, _Outline;
                float _Fade, _CutY, _Depth, _Jag, _PixelsPerUnit, _Toon;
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

            // 종이가 뜯긴 것처럼 가장자리를 일그러뜨리는 이동량 (연필로 찢은 자국과 같은 느낌)
            float2 Warp(float2 world)
            {
                float2 broad = float2(Noise(world * 3.1), Noise(world * 3.1 + 19.0)) - 0.5;
                float2 spikes = float2(Teeth(world * 4.5), Teeth(world * 4.5 + 43.0)) - 0.55;
                float2 fine = float2(Noise(world * 17.0 + 7.0), Noise(world * 17.0 + 31.0)) - 0.5;
                return broad * 0.7 + spikes * 0.9 + fine * 0.12;
            }

            // 손 모양. 팔은 빼고 손목만 둥글게 마무리한다.
            // 오른쪽(엄지 쪽)은 그림 윤곽이 스스로 올라가므로 자르지 않는다.
            float Shape(float2 uv)
            {
                float dx = (uv.x - 0.41) / 0.17;
                float left = saturate(-dx), right = saturate(dx);
                float heel = _CutY - 0.1 + 0.085 * left * left * left + 0.015 * right * right;
                float wrist = _Toon < 0.5
                    ? smoothstep(_CutY - 0.07, _CutY + 0.09, uv.y)        // 손자국: 손목을 서서히
                    : smoothstep(heel - 0.004, heel + 0.004, uv.y);       // 카툰: 또렷하게
                return SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, uv, 0).a * wrist;
            }

            // 가장자리가 둥글게 꺼지도록 주변을 평균낸 높이
            float Height(float2 uv, float radius)
            {
                float2 r = _MainTex_TexelSize.xy * radius;
                float sum = Shape(uv) * 2;
                for (int k = 0; k < 12; k++)
                {
                    float angle = k * 0.523599;
                    float2 dir = float2(cos(angle), sin(angle));
                    float2 turned = float2(cos(angle + 0.26), sin(angle + 0.26));
                    sum += Shape(uv + dir * r) + Shape(uv + turned * r * 0.66) + Shape(uv + dir * r * 0.33);
                }
                return sum / 38;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                const float2 light = float2(-0.6, 0.8); // 빛은 왼쪽 위에서
                float2 texel = _MainTex_TexelSize.xy;
                // 월드 좌표를 픽셀 격자에 맞춰 끊고, 그만큼 uv 도 옮긴다 (돌려 찍은 자국·원근에도 맞게 미분으로).
                if (_PixelsPerUnit > 0)
                {
                    float2 snapped = (floor(i.world * _PixelsPerUnit) + 0.5) / _PixelsPerUnit;
                    float2 wx = ddx(i.world), wy = ddy(i.world), offset = snapped - i.world;
                    float det = wx.x * wy.y - wx.y * wy.x;
                    float2 screen = float2(offset.x * wy.y - offset.y * wy.x, offset.y * wx.x - offset.x * wx.y) / det;
                    i.uv += ddx(i.uv) * screen.x + ddy(i.uv) * screen.y;
                    i.world = snapped;
                }
                i.uv += Warp(i.world) * _MainTex_TexelSize.xy * _Jag;

                if (_Toon < 0.5)
                {
                    float inside = Height(i.uv, _Depth * 0.35);
                    float soft = Height(i.uv, _Depth);

                    // 빛 쪽 벽이 바닥에 드리우는 그림자
                    float cast = inside * saturate(1 - Height(i.uv + light * texel * _Depth * 1.5, _Depth * 0.8));

                    // 기울기: 빛 반대쪽 안벽은 밝고, 빛 쪽 안벽은 어둡다.
                    float2 stride = texel * _Depth * 0.7;
                    float2 grad = float2(Height(i.uv + float2(stride.x, 0), _Depth * 0.6) - Height(i.uv - float2(stride.x, 0), _Depth * 0.6),
                                         Height(i.uv + float2(0, stride.y), _Depth * 0.6) - Height(i.uv - float2(0, stride.y), _Depth * 0.6));
                    float slope = dot(grad, light);
                    float grain = 0.9 + 0.2 * Noise(i.world * 14.0);

                    float shadow = cast * 0.5 + saturate(-slope) * 0.42   // 안벽 그늘
                                 + inside * 0.24                             // 눌려 들어간 바닥
                                 + saturate(soft - inside) * 0.18;           // 바깥으로 말려든 종이
                    float shine = saturate(slope) * inside * 1.6 + saturate(slope) * (soft - inside) * 0.8;

                    // 눌린 둘레에서 뻗는 구김
                    float ring = saturate(soft * 3) * (1 - inside);
                    float crease = Noise(float2(dot(i.world, float2(5.0, 2.3)), dot(i.world, float2(-1.6, 3.4))) + Noise(i.world * 2.2) * 2.5);
                    shadow += smoothstep(0.56, 0.63, crease) * ring * 0.22;

                    // 뜯긴 경계: 가는 어두운 금과 그 바깥의 들뜬 흰 결
                    float sharp = Shape(i.uv);
                    float near = Height(i.uv, 9.0);
                    float cut = saturate(1 - abs(near - 0.5) * 3.2);
                    // 손목 쪽에는 금을 긋지 않는다.
                    float tipOnly = smoothstep(_CutY + 0.08, _CutY + 0.2, i.uv.y);
                    shadow += cut * (0.3 + 0.4 * Noise(i.world * 9.0)) * tipOnly;
                    float fiber = saturate(1 - abs(near - 0.24) * 6.0) * (1 - sharp) * step(0.42, Noise(i.world * 6.0 + 3.0)) * tipOnly;
                    shine += fiber;

                    // 끝에서 바깥으로 갈라지는 실금
                    float split = step(abs(Noise(i.world * 6.5 + 9.0) - 0.5), 0.03) * saturate(soft * 4) * (1 - sharp) * tipOnly;
                    shadow += split * 0.55;

                    shadow = saturate(shadow * grain);
                    shine = saturate(shine);
                    float alpha = saturate(shadow + shine * 0.9) * saturate(_Fade * 1.35);
                    half3 color = lerp(_Ink.rgb, half3(1, 0.99, 0.95), saturate(shine / max(shadow + shine, 1e-4)));
                    // 농도와 색을 몇 단계로 끊어 도트 그림처럼
                    if (_PixelsPerUnit > 0)
                    {
                        alpha = floor(alpha * 5 + 0.5) / 5;
                        color = floor(color * 8 + 0.5) / 8;
                    }
                    return half4(color, alpha);
                }

                float shape = Shape(i.uv);
                // 둘레를 읽어 외곽선과 벽의 방향을 정한다.
                float line0 = _Depth * 0.16;
                float outer = 0, inner = 1;
                for (int k = 0; k < 8; k++)
                {
                    float angle = k * 0.785398;
                    float a = Shape(i.uv + float2(cos(angle), sin(angle)) * texel * line0);
                    outer = max(outer, a);
                    inner = min(inner, a);
                }

                float alpha = saturate(_Fade * 1.6);
                if (shape <= 0.5)
                    return outer > 0.5 ? half4(_Outline.rgb, alpha) : half4(0, 0, 0, 0);
                if (inner <= 0.5) return half4(_Outline.rgb, alpha);

                // 빛은 왼쪽 위에서: 빛 쪽 가장자리 안은 그늘, 반대쪽 가장자리 안은 밝다.
                float2 toLight = float2(-0.6, 0.8) * texel * _Depth * 0.62;
                if (Shape(i.uv + toLight) <= 0.5) return half4(_Ink.rgb, alpha);
                if (Shape(i.uv - toLight * 0.6) <= 0.5) return half4(_Light.rgb, alpha);
                // 바닥은 옅게 비쳐서 글자를 완전히 가리지 않는다.
                return half4(_Floor.rgb, alpha * 0.55);
            }
            ENDHLSL
        }
    }
}
