using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // ============================================================================================================
    // Karakter 3D yang dibuat dari kode: tubuh bersendi (panggul, badan, kepala, lengan atas/bawah, tangan, paha, betis,
    // sepatu) dari potongan mesh, dianimasikan prosedural. Dipakai tentara (pemain, Commander, survivor), zombie & boss.
    // Penampilannya disalin dari gambar lama: zombie memakai daftar yang sama dengan render sprite-nya
    // (Tools/art/ZombieSDF.cs, Cast: baju, celana, rambut, warna kulit, luka, kepala besar, mata kuning menyala),
    // tentara meniru figur seragam loreng (Soldier.cs), boss meniru mutan BossHD. Corak kain (loreng, kotak-kotak,
    // garis) digambar shader DZCar (tag kain = 4).
    // Ruang lokal tiap ruas: +y = atas, +z = depan, +x = kanan. Akar diputar sehingga +y lokal = atas dunia (-z) dan
    // +z lokal = arah hadap di tanah. Logika game (fisika 2D, AI, peluru) tidak berubah; hanya tampilannya.
    // ============================================================================================================
    public class BodySpec
    {
        public string key;
        public float height = 1.7f, bulk = 1f, belly = 0f, hunch = 0f, headK = 1f, armK = 1f, shK = 1f, legK = 1f, armLen = 1f;
        public Color skin, top, top2, pants, shoe, hair, eye, gear;
        public string topKind = "tee", bottom = "jeans", hairKind = "short";
        public int pat, pantsPat, vestPat, stump = -1, seed;
        public bool zombie, fem, ribs, jawless, skull, noNose, shoes = true, pack, mask, boil, crawl, noLegs, mutant, soldier, gloves, closedEyes;
        public Color vest = Color.clear, helmet = Color.clear, band = Color.clear, beard = Color.clear;
        public float blood, raw; // noda darah & daging busuk 0..1
    }

    public static class Body3DKit
    {
        public static bool On => View.On; // selalu 3D saat bermain (menu & cutscene tetap gambar lama)
        // Tokoh (pemain, Commander, survivor, zombie, boss, mayat hiasan) memakai gambar HD lama yang berdiri di dunia 3D,
        // persis seperti sebelumnya (permintaan). Model 3D bersendi tetap ada di kode: ubah ke true untuk memakainya lagi.
        public static readonly bool Actors3D = false;

        static Color C(int r, int g, int b, float m = 0.9f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static Color I(int[] a, float m = 0.9f) => C(a[0], a[1], a[2], m);
        static int[] V(int r, int g, int b) => new[] { r, g, b };
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        internal static void ResetStatics() { cache.Clear(); }

        // ---- tentara: seragam loreng seperti figur lama
        public static BodySpec Soldier(string look)
        {
            var s = new BodySpec { key = "sol_" + look, soldier = true, gloves = true, skin = C(196, 148, 110), shoe = C(34, 30, 26, 0.75f), eye = C(40, 30, 26, 0.5f), topKind = "long", bottom = "cargo", hairKind = "short" };
            Color wood = C(84, 98, 62), wood2 = C(76, 92, 58), desert = C(150, 132, 96), dark = C(70, 72, 64);
            switch (look)
            {
                case "hero": // loreng gelap, rompi pelat, rambut & janggut gelap
                    s.top = dark; s.pat = 5; s.pants = C(64, 66, 58); s.pantsPat = 5; s.vest = C(52, 54, 46); s.vestPat = 5; s.hair = C(44, 32, 26); s.beard = C(48, 34, 26); s.gear = C(46, 48, 40); break;
                case "surv_0": // helm hijau, loreng hutan
                    s.top = wood; s.pat = 3; s.pants = wood2; s.pantsPat = 3; s.vest = C(70, 82, 52); s.vestPat = 3; s.helmet = C(74, 88, 56); s.hair = C(36, 28, 22); s.beard = C(40, 30, 24); s.gear = C(66, 76, 50); break;
                case "surv_1": // baju gurun, celana loreng hijau, rambut cokelat, ransel
                    s.top = desert; s.pat = 4; s.pants = wood2; s.pantsPat = 3; s.vest = C(110, 100, 72); s.vestPat = 4; s.hair = C(98, 66, 42); s.beard = C(90, 62, 40); s.pack = true; s.gear = C(92, 88, 62); break;
                case "surv_2": // helm, loreng hutan, ransel besar
                    s.top = wood; s.pat = 3; s.pants = wood2; s.pantsPat = 3; s.vest = C(66, 78, 50); s.vestPat = 3; s.helmet = C(72, 86, 54); s.hair = C(34, 26, 20); s.pack = true; s.gear = C(70, 80, 52); s.skin = C(160, 112, 82); break;
                case "surv_3": // baju gurun, rambut cokelat panjang, janggut, ransel
                    s.top = desert; s.pat = 4; s.pants = wood2; s.pantsPat = 3; s.vest = C(104, 96, 70); s.vestPat = 4; s.hair = C(104, 70, 44); s.hairKind = "messy"; s.beard = C(96, 64, 42); s.pack = true; s.gear = C(90, 86, 60); break;
                case "surv_4": // COMMANDER GAZZ: loreng hutan, bandana merah, janggut gelap, badan kekar
                    s.top = C(90, 112, 64); s.pat = 3; s.pants = C(84, 104, 60); s.pantsPat = 3; s.vest = C(64, 80, 48); s.vestPat = 3; s.band = C(178, 30, 26); s.hair = C(30, 22, 18); s.hairKind = "long"; s.beard = C(36, 26, 20); s.bulk = 1.1f; s.gear = C(62, 74, 46); break;
                default: // eksekutif (cutscene): kemeja putih, celana gelap
                    s.soldier = false; s.gloves = false; s.topKind = "plaid"; s.top = C(222, 222, 216); s.pants = C(30, 30, 34); s.bottom = "jeans"; s.hair = C(34, 26, 20); break;
            }
            return s;
        }

        // ---- zombie: daftar sama dengan render sprite lama (ZombieSDF.Cast), indeks = nomor skin zs_<jenis>_<n>
        class Z
        {
            public string top = "tee", bottom = "jeans", hair = "short"; public int[] skin, topC = V(120, 46, 40), top2 = V(190, 186, 176), pants = V(50, 62, 88), shoe = V(40, 34, 32), hairC = V(44, 32, 24), eye = V(255, 214, 96);
            public int pat, stump = -1; public float fat, bulk = 1, sh = 1, arm = 1, leg = 1, head = 1.12f, blood = 0.5f, raw = 0.2f;
            public bool fem, ribs, jawless, skull, noNose, shoes = true, pack, mask, boil, crawl;
        }
        static readonly int[] Green = V(124, 146, 100), Grey = V(150, 148, 134), Pale = V(168, 152, 132), Blue = V(120, 138, 140), Brown = V(128, 98, 74), Yel = V(158, 148, 96);
        static readonly int[] Sa = V(190, 140, 106), Sb = V(150, 106, 78), Sc = V(206, 164, 134);
        static Z[] Cast(string kind)
        {
            switch (kind)
            {
                case "walker": return new[] {
                    new Z { skin = Green, top = "tee", topC = V(150, 44, 38), pants = V(52, 66, 98), hair = "short", ribs = true },
                    new Z { skin = Grey, top = "suit", topC = V(48, 50, 60), top2 = V(206, 202, 192), pants = V(44, 46, 56), hair = "short", hairC = V(70, 52, 36), blood = 0.7f },
                    new Z { fem = true, skin = Pale, top = "dress", topC = V(86, 108, 140), bottom = "none", shoes = false, hair = "long", hairC = V(60, 38, 26), blood = 0.7f },
                    new Z { skin = Green, top = "plaid", pat = 2, topC = V(150, 56, 40), top2 = V(64, 64, 70), pants = V(74, 70, 62), hair = "messy", hairC = V(96, 66, 40), jawless = true },
                    new Z { skin = Brown, top = "hivis", top2 = V(84, 92, 108), bottom = "cargo", pants = V(70, 74, 86), hair = "hard", blood = 0.5f, fat = 0.12f },
                    new Z { skin = Blue, top = "coat", topC = V(206, 208, 202), top2 = V(90, 132, 140), pants = V(82, 120, 128), hair = "bald", blood = 0.85f, skull = true },
                    new Z { skin = Grey, top = "armor", topC = V(44, 56, 84), pants = V(36, 42, 58), bottom = "cargo", hair = "cap", top2 = V(36, 44, 66), hairC = V(30, 24, 20) },
                    new Z { skin = Green, top = "hoodie", topC = V(86, 88, 92), top2 = V(190, 186, 176), bottom = "torn", pants = V(48, 52, 62), hair = "hood", noNose = true },
                    new Z { fem = true, fat = 0.20f, skin = Yel, top = "tee", pat = 1, topC = V(126, 78, 112), top2 = V(196, 178, 170), bottom = "skirt", pants = V(58, 56, 70), hair = "pony", hairC = V(40, 30, 26), stump = 1 },
                    new Z { skin = Pale, top = "tank", topC = V(192, 186, 166), bottom = "shorts", pants = V(98, 88, 66), hair = "short", hairC = V(168, 164, 158), shoes = false, blood = 0.6f, ribs = true },
                    new Z { skin = Green, top = "armor", pat = 3, topC = V(96, 106, 70), bottom = "cargo", pants = V(90, 98, 66), hair = "helmet", pack = true, shoe = V(58, 46, 34), stump = 0 },
                    new Z { skin = Blue, top = "plaid", pat = 2, topC = V(40, 38, 42), top2 = V(130, 44, 46), bottom = "torn", pants = V(40, 42, 50), hair = "messy", hairC = V(58, 132, 74), noNose = true } };
                case "korban": return new[] {
                    new Z { skin = Sa, eye = Sa, top = "plaid", pat = 2, topC = V(70, 98, 140), top2 = V(190, 186, 172), pants = V(96, 84, 64), hair = "short", hairC = V(34, 28, 26), blood = 0.75f, raw = 0 },
                    new Z { fem = true, skin = Sc, eye = Sc, top = "tee", topC = V(188, 96, 108), bottom = "skirt", pants = V(64, 70, 104), hair = "long", hairC = V(42, 28, 22), blood = 0.7f, raw = 0 },
                    new Z { skin = Sb, eye = Sb, top = "hoodie", topC = V(196, 148, 52), top2 = V(210, 206, 196), pants = V(52, 68, 104), hair = "messy", hairC = V(26, 22, 22), pack = true, blood = 0.8f, raw = 0 },
                    new Z { skin = Sc, eye = Sc, top = "suit", topC = V(56, 60, 74), top2 = V(214, 210, 200), pants = V(50, 52, 64), hair = "short", hairC = V(70, 52, 38), blood = 0.8f, raw = 0 },
                    new Z { fem = true, skin = Sa, eye = Sa, top = "dress", topC = V(214, 204, 178), bottom = "none", hair = "pony", hairC = V(58, 36, 24), shoes = false, blood = 0.85f, raw = 0 },
                    new Z { skin = Sc, eye = Sc, top = "tee", pat = 1, topC = V(112, 128, 112), top2 = V(188, 184, 168), pants = V(84, 76, 68), hair = "short", hairC = V(186, 182, 176), fat = 0.16f, blood = 0.7f, raw = 0 },
                    new Z { fem = true, skin = Sb, eye = Sb, top = "coat", topC = V(208, 214, 212), top2 = V(110, 160, 168), pants = V(104, 150, 158), hair = "pony", hairC = V(28, 22, 22), blood = 0.9f, raw = 0 },
                    new Z { skin = Sb, eye = Sb, top = "tee", topC = V(196, 84, 40), pants = V(48, 50, 58), bottom = "cargo", hair = "cap", top2 = V(196, 84, 40), hairC = V(24, 20, 20), blood = 0.75f, raw = 0 },
                    new Z { skin = Sa, eye = Sa, top = "armor", pat = 3, topC = V(150, 130, 94), top2 = V(128, 110, 78), bottom = "cargo", pants = V(140, 122, 90), hair = "cap", hairC = V(30, 24, 20), pack = true, shoe = V(58, 46, 34), blood = 1.0f, raw = 0, bulk = 1.08f },
                    new Z { skin = Sb, eye = Sb, top = "armor", topC = V(44, 56, 84), top2 = V(36, 44, 66), bottom = "cargo", pants = V(36, 42, 58), hair = "cap", hairC = V(30, 24, 20), blood = 1.0f, raw = 0, ribs = true, stump = 0 } };
                case "runner": return new[] {
                    new Z { skin = Green, top = "tank", topC = V(168, 60, 40), bottom = "shorts", pants = V(44, 48, 62), hair = "short", raw = 0.35f, arm = 0.92f },
                    new Z { skin = Grey, top = "none", bottom = "torn", pants = V(58, 52, 46), hair = "bald", raw = 0.55f, shoes = false, skull = true, arm = 0.88f, bulk = 0.9f },
                    new Z { fem = true, skin = Pale, top = "tank", topC = V(70, 78, 92), bottom = "jeans", pants = V(62, 78, 108), hair = "long", hairC = V(128, 88, 48), raw = 0.3f, blood = 0.8f },
                    new Z { skin = Brown, top = "hoodie", topC = V(52, 104, 78), bottom = "jeans", pants = V(44, 46, 54), hair = "messy", hairC = V(28, 24, 22), pack = true, blood = 0.6f },
                    new Z { skin = Blue, top = "dress", topC = V(150, 180, 178), bottom = "none", hair = "bald", raw = 0.4f, shoes = false, jawless = true, blood = 0.8f },
                    new Z { skin = Yel, top = "tee", pat = 3, topC = V(104, 110, 74), bottom = "cargo", pants = V(88, 92, 64), hair = "short", ribs = true } };
                case "tank": return new[] {
                    new Z { bulk = 1.55f, sh = 1.62f, arm = 2.15f, leg = 1.02f, head = 1.16f, skin = Green, top = "tank", topC = V(110, 84, 60), pants = V(58, 60, 72), hair = "bald", raw = 0.45f, blood = 0.7f },
                    new Z { bulk = 1.60f, sh = 1.58f, arm = 2.1f, leg = 1.0f, head = 1.14f, fat = 0.30f, skin = Pale, top = "tank", topC = V(186, 178, 160), pants = V(50, 48, 52), hair = "short", hairC = V(52, 34, 26), raw = 0.3f, blood = 1.0f },
                    new Z { bulk = 1.55f, sh = 1.60f, arm = 2.05f, leg = 1.04f, head = 1.12f, skin = Grey, top = "armor", pat = 3, topC = V(92, 98, 68), bottom = "cargo", pants = V(84, 88, 62), hair = "helmet", mask = true, raw = 0.3f, blood = 0.6f },
                    new Z { bulk = 1.62f, sh = 1.70f, arm = 2.3f, leg = 1.0f, head = 1.12f, skin = V(150, 92, 78), top = "none", bottom = "torn", pants = V(46, 44, 46), hair = "bald", raw = 0.85f, blood = 0.8f, shoes = false, jawless = true, eye = V(255, 120, 60) } };
                case "bloater": return new[] {
                    new Z { fat = 1.0f, bulk = 1.12f, sh = 1.12f, arm = 1.35f, head = 1.2f, skin = V(128, 152, 84), top = "none", pants = V(52, 56, 70), hair = "bald", boil = true, raw = 0.3f, shoes = false, eye = V(230, 255, 110) },
                    new Z { fat = 0.95f, bulk = 1.12f, sh = 1.12f, arm = 1.35f, head = 1.2f, skin = Yel, top = "tank", topC = V(196, 192, 178), pants = V(60, 62, 74), hair = "messy", hairC = V(46, 34, 26), boil = true, raw = 0.3f, blood = 0.8f, eye = V(230, 255, 110) } };
                case "crawler": return new[] {
                    new Z { crawl = true, skin = Grey, top = "none", hair = "long", hairC = V(34, 28, 30), raw = 0.45f, blood = 0.9f },
                    new Z { crawl = true, skin = Green, top = "tee", topC = V(82, 98, 120), hair = "short", raw = 0.3f, blood = 1.0f },
                    new Z { crawl = true, skin = Brown, top = "armor", pat = 3, topC = V(96, 104, 70), hair = "helmet", raw = 0.3f, blood = 0.9f } };
            }
            return null;
        }

        static BodySpec FromZ(string key, Z z, bool zombie, int seed)
        {
            var s = new BodySpec
            {
                key = key, zombie = zombie, seed = seed, closedEyes = !zombie,
                skin = I(z.skin), top = I(z.topC), top2 = I(z.top2), pants = I(z.pants, 0.92f), shoe = I(z.shoe, 0.8f), hair = I(z.hairC), eye = I(z.eye, 1f), gear = C(70, 62, 48),
                topKind = z.top, bottom = z.bottom, hairKind = z.hair, pat = z.pat, stump = z.stump,
                bulk = z.bulk, shK = z.sh, armK = z.arm, legK = z.leg, headK = z.head / 1.12f * (zombie ? 1.12f : 1.04f), belly = z.fat,
                blood = z.blood, raw = z.raw, fem = z.fem, ribs = z.ribs, jawless = z.jawless, skull = z.skull, noNose = z.noNose, shoes = z.shoes, pack = z.pack, mask = z.mask, boil = z.boil, crawl = z.crawl
            };
            s.height = z.fem ? 1.6f : 1.72f;
            if (z.sh > 1.3f) { s.height = 2.25f; s.hunch = 0.35f; s.armLen = 1.12f; }          // tank: raksasa membungkuk, lengan panjang
            else if (z.fat > 0.5f) { s.height = 1.7f; s.hunch = 0.05f; }                     // bloater
            else if (zombie) s.hunch = 0.12f;
            if (z.top == "armor" && z.pat == 3) s.vestPat = 3;
            return s;
        }

        public static BodySpec Zombie(string id, int v)
        {
            var c = Cast(id) ?? Cast("walker"); int i = ((v % c.Length) + c.Length) % c.Length;
            return FromZ("z_" + id + "_" + i, c[i], true, i * 13 + id.Length);
        }
        public static int ZombieCount(string id) { var c = Cast(id); return c != null ? c.Length : 1; }
        // warga sipil korban (mayat hiasan): korban_0..9 sama dengan gambar lama
        public static BodySpec Civilian(int v) { var c = Cast("korban"); int i = ((v % c.Length) + c.Length) % c.Length; return FromZ("civ_" + i, c[i], false, 200 + i); }

        // Boss mutan (BossHD): kulit kelabu pucat bernoda daging merah, duri tulang di punggung & jambul kepala, bisul kuning
        // menyala, rusuk terbuka dengan cahaya infeksi hijau, mata oranye, rahang bergigi, lengan panjang bercakar, kaki gelap
        public static BodySpec Mutant() => new BodySpec
        {
            key = "boss_mutant", zombie = true, mutant = true, height = 1.75f, bulk = 1.7f, hunch = 0.55f, headK = 1.05f, armK = 1.6f, shK = 1.15f, legK = 1.35f, armLen = 1.3f, seed = 99, blood = 1f, raw = 0.9f,
            skin = C(150, 148, 136), top = C(150, 148, 136), top2 = C(150, 148, 136), pants = C(56, 56, 54), shoe = C(70, 68, 62), hair = C(60, 50, 62), eye = C(255, 130, 40, 1f), gear = C(60, 50, 40),
            topKind = "none", bottom = "mutant", hairKind = "bald", shoes = false, ribs = true
        };

        static Color Mul(Color c, float k) { c.r *= k; c.g *= k; c.b *= k; return c; }
        static Color Mix(Color a, Color b, float k) { var c = Color.Lerp(a, b, k); c.a = a.a; return c; }

        // ---- ukuran ruas (proporsi dari tinggi)
        public struct Dim { public float H, hip, thigh, shin, torso, neck, head, upper, fore, sw, hw, bulk, arm, leg, dp; }
        public static Dim DimOf(BodySpec s)
        {
            float H = s.height;
            return new Dim
            {
                H = H, thigh = 0.245f * H, shin = 0.235f * H, hip = 0.52f * H, torso = 0.285f * H, neck = 0.035f * H, head = 0.125f * H * s.headK,
                upper = 0.175f * H * s.armLen, fore = 0.16f * H * s.armLen, sw = 0.12f * H * s.bulk * Mathf.Lerp(1f, s.shK, 0.7f) * (s.fem ? 0.86f : 1f),
                hw = 0.055f * H * Mathf.Lerp(1f, s.bulk, 0.6f) * (s.fem ? 1.12f : 1f) + s.belly * 0.03f, bulk = s.bulk,
                arm = Mathf.Lerp(1f, s.armK, 0.65f) * s.bulk, leg = Mathf.Lerp(1f, s.bulk, 0.8f) * s.legK, dp = 0.19f * s.bulk * (s.fem ? 0.92f : 1f) + s.belly * 0.05f
            };
        }

        static Mesh Get(string key, System.Action<MB> make)
        {
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); make(b); CarModel.Weld(b);
            me = StreetModel.Build(b, key);
            var bd = me.bounds; bd.Expand(0.3f); me.bounds = bd;
            return cache[key] = me;
        }

        // kain bercorak: tag 4, uv.y = jenis corak (DZCar)
        static void Pat(MB b, int from, int pat) { if (pat <= 0) return; for (int i = from; i < b.uv.Count; i++) b.uv[i] = new Vector2(4f, pat); }
        static void Box(MB b, Vector3 c, Vector3 s, Color col, float taper = 1f) => CarModel.Box(b, c, s, col, 0f, taper);
        static void PBox(MB b, Vector3 c, Vector3 s, Color col, int pat, float taper = 1f) { int f = b.v.Count; CarModel.Box(b, c, s, col, 0f, taper); Pat(b, f, pat); }
        static void Tube(MB b, Vector3 a, Vector3 e, float ra, float rb, Color c, int seg = 8) => CarModel.Cyl(b, a, e, ra, rb, c, seg);
        static void PTube(MB b, Vector3 a, Vector3 e, float ra, float rb, Color c, int pat, int seg = 8) { int f = b.v.Count; CarModel.Cyl(b, a, e, ra, rb, c, seg); Pat(b, f, pat); }
        static void PBall(MB b, Vector3 c, Vector3 r, Color col, int pat, int seg = 10) { int f = b.v.Count; b.Ball(c, r, col, seg); Pat(b, f, pat); }
        static void Glow(MB b, Vector3 c, float r, Color col) { int f = b.v.Count; b.Ball(c, Vector3.one * r, col, 8); CarModel.Tag(b, f, 3f); }
        static void GlowBox(MB b, Vector3 c, Vector3 s, Color col) { int f = b.v.Count; b.Box(c, s, col, false, 1f); CarModel.Tag(b, f, 3f); }
        static void Spike(MB b, Vector3 a, Vector3 e, float r) => CarModel.Cyl(b, a, e, r, r * 0.08f, Bone, 7);
        static readonly Color Bone = new Color(0.86f, 0.82f, 0.7f, 0.5f), Blood = new Color(0.42f, 0.05f, 0.04f, 0.55f), Flesh = new Color(0.56f, 0.16f, 0.14f, 0.6f), Core = new Color(0.62f, 1f, 0.28f, 1f), Pus = new Color(0.86f, 0.95f, 0.32f, 0.8f);

        static bool Sleeveless(BodySpec s) => s.topKind == "none" || s.topKind == "tank" || s.topKind == "dress";
        static bool LongSleeve(BodySpec s) => !Sleeveless(s) && s.topKind != "tee";
        static Color SleeveCol(BodySpec s) => s.topKind == "hivis" ? s.top2 : s.top;
        static int SleevePat(BodySpec s) => s.topKind == "hivis" ? 0 : s.pat;
        static Color TorsoCol(BodySpec s) => s.topKind == "none" ? s.skin : s.top;

        // noda darah & daging busuk acak di satu bidang (deterministik per tokoh & ruas)
        static void Gore(MB b, BodySpec s, int salt, float x0, float x1, float y0, float y1, float z, float amount)
        {
            if (amount <= 0f) return;
            var r = new System.Random(s.seed * 97 + salt);
            int n = Mathf.RoundToInt(amount * 4f);
            for (int i = 0; i < n; i++)
            {
                float x = Mathf.Lerp(x0, x1, (float)r.NextDouble()), y = Mathf.Lerp(y0, y1, (float)r.NextDouble()), w = 0.03f + 0.07f * (float)r.NextDouble(), h = 0.03f + 0.08f * (float)r.NextDouble();
                Box(b, new Vector3(x, y, z), new Vector3(w, h, 0.012f), i % 3 == 2 && s.zombie ? Flesh : Blood);
                if (i % 2 == 0) Box(b, new Vector3(x + w * 0.2f, y - h * 0.9f, z), new Vector3(0.012f, h * 0.9f, 0.01f), Blood); // tetesan
            }
        }

        // panggul (pinggang + ikat pinggang + rok/gaun/jas); asal = sendi panggul
        public static Mesh Pelvis(BodySpec s) => Get(s.key + "_pelvis", b =>
        {
            var d = DimOf(s); float w = d.hw * 2f + 0.07f * d.leg, dp = 0.16f * d.leg + s.belly * 0.06f;
            bool bareLegs = s.bottom == "none";
            PBox(b, new Vector3(0, -0.01f, 0), new Vector3(w, 0.13f * d.H * 0.6f, dp), bareLegs ? (s.topKind == "dress" || s.topKind == "coat" ? s.top : s.skin) : s.pants, s.pantsPat);
            if (s.soldier || s.bottom == "cargo" || s.bottom == "jeans") { Box(b, new Vector3(0, 0.035f, 0), new Vector3(w + 0.01f, 0.035f, dp + 0.012f), C(40, 34, 28, 0.6f)); Box(b, new Vector3(0, 0.035f, dp * 0.5f + 0.008f), new Vector3(0.05f, 0.03f, 0.01f), C(150, 140, 110, 0.3f)); }
            if (s.bottom == "skirt") PBox(b, new Vector3(0, -d.thigh * 0.38f, 0), new Vector3(w + 0.08f, d.thigh * 0.8f, dp + 0.06f), s.pants, 0, 1.25f);
            if (s.topKind == "dress") PBox(b, new Vector3(0, -d.thigh * 0.55f, 0), new Vector3(w + 0.1f, d.thigh * 1.15f, dp + 0.08f), s.top, s.pat, 1.3f);
            if (s.topKind == "coat") { PBox(b, new Vector3(0, -d.thigh * 0.45f, -0.01f), new Vector3(w + 0.07f, d.thigh * 0.95f, dp + 0.05f), s.top, 0); Box(b, new Vector3(0, -d.thigh * 0.45f, dp * 0.5f + 0.035f), new Vector3(0.012f, d.thigh * 0.95f, 0.01f), Mul(s.top, 0.7f)); }
            if (s.topKind == "suit" || s.topKind == "hoodie" || s.topKind == "hivis") PBox(b, new Vector3(0, 0.05f, 0), new Vector3(w + 0.03f, 0.08f, dp + 0.03f), s.topKind == "hivis" ? s.top2 : s.top, s.pat);
            if (s.soldier) for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * w * 0.42f, -0.02f, dp * 0.3f), new Vector3(0.05f, 0.08f, 0.06f), Mul(s.gear, 0.9f)); // kantong pinggang
            if (s.mutant) { Box(b, new Vector3(0, -0.02f, 0), new Vector3(w * 1.02f, 0.1f, dp * 1.02f), Mul(s.skin, 0.7f)); Gore(b, s, 3, -w * 0.4f, w * 0.4f, -0.05f, 0.04f, dp * 0.51f, 1f); }
        });

        // badan: dada & perut, baju sesuai jenis, rompi, ransel, rusuk, luka, darah
        public static Mesh Torso(BodySpec s) => Get(s.key + "_torso", b =>
        {
            var d = DimOf(s); float T = d.torso, w = d.sw * 2f - 0.02f, dp = d.dp;
            Color tc = TorsoCol(s); int tp = s.topKind == "none" ? 0 : s.pat;
            PBox(b, new Vector3(0, T * 0.28f, 0), new Vector3(w * (s.fem ? 0.74f : 0.82f), T * 0.56f, dp * 0.95f), tc, tp);
            PBox(b, new Vector3(0, T * 0.72f, 0), new Vector3(w, T * 0.5f, dp), tc, tp);
            PBall(b, new Vector3(0, T * 0.94f, 0), new Vector3(w * 0.5f, 0.05f, dp * 0.5f), tc, tp);
            if (s.fem) PBall(b, new Vector3(0, T * 0.66f, dp * 0.36f), new Vector3(w * 0.36f, T * 0.14f, dp * 0.22f), tc, tp);
            if (s.belly > 0f) PBall(b, new Vector3(0, T * 0.32f, 0.03f + s.belly * 0.05f), new Vector3(w * (0.5f + 0.2f * s.belly), T * (0.34f + 0.12f * s.belly), dp * (0.6f + 0.45f * s.belly)), s.topKind == "none" || s.belly > 0.6f ? s.skin : tc, s.belly > 0.6f ? 0 : tp, 12);
            // leher baju / kulit terlihat
            if (s.topKind == "tank" || s.topKind == "dress" || s.topKind == "tee") Box(b, new Vector3(0, T * 0.93f, dp * 0.36f), new Vector3(w * (s.topKind == "tee" ? 0.3f : 0.5f), T * 0.12f, 0.02f), s.skin);
            switch (s.topKind)
            {
                case "suit":
                    Box(b, new Vector3(0, T * 0.76f, dp * 0.5f + 0.004f), new Vector3(w * 0.3f, T * 0.42f, 0.012f), s.top2);                // kemeja
                    Box(b, new Vector3(0, T * 0.72f, dp * 0.5f + 0.012f), new Vector3(0.035f, T * 0.36f, 0.008f), C(120, 26, 30));            // dasi
                    for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * w * 0.17f, T * 0.78f, dp * 0.5f + 0.01f), new Vector3(0.03f, T * 0.36f, 0.012f), Mul(s.top, 0.8f)); // kerah jas
                    break;
                case "hivis":
                    PBox(b, new Vector3(0, T * 0.55f, 0), new Vector3(w * 0.96f, T * 0.8f, dp + 0.03f), C(214, 232, 50, 0.95f), 0);
                    for (int i = 0; i < 2; i++) Box(b, new Vector3(0, T * (0.35f + i * 0.3f), 0), new Vector3(w * 0.97f, 0.035f, dp + 0.035f), C(210, 214, 216, 0.25f)); // garis reflektor
                    break;
                case "coat":
                    Box(b, new Vector3(0, T * 0.6f, dp * 0.5f + 0.004f), new Vector3(w * 0.26f, T * 0.7f, 0.012f), s.top2);                 // baju jaga di dalam
                    Box(b, new Vector3(w * 0.3f, T * 0.62f, dp * 0.5f + 0.01f), new Vector3(0.08f, 0.06f, 0.012f), Mul(s.top, 0.85f));      // saku
                    break;
                case "hoodie":
                    PBall(b, new Vector3(0, T * 0.98f, -dp * 0.42f), new Vector3(w * 0.36f, T * 0.16f, dp * 0.28f), s.top, s.pat);          // tudung
                    Box(b, new Vector3(0, T * 0.25f, dp * 0.5f + 0.01f), new Vector3(w * 0.5f, T * 0.2f, 0.02f), Mul(s.top, 0.85f));        // kantong
                    for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * 0.04f, T * 0.7f, dp * 0.5f + 0.01f), new Vector3(0.01f, T * 0.25f, 0.008f), s.top2); // tali
                    break;
                case "armor":
                    PBox(b, new Vector3(0, T * 0.58f, 0), new Vector3(w * 0.94f, T * 0.66f, dp + 0.05f), s.vestPat > 0 ? Mul(s.top, 0.88f) : s.top2, s.vestPat);
                    for (int i = -1; i <= 1; i++) PBox(b, new Vector3(i * w * 0.26f, T * 0.4f, dp * 0.5f + 0.045f), new Vector3(w * 0.2f, T * 0.18f, 0.05f), Mul(s.vestPat > 0 ? s.top : s.top2, 0.8f), s.vestPat);
                    if (s.vestPat == 0) Box(b, new Vector3(0, T * 0.72f, dp * 0.5f + 0.03f), new Vector3(w * 0.4f, 0.05f, 0.01f), C(220, 220, 210, 0.4f)); // tulisan POLISI
                    break;
                case "tank":
                    for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * w * 0.38f, T * 0.92f, 0), new Vector3(0.05f, T * 0.15f, dp * 0.9f), s.skin); // bahu terbuka
                    break;
            }
            if (s.soldier && s.vest.a > 0f)
            {   // rompi pelat taktis: kantong magasin, radio, kantong granat
                PBox(b, new Vector3(0, T * 0.6f, 0), new Vector3(w * 0.92f, T * 0.66f, dp + 0.05f), s.vest, s.vestPat);
                for (int i = -1; i <= 1; i++) PBox(b, new Vector3(i * w * 0.27f, T * 0.42f, dp * 0.5f + 0.05f), new Vector3(w * 0.22f, T * 0.2f, 0.055f), Mul(s.vest, 0.82f), s.vestPat);
                Box(b, new Vector3(-w * 0.3f, T * 0.8f, dp * 0.5f + 0.04f), new Vector3(w * 0.16f, T * 0.14f, 0.04f), C(30, 30, 30, 0.5f));      // radio
                Box(b, new Vector3(-w * 0.3f, T * 0.95f, dp * 0.5f + 0.04f), new Vector3(0.01f, T * 0.2f, 0.01f), C(20, 20, 20, 0.4f));            // antena
                Box(b, new Vector3(w * 0.3f, T * 0.78f, dp * 0.5f + 0.04f), new Vector3(w * 0.14f, T * 0.12f, 0.035f), Mul(s.vest, 0.75f));
                for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * w * 0.3f, T * 0.97f, 0), new Vector3(w * 0.16f, 0.04f, dp + 0.06f), Mul(s.vest, 0.8f)); // tali bahu
            }
            if (s.pack) { PBox(b, new Vector3(0, T * 0.58f, -dp * 0.5f - 0.08f), new Vector3(w * 0.78f, T * 0.7f, 0.15f), s.gear, s.soldier ? s.vestPat : 0); Box(b, new Vector3(0, T * 0.95f, -dp * 0.5f - 0.08f), new Vector3(w * 0.6f, 0.05f, 0.12f), Mul(s.gear, 0.75f)); if (s.soldier) Tube(b, new Vector3(-w * 0.35f, T * 0.92f, -dp * 0.5f - 0.1f), new Vector3(w * 0.35f, T * 0.92f, -dp * 0.5f - 0.1f), 0.05f, 0.05f, Mul(s.gear, 0.85f), 8); } // ransel + matras
            if (s.ribs)
            {   // rusuk terbuka di sisi badan
                float side = s.mutant ? 0f : 1f;
                Box(b, new Vector3(w * 0.25f * side, T * 0.55f, dp * 0.5f + 0.006f), new Vector3(w * (s.mutant ? 0.6f : 0.3f), T * 0.34f, 0.012f), C(60, 10, 10, 0.6f));
                for (int i = 0; i < 4; i++) Box(b, new Vector3(w * 0.25f * side, T * (0.43f + i * 0.075f), dp * 0.5f + 0.014f), new Vector3(w * (s.mutant ? 0.56f : 0.28f), 0.022f, 0.014f), Bone);
            }
            if (s.boil) { var r = new System.Random(s.seed + 5); for (int i = 0; i < 10; i++) Glow(b, new Vector3(((float)r.NextDouble() - 0.5f) * w, T * (0.15f + 0.75f * (float)r.NextDouble()), (r.NextDouble() < 0.7 ? 1f : -1f) * dp * (0.5f + 0.3f * s.belly)), 0.025f + 0.035f * (float)r.NextDouble(), Pus); }
            if (s.zombie) { Gore(b, s, 1, -w * 0.4f, w * 0.4f, T * 0.15f, T * 0.85f, dp * 0.5f + 0.02f, s.blood + s.raw); Gore(b, s, 2, -w * 0.4f, w * 0.4f, T * 0.2f, T * 0.8f, -dp * 0.5f - 0.02f, s.raw); Box(b, new Vector3(0, T * 0.88f, dp * 0.5f + 0.02f), new Vector3(w * 0.35f, 0.07f, 0.012f), Blood); }
            else if (s.blood > 0f) Gore(b, s, 1, -w * 0.4f, w * 0.4f, T * 0.2f, T * 0.8f, dp * 0.5f + 0.02f, s.blood);
            if (s.mutant)
            {   // badan mutan: kulit pucat dengan daging merah, rusuk terbuka bercahaya hijau, duri tulang di sepanjang punggung, bisul kuning
                Glow(b, new Vector3(0, T * 0.5f, dp * 0.42f), T * 0.16f, Core);
                for (int i = 0; i < 3; i++) GlowBox(b, new Vector3(0, T * (0.42f + i * 0.08f), dp * 0.5f + 0.008f), new Vector3(w * 0.5f, 0.012f, 0.01f), new Color(0.5f, 0.9f, 0.2f, 0.8f));
                var r = new System.Random(7);
                for (int i = 0; i < 8; i++) Box(b, new Vector3(((float)r.NextDouble() - 0.5f) * w, T * (0.3f + 0.65f * (float)r.NextDouble()), (r.NextDouble() < 0.5 ? 1f : -1f) * dp * 0.51f), new Vector3(0.06f + 0.08f * (float)r.NextDouble(), 0.06f + 0.1f * (float)r.NextDouble(), 0.02f), Flesh);
                for (int i = 0; i < 8; i++) { float y = T * (0.12f + i * 0.12f), sz = 0.04f + 0.03f * Mathf.Sin(i * 1.3f + 1f); Spike(b, new Vector3(0, y, -dp * 0.45f), new Vector3(0, y + sz * 1.8f, -dp * 0.45f - sz * 4f), sz); }
                for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < 3; i++) Spike(b, new Vector3(sd * w * (0.2f + i * 0.1f), T * (0.9f - i * 0.05f), -dp * 0.3f), new Vector3(sd * w * (0.3f + i * 0.18f), T * (1.2f - i * 0.04f), -dp * 0.7f), 0.045f);
                for (int i = 0; i < 12; i++) Glow(b, new Vector3(((float)r.NextDouble() - 0.5f) * w, T * (0.55f + 0.45f * (float)r.NextDouble()), (r.NextDouble() < 0.4 ? 1f : -0.6f) * dp * 0.52f), 0.02f + 0.025f * (float)r.NextDouble(), Pus);
            }
        });

        // kepala: tengkorak besar, wajah, mata, rambut / helm / topi / tudung / bandana, luka. asal = pangkal leher
        public static Mesh Head(BodySpec s) => Get(s.key + "_head", b =>
        {
            var d = DimOf(s); float n = d.neck, R = d.head * 0.5f, cy = n + R;
            Tube(b, Vector3.zero, new Vector3(0, n + 0.02f, 0.01f), 0.05f * d.bulk, 0.045f * d.bulk, s.skin);
            b.Ball(new Vector3(0, cy, 0.01f), new Vector3(R * 0.88f, R, R * 0.96f), s.skin, 14);
            if (!s.jawless) Box(b, new Vector3(0, cy - R * 0.55f, R * 0.35f), new Vector3(R * 1.2f, R * 0.5f, R * 0.9f), s.skin);       // rahang
            else { Box(b, new Vector3(0, cy - R * 0.5f, R * 0.4f), new Vector3(R * 1.0f, R * 0.25f, R * 0.7f), Flesh); for (int i = -2; i <= 2; i++) Box(b, new Vector3(i * R * 0.17f, cy - R * 0.42f, R * 0.78f), new Vector3(R * 0.1f, R * 0.14f, R * 0.06f), Bone); } // rahang copot
            if (!s.noNose) Box(b, new Vector3(0, cy - R * 0.05f, R * 0.9f), new Vector3(R * 0.22f, R * 0.4f, R * 0.25f), Mul(s.skin, 0.92f));
            else Box(b, new Vector3(0, cy - R * 0.05f, R * 0.88f), new Vector3(R * 0.24f, R * 0.18f, R * 0.06f), C(30, 8, 8, 0.6f));
            if (s.zombie)
            {   // mata kuning menyala menonjol, kantong mata gelap, mulut menganga bergigi berdarah
                for (int i = -1; i <= 1; i += 2) { Box(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.8f), new Vector3(R * 0.36f, R * 0.26f, R * 0.06f), Mul(s.skin, 0.55f)); Glow(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.86f), R * 0.13f, s.eye); }
                if (!s.jawless) { Box(b, new Vector3(0, cy - R * 0.55f, R * 0.82f), new Vector3(R * 0.66f, R * 0.26f, R * 0.08f), C(50, 10, 10, 0.5f)); Box(b, new Vector3(0, cy - R * 0.45f, R * 0.85f), new Vector3(R * 0.56f, R * 0.07f, R * 0.05f), C(200, 186, 140, 0.4f)); Box(b, new Vector3(0, cy - R * 0.66f, R * 0.85f), new Vector3(R * 0.5f, R * 0.06f, R * 0.05f), C(190, 176, 130, 0.4f)); }
                Box(b, new Vector3(R * 0.1f, cy - R * 0.85f, R * 0.7f), new Vector3(R * 0.5f, R * 0.3f, R * 0.05f), Blood); // darah di dagu
                if (s.skull) { b.Ball(new Vector3(R * 0.35f, cy + R * 0.55f, R * 0.1f), new Vector3(R * 0.45f, R * 0.35f, R * 0.5f), Bone, 8); Box(b, new Vector3(R * 0.35f, cy + R * 0.4f, R * 0.45f), new Vector3(R * 0.5f, R * 0.12f, R * 0.1f), Flesh); }
                if (s.raw > 0.3f) Box(b, new Vector3(-R * 0.6f, cy + R * 0.1f, R * 0.5f), new Vector3(R * 0.1f, R * 0.5f, R * 0.4f), Flesh);
            }
            else
            {
                var eye = s.closedEyes ? Mul(s.skin, 0.7f) : C(30, 24, 22, 0.4f);
                for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.84f), new Vector3(R * 0.26f, R * (s.closedEyes ? 0.05f : 0.13f), R * 0.08f), eye);
                for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * R * 0.36f, cy + R * 0.3f, R * 0.86f), new Vector3(R * 0.34f, R * 0.07f, R * 0.06f), Mul(s.hair, 0.9f)); // alis
                if (s.blood > 0f) Box(b, new Vector3(R * 0.3f, cy + R * 0.3f, R * 0.8f), new Vector3(R * 0.3f, R * 0.5f, R * 0.06f), Blood);
            }
            if (s.beard.a > 0f) { Box(b, new Vector3(0, cy - R * 0.62f, R * 0.5f), new Vector3(R * 1.25f, R * 0.5f, R * 0.85f), s.beard); Box(b, new Vector3(0, cy - R * 0.25f, R * 0.88f), new Vector3(R * 0.6f, R * 0.1f, R * 0.08f), s.beard); }
            if (s.mask) { Box(b, new Vector3(0, cy - R * 0.25f, R * 0.85f), new Vector3(R * 1.2f, R * 0.7f, R * 0.25f), C(40, 42, 40, 0.5f)); CarModel.Cyl(b, new Vector3(0, cy - R * 0.4f, R * 1.0f), new Vector3(0, cy - R * 0.45f, R * 1.3f), R * 0.25f, R * 0.22f, C(60, 62, 60, 0.4f), 10); for (int i = -1; i <= 1; i += 2) Glow(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.98f), R * 0.15f, C(200, 230, 120, 0.5f)); }
            if (s.mutant)
            {   // rahang lebar bergigi berlumur darah, mata oranye menyala, jambul duri tulang
                Box(b, new Vector3(0, cy - R * 0.75f, R * 0.5f), new Vector3(R * 1.7f, R * 0.55f, R * 1.2f), Flesh);
                Box(b, new Vector3(0, cy - R * 0.66f, R * 1.08f), new Vector3(R * 1.3f, R * 0.36f, R * 0.06f), C(40, 8, 10, 0.5f));
                for (int i = -3; i <= 3; i++) { Spike(b, new Vector3(i * R * 0.18f, cy - R * 0.5f, R * 1.08f), new Vector3(i * R * 0.18f, cy - R * 0.78f, R * 1.12f), R * 0.07f); Spike(b, new Vector3(i * R * 0.18f, cy - R * 0.86f, R * 1.08f), new Vector3(i * R * 0.18f, cy - R * 0.62f, R * 1.12f), R * 0.06f); }
                for (int i = -1; i <= 1; i += 2) Glow(b, new Vector3(i * R * 0.38f, cy + R * 0.14f, R * 0.9f), R * 0.15f, s.eye);
                for (int i = 0; i < 7; i++) Spike(b, new Vector3(0, cy + R * (0.85f - i * 0.2f), R * (0.4f - i * 0.25f)), new Vector3(0, cy + R * (1.9f - i * 0.1f), R * (0.1f - i * 0.4f)), R * 0.14f);
                Box(b, new Vector3(-R * 0.3f, cy + R * 0.4f, R * 0.5f), new Vector3(R * 0.6f, R * 0.5f, R * 0.5f), Flesh);
            }
            // rambut / tutup kepala
            switch (s.helmet.a > 0f ? "helmet" : s.hairKind)
            {
                case "bald": break;
                case "helmet":
                    var hc = s.helmet.a > 0f ? s.helmet : s.top;
                    PBall(b, new Vector3(0, cy + R * 0.25f, 0), new Vector3(R * 1.06f, R * 0.86f, R * 1.12f), hc, s.soldier ? 0 : s.pat, 14);
                    Box(b, new Vector3(0, cy + R * 0.12f, R * 0.35f), new Vector3(R * 2.06f, R * 0.12f, R * 1.45f), Mul(hc, 0.82f));
                    if (s.soldier) Box(b, new Vector3(0, cy + R * 0.7f, R * 0.75f), new Vector3(R * 0.3f, R * 0.25f, R * 0.12f), C(30, 30, 30, 0.4f)); // dudukan NVG
                    break;
                case "cap":
                    PBall(b, new Vector3(0, cy + R * 0.35f, -R * 0.05f), new Vector3(R * 0.96f, R * 0.68f, R * 1.0f), Mul(s.top2, 1f), 0, 12);
                    Box(b, new Vector3(0, cy + R * 0.38f, R * 1.0f), new Vector3(R * 1.3f, R * 0.07f, R * 0.7f), Mul(s.top2, 0.8f));
                    break;
                case "hard":
                    b.Ball(new Vector3(0, cy + R * 0.4f, 0), new Vector3(R * 1.0f, R * 0.72f, R * 1.05f), C(236, 196, 40, 0.6f), 12);
                    Box(b, new Vector3(0, cy + R * 0.28f, 0.0f), new Vector3(R * 2.2f, R * 0.08f, R * 2.3f), C(224, 186, 36, 0.6f));
                    break;
                case "hood":
                    PBall(b, new Vector3(0, cy + R * 0.18f, -R * 0.2f), new Vector3(R * 1.12f, R * 1.15f, R * 1.08f), s.top, s.pat, 12);
                    break;
                case "long":
                    b.Ball(new Vector3(0, cy + R * 0.32f, -R * 0.08f), new Vector3(R * 0.94f, R * 0.76f, R * 0.98f), s.hair, 12);
                    Box(b, new Vector3(0, cy - R * 0.3f, -R * 0.62f), new Vector3(R * 1.6f, R * 1.6f, R * 0.45f), s.hair, 0.85f);
                    for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * R * 0.82f, cy - R * 0.1f, -R * 0.1f), new Vector3(R * 0.22f, R * 1.2f, R * 0.8f), s.hair);
                    break;
                case "pony":
                    b.Ball(new Vector3(0, cy + R * 0.32f, -R * 0.08f), new Vector3(R * 0.94f, R * 0.74f, R * 0.98f), s.hair, 12);
                    CarModel.Cyl(b, new Vector3(0, cy + R * 0.3f, -R * 0.9f), new Vector3(0, cy - R * 0.8f, -R * 1.2f), R * 0.25f, R * 0.08f, s.hair, 8);
                    break;
                case "messy":
                    b.Ball(new Vector3(0, cy + R * 0.34f, -R * 0.06f), new Vector3(R * 0.95f, R * 0.78f, R * 1.0f), s.hair, 12);
                    for (int i = 0; i < 7; i++) { float a = i * 0.9f; CarModel.Cyl(b, new Vector3(Mathf.Cos(a) * R * 0.5f, cy + R * 0.75f, Mathf.Sin(a) * R * 0.5f), new Vector3(Mathf.Cos(a) * R * 0.95f, cy + R * (1.05f + 0.1f * (i % 2)), Mathf.Sin(a) * R * 0.9f), R * 0.16f, R * 0.02f, s.hair, 5); }
                    break;
                default: // pendek
                    b.Ball(new Vector3(0, cy + R * 0.34f, -R * 0.08f), new Vector3(R * 0.93f, R * 0.72f, R * 0.98f), s.hair, 12);
                    break;
            }
            if (s.band.a > 0f)
            {   // bandana merah dengan ujung ikatan berkibar
                Tube(b, new Vector3(0, cy + R * 0.42f, 0), new Vector3(0, cy + R * 0.66f, 0), R * 1.0f, R * 0.97f, s.band, 14);
                Box(b, new Vector3(R * 0.15f, cy + R * 0.3f, -R * 1.15f), new Vector3(R * 0.22f, R * 0.8f, R * 0.08f), s.band);
                Box(b, new Vector3(-R * 0.12f, cy + R * 0.25f, -R * 1.2f), new Vector3(R * 0.2f, R * 0.7f, R * 0.08f), Mul(s.band, 0.85f));
            }
        });

        // lengan atas / bawah / tangan: ruas mengarah ke -y dari sendinya; lengan baju sesuai jenis atasan
        public static Mesh Upper(BodySpec s) => Get(s.key + "_upper", b =>
        {
            var d = DimOf(s); float r = 0.046f * d.arm;
            Color sl = LongSleeve(s) || s.topKind == "tee" ? SleeveCol(s) : s.skin; int sp = sl == s.skin ? 0 : SleevePat(s);
            if (s.topKind == "tee") { PTube(b, Vector3.zero, new Vector3(0, -d.upper * 0.5f, 0), r * 1.2f, r * 1.12f, s.top, s.pat); Tube(b, new Vector3(0, -d.upper * 0.45f, 0), new Vector3(0, -d.upper, 0), r * 0.98f, r * 0.86f, s.skin); }
            else PTube(b, Vector3.zero, new Vector3(0, -d.upper, 0), r * 1.05f, r * 0.86f, sl, sp);
            PBall(b, Vector3.zero, Vector3.one * r * 1.18f, s.topKind == "tank" || s.topKind == "none" || s.topKind == "dress" ? s.skin : sl, sp, 8);
            if (s.soldier) PBox(b, new Vector3(r * 0.9f, -d.upper * 0.3f, 0), new Vector3(0.02f, 0.07f, 0.06f), Mul(sl, 0.8f), sp); // kantong lengan
            if (s.zombie && (s.raw > 0.3f || s.blood > 0.6f) && !LongSleeve(s)) Box(b, new Vector3(0, -d.upper * 0.6f, r * 0.85f), new Vector3(r * 1.1f, d.upper * 0.3f, 0.012f), Flesh);
            if (s.mutant) { b.Ball(new Vector3(0, -d.upper * 0.4f, 0.01f), new Vector3(r * 1.5f, d.upper * 0.42f, r * 1.4f), s.skin, 10); Box(b, new Vector3(0, -d.upper * 0.35f, r * 1.25f), new Vector3(r * 1.4f, d.upper * 0.4f, 0.02f), Flesh); Glow(b, new Vector3(r * 1.2f, -d.upper * 0.25f, 0), r * 0.35f, Pus); Spike(b, new Vector3(0, -0.02f, -r), new Vector3(0, 0.1f, -r * 3.5f), r * 0.6f); }
            if (s.boil) Glow(b, new Vector3(r, -d.upper * 0.5f, 0), r * 0.35f, Pus);
            if (s.stump >= 0) { b.Ball(new Vector3(0, -d.upper, 0), Vector3.one * r * 0.92f, Flesh, 8); Box(b, new Vector3(0, -d.upper - r * 0.6f, 0), new Vector3(r * 0.4f, r * 0.6f, r * 0.4f), Bone); } // ujung tangan buntung
        });
        public static Mesh Fore(BodySpec s) => Get(s.key + "_fore", b =>
        {
            var d = DimOf(s); float r = 0.039f * d.arm;
            var arm = LongSleeve(s) ? SleeveCol(s) : s.skin; int sp = LongSleeve(s) ? SleevePat(s) : 0;
            PTube(b, Vector3.zero, new Vector3(0, -d.fore, 0), r * 1.05f, r * 0.78f, arm, sp);
            PBall(b, Vector3.zero, Vector3.one * r * 1.08f, arm, sp, 8);
            if (LongSleeve(s)) Tube(b, new Vector3(0, -d.fore * 0.82f, 0), new Vector3(0, -d.fore, 0), r * 0.8f, r * 0.74f, s.gloves ? C(40, 38, 34, 0.7f) : s.skin); // pergelangan
            if (s.zombie && !LongSleeve(s)) Box(b, new Vector3(0, -d.fore * 0.55f, r * 0.75f), new Vector3(r * 1.2f, d.fore * 0.28f, 0.01f), Blood);
            if (s.mutant) { b.Ball(new Vector3(0, -d.fore * 0.3f, 0), new Vector3(r * 1.35f, d.fore * 0.35f, r * 1.3f), s.skin, 10); Box(b, new Vector3(0, -d.fore * 0.6f, r * 1.1f), new Vector3(r * 1.3f, d.fore * 0.4f, 0.02f), Flesh); }
        });
        public static Mesh Hand(BodySpec s) => Get(s.key + "_hand", b =>
        {
            var d = DimOf(s); float k = d.H / 1.62f * d.arm;
            var c = s.gloves ? C(40, 38, 34, 0.7f) : s.skin;
            Box(b, new Vector3(0, -0.04f * k, 0.01f), new Vector3(0.06f * k, 0.08f * k, 0.035f * k), c);
            Box(b, new Vector3(0, -0.085f * k, 0.02f), new Vector3(0.055f * k, 0.04f * k, 0.03f * k), Mul(c, 0.92f));
            if (s.mutant) for (int i = -1; i <= 1; i++) Spike(b, new Vector3(i * 0.02f * k, -0.08f * k, 0.03f), new Vector3(i * 0.03f * k, -0.26f * k, 0.1f), 0.016f * k); // cakar tulang panjang
            else if (s.zombie) for (int i = -1; i <= 1; i++) Box(b, new Vector3(i * 0.016f * k, -0.115f * k, 0.02f), new Vector3(0.012f * k, 0.035f * k, 0.012f * k), Mul(s.skin, 0.8f));
        });

        // paha / betis / sepatu sesuai jenis bawahan
        public static Mesh Thigh(BodySpec s) => Get(s.key + "_thigh", b =>
        {
            var d = DimOf(s); float r = 0.062f * d.leg;
            bool skinLeg = s.bottom == "none" || s.bottom == "skirt";
            Color c = skinLeg ? s.skin : s.pants; int p = skinLeg ? 0 : s.pantsPat;
            PTube(b, Vector3.zero, new Vector3(0, -d.thigh, 0), r, r * 0.8f, c, p);
            PBall(b, Vector3.zero, Vector3.one * r, c, p, 8);
            if (s.bottom == "cargo" || s.soldier) PBox(b, new Vector3(r * 0.95f, -d.thigh * 0.5f, 0.01f), new Vector3(0.035f, 0.11f, 0.09f), Mul(s.pants, 0.85f), p);
            if (s.bottom == "torn") { Box(b, new Vector3(0, -d.thigh * 0.65f, r * 0.82f), new Vector3(r * 1.2f, 0.07f, 0.012f), s.skin); Box(b, new Vector3(r * 0.6f, -d.thigh * 0.3f, r * 0.7f), new Vector3(r * 0.6f, 0.05f, 0.012f), Flesh); }
            if (s.zombie && s.bottom == "jeans" && s.blood > 0.6f) Box(b, new Vector3(0, -d.thigh * 0.4f, r * 0.82f), new Vector3(r * 0.9f, d.thigh * 0.3f, 0.01f), Blood);
            if (s.mutant) b.Ball(new Vector3(0, -d.thigh * 0.4f, 0), new Vector3(r * 1.35f, d.thigh * 0.45f, r * 1.3f), s.pants, 10);
        });
        public static Mesh Shin(BodySpec s) => Get(s.key + "_shin", b =>
        {
            var d = DimOf(s); float r = 0.05f * d.leg;
            bool skinLeg = s.bottom == "none" || s.bottom == "skirt" || s.bottom == "shorts";
            Color c = skinLeg ? s.skin : s.pants; int p = skinLeg ? 0 : s.pantsPat;
            if (s.bottom == "torn") { PTube(b, Vector3.zero, new Vector3(0, -d.shin * 0.55f, 0), r, r * 0.9f, s.pants, 0); Tube(b, new Vector3(0, -d.shin * 0.5f, 0), new Vector3(0, -d.shin, 0), r * 0.85f, r * 0.75f, s.skin); }
            else PTube(b, Vector3.zero, new Vector3(0, -d.shin, 0), r, r * 0.8f, c, p);
            PBall(b, Vector3.zero, Vector3.one * r * 1.02f, c, p, 8);
            if (s.soldier) Box(b, new Vector3(0, -0.02f, r * 0.85f), new Vector3(r * 1.7f, 0.08f, 0.035f), C(36, 36, 32, 0.6f)); // pelindung lutut
            if (s.soldier || (s.shoes && s.bottom == "cargo")) Tube(b, new Vector3(0, -d.shin * 0.72f, 0), new Vector3(0, -d.shin, 0), r * 0.9f, r * 0.86f, s.shoe); // sepatu bot tinggi
            if (s.mutant) b.Ball(new Vector3(0, -d.shin * 0.3f, -0.01f), new Vector3(r * 1.3f, d.shin * 0.35f, r * 1.35f), s.pants, 10);
        });
        public static Mesh Foot(BodySpec s) => Get(s.key + "_foot", b =>
        {
            var d = DimOf(s); float k = d.H / 1.62f * Mathf.Lerp(1f, d.leg, 0.5f);
            var c = s.shoes ? s.shoe : s.skin;
            Box(b, new Vector3(0, -0.03f * k, 0.035f * k), new Vector3(0.09f * k, 0.07f * k, 0.2f * k), c);
            if (s.shoes) Box(b, new Vector3(0, -0.06f * k, 0.04f * k), new Vector3(0.095f * k, 0.018f * k, 0.21f * k), Mul(c, 0.6f)); // sol
            else for (int i = -1; i <= 1; i++) Box(b, new Vector3(i * 0.025f * k, -0.05f * k, 0.14f * k), new Vector3(0.02f * k, 0.025f * k, 0.03f * k), Mul(s.skin, 0.85f)); // jari kaki
            if (s.mutant) for (int i = -1; i <= 1; i++) Spike(b, new Vector3(i * 0.03f * k, -0.04f * k, 0.12f * k), new Vector3(i * 0.04f * k, -0.06f * k, 0.24f * k), 0.015f * k);
        });
    }

    // ------------------------------------------------------------------------------------------------------------
    public class Body3D
    {
        public readonly Transform root;
        public Transform hips, spine, head, shL, shR, upL, upR, foL, foR, haL, haR, thL, thR, shnL, shnR, ftL, ftR, gun;
        readonly List<MeshRenderer> rends = new List<MeshRenderer>();
        public BodySpec spec; public Body3DKit.Dim dim;
        bool shown = true;

        public Body3D(Transform parent, string name)
        {
            root = new GameObject(name).transform; root.SetParent(parent, false);
            hips = Node(root, "hips"); spine = Node(hips, "spine"); head = Node(spine, "head");
            shL = Node(spine, "shL"); shR = Node(spine, "shR");
            upL = Node(shL, "upL"); upR = Node(shR, "upR"); foL = Node(upL, "foL"); foR = Node(upR, "foR"); haL = Node(foL, "haL"); haR = Node(foR, "haR");
            thL = Node(hips, "thL"); thR = Node(hips, "thR"); shnL = Node(thL, "shnL"); shnR = Node(thR, "shnR"); ftL = Node(shnL, "ftL"); ftR = Node(shnR, "ftR");
        }

        Transform Node(Transform p, string n)
        {
            var t = new GameObject(n).transform; t.SetParent(p, false);
            var mf = t.gameObject.AddComponent<MeshFilter>(); var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = CarModel.Mat; r.sortingOrder = Order.Enemy; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.allowOcclusionWhenDynamic = false; rends.Add(r);
            return t;
        }
        static void M(Transform t, Mesh m) => t.GetComponent<MeshFilter>().sharedMesh = m;

        public void Build(BodySpec s)
        {
            spec = s; dim = Body3DKit.DimOf(s); var d = dim;
            M(hips, Body3DKit.Pelvis(s)); M(spine, Body3DKit.Torso(s)); M(head, Body3DKit.Head(s));
            var up = Body3DKit.Upper(s); var fo = Body3DKit.Fore(s); var ha = Body3DKit.Hand(s);
            M(upL, up); M(upR, up); M(foL, fo); M(foR, fo); M(haL, ha); M(haR, ha);
            var th = Body3DKit.Thigh(s); var sh = Body3DKit.Shin(s); var ft = Body3DKit.Foot(s);
            M(thL, th); M(thR, th); M(shnL, sh); M(shnR, sh); M(ftL, ft); M(ftR, ft);
            bool legs = !s.noLegs;
            foreach (var t in new[] { shnL, shnR, ftL, ftR }) t.gameObject.SetActive(legs);
            // tangan buntung (seperti gambar lama): 0 = kanan, 1 = kiri; lengan bawah & tangan hilang, ujungnya berdarah
            foL.gameObject.SetActive(s.stump != 1); haL.gameObject.SetActive(s.stump != 1);
            foR.gameObject.SetActive(s.stump != 0); haR.gameObject.SetActive(s.stump != 0);
            hips.localPosition = new Vector3(0, d.hip, 0);
            spine.localPosition = new Vector3(0, 0.03f, 0);
            head.localPosition = new Vector3(0, d.torso, 0.01f);
            shL.localPosition = new Vector3(-d.sw, d.torso * 0.9f, 0); shR.localPosition = new Vector3(d.sw, d.torso * 0.9f, 0);
            foL.localPosition = foR.localPosition = new Vector3(0, -d.upper, 0);
            haL.localPosition = haR.localPosition = new Vector3(0, -d.fore, 0);
            thL.localPosition = new Vector3(-d.hw, -0.02f, 0); thR.localPosition = new Vector3(d.hw, -0.02f, 0);
            shnL.localPosition = shnR.localPosition = new Vector3(0, -d.thigh, 0);
            ftL.localPosition = ftR.localPosition = new Vector3(0, -d.shin, 0);
        }

        // senjata di tangan kanan (anak dari badan supaya ikut condong)
        public void SetGun(WeaponId? w)
        {
            if (!gun) { gun = Node(spine, "gun"); }
            gun.gameObject.SetActive(w.HasValue);
            if (w.HasValue) M(gun, Gun3D.Get(w.Value));
        }

        public void Show(bool on)
        {
            if (on == shown) return; shown = on;
            foreach (var r in rends) if (r) r.enabled = on;
        }
        public bool Shown => shown;
        public void SetOrder(int o) { foreach (var r in rends) if (r) r.sortingOrder = o; }

        // menghadap arah di tanah + kemiringan badan (derajat; pitch + = condong ke depan, roll + = ke kanan)
        public void Place(Vector2 feet, Vector2 face, float yawExtra = 0f, float fall = 0f, float fallSide = 0f, float lift = 0f)
        {
            if (face.sqrMagnitude < 1e-6f) face = Vector2.right;
            var f3 = new Vector3(face.x, face.y, 0f).normalized;
            var q = Quaternion.LookRotation(f3, Vector3.back);
            root.SetPositionAndRotation(new Vector3(feet.x, feet.y, -lift), q * Quaternion.Euler(fall, yawExtra, fallSide));
        }

        // ---- IK dua ruas: bahu -> siku -> tangan menuju target (ruang dunia); pole = arah siku
        public void ArmIK(Transform sh, Transform up, Transform fo, Transform ha, Vector3 target, Vector3 pole, Quaternion? handRot = null)
        {
            Vector3 S = sh.position; float a = dim.upper, b = dim.fore;
            Vector3 dv = target - S; float d = Mathf.Clamp(dv.magnitude, Mathf.Abs(a - b) + 1e-3f, a + b - 1e-3f);
            Vector3 dir = dv.sqrMagnitude > 1e-8f ? dv.normalized : -sh.up;
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f), sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 pl = Vector3.ProjectOnPlane(pole, dir); if (pl.sqrMagnitude < 1e-6f) pl = Vector3.ProjectOnPlane(-root.up, dir); pl.Normalize();
            Vector3 E = S + dir * (a * cosA) + pl * (a * sinA), T = S + dir * d;
            up.rotation = Bone(E - S, pl); fo.rotation = Bone(T - E, pl);
            if (handRot.HasValue) ha.rotation = handRot.Value; else ha.localRotation = Quaternion.identity;
        }

        // rotasi ruas yang -y lokalnya menunjuk ke 'down' (dunia); 'hint' menentukan putaran di sumbunya
        public Quaternion Bone(Vector3 down, Vector3 hint)
        {
            var u = -down.normalized; var f = Vector3.ProjectOnPlane(hint, u);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.ProjectOnPlane(root.forward, u);
            if (f.sqrMagnitude < 1e-6f) f = Vector3.ProjectOnPlane(root.up, u);
            return Quaternion.LookRotation(f.normalized, u);
        }

        // gabungkan seluruh ruas jadi satu mesh diam (mayat): ringan dan tidak perlu dianimasikan lagi
        public Mesh Bake()
        {
            var list = new List<CombineInstance>(); var inv = root.worldToLocalMatrix;
            foreach (var r in rends)
            {
                if (!r || !r.gameObject.activeInHierarchy) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                list.Add(new CombineInstance { mesh = mf.sharedMesh, transform = inv * r.transform.localToWorldMatrix });
            }
            var me = new Mesh { name = "Corpse3D", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            me.CombineMeshes(list.ToArray(), true, true);
            return me;
        }
    }

    // mayat 3D (dari Body3D.Bake): dibatasi jumlahnya, yang paling lama dihapus
    public static class Corpse3D
    {
        static readonly Queue<GameObject> all = new Queue<GameObject>();
        internal static void ResetStatics() { all.Clear(); }
        const int Cap = 160;
        public static void Make(Body3D body, Transform parent, bool keep = false) // keep = tidak ikut dihapus saat mayat terlalu banyak (terkulai di kawat berduri)
        {
            var me = body.Bake();
            var go = new GameObject("Corpse3D"); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(body.root.position, body.root.rotation);
            go.AddComponent<MeshFilter>().sharedMesh = me;
            go.AddComponent<OwnMesh>().mesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = CarModel.Mat; r.sortingOrder = Order.Corpse; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (keep) return;
            all.Enqueue(go);
            while (all.Count > Cap) { var o = all.Dequeue(); if (o) Object.Destroy(o); }
        }
    }

    // mayat hiasan diam (level dibangun): badan dipose tergeletak, dibekukan satu mesh, kerangkanya dibuang. Tidak ikut batas Corpse3D.
    public static class Corpse3DProp
    {
        public static GameObject Make(Transform parent, Vector2 at, float yaw, BodySpec spec, System.Random r)
        {
            var b = new Body3D(parent, "pose"); b.Build(spec);
            float R(float a, float c) => a + (c - a) * (float)r.NextDouble();
            bool back = r.NextDouble() < 0.55; // telentang / tersungkur
            var f = new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad));
            b.Place(at, f, 0f, back ? -86f : 86f, R(-8f, 8f), 0.09f * spec.bulk); // diangkat setebal badan supaya punggung/dada tidak tenggelam di aspal
            var d = b.dim; b.hips.localPosition = new Vector3(0, d.hip, 0);
            b.spine.localRotation = Quaternion.Euler(R(-12f, 8f), R(-15f, 15f), R(-12f, 12f));
            b.head.localRotation = Quaternion.Euler(R(-20f, 25f), R(-60f, 60f), R(-30f, 30f));
            b.upL.localRotation = Quaternion.Euler(R(-170f, -10f), 0, -R(10f, 80f)); b.upR.localRotation = Quaternion.Euler(R(-170f, -10f), 0, R(10f, 80f));
            b.foL.localRotation = Quaternion.Euler(R(-90f, -5f), 0, 0); b.foR.localRotation = Quaternion.Euler(R(-90f, -5f), 0, 0);
            var tl = new Vector3(R(-40f, 5f), 0, -R(3f, 25f)); var tr = new Vector3(R(-40f, 5f), 0, R(3f, 25f)); float kl = R(5f, 90f), kr = R(5f, 60f);
            b.thL.localRotation = Quaternion.Euler(tl); b.thR.localRotation = Quaternion.Euler(tr);
            b.shnL.localRotation = Quaternion.Euler(kl, 0, 0); b.shnR.localRotation = Quaternion.Euler(kr, 0, 0);
            b.ftL.localRotation = Quaternion.Euler(R(-30f, 20f), 0, 0); b.ftR.localRotation = Quaternion.Euler(R(-30f, 20f), 0, 0);
            var me = b.Bake();
            var go = new GameObject("Corpse3D"); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(b.root.position, b.root.rotation);
            go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<OwnMesh>().mesh = me;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = CarModel.Mat; mr.sortingOrder = Order.Corpse; mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Object.Destroy(b.root.gameObject);
            return go;
        }
    }

    // mesh milik objek ini sendiri: ikut dihapus bersama objeknya (mayat 3D)
    public class OwnMesh : MonoBehaviour { public Mesh mesh; void OnDestroy() { if (mesh) Destroy(mesh); } }
}
