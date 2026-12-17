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
                float2 offset = float2(_BlurSize, _BlurSize);

                fixed4 color = tex2D(_MainTex, input.texcoord) * 0.20;
                color += tex2D(_MainTex, input.texcoord + float2(offset.x, 0)) * 0.12;
                color += tex2D(_MainTex, input.texcoord - float2(offset.x, 0)) * 0.12;
                color += tex2D(_MainTex, input.texcoord + float2(0, offset.y)) * 0.12;
                color += tex2D(_MainTex, input.texcoord - float2(0, offset.y)) * 0.12;
                color += tex2D(_MainTex, input.texcoord + offset) * 0.08;
                color += tex2D(_MainTex, input.texcoord - offset) * 0.08;
                color += tex2D(_MainTex, input.texcoord + float2(offset.x, -offset.y)) * 0.08;
                color += tex2D(_MainTex, input.texcoord + float2(-offset.x, offset.y)) * 0.08;

                return color * input.color;
            }
            ENDCG
        }
    }
}
