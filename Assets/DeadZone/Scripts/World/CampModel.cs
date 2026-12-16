using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Kamp survivor (petak 'f' = pagar kawat besi di peta): pagar jaring berkawat silet dengan gerbang ayun terbuka, tenda
    // kanvas, api unggun, karung pasir, peti, drum air, jemuran, lampu gantung. Semua mesh dibangun dari kode (shader DZCar).
    public static partial class CampModel
    {
        static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte);
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color Mul(Color c, float k) { c.r *= k; c.g *= k; c.b *= k; return c; }
        static readonly Color Galv = G(138, 144, 150, 0.35f), Steel = G(74, 78, 84, 0.5f), Olive = G(86, 94, 58), Sand = G(158, 138, 100), Navy = G(58, 78, 104), Rust = G(122, 74, 46), Wood = G(112, 78, 48), WoodD = G(74, 50, 32),
            Bark = G(66, 46, 32), Cut = G(176, 132, 84), Sack = G(146, 128, 92), Rope = G(176, 160, 122), Black = G(20, 20, 22), Crate = G(88, 98, 60), White = G(214, 208, 190);
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        internal static void ResetStatics() { cache.Clear(); ResetMassacre(); }

        static Mesh Get(string key, Action<MB> make)
        {
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); make(b); CarModel.Weld(b); return cache[key] = StreetModel.Build(b, key);
        }
        static Transform Put(Transform root, string name, Mesh me, Vector2 pos, float rot = 0f)
        {
            var go = new GameObject(name).transform; go.SetParent(root, false); go.position = pos; go.rotation = Quaternion.Euler(0, 0, rot);
            CarModel.Part(go, "model", me, CarModel.Mat, Order.Wall + 1);
            CarModel.Part(go, "shadow", me, CarModel.ShadowMat, Order.Blood + 1);
            return go;
        }
        static void Solid(Transform t, Vector2 size, int layer, Vector2 off = default)
        {
            t.gameObject.layer = layer;
            t.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var bc = t.gameObject.AddComponent<BoxCollider2D>(); bc.size = size; bc.offset = off;
        }

        // ------------------------------------------------------------ alat
        static void Tube(MB b, Vector3 a, Vector3 e, float r, Color c, int seg = 8, float r2 = -1f) => CarModel.Cyl(b, a, e, r, r2 < 0f ? r : r2, c, seg);

        // lembaran kain: f(u, v) -> titik; normal halus dari lengkungannya, warna sedikit belang & kotor di tepi bawah
        static void Sheet(MB b, Func<float, float, Vector3> f, int nx, int ny, Color c, int seed, float dirt = 0.35f)
        {
            int s0 = b.v.Count; const float e = 0.02f;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float u = i / (float)nx, v = j / (float)ny;
                    var du = f(Mathf.Min(1f, u + e), v) - f(Mathf.Max(0f, u - e), v); var dv = f(u, Mathf.Min(1f, v + e)) - f(u, Mathf.Max(0f, v - e));
                    float n = Mathf.PerlinNoise(u * 5f + seed, v * 5f + seed * 0.7f), m = Mathf.PerlinNoise(u * 17f + seed * 3f, v * 14f);
                    var q = Color.Lerp(Mul(c, 0.78f + 0.30f * n + 0.12f * (m - 0.5f)), G(58, 48, 36), dirt * Mathf.Clamp01(1f - v * 3.2f) * (0.5f + n)); q.a = 1f;
                    b.Add(f(u, v), Vector3.Cross(du, dv).normalized, q);
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++) { int a = s0 + j * (nx + 1) + i; b.Tri(a, a + 1, a + nx + 2); b.Tri(a, a + nx + 2, a + nx + 1); }
        }
        static void Peg(MB b, Vector3 from, Vector2 to)
        {
            Tube(b, from, P(to.x, to.y, 0.04f), 0.011f, Rope, 4); Tube(b, P(to.x, to.y, 0f), P(to.x * 1.01f, to.y * 1.01f, 0.16f), 0.018f, Steel, 5);
        }

        // tenda kanvas model pelana: mulut menghadap -y (ke kamera), tutupnya tersibak, di dalam ada kantong tidur
        static Mesh Tent(int kind) => Get("Tent" + kind, b =>
        {
            const float w = 1.72f, d = 1.35f, h = 1.95f; var c = kind == 0 ? Olive : kind == 1 ? Sand : Navy; var rnd = new System.Random(50 + kind);
            foreach (int sd in new[] { -1, 1 })
            {
                float s = sd, ph = (float)rnd.NextDouble() * 6f;
                // sisi atap: dari tanah naik ke bubungan, kain mencekung di antara tali
                Sheet(b, (u, v) =>
                {
                    float y = Mathf.Lerp(-d, d, u), ridge = h - 0.10f * Mathf.Sin(u * Mathf.PI), k = 1f - v;
                    float sag = 0.11f * Mathf.Sin(v * Mathf.PI) * (0.75f + 0.25f * Mathf.Sin(u * 9f + ph)) + 0.015f * Mathf.Sin(u * 31f + v * 7f + ph);
                    return P(s * (w * k + 0.03f - sag * 0.8f), y * (1f + 0.04f * k), 0.02f + v * (ridge - 0.02f) - sag * 0.35f);
                }, 18, 12, c, 3 + kind * 5 + sd);
                // daun pintu tersibak ke samping
                Sheet(b, (u, v) =>
                {
                    float k = 1f - v, x = s * (w * k * Mathf.Lerp(0.97f, 0.42f + 0.28f * v, u)), fold = 0.06f * Mathf.Sin(u * 14f);
                    return P(x, -d - 0.02f - 0.13f * u * k - fold * k, 0.02f + v * (h - 0.16f));
                }, 12, 10, Mul(c, 0.92f), 9 + kind + sd);
                for (int i = 0; i < 3; i++) { float y = Mathf.Lerp(-d * 0.9f, d * 0.9f, i / 2f); Peg(b, P(s * w * 0.62f, y, h * 0.38f), new Vector2(s * (w + 0.36f), y * 1.06f)); }
                Tube(b, P(s * w * 0.98f, -d - 0.02f, 0.02f), P(0, -d - 0.02f, h), 0.016f, WoodD, 5);
            }
            // dinding belakang & ruang dalam yang gelap
            Sheet(b, (u, v) => P(Mathf.Lerp(-1f, 1f, u) * w * (1f - v), d - 0.03f, 0.02f + v * (h - 0.06f)), 6, 6, Mul(c, 0.55f), 40 + kind);
            Tube(b, P(0, -d - 0.05f, 0f), P(0, -d - 0.05f, h + 0.12f), 0.035f, WoodD); Tube(b, P(0, d, 0f), P(0, d, h + 0.12f), 0.035f, WoodD); Tube(b, P(0, -d - 0.16f, h), P(0, d + 0.12f, h), 0.026f, WoodD, 6);
            Peg(b, P(0, -d - 0.05f, h + 0.08f), new Vector2(0.02f, -d - 0.95f)); Peg(b, P(0, d, h + 0.08f), new Vector2(0.02f, d + 0.6f));
            CarModel.Box(b, P(0, 0, 0.02f), new Vector3(w * 1.8f, d * 2f, 0.03f), G(52, 48, 40));
            foreach (int sd in new[] { -1, 1 }) // kantong tidur bergaris + bantal
            {
                var q = sd < 0 ? G(134, 52, 40) : G(52, 84, 96); CarModel.Ball(b, P(sd * 0.62f, -0.15f, 0.10f), new Vector3(0.30f, 0.98f, 0.11f), q, 0f, 14);
                for (int i = 0; i < 5; i++) CarModel.Ball(b, P(sd * 0.62f, -0.85f + i * 0.32f, 0.115f), new Vector3(0.305f, 0.03f, 0.112f), Mul(q, 0.6f));
                CarModel.Ball(b, P(sd * 0.62f, 0.78f, 0.17f), new Vector3(0.24f, 0.15f, 0.09f), White);
            }
            if (kind != 1) return;
            foreach (int s in new[] { -1, 1 }) // palang merah di kedua sisi atap: tenda medis
            {
                var m0 = P(s * 0.80f, -0.1f, 1.02f); var up = new Vector3(-s * 0.66f, 0, -0.75f).normalized; var nr = new Vector3(s * 0.75f, 0, -0.66f).normalized * 0.05f; var al = Vector3.up;
                void Patch(float a, float e, float k, Color q) => b.Quad(m0 + nr * k - al * a - up * e, m0 + nr * k + al * a - up * e, m0 + nr * k + al * a + up * e, m0 + nr * k - al * a + up * e, q, false, nr);
                Patch(0.36f, 0.36f, 1f, White); Patch(0.27f, 0.09f, 1.3f, G(176, 30, 26)); Patch(0.09f, 0.27f, 1.3f, G(176, 30, 26));
            }
        });

        static Mesh Campfire() => Get("Campfire", b =>
        {
            for (int i = 0; i < 13; i++)
            {
                float a = i * Mathf.PI * 2f / 13f, r = 0.60f + 0.03f * Mathf.Sin(i * 5f);
                CarModel.Ball(b, P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.08f), new Vector3(0.155f, 0.13f, 0.125f + 0.02f * Mathf.Sin(i * 2.3f)), Mul(G(96, 92, 88), 0.85f + 0.25f * Mathf.Sin(i * 3.7f)), 0f, 9);
            }
            CarModel.Cyl(b, P(0, 0, 0.005f), P(0, 0, 0.04f), 0.56f, 0.50f, G(26, 22, 20), 18);
            for (int i = 0; i < 7; i++) // kayu bakar disusun kerucut, ujungnya hangus
            {
                float a = i * Mathf.PI * 2f / 7f + 0.2f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                var lo = d * 0.46f + P(0, 0, 0.07f); var hi = d * -0.04f + P(0, 0, 0.60f + 0.05f * (i % 3)); var mid = Vector3.Lerp(lo, hi, 0.5f);
                Tube(b, lo, mid, 0.06f, Bark, 8, 0.052f); Tube(b, mid, hi, 0.052f, Black, 8, 0.036f); CarModel.Cyl(b, lo - (hi - lo).normalized * 0.01f, lo, 0.056f, 0.06f, Cut, 8);
            }
            for (int i = 0; i < 12; i++) { float a = i * 2.4f, r = 0.07f + 0.028f * i; CarModel.Ball(b, P(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.055f), new Vector3(0.055f, 0.05f, 0.035f), new Color(1.8f, 0.42f + 0.05f * (i % 4), 0.08f), 3f, 6); } // bara
            foreach (int s in new[] { -1, 1 })
            {
                Tube(b, P(s * 0.80f, 0, 0), P(s * 0.78f, 0, 1.12f), 0.026f, Steel, 6);
                Tube(b, P(s * 0.78f, 0, 1.10f), P(s * 0.71f, 0, 1.24f), 0.02f, Steel, 5); Tube(b, P(s * 0.78f, 0, 1.10f), P(s * 0.86f, 0, 1.24f), 0.02f, Steel, 5);
            }
            Tube(b, P(-0.95f, 0, 1.15f), P(0.95f, 0, 1.15f), 0.02f, Steel, 6); Tube(b, P(0.12f, 0, 1.15f), P(0.12f, 0, 0.98f), 0.008f, Steel, 4); // panci digantung di atas api
            CarModel.Cyl(b, P(0.12f, 0, 0.70f), P(0.12f, 0, 0.93f), 0.15f, 0.165f, G(44, 46, 50, 0.3f), 14); CarModel.Cyl(b, P(0.12f, 0, 0.93f), P(0.12f, 0, 0.95f), 0.178f, 0.178f, G(92, 96, 102, 0.2f), 14, G(86, 48, 26));
        });

        static Mesh Log() => Get("Log", b =>
        {
            const int N = 9; var prev = P(-0.78f, 0, 0.17f);
            for (int i = 1; i <= N; i++)
            {
                var p = P(-0.78f + 1.56f * i / N, 0.02f * Mathf.Sin(i * 1.3f), 0.17f + 0.008f * Mathf.Sin(i * 2.1f));
                CarModel.Cyl(b, prev, p, 0.165f + 0.01f * Mathf.Sin(i * 1.7f), 0.165f + 0.01f * Mathf.Sin((i + 1) * 1.7f), i % 2 == 0 ? Bark : Color.Lerp(Bark, WoodD, 0.6f), 12); prev = p;
            }
            foreach (int s in new[] { -1, 1 }) { CarModel.Cyl(b, P(s * 0.775f, 0, 0.17f), P(s * 0.79f, 0, 0.17f), 0.15f, 0.145f, Cut, 14); CarModel.Cyl(b, P(s * 0.79f, 0, 0.17f), P(s * 0.793f, 0, 0.17f), 0.08f, 0.075f, Wood, 12); }
            Tube(b, P(0.3f, 0.08f, 0.3f), P(0.42f, 0.14f, 0.42f), 0.03f, Bark, 6, 0.022f);
        });

        // dinding karung pasir bersusun n kolom
        static Mesh Bags(int n, int rows) => Get("Bags" + n + "_" + rows, b =>
        {
            var rnd = new System.Random(n * 7 + rows); float R() => (float)rnd.NextDouble();
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < n - r % 2; i++)
                {
                    var c = P((i - (n - 1) * 0.5f + (r % 2) * 0.5f) * 0.54f, R() * 0.06f - 0.03f, 0.10f + r * 0.165f); var q = Mul(Sack, 0.82f + 0.3f * R());
                    b.m = Matrix4x4.TRS(c, Quaternion.Euler(0, 0, R() * 12f - 6f), Vector3.one);
                    Bag(b, Vector3.zero, new Vector3(0.31f, 0.17f, 0.105f), q, 12); CarModel.Ball(b, P(0.30f, 0, 0), new Vector3(0.05f, 0.06f, 0.04f), Mul(q, 0.8f), 0f, 6);
                }
            b.m = Matrix4x4.identity;
        });

        static void CrateAt(MB b, Vector3 c, Vector3 s, Color col)
        {
            WoodBox(b, c, s, Mul(col, 0.82f));
            foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) WoodBox(b, c + new Vector3(x * s.x * 0.5f, y * s.y * 0.5f, 0), new Vector3(0.06f, 0.06f, s.z + 0.02f), col);
            foreach (int y in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) WoodBox(b, c + new Vector3(0, y * s.y * 0.5f, z * s.z * 0.46f), new Vector3(s.x, 0.05f, 0.07f), col);
            for (int i = 0; i < 5; i++) WoodBox(b, c + new Vector3((i - 2) * s.x / 5f, 0, -s.z * 0.5f), new Vector3(s.x / 5f - 0.015f, s.y, 0.025f), i % 2 == 0 ? col : Mul(col, 0.9f));
            CarModel.Box(b, c + new Vector3(0, -s.y * 0.5f - 0.012f, 0), new Vector3(0.16f, 0.02f, 0.09f), Steel);
        }
        static Mesh Supplies() => Get("Supplies", b =>
        {
            CrateAt(b, P(-0.42f, 0.18f, 0.30f), new Vector3(0.95f, 0.7f, 0.56f), Crate); CrateAt(b, P(0.58f, 0.22f, 0.26f), new Vector3(0.8f, 0.62f, 0.48f), Wood); CrateAt(b, P(-0.30f, 0.2f, 0.80f), new Vector3(0.74f, 0.56f, 0.40f), Wood);
            CarModel.Cyl(b, P(0.42f, 0.2f, 0.5f), P(0.42f, 0.2f, 0.78f), 0.13f, 0.13f, G(58, 92, 130), 12); CarModel.Cyl(b, P(0.42f, 0.2f, 0.78f), P(0.42f, 0.2f, 0.86f), 0.06f, 0.05f, White, 10); // galon air
            for (int i = 0; i < 4; i++) { float x = 0.68f + (i % 2) * 0.13f, y = 0.12f + (i / 2) * 0.14f; CarModel.Cyl(b, P(x, y, 0.5f), P(x, y, 0.64f), 0.052f, 0.052f, i % 2 == 0 ? G(160, 60, 42) : G(184, 176, 160, 0.3f), 9); } // kaleng
            for (int i = 0; i < 2; i++) { float y = -0.32f + i * 0.5f; CarModel.Box(b, P(-1.0f, y, 0.23f), new Vector3(0.16f, 0.34f, 0.42f), G(150, 34, 28)); CarModel.Box(b, P(-1.0f, y, 0.46f), new Vector3(0.05f, 0.2f, 0.05f), G(110, 24, 20)); } // jeriken
            Worn(b, 21, G(150, 34, 28), G(110, 24, 20), Steel);
        });
        static Mesh Drum(int kind) => Get("CampDrum" + kind, b =>
        {
            var c = kind == 0 ? G(52, 84, 112, 0.6f) : G(120, 66, 40, 0.8f); var lid = kind == 0 ? G(24, 40, 48, 0.1f) : G(92, 54, 36, 0.8f);
            CarModel.Cyl(b, P(0, 0, 0.02f), P(0, 0, 0.92f), 0.30f, 0.30f, c, 18, lid);
            foreach (float h in new[] { 0.03f, 0.32f, 0.62f, 0.92f }) CarModel.Cyl(b, P(0, 0, h - 0.02f), P(0, 0, h + 0.02f), 0.316f, 0.316f, Mul(c, 0.8f), 18, h > 0.9f ? lid : (Color?)null);
            Worn(b, 3 + kind * 9, c, Mul(c, 0.8f), lid); // cat mengelupas & berkarat
        });

        // papan nama dari bilah kayu di samping gerbang
        // rel baja gerbang geser di tanah + roda pemandu
        static Mesh Rail(float len) => Get("GateRail" + len, b =>
        {
            CarModel.Box(b, P(0, 0, 0.015f), new Vector3(len, 0.16f, 0.03f), G(96, 96, 92));
            Tube(b, P(-len * 0.5f, 0, 0.05f), P(len * 0.5f, 0, 0.05f), 0.025f, Steel, 6);
        });
        // kotak motor gerbang + tiang lampu putar kuning
        static Mesh GateMotor() => Get("GateMotor", b =>
        {
            CarModel.Box(b, P(0, 0, 0.25f), new Vector3(0.42f, 0.32f, 0.5f), G(70, 76, 82, 0.5f));
            CarModel.Box(b, P(0, -0.165f, 0.32f), new Vector3(0.3f, 0.01f, 0.18f), G(226, 178, 52));
            Tube(b, P(0, 0, 0.5f), P(0, 0, 0.62f), 0.05f, Steel, 8);
            CarModel.Cyl(b, P(0, 0, 0.62f), P(0, 0, 0.76f), 0.075f, 0.06f, G(255, 160, 40, 0f), 10);
        });

        static Mesh Sign() => Sign("KAMP", "SURVIVOR");
        // papan kayu bertiang dua (gaya papan kamp survivor), dua baris tulisan
        internal static Mesh Sign(string top, string bottom) => Get("Sign" + top + bottom, b =>
        {
            foreach (int s in new[] { -1, 1 }) Tube(b, P(s * 0.92f, 0.04f, 0), P(s * 0.90f, 0.04f, 1.95f), 0.045f, WoodD, 7);
            for (int i = 0; i < 4; i++) WoodBox(b, P(0.03f * Mathf.Sin(i * 2.1f), -0.03f, 1.12f + i * 0.215f), new Vector3(2.14f - 0.07f * (i % 3), 0.05f, 0.20f), i % 2 == 0 ? Wood : Color.Lerp(Wood, WoodD, 0.45f));
            CarModel.Text(b, top, P(0, -0.062f, 1.64f), Vector3.right, Vector3.back, 0.068f, White); CarModel.Text(b, bottom, P(0, -0.062f, 1.25f), Vector3.right, Vector3.back, 0.052f, G(226, 178, 52));
        });

        // panel pagar kawat besi sepanjang len: tiang besi, jaring, kawat duri, gulungan silet di puncak dan di kaki luar
        static Mesh Fence(float len, int seed) => Get("CampFence" + len + "_" + seed, b =>
        {
            const float H = 1.62f; int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f)); float bay = len / n, x0 = -len * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + i * bay; CarModel.Cyl(b, P(x, 0, 0), P(x, 0, 0.09f), 0.15f, 0.12f, G(112, 110, 104), 10);
                Tube(b, P(x, 0, 0.05f), P(x, 0, H + 0.05f), 0.042f, i % 3 == 1 ? Rust : Steel); Tube(b, P(x, 0, H), P(x, -0.30f, H + 0.36f), 0.028f, Steel, 6); // lengan miring ke luar
                if (i % 2 == 0) Tube(b, P(x, 0.02f, H * 0.72f), P(x, 0.62f, 0.02f), 0.025f, Steel, 6);
            }
            Tube(b, P(x0, 0, H), P(-x0, 0, H), 0.024f, Steel, 6); Tube(b, P(x0, 0, 0.16f), P(-x0, 0, 0.16f), 0.02f, Steel, 6);
            StreetModel.Netting(b, x0, -x0, 0.17f, H - 0.02f, 0f, 0.17f);
            for (int k = 0; k < 3; k++)
            {
                float q = Mathf.Lerp(0.3f, 1f, k / 2f);
                for (int i = 0; i < n; i++) StreetModel.BarbedLine(b, P(x0 + i * bay, -0.30f * q, H + 0.36f * q), P(x0 + (i + 1) * bay, -0.30f * q, H + 0.36f * q));
            }
            StreetModel.Coil(b, x0 + 0.05f, -x0 - 0.05f, -0.02f, H + 0.24f, 0.22f, 0.20f, seed); StreetModel.Coil(b, x0 + 0.05f, -x0 - 0.05f, -0.46f, 0.33f, 0.32f, 0.26f, seed + 7);
            // tambalan seng berkarat di beberapa ruas
            var rnd = new System.Random(seed);
            for (int i = 0; i < n; i++)
            {
                if (rnd.NextDouble() > 0.45) continue; float x = x0 + (i + 0.5f) * bay, w = bay * 0.8f;
                for (int k = 0; k < 12; k++) CarModel.Box(b, P(x - w * 0.5f + (k + 0.5f) * w / 12f, 0.045f + (k % 2) * 0.02f, 0.46f), new Vector3(w / 12f + 0.005f, 0.018f, k % 5 == 0 ? 0.73f : 0.78f), k % 4 == 0 ? Rust : Color.Lerp(Galv, Rust, 0.25f + 0.2f * (k % 3)));
            }
        });

        static Mesh Clothesline(float len) => Get("Clothes" + len, b =>
        {
            foreach (int s in new[] { -1, 1 }) { Tube(b, P(s * len * 0.5f, 0, 0), P(s * len * 0.5f, 0, 1.75f), 0.035f, WoodD, 7); Tube(b, P(s * len * 0.5f, -0.2f, 1.66f), P(s * len * 0.5f, 0.2f, 1.66f), 0.022f, WoodD, 5); }
            Tube(b, P(-len * 0.5f, 0, 1.68f), P(0, 0, 1.60f), 0.009f, Rope, 4); Tube(b, P(0, 0, 1.60f), P(len * 0.5f, 0, 1.68f), 0.009f, Rope, 4);
            var cs = new[] { G(120, 56, 48), G(176, 172, 160), G(70, 92, 112), G(96, 106, 70) };
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * len * 0.21f, hw = 0.16f + 0.05f * (i % 2), lo = 0.95f + 0.12f * (i % 3), ph = i;
                Sheet(b, (u, v) => P(x + Mathf.Lerp(-hw, hw, u), 0.03f * Mathf.Sin(u * 9f + ph) * (1f - v), Mathf.Lerp(lo, 1.61f, v)), 6, 5, cs[i], 60 + i, 0.15f);
            }
        });

        const int WireN = 24;
        static float Droop(float u) => 0.34f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));
        static Mesh Wire(float w) => Get("CampWire" + w, b =>
        {
            Vector3 Q(int i) => P((i / (float)WireN - 0.5f) * w, 0, 2.35f - Droop(i / (float)WireN));
            for (int i = 0; i < WireN; i++) Tube(b, Q(i), Q(i + 1), 0.012f, Black, 4);
            for (int i = 0; i <= 3; i++) { float x = (i / 3f - 0.5f) * w; Tube(b, P(x, 0, 0), P(x, 0, 2.4f), 0.04f, WoodD, 7); }
        });

        // ------------------------------------------------------------ pasang ke peta
        static Vector2 fire;
        static readonly Vector2[] tents = new Vector2[3];

        // Dipanggil sebelum properti kota disebar: kunci petak tenda, api, dan peti supaya tidak ditimpa mobil/puing.
        public static bool Plan(Level lv)
        {
            lv.camp = default; int x0 = int.MaxValue, x1 = -1, fy = -1;
            for (int x = 0; x < lv.W; x++) for (int y = 0; y < lv.H; y++) if (lv.grid[x, y] == 'f') { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); fy = y; }
            if (fy < 0) return false;
            int mid = (x0 + x1) / 2, top = fy + 1; while (top < lv.H && lv.At(mid, top) != '%' && lv.At(mid, top) != '#') top++;
            lv.camp = Rect.MinMaxRect(x0, fy, x1 + 1, top); float cx = (x0 + x1 + 1) * 0.5f;
            fire = new Vector2(cx + 6.6f, fy + 3.3f); // di samping, supaya jalan dari gerbang ke survivor lega
            void Lock(float ax, float ay, float w, float h)
            {
                for (int x = Mathf.FloorToInt(ax); x < Mathf.CeilToInt(ax + w); x++) for (int y = Mathf.FloorToInt(ay); y < Mathf.CeilToInt(ay + h); y++) if (lv.At(x, y) == '.') lv.grid[x, y] = 'c';
            }
            for (int i = 0; i < 3; i++) { tents[i] = new Vector2(Mathf.Round(cx + (i - 1) * 6.9f), top - 1.55f); Lock(tents[i].x - 2f, top - 3f, 4f, 3f); }
            Lock(fire.x - 1f, fire.y - 1f, 2f, 2f); Lock(x0 + 2f, fy + 4f, 2f, 1f);
            return true;
        }

        public static void Build(Level lv, Transform parent)
        {
            var root = new GameObject("SurvivorCamp").transform; root.SetParent(parent, false);
            var c = lv.camp; int fy = (int)c.yMin;
            // ---- pagar: deretan petak 'f' yang bersambung = satu bentang
            var ends = new List<Vector2>();
            for (int x = (int)c.xMin; x < c.xMax; x++)
            {
                if (lv.At(x, fy) != 'f') continue;
                int a = x; while (lv.At(x, fy) == 'f') x++;
                float len = x - a; var t = Put(root, "BarbedFence", Fence(len, 11 + a % 5), new Vector2(a + len * 0.5f, fy + 0.5f));
                Solid(t, new Vector2(len, 0.5f), Layers.Fence); ends.Add(new Vector2(a, x));
            }
            // ---- gerbang GESER dua daun di celah pagar (rel di tanah, motor & lampu putar kuning) + karung pasir & papan nama di luar
            if (ends.Count > 1)
            {
                float gl = ends[0].y, gr = ends[1].x; int leaf = Mathf.Clamp(Mathf.CeilToInt((gr - gl) * 0.5f), 1, 3);
                float gy = fy + 0.95f; // rel tepat di balik pagar (sisi dalam kamp), daun bergeser di belakang panel pagar
                var gate = new GameObject("CampSlideGate").AddComponent<CampSlideGate>(); gate.transform.SetParent(root, false);
                gate.center = new Vector2((gl + gr) * 0.5f, fy + 0.5f);
                float railL = gl - leaf - 0.4f, railR = gr + leaf + 0.4f;
                Put(root, "GateRail", Rail(railR - railL), new Vector2((railL + railR) * 0.5f, gy));
                foreach (int s in new[] { -1, 1 })
                {
                    var t = Put(root, "CampGate", StreetModel.Leaf(DoorKind.Auto, leaf, s > 0), new Vector2(s < 0 ? gl : gr, gy), 0f);
                    t.gameObject.layer = Layers.Fence;
                    var rb = t.gameObject.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
                    var bc = t.gameObject.AddComponent<BoxCollider2D>(); bc.size = new Vector2(leaf, 0.2f); bc.offset = new Vector2(s < 0 ? leaf * 0.5f : -leaf * 0.5f, 0f);
                    gate.Add(t, s < 0 ? -leaf - 0.1f : leaf + 0.1f);
                    Put(root, "Sandbags", Bags(4, 4), new Vector2(s < 0 ? gl - 1.3f : gr + 1.3f, fy - 0.75f), s * 4f);
                    Put(root, "Sandbags", Bags(2, 3), new Vector2(s < 0 ? gl - 0.8f : gr + 0.8f, fy - 1.2f), s * 62f);
                }
                Put(root, "CampSign", Sign(), new Vector2(gl - 3.9f, fy - 0.45f), 2f);
                // celah tengah yang tidak tertutup daun gerbang: tanggul karung pasir (2 lapis), sisi kiri-kanan tetap jalan masuk
                float mid = (gr - gl) - 2f * leaf;
                if (mid > 0.3f)
                {
                    float mx = (gl + gr) * 0.5f;
                    Solid(Put(root, "Sandbags", Bags(4, 4), new Vector2(mx, fy + 0.45f), 0f), new Vector2(mid + 0.1f, 0.5f), Layers.Fence);
                    Put(root, "Sandbags", Bags(2, 3), new Vector2(mx + 0.35f, fy + 0.0f), 8f); // karung tambahan di depannya
                    for (int x = Mathf.FloorToInt(mx - mid * 0.5f + 0.05f); x < mx + mid * 0.5f - 0.05f; x++) if (lv.At(x, fy) == '.') lv.grid[x, fy] = 'c';
                }
                Put(root, "GateMotor", GateMotor(), new Vector2(railR + 0.3f, gy + 0.1f));
                gate.lamp = LightKit.Make("GateLamp", root, Light2D.LightType.Point); gate.lamp.transform.position = new Vector2(railR + 0.3f, gy - 0.4f);
                gate.lamp.color = new Color(1f, 0.62f, 0.12f); gate.lamp.pointLightOuterRadius = 3.2f; gate.lamp.intensity = 0f; gate.lamp.falloffIntensity = 0.6f;
            }
            // ---- tenda (dinding bagi peluru & cahaya), api unggun, kursi kayu
            for (int i = 0; i < 3; i++)
            {
                var t = Put(root, "Tent", Tent(i), tents[i], (i - 1) * 2.5f); Solid(t, new Vector2(3.3f, 2.5f), Layers.Wall);
                ShadowKit.Rect(t, new Rect(tents[i].x - 1.25f, tents[i].y - 0.7f, 2.5f, 1.8f));
                var l = LightKit.Make("TentLamp", root, Light2D.LightType.Point); l.transform.position = tents[i] + new Vector2(0f, -1.7f);
                l.color = new Color(1f, 0.74f, 0.4f); l.pointLightOuterRadius = 3.4f; l.intensity = 1.05f; l.falloffIntensity = 0.7f;
            }
            Solid(Put(root, "Campfire", Campfire(), fire), new Vector2(1.2f, 1.0f), Layers.Fence);
            Fire.Create(root, fire + new Vector2(0f, -0.02f), 0.62f, true, true, 0.10f);
            var fl = LightKit.Make("CampfireGlow", root, Light2D.LightType.Point); fl.transform.position = fire + new Vector2(0f, 0.1f); fl.color = new Color(1f, 0.56f, 0.22f); fl.pointLightOuterRadius = 5.6f; fl.pointLightInnerRadius = 0.5f; fl.intensity = 1.35f; fl.falloffIntensity = 0.6f;
            Put(root, "Log", Log(), fire + new Vector2(-1.75f, -0.35f), 68f); Put(root, "Log", Log(), fire + new Vector2(1.75f, -0.35f), -68f); Put(root, "Log", Log(), fire + new Vector2(0.1f, 1.55f), 4f);
            Solid(Put(root, "Supplies", Supplies(), new Vector2(c.xMin + 3.1f, fy + 4.4f)), new Vector2(1.9f, 0.9f), Layers.Fence);
            Put(root, "Drum", Drum(0), new Vector2(c.xMax - 2.4f, fy + 4.6f)); Put(root, "Drum", Drum(1), new Vector2(c.xMax - 3.05f, fy + 4.9f));
            Put(root, "Clothesline", Clothesline(2.2f), new Vector2((tents[0].x + tents[1].x) * 0.5f, fy + 6.9f), 6f);
            // ---- lampu gantung di depan tenda
            float hx0 = c.xMin + 2.4f, hx1 = c.xMax - 2.4f, wy = fy + 5.15f;
            Put(root, "LampWire", Wire(hx1 - hx0), new Vector2((hx0 + hx1) * 0.5f, wy));
            for (int i = 1; i < WireN; i += 2)
            {
                float u = i / (float)WireN; var b = Art.MakeSprite("Bulb", root, Art.SoftGlow, Order.Overhead, Art.Additive);
                b.transform.position = new Vector3(Mathf.Lerp(hx0, hx1, u), wy, -(2.30f - Droop(u))); b.transform.rotation = View.Upright; b.transform.localScale = Vector3.one * 0.42f; b.color = new Color(1f, 0.78f, 0.42f, 0.85f);
            }
            var hl = LightKit.Make("CampGlow", root, Light2D.LightType.Point); hl.transform.position = c.center; hl.color = new Color(1f, 0.72f, 0.42f);
            hl.pointLightOuterRadius = c.width * 0.62f; hl.pointLightInnerRadius = 1f; hl.intensity = 0.85f; hl.falloffIntensity = 0.6f;
        }
    }

    // Setelah survivor ikut bertempur, jalan menuju kartu akses LV 2 dibanjiri zombie: gelombang pembuka lalu terus
    // berdatangan dari sekitar pemain sampai penyergapan di ruang kartu dimulai atau kartunya didapat.
    public class EscortHorde : MonoBehaviour
    {
        float t = 1.8f; int left = Balance.EscortTotal; bool opened;

        public static void Begin()
        {
            if (Level.I && Level.I.camp.width > 1f) new GameObject("EscortHorde").AddComponent<EscortHorde>().transform.SetParent(Level.I.transform, false);
        }

        void Update()
        {
            var pl = Player.I; var ms = Mission.I;
            if (!pl || !ms || Game.I.State != GameState.Playing || pl.Dead) return;
            if (ms.blueKey || left <= 0 || Level.I.massacre.Contains(pl.transform.position)) { Destroy(gameObject); return; }
            foreach (var a in Level.I.ambushes) if (a.triggered && !a.cleared) return; // ruangannya sudah punya gelombang sendiri
            t -= Time.deltaTime; if (t > 0f) return;
            if (!opened)
            {
                opened = true; HUD.I?.Warning(); AudioManager.I.Play("sfx_tank_roar", 0.8f, 0.05f); CameraRig.I?.Shake(0.15f, 0.5f);
                for (int i = 0; i < Balance.EscortBurst; i++) Spawn(pl.transform.position); t = 2f; return;
            }
            t = Random.Range(0.35f, 0.75f); int near = 0;
            foreach (var e in Enemy.Alive) if (e.Active && ((Vector2)(e.transform.position - pl.transform.position)).sqrMagnitude < 24f * 24f) near++;
            // makin sepi makin cepat diisi: survivor ikut menembak, jadi datangnya berkelompok
            for (int i = 0, n = near < Balance.EscortAlive / 2 ? 3 : 1; i < n && near + i < Balance.EscortAlive && left > 0; i++) Spawn(pl.transform.position);
        }

        void Spawn(Vector2 at)
        {
            float r = Random.value; var d = left % 17 == 9 ? Balance.Tank : r < 0.10f ? Balance.Bloater : r < 0.26f ? Balance.Crawler : r < 0.58f ? Balance.Runner : Balance.Walker;
            if (SpawnDoors.Spawn(d, at, 6f, 19f, out _)) left--; // dari pintu bangunan di kiri-kanan jalan
        }
    }
}

