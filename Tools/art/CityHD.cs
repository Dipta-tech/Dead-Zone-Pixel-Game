// DEAD ZONE - latar kota resolusi tinggi (4x) dengan tampilan semi-realistis.
// 1) Permukaan utama (aspal, trotoar, atap, marka) digambar ulang langsung di 128 px / sel.
// 2) Gambar lain (mobil, fasad, props) di-upscale 4x secara halus (EPX x2 + blur), lalu diberi
//    relief cahaya dari kiri atas dan tekstur halus agar terlihat "3D", bukan kotak-kotak piksel.
// Setiap frame diberi gutter G px (tepi diperpanjang) supaya filter bilinear/mipmap tidak bocor
// antar frame. Art.cs membaca format ini untuk semua gambar di "v3/city/".
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CityArt.cs.
using System;
using System.Collections.Generic;

public static class HD
{
    public const int K = 4;   // skala resolusi
    public const int G = 8;   // gutter tiap sisi frame
    const int S = 128;        // ukuran sel HD

    static Random rng = new Random(4242);
    static double Rn() { return rng.NextDouble(); }
    static int Ri(int a, int b) { return rng.Next(a, b); }
    static double Cl01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double t) { t = Cl01(t); return t * t * (3 - 2 * t); }
    static int Wr(int v, int n) { return ((v % n) + n) % n; }

    // fbm periodik (tile mulus) mulai dari sel c0 turun sampai 2 px
    public static double Fb(double x, double y, int period, int s, int c0)
    {
        double sum = 0, amp = 1, tot = 0; int i = 0;
        for (int c = c0; c >= 2; c /= 2) { sum += N.V(x, y, c, period, s + i * 31) * amp; tot += amp; amp *= 0.55; i++; }
        return sum / tot;
    }

    // =============================================================== PACK
    public static Cv Pack(List<Cv> frames, bool wrap)
    {
        int fw = frames[0].w, fh = frames[0].h, cw = fw + 2 * G, ch = fh + 2 * G;
        var o = new Cv(cw * frames.Count, ch);
        for (int k = 0; k < frames.Count; k++)
        {
            var f = frames[k];
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++)
                {
                    int sx = x - G, sy = y - G;
                    if (wrap) { sx = Wr(sx, fw); sy = Wr(sy, fh); }
                    else { sx = Math.Max(0, Math.Min(fw - 1, sx)); sy = Math.Max(0, Math.Min(fh - 1, sy)); }
                    o.p[k * cw + x + y * o.w] = f.p[sx + sy * fw];
                }
        }
        return o;
    }
    public static Cv Pack1(Cv f, bool wrap) { var l = new List<Cv>(); l.Add(f); return Pack(l, wrap); }

    // ======================================================= baca PNG -> Cv / potong strip
    public static Cv LoadPng(string path)
    {
        using (var src = new System.Drawing.Bitmap(path))
        using (var b = new System.Drawing.Bitmap(src.Width, src.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = System.Drawing.Graphics.FromImage(b)) { g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy; g.DrawImage(src, 0, 0, src.Width, src.Height); }
            var c = new Cv(b.Width, b.Height);
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            var ints = new int[c.p.Length];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, ints, 0, ints.Length);
            b.UnlockBits(d);
            for (int i = 0; i < ints.Length; i++) c.p[i] = unchecked((uint)ints[i]);
            return c;
        }
    }
    public static List<Cv> Slice(Cv s)
    {
        var l = new List<Cv>(); int n = Math.Max(1, s.w / s.h);
        for (int k = 0; k < n; k++)
        {
            var f = new Cv(s.h, s.h);
            for (int y = 0; y < s.h; y++) for (int x = 0; x < s.h; x++) f.p[x + y * s.h] = s.p[k * s.h + x + y * s.w];
            l.Add(f);
        }
        return l;
    }

    // ========================================================= UPSCALE 4x
    static bool Sim(uint a, uint b)
    {
        int aa = Cv.A(a), ab = Cv.A(b);
        if (aa < 20 && ab < 20) return true;
        if (Math.Abs(aa - ab) > 60) return false;
        return Math.Abs(Cv.R(a) - Cv.R(b)) + Math.Abs(Cv.G(a) - Cv.G(b)) + Math.Abs(Cv.B(a) - Cv.B(b)) < 36;
    }
    static uint Px(Cv s, int x, int y, bool wrap)
    {
        if (wrap) return s.p[Wr(x, s.w) + Wr(y, s.h) * s.w];
        if (x < 0 || y < 0 || x >= s.w || y >= s.h) return 0;
        return s.p[x + y * s.w];
    }
    static Cv Epx(Cv s, bool wrap)
    {
        var o = new Cv(s.w * 2, s.h * 2); int W = o.w;
        for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++)
            {
                uint P = Px(s, x, y, wrap), A = Px(s, x, y - 1, wrap), B = Px(s, x + 1, y, wrap), C = Px(s, x - 1, y, wrap), D = Px(s, x, y + 1, wrap);
                uint e1 = P, e2 = P, e3 = P, e4 = P;
                if (Sim(C, A) && !Sim(C, D) && !Sim(A, B)) e1 = A;
                if (Sim(A, B) && !Sim(A, C) && !Sim(B, D)) e2 = B;
                if (Sim(D, C) && !Sim(D, B) && !Sim(C, A)) e3 = C;
                if (Sim(B, D) && !Sim(B, A) && !Sim(D, C)) e4 = D;
                o.p[2 * x + 2 * y * W] = e1; o.p[2 * x + 1 + 2 * y * W] = e2;
                o.p[2 * x + (2 * y + 1) * W] = e3; o.p[2 * x + 1 + (2 * y + 1) * W] = e4;
            }
        return o;
    }
    static void Blur(float[] v, int w, int h, bool wrap)
    {
        float[] k = { 1, 4, 6, 4, 1 };
        var t = new float[v.Length];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float s = 0;
                for (int i = -2; i <= 2; i++) { int xx = x + i; if (wrap) xx = Wr(xx, w); else if (xx < 0 || xx >= w) continue; s += v[xx + y * w] * k[i + 2]; }
                t[x + y * w] = s / 16f;
            }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float s = 0;
                for (int i = -2; i <= 2; i++) { int yy = y + i; if (wrap) yy = Wr(yy, h); else if (yy < 0 || yy >= h) continue; s += t[x + yy * w] * k[i + 2]; }
                v[x + y * w] = s / 16f;
            }
    }

    // grain: tekstur material; relief: kekuatan bayangan cahaya kiri-atas; seed: variasi noise
    public static Cv Up(Cv src, bool wrap, double grain, double relief, int seed)
    {
        var e = Epx(Epx(src, wrap), wrap);
        int w = e.w, h = e.h, n = w * h;
        var R = new float[n]; var Gc = new float[n]; var B = new float[n]; var A = new float[n];
        for (int i = 0; i < n; i++)
        {
            uint c = e.p[i]; float a = Cv.A(c) / 255f;
            A[i] = a; R[i] = Cv.R(c) * a; Gc[i] = Cv.G(c) * a; B[i] = Cv.B(c) * a;
        }
        Blur(R, w, h, wrap); Blur(Gc, w, h, wrap); Blur(B, w, h, wrap); Blur(A, w, h, wrap);
        var Hh = new float[n];
        for (int i = 0; i < n; i++)
        {
            float a = A[i]; float lum = a > 0.003f ? (R[i] * 0.3f + Gc[i] * 0.59f + B[i] * 0.11f) / a / 255f : 0;
            Hh[i] = a * 0.55f + lum * a * 0.45f;
        }
        Blur(Hh, w, h, wrap); Blur(Hh, w, h, wrap);
        int period = Math.Max(w, h);
        var o = new Cv(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = x + y * w; float a = A[i];
                if (a < 0.004f) { o.p[i] = 0; continue; }
                double r = R[i] / a, g = Gc[i] / a, b = B[i] / a;
                double hp = Hs(Hh, w, h, x + 2, y + 2, wrap), hm = Hs(Hh, w, h, x - 2, y - 2, wrap);
                double f = 1 + (hp - hm) * relief;
                if (grain > 0) f += grain * ((Fb(x, y, period, seed, 16) - 0.5) * 0.9 + (N.H(x, y, seed + 7) - 0.5) * 0.55);
                f = Math.Max(0.45, Math.Min(1.6, f));
                o.p[i] = Cv.C((int)(r * f), (int)(g * f), (int)(b * f), (int)(a * 255));
            }
        return o;
    }
    // Upscale 4x versi TAJAM untuk karakter: EPX x2, blur sangat ringan, unsharp mask, siluet anti-alias
    // yang tegas (bukan halo blur), lalu shading volume: kubah dari jarak ke tepi siluet -> cahaya
    // kunci kiri-atas + rim light di tepi + AO di bagian bawah. Hasil: tampak "pre-rendered 3D".
    static void Blur3(float[] v, int w, int h)
    {
        var t = new float[v.Length];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float a = v[Math.Max(0, x - 1) + y * w], b = v[x + y * w], c = v[Math.Min(w - 1, x + 1) + y * w];
                t[x + y * w] = (a + 2 * b + c) * 0.25f;
            }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float a = t[x + Math.Max(0, y - 1) * w], b = t[x + y * w], c = t[x + Math.Min(h - 1, y + 1) * w];
                v[x + y * w] = (a + 2 * b + c) * 0.25f;
            }
    }
    public static Cv UpSharp(Cv src, double relief, double sharpen, int seed, bool hardAlpha = true, bool foot = true)
    {
        var e = Epx(Epx(src, false), false);
        int w = e.w, h = e.h, n = w * h;
        var R = new float[n]; var Gc = new float[n]; var B = new float[n]; var A = new float[n];
        for (int i = 0; i < n; i++)
        {
            uint c = e.p[i]; float a = Cv.A(c) / 255f;
            A[i] = a; R[i] = Cv.R(c) * a; Gc[i] = Cv.G(c) * a; B[i] = Cv.B(c) * a;
        }
        // warna dihaluskan (hilangkan tangga piksel), alpha hanya sedikit -> siluet tetap tegas
        Blur(R, w, h, false); Blur(Gc, w, h, false); Blur(B, w, h, false); Blur3(A, w, h);
        // warna lurus (un-premultiply) + unsharp mask
        var cr = new float[n]; var cg = new float[n]; var cb = new float[n];
        var A5 = new float[n];
        for (int i = 0; i < n; i++) A5[i] = Cv.A(e.p[i]) / 255f;
        Blur(A5, w, h, false);
        for (int i = 0; i < n; i++) { float a = A5[i]; if (a > 0.004f) { cr[i] = R[i] / a; cg[i] = Gc[i] / a; cb[i] = B[i] / a; } }
        // isi piksel transparan dengan warna tetangga agar blur unsharp tidak menarik hitam dari luar
        for (int pass = 0; pass < 3; pass++)
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = x + y * w; if (A[i] > 0.004f || cr[i] + cg[i] + cb[i] > 0) continue;
                    float sr = 0, sg = 0, sb = 0; int k = 0;
                    for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                        {
                            int xx = x + dx, yy = y + dy; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                            int j = xx + yy * w; if (cr[j] + cg[j] + cb[j] <= 0) continue;
                            sr += cr[j]; sg += cg[j]; sb += cb[j]; k++;
                        }
                    if (k > 0) { cr[i] = sr / k; cg[i] = sg / k; cb[i] = sb / k; }
                }
        var br = (float[])cr.Clone(); var bg = (float[])cg.Clone(); var bb = (float[])cb.Clone();
        Blur(br, w, h, false); Blur(bg, w, h, false); Blur(bb, w, h, false);
        // kubah volume dari alpha (jarak ke tepi, halus)
        var D = (float[])A.Clone();
        for (int k = 0; k < 4; k++) Blur(D, w, h, false);
        var o = new Cv(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = x + y * w;
                // siluet tegas tapi anti-alias
                float a0 = A[i];
                double a = hardAlpha ? Sm((a0 - 0.22) / 0.56) : a0;
                if (a < 0.01) { o.p[i] = 0; continue; }
                double r = cr[i] + (cr[i] - br[i]) * sharpen, g = cg[i] + (cg[i] - bg[i]) * sharpen, b = cb[i] + (cb[i] - bb[i]) * sharpen;
                // normal kubah: y gambar ke bawah, cahaya dari kiri-atas
                double gx = Hs(D, w, h, x + 3, y, false) - Hs(D, w, h, x - 3, y, false);
                double gy = Hs(D, w, h, x, y + 3, false) - Hs(D, w, h, x, y - 3, false);
                double lit = (-gx * 0.75 - gy * 0.65) * 3.0;           // >0 = menghadap cahaya
                double edge = 1.0 - Cl01(D[i] * 1.6);                   // dekat tepi siluet
                double f = 1 + lit * relief;
                f += Math.Max(0, lit) * edge * 0.55 * relief;           // rim light di tepi yang terkena cahaya
                f -= edge * 0.12;                                       // tepi sedikit gelap (ambient occlusion)
                double vy = (double)y / h;
                if (foot) f *= 1.0 - Math.Max(0, vy - 0.78) * 0.5;      // kaki sedikit lebih gelap
                f += (N.H(x, y, seed) - 0.5) * 0.025;                   // dither halus anti-banding
                f = Math.Max(0.4, Math.Min(1.7, f));
                o.p[i] = Cv.C((int)(r * f), (int)(g * f), (int)(b * f), (int)(a * 255));
            }
        return o;
    }
    public static List<Cv> UpSharpAll(List<Cv> l, double relief, double sharpen, int seed, bool hardAlpha = true, bool foot = true)
    {
        var o = new List<Cv>(); int i = 0;
        foreach (var c in l) o.Add(UpSharp(c, relief, sharpen, seed + 17 * i++, hardAlpha, foot));
        return o;
    }
    // Huruf font piksel 8x -> bentuk halus membulat (EPX x3), tepi anti-alias tajam.
    public static Cv UpGlyph(Cv src)
    {
        var e = Epx(Epx(Epx(src, false), false), false);
        int w = e.w, h = e.h, n = w * h;
        var A = new float[n]; var R = new float[n]; var G2 = new float[n]; var B = new float[n];
        for (int i = 0; i < n; i++) { uint c = e.p[i]; float a = Cv.A(c) / 255f; A[i] = a; R[i] = Cv.R(c) * a; G2[i] = Cv.G(c) * a; B[i] = Cv.B(c) * a; }
        Blur3(A, w, h); Blur3(A, w, h); Blur3(R, w, h); Blur3(G2, w, h); Blur3(B, w, h);
        var o = new Cv(w, h);
        for (int i = 0; i < n; i++)
        {
            double a = Sm((A[i] - 0.3) / 0.4);
            if (a < 0.01) continue;
            double ca = Math.Max(0.004, A[i]);
            o.p[i] = Cv.C((int)(R[i] / ca), (int)(G2[i] / ca), (int)(B[i] / ca), (int)(a * 255));
        }
        return o;
    }
    public static List<Cv> UpGlyphAll(List<Cv> l) { var o = new List<Cv>(); foreach (var c in l) o.Add(UpGlyph(c)); return o; }
    static double Hs(float[] v, int w, int h, int x, int y, bool wrap)
    {
        if (wrap) return v[Wr(x, w) + Wr(y, h) * w];
        x = Math.Max(0, Math.Min(w - 1, x)); y = Math.Max(0, Math.Min(h - 1, y));
        return v[x + y * w];
    }
    public static List<Cv> UpAll(List<Cv> l, bool wrap, double grain, double relief, int seed)
    {
        var o = new List<Cv>(); int i = 0;
        foreach (var c in l) o.Add(Up(c, wrap, grain, relief, seed + 17 * i++));
        return o;
    }

    // ======================================================= gambar HD
    static void PutW(Cv c, int x, int y, uint col) { c.Put(Wr(x, c.w), Wr(y, c.h), col); }
    static void Mul(Cv c, int x, int y, double f) { x = Wr(x, c.w); y = Wr(y, c.h); c.p[x + y * c.w] = Cv.Mul(c.p[x + y * c.w], f); }
    // lingkaran lembut (anti-alias) dengan alpha
    static void SoftDisc(Cv c, double cx, double cy, double r, uint col, bool wrap)
    {
        int a0 = Cv.A(col);
        for (int j = (int)(cy - r - 2); j <= (int)(cy + r + 2); j++) for (int i = (int)(cx - r - 2); i <= (int)(cx + r + 2); i++)
            {
                double d = Math.Sqrt((i + 0.5 - cx) * (i + 0.5 - cx) + (j + 0.5 - cy) * (j + 0.5 - cy));
                double cov = Cl01(r + 0.5 - d);
                if (cov <= 0) continue;
                uint cc = Cv.WithA(col, (int)(a0 * cov));
                if (wrap) PutW(c, i, j, cc); else c.Put(i, j, cc);
            }
    }
    static void SoftEll(Cv c, double cx, double cy, double rx, double ry, uint col, double feather)
    {
        int a0 = Cv.A(col);
        for (int j = (int)(cy - ry - feather - 1); j <= (int)(cy + ry + feather + 1); j++) for (int i = (int)(cx - rx - feather - 1); i <= (int)(cx + rx + feather + 1); i++)
            {
                double dx = (i + 0.5 - cx) / rx, dy = (j + 0.5 - cy) / ry;
                double d = (Math.Sqrt(dx * dx + dy * dy) - 1) * Math.Min(rx, ry);
                double cov = Cl01(0.5 - d / Math.Max(0.5, feather));
                if (cov > 0) PutW(c, i, j, Cv.WithA(col, (int)(a0 * cov)));
            }
    }
    // relief dari peta tinggi: cahaya dari kiri atas
    static void Emboss(Cv c, double[] hgt, double k, int d)
    {
        int w = c.w, h = c.h; var o = (uint[])c.p.Clone();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double s = hgt[Wr(x + d, w) + Wr(y + d, h) * w] - hgt[Wr(x - d, w) + Wr(y - d, h) * w];
                if (Cv.A(o[x + y * w]) == 0) continue;
                o[x + y * w] = Cv.Mul(o[x + y * w], Math.Max(0.5, Math.Min(1.5, 1 + s * k)));
            }
        c.p = o;
    }

    // ------------------------------------------------------------- ASPAL
    // Dasar aspal sama di tepi semua varian (mulus antar sel), berbeda di tengah.
    static Cv Asphalt(int variant, out double[] hgt)
    {
        var c = new Cv(S, S); hgt = new double[S * S];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                double dE = Math.Min(Math.Min(x, S - 1 - x), Math.Min(y, S - 1 - y));
                double t = Sm((dE - 4) / 34.0);
                double big = Fb(x, y, S, 500, 64) * (1 - t) + Fb(x, y, S, 600 + variant * 13, 64) * t - 0.5;
                double mid = Fb(x, y, S, 700, 16) - 0.5;
                double fine = N.H(x, y, 800 + variant) - 0.5;
                double v = 49 + big * 18 + mid * 9 + fine * 9;
                double st = N.H(x, y, 900 + variant);
                double hv = mid * 0.6 + fine * 0.5;
                if (st > 0.972) { v += 18 + (st - 0.972) * 900; hv += 0.9; }       // kerikil terang
                else if (st < 0.025) { v -= 13; hv -= 0.7; }                       // pori gelap
                int iv = (int)v;
                c.p[x + y * S] = Cv.C(iv - 1, iv, iv + 4);
                hgt[x + y * S] = hv;
            }
        return c;
    }
    static void CrackHD(Cv c, double[] hgt, double x, double y, double ang, int len, double wdt, int depth)
    {
        for (int i = 0; i < len; i++)
        {
            ang += (Rn() - 0.5) * 0.45;
            x += Math.Cos(ang) * 1.3; y += Math.Sin(ang) * 1.3;
            double ww = wdt * (1 - i / (double)len * 0.7);
            SoftDisc(c, x, y, ww + 1.6, Cv.C(14, 14, 16, 22), true);
            SoftDisc(c, x + 1.0, y + 1.0, ww * 0.6, Cv.C(88, 88, 92, 55), true); // tepi yang kena cahaya
            SoftDisc(c, x, y, ww * 0.62, Cv.C(20, 20, 23, 215), true);
            for (int j = -2; j <= 2; j++) for (int k = -2; k <= 2; k++) hgt[Wr((int)x + j, S) + Wr((int)y + k, S) * S] -= 0.25;
            if (depth > 0 && Rn() < 0.014) CrackHD(c, hgt, x, y, ang + (Rn() < 0.5 ? 1 : -1) * (0.6 + Rn()), len / 3, wdt * 0.6, depth - 1);
        }
    }
    static void Rock(Cv c, double x, double y, double r, int tone)
    {
        SoftDisc(c, x + r * 0.5, y + r * 0.6, r * 1.05, Cv.C(8, 8, 10, 120), true);
        SoftDisc(c, x, y, r, Cv.C(tone, tone - 3, tone - 7), true);
        SoftDisc(c, x - r * 0.3, y - r * 0.3, r * 0.55, Cv.C(tone + 26, tone + 23, tone + 18, 150), true);
    }
    public static List<Cv> Road()
    {
        rng = new Random(77);
        var L = new List<Cv>();
        for (int v = 0; v < 10; v++)
        {
            double[] hg; var c = Asphalt(v, out hg);
            switch (v)
            {
                case 1: CrackHD(c, hg, Ri(0, S), Ri(0, S), Rn() * 6.28, 120, 1.6, 2); break;
                case 2: // lubang berisi genangan
                    SoftEll(c, 64, 68, 40, 29, Cv.C(30, 30, 33), 3);
                    SoftEll(c, 64, 66, 33, 22, Cv.C(16, 18, 22), 3);
                    for (int y = 40; y < 92; y++) for (int x = 28; x < 100; x++)
                        {
                            double dx = (x - 64) / 30.0, dy = (y - 66) / 19.0; double d = dx * dx + dy * dy;
                            if (d > 1) continue;
                            double k = 1 - d;
                            uint water = Cv.Mix(Cv.C(20, 26, 36), Cv.C(58, 70, 92), Cl01((66 - y) / 30.0 + 0.3) * 0.7);
                            c.Put(x, y, Cv.WithA(water, (int)(200 * Sm(k * 3))));
                        }
                    SoftEll(c, 54, 58, 13, 3, Cv.C(150, 170, 200, 90), 2); // pantulan cahaya
                    for (int k = 0; k < 18; k++) { double a = k * 0.35 + Rn() * 0.2; Rock(c, 64 + Math.Cos(a) * (41 + Rn() * 4), 68 + Math.Sin(a) * (30 + Rn() * 3), 1.5 + Rn() * 2.2, 66 + Ri(-8, 10)); }
                    break;
                case 3: // noda oli
                    SoftEll(c, 60, 64, 42, 28, Cv.C(10, 10, 14, 120), 10);
                    SoftEll(c, 52, 60, 20, 12, Cv.C(48, 26, 70, 45), 8);
                    SoftEll(c, 72, 68, 16, 8, Cv.C(20, 64, 70, 40), 8);
                    SoftEll(c, 58, 56, 10, 3, Cv.C(120, 120, 140, 40), 4);
                    break;
                case 4: // tutup manhole besi
                    SoftDisc(c, 66, 66, 42, Cv.C(6, 6, 8, 120), false);
                    SoftDisc(c, 64, 64, 41, Cv.C(26, 26, 28), false);
                    for (int y = 22; y < 107; y++) for (int x = 22; x < 107; x++)
                        {
                            double dx = x + 0.5 - 64, dy = y + 0.5 - 64, d = Math.Sqrt(dx * dx + dy * dy);
                            if (d > 38) continue;
                            double sh = 1 - (dx + dy) / 38 * 0.18;                       // kubah cahaya kiri atas
                            bool diamond = ((int)((x + y) / 7.0) + (int)((x - y + 200) / 7.0)) % 2 == 0;
                            int bse = d > 34 ? 82 : d > 30 ? 60 : diamond ? 74 : 62;
                            if (d > 13 && d < 16) bse = 54;
                            double rust = Fb(x, y, S, 1300, 16);
                            uint col = Cv.Mix(Cv.C(bse, bse - 2, bse - 4), Cv.C(96, 62, 38), Cl01((rust - 0.55) * 2.5));
                            c.Set(x, y, Cv.Mul(col, sh * (0.94 + N.H(x, y, 1301) * 0.1)));
                        }
                    SoftDisc(c, 52, 50, 3, Cv.C(14, 14, 16), false); SoftDisc(c, 76, 78, 3, Cv.C(14, 14, 16), false);
                    break;
                case 5: // saluran air dekat tepi
                    c.Rect(22, 86, 84, 34, Cv.C(14, 14, 16, 110));
                    c.Rect(24, 88, 80, 30, Cv.C(22, 22, 24));
                    c.Rect(24, 88, 80, 3, Cv.C(118, 116, 110)); c.Rect(24, 115, 80, 3, Cv.C(54, 52, 50));
                    for (int k = 28; k < 102; k += 7) { c.Rect(k, 91, 4, 24, Cv.C(70, 68, 64)); c.Rect(k, 91, 1, 24, Cv.C(108, 104, 98)); c.Rect(k + 3, 91, 1, 24, Cv.C(40, 38, 36)); }
                    break;
                case 6: // tambalan aspal baru
                    for (int y = 26; y < 92; y++) for (int x = 18; x < 98; x++)
                        {
                            double n = Fb(x, y, S, 1400, 16) - 0.5; int iv = 44 + (int)(n * 10 + (N.H(x, y, 1401) - 0.5) * 7);
                            c.Set(x, y, Cv.C(iv, iv + 1, iv + 4)); hg[x + y * S] = 0.25;
                        }
                    for (int x = 18; x < 98; x++) { c.Put(x, 26, Cv.C(20, 20, 22, 200)); c.Put(x, 91, Cv.C(70, 70, 72, 160)); }
                    for (int y = 26; y < 92; y++) { c.Put(18, y, Cv.C(20, 20, 22, 200)); c.Put(97, y, Cv.C(70, 70, 72, 160)); }
                    CrackHD(c, hg, 98, 36, 1.4, 30, 1.2, 0);
                    break;
                case 7: // puing & pecahan kaca
                    for (int k = 0; k < 16; k++) Rock(c, Ri(10, 118), Ri(10, 118), 1.6 + Rn() * 4.5, 92 + Ri(-14, 26));
                    for (int k = 0; k < 26; k++) { double x = Ri(6, 122), y = Ri(6, 122); SoftDisc(c, x, y, 0.9 + Rn(), Cv.C(170, 205, 220, 200), true); }
                    break;
                case 8:
                    CrackHD(c, hg, Ri(0, S), Ri(0, S), Rn() * 6.28, 70, 1.3, 1);
                    CrackHD(c, hg, Ri(0, S), Ri(0, S), Rn() * 6.28, 56, 1.1, 1);
                    break;
                case 9: // bekas ban selip
                    for (int x = 0; x < S; x++)
                    {
                        double y0 = 44 + Math.Sin(x * 0.03) * 12;
                        for (int t = 0; t < 2; t++)
                        {
                            double yc = y0 + t * 30;
                            for (int j = -7; j <= 7; j++)
                            {
                                double a = (1 - Math.Abs(j) / 7.5) * (0.55 + 0.45 * Fb(x, yc + j, S, 1500, 8));
                                PutW(c, x, (int)(yc + j), Cv.C(12, 12, 14, (int)(110 * a)));
                            }
                        }
                    }
                    break;
            }
            Emboss(c, hg, 0.10, 1);
            L.Add(c);
        }
        return L;
    }

    // ----------------------------------------------------------- TROTOAR
    // mask bit: 1=N 2=E 4=S 8=W (tetangga = jalan -> kerb di tepi itu)
    public static List<Cv> Sidewalk(int variant)
    {
        rng = new Random(300 + variant);
        var L = new List<Cv>();
        var baseC = new Cv(S, S); var hg0 = new double[S * S];
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
            {
                int gx = x % 64, gy = y % 64;
                double slab = (N.H(x / 64, y / 64, 400 + variant) - 0.5) * 10;
                double big = Fb(x, y, S, 410 + variant, 32) - 0.5, fine = N.H(x, y, 420 + variant) - 0.5;
                double v = 100 + slab + big * 14 + fine * 10;
                double hv = fine * 0.3 + big * 0.4;
                double st = N.H(x, y, 430 + variant);
                if (st > 0.985) v += 22; else if (st < 0.012) v -= 18;
                // nat antar lempeng: alur gelap, sisi kanan/bawah alur kena cahaya, AO di sekitar alur
                int dgx = Math.Min(gx, 63 - gx), dgy = Math.Min(gy, 63 - gy), dg = Math.Min(dgx, dgy);
                double f = 1;
                if (dg == 0) { f = 0.55; hv -= 1; }
                else if (dg == 1) f = (gx == 1 || gy == 1) ? 1.12 : 0.8;
                else if (dg < 5) f = 0.94 + dg * 0.015;
                int iv = (int)(v * f);
                baseC.p[x + y * S] = Cv.C(iv + 3, iv + 1, iv - 3);
                hg0[x + y * S] = hv;
            }
        // noda, retak, permen karet (sama untuk semua mask)
        if (variant == 1) { CrackHD(baseC, hg0, Ri(0, S), Ri(0, S), Rn() * 6.28, 60, 1.1, 1); CrackHD(baseC, hg0, Ri(0, S), Ri(0, S), Rn() * 6.28, 30, 0.9, 0); }
        if (variant == 2) { SoftEll(baseC, Ri(30, 98), Ri(30, 98), 22, 15, Cv.C(40, 30, 24, 70), 10); SoftEll(baseC, Ri(20, 108), Ri(20, 108), 9, 6, Cv.C(30, 36, 20, 60), 6); }
        for (int k = 0; k < 9; k++) SoftDisc(baseC, Ri(4, 124), Ri(4, 124), 1.2 + Rn() * 1.4, Cv.C(58, 56, 54, 200), true);
        Emboss(baseC, hg0, 0.08, 1);

        for (int m = 0; m < 16; m++)
        {
            var c = new Cv(S, S); Array.Copy(baseC.p, c.p, c.p.Length);
            // kerb: 0-2 bayangan selokan, 3-7 muka kerb (gelap), 8-15 atas kerb (terang), 16 nat
            for (int d = 0; d < 17; d++)
            {
                for (int i = 0; i < S; i++)
                {
                    for (int side = 0; side < 4; side++)
                    {
                        int bit = side == 0 ? 1 : side == 1 ? 2 : side == 2 ? 4 : 8;
                        if ((m & bit) == 0) continue;
                        int x, y;
                        if (side == 0) { x = i; y = d; } else if (side == 2) { x = i; y = S - 1 - d; }
                        else if (side == 3) { x = d; y = i; } else { x = S - 1 - d; y = i; }
                        double n = (N.H(x, y, 440) - 0.5) * 10 + (Fb(x, y, S, 450, 16) - 0.5) * 12;
                        bool lit = side == 0 || side == 3; // kerb di sisi utara/barat menghadap cahaya
                        uint col;
                        if (d < 3) col = Cv.C(20 + d * 6, 20 + d * 6, 22 + d * 6);
                        else if (d < 8) { int b = (int)((lit ? 96 : 66) + (d - 3) * 5 + n); col = Cv.C(b, b - 2, b - 5); }
                        else if (d < 16) { int b = (int)((lit ? 150 : 132) - (d - 8) * 2 + n); col = Cv.C(b + 2, b, b - 4); }
                        else col = Cv.C(48, 46, 44);
                        c.p[x + y * S] = col;
                    }
                }
            }
            L.Add(c);
        }
        return L;
    }

    // ------------------------------------------------------------- MARKA
    static void Paint(Cv c, double x, double y, double ww, double hh, uint col, int seed)
    {
        for (int j = (int)y - 1; j < (int)(y + hh) + 1; j++) for (int i = (int)x - 1; i < (int)(x + ww) + 1; i++)
            {
                double cx = Math.Min(Cl01(i + 1 - x), Cl01(x + ww - i)), cy = Math.Min(Cl01(j + 1 - y), Cl01(y + hh - j));
                double cov = cx * cy; if (cov <= 0) continue;
                double wear = Fb(i, j, S, seed, 32) + (Fb(i, j, S, seed + 9, 4) - 0.5) * 0.25 + (N.H(i, j, seed) - 0.5) * 0.06;
                double a = Sm((wear - 0.28) / 0.2);
                if (a <= 0) continue;
                double sh = 0.9 + N.H(i, j, seed + 3) * 0.14;
                PutW(c, i, j, Cv.WithA(Cv.Mul(col, sh), (int)(cov * a * (150 + 95 * Math.Min(1, wear)))));
            }
    }
    public static List<Cv> Marks()
    {
        uint W = Cv.C(214, 212, 200), Y = Cv.C(222, 176, 40);
        var L = new List<Cv>(); Cv c;
        c = new Cv(S, S); Paint(c, 16, 60, 96, 8, W, 1); L.Add(c);
        c = new Cv(S, S); Paint(c, 60, 16, 8, 96, W, 2); L.Add(c);
        c = new Cv(S, S); Paint(c, 0, 52, 128, 7, Y, 3); Paint(c, 0, 69, 128, 7, Y, 4); L.Add(c);
        c = new Cv(S, S); Paint(c, 52, 0, 7, 128, Y, 5); Paint(c, 69, 0, 7, 128, Y, 6); L.Add(c);
        c = new Cv(S, S); for (int k = 8; k < 128; k += 32) Paint(c, 4, k, 120, 16, W, 7 + k); L.Add(c);
        c = new Cv(S, S); for (int k = 8; k < 128; k += 32) Paint(c, k, 4, 16, 120, W, 17 + k); L.Add(c);
        c = new Cv(S, S); Paint(c, 0, 52, 128, 20, W, 30); L.Add(c);
        c = new Cv(S, S); Paint(c, 52, 0, 20, 128, W, 31); L.Add(c);
        c = new Cv(S, S); Paint(c, 56, 48, 16, 64, W, 32); for (int r = 0; r < 28; r++) { double hw = 3 + r * 0.95; Paint(c, 64 - hw, 20 + r, hw * 2, 1, W, 33); } L.Add(c);
        c = new Cv(S, S); Paint(c, 0, 0, 128, 7, W, 34); Paint(c, 60, 0, 8, 48, W, 35); L.Add(c);
        c = new Cv(S, S); Paint(c, 16, 60, 40, 8, W, 36); Paint(c, 76, 60, 24, 8, W, 37); L.Add(c);
        c = new Cv(S, S); Paint(c, 60, 12, 8, 36, W, 38); Paint(c, 60, 72, 8, 32, W, 39); L.Add(c);
        return L;
    }

    // -------------------------------------------------------------- ATAP
    public static List<Cv> Roof()
    {
        var L = new List<Cv>();
        for (int v = 0; v < 2; v++)
        {
            var baseC = new Cv(S, S); var hg = new double[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    double big = Fb(x, y, S, 1600 + v, 64) - 0.5, fine = N.H(x, y, 1610 + v) - 0.5, mid = Fb(x, y, S, 1620 + v, 8) - 0.5;
                    double b, hv;
                    uint col;
                    if (v == 0)
                    {   // kerikil atap
                        double st = N.H(x, y, 1630);
                        b = 50 + big * 14 + mid * 10 + fine * 14; hv = mid + fine * 0.6;
                        if (st > 0.93) { b += 20; hv += 0.8; } else if (st < 0.06) b -= 10;
                        col = Cv.C((int)b, (int)b - 2, (int)b + 2);
                    }
                    else
                    {   // membran bitumen dengan sambungan tiap 32 px
                        int sx = x % 32;
                        b = 60 + big * 12 + mid * 6 + fine * 6; hv = mid * 0.5;
                        if (sx == 0) { b -= 16; hv -= 1; } else if (sx < 3) { b += 8; hv += 0.5; }
                        col = Cv.C((int)b + 4, (int)b, (int)b - 6);
                    }
                    baseC.p[x + y * S] = col; hg[x + y * S] = hv;
                }
            SoftEll(baseC, 40 + v * 40, 70, 26, 16, Cv.C(20, 22, 26, 70), 12); // bekas genangan
            Emboss(baseC, hg, 0.09, 1);
            for (int m = 0; m < 16; m++)
            {
                var c = new Cv(S, S); Array.Copy(baseC.p, c.p, c.p.Length);
                // parapet: 0-3 tutup atas (terang), 4-9 sisi dalam, 10-21 bayangan di atap
                for (int d = 0; d < 22; d++)
                    for (int i = 0; i < S; i++)
                        for (int side = 0; side < 4; side++)
                        {
                            int bit = side == 0 ? 1 : side == 1 ? 2 : side == 2 ? 4 : 8;
                            if ((m & bit) != 0) continue;
                            int x, y;
                            if (side == 0) { x = i; y = d; } else if (side == 2) { x = i; y = S - 1 - d; }
                            else if (side == 3) { x = d; y = i; } else { x = S - 1 - d; y = i; }
                            bool lit = side == 2 || side == 1; // muka dalam parapet selatan/timur menghadap cahaya kiri-atas
                            double n = (N.H(x, y, 1700) - 0.5) * 10;
                            if (d < 4) { int b = (int)(122 - d * 4 + n); c.p[x + y * S] = Cv.C(b, b - 6, b - 10); }
                            else if (d < 10) { int b = (int)((lit ? 100 : 74) - (d - 4) * 3 + n); c.p[x + y * S] = Cv.C(b, b - 6, b - 8); }
                            else if (!lit) Mul(c, x, y, 0.55 + 0.45 * Sm((d - 10) / 12.0));
                            else Mul(c, x, y, 0.8 + 0.2 * Sm((d - 10) / 6.0));
                        }
                L.Add(c);
            }
        }
        return L;
    }
}
