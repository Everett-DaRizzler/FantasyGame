Shader "Embermere/QuayWick"
{
    Properties { _Flame ("Wick strength", Float) = 0.1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Lantern.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Flame;
            CBUFFER_END
            struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; float fog:TEXCOORD1; };
            V vert(float3 pos:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(pos);
                o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                // The tiny flame is luminous, never a shiny surface lit by its own point light.
                float3 color=float3(1,.39,.088)*_Flame*WickVisibility(i.world);
                return half4(MixFog(color,i.fog),1);
            }
            ENDHLSL
        }
    }
}
