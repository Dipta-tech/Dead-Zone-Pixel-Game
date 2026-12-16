using UnityEngine;

namespace DeadZone
{
    // Helikopter serbu bantuan udara (AirStrike.cs): badan ramping abu-abu baja dengan kokpit bertingkat dua kursi depan-belakang,
    // mesin kembar di samping, sayap pendek berisi rudal & senapan, bola sensor di hidung, dan kubah radar di atas baling-baling.
    // Ruang model & alat bangunnya sama dengan helikopter penyelamat (HeliModel), dengan cat sendiri (Tools/art/GunshipSkin.cs):
    // bagian ber-`true` memakai cat itu, sisanya warna polos di mesh.
    public static partial class HeliModel
    {
        static readonly Color Slate = G(122, 132, 138), SlateD = G(78, 87, 93), Belly = G(48, 53, 57), Glass = G(26, 46, 60, 0f), Red = G(200, 46, 34), Bone = G(214, 210, 196), Coat = new Color(1f, 1f, 1f, 0.62f), Lens = G(70, 120, 150, 0f), Brass = G(176, 138, 62, 0.1f);
        static readonly int[] Sides = { -1, 1 };
        static Mesh gunship, gunRotor, gunPod, missile;
        static void ResetGunship() { gunship = gunRotor = gunPod = missile = null; }

        public const float GunMastH = 2.96f;
        public static readonly Vector3 GunRotorPos = P(0.0f, 0f, GunMastH), GunTailPos = P(-5.42f, -0.2f, 2.72f), GunChinPos = P(1.5f, 0f, 0.36f);
        public static Vector3 WingGunPos(int s) => P(0.1f, s * 1.0f, 0.98f);
        public static Vector3 MissilePos(int s) => P(0.4f, s * 1.75f, 1.02f);

        // penampang badan dihaluskan: tiap ruas dibagi k potongan mengikuti lengkung mulus antar penampang
        static float[][] Smooth(int k, float[][] s)
        {
            int n = s.Length, w = s[0].Length; var o = new float[(n - 1) * k + 1][];
            float[] Slope(int i)
            {
                var m = new float[w]; int a = Mathf.Max(0, i - 1), b = Mathf.Min(n - 1, i + 1); float d = Mathf.Max(0.01f, Mathf.Abs(s[b][0] - s[a][0]));
                for (int q = 0; q < w; q++) m[q] = (s[b][q] - s[a][q]) / d; return m;
            }
            for (int i = 0; i < n - 1; i++)
            {
                float[] m0 = Slope(i), m1 = Slope(i + 1); float L = Mathf.Abs(s[i + 1][0] - s[i][0]);
                for (int j = 0; j <= k; j++)
                {
                    float u = j / (float)k, u2 = u * u, u3 = u2 * u; var r = new float[w];
                    for (int q = 0; q < w; q++) r[q] = (2f * u3 - 3f * u2 + 1f) * s[i][q] + (u3 - 2f * u2 + u) * L * m0[q] + (3f * u2 - 2f * u3) * s[i + 1][q] + (u3 - u2) * L * m1[q];
                    o[i * k + j] = r;
                }
            }
            return o;
        }
        static Matrix4x4 Turn(float x, float y, float z) => Matrix4x4.Rotate(Quaternion.Euler(x, y, z));

