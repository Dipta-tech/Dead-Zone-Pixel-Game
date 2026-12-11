// DEAD ZONE - rangka tentara (hero + 4 survivor). Figur sumber (KB Games, pose tangan bebas) dipotong
// menjadi bagian terpisah: badan tanpa tangan, kepala, siklus kaki, lengan atas, lengan bawah, dan tangan.
// Di game, SoldierRig.cs merakitnya lagi: tangan memegang senjata (IK), badan & kepala ikut membidik.
// Semua koordinat = piksel figur sumber (kiri atas = 0,0). Keluaran 2x figur, halus & anti-alias.
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CityArt.cs + CityHD.cs + Walk.cs.
using System;
using System.Collections.Generic;

public class SoldierDef
{
    public string name;
    public int ox, oy, w, h;                      // kotak figur di lembar sumber
    public double[] head, armN, armF, cut;        // poligon: kepala, lengan dekat/jauh, potongan lain (senapan lama)
    public double neckY, fillX;                   // isi leher di bawah kepala; isi badan di balik lengan dekat (x >= fillX)
    public int torsoBottom, legsTop;
    public double[] upper, fore;                  // sendi: ax, ay, bx, by, jari-jari lebar
    public Func<uint, int, int, uint> tint;       // ganti warna seragam
    public bool deRifle;
}

public static class Soldier
{
    public const int PadX = 24, PadTop = 12, PadBot = 4;
    static readonly uint Ink = Cv.C(18, 15, 26);

