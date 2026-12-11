// DEAD ZONE - RINTANGAN JALAN 3D (petak '%' di peta): blokade beton, karung pasir, puing, pipa, peti, dan hesco (karung pasir raksasa berkawat).
// Dirakit dengan CityKit.cs, dirender CityRT.cs lewat make_buildings.ps1. C# 5.
//   x = kanan, y = utara, z = tinggi (paling tinggi 0,68 unit: batas kedalaman di alpha). Nama: rin_<lebar>x<dalam>_<nomor>, ukuran dalam sel.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

public static class CityBlocks
{
    public static readonly string[] Names = { "rin_8x4_0", "rin_8x4_1", "rin_6x4_0", "rin_6x4_1", "rin_4x4_0", "rin_4x4_1", "rin_4x4_2", "rin_4x2_0", "rin_2x4_0", "rin_2x2_0" };
    public const double Side = 0.25, South = 0.4, North = 0.55; // ruang tambahan di sekeliling petak (bayangan & bagian yang menjulang)
    static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    static readonly Mat Cc = Shop.Conc(158, 152, 142), Cd = Shop.Conc(128, 122, 114), Bag = Shop.Fab(176, 152, 108), Bag2 = Shop.Fab(150, 134, 96), Rust = Shop.Metal(120, 66, 42), Crate = Shop.Wood(138, 98, 62), Soil = new Mat { pat = RT.GRAVEL, c = RT.I(112, 92, 68), dirt = 0.6 };

