#ifndef JUEGO_TOON_COMUN
#define JUEGO_TOON_COMUN
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    half4 _BaseColor, _ShadowColor, _EmissionColor;
    float _BumpScale, _Cutoff, _Cull, _ShadowStep, _LightStep, _BandSoftness;
    float _AmbientStrength, _RimStrength, _WorldTiling, _VertexColorStrength;
CBUFFER_END
struct ToonAttributes
{
    float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT;
    float2 uv:TEXCOORD0; half4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};
struct ToonVaryings
{
    float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0;
    half3 normalWS:TEXCOORD1; half4 tangentWS:TEXCOORD2;
    float2 uv:TEXCOORD3; half fog:TEXCOORD4; half4 color:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};
ToonVaryings ToonVert(ToonAttributes i)
{
    ToonVaryings o=(ToonVaryings)0;
    UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    VertexPositionInputs p=GetVertexPositionInputs(i.positionOS.xyz);
    VertexNormalInputs n=GetVertexNormalInputs(i.normalOS,i.tangentOS);
    o.positionCS=p.positionCS;o.positionWS=p.positionWS;o.normalWS=n.normalWS;
    o.tangentWS=half4(n.tangentWS,i.tangentOS.w*GetOddNegativeScale());
    o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(p.positionCS.z);o.color=i.color;return o;
}
half4 ToonBase(ToonVaryings i)
{
    #if defined(_WORLD_UV)
        float3 w=pow(abs(normalize(i.normalWS)),4);w/=max(dot(w,1.0.xxx),.0001);
        float3 p=i.positionWS*_WorldTiling;
        half4 t=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.zy)*w.x;
        t+=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xz)*w.y;
        t+=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,p.xy)*w.z;
    #else
        half4 t=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);
    #endif
    return t*_BaseColor*lerp(1.0.xxxx,i.color,_VertexColorStrength);
}
void ToonClip(half alpha)
{
    #if defined(_ALPHATEST_ON)
        clip(alpha-_Cutoff);
    #endif
}
half3 ToonNormal(ToonVaryings i)
{
    half3 n=normalize(i.normalWS);
    #if defined(_NORMALMAP) && !defined(_WORLD_UV)
        half3 nt=UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv),_BumpScale);
        half3 t=normalize(i.tangentWS.xyz);half3 b=cross(n,t)*i.tangentWS.w;
        n=normalize(TransformTangentToWorld(nt,half3x3(t,b,n)));
    #endif
    return n;
}
half ToonBand(half n)
{
    return .55h*smoothstep(_ShadowStep-_BandSoftness,_ShadowStep+_BandSoftness,n)
         + .45h*smoothstep(_LightStep-_BandSoftness,_LightStep+_BandSoftness,n);
}
half4 ToonFrag(ToonVaryings i):SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half4 base=ToonBase(i);ToonClip(base.a);half3 n=ToonNormal(i);
    Light principal=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
    half iluminado=ToonBand(saturate(dot(n,principal.direction)))*lerp(.2h,1.0h,principal.shadowAttenuation);
    half3 luz=max(.12h.xxx,SampleSH(n))*_AmbientStrength+.18h.xxx;
    luz+=lerp(_ShadowColor.rgb,1.0.xxx,iluminado)*principal.color*.75h;
    #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
        InputData inputData=(InputData)0;inputData.positionWS=i.positionWS;
        inputData.normalizedScreenSpaceUV=GetNormalizedScreenSpaceUV(i.positionCS);
        uint cantidad=GetAdditionalLightsCount();
        LIGHT_LOOP_BEGIN(cantidad)
            Light l=GetAdditionalLight(lightIndex,i.positionWS,half4(1,1,1,1));
            luz+=l.color*ToonBand(saturate(dot(n,l.direction)))*l.distanceAttenuation*l.shadowAttenuation*.65h;
        LIGHT_LOOP_END
    #endif
    half borde=pow(1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))),3)*_RimStrength;
    half3 emision=SAMPLE_TEXTURE2D(_EmissionMap,sampler_EmissionMap,i.uv).rgb*_EmissionColor.rgb;
    half3 color=base.rgb*(min(luz,2.0.xxx)+borde)+emision;
    return half4(MixFog(color,i.fog),base.a);
}
#endif
