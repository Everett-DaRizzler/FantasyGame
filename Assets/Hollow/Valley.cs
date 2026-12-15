using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Geometry is generated once, from a local seed. The same height function drives
    // placement, rain impacts and ground contact for the AI.
    public sealed class Valley
    {
        readonly System.Random seed = new(831);
        readonly List<Vector3> pos = new();
        readonly List<Color32> colors = new();
        readonly List<int> tris = new();
        readonly Material stone = new(Resources.Load<Shader>("Fell"));
        readonly Transform land = new GameObject("Embermere • West shore").transform;
        float Rand(float a,float b)=>Lerp(a,b,(float)seed.NextDouble());
        static float Smooth(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        static float N(float x,float z)=>PerlinNoise(x+336.7f,z+233.1f);
        static Color C(int c)=>new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255);
        public static Vector3 At(float x,float z)=>new(x,Height(x,z),z);
        public static float Road(float z)=> -6-10*Smooth(-30,-4,z)+3*Smooth(5,26,z)+22*Smooth(26,54,z);
        static float Lake(float x,float z)=>Sqrt(Pow((x-13)/20,2)+Pow((z-21)/24,2));
        public static float Height(float x,float z)
        {
            float dist=Lake(x,z);
            float rise=Smooth(0,-36,z)*10+Smooth(38,62,z)*5;
            float bank=Max(0,Max(Abs(x-4)-36,Abs(z-14)-54));
            float h=1.36f+rise+bank*(.28f+N(x*.046f,z*.05f)*.84f);
            float town=Smooth(10,18,Vector2.Distance(new Vector2(x,z),new Vector2(-19,2)));
            h+=town*(N(x*.084f,z*.084f)-.42f)*1.05f;
            h+=Smooth(4,18,Abs(x-Road(z)))*town*(N(x*.048f,z*.048f)*3);
            float shore=dist+(N(x*.16f,z*.16f)-.5f)*.084f;
            return Lerp(-2.5f,h,Smooth(.78f,1.16f,shore));
        }

        int Vertex(Vector3 p,Color c,float a=.65f){
            int i=pos.Count;pos.Add(p);c.a=a;colors.Add(c);return i;
        }
        void Tri(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
        void Face(Vector3 a,Vector3 b,Vector3 c,Color color,float alpha=.65f){
            int i=Vertex(a,color,alpha);Vertex(b,color,alpha);Vertex(c,color,alpha);Tri(i,i+1,i+2);
        }
        void Flush(string name,bool collider=false,bool shades=true)
        {
            if(pos.Count==0)return;
            Mesh mesh=new(){name=name,indexFormat=IndexFormat.UInt32};
            mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetTriangles(tris,0);
            mesh.RecalculateNormals();
            var go=new GameObject(name); go.transform.SetParent(land,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=stone;
            if(!shades)mr.shadowCastingMode=ShadowCastingMode.Off;
            if(collider)go.AddComponent<MeshCollider>().sharedMesh=mesh;
            pos.Clear();tris.Clear();colors.Clear();
        }
        void Ground()
        {
            const int width=241,depth=301;
            for(int j=0;j<depth;j++)
            for(int i=0;i<width;i++){
                float x=i*.5f-60,z=j*.5f-60;
                var p=At(x,z);
                float noise=N(x*.26f,z*.26f);
                float d=Abs(x-Road(z))+.48f*(noise-.5f);
                Color grass=Color.Lerp(C(0x587943),C(0xbccb65),N(x*.068f,z*.068f));
                grass=Color.Lerp(grass,C(0x52604a),Smooth(8,26,p.y));
                Color soil=Color.Lerp(C(0x896440),C(0xdeb97b),noise);
                float road=(1-Smooth(1.08f,1.85f,d))*(1-Smooth(53,57,z));
                Color ground=Color.Lerp(grass,soil,road);
                ground=Color.Lerp(C(0xb4a990),ground,Smooth(.35f,1.3f,p.y));
                int v=Vertex(p,ground*Rand(.94f,1.04f),1);
                if(i>0&&j>0){Tri(v-width-1,v-1,v);Tri(v-width-1,v,v-width);}
            }
            Flush("Meadows and old post road",true);
            var water=GameObject.CreatePrimitive(PrimitiveType.Quad);
            water.name="Lake Embermere";water.transform.SetParent(land);
            water.transform.SetPositionAndRotation(new Vector3(13,0,21),Quaternion.Euler(90,0,0));
            water.transform.localScale=new Vector3(46,54,1);
            water.GetComponent<Collider>().enabled=false;
            var mr=water.GetComponent<MeshRenderer>();
            mr.sharedMaterial=new Material(Resources.Load<Shader>("Mere"));
            mr.shadowCastingMode=ShadowCastingMode.Off;
        }
        // Irregular rock spires. The vertex tint follows height, with snow lines
        // broken along exposed, steep ridges.
        void Peak(Vector3 p,float radius,float height,bool distant)
        {
            const int count=27;
            var ring=new Vector3[count];var rib=new float[count];
            float lean=Rand(-.42f,.42f)*radius;
            for(int i=0;i<count;i++)rib[i]=Rand(.56f,1.2f);
            for(int k=0;k<=10;k++){
                float t=k*.1f;var next=new Vector3[count];
                for(int i=0;i<count;i++){
                    float theta=i*2*PI/count;
                    float r=radius*rib[i]*Pow(1-t,.72f)*Rand(.86f,1.09f);
                    next[i]=p+new Vector3(r*Sin(theta)+lean*t,height*(t+Rand(-.047f,.047f)*Sin(t*PI)),r*Cos(theta));
                }
                if(k>0)
                for(int i=0;i<count;i++){
                    int n=(i+1)%count;
                    Color c=Color.Lerp(C(0x39574e),C(0x6a7985),Smooth(.05f,.58f,t));
                    if(distant)c=Color.Lerp(c,C(0x8491a8),.44f);
                    if(height>48)c=Color.Lerp(c,C(0xe0edf1),Smooth(.69f,.94f,t+Rand(-.15f,.1f)));
                    Face(ring[i],ring[n],next[i],c*Rand(.85f,1.17f));
                    if(k<10)Face(next[i],ring[n],next[n],c*Rand(.88f,1.13f));
                }
                ring=next;
            }
        }

        void Frustum(Vector3 p,float h,float width,float tip,int sides,Color c,float wobble=.12f)
        {
            float start=Rand(-3,3);
            int first=pos.Count;
            for(int i=0;i<sides;i++){
                float a=start+2*PI*i/sides;
                var dir=new Vector3(Sin(a),0,Cos(a));
                Vertex(p+dir*width*Rand(1-wobble,1+wobble)+Vector3.up*Rand(-.07f,.07f)*h,c*.8f);
                Vertex(p+dir*tip*Rand(.84f,1.15f)+Vector3.up*h,c*1.14f);
            }
            for(int i=0;i<sides;i++){
                int v=first+2*i,n=first+2*((i+1)%sides);
                Tri(v,n,v+1);if(tip>0){Tri(n,n+1,v+1);Tri(first+1,v+1,n+1);}
            }
        }
        void Pine(Vector3 p,float size,bool far)
        {
            Frustum(p-Vector3.up*.24f,size*.75f,.035f*size,.014f*size,6,C(0x583d30));
            Color green=Color.Lerp(C(0x14433e),C(0x548548),Rand(0,1));
            int layers=far?3:5;
            for(int i=0;i<layers;i++){
                float t=i/(float)layers;
                Frustum(p+Vector3.up*(.22f+.57f*t)*size,(.44f-.11f*t)*size,
                  size*(.23f-.137f*t),0,far?6:10,green*(.83f+.4f*t),.25f);
            }
            if(!far){
                var trunk=new GameObject("Fir");trunk.transform.SetParent(land);
                trunk.transform.position=p;var col=trunk.AddComponent<CapsuleCollider>();
                col.center=Vector3.up*size*.31f;col.height=size*.68f;col.radius=.035f*size;
            }
        }
        void Birch(Vector3 p,float size){
            Frustum(p-Vector3.up*.2f,size*.79f,.19f,.08f,7,C(0xa98961));
            Color light=Rand(0,1)>.4f?C(0xe69932):C(0xdfbd37);
            for(int j=0;j<9;j++){
                var q=p+new Vector3(Rand(-.24f,.24f),Rand(.48f,.86f),Rand(-.19f,.19f))*size;
                Frustum(q,size*.21f,size*.17f,size*.092f,7,light*Rand(.75f,1.07f),.2f);
                Frustum(q-Vector3.up*.14f*size,size*.14f,size*.061f,size*.17f,7,light*.8f);
            }
        }
        static bool Clear(float x,float z){
            if(Abs(x-Road(z))<3.6f || (x>-34&&x<-5&&z>-11&&z<16))return false;
            if((At(x,z)-At(-13,28)).sqrMagnitude<90||(At(x,z)-At(9,54)).sqrMagnitude<80)return false;
            return true;
        }
        void Wilds(){
            for(int i=0;i<38;i++){
                float a=i*PI*2/42, r=i%2==0?Rand(128,170):Rand(78,102);
                Peak(new Vector3(Cos(a)*r,-15,Sin(a)*r+14),Rand(34,65),r>120?Rand(51,86):Rand(22,46),r>120);
            }
            Flush("Crown of snow",false,false);
            for(int i=0;i<2200;i++){
                float x=Rand(-55,57),z=Rand(-52,82);
                if(!Clear(x,z)||Lake(x,z)<1.11f)continue;
                var p=At(x,z);
                bool near=Abs(x)<34&&z>-35&&z<65;
                if(near&&Rand(0,1)>.16f)continue;
                if(near&&z<-9&&x>-10&&x<8)continue;
                if(N(x*.08f,z*.08f)<.37f)continue;
                float size=Rand(3.5f,10);
                if(near&&Rand(0,1)<.18f)Birch(p,size*.72f);
                else Pine(p,size,!near);
                if(pos.Count>45000)Flush("Mountain firs");
            }
            Birch(At(-20,-9),6);Birch(At(-7,6),5);Pine(At(-12,-23),8,false);
            Pine(At(3,-19),7,false);Birch(At(-19,20),7);
            Flush("Amber woodland");
            for(int i=0;i<1000;i++){
                float x=Rand(-39,41),z=Rand(-36,63),d=Abs(x-Road(z));
                if(d<1.7f||Lake(x,z)<.93f)continue;
                float s=Clear(x,z)?Pow(Rand(0,1),4)*1.35f+.1f:Rand(.04f,.21f);
                var p=At(x,z);
                Frustum(p-Vector3.up*(s*.32f),s*Rand(.66f,1.23f),s,s*.57f,6,Color.Lerp(C(0x54615d),C(0xa6a191),Rand(0,1)),.38f);
            }
            Flush("Glacial scree");
            for(int i=0;i<21000;i++){
                float z=Rand(-35,62),x=Road(z)+Rand(-16,16);
                var p=At(x,z);
                if(p.y<.42f||Abs(x-Road(z))<1.48f||N(x*.42f,z*.42f)<.33f)continue;
                float h=Rand(.085f,.4f);
                Color c=Color.Lerp(C(0x617933),C(0xc9cd55),Rand(0,1));
                for(int j=0;j<4;j++){
                    Vector3 a=p+new Vector3(Rand(-.18f,.18f),-.06f,Rand(-.18f,.18f));
                    Vector3 b=a+new Vector3(.055f,0,Rand(-.06f,.06f));
                    Vector3 tip=a+new Vector3(Rand(-.16f,.16f),h*Rand(.65f,1.2f),Rand(-.09f,.09f));
                    int v=Vertex(a,c*.63f);Vertex(b,c*.64f);Vertex(tip,c*1.17f,0);Tri(v,v+2,v+1);
                }
                if(i%7==0)Frustum(p+Vector3.up*h*.7f,.085f,.026f,.085f,5,i%3==0?C(0xa294ea):i%3==1?C(0xffbe36):C(0xfff1c1));
                if(pos.Count>46000)Flush("Wildflowers",false,false);
            }
            Flush("Heather",false,false);
        }

        public void Build()
        {
            Ground();Wilds();
            Hamlet.House(At(-22,-4),-75,0); Hamlet.House(At(-23,5),-105,1);
            Hamlet.House(At(-9,1),67,2); Hamlet.House(At(-27,13),-125,3);
            Hamlet.House(At(-30,-1),-33,1); Hamlet.House(At(-29,7),-20,0);
            Hamlet.Tower(At(-10,11),24);
            Hamlet.Tower(At(37,35),-25);
            Hamlet.Shrine(At(9,54),33);
            for(int i=0;i<9;i++){
                float z=-25+9*i;
                Hamlet.Lantern(At(Road(z)+(i%2==0?2.3f:-2.3f),z));
            }
            for(int i=0;i<9;i++){
                float z=-24+i*2.3f;
                if(i==4||i==5)continue;
                Hamlet.Fence(At(Road(z)-2.4f,z),At(Road(z+2.3f)-2.4f,z+2.3f));
            }
            for(int i=0;i<7;i++){
                float z=3+i*2;
                Hamlet.Fence(At(-19,z),At(-19,z+2));
            }
        }
    }
}

