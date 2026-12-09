// DEAD ZONE - props yang digambar langsung dalam resolusi tinggi (bukan upscale):
// drum minyak merah (berdiri, tampak 3/4, shading silinder + kilap cat + karat) dan granat frag.
// Tiap piksel di-supersample 4x4 sehingga tepinya halus. C# 5 (Windows PowerShell Add-Type).
using System;
using System.Collections.Generic;

public static class PropsHD
{
    static double Cl01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double a, double b, double x) { double t = Cl01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
    static double Hash(double x, double y, int s) { return N.H((int)Math.Floor(x), (int)Math.Floor(y), s); }
    static double Noise(double x, double y, int s)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double fx = x - xi, fy = y - yi;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        double a = N.H(xi, yi, s), b = N.H(xi + 1, yi, s), c = N.H(xi, yi + 1, s), d = N.H(xi + 1, yi + 1, s);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    static double Fbm(double x, double y, int s) { return Noise(x, y, s) * 0.55 + Noise(x * 2.1, y * 2.1, s + 1) * 0.3 + Noise(x * 4.3, y * 4.3, s + 2) * 0.15; }
    static void Mix(ref double r, ref double g, ref double b, double r2, double g2, double b2, double t)
    { t = Cl01(t); r += (r2 - r) * t; g += (g2 - g) * t; b += (b2 - b) * t; }

    delegate bool Shader(double x, double y, out double r, out double g, out double b, out double a);

    static Cv Render(int w, int h, Shader f)
    {
        var o = new Cv(w, h);
        const int SS = 4;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                double ar = 0, ag = 0, ab = 0, aa = 0;
                for (int sy = 0; sy < SS; sy++)
                    for (int sx = 0; sx < SS; sx++)
                    {
                        double r, g, b, a;
                        if (!f(x + (sx + 0.5) / SS, y + (sy + 0.5) / SS, out r, out g, out b, out a)) continue;
                        ar += r * a; ag += g * a; ab += b * a; aa += a;
                    }
                if (aa <= 0) continue;
                o.p[x + y * w] = Cv.C((int)(ar / aa), (int)(ag / aa), (int)(ab / aa), (int)(aa / (SS * SS) * 255));
            }
        return o;
    }

    // ================================================================ DRUM MINYAK
    public static Cv OilDrum(bool damaged)
    {
        const double cx = 48, rx = 37, ry = 14, yT = 20, yB = 104;
        Shader f = (double px, double py, out double r, out double g, out double b, out double a) =>
        {
            r = g = b = 0; a = 1;
            double u = (px - cx) / rx;
            if (Math.Abs(u) > 1) return false;
            double ze = ry * Math.Sqrt(1 - u * u);
            double lidE = (py - yT) / ry; lidE = lidE * lidE + u * u;
            double s = Math.Asin(u) / (Math.PI / 2);                    // koordinat keliling (-1..1)
            if (lidE <= 1)
            {
                // ---- tutup atas: bibir (chime) menonjol, bagian dalam cekung, 2 sumbat (bung)
                double k = Math.Sqrt(lidE);
                r = 150; g = 26; b = 22;
                double lightL = 0.5 - 0.5 * u + 0.25 * (yT - py) / ry; // cahaya dari kiri-belakang
                if (k > 0.86)
                {
                    double lrim = (k - 0.86) / 0.14;
                    double sh = 0.75 + 0.55 * lightL - 0.25 * Math.Abs(lrim - 0.5);
                    r *= sh * 1.1; g *= sh * 1.1; b *= sh * 1.1;
                    if (lrim > 0.35 && lrim < 0.6 && u < 0.1) { r += 70; g += 45; b += 40; } // kilap bibir
                }
                else
                {
                    double sh = 0.6 + 0.35 * lightL;
                    r *= sh; g *= sh; b *= sh;
                    // bayangan bibir di bagian dalam sisi belakang
                    if ((py - yT) < 0 && k > 0.7) { r *= 0.75; g *= 0.75; b *= 0.75; }
                }
                // sumbat besar & kecil
                double bx = (px - (cx - 15)) / 6.0, by = (py - (yT - 2)) / 3.2, bd = bx * bx + by * by;
                double sx2 = (px - (cx + 17)) / 4.0, sy2 = (py - (yT + 4)) / 2.2, sd = sx2 * sx2 + sy2 * sy2;
                double d = Math.Min(bd, sd);
                if (d <= 1)
                {
                    double m = 0.7 + 0.5 * (bd <= 1 ? -bx : -sx2) * 0.4;
                    r = g = b = 150 * m;
                    if (d > 0.6) { r = g = b = 70; }
                    if (d < 0.25) { r = g = b = 175 * m; }
                }
                // karat & goresan di tutup
                double lrust = Fbm(px * 0.12, py * 0.2, 31);
                if (lrust > 0.62) Mix(ref r, ref g, ref b, 95, 50, 28, (lrust - 0.62) * 3);
                if (damaged && Fbm(px * 0.08, py * 0.1, 77) > 0.55) { r *= 0.55; g *= 0.5; b *= 0.5; } // gosong
                return true;
            }
            if (py < yT || py > yB + ze) return false;
            // ---- badan silinder
            double hgt = (py - ze - yT) / (yB - yT);                    // 0 = atas, 1 = bawah (koordinat permukaan)
            double cr = 172, cg = 30, cb = 24;                          // cat merah
            // label kuning dengan simbol api (bahan mudah terbakar)
            double lu = Math.Abs(s), lh = hgt - 0.5;
            bool label = lu < 0.42 && Math.Abs(lh) < 0.1;
            if (label)
            {
                cr = 232; cg = 186; cb = 40;
                double dia = Math.Abs(s) / 0.17 + Math.Abs(lh) / 0.085;
                if (dia < 1)
                {
                    if (dia > 0.82) { cr = cg = cb = 20; }
                    else
                    {
                        cr = 235; cg = 70; cb = 30; // merah-oranye
                        // api: tetesan runcing ke atas
                        double fy2 = (lh + 0.05) / 0.06, fx2 = s / 0.06;
                        if (fy2 > -1.1 && fy2 < 1 && Math.Abs(fx2) < (1 - fy2) * 0.5 * (1 + 0.3 * Math.Sin(fy2 * 6))) { cr = cg = cb = 25; }
                    }
                }
                if (Math.Abs(Math.Abs(lh) - 0.1) < 0.008) { cr *= 0.6; cg *= 0.6; cb *= 0.6; }
            }
            // goresan (logam terlihat), karat di bawah & di bawah ring, tetesan dari atas
            double scratch = Hash(px * 0.7 + py * 0.15, py * 1.8, 11);
            double grain = Fbm(px * 0.35, py * 0.09, 5);
            if (grain > 0.8 && scratch > 0.8) Mix(ref cr, ref cg, ref cb, 185, 170, 160, 0.6);
            double rust = Fbm(px * 0.15, py * 0.12, 19) + Math.Max(0, hgt - 0.7) * 0.9 + (Math.Abs(hgt - 0.36) < 0.05 || Math.Abs(hgt - 0.69) < 0.05 ? 0.15 : 0);
            if (rust > 0.78) Mix(ref cr, ref cg, ref cb, 100, 52, 26, (rust - 0.78) * 2.5);
            double drip = Hash(Math.Floor(px / 3), 0, 23);
            if (drip > 0.8 && hgt < 0.15 + (drip - 0.8) * 2.5) Mix(ref cr, ref cg, ref cb, 60, 20, 16, 0.55);
            // ring (hoop) timbul di 1/3 & 2/3, bibir atas/bawah lebih gelap
            double shade = 1;
            foreach (double hp in new[] { 0.36, 0.69 })
            {
                double dh = (hgt - hp) / 0.03;
                if (Math.Abs(dh) < 1) shade *= dh < 0 ? 1.18 - 0.1 * dh : 0.78;
                else if (dh >= 1 && dh < 1.6) shade *= 0.85;              // bayangan di bawah ring
            }
            if (hgt < 0.035 || hgt > 0.965) shade *= 0.72;
            // pencahayaan silinder: cahaya dari kiri-depan, kilap cat
            double nx = u, nz = Math.Sqrt(Math.Max(0, 1 - u * u));
            double diff = Math.Max(0, -0.62 * nx + 0.78 * nz);
            double light = (0.26 + 0.9 * diff) * shade;
            double spec = Math.Pow(Math.Max(0, -0.33 * nx + 0.94 * nz), 38) * (label ? 0.25 : 0.55);
            double rim = Math.Pow(Math.Max(0, nx), 6) * 0.25;            // pantulan sekitar di tepi kanan
            double ao = 1 - Sm(0.85, 1.0, hgt) * 0.35;
            r = cr * light * ao + 255 * spec + 40 * rim;
            g = cg * light * ao + 235 * spec + 45 * rim;
            b = cb * light * ao + 220 * spec + 60 * rim;
            if (damaged)
            {
                // penyok
                double dx = (s - 0.25) / 0.22, dy = (hgt - 0.27) / 0.12, dd = dx * dx + dy * dy;
                if (dd < 1) { double k = 1 - dd; r *= 1 - 0.35 * k * (dx > 0 ? 1 : 0.4); g *= 1 - 0.35 * k * (dx > 0 ? 1 : 0.4); b *= 1 - 0.35 * k * (dx > 0 ? 1 : 0.4); }
                // lubang peluru + bocoran minyak
                double[][] holes = { new[] { -0.35, 0.3 }, new[] { 0.15, 0.62 }, new[] { 0.5, 0.45 } };
                foreach (var hl in holes)
                {
                    double hx = (s - hl[0]) * rx * 1.4, hy = (hgt - hl[1]) * (yB - yT), hd = Math.Sqrt(hx * hx + hy * hy);
                    if (hd < 2.6) { r = 18; g = 10; b = 8; }
                    else if (hd < 4.0) { r = 175; g = 165; b = 155; }
                }
                double lx = (s - 0.15) * rx * 1.4;
                if (Math.Abs(lx + Math.Sin(hgt * 30) * 0.8) < 1.6 && hgt > 0.62) { r = 22; g = 16; b = 12; }
                if (Fbm(px * 0.07, py * 0.06, 77) > 0.63) { r *= 0.5; g *= 0.45; b *= 0.42; } // gosong
            }
            r = Math.Min(255, r); g = Math.Min(255, g); b = Math.Min(255, b);
            return true;
        };
        return Render(96, 128, f);
    }

    // ================================================================ GRANAT FRAG (tampak atas)
    public static Cv Grenade(bool beep)
    {
        const double cx = 32, cy = 36, rx = 16, ry = 19;
        Shader f = (double px, double py, out double r, out double g, out double b, out double a) =>
        {
            r = g = b = 0; a = 1;
            // cincin pin
            double pr = Math.Sqrt((px - 17) * (px - 17) + (py - 13) * (py - 13));
            if (Math.Abs(pr - 6) < 1.3) { double m = 0.6 + 0.5 * (17 - px) / 6; r = g = b = 170 * m; return true; }
            // tuas (spoon) di sisi kanan
            if (px > 39 && px < 44 && py > 15 && py < 44 - (px - 39) * 0.8) { double m = 0.75 + 0.3 * (44 - px) / 5; r = 150 * m; g = 152 * m; b = 148 * m; if (px < 40) { r *= 0.6; g *= 0.6; b *= 0.6; } return true; }
            // kepala sumbu (fuze)
            if (px > 25 && px < 40 && py > 9 && py < 21)
            {
                double m = 0.65 + 0.45 * (1 - (px - 25) / 15);
                r = 135 * m; g = 136 * m; b = 130 * m;
                if (py < 11 || py > 19) { r *= 0.7; g *= 0.7; b *= 0.7; }
                if (beep)
                {
                    double ld = Math.Sqrt((px - 32) * (px - 32) + (py - 15) * (py - 15));
                    if (ld < 4) { r = 255; g = 60 + 120 * (1 - ld / 4); b = 50; }
                }
                return true;
            }
            double ux = (px - cx) / rx, uy = (py - cy) / ry, d = ux * ux + uy * uy;
            if (d > 1)
            {
                if (beep) { double ld = Math.Sqrt((px - 32) * (px - 32) + (py - 15) * (py - 15)); if (ld < 12) { r = 255; g = 70; b = 50; a = (1 - ld / 12) * 0.55; return true; } }
                return false;
            }
            double nz = Math.Sqrt(1 - d);
            // pola "nanas": alur horizontal & vertikal mengikuti bola
            double lat = Math.Asin(Math.Max(-1, Math.Min(1, uy))) * 3.6, lon = Math.Atan2(ux, nz) * 3.2;
            double groove = Math.Min(Math.Abs(Math.Sin(lat * Math.PI / 2)), Math.Abs(Math.Sin(lon * Math.PI / 2)));
            double gm = Sm(0.0, 0.22, groove);
            double cr = 92, cg = 102, cb = 50;
            double diff = Math.Max(0, -0.5 * ux - 0.45 * uy + 0.74 * nz);
            double light = (0.3 + 0.85 * diff) * (0.55 + 0.45 * gm);
            double spec = Math.Pow(Math.Max(0, -0.3 * ux - 0.28 * uy + 0.91 * nz), 30) * 0.45 * gm;
            double wear = Fbm(px * 0.3, py * 0.3, 41);
            if (wear > 0.68 && gm > 0.8) { cr = 120; cg = 118; cb = 100; }
            r = Math.Min(255, cr * light + 255 * spec); g = Math.Min(255, cg * light + 250 * spec); b = Math.Min(255, cb * light + 230 * spec);
            return true;
        };
        return Render(64, 64, f);
    }

    // ================================================================ GERBANG PAGAR 3D (tampak depan, berdiri)
    // kind 0 = pagar kawat (chain-link) tembus pandang, 1 = gerbang baja merah, 2 = gerbang baja biru.
    // Satu panel = 1 sel lebar (128 px) x 2 unit tinggi (256 px). Dipasang berdiri dan diayun buka-tutup.
    public static Cv GatePanel(int kind)
    {
        const int W = 128, Hh = 256;
        Shader f = (double px, double py, out double r, out double g, out double b, out double a) =>
        {
            r = g = b = 0; a = 1;
            double y = Hh - py;                              // 0 = tanah, naik ke atas
            // pipa logam: rangka kiri/kanan, rel bawah/tengah/atas
            Func<double, double, double, double> tube = (d, rad, dummy) => Math.Abs(d) < rad ? Math.Sqrt(1 - (d / rad) * (d / rad)) : -1;
            double best = -1, axisLight = 0;
            double t1 = tube(px - 6, 6, 0); if (t1 >= 0 && y > 4 && y < 250) { best = t1; axisLight = -(px - 6) / 6; }
            double t2 = tube(px - (W - 6), 6, 0); if (t2 >= 0 && y > 4 && y < 250 && t2 > best) { best = t2; axisLight = -(px - (W - 6)) / 6; }
            foreach (double ry in kind == 0 ? new double[] { 10, 128, 244 } : new double[] { 10, 140, 244 })
            {
                double t3 = tube(y - ry, 5, 0);
                if (t3 >= 0 && t3 > best) { best = t3; axisLight = (y - ry) / 5; }
            }
            if (best >= 0)
            {
                double cr, cg, cb;
                if (kind == 0) { cr = 150; cg = 156; cb = 160; } else if (kind == 1) { cr = 165; cg = 36; cb = 30; } else { cr = 34; cg = 70; cb = 165; }
                double li = 0.45 + 0.55 * best + 0.25 * axisLight;
                double sp = Math.Pow(Math.Max(0, best * 0.8 + axisLight * 0.5), 12) * 0.6;
                double rust = Fbm(px * 0.2, py * 0.2, kind * 13 + 5);
                if (rust > 0.66) Mix(ref cr, ref cg, ref cb, 110, 70, 40, (rust - 0.66) * 2.5);
                r = Math.Min(255, cr * li + 255 * sp); g = Math.Min(255, cg * li + 250 * sp); b = Math.Min(255, cb * li + 240 * sp);
                return true;
            }
            if (px < 3 || px > W - 3 || y < 4 || y > 250) return false;
            if (kind == 0)
            {
                // anyaman kawat diagonal (tembus pandang di lubang)
                double u = (px + y) / 11.0, v = (px - y) / 11.0;
                double du = Math.Abs(u - Math.Round(u)), dv = Math.Abs(v - Math.Round(v));
                double wire = Math.Min(du, dv);
                if (wire > 0.13) return false;
                double k = 1 - wire / 0.13;
                double over = du < dv ? (Math.Round(v) % 2 == 0 ? 1 : 0.8) : (Math.Round(u) % 2 == 0 ? 0.8 : 1);
                double li = (0.55 + 0.45 * k) * over;
                r = 175 * li; g = 180 * li; b = 185 * li; a = Math.Min(1, 0.4 + k);
                if (Fbm(px * 0.15, py * 0.15, 9) > 0.7) { r *= 0.7; g *= 0.6; b *= 0.5; }
                // papan peringatan kecil di tengah
                if (Math.Abs(px - 64) < 22 && Math.Abs(y - 180) < 14) { r = 225; g = 200; b = 40; a = 1; if (Math.Abs(y - 180) > 11 || Math.Abs(px - 64) > 19) { r = g = b = 30; } else if (Math.Abs((px - 64) / 3.0 - Math.Round((px - 64) / 3.0)) < 0.25 && Math.Abs(y - 180) < 3) { r = g = b = 30; } }
                return true;
            }
            // gerbang baja: atas jeruji, bawah panel penuh dengan strip peringatan
            double cr2 = kind == 1 ? 150 : 30, cg2 = kind == 1 ? 32 : 62, cb2 = kind == 1 ? 26 : 150;
            if (y > 140)
            {
                double bx = (px - 3) % 17;
                if (bx > 5) return false;
                double n = Math.Sqrt(Math.Max(0, 1 - Math.Pow((bx - 2.5) / 2.5, 2)));
                double li = 0.4 + 0.6 * n - 0.2 * (bx - 2.5) / 2.5;
                r = cr2 * li; g = cg2 * li; b = cb2 * li;
                if (y > 228 && y < 238) { r = g = b = 0; return false; }
                return true;
            }
            {
                double li = 0.75 + 0.15 * Math.Sin(px / 128.0 * Math.PI) - 0.25 * Math.Max(0, (20 - y) / 20);
                double rib = (px - 3) % 21; if (rib < 3) li *= 1.18; else if (rib < 5) li *= 0.75;
                r = cr2 * li; g = cg2 * li; b = cb2 * li;
                if (y > 22 && y < 46)
                {
                    bool st = ((int)Math.Floor((px + y) / 12.0)) % 2 == 0;
                    if (st) { r = 230 * li; g = 190 * li; b = 30 * li; } else { r = g = b = 25; }
                }
                double scr = Fbm(px * 0.3, py * 0.08, kind * 7 + 1);
                if (scr > 0.72) Mix(ref r, ref g, ref b, 120, 110, 100, 0.5);
                double rust = Fbm(px * 0.12, py * 0.12, kind * 3 + 2) + Math.Max(0, (30 - y) / 60);
                if (rust > 0.7) Mix(ref r, ref g, ref b, 100, 55, 30, (rust - 0.7) * 2);
                return true;
            }
        };
        return Render(W, Hh, f);
    }

    // tiang engsel (beton/baja) dengan tutup di atas
    public static Cv GatePost()
    {
        const int W = 32, Hh = 288;
        Shader f = (double px, double py, out double r, out double g, out double b, out double a) =>
        {
            r = g = b = 0; a = 1;
            double y = Hh - py;
            double u = (px - 16) / 11.0;
            if (y > 272) { u = (px - 16) / 14.0; if (Math.Abs(u) > 1 || y > 286) return false; }
            if (Math.Abs(u) > 1) return false;
            double n = Math.Sqrt(1 - u * u);
            double li = 0.35 + 0.65 * Math.Max(0, -0.55 * u + 0.83 * n);
            double sp = Math.Pow(Math.Max(0, -0.35 * u + 0.94 * n), 20) * 0.5;
            r = 95 * li + 255 * sp; g = 98 * li + 250 * sp; b = 102 * li + 240 * sp;
            if (y > 268 && y < 273) { r *= 0.5; g *= 0.5; b *= 0.5; }
            if (Fbm(px * 0.3, py * 0.06, 3) > 0.68) { r *= 0.8; g *= 0.65; b *= 0.5; }
            r = Math.Min(255, r); g = Math.Min(255, g); b = Math.Min(255, b);
            return true;
        };
        return Render(W, Hh, f);
    }
}
