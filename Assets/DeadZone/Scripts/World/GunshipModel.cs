using UnityEngine;

namespace DeadZone
{
    // Helikopter serbu bantuan udara (AirStrike.cs): badan ramping abu-abu baja dengan kokpit bertingkat dua kursi depan-belakang,
    // mesin kembar di samping, sayap pendek berisi rudal & senapan, bola sensor di hidung, dan kubah radar di atas baling-baling.
    // Ruang model & alat bangunnya sama dengan helikopter penyelamat (HeliModel), tapi tanpa tekstur: warnanya langsung di mesh.
    public static partial class HeliModel
    {
        static readonly Color Slate = G(122, 132, 138), SlateD = G(78, 87, 93), Belly = G(48, 53, 57), Glass = G(26, 46, 60, 0f), Red = G(200, 46, 34), Bone = G(214, 210, 196);
        static readonly int[] Sides = { -1, 1 };
        static Mesh gunship, gunRotor, gunPod, missile;
        static void ResetGunship() { gunship = gunRotor = gunPod = missile = null; }

        public const float GunMastH = 2.96f;
        public static readonly Vector3 GunRotorPos = P(0.0f, 0f, GunMastH), GunTailPos = P(-5.42f, -0.2f, 2.72f), GunChinPos = P(1.5f, 0f, 0.36f);
        public static Vector3 WingGunPos(int s) => P(0.1f, s * 1.0f, 0.98f);
        public static Vector3 MissilePos(int s) => P(0.4f, s * 1.75f, 1.02f);

