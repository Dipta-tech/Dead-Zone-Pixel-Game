using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Bentuk 3D helikopter penyelamat, dibangun dari kode (tanpa file model). Ruang model: +x hidung, +y sisi kiri,
    // tinggi h = -z (roda menyentuh tanah di h = 0). Catnya di Tools/art/HeliSkin.cs.
    public static partial class HeliModel
    {
        public class MB
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            public Matrix4x4 m = Matrix4x4.identity;

            public int Add(Vector3 p, Vector3 nor, Color col, bool paint = false)
            {
                v.Add(m.MultiplyPoint3x4(p)); n.Add(m.MultiplyVector(nor).normalized); c.Add(col.linear2()); uv.Add(new Vector2(paint ? 1f : 0f, 0f));
                return v.Count - 1;
            }
            public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
            public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Color col, bool paint = false, Vector3 outward = default)
            {
                var nor = Vector3.Cross(b - a, d - a).normalized;
                if (outward != default && Vector3.Dot(nor, outward) < 0) nor = -nor;
                int i = Add(a, nor, col, paint); Add(b, nor, col, paint); Add(d, nor, col, paint); Add(e, nor, col, paint);
                Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
            }

            // kotak; taper = skala sisi +x
            public void Box(Vector3 ce, Vector3 s, Color col, bool paint = false, float taper = 1f)
            {
                var h = s * 0.5f;
                var p = new Vector3[8];
                for (int i = 0; i < 8; i++)
                {
                    float k = (i & 1) != 0 ? taper : 1f;
                    p[i] = ce + new Vector3((i & 1) != 0 ? h.x : -h.x, ((i & 2) != 0 ? h.y : -h.y) * k, ((i & 4) != 0 ? h.z : -h.z) * k);
                }
                Quad(p[1], p[3], p[7], p[5], col, paint, Vector3.right); Quad(p[0], p[2], p[6], p[4], col, paint, Vector3.left);
                Quad(p[2], p[3], p[7], p[6], col, paint, Vector3.up); Quad(p[0], p[1], p[5], p[4], col, paint, Vector3.down);
                Quad(p[4], p[5], p[7], p[6], col, paint, Vector3.forward); Quad(p[0], p[1], p[3], p[2], col, paint, Vector3.back);
            }

            public void Cyl(Vector3 a, Vector3 b, float ra, float rb, Color col, int seg = 12, Color? capB = null, bool paint = false)
            {
                var ax = (b - a).normalized;
                var u = Vector3.Cross(ax, Mathf.Abs(ax.z) < 0.9f ? Vector3.forward : Vector3.up).normalized; var w = Vector3.Cross(ax, u);
                int s0 = v.Count;
                for (int i = 0; i <= seg; i++)
                {
                    float an = i * Mathf.PI * 2f / seg; var d = u * Mathf.Cos(an) + w * Mathf.Sin(an);
                    Add(a + d * ra, d, col, paint); Add(b + d * rb, d, col, paint);
                    if (i > 0) { int k = s0 + i * 2; Tri(k - 2, k - 1, k + 1); Tri(k - 2, k + 1, k); }
                }
                for (int e = 0; e < 2; e++)
                {
                    var ce = e == 0 ? a : b; float r = e == 0 ? ra : rb; var nor = e == 0 ? -ax : ax; var cc = e == 1 && capB.HasValue ? capB.Value : col;
                    int c0 = Add(ce, nor, cc);
                    for (int i = 0; i <= seg; i++) { float an = i * Mathf.PI * 2f / seg; Add(ce + (u * Mathf.Cos(an) + w * Mathf.Sin(an)) * r, nor, cc); if (i > 0) Tri(c0, c0 + i, c0 + i + 1); }
                }
            }

            public void Ball(Vector3 ce, Vector3 r, Color col, int seg = 12, bool paint = false)
            {
                int s0 = v.Count, rows = seg / 2 + 1;
                for (int j = 0; j <= rows; j++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / seg, b = -Mathf.PI / 2f + j * Mathf.PI / rows;
                        var d = new Vector3(Mathf.Cos(b) * Mathf.Cos(a), Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b));
                        Add(ce + Vector3.Scale(d, r), new Vector3(d.x / r.x, d.y / r.y, d.z / r.z), col, paint);
                        if (i > 0 && j > 0) { int k = s0 + j * (seg + 1) + i; Tri(k, k - 1, k - seg - 2); Tri(k, k - seg - 2, k - seg - 1); }
                    }
            }

            // badan melengkung dari potongan superelips. s = x, setengah lebar, h bawah, h atas, kekotakan, y tengah
            public void Loft(float[][] s, Color col, bool paint, int seg = 28)
            {
                var pts = new Vector3[s.Length, seg + 1];
                for (int k = 0; k < s.Length; k++)
                    for (int i = 0; i <= seg; i++)
                    {
                        float a = i * Mathf.PI * 2f / seg, e = 2f / s[k][4], ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                        float y = s[k][1] * Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), e) + (s[k].Length > 5 ? s[k][5] : 0f);
                        float h = (s[k][2] + s[k][3]) * 0.5f + (s[k][3] - s[k][2]) * 0.5f * Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), e);
                        pts[k, i] = new Vector3(s[k][0], y, -h);
                    }
                int b0 = v.Count;
                for (int k = 0; k < s.Length; k++)
                    for (int i = 0; i <= seg; i++)
                    {
                        var du = pts[k, i == seg ? 1 : i + 1] - pts[k, i == 0 ? seg - 1 : i - 1];
                        var dv = pts[Mathf.Min(k + 1, s.Length - 1), i] - pts[Mathf.Max(k - 1, 0), i];
                        var nor = Vector3.Cross(du, dv).normalized;
                        var mid = new Vector3(s[k][0], s[k].Length > 5 ? s[k][5] : 0f, -(s[k][2] + s[k][3]) * 0.5f);
                        if (Vector3.Dot(nor, pts[k, i] - mid) < 0) nor = -nor;
                        Add(pts[k, i], nor, col, paint);
                        if (i > 0 && k > 0) { int q = b0 + k * (seg + 1) + i; Tri(q, q - 1, q - seg - 2); Tri(q, q - seg - 2, q - seg - 1); }
                    }
                foreach (int k in new[] { 0, s.Length - 1 })
                {
                    var nor = k == 0 ? Vector3.Normalize(pts[0, 0] - pts[1, 0]).x > 0 ? Vector3.right : Vector3.left : Vector3.left;
                    int c0 = Add(new Vector3(s[k][0], s[k].Length > 5 ? s[k][5] : 0f, -(s[k][2] + s[k][3]) * 0.5f), nor, col, paint);
                    for (int i = 0; i <= seg; i++) { Add(pts[k, i], nor, col, paint); if (i > 0) Tri(c0, c0 + i, c0 + i + 1); }
                }
            }

            public Mesh Build(string name)
            {
                var me = new Mesh { name = name };
                me.SetVertices(v); me.SetNormals(n); me.SetColors(c); me.SetUVs(0, uv); me.SetTriangles(t, 0); me.RecalculateBounds();
                return me;
            }
        }

        static Color linear2(this Color c) { var l = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c; l.a = c.a; return l; }
        static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte); // matte 0 = logam mengilap
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);

        static readonly Color White = new Color(1, 1, 1, 1), Olive = G(104, 114, 78), OliveD = G(70, 78, 54), Steel = G(74, 78, 84, 0.2f), Dark = G(34, 36, 38, 0.5f), Black = G(14, 14, 15),
            Rubber = G(26, 26, 28), Orange = G(226, 112, 30), Yellow = G(232, 186, 48), Skin = G(206, 150, 112), Uniform = G(84, 92, 66), Helmet = G(62, 68, 52, 0.5f);

        static Mesh body, rotor, tail, gun, chin, disc, beam, rocket;
        internal static void ResetStatics() { body = rotor = tail = gun = chin = disc = beam = rocket = null; ResetGunship(); }

        public const float MastH = 2.86f, RotorR = 4.3f;
        public static readonly Vector3 RotorPos = P(0.05f, 0, MastH), TailPos = P(-5.12f, -0.16f, 2.62f), ChinPos = P(1.72f, 0, 0.42f), NosePos = P(2.15f, 0, 0.6f);
        public static Vector3 DoorGunPos(int s) => P(0.16f, s * 1.02f, 1.06f);
        public static Vector3 PodPos(int s) => P(-0.45f, s * 1.62f, 1.22f);
        public const float GunLen = 1.0f, ChinLen = 0.95f;

        public static Mesh Body()
        {
            if (body) return body;
            var b = new MB();
            b.Loft(new[]
            {
                new[] { 2.42f, 0.10f, 0.78f, 0.98f, 2f }, new[] { 2.34f, 0.26f, 0.64f, 1.06f, 2.2f }, new[] { 2.16f, 0.44f, 0.52f, 1.18f, 2.4f },
                new[] { 1.92f, 0.60f, 0.43f, 1.38f, 2.6f }, new[] { 1.62f, 0.73f, 0.38f, 1.72f, 2.9f }, new[] { 1.32f, 0.81f, 0.36f, 2.0f, 3.2f },
                new[] { 1.0f, 0.85f, 0.35f, 2.13f, 3.6f }, new[] { 0.5f, 0.87f, 0.35f, 2.17f, 4f }, new[] { -0.8f, 0.87f, 0.36f, 2.16f, 4f },
                new[] { -1.3f, 0.82f, 0.42f, 2.13f, 3.6f }, new[] { -1.7f, 0.66f, 0.62f, 2.06f, 3.2f }, new[] { -2.1f, 0.46f, 0.92f, 1.97f, 2.8f },
                new[] { -2.6f, 0.31f, 1.18f, 1.89f, 2.6f }, new[] { -3.4f, 0.23f, 1.36f, 1.84f, 2.4f }, new[] { -4.3f, 0.17f, 1.48f, 1.82f, 2.3f }, new[] { -5.0f, 0.11f, 1.58f, 1.82f, 2.2f }
            }, White, true);
            // mesin kembar + rumah transmisi
            foreach (int s in new[] { -1, 1 })
            {
                b.Loft(new[] { new[] { 0.45f, 0.14f, 2.08f, 2.3f, 2.6f, s * 0.42f }, new[] { 0.3f, 0.24f, 2.0f, 2.46f, 2.8f, s * 0.42f }, new[] { -0.9f, 0.26f, 2.0f, 2.48f, 2.8f, s * 0.42f }, new[] { -1.4f, 0.2f, 2.0f, 2.36f, 2.6f, s * 0.44f } }, White, true, 18);
                b.Cyl(P(-1.35f, s * 0.46f, 2.2f), P(-1.72f, s * 0.6f, 2.26f), 0.15f, 0.17f, Dark, 12, Black);          // knalpot
                b.Cyl(P(0.44f, s * 0.42f, 2.2f), P(0.5f, s * 0.42f, 2.2f), 0.13f, 0.11f, Steel, 12, Black);              // lubang udara
            }
            b.Loft(new[] { new[] { 0.75f, 0.1f, 2.1f, 2.2f, 2f }, new[] { 0.5f, 0.2f, 2.05f, 2.42f, 2.4f }, new[] { 0.05f, 0.24f, 2.05f, 2.6f, 2.6f }, new[] { -0.5f, 0.2f, 2.05f, 2.5f, 2.4f }, new[] { -1.5f, 0.1f, 2.0f, 2.16f, 2f } }, White, true, 16);
            b.Cyl(P(0.05f, 0, 2.5f), P(0.05f, 0, MastH), 0.09f, 0.07f, Steel);
            // sirip ekor miring + sayap ekor
            var fin = new[] { P(-4.45f, 0, 1.72f), P(-5.0f, 0, 1.6f), P(-5.5f, 0, 3.02f), P(-5.14f, 0, 3.08f) };
            foreach (int s in new[] { -1, 1 }) b.Quad(fin[0] + Vector3.up * 0.07f * s, fin[1] + Vector3.up * 0.06f * s, fin[2] + Vector3.up * 0.03f * s, fin[3] + Vector3.up * 0.04f * s, White, true, Vector3.up * s);
            for (int i = 0; i < 4; i++) { var p = fin[i]; var q = fin[(i + 1) % 4]; b.Quad(p + Vector3.up * 0.07f, q + Vector3.up * 0.07f, q - Vector3.up * 0.07f, p - Vector3.up * 0.07f, Orange); }
            b.Box(P(-4.72f, 0, 1.72f), new Vector3(0.5f, 2.6f, 0.06f), White, true);
            b.Box(P(-4.95f, 1.3f, 1.8f), new Vector3(0.4f, 0.05f, 0.34f), Orange); b.Box(P(-4.95f, -1.3f, 1.8f), new Vector3(0.4f, 0.05f, 0.34f), Orange);
            // roda & penyangga
            foreach (int s in new[] { -1, 1 })
            {
                b.Cyl(P(0.95f, s * 0.6f, 0.62f), P(1.05f, s * 1.0f, 0.26f), 0.07f, 0.06f, Steel); b.Cyl(P(0.5f, s * 0.7f, 0.5f), P(1.02f, s * 0.96f, 0.28f), 0.045f, 0.045f, Steel);
                b.Cyl(P(1.05f, s * 0.94f, 0.24f), P(1.05f, s * 1.14f, 0.24f), 0.24f, 0.24f, Rubber, 16); b.Cyl(P(1.05f, s * 1.13f, 0.24f), P(1.05f, s * 1.16f, 0.24f), 0.12f, 0.1f, Steel, 10);
                // sayap pendek + tabung roket
                b.Box(P(-0.95f, s * 1.18f, 1.5f), new Vector3(0.42f, 0.95f, 0.09f), Olive); b.Box(P(-0.95f, s * 1.62f, 1.4f), new Vector3(0.22f, 0.07f, 0.2f), Steel);
                b.Cyl(P(-1.5f, s * 1.62f, 1.22f), P(-0.5f, s * 1.62f, 1.22f), 0.17f, 0.2f, OliveD, 14, Dark); b.Cyl(P(-1.72f, s * 1.62f, 1.22f), P(-1.5f, s * 1.62f, 1.22f), 0.1f, 0.17f, Dark, 14);
                for (int i = 0; i < 7; i++) { float a = i * Mathf.PI / 3f, r = i == 6 ? 0f : 0.115f; b.Cyl(P(-0.51f, s * 1.62f + Mathf.Cos(a) * r, 1.22f + Mathf.Sin(a) * r), P(-0.47f, s * 1.62f + Mathf.Cos(a) * r, 1.22f + Mathf.Sin(a) * r), 0.045f, 0.045f, i % 2 == 0 ? Orange : Steel, 8, Black); }
                // penembak pintu: duduk di tepi kabin, helm + kaca helm
                b.Ball(P(-0.1f, s * 0.8f, 1.12f), new Vector3(0.17f, 0.17f, 0.28f), Uniform); b.Ball(P(-0.08f, s * 0.84f, 1.53f), new Vector3(0.14f, 0.14f, 0.15f), Helmet);
                b.Ball(P(0.02f, s * 0.89f, 1.5f), new Vector3(0.07f, 0.08f, 0.07f), Black); b.Ball(P(0f, s * 0.89f, 1.42f), new Vector3(0.07f, 0.07f, 0.05f), Skin);
                b.Cyl(P(-0.1f, s * 0.92f, 1.28f), P(0.14f, s * 1.0f, 1.1f), 0.06f, 0.045f, Uniform); b.Cyl(P(-0.16f, s * 0.8f, 0.9f), P(0.1f, s * 0.98f, 0.82f), 0.085f, 0.07f, Uniform); b.Cyl(P(0.1f, s * 0.98f, 0.82f), P(0.1f, s * 1.02f, 0.5f), 0.065f, 0.06f, Uniform); b.Box(P(0.15f, s * 1.02f, 0.47f), new Vector3(0.22f, 0.1f, 0.09f), Black);
                b.Cyl(P(0.16f, s * 0.86f, 0.7f), P(0.16f, s * 1.02f, 1.0f), 0.035f, 0.035f, Steel);
                b.Cyl(P(0.4f, s * 0.88f, 0.42f), P(-0.6f, s * 0.88f, 0.42f), 0.03f, 0.03f, Yellow); // pijakan
            }
            b.Cyl(P(-3.9f, 0, 1.45f), P(-4.15f, 0, 0.2f), 0.06f, 0.045f, Steel); b.Cyl(P(-4.15f, -0.07f, 0.17f), P(-4.15f, 0.07f, 0.17f), 0.17f, 0.17f, Rubber, 14);
            // antena, bola sensor hidung, lampu sorot
            b.Cyl(P(-2.4f, 0, 1.9f), P(-2.55f, 0, 2.3f), 0.025f, 0.012f, Dark); b.Cyl(P(1.75f, 0.2f, 1.6f), P(2.6f, 0.2f, 1.0f), 0.016f, 0.01f, Dark);
            b.Ball(P(2.2f, 0, 0.6f), new Vector3(0.17f, 0.17f, 0.17f), Dark); b.Ball(P(2.31f, 0, 0.55f), new Vector3(0.09f, 0.1f, 0.09f), G(220, 235, 255));
            b.Ball(P(1.72f, 0, 0.42f), new Vector3(0.2f, 0.2f, 0.14f), Dark);
            return body = b.Build("HeliBody");
        }

        public static Mesh Rotor()
        {
            if (rotor) return rotor;
            var b = new MB();
            b.Cyl(P(0, 0, -0.1f), P(0, 0, 0.1f), 0.2f, 0.16f, Steel, 14); b.Ball(P(0, 0, 0.1f), new Vector3(0.13f, 0.13f, 0.08f), Dark);
            for (int i = 0; i < 4; i++)
            {
                b.m = Matrix4x4.Rotate(Quaternion.Euler(0, 0, i * 90f));
                b.Cyl(P(0.1f, 0, 0), P(0.75f, 0, 0.02f), 0.07f, 0.06f, Steel, 8);
                float[] xs = { 0.6f, 2.4f, RotorR - 0.35f, RotorR }, hs = { 0.02f, 0.08f, 0.2f, 0.22f };
                for (int k = 0; k < 3; k++)
                {
                    var col = k == 2 ? Yellow : Dark; float w0 = -0.13f, w1 = 0.17f;
                    b.Quad(P(xs[k], w0, hs[k] + 0.03f), P(xs[k + 1], w0, hs[k + 1] + 0.03f), P(xs[k + 1], w1, hs[k + 1] - 0.02f), P(xs[k], w1, hs[k] - 0.02f), col, false, Vector3.back);
                }
            }
            b.m = Matrix4x4.identity;
            return rotor = b.Build("HeliRotor");
        }

        public static Mesh TailRotor()
        {
            if (tail) return tail;
            var b = new MB();
            b.Cyl(new Vector3(0, 0.14f, 0), new Vector3(0, -0.06f, 0), 0.08f, 0.07f, Steel, 10);
            for (int i = 0; i < 4; i++)
            {
                b.m = Matrix4x4.Rotate(Quaternion.Euler(0, i * 90f, 0));
                b.Box(new Vector3(0.4f, 0, 0), new Vector3(0.6f, 0.025f, 0.11f), Dark); b.Box(new Vector3(0.75f, 0, 0), new Vector3(0.12f, 0.026f, 0.11f), Orange);
            }
            b.m = Matrix4x4.identity;
            return tail = b.Build("HeliTail");
        }

        static void Barrels(MB b, float x0, float x1, float r)
        {
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; var o = new Vector3(0, Mathf.Cos(a) * r, Mathf.Sin(a) * r); b.Cyl(new Vector3(x0, 0, 0) + o, new Vector3(x1, 0, 0) + o, 0.021f, 0.021f, Steel, 6, Black); }
            b.Cyl(new Vector3(x1 - 0.14f, 0, 0), new Vector3(x1 - 0.08f, 0, 0), r + 0.035f, r + 0.035f, Dark, 12);
        }

        // minigun pintu: menghadap +x, pivot di tengah badan senjata
        public static Mesh DoorGun()
        {
            if (gun) return gun;
            var b = new MB();
            b.Box(new Vector3(0.02f, 0, 0), new Vector3(0.42f, 0.17f, 0.18f), Dark); b.Box(new Vector3(-0.06f, 0, 0.17f), new Vector3(0.24f, 0.22f, 0.18f), OliveD);
            b.Cyl(new Vector3(0.2f, 0, 0), new Vector3(0.36f, 0, 0), 0.1f, 0.09f, Steel); Barrels(b, 0.3f, GunLen, 0.052f);
            b.Box(new Vector3(-0.26f, 0.07f, -0.03f), new Vector3(0.14f, 0.03f, 0.04f), Black); b.Box(new Vector3(-0.26f, -0.07f, -0.03f), new Vector3(0.14f, 0.03f, 0.04f), Black);
            return gun = b.Build("HeliDoorGun");
        }

        public static Mesh ChinGun()
        {
            if (chin) return chin;
            var b = new MB();
            b.Box(new Vector3(0.05f, 0, 0), new Vector3(0.4f, 0.2f, 0.17f), Dark); Barrels(b, 0.2f, ChinLen, 0.055f);
            return chin = b.Build("HeliChinGun");
        }

        public static Mesh Rocket()
        {
            if (rocket) return rocket;
            var b = new MB();
            b.Cyl(new Vector3(-0.3f, 0, 0), new Vector3(0.2f, 0, 0), 0.06f, 0.06f, Steel, 10); b.Cyl(new Vector3(0.2f, 0, 0), new Vector3(0.36f, 0, 0), 0.06f, 0.01f, Orange, 10);
            b.Box(new Vector3(-0.26f, 0, 0), new Vector3(0.12f, 0.24f, 0.02f), OliveD); b.Box(new Vector3(-0.26f, 0, 0), new Vector3(0.12f, 0.02f, 0.24f), OliveD);
            return rocket = b.Build("HeliRocket");
        }

        // piringan kabur bilah: 4 sapuan transparan di belakang tiap bilah
        public static Mesh Disc()
        {
            if (disc) return disc;
            disc = new Mesh { name = "HeliDisc" };
            const int N = 120; float[] r = { 0.5f, 2.0f, RotorR - 0.3f, RotorR };
            float[] k = { 0.25f, 0.8f, 1f, 0.5f };
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i <= N; i++)
                for (int j = 0; j < 4; j++)
                {
                    float a = i * Mathf.PI * 2f / N, ph = Mathf.Repeat(i * 4f / N, 1f); // ph 1 -> tepat di belakang bilah berikutnya
                    float al = (0.03f + 0.26f * Mathf.Pow(ph, 3f)) * k[j];
                    v.Add(new Vector3(Mathf.Cos(a) * r[j], Mathf.Sin(a) * r[j], -0.1f - 0.03f * r[j])); uv.Add(new Vector2(0.5f, 0.5f));
                    c.Add(j >= 2 ? new Color(0.42f, 0.38f, 0.22f, al * 0.8f) : new Color(0.16f, 0.18f, 0.21f, al));
                    if (i > 0 && j > 0) { int q = i * 4 + j; t.Add(q); t.Add(q - 1); t.Add(q - 5); t.Add(q); t.Add(q - 5); t.Add(q - 4); }
                }
            disc.SetVertices(v); disc.SetColors(c); disc.SetUVs(0, uv); disc.SetTriangles(t, 0); disc.RecalculateBounds();
            return disc;
        }

        // kerucut sorot lampu cari: pangkal di z = 0, melebar jadi radius 1 di z = 1
        public static Mesh Beam()
        {
            if (beam) return beam;
            beam = new Mesh { name = "HeliBeam" };
            const int N = 28; var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); var uv = new List<Vector2>();
            for (int i = 0; i <= N; i++)
                for (int j = 0; j < 3; j++)
                {
                    float a = i * Mathf.PI * 2f / N, z = j * 0.5f, r = Mathf.Lerp(0.07f, 1f, z);
                    v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z)); uv.Add(new Vector2(0.5f, 0.5f));
                    c.Add(new Color(0.8f, 0.9f, 1f, j == 0 ? 0.16f : j == 1 ? 0.05f : 0f));
                    if (i > 0 && j > 0) { int q = i * 3 + j; t.Add(q); t.Add(q - 1); t.Add(q - 4); t.Add(q); t.Add(q - 4); t.Add(q - 3); }
                }
            beam.SetVertices(v); beam.SetColors(c); beam.SetUVs(0, uv); beam.SetTriangles(t, 0); beam.RecalculateBounds();
            return beam;
        }
    }
}
