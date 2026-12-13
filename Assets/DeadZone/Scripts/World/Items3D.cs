using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Model 3D barang di tanah (dari kode, bahan DZCar): medkit, tas medis besar, rompi armor, kotak peluru, peti amunisi
    // per senjata, granat & peti granat, kartu akses merah/biru, tumpukan uang, tong minyak (utuh / penyok), ventilasi.
    // Ruang lokal: y = atas, z = depan, alas di y = 0 (sama dengan Gun3D).
    public static class Item3D
    {
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        internal static void ResetStatics() { cache.Clear(); }
        public static readonly bool Pickups3D = false; // pickup (senjata, medkit, armor, peluru, ...) memakai gambar lama
        static Color C(int r, int g, int b, float m = 0.9f) => new Color(r / 255f, g / 255f, b / 255f, m);

        static Mesh Get(string key, System.Action<MB> make)
        {
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); make(b); CarModel.Weld(b);
            me = StreetModel.Build(b, "Item3D_" + key);
            var bd = me.bounds; bd.Expand(0.2f); me.bounds = bd;
            return cache[key] = me;
        }
        static void Box(MB b, float x, float y, float z, float w, float h, float d, Color c, float mat = 0f) => CarModel.Box(b, new Vector3(x, y, z), new Vector3(w, h, d), c, mat);
        static void Tube(MB b, Vector3 a, Vector3 e, float r, Color c, int seg = 10, float mat = 0f) => CarModel.Cyl(b, a, e, r, r, c, seg, null, mat);
        static void Label(MB b, string s, Vector3 c, float px, Color col) => CarModel.Text(b, s, c, Vector3.left, Vector3.up, px, col, 3f); // dibaca dari depan (+z)

        public static Mesh For(PickupKind k, WeaponId w, int amount)
        {
            switch (k)
            {
                case PickupKind.Health: return Medkit(false);
                case PickupKind.BigHealth: return Medkit(true);
                case PickupKind.Armor: return Vest(false);
                case PickupKind.ArmorMax: return Vest(true);
                case PickupKind.Ammo: return AmmoBox();
                case PickupKind.Supply: return Supply(w);
                case PickupKind.Grenade: return amount >= 10 ? GrenadeCrate() : Grenade();
                case PickupKind.Credit: return Cash();
                case PickupKind.RedKey: return Keycard(true);
                case PickupKind.BlueKey: return Keycard(false);
            }
            return AmmoBox();
        }

        // kotak P3K putih / tas medis merah besar, salib merah di semua sisi, pegangan
        static Mesh Medkit(bool big) => Get(big ? "medbig" : "med", b =>
        {
            float w = big ? 0.62f : 0.46f, h = big ? 0.34f : 0.28f, d = big ? 0.36f : 0.2f;
            Color body = big ? C(176, 30, 28, 0.6f) : C(232, 230, 222, 0.6f), cross = big ? C(240, 240, 236, 1f) : C(210, 24, 22, 1f), trim = big ? C(40, 30, 28, 0.6f) : C(150, 150, 146, 0.4f);
            Box(b, 0, h * 0.5f, 0, w, h, d, body);
            Box(b, 0, h * 0.5f, 0, w + 0.012f, 0.03f, d + 0.012f, trim);                        // garis sambungan tutup
            foreach (int s in new[] { 1, -1 })
            {
                Box(b, 0, h * 0.52f, s * (d * 0.5f + 0.004f), h * 0.62f, h * 0.2f, 0.008f, cross, 3f);
                Box(b, 0, h * 0.52f, s * (d * 0.5f + 0.004f), h * 0.2f, h * 0.62f, 0.008f, cross, 3f);
            }
            Box(b, 0, h + 0.004f, 0, h * 0.5f, 0.008f, h * 0.16f, cross, 3f); Box(b, 0, h + 0.004f, 0, h * 0.16f, 0.008f, h * 0.5f, cross, 3f);
            Tube(b, new Vector3(-w * 0.22f, h, 0), new Vector3(-w * 0.22f, h + 0.06f, 0), 0.012f, trim, 6); Tube(b, new Vector3(w * 0.22f, h, 0), new Vector3(w * 0.22f, h + 0.06f, 0), 0.012f, trim, 6);
            Tube(b, new Vector3(-w * 0.22f, h + 0.06f, 0), new Vector3(w * 0.22f, h + 0.06f, 0), 0.016f, trim, 6);
            if (!big) { Box(b, -w * 0.5f - 0.01f, h * 0.5f, 0, 0.02f, h * 0.3f, 0.06f, C(180, 180, 176, 0.3f)); Box(b, w * 0.5f + 0.01f, h * 0.5f, 0, 0.02f, h * 0.3f, 0.06f, C(180, 180, 176, 0.3f)); } // gesper
            else for (int s = -1; s <= 1; s += 2) Box(b, s * (w * 0.5f + 0.02f), h * 0.45f, 0, 0.05f, h * 0.6f, d * 0.7f, C(150, 26, 24, 0.6f)); // kantong samping
        });

        // rompi anti peluru berdiri: panel depan & belakang, pelat, tali bahu, kantong; versi maksimal berwarna gelap + helm
        static Mesh Vest(bool max) => Get(max ? "vestmax" : "vest", b =>
        {
            Color v = max ? C(38, 46, 58) : C(84, 96, 62), dk = Color.Lerp(v, Color.black, 0.3f), strap = C(30, 30, 28, 0.7f); dk.a = v.a;
            float h = 0.62f, w = 0.5f;
            Box(b, 0, h * 0.5f + 0.02f, 0.07f, w, h, 0.07f, v);            // panel depan
            Box(b, 0, h * 0.5f + 0.02f, -0.07f, w, h, 0.07f, dk);          // panel belakang
            Box(b, 0, h * 0.55f + 0.02f, 0.11f, w * 0.7f, h * 0.55f, 0.025f, Color.Lerp(v, Color.white, 0.08f)); // pelat
            for (int s = -1; s <= 1; s += 2) { Box(b, s * w * 0.3f, h + 0.06f, 0, 0.1f, 0.06f, 0.2f, strap); Box(b, s * (w * 0.5f + 0.005f), h * 0.4f, 0, 0.02f, h * 0.45f, 0.16f, strap); }
            for (int i = -1; i <= 1; i++) Box(b, i * 0.15f, 0.16f, 0.13f, 0.12f, 0.16f, 0.05f, dk); // kantong magasin
            Box(b, 0, h * 0.86f, 0.125f, 0.2f, 0.06f, 0.012f, max ? C(80, 150, 255, 1f) : C(220, 210, 160, 0.8f), max ? 3f : 0f); // label
            if (max) { b.Ball(new Vector3(0.36f, 0.12f, 0.1f), new Vector3(0.16f, 0.12f, 0.17f), C(44, 52, 62), 10); Box(b, 0.36f, 0.03f, 0.1f, 0.34f, 0.03f, 0.36f, C(30, 34, 40)); } // helm di sampingnya
        });

        // kotak peluru logam hijau zaitun dengan stensil & selongsong di atas
        static Mesh AmmoBox() => Get("ammo", b =>
        {
            Color g = C(78, 88, 50, 0.4f), brass = C(212, 164, 70, 0.15f);
            Box(b, 0, 0.13f, 0, 0.44f, 0.26f, 0.22f, g);
            Box(b, 0, 0.27f, 0, 0.46f, 0.04f, 0.24f, Color.Lerp(g, Color.black, 0.2f));
            Box(b, 0, 0.3f, 0, 0.16f, 0.02f, 0.04f, C(40, 40, 38, 0.3f)); // pegangan
            Label(b, "AMMO", new Vector3(0, 0.15f, 0.113f), 0.016f, C(230, 210, 90, 1f));
            for (int i = 0; i < 5; i++) { float x = -0.14f + i * 0.07f; Tube(b, new Vector3(x, 0.29f, 0.06f), new Vector3(x, 0.37f, 0.06f), 0.012f, brass, 6); b.Ball(new Vector3(x, 0.375f, 0.06f), Vector3.one * 0.012f, C(180, 110, 60, 0.2f), 5); }
        });

        // peti amunisi besar per senjata: shotgun (selongsong merah), sniper (peluru panjang), M60 (sabuk peluru), lainnya
        static Mesh Supply(WeaponId w) => Get("sup" + (int)w, b =>
        {
            bool m60 = w == WeaponId.M60, shot = w == WeaponId.Shotgun, snip = w == WeaponId.Sniper;
            Color g = m60 ? C(62, 70, 44, 0.4f) : C(116, 92, 58), dk = Color.Lerp(g, Color.black, 0.3f); dk.a = g.a;
            float W = m60 ? 0.7f : 0.66f, H = 0.36f, D = 0.42f;
            Box(b, 0, H * 0.5f, 0, W, H, D, g);
            for (int s = -1; s <= 1; s += 2) Box(b, s * W * 0.3f, H * 0.5f, 0, 0.05f, H + 0.01f, D + 0.01f, dk);
            Box(b, 0, H + 0.015f, 0, W + 0.02f, 0.03f, D + 0.02f, dk);
            Label(b, m60 ? "M60" : shot ? "SHOTGUN" : snip ? "SNIPER" : "AMMO", new Vector3(0, H * 0.55f, D * 0.5f + 0.006f), m60 ? 0.026f : 0.014f, C(235, 215, 90, 1f));
            var brass = C(214, 166, 72, 0.15f);
            if (m60)
            {   // sabuk peluru menjuntai dari atas peti
                for (int i = 0; i < 14; i++) { float x = -W * 0.42f + i * 0.055f, y = H + 0.04f + (i > 9 ? -(i - 9) * 0.05f : 0f); Tube(b, new Vector3(x, y, -0.06f), new Vector3(x, y, 0.06f), 0.012f, brass, 6); Box(b, x, y, 0, 0.012f, 0.02f, 0.13f, C(40, 40, 40, 0.3f)); }
            }
            else
                for (int i = 0; i < (shot ? 6 : 5); i++)
                {
                    float x = -W * 0.32f + i * (W * 0.64f / ((shot ? 6 : 5) - 1));
                    if (shot) { Tube(b, new Vector3(x, H + 0.03f, -0.08f), new Vector3(x, H + 0.03f, 0.06f), 0.026f, C(170, 30, 26), 8); Tube(b, new Vector3(x, H + 0.03f, 0.06f), new Vector3(x, H + 0.03f, 0.09f), 0.027f, brass, 8); }
                    else { float L = snip ? 0.2f : 0.12f; Tube(b, new Vector3(x, H + 0.02f, -L * 0.5f), new Vector3(x, H + 0.02f, L * 0.5f), snip ? 0.016f : 0.012f, brass, 6); b.Ball(new Vector3(x, H + 0.02f, L * 0.5f + 0.01f), Vector3.one * (snip ? 0.016f : 0.012f), C(170, 110, 70, 0.2f), 5); }
                }
        });

        // granat fragmentasi: badan bergerigi hijau, tuas & cincin pin
        public static Mesh Grenade() => Get("gren", b =>
        {
            Color g = C(66, 82, 48, 0.6f), metal = C(150, 150, 146, 0.25f);
            b.Ball(new Vector3(0, 0.1f, 0), new Vector3(0.075f, 0.09f, 0.075f), g, 12);
            for (int i = 0; i < 3; i++) Box(b, 0, 0.06f + i * 0.04f, 0, 0.155f, 0.008f, 0.155f, Color.Lerp(g, Color.black, 0.25f)); // alur
            Tube(b, new Vector3(0, 0.18f, 0), new Vector3(0, 0.22f, 0), 0.03f, metal, 8);
            Box(b, 0, 0.17f, 0.06f, 0.03f, 0.1f, 0.012f, metal);   // tuas
            Tube(b, new Vector3(-0.045f, 0.21f, 0), new Vector3(-0.045f, 0.21f, 0.002f), 0.026f, C(200, 190, 120, 0.2f), 10); // cincin
        });

        static Mesh GrenadeCrate() => Get("grencrate", b =>
        {
            Color w = C(110, 104, 66), dk = C(70, 66, 42);
            Box(b, 0, 0.12f, 0, 0.64f, 0.24f, 0.42f, w);
            Box(b, 0, 0.245f, 0, 0.66f, 0.02f, 0.44f, dk);
            Label(b, "GRANAT", new Vector3(0, 0.13f, 0.216f), 0.016f, C(235, 215, 90, 1f));
            // isi: beberapa granat di atas peti
            for (int i = 0; i < 6; i++)
            {
                var o = new Vector3(-0.2f + (i % 3) * 0.2f, 0.25f, i < 3 ? -0.09f : 0.09f);
                b.Ball(o + new Vector3(0, 0.08f, 0), new Vector3(0.07f, 0.085f, 0.07f), C(66, 82, 48, 0.6f), 10);
                Tube(b, o + new Vector3(0, 0.16f, 0), o + new Vector3(0, 0.19f, 0), 0.026f, C(150, 150, 146, 0.25f), 6);
            }
        });

        // kartu akses: pelat berwarna dengan chip emas & garis magnet, tali lanyard
        static Mesh Keycard(bool red) => Get(red ? "keyR" : "keyB", b =>
        {
            Color c = red ? C(220, 40, 36, 0.5f) : C(40, 90, 230, 0.5f);
            Box(b, 0, 0.17f, 0, 0.3f, 0.2f, 0.016f, c, 1f);
            Box(b, -0.07f, 0.19f, 0.009f, 0.06f, 0.05f, 0.004f, C(230, 190, 80, 0.15f));            // chip
            Box(b, 0, 0.11f, -0.009f, 0.3f, 0.035f, 0.004f, C(20, 20, 22, 0.5f));                     // garis magnet
            Box(b, 0.06f, 0.2f, 0.009f, 0.1f, 0.06f, 0.004f, C(245, 245, 240, 1f), 3f);               // foto / label menyala
            Box(b, 0, 0.29f, 0, 0.05f, 0.04f, 0.02f, C(170, 170, 170, 0.2f));                         // klip
            Tube(b, new Vector3(0, 0.31f, 0), new Vector3(-0.08f, 0.45f, 0), 0.008f, c, 5); Tube(b, new Vector3(0, 0.31f, 0), new Vector3(0.08f, 0.45f, 0), 0.008f, c, 5);
        });

        // tumpukan uang kertas diikat pita
        static Mesh Cash() => Get("cash", b =>
        {
            for (int i = 0; i < 3; i++)
            {
                var m0 = b.m; b.m = m0 * Matrix4x4.TRS(new Vector3(0, i * 0.06f, 0), Quaternion.Euler(0, i * 17f - 12f, 0), Vector3.one);
                Box(b, 0, 0.03f, 0, 0.3f, 0.055f, 0.14f, C(96, 150, 92));
                Box(b, 0, 0.03f, 0, 0.06f, 0.06f, 0.145f, C(226, 214, 160));
                b.m = m0;
            }
            Label(b, "$", new Vector3(-0.09f, 0.155f, 0.073f), 0.012f, C(240, 236, 200, 1f));
        });

        // tong minyak merah: badan silinder, dua rusuk, tutup dengan lubang, label bahaya; versi penyok miring & bocor
        public static Mesh Barrel(bool dented) => Get(dented ? "barrelD" : "barrel", b =>
        {
            Color red = C(170, 36, 26, 0.55f), rib = C(120, 26, 20, 0.5f), top = C(130, 30, 22, 0.5f);
            float R = 0.36f, H = 0.92f;
            Tube(b, Vector3.zero, new Vector3(0, H, 0), R, red, 18);
            foreach (float y in new[] { 0.03f, H * 0.34f, H * 0.66f, H - 0.03f }) Tube(b, new Vector3(0, y - 0.018f, 0), new Vector3(0, y + 0.018f, 0), R + 0.014f, rib, 18);
            Tube(b, new Vector3(0, H, 0), new Vector3(0, H + 0.01f, 0), R - 0.02f, top, 18);
            Tube(b, new Vector3(R * 0.5f, H, 0), new Vector3(R * 0.5f, H + 0.035f, 0), 0.04f, C(60, 60, 58, 0.3f), 8); // sumbat
            // label segi-wajik kuning "BAHAYA" di depan
            var m0 = b.m; b.m = m0 * Matrix4x4.TRS(new Vector3(0, H * 0.5f, R + 0.004f), Quaternion.Euler(0, 0, 45f), Vector3.one);
            Box(b, 0, 0, 0, 0.2f, 0.2f, 0.006f, C(240, 200, 40, 1f), 3f);
            b.m = m0;
            Box(b, 0, H * 0.5f, R + 0.009f, 0.05f, 0.1f, 0.004f, C(20, 20, 20, 1f));
            if (dented)
            {   // penyok & lubang peluru bocor
                b.Ball(new Vector3(-R * 0.75f, H * 0.42f, R * 0.55f), new Vector3(0.12f, 0.16f, 0.06f), Color.Lerp(red, Color.black, 0.45f), 8);
                for (int i = 0; i < 3; i++) Tube(b, new Vector3(0.1f * i - 0.1f, H * (0.6f + 0.1f * i), R + 0.002f), new Vector3(0.1f * i - 0.1f, H * (0.6f + 0.1f * i), R + 0.008f), 0.02f, C(20, 14, 10, 0.8f), 6);
                Box(b, -0.1f, H * 0.3f, R + 0.006f, 0.03f, H * 0.4f, 0.004f, C(40, 30, 16, 0.2f)); // minyak menetes
            }
        });

        // ventilasi lantai: bingkai logam dengan kisi-kisi, sedikit menonjol dari tanah
        public static Mesh Vent() => Get("vent", b =>
        {
            Color fr = C(70, 72, 74, 0.35f), sl = C(34, 36, 38, 0.4f);
            Box(b, 0, 0.005f, 0, 1.0f, 0.01f, 1.0f, C(8, 8, 10, 0.9f));
            foreach (int s in new[] { -1, 1 }) { Box(b, s * 0.48f, 0.04f, 0, 0.06f, 0.08f, 1.0f, fr); Box(b, 0, 0.04f, s * 0.48f, 1.0f, 0.08f, 0.06f, fr); }
            for (int i = 0; i < 7; i++) { var m0 = b.m; b.m = m0 * Matrix4x4.TRS(new Vector3(0, 0.05f, -0.39f + i * 0.13f), Quaternion.Euler(35f, 0, 0), Vector3.one); Box(b, 0, 0, 0, 0.9f, 0.012f, 0.09f, sl); b.m = m0; }
            for (int i = 0; i < 4; i++) { float a = i * 90f + 45f; var p = Quaternion.Euler(0, a, 0) * new Vector3(0.48f * 1.41f * 0.98f, 0, 0); Tube(b, new Vector3(p.x * 0.97f, 0.08f, p.z * 0.97f), new Vector3(p.x * 0.97f, 0.095f, p.z * 0.97f), 0.022f, C(120, 120, 118, 0.25f), 6); }
            b.Ball(new Vector3(-0.3f, 0.06f, 0.25f), new Vector3(0.18f, 0.02f, 0.1f), C(90, 10, 8, 0.6f), 8); // noda darah
        });

        // daun pintu baja (pintu tempat zombie keluar): engsel di x = 0, alas di y = 0, muka depan menghadap -z (kamera)
        public static Mesh DoorLeaf() => Get("door", b =>
        {
            const float W = 0.766f, H = 1.516f, T = 0.05f;
            Color steel = C(92, 100, 104, 0.35f), dk = C(62, 68, 72, 0.35f), rust = C(120, 64, 34, 0.8f);
            Box(b, W * 0.5f, H * 0.5f, 0, W, H, T, steel);
            for (int i = 0; i < 2; i++) Box(b, W * 0.5f, H * (0.3f + i * 0.42f), -T * 0.5f - 0.006f, W * 0.72f, H * 0.32f, 0.012f, dk); // panel timbul
            Box(b, W * 0.5f, H * 0.52f, -T * 0.5f - 0.004f, W * 0.84f, 0.03f, 0.008f, dk);
            Tube(b, new Vector3(W * 0.86f, H * 0.5f, -T * 0.5f), new Vector3(W * 0.86f, H * 0.5f, -T * 0.5f - 0.05f), 0.018f, C(190, 186, 170, 0.15f), 6);   // gagang
            Box(b, W * 0.8f, H * 0.5f, -T * 0.5f - 0.05f, 0.12f, 0.025f, 0.025f, C(190, 186, 170, 0.15f));
            for (int i = 0; i < 3; i++) Box(b, 0.015f, H * (0.15f + i * 0.35f), 0, 0.04f, 0.12f, T + 0.02f, C(60, 60, 60, 0.3f));                            // engsel
            Box(b, W * 0.35f, H * 0.08f, -T * 0.5f - 0.002f, W * 0.5f, H * 0.12f, 0.004f, rust);                                                                  // karat di bawah
            Box(b, W * 0.3f, H * 0.62f, -T * 0.5f - 0.014f, 0.09f, 0.11f, 0.003f, C(110, 12, 10, 0.6f));                                                         // bekas tangan berdarah
            for (int i = 0; i < 3; i++) Box(b, W * (0.26f + 0.03f * i), H * (0.56f - 0.05f * i), -T * 0.5f - 0.014f, 0.012f, 0.08f, 0.003f, C(110, 12, 10, 0.6f));
        });

        // MeshRenderer siap pakai untuk benda diam di tanah (bahan mobil DZCar)
        public static Transform Put(Transform parent, string name, Mesh m, int order)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = CarModel.Mat; r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }
        public static Quaternion Upright(float yawDeg) => Quaternion.LookRotation(new Vector3(Mathf.Cos(yawDeg * Mathf.Deg2Rad), Mathf.Sin(yawDeg * Mathf.Deg2Rad), 0f), Vector3.back);
    }
}
