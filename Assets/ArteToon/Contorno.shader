Shader "Juego3d/Contorno URP"
{
    Properties { _OutlineColor("Color", Color) = (.015,.025,.04,1) _OutlineWidth("Grosor en pixeles", Range(0,6)) = 1.5 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor; float _OutlineWidth;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
            float4 Vert(Attributes i):SV_POSITION
            {
                float4 p = TransformObjectToHClip(i.positionOS.xyz);
                float3 normalVS = TransformWorldToViewDir(TransformObjectToWorldNormal(i.normalOS));
                float2 desplazamiento = normalVS.xy / max(.001, length(normalVS.xy));
                p.xy += desplazamiento * (_OutlineWidth * 2 / _ScreenParams.xy) * p.w;
                return p;
            }
            half4 Frag():SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
}
