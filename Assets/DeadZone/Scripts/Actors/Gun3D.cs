using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Model 3D senjata di tangan karakter (dibuat dari kode). Ruang lokal: titik 0 = genggaman tangan kanan (pelatuk),
    // +z = arah laras, +y = atas. Satuan = unit dunia (tinggi tentara ~1,62).
    // senjata tergeletak / pickup: model 3D yang berputar pelan & melayang; gambar sprite disembunyikan di mode 3D
    public class GunSpin3D : MonoBehaviour
    {
        Transform model, label; SpriteRenderer[] flat; float t, height = 0.32f, spin = 70f; bool on = true, showcase;
        // senjata di tanah: diperbesar, dipamerkan menyamping ke kamera (siluetnya jelas) sambil bergoyang pelan,
        // dengan papan nama menyala di atasnya (PISTOL, SHOTGUN, SCAR-L, ...) supaya langsung terbaca senjata apa
        public static void Attach(Transform parent, WeaponId w, SpriteRenderer[] flat)
        {
            float sc = w == WeaponId.Pistol ? 3.0f : w == WeaponId.Smg ? 2.5f : w == WeaponId.M60 ? 1.9f : 2.1f;
            Attach(parent, Gun3D.Get(w), flat, sc, 0.42f, 0f);
            var s = parent.GetComponentInChildren<GunSpin3D>(); s.showcase = true;
            s.label = new GameObject("label").transform; s.label.SetParent(s.transform, false);
            s.label.gameObject.AddComponent<MeshFilter>().sharedMesh = Gun3D.Label(w);
            var r = s.label.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = CarModel.Mat; r.sortingOrder = Order.Pickup + 3;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        // barang lain (Item3D): skala, tinggi melayang dari tanah, kecepatan putar (derajat/detik)
        public static void Attach(Transform parent, Mesh mesh, SpriteRenderer[] flat, float scale, float height, float spin)
        {
            var go = new GameObject("Item3D"); go.transform.SetParent(parent, false);
            var s = go.AddComponent<GunSpin3D>(); s.flat = flat; s.t = Random.value * 6f; s.height = height; s.spin = spin;
            var m = new GameObject("model").transform; m.SetParent(go.transform, false); s.model = m;
            m.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = m.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = CarModel.Mat; r.sortingOrder = Order.Pickup;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            m.localScale = Vector3.one * scale;
        }
        void LateUpdate()
        {
            bool want = Body3DKit.On;
            if (want != on) { on = want; model.gameObject.SetActive(on); if (label) label.gameObject.SetActive(on); }
            if (flat != null) foreach (var f in flat) if (f) f.enabled = !on;
            if (!on) return;
            t += Time.deltaTime;
            // melayang di atas tanah, laras mendatar, berputar di sumbu tegak dunia (-z)
            float a = (showcase ? (t * 0f + Mathf.Sin(t * 1.3f) * 28f + (Mathf.Repeat(t, 14f) < 7f ? 0f : 180f)) : t * spin - 90f) * Mathf.Deg2Rad; // pamer: menyamping, bergoyang, sesekali berbalik
            var fwd = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            float bob = height > 0.01f ? 0.06f * Mathf.Sin(t * 2.4f) : 0f;
            model.SetPositionAndRotation(transform.parent.position + new Vector3(0, 0, -(height + bob)), Quaternion.LookRotation(fwd, Vector3.back));
            if (label) label.SetPositionAndRotation(transform.parent.position + new Vector3(0, 0, -(height + 0.62f + bob * 0.5f)), View.Upright); // berdiri menghadap kamera
        }
    }

    public static class Gun3D
    {
        public struct Info { public Vector3 fore, muzzle, lamp, stock, mag; public bool pistol; }

        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>(), labels = new Dictionary<int, Mesh>();
        internal static void ResetStatics() { cache.Clear(); labels.Clear(); }

        // papan nama senjata: huruf menyala kuning di atas pelat gelap berbingkai, berdiri di bidang XY (dibaca dari -z)
        public static Mesh Label(WeaponId w)
        {
            if (labels.TryGetValue((int)w, out var me) && me) return me;
            var b = new HeliModel.MB(); string s = Balance.Weapons[(int)w].name; const float px = 0.042f;
            float wd = 0f; foreach (char ch in s) wd += (ch == 'M' || ch == 'W' ? 6 : ch == 'N' ? 5 : ch == ' ' ? 3 : 4) * px;
            bool heavy = w == WeaponId.M60;
            Color txt = heavy ? new Color(1f, 0.32f, 0.2f, 1f) : new Color(1f, 0.82f, 0.3f, 1f);
            CarModel.Box(b, new Vector3(0, 0, 0.02f), new Vector3(wd + 0.16f, 7 * px + 0.06f, 0.02f), new Color(0.04f, 0.04f, 0.05f, 0.9f));
            CarModel.Box(b, new Vector3(0, 0, 0.026f), new Vector3(wd + 0.2f, 7 * px + 0.1f, 0.01f), txt * 0.55f, 3f);       // bingkai menyala
            CarModel.Text(b, s, new Vector3(0, 0, 0.006f), Vector3.right, Vector3.up, px, txt, 3f);
            CarModel.Box(b, new Vector3(0, -(7 * px + 0.1f) * 0.5f - 0.05f, 0.02f), new Vector3(0.08f, 0.08f, 0.01f), txt * 0.55f, 3f); // segitiga penunjuk
            me = StreetModel.Build(b, "GunLabel_" + w); var bd = me.bounds; bd.Expand(0.3f); me.bounds = bd;
            return labels[(int)w] = me;
        }

        static Color C(int r, int g, int b, float m = 0.5f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static readonly Color Black = C(26, 27, 29, 0.35f), Dark = C(44, 46, 50, 0.4f), Metal = C(70, 74, 80, 0.25f), Wood = C(120, 70, 38, 0.85f),
            WoodD = C(86, 50, 28, 0.85f), Tan = C(170, 146, 102, 0.8f), TanD = C(128, 108, 74, 0.8f), Od = C(72, 80, 54, 0.75f), Lens = C(230, 236, 255, 0.1f);

        public static Info Of(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Pistol: return new Info { pistol = true, fore = new Vector3(-0.02f, -0.03f, 0.01f), muzzle = new Vector3(0, 0.085f, 0.21f), lamp = new Vector3(0, 0.04f, 0.17f), stock = Vector3.zero, mag = new Vector3(0, -0.08f, -0.01f) };
                case WeaponId.Shotgun: return new Info { fore = new Vector3(0, 0.02f, 0.36f), muzzle = new Vector3(0, 0.07f, 0.66f), lamp = new Vector3(0, 0.02f, 0.5f), stock = new Vector3(0, 0.0f, -0.3f), mag = new Vector3(0, 0.0f, 0.3f) };
                case WeaponId.Smg: return new Info { fore = new Vector3(0, 0.0f, 0.24f), muzzle = new Vector3(0, 0.06f, 0.42f), lamp = new Vector3(0, 0.0f, 0.33f), stock = new Vector3(0, 0.03f, -0.22f), mag = new Vector3(0, -0.12f, 0.09f) };
                case WeaponId.Sniper: return new Info { fore = new Vector3(0, 0.01f, 0.36f), muzzle = new Vector3(0, 0.06f, 0.9f), lamp = new Vector3(0, 0.0f, 0.46f), stock = new Vector3(0, 0.02f, -0.33f), mag = new Vector3(0, -0.07f, 0.08f) };
                case WeaponId.M60: return new Info { fore = new Vector3(0, -0.01f, 0.4f), muzzle = new Vector3(0, 0.08f, 0.86f), lamp = new Vector3(0, 0.0f, 0.55f), stock = new Vector3(0, 0.03f, -0.32f), mag = new Vector3(-0.07f, -0.06f, 0.12f) };
                default: return new Info { fore = new Vector3(0, 0.01f, 0.33f), muzzle = new Vector3(0, 0.075f, 0.68f), lamp = new Vector3(0, 0.0f, 0.45f), stock = new Vector3(0, 0.03f, -0.3f), mag = new Vector3(0, -0.12f, 0.12f) };
            }
        }

        public static Mesh Get(WeaponId w)
        {
            if (cache.TryGetValue((int)w, out var me) && me) return me;
            var b = new MB();
            switch (w)
            {
                case WeaponId.Pistol: Pistol(b); break;
                case WeaponId.Shotgun: Shotgun(b); break;
                case WeaponId.Smg: Smg(b); break;
                case WeaponId.Sniper: Sniper(b); break;
                case WeaponId.M60: M60(b); break;
                case WeaponId.Scar: Rifle(b, true); break;
                default: Rifle(b, false); break;
            }
            CarModel.Weld(b);
            return cache[(int)w] = StreetModel.Build(b, "Gun3D_" + w);
        }

        static void Bx(MB b, float x, float y, float z, float sx, float sy, float sz, Color c, float rx = 0f)
        {
            if (rx == 0f) { CarModel.Box(b, new Vector3(x, y, z), new Vector3(sx, sy, sz), c); return; }
            var m0 = b.m; b.m = m0 * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, 0, 0), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(sx, sy, sz), c); b.m = m0;
        }
        static void Barrel(MB b, float y, float z0, float z1, float r, Color c) => CarModel.Cyl(b, new Vector3(0, y, z0), new Vector3(0, y, z1), r, r, c, 8);
        static void Light(MB b, Vector3 at) { CarModel.Cyl(b, at + new Vector3(0, 0, -0.06f), at, 0.022f, 0.026f, Black, 8); CarModel.Cyl(b, at, at + new Vector3(0, 0, 0.004f), 0.022f, 0.022f, Lens, 8, null, 3f); }

        static void Pistol(MB b)
        {
            Bx(b, 0, 0.06f, 0.07f, 0.034f, 0.045f, 0.23f, Black);               // slide
            Bx(b, 0, 0.03f, 0.06f, 0.03f, 0.03f, 0.2f, Dark);                   // frame
            Bx(b, 0, -0.035f, -0.005f, 0.032f, 0.11f, 0.05f, Black, -14f);      // grip
            Bx(b, 0, 0.005f, 0.035f, 0.01f, 0.03f, 0.03f, Dark);                // trigger guard
            Barrel(b, 0.065f, 0.18f, 0.21f, 0.008f, Metal);
            Bx(b, 0, 0.088f, 0.17f, 0.006f, 0.01f, 0.01f, Metal); Bx(b, 0, 0.088f, -0.03f, 0.02f, 0.01f, 0.01f, Metal); // bidikan
            Light(b, new Vector3(0, 0.025f, 0.18f));
        }

        static void Rifle(MB b, bool scar)
        {
            Color body = scar ? Tan : Black, body2 = scar ? TanD : Dark;
            Bx(b, 0, 0.05f, 0.1f, 0.05f, 0.075f, 0.3f, body);                   // receiver
            Bx(b, 0, 0.055f, 0.38f, 0.055f, 0.06f, 0.26f, body2);               // handguard
            for (int i = 0; i < 4; i++) Bx(b, 0, 0.055f, 0.28f + i * 0.06f, 0.06f, 0.012f, 0.02f, Dark); // rel
            Barrel(b, 0.06f, 0.5f, 0.66f, 0.011f, Metal);
            CarModel.Cyl(b, new Vector3(0, 0.06f, 0.63f), new Vector3(0, 0.06f, 0.69f), 0.017f, 0.015f, Black, 8); // peredam nyala
            Bx(b, 0, -0.04f, 0.13f, 0.035f, 0.13f, 0.065f, Dark, 12f);           // magasin
            Bx(b, 0, -0.04f, -0.01f, 0.035f, 0.1f, 0.045f, Black, -18f);         // grip
            Bx(b, 0, 0.045f, -0.18f, 0.045f, 0.065f, 0.2f, body2);               // tubuh popor
            Bx(b, 0, 0.02f, -0.29f, 0.05f, 0.11f, 0.04f, Black);                 // pantat popor
            Bx(b, 0, 0.11f, 0.12f, 0.03f, 0.035f, 0.09f, Black);                 // red dot
            Bx(b, 0, 0.13f, 0.12f, 0.012f, 0.012f, 0.02f, C(200, 40, 30, 0.2f));
            Light(b, new Vector3(0.036f, 0.04f, 0.45f));
        }

        static void Smg(MB b)
        {
            Bx(b, 0, 0.04f, 0.1f, 0.05f, 0.075f, 0.28f, Black);
            Barrel(b, 0.05f, 0.24f, 0.42f, 0.016f, Dark);
            Bx(b, 0, -0.08f, 0.09f, 0.03f, 0.16f, 0.04f, Dark, 6f);             // magasin lurus panjang
            Bx(b, 0, -0.04f, -0.01f, 0.034f, 0.1f, 0.045f, Black, -18f);
            Bx(b, 0, 0.035f, -0.13f, 0.016f, 0.016f, 0.18f, Metal);              // popor kawat
            Bx(b, 0, 0.0f, -0.21f, 0.04f, 0.09f, 0.02f, Metal);
            Light(b, new Vector3(0, 0.0f, 0.33f));
        }

        static void Shotgun(MB b)
        {
            Bx(b, 0, 0.05f, 0.08f, 0.05f, 0.07f, 0.22f, Black);
            Barrel(b, 0.07f, 0.18f, 0.66f, 0.016f, Metal);
            Barrel(b, 0.035f, 0.18f, 0.58f, 0.014f, Dark);                      // tabung peluru
            Bx(b, 0, 0.03f, 0.36f, 0.055f, 0.05f, 0.16f, Wood);                  // pompa kayu
            Bx(b, 0, -0.035f, 0.0f, 0.036f, 0.09f, 0.05f, WoodD, -22f);
            Bx(b, 0, 0.02f, -0.16f, 0.05f, 0.08f, 0.22f, Wood, 6f);              // popor kayu
            Bx(b, 0, 0.0f, -0.29f, 0.052f, 0.12f, 0.04f, Black);
            Light(b, new Vector3(0, 0.015f, 0.5f));
        }

        static void Sniper(MB b)
        {
            Bx(b, 0, 0.04f, 0.08f, 0.05f, 0.07f, 0.34f, Od);
            Bx(b, 0, 0.02f, 0.34f, 0.05f, 0.05f, 0.2f, Od);
            Barrel(b, 0.055f, 0.24f, 0.88f, 0.012f, Black);
            CarModel.Cyl(b, new Vector3(0, 0.055f, 0.84f), new Vector3(0, 0.055f, 0.9f), 0.02f, 0.02f, Black, 8); // muzzle brake
            CarModel.Cyl(b, new Vector3(0, 0.13f, -0.02f), new Vector3(0, 0.13f, 0.26f), 0.026f, 0.026f, Black, 10); // teropong
            CarModel.Cyl(b, new Vector3(0, 0.13f, 0.22f), new Vector3(0, 0.13f, 0.3f), 0.026f, 0.034f, Black, 10);
            CarModel.Cyl(b, new Vector3(0, 0.13f, 0.3f), new Vector3(0, 0.13f, 0.302f), 0.031f, 0.031f, C(80, 140, 200, 0.05f), 10, null, 2f);
            Bx(b, 0, 0.09f, 0.03f, 0.02f, 0.05f, 0.02f, Black); Bx(b, 0, 0.09f, 0.2f, 0.02f, 0.05f, 0.02f, Black);
            Bx(b, 0.04f, 0.07f, 0.02f, 0.05f, 0.012f, 0.012f, Metal);            // tuas baut
            Bx(b, 0, -0.05f, 0.08f, 0.035f, 0.07f, 0.06f, Black);
            Bx(b, 0, -0.03f, -0.02f, 0.036f, 0.1f, 0.045f, Od, -20f);
            Bx(b, 0, 0.03f, -0.2f, 0.05f, 0.1f, 0.24f, Od, 4f);
            Bx(b, 0, 0.0f, -0.33f, 0.052f, 0.13f, 0.04f, Black);
            for (int s = -1; s <= 1; s += 2) CarModel.Cyl(b, new Vector3(0, 0.0f, 0.5f), new Vector3(s * 0.06f, -0.16f, 0.56f), 0.008f, 0.008f, Black, 6); // bipod
            Light(b, new Vector3(0.035f, 0.02f, 0.46f));
        }

        static void M60(MB b)
        {
            Bx(b, 0, 0.05f, 0.08f, 0.07f, 0.09f, 0.36f, Black);
            Bx(b, 0, 0.11f, 0.07f, 0.075f, 0.03f, 0.3f, Dark);                   // tutup pengumpan
            Bx(b, 0, 0.03f, 0.38f, 0.07f, 0.06f, 0.24f, Dark);                   // handguard
            Barrel(b, 0.06f, 0.48f, 0.86f, 0.02f, Metal);
            for (int i = 0; i < 5; i++) CarModel.Cyl(b, new Vector3(0, 0.06f, 0.52f + i * 0.06f), new Vector3(0, 0.06f, 0.54f + i * 0.06f), 0.026f, 0.026f, Black, 8); // sirip pendingin
            CarModel.Cyl(b, new Vector3(0, 0.06f, 0.84f), new Vector3(0, 0.06f, 0.9f), 0.027f, 0.022f, Black, 8);
            Bx(b, 0, 0.17f, 0.42f, 0.02f, 0.06f, 0.02f, Black);                  // pegangan bawa
            Bx(b, 0, 0.2f, 0.36f, 0.02f, 0.02f, 0.14f, Black);
            Bx(b, -0.08f, -0.04f, 0.1f, 0.09f, 0.12f, 0.16f, Od);                // kotak amunisi
            for (int i = 0; i < 8; i++) Bx(b, -0.03f + i * 0.004f, 0.03f + i * 0.012f, 0.06f + i * 0.004f, 0.014f, 0.016f, 0.05f, C(196, 156, 60, 0.15f)); // sabuk peluru kuningan
            Bx(b, 0, -0.04f, -0.02f, 0.04f, 0.1f, 0.05f, Black, -18f);
            Bx(b, 0, 0.04f, -0.2f, 0.06f, 0.1f, 0.22f, Wood, 4f);
            Bx(b, 0, 0.02f, -0.32f, 0.062f, 0.13f, 0.04f, Black);
            for (int s = -1; s <= 1; s += 2) CarModel.Cyl(b, new Vector3(0, 0.03f, 0.62f), new Vector3(s * 0.07f, -0.14f, 0.7f), 0.01f, 0.01f, Black, 6);
            Light(b, new Vector3(0.045f, 0.03f, 0.55f));
        }
    }
}