namespace DeadZone
{
    // gerbang geser kamp survivor: menutup saat tidak ada orang di dekatnya, menggeser terbuka (di balik pagar) saat pemain
    // atau survivor mendekat; lampu putar kuning berkedip & bunyi motor selama bergerak
    public class CampSlideGate : MonoBehaviour
    {
        public Vector2 center; public Light2D lamp;
        readonly List<Transform> leaves = new List<Transform>(); readonly List<Vector3> home = new List<Vector3>(); readonly List<float> run = new List<float>();
        float k, holdT; bool wasMoving;
        public void Add(Transform t, float slide) { leaves.Add(t); home.Add(t.position); run.Add(slide); }

        void Update()
        {
            if (Game.I == null || Game.I.State != GameState.Playing) return;
            bool want = false; var pl = Player.I;
            if (pl && !pl.Dead && ((Vector2)pl.transform.position - center).sqrMagnitude < 5f * 5f) want = true;
            if (!want) foreach (var s in Survivor.All) if (s && ((Vector2)s.transform.position - center).sqrMagnitude < 3.5f * 3.5f) { want = true; break; }
            if (want) holdT = 1.2f; else holdT -= Time.deltaTime;
            float target = holdT > 0f ? 1f : 0f, prev = k;
            k = Mathf.MoveTowards(k, target, Time.deltaTime / 1.6f); // berat: ~1,6 dtk dari tertutup ke terbuka penuh
            bool moving = !Mathf.Approximately(prev, k);
            if (moving && !wasMoving) AudioManager.I?.Play("sfx_gate_slide", 0.55f, 0.05f, center);
            wasMoving = moving;
            float e = Mathf.SmoothStep(0f, 1f, k);
            for (int i = 0; i < leaves.Count; i++) if (leaves[i]) leaves[i].position = home[i] + new Vector3(run[i] * e, 0f, 0f);
            if (lamp) lamp.intensity = moving && Mathf.Repeat(Time.time * 2.5f, 1f) < 0.5f ? 1.6f : 0f;
        }
    }
}
