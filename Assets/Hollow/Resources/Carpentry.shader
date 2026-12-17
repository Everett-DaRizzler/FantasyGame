Shader "Embermere/Carpentry"
{
 Properties {  _wood ("wood",2D)="white"{}
 _stone ("stone",2D)="white"{}
 _roof ("roof",2D)="white"{}
 _plaster ("plaster",2D)="white"{}
 _woodN ("Wood normal",2D)="bump"{}
 _stoneN ("Stone normal",2D)="bump"{}
 _roofN ("Slate normal",2D)="bump"{}
 _plasterN ("Plaster normal",2D)="bump"{}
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
 #include "../Lantern.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_woodN); TEXTURE2D(_stoneN); TEXTURE2D(_roofN); TEXTURE2D(_plasterN);
 TEXTURE2D(_wood);
 TEXTURE2D(_stone);
 TEXTURE2D(_roof);
 TEXTURE2D(_plaster);
 TEXTURE2D(_BaseMap);
 SAMPLER(sampler_wood); SAMPLER(sampler_BaseMap);
 #define TEX(t,p) SAMPLE_TEXTURE2D(t,sampler_wood,p)
 float _HollowRain,_Night;
 struct A { float4 p:POSITION; float4 t:TANGENT; float3 n:NORMAL; float4 c:COLOR; float2 uv:TEXCOORD0; };
 struct V { float4 pos:SV_POSITION; float3 world:TEXCOORD0; half3 n:TEXCOORD1; half4 c:COLOR; float fog:TEXCOORD2; float2 uv:TEXCOORD3; float3 t:TEXCOORD4; float3 grain:TEXCOORD5; };
 V vert(A i){
    V o; o.world=TransformObjectToWorld(i.p.xyz); o.pos=TransformWorldToHClip(o.world);
    o.fog=ComputeFogFactor(o.pos.z);o.n=TransformObjectToWorldNormal(i.n);
    o.uv=i.uv;o.c=i.c;
    o.t=TransformObjectToWorldDir(i.t.xyz);
    o.grain=float3(dot(i.p.xyz,i.t.xyz),dot(i.p.xyz,cross(i.t.xyz,i.n)),i.p.y);
    return o;
 }
 half4 frag(V i):SV_Target{
    float3 w=i.world,n=SafeNormalize(i.n);
    float3 eye=SafeNormalize(_WorldSpaceCameraPos-w);
    Light sun=GetMainLight(TransformWorldToShadowCoord(w));
    float indoor=smoothstep(.7,.95,i.c.g);
    float wet=_HollowRain*(1-indoor);
    float3 emissive=0;
    float gloss=.025;
    float3 albedo;
     int id=(int)floor(i.uv.x*8)+(int)floor(i.uv.y*4)*8;
    float2 p=i.grain.xy;
    float3 pigment=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
    bool wall=id>=4&&id<=7;
    bool masonry=id>=9&&id<=11;
    bool slate=id==8||id==26||id==27||id==15||id==30|| (id>=12&&id<=14);
    bool bronze=id==21||id==22||id==23;
    float2 st=p*(wall?.47:masonry?.34:slate?.18:.49);
    float2 dx=ddx(st),dy=ddy(st);
    #define MAP(tex) SAMPLE_TEXTURE2D_GRAD(tex,sampler_wood,st,dx,dy)
    float3 normal;
    float wear=TEX(_plaster,w.xz*.087+w.yy*float2(.021,.115)).r;
    if(wall){
       albedo=MAP(_plaster).rgb*float3(1.95,2.16,2.43)*lerp(float3(.66,.65,.68),pigment, .41)*1.61;
       normal=UnpackNormal(MAP(_plasterN));
    }else if(masonry){
       albedo=MAP(_stone).rgb*float3(1.03,1.17,1.42)*(id==9?.84:id==10?1.14:1.39);
       normal=UnpackNormal(MAP(_stoneN));
    }else if(slate){
       float grey=MAP(_roof).g;
       float tint=id==27||id==13?.71:id==30||id==14?1.24:1;
       albedo=grey*tint*(id>=12&&id<=14?float3(.54,.27,.16):float3(.32,.37,.435));
       normal=UnpackNormal(MAP(_roofN));
    }else{
       float3 timber=MAP(_wood).rgb;
       albedo=id<4?timber*lerp(.53,1.4,pigment.g*4):pigment*(.29+timber.g*3.84);
       if(id==17)albedo*=float3(.63,.72,.44);
       normal=UnpackNormal(MAP(_woodN));
    }
    albedo*=clamp(.72+wear*1.53,.71,1.28)*lerp(.62,1,smoothstep(.06,1.11,i.grain.z));
    // A missing tangent must not poison the HDR target.
    float3 t=SafeNormalize(i.t);
    float relief=bronze?.15:id==24?.04:masonry?.88:.66;
    n=SafeNormalize(n+relief*(normal.x*t+normal.y*cross(t,n)));
    float rim=pow(1-saturate(dot(n,eye)),4);
    bool lampGlass=id==24 && i.c.r>.5;
    if(lampGlass){
       // Frosted lamp panes diffuse the wick without the wet window glint.
       float core=exp(-abs(i.grain.z-1.77)*10);
       albedo=float3(.038,.025,.014);
       emissive=float3(1,.397,.094)*(.17+core*.96)*lerp(.29,1,_Night)*WickVisibility(w);
    }else if(id==24){
       // Uneven hand-blown glazing catches the sky and lintels differently on each floor.
       float3 ray=reflect(-eye,n);
       float distortion=(wear-.21)*.23+.028*sin(27*w.y+2.3*w.x+5*w.z);
       float reflection=smoothstep(-.11,.22,ray.y+distortion);
       float3 pane=lerp(float3(.011,.02,.025),float3(.135,.205,.305),reflection);
       albedo=pane*(.68+wear);
       float room=(.012+_Night*.205)*(.67+.33*sin(floor(w.y*1.4)+dot(w.xz,float2(.29,.47))));
       emissive=float3(1,.43,.11)*room*(.53+.47*_Night);
    }
    if(id==25)emissive=float3(.15,.42,.58)*.68;
    gloss=(bronze?.34:id==24?.27:.018)+.19*wet;
    if(lampGlass)gloss=.008;
    else if(bronze && i.c.r>.5)gloss=.06+.025*wet;
    if(!lampGlass)emissive+=rim*(.028*wet+(bronze?.032:0))*float3(.71,.8,1)*(1-.91*_Night);

    float3 sky=SampleSH(n);
    float3 lit=sky + sun.color * sun.shadowAttenuation * saturate(dot(n,sun.direction));
    float3 halfDir=SafeNormalize(eye+sun.direction);
    float3 spec=sun.color * sun.shadowAttenuation * pow(saturate(dot(n,halfDir)),46)*gloss;
    float3 lampPos=TransformObjectToWorld(float3(0,2.33,.36));
    float3 l=lampPos-w;
    float3 hearth=float3(1.0,.553,.243)*(.48+4.2*saturate(dot(n,SafeNormalize(l)))/(1+.56*dot(l,l)));
    lit=lerp(lit,sky*.57+hearth,indoor);
    float3 col=albedo*lit*(1-.26*wet)+emissive+spec*(1-indoor);
    return half4(MixFog(col,i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
}
