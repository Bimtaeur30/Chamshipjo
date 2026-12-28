Shader "KTJ/QuestionGlyph"
{
    Properties
    {
        _MainTex ("SDF Atlas", 2D) = "white" {}
        _FaceColor ("Ink", Color) = (0.06,0.05,0.09,1)
        _GradientScale ("Gradient Scale", Float) = 10
        _TextureWidth ("Atlas Width", Float) = 2048
        _TextureHeight ("Atlas Height", Float) = 2048
        _WeightNormal ("Weight", Float) = 0
        _WeightBold ("Bold", Float) = 0.5
        _ScaleRatioA ("Scale", Float) = 1
        _OutlineWidth ("Mesh padding", Range(0,1)) = 0.95
        _FaceDilate ("Dilate", Range(-1,1)) = 0
        _OutlineSoftness ("Softness", Float) = 0
        _OutlineColor ("Inner", Color) = (1,1,1,1)
        _OuterColor ("Outer", Color) = (0,0,0,1)
        _InnerEdge ("White edge", Float) = 0.28
        _OuterEdge ("Black edge", Float) = 0.095
        [Toggle] _SquareEdges ("Square glyph outlines", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _FaceColor, _OutlineColor, _OuterColor;
            float _InnerEdge, _OuterEdge;
            float _SquareEdges, _GradientScale;
            float4 _MainTex_TexelSize;
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float alpha:TEXCOORD1; };
            Output vert(Input v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.pos);
                o.uv = v.uv;
                o.alpha = v.color.a;
                return o;
            }
            // Dilate the ink with square footprints instead of rounding the SDF corners.
            float boxInk(float2 uv, float radius, float ink)
            {
                float2 stepUV = radius * _MainTex_TexelSize.xy;
                [unroll] for (int y=-1; y<=1; ++y)
                [unroll] for (int x=-1; x<=1; ++x)
                    if (x != 0 || y != 0)
                        ink = max(ink, tex2D(_MainTex,uv + float2(x,y)*stepUV).a);
                return ink;
            }
            float4 frag(Output i) : SV_Target
            {
                float d = tex2D(_MainTex,i.uv).a;
                float aa = clamp(fwidth(d)*0.4,0.008,0.075);
                if (_SquareEdges > .5)
                {
                    // Sample cell centres to keep even the last texel of each corner square.
                    float2 uv = (floor(i.uv * _MainTex_TexelSize.zw * .5) * 2 + 1) * _MainTex_TexelSize.xy;
                    float face = tex2D(_MainTex, uv).a;
                    float white = boxInk(uv, .4 * _GradientScale, face);
                    float black = boxInk(uv, .7 * _GradientScale, white);
                    float3 layers = step(.48,float3(face,white,black));
                    float3 color = lerp(_OuterColor.rgb,_OutlineColor.rgb,layers.y);
                    return float4(lerp(color,_FaceColor.rgb,layers.x),layers.z*i.alpha);
                }
                float3 rgb = lerp(_OuterColor.rgb, _OutlineColor.rgb, smoothstep(_InnerEdge-aa,_InnerEdge+aa,d));
                rgb = lerp(rgb, _FaceColor.rgb, smoothstep(0.48-aa,0.48+aa,d));
                return float4(rgb, i.alpha * smoothstep(_OuterEdge-aa,_OuterEdge+aa,d));
            }
            ENDCG
        }
    }
}
