using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    /// <summary>Weathered quay and working fishing fleet. World coordinates are metres,
    /// alongshore is +Z and the lake surface is y=0. No external model dependencies.</summary>
    public sealed class Harbour : MonoBehaviour
    {
        const float Deck=1.13f;
        const int Wood=0, Stone=1, Rope=2, Iron=3, Canvas=4, Pitch=5, Oak=6, Straw=7,
            Lamp=8, Umber=9, Skin=10, Hair=11, Wool=12, Fish=13, Felt=14, Leather=15, Brass=16, Wick=17, WickBrass=18;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        readonly System.Random seed=new(417);
        readonly List<Material> mats=new();
        readonly List<Mesh> meshes=new();
        readonly List<Transform> boats=new();
        readonly List<Light> lights=new();

        float R(float lo,float hi)=>Lerp(lo,hi,(float)seed.NextDouble());

        public static void Build(){
            var port=new GameObject("Embermere • Fisher’s quay").AddComponent<Harbour>();
            port.Assemble();
        }

        void Tint(int source,int rgb,string label){
            var m=new Material(mats[source]){name=label};
            m.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            mats.Add(m);
        }

        void Assemble(){
            foreach(string key in new[]{"wood","stone","rope","iron","linen"}) mats.Add(Surface.Mat(key));
            Tint(Wood,0x695353,"Tarred strakes");
            Tint(Wood,0xb98b64,"Oiled elm");
            Tint(Rope,0xffdb93,"Willow cane");
            mats.Add(new Material(Resources.Load<Material>("ValleyGlow")){name="Wick",color=new Color(.26f,.16f,.06f)});
            mats[Lamp].EnableKeyword("_EMISSION");
            Tint(Canvas,0xd6a478,"Oiled apron");
            Tint(Canvas,0xcc9275,"Sunburn");
            Tint(Canvas,0x49362a,"Beard");
            Tint(Canvas,0x8b8875,"Net mender’s hood");
            Tint(Iron,0xd1dae2,"Silver scales");
            mats[Skin].SetTexture("_BaseMap",Texture2D.whiteTexture);
            mats[Skin].DisableKeyword("_NORMALMAP");
            mats.Add(new Material(Surface.Mat("wool")){color=new Color(.71f,.58f,.48f)});
            mats.Add(new Material(Surface.Mat("leather")){color=new Color(.59f,.41f,.34f)});
            Tint(Iron,0xe3ad6b,"Burnished lamp brass");
            // Separate small flames and their collars from the lighthouse materials.
            mats.Add(new Material(Resources.Load<Shader>("QuayWick")){name="Quay wick"});
            Tint(Iron,0x926637,"Weathered wick brass");
            mats[WickBrass].SetFloat("_Smoothness",.18f);
            mats[WickBrass].SetFloat("_Metallic",.36f);
            var wall=new Kit(this);
            wall.Box(Stone,new(-.82f,.15f,-2.5f),new(1.84f,1.92f,99));
            for(int z=-52;z<47;z++){
                wall.Box(Stone,new(-.12f,1.055f,z+.5f),new(.58f,.17f,.988f));
                if(z%3==0) wall.Rod(Pitch,new(.135f,-1,z),new(.135f,1.08f,z),.094f,.092f,9);
            }
            wall.Solid(new(-.85f,.15f,-2.5f),new(1.95f,1.94f,99));
            DryingRack(wall);
            wall.Finish("Granite seawall");
            Pier(-16,19,3.1f);
            Pier(0,23,3.65f);
            Pier(16,16,3.2f);
            Pier(40,29,4.6f);
            Yard();
            Inlet(); Watchlight();
        }

        // Two timber quays on piles with a skiff channel and a shared head landing.
        // Harbour light beside the outer pier. A tapering masonry drum supports
        // the octagonal gallery. The lamphouse remains a navigational landmark.
        void Watchlight(){
            var k=new Kit(this);
            Vector3 p=new(23.5f,Deck,28.5f);
            void Ring(int m,float bottom,float top,float r,float t,int n=48)
                =>k.Rod(m,p+Y*bottom,p+Y*top,r,t,n);
            Vector3 Ray(int i,int count=16)=>Quaternion.Euler(0,i*360f/count,0)*Z;
            Ring(Stone,-6,-.2f,4.68f,4.54f);
            Ring(Stone,-.2f,0,4.64f,4.57f);
            Ring(Stone,0,1.21f,3.02f,2.94f);
            Ring(Stone,1.21f,1.48f,3.02f,3);
            Ring(Stone,1.48f,14.05f,2.87f,1.94f);
            for(int i=0;i<4;i++){
                float y=1.54f+i*3.08f,r=2.96f-i*.229f;
                Ring(i==0?Oak:Stone,y,y+.14f,r,r-.04f);
                for(int j=0;j<4;j++){
                    float yaw=i%2==0?45+j*90:j*90;
                    var radial=Quaternion.Euler(0,yaw,0)*Z;
                    Vector3 sill=p+Y*(y+1.53f)+radial*(r-.17f);
                    k.Box(Pitch,sill,new(.51f,1.29f,.14f),yaw);
                    k.Box(Lamp,sill+radial*.073f,new(.22f,.92f,.043f),yaw);
                    k.Box(Stone,sill-Y*.64f,new(.75f,.17f,.38f),yaw);
                    k.Box(Oak,sill+radial*.1f,new(.5f,.087f,.07f),yaw);
                }
            }
            Ring(Iron,13.84f,14,2.11f,2.17f);
            Ring(Oak,14,14.37f,2.18f,2.93f);
            Ring(Pitch,14.37f,14.61f,3.06f,3.06f);
            Ring(Oak,14.61f,15.48f,1.93f,1.93f,16);
            Ring(Lamp,15.48f,17.83f,1.72f,1.72f,16);
            for(int i=0;i<16;i++){
                Vector3 a=Ray(i),b=Ray(i+1);
                k.Rod(Oak,p+a*1.92f+Y*13,p+a*2.88f+Y*14.38f,.16f,.17f,8);
                k.Rod(Oak,p+a*2.89f+Y*14.54f,p+a*2.89f+Y*15.61f,.076f,.076f,8);
                for(int j=0;j<2;j++)
                    k.Rod(Brass,p+a*2.89f+Y*(15+j*.54f),p+b*2.89f+Y*(15+j*.54f),.046f,.046f,8);
                k.Rod(Pitch,p+a*1.79f+Y*15.42f,p+a*1.79f+Y*17.94f,.098f,.107f,10);
                k.Rod(Brass,p+a*1.77f+Y*16.72f,p+b*1.77f+Y*16.72f,.045f,.045f,8);
            }
            Ring(Pitch,17.81f,18,2.12f,2.36f,16);
            for(int j=0;j<13;j++){
                float lo=j/13f,hi=(j+1)/13f;
                Ring(Iron,18+lo*3.25f,18+hi*3.25f,2.4f*(1-lo)+.13f,2.4f*(1-hi),16);
            }
            Ring(Brass,21.11f,22.39f,.097f,.04f);
            k.Oval(Brass,p+Y*21.38f,Quaternion.identity,Vector3.one*.186f,16);
            k.Box(Oak,p+Y*1.23f+Z*2.93f,new(1.39f,2.44f,.23f));
            for(int j=0;j<8;j++)k.Box(j%2==0?Wood:Oak,p+X*(j*.142f-.5f)+Y*1.1f+Z*3.06f,new(.135f,2.2f,.064f));

            k.Solid(p+Z*6.28f-Y*.15f,new(2.37f,.3f,5.84f));
            for(int j=0;j<20;j++){
                k.Box(Oak,p+Z*(4.48f+.236f*j)-Y*.07f,new(2.37f,.14f,.232f));
                if(j%6==0)for(int s=-1;s<=1;s+=2){
                    var leg=p+X*1.09f*s+Z*(4.55f+.236f*j);
                    k.Rod(Pitch,leg-Y*5.1f,leg+Y*.86f,.104f,.104f,12);
                    k.Solid(leg+Y*.41f,new(.21f,.87f,.21f));
                }
            }
            var light=k.Finish("The harbour lantern");
            var body=light.gameObject.AddComponent<CapsuleCollider>();
            body.center=p+Y*6;body.height=17.6f;body.radius=2.98f;
            var platform=new Mesh{name="Lantern landing"};
            var rim=new Vector3[49]; var fan=new int[48*3];
            rim[0]=p;
            for(int j=0;j<48;j++){
                rim[j+1]=p+Ray(j,48)*4.57f;
                fan[3*j+1]=j+1;
                fan[3*j+2]=(j+1)%48+1;
            }
            platform.vertices=rim;platform.triangles=fan;
            meshes.Add(platform);
            light.gameObject.AddComponent<MeshCollider>().sharedMesh=platform;
        }


        void Inlet(){
            var k=new Kit(this);
            void Landing(float x0,float x1,float z0,float z1){
                float span=x1-x0;
                int n=CeilToInt((z1-z0)/.265f);
                float step=(z1-z0)/n;
                var mid=new Vector3((x0+x1)/2,Deck-.128f,(z0+z1)/2);
                k.Solid(mid,new Vector3(span,.256f,z1-z0));
                for(int i=0;i<n;i++){
                    float z=z0+step*(i+.5f);
                    float split=x0+span*R(.37f,.66f);
                    k.Box(i%6==0?Oak:Wood,new((x0+split)*.5f,Deck-.06f,z),new(split-x0-.007f,.12f,step-.008f));
                    k.Box(i%5==0?Oak:Wood,new((x1+split)*.5f,Deck-.06f,z),new(x1-split-.007f,.12f,step-.008f));
                }
                for(float x=x0+.18f;x<x1;x+=2.42f){
                    k.Box(Pitch,new(x,.895f,mid.z),new(.29f,.31f,z1-z0));
                    for(float z=z0+.4f;z<z1;z+=4.2f)
                        k.Rod(Pitch,new(x,-3.3f,z),new(x,1.025f,z),.18f,.155f,12);
                }
            }
            Landing(-2.1f,3.42f,42.3f,89);
            Landing(10.58f,20.44f,42.3f,89);
            Landing(3.42f,10.58f,84.8f,89);
            Landing(2.2f,11.8f,89,97.5f);
            for(int side=-1;side<=1;side+=2){
                float x=7+side*3.76f;
                for(int i=0;i<10;i++){
                    var p=new Vector3(x,0,44.25f+i*4.32f);
                    k.Rod(Oak,p-Y*2.6f,p+Y*1.87f,.15f,.134f,16);
                    k.Rod(Iron,p+Y*1.72f,p+Y*1.79f,.142f,.145f,16);
                    k.Solid(p+Y*1.41f,new(.27f,.92f,.27f));
                    if(i%3==0)Lantern(k,p+Y*1.87f,true);
                    else k.Coil(p+Y*1.32f,.15f,.022f,4,Rope,.045f);
                    if(i==3||i==7)Barrel(k,p+Y*Deck+X*.67f*side);
                    if(i==5)Basket(k,p+Y*Deck+X*.65f*side,true);
                }
                for(int i=0;i<2;i++){
                    float z=49+16*i+(side>0?8:0);
                    var p=new Vector3(7+side*2.26f,0,z);
                    Skiff(p,false);
                    float post=44.25f+Round((z+2.42f-44.25f)/4.32f)*4.32f;
                    k.Cord(p+Z*2.41f+Y*.62f,new(7+side*3.76f,1.39f,post),.022f,.22f);
                }
            }
            // Mooring coils and cargo along the outer edges of the walks.
            foreach(float z in new[]{44.5f,54.4f,65.2f,76.5f,86.75f}){
                Barrel(k,new(13.36f,Deck,z));
                Barrel(k,new(-3.01f,1.10f,z+.22f));
                Basket(k,new(-1.82f,Deck,z-.23f),false);
                k.Coil(new(11.57f,Deck+.026f,z+.23f),.34f,.021f,6);
            }
            Basket(k,new(11.2f,Deck,.94f),true);
            k.Solid(new(11.2f,Deck+.2f,.94f),new(.64f,.4f,.55f));
            k.Finish("Herons’ Cut • the double quay");
        }

        void Update(){
            float t=Time.time,dark=Weather.Night;
            for(int i=0;i<boats.Count;i++){
                float p=t*1.4f+2.34f*i;
                var b=boats[i];
                var v=b.localPosition;
                v.y=.029f*Sin(p)+.013f*Sin(t*2.6f);
                b.localPosition=v;
                b.localRotation=Quaternion.Euler(2.3f*Sin(p*.83f),(v.z>42?90:0)+(i%2==0?1.5f:179),.49f*Sin(p));
            }

            float flame=(.025f+dark)*(.96f+.05f*Sin(t*7)+.035f*Sin(t*18));
            mats[Lamp].SetColor("_EmissionColor",new Color(2.7f,1.12f,.24f)*flame);
            float wick=SmoothStep(0,1,dark)*(.98f+.02f*Sin(t*6));
            mats[Wick].SetFloat("_Flame",.12f+.94f*wick);
            foreach(var l in lights){
                l.enabled=wick>.002f;
                l.intensity=.085f*wick;
            }
        }

        void OnDestroy(){
            foreach(var mesh in meshes)Destroy(mesh);
            for(int i=5;i<mats.Count;i++)Destroy(mats[i]);
        }

        // Multi-material batches. Keep a single transform per moving hull, a single
        // static batch per pier. Flat faces retain the tiny offsets between planks.
        internal sealed class Kit
        {
            readonly List<Material> palette;
            readonly List<Mesh> owned;
            readonly List<Vector3> verts=new();
            readonly List<Vector2> uv=new();
            readonly Dictionary<int,List<int>> slots=new();
            readonly Transform root;
            public Kit(Harbour port):this(port.transform,port.mats,port.meshes){}
            public Kit(Transform parent,List<Material> palette,List<Mesh> owned){
                this.palette=palette;
                this.owned=owned;
                root=new GameObject().transform;
                root.SetParent(parent,false);
            }
            public void Solid(Vector3 p,Vector3 size){
                var box=root.gameObject.AddComponent<BoxCollider>();
                box.center=p;box.size=size;
            }
            public Transform Finish(string title){
                root.name=title;
                var mesh=new Mesh{name=title};
                if(verts.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts);
                mesh.SetUVs(0,uv);
                var materials=new Material[slots.Count];
                mesh.subMeshCount=slots.Count;
                int slot=0;
                foreach(var pair in slots){
                    mesh.SetTriangles(pair.Value,slot,false);
                    materials[slot++]=palette[pair.Key];
                }
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                root.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
                return root;
            }
            public void Quad(int m,Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                if(!slots.TryGetValue(m,out var tri))slots[m]=tri=new List<int>();
                int v=verts.Count;
                verts.Add(a);verts.Add(b);verts.Add(c);verts.Add(d);
                float u=v*.01371f%1f,w=v*.00827f%1f;
                float du=(b-a).magnitude,dw=(d-a).magnitude;
                uv.Add(new(u,w));uv.Add(new(u+du,w));uv.Add(new(u+du,w+dw));uv.Add(new(u,w+dw));
                tri.Add(v);tri.Add(v+1);tri.Add(v+2);tri.Add(v);tri.Add(v+2);tri.Add(v+3);
            }
            // Indexed surfaces share normals within each piece, with a seam behind it.
            public void Grid(int m,int cols,int rows,Vector2 repeat,System.Func<float,float,Vector3> sample){
                if(!slots.TryGetValue(m,out var tri))slots[m]=tri=new List<int>();
                for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                    float u=(float)i/cols,v=(float)j/rows;
                    int d=verts.Count,a=d-cols-2;
                    verts.Add(sample(u,v));
                    uv.Add(new Vector2(u*repeat.x,v*repeat.y));
                    if(i==0||j==0)continue;
                    tri.Add(a);tri.Add(a+1);tri.Add(d);tri.Add(a);tri.Add(d);tri.Add(d-1);
                }
            }
            public void Oval(int m,Vector3 center,Quaternion rotation,Vector3 r,int n=14){
                Grid(m,n,n/2,new(4.5f*(r.x+r.z),3*r.y),(u,v)=>{
                    float a=(u-.5f)*2*PI,b=(v-.5f)*3.137f;
                    return center+rotation*new Vector3(Sin(a)*Cos(b)*r.x,Sin(b)*r.y,Cos(a)*Cos(b)*r.z);
                });
            }
            void Pair(int m,Vector3 p,Vector3 a,Vector3 b,Vector3 n){
                Quad(m,p+n-a-b,p+n+a-b,p+n+a+b,p+n-a+b);
                Quad(m,p-n+a-b,p-n-a-b,p-n-a+b,p-n+a+b);
            }
            public void Box(int m,Vector3 p,Vector3 s,float yaw=0){
                Quaternion q=Quaternion.Euler(0,yaw,0);
                Vector3 x=q*X*s.x*.5f,y=Y*s.y*.5f,z=q*Z*s.z*.5f;
                Pair(m,p,x,y,z);Pair(m,p,z,x,y);Pair(m,p,y,z,x);
            }
            void Triangle(int m,Vector3 a,Vector3 b,Vector3 c){
                var tri=slots[m];
                int v=verts.Count;
                verts.Add(a);verts.Add(b);verts.Add(c);
                uv.Add(Vector2.zero);uv.Add(new((b-a).magnitude,0));uv.Add(new(0,(c-a).magnitude));
                tri.Add(v);tri.Add(v+1);tri.Add(v+2);
            }
            public void Rod(int m,Vector3 a,Vector3 b,float r,float tip,int count=6,bool caps=true){
                var axis=(b-a).normalized;
                var u=Vector3.Cross(axis,Abs(axis.y)>.95f?X:Y).normalized;
                var v=Vector3.Cross(axis,u);
                Vector3 Unit(int j)=>u*Cos(2*PI*j/count)+v*Sin(2*PI*j/count);
                var prev=u;
                for(int j=1;j<=count;j++){
                    var next=Unit(j);
                    Quad(m,a+prev*r,a+next*r,b+next*tip,b+prev*tip);
                    prev=next;
                }
                if(!caps)return;
                for(int j=0;j<count;j+=2){
                    Vector3 p=Unit(j),q=Unit(j+1),s=Unit((j+2)%count);
                    if(j+2>count){
                        Triangle(m,b,b+p*tip,b+q*tip);
                        Triangle(m,a,a+q*r,a+p*r);
                        break;
                    }
                    Quad(m,b,b+p*tip,b+q*tip,b+s*tip);
                    Quad(m,a,a+s*r,a+q*r,a+p*r);
                }
            }
            public void Cord(Vector3 a,Vector3 b,float radius,float sag,int count=8,int m=Rope){
                Vector3 p=a;
                for(int i=1;i<=count;i++){
                    float t=(float)i/count;
                    Vector3 q=Vector3.Lerp(a,b,t)-Y*(4*sag*t*(1-t));
                    Rod(m,p,q,radius,radius,5,false);
                    p=q;
                }
            }
            public void Coil(Vector3 p,float r,float width,int turns,int m=Rope,float rise=0){
                Grid(m,turns*28,7,new(turns*2*PI*r,6*width),(u,v)=>{
                    float t=turns*u,a=t*2*PI,b=-v*2*PI;
                    float radius=rise>0?r:Max(width,r-2*width*t);
                    float strand=width*(1+.075f*Sin(3*b-25*a));
                    return p+Y*(rise*t+strand*Sin(b))+
                        (X*Cos(a)+Z*Sin(a))*(radius+strand*Cos(b));
                });
            }
        }

        // Saw marks and eased edges catch grazing light without affecting the walking box.
        static void Board(Kit k,int paint,Vector3 center,float width,float span,float yaw){
            var q=Quaternion.Euler(0,yaw,0);
            Vector3 x=q*X,z=q*Z;
            float half=width*.5f;
            Vector3 a=center+Y*.067f,b=center-Y*.067f;
            Vector3 along=z*(span*.5f);
            Vector3 across=x*(half-.008f);
            k.Quad(paint,a-along-across,a+along-across,a+along+across,a-along+across);
            k.Quad(paint,b-along-x*half,b-along+x*half,b+along+x*half,b+along-x*half);
            for(int s=-1;s<=1;s+=2){
                Vector3 edge=a+s*(x*half)-Y*.009f;
                Vector3 start=a+s*across,lower=b+s*x*half;
                k.Quad(paint,start-along*s,start+along*s,edge+along*s,edge-along*s);
                k.Quad(paint,edge-along*s,edge+along*s,lower+along*s,lower-along*s);
                var end=a+along*s;
                var bottom=b+along*s;
                k.Quad(paint,bottom-s*x*half,bottom+s*x*half,end+s*x*half-Y*.009f,end-s*x*half-Y*.009f);
                k.Quad(paint,end-s*x*half-Y*.009f,end+s*x*half-Y*.009f,end+s*across,end-s*across);
            }
        }

        void Pier(float z,float end,float width){
            var k=new Kit(this);
            float lip=width*.5f-.11f;
            var mid=new Vector3((end-2)*.5f,Deck-.115f,z);
            k.Solid(mid,new(end+2,.23f,width));
            for(int side=-1;side<=1;side+=2){
                k.Box(Pitch,mid+Z*side*(lip-.18f)-Y*.14f,new(end+2,.33f,.25f));
                int spans=RoundToInt(end/3.35f);
                for(int i=0;i<=spans;i++){
                    float x=.45f+(end-.8f)*i/spans;
                    var foot=new Vector3(x,0,z+side*lip);
                    float h=R(1.61f,1.97f);
                    bool lamp=side==1&&(i==spans||i==0||(z==0&&(i==2||i==3)));
                    var top=foot+Y*h;
                    k.Grid(i%2==1?Oak:Wood,6,24,new(3.6f,.85f),(u,v)=>{
                        float a=2*PI*(1-v);
                        var dir=X*Sin(a)+Z*Cos(a);
                        float r=.157f-.032f*u+.003f*Sin(7*a+x+u)+.0025f*Cos(11*a);
                        return Vector3.Lerp(foot-Y*1.7f,top,u)+dir*r;
                    });
                    k.Rod(i%2==1?Oak:Wood,top-Y*.024f,top,.127f,.115f,24);
                    k.Rod(Pitch,foot-Y*.53f,foot+Y*.18f,.153f,.15f,18,false);
                    k.Rod(Iron,top-Y*.13f,top-Y*.076f,.134f,.134f,24);
                    k.Solid(foot+Y*((h+Deck)/2),new(.25f,h-Deck,.25f));
                    if(i%2==1)k.Coil(foot+Y*1.3f,.142f,.018f,3,Rope,.035f);
                    if(lamp)Lantern(k,top,z==0);
                    if(i>0)k.Rod(Pitch,foot-Y*.19f,foot-X*2.9f+Y*.87f,.075f,.075f,5);
                }
            }
            int count=CeilToInt((end+2)/.25f);
            float step=(end+2)/count;
            for(int i=0;i<count;i++){
                float x=-2+(i+.5f)*step;
                float surface=Deck+R(-.007f,.007f);
                Board(k,i%8==0?Oak:Wood,new(x,surface-.067f,z),step-.008f,width+R(-.04f,.05f),R(-.12f,.12f));
                if(i%2==0)for(int s=-1;s<=1;s+=2)
                    k.Rod(Iron,new(x,surface-.011f,z+s*(lip-.2f)),new(x,surface+.003f,z+s*(lip-.2f)),.014f,.012f,10);
            }
            Barrel(k,new(2,Deck,z-lip+.37f));
            Barrel(k,new(2.85f,Deck,z-lip+.38f));
            Basket(k,new(5,Deck,z+lip-.38f),false);
            k.Coil(new(end-2.3f,Deck+.026f,z-lip+.44f),.35f,.022f,6);
            if(z<30){
                Net(k,new(8,Deck+.04f,z+width*.5f));
                Basket(k,new(14.2f,Deck,z+lip-.49f),true);
                k.Coil(new(6,Deck+.022f,z+lip-.55f),.23f,.017f,5);
                for(int j=0;j<3;j++){
                    int side=j==1?-1:1;
                    Vector3 origin=new(z==0&&j==1?11.4f:5+j*(end-8)/2,0,z+(z==0?-side:side)*(width*.5f+1.11f));
                    Skiff(origin,false);
                    k.Cord(origin-X*2.23f+Y*.59f,new(origin.x-2.85f,Deck+.04f,z+lip*(z==0?-side:side)),.021f,.19f);
                }
            }
            k.Finish(z==40?"Ferry landing":z==0?"Fishers’ Wharf":"Fishing pier");
        }

        void Lantern(Kit k,Vector3 p,bool lit){
            // Stepped font, vented chimney, flared wire guards and folding bail.
            void Turn(int m,float a,float b,float ra,float rb)=>
                k.Rod(m,p+Y*a,p+Y*b,ra,rb,28);
            Turn(WickBrass,0,.013f,.096f,.099f);
            Turn(Iron,.013f,.045f,.093f,.071f);
            Turn(WickBrass,.044f,.054f,.071f,.073f);
            Turn(Iron,.054f,.075f,.073f,.092f);
            Turn(WickBrass,.074f,.083f,.096f,.095f);
            Turn(WickBrass,.083f,.096f,.041f,.029f);
            Turn(Iron,.096f,.108f,.019f,.014f);
            k.Grid(Wick,18,12,new(1,1),(u,v)=>{
                float a=2*PI*u,r=.0006f+.025f*Sin(PI*Pow(v,.65f))*(1-.39f*v);
                return p+Y*(.103f+.092f*v)+X*(Sin(a)*r-.009f*v*v)+Z*Cos(a)*r;
            });
            Turn(WickBrass,.242f,.251f,.074f,.079f);
            Turn(Iron,.251f,.283f,.078f,.042f);
            Turn(WickBrass,.282f,.288f,.046f,.048f);
            Turn(Iron,.288f,.316f,.041f,.039f);
            Turn(WickBrass,.315f,.323f,.055f,.055f);
            Turn(Iron,.323f,.347f,.056f,.013f);
            k.Oval(Brass,p+.351f*Y,Quaternion.identity,new(.014f,.013f,.014f));
            for(int i=0;i<4;i++){
                var d=Quaternion.Euler(0,45+90*i,0)*X;
                var heel=p+d*.101f+Y*.097f;
                k.Rod(Iron,p+d*.083f+Y*.055f,heel,.008f,.006f,10);
                k.Rod(Iron,heel,p+d*.068f+Y*.253f,.006f,.005f,10);
            }
            for(int i=0;i<12;i++){
                var d=Quaternion.Euler(0,30*i,0)*X;
                k.Rod(WickBrass,p+d*.041f+Y*.289f,p+d*.041f+Y*.315f,.002f,.003f,6,false);
            }
            Vector3 Handle(float a)=>p+Y*(.27f+.226f*Sin(a))+X*Cos(a)*(.067f+.02f*Sin(a));
            for(int i=0;i<24;i++)k.Rod(Iron,Handle(i*PI/24),Handle((i+1)*PI/24),.004f,.004f,8,false);
            if(!lit)return;
            var l=new GameObject("Low wick").AddComponent<Light>();
            l.transform.SetParent(transform,false);
            l.transform.localPosition=p+Y*.14f;l.type=LightType.Point;
            l.color=new Color(1,.57f,.24f);l.range=2.85f;l.enabled=false;
            lights.Add(l);
        }

        // Two-sided clinker planking, flared gunwales, interlocking ribs and
        // a raised sole to keep the moving water plane below the footboards.
        void Skiff(Vector3 origin,bool yard){
            var k=new Kit(this);
            int trim=boats.Count%3==1?Pitch:Oak;
            float beam=R(.76f,.89f);
            Vector3 SkinAt(float t,float v,int side,float inset=0f){
                float arch=t*t;
                float height=-.25f+v*.67f+arch*(.226f+.035f*t);
                float span=beam*(1-.965f*arch)*(.27f+.73f*Sin(v*1.34f));
                return new(t*(2.11f+.37f*v),height,Max(.008f,span-inset)*side);
            }
            const int stations=32, courses=6;
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<stations;i++){
                    float t0=2f*i/stations-1,t1=2f*(i+1)/stations-1;
                    for(int j=0;j<courses;j++){
                        if(yard && j>=3)continue;
                        float a=(float)j/courses,b=(float)(j+1)/courses;
                        float l=side==1?t0:t1,r=side==1?t1:t0;
                        Vector3 edge=Z*(side*.016f);
                        Vector3 p=SkinAt(l,a,side)+edge,q=SkinAt(r,a,side)+edge;
                        Vector3 s=SkinAt(l,b,side),v=SkinAt(r,b,side);
                        k.Quad(j==0||j==4?Pitch:j==5?trim:Wood,p,q,v,s);
                        if(j>1&&i%2==1){
                            var nail=SkinAt(t0,a+.035f,side);
                            k.Rod(Iron,nail,nail+edge*1.47f,.012f,.009f,7);
                        }
                        k.Quad(Oak,SkinAt(l,a,side,.042f),SkinAt(l,b,side,.042f),
                            SkinAt(r,b,side,.042f),SkinAt(r,a,side,.042f));
                        k.Quad(Pitch,p,SkinAt(l,a,side,.042f),SkinAt(r,a,side,.042f),q);
                        if(yard&&j==2)k.Quad(Oak,s,v,SkinAt(r,b,side,.042f),SkinAt(l,b,side,.042f));
                    }
                    if(i%4==2||(yard&&i%2==1))for(int j=yard?0:3;j<courses;j++)
                        k.Rod(trim,SkinAt(t0,(float)j/courses,side,.069f),
                            SkinAt(t0,(j+1f)/courses,side,.069f),.044f,.044f,4,false);
                    if(i==0)k.Grid(yard?Wood:trim,12,stations,new(.36f,5.25f),(u,v)=>{
                        float a=u*2*PI;
                        return SkinAt(2*v-1,1,side,.012f)+.058f*Z*Cos(a)-.053f*Y*Sin(a);
                    });
                }
            }
            for(int side=-1;side<=1;side+=2){
                Vector3 end=SkinAt(side,1,1);end.z=0;
                Vector3 foot=SkinAt(side,0,1);foot.z=0;
                k.Rod(Oak,foot-Y*.04f,end+Y*.09f,.083f,.073f,7);
                k.Rod(Iron,end+Y*.02f,end+Y*.06f,.075f,.075f,7);
            }
            k.Box(Pitch,-Y*.23f,new(4.18f,.09f,.43f));
            for(int i=-8;i<=8;i++){
                float t=i*.105f;
                Vector3 p=SkinAt(t,.54f,1,.025f);
                k.Box(i%2==0?Wood:Oak,new(p.x,p.y,0),new(.24f,.045f,p.z*2+.01f));
            }
            if(!yard){
                for(int i=-1;i<=1;i++){
                    var p=SkinAt(.43f*i,.82f,1,.055f);
                    k.Box(Oak,new(p.x,p.y,0),new(.28f,.074f,p.z*2));
                }
                for(int side=-1;side<=1;side+=2){
                    float h=side==1?.415f:.399f;
                    var grip=new Vector3(1.36f,h,side*.15f);
                    var throat=new Vector3(-.84f,h,.31f*side);
                    k.Rod(Wood,grip,throat,.028f,.034f,12);
                    k.Rod(Leather,grip,grip+.18f*X,.029f,.022f,12);
                    k.Grid(Oak,14,12,new(.4f,.72f),(u,v)=>{
                        float a=2*PI*u;
                        float width=.034f+.052f*Sin(1.97f*v);
                        return throat-X*(v*.71f)+Y*Sin(a)*(.033f-.019f*v)
                            +Z*(width*Cos(a)+side*.042f*v);
                    });
                    k.Rod(Iron,throat,throat+.044f*X,.036f,.035f,12);
                    k.Oval(Oak,throat-X*.71f+Z*(.042f*side),Quaternion.identity,new(.027f,.014f,.082f));
                }
                k.Coil(new(.47f,.157f,.26f),.21f,.016f,5);
                if(boats.Count%2==0)Basket(k,new(-.49f,.147f,-.12f),false);
            }
            if(!yard){
                k.Solid(Y*.13f,new(2.65f,.53f,1.34f));
                for(int side=-1;side<=1;side+=2)
                    k.Solid(X*1.78f*side+Y*.23f,new(.93f,.64f,.59f));
            }
            var hull=k.Finish(yard?"Slipway • ribs on the stocks":"Fishing skiff");
            hull.localPosition=origin;
            if(yard)hull.localRotation=Quaternion.Euler(0,90,0);
            else boats.Add(hull);
        }

        static void Barrel(Kit k,Vector3 p){
            k.Solid(p+Y*.46f,new(.58f,.92f,.58f));
            const int N=18;
            for(int i=0;i<N;i++){
                Vector3 a=Quaternion.Euler(0,360f*i/N,0)*Z;
                Vector3 b=Quaternion.Euler(0,360f*(i+1)/N,0)*Z;
                int paint=i%4==0?Oak:Wood;
                k.Quad(paint,p+a*.29f,p+b*.29f,p+b*.344f+Y*.46f,p+a*.344f+Y*.46f);
                k.Quad(paint,p+a*.344f+Y*.46f,p+b*.344f+Y*.46f,p+b*.29f+Y*.91f,p+a*.29f+Y*.91f);
                k.Rod(Pitch,p+a*.344f+Y*.46f,p+a*.29f+Y*.91f,.006f,.006f,4,false);
            }
            k.Rod(Wood,p+Y*.856f,p+Y*.91f,.286f,.286f,18);
            foreach(float h in new[]{.07f,.31f,.60f,.846f}){
                float r=.359f-Abs(.458f-h)*.122f;
                k.Rod(Iron,p+Y*(h-.023f),p+Y*(h+.023f),r,r,18,false);
            }
            k.Rod(Oak,p+Y*.9f+Z*.15f,p+Y*.936f+Z*.15f,.037f,.037f,8);
        }

        static void Basket(Kit k,Vector3 p,bool full){
            k.Rod(Umber,p,p+Y*.33f,.225f,.286f,15,false);
            for(int j=0;j<18;j++){
                Vector3 d=Quaternion.Euler(0,j*20,0)*X;
                k.Rod(Straw,p+d*.231f,p+d*.293f+Y*.34f,.011f,.011f,5,false);
            }
            for(int j=0;j<10;j++)
                k.Coil(p+Y*(.026f+j*.034f),.237f+.0063f*j,j==9?.019f:.013f,1,Straw);
            if(!full){
                k.Rod(Rope,p+Y*.01f,p+Y*.053f,.22f,.23f,14);
                return;
            }
            k.Rod(Rope,p+.28f*Y,p+.311f*Y,.28f,.28f,14);
            for(int i=-2;i<=2;i++){
                Vector3 mid=p+Z*.087f*i+Y*(.367f-.016f*Abs(i));
                Vector3 d=Quaternion.Euler(0,i*3,0)*X*(i%2==0?1:-1);
                var rot=Quaternion.FromToRotation(X,d);
                k.Oval(Fish,mid-d*.016f,rot,new(.167f,.035f,.048f),20);
                k.Oval(Fish,mid+d*.123f,rot,new(.064f,.02f,.023f));
                k.Oval(Fish,mid+d*.187f,rot,new(.036f,.012f,.041f));
                k.Oval(Iron,mid-d*.125f+.026f*Y,rot,new(.007f,.005f,.007f),10);
            }
        }

        // A hung net with weighted cords, diamond mesh and cork floats.
        static void Net(Kit k,Vector3 p){
            Vector3 Point(float t,float v)=>p+X*(t*2.03f)+Y*(.21f-v*.97f-.12f*Sin(t*PI))+Z*(.14f+Sin(t*PI*7+v*2)*.068f);
            for(int j=0;j<10;j++){
                for(int i=0;i<19;i++){
                    int prev=i+((i+j)%2==0?0:1);
                    int next=i+((i+j)%2==0?1:0);
                    k.Rod(Rope,Point(prev/19f,j*.1f),Point(next/19f,(j+1)*.1f),.006f,.006f,4,false);
                }
            }
            for(int j=0;j<=19;j++){
                var a=Point(j/19f,0);
                if(j%3==0)k.Rod(Straw,a-X*.06f,a+X*.06f,.048f,.048f,7);
                if(j!=19)k.Rod(Rope,a,Point((j+1)/19f,0),.016f,.016f,5,false);
            }
            for(int j=0;j<2;j++){
                k.Rod(Oak,p+X*2.03f*j-Y*.1f,p+X*2.03f*j+Y*.27f,.044f,.039f);
                k.Cord(Point(j,0),p+X*2.03f*j+Y*.25f,.017f,.03f,3);
            }
        }

        // An open rack between the skiff berths and boatyard. The catch
        // hangs just inland of the coping so it cannot obstruct the shore lane.
        void DryingRack(Kit k){
            Vector3 rack=new(-1.2f,1.12f,-29);
            for(int i=0;i<=2;i++){
                Vector3 end=rack+Z*i*2.8f;
                k.Rod(Pitch,end,end+Y*2.12f,.074f,.065f);
                k.Solid(end+Y,new(.15f,2,.15f));
                k.Coil(end+Y*1.89f,.078f,.012f,3,Rope,.023f);
            }
            k.Rod(Wood,rack+Y*1.97f-Z*.21f,rack+Y*1.97f+Z*5.81f,.066f,.062f);
            for(int j=0;j<2;j++){
                Vector3 a=rack+Y*1.75f+Z*(2.8f*j);
                k.Cord(a,a+Z*2.8f,.012f,.17f,12);
                for(int i=1;i<12;i++){
                    float t=i/12f;
                    Vector3 p=a+Z*(t*2.8f)-Y*(.68f*t*(1-t));
                    Vector3 d=new(R(-.04f,.04f),R(-.54f,-.33f),R(-.045f,.045f));
                    k.Rod(Rope,p,p+d*.21f,.008f,.008f,5,false);
                    k.Rod(Fish,p+d*.15f,p+d*.29f,.049f,.018f);
                    k.Rod(Fish,p+d*.29f,p+d*.72f,.018f,.064f);
                    k.Rod(Fish,p+d*.72f,p+d,.064f,.012f);
                }
            }
            Barrel(k,rack-Z*1.3f);
            Basket(k,rack-Z*2.08f,false);
        }

        void Yard(){
            var k=new Kit(this);
            Vector3 yard=new(-2.18f,1.13f,-40);
            Skiff(yard+.61f*Y,true);
            k.Solid(yard+Y*.53f,new(1.48f,.95f,4.48f));
            for(int i=-1;i<=1;i++){
                var p=yard+Z*(1.45f*i);
                k.Box(Oak,p+Y*.18f,new(2.45f,.36f,.23f));
                for(int s=-1;s<=1;s+=2)k.Rod(Wood,p+X*1.07f*s,p+Y*.69f+X*.54f*s,.096f,.088f,4);
            }
            k.Solid(yard-X*1.93f+Y*.42f,new(.44f,.84f,4.8f));
            for(int i=0;i<8;i++)
                k.Box(i%3==0?Oak:Wood,yard+new Vector3(-1.93f,.06f+.105f*i,R(-.42f,.42f)),new(.44f,.104f,4.8f),R(-2,2));
            Barrel(k,yard+Z*3.59f);Barrel(k,yard+Z*3.61f+X*.81f);
            for(int j=0;j<20;j++){
                var p=new Vector3(.41f*j-1,1.19f-.073f*j,-47);
                k.Box(Wood,p,new(.24f,.113f,3.04f));
            }
            for(int s=-1;s<=1;s+=2){
                Vector3 p=new(-1,1.055f,-47+1.36f*s);
                k.Rod(Pitch,p,p+new Vector3(8.1f,-1.45f,0),.142f,.142f,7);
            }
            k.Finish("Boatwright’s yard");
        }

        // The basket rim is 74 cm above the planks. Both grips are relative
        // to the same rim, including the reversed pose at the far side.
    }
}
