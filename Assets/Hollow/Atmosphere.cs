using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hollow
{
    /// <summary>Per-scene sky noise, wind waves, fog layer and lake reflection.</summary>
    [DefaultExecutionOrder(5000)]
    public sealed class Atmosphere : MonoBehaviour
    {
        public bool reflections = true;
        Texture2D noise, slopes;
        Camera mirror, eye;
        RenderTexture lake;
        Material veil;
        GameObject fog;
        VolumeProfile grade;
        ColorAdjustments balance;
        Bloom bloom;
        MeshRenderer mistRenderer;

        void Awake()
        {
            eye=Camera.main;
            if(!eye) return;
            var urp=eye.GetUniversalAdditionalCameraData();
            // Stop non-finite pixels before bloom can spread a single hot pixel across the view.
            urp.stopNaN=true;
            urp.requiresColorTexture=true;
            urp.requiresDepthTexture=true;
            // A scene-local override keeps the existing tonemapper and penumbra,
            // with a gentler curve for the lamps after sundown.
            var volume=gameObject.AddComponent<Volume>();
            volume.isGlobal=true;
            volume.priority=5;
            grade=ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile=grade;
            balance=grade.Add<ColorAdjustments>();
            bloom=grade.Add<Bloom>();
            bloom.threshold.Override(1.19f);
            // Cap only the signal feeding bloom. Keep the original surface and exposure.
            bloom.clamp.Override(6f);
            noise=BuildNoise();
            slopes=BuildSlopes();
            Shader.SetGlobalTexture("_HollowNoise",noise);
            Shader.SetGlobalTexture("_HollowWaves",slopes);
            var shader=Resources.Load<Shader>("Inversion");
            if(shader)
            {
                veil=new Material(shader);
                fog=GameObject.CreatePrimitive(PrimitiveType.Quad);
                fog.name="Lake inversion";
                fog.layer=4;
                fog.GetComponent<Collider>().enabled=false;
                fog.transform.SetParent(eye.transform,false);
                fog.transform.localPosition=Vector3.forward;
                var mr=fog.GetComponent<MeshRenderer>();
                mistRenderer=mr;
                mr.sharedMaterial=veil;
                mr.shadowCastingMode=ShadowCastingMode.Off;
                mr.receiveShadows=false;
                mr.allowOcclusionWhenDynamic=false;
            }
            // An ordinary earlier URP camera with a texture target avoids nested render calls.
            lake=new RenderTexture(768,432,24,RenderTextureFormat.ARGBHalf)
            {
                name="Mere • reflection",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
            };
            lake.Create();
            mirror=new GameObject("Lake mirror").AddComponent<Camera>();
            mirror.targetTexture=lake;
            mirror.depth=eye.depth-5;
            mirror.clearFlags=CameraClearFlags.Skybox;
            mirror.useOcclusionCulling=false;
            mirror.allowMSAA=false;
            mirror.allowHDR=true;
            var settings=mirror.GetUniversalAdditionalCameraData();
            settings.renderShadows=false;
            settings.requiresDepthTexture=false;
            settings.requiresColorTexture=false;
            settings.renderPostProcessing=false;
            settings.volumeLayerMask=0;
            Shader.SetGlobalTexture("_MereMirror",lake);
        }

        void LateUpdate()
        {
            if(!eye || !mirror) return;
            Transform t=eye.transform;
            balance.postExposure.Override(Mathf.Lerp(.28f,-.06f,Weather.Night));
            balance.contrast.Override(Mathf.Lerp(12f,4f,Weather.Night));
            balance.saturation.Override(Mathf.Lerp(-3f,1f,Weather.Night));
            bloom.intensity.Override(Mathf.Lerp(.1f,.23f,Weather.Night));
            if(mistRenderer)mistRenderer.enabled=!eye.orthographic;
            mirror.enabled=reflections && eye.isActiveAndEnabled && !eye.orthographic &&
                t.position.y>.05f && t.position.y<550 && t.forward.y<.66f;
            Shader.SetGlobalFloat("_MereReflect",mirror.enabled ? 1 : 0);
            if(!mirror.enabled) return;
            mirror.cullingMask=eye.cullingMask & ~(1<<4);
            mirror.aspect=eye.aspect;
            mirror.nearClipPlane=eye.nearClipPlane;
            mirror.farClipPlane=eye.farClipPlane;
            mirror.fieldOfView=Mathf.Min(148,eye.fieldOfView*1.08f);
            var plane=Vector3.up;
            // Negating the reflected up vector keeps a right-handed basis. The VP
            // projection in Mere.shader maps each water point into the inverted view.
            mirror.transform.SetPositionAndRotation(Vector3.Reflect(t.position,plane),
                Quaternion.LookRotation(Vector3.Reflect(t.forward,plane),-Vector3.Reflect(t.up,plane)));
            mirror.ResetProjectionMatrix();
            Matrix4x4 view=mirror.worldToCameraMatrix;
            Vector3 normal=view.MultiplyVector(plane);
            float distance=-Vector3.Dot(view.MultiplyPoint(Vector3.down*.025f),normal);
            mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,distance));
            Shader.SetGlobalMatrix("_MereMirrorVP",mirror.projectionMatrix*view);
        }

        static Texture2D BuildNoise()
        {
            var random=new System.Random(3235);
            const int side=256;
            var values=new byte[side*side*4];
            random.NextBytes(values);
            // Keep RG for lookup noise. BA cache independent, periodic octave sums
            // for the moving fog. No runtime baking or additional render targets.
            for(int y=0;y<side;y++)
            for(int x=0;x<side;x++)
            for(int ch=0;ch<2;ch++)
            {
                float total=0,weight=1,sum=0;
                for(int step=32;step>=1;step/=2)
                {
                    int x0=x-x%step, y0=y-y%step;
                    int x1=(x0+step)%side, y1=(y0+step)%side;
                    float u=(float)(x-x0)/step, v=(float)(y-y0)/step;
                    u=u*u*(3-2*u); v=v*v*(3-2*v);
                    float a=Mathf.Lerp(values[4*(y0*side+x0)+ch],values[4*(y0*side+x1)+ch],u);
                    float b=Mathf.Lerp(values[4*(y1*side+x0)+ch],values[4*(y1*side+x1)+ch],u);
                    total+=Mathf.Lerp(a,b,v)*weight;
                    sum+=weight;
                    weight*=.62f;
                }
                values[4*(y*side+x)+2+ch]=(byte)Mathf.Clamp(128+1.42f*(total/sum-128),0,255);
            }
            var tex=new Texture2D(side,side,TextureFormat.RGBA32,true,true)
                {name="Sky • continuous noise",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
            tex.SetPixelData(values,0);
            tex.Apply(true,true);
            return tex;
        }

        // A small tileable directional wave spectrum. Store slopes rather than height so
        // independently travelling ripples can superpose in the fragment shader.
        static Texture2D BuildSlopes()
        {
            const int size=256;
            var field=new Vector2[size*size];
            var table=new float[size];
            var random=new System.Random(5237);
            for(int k=0;k<size;k++)table[k]=Mathf.Sin(k*2*Mathf.PI/size);
            for(int i=0;i<42;i++)
            {
                int a=random.Next(-11,12),b=random.Next(3,30),phase=random.Next(size);
                var wave=new Vector2(a,b).normalized*(.094f/(1f+.027f*b));
                for(int y=0;y<size;y++)
                for(int x=0;x<size;x++)
                    field[y*size+x]+=wave*table[(a*x+b*y+phase)&(size-1)];
            }
            var pixels=new Color32[field.Length];
            for(int i=0;i<pixels.Length;i++)
                pixels[i]=new Color(.5f+.49f*field[i].x,.5f+.49f*field[i].y,0);
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                {name="Lake • wind spectrum",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4};
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat("_MereReflect",0);
            if(mirror) mirror.enabled=false;
            if(fog) fog.SetActive(false);
        }

        void OnEnable() {if(fog) fog.SetActive(true);}

        void OnDestroy()
        {
            if(grade)
            {
                Destroy(balance);
                Destroy(bloom);
                Destroy(grade);
            }
            if(mirror) { mirror.targetTexture=null; Destroy(mirror.gameObject); }
            if(lake) { lake.Release(); Destroy(lake); }
            if(fog) Destroy(fog);
            if(veil) Destroy(veil);
            if(slopes) Destroy(slopes);
            if(noise) Destroy(noise);
        }
    }
}

