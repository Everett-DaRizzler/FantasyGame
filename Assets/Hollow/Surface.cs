using System.Collections.Generic;
using UnityEngine;

namespace Hollow
{
    public static class Surface
    {
        static readonly Dictionary<string,Material> cache=new();
        static Texture2D Map(string key)=> Resources.Load<Texture2D>("Surfaces/"+key);
        public static Material Mat(string key){
            if(cache.TryGetValue(key,out var m) && m)return m;
            m=new Material(Resources.Load<Material>("ValleyLit")){name="Lake • "+key,enableInstancing=true};
            m.DisableKeyword("_EMISSION");
            m.SetFloat("_Metallic",key=="iron"?.7f:0);
            m.SetFloat("_Smoothness",key=="iron"?.42f:.23f);
            m.color=key switch{
                "iron"=>new Color(.42f,.46f,.51f),
                "linen"=>new Color(1f,.83f,.59f),
                "rock"=>new Color(.73f,.91f,1f),
                "stone"=>new Color(.84f,.92f,1f),
                _=>Color.white
            };
            {
                m.SetTexture("_BaseMap",Map(key));
                m.SetTexture("_BumpMap",Map(key+"_N"));
                m.EnableKeyword("_NORMALMAP");
                m.SetTextureScale("_BaseMap",Vector2.one*(key=="rock"?.24f:key=="stone"?.46f:.75f));
            }
            return cache[key]=m;
        }
        public static Material Ground(){
            var m=new Material(Resources.Load<Shader>("Fell"));
            foreach(var s in new[]{"grass","rock","cobbles","dirt","floor","alpine","snow"}){
                m.SetTexture("_"+s,Map(s));
                if(s!="alpine")m.SetTexture("_"+s+"N",Map(s+"_N"));
            }
            return m;
        }
        public static Material Masonry(Texture2D palette){
            var m=new Material(Resources.Load<Shader>("Carpentry"));
            m.SetTexture("_BaseMap",palette);
            foreach(var s in new[]{"stone","plaster","wood","roof"}){
                m.SetTexture("_"+s,Map(s));
                m.SetTexture("_"+s+"N",Map(s+"_N"));
            }
            return m;
        }
    }
}
