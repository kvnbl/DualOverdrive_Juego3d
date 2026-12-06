Shader "Juego3d/Toon Simple URP"
{
    Properties
    {
        [MainTexture] _BaseMap("Textura de color", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1,1,1,1)
        _ShadowColor("Color de sombra", Color) = (.35,.4,.55,1)
        _Bands("Niveles de luz", Range(2,5)) = 3
        _AmbientStrength("Luz ambiental", Range(0,2)) = 1
        [HDR] _EmissionColor("Emision", Color) = (0,0,0,1)
        [Normal] _BumpMap("Normal opcional", 2D) = "bump" {}
        _BumpScale("Intensidad normal", Range(0,2)) = .3
        [HideInInspector] _Cutoff("Cutoff", Float) = .5
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "ToonForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor, _ShadowColor, _EmissionColor;
                float _Bands, _AmbientStrength, _BumpScale, _Cutoff, _Cull;
            CBUFFER_END
            struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float4 tangentOS:TANGENT; float2 uv:TEXCOORD0; };
            struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 tangentWS:TEXCOORD2; float2 uv:TEXCOORD3; half fog:TEXCOORD4; };
            Varyings Vert(Attributes a)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(a.positionOS.xyz);
                o.positionCS = p.positionCS; o.positionWS = p.positionWS;
                o.normalWS = TransformObjectToWorldNormal(a.normalOS);
                o.tangentWS = half4(TransformObjectToWorldDir(a.tangentOS.xyz), a.tangentOS.w * GetOddNegativeScale());
                o.uv = TRANSFORM_TEX(a.uv, _BaseMap); o.fog = ComputeFogFactor(p.positionCS.z); return o;
            }
            half Banda(half v) { float niveles = max(2, round(_Bands)); return floor(saturate(v) * (niveles - .001)) / (niveles - 1); }
            half3 Iluminar(Light luz, half3 n) { return luz.color * Banda(saturate(dot(n, luz.direction))) * luz.distanceAttenuation * luz.shadowAttenuation; }
            half4 Frag(Varyings i):SV_Target
            {
                half3 n = normalize(i.normalWS);
                if (dot(i.tangentWS.xyz, i.tangentWS.xyz) > .01)
                {
                    half3 t = normalize(i.tangentWS.xyz); half3 b = cross(n,t) * i.tangentWS.w;
                    half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap,sampler_BumpMap,i.uv), _BumpScale);
                    n = normalize(t * normalTS.x + b * normalTS.y + n * normalTS.z);
                }
                half3 luz = SampleSH(n) * _AmbientStrength;
                luz += Iluminar(GetMainLight(TransformWorldToShadowCoord(i.positionWS)), n);
                #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX) || USE_CLUSTER_LIGHT_LOOP
                    InputData inputData = (InputData)0;
                    inputData.positionWS = i.positionWS;
                    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                    #if USE_CLUSTER_LIGHT_LOOP
                        for (uint indice = 0; indice < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); indice++)
                            luz += Iluminar(GetAdditionalLight(indice, i.positionWS, half4(1,1,1,1)), n);
                    #endif
                    uint cantidad = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(cantidad)
                        luz += Iluminar(GetAdditionalLight(lightIndex, i.positionWS, half4(1,1,1,1)), n);
                    LIGHT_LOOP_END
                #endif
                half3 textura = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb * _BaseColor.rgb;
                half nivel = Banda(saturate(dot(luz, half3(.2126,.7152,.0722))));
                half3 color = textura * lerp(_ShadowColor.rgb, half3(1,1,1), nivel) + _EmissionColor.rgb;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}
