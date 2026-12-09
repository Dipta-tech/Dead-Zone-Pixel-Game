// DEAD ZONE - generator pixel-art tema "Retro City Hancur" (dipakai make_city.ps1).
// Semua tile 32x32 px (PPU 32 = 1 unit = 1 sel peta). C# 5 (Windows PowerShell Add-Type).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

public class Cv
{
    public int w, h; public uint[] p;
    public Cv(int w, int h) { this.w = w; this.h = h; p = new uint[w * h]; }
    public static uint C(int r, int g, int b) { return C(r, g, b, 255); }
    public static uint C(int r, int g, int b, int a) { return ((uint)Cl(a) << 24) | ((uint)Cl(r) << 16) | ((uint)Cl(g) << 8) | (uint)Cl(b); }
    public static int Cl(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
    public static int R(uint c) { return (int)((c >> 16) & 255); }
    public static int G(uint c) { return (int)((c >> 8) & 255); }
    public static int B(uint c) { return (int)(c & 255); }
    public static int A(uint c) { return (int)(c >> 24); }
    public static uint Mul(uint c, double f) { return C((int)(R(c) * f), (int)(G(c) * f), (int)(B(c) * f), A(c)); }
    public static uint Add(uint c, int d) { return C(R(c) + d, G(c) + d, B(c) + d, A(c)); }
    public static uint Mix(uint a, uint b, double t) { return C((int)(R(a) + (R(b) - R(a)) * t), (int)(G(a) + (G(b) - G(a)) * t), (int)(B(a) + (B(b) - B(a)) * t), (int)(A(a) + (A(b) - A(a)) * t)); }
    public static uint WithA(uint c, int a) { return (c & 0xFFFFFF) | ((uint)Cl(a) << 24); }

    public bool In(int x, int y) { return x >= 0 && y >= 0 && x < w && y < h; }
    public uint Get(int x, int y) { return In(x, y) ? p[x + y * w] : 0; }
    public void Set(int x, int y, uint c) { if (In(x, y)) p[x + y * w] = c; }
    // alpha blend "over"
    public void Put(int x, int y, uint c)
    {
        if (!In(x, y)) return;
        int sa = A(c); if (sa == 0) return;
        if (sa == 255) { p[x + y * w] = c; return; }
        uint d = p[x + y * w]; int da = A(d);
        double a = sa / 255.0, b = da / 255.0 * (1 - a), oa = a + b;
        if (oa <= 0) return;
        p[x + y * w] = C((int)((R(c) * a + R(d) * b) / oa), (int)((G(c) * a + G(d) * b) / oa), (int)((B(c) * a + B(d) * b) / oa), (int)(oa * 255));
    }
    public void Rect(int x, int y, int rw, int rh, uint c) { for (int j = y; j < y + rh; j++) for (int i = x; i < x + rw; i++) Put(i, j, c); }
    public void Shade(int x, int y, double f) { if (In(x, y) && A(p[x + y * w]) > 0) p[x + y * w] = Mul(p[x + y * w], f); }
    public void ShadeRect(int x, int y, int rw, int rh, double f) { for (int j = y; j < y + rh; j++) for (int i = x; i < x + rw; i++) Shade(i, j, f); }
    public void Disc(double cx, double cy, double r, uint c) { for (int j = (int)(cy - r - 1); j <= (int)(cy + r + 1); j++) for (int i = (int)(cx - r - 1); i <= (int)(cx + r + 1); i++) if ((i + 0.5 - cx) * (i + 0.5 - cx) + (j + 0.5 - cy) * (j + 0.5 - cy) <= r * r) Put(i, j, c); }
    public void Ell(double cx, double cy, double rx, double ry, uint c) { for (int j = (int)(cy - ry - 1); j <= (int)(cy + ry + 1); j++) for (int i = (int)(cx - rx - 1); i <= (int)(cx + rx + 1); i++) { double dx = (i + 0.5 - cx) / rx, dy = (j + 0.5 - cy) / ry; if (dx * dx + dy * dy <= 1) Put(i, j, c); } }
    public void Line(double x0, double y0, double x1, double y1, uint c)
    {
        int n = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
        for (int i = 0; i <= n; i++) { double t = n == 0 ? 0 : i / (double)n; Put((int)Math.Floor(x0 + (x1 - x0) * t), (int)Math.Floor(y0 + (y1 - y0) * t), c); }
    }
    public void RRect(int x, int y, int rw, int rh, int r, uint c)
    {
        for (int j = y; j < y + rh; j++) for (int i = x; i < x + rw; i++)
            {
                int dx = i < x + r ? x + r - i : i > x + rw - 1 - r ? i - (x + rw - 1 - r) : 0;
                int dy = j < y + r ? y + r - j : j > y + rh - 1 - r ? j - (y + rh - 1 - r) : 0;
                if (dx * dx + dy * dy <= r * r) Put(i, j, c);
            }
    }
    public void Blit(Cv s, int ox, int oy) { for (int j = 0; j < s.h; j++) for (int i = 0; i < s.w; i++) Put(ox + i, oy + j, s.p[i + j * s.w]); }
    public void Outline(uint c)
    {
        var q = (uint[])p.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                if (A(p[x + y * w]) > 0) continue;
                bool n = (x > 0 && A(p[x - 1 + y * w]) > 100) || (x < w - 1 && A(p[x + 1 + y * w]) > 100) || (y > 0 && A(p[x + (y - 1) * w]) > 100) || (y < h - 1 && A(p[x + (y + 1) * w]) > 100);
                if (n) q[x + y * w] = c;
            }
        p = q;
    }
    public Cv RotCW()
    {
        var o = new Cv(h, w);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o.p[(h - 1 - y) + x * h] = p[x + y * w];
        return o;
    }
    public Bitmap ToBitmap()
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        var ints = new int[p.Length]; for (int i = 0; i < p.Length; i++) ints[i] = unchecked((int)p[i]);
        System.Runtime.InteropServices.Marshal.Copy(ints, 0, d.Scan0, ints.Length);
        b.UnlockBits(d);
        return b;
    }
    public void Save(string path) { using (var b = ToBitmap()) b.Save(path, ImageFormat.Png); }
}

public static class N
{
    public static double H(int x, int y, int s)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177; h ^= h >> 16;
            return (h & 0xFFFFFF) / (double)0x1000000;
        }
    }
    // value noise yang berulang setiap 'period' piksel (tile mulus)
    public static double V(double x, double y, int cell, int period, int s)
    {
        int g = Math.Max(1, period / cell);
        double fx = x / cell, fy = y / cell;
        int x0 = (int)Math.Floor(fx), y0 = (int)Math.Floor(fy);
        double tx = fx - x0, ty = fy - y0; tx = tx * tx * (3 - 2 * tx); ty = ty * ty * (3 - 2 * ty);
        Func<int, int, double> q = (a, b) => H(((a % g) + g) % g, ((b % g) + g) % g, s);
        double a0 = q(x0, y0) + (q(x0 + 1, y0) - q(x0, y0)) * tx, a1 = q(x0, y0 + 1) + (q(x0 + 1, y0 + 1) - q(x0, y0 + 1)) * tx;
        return a0 + (a1 - a0) * ty;
    }
    public static double F(double x, double y, int period, int s) { return V(x, y, 16, period, s) * 0.5 + V(x, y, 8, period, s + 1) * 0.3 + V(x, y, 4, period, s + 2) * 0.2; }
}

public static class City
{
    static Random rng = new Random(1337);
    static double Rn() { return rng.NextDouble(); }
    static int Ri(int a, int b) { return rng.Next(a, b); }

    public static Cv Strip(List<Cv> fr)
    {
        int s = fr[0].h, tw = 0; foreach (var f in fr) tw += f.w;
        var o = new Cv(tw, s); int x = 0;
        foreach (var f in fr) { o.Blit(f, x, 0); x += f.w; }
        return o;
    }

