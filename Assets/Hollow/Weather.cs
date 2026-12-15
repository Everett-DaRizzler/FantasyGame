using UnityEngine;
using UnityEngine.Rendering;

namespace Hollow
{
    /// <summary>Local shower, atmospheric lighting and synthesized valley ambience.</summary>
    public sealed class Weather : MonoBehaviour
    {
        public bool Storm { get; set; }
        public float Wet { get; private set; }

        const int Drops = 1050, Ripples = 76, Segments = 10;
        const int QuadCount = Drops + Ripples * Segments;
        readonly Vector3[] points = new Vector3[QuadCount * 4];
        readonly Vector3[] starts = new Vector3[Drops + Ripples];
        readonly float[] phases = new float[Drops + Ripples];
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
            Atmosphere();
            MakeShower();
            wind = MakeLoop("Wind in the pass", 0);
            lake = MakeLoop("Water on shingle", 1);
            patter = MakeLoop("Rain on leaves", 2);
        }

        void Update()
        {
            if (!hero) return;
            float dt = Time.deltaTime;
            float previous = Wet;
            Wet = Mathf.MoveTowards(Wet, Storm ? 1f : 0f, dt * 0.25f);
            if (previous != Wet) Atmosphere();
            shower.enabled = Wet > 0f;
            if (Wet > 0f) AnimateRain(dt);

            // Weight lapping sounds by sampling the shore, independent of lake shape.
            sampleTimer -= dt;
            if (sampleTimer <= 0f)
            {
                sampleTimer = 0.45f;
                lakeWeight = 0f;
                for (int i = 0; i < Segments; i++)
                {
                    Vector3 p = hero.position + circle[i] * 14f;
                    if (Valley.Height(p.x, p.z) < 0f) lakeWeight += 0.25f;
                }
                lakeWeight = Mathf.Clamp01(lakeWeight) * Mathf.InverseLerp(14f, 1f, hero.position.y);
            }
            wind.volume = 0.12f + Wet * 0.05f;
            lake.volume = Mathf.MoveTowards(lake.volume, lakeWeight * 0.14f, dt * 0.075f);
            patter.volume = Wet * 0.13f;
        }

        void Atmosphere()
        {
            Shader.SetGlobalFloat("_HollowRain", Wet);
            sun.color = Color.Lerp(new Color(1f, .90f, .73f), new Color(.77f, .85f, 1f), Wet);
            sun.intensity = Mathf.Lerp(1.32f, .65f, Wet);
            sun.shadowStrength = Mathf.Lerp(.86f, .36f, Wet);
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(.66f,.78f,.97f), new Color(.53f,.63f,.76f), Wet);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.60f,.64f,.69f), new Color(.42f,.50f,.61f), Wet);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.42f,.37f,.32f), new Color(.28f,.30f,.34f), Wet);
            RenderSettings.fogColor = Color.Lerp(new Color(.74f,.84f,.92f), new Color(.44f,.54f,.64f), Wet);
            RenderSettings.fogDensity = Mathf.Lerp(.0035f, .010f, Wet);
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
            mist.SetColor("_BaseColor", new Color(.75f,.88f,1f,.28f * Wet));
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
                    p.y = streak ? center.y + 10f : Mathf.Max(0f, Valley.Height(p.x, p.z)) + .044f;
                    starts[i] = p;
                }
                phases[i] = t;
                Vector3 a = starts[i] - center;
                if (streak)
                {
                    int k = i * 4;
                    a += fall * t;
                    Vector3 b = a + fall * (.013f + (i % 5) * .003f);
                    points[k] = a - halfWidth;
                    points[k+1] = a + halfWidth;
                    points[k+2] = b + halfWidth;
                    points[k+3] = b - halfWidth;
                }
                else
                {
                    float radius = .018f + .15f * t;
                    float edge = radius + .025f * (1f - t);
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
            if (rain) Destroy(rain);
            if (mist) Destroy(mist);
            if (wind) Destroy(wind.clip);
            if (lake) Destroy(lake.clip);
            if (patter) Destroy(patter.clip);
        }
    }
}
