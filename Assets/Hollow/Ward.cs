using UnityEngine;
using static UnityEngine.Mathf;
using static Hollow.Valley;

namespace Hollow
{
    // Surveyed lots. Front is local -Z. The ground, camera, people, rain
    // and foliage all use the same thresholds as the actual buildings.
    public static class Ward
    {
        public readonly struct Lot
        {
            public readonly Vector3 center;
            public readonly float yaw;
            public readonly int id;
            readonly float sin,cos;
            public Lot(int number,float x,float z,float orientation,float height=1.16f){
                id=number;yaw=orientation;
                center=new Vector3(x,height,z);
                sin=Sin(yaw*Deg2Rad);cos=Cos(yaw*Deg2Rad);
            }
            public Vector3 World(float x,float z)=>center+new Vector3(x*cos+z*sin,0,z*cos-x*sin);
            public Vector2 Local(float x,float z){
                x-=center.x; z-=center.z;
                return new Vector2(x*cos-z*sin,z*cos+x*sin);
            }
        }

        static readonly float mill=Channel(MillZ);
        public static readonly Lot[] Lots={
            new(0,-24,-20,-90), new(1,-24,-32,-86),
            new(2,-9,-20,90), new(3,-9,-9,89),
            new(4,-24,20,-92), new(5,-9,12,92),
            new(6,-24,33,-81), new(7,-9,-33,86),
            new(8,17,49,90), new(9,-9,26,86),
            new(10,-24,-45,-96), new(11,-8,60,-90),
            new(12,-9,-46,-87), new(13,-9,38,94), new(14,-8,49,-90),
            new(15,-8,71,-90), new(16,-8,82,-90),
            new(17,17,60,90), new(18,17,71,90), new(19,17,82,90),
            new(20,7,94,0), new(21,-24,46,-83),
            new(22,-38,-44,-79,2.48f), new(23,-38,-30,-84,2.48f),
            new(24,-38,-16,-90,2.48f), new(25,-38,0,90,2.48f),
            new(26,-38,14,-90,2.48f), new(27,-38,28,-95,2.48f),
            new(28,-38,43,78,2.48f),
            new(29,-53,-47,-93,4.08f), new(30,-53,-34,-97,4.08f),
            new(31,-53,-20,-90,4.08f), new(32,-53,-7,-76,4.08f),
            new(33,-53,7,-92,4.08f), new(34,-53,22,-81,4.08f),
            new(35,-53,37,-98,4.08f), new(36,-53,49,0,4.08f),
            new(37,-68,-39,-74,5.62f), new(38,-68,-23,-85,5.62f),
            new(39,-68,-9,-95,5.62f), new(40,-68,8,-80,5.62f),
            new(41,-68,25,-94,5.62f), new(42,-68,41,-90,5.62f),
            new(43,mill-52,MillZ+17,0,3.09f), new(44,mill-65,MillZ+17,0,3.09f),
            new(45,mill-79,MillZ+17,0,3.09f),new(90,mill-33.93f,MillZ+8,90,1.65f)
        };

        static float Blend(float lo,float hi,float x)=>SmoothStep(0,1,InverseLerp(lo,hi,x));
        public static float Grade(float x,float z,float h){
            if(z> -67&&z<119&&x> -92&&x<65){
                float terrace=1.10f+1.32f*Blend(29,33,-x)+1.60f*Blend(43,48,-x)+1.54f*Blend(58,63,-x);
                float town=Blend(-90,-74,x)*Blend(-66,-53,z)*(1-Blend(56,75,z))*(1-Blend(-2,-.4f,x));
                h=Lerp(h,terrace,town);
                float quay=Blend(-18,-13,x)*(1-Blend(34,61,x))*Blend(39,47,z)*(1-Blend(102,118,z));
                h=Lerp(h,Lerp(1.10f,-3,Blend(-2,.6f,x)),quay);
            }
            if(z>=MillZ-2 && z<MillZ+36){
                float d=mill-x;
                float bank=Blend(27,30,d)*(1-Blend(46,53,d))*Blend(-2,2,z-MillZ)*(1-Blend(14,23,z-MillZ));
                h=Lerp(h,1.58f,bank);
                h=Lerp(h,3.01f,Blend(40,46,d)*(1-Blend(86,97,d))*Blend(3,10,z-MillZ)*(1-Blend(24,36,z-MillZ)));
            }
            return h;
        }

        public static bool Near(float x,float z,float gap){
            if((z< -62||z>108||x< -82||x>31)&&(Abs(z-MillZ)>34||Abs(x-mill)>98))return false;
            foreach(var b in Lots){
                if(Abs(x-b.center.x)>6+gap||Abs(z-b.center.z)>6+gap)continue;
                var p=b.Local(x,z);
                if(Abs(p.x)<3.45f+gap && Abs(p.y)<3.3f+gap)return true;
                if(Abs(p.x)<1.48f+gap && p.y<0 && p.y> -5.7f-gap)return true;
            }
            return false;
        }

        public static bool Covered(Vector3 point){
            if((point.z< -60||point.z>105||point.x< -80||point.x>30)&&Abs(point.z-MillZ)>32)return false;
            foreach(var b in Lots){
                float y=point.y-b.center.y;
                if(y>8||Abs(point.x-b.center.x)>5||Abs(point.z-b.center.z)>5)continue;
                var q=b.Local(point.x,point.z);
                if(Abs(q.x)<3.59f&&Abs(q.y)<3.5f&&y<7.4f-Abs(q.x)*.94f)return true;
            }
            return false;
        }

        public static int Room(Vector3 point,float margin=0){
            foreach(var b in Lots){
                float y=point.y-b.center.y;
                if(y<-.38f||y>3.26f || Abs(point.x-b.center.x)>5+margin||Abs(point.z-b.center.z)>5+margin)continue;
                Vector2 p=b.Local(point.x,point.z);
                if(Abs(p.x)<3.16f+margin&&Abs(p.y)<3+margin)return b.id;
            }
            return -1;
        }
    }
}