        public static Mesh Gunship()
        {
            if (gunship) return gunship;
            var b = new MB();
            // badan ramping lalu ekor panjang
            b.Loft(Smooth(4, new[] { new[] { 2.64f, 0.06f, 0.80f, 0.92f, 2.1f }, new[] { 2.56f, 0.19f, 0.68f, 1.04f, 2.3f }, new[] { 2.36f, 0.30f, 0.60f, 1.14f, 2.6f }, new[] { 2.0f, 0.37f, 0.54f, 1.24f, 3.0f }, new[] { 1.3f, 0.43f, 0.48f, 1.40f, 3.3f }, new[] { 0.6f, 0.47f, 0.46f, 1.62f, 3.4f }, new[] { 0.0f, 0.5f, 0.46f, 2.04f, 3.4f }, new[] { -0.9f, 0.5f, 0.5f, 2.1f, 3.2f }, new[] { -1.5f, 0.41f, 0.72f, 2.0f, 2.9f }, new[] { -2.1f, 0.30f, 1.02f, 1.87f, 2.6f }, new[] { -3.2f, 0.21f, 1.32f, 1.79f, 2.4f }, new[] { -4.4f, 0.155f, 1.5f, 1.77f, 2.2f }, new[] { -5.3f, 0.1f, 1.6f, 1.78f, 2.1f } }), Coat, true, 34);
            // kokpit bertingkat: penembak di depan, pilot lebih tinggi di belakang (kaca & bingkainya di cat)
            b.Loft(Smooth(4, new[] { new[] { 2.08f, 0.05f, 1.14f, 1.22f, 2.4f }, new[] { 1.94f, 0.17f, 1.14f, 1.36f, 2.6f }, new[] { 1.62f, 0.29f, 1.14f, 1.64f, 2.9f }, new[] { 1.1f, 0.345f, 1.2f, 1.8f, 3.1f }, new[] { 0.92f, 0.34f, 1.2f, 1.79f, 3.1f } }), Coat, true, 22);
            b.Loft(Smooth(4, new[] { new[] { 1.06f, 0.12f, 1.5f, 1.74f, 2.4f }, new[] { 0.96f, 0.25f, 1.5f, 1.9f, 2.7f }, new[] { 0.72f, 0.35f, 1.5f, 2.15f, 2.9f }, new[] { 0.32f, 0.39f, 1.5f, 2.28f, 3.0f }, new[] { -0.1f, 0.34f, 1.5f, 2.3f, 2.8f }, new[] { -0.4f, 0.26f, 1.5f, 2.2f, 2.6f } }), Coat, true, 22);
            // punggung + rumah transmisi + tiang rotor dengan piringan kendali
            b.Loft(Smooth(4, new[] { new[] { 0.14f, 0.06f, 2.0f, 2.16f, 2.2f }, new[] { -0.02f, 0.22f, 1.96f, 2.40f, 2.4f }, new[] { -0.4f, 0.29f, 1.96f, 2.5f, 2.5f }, new[] { -0.9f, 0.26f, 1.94f, 2.42f, 2.4f }, new[] { -1.7f, 0.17f, 1.9f, 2.16f, 2.2f }, new[] { -2.7f, 0.06f, 1.74f, 1.88f, 2.1f } }), Coat, true, 20);
            b.Cyl(P(0f, 0f, 2.3f), P(0f, 0f, 2.56f), 0.19f, 0.13f, SlateD, 18);
            b.Cyl(P(0f, 0f, 2.5f), P(0f, 0f, 2.96f), 0.085f, 0.075f, Steel, 14);
            b.Cyl(P(0f, 0f, 2.64f), P(0f, 0f, 2.69f), 0.24f, 0.24f, Steel, 20);
            b.Cyl(P(0f, 0f, 2.71f), P(0f, 0f, 2.75f), 0.2f, 0.2f, Dark, 20);
            // hidung: bola sensor bertumpuk berlensa
            b.Cyl(P(2.46f, 0f, 0.46f), P(2.46f, 0f, 0.78f), 0.17f, 0.2f, Dark, 18);
            b.Ball(P(2.5f, 0f, 0.5f), new Vector3(0.18f, 0.2f, 0.17f), Dark, 18);
            b.Cyl(P(2.6f, 0.08f, 0.52f), P(2.69f, 0.09f, 0.50f), 0.062f, 0.056f, Steel, 14, Lens);
            b.Cyl(P(2.6f, -0.08f, 0.50f), P(2.68f, -0.09f, 0.48f), 0.045f, 0.04f, Steel, 12, Red);
            b.Ball(P(2.6f, 0f, 1.08f), new Vector3(0.13f, 0.15f, 0.12f), Dark, 16);
            b.Cyl(P(2.7f, 0f, 1.09f), P(2.74f, 0f, 1.09f), 0.06f, 0.055f, Steel, 12, Lens);
            b.Cyl(P(2.5f, 0.22f, 0.9f), P(3.02f, 0.22f, 0.9f), 0.014f, 0.008f, Steel, 6);
            // dudukan senapan dagu + selongsong sabuk peluru
            b.Cyl(P(1.5f, 0f, 0.52f), P(1.5f, 0f, 0.42f), 0.25f, 0.22f, SlateD, 20);
            b.Ball(P(1.5f, 0f, 0.4f), new Vector3(0.2f, 0.2f, 0.13f), Dark, 16);
            for (int i = 0; i < 6; i++) b.Cyl(P(1.28f - i * 0.05f, 0.1f, 0.40f + i * 0.015f), P(1.28f - i * 0.05f, 0.2f, 0.40f + i * 0.015f), 0.02f, 0.02f, Brass, 6);
            // sirip ekor tegak menyapu ke belakang, kedua sisi membulat
            b.m = Turn(0f, 90f, 0f);
            b.Loft(Smooth(4, new[] { new[] { 1.56f, 0.085f, 4.5f, 5.3f, 2.1f }, new[] { 2.1f, 0.065f, 4.82f, 5.42f, 2.0f }, new[] { 2.9f, 0.048f, 5.18f, 5.7f, 2.0f }, new[] { 3.2f, 0.035f, 5.34f, 5.78f, 2.0f }, new[] { 3.28f, 0.012f, 5.46f, 5.74f, 2.0f } }), Coat, true, 22);
            b.m = Matrix4x4.identity;
            b.Cyl(P(-5.42f, 0f, 2.72f), P(-5.42f, -0.16f, 2.72f), 0.13f, 0.09f, Steel, 14);
            b.Ball(P(-5.74f, 0f, 3.24f), new Vector3(0.06f, 0.045f, 0.045f), Red, 10);
            // roda ekor
            b.Cyl(P(-4.5f, 0f, 1.56f), P(-4.76f, 0f, 0.66f), 0.05f, 0.04f, Steel, 10);
            b.Cyl(P(-4.2f, 0f, 1.5f), P(-4.72f, 0f, 0.8f), 0.028f, 0.028f, Steel, 8);
            b.Cyl(P(-4.8f, -0.06f, 0.58f), P(-4.8f, 0.06f, 0.58f), 0.155f, 0.155f, Rubber, 18);
            b.Cyl(P(-4.8f, -0.068f, 0.58f), P(-4.8f, 0.068f, 0.58f), 0.07f, 0.07f, Steel, 12);
            // antena sirip & pemotong kabel
            b.Box(P(-2.6f, 0f, 2.0f), new Vector3(0.16f, 0.02f, 0.26f), Dark);
            b.Box(P(-3.2f, 0f, 1.24f), new Vector3(0.14f, 0.02f, 0.2f), Dark);
            b.Cyl(P(-2.0f, 0.12f, 1.95f), P(-3.3f, 0.1f, 2.3f), 0.010f, 0.006f, Dark, 6);
            b.Quad(P(1.12f, 0.012f, 1.78f), P(1.02f, 0.012f, 1.8f), P(0.98f, 0.012f, 2.06f), P(1.0f, 0.012f, 2.08f), Dark, false, Vector3.up);
            foreach (int s in Sides)
            {
                // mesin di samping punggung: mulut berbibir & knalpot hitam melebar
                b.Loft(Smooth(3, new[] { new[] { 0.46f, 0.18f, 1.66f, 2.0f, 2.2f, s * 0.7f }, new[] { 0.36f, 0.24f, 1.57f, 2.09f, 2.3f, s * 0.7f }, new[] { 0.1f, 0.27f, 1.54f, 2.13f, 2.5f, s * 0.7f }, new[] { -0.9f, 0.27f, 1.54f, 2.14f, 2.5f, s * 0.7f }, new[] { -1.3f, 0.23f, 1.6f, 2.09f, 2.3f, s * 0.71f }, new[] { -1.56f, 0.18f, 1.68f, 2.03f, 2.2f, s * 0.73f } }), Coat, true, 22);
                b.Cyl(P(0.45f, s * 0.7f, 1.83f), P(0.5f, s * 0.7f, 1.83f), 0.175f, 0.16f, Steel, 20, Black);
                b.Ball(P(0.5f, s * 0.7f, 1.83f), new Vector3(0.1f, 0.06f, 0.06f), Steel, 12);
                b.Cyl(P(-1.5f, s * 0.73f, 1.86f), P(-1.74f, s * 0.82f, 1.92f), 0.17f, 0.185f, Dark, 18);
                b.Cyl(P(-1.74f, s * 0.82f, 1.92f), P(-1.98f, s * 0.96f, 1.99f), 0.185f, 0.225f, SlateD, 18, Black);
                // pipi badan & anak tangga awak
                b.Loft(Smooth(3, new[] { new[] { 1.9f, 0.03f, 0.8f, 0.9f, 2.1f, s * 0.38f }, new[] { 1.6f, 0.10f, 0.68f, 0.98f, 2.4f, s * 0.43f }, new[] { 0.6f, 0.13f, 0.64f, 1.02f, 2.6f, s * 0.47f }, new[] { -0.1f, 0.10f, 0.68f, 1.0f, 2.4f, s * 0.48f }, new[] { -0.5f, 0.03f, 0.78f, 0.92f, 2.1f, s * 0.49f } }), Coat, true, 16);
                b.Cyl(P(0.5f, s * 0.6f, 1.16f), P(0.72f, s * 0.6f, 1.16f), 0.014f, 0.014f, Steel, 6);
                // sayap pendek berpenampang sayap, pita merah di cat
                b.m = Turn(0f, 0f, s * 90f);
                b.Loft(Smooth(3, new[] { new[] { 0.3f, 0.46f, 1.28f, 1.45f, 2.1f, s * 0.22f }, new[] { 1.1f, 0.42f, 1.30f, 1.43f, 2.1f, s * 0.25f }, new[] { 1.9f, 0.36f, 1.32f, 1.41f, 2.1f, s * 0.3f }, new[] { 2.0f, 0.24f, 1.345f, 1.39f, 2.0f, s * 0.32f } }), Coat, true, 22);
                b.Loft(Smooth(3, new[] { new[] { 0.04f, 0.25f, 1.6f, 1.68f, 2.0f, s * 5.06f }, new[] { 0.7f, 0.21f, 1.61f, 1.67f, 2.0f, s * 5.1f }, new[] { 1.14f, 0.17f, 1.62f, 1.66f, 2.0f, s * 5.15f }, new[] { 1.2f, 0.09f, 1.63f, 1.65f, 2.0f, s * 5.18f } }), Coat, true, 18);
                b.m = Matrix4x4.identity;
                // gantungan senjata
                b.Box(P(-0.2f, s * 1.0f, 1.2f), new Vector3(0.42f, 0.07f, 0.24f), SlateD);
                b.Box(P(-0.2f, s * 1.75f, 1.2f), new Vector3(0.54f, 0.07f, 0.3f), SlateD);
                b.Box(P(-0.2f, s * 1.75f, 1.02f), new Vector3(0.9f, 0.16f, 0.05f), Steel);
                // empat rudal per sayap: badan, kepala kaca, sirip depan & belakang
                foreach (int k in Sides)
                    foreach (float h in new[] { 1.13f, 0.9f })
                    {
                        b.Cyl(P(-0.78f, s * 1.75f + k * 0.14f, h), P(0.22f, s * 1.75f + k * 0.14f, h), 0.082f, 0.082f, Bone, 16);
                        b.Cyl(P(0.0f, s * 1.75f + k * 0.14f, h), P(0.06f, s * 1.75f + k * 0.14f, h), 0.085f, 0.085f, Red, 16);
                        b.Cyl(P(0.22f, s * 1.75f + k * 0.14f, h), P(0.36f, s * 1.75f + k * 0.14f, h), 0.082f, 0.056f, SlateD, 16);
                        b.Ball(P(0.36f, s * 1.75f + k * 0.14f, h), new Vector3(0.07f, 0.055f, 0.055f), Lens, 12);
                        b.Box(P(-0.68f, s * 1.75f + k * 0.14f, h), new Vector3(0.15f, 0.26f, 0.012f), SlateD);
                        b.Box(P(-0.68f, s * 1.75f + k * 0.14f, h), new Vector3(0.15f, 0.012f, 0.22f), SlateD);
                        b.Cyl(P(-0.80f, s * 1.75f + k * 0.14f, h), P(-0.78f, s * 1.75f + k * 0.14f, h), 0.05f, 0.06f, Black, 12);
                    }
                // roda pendarat dengan peredam
                b.Cyl(P(0.85f, s * 0.4f, 0.72f), P(0.98f, s * 0.84f, 0.28f), 0.065f, 0.055f, SlateD, 12);
                b.Cyl(P(0.55f, s * 0.5f, 0.66f), P(0.95f, s * 0.8f, 0.32f), 0.03f, 0.03f, Steel, 8);
                b.Cyl(P(0.98f, s * 0.8f, 0.24f), P(0.98f, s * 0.98f, 0.24f), 0.235f, 0.235f, Rubber, 22);
                b.Cyl(P(0.98f, s * 0.97f, 0.24f), P(0.98f, s * 0.995f, 0.24f), 0.12f, 0.1f, Steel, 14, Dark);
            }
            return gunship = b.Build("GunshipBody");
        }

