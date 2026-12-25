Shader "4h15/TicketUVInspect"
{
    Properties
    {
        [PerRendererData] _MainTex ("UV Layer Texture", 2D) = "white" {}
        _Color ("UV Tint", Color) = (0.72, 0.42, 1.0, 1.0)
        _SpotUV ("Spotlight UV", Vector) = (0.5, 0.5, 0, 0)
        _SpotRadius ("Spotlight Radius", Range(0.02, 0.6)) = 0.22
        _UVActive ("UV Active", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _SpotUV;
            float _SpotRadius;
            float _UVActive;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = i.uv - _SpotUV.xy;
                d.x *= 2.0; // 2:1 ticket aspect ratio correction
                float dist = length(d);
                float mask = smoothstep(_SpotRadius, _SpotRadius * 0.45, dist) * _UVActive;
                fixed4 tex = tex2D(_MainTex, i.uv) * i.color;
                tex.a *= mask;
                return tex;
            }
            ENDCG
        }
    }
}
