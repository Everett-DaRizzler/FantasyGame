Shader "Embermere/Mere" {
 SubShader {
  Tags { "Queue"="Transparent-100" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
  Pass {
   Tags { "LightMode"="UniversalForward" }
   Cull Off ZWrite On
   HLSLPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

   float _HollowRain, _Night, _MereReflect;
   TEXTURE2D(_HollowWaves);
   SAMPLER(sampler_HollowWaves);
   TEXTURE2D(_HollowNoise);
   SAMPLER(sampler_HollowNoise);
   TEXTURE2D(_MereMirror);
   SAMPLER(sampler_MereMirror);
   float4x4 _MereMirrorVP;
   struct V { float4 p:SV_POSITION; float3 world:TEXCOORD0; };
   V vert(float4 p:POSITION) {
    V o;
    o.world=TransformObjectToWorld(p.xyz);
    o.p=TransformWorldToHClip(o.world);
    return o;
   }
   float2 waves(float2 p) {
    return SAMPLE_TEXTURE2D(_HollowWaves,sampler_HollowWaves,p).rg*2-1;
   }
   half4 frag(V i):SV_Target {
    float2 uv=GetNormalizedScreenSpaceUV(i.p);
    float2 p=i.world.xz;
    float t=_Time.y*(1+.42*_HollowRain);
    float3 ray=_WorldSpaceCameraPos-i.world;
    float dist=length(ray);
    float3 v=ray/max(dist,.0001);
    float depth=-TransformWorldToView(i.world).z;
    float floorDepth=LinearEyeDepth(SampleSceneDepth(uv),_ZBufferParams);
    float column=max(0,floorDepth-depth);

    float2 patches=SAMPLE_TEXTURE2D(_HollowNoise,sampler_HollowNoise,p*.0016+t*float2(.0008,.0003)).ba;
    float gust=smoothstep(.24,.85,patches.x);
    float2 swell=waves(p*.009+float2(.001,-.007)*t);
    float2 ripple=waves(p*.078+float2(.018,-.033)*t+swell*.023);
    ripple+=waves(p.yx*.159+float2(-.016,.053)*t).yx*.65;
    ripple+=waves(p*.48+float2(.04,.085)*t)*(.47+_HollowRain*.65);
    ripple+=waves(p.yx*1.18+float2(.057,-.131)*t).yx*(.26+_HollowRain*.38);
    ripple*=lerp(.47,1.06,gust);
    ripple+=swell*.27;
    float2 slope=ripple*(.12+.094*_HollowRain)*lerp(1,.28,smoothstep(34,238,dist));
    float3 n=normalize(float3(slope.x,1,slope.y));
    float fres=.025+.975*pow(1-saturate(dot(n,v)),4.5);
    float3 r=reflect(-v,n);
    float4 proj=mul(_MereMirrorVP,float4(i.world,1));
    float2 q=.5+.5*proj.xy/max(.01,proj.w);
    float2 edge=saturate(22*min(q,1-q));
    float strength=_MereReflect*edge.x*edge.y*step(.01,proj.w);
    float2 facets=float2(dot(UNITY_MATRIX_V[0].xz,slope),dot(UNITY_MATRIX_V[2].xz,slope));
    q+=facets*float2(.12,-.38)*saturate(column*2);
    // The inverted mirror's last row by the far bank filters across the
    // oblique clip boundary into sky. Bias grazing views two texels inland.
    q.y+=.0046*smoothstep(170,620,dist)*(1-smoothstep(.025,.095,v.y));
    float3 ambient=lerp(float3(.13,.235,.32),unity_FogColor.rgb,1-smoothstep(0,.75,r.y));
    ambient=lerp(ambient,float3(.013,.024,.04),_Night);
    float3 reflected=lerp(ambient,SAMPLE_TEXTURE2D(_MereMirror,sampler_MereMirror,saturate(q)).rgb,strength);

    float2 bend=uv+facets*.055*saturate(column);
    float behind=LinearEyeDepth(SampleSceneDepth(bend),_ZBufferParams);
    float3 bottom=SampleSceneColor(behind>depth?bend:uv);
    float3 transmission=exp(-column*float3(.85,.39,.29));
    Light key=GetMainLight(TransformWorldToShadowCoord(i.world));
    float3 medium=lerp(float3(.021,.164,.137),float3(.006,.095,.128),smoothstep(0,14,column));
    medium*=.76+.51*patches.y;
    medium*=lerp(1,.54,_HollowRain)*lerp(1,.066,_Night)*(.56+.44*key.shadowAttenuation);
    float3 water=lerp(medium,bottom*float3(.72,.91,.98),transmission);
    float glint=pow(saturate(dot(r,key.direction)),680);
    float3 c=lerp(water,reflected,.117+.815*fres);
    c+=key.color*key.shadowAttenuation*(glint*2.1+pow(glint,5)*3.85);
    return half4(MixFog(c,ComputeFogFactorZ0ToFar(depth)),1);
   }
   ENDHLSL
  }
 }
}

