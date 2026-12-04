Shader "Juego3d/EnergiaLaser"
{
    Properties
    {
        [HDR] _Color ("Color de energia", Color) = (0.08, 2.8, 3.8, 1)
        _Suavidad ("Suavidad del borde", Range(0.1, 4)) = 1.4
        _Pulso ("Intensidad de pulso", Range(0, 0.2)) = 0.07
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Name "Energia"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half _Suavidad;
            half _Pulso;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half distancia = abs(i.uv.y * 2 - 1);
                half borde = pow(saturate(1 - distancia), _Suavidad);
                half nucleo = pow(saturate(1 - distancia), 8);
                half pulso = 1 + sin(_Time.y * 17) * _Pulso;
                half3 energia = lerp(_Color.rgb, half3(4, 4, 4), nucleo * 0.7);
                return half4(energia * i.color.rgb * pulso, borde * i.color.a * _Color.a);
            }
            ENDHLSL
        }
    }
}
