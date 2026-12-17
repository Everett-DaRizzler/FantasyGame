using UnityEngine;
using UnityEngine.Rendering;

namespace Hollow
{
    /// <summary>Ground contour for the creature's horizontal reach. Driven by Wilds.Tick.</summary>
    public sealed class WildSignal : MonoBehaviour
    {
        const int Samples = 80;
        readonly Vector3[] points = new Vector3[Samples];
        readonly Vector3[] directions = new Vector3[Samples];
        LineRenderer ring;
        Material ink;
        Color start, finish;
        float reach, lastRadius;
        Vector3 lastCenter;

        public void Init(int kind)
        {
            reach = Wilds.Reach(kind);
            bool defensive = kind == 1 || kind == 3;
            start = defensive ? new Color(.65f,.47f,.26f) : new Color(.64f,.30f,.24f);
            finish = defensive ? new Color(.96f,.74f,.44f) : new Color(.92f,.47f,.32f);
            if (ring) { ring.enabled = false; return; }

            for (int i = 0; i < Samples; i++)
            {
                float angle = i * (2f * Mathf.PI / Samples);
                directions[i] = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
            }

            ring = gameObject.AddComponent<LineRenderer>();
            ring.enabled = false;
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.positionCount = Samples;
            ring.shadowCastingMode = ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.lightProbeUsage = LightProbeUsage.Off;
            ring.reflectionProbeUsage = ReflectionProbeUsage.Off;
            ink = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "Wildlife | warning" };
            ring.sharedMaterial = ink;
        }

        public void Show(float windup, float hit, float dt)
        {
            if (windup <= 0 && hit <= 0)
            {
                if (ring.enabled) ring.enabled = false;
                return;
            }

            // A hit that fails to interrupt must never hide an imminent attack.
            bool warning = windup > 0;
            float strength = warning ? Mathf.SmoothStep(0, 1, windup) : Mathf.Clamp01(hit);
            float radius = warning ? reach : Mathf.Lerp(.91f, .48f, strength);
            Vector3 center = transform.position;
            if (!ring.enabled || radius != lastRadius || center != lastCenter)
            {
                // The creature stands still during windup, so sample the slope once.
                for (int i = 0; i < Samples; i++)
                {
                    Vector3 p = center + directions[i] * radius;
                    p.y = Valley.Height(p.x, p.z) + .065f;
                    points[i] = p;
                }
                ring.SetPositions(points);
                lastCenter = center;
                lastRadius = radius;
            }
            ring.widthMultiplier = warning ? .029f + .049f * strength : .043f * strength;
            ink.color = warning ? Color.Lerp(start, finish, strength) : new Color(.84f,.78f,.64f);
            ring.enabled = true;
        }

        void OnDisable() { if (ring) ring.enabled = false; }
        void OnDestroy() { if (ink) Destroy(ink); }
    }
}
