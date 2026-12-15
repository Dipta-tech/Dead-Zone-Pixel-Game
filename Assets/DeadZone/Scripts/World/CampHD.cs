using System;
using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Mesh besar pos militer yang diperluas: tank tempur (badan, kubah, laras), menara jaga baja + lampu sorot, tenda rumah
    // sakit lapangan, tandu, tiang infus, meja alat. Semua dibangun dari kode (shader DZCar) seperti benda pos lainnya.
    public static partial class CampModel
    {
        static readonly Color Camo0 = G(84, 92, 56, 0.8f), Camo1 = G(52, 60, 36, 0.8f), Camo2 = G(104, 84, 56, 0.8f), Camo3 = G(30, 32, 28, 0.8f), Mud = G(74, 60, 42);
        static readonly Color RedC = G(188, 28, 26), Canv = G(206, 202, 186), SteelL = G(112, 118, 122, 0.45f);

        // profil (x, h) cembung yang ditarik melebar dari y0 ke y1
        static void Prism(MB b, Vector2[] p, float y0, float y1, Color c)
        {
            Vector2 m = Vector2.zero; foreach (var q in p) m += q; m /= p.Length; int n = p.Length;
            for (int i = 0; i < n; i++)
            {
                var a = p[i]; var e = p[(i + 1) % n]; var o = (a + e) * 0.5f - m;
                b.Quad(P(a.x, y0, a.y), P(a.x, y1, a.y), P(e.x, y1, e.y), P(e.x, y0, e.y), c, false, P(o.x, 0, o.y));
                foreach (float y in new[] { y0, y1 }) b.Quad(P(m.x, y, m.y), P(a.x, y, a.y), P(e.x, y, e.y), P(m.x, y, m.y), c, false, new Vector3(0, y == y1 ? y1 - y0 : y0 - y1, 0));
            }
        }
        // limas terpancung: tapak (x, y) cembung di h0, tapak atas di h1
        static void Frustum(MB b, Vector2[] lo, Vector2[] hi, float h0, float h1, Color c)
        {
            int n = lo.Length; Vector2 m = Vector2.zero, k = Vector2.zero; for (int i = 0; i < n; i++) { m += lo[i] / n; k += hi[i] / n; }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; var o = (lo[i] + lo[j]) * 0.5f - m;
                b.Quad(P(lo[i].x, lo[i].y, h0), P(lo[j].x, lo[j].y, h0), P(hi[j].x, hi[j].y, h1), P(hi[i].x, hi[i].y, h1), c, false, new Vector3(o.x, o.y, 0));
                b.Quad(P(k.x, k.y, h1), P(hi[i].x, hi[i].y, h1), P(hi[j].x, hi[j].y, h1), P(k.x, k.y, h1), c, false, Vector3.back);
            }
        }
        static void Ring(MB b, Vector3 c, float r, float tube, Color col, int seg = 20)
        {
            for (int i = 0; i < seg; i++) { float a = i * Mathf.PI * 2f / seg, e = (i + 1) * Mathf.PI * 2f / seg; Tube(b, c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0), c + new Vector3(Mathf.Cos(e) * r, Mathf.Sin(e) * r, 0), tube, col, 6); }
        }

        static float Blot(Vector3 p, float f, float s) => Mathf.PerlinNoise(p.x * f + p.z * f * 0.6f + s, p.y * f - p.z * f * 0.5f + s * 1.7f);
        // Cat loreng: segitiga sejak `tri` dipecah halus lalu diwarnai bercak 4 warna menurut posisi; lumpur naik dari bawah.
        static void Paint(MB b, int tri, float seed, float mudH)
        {
            const float Max = 0.15f; var todo = new Stack<(int, int, int)>(); for (int i = tri; i < b.t.Count; i += 3) todo.Push((b.t[i], b.t[i + 1], b.t[i + 2]));
            b.t.RemoveRange(tri, b.t.Count - tri); int from = int.MaxValue; foreach (var q in todo) from = Mathf.Min(from, Mathf.Min(q.Item1, Mathf.Min(q.Item2, q.Item3)));
            var mids = new Dictionary<long, int>();
            int Mid(int i, int j)
            {
                long key = i < j ? (long)i << 32 | (uint)j : (long)j << 32 | (uint)i; if (mids.TryGetValue(key, out int k)) return k;
                b.v.Add((b.v[i] + b.v[j]) * 0.5f); b.n.Add((b.n[i] + b.n[j]).normalized); b.c.Add((b.c[i] + b.c[j]) * 0.5f); b.uv.Add(b.uv[i]); return mids[key] = b.v.Count - 1;
            }
            while (todo.Count > 0)
            {
                var (i, j, k) = todo.Pop(); float a = (b.v[i] - b.v[j]).magnitude, c = (b.v[j] - b.v[k]).magnitude, d = (b.v[k] - b.v[i]).magnitude, m = Mathf.Max(a, Mathf.Max(c, d));
                if (m <= Max) { b.t.Add(i); b.t.Add(j); b.t.Add(k); continue; }
                if (a == m) { int q = Mid(i, j); todo.Push((i, q, k)); todo.Push((q, j, k)); } else if (c == m) { int q = Mid(j, k); todo.Push((i, j, q)); todo.Push((i, q, k)); } else { int q = Mid(k, i); todo.Push((i, j, q)); todo.Push((q, j, k)); }
            }
            Color C0 = Lin(Camo0), C1 = Lin(Camo1), C2 = Lin(Camo2), C3 = Lin(Camo3), M = Lin(Mud);
            for (int i = from; i < b.v.Count; i++)
            {
                var p = b.v[i]; float h = -p.z, n1 = Blot(p, 0.95f, seed), n2 = Blot(p, 1.2f, seed + 31f), n3 = Blot(p, 1.6f, seed + 57f), f = Blot(p, 7f, seed + 9f);
                var c = Color.Lerp(C0, C1, Edge(n1, 0.54f)); c = Color.Lerp(c, C2, Edge(n2, 0.60f)); c = Color.Lerp(c, C3, Edge(n3, 0.69f));
                float k = 0.86f + 0.26f * f; c.r *= k; c.g *= k; c.b *= k; c = Color.Lerp(c, M, Mathf.Clamp01((mudH - h) / Mathf.Max(0.01f, mudH) * 1.5f + 1.1f * (f - 0.55f)) * (mudH > 0f ? 0.85f : 0f)); c.a = 0.82f; b.c[i] = c;
            }
        }
        static float Edge(float n, float at) => Mathf.Clamp01((n - at) / 0.035f + 0.5f);
        static Color Lin(Color c) { var l = QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c; l.a = c.a; return l; }

        // ------------------------------------------------------------ TANK TEMPUR. Badan menghadap +x, kubah berputar di TurretAt
        internal const float TankL = 6.3f, TankW = 3.3f, GunH = 1.50f, HatchH = 1.98f;
        internal static readonly Vector2 TurretAt = new Vector2(0.10f, 0f), HatchAt = new Vector2(-0.42f, 0.44f);
        internal static Mesh TankHull(int id) => Get("TankHull" + id, b =>
        {
            Color Gr = Camo0, GrD = Camo1; var rnd = new System.Random(5 + id); float R(float a, float e) => a + (e - a) * (float)rnd.NextDouble();
            int t0 = b.t.Count;
            // lambung bawah, lambung atas dengan pelat depan miring, sponson di atas rantai
            Prism(b, new[] { new Vector2(-2.75f, 0.40f), new Vector2(-3.02f, 0.80f), new Vector2(2.95f, 0.80f), new Vector2(2.35f, 0.36f) }, -0.94f, 0.94f, GrD);
            Prism(b, new[] { new Vector2(-3.06f, 0.78f), new Vector2(-3.02f, 1.12f), new Vector2(1.55f, 1.17f), new Vector2(3.04f, 0.84f), new Vector2(3.0f, 0.76f) }, -1.0f, 1.0f, Gr);
            foreach (int s in new[] { -1, 1 })
            {
                float a = s < 0 ? -1.60f : 0.98f, e = s < 0 ? -0.98f : 1.60f;
                Prism(b, new[] { new Vector2(-3.0f, 0.94f), new Vector2(-2.96f, 1.09f), new Vector2(1.75f, 1.11f), new Vector2(2.85f, 0.92f), new Vector2(2.83f, 0.86f) }, a, e, Gr);
                // sepatbor depan & belakang melengkung turun
                b.Quad(P(2.83f, a, 0.91f), P(2.83f, e, 0.91f), P(3.12f, e, 0.70f), P(3.12f, a, 0.70f), Gr, false, new Vector3(1, 0, -1)); b.Quad(P(-2.98f, a, 1.06f), P(-2.98f, e, 1.06f), P(-3.16f, e, 0.74f), P(-3.16f, a, 0.74f), Gr, false, new Vector3(-1, 0, -1));
                // pelat pelindung samping (side skirt) bersegmen, sebagian penyok
                for (int i = 0; i < 6; i++)
                {
                    if (id == 1 && s < 0 && i == 4) continue; // satu pelat copot
                    float x = -2.42f + i * 0.93f; b.m = Matrix4x4.TRS(P(x, s * 1.625f, 0.98f), Quaternion.Euler(s * R(-5f, 2f), R(-1.5f, 1.5f), 0f), Vector3.one);
                    CarModel.Box(b, new Vector3(0, 0, 0.23f), new Vector3(0.90f, 0.045f, 0.50f), Gr); b.m = Matrix4x4.identity;
                }
            }
            Paint(b, t0, 11f + id * 23f, 0.72f);

            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 6; i++) { float x = -2.42f + i * 0.93f; if (id == 1 && s < 0 && i == 4) continue; foreach (int q in new[] { -1, 1 }) CarModel.Cyl(b, P(x + q * 0.34f, s * 1.63f, 0.93f), P(x + q * 0.34f, s * 1.665f, 0.93f), 0.030f, 0.026f, Steel, 8); }
                // roda: 7 roda jalan, sproket belakang, idler depan
                for (int i = 0; i < 7; i++) Road(-2.02f + i * 0.665f, 0.36f, 0.30f); Road(2.55f, 0.56f, 0.28f); Road(-2.66f, 0.58f, 0.29f);
                void Road(float x, float h, float r)
                {
                    CarModel.Cyl(b, P(x, s * 1.02f, h), P(x, s * 1.54f, h), r, r, Tyre, 22); CarModel.Cyl(b, P(x, s * 1.54f, h), P(x, s * 1.555f, h), r * 0.78f, r * 0.74f, Camo1, 18); CarModel.Cyl(b, P(x, s * 1.555f, h), P(x, s * 1.60f, h), r * 0.34f, r * 0.26f, SteelL, 12);
                    for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4f; CarModel.Ball(b, P(x + Mathf.Cos(a) * r * 0.55f, s * 1.558f, h + Mathf.Sin(a) * r * 0.55f), Vector3.one * 0.018f, SteelL, 0f, 6); }
                }
                // rantai: mata rantai di sepanjang lintasan (bawah, tanjakan depan, atas, belakang)
                var path = new List<Vector2>(); void Arc(float cx, float ch, float r, float a0, float a1) { for (int i = 0; i <= 8; i++) { float a = Mathf.Lerp(a0, a1, i / 8f) * Mathf.Deg2Rad; path.Add(new Vector2(cx + Mathf.Cos(a) * r, ch + Mathf.Sin(a) * r)); } }
                Arc(-2.02f, 0.36f, 0.33f, -125f, -90f); Arc(1.97f, 0.36f, 0.33f, -90f, -55f); Arc(2.55f, 0.56f, 0.31f, -55f, 100f); Arc(-2.66f, 0.58f, 0.32f, 80f, 235f); path.Add(path[0]);
                float step = 0.135f, acc = 0f;
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    var d = path[i + 1] - path[i]; float len = d.magnitude; if (len < 1e-4f) continue; float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                    for (; acc < len; acc += step)
                    {
                        var q = path[i] + d / len * acc; b.m = Matrix4x4.TRS(P(q.x, s * 1.28f, q.y), Quaternion.Euler(0, ang, 0), Vector3.one);
                        CarModel.Box(b, Vector3.zero, new Vector3(0.118f, 0.54f, 0.045f), G(58, 56, 54, 0.55f)); CarModel.Box(b, new Vector3(0, 0, 0.03f), new Vector3(0.04f, 0.50f, 0.04f), G(40, 39, 38, 0.6f)); b.m = Matrix4x4.identity;
                    }
                    acc -= len;
                }
                // lampu depan berpelindung, spion lebar, kait derek
                CarModel.Cyl(b, P(2.50f, s * 1.30f, 1.06f), P(2.62f, s * 1.30f, 1.05f), 0.10f, 0.11f, GrD, 12); CarModel.Cyl(b, P(2.62f, s * 1.30f, 1.05f), P(2.63f, s * 1.30f, 1.05f), 0.09f, 0.09f, new Color(1.5f, 1.4f, 1.1f), 12, null, 3f);
                Tube(b, P(2.42f, s * 1.16f, 0.98f), P(2.66f, s * 1.16f, 1.20f), 0.014f, Steel, 5); Tube(b, P(2.42f, s * 1.44f, 0.98f), P(2.66f, s * 1.44f, 1.20f), 0.014f, Steel, 5); Tube(b, P(2.66f, s * 1.16f, 1.20f), P(2.66f, s * 1.44f, 1.20f), 0.014f, Steel, 5);
                Ring(b, P(2.92f, s * 0.62f, 0.92f), 0.075f, 0.022f, SteelL, 12); CarModel.Box(b, P(-3.04f, s * 1.28f, 0.96f), new Vector3(0.03f, 0.18f, 0.08f), G(168, 22, 18));
                // kotak perkakas, jeriken, sekop & kapak di atas sponson
                CarModel.Box(b, P(-2.25f, s * 1.30f, 1.20f), new Vector3(0.92f, 0.42f, 0.20f), Camo1); CarModel.Box(b, P(-2.25f, s * 1.30f, 1.31f), new Vector3(0.94f, 0.44f, 0.02f), Camo0); foreach (int q in new[] { -1, 1 }) CarModel.Box(b, P(-2.25f + q * 0.28f, s * 1.52f, 1.26f), new Vector3(0.07f, 0.02f, 0.09f), SteelL);
                if (s > 0) { Tube(b, P(-1.45f, 1.22f, 1.14f), P(0.25f, 1.22f, 1.15f), 0.022f, Wood, 6); CarModel.Box(b, P(0.38f, 1.22f, 1.14f), new Vector3(0.28f, 0.22f, 0.03f), Steel); Tube(b, P(-1.35f, 1.42f, 1.14f), P(-0.15f, 1.42f, 1.14f), 0.02f, WoodD, 6); CarModel.Box(b, P(-0.10f, 1.45f, 1.15f), new Vector3(0.08f, 0.24f, 0.05f), G(150, 40, 30)); }
                else for (int i = 0; i < 3; i++) { float x = -1.35f + i * 0.28f; CarModel.Box(b, P(x, -1.32f, 1.30f), new Vector3(0.22f, 0.36f, 0.36f), i == 1 ? G(142, 120, 78) : Camo1); CarModel.Box(b, P(x, -1.32f, 1.50f), new Vector3(0.05f, 0.2f, 0.04f), GrD); }
            }
            // pelat depan: mata rantai cadangan, palka pengemudi + periskop, pelindung percikan
            float Gl(float x) => Mathf.Lerp(1.17f, 0.84f, (x - 1.55f) / 1.49f);
            for (int i = 0; i < 6; i++) { float y = -0.62f + i * 0.14f + (i > 2 ? 0.55f : 0f); b.m = Matrix4x4.TRS(P(2.45f, y, Gl(2.45f) + 0.03f), Quaternion.Euler(0, -12.5f, 0), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(0.44f, 0.12f, 0.05f), G(58, 54, 50, 0.6f)); foreach (int q in new[] { -1, 1 }) CarModel.Box(b, new Vector3(q * 0.1f, 0, -0.035f), new Vector3(0.05f, 0.11f, 0.03f), G(42, 40, 38, 0.6f)); b.m = Matrix4x4.identity; }
            CarModel.Cyl(b, P(1.35f, 0f, 1.16f), P(1.35f, 0f, 1.215f), 0.27f, 0.25f, Camo1, 20); CarModel.Box(b, P(1.58f, 0f, 1.22f), new Vector3(0.10f, 0.40f, 0.10f), Camo0); foreach (float y in new[] { -0.13f, 0f, 0.13f }) CarModel.Box(b, P(1.635f, y, 1.225f), new Vector3(0.01f, 0.10f, 0.06f), G(30, 70, 90, 0.1f));
            foreach (int s in new[] { -1, 1 }) { b.m = Matrix4x4.TRS(P(1.92f, s * 0.46f, Gl(1.92f) + 0.04f), Quaternion.Euler(0, -12.5f, s * 18f), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(0.03f, 0.95f, 0.10f), Camo1); b.m = Matrix4x4.identity; }
            // geladak mesin: kisi-kisi, tutup, knalpot, kabel derek baja
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(-2.30f, s * 0.50f, 1.15f), new Vector3(1.10f, 0.78f, 0.05f), Camo1); for (int i = 0; i < 12; i++) CarModel.Box(b, P(-2.78f + i * 0.087f, s * 0.50f, 1.185f), new Vector3(0.045f, 0.70f, 0.03f), i % 2 == 0 ? G(38, 40, 38, 0.6f) : G(62, 66, 54, 0.7f)); CarModel.Cyl(b, P(-3.0f, s * 0.62f, 0.98f), P(-3.26f, s * 0.62f, 1.02f), 0.10f, 0.11f, G(66, 48, 38), 12, Black); }
            var rope = new[] { new Vector2(-2.9f, 0.96f), new Vector2(-1.6f, 1.02f), new Vector2(-0.2f, 0.98f), new Vector2(1.1f, 1.0f) }; foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Tube(b, P(rope[i].x, s * rope[i].y, 1.16f), P(rope[i + 1].x, s * rope[i + 1].y, 1.17f), 0.026f, G(88, 86, 80, 0.5f), 6);
            // gulungan terpal & ransel di buritan, tulisan nomor
            CarModel.Cyl(b, P(-3.0f, -0.85f, 1.24f), P(-3.0f, 0.85f, 1.24f), 0.14f, 0.14f, CanvasD, 12, Canvas); foreach (float y in new[] { -0.5f, 0f, 0.5f }) CarModel.Cyl(b, P(-3.0f, y - 0.03f, 1.24f), P(-3.0f, y + 0.03f, 1.24f), 0.148f, 0.148f, G(52, 40, 28), 12);
            foreach (int s in new[] { -1, 1 }) CarModel.Text(b, id == 0 ? "01" : "02", P(1.55f, s * 1.655f, 0.78f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.055f, White);
        });

        static Mesh TankTurret(int id) => Get("TankTurret" + id, b =>
        {
            int t0 = b.t.Count;
            Vector2[] lo = { new Vector2(1.42f, 0.42f), new Vector2(0.98f, 1.06f), new Vector2(-0.35f, 1.22f), new Vector2(-1.42f, 1.10f), new Vector2(-1.42f, -1.10f), new Vector2(-0.35f, -1.22f), new Vector2(0.98f, -1.06f), new Vector2(1.42f, -0.42f) };
            var mid = new Vector2[lo.Length]; var hi = new Vector2[lo.Length]; for (int i = 0; i < lo.Length; i++) { mid[i] = lo[i] * 1.05f; hi[i] = new Vector2(lo[i].x * (lo[i].x > 0 ? 0.62f : 0.96f), lo[i].y * 0.80f); }
            CarModel.Cyl(b, P(0, 0, 1.14f), P(0, 0, 1.24f), 1.02f, 1.02f, Camo1, 28); Frustum(b, lo, mid, 1.22f, 1.40f, Camo0); Frustum(b, mid, hi, 1.40f, 1.86f, Camo0);
            // balok lapis baja reaktif di pipi & samping kubah
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { b.m = Matrix4x4.TRS(P(0.72f - i * 0.40f, s * (1.10f + (i > 1 ? 0.05f : 0.02f * i)), 1.50f), Quaternion.Euler(-s * 30f, 0, s * (i == 0 ? -20f : 4f)), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(0.36f, 0.12f, 0.30f), Camo0); b.m = Matrix4x4.identity; }
            CarModel.Box(b, P(1.28f, 0f, GunH), new Vector3(0.52f, 0.74f, 0.46f), Camo0, 0f, 0.72f); // pelindung pangkal laras
            Paint(b, t0, 41f + id * 17f, 0f);

            // palka komandan (terbuka, prajurit berdiri di dalamnya) & palka pengisi (tertutup)
            var hc = P(HatchAt.x, HatchAt.y, 1.88f); CarModel.Cyl(b, P(HatchAt.x, HatchAt.y, 1.84f), P(HatchAt.x, HatchAt.y, 1.93f), 0.40f, 0.37f, Camo1, 24, G(12, 13, 12)); Ring(b, hc + new Vector3(0, 0, -0.055f), 0.34f, 0.035f, Camo0, 24);
            for (int i = 0; i < 7; i++) { float a = (i - 3) * 32f * Mathf.Deg2Rad; b.m = Matrix4x4.TRS(P(HatchAt.x + Mathf.Cos(a) * 0.40f, HatchAt.y + Mathf.Sin(a) * 0.40f, 1.94f), Quaternion.Euler(0, 0, a * Mathf.Rad2Deg), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(0.07f, 0.13f, 0.08f), Camo1); CarModel.Box(b, new Vector3(0.036f, 0, 0), new Vector3(0.006f, 0.10f, 0.05f), G(34, 84, 104, 0.1f)); b.m = Matrix4x4.identity; }
            b.m = Matrix4x4.TRS(P(HatchAt.x - 0.42f, HatchAt.y, 2.06f), Quaternion.Euler(0, 72f, 0), Vector3.one); CarModel.Cyl(b, new Vector3(0, 0, 0.02f), new Vector3(0, 0, -0.03f), 0.31f, 0.30f, Camo0, 20); b.m = Matrix4x4.identity; // tutup palka terbuka ke belakang
            CarModel.Cyl(b, P(0.30f, -0.52f, 1.84f), P(0.30f, -0.52f, 1.90f), 0.24f, 0.22f, Camo1, 18); Tube(b, P(0.22f, -0.62f, 1.93f), P(0.22f, -0.42f, 1.93f), 0.014f, SteelL, 5);
            // pembidik komandan & penembak
            CarModel.Box(b, P(0.42f, 0.50f, 1.97f), new Vector3(0.26f, 0.28f, 0.24f), Camo0); CarModel.Box(b, P(0.555f, 0.50f, 1.99f), new Vector3(0.01f, 0.20f, 0.13f), G(120, 40, 30, 0.1f));
            CarModel.Cyl(b, P(-0.95f, 0.02f, 1.85f), P(-0.95f, 0.02f, 2.08f), 0.10f, 0.08f, Camo1, 12); CarModel.Ball(b, P(-0.95f, 0.02f, 2.11f), new Vector3(0.10f, 0.10f, 0.07f), G(40, 42, 42, 0.4f), 0f, 10); // sensor angin / kubah kamera
            // pelontar granat asap, 2 x 4 tabung
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float x = 0.42f - (i % 4) * 0.15f; Tube(b, P(x, s * 1.05f, 1.66f), P(x + 0.16f, s * 1.26f, 1.80f), 0.052f, Camo3, 10); Tube(b, P(x + 0.16f, s * 1.26f, 1.80f), P(x + 0.165f, s * 1.265f, 1.803f), 0.04f, Black, 10); }
            // keranjang barang di buritan kubah: rangka pipa, peti, ransel, gulungan
            foreach (float h in new[] { 1.30f, 1.50f, 1.70f }) { Tube(b, P(-1.42f, -1.02f, h), P(-2.02f, -0.94f, h), 0.018f, Camo1, 5); Tube(b, P(-2.02f, -0.94f, h), P(-2.02f, 0.94f, h), 0.018f, Camo1, 5); Tube(b, P(-2.02f, 0.94f, h), P(-1.42f, 1.02f, h), 0.018f, Camo1, 5); }
            for (int i = 0; i < 7; i++) Tube(b, P(-2.02f, -0.94f + i * 0.313f, 1.28f), P(-2.02f, -0.94f + i * 0.313f, 1.72f), 0.014f, Camo1, 5); CarModel.Box(b, P(-1.72f, 0, 1.28f), new Vector3(0.58f, 1.9f, 0.02f), Steel);
            CrateAt(b, P(-1.73f, -0.62f, 1.46f), new Vector3(0.46f, 0.52f, 0.32f), Crate); CarModel.Ball(b, P(-1.73f, 0.0f, 1.50f), new Vector3(0.24f, 0.30f, 0.24f), G(86, 80, 54), 0f, 12); CarModel.Ball(b, P(-1.60f, 0.0f, 1.56f), new Vector3(0.14f, 0.20f, 0.14f), G(66, 62, 42), 0f, 10);
            CarModel.Cyl(b, P(-1.73f, 0.34f, 1.46f), P(-1.73f, 0.90f, 1.46f), 0.15f, 0.15f, G(96, 98, 72), 12, G(70, 72, 52)); CarModel.Cyl(b, P(-1.70f, 0.36f, 1.72f), P(-1.70f, 0.86f, 1.72f), 0.11f, 0.11f, Sand, 12, Mul(Sand, 0.7f));
            // antena + bendera merah putih kecil
            Tube(b, P(-1.28f, 0.78f, 1.82f), P(-1.28f, 0.78f, 1.96f), 0.035f, Black, 7); Tube(b, P(-1.28f, 0.78f, 1.96f), P(-1.46f, 0.82f, 3.55f), 0.010f, Black, 5, 0.005f); Tube(b, P(-1.28f, -0.80f, 1.82f), P(-1.36f, -0.84f, 3.05f), 0.010f, Black, 5, 0.005f);
            for (int k = 0; k < 2; k++) { int kk = k; Sheet(b, (u, v) => P(-1.445f - u * 0.46f, 0.82f + 0.05f * Mathf.Sin(u * 7f), 3.20f + (kk == 0 ? 0.15f : 0f) + v * 0.15f - 0.05f * u), 8, 2, k == 0 ? G(200, 26, 28) : G(236, 232, 226), 80 + k, 0f); }
            // senapan mesin sesumbu di samping laras, tulisan
            Tube(b, P(1.40f, -0.24f, GunH + 0.08f), P(1.74f, -0.24f, GunH + 0.08f), 0.026f, GunDark, 8);
            foreach (int s in new[] { -1, 1 }) CarModel.Text(b, id == 0 ? "GARUDA" : "BADAK", P(-1.03f, s * 1.165f, 1.50f), new Vector3(1f, s * 0.112f, 0f).normalized * -s, new Vector3(0, -s * 0.55f, -0.835f), 0.030f, G(224, 218, 196));
        });

        // senapan mesin berat tank di cincin palka. Titik nol = pusat lubang palka di tanah, menghadap +x. Cincin, tiang, dan perisai
        // berputar bersama penembaknya; senapannya (TankMG) terpisah supaya bisa mundur saat menembak.
        internal const float MgH = 2.27f, MgAt = 0.55f, MgMuzzle = 1.86f, MgGrip = 0.26f, MgGripH = 2.25f; // tinggi & letak poros, ujung laras, pegangan sekop
        static Mesh HatchMount() => Get("HatchMount", b =>
        {
            for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12f, e = a + Mathf.PI / 12f; Tube(b, P(Mathf.Cos(a) * 0.47f, Mathf.Sin(a) * 0.47f, 1.97f), P(Mathf.Cos(e) * 0.47f, Mathf.Sin(e) * 0.47f, 1.97f), 0.024f, Steel, 6); } // rel putar
            CarModel.Box(b, P(0.50f, 0, 1.99f), new Vector3(0.17f, 0.26f, 0.07f), Camo1); Tube(b, P(0.52f, 0, 2.00f), P(MgAt, 0, 2.17f), 0.050f, Steel, 10); CarModel.Cyl(b, P(MgAt, 0, 2.13f), P(MgAt, 0, 2.17f), 0.075f, 0.075f, GunMetal, 12); // kereta & tiang
            foreach (int s in new[] { -1, 1 })
            {
                CarModel.Box(b, P(MgAt, s * 0.092f, 2.20f), new Vector3(0.15f, 0.018f, 0.12f), Steel); Tube(b, P(0.47f, s * 0.12f, 1.99f), P(0.72f, s * 0.20f, 2.14f), 0.018f, Steel, 6);               // garpu & penopang perisai
                b.m = Matrix4x4.TRS(P(0.76f, s * 0.25f, 2.28f), Quaternion.Euler(0, 0, s * -14f), Vector3.one); int t0 = b.t.Count; CarModel.Box(b, Vector3.zero, new Vector3(0.035f, 0.30f, 0.40f), Camo0); CarModel.Box(b, new Vector3(0.022f, 0, 0.17f), new Vector3(0.012f, 0.29f, 0.025f), Steel);
                foreach (int k in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) CarModel.Box(b, new Vector3(0.022f, k * 0.11f, q * 0.14f), new Vector3(0.014f, 0.028f, 0.028f), SteelL); b.m = Matrix4x4.identity; // perisai baja kiri-kanan laras, berbaut
            }
            CarModel.Box(b, P(0.10f, 0.535f, 2.00f), new Vector3(0.30f, 0.12f, 0.17f), Olive); CarModel.Box(b, P(0.10f, 0.535f, 2.09f), new Vector3(0.31f, 0.13f, 0.02f), Mul(Olive, 0.8f)); // kotak peluru cadangan di cincin
        });
        static Mesh TankMG() => Get("TankMG", b =>
        {
            const float h = MgH; Color gm = GunMetal, dk = GunDark, brass = G(188, 148, 62, 0.25f);
            CarModel.Box(b, P(0.62f, 0, h), new Vector3(0.56f, 0.115f, 0.135f), gm); CarModel.Box(b, P(0.60f, 0, h + 0.078f), new Vector3(0.42f, 0.10f, 0.030f), dk); CarModel.Box(b, P(0.36f, 0, h), new Vector3(0.05f, 0.125f, 0.145f), dk); // badan, tutup atas, pelat belakang
            foreach (int s in new[] { -1, 1 }) { Tube(b, P(0.335f, s * 0.045f, h - 0.055f), P(MgGrip, s * 0.085f, h - 0.055f), 0.011f, dk, 6); Tube(b, P(0.335f, s * 0.045f, h + 0.045f), P(MgGrip, s * 0.085f, h + 0.035f), 0.011f, dk, 6); CarModel.Cyl(b, P(MgGrip, s * 0.085f, h - 0.075f), P(MgGrip, s * 0.085f, h + 0.050f), 0.021f, 0.021f, G(52, 40, 30), 9); } // pegangan sekop berlapis kayu
            CarModel.Box(b, P(0.315f, 0, h + 0.005f), new Vector3(0.03f, 0.045f, 0.03f), SteelL);                                                                       // tuas pemicu
            Tube(b, P(0.52f, -0.06f, h + 0.02f), P(0.52f, -0.125f, h + 0.02f), 0.013f, Steel, 6); CarModel.Ball(b, P(0.52f, -0.135f, h + 0.02f), new Vector3(0.022f, 0.022f, 0.022f), dk, 0f, 7); // tuas kokang
            CarModel.Cyl(b, P(0.90f, 0, h + 0.008f), P(1.30f, 0, h + 0.008f), 0.056f, 0.052f, gm, 14);                                                                   // selubung laras berlubang
            for (int i = 0; i < 5; i++) for (int k = 0; k < 6; k++) { float a = k * Mathf.PI / 3f + (i % 2) * 0.5f; CarModel.Box(b, P(0.945f + i * 0.075f, Mathf.Cos(a) * 0.053f, h + 0.008f + Mathf.Sin(a) * 0.053f), new Vector3(0.036f, 0.020f, 0.020f), Black); }
            CarModel.Cyl(b, P(1.30f, 0, h + 0.008f), P(1.74f, 0, h + 0.008f), 0.030f, 0.026f, dk, 12); CarModel.Cyl(b, P(1.74f, 0, h + 0.008f), P(MgMuzzle, 0, h + 0.008f), 0.038f, 0.050f, gm, 12, Black); // laras berat & corong peredam
            Tube(b, P(1.00f, 0, h + 0.06f), P(1.12f, 0, h + 0.135f), 0.010f, Steel, 6); Tube(b, P(1.12f, 0, h + 0.135f), P(1.24f, 0, h + 0.06f), 0.010f, Steel, 6);     // gagang ganti laras
            CarModel.Box(b, P(0.50f, 0, h + 0.115f), new Vector3(0.03f, 0.07f, 0.05f), dk); CarModel.Box(b, P(1.27f, 0, h + 0.085f), new Vector3(0.015f, 0.012f, 0.06f), dk); // pisir & pejera
            CarModel.Box(b, P(0.66f, 0.185f, h - 0.055f), new Vector3(0.30f, 0.17f, 0.21f), Olive); CarModel.Box(b, P(0.66f, 0.272f, h - 0.055f), new Vector3(0.20f, 0.008f, 0.11f), G(206, 176, 58)); // kotak peluru di sisi kiri
            for (int i = 0; i < 9; i++) { float t = i / 8f, y = Mathf.Lerp(0.19f, 0.045f, t), z = h + 0.055f + 0.055f * Mathf.Sin(t * Mathf.PI); CarModel.Box(b, P(0.645f, y, z), new Vector3(0.115f, 0.014f, 0.020f), brass); CarModel.Box(b, P(0.715f, y, z), new Vector3(0.03f, 0.010f, 0.014f), G(168, 92, 52, 0.2f)); } // sabuk peluru melengkung masuk ke senapan
        });

        // meriam utama: selubung panas bersegmen, pembuang asap, rem moncong berlubang. Dipisah supaya bisa mundur saat menembak
        internal const float TankMuzzle = 4.25f;
        static Mesh TankGun() => Get("TankGun", b =>
        {
            int t0 = b.t.Count; CarModel.Cyl(b, P(1.2f, 0, GunH), P(1.62f, 0, GunH), 0.19f, 0.155f, Camo0, 18); for (int i = 0; i < 3; i++) CarModel.Cyl(b, P(1.62f + i * 0.72f, 0, GunH), P(2.31f + i * 0.72f, 0, GunH), 0.118f - i * 0.006f, 0.115f - i * 0.006f, Camo0, 18);
            CarModel.Cyl(b, P(2.55f, 0, GunH), P(3.02f, 0, GunH), 0.165f, 0.165f, Camo1, 20); Paint(b, t0, 73f, 0f);
            for (int i = 0; i < 3; i++) CarModel.Cyl(b, P(2.30f + i * 0.72f, 0, GunH), P(2.345f + i * 0.72f, 0, GunH), 0.124f - i * 0.006f, 0.124f - i * 0.006f, Steel, 18);
            CarModel.Cyl(b, P(3.78f, 0, GunH), P(3.92f, 0, GunH), 0.095f, 0.095f, GunMetal, 16); CarModel.Cyl(b, P(3.92f, 0, GunH), P(TankMuzzle, 0, GunH), 0.145f, 0.135f, GunMetal, 18, Black);
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) CarModel.Box(b, P(3.98f + i * 0.095f, s * 0.125f, GunH), new Vector3(0.045f, 0.05f, 0.15f), Black);
            CarModel.Cyl(b, P(TankMuzzle, 0, GunH), P(TankMuzzle + 0.003f, 0, GunH), 0.075f, 0.075f, Black, 14);
        });

        // ------------------------------------------------------------ MENARA JAGA BAJA: rangka siku bersilang, lantai kisi, pagar
        // berlapis karung pasir & pelat, setengah atap seng berjaring loreng di sisi utara (penembak tetap terlihat dari atas),
        // tangga berkurung pengaman, tiang antena, pengeras suara, kotak listrik & kabel
        static Mesh TowerMesh(int id) => Get("GunTower" + id, b =>
        {
            Color St = G(86, 94, 92, 0.5f), StD = G(56, 62, 60, 0.55f), Pl = G(84, 92, 60, 0.75f), PlD = G(58, 64, 42, 0.8f), Con = G(128, 124, 116); var rnd = new System.Random(7 + id); float R() => (float)rnd.NextDouble();
            var c = new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
            float W(float h) => Mathf.Lerp(1.08f, 0.94f, h / DeckH);
            void Beam(Vector3 a, Vector3 e, float r, Color q) { Tube(b, a, e, r, q, 4); }
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = c[i], n = c[(i + 1) % 4]; Vector3 At(Vector2 q, float h) => P(q.x * W(h), q.y * W(h), h);
                Beam(At(a, 0f), At(a, DeckH), 0.085f, St); CarModel.Box(b, P(a.x * 1.08f, a.y * 1.08f, 0.09f), new Vector3(0.46f, 0.46f, 0.18f), Con); CarModel.Box(b, P(a.x * 1.08f, a.y * 1.08f, 0.20f), new Vector3(0.28f, 0.28f, 0.03f), StD);
                foreach (int s in new[] { -1, 1 }) foreach (int t in new[] { -1, 1 }) CarModel.Cyl(b, P(a.x * 1.08f + s * 0.1f, a.y * 1.08f + t * 0.1f, 0.2f), P(a.x * 1.08f + s * 0.1f, a.y * 1.08f + t * 0.1f, 0.26f), 0.022f, 0.02f, SteelL, 6);
                for (int k = 0; k < 3; k++) // tiga tingkat silang + palang datar + pelat buhul
                {
                    float h0 = 0.22f + k * 0.98f, h1 = h0 + 0.98f; Beam(At(a, h0), At(n, h1), 0.028f, StD); Beam(At(n, h0), At(a, h1), 0.028f, StD); Beam(At(a, h1), At(n, h1), 0.045f, St); var m = (At(a, h0) + At(n, h1)) * 0.5f; CarModel.Ball(b, m, new Vector3(0.07f, 0.07f, 0.07f), StD, 0f, 6);
                }
            }
            // lantai: rangka tepi + bilah kisi-kisi baja
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(0, s * 1.17f, DeckH), new Vector3(2.46f, 0.10f, 0.18f), PlD); CarModel.Box(b, P(s * 1.18f, 0, DeckH), new Vector3(0.10f, 2.36f, 0.18f), PlD); }
            CarModel.Box(b, P(0, 0, DeckH - 0.05f), new Vector3(2.3f, 2.3f, 0.06f), G(34, 37, 36, 0.7f)); for (int i = 0; i < 17; i++) CarModel.Box(b, P(-1.08f + i * 0.135f, 0, DeckH + 0.02f), new Vector3(0.055f, 2.26f, 0.07f), i % 2 == 0 ? St : StD);
            // pagar: pelat baja loreng di luar, karung pasir 3 lapis di dalam (barat terbuka untuk tangga)
            int t0 = b.t.Count;
            CarModel.Box(b, P(0, -1.23f, DeckH + 0.40f), new Vector3(2.42f, 0.035f, 0.66f), Pl); CarModel.Box(b, P(0, 1.23f, DeckH + 0.40f), new Vector3(2.42f, 0.035f, 0.66f), Pl); CarModel.Box(b, P(1.24f, 0, DeckH + 0.40f), new Vector3(0.035f, 2.42f, 0.66f), Pl); Paint(b, t0, 5f + id * 13f, 0f);
            for (int s = 0; s < 3; s++)
            {
                for (int r = 0; r < 3; r++) for (int k = 0; k < 6; k++)
                    {
                        float t = -0.98f + k * 0.385f + (r % 2) * 0.17f; if (t > 1.04f || s == 0 && Mathf.Abs(t) < 0.28f && r == 2) continue; float z = DeckH + 0.17f + r * 0.205f; var at = s == 0 ? P(1.06f, t, z) : s == 1 ? P(t, 1.05f, z) : P(t, -1.05f, z);
                        CarModel.Ball(b, at, s == 0 ? new Vector3(0.15f, 0.215f, 0.115f) : new Vector3(0.215f, 0.15f, 0.115f), Mul(Sack, 0.80f + R() * 0.28f), 0f, 10);
                    }
            }
            foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Tube(b, P(s * 1.17f, k * 1.17f, DeckH), P(s * 1.17f, k * 1.17f, DeckH + 1.02f), 0.032f, St, 6);
            Tube(b, P(-1.17f, -1.17f, DeckH + 1.0f), P(1.17f, -1.17f, DeckH + 1.0f), 0.024f, St, 6); Tube(b, P(1.17f, -1.17f, DeckH + 1.0f), P(1.17f, 1.17f, DeckH + 1.0f), 0.024f, St, 6);
            // setengah atap di utara: tiang, seng bergelombang miring, jaring loreng terjuntai bertepi compang-camping
            foreach (int s in new[] { -1, 1 }) { Tube(b, P(s * 1.17f, 1.17f, DeckH), P(s * 1.17f, 1.17f, DeckH + 2.05f), 0.042f, St, 6); Tube(b, P(s * 1.17f, 0.62f, DeckH + 0.9f), P(s * 1.17f, 0.62f, DeckH + 1.88f), 0.034f, St, 6); Tube(b, P(s * 1.17f, 0.62f, DeckH + 1.86f), P(s * 1.17f, 1.45f, DeckH + 2.14f), 0.032f, St, 6); }
            Sheet(b, (u, v) => P(Mathf.Lerp(-1.42f, 1.42f, u), Mathf.Lerp(0.55f, 1.55f, v), DeckH + 1.92f + 0.27f * v + 0.028f * Mathf.Sin(u * 62f)), 46, 8, Galv, 61 + id, 0.4f);
            var net = new[] { Camo0, Camo1, Camo2, G(112, 118, 74) }; // dedaunan jaring: potongan kain kecil
            for (int i = 0; i < 190; i++) { float u = R(), v = R() * 1.18f; float x = Mathf.Lerp(-1.5f, 1.5f, u), y = 1.62f - v * 1.15f, h = DeckH + 2.24f - 0.27f * v + R() * 0.05f - Mathf.Max(0f, v - 0.94f) * 1.6f, a = R() * 360f; b.m = Matrix4x4.TRS(P(x, y, h), Quaternion.Euler(R() * 30f - 15f, R() * 30f - 15f, a), Vector3.one); float w = 0.07f + R() * 0.09f; CarModel.Box(b, Vector3.zero, new Vector3(w * 1.7f, w, 0.008f), net[i % 4]); b.m = Matrix4x4.identity; }
            // tangga berkurung di barat
            foreach (int s in new[] { -1, 1 }) Tube(b, P(-1.48f, s * 0.26f, 0f), P(-1.36f, s * 0.26f, DeckH + 1.0f), 0.030f, G(188, 150, 40, 0.7f), 6);
            for (int i = 1; i < 14; i++) { float k = i / 14f, x = Mathf.Lerp(-1.48f, -1.36f, k), h = k * (DeckH + 1.0f); Tube(b, P(x, -0.26f, h), P(x, 0.26f, h), 0.018f, SteelL, 5); }
            for (int k = 0; k < 5; k++) { float h = 1.35f + k * 0.62f, x = Mathf.Lerp(-1.48f, -1.36f, h / 4.2f); for (int i = 0; i < 8; i++) { float a = (90f + i * 22.5f) * Mathf.Deg2Rad, e = (112.5f + i * 22.5f) * Mathf.Deg2Rad; Tube(b, P(x + Mathf.Cos(a) * 0.42f, Mathf.Sin(a) * 0.32f, h), P(x + Mathf.Cos(e) * 0.42f, Mathf.Sin(e) * 0.32f, h), 0.013f, G(188, 150, 40, 0.7f), 5); } }
            foreach (float y in new[] { -0.2f, 0.2f }) Tube(b, P(-1.80f, y, 1.35f), P(-1.74f, y, 3.83f), 0.012f, G(188, 150, 40, 0.7f), 5);
            // tiang antena + kawat penahan, pengeras suara corong, lampu suar merah, papan nama
            Tube(b, P(-1.05f, 1.28f, DeckH + 1.0f), P(-1.05f, 1.28f, DeckH + 3.5f), 0.026f, SteelL, 6, 0.012f); for (int i = 0; i < 3; i++) Tube(b, P(-1.28f + i * 0.04f, 1.28f, DeckH + 2.75f + i * 0.24f), P(-0.82f - i * 0.04f, 1.28f, DeckH + 2.75f + i * 0.24f), 0.010f, SteelL, 5);
            CarModel.Ball(b, P(-1.05f, 1.28f, DeckH + 3.54f), Vector3.one * 0.06f, new Color(1.8f, 0.2f, 0.12f), 3f, 8); Tube(b, P(-1.05f, 1.28f, DeckH + 3.2f), P(1.17f, 1.17f, DeckH + 2.05f), 0.006f, Black, 4);
            foreach (int s in new[] { -1, 1 }) { var d = new Vector3(s < 0 ? 0.25f : 0.9f, -0.9f, 0).normalized; var m = P(0.98f, -1.24f, DeckH + 1.15f + (s > 0 ? 0.24f : 0f)); Tube(b, m, m + d * 0.12f, 0.06f, G(196, 196, 188), 10); Tube(b, m + d * 0.12f, m + d * 0.36f, 0.06f, G(212, 210, 200), 14, 0.19f); Tube(b, m + d * 0.355f, m + d * 0.36f, 0.165f, Black, 14); }
            Tube(b, P(0.98f, -1.2f, DeckH + 0.9f), P(0.98f, -1.2f, DeckH + 1.55f), 0.022f, St, 6);
            CarModel.Box(b, P(-0.15f, -1.27f, DeckH + 0.40f), new Vector3(1.06f, 0.03f, 0.40f), G(26, 30, 24)); CarModel.Text(b, "POS 0" + (id + 1), P(-0.15f, -1.29f, DeckH + 0.40f), Vector3.right, Vector3.back, 0.036f, G(236, 196, 70));
            // kotak listrik + kabel turun, jeriken & peti amunisi di kaki menara, peti sabuk peluru di lantai atas
            CarModel.Box(b, P(0.98f, -1.14f, 1.35f), new Vector3(0.34f, 0.14f, 0.46f), G(120, 126, 122)); CarModel.Box(b, P(0.98f, -1.215f, 1.40f), new Vector3(0.12f, 0.01f, 0.12f), G(232, 190, 40)); for (int i = 0; i < 5; i++) Tube(b, P(1.0f - 0.01f * i, -1.1f, 1.58f + i * 0.33f), P(1.0f - 0.01f * (i + 1), -1.1f + 0.03f * Mathf.Sin(i * 2f), 1.58f + (i + 1) * 0.33f), 0.018f, Black, 5);
            CrateAt(b, P(-0.45f, -0.05f, 0.22f), new Vector3(0.8f, 0.5f, 0.42f), Crate); CrateAt(b, P(-0.35f, 0.0f, 0.60f), new Vector3(0.56f, 0.42f, 0.30f), Wood); CarModel.Box(b, P(0.42f, 0.2f, 0.24f), new Vector3(0.22f, 0.36f, 0.46f), PlD); CarModel.Box(b, P(0.42f, -0.22f, 0.24f), new Vector3(0.22f, 0.36f, 0.46f), G(142, 48, 34));
            CarModel.Box(b, P(-0.62f, 0.78f, DeckH + 0.17f), new Vector3(0.42f, 0.2f, 0.24f), PlD); CarModel.Box(b, P(-0.62f, 0.54f, DeckH + 0.17f), new Vector3(0.42f, 0.2f, 0.24f), Crate); for (int i = 0; i < 14; i++) CarModel.Box(b, P(-0.7f + R() * 1.4f, -0.75f + R() * 1.4f, DeckH + 0.07f), i % 2 == 0 ? new Vector3(0.07f, 0.025f, 0.025f) : new Vector3(0.025f, 0.07f, 0.025f), G(176, 140, 64, 0.2f));
        });

        // kepala lampu sorot: drum bersirip dengan kaca menyala, di garpu putar. Menghadap +x, sumbu putar di (0, 0)
        internal const float LampH = DeckH + 1.46f;
        static Mesh SearchHead() => Get("SearchHead", b =>
        {
            Color Dr = G(64, 70, 66, 0.5f); Tube(b, P(0, 0, DeckH + 0.6f), P(0, 0, LampH - 0.36f), 0.05f, Steel, 8); CarModel.Cyl(b, P(0, 0, LampH - 0.38f), P(0, 0, LampH - 0.32f), 0.16f, 0.16f, SteelL, 14);
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(0, s * 0.33f, LampH - 0.14f), new Vector3(0.10f, 0.03f, 0.42f), SteelL); CarModel.Cyl(b, P(0, s * 0.28f, LampH), P(0, s * 0.37f, LampH), 0.055f, 0.05f, Steel, 10); } CarModel.Box(b, P(0, 0, LampH - 0.33f), new Vector3(0.10f, 0.69f, 0.03f), SteelL);
            b.m = Matrix4x4.TRS(P(0, 0, LampH), Quaternion.Euler(0, -16f, 0), Vector3.one); // menunduk ke tanah
            CarModel.Cyl(b, new Vector3(-0.30f, 0, 0), new Vector3(-0.18f, 0, 0), 0.15f, 0.26f, Dr, 20); CarModel.Cyl(b, new Vector3(-0.18f, 0, 0), new Vector3(0.24f, 0, 0), 0.265f, 0.285f, Dr, 22); for (int i = 0; i < 5; i++) CarModel.Cyl(b, new Vector3(-0.14f + i * 0.065f, 0, 0), new Vector3(-0.115f + i * 0.065f, 0, 0), 0.30f, 0.30f, Steel, 22);
            CarModel.Cyl(b, new Vector3(0.22f, 0, 0), new Vector3(0.28f, 0, 0), 0.315f, 0.315f, SteelL, 22); CarModel.Cyl(b, new Vector3(0.281f, 0, 0), new Vector3(0.287f, 0, 0), 0.27f, 0.27f, new Color(2.4f, 2.5f, 2.7f), 22, null, 3f);
            foreach (float y in new[] { -0.12f, 0.12f }) CarModel.Box(b, new Vector3(0.295f, y, 0), new Vector3(0.012f, 0.016f, 0.54f), Steel); b.m = Matrix4x4.identity;
        });

        // ------------------------------------------------------------ RUMAH SAKIT LAPANGAN: tenda besar bubungan timur-barat, sisi selatan
        // terbuka (kain digulung), atap putih gading berpalang merah, dalamnya terang: ranjang periksa, rak obat, tirai
        internal const float HospW = 6.6f, HospD = 3.4f;
        static Mesh HospitalTent() => Get("HospitalTent", b =>
        {
            const float X = 3.2f, D = 1.62f, Eave = 1.62f, Top = 2.62f; var rnd = new System.Random(17); float Sag(float u) => 0.07f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f));
            foreach (int s in new[] { -1, 1 })
            {
                Sheet(b, (u, v) => P(Mathf.Lerp(-X, X, u) * (1f + 0.02f * (1f - v)), s * Mathf.Lerp(D + 0.26f, 0f, v), Mathf.Lerp(Eave - 0.06f, Top, v) - Sag(u) * Mathf.Sin(v * Mathf.PI) - Sag(u) * 0.6f * v), 40, 10, Canv, 31 + s, 0.12f);
                // lisplang bergelombang di tepi atap
                Sheet(b, (u, v) => P(Mathf.Lerp(-X, X, u) * 1.02f, s * (D + 0.265f + 0.012f * Mathf.Sin(u * 60f)), Eave - 0.06f - (1f - v) * (0.20f + 0.035f * Mathf.Abs(Mathf.Sin(u * 38f)))), 60, 2, Mul(Canv, 0.92f), 37 + s, 0.1f);
                // dinding ujung barat/timur (segi lima) dengan jendela bening digulung
                Sheet(b, (u, v) => { float y = Mathf.Lerp(-D, D, u), hh = Mathf.Lerp(Eave, Top, 1f - Mathf.Abs(y) / D); return P(s * (X - 0.04f + 0.02f * Mathf.Sin(u * 22f)), y, 0.02f + v * (hh - 0.04f)); }, 16, 8, Mul(Canv, 0.88f), 41 + s, 0.5f);
                foreach (float y in new[] { -0.75f, 0.75f }) { CarModel.Box(b, P(s * (X + 0.0f), y, 1.12f), new Vector3(0.03f, 0.72f, 0.5f), G(60, 76, 82, 0.3f)); CarModel.Cyl(b, P(s * (X + 0.03f), y - 0.40f, 1.42f), P(s * (X + 0.03f), y + 0.40f, 1.42f), 0.05f, 0.05f, Mul(Canv, 0.8f), 8); }
                for (int i = 0; i < 5; i++) { float x = -X + i * X * 0.5f; Tube(b, P(x, s * D, 0), P(x, s * D, Eave), 0.030f, SteelL, 6); Tube(b, P(x, s * D, Eave), P(x, 0, Top - 0.05f), 0.022f, SteelL, 5); Peg(b, P(x, s * (D + 0.24f), Eave - 0.08f), new Vector2(x * 1.02f, s * (D + 0.95f))); }
            }
            // dinding utara & gulungan kain di sisi selatan yang terbuka
            Sheet(b, (u, v) => P(Mathf.Lerp(-X, X, u), D - 0.02f + 0.025f * Mathf.Sin(u * 50f), 0.02f + v * (Eave - 0.04f)), 40, 5, Mul(Canv, 0.72f), 47, 0.5f);
            for (int i = 0; i < 4; i++) { float x = -X + X * 0.25f + i * X * 0.5f; CarModel.Cyl(b, P(x - 0.68f, -D - 0.05f, Eave - 0.16f), P(x + 0.68f, -D - 0.05f, Eave - 0.16f), 0.085f, 0.085f, Mul(Canv, 0.84f), 10); foreach (int q in new[] { -1, 1 }) CarModel.Cyl(b, P(x + q * 0.4f - 0.02f, -D - 0.05f, Eave - 0.16f), P(x + q * 0.4f + 0.02f, -D - 0.05f, Eave - 0.16f), 0.092f, 0.092f, G(120, 84, 52), 10); }
            // palang merah besar di kedua lereng atap
            foreach (int s in new[] { -1, 1 })
            {
                var a = P(0, s * (D + 0.26f), Eave - 0.06f); var e = P(0, 0, Top); var up = (e - a).normalized; var nr = Vector3.Cross(Vector3.right, up).normalized; if (nr.z > 0) nr = -nr; var m0 = Vector3.Lerp(a, e, 0.5f) + nr * 0.035f;
                void Patch(Vector3 at, float x, float y, float k, Color q) => b.Quad(at + nr * k - Vector3.right * x - up * y, at + nr * k + Vector3.right * x - up * y, at + nr * k + Vector3.right * x + up * y, at + nr * k - Vector3.right * x + up * y, q, false, nr);
                foreach (float x in new[] { -1.75f, 1.75f }) { var m = m0 + Vector3.right * x; for (int i = 0; i < 24; i++) { float q = i * Mathf.PI / 12f, w = (i + 1) * Mathf.PI / 12f; b.Quad(m, m + (Vector3.right * Mathf.Cos(q) + up * Mathf.Sin(q)) * 0.70f, m + (Vector3.right * Mathf.Cos(w) + up * Mathf.Sin(w)) * 0.70f, m, G(244, 242, 234), false, nr); } Patch(m, 0.50f, 0.17f, 0.02f, RedC); Patch(m, 0.17f, 0.50f, 0.02f, RedC); }
            }
            // lantai terpal hijau, ranjang periksa, rak obat, tirai, lampu gantung
            CarModel.Box(b, P(0, 0, 0.02f), new Vector3(X * 2f - 0.1f, D * 2f, 0.03f), G(64, 84, 78)); for (int i = 0; i < 3; i++) { float x = -2.2f + i * 2.2f; CotAt(b, P(x, 0.25f, 0), i == 1 ? G(98, 150, 168) : G(210, 210, 204)); }
            foreach (float x in new[] { -1.1f, 1.1f }) Sheet(b, (u, v) => P(x + 0.05f * Mathf.Sin(u * 24f), Mathf.Lerp(-0.6f, D - 0.1f, u), 0.18f + v * 1.35f), 14, 3, G(120, 176, 176), 52 + (int)x, 0f);
            for (int k = 0; k < 2; k++) { float x = k == 0 ? -0.55f : 2.75f; foreach (float h in new[] { 0.35f, 0.75f, 1.15f }) { CarModel.Box(b, P(x, 1.36f, h), new Vector3(0.8f, 0.30f, 0.03f), SteelL); for (int i = 0; i < 6; i++) CarModel.Box(b, P(x - 0.32f + i * 0.125f, 1.34f, h + 0.10f), new Vector3(0.09f, 0.12f, 0.10f + 0.08f * (float)rnd.NextDouble()), new[] { White, RedC, G(70, 130, 170), G(220, 180, 70), G(90, 150, 110) }[(i + k) % 5]); } }
            foreach (float x in new[] { -2.1f, 0f, 2.1f }) { Tube(b, P(x, 0, Top - 0.1f), P(x, 0, 2.06f), 0.01f, Black, 4); CarModel.Ball(b, P(x, 0, 2.0f), new Vector3(0.09f, 0.09f, 0.08f), new Color(2.2f, 2.1f, 1.8f), 3f, 8); }
            // papan nama berpalang merah di depan
            CarModel.Box(b, P(0, -D - 0.31f, Eave - 0.02f), new Vector3(2.3f, 0.05f, 0.46f), G(240, 238, 230)); CarModel.Text(b, "POS MEDIS", P(0.16f, -D - 0.345f, Eave - 0.02f), Vector3.right, Vector3.back, 0.046f, RedC); CarModel.Box(b, P(-0.94f, -D - 0.345f, Eave - 0.02f), new Vector3(0.24f, 0.01f, 0.08f), RedC); CarModel.Box(b, P(-0.94f, -D - 0.345f, Eave - 0.02f), new Vector3(0.08f, 0.012f, 0.24f), RedC);
        });

        // tandu lapangan: memanjang arah x, kepala di -x. Permukaan setinggi CotH
        internal const float CotH = 0.46f;
        static void CotAt(MB b, Vector3 o, Color cloth)
        {
            Vector3 A(float x, float y, float h) => o + P(x, y, h);
            foreach (int s in new[] { -1, 1 })
            {
                Tube(b, A(-1.02f, s * 0.36f, CotH - 0.04f), A(1.02f, s * 0.36f, CotH - 0.04f), 0.028f, SteelL, 7); foreach (int e in new[] { -1, 1 }) { Tube(b, A(e * 1.02f, s * 0.36f, CotH - 0.04f), A(e * 1.13f, s * 0.36f, CotH - 0.04f), 0.032f, Black, 7); Tube(b, A(e * 0.78f, s * 0.36f, CotH - 0.06f), A(e * 0.62f, -s * 0.34f, 0f), 0.020f, Steel, 6); }
            }
            Sheet(b, (u, v) => A(Mathf.Lerp(-0.98f, 0.98f, u), Mathf.Lerp(-0.36f, 0.36f, v), CotH - 0.07f * Mathf.Sin(v * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(u * 9f))), 16, 6, cloth, 12, 0f);
            CarModel.Ball(b, A(-0.78f, 0, CotH + 0.02f), new Vector3(0.17f, 0.27f, 0.07f), G(236, 234, 226), 0f, 12);
        }
        static Mesh Cot(int kind) => Get("Cot" + kind, b =>
        {
            CotAt(b, Vector3.zero, new[] { G(88, 98, 62), G(206, 206, 200), G(104, 148, 164), G(88, 98, 62) }[kind % 4]);
            // selimut terlipat di kaki, noda darah di kain
            var bl = new[] { G(128, 52, 46), G(70, 96, 128), G(132, 118, 84), G(96, 72, 110) }[kind % 4]; for (int i = 0; i < 3; i++) CarModel.Ball(b, P(0.86f, 0, CotH + 0.01f + i * 0.045f), new Vector3(0.15f, 0.31f, 0.035f), Mul(bl, 1f - 0.1f * i), 0f, 12);
        });

        // tiang infus + kantong cairan & selang
        static Mesh Drip(int kind) => Get("Drip" + kind, b =>
        {
            for (int i = 0; i < 5; i++) { float a = i * 72f * Mathf.Deg2Rad; Tube(b, P(0, 0, 0.1f), P(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0.04f), 0.014f, SteelL, 5); CarModel.Ball(b, P(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0.03f), Vector3.one * 0.03f, Black, 0f, 6); }
            Tube(b, P(0, 0, 0.06f), P(0, 0, 1.62f), 0.016f, SteelL, 7); Tube(b, P(-0.17f, 0, 1.60f), P(0.17f, 0, 1.60f), 0.012f, SteelL, 5);
            var q = kind == 0 ? G(176, 24, 24, 0.5f) : G(206, 222, 226, 0.3f); CarModel.Ball(b, P(-0.15f, 0, 1.42f), new Vector3(0.075f, 0.035f, 0.14f), q, 0f, 10); if (kind != 1) CarModel.Ball(b, P(0.15f, 0, 1.44f), new Vector3(0.07f, 0.035f, 0.12f), G(206, 222, 226, 0.3f), 0f, 10);
            var pt = new[] { P(-0.15f, 0, 1.28f), P(-0.17f, -0.04f, 0.95f), P(-0.26f, -0.16f, 0.72f), P(-0.40f, -0.30f, 0.60f) }; for (int i = 0; i < 3; i++) Tube(b, pt[i], pt[i + 1], 0.008f, kind == 0 ? G(150, 20, 20) : G(220, 226, 228), 4);
        });

        // meja alat beroda: baki, botol, kapas, lampu kecil, kotak P3K
        static Mesh MedCart() => Get("MedCart", b =>
        {
            foreach (int x in new[] { -1, 1 }) foreach (int y in new[] { -1, 1 }) { Tube(b, P(x * 0.36f, y * 0.22f, 0.06f), P(x * 0.36f, y * 0.22f, 0.84f), 0.016f, SteelL, 6); CarModel.Ball(b, P(x * 0.36f, y * 0.22f, 0.04f), Vector3.one * 0.04f, Black, 0f, 6); }
            foreach (float h in new[] { 0.30f, 0.80f }) CarModel.Box(b, P(0, 0, h), new Vector3(0.80f, 0.52f, 0.025f), G(176, 184, 188, 0.3f)); CarModel.Box(b, P(-0.16f, -0.08f, 0.82f), new Vector3(0.36f, 0.26f, 0.02f), G(120, 170, 180)); for (int i = 0; i < 5; i++) CarModel.Box(b, P(-0.28f + i * 0.06f, -0.08f, 0.84f), new Vector3(0.014f, 0.18f, 0.012f), G(210, 214, 216, 0.2f));
            CarModel.Cyl(b, P(0.16f, 0.12f, 0.81f), P(0.16f, 0.12f, 1.0f), 0.045f, 0.045f, G(120, 62, 30, 0.4f), 10); CarModel.Cyl(b, P(0.27f, 0.12f, 0.81f), P(0.27f, 0.12f, 0.96f), 0.04f, 0.04f, G(210, 226, 230, 0.4f), 10); CarModel.Ball(b, P(0.22f, -0.10f, 0.86f), new Vector3(0.09f, 0.09f, 0.05f), G(240, 240, 236), 0f, 10);
            CarModel.Box(b, P(-0.12f, 0, 0.44f), new Vector3(0.42f, 0.32f, 0.24f), G(236, 234, 228)); CarModel.Box(b, P(-0.12f, -0.165f, 0.44f), new Vector3(0.16f, 0.01f, 0.05f), RedC); CarModel.Box(b, P(-0.12f, -0.165f, 0.44f), new Vector3(0.05f, 0.012f, 0.16f), RedC); CarModel.Box(b, P(-0.12f, 0, 0.565f), new Vector3(0.20f, 0.06f, 0.008f), RedC); CarModel.Box(b, P(-0.12f, 0, 0.567f), new Vector3(0.06f, 0.20f, 0.008f), RedC);
        });

        // tumpukan peti obat berpalang merah
        static Mesh MedCrates() => Get("MedCrates", b =>
        {
            void C(float x, float y, float h, float w, float d, float t, float r, Color q)
            {
                b.m = Matrix4x4.TRS(P(x, y, h), Quaternion.Euler(0, 0, r), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(w, d, t), q); CarModel.Box(b, new Vector3(0, 0, -t * 0.5f), new Vector3(w + 0.02f, d + 0.02f, 0.03f), Mul(q, 0.85f));
                foreach (int s in new[] { -1, 1 }) CarModel.Box(b, new Vector3(s * w * 0.36f, 0, 0), new Vector3(0.04f, d + 0.015f, t + 0.01f), Mul(q, 0.7f)); var f = new Vector3(0, -d * 0.5f - 0.008f, 0); CarModel.Box(b, f, new Vector3(0.22f, 0.01f, 0.07f), RedC); CarModel.Box(b, f, new Vector3(0.07f, 0.012f, 0.22f), RedC);
                var u = new Vector3(0, 0, -t * 0.5f - 0.02f); CarModel.Box(b, u, new Vector3(0.26f, 0.08f, 0.008f), RedC); CarModel.Box(b, u, new Vector3(0.08f, 0.26f, 0.01f), RedC); b.m = Matrix4x4.identity;
            }
            C(-0.40f, 0, 0.24f, 0.78f, 0.56f, 0.46f, 3f, G(232, 230, 222)); C(0.44f, 0.04f, 0.22f, 0.72f, 0.54f, 0.42f, -5f, G(206, 212, 200)); C(-0.28f, 0.02f, 0.66f, 0.62f, 0.46f, 0.36f, -8f, G(226, 222, 210));
            CarModel.Cyl(b, P(0.42f, 0.02f, 0.45f), P(0.42f, 0.02f, 0.98f), 0.09f, 0.09f, G(48, 128, 84, 0.5f), 12); CarModel.Cyl(b, P(0.42f, 0.02f, 0.98f), P(0.42f, 0.02f, 1.07f), 0.05f, 0.03f, SteelL, 10); CarModel.Cyl(b, P(0.62f, 0.06f, 0.45f), P(0.62f, 0.06f, 0.92f), 0.08f, 0.08f, G(48, 128, 84, 0.5f), 12); // tabung oksigen
        });

        // lampu alarm merah berputar di tiang (menyala saat serbuan)
        static Mesh AlarmPost() => Get("AlarmPost", b =>
        {
            CarModel.Box(b, P(0, 0, 0.06f), new Vector3(0.36f, 0.36f, 0.12f), G(120, 116, 108)); Tube(b, P(0, 0, 0.1f), P(0, 0, 2.5f), 0.045f, G(196, 160, 40, 0.7f), 8); for (int i = 0; i < 3; i++) CarModel.Cyl(b, P(0, 0, 0.5f + i * 0.6f), P(0, 0, 0.75f + i * 0.6f), 0.047f, 0.047f, Black, 8);
            CarModel.Cyl(b, P(0, 0, 2.5f), P(0, 0, 2.58f), 0.13f, 0.13f, Steel, 14); CarModel.Ball(b, P(0, 0, 2.68f), new Vector3(0.12f, 0.12f, 0.14f), new Color(1.7f, 0.14f, 0.1f), 3f, 12); var m = P(0, -0.1f, 2.15f); Tube(b, m, m + new Vector3(0, -0.10f, 0), 0.05f, G(212, 210, 200), 10); Tube(b, m + new Vector3(0, -0.10f, 0), m + new Vector3(0, -0.32f, 0), 0.05f, G(212, 210, 200), 14, 0.17f);
        });
    }
}