    static bool In(double[] p, double x, double y)
    {
        bool c = false; int n = p.Length / 2;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            double xi = p[i * 2], yi = p[i * 2 + 1], xj = p[j * 2], yj = p[j * 2 + 1];
            if ((yi > y) != (yj > y) && x < (xj - xi) * (y - yi) / (yj - yi) + xi) c = !c;
        }
        return c;
    }

    // figur dari lembar asli; bayangan abu-abu di lantai dibuang dengan flood-fill dari luar (sepatu tetap utuh)
    public static Cv Figure(Cv sheet, SoldierDef d, Cv clean)
    {
        var f = new Cv(d.w, d.h);
        for (int y = 0; y < d.h; y++) for (int x = 0; x < d.w; x++) f.p[x + y * d.w] = sheet.Get(x + d.ox, y + d.oy);
        // bagian atas: pakai hasil ekstraksi (figur tetangga sudah dibuang)
        int keepY = (int)(d.h * 0.78);
        for (int y = 0; y < keepY; y++) for (int x = 0; x < d.w; x++) f.p[x + y * d.w] = clean.Get(x, y);
        var bg = new bool[d.w * d.h]; var st = new Stack<int>();
        Func<int, bool> air = i =>
        {
            uint c = f.p[i]; int a = Cv.A(c); if (a < 150) return true;
            int r = Cv.R(c), g = Cv.G(c), b = Cv.B(c); int mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b));
            return i / d.w >= keepY && mx > 112 && mx - mn < 46 && b >= r - 4;
        };
        for (int x = 0; x < d.w; x++) { st.Push(x); st.Push(x + (d.h - 1) * d.w); }
        for (int y = 0; y < d.h; y++) { st.Push(y * d.w); st.Push(d.w - 1 + y * d.w); }
        while (st.Count > 0)
        {
            int i = st.Pop(); if (bg[i] || !air(i)) continue; bg[i] = true;
            int x = i % d.w, y = i / d.w;
            if (x > 0) st.Push(i - 1); if (x < d.w - 1) st.Push(i + 1); if (y > 0) st.Push(i - d.w); if (y < d.h - 1) st.Push(i + d.w);
        }
        for (int i = 0; i < f.p.Length; i++)
        {
            if (bg[i] || Cv.A(f.p[i]) < 100) { f.p[i] = 0; continue; }
            f.p[i] = Cv.WithA(f.p[i], 255);
        }
        Islands(f, 40);
        if (d.tint != null) for (int y = 0; y < d.h; y++) for (int x = 0; x < d.w; x++) if (Cv.A(f.p[x + y * d.w]) > 0) f.p[x + y * d.w] = d.tint(f.p[x + y * d.w], x, y);
        return f;
    }
    // figur tampak belakang: hanya badan & kepala yang dipakai, jadi cukup dipotong dari lembar lalu dibersihkan
    public static Cv BackFigure(Cv sheet, SoldierDef d)
    {
        var f = new Cv(d.w, d.h);
        for (int y = 0; y < d.h; y++) for (int x = 0; x < d.w; x++) { uint c = sheet.Get(x + d.ox, y + d.oy); f.p[x + y * d.w] = y > d.torsoBottom + 6 || Cv.A(c) < 130 ? 0 : Cv.WithA(c, 255); }
        Islands(f, 60);
        if (d.tint != null) for (int y = 0; y < d.h; y++) for (int x = 0; x < d.w; x++) if (Cv.A(f.p[x + y * d.w]) > 0) f.p[x + y * d.w] = d.tint(f.p[x + y * d.w], x, y);
        return f;
    }
    // poligon dalam koordinat lembar -> koordinat figur
    static double[] Rel(int ox, int oy, params double[] p) { for (int i = 0; i < p.Length; i += 2) { p[i] -= ox; p[i + 1] -= oy; } return p; }
    // ukuran kanvas & letak pinggang sama dengan figur depannya, jadi sendi (SoldierLook) tetap berlaku.
    // Pangkal bahu dibiarkan menempel di badan; lengan bawahnya dibuang (diganti ruas lengan rangka).
    public static SoldierDef BackDef(string n)
    {
        var a = Def(n); int ox, oy;
        if (n == "hero")
        {
            ox = 356; oy = 242;
            return new SoldierDef { name = n, ox = ox, oy = oy, w = a.w, h = a.h, neckY = 24, torsoBottom = 110, legsTop = 100,
                head = Rel(ox, oy, 394, 238, 436, 238, 436, 270, 431, 276, 415, 276, 411, 271, 404, 270, 399, 265, 395, 260),
                armN = Rel(ox, oy, 350, 326, 369, 326, 371, 334, 379, 336, 383, 345, 381, 358, 374, 380, 350, 380),
                armF = Rel(ox, oy, 426, 322, 434, 318, 444, 309, 462, 300, 462, 400, 436, 400, 432, 350) };
        }
        if (n == "surv_1" || n == "surv_3")
        {
            ox = 340; oy = 14;
            return new SoldierDef { name = n, ox = ox, oy = oy, w = a.w, h = a.h, neckY = 26, torsoBottom = 116, legsTop = 104, tint = a.tint,
                head = Rel(ox, oy, 374, 8, 426, 8, 426, 32, 419, 44, 412, 51, 405, 48, 398, 46, 389, 45, 381, 39, 375, 33),
                armN = Rel(ox, oy, 300, 0, 301, 0, 301, 1),
                armF = Rel(ox, oy, 400, 100, 412, 99, 424, 92, 440, 84, 470, 140, 408, 142) };
        }
        ox = 130; oy = 245;
        return new SoldierDef { name = n, ox = ox, oy = oy, w = a.w, h = a.h, neckY = 32, torsoBottom = 118, legsTop = 108, tint = a.tint, cut = Rel(ox, oy, 200, 230, 245, 230, 245, 284, 208, 284, 208, 264, 200, 258),
            head = Rel(ox, oy, 168, 256, 199, 256, 203, 270, 207, 274, 207, 281, 198, 283, 190, 286, 180, 285, 174, 279, 168, 276),
            armN = Rel(ox, oy, 100, 302, 134, 302, 141, 309, 147, 312, 146, 330, 143, 346, 141, 378, 100, 400),
            armF = Rel(ox, oy, 206, 326, 214, 322, 222, 314, 240, 310, 240, 390, 216, 390, 211, 345) };
    }
    // buang serpihan piksel lepas
    static void Islands(Cv f, int min)
    {
        var seen = new bool[f.p.Length];
        for (int s = 0; s < f.p.Length; s++)
        {
            if (seen[s] || Cv.A(f.p[s]) == 0) continue;
            var l = new List<int>(); var st = new Stack<int>(); st.Push(s); seen[s] = true;
            while (st.Count > 0)
            {
                int i = st.Pop(); l.Add(i); int x = i % f.w, y = i / f.w;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    { int xx = x + dx, yy = y + dy; if (!f.In(xx, yy)) continue; int j = xx + yy * f.w; if (seen[j] || Cv.A(f.p[j]) == 0) continue; seen[j] = true; st.Push(j); }
            }
            if (l.Count < min) foreach (int i in l) f.p[i] = 0;
        }
    }
    static Cv Copy(Cv s) { var o = new Cv(s.w, s.h); Array.Copy(s.p, o.p, s.p.Length); return o; }
    static Cv Place(Cv s, int w, int h, int ox, int oy) { var o = new Cv(w, h); for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++) o.Set(x + ox, y + oy, s.p[x + y * s.w]); return o; }
    // garis tinta di tepi yang baru dipotong (piksel yang dulu bertetangga dengan bagian yang dibuang)
    static void InkCut(Cv part, Cv orig, int yMax)
    {
        var q = (uint[])part.p.Clone();
        for (int y = 0; y < Math.Min(part.h, yMax); y++) for (int x = 0; x < part.w; x++)
            {
                if (Cv.A(part.p[x + y * part.w]) == 0) continue;
                bool e = false;
                for (int k = 0; k < 4; k++)
                {
                    int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (Cv.A(part.Get(xx, yy)) == 0 && Cv.A(orig.Get(xx, yy)) > 0) e = true;
                }
                if (e) q[x + y * part.w] = Ink;
            }
        part.p = q;
    }

    // badan + kaki tanpa lengan, tanpa kepala
    static Cv Armless(Cv f, SoldierDef d)
    {
        var o = Copy(f);
        for (int y = 0; y < f.h; y++) for (int x = 0; x < f.w; x++)
            {
                int i = x + y * f.w; double px = x + 0.5, py = y + 0.5;
                if (d.cut != null && In(d.cut, px, py)) { o.p[i] = 0; continue; }
                if (d.deRifle && y > d.h * 0.46 && y < d.h * 0.76 && x > d.w * 0.5)
                {
                    uint c = o.p[i]; int r = Cv.R(c), g = Cv.G(c), b = Cv.B(c);
                    if (Cv.A(c) > 0 && b > r + 4 && b > g + 2 && b > 44) { double l = (r + g + b) / 3.0; double n = 0.75 + N.V(x, y, 5, 4096, 77) * 0.6; o.p[i] = Cv.C((int)(l * 0.62 * n), (int)(l * 0.66 * n), (int)(l * 0.50 * n)); }
                }
                bool n1 = In(d.armN, px, py), n2 = In(d.armF, px, py);
                if (n1 && d.fillX > 0 && px >= d.fillX && Cv.A(f.p[i]) > 0 && y < d.torsoBottom)
                {
                    double v = 0.8 + 0.5 * N.V(x, y, 4, 4096, 31); if (y % 14 == 3) v *= 0.55;   // ransel gelap di balik lengan
                    o.p[i] = Cv.C((int)(38 * v), (int)(40 * v), (int)(50 * v)); continue;
                }
                if (n1 || n2) { o.p[i] = 0; continue; }
                if (In(d.head, px, py)) o.p[i] = y > d.neckY && Cv.A(f.p[i]) > 0 ? Cv.C(44, 24, 30) : 0;
            }
        Islands(o, 30);
        InkCut(o, f, f.h);
        return o;
    }

    static Cv Canvas(Cv s) { return Place(s, s.w + 2 * PadX, s.h + PadTop + PadBot, PadX, PadTop); }
    static Cv Up2(Cv s, int seed, bool foot) { return Walk.Half(HD.UpSharp(s, 0.75, 0.6, seed, true, foot)); }

    public static Cv Torso(Cv f, SoldierDef d, int seed)
    {
        var a = Armless(f, d);
        for (int y = d.torsoBottom; y < a.h; y++) for (int x = 0; x < a.w; x++) a.p[x + y * a.w] = 0;
        var o = Up2(Canvas(a), seed, false);
        // tepi bawah rompi memudar ke celana supaya sambungan pinggang tidak terlihat
        int yb = (d.torsoBottom + PadTop) * 2;
        for (int y = yb - 12; y < o.h; y++) for (int x = 0; x < o.w; x++) { uint c = o.p[x + y * o.w]; double k = (yb - 1 - y) / 11.0; o.p[x + y * o.w] = Cv.WithA(c, (int)(Cv.A(c) * (k < 0 ? 0 : k > 1 ? 1 : k))); }
        return o;
    }
    public static Cv Head(Cv f, SoldierDef d, int seed)
    {
        var a = Copy(f);
        for (int y = 0; y < a.h; y++) for (int x = 0; x < a.w; x++) if (!In(d.head, x + 0.5, y + 0.5)) a.p[x + y * a.w] = 0;
        Islands(a, 30);
        return Up2(Canvas(a), seed, false);
    }
    // frame 0 = berdiri, 1..n = siklus langkah; kanvas persegi, kaki di dasar
    public static List<Cv> Legs(Cv f, SoldierDef d, int n, int seed)
    {
        var a = Canvas(Armless(f, d));
        int top = d.legsTop + PadTop;
        var fr = new List<Cv>(); fr.Add(a);
        Walk.Calm = true;
        // dihitung di 4x supaya gerak kaki halus
        var hi = HD.UpSharp(a, 0.75, 0.6, seed, true, true);
        var cyc = Walk.Cycle(hi, n, 0.30, 0, 0.17);
        Walk.Calm = false; cyc.Insert(0, hi);
        int side = (a.h - top) * 2; if (side < a.w * 2) side = a.w * 2; side = (side + 3) / 4 * 4;
        var res = new List<Cv>();
        foreach (var c in cyc)
        {
            var hf = Walk.Half(c); var o = new Cv(side, side); int ox = (side - hf.w) / 2, oy = side - hf.h;
            for (int y = top * 2; y < hf.h; y++) for (int x = 0; x < hf.w; x++) if (x + ox >= 0 && x + ox < side && y + oy >= 0) o.Set(x + ox, y + oy, hf.p[x + y * hf.w]);
            res.Add(o);
        }
        return res;
    }
    // ruas lengan: kapsul di sekitar sendi A->B, diputar sehingga A->B mengarah ke +x. Pivot = A.
    public const int LimbPad = 16;
    public static Cv Limb(Cv f, SoldierDef d, double[] j, int seed)
    {
        double ax = j[0], ay = j[1], bx = j[2], by = j[3], rad = j[4], len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        var a = Copy(f);
        for (int y = 0; y < a.h; y++) for (int x = 0; x < a.w; x++)
            {
                double px = x + 0.5, py = y + 0.5, t = ((px - ax) * (bx - ax) + (py - ay) * (by - ay)) / (len * len); t = t < 0 ? 0 : t > 1 ? 1 : t;
                double dx = px - ax - t * (bx - ax), dy = py - ay - t * (by - ay);
                if (Math.Sqrt(dx * dx + dy * dy) > rad || !In(d.armN, px, py)) a.p[x + y * a.w] = 0;
            }
        Islands(a, 30); InkCut(a, f, a.h);
        var hi = HD.UpSharp(Canvas(a), 0.75, 0.6, seed, true, false);
        double ux = (bx - ax) / len, uy = (by - ay) / len; const int K = 4;
        int w = (int)Math.Ceiling((len + 2 * LimbPad) / 2) * 2 * K, h = 2 * LimbPad * K;
        var o = new Cv(w, h); var L = Walk.Layer(hi, (x, y) => true); var acc = new float[4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double s = x + 0.5 - LimbPad * K, v = y + 0.5 - LimbPad * K;   // lokal: s sepanjang ruas, v tegak lurus
                // sisi atas gambar (v<0) = sisi depan lengan yang menggantung (kanan figur)
                double sx = (ax + PadX) * K + s * ux - v * uy, sy = (ay + PadTop) * K + s * uy + v * ux;
                Walk.Sample(L, hi.w, hi.h, sx, sy, acc); if (acc[3] <= 0.01f) continue;
                o.p[x + y * w] = Cv.C((int)(acc[0] / acc[3]), (int)(acc[1] / acc[3]), (int)(acc[2] / acc[3]), (int)(Math.Min(1, acc[3]) * 255));
            }
        return Walk.Half(o);
    }

    // tangan digambar piksel demi piksel lalu dihaluskan seperti bagian lain. g/G/k = sarung tangan tanpa jari
    static readonly string[] Trigger = {
        "....ooooo.......", "...oGggGooooo...", "..oGggggllhhloo.", "..oGgggolmmmmlho", ".okgggGolmdddooo", ".okgggGoolllmo..",
        ".okkggGgolmmdo..", ".okkggggollmo...", "..okkgggolmdo...", "..okkkggollmo...", "...okkkgolmdo...", "....ooooooo....." };
    static readonly string[] Support = {
        "...ooo.ooo.ooo.ooo..", "..ohhlohhlohhlohhlo.", "..ohlmohlmohlmohlmo.", "..ollmollmollmollmo.", ".oglmdolmdolmdolmdo.", ".ogGGgGGgGGgGGggko..",
        ".ogggggggggggggkko..", "..oggggggggggkkko...", "...okggggggkkkoo....", "....ooooooooooo....." };
    public static Cv Hand(bool trigger, uint glove, double skin, int seed)
    {
        var m = trigger ? Trigger : Support; int w = 24, h = 16; var c = new Cv(w, h);
        int ox = (w - m[0].Length) / 2, oy = (h - m.Length) / 2;
        for (int y = 0; y < m.Length; y++) for (int x = 0; x < m[y].Length; x++)
            {
                uint q;
                switch (m[y][x])
                {
                    case 'o': q = Ink; break;
                    case 'h': q = Cv.Mul(Cv.C(252, 184, 128), skin); break;
                    case 'l': q = Cv.Mul(Cv.C(232, 142, 92), skin); break;
                    case 'm': q = Cv.Mul(Cv.C(190, 98, 66), skin); break;
                    case 'd': q = Cv.Mul(Cv.C(132, 62, 50), skin); break;
                    case 'G': q = Cv.Mul(glove, 1.5); break;
                    case 'g': q = glove; break;
                    case 'k': q = Cv.Mul(glove, 0.62); break;
                    default: continue;
                }
                c.Set(x + ox, y + oy, q);
            }
        return Up2(c, seed, false);
    }

    // -------------------------------------------------------------- definisi figur
    static uint Hue(uint c, double r, double g, double b) { double l = (Cv.R(c) * 0.35 + Cv.G(c) * 0.5 + Cv.B(c) * 0.15); return Cv.C((int)(l * r), (int)(l * g), (int)(l * b), Cv.A(c)); }
    static bool Skin(uint c) { int r = Cv.R(c), g = Cv.G(c), b = Cv.B(c); return r > 95 && r > g * 1.45 && r > b * 1.4; }

    public static SoldierDef Def(string n)
    {
        if (n == "hero") return new SoldierDef {
            name = n, ox = 20, oy = 34, w = 103, h = 201, neckY = 30, torsoBottom = 106, legsTop = 96,
            head = new double[] { 28, -2, 72, -2, 72, 34, 65, 37, 59, 40, 53, 46, 46, 43, 42, 37, 38, 29, 35, 22, 28, 18 },
            armN = new double[] { 11, 43, 20, 41, 27, 46, 27, 69, 22, 72, 22, 96, 26, 112, 26, 121, 18, 124, 10, 122, 7, 100, -2, 90, -2, 72, 8, 58 },
            armF = new double[] { 71, 45, 80, 47, 84, 70, 92, 98, 93, 120, 106, 172, 98, 174, 79, 130, 79, 112, 76, 100, 72, 92, 71, 70 },
            upper = new double[] { 17, 52, 11, 78, 13 }, fore = new double[] { 11, 78, 16, 102, 12 } };
        if (n == "surv_1" || n == "surv_3")
        {
            var d = new SoldierDef {
                name = n, ox = 203, oy = 267, w = 115, h = 212, neckY = 30, fillX = 21, torsoBottom = 114, legsTop = 103,
                head = new double[] { 46, -2, 94, -2, 94, 18, 84, 28, 83, 42, 75, 48, 66, 47, 58, 41, 54, 33, 51, 22, 46, 16 },
                armN = new double[] { 20, 42, 35, 40, 37, 54, 33, 67, 28, 77, 22, 82, 22, 108, 22, 136, 1, 136, -2, 100, 2, 72, 7, 57, 13, 47 },
                armF = new double[] { 88, 44, 93, 47, 101, 72, 106, 84, 113, 108, 118, 122, 112, 136, 95, 127, 97, 109, 89, 107, 87, 101, 88, 80, 86, 60 },
                upper = new double[] { 26, 53, 13, 82, 15 }, fore = new double[] { 13, 82, 12, 108, 12 } };
            if (n == "surv_3") d.tint = (c, x, y) =>
            {
                if (Skin(c)) return c;
                int r = Cv.R(c), g = Cv.G(c), b = Cv.B(c);
                if (y < 46 && x > 48 && y < 44 - Math.Max(0, x - 80) && r > g && b < r) return Hue(c, 0.62, 0.55, 0.55); // rambut hitam
                if (r >= g && g > b + 12 && y < 175) return Hue(c, 0.60, 0.66, 0.74);   // jaket abu kebiruan
                if (g > r + 4) return Hue(c, 1.0, 0.92, 0.74);                           // celana & rompi cokelat pasir
                return c;
            };
            return d;
        }
        {
            var d = new SoldierDef {
                name = n, ox = 204, oy = 21, w = 104, h = 236, neckY = 34, torsoBottom = 122, legsTop = 108, deRifle = true,
                head = new double[] { 26, -2, 68, -2, 68, 19, 62, 24, 60, 36, 54, 43, 48, 47, 41, 45, 35, 37, 31, 25, 26, 20 },
                armN = new double[] { 9, 38, 20, 45, 22, 70, 20, 97, 18, 110, 22, 121, 22, 145, 6, 145, 2, 118, 3, 100, -2, 86, -2, 58, 7, 51 },
                armF = new double[] { 77, 38, 89, 45, 92, 60, 100, 76, 100, 95, 105, 115, 106, 138, 94, 142, 87, 130, 89, 110, 81, 102, 79, 90, 77, 70 },
                cut = new double[] { 80, 124, 92, 128, 106, 178, 96, 178, 82, 164, 81, 150 },
                upper = new double[] { 13, 56, 9, 84, 13 }, fore = new double[] { 9, 84, 10, 110, 11 } };
            if (n == "surv_2") d.tint = (c, x, y) =>
            {
                if (Skin(c)) return c;
                int r = Cv.R(c), g = Cv.G(c), b = Cv.B(c);
                if (g >= r - 2 && g > b + 6) return Hue(c, 1.02, 1.0, 0.9);  // loreng gurun abu
                return c;
            };
            return d;
        }
    }
}
