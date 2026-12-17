Shader "Embermere/Hearth"
{
    Properties {
        _wood("Oak",2D)="white"{}
        _woodN("Oak normal",2D)="bump"{}
        _iron("Iron",2D)="white"{}
        _ironN("Iron normal",2D)="bump"{}
        _stone("Stone",2D)="white"{}
        _stoneN("Stone normal",2D)="bump"{}
        _linen("Linen",2D)="white"{}
        _linenN("Linen normal",2D)="bump"{}
        _BaseMap("Base",2D)="white"{}
        _BaseColor("Color",Color)=(1,1,1,1)
        _Cutoff("Cutoff",Float)=0.5
    }
    SubShader {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../Lantern.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_wood); TEXTURE2D(_woodN); SAMPLER(sampler_wood);
            TEXTURE2D(_iron); TEXTURE2D(_ironN);
            TEXTURE2D(_linen); TEXTURE2D(_linenN);
            TEXTURE2D(_stone); TEXTURE2D(_stoneN);
            struct A { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; float4 t:TANGENT; float2 uv:TEXCOORD0; };
            struct V {
                float4 pos:SV_POSITION; float3 world:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR;
                float2 uv:TEXCOORD2; float3 t:TEXCOORD3; float3 p:TEXCOORD4; float fog:TEXCOORD5;
            };
            V vert(A v) {
                V o;
                o.p=v.p.xyz;
                if(abs(v.c.a*255-6)<.25) {
                    float wave=_Time.y*7+o.p.x*17+o.p.z*28;
                    o.p.x+=v.uv.y*.143*sin(wave+v.uv.y*18);
                    o.p.y+=v.uv.y*.207*sin(1.4*wave);
                }
                o.world=TransformObjectToWorld(o.p);
                o.pos=TransformWorldToHClip(o.world);
                o.fog=ComputeFogFactor(o.pos.z);
                o.n=TransformObjectToWorldNormal(v.n);
                o.t=TransformObjectToWorldDir(v.t.xyz);
                o.c=v.c; o.uv=v.uv;
                return o;
            }
            half4 frag(V i):SV_Target {
                float3 tint=i.c.rgb*i.c.rgb;
                int id=(int)round(i.c.a*255);
                // Preserve the grain on flat caps such as a butcher's block.
                if(abs(i.n.y)>.995 && id==0)i.uv=i.p.xz*.72;
                float2 dx=ddx(i.uv),dy=ddy(i.uv);
                #define TILE(t) SAMPLE_TEXTURE2D_GRAD(t,sampler_wood,i.uv,dx,dy)
                float relief;
                float3 bump;
                if(id==1) { relief=.49+TILE(_iron).g*1.85; bump=UnpackNormal(TILE(_ironN)); }
                else if(id==2) { relief=.36+TILE(_stone).g*2.35; bump=UnpackNormal(TILE(_stoneN)); }
                else if(id==3) { relief=.48+TILE(_linen).g*1.38; bump=UnpackNormal(TILE(_linenN)); }
                else { relief=.28+TILE(_wood).g*4.1; bump=UnpackNormal(TILE(_woodN)); }
                float3 n=normalize(i.n+.43*(bump.x*i.t+bump.y*cross(i.n,i.t)));
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 view=normalize(_WorldSpaceCameraPos-i.world);
                float3 lit=SampleSH(n)+sun.color*sun.shadowAttenuation*saturate(dot(n,sun.direction));
                float3 l=TransformObjectToWorldDir(float3(0,2.57,0)-i.p,false);
                float3 amber=float3(1,.57,.26)*(5.2/(2.13+dot(l,l)));
                float glow=saturate(dot(n,normalize(l)));
                float spec=pow(saturate(dot(n,normalize(normalize(l)+view))),30);
                float floorAO=lerp(.38,1,smoothstep(0,.56,i.p.y));
                if(i.p.z< -3) floorAO=1;
                float3 result=(tint*relief*(lit+amber*(.32+glow)+.066)+amber*spec*(id==1?.68:.048))*floorAO;
                if(id==4)result=tint*1.04*WickVisibility(i.world);
                if(id==6) {
                    float rim=abs(dot(n,view));
                    float hot=saturate(rim*.95-i.uv.y*2.65+.31*sin(i.p.x*18+_Time.y*6));
                    result=lerp(float3(.72,.042,.004),float3(3,.87,.077),hot);
                }
                if(id==5)result=tint*.86;
                return half4(MixFog(result,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
