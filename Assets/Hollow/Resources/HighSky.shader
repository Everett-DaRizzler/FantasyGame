Shader "Embermere/HighSky" {
 SubShader {
  Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
  Cull Off ZWrite Off
  Pass {
   HLSLPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.5
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   float _Night, _HollowDusk, _HollowCloud, _HollowHaze;
   float3 _HollowSun;
   TEXTURE2D(_HollowNoise);
   SAMPLER(sampler_HollowNoise);
   struct V {float4 p:SV_POSITION;float3 d:TEXCOORD0;};
   V vert(float4 p:POSITION){V o;o.p=TransformObjectToHClip(p.xyz);o.d=p.xyz;return o;}
   float2 value(float2 p){
    float2 f=frac(p);
    return SAMPLE_TEXTURE2D(_HollowNoise,sampler_HollowNoise,(floor(p)+.5+f*f*(3-2*f))/256).rg;
   }
   float2 rotate(float2 p){return float2(1.71*p.x+1.23*p.y,1.71*p.y-1.23*p.x);}
   float2 billows(float2 uv){
    return SAMPLE_TEXTURE2D(_HollowNoise,sampler_HollowNoise,uv).ba;
   }
   float cloud(float2 p){
    float result=.488*value(p).r;
    p=rotate(p); result+=.25*value(p).g;
    p=rotate(p); result+=.14*value(p).r;
    p=rotate(p); result+=.075*value(p).g;
    p=rotate(p); result+=.034*value(p).r;
    return result+.013*value(rotate(p)).g;
   }
   float stars(float2 p){
    float2 f=frac(p)-.5;
    float2 h=value(floor(p));
    float2 delta=f-(h.yx-.5)*.52;
    return smoothstep(.978,1,h.x)*exp(-56*dot(delta,delta));
   }
   half4 frag(V i):SV_Target{
    float3 d=normalize(i.d);
    float3 light=_HollowSun;
    float day=1-_Night,wet=_HollowCloud,dusk=_HollowDusk;
    float altitude=saturate(d.y);
    float s=saturate(dot(d,light));
    float3 zenith=lerp(float3(.025,.157,.418),float3(.065,.102,.155),wet);
    zenith=lerp(zenith,float3(.072,.11,.205),dusk);
    zenith=lerp(zenith,float3(.0018,.004,.013),_Night);
    float3 sky=lerp(unity_FogColor.rgb,zenith,pow(altitude,.38));
    sky+=float3(.25,.223,.212)*day*(1-wet)*exp(-altitude*8);
    float3 sunlight=lerp(float3(1,.811,.581),float3(1,.379,.123),dusk);
    sunlight=lerp(sunlight,float3(.123,.172,.26),_Night);
    float2 projected=d.xz/(altitude+.135);
    float2 wind=_Time.y*float2(.012,.004);
    float high=billows(projected*float2(.24,.99)+wind*.037).y;
    float cirrus=smoothstep(.47,.91,high)*smoothstep(.0,.2,altitude);
    sky+=float3(.19,.18,.16)*cirrus*day;
    sky+=stars(d.xz*178/(1+altitude))*.8*_Night*smoothstep(.02,.28,altitude);
    sky+=sunlight*(1-wet)*(.19*pow(s,9)+.46*pow(s,70)+1.84*pow(s,460)+smoothstep(.99991,.99998,s)*6.7);
    // Two levels of turbulent edge detail and a broader up-sun lookup
    // approximate backlighting and the shaded underside of a cumulus bank.
    float2 p=projected*1.87+wind*.42;
    float2 curl=billows(p*.22);
    p+=(curl-.5)*.56;
    float2 fine=billows(p*.91+wind*.14);
    float field=cloud(p)+.14*(high-.5)+.15*(fine.x-.5);
    float optical=field-.498+.21*wet;
    float cover=smoothstep(-.037,.048,optical)*smoothstep(-.01,.113,d.y);
    float2 offset=light.xz*.27-d.xz*.16;
    float shadow=cloud(p+offset);
    float edge=1-smoothstep(-.025,.116,optical);
    float brightness=saturate(.49+(field-shadow)*3.45-1.71*optical+.27*edge+.56*(fine.y-.5));
    float3 silver=lerp(float3(1.72,1.52,1.32),float3(.63,.32,.201),dusk);
    float3 base=lerp(float3(.189,.243,.326),float3(.179,.144,.18),dusk);
    float3 vapor=lerp(base,silver,brightness*brightness)*(1-wet*.59);
    vapor=lerp(vapor,lerp(float3(.006,.011,.022),float3(.048,.071,.097),brightness),_Night);
    vapor+=sunlight*(pow(s,24)*saturate(1-optical*6)*.72+.22*edge)*(1-wet);
    sky=lerp(sky,vapor,cover);
    // The far peaks disappear into the same colour as the lower cloud ceiling.
    // Keep all cloud contrast above their silhouettes in saturated rain.
    float veil=max(wet*(1-smoothstep(.23,.59,altitude)),saturate(1.15*_HollowHaze)*(1-.12*altitude));
    return half4(lerp(sky,unity_FogColor.rgb,veil),1);
   }
   ENDHLSL
  }
 }
}
