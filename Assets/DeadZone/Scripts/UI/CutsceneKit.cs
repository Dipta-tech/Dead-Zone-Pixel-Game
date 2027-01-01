using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Bahan cutscene pembuka 3D (IntroCutscene): gambar dari Resources/Art/cut (Tools/art/make_cutscene.ps1),
    // pemeran yang berdiri di dunia game (zombie beranimasi v3, pemain berkemeja), pecahan kaca, dan alat bantu UI.
    public static class CutsceneKit
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite[]> strips = new Dictionary<string, Sprite[]>();
        static Texture2D soft, shard;

        public static void ResetStatics() { sprites.Clear(); strips.Clear(); made.Clear(); soft = shard = null; }

        public static Texture2D Tex(string n) => Resources.Load<Texture2D>("Art/cut/" + n);

        // untuk UI (ukuran asli piksel)
        public static Sprite Spr(string n) => World(n, 100f, new Vector2(0.5f, 0.5f));

        // untuk dunia: ppu = piksel per unit, pivot 0..1
        public static Sprite World(string n, float ppu, Vector2 pivot)
        {
            string key = n + "#" + ppu + "#" + pivot.x + "," + pivot.y;
            if (sprites.TryGetValue(key, out var s) && s) return s;
            var t = Tex(n); if (!t) { Debug.LogWarning("Cutscene: gambar tidak ada: " + n); t = Texture2D.whiteTexture; }
            t.wrapMode = TextureWrapMode.Clamp;
            s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, ppu, 0, SpriteMeshType.FullRect);
            return sprites[key] = s;
        }

        // strip animasi zombie v3, sama dengan Enemy.AnimStrip: frame 2x + celah 8 px, telapak kaki 12 px dari dasar
        public static Sprite[] Strip(string n)
        {
            if (strips.TryGetValue(n, out var c) && c.Length > 0 && c[0]) return c;
            var tex = Resources.Load<Texture2D>("Art/hd/" + n);
            if (!tex) { Debug.LogWarning("Cutscene: strip zombie tidak ada: " + n); return strips[n] = new Sprite[0]; }
            const int g = 8; int cell = tex.height, sz = cell - 2 * g, cnt = tex.width / cell;
            var res = new Sprite[cnt];
            for (int i = 0; i < cnt; i++) res[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), new Vector2(0.5f, 12f / sz), 128f, 0, SpriteMeshType.FullRect);
            return strips[n] = res;
        }

        // ---- tekstur kecil buatan kode
        static Texture2D Make(int w, int h, Func<float, float, float> a)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a((x + 0.5f) / w, (y + 0.5f) / h)) * 255));
            t.SetPixels32(px); t.Apply(); return t;
        }
        public static Sprite Soft => SpriteOf(soft ? soft : soft = Make(64, 64, (u, v) => { float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f; return Mathf.Pow(Mathf.Clamp01(1f - d), 2f); }), 64f);
        public static Sprite Shard => SpriteOf(shard ? shard : shard = Make(32, 32, (u, v) => v < 1f - u * 0.9f && v > u * 0.25f ? 0.9f : 0f), 160f);
        static readonly Dictionary<Texture2D, Sprite> made = new Dictionary<Texture2D, Sprite>();
        static Sprite SpriteOf(Texture2D t, float ppu)
        {
            if (made.TryGetValue(t, out var s) && s) return s;
            return made[t] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), ppu);
        }

        // ---- RectTransform & Image
        public static RectTransform Node(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot; rt.sizeDelta = size; rt.anchoredPosition = pos; return rt;
        }
        public static Image Img(string name, Transform parent, Sprite s, Vector2 anchor, Vector2 pos, Vector2 pivot, float scale = 1f)
        {
            var rt = Node(name, parent, anchor, pos, s ? s.rect.size : Vector2.one * 8, pivot);
            var im = rt.gameObject.AddComponent<Image>(); im.sprite = s; im.raycastTarget = false; rt.localScale = Vector3.one * scale; return im;
        }
        public static Image Stretch(string name, Transform parent, Color c)
        {
            var rt = Node(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f)); rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var im = rt.gameObject.AddComponent<Image>(); im.color = c; im.raycastTarget = false; return im;
        }

        // ---- sprite berdiri di dunia (selalu menghadap kamera miring)
        public static SpriteRenderer Stand(string name, Transform parent, Sprite s, Vector3 pos, int order, Material mat)
        {
            var sr = Art.MakeSprite(name, parent, s, order, mat);
            sr.transform.position = pos;
            sr.gameObject.AddComponent<Billboard>().target = sr.transform;
            return sr;
        }

        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        public static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
        public static float EaseIn(float t) { t = Mathf.Clamp01(t); return t * t; }
        public static float Seg(float t, float a, float b) => Mathf.Clamp01((t - a) / Mathf.Max(0.0001f, b - a));
    }

    // ------------------------------------------------------------ zombie pemeran: strip v3 asli (jalan/diam/serang), digerakkan sutradara
    public class CutZombie : MonoBehaviour
    {
        public Vector2 vel;                 // kecepatan di tanah (unit/detik)
        public bool attack;                 // memutar frame serangan
        public int order = int.MinValue;    // urutan gambar tetap (di dalam tabung); MinValue = ikut posisi
        public float lift;                  // terangkat dari tanah (unit, di atas alas tabung)
        public float jitter;                // kejang (0..1)
        public bool faceLeft;
        public bool runner;
        public Color tint = Color.white;
        SpriteRenderer sr, shadow; Sprite[] walk, idle, atk; Sprite dead;
        float ph, atkT, lean, flyT = -1f, spin, h, hv; Vector2 flyV;
        // mati: shot = roboh ditembak (tersentak -> lutut lemas -> jatuh -> menghantam tanah), selain itu terlempar mobil
        bool shot, landed; int style; float side, deathAng, roll, lay;

        public static CutZombie Make(Transform parent, string kind, int skin, Vector2 pos)
        {
            var go = new GameObject("CutZombie " + kind); go.transform.SetParent(parent, false); go.transform.position = pos;
            var z = go.AddComponent<CutZombie>();
            string n = "v3/zs_" + kind + "_" + skin;
            z.walk = CutsceneKit.Strip(n + "_walk"); z.idle = CutsceneKit.Strip(n + "_idle"); z.atk = CutsceneKit.Strip(n + "_attack");
            if (z.idle.Length == 0) z.idle = z.walk; if (z.atk.Length == 0) z.atk = z.idle;
            var dd = CutsceneKit.Strip(n + "_dead"); z.dead = dd.Length > 0 ? dd[0] : null;
            z.runner = kind == "runner";
            z.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            z.shadow.color = new Color(0, 0, 0, 0.5f); z.shadow.transform.localScale = new Vector3(0.62f, 0.3f, 1f);
            z.sr = Art.MakeSprite("sprite", go.transform, z.idle.Length > 0 ? z.idle[0] : null, Order.Enemy, Art.LitZombie);
            z.ph = UnityEngine.Random.value * 6f;
            z.faceLeft = UnityEngine.Random.value < 0.5f;
            return z;
        }

        public void Attack() { if (!attack) { attack = true; atkT = 0f; } }
        // ditabrak mobil: terlempar, terguling setengah putaran di udara, menghantam aspal lalu terseret sampai diam
        public void Fling(Vector2 v)
        {
            Die(false); flyV = v; hv = 5.5f;
            spin = UnityEngine.Random.Range(140f, 230f) * (v.x > 0 ? -1f : 1f);
        }
        // ditembak dari arah dir: tersentak, lutut lemas, lalu roboh (ke belakang / tersungkur / ambruk ke samping)
        public void Kill(Vector2 dir)
        {
            Die(true); float r = UnityEngine.Random.value;
            style = runner && vel.magnitude > 1.5f ? 1 : r < 0.55f ? 0 : r < 0.8f ? 2 : 1;
            float face = faceLeft ? -1f : 1f; side = style == 1 ? -face : face;
            flyV = style == 1 ? vel * 0.5f : dir.normalized * 2f; hv = 0f;
        }
        void Die(bool byShot)
        {
            flyT = 0f; shot = byShot; landed = false; roll = lean; lay = 0f; h = 0f; attack = false;
            deathAng = UnityEngine.Random.Range(80f, 96f);
        }
        void Land(Vector2 at)
        {
            landed = true;
            float r = roll * Mathf.Deg2Rad, len = sr.sprite ? sr.sprite.bounds.size.y : 1.4f;
            var axis = new Vector2(-Mathf.Sin(r), Mathf.Cos(r));
            FX.I?.Dust(at + axis * len * 0.45f);
            FX.I?.BloodSplat(at + axis * len * 0.7f, true, 0.8f);
            AudioManager.I?.Play("sfx_body_fall", 0.4f, 0.12f, at);
        }
        public bool Flying => flyT >= 0f;
        public float FlyTime => flyT;
        // dipakai ulang (latar lobby): berdiri lagi di tempat baru
        public void Revive(Vector2 pos)
        {
            flyT = -1f; h = 0f; hv = 0f; attack = false; vel = Vector2.zero; lean = 0f; roll = 0f; lay = 0f; sr.transform.localScale = Vector3.one;
            transform.position = pos; var c = sr.color; c.a = 1f; sr.color = c; shadow.enabled = true;
        }

        public void Tick(float dt)
        {
            if (!sr || sr.sprite == null && walk.Length == 0) return;
            var up = View.Upright;
            if (flyT >= 0f)
            {
                flyT += dt; float sy = 1f;
                transform.position += (Vector3)(flyV * dt);
                if (shot)
                {
                    flyV *= Mathf.Exp(-(landed ? 9f : 4.5f) * dt);
                    float jolt = style == 1 ? -0.5f : 1f, fc = faceLeft ? -1f : 1f;
                    float a0 = 0.09f, a1 = style == 2 ? 0.44f : 0.22f, a2 = a1 + (style == 2 ? 0.3f : 0.34f), T = flyT;
                    if (T >= a0 && dead) sr.sprite = dead;
                    if (T < a0) { float q = T / a0; roll = fc * 10f * jolt * Mathf.Sin(q * 1.571f); sy = 1f + 0.05f * q; }
                    else if (T < a1) { float q = Mathf.SmoothStep(0f, 1f, (T - a0) / (a1 - a0)); roll = fc * 10f * jolt * (1f - q) + side * 14f * q; sy = 1f - (style == 2 ? 0.4f : 0.12f) * q; }
                    else if (T < a2) { float q = (T - a1) / (a2 - a1), g = q * q; roll = side * Mathf.Lerp(14f, deathAng, g); lay = g; sy = Mathf.Lerp(style == 2 ? 0.6f : 0.88f, 1f, q); }
                    else
                    {
                        float u = T - a2, e = Mathf.Exp(-u * 9f);
                        roll = side * (deathAng + 6f * e * Mathf.Sin(u * 26f)); lay = 1f - 0.1f * e * Mathf.Abs(Mathf.Sin(u * 18f));
                        if (!landed) Land(transform.position);
                    }
                }
                else
                {
                    flyV *= 1f - 1.6f * dt;
                    hv -= 16f * dt; h = Mathf.Max(0f, h + hv * dt);
                    if (h <= 0f && hv < 0f) { hv = -hv * 0.22f; spin *= 0.25f; flyV *= 0.5f; if (!landed) Land(transform.position); }
                    roll = lean + spin * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, flyT / 0.6f));
                    lay = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((flyT - 0.1f) / 0.45f));
                    if (atk.Length > 0) sr.sprite = lay > 0.6f && dead ? dead : atk[Mathf.Min(atk.Length - 1, 6)];
                }
                sr.transform.localPosition = new Vector3(0, 0, -h);
                sr.transform.localRotation = Billboard.Pose(roll, lay);
                sr.transform.localScale = new Vector3(2f - sy, sy, 1f);
                sr.sortingOrder = DepthSort.OrderFor(transform.position.y);
                shadow.enabled = h < 0.6f && lay < 0.5f;
                if (flyT > 2.4f) { var c = sr.color; c.a = Mathf.MoveTowards(c.a, 0f, dt * 2f); sr.color = c; }
                return;
            }
            transform.position += (Vector3)(vel * dt);
            float spd = vel.magnitude; bool moving = spd > 0.12f;
            if (Mathf.Abs(vel.x) > 0.08f) faceLeft = vel.x < 0;
            sr.flipX = faceLeft;
            float face = faceLeft ? -1f : 1f, tgt;
            if (attack)
            {
                atkT += dt * 2.6f;
                if (atk.Length > 0) sr.sprite = atk[Mathf.Min(atk.Length - 1, (int)(atkT * atk.Length))];
                tgt = -face * 10f;
            }
            else
            {
                ph += dt * (moving ? (runner ? 14f : 7.5f) * Mathf.Clamp(spd / (runner ? 4f : 0.9f), 0.45f, 1.6f) : 2.4f);
                var cyc = moving ? walk : idle;
                if (cyc.Length > 0) sr.sprite = cyc[(int)(ph / (2f * Mathf.PI) * cyc.Length) % cyc.Length];
                tgt = moving ? -face * (runner ? 9f : 3.5f) : 0f;
            }
            lean = Mathf.Lerp(lean, tgt, 1f - Mathf.Exp(-10f * dt));
            float jx = jitter > 0f ? (Mathf.PerlinNoise(Time.time * 23f, 1.3f) - 0.5f) * 0.16f * jitter : 0f;
            float jr = jitter > 0f ? (Mathf.PerlinNoise(Time.time * 17f, 7.1f) - 0.5f) * 18f * jitter : 0f;
            sr.transform.localPosition = new Vector3(jx, 0f, -lift);
            sr.transform.localRotation = up * Quaternion.Euler(0, 0, lean + jr);
            sr.color = new Color(tint.r, tint.g, tint.b, sr.color.a);
            sr.sortingOrder = order != int.MinValue ? order : DepthSort.OrderFor(transform.position.y);
            shadow.enabled = lift <= 0.01f;
        }
    }

    // ------------------------------------------------------------ pemain pemeran: rangka game (SoldierRig) berkemeja putih, tanpa senjata
    public class CutHero : MonoBehaviour
    {
        public SoldierRig rig;
        public Vector2 vel;
        public bool left, aim;
        public Vector2 aimAt;
        SpriteRenderer shadow, handle, blade, glint;
        float knifeT = -1f;

        public static CutHero Make(Transform parent, Vector2 pos)
        {
            var go = new GameObject("CutHero"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var h = go.AddComponent<CutHero>();
            h.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            h.shadow.color = new Color(0, 0, 0, 0.55f); h.shadow.transform.localScale = new Vector3(0.55f, 0.26f, 1f);
            h.rig = SoldierRig.Create(go.transform, SoldierLook.Exec, WeaponId.Pistol);
            h.rig.HideGun(true);
            h.rig.SetHands(SoldierArt.Hand("exec_trigger"), SoldierArt.Hand("exec_support"));
            // pisau lipat di genggaman (disembunyikan sampai diambil dari saku)
            var mount = h.rig.GunMount;
            h.handle = Art.MakeSprite("knifeHandle", mount, CutsceneKit.World("knife_handle", 900f, new Vector2(0.3f, 0.5f)), 9, Art.LitStand);
            h.blade = Art.MakeSprite("knifeBlade", mount, CutsceneKit.World("knife_blade", 1000f, new Vector2(0.03f, 0.5f)), 9, Art.LitStand);
            h.blade.transform.localPosition = new Vector3(0.11f, 0.004f, 0f);
            h.glint = Art.MakeSprite("knifeGlint", mount, CutsceneKit.Soft, 10, Art.Additive);
            h.glint.transform.localPosition = new Vector3(0.3f, 0f, 0f);
            h.handle.enabled = h.blade.enabled = h.glint.enabled = false;
            return h;
        }

        // tentara (latar lobby): rangka pemain biasa dengan senapan
        public static CutHero MakeSoldier(Transform parent, Vector2 pos) => MakeSoldier(parent, pos, SoldierLook.Hero, WeaponId.Rifle);
        // figuran adegan di dalam permainan (mis. tentara penjaga truk evakuasi): wajah & senjata sendiri, tampil di kamera 3D miring
        public static CutHero MakeSoldier(Transform parent, Vector2 pos, SoldierLook look, WeaponId gun, bool world)
        {
            var h = MakeSoldier(parent, pos, look, gun); h.name = "CutSoldier";
            if (world) { h.rig.SoftTurn = true; h.rig.Enable3D(); }
            return h;
        }
        static CutHero MakeSoldier(Transform parent, Vector2 pos, SoldierLook look, WeaponId gun)
        {
            var go = new GameObject("MenuSoldier"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var h = go.AddComponent<CutHero>();
            h.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            h.shadow.color = new Color(0, 0, 0, 0.55f); h.shadow.transform.localScale = new Vector3(0.55f, 0.26f, 1f);
            h.rig = SoldierRig.Create(go.transform, look, gun);
            h.knifeT = -1f;
            return h;
        }

        public void Show(bool on) { rig.SetVisible(on); shadow.enabled = on; if (!on && handle) handle.enabled = blade.enabled = glint.enabled = false; }
        // pisau keluar dari saku, bilahnya dikibaskan terbuka
        public void Knife() { knifeT = 0f; handle.enabled = blade.enabled = true; }

        public void Tick(float dt)
        {
            transform.position += (Vector3)(vel * dt);
            rig.Face(left);
            rig.motion.aiming = aim;
            Vector2 p = transform.position;
            rig.Tick(dt, aim ? aimAt : p + new Vector2(left ? -4f : 4f, -0.5f), vel, -1f, 0f);
            if (knifeT >= 0f)
            {
                knifeT += dt;
                float k = Mathf.Clamp01(knifeT / 0.12f);
                blade.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(178f, 0f, k * k));
                float g = Mathf.Clamp01(1f - Mathf.Abs(knifeT - 0.16f) / 0.22f);
                glint.enabled = g > 0.01f; glint.color = new Color(1f, 1f, 1f, g); glint.transform.localScale = Vector3.one * (0.25f + 0.5f * g);
            }
        }
    }

    // ------------------------------------------------------------ pecahan kaca: terlempar, jatuh, berkilau, lalu pudar
    public class CutShards
    {
        class S { public SpriteRenderer sr; public Vector3 p, v; public float ang, spin, life, a; }
        readonly List<S> list = new List<S>();
        readonly Transform parent;
        public CutShards(Transform parent) { this.parent = parent; }

        public void Burst(Vector3 at, Vector2 dir, int n, float speed, Color c)
        {
            for (int i = 0; i < n; i++)
            {
                var sr = Art.MakeSprite("shard", parent, CutsceneKit.Shard, 45, Art.LitStand); // kena cahaya ruangan, tidak menyala sendiri
                var d = (dir + UnityEngine.Random.insideUnitCircle * 0.9f).normalized * UnityEngine.Random.Range(0.3f, 1f) * speed;
                var s = new S { sr = sr, p = at + new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), 0f, UnityEngine.Random.Range(-1.4f, 0f)), v = new Vector3(d.x, d.y, -UnityEngine.Random.Range(1f, 4f)), ang = UnityEngine.Random.value * 360f, spin = UnityEngine.Random.Range(-900f, 900f), life = UnityEngine.Random.Range(1.2f, 2.2f) };
                s.a = c.a; sr.color = c; sr.transform.localScale = Vector3.one * UnityEngine.Random.Range(0.4f, 1.1f);
                list.Add(s);
            }
        }

        public void Tick(float dt)
        {
            var up = View.Upright;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var s = list[i];
                s.life -= dt;
                if (s.life <= 0f || !s.sr) { if (s.sr) UnityEngine.Object.Destroy(s.sr.gameObject); list.RemoveAt(i); continue; }
                s.v.z += 11f * dt; s.p += s.v * dt;
                if (s.p.z > 0f) { s.p.z = 0f; s.v *= 0.25f; s.v.z = -Mathf.Abs(s.v.z) * 0.3f; s.spin *= 0.3f; }
                s.ang += s.spin * dt;
                s.sr.transform.position = s.p;
                s.sr.transform.rotation = up * Quaternion.Euler(0, 0, s.ang);
                var c = s.sr.color; c.a = s.a * Mathf.Min(1f, s.life * 0.8f) * (0.75f + 0.25f * Mathf.Sin(Time.time * 30f + i)); s.sr.color = c;
            }
        }
    }
}
