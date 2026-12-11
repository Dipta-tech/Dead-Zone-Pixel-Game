// DEAD ZONE - gambar luar ruang: lubang jalan tol yang runtuh, lapangan rumput helipad, dan pintu bangunan tempat zombie keluar.
// Dipakai make_outdoor.ps1 bersama MenuLogo.cs (kelas Nz). C# 5, System.Drawing.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class Outdoor
{
    static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
    static Color C(int a, int r, int g, int b) { return Color.FromArgb(Cl(a), Cl(r), Cl(g), Cl(b)); }
    static int Cl(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
    static void Save(Bitmap b, string f) { b.Save(f, ImageFormat.Png); }

    // ------------------------------------------------------------ jalan putus: 14 x 24 unit, 40 px/unit.
    // Medan kedalaman (aspal, pelat beton, kerikil, tanah, bongkahan miring) dirender dengan sinar miring 34 derajat seperti kamera game.
    class Slab { public double x, y, a, hx, hy, d, gx, gy; }
    public static void Gap(string dst)
    {
        const int S = 40, W = 14 * S, H = 24 * S; const float Deep = 5.4f; float tan = (float)Math.Tan(34 * Math.PI / 180); var rnd = new Random(5); var dep = new float[W * H]; var edge = new float[W * H]; var isSlab = new bool[W * H]; var slabs = new List<Slab>();
        for (int i = 0; i < 26; i++) { double side = i % 2; slabs.Add(new Slab { x = side == 0 ? 3.0 + rnd.NextDouble() * 2.4 : 11.0 - rnd.NextDouble() * 2.4, y = 0.8 + i * 0.88 + rnd.NextDouble() * 0.6, a = (rnd.NextDouble() - 0.5) * 1.4, hx = 0.5 + rnd.NextDouble() * 0.9, hy = 0.4 + rnd.NextDouble() * 0.7, d = 0.7 + rnd.NextDouble() * 1.9, gx = (side == 0 ? 1 : -1) * (0.35 + rnd.NextDouble() * 0.6), gy = (rnd.NextDouble() - 0.5) * 0.5 }); }
        for (int py = 0; py < H; py++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)S, v = (H - 1 - py) / (float)S; float jl = (Nz.F(v / 2.1f, 1.7f, 3, 4) - 0.5f) * 3.2f + (Nz.F(v / 0.45f, 9f, 4, 2) - 0.5f) * 0.5f, jr = (Nz.F(v / 2.1f, 5.7f, 8, 4) - 0.5f) * 3.2f + (Nz.F(v / 0.45f, 4f, 9, 2) - 0.5f) * 0.5f;
                float e = Math.Min(Math.Min(u - (2.5f + jl), 11.5f + jr - u), 23.25f + (Nz.F(u / 0.8f, 3f, 12, 3) - 0.5f) * 0.6f - v); int i = py * W + x; edge[i] = e; if (e <= 0) { dep[i] = 0; continue; }
                float n = Nz.F(u / 0.7f, v / 0.7f, 21, 4), big = Nz.F(u / 2.2f, v / 2.2f, 22, 3); float d = 0.42f + Math.Max(0, e - 0.15f - 0.5f * big) * (1.5f + 2.4f * big) + (n - 0.5f) * 0.7f * Nz.S(0.1f, 0.9f, e); d = Math.Min(Deep, Math.Max(0.40f, d));
                foreach (var s in slabs) { double dx = u - s.x, dy = v - s.y, c = Math.Cos(s.a), q = Math.Sin(s.a), lx = dx * c + dy * q, ly = -dx * q + dy * c; double rough = (n - 0.5) * 0.35; if (Math.Abs(lx) < s.hx + rough && Math.Abs(ly) < s.hy + rough) { float sd = (float)(s.d + lx * s.gx + ly * s.gy) + (n - 0.5f) * 0.08f; if (sd < d && sd > 0.12f) { d = sd; isSlab[i] = true; } } }
                dep[i] = d;
            }
        var px = new int[W * H];
        for (int py = 0; py < H; py++) for (int x = 0; x < W; x++)
            {
                int i = py * W + x; float u = x / (float)S, v = (H - 1 - py) / (float)S;
                if (edge[i] <= 0)
                {   // aspal di tepi lubang: retakan yang menjalar dan bibir yang gompal
                    float far = -edge[i], cr = Nz.Crack(u / 1.5f, v / 1.5f, 31, 0.022f) * Nz.S(2.6f, 0.2f, far), lip = Nz.S(0.10f, 0.02f, far), dk = Nz.S(0.9f, 0f, far) * 0.35f; float a = Math.Max(Math.Max(cr * 0.85f, dk), lip * 0.9f); float l = lip * 0.42f; px[i] = Nz.Rgb(a, l, l * 0.97f, l * 0.92f); continue;
                }
                float hit = Deep; int hi = i; // sinar turun ke utara
                for (float s = 0.02f; s < Deep; s += 0.035f) { int yy = py - (int)(s * tan * S); if (yy < 0) { hit = s; hi = x; break; } int k = yy * W + x; hi = k; if (dep[k] <= s) { hit = s; break; } }
                int hx = hi % W, hy = hi / W; float dl = dep[hy * W + Math.Max(0, hx - 2)], dr = dep[hy * W + Math.Min(W - 1, hx + 2)], du = dep[Math.Max(0, hy - 2) * W + hx], dd = dep[Math.Min(H - 1, hy + 2) * W + hx]; float nx = (dr - dl) * S / 4f, ny = (du - dd) * S / 4f, nl = (float)Math.Sqrt(nx * nx + ny * ny + 1); float lit = Nz.C01((-nx * 0.50f + ny * -0.30f + 0.80f) / nl); bool wall = dep[hi] < hit - 0.10f; if (wall) lit = 0.50f;
                float g = Nz.F(u / 0.12f, (v + hit * 0.9f) / 0.12f, 41, 3), r, gg, b; if (isSlab[hi] && !wall) { r = 0.46f; gg = 0.45f; b = 0.43f; } else if (hit < 0.16f) { r = gg = b = 0.15f; } else if (hit < 0.46f) { r = 0.50f; gg = 0.48f; b = 0.45f; } else if (hit < 0.95f) { r = 0.36f; gg = 0.31f; b = 0.25f; } else { r = 0.27f; gg = 0.20f; b = 0.145f; }
                float fog = (float)Math.Exp(-Math.Max(0, hit - 0.3f) * 0.52f), k2 = (0.22f + 0.95f * lit) * (0.62f + 0.76f * g) * fog; px[i] = Nz.Rgb(1, r * k2 + 0.006f, gg * k2 + 0.008f, b * k2 + 0.014f);
            }
        using (var bm = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            Nz.Set(bm, px);
            using (var g = Graphics.FromImage(bm)) // besi tulangan yang mencuat dari pelat
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int k = 0; k < 60; k++)
                {
                    int py = rnd.Next(H - 20) + 10; bool left = k % 2 == 0; int x = left ? 0 : W - 1; while (x > 0 - 1 && x < W && edge[py * W + x] <= 0.02f) { x += left ? 1 : -1; if (x < 0 || x >= W) break; } if (x <= 4 || x >= W - 5) continue;
                    double len = 12 + rnd.NextDouble() * 30, dir = left ? 1 : -1, sag = rnd.NextDouble() * 18 - 4; var q = new[] { P(x - dir * 3, py), P(x + dir * len * 0.5, py - 2 + sag * 0.3), P(x + dir * len, py + sag) };
                    using (var p = new Pen(C(255, 26, 14, 9), 3.4f)) g.DrawCurve(p, q); using (var p = new Pen(C(255, 128, 72, 42), 1.5f)) g.DrawCurve(p, q);
                }
            }
            Save(bm, dst);
        }
    }

    // ------------------------------------------------------------ rumput helipad: 32 x 28 unit, 36 px/unit. Pusat landasan (14,14), gerbang di sisi timur y 10..18.
    static float PathMask(float u, float v)
    {
        float c = 14f + 0.55f * (float)Math.Sin(u * 0.55f), w = 1.45f + (Nz.F(u / 1.3f, v / 1.3f, 61, 3) - 0.5f) * 1.5f; float m = u > 14f ? Nz.S(w + 0.45f, w - 0.35f, Math.Abs(v - c)) : 0f;
        float q = Math.Max(Math.Abs(u - 14f), Math.Abs(v - 14f)) - 4f; return Math.Max(m, Nz.S(1.25f, 0.35f, q + (Nz.F(u / 0.9f, v / 0.9f, 63, 3) - 0.5f) * 1.2f));
    }
    static float Cover(float u, float v)
    {
        bool gate = v > 10.4f && v < 17.6f; float b = Math.Min(Math.Min(u, v), 28f - v); float n = (Nz.F(u / 0.55f, v / 0.55f, 65, 4) - 0.5f); if (!gate) b = Math.Min(b, 32f - u); else b = Math.Min(b, (32f - u) * 1.1f + 0.1f); return Nz.S(0.45f, 0.80f, b + n * 1.1f);
    }
    public static void Grass(string dst)
    {
        const int S = 36, W = 32 * S, H = 28 * S; var rnd = new Random(9); var px = new int[W * H]; var pm = new float[W * H]; var cv = new float[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float u = x / (float)S, v = (H - 1 - y) / (float)S; int i = y * W + x; pm[i] = PathMask(u, v); cv[i] = Cover(u, v); float n = Nz.F(u / 2.6f, v / 2.6f, 71, 5), f = Nz.F(u / 0.10f, v / 0.10f, 73, 3), dry = Nz.S(0.52f, 0.70f, Nz.F(u / 3.4f, v / 3.4f, 75, 4));
                float k = (0.55f + 0.5f * n) * (0.70f + 0.6f * f); float r = Nz.L(0.16f, 0.34f, dry) * k, g = Nz.L(0.29f, 0.31f, dry) * k, b = Nz.L(0.10f, 0.14f, dry) * k;
                float c0 = 14f + 0.55f * (float)Math.Sin(u * 0.55f), rut = u > 18f ? Math.Max(Nz.S(0.30f, 0.08f, Math.Abs(Math.Abs(v - c0) - 0.72f)), 0) : 0, st = Nz.S(0.66f, 0.74f, Nz.F(u / 0.16f, v / 0.16f, 77, 2)), kd = (0.62f + 0.6f * n) * (0.72f + 0.55f * f) * (1 - 0.38f * rut);
                float dr = 0.40f * kd, dg = 0.315f * kd, db = 0.215f * kd; dr = Nz.L(dr, 0.46f, st * 0.6f); dg = Nz.L(dg, 0.44f, st * 0.6f); db = Nz.L(db, 0.40f, st * 0.6f); px[i] = Nz.Rgb(1, Nz.L(r, dr, pm[i]), Nz.L(g, dg, pm[i]), Nz.L(b, db, pm[i]));
            }
        using (var bm = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            Nz.Set(bm, px);
            using (var g = Graphics.FromImage(bm)) using (var pen = new Pen(Color.Green, 1.4f))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; pen.EndCap = LineCap.Triangle;
                for (int k = 0; k < 120000; k++)
                {
                    int x = rnd.Next(W), y = (int)(k / 120000.0 * (H - 1)); y = Math.Min(H - 1, Math.Max(0, y + rnd.Next(-6, 7))); int i = y * W + x; if (pm[i] > 0.25f + rnd.NextDouble() * 0.5) continue;
                    float n = Nz.F(x / 94f, y / 94f, 71, 3), dry = Nz.S(0.50f, 0.70f, Nz.F(x / 122f, (H - 1 - y) / 122f, 75, 4)); double l = 5 + rnd.NextDouble() * 10, lean = (rnd.NextDouble() - 0.4) * 7, t = 0.55 + rnd.NextDouble() * 0.75;
                    pen.Color = C(210, (int)((46 + 62 * dry + 18 * n) * t), (int)((92 + 4 * dry + 22 * n) * t), (int)((30 + 14 * dry) * t)); g.DrawLine(pen, x, y, (float)(x + lean), (float)(y - l));
                }
                for (int k = 0; k < 420; k++) { int x = rnd.Next(W), y = rnd.Next(H); if (pm[y * W + x] > 0.1f || Nz.F(x / 90f, y / 90f, 81, 3) < 0.5f) continue; var c = k % 3 == 0 ? C(255, 214, 190, 92) : k % 3 == 1 ? C(255, 214, 214, 206) : C(255, 150, 120, 170); using (var br = new SolidBrush(c)) for (int q = 0; q < 4; q++) g.FillEllipse(br, (float)(x + Math.Cos(q * 1.57) * 1.6 - 1.2), (float)(y + Math.Sin(q * 1.57) * 1.6 - 1.2), 2.4f, 2.4f); }
                for (int k = 0; k < 260; k++) { int x = rnd.Next(W), y = rnd.Next(H); double a = rnd.NextDouble() * 6.28; using (var br = new SolidBrush(C(230, 120 + rnd.Next(50), 78 + rnd.Next(30), 34))) g.FillPolygon(br, new[] { P(x - Math.Cos(a) * 4, y - Math.Sin(a) * 4), P(x - Math.Sin(a) * 1.8, y + Math.Cos(a) * 1.8), P(x + Math.Cos(a) * 4, y + Math.Sin(a) * 4), P(x + Math.Sin(a) * 1.8, y - Math.Cos(a) * 1.8) }); } // daun kering
            }
            var o = Nz.Get(bm); for (int i = 0; i < o.Length; i++) o[i] = (o[i] & 0xFFFFFF) | ((int)(255 * cv[i]) << 24); Nz.Set(bm, o); Save(bm, dst);
        }
    }

    // ------------------------------------------------------------ pintu: kusen + ruang gelap (1,0 x 1,66 unit) dan daun baja (0,76 x 1,52 unit), 128 px/unit
    static void Grime(Bitmap b, int seed, float amt) { var p = Nz.Get(b); for (int i = 0; i < p.Length; i++) { int a = (p[i] >> 24) & 255; if (a == 0) continue; int x = i % b.Width, y = i / b.Width; float n = 0.72f + 0.5f * Nz.F(x / 26f, y / 34f, seed, 4) + 0.16f * (Nz.V(x / 1.6f, y / 1.6f, seed + 2) - 0.5f), rust = Nz.S(0.58f, 0.70f, Nz.F(x / 30f, y / 46f, seed + 5, 4)) * amt; float r = ((p[i] >> 16) & 255) / 255f * n, g = ((p[i] >> 8) & 255) / 255f * n, c = (p[i] & 255) / 255f * n; p[i] = Nz.Rgb(a / 255f, Nz.L(r, 0.30f * n, rust), Nz.L(g, 0.15f * n, rust), Nz.L(c, 0.08f * n, rust)); } Nz.Set(b, p); }
    public static void DoorDark(string dst)
    {
        const int W = 128, H = 212; using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; using (var f = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(255, 96, 98, 100), C(255, 58, 58, 60), 90f)) g.FillRectangle(f, 0, 0, W, H); g.FillRectangle(Brushes.Black, 10, 12, 108, 200); }
            Grime(b, 5, 0.8f);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; var hole = new Rectangle(14, 16, 100, 196); using (var f = new LinearGradientBrush(hole, C(255, 7, 6, 9), C(255, 22, 15, 13), 90f)) g.FillRectangle(f, hole); g.SetClip(hole);
                using (var f = new SolidBrush(C(255, 15, 12, 14))) { g.FillPolygon(f, new[] { P(14, 16), P(40, 46), P(40, 172), P(14, 212) }); g.FillPolygon(f, new[] { P(114, 16), P(88, 46), P(88, 172), P(114, 212) }); } using (var f = new LinearGradientBrush(new Rectangle(14, 170, 100, 42), C(255, 16, 11, 10), C(255, 62, 42, 32), 90f)) g.FillPolygon(f, new[] { P(40, 172), P(88, 172), P(114, 212), P(14, 212) });
                using (var gp = new GraphicsPath()) { gp.AddEllipse(24, 40, 80, 120); using (var pg = new PathGradientBrush(gp)) { pg.CenterColor = C(95, 150, 38, 22); pg.SurroundColors = new[] { C(0, 150, 38, 22) }; g.FillPath(pg, gp); } } // lampu darurat merah jauh di dalam
                g.ResetClip(); using (var p = new Pen(C(255, 136, 138, 140), 2)) g.DrawLine(p, 11, 13, 117, 13); using (var p = new Pen(C(200, 12, 10, 12), 3)) g.DrawRectangle(p, 13, 15, 102, 210);
            }
            Save(b, dst);
        }
    }
    public static void DoorLeaf(string dst)
    {
        const int W = 98, H = 194; using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; using (var f = new LinearGradientBrush(new Rectangle(0, 0, W, H), C(255, 108, 112, 110), C(255, 66, 70, 70), 90f)) g.FillRectangle(f, 0, 0, W, H);
                foreach (var r in new[] { new Rectangle(12, 92, 74, 40), new Rectangle(12, 140, 74, 42) }) { using (var f = new SolidBrush(C(255, 74, 78, 77))) g.FillRectangle(f, r); using (var p = new Pen(C(255, 44, 46, 46), 2)) g.DrawRectangle(p, r); using (var p = new Pen(C(255, 140, 144, 142), 1.5f)) { g.DrawLine(p, r.X, r.Bottom + 1, r.Right, r.Bottom + 1); g.DrawLine(p, r.Right + 1, r.Y, r.Right + 1, r.Bottom); } }
                var w = new Rectangle(24, 18, 50, 58); using (var f = new LinearGradientBrush(w, C(255, 26, 34, 40), C(255, 12, 14, 18), 60f)) g.FillRectangle(f, w); using (var p = new Pen(C(255, 40, 42, 42), 4)) g.DrawRectangle(p, w); using (var p = new Pen(C(150, 176, 196, 206), 1.2f)) { var rnd = new Random(3); for (int i = 0; i < 9; i++) { double a = i * 0.7 + rnd.NextDouble() * 0.4, l = 12 + rnd.NextDouble() * 22; g.SetClip(w); g.DrawLine(p, 52, 44, (float)(52 + Math.Cos(a) * l), (float)(44 + Math.Sin(a) * l)); g.ResetClip(); } }
                using (var p = new Pen(C(255, 150, 152, 150), 4)) g.DrawLine(p, 86, 92, 86, 116); using (var p = new Pen(C(255, 34, 34, 34), 2)) g.DrawRectangle(p, 1, 1, W - 3, H - 3);
            }
            Grime(b, 15, 1f);
            using (var g = Graphics.FromImage(b)) // bekas tangan berdarah
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; using (var f = new SolidBrush(C(205, 92, 10, 9))) { g.FillEllipse(f, 34, 104, 22, 20); for (int i = 0; i < 4; i++) { var st = g.Save(); g.TranslateTransform(37 + i * 5.6f, 106); g.RotateTransform(-16 + i * 11); g.FillEllipse(f, -2.4f, -18, 4.8f, 18); g.Restore(st); } for (int i = 0; i < 4; i++) g.FillRectangle(f, 37 + i * 5, 118, 2, 18 + i * 9 % 20); }
            }
            Save(b, dst);
        }
    }
}
