Shader "Embermere/Mere"
{
 SubShader{
 Tags{"Queue"="Geometry+5" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline"}
 Cull Off
 Pass{
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _HollowRain;
 struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;float fog:TEXCOORD1;};
 V vert(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.world=TransformObjectToWorld(p.xyz);o.fog=ComputeFogFactor(o.p.z);return o;}
 half4 frag(V i):SV_Target{
  float2 p=i.world.xz;float t=_Time.y;float wet=_HollowRain;
  float3 dir=normalize(_WorldSpaceCameraPos-i.world);
  float a=sin(2.7*p.y+t+1.5*sin(.71*p.x+t)+sin(1.8*p.y+.35*p.x))+.62*cos(3.8*p.x-1.2*t+p.y);
  float b=cos(3*p.x+t*.6+4*p.y)+.43*sin(16*p.y+t*2+sin(3*p.x));
  float3 n=normalize(float3(a*.052,1,b*.042));
  float fres=pow(1-saturate(dot(n,dir)),3);
  float3 refl=reflect(-dir,n);
  float shore=length((p-float2(13,21))/float2(20,24));
  float rim=smoothstep(.77,.99,shore+a*.009);
  float3 base=lerp(float3(.012,.19,.24),float3(.075,.52,.44),rim);
  float3 mirage=lerp(float3(.06,.18,.21),float3(.67,.89,.96),smoothstep(.10,.35,refl.y+.08*sin(refl.x*9)));
  float sheen=pow(saturate(dot(refl,normalize(_MainLightPosition.xyz))),128);
  float3 c=lerp(base,mirage,fres*.88)+sheen*1.6+.009*a+.009*b;
  c+=.3*smoothstep(.935,.96,shore)*smoothstep(.77,1.,sin(shore*98+t+a*.68));
  c*=lerp(float3(1,1,1),float3(.48,.57,.7),wet);
  return half4(MixFog(c,i.fog),1);
 }
 ENDHLSL
 }
 }
}

