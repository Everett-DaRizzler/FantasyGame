using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hollow
{
    // A single, passive overlay. The simulation owns every value and input action.
    public sealed partial class Folio : MonoBehaviour
    {
        public string objective, prompt, notice, location, dialogue;
        public float health, enemyHealth, range, noticeTime;
        public bool paused, completed, showHints, locked, warning;
        public Transform target, enemy;
        public string enemyName;
        public float enemyHeight=2.55f;
        public Camera view;

        static readonly Color Ink = new Color32(10,25,30,255);
        static readonly Color Ivory = new Color32(255,246,217,255);
        static readonly Color Brass = new Color32(232,183,102,255);
        static readonly Color Light = new Color32(255,220,143,255);
        static readonly Color Rose = new Color32(255,124,85,255);
        static readonly Color Haze = new Color32(181,208,200,255);
        static readonly string[] Keys = {"WASD","Shift","Space","E","LMB","Tab","M","N","Esc"};
        static readonly string[] Hints = {"Move","Sprint","Jump","Use","Strike","Focus","Map","Night","Menu"};

        Font body, title;
        Texture2D rightFade, leftFade, veil, floor;
        float scale, width, height, alpha;
        GUIStyle type;
        readonly GUIContent content = new();
        readonly Dictionary<int,string> metres = new();

        // Smooth alpha ramps keep the view open between HUD elements.
        static Texture2D Ramp(Func<float,float,float> sample)
        {
            const int size=128;
            var image = new Texture2D(size,size,TextureFormat.RGBA32,false);
            image.wrapMode=TextureWrapMode.Clamp;
            image.hideFlags=HideFlags.HideAndDontSave;
            var pixels=new Color32[size*size];
            for (int y=0;y<size;y++)
            for (int x=0;x<size;x++)
            {
                float a=sample(x/127f,1-y/127f);
                pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(a));
            }
            image.SetPixels32(pixels);
            image.Apply(false,true);
            return image;
        }

        static float Fade(float u) => Mathf.SmoothStep(1,0,Mathf.InverseLerp(.57f,1,u));

        void Awake()
        {
            body=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            title=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Baskerville","Times New Roman","DejaVu Serif"},32);
            if (!title) title=body;
            rightFade=Ramp((x,y)=>Fade(x)*Fade(y));
            leftFade=Ramp((x,y)=>Fade(1-x)*Fade(y));
            veil=Ramp((x,y)=>Fade(Mathf.Abs(2*x-1))*Fade(Mathf.Abs(2*y-1)));
            floor=Ramp((x,y)=>Mathf.SmoothStep(0,1,y));
        }

        void OnDestroy()
        {
            if (title && title!=body) Destroy(title);
            if(relief) Destroy(relief);
            Destroy(leftFade); Destroy(rightFade);
            Destroy(veil); Destroy(floor);
        }

        Rect Box(float x,float y,float w,float h) =>
            new Rect(Mathf.Round(x*scale),Mathf.Round(y*scale),
                Mathf.Max(1,Mathf.Round(w*scale)),Mathf.Max(1,Mathf.Round(h*scale)));

        void Fill(float x,float y,float w,float h,Color color,float weight=1,Texture2D texture=null)
        {
            if (w<=0 || h<=0) return;
            color.a*=weight*alpha;
            GUI.color=color;
            GUI.DrawTexture(Box(x,y,w,h),texture ? texture : Texture2D.whiteTexture);
        }

        void Rule(float x,float y,float x2,float y2,Color color,float thickness=1,float weight=1)
        {
            var save=GUI.matrix;
            float dx=x2-x, dy=y2-y;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dy,dx)*Mathf.Rad2Deg,new Vector2(x*scale,y*scale));
            Fill(x,y-thickness*.5f,Mathf.Sqrt(dx*dx+dy*dy),thickness,color,weight);
            GUI.matrix=save;
        }

        void Gem(float x,float y,float radius,Color color,float opacity=1)
        {
            var save=GUI.matrix;
            GUIUtility.RotateAroundPivot(45,new Vector2(x*scale,y*scale));
            float r=.707107f*radius;
            Fill(x-r,y-r,2*r,2*r,color,opacity);
            GUI.matrix=save;
        }

        void Orbit(float x,float y,float radius,Color color)
        {
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI*.25f;
                float dx=Mathf.Cos(a),dy=Mathf.Sin(a);
                float len=radius*((i%2)==0 ? 1.32f : 1.02f);
                Rule(x+dx*radius*.48f,y+dy*radius*.48f,x+dx*len,y+dy*len,color,1.5f);
                Gem(x+dx*len,y+dy*len,1.8f,color);
            }
            Gem(x,y,radius*.97f,color);
            Gem(x,y,radius*.84f,Ink);
            Gem(x,y,radius*.53f,color);
            Gem(x,y,radius*.24f,Ivory);
        }

        void SetType(int size,bool serif,bool wrap=false)
        {
            type.font=serif?title:body;
            type.fontSize=Mathf.RoundToInt(size*scale);
            type.wordWrap=wrap;
        }

        float Length(string s,int size,bool serif=false)
        {
            SetType(size,serif);
            content.text=s;
            return type.CalcSize(content).x/scale;
        }

        void Text(string s,float x,float y,float w,float h,int size,Color color,
            TextAnchor anchor=TextAnchor.MiddleCenter,bool serif=false,bool wrap=false)
        {
            if (string.IsNullOrEmpty(s)) return;
            SetType(size,serif,wrap);
            type.alignment=anchor;
            color.a*=alpha;
            content.text=s;
            GUI.color=Color.white;
            type.normal.textColor=new Color(.02f,.07f,.08f,.92f*alpha);
            GUI.Label(Box(x+1,y+1,w,h),content,type);
            type.normal.textColor=color;
            GUI.Label(Box(x,y,w,h),content,type);
        }

        void Header()
        {
            Fill(0,0,384,125,Ink,.84f,rightFade);
            Orbit(49,53,21,Light);
            Text(location,89,18,330,39,25,Ivory,TextAnchor.MiddleLeft,true);
            const float bar=205;
            Fill(88,62,bar+2,10,Ink);
            Fill(89,63,bar,8,new Color(.30f,.16f,.15f));
            float amount=bar*Mathf.Clamp01(health);
            Fill(89,63,amount,8,new Color(.77f,.27f,.19f));
            Fill(89,63,amount,2,Rose);
            Fill(89,74,bar,1,Brass,.76f);
            Gem(88,67,3,Light);
            Gem(295,67,3,Light);

            if (completed || string.IsNullOrEmpty(objective)) return;
            float edge=width-36;
            Fill(width-456,0,456,166,Ink,.83f,leftFade);
            const string quest="The Last Lantern";
            float tw=Length(quest,24,true);
            Text(quest,edge-340,19,340,34,24,Light,TextAnchor.MiddleRight,true);
            Gem(edge-tw-16,37,6,Brass);
            Gem(edge-tw-16,37,2,Ivory);
            Fill(edge-255,57,255,1,Brass,.56f);
            Text(objective,edge-332,65,332,65,17,Ivory,TextAnchor.UpperRight,false,true);
        }

        void Markers()
        {
            if (!view || paused || !string.IsNullOrEmpty(dialogue)) return;

            bool near=false;
            if (enemy && enemy.gameObject.activeInHierarchy && enemyHealth>0 &&
                (enemy.position-view.transform.position).sqrMagnitude<14*14)
            {
                Vector3 e=view.WorldToViewportPoint(enemy.position+Vector3.up*enemyHeight);
                if (e.z>0 && e.x>0 && e.x<1 && e.y>0 && e.y<1)
                {
                    near=true;
                    float x=e.x*width,y=(1-e.y)*height;
                    Fill(x-91,y-25,182,52,Ink,.7f,veil);
                    Fill(x-54,y-4,108,8,Ink);
                    Fill(x-53,y-3,106*Mathf.Clamp01(enemyHealth),6,warning?Rose:new Color(.82f,.44f,.82f));
                    if(!warning)Text(enemyName,x-94,y-33,188,25,16,Ivory,TextAnchor.MiddleCenter,true);
                    if (locked)
                    {
                        Gem(x-62,y,5,Light); Gem(x+62,y,5,Light);
                        Gem(x-62,y,2,Ink); Gem(x+62,y,2,Ink);
                    }
                    if (warning)
                    {
                        Fill(x-70,y-47,140,46,Ink,.8f,veil);
                        Text("Evade!",x-62,y-41,124,33,22,Rose,TextAnchor.MiddleCenter,true);
                    }
                }
            }

            if (!target || completed || !string.IsNullOrEmpty(prompt) || (near && target==enemy)) return;
            var p=view.WorldToViewportPoint(target.position+Vector3.up*(target==enemy ? 3.4f : 2.65f));
            Vector2 d=new Vector2((p.x-.5f)*width,(.5f-p.y)*height);
            if (p.z<=0)
            {
                d=-d;
                if (Mathf.Abs(d.x)<1) d=Vector2.up;
                d=d.normalized*width*2;
            }
            float factor=Mathf.Max(1,Mathf.Abs(d.x)/(width*.5f-48));
            factor=Mathf.Max(factor,Mathf.Abs(d.y)/(height*.5f-(d.y<0 ? 59 : 125)));
            float mx=width*.5f+d.x/factor, my=height*.5f+d.y/factor;
            if (mx<339 || mx>width-372) my=Mathf.Max(my,mx<339?132:160);
            float bob=Mathf.Sin(Time.unscaledTime*2.9f)*2;
            my+=bob;
            Fill(mx-54,my-30,108,84,Ink,.7f,veil);
            Gem(mx,my,14,Ink);
            Gem(mx,my,12,Light);
            Gem(mx,my,9,Ink);
            Gem(mx,my,5,Light);
            if (factor>1)
            {
                var along=d.normalized;
                var normal=new Vector2(-along.y,along.x);
                Vector2 apex=new Vector2(mx,my)+along*23;
                for(int i=-1;i<=1;i+=2)
                {
                    Vector2 basePoint=apex-along*8+normal*i*8;
                    Rule(basePoint.x,basePoint.y,apex.x,apex.y,Light,2.5f);
                }
            }
            int distance=Mathf.Max(0,Mathf.RoundToInt(range));
            if (!metres.TryGetValue(distance,out var label)) metres[distance]=label=distance+" m";
            Text(label,mx-51,my+14+(factor>1 && d.y>0?10:0),102,24,16,Ivory);
        }

        void Prompts()
        {
            float mid=width*.5f;
            if (!string.IsNullOrEmpty(dialogue))
            {
                float w=Mathf.Min(680,width-56);
                float x=mid-w*.5f;
                SetType(20,true,true);
                content.text=dialogue;
                float textHeight=type.CalcHeight(content,(w-78)*scale)/scale;
                float h=Mathf.Max(148,textHeight+100), y=height-40-h;
                Fill(0,height-h-130,width,h+130,Ink,.72f,floor);
                Fill(x,y,w,h,Ink,.94f);
                Fill(x,y,w,2,Brass,.8f);
                Gem(mid,y,8,Brass);
                Gem(mid,y,5,Ink);
                Gem(mid,y,2,Ivory);
                Text("Iven",x+38,y+12,64,33,24,Light,TextAnchor.MiddleLeft,true);
                Text("/   Lantern Keeper",x+99,y+16,230,29,16,Haze,TextAnchor.MiddleLeft);
                Text(dialogue,x+38,y+48,w-76,h-93,20,Ivory,TextAnchor.MiddleLeft,true,true);
                Text("[E]   Continue",x+12,y+h-40,w-50,28,16,Light,TextAnchor.MiddleRight);
                return;
            }
            if (showHints) Legend();
            if (!string.IsNullOrEmpty(prompt))
            {
                float w=Length(prompt,19)+63;
                float y=height-(showHints?133:91);
                Fill(mid-w*.5f,y,w,49,Ink,.89f);
                Fill(mid-w*.5f,y,w,1,Brass,.56f);
                Gem(mid-w*.5f,y+24,5,Brass);
                Gem(mid+w*.5f,y+24,5,Brass);
                Text(prompt,mid-w*.5f,y,w,49,19,Ivory);
            }
            if (!string.IsNullOrEmpty(notice) && noticeTime>0)
            {
                alpha=Mathf.Clamp01(noticeTime);
                float w=Mathf.Min(width-92,Length(notice,24,true)+56);
                float y=height*.195f;
                Fill(mid-w*.78f,y-22,w*1.56f,106,Ink,.78f,veil);
                Text(notice,mid-w*.5f,y-3,w,68,24,Ivory,TextAnchor.MiddleCenter,true,true);
                alpha=1;
            }
        }

        void Legend()
        {
            float w=0;
            for (int i=0;i<Keys.Length;i++) w+=Length(Keys[i],14)+Length(Hints[i],15)+44;
            float x=(width-w)*.5f+9;
            float y=height-46;
            Fill(0,height-100,width,100,Ink,.9f,floor);
            for (int i=0;i<Keys.Length;i++)
            {
                float key=Length(Keys[i],14)+15;
                float textWidth=Length(Hints[i],15)+7;
                Fill(x,y,key,24,Ink,.85f);
                Fill(x,y+24,key,1,Brass,.62f);
                Text(Keys[i],x,y,key,24,14,Light);
                Text(Hints[i],x+key+6,y,textWidth,24,15,Ivory,TextAnchor.MiddleLeft);
                x+=key+textWidth+22;
            }
        }

        void Binding(float x,float y,string key,string description)
        {
            Text(key,x,y,85,31,16,Light,TextAnchor.MiddleRight);
            Text(description,x+105,y,180,31,17,Ivory,TextAnchor.MiddleLeft);
        }

        void Pause()
        {
            float mx=width*.5f,my=height*.5f;
            Fill(0,0,width,height,Ink,.59f);
            Fill(mx-330,my-242,660,484,Ink,.93f);
            Fill(mx-330,my-242,660,1,Brass,.65f);
            Fill(mx-330,my+241,660,1,Brass,.65f);
            Orbit(mx,my-193,18,Light);
            Text("Embermere",mx-300,my-167,600,60,42,Ivory,TextAnchor.MiddleCenter,true);
            Text("P  A  U  S  E  D",mx-300,my-109,600,28,14,Brass);
            float y=my-65, x=mx-298;
            Binding(x,y,"WASD","Move");
            Binding(x,y+35,"Shift","Sprint");
            Binding(x,y+70,"Space","Jump");
            Binding(x,y+105,"E","Interact");
            Binding(x,y+140,"Left click","Strike");
            Binding(x,y+175,"Tab","Focus");
            x+=284;
            Binding(x,y,"Mouse","Orbit camera");
            Binding(x,y+35,"Scroll","Camera distance");
            Binding(x,y+70,"Q","Swap shoulder");
            Binding(x,y+105,"R","Toggle weather");
            Binding(x,y+140,"M / H","World map / hints");
            Binding(x,y+175,"B","Return to trail");
            Fill(mx-270,my+159,540,1,Brass,.44f);
            Gem(mx,my+159,5,Brass);
            Text("[Esc]   Resume",mx-266,my+174,164,42,16,Light);
            Text("[Enter]   Restart quest",mx-106,my+174,212,42,16,Ivory);
            Text("[F10]   Quit",mx+102,my+174,164,42,16,Ivory);
        }

        void OnGUI()
        {
            if (Event.current.type!=EventType.Repaint || Screen.width<1 || Screen.height<1) return;
            type??=new GUIStyle { richText=false, clipping=TextClipping.Clip };
            scale=Mathf.Min(Screen.height/780f,Screen.width/1080f);
            width=Screen.width/scale;
            height=Screen.height/scale;
            var oldColor=GUI.color;
            var oldContent=GUI.contentColor;
            GUI.contentColor=Color.white;
            alpha=1;
            if(MapOpen) DrawMap();
            else if (paused) Pause();
            else { Header(); Markers(); Prompts(); }
            GUI.contentColor=oldContent;
            GUI.color=oldColor;
        }
    }
}
