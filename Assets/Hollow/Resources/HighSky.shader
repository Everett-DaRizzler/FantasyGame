Shader "Embermere/HighSky"
{
 SubShader{
 Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass{
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float _HollowRain;
 struct V {float4 p:SV_POSITION;float3 d:TEXCOORD0;};
 V vert(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
 float h(float2 p){float3 a=frac(p.xyx*float3(.1031,.103,.0973));a+=dot(a,a.yzx+33.33);return frac((a.x+a.y)*a.z);}
 float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(h(i),h(i+float2(1,0)),f.x),lerp(h(i+float2(0,1)),h(i+1),f.x),f.y);}
 half4 frag(V i):SV_Target{
  float3 d=normalize(i.d);
  float w=_HollowRain;
  float3 high=lerp(float3(.035,.27,.61),float3(.075,.12,.2),w);
  float3 low=lerp(float3(1.02,.92,.78),float3(.42,.55,.65),w);
  float3 sky=lerp(low,high,smoothstep(-.07,.34,d.y));
  float2 uv=d.xz/max(.03,d.y+.075)*1.25+float2(_Time.y*.009,0);
  float f=noise(uv)*.52+noise(uv*2.21)*.27+noise(uv*4.32)*.13+noise(uv*9.31)*.08;
  float mask=smoothstep(.52-.26*w,.66-.26*w,f)*smoothstep(0,.16,d.y);
  float3 cloud=lerp(float3(.63,.76,.86),float3(1.65,1.46,1.15),smoothstep(.46,.82,f));
  sky=lerp(sky,cloud*(1-.78*w),mask);
  float s=saturate(dot(d,normalize(_MainLightPosition.xyz)));
  sky+=float3(1,.73,.38)*(pow(s,18)*.6+pow(s,250)*1.4+smoothstep(.99945,.9996,s)*4)*(1-w);
  return half4(sky,1);
 }
 ENDHLSL
 }
 }
}