        public static Mesh Gunship()
        {
            if (gunship) return gunship;
            var b = new MB();
            // badan ramping lalu ekor panjang
            b.Loft(new[] { new[] { 2.62f, 0.12f, 0.74f, 0.98f, 2.2f }, new[] { 2.45f, 0.26f, 0.62f, 1.12f, 2.6f }, new[] { 2.0f, 0.36f, 0.54f, 1.24f, 3.0f }, new[] { 1.3f, 0.42f, 0.48f, 1.38f, 3.4f }, new[] { 0.6f, 0.46f, 0.46f, 1.62f, 3.6f }, new[] { 0.0f, 0.5f, 0.46f, 2.06f, 3.6f }, new[] { -0.9f, 0.5f, 0.5f, 2.1f, 3.4f }, new[] { -1.5f, 0.4f, 0.74f, 2.0f, 3.0f }, new[] { -2.1f, 0.29f, 1.04f, 1.86f, 2.8f }, new[] { -3.2f, 0.21f, 1.32f, 1.78f, 2.6f }, new[] { -4.4f, 0.15f, 1.5f, 1.76f, 2.4f }, new[] { -5.3f, 0.1f, 1.6f, 1.78f, 2.2f } }, Slate, false, 20);
            // kaca kokpit bertingkat: penembak di depan, pilot lebih tinggi di belakang
            b.Loft(new[] { new[] { 2.02f, 0.1f, 1.16f, 1.26f, 3.0f }, new[] { 1.62f, 0.29f, 1.16f, 1.66f, 3.4f }, new[] { 1.1f, 0.34f, 1.2f, 1.8f, 3.6f }, new[] { 0.98f, 0.34f, 1.2f, 1.78f, 3.6f } }, Glass, false, 12);
            b.Loft(new[] { new[] { 1.02f, 0.2f, 1.5f, 1.8f, 3.0f }, new[] { 0.72f, 0.35f, 1.5f, 2.16f, 3.4f }, new[] { 0.14f, 0.39f, 1.5f, 2.28f, 3.6f }, new[] { 0.02f, 0.38f, 1.5f, 2.22f, 3.4f } }, Glass, false, 12);
            b.Box(P(1.36f, 0f, 1.76f), new Vector3(0.06f, 0.5f, 0.06f), SlateD);
            b.Box(P(0.44f, 0f, 2.24f), new Vector3(0.06f, 0.56f, 0.06f), SlateD);
            b.Box(P(1.0f, 0f, 1.62f), new Vector3(0.07f, 0.74f, 0.42f), SlateD);
            b.Box(P(1.55f, 0f, 1.69f), new Vector3(0.9f, 0.05f, 0.04f), SlateD);
            b.Box(P(0.55f, 0f, 2.23f), new Vector3(0.8f, 0.05f, 0.05f), SlateD);
            // punggung + rumah transmisi + tiang rotor
            b.Loft(new[] { new[] { 0.1f, 0.12f, 1.98f, 2.2f, 2.4f }, new[] { -0.1f, 0.26f, 1.98f, 2.44f, 2.8f }, new[] { -0.7f, 0.28f, 1.98f, 2.46f, 2.8f }, new[] { -1.7f, 0.16f, 1.9f, 2.14f, 2.4f }, new[] { -2.6f, 0.08f, 1.76f, 1.9f, 2.2f } }, SlateD, false, 14);
            b.Cyl(P(0f, 0f, 2.3f), P(0f, 0f, 2.96f), 0.12f, 0.08f, Steel, 12);
            // pita merah di ekor & garis perut gelap
            b.Cyl(P(-3.5f, 0f, 1.565f), P(-3.78f, 0f, 1.585f), 0.262f, 0.25f, Red, 16);
            b.Cyl(P(-3.9f, 0f, 1.59f), P(-4.0f, 0f, 1.6f), 0.235f, 0.23f, Bone, 16);
            b.Box(P(0.25f, 0f, 0.46f), new Vector3(1.9f, 0.7f, 0.08f), Belly);
            // hidung: bola sensor bertumpuk
            b.Cyl(P(2.5f, 0f, 0.5f), P(2.5f, 0f, 0.86f), 0.2f, 0.2f, Dark, 14);
            b.Ball(P(2.62f, 0f, 1.06f), new Vector3(0.18f, 0.2f, 0.14f), Dark, 12);
            b.Ball(P(2.68f, 0.08f, 0.66f), new Vector3(0.08f, 0.07f, 0.08f), Red, 8);
            b.Ball(P(1.5f, 0f, 0.42f), new Vector3(0.24f, 0.24f, 0.14f), Dark, 12);
            // sirip ekor tegak menyapu ke belakang + sayap ekor rendah
            b.Quad(P(-4.6f, 0.06f, 1.7f), P(-5.2f, 0.05f, 1.6f), P(-5.8f, 0.03f, 3.2f), P(-5.36f, 0.03f, 3.26f), Slate, false, Vector3.up);
            b.Quad(P(-4.6f, -0.06f, 1.7f), P(-5.2f, -0.05f, 1.6f), P(-5.8f, -0.03f, 3.2f), P(-5.36f, -0.03f, 3.26f), Slate, false, Vector3.down);
            b.Quad(P(-4.6f, 0.06f, 1.7f), P(-4.6f, -0.06f, 1.7f), P(-5.36f, -0.03f, 3.26f), P(-5.36f, 0.03f, 3.26f), SlateD, false, Vector3.right);
            b.Quad(P(-5.2f, 0.05f, 1.6f), P(-5.2f, -0.05f, 1.6f), P(-5.8f, -0.03f, 3.2f), P(-5.8f, 0.03f, 3.2f), Red, false, Vector3.left);
            b.Box(P(-5.5f, 0f, 3.23f), new Vector3(0.5f, 0.1f, 0.08f), Red);
            b.Box(P(-5.1f, 0f, 1.62f), new Vector3(0.46f, 2.3f, 0.06f), SlateD);
            b.Cyl(P(-5.42f, 0f, 2.72f), P(-5.42f, -0.16f, 2.72f), 0.12f, 0.08f, Steel, 10);
            b.Cyl(P(-4.5f, 0f, 1.5f), P(-4.8f, 0f, 0.62f), 0.05f, 0.04f, Steel, 8);
            b.Cyl(P(-4.8f, -0.06f, 0.58f), P(-4.8f, 0.06f, 0.58f), 0.15f, 0.15f, Rubber, 12);
            foreach (int s in Sides)
            {
                // mesin di samping punggung: mulut depan & knalpot hitam melebar
                b.Loft(new[] { new[] { 0.42f, 0.2f, 1.62f, 2.02f, 2.4f, s * 0.7f }, new[] { 0.2f, 0.26f, 1.54f, 2.12f, 2.6f, s * 0.7f }, new[] { -0.9f, 0.27f, 1.54f, 2.14f, 2.6f, s * 0.7f }, new[] { -1.5f, 0.2f, 1.64f, 2.06f, 2.4f, s * 0.72f } }, Slate, false, 16);
                b.Cyl(P(0.41f, s * 0.7f, 1.82f), P(0.46f, s * 0.7f, 1.82f), 0.17f, 0.15f, Black, 12);
                b.Cyl(P(-1.46f, s * 0.73f, 1.86f), P(-1.86f, s * 0.9f, 1.96f), 0.17f, 0.22f, Dark, 12, Black);
                b.Box(P(-0.4f, s * 0.7f, 2.14f), new Vector3(0.5f, 0.3f, 0.03f), SlateD);
                // sayap pendek bergaris merah
                b.Box(P(-0.25f, s * 1.22f, 1.36f), new Vector3(0.78f, 1.5f, 0.1f), Slate);
                b.Box(P(-0.25f, s * 1.36f, 1.415f), new Vector3(0.8f, 0.12f, 0.02f), Red);
                b.Box(P(-0.2f, s * 1.0f, 1.2f), new Vector3(0.4f, 0.08f, 0.26f), SlateD);
                b.Box(P(-0.2f, s * 1.75f, 1.2f), new Vector3(0.5f, 0.08f, 0.3f), SlateD);
                // empat rudal per sayap
                foreach (int k in Sides)
                {
                    b.Cyl(P(-0.75f, s * 1.75f + k * 0.13f, 1.12f), P(0.25f, s * 1.75f + k * 0.13f, 1.12f), 0.085f, 0.085f, Bone, 10);
                    b.Cyl(P(0.25f, s * 1.75f + k * 0.13f, 1.12f), P(0.42f, s * 1.75f + k * 0.13f, 1.12f), 0.085f, 0.03f, Red, 10);
                    b.Cyl(P(-0.75f, s * 1.75f + k * 0.13f, 0.91f), P(0.25f, s * 1.75f + k * 0.13f, 0.91f), 0.085f, 0.085f, Bone, 10);
                    b.Cyl(P(0.25f, s * 1.75f + k * 0.13f, 0.91f), P(0.42f, s * 1.75f + k * 0.13f, 0.91f), 0.085f, 0.03f, Red, 10);
                    b.Box(P(-0.66f, s * 1.75f + k * 0.13f, 1.01f), new Vector3(0.14f, 0.03f, 0.5f), SlateD);
                }
                // roda pendarat
                b.Cyl(P(0.85f, s * 0.38f, 0.72f), P(0.98f, s * 0.86f, 0.28f), 0.07f, 0.06f, Steel, 8);
                b.Cyl(P(0.98f, s * 0.8f, 0.24f), P(0.98f, s * 0.98f, 0.24f), 0.23f, 0.23f, Rubber, 14);
                b.Box(P(1.0f, s * 0.46f, 0.82f), new Vector3(1.6f, 0.1f, 0.26f), SlateD);
            }
            return gunship = b.Build("GunshipBody");
        }

