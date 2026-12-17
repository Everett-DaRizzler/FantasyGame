using UnityEngine;
using static Hollow.Valley;

namespace Hollow
{
    public static class WildSites
    {
        public readonly struct Site
        {
            public readonly int kind;
            public readonly Vector3 point;
            public Site(int kind,float x,float z){
                this.kind=kind;
                point=At(x,z);
            }
        }

        const int Deer=0, Boar=1, Fox=2, Ibex=3, Hare=4, Wolf=5;
        const int WoodlandFoe=6, RiverFoe=7, MountainFoe=8;
        public static readonly Site[] All;

        static Site Fir(int kind,float x,float offset)=>new(kind,x,Branch(x)+offset);
        static Site Birch(int kind,float z,float offset)=>new(kind,East(z)+offset,z);
        static Site Alpine(int kind,float z,float offset)=>new(kind,Ridge(z)+offset,z);
        static Site Mill(float dx,float offset){
            float x=Channel(MillZ)+dx;
            return new Site(RiverFoe,x,CrossingPath(x,MillZ)+offset);
        }

        // First accessed by Wilds after Valley.Build has sampled the terrain.
        static WildSites(){
            var birch=Journey.Stop(6,out float yaw);
            var view=Quaternion.Euler(0,yaw,0);
            var doe=birch+view*new Vector3(2.6f,0,12);
            var fox=birch+view*new Vector3(-2.9f,0,7);
            All=new Site[]{
                // Hushwood. The near bank ends only 7.5 m ahead of the traveler.
                // Keep the deer left of the parapet and out of the stream.
                Fir(Deer,-654.5f,-2f),
                Fir(WoodlandFoe,-686,1.5f),
                Fir(Fox,-631,-2),
                Fir(Boar,-617,3),
                Fir(Deer,-570,2), Fir(Deer,-564,-3),
                Fir(WoodlandFoe,-530,-2),
                Fir(Boar,-486,2), Fir(Fox,-445,-3),
                Fir(Deer,-411,3), Fir(WoodlandFoe,-377,1),
                Fir(Boar,-326,-2), Fir(Deer,-292,3),

                // West shore clearings, leaving Thornwater and the beacon quiet.
                new(Deer,Road(254)+3,254), new(Fox,Road(289)-2,289),
                new(Boar,Road(353)+3,353), new(Deer,Road(622)-2,622),
                new(WoodlandFoe,Road(736)+2,736), new(Fox,Road(918)-3,918),
                new(Deer,Road(1120)+3,1120),

                // Honeybirch. The lake overlook opens west, across the trail.
                new(Deer,doe.x,doe.z), new(Fox,fox.x,fox.z),
                Birch(Boar,-142,2), Birch(WoodlandFoe,-91,1),
                Birch(Deer,-55,-3), Birch(Deer,-49,2),
                Birch(Boar,37,3), Birch(Fox,104,-3),
                Birch(WoodlandFoe,178,-2), Birch(Deer,228,3),
                Birch(Fox,-206,-2), Birch(Boar,-316,3),
                Birch(Deer,-448,2), Birch(WoodlandFoe,-533,-1),

                // Mill road, beyond both ends of the 80 m timber deck.
                Mill(52,-1.5f), Mill(-99,-1), Mill(149,2),
                new(RiverFoe,Channel(NorthZ)-36,NorthZ-1),
                new(RiverFoe,Channel(NorthZ)+50,NorthZ+1),

                // Follow the graded pass east of the tarn. The Crown stop
                // looks south, downhill at 0.56 m of drop per metre.
                Alpine(Ibex,1870,3), Alpine(Hare,1916,-3),
                Alpine(Wolf,1962,2), Alpine(MountainFoe,2022,-1),
                Alpine(Ibex,2079,3), Alpine(Hare,2104,4),
                Alpine(Wolf,2155,-2), Alpine(MountainFoe,2210,1),
                Alpine(Hare,2254,-2), Alpine(Ibex,2284,4),
                Alpine(MountainFoe,2329,-2),
                Alpine(Ibex,2346,-1), Alpine(Hare,2351,-6),
                Alpine(Wolf,2391,2), Alpine(Ibex,2426,-3),
                Alpine(Hare,2432,3), Alpine(MountainFoe,2483,-2),
                Alpine(Wolf,2545,2), Alpine(Ibex,2592,-4)
            };
        }
    }
}
