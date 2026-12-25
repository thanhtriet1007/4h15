Shader "4h15/MekongWaterRipple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _WaveSpeed ("Wave Speed", Range(0, 5)) = 1.2
        _WaveStrength ("Wave Strength", Range(0, 0.02)) = 0.003
        _HorizonY ("Horizon UV Y", Range(0, 1)) = 0.48
        _PixelSnap ("Pixel Grid", Float) = 240
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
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
            float _WaveSpeed;
            float _WaveStrength;
            float _HorizonY;
            float _PixelSnap;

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
                float2 uv = i.uv;
                if (uv.y < _HorizonY)
                {
                    float depth = (_HorizonY - uv.y) / max(0.01, _HorizonY);
                    float wave = sin(uv.y * 42.0 + _Time.y * _WaveSpeed * 2.5) * _WaveStrength * depth;
                    uv.x = floor((uv.x + wave) * _PixelSnap) / _PixelSnap;
                }
                fixed4 col = tex2D(_MainTex, uv) * i.color;
                return col;
            }
            ENDCG
        }
    }
}
