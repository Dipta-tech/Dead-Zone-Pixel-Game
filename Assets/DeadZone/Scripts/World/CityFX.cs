using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // ===================================================================== API
    // Api berlapis (beberapa lidah api beranimasi), cahaya oranye berkedip (Perlin),
    // kepulan asap yang naik & tertiup angin (material Lit: bagian bawah asap ikut
    // tersinari api, bagian atas gelap), dan bara kecil yang beterbangan.
    public class Fire : MonoBehaviour
    {
        class P { public SpriteRenderer sr; public Vector2 v; public float life, max, s0, s1, rot; public bool on; }

        public float size = 1f;
        public bool smoke = true;
        Light2D glow, core;
        readonly List<SpriteRenderer> flames = new List<SpriteRenderer>();
        readonly List<float> flameScale = new List<float>();
        readonly List<P> puffs = new List<P>(), embers = new List<P>();
        float smokeT, emberT, seed, lift;
        static Sprite[] fireFrames, smokeFrames;
        static Sprite dot;
        internal static void ResetStatics() { fireFrames = smokeFrames = null; dot = null; }

        public static Fire Create(Transform parent, Vector2 pos, float size, bool smoke = true, bool shadows = true, float lift = 0f)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, -lift); // lift: api di atas kap mobil, cahayanya tetap di tanah
            var f = go.AddComponent<Fire>(); f.lift = lift;
            f.size = size; f.smoke = smoke;
            f.seed = Random.value * 100f;
            if (fireFrames == null || fireFrames.Length == 0) fireFrames = Art.Strip("v3/city/fire", 32f, 0);
            if (smokeFrames == null || smokeFrames.Length == 0) smokeFrames = Art.Strip("v3/city/smoke", 32f, 16);
            if (!dot) dot = Art.Image("v3/city/dot", 32f, new Vector2(0.5f, 0.5f));
            int n = Mathf.Clamp(Mathf.RoundToInt(1 + size * 2.2f), 1, 6);
            for (int i = 0; i < n; i++)
            {
                var sr = Art.MakeSprite("flame", go.transform, null, 46 + (i % 2), Art.Unlit);
                float sc = Random.Range(0.55f, 1.05f) * Mathf.Lerp(0.8f, 1.1f, Mathf.Clamp01(size - 0.5f));
                if (i == 0) sc = Mathf.Max(sc, 0.95f);
                sr.transform.localPosition = new Vector3((i == 0 ? 0 : Random.Range(-0.45f, 0.45f)) * size, Random.Range(-0.12f, 0.12f) * size, 0);
                sr.transform.localScale = Vector3.one * sc * size;
                sr.flipX = Random.value < 0.5f;
                var a = sr.gameObject.AddComponent<SpriteAnim>();
                a.target = sr;
                a.Play(fireFrames, Random.Range(11f, 16f));
                a.speed = Random.Range(0.85f, 1.15f);
                f.flames.Add(sr); f.flameScale.Add(sc * size);
            }
            // dua cahaya: inti panas kecil + pendar luas, keduanya berkedip tidak sinkron
            f.glow = LightKit.Make("FireGlow", go.transform, Light2D.LightType.Point);
            f.glow.transform.localPosition = new Vector3(0, 0.5f * size, lift);
            f.glow.color = new Color(1f, 0.52f, 0.18f);
            f.glow.pointLightOuterRadius = 3.2f + size * 3.2f;
            f.glow.pointLightInnerRadius = 0.4f;
            f.glow.falloffIntensity = 0.65f;
            f.glow.intensity = 1.0f;
            if (shadows) { f.glow.shadowsEnabled = true; f.glow.shadowIntensity = 0.75f; f.glow.shadowSoftness = 0.4f; }
            f.core = LightKit.Make("FireCore", go.transform, Light2D.LightType.Point);
            f.core.transform.localPosition = new Vector3(0, 0.35f * size, lift);
            f.core.color = new Color(1f, 0.82f, 0.45f);
            f.core.pointLightOuterRadius = 1.2f + size * 0.9f;
            f.core.intensity = 0.9f;
            return f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            float t = Time.time * 1.0f + seed;
            float n1 = Mathf.PerlinNoise(t * 3.1f, seed), n2 = Mathf.PerlinNoise(seed, t * 7.3f);
            glow.intensity = 0.75f + n1 * 0.55f + (n2 > 0.8f ? 0.25f : 0f);
            glow.pointLightOuterRadius = (3.2f + size * 3.2f) * (0.9f + n2 * 0.2f);
            glow.transform.localPosition = new Vector3((n1 - 0.5f) * 0.25f, 0.5f * size + (n2 - 0.5f) * 0.2f, lift);
            core.intensity = 0.6f + n2 * 0.6f;
            for (int i = 0; i < flames.Count; i++)
            {
                float w = 1f + (Mathf.PerlinNoise(t * 4f + i * 3.3f, i) - 0.5f) * 0.18f;
                flames[i].transform.localScale = new Vector3(flameScale[i] * (2f - w), flameScale[i] * w, 1);
                flames[i].transform.localRotation = View.Upright; // api "berdiri" di kamera 3D
            }

            bool near = CameraRig.I && (CameraRig.I.Focus - (Vector2)transform.position).sqrMagnitude < 28f * 28f;
            if (smoke && near)
            {
                smokeT -= dt;
                if (smokeT <= 0) { smokeT = Random.Range(0.09f, 0.16f) / Mathf.Max(0.5f, size); SpawnPuff(); }
            }
            if (near)
            {
                emberT -= dt;
                if (emberT <= 0) { emberT = Random.Range(0.05f, 0.14f) / Mathf.Max(0.5f, size); SpawnEmber(); }
            }
            Vector2 wind = new Vector2(0.45f, 0.1f);
            foreach (var p in puffs)
            {
                if (!p.on) continue;
                p.life += dt;
                float k = p.life / p.max;
                if (k >= 1) { p.on = false; p.sr.enabled = false; continue; }
                p.v += wind * dt * 0.6f;
                p.sr.transform.position += (Vector3)(p.v * dt);
                p.sr.transform.Rotate(0, 0, p.rot * dt);
                float s = Mathf.Lerp(p.s0, p.s1, Mathf.Sqrt(k));
                p.sr.transform.localScale = Vector3.one * s;
                float a = k < 0.12f ? k / 0.12f : 1f - (k - 0.12f) / 0.88f;
                float g = Mathf.Lerp(0.1f, 0.48f, Mathf.Sqrt(k)); // asap hitam pekat di bawah, memudar abu-abu di atas
                p.sr.color = new Color(g, g, g * 1.05f, a * 0.72f);
            }
            foreach (var p in embers)
            {
                if (!p.on) continue;
                p.life += dt;
                float k = p.life / p.max;
                if (k >= 1) { p.on = false; p.sr.enabled = false; continue; }
                p.v += new Vector2(Mathf.Sin((p.life + p.rot) * 9f) * 2.2f, 0.6f) * dt + wind * dt * 0.5f;
                p.sr.transform.position += (Vector3)(p.v * dt);
                p.sr.color = Color.Lerp(new Color(1f, 0.92f, 0.5f, 1f), new Color(1f, 0.25f, 0.05f, 0f), k);
            }
        }

        P Get(List<P> list, int cap, string nm, int order, Material mat)
        {
            foreach (var p in list) if (!p.on) return p;
            if (list.Count >= cap) return null;
            var q = new P { sr = Art.MakeSprite(nm, transform, null, order, mat) };
            list.Add(q);
            return q;
        }

        void SpawnPuff()
        {
            var p = Get(puffs, 60, "smoke", 60 + puffs.Count % 3, Art.Lit);
            if (p == null) return;
            p.on = true; p.life = 0; p.max = Random.Range(4.5f, 6.8f);
            p.sr.enabled = true;
            p.sr.sprite = smokeFrames.Length > 0 ? smokeFrames[Random.Range(0, smokeFrames.Length)] : null;
            p.sr.transform.position = transform.position + new Vector3(Random.Range(-0.35f, 0.35f) * size, (1.0f + Random.Range(0f, 0.3f)) * size, 0);
            p.v = new Vector2(Random.Range(-0.15f, 0.15f), Random.Range(0.55f, 0.95f) * Mathf.Lerp(0.8f, 1.2f, size - 0.5f));
            p.s0 = 0.6f * size; p.s1 = Random.Range(2.6f, 3.8f) * size;
            p.rot = Random.Range(-25f, 25f);
            p.sr.transform.rotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        }

        void SpawnEmber()
        {
            var p = Get(embers, 24, "ember", 48, Art.Unlit);
            if (p == null) return;
            p.on = true; p.life = 0; p.max = Random.Range(0.9f, 1.7f);
            p.sr.enabled = true; p.sr.sprite = dot;
            p.sr.transform.position = transform.position + new Vector3(Random.Range(-0.4f, 0.4f) * size, Random.Range(0.3f, 0.9f) * size, 0);
            p.v = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(1.0f, 2.0f));
            p.rot = Random.value * 10f;
            p.sr.transform.localScale = Vector3.one * Random.Range(0.6f, 1.2f);
        }
    }

    // ============================================================ LAMPU HIDUP
    // mode: Hum = sedikit bergetar, Flicker = lampu jalan rusak (sering padam sesaat),
    // Neon = dengung neon (redup cepat sesekali), Beacon = kedip merah (helikopter),
    // Police = sirine merah/biru bergantian, Blink = lampu lalu lintas kuning berkedip.
    public class LampFX : MonoBehaviour
    {
        public enum Mode { Hum, Flicker, Neon, Beacon, Police, Blink, Horror }
        public Mode mode;
        public Light2D a, b;
        public SpriteRenderer bulb, bulbB;
        public float baseA = 1f, baseB = 1f;
        float t, seed, off;

        void Start() { seed = Random.value * 50f; t = Random.value * 3f; hNext = Random.Range(1f, 8f); }

        // ---- Horror: lampu jalan sekarat. Tenang (dengung redup) lalu acak:
        // tersendat-sendat, padam total lalu menyala lagi dengan percikan, atau meredup pelan (brownout).
        enum HState { Steady, Stutter, Dark, Revive, Brown }
        HState hs;
        float hNext, hEnd, hToggle, hLevel = 1f;
        bool hOn = true;
        Color baseCol; bool colInit;

        float Horror(float dt)
        {
            if (!colInit && a) { baseCol = a.color; colInit = true; }
            switch (hs)
            {
                case HState.Steady:
                    hNext -= dt;
                    if (hNext <= 0)
                    {
                        float r = Random.value;
                        if (r < 0.5f) { hs = HState.Stutter; hEnd = Random.Range(0.4f, 1.3f); Buzz(); }
                        else if (r < 0.82f) { hs = HState.Stutter; hEnd = Random.Range(0.25f, 0.5f); hLevel = -1f; Buzz(); } // -1: lanjut padam
                        else { hs = HState.Brown; hEnd = Random.Range(1.6f, 3f); }
                    }
                    return 0.8f + Mathf.PerlinNoise(t * 1.7f, seed) * 0.16f + Mathf.Sin(t * 100f) * 0.015f;
                case HState.Stutter:
                case HState.Revive:
                    hEnd -= dt; hToggle -= dt;
                    if (hToggle <= 0) { hOn = !hOn; hToggle = hOn ? Random.Range(0.03f, 0.14f) : Random.Range(0.02f, 0.1f); }
                    if (hEnd <= 0)
                    {
                        if (hs == HState.Stutter && hLevel < 0) { hs = HState.Dark; hEnd = Random.Range(0.8f, 3.2f); hLevel = 1f; }
                        else { if (hs == HState.Revive) Spark(); hs = HState.Steady; hNext = Random.Range(2.5f, 10f); hOn = true; }
                    }
                    return hOn ? Random.Range(0.85f, 1.15f) : Random.Range(0f, 0.12f);
                case HState.Dark:
                    hEnd -= dt;
                    if (hEnd <= 0) { hs = HState.Revive; hEnd = Random.Range(0.3f, 0.7f); Buzz(); }
                    return 0f;
                case HState.Brown:
                    hEnd -= dt;
                    {
                        float k = 0.25f + 0.6f * Mathf.Abs(Mathf.Cos(hEnd * 1.4f)); // turun pelan lalu naik
                        if (hEnd <= 0) { hs = HState.Steady; hNext = Random.Range(3f, 9f); }
                        return k;
                    }
            }
            return 1f;
        }

        // suara hanya bila dekat kamera (AudioManager meredam menurut jarak)
        bool Near(float d) => CameraRig.I && ((Vector2)transform.position - CameraRig.I.Focus).sqrMagnitude < d * d;
        void Buzz() { if (AudioManager.I && Near(13f)) AudioManager.I.Play("sfx_lamp_buzz", 0.45f, 0.12f, transform.position); }
        void Spark()
        {
            if (!Near(16f)) return;
            if (AudioManager.I) AudioManager.I.Play("sfx_lamp_spark", 0.7f, 0.1f, transform.position);
            if (FX.I)
            {
                Vector2 p = transform.position;
                FX.I.LightFlash(p, new Color(1f, 0.92f, 0.7f), 3.5f, 1.6f, 0.12f);
                for (int i = 0; i < 9; i++)
                {
                    var d = Random.insideUnitCircle.normalized * Random.Range(0.25f, 0.9f) + Vector2.down * Random.Range(0.1f, 0.5f);
                    FX.I.Line(p, p + d, new Color(1f, Random.Range(0.75f, 0.95f), 0.4f), 1f / 32f, Random.Range(0.05f, 0.14f));
                }
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            float k = 1f;
            switch (mode)
            {
                case Mode.Horror:
                    k = Horror(dt);
                    // saat tersendat warnanya sedikit lebih pucat/dingin (tabung sodium sekarat)
                    if (a && colInit) a.color = hs == HState.Steady ? baseCol : Color.Lerp(baseCol, new Color(0.85f, 0.9f, 1f), 0.35f);
                    break;
                case Mode.Hum: k = 0.94f + Mathf.PerlinNoise(t * 2f, seed) * 0.08f; break;
                case Mode.Flicker:
                    off -= dt;
                    if (off <= 0 && Random.value < dt * 0.9f) off = Random.Range(0.05f, 0.5f);
                    k = off > 0 ? (Random.value < 0.3f ? 0.5f : 0.05f) : 0.85f + Mathf.PerlinNoise(t * 9f, seed) * 0.2f;
                    break;
                case Mode.Neon:
                    off -= dt;
                    if (off <= 0 && Random.value < dt * 0.35f) off = Random.Range(0.04f, 0.25f);
                    k = off > 0 ? 0.25f : 0.9f + Mathf.Sin(t * 120f) * 0.05f;
                    break;
                case Mode.Beacon: k = Mathf.Repeat(t, 1.3f) < 0.12f ? 1f : 0f; break;
                case Mode.Blink: k = Mathf.Repeat(t, 1.0f) < 0.5f ? 1f : 0.05f; break;
                case Mode.Police:
                    {
                        float ph = Mathf.Repeat(t * 2.2f, 1f);
                        float ka = ph < 0.5f ? (Mathf.Repeat(ph * 8f, 1f) < 0.5f ? 1f : 0.1f) : 0.05f;
                        float kb = ph >= 0.5f ? (Mathf.Repeat(ph * 8f, 1f) < 0.5f ? 1f : 0.1f) : 0.05f;
                        if (a) a.intensity = baseA * ka;
                        if (b) b.intensity = baseB * kb;
                        if (bulb) bulb.color = new Color(1, 1, 1, 0.3f + ka * 0.7f);
                        if (bulbB) bulbB.color = new Color(1, 1, 1, 0.3f + kb * 0.7f);
                        return;
                    }
            }
            if (a) a.intensity = baseA * k;
            if (bulb) { var c = bulb.color; float lo = mode == Mode.Horror ? 0f : 0.25f; c.a = Mathf.Clamp01(lo + k * (1f - lo)); bulb.color = c; }
        }
    }

    // ===================================================== BAYANGAN DARI GEDUNG
    // ShadowCaster2D dengan bentuk persegi panjang bebas. Bentuk diisi lewat refleksi sebelum
    // komponen aktif (URP 2D tidak menyediakan API publik untuk mengatur path bentuk).
    public static class ShadowKit
    {
        static FieldInfo fPath, fHash, fSource;
        static bool init;

        static void Init()
        {
            if (init) return;
            init = true;
            var t = typeof(ShadowCaster2D);
            var bf = BindingFlags.NonPublic | BindingFlags.Instance;
            fPath = t.GetField("m_ShapePath", bf);
            fHash = t.GetField("m_ShapePathHash", bf);
            fSource = t.GetField("m_ShadowCastingSource", bf);
        }

        public static void Rect(Transform parent, Rect r)
        {
            Init();
            var go = new GameObject("Caster");
            go.SetActive(false);
            go.transform.SetParent(parent, false);
            go.transform.position = r.center;
            var sc = go.AddComponent<ShadowCaster2D>();
            float hx = r.width * 0.5f, hy = r.height * 0.5f;
            var path = new[] { new Vector3(-hx, -hy), new Vector3(-hx, hy), new Vector3(hx, hy), new Vector3(hx, -hy) };
            if (fPath != null) fPath.SetValue(sc, path);
            if (fHash != null) fHash.SetValue(sc, Random.Range(1, int.MaxValue));
            if (fSource != null) fSource.SetValue(sc, System.Enum.ToObject(fSource.FieldType, 1)); // ShapeEditor
            sc.castsShadows = true;
            sc.selfShadows = false;
            go.SetActive(true);
        }

        // untuk objek bersprite (mobil, helikopter): bentuk otomatis dari bounds renderer
        public static void ForSprite(GameObject go)
        {
            var sc = go.AddComponent<ShadowCaster2D>();
            sc.castsShadows = true;
            sc.selfShadows = false;
        }
    }

    // Mode 3D: area gedung sendiri ikut gelap terhadap senter (atap tidak tersorot dari jalan);
    // mode 2D: seperti semula (dinding/fasad 2D tetap tersorot).
    public class ShadowSelfSync : MonoBehaviour
    {
        bool? last;
        void LateUpdate()
        {
            bool on = View.On;
            if (last == on) return;
            last = on;
            foreach (var sc in GetComponentsInChildren<ShadowCaster2D>(true)) sc.selfShadows = on;
        }
    }

    // ================================================ DEBU DI SOROTAN SENTER
    // Partikel debu bermaterial Lit di depan pemain: hanya terlihat saat terkena cahaya,
    // sehingga sorot senter tampak "berasap" / volumetrik.
    public class DustMotes : MonoBehaviour
    {
        class M { public SpriteRenderer sr; public Vector2 v; public float ph; }
        readonly List<M> motes = new List<M>();
        public Transform follow;

        public static DustMotes Create(Transform follow)
        {
            var go = new GameObject("DustMotes");
            var d = go.AddComponent<DustMotes>();
            d.follow = follow;
            var dot = Art.Image("v3/city/dot", 32f, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 70; i++)
            {
                var sr = Art.MakeSprite("mote", go.transform, dot, 44, Art.Lit);
                sr.color = new Color(1f, 0.97f, 0.9f, Random.Range(0.25f, 0.6f));
                sr.transform.localScale = Vector3.one * Random.Range(0.4f, 0.9f);
                sr.transform.position = (Vector2)follow.position + Random.insideUnitCircle * 9f;
                d.motes.Add(new M { sr = sr, v = Random.insideUnitCircle * 0.12f, ph = Random.value * 10f });
            }
            return d;
        }

        void Update()
        {
            if (!follow) { Destroy(gameObject); return; }
            float dt = Time.deltaTime;
            Vector2 c = follow.position;
            foreach (var m in motes)
            {
                m.ph += dt;
                Vector2 p = m.sr.transform.position;
                p += (m.v + new Vector2(Mathf.Sin(m.ph * 0.7f), Mathf.Cos(m.ph * 0.5f)) * 0.08f) * dt;
                var d = p - c;
                if (d.sqrMagnitude > 10f * 10f) p = c + Random.insideUnitCircle * 9.5f;
                m.sr.transform.position = p;
            }
        }
    }
}
