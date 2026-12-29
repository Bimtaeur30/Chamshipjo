Shader "UI/WishPixel"
{
    Properties
    {
        [PerRendererData] _MainTex ("Pixel Layer", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Alpha Clip", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half4 _Color;
            float4 _ClipRect;

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 canvas : TEXCOORD1;
                half4 tint : COLOR;
            };

            Interpolators vert(appdata_full v)
            {
                Interpolators o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.canvas = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.tint = v.color * _Color;
                return o;
            }

            half4 readDot(float2 uv)
            {
                half4 sampleColor = tex2D(_MainTex, uv);
                sampleColor.rgb *= sampleColor.a;
                return sampleColor;
            }

            half4 frag(Interpolators i) : SV_Target
            {
                // Keep point-filtered texels solid. Only a display pixel crossing
                // a texel boundary gets a coverage-weighted mix of its neighbours.
                float2 p = i.uv * _MainTex_TexelSize.zw;
                float2 boundary = floor(p + 0.5);
                float2 footprint = max(fwidth(p), 0.00001);
                float2 weight = saturate(0.5 + (p - boundary) / footprint);
                float2 stepUV = _MainTex_TexelSize.xy;
                float2 uv = (boundary - 0.5) * stepUV;
                half4 a = lerp(readDot(uv), readDot(uv + float2(stepUV.x, 0)), weight.x);
                half4 b = lerp(readDot(uv + float2(0, stepUV.y)), readDot(uv + stepUV), weight.x);
                half4 c = lerp(a, b, weight.y);
                c.rgb *= i.tint.rgb;
                c *= i.tint.a;
                #ifdef UNITY_UI_CLIP_RECT
                c *= UnityGet2DClipping(i.canvas, _ClipRect);
                #endif
                #ifdef UNITY_UI_ALPHACLIP
                clip(c.a - 0.001);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
