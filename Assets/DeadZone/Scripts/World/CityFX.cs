using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // ===================================================================== API
    // Api berlapis: lidah-lidah api prosedural (Shaders/DZFire, gerakannya mengalir mulus di fps berapa pun), cahaya oranye
    // yang berdenyut halus, asap bergulung yang membubung ke atas & tertiup angin (Shaders/DZSmoke), dan bara beterbangan.
    public class Fire : MonoBehaviour
    {
        class P { public SpriteRenderer sr; public Vector3 v; public float life, max, s0, s1, rot, ang, seed; public bool on; }

        public float size = 1f;
        public bool smoke = true;
        Light2D glow, core;
        readonly List<SpriteRenderer> flames = new List<SpriteRenderer>();
        readonly List<float> flameScale = new List<float>();
        readonly List<P> puffs = new List<P>(), embers = new List<P>();
        float smokeT, emberT, seed, lift, gust, flick = 0.5f;
        static Material flameMat, flameUi, smokeMat;
        static Sprite quad, puff;
        internal static void ResetStatics() { flameMat = flameUi = smokeMat = null; quad = puff = null; }

        static Material Mat(string shader)
        {
            var m = new Material(Resources.Load<Shader>("Shaders/" + shader)) { name = shader };
            m.SetTexture("_NoiseTex", CarModel.Noise);
            return m;
        }
        static Sprite Quad(float unit, Vector2 pivot)
        {
            var t = Texture2D.whiteTexture;
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.width / unit, 0, SpriteMeshType.FullRect);
        }
        // kanvas lidah api: 1,8 x 1,8 unit, pangkal api di tengah bawah
        public static Sprite Flame => quad ? quad : quad = Quad(1.8f, new Vector2(0.5f, 0.03f));
        // bahan untuk api di UI (lobby); jam animasinya diisi lewat SetUiTime
        public static Material FlameUi { get { if (!flameUi) { flameUi = Mat("DZFire"); flameUi.SetFloat("_Ui", 1f); } return flameUi; } }
        public static void SetUiTime(float t) => FlameUi.SetFloat("_UiT", t);
        // data untuk shader api: benih bentuk & panas (dititipkan di warna)
        public static Color FlameData(float seed, float heat) => new Color(seed, heat, 0f, 1f);

        public static Fire Create(Transform parent, Vector2 pos, float size, bool smoke = true, bool shadows = true, float lift = 0f)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, pos.y, -lift); // lift: api di atas kap mobil, cahayanya tetap di tanah
            var f = go.AddComponent<Fire>(); f.lift = lift;
            f.size = size; f.smoke = smoke;
            f.seed = Random.value * 100f;
            if (!flameMat) flameMat = Mat("DZFire");
            if (!smokeMat) smokeMat = Mat("DZSmoke");
            if (!puff) puff = Quad(1.5f, new Vector2(0.5f, 0.5f));
            // satu api utama yang lebar, diapit beberapa lidah lebih kecil
            int n = Mathf.Clamp(Mathf.RoundToInt(1 + size * 2f), 1, 5);
            for (int i = 0; i < n; i++)
            {
                var sr = Art.MakeSprite("flame", go.transform, Flame, 46 + (i % 2), flameMat);
                float sc = i == 0 ? Mathf.Lerp(1f, 1.15f, Mathf.Clamp01(size - 0.5f)) : Random.Range(0.5f, 0.85f);
                float side = i == 0 ? 0f : (i % 2 == 0 ? 1f : -1f) * Random.Range(0.22f, 0.5f);
                sr.transform.localPosition = new Vector3(side * size, (i == 0 ? 0f : Random.Range(-0.14f, 0.1f)) * size, 0);
                sr.color = FlameData(Random.Range(0.05f, 1f), i == 0 ? 1f : Random.Range(0.75f, 1f));
                f.flames.Add(sr); f.flameScale.Add(sc * size);
            }
            // dua cahaya: inti panas kecil + pendar luas, keduanya berdenyut tidak sinkron
            f.glow = LightKit.Make("FireGlow", go.transform, Light2D.LightType.Point);
            f.glow.transform.localPosition = new Vector3(0, 0.5f * size, lift);
            f.glow.color = new Color(1f, 0.52f, 0.18f);
            f.glow.pointLightOuterRadius = 3.6f + size * 3.4f;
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

        // arah "ke atas" di dunia: menjauhi tanah di kamera 3D, ke atas layar di kamera 2D
        static Vector3 Up => View.On ? Vector3.back : Vector3.up;

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (glow.enabled) Flicker(Time.time + seed); // lampunya diistirahatkan FarCull = api ini jauh di luar layar
            Puffs(dt);
        }

        void Flicker(float t)
        {
            float n1 = Mathf.PerlinNoise(t * 2.6f, seed), n2 = Mathf.PerlinNoise(seed, t * 6.1f); flick = 0.65f * n1 + 0.35f * n2;
            glow.intensity = 0.8f + flick * 0.75f;
            glow.pointLightOuterRadius = (3.6f + size * 3.4f) * (0.94f + flick * 0.12f);
            glow.transform.localPosition = new Vector3((n1 - 0.5f) * 0.25f, 0.5f * size + (n2 - 0.5f) * 0.2f, lift);
            core.intensity = 0.65f + n2 * 0.55f;
            for (int i = 0; i < flames.Count; i++)
            {
                float w = 1f + (Mathf.PerlinNoise(t * 1.7f + i * 3.3f, i) - 0.5f) * 0.22f; // membesar-mengecil pelan
                flames[i].transform.localScale = new Vector3(flameScale[i] * (2f - w), flameScale[i] * w, 1);
                flames[i].transform.localRotation = View.Upright; // api "berdiri" di kamera 3D
            }
        }

        void Puffs(float dt)
        {
            bool near = CameraRig.I && (CameraRig.I.Focus - (Vector2)transform.position).sqrMagnitude < 24f * 24f;
            if (smoke && near)
            {
                smokeT -= dt;
                if (smokeT <= 0) { smokeT = Random.Range(0.17f, 0.27f) / Mathf.Clamp(size, 0.7f, 1.2f); SpawnPuff(); }
            }
            if (near)
            {
                emberT -= dt;
                if (emberT <= 0) { emberT = Random.Range(0.05f, 0.14f) / Mathf.Max(0.5f, size); SpawnEmber(); }
            }
            // angin bertiup ke kanan, sesekali menguat
            gust = 0.42f + 0.5f * Mathf.PerlinNoise(Time.time * 0.23f, 5.5f);
            var wind = new Vector3(gust, 0.16f, 0f);
            var face = View.Upright;
            foreach (var p in puffs)
            {
                if (!p.on) continue;
                p.life += dt;
                float k = p.life / p.max;
                if (k >= 1) { p.on = false; p.sr.enabled = false; continue; }
                p.v += wind * (dt * 0.55f);
                var tr = p.sr.transform;
                tr.position += p.v * dt;
                p.ang += p.rot * dt * (1f - 0.6f * k);
                tr.rotation = face * Quaternion.Euler(0, 0, p.ang);
                tr.localScale = Vector3.one * Mathf.Lerp(p.s0, p.s1, Mathf.Pow(k, 0.62f));
                p.sr.color = new Color(p.seed, 0.65f + flick * 0.5f, 0.62f, k);
            }
            foreach (var p in embers)
            {
                if (!p.on) continue;
                p.life += dt;
                float k = p.life / p.max;
                if (k >= 1) { p.on = false; p.sr.enabled = false; continue; }
                float w = (p.life + p.rot) * 7f;
                p.v += new Vector3(Mathf.Sin(w) * 2.2f, Mathf.Cos(w * 0.8f) * 0.8f, 0f) * dt + Up * (0.5f * dt) + wind * (dt * 0.7f);
                p.sr.transform.position += p.v * dt;
                p.sr.transform.rotation = face;
                p.sr.color = Color.Lerp(new Color(1f, 0.86f, 0.45f, 1f), new Color(1f, 0.22f, 0.04f, 0f), k * k);
            }
        }

        P Get(List<P> list, int cap, string nm, int order, Sprite s, Material mat)
        {
            foreach (var p in list) if (!p.on) return p;
            if (list.Count >= cap) return null;
            var q = new P { sr = Art.MakeSprite(nm, transform, s, order, mat) };
            list.Add(q);
            return q;
        }

        void SpawnPuff()
        {
            var p = Get(puffs, 34, "smoke", 60 + puffs.Count % 3, puff, smokeMat);
            if (p == null) return;
            p.on = true; p.life = 0; p.max = Random.Range(3.4f, 5.2f); p.seed = Random.Range(0.05f, 1f);
            p.sr.enabled = true;
            p.sr.transform.position = transform.position + new Vector3(Random.Range(-0.22f, 0.22f) * size, 0.1f * size, 0f) + Up * (Random.Range(1.15f, 1.5f) * size);
            p.v = new Vector3(Random.Range(-0.12f, 0.16f), Random.Range(0f, 0.12f), 0f) + Up * (Random.Range(0.75f, 1.05f) * Mathf.Lerp(0.8f, 1.2f, size - 0.5f));
            p.s0 = 0.5f * size; p.s1 = Random.Range(1.8f, 2.5f) * Mathf.Lerp(0.8f, 1f, size) * Mathf.Max(0.55f, size);
            p.rot = Random.Range(-22f, 22f); p.ang = Random.Range(0f, 360f);
            p.sr.color = new Color(p.seed, 1f, 0.62f, 0f);
        }

        void SpawnEmber()
        {
            var p = Get(embers, 24, "ember", 48, Art.SoftGlow, Art.Additive);
            if (p == null) return;
            p.on = true; p.life = 0; p.max = Random.Range(0.9f, 1.9f);
            p.sr.enabled = true;
            p.sr.transform.position = transform.position + new Vector3(Random.Range(-0.4f, 0.4f) * size, 0f, 0f) + Up * (Random.Range(0.2f, 0.8f) * size);
            p.v = new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.2f), 0f) + Up * Random.Range(1.0f, 2.2f);
            p.rot = Random.value * 10f;
            p.sr.transform.localScale = Vector3.one * Random.Range(0.14f, 0.3f);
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
            FarCull.Add(sc);
        }

        // Shader lampu URP 2D menggeser bayangan di kamera perspektif (lihat DZLight2D.shader). Material lampunya dibuat URP saat
        // pertama dipakai, jadi tiap frame dicek dan shadernya diganti versi yang benar. Bila URP berubah, game tetap jalan.
        static readonly List<Dictionary<uint, Material>> lightMats = new List<Dictionary<uint, Material>>();
        static Shader fixedLight; static bool lightInit;
        internal static void ResetStatics() { lightMats.Clear(); lightInit = false; }
        public static void FixPerspective()
        {
            if (!lightInit)
            {
                lightInit = true;
                fixedLight = Resources.Load<Shader>("Shaders/DZLight2D");
                var rp = UniversalRenderPipeline.asset;
                if (!rp || !fixedLight || !fixedLight.isSupported) return;
                foreach (var d in rp.rendererDataList)
                {
                    if (!d) continue;
                    var prop = d.GetType().GetProperty("lightMaterials", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                    if (prop?.GetValue(d) is Dictionary<uint, Material> m) lightMats.Add(m);
                }
            }
            foreach (var d in lightMats) foreach (var kv in d) if (kv.Value && kv.Value.shader != fixedLight) kv.Value.shader = fixedLight;
        }

        // untuk objek bersprite (mobil, helikopter): bentuk otomatis dari bounds renderer
        public static void ForSprite(GameObject go)
        {
            var sc = go.AddComponent<ShadowCaster2D>();
            sc.castsShadows = true;
            sc.selfShadows = false;
            FarCull.Add(sc);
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
