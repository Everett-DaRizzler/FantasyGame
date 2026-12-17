using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Shapes and transforms are generated once. Only the ground cover and nearby
    // colliders follow the player, anchored to repeatable, world-space cells.
    public sealed class Woodland : MonoBehaviour
    {
        Transform hero;
        Material mat;
        Texture2D atlas;
        System.Random dice = new(86794);
        float R(float a=0,float b=1)=>Lerp(a,b,(float)dice.NextDouble());
        static Vector3 Axis(float a)=>new(Sin(a),0,Cos(a));
        static readonly Vector3 Y=Vector3.up;
        static Color Tint(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);

        // Four masks: distant fir, distant birch, fir bough and birch spray.
        // Brush strokes are tapered, with secondary shoots and masses of leaves.
        const int W=512;
        Color32[] canvas;
        int ox,oy;
        void Stroke(Vector2 a,Vector2 b,float radius,float lum) {
            int steps=1+(int)Max(Abs(b.x-a.x),Abs(b.y-a.y));
            byte l=(byte)Clamp(lum,0,255);
            Color32 c=new(l,l,l,255);
            for(int j=0;j<=steps;j++){
                float t=(float)j/steps;
                Vector2 p=Vector2.LerpUnclamped(a,b,t);
                int r=(int)(radius*(1-.8f*t));
                int x=(int)p.x,y=(int)p.y;
                if(x<=r+4||x>=W-r-5||y<=r+4||y>=W-r-5)continue;
                for(int u=-r;u<=r;u++)for(int v=-r;v<=r;v++)
                    canvas[ox+x+u+2*W*(oy+y+v)]=c;
            }
        }
        // A pointed blade with a lighter midrib and asymmetric serrations.
        void Leaf(Vector2 root){
            Vector2 dir=new Vector2(R(-1,1),R(-1,.54f)).normalized;
            Vector2 side=new(-dir.y,dir.x);
            float length=R(10,23),width=length*R(.28f,.44f);
            float sun=R(148,241);
            for(int j=0;j<length;j++){
                float t=j/length;
                float r=width*Pow(Sin(PI*t),.61f)*(1.32f-.78f*t)*(j%3==0?.89f:1);
                for(int k=-(int)r;k<=r;k++){
                    var p=root+dir*j+side*k;
                    int x=RoundToInt(p.x),y=RoundToInt(p.y);
                    if(x<5||x>=W-5||y<5||y>=W-5)continue;
                    byte v=(byte)Min(255,sun*(k<0?.86f:k==0?1.13f:1f)*(.92f+.13f*t));
                    canvas[ox+x+2*W*(oy+y)]=new Color32(v,v,v,255);
                }
            }
        }
        Texture2D MakeAtlas() {
            canvas=new Color32[4*W*W];
            for(int i=0;i<canvas.Length;i++)canvas[i]=new Color32(186,186,186,0);
            for(int q=0;q<4;q++){
                ox=q%2*W;oy=q/2*W;
                bool crown=q<2, birch=(q&1)!=0;
                Stroke(new(256,8),new(256,birch?411:493),crown?10:4,108);
                int shoots=crown?65:birch?26:48;
                for(int j=0;j<shoots;j++){
                    float t=j/(float)shoots;
                    int s=j%2==0?1:-1;
                    Vector2 a=new(256,(crown?100:10)+t*(crown?390:458));
                    float length=R(.42f,1)*200*(crown?Pow(1-t,1.23f):1-.87f*t);
                    Vector2 b=a+new Vector2(length*s,crown?R(-33,22):R(18,73));
                    if(birch){
                        float a1=j*2.4f, spread=Pow(R(),.42f);
                        b=new(256+Cos(a1)*spread*181,(crown?308:274)+Sin(a1)*spread*(crown?144:161));
                        a=new(256,Clamp(b.y-R(46,139),10,400));
                    }
                    Stroke(a,b,crown?2:1.2f,119);
                    for(int k=0;k<(crown?13:birch?8:14);k++){
                        Vector2 d=Vector2.Lerp(a,b,R(birch?.62f:.05f,1));
                        float power=R(.5f,1.2f);
                        Vector2 e=birch?d+new Vector2(R(-51,51),R(-51,51)):
                            d+new Vector2(R(6,37)*s*power,crown?R(-19,8):R(-33,42));
                        Stroke(d,e,R(.8f,2.4f),R(110,182));
                        for(int l=0;l<(birch?7:11);l++){
                            Vector2 u=Vector2.Lerp(d,e,R());
                            if(birch){
                                if(crown)Stroke(u,u+new Vector2(R(-13,13),R(-15,8)),R(2,4.6f),R(138,255));
                                else if(l<5)Leaf(u);
                            }else{
                                Stroke(u,u+new Vector2(s*R(0,9),R(-11,8)),R(.25f,1.25f),R(125,255));
                            }
                        }
                    }
                }
            }
            var texture=new Texture2D(W*2,W*2,TextureFormat.RGBA32,true){name="Needles and silver birch",filterMode=FilterMode.Trilinear,anisoLevel=3};
            texture.SetPixels32(canvas);texture.Apply(true,true);canvas=null;
            return texture;
        }

        readonly List<Vector3> pos=new(),normals=new();
        readonly List<Vector4> uv=new();
        readonly List<Color32> tint=new();
        readonly List<int> indices=new();
        void V(Vector3 p,Vector3 n,Color c,float u=0,float v=0,float kind=4,float wind=0){
            pos.Add(p);normals.Add(n);tint.Add(c);uv.Add(new(u,v,kind,wind));
        }
        void Quad(int a,int b,int c,int d){
            indices.Add(a);indices.Add(b);indices.Add(c);
            indices.Add(c);indices.Add(d);indices.Add(a);
        }
        Mesh Bake(string label){
            var m=new Mesh{name=label};
            m.SetVertices(pos);m.SetNormals(normals);m.SetUVs(0,uv);m.SetColors(tint);m.SetTriangles(indices,0);
            pos.Clear();normals.Clear();uv.Clear();tint.Clear();indices.Clear();
            return m;
        }
        void Spray(Vector3 a,Vector3 b,Vector3 side,int type,Color c){
            float u=type%2*.5f,v=type/2*.5f;
            Vector3 normal=(Y*.73f+Vector3.Cross(b-a,side).normalized*.63f).normalized;
            Vector3 spread=side.normalized*.41f;
            float wind=type<2?1.2f:.85f;
            int i=pos.Count;
            float species=type%2*.25f;
            V(a-side,normal-spread,c*.58f,u,v,species,.06f);
            V(a+side,normal+spread,c*.61f,u+.5f,v,species,.06f);
            if(type==3){
                // Arch the shoots and twist their outer leaves off the stem plane.
                Vector3 bow=(a+b)*.5f+Y*Min(.21f,(b-a).magnitude*.19f);
                Vector3 curl=side+normal*(side.magnitude*.18f);
                V(bow-curl,normal-spread,c*.87f,u,v+.25f,species,.39f);
                V(bow+curl,normal+spread,c*.94f,u+.5f,v+.25f,species,.39f);
                Quad(i,i+1,i+3,i+2);
                i+=2;
            }
            V(b+side,normal+spread,c*1.15f,u+.5f,v+.5f,species,wind);
            V(b-side,normal-spread,c*1.04f,u,v+.5f,species,wind);
            Quad(i,i+1,i+2,i+3);
        }
        void Limb(Vector3 a,Vector3 b,float width,float tip,bool white,int sides=6){
            Vector3 along=(b-a).normalized;
            Vector3 x=Vector3.Cross(along,Abs(along.z)>.8f?Vector3.right:Vector3.forward).normalized;
            Vector3 z=Vector3.Cross(x,along);
            for(int j=0;j<=sides;j++){
                float t=j/(float)sides;
                Vector3 n=x*Cos(t*2*PI)+z*Sin(t*2*PI);
                Color c=white?Tint(0xdad7c3):Tint(0xaa937b);
                float u=t*Max(1,width*6);
                int i=pos.Count;
                V(a+n*width,n,c*.85f,u,a.y,white?2:1);
                V(b+n*tip,n,c,u,b.y,white?2:1);
                if(j>0)Quad(i-2,i,i+1,i-1);
            }
        }
        Mesh Tree(bool birch,bool far,bool middle=false) {
            Color canopy=birch?Tint(0xb6a346):Tint(0x4b6544);
            float h=birch?12:17;
            if(far){
                for(int j=0;j<3;j++)Spray(-Y*.75f,Y*(h+1),Axis(j*PI/3)*(birch?4.8f:4.88f),birch?1:0,canopy*(.76f+j*.095f));
                // Break the distant silhouette into separate tiers as it approaches.
                if(middle){
                    Limb(-Y*.8f,Y*h,birch?.24f:.36f,.025f,birch,5);
                    for(int j=0;j<46;j++){
                        float u=j/46f;
                        Vector3 dir=Axis(2.4f*j),side=Vector3.Cross(dir,Y);
                        float reach=birch?R(1.8f,3.6f)*(1-.52f*u):R(2.28f,4.1f)*(1-.87f*u);
                        var a=Y*(h*Lerp(birch?.24f:.14f,.985f,u));
                        var b=a+dir*reach+Y*(birch?R(2.2f,4.2f)*(1-.55f*u):R(-1,.1f)+u);
                        Spray(a,b,(side+Y*R(-1.1f,1.1f))*(birch?1.59f:reach*.46f),birch?3:2,canopy*R(.72f,1.19f));
                    }
                }
            }else{
                Vector3 lean=Axis(R(0,6))*R(.25f,birch?1.96f:.88f);
                float thick=birch?.246f:.365f;
                Limb(-Y*.85f,Y*.67f+lean*.035f,thick*1.65f,thick,birch,12);
                Limb(Y*.67f+lean*.035f,Y*h*.97f+lean,thick,.035f,birch,12);
                for(int j=0;j<8;j++)
                    Limb(.62f*Y,Axis(j*2.4f)*R(.57f,1.28f)-Y*.71f,thick*.46f,.05f,false);
                int total=birch?32:95;
                for(int j=0;j<total;j++){
                    float u=j/(float)total;
                    float t=Lerp(birch?.23f:.145f,.984f,u)+R(-.015f,.015f);
                    Vector3 start=(Y*h+lean)*t;
                    Vector3 dir=Axis(j*2.4f+R(-.29f,.29f));
                    Vector3 side=Vector3.Cross(dir,Y);
                    float length=birch?R(1.95f,3.64f)*(1-.42f*u):R(2.35f,4.15f)*(1-.88f*u);
                    Vector3 end=start+dir*length+Y*(birch?R(1.9f,4.24f)*(1-.59f*u):R(-.94f,.04f)+u*.97f);
                    var elbow=Vector3.Lerp(start,end,.5f)+Y*R(-.37f,.17f)+side*R(-.19f,.24f);
                    float w=(birch?.078f:.056f)*(1-.67f*u);
                    Limb(start,elbow,w,w*.55f,birch&&j<16,5);
                    Limb(elbow,end,w*.57f,.008f,false,4);
                    if(birch){
                        Color sun=Color.Lerp(Tint(0x95ad3c),Tint(0xedb13e),R())*R(.82f,1.11f);
                        for(int k=0;k<8;k++) {
                            var fork=Vector3.Lerp(elbow,end,k/8f);
                            Vector3 peak=fork+side*R(-1.39f,1.39f)+dir*R(.18f,1.16f)+Y*R(-.38f,1.56f);
                            Limb(fork,Vector3.Lerp(fork,peak,.58f),.018f,.005f,false,3);
                            Spray(fork,peak,(Axis(k*1.05f+j)+Y*R(-.54f,.54f))*R(.61f,1.17f),3,sun);
                            if(k%2==0)Spray(peak,peak+dir*.43f-Y*R(.53f,1.48f),side*.52f,3,sun*.89f);
                        }
                    }else{
                        Color fine=canopy*R(.75f,1.18f);
                        Spray(start,end,side*(length*.44f),2,fine);
                        Spray(start,end,(side*.31f+Y*.64f)*(length*.5f),2,fine);
                        Spray(start,end,(side*.36f-Y*.62f)*(length*.53f),2,fine);
                        if(j<79)for(int s=-1;s<=1;s+=2){
                            var fork=Vector3.Lerp(elbow,end,R(.04f,.7f));
                            Spray(fork,fork+dir*length*.31f+side*(s*length*.19f)-Y*R(.46f,1.21f),side*.52f,2,fine*.84f);
                        }
                    }
                }
            }
            return Bake((far?"Distant ":"")+(birch?"Silver birch":"Fir"));
        }
        Mesh Meadow(bool flower) {
            for(int j=0;j<(flower?8:38);j++){
                Vector3 basePoint=Axis(j*2.4f)*R(.05f,.57f)-Y*.12f;
                Vector3 bend=Axis(j*2.4f)*R(.06f,flower?.21f:.39f);
                Vector3 side=Vector3.Cross(Axis(j*3.7f),Y)*(flower?.005f:R(.006f,.015f));
                float h=flower?R(.54f,.83f):R(.24f,.65f);
                Color c=Color.Lerp(Tint(0x658343),Tint(0xdcc178),R())*R(.69f,1);
                Vector3 mid=basePoint+bend*.25f+Y*h*.72f;
                Vector3 tip=basePoint+Y*h+bend;
                Vector3 n=(Y+Axis(j*2.3f)).normalized;
                int i=pos.Count;
                float bury=Max(0,basePoint.magnitude*.47f-.08f);
                V(basePoint-side-Y*bury,n,c*.32f);V(basePoint+side-Y*bury,n,c*.32f);
                V(mid+side*.71f,n,c*.73f,0,0,4,.16f);V(mid-side*.71f,n,c*.73f,0,0,4,.16f);
                V(tip,n,c,0,0,4,.52f);
                Quad(i,i+1,i+2,i+3);
                indices.Add(i+3);indices.Add(i+2);indices.Add(i+4);
                if(!flower)continue;
                Color petal=j%3==0?Tint(0xffbd48):j%3==1?Tint(0xfff9da):Tint(0x9273e1);
                Vector3 tilt=Axis(j*1.79f)*.6f;
                for(int k=0;k<6;k++){
                    Vector3 along=Axis(k*PI/3),across=Vector3.Cross(along,Y)*.017f;
                    Vector3 a=tip+along*.034f+Y*(.016f+Vector3.Dot(tilt,along)*.04f);
                    i=pos.Count;
                    V(tip,Y,Tint(0xebae32),0,0,4,.52f);
                    V(a-across,Y,petal,0,0,4,.52f);
                    V(a+along*.022f+Y*(j%3==2?.036f:.009f),Y,petal,0,0,4,.52f);
                    V(a+across,Y,petal,0,0,4,.52f);
                    Quad(i,i+1,i+2,i+3);
                }
            }
            return Bake(flower?"Harebells and daisies":"Meadow grass");
        }

        Mesh Fern(){
            for(int j=0;j<9;j++){
                Vector3 dir=Axis(j*2.4f),side=Vector3.Cross(dir,Y);
                float stem=R(.52f,.92f);
                Color c=Color.Lerp(Tint(0x687b37),Tint(0x364f2a),R());
                Vector3 a=-Y*.12f;
                for(int k=1;k<=15;k++){
                    float t=k/15f;
                    Vector3 b=dir*(stem*t)+Y*(stem*(1.84f*t-1.4f*t*t));
                    int i=pos.Count;
                    V(a-side*.008f,Y,c);V(a+side*.008f,Y,c);
                    V(b+side*.007f,Y,c);V(b-side*.007f,Y,c);
                    Quad(i,i+1,i+2,i+3);
                    for(int s=-1;s<=1;s+=2){
                        float arc=Sin(PI*t);
                        var root=Vector3.Lerp(a,b,s<0?.22f:.43f);
                        Vector3 leaf=side*s*(.136f*arc)+dir*(.038f+arc*.031f)-Y*(arc*.018f);
                        Vector3 n=(Y+side*(s*.56f)+dir*(t-.5f)).normalized;
                        Color blade=c*(.66f+.31f*t+.09f*Sin(j*6.1f+k*3.3f+s));
                        i=pos.Count;
                        V(root,n,blade*.76f);
                        V(root+leaf*.37f+(b-a)*.32f+Y*.009f,n,blade);
                        V(root+leaf,n,blade*1.13f,0,0,4,.055f);
                        V(root+leaf*.42f-(b-a)*.25f,n,blade*.91f);
                        Quad(i,i+1,i+2,i+3);
                    }
                    a=b;
                }
            }
            return Bake("Bracken");
        }
        Mesh Boulder(int shape){
            const int slices=13;
            for(int k=0;k<=7;k++){
                float t=PI*k/7;
                for(int j=0;j<=slices;j++){
                    float u=(j%slices)*PI*2/slices;
                    Vector3 n=Axis(u)*Sin(t)-Y*Cos(t);
                    float scale=.91f+.135f*Sin(3*u+1.3f*t)*Sin(t)+.1f*Sin(5*u)*Sin(t);
                    int i=pos.Count;
                    Vector3 edge=n*scale;
                    if(shape==0){edge.y=Clamp(edge.y,-.57f,.58f)+.18f*edge.x;edge.z+=.32f*edge.x;}
                    if(shape==1){edge.x+=.37f*edge.z;edge.z=Clamp(edge.z,-.59f,.62f);edge.y+=.15f*Sin(edge.x*5);}
                    V(edge,n,Color.Lerp(Color.white,Tint(0xa4ad86),Clamp01(n.y*.65f+Sin(5*u)*.48f)),j*3f/slices,t*.71f,3);
                    if(j>0&&k>0)Quad(i-slices-2,i-slices-1,i,i-1);
                }
            }
            var mesh=Bake("Moraine");if(shape!=2)mesh.RecalculateNormals();return mesh;
        }

        sealed class Stand {
            public readonly List<Matrix4x4> pine=new(),birch=new();
        }
        sealed class Batch {
            public Mesh model;
            public List<Matrix4x4> matrices=new();
            public bool shadows=true;
            public Batch(Mesh m,bool shade=true){model=m;shadows=shade;}
            public void Render(Material foliage){
                if(matrices.Count==0)return;
                var p=new RenderParams(foliage) {
                    receiveShadows=true,shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off,
                    lightProbeUsage=LightProbeUsage.Off
                };
                for(int i=0;i<matrices.Count;i+=500)
                    Graphics.RenderMeshInstanced(p,model,0,matrices,Min(500,matrices.Count-i),i);
            }
        }
        readonly Stand forest=new();
        readonly List<CapsuleCollider> trunks=new();
        Batch fir, birch, midFir, midBirch, farFir, farBirch, grass, flowers, bracken, stone, slab, rib, thicket;
        Batch[] batches;
        Vector3 lastTrees,lastGrass;

        public void Init(Transform player){
            hero=player;
            atlas=MakeAtlas();
            mat=new Material(Resources.Load<Material>("WoodlandMaterial")){enableInstancing=true};
            mat.SetTexture("_Spray",atlas);
            mat.SetTexture("_Bark",Surface.Mat("rope").GetTexture("_BaseMap"));
            mat.SetTexture("_BarkN",Surface.Mat("rope").GetTexture("_BumpMap"));
            mat.SetTexture("_Stone",Surface.Mat("rock").GetTexture("_BaseMap"));
            fir=new(Tree(false,false));birch=new(Tree(true,false));
            farFir=new(Tree(false,true),false);farBirch=new(Tree(true,true),false);
            midFir=new(Tree(false,true,true),false);midBirch=new(Tree(true,true,true),false);
            grass=new(Meadow(false),false);flowers=new(Meadow(true),false);
            bracken=new(Fern());stone=new(Boulder(2));slab=new(Boulder(0));rib=new(Boulder(1));
            for(int j=0;j<22;j++){
                Vector3 tip=Axis(j*2.4f)*R(.18f,.91f)+Y*R(.44f,1.26f);
                Spray(-Y*.08f,tip,Axis(j*2.4f+1.57f)*.55f,3,Color.Lerp(Tint(0x53733e),Tint(0x98a549),R()));
            }
            thicket=new(Bake("Whortleberry"));
            batches=new[]{fir,birch,midFir,midBirch,farFir,farBirch,stone,slab,rib,grass,flowers,bracken,thicket};

            // Preserve the original world stream independently of mesh complexity.
            dice=new System.Random(86794);
            for(int j=0;j<187716;j++)dice.NextDouble();

            float lookX=Valley.East(-124);
            // Sector order keeps instance bounds small for the renderer.
            for(int areaZ=-1800;areaZ<2700;areaZ+=200)
            for(int areaX=-1300;areaX<2300;areaX+=200)
            for(int i=0;i<625;i++){
                float x=areaX+8*(i%25)+R(1,7),z=areaZ+8*(i/25)+R(1,7);
                if(z>=2700||R()>=Valley.Density(x,z))continue;
                var p=Valley.At(x,z);
                if(p.y<.37f)continue;
                bool isBirch=R()<(x>800&&z<720?.86f:.075f);
                float h=R(.58f,1.42f),r=R(.67f,1.39f);
                // Leave a widening view across the lake from the east trail.
                float west=lookX-x, north=z+124;
                float depth=.766f*west+.643f*north;
                if(depth>1 && depth<190 && Abs(.643f*west-.766f*north)<5+.52f*depth)continue;
                var tr=Matrix4x4.TRS(p,Quaternion.Euler(0,R(0,360),0),new(r,h,r));
                (isBirch?forest.birch:forest.pine).Add(tr);
            }
            // Keep the horizon open between a sunlit birch and a darker fir.
            forest.birch.Add(Matrix4x4.TRS(Valley.At(-31.4f,-122.5f),Quaternion.Euler(0,80,0),new(1.07f,1.15f,1.07f)));
            forest.pine.Add(Matrix4x4.TRS(Valley.At(-13,-124),Quaternion.identity,new(1.32f,1.14f,1.32f)));
            var yards=new Vector2[]{new(-44,-36),new(-46,-20),new(-58,-9),new(-44,4),new(-47,23),new(-75,36),
                new(-41,-56),new(-23,-56),new(-64,-53),new(-40,56),new(-11,58),new(-9,5),new(-30,14),
                new(-30,-44),new(-32,-22),new(-32,37),new(-28,50),new(-57,8),new(-60,28),
                new(-45,45),new(-73,-21),new(-74,9),new(-52,-65),new(-29,-67),new(-9,-55),
                new(-41,-79),new(-62,-82),new(-49,-88),new(-37,-98),new(-67,-74)};
            for(int j=0;j<yards.Length;j++){
                Vector2 p=yards[j];
                forest.birch.Add(Matrix4x4.TRS(Valley.At(p.x,p.y),Quaternion.Euler(0,j*111,0),Vector3.one*(.71f+R(0,.29f))));
            }
            // Scattered copses break up the edge of the hamlet.
            for(int j=0;j<72;j++){
                float x=R(-216,-75),z=R(-110,95);
                if(Valley.Open(x,z))forest.pine.Add(Matrix4x4.TRS(Valley.At(x,z),Quaternion.Euler(0,j*41,0),Vector3.one*R(.57f,1.15f)));
            }
            // Low pioneers along the mill tailrace and the outer edge of the beacon.
            for(int j=0;j<28;j++){
                bool mill=j<16;
                float z=mill?Valley.MillZ+R(-32,-11):Valley.BeaconZ+R(-15,16);
                float x=mill?Valley.Channel(Valley.MillZ)-R(47,85):Valley.Road(z)+(j%2==0?1:-1)*R(14,27);
                if(!Valley.Open(x,z))continue;
                (mill?forest.birch:forest.pine).Add(Matrix4x4.TRS(Valley.At(x,z),Quaternion.Euler(0,j*73,0),Vector3.one*R(.43f,.84f)));
            }
            for(int stop=0;stop<Journey.Count;stop++){
                var foot=Journey.Stop(stop,out float yaw);
                var camera=foot+Quaternion.Euler(0,yaw,0)*new Vector3(.55f,0,-5);
                bool Obstructs(Matrix4x4 tr){
                    float dx=tr.m03-foot.x,dz=tr.m23-foot.z;
                    float cx=tr.m03-camera.x,cz=tr.m23-camera.z;
                    return dx*dx+dz*dz<36||cx*cx+cz*cz<42;
                }
                forest.birch.RemoveAll(Obstructs);
                forest.pine.RemoveAll(Obstructs);
            }
            bool AtRoof(Matrix4x4 m)=>Ward.Near(m.m03,m.m23,2.25f)
                ||(m.m03> -18&&m.m03<26&&m.m23>40&&m.m23<103);
            forest.pine.RemoveAll(AtRoof); forest.birch.RemoveAll(AtRoof);
            RefreshTrees();
            RefreshGrass();
        }
        void RefreshTrees(){
            lastTrees=hero.position;
            int used=0;
            void Assign(List<Matrix4x4> source,Batch near,Batch mid,Batch far,float radius){
                near.matrices.Clear();mid.matrices.Clear();far.matrices.Clear();
                foreach(var m in source){
                    Vector3 centre=m.GetColumn(3);
                    float d=(centre-lastTrees).sqrMagnitude;
                    if(d>310*310){far.matrices.Add(m);continue;}
                    if(d>84*84){mid.matrices.Add(m);continue;}
                    near.matrices.Add(m);
                    if(d>38*38)continue;
                    if(used==trunks.Count){
                        var go=new GameObject("Trunk");go.transform.SetParent(transform);
                        var col=go.AddComponent<CapsuleCollider>();
                        col.height=8;col.center=Y*3;
                        trunks.Add(col);
                    }
                    var block=trunks[used++];
                    block.transform.position=centre;
                    block.radius=radius*m.GetColumn(0).magnitude;block.enabled=true;
                }
            }
            Assign(forest.pine,fir,midFir,farFir,.37f);
            Assign(forest.birch,birch,midBirch,farBirch,.25f);
            while(used<trunks.Count)trunks[used++].enabled=false;
        }

        // Recycling a fixed toroidal grid keeps the cost of crossing one tile
        // proportional to the newly revealed strip, even during backtracking.
        const int Ring=9;
        sealed class Patch {
            public int x=int.MinValue, z=int.MinValue;
            public readonly List<Matrix4x4> shrub=new(5);
            public readonly List<Matrix4x4> grass=new(156),flowers=new(10),fern=new(16),rock=new(6),slab=new(6),rib=new(6);
        }
        readonly Patch[] patches=new Patch[Ring*Ring];
        static int Slot(int x)=>(x%Ring+Ring)%Ring;
        readonly HashSet<Vector2Int> moraineBeds=new();
        bool InStone(Matrix4x4 m){
            var cell=Bankwork.Cell(m.GetColumn(3));
            return moraineBeds.Contains(cell)||Bankwork.OutcropBeds.Contains(cell);
        }
        void ClearBeds(){
            moraineBeds.Clear();
            void Mark(Batch b){
                foreach(var m in b.matrices){
                    var scale=m.lossyScale;
                    if(scale.z>.28f)Bankwork.Reserve(moraineBeds,m.GetColumn(3),scale.x+.55f);
                }
            }
            Mark(stone);Mark(rib);Mark(slab);
            grass.matrices.RemoveAll(InStone); flowers.matrices.RemoveAll(InStone);
            thicket.matrices.RemoveAll(InStone); bracken.matrices.RemoveAll(InStone);
        }
        void RefreshGrass(){
            lastGrass=hero.position;
            thicket.matrices.Clear();
            grass.matrices.Clear();flowers.matrices.Clear();bracken.matrices.Clear();stone.matrices.Clear();slab.matrices.Clear();rib.matrices.Clear();
            int sz=FloorToInt(lastGrass.z/10),sx=FloorToInt(lastGrass.x/10);
            for(int j=sz-Ring/2;j<=sz+Ring/2;j++)
            for(int i=sx-Ring/2;i<=sx+Ring/2;i++){
                var patch=patches[Slot(i)+Ring*Slot(j)]??=new Patch();
                if(patch.x!=i||patch.z!=j)Populate(patch,i,j);
                thicket.matrices.AddRange(patch.shrub);
                grass.matrices.AddRange(patch.grass);flowers.matrices.AddRange(patch.flowers);
                bracken.matrices.AddRange(patch.fern);stone.matrices.AddRange(patch.rock);
                slab.matrices.AddRange(patch.slab);rib.matrices.AddRange(patch.rib);
            }
            ClearBeds();
            RefreshStoneCollision();
        }
        // Only solid stones in the player's neighbourhood participate in physics.
        // Each pool shares the same cooked mesh as its corresponding draw batch.
        readonly Dictionary<Mesh,List<MeshCollider>> rockPools=new();
        void RefreshStoneCollision(){
            void Bind(Batch batch){
                if(!rockPools.TryGetValue(batch.model,out var pool))
                    rockPools[batch.model]=pool=new List<MeshCollider>();
                int used=0;
                foreach(var m in batch.matrices){
                    Vector3 pos=m.GetColumn(3);
                    if((pos-lastGrass).sqrMagnitude>26*26)continue;
                    Vector3 scale=m.lossyScale;
                    if(scale.z<.17f)continue; // walk over loose gravel
                    if(used==pool.Count){
                        var obj=new GameObject("Moraine • solid rock");
                        obj.transform.SetParent(transform);
                        var body=obj.AddComponent<MeshCollider>();
                        body.sharedMesh=batch.model;
                        pool.Add(body);
                    }
                    var rock=pool[used++];
                    rock.transform.SetPositionAndRotation(pos,m.rotation);
                    rock.transform.localScale=scale;
                    rock.enabled=true;
                }
                while(used<pool.Count)pool[used++].enabled=false;
            }
            Bind(stone);Bind(slab);Bind(rib);
        }
        void Populate(Patch patch,int i,int j){
                patch.x=i;patch.z=j;
                patch.shrub.Clear();
                patch.grass.Clear();patch.flowers.Clear();patch.fern.Clear();patch.rock.Clear();patch.slab.Clear();patch.rib.Clear();
                dice=new System.Random(unchecked(i*6131+j*53867+42));
                for(int k=0;k<156;k++){
                    float x=i*10+R(0,10),z=j*10+R(0,10);
                    float size=R(.55f,1.4f),kind=R(),v=R(),yaw=R(0,360);
                    if(Ward.Near(x,z,1.1f)||(x> -13&&x<22&&z>40&&z<103))continue;
                    if(Abs(z-Valley.MillZ)<15&&Abs(x-Valley.Channel(Valley.MillZ))<46)continue;
                    bool garden=x>-82&&x< -4&&Abs(z)<66;
                    bool clearing=Abs(z-Valley.HuntZ)<16||Abs(z-Valley.BeaconZ)<11;
                    bool verge=clearing&&Abs(x-Valley.Road(z))>5&&Abs(x-Valley.Road(z))<15;
                    if(garden){
                        // Keep the market and the front steps clear.
                        if(Abs(x-Valley.Road(z))<4||Abs(z)<12&&x>-34)continue;
                        bool hedge=Abs(x+31)<1.25f||Abs(x+44)<1.4f||Abs(x+59)<1.5f||x< -71;
                        if(!hedge&&Abs(z)<55)continue;
                        size*=.75f;
                    }else if(!verge&&!Valley.Open(x,z))continue;
                    var p=Valley.At(x,z);
                    if(p.y<.05f||Bankwork.OutcropBeds.Contains(Bankwork.Cell(p)))continue;
                    var turn=Quaternion.Euler(0,yaw,0);
                    float fertility=PerlinNoise(x*.19f+93,z*.19f+511);
                    // Swaths of tall seed grass follow the two sloping paddocks.
                    float row=z+59+(x+46)*.1861f;
                    if(x< -47&&x> -115&&row<-.8f&&row> -17.2f&&Abs(row+9)>.6f){
                        float h=1.31f+fertility*.48f;
                        patch.grass.Add(Matrix4x4.TRS(p,turn,new(.93f,h,.93f)));
                        continue;
                    }
                    if(kind<.054f&&!garden&&!verge){
                        float r=.075f+Pow(v,5)*.99f;
                        // Slate plates and splintered ribs amongst rounded glacial boulders.
                        int shape=k%3;
                        float length=shape==0?1.42f:shape==1?1.68f:1.14f;
                        float height=shape==0?.31f:shape==1?.46f:.68f;
                        turn*=Quaternion.Euler(v*14,0,shape==1?17:4);
                        (shape==0?patch.slab:shape==1?patch.rib:patch.rock).Add(Matrix4x4.TRS(p-Y*r*.12f,turn,new(r*length,r*height,r)));
                        continue;
                    }
                    if(p.y>340||fertility<.24f||p.y<.32f)continue;
                    float scale=size*(.53f+fertility);
                    bool shady=x< -220&&z>155;
                    var group=kind<.159f&&fertility>.48f&&!shady?patch.flowers:
                        kind>.97f&&fertility>.42f&&!verge?patch.shrub:
                        kind>(shady?.906f:.939f)&&!garden?patch.fern:patch.grass;
                    if(verge)scale*=.61f;
                    group.Add(Matrix4x4.TRS(p,turn,Vector3.one*scale));
                }
        }
        void LateUpdate(){
            if(!hero||batches==null)return;
            if((hero.position-lastTrees).sqrMagnitude>14*14)RefreshTrees();
            if((hero.position-lastGrass).sqrMagnitude>8*8)RefreshGrass();
            foreach(var batch in batches)batch.Render(mat);
        }
        void OnDestroy(){
            if(batches!=null)foreach(var b in batches)Destroy(b.model);
            if(mat)Destroy(mat);
            if(atlas)Destroy(atlas);
        }
    }
}
