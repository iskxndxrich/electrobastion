Shader "Electrobastion/Perk Cell"
{
    Properties
    {
        [HDR] _CellColor ("Cell light", Color) = (0.02,0.62,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _CellColor;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(position);
                o.local = position;
                o.normal = TransformObjectToWorldNormal(normal);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                // Project each face independently; the bevels share the same metal rim.
                float3 p = abs(i.local);
                float2 uv = p.x > max(p.y,p.z) ? p.yz : (p.y > p.z ? p.xz : p.xy);
                uv /= .39;
                float r = length(uv);
                float aa = max(.015, fwidth(r));
                half iris = 1 - smoothstep(.17-aa, .17+aa, r);
                half ring = 1 - smoothstep(.028, .028+aa, abs(r-.39));
                half trim = smoothstep(.72,.92,max(uv.x,uv.y));
                half light = .18 + .48 * saturate(dot(normalize(i.normal),half3(-.42,.81,-.4)));
                half pulse = .95 + .12*sin(_Time.y*3);
                half3 panel = _CellColor.rgb * (light + .35*exp(-4*r*r));
                panel = lerp(panel, half3(.02,.025,.055), trim);
                return half4(panel + pulse * (_CellColor.rgb * (ring + 2*iris) + iris*1.8),1);
            }
            ENDHLSL
        }
    }
}
