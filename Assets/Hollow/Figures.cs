using System.Collections.Generic;
using UnityEngine;

namespace Hollow
{
    // All pivot offsets are in metres. The actor owns root motion and yaw.
    public sealed class Figures : MonoBehaviour
    {
        const int Ink=0x172130, Leather=0x503027, Hide=0x965334, Brass=0xe7aa4c,
            Wool=0xf2d7a5, Teal=0x104352, Jade=0x208073, Ember=0xce4425,
            Ochre=0xb45124, Slate=0x332c4a, Rock=0x554561, Bone=0xc9bfb9,
            Amber=0x1ffb137, Violet=0x1ce4fff;
        readonly Dictionary<int, Material> palette=new();
        readonly List<Mesh> generated=new();
        readonly Transform[] thigh=new Transform[2], shin=new Transform[2],
            arm=new Transform[2], elbow=new Transform[2], foot=new Transform[2], tail=new Transform[2];
        Transform hips, chest, head, mantle, prop;
        bool keeper, spirit;
        float phase, lift, stride, lastHit;
        Shader lit;

        Material Paint(int key)
        {
            if (palette.TryGetValue(key, out var existing)) return existing;
            Color color=new Color32((byte)(key>>16),(byte)(key>>8),(byte)key,255);
            var mat=new Material(lit){name="Figure "+key.ToString("X")};
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Smoothness",key==Brass ? .52f : .19f);
            mat.SetFloat("_Metallic",key==Brass ? .5f : 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",Emission(key,0));
            palette.Add(key,mat);
            return mat;
        }

        static Color Emission(int key,float hit)
        {
            Color magic=key==Violet ? new Color(2.15f,.14f,4f) :
                key==Amber ? new Color(3.1f,1.14f,.1f) : Color.black;
            return magic+new Color(1.9f,.39f,.23f)*hit;
        }

        static Transform Joint(Transform parent,string label,float x,float y,float z)
        {
            var p=new GameObject(label).transform;
            p.SetParent(parent,false);
            p.localPosition=new Vector3(x,y,z);
            return p;
        }

        // One hard-edged mesh per moving part, grouped into material slots.
        sealed class Sculpt
        {
            readonly Transform pivot;
            readonly List<Vector3> verts=new();
            readonly Dictionary<int,List<int>> faces=new();
            public Sculpt(Transform p){ pivot=p; }
            void Tri(int paint, Vector3 a,Vector3 b,Vector3 c)
            {
                if (!faces.TryGetValue(paint,out var list))
                    faces[paint]=list=new List<int>();
                int v=verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                list.Add(v); list.Add(v+1); list.Add(v+2);
            }

            public void Rod(int paint,Vector3 a,Vector3 b,float r,float tip,int sides=6)
            {
                Quaternion rot=Quaternion.FromToRotation(Vector3.up,b-a);
                Vector3 At(float angle) => rot*new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                for(int i=0;i<sides;i++)
                {
                    var l=At(i*2*Mathf.PI/sides);
                    var h=At((i+1)*2*Mathf.PI/sides);
                    Tri(paint,a+l*r,b+l*tip,a+h*r);
                    Tri(paint,a,a+l*r,a+h*r);
                    if(tip<=0) continue;
                    Tri(paint,b+l*tip,b+h*tip,a+h*r);
                    Tri(paint,b,b+h*tip,b+l*tip);
                }
            }

            // Layers go from bottom to top. Each holds y, width radius, depth radius and z offset.
            public void Loft(int paint,float x,int sides,params Vector4[] layers)
            {
                Vector3 At(Vector4 r,int i)
                {
                    float ang=i*2*Mathf.PI/sides;
                    return new Vector3(x+r.y*Mathf.Cos(ang),r.x,r.w+r.z*Mathf.Sin(ang));
                }
                for(int k=1;k<layers.Length;k++)
                {
                    var lo=layers[k-1]; var hi=layers[k];
                    for(int i=0;i<sides;i++)
                    {
                        Vector3 a=At(lo,i), b=At(lo,i+1), c=At(hi,i), d=At(hi,i+1);
                        Tri(paint,a,c,b); Tri(paint,b,c,d);
                        if(k==1) Tri(paint,new Vector3(x,lo.x,lo.w),a,b);
                        if(k==layers.Length-1) Tri(paint,new Vector3(x,hi.x,hi.w),d,c);
                    }
                }
            }

            public void Gem(int paint,float x,float y,float z,float w,float h,float d)
            {
                Loft(paint,x,6,R(y-h,.001f,.001f,z),R(y,w,d,z),R(y+h,.001f,.001f,z));
            }

            public void Build(Figures owner)
            {
                var mesh=new Mesh{name=pivot.name};
                owner.generated.Add(mesh);
                mesh.SetVertices(verts);
                mesh.subMeshCount=faces.Count;
                var colors=new Material[faces.Count];
                int index=0;
                foreach(var pair in faces)
                {
                    mesh.SetTriangles(pair.Value,index);
                    colors[index++]=owner.Paint(pair.Key);
                }
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                pivot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                pivot.gameObject.AddComponent<MeshRenderer>().sharedMaterials=colors;
            }
        }

        static Vector4 R(float y,float w,float d,float z=0) => new Vector4(y,w,d,z);
        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);

