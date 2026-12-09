Shader "Juego3d/Estilizado/Toon"
{
    Properties
    {
        [MainTexture] _BaseMap("Textura de color",2D)="white"{}
        [MainColor] _BaseColor("Color",Color)=(1,1,1,1)
        _ShadowColor("Tinte de sombra",Color)=(.45,.52,.65,1)
        _ShadowStep("Primer nivel",Range(0,1))=.25
        _LightStep("Segundo nivel",Range(0,1))=.7
        _BandSoftness("Suavidad",Range(.005,.2))=.045
        _AmbientStrength("Luz ambiente",Range(0,2))=.8
        _RimStrength("Borde de luz",Range(0,.4))=.04
        [Normal] _BumpMap("Normal",2D)="bump"{}
        _BumpScale("Intensidad normal",Range(0,2))=.3
        _EmissionMap("Textura luminosa",2D)="white"{}
        [HDR] _EmissionColor("Emision",Color)=(0,0,0,1)
        [Toggle(_WORLD_UV)] _WorldUV("Textura en coordenadas del mundo",Float)=0
        _WorldTiling("Repeticiones por metro",Float)=.25
        _VertexColorStrength("Usar colores de vertices",Range(0,1))=0
        [Toggle(_ALPHATEST_ON)] _AlphaClip("Recorte alfa",Float)=0
        _Cutoff("Limite alfa",Range(0,1))=.5
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Caras visibles",Float)=2
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        HLSLINCLUDE
        #include "ToonComun.hlsl"
        ENDHLSL
        Pass
        {
            Name "ToonForward" Tags {"LightMode"="UniversalForwardOnly"}
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToonVert
            #pragma fragment ToonFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma shader_feature_local_fragment _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _WORLD_UV
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
            Cull [_Cull] ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _WORLD_UV
            float3 _LightDirection;float3 _LightPosition;
            ToonVaryings ShadowVert(ToonAttributes i)
            {
                ToonVaryings o=ToonVert(i);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 direccion=normalize(_LightPosition-o.positionWS);
                #else
                    float3 direccion=_LightDirection;
                #endif
                o.positionCS=TransformWorldToHClip(ApplyShadowBias(o.positionWS,normalize(o.normalWS),direccion));
                o.positionCS=ApplyShadowClamping(o.positionCS);
                return o;
            }
            half4 DepthFrag(ToonVaryings i):SV_Target {ToonClip(ToonBase(i).a);return 0;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
            Cull [_Cull] ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToonVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _WORLD_UV
            half4 DepthFrag(ToonVaryings i):SV_Target {ToonClip(ToonBase(i).a);return i.positionCS.z;}
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags {"LightMode"="DepthNormalsOnly"}
            Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ToonVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma shader_feature_local_fragment _NORMALMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _WORLD_UV
            half4 NormalsFrag(ToonVaryings i):SV_Target
            {
                ToonClip(ToonBase(i).a);float3 n=ToonNormal(i);
                #if defined(_GBUFFER_NORMALS_OCT)
                    return half4(PackFloat2To888(saturate(PackNormalOctQuadEncode(n)*.5+.5)),0);
                #else
                    return half4(n,0);
                #endif
            }
            ENDHLSL
        }
    }
    Fallback Off
}