        // baling-baling berujung merah dengan kubah radar di puncaknya
        public static Mesh GunshipRotor()
        {
            if (gunRotor) return gunRotor;
            var b = new MB();
            b.Cyl(P(0f, 0f, -0.1f), P(0f, 0f, 0.16f), 0.22f, 0.16f, Steel, 14);
            b.Ball(P(0f, 0f, 0.32f), new Vector3(0.46f, 0.46f, 0.18f), SlateD, 14);
            b.Cyl(P(0f, 0f, 0.3f), P(0f, 0f, 0.36f), 0.47f, 0.47f, Bone, 16);
            for (int i = 0; i < 4; i++)
            {
                b.m = Matrix4x4.Rotate(Quaternion.Euler(0, 0, i * 90f));
                b.Cyl(P(0.1f, 0, 0), P(0.75f, 0, 0.02f), 0.08f, 0.06f, Steel, 8);
                float[] xs = { 0.6f, 2.4f, RotorR - 0.45f, RotorR }, hs = { 0.02f, 0.08f, 0.2f, 0.22f };
                for (int k = 0; k < 3; k++)
                    b.Quad(P(xs[k], -0.16f, hs[k] + 0.03f), P(xs[k + 1], -0.16f, hs[k + 1] + 0.03f), P(xs[k + 1], 0.2f, hs[k + 1] - 0.02f), P(xs[k], 0.2f, hs[k] - 0.02f), k == 2 ? Red : Dark, false, Vector3.back);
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
