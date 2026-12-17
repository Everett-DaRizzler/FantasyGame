using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Shoulder-height units, +Z forward. Mesh data is immutable after the first
    // build. Only joints and renderers are per-instance, including on respawn.
    public static class FaunaModel
    {
        static readonly float[] heights = {1.30f, .88f, .43f, .92f, .30f, .82f};
        static readonly Part[] species = new Part[6];
        static Material hide;

        public static void Build(Transform root,int kind)
        {
            if(!hide) hide = Fur();
            var body = species[kind];
            if(body == null || !body.mesh){
                body = new Anatomy(kind).Make();
                species[kind] = body;
            }
            body.Attach(root, Vector3.zero, heights[kind]);
        }

        // Each row follows the coat from spine to flank to underside. Short
        // guard hairs break the borders, with a longer wave in the undercoat.
        const int Stag=0, Mane=1, Sienna=2, Chamois=3, Goat=4, Bristle=5,
            Rust=6, Ruff=7, Grizzle=8, Silver=9, Snow=10, Milk=11,
            Sock=12, Hoof=13, Ink=14, Amber=15, Blush=16, Horn=17,
            Ivory=18, Bark=19, Slate=20, Saddle=21, Cream=22, Umber=23;
        static Material Fur()
        {
            (int top,int side,int belly)[] dyes = {
                (0x633d2c,0xb26a3b,0xe4c297), (0x392e27,0x654132,0x503528),
                (0x774229,0xa86339,0xc88d57), (0x493b31,0x97704e,0xe0cbab),
                (0x544333,0x86654e,0xc6a88b), (0x302c2b,0x675345,0x42362f),
                (0x9d4123,0xd76a2b,0xffdfab), (0x9e4228,0xd56e31,0xffefce),
                (0x302e30,0x867d71,0xe4d5bb), (0x514f50,0xb4ab9d,0xece4d4),
                (0xbdbab1,0xeeeae2,0xfffdf4), (0xdbc8aa,0xffedd4,0xf3e2ca),
                (0x271f21,0x382a25,0x4c392c), (0x3a322e,0x292523,0x1c1818),
                (0x0e0f13,0x161312,0x161419), (0x8c4f24,0xeaa953,0x984b19),
                (0x583d38,0xa16f60,0x5c413a), (0x513e2e,0x93795a,0xb59671),
                (0xc6aa7d,0xecd5a8,0xd7b789), (0x48362b,0x694d37,0x886249),
                (0x393534,0x4a4644,0x594f48), (0x302c2a,0x564d40,0x806952),
                (0xf8ecd6,0xfffbef,0xf6eee1), (0x513f34,0x705442,0x805e45)
            };
            Color RGB(int c) => new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
            const int n=256;
            var atlas = new Texture2D(n*4,n*8,TextureFormat.RGBA32,4,false){
                name="Fell wildlife • guard hair",filterMode=FilterMode.Trilinear,anisoLevel=2
            };
            var tile = new Color32[n*n];
            var random = new System.Random(367);
            for(int k=0;k<dyes.Length;k++){
                Color dorsal=RGB(dyes[k].top),coat=RGB(dyes[k].side),under=RGB(dyes[k].belly);
                for(int x=0;x<n;x++){
                    float d=-Cos(2*PI*(x-24f)/208f);
                    float tip=0;
                    for(int y=0;y<n;y++){
                        float coarse=PerlinNoise(x*.161f,k*3+y*.058f)-.5f;
                        tip=.79f*tip+.21f*((float)random.NextDouble()-.5f);
                        float grain=tip+.43f*coarse;
                        float h=d+grain*.32f;
                        Color color=Color.Lerp(coat,dorsal,(h-.24f)*1.28f);
                        color=Color.Lerp(color,under,(-h-.36f)*2.9f);
                        color*=1+grain*(k>=Hoof && k<=Blush ? .16f : .68f);
                        color.a=k==Amber||k==Ink?.95f:k==Hoof||k==Horn?.48f:.24f;
                        tile[y*n+x]=color;
                    }
                }
                atlas.SetPixels32(k%4*n,k/4*n,n,n,tile);
            }
            atlas.Apply(true,true);
            var mat=new Material(Resources.Load<Material>("ValleyLit")){
                name="Fell wildlife • winter coats",enableInstancing=true
            };
            mat.SetColor("_BaseColor",Color.white);
            mat.SetTexture("_BaseMap",atlas);
            mat.SetFloat("_Smoothness",.66f);
            mat.SetFloat("_SmoothnessTextureChannel",1);
            mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            return mat;
        }

        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        readonly struct Ring
        {
            public readonly Vector3 center;
            public readonly float width, depth;
            public Ring(float y,float z,float w,float d,float x=0)
            {
                center=P(x,y,z); width=w; depth=d;
            }
        }

        sealed class Part
        {
            readonly string label;
            readonly Vector3 origin;
            readonly List<Part> children = new();
            List<Vector3> points = new();
            List<Vector2> uv = new();
            List<int> faces = new();
            List<(int,int)> seams = new();
            public Mesh mesh;
            public Part(string name, Vector3 center){ label=name; origin=center; }
            public Part Child(string name,Vector3 center)
            {
                var child=new Part(name,center);
                children.Add(child);
                return child;
            }
            public void Attach(Transform parent,Vector3 parentOrigin,float height)
            {
                var obj=new GameObject(label);
                obj.transform.SetParent(parent,false);
                obj.transform.localPosition=(origin-parentOrigin)*height;
                if(!mesh){
                    for(int i=0;i<points.Count;i++) points[i]=(points[i]-origin)*height;
                    mesh=new Mesh { name="Wildlife • "+label };
                    mesh.SetVertices(points); mesh.SetUVs(0,uv);
                    mesh.SetTriangles(faces,0);
                    mesh.RecalculateNormals();
                    var normals=mesh.normals;
                    foreach(var (a,b) in seams) normals[a]=normals[b]=(normals[a]+normals[b]).normalized;
                    mesh.normals=normals;
                    mesh.RecalculateTangents();
                    mesh.UploadMeshData(true);
                    points=null; uv=null; faces=null; seams=null;
                }
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=hide;
                foreach(var c in children)c.Attach(obj.transform,origin,height);
            }

            void Tri(int a,int b,int c){faces.Add(a);faces.Add(b);faces.Add(c);}

            // Cross sections are wound around the travel vector. The transverse
            // axis stays level through neck and leg bends, avoiding corkscrews.
            public void Sweep(int coat,int sides,params Ring[] path)=>Loft(coat,sides,Vector3.zero,path);
            public void Loft(int coat,int sides,Vector3 axis,params Ring[] path)
            {
                int first=points.Count;
                Vector2 Map(float u,float v)=>new Vector2((coat%4+(12+104*u)/128)/4,
                    (coat/4+(12+104*v)/128)/8);
                for(int i=0;i<path.Length;i++){
                    var q=path[i];
                    Vector3 along=axis != Vector3.zero ? axis : (path[Min(i+1,path.Length-1)].center-path[Max(0,i-1)].center).normalized;
                    Vector3 up=Vector3.Cross(along,Vector3.right).normalized;
                    if(up.sqrMagnitude<.01f)up=Vector3.up;
                    Vector3 across=Vector3.Cross(up,along);
                    int start=points.Count;
                    seams.Add((start,start+sides));
                    for(int j=0;j<=sides;j++){
                        float u=(float)j/sides, angle=2*PI*u;
                        points.Add(q.center+across*(Sin(angle)*q.width)-up*(Cos(angle)*q.depth));
                        uv.Add(Map(u,(float)i/(path.Length-1)));
                        if(i==0||j==0)continue;
                        int a=start+j-sides-2;
                        Tri(a,a+1,a+sides+1);
                        Tri(a+1,a+sides+2,a+sides+1);
                    }
                }
                int last=points.Count-sides-1,cap=points.Count;
                points.Add(path[0].center); points.Add(path[path.Length-1].center);
                uv.Add(Map(.5f,0)); uv.Add(Map(.5f,1));
                for(int i=0;i<sides;i++){
                    Tri(cap,first+i+1,first+i);
                    Tri(cap+1,last+i,last+i+1);
                }
            }

            public void Oval(int coat,float x,float y,float z,float w,float h,float l)
            {
                var path=new Ring[9];
                for(int i=0;i<path.Length;i++){
                    float a=PI*(i+.1f)/8.2f, r=Sin(a);
                    path[i]=new Ring(y,z-l*Cos(a),w*r,h*r,x);
                }
                Sweep(coat,14,path);
            }
        }

        sealed class Anatomy
        {
            readonly bool stag, boar, fox, ibex, hare, wolf, canine;
            readonly int coat, leg, neck, mask;
            readonly float fore, aft, breadth, haunch;
            readonly Part body=new Part("Body",P(0,.77f,0));
            Part head;

            public Anatomy(int kind)
            {
                stag=kind==0; boar=kind==1; fox=kind==2;
                ibex=kind==3; hare=kind==4; wolf=kind==5;
                canine=wolf||fox;
                coat=stag?Stag:boar?Bristle:fox?Rust:ibex?Chamois:hare?Snow:Grizzle;
                leg=stag?Sienna:boar?Umber:fox?Rust:ibex?Goat:hare?Snow:Silver;
                neck=stag?Mane:boar?Bristle:fox?Ruff:ibex?Goat:hare?Snow:Grizzle;
                mask=stag?Stag:boar?Bristle:fox?Rust:ibex?Chamois:hare?Snow:Silver;
                fore=stag?.37f:boar?.45f:fox?.455f:ibex?.41f:hare?.39f:.42f;
                aft=stag?-.37f:boar?-.48f:fox?-.465f:ibex?-.42f:hare?-.36f:-.41f;
                breadth=stag?.163f:boar?.255f:fox?.157f:ibex?.20f:hare?.262f:.187f;
                haunch=hare?.315f:boar?.265f:ibex?.218f:.193f;
            }

            public Part Make()
            {
                float w=breadth, h=haunch, belly=boar?.30f:hare?.36f:ibex?.266f:.228f;
                float c=boar?.654f:hare?.503f:.75f;
                float back=hare?.66f:boar?.64f:.775f;
                body.Loft(coat,28,Vector3.forward,
                    new(back-.046f,aft-h,.022f,.067f),
                    new(back-.016f,aft-h*.87f,w*.59f,h*.73f),
                    new(back,aft-h*.57f,w*.83f,h*.994f),
                    new(back,aft,w*.94f,h*1.12f),
                    new(back,aft+h*.67f,w*.88f,h*1.07f),
                    new(c+.028f,aft*.35f,w*.92f,belly*(canine?.76f:.92f)),
                    new(c,0,w,belly*.99f),
                    new(c,fore*.46f,w*1.05f,belly*1.055f),
                    new(c+.004f,fore*.81f,w*1.01f,belly*1.11f),
                    new(c+.014f,fore,w*.944f,belly*1.09f),
                    new(c,fore+w*.61f,w*.79f,belly*.86f),
                    new(c-.01f,fore+w,w*.53f,belly*.60f),
                    new(c-.012f,fore+w*1.22f,.025f,belly*.19f));
                for(int s=-1;s<=1;s+=2){
                    Limb(s,true); Limb(s,false);
                }
                Tail(back);
                Face(c);
                return body;
            }

            void Limb(int side,bool front)
            {
                float z=front?fore:aft;
                float x=side*breadth*(front?.621f:.666f);
                float y=hare?(front?.51f:.63f):boar?.687f:.787f;
                string name=(front?"F":"B")+(side<0?"L":"R");
                var limb=body.Child(name,P(x,y,z));
                float thigh=breadth*(front?.49f:.551f);
                float reach=front?(boar?.156f:hare?.13f:.121f):haunch*.90f;
                float cuff=stag?.029f:boar?.061f:hare?.072f:ibex?.041f:fox?.039f:.046f;
                float bend=front?-.052f:hare?.165f:canine?.12f:.082f;
                float ky=hare?(front?.227f:.183f):boar?.265f:front?.37f:.343f;
                float kz=z+(front?.003f:hare?-.19f:canine?-.145f:-.097f);
                float footZ=kz+(front?.01f:hare?.18f:.038f);
                float kneeX=x*1.09f;
                limb.Loft(wolf?Grizzle:leg,18,Vector3.down,
                    new(y+reach*.923f,z-.01f,thigh*.28f,reach*.27f,x*.73f),
                    new(y+reach*.67f,z,thigh*.736f,reach*.69f,x*.89f),
                    new(y,z,thigh,reach,x),
                    new(Lerp(y,ky,.25f),z+bend*.37f,thigh*.96f,reach*1.033f,x*1.045f),
                    new(Lerp(y,ky,.47f),z+bend*.84f,thigh*.853f,reach*.83f,kneeX),
                    new(Lerp(y,ky,.605f),z+bend,thigh*.748f,reach*.664f,kneeX),
                    new(Lerp(y,ky,.81f),Lerp(z+bend,kz,.54f),cuff*1.22f,cuff*1.86f,kneeX),
                    new(ky,kz,cuff,cuff*1.12f,kneeX),
                    new(ky-cuff*.83f,kz,cuff*.69f,cuff*.71f,kneeX));
                var shin=limb.Child(name+"_Knee",P(kneeX,ky,kz));
                int lower=fox?Sock:hare?Snow:wolf?Silver:boar?Saddle:ibex?Bark:Sienna;
                float ankle=hare?.075f:canine?.118f:.099f;
                shin.Loft(lower,14,Vector3.down,
                    new(ky+cuff*.72f,kz,cuff*.69f,cuff*.80f,kneeX),
                    new(ky,kz,cuff*1.023f,cuff*1.167f,kneeX),
                    new(ky-cuff,kz,cuff*.93f,cuff*.94f,kneeX),
                    new(Lerp(ky,ankle,.65f),Lerp(kz,footZ,.62f),cuff*.74f,cuff*.86f,kneeX),
                    new(ankle,footZ,cuff*.933f,cuff*.977f,kneeX),
                    new(.047f,footZ+.028f,cuff*.816f,cuff*.812f,kneeX));
                if(canine||hare){
                    float l=hare&&!front?.174f:.083f;
                    float paw=hare?.074f:cuff*1.34f;
                    shin.Oval(lower,kneeX,.051f,footZ+l*.41f,paw,.051f,l);
                    for(int i=-1;i<=1;i++){
                        float toe=footZ+l*1.153f-Abs(i)*.011f, tx=kneeX+i*paw*.569f;
                        shin.Oval(lower,tx,.033f,toe,paw*.42f,.033f,.046f);
                        if(canine)shin.Oval(Hoof,tx,.018f,toe+.039f,.009f,.011f,.015f);
                    }
                }else{
                    float toeWidth=stag?.0185f:ibex?.023f:.031f;
                    for(int i=-1;i<=1;i+=2){
                        float tx=kneeX+i*toeWidth;
                        shin.Loft(Hoof,12,Vector3.down,
                            new(.076f,footZ+.019f,toeWidth*.78f,.033f,tx),
                            new(.049f,footZ+.025f,toeWidth*1.08f,.051f,tx),
                            new(.012f,footZ+.041f,toeWidth*1.17f,.059f,tx),
                            new(0,footZ+.042f,toeWidth*.963f,.053f,tx));
                    }
                }
            }

            void Tail(float y)
            {
                float z=aft-haunch*.788f;
                var tail=body.Child("Tail",P(0,y+.071f,z));
                if(hare)tail.Oval(Cream,0,y+.037f,z-.091f,.112f,.127f,.113f);
                else if(canine){
                    float f=fox?1.21f:1f, end=z-.49f*f;
                    // Tip towards rump so the pale guard hairs face down.
                    tail.Sweep(fox?Milk:Sock,16,
                        new(.229f,end-.245f*f,.007f,.009f,.046f),
                        new(.255f,end-.174f*f,.042f*f,.053f*f,.037f),
                        new(.30f,end-.088f*f,.067f*f,.074f*f,.021f),
                        new(.35f,end,.079f*f,.082f*f));
                    tail.Sweep(fox?Rust:Grizzle,22,
                        new(.314f,end-.053f*f,.074f*f,.079f*f,.013f),
                        new(.38f,end+.04f*f,.088f*f,.092f*f),
                        new(.488f,end+.149f*f,.094f*f,.099f*f),
                        new(.619f,end+.247f*f,.081f*f,.086f*f),
                        new(.746f,z-.118f,.071f,.074f),
                        new(y+.043f,z-.034f,.062f,.067f),
                        new(y+.055f,z+.075f,.041f,.045f));
                }else if(boar){
                    tail.Sweep(Bark,10,new(y+.083f,z+.05f,.023f,.023f),
                        new(y+.043f,z-.083f,.019f,.02f),new(y-.076f,z-.105f,.015f,.016f),
                        new(y-.237f,z-.08f,.013f,.012f));
                    tail.Oval(Sock,0,y-.251f,z-.083f,.029f,.077f,.026f);
                }else{
                    body.Oval(ibex?Chamois:Milk,0,y-.019f,z+.015f,.122f,.135f,.062f);
                    tail.Sweep(ibex?Saddle:Sienna,16,
                        new(y+.066f,z+.067f,.039f,.043f),
                        new(y+.073f,z-.032f,.068f,.046f),
                        new(y+.026f,z-.085f,.057f,.043f),
                        new(y-.079f,z-.091f,.012f,.013f));
                }
            }

            void Face(float chest)
            {
                head=body.Child("Head",P(0,chest+.068f,fore+.03f));
                float y=stag?1.254f:boar?.717f:fox?1.152f:ibex?1.206f:hare?.942f:1.113f;
                float z=fore+(stag?.304f:boar?.345f:fox?.295f:ibex?.25f:hare?.181f:.302f);
                float w=stag?.098f:boar?.171f:fox?.145f:ibex?.111f:hare?.184f:.137f;
                float h=stag?.115f:boar?.191f:fox?.15f:ibex?.129f:hare?.197f:.15f;
                float n=breadth;
                float dz=z-fore, dy=y-chest;
                head.Sweep(neck,24,
                    new(chest,fore-.058f,n*.85f,n*.99f),
                    new(chest+dy*.22f,fore+dz*.226f,n*.968f,n*1.127f),
                    new(chest+dy*.51f,fore+dz*.475f,n*.891f,n*1.082f),
                    new(chest+dy*.76f,fore+dz*.691f,n*.72f,n*.852f),
                    new(y-.026f,z-.055f,w*.901f,h*.843f),
                    new(y,z,w*.673f,h*.623f));
                if(boar){
                    for(int i=0;i<20;i++){
                        float t=i/19f, b=.052f+t*.685f;
                        float a=.949f+.052f*Sin(t*PI)-.064f*t;
                        float x=.025f*Sin(i*7.61f);
                        body.Sweep(i%3==0?Bark:Sock,8,
                            new(a-.074f,b,.031f,.039f,x),
                            new(a-.003f,b-.041f,.021f,.028f,x),
                            new(a+.055f+.019f*Sin(i*13.2f),b-.119f,.003f,.003f,x));
                    }
                }
                float l=stag?.238f:boar?.414f:fox?.261f:ibex?.267f:hare?.205f:.249f;
                float drop=stag?.134f:boar?.16f:fox?.069f:ibex?.164f:hare?.096f:.06f;
                float muzzle=boar?.53f:hare?.496f:fox?.297f:wolf?.418f:.542f;
                // A continuous wedge from occiput through brow and bridge.
                head.Loft(mask,26,Vector3.forward,
                    new(y,z-w*1.13f,w*.224f,h*.41f),
                    new(y,z-w*.795f,w*.811f,h*.825f),
                    new(y,z-w*.436f,w*.944f,h*.986f),
                    new(y,z,w,h),
                    new(y-drop*.073f,z+l*.223f,w*.91f,h*.903f),
                    new(y-drop*.283f,z+l*.399f,w*.744f,h*.703f),
                    new(y-drop*.567f,z+l*.568f,w*muzzle*1.217f,h*muzzle*1.243f),
                    new(y-drop*.822f,z+l*.8f,w*muzzle*1.042f,h*muzzle*1.067f),
                    new(y-drop,z+l,w*muzzle*.892f,h*muzzle*.866f));
                float ny=y-drop,nz=z+l,m=w*muzzle;
                head.Oval(boar?Umber:Milk,0,ny-m*.622f,nz-m*.59f,m*.849f,m*.536f,m*.906f);
                if(!hare)head.Oval(Hoof,0,ny-m*.415f,nz-m*.425f,m*.923f,m*.158f,m*.993f);
                head.Oval(boar?Slate:hare?Blush:Ink,0,ny+m*.135f,nz+m*.095f,
                    m*(hare?.381f:boar?1.031f:.756f),m*(hare?.275f:boar?.928f:.528f),m*.461f);
                for(int s=-1;s<=1;s+=2){
                    if(!hare)head.Oval(boar?Ink:Hoof,s*m*.367f,ny+m*.201f,nz+m*.49f,
                        m*.18f,m*(boar?.32f:.119f),m*.085f);
                    float eye=hare?.037f:canine?.021f:ibex?.017f:boar?.021f:.015f;
                    float ex=s*w*.852f,ey=y+h*.083f,ez=z+l*.25f;
                    head.Oval(boar?Saddle:hare?Cream:Bark,ex,ey,ez,eye*.97f,eye*1.34f,eye*1.568f);
                    head.Oval(Ink,ex+s*eye*.275f,ey,ez+.004f,eye*.945f,eye*.937f,eye*1.209f);
                    if(!hare){
                        head.Oval(canine?Amber:Horn,ex+s*eye*.907f,ey,ez+eye*.817f,eye*.477f,eye*.688f,eye*.637f);
                        head.Oval(Ink,ex+s*eye*1.145f,ey,ez+eye*1.053f,eye*.312f,
                            eye*(ibex?.218f:.611f),eye*(fox?.192f:.434f));
                    }
                    head.Oval(Cream,ex+s*eye*(hare?1.057f:1.248f),ey+eye*.356f,
                        ez+eye*(hare?.487f:1.117f),eye*.138f,eye*.136f,eye*.172f);
                    if(!hare)head.Oval(boar?Bark:leg,ex-s*.01f,ey+eye*1.224f,ez-.011f,
                        eye*1.24f,eye*.625f,eye*2.24f);
                    if(canine){
                        // Pale cheek whiskers taper into the winter ruff.
                        head.Sweep(Milk,14,
                            new(y-h*.499f,z+l*.702f,w*.19f,h*.146f,s*w*.326f),
                            new(y-h*.413f,z+l*.261f,w*.253f,h*.268f,s*w*.649f),
                            new(y-h*.391f,z,w*.218f,h*.298f,s*w*.799f),
                            new(y-h*.592f,z-w*.916f,.009f,.011f,s*w*1.144f));
                        for(int i=0;i<5;i++){
                            float a=y-h*(.23f+.204f*i);
                            head.Sweep(i==0?leg:neck,9,
                                new(a,z-.031f,w*.246f,h*.316f,s*w*.842f),
                                new(a-.041f,z-.121f,w*.202f,h*.193f,s*w*.986f),
                                new(a-.101f,z-.195f-.012f*i,.004f,.005f,s*w*(1.194f-.032f*i)));
                        }
                    }
                    if(boar){
                        head.Sweep(Ivory,14,
                            new(ny-.065f,nz-.11f,.029f,.03f,s*.077f),
                            new(ny-.046f,nz-.069f,.026f,.029f,s*.116f),
                            new(ny-.018f,nz-.044f,.019f,.02f,s*.132f),
                            new(ny+.023f,nz-.049f,.012f,.013f,s*.144f),
                            new(ny+.056f,nz-.072f,.002f,.002f,s*.146f));
                    }
                    Ear(s,y,z,w,h);
                    if(stag)Antler(s,y,z);
                    if(ibex)IbexHorn(s,y,z);
                }
                if(ibex)head.Sweep(Sock,12,
                    new(ny-.039f,nz-.083f,.049f,.046f),
                    new(ny-.114f,nz-.101f,.041f,.03f),
                    new(ny-.219f,nz-.094f,.008f,.012f));
            }

            void Ear(int side,float y,float z,float w,float h)
            {
                float rise=hare?.506f:fox?.276f:wolf?.232f:boar?.224f:.145f;
                float spread=hare?.103f:canine?.064f:boar?.13f:.182f;
                float width=hare?.082f:canine?.087f:boar?.116f:.059f;
                float x=side*w*.551f;
                float r=hare?.153f:canine?.041f:.083f;
                y+=h*.431f;
                z-=w*.325f;
                Ring Section(float t,float radius,float thickness,float offset=0)=>
                    new(y+rise*t,z-r*t+offset,width*radius,width*thickness,x+side*spread*t);
                head.Sweep(fox||hare?Sock:boar?Bark:neck,14,
                    Section(0,.452f,.37f),Section(.25f,.93f,.435f),
                    Section(.506f,hare?1:.868f,.342f),Section(.8f,hare?.748f:.414f,.196f),
                    Section(.949f,hare?.394f:.161f,.094f),Section(1,.036f,.024f));
                head.Sweep(boar?Umber:hare?Blush:Milk,12,
                    Section(.136f,.15f,.095f,width*.355f),Section(.328f,.66f,.179f,width*.343f),
                    Section(.602f,hare?.674f:.502f,.112f,width*.268f),
                    Section(.878f,.078f,.037f,width*.17f));
            }

            void Antler(int s,float y,float z)
            {
                // Burr, brow tine, bez, trez and forked crown.
                Ring A(float x,float dy,float dz,float radius)=>
                    new(y+dy,z+dz,radius,radius*.927f,s*x);
                head.Sweep(Horn,14,
                    A(.043f,.069f,.005f,.031f),A(.061f,.148f,-.009f,.024f),
                    A(.106f,.217f,-.055f,.022f),A(.174f,.275f,-.139f,.02f),
                    A(.252f,.356f,-.216f,.017f),A(.309f,.439f,-.245f,.015f),
                    A(.332f,.508f,-.281f,.012f),A(.346f,.587f,-.362f,.007f),
                    A(.339f,.66f,-.409f,.0014f));
                head.Oval(Bark,s*.061f,y+.141f,z-.009f,.034f,.014f,.033f);
                head.Sweep(Horn,12,A(.061f,.162f,-.024f,.018f),A(.083f,.185f,.061f,.016f),
                    A(.078f,.224f,.124f,.01f),A(.07f,.286f,.159f,.001f));
                head.Sweep(Horn,12,A(.129f,.237f,-.088f,.017f),A(.14f,.296f,-.027f,.012f),
                    A(.131f,.383f,.016f,.001f));
                head.Sweep(Horn,12,A(.243f,.349f,-.209f,.016f),A(.244f,.422f,-.144f,.014f),
                    A(.23f,.517f,-.088f,.009f),A(.197f,.593f,-.046f,.001f));
                head.Sweep(Horn,12,A(.313f,.45f,-.254f,.014f),A(.373f,.515f,-.212f,.011f),
                    A(.404f,.608f,-.176f,.001f));
                head.Sweep(Horn,10,A(.333f,.508f,-.28f,.012f),A(.32f,.56f,-.253f,.011f),
                    A(.29f,.633f,-.231f,.006f),A(.267f,.69f,-.234f,.001f));
            }

            void IbexHorn(int s,float y,float z)
            {
                var arc=new Ring[73];
                for(int i=0;i<arc.Length;i++){
                    float t=i/72f, a=2.49f*t;
                    float x=s*(.052f+.238f*Sin(t*2.24f));
                    float ridge=(i%4==1?.011f:i%4==2?.006f:0)*Clamp01(1.72f-t*2.3f);
                    float r=.058f*(1-t)+.003f;
                    arc[i]=new Ring(y+.084f+.482f*Sin(a),z-.541f*(1-Cos(a)),r+ridge*.56f,r*1.247f+ridge,x);
                }
                head.Sweep(Horn,18,arc);
            }
        }
    }
}
