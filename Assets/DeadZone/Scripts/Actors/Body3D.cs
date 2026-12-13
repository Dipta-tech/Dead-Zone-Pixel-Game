using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // ============================================================================================================
    // Karakter 3D yang dibuat dari kode: tubuh bersendi (panggul, badan, kepala, lengan atas/bawah, tangan, paha, betis,
    // sepatu) dari potongan mesh, dianimasikan prosedural. Dipakai tentara (pemain, Commander, survivor) dan zombie.
    // Ruang lokal tiap ruas: +y = atas, +z = depan, +x = kanan. Akar diputar sehingga +y lokal = atas dunia (-z) dan
    // +z lokal = arah hadap di tanah. Logika game (fisika 2D, AI, peluru) tidak berubah; hanya tampilannya.
    // ============================================================================================================
    public class BodySpec
    {
        public string key;
        public float height = 1.62f, bulk = 1f, belly = 0f, hunch = 0f;
        public Color skin, shirt, sleeve, pants, boots, hair, vest = Color.clear, helmet = Color.clear, band = Color.clear, beard = Color.clear, gear;
        public bool zombie, bareArms, longHair, police, torn, noLegs, glasses, mutant;
        public int seed;
        public float blood; // noda darah 0..1
    }

    public static class Body3DKit
    {
        public static bool On => View.On; // selalu 3D saat bermain (menu & cutscene tetap gambar lama)

        static Color C(int r, int g, int b, float m = 0.9f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        internal static void ResetStatics() { cache.Clear(); }

        // ---- tokoh
        public static BodySpec Soldier(string look)
        {
            var s = new BodySpec { key = look, skin = C(196, 142, 104), boots = C(34, 30, 26, 0.7f), gear = C(52, 54, 44) };
            switch (look)
            {
                case "hero":
                    s.shirt = C(64, 66, 58); s.sleeve = C(78, 80, 66); s.pants = C(58, 60, 52); s.vest = C(40, 42, 36); s.hair = C(40, 28, 22); s.beard = C(46, 32, 24); break;
                case "surv_4": // COMMANDER GAZZ: bandana merah, lengan telanjang berotot, rompi amunisi
                    s.shirt = C(86, 96, 58); s.sleeve = s.skin; s.bareArms = true; s.pants = C(82, 90, 60); s.vest = C(70, 62, 42); s.hair = C(30, 22, 18); s.band = C(170, 30, 26); s.beard = C(40, 30, 24); s.bulk = 1.12f; s.longHair = true; break;
                case "surv_0": s.shirt = C(74, 92, 60); s.sleeve = C(80, 98, 64); s.pants = C(66, 82, 54); s.helmet = C(70, 86, 56); s.hair = C(30, 24, 20); s.skin = C(176, 124, 90); break;
                case "surv_1": s.shirt = C(150, 128, 92); s.sleeve = C(160, 138, 100); s.pants = C(128, 110, 80); s.vest = C(110, 96, 70); s.hair = C(36, 26, 20); s.band = C(60, 60, 54); break;
                case "surv_2": s.shirt = C(70, 88, 58); s.sleeve = C(78, 96, 62); s.pants = C(62, 78, 52); s.vest = C(56, 66, 44); s.helmet = C(66, 80, 52); s.hair = C(30, 24, 20); s.skin = C(150, 104, 76); break;
                case "surv_3": s.shirt = C(146, 126, 92); s.sleeve = C(156, 134, 98); s.pants = C(120, 104, 76); s.hair = C(26, 20, 16); s.glasses = true; s.beard = C(40, 30, 24); break;
                default: s.shirt = C(220, 220, 214); s.sleeve = s.shirt; s.pants = C(30, 30, 34); s.hair = C(34, 26, 20); break; // eksekutif (cutscene)
            }
            return s;
        }

        static readonly Color[] Shirts = { C(150, 146, 132), C(70, 96, 138), C(132, 52, 46), C(96, 110, 80), C(176, 170, 150), C(60, 60, 66), C(150, 110, 60), C(90, 70, 110), C(40, 70, 90) };
        static readonly Color[] Pants = { C(56, 74, 108), C(44, 54, 80), C(110, 96, 72), C(40, 40, 44), C(84, 78, 66), C(70, 80, 60) };
        static readonly Color[] Skins = { C(128, 142, 112), C(150, 152, 126), C(118, 128, 110), C(140, 128, 116), C(112, 120, 96), C(160, 150, 132) };

        public static BodySpec Zombie(string id, int v)
        {
            var r = new System.Random(v * 7919 + id.Length * 131);
            Color P(Color[] a) => a[r.Next(a.Length)];
            var s = new BodySpec { key = "z_" + id + "_" + v, zombie = true, seed = v, torn = true, skin = P(Skins), shirt = P(Shirts), pants = P(Pants), boots = C(40, 34, 30, 0.8f), hair = r.NextDouble() < 0.3 ? C(120, 110, 96) : C(40, 32, 26), blood = 0.4f + (float)r.NextDouble() * 0.6f, gear = C(60, 50, 40) };
            s.sleeve = r.NextDouble() < 0.35 ? s.skin : Mul(s.shirt, 0.92f); s.bareArms = s.sleeve == s.skin; s.longHair = r.NextDouble() < 0.3;
            switch (id)
            {
                case "runner": s.height = 1.6f; s.bulk = 0.88f; break;
                case "tank": s.height = 2.3f; s.bulk = 1.75f; s.hunch = 0.35f; s.shirt = C(70, 66, 60); s.sleeve = s.skin; s.bareArms = true; s.skin = C(118, 120, 104); s.pants = C(60, 58, 54); break;
                case "bloater": s.height = 1.62f; s.bulk = 1.25f; s.belly = 1f; s.skin = C(150, 160, 110); s.shirt = C(170, 166, 140); s.sleeve = s.skin; s.bareArms = true; break;
                case "crawler": s.height = 1.5f; s.bulk = 0.85f; s.noLegs = r.NextDouble() < 0.6; break;
                default: s.height = 1.7f; s.hunch = 0.12f; break;
            }
            return s;
        }

        // Boss mutan: dibangun seukuran manusia kekar lalu diperbesar (Boss3D); kulit ungu kelabu, inti infeksi hijau menyala,
        // mata oranye, duri tulang di punggung, cakar panjang, bisul asam bercahaya
        public static BodySpec Mutant() => new BodySpec
        {
            key = "boss_mutant", zombie = true, mutant = true, torn = true, bareArms = true, height = 1.75f, bulk = 1.65f, hunch = 0.4f, seed = 99, blood = 1f,
            skin = C(118, 104, 124), shirt = C(84, 70, 88), sleeve = C(118, 104, 124), pants = C(46, 40, 44), boots = C(70, 58, 66), hair = C(60, 50, 62), gear = C(60, 50, 40)
        };
        static readonly Color Core = new Color(0.62f, 1f, 0.28f, 1f), EyeGlow = new Color(1f, 0.5f, 0.12f, 1f), Bone = new Color(0.86f, 0.82f, 0.7f, 0.5f);
        static void Glow(MB b, Vector3 c, float r, Color col) { int f = b.v.Count; b.Ball(c, Vector3.one * r, col, 8); CarModel.Tag(b, f, 3f); }
        static void Spike(MB b, Vector3 a, Vector3 e, float r) => CarModel.Cyl(b, a, e, r, r * 0.08f, Bone, 7);

        // warga sipil korban (mayat hiasan di jalan tol): kulit manusia, baju sehari-hari berlumur darah
        static readonly Color[] HumanSkin = { C(214, 168, 130), C(190, 140, 104), C(156, 108, 78), C(120, 82, 60), C(226, 186, 150) };
        public static BodySpec Civilian(int v)
        {
            var s = Zombie("walker", v + 40);
            var r = new System.Random(v * 613 + 5);
            s.key = "civ_" + v; s.zombie = false; s.torn = true; s.hunch = 0f; s.height = 1.55f + 0.2f * (float)r.NextDouble();
            s.skin = HumanSkin[r.Next(HumanSkin.Length)]; s.bareArms = r.NextDouble() < 0.3; s.sleeve = s.bareArms ? s.skin : Mul(s.shirt, 0.92f);
            s.shirt = Mix(s.shirt, C(120, 20, 18), 0.25f); // darah merembes di baju
            return s;
        }

        static Color Mul(Color c, float k) { c.r *= k; c.g *= k; c.b *= k; return c; }
        static Color Mix(Color a, Color b, float k) { var c = Color.Lerp(a, b, k); c.a = a.a; return c; }

        // ---- ukuran ruas (proporsi dari tinggi)
        public struct Dim { public float H, hip, thigh, shin, torso, neck, head, upper, fore, sw, hw, bulk; }
        public static Dim DimOf(BodySpec s)
        {
            float H = s.height;
            return new Dim { H = H, thigh = 0.245f * H, shin = 0.235f * H, hip = 0.52f * H, torso = 0.285f * H, neck = 0.035f * H, head = 0.125f * H, upper = 0.175f * H, fore = 0.16f * H, sw = 0.12f * H * s.bulk, hw = 0.055f * H * Mathf.Lerp(1f, s.bulk, 0.6f), bulk = s.bulk };
        }

        static Mesh Get(string key, System.Action<MB> make)
        {
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); make(b); CarModel.Weld(b);
            me = StreetModel.Build(b, key);
            var bd = me.bounds; bd.Expand(0.3f); me.bounds = bd;
            return cache[key] = me;
        }

        static void Box(MB b, Vector3 c, Vector3 s, Color col, float taper = 1f) => CarModel.Box(b, c, s, col, 0f, taper);
        static void Tube(MB b, Vector3 a, Vector3 e, float ra, float rb, Color c, int seg = 8) => CarModel.Cyl(b, a, e, ra, rb, c, seg);

        // panggul (pinggang + ikat pinggang); asal = sendi panggul
        public static Mesh Pelvis(BodySpec s) => Get(s.key + "_pelvis", b =>
        {
            var d = DimOf(s); float w = d.hw * 2f + 0.07f * d.bulk;
            Box(b, new Vector3(0, -0.01f, 0), new Vector3(w, 0.13f * d.H * 0.6f, 0.16f * d.bulk), s.pants);
            if (!s.zombie) { Box(b, new Vector3(0, 0.035f, 0), new Vector3(w + 0.01f, 0.035f, 0.17f * d.bulk), Mul(s.boots, 1.2f)); Box(b, new Vector3(0, 0.035f, 0.088f * d.bulk), new Vector3(0.05f, 0.03f, 0.01f), C(150, 140, 110, 0.3f)); }
        });

        // badan: dada & perut, rompi taktis + kantong, sobekan & darah untuk zombie. asal = pinggang, ke atas sepanjang torso
        public static Mesh Torso(BodySpec s) => Get(s.key + "_torso", b =>
        {
            var d = DimOf(s); float T = d.torso, w = d.sw * 2f - 0.02f, dp = 0.19f * d.bulk;
            Box(b, new Vector3(0, T * 0.28f, 0), new Vector3(w * 0.82f, T * 0.56f, dp * 0.95f), s.shirt, 1f);          // perut
            Box(b, new Vector3(0, T * 0.72f, 0), new Vector3(w, T * 0.5f, dp), s.shirt);                               // dada
            b.Ball(new Vector3(0, T * 0.94f, 0), new Vector3(w * 0.5f, 0.05f, dp * 0.5f), s.shirt, 10);              // bahu membulat
            if (s.belly > 0f) b.Ball(new Vector3(0, T * 0.35f, 0.05f), new Vector3(w * 0.62f, T * 0.42f, dp * 0.95f), s.skin, 12); // perut buncit
            if (s.vest.a > 0f)
            {
                Box(b, new Vector3(0, T * 0.6f, 0), new Vector3(w * 0.92f, T * 0.66f, dp + 0.04f), s.vest);
                for (int i = -1; i <= 1; i++) Box(b, new Vector3(i * w * 0.27f, T * 0.42f, dp * 0.5f + 0.035f), new Vector3(w * 0.22f, T * 0.2f, 0.05f), Mul(s.vest, 0.82f)); // kantong magasin
                Box(b, new Vector3(-w * 0.28f, T * 0.78f, dp * 0.5f + 0.03f), new Vector3(w * 0.18f, T * 0.12f, 0.04f), Mul(s.vest, 0.75f)); // radio
                Box(b, new Vector3(0, T * 0.65f, -dp * 0.5f - 0.04f), new Vector3(w * 0.7f, T * 0.55f, 0.08f), Mul(s.gear, 0.9f)); // ransel kecil
            }
            if (s.zombie)
            {
                var r = new System.Random(s.seed * 31 + 7);
                for (int i = 0; i < 4; i++)
                {   // robekan (kulit terlihat) & noda darah
                    float x = ((float)r.NextDouble() - 0.5f) * w * 0.7f, y = T * (0.2f + 0.65f * (float)r.NextDouble());
                    var col = i % 2 == 0 ? Mul(s.skin, 0.85f) : C(96, 14, 12, 0.6f);
                    if (r.NextDouble() < s.blood || i % 2 == 0) Box(b, new Vector3(x, y, dp * 0.5f + 0.004f), new Vector3(0.05f + 0.08f * (float)r.NextDouble(), 0.04f + 0.08f * (float)r.NextDouble(), 0.01f), col);
                }
                Box(b, new Vector3(0, T * 0.86f, dp * 0.5f + 0.004f), new Vector3(w * 0.5f, 0.07f, 0.01f), C(110, 16, 14, 0.6f)); // darah menetes dari mulut ke dada
                if (s.mutant)
                {   // otot dada & perut terbuka, inti infeksi, rusuk, duri punggung, bisul asam
                    Box(b, new Vector3(0, T * 0.62f, dp * 0.42f), new Vector3(w * 0.9f, T * 0.5f, dp * 0.3f), Mul(s.skin, 0.95f));
                    for (int i = 0; i < 4; i++) Box(b, new Vector3(0, T * (0.18f + i * 0.09f), dp * 0.48f), new Vector3(w * 0.5f, T * 0.04f, 0.02f), Mul(s.skin, 0.7f)); // otot perut
                    Glow(b, new Vector3(-w * 0.08f, T * 0.66f, dp * 0.55f), T * 0.13f, Core);
                    for (int i = 0; i < 4; i++) Box(b, new Vector3(-w * 0.08f + Mathf.Cos(i * 1.57f) * T * 0.18f, T * 0.66f + Mathf.Sin(i * 1.57f) * T * 0.18f, dp * 0.56f), new Vector3(0.025f, 0.025f, 0.02f), C(80, 140, 40, 0.5f)); // urat
                    for (int sd = -1; sd <= 1; sd += 2) for (int i = 0; i < 4; i++) Box(b, new Vector3(sd * w * 0.46f, T * (0.42f + i * 0.1f), dp * 0.1f), new Vector3(0.03f, 0.025f, dp * 0.75f), Bone); // rusuk
                    for (int i = 0; i < 6; i++) { float y = T * (0.25f + i * 0.14f), sz = 0.05f + 0.03f * Mathf.Sin(i * 1.3f + 1f); Spike(b, new Vector3(0, y, -dp * 0.45f), new Vector3(0, y + sz * 1.5f, -dp * 0.45f - sz * 3.5f), sz); }
                    for (int sd = -1; sd <= 1; sd += 2) { Spike(b, new Vector3(sd * w * 0.38f, T * 0.92f, -dp * 0.2f), new Vector3(sd * w * 0.62f, T * 1.25f, -dp * 0.5f), 0.06f); Spike(b, new Vector3(sd * w * 0.25f, T * 0.85f, -dp * 0.4f), new Vector3(sd * w * 0.35f, T * 1.1f, -dp * 0.9f), 0.05f); }
                    var rr = new System.Random(5);
                    for (int i = 0; i < 9; i++) Glow(b, new Vector3(((float)rr.NextDouble() - 0.5f) * w, T * (0.3f + 0.65f * (float)rr.NextDouble()), (rr.NextDouble() < 0.5 ? -1f : 1f) * dp * 0.5f), 0.025f + 0.03f * (float)rr.NextDouble(), new Color(0.75f, 1f, 0.3f, 0.8f));
                }
                if (s.belly > 0f) for (int i = 0; i < 5; i++) b.Ball(new Vector3(((float)r.NextDouble() - 0.5f) * w * 0.8f, T * (0.2f + 0.4f * (float)r.NextDouble()), dp * 0.85f), Vector3.one * (0.03f + 0.03f * (float)r.NextDouble()), C(168, 176, 92, 0.5f), 6); // bisul
            }
        });

        // kepala: tengkorak, wajah, rambut / helm / bandana. asal = pangkal leher
        public static Mesh Head(BodySpec s) => Get(s.key + "_head", b =>
        {
            var d = DimOf(s); float n = d.neck, R = d.head * 0.5f, cy = n + R;
            Tube(b, Vector3.zero, new Vector3(0, n + 0.02f, 0.01f), 0.05f * d.bulk, 0.045f * d.bulk, s.skin);
            b.Ball(new Vector3(0, cy, 0.01f), new Vector3(R * 0.86f, R, R * 0.95f), s.skin, 14);
            Box(b, new Vector3(0, cy - R * 0.55f, R * 0.35f), new Vector3(R * 1.2f, R * 0.5f, R * 0.9f), s.skin);       // rahang
            Box(b, new Vector3(0, cy - R * 0.05f, R * 0.9f), new Vector3(R * 0.22f, R * 0.4f, R * 0.25f), Mul(s.skin, 0.92f)); // hidung
            var eye = s.zombie ? C(220, 214, 160, 0.2f) : C(30, 24, 22, 0.4f);
            for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.84f), new Vector3(R * 0.26f, R * 0.13f, R * 0.08f), eye);
            for (int i = -1; i <= 1; i += 2) Box(b, new Vector3(i * R * 0.36f, cy + R * 0.3f, R * 0.86f), new Vector3(R * 0.34f, R * 0.07f, R * 0.06f), Mul(s.hair, 0.9f)); // alis
            if (s.zombie)
            {
                Box(b, new Vector3(0, cy - R * 0.55f, R * 0.82f), new Vector3(R * 0.6f, R * 0.22f, R * 0.08f), C(50, 10, 10, 0.5f)); // mulut menganga
                Box(b, new Vector3(0, cy - R * 0.48f, R * 0.85f), new Vector3(R * 0.5f, R * 0.06f, R * 0.05f), C(200, 190, 150, 0.4f)); // gigi
                Box(b, new Vector3(R * 0.5f, cy + R * 0.5f, R * 0.5f), new Vector3(R * 0.4f, R * 0.4f, R * 0.4f), C(110, 18, 16, 0.6f)); // luka kepala
            }
            if (s.mutant)
            {   // rahang lebar bergigi, mata menyala, tanduk/jambul tulang
                Box(b, new Vector3(0, cy - R * 0.7f, R * 0.45f), new Vector3(R * 1.6f, R * 0.5f, R * 1.1f), Mul(s.skin, 0.85f));
                Box(b, new Vector3(0, cy - R * 0.62f, R * 1.0f), new Vector3(R * 1.2f, R * 0.32f, R * 0.06f), C(40, 8, 10, 0.5f));
                for (int i = -3; i <= 3; i++) { Spike(b, new Vector3(i * R * 0.17f, cy - R * 0.48f, R * 1.0f), new Vector3(i * R * 0.17f, cy - R * 0.72f, R * 1.05f), R * 0.07f); Spike(b, new Vector3(i * R * 0.17f, cy - R * 0.8f, R * 1.0f), new Vector3(i * R * 0.17f, cy - R * 0.6f, R * 1.05f), R * 0.06f); }
                for (int i = -1; i <= 1; i += 2) { Glow(b, new Vector3(i * R * 0.36f, cy + R * 0.12f, R * 0.88f), R * 0.13f, EyeGlow); Spike(b, new Vector3(i * R * 0.5f, cy + R * 0.7f, -R * 0.1f), new Vector3(i * R * 1.1f, cy + R * 1.6f, -R * 0.6f), R * 0.2f); }
                for (int i = 0; i < 4; i++) Spike(b, new Vector3(0, cy + R * (0.9f - i * 0.25f), -R * (0.3f + i * 0.2f)), new Vector3(0, cy + R * (1.3f - i * 0.2f), -R * (0.9f + i * 0.3f)), R * 0.12f);
            }
            if (s.beard.a > 0f) Box(b, new Vector3(0, cy - R * 0.62f, R * 0.5f), new Vector3(R * 1.25f, R * 0.5f, R * 0.85f), s.beard);
            if (s.glasses) { Box(b, new Vector3(0, cy + R * 0.14f, R * 0.95f), new Vector3(R * 1.2f, R * 0.22f, R * 0.06f), C(20, 20, 22, 0.1f)); }
            if (s.mutant) { }
            else if (s.helmet.a > 0f)
            {
                b.Ball(new Vector3(0, cy + R * 0.25f, 0), new Vector3(R * 1.05f, R * 0.85f, R * 1.12f), s.helmet, 14);
                Box(b, new Vector3(0, cy + R * 0.15f, R * 0.4f), new Vector3(R * 2.05f, R * 0.12f, R * 1.4f), Mul(s.helmet, 0.85f));
            }
            else
            {
                b.Ball(new Vector3(0, cy + R * 0.32f, -R * 0.08f), new Vector3(R * 0.92f, R * 0.74f, R * 0.98f), s.hair, 12); // rambut
                if (s.longHair) Box(b, new Vector3(0, cy - R * 0.2f, -R * 0.7f), new Vector3(R * 1.5f, R * 1.3f, R * 0.4f), s.hair);
                if (s.band.a > 0f)
                {
                    Tube(b, new Vector3(0, cy + R * 0.42f, 0), new Vector3(0, cy + R * 0.62f, 0), R * 0.98f, R * 0.95f, s.band, 14);
                    Box(b, new Vector3(R * 0.1f, cy + R * 0.3f, -R * 1.15f), new Vector3(R * 0.25f, R * 0.7f, R * 0.08f), s.band); // ujung ikatan
                }
            }
        });

        // lengan atas / bawah / tangan: ruas mengarah ke -y dari sendinya
        public static Mesh Upper(BodySpec s) => Get(s.key + "_upper", b =>
        {
            var d = DimOf(s); float r = 0.048f * d.bulk;
            Tube(b, Vector3.zero, new Vector3(0, -d.upper, 0), r * 1.05f, r * 0.86f, s.sleeve);
            b.Ball(Vector3.zero, Vector3.one * r * 1.15f, s.sleeve, 8);
            if (s.mutant) { b.Ball(new Vector3(0, -d.upper * 0.4f, 0.01f), new Vector3(r * 1.5f, d.upper * 0.4f, r * 1.4f), s.skin, 10); Glow(b, new Vector3(r * 1.1f, -d.upper * 0.3f, 0), r * 0.4f, new Color(0.75f, 1f, 0.3f, 0.8f)); Spike(b, new Vector3(0, -0.02f, -r), new Vector3(0, 0.1f, -r * 3.5f), r * 0.6f); }
            if (s.bareArms && !s.zombie && s.vest.a > 0f) Tube(b, Vector3.zero, new Vector3(0, -0.04f, 0), r * 1.25f, r * 1.2f, s.vest); // tali rompi
        });
        public static Mesh Fore(BodySpec s) => Get(s.key + "_fore", b =>
        {
            var d = DimOf(s); float r = 0.04f * d.bulk;
            var arm = s.zombie && s.bareArms ? s.skin : s.sleeve;
            Tube(b, Vector3.zero, new Vector3(0, -d.fore, 0), r * 1.05f, r * 0.78f, arm);
            b.Ball(Vector3.zero, Vector3.one * r * 1.08f, arm, 8);
            if (!s.bareArms) Tube(b, new Vector3(0, -d.fore * 0.75f, 0), new Vector3(0, -d.fore, 0), r * 0.82f, r * 0.75f, s.skin); // pergelangan
            if (s.zombie) Box(b, new Vector3(0, -d.fore * 0.6f, r * 0.7f), new Vector3(r * 1.2f, d.fore * 0.25f, 0.01f), C(100, 16, 14, 0.6f));
        });
        public static Mesh Hand(BodySpec s) => Get(s.key + "_hand", b =>
        {
            var d = DimOf(s); float k = d.H / 1.62f * d.bulk;
            var c = s.zombie || s.bareArms ? s.skin : C(40, 38, 34, 0.7f); // tentara bersarung tangan
            Box(b, new Vector3(0, -0.04f * k, 0.01f), new Vector3(0.06f * k, 0.08f * k, 0.035f * k), c);
            Box(b, new Vector3(0, -0.085f * k, 0.02f), new Vector3(0.055f * k, 0.04f * k, 0.03f * k), Mul(c, 0.92f));  // jari
            if (s.mutant) for (int i = -1; i <= 1; i++) Spike(b, new Vector3(i * 0.02f * k, -0.08f * k, 0.03f), new Vector3(i * 0.03f * k, -0.22f * k, 0.09f), 0.014f * k); // cakar panjang
            else if (s.zombie) for (int i = -1; i <= 1; i++) Box(b, new Vector3(i * 0.016f * k, -0.115f * k, 0.02f), new Vector3(0.012f * k, 0.035f * k, 0.012f * k), Mul(s.skin, 0.8f)); // jari cakar
        });

        // paha / betis / sepatu
        public static Mesh Thigh(BodySpec s) => Get(s.key + "_thigh", b =>
        {
            var d = DimOf(s); float r = 0.062f * Mathf.Lerp(1f, d.bulk, 0.8f);
            Tube(b, Vector3.zero, new Vector3(0, -d.thigh, 0), r, r * 0.8f, s.pants);
            b.Ball(Vector3.zero, Vector3.one * r, s.pants, 8);
            if (!s.zombie) Box(b, new Vector3(r * 0.9f, -d.thigh * 0.45f, 0.01f), new Vector3(0.03f, 0.1f, 0.08f), Mul(s.pants, 0.85f)); // kantong kargo
            if (s.torn) Box(b, new Vector3(0, -d.thigh * 0.7f, r * 0.8f), new Vector3(r * 1.1f, 0.05f, 0.012f), Mul(s.skin, 0.85f));
        });
        public static Mesh Shin(BodySpec s) => Get(s.key + "_shin", b =>
        {
            var d = DimOf(s); float r = 0.05f * Mathf.Lerp(1f, d.bulk, 0.8f);
            Tube(b, Vector3.zero, new Vector3(0, -d.shin, 0), r, r * 0.8f, s.pants);
            b.Ball(Vector3.zero, Vector3.one * r * 1.02f, s.pants, 8);
            if (!s.zombie) Box(b, new Vector3(0, -0.02f, r * 0.85f), new Vector3(r * 1.6f, 0.07f, 0.03f), Mul(s.pants, 0.8f)); // pelindung lutut
        });
        public static Mesh Foot(BodySpec s) => Get(s.key + "_foot", b =>
        {
            var d = DimOf(s); float k = d.H / 1.62f * Mathf.Lerp(1f, d.bulk, 0.5f);
            Box(b, new Vector3(0, -0.03f * k, 0.035f * k), new Vector3(0.09f * k, 0.07f * k, 0.2f * k), s.boots);
            Box(b, new Vector3(0, -0.06f * k, 0.04f * k), new Vector3(0.095f * k, 0.018f * k, 0.21f * k), Mul(s.boots, 0.6f)); // sol
        });
    }

    // ------------------------------------------------------------------------------------------------------------
    // Rangka hidup: membangun hirarki transform & mesh, lalu dianimasikan oleh tentara (SoldierRig) atau zombie (Enemy).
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
        public static void Make(Body3D body, Transform parent)
        {
            var me = body.Bake();
            var go = new GameObject("Corpse3D"); go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(body.root.position, body.root.rotation);
            go.AddComponent<MeshFilter>().sharedMesh = me;
            go.AddComponent<OwnMesh>().mesh = me;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = CarModel.Mat; r.sortingOrder = Order.Corpse; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
