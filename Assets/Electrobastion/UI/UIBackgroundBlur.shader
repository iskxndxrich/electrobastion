Shader "Hidden/Electrobastion/UIBackgroundBlur"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1, 1, 1, 1)
        _BlurSize ("Blur Size", Range(0, 0.02)) = 0.0045
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _BlurSize;

            v2f vert(appdata_t v)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(v.vertex);
                output.texcoord = v.texcoord;
                output.color = v.color * _Color;
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                static const float w[5] = { 0.06136, 0.24477, 0.38774, 0.24477, 0.06136 };
                float2 step = float2(_BlurSize * 0.85, _BlurSize * 0.85);
                float4 color = 0;
                [unroll]
                for (int j = 0; j < 5; j++)
                {
                    [unroll]
                    for (int i = 0; i < 5; i++)
                    {
                        float2 offset = float2((i - 2) * step.x, (j - 2) * step.y);
                        color += tex2D(_MainTex, input.texcoord + offset) * (w[i] * w[j]);
                    }
                }

                return color * input.color;
            }
            ENDCG
        }
    }
}
