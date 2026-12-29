Shader "KTJ/Title Classroom"
{
    Properties { [PerRendererData] _MainTex ("Room", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
                float2 screen : TEXCOORD1;
                fixed4 color : COLOR;
            };
            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(v.vertex);
                o.screen = v.texcoord.xy;
                float aspect = (_ScreenParams.x / _ScreenParams.y) * (_MainTex_TexelSize.w / _MainTex_TexelSize.z);
                float2 span = .84 * min(float2(aspect, 1.0 / aspect), 1.0);
                o.uv = float2(.5, 1) + (o.screen - float2(.5, 1)) * span;
                o.color = v.color;
                return o;
            }
            fixed4 frag(Varyings i) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * .9;
                float3 room = tex2D(_MainTex, i.uv).rgb * .4;
                room += (tex2D(_MainTex,i.uv+d).rgb + tex2D(_MainTex,i.uv-d).rgb
                       + tex2D(_MainTex,i.uv+float2(d.x,-d.y)).rgb
                       + tex2D(_MainTex,i.uv+float2(-d.x,d.y)).rgb) * .15;
                float light = smoothstep(.22,.8,i.screen.x);
                float3 shade = lerp(float3(.10,.09,.16),float3(.64,.57,.58),light);
                float3 tint = lerp(float3(.012,.008,.025),float3(.042,.024,.014),light);
                return float4(room * shade + tint, 1) * i.color;
            }
            ENDCG
        }
    }
}
