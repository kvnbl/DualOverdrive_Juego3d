Shader "Juego3d/Estilizado/Contorno Pantalla"
{
    Properties
    {
        _OutlineColor("Color",Color)=(.035,.045,.07,.8)
        _Thickness("Grosor en pixeles",Range(.5,3))=1.15
        _DepthThreshold("Umbral de profundidad",Range(.001,.1))=.009
        _MaxDistance("Distancia maxima",Float)=240
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline"}
        Pass
        {
            Name "Contorno" ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float4 _OutlineColor;float _Thickness,_DepthThreshold,_MaxDistance;
            float Profundidad(float2 uv){return LinearEyeDepth(SampleSceneDepth(saturate(uv)),_ZBufferParams);}
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.texcoord;half4 color=SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,uv);
                float d=Profundidad(uv);if(d>=_MaxDistance)return color;
                float2 pixel=_Thickness/_ScaledScreenParams.xy;
                float l=Profundidad(uv-float2(pixel.x,0)),r=Profundidad(uv+float2(pixel.x,0));
                float b=Profundidad(uv-float2(0,pixel.y)),t=Profundidad(uv+float2(0,pixel.y));
                float discontinuidad=max(abs(l+r-2*d),abs(t+b-2*d))/max(1,d);
                float borde=smoothstep(_DepthThreshold,_DepthThreshold*1.7,discontinuidad);
                borde*=1-smoothstep(_MaxDistance*.65,_MaxDistance,d);
                color.rgb=lerp(color.rgb,_OutlineColor.rgb,borde*_OutlineColor.a);return color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
