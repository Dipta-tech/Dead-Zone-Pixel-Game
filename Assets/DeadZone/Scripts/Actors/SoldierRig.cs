using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DeadZone
{
    // Sprite potongan rangka tentara (Tools/art/make_soldier.ps1 & make_guns.ps1).
    public static class SoldierArt
    {
        static readonly Dictionary<string, Sprite[]> legs = new Dictionary<string, Sprite[]>();
        static Sprite[] flash;
        static readonly Dictionary<int, Sprite> sup = new Dictionary<int, Sprite>();
        internal static void ResetStatics() { legs.Clear(); flash = null; sup.Clear(); }

        // Peredam (silencer) dari armory: tabung baja gelap yang disambung di ujung laras. Panjang dalam piksel senjata (GunPPU).
        public static float SupLen(WeaponId w) => w == WeaponId.Sniper ? 18f : w == WeaponId.Pistol ? 12f : w == WeaponId.Smg ? 13f : 15f;
        public static Sprite Suppressor(WeaponId w)
        {
            int len = Mathf.RoundToInt(SupLen(w));
            if (sup.TryGetValue(len, out var s) && s) return s;
            const int S = 6;                        // supersampling: tetap halus walau senjata diperbesar
            const float thick = 4.6f;               // tebal tabung (piksel senjata)
            int W = len * S, H = Mathf.CeilToInt((thick + 1.2f) * S);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "suppressor_" + len };
            var px = new Color32[W * H];
            float half = thick * 0.5f * S, cy = H * 0.5f;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float gx = (x + 0.5f) / S;                          // posisi di sepanjang tabung (piksel senjata)
                    float hh = half;
                    if (gx < 1.6f) hh = half * 0.72f;                    // ulir sambungan ke laras, lebih kecil
                    float tip = len - gx; if (tip < 0.9f) hh *= Mathf.Lerp(0.82f, 1f, tip / 0.9f); // ujung depan dibulatkan
                    float dy = (y + 0.5f) - cy, d = hh - Mathf.Abs(dy);
                    float a = Mathf.Clamp01(d + 0.5f);
                    if (a <= 0f) { px[y * W + x] = new Color32(0, 0, 0, 0); continue; }
                    float n = Mathf.Clamp(dy / hh, -1f, 1f);            // -1 bawah .. 1 atas (cahaya dari atas)
                    float lam = 0.42f + 0.58f * Mathf.Sqrt(1f - n * n) * (0.65f + 0.35f * n);
                    float spec = Mathf.Exp(-Mathf.Pow((n - 0.5f) / 0.13f, 2f)) * 0.42f;
                    float v = 0.15f * lam + spec;
                    if (gx < 1.6f) v *= 0.8f;
                    if (Mathf.Abs(gx - 2.4f) < 0.35f || Mathf.Abs(gx - (len - 2.2f)) < 0.3f) v *= 0.55f; // alur cincin
                    if (tip < 0.5f) v *= 0.6f;                           // muka depan lebih gelap
                    float r = v * 0.96f, g = v, b = v * 1.06f;
                    px[y * W + x] = new Color32((byte)(Mathf.Clamp01(r) * 255), (byte)(Mathf.Clamp01(g) * 255), (byte)(Mathf.Clamp01(b) * 255), (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply(false, true);
            s = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), Balance.GunPPU * S, 0, SpriteMeshType.FullRect);
            s.name = tex.name; sup[len] = s;
            return s;
        }

        const float PadX = 24, PadTop = 12, PadBot = 4; // sama dengan Soldier.cs
        public static Sprite Body(SoldierLook k, string part, float px, float py) =>
            Art.Image("v3/rig/" + k.name + "_" + part, k.ppu * 0.5f, new Vector2((px + PadX) / (k.w + 2 * PadX), 1f - (py + PadTop) / (k.h + PadTop + PadBot)));
        public static Sprite Limb(SoldierLook k, string part, float len)
        {
            float w = Mathf.Ceil((len + 32f) / 2f) * 2f;
            return Art.Image("v3/rig/" + k.name + "_" + part, k.ppu * 0.5f / k.armK, new Vector2(16f / w, 0.5f));
        }
        public static Sprite Hand(string n) => Art.Image("v3/rig/hand_" + n, 66.5f, new Vector2(0.5f, 0.5f));
        public static Sprite Gun(WeaponDef w, bool part) => Art.Image("v3/rig/" + (part ? "gunm_" : "gunb_") + w.key, Balance.GunPPU, w.gripPivot);

        // kilatan moncong: 0-1 menyala, 2-3 memudar; pivot di ujung laras, 1 cell = 1,6 unit (Tools/art/Flash.cs)
        public static Sprite[] Flash()
        {
            if (flash != null && flash.Length > 0 && flash[0]) return flash;
            var tex = Resources.Load<Texture2D>("Art/hd/v3/rig/flash");
            if (!tex) { Debug.LogError("[DeadZone] Sprite kilatan tidak ditemukan"); return new Sprite[0]; }
            const int g = 8;
            int cell = tex.height, sz = cell - 2 * g, n = tex.width / cell;
            flash = new Sprite[n];
            for (int i = 0; i < n; i++) flash[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), new Vector2(0.16f, 0.5f), sz / 1.6f, 0, SpriteMeshType.FullRect);
            return flash;
        }

        // batang cahaya senter: kerucut 1 x 1 unit, pivot di lensa (kiri tengah), memudar ke ujung & tepi
        static Sprite beam;
        public static Sprite Beam()
        {
            if (beam) return beam;
            const int W = 128, H = 128;
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = Mathf.Abs((y + 0.5f) / H * 2f - 1f), hw = 0.035f + 0.93f * u; // setengah lebar kerucut
                    float e = Mathf.Clamp01(1f - v / hw); e = e * e * (3f - 2f * e);
                    float core = Mathf.Exp(-v * v / (hw * hw * 0.12f));
                    float a = (e * 0.55f + core * 0.45f) * Mathf.Pow(1f - u, 1.7f) / (0.35f + 1.6f * u) * 0.8f;
                    px[x + y * W] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "LampBeam", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels32(px); t.Apply(false, true);
            return beam = Sprite.Create(t, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), W, 0, SpriteMeshType.FullRect);
        }

        // frame 0 = berdiri, 1..n = satu siklus langkah. part: legs (jalan), run (lari), low (0-4 duduk, 5-9 jongkok)
        public static Sprite[] Legs(SoldierLook k, string part = "legs")
        {
            string key = k.name + "_" + part;
            if (legs.TryGetValue(key, out var c) && c.Length > 0 && c[0]) return c;
            var tex = Resources.Load<Texture2D>("Art/hd/v3/rig/" + key);
            if (!tex) { Debug.LogError("[DeadZone] Sprite kaki tidak ditemukan: " + key); return new Sprite[0]; }
            const int g = 8;
            int cell = tex.height, sz = cell - 2 * g, n = tex.width / cell;
            var res = new Sprite[n];
            var pivot = new Vector2(0.5f + (k.foot - k.w * 0.5f) * 2f / sz, PadBot * 2f / sz);
            for (int i = 0; i < n; i++)
            {
                res[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), pivot, k.ppu * 2f, 0, SpriteMeshType.FullRect);
                res[i].name = key + "_" + i;
            }
            legs[key] = res;
            return res;
        }
    }

    // Keadaan animasi tentara (dipakai rangka dunia dan rangka menu): fase langkah, recoil, reload, dll.
    public class SoldierMotion
    {
        public readonly SoldierPose pose = new SoldierPose();
        public WeaponId weapon;
        public bool aiming = true;
        public bool unarmed;
        public int shells = 4; // selongsong yang sedang diisi (reload shotgun)
        float readyV = 1f, kick, shotT = 9f, swap, toss = -1f, hurt, move;
        readonly float seed = (count++ % 16) * 0.63f; // napas tiap tentara tidak serempak (bukan Random: dilarang Unity di konstruktor)
        static int count;
        public int legFrame;
        public bool sit, kneel;     // duduk / jongkok (survivor & hero: menekuk lutut)
        public float brace;         // 0..1 menahan hentakan tembakan beruntun (dihaluskan di sini)
        float lowV, gestT, braceV;
        public float Low => lowV;   // 0 berdiri .. 1 sudah duduk / jongkok

        public GunHold Hold => GunHold.All[(int)weapon];
        public void Raise() { readyV = 1f; }
        public void Shot() { kick = 1f; shotT = 0f; readyV = 1f; }
        public void Swap(WeaponId w) { weapon = w; swap = 1f; shotT = 9f; kick = 0f; }
        public void Toss() { toss = 0.26f; }
        public void Hurt() { hurt = 1f; }

        // speed = laju di tanah (unit/dtk), forward = false bila berjalan mundur dari arah hadap
        public void Tick(SoldierLook look, float dt, float time, float aimDeg, float speed, bool forward, float reload01, float wave, int legCount)
        {
            float target = speed < 0.25f ? 0f : Mathf.Clamp(speed / Balance.WalkSpeed, 0.55f, 1.5f);
            move = Mathf.MoveTowards(move, target, dt * 7f);
            if (target > 0f) pose.phase = Mathf.Repeat(pose.phase + (forward ? 1f : -1f) * dt * 2f * Mathf.PI * (0.55f + 0.36f * speed), 2f * Mathf.PI);
            else pose.phase = 0f;
            legFrame = target > 0f && legCount > 1 ? 1 + (int)(pose.phase / (2f * Mathf.PI) * (legCount - 1)) % (legCount - 1) : 0;
            kick *= Mathf.Exp(-15f * dt); shotT += dt;
            swap = Mathf.MoveTowards(swap, 0f, dt / Balance.SwitchTime);
            hurt = Mathf.MoveTowards(hurt, 0f, dt * 5f);
            if (toss >= 0f) { toss += dt / 0.5f; if (toss >= 1f) toss = -1f; }
            readyV = Mathf.MoveTowards(readyV, aiming ? 1f : 0f, dt * (aiming ? 9f : 3.5f));
            lowV = Mathf.MoveTowards(lowV, sit || kneel ? 1f : 0f, dt * (sit ? 1.9f : 4.5f)); if (lowV <= 0f || sit) pose.sitting = sit; // turun / bangkit bertahap
            pose.low = Mathf.Ceil(lowV * 5f - 0.001f) / 5f; pose.dt = dt; gestT += dt; pose.gestT = gestT;
            braceV = Mathf.MoveTowards(braceV, brace, dt * (brace > braceV ? 6f : 2.4f)); pose.brace = braceV;
            pose.aim = aimDeg; pose.ready = readyV * readyV * (3f - 2f * readyV); pose.move = move; pose.time = time + seed;
            pose.kick = kick; pose.shotT = shotT; pose.reload = reload01; pose.swap = swap; pose.toss = toss; pose.hurt = hurt; pose.wave = wave; pose.unarmed = unarmed; pose.shells = shells;
            pose.Solve(look, Hold);
        }
    }

    // Rangka tentara di dunia game: hero & survivor. Semua bagian berada di satu bidang yang berdiri menghadap
    // kamera, diurutkan sebagai satu kesatuan (SortingGroup) dengan karakter lain.
    public partial class SoldierRig : MonoBehaviour
    {
        public SoldierLook look;
        public readonly SoldierMotion motion = new SoldierMotion();
        public bool Left { get; private set; }
        SortingGroup group;
        Transform flip;
        SpriteRenderer legs, torso, head, farU, farF, farH, gun, mag, nearU, nearF, nearH;
        SpriteRenderer[] all;
        Sprite torsoF, torsoB, headF, headB; // tampak depan & belakang
        Sprite torsoFM, torsoBM, headT, headK; // tulisan rompi untuk hadap kiri, mulut terbuka, mata terpejam
        float blinkT, talkT;
        public bool talking; // bibir bergerak (hanya look.faces)
        SpriteRenderer muzzle; // kilatan tembakan, menempel di ujung laras
        float muzzleT;
        public bool MuzzleOn => muzzleT > 0f;
        // senter taktis di senjata: lensa menyala, silau, dan batang cahaya yang keluar dari lensa
        SpriteRenderer lampLens, lampFlare, lampBeam;
        Sprite[] legFr, runFr, lowFr;
        bool running; float turn = 1f;
        public bool SoftTurn;       // berbalik kiri-kanan lewat putaran badan singkat (NPC, tokoh cutscene): lewat tampak belakang, tidak dipipihkan
        SpriteRenderer itemN, itemF; // barang di tangan (makanan, karung)
        bool visible = true, dead, noGun, noLegs;
        SpriteRenderer sup; bool silencer, supOn; // peredam di ujung laras (armory)
        public bool shut;           // mata terpejam (tak sadar)
        float flashT, aimDeg, deadT;

        public static SoldierRig Create(Transform feet, SoldierLook look, WeaponId w)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(feet, false);
            var r = go.AddComponent<SoldierRig>();
            r.look = look;
            r.group = go.AddComponent<SortingGroup>();
            r.flip = new GameObject("Flip").transform;
            r.flip.SetParent(go.transform, false);
            r.legFr = SoldierArt.Legs(look);
            r.legs = r.Part("legs", r.legFr.Length > 0 ? r.legFr[0] : null, 2);
            r.torso = r.Part("torso", SoldierArt.Body(look, "torso", look.hipX, look.hipY), 3);
            r.head = r.Part("head", SoldierArt.Body(look, "head", look.neckX, look.neckY), 5);
            r.torsoF = r.torso.sprite; r.headF = r.head.sprite;
            r.torsoB = SoldierArt.Body(look, "torsob", look.hipX, look.hipY); r.headB = SoldierArt.Body(look, "headb", look.neckX, look.neckY);
            if (look.faces)
            {
                if (!look.still) { r.runFr = SoldierArt.Legs(look, "run"); r.lowFr = SoldierArt.Legs(look, "low"); }
                r.headT = SoldierArt.Body(look, "headt", look.neckX, look.neckY); r.headK = SoldierArt.Body(look, "headk", look.neckX, look.neckY); r.blinkT = Random.Range(0.5f, 4f);
                if (look.text) { r.torsoFM = SoldierArt.Body(look, "torsom", look.hipX, look.hipY); r.torsoBM = SoldierArt.Body(look, "torsobm", look.hipX, look.hipY); }
            }
            var u = SoldierArt.Limb(look, "upper", look.upper); var f = SoldierArt.Limb(look, "fore", look.fore);
            r.farU = r.Part("farUpper", u, 1); r.farF = r.Part("farFore", f, 6);
            r.mag = r.Part("mag", null, 7); r.gun = r.Part("gun", null, 8);
            r.farH = r.Part("farHand", SoldierArt.Hand("support"), 9); r.nearH = r.Part("nearHand", SoldierArt.Hand("trigger"), 10);
            r.nearF = r.Part("nearFore", f, 11); r.nearU = r.Part("nearUpper", u, 12);
            r.farU.color = r.farF.color = new Color(0.72f, 0.72f, 0.74f); r.farH.color = new Color(0.86f, 0.86f, 0.86f);
            r.muzzle = Art.MakeSprite("muzzleFlash", r.gun.transform, null, 13, Art.Additive);
            r.muzzle.enabled = false;
            r.lampBeam = Art.MakeSprite("lampBeam", r.gun.transform, SoldierArt.Beam(), 14, Art.Additive);
            r.lampFlare = Art.MakeSprite("lampFlare", r.gun.transform, Art.SoftGlow, 15, Art.Additive);
            r.lampLens = Art.MakeSprite("lampLens", r.gun.transform, Art.SoftGlow, 16, Art.Additive);
            r.Lamp(0f, 0f);
            if (look.faces) { var hn = SoldierArt.Hand(look.name + "_trigger"); r.SetHands(hn, look.armed ? SoldierArt.Hand(look.name + "_support") : hn); }
            r.all = new[] { r.legs, r.torso, r.head, r.farU, r.farF, r.farH, r.gun, r.mag, r.nearU, r.nearF, r.nearH };
            r.motion.weapon = w;
            r.SetGun(w);
            r.Tick(0f, (Vector2)feet.position + Vector2.right * 4f, Vector2.zero, -1f, 0f);
            return r;
        }

        SpriteRenderer Part(string n, Sprite s, int order) => Art.MakeSprite(n, flip, s, order, Art.LitStand);

        // pasang/lepas peredam (pemain yang membelinya di armory)
        public void SetSilencer(bool on) { silencer = on; SetGun(motion.weapon); }
        public bool Silenced => supOn;
        // ujung laras dalam piksel senjata: maju sepanjang peredam bila terpasang
        Vector2 MuzPx(WeaponDef d) => supOn ? d.muzzlePx + new Vector2(SoldierArt.SupLen(d.id) - 1.5f, 0f) : d.muzzlePx;

        void SetGun(WeaponId w)
        {
            var d = Balance.Weapons[(int)w];
            gun.sprite = SoldierArt.Gun(d, false); mag.sprite = SoldierArt.Gun(d, true);
            supOn = silencer && Balance.Silenceable(w);
            if (supOn)
            {
                if (!sup) sup = Art.MakeSprite("suppressor", gun.transform, null, 8, Art.LitStand);
                sup.sprite = SoldierArt.Suppressor(w);
                sup.transform.localPosition = (Vector3)((d.muzzlePx - new Vector2(1.5f, 0f)) / Balance.GunPPU);
            }
            if (sup) sup.enabled = supOn && gun.enabled;
            if (lampLens) lampLens.transform.localPosition = lampFlare.transform.localPosition = lampBeam.transform.localPosition = (Vector3)(d.lampPx / Balance.GunPPU);
            if (b3 != null) b3.SetGun(noGun ? (WeaponId?)null : w);
        }

        // Nyala senter di senjata. on = 0..1 (ikut kedip baterai), reach = panjang batang cahaya yang terlihat (unit, dipotong tembok).
        public float BeamSide = 1f;
        public void Lamp(float on, float reach)
        {
            bool vis = visible && !dead && on > 0.01f;
            Lamp3D(vis, on);
            lampLens.enabled = lampFlare.enabled = vis;
            // Batang cahaya gambar memudar hanya saat membidik lurus ke atas/bawah layar (BeamSide dari arah bidik di tanah,
            // diisi Player): di sana sorot Light2D di tanah sudah tampak sebagai batang cahaya, batang gambar membuatnya dobel.
            // (Dulu memakai sudut senjata di bidang tokoh, yang di kamera miring hampir selalu menukik -> senter hilang.)
            // Senjata diturunkan (lari, reload, melambai): laras menunduk padahal sorot di tanah tetap ke arah bidik, sehingga batang
            // gambar tampak sebagai senter kedua. Makin jauh laras dari arah bidik, makin pudar batangnya.
            float side = BeamSide * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11f, 22f, Mathf.Abs(LampSway))));
            lampBeam.enabled = vis && reach > 0.2f && side > 0.01f;
            if (!vis) return;
            float s = 1f / Mathf.Max(0.1f, motion.Hold.scale);
            // silau paling kuat saat senjata mengarah ke kamera (ke bawah layar)
            float toCam = Mathf.Clamp01(0.5f - 0.5f * Mathf.Sin(motion.pose.gun.a * Mathf.Deg2Rad));
            lampLens.transform.localScale = new Vector3(0.34f, 0.48f, 1f) * s; lampLens.color = new Color(1f, 0.98f, 0.9f, on);
            lampFlare.transform.localScale = Vector3.one * (0.9f + 1.1f * toCam) * s; lampFlare.color = new Color(1f, 0.93f, 0.78f, on * (0.35f + 0.35f * toCam));
            lampBeam.transform.localScale = new Vector3(reach, Mathf.Lerp(0.8f, 1f, reach / 3.4f) * 2.6f, 1f) * s; lampBeam.color = new Color(1f, 0.94f, 0.8f, on * 0.3f * side);
        }

        public void Equip(WeaponId w) { motion.Swap(w); SetGun(w); }
        // cutscene pembuka: tangan kosong (senjata disembunyikan), benda lain bisa ditempel di GunMount (pisau), tangan tanpa sarung
        public void GunSprite(Sprite g) { gun.sprite = g; mag.sprite = null; supOn = false; if (sup) sup.enabled = false; } // cutscene: benda lain di tangan (linggis)
        public void HideGun(bool hide) { noGun = hide; motion.unarmed = hide; if (b3 != null) b3.SetGun(hide ? (WeaponId?)null : motion.weapon); } // tanpa senjata: pose tangan kosong (SoldierPose.Empty)
        // berdiri di palka tank: hanya tampak dari pinggang ke atas
        public void HideLegs() { noLegs = true; legs.enabled = false; }
        // terbaring telentang di tandu, kepala ke kiri (atau kanan bila menghadap kiri); titik tengah badan = posisi rangka
        public void Lie() { flip.localRotation = Quaternion.Euler(0f, 0f, Left ? -90f : 90f); flip.localPosition = new Vector3(Left ? -0.78f : 0.78f, 0.17f, 0f); turn = Left ? -1f : 1f; }
        // ujung laras di ruang 3D (tokoh yang berdiri tinggi: menara, tank)
        public Vector3 Muzzle3 => PlaneToWorld(OnGun(MuzPx(Balance.Weapons[(int)motion.weapon])));
        // barang di tangan dekat / jauh (null = kosong), ikut gerak telapak
        public void Hold(Sprite near, Sprite far)
        {
            if (!itemN) { itemN = Art.MakeSprite("itemNear", nearH.transform, null, 9, Art.LitStand); itemF = Art.MakeSprite("itemFar", farH.transform, null, 8, Art.LitStand); itemN.transform.localPosition = new Vector3(0.025f, 0.005f, 0f); itemF.transform.localPosition = new Vector3(0.015f, 0.015f, 0f); }
            itemN.sprite = near; itemF.sprite = far; itemN.enabled = visible && near; itemF.enabled = visible && far;
        }
        public bool AtMouth => motion.pose.atMouth;
        // tembus pandang 0..1 (keluar-masuk tenda)
        public void Fade(float a)
        {
            foreach (var r in all) { var c = r.color; c.a = a; r.color = c; }
            if (itemN) { itemN.color = itemF.color = new Color(1f, 1f, 1f, a); }
        }
        public Transform GunMount => gun.transform;
        public void SetHands(Sprite near, Sprite far) { if (near) nearH.sprite = near; if (far) farH.sprite = far; }
        // Satu tembakan: recoil + kilatan di moncong.
        public void Shoot()
        {
            motion.Shot();
            var fr = SoldierArt.Flash(); var d = Balance.Weapons[(int)motion.weapon];
            if (fr.Length < 4) return;
            muzzleT = FlashTime;
            muzzle.sprite = fr[Random.Range(0, 2)];
            float k = (d.muzzleSize * 0.42f + 0.28f) * Random.Range(0.88f, 1.15f) / Mathf.Max(0.1f, motion.Hold.scale);
            if (supOn) k *= 0.45f; // peredam: kilatan kecil
            muzzle.transform.localPosition = (Vector3)(MuzPx(d) / Balance.GunPPU);
            muzzle.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-5f, 5f));
            muzzle.transform.localScale = new Vector3(k, Random.value < 0.5f ? k : -k, 1f);
            muzzle.color = Color.white; muzzle.enabled = visible;
            Shoot3D(muzzle.sprite, k * 0.8f);
        }
        const float FlashTime = 0.075f;

        public void Flash() { flashT = 0.08f; motion.Hurt(); foreach (var r in all) r.sharedMaterial = Art.Flash; }
        Material baseMat; // bahan gambar tokoh (null = Art.LitStand); penembak tank memakai salinan yang memotong badan di bawah bibir palka
        Material BaseMat => baseMat ? baseMat : Art.LitStand;
        public void UseMaterial(Material m) { baseMat = m; foreach (var r in all) r.sharedMaterial = BaseMat; }
        public void SetVisible(bool on)
        {
            if (on == visible) return;
            visible = on; foreach (var r in all) r.enabled = on; if (noLegs) legs.enabled = false;
            if (itemN) { itemN.enabled = on && itemN.sprite; itemF.enabled = on && itemF.sprite; }
            if (!on) lampLens.enabled = lampFlare.enabled = lampBeam.enabled = false;
        }

        // ------------------------------------------------------------ bidang gambar <-> tanah
        Vector3 PlaneToWorld(Vector2 p) => transform.position + View.Upright * new Vector3(Left ? -p.x : p.x, p.y, 0f);

        // titik di tanah yang terlihat tepat di balik titik dunia w (dari kamera)
        public static Vector2 ToGround(Vector3 w)
        {
            var cam = CameraRig.I ? CameraRig.I.cam : null;
            if (!View.On || !cam || cam.orthographic) return w;
            var c = cam.transform.position;
            float dz = w.z - c.z;
            if (Mathf.Abs(dz) < 1e-4f) return w;
            return c + (w - c) * (-c.z / dz);
        }

        // titik tanah g dilihat dari kamera, jatuh di mana pada bidang tentara (unit, menghadap kanan)
        Vector2 GroundToPlane(Vector2 g) => WorldToPlane(g);
        // sama, untuk titik dunia mana pun (misal pegangan senapan mesin di menara)
        public Vector2 WorldToPlane(Vector3 p)
        {
            var cam = CameraRig.I ? CameraRig.I.cam : null;
            if (View.On && cam && !cam.orthographic)
            {
                var n = View.Upright * Vector3.forward;
                var c = cam.transform.position;
                var dir = p - c;
                float d = Vector3.Dot(dir, n);
                if (Mathf.Abs(d) > 1e-4f) p = c + dir * (Vector3.Dot(transform.position - c, n) / d);
            }
            var l = Quaternion.Inverse(View.Upright) * (p - transform.position);
            return new Vector2(Left ? -l.x : l.x, l.y);
        }

        // Titik tanah di balik sumbu laras: garis tembak = dari sini ke kursor (segaris dengan laras di layar).
        public Vector2 GunPivot { get { if (Is3D) return Ground3D(Vector3.zero); SoldierPose.Pivot(look, out float x, out float y); return ToGround(PlaneToWorld(new Vector2(x, y - motion.pose.Drop))); } }

        public Vector2 Muzzle
        {
            get
            {
                if (Is3D) return Ground3D(GunInfo.muzzle);
                return ToGround(PlaneToWorld(OnGun(MuzPx(Balance.Weapons[(int)motion.weapon]))));
            }
        }
        // Titik tanah di balik lensa senter: sumber sorot Light2D, jadi cahayanya keluar tepat dari senjata di layar.
        public Vector2 LampPoint
        {
            get { return Is3D ? Ground3D(GunInfo.lamp) : ToGround(PlaneToWorld(OnGun(Balance.Weapons[(int)motion.weapon].lampPx))); }
        }
        // titik piksel di senjata -> bidang tentara (ikut ukuran & pemendekan laras)
        Vector2 OnGun(Vector2 px) { var p = motion.pose.gun; var m = px / Balance.GunPPU * p.s; return Along(p, new Vector2(m.x * motion.pose.fs, m.y)); }
        // Simpangan laras dari arah bidik (derajat, + = berlawanan jarum jam di layar): hentakan, lari, reload.
        public float LampSway { get { float d = Mathf.DeltaAngle(aimDeg, motion.pose.gun.a); return Left ? -d : d; } }
        public Vector2 Ejector { get { if (Is3D) return Ground3D(new Vector3(0.04f, 0.06f, 0.05f)); var p = motion.pose.gun; return ToGround(PlaneToWorld(Along(p, new Vector2(0.12f, 0.1f)))); } }
        static Vector2 Along(SoldierPose.P p, Vector2 m)
        {
            float c = Mathf.Cos(p.a * Mathf.Deg2Rad), s = Mathf.Sin(p.a * Mathf.Deg2Rad);
            return new Vector2(p.x + m.x * c - m.y * s, p.y + m.x * s + m.y * c);
        }

        public void Face(bool left) { Left = left; }

        // aimGround = titik tanah yang dibidik; vel = kecepatan di tanah; reload01 < 0 = tidak reload
        public void Tick(float dt, Vector2 aimGround, Vector2 vel, float reload01, float wave)
        {
            if (dead) return;
            transform.localRotation = View.Upright;
            var l = GroundToPlane(aimGround);
            SoldierPose.Pivot(look, out float px, out float py); py -= motion.pose.Drop;
            var d = new Vector2(Mathf.Max(0.02f, l.x - px), l.y - py);
            if (d.sqrMagnitude > 0.09f) aimDeg = Mathf.Clamp(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, -88f, 88f);
            float speed = vel.magnitude;
            bool fwd = vel.x * (Left ? -1f : 1f) > -0.3f * speed;
            motion.Tick(look, dt, Time.time, aimDeg, speed, fwd, reload01, wave, legFr.Length);
            blinkT -= dt; if (blinkT < -0.13f) blinkT = Random.Range(1.8f, 5f);
            talkT = talking ? talkT + dt : 0f;
            running = runFr != null && speed > (running ? 2.2f : 2.7f);
            turn = SoftTurn ? Mathf.MoveTowards(turn, Left ? -1f : 1f, dt * 10f) : Left ? -1f : 1f;
            Apply();
            Drive3D(dt, aimGround, vel);
            if (flashT > 0f) { flashT -= dt; if (flashT <= 0f) foreach (var r in all) r.sharedMaterial = BaseMat; }
        }

        void Apply()
        {
            var p = motion.pose;
            // berbalik: dulu gambar dipipihkan sampai 25% lebarnya (terlihat gepeng seperti kartu). Sekarang lebar badan tetap
            // (menyempit sedikit saja) dan di tengah putaran tampil punggung, jadi terbaca sebagai badan yang memutar.
            float at = Mathf.Abs(turn); bool spin = at < 0.62f;
            flip.localScale = new Vector3(Mathf.Sign(turn) * Mathf.Lerp(0.9f, 1f, at), 1f, 1f);
            var fr = running && runFr.Length > 0 ? runFr : legFr; int li = motion.legFrame;
            if (p.low > 0f && lowFr != null && lowFr.Length > 9) { fr = lowFr; li = Mathf.Clamp(Mathf.RoundToInt(p.low * 5f) - 1, 0, 4) + (p.sitting ? 0 : 5); }
            if (fr.Length > 0) legs.sprite = fr[Mathf.Clamp(li, 0, fr.Length - 1)];
            float hipY = (look.h - look.hipY) / look.ppu; legs.transform.localScale = new Vector3(1f, lowFr == null ? 1f - p.Drop / hipY : 1f, 1f); // tanpa gambar jongkok: lutut menekuk sedikit
            legs.sortingOrder = lowFr != null && p.sitting && p.low > 0.5f ? 4 : 2; // duduk: paha di depan ujung baju
            Put(torso, p.torso); Put(head, p.head);
            Put(farU, p.farU); Put(farF, p.farF); Put(farH, p.farH);
            Put(nearU, p.nearU); Put(nearF, p.nearF); Put(nearH, p.nearH);
            Put(gun, p.gun); Put(mag, p.mag);
            gun.transform.localScale = new Vector3(p.gun.s * p.fs, p.gun.s, 1f); mag.transform.localScale = new Vector3(p.mag.s * p.fs, p.mag.s, 1f);
            bool back = (p.rear || spin) && torsoB && headB, mir = turn < 0f; // mir: gambar sedang dicerminkan (tulisan rompi versi hadap kiri)
            torso.sprite = mir && torsoFM ? (back ? torsoBM : torsoFM) : back ? torsoB : torsoF;
            // wajah: berkedip sesekali, bibir bergerak tak beraturan seperti orang bicara
            bool mouth = talkT > 0f && Mathf.Sin(talkT * 17f) + Mathf.Sin(talkT * 11.3f + 1f) > 0.1f;
            head.sprite = back ? headB : (shut || blinkT < 0f) && headK ? headK : mouth && headT ? headT : headF;
            mag.enabled = visible && p.magOn && !noGun; gun.enabled = visible && !noGun;
            if (sup) sup.enabled = gun.enabled && supOn;
            // membidik ke atas (menjauhi kamera): senjata & lengan bawah berada di balik badan
            int o = p.behind ? -20 : 0;
            farU.sortingOrder = p.behind ? -20 : 1; nearU.sortingOrder = back ? -8 : 12;
            farF.sortingOrder = 6 + o; mag.sortingOrder = 7 + o; gun.sortingOrder = 8 + o; if (sup) sup.sortingOrder = 8 + o;
            farH.sortingOrder = 9 + o; nearH.sortingOrder = 10 + o; nearF.sortingOrder = 11 + o;
            if (itemN) { itemN.sortingOrder = 9 + o; itemF.sortingOrder = 8 + o; } // makanan di balik jari
            muzzle.sortingOrder = p.behind ? -5 : 13;
            lampBeam.sortingOrder = p.behind ? -8 : 14; lampFlare.sortingOrder = p.behind ? -7 : 15; lampLens.sortingOrder = p.behind ? -6 : 16;
        }

        static void Put(SpriteRenderer r, SoldierPose.P p)
        {
            var t = r.transform;
            t.localPosition = new Vector3(p.x, p.y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, p.a);
            t.localScale = new Vector3(p.s, 1f, 1f);
        }

        // Tumbang: badan rebah ke belakang, senjata terlepas ke tanah.
        public void Die()
        {
            if (dead) return;
            dead = true; deadT = 0f;
            if (headK) head.sprite = headK;
            flip.localScale = new Vector3(Left ? -1f : 1f, 1f, 1f); if (itemN) itemN.enabled = itemF.enabled = false;
            SetVisible(true); Lamp(0f, 0f);
            foreach (var r in all) r.sharedMaterial = BaseMat;
        }

        void LateUpdate()
        {
            if (muzzle.enabled)
            {
                muzzleT -= Time.deltaTime;
                if (muzzleT <= 0f || dead) muzzle.enabled = false;
                else if (muzzleT < FlashTime * 0.5f && muzzle.color.a > 0.99f)
                {
                    muzzle.sprite = SoldierArt.Flash()[Random.Range(2, 4)];
                    muzzle.color = new Color(1f, 1f, 1f, 0.85f);
                }
            }
            transform.localRotation = View.Upright;
            group.sortingOrder = DepthSort.OrderFor(transform.position.y);
            Sync3D();
            if (!dead) return;
            Dead3D(Time.deltaTime);
            deadT += Time.deltaTime;
            float k = Mathf.Clamp01(deadT / 0.75f);
            float fall = k * k * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01((deadT - 0.75f) / 0.3f) * Mathf.PI));
            flip.localRotation = Quaternion.Euler(0f, 0f, (Left ? -1f : 1f) * 86f * Mathf.Min(1f, fall));
            flip.localPosition = new Vector3(0f, 0.16f * k, 0f);
            // lengan terkulai, senjata jatuh
            var p = motion.pose;
            float q = Mathf.Clamp01(deadT / 0.5f);
            gun.transform.localPosition = new Vector3(p.gun.x + 0.35f * q, Mathf.Lerp(p.gun.y, p.gun.y + 0.15f, q), 0f);
            gun.transform.localRotation = Quaternion.Euler(0f, 0f, p.gun.a + 70f * q);
            mag.transform.SetPositionAndRotation(gun.transform.position, gun.transform.rotation);
            farH.transform.localPosition = farF.transform.TransformPointLocal(new Vector3(look.fore / look.ppu * look.armK, 0f, 0f));
            var c = Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.6f), k);
            legs.color = torso.color = head.color = nearU.color = nearF.color = nearH.color = c;
        }
    }

    static class TransformLocalExt
    {
        // titik lokal t -> ruang lokal induknya
        public static Vector3 TransformPointLocal(this Transform t, Vector3 p) => t.localPosition + t.localRotation * Vector3.Scale(t.localScale, p);
    }

    // Rangka yang sama untuk layar menu (UI Image). 1 unit = 16 satuan UI.
    public class SoldierRigUI
    {
        public readonly RectTransform root;
        public readonly SoldierMotion motion = new SoldierMotion();
        readonly SoldierLook look;
        readonly Image legs, torso, head, farU, farF, farH, gun, mag, nearU, nearF, nearH;
        readonly Sprite[] legFr;
        const float U = 16f;

        public SoldierRigUI(RectTransform parent, SoldierLook look, WeaponId w)
        {
            this.look = look;
            root = UIKit.Rect(parent, "Hero", new Vector2(0, 1), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            legFr = SoldierArt.Legs(look);
            var u = SoldierArt.Limb(look, "upper", look.upper); var f = SoldierArt.Limb(look, "fore", look.fore);
            var d = Balance.Weapons[(int)w];
            farU = Part(u); legs = Part(legFr.Length > 0 ? legFr[0] : null);
            torso = Part(SoldierArt.Body(look, "torso", look.hipX, look.hipY)); head = Part(SoldierArt.Body(look, "head", look.neckX, look.neckY));
            farF = Part(f); mag = Part(SoldierArt.Gun(d, true)); gun = Part(SoldierArt.Gun(d, false));
            farH = Part(SoldierArt.Hand("support")); nearH = Part(SoldierArt.Hand("trigger")); nearF = Part(f); nearU = Part(u);
            farU.color = farF.color = new Color(0.72f, 0.72f, 0.74f);
            motion.weapon = w;
        }

        Image Part(Sprite s)
        {
            var size = s ? s.rect.size / s.pixelsPerUnit * U : Vector2.zero;
            var piv = s ? new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height) : Vector2.zero;
            var rt = UIKit.Rect(root, "Part", new Vector2(0.5f, 0f), Vector2.zero, size, piv);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = s; img.raycastTarget = false; img.enabled = s;
            return img;
        }

        // pivot laras & moncong, satuan UI relatif ke telapak kaki (y ke atas)
        public Vector2 Pivot { get { SoldierPose.Pivot(look, out float x, out float y); return new Vector2(x, y) * U; } }
        public Vector2 Muzzle
        {
            get
            {
                var p = motion.pose.gun; var m = Balance.Weapons[(int)motion.weapon].muzzlePx / Balance.GunPPU * p.s;
                float c = Mathf.Cos(p.a * Mathf.Deg2Rad), s = Mathf.Sin(p.a * Mathf.Deg2Rad);
                return new Vector2(p.x + m.x * c - m.y * s, p.y + m.x * s + m.y * c) * U;
            }
        }

        public void Tick(float dt, float time, float aimDeg)
        {
            motion.Tick(look, dt, time, aimDeg, 0f, true, -1f, 0f, legFr.Length);
            var p = motion.pose;
            Put(torso, p.torso); Put(head, p.head); Put(farU, p.farU); Put(farF, p.farF); Put(farH, p.farH);
            Put(nearU, p.nearU); Put(nearF, p.nearF); Put(nearH, p.nearH); Put(gun, p.gun); Put(mag, p.mag);
            gun.rectTransform.localScale = mag.rectTransform.localScale = new Vector3(p.gun.s, p.gun.s, 1f);
        }

        static void Put(Image i, SoldierPose.P p)
        {
            var t = i.rectTransform;
            t.anchoredPosition = new Vector2(p.x, p.y) * U;
            t.localRotation = Quaternion.Euler(0f, 0f, p.a);
            t.localScale = new Vector3(p.s, 1f, 1f);
        }
    }
}
