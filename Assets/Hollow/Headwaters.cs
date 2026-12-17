using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // The channel profile is shared with the terrain so the torrent runs downhill
    // all the way from the glacial bowl, with two fast drops into the north inlet.
    static class Headwaters
    {
        const int Toe=1590, Source=2140;
        static float S(float a,float b,float z)=>SmoothStep(0,1,InverseLerp(a,b,z));
        public static float Level(float z)=>32*S(1602,1621,z)+41*S(1688,1716,z)
            +137*S(1719,2080,z);
        public static float Breadth(float z)=>8+54*S(1990,2070,z)*(1-S(2085,Source,z))+2*Sin(z*.052f);
        public static float Bed(float x,float z,float h){
            if(z<Toe||z>Source+50)return h;
            float d=Abs(x-Valley.Channel(z)),r=Breadth(z);
            float cut=Level(z)-2.4f+6*S(r-3,r+5,d);
            return Lerp(h,cut,S(Toe,1601,z)*(1-S(Source-8,Source+50,z))*(1-S(r+5,r+39,d)));
        }
        public static void Build(){
            const int cols=12, rows=Source-Toe;
            var v=new Vector3[(cols+1)*(rows+1)];
            var t=new int[rows*cols*6];var uv=new Vector2[v.Length];int k=0;
            for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                int a=j*(cols+1)+i;
                float u=(float)i/cols,z=Toe+j;
                float x=Valley.Channel(z)+(u*2-1)*(Breadth(z)+5);
                v[a]=new(x,.08f+Level(z),z);
                uv[a]=new Vector2(u,z+Level(z));
                if(j*i==0)continue;
                t[k++]=a-cols-2;t[k++]=a-1;t[k++]=a;
                t[k++]=a-cols-2;t[k++]=a;t[k++]=a-cols-1;
            }
            var m=new Mesh{name="Meltwater Falls",vertices=v,uv=uv,triangles=t};m.RecalculateNormals();
            var g=new GameObject("Crown tarn and cascades");
            g.AddComponent<MeshFilter>().sharedMesh=m;
            var r=g.AddComponent<MeshRenderer>();
            r.sharedMaterial=new Material(Resources.Load<Shader>("Torrent"));
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
