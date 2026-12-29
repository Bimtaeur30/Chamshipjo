Shader "KTJ/UI/DamageVignette"
{
    Properties
    {
        [PerRendererData] _MainTex ("UI Texture", 2D) = "white" {}
        _Grid ("Pixel grid", Vector) = (480,270,0,0)
        _InnerRadius ("Clear center", Float) = .7
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _Grid;
            float _InnerRadius;
            struct Output
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };

            Output vert(appdata_full v)
            {
                Output o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.color = v.color;
                return o;
            }

            float bayer2(float2 p)
            {
                return 2*p.x + 3*p.y - 4*p.x*p.y;
            }

            fixed4 frag(Output i) : SV_Target
            {
                // Keep the 4x4 Bayer pattern still while the heartbeat moves the falloff.
                float2 cell = floor(i.uv * _Grid.xy);
                float2 p = (cell + .5) / _Grid.xy * 2 - 1;
                float radius = sqrt(sqrt(dot(p*p, p*p)));
                float density = smoothstep(_InnerRadius, 1, radius);
                float threshold = (4*bayer2(fmod(cell, 2)) + bayer2(fmod(floor(cell*.5), 2)) + .5)/16;
                float edge = smoothstep(.84, 1, radius);
                float alpha = step(threshold, density) * lerp(.6, 1, density);
                return fixed4(i.color.rgb * (1 - .35 * edge), i.color.a * alpha);
            }
            ENDCG
        }
    }
}
