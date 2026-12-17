using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // The ferry remains moored across the lake until the keeper's light returns.
    public sealed class Crossing : MonoBehaviour
    {
        Transform ferry, brassSun;
        Light glow;
        float progress;
        const int Wood=0, Hemp=1, Iron=2, Sailcloth=3, Trim=4, Tar=5, Gilt=6;
        readonly List<Material> palette=new();
        readonly List<Mesh> meshes=new();
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

        public void Init(){
            foreach(string key in new[]{"wood","rope","iron"})palette.Add(Surface.Mat(key));
            palette.Add(new Material(Surface.Mat("linen")){color=new Color(.15f,.4f,.32f)});
            palette.Add(new Material(palette[Iron]){color=new Color(.91f,.68f,.36f)});
            palette.Add(new Material(palette[Wood]){color=new Color(.44f,.37f,.33f)});
            var gilt=new Material(Resources.Load<Material>("ValleyGlow")){color=new Color(1,.62f,.15f)};
            gilt.EnableKeyword("_EMISSION");
            gilt.SetColor("_EmissionColor",new Color(2.4f,.86f,.13f));
            palette.Add(gilt);
            var boat=new Harbour.Kit(null,palette,meshes);
            Hull(boat);
            Rig(boat);
            ferry=boat.Finish("Last ferry");
            var pendant=new Harbour.Kit(null,palette,meshes);
            pendant.Oval(Gilt,Vector3.zero,Quaternion.identity,new(.073f,.073f,.05f),32);
            pendant.Grid(Trim,48,12,new(1,.15f),(u,v)=>
                (X*Cos(u*2*PI)+Y*Sin(u*2*PI))*(.094f+.013f*Cos(v*2*PI))+Z*(.014f*Sin(v*2*PI)));
            for(int i=0;i<16;i++){
                var axis=Quaternion.Euler(0,0,i*22.5f)*Y;
                float extent=i%4==0?.223f:i%2==0?.174f:.142f;
                pendant.Rod(Trim,axis*.062f,axis*.117f,.012f,.021f,8);
                pendant.Rod(i%2==0?Gilt:Trim,axis*.117f,axis*extent,.021f,.001f,8);
            }
            brassSun=pendant.Finish("Brass Sun");
            glow=brassSun.gameObject.AddComponent<Light>();
            glow.range=4;glow.intensity=2.5f;glow.color=new Color(1,.57f,.19f);
            brassSun.gameObject.SetActive(false);
        }

        // A double-ended clinker hull. Each strake laps its neighbour, with
        // separate inner faces and a capped sheer. The origin is the waterline.
        static void Hull(Harbour.Kit k){
            Vector3 At(float t,float v,int s,float inset=0){
                float beam=(1.13f-1.09f*t*t)*(.24f+.76f*Sin(v*1.41f));
                return new(s*Max(.018f,beam-inset),-.37f+v*1.05f+.3f*t*t,t*(2.66f+.51f*v));
            }
            k.Rod(Tar,-Z*2.78f-Y*.34f,Z*2.78f-Y*.34f,.145f,.145f,10);
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<9;j++){
                    int m=j==7||j<3?Tar:Wood;
                    k.Grid(m,36,2,new(6,.14f),(u,v)=>
                        At(s*(1-2*u),(j+v)/9,s,-.018f*(1-v)));
                    k.Grid(Tar,36,1,new(6,.035f),(u,v)=>
                        At(s*(2*u-1),j/9f,s,-.018f+.064f*v));
                }
                k.Grid(Wood,36,9,new(6,1),(u,v)=>At(s*(2*u-1),v,s,.045f));
                for(int i=-17;i<=16;i++){
                    float t=i/17f;
                    var a=At(t,1,s);
                    k.Rod(Tar,a,At(t+1/17f,1,s),.064f,.064f,10);
                    if(i%2!=0)continue;
                    for(int j=4;j<9;j++){
                        var rib=At(t,j/9f,s,.078f);
                        k.Rod(Wood,rib,At(t,(j+1)/9f,s,.078f),.047f,.047f,6,false);
                        var pin=At(t,(j+.23f)/9f,s);
                        k.Rod(Iron,pin,pin+s*X*.028f,.017f,.013f,8);
                    }
                }
                k.Rod(Tar,At(s,0,1)-Y*.08f,At(s,1,1)+Y*.19f,.12f,.089f,12);
                k.Rod(Trim,At(s,1,1)+Y*.137f,At(s,1,1)+Y*.21f,.098f,.091f,14);
                k.Rod(Trim,At(s,1,1)-Y*.005f,At(s,1,1)+Y*.03f,.101f,.101f,14);
            }
            for(int i=-12;i<=12;i++){
                float t=i*.077f;
                var a=At(t,.535f,1);
                k.Box(Wood,new(0,a.y,a.z),new(a.x*2,.054f,.22f));
                if(i%4==0){
                    var b=At(t,.79f,1,.04f);
                    k.Box(Wood,new(0,b.y,b.z),new(b.x*2,.089f,.286f));
                }
            }
            k.Coil(new(-.27f,.24f,.48f),.263f,.018f,6);
            k.Rod(Iron,new(0,.66f,2.68f),new(0,1.16f,2.68f),.06f,.041f,12);
            k.Oval(Gilt,new(0,1.25f,2.68f),Quaternion.identity,new(.076f,.113f,.076f),18);
            k.Rod(Trim,new(0,1.34f,2.68f),new(0,1.409f,2.68f),.122f,.037f,16);
        }

        static void Rig(Harbour.Kit k){
            k.Rod(Wood,Y*.16f,Y*5.69f,.123f,.058f,18);
            k.Rod(Wood,Y*5-X*1.87f+Z*.16f,Y*5+X*1.87f+Z*.16f,.062f,.056f,14);
            k.Coil(Y*.57f,.119f,.016f,6,Hemp,.03f);
            k.Coil(Y*5.27f,.069f,.013f,5,Hemp,.026f);
            k.Oval(Trim,Y*5.7f,Quaternion.identity,new(.098f,.104f,.098f));
            Vector3 Cloth(float u,float v){
                float a=2*u-1;
                float billow=Sin(PI*v);
                return new(a*(1.64f-.15f*billow-.07f*v),
                    1.53f+3.4f*v-.18f*(1-a*a)*(1-v),
                    .169f+billow*(.59f-.41f*a*a)+.047f*(1-v)+
                    .024f*Sin(54*u+v*3)*(.37f+.63f*billow));
            }
            k.Grid(Sailcloth,54,22,new(3.2f,3.5f),Cloth);
            k.Grid(Sailcloth,54,22,new(3.2f,3.5f),(u,v)=>Cloth(1-u,v));
            for(int j=0;j<2;j++){
                int s=j*2-1;
                k.Cord(Y*5.38f+Z*.052f,Cloth(j,1),.015f,.046f);
                k.Cord(Y*5.32f-Z*.045f,new(s*.99f,.68f,-.9f),.018f,.051f);
                k.Cord(Y*5.36f,new(0,1,s*3.15f),.016f,.046f,14);
                k.Cord(Cloth(j,0),new(s*.81f,.77f,-1.58f),.018f,.093f);
                for(int i=0;i<22;i++){
                    float a=i/22f,b=(i+1)/22f;
                    k.Rod(Hemp,Cloth(j,a),Cloth(j,b),.019f,.019f,6,false);
                    k.Rod(Hemp,Cloth(a,j),Cloth(b,j),.016f,.016f,6,false);
                }
            }
            for(int i=0;i<=12;i++){
                float u=i/12f;
                var point=Cloth(u,1);
                k.Rod(Hemp,point-Y*.029f,point+Y*.13f,.015f,.015f,7);
                if(i==0||i==12)continue;
                for(int j=0;j<22;j++)
                    k.Rod(Sailcloth,Cloth(u,j/22f),Cloth(u,(j+1)/22f),.009f,.009f,6,false);
            }
        }

        void OnDestroy(){
            if(ferry)Destroy(ferry.gameObject);
            if(brassSun)Destroy(brassSun.gameObject);
            foreach(var mesh in meshes)Destroy(mesh);
            for(int i=3;i<palette.Count;i++)Destroy(palette[i]);
        }
        public void Sail(bool lit,bool reward,Transform player,Camera cam){
            float t=Time.time;
            progress=lit?Mathf.MoveTowards(progress,1,Time.deltaTime/103f):0;
            ferry.position=Vector3.Lerp(new Vector3(975,0,372),new Vector3(31.6f,0,40),Mathf.SmoothStep(0,1,progress))+Vector3.up*(.048f*Mathf.Sin(t*1.65f));
            ferry.rotation=Quaternion.Euler(Mathf.Sin(t*.83f),Mathf.Lerp(246,180,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.93f,1,progress)))+Mathf.Sin(t*.41f)*3,2*Mathf.Sin(t*.71f));
            if(brassSun.gameObject.activeSelf!=reward)brassSun.gameObject.SetActive(reward);
            if(!reward)return;
            brassSun.position=player.position+cam.transform.right*.84f+Vector3.up*(1.7f+.13f*Mathf.Sin(t*2.2f));
            brassSun.rotation=cam.transform.rotation*Quaternion.Euler(0,0,t*30);
        }
    }
}
