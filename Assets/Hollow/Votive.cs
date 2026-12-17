using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Hollow
{
    // The petals and the beacon share the same cupped profile. The root is also the interaction target.
    static class Votive
    {
        static void Whorl(Transform parent,Material material,int count,float offset,float reach,float lift,float width,float twist,bool glass){
            const int rows=16, cols=9;
            var verts=new List<Vector3>();
            var uv=new List<Vector2>();
            var faces=new List<int>();
            for(int petal=0;petal<count;petal++){
                var q=Quaternion.Euler(0,petal*360f/count+twist,0);
                for(int side=-1;side<=1;side+=2)
                for(int j=0;j<=rows;j++){
                    float u=(float)j/rows,s=Max(0,Sin(PI*u));
                    for(int i=0;i<=cols;i++){
                        float v=(float)i/cols*2-1;
                        float r=reach*(glass?Pow(s,.78f):u);
                        float breadth=width*Pow(s,.86f);
                        float curl=glass?0:Sin(PI*u*.88f)*.048f+v*v*breadth*.45f;
                        float y=offset+lift*u+curl+side*.001f;
                        int k=verts.Count;
                        verts.Add(q*new Vector3(v*breadth,y,r+(glass?.024f*(1-v*v)*s:0)));
                        uv.Add(new Vector2(v*.12f,u));
                        if(i*j==0)continue;
                        int a=k-cols-2,b=k-1,d=k-cols-1;
                        faces.Add(a);faces.Add(side>0?b:d);faces.Add(k);
                        faces.Add(a);faces.Add(k);faces.Add(side>0?d:b);
                    }
                }
            }
            var mesh=new Mesh{name=glass?"Fluted glass":"Starbloom"};
            mesh.SetVertices(verts);mesh.SetUVs(0,uv);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();mesh.RecalculateTangents();
            var g=new GameObject(mesh.name);
            g.transform.SetParent(parent,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            g.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        public static void Beacon(Transform parent,Material glass){
            glass.SetFloat("_Smoothness",.89f);
            glass.SetFloat("_Metallic",.21f);
            Whorl(parent,glass,12,1.14f,.204f,.8f,.072f,0,true);
        }
        public static void Flower(Transform parent,Material light){
            var leaf=new Material(Surface.Mat("grass")){color=new Color(.22f,.56f,.28f)};
            var flower=new Material(light){color=new Color(.24f,.69f,.63f)};
            flower.SetColor("_EmissionColor",new Color(.026f,.52f,.41f));
            var heart=new Material(light){color=new Color(1,.87f,.44f)};
            heart.SetColor("_EmissionColor",new Color(1.08f,.74f,.33f));
            Whorl(parent,leaf,13,-.03f,.37f,.06f,.057f,17,false);
            Whorl(parent,leaf,7,0,.234f,.267f,.04f,13,false);
            Whorl(parent,leaf,6,-.015f,.018f,.395f,.018f,0,false);
            Whorl(parent,flower,9,.361f,.192f,.05f,.054f,0,false);
            Whorl(parent,flower,7,.363f,.126f,.123f,.047f,26,false);
            Whorl(parent,heart,13,.368f,.044f,.124f,.007f,3,false);
        }
    }
}
