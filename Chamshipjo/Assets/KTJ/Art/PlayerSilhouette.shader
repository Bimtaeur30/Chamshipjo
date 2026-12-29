Shader "Hidden/KTJ/PlayerSilhouette"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _SilhouetteRole ("Role", Float) = 0
        _SilhouetteCutoff ("Cutoff", Float) = 0.1
        _SilhouetteTint ("Tint", Color) = (0,0,0,0.7)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            // Alpha retains zero wherever a player part was drawn. Red is visible
            // coverage: each part restores it to one, later sprites attenuate it.
            Blend One OneMinusSrcAlpha, One One
            BlendOp Add, Min
            HLSLPROGRAM
            #pragma vertex VertMask
            #pragma fragment FragMask
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float _SilhouetteRole, _SilhouetteCutoff;
            struct Varyings { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half alpha : TEXCOORD1; };
            Varyings VertMask(float3 pos : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.pos = TransformObjectToHClip(UnityFlipSprite(pos, unity_SpriteProps.xy));
                o.uv = uv;
                o.alpha = color.a * unity_SpriteColor.a;
                return o;
            }
            half4 FragMask(Varyings i) : SV_Target
            {
                clip(_SilhouetteRole + 0.5);
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.alpha;
                clip(a - max(0.01, _SilhouetteCutoff));
                return _SilhouetteRole > 0.5 ? half4(1,0,0,0) : half4(0,0,0,a);
            }
            ENDHLSL
        }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Overlay
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 _SilhouetteTint;
            half4 Overlay(Varyings i) : SV_Target
            {
                half4 mask = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, i.texcoord);
                half coverage = mask.a == 0 ? 1 - mask.r : 0;
                return half4(_SilhouetteTint.rgb, _SilhouetteTint.a * coverage);
            }
            ENDHLSL
        }
    }
}
