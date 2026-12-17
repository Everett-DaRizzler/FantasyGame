using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    public static partial class Hamlet
    {
        // One kit per dwelling. Local zero is the finished floor and -Z faces the quay.
        public static void House(Vector3 baseCenter,float yaw,int variant)
        {
            var k=new Kit("Hearth | house "+variant,baseCenter,yaw);
            int v=variant;
            float eave=3.66f+(v*7%11)*.093f;
            float rise=3.91f+(v*5%9)*.143f;
            Ink plaster=(v%5) switch {1=>Ink.Cream,2=>Ink.Ochre,4=>Ink.Rose,_=>Ink.Chalk};
            Ink paint=(v%4) switch {0=>Ink.Spruce,1=>Ink.Velvet,2=>Ink.Sage,_=>Ink.Oak};
            // The lintel and wall segments leave the entire threshold clear.
            k.Solid(-U*.34f,new Vector3(6.4f,.68f,6));
            for(int s=-1;s<=1;s+=2){
                k.Solid(new Vector3(s*3.08f,eave/2,0),new Vector3(.24f,eave,6));
                k.Solid(new Vector3(s*2.03f,eave/2,-2.88f),new Vector3(1.86f,eave,.24f));
            }
            k.Solid(new Vector3(0,eave/2,2.88f),new Vector3(5.92f,eave,.24f));
            k.Solid(new Vector3(0,(eave+2.55f)/2,-2.88f),new Vector3(2.2f,eave-2.55f,.24f));
            k.Solid(new Vector3(0,(eave+3.34f)/2,0),new Vector3(6.4f,eave-3.34f,6));
            k.Solid(U*(eave+rise*.28f),new Vector3(3.1f,rise*.56f,6));

            // The stone lip covers the cut ends of the warm floorboards at night.
            k.Box(0,-.50f,0,6.444f,.994f,6.044f,Ink.Flint);
            k.Interior=true;
            // Split the long boards at staggered joints, with a dark underfloor in the seams.
            for(int i=0;i<25;i++){
                float x=(i-12)*.256f,joint=1.85f*Sin(i*11+v);
                k.Box(x,-.042f,(joint-3)/2,.251f,.084f,joint+2.995f,Ink.Oak);
                k.Box(x,-.042f,(joint+3)/2,.251f,.084f,2.995f-joint,i%7==0?Ink.Pine:Ink.Oak);
            }
            k.Box(0,3.41f,0,6,.14f,5.6f,Ink.Oak);
            for(int i=-2;i<=2;i++){
                k.Box(0,3.22f,i*1.25f,6,.24f,.18f,Ink.Pine);
                for(int s=-1;s<=1;s+=2)
                    k.Beam(new Vector3(2.97f*s,2.63f,i*1.25f),new Vector3(2.45f*s,3.16f,i*1.25f),.13f,Ink.Oak);
            }
            k.Interior=false;
            for(int i=0;i<4;i++){
                k.azimuth=Quaternion.Euler(0,i*90,0);
                HalfTimber(k,i,eave,plaster,paint,v);
                if(i%2==0)Gable(k,eave,rise,plaster,paint,v,i==0);
            }
            k.azimuth=Quaternion.identity;
            Entry(k,paint);
            SweptRoof(k,eave,rise,v);
            k.Finish();
            Furnishings.Install(k.Root,variant);
        }

        static void HalfTimber(Kit k,int face,float eave,Ink plaster,Ink paint,int v)
        {
            bool end=face%2==0,front=face==0;
            float z=end?-3:-3.2f,half=end?3.2f:2.76f;
            float bay=front?2.10f:end?1.76f:1.42f;
            // Separate exterior and interior skins. Sills and reveals close every cut edge.
            void Panel(float l,float r,float low,float high){
                var a=new Vector3(l,low,z);
                var b=new Vector3(l,high,z);
                var c=new Vector3(r,high,z);
                var d=new Vector3(r,low,z);
                var depth=Z*.24f;
                k.Face(a,b,c,d,plaster);
                k.Interior=true;
                k.Face(a+depth,d+depth,c+depth,b+depth,Ink.Chalk);
                k.Interior=false;
                if(end){
                    k.Face(a,a+depth,b+depth,b,Ink.Oak);
                    k.Face(c,c+depth,d+depth,d,Ink.Oak);
                }
            }
            {
                float center=front?1.1f:0;
                Panel(-half,-bay-.52f,0,eave);
                Panel(-bay+.52f,-center,0,eave);
                Panel(center,bay-.52f,0,eave);
                Panel(bay+.52f,half,0,eave);
                if(front)Panel(-1.1f,1.1f,2.55f,eave);
                for(int s=-1;s<=1;s+=2){
                    var x=bay*s;
                    Panel(x-.52f,x+.52f,0,1.04f);
                    Panel(x-.52f,x+.52f,2.34f,eave);
                    Casement(k,x,z,paint,!front && (face==2 || v%3!=1),face==2);
                }
            }
            k.Box(0,eave-.1f,z-.028f,half*2,.21f,.22f,Ink.Pine);
            k.Box(0,3.395f,z-.038f,half*2,.16f,.235f,Ink.Oak);
            if(!front)k.Box(0,2.54f,z-.032f,half*2,.14f,.175f,Ink.Pine);
            for(int s=-1;s<=1;s+=2){
                float start=front?1.1f:0,w=half-start,x=s*(start+w/2);
                k.Box(x,.143f,z-.017f,w,.598f,.13f,Ink.Ash);
                k.Box(x,.49f,z-.047f,w,.121f,.18f,Ink.Oak);
                k.Interior=true;
                k.Box(x,.13f,z+.248f,w,.26f,.07f,Ink.Pine);
                k.Box(x,.78f,z+.26f,w,.09f,.075f,Ink.Oak);
                k.Interior=false;
                float post=s*(half-.124f);
                k.Box(post,eave*.5f,z-.05f,.24f,eave,.205f,Ink.Pine);
                k.Box(post,.231f,z-.066f,.304f,.758f,.263f,Ink.Flint);
                k.Box(post,.614f,z-.061f,.309f,.09f,.272f,Ink.Mist);
                k.Beam(new Vector3(post,2.51f,z-.042f),new Vector3(post-s*.87f,3.37f,z-.042f),.147f,Ink.Oak);
                if(!front){
                    k.Box(s*.49f,eave/2,z-.049f,.16f,eave,.147f,Ink.Pine);
                    if(face==2){
                        // Sheltered bays overlooking the docks, with a projecting sill
                        // carried on two short corbels and a sloped drip cap.
                        float cx=bay*s;
                        k.Box(cx,.855f,z-.156f,1.54f,.102f,.412f,Ink.Pine);
                        for(int j=-1;j<=1;j+=2){
                            var foot=new Vector3(cx+j*.473f,.543f,z-.039f);
                            k.Beam(foot,foot+U*.273f-Z*.247f,.096f,Ink.Oak);
                        }
                        if(v%3!=0){
                            k.Box(new Vector3(cx,2.567f,z-.184f),new Vector3(2.32f,.106f,.497f),
                                  v%3==1?Ink.Slate:Ink.Pine,Quaternion.Euler(-17,0,0));
                            k.Box(cx,2.491f,z-.411f,2.37f,.089f,.064f,Ink.Oak);
                        }
                    }
                }
                if(eave>4.15f)
                    k.Beam(new Vector3(1.75f*s,3.41f,z-.05f),new Vector3(1.1f*s,eave-.095f,z-.05f),.123f,Ink.Oak);
            }
        }

        static void Casement(Kit k,float x,float z,Ink paint,bool shutters,bool glazed)
        {
            // A glazed transom over two open, leaded lights.
            k.Box(x,glazed?1.69f:2.174f,z+.133f,1.03f,glazed?1.30f:.326f,.036f,Ink.Window);
            k.Box(x,1.69f,z+.118f,.064f,1.32f,.137f,Ink.Pine);
            for(int s=-1;s<=1;s+=2){
                k.Box(x+s*.54f,1.69f,z+.081f,.103f,1.46f,.376f,Ink.Oak);
                k.Box(x,1.69f+s*.679f,z+.06f,1.33f,.104f,.475f,Ink.Pine);
                k.Box(x,1.69f+s*.324f,z+.118f,1.05f,.043f,.129f,Ink.Oak);
                k.Box(x+s*.26f,1.69f,z+.13f,.022f,1.29f,.077f,Ink.Coal);
                if(!shutters)continue;
                float sx=x+s*.86f;
                for(int n=-1;n<=1;n++)
                    k.Box(sx+n*.149f,1.69f,z-.054f,.145f,1.22f,.076f,paint);
                for(int n=-1;n<=1;n+=2)
                    k.Box(sx,1.69f+n*.411f,z-.11f,.442f,.072f,.044f,Ink.Coal);
            }
            k.Box(x,.912f,z-.046f,1.22f,.09f,.26f,Ink.Oak);
        }

        static void Entry(Kit k,Ink paint)
        {
            k.Box(0,2.65f,-2.977f,2.94f,.20f,.46f,Ink.Pine);
            // A carved sign bed doubles as an interlaced frieze at the cottages.
            k.Box(0,3.015f,-3.091f,2.88f,.53f,.22f,paint);
            for(int i=-4;i<=4;i++){
                float x=i*.294f;
                k.Diamond(x,3.015f,-3.23f,.162f,.203f,Ink.Oak);
                k.Diamond(x,3.015f,-3.246f,.101f,.123f,Ink.Pine);
                k.Diamond(x,3.015f,-3.258f,.041f,.062f,Ink.Bronze);
            }
            for(int s=-1;s<=1;s+=2){
                float x=1.23f*s;
                k.Box(x,1.32f,-2.995f,.26f,2.64f,.48f,Ink.Pine);
                k.Box(x+s*.015f,.146f,-2.999f,.286f,.572f,.506f,Ink.Ash);
                k.Box(x,1.52f,-3.242f,.176f,2.11f,.023f,Ink.Oak);
                for(int i=0;i<8;i++){
                    k.Diamond(x,.584f+i*.237f,-3.261f,.076f,.108f,paint);
                    k.Diamond(x,.584f+i*.237f,-3.27f,.031f,.05f,Ink.Copper);
                }
                // Suspended octagonal lantern, tenoned into the jamb.
                var p=new Vector3(x+s*.067f,1.62f,-3.478f);
                k.Solid(new Vector3(x,1.32f,-3.11f),new Vector3(.26f,2.64f,.32f));
                k.Solid(p+U*.17f,new Vector3(.36f,.64f,.36f));
                k.Box(p.x,2.21f,-3.37f,.062f,.071f,.445f,Ink.Coal);
                k.Beam(p+U*.59f,p+U*.437f,.029f,Ink.Bronze);
                k.Turn(p,Ink.Bronze,8,-.087f,0,-.031f,.14f,.024f,.14f,.024f,.105f);
                k.Lamp=true;
                k.Turn(p,Ink.Window,8,.014f,.109f,.30f,.148f);
                k.Lamp=false;
                k.Turn(p,Ink.Bronze,8,.291f,.132f,.291f,.18f,.33f,.18f,.424f,.058f,.46f,0);
                for(int n=0;n<8;n++){
                    Vector3 ray=Quaternion.Euler(0,45*n,0)*X;
                    k.Beam(p+ray*.111f,p+U*.31f+ray*.154f,.017f,Ink.Coal);
                }
            }
        }

        // Sweep flattens towards the drip edge. Both the rafters and the infill
        // are cut from this profile so there is no daylight at the rake.
        static float Pitch(float x,float eave,float rise){
            float t=Abs(x)/3.2f;
            return eave+rise*(1-t)*(1-.39f*t);
        }
        static void Gable(Kit k,float eave,float rise,Ink plaster,Ink paint,int v,bool street)
        {
            float peak=eave+rise;
            Ink infill=v%3==0?Ink.Oak:plaster;
            for(int i=-12;i<12;i++){
                float l=i*3.2f/12,r=(i+1)*3.2f/12;
                float yl=Pitch(l,eave,rise),yr=Pitch(r,eave,rise);
                var a=new Vector3(l,eave-.01f,-3);
                var b=new Vector3(l,yl,-3);
                var c=new Vector3(r,yr,-3);
                var d=new Vector3(r,eave-.01f,-3);
                k.Face(a,b,c,d,infill);
                if(v%3==0 && i!=-12)k.Box(l,(yl+eave)/2,-3.018f,.029f,yl-eave,.04f,Ink.Pine);
            }
            // Framed gable, with splayed knees and stepped chevron carving.
            for(int s=-1;s<=1;s+=2){
                float y=Pitch(1,eave,rise);
                k.Box(s,(y+eave)*.5f,-3.046f,.145f,y-eave,.173f,Ink.Pine);
                k.Beam(new Vector3(s,eave,-3.045f),new Vector3(1.94f*s,Pitch(1.94f,eave,rise),-3.045f),.137f,Ink.Oak);
                for(int i=0;i<3;i++){
                    var top=new Vector3(0,peak-.32f-i*.337f,-3.067f);
                    k.Beam(top,top+new Vector3(s*(.49f+i*.193f),-.68f-i*.155f,0),.092f,i==1?paint:Ink.Oak);
                }
            }
            k.Box(0,eave+.071f,-3.083f,6.21f,.099f,.218f,paint);
            if(street?v%2==0:v%3==1){
                // Stepped archivolt and radial oak tracery in a recessed round light.
                Vector3 p=new(0,eave+1.12f,-3.161f);
                Vector3 Ray(int i)=>new Vector3(Cos(PI*i/16),Sin(PI*i/16),0);
                for(int i=0;i<32;i++){
                    var a=Ray(i);
                    var b=Ray(i+1);
                    k.Face(p,p+b*.76f,p+a*.76f,p+a*.76f,Ink.Window);
                    k.Stone(p+b*.71f-Z*.067f,p+b*.858f-Z*.067f,p+a*.858f-Z*.067f,p+a*.71f-Z*.067f,Z*.244f,Ink.Pine);
                    k.Beam(p+a*.789f-Z*.092f,p+b*.789f-Z*.092f,.044f,paint);
                    if(i%4==0){
                        var tip=p+a*.72f-Z*.039f;
                        var hub=p-Z*.039f;
                        k.Beam(hub,tip,.053f,Ink.Oak);
                        k.Beam(hub+Ray(i+2)*.346f,tip,.034f,Ink.Copper);
                        k.Beam(hub+Ray(i-2)*.346f,tip,.034f,Ink.Copper);
                    }
                }
                k.Diamond(0,p.y,-3.258f,.153f,.187f,Ink.Brass);
            }
            else {
                // Paired pointed lights with a raised hood mould.
                for(int s=-1;s<=1;s+=2){
                    float x=s*.378f;
                    var foot=new Vector3(x,eave+.235f,-3.126f);
                    k.Box(foot+U*.537f+Z*.052f,new Vector3(.674f,1.074f,.144f),Ink.Window);
                    k.Box(x,eave+.79f,-3.162f,.035f,1.13f,.052f,Ink.Pine);
                    var left=foot-X*.338f+U*1.074f;
                    var right=left+X*.676f;
                    var tip=foot+U*1.683f;
                    k.Stone(left,tip,right,right,Z*.14f,Ink.Window);
                    k.Beam(left,tip,.093f,Ink.Oak);
                    k.Beam(right,tip,.093f,Ink.Oak);
                    for(int i=0;i<3;i++)k.Box(x,foot.y+.36f*(i+1),-3.162f,.68f,.04f,.06f,Ink.Pine);
                }
                for(int i=-1;i<=1;i++)k.Box(i*.735f,eave+.758f,-3.121f,.098f,1.13f,.259f,Ink.Pine);
                k.Box(0,eave+.221f,-3.142f,1.86f,.12f,.332f,Ink.Oak);
            }
        }

        static void SweptRoof(Kit k,float eave,float rise,int v)
        {
            float peak=eave+rise;
            bool red=v%7==4;
            int rows=CeilToInt(rise*4.2f);
            for(int s=-1;s<=1;s+=2){
                Vector3 Point(float r){
                    float x=3.68f*r*(.79f+.21f*r);
                    return new Vector3(s*x,Pitch(x,eave,rise),0);
                }
                for(int i=0;i<rows;i++){
                    Vector3 a=Point(i/(float)rows),b=Point((i+1f)/rows);
                    var run=b-a;
                    var normal=Vector3.Cross(Z*s,run).normalized;
                    var center=(a+b)*.5f;
                    var rot=Quaternion.Euler(0,0,Atan2(run.y,Abs(run.x))*Rad2Deg*s);
                    k.Box(center,new Vector3(run.magnitude+.022f,.168f,6.78f),Ink.Pine,rot);
                    for(int g=-1;g<=1;g+=2){
                        var edge=center+Z*(g*3.388f)+U*.021f;
                        k.Box(edge,new Vector3(run.magnitude+.022f,.312f,.211f),Ink.Oak,rot);
                        k.Box(edge+Z*(g*.114f),new Vector3(run.magnitude+.011f,.066f,.031f),Ink.Copper,rot);
                    }
                    // Split slates. The lifted toe casts a thin shadow over the next course.
                    int count=22+i%2;
                    for(int j=0;j<count;j++){
                        float shift=(i%2)*.5f;
                        float l=Max(0,j-shift)*.3f-3.3f;
                        float r=Min(22,j+1-shift)*.3f-3.305f;
                        float seed=Sin((v*173+i*37+j*23)*1.5347f);
                        float lift=.093f+.008f*seed;
                        Vector3 start=a+normal*lift-run*.043f;
                        Vector3 end=b+normal*(lift+.049f)+run*(.072f+.047f*seed);
                        Vector3 left=start+Z*(s*l),right=start+Z*(s*r);
                        Vector3 toeL=end+Z*(s*l),toeR=end+Z*(s*r);
                        Ink tile=red?(seed<-.69f?Ink.Rust:seed>.78f?Ink.Ember:Ink.Tile):
                            (seed<-.65f?Ink.Ocean:seed>.78f?Ink.Grey:Ink.Slate);
                        k.Face(left,right,toeR,toeL,tile);
                        k.Face(toeL,toeR,toeR-normal*.081f,toeL-normal*.081f,Ink.Slate);
                    }
                }
                var tail=Point(1);
                k.Box(tail-U*.085f,new Vector3(.179f,.224f,6.99f),Ink.Pine);
                for(int i=-2;i<=2;i++){
                    var p=tail+Z*(i*1.32f);
                    k.Beam(p-U*.122f,p-X*(s*.51f)-U*.517f,.133f,Ink.Oak);
                }
                // Upswept ridge terminals and brass ferrules.
                var foot=new Vector3(0,peak+.11f,s*3.01f);
                var joint=foot+new Vector3(0,.188f,s*.34f);
                var horn=joint+new Vector3(0,.46f,s*.284f);
                k.Beam(foot,joint,.232f,Ink.Pine);
                k.Beam(joint,horn,.172f,Ink.Oak);
                k.Beam(horn,horn+new Vector3(0,.182f,s*.048f),.091f,Ink.Bronze);
                k.Diamond(0,peak+.309f,s*3.425f-.03f,.161f,.216f,Ink.Bronze);
            }
            k.Box(0,peak+.124f,0,.347f,.302f,6.78f,Ink.Pine);
            k.Box(0,peak+.279f,0,.254f,.078f,6.812f,Ink.Bronze);

            float sx=v%2==0?-1.61f:1.32f,sz=.69f+(v%3)*.667f;
            float top=peak-.26f+(v%5)*.17f;
            k.Box(sx,top-1.64f,sz,.644f,3.28f,.61f,Ink.Flint);
            for(int i=0;i<4;i++){
                float y=top-.204f*i;
                k.Box(sx,y,sz,.665f,.188f,.631f,Ink.Ash);
            }
            k.Box(sx,top+.137f,sz,.792f,.106f,.753f,Ink.Mist);
            k.Turn(new Vector3(sx,top+.188f,sz),Ink.Slate,12,
                0,.241f,.31f,.168f,.329f,.214f,.41f,.214f,.41f,.125f,0,.125f);
            if(v%7==1)k.Smoke(new Vector3(sx,top+.6f,sz));
        }
    }
}

