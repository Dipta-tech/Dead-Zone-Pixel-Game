using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Bahaya yang dilepas boss ke arena: gumpalan asam, genangan asam, dan tentakel dari tanah.
    // Setiap serangan punya penanda area (Telegraph) yang ukurannya sama dengan area kenanya.
    // Semuanya sprite biasa (tanpa LineRenderer/cahaya dinamis) supaya ringan untuk GPU.
    public abstract class BossHazard : MonoBehaviour
    {
        static readonly List<BossHazard> all = new List<BossHazard>();
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        internal static void ResetStatics() { all.Clear(); sprites.Clear(); AcidPool.Count = 0; }

        public static readonly Color Acid = new Color(0.45f, 1f, 0.15f, 0.6f), Void = new Color(0.85f, 0.25f, 1f, 0.42f);
        protected Telegraph tele;
        protected float t;

        protected static T Make<T>(string n, Vector3 pos) where T : BossHazard
        {
            var go = new GameObject(n);
            go.transform.SetParent(Level.I.transform, false);
            go.transform.position = pos;
            var h = go.AddComponent<T>();
            all.Add(h);
            return h;
        }

        // boss mati: semua serangan yang tersisa dibatalkan
        public static void ClearAll() { foreach (var h in all.ToArray()) if (h) { if (h.tele) h.tele.Stop(); Destroy(h.gameObject); } }
        protected virtual void OnDestroy() => all.Remove(this);

        // gambar utuh / potongan mendatar dari Resources/Art/v3/fx, lebarnya = width unit
        protected static Sprite Pic(string name, float width, Vector2 pivot, int parts = 1, int i = 0)
        {
            string key = name + i;
            if (sprites.TryGetValue(key, out var s) && s) return s;
            var tex = Resources.Load<Texture2D>("Art/v3/fx/" + name);
            if (!tex) return null;
            int w = tex.width / parts;
            return sprites[key] = Sprite.Create(tex, new Rect(i * w, 0, w, tex.height), pivot, w / width, 0, SpriteMeshType.FullRect);
        }

        // tidak di dalam tembok/gedung
        public static bool Open(Vector2 p)
        {
            var c = Level.Cell(p);
            return !Level.IsSolidChar(Level.I.At(c.x, c.y));
        }

        // lukai pemain di dalam lingkaran; tong di dalamnya ikut meledak
        public static void HurtCircle(Vector2 p, float r, float amount, float knock, bool barrels = false)
        {
            var pl = Player.I;
            if (pl && !pl.Dead && Vector2.Distance(pl.transform.position, p) - Balance.PlayerRadius <= r)
            {
                var d = (Vector2)pl.transform.position - p;
                pl.TakeDamage(new DamageInfo { amount = amount, from = p, dir = d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up, knock = knock });
            }
            if (!barrels) return;
            foreach (var c in Physics2D.OverlapCircleAll(p, r, 1 << Layers.Prop))
                c.GetComponentInParent<Barrel>()?.TakeDamage(new DamageInfo { amount = 999, from = p, explosion = true });
        }

        // percikan asam berdiri menghadap kamera
        public static void Splash(Vector2 p, float size)
        {
            var sr = FX.I.Anim("v3/fx/spit", p, Random.Range(0, 360f), 22f, Order.Fx + 1, Art.Unlit, size * 0.11f);
            if (View.On) sr.transform.SetPositionAndRotation((Vector3)p + View.Upright * new Vector3(0, size * 0.22f, -0.8f), View.Upright * Quaternion.Euler(0, 0, Random.Range(0, 360f)));
            for (int i = 0; i < 4; i++)
                FX.I.Smoke(p + Random.insideUnitCircle * size * 0.3f, size * Random.Range(0.5f, 0.8f), new Color(0.6f, 1f, 0.35f, 0.4f), 12f, Random.insideUnitCircle * 2.5f, 3f);
        }
    }

    // Gumpalan asam: melambung dari mulut boss (atau jatuh dari langit) ke area yang ditandai.
    public class AcidGlob : BossHazard
    {
        Vector3 from; Vector2 to; float dur, radius, dmg, pool, arc;
        SpriteRenderer sr, shadow;

        public static void Lob(Vector3 from, Vector2 to, float flight, float radius, float dmg, float poolLife, float arc = 4f)
        {
            var g = Make<AcidGlob>("AcidGlob", from);
            g.from = from; g.to = to; g.dur = flight; g.radius = radius; g.dmg = dmg; g.pool = poolLife; g.arc = arc;
            g.shadow = Art.MakeSprite("shadow", g.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            g.shadow.color = new Color(0, 0, 0, 0.55f);
            g.sr = Art.MakeSprite("glob", g.transform, Pic("glob", 1f, new Vector2(0.5f, 0.5f)), Order.Fx + 1, Art.Unlit);
            g.tele = FX.I.Tele(2, to, 0, new Vector2(radius, 0), flight, Acid);
            g.Place(0f);
        }

        void Place(float k)
        {
            Vector2 g = Vector2.Lerp(from, to, k);
            float h = Mathf.Lerp(-from.z, 0f, k) + arc * 4f * k * (1f - k);
            sr.transform.position = View.On ? new Vector3(g.x, g.y, -h) : new Vector3(g.x, g.y + h * 0.55f, 0f);
            float wob = Mathf.Sin(t * 26f) * 0.12f, s = Mathf.Clamp(radius * 0.42f, 0.5f, 1.2f);
            sr.transform.rotation = View.Upright; sr.transform.localScale = new Vector3(s * (1f + wob), s * (1f - wob), 1f);
            shadow.transform.position = g; shadow.transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.75f, k);
        }

        void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);
            Place(k);
            if (k < 1f) return;
            HurtCircle(to, radius, dmg, 0.6f);
            Splash(to, radius * 2f);
            AudioManager.I.Play("sfx_bloater_burst", 0.7f, 0.12f, to, 1.15f);
            CameraRig.I.Shake(0.07f, 0.12f);
            if (pool > 0f) AcidPool.Create(to, radius * 0.85f, pool);
            if (tele) tele.Stop();
            Destroy(gameObject);
        }
    }

    // Genangan asam: melukai selama diinjak, lalu mengering.
    public class AcidPool : BossHazard
    {
        public static int Count;
        float radius, life, tick, bubT;
        SpriteRenderer sr;

        public static void Create(Vector2 p, float radius, float life)
        {
            if (Count >= 22 || !Open(p)) return;
            var a = Make<AcidPool>("AcidPool", p);
            Count++;
            a.radius = radius; a.life = life; a.tick = 0.45f;
            a.sr = Art.MakeSprite("pool", a.transform, Pic("pool", 2f, new Vector2(0.5f, 0.5f)), Order.Telegraph - 1, Art.Unlit);
            a.sr.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360f));
            a.Update();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt; tick -= dt; bubT -= dt;
            if (t >= life) { Destroy(gameObject); return; }
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / 0.25f), 3f), dry = Mathf.Clamp01((life - t) / 0.8f);
            sr.transform.localScale = Vector3.one * (radius / 0.82f) * open * (0.97f + 0.03f * Mathf.Sin(t * 5f)) * Mathf.Lerp(0.8f, 1f, dry);
            sr.color = new Color(0.85f, 0.85f, 0.85f, 0.85f * dry);
            if (bubT <= 0f) { bubT = Random.Range(0.35f, 0.7f); FX.I.Smoke((Vector2)transform.position + Random.insideUnitCircle * radius * 0.6f, 0.9f, new Color(0.55f, 1f, 0.3f, 0.3f), 10f, Vector2.up * 0.8f); }
            if (tick > 0f || dry < 0.5f) return;
            var pl = Player.I;
            if (!pl || pl.Dead || Vector2.Distance(pl.transform.position, transform.position) > radius) return;
            tick = 0.6f;
            pl.TakeDamage(new DamageInfo { amount = Balance.BossPoolDmg, from = transform.position, dir = Vector2.up, knock = 0f });
        }

        protected override void OnDestroy() { base.OnDestroy(); Count = Mathf.Max(0, Count - 1); }
    }

    // Tentakel menyembul dari tanah. width 0 = lingkaran; lebih dari 0 = sebaris sepanjang arah dir.
    public class GroundTentacle : BossHazard
    {
        class Limb { public SpriteRenderer sr; public float at, h, lean; public bool dust; }
        readonly List<Limb> limbs = new List<Limb>();
        Vector2 pos, dir; float radius, len, width, delay, dmg; bool hit;
        const float Up = 0.14f, Hold = 0.42f, Down = 0.28f;

        public static void Circle(Vector2 p, float delay, float radius, float dmg)
        {
            var g = Make<GroundTentacle>("Tentacle", p);
            g.pos = p; g.delay = delay; g.radius = radius; g.dmg = dmg;
            g.tele = FX.I.Tele(2, p, 0, new Vector2(radius, 0), delay, Void);
            g.Add(p, 0f, Random.Range(3.4f, 4f));
            for (int i = 0; i < 4; i++) { float a = i * 90f + Random.Range(-25f, 25f); g.Add(p + (Vector2)(Quaternion.Euler(0, 0, a) * Vector2.right) * radius * 0.62f, 0.03f + i * 0.02f, Random.Range(2f, 2.7f)); }
        }

        public static void Line(Vector2 p, Vector2 dir, float delay, float len, float width, float dmg)
        {
            if (len < 1.5f) return;
            var g = Make<GroundTentacle>("TentacleLine", p);
            g.pos = p; g.dir = dir; g.delay = delay; g.len = len; g.width = width; g.dmg = dmg;
            g.tele = FX.I.Tele(3, p, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, new Vector2(len, width), delay, Void);
            var side = new Vector2(-dir.y, dir.x);
            int k = 0;
            for (float d = 2.6f; d < len - 0.3f; d += 1.35f, k++)
                g.Add(p + dir * d + side * ((k % 2 == 0 ? 1 : -1) * width * 0.16f), k * 0.028f, Random.Range(2.2f, 3f));
        }

        void Add(Vector2 p, float at, float h)
        {
            if (!Open(p)) return;
            var s = Art.MakeSprite("limb", transform, Pic("tentacle", 1.15f, new Vector2(0.5f, 0.03f), 3, Random.Range(0, 3)), DepthSort.OrderFor(p.y), Art.Unlit);
            s.transform.position = p; s.enabled = false; s.color = new Color(0.82f, 0.8f, 0.86f); s.flipX = Random.value < 0.5f;
            s.gameObject.AddComponent<DepthSort>().renderers = new[] { s };
            limbs.Add(new Limb { sr = s, at = at, h = h / 2.3f, lean = Random.Range(-9f, 9f) });
        }

        void Update()
        {
            t += Time.deltaTime;
            float e = t - delay;
            if (e < 0f) return;
            if (!hit) Strike();
            bool alive = false;
            foreach (var l in limbs)
            {
                float k = e - l.at;
                if (k < 0f) { alive = true; continue; }
                var tr = l.sr.transform;
                // melesat naik, bergetar sebentar, lalu masuk lagi ke tanah
                float y = k < Up ? 1f - Mathf.Pow(1f - k / Up, 3f)
                    : k < Up + Hold ? 1f + 0.12f * Mathf.Sin((k - Up) * 22f) * Mathf.Exp(-(k - Up) * 6f)
                    : 1f - (k - Up - Hold) / Down;
                if (y <= 0.02f && k > Up) { l.sr.enabled = false; continue; }
                alive = true; l.sr.enabled = true;
                tr.localScale = new Vector3(l.h * Mathf.Lerp(0.7f, 1f, y), l.h * Mathf.Max(0.02f, y), 1f);
                tr.rotation = View.Upright * Quaternion.Euler(0, 0, l.lean + Mathf.Sin(t * 9f + l.at * 50f) * 5f);
                if (l.dust) continue;
                l.dust = true;
                for (int i = 0; i < 2; i++) { var d = Random.insideUnitCircle.normalized; FX.I.Smoke((Vector2)tr.position + d * 0.3f, Random.Range(1.1f, 1.8f), new Color(0.55f, 0.47f, 0.5f, 0.65f), 12f, d * 3.5f, 3.5f); }
            }
            if (!alive) Destroy(gameObject);
        }

        void Strike()
        {
            hit = true;
            if (tele) tele.Stop();
            AudioManager.I.Play("sfx_enemy_emerge", 0.8f, 0.1f, pos, 0.8f);
            AudioManager.I.Play("sfx_tank_slam", 0.55f, 0.1f, pos, 1.1f);
            CameraRig.I.Shake(0.12f, 0.18f);
            if (width <= 0f) { HurtCircle(pos, radius, dmg, 1.4f, true); return; }
            var pl = Player.I;
            if (!pl || pl.Dead) return;
            Vector2 d = (Vector2)pl.transform.position - pos;
            float f = Vector2.Dot(d, dir), s = d.x * -dir.y + d.y * dir.x;
            if (f > 0f && f < len + Balance.PlayerRadius && Mathf.Abs(s) < width * 0.5f + Balance.PlayerRadius * 0.6f)
                pl.TakeDamage(new DamageInfo { amount = dmg, from = pos, dir = new Vector2(-dir.y, dir.x) * (s >= 0 ? 1f : -1f), knock = 1.4f });
        }
    }
}
