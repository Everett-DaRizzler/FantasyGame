using UnityEngine;
using static Hollow.Valley;
namespace Hollow
{
    // Surveyed destinations used by the world map and travel controller.
    public static class Journey
    {
        public static readonly string[] Names={"South Pass","Fishers’ Wharf","Bell Lane","Thornwater","Hushwood","High Beacon","Honeybirch","The Crown","Mill crossing","Herons’ Cut"};
        public static int Count=>Names.Length;
        public static Vector3 Stop(int index,out float yaw){
            yaw=index switch{0=>20,1=>24,2=>0,3=>0,4=>270,5=>0,6=>-68,7=>171,8=>76,9=>6,_=>0};
            var p=index switch{
                1=>new Vector3(8,1.13f,0),
                2=>At(-16,-15),
                3=>At(Road(HuntZ-20),HuntZ-20),
                4=>At(-648,Valley.Branch(-666)),
                5=>At(Road(BeaconZ),BeaconZ-7),
                6=>At(East(-124),-124),
                7=>At(Ridge(2360),2360),
                8=>At(Channel(MillZ)-46,MillZ),
                9=>new Vector3(2.02f,1.13f,46.5f),
                _=>At(-26,-127)
            };
            return p+Vector3.up*.16f;
        }
        public static string Region(Vector3 p){
            int room=Ward.Room(p);
            if(room>=0)return Furnishings.Title(room);
            if(p.x>-12&&p.x<22&&p.z>=42&&p.z<101)return Names[9];
            if(Mathf.Abs(p.x+16)<4&&p.z> -50&&p.z<43)return Names[2];
            if(p.y>310 || p.z>1830)return Names[7];
            if(p.z< -720)return Names[8];
            if(p.x< -365&&p.z>190)return Names[4];
            if(p.z>1260)return Names[5];
            if(p.x>720&&p.z>660&&p.x<960&&p.z<990)return "Pine Isle";
            if(p.x>600)return p.z<250?Names[6]:"East ridge";
            if(p.z>165)return Names[3];
            if(p.z< -57)return Names[0];
            return p.x>-7?Names[1]:"Embermere";
        }
    }
}
