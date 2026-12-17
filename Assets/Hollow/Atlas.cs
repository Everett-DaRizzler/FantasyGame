using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace Hollow
{
    // The map shares Folio's fonts, icon drawing and resolution-independent coordinates.
    public sealed partial class Folio
    {
        public bool MapOpen {get;private set;}
        public float MapZoom {get;private set;}=1;
        Texture2D relief;
        Vector2 centre,dragOrigin,dragWorld,cursor;
        Vector3 traveller;
        bool dragging;
        int hover=-1;
        readonly Vector2[] pins=new Vector2[Journey.Count];
        readonly Rect[] names=new Rect[Journey.Count];
        readonly bool[] visible=new bool[Journey.Count];
        static readonly Vector2[] offsets={
            new(-95,59),new(105,20),new(-104,9),new(-99,-10),new(-97,0),
            new(-104,-5),new(110,24),new(93,0),new(105,1),new(100,-26)
        };
        static readonly Color Sea=new Color32(12,26,31,255), Verdigris=new Color32(112,226,210,255);
        Vector2 Mid=>new(width*.5f,height*.5f);
        float Rate=>MapZoom*Min((height-84)/Relief.Rise,(width-440)/Relief.Span);
        Vector2 Chart(float x,float z)=>Mid+new Vector2(x-centre.x,centre.y-z)*Rate;
        Vector2 World(Vector2 p)=>centre+new Vector2(p.x-Mid.x,Mid.y-p.y)/Rate;
        Rect CloseButton=>new(width-140,24,112,39);
        Rect Minus=>new(width-198,height-70,40,39);
        Rect Reset=>new(width-152,height-70,78,39);
        Rect Plus=>new(width-68,height-70,40,39);
        void Survey(){
            if(Screen.width<1||Screen.height<1)return;
            scale=Min(Screen.height/780f,Screen.width/1080f);
            width=Screen.width/scale;height=Screen.height/scale;
            for(int i=0;i<pins.Length;i++){
                var world=Journey.Stop(i,out _);
                var p=pins[i]=Chart(world.x,world.z);
                visible[i]=p.x>14&&p.x<width-14&&p.y>14&&p.y<height-14;
                if(!visible[i])continue;
                var delta=offsets[i];
                if(p.x+delta.x<95||p.x+delta.x>width-95)delta.x=-delta.x;
                float w= i==1||i==9||i==8?149:130;
                var box=new Rect(Clamp(p.x+delta.x-w/2,24,width-24-w),Clamp(p.y+delta.y-17,24,height-118),w,34);
                // Harbour stops are only metres apart on a four-kilometre chart.
                // Fan the names out while retaining the surveyed point at each end.
                for(int n=0;n<10;n++){
                    bool overlap=box.Overlaps(CloseButton)||box.Overlaps(new Rect(width-177,80,128,156))||box.x<235&&box.y<121;
                    for(int j=0;j<i;j++)if(visible[j]&&box.Overlaps(names[j]))overlap=true;
                    if(!overlap)break;
                    box.y+=40;
                    if(box.y>height-117)box.y=55;
                }
                names[i]=box;
            }
        }
        void ResetChart(){
            centre=new Vector2(Relief.West+Relief.Span/2,Relief.South+Relief.Rise/2);
            MapZoom=1;dragging=false;
        }
        void Constrain(){
            Vector2 reach=new Vector2(Relief.Span,Relief.Rise)*(.5f/MapZoom);
            centre.x=Clamp(centre.x,Relief.West+reach.x,Relief.West+Relief.Span-reach.x);
            centre.y=Clamp(centre.y,Relief.South+reach.y,Relief.South+Relief.Rise-reach.y);
        }
        void Zoom(float factor,Vector2 at){
            var point=World(at);
            MapZoom=Clamp(MapZoom*factor,1,24);
            centre+=point-World(at);
            Constrain();dragging=false;
        }
        public void PrepareAtlas(){if(!relief)relief=Relief.Draw();}
        public void OpenMap(Vector3 p){
            PrepareAtlas();traveller=p;MapOpen=true;hover=-1;ResetChart();Survey();
        }
        public void CloseMap(){MapOpen=dragging=false;}
        public Vector2 MapLabel(int index){
            var p=names[index].center*scale;
            return new Vector2(p.x,Screen.height-p.y);
        }
        int Hit(){
            for(int i=0;i<names.Length;i++)if(visible[i]&&names[i].Contains(cursor))return i;
            float closest=13*13;int found=-1;
            for(int i=0;i<pins.Length;i++)if(visible[i]){
                float d=(pins[i]-cursor).sqrMagnitude;
                if(d<closest){closest=d;found=i;}
            }
            return found;
        }
        // -1 keeps the map open, -2 closes it without a journey.
        public int ReadMap(){
            if(Screen.width<1||Screen.height<1)return -1;
            var m=Mouse.current;var k=Keyboard.current;
            Survey();
            if(k!=null){
                if(k.homeKey.wasPressedThisFrame)ResetChart();
                if(k.equalsKey.wasPressedThisFrame||k.numpadPlusKey.wasPressedThisFrame)Zoom(1.6f,Mid);
                if(k.minusKey.wasPressedThisFrame||k.numpadMinusKey.wasPressedThisFrame)Zoom(.625f,Mid);
            }
            if(m==null)return -1;
            Vector2 pos=m.position.ReadValue();
            cursor=new Vector2(pos.x,Screen.height-pos.y)/scale;
            float scroll=m.scroll.ReadValue().y;
            if(scroll!=0)Zoom(scroll>0?1.36f:1/1.36f,cursor);
            if(dragging&&m.leftButton.isPressed){
                var diff=(cursor-dragOrigin)/Rate;
                centre=dragWorld+new Vector2(-diff.x,diff.y);
                Constrain();
            }else dragging=false;
            Survey();hover=dragging?-1:Hit();
            if(m.leftButton.wasPressedThisFrame){
                if(CloseButton.Contains(cursor))return -2;
                if(Minus.Contains(cursor))Zoom(.625f,Mid);
                else if(Plus.Contains(cursor))Zoom(1.6f,Mid);
                else if(Reset.Contains(cursor))ResetChart();
                else if(hover>=0)return hover;
                else {dragging=true;dragOrigin=cursor;dragWorld=centre;}
                Survey();
            }
            return -1;
        }

        void Frame(Rect r,Color stroke,float opacity){
            Fill(r.x,r.y,r.width,1,stroke,opacity);Fill(r.x,r.yMax-1,r.width,1,stroke,opacity);
            Fill(r.x,r.y,1,r.height,stroke,opacity);Fill(r.xMax-1,r.y,1,r.height,stroke,opacity);
        }
        void AtlasButton(Rect r,string label,int size){
            bool hot=r.Contains(cursor);
            Fill(r.x,r.y,r.width,r.height,hot?Brass:Sea,.96f);Frame(r,Brass,.74f);
            Text(label,r.x,r.y-1,r.width,r.height,size,hot?Sea:Ivory,TextAnchor.MiddleCenter,true);
        }
        void Compass(float x,float y){
            for(int i=0;i<32;i++){
                float angle=i*PI/16;
                float a=Sin(angle),b=Cos(angle);
                Rule(x+a*44,y+b*44,x+a*(i%4==0?53:47),y+b*(i%4==0?53:47),Brass,1,.72f);
                Rule(x+a*42,y+b*42,x+Sin(angle+.197f)*42,y+Cos(angle+.197f)*42,Brass,1,.51f);
                if(i%4==0){
                    float len=i%8==0?56:29;
                    Rule(x+a*len,y+b*len,x-b*6,y+a*6,Light,1.5f);
                    Rule(x+a*len,y+b*len,x+b*6,y-a*6,Brass);
                }
            }
            Gem(x,y,9,Brass);Gem(x,y,6,Sea);Gem(x,y,3,Ivory);
            Text("N",x-20,y-82,40,24,18,Light,TextAnchor.MiddleCenter,true);
        }
        void DrawMap(){
            Survey();
            Fill(0,0,width,height,Sea);
            Vector2 corner=Chart(Relief.West,Relief.South+Relief.Rise);
            var area=new Rect(corner.x,corner.y,Relief.Span*Rate,Relief.Rise*Rate);
            // Clip both the image and texture coordinates to avoid upscaling the GUI off screen.
            float l=Max(0,area.x), r=Min(width,area.xMax), t=Max(0,area.y), b=Min(height,area.yMax);
            GUI.color=Color.white;
            GUI.DrawTextureWithTexCoords(Box(l,t,r-l,b-t),relief,new Rect((l-area.x)/area.width,(area.yMax-b)/area.height,(r-l)/area.width,(b-t)/area.height));
            Frame(area,Brass,.73f);
            Fill(0,0,330,204,Sea,.95f,rightFade);
            Fill(width-240,0,240,265,Sea,.92f,leftFade);
            Fill(0,height-82,width,82,Sea,.94f,floor);
            Frame(new Rect(12,12,width-24,height-24),Brass,.58f);
            foreach(float x in new[]{12,width-12})foreach(float y in new[]{12,height-12})Gem(x,y,4,Brass);
            Text("E M B E R M E R E",36,36,260,38,24,Ivory,TextAnchor.MiddleLeft,true);
            Rule(36,82,204,82,Brass,1,.7f);Gem(208,82,4,Brass);
            Text("THE GREAT LAKE",36,88,200,25,14,Brass,TextAnchor.MiddleLeft);
            Compass(width-113,167);
            if(MapZoom<1.58f){
                var lake=Chart(565,540);
                Text("G r e a t   L a k e",lake.x-71,lake.y-16,142,30,14,new Color32(197,229,215,220),TextAnchor.MiddleCenter,true);
            }
            for(int i=0;i<pins.Length;i++)if(visible[i]){
                var pin=pins[i];var n=names[i];bool hot=i==hover;
                float x=pin.x<n.center.x?n.x:n.xMax;
                Rule(pin.x,pin.y,x,n.center.y,Sea,4,.76f);
                Rule(pin.x,pin.y,x,n.center.y,hot?Ivory:Light,1.4f);
                Gem(pin.x,pin.y,hot?12:9,Sea);Gem(pin.x,pin.y,hot?9:6,hot?Ivory:Brass);
                Gem(pin.x,pin.y,2.7f,Sea);
            }
            var here=Chart(traveller.x,traveller.z);
            if(here.x>14&&here.x<width-14&&here.y>14&&here.y<height-14){
                Gem(here.x,here.y,12,Sea);Gem(here.x,here.y,9,Verdigris);Gem(here.x,here.y,4,Sea);
            }
            for(int i=0;i<pins.Length;i++)if(visible[i]){
                var n=names[i];bool hot=i==hover;
                Fill(n.x,n.y,n.width,n.height,hot?Brass:Sea,.95f);Frame(n,hot?Ivory:Brass,hot?1:.82f);
                Text(Journey.Names[i],n.x,n.y-1,n.width,n.height,17,hot?Ink:Ivory,TextAnchor.MiddleCenter,true);
            }
            AtlasButton(CloseButton,"Close   M",16);
            AtlasButton(Minus,"−",23);AtlasButton(Reset,MapZoom==1?"Fit":MapZoom.ToString("0.#")+"×",16);AtlasButton(Plus,"+",22);
            Gem(43,height-50,8,Verdigris);Gem(43,height-50,3,Sea);
            Text("You are here",61,height-67,143,34,16,Ivory,TextAnchor.MiddleLeft);
            Text("Scroll to zoom     /     Drag to pan     /     Click a place to travel",width*.5f-290,height-40,580,25,15,Ivory);
            if(hover>=0){
                var dest=Journey.Stop(hover,out _);
                float dist=Vector3.Distance(traveller,dest);
                string measure=dist>=1000?(dist*.001f).ToString("0.0")+" km":RoundToInt(dist)+" m";
                var card=new Rect(25,height-237,197,144);
                for(int slot=0;slot<6;slot++){
                    card.x=slot%2==0?25:width-222;
                    card.y=height-237-(slot/2)*150;
                    bool free=true;
                    for(int i=0;i<names.Length;i++)
                        if(visible[i]&&(names[i].Overlaps(card)||card.Contains(pins[i])))free=false;
                    if(free)break;
                }
                Fill(card.x,card.y,card.width,card.height,Sea,.96f);Frame(card,Brass,.45f);
                Text(Journey.Names[hover],card.x+12,card.y+9,174,28,19,Light,TextAnchor.MiddleLeft,true);
                Text(measure+"  /  "+Max(0,RoundToInt(dest.y))+" m elevation",card.x+12,card.y+39,174,25,14,Haze,TextAnchor.MiddleLeft);
                Text(FieldNotes.About(hover),card.x+12,card.y+66,173,70,15,Ivory,TextAnchor.UpperLeft,false,true);
            }
        }
    }
}