        // baling-baling berujung merah (ujungnya menyapu ke belakang) dengan kubah radar di puncaknya
        public static Mesh GunshipRotor()
        {
            if (gunRotor) return gunRotor;
            var b = new MB();
            b.Cyl(P(0f, 0f, -0.1f), P(0f, 0f, 0.16f), 0.2f, 0.15f, Steel, 20);
            b.Ball(P(0f, 0f, 0.33f), new Vector3(0.44f, 0.44f, 0.17f), Slate, 26);
            b.Cyl(P(0f, 0f, 0.315f), P(0f, 0f, 0.345f), 0.447f, 0.447f, SlateD, 30);
            b.Cyl(P(0f, 0f, 0.49f), P(0f, 0f, 0.515f), 0.08f, 0.06f, Dark, 14);
            for (int i = 0; i < 4; i++)
            {
                b.m = Matrix4x4.Rotate(Quaternion.Euler(0, 0, i * 90f));
                b.Cyl(P(0.12f, 0, 0), P(0.5f, 0, 0.01f), 0.085f, 0.07f, Steel, 12); b.Cyl(P(0.5f, 0, 0.01f), P(0.78f, 0, 0.02f), 0.075f, 0.05f, SlateD, 12);
                b.Cyl(P(0.2f, 0.14f, -0.2f), P(0.42f, 0.13f, 0.0f), 0.018f, 0.018f, Steel, 8); // batang pengatur sudut bilah
                float[] xs = { 0.62f, 1.0f, 1.9f, 2.9f, RotorR - 0.5f, RotorR - 0.2f, RotorR }, hs = { 0.02f, 0.035f, 0.06f, 0.11f, 0.18f, 0.2f, 0.21f }, y0 = { -0.07f, -0.15f, -0.16f, -0.16f, -0.16f, -0.07f, 0.05f }, y1 = { 0.07f, 0.17f, 0.19f, 0.19f, 0.19f, 0.22f, 0.24f };
                for (int k = 0; k < 6; k++)
                {
                    var c = k >= 4 ? Red : Dark; float a = xs[k], e = xs[k + 1], ha = hs[k], he = hs[k + 1], ma = Mathf.Lerp(y0[k], y1[k], 0.3f), me = Mathf.Lerp(y0[k + 1], y1[k + 1], 0.3f);
                    b.Quad(P(a, y0[k], ha + 0.015f), P(e, y0[k + 1], he + 0.015f), P(e, me, he + 0.035f), P(a, ma, ha + 0.035f), k >= 4 ? c : Steel, false, Vector3.back); // tepi depan logam
                    b.Quad(P(a, ma, ha + 0.035f), P(e, me, he + 0.035f), P(e, y1[k + 1], he - 0.01f), P(a, y1[k], ha - 0.01f), c, false, Vector3.back);
                }
            }
            b.m = Matrix4x4.identity;
            return gunRotor = b.Build("GunshipRotor");
        }

