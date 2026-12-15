using System.Collections.Generic;
using UnityEngine;

namespace Hollow
{
    // Local -Z is the front. A single flat-shaded mesh and a shared point-sampled
    // palette keep the roof tiles, dressed stone and joinery to one draw per kit.
    public static class Hamlet
    {
        enum Ink
        {
            Pine, Oak, Bark, Copper, Chalk, Ochre, Rose, Cream,
            Slate, Flint, Ash, Mist, Tile, Rust, Ember, Wine,
            Spruce, Sage, Moss, Petal, Linen, Brass, Coal, Bronze,
            Window, Azure, Blue, Ocean, Velvet, Clay, Grey, Ice
        }
        static Material palette;
        static Material chimneyMist;
        static readonly Vector3 U = Vector3.up;
        static readonly Vector3 X = Vector3.right;
        static readonly Vector3 Z = Vector3.forward;

        static Material Palette()
        {
            if (palette) return palette;
            string[] colors = {
                "51352D","8B5539","352936","C88148","EFCE9B","E5AD6C","D98761","FFE3B4",
                "474652","716C6D","928879","ACA393","AD4430","96352A","C3613F","732B2D",
                "1E5454","568B78","78954A","E75248","FFE9B5","E4AD50","222333","946044",
                "FFBD55","65FFF8","305479","213E57","9A3143","BC6648","546779","79BEC6"
            };
            var diffuse = new Texture2D(8,4,TextureFormat.RGBA32,false);
            var glow = new Texture2D(8,4,TextureFormat.RGBA32,false);
            diffuse.name = "Hearth pigments";
            glow.name = "Hearth and rune light";
            diffuse.filterMode = glow.filterMode = FilterMode.Point;
            for (int i = 0; i < colors.Length; i++)
            {
                ColorUtility.TryParseHtmlString("#"+colors[i],out var c);
                diffuse.SetPixel(i%8,i/8,c);
                glow.SetPixel(i%8,i/8,i==(int)Ink.Window || i==(int)Ink.Azure ? c : Color.black);
            }
            diffuse.Apply(false,true);
            glow.Apply(false,true);
            palette = new Material(Shader.Find("Universal Render Pipeline/Lit")) {name="Hearth | carved timber, tile and stone"};
            palette.SetTexture("_BaseMap",diffuse);
            palette.SetFloat("_Smoothness",0.14f);
            palette.EnableKeyword("_EMISSION");
            palette.SetTexture("_EmissionMap",glow);
            palette.SetColor("_EmissionColor",Color.white*1.9f);
            return palette;
        }

        sealed class Kit
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> tris = new List<int>();
            readonly GameObject root;
            public Quaternion azimuth = Quaternion.identity;

