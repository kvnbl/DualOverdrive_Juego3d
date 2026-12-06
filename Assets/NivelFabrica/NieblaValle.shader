Shader "Juego/NieblaValle"
{
    Properties
    {
        _Color("Color de niebla",Color)=(0.27,0.29,0.33,1)
        _Techo("Altura superior",Float)=-24
        _Fondo("Altura inferior",Float)=-450
        _Densidad("Densidad",Range(0,0.04))=0.012
        _Profundidad("Transicion vertical",Float)=140
        _Opacidad("Opacidad maxima",Range(0,1))=0.96
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+90"}
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float _Techo,_Fondo,_Densidad,_Profundidad,_Opacidad;
            CBUFFER_END
            struct A {float4 positionOS:POSITION;};
            struct V {float4 positionCS:SV_POSITION;};
            V vert(A a){V v;v.positionCS=TransformObjectToHClip(a.positionOS.xyz);return v;}
            half4 frag(V v):SV_Target
            {
                float2 uv=GetNormalizedScreenSpaceUV(v.positionCS);
                float depth=SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
                #endif
                float3 destino=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
                float3 origen=GetCameraPositionWS();
                float longitud=min(length(destino-origen),2500);
                float3 dir=normalize(destino-origen);
                float dy=abs(dir.y)<0.0001?0.0001:dir.y;
                float a=(_Techo-origen.y)/dy,b=(_Fondo-origen.y)/dy;
                float inicio=max(0,min(a,b)),fin=min(longitud,max(a,b));
                float tramo=max(0,fin-inicio);
                float densidad=0;
                [unroll] for(int i=0;i<4;i++)
                {
                    float y=origen.y+dir.y*(inicio+tramo*(i+0.5)/4);
                    densidad+=smoothstep(0,_Profundidad,_Techo-y);
                }
                float alpha=min(_Opacidad,1-exp(-tramo*_Densidad*densidad*0.25));
                return half4(_Color.rgb,alpha);
            }
            ENDHLSL
        }
    }
}
