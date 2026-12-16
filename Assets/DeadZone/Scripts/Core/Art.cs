using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadZone
{
    // Memuat sprite dari Resources/Art. Setiap PNG adalah satu baris frame persegi
    // (sudah di-slice lewat .meta). Bila slice tidak terbaca, dipotong ulang di sini.
    public static class Art
    {
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static Material lit, unlit, flash, additive;
        internal static void ResetStatics() { cache.Clear(); hdSprites.Clear(); lit = unlit = flash = additive = null; litStand = litDown = null; softGlow = null; }

        // Versi HD (Tools/art/make_chars_hd.ps1) di Resources/Art/hd/<nama> dipakai bila ada.
        static readonly Dictionary<Sprite, float> hdSprites = new Dictionary<Sprite, float>(); // sprite HD -> faktor skala
        static Texture2D LoadTex(string name, out bool hd)
        {
            var t = Resources.Load<Texture2D>("Art/hd/" + name);
            if (t) { hd = true; return t; }
            hd = IsHd(name);
            return Resources.Load<Texture2D>("Art/" + name);
        }
        // Ukuran sprite dalam "piksel lama" (sprite HD dibagi HdScale) - untuk tata letak UI.
        public static Vector2 Size(Sprite s) => !s ? Vector2.zero : hdSprites.TryGetValue(s, out float k) ? s.rect.size / k : s.rect.size;

        public static Sprite[] Frames(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var all = Resources.LoadAll<Sprite>("Art/" + name);
            var tex = Resources.Load<Texture2D>("Art/" + name);
            var hdTex = name == "pixel" ? null : Resources.Load<Texture2D>("Art/hd/" + name);
            if (hdTex && tex)
            {
                // versi HD: frame persegi + gutter HdGutter; PPU & pivot disesuaikan dengan sprite aslinya
                int oc = tex.height, cell = hdTex.height, sz = cell - 2 * HdGutter, cnt = Mathf.Max(1, hdTex.width / cell);
                float k = sz / (float)oc;
                var orig = all != null && all.Length > 0 ? all.OrderBy(o => Index(o.name)).ToArray() : null;
                var hres = new Sprite[cnt];
                for (int i = 0; i < cnt; i++)
                {
                    var os = orig != null && orig.Length > 0 ? orig[Mathf.Min(i, orig.Length - 1)] : null; // huruf baru di ujung font HD ($) memakai ukuran huruf terakhir
                    float ppu = os ? os.pixelsPerUnit : 16f;
                    var piv = os ? new Vector2(os.pivot.x / os.rect.width, os.pivot.y / os.rect.height) : new Vector2(0.5f, 0.5f);
                    hres[i] = Sprite.Create(hdTex, new Rect(i * cell + HdGutter, HdGutter, sz, sz), piv, ppu * k, 0, SpriteMeshType.FullRect);
                    hres[i].name = name + "_" + i;
                    hdSprites[hres[i]] = k;
                }
                cache[name] = hres;
                return hres;
            }
            int expected = tex ? Mathf.Max(1, tex.width / Mathf.Max(1, tex.height)) : 0;
            Sprite[] res;
            if (all != null && all.Length == expected && expected > 0)
                res = all.OrderBy(s => Index(s.name)).ToArray();
            else if (tex)
            {
                int s = tex.height;
                res = new Sprite[expected];
                for (int i = 0; i < expected; i++)
                {
                    res[i] = Sprite.Create(tex, new Rect(i * s, 0, s, s), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                    res[i].name = name + "_" + i;
                }
            }
            else
            {
                Debug.LogError("[DeadZone] Sprite tidak ditemukan: " + name);
                res = new Sprite[0];
            }
            cache[name] = res;
            return res;
        }

        static int Index(string n)
        {
            int u = n.LastIndexOf('_');
            return u >= 0 && int.TryParse(n.Substring(u + 1), out var i) ? i : 0;
        }

        public static Sprite Frame(string name, int i)
        {
            var f = Frames(name);
            return f.Length == 0 ? null : f[Mathf.Clamp(i, 0, f.Length - 1)];
        }

        public static Sprite Single(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c.Length > 0 ? c[0] : null;
            var s = Resources.Load<Sprite>("Art/" + name);
            var hdTex = Resources.Load<Texture2D>("Art/hd/" + name);
            if (hdTex && (!s || s.border == Vector4.zero))
            {
                var otex = s ? null : Resources.Load<Texture2D>("Art/" + name);
                float ow = s ? s.rect.width : otex ? otex.width : 0;
                if (ow > 0)
                {
                    float k = (hdTex.width - 2 * HdGutter) / ow;
                    var piv = s ? new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height) : new Vector2(0.5f, 0.5f);
                    var hs = Sprite.Create(hdTex, new Rect(HdGutter, HdGutter, hdTex.width - 2 * HdGutter, hdTex.height - 2 * HdGutter),
                        piv, (s ? s.pixelsPerUnit : 16f) * k, 0, SpriteMeshType.FullRect);
                    hs.name = name; hdSprites[hs] = k; s = hs;
                }
            }
            if (!s)
            {
                var tex = Resources.Load<Texture2D>("Art/" + name);
                if (tex) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            }
            cache[name] = s ? new[] { s } : new Sprite[0];
            return s;
        }

        // ---------------------------------------------------------- aset v2
        // Strip frame persegi (tinggi = sisi frame) dengan PPU sendiri; pivot di tengah bawah,
        // footPx piksel dari dasar frame (posisi telapak kaki). Dibuat oleh Tools/art/import_v2.ps1.
        // Latar kota HD (Tools/art/CityHD.cs): gambar 4x lebih detail + gutter HdGutter px di tiap sisi frame,
        // difilter halus (trilinear + mipmap). PPU & footPx tetap ditulis dalam "piksel lama" (32 per unit).
        public const int HdScale = 4, HdGutter = 8;
        // Gambar non-HD setinggi ini atau kurang = pixel art lama (filter Point supaya tajam). Yang lebih besar (asap, ledakan,
        // asam, tentakel boss, heli) memakai filter halus: dulu ikut dipaksa Point sehingga tepinya bergerigi seperti piksel.
        const int LegacyPx = 64;
        public static bool IsHd(string name) => name.StartsWith("v3/city/");

        public static Sprite[] Strip(string name, float ppu, int footPx)
        {
            string key = name + "#" + ppu + "#" + footPx;
            if (cache.TryGetValue(key, out var c)) return c;
            var tex = LoadTex(name, out bool hd);
            Sprite[] res;
            if (!tex) { Debug.LogError("[DeadZone] Sprite v2 tidak ditemukan: " + name); res = new Sprite[0]; }
            else
            {
                int g = hd ? HdGutter : 0;
                if (hd) { ppu *= HdScale; footPx *= HdScale; }
                else if (tex.height <= LegacyPx) tex.filterMode = FilterMode.Point; // hanya pixel art lama yang kecil
                int cell = tex.height, s = cell - 2 * g, n = Mathf.Max(1, tex.width / cell);
                res = new Sprite[n];
                var pivot = new Vector2(0.5f, footPx / (float)s);
                for (int i = 0; i < n; i++)
                {
                    res[i] = Sprite.Create(tex, new Rect(i * cell + g, g, s, s), pivot, ppu, 0, SpriteMeshType.FullRect);
                    res[i].name = name + "_" + i;
                    if (hd) hdSprites[res[i]] = HdScale;
                }
            }
            cache[key] = res;
            return res;
        }

        // Potongan frame [from, from+count) dari Strip (di-cache agar SpriteAnim tidak restart tiap frame).
        public static Sprite[] Sub(Sprite[] src, int from, int count)
        {
            string key = (src.Length > 0 ? src[0].name : "?") + "@" + from + "+" + count;
            if (cache.TryGetValue(key, out var c)) return c;
            var res = src.Skip(from).Take(count).ToArray();
            cache[key] = res;
            return res;
        }

        // Satu gambar utuh dengan PPU & pivot sendiri (senjata, ikon item).
        public static Sprite Image(string name, float ppu, Vector2 pivot)
        {
            string key = name + "#" + ppu + "#" + pivot.x + "," + pivot.y;
            if (cache.TryGetValue(key, out var c)) return c.Length > 0 ? c[0] : null;
            var tex = LoadTex(name, out bool hd);
            Sprite s = null;
            if (tex)
            {
                int g = hd ? HdGutter : 0;
                if (hd) ppu *= HdScale; else if (tex.height <= LegacyPx) tex.filterMode = FilterMode.Point;
                s = Sprite.Create(tex, new Rect(g, g, tex.width - 2 * g, tex.height - 2 * g), pivot, ppu, 0, SpriteMeshType.FullRect);
                s.name = name;
                if (hd) hdSprites[s] = HdScale;
            }
            else Debug.LogError("[DeadZone] Gambar v2 tidak ditemukan: " + name);
            cache[key] = s ? new[] { s } : new Sprite[0];
            return s;
        }

        // Pendar cahaya lembut 1 x 1 unit: terang di tengah, meluruh cepat lalu panjang (silau lampu; sprite "glow" lama rata seperti piringan).
        static Sprite softGlow;
        public static Sprite SoftGlow
        {
            get
            {
                if (softGlow) return softGlow;
                const int N = 128; var px = new Color32[N * N];
                for (int y = 0; y < N; y++)
                    for (int x = 0; x < N; x++)
                    {
                        float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy), e = Mathf.Clamp01(1f - r);
                        float a = (0.72f * Mathf.Exp(-r * r * 60f) + 0.28f * Mathf.Exp(-r * 5.5f)) * e * (2f - e);
                        px[x + y * N] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                    }
                var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "SoftGlow", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(px); t.Apply(true, true);
                return softGlow = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N, 0, SpriteMeshType.FullRect);
            }
        }

        public static Sprite Icon(string name) => Image(name, 32f, new Vector2(0.5f, 0.5f));

        public static Sprite Gun(WeaponDef w) => Image("v2/gun_" + w.key, Balance.GunPPU, w.gripPivot);

        public static Material Lit
        {
            get
            {
                if (!lit)
                {
                    // Di build, default2DMaterial kosong dan Shader.Find tidak menemukan shader URP; material ini
                    // dibuat Editor (DeadZoneEditor.EnsureLitMaterial) di Resources agar ikut ter-build.
                    lit = Resources.Load<Material>("Materials/DZSpriteLit");
                    if (!lit) { var rp = GraphicsSettings.currentRenderPipeline; lit = rp ? rp.default2DMaterial : null; }
                    if (!lit) lit = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
                }
                return lit;
            }
        }

        // Lit untuk sprite berdiri (billboard): cahaya/bayangan 2D diambil di tanah di bawah piksel.
        static Material litStand;
        public static Material LitStand
        {
            get
            {
                if (!litStand)
                {
                    var sh = Resources.Load<Shader>("Shaders/DZSpriteStand");
                    if (!sh) sh = Shader.Find("DeadZone/SpriteLitStand");
                    litStand = sh && sh.isSupported ? new Material(sh) { name = "DZSpriteLitStand" } : Lit;
                }
                return litStand;
            }
        }
        // sama, tapi cahaya diambil tepat di bawah (benda tegak / bertumpuk: gerbang, mobil, peti)
        static Material litDown;
        public static Material LitDown
        {
            get
            {
                if (!litDown)
                {
                    var st = LitStand;
                    if (st == Lit) litDown = Lit;
                    else { litDown = new Material(st) { name = "DZSpriteLitDown" }; litDown.SetFloat("_Vertical", 1f); }
                }
                return litDown;
            }
        }

        // boss: sama dengan LitStand, tapi terang senter dilandaikan (_Knee) supaya detail kulitnya tetap terlihat
        static Material litBoss;
        public static Material LitBoss
        {
            get
            {
                if (!litBoss) { var st = LitStand; if (st == Lit) return Lit; litBoss = new Material(st) { name = "DZSpriteLitBoss" }; litBoss.SetFloat("_Knee", 0.3f); }
                return litBoss;
            }
        }

        // zombie: sama, batasnya lebih longgar supaya tetap terang tetapi baju dan kulit pucatnya tidak jadi putih polos
        static Material litZombie;
        public static Material LitZombie
        {
            get
            {
                if (!litZombie) { var st = LitStand; if (st == Lit) return Lit; litZombie = new Material(st) { name = "DZSpriteLitZombie" }; litZombie.SetFloat("_Knee", 0.5f); }
                return litZombie;
            }
        }

        public static Material Unlit => unlit ? unlit : (unlit = Mat("Shaders/DZSpriteUnlit", "DeadZone/SpriteUnlit"));
        public static Material Flash => flash ? flash : (flash = Mat("Shaders/DZSpriteFlash", "DeadZone/SpriteFlash"));
        public static Material Additive => additive ? additive : (additive = Mat("Shaders/DZSpriteAdditive", "DeadZone/SpriteAdditive"));

        static Material Mat(string res, string shaderName)
        {
            var sh = Resources.Load<Shader>(res);
            if (!sh) sh = Shader.Find(shaderName);
            if (!sh) { Debug.LogError("[DeadZone] Shader hilang: " + shaderName); return Lit; }
            return new Material(sh) { name = shaderName };
        }

        public static SpriteRenderer MakeSprite(string goName, Transform parent, Sprite s, int order, Material mat = null)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.sharedMaterial = mat ? mat : Lit;
            return sr;
        }
    }

    // Urutan gambar karakter berdiri (gaya 3/4): makin bawah di layar makin depan.
    // Rentang sortingOrder 1..43, di bawah tracer (45) dan efek (50), di atas pickup/prop.
    public class DepthSort : MonoBehaviour
    {
        public SpriteRenderer[] renderers;
        public int[] offsets;
        public Transform feet;

        public static int OrderFor(float y)
        {
            float cy = CameraRig.I ? CameraRig.I.Focus.y : 0f;
            int k = Mathf.Clamp(Mathf.RoundToInt((y - cy) * 2f), -10, 10);
            return 22 - 2 * k;
        }

        void LateUpdate()
        {
            if (renderers == null) return;
            int o = OrderFor((feet ? feet : transform).position.y);
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i]) renderers[i].sortingOrder = o + (offsets != null && i < offsets.Length ? offsets[i] : 0);
        }
    }

    // Animator sprite sederhana (frame + fps). Lebih ringan daripada Animator untuk horde.
    public class SpriteAnim : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
        public float speed = 1f;
        public bool unscaled;
        public System.Action onDone;
        float t;
        int last = -1;
        public bool Done { get; private set; }

        public void Play(Sprite[] f, float framesPerSec, bool looping = true, bool restart = false)
        {
            if (f == frames && !restart && !Done) { fps = framesPerSec; loop = looping; return; }
            frames = f; fps = framesPerSec; loop = looping; t = 0; last = -1; Done = false;
            Apply(0);
        }

        public float Progress => frames == null || frames.Length == 0 ? 1f : Mathf.Clamp01(t * fps / frames.Length);

        void Update()
        {
            if (frames == null || frames.Length == 0 || Done) return;
            t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) * speed;
            int i = Mathf.FloorToInt(t * fps);
            if (i >= frames.Length)
            {
                if (loop) { t -= frames.Length / fps; i %= frames.Length; }
                else { i = frames.Length - 1; Done = true; Apply(i); var cb = onDone; onDone = null; cb?.Invoke(); return; }
            }
            Apply(i);
        }

        void Apply(int i)
        {
            if (i == last || !target || frames == null || frames.Length == 0) return;
            last = i;
            target.sprite = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
        }
    }
}