        public void Init(int kind)
        {
            if (hips) return;
            lit=Shader.Find("Universal Render Pipeline/Lit");
            keeper=kind==1; spirit=kind==2;
            lift=spirit ? .94f : .856f;
            hips=Joint(transform,"Hips",0,lift,0);
            chest=Joint(hips,"Spine",0,.08f,0);
            head=Joint(chest,"Head",0,spirit ? .54f:.508f,spirit ? .13f:.014f);
            for(int i=0;i<2;i++) Limbs(i,i==0?-1:1);
            if(spirit) Stag(); else Traveler();
            Pose(0,0,0,true);
        }

        void Limbs(int i,int s)
        {
            float leg=spirit ? .414f:.376f;
            float reach=spirit ? .39f:.302f;
            thigh[i]=Joint(hips,"Upper leg",s*(spirit ? .175f:.105f),0,0);
            shin[i]=Joint(thigh[i],"Shin",0,-leg,0);
            foot[i]=Joint(shin[i],"Foot",0,-leg,0);
            var t=new Sculpt(thigh[i]);
            t.Loft(spirit?Rock:Ink,0,8,R(-leg-.02f,.065f,.073f),R(-.135f,.103f,.106f),R(.045f,.094f,.09f));
            t.Build(this);
            var k=new Sculpt(shin[i]);
            k.Loft(spirit?Slate:Leather,0,8,R(-leg-.025f,.067f,.065f),R(-.12f,.085f,.09f),R(.03f,.07f,.067f));
            k.Loft(spirit?Rock:Hide,0,8,R(-.108f,.088f,.094f),R(-.06f,.097f,.1f));
            if(spirit) k.Gem(Rock,0,-.03f,.075f,.1f,.17f,.068f);
            else k.Gem(Brass,.081f*s,-.08f,.028f,.009f,.03f,.024f);
            k.Build(this);
            var f=new Sculpt(foot[i]);
            f.Loft(spirit?Ink:Leather,0,8,R(-.088f,.088f,.157f,.067f),R(-.043f,.085f,.151f,.067f),R(.036f,.068f,.086f,.012f));
            f.Loft(Ink,0,8,R(-.104f,.091f,.16f,.067f),R(-.078f,.091f,.16f,.067f));
            f.Build(this);

            arm[i]=Joint(chest,"Shoulder",s*(spirit ? .34f:.238f),spirit ? .37f:.392f,0);
            elbow[i]=Joint(arm[i],"Forearm",0,-reach,0);
            var a=new Sculpt(arm[i]);
            a.Loft(spirit?Ink:keeper?Ochre:Teal,0,8,R(-reach-.03f,.065f,.069f),R(-.066f,.098f,.108f),R(.04f,.079f,.08f));
            if(spirit)
            {
                a.Gem(Rock,.042f*s,.018f,0,.19f,.215f,.19f);
                a.Rod(Slate,V(0,.06f,0),V(s*.255f,.305f,-.082f),.122f,0);
                a.Gem(Violet,.07f*s,.018f,.155f,.047f,.09f,.038f);
            }
            else
            {
                a.Loft(keeper?Wool:Hide,0,8,R(-.15f,.097f,.11f),R(-.12f,.1f,.112f));
                a.Loft(Brass,0,8,R(-.121f,.101f,.113f),R(-.106f,.102f,.113f));
            }
            a.Build(this);
            var e=new Sculpt(elbow[i]);
            e.Loft(spirit?Rock:Leather,0,8,R(-reach,.051f,.053f),R(-.115f,spirit ? .133f:.075f,spirit ? .124f:.078f),R(.026f,.069f,.07f));
            e.Gem(spirit?Slate:Ink,0,-reach-.022f,0,.082f,.107f,.079f);
            if(spirit)
            {
                for(int j=-1;j<=1;j++)
                    e.Rod(Bone,V(j*.048f,-reach-.041f,.022f),V(j*.066f,-reach-.19f,.079f),.031f,0);
            }
            else
            {
                e.Loft(Hide,0,8,R(-.245f,.064f,.064f),R(-.11f,.081f,.084f));
                e.Loft(Brass,0,8,R(-.244f,.066f,.067f),R(-.222f,.069f,.069f));
            }
            e.Build(this);
        }

