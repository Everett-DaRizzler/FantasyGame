Shader "Embermere/Headwaters"{
 SubShader{
  Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
  Pass{
   Cull Off
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   TEXTURE2D(_HollowWaves); SAMPLER(sampler_HollowWaves);
   TEXTURE2D(_HollowNoise); SAMPLER(sampler_HollowNoise);
   float _Night;
   struct V{float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float3 w:TEXCOORD2; float fog:TEXCOORD3;};
   V vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0){
    V o;o.p=TransformObjectToHClip(p);o.w=p;o.uv=uv;o.n=n;o.fog=ComputeFogFactor(o.p.z);return o;
   }
   half4 frag(V i):SV_Target{
    float2 p=i.uv*float2(2,.039);
    p.y+=_Time.y*.19;
    float2 w=SAMPLE_TEXTURE2D(_HollowWaves,sampler_HollowWaves,p).xy-.5;
    float2 f=SAMPLE_TEXTURE2D(_HollowWaves,sampler_HollowWaves,p*float2(6,3)).xy-.5;
    float2 eddy=SAMPLE_TEXTURE2D(_HollowNoise,sampler_HollowNoise,p*.64+w*.064).ba;
    float drop=saturate(1-i.n.y);
    float lip=smoothstep(.28,.55,abs(i.uv.x-.5));
    float churn=dot(w+f,float2(.51,.69))+.66*eddy.x+drop*1.3+lip*.24;
    float froth=smoothstep(.52,1.18,churn);
    float3 v=normalize(_WorldSpaceCameraPos-i.w);
    float3 n=normalize(i.n+float3(w.x,0,w.y)*.42);
    float fres=pow(1-saturate(dot(n,v)),4);
    float3 base=lerp(float3(.009,.086,.096)*(.82+.48*eddy.y),float3(.26,.39,.47),fres);
    float3 c=lerp(base,float3(.62,.77,.85)*(.65+.54*eddy.y),froth);
    Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
    l.color*=l.shadowAttenuation;
    c*=SampleSH(n)+l.color*(.21+.49*saturate(dot(l.direction,n)));
    c+=l.color*pow(saturate(dot(reflect(-v,n),l.direction)),185)*(1-froth);
    return half4(MixFog(c,i.fog),1);
   }
   ENDHLSL
  }
 }
}