    public static string Render(string n, string dir, double ppu, int ss, int ao)
    {
        int w = n[4] - '0', d = n[6] - '0', v = n[8] - '0'; var s = new Shop(n, w, 1); var r = s.r; r.ground = false; r.sun = new V3(-0.62, 0.30, 0.95).N;
        switch (n)
        {
            case "rin_8x4_0":
                Ring(s, w, d); Rubble(s, 0.7, 0.7, 7.3, 3.4, 150, 0.42); Slab(s, 2.4, 2.0, 22, 8, 18); Slab(s, 5.6, 1.9, -16, -10, -24); Beam(s, 4.1, 2.2, 9, 60); Sign(s, 4.0, 0.16, 2.6, "JALAN DITUTUP"); Amber(s, 0.32, 0.22); Amber(s, 7.68, 0.22); Cone(s, 6.9, 0.85); Tyres(s, 1.1, 2.9, 3); break;
            case "rin_8x4_1":
                r.Box(0.3, 0.3, 0, 7.7, 3.7, 0.05, Soil); for (int j = 0; j < 4; j++) for (int i = 0; i < 2; i++) Pipe(s, 0.25 + i * 2.15, 0.46 + j * 0.72, 2.0, 0.32);
                Mound(s, 6.1, 2.5, 1.5, 1.2, 0.5); Rubble(s, 4.7, 0.5, 7.6, 3.6, 46, 0.1); Crates(s, 5.0, 0.35, 0.8, 0.6, 0.5); Crates(s, 6.95, 0.3, 0.75, 0.7, 0.6); Drum(s, 6.2, 0.55, 0); Drum(s, 6.6, 0.95, 1); for (int i = 0; i < 4; i++) Jersey(s, 0.1 + i * 1.95, 3.55, 1.85, true, i % 2 == 0); Barricade(s, 4.95, 0.18, 1.0); Cone(s, 4.6, 1.5); Cone(s, 4.6, 2.5); break;
            case "rin_6x4_0":
                Bags(s, w, d); r.Box(0.4, 0.4, 0, 5.6, 3.6, 0.04, Soil); Crates(s, 0.75, 1.4, 1.2, 0.7, 0.58); Crates(s, 0.9, 2.4, 0.8, 0.7, 0.5); Crates(s, 2.15, 2.3, 1.0, 0.8, 0.62); Drum(s, 3.6, 2.7, 0); Drum(s, 4.05, 2.85, 2); Drum(s, 3.85, 2.3, 1); Tarp(s, 4.9, 1.8, 0.75, 1.1, 0.5); Crates(s, 2.6, 1.0, 1.3, 0.8, 0.4); Tyres(s, 4.4, 1.0, 2); break;
            case "rin_6x4_1":
                r.Box(0.25, 0.25, 0, 5.75, 3.75, 0.06, Cd); Rubble(s, 0.25, 0.25, 5.75, 3.75, 210, 0.46); Slab(s, 1.6, 2.4, 24, -12, 14); Slab(s, 3.6, 1.6, -20, 12, -32); Slab(s, 4.6, 2.8, 12, -22, 40); Beam(s, 2.2, 1.1, 12, 24); Beam(s, 4.3, 0.8, -10, -14); WallBit(s, 0.35, 3.1, 1.7); WallBit(s, 3.5, 3.25, 1.9); r.Light(2.9, 2.2, 0.16, new V3(1, 0.36, 0.1), 0.5, 1.2); break;
            case "rin_4x4_0":
                r.Box(0.2, 0.2, 0, 3.8, 3.8, 0.10, Shop.Plank); Crates(s, 0.25, 0.25, 1.2, 1.0, 0.64); Crates(s, 1.6, 0.2, 1.0, 0.9, 0.45); Drum(s, 2.95, 0.55, 1); Drum(s, 3.45, 0.5, 0); Drum(s, 3.35, 1.05, 2); Tarp(s, 1.15, 2.6, 0.95, 1.1, 0.6); Crates(s, 2.35, 1.6, 1.4, 0.9, 0.55); Crates(s, 2.3, 2.75, 0.9, 0.95, 0.66); Crates(s, 3.3, 2.8, 0.55, 0.8, 0.4); break;
            case "rin_4x4_1":
                Ring(s, w, d); Soilbed(s, w, d); RingPipe(s, 1.3, 1.5, 0.62); RingPipe(s, 2.7, 1.6, 0.62); RingPipe(s, 1.9, 2.8, 0.55); Rubble(s, 0.7, 0.7, 3.3, 3.3, 40, 0.1); Amber(s, 0.3, 0.22); Cone(s, 3.1, 2.7); break;
            case "rin_4x4_2":
                Bags(s, w, d); Soilbed(s, w, d); Crates(s, 0.8, 1.9, 1.1, 0.9, 0.56); Drum(s, 2.4, 2.6, 0); Drum(s, 2.9, 2.4, 1); Tyres(s, 2.6, 1.3, 3); Crates(s, 1.0, 0.8, 0.9, 0.7, 0.36); break;
            default: // hesco: 1 x 1 sel berjajar
                for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) Hesco(s, i, j); break;
        }
        r.Render(System.IO.Path.Combine(dir, n + ".png"), -Side, w + Side, -South, d + North, ppu, -0.6745, ss, ao, true, 1.0);
        return string.Format(CultureInfo.InvariantCulture, "{0} {1:0.##} {2:0.##}", n, w + Side * 2, d + South + North);
    }

    static void Soilbed(Shop s, int w, int d) { s.r.Box(0.4, 0.4, 0, w - 0.4, d - 0.4, 0.05, Soil); }

    // pembatas beton (jersey barrier): kaki lebar, badan menyempit ke atas
    static void Jersey(Shop s, double x, double y, double len, bool alongX, bool red)
    {
        var r = s.r; double h = 0.56 + s.N(-0.01, 0.01), q = len / 2, t = s.N(-1.2, 1.2); double cx = alongX ? x + q : x, cy = alongX ? y : y + q, rz = (alongX ? 0 : 90) + t; var m = Cc.Col(Cc.c * s.N(0.85, 1.1));
        double ca = Math.Cos(rz * Math.PI / 180), sa = Math.Sin(rz * Math.PI / 180); Action<double, double, double, double, double, double, double, Mat> B = (lx, ly, z, hx, hy, hz, rx, mm) => r.RBox(cx + ca * lx - sa * ly, cy + sa * lx + ca * ly, z, hx, hy, hz, rx, 0, rz, mm);
        B(0, 0, 0.06, q, 0.20, 0.06, 0, m); for (int i = 0; i < 7; i++) B(0, 0, 0.12 + (i + 0.5) * 0.02, q, 0.19 - i * 0.014, 0.0102, 0, m); B(0, 0, 0.26 + (h - 0.26) / 2, q, 0.095, (h - 0.26) / 2, 0, m);
        if (red) for (double k = -q + 0.16; k < q - 0.1; k += 0.36) B(k, 0, h - 0.10, 0.09, 0.0985, 0.07, 0, Shop.Plain(186, 44, 34)); else B(0, 0, h - 0.10, q - 0.04, 0.0975, 0.022, 0, Shop.Plain(214, 176, 48));
        for (int i = -1; i <= 1; i += 2) { B(i * q * 0.55, 0, h + 0.012, 0.05, 0.012, 0.012, 0, Shop.Iron); B(i * (q - 0.02), 0, 0.3, 0.03, 0.03, 0.2, 0, Shop.Iron); }
        for (int i = 0; i < 3; i++) { double z = s.N(0.014, 0.04), o = s.N(-q, q); B(o, s.N(0.24, 0.36) * (s.P(0.5) ? 1 : -1), z, z * 1.6, z * 1.2, z, s.N(-20, 20), Cd); }
    }
    static void Ring(Shop s, int w, int d) { int n = w / 2; double L = (w - 0.2) / n; for (int i = 0; i < n; i++) { Jersey(s, 0.1 + i * L, 0.22, L - 0.06, true, i % 2 == 0); Jersey(s, 0.1 + i * L, d - 0.22, L - 0.06, true, i % 2 == 1); } int k = d / 2; double M = (d - 0.9) / k; for (int i = 0; i < k; i++) { Jersey(s, 0.22, 0.45 + i * M, M - 0.06, false, i % 2 == 1); Jersey(s, w - 0.22, 0.45 + i * M, M - 0.06, false, i % 2 == 0); } }

    static void Chunk(Shop s, double x, double y, double z, double q) { var m = s.P(0.42) ? Shop.Brick(146, 78, 58) : s.P(0.8) ? Cc.Col(Cc.c * s.N(0.6, 1.05)) : Shop.Plast(176, 160, 130); s.r.RBox(x, y, z, q * s.N(0.8, 1.6), q * s.N(0.7, 1.2), q * s.N(0.4, 0.9), s.N(-35, 35), s.N(-35, 35), s.N(0, 180), m); }
    // gundukan puing: makin ke tengah makin tinggi
    static void Rubble(Shop s, double x0, double y0, double x1, double y1, int n, double hm)
    {
        double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2; Func<double, double, double> H = (x, y) => { double a = (x - cx) / (x1 - x0) * 2, b = (y - cy) / (y1 - y0) * 2, q = 1 - Math.Max(a * a, b * b); return hm * Math.Max(0, q) * (0.75 + 0.25 * Math.Sin(x * 2.3 + y * 1.7)); };
        if (hm > 0.2) for (double x = x0 + 0.1; x < x1; x += 0.2) for (double y = y0 + 0.1; y < y1; y += 0.2) { double h = H(x, y); if (h > 0.05) s.r.RBox(x, y, h * 0.42, 0.14, 0.14, h * 0.42, s.N(-12, 12), s.N(-12, 12), s.N(0, 90), Cd.Col(Cd.c * s.N(0.5, 0.85))); }
        for (int i = 0; i < n; i++) { double x = s.N(x0, x1), y = s.N(y0, y1), q = s.N(0.03, 0.15); q = q * q * 6.5 + 0.02; Chunk(s, x, y, H(x, y) * 0.9 + q * 0.4, q); }
        for (int i = 0; i < n / 14; i++) { double x = s.N(x0 + 0.4, x1 - 0.4), y = s.N(y0 + 0.4, y1 - 0.4), z = H(x, y), a = s.N(0, 6.28); s.r.Cyl(x, y, z * 0.5, x + Math.Cos(a) * 0.35, y + Math.Sin(a) * 0.2, Math.Min(0.66, z + s.N(0.08, 0.24)), 0.012, Rust); }
    }
    static void Slab(Shop s, double x, double y, double rx, double ry, double rz)
    {
        var r = s.r; r.RBox(x, y, 0.36, 0.95, 0.6, 0.05, rx * 0.5, ry * 0.5, rz, Cc); double a = rz * Math.PI / 180;
        for (int i = 0; i < 6; i++) { double o = -0.5 + i * 0.2, ex = x + Math.Cos(a) * 0.95 - Math.Sin(a) * o, ey = y + Math.Sin(a) * 0.95 + Math.Cos(a) * o; r.Cyl(x + Math.Cos(a) * 0.8 - Math.Sin(a) * o, y + Math.Sin(a) * 0.8 + Math.Cos(a) * o, 0.36, ex + Math.Cos(a) * s.N(0.08, 0.2), ey + Math.Sin(a) * 0.15, 0.30 + s.N(0.0, 0.2), 0.011, Rust); }
    }
    static void Beam(Shop s, double x, double y, double ry, double rz) { var r = s.r; r.RBox(x, y, 0.44, 1.15, 0.10, 0.02, 0, ry * 0.6, rz, Rust); r.RBox(x, y, 0.50, 1.15, 0.015, 0.06, 0, ry * 0.6, rz, Rust); r.RBox(x, y, 0.56, 1.15, 0.10, 0.02, 0, ry * 0.6, rz, Rust); }
    static void WallBit(Shop s, double x, double y, double w) { var b = Shop.Brick(150, 82, 62); for (int i = 0; i < 9; i++) { double h = 0.28 + 0.36 * Math.Abs(Math.Sin(i * 1.3 + x)); s.r.Box(x + i * w / 9, y, 0, x + (i + 1) * w / 9, y + 0.22, Math.Min(0.66, h), b); } }
    static void Mound(Shop s, double x, double y, double a, double b, double h) { s.r.Ell(x, y, 0, a, b, h, Soil); s.r.Ell(x - a * 0.4, y - b * 0.3, 0, a * 0.6, b * 0.6, h * 0.8, Soil); for (int i = 0; i < 70; i++) { double t = s.N(0, 6.28), q = Math.Sqrt(s.N(0, 1)), z = h * Math.Sqrt(Math.Max(0, 1 - q * q)), k = s.N(0.015, 0.05); s.r.RBox(x + Math.Cos(t) * q * a, y + Math.Sin(t) * q * b, z, k * 1.4, k, k, s.N(-30, 30), s.N(-30, 30), s.N(0, 180), s.P(0.5) ? Soil : Cd); } }

    // pipa beton besar rebah, mulutnya terlihat
    static void Pipe(Shop s, double x, double y, double len, double q)
    {
        var r = s.r; double z = q + 0.03; var m = Cc.Col(Cc.c * s.N(0.85, 1.08)); r.Cyl(x, y, z, x + len, y, z, q, m); r.Cyl(x, y, z, x + 0.16, y, z, q + 0.028, m);
        r.Cyl(x + len, y, z, x + len + 0.004, y, z, q * 0.78, Shop.Dark); r.Cyl(x - 0.004, y, z, x, y, z, q * 0.78, Shop.Dark); for (int i = 1; i < 4; i++) r.Cyl(x + len * i / 4, y, z, x + len * i / 4 + 0.012, y, z, q + 0.004, Cd);
        r.RBox(x + 0.4, y - q, 0.05, 0.10, 0.05, 0.05, 0, 0, 0, Crate); r.RBox(x + len - 0.4, y - q, 0.05, 0.10, 0.05, 0.05, 0, 0, 0, Crate);
    }
    // gorong-gorong bulat berdiri
    static void RingPipe(Shop s, double x, double y, double q)
    {
        var r = s.r; double h = 0.6; int n = 40; for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n; r.RBox(x + Math.Cos(a) * q, y + Math.Sin(a) * q * 0.96, h / 2, 0.055, q * Math.PI / n + 0.012, h / 2, 0, 0, a * 180 / Math.PI, Cc); }
        r.Cyl(x, y, 0, x, y, 0.08, q - 0.05, Soil); for (int i = 0; i < 6; i++) Chunk(s, x + s.N(-0.3, 0.3), y + s.N(-0.3, 0.3), 0.1, s.N(0.04, 0.08));
    }

    static void Bag1(Shop s, double x, double y, double z, bool alongX) { var m = (s.P(0.6) ? Bag : Bag2); m = m.Col(m.c * s.N(0.8, 1.12)); double a = 0.235, b = 0.135; if (!alongX) { double t = a; a = b; b = t; } s.r.Ell(x, y, z + 0.085, a, b, 0.092, m); s.r.Ell(x + (alongX ? a * 0.93 : 0), y + (alongX ? 0 : -b * 0.93), z + 0.085, 0.045, 0.045, 0.03, m); }
    static void Bags(Shop s, int w, int d)
    {
        for (int l = 0; l < 4; l++)
        {
            double z = l * 0.145, o = (l % 2) * 0.2, ins = l * 0.02;
            for (int row = 0; row < 2; row++) { double q = 0.16 + ins + row * 0.24; if (l == 3 && row == 1) continue; for (double x = 0.26 + o; x < w - 0.2; x += 0.41) { Bag1(s, x + s.N(-0.02, 0.02), q + s.N(-0.015, 0.015), z, true); Bag1(s, x + s.N(-0.02, 0.02), d - q + s.N(-0.015, 0.015), z, true); } for (double y = 0.62 + o; y < d - 0.5; y += 0.41) { Bag1(s, q + s.N(-0.015, 0.015), y, z, false); Bag1(s, w - q + s.N(-0.015, 0.015), y, z, false); } }
        }
    }

    static void Crates(Shop s, double x, double y, double w, double d, double h)
    {
        var r = s.r; bool army = s.P(0.45); var m = army ? Shop.Wood(88, 100, 64) : Crate.Col(Crate.c * s.N(0.75, 1.15)); var e = m.Col(m.c * 0.72); double b = 0.06; h = Math.Max(0.2, h - b); r.Box(x, y, b, x + w, y + d, b + h, m);
        for (int i = 0; i < 2; i++) { r.Box(x + 0.05 + i * (w - 0.18), y, 0, x + 0.13 + i * (w - 0.18), y + d, b, e); r.Box(x - 0.012, y - 0.014, b + i * (h - 0.07), x + w + 0.012, y + d + 0.014, b + 0.07 + i * (h - 0.07), e); r.Box(x - 0.014 + i * (w - 0.05), y - 0.016, b, x + 0.064 + i * (w - 0.05), y, b + h, e); r.Box(x + i * (w - 0.07), y, b + h, x + 0.07 + i * (w - 0.07), y + d, b + h + 0.014, e); }
        for (double q = y + 0.12; q < y + d - 0.05; q += 0.14) r.Box(x + 0.07, q, b + h, x + w - 0.07, q + 0.008, b + h + 0.001, Shop.Dark);
        if (army) { var t = Shop.Draw(w * 0.6, d * 0.36, g => Shop.Txt(g, s.P(0.5) ? "AMMO" : "MEDIS", "Impact", Brushes.White, 0.02, 0.02, w * 0.6 - 0.04, d * 0.36 - 0.04)); r.Ext(x + w * 0.2, y + d * 0.3, b + h + 0.001, x + w * 0.8, y + d * 0.66, b + h + 0.003, t, Shop.Plain(214, 206, 176)); }
    }
    static void Drum(Shop s, double x, double y, int k) { var r = s.r; var m = k == 0 ? Shop.Metal(52, 88, 132) : k == 1 ? Shop.Metal(150, 58, 38) : Shop.Metal(82, 96, 60); double h = 0.58, q = 0.21; r.Cyl(x, y, 0, x, y, h, q, m); for (int i = 0; i < 4; i++) r.Cyl(x, y, i * 0.185, x, y, i * 0.185 + 0.022, q + 0.012, m); r.Cyl(x, y, h, x, y, h + 0.002, q - 0.02, m.Col(m.c * 0.7)); r.Cyl(x + 0.1, y + 0.04, h, x + 0.1, y + 0.04, h + 0.02, 0.03, Shop.Iron); }
    static void Tyres(Shop s, double x, double y, int n) { var m = Shop.Plain(30, 30, 33); for (int k = 0; k < n; k++) { double ox = s.N(-0.03, 0.03), oy = s.N(-0.03, 0.03); for (int i = 0; i < 22; i++) { double a = i * Math.PI * 2 / 22; s.r.RBox(x + ox + Math.Cos(a) * 0.2, y + oy + Math.Sin(a) * 0.2, 0.085 + k * 0.165, 0.075, 0.034, 0.075, 0, 0, a * 180 / Math.PI, m); } } s.r.Cyl(x, y, 0, x, y, 0.1, 0.14, Shop.Dark); }
    // tumpukan barang ditutup terpal biru/hijau, diikat tali
    static void Tarp(Shop s, double x, double y, double a, double b, double h) { var r = s.r; var m = Shop.Fab(64, 104, 120); r.Box(x - a * 0.86, y - b * 0.86, 0, x + a * 0.86, y + b * 0.86, h * 0.8, m); r.Ell(x, y, h * 0.62, a * 0.99, b * 0.99, h * 0.36, m); for (int i = 0; i < 26; i++) { double t = i * Math.PI * 2 / 26; double ex = Math.Max(-1, Math.Min(1, Math.Cos(t) * 1.35)), ey = Math.Max(-1, Math.Min(1, Math.Sin(t) * 1.35)); r.RBox(x + ex * a * 0.9, y + ey * b * 0.9, h * 0.3, 0.09, 0.09, h * 0.36, s.N(-8, 8), s.N(-8, 8), s.N(0, 90), m); } for (int i = 0; i < 2; i++) { double q = x - a * 0.4 + i * a * 0.8; r.Cyl(q, y - b, h * 0.62, q, y + b, h * 0.62, 0.012, Shop.Fab(200, 186, 150)); r.Cyl(q, y - b, 0.02, q, y - b, h * 0.62, 0.012, Shop.Fab(200, 186, 150)); } }
    static void Cone(Shop s, double x, double y) { var o = Shop.Plain(226, 92, 30); s.r.Box(x - 0.13, y - 0.13, 0, x + 0.13, y + 0.13, 0.025, o); s.r.Cone(x, y, 0.02, x, y, 0.40, 0.10, 0.02, o); s.r.Cone(x, y, 0.16, x, y, 0.25, 0.071, 0.052, Shop.Plain(232, 232, 226)); }
    static void Amber(Shop s, double x, double y) { s.r.Box(x - 0.05, y - 0.03, 0.56, x + 0.05, y + 0.03, 0.60, Shop.Iron); s.r.Ell(x, y, 0.63, 0.05, 0.045, 0.05, Shop.Glow(255, 160, 40, 2.4)); s.r.Light(x, y - 0.12, 0.62, new V3(1, 0.55, 0.14), 0.22, 1.0); }
    static void Barricade(Shop s, double x, double y, double w) { var r = s.r; for (int i = 0; i < 2; i++) { r.Cyl(x + 0.1 + i * (w - 0.2), y - 0.1, 0, x + 0.1 + i * (w - 0.2), y + 0.04, 0.55, 0.018, Shop.Iron); r.Cyl(x + 0.1 + i * (w - 0.2), y + 0.2, 0, x + 0.1 + i * (w - 0.2), y + 0.04, 0.55, 0.018, Shop.Iron); } for (int i = 0; i < 8; i++) r.Box(x + i * w / 8, y - 0.06, 0.34, x + (i + 1) * w / 8, y - 0.03, 0.50, i % 2 == 0 ? Shop.Plain(206, 48, 36) : Shop.Plain(230, 228, 220)); }
    static void Sign(Shop s, double x, double y, double w, string t)
    {
        double h = 0.34; var tx = Shop.Draw(w, h, g => { g.Clear(C(222, 168, 32)); using (var p = new Pen(C(24, 22, 20), 0.02f)) g.DrawRectangle(p, 0.02f, 0.02f, (float)w - 0.04f, (float)h - 0.04f); Shop.Txt(g, t, "Impact", Brushes.Black, 0.10, 0.06, w - 0.2, h - 0.12); s.Wear(g, w, h, 5); });
        var m = Shop.Plain(220, 220, 220); m.tex = tx; m.bump = 0; s.r.RExt(x, y - 0.14, 0.36, w / 2, h / 2, 0.012, 78, 0, 0, tx, m);
    }

    // hesco bastion: keranjang kawat berlapis kain berisi tanah
    static void Hesco(Shop s, int i, int j)
    {
        var r = s.r; double g = 0.025, x0 = i + g, x1 = i + 1 - g, y0 = j + g, y1 = j + 1 - g, h = 0.60 + s.N(-0.02, 0.02); var m = Shop.Fab(172, 150, 112); m = m.Col(m.c * s.N(0.84, 1.06)); r.Box(x0, y0, 0, x1, y1, h, m);
        for (int k = 0; k < 4; k++) r.Ell(x0 + 0.14 + k * 0.225, y0, h * 0.45, 0.12, 0.022, h * 0.42, m);
        r.Box(x0 + 0.03, y0 + 0.03, h - 0.01, x1 - 0.03, y1 - 0.03, h + 0.008, Soil); for (int k = 0; k < 12; k++) { double q = s.N(0.015, 0.05); r.RBox(s.N(x0 + 0.1, x1 - 0.1), s.N(y0 + 0.1, y1 - 0.1), h + q * 0.5, q * 1.3, q, q * 0.7, s.N(-25, 25), s.N(-25, 25), s.N(0, 180), s.P(0.6) ? Soil : Cd); }
        for (int k = 0; k <= 5; k++) { double q = k / 5.0, xx = x0 + (x1 - x0) * q, yy = y0 + (y1 - y0) * q, z = h * q; r.Cyl(xx, y0 - 0.02, 0, xx, y0 - 0.02, h + 0.02, 0.007, Shop.Steel); r.Cyl(x0, y0 - 0.02, z, x1, y0 - 0.02, z, 0.007, Shop.Steel); r.Cyl(x0 - 0.01, yy, 0, x0 - 0.01, yy, h + 0.02, 0.007, Shop.Steel); r.Cyl(x1 + 0.01, yy, 0, x1 + 0.01, yy, h + 0.02, 0.007, Shop.Steel); }
        r.Cyl(x0, y0 - 0.01, h + 0.012, x1, y0 - 0.01, h + 0.012, 0.012, Shop.Steel); r.Cyl(x0, y1, h + 0.012, x1, y1, h + 0.012, 0.012, Shop.Steel); r.Cyl(x0, y0, h + 0.012, x0, y1, h + 0.012, 0.012, Shop.Steel); r.Cyl(x1, y0, h + 0.012, x1, y1, h + 0.012, 0.012, Shop.Steel);
        if ((i * 7 + j * 5) % 4 == 1) s.Bush(x0 + s.N(0.3, 0.7), y0 + s.N(0.3, 0.7), h, 0.11, 26);
    }
}