        void Traveler()
        {
            int cloth=keeper?Ochre:Teal;
            var body=new Sculpt(chest);
            body.Loft(cloth,0,10,R(keeper?-.36f:-.211f,.262f,.19f,-.025f),R(.08f,.178f,.126f),R(.34f,.246f,.15f),R(.45f,.195f,.123f));
            body.Loft(Leather,0,10,R(.016f,.213f,.15f),R(.094f,.198f,.149f));
            body.Gem(Brass,0,.056f,.144f,.061f,.048f,.021f);
            body.Rod(Hide,V(-.2f,0,.116f),V(.163f,.436f,.133f),.027f,.028f);
            body.Loft(Hide,-.206f,8,R(-.167f,.096f,.078f,.085f),R(-.1f,.114f,.089f,.085f),R(.026f,.097f,.077f,.085f));
            body.Gem(Brass,-.213f,-.049f,.164f,.021f,.029f,.017f);
            body.Loft(keeper?Wool:Ember,0,10,R(.384f,.207f,.165f,.021f),R(.46f,.236f,.189f),R(.532f,.17f,.157f));
            body.Gem(Brass,0,.393f,.188f,.044f,.061f,.018f);
            body.Build(this);

            var face=new Sculpt(head);
            face.Loft(cloth,0,10,R(-.017f,.173f,.144f,-.02f),R(.095f,.196f,.192f,-.024f),
                R(.231f,.178f,.179f,-.018f),R(.319f,.102f,.138f,-.065f),R(.36f,.028f,.041f,-.137f));
            face.Loft(keeper?Wool:Jade,0,10,R(.009f,.157f,.105f,.071f),R(.141f,.169f,.113f,.086f),R(.24f,.135f,.094f,.083f),R(.296f,.055f,.056f,.057f));
            face.Loft(Ink,0,10,R(.014f,.127f,.065f,.11f),R(.115f,.144f,.103f,.112f),R(.207f,.121f,.093f,.112f),R(.26f,.045f,.067f,.099f));
            for(int s=-1;s<=1;s+=2)
                face.Gem(Amber,s*.058f,.129f,.205f,.012f,.025f,.01f);
            if(keeper)
            {
                face.Loft(Leather,0,12,R(.18f,.3f,.289f),R(.226f,.31f,.303f),R(.245f,.195f,.211f),R(.4f,.13f,.132f));
                face.Loft(Brass,0,12,R(.247f,.203f,.213f),R(.266f,.194f,.202f));
                face.Gem(Wool,0,.02f,.181f,.105f,.117f,.056f);
            }
            face.Build(this);

            // Scalloped layers, with a four-point compass picked out in gold cord.
            mantle=Joint(chest,"Mantle",0,.432f,-.072f);
            var cape=new Sculpt(mantle);
            cape.Loft(cloth,0,12,R(-.692f,.384f,.104f,-.21f),R(-.4f,.327f,.105f,-.149f),R(-.092f,.289f,.116f,-.077f),R(.02f,.179f,.094f,-.036f));
            cape.Loft(Brass,0,12,R(-.669f,.384f,.109f,-.208f),R(-.65f,.381f,.108f,-.204f));
            cape.Loft(keeper?Leather:Jade,0,12,R(-.215f,.33f,.127f,-.117f),R(-.084f,.368f,.226f,-.002f),R(.022f,.218f,.151f,.024f));
            cape.Loft(Brass,0,12,R(-.218f,.339f,.136f,-.117f),R(-.2f,.344f,.15f,-.104f));
            for(int s=-1;s<=1;s+=2)
            {
                var side=V(s*.104f,-.414f,-.262f);
                cape.Rod(Brass,V(0,-.266f,-.237f),side,.009f,.013f);
                cape.Rod(Brass,side,V(0,-.563f,-.296f),.013f,.009f);
            }
            cape.Gem(Brass,0,-.414f,-.265f,.039f,.085f,.016f);
            cape.Build(this);
            for(int i=0;i<2;i++)
            {
                tail[i]=Joint(chest,"Ribbon",-.141f-.05f*i,.452f,-.16f);
                var ribbon=new Sculpt(tail[i]);
                float end=i==0?-.47f:-.35f;
                ribbon.Loft(keeper?Wool:Ember,0,6,R(end,.026f,.01f,-.31f),R(end+.08f,.05f,.012f,-.247f),R(-.108f,.049f,.014f,-.142f),R(.022f,.04f,.021f));
                ribbon.Build(this);
            }

            prop=Joint(elbow[1],keeper?"Beacon":"Sun staff",0,-.322f,0);
            var tool=new Sculpt(prop);
            if(keeper)
            {
                tool.Rod(Leather,Vector3.zero,V(0,-.352f,0),.018f,.018f);
                tool.Loft(Amber,0,6,R(-.343f,.086f,.086f),R(-.162f,.095f,.095f));
                tool.Loft(Brass,0,6,R(-.365f,.115f,.115f),R(-.333f,.11f,.11f));
                tool.Loft(Leather,0,6,R(-.175f,.123f,.123f),R(-.091f,.041f,.041f));
                for(int j=0;j<6;j++)
                {
                    var post=V(Mathf.Cos(j*Mathf.PI/3)*.094f,0,Mathf.Sin(j*Mathf.PI/3)*.094f);
                    tool.Rod(Brass,post+Vector3.down*.33f,post+Vector3.down*.165f,.009f,.009f);
                }
            }
            else
            {
                tool.Loft(Hide,0,7,R(-.56f,.016f,.016f),R(.47f,.025f,.025f),R(.666f,.041f,.041f));
                tool.Loft(Brass,0,7,R(.562f,.043f,.043f),R(.658f,.049f,.049f));
                tool.Loft(Brass,0,7,R(-.6f,.022f,.022f),R(-.526f,.025f,.025f));
                tool.Gem(Amber,0,.779f,0,.071f,.161f,.07f);
                for(int s=-1;s<=1;s+=2)
                {
                    var prong=V(.115f*s,.791f,0);
                    tool.Rod(Brass,V(0,.63f,0),prong,.021f,.015f);
                    tool.Rod(Brass,prong,V(.057f*s,.919f,0),.015f,0);
                }
            }
            tool.Build(this);
        }

