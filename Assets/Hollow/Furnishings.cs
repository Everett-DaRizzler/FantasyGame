using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Positions are metres from the finished floor. The doorway faces local -Z.
    public static class Furnishings
    {
        static readonly string[] shops = {
            "Blacksmith","Weaponsmith","Meat House","Fishmonger","Heron Inn","Bakery",
            "Apothecary","Pottery","Chandlery","Weaver","Cooper","Smokehouse"
        };
        static readonly string[] homes={"Netter's Cottage","Lakeside House","Ferry Lodge","Weir Cottage","Boatman's House"};
        public static string Title(int variant) => variant==90 ? "Watermill" :
            variant>=0 && variant<shops.Length ? shops[variant] : homes[Abs(variant%homes.Length)];

        static Material shared;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        // The high byte selects the relief map or an emission channel.
        const int Oak=0x875438, Ash=0xb58053, Bark=0x462e25, Pitch=0x2e2020,
            Iron=0x14a4a51, Brass=0x1cd9355, Pewter=0x1a8abb0, Patina=0x133605d,
            Rock=0x2787370, Soot=0x2333134, Clay=0x2ad5a40, Ochre=0x2d38b3c,
            Cream=0x3f0d599, Wool=0x3c6a87f, Wine=0x3893233, Teal=0x3286468,
            Indigo=0x3354660, Sage=0x36f824c, Flame=0x4ffae52, Coal=0x4ff5818, Gold=0x5ffc572;
        static readonly int[] dyes={Wine,Teal,Indigo,Sage,Ochre};
        public static void Install(Transform building,int variant)
        {
            if(!shared) {
                shared=new Material(Resources.Load<Shader>("Hearth")){name="Embermere • inn and workshop"};
                foreach(var map in new[]{"wood","iron","stone","linen"})
                foreach(var suffix in new[]{"","_N"})
                    shared.SetTexture("_"+map+(suffix==""?"":"N"),Resources.Load<Texture2D>("Surfaces/"+map+suffix));
            }
            var room=new Room(building,variant);
            room.Dress();
            room.Finish();
            if((variant>=0 && variant<shops.Length)||variant==90) {
                var sign=new Room(building,variant);
                sign.Sign();
                sign.Finish(true);
            }
        }

        sealed class Room
        {
            readonly int id,dye;
            readonly GameObject root;
            readonly List<Vector3> v=new();
            readonly List<Vector4> t=new();
            readonly List<Vector2> uv=new();
            readonly List<Color32> col=new();
            readonly List<int> idx=new();

            public Room(Transform parent,int variant) {
                id=variant;
                dye=dyes[Abs(id%dyes.Length)];
                root=new GameObject(Title(id)+" • fittings");
                root.transform.SetParent(parent,false);
            }
            static Color32 Paint(int c)=>new((byte)(c>>16),(byte)(c>>8),(byte)c,(byte)(c>>24));
            void Point(Vector3 p,Vector3 tangent,Color32 c,float u,float w) {
                v.Add(p); t.Add(new Vector4(tangent.x,tangent.y,tangent.z,1)); col.Add(c); uv.Add(new Vector2(u,w));
            }
            void Face(Vector3 p,Vector3 a,Vector3 b,int color) {
                if(b.sqrMagnitude>a.sqrMagnitude) (a,b)=(b,-a);
                var s=a.normalized;
                var w=b.normalized;
                var c=Paint(color);
                int n=v.Count;
                void Corner(Vector3 q) => Point(q,s,c,Vector3.Dot(q,s)*.72f,Vector3.Dot(q,w)*.72f);
                Corner(p-a-b); Corner(p+a-b); Corner(p+a+b); Corner(p-a+b);
                idx.Add(n);idx.Add(n+1);idx.Add(n+2);
                idx.Add(n);idx.Add(n+2);idx.Add(n+3);
            }
            void Box(Vector3 p,float width,float height,float depth,int c,float roll=0) {
                var rot=Quaternion.AngleAxis(roll,Z);
                var a=rot*X*(width*.5f);
                var b=rot*Y*(height*.5f);
                var d=Z*(depth*.5f);
                Face(p+d,a,b,c);Face(p-d,-a,b,c);
                Face(p+a,b,d,c);Face(p-a,-b,d,c);
                Face(p+b,d,a,c);Face(p-b,-d,a,c);
            }
            void Solid(float x,float z,float w,float h,float d) {
                var hit=root.AddComponent<BoxCollider>();
                hit.size=new(w,h,d); hit.center=new(x,h/2,z);
            }
            // Revolve an ascending (height,radius) profile. Turn down into the mouth for hollow ceramics.
            void Turn(Vector3 p,int c,int sides,Quaternion rot,Vector3 scale,params float[] profile) {
                int first=v.Count;
                var pigment=Paint(c);
                for(int i=0;i<profile.Length;i+=2) {
                    float h=profile[i],r=Max(.0001f,profile[i+1]);
                    for(int j=0;j<sides;j++) {
                        float a=2*PI*j/sides;
                        var q=Vector3.Scale(new Vector3(Cos(a)*r,h,Sin(a)*r),scale);
                        int n=v.Count;
                        Point(p+rot*q,rot*new Vector3(-Sin(a),0,Cos(a)),pigment,a*.26f,h);
                        if(n-first<sides) continue;
                        int b=j==sides-1?n+1-sides:n+1;
                        idx.Add(n-sides); idx.Add(n); idx.Add(b);
                        idx.Add(n-sides); idx.Add(b); idx.Add(b-sides);
                    }
                }
            }
            void Spin(Vector3 p,int c,params float[] rings)=>Turn(p,c,16,Quaternion.identity,Vector3.one,rings);
            void Disc(Vector3 p,int c,float radius,float height) =>
                Spin(p,c,0,0,0,radius,height,radius,height,0);
            void Oval(Vector3 p,int c,float rx,float ry,float rz) =>
                Turn(p,c,12,Quaternion.identity,new(rx,ry,rz),-1,0,-.77f,.64f,-.4f,.92f,0,1,.4f,.92f,.77f,.64f,1,0);

            public void Finish(bool outside=false) {
                var mesh=new Mesh{name=root.name};
                if(v.Count>65534)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(v); mesh.SetColors(col); mesh.SetUVs(0,uv);
                mesh.SetTangents(t);mesh.SetTriangles(idx,0);
                mesh.RecalculateNormals();mesh.UploadMeshData(true);
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=shared;
                if(!outside) {
                    var group=root.AddComponent<LODGroup>();
                    group.SetLODs(new[]{new LOD(.135f,new Renderer[]{renderer})});
                    group.RecalculateBounds();
                }
            }

            public void Sign() {
                root.name=Title(id)+" • carved sign";
                Vector3 p=new(0,3,-3.26f);
                Box(p,2.54f,.48f,.14f,Bark);
                Box(p-Z*.085f,2.42f,.4f,.05f,id%2==0?Pitch:0x183333);
                foreach(float side in new[]{-1f,1f}) {
                    Box(p+Y*(.188f*side)-Z*.116f,2.39f,.018f,.022f,Brass);
                    Box(p+X*(1.13f*side)-Z*.116f,.114f,.114f,.038f,Brass,45);
                    Box(p+X*(1.13f*side)-Z*.14f,.05f,.05f,.016f,Gold,45);
                    Box(p+Y*(.235f*side),2.62f,.047f,.19f,Oak);
                }
                // Gilded strokes share depth testing and fog with the plaque, without a font dependency.
                string name=Title(id).ToUpperInvariant();
                float pitch=Min(.224f,2.07f/name.Length);
                for(int j=0;j<name.Length;j++) {
                    var at=p+X*((j-(name.Length-1)*.5f)*pitch)-Z*.121f;
                    if(name[j]==' ')continue;
                    foreach(string path in Letters[name[j]-'A'].Split(' ')) {
                        Vector3 Node(int i)=>at+X*((path[i]-'2')*pitch*.16f)+Y*((path[i+1]-'3')*.036f);
                        for(int k=2;k<path.Length;k+=2) {
                            var from=Node(k-2);var to=Node(k);
                            var axis=(to-from).normalized;
                            var side=Vector3.Cross(-Z,axis);
                            Face((from+to)/2,axis*(Vector3.Distance(from,to)*.5f+.009f),side*.014f,Gold);
                        }
                    }
                }
            }
            static readonly string[] Letters={
                "002640 1333", "00063645443303 3342413000","4536160501103041","00062645412000",
                "46060040 0333","000646 0333","45361605011030414323","0600 4640 0343",
                "062646 2620 002040","4626211001","0600 4602 1340","060040",
                "0006234640","00064046","163645413010010516","00063645443303","163645413010010516 2240",
                "00063645443303 2340","453616050413334241301001","0646 2620","060110304146",
                "062046","0610233046","0640 0046","062346 2320","06460040"
            };

            void Pendant() {
                var p=Y*2.42f;
                Spin(p,Iron,.36f,.018f,.62f,.018f,.65f,.068f,.69f,.068f);
                Spin(p,Brass,0,.042f,.055f,.17f,.085f,.17f,.1f,0);
                Spin(p,Brass,.29f,.18f,.328f,.18f,.4f,.055f,.421f,.04f);
                Spin(p,Flame,.079f,.11f,.145f,.14f,.275f,.136f,.306f,.112f);
                for(int j=0;j<8;j++) {
                    float a=j*PI*.25f;
                    Box(p+new Vector3(.145f*Cos(a),.19f,.145f*Sin(a)),.019f,.227f,.019f,Iron);
                }
                var fixture=new GameObject("Lamplight");
                fixture.transform.SetParent(root.transform,false);
                fixture.transform.localPosition=p+Y*.13f;
                var light=fixture.AddComponent<Light>();
                light.type=LightType.Point;
                light.shadows=LightShadows.None;
                light.range=4.25f;light.intensity=4.3f;
                light.color=new Color(1,.69f,.38f);
            }


            void Table(float x,float z,float width,float depth,float height=.86f,float collisionHeight=0) {
                var p=new Vector3(x,0,z);
                Solid(x,z,width,Max(height,collisionHeight),depth);
                int boards=CeilToInt(depth/.24f);
                float step=depth/boards;
                for(int i=0;i<boards;i++)
                    Box(p+Y*(height-.046f)+Z*(step*(i+.5f)-depth*.5f),width,.092f,step-.004f,i%3==0?Ash:Oak);
                foreach(float s in new[]{-1f,1f}) {
                    Box(p+Z*((depth*.5f-.09f)*s)+Y*(height-.16f),width-.112f,.135f,.066f,Bark);
                    foreach(float side in new[]{-1f,1f}) {
                        var leg=p+X*((width*.5f-.119f)*side)+Z*((depth*.5f-.115f)*s);
                        Box(leg+Y*((height-.08f)/2),.104f,height-.08f,.104f,Oak);
                        Box(leg+Y*.11f,.125f,.04f,.125f,Bark);
                        Box(leg+Z*(s*.062f)+Y*(height-.167f),.036f,.036f,.017f,Brass,45);
                    }
                }
            }
            void Keg(float x,float z,float s=1) {
                var p=new Vector3(x,0,z);
                Solid(x,z,.67f*s,.88f*s,.67f*s);
                Turn(p,Oak,20,Quaternion.identity,Vector3.one*s,0,.305f,.19f,.354f,.45f,.371f,.73f,.354f,.91f,.305f,.91f,.27f,.878f,.27f,.878f,0);
                foreach(float y in new[]{.062f,.228f,.674f,.84f}) {
                    float r=y<.18f||y>.78f?.338f:.37f;
                    Spin(p,Iron,(y-.024f)*s,(r-.024f)*s,(y-.024f)*s,r*s,(y+.024f)*s,r*s,(y+.024f)*s,(r-.024f)*s);
                }
                Disc(p+new Vector3(0,.878f,-.17f)*s,Bark,.034f*s,.018f*s);
            }
            void Jug(Vector3 p,int c,float size=1) {
                var scale=Vector3.one*size;
                Turn(p,c,14,Quaternion.identity,scale,0,.074f,.035f,.089f,.126f,.115f,.196f,.105f,.232f,.056f,.305f,.047f,.319f,.058f,.339f,.055f,.339f,.038f,.24f,.036f,.17f,0);
                Disc(p+Y*(.156f*size),Brass,.112f*size,.011f*size);
            }
            void Meal(Vector3 p) {
                Spin(p,Clay,0,.103f,.061f,.173f,.07f,.169f,.023f,.105f,.023f,0);
                Disc(p+Y*.042f,Ochre,.124f,.002f);
                Jug(p+new Vector3(.206f,0,.205f),Patina,.67f);
                Oval(p+new Vector3(-.02f,.062f,.253f),Ochre,.132f,.063f,.079f);
            }
            void Bed(float x,float z) {
                Table(x,z,1.18f,2.18f,.36f,.57f);
                var p=new Vector3(x,0,z);
                Box(p+Y*.447f,1.13f,.175f,2.065f,Wool);
                Box(p+Y*.51f-Z*.241f,1.174f,.119f,1.65f,dye);
                foreach(float s in new[]{-1f,1f}) {
                    Box(p+X*(s*.582f)-Z*.239f+Y*.405f,.037f,.29f,1.647f,dye);
                    Box(p+Y*.572f-Z*(.8f+s*.065f),1.176f,.008f,.044f,Cream);
                    Spin(p+X*(s*.515f)+Z*1.009f,Oak,.337f,.058f,.9f,.058f,.924f,.077f,.98f,.055f,1.02f,0);
                }
                Box(p+Y*.698f+Z*1.009f,1,.327f,.086f,Bark);
                Oval(p+Y*.558f+Z*.764f,Cream,.487f,.122f,.244f);
            }
            void Rug() {
                Vector3 p=new(0,.017f,-.34f);
                Box(p,1.87f,.019f,3.77f,dye);
                foreach(float s in new[]{-1f,1f}) {
                    Box(p+X*(s*.84f)+Y*.012f,.042f,.005f,3.64f,Wool);
                    for(int j=0;j<3;j++)
                        Box(p+Z*(s*(1.55f+.114f*j))+Y*.013f,1.79f,.005f,j==1?.088f:.018f,j==1?Bark:Wool);
                }
                for(int j=-3;j<=3;j++) {
                    Face(p+Y*.014f+Z*(j*.394f),new Vector3(.134f,0,.148f),new Vector3(.134f,0,-.148f),Wool);
                    Face(p+Y*.016f+Z*(j*.394f),new Vector3(.084f,0,.104f),new Vector3(.084f,0,-.104f),dye);
                }
            }
            void Hearth(float x,bool forge=false) {
                var p=new Vector3(x,0,2.18f);
                float bed=forge?.81f:.18f;
                Solid(x,2.18f,1.75f,3.04f,1.02f);
                Box(p+Y*.92f+Z*.377f,1.59f,1.84f,.17f,Soot);
                Box(p+Y*(bed*.5f),1.82f,bed,1.02f,Rock);
                Box(p+Y*(bed-.053f),1.87f,.105f,1.09f,Soot);
                for(int i=0;i<7;i++)
                foreach(float side in new []{-1,1})
                    Box(p+X*(side*.7f)+Y*((i+.5f)*.253f),.321f,.246f,.896f,i%3==0?Soot:Rock);
                Box(p+Y*1.764f,1.925f,.146f,1.04f,forge?Iron:Bark);
                Box(p+Y*1.872f,1.785f,.084f,.952f,Rock);
                Box(p+Y*2.5f+Z*.112f,1.205f,1.25f,.685f,Rock);
                foreach(float sign in new[]{-1f,1f})
                    Box(p+Y*2.13f+Z*.111f+X*(sign*.595f),.35f,.59f,.68f,Soot,sign*28);
                Box(p+Y*(bed+.025f),1.12f,.05f,.648f,Iron);
                for(int j=0;j<10;j++) {
                    float h=.163f+.142f*Sin(j*7)*Sin(j*7);
                    var q=p+new Vector3(.095f*(j-4.5f),bed+.05f,.137f*Sin(j*19));
                    Oval(q,j%2==0?Coal:Soot,.109f,.072f,.1f);
                    for(int i=0;i<3;i++) {
                        float top=h*(.47f+.36f*Cos(i*9+j))+ .037f;
                        Turn(q+Z*(i*.064f-.064f),0x6ff6415,8,Quaternion.AngleAxis(13*Sin(j*8+i),Z),Vector3.one,
                            0,.033f,top*.24f,.058f,top*.53f,.046f,top*.69f,.028f,top*.89f,.011f,top,0);
                        Oval(q-Z*(.21f+i*.014f)+Y*(.003f+i*.014f),i==1?Coal:Soot,.067f,.026f,.053f);
                    }
                }
                if(forge) {
                    var l=new GameObject("Banked coals").AddComponent<Light>();
                    l.transform.SetParent(root.transform,false);l.transform.localPosition=p+.98f*Y-.55f*Z;
                    l.type=LightType.Point;l.color=new Color(1,.26f,.05f);l.intensity=2.2f;l.range=2.35f;
                }
            }

            void Goods(Vector3 p,int i) {
                switch(id) {
                    case 0:
                        if(i%3==0) {
                            for(int j=0;j<3;j++) Box(p+Y*(.032f+j*.066f),.253f,.064f,.144f,Iron);
                        } else {
                            Spin(p,i%2==1?Brass:Iron,0,.076f,.044f,.115f,.129f,.159f,.194f,.155f,.216f,.137f,.174f,.117f,.054f,.089f,.041f,0);
                            Disc(p+Y*.174f,Pewter,.158f,.013f);
                        }
                        break;
                    case 5:
                        Oval(p+Y*.086f,Ochre,.167f,.09f,.113f);
                        for(int j=-1;j<=1;j++)Box(p+Y*.169f+X*(.065f*j),.018f,.008f,.077f,Wool,-12*j);
                        break;
                    case 6:
                        Jug(p,new[]{Patina,Indigo,Clay,Sage}[i%4],.61f+.078f*(i%5));
                        break;
                    case 8:
                        for(int j=-1;j<=1;j++) {
                            float h=.235f+.065f*Sin(j+i*7);
                            var wick=p+X*(j*.084f)+Z*(.047f*Cos(i+j));
                            Disc(wick,Cream,.038f,h);
                            Disc(wick+Y*h,Bark,.006f,.019f);
                            if(i%4==0&&j==0)Oval(wick+Y*(h+.049f),Flame,.019f,.052f,.019f);
                        }
                        break;
                    case 9:
                        for(int j=0;j<3;j++)
                            Box(p+Y*(.042f+.087f*j),.341f,.079f,.26f,dyes[(j+i)%5]);
                        break;
                    case 1:
                        Spin(p,i%2==1?Brass:Pewter,0,.091f,.035f,.098f,.057f,.044f,.157f,.038f,.214f,.123f,.28f,.15f,.292f,.135f,.237f,.112f,.184f,0);
                        break;
                    default:
                        Jug(p,(i%3==0)?Patina:((i%2==0)?Clay:Wool),.74f+.102f*(i%4));
                        break;
                }
            }

            void Shelves(float x,int cols,int tiers) {
                float width=cols*.397f+.17f;
                var p=new Vector3(x,0,2.439f);
                float height=.48f*tiers+.46f;
                Solid(x,2.439f,width,height,.416f);
                Box(p+Y*(height*.5f)+Z*.171f,width,height,.056f,Bark);
                foreach(float s in new[]{-1f,1f})
                    Box(p+Y*(height*.5f)+X*(s*(width*.5f-.044f)),.084f,height,.411f,Oak);
                Box(p+Y*height,width+.092f,.114f,.47f,Ash);
                for(int j=0;j<tiers;j++) {
                    float y=.435f+j*.48f;
                    Box(p+Y*(y-.037f),width,.074f,.428f,Oak);
                    for(int i=0;i<cols;i++) {
                        int index=i+j*cols;
                        if(index%7==4) continue;
                        Goods(p+X*((i-(cols-1)*.5f)*.397f)+Y*y-Z*.031f,index);
                    }
                }
            }

            void Ironworks() {
                Hearth(-.55f,true);
                if(id==0) {
                    var p=new Vector3(-1.855f,0,-.545f);
                    Solid(p.x,p.z,.81f,.97f,.57f);
                    Disc(p,Oak,.29f,.544f);
                    Disc(p+Y*.439f,Iron,.299f,.043f);
                    Disc(p+Y*.081f,Iron,.299f,.043f);
                    Box(p+Y*.59f,.515f,.086f,.298f,Iron);
                    Turn(p,Iron,12,Quaternion.identity,new(1.65f,1,1),.628f,.151f,.711f,.085f,.826f,.109f,.859f,.144f);
                    Box(p+Y*.901f,.637f,.105f,.259f,Iron);
                    Box(p+Y*.962f,.65f,.024f,.272f,Pewter);
                    Turn(p+X*.31f+Y*.899f,Iron,14,Quaternion.AngleAxis(-90,Z),new Vector3(.66f,1,1),0,.103f,.253f,.024f);
                    Keg(-2.392f,.805f,.89f);
                    Table(2.138f,-.425f,1.14f,2.002f);
                    for(int j=0;j<6;j++)
                        Box(new Vector3(2.24f,.903f,-1.1f+.227f*j),.61f,.086f,.176f,j%2==1?Iron:Pewter);
                    Keg(-2.02f,-2.066f);
                    Keg(2.18f,-2.024f,.71f);
                } else {
                    Table(-2.198f,-.046f,1.219f,2.35f);
                    Table(2.144f,.031f,1.281f,2.195f);
                    for(int j=0;j<4;j++) {
                        var center=new Vector3(-2.175f,.86f,-.877f+j*.55f);
                        Spin(center,Iron,0,.124f,.032f,.126f,.182f,.232f,.204f,.203f,.052f,.11f,.051f,0);
                        Disc(center+Y*.152f,Brass,.218f,.017f);
                        Goods(new Vector3(2.166f,.86f,-.752f+j*.5f),j);
                    }
                    var crest=new Vector3(-.55f,2.47f,1.88f);
                    for(int i=0;i<8;i++)Box(crest,.046f,.881f,.054f,Brass,i*22.5f);
                    Oval(crest-Z*.058f,Patina,.283f,.283f,.085f);
                    Oval(crest-Z*.122f,Brass,.181f,.181f,.073f);
                }
                Shelves(1.663f,4,4);
            }
            void Fish(Vector3 p,float scale=1) {
                Turn(p,Pewter,12,Quaternion.identity,new Vector3(1,1,.53f)*scale,
                    -.345f,.097f,-.218f,.031f,-.078f,.103f,.07f,.144f,.184f,.119f,.269f,.061f,.301f,0);
                Oval(p+new Vector3(.056f,.198f,-.054f)*scale,Pitch,.022f*scale,.022f*scale,.016f*scale);
                Oval(p+new Vector3(.117f,.031f,0)*scale,Patina,.042f*scale,.134f*scale,.025f*scale);
            }
            void SmokeRack() {
                bool meat=id==2;
                var p=new Vector3(0,2.465f,2.197f);
                Box(p,4.804f,.111f,.133f,Bark);
                foreach(float side in new[]{-1f,1f}) Box(p+X*(2.23f*side)+Y*.319f,.083f,.697f,.081f,Iron);
                for(int j=0;j<10;j++) {
                    var q=p+X*((j-4.5f)*.439f);
                    float drop=.423f+.167f*Cos(j*2);
                    Box(q-Y*drop*.5f,.018f,drop,.018f,Wool);
                    if(meat) {
                        Spin(q-Y*(drop+.378f),j%2==1?Wine:Clay,0,0,.036f,.114f,.148f,.176f,.25f,.163f,.39f,.08f,.52f,.035f);
                        Disc(q-Y*(drop-.08f),Cream,.054f,.059f);
                        Disc(q-Y*(drop-.063f),Bark,.058f,.014f);
                        Disc(q-Y*(drop-.036f),Wool,.073f,.011f);
                    } else Fish(q-Y*(drop+.211f),.81f+.12f*Sin(j*4));
                }
                Table(0,2.134f,4.52f,.953f);
                for(int j=0;j<8;j++) {
                    var q=new Vector3((j-3.5f)*.54f,.928f,2.122f);
                    if(meat) {
                        Oval(q,j%3==0?Clay:Wine,.197f-.021f*Sin(j*7),.083f,.224f);
                        Oval(q+Y*.067f,Wool,.151f,.025f,.136f);
                        Oval(q+Y*.087f,Wine,.106f,.013f,.103f);
                    } else {
                        Turn(q,id==11?Ochre:Pewter,12,Quaternion.AngleAxis(90,X),new(.8f,1,.48f),-.32f,.088f,-.218f,.03f,-.015f,.144f,.19f,.12f,.299f,0);
                        Oval(q+Y*.065f,Patina,.071f,.016f,.145f);
                    }
                }
                for(int j=0;j<3;j++)Keg(2.295f,-1.382f+j*.983f,j==1?.823f:1);
                if(meat) {
                    var p2=new Vector3(-2.092f,0,-.1f);
                    Disc(p2,Oak,.58f,.788f); Disc(p2+Y*.681f,Iron,.592f,.053f);
                    Disc(p2+Y*.786f,Ash,.593f,.102f);
                    Solid(p2.x,p2.z,1.058f,.888f,1.058f);
                } else {
                    Table(-2.233f,-.415f,1.138f,1.98f);
                    for(int j=0;j<3;j++)Spin(new Vector3(-2.213f,.86f,-1.02f+j*.62f),Ash,0,.189f,.23f,.282f,.238f,.255f,.015f,.178f,.015f,0);
                }
            }
            void Supper(float side,float z) {
                float x=side*2.135f;
                Table(x,z,1.23f,1.454f,.763f);
                Meal(new(x,.763f,z-.46f));
                Meal(new(x,.763f,z+.155f));
                Jug(new(x-.32f,.763f,z+.236f),Clay);
                Table(x,z-1.055f,.95f,.39f,.414f);
                Table(x,z+1.055f,.95f,.39f,.414f);
            }
            void Home() {
                float side=(id%2==0)?1:-1;
                float offset=.197f*Sin(id*4.13f);
                Rug();
                Bed(2.164f*side,-.436f+offset);
                Supper(-side,-.392f-offset);
                if(id%3==0) {
                    Hearth(-1.358f*side);
                    Shelves(1.097f*side,3,3);
                } else {
                    Shelves(.094f,4,3);
                    var p=new Vector3(-1.774f*side,0,2.107f);
                    Solid(p.x,p.z,1.334f,.731f,.718f);
                    Box(p+Y*.323f,1.327f,.613f,.708f,Oak);
                    Box(p+Y*.686f,1.372f,.123f,.742f,Bark);
                    foreach(float dx in new[]{-.444f,.444f}) Box(p+X*dx+Y*.409f,.091f,.716f,.768f,Iron);
                    Box(p+Y*.582f-Z*.39f,.131f,.197f,.022f,Brass);
                    Jug(p+Y*.753f,Patina);
                }
                Keg(2.27f*side,2.094f,.795f);
                if(id%4==0)Keg(-side*2.124f,-2.228f,.749f);
                else {
                    Table(side*2.19f,-2.196f,.793f,.557f,.67f);
                    Jug(new Vector3(side*2.19f,.67f,-2.196f),Clay,1.175f);
                }
            }
            void GrainMill() {
                var p=new Vector3(0,0,2.061f);
                Disc(p,Bark,.606f,.512f);
                Solid(0,2.061f,1.21f,1.06f,1.21f);
                Disc(p+Y*.512f,Soot,.625f,.241f);
                Disc(p+Y*.771f,Rock,.625f,.231f);
                Disc(p+Y*1.002f,Iron,.162f,.112f);
                Disc(p+Y*1.1f,Bark,.092f,2.022f);
                Spin(p+Y*1.156f,Oak,0,.118f,.647f,.583f,.701f,.583f,.701f,.545f,.071f,.119f);
                foreach(float s in new[]{-1f,1f}) {
                    for(int j=0;j<3;j++) {
                        float z=-1.08f+j*1.023f;
                        if(s<0)Keg(s*2.227f,z,.886f);
                        else {
                            Spin(new Vector3(2.221f,0,z),Wool,0,.265f,.181f,.352f,.52f,.294f,.827f,.119f,.855f,.065f,.958f,.192f,.958f,0);
                            Disc(new Vector3(2.221f,.824f,z),Bark,.122f,.035f);
                            Solid(2.221f,z,.63f,.81f,.63f);
                        }
                    }
                    Box(p+X*(s*.697f)+Y*1.55f,.164f,3.1f,.192f,Bark);
                }
                Box(p+Y*1.815f,1.645f,.159f,.184f,Ash);
            }
            public void Dress() {
                Pendant();
                switch(id) {
                    case 0: case 1: Ironworks(); break;
                    case 2: case 3: case 11: SmokeRack(); break;
                    case 4:
                        Rug(); Hearth(0); Supper(-1,-.338f); Supper(1,-.338f);
                        Keg(-1.903f,2.065f); Keg(1.903f,2.065f);
                        break;
                    case 5: case 6: case 7: case 8: case 9:
                        if(id!=5)Rug();
                        if(id==5)Hearth(-1.785f);
                        else Shelves(-1.718f,4,3);
                        Shelves(.948f,7,4);
                        foreach(float side in new[]{-1f,1f}) {
                            float x=side*2.118f;
                            Table(x,-.183f,1.331f,2.37f);
                            for(int j=0;j<5;j++) {
                                Goods(new Vector3(x-.256f,.86f,-1.073f+j*.438f),j);
                                Goods(new Vector3(x+.256f,.86f,-1.073f+j*.438f),7-j);
                            }
                        }
                        break;
                    case 10:
                        Table(0,2.15f,3.55f,.918f);
                        for(int j=0;j<9;j++)Box(new Vector3(-1.46f+j*.339f,.92f,2.167f),.265f,.11f,.8f,j%2==1?Ash:Oak);
                        for(int j=0;j<4;j++) {
                            Keg(-2.162f,-1.905f+j*.969f,.93f);
                            Keg(2.231f,-1.783f+j*.968f,.68f+.118f*j);
                        }
                        break;
                    case 90: GrainMill(); break;
                    default: Home(); break;
                }
            }
        }
    }
}
