using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // Wilds owns translation, terrain alignment, timing and damage. This rig moves
    // only the visual skeleton in Appearance space, with +Z along the stride.
    public sealed class BeastMotion : MonoBehaviour
    {
        struct Limb
        {
            public Transform upper, joint;
            public Vector3 pivot;
            public float thigh, shin, thighRest, shinRest, toe, forward, lift;
        }

        readonly Limb[] limbs=new Limb[4];
        Transform body, head, tail;
        Vector3 rest;
        int kind;
        bool upright;
        float size, phase, time, moving, run, previous, recovery, alarm;
        static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));

        public void Init(int kind)
        {
            this.kind=kind;
            upright=kind>=6;
            body=transform.Find("Body");
            head=body.Find("Head");
            tail=body.Find("Tail");
            rest=body.localPosition;
            size=rest.y/(upright?.72f:.77f);
            time=Repeat((GetEntityId().GetHashCode()&65535)*.037f,41);
            phase=Repeat(time,1);
            Bind(0,"FL"); Bind(1,"FR"); Bind(2,"BL"); Bind(3,"BR");
        }

        void OnDisable(){moving=run=alarm=previous=recovery=0;}

        void Bind(int i,string label)
        {
            ref var leg=ref limbs[i];
            leg.upper=body.Find(label);
            leg.pivot=leg.upper.localPosition;
            bool arm=upright&&i<2;
            leg.joint=leg.upper.Find(upright?(arm?"Elbow":"Knee"):label+"_Knee");
            if(arm)return;
            var d=leg.joint.localPosition;
            // Rest offsets to mid-sole from the hock. Small backward stifle
            // offsets are already modelled, so preserve these in the IK solve.
            float sole=size*(upright?.018f:.032f);
            float y=rest.y+leg.pivot.y+d.y-sole;
            float z=size*(upright?.026f:i<2?.034f:kind==4?.22f:.062f);
            leg.toe=d.z+z;
            leg.thigh=Sqrt(d.y*d.y+d.z*d.z);
            leg.shin=Sqrt(y*y+z*z);
            leg.thighRest=Atan2(-d.z,-d.y);
            leg.shinRest=Atan2(-z,y);
        }

        public void Pose(float speed,float windup,float hit,float dt)
        {
            time+=dt;
            moving=MoveTowards(moving,speed>.025f?1:0,dt*7);
            run=MoveTowards(run,Ease(1,3.5f,speed),dt*5);
            if(windup>0||run>.3f||hit>0)alarm=1;
            else alarm=Max(0,alarm-dt*.55f);

            // Accelerate through contact just before the gameplay impact,
            // then settle. Interrupted early attacks never fire the release.
            if(previous>.65f&&windup==0)recovery=1;
            else recovery=Max(0,recovery-dt*(kind==8?2.3f:3.7f));
            previous=windup;
            float strike=Max(Ease(.81f,1,windup),SmoothStep(0,1,recovery));
            float load=Ease(0,.74f,windup)*(1-strike);
            float recoil=hit*Ease(1,.78f,hit);
            float breath=Sin(time*(kind==8?1.62f:kind==4?5:2.57f));
            bool hop=kind==4;
            float stride=size*(upright?Lerp(.58f,.97f,run):
                hop?Lerp(1.28f,3.48f,run):Lerp(1.18f,kind==2?3.12f:2.36f,run));
            phase=Repeat(phase+speed*dt/stride,1);
            float wave=Sin(phase*2*PI)*moving;
            float scan=Sin(time*1.27f)*Ease(-.5f,.4f,Sin(time*.86f))*(1-moving)*(1-alarm);
            float pitch, yaw, drop, lean;
            if(upright){
                pitch=(kind==6?7:kind==8?4:2)+run*6-10*load+17*strike-12*recoil+breath*.7f;
                yaw=(kind==8?3:7)*wave+(kind==8?6:32)*(load-strike)+recoil*9;
                drop=.009f+.003f*breath+.042f*load+.026f*strike;
                lean=.24f*Sin(pitch*Deg2Rad);
                head.localRotation=Quaternion.Euler(-pitch*.66f-9*recoil,16*scan-yaw*.7f,3*scan);
                float swing=Cos(phase*2*PI)*moving;
                Arm(0,swing,load,strike,recoil);
                Arm(1,-swing,load,strike,recoil);
            }else{
                float graze=Ease(.15f,.83f,Sin(time*.73f))*(1-alarm)*(1-moving);
                float dip=kind==1?14:kind==4?34:kind==5?29:kind==2?53:81;
                pitch=(hop?10:kind==1?2:5)*run*wave+5*graze+4*load-5*strike-5*recoil;
                yaw=1.5f*wave;
                drop=.004f+.002f*breath+(kind==4?.018f:kind==1?.043f:.077f)*graze+.074f*load+.04f*strike;
                lean=.15f*strike-.054f*load-.054f*recoil;
                float toss=kind==3?41:kind==1?17:23;
                float nod=graze*(dip+2*Sin(time*8))+breath*1.6f+run*(kind==0?9:17);
                head.localRotation=Quaternion.Euler(nod+load*toss-strike*(kind==5?-13:14)
                    -15*recoil-.57f*pitch,21*scan+7*recoil,6*scan);
                float flick=Ease(.75f,1,Sin(time*1.9f))*Sin(time*15);
                tail.localRotation=Quaternion.Euler((kind==0?48:25)*run+8*flick,
                    (kind==2?21:11)*wave+18*flick,14*flick);
            }
            var turn=Quaternion.Euler(pitch,yaw,0);
            var center=rest+size*new Vector3(upright?.013f*wave:0,-drop,lean);
            int first=upright?2:0;
            float stance=upright?Lerp(.59f,.42f,run):Lerp(hop?.34f:.57f,hop?.16f:.26f,run);
            float flight=1;
            for(int i=first;i<4;i++){
                ref var leg=ref limbs[i];
                // Diagonal trot opens into a staggered gallop. Hare feet
                // push in pairs with a long airborne interval.
                float offset=upright?(i-2)*.5f:hop?(i<2?0:.45f):
                    Lerp(i==0?0:i==1?.5f:i==2?.58f:.08f,
                         i==0?0:i==1?.115f:i==2?.61f:.495f,run);
                float cycle=Repeat(phase+offset,1);
                float swing=Clamp01((cycle-stance)/(1-stance));
                float arc=Sin(PI*swing);
                float travel=cycle<stance?stance*.5f-cycle:stance*(SmoothStep(0,1,swing)-.5f);
                leg.forward=leg.toe+stride*moving*travel;
                leg.lift=size*(upright?.018f:.032f)+size*moving*arc*arc*
                    (upright?.049f+.065f*run:.101f+.112f*run);
                flight=Min(flight,arc);
                var hip=turn*leg.pivot;
                float z=leg.forward+leg.pivot.z-hip.z-center.z;
                float reach=leg.thigh+leg.shin;
                center.y=Min(center.y,leg.lift-hip.y+Sqrt(Max(0,reach*reach-z*z)));
            }
            center.y+=size*moving*flight*(hop?.31f:.105f)*run;
            body.localPosition=center;
            body.localRotation=turn;
            for(int i=first;i<4;i++)Plant(i,center,turn);
        }

        void Plant(int i,Vector3 center,Quaternion turn)
        {
            ref var leg=ref limbs[i];
            var hip=center+turn*leg.pivot;
            float y=hip.y-leg.lift,z=leg.pivot.z+leg.forward-hip.z;
            float a=leg.thigh,b=leg.shin;
            float bend=Acos(Clamp((y*y+z*z-a*a-b*b)/(2*a*b),-1,1));
            if(!upright&&i>=2)bend=-bend;
            float angle=Atan2(-z,y)-Atan2(b*Sin(bend),a+b*Cos(bend));
            leg.upper.localRotation=Quaternion.Inverse(turn)*Quaternion.Euler((angle-leg.thighRest)*Rad2Deg,0,0);
            leg.joint.localRotation=Quaternion.Euler((bend+leg.thighRest-leg.shinRest)*Rad2Deg,0,0);
        }

        void Arm(int i,float swing,float load,float strike,float recoil)
        {
            ref var arm=ref limbs[i];
            float side=i==0?-1:1;
            bool lead=i==1||kind==8;
            float raise=kind==8?133:kind==7?74:102;
            float pitch=7+21*swing+recoil*18;
            pitch=Lerp(pitch,lead?-raise:26,load);
            pitch=Lerp(pitch,lead?-72:31,strike);
            arm.upper.localRotation=Quaternion.Euler(pitch,side*(22*load-18*strike),
                side*(11+load*21+recoil*12));
            arm.joint.localRotation=Quaternion.Euler(-19-run*14-(lead?31:8)*load+12*strike,0,0);
        }
    }
}
