using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // All pivot offsets are in metres. The actor owns root motion and yaw.
    public sealed class Figures : MonoBehaviour
    {
        const int Ink=0x363943, Leather=0x654338, Hide=0xab7247, Brass=0xcc9956,
            Wool=0xe1d4b1, Teal=0x377f88, Jade=0x448485, Ember=0xff903d,
            Ochre=0xbf6930, Slate=0x453a54, Rock=0x746379, Bone=0xe6d6ad,
            Skin=0xb47859, Beard=0x857369, Hair=0x54453e,
            Amber=0x1ca8c55, Violet=0x18354a6;
        readonly Dictionary<int, Material> palette=new();
        readonly List<Mesh> generated=new();
        readonly Transform[] thigh=new Transform[2], shin=new Transform[2],
            arm=new Transform[2], elbow=new Transform[2], foot=new Transform[2], tail=new Transform[2];
        Transform hips, chest, head, prop, plume;
        const int Steel=0xbec7cc, Rim=0x9b9c97, Dark=0x27211e, Cord=0xd9b373,
            Flax=0xffdfac, Sea=0x348fa0, Rust=0xa74a21, Felt=0x685746, Canvas=0xffedcc;
        const float Leg=.412f, Hip=.094f, Reach=.31f;
        bool hero, female, dock;
        int kind, cloth, skin, hair, sleeve;
        float width, height;
        Texture2D patina;

        // A repeatable brushed steel surface with dark oxide pits at several scales.
        Texture2D Plate()
        {
            if(patina)return patina;
            const int n=384;
            var pixels=new Color32[n*n];
            var random=new System.Random(91);
            for(int y=0;y<n;y++)
            for(int x=0;x<n;x++){
                float p=PerlinNoise(x*.035f,y*.035f);
                float grain=(float)random.NextDouble()-.5f;
                float line=PerlinNoise(14+x*.032f,y*.5f)-.5f;
                float stain=Clamp01(5.6f*(p+.46f*PerlinNoise(x*.185f,6+y*.185f)+grain*.36f-.884f));
                float tone=.8f+.197f*grain+.35f*line-.21f*p;
                pixels[y*n+x]=Color.Lerp(new Color(tone,tone,tone),new Color(.43f,.24f,.134f),stain);
            }
            patina=new Texture2D(n,n,TextureFormat.RGBA32,true){name="Scoured steel"};
            patina.SetPixels32(pixels);patina.Apply(true,true);return patina;
        }
        bool keeper, spirit;
        float phase, lift, stride, lastHit;
        Shader lit;

        Material Paint(int key)
        {
            if (palette.TryGetValue(key, out var existing)) return existing;
            Color color=new Color32((byte)(key>>16),(byte)(key>>8),(byte)key,255);
            string map=key switch{
                Teal or Jade or Ink or Wool or Ochre or Ember or Beard or Hair=>"wool",
                Leather or Hide=>"leather",
                Slate when spirit=>"rope",
                Rock or Slate or Bone=>"rock",
                _=>null
            };
            if(!spirit){
                if(key==cloth||key==sleeve||key==Sea||key==Rust||key==Felt||key==Flax)map="linen";
                if(key==Cord)map="rope";
                if(key==Steel)map="iron";
                if(key==Canvas)map="leather";
                if(key==hair)map="wool";
            }
            var mat=map==null?new Material(lit):new Material(Surface.Mat(map));
            mat.name="Figure "+key.ToString("X");
            if(map!=null){
                mat.SetTextureScale("_BaseMap",Vector2.one*(map=="wool"?.72f:spirit?1.87f:.83f));
                mat.SetFloat("_BumpScale",map=="wool"?1.07f:.92f);
            }
            if(spirit && key==Rock)color=new Color(.81f,.78f,.71f);
            if(spirit && key==Slate)color=new Color(.54f,.59f,.55f);
            if(spirit && key==Ink)color=new Color(.41f,.49f,.45f);
            if(key==Violet){
                // Mineral inclusions keep the lit facets visible at close range.
                mat.SetTexture("_EmissionMap",Resources.Load<Texture2D>("Surfaces/rock"));
                mat.SetTexture("_BaseMap",Resources.Load<Texture2D>("Surfaces/rock"));
                mat.SetTextureScale("_BaseMap",Vector2.one*2.8f);
            }
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",key==Brass ? .52f : .19f);
            mat.SetFloat("_Metallic",key==Brass ? .5f : 0f);
            if(key==Steel){
                mat.SetTexture("_BaseMap",Plate());
                mat.SetTextureScale("_BaseMap",Vector2.one*1.74f);
                mat.SetFloat("_BumpScale",.53f);
                mat.SetFloat("_Metallic",.6f);
                mat.SetFloat("_Smoothness",.495f);
            }
            if(key==Rim){mat.SetFloat("_Metallic",.73f);mat.SetFloat("_Smoothness",.68f);}
            if(!spirit && map=="linen"){
                mat.SetTextureScale("_BaseMap",Vector2.one*2.3f);
                mat.SetFloat("_BumpScale",.51f);
            }
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",Emission(key,0));
            palette.Add(key,mat);
            return mat;
        }

        static Color Emission(int key,float hit)
        {
            Color magic=key==Violet ? new Color(2.3f,.32f,4.12f) :
                key==Amber ? new Color(.38f,.105f,.014f) : Color.black;
            return magic+new Color(1.9f,.39f,.23f)*hit;
        }

        static Transform Joint(Transform parent,string label,float x,float y,float z)
        {
            var p=new GameObject(label).transform;
            p.SetParent(parent,false);
            p.localPosition=new Vector3(x,y,z);
            return p;
        }

        // Parametric surfaces use shared rings, with duplicate UV seams welded for lighting.
        sealed class Sculpt
        {
            readonly Transform pivot;
            readonly List<Vector3> verts=new();
            readonly List<Vector2> uv=new();
            readonly List<(int,int)> seams=new();
            readonly Dictionary<int,List<int>> faces=new();
            public Sculpt(Transform p){ pivot=p; }
            List<int> Slot(int paint){
                if(!faces.TryGetValue(paint,out var list)) faces[paint]=list=new List<int>();
                return list;
            }
            public void Patch(int paint,int w,int h,float width,float height,
                System.Func<float,float,Vector3> point,bool reverse=false,bool wrap=false)
            {
                var list=Slot(paint);
                for(int j=0;j<=h;j++){
                    if(wrap)seams.Add((verts.Count,verts.Count+w));
                    for(int i=0;i<=w;i++){
                        float u=(float)i/w,v=(float)j/h;
                        int a=verts.Count;
                        verts.Add(point(u,v)); uv.Add(new Vector2(u*width,v*height));
                        if(i==w||j==h)continue;
                        int b=a+(reverse?1:w+1),c=a+(reverse?w+1:1);
                        list.Add(a); list.Add(b); list.Add(c);
                        list.Add(c); list.Add(b); list.Add(a+w+2);
                    }
                }
            }
            void Lid(int paint,int start,int count,Vector3 center,bool top)
            {
                int first=verts.Count;
                var list=Slot(paint);
                verts.Add(center); uv.Add(Vector2.zero);
                for(int i=0;i<=count;i++){
                    var d=verts[start+i]-center;
                    verts.Add(center+d); uv.Add(new Vector2(d.x,d.z));
                    if(i==0)continue;
                    list.Add(first);
                    list.Add(first+i+(top?1:0)); list.Add(first+i+(top?0:1));
                }
            }
            public void Rod(int paint,Vector3 a,Vector3 b,float r,float tip,int sides=10)
            {
                Quaternion rot=Quaternion.FromToRotation(Vector3.up,b-a);
                int start=verts.Count;
                Patch(paint,sides,1,6.28f*r,(b-a).magnitude,(u,v)=>{
                    float t=u*2*Mathf.PI;
                    return Vector3.Lerp(a,b,v)+rot*V(Mathf.Cos(t),0,Mathf.Sin(t))*Mathf.Lerp(r,Mathf.Max(.00025f,tip),v);
                },false,true);
                Lid(paint,start,sides,a,false);
                Lid(paint,start+sides+1,sides,b,true);
            }
            // Profile samples are height, width/depth radii and fore-aft offset.
            public void Loft(int paint,float x,int sides,params Vector4[] layers)
            {
                if(sides<10)sides=24;
                int n=layers.Length-1,start=verts.Count;
                var lo=layers[0]; var hi=layers[n];
                float radius=0;
                foreach(var layer in layers)radius=Mathf.Max(radius,layer.y);
                Patch(paint,sides,n,6.28f*radius,hi.x-lo.x,(u,v)=>{
                    var r=layers[Mathf.RoundToInt(v*n)];
                    float t=u*2*Mathf.PI;
                    float fold=n>3 && (paint==Teal || paint==Ochre || paint==Ink || paint==Leather)?
                        .004f*Mathf.Sin(6*t+5*v)+.002f*Mathf.Cos(11*t-3*v):0;
                    return V(x+(r.y+fold)*Mathf.Cos(t),r.x+fold,r.w+(r.z+fold)*Mathf.Sin(t));
                },false,true);
                Lid(paint,start,sides,V(x,lo.x,lo.w),false);
                Lid(paint,start+n*(sides+1),sides,V(x,hi.x,hi.w),true);
            }
            public void Oval(int paint,float x,float y,float z,float w,float h,float d)
            {
                Patch(paint,18,12,6.28f*w,3.14f*h,(u,v)=>{
                    float a=(v-.5f)*3.139f,t=u*2*Mathf.PI;
                    return V(x+w*Mathf.Cos(a)*Mathf.Cos(t),y+h*Mathf.Sin(a),z+d*Mathf.Cos(a)*Mathf.Sin(t));
                },false,true);
            }
            // Parallel transport keeps the piping, hair and filigree smooth at bends.
            public void Line(int paint,int n,float r,System.Func<float,Vector3> path,float end=1,int sides=6)
            {
                Vector3 x=Vector3.zero,y=Vector3.zero,p=Vector3.zero;
                Patch(paint,sides,n,.03f,.4f,(u,v)=>{
                    if(u==0){
                        p=path(v);
                        Vector3 dir=(path(Min(1,v+.25f/n))-path(Max(0,v-.25f/n))).normalized;
                        if(v==0)x=Abs(dir.y)<.9f?Vector3.up:Vector3.forward;
                        y=Vector3.Cross(x,dir).normalized;
                        x=Vector3.Cross(dir,y);
                    }
                    return p+(x*Cos(u*PI*2)+y*Sin(u*PI*2))*r*Lerp(1,end,v);
                },false,true);
            }
            public void Stud(int paint,Vector3 p,float r)
            {
                Patch(paint,8,5,6*r,3*r,(u,v)=>{
                    float a=(v-.5f)*3.13f,t=u*2*PI;
                    return p+r*V(Cos(a)*Cos(t),Sin(a),Cos(a)*Sin(t));
                },false,true);
            }
            public void Gem(int paint,float x,float y,float z,float w,float h,float d)
            {
                Loft(paint,x,6,R(y-h,.001f,.001f,z),R(y,w,d,z),R(y+h,.001f,.001f,z));
            }

            public void Build(Figures owner)
            {
                var mesh=new Mesh{name=pivot.name};
                owner.generated.Add(mesh);
                if(verts.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts);
                mesh.SetUVs(0,uv);
                mesh.subMeshCount=faces.Count;
                var colors=new Material[faces.Count];
                int index=0;
                foreach(var pair in faces)
                {
                    mesh.SetTriangles(pair.Value,index);
                    colors[index++]=owner.Paint(pair.Key);
                }
                mesh.RecalculateNormals();
                var normals=mesh.normals;
                foreach(var (a,b) in seams)normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
                mesh.normals=normals;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterials=colors;
            }
        }

        static Vector4 R(float y,float w,float d,float z=0) => new Vector4(y,w,d,z);
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        public void Init(int kind)
        {
            if(hips)return;
            this.kind=kind;
            lit=Shader.Find("Universal Render Pipeline/Lit");
            hero=kind==0;keeper=kind==1;spirit=kind==2;
            dock=kind>=3 && kind<=5;
            female=kind>=3 && kind%2!=0;
            height=hero||spirit?1:(female?.947f:.999f)+.032f*Sin(4.25f*kind);
            width=hero||spirit?1:(female?.92f:1.01f)+.092f*Cos(7.71f*kind);
            lift=spirit?.94f:.901f;
            hips=Joint(transform,"Hips",0,lift,0);
            hips.localScale=V(width,height,(width+height)*.5f);
            chest=Joint(hips,"Spine",0,.08f,0);
            head=Joint(chest,"Head",0,spirit?.54f:.497f,spirit?.13f:.022f);
            if(spirit){
                for(int i=0;i<2;i++) Limbs(i,i==0?-1:1);
                Stag();
            }else{
                phase=kind*2.15f;
                skin=(new[]{0xbf8260,0xc18b6e,0x915538,0xd3946f,0xae7151,0xe2b392,0xb67951})[kind%7];
                hair=keeper?0xffedce:(new[]{0x573527,0xc3864e,0x422b26,0x7d4228,0x47382d,0xe1c498})[(kind*7+kind/3)%6];
                cloth=hero?Felt:keeper?0xb35528:(new[]{0x665034,0x3d6371,0x86603b,0x514438,0x633326,0x675937,0x445143,0x8a4538})[kind%8];
                sleeve=keeper?0x94703f:dock?0xf3deb6:kind%3==0?0xaf9173:0xdbc2a0;
                for(int i=0;i<2;i++) HumanLimb(i,i*2-1);
                if(hero) Casque();else Portrait();
                Doublet();
            }
            Pose(0,0,0,true);
        }

        void HumanLimb(int i,int s)
        {
            int n=hero?32:16;
            thigh[i]=Joint(hips,"Upper leg",s*Hip,0,0);
            shin[i]=Joint(thigh[i],"Shin",0,-Leg,0);
            foot[i]=Joint(shin[i],"Foot",0,-Leg,0);
            var t=new Sculpt(thigh[i]);
            t.Loft(Ink,0,n,R(-.466f,.045f,.052f),R(-.431f,.062f,.065f),R(-.409f,.067f,.075f,.006f),
                R(-.36f,.064f,.067f),R(-.335f,.074f,.086f),R(-.324f,.07f,.08f),R(-.29f,.08f,.09f),
                R(-.194f,.089f,.102f),R(-.085f,.098f,.126f,-.006f),R(.027f,.093f,.121f,-.011f));
            t.Build(this);
            var k=new Sculpt(shin[i]);
            k.Loft(Leather,0,n,R(-Leg-.017f,.045f,.057f),R(-.405f,.05f,.056f),R(-.37f,.054f,.062f),
                R(-.355f,.048f,.055f),R(-.329f,.055f,.057f),R(-.313f,.049f,.052f),
                R(-.275f,.051f,.057f,-.008f),R(-.17f,.068f,.077f,-.014f),R(-.126f,.071f,.085f,-.013f),
                R(-.081f,.067f,.081f,-.01f),R(.014f,.059f,.068f));
            k.Loft(Hide,0,n,R(-.13f,.074f,.09f,-.012f),R(-.124f,.08f,.094f,-.012f),R(-.091f,.079f,.091f,-.008f),R(-.087f,.074f,.089f,-.008f));
            k.Loft(Hide,0,n,R(-.342f,.056f,.062f),R(-.32f,.056f,.062f));
            if(hero){
                k.Oval(Steel,0,-.015f,.05f,.079f,.092f,.062f);
                k.Loft(Steel,0,n,R(-.31f,.052f,.063f),R(-.288f,.055f,.065f),R(-.17f,.074f,.089f,-.009f),R(-.143f,.078f,.091f,-.009f));
                k.Line(Rim,10,.005f,u=>V(0,-.147f-u*.16f,.083f-u*.021f));
                k.Stud(Brass,s*.076f*Vector3.right+V(0,-.016f,.046f),.011f);
            }
            k.Build(this);
            var f=new Sculpt(foot[i]);
            f.Loft(Dark,0,n,R(-.096f,.061f,.133f,.061f),R(-.089f,.064f,.138f,.062f),R(-.074f,.065f,.14f,.062f));
            f.Loft(Leather,0,n,R(-.078f,.064f,.139f,.062f),R(-.062f,.066f,.141f,.062f),
                R(-.043f,.064f,.135f,.062f),R(-.03f,.057f,.106f,.042f),R(.011f,.052f,.067f,.005f),R(.042f,.05f,.055f));
            if(hero){
                f.Loft(Steel,0,n,R(-.075f,.068f,.123f,.085f),R(-.052f,.067f,.122f,.085f),
                    R(-.03f,.063f,.105f,.082f),R(-.013f,.051f,.063f,.067f));
                f.Loft(Hide,0,n,R(-.028f,.058f,.084f,.02f),R(-.009f,.057f,.078f,.019f));
            }
            f.Build(this);

            arm[i]=Joint(chest,"Shoulder",s*(hero?.224f:female?.183f:.198f),.415f,0);
            elbow[i]=Joint(arm[i],"Forearm",0,-Reach,0);
            var a=new Sculpt(arm[i]);
            a.Loft(hero?Ink:sleeve,0,n,R(-.35f,.04f,.047f),R(-Reach,.057f,.062f),
                R(-.288f,.066f,.071f),R(-.27f,.07f,.075f),R(-.249f,.063f,.069f),R(-.223f,.073f,.079f),
                R(-.191f,.069f,.075f),R(-.15f,.076f,.083f),R(-.092f,.079f,.087f),R(-.031f,.08f,.088f),R(.029f,.061f,.068f),R(.058f,.031f,.039f));
            if(hero){
                // Overlapping fluted lames. Cut the underarm up for clearance.
                for(int j=0;j<4;j++){
                    float y=-.207f+j*.042f, radius=.085f+j*.011f;
                    Vector3 PlatePoint(float u,float v){
                        float angle=u*2*PI, x=Cos(angle),z=Sin(angle);
                        float r=radius+.003f*Cos(12*angle)-.012f*v;
                        if(j==3)r*=Sqrt(Max(.0001f,1-v*v));
                        float rim=.046f*(1-s*x)-.015f*Pow(Abs(x),4);
                        return V((.022f*s+x*r),y+Lerp(rim,j==3?.151f:rim+.055f,v),z*(r+.012f*(1-v)));
                    }
                    a.Patch(Steel,64,j==3?21:5,.75f,.145f,PlatePoint,false,true);
                    a.Patch(Rim,64,2,.75f,.061f,(u,v)=>{
                        var p=PlatePoint(u,0);
                        return Vector3.Lerp(V(p.x*.44f,p.y+.006f,p.z*.44f),p,v);
                    },false,true);
                    a.Line(j==3?Brass:Rim,64,.005f,u=>PlatePoint(u,0));
                    for(int z=-1;z<=1;z++){
                        float u=(s<0?.5f:0)+z*.112f;
                        a.Stud(Brass,PlatePoint(u,.13f),.005f);
                    }
                }
            }else{
                a.Loft(sleeve,0,n,R(-.296f,.067f,.076f),R(-.281f,.074f,.08f),R(-.249f,.072f,.079f),R(-.236f,.068f,.072f));
            }
            a.Build(this);
            var e=new Sculpt(elbow[i]);
            int glove=hero?Leather:skin;
            e.Loft(glove,0,n,R(-.29f,.029f,.036f),R(-.252f,.031f,.04f),R(-.212f,.034f,.043f),
                R(-.124f,.047f,.056f),R(-.073f,.055f,.061f),R(-.036f,.054f,.06f),R(.03f,.048f,.05f));
            if(hero){
                e.Oval(Steel,s*.038f,-.012f,-.01f,.046f,.071f,.082f);
                e.Loft(Steel,0,n,R(-.247f,.04f,.05f),R(-.212f,.042f,.051f),R(-.125f,.058f,.065f),R(-.068f,.064f,.073f));
                e.Loft(Brass,0,n,R(-.25f,.043f,.052f),R(-.238f,.044f,.054f));
                e.Loft(Hide,0,n,R(-.123f,.06f,.069f),R(-.101f,.065f,.072f));
            }else if(!dock){
                e.Loft(sleeve,0,n,R(-.227f,.044f,.05f),R(-.19f,.051f,.056f),R(-.176f,.045f,.052f),
                    R(-.152f,.056f,.061f),R(-.12f,.054f,.056f),R(-.068f,.062f,.069f),R(.018f,.059f,.066f));
            }
            e.Loft(glove,0,16,R(-.346f,.019f,.038f),R(-.324f,.026f,.046f),R(-.291f,.028f,.043f),R(-.263f,.026f,.034f));
            for(int j=0;j<4;j++){
                float z=.031f-j*.02f,len=.07f-.004f*(j-1)*(j-1);
                e.Line(glove,8,.0113f,u=>V(s*(.014f-.043f*u*u),-.329f-len*Sin(u*1.94f),z-.003f*u),.74f);
                if(hero)e.Stud(Rim,V(s*.019f,-.342f,z),.013f);
            }
            e.Line(glove,8,.015f,u=>V(-s*(.013f+.022f*Sin(u*2)),-.292f-.065f*u,.033f+.015f*Sin(4*u)),.74f);
            e.Build(this);
        }

        void Casque()
        {
            var h=new Sculpt(head);
            h.Loft(Dark,0,48,R(.032f,.067f,.088f),R(.074f,.099f,.121f),R(.172f,.11f,.122f),R(.237f,.095f,.101f));
            // The closed visor follows a shallow chevron cut across the brow.
            Vector3 Shell(float u,float v,bool lower){
                float a=2*PI*u,x=Cos(a),z=Sin(a);
                float front=Max(0,z),ridge=Pow(front,12);
                float eye=.156f+.019f*Abs(x)-.021f*ridge;
                float r=lower?.112f-.038f*Pow(1-v,3):.113f*Pow(Max(.00005f,1-v*v),.63f);
                float keel=lower?.039f*ridge*(1-Abs(v-.45f)):.018f*ridge;
                float y=lower?Lerp(.055f-.036f*ridge, eye-.01f*front,v):
                    Lerp(eye+.015f*front,.332f,v);
                return V(x*r,y,z*(1.16f*r+keel*(lower?1:1-v))+(lower?.033f*(1-v):-.02f*v));
            }
            foreach(bool low in new[]{true,false}){
                h.Patch(Steel,80,26,.76f,.16f,(u,v)=>Shell(u,v,low),false,true);
                h.Line(Rim,80,.005f,u=>Shell(u,low?1:0,low));
                h.Line(Brass,80,.0018f,u=>Shell(u,low?.91f:.07f,low));
                h.Line(Rim,24,.005f,v=>Shell(.25f,v,low));
            }
            h.Line(Brass,80,.0035f,u=>Shell(u,0,true));
            h.Line(Rim,26,.007f,v=>Shell(.75f,v,false));
            for(int s=-1;s<=1;s+=2){
                h.Stud(Rim,V(s*.109f,.168f,.006f),.022f);
                h.Stud(Brass,V(s*.124f,.168f,.006f),.011f);
                for(int j=0;j<5;j++){
                    float u=.25f+s*(.037f+.022f*j);
                    h.Line(Dark,6,.0036f,v=>Shell(u,.42f+.25f*v,true));
                    h.Stud(Brass,Shell(u,.22f,true),.0034f);
                }
                for(int j=0;j<3;j++){
                    float u=.25f+j*.25f;
                    h.Line(Brass,36,.0019f,t=>Shell(u+s*(.019f+.071f*t+.024f*Sin(t*PI*2)),.12f+.74f*t,false),.46f);
                    h.Line(Rim,40,.0028f,t=>Shell(u+s*(.078f+.052f*(1-t)*Cos(9*t)),.36f+.215f*(1-t)*Sin(9*t),false),.41f);
                }
            }
            h.Loft(Brass,0,24,R(.288f,.029f,.036f,-.061f),R(.333f,.018f,.022f,-.061f),R(.352f,.025f,.03f,-.061f));
            h.Build(this);
            plume=Joint(head,"Horsehair crest",0,.336f,-.06f);
            var p=new Sculpt(plume);
            for(int j=0;j<63;j++){
                float phaseJ=j*2.39f,dy=.053f*Cos(phaseJ),z=.365f+.123f*Sin(j*23.2f);
                p.Line(j%4==0?Cord:Flax,22,.0069f,t=>V((.014f+.031f*t)*Sin(phaseJ+t)+.013f*Sin(12*t+j)*t+.086f*t*t,
                    .072f*Sin(4*t)-.155f*t*t+dy*t+.011f*t*Cos(11*t+j),-z*t*t-.028f*t),.048f,5);
            }
            p.Build(this);
        }

        void Portrait()
        {
            var f=new Sculpt(head);
            float jaw=female?.84f:.99f+.055f*Cos(kind);
            // Vary jaw width, bridge, cheek plane, eye sockets and chin on one skin surface.
            var rows=new[]{R(.045f,.019f,.024f,.055f),R(.058f,.042f*jaw,.057f,.031f),R(.078f,.063f*jaw,.073f,.015f),
                R(.103f,.07f*jaw,.081f,.009f),R(.128f,.077f,.084f,.004f),R(.149f,.081f,.087f),R(.17f,.08f,.086f),
                R(.186f,.081f,.095f),R(.215f,.081f,.093f,-.005f),R(.247f,.072f,.083f,-.007f),
                R(.273f,.049f,.061f,-.009f),R(.29f,.002f,.003f,-.009f)};
            float Bell(float x,float w)=>Exp(-x*x/(w*w));
            f.Patch(skin,72,55,.53f,.25f,(u,v)=>{
                float t=11*v;int k=Min(10,(int)t);
                Vector4 r=Vector4.Lerp(rows[k],rows[k+1],t-k);
                float a=2*PI*u,x=Cos(a)*r.y,y=r.x,z=Sin(a)*r.z+r.w;
                float q=Abs(x);
                if(Sin(a)>0){
                    z+=.014f*Bell(q-.043f,.023f)*Bell(y-.14f,.02f)-.009f*Bell(q-.03f,.018f)*Bell(y-.162f,.012f);
                    z+=.018f*Bell(x,.012f)*Bell(y-.15f,.031f)+(.019f+.004f*Sin(kind))*Bell(x,.013f)*Bell(y-.13f,.009f);
                    z+=.01f*Bell(q-.013f,.008f)*Bell(y-.127f,.006f)+.007f*Bell(x,.032f)*Bell(y-.099f,.014f);
                    z+=.006f*Bell(q,.026f)*Bell(y-.065f,.011f);
                }
                return V(x,y,z);
            },false,true);
            int lip=female?0xa35445:0x87483b;
            for(int s=-1;s<=1;s+=2){
                f.Oval(skin,s*.079f,.144f,-.008f,.012f,.028f,.016f);
                f.Stud(0x62362b,V(s*.011f,.124f,.105f),.0027f);
                Vector3 Eye(float t)=>V(s*(.014f+.034f*t),.16f+.002f*t,.086f-.011f*t*t);
                f.Patch(0xcfc0a5,14,5,.033f,.012f,(t,v)=>Eye(t)+V(0,(v-.45f)*.011f*Sin(PI*t),.001f*Sin(PI*t)),s>0);
                f.Line(hair,12,.0016f,t=>Eye(t)+V(0,.006f*Sin(t*PI),.0008f),.45f);
                f.Line(skin,12,.0025f,t=>Eye(t)+V(0,-.006f*Sin(t*PI),0),.74f);
                f.Oval(0x342924,s*.03f,.161f,.084f,.0058f,.0056f,.0027f);
                f.Stud(Flax,V(s*.029f,.163f,.087f),.00096f);
                f.Line(hair,15,female?.003f:.0046f,t=>V(s*(.011f+t*.051f),.177f+.007f*Sin(3*t),.096f-.034f*t*t-.005f*t),.41f);
                f.Line(lip,10,.0038f,t=>V(s*.026f*t,.102f+.002f*Sin(t*6),.097f-.008f*t*t),.35f);
            }
            f.Oval(lip,0,.096f,.096f,.018f,.004f,.003f);
            f.Line(Dark,10,.0009f,u=>V((u-.5f)*.048f,.099f,.1f-.034f*(u-.5f)*(u-.5f)));
            bool beard=keeper||!female&&kind%3!=0;
            if(beard){
                for(int j=0;j<48;j++){
                    float a=(j/47f-.5f)*PI,x=.078f*Sin(a),z=.097f*Cos(a);
                    float y=.076f+.083f*Pow(Abs(Sin(a)),4);
                    f.Line(hair,7,.009f,t=>V(x*(1-.16f*t)+.004f*Sin(5*t+j),y-(.065f+.011f*Cos(j)+(keeper?.046f:0))*t,z+.019f*t+.005f*Sin(9*t+j)),.19f,5);
                }
                for(int s=-1;s<=1;s+=2)
                    f.Line(hair,15,.009f,t=>V(s*(.004f+.047f*t),.112f-.04f*t*t,.105f-.027f*t*t),.61f);
            }
            f.Loft(hair,0,28,R(.203f,.085f,.099f,-.009f),R(.24f,.082f,.097f,-.01f),R(.273f,.066f,.072f,-.012f),R(.296f,.029f,.034f,-.009f));
            for(int j=0;j<30;j++){
                float a=-.48f+j*.141f;
                f.Line(hair,9,.014f,t=>V((.077f+.016f*Sin(3*t))*Cos(a)+.004f*Sin(j+8*t),
                    .23f-(.12f+.028f*Cos(j)+(female?.073f:0))*t,-.102f*Sin(a)-.029f*t+.011f*Sin(j+t*7)),.29f,5);
            }
            if(female){
                f.Oval(hair,0,.176f,-.128f,.066f,.061f,.057f);
                f.Line(cloth,34,.011f,u=>V(.086f*Cos(u*2*PI),.212f+.03f*Sin(u*2*PI),.105f*Sin(u*2*PI)-.014f));
            }
            if(keeper||kind==3||kind%4==0){
                float radius=keeper?.164f:.111f;
                f.Loft(keeper?Leather:cloth,0,36,R(.193f,.095f,.11f),R(.202f,radius,radius+.016f),R(.211f,radius,radius+.016f),
                    R(.22f,.102f,.115f),R(.259f,.102f,.119f,-.017f),R(.297f,.088f,.094f,-.033f),R(.31f,.062f,.068f,-.046f));
                f.Loft(keeper?Hide:sleeve,0,30,R(.219f,.106f,.119f),R(.239f,.104f,.12f,-.008f));
            }
            f.Build(this);
        }

        // Split quilting opens around the leading knee and folds back with the trailing leg.
        void Skirt(int i,int s)
        {
            tail[i]=Joint(hips,"Split hem",s*Hip,.091f,0);
            var panel=new Sculpt(tail[i]);
            float len=hero?.488f:female&&!dock?.64f:keeper?.431f:.328f;
            Vector3 Cloth(float u,float t,float push=0){
                float a=Lerp(.005f+.137f*t,PI-.009f-.068f*t,u);
                float diamond=Abs(Sin((u*7+t*5)*PI)*Sin((u*7-t*5)*PI));
                float fold=.005f*Sin(8*a+2*t)+.006f*Sin(15*a+t*2)*t;
                float r=fold+push+(hero?.009f*Sqrt(diamond):.005f*Sin(22*a+4*t));
                float w=.186f+.043f*Sin(PI*.75f*t)+(female?.068f:.027f)*t*t;
                float d=.145f+.042f*Sin(2.02f*t)+.032f*t*t;
                return V(s*((w+r)*Sin(a)-Hip),-len*t+.012f*Sin(a*6)*t*t+fold*t,(d+r)*Cos(a));
            }
            panel.Patch(cloth,hero?112:28,hero?80:16,.69f,len,(u,t)=>Cloth(u,t),s<0);
            panel.Patch(cloth,28,16,.69f,len,(u,t)=>Cloth(u,t,-.013f),s>0);
            int trim=hero?Sea:keeper?Flax:Leather;
            panel.Patch(trim,72,4,.69f,.019f,(u,v)=>Cloth(u,.962f+.038f*v,.004f),s<0);
            foreach(float side in new[]{0f,.976f}){
                panel.Patch(trim,4,55,.017f,len,(u,v)=>Cloth(side+.024f*u,v,.004f),s<0);
                if(hero)panel.Line(Cord,47,.002f,t=>Cloth(side==0?.028f:.971f,t,.005f));
            }
            if(hero){
                panel.Line(Cord,96,.002f,u=>Cloth(u,.947f,.005f));
                panel.Line(Leather,96,.004f,u=>Cloth(u,1));
            }
            panel.Build(this);
        }

        void Doublet()
        {
            Skirt(0,-1);Skirt(1,1);
            var b=new Sculpt(chest);
            b.Loft(hero?Ink:skin,0,26,R(.399f,.097f,.093f),R(.488f,.064f,.068f,.008f),R(.611f,.056f,.056f,.02f));
            b.Loft(cloth,0,30,R(-.134f,.175f,.132f),R(-.052f,.18f,.141f),R(.09f,.151f,.102f));
            float fit=female?.91f:1;
            var bands=new[]{
                R(-.015f,.202f,.156f),R(.01f,.198f,.153f),R(.065f,.169f*fit,.128f),
                R(.127f,.163f*fit,.123f),R(.203f,.176f*fit,.14f),R(.29f,.198f*fit,.162f,.006f),
                R(.343f,.206f*fit,.154f,.008f),R(.41f,.214f*fit,.123f),R(.456f,.172f*fit,.102f),
                R(.483f,.105f,.085f)};
            Vector3 Torso(float a,float t,float push=0){
                float v=t*9;int k=Clamp((int)v,0,8);
                var r=Vector4.Lerp(bands[k],bands[k+1],v-k);
                float x=Cos(a),z=Sin(a);
                float fold=hero?.005f*Cos(12*a)*Sin(PI*t):.005f*Sin(16*a+5*t)+.004f*Sin(43*t+6*x);
                return V(x*(r.y+push+fold),r.x+.011f*Sin(4*a)*(1-t),
                    z*(r.z+push+fold)+r.w);
            }
            b.Patch(hero?Steel:cloth,hero?96:40,36,1.2f,.51f,(u,t)=>Torso(PI*2*u,hero?.051f+t*.949f:t),false,true);
            if(hero){
                // Layered ribs and a paired brass tide mark on breast and back plates.
                for(int j=0;j<3;j++){
                    float h=.23f+j*.093f;
                    b.Line(Rim,88,.004f,u=>Torso(u*2*PI,h+.061f*Abs(Cos(2*PI*u)),.002f));
                }
                for(int side=-1;side<=1;side+=2){
                    float a=side*PI*.5f;
                    for(int s=-1;s<=1;s+=2){
                        for(int j=0;j<3;j++){
                            float baseHeight=.448f+j*.063f;
                            b.Line(j==0?Brass:Rim,38,j==0?.004f:.006f,t=>Torso(a+s*t*1.12f,baseHeight+.224f*Sqrt(t),.004f),.32f);
                        }
                        b.Line(Brass,52,.0026f,t=>Torso(a+s*(.467f+.234f*(1-t)*Sin(t*10)),.54f+.072f*(1-t)*Cos(t*10),.008f),.39f);
                        b.Line(Brass,32,.0047f,t=>Torso(a+s*.158f*(1-Abs(2*t-1)),.351f+.29f*t,.01f));
                    }
                    b.Line(Rim,28,.006f,t=>Torso(a,.256f+.374f*t,.002f));
                    b.Stud(Brass,Torso(a,.499f,.014f),.013f);
                }
            }else{
                for(int j=0;j<6;j++)b.Stud(keeper?Brass:Leather,Torso(PI*.5f,.25f+.076f*j,.006f),.007f);
            }
            b.Loft(Leather,0,40,R(.012f,.204f,.159f),R(.068f,.182f*fit,.141f));
            for(int j=0;j<2;j++){
                float y=.027f+.013f*j;
                b.Line(Cord,112,.0068f,t=>V((.201f+.005f*Sin(t*6))*Cos(t*2*PI),y+.011f*Sin(12*t)+.0018f*Cos(221*t),.159f*Sin(t*2*PI)));
            }
            b.Line(Brass,28,.006f,t=>V(.039f*Cos(2*PI*t),.037f+.027f*Sin(2*PI*t),.168f));
            b.Loft(Leather,-.151f,22,R(-.108f,.048f,.031f,-.14f),R(-.096f,.072f,.05f,-.137f),R(-.031f,.071f,.047f,-.13f),R(.046f,.057f,.034f,-.115f));
            b.Loft(Hide,-.151f,22,R(-.05f,.064f,.047f,-.145f),R(-.017f,.071f,.049f,-.138f),R(.029f,.065f,.044f,-.126f));
            b.Stud(Brass,V(-.151f,-.043f,-.192f),.011f);
            int cowl=hero?Canvas:keeper?0x426062:kind%3==0?sleeve:cloth;
            int layers=hero||keeper?4:2;
            for(int j=0;j<layers;j++){
                int yarn=hero&&j==0?Sea:cowl;
                float idx=j;
                Vector3 Fold(float u,float t){
                    float a=u*PI*2,x=Cos(a),z=Sin(a);
                    float roll=Sin(t*PI);
                    float crease=.005f*Cos(9*a+idx+t)+.003f*Sin(16*a-2*t);
                    float r=(hero||keeper?.163f:.123f)-.014f*idx+.021f*roll+crease;
                    float width=(hero||keeper)?.078f:.052f;
                    float y=.399f+.032f*idx+.071f*t+.02f*Sin(2*a+.72f*idx)+crease-.052f*Abs(z)*(1-.38f*t);
                    return V((r+width*(1-.26f*idx)*(1-t*.56f))*x,y,z*(r+.019f)+.009f);
                }
                b.Patch(yarn,92,11,1.08f,.096f,Fold,false,true);
                if(hero||keeper)b.Line(j==0?Cord:yarn,92,.004f,t=>Fold(t,.16f));
            }
            if(hero||keeper){
                for(int j=0;j<2;j++)
                    b.Line(Cord,42,.005f,t=>V(.113f-.226f*t,.411f-.028f*Sin(PI*t)+j*.012f,.157f+.063f*Sin(PI*t)));
                b.Stud(Brass,V(.117f,.417f,.153f),.024f);
                b.Stud(Dark,V(.117f,.417f,.166f),.015f);
            }
            if(hero){
                b.Oval(Sea,-.117f,.391f,.144f,.039f,.03f,.034f);
                for(int j=0;j<2;j++){
                    int k=j;
                    Vector3 Tie(float u,float t){
                        float x=-.122f+.052f*(u-.5f)+(.047f-.075f*k)*t;
                        return V(x,.394f-(.211f+.076f*k)*t+.01f*Sin(u*6)*t,
                            .154f+.03f*Sin(PI*t)+.007f*Sin(9*u+6*t)-.018f*k);
                    }
                    b.Patch(Sea,12,24,.052f,.23f,Tie);
                    b.Patch(Sea,12,24,.052f,.23f,(u,t)=>Tie(u,t)+V(0,0,-.003f),true);
                }
            }
            b.Build(this);
            if(keeper)Lantern();
        }

        void Lantern()
        {
            prop=Joint(elbow[1],"Beacon",-.017f,-.34f,0);
            var lamp=new Sculpt(prop);
            lamp.Line(Brass,24,.007f,t=>V(0,-.116f+.119f*Sin(t*PI),.079f*Cos(t*PI)));
            lamp.Loft(Amber,0,14,R(-.292f,.074f,.074f),R(-.136f,.081f,.081f));
            lamp.Loft(Brass,0,14,R(-.317f,.09f,.09f),R(-.289f,.092f,.092f));
            lamp.Loft(Leather,0,14,R(-.142f,.103f,.103f),R(-.124f,.103f,.103f),R(-.088f,.042f,.042f));
            for(int j=0;j<6;j++){
                float a=PI*j/3f;
                var post=V(Cos(a)*.08f,0,Sin(a)*.08f);
                lamp.Rod(Brass,post+Vector3.down*.29f,post+Vector3.down*.135f,.006f,.006f);
            }
            lamp.Build(this);
        }

        void Limbs(int i,int s)
        {
            float leg=.414f;
            float reach=.39f;
            thigh[i]=Joint(hips,"Upper leg",s*(.145f),0,0);
            shin[i]=Joint(thigh[i],"Shin",0,-leg,0);
            foot[i]=Joint(shin[i],"Foot",0,-leg,0);
            var t=new Sculpt(thigh[i]);
            t.Loft(Rock,0,32,R(-leg-.051f,.052f,.057f),R(-leg-.024f,.074f,.078f),
                R(-leg,.076f,.084f,.007f),R(-.324f,.073f,.081f,.004f),R(-.307f,.084f,.087f),
                R(-.288f,.078f,.083f),R(-.255f,.088f,.097f),R(-.135f,.094f,.107f),
                R(-.032f,.098f,.111f),R(.065f,.091f,.102f));
            t.Build(this);
            var k=new Sculpt(shin[i]);
            k.Loft(Slate,0,32,R(-leg-.024f,.053f,.062f),R(-leg,.054f,.061f),
                R(-leg+.027f,.059f,.061f),R(-leg+.042f,.054f,.053f),R(-.281f,.049f,.052f),
                R(-.254f,.057f,.062f,-.004f),R(-.241f,.053f,.061f,-.008f),R(-.188f,.065f,.071f,-.01f),
                R(-.122f,.076f,.084f,-.014f),R(-.069f,.075f,.079f,-.007f),R(.015f,.063f,.066f));
            {
                k.Oval(Rock,0,-.038f,.046f,.085f,.102f,.074f);
                k.Rod(Bone,V(0,-.04f,.104f),V(0,-.26f,.055f),.029f,.003f);
            }
            k.Build(this);
            var f=new Sculpt(foot[i]);
            {
                for(int j=-1;j<=1;j+=2)
                    f.Loft(Ink,j*.04f,26,R(-.114f,.039f,.107f,.048f),R(-.099f,.045f,.118f,.047f),
                        R(-.041f,.039f,.093f,.029f),R(.018f,.034f,.057f));
            }
            f.Build(this);

            arm[i]=Joint(chest,"Shoulder",s*(.32f),.37f,0);
            elbow[i]=Joint(arm[i],"Forearm",0,-reach,0);
            var a=new Sculpt(arm[i]);
            a.Loft(Ink,0,8,R(-reach-.038f,.047f,.054f),R(-reach,.067f,.073f),R(-.268f,.077f,.083f),R(-.25f,.065f,.074f),R(-.231f,.079f,.082f),R(-.213f,.077f,.08f),R(-.098f,.094f,.099f),R(-.066f,.094f,.101f),R(.012f,.084f,.091f),R(.054f,.055f,.062f));
            {
                a.Oval(Rock,.03f*s,-.012f,0,.158f,.174f,.157f);
                a.Oval(Slate,0,-.154f,0,.102f,.174f,.115f);
                for(int j=0;j<6;j++)
                    a.Rod(Slate,V(.021f*s,.059f,.097f-j*.038f),V(s*(.145f+.052f*Mathf.Sin(j)),.177f+.049f*Mathf.Sin(j*2),.123f-j*.073f),.054f,.002f);
                a.Gem(Violet,.07f*s,.018f,.155f,.047f,.09f,.038f);
            }
            a.Build(this);
            var e=new Sculpt(elbow[i]);
            e.Loft(Rock,0,8,R(-reach,.051f,.053f),R(-.115f,.133f,.124f),R(.026f,.069f,.07f));
            e.Oval(Slate,0,-reach-.022f,0,.077f,.104f,.076f);
            {
                for(int j=-1;j<=1;j++)
                    e.Rod(Bone,V(j*.048f,-reach-.041f,.022f),V(j*.066f,-reach-.19f,.079f),.031f,0);
            }
            e.Build(this);
        }

        void Stag()
        {
            var stone=new Sculpt(chest);
            stone.Loft(Slate,0,48,R(-.163f,.166f,.148f),R(-.098f,.244f,.17f),
                R(-.03f,.232f,.16f),R(.054f,.191f,.151f),R(.119f,.207f,.155f),
                R(.19f,.246f,.19f),R(.269f,.321f,.222f),R(.353f,.36f,.231f),
                R(.416f,.318f,.213f),R(.479f,.237f,.173f),R(.525f,.14f,.12f,.032f),
                R(.638f,.111f,.118f,.102f));
            stone.Oval(Violet,0,.28f,.199f,.085f,.136f,.061f);
            var mask=new Sculpt(head);
            mask.Loft(Bone,0,48,R(-.149f,.04f,.057f,.267f),R(-.121f,.064f,.081f,.246f),
                R(-.085f,.074f,.106f,.212f),R(-.03f,.08f,.122f,.17f),R(.028f,.096f,.14f,.118f),
                R(.066f,.12f,.154f,.089f),R(.11f,.143f,.151f,.058f),R(.148f,.134f,.144f,.04f),
                R(.197f,.123f,.124f,.029f),R(.222f,.107f,.103f,.013f),R(.251f,.064f,.066f));
            mask.Oval(Ink,0,-.112f,.31f,.064f,.047f,.039f);
            mask.Oval(Slate,0,-.154f,.236f,.046f,.023f,.067f);
            for(int s=-1;s<=1;s+=2){
                for(int j=0;j<5;j++){
                    float y=.374f-j*.053f,width=.275f-.029f*j;
                    stone.Rod(Rock,V(s*width,y+.036f,.096f),V(s*.104f,y-.022f,.204f),.048f,.032f);
                    stone.Rod(Bone,V(s*.104f,y-.022f,.204f),V(s*.055f,y-.053f,.251f),.027f,.004f);
                }
                for(int j=0;j<24;j++){
                    float a=j*.129f,y=.43f+.043f*Mathf.Cos(j*2f);
                    stone.Rod(j%3==0?Rock:Ink,V(.21f*s*Mathf.Sin(a),y,.154f*Mathf.Cos(a)),
                        V(.286f*s*Mathf.Sin(a),y-.115f-.091f*Mathf.Abs(Mathf.Cos(2*j)),.249f*Mathf.Cos(a)-.049f),.046f,.002f,8);
                }
                mask.Oval(Ink,s*.105f,.089f,.152f,.048f,.04f,.047f);
                mask.Oval(Violet,s*.115f,.091f,.185f,.023f,.015f,.016f);
                mask.Rod(Bone,V(s*.048f,.108f,.201f),V(s*.159f,.142f,.137f),.018f,.022f);
                mask.Rod(Slate,V(s*.11f,.147f,.018f),V(s*.212f,.211f,-.04f),.032f,.051f);
                mask.Rod(Slate,V(s*.212f,.211f,-.04f),V(s*.287f,.262f,-.128f),.051f,.002f);
                mask.Oval(Leather,s*.193f,.213f,-.007f,.046f,.034f,.016f);
                mask.Oval(0x121315,s*.036f,-.106f,.341f,.013f,.009f,.009f);
                // Branched, tapered antlers with raised burrs at the pedicles.
                Vector3 P(float x,float y,float z)=>V(s*x,y+(s<0?.013f:0),z);
                void Antler(float size,params Vector3[] line){
                    float radius=size;
                    for(int k=1;k<line.Length;k++){
                        float end=size*Mathf.Pow(1f-k/(line.Length-1f),.68f);
                        mask.Rod(k==line.Length-1?Bone:Rock,line[k-1],line[k],radius,end,14);
                        if(end>0){
                            var p=line[k];mask.Oval(Rock,p.x,p.y,p.z,end,end,end);
                        }
                        radius=end;
                    }
                }
                var basePoint=P(.084f,.192f,0);
                var burr=P(.132f,.268f,-.021f);
                var bend=P(.316f,.372f,-.189f);
                var fork=P(.429f,.452f,-.272f);
                Antler(.049f,basePoint,burr,P(.197f,.323f,-.069f),bend,fork,
                    P(.523f,.544f,-.267f),P(.567f,.647f,-.189f),P(.559f,.732f,-.116f));
                Antler(.025f,burr,P(.159f,.309f,.079f),P(.182f,.398f,.14f),P(.156f,.473f,.147f));
                Antler(.026f,bend,P(.316f,.454f,-.098f),P(.323f,.55f,-.033f),P(.297f,.654f,-.021f));
                Antler(.024f,fork,P(.441f,.566f,-.208f),P(.424f,.696f,-.141f));
                Antler(.019f,fork,P(.532f,.456f,-.273f),P(.631f,.521f,-.232f));
                mask.Rod(Bone,P(.102f,.219f,-.009f),P(.115f,.239f,-.015f),.055f,.052f,24);
            }
            stone.Build(this);
            mask.Build(this);
        }

        public void Pose(float speed,float strike,float hit,bool grounded)
        {
            if(!hips)return;
            if(spirit){StagPose(speed,strike,hit,grounded);return;}
            float dt=Time.deltaTime,time=Time.time+kind*1.91f;
            // Cadence follows metres travelled. Shorten ground contact as the run
            // develops a flight phase. The caller continues to own root movement.
            stride=MoveTowards(stride,Clamp(speed,0,7.4f),dt*23);
            float move=SmoothStep(0,1,Clamp01(stride/.83f));
            float run=SmoothStep(0,1,InverseLerp(1.55f,4.2f,stride));
            float fast=InverseLerp(3.4f,7.4f,stride);
            float rate=.74f+.155f*stride+.11f*run;
            float contact=Min(.56f,Lerp(.61f,.683f,run)*rate/Max(.01f,stride));
            phase=Repeat(phase+dt*rate*move,1);
            float beat=Cos(2*PI*(phase-.5f*contact));
            float weight=move*(grounded?1:0);
            float breath=Sin(2.4f*time),sway=Sin(1.51f*time);
            float windup=Sin(PI*Clamp01(strike/.5f));
            float cast=Sin(PI*Clamp01((strike-.18f)/.82f));
            float recoil=Clamp01(hit);
            float sort=dock && female ? (1-move)*SmoothStep(0,1,.59f+.49f*Sin(time*1.14f)) : 0;
            float lean=43*sort;
            float ground=0;
            if(grounded && Physics.Raycast(transform.position+Vector3.up*.37f,Vector3.down,
                out var floor,.62f,1,QueryTriggerInteraction.Ignore))
                ground=Clamp(floor.point.y-transform.position.y,-.22f,.13f);
            float rise=Lerp(-.063f*(1-beat*beat),-.102f*beat*beat+.011f,run)*weight;
            rise+=.014f*(1-move)*(1-sort)-.014f*weight*Clamp01(stride-1.4f);
            hips.localPosition=V(-.018f*beat*weight+.008f*sway*(1-weight),
                (lift+rise-.054f*cast-.091f*sort)*height+ground-.004f,0);
            float twist=Sin(2*PI*(phase-.5f*contact))*weight;
            hips.localRotation=Quaternion.Euler(0,-6*twist,0);
            chest.localPosition=V(0,.08f+.003f*breath,0);
            chest.localRotation=Quaternion.Euler((keeper?5:dock?7:1)+lean+10*run-13*windup+21*cast-17*recoil+.83f*breath,
                15*twist+37*windup-46*cast,2.6f*beat*weight+4*cast);
            head.localRotation=Quaternion.Euler(12*sort-6*run-1.4f*breath,-8*twist-21*windup+24*cast+(hero?2:8)*Sin(time*.71f),-1.8f*sway);
            if(plume)plume.localRotation=Quaternion.Euler(5*Sin(time*3)+12*run+4*beat*weight,6*Sin(time*2.4f),4*sway);
            for(int i=0;i<2;i++){
                int s=2*i-1;
                float p=Repeat(phase+.5f*i,1);
                float reach=.5f*stride*contact/rate;
                float swing=Clamp01((p-contact)/(1-contact));
                float wave=Sin(PI*swing);
                float travel=p<contact?reach-p*stride/rate:
                    Lerp(-reach,reach,SmoothStep(0,1,swing))-.064f*move*Sin(2*PI*swing);
                float pitch=move*(wave*(22+38*run)*Cos(PI*swing)-9*wave);
                float high=move*wave*(.079f+.18f*run+.079f*fast)*(1+.41f*Cos(PI*swing));
                float spread=.011f+.013f*(1-weight);
                var target=V(s*(Hip+spread)*width,.096f*height+ground+high-.004f,travel);
                Vector3 normal=Vector3.up;
                if(grounded && (hero||move<.95f) && Physics.Raycast(transform.TransformPoint(target)+Vector3.up*.29f,Vector3.down,
                    out var contactPoint,.59f,1,QueryTriggerInteraction.Ignore)&&contactPoint.normal.y>.65f){
                    target.y+=Clamp(contactPoint.point.y-transform.position.y-ground,-.123f,.115f)*(1-wave);
                    normal=Vector3.Lerp(Vector3.up,contactPoint.normal,1-wave).normalized;
                }
                // Two equal segments solved in hip space, with the knee biased forward.
                Vector3 ankle=hips.InverseTransformPoint(transform.TransformPoint(target))-thigh[i].localPosition;
                float knee=2*Rad2Deg*Acos(Clamp(ankle.magnitude/(2*Leg),.03f,.9999f));
                float hip=-Atan2(ankle.z,-ankle.y)*Rad2Deg-.5f*knee;
                float abduction=Atan2(ankle.x,-ankle.y)*Rad2Deg;
                if(!grounded){
                    hip=i==0?-14:-71;knee=i==0?56:89;pitch=i==0?39:8;
                }
                thigh[i].localRotation=Quaternion.AngleAxis(abduction,Vector3.forward)*Quaternion.AngleAxis(hip,Vector3.right);
                shin[i].localRotation=Quaternion.Euler(knee,0,0);
                foot[i].rotation=Quaternion.FromToRotation(Vector3.up,normal)*transform.rotation*Quaternion.Euler(pitch,s*6,0);
                float hem=hip*.78f+5f+.83f*sway;
                tail[i].localRotation=Quaternion.Euler(hem,0,s*(1+run*3));
                float swingArm=s*twist;
                float upper=7+12*run+1.8f*sway+(19+23*run)*swingArm;
                float lower=-17-42*run-3*breath-5*move;
                if(sort>0){
                    upper=Lerp(upper,-49+3*Sin(time*3+i),sort);
                    lower=Lerp(lower,-18+4*Sin(time*2+i),sort);
                }
                if(i==1&&keeper){upper=-5;lower=-64;}
                if(i==1&&hero){upper-=99*windup+77*cast;lower+=9*cast-26*windup;}
                arm[i].localRotation=Quaternion.Euler(upper,0,s*((hero?10:8)-10*sort+4*run+13*windup+(grounded?0:26)));
                elbow[i].localRotation=Quaternion.Euler(lower,0,0);
                if(i==1&&prop)prop.rotation=transform.rotation*Quaternion.Euler(3*Sin(time*2.3f),0,3*sway);
            }
            if(lastHit!=recoil){
                foreach(var pair in palette)pair.Value.SetColor("_EmissionColor",Emission(pair.Key,recoil));
                lastHit=recoil;
            }
        }

        void StagPose(float speed,float strike,float hit,bool grounded)
        {
            if (!hips) return;
            float dt=Time.deltaTime;
            float time=Time.time+(keeper?2:0);
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(speed/5f),dt*6);
            phase=Mathf.Repeat(phase+dt*(5.8f+Mathf.Min(7.4f,speed)*.94f),2*Mathf.PI);
            float gait=grounded?stride:0f;
            float step=Mathf.Sin(phase), breath=Mathf.Sin(time*2.8f);
            float windup=Mathf.Sin(Mathf.PI*Mathf.Clamp01(strike/.5f));
            float cast=Mathf.Sin(Mathf.PI*Mathf.Clamp01((strike-.18f)/.82f));
            float recoil=Mathf.Clamp01(hit);
            float sway=Mathf.Sin(time*1.32f);
            float sink=spirit?.031f:0;
            // The capsule's skin and the standing surface can differ on slopes.
            // Adjust the visual rig only, leaving physics and root motion untouched.
            float ground=0;
            if(grounded && Physics.Raycast(transform.position+Vector3.up*.36f,Vector3.down,
                out var floor,.61f,1,QueryTriggerInteraction.Ignore))
                ground=Mathf.Clamp(floor.point.y-transform.position.y,-.21f,.09f)-.009f;
            hips.localPosition=V(.027f*Mathf.Cos(phase)*gait+.009f*sway*(1-gait),
                lift+ground-sink-.003f-.13f*gait*step*step-.054f*cast,0);
            chest.localPosition=V(0,.08f+.005f*breath,0);
            hips.localRotation=Quaternion.Euler(0,-9f*step*gait,0);
            chest.localRotation=Quaternion.Euler((spirit?12:0)+stride*9-13*windup+23*cast-17*recoil+breath,
                20*step*gait+41*windup-55*cast,-step*gait*4+4*cast);
            head.localRotation=Quaternion.Euler(-4*stride-2*breath,-9*step*gait-24*windup+31*cast+4*Mathf.Sin(time),0);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float swing=side*step*gait;
                float bend=Mathf.Max(0,-side*Mathf.Cos(phase))*gait;
                float knee=grounded ? (spirit?28:7)+65*bend+17*cast : (i==0?42:82);
                float hip=grounded ? -36*swing-knee*.5f : (i==0?8:-73);
                thigh[i].localRotation=Quaternion.Euler(hip,0,side*(spirit?8:2));
                shin[i].localRotation=Quaternion.Euler(knee,0,0);
                foot[i].localRotation=Quaternion.Euler(-(hip+knee)+25*bend,side*(spirit?11:5),-side*(spirit?8:2));
                foot[i].localPosition=Vector3.down*(spirit?.414f:.376f);
                if(grounded && gait<.82f){
                    float weight=1-gait/.82f;
                    var ankle=foot[i].position;
                    if(Physics.Raycast(ankle+Vector3.up*.24f,Vector3.down,out var contact,
                        .53f,1,QueryTriggerInteraction.Ignore) && contact.normal.y>.65f){
                        float sole=spirit?.114f:.105f;
                        float delta=contact.point.y+sole/contact.normal.y-.011f-ankle.y;
                        foot[i].position=ankle+Vector3.up*(weight*Mathf.Clamp(delta,-.047f,.047f));
                        var angle=Quaternion.FromToRotation(foot[i].up,contact.normal);
                        foot[i].rotation=Quaternion.Slerp(Quaternion.identity,angle,weight)*foot[i].rotation;
                    }
                }
                float upper=33*swing+4+2*sway, lower=-19-30*stride-3*breath;
                if(i==1)
                {
                    upper=keeper?-6:upper*.37f-11-121*windup-66*cast;
                    lower=keeper?-63:lower-14*windup+17*cast;
                }
                if(spirit){ upper-=11+32*windup+74*cast; lower-=9; }
                arm[i].localRotation=Quaternion.Euler(upper,0,side*((spirit?16:10)+16*windup+(grounded?0:32)));
                elbow[i].localRotation=Quaternion.Euler(lower,0,0);
            }
            if(lastHit!=recoil)
            {
                foreach(var pair in palette) pair.Value.SetColor("_EmissionColor",Emission(pair.Key,recoil));
                lastHit=recoil;
            }
        }

        void OnDestroy()
        {
            if(patina)Destroy(patina);
            foreach (var m in generated) if (m) Destroy(m);
            foreach (var m in palette.Values) if (m) Destroy(m);
        }
    }
}

