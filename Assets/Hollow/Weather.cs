using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.InputSystem;

namespace Hollow
{
    /// <summary>Local shower, atmospheric lighting and synthesized valley ambience.</summary>
    public sealed class Weather : MonoBehaviour
    {
        readonly LakeClock clock=new LakeClock(System.Environment.TickCount);
        public bool Storm { get=>clock.Raining; set=>clock.Schedule(value); }
        public float Wet { get; private set; }

        const int Drops = 1050, Ripples = 76, Segments = 30;
        const int QuadCount = Drops + Ripples * Segments;
        readonly Vector3[] points = new Vector3[QuadCount * 4];
        readonly Vector3[] starts = new Vector3[Drops + Ripples];
        readonly float[] phases = new float[Drops + Ripples];
        readonly float[] spread = new float[Ripples];
        readonly Vector3[] circle = new Vector3[Segments + 1];
        readonly System.Random random = new System.Random(7731);
        Transform hero;
        Light sun;
        Mesh rain;
        MeshRenderer shower;
        Material mist;
        AudioSource wind, lake, patter;
        float lakeWeight, sampleTimer;

        public void Init(Transform player, Light sun)
        {
            hero = player;
            this.sun = sun;
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            ApplyLight(0,true);
            gameObject.AddComponent<Atmosphere>();
            MakeShower();
            wind = MakeLoop("Wind in the pass", 0);
            lake = MakeLoop("Water on shingle", 1);
            patter = MakeLoop("Rain on leaves", 2);
        }

        void Update()
        {
            if (!hero) return;
            float dt = Time.deltaTime;
            if(dt>0 && Keyboard.current?.nKey.wasPressedThisFrame==true)
                clock.SetTime(Hour>=6&&Hour<18?0f:8.2f);
            clock.Tick(dt);
            Wet = Mathf.MoveTowards(Wet, Storm ? 1f : 0f, dt * 0.25f);
            ApplyLight(dt,false);
            shower.enabled = Wet > 0f;
            if (Wet > 0f) AnimateRain(dt);

            // Weight lapping sounds by sampling the shore, independent of lake shape.
            sampleTimer -= dt;
            if (sampleTimer <= 0f)
            {
                sampleTimer = 0.45f;
                lakeWeight = 0f;
                for (int i = 0; i < Segments; i+=3)
                {
                    Vector3 p = hero.position + circle[i] * 14f;
                    if (Valley.Height(p.x, p.z) < 0f) lakeWeight += 0.25f;
                }
                lakeWeight = Mathf.Clamp01(lakeWeight) * Mathf.InverseLerp(14f, 1f, hero.position.y);
            }
            wind.volume = 0.12f + Wet * 0.05f;
            lake.volume = Mathf.MoveTowards(lake.volume, lakeWeight * 0.14f, dt * 0.075f);
            patter.volume = Wet * (Ward.Room(hero.position)>=0?.049f:.13f);
        }

        // Thirty minutes of daylight, then thirty minutes of night. SetNight snaps for capture tools, N fades between stops.
        public static float Night { get; private set; }
        public float Hour=>clock.Hour;
        float azimuth, elevation;

