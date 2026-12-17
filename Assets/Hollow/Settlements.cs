using UnityEngine;
using static Hollow.Valley;
using static UnityEngine.Mathf;

namespace Hollow
{
    public static class Settlements
    {
        public static void Build(){
            foreach(var b in Ward.Lots)Hamlet.House(b.center,b.yaw,b.id);
            Hamlet.Tower(At(-24,8),10);
            Hamlet.Tower(At(East(415)+13,415),-55);
            Hamlet.Shrine(At(Road(BeaconZ),BeaconZ),0);
            foreach(float z in new float[]{-125,-104,-83,-62,-39,-26,-14,4,14,27,40,55}){
                float x=Road(z)+(z<-50?3.4f:-3.15f);
                if(!Ward.Near(x,z,.44f))Hamlet.Lantern(At(x,z));
            }
            for(float z=74;z<BeaconZ;z+=46)
                if(Abs(z-HuntZ)>18&&!Ward.Near(Road(z)+4,z,.6f))Hamlet.Lantern(At(Road(z)+4,z));
            for(float z=-139;z<-65;z+=3.2f)
                Hamlet.Fence(At(Road(z)-4,z),At(Road(z+3.2f)-4,z+3.2f));

            Market.Build(); Bankwork.Verges(); Bankwork.Arch(); Bankwork.Timber(MillZ,40);
            Bankwork.Timber(NorthZ,22);
            // Narrow paddocks and old drovers' fences at the tree line.
            for(int row=0;row<3;row++){
                for(int j=0;j<20;j++){
                    float x=-46-j*3.6f,z=-59-row*9+j*.67f;
                    Hamlet.Fence(At(x,z),At(x-3.6f,z+.67f));
                }
            }
        }
    }
}
