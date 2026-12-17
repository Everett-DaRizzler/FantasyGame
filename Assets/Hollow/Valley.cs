using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Metres, +Z north. The same triangles serve physics, the renderer and queries.
    public sealed class Valley
    {
        const int Pitch=3, Width=1251, Depth=1501, Detail=401;
        const int West=-1350, South=-1800;
        static float[] field, centre;
        static float S(float a,float b,float x) { float t=Clamp01((x-a)/(b-a)); return t*t*(3-2*t); }
        static float N(float x,float z,float f)=>PerlinNoise(77.45f+x*f,121.83f+z*f);
        static float R(float x,float z,float f)=>1-Abs(N(x,z,f)*2-1);
        static float Radius(float x,float z,float u,float v)=>Sqrt((x-u)*(x-u)+(z-v)*(z-v));
        public static Vector3 At(float x,float z)=>new(x,Height(x,z),z);
        public const float HuntZ=460, BeaconZ=1430;
        public const float MillZ=-1110, NorthZ=1560;
        // Bank contours sampled in 100 m bands, joined by a smooth cubic.
        static readonly float[] left={420,224,91,64,16,-28,0,0,18,-46,-12,-77,-60,16,3,70,178,170,201,310,400,555};
        static readonly float[] right={540,802,909,1012,1140,1170,1230,1192,1100,1045,1170,1236,1194,1130,1164,1094,1061,1010,947,960,840,679};
        static float Bank(float[] knots,float z){
            float t=Clamp((z+600)*.01f,0,20.9999f);
            int i=(int)t; t-=i;
            float a=knots[Max(0,i-1)],b=knots[i],c=knots[i+1],d=knots[Min(i+2,21)];
            return b+.5f*t*(c-a+t*(2*a-5*b+4*c-d+t*(3*(b-c)+d-a)));
        }
        public static float Channel(float z) => z>0?615+30*Sin((z-1500)*.016f):480+88*Sin((z+600)*.011f)+52*Sin((z+600)*.021f);
        public static float Road(float z){
            float town=-16-10*S(-37,-127,z)+26*S(-120,-370,z)+10*Sin((z+127)*.023f)*S(-127,-228,z);
            float path=Bank(left,z)-101+27*Sin(z*.028f)+16*Sin(z*.009f);
            return Lerp(town,path,S(58,295,z));
        }
        public static float East(float z)=>Max(790, Bank(right,z)+99+32*Sin(.019f*z));
        public static float Branch(float x)=>Lerp(HuntZ+42*Sin(x*.016f)+S(-200,-650,x)*310,809.6f,S(-597,-640,x));
        public static float Ridge(float z)=>Channel(z)+130+32*Sin((z-NorthZ)*.019f);
        // Return to the original surveyed centre at both ends and across the bridge deck.
        public static float CrossingPath(float x,float z){
            if(z!=MillZ)return z;
            float u=x-Channel(z);
            float bend=S(43,91,u)*(1-S(130,East(z)-Channel(z),u));
            return z+bend*(19*Sin((u-37)*.029f)+4*Sin(u*.064f));
        }
        static float Junction(float x,float z,float crossing){
            float u=Clamp(x,Road(crossing),East(crossing));
            return Abs(z-CrossingPath(u,crossing))+Abs(x-u);
        }
        internal static float Trail(float x,float z){
            float dz=Max(0,Max(z-NorthZ,MillZ-z));
            float d=Min(Abs(x-Road(z)),Abs(x-East(z)))+dz;
            if(z>1450)d=Min(d,Junction(x,z,NorthZ));
            if(z< -1040)d=Min(d,Junction(x,z,MillZ));
            if(x< -100)d=Min(d,Abs(z-Branch(x))+Max(0,-708-x));
            if(z>=NorthZ)d=Min(d,Abs(x-(Ridge(z))));
            return d;
        }

        // A warped, ridged fractal gives the bare rock strata beyond the treeline.
        static float Relief(float x,float z){
            float u=x+111*N(x,z,.0017f)+14*N(z,x,.008f);
            float v=z+165*N(z,x,.0014f);
            float ribs=R(u,v,.00133f);
            return .23f+.48f*ribs*ribs+.18f*R(u+55,v,.0042f)+.062f*R(x,z,.009f)+.018f*R(u,v,.029f)+.006f*R(x,z,.069f);
        }
        static float Sculpt(float x,float z){
            float town=1-S(58,95,Abs(z));
            float road=Road(z),dist=Trail(x,z);
            float wild=S(5,65,dist);
            float n=N(x,z,.008f),grain=N(z,x,.039f);
            float margin=Max(Lerp(Bank(left,z),0,town)-x,x-Bank(right,z));
            margin=Max(margin,Max(z-1500,-600-z)*1.7f);
            float eddy=(n-.5f)*52+(grain-.5f)*11+(N(x,z,.15f)-.5f)*2;
            float bank=margin+eddy*(1-town*(1-S(0,50,Abs(x))))*S(35,71,dist);
            if(z< -540||(z>1430&&z<1670)){
                float river=Abs(x-Channel(z))-(z>0?10:18+6*Sin(z*.016f));
                bank=Min(bank,river+S(1590,1670,z)*100);
            }
            float isle=73-Radius(x,z,846,856)+eddy*.68f;
            bank=Max(bank,isle);
            float shore=S(-7,16,bank);
            float h=3.8f+S(-26,-185,z)*34+S(145,675,z)*21+S(860,1460,z)*42;
            h+=S(3,92,margin)*(5*Sin(z*.017f)+7*Sin(x*.012f)+6*(n-.45f));
            h+=wild*(26*(n-.43f)+6*(grain-.45f)+1.45f*(N(x,z,.12f)-.46f));
            float north=S(1550,2620,z);
            float rim=Max(S(345,1570,-x),S(1410,2320,x));
            float wall=Max(Max(north,rim),S(-1120,-2240,z)*.54f);
            if(wall>0){
                float high=wall*(669+280*north)*Relief(x,z);
                float track=S(9,120,dist);
                h+=Lerp(wall*(118+294*north),high,track);
            }
            h=Max(1.8f+.85f*grain,h);
            if(isle>0)h=3+isle*.24f+7*n;
            float water=Min(0,bank)*.35f;
            float y=Lerp(Max(-24,water-1),h,shore*S(-9,Min(56,h*1.8f),bank));
            // Broad, continuous grade across the pass, from the lake to the snowline.
            if(z>1500){
                float ridge=Channel(z)+130+32*Sin((z-NorthZ)*.019f);
                float ledge=54+Clamp(z-1560,0,1090)*.56f;
                float blend=(1-S(14,268,Abs(x-ridge)))*S(1500,1570,z)*(1-S(2650,3050,z))*S(29,91,x-Channel(z));
                y=Lerp(y,ledge,blend);
            }
            // Quay and market grade, then an open view from the pass.
            if(Abs(z)<165 && x>-175 && x<28){
                float apron=town*S(-132,-67,x);
                float upland=S(-24,-70,x);
                float street=1.12f+Max(0,-x-24)*.083f+upland*(1.37f+.9f*Sin(z*.093f)+1.4f*(grain-.48f));
                y=Lerp(y,Lerp(-4,street,S(1.6f,-1.5f,x)),apron);
                if(z< -55 && x< -6) {
                    float hill=1.12f+S(-56,-200,z)*36+Max(0,-x-24)*.082f;
                    y=Lerp(y,hill,S(-55,-75,z)*S(-165,-128,z)*S(-126,-76,x)*S(-6,-18,x));
                }
            }
            // Level encounter sites without changing the surrounding lake bed.
            float camp=Radius(x,z,Road(HuntZ),HuntZ);
            float arch=Radius(x,z,Road(BeaconZ),BeaconZ);
            y=Lerp(y,24.8f,1-S(16,52,camp));
            y=Lerp(y,63f,1-S(14,60,arch));
            // Hushwood cut. A stone arch carries the branch path over the stream.
            float gorge=Abs(x+666);
            float mouth=1-S(23,68,Abs(z-Branch(-666)));
            y=Lerp(y,31+9*S(1,9,gorge),mouth*(1-S(12,55,gorge)));
            if(Abs(z-NorthZ)<160||Abs(z-MillZ)<100){
                float dz=Abs(z-(z>0?NorthZ:MillZ));
                float cx=Channel(z>0?NorthZ:MillZ);
                float dx=Abs(x-cx);
                float span=z>0?22:40;
                float bridgeLand=Lerp(-3,1.65f,S(span-9,span-1,dx));
                if(z<0&&x<cx-40)bridgeLand+=S(42,66,dx)*1.4f;
                y=Lerp(y,bridgeLand,(1-S(span+4,span+(z>0?170:114),dx))*(1-S(8,z>0?155:85,dz)));
            }
            if(z< -53&&z> -135&&x>-15&&x<4){
                float sand=(1-S(-12,2,x+3*Sin(z*.25f)))*S(-135,-97,z)*(1-S(-72,-53,z));
                y=Lerp(y,1.0f+grain*.9f,sand);
            }
            if(z> -660&&z< -65 && x < -1){
                float path=1.12f+S(-56,-200,z)*36+Max(0,-x-24)*.055f;
                y=Lerp(y,path,(1-S(6,30,Abs(x-road)))*S(-660,-260,z));
            }
            return Ward.Grade(x,z,Headwaters.Bed(x,z,y));
        }
        static float Sample(float[] grid,int width,int depth,float x,float z){
            x=Clamp(x,0,width-1);z=Clamp(z,0,depth-1);
            int a=Min((int)x,width-2),b=Min((int)z,depth-2);
            int i=a+b*width;x-=a;z-=b;
            if(x>z)return grid[i]*(1-x)+grid[i+1]*(x-z)+grid[i+width+1]*z;
            return grid[i]*(1-z)+grid[i+width]*(z-x)+grid[i+width+1]*x;
        }
        public static float Height(float x,float z){
            if(field==null)return Sculpt(x,z);
            if(centre!=null && Abs(x)<150 && Abs(z)<150)
                return Sample(centre,Detail,Detail,(x+150)/.75f,(z+150)/.75f);
            return Sample(field,Width,Depth,(x-West)/Pitch,(z-South)/Pitch);
        }
        static bool Town(float x,float z)=>x>=-82 && x<35 && Abs(z)<66;
        public static bool Open(float x,float z){
            if(z>1588 && z<2140 && Abs(x-Channel(z))<Headwaters.Breadth(z)+3)return false;
            if(Abs(z-Branch(-666))<25 && Abs(x+666)<10)return false;
            if(Town(x,z)||Trail(x,z)<2.65f||Height(x,z)<.33f)return false;
            if(Abs(z-HuntZ)<9 && Abs(x-Road(HuntZ))<9)return false;
            if(Abs(z-BeaconZ)<7 && Abs(x-Road(BeaconZ))<6)return false;
            return true;
        }
        public static float Density(float x,float z){
            if(!Open(x,z)||Trail(x,z)<5)return 0;
            float h=Height(x,z);
            if(h>410 || h<1)return 0;
            if(z> -174&&z<92&&x>-42&&x<44)return 0;
            if(x< -60&&x> -260&&Abs(z)<140)return .54f;
            if(Abs(z-MillZ)<36&&x>Channel(MillZ)-105&&x<Channel(MillZ)+48)return 0;
            float forest=Max(S(64,320,z),Max(S(-64,-350,x),S(620,930,x)));
            if(z< -545)forest*=S(-1450,-545,z);
            if(Abs(z-MillZ)<225 && x>Channel(z)+36)forest=Max(forest,.78f);
            float v=Max(.08f,forest)*S(.22f,.58f,N(x,z,.009f))*(1-S(255,410,h));
            return v;
        }
        readonly Transform group=new GameObject("Embermere • Great Lake").transform;
        Material ground;
        void Tile(int x0,int z0,int steps,float pitch,bool collision){
            int n=steps+1,count=n*n;
            var v=new Vector3[count];var t=new int[steps*steps*6];var c=new Color32[count];
            int k=0;
            for(int j=0;j<n;j++) for(int i=0;i<n;i++){
                float x=x0+i*pitch,z=z0+j*pitch;
                int p=j*n+i;
                bool beyond=x<West||x>2400||z<South||z>2700;
                float y=beyond?Sculpt(x,z):Height(x,z);
                v[p]=new Vector3(i*pitch,y,j*pitch);
                float d=Trail(x,z);
                float edge=N(x,z,.07f)*12;
                float street=(1-S(42+edge,58+edge,Abs(z)))*S(-70+edge,-55+edge,x)*(1-S(-1,1,x));
                street*=1-S(-27,-37,x)*S(.54f,.86f,N(x,z,.088f));
                // Worn, meandering verges break up both the old paving and the village boundary.
                float loose=N(x,z,.044f);
                float sideRoad=Min(Abs(z-2.1f),Min(Abs(z+27+3*Sin(x*.12f)),Abs(z-32)));
                float lane=Min(sideRoad,Min(Abs(x+30),Abs(x+44+2*Sin(z*.17f))));
                float yard=Max(1-S(.4f,4.1f,lane),S(-43,-10,x));
                // The outlying yards are broken by islands of grassy soil and wheel-worn lanes.
                yard=Lerp(yard,yard*(.33f+.67f*Max(1-S(1,7,lane),S(.21f,.64f,loose))),S(11,21,Abs(z))*S(-2,-6,x));
                street*=Max(1-S(1,5,d),Clamp01(yard*(.5f+loose*.94f)+.09f));
                if(x> -19&&x<3&&z>38&&z<110){
                    float quay=S(-19,-10,x)*S(38,48,z)*(1-S(90,107,z))*(1-S(-2,1,x));
                    street=Max(street,quay*(.66f+.33f*loose));
                }
                float road=(1-S(.35f,2.2f+loose*1.83f,d))*S(0,1,y);
                float woods=S(40,280,z)*S(900,140,x)*(1-S(185,400,y));
                float ao=1;
                if(!beyond && y>0){
                    float rise=Height(x+9,z)+Height(x-9,z)+Height(x,z+9)+Height(x,z-9)-y*4;
                    ao-=.34f*S(.11f,9,rise);
                }
                c[p]=new Color(road,street,woods,ao);
                if(i==0||j==0)continue;
                t[k++]=p-n-1;t[k++]=p-1;t[k++]=p;
                t[k++]=p-n-1;t[k++]=p;t[k++]=p-n;
            }
            var mesh=new Mesh{name="Valley bed"};
            mesh.vertices=v;mesh.colors32=c;mesh.triangles=t;mesh.RecalculateNormals();
            // Both sides of a terrain seam use identical world-space derivatives,
            // even where the finely sampled harbour meets the regional tiles.
            var normals=mesh.normals;
            void Rim(int index){
                float x=x0+v[index].x,z=z0+v[index].z;
                if(x<=West||x>=2400||z<=South||z>=2700)return;
                const float s=.75f;
                normals[index]=new Vector3(Height(x-s,z)-Height(x+s,z),2*s,Height(x,z-s)-Height(x,z+s)).normalized;
            }
            for(int r=0;r<n;r++){Rim(r);Rim(r+steps*n);Rim(r*n);Rim(r*n+steps);}
            mesh.normals=normals;
            var g=new GameObject("Slope "+x0+" "+z0);
            g.transform.SetParent(group);g.transform.position=new Vector3(x0,0,z0);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=ground;
            if(collision)g.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        void Terrain(){
            field=new float[Width*Depth];centre=null;
            System.Threading.Tasks.Parallel.For(0,Depth,z=>{
                for(int x=0;x<Width;x++)field[z*Width+x]=Sculpt(West+x*Pitch,South+z*Pitch);
            });
            var detail=new float[Detail*Detail];
            for(int j=0;j<Detail;j++)for(int i=0;i<Detail;i++){
                float x=i*.75f-150,z=j*.75f-150;
                detail[j*Detail+i]=Lerp(Sculpt(x,z),Height(x,z),S(141,150,Max(Abs(x),Abs(z))));
            }
            centre=detail;
            for(int z=South;z<2700;z+=150)for(int x=West;x<2400;x+=150){
                bool fine=x>=-150&&x<150&&z>=-150&&z<150;
                Tile(x,z,fine?200:50,fine?.75f:3,true);
            }
            // Continue the ridges outside the traversable rectangle.
            for(int z=-4800;z<5700;z+=750)for(int x=-4350;x<5400;x+=750){
                if(x>=West&&x<2400&&z>=South&&z<2700)continue;
                Tile(x,z,50,15,false);
            }
        }
        public void Build(){
            ground=Surface.Ground();
            Terrain();
            var lake=GameObject.CreatePrimitive(PrimitiveType.Quad);
            lake.name="Lake Embermere";lake.layer=4;lake.transform.SetParent(group);
            lake.transform.SetPositionAndRotation(new Vector3(520,0,400),Quaternion.Euler(90,0,0));
            lake.transform.localScale=new Vector3(4900,5300,1);
            lake.GetComponent<Collider>().enabled=false;
            var mr=lake.GetComponent<MeshRenderer>();
            mr.sharedMaterial=new Material(Resources.Load<Shader>("Mere"));
            mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Headwaters.Build();
            Settlements.Build();
            Harbour.Build();
        }
    }
}
