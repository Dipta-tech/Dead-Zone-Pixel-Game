using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Laser bidik merah (sniper): inti tipis terang + pendar lebar, titik merah di benda pertama yang kena,
    // dan cahaya merah kecil di sekitar titik itu.
    public class LaserSight : MonoBehaviour
    {
        LineRenderer core, glow;
        SpriteRenderer dot, halo;
        Light2D spot;
        static readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        static readonly Color Red = new Color(1f, 0.07f, 0.04f);

        public static LaserSight Create(Transform parent)
        {
            var go = new GameObject("LaserSight");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LaserSight>();
            l.glow = l.Beam("glow", 0.17f, 0.20f, Order.Tracer - 2);
            l.core = l.Beam("core", 0.045f, 0.050f, Order.Tracer - 1);
            l.halo = Art.MakeSprite("halo", go.transform, Art.Frame("glow", 0), Order.Fx, Art.Additive);
            l.dot = Art.MakeSprite("dot", go.transform, Art.Frame("glow", 0), Order.Fx + 1, Art.Additive);
            l.spot = LightKit.Make("LaserSpot", go.transform, Light2D.LightType.Point);
            l.spot.color = new Color(1f, 0.1f, 0.06f); l.spot.pointLightOuterRadius = 0.9f; l.spot.falloffIntensity = 0.7f;
            l.Hide();
            return l;
        }

        LineRenderer Beam(string n, float w0, float w1, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2; lr.useWorldSpace = true; lr.sharedMaterial = Soft(); lr.sortingOrder = order;
            lr.startWidth = w0; lr.endWidth = w1; return lr;
        }

        // tekstur memudar ke tepi (arah lebar garis) supaya berkas cahayanya lembut, bukan pita kaku
        static Material soft;
        internal static void ResetStatics() { soft = null; hits.Clear(); }
        static Material Soft()
        {
            if (soft) return soft;
            const int N = 32;
            var t = new Texture2D(1, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "LaserSoft" };
            for (int i = 0; i < N; i++) { float d = Mathf.Abs((i + 0.5f) / N * 2f - 1f); t.SetPixel(0, i, new Color(1, 1, 1, Mathf.Pow(1f - d, 2f))); }
            t.Apply();
            return soft = new Material(Art.Additive) { mainTexture = t, name = "Laser" };
        }

        public void Hide() { if (gameObject.activeSelf) gameObject.SetActive(false); }

        // tip = moncong yang terlihat; from & dir = garis peluru yang sebenarnya
        public void Show(Vector2 tip, Vector2 from, Vector2 dir, float range)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true };
            hits.Clear();
            Physics2D.Raycast(from, dir, filter, hits, range);
            float best = range; bool hit = false;
            foreach (var h in hits)
            {
                if (h.distance >= best) continue;
                var d = h.collider.GetComponentInParent<IDamageable>();
                if (d is Player || (h.collider.isTrigger && !(d is Enemy || d is Boss))) continue;
                best = h.distance; hit = true;
            }
            Vector2 end = from + dir * best;
            float f = 0.88f + 0.12f * Mathf.PerlinNoise(Time.time * 22f, 4f); // sedikit bergetar seperti laser asli
            float tail = hit ? 1f : 0.15f;                                    // tidak kena apa-apa: memudar di ujung
            Set(core, tip, end, f, f * tail); Set(glow, tip, end, 0.30f * f, 0.30f * f * tail);
            dot.enabled = halo.enabled = spot.enabled = hit;
            if (!hit) return;
            dot.transform.position = halo.transform.position = new Vector3(end.x, end.y, -0.02f);
            dot.transform.rotation = halo.transform.rotation = View.Upright;
            dot.transform.localScale = Vector3.one * 0.13f; halo.transform.localScale = Vector3.one * (0.34f + 0.05f * f);
            dot.color = new Color(1f, 0.55f, 0.5f, 1f); halo.color = new Color(Red.r, Red.g, Red.b, 0.8f * f);
            spot.transform.position = end - dir * 0.08f; spot.intensity = 1.1f * f;
        }

        static void Set(LineRenderer l, Vector2 a, Vector2 b, float a0, float a1)
        {
            l.SetPosition(0, a); l.SetPosition(1, b);
            l.startColor = new Color(Red.r, Red.g, Red.b, a0); l.endColor = new Color(Red.r, Red.g, Red.b, a1);
        }
    }
}
