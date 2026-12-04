Shader "Juego3d/CartoonURP"
{
    Properties
    {
        [MainTexture] _BaseMap("Textura",2D)="white"{}
        [MainColor] _BaseColor("Color",Color)=(1,1,1,1)
        _EmissionMap("Textura luminosa",2D)="white"{}
        [HDR] _EmissionColor("Luz propia",Color)=(0,0,0,1)
        _Suavidad("Suavidad de bandas",Range(0.01,0.2))=0.055
        _NivelesColor("Simplificar textura",Range(4,32))=12
        _Recolorear("Aplicar color sobre el modelo",Range(0,1))=0
        _RimStrength("Borde de luz",Range(0,1))=0.08
        _FlashGolpe("Destello de impacto",Range(0,1))=0
        _LimiteLuz("Limite de iluminacion",Range(1,4))=1.5
        _IntensidadEmision("Intensidad luminosa",Range(0,2))=0.35
        _Cutoff("Recorte alfa",Range(0,1))=0.5
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Recortar",Float)=0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cara visible",Float)=2
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "CartoonForward"
            Tags{"LightMode"="UniversalForward"}
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Varyings {float4 positionCS:SV_POSITION;float3 positionWS:TEXCOORD0;half3 normalWS:TEXCOORD1;float2 uv:TEXCOORD2;half fog:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap);SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;half4 _BaseColor,_EmissionColor;half _Suavidad,_Recolorear,_RimStrength,_Cutoff,_NivelesColor,_FlashGolpe,_LimiteLuz,_IntensidadEmision;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p=GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS=p.positionCS;o.positionWS=p.positionWS;
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);return o;
            }
            half Banda(half n){return 0.18h+0.37h*smoothstep(0.24h-_Suavidad,0.24h+_Suavidad,n)+0.45h*smoothstep(0.66h-_Suavidad,0.66h+_Suavidad,n);}
            half3 Luz(Light l,half3 n){return l.color*Banda(saturate(dot(n,l.direction)))*l.distanceAttenuation*lerp(0.3h,1.0h,l.shadowAttenuation);}
            half4 Frag(Varyings i):SV_Target
            {
                half4 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
                #if defined(_ALPHATEST_ON)
                clip(tex.a*_BaseColor.a-_Cutoff);
                #endif
                half luminancia=dot(tex.rgb,half3(0.3h,0.59h,0.11h));
                half3 base=lerp(tex.rgb,(0.25h+0.75h*luminancia).xxx,_Recolorear)*_BaseColor.rgb;
                base=floor(saturate(base)*_NivelesColor+0.5h)/max(1.0h,_NivelesColor);
                half3 n=normalize(i.normalWS);
                Light principal=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 iluminacion=half3(0.14h,0.16h,0.19h)+max(half3(0,0,0),SampleSH(n))*0.75h+Luz(principal,n);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
                uint cantidad=GetAdditionalLightsCount();
                InputData inputData=(InputData)0;inputData.positionWS=i.positionWS;inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
                LIGHT_LOOP_BEGIN(cantidad)
                    Light l=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));iluminacion+=Luz(l,n);
                LIGHT_LOOP_END
                #endif
                half borde=pow(saturate(1-dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))),3)*_RimStrength;
                iluminacion=min(iluminacion,max(1.0h,_LimiteLuz));
                half3 emision=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb*min(_EmissionColor.rgb,2.0h)*_IntensidadEmision;
                half3 color=base*iluminacion+borde*base+emision;
                color=lerp(color,half3(1,0.16h,0.07h),_FlashGolpe);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
