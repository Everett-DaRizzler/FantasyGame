using UnityEngine;

namespace Hollow
{
    // The ferry remains moored across the lake until the keeper's light returns.
    public sealed class Crossing : MonoBehaviour
    {
        Transform ferry, brassSun;
        Light glow;
        float progress;
        Material wood, canvas, gilt;
        public void Init(){
            wood=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.29f,.13f,.07f)};
            canvas=new Material(wood){color=new Color(.09f,.56f,.41f)};
            gilt=new Material(wood){color=new Color(1,.62f,.15f)};
            gilt.EnableKeyword("_EMISSION");
            gilt.SetColor("_EmissionColor",new Color(2.4f,.86f,.13f));
            ferry=new GameObject("Last ferry").transform;
            for(int i=-2;i<=2;i++){
                float s=1-.10f*i*i;
                Part(ferry,PrimitiveType.Cube,new Vector3(0,.19f+.045f*i*i,i),new Vector3(1.86f*s,.69f,1.02f),wood);
                for(int side=-1;side<=1;side+=2)
                    Part(ferry,PrimitiveType.Cube,new Vector3(side*.88f*s,.61f+.045f*i*i,i),new Vector3(.12f,.18f,1.04f),wood);
            }
            Part(ferry,PrimitiveType.Cylinder,new Vector3(0,2.85f,0),new Vector3(.12f,2.6f,.12f),wood);
            Part(ferry,PrimitiveType.Cube,new Vector3(0,5,0),new Vector3(3.4f,.095f,.1f),wood);
            for(int i=0;i<12;i++){
                float curve=Mathf.Sin(i*Mathf.PI/11);
                Part(ferry,PrimitiveType.Cube,new Vector3(0,4.8f-.284f*i,.42f*curve),new Vector3(3-.43f*curve,.307f,.12f),i==1||i==10?gilt:canvas);
            }
            Part(ferry,PrimitiveType.Sphere,new Vector3(0,1,2),Vector3.one*.28f,gilt);
            brassSun=new GameObject("Brass Sun").transform;
            Part(brassSun,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.18f,gilt);
            for(int i=0;i<8;i++){
                var r=Quaternion.Euler(0,0,i*45);
                Part(brassSun,PrimitiveType.Cube,r*Vector3.up*.155f,new Vector3(.026f,i%2==0?.13f:.073f,.026f),gilt).rotation=r;
            }
            glow=brassSun.gameObject.AddComponent<Light>();
            glow.range=4;glow.intensity=2.5f;glow.color=new Color(1,.57f,.19f);
            brassSun.gameObject.SetActive(false);
        }
        Transform Part(Transform parent,PrimitiveType shape,Vector3 local,Vector3 scale,Material material){
            var part=GameObject.CreatePrimitive(shape);
            part.GetComponent<Collider>().enabled=false;
            part.transform.SetParent(parent,false);
            part.transform.localPosition=local;part.transform.localScale=scale;
            part.GetComponent<Renderer>().sharedMaterial=material;
            return part.transform;
        }
        public void Sail(bool lit,bool reward,Transform player,Camera cam){
            float t=Time.time;
            progress=lit?Mathf.MoveTowards(progress,1,Time.deltaTime/19f):0;
            ferry.position=Vector3.Lerp(new Vector3(23,0,34),new Vector3(1,0,13),Mathf.SmoothStep(0,1,progress))+Vector3.up*(.048f*Mathf.Sin(t*1.65f));
            ferry.rotation=Quaternion.Euler(Mathf.Sin(t*.83f),223+Mathf.Sin(t*.41f)*3,2*Mathf.Sin(t*.71f));
            if(brassSun.gameObject.activeSelf!=reward)brassSun.gameObject.SetActive(reward);
            if(!reward)return;
            brassSun.position=player.position+cam.transform.right*.84f+Vector3.up*(1.7f+.13f*Mathf.Sin(t*2.2f));
            brassSun.rotation=cam.transform.rotation*Quaternion.Euler(0,0,t*30);
        }
    }
}
