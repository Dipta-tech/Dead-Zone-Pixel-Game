using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Gudang senjata kecil di sekitar M60 di pos militer (zona pembantaian), HANYA hiasan (tidak bisa diambil):
    // rak senjata kayu berisi AKM, SCAR & sniper yang bersandar, peti AKM terbuka berisi senapan di atas jerami,
    // tumpukan peti senjata hijau bertuliskan SCAR / SNIPER / AKM, sniper berkaki dua di atas peti, dan AKM tergeletak.
    public static partial class CampModel
    {
        // (u, v, arah), ukuran collider/petak terkunci, jenis
        static readonly Vector3[] Armory = { new Vector3(28.2f, 16.1f, 2f), new Vector3(32.8f, 12.9f, 6f), new Vector3(35.1f, 13.4f, -4f), new Vector3(29.4f, 17.6f, -10f) };
        static readonly Vector2[] ArmorySize = { new Vector2(2.1f, 0.7f), new Vector2(1.5f, 0.7f), new Vector2(1.7f, 1.0f), new Vector2(1.3f, 0.6f) };

        static void LockArmory(Level lv)
        {
            var o = O(lv);
            for (int i = 0; i < Armory.Length; i++)
            {
                Vector2 at = o + (Vector2)Armory[i]; var s = ArmorySize[i];
                float a = Armory[i].z * Mathf.Deg2Rad, c = Mathf.Cos(a), sn = Mathf.Sin(a), R = s.magnitude * 0.5f + 1f;
                for (int x = Mathf.FloorToInt(at.x - R); x <= at.x + R; x++)
                    for (int y = Mathf.FloorToInt(at.y - R); y <= at.y + R; y++)
                    {
                        var d = new Vector2(x + 0.5f, y + 0.5f) - at; float u = d.x * c + d.y * sn, v = -d.x * sn + d.y * c;
                        if (Mathf.Abs(u) > s.x * 0.5f + 0.3f || Mathf.Abs(v) > s.y * 0.5f + 0.3f) continue;
                        char q = lv.At(x, y); if (q == '.' || q == 'w' || q == 'q' || q == 'T') lv.grid[x, y] = 'c';
                    }
            }
        }

        static void BuildArmory(Transform root, Vector2 o)
        {
            Mesh[] m = { GunRack(), OpenArmsCrate(), ArmsStack(), SniperRest() };
            for (int i = 0; i < Armory.Length; i++) Solid(Put(root, "Armory", m[i], o + (Vector2)Armory[i], Armory[i].z), ArmorySize[i], Layers.Fence);
            Put(root, "LooseAKM", LooseGun(0), o + new Vector2(33.9f, 15.0f), 28f); // AKM tergeletak di tanah
        }

        static readonly Color GunMetal = G(40, 42, 44, 0.4f), GunDark = G(24, 25, 27, 0.5f), AkWood = G(132, 74, 38, 0.85f), AkMag = G(118, 66, 34, 0.8f), ScarTan = G(176, 150, 104), SnipeOd = G(70, 78, 52);

        // matriks penempatan senapan: L = arah laras, top = arah sisi atas senapan (keduanya di ruang Unity; atas dunia = -z)
        static Matrix4x4 Aim(Vector3 pos, Vector3 L, Vector3 top)
        {
            L = L.normalized; var Z = -top.normalized; var S = Vector3.Cross(Z, L);
            var mtx = Matrix4x4.identity; mtx.SetColumn(0, L); mtx.SetColumn(1, S); mtx.SetColumn(2, Z); mtx.SetColumn(3, new Vector4(pos.x, pos.y, pos.z, 1f)); return mtx;
        }
        static Matrix4x4 Flat(Vector3 pos, float yaw) { float a = yaw * Mathf.Deg2Rad; return Aim(pos, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f), new Vector3(Mathf.Sin(a), -Mathf.Cos(a), 0f)); } // rebah miring

        // senapan dalam ruang lokal: laras ke +x, sisi atas ke h (P), pangkal popor di x negatif. 0 = AKM, 1 = SCAR, 2 = sniper
        static void Rifle(MB b, int k)
        {
            if (k == 0)
            {
                CarModel.Box(b, P(-0.34f, 0, 0.0f), new Vector3(0.26f, 0.045f, 0.085f), AkWood);
                CarModel.Box(b, P(-0.06f, 0, 0.03f), new Vector3(0.32f, 0.055f, 0.08f), GunMetal);
                CarModel.Box(b, P(0.18f, 0, 0.03f), new Vector3(0.18f, 0.06f, 0.07f), AkWood);
                Tube(b, P(0.1f, 0, 0.075f), P(0.3f, 0, 0.075f), 0.012f, GunMetal, 6);
                Tube(b, P(0.26f, 0, 0.04f), P(0.52f, 0, 0.04f), 0.011f, GunDark, 6);
                CarModel.Box(b, P(0.47f, 0, 0.075f), new Vector3(0.02f, 0.02f, 0.05f), GunDark);
                CarModel.Box(b, P(0.02f, 0, -0.06f), new Vector3(0.07f, 0.04f, 0.1f), AkMag); CarModel.Box(b, P(0.06f, 0, -0.14f), new Vector3(0.07f, 0.04f, 0.08f), AkMag); // magasin melengkung
                CarModel.Box(b, P(-0.15f, 0, -0.05f), new Vector3(0.045f, 0.045f, 0.09f), AkWood);
            }
            else if (k == 1)
            {
                CarModel.Box(b, P(-0.35f, 0, 0.03f), new Vector3(0.22f, 0.055f, 0.1f), ScarTan);
                CarModel.Box(b, P(-0.05f, 0, 0.04f), new Vector3(0.38f, 0.065f, 0.1f), ScarTan);
                CarModel.Box(b, P(0.02f, 0, 0.1f), new Vector3(0.46f, 0.04f, 0.02f), GunDark); // rel atas
                CarModel.Box(b, P(0.2f, 0, 0.04f), new Vector3(0.16f, 0.065f, 0.08f), ScarTan);
                Tube(b, P(0.28f, 0, 0.045f), P(0.5f, 0, 0.045f), 0.012f, GunDark, 6);
                CarModel.Box(b, P(0.02f, 0, -0.07f), new Vector3(0.07f, 0.04f, 0.13f), GunDark);
                CarModel.Box(b, P(-0.15f, 0, -0.05f), new Vector3(0.045f, 0.045f, 0.09f), GunDark);
                CarModel.Box(b, P(-0.03f, 0, 0.14f), new Vector3(0.1f, 0.05f, 0.05f), GunDark); // bidikan titik merah
            }
            else
            {
                CarModel.Box(b, P(-0.5f, 0, 0.0f), new Vector3(0.32f, 0.055f, 0.11f), SnipeOd);
                CarModel.Box(b, P(-0.17f, 0, 0.03f), new Vector3(0.3f, 0.06f, 0.07f), GunMetal);
                CarModel.Box(b, P(0.05f, 0, 0.03f), new Vector3(0.16f, 0.06f, 0.065f), SnipeOd);
                Tube(b, P(0.1f, 0, 0.04f), P(0.78f, 0, 0.04f), 0.016f, GunDark, 6);
                CarModel.Box(b, P(0.8f, 0, 0.04f), new Vector3(0.06f, 0.045f, 0.045f), GunDark); // rem moncong
                Tube(b, P(-0.28f, 0, 0.13f), P(0.06f, 0, 0.13f), 0.026f, GunDark, 8); // teropong
                Tube(b, P(0.06f, 0, 0.13f), P(0.12f, 0, 0.13f), 0.026f, 0.038f, GunDark, 8); Tube(b, P(-0.34f, 0, 0.13f), P(-0.28f, 0, 0.13f), 0.034f, 0.026f, GunDark, 8);
                CarModel.Box(b, P(-0.12f, 0, -0.04f), new Vector3(0.07f, 0.04f, 0.07f), GunDark);
                CarModel.Box(b, P(-0.26f, 0, -0.05f), new Vector3(0.045f, 0.045f, 0.09f), SnipeOd);
            }
        }
        static void Tube(MB b, Vector3 a, Vector3 e, float r, float r2, Color c, int seg) => CarModel.Cyl(b, a, e, r, r2, c, seg);

        static void ArmsBox(MB b, Vector3 c, Vector3 s, string label, Color col)
        {
            CarModel.Box(b, c, s, col);
            foreach (int k in new[] { -1, 1 }) CarModel.Box(b, c + new Vector3(k * (s.x * 0.5f - 0.06f), 0, 0), new Vector3(0.05f, s.y + 0.02f, s.z + 0.02f), ArmyD); // bilah penguat
            CarModel.Box(b, c + new Vector3(0, 0, -s.z * 0.5f - 0.005f), new Vector3(s.x * 0.86f, s.y * 0.2f, 0.01f), ArmyD);
            if (label != null) CarModel.Text(b, label, c + new Vector3(0, -s.y * 0.5f - 0.004f, 0), Vector3.right, Vector3.back, 0.022f, G(226, 208, 120));
        }

        // rak kayu: palung bawah, palang atas, senapan berdiri bersandar
        static Mesh GunRack() => Get("GunRack", b =>
        {
            foreach (int s in new[] { -1, 1 }) { Tube(b, P(s * 0.95f, -0.25f, 0f), P(s * 0.95f, 0.18f, 1.0f), 0.04f, WoodD, 6); Tube(b, P(s * 0.95f, 0.3f, 0f), P(s * 0.95f, 0.18f, 1.0f), 0.04f, WoodD, 6); }
            CarModel.Box(b, P(0, -0.12f, 0.06f), new Vector3(2.0f, 0.3f, 0.1f), Wood);
            CarModel.Box(b, P(0, -0.24f, 0.14f), new Vector3(2.0f, 0.04f, 0.1f), WoodD);
            Tube(b, P(-1f, 0.16f, 0.92f), P(1f, 0.16f, 0.92f), 0.035f, Wood, 6);
            int[] kinds = { 0, 1, 0, 2, 1 }; float[] xs = { -0.72f, -0.36f, 0f, 0.36f, 0.72f };
            for (int i = 0; i < kinds.Length; i++)
            {
                float len = kinds[i] == 2 ? 1.3f : 0.9f, lean = kinds[i] == 2 ? 0.32f : 0.28f;
                b.m = Aim(P(xs[i], -0.14f, 0.1f) + new Vector3(0, 0, 0), new Vector3(0, lean, -1f), new Vector3(0, -1f, -lean)) * Matrix4x4.Translate(new Vector3(len * 0.5f - 0.02f, 0, 0));
                Rifle(b, kinds[i]);
                b.m = Matrix4x4.identity;
            }
        });

        // peti AKM terbuka: jerami, dua AKM rebah, tutup bersandar di sisi belakang
        static Mesh OpenArmsCrate() => Get("OpenArmsCrate", b =>
        {
            CarModel.Box(b, P(0, 0, 0.04f), new Vector3(1.4f, 0.58f, 0.06f), Crate);
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(0, s * 0.28f, 0.2f), new Vector3(1.4f, 0.05f, 0.32f), Crate); CarModel.Box(b, P(s * 0.68f, 0, 0.2f), new Vector3(0.05f, 0.58f, 0.32f), Crate); }
            Sheet(b, (u, v) => P(Mathf.Lerp(-0.65f, 0.65f, u), Mathf.Lerp(-0.24f, 0.24f, v), 0.18f + 0.04f * Mathf.PerlinNoise(u * 7f + 3f, v * 5f)), 12, 6, G(172, 150, 96), 9, 0f);
            for (int i = 0; i < 2; i++) { b.m = Aim(P(-0.02f + i * 0.06f, -0.1f + i * 0.2f, 0.25f), new Vector3(1f, 0.04f * (i * 2 - 1), 0f), new Vector3(0, 0, -1f)); Rifle(b, 0); b.m = Matrix4x4.identity; }
            b.m = Matrix4x4.TRS(P(0, 0.34f, 0.36f), Quaternion.Euler(70f, 0, 0), Vector3.one); CarModel.Box(b, new Vector3(0, 0.28f, 0), new Vector3(1.4f, 0.56f, 0.05f), Crate); b.m = Matrix4x4.identity;
            CarModel.Text(b, "AKM", P(0, -0.307f, 0.22f), Vector3.right, Vector3.back, 0.03f, G(226, 208, 120));
        });

        // tumpukan peti senjata tertutup
        static Mesh ArmsStack() => Get("ArmsStack", b =>
        {
            ArmsBox(b, P(-0.4f, -0.1f, 0.17f), new Vector3(0.8f, 0.5f, 0.34f), "SCAR", Crate);
            ArmsBox(b, P(0.42f, -0.08f, 0.17f), new Vector3(0.8f, 0.5f, 0.34f), "AKM", Crate);
            ArmsBox(b, P(0.02f, -0.1f, 0.51f), new Vector3(1.3f, 0.44f, 0.32f), "SNIPER", Mul(Crate, 0.9f));
            ArmsBox(b, P(-0.3f, 0.34f, 0.13f), new Vector3(0.6f, 0.34f, 0.26f), null, Olive); // kotak amunisi
            b.m = Flat(P(0.1f, -0.2f, 0.71f), 8f); Rifle(b, 1); b.m = Matrix4x4.identity; // SCAR diletakkan di atas
        });

        // sniper berkaki dua di atas peti, siap pakai
        static Mesh SniperRest() => Get("SniperRest", b =>
        {
            ArmsBox(b, P(0, 0, 0.18f), new Vector3(1.2f, 0.5f, 0.36f), null, Crate);
            b.m = Matrix4x4.TRS(P(0.05f, 0, 0.42f), Quaternion.identity, Vector3.one); Rifle(b, 2);
            foreach (int s in new[] { -1, 1 }) Tube(b, P(0.52f, 0, 0.02f), P(0.56f, s * 0.1f, -0.06f), 0.008f, GunDark, 5); // kaki dua menapak peti
            b.m = Matrix4x4.identity;
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(-0.4f + i * 0.04f, 0.15f, 0.37f), new Vector3(0.012f, 0.012f, 0.05f), G(176, 140, 64, 0.2f)); // peluru berdiri
        });

        static Mesh LooseGun(int k) => Get("LooseGun" + k, b => { b.m = Flat(P(0, 0, 0.035f), 0f); Rifle(b, k); b.m = Matrix4x4.identity; });
    }
}