    // ------------------------------------------------------------------ aspal
    static Cv AsphaltBase(int seed)
    {
        var c = new Cv(32, 32);
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                double n = N.F(x, y, 32, seed) - 0.5, g = N.H(x, y, seed + 9) - 0.5;
                int v = 46 + (int)(n * 12 + g * 9);
                uint col = Cv.C(v - 1, v + 1, v + 5);
                double s = N.H(x, y, seed + 3);
                if (s > 0.965) col = Cv.Add(col, 16); else if (s < 0.03) col = Cv.Add(col, -12);
                c.p[x + y * 32] = col;
            }
        return c;
    }
    static void Crack(Cv c, double x, double y, double ang, int len, int depth)
    {
        uint dark = Cv.C(20, 21, 24), lip = Cv.C(70, 70, 74);
        for (int i = 0; i < len; i++)
        {
            ang += (Rn() - 0.5) * 0.9;
            x += Math.Cos(ang); y += Math.Sin(ang);
            int ix = ((int)Math.Floor(x) % 32 + 32) % 32, iy = ((int)Math.Floor(y) % 32 + 32) % 32;
            c.Set(ix, iy, dark); c.Put(ix, (iy + 1) % 32, Cv.WithA(lip, 90));
            if (depth > 0 && Rn() < 0.08) Crack(c, x, y, ang + (Rn() < 0.5 ? 1 : -1) * (0.6 + Rn()), len / 3, depth - 1);
        }
    }
    public static List<Cv> Road()
    {
        var L = new List<Cv>();
        for (int v = 0; v < 10; v++)
        {
            var c = AsphaltBase(10 + v);
            switch (v)
            {
                case 1: Crack(c, Ri(0, 32), Ri(0, 32), Rn() * 6.28, 34, 2); break;
                case 2: // lubang berisi genangan
                    c.Ell(16, 17, 9, 6.5, Cv.C(28, 29, 32)); c.Ell(16, 16.5, 7.5, 5, Cv.C(22, 26, 34));
                    c.Ell(14, 15, 3, 1.2, Cv.C(60, 72, 92, 160)); c.Line(9, 22, 22, 22, Cv.C(70, 70, 74, 120));
                    for (int k = 0; k < 10; k++) { double a = k * 0.63; c.Rect(16 + (int)(Math.Cos(a) * 10.5), 17 + (int)(Math.Sin(a) * 7.5), 2, 1, Cv.C(64, 64, 68)); } break;
                case 3: c.Ell(15, 16, 10, 7, Cv.C(14, 14, 18, 90)); c.Ell(13, 15, 5, 3, Cv.C(30, 20, 46, 60)); c.Ell(18, 17, 4, 2, Cv.C(20, 40, 44, 50)); break;
                case 4: // tutup manhole
                    c.Disc(16, 16, 10, Cv.C(30, 30, 32)); c.Disc(16, 16, 9, Cv.C(70, 68, 66)); c.Disc(16, 16, 7.5, Cv.C(58, 56, 54));
                    for (int k = 9; k <= 23; k += 3) c.Line(k, 10, k, 22, Cv.C(48, 46, 44));
                    c.Line(10, 12, 22, 12, Cv.C(84, 82, 78)); c.Disc(19, 13, 1, Cv.C(96, 72, 48)); break;
                case 5: // saluran air dekat tepi
                    c.Rect(6, 22, 20, 8, Cv.C(26, 26, 28)); c.Rect(6, 22, 20, 1, Cv.C(90, 88, 84));
                    for (int k = 7; k < 26; k += 2) c.Rect(k, 23, 1, 7, Cv.C(64, 62, 60)); break;
                case 6: // tambalan
                    c.Rect(5, 7, 19, 15, Cv.C(41, 42, 46, 200)); c.Rect(5, 7, 19, 1, Cv.C(34, 34, 38, 160)); c.Rect(5, 21, 19, 1, Cv.C(58, 58, 62, 160)); Crack(c, 24, 9, 1.4, 9, 0); break;
                case 7: // puing & pecahan kaca
                    for (int k = 0; k < 7; k++) { int x = Ri(3, 28), y = Ri(3, 28), s = Ri(1, 4); c.Rect(x + 1, y + 1, s, s, Cv.C(20, 20, 22, 160)); c.Rect(x, y, s, s, Cv.C(108, 104, 98)); c.Set(x, y, Cv.C(140, 136, 128)); }
                    for (int k = 0; k < 6; k++) c.Set(Ri(2, 30), Ri(2, 30), Cv.C(170, 200, 210)); break;
                case 8: Crack(c, Ri(0, 32), Ri(0, 32), Rn() * 6.28, 20, 1); Crack(c, Ri(0, 32), Ri(0, 32), Rn() * 6.28, 16, 1); break;
                case 9: // bekas ban selip
                    for (int x = 0; x < 32; x++) { int y = 11 + (int)(Math.Sin(x * 0.12) * 3); c.Put(x, y, Cv.C(18, 18, 20, 120)); c.Put(x, y + 1, Cv.C(18, 18, 20, 90)); c.Put(x, y + 7, Cv.C(18, 18, 20, 120)); c.Put(x, y + 8, Cv.C(18, 18, 20, 90)); }
                    break;
            }
            L.Add(c);
        }
        return L;
    }

    // ---------------------------------------------------------------- trotoar
    // mask bit: 1=N 2=E 4=S 8=W (bit = tetangga adalah JALAN -> digambar trotoar tepi / kerb)
    public static List<Cv> Sidewalk(int variant)
    {
        var L = new List<Cv>();
        for (int m = 0; m < 16; m++)
        {
            var c = new Cv(32, 32);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    double n = N.F(x, y, 32, 40 + variant) - 0.5, g = N.H(x, y, 50 + variant) - 0.5;
                    int v = 92 + (int)(n * 14 + g * 8);
                    uint col = Cv.C(v + 2, v, v - 4);
                    if (x % 16 == 0 || y % 16 == 0) col = Cv.Add(col, -22);
                    else if (x % 16 == 1 || y % 16 == 1) col = Cv.Add(col, 8);
                    c.p[x + y * 32] = col;
                }
            // noda, retak, permen karet
            for (int k = 0; k < 5; k++) c.Set(Ri(0, 32), Ri(0, 32), Cv.C(60, 58, 56));
            if (variant == 1) Crack(c, Ri(0, 32), Ri(0, 32), Rn() * 6.28, 14, 1);
            if (variant == 2) c.Ell(Ri(8, 24), Ri(8, 24), 6, 4, Cv.C(40, 30, 26, 70));
            // kerb
            Action<int, int, int, int, bool> curb = (x0, y0, ww, hh, horiz) => { };
            for (int i = 0; i < 32; i++)
            {
                if ((m & 1) != 0) { c.Set(i, 0, Cv.C(26, 26, 28)); c.Set(i, 1, Cv.C(70, 68, 64)); c.Set(i, 2, Cv.C(150, 146, 138)); c.Set(i, 3, Cv.C(124, 120, 114)); }
                if ((m & 4) != 0) { c.Set(i, 31, Cv.C(24, 24, 26)); c.Set(i, 30, Cv.C(64, 62, 58)); c.Set(i, 29, Cv.C(84, 82, 78)); c.Set(i, 28, Cv.C(150, 146, 138)); }
                if ((m & 8) != 0) { c.Set(0, i, Cv.C(26, 26, 28)); c.Set(1, i, Cv.C(70, 68, 64)); c.Set(2, i, Cv.C(150, 146, 138)); c.Set(3, i, Cv.C(124, 120, 114)); }
                if ((m & 2) != 0) { c.Set(31, i, Cv.C(24, 24, 26)); c.Set(30, i, Cv.C(64, 62, 58)); c.Set(29, i, Cv.C(150, 146, 138)); c.Set(28, i, Cv.C(124, 120, 114)); }
            }
            L.Add(c);
        }
        return L;
    }

    // ------------------------------------------------------------------ marka
    static void Paint(Cv c, int x, int y, int ww, int hh, uint col, int seed)
    {
        for (int j = y; j < y + hh; j++) for (int i = x; i < x + ww; i++)
            {
                double wear = N.F(i * 1.7, j * 1.7, 64, seed) + (N.H(i, j, seed) - 0.5) * 0.35;
                if (wear < 0.34) continue;
                c.Put(i, j, Cv.WithA(col, (int)(150 + 90 * Math.Min(1, wear))));
            }
    }
    public static List<Cv> Marks()
    {
        uint W = Cv.C(214, 212, 200), Y = Cv.C(222, 176, 40);
        var L = new List<Cv>();
        Cv c;
        c = new Cv(32, 32); Paint(c, 4, 15, 24, 2, W, 1); L.Add(c);               // 0 putus-putus H
        c = new Cv(32, 32); Paint(c, 15, 4, 2, 24, W, 2); L.Add(c);               // 1 putus-putus V
        c = new Cv(32, 32); Paint(c, 0, 13, 32, 2, Y, 3); Paint(c, 0, 17, 32, 2, Y, 4); L.Add(c); // 2 kuning ganda H
        c = new Cv(32, 32); Paint(c, 13, 0, 2, 32, Y, 5); Paint(c, 17, 0, 2, 32, Y, 6); L.Add(c); // 3 kuning ganda V
        c = new Cv(32, 32); for (int k = 2; k < 32; k += 8) Paint(c, 1, k, 30, 4, W, 7 + k); L.Add(c);  // 4 zebra (batang horizontal)
        c = new Cv(32, 32); for (int k = 2; k < 32; k += 8) Paint(c, k, 1, 4, 30, W, 17 + k); L.Add(c); // 5 zebra (batang vertikal)
        c = new Cv(32, 32); Paint(c, 0, 13, 32, 5, W, 30); L.Add(c);              // 6 garis henti H
        c = new Cv(32, 32); Paint(c, 13, 0, 5, 32, W, 31); L.Add(c);              // 7 garis henti V
        c = new Cv(32, 32); Paint(c, 14, 12, 4, 16, W, 32); for (int k = 0; k < 7; k++) Paint(c, 16 - k - 1, 5 + k, 2 * k + 2, 1, W, 33); L.Add(c); // 8 panah
        c = new Cv(32, 32); Paint(c, 0, 0, 32, 2, W, 34); Paint(c, 15, 0, 2, 12, W, 35); L.Add(c); // 9 garis parkir
        c = new Cv(32, 32); Paint(c, 4, 15, 10, 2, W, 36); Paint(c, 19, 15, 6, 2, W, 37); L.Add(c); // 10 pudar H
        c = new Cv(32, 32); Paint(c, 15, 3, 2, 9, W, 38); Paint(c, 15, 18, 2, 8, W, 39); L.Add(c);  // 11 pudar V
        return L;
    }

    // ------------------------------------------------------------------- atap
    // mask bit = tetangga juga bangunan; tepi tanpa bit diberi pagar atap (parapet)
    public static List<Cv> Roof()
    {
        var L = new List<Cv>();
        for (int v = 0; v < 2; v++)
            for (int m = 0; m < 16; m++)
            {
                var c = new Cv(32, 32);
                for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                    {
                        double n = N.F(x, y, 32, 70 + v) - 0.5, g = N.H(x, y, 80 + v);
                        int b = (v == 0 ? 50 : 60) + (int)(n * 10);
                        uint col = v == 0 ? Cv.C(b, b - 2, b + 2) : Cv.C(b + 4, b, b - 6);
                        if (g > 0.86) col = Cv.Add(col, 12); else if (g < 0.1) col = Cv.Add(col, -9);
                        if (v == 1 && (x % 8 == 0)) col = Cv.Add(col, -6);
                        c.p[x + y * 32] = col;
                    }
                uint top = Cv.C(112, 106, 100), mid = Cv.C(86, 80, 76), sh = Cv.C(26, 24, 26);
                for (int i = 0; i < 32; i++)
                {
                    if ((m & 1) == 0) { c.Set(i, 0, top); c.Set(i, 1, mid); c.Set(i, 2, mid); c.Put(i, 3, Cv.WithA(sh, 140)); }
                    if ((m & 4) == 0) { c.Set(i, 31, Cv.C(40, 38, 40)); c.Set(i, 30, mid); c.Set(i, 29, top); }
                    if ((m & 8) == 0) { c.Set(0, i, top); c.Set(1, i, mid); c.Put(2, i, Cv.WithA(sh, 120)); }
                    if ((m & 2) == 0) { c.Set(31, i, Cv.C(44, 42, 44)); c.Set(30, i, mid); c.Put(29, i, Cv.WithA(sh, 100)); }
                }
                L.Add(c);
            }
        return L;
    }
    public static List<Cv> RoofProps()
    {
        var L = new List<Cv>(); Cv c;
        // AC unit
        c = new Cv(32, 32); c.Rect(8, 10, 17, 14, Cv.C(20, 20, 22, 120)); c.Rect(6, 7, 17, 14, Cv.C(150, 150, 146)); c.Rect(6, 7, 17, 2, Cv.C(184, 184, 178));
        c.Disc(14.5, 14.5, 5, Cv.C(60, 62, 64)); c.Line(10, 14, 19, 15, Cv.C(120, 120, 118)); c.Line(14, 10, 15, 19, Cv.C(120, 120, 118)); c.Rect(22, 9, 1, 12, Cv.C(98, 98, 96)); L.Add(c);
        // pipa ventilasi
        c = new Cv(32, 32); c.Disc(18, 19, 5, Cv.C(20, 20, 22, 120)); c.Disc(16, 16, 5, Cv.C(120, 118, 112)); c.Disc(16, 16, 3.4, Cv.C(30, 28, 28)); c.Disc(15, 15, 1.2, Cv.C(160, 156, 150)); L.Add(c);
        // skylight retak
        c = new Cv(32, 32); c.Rect(6, 6, 20, 20, Cv.C(90, 92, 96)); c.Rect(8, 8, 16, 16, Cv.C(28, 40, 56)); c.Line(9, 9, 16, 15, Cv.C(120, 150, 180)); c.Line(16, 15, 22, 13, Cv.C(120, 150, 180)); c.Line(16, 15, 14, 23, Cv.C(120, 150, 180)); c.Rect(16, 8, 1, 16, Cv.C(70, 72, 76)); L.Add(c);
        // tangki air
        c = new Cv(32, 32); c.Disc(18, 19, 11, Cv.C(16, 16, 18, 110)); c.Disc(16, 16, 11, Cv.C(102, 84, 64)); c.Disc(16, 16, 9, Cv.C(118, 98, 74)); for (int k = 0; k < 4; k++) c.Line(16, 16, 16 + Math.Cos(k * 1.57) * 9, 16 + Math.Sin(k * 1.57) * 9, Cv.C(84, 68, 52)); c.Disc(16, 16, 2, Cv.C(70, 58, 46)); L.Add(c);
        // antena parabola
        c = new Cv(32, 32); c.Ell(17, 18, 9, 7, Cv.C(16, 16, 18, 110)); c.Ell(15, 15, 9, 7, Cv.C(176, 174, 168)); c.Ell(14, 14, 6, 4.5, Cv.C(150, 148, 142)); c.Line(15, 15, 20, 9, Cv.C(60, 60, 62)); c.Disc(20, 9, 1.2, Cv.C(40, 40, 42)); L.Add(c);
        // panel surya rusak
        c = new Cv(32, 32); c.Rect(5, 8, 22, 16, Cv.C(40, 46, 70)); for (int k = 5; k < 27; k += 5) c.Rect(k, 8, 1, 16, Cv.C(120, 124, 130)); c.Rect(5, 16, 22, 1, Cv.C(120, 124, 130)); c.Line(10, 9, 18, 22, Cv.C(150, 170, 200)); L.Add(c);
        return L;
    }

    // ----------------------------------------------------------------- fasad
    public static readonly int[][] Pal = {
        new[] { 124, 54, 42 },   // bata merah
        new[] { 108, 108, 106 }, // beton
        new[] { 52, 104, 108 },  // teal retro
        new[] { 158, 132, 94 },  // pasir
        new[] { 88, 66, 106 },   // ungu retro
    };
    static void Wall(Cv c, int pal, int seed)
    {
        var b = Pal[pal];
        for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                double n = N.F(x, y, 32, seed) - 0.5;
                uint col;
                if (pal == 0)
                {
                    int row = y / 4, off = (row % 2) * 4, bx = (x + off) / 8;
                    bool mortar = y % 4 == 3 || (x + off) % 8 == 7;
                    double bv = (N.H(bx, row, seed) - 0.5) * 22;
                    col = mortar ? Cv.C(88, 78, 70) : Cv.C(b[0] + (int)bv, b[1] + (int)(bv * 0.5), b[2] + (int)(bv * 0.4));
                }
                else
                {
                    col = Cv.C(b[0] + (int)(n * 16), b[1] + (int)(n * 16), b[2] + (int)(n * 16));
                    if (y % 16 == 15) col = Cv.Add(col, -14);
                    if (pal == 3 && y % 4 == 0) col = Cv.Add(col, 6);
                }
                // jelaga & noda air dari atas
                double stain = N.V(x, 0, 4, 32, seed + 5);
                if (stain > 0.62 && y < 20) col = Cv.Mul(col, 1 - (stain - 0.62) * 0.9 * (1 - y / 20.0));
                c.p[x + y * 32] = col;
            }
    }
    static void Window(Cv c, int x, int y, int ww, int hh, int kind)
    {
        c.Rect(x - 1, y - 1, ww + 2, hh + 2, Cv.C(52, 48, 46)); // kusen
        c.Rect(x - 1, y + hh, ww + 2, 1, Cv.C(150, 144, 136));  // ambang
        uint glass = Cv.C(22, 28, 38);
        if (kind == 1) glass = Cv.C(206, 150, 74); // lampu hangat dari dalam
        c.Rect(x, y, ww, hh, glass);
        if (kind == 1) { c.Rect(x, y + hh - 3, ww, 3, Cv.C(170, 110, 56)); c.Rect(x + 1, y + 1, 2, hh - 4, Cv.C(236, 196, 120)); }
        else c.Line(x, y + hh - 1, x + ww - 1, y, Cv.C(60, 76, 100));
        if (kind == 2) // pecah
        {
            c.Rect(x, y, ww, hh, Cv.C(10, 10, 12));
            for (int k = 0; k < ww; k++) { int t = (int)(N.H(k, x, 7) * hh * 0.6); for (int j = 0; j < t; j++) c.Set(x + k, y + j, Cv.C(40, 52, 70)); }
            c.Set(x + 1, y + hh - 2, Cv.C(120, 150, 180));
        }
        if (kind == 3) // ditutup papan
        {
            c.Rect(x, y, ww, hh, Cv.C(14, 14, 16));
            for (int k = 0; k < 3; k++) { int py = y + 1 + k * (hh / 3); c.Rect(x - 1, py, ww + 2, 2, Cv.C(122, 92, 58)); c.Rect(x - 1, py, ww + 2, 1, Cv.C(150, 116, 74)); c.Set(x, py, Cv.C(60, 60, 60)); c.Set(x + ww - 1, py, Cv.C(60, 60, 60)); }
        }
        if (kind != 2 && kind != 3) c.Rect(x + ww / 2, y, 1, hh, Cv.C(52, 48, 46));
    }
    static void Graffiti(Cv c, int x0, int y0, int ww, int hh, int seed)
    {
        uint[] cols = { Cv.C(230, 60, 140), Cv.C(60, 210, 220), Cv.C(240, 200, 40), Cv.C(120, 230, 90), Cv.C(240, 240, 240) };
        uint col = cols[seed % cols.Length];
        double x = x0, y = y0 + hh / 2.0;
        for (int i = 0; i < ww * 3; i++)
        {
            x += 0.35; y += Math.Sin(i * 0.9 + seed) * 1.6;
            if (y < y0) y = y0; if (y > y0 + hh) y = y0 + hh;
            c.Put((int)x, (int)y, Cv.WithA(col, 210)); c.Put((int)x, (int)y + 1, Cv.WithA(Cv.Mul(col, 0.6), 160));
        }
    }
    public static List<Cv> Facade(int pal)
    {
        var L = new List<Cv>();
        for (int k = 0; k < 6; k++) // lantai dasar: toko
        {
            var c = new Cv(32, 32); Wall(c, pal, 100 + pal * 10 + k);
            c.Rect(0, 0, 32, 3, Cv.C(70, 66, 62)); c.Rect(0, 0, 32, 1, Cv.C(130, 124, 116)); // lis
            switch (k)
            {
                case 0: case 5: // rolling shutter
                    c.Rect(3, 6, 26, 25, Cv.C(118, 120, 122));
                    for (int y = 6; y < 31; y += 2) c.Rect(3, y, 26, 1, Cv.C(84, 86, 88));
                    for (int i = 0; i < 9; i++) c.Ell(Ri(4, 28), Ri(8, 30), Ri(1, 3), 1, Cv.C(120, 70, 40, 140)); // karat
                    c.Rect(2, 5, 28, 1, Cv.C(50, 50, 52)); Graffiti(c, 6, 12, 18, 10, pal + k * 3);
                    if (k == 5) { c.Rect(3, 22, 26, 9, Cv.C(8, 8, 10)); c.Line(3, 22, 28, 25, Cv.C(118, 120, 122)); }
                    break;
                case 1: // etalase pecah
                    c.Rect(2, 5, 28, 26, Cv.C(54, 50, 48)); c.Rect(3, 6, 26, 22, Cv.C(12, 12, 16));
                    for (int i = 0; i < 26; i++) { int t = (int)(N.H(i, pal, 3) * 9); for (int j = 0; j < t; j++) c.Set(3 + i, 6 + j, Cv.C(38, 50, 66)); }
                    c.Line(5, 27, 9, 20, Cv.C(130, 160, 190)); c.Rect(3, 28, 26, 3, Cv.C(90, 84, 78));
                    for (int i = 0; i < 6; i++) c.Set(Ri(4, 28), 30, Cv.C(170, 200, 220));
                    break;
                case 2: // pintu masuk
                    Window(c, 4, 9, 8, 10, 0);
                    c.Rect(16, 7, 12, 24, Cv.C(46, 40, 36)); c.Rect(17, 8, 10, 23, Cv.C(92, 66, 44)); c.Rect(18, 10, 8, 8, Cv.C(24, 30, 40)); c.Set(25, 21, Cv.C(200, 180, 90));
                    c.Rect(15, 30, 14, 2, Cv.C(130, 126, 120));
                    break;
                case 3: // jendela ditutup papan
                    Window(c, 4, 8, 10, 14, 3); Window(c, 18, 8, 10, 14, 2);
                    break;
                case 4: // etalase menyala redup
                    c.Rect(2, 5, 28, 26, Cv.C(54, 50, 48)); c.Rect(3, 6, 26, 22, Cv.C(120, 86, 50));
                    c.Rect(3, 18, 26, 10, Cv.C(70, 50, 34)); c.Rect(6, 10, 4, 8, Cv.C(160, 120, 70)); c.Rect(14, 12, 6, 6, Cv.C(90, 120, 80)); c.Rect(3, 28, 26, 3, Cv.C(90, 84, 78));
                    c.Line(28, 6, 20, 20, Cv.C(200, 170, 120, 120));
                    break;
            }
            L.Add(c);
        }
        for (int k = 0; k < 6; k++) // lantai atas: jendela
        {
            var c = new Cv(32, 32); Wall(c, pal, 200 + pal * 10 + k);
            switch (k)
            {
                case 0: Window(c, 4, 8, 9, 14, 0); Window(c, 19, 8, 9, 14, 0); break;
                case 1: Window(c, 4, 8, 9, 14, 1); Window(c, 19, 8, 9, 14, 0); break;
                case 2: Window(c, 4, 8, 9, 14, 2); Window(c, 19, 8, 9, 14, 2); break;
                case 3: Window(c, 4, 8, 9, 14, 3); Window(c, 19, 8, 9, 14, 0); break;
                case 4: Window(c, 4, 8, 9, 14, 0); c.Rect(19, 14, 10, 8, Cv.C(150, 150, 146)); c.Rect(19, 14, 10, 1, Cv.C(184, 184, 178)); c.Disc(24, 18, 2.5, Cv.C(60, 62, 64)); c.Rect(19, 22, 10, 2, Cv.C(20, 20, 22, 120)); break;
                case 5: Window(c, 11, 8, 10, 14, 0); Crack(c, 4, 26, 4.5, 14, 1); break;
            }
            L.Add(c);
        }
        return L;
    }
    // lapisan "jendela menyala" (digambar dengan material Unlit di game -> berpendar di malam hari)
    public static List<Cv> Glow(List<Cv> fac)
    {
        var L = new List<Cv>();
        for (int k = 0; k < fac.Count; k++)
        {
            var g = new Cv(32, 32);
            int x0 = 0, y0 = 0, ww = 0, hh = 0;
            if (k == 4) { x0 = 3; y0 = 6; ww = 26; hh = 22; }
            if (k == 7) { x0 = 4; y0 = 8; ww = 9; hh = 14; }
            for (int y = y0; y < y0 + hh; y++) for (int x = x0; x < x0 + ww; x++) g.Set(x, y, Cv.Mul(fac[k].Get(x, y), 1.1));
            L.Add(g);
        }
        return L;
    }

    // lis atap (cornice) di atas baris fasad teratas
    public static Cv Cornice()
    {
        var c = new Cv(32, 32);
        c.Rect(0, 0, 32, 2, Cv.C(120, 114, 106)); c.Rect(0, 2, 32, 2, Cv.C(92, 86, 80)); c.Rect(0, 4, 32, 1, Cv.C(58, 54, 52));
        for (int x = 1; x < 32; x += 4) c.Rect(x, 5, 2, 1, Cv.C(70, 66, 62));
        for (int x = 0; x < 32; x++) for (int y = 5; y < 10; y++) c.Put(x, y, Cv.C(0, 0, 0, (10 - y) * 14));
        return c;
    }

    // ---------------------------------------------------------------- gerbang
    public static List<Cv> Gates()
    {
        var L = new List<Cv>(); Cv c;
        // 0 rel lantai
        c = new Cv(32, 32);
        c.Rect(0, 13, 32, 6, Cv.C(40, 40, 42)); c.Rect(0, 14, 32, 1, Cv.C(120, 118, 112)); c.Rect(0, 17, 32, 1, Cv.C(120, 118, 112));
        for (int x = 0; x < 32; x += 8) { c.Rect(x, 11, 4, 2, Cv.C(210, 170, 40, 200)); c.Rect(x + 4, 11, 4, 2, Cv.C(20, 20, 20, 200)); c.Rect(x, 19, 4, 2, Cv.C(210, 170, 40, 200)); c.Rect(x + 4, 19, 4, 2, Cv.C(20, 20, 20, 200)); }
        for (int x = 3; x < 32; x += 8) c.Set(x, 15, Cv.C(160, 156, 150));
        L.Add(c);
        // 1 pagar kawat otomatis
        c = new Cv(32, 32);
        c.Rect(0, 9, 32, 14, Cv.C(16, 16, 18, 90));
        for (int x = 0; x < 32; x++) for (int y = 10; y < 22; y++) if (((x + y) % 4 == 0) || ((x - y + 64) % 4 == 0)) c.Put(x, y, Cv.C(150, 154, 158, 220));
        c.Rect(0, 9, 32, 2, Cv.C(110, 112, 116)); c.Rect(0, 21, 32, 2, Cv.C(80, 82, 86)); c.Rect(0, 9, 2, 14, Cv.C(96, 98, 102)); c.Rect(30, 9, 2, 14, Cv.C(96, 98, 102));
        c.Rect(14, 11, 4, 10, Cv.C(0, 0, 0, 0)); c.Rect(15, 9, 2, 14, Cv.C(96, 98, 102));
        L.Add(c);
        // 2 merah, 3 biru: gerbang baja keamanan
        for (int k = 0; k < 2; k++)
        {
            uint acc = k == 0 ? Cv.C(196, 40, 40) : Cv.C(40, 96, 210);
            c = new Cv(32, 32);
            c.Rect(0, 8, 32, 17, Cv.C(14, 14, 16, 120));
            c.Rect(0, 7, 32, 16, Cv.C(74, 76, 80)); c.Rect(0, 7, 32, 2, Cv.C(130, 132, 136));
            for (int x = 0; x < 32; x++) for (int y = 10; y < 15; y++) if (((x + y) / 3) % 2 == 0) c.Set(x, y, acc); else c.Set(x, y, Cv.C(220, 220, 214));
            for (int x = 2; x < 32; x += 6) { c.Set(x, 18, Cv.C(150, 150, 150)); c.Set(x, 20, Cv.C(150, 150, 150)); }
            c.Rect(0, 22, 32, 1, Cv.C(30, 30, 32));
            c.Rect(14, 16, 4, 4, Cv.C(30, 30, 32)); c.Rect(15, 17, 2, 2, Cv.Mix(acc, Cv.C(255, 255, 255), 0.35));
            L.Add(c);
        }
        return L;
    }

    // --------------------------------------------------------- barrier beton
    public static List<Cv> Barrier()
    {
        var L = new List<Cv>();
        for (int m = 0; m < 16; m++)
        {
            var c = new Cv(32, 32);
            Action<int, int, int, int> seg = (x, y, ww, hh) =>
            {
                c.Rect(x + 2, y + 3, ww, hh, Cv.C(14, 14, 16, 130));
                c.Rect(x, y, ww, hh, Cv.C(150, 148, 140));
            };
            seg(8, 8, 16, 16);
            if ((m & 1) != 0) seg(8, 0, 16, 9);
            if ((m & 4) != 0) seg(8, 23, 16, 9);
            if ((m & 8) != 0) seg(0, 8, 9, 16);
            if ((m & 2) != 0) seg(23, 8, 9, 16);
            // shading atas terang, garis tengah, garis reflektif merah-putih
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    uint v = c.Get(x, y); if (Cv.A(v) != 255 || Cv.R(v) < 100) continue;
                    double n = N.H(x, y, 300 + m) - 0.5;
                    c.Set(x, y, Cv.Add(v, (int)(n * 14)));
                }
            bool horiz = (m & 10) != 0 && (m & 5) == 0;
            for (int i = 0; i < 32; i++)
            {
                if (horiz || (m & 5) == 0) { if (Cv.A(c.Get(i, 15)) == 255 && Cv.R(c.Get(i, 15)) > 100) c.Set(i, 15, ((i / 4) % 2 == 0) ? Cv.C(196, 46, 40) : Cv.C(230, 230, 224)); }
                else if (Cv.A(c.Get(15, i)) == 255 && Cv.R(c.Get(15, i)) > 100) c.Set(15, i, ((i / 4) % 2 == 0) ? Cv.C(196, 46, 40) : Cv.C(230, 230, 224));
            }
            Crack(c, 12, 12, Rn() * 6.28, 6, 0);
            L.Add(c);
        }
        return L;
    }

    // ------------------------------------------------------------------ mobil
    // Tampak atas, depan menghadap kanan. kind: 0 sedan,1 hatch,2 taxi,3 polisi,4 van, burnt = gosong.
    public static Cv Car(int kind, uint body, bool burnt, int seed)
    {
        rng = new Random(seed);
        int W = kind == 4 ? 84 : kind == 1 ? 58 : 66, H = kind == 4 ? 38 : 34;
        var c = new Cv(W + 4, H + 6);
        int x0 = 2, y0 = 3, bw = W, bh = H - 4;
        if (burnt) body = Cv.C(44, 38, 34);
        // bayangan
        c.RRect(x0 + 2, y0 + 4, bw, bh, 7, Cv.C(0, 0, 0, 110));
        // ban mengintip
        uint tire = Cv.C(18, 18, 20);
        foreach (int wx in new[] { x0 + 10, x0 + bw - 20 }) { c.Rect(wx, y0 - 2, 10, 4, tire); c.Rect(wx, y0 + bh - 2, 10, 4, tire); }
        // bodi + sisi bawah gelap (volume)
        c.RRect(x0, y0, bw, bh, 7, Cv.Mul(body, 0.62));
        c.RRect(x0, y0, bw, bh - 3, 7, body);
        for (int x = x0; x < x0 + bw; x++) for (int y = y0; y < y0 + 4; y++) c.Shade(x, y, 1.18);
        // panel: kap, kaca depan, atap, kaca belakang, bagasi
        int roofX0, roofX1, wsX0, wsX1, rwX0, rwX1;
        if (kind == 4) { wsX0 = x0 + bw - 22; wsX1 = x0 + bw - 14; roofX0 = x0 + 4; roofX1 = wsX0; rwX0 = x0 + 2; rwX1 = x0 + 4; }
        else if (kind == 1) { wsX0 = x0 + bw - 24; wsX1 = x0 + bw - 15; roofX0 = x0 + 10; roofX1 = wsX0; rwX0 = x0 + 4; rwX1 = x0 + 10; }
        else { wsX0 = x0 + bw - 27; wsX1 = x0 + bw - 18; roofX0 = x0 + 17; roofX1 = wsX0; rwX0 = x0 + 10; rwX1 = x0 + 17; }
        uint glass = Cv.C(30, 40, 54), roofCol = Cv.Mul(body, 1.08);
        if (kind == 3) roofCol = Cv.C(236, 236, 232);
        for (int x = wsX0; x < wsX1; x++) { int inset = (x - wsX0) / 3; for (int y = y0 + 3 + inset; y < y0 + bh - 6 - inset; y++) c.Set(x, y, glass); }
        for (int x = rwX0; x < rwX1; x++) for (int y = y0 + 4; y < y0 + bh - 7; y++) c.Set(x, y, glass);
        c.RRect(roofX0, y0 + 4, roofX1 - roofX0, bh - 10, 3, roofCol);
        // kaca samping (strip)
        for (int x = rwX0 + 1; x < wsX1 - 1; x++) { c.Set(x, y0 + 2, Cv.Mix(glass, body, 0.2)); c.Set(x, y0 + bh - 6, glass); }
        // garis kap & pintu
        c.Line(wsX1 + 2, y0 + bh / 2 - 2, x0 + bw - 3, y0 + bh / 2 - 2, Cv.Mul(body, 0.8));
        c.Line(roofX0 + (roofX1 - roofX0) / 2, y0 + 1, roofX0 + (roofX1 - roofX0) / 2, y0 + 3, Cv.Mul(body, 0.6));
        // lampu
        c.Rect(x0 + bw - 3, y0 + 3, 2, 4, burnt ? Cv.C(40, 40, 40) : Cv.C(236, 228, 170)); c.Rect(x0 + bw - 3, y0 + bh - 9, 2, 4, burnt ? Cv.C(40, 40, 40) : Cv.C(236, 228, 170));
        c.Rect(x0 + 1, y0 + 3, 2, 4, Cv.C(170, 30, 30)); c.Rect(x0 + 1, y0 + bh - 9, 2, 4, Cv.C(170, 30, 30));
        // spion
        c.Rect(wsX0 + 2, y0 - 2, 3, 2, Cv.Mul(body, 0.7)); c.Rect(wsX0 + 2, y0 + bh - 3, 3, 2, Cv.Mul(body, 0.5));
        if (kind == 2) { c.Rect(roofX0 + 6, y0 + bh / 2 - 4, 7, 4, Cv.C(240, 236, 220)); c.Rect(roofX0 + 6, y0 + bh / 2 - 4, 7, 1, Cv.C(30, 30, 30)); for (int x = x0 + 6; x < x0 + bw - 6; x += 4) { c.Rect(x, y0 + bh - 5, 2, 1, Cv.C(20, 20, 20)); } }
        if (kind == 3)
        {
            c.Rect(roofX0 + 6, y0 + 6, 3, bh - 14, Cv.C(30, 30, 34));
            c.Rect(roofX0 + 6, y0 + 6, 3, (bh - 14) / 2, Cv.C(220, 40, 40)); c.Rect(roofX0 + 6, y0 + 6 + (bh - 14) / 2, 3, (bh - 14) / 2, Cv.C(40, 90, 230));
            c.Rect(x0 + bw - 18, y0 + 1, 12, bh - 5, Cv.C(26, 26, 30)); c.Rect(x0 + 2, y0 + 1, 8, bh - 5, Cv.C(26, 26, 30));
        }
        if (kind == 4) { for (int x = x0 + 8; x < roofX1 - 2; x += 10) c.Rect(x, y0 + 5, 1, bh - 12, Cv.Mul(body, 0.85)); }
        // kerusakan: penyok, karat, lubang peluru, kaca pecah
        for (int i = 0; i < 6; i++) c.Ell(x0 + Ri(4, bw - 4), y0 + Ri(2, bh - 4), Ri(2, 5), Ri(1, 3), Cv.C(0, 0, 0, 50));
        for (int i = 0; i < 10; i++) c.Rect(x0 + Ri(3, bw - 4), y0 + Ri(2, bh - 4), Ri(1, 3), 1, Cv.C(130, 70, 36, 170));
        for (int i = 0; i < 5; i++) { int bx = x0 + Ri(4, bw - 4), by = y0 + Ri(3, bh - 5); c.Set(bx, by, Cv.C(10, 10, 10)); c.Put(bx + 1, by, Cv.C(200, 200, 200, 100)); }
        int broken = burnt ? 3 : Ri(0, 3);
        if (broken > 0) for (int x = wsX0; x < wsX1; x++) for (int y = y0 + 3; y < y0 + bh - 6; y++) if (Cv.A(c.Get(x, y)) == 255 && c.Get(x, y) == glass && N.H(x, y, seed) < 0.55) c.Set(x, y, Cv.C(14, 12, 12));
        if (broken > 1) for (int x = rwX0; x < rwX1; x++) for (int y = y0 + 4; y < y0 + bh - 7; y++) if (N.H(x, y, seed + 1) < 0.6) c.Set(x, y, Cv.C(14, 12, 12));
        for (int i = 0; i < 4; i++) c.Set(wsX0 + Ri(0, wsX1 - wsX0), y0 + Ri(4, bh - 8), Cv.C(160, 190, 210));
        if (burnt)
        {
            for (int y = 0; y < c.h; y++) for (int x = 0; x < c.w; x++)
                {
                    uint v = c.Get(x, y); if (Cv.A(v) < 255) continue;
                    double n = N.F(x * 2, y * 2, 256, seed);
                    if (n > 0.62) c.Set(x, y, Cv.C(120, 70, 40)); else if (n < 0.33) c.Set(x, y, Cv.C(20, 18, 18)); else if (N.H(x, y, seed) > 0.97) c.Set(x, y, Cv.C(200, 196, 186));
                }
        }
        c.Outline(Cv.C(10, 10, 12, 150));
        return c;
    }

    public static Cv Bus(int seed)
    {
        rng = new Random(seed);
        int W = 150, H = 44; var c = new Cv(W + 4, H + 6);
        int x0 = 2, y0 = 3, bh = H - 4; uint body = Cv.C(206, 150, 40);
        c.RRect(x0 + 2, y0 + 5, W, bh, 6, Cv.C(0, 0, 0, 110));
        foreach (int wx in new[] { x0 + 16, x0 + W - 34 }) { c.Rect(wx, y0 - 2, 14, 4, Cv.C(18, 18, 20)); c.Rect(wx, y0 + bh - 2, 14, 4, Cv.C(18, 18, 20)); }
        c.RRect(x0, y0, W, bh, 6, Cv.Mul(body, 0.6)); c.RRect(x0, y0, W, bh - 4, 6, body);
        c.Rect(x0 + 6, y0 + 4, W - 16, bh - 12, Cv.Mul(body, 1.1));
        for (int x = x0 + 14; x < x0 + W - 24; x += 22) { c.Rect(x, y0 + bh / 2 - 6, 10, 9, Cv.C(170, 172, 168)); c.Rect(x, y0 + bh / 2 - 6, 10, 1, Cv.C(210, 210, 206)); }
        c.Rect(x0 + W - 8, y0 + 4, 5, bh - 12, Cv.C(30, 40, 54));
        for (int x = x0 + 4; x < x0 + W - 10; x += 9) { c.Rect(x, y0 + bh - 7, 7, 3, Cv.C(30, 40, 54)); c.Rect(x, y0 + 1, 7, 2, Cv.C(30, 40, 54)); }
        c.Rect(x0, y0 + bh - 4, W, 1, Cv.C(30, 30, 30));
        for (int i = 0; i < 18; i++) c.Rect(x0 + Ri(3, W - 4), y0 + Ri(2, bh - 4), Ri(1, 4), 1, Cv.C(130, 70, 36, 170));
        for (int x = x0 + 4; x < x0 + W - 10; x += 9) if (Rn() < 0.6) c.Rect(x + 1, y0 + bh - 7, 5, 3, Cv.C(12, 10, 10));
        c.Outline(Cv.C(10, 10, 12, 150));
        return c;
    }

    // --------------------------------------------------------- helikopter jatuh
    public static Cv Heli()
    {
        rng = new Random(77);
        var c = new Cv(160, 112);
        uint olive = Cv.C(74, 86, 54), dark = Cv.C(46, 54, 34), glass = Cv.C(30, 40, 52);
        c.Ell(70, 62, 38, 20, Cv.C(0, 0, 0, 100));
        // ekor patah menukik
        for (int i = 0; i < 64; i++)
        {
            double t = i / 64.0, x = 92 + i * 0.95, y = 56 + i * 0.32 + Math.Sin(t * 3) * 2;
            int r = (int)(6 - t * 3);
            c.Disc(x, y + 3, r, Cv.C(0, 0, 0, 60)); c.Disc(x, y, r, i % 9 == 0 ? dark : olive);
        }
        c.Rect(150, 70, 4, 16, dark); c.Rect(146, 76, 12, 3, Cv.C(30, 30, 30)); // rotor ekor
        // badan
        c.Ell(66, 56, 36, 18, dark); c.Ell(66, 54, 34, 16, olive); c.Ell(62, 50, 26, 8, Cv.Mul(olive, 1.15));
        // kokpit (depan kiri) pecah
        c.Ell(36, 55, 12, 11, Cv.C(26, 30, 26)); c.Ell(35, 54, 10, 9, glass);
        for (int i = 0; i < 40; i++) c.Set(Ri(27, 44), Ri(47, 62), N.H(i, 1, 2) < 0.5 ? Cv.C(10, 10, 12) : Cv.C(120, 150, 180));
        // pintu terbuka, kotak amunisi, nomor lambung
        c.Rect(58, 40, 20, 4, Cv.C(24, 26, 20)); c.Rect(74, 64, 14, 8, Cv.C(20, 22, 18));
        c.Rect(80, 46, 3, 7, Cv.C(220, 220, 210)); c.Rect(85, 46, 3, 7, Cv.C(220, 220, 210)); c.Rect(84, 46, 1, 7, Cv.C(220, 220, 210));
        // hub rotor + 2 bilah tersisa (bengkok)
        c.Disc(64, 52, 5, Cv.C(40, 40, 42)); c.Disc(64, 52, 2.5, Cv.C(90, 90, 92));
        for (int i = 0; i < 52; i++) { double x = 64 - i, y = 52 - i * 0.55 + i * i * 0.006; c.Rect((int)x, (int)y, 2, 3, Cv.C(30, 30, 32)); }
        for (int i = 0; i < 40; i++) { double x = 64 + i * 0.4, y = 52 + i; c.Rect((int)x, (int)y, 3, 2, Cv.C(30, 30, 32)); }
        // gosong & bara
        for (int y = 0; y < c.h; y++) for (int x = 0; x < c.w; x++)
            {
                uint v = c.Get(x, y); if (Cv.A(v) < 255) continue;
                double n = N.F(x * 1.3, y * 1.3, 512, 91);
                if (n > 0.6) c.Set(x, y, Cv.C(22, 20, 18)); else if (n > 0.56) c.Set(x, y, Cv.C(70, 52, 36));
                if (n > 0.66 && N.H(x, y, 5) > 0.93) c.Set(x, y, Cv.C(255, 140, 40));
            }
        c.Outline(Cv.C(8, 8, 10, 160));
        return c;
    }
    public static Cv Blade()
    {
        var c = new Cv(56, 12);
        for (int i = 0; i < 50; i++) c.Rect(3 + i, 5 + (int)(Math.Sin(i * 0.08) * 2), 1, 3, Cv.C(32, 32, 34));
        c.Rect(3, 9, 50, 1, Cv.C(0, 0, 0, 90)); c.Outline(Cv.C(8, 8, 10, 120));
        return c;
    }
    public static Cv ScorchBig()
    {
        var c = new Cv(128, 128);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                double dx = (x - 64) / 64.0, dy = (y - 64) / 64.0, d = Math.Sqrt(dx * dx + dy * dy);
                double n = N.F(x * 0.8, y * 0.8, 1024, 12);
                double a = (1 - d) * 1.5 + (n - 0.5) * 0.9;
                if (a <= 0) continue;
                int al = (int)(Math.Min(1, a) * 220);
                c.Set(x, y, Cv.C(14 + (int)(n * 14), 12 + (int)(n * 10), 12, al));
            }
        return c;
    }

    // ------------------------------------------------- helikopter penyelamat
    // tampak atas, hidung ke kanan; rotor utama digambar terpisah (berputar di game)
    public static Cv HeliFly()
    {
        rng = new Random(91);
        var c = new Cv(176, 72);
        uint body = Cv.C(58, 70, 50), hi = Cv.C(86, 100, 72), dark = Cv.C(36, 44, 32), glass = Cv.C(60, 96, 120);
        // ekor
        c.Rect(20, 33, 64, 6, dark); c.Rect(20, 33, 64, 2, body);
        c.Rect(12, 24, 12, 24, dark); c.Rect(14, 26, 8, 20, body); // sirip
        c.Rect(6, 22, 4, 28, Cv.C(30, 30, 32)); // rotor ekor
        // badan
        c.Ell(116, 36, 42, 19, dark); c.Ell(116, 34, 40, 17, body); c.Ell(112, 30, 30, 8, hi);
        // kokpit
        c.Ell(146, 36, 13, 12, Cv.C(30, 34, 30)); c.Ell(147, 35, 11, 10, glass); c.Line(140, 30, 152, 34, Cv.C(170, 210, 230)); c.Line(141, 33, 150, 36, Cv.C(120, 160, 190));
        // pintu samping terbuka + skid
        c.Rect(96, 18, 22, 3, Cv.C(20, 22, 18)); c.Rect(96, 51, 22, 3, Cv.C(20, 22, 18));
        c.Rect(84, 14, 64, 2, Cv.C(70, 72, 76)); c.Rect(84, 56, 64, 2, Cv.C(70, 72, 76));
        // mesin & knalpot
        c.Rect(98, 28, 20, 12, dark); c.Rect(100, 30, 16, 8, Cv.C(48, 56, 42)); c.Disc(96, 34, 3, Cv.C(28, 28, 28));
        // tanda palang merah (penyelamat)
        c.Rect(124, 29, 12, 12, Cv.C(230, 230, 220)); c.Rect(128, 30, 4, 10, Cv.C(200, 30, 30)); c.Rect(125, 33, 10, 4, Cv.C(200, 30, 30));
        // garis hazard di ekor
        for (int x = 40; x < 80; x += 8) c.Rect(x, 33, 4, 6, Cv.C(210, 170, 40));
        c.Outline(Cv.C(8, 8, 10, 170));
        return c;
    }
    public static Cv Rotor()
    {
        var c = new Cv(176, 176);
        // cakram blur tipis
        for (int y = 0; y < 176; y++) for (int x = 0; x < 176; x++)
            {
                double dx = x - 87.5, dy = y - 87.5, d = Math.Sqrt(dx * dx + dy * dy);
                if (d < 86 && d > 8) c.Set(x, y, Cv.C(30, 30, 34, (int)(26 + 10 * Math.Sin(d * 0.3))));
            }
        for (int k = 0; k < 4; k++)
        {
            double a = k * Math.PI / 2;
            for (int i = 6; i < 86; i++)
            {
                double x = 88 + Math.Cos(a) * i, y = 88 + Math.Sin(a) * i, px = -Math.Sin(a), py = Math.Cos(a);
                for (int w = -2; w <= 2; w++) c.Put((int)(x + px * w), (int)(y + py * w), Cv.C(24, 24, 26, 235));
                c.Put((int)(x - px * 3), (int)(y - py * 3), Cv.C(24, 24, 26, 90));
            }
            for (int i = 80; i < 86; i++) c.Put((int)(88 + Math.Cos(a) * i), (int)(88 + Math.Sin(a) * i), Cv.C(220, 200, 60));
        }
        c.Disc(88, 88, 7, Cv.C(40, 40, 44)); c.Disc(88, 88, 3, Cv.C(110, 110, 114));
        return c;
    }
    public static Cv Helipad()
    {
        var c = new Cv(128, 128);
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                double n = N.F(x, y, 128, 900) - 0.5;
                int v = 74 + (int)(n * 14);
                uint col = Cv.C(v, v, v + 2);
                if (x % 32 == 0 || y % 32 == 0) col = Cv.Add(col, -14);
                c.Set(x, y, col);
            }
        for (int i = 0; i < 128; i++) { for (int k = 0; k < 4; k++) { uint h = ((i / 8) % 2 == 0) ? Cv.C(220, 176, 40) : Cv.C(30, 30, 30); c.Set(i, k, h); c.Set(i, 127 - k, h); c.Set(k, i, h); c.Set(127 - k, i, h); } }
        for (int y = 0; y < 128; y++) for (int x = 0; x < 128; x++)
            {
                double d = Math.Sqrt((x - 63.5) * (x - 63.5) + (y - 63.5) * (y - 63.5));
                if (d > 44 && d < 50) c.Set(x, y, Cv.C(226, 182, 44));
            }
        c.Rect(46, 40, 8, 48, Cv.C(236, 236, 228)); c.Rect(74, 40, 8, 48, Cv.C(236, 236, 228)); c.Rect(54, 60, 20, 8, Cv.C(236, 236, 228));
        Crack(c, 20, 100, 0.4, 30, 1);
        return c;
    }

    // ---------------------------------------------------- ikon item (jelas beda)
    public static Cv ArmorIcon()
    {
        var c = new Cv(24, 24);
        c.Rect(3, 3, 18, 19, Cv.C(14, 20, 40, 120));
        // rompi biru taktis + lambang perisai
        c.RRect(4, 4, 16, 17, 3, Cv.C(40, 86, 170)); c.Rect(9, 3, 6, 4, Cv.C(0, 0, 0, 0));
        c.Rect(4, 4, 5, 3, Cv.C(60, 110, 200)); c.Rect(15, 4, 5, 3, Cv.C(60, 110, 200));
        c.Rect(6, 13, 12, 2, Cv.C(24, 52, 110)); c.Rect(6, 17, 12, 2, Cv.C(24, 52, 110));
        for (int y = 7; y < 13; y++) { int w = y < 10 ? 3 : 3 - (y - 10); c.Rect(12 - w, y, w * 2, 1, Cv.C(220, 230, 255)); }
        c.Outline(Cv.C(6, 10, 24, 230));
        return c;
    }
    public static Cv AmmoIcon()
    {
        var c = new Cv(24, 24);
        // kotak amunisi hijau tentara + 3 peluru kuning di atasnya
        c.Rect(3, 11, 18, 10, Cv.C(70, 86, 46)); c.Rect(3, 11, 18, 2, Cv.C(98, 118, 66)); c.Rect(3, 19, 18, 2, Cv.C(46, 58, 30));
        c.Rect(9, 14, 6, 3, Cv.C(210, 190, 90)); c.Rect(10, 15, 4, 1, Cv.C(60, 50, 20));
        for (int k = 0; k < 3; k++) { int x = 6 + k * 5; c.Rect(x, 4, 3, 7, Cv.C(200, 150, 50)); c.Rect(x, 2, 3, 3, Cv.C(230, 200, 120)); c.Set(x + 1, 2, Cv.C(250, 230, 160)); }
        c.Outline(Cv.C(10, 10, 8, 230));
        return c;
    }

    // ------------------------------------------------------------- api & asap
    public static List<Cv> Fire()
    {
        var L = new List<Cv>();
        for (int f = 0; f < 8; f++)
        {
            var c = new Cv(32, 48);
            for (int y = 0; y < 48; y++) for (int x = 0; x < 32; x++)
                {
                    double yn = 1 - y / 47.0; // 0 = bawah
                    double t = f / 8.0 * 48;
                    double turb = N.F(x * 1.6, y * 1.1 + t * 2.2, 4096, 500) - 0.5;
                    double half = 15 * Math.Pow(1 - yn, 0.5) * (0.8 + 0.2 * Math.Sin(yn * 3.1 + f));
                    double dx = Math.Abs(x + 0.5 - 16 - turb * 14 * yn) / Math.Max(0.5, half);
                    double inten = (1 - dx) * (1.25 - yn * 1.05) + turb * 0.7;
                    if (inten < 0.16) continue;
                    uint col;
                    if (inten > 0.9) col = Cv.C(255, 248, 210);
                    else if (inten > 0.7) col = Cv.C(255, 214, 90);
                    else if (inten > 0.5) col = Cv.C(252, 142, 32);
                    else if (inten > 0.32) col = Cv.C(214, 62, 20);
                    else col = Cv.C(120, 30, 16, 170);
                    c.Set(x, y, col);
                }
            L.Add(c);
        }
        return L;
    }
    public static List<Cv> Smoke()
    {
        var L = new List<Cv>();
        for (int f = 0; f < 4; f++)
        {
            var c = new Cv(32, 32);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
                {
                    double dx = (x - 15.5) / 15.5, dy = (y - 15.5) / 15.5, d = Math.Sqrt(dx * dx + dy * dy);
                    double n = N.F(x * 2, y * 2, 64, 600 + f * 7);
                    double a = (1 - d) * 1.6 + (n - 0.5) * 1.2 - 0.25;
                    if (a <= 0) continue;
                    int v = 150 + (int)((n - 0.5) * 60) - (int)(dy * 26);
                    c.Set(x, y, Cv.C(v, v, v + 4, (int)(Math.Min(1, a) * 255)));
                }
            L.Add(c);
        }
        return L;
    }
    public static Cv Dot(int s)
    {
        var c = new Cv(s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) c.Set(x, y, Cv.C(255, 255, 255));
        return c;
    }

    // ------------------------------------------------------- lampu jalan dll
    // lampu jalan tampak atas: tiang di bawah, lengan ke atas (diputar di game ke arah jalan)
    public static Cv StreetLamp()
    {
        var c = new Cv(16, 48);
        c.Disc(9, 43, 4, Cv.C(0, 0, 0, 110));
        c.Disc(8, 41, 4, Cv.C(40, 42, 46)); c.Disc(8, 41, 2.6, Cv.C(70, 72, 76)); c.Disc(7, 40, 1, Cv.C(120, 122, 126));
        c.Rect(7, 9, 2, 32, Cv.C(54, 56, 60)); c.Rect(7, 9, 1, 32, Cv.C(90, 92, 96));
        c.Rect(10, 13, 2, 30, Cv.C(0, 0, 0, 70)); // bayangan lengan
        c.Ell(8, 6, 5, 4, Cv.C(36, 38, 42)); c.Ell(8, 6, 3.4, 2.4, Cv.C(255, 214, 140));
        return c;
    }
    public static Cv TrafficLight()
    {
        var c = new Cv(16, 32);
        c.Disc(8, 27, 3, Cv.C(40, 42, 46)); c.Rect(7, 8, 2, 20, Cv.C(54, 56, 60));
        c.Rect(4, 2, 8, 12, Cv.C(30, 30, 32)); c.Disc(8, 5, 1.6, Cv.C(240, 50, 40)); c.Disc(8, 8.5, 1.6, Cv.C(60, 50, 20)); c.Disc(8, 12, 1.6, Cv.C(20, 50, 30));
        return c;
    }
    public static Cv Dumpster()
    {
        var c = new Cv(48, 34);
        c.Rect(4, 7, 42, 26, Cv.C(0, 0, 0, 110));
        c.Rect(2, 4, 42, 26, Cv.C(34, 74, 52)); c.Rect(2, 4, 42, 3, Cv.C(54, 104, 76));
        c.Rect(4, 8, 38, 9, Cv.C(26, 58, 40)); c.Line(4, 8, 41, 16, Cv.C(54, 104, 76));
        for (int i = 0; i < 14; i++) c.Rect(Ri(4, 40), Ri(18, 28), Ri(2, 5), 2, Cv.C(Ri(30, 90), Ri(30, 80), Ri(30, 70)));
        for (int i = 0; i < 12; i++) c.Rect(Ri(3, 42), Ri(5, 29), Ri(1, 3), 1, Cv.C(120, 66, 36, 180));
        c.Rect(2, 29, 42, 1, Cv.C(20, 30, 24)); c.Outline(Cv.C(8, 8, 10, 150));
        return c;
    }
    public static Cv Rubble()
    {
        var c = new Cv(64, 48);
        rng = new Random(55);
        c.Ell(33, 28, 30, 18, Cv.C(0, 0, 0, 100));
        for (int i = 0; i < 34; i++)
        {
            double a = Rn() * 6.28, r = Rn();
            int x = 32 + (int)(Math.Cos(a) * r * 26), y = 24 + (int)(Math.Sin(a) * r * 15), s = Ri(3, 10);
            int v = Ri(84, 140);
            c.Rect(x - s / 2 + 1, y - s / 2 + 2, s, s, Cv.C(20, 20, 22, 160));
            c.Rect(x - s / 2, y - s / 2, s, s, Cv.C(v, v - 4, v - 10));
            c.Rect(x - s / 2, y - s / 2, s, 1, Cv.C(v + 30, v + 26, v + 20));
        }
        for (int i = 0; i < 5; i++) { int x = Ri(10, 54), y = Ri(8, 40); c.Line(x, y, x + Ri(-10, 10), y - Ri(4, 12), Cv.C(110, 60, 36)); } // besi beton
        for (int i = 0; i < 8; i++) { int x = Ri(10, 54), y = Ri(8, 40); c.Rect(x, y, 4, 2, Cv.C(128, 54, 40)); }
        c.Outline(Cv.C(8, 8, 10, 130));
        return c;
    }
    public static Cv Barricade()
    {
        var c = new Cv(40, 18);
        c.Rect(4, 12, 34, 4, Cv.C(0, 0, 0, 100));
        c.Rect(3, 3, 2, 12, Cv.C(60, 60, 62)); c.Rect(35, 3, 2, 12, Cv.C(60, 60, 62));
        for (int x = 2; x < 38; x++) for (int y = 5; y < 10; y++) c.Set(x, y, ((x + y) / 3) % 2 == 0 ? Cv.C(230, 120, 30) : Cv.C(236, 236, 230));
        c.Disc(6, 4, 1.5, Cv.C(255, 160, 40)); c.Outline(Cv.C(8, 8, 10, 140));
        return c;
    }
    public static List<Cv> Decor()
    {
        var L = new List<Cv>(); Cv c;
        rng = new Random(909);
        c = new Cv(32, 32); for (int i = 0; i < 9; i++) { int x = Ri(4, 28), y = Ri(4, 28), s = Ri(2, 5), v = Ri(90, 140); c.Rect(x + 1, y + 1, s, s, Cv.C(14, 14, 16, 150)); c.Rect(x, y, s, s, Cv.C(v, v - 3, v - 8)); } L.Add(c); // puing
        c = new Cv(32, 32); for (int i = 0; i < 5; i++) { int x = Ri(3, 24), y = Ri(3, 26); c.Rect(x, y, 6, 4, Cv.C(200, 196, 180)); c.Rect(x + 1, y + 1, 4, 1, Cv.C(120, 118, 110)); c.Set(x + 5, y, Cv.C(160, 156, 140)); } L.Add(c); // kertas
        c = new Cv(32, 32); for (int i = 0; i < 18; i++) { int x = Ri(4, 28), y = Ri(4, 28); c.Set(x, y, Cv.C(170, 200, 215)); if (Rn() < 0.5) c.Set(x + 1, y, Cv.C(100, 130, 150)); } L.Add(c); // kaca
        c = new Cv(32, 32); c.Ell(17, 20, 10, 6, Cv.C(0, 0, 0, 110)); c.Disc(12, 16, 6, Cv.C(26, 26, 30)); c.Disc(20, 18, 6.5, Cv.C(30, 30, 34)); c.Disc(16, 12, 5, Cv.C(34, 34, 38)); c.Set(14, 10, Cv.C(90, 90, 96)); c.Set(19, 15, Cv.C(90, 90, 96)); c.Rect(15, 7, 2, 2, Cv.C(60, 60, 64)); L.Add(c); // kantong sampah
        c = new Cv(32, 32); c.Rect(10, 21, 12, 3, Cv.C(0, 0, 0, 100)); c.Rect(9, 19, 12, 3, Cv.C(230, 100, 30)); for (int y = 8; y < 19; y++) { int ww = (y - 6) / 2; c.Rect(15 - ww, y, ww * 2 + 1, 1, (y > 11 && y < 14) ? Cv.C(236, 236, 230) : Cv.C(240, 110, 30)); } L.Add(c); // kerucut
        c = new Cv(32, 32); c.Ell(17, 19, 9, 5, Cv.C(0, 0, 0, 100)); c.Ell(16, 16, 9, 6, Cv.C(22, 22, 24)); c.Ell(16, 16, 5, 3, Cv.C(48, 48, 50)); c.Ell(16, 16, 3, 1.6, Cv.C(14, 14, 16)); L.Add(c); // ban
        c = new Cv(32, 32); for (int i = 0; i < 7; i++) { int x = Ri(3, 24), y = Ri(4, 26); c.Rect(x + 1, y + 1, 7, 3, Cv.C(14, 14, 16, 130)); c.Rect(x, y, 7, 3, Cv.C(Ri(110, 140), 52, 40)); c.Rect(x, y, 7, 1, Cv.C(150, 80, 60)); } L.Add(c); // bata
        c = new Cv(32, 32); c.Ell(16, 16, 10, 7, Cv.C(60, 12, 12, 150)); c.Ell(13, 14, 4, 3, Cv.C(40, 6, 6, 170)); for (int i = 0; i < 6; i++) c.Disc(Ri(4, 28), Ri(4, 28), 1, Cv.C(60, 12, 12, 160)); L.Add(c); // darah kering
        c = new Cv(32, 32); for (int i = 0; i < 12; i++) { int x = Ri(3, 28), y = Ri(3, 28); c.Ell(x, y, 2, 1, Rn() < 0.5 ? Cv.C(110, 80, 40) : Cv.C(90, 60, 30)); } L.Add(c); // daun kering
        c = new Cv(32, 32); for (int i = 0; i < 5; i++) { int x = Ri(4, 26), y = Ri(4, 26); c.Rect(x, y, 4, 2, Cv.C(170, 30, 30)); c.Rect(x, y, 1, 2, Cv.C(200, 200, 200)); } L.Add(c); // kaleng
        c = new Cv(32, 32); c.Disc(17, 21, 5, Cv.C(0, 0, 0, 100)); c.Disc(16, 18, 5, Cv.C(170, 34, 30)); c.Disc(16, 18, 3, Cv.C(200, 50, 40)); c.Rect(10, 17, 12, 3, Cv.C(150, 28, 26)); c.Disc(16, 18, 1.3, Cv.C(230, 200, 60)); L.Add(c); // hidran
        c = new Cv(32, 32); for (int i = 0; i < 14; i++) { int x = Ri(4, 28), y = Ri(4, 28); c.Rect(x, y, 2, 1, Cv.C(200, 160, 60)); } L.Add(c); // selongsong peluru
        return L;
    }

    // --------------------------------------------------------------- neon
    static readonly Dictionary<char, string> Font = new Dictionary<char, string> {
        {'A',"010101111101101"},{'B',"110101110101110"},{'C',"011100100100011"},{'D',"110101101101110"},{'E',"111100110100111"},
        {'F',"111100110100100"},{'H',"101101111101101"},{'I',"111010010010111"},{'L',"100100100100111"},{'M',"101111111101101"},
        {'N',"110101101101101"},{'O',"010101101101010"},{'P',"110101110100100"},{'R',"110101110101101"},{'T',"111010010010010"},
        {'U',"101101101101111"},{'Z',"111001010100111"},{'2',"110001010100111"},{'4',"101101111001001"},{'S',"011100010001110"},
        {'K',"101101110101101"},{'G',"011100101101011"},{'X',"101101010101101"},{'Y',"101101010010010"},{'V',"101101101101010"},
        {' ',"000000000000000"} };
    public static Cv Neon(string text, uint col, int seed)
    {
        rng = new Random(seed);
        int w = text.Length * 4 + 5, h = 11;
        var c = new Cv(w, h);
        c.Rect(0, 0, w, h, Cv.C(12, 10, 16, 230));
        uint glow = Cv.WithA(col, 110), core = Cv.Mix(col, Cv.C(255, 255, 255), 0.55), dead = Cv.C(60, 50, 60);
        for (int x = 0; x < w; x++) { c.Set(x, 0, glow); c.Set(x, h - 1, glow); }
        for (int y = 0; y < h; y++) { c.Set(0, y, glow); c.Set(w - 1, y, glow); }
        int deadIdx = Rn() < 0.5 ? Ri(0, text.Length) : -1;
        for (int i = 0; i < text.Length; i++)
        {
            string g; if (!Font.TryGetValue(text[i], out g)) continue;
            for (int k = 0; k < 15; k++)
            {
                if (g[k] != '1') continue;
                int x = 3 + i * 4 + k % 3, y = 3 + k / 3;
                c.Set(x, y, i == deadIdx ? dead : core);
            }
        }
        for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
            {
                if (c.Get(x, y) == core) continue;
                bool n = c.Get(x - 1, y) == core || c.Get(x + 1, y) == core || c.Get(x, y - 1) == core || c.Get(x, y + 1) == core;
                if (n) c.Set(x, y, Cv.Mix(Cv.C(12, 10, 16), col, 0.6));
            }
        return c;
    }
}
