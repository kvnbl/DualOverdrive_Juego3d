Shader "Juego/LavaVolcanica"
{
    Properties
    {
        _Frio("Costra",Color)=(0.16,0.015,0.005,1)
        _Caliente("Magma",Color)=(2.5,0.55,0.025,1)
        _Escala("Escala",Float)=0.6
        _Velocidad("Flujo",Float)=0.18
        _Brillo("Brillo",Float)=1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Frio,_Caliente;
            float _Escala,_Velocidad,_Brillo;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION;float3 world:TEXCOORD0; };
            V vert(A a){V v;v.world=TransformObjectToWorld(a.positionOS.xyz);v.positionCS=TransformWorldToHClip(v.world);return v;}
            float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float ruido(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
            half4 frag(V v):SV_Target
            {
                float2 p=(v.world.xz+v.world.y*.17)*_Escala;
                float t=_Time.y*_Velocidad;
                float n=ruido(p+float2(t,-t*.4))*.65+ruido(p*2.1-float2(t*.4,t))*.25+ruido(p*4.3+t*.2)*.1;
                float vetas=1-smoothstep(.08,.25,abs(n-.5));
                float calor=saturate(vetas*.75+smoothstep(.35,.8,n)*.45);
                return half4(lerp(_Frio.rgb,_Caliente.rgb,calor)*_Brillo,1);
            }
            ENDHLSL
        }
    }
}
