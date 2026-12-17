using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    /// <summary>West market square. Coordinates in metres from the waterfront.</summary>
    public static class Market
    {
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        const int Wood=0,Stone=1,Rope=2,Iron=3,Linen=4,Water=5,White=6,Red=7,
            Yellow=8,Leaf=9,Dark=10,Ochre=11,Blue=12,Brass=13;
        static Material Paint(int rgb,string name,float gloss=.18f){
            var m=new Material(Surface.Mat("linen")){name=name};
            m.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            m.SetFloat("_Smoothness",gloss);return m;
        }
        public static void Build(){
            var k=new Kit(new Material[]{
                Surface.Mat("wood"),Surface.Mat("stone"),Surface.Mat("rope"),Surface.Mat("iron"),Surface.Mat("linen"),
                Paint(0x478685,"Spring",.62f), Paint(0xe6d8ad,"Flax"),Paint(0x9c3224,"Rosehip"),
                Paint(0xe3a12b,"Pear"),Paint(0x6a8435,"Nettle"),Paint(0x294423,"Ivy"),Paint(0xb96835,"Pottery"),
                Paint(0x316269,"Teal cloth"),Paint(0xa68146,"Brass",.56f)});
            Fountain(k,Valley.At(-25,-3));
            Stall(k,Valley.At(-29.55f,-9.3f),Red);
            Stall(k,Valley.At(-29.55f,1.35f),Blue);
            Cart(k,Valley.At(-22.45f,-9.38f));
            // Market tents line the seawall, leaving each gangway open.
            Stall(k,Valley.At(-3.4f,5.65f),Blue);
            Stall(k,Valley.At(-3.4f,10.16f),Red);
            Stall(k,Valley.At(-3.12f,22.2f),Blue);
            Stall(k,Valley.At(-3.35f,31.6f),Red);
            k.Finish("Embermere • Fountain market");
        }

        sealed class Kit
        {
            readonly Material[] mats;
            readonly List<Vector3> verts=new();
            readonly List<Vector2> uv=new();
            readonly Dictionary<int,List<int>> slots=new();
            readonly Transform root;
            public Kit(Material[] mats){
                this.mats=mats;
                root=new GameObject().transform;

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
                    materials[slot++]=mats[pair.Key];
                }
                mesh.RecalculateBounds();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.UploadMeshData(true);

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
                var prev=p+X*r;
                for(int j=1;j<=turns*16;j++){
                    float t=j/16f;
                    float rad=rise>0?r:Max(width,r-2*width*t);
                    var q=p+Y*(rise*t)+(X*Cos(t*PI*2)+Z*Sin(t*PI*2))*rad;
                    Rod(m,prev,q,width,width,5,false);
                    prev=q;
                }
            }
        }


        static void Fountain(Kit k,Vector3 p){
            k.Rod(Stone,p-Y*.24f,p+Y*.14f,1.93f,1.93f,16);
            k.Rod(Stone,p+Y*.14f,p+Y*.23f,1.83f,1.8f,16);
            k.Rod(Stone,p+Y*.23f,p+Y*.56f,1.56f,1.59f,16);
            k.Rod(Water,p+Y*.56f,p+Y*.625f,1.545f,1.545f,48);
            for(int j=0;j<16;j++){
                var d=Quaternion.Euler(0,22.5f*j,0)*Z;
                k.Box(Stone,p+d*1.5f+Y*.526f,new(.59f,.56f,.22f),22.5f*j);
                k.Box(Stone,p+d*1.5f+Y*.808f,new(.61f,.115f,.326f),22.5f*j);
                k.Solid(p+d*1.5f+Y*.4f,new(.46f,.83f,.46f));
            }
            k.Solid(p+Y*.9f,new(.7f,2.2f,.7f));
            k.Rod(Stone,p+.59f*Y,p+.84f*Y,.55f,.46f,8);
            k.Rod(Stone,p+.84f*Y,p+1.01f*Y,.43f,.26f,8);
            k.Rod(Stone,p+1.01f*Y,p+1.79f*Y,.28f,.26f,8);
            k.Rod(Stone,p+1.79f*Y,p+1.94f*Y,.269f,.401f,8);
            k.Rod(Stone,p+1.94f*Y,p+2.03f*Y,.397f,.397f,8);
            k.Rod(Stone,p+2.03f*Y,p+2.27f*Y,.253f,.134f,8);
            k.Rod(Brass,p+2.27f*Y,p+2.51f*Y,.045f,.219f,6);
            k.Rod(Brass,p+2.51f*Y,p+2.86f*Y,.219f,.02f,6);
            for(int j=0;j<4;j++){
                Vector3 d=Quaternion.Euler(0,90*j,0)*X;
                Vector3 nozzle=p+1.56f*Y+d*.486f;
                k.Rod(Brass,nozzle-d*.28f,nozzle,.092f,.05f,10);
                k.Rod(Brass,nozzle-d*.05f,nozzle,.068f,.068f,10);
                Vector3 prev=nozzle;
                for(int i=1;i<=12;i++){
                    float t=i/12f;
                    var q=nozzle+d*.58f*t-Y*.946f*t*t;
                    k.Rod(Water,prev,q,.031f,.031f,6,false);
                    prev=q;
                }
                k.Coil(prev+Y*.011f,.126f,.007f,1,Water);
                k.Coil(prev+Y*.011f,.205f,.005f,1,Water);
            }
        }

        static void Stall(Kit k,Vector3 p,int paint){
            k.Solid(p+Y*.51f+X*.33f,new(1.02f,1.11f,3.19f));
            for(int i=-1;i<=1;i+=2){
                Vector3 leg=p+Z*1.49f*i;
                k.Rod(Wood,leg-X*.81f-Y*.16f,leg-X*.81f+2.84f*Y,.066f,.052f,8);
                k.Rod(Wood,leg+X*.79f-Y*.16f,leg+X*.79f+2.35f*Y,.066f,.052f,8);
                k.Solid(leg-X*.81f+Y*1.2f,new(.12f,2.47f,.12f));
                k.Rod(Wood,leg-X*.89f+Y*2.68f,leg+X*.93f+Y*2.18f,.059f,.054f,6);
                k.Cord(leg-X*.81f+2.83f*Y,leg+X*.79f+2.33f*Y,.015f,.13f);
                k.Coil(leg+X*.79f+Y*2.1f,.065f,.014f,3,Rope,.025f);
                k.Rod(Wood,leg+Y*.24f+X*.74f,leg+Y*.82f-X*.18f,.066f,.055f,6);
            }
            for(int j=0;j<5;j++) k.Box(Wood,p+Y*(.077f+j*.175f)+X*.74f,new(.067f,.17f,3.0f));
            k.Box(Wood,p+.85f*Y+.31f*X,new(1.047f,.104f,3.14f));
            for(int i=0;i<12;i++){
                int m=i%3==0?paint:White;
                Vector3 Cloth(float j,float t)=>p+X*Lerp(-1.06f,1.12f,t)+Z*(-1.76f+j*3.52f/12)
                    +Y*(Lerp(2.85f,2.26f,t)-.098f*Sin(t*PI)-.135f*Sin(j*PI/12));
                for(int j=0;j<4;j++){
                    var a=Cloth(i,j*.25f);var b=Cloth(i+1,j*.25f);
                    var c=Cloth(i+1,(j+1)*.25f);var d=Cloth(i,(j+1)*.25f);
                    k.Quad(m,a,b,c,d);k.Quad(m,a,d,c,b);
                }
                Vector3 start=Cloth(i,1),end=Cloth(i+1,1);
                Vector3 drop=Y*(.214f+.03f*Sin(i*.63f));
                k.Quad(m,start,end,end-drop,start-drop);k.Quad(m,end,start,start-drop,end-drop);
            }
            for(int i=0;i<4;i++){
                Vector3 bin=p+X*.3f+Y*.9f+Z*(-1.05f+i*.7f);
                Crate(k,bin,.15f);
                Produce(k,bin+Y*.116f,i%3==0?Yellow:i==1?Red:Leaf);
            }
            Crate(k,p+X*.3f-Z*2.03f,.39f);
            Pot(k,p+X*.3f+Z*2.04f);
            Pot(k,p+X*1.06f-Z*1.84f);
        }

        static void Produce(Kit k,Vector3 p,int color){
            for(int i=0;i<22;i++){
                Vector3 center=p+new Vector3(-.231f+i%5*.115f,.056f+(i>=20?.088f:0),-.178f+i/5%4*.114f);
                if(i>=20)center+=Z*.138f;
                float r=.061f+.008f*Sin(i*14.3f);
                k.Rod(color,center-Y*r,center,.034f,r,7,false);
                k.Rod(color,center,center+Y*r,r,.031f,7);
                k.Rod(Dark,center+Y*r,center+Y*(r+.034f)+X*.013f,.009f,.007f,4,false);
            }
        }

        static void Crate(Kit k,Vector3 p,float height){
            k.Box(Wood,p+Y*.025f,new(.62f,.05f,.59f));
            for(int s=-1;s<=1;s+=2){
                k.Box(Wood,p+X*.318f*s+Y*height*.5f,new(.038f,height,.63f));
                k.Box(Wood,p+Z*.297f*s+Y*height*.5f,new(.617f,height,.036f));
                for(int j=-1;j<=1;j+=2)
                    k.Box(Wood,p+Z*.27f*s+X*.333f*j+Y*height*.5f,new(.052f,height,.057f));
            }
        }

        static void Cart(Kit k,Vector3 p){
            k.Solid(p+Y*.56f,new(1.59f,1.01f,2.08f));
            k.Rod(Iron,p+Y*.52f-X*.97f,p+Y*.52f+X*.97f,.075f,.075f);
            k.Box(Wood,p+Y*.634f,new(1.36f,.119f,2.02f));
            for(int i=-1;i<=1;i+=2){
                var axle=p+Y*.52f+X*.86f*i;
                Vector3 Rim(int n)=>axle+.504f*(Z*Cos(PI*n/12)+Y*Sin(PI*n/12));
                for(int j=0;j<24;j++){
                    k.Rod(Wood,Rim(j),Rim(j+1),.047f,.047f,7,false);
                    var a=(Rim(j)-axle)*1.095f;var b=(Rim(j+1)-axle)*1.095f;
                    var w=X*.036f;
                    k.Quad(Iron,axle+a-w,axle+a+w,axle+b+w,axle+b-w);
                    if(j%2==0)k.Rod(Wood,axle,Rim(j),.026f,.024f,5,false);
                }
                for(int j=0;j<3;j++){
                    k.Box(Wood,p+Y*(.77f+.157f*j)+X*.68f*i,new(.073f,.151f,2.04f));
                    k.Box(Wood,p+Y*(.77f+.157f*j)+Z*i,new(1.31f,.151f,.07f));
                }
                k.Rod(Wood,p+.58f*Y+X*.44f*i,p+2.14f*Z+.61f*Y+X*.44f*i,.064f,.051f);
                k.Rod(Wood,p+.61f*Y+X*.44f*i+Z*.88f,p+X*.44f*i+Z*.89f,.048f,.047f);
                var bag=p+Z*.46f*i;
                k.Rod(Linen,bag+.67f*Y,bag+.89f*Y,.28f,.39f,18,false);
                k.Rod(Linen,bag+.89f*Y,bag+1.12f*Y,.39f,.369f,18,false);
                k.Rod(Linen,bag+1.12f*Y,bag+1.28f*Y,.369f,.255f,18,false);
                k.Rod(Linen,bag+1.45f*Y,bag+1.55f*Y,.09f,.145f,18);
                k.Rod(Iron,axle-X*.102f,axle+X*.102f,.122f,.122f,16);
                k.Rod(Brass,axle+X*.1f*i,axle+X*.145f*i,.085f,.054f,14);
                k.Rod(Linen,p+1.28f*Y+Z*.46f*i,p+1.47f*Y+Z*.46f*i,.256f,.08f,18);
                k.Coil(p+1.42f*Y+Z*.46f*i,.126f,.019f,2,Rope,.027f);
            }
            Crate(k,p+Z*(-1.56f),.36f);
            Pot(k,p-X*1.38f);
        }

        static void Pot(Kit k,Vector3 p){
            k.Rod(Ochre,p-Y*.065f,p+Y*.28f,.141f,.238f,10);
            k.Rod(Ochre,p+Y*.28f,p+Y*.39f,.238f,.188f,10);
            k.Rod(Ochre,p+Y*.39f,p+Y*.434f,.211f,.211f,10);
            for(int i=0;i<21;i++){
                Vector3 stem=p+Y*.42f;
                Vector3 bud=stem+Quaternion.Euler(0,i*137,0)*X*(.196f+.098f*Sin(21*i))+Y*(.242f+.125f*Cos(i*17));
                k.Rod(Dark,stem,bud,.013f,.008f,4,false);
                k.Rod(i%3==0?Yellow:i%2==0?White:Red,bud-Y*.033f,bud+Y*.026f,.016f,.049f,6);
                k.Rod(Leaf,(stem+bud)*.5f,bud-X*.072f,.038f,.011f,5);
            }
        }

    }
}
