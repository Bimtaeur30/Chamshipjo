Shader "KTJ/UI/WeaponWear"
{
    Properties
    {
        [PerRendererData] _MainTex ("Icon", 2D) = "white" {}
        _Wear ("Wear", Range(0,1)) = 0
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            sampler2D _MainTex;
            float4 _ClipRect;
            float _Wear;
            struct Output {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 local : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Output vert(appdata_full v)
            {
                Output o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                // Short, pixel-aligned tremor. Leave the card and its layout untouched.
                if (_Wear >= .75)
                {
                    float t = frac(_Time.y / 1.1) * 1.1;
                    float direction = fmod(floor(t * 30), 2) * 2 - 1;
                    float pixels = t < .13 ? 2 : t < .20 ? 1 : 0;
                    o.vertex.x += direction * pixels * 2 * o.vertex.w / _ScreenParams.x;
                }
                o.local = v.vertex.xy;
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }
            // Offset rows form a chipped, stepped fracture on the icon's own alpha.
            float crack(float2 p, float extent)
            {
                float d = p.x + floor(p.y*.65) + (p.y > 1 ? -2 : p.y < -1 ? 2 : 0);
                return abs(p.y) <= extent ? (d == 0 ? 1 : d == 1 ? .5 : 0) : 0;
            }
            fixed4 frag(Output i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                float2 p = floor(i.uv * 32);
                float fracture = crack(p - float2(15,15), 2 + floor(_Wear*6));
                if (_Wear >= .5) fracture = max(fracture, crack(p - float2(22,22), 4));
                if (_Wear >= .75) fracture = max(fracture, crack(p - float2(9,10), 5));
                if (fracture > 0) c.rgb = fracture == 1 ? float3(.12,.045,.08) : float3(1,1,1);
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.local, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
