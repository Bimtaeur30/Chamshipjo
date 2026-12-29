Shader "Chamshipjo/ExamPaperCurl"
{
    Properties
    {
        _Front ("Print", 2D) = "white" {}
        _Back ("Reverse", 2D) = "white" {}
        _Turn ("Turn", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _Front, _Back;
            float _Turn;
            struct Varyings { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 paper:TEXCOORD1; };
            Varyings vert(float4 vertex:POSITION, float2 uv:TEXCOORD0)
            {
                Varyings o;
                float t = _Turn, wave = sin(UNITY_PI*t);
                float x = uv.x*2-1, y = uv.y*2-1;
                // The lower left corner leads. A bending ridge travels across the sheet.
                float a = UNITY_PI*t - wave*(.54*x + .23*y);
                float s,c;
                sincos(a,s,c);
                float fold = sin(4*x+2*y-7*t);
                float3 p = vertex.xyz;
                p.x = vertex.x*c + wave*(.55*fold-.35*y);
                p.z = .52*vertex.x*s-wave*(1.55+.42*fold+.52*y*y);
                p.y += wave*(.26*fold-.45*x+.14*sin(8*y+5*t));
                o.pos = UnityObjectToClipPos(float4(p,1));
                o.uv = uv;
                o.paper = p;
                return o;
            }
            fixed4 frag(Varyings i, fixed face:VFACE):SV_Target
            {
                fixed4 col = face>0 ? tex2D(_Front,i.uv) : tex2D(_Back,float2(1-i.uv.x,i.uv.y));
                clip(col.a-.08);
                float3 n = normalize(cross(ddy(i.paper),ddx(i.paper)));
                n *= n.z<0 ? -1 : 1;
                float light = saturate(dot(n,normalize(float3(-.52,.38,.82))));
                float curl = sin(_Turn*UNITY_PI);
                float fibers = frac(sin(dot(floor(i.uv*760),float2(12.9898,78.233)))*43758.5)-.5;
                col.rgb *= lerp(1, .60+.47*light+.035*fibers,curl);
                col.rgb += curl*.10*pow(light,12)*float3(1,.94,.80);
                return col;
            }
            ENDCG
        }
    }
}
