Shader "Embermere/Inversion" {
 SubShader {
  Tags { "Queue"="Transparent+21" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   Blend One OneMinusSrcAlpha
   ZWrite Off ZTest LEqual Cull Off
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   TEXTURE2D(_HollowNoise);
   SAMPLER(sampler_HollowNoise);
   float _Night, _HollowRain, _HollowHaze, _HollowDusk, _HollowCloud;
   float3 _HollowSun;
   float4 vert(float4 p:POSITION):SV_POSITION {
    // Hardware depth protects the opaque foreground even if a renderer
    // omits a material from URP's separate sampled depth prepass.
    float depth=lerp(320,9,smoothstep(.12,.8,_Night));
    float4 projected=mul(UNITY_MATRIX_P,float4(0,0,-depth,1));
    return float4(p.xy*2,projected.z/projected.w,1);
   }
   float2 banks(float2 p){
    return SAMPLE_TEXTURE2D_LOD(_HollowNoise,sampler_HollowNoise,p,0).ba;
   }
   // Approximate a low inversion with irregular, wind-advected layers. Truncate
   // integration at the opaque depth or water plane, whichever is nearer.
   half4 frag(float4 pos:SV_POSITION):SV_Target {
    float2 uv=GetNormalizedScreenSpaceUV(pos);
    float raw=SampleSceneDepth(uv);
    #if !UNITY_REVERSED_Z
     raw=lerp(UNITY_NEAR_CLIP_VALUE,1,raw);
    #endif
    float3 origin=_WorldSpaceCameraPos;
    float3 end=ComputeWorldSpacePosition(uv,raw,UNITY_MATRIX_I_VP);
    float3 delta=end-origin;
    float d=length(delta);
    float3 ray=delta/max(.001,d);
    if(d<1 || unity_OrthoParams.w>0) return 0;
    float top=490;
    float slope=abs(ray.y)>.00001?ray.y:.00001;
    float floorT=-origin.y/slope;
    float topT=(top-origin.y)/slope;
    float start=max(0,min(floorT,topT));
    float finish=min(d,max(floorT,topT));
    float2 wind=_Time.y*float2(.00049,-.00014);
    float clearAir=(1-_Night)*(1-_HollowCloud)*(1-_HollowHaze);
    // Project soft moving shadows across wooded spurs beyond the shadow cascades.
    // Keep the fog radiance separate from transmission in this same pass.
    float shade=0;
    if(d>75 && d<6900 && clearAir>.001){
     float3 ground=origin+ray*min(d,floorT>0?floorT:d);
     float2 broad=(ground.xz-ground.y*_HollowSun.xz/max(.2,_HollowSun.y))*.00028+wind;
     float2 cover=banks(broad);
     shade=smoothstep(.45,.76,cover.x+.28*(cover.y-.5))*.34*clearAir;
     shade*=smoothstep(75,255,d)*(1-smoothstep(2400,5400,d));
    }
    float segment=min(finish-start,lerp(3500,94,max(_Night,_HollowHaze)));
    if(segment<=0) return half4(0,0,0,shade);
    float strength=0;
    float scatter=0;
    // Daytime Hushwood and rain already use local exponential extinction.
    // Extra fog here would illuminate holes in the depth prepass.
    if(_Night>.001 && _HollowHaze>.001){
     float nearLen=min(76,segment);
     [unroll] for(int j=0;j<5;j++){
      float3 pt=origin+ray*(start+(j+.5)*nearLen*.2);
      float2 uvw=float2(pt.x+.32*pt.z,pt.y*1.22-pt.z*.18)*.006+wind*4;
      float2 low=banks(uvw);
      float curl=banks(pt.zy*float2(.012,.016)+low*.048+wind*6).x;
      float vapour=smoothstep(.36,.72,low.x+.76*(curl-.5));
      float localMass=nearLen*.2*smoothstep(9,24,nearLen)*vapour*(1-smoothstep(38,132,pt.y));
      strength+=localMass*.010*_Night*_HollowHaze;
     }
    }
    // Sample only the interval crossing the elevated deck. Thin horizontal
    // filaments alternate with deeper cloud banks above the treeline.
    float baseT=(64-origin.y)/slope;
    float lo=max(start,max(100,min(baseT,topT)));
    float hi=min(3500,max(baseT,topT));
    float limit=min(finish,hi);
    if(limit>lo && clearAir>.001){
     // Anchor intervals to the ray so a branch in front of a mountain
     // receives exactly the same intervening fog as the mountain.
     float stride=(hi-lo)*.125;
     [unroll] for(int k=0;k<8;k++){
      float3 pt=origin+ray*(lo+(k+.5)*stride);
      float2 flow=pt.xz*.00033+wind;
      float2 low=banks(flow);
      float2 wisp=banks(flow*3.2+low*.075+wind+float2(.0009,-.0017)*pt.y);
      float baseHeight=142+165*(low.y-.5)+43*(wisp.x-.5);
      float thickness=26+52*low.x;
      float lower=1-smoothstep(0,thickness,abs(pt.y-baseHeight));
      float higher=1-smoothstep(0,76,abs(pt.y-(326+165*(low.x-.5)+58*(wisp.y-.5))));
      float2 density=smoothstep(.545,.79,low+.34*(wisp-.5));
      float heightFade=smoothstep(64,102,pt.y)*(1-smoothstep(408,490,pt.y));
      float portion=clamp(limit-lo-k*stride,0,stride);
      scatter+=dot(density,float2(lower,higher*.72))*portion*.00078*heightFade;
     }
    }
    float mist=1-exp(-strength);
    float cloud=(1-exp(-scatter))*clearAir*.53;
    float3 glow=unity_FogColor.rgb*lerp(1.24,1.69,_Night);
    float facing=saturate(dot(ray,_HollowSun));
    float3 lit=lerp(float3(.59,.71,.86),float3(1.04,.79,.54),_HollowDusk);
    lit*=.83+.55*facing*facing+.31*smoothstep(180,560,origin.y);
    return half4(glow*mist+lit*cloud*(1-mist),1-(1-mist)*(1-cloud)*(1-shade));
   }
   ENDHLSL
  }
 }
}