        void Stag()
        {
            var stone=new Sculpt(chest);
            stone.Loft(Slate,0,8,R(-.159f,.234f,.167f),R(.052f,.195f,.153f),
                R(.338f,.392f,.239f),R(.505f,.251f,.186f));
            stone.Gem(Violet,0,.268f,.226f,.12f,.203f,.106f);
            var mask=new Sculpt(head);
            mask.Loft(Bone,0,8,R(-.112f,.036f,.041f,.215f),R(.047f,.114f,.122f,.121f),
                R(.158f,.177f,.16f,.04f),R(.262f,.122f,.115f,.018f));
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<3;j++)
                {
                    float y=.345f-j*.096f;
                    stone.Rod(Rock,V(s*(.296f-j*.047f),y+.028f,.105f),V(s*.063f,y-.038f,.265f),.09f,.024f);
                }
                mask.Gem(Ink,s*.085f,.098f,.187f,.076f,.062f,.045f);
                mask.Gem(Violet,s*.081f,.102f,.231f,.049f,.027f,.017f);
                var knuckle=V(.344f*s,.348f,-.096f);
                mask.Rod(Ink,V(s*.094f,.179f,0),knuckle,.073f,.047f);
                mask.Rod(Ink,knuckle,V(.541f*s,.577f,-.203f),.05f,0);
                mask.Rod(Violet,V(.21f*s,.264f,-.05f),V(.239f*s,.504f,.029f),.035f,0);
                mask.Rod(Slate,knuckle,V(.364f*s,.618f,-.039f),.037f,0);
                mask.Rod(Ink,knuckle,V(.599f*s,.361f,-.076f),.032f,0);
            }
            stone.Build(this);
            mask.Build(this);
        }

        public void Pose(float speed,float strike,float hit,bool grounded)
        {
            if (!hips) return;
            float dt=Time.deltaTime;
            float time=Time.time+(keeper?2:0);
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(speed/5f),dt*6);
            phase+=dt*(4+stride*7);
            float gait=grounded?stride:0f;
            float step=Mathf.Sin(phase), breath=Mathf.Sin(time*2.8f);
            float windup=Mathf.Sin(Mathf.PI*Mathf.Clamp01(strike/.5f));
            float cast=Mathf.Sin(Mathf.PI*Mathf.Clamp01((strike-.18f)/.82f));
            float reach=1-Mathf.Abs(.48f-strike)/.21f;
            reach=Mathf.SmoothStep(0,1,Mathf.Clamp01(reach));
            float recoil=Mathf.Clamp01(hit);
            hips.localPosition=V(.026f*step*gait,lift+.009f*breath-.052f*gait*step*step-.07f*cast,0);
            hips.localRotation=Quaternion.Euler(0,-9f*step*gait,0);
            chest.localRotation=Quaternion.Euler((spirit?12:0)+stride*9-13*windup+23*cast-17*recoil+breath,
                20*step*gait+41*windup-55*cast,-step*gait*4+4*cast);
            head.localRotation=Quaternion.Euler(-4*stride-2*breath,-9*step*gait-24*windup+31*cast+4*Mathf.Sin(time),0);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float swing=side*step*gait;
                float bend=Mathf.Max(0,-side*Mathf.Cos(phase))*gait;
                float knee=grounded ? 6+58*bend+14*cast : (i==0?42:82);
                float hip=grounded ? -40*swing-knee*.46f : (i==0?8:-73);
                thigh[i].localRotation=Quaternion.Euler(hip,0,side*(spirit?6:3));
                shin[i].localRotation=Quaternion.Euler(knee,0,0);
                foot[i].localRotation=Quaternion.Euler(-(hip+knee)*.8f,0,0);
                float upper=35*swing-6, lower=-24-24*stride;
                if(i==1)
                {
                    upper=keeper?-12:upper*.37f-121*windup-66*cast;
                    lower=keeper?-59:lower-14*windup+17*cast;
                }
                if(spirit) upper-=32*windup+74*cast;
                arm[i].localRotation=Quaternion.Euler(upper,0,side*((spirit?16:10)+16*windup+(grounded?0:32)));
                elbow[i].localRotation=Quaternion.Euler(lower,0,0);
                if(i==1 && prop)
                {
                    prop.localRotation=Quaternion.Euler(-upper-lower+(keeper?0:6-42*windup+66*reach+7*stride),0,keeper?10:2);
                }
                if(tail[i])
                    tail[i].localRotation=Quaternion.Euler(12+stride*37+6*Mathf.Sin(time*5+i),5, -17-12*i+7*Mathf.Sin(time*4+i));
            }
            if(mantle)
                mantle.localRotation=Quaternion.Euler(2+stride*13+2*Mathf.Sin(time*4),0,3*step*gait);
            if(lastHit!=recoil)
            {
                foreach(var pair in palette) pair.Value.SetColor("_EmissionColor",Emission(pair.Key,recoil));
                lastHit=recoil;
            }
        }

        void OnDestroy()
        {
            foreach (var m in generated) if (m) Destroy(m);
            foreach (var m in palette.Values) if (m) Destroy(m);
        }
    }
}