            public Kit(string name, Vector3 pos, float yaw)
            {
                root = new GameObject(name);
                root.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            }
            public void Solid(Vector3 center,Vector3 size)
            {
                var col=root.AddComponent<BoxCollider>();
                col.center=center;
                col.size=size;
            }
            public void Finish()
            {
                var mesh = new Mesh {name=root.name};
                mesh.SetVertices(verts);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(tris,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                root.AddComponent<MeshFilter>().sharedMesh=mesh;
                root.AddComponent<MeshRenderer>().sharedMaterial=Palette();
            }
            public void Smoke(Vector3 chimney)
            {
                if(!chimneyMist)
                {
                    var puff=new Texture2D(32,32,TextureFormat.RGBA32,false);
                    puff.wrapMode=TextureWrapMode.Clamp;
                    for(int y=0;y<32;y++)
                        for(int x=0;x<32;x++)
                        {
                            float a=Mathf.Clamp01(1f-new Vector2(x-15.5f,y-15.5f).sqrMagnitude/240);
                            puff.SetPixel(x,y,new Color(1,1,1,a*a*.28f));
                        }
                    puff.Apply(false,true);
                    chimneyMist=new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name="Hearth | woodsmoke" };
                    chimneyMist.SetFloat("_Surface",1);
                    chimneyMist.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    chimneyMist.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    chimneyMist.SetFloat("_ZWrite",0);
                    chimneyMist.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    chimneyMist.SetColor("_BaseColor",new Color(.78f,.8f,.81f,1));
                    chimneyMist.SetTexture("_BaseMap",puff);
                    chimneyMist.renderQueue=3000;
                }
                var flue=new GameObject("Hearth | chimney");
                flue.transform.SetParent(root.transform,false);
                flue.transform.localPosition=chimney;
                var smoke=flue.AddComponent<ParticleSystem>();
                smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=smoke.main;
                main.startLifetime=new ParticleSystem.MinMaxCurve(3.1f,4.3f);
                main.startSpeed=0;
                main.startSize=new ParticleSystem.MinMaxCurve(1.65f,2.33f);
                main.maxParticles=23;
                var shape=smoke.shape;
                shape.enabled=false;
                var emission=smoke.emission;
                emission.rateOverTime=4;
                var wind=smoke.velocityOverLifetime;
                wind.enabled=true;
                wind.space=ParticleSystemSimulationSpace.World;
                wind.x=new ParticleSystem.MinMaxCurve(.36f,.72f);
                wind.y=new ParticleSystem.MinMaxCurve(.97f,1.33f);
                wind.z=new ParticleSystem.MinMaxCurve(.05f,.27f);
                var size=smoke.sizeOverLifetime;
                size.enabled=true;
                size.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,.25f),new Keyframe(.61f,1),new Keyframe(1,0)));
                var renderer=flue.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial=chimneyMist;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                smoke.Play();
            }
            public void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Ink col)
            {
                int i=verts.Count;
                verts.Add(azimuth*a);
                verts.Add(azimuth*b);
                verts.Add(azimuth*c);
                verts.Add(azimuth*d);
                int index=(int)col;
                var st=new Vector2((index%8+0.5f)/8f,(index/8+0.5f)/4f);
                for(int j=0;j<4;j++) uv.Add(st);
                tris.Add(i);tris.Add(i+1);tris.Add(i+2);
                if(c!=d) {tris.Add(i);tris.Add(i+2);tris.Add(i+3);}
            }
            // Extrude a clockwise profile viewed from the street toward +Z.
            public void Stone(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 back,Ink col)
            {
                Face(a,b,c,d,col);
                Face(a+back,d+back,c+back,b+back,col);
                Face(a,a+back,b+back,b,col);
                Face(b,b+back,c+back,c,col);
                Face(c,c+back,d+back,d,col);
                Face(d,d+back,a+back,a,col);
            }
            public void Box(Vector3 pos,Vector3 size,Ink col)
            {
                Box(pos,size,col,Quaternion.identity);
            }
            public void Box(Vector3 pos,Vector3 size,Ink col,Quaternion rotation)
            {
                var x=rotation*X*(size.x*.5f);
                var y=rotation*U*(size.y*.5f);
                var z=rotation*Z*(size.z*.5f);
                var p=pos-z;
                Stone(p-x-y,p-x+y,p+x+y,p+x-y,z*2,col);
            }
            public void Box(float x,float y,float z,float w,float h,float d,Ink col)
            {
                Box(new Vector3(x,y,z),new Vector3(w,h,d),col);
            }
            public void Beam(Vector3 a,Vector3 b,float width,Ink col)
            {
                Box((a+b)/2,new Vector3(width,(a-b).magnitude,width),col,Quaternion.FromToRotation(U,b-a));
            }
            public void Diamond(float x,float y,float z,float w,float h,Ink col)
            {
                Stone(new Vector3(x-w,y,z),new Vector3(x,y+h,z),new Vector3(x+w,y,z),new Vector3(x,y-h,z),Z*.055f,col);
            }
            public void Spire(float y,float h,float bottom,float top,Ink col)
            {
                var low=U*y;
                var high=U*(y+h);
                for(int i=0;i<4;i++)
                {
                    var q=Quaternion.Euler(0,i*90,0);
                    Face(low-q*(X+Z)*bottom,high-q*(X+Z)*top,high+q*(X-Z)*top,low+q*(X-Z)*bottom,col);
                }
            }
        }

        static void Window(Kit k,float x,float y,float z,Ink shutters,bool flowers)
        {
            k.Box(x,y,z-.06f,1.01f,1.2f,.14f,Ink.Bark);
            k.Box(x,y,z-.14f,.8f,.98f,.055f,Ink.Window);
            k.Box(x,y,z-.18f,.064f,1,.045f,Ink.Pine);
            k.Box(x,y+.1f,z-.19f,.82f,.065f,.05f,Ink.Pine);
            k.Box(x,y+.63f,z-.16f,1.25f,.11f,.31f,Ink.Oak);
            k.Box(x,y-.59f,z-.16f,1.23f,.11f,.32f,Ink.Oak);
            for(int side=-1;side<=1;side+=2)
            {
                k.Box(x+side*.71f,y,z-.07f,.34f,1.08f,.13f,shutters);
                for(int a=-1;a<=1;a+=2)
                    k.Box(x+side*.71f,y+a*.36f,z-.15f,.36f,.08f,.05f,Ink.Pine);
            }
            if(!flowers)return;
            k.Box(x,y-.69f,z-.34f,1.14f,.26f,.32f,Ink.Clay);
            k.Box(x,y-.59f,z-.34f,1.21f,.08f,.38f,Ink.Copper);
            for(int i=0;i<7;i++)
            {
                float dx=x+(i-3)*.15f;
                var p=new Vector3(dx,y-.49f-.055f*(i%3),z-.4f);
                k.Box(p,Vector3.one*.21f,i%2==0?Ink.Moss:Ink.Spruce,Quaternion.Euler(20,i*23,14*i));
                k.Box(p+new Vector3(.01f,.085f,-.1f),Vector3.one*.11f,i%3==1?Ink.Linen:Ink.Petal,Quaternion.Euler(29,i*61,22));
            }
        }

        static void Roof(Kit k,float eave,float rise,int v)
        {
            float peak=eave+rise;
            float gradient=rise/2.75f;
            for(int side=-1;side<=1;side+=2)
            {
                var end=new Vector3(side*3.23f,peak-gradient*3.23f,0);
                var ridge=U*peak;
                var tilt=Quaternion.Euler(0,0,-side*Mathf.Atan(gradient)*Mathf.Rad2Deg);
                k.Box((end+ridge)*.5f,new Vector3((end-ridge).magnitude,.17f,6.03f),Ink.Pine,tilt);
                for(int row=0;row<8;row++)
                {
                    for(int j=0;j<12;j++)
                    {
                        // Overlapping courses with varied potter's slip.
                        var p=Vector3.Lerp(ridge,end,(row+.5f)/8)+Z*((j-5.5f)*.49f);
                        int variation=(j*37+row*11+j*row+v*7)%9;
                        var col=variation<2?Ink.Rust:variation<4?Ink.Ember:Ink.Tile;
                        if(v==2) col=variation<3?Ink.Ocean:variation<6?Ink.Grey:Ink.Blue;
                        if(v==3 && variation>4) col=Ink.Wine;
                        k.Box(p+U*(.154f+.003f*variation),new Vector3((end-ridge).magnitude/8+.04f,.083f,.483f),col,tilt*Quaternion.Euler(0,0,side*6));
                    }
                }
                for(int j=-1;j<=1;j+=2)
                    k.Beam(ridge+Z*3*j+U*.05f,end+Z*3*j+U*.05f,.23f,Ink.Oak);
                k.Box(end.x,end.y-.04f,0,.18f,.23f,6.3f,Ink.Pine);
                for(int n=-2;n<=2;n++)
                    k.Beam(new Vector3(2.72f*side,eave-.99f,n*1.1f),end+Z*(n*1.1f)-U*.07f,.13f,Ink.Oak);
            }
            k.Box(0,peak+.15f,0,.29f,.27f,6.3f,v==2?Ink.Ocean:Ink.Wine);
            for(int side=-1;side<=1;side+=2)
            {
                k.Beam(new Vector3(0,peak,side*2.86f),new Vector3(0,peak+.46f,side*3.36f),.18f,Ink.Oak);
                k.Diamond(0,peak+.43f,side*3.35f-.03f,.115f,.235f,Ink.Brass);
            }
            float sx=v%2==0?1.51f:-1.25f;
            k.Box(sx,peak-.62f,.94f,.61f,2.4f,.62f,Ink.Flint);
            k.Box(sx,peak+.42f,.94f,.76f,.14f,.76f,Ink.Ash);
            k.Box(sx,peak+.65f,.94f,.54f,.16f,.56f,Ink.Coal);
            k.Box(sx,peak+.77f,.94f,.83f,.11f,.84f,Ink.Slate);
            if(v!=2) k.Smoke(new Vector3(sx,peak+.84f,.94f));
        }

        public static void House(Vector3 baseCenter,float yaw,int variant)
        {
            var k=new Kit("Hearth | house "+variant,baseCenter,yaw);
            int v=variant&3;
            float eave=v==1?4.55f:v==3?3.1f:3.55f;
            float rise=v==1?2.12f:v==0?2.73f:2.44f;
            Ink plaster=v==1?Ink.Ochre:v==2?Ink.Cream:v==3?Ink.Rose:Ink.Chalk;
            Ink shutters=v==2?Ink.Velvet:v==1?Ink.Sage:Ink.Spruce;
            k.Box(0,eave/2,0,5.5f,eave,5,plaster);
            k.Box(0,-.25f,0,5.57f,1.64f,5.07f,Ink.Flint);
            // Front and rear gables.
            for(int i=0;i<4;i++)
            {
                k.azimuth=Quaternion.Euler(0,i*90,0);
                bool front=i%2==0;
                float z=front?-2.5f:-2.75f;
                float half=front?2.75f:2.5f;
                if(front)
                {
                    var a=new Vector3(-half,eave,z);
                    var b=new Vector3(0,eave+rise,z);
                    var c=new Vector3(half,eave,z);
                    k.Face(a,b,c,c,plaster);
                    k.Beam(a-Z*.045f,b-Z*.045f,.14f,Ink.Pine);
                    k.Beam(c-Z*.045f,b-Z*.045f,.14f,Ink.Pine);
                    Window(k,0,eave+.64f,z,shutters,false);
                    k.Diamond(0,eave+1.6f,z-.098f,.16f,.275f,Ink.Brass);
                }
                k.Box(0,.57f,z-.036f,2*half,.15f,.19f,Ink.Oak);
                k.Box(0,eave-.06f,z-.04f,2*half,.2f,.2f,Ink.Pine);
                k.Box(0,2.48f,z-.045f,2*half,.14f,.16f,Ink.Oak);
                for(int s=-1;s<=1;s+=2)
                {
                    float post=(half-.09f)*s;
                    k.Box(post,eave*.5f,z-.05f,.2f,eave,.17f,Ink.Pine);
                    k.Box(.68f*s,eave*.5f,z-.042f,.15f,eave,.16f,Ink.Pine);
                    k.Beam(new Vector3(post,2.5f,z-.046f),new Vector3(s*1.14f,eave,z-.046f),.124f,Ink.Oak);
                    Window(k,s*(front?1.67f:1.53f),1.55f,z,shutters,(i+v)%2==0 || i==0);
                    if(v==1) Window(k,s*1.56f,3.48f,z,shutters,false);
                }
            }
            k.azimuth=Quaternion.identity;
            k.Box(0,1.12f,-2.61f,1.27f,2.36f,.22f,Ink.Bark);
            for(int j=-2;j<=2;j++) k.Box(j*.196f,1.11f,-2.74f,.186f,2.03f,.065f,Ink.Oak);
            k.Box(0,.52f,-2.8f,1,.112f,.06f,Ink.Pine);
            k.Diamond(0,1.69f,-2.8f,.24f,.31f,Ink.Window);
            k.Box(.32f,1.04f,-2.84f,.12f,.14f,.105f,Ink.Brass);
            k.Box(0,.025f,-2.86f,1.56f,.23f,.74f,Ink.Ash);
            k.Box(new Vector3(0,2.47f,-2.92f),new Vector3(1.92f,.16f,1.06f),Ink.Pine,Quaternion.Euler(-18,0,0));
            Roof(k,eave,rise,v);
            k.Solid(U*(eave-1)*.5f,new Vector3(5.6f,eave+1,5.2f));
            k.Solid(U*(eave+rise*.3f),new Vector3(3.28f,rise*.6f,5.28f));
            k.Finish();
        }

        public static void Tower(Vector3 baseCenter,float yaw)
        {
            var k=new Kit("The evening bell",baseCenter,yaw);
            k.Box(0,3.4f,0,3.61f,9.2f,3.61f,Ink.Chalk);
            k.Box(0,.1f,0,3.93f,2.23f,3.93f,Ink.Flint);
            k.Box(0,1.23f,0,4,.23f,4,Ink.Ash);
            k.Box(0,5.6f,0,3.9f,.26f,3.9f,Ink.Pine);
            k.Box(0,7.82f,0,4.24f,.18f,4.24f,Ink.Oak);
            k.Spire(7.9f,1.18f,2.4f,1.37f,Ink.Wine);
            k.Box(0,9.06f,0,2.93f,.26f,2.93f,Ink.Pine);
            for(int i=0;i<4;i++)
            {
                k.azimuth=Quaternion.Euler(0,i*90,0);
                k.Box(-1.77f,4.51f,-1.77f,.32f,6.54f,.32f,Ink.Pine);
                k.Box(0,3.31f,-1.84f,.73f,2.71f,.15f,Ink.Slate);
                k.Box(0,3.31f,-1.93f,.39f,2.32f,.09f,Ink.Window);
                k.Diamond(0,6.7f,-1.92f,.98f,.98f,Ink.Spruce);
                k.Diamond(0,6.7f,-1.98f,.76f,.76f,Ink.Brass);
                k.Diamond(0,6.7f,-2.04f,.47f,.5f,Ink.Pine);
                k.Diamond(0,6.7f,-2.1f,.22f,.41f,Ink.Window);
                k.Box(1.21f,10.33f,-1.21f,.27f,2.47f,.27f,Ink.Pine);
                for(int j=-1;j<=1;j+=2)
                    k.Beam(new Vector3(1.21f*j,10.47f,-1.2f),new Vector3(.42f*j,11.41f,-1.2f),.19f,Ink.Oak);
                k.Beam(new Vector3(1.57f,12.24f,-1.57f),U*15.62f,.11f,Ink.Brass);
            }
            k.azimuth=Quaternion.identity;
            k.Spire(9.56f,.51f,.69f,.41f,Ink.Brass);
            k.Spire(10f,.8f,.41f,.27f,Ink.Bronze);
            k.Box(0,10.88f,0,.15f,1.25f,.15f,Ink.Brass);
            k.Box(0,9.53f,0,.26f,.37f,.26f,Ink.Coal);
            k.Box(0,11.43f,0,3.62f,.24f,3.62f,Ink.Pine);
            k.Spire(11.53f,.74f,2.02f,1.48f,Ink.Spruce);
            k.Spire(12.27f,3.4f,1.49f,.04f,Ink.Ocean);
            k.Box(0,15.84f,0,.095f,1.65f,.095f,Ink.Brass);
            k.Box(U*15.68f,Vector3.one*.36f,Ink.Brass,Quaternion.Euler(0,45,45));
            k.Box(.75f,16.29f,0,1.46f,.55f,.034f,Ink.Velvet);
            k.Diamond(.42f,16.29f,-.04f,.13f,.22f,Ink.Brass);
            k.Solid(U*4,new Vector3(3.95f,10,3.95f));
            k.Finish();
        }

        public static void Shrine(Vector3 baseCenter,float yaw)
        {
            var k=new Kit("Arch of the rising tide",baseCenter,yaw);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*3.52f;
                k.Box(x,-.3f,0,1.98f,2,2.54f,Ink.Slate);
                k.Box(x,.77f,0,1.86f,.3f,2.35f,Ink.Ash);
                k.Box(x,2.38f,0,1.53f,2.98f,1.8f,Ink.Flint);
                k.Box(x,3.9f,0,1.98f,.32f,2.29f,Ink.Ash);
                k.Box(x,4.13f,0,1.81f,.19f,2.06f,Ink.Bronze);
                k.Solid(X*x+U*1.66f,new Vector3(1.96f,5.34f,2.38f));
                for(int a=-1;a<=1;a+=2)
                {
                    k.azimuth=Quaternion.Euler(0,a<0?180:0,0);
                    k.Box(x,2.36f,-.954f,.91f,2.91f,.16f,Ink.Ocean);
                    k.Box(x,2.36f,-1.049f,.044f,2.78f,.038f,Ink.Brass);
                    k.Diamond(x,2.49f,-1.105f,.4f,.99f,Ink.Brass);
                    k.Diamond(x,2.49f,-1.14f,.29f,.78f,Ink.Slate);
                    k.Diamond(x,2.49f,-1.184f,.14f,.51f,Ink.Azure);
                    for(int j=-1;j<=1;j+=2)
                        k.Box(x+.635f*j,2.32f,-.89f,.18f,2.9f,.28f,Ink.Ash);
                }
                k.azimuth=Quaternion.identity;
            }
            // Individual wedge stones on a semicircular archivolt.
            for(int i=0;i<13;i++)
            {
                float angle=Mathf.PI/13;
                float a=i*angle+.004f,b=(i+1)*angle-.004f;
                Vector3 start=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
                Vector3 end=new Vector3(Mathf.Cos(b),Mathf.Sin(b),0);
                bool key=i==6;
                float high=key?4.59f:4.04f+.07f*(i%3);
                float depth=key?1.15f:.87f+.034f*(i%2);
                Vector3 foot=U*4.2f-Z*depth;
                k.Stone(foot+end*2.72f,foot+end*high,foot+start*high,foot+start*2.72f,Z*depth*2,i%2==0?Ink.Ash:Ink.Flint);
                if(i>0&&i<12)
                {
                    var p=foot-Z*.04f;
                    k.Stone(p+end*2.99f,p+end*3.085f,p+start*3.085f,p+start*2.99f,Z*.06f,Ink.Brass);
                }
            }
            for(int i=0;i<2;i++)
            {
                k.azimuth=Quaternion.Euler(0,i*180,0);
                k.Diamond(0,8.04f,-1.22f,.55f,1.23f,Ink.Bronze);
                k.Diamond(0,8.04f,-1.28f,.41f,.97f,Ink.Ocean);
                k.Diamond(0,8.04f,-1.34f,.2f,.63f,Ink.Azure);
            }
            k.Solid(U*7.52f,new Vector3(6.48f,1.88f,1.78f));
            k.Finish();
        }

        public static void Lantern(Vector3 baseCenter)
        {
            var k=new Kit("Copper waylight",baseCenter,0);
            k.Box(0,1.07f,0,.17f,3.1f,.17f,Ink.Oak);
            k.Box(0,2.42f,-.26f,.18f,.16f,1.14f,Ink.Pine);
            k.Box(0,.085f,0,.36f,.63f,.36f,Ink.Flint);
            k.Box(0,.4f,0,.39f,.09f,.39f,Ink.Brass);
            k.Beam(U*1.92f,U*2.4f-Z*.46f,.108f,Ink.Pine);
            k.Box(0,2.2f,-.67f,.049f,.34f,.049f,Ink.Coal);
            k.Box(0,1.77f,-.67f,.34f,.53f,.34f,Ink.Window);
            k.Box(0,2.05f,-.67f,.49f,.105f,.49f,Ink.Bronze);
            k.Box(0,1.5f,-.67f,.44f,.095f,.44f,Ink.Pine);
            for(int s=-1;s<=1;s+=2)
                for(int t=-1;t<=1;t+=2)
                    k.Box(s*.17f,1.77f,-.67f+t*.17f,.04f,.54f,.04f,Ink.Coal);
            k.Solid(U*1.12f,new Vector3(.3f,2.75f,.3f));
            k.Finish();
        }

        public static void Fence(Vector3 a,Vector3 b)
        {
            var delta=b-a;
            if(delta.sqrMagnitude<.01f) return;
            var k=new Kit("Larch fence",a,Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg);
            float span=new Vector2(delta.x,delta.z).magnitude;
            var end=Z*span+U*delta.y;
            foreach(var v in new []{Vector3.zero,end})
            {
                k.Box(v+U*.45f,new Vector3(.165f,1.45f,.165f),Ink.Pine);
                k.Box(v+U*1.12f,new Vector3(.185f,.1f,.185f),Ink.Oak);
            }
            for(int j=0;j<2;j++)
            {
                var offset=U*(.4f+j*.5f)+X*.104f;
                k.Beam(offset,end+offset,.116f,Ink.Oak);
            }
            k.Solid(end/2+U*.55f,new Vector3(.22f,1.08f+Mathf.Abs(delta.y),span+.17f));
            k.Finish();
        }
    }
}
