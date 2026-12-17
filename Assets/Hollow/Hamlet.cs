using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Local -Z is the front. A single mesh and a shared point-sampled
    // palette keep the roof tiles, dressed stone and joinery to one draw per kit.
    public static partial class Hamlet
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
            diffuse.name="Hearth pigments";
            diffuse.filterMode=FilterMode.Point;
            for(int i=0;i<colors.Length;i++){
                ColorUtility.TryParseHtmlString("#"+colors[i],out var c);
                diffuse.SetPixel(i%8,i/8,c);
            }
            diffuse.Apply(false,true);
            palette=Surface.Masonry(diffuse);
            return palette;
        }

        sealed class Kit
        {
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Vector4> grain = new();
            readonly List<int> tris = new List<int>();
            readonly GameObject root;
            public Transform Root => root.transform;
            public bool Interior, Lamp;
            readonly List<Color32> glaze = new();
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
            public void RoundSolid(float radius,float height)
            {
                var col=root.AddComponent<CapsuleCollider>();
                col.center=U*(height*.5f);
                col.radius=radius;
                col.height=height;
            }
            public void Finish()
            {
                var mesh = new Mesh {name=root.name};
                if(verts.Count>65534) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(verts);
                mesh.SetTangents(grain);
                mesh.SetUVs(0,uv);
                // R selects lamp glass. G selects warm interior illumination.

                if(root.name=="Copper waylight")
                    for(int i=0;i<glaze.Count;i++)glaze[i]=new Color32(255,0,0,255);
                mesh.SetColors(glaze);
                mesh.SetTriangles(tris,0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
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
                // A turned profile narrows to a single vertex at the pole.
                // A collapsed first edge would give the visible triangle a zero tangent.
                if(a==b){ b=c; c=d; }
                if(b==c)c=d;
                if(a==d)d=c;
                bool triangle=c==d;
                if(a==b || a==c || b==c)return;
                int i=verts.Count;
                verts.Add(azimuth*a);
                verts.Add(azimuth*b);
                verts.Add(azimuth*c);
                if(!triangle)verts.Add(azimuth*d);
                int index=(int)col;
                var st=new Vector2((index%8+0.5f)/8f,(index/8+0.5f)/4f);
                // Orient planks with the long edge, masonry with gravity.
                Vector3 ab=b-a, ad=d-a, n=Vector3.Cross(ab,ad);
                bool plank=index<4||col==Ink.Spruce||col==Ink.Sage||col==Ink.Velvet;
                var axis=plank?(ab.sqrMagnitude>ad.sqrMagnitude?ab:ad):Vector3.Cross(n,U);
                if(axis.sqrMagnitude<1e-9f) axis=ab.sqrMagnitude>ad.sqrMagnitude?ab:ad;
                axis=azimuth*axis.normalized;
                var t=new Vector4(axis.x,axis.y,axis.z,-1);
                var shade=new Color32((byte)(Lamp?255:0),(byte)(Interior?255:0),0,255);
                for(int j=i;j<verts.Count;j++) {uv.Add(st);grain.Add(t);glaze.Add(shade);}
                tris.Add(i);tris.Add(i+1);tris.Add(i+2);
                if(!triangle) {tris.Add(i);tris.Add(i+2);tris.Add(i+3);}
            }
            // Extrude a clockwise profile viewed from the street toward +Z.
            public void Stone(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 back,Ink col)
            {
                Face(a,b,c,d,col);
                if(c==d) Face(a+back,c+back,b+back,b+back,col);
                else Face(a+back,d+back,c+back,b+back,col);
                Face(a,a+back,b+back,b,col);
                Face(b,b+back,c+back,c,col);
                if(c!=d) Face(c,c+back,d+back,d,col);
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
            // Turned metalwork. Each pair holds height and radius.
            public void Turn(Vector3 foot, Ink ink, int segments, params float[] profile)
            {
                for(int j=0;j<segments;j++)
                {
                    Vector3 a=Quaternion.Euler(0,360f*j/segments,0)*X;
                    Vector3 b=Quaternion.Euler(0,360f*(j+1)/segments,0)*X;
                    for(int i=0;i<profile.Length-2;i+=2){
                        Vector3 p=foot+U*profile[i],q=foot+U*profile[i+2];
                        Face(p+a*profile[i+1],p+b*profile[i+1],q+b*profile[i+3],q+a*profile[i+3],ink);
                    }
                }
            }
            public void Spire(float y,float h,float bottom,float top,Ink col,float lip=0)
            {
                var low=U*y;
                var high=U*(y+h);
                for(int i=0;i<4;i++)
                {
                    var q=Quaternion.Euler(0,i*90,0);
                    if(lip>0) Face(low-q*(X+Z)*bottom,low+q*(X-Z)*bottom,low+q*(X-Z)*(bottom-lip),low-q*(X+Z)*(bottom-lip),Ink.Slate);
                    Face(low-q*(X+Z)*bottom,high-q*(X+Z)*top,high+q*(X-Z)*top,low+q*(X-Z)*bottom,col);
                }
            }
        }

        public static void Tower(Vector3 baseCenter,float yaw)
        {
            var k=new Kit("The evening bell",baseCenter,yaw);
            k.Box(0,3.4f,0,3.61f,9.2f,3.61f,Ink.Mist);
            k.Box(0,.1f,0,3.93f,2.23f,3.93f,Ink.Flint);
            k.Box(0,1.23f,0,4,.23f,4,Ink.Ash);
            k.Box(0,5.6f,0,3.9f,.26f,3.9f,Ink.Pine);
            k.Box(0,7.82f,0,4.24f,.18f,4.24f,Ink.Oak);
            k.Spire(7.9f,1.18f,2.4f,1.37f,Ink.Wine,.53f);
            k.Box(0,9.06f,0,2.93f,.26f,2.93f,Ink.Pine);
            for(int i=0;i<4;i++)
            {
                k.azimuth=Quaternion.Euler(0,i*90,0);
                for(int j=0;j<16;j++){
                    float w=j%2==0?.46f:.34f;
                    k.Box(-1.65f,1.53f+j*.392f,-1.65f,w,.378f,.8f-w,j%3==0?Ink.Flint:Ink.Ash);
                }
                k.Box(0,3.31f,-1.84f,.73f,2.71f,.15f,Ink.Slate);
                k.Box(0,3.31f,-1.93f,.39f,2.32f,.09f,Ink.Window);
                k.Diamond(0,6.7f,-1.92f,.98f,.98f,Ink.Spruce);
                k.Diamond(0,6.7f,-1.98f,.76f,.76f,Ink.Brass);
                k.Diamond(0,6.7f,-2.04f,.47f,.5f,Ink.Pine);
                k.Diamond(0,6.7f,-2.1f,.22f,.41f,Ink.Window);
                k.Box(1.21f,10.33f,-1.21f,.46f,2.47f,.46f,Ink.Ash);
                k.Box(1.21f,10.21f,-1.21f,.57f,.16f,.57f,Ink.Mist);
                k.Box(1.21f,9.33f,-1.21f,.6f,.32f,.6f,Ink.Flint);
                for(int j=0;j<13;j++){
                    Vector3 Ray(float t)=>new(Cos(t*PI/13),Sin(t*PI/13),0);
                    var a=Ray(j+.021f);var b=Ray(j+.979f);
                    var p=U*10.18f-Z*1.43f;
                    k.Stone(p+b*.889f,p+b*1.23f,p+a*1.23f,p+a*.889f,Z*.4f,j==6?Ink.Mist:Ink.Ash);
                }
                k.Beam(new Vector3(1.57f,12.24f,-1.57f),U*19.62f,.074f,Ink.Brass);
            }
            k.azimuth=Quaternion.identity;
            k.Turn(U*9.57f,Ink.Bronze,32,
                .24f,.4f,0,.64f,0,.74f,.08f,.745f,.21f,.59f,.39f,.49f,
                .77f,.414f,.91f,.37f,1.03f,.25f,1.09f,.08f);
            k.Turn(U*9.57f,Ink.Brass,32,.078f,.74f,.125f,.705f);
            k.Turn(U*9.57f,Ink.Brass,32,.71f,.44f,.76f,.43f);
            k.Box(0,10.88f,0,.15f,1.25f,.15f,Ink.Bronze);
            k.Turn(U*9.32f,Ink.Coal,16,0,.012f,.11f,.124f,.26f,.067f,.77f,.054f);
            k.Box(0,11.43f,0,3.62f,.24f,3.62f,Ink.Pine);
            k.Spire(11.53f,.74f,2.02f,1.48f,Ink.Ocean,.35f);
            for(int j=0;j<34;j++){
                float t=j/34f;
                k.Spire(12.27f+7.4f*t,.229f,1.536f-1.45f*t,1.45f-1.45f*t,j%3==1?Ink.Ocean:Ink.Blue,.073f);
            }
            k.Turn(U*19.58f,Ink.Brass,20,0,.18f,.14f,.09f,.34f,.246f,.47f,.224f,.64f,.061f,1.86f,.018f);
            for(int j=0;j<18;j++){
                Vector3 Cloth(int n,float sign)=>new(n*.107f,20.78f+.29f*sign-.18f*Sin(n*.203f),.19f*Sin(n*.51f));
                k.Face(Cloth(j,-1),Cloth(j,1),Cloth(j+1,1),Cloth(j+1,-1),Ink.Velvet);
                k.Face(Cloth(j,-1),Cloth(j+1,-1),Cloth(j+1,1),Cloth(j,1),Ink.Velvet);
            }
            k.Solid(U*4,new Vector3(3.95f,10,3.95f));
            k.Finish();
        }

        public static void Shrine(Vector3 baseCenter,float yaw)
        {
            var k=new Kit("Arch of the rising tide",baseCenter,yaw);
            // The basin is part of the arch mesh. The changing beacon glass
            // sits in the central socket at 1.14 m and remains a separate actor.
            var origin=Vector3.zero;
            k.RoundSolid(.48f,1.16f);
            k.Turn(origin,Ink.Flint,24,-.44f,.63f,.084f,.63f,.111f,.602f,.119f,.52f,
                .132f,.52f,.138f,.553f,.185f,.553f,.228f,.496f,.236f,.398f);
            k.Turn(origin,Ink.Ash,32,.225f,.407f,.252f,.436f,.282f,.427f,.299f,.368f,
                .342f,.344f,.382f,.314f,.462f,.272f,.612f,.251f,.717f,.263f,.783f,.304f,
                .824f,.34f,.843f,.398f,.88f,.427f,.924f,.43f,.95f,.409f);
            k.Turn(origin,Ink.Bronze,48,.927f,.416f,.943f,.466f,.971f,.486f,
                .994f,.49f,1.04f,.452f,1.072f,.466f,1.095f,.479f,1.103f,.446f,
                1.048f,.38f,1.014f,.298f,1.006f,.17f,1.058f,.124f,1.105f,.106f);
            k.Turn(origin,Ink.Brass,48,1.09f,.104f,1.117f,.144f,1.14f,.144f,
                1.162f,.08f,1.145f,.004f);
            k.Turn(origin,Ink.Brass,48,.965f,.485f,.98f,.497f,.993f,.49f);
            k.Turn(origin,Ink.Bronze,32,.325f,.359f,.337f,.372f,.373f,.364f,.389f,.309f);
            k.Turn(origin,Ink.Brass,32,.345f,.373f,.357f,.37f);
            // Twisted ribs clasp the neck. Six curled finials frame the glass,
            // with an open front and back so its light is visible from the road.
            for(int n=0;n<12;n++){
                k.azimuth=Quaternion.Euler(0,30*n,0);
                Vector3 Rib(float t){
                    float r=.35f-.091f*Sin(PI*t);
                    return Quaternion.Euler(0,46*t,0)*X*r+U*(.37f+t*.456f);
                }
                for(int j=0;j<16;j++)
                    k.Beam(Rib(j/16f),Rib((j+1)/16f),.023f,n%2==0?Ink.Bronze:Ink.Brass);
                k.Turn(X*.458f+U*1.026f,Ink.Brass,10,-.024f,.012f,0,.029f,.024f,.008f);
                if(n%2!=0) continue;
                Vector3 Curl(float t){
                    float angle=-PI*.5f+t*PI*2.25f;
                    float radius=.159f-.133f*t;
                    return X*(.322f+Cos(angle)*radius)+U*(1.195f+Sin(angle)*radius);
                }
                for(int j=0;j<36;j++)
                    k.Beam(Curl(j/36f),Curl((j+1)/36f),.038f-.00066f*j,Ink.Bronze);
                k.Turn(Curl(1),Ink.Brass,12,-.032f,.008f,-.016f,.028f,.014f,.032f,.035f,.006f);
            }
            k.azimuth=Quaternion.identity;
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*3.52f;
                k.Box(x,-.3f,0,1.98f,2,2.54f,Ink.Flint);
                k.Box(x,.17f,0,2.075f,.185f,2.63f,Ink.Ash);
                k.Box(x,.314f,0,2.021f,.076f,2.59f,Ink.Bronze);
                k.Box(x,.77f,0,1.86f,.3f,2.35f,Ink.Ash);
                for(int j=0;j<9;j++){
                    float wear=.027f*Sin(18*j+s);
                    k.Box(x,1.067f+j*.332f,0,1.53f+wear,.326f,1.8f+wear,Ink.Flint);
                }
                k.Box(x,3.9f,0,1.98f,.32f,2.29f,Ink.Ash);
                k.Box(x,4.13f,0,1.81f,.19f,2.06f,Ink.Bronze);
                k.Solid(X*x+U*1.66f,new Vector3(1.96f,5.34f,2.38f));
                for(int a=-1;a<=1;a+=2)
                {
                    k.azimuth=Quaternion.Euler(0,a<0?180:0,0);
                    k.Box(x,2.36f,-.954f,.91f,2.91f,.16f,Ink.Coal);
                    for(int edge=-1;edge<=1;edge+=2)
                        k.Box(x+edge*.421f,2.36f,-1.046f,.036f,2.81f,.046f,Ink.Bronze);
                    k.Box(x,2.36f,-1.049f,.044f,2.78f,.038f,Ink.Brass);
                    k.Diamond(x,2.49f,-1.105f,.4f,.99f,Ink.Brass);
                    k.Diamond(x,2.49f,-1.14f,.29f,.78f,Ink.Coal);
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
            var foot=U*1.48f-Z*.67f;
            k.Turn(foot,Ink.Window,40,.07f,.137f,.14f,.161f,.21f,.17f,.36f,.17f,.446f,.159f,.54f,.14f);
            k.Turn(foot,Ink.Bronze,24,-.04f,.018f,0,.15f,.054f,.19f,.08f,.19f,.115f,.137f);
            k.Turn(foot,Ink.Coal,24,.48f,.155f,.54f,.19f,.55f,.238f,.58f,.245f,.67f,.11f,.704f,.105f,.75f,.028f);
            k.Turn(foot,Ink.Brass,24,.555f,.246f,.572f,.246f);
            k.Turn(foot,Ink.Brass,24,.052f,.191f,.067f,.194f,.078f,.191f);
            k.Turn(foot,Ink.Coal,24,-.069f,.006f,-.042f,.042f,-.024f,.067f,0,.055f);
            for(int j=0;j<6;j++){
                var d=Quaternion.Euler(0,60*j,0)*X;
                k.Beam(foot+U*.057f+d*.174f,foot+U*.53f+d*.178f,.021f,Ink.Coal);
            }
            k.Turn(U*2.58f,Ink.Bronze,12,0,.147f,.06f,.147f,.15f,.061f,.23f,.019f);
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
