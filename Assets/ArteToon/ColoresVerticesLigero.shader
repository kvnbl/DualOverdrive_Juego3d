Shader "Juego3d/Colores de vertices ligero"
{
    Properties
    {
        [MainColor] _BaseColor("Color general", Color) = (1,1,1,1)
        _Sombra("Tono de sombra", Color) = (.5,.55,.65,1)
        _DireccionLuz("Direccion del sombreado simple", Vector) = (.4,1,-.3,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Sombra;
                float4 _DireccionLuz;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; half4 color:COLOR; half fog:TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                float3 luz = _DireccionLuz.xyz / max(.001, length(_DireccionLuz.xyz));
                half intensidad = saturate(dot(TransformObjectToWorldNormal(i.normalOS), luz));
                o.color = i.color * _BaseColor;
                o.color.rgb *= lerp(_Sombra.rgb, half3(1,1,1), intensidad);
                o.fog = ComputeFogFactor(o.positionCS.z); return o;
            }
            half4 Frag(Varyings i):SV_Target { return half4(MixFog(i.color.rgb, i.fog), 1); }
            ENDHLSL
        }
    }
}
