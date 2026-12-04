Shader "Juego3d/ParticulaEnergia"
{
    Properties
    {
        [MainTexture] _BaseMap("Textura",2D)="white"{}
        [HDR] [MainColor] _BaseColor("Color",Color)=(1,1,1,1)
    }
    SubShader
    {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Pass
        {
            Tags{"LightMode"="SRPDefaultUnlit"}
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes{float4 vertex:POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            struct Varyings{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;};
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;half4 _BaseColor;
            CBUFFER_END
            Varyings Vert(Attributes v){Varyings o;o.pos=TransformObjectToHClip(v.vertex.xyz);o.uv=TRANSFORM_TEX(v.uv,_BaseMap);o.color=v.color;return o;}
            half4 Frag(Varyings i):SV_Target{return SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*i.color*_BaseColor;}
            ENDHLSL
        }
    }
}
