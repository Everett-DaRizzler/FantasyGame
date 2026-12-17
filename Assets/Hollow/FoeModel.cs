using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    /// <summary>Regional silhouettes, built once per species. All dimensions are
    /// thousandths of standing height. Rest coordinates are relative to the soles.</summary>
    public static class FoeModel
    {
        const int Core=0, Ridge=1, Mantle=2, Trim=3, Eye=4;
        sealed class Shape
        {
            public Mesh mesh;
            public Material[] paint;
        }
        static readonly Shape[] shapes=new Shape[3];

        static Material Coat(string key,int tint,float tiling,float sheen=.23f,float metal=0){
            var m=new Material(Surface.Mat(key)){name="Wilds • "+key+" "+tint.ToString("X6")};
            m.SetColor("_BaseColor",new Color32((byte)(tint>>16),(byte)(tint>>8),(byte)tint,255));
            m.SetTextureScale("_BaseMap",Vector2.one*tiling);
            m.SetFloat("_Smoothness",sheen);
            m.SetFloat("_Metallic",metal);
            return m;
        }
        static Material Light(Color color){
            var m=Coat("snow",0x19191f,2);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor",color);
            return m;
        }
        static Material[] Palette(int kind)=>kind switch{
            6=>new[]{Coat("rope",0xe3cfab,1.4f),Coat("rope",0xfff9d7,2.3f),
                    Coat("grass",0xa9ca83,3.6f),Coat("rope",0xffeacd,2),Light(new Color(1.78f,.33f,.026f))},
            7=>new[]{Coat("leather",0x9fadb5,1.8f,.54f),Coat("rope",0xe9fffb,2,.38f),
                    Coat("linen",0x418482,3.5f,.48f),Coat("iron",0xa6987a,2.4f,.38f,.64f),Light(new Color(.08f,1.05f,1.7f))},
            _=>new[]{Coat("rock",0x7786a3,1.5f),Coat("rock",0xc3defa,1.7f,.32f),
                    Coat("snow",0xedf5ff,2.6f),Coat("snow",0x77c5fa,1.4f,.78f,.27f),Light(new Color(.65f,1.37f,1.65f))}
        };

        public static void Build(Transform root,int kind){
            if(kind<6||kind>8)throw new System.ArgumentOutOfRangeException(nameof(kind));
            float h=kind==6?1.98f:kind==7?1.84f:2.52f;
            var shape=shapes[kind-6];
            bool create=shape==null||!shape.mesh||!shape.paint[0];
            var sculpt=create?new Sculpt(kind,h*.001f):null;
            var bones=new List<Transform>(10);
            var rest=new List<Vector3>(10);
            int Bone(string label,int parent,float x,float y,float z){
                var joint=new GameObject(label).transform;
                joint.SetParent(parent<0?root:bones[parent],false);
                var point=new Vector3(x,y,z)*(h*.001f);
                joint.localPosition=point-(parent<0?Vector3.zero:rest[parent]);
                bones.Add(joint);rest.Add(point);
                return bones.Count-1;
            }
            Bone("Body",-1,0,720,0);
            sculpt?.Torso();
            Bone("Head",0,0,840,42);
            sculpt?.Face();
            bool big=kind==8;
            for(int s=-1;s<=1;s+=2){
                float x=s*(big?183:kind==6?151:132), hip=s*(big?78:59);
                int arm=Bone(s<0?"FL":"FR",0,x,776,0);
                Bone("Elbow",arm,x+s*39,602,-9);
                int leg=Bone(s<0?"BL":"BR",0,hip,478,0);
                Bone("Knee",leg,hip+s*17,260,29);
                sculpt?.Side(arm,s,x,hip);
            }
            if(create)shapes[kind-6]=shape=new Shape{mesh=sculpt.Finish(rest),paint=Palette(kind)};
            var r=root.gameObject.AddComponent<SkinnedMeshRenderer>();
            r.bones=bones.ToArray();
            r.rootBone=root;
            r.sharedMesh=shape.mesh;
            r.sharedMaterials=shape.paint;
            r.quality=SkinQuality.Bone1;
            r.localBounds=new Bounds(Vector3.up*(h*.57f),new Vector3(1.65f,1.65f,1.65f)*h);
        }

        readonly struct Ring
        {
            public readonly Vector3 p;
            public readonly float w,d;
            public Ring(float x,float y,float z,float w,float d=0){
                p=new Vector3(x,y,z);this.w=w;this.d=d>0?d:w;
            }
        }
        sealed class Sculpt
        {
            readonly List<Vector3> pts=new();
            readonly List<Vector2> uv=new();
            readonly List<BoneWeight> weights=new();
            readonly List<(int,int)> seams=new();
            readonly List<int>[] groups={new(),new(),new(),new(),new()};
            readonly bool tree,giant,river;
            readonly float unit;
            int part;
            public Sculpt(int kind,float unit){
                tree=kind==6;river=kind==7;giant=kind==8;
                this.unit=unit;
            }
            void Vertex(Vector3 p,float u,float v){
                pts.Add(p*unit);uv.Add(new Vector2(u,v));
                weights.Add(new BoneWeight{boneIndex0=part,weight0=1});
            }
            static void Tri(List<int> g,int a,int b,int c){g.Add(a);g.Add(b);g.Add(c);}

            // Independent cap UVs, parallel transported section frames and
            // welded seam normals keep the normal maps continuous around limbs.
            void Sweep(int mat,int n,bool upright,params Ring[] path){
                var g=groups[mat];
                bool stone=giant&&mat!=Mantle&&mat!=Eye;
                var right=Vector3.right;
                float v=0,offset=pts.Count*.00123f;
                int prev=-1;
                for(int j=0;j<path.Length;j++){
                    var r=path[j];
                    var axis=upright?Vector3.up:(path[Min(path.Length-1,j+1)].p-path[Max(0,j-1)].p).normalized;
                    if(Abs(Vector3.Dot(right,axis))>.95f)right=Vector3.up;
                    var forward=Vector3.Cross(right,axis).normalized;
                    right=Vector3.Cross(axis,forward);
                    if(j>0)v+=Vector3.Distance(path[j-1].p,r.p)*unit;
                    int start=pts.Count;
                    for(int i=0;i<=n;i++){
                        float t=2*PI*(i%n)/n;
                        float k=mat==Eye?1:1+(stone?.105f:.048f)*Sin(3*t+offset+j*.29f)+.028f*Sin(5*t+j*.56f);
                        var p=r.p+(right*(Sin(t)*r.w)+forward*(Cos(t)*r.d))*k;
                        Vertex(p,offset+(float)i/n*PI*(path[0].w+path[0].d)*unit,v+offset);
                        if(i>0&&j>0){
                            Tri(g,prev+i-1,prev+i,start+i);
                            Tri(g,prev+i-1,start+i,start+i-1);
                        }
                    }
                    seams.Add((start,start+n));prev=start;
                    if(j!=0&&j!=path.Length-1)continue;
                    int cap=pts.Count;
                    Vertex(r.p,.5f,.5f);
                    for(int i=0;i<n;i++){
                        float a=2*PI*i/n;
                        Vertex(pts[start+i]/unit,.5f+Sin(a)*r.w*unit,.5f+Cos(a)*r.d*unit);
                        int b=cap+1+i,c=cap+1+(i+1)%n;
                        if(j==0)Tri(g,cap,c,b);else Tri(g,cap,b,c);
                    }
                }
            }
            void Rise(int m,params Ring[] path)=>Sweep(m,giant?10:16,true,path);
            void Twist(int m,params Ring[] path)=>Sweep(m,giant?6:8,false,path);
            void Lump(int m,float x,float y,float z,float w,float h,float d,float lean=0){
                float k=giant&&m!=Mantle&&m!=Eye?.84f:.58f;
                Sweep(m,giant?8:12,true,
                    new(x-lean,y-h,z,w*.38f,d*.38f),new(x-lean*.78f,y-h*.76f,z,w*k,d*k),
                    new(x,y,z,w,d),new(x+lean*.7f,y+h*.69f,z,w*(k+.08f),d*(k+.08f)),
                    new(x+lean,y+h,z,w*.36f,d*.36f));
            }
            public Mesh Finish(List<Vector3> rest){
                var m=new Mesh{name=tree?"Briar warden":river?"Drowned sentry":"Rime giant"};
                var bind=new Matrix4x4[rest.Count];
                for(int i=0;i<rest.Count;i++)bind[i]=Matrix4x4.Translate(-rest[i]);
                m.SetVertices(pts);m.SetUVs(0,uv);m.boneWeights=weights.ToArray();m.bindposes=bind;
                m.subMeshCount=groups.Length;
                for(int i=0;i<groups.Length;i++)m.SetTriangles(groups[i],i,false);
                m.RecalculateBounds();m.RecalculateNormals();
                var normals=m.normals;
                foreach(var (a,b) in seams)normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
                m.normals=normals;m.RecalculateTangents();
                return m;
            }

            public void Torso(){
                float w=giant?1.35f:river?.9f:1;
                Rise(Core,new(0,420,0,64*w,45),new(0,468,-8,119*w,78*w),
                     new(0,530,-8,98*w,69*w),new(0,572,-12,82*w,63*w),
                     new(0,645,-14,115*w,78*w),new(0,711,-6,149*w,93*w),
                     new(0,776,1,156*w,87*w),new(0,811,-2,103*w,77*w),
                     new(0,845,17,59*w,53*w),new(0,905,46,47,45));
                for(int s=-1;s<=1;s+=2){
                    // Scapulae, rib plates and the twisting external obliques.
                    Lump(Ridge,74*s*w,737,-69*w,64*w,91,38*w,s*25);
                    Lump(Ridge,71*s*w,737,65*w,74*w,51,40*w,s*12);
                    for(int i=0;i<3;i++){
                        float y=583+i*39;
                        Twist(Ridge,new(s*(84+i*19)*w,y+50,15*w,22,16),
                              new(s*(64+i*13)*w,y+16,(54+i*7)*w,23,15),
                              new(s*9,y-17,(58+i*11)*w,11));
                    }
                    Twist(Ridge,new(s*94*w,465,21,26),new(s*63*w,523,47,24),
                          new(s*81*w,603,21,19),new(s*121*w,663,-8,9));
                    if(tree){
                        Twist(Ridge,new(s*34,472,49,16),new(s*74,562,38,12),
                              new(s*50,662,77,10),new(s*18,724,100,14),
                              new(s*61,797,74,18),new(s*31,870,70,7));
                        Twist(Trim,new(s*125,779,55,6),new(s*79,760,107,5),
                              new(s*17,726,107,3),new(s*9,672,88,1));
                        Moss(s*106,803,-22,48);
                    }
                    if(giant){
                        Lump(Mantle,s*84,810,-50,83,32,77,-s*14);
                        for(int i=0;i<4;i++){
                            float x=s*(52+31*i),y=794-i*9;
                            Spire(x,y,-86,s*(26+18*i),134-14*i+(i%2)*41,-62,29);
                        }
                        Twist(Trim,new(7*s,708,123,4),new(44*s,754,138,6),
                              new(71*s,752,141,5),new(128*s,803,95,2));
                    }
                }
                if(!river)return;
                // Slumped rain cloak, irregular strips at the hem, rope sash and
                // overlapping metal gorget. Keep strips short in front of knees.
                for(int i=0;i<18;i++){
                    float a=2*PI*i/18,x=Sin(a),z=Cos(a);
                    float bottom=376+z*59+34*Sin(i*4.5f);
                    Rise(Mantle,new(x*145,bottom,z*89-19,7,5),
                         new(x*136,bottom+42,z*91-14,21,12),
                         new(x*111,471,z*75-8,24,14),new(x*88,558,z*65-9,18,13));
                }
                Rise(Trim,new(0,513,-7,108,73),new(0,524,-8,110,76),new(0,557,-8,98,71));
                Lump(Ridge,-22,536,68,24,16,8);
                Rise(Mantle,new(0,697,0,118,89),new(0,771,-3,162,101),
                     new(0,810,3,142,93),new(0,852,25,78,79));
                for(int i=0;i<3;i++)
                    Rise(Trim,new(0,786+i*23,8+i*11,152-i*23,101-i*8),
                         new(0,795+i*23,8+i*11,150-i*23,105-i*8),
                         new(0,819+i*23,14+i*11,115-i*23,90-i*7));
                Twist(Trim,new(-118,794,69,21,9),new(-50,737,106,21,10),
                      new(38,677,83,20,11),new(93,603,30,20,9));
                for(int i=0;i<7;i++)Lump(Ridge,-97+i*31,798,106-Abs(i-3)*9,5,5,4);
            }

            void Spire(float x,float y,float z,float dx,float dy,float dz,float w){
                Twist(Trim,new(x,y,z,w*.77f),new(x+dx*.19f,y+dy*.19f,z+dz*.19f,w),
                      new(x+dx*.75f,y+dy*.75f,z+dz*.75f,w*.71f),new(x+dx,y+dy,z+dz,1.5f));
            }
            void Moss(float x,float y,float z,float r){
                for(int i=0;i<9;i++){
                    float a=2.4f*i,k=r*(.21f+.054f*i);
                    float u=x+Sin(a)*k,v=z+Cos(a)*k;
                    Lump(Mantle,u,y+4*Sin(3*a),v,r*.47f,r*(.23f+.11f*Cos(a*4)),r*.44f);
                    if(i>4)Twist(Mantle,new(u,y,v,7),new(u+3,y-r*.43f,v+3,5),
                                 new(u-4,y-r*(.6f+.3f*Sin(a)),v+4,1));
                }
            }

            public void Face(){
                part=1;
                float w=giant?1.25f:1;
                Rise(Core,new(0,843,85,29*w,27),new(0,865,77,48*w,46),
                     new(0,903,66,60*w,63),new(0,950,54,63*w,63),
                     new(0,981,47,48*w,50),new(0,994,47,27,30));
                for(int s=-1;s<=1;s+=2){
                    Twist(Ridge,new(14*s,842,109,11),new(42*s*w,889,113,16),
                          new(55*s*w,898,89,18),new(55*s*w,938,53,9));
                    Twist(river?Trim:Ridge,new(5*s,926,128,10),new(36*s*w,943,120,14),
                          new(63*s*w,946,82,15),new(46*s*w,937,43,7));
                    Lump(Eye,30*w*s,914,122,15,6,6,s*6);
                    if(tree){
                        // Small leaf-like ears separate the face from the tines.
                        Twist(Ridge,new(49*s,933,53,11),new(89*s,953,30,16,10),new(128*s,960,15,2));
                        Moss(49*s,946,104,17);
                        Crown(s);
                    }
                    if(giant){
                        Spire(42*s,887,116,9*s,-64,-4,11);
                        Lump(Ridge,24*s,854,111,29,22,19,s*7);
                        Lump(Ridge,48*s,959,77,34,37,42,-s*6);
                    }
                    if(river){
                        Rise(Trim,new(50*s,842,71,13,18),new(58*s,892,74,19,28),
                             new(59*s,944,64,17,35));
                        for(int i=0;i<4;i++)
                            Twist(Mantle,new(54*s,937,i*20,10),new((69+i)*s,878,i*22,10),
                                  new((64+i*9)*s,795+16*Sin(i*4),i*26,2));
                    }
                }
                if(river){
                    Rise(Trim,new(0,932,48,75,85),new(0,939,48,85,96),new(0,952,48,79,92),
                         new(0,961,49,66,80),new(0,985,46,49,59),new(0,1000,45,18,20));
                    Twist(Trim,new(0,876,141,7),new(0,942,138,12),new(0,984,101,9),
                          new(0,1000,45,8),new(0,977,-10,7),new(0,945,-33,5));
                    for(int i=-2;i<=2;i++)Lump(Ridge,i*12,868+Abs(i)*8,121-Abs(i)*2,4,17,6);
                }else{
                    Rise(Ridge,new(0,877,137,18,12),new(0,889,137,22,18),
                         new(0,908,127,14,15),new(0,956,106,12,10));
                    if(tree){
                        Lump(Core,0,887,154,20,9,8);
                        for(int i=-2;i<=2;i++)
                            Twist(Ridge,new(i*11,867,114,7),new(i*10,840,109,5),
                                  new(i*8,797+Abs(i)*18,94,1));
                    }else Lump(Mantle,0,982,49,85,22,73);
                }
            }

            void Crown(int s){
                float y=1177+27*s;
                Twist(Ridge,new(32*s,957,57,21),new(63*s,1009,54,20),
                      new(116*s,1032,31,17),new(194*s,1049,8,14),
                      new(245*s,1091,-19,11),new(270*s,1145,-12,8),new(251*s,y,13,1));
                Twist(Trim,new(65*s,1001,57,12),new(79*s,1057,92,9),new(68*s,1103,115,2));
                Twist(Ridge,new(111*s,1030,30,14),new(130*s,1074,12,10),
                      new(116*s,1110,-2,7),new(126*s,y-51,-19,1));
                Twist(Ridge,new(175*s,1041,14,11),new(185*s,1098,41,9),
                      new(163*s,1156,48,7),new(172*s,y+37,28,1));
                Twist(Trim,new(181*s,1111,45,6),new(206*s,1138,60,4),new(211*s,1162,76,1));
                Twist(Ridge,new(229*s,1073,-11,11),new(278*s,1089,-22,8),
                      new(303*s,1135,-43,5),new(332*s,1147,-53,1));
                Twist(Trim,new(266*s,1131,-13,7),new(234*s,1162,-21,5),new(228*s,y+19,-17,1));
                if(s<0)Moss(149*s,1046,15,24);
            }

            public void Side(int arm,int s,float x,float hip){
                part=arm;
                float a=x+s*39,b=a+s*12, w=giant?1.32f:river?.85f:1;
                Rise(Core,new(a,567,-9,29*w,35*w),new(a,610,-10,41*w,40*w),
                     new(x+s*25,704,-3,52*w,55*w),new(x,769,0,54*w,58*w),new(x,819,-3,35*w,34*w));
                Lump(Ridge,x+21*s,688,27*w,34*w,71,33*w,-12*s);
                Lump(Ridge,x+27*s,706,-30*w,38*w,80,38*w,-15*s);
                Lump(river?Trim:Ridge,x+s*9,780,0,72*w,63*w,70*w,-18*s);
                if(tree){
                    Moss(x+s*18,827,0,59);
                    Twist(Ridge,new(x+s*42,711,14,16),new(x+s*67,777,18,12),
                          new(x+s*48,829,0,9),new(x+s*76,870,-10,2));
                }
                if(river){
                    Rise(Trim,new(x+s*20,710,0,69,66),new(x+s*19,719,0,70,69),
                         new(x+s*8,788,0,59,63),new(x,816,0,43,47));
                    for(int i=-2;i<=2;i++)Lump(Ridge,x+s*(21+27*i),726,66-9*Abs(i),5,5,4);
                }
                if(giant){
                    Lump(Mantle,x+10*s,844,3,87,27,86,-s*13);
                    Spire(x+44*s,819,0,76*s,82,10,32);
                    Spire(x+77*s,800,-36,67*s,53,-19,26);
                }
                part++;
                float wrist=tree?384:409;
                Rise(Core,new(b,wrist-17,64,31*w,34*w),new(b,wrist+22,55,33*w,37*w),
                     new(a+s*13,518,18,53*w,55*w),new(a+s*7,566,-3,49*w,51*w),
                     new(a,607,-10,39*w,44*w),new(a,634,-8,26*w,27*w));
                Twist(Ridge,new(b,wrist,86,21*w),new(b-s*13,492,60*w,29*w),
                      new(a+s*8,555,42*w,31*w),new(a+s*23,610,8,13*w));
                Lump(Ridge,b+s*34,528,5,31*w,78,48*w,-9*s);
                if(river){
                    for(int i=0;i<3;i++)
                        Twist(i==2?Trim:Mantle,new(b,wrist+8+24*i,56-i*7,36+i*6),
                              new(b,wrist+27+24*i,52-i*7,41+i*6));
                }
                if(giant){
                    Spire(b+s*41,508,1,54*s,91,-51,25);
                    Lump(Mantle,b+42*s,591,-12,43,13,49,-9*s);
                }
                if(tree)Twist(Trim,new(a-s*26,597,11,6),new(b-s*35,525,58,9),
                              new(b+s*10,460,92,8),new(b+s*30,wrist,62,4));
                // Long palms and knuckles, with fingers curled independently in depth.
                float palm=wrist-43;
                Lump(Ridge,b,palm+9,79,36*w,62,52*w,-6*s);
                for(int i=0;i<4;i++){
                    float z=78+(i-1.5f)*23*w,len=(tree?112:75)-Abs(i-1.4f)*13;
                    Twist(i%2==0?Ridge:Core,new(b+11*s,palm,z,14*w),
                          new(b+15*s,palm-len*.46f,z+i*2,12*w),
                          new(b+5*s,palm-len*.86f,z+i*4,9*w),new(b-15*s,palm-len,z+i*4,4*w));
                }
                Twist(Ridge,new(b-s*12,palm+33,110,20*w),new(b-s*32,palm+5,132,15*w),
                      new(b-s*45,palm-31,123,9*w));
                part++;
                float knee=hip+s*17,heel=knee+18*s;
                Rise(Core,new(knee,226,26,36*w,37*w),new(knee,284,23,46*w,47*w),
                     new(hip+9*s,377,5,61*w,70*w),new(hip,467,-7,63*w,69*w),new(hip,503,-5,47*w,45*w));
                Lump(Ridge,hip+s*13,381,46*w,51*w,95,38*w,-9*s);
                Twist(Ridge,new(hip+50*s,492,3,19*w),new(hip+52*s,391,-21,32*w),
                      new(knee+36*s,315,14,21*w),new(knee,261,58,11*w));
                part++;
                Rise(Core,new(heel,32,-11,43*w,52*w),new(heel,94,-26,37*w,43*w),
                     new(knee+7*s,177,-8,51*w,55*w),new(knee,232,21,42*w,48*w),
                     new(knee,276,30,43*w,45*w),new(knee,292,25,27*w,33*w));
                Lump(river?Trim:Ridge,knee,257,62*w,38*w,48,25*w,s*6);
                Twist(Ridge,new(heel,48,24,26*w),new(heel-6*s,152,35*w,24*w),new(knee,227,57*w,32*w));
                Lump(Ridge,knee+s*31,177,-25,32*w,72,48*w,s*4);
                if(river)Rise(Mantle,new(heel,67,-17,43,47),new(heel,107,-20,46,49),new(heel,126,-15,42,52));
                if(tree){
                    Twist(Ridge,new(heel+s*24,28,18,10),new(heel+s*37,126,-4,13),
                          new(knee+12*s,195,52,12),new(knee-19*s,267,65,6));
                    Moss(knee+36*s,224,-26,25);
                }
                Rise(Ridge,new(heel,0,20,57*w,86*w),new(heel,18,24,59*w,92*w),
                     new(heel,44,14,52*w,69*w),new(heel,74,-17,37*w,40*w));
                for(int i=-1;i<=1;i++){
                    float toe=heel+i*33*w;
                    Rise(Core,new(toe,0,94*w,19*w,41*w),new(toe,16,94*w,21*w,46*w),
                         new(toe,32,81*w,17*w,41*w),new(toe,41,68*w,9*w,24*w));
                }
            }
        }
    }
}
