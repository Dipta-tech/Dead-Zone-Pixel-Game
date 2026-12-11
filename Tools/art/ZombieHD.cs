// DEAD ZONE - zombie gendut (bloater) & zombie merangkak (crawler) digambar HD dengan anggota badan terpisah,
// jadi kaki, tangan, perut, kepala, dan rambutnya benar-benar bergerak. Dipakai make_zombie_walk.ps1.
// Rancangan 256 x 256 (garis tanah y = 250) di bidang 300 x 300 supaya tangan tidak terpotong; dirender 2x lalu diperkecil. Menghadap kanan.
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CityArt.cs + CityHD.cs + Walk.cs.
using System;
using System.Collections.Generic;

public static class ZombieHD
{
    const int S = 600, OX = 44, OY = 88; const double K = 2, Ground = 250;
    static float[] b;
    static double C1(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double a, double c, double v) { v = C1((v - a) / (c - a)); return v * v * (3 - 2 * v); }
    static double L(double a, double c, double t) { return a + (c - a) * t; }
    static double Rad(double d) { return d * Math.PI / 180; }
    static double Nz(double x, double y, int s) { return N.V(x + 4096, y + 4096, 16, 8192, s) * 0.55 + N.V(x + 4096, y + 4096, 6, 8190, s + 7) * 0.3 + N.V(x + 4096, y + 4096, 3, 8190, s + 13) * 0.15; }

    static void Over(int x, int y, double r, double g, double bl, double a)
    {
        x += OX; y += OY;
        if (a <= 0.003 || x < 0 || y < 0 || x >= S || y >= S) return;
        if (a > 1) a = 1; int i = (x + y * S) * 4; float q = (float)(1 - a);
        b[i] = (float)(r * a) + b[i] * q; b[i + 1] = (float)(g * a) + b[i + 1] * q; b[i + 2] = (float)(bl * a) + b[i + 2] * q; b[i + 3] = (float)a + b[i + 3] * q;
    }

    // warna kulit/kain bergaya lukisan: gelap kebiruan di bayangan, hangat di sisi terang, sedikit berlapis
    static void Paint(int x, int y, uint c, double nx, double ny, double n, double cov, double gloss)
    {
        double nz = Math.Sqrt(Math.Max(0, 1 - nx * nx - ny * ny));
        double lit = 0.10 + 1.02 * Math.Max(0, -nx * 0.46 - ny * 0.62 + nz * 0.55) + (n - 0.5) * 0.95;
        double dirt = Sm(0.56, 0.72, N.V(x + 8000, y + 8000, 22, 8184, 5) * 0.6 + N.V(x + 8000, y + 8000, 7, 8190, 9) * 0.4); lit *= 1 - 0.28 * dirt; // noda
        lit = L(lit, Math.Round(lit * 5) / 5, 0.7); lit = lit < 0.13 ? 0.13 : lit > 1.12 ? 1.12 : lit;
        double hl = gloss * Math.Pow(Math.Max(0, -nx * 0.45 - ny * 0.6 + nz * 0.66), 14) * 150, sh = C1(0.62 - lit);
        Over(x, y, Math.Min(255, Cv.R(c) * lit * (1 - sh * 0.35) + hl), Math.Min(255, Cv.G(c) * lit * (1 - sh * 0.15) + hl), Math.Min(255, Cv.B(c) * lit * (1 + sh * 0.35) + hl * 0.8), cov);
    }
    const double Line = 2.3; // tebal garis tepi

    static void Cap(double x0, double y0, double r0, double x1, double y1, double r1, uint c, int seed) { Cap(x0, y0, r0, x1, y1, r1, c, seed, 0.15, true); }
    static void Cap(double x0, double y0, double r0, double x1, double y1, double r1, uint c, int seed, double gloss, bool line) { Cap(x0, y0, r0, x1, y1, r1, c, seed, gloss, line ? 0 : 1, 2); }
    static void Cap(double x0, double y0, double r0, double x1, double y1, double r1, uint c, int seed, double gloss, int from, int to)
    {
        x0 *= K; y0 *= K; r0 *= K; x1 *= K; y1 *= K; r1 *= K; double o = Line * K, dx = x1 - x0, dy = y1 - y0, len2 = Math.Max(1e-6, dx * dx + dy * dy), len = Math.Sqrt(len2), m = Math.Max(r0, r1) * 1.2 + o + 2;
        for (int pass = from; pass < to; pass++)
            for (int y = (int)(Math.Min(y0, y1) - m); y <= Math.Max(y0, y1) + m; y++)
                for (int x = (int)(Math.Min(x0, x1) - m); x <= Math.Max(x0, x1) + m; x++)
                {
                    double px = x + 0.5 - x0, py = y + 0.5 - y0, t = C1((px * dx + py * dy) / len2), r = L(r0, r1, t), qx = px - dx * t, qy = py - dy * t, d = Math.Sqrt(qx * qx + qy * qy);
                    double al = (px * dx + py * dy) / len, ac = (px * -dy + py * dx) / len;
                    if (d > r * 0.7) d -= (N.V(al * 0.9 + 4096, ac * 0.5 + 4096, 9, 8190, seed + 3) - 0.5) * r * 0.34;
                    if (pass == 0) { Over(x, y, 12, 10, 18, C1(r + o - d + 0.5)); continue; }
                    if (d > r + 1) continue;
                    Paint(x, y, c, qx / Math.Max(1, r), qy / Math.Max(1, r), Nz(al * 0.8, ac * 1.1, seed), C1(r - d + 0.5), gloss);
                }
    }