        // senapan serbu di bawah sayap: tabung berisi laras putar
        public static Mesh WingGun()
        {
            if (gunPod) return gunPod;
            var b = new MB();
            b.Cyl(new Vector3(-0.7f, 0, 0), new Vector3(-0.5f, 0, 0), 0.05f, 0.14f, SlateD, 12); b.Cyl(new Vector3(-0.5f, 0, 0), new Vector3(0.35f, 0, 0), 0.14f, 0.14f, SlateD, 12); b.Cyl(new Vector3(0.35f, 0, 0), new Vector3(0.45f, 0, 0), 0.14f, 0.1f, Red, 12);
            Barrels(b, 0.4f, ChinLen, 0.055f);
            return gunPod = b.Build("GunshipWingGun");
        }

        public static Mesh Missile()
        {
            if (missile) return missile;
            var b = new MB();
            b.Cyl(new Vector3(-0.6f, 0, 0), new Vector3(0.35f, 0, 0), 0.09f, 0.09f, Bone, 12); b.Cyl(new Vector3(0.35f, 0, 0), new Vector3(0.6f, 0, 0), 0.09f, 0.015f, Red, 12);
            b.Box(new Vector3(-0.48f, 0, 0), new Vector3(0.2f, 0.42f, 0.025f), SlateD); b.Box(new Vector3(-0.48f, 0, 0), new Vector3(0.2f, 0.025f, 0.42f), SlateD);
            b.Box(new Vector3(0.05f, 0, 0), new Vector3(0.12f, 0.3f, 0.02f), SlateD); b.Box(new Vector3(0.05f, 0, 0), new Vector3(0.12f, 0.02f, 0.3f), SlateD);
            return missile = b.Build("GunshipMissile");
        }
    }
}
