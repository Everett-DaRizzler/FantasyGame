Shader "Embermere/Fell"
{
 Properties { _BaseMap ("Atlas",2D)="white"{} _BaseColor("Base",Color)=(1,1,1,1) _Cutoff("Cutoff",Float)=0.5 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 float _HollowRain;
 struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float fog:TEXCOORD2; };
 V vert(A i){
  V o; float3 p=TransformObjectToWorld(i.p.xyz);
  if(i.c.a<.1) p.x+=.055*sin(_Time.y*2+p.z*.8+p.x);
  o.world=p;o.pos=TransformWorldToHClip(p);o.fog=ComputeFogFactor(o.pos.z);
  o.n=TransformObjectToWorldNormal(i.n);o.c=i.c;return o;
 }
 float hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);}
 half4 frag(V i):SV_Target{
  float3 n=normalize(i.n);
  float3 v=normalize(_WorldSpaceCameraPos-i.world);
  float2 p=i.world.xz+i.world.y*.38;
  Light l=GetMainLight(TransformWorldToShadowCoord(i.world));
  half shadow=l.shadowAttenuation;
  float d=dot(n,l.direction);
  float3 color=i.c.rgb;
  #ifndef UNITY_COLORSPACE_GAMMA
    color=SRGBToLinear(color);
  #endif
  float rough=noise(3*p)*.5+noise(17*p)*.3+noise(p*.71)*.2;
  float wet=_HollowRain;
  float ground=smoothstep(.85,.96,i.c.a);
  float pool=ground*smoothstep(.76,.95,n.y)*smoothstep(.59,.67,noise(p*.9)*.67+rough*.33)*wet;
  color*=lerp(.80,1.19,rough)*(1-.34*wet);
  float3 ambient=lerp(float3(.25,.33,.44),float3(.54,.64,.78),n.y*.5+.5)*(1-.29*wet);
  color*=ambient+l.color*shadow*saturate(d*.85+.15);
  float fres=pow(1-saturate(dot(v,n)),4);
  color+=wet*ground*(.1*fres+shadow*.28*pow(saturate(dot(normalize(l.direction+v),n)),32));
  color=lerp(color,float3(.054,.107,.13)+.04*rough+.16*fres,pool*.71);
  return half4(MixFog(color,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}