    static void Limb(double x0, double y0, double r0, double x1, double y1, double r1, double x2, double y2, double r2, uint c, int seed)
    {
        Cap(x0, y0, r0, x1, y1, r1, c, seed, 0, 0, 1); Cap(x1, y1, r1, x2, y2, r2, c, seed + 1, 0, 0, 1);
        Cap(x1, y1, r1, x2, y2, r2, c, seed + 1, 0.12, 1, 2); Cap(x0, y0, r0, x1, y1, r1 * 0.98, c, seed, 0.12, 1, 2);
    }

    class Frame2 { public double cx, cy, rx, ry, a; public double X(double u, double v) { return cx + u * rx * Math.Cos(a) - v * ry * Math.Sin(a); } public double Y(double u, double v) { return cy + u * rx * Math.Sin(a) + v * ry * Math.Cos(a); } }
    static Frame2 F(double cx, double cy, double rx, double ry, double deg) { return new Frame2 { cx = cx, cy = cy, rx = rx, ry = ry, a = Rad(deg) }; }
    static void Ell(Frame2 f, uint c, int seed, double gloss, bool line)
    {
        double cx = f.cx * K, cy = f.cy * K, rx = f.rx * K, ry = f.ry * K, ca = Math.Cos(f.a), sa = Math.Sin(f.a), o = Line * K, m = Math.Max(rx, ry) + o + 2, mn = Math.Min(rx, ry);
        for (int pass = line ? 0 : 1; pass < 2; pass++)
            for (int y = (int)(cy - m); y <= cy + m; y++)
                for (int x = (int)(cx - m); x <= cx + m; x++)
                {
                    double px = x + 0.5 - cx, py = y + 0.5 - cy, u = (px * ca + py * sa), v = (-px * sa + py * ca), q = Math.Sqrt(u * u / (rx * rx) + v * v / (ry * ry)), d = (q - 1) * mn; if (q > 0.7) d -= (N.V(u * 0.8 + 4096, v * 0.8 + 4096, 14, 8190, seed + 3) - 0.5) * Math.Min(9, mn * 0.22);
                    if (pass == 0) { Over(x, y, 12, 10, 18, C1(o - d + 0.5)); continue; }
                    if (d > 1) continue;
                    double nu = u / rx, nv = v / ry;
                    Paint(x, y, c, nu * ca - nv * sa, nu * sa + nv * ca, Nz(nu * f.rx * 1.3, nv * f.ry * 1.3, seed), C1(0.5 - d), gloss);
                }
    }
    static void Dot(double x, double y, double r, uint c, double a) // bulatan polos
    {
        x *= K; y *= K; r *= K;
        for (int j = (int)(y - r - 1); j <= y + r + 1; j++) for (int i = (int)(x - r - 1); i <= x + r + 1; i++)
            { double d = Math.Sqrt((i + 0.5 - x) * (i + 0.5 - x) + (j + 0.5 - y) * (j + 0.5 - y)); Over(i, j, Cv.R(c), Cv.G(c), Cv.B(c), C1(r - d + 0.5) * a); }
    }
    static void Glow(double x, double y, double r, uint c, double a)
    {
        x *= K; y *= K; r *= K;
        for (int j = (int)(y - r); j <= y + r; j++) for (int i = (int)(x - r); i <= x + r; i++)
            { double d = Math.Sqrt((i + 0.5 - x) * (i + 0.5 - x) + (j + 0.5 - y) * (j + 0.5 - y)) / r; if (d < 1 && i + OX >= 0 && j + OY >= 0 && i + OX < S && j + OY < S && b[(i + OX + (j + OY) * S) * 4 + 3] > 0.5f) Over(i, j, Cv.R(c), Cv.G(c), Cv.B(c), (1 - d) * (1 - d) * a); }
    }
    static void Stroke(double x0, double y0, double x1, double y1, double r0, double r1, uint c, double a)
    {
        int n = (int)(Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)) / Math.Max(0.35, Math.Min(r0, r1) * 0.5)) + 1;
        for (int i = 0; i <= n; i++) { double t = i / (double)n; Dot(L(x0, x1, t), L(y0, y1, t), L(r0, r1, t), c, a); }
    }
    // sendi dua ruas: mengembalikan siku/lutut. side = +1/-1 arah tekuk
    static double[] Ik(double x0, double y0, ref double x1, ref double y1, double a, double c, double side)
    {
        double dx = x1 - x0, dy = y1 - y0, d = Math.Sqrt(dx * dx + dy * dy), mx = (a + c) * 0.995;
        if (d > mx) { x1 = x0 + dx * mx / d; y1 = y0 + dy * mx / d; dx = x1 - x0; dy = y1 - y0; d = mx; }
        d = Math.Max(d, Math.Abs(a - c) + 0.5);
        double t = (a * a - c * c + d * d) / (2 * d), h = Math.Sqrt(Math.Max(0, a * a - t * t));
        return new[] { x0 + dx / d * t - dy / d * h * side, y0 + dy / d * t + dx / d * h * side };
    }
    static void Begin() { b = new float[S * S * 4]; }
    static Cv End()
    {
        var o = new Cv(S, S);
        for (int i = 0; i < S * S; i++) { float a = b[i * 4 + 3]; if (a > 0.004f) o.p[i] = Cv.C((int)(b[i * 4] / a), (int)(b[i * 4 + 1] / a), (int)(b[i * 4 + 2] / a), (int)(Math.Min(1, a) * 255)); }
        return o;
    }

    // ------------------------------------------------------------------ ZOMBIE GENDUT
    static readonly uint Skin = Cv.C(150, 176, 92), SkinD = Cv.C(112, 134, 76), Pants = Cv.C(74, 78, 104), Shoe = Cv.C(66, 50, 44), Pus = Cv.C(236, 236, 92), Meat = Cv.C(150, 34, 34), Cloth = Cv.C(150, 92, 70);
    class BPose { public double fx0, fy0, fx1, fy1, sh, bob, tilt, sx = 1, sy = 1, a0, e0, a1, e1, hx, hy, ht, mouth = 0.3, pulse; }

    static void Arm(double x, double y, double a, double e, uint c, int seed)
    {
        // a, e: sudut dari arah bawah, positif = ke depan (kanan)
        double ex = x + Math.Sin(Rad(a)) * 34, ey = y + Math.Cos(Rad(a)) * 34, hx = ex + Math.Sin(Rad(e)) * 32, hy = ey + Math.Cos(Rad(e)) * 32;
        for (int f = 0; f < 4; f++) { double g = Rad(e + (f - 1.5) * 24); Cap(hx + Math.Sin(g) * 4, hy + Math.Cos(g) * 4, 4, hx + Math.Sin(g) * 14, hy + Math.Cos(g) * 14, 2.2, c, seed + 3 + f); }
        Limb(x, y, 15.5, ex, ey, 11.5, hx, hy, 8, c, seed); Cap(hx - 1, hy - 1, 7.5, hx + Math.Sin(Rad(e)) * 5, hy + Math.Cos(Rad(e)) * 5, 7.5, c, seed + 2, 0.1, false);
    }
    static void Leg(double hx, double hy, double fx, double fy, uint c, uint shoe, int seed)
    {
        double ax = fx, ay = fy - 12; var k = Ik(hx, hy, ref ax, ref ay, 30, 30, -1);
        Cap(ax + 1, ay + 6, 8.5, ax + 14, ay + 7, 6.5, shoe, seed + 2); Limb(hx, hy, 21, k[0], k[1], 16.5, ax, ay, 12, c, seed);
        for (int i = 0; i < 5; i++) { double q = ax - 10 + i * 5; Stroke(q, ay - 1, q + 1, ay + 4 + (i * 7 % 5), 1.6, 0.8, Cv.Mul(c, 0.55), 1); }
    }

    static Cv Bloater(BPose p)
    {
        Begin(); double X = 122 + p.sh, Y = 142 + p.bob;
        var bl = F(X, Y, 68 * p.sx, 60 * p.sy, p.tilt);
        Arm(bl.X(0.70, -0.52), bl.Y(0.70, -0.52), p.a1, p.e1, SkinD, 40);
        Leg(142 + p.sh * 0.8, 192 + p.bob, p.fx1, p.fy1, Cv.Mul(Pants, 0.72), Cv.Mul(Shoe, 0.75), 20);
        Leg(102 + p.sh * 0.8, 192 + p.bob, p.fx0, p.fy0, Pants, Shoe, 10);
        // leher & kepala di belakang puncak perut
        double hx = 138 + p.sh * 1.5 + p.hx, hy = 66 + p.bob * 1.15 + p.hy;
        Cap(bl.X(0.16, -0.78), bl.Y(0.16, -0.78), 25, hx - 2, hy + 12, 17, SkinD, 50);
        Ell(bl, Skin, 60, 0.35, true);
        // lipatan bawah perut + celana
        var rnd = new Random(91);
        for (int i = 0; i <= 26; i++) { double u = -0.74 + i * 0.057, v = 0.60 + 0.10 * Math.Cos(u * 2.2); Dot(bl.X(u, v), bl.Y(u, v), 2.2, Cv.C(62, 72, 44), 0.55); }
        // kaos sobek menggantung di bahu: jumbai menutup dada atas
        for (int i = 0; i < 46; i++)
        {
            double u = -0.82 + i * 0.0365, top = -Math.Sqrt(Math.Max(0, 0.97 - u * u)), len = 0.16 + 0.12 * Math.Abs(Math.Sin(i * 1.7)) + 0.10 * Math.Abs(Math.Sin(i * 0.6)); if (Math.Abs(u) > 0.78) len *= 0.5;
            double v1 = top + len; Stroke(bl.X(u, top + 0.02), bl.Y(u, top + 0.02), bl.X(u, v1), bl.Y(u, v1), 2.6, 1.3, Cv.Mul(Cloth, 0.62 + 0.38 * Math.Abs(Math.Sin(i * 0.9 + 1)) - 0.25 * Math.Max(0, u)), 1);
        }
        for (int v = 0; v < 8; v++) // urat
        {
            double u = (rnd.NextDouble() - 0.5) * 1.3, w = (rnd.NextDouble() - 0.35) * 1.0, a = rnd.NextDouble() * 6.28;
            for (int s = 0; s < 9; s++) { double u2 = u + Math.Cos(a) * 0.075, w2 = w + Math.Sin(a) * 0.075; a += (rnd.NextDouble() - 0.5) * 1.3; if (u2 * u2 + w2 * w2 > 0.8) break; Stroke(bl.X(u, w), bl.Y(u, w), bl.X(u2, w2), bl.Y(u2, w2), 1.5 - s * 0.1, 1.4 - s * 0.1, Cv.C(84, 66, 92), 0.6); u = u2; w = w2; }
        }
        double[,] pu = { { -0.42, 0.02, 8 }, { 0.05, -0.18, 10 }, { 0.48, -0.05, 9 }, { 0.30, 0.30, 7 }, { -0.12, 0.36, 8.5 }, { -0.58, 0.32, 6 }, { 0.62, 0.30, 5.5 }, { -0.20, -0.30, 5 }, { 0.36, -0.40, 5.5 }, { 0.10, 0.62, 5 } };
        for (int i = 0; i < 10; i++)
        {
            double r = pu[i, 2] * (1 + 0.14 * Math.Sin(p.pulse + i * 1.9)), x = bl.X(pu[i, 0], pu[i, 1]), y = bl.Y(pu[i, 0], pu[i, 1]);
            Glow(x, y, r * 2.6, Cv.C(226, 240, 90), 0.45); Dot(x, y, r + 2, Cv.C(128, 70, 62), 0.8); Ell(F(x, y, r, r * 0.94, 0), Pus, 70 + i, 1.2, false);
        }
        // luka robek di perut
        Ell(F(bl.X(0.18, 0.10), bl.Y(0.18, 0.10), 11, 7, p.tilt + 12), Meat, 90, 0.8, true);
        for (int i = 0; i < 3; i++) Stroke(bl.X(0.10 + i * 0.07, 0.15), bl.Y(0.10 + i * 0.07, 0.15), bl.X(0.10 + i * 0.07, 0.30 + i % 2 * 0.1), bl.Y(0.10 + i * 0.07, 0.30 + i % 2 * 0.1), 1.8, 0.9, Meat, 0.85);
        // kepala
        var hd = F(hx, hy, 24, 26, p.ht); Ell(hd, Skin, 100, 0.4, true);
        Ell(F(hd.X(0.18, 0.62), hd.Y(0.18, 0.62), 19, 12 + p.mouth * 4, p.ht), Skin, 104, 0.2, false); // dagu berlipat
        Ell(F(hd.X(-0.78, 0.08), hd.Y(-0.78, 0.08), 5, 7, p.ht), SkinD, 101, 0.2, true); // telinga
        for (int i = 0; i < 2; i++)
        {
            double ex = hd.X(i == 0 ? 0.08 : 0.68, -0.06), ey = hd.Y(i == 0 ? 0.08 : 0.68, -0.06);
            Dot(ex, ey, i == 0 ? 6.4 : 5.4, Cv.C(46, 40, 40), 0.9); Dot(ex, ey, i == 0 ? 4 : 3.4, Cv.C(255, 232, 120), 1); Dot(ex + 1, ey + 0.3, 1.4, Cv.C(60, 10, 0), 1);
        }
        Stroke(hd.X(-0.22, -0.36), hd.Y(-0.22, -0.36), hd.X(0.30, -0.24), hd.Y(0.30, -0.24), 2, 2, Cv.C(70, 80, 46), 0.9); Stroke(hd.X(0.50, -0.24), hd.Y(0.50, -0.24), hd.X(0.92, -0.34), hd.Y(0.92, -0.34), 1.8, 1.4, Cv.C(70, 80, 46), 0.9);
        double mx = hd.X(0.40, 0.48), my = hd.Y(0.40, 0.48), mh = 3 + p.mouth * 9;
        Ell(F(mx, my, 10, mh, p.ht), Cv.C(60, 12, 16), 102, 0, true);
        for (int i = 0; i < 4; i++) { Stroke(mx - 7 + i * 4.6, my - mh + 1, mx - 7 + i * 4.6, my - mh + 4, 1.5, 0.9, Cv.C(226, 214, 168), 1); if (i % 2 == 1) Stroke(mx - 7 + i * 4.6, my + mh - 1, mx - 7 + i * 4.6, my + mh - 4, 1.4, 0.8, Cv.C(206, 192, 150), 1); }
        Stroke(mx + 3, my + mh, mx + 3 - p.sh * 0.3, my + mh + 11 + 4 * Math.Sin(p.pulse), 1.6, 1.0, Cv.C(184, 226, 90), 0.8);
        for (int i = 0; i < 5; i++) Stroke(hd.X(-0.5 + i * 0.2, -0.9 + 0.06 * Math.Abs(i - 2)), hd.Y(-0.5 + i * 0.2, -0.9 + 0.06 * Math.Abs(i - 2)), hd.X(-0.66 + i * 0.22, -1.16), hd.Y(-0.66 + i * 0.22, -1.16), 1.2, 0.5, Cv.C(40, 36, 34), 1);
        Arm(bl.X(-0.66, -0.50), bl.Y(-0.66, -0.50), p.a0, p.e0, Skin, 30);
        return End();
    }

    public static List<Cv> BloaterWalk(int n)
    {
        var l = new List<Cv>();
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n, c = Math.Cos(p), s = Math.Sin(p), b2 = Math.Cos(2 * p - 0.9); // b2: guncangan perut terlambat
            l.Add(Bloater(new BPose { fx0 = 96 + 17 * s, fy0 = Ground - 20 * Math.Max(0, c), fx1 = 146 - 17 * s, fy1 = Ground - 20 * Math.Max(0, -c),
                sh = 8 * c, bob = -6 * Math.Abs(c) + 3, tilt = 5.5 * c, sx = 1 + 0.035 * b2, sy = 1 - 0.045 * b2,
                a0 = -14 - 30 * s, e0 = 6 - 34 * s, a1 = 24 + 26 * s, e1 = 46 + 30 * s, hx = 4 * Math.Cos(p - 0.6), hy = 2 * Math.Sin(2 * p), ht = -7 * Math.Cos(p - 0.5), mouth = 0.35 + 0.15 * s, pulse = p }));
        }
        return l;
    }
    public static List<Cv> BloaterIdle(int n)
    {
        var l = new List<Cv>();
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n, s = Math.Sin(p);
            l.Add(Bloater(new BPose { fx0 = 94, fy0 = Ground, fx1 = 150, fy1 = Ground, sh = 2 * Math.Cos(p), bob = -2 * s, tilt = 1.5 * Math.Cos(p), sx = 1 + 0.03 * s, sy = 1 + 0.035 * s,
                a0 = -12 - 5 * s, e0 = 4 - 7 * s, a1 = 20 + 5 * s, e1 = 36 + 7 * s, hx = 1.5 * Math.Cos(p - 0.7), hy = -1.5 * s, ht = 5 * Math.Sin(p - 0.8), mouth = 0.25 + 0.15 * s, pulse = p }));
        }
        return l;
    }
    public static List<Cv> BloaterAttack()
    {
        // sh, bob, tilt, sx, sy, a0, e0, a1, e1, mulut
        double[][] k = {
            new[] { -5.0, 0, -4, 1.01, 1.01, -60, -80, 70, 110, 0.5 }, new[] { -11.0, 2, -8, 1.04, 1.03, -120, -140, 120, 150, 0.7 }, new[] { -15.0, 4, -11, 1.07, 1.05, -150, -172, 148, 172, 0.9 }, new[] { -16.0, 4, -12, 1.09, 1.07, -156, -178, 152, 176, 1.0 },
            new[] { 14.0, 2, 12, 1.02, 0.96, 92, 78, 88, 74, 1.0 }, new[] { 19.0, 7, 15, 1.05, 0.91, 58, 34, 60, 34, 0.8 }, new[] { 12.0, 4, 8, 0.98, 1.03, 34, 22, 46, 36, 0.5 }, new[] { 4.0, 1, 3, 1.0, 1.0, 6, 12, 30, 42, 0.4 } };
        var l = new List<Cv>();
        for (int i = 0; i < 8; i++) { var q = k[i]; double st = i >= 4 && i < 7 ? 12 : 0; l.Add(Bloater(new BPose { fx0 = 92, fy0 = Ground, fx1 = 152 + st, fy1 = Ground, sh = q[0], bob = q[1], tilt = q[2], sx = q[3], sy = q[4], a0 = q[5], e0 = q[6], a1 = q[7], e1 = q[8], hx = q[0] * 0.4, ht = q[2] * 0.9, mouth = q[9], pulse = i })); }
        return l;
    }

    // ------------------------------------------------------------------ ZOMBIE MERANGKAK
    static readonly uint Pale = Cv.C(186, 198, 184), PaleD = Cv.C(122, 134, 138), Dress = Cv.C(198, 190, 172), Hair = Cv.C(34, 28, 40), Claw = Cv.C(60, 46, 44), Blood = Cv.C(142, 22, 24);
    class CPose { public double ch, cx, pv, h0x, h0y, h1x, h1y, f0x, f0y, f1x, f1y, hx, hy, sway, fly, jaw = 0.3; }

    static void CArm(double x, double y, double hx, double hy, uint c, int seed, double reach)
    {
        double tx = hx, ty = hy; var e = Ik(x, y, ref hx, ref hy, 44, 50, 1); var e2 = Ik(x, y, ref tx, ref ty, 44, 50, -1);
        if ((e2[1] < e[1]) == (reach < 0.5)) e = e2; // merangkak: siku di atas; menerjang: siku di bawah supaya wajah terlihat
        for (int f = 0; f < 4; f++) // jari panjang bercakar
        {
            double a = Rad(L(64 + f * 16, 78 + f * 12, reach)), fx = hx + Math.Sin(a) * 13, fy = hy + Math.Cos(a) * 9 * (1 - reach) + (f - 1.5) * 5 * reach;
            Cap(hx, hy, 3.4, fx, fy, 2.3, c, seed + 4 + f); Stroke(fx, fy, fx + 7, fy + 3 * (1 - reach), 1.8, 0.6, Claw, 1);
        }
        Limb(x, y, 8.5, e[0], e[1], 5.6, hx, hy, 3.9, c, seed); Cap(e[0] - 1, e[1] - 1, 5.6, e[0] + 1, e[1], 5.4, Cv.Mul(c, 1.1), seed + 2, 0.1, false); Cap(hx - 2, hy, 4.6, hx + 2, hy, 4.4, c, seed + 8, 0, false);
    }
    static void CLeg(double x, double y, double fx, double fy, uint c, int seed)
    {
        var k = Ik(x, y, ref fx, ref fy, 42, 42, 1); if (k[1] > Math.Max(y, fy)) k = Ik(x, y, ref fx, ref fy, 42, 42, -1);
        Cap(fx, fy, 5, fx - 13, fy + 1.5, 3.6, c, seed + 3); Limb(x, y, 11.5, k[0], k[1], 7, fx, fy, 4.4, c, seed);
        Dot(k[0] + 1, k[1] - 1, 3, Blood, 0.5); Stroke(k[0] + 1, k[1], k[0] - 2, k[1] + 12, 1.4, 0.6, Blood, 0.5);
    }

    static Cv Crawler(CPose p)
    {
        Begin();
        double px = 78 + p.cx * 0.6, py = 206 + p.pv, cx = 146 + p.cx, cy = 198 + p.ch, sx = cx + 10, sy = cy - 4, hx = 184 + p.cx + p.hx, hy = 192 + p.ch + p.hy;
        CArm(sx + 4, sy, p.h1x, p.h1y, PaleD, 30, p.fly); CLeg(px + 4, py, p.f1x, p.f1y, PaleD, 40);
        // badan kurus bergaun sobek
        double mx = (px + cx) / 2, my = (py + cy) / 2 - 5;
        Cap(px, py, 19, mx, my, 17, Dress, 10); Cap(mx, my, 17, cx, cy, 22, Dress, 10, 0.1, true); Cap(px, py, 18, mx, my, 16, Dress, 10, 0.1, false);
        for (int i = 0; i < 15; i++) // ujung gaun berjumbai
        {
            double t = i / 14.0, x = L(px - 12, cx + 8, t), y = L(py, cy, t) + 14, ln = 8 + 9 * Math.Abs(Math.Sin(i * 1.9));
            Stroke(x, y, x - 3 - p.sway * 0.5 * Math.Sin(i * 0.8 + 1), y + ln, 3, 1, Cv.Mul(Dress, 0.45 + 0.28 * Math.Abs(Math.Sin(i * 2.3))), 1);
        }
        for (int i = 0; i < 7; i++) { double t = 0.12 + i * 0.13, x = L(px, cx, t), y = L(py, cy, t) - 15 - 5 * Math.Sin(t * 3.14); Dot(x + 0.8, y + 1.6, 3.6, Cv.C(70, 62, 66), 0.9); Ell(F(x, y, 3.4, 2.4, -8), Pale, 60 + i, 0.2, false); } // tulang punggung
        for (int i = 0; i < 4; i++) { double x = cx - 22 + i * 9, y = cy - 8 + i * 0.5; Stroke(x, y, x - 4, y + 18, 1.6, 1.1, Cv.C(96, 86, 84), 0.75); } // rusuk
        double[,] bd = { { 0.2, 4, 7 }, { 0.45, -3, 5 }, { 0.62, 7, 8 }, { 0.86, 2, 5.5 }, { 0.05, -4, 4 } };
        for (int i = 0; i < 5; i++) { double x = L(px, cx, bd[i, 0]), y = L(py, cy, bd[i, 0]) + bd[i, 1]; Dot(x, y, bd[i, 2], Blood, 0.75); Dot(x + 5, y + 5, bd[i, 2] * 0.5, Blood, 0.7); Stroke(x, y, x - 1, y + 11, 1.6, 0.7, Blood, 0.7); }
        CLeg(px - 2, py + 3, p.f0x, p.f0y, Pale, 50);
        // rambut belakang, kepala, wajah, lalu rambut depan
        HairLock(hx, hy, p, 0);
        Cap(cx + 8, cy - 4, 11, hx - 4, hy + 2, 10, PaleD, 70);
        var hd = F(hx, hy, 19, 21, 18 + p.fly * -26); Ell(hd, Pale, 71, 0.3, true);
        for (int i = 0; i < 2; i++) { double ex = hd.X(i == 0 ? 0.16 : 0.74, 0.02), ey = hd.Y(i == 0 ? 0.16 : 0.74, 0.02); Dot(ex, ey, i == 0 ? 5.6 : 4.6, Cv.C(26, 18, 26), 1); Glow(ex, ey, 9, Cv.C(255, 60, 40), 0.5); Dot(ex + 0.6, ey, 2.1, Cv.C(255, 96, 70), 1); }
        double jw = 3 + p.jaw * 8; Ell(F(hd.X(0.46, 0.60), hd.Y(0.46, 0.60), 6.5, jw, 10), Cv.C(48, 6, 12), 72, 0, true);
        for (int i = 0; i < 3; i++) Stroke(hd.X(0.46, 0.60) - 4 + i * 4, hd.Y(0.46, 0.60) - jw + 1, hd.X(0.46, 0.60) - 4 + i * 4, hd.Y(0.46, 0.60) - jw + 4, 1.2, 0.6, Cv.C(230, 222, 200), 1);
        HairLock(hx, hy, p, 1);
        CArm(sx - 4, sy + 4, p.h0x, p.h0y, Pale, 20, p.fly);
        return End();
    }
    static void HairLock(double hx, double hy, CPose p, int layer)
    {
        int n = layer == 0 ? 26 : 24;
        for (int s = 0; s < n; s++)
        {
            double t = s / (n - 1.0), a = layer == 0 ? Rad(L(196, 330, t)) : Rad(L(186, 300, t)), x = hx + Math.Cos(a) * 18, y = hy + Math.Sin(a) * 20;
            if (layer == 1 && s >= 15 && s % 4 != 0) continue; // celah: mata mengintip
            double len = (layer == 0 ? 46 : 40) * (0.75 + 0.3 * Math.Abs(Math.Sin(s * 2.1))), vx = (t - 0.35) * 10, w = 3.4; uint c = Cv.Mul(Hair, 0.55 + 0.75 * Math.Abs(Math.Sin(s * 1.3 + layer)));
            double ox = x, oy = y; int steps = 9;
            for (int j = 1; j <= steps; j++)
            {
                double k = j / (double)steps, sw = p.sway * k * k * (0.8 + 0.4 * Math.Sin(s * 0.9)) + 2.5 * Math.Sin(k * 5 + s);
                double gx = x + vx * k + sw - p.fly * 46 * k, gy = Math.Min(Ground - 2, y + len * k * (1 - p.fly * 0.72) - 5 * Math.Sin(k * 3.14) * (1 - p.fly));
                Stroke(ox, oy, gx, gy, w * (1.05 - k * 0.8), w * (1.0 - k * 0.8), c, 1); ox = gx; oy = gy;
            }
        }
    }

    public static List<Cv> CrawlerWalk(int n)
    {
        var l = new List<Cv>();
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n, s = Math.Sin(p), c = Math.Cos(p);
            l.Add(Crawler(new CPose { ch = -5 * Math.Abs(c) + 2, cx = 4 * Math.Sin(2 * p - 0.6), pv = -4 * Math.Abs(s) + 2,
                h0x = 194 + 30 * s, h0y = Ground - 6 - 24 * Math.Max(0, c), h1x = 202 - 30 * s, h1y = Ground - 8 - 24 * Math.Max(0, -c),
                f0x = 46 - 22 * s, f0y = Ground - 5 - 12 * Math.Max(0, -c), f1x = 52 + 22 * s, f1y = Ground - 7 - 12 * Math.Max(0, c),
                hx = 3 * Math.Sin(2 * p), hy = 3 * Math.Sin(p - 0.5), sway = 11 * Math.Cos(p - 0.8), jaw = 0.3 + 0.2 * s }));
        }
        return l;
    }
    public static List<Cv> CrawlerIdle(int n)
    {
        var l = new List<Cv>();
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n, s = Math.Sin(p);
            l.Add(Crawler(new CPose { ch = 4 + 2.5 * s, pv = 3 + 1.5 * Math.Sin(p - 0.8), h0x = 190, h0y = Ground - 6, h1x = 214, h1y = Ground - 8, f0x = 42, f0y = Ground - 5, f1x = 58, f1y = Ground - 7,
                hx = 2 * Math.Sin(p - 0.5), hy = 4 * Math.Sin(p - 0.9), sway = 7 * Math.Sin(p - 1.3), jaw = 0.25 + 0.2 * Math.Max(0, s) }));
        }
        return l;
    }
    public static List<Cv> CrawlerAttack()
    {
        // cx, ch, tangan dekat x/y, tangan jauh x/y, terbang rambut, rahang
        double[][] k = {
            new[] { -8.0, 2, 182, 238, 206, 236, 0.0, 0.4 }, new[] { -16.0, 6, 176, 226, 198, 222, 0.0, 0.5 }, new[] { -22.0, 8, 172, 208, 192, 204, 0.1, 0.8 }, new[] { -24.0, 8, 172, 200, 190, 194, 0.15, 1.0 },
            new[] { 14.0, -20, 236, 176, 240, 162, 1.0, 1.0 }, new[] { 18.0, -14, 238, 200, 240, 186, 0.9, 0.9 }, new[] { 10.0, -5, 226, 228, 230, 220, 0.45, 0.5 }, new[] { 2.0, 0, 206, 242, 218, 240, 0.1, 0.3 } };
        var l = new List<Cv>();
        for (int i = 0; i < 8; i++) { var q = k[i]; l.Add(Crawler(new CPose { cx = q[0], ch = q[1], pv = i == 3 ? 6 : 1, h0x = q[2], h0y = q[3], h1x = q[4], h1y = q[5], f0x = i >= 4 ? 34 : 44, f0y = Ground - 5, f1x = i >= 4 ? 42 : 58, f1y = Ground - 7, fly = q[6], jaw = q[7], sway = i < 4 ? 8 : -4, hy = i < 4 ? 4 : -4 })); }
        return l;
    }
}
