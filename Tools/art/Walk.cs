// DEAD ZONE - siklus jalan dari satu pose (tampak samping) untuk zombie skin v3.
// Kaki dipisah otomatis (celah di antara kedua kaki), lalu tiap kaki diayun berlawanan arah
// (shear dari pinggul, kaki yang maju diangkat sedikit), badan naik-turun dan sedikit bergoyang.
// Hasil: N frame (default 12) satu langkah penuh, dipakai Enemy.cs saat zombie berjalan.
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CityArt.cs + CityHD.cs.
using System;
using System.Collections.Generic;

public static class Walk
{
    public static float[] Layer(Cv s, Func<int, int, bool> keep)
    {
        // premultiplied RGBA float
        var o = new float[s.w * s.h * 4];
        for (int y = 0; y < s.h; y++)
            for (int x = 0; x < s.w; x++)
            {
                if (!keep(x, y)) continue;
                uint c = s.p[x + y * s.w]; float a = Cv.A(c) / 255f; if (a <= 0) continue;
                int i = (x + y * s.w) * 4;
                o[i] = Cv.R(c) * a; o[i + 1] = Cv.G(c) * a; o[i + 2] = Cv.B(c) * a; o[i + 3] = a;
            }
        return o;
    }

    public static void Sample(float[] L, int w, int h, double x, double y, float[] acc)
    {
        acc[0] = acc[1] = acc[2] = acc[3] = 0;
        x -= 0.5; y -= 0.5;
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = x - x0, fy = y - y0;
        for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                int xx = x0 + i, yy = y0 + j;
                if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                double wt = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
                int k = (xx + yy * w) * 4;
                acc[0] += (float)(L[k] * wt); acc[1] += (float)(L[k + 1] * wt); acc[2] += (float)(L[k + 2] * wt); acc[3] += (float)(L[k + 3] * wt);
            }
    }

    // bobot "tangan": 0 di badan, 1 jauh di samping badan (tangan terjulur)
    static double Arm(double x, double cx, double H)
    {
        double t = (Math.Abs(x - cx) / H - 0.13) / 0.24; t = t < 0 ? 0 : t > 1 ? 1 : t;
        return t * t * (3 - 2 * t);
    }
    // sumbu badan: titik berat mendatar bagian dada-perut
    static double CenterX(Cv s, int yT, double H)
    {
        double sx = 0, n = 0;
        for (int y = yT + (int)(H * 0.25); y < yT + H * 0.55; y++) for (int x = 0; x < s.w; x++) if (Cv.A(s.Get(x, y)) > 60) { sx += x; n++; }
        return n > 0 ? sx / n : s.w / 2.0;
    }

    // ruang kosong di sekeliling frame supaya tangan/kaki yang terayun tidak terpotong (kaki tetap di dasar)
    public static Cv Pad(Cv s, int px)
    {
        var o = new Cv(s.w + 2 * px, s.h + 2 * px);
        for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) o.p[x + px + (y + 2 * px) * o.w] = s.p[x + y * s.w];
        return o;
    }

    // tekuk badan secara halus: telapak & tungkai bawah diam, makin ke atas makin bergerak
    static Cv Bend(Cv src, float[] L, int yT, int yB, double cx, double lean, double headLag, double drop, double armF, double armB, double reach)
    {
        int w = src.w, h = src.h; double H = yB - yT + 1; var o = new Cv(w, h); var acc = new float[4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double u = (yB - y) / H, f = Math.Max(0, (u - 0.12) / 0.88); if (f > 1.15) f = 1.15;
                double hd = Math.Max(0, (u - 0.72) / 0.28); hd = hd > 1 ? 1 : hd; hd = hd * hd * (3 - 2 * hd);
                double dx = H * (lean * Math.Pow(f, 1.5) + headLag * hd);
                double dy = H * drop * f;                                   // + = turun
                double bx = x - dx;
                double up = Math.Max(0, Math.Min(1, (u - 0.3) / 0.2)), ar = Arm(bx, cx, H) * up * (1 - hd * 0.8);
                dy += H * ar * (bx > cx ? armF : armB);
                if (bx > cx) dx += H * ar * reach;
                Sample(L, w, h, x - dx + 0.5, y - dy + 0.5, acc);
                if (acc[3] <= 0.004f) continue;
                o.p[x + y * w] = Cv.C((int)(acc[0] / acc[3]), (int)(acc[1] / acc[3]), (int)(acc[2] / acc[3]), (int)(Math.Min(1, acc[3]) * 255));
            }
        return o;
    }
    static void Bounds(Cv s, out int yT, out int yB)
    {
        yT = s.h; yB = 0;
        for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) if (Cv.A(s.p[x + y * s.w]) > 60) { if (y < yT) yT = y; yB = y; }
    }
    // diam: bernapas, badan membungkuk-tegak, kepala terkulai menyusul, tangan menggantung berayun (loop)
    public static List<Cv> Idle(Cv src, int n)
    {
        int yT, yB; Bounds(src, out yT, out yB); double cx = CenterX(src, yT, yB - yT + 1); var L = Layer(src, (x, y) => true);
        var r = new List<Cv>();
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n;
            r.Add(Bend(src, L, yT, yB, cx, 0.030 * Math.Sin(p), 0.030 * Math.Sin(p - 1.1), 0.016 * (1 - Math.Cos(p - 0.5)) * 0.5 + 0.004 * Math.Sin(2 * p),
                0.030 * Math.Sin(p - 1.5), 0.026 * Math.Sin(p - 2.3), 0.012 * Math.Sin(p - 1.5)));
        }
        return r;
    }
    // serang: frame 0-3 ancang-ancang (badan ditarik, tangan diangkat), 4-5 mencakar, 6-7 kembali
    public static List<Cv> Attack(Cv src)
    {
        int yT, yB; Bounds(src, out yT, out yB); double cx = CenterX(src, yT, yB - yT + 1); var L = Layer(src, (x, y) => true);
        double[][] k = {        // lean, kepala, turun, tangan depan, tangan belakang, jangkauan
            new[] { -0.020, -0.010, 0.000, -0.04, -0.03, 0.00 }, new[] { -0.055, -0.025, -0.004, -0.10, -0.07, -0.01 },
            new[] { -0.080, -0.035, -0.006, -0.15, -0.10, -0.02 }, new[] { -0.088, -0.030, -0.004, -0.16, -0.11, -0.02 },
            new[] { 0.090, 0.030, 0.020, 0.03, -0.02, 0.07 }, new[] { 0.125, 0.045, 0.040, 0.09, 0.04, 0.08 },
            new[] { 0.085, 0.030, 0.028, 0.07, 0.04, 0.04 }, new[] { 0.035, 0.010, 0.010, 0.03, 0.02, 0.01 } };
        var r = new List<Cv>(); foreach (var a in k) r.Add(Bend(src, L, yT, yB, cx, a[0], a[1], a[2], a[3], a[4], a[5]));
        return r;
    }

    public static double LastCut, CopyCut = 0.3;
    public static bool Calm;   // true: hanya kaki yang bergerak (badan digerakkan rangka di game)

    // stride: ayunan kaki relatif panjang kaki; bobAmt: naik-turun badan relatif tinggi badan
    public static List<Cv> Cycle(Cv src, int n, double stride, double bobAmt, double lift)
    {
        int w = src.w, h = src.h;
        Func<int, int, bool> solid = (x, y) => Cv.A(src.p[x + y * w]) > 60;
        int yT = h, yB = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (solid(x, y)) { if (y < yT) yT = y; yB = y; }
        var res = new List<Cv>();
        if (yB < 0) { for (int k = 0; k < n; k++) res.Add(src); return res; }
        int H = yB - yT + 1;

        // celah antar kaki: mulai dari telapak, naik baris demi baris mengikuti celah yang
        // paling dekat dengan baris sebelumnya (supaya tidak lompat ke celah tangan-paha)
        var gap = new double[h]; for (int y = 0; y < h; y++) gap[y] = -1;
        int minGap = Math.Max(2, w / 90), maxShift = Math.Max(3, w / 30);
        double prev = -1; int crotch = -1, miss = 0, startY = -1;
        for (int y = yB; y > yT + H * 0.35; y--)
        {
            var cands = new List<double[]>(); // [center, width]
            int first = -1, last = -1;
            for (int x = 0; x < w; x++) if (solid(x, y)) { if (first < 0) first = x; last = x; }
            if (first >= 0)
            {
                int run = 0;
                for (int x = first; x <= last; x++)
                {
                    if (!solid(x, y)) { run++; continue; }
                    if (run >= minGap) cands.Add(new double[] { x - run * 0.5, run });
                    run = 0;
                }
            }
            double pick = -1;
            if (prev < 0) { double bw = 0; foreach (var c in cands) if (c[1] > bw) { bw = c[1]; pick = c[0]; } }
            else { double bd = maxShift; foreach (var c in cands) { double d = Math.Abs(c[0] - prev); if (d <= bd) { bd = d; pick = c[0]; } } }
            if (pick >= 0) { gap[y] = pick; prev = pick; if (startY < 0) startY = y; crotch = y; miss = 0; }
            else if (startY >= 0 && ++miss > Math.Max(3, H / 40)) break;
        }
        for (int y = 0; y < crotch && crotch >= 0; y++) gap[y] = -1;
        double splitTop;
        if (crotch < 0 || startY - crotch < H * 0.08)
        {
            // kaki rapat: pisah di tengah massa bagian bawah
            crotch = yT + (int)(H * 0.66);
            double sx = 0, cnt = 0;
            for (int y = crotch; y <= yB; y++) for (int x = 0; x < w; x++) if (solid(x, y)) { sx += x; cnt++; }
            splitTop = cnt > 0 ? sx / cnt : w / 2.0;
            for (int y = crotch; y <= yB; y++) gap[y] = splitTop;
        }
        else
        {
            splitTop = gap[crotch];
            double last = splitTop;
            for (int y = crotch; y <= yB; y++) { if (gap[y] >= 0) last = gap[y]; else gap[y] = last; }
        }
        int hip = Math.Max(yT + 1, crotch - (int)(H * 0.05));
        for (int y = hip; y < crotch; y++) gap[y] = splitTop;
        double legLen = Math.Max(1, yB - hip);

        // seberapa banyak garis pemisah memotong bagian kaki yang padat (kaki rapat / bertumpuk)
        int cut = 0; for (int y = hip; y <= yB; y++) if (gap[y] >= 0 && solid(Math.Min(w - 1, (int)gap[y]), y)) cut++;
        LastCut = cut / legLen;
        // kaki rapat: jangan dipotong; kedua kaki memakai siluet utuh, yang belakang digelapkan
        bool copy = LastCut > CopyCut;
        if (copy) { stride *= 0.62; lift *= 0.8; }
        int ov = Math.Max(2, H / 50);   // tumpang tindih badan-kaki agar tidak ada garis retak
        var upper = Layer(src, (x, y) => y < hip + ov);
        var legL = Layer(src, (x, y) => y >= hip && (copy || x < gap[y]));
        var legR = Layer(src, (x, y) => y >= hip && (copy || x >= gap[y]));
        if (copy) for (int i = 0; i < legL.Length; i++) if (i % 4 != 3) legL[i] *= 0.66f;
        var acc = new float[4];

        double cx = CenterX(src, yT, H);
        for (int k = 0; k < n; k++)
        {
            double p = 2 * Math.PI * k / n;
            double bob = -bobAmt * H * (Math.Cos(2 * p) + 1) * 0.5;   // badan tertinggi saat kaki sejajar
            double sway = 0.012 * H * Math.Sin(p);
            var o = new Cv(w, h);
            var outF = new float[w * h * 4];
            for (int pass = 0; pass < 3; pass++)
            {
                float[] L = pass == 0 ? legL : pass == 1 ? legR : upper;
                double s = pass == 0 ? stride * Math.Sin(p) : -stride * Math.Sin(p);
                double fwdVel = pass == 0 ? Math.Cos(p) : -Math.Cos(p);
                double lf = pass < 2 ? Math.Max(0, fwdVel) * lift * legLen : 0;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        double sx, sy;
                        if (pass == 2)
                        {
                            sy = y - bob;
                            double up = Math.Max(0, (hip - sy) / Math.Max(1.0, hip - yT));
                            // badan mengangguk ke depan tiap langkah, kedua tangan terayun bergantian
                            sx = x - sway * up - 0.016 * H * up * up * Math.Cos(2 * p + 0.6);
                            if (Calm) sx = x; else sy -= Arm(x, cx, H) * 0.045 * H * Math.Sin(p + (x > cx ? 0.5 : Math.PI + 0.5)) * Math.Min(1, up * 3);
                        }
                        else
                        {
                            // y' = y + bob*(1-t) - lf*t^1.5 ; cari y sumber (iterasi titik tetap)
                            sy = y;
                            for (int it = 0; it < 4; it++)
                            {
                                double t = Math.Max(0, Math.Min(1.2, (sy - hip) / legLen));
                                sy = y - bob * (1 - Math.Min(1, t)) + lf * Math.Pow(t, 1.5);
                            }
                            double tt = Math.Max(0, (sy - hip) / legLen);
                            // lutut: betis kaki yang melangkah tertekuk ke belakang
                            double knee = Math.Max(0, tt - 0.42) / 0.58;
                            sx = x - s * tt * legLen + Math.Max(0, fwdVel) * lift * 1.5 * legLen * knee;
                        }
                        Sample(L, w, h, sx + 0.5, sy + 0.5, acc);
                        if (acc[3] <= 0.001f) continue;
                        int i = (x + y * w) * 4;
                        float ia = 1 - acc[3];
                        outF[i] = acc[0] + outF[i] * ia; outF[i + 1] = acc[1] + outF[i + 1] * ia;
                        outF[i + 2] = acc[2] + outF[i + 2] * ia; outF[i + 3] = acc[3] + outF[i + 3] * ia;
                    }
            }
            for (int i = 0; i < w * h; i++)
            {
                float a = outF[i * 4 + 3]; if (a <= 0.004f) continue;
                o.p[i] = Cv.C((int)(outF[i * 4] / a), (int)(outF[i * 4 + 1] / a), (int)(outF[i * 4 + 2] / a), (int)(Math.Min(1, a) * 255));
            }
            res.Add(o);
        }
        return res;
    }

    // potong gutter frame HD (G px tiap sisi)
    public static Cv Inner(Cv s, int g)
    {
        var o = new Cv(s.h - 2 * g, s.h - 2 * g);
        for (int y = 0; y < o.h; y++) for (int x = 0; x < o.w; x++) o.p[x + y * o.w] = s.p[(x + g) + (y + g) * s.w];
        return o;
    }

    // perkecil 2x (rata-rata premultiplied) - cukup tajam untuk ukuran zombie di layar, hemat memori
    public static Cv Half(Cv s)
    {
        var o = new Cv(s.w / 2, s.h / 2);
        for (int y = 0; y < o.h; y++)
            for (int x = 0; x < o.w; x++)
            {
                double r = 0, g = 0, b = 0, a = 0;
                for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++)
                    {
                        uint c = s.p[(x * 2 + i) + (y * 2 + j) * s.w]; double ca = Cv.A(c) / 255.0;
                        r += Cv.R(c) * ca; g += Cv.G(c) * ca; b += Cv.B(c) * ca; a += ca;
                    }
                if (a <= 0.01) continue;
                o.p[x + y * o.w] = Cv.C((int)(r / a), (int)(g / a), (int)(b / a), (int)(a / 4 * 255));
            }
        return o;
    }
    public static List<Cv> HalfAll(List<Cv> l) { var o = new List<Cv>(); foreach (var c in l) o.Add(Half(c)); return o; }
}