namespace DeadZone
{
    // Light2D dibuat dari salinan Global Light 2D bawaan scene agar "Target Sorting Layers" sudah benar.
    public static class LightKit
    {
        static UnityEngine.Rendering.Universal.Light2D template;
        internal static void ResetStatics() { template = null; }

        public static void Capture()
        {
            var all = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all.Length > 0 && !template)
            {
                all[0].gameObject.SetActive(false); // cegah "more than one global light" saat disalin
                template = Object.Instantiate(all[0]);
                template.name = "Light2D Template";
                template.gameObject.SetActive(false);
                Object.DontDestroyOnLoad(template.gameObject);
            }
            foreach (var l in all) if (l != template) Object.Destroy(l.gameObject);
        }

        public static UnityEngine.Rendering.Universal.Light2D Make(string name, Transform parent, UnityEngine.Rendering.Universal.Light2D.LightType type)
        {
            UnityEngine.Rendering.Universal.Light2D l;
            GameObject go;
            if (template)
            {
                go = Object.Instantiate(template.gameObject, parent); // salinan masih nonaktif
                l = go.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
            }
            else
            {
                go = new GameObject();
                go.transform.SetParent(parent, false);
                l = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            }
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var f = typeof(UnityEngine.Rendering.Universal.Light2D).GetField("m_ApplyToSortingLayers",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(l, SortingLayer.layers.Select(s => s.id).ToArray());
            l.lightType = type;
            l.color = Color.white;
            l.intensity = 1f;
            go.SetActive(true); // aktifkan setelah tipe diganti agar tidak ada global light ganda
            FarCull.Add(l);
            return l;
        }
    }
}
