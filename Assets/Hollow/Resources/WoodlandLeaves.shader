Shader "Embermere/Woodland"
{
    Properties {
        _Spray("Twigs",2D)="white"{}
        _Bark("Bark",2D)="gray"{}
        [Normal] _BarkN("Bark relief",2D)="bump"{}
        _Stone("Granite",2D)="gray"{}
    }
    SubShader {
        Tags{"RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout"}
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_Spray); SAMPLER(sampler_Spray);
        TEXTURE2D(_Bark); SAMPLER(sampler_Bark);
        TEXTURE2D(_BarkN); SAMPLER(sampler_BarkN);
        TEXTURE2D(_Stone); SAMPLER(sampler_Stone);
        float _HollowRain, _Night;
        struct Attr{
            float3 p:POSITION;
            float3 n:NORMAL;
            half4 col:COLOR;
            float4 uv:TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Vary{
            float4 pos:SV_POSITION;
            float3 w:TEXCOORD0;
            half3 n:TEXCOORD1;
            half4 col:COLOR;
            float3 uv:TEXCOORD2;
            float fog:TEXCOORD3;
        };
        Vary plant(Attr v){
            UNITY_SETUP_INSTANCE_ID(v);
            Vary o;
            float3 p=TransformObjectToWorld(v.p);
            float3 seed=GetObjectToWorldMatrix()._m03_m13_m23;
            float rand=frac(dot(seed.xz,float2(.1597,.317)));
            float gust=sin(_Time.y*1.71+p.z*.77+p.x*.33)+.47*sin(_Time.y*3.6+p.x*1.15);
            p.xz+=v.uv.w*gust*float2(.08,.04)*(1+_HollowRain);
            o.w=p;
            o.pos=TransformWorldToHClip(p);
            o.n=TransformObjectToWorldNormal(v.n);
            o.uv=v.uv.xyz;
            o.col=v.col;
            o.col.rgb*=lerp(half3(.78,.87,.86),half3(1.11,1.08,1.07),rand);
            if(v.uv.z<.5 && v.uv.z>.1)o.col.rgb*=lerp(half3(.65,.96,.74),half3(1.1,.85,.75),rand);
            if(v.uv.z<.1)o.col.rgb*=lerp(half3(.8,.96,1.09),half3(1.08,1.05,.91),rand);
            if(v.uv.z>3.5 && seed.x< -220 && seed.z>155)o.col.rgb*=half3(.65,.75,.71);
            o.fog=ComputeFogFactor(o.pos.z);
            return o;
        }
        half4 spray(float3 uv){
            half4 s=SAMPLE_TEXTURE2D_BIAS(_Spray,sampler_Spray,uv.xy,-.48);
            clip(s.a-lerp(.3,.385,step(.5,uv.y)));
            return s;
        }
        ENDHLSL

        Pass {
            Tags{"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex plant
            #pragma fragment shade
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            half4 shade(Vary i):SV_Target{
                float3 n=normalize(i.n);
                half3 c=SRGBToLinear(i.col.rgb);
                float kind=i.uv.z;
                if(kind<.5) c*=spray(i.uv).rgb;
                else if(kind<2.5) {
                    float2 uv=i.uv.xy*(kind<1.5?float2(.61,.58):float2(.49,1.28));
                    half3 tex=SAMPLE_TEXTURE2D(_Bark,sampler_Bark,uv).rgb;
                    half3 relief=UnpackNormal(SAMPLE_TEXTURE2D(_BarkN,sampler_BarkN,uv));
                    float3 tangent=cross(n,float3(0,1,0));
                    n=normalize(n+(tangent*relief.x+cross(tangent,n)*relief.y)*.66);
                    if(kind<1.5)c*=tex*1.87;
                    else {
                        float2 scarUV=i.uv.xy*float2(2.9,13)+float2(tex.g*1.9,tex.r*2.3);
                        float fleck=frac(sin(dot(floor(scarUV),float2(43.24,76.43)))*314.8);
                        float2 d=(frac(scarUV)-.5)*float2(1,1.77);
                        half bark=smoothstep(.23,.55,length(d)+tex.r*.43);
                        c*=lerp(half3(.12,.091,.068),saturate(.49+tex*1.74),fleck>.77?bark:1);
                    }
                }
                else if(kind<3.5){
                    half3 stone=SAMPLE_TEXTURE2D(_Stone,sampler_Stone,i.uv.xy).rgb;
                    c*=lerp(stone,dot(stone,half3(.23,.62,.15)).xxx,.65)*half3(.87,1,1.1);
                }
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half sun=saturate(dot(n,l.direction));
                half flexible=(kind<.5||kind>3.5)?1:0;
                sun=lerp(sun,.23+.74*abs(dot(n,l.direction)),flexible);
                half3 sky=lerp(half3(.24,.32,.44),half3(.49,.6,.75),saturate(n.y*.7+.3));
                sky*=lerp(1,.056,_Night);
                half3 col=c*(sky*(1-.31*_HollowRain)+sun*l.shadowAttenuation*l.color);
                float3 eye=SafeNormalize(_WorldSpaceCameraPos-i.w);
                half through=saturate(dot(-eye,l.direction));
                col+=c*l.color*l.shadowAttenuation*(.6*flexible*through*through*through);
                half sheen=pow(saturate(dot(n,SafeNormalize(eye+l.direction))),24);
                col+=sheen*(.011+.075*_HollowRain)*sun*l.shadowAttenuation*l.color;
                col*=1-.25*_HollowRain;
                col=lerp(col,col*float3(.54,.57,.69),smoothstep(120,730,distance(_WorldSpaceCameraPos,i.w)));
                #ifdef UNITY_COLORSPACE_GAMMA
                    col=LinearToSRGB(col);
                #endif
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
        Pass {
            Tags{"LightMode"="ShadowCaster"}
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex castPlant
            #pragma fragment silhouette
            #pragma multi_compile_instancing
            float3 _LightDirection;
            Vary castPlant(Attr v){
                Vary o=plant(v);
                o.pos=TransformWorldToHClip(ApplyShadowBias(o.w,o.n,_LightDirection));
                return o;
            }
            half4 silhouette(Vary i):SV_Target{
                if(i.uv.z<.5) spray(i.uv);
                return 0;
            }
            ENDHLSL
        }
    }
}

