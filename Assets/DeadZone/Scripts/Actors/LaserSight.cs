using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Laser bidik merah (sniper): inti tipis terang + pendar lebar, titik merah di benda pertama yang kena,
    // dan pendar merah kecil di tanah di sekitar titik itu.
    // Semuanya sprite biasa yang dibuat sekali (tanpa LineRenderer/Light2D yang berubah tiap frame) supaya ringan di GPU laptop.
    public class LaserSight : MonoBehaviour
    {
        SpriteRenderer core, glow, dot, halo, pool;
        static readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        static readonly Color Red = new Color(1f, 0.07f, 0.04f);

        public static LaserSight Create(Transform parent)
        {
            var go = new GameObject("LaserSight");
            go.transform.SetParent(parent, false);
            var l = go.AddComponent<LaserSight>();
            l.glow = Art.MakeSprite("glow", go.transform, Beam(false), Order.Tracer - 2, Art.Additive);
            l.core = Art.MakeSprite("core", go.transform, Beam(false), Order.Tracer - 1, Art.Additive);
            l.pool = Art.MakeSprite("pool", go.transform, Art.Frame("glow", 0), Order.Tracer - 3, Art.Additive);
            l.halo = Art.MakeSprite("halo", go.transform, Art.Frame("glow", 0), Order.Fx, Art.Additive);
            l.dot = Art.MakeSprite("dot", go.transform, Art.Frame("glow", 0), Order.Fx + 1, Art.Additive);
            l.Hide();
            return l;
        }

        // Berkas cahaya 1x1 unit, pangkal di kiri: memudar ke tepi atas/bawah supaya lembut, bukan pita kaku.
        // fade = juga memudar ke ujung kanan (laser tidak kena apa-apa).
        static Sprite solid, faded;
        internal static void ResetStatics() { solid = faded = null; hits.Clear(); }
        static Sprite Beam(bool fade)
        {
            var have = fade ? faded : solid;
            if (have) return have;
            const int N = 32;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "LaserBeam" };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Mathf.Abs((y + 0.5f) / N * 2f - 1f), a = Mathf.Pow(1f - d, 2f);
                    t.SetPixel(x, y, new Color(1, 1, 1, fade ? a * Mathf.Lerp(1f, 0.12f, x / (N - 1f)) : a));
                }
            t.Apply();
            var sp = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0f, 0.5f), N, 0, SpriteMeshType.FullRect);
            if (fade) faded = sp; else solid = sp;
            return sp;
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
            Set(core, tip, end, 0.048f, f, hit); Set(glow, tip, end, 0.19f, 0.30f * f, hit);
            dot.enabled = halo.enabled = pool.enabled = hit;
            if (!hit) return;
            dot.transform.position = halo.transform.position = new Vector3(end.x, end.y, -0.02f);
            dot.transform.rotation = halo.transform.rotation = View.Upright;
            dot.transform.localScale = Vector3.one * 0.13f; halo.transform.localScale = Vector3.one * (0.34f + 0.05f * f);
            dot.color = new Color(1f, 0.55f, 0.5f, 1f); halo.color = new Color(Red.r, Red.g, Red.b, 0.8f * f);
            pool.transform.position = end - dir * 0.08f; pool.transform.rotation = Quaternion.identity;
            pool.transform.localScale = Vector3.one * 0.95f; pool.color = new Color(Red.r, Red.g, Red.b, 0.28f * f);
        }

        static void Set(SpriteRenderer s, Vector2 a, Vector2 b, float width, float alpha, bool hit)
        {
            var d = b - a; float len = d.magnitude;
            s.sprite = Beam(!hit);
            s.transform.SetPositionAndRotation(a, Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg));
            s.transform.localScale = new Vector3(len, width, 1f);
            s.color = new Color(Red.r, Red.g, Red.b, alpha);
        }
    }
}
