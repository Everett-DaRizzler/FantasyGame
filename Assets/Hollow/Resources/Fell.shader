Shader "Embermere/Fell"
{
 Properties {  _grass ("grass",2D)="white"{}
 _rock ("rock",2D)="white"{}
 _floor ("floor",2D)="white"{}
 _dirt ("dirt",2D)="white"{}
 _cobbles ("cobbles",2D)="white"{}
 _alpine ("alpine",2D)="white"{}
 _snow ("snow",2D)="white"{}
 _floorN ("Duff relief",2D)="bump"{}
 _snowN ("Snow relief",2D)="bump"{}
 _grassN ("grassN",2D)="white"{}
 _rockN ("rockN",2D)="white"{}
 _cobblesN ("cobblesN",2D)="white"{}
 _dirtN ("dirtN",2D)="white"{}
 _BaseMap ("Atlas",2D)="white"{} _BaseColor("Base",Color)=(1,1,1,1) _Cutoff("Cutoff",Float)=0.5 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
 Pass {
 Tags { "LightMode"="UniversalForward" }
 Cull Back
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_grass);
 TEXTURE2D(_rock);
 TEXTURE2D(_floor);
 TEXTURE2D(_dirt);
 TEXTURE2D(_cobbles);
 TEXTURE2D(_alpine);
 TEXTURE2D(_snow);
 TEXTURE2D(_grassN);
 TEXTURE2D(_floorN);
 TEXTURE2D(_snowN);
 TEXTURE2D(_rockN);
 TEXTURE2D(_cobblesN);
 TEXTURE2D(_dirtN);
 TEXTURE2D(_BaseMap);
 SAMPLER(sampler_grass);
 #define TEX(t,p) SAMPLE_TEXTURE2D(t,sampler_grass,p)
 float _HollowRain,_Night;
 float3 _Boots, _KeeperFeet, _HartFeet;
 float contact(float3 d){
    float r=dot(d.xz,d.xz);
    return (1-smoothstep(.06,.39,abs(d.y)))*(.33*exp2(-6*r)+.35*exp2(-29*r));
 }
 struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; };
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float fog:TEXCOORD2; float2 uv:TEXCOORD3; };
 V vert(A i){
    V o; o.world=TransformObjectToWorld(i.p.xyz); o.pos=TransformWorldToHClip(o.world);
    o.fog=ComputeFogFactor(o.pos.z);o.n=TransformObjectToWorldNormal(i.n);
    o.uv=i.uv;o.c=i.c;return o;
 }
 half4 frag(V i):SV_Target{
    float3 w=i.world,n=normalize(i.n);
    float3 eye=normalize(_WorldSpaceCameraPos-w);
    Light sun=GetMainLight(TransformWorldToShadowCoord(w));
    float wet=_HollowRain;
    float3 emissive=0;
    float gloss=.025;
    float3 albedo;
     float2 p=w.xz;
    // Shared low frequency UV variation breaks up aligned repeats without bending paving.
    float2 masonryUV=p*.29;
    float2 warp=TEX(_floor,p*.0093).rg-.13;
    p+=clamp(warp,-.18,.25)*.37;
    float3 b=pow(abs(n),4);
    b/=max(.001,b.x+b.y+b.z);
    float3 crag=TEX(_rock,w.zy*.065).rgb*b.x+TEX(_rock,p*.065).rgb*b.y+TEX(_rock,w.xy*.065).rgb*b.z;
    crag=lerp(crag,crag.ggg,.65)*float3(.81,.94,1.07);
    float2 turn=mul(float2x2(.76,.65,-.65,.76),p);
    float3 meadow=TEX(_grass,p*.30).rgb*float3(.53,.91,.59);
    float patchwork=smoothstep(.045,.23,TEX(_floor,turn*.025).r);
    meadow=lerp(meadow,TEX(_grass,turn*.157).rgb*float3(.85,.95,.67),.67*patchwork);
    float macro=TEX(_alpine,p*.012).g;
    float broad=TEX(_rock,p*.0027).g;
    float3 herb=meadow*(.62+macro*2.4+broad*.53);
    float3 dirt=TEX(_dirt,p*.32).rgb;
    float gravel=smoothstep(.018,.25,TEX(_dirt,turn*.107).r);
    dirt=lerp(dirt,TEX(_dirt,turn*.56).rgb,.65*gravel);
    float3 duff=TEX(_floor,p*.25).rgb;
    float3 stones=TEX(_cobbles,masonryUV).rgb*float3(.83,.90,1);
    float3 snow=TEX(_snow,p*.08).rgb;
    float face=1-smoothstep(.60,.90,n.y+macro*.17);
    float scree=max(face,smoothstep(180,400,w.y+macro*140));
    float white=smoothstep(310,470,w.y+macro*230+broad*193+max(0,n.y-.66)*386-107);
    float drift=white*smoothstep(.16,.68,n.y+crag.g*.24);
    float edge=clamp((duff.r-.14)*1.16+(gravel-.5)*.26,-.31,.33);
    edge*=1-smoothstep(.35,.49,abs(i.c.r-.5))*smoothstep(.35,.49,abs(i.c.g-.5));
    float road=smoothstep(.22,.88,i.c.r+edge);
    float wear=TEX(_floor,p*.15).r;
    float ruts=1-smoothstep(.05,.23,abs(i.c.r-.73));
    dirt*=lerp(.38,1.04,smoothstep(.015,.21,wear))*float3(.88,.84,.82)*(1-.26*ruts);
    float paved=smoothstep(.085,.95,i.c.g+edge*.58+(stones.r-.12)*.26);
    float bank=1-smoothstep(.16,1.52,w.y+edge*.58);
    float3 grass=lerp(herb,duff*.63,i.c.b*.84);
    float apron=smoothstep(58,270,-p.x)*(1-smoothstep(90,380,abs(p.y)));
    float2 fieldUV=mul(float2x2(.96,.27,-.27,.96),p);
    float crop=smoothstep(.15,.85,sin(fieldUV.x*.083)*cos(fieldUV.y*.091)+.55);
    grass=lerp(grass,herb*float3(1.68,1.14,.72),crop*apron*.82);
    albedo=lerp(grass,crag*(.52+2.1*broad),scree);
    albedo=lerp(albedo,dirt*(1-bank*.31), max(bank,road));
    albedo=lerp(albedo,stones,paved);
    albedo=lerp(albedo,snow*1.22,drift);
    float3 r=UnpackNormal(TEX(_grassN,p*.30));
    float3 patchN=UnpackNormal(TEX(_grassN,turn*.157));
    patchN.xy=mul(float2x2(.76,-.65,.65,.76),patchN.xy);
    r=lerp(r,patchN,.67*patchwork);
    r=lerp(r,UnpackNormal(TEX(_floorN,p*.25)),i.c.b);
    float3 cliffN=UnpackNormal(TEX(_rockN,p*.065));
    float3 lateral=UnpackNormal(TEX(_rockN,w.zy*.065));
    float3 frontal=UnpackNormal(TEX(_rockN,w.xy*.065));
    r=lerp(r,cliffN,scree*b.y);
    n=normalize(n+scree*.65*(float3(0,lateral.y,lateral.x)*b.x+float3(frontal.x,frontal.y,0)*b.z));
    r=lerp(r,lerp(UnpackNormal(TEX(_dirtN,p*.32)),UnpackNormal(TEX(_dirtN,turn*.56)),gravel*.65),max(road,bank));
    r=lerp(r,UnpackNormal(TEX(_cobblesN,masonryUV)),paved);
    r=lerp(r,UnpackNormal(TEX(_snowN,p*.08)),drift);
    float cavity=saturate(.68+.36*r.z-.05*ruts);
    n=normalize(n+float3(r.x,0,r.y)*.85);
    float pool=wet*smoothstep(.85,.995,n.y)*smoothstep(.10,.18,TEX(_dirt,p*.09).g)*max(paved,road);
    n=normalize(lerp(n,float3(0,1,0),pool*.94));
    gloss=.009+wet*.12+pool*.48+.1*bank;
    emissive=pool*float3(.09,.13,.16)*pow(1-saturate(dot(eye,n)),3)*(1-.98*_Night);

    float3 sky=SampleSH(n);
    float3 lit=sky + sun.color * sun.shadowAttenuation * saturate(dot(n,sun.direction));
    float3 halfDir=normalize(eye+sun.direction);
    float3 spec=sun.color * sun.shadowAttenuation * pow(saturate(dot(n,halfDir)),46)*gloss;
    float3 col=albedo*lit*(1-.34*wet)*cavity*i.c.a+emissive+spec;
    float occlusion=max(contact(w-_Boots),max(contact(w-_KeeperFeet),contact((w-_HartFeet)*.8)));
    col*=1-occlusion;
    return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
