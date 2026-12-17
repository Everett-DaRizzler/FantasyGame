using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Hollow.Valley;

namespace Hollow
{
    // Build local batches with metre-scale UVs. Collision stays independent of the coping and gravel.
    sealed class Bankwork
    {
        readonly List<Vector3> v=new();
        readonly List<Vector2> uv=new();
        readonly List<int>[] sub={new(),new(),new(),new(),new(),new()};
        readonly System.Random rng=new(8371);
        readonly Transform root;
        readonly Vector3 origin;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Material[] palette;
        float R(float a=0,float b=1)=>Lerp(a,b,(float)rng.NextDouble());
        Bankwork(string name,Vector3 p){
            root=new GameObject(name).transform;
            root.position=origin=p;
            if(palette!=null && palette[4])return;
            Material Tint(string key,Color tint)=>new Material(Surface.Mat(key)){color=tint,name=key+" • river weathering"};
            palette=new[]{Surface.Mat("rock"),Surface.Mat("wood"),Surface.Mat("stone"),
                Tint("grass",new Color(.49f,.60f,.30f)),Tint("rock",new Color(.54f,.58f,.55f)),
                Tint("wood",new Color(.62f,.54f,.43f))};
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int mat,float tex=1){
            int j=v.Count;
            v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            float u=(b-a).magnitude*tex,w=(d-a).magnitude*tex;
            Vector2 t=new(R(),R());
            uv.Add(t);uv.Add(t+new Vector2(u,0));uv.Add(t+new Vector2(u,w));uv.Add(t+new Vector2(0,w));
            var f=sub[mat];
            f.Add(j);f.Add(j+1);f.Add(j+2);f.Add(j);f.Add(j+2);f.Add(j+3);
        }
        void Flush(){
            var m=new Mesh{name=root.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(v);m.SetUVs(0,uv);m.subMeshCount=sub.Length;
            for(int i=0;i<sub.Length;i++)m.SetTriangles(sub[i],i);
            m.RecalculateNormals();m.RecalculateTangents();
            if(outcrops.Count>0){
                var rocks=new Mesh{name="Stone faces",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                rocks.SetVertices(v);
                rocks.SetTriangles(outcrops,0);
                root.gameObject.AddComponent<MeshCollider>().sharedMesh=rocks;
            }
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterials=palette;
        }
        void Solid(Vector3 center,Vector3 dims){
            var c=root.gameObject.AddComponent<BoxCollider>();
            c.center=center;c.size=dims;
        }
        // A chipped, chamfered rectangular course with separate weathered end grain.
        void Course(Vector3 p,float len,float h,float depth,int mat,float tilt=0,float bevel=.027f){
            float b=Min(bevel,Min(depth,Min(h,len))*.27f);
            var q=Quaternion.AngleAxis(tilt,Z);
            Vector3 Point(float x,float y,float z)=>p+q*new Vector3(x,y,z);
            float a=len*.5f,d=depth*.5f;
            Vector3 Edge(int i,float y,float r){
                float x=i<2||i>=6?-a:a,z=i<4?-d:d;
                bool corner=i==1||i==2||i==5||i==6;
                return Point(x-Sign(x)*(corner?b:r),y,z-Sign(z)*(corner?r:b));
            }
            for(int i=0;i<8;i++){
                int k=(i+1)%8;
                var A=Edge(i,-h*.5f,0);var B=Edge(i,h*.5f-b,0);var C=Edge(i,h*.5f,b*.86f);
                var D=Edge(k,-h*.5f,0);var E=Edge(k,h*.5f-b,0);var F=Edge(k,h*.5f,b*.86f);
                Face(A,B,E,D,mat);Face(B,C,F,E,mat);
            }
            Face(Point(-a+b,h*.5f,-d+b),Point(-a+b,h*.5f,d-b),Point(a-b,h*.5f,d-b),Point(a-b,h*.5f,-d+b),mat);
            Face(Point(-a+b,-h*.5f,-d+b),Point(a-b,-h*.5f,-d+b),Point(a-b,-h*.5f,d-b),Point(-a+b,-h*.5f,d-b),mat);
        }
        // Half-metre planting mask shared by fixed banks and streamed vegetation.
        internal static readonly HashSet<Vector2Int> OutcropBeds=new();
        internal static Vector2Int Cell(Vector3 p)=>new(RoundToInt(2*p.x),RoundToInt(2*p.z));
        internal static void Reserve(HashSet<Vector2Int> mask,Vector3 p,float extent){
            int d=CeilToInt(extent*2);
            var c=Cell(p);
            for(int i=-d;i<=d;i++)for(int j=-d;j<=d;j++)
                if(i*i+j*j<=4*extent*extent)mask.Add(new Vector2Int(c.x+i,c.y+j));
        }
        readonly List<int> outcrops=new();
        void Boulder(Vector3 p,float r,bool moss){
            Vector3 world=origin+p;
            if(Ward.Near(world.x,world.z,1.6f*r))return;
            if(Abs(world.z-MillZ)<16 && Abs(world.x-Channel(MillZ))<47)return;
            p-=Y*(r*.13f);
            const int sides=16,rings=9;
            float seed=R(3,93),drop=R(.4f,.97f),length=R(.85f,1.67f),lean=R(-.4f,.4f);
            if(r>.25f)Reserve(OutcropBeds,world,r*Max(length,1.1f)+.76f);
            var rot=Quaternion.Euler(R(-14,14),R(0,360),R(-13,13));
            Vector3 Pt(int a,int j){
                float t=a*2*PI/sides,f=(float)j/rings,h=2*f-1;
                float rim=Pow(Max(0,1-h*h),.34f);
                float x=Cos(t)*rim,z=Sin(t)*rim;
                float cut=.65f+.58f*PerlinNoise(seed+x+h*.44f,z+seed)+.19f*PerlinNoise(x*3+h,seed+z*2);
                return p+rot*new Vector3(x*length+lean*h,h*drop,z)*(r*cut);
            }
            int mat=R()<.36f?4:0;
            for(int j=0;j<=rings;j++)for(int a=0;a<=sides;a++){
                var point=Pt(a,j);
                v.Add(point);
                uv.Add(new Vector2(2*PI*r*a/sides,3*r*j/rings));
                if(j==0||a==0)continue;
                var f=sub[moss&&j>=rings-1?3:mat];
                int k=v.Count-1;
                f.Add(k-sides-2);f.Add(k-1);f.Add(k);f.Add(k-sides-2);f.Add(k);f.Add(k-sides-1);
                  if(r>=.16f)for(int idx=f.Count-6;idx<f.Count;idx++)outcrops.Add(f[idx]);
            }
        }
        void Tuft(Vector3 p,int n,float height){
            for(int i=0;i<n;i++){
                float t=R(0,PI*2),l=R(.34f,1)*height;
                var dir=new Vector3(Cos(t),0,Sin(t));var side=Vector3.Cross(dir,Y)*R(.009f,.025f);
                var a=p+dir*R(0,.18f)-Y*.09f;
                var b=a+(Y*.69f+dir*.14f)*l;
                var c=b+(Y*.31f+dir*.24f)*l;
                int mat=R()<.77f?3:5;
                if(OutcropBeds.Contains(Cell(a+origin)))continue;
                Face(a-side,b-side*.55f,b+side*.55f,a+side,mat);
                Face(a+side,b+side*.55f,b-side*.55f,a-side,mat);
                Face(b-side*.55f,c-side*.04f,c+side*.04f,b+side*.55f,mat);
                Face(b+side*.55f,c+side*.04f,c-side*.04f,b-side*.55f,mat);
            }
        }
        public static void Verges(){
            OutcropBeds.Clear();
            // Local limestone outcrops and smaller scree at their feet.
            foreach(int z in new[]{-133,-119,-103,-82,-64,-52,56,75,91,114,139}){
                var m=new Bankwork("Fell • scree "+z,At(Road(z),z));
                for(int side=-1;side<=1;side+=2){
                    for(int j=0;j<5;j++){
                        float tz=z+m.R(-7,7),x=Road(tz)+side*m.R(3.8f,13);
                        if(!Open(x,tz))continue;
                        var foot=At(x,tz)-m.origin;
                        float r=m.R(.42f,1.8f);
                        m.Boulder(foot,r,true);
                        for(int a=0;a<6;a++){
                            float tx=x+m.R(-1.7f,1.7f),zz=tz+m.R(-2,2);
                            var q=At(tx,zz)-m.origin;
                            m.Boulder(q,m.R(.06f,.41f),false);
                            if(a%2==0)m.Tuft(q,13,m.R(.24f,.63f));
                        }
                    }
                }
                if(m.v.Count>0)m.Flush();
            }
            foreach(int z in new[]{-44,0,45}){
                var m=new Bankwork("Mere • riprap "+z,At(0,z));
                for(int j=0;j<70;j++){
                    float dz=z+m.R(-20,20);
                    if(Abs(dz)<5||Abs(dz+16)<2||Abs(dz-16)<2||Abs(dz-40)<3)continue;
                    float x=m.R(-.86f,.42f);
                    m.Boulder(At(x,dz)-m.origin,m.R(.18f,.85f),false);
                    if(j%3==0)m.Tuft(new Vector3(.14f,-.18f,dz)-m.origin,15,m.R(.66f,1.43f));
                }
                m.Flush();
            }
        }
        static void Mill(float x,float z){
            // The wheel sits on the upstream side of the span, clear of the deck and approach.
            var center=new Vector3(x-29,2.18f,z+8);
            var m=new Bankwork("Mill • buckets and oak spokes",center);
            for(int i=0;i<36;i++){
                float a=2*PI*i/36;
                var dir=new Vector3(Sin(a),Cos(a),0);
                m.Course(dir*2.21f,.11f,.39f,1.54f,i%3==1?1:5,-i*10);
                for(int side=-1;side<=1;side+=2){
                    var offset=Z*side*.72f;
                    m.Course(dir*2.03f+offset,.384f,.29f,.16f,1,-i*10);
                    m.Course(dir*1.85f+offset,.343f,.08f,.15f,5,-i*10);
                    if(i%3==0)m.Course(dir+offset,.14f,2.03f,.19f,1,-i*10);
                }
            }
            for(int i=0;i<6;i++)m.Course(Vector3.zero,.39f,.76f,2.21f,5,30*i);
            m.Flush();
            m.root.gameObject.AddComponent<MillTurn>();
            var race=new Bankwork("Mill • abutment",center);
            race.Course(X*-2.4f,5.6f,.36f,.36f,5);
            race.Course(X*-4.93f-Y*2.93f,6.32f,4.8f,6.11f,2);
            race.Solid(X*-4.93f-Y*2.93f,new Vector3(6.32f,4.8f,6.11f));
            race.Course(X*1.47f-Y*2.05f,.55f,4.8f,.58f,1);
            race.Course(X*1.47f-Y*.21f,.7f,.24f,.72f,5);
            race.Flush();
            // The mill room is placed with the other surveyed buildings.
        }
        public static void Timber(float z,float span){
            float x=Channel(z);
            if(z<0)Mill(x,z);
            var m=new Bankwork("Crossing • oak trestles",new Vector3(x,1.65f,z));
            m.Solid(Y*-.34f,new Vector3(span*2,.78f,5.4f));
            for(float dx=-span+.2f;dx<span;dx+=.4f)
                m.Course(X*dx-Y*.063f,.393f,m.R(.20f,.24f),m.R(5.33f,5.52f),m.R()<.25f?5:1,m.R(-1,1),.012f);
            for(int side=-1;side<=1;side+=2){
                var edge=Z*side*2.54f;
                m.Solid(edge+Y*.5f,new Vector3(span*2,1,.2f));
                for(float u=-span;u<=span;u+=4){
                    var o=X*u+edge;
                    m.Course(o-Y*1.7f,.32f,5.66f,.32f,5);
                    m.Course(o+Y*1.15f,.39f,.14f,.39f,1);
                    m.Course(o-Y*2.7f,.91f,3.5f,1.04f,2);
                    if(u>=span)continue;
                    var mid=o+2*X;
                    m.Course(mid+Y*.92f,4.02f,.15f,.18f,1);
                    m.Course(mid+Y*.39f,4.02f,.11f,.14f,5);
                    m.Course(mid-Y*.41f,4.02f,.47f,.42f,5);
                    m.Course(mid-Y*1.15f,4.22f,.21f,.15f,1,Sign(u)*18);
                }
            }
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<88;j++){
                    var q=At(x+side*m.R(span-12,span+33),z+m.R(-40,40));
                    if(Abs(q.z-z)<4 || q.y< -1 || (z<0&&q.x<x&&q.z>z&&q.z<z+19))continue;
                    m.Boulder(q-m.origin,m.R(.18f,1.66f),true);
                    m.Tuft(q-m.origin,14,m.R(.34f,1.13f));
                }
            }
            m.Flush();
            for(int side=-1;side<=1;side+=2)Hamlet.Lantern(new Vector3(x+side*(span-1),1.7f,z+side*2.21f));
        }
        public static void Arch(){
            float z=Branch(-666);
            var m=new Bankwork("Hushwood • weeping arch",new Vector3(-666,40,z));
            m.Solid(-Y*.31f,new Vector3(21,.76f,3.7f));
            for(int j=-12;j<=12;j++){
                float ang=j*PI/25,dx=j*.84f;
                m.Course(new Vector3(Sin(ang)*7,Cos(ang)*7-8.1f,0),.945f,1.25f,4.07f,0,-ang*Rad2Deg);
                float rise=Abs(dx)>7?8:.9f+7-Sqrt(Max(0,49-dx*dx));
                m.Course(X*dx-Y*(rise*.5f+.16f),.85f,rise,3.8f,2);
                m.Course(X*dx-Y*.074f,.838f,.272f,3.91f,2);
                for(int side=-1;side<=1;side+=2){
                    Vector3 o=X*dx+side*Z*1.78f;
                    m.Course(o+Y*.29f,.83f,.65f,.46f,2,m.R(-2,2));
                    m.Course(o+Y*.69f,.831f,.21f,.55f,j%3==0?4:0,m.R(-3,3));
                    if(m.R()>.42f)m.Tuft(o+Y*.82f,13,m.R(.24f,.54f));
                }
            }
            for(int side=-1;side<=1;side+=2){
                m.Solid(Y*.32f+side*Z*1.78f,new Vector3(21,.91f,.46f));
                for(int j=0;j<48;j++){
                    var p=At(-666+m.R(-12,12),z+side*m.R(2,22))-m.origin;
                    m.Boulder(p,m.R(.31f,1.78f),true);
                }
            }
            m.Flush();
            var stream=new GameObject("Hushwood • snowmelt");
            Vector3 a=new(-670,31.6f,z-23);
            var mesh=new Mesh{
                vertices=new[]{a,a+46*Z,a+46*Z+8*X,a+8*X},
                uv=new[]{new Vector2(0,0),new Vector2(0,46),new Vector2(1,46),new Vector2(1,0)},
                triangles=new[]{0,1,2,0,2,3}
            };
            mesh.RecalculateNormals();
            stream.AddComponent<MeshFilter>().sharedMesh=mesh;
            stream.AddComponent<MeshRenderer>().sharedMaterial=new Material(Resources.Load<Shader>("Torrent"));
            Hamlet.Lantern(At(-651,z+2.1f));
            Hamlet.Lantern(At(-677,z-2.1f));
        }
    }
}