        static float Smooth(float lo,float hi,float x) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,x));
        static float Zone(Vector3 p,float x,float z,float inner,float outer) =>
            1f-Smooth(inner,outer,new Vector2(p.x-x,p.z-z).magnitude);

        public void Dawn(){
            clock.SetTime(6);
            ApplyLight(0,true);
        }

        public void SetNight(bool night)
        {
            clock.SetTime(night?0:8.2f);
            if (hero) ApplyLight(0,true);
        }

        void ApplyLight(float dt,bool snap)
        {
            float phase = Hour * Mathf.PI / 12f;
            float height = -Mathf.Cos(phase);
            float target = 1f-Smooth(-.115f,.115f,height);
            Night = snap ? target : Mathf.MoveTowards(Night,target,dt*.34f);
            float dusk = 1f-Smooth(.01f,.68f,Mathf.Abs(height));
            float el = 9 + Mathf.Max(0,height)*44 + target*23;
            float yaw = -90-((Hour+18)%24)*15;
            // A separate moon track keeps light on the snow after dark.
            if (Hour < 6 || Hour >= 18) yaw = -90-((Hour+6)%24)*15;
            elevation = snap ? el : Mathf.MoveTowards(elevation,el,dt*10);
            azimuth = snap ? yaw : Mathf.MoveTowardsAngle(azimuth,yaw,dt*26);
            sun.transform.rotation=Quaternion.Euler(elevation,azimuth,0);
            Vector3 p=hero.position;
            float high=Smooth(80,235,p.y);
            float wood=Zone(p,-620,840,160,520)*(1-high*.35f);
            float trail=Zone(p,-160,460,100,300)*(1-high);
            float basin=1-Smooth(10,95,p.y);
            float coast=Zone(p,435,400,680,1150);
            float local=Mathf.Max(wood,trail*.46f);
            float cloud=Mathf.Max(Wet,.83f*local);
            float overcast=Mathf.Max(cloud,.44f*dusk);
            float dark=Night;
            Color moon=new(.50f,.65f,.89f);
            Color warmth=Color.Lerp(new Color(1f,.919f,.812f),new Color(1,.55f,.26f),dusk);
            sun.color=Color.Lerp(Color.Lerp(warmth,new Color(.77f,.85f,1),cloud),moon,dark);
            sun.intensity=Mathf.Lerp(2.62f-cloud*2.05f,.105f-cloud*.069f,dark)*(1-.52f*dusk);
            sun.shadowStrength = Mathf.Lerp(.96f,.47f,overcast);
            RenderSettings.ambientSkyColor=Color.Lerp(Color.Lerp(new Color(.57f,.728f,.935f),new Color(.50f,.57f,.65f),overcast),new Color(.135f,.18f,.24f),dark);
            RenderSettings.ambientEquatorColor=Color.Lerp(Color.Lerp(new Color(.425f,.493f,.57f),new Color(.30f,.37f,.43f),overcast),new Color(.092f,.116f,.157f),dark);
            RenderSettings.ambientGroundColor=Color.Lerp(new Color(.308f,.286f,.259f),new Color(.06f,.075f,.089f),dark);

            Color haze=Color.Lerp(new Color(.55f,.702f,.82f),new Color(.90f,.62f,.435f),dusk);
            haze=Color.Lerp(haze,new Color(.432f,.506f,.567f),cloud);
            float blanket=basin*Mathf.Lerp(.43f,1f,coast);
            var nocturne=Color.Lerp(new Color(.115f,.163f,.224f),new Color(.164f,.205f,.261f),blanket);
            RenderSettings.fogColor=Color.Lerp(haze,nocturne,dark);
            float density=Mathf.Lerp(.000208f,.000126f,high)+.0016f*Wet+.022f*wood+.0055f*trail;
            // The mist rolls in after sunset and lifts by first light.
            density+=Smooth(.48f,1f,dark)*(.00019f+.052f*blanket);
            RenderSettings.fogDensity=density;
            Shader.SetGlobalFloat("_Night",dark);
            Shader.SetGlobalFloat("_HollowRain", Wet);
            Shader.SetGlobalFloat("_HollowDusk",dusk);
            Shader.SetGlobalFloat("_HollowCloud",cloud);
            Shader.SetGlobalFloat("_HollowHaze",Smooth(.001f,.014f,density));
            Shader.SetGlobalVector("_HollowSun",-sun.transform.forward);
        }

        void MakeShower()
        {
            // A single dynamic mesh, centered on the player with world-anchored impacts.
            rain = new Mesh { name = "Rain and splashes" };
            rain.MarkDynamic();
            rain.vertices = points;
            var indices = new int[QuadCount * 6];
            for (int q = 0; q < QuadCount; q++)
            {
                int i = q * 6, v = q * 4;
                indices[i] = indices[i+3] = v;
                indices[i+1] = v+1;
                indices[i+2] = indices[i+4] = v+2;
                indices[i+5] = v+3;
            }
            rain.triangles = indices;
            rain.bounds = new Bounds(Vector3.zero, Vector3.one * 58f);
            for (int i = 0; i <= Segments; i++)
                circle[i] = Quaternion.Euler(0, 360f * i / Segments, 0) * Vector3.forward;
            for (int i = 0; i < phases.Length; i++) phases[i] = 1f + Unit();

            mist = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mist.SetFloat("_Surface", 1);
            mist.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mist.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mist.SetFloat("_ZWrite", 0);
            mist.SetFloat("_Cull", (float)CullMode.Off);
            mist.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mist.renderQueue = (int)RenderQueue.Transparent + 5;
            gameObject.AddComponent<MeshFilter>().sharedMesh = rain;
            shower = gameObject.AddComponent<MeshRenderer>();
            shower.sharedMaterial = mist;
            shower.shadowCastingMode = ShadowCastingMode.Off;
            shower.receiveShadows = false;
            shower.enabled = false;
        }

        float Unit() => (float)random.NextDouble();

        void AnimateRain(float dt)
        {
            Vector3 center = hero.position;
            transform.position = center;
            mist.SetColor("_BaseColor", Color.Lerp(new Color(.75f,.88f,1f,.24f * Wet),new Color(.26f,.31f,.35f,.15f*Wet),Night));
            Camera camera = Camera.main;
            Vector3 halfWidth = (camera ? camera.transform.right : Vector3.right) * .0065f;
            Vector3 fall = new Vector3(2.1f, -13.5f, 0.9f);
            for (int i = 0; i < starts.Length; i++)
            {
                bool streak = i < Drops;
                float t = phases[i] + dt * (streak ? 1f : 2.7f);
                if (t >= 1f)
                {
                    t %= 1f;
                    float range = streak ? 15f : 10f;
                    Vector3 p = center + new Vector3((2*Unit()-1)*range, 0, (2*Unit()-1)*range);
                    if(streak)p.y=center.y+10f;
                    else {
                        float y=Valley.Height(p.x,p.z);
                        float dx=Valley.Height(p.x+.18f,p.z)-y;
                        float dz=Valley.Height(p.x,p.z+.18f)-y;
                        // Water and level saturated ground hold a ripple. Banks shed brief pin splashes.
                        float level=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.006f,.023f,Mathf.Sqrt(dx*dx+dz*dz)));
                        spread[i-Drops]=y<=0?1:level*Wet*Wet*.69f;
                        p.y=Mathf.Max(0,y)+.012f;
                    }
                    starts[i] = p;
                }
                phases[i] = t;
                Vector3 a = starts[i] - center;
                if (streak)
                {
                    int k = i * 4;
                    a += fall * t;
                    if(Ward.Covered(a+center)){
                        points[k]=points[k+1]=points[k+2]=points[k+3]=Vector3.zero;
                        continue;
                    }
                    Vector3 b = a + fall * (.013f + (i % 5) * .003f);
                    points[k] = a - halfWidth;
                    points[k+1] = a + halfWidth;
                    points[k+2] = b + halfWidth;
                    points[k+3] = b - halfWidth;
                }
                else
                {
                    if(Ward.Covered(starts[i])){
                        int start=(Drops+(i-Drops)*Segments)*4;
                        System.Array.Clear(points,start,Segments*4);
                        continue;
                    }
                    float pool=spread[i-Drops];
                    float radius=.005f+(.014f+pool*.109f)*t;
                    float edge=radius+(.005f+.005f*pool)*(1f-t);
                    a.y+=.024f*(1-pool)*Mathf.Sin(t*Mathf.PI);
                    for (int j = 0; j < Segments; j++)
                    {
                        int k = (Drops + (i - Drops) * Segments + j) * 4;
                        points[k] = a + circle[j] * radius;
                        points[k+1] = a + circle[j] * edge;
                        points[k+2] = a + circle[j+1] * edge;
                        points[k+3] = a + circle[j+1] * radius;
                    }
                }
            }
            rain.vertices = points;
        }

        AudioSource MakeLoop(string label, int layer)
        {
            const int hz = 22050;
            int length = (6 + layer) * hz;
            var samples = new float[length];
            float low = 0, mid = 0, rumble = 0, droplet = 0;
            for (int i = 0; i < length; i++)
            {
                float noise = Unit() * 2f - 1f;
                low += .028f * (noise - low);
                mid += .32f * (noise - mid);
                rumble += .006f * (low - rumble);
                if (layer == 2) droplet = Unit() < .003f ? Unit() : droplet * .992f;
                float swell = .62f + .26f * Mathf.Sin(i * .000103f) + .12f * Mathf.Sin(i * .000285f);
                float sample = layer == 0 ? (low - rumble) * 2.5f * swell :
                    layer == 1 ? (mid - low) * swell * swell : noise * (.15f + droplet * .45f);
                float fade = Mathf.Clamp01(Mathf.Min(i, length - i - 1) / 1600f);
                samples[i] = Mathf.Clamp(sample * fade, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(label, length, 1, hz, false);
            clip.SetData(samples, 0);
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = 0;
            source.loop = true;
            source.Play();
            return source;
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_HollowRain", 0f);
            Night = 0;
            Shader.SetGlobalFloat("_Night", 0f);
            if (rain) Destroy(rain);
            if (mist) Destroy(mist);
            if (wind) Destroy(wind.clip);
            if (lake) Destroy(lake.clip);
            if (patter) Destroy(patter.clip);
        }
    }
}
