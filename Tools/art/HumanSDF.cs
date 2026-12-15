// DEAD ZONE - POLISI & WARGA SIPIL 3D HD: manusia hidup yang dipahat sebagai model 3D (signed distance field, mesin yang sama dengan
// ZombieSDF.cs) lalu dirender per bagian rangka (badan, kepala, kaki 16 langkah, lengan, tangan) untuk SoldierRig.cs. Karena bagian-bagiannya
// cocok dengan SoldierPose, semua animasi rangka (bidik, recoil, reload, jalan, lari, melambai, tumbang) tetap berlaku.
// C# 5, dikompilasi bersama BossHD.cs & ZombieSDF.cs. Dipakai make_humans.ps1.
using System;
using System.Collections.Generic;

public class HSpec : ZSpec
{
    public string wear = "shirt";       // shirt polo jacket hoodie tunic cardigan police army
    public int[] vestC = { 30, 33, 41 }, gear = { 34, 36, 42 }; public bool Armed { get { return wear == "police" || wear == "army"; } }
    public bool shortSleeve, beard, stache, hijab, peci, glasses;
    // wear tambahan: coat (jas dokter di atas baju bedah), scrubs (perawat). hat: 0 bawaan, 1 baret, 2 topi rimba, 3 penutup kepala bedah, 4 kupluk
    public bool novest, apron, tie, goggles, still; public int hat, band; // band: 1 perban kepala, 2 perban lengan, 4 perban dada. still = korban di tandu (kaki satu gambar saja)
    public bool belts, bandana; // penembak M60: sabuk peluru menyilang di dada, ikat kepala (warna capC) dengan ujung berkibar
    public int[] capC = { 120, 170, 176 };
    public int[] top3 = { 60, 60, 66 }, belt = { 44, 32, 24 }, lip = { 168, 96, 84 }, sole = { 34, 32, 32 };
}

public static partial class ZombieSDF
{
    const int GOLD = 20, LIP = 21, TOP3 = 22, LEATHER = 23, DARK = 24, PEAK = 25, VEST = 26, GLASS = 27, RED = 28, BAND = 29, CAPC = 30;
    const double FigPpu = 133, HUnit = 2.85, HYaw = 42, HPitch = 8; // piksel figur per unit game; satuan model per unit game
    public const int HW = 112, HH = 208, HFoot = 56;                // ukuran figur (SoldierLook w, h, foot)
    public const double Upper = 32, Fore = 28;                      // panjang ruas lengan (piksel figur)
    static V3 hO, hX, hY, hZ; static bool hHead; static double stub; // kerangka kepala (ruang kamera) untuk pipi, janggut, iris
    static V3 tO, tU, tV, tN; static bool hText;                     // bidang tulisan POLISI

    // ------------------------------------------------------------ kain & kulit yang bersih (bukan kain busuk zombie)
    static double Crease(double a, double b, double c) { double wp = Ns(a * 1.7, b * 1.7, c * 1.7 + 7) * 1.5; return Sm(0, 0.36, Math.Abs(Ns(a * 1.3 + wp * 0.6, b * 1.3, c * 3.6 + wp) - 0.5)); }
    static double HBump(ref Pr q, double a, double b, double c)
    {
        switch (q.mat)
        {
            case TOP: case TOP2: case TOP3: case PANTS:
                {
                    return Crease(a, b, c) * 0.75 + Ns(a * 2.6 + 9, b * 2.6, c * 6.5) * 0.75 + Ns(a * 6 + 3, b * 6, c * 12) * 0.22 + Ns(a * 55, b * 55, c * 55) * 0.10; // lipatan tipis + tenunan
                }
            case VEST: return Ns(a * 5, b * 5, c * 5) * 0.35 + Ns(a * 50, b * 50, c * 50) * 0.10;
            case HAIR: return Ns(a * 30, b * 30, c * 3) * 1.2 + Ns(a * 13, b * 13, c * 2) * 1.0;
            case SHOE: case LEATHER: case GEAR: return Fb(a * 9, b * 9, c * 9) * 0.25;
            case SKIN: return Fb(a * 8, b * 8, c * 8) * 0.10;
        }
        return 0;
    }

    // huruf 5 x 7: P O L I S I
    static readonly string[][] Font = {
        new[] { "11110", "10001", "10001", "11110", "10000", "10000", "10000" }, new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
        new[] { "10000", "10000", "10000", "10000", "10000", "10000", "11111" }, new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
        new[] { "01111", "10000", "10000", "01110", "00001", "00001", "11110" }, new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" } };
    static bool Glyph(int k, int x, int y) { return k >= 0 && k < 6 && x >= 0 && x < 5 && y >= 0 && y < 7 && Font[k][y][x] == '1'; }

    static void Camo(double[] o, int[] k, double a, double b, double c, double t) // loreng 4 warna
    {
        double v = Fb(a * 3.4 + 5, b * 3.4, c * 2.6), u = Fb(a * 3.8 + 55, b * 3.8, c * 3.0), w = Fb(a * 4.6 + 91, b * 4.6, c * 3.6);
        Mix(o, k[0] * 1.32 * t + 6, k[1] * 1.26 * t + 5, k[2] * 1.24 * t + 4, Sm(0.55, 0.57, u)); Mix(o, k[0] * 0.66 * t + 10, k[1] * 0.54 * t + 4, k[2] * 0.46 * t, Sm(0.55, 0.57, v)); Mix(o, k[0] * 0.34 * t, k[1] * 0.36 * t, k[2] * 0.34 * t, Sm(0.60, 0.62, w));
    }
    static void HAlbedo(HSpec s, ref Pr q, double x, double y, double z, double[] o, out double gloss, out double em, out double sss)
    {
        double a, b, c; Local(ref q, x, y, z, out a, out b, out c); em = 0; sss = 0; gloss = 0.05;
        double n1 = Fb(a * 3 + 11, b * 3, c * 3), n3 = Ns(a * 55, b * 55, c * 55), t = 0.92 + 0.14 * n1;
        switch (q.mat)
        {
            case TOP: case TOP2: case TOP3: case PANTS:
                {
                    int[] k = q.mat == TOP ? s.topC : q.mat == TOP2 ? s.top2 : q.mat == TOP3 ? s.top3 : s.pants; t = (0.70 + 0.10 * n1 + 0.10 * (n3 - 0.5)) * (0.90 + 0.10 * Crease(a, b, c)); Set(o, k[0] * t, k[1] * t, k[2] * t);
                    if (q.mat == TOP && s.pat == 1) Mix(o, s.top2[0] * t, s.top2[1] * t, s.top2[2] * t, Sm(0.0, 0.2, Math.Sin(y * 30)));
                    if (q.mat == TOP && s.pat == 2)
                    {
                        double w = Sm(-0.1, 0.1, Math.Sin(y * 25)), v = Sm(-0.1, 0.1, Math.Sin(x * 30)); Mix(o, s.top2[0] * t, s.top2[1] * t, s.top2[2] * t, (w + v) * 0.40);
                        double li = Sm(0.95, 0.99, Math.Sin(y * 25 + 1.6)) + Sm(0.95, 0.99, Math.Sin(x * 30 + 1.6)); Mix(o, 170, 160, 140, C1(li) * 0.45);
                    }
                    if (s.pat == 3 && (q.mat == TOP || q.mat == PANTS)) Camo(o, k, a, b, c, t);
                    if (q.mat == PANTS && s.bottom == "jeans") { double th = Ns(a * 70 + c * 70, b * 70, c * 70); Mix(o, k[0] * 1.05 + 14, k[1] * 1.05 + 16, k[2] * 1.0 + 16, 0.45 * Sm(0.45, 0.75, n1) + 0.12 * th); }
                    Mix(o, 62, 52, 40, 0.30 * Sm(0.52, 0.76, Fb(a * 2.6 + 31, b * 2.6, c * 2.6)) + (q.mat == PANTS ? 0.35 * (1 - Sm(0.15, 0.75, y)) : 0)); // debu pengungsian
                    if (q.mat == TOP3 && s.hijab) gloss = 0.12; return;
                }
            case VEST:
                {
                    Set(o, s.vestC[0] * t, s.vestC[1] * t, s.vestC[2] * t); if (n3 > 0.62) Mix(o, 0, 0, 0, 0.10); gloss = 0.08; if (!hText) return;
                    var d = V(x, y, z) - tO; double u = d.Dot(tU), v = d.Dot(tV);
                    if (d.Dot(tN) > -0.42) { int ix = (int)Math.Floor(u / 0.0215 + 17.5), iy = (int)Math.Floor(-v / 0.0250 + 3.5); if (ix >= 0 && ix < 36 && Glyph(ix / 6, ix % 6, iy)) { Set(o, 240, 242, 244); gloss = 0.2; } }
                    if (v < -0.30 && v > -0.385) { Set(o, 236, 206, 58); gloss = 0.25; } else if (v <= -0.385 && v > -0.435) { Set(o, 214, 220, 224); gloss = 0.5; } // pita reflektif
                    return;
                }
            case SHOE: Set(o, s.shoe[0] * t, s.shoe[1] * t, s.shoe[2] * t); gloss = 0.35; return;
            case SOLE: Set(o, s.sole[0], s.sole[1], s.sole[2]); gloss = 0.1; return;
            case LEATHER: Set(o, s.belt[0] * t, s.belt[1] * t, s.belt[2] * t); gloss = 0.4; return;
            case GEAR: Set(o, s.gear[0] * t, s.gear[1] * t, s.gear[2] * t); gloss = 0.2; return;
            case PEAK: Set(o, 14, 15, 20); gloss = 1.3; return;
            case DARK: Set(o, 30, 22, 20); return;
            case GLASS: Set(o, 26, 28, 34); gloss = 1.2; return;
            case HELM: Set(o, s.top3[0] * t, s.top3[1] * t, s.top3[2] * t); if (s.pat == 3 && hHead) { var hd = V(x, y, z) - hO; Camo(o, s.top3, hd.Dot(hX) * 1.5 + s.seed, hd.Dot(hZ) * 1.5, hd.Dot(hY) * 1.5, t); } gloss = 0.12; return;
            case METAL: Set(o, 176, 178, 184); gloss = 1.1; return;
            case RED: Set(o, 196, 34, 30); gloss = 0.15; return;
            case CAPC: t = 0.78 + 0.14 * n1 + 0.10 * (n3 - 0.5); Set(o, s.capC[0] * t, s.capC[1] * t, s.capC[2] * t); gloss = 0.08; return;
            case BAND: // kain kasa: anyaman halus, noda darah merembes
                { t = 0.86 + 0.10 * n3; Set(o, 226 * t, 220 * t, 206 * t); double bl = Fb(x * 3.1 + s.seed * 1.7, y * 3.1 + 3, z * 3.1); Mix(o, 150, 22, 18, 0.92 * Sm(0.55, 0.64, bl)); Mix(o, 96, 10, 10, 0.75 * Sm(0.64, 0.72, bl)); gloss = 0.05; return; }
            case GOLD: Set(o, 232, 186, 66); gloss = 1.2; return;
            case HAIR: t = 0.65 + 0.8 * Ns(a * 30, b * 30, c * 3); Set(o, s.hairC[0] * t, s.hairC[1] * t, s.hairC[2] * t); gloss = 0.35; return;
            case LIP: t = s.fem ? 0.82 : 0.74; Set(o, s.lip[0] * t, s.lip[1] * t, s.lip[2] * t); gloss = 0.25; sss = 0.3; return;
            case GUM: Set(o, 46, 18, 18); gloss = 0.2; return;
            case EYE:
                {
                    Set(o, 236, 232, 226); gloss = 0.8; double g = (V(x, y, z) - V(q.ax, q.ay, q.az)).N.Dot((hX.N + V(0, 0, 0.30)).N);
                    if (g > 0.80) Set(o, 74, 46, 28); if (g > 0.925) Set(o, 12, 9, 9); return;
                }
        }
        // kulit
        t = 0.80 + 0.12 * n1; Set(o, s.skin[0] * t, s.skin[1] * t, s.skin[2] * t); gloss = 0.16; sss = 0.45; if (!hHead) return;
        var e = V(x, y, z) - hO; double lx = e.Dot(hX), ly = e.Dot(hY), lz = e.Dot(hZ), az = Math.Abs(lz) - 0.14;
        double ck = Math.Exp(-((ly + 0.03) * (ly + 0.03) + az * az) / 0.006) * Sm(0.1, 0.2, lx); Mix(o, s.skin[0] * 0.88, s.skin[1] * 0.62, s.skin[2] * 0.58, ck * (s.fem ? 0.55 : 0.32)); // pipi merona
        double nt = Math.Exp(-((ly + 0.02) * (ly + 0.02) + lz * lz) / 0.003) * Sm(0.28, 0.36, lx); Mix(o, s.skin[0] * 0.86, s.skin[1] * 0.66, s.skin[2] * 0.62, nt * 0.35);
        if (!s.fem) Mix(o, s.hairC[0] * 1.1, s.hairC[1] * 1.1, s.hairC[2] * 1.1, Sm(-0.10, -0.16, ly) * Sm(-0.02, 0.06, lx) * stub);
    }

    // ------------------------------------------------------------ rakit
    static readonly V3 Pel = new V3(0, 2.06, 0); const double HSw = 0.58;
    static Func<V3, V3> Up(V3 P, double lean) { return l => P + BossHD.Rot(l, lean, 0, 0); }

    // gelang di sekeliling badan (kerah, sabuk, karet jaket); bagian dengan cos(sudut) > gap dibiarkan terbuka
    static void Ring(Model m, Func<V3, V3> up, double y0, double tilt, double rx, double rz, double r, int mat, double cx, double gap)
    {
        const int n = 18; for (int i = 0; i < n; i++)
        {
            double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n; if (Math.Cos((a0 + a1) / 2) > gap) continue;
            m.Cap(up(V(cx + rx * Math.Cos(a0), y0 - tilt * Math.Cos(a0), rz * Math.Sin(a0))), up(V(cx + rx * Math.Cos(a1), y0 - tilt * Math.Cos(a1), rz * Math.Sin(a1))), r, r, mat, 0.03);
        }
    }

    static void Gauze(Model m, Func<V3, V3> up, double f) // perban melilit dada & satu bahu
    {
        m.Layer(9); for (int i = 0; i < 4; i++) Ring(m, up, 0.52 + i * 0.115, (i % 2 == 0 ? 0.03 : -0.02), 0.395 * f, 0.485 * f, 0.066, BAND, 0.0, 2);
        m.Cap(up(V(0.33, 0.92, 0.10)), up(V(0.10, 1.36, 0.34)), 0.085, 0.080, BAND, 0.02); m.Cap(up(V(0.10, 1.36, 0.34)), up(V(-0.32, 0.95, 0.22)), 0.080, 0.085, BAND, 0.02);
    }
    // sabuk peluru M60 menyilang dari bahu ke pinggang seberang: pita penyambung + peluru kuningan berjajar. r = jari-jari permukaan dada
    static void AmmoBelt(Model m, Func<V3, V3> up, bool back, double r, int side)
    {
        const int n = 19; double bx = back ? -1 : 1; m.Layer(9);
        Func<double, V3> at = t => { double z = side * (0.34 - 0.74 * t), y = 1.27 - 1.06 * t + 0.03 * Math.Sin(t * 3.1416), e = z / 0.60; return V(bx * ((r - 0.10 * t * (1 - t)) * Math.Sqrt(Math.Max(0.12, 1 - e * e))), y, z); };
        for (int i = 0; i < n; i++)
        {
            double t = (i + 0.5) / n; V3 a = at(t), d = at(t + 0.02) - at(t - 0.02); double q = Math.Sqrt(d.y * d.y + d.z * d.z); var w = V(0, -d.z / q, d.y / q); // lintang sabuk
            m.Cap(up(at(t - 0.5 / n)), up(at(t + 0.5 / n)), 0.040, 0.040, LEATHER, 0.01);
            var o = V(bx * 0.030, 0, 0); m.Cap(up(a + o + w * -0.075), up(a + o + w * 0.040), 0.026, 0.026, GOLD, 0.004); m.Cap(up(a + o + w * 0.040), up(a + o + w * 0.088), 0.019, 0.007, RED, 0.004); // selongsong & ujung peluru
        }
    }
    static double sgn(bool back) { return back ? -1 : 1; }
    static void HTorso(Model m, HSpec s, bool back, bool mirror) // mirror = tulisan dibalik, dipakai saat tokoh menghadap kiri (gambar dicerminkan)
    {
        var up = Up(Pel, 2); var zz = V(0, 0, 1); double f = s.fem ? 0.90 : 1, ft = s.fat, SW = HSw * (s.fem ? 0.88 : 1) * s.sh; string w = s.wear;
        m.Layer(0); m.Cap(up(V(-0.03, 1.15, 0)), up(V(0.06, 1.62, 0)), 0.165 * f, 0.145 * f, SKIN, 0.08); // leher
        Action<int, int, double, double, double> cloth = (lay, mat, g, hem, wide) =>
        {
            m.Layer(lay); m.Cap(up(V(0.00, 0.66, 0)), up(V(0.02, 1.04, 0)), 0.345 * f + g + ft * 0.10, 0.345 * f + g, mat, 0.14, 0, 0, 1.40, zz);
            m.Cap(up(V(0.00, -hem - 0.15, 0)), up(V(0.01, 0.58, 0)), 0.335 * (s.fem ? 0.97 : 1) + g + wide, 0.315 * f + g, mat, 0.16, 0, 0, 1.26, zz);
            if (ft > 0) m.Cap(up(V(0.06 + 0.16 * ft, 0.22, 0)), up(V(0.05 + 0.10 * ft, 0.55, 0)), 0.34 + 0.22 * ft + g, 0.33 + 0.14 * ft + g, mat, 0.16, 0, 0, 1.15, zz);
            if (s.fem) foreach (int q in new[] { 1, -1 }) m.Ball(up(V(0.22, 0.86, q * 0.17)), 0.155 + g, mat, 0.14);
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(-0.05, 1.30, q * 0.10)), up(V(0.00, 1.17, q * SW * 0.84)), 0.135 + g, 0.130 + g, mat, 0.20);
            m.Carve(Pel + V(0, -hem - 8, 0), 8, 0.015, 1 << lay); // tepi bawah rata
        };
        if (w == "police")
        {
            cloth(1, TOP, 0.035, -0.10, 0); m.Layer(1); Ring(m, up, 1.45, 0.06, 0.165, 0.175, 0.045, TOP, 0.02, 0.80);
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.17, 1.43, q * 0.06)), up(V(0.30, 1.30, q * 0.14)), 0.036, 0.030, TOP, 0.02, 0, 0, 1.9, zz);
            m.Layer(9); m.Cap(up(V(0.22, 1.38, 0)), up(V(0.37, 1.14, 0)), 0.036, 0.034, DARK, 0.01); // dasi
            if (s.novest) { m.Layer(9); for (double yy = 0.25; yy < 1.0; yy += 0.20) m.Ball(up(V(0.405, yy, 0.05)), 0.016, GOLD, 0.01); Ring(m, up, 0.12, 0, 0.375, 0.475, 0.050, LEATHER, 0.0, 2); if (!back) m.Cap(up(V(0.425, 0.12, -0.03)), up(V(0.425, 0.12, 0.03)), 0.052, 0.052, GOLD, 0.01); foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.00, 1.335, q * 0.34)), up(V(0.00, 1.285, q * 0.50)), 0.030, 0.030, GOLD, 0.01, 0, 0, 2.2, V(1, 0, 0)); if ((s.band & 4) != 0) Gauze(m, up, f); return; }
            // rompi: badan + tali bahu
            m.Layer(3); m.Cap(up(V(0.00, 0.50, 0)), up(V(0.02, 0.98, 0)), 0.458, 0.442, VEST, 0.06, 0, 0, 1.25, zz);
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.28, 1.08, q * 0.28)), up(V(-0.30, 1.14, q * 0.30)), 0.135, 0.135, VEST, 0.07, 0, 0, 1.5, zz);
            m.Carve(up(V(0.30, 1.40, 0)), 0.24, 0.03, 8); m.Carve(Pel + V(0, 0.20 - 8, 0), 8, 0.015, 8); m.Layer(9);
            if (!back)
            {
                for (int i = 0; i < 3; i++)
                {
                    double z0 = -0.02 + i * 0.17, cx = 0.495 - 0.10 * Math.Abs(z0); m.Cap(up(V(cx, 0.30, z0)), up(V(cx, 0.42, z0)), 0.066, 0.066, GEAR, 0.02); // kantong magasin
                    m.Cap(up(V(cx + 0.055, 0.435, z0 - 0.04)), up(V(cx + 0.055, 0.435, z0 + 0.04)), 0.020, 0.020, METAL, 0.01);
                }
                m.Cap(up(V(0.425, 1.00, 0.30)), up(V(0.415, 1.13, 0.30)), 0.055, 0.055, GEAR, 0.01); m.Cap(up(V(0.39, 1.13, 0.32)), up(V(0.36, 1.36, 0.34)), 0.014, 0.012, GEAR, 0.01); // radio
                m.Cap(up(V(0.475, 1.02, -0.17)), up(V(0.475, 1.08, -0.17)), 0.052, 0.045, GOLD, 0.01); // lencana
            }
            // sabuk dinas: gesper, sarung pistol, kantong
            Ring(m, up, 0.12, 0, 0.375, 0.475, 0.050, LEATHER, 0.0, 2); if (!back) m.Cap(up(V(0.425, 0.12, -0.03)), up(V(0.425, 0.12, 0.03)), 0.052, 0.052, GOLD, 0.01);
            m.Cap(up(V(0.02, 0.10, 0.52)), up(V(0.00, -0.18, 0.53)), 0.085, 0.060, LEATHER, 0.03, 0, 0, 1.3, V(1, 0, 0)); m.Cap(up(V(-0.03, 0.17, 0.53)), up(V(-0.06, 0.20, 0.53)), 0.045, 0.045, GEAR, 0.02);
            m.Cap(up(V(0.26, 0.08, 0.40)), up(V(0.26, 0.00, 0.40)), 0.070, 0.070, LEATHER, 0.02);
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.00, 1.335, q * 0.34)), up(V(0.00, 1.285, q * 0.50)), 0.030, 0.030, GOLD, 0.01, 0, 0, 2.2, V(1, 0, 0)); // pangkat
            double sd = back ? -1 : 1; var ct = up(V(sd * 0.46, back ? 0.74 : 0.80, back ? 0.20 : 0.06)); tO = m.View(ct); tU = (m.View(ct + V(0, 0, -sd)) - tO).N; tV = (m.View(ct + V(0, 1, 0)) - tO).N; tN = (m.View(ct + V(sd, 0, 0)) - tO).N; if (mirror) tU = tU * -1; hText = true;
            return;
        }
        if (w == "army") // seragam loreng, rompi pelat + kantong magasin, sabuk, radio
        {
            cloth(1, TOP, 0.040, 0.02, 0); m.Layer(1); Ring(m, up, 1.45, 0.06, 0.165, 0.175, 0.048, TOP, 0.02, 2);
            if (s.novest)
            {   // tanpa rompi: kaus loreng, tali bahu, sabuk & kantong peluru besar
                foreach (int q in new[] { 1, -1 }) { m.Layer(9); m.Cap(up(V(sgn(back) * 0.40, 0.14, q * 0.26)), up(V(sgn(back) * 0.33, 1.16, q * 0.24)), 0.030, 0.030, GEAR, 0.01, 0, 0, 1.3, zz); }
                Ring(m, up, 0.10, 0, 0.385, 0.465, 0.052, LEATHER, 0.0, 2); m.Cap(up(V(0.20, 0.06, 0.44)), up(V(0.20, -0.10, 0.44)), 0.095, 0.085, VEST, 0.02); m.Cap(up(V(-0.14, 0.05, 0.47)), up(V(-0.14, -0.12, 0.47)), 0.095, 0.085, GEAR, 0.02);
                if (s.belts) { AmmoBelt(m, up, back, 0.452, 1); AmmoBelt(m, up, back, 0.470, -1); } return;
            }
            m.Layer(3); m.Cap(up(V(0.00, 0.50, 0)), up(V(0.02, 0.96, 0)), 0.452, 0.440, VEST, 0.06, 0, 0, 1.20, zz); foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.28, 1.08, q * 0.25)), up(V(-0.30, 1.14, q * 0.26)), 0.115, 0.115, VEST, 0.07, 0, 0, 1.4, zz);
            m.Cap(up(V(sgn(back) * 0.40, 0.56, 0)), up(V(sgn(back) * 0.40, 0.98, 0)), 0.13, 0.13, VEST, 0.04, 0, 0, 1.9, zz); m.Carve(up(V(0.30, 1.42, 0)), 0.22, 0.03, 8); m.Carve(Pel + V(0, 0.22 - 8, 0), 8, 0.015, 8); m.Layer(9);
            if (!back)
            {
                for (int i = 0; i < 4; i++) { double z0 = -0.17 + i * 0.145, cx = 0.535 - 0.28 * z0 * z0; m.Cap(up(V(cx, 0.34, z0)), up(V(cx, 0.52, z0)), 0.066, 0.066, VEST, 0.02); m.Cap(up(V(cx + 0.02, 0.50, z0)), up(V(cx + 0.02, 0.56, z0)), 0.048, 0.044, GEAR, 0.01); }
                m.Cap(up(V(0.43, 0.94, 0.30)), up(V(0.42, 1.10, 0.30)), 0.055, 0.055, GEAR, 0.01); m.Cap(up(V(0.42, 1.10, 0.32)), up(V(0.38, 1.40, 0.35)), 0.014, 0.012, GEAR, 0.01);
                m.Cap(up(V(0.535, 0.80, -0.06)), up(V(0.535, 0.80, 0.08)), 0.034, 0.034, TOP3, 0.01); m.Cap(up(V(0.30, 1.24, -0.24)), up(V(0.46, 0.98, -0.24)), 0.030, 0.030, GEAR, 0.01);
            }
            else { m.Cap(up(V(-0.56, 0.48, 0)), up(V(-0.55, 0.96, 0)), 0.155, 0.140, GEAR, 0.05, 0, 0, 1.5, zz); m.Cap(up(V(-0.68, 0.42, -0.14)), up(V(-0.68, 0.42, 0.14)), 0.085, 0.085, GEAR, 0.03); } // ransel serbu
            Ring(m, up, 0.10, 0, 0.385, 0.485, 0.048, LEATHER, 0.0, 2); m.Cap(up(V(0.18, 0.05, 0.47)), up(V(0.18, -0.06, 0.47)), 0.080, 0.075, VEST, 0.02); m.Cap(up(V(-0.16, 0.04, 0.48)), up(V(-0.16, -0.10, 0.48)), 0.085, 0.075, GEAR, 0.02);
            if (s.belts && !back) AmmoBelt(m, up, false, 0.600, 1);
            return;
        }
        if (w == "shirt" || w == "polo")
        {
            cloth(1, TOP, 0.050, 0.14, 0.03); m.Layer(1); Ring(m, up, 1.46, 0.06, 0.168, 0.178, 0.046, TOP, 0.02, 0.80);
            if (!back)
            {
                foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.17, 1.44, q * 0.06)), up(V(0.31, 1.30, q * 0.15)), 0.038, 0.030, TOP, 0.02, 0, 0, 1.9, zz);
                m.Carve(up(V(0.34, 1.46, 0)), 0.13, 0.02, 2);
                double yb = w == "polo" ? 0.95 : -0.02; m.Cap(up(V(0.385 + 0.2 * ft, yb, 0)), up(V(0.375, 1.08, 0)), 0.030, 0.030, TOP, 0.02, 0, 0, 1.8, zz); // lajur kancing
                if (w == "shirt") m.Cap(up(V(0.36, 0.86, 0.24)), up(V(0.365, 0.96, 0.24)), 0.07, 0.07, TOP, 0.02, 0, 0, 1.3, zz); // saku dada
                m.Layer(9); for (double yy = yb + 0.06; yy < 1.12; yy += 0.20) m.Ball(up(V(0.425 + (yy < 0.6 ? 0.24 * ft : 0), yy, 0.0)), 0.017, TOP2, 0.01);
            }
        }
        else if (w == "jacket" || w == "cardigan") // terbuka di depan, kaos di dalam
        {
            bool jk = w == "jacket"; cloth(1, TOP2, 0.025, 0.10, 0); cloth(3, TOP, 0.080, jk ? 0.08 : 0.30, jk ? 0.0 : 0.04);
            if (!back) for (int i = 0; i < 10; i++) m.Carve(up(V(0.64, -0.42 + i * 0.20, 0.0)), 0.335, 0.02, 8);
            m.Layer(3);
            if (jk)
            {
                Ring(m, up, 1.46, 0.07, 0.19, 0.20, 0.062, TOP, 0.01, 0.72); Ring(m, up, 0.00, 0, 0.40, 0.50, 0.050, TOP3, 0, back ? 2 : 0.86);
                m.Layer(9); if (!back) foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.385, 0.06, q * 0.245)), up(V(0.375, 1.02, q * 0.250)), 0.014, 0.014, METAL, 0.01); // ritsleting
            }
            else Ring(m, up, 1.43, 0.08, 0.19, 0.21, 0.045, TOP, 0.00, 0.60);
        }
        else if (w == "coat") // jas putih panjang terbuka, baju bedah di dalam, stetoskop, saku & tanda palang merah
        {
            cloth(1, TOP2, 0.025, 0.10, 0); cloth(3, TOP, 0.075, 0.62, 0.05); if (!back) for (int i = 0; i < 13; i++) m.Carve(up(V(0.66, -0.98 + i * 0.20, 0.0)), 0.335, 0.02, 8);
            m.Layer(3); Ring(m, up, 1.45, 0.07, 0.19, 0.205, 0.046, TOP, 0.00, 0.62);
            if (!back) foreach (int q in new[] { 1, -1 }) { m.Cap(up(V(0.20, 1.40, q * 0.13)), up(V(0.40, 1.06, q * 0.235)), 0.050, 0.030, TOP, 0.02, 0, 0, 1.9, zz); m.Cap(up(V(0.37, 0.10, q * 0.36)), up(V(0.37, 0.22, q * 0.36)), 0.085, 0.085, TOP, 0.02, 0, 0, 1.2, zz); } // kerah lidah & saku
            m.Layer(9);
            if (!back)
            {
                var st = new[] { V(-0.10, 1.47, 0.20), V(0.16, 1.40, 0.22), V(0.38, 1.12, 0.19), V(0.46, 0.84, 0.15) }; for (int i = 0; i < 3; i++) m.Cap(up(st[i]), up(st[i + 1]), 0.018, 0.018, GEAR, 0.01);
                st = new[] { V(-0.10, 1.47, -0.20), V(0.16, 1.40, -0.22), V(0.39, 1.12, -0.17), V(0.47, 0.92, -0.10) }; for (int i = 0; i < 3; i++) m.Cap(up(st[i]), up(st[i + 1]), 0.018, 0.018, GEAR, 0.01);
                m.Cap(up(V(0.455, 0.80, 0.15)), up(V(0.485, 0.80, 0.15)), 0.050, 0.050, METAL, 0.01); // stetoskop
                m.Cap(up(V(0.415, 0.86, 0.31)), up(V(0.415, 0.95, 0.31)), 0.050, 0.050, TOP2, 0.01, 0, 0, 1.3, zz); m.Cap(up(V(0.445, 0.905, 0.285)), up(V(0.445, 0.905, 0.335)), 0.014, 0.014, RED, 0.005); m.Cap(up(V(0.445, 0.88, 0.31)), up(V(0.445, 0.93, 0.31)), 0.014, 0.014, RED, 0.005); // kartu nama berpalang merah
            }
        }
        else if (w == "scrubs") // seragam perawat: leher V, lengan pendek, saku, pita palang merah
        {
            cloth(1, TOP, 0.045, 0.24, 0.05); m.Layer(1); if (!back) m.Carve(up(V(0.37, 1.44, 0)), 0.17, 0.02, 2); Ring(m, up, 1.42, 0.10, 0.185, 0.20, 0.030, TOP2, 0.02, 0.60);
            if (!back)
            {
                m.Layer(1); m.Cap(up(V(0.375, 0.86, 0.22)), up(V(0.38, 0.97, 0.22)), 0.072, 0.072, TOP, 0.02, 0, 0, 1.3, zz); m.Cap(up(V(0.40, 0.14, 0.24)), up(V(0.40, 0.26, 0.24)), 0.095, 0.095, TOP, 0.03, 0, 0, 1.3, zz); m.Layer(9);
                m.Cap(up(V(0.425, 0.915, 0.18)), up(V(0.425, 0.915, 0.26)), 0.017, 0.017, RED, 0.005); m.Cap(up(V(0.425, 0.875, 0.22)), up(V(0.425, 0.955, 0.22)), 0.017, 0.017, RED, 0.005); m.Cap(up(V(0.46, 0.30, 0.20)), up(V(0.45, 0.42, 0.18)), 0.012, 0.012, METAL, 0.005); // palang merah & gunting di saku
            }
        }
        else if (w == "hoodie")
        {
            cloth(3, TOP, 0.075, 0.06, 0.0); m.Layer(3); m.Cap(up(V(0.36, 0.22, -0.14)), up(V(0.36, 0.22, 0.14)), 0.095, 0.095, TOP, 0.06); m.Cap(up(V(-0.22, 1.42, -0.13)), up(V(-0.22, 1.42, 0.13)), 0.150, 0.150, TOP, 0.08);
            Ring(m, up, 1.46, 0.07, 0.18, 0.20, 0.068, TOP, 0.01, 2); Ring(m, up, 0.00, 0, 0.385, 0.485, 0.052, TOP, 0, 2);
            m.Layer(9); if (!back) foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.27, 1.22, q * 0.07)), up(V(0.42, 0.90 + q * 0.04, q * 0.08)), 0.014, 0.014, TOP2, 0.01);
        }
        else { cloth(1, TOP, 0.045, 0.50, 0.12); if (!back) { m.Layer(9); for (double yy = 0.55; yy < 1.0; yy += 0.15) m.Ball(up(V(0.40, yy, 0.0)), 0.016, TOP2, 0.01); } } // tunik
        if (s.hijab && (w == "coat" || w == "cardigan")) // ujung jilbab diselipkan ke dalam jas / kardigan
        { m.Layer(4); m.Cap(up(V(0.00, 1.62, 0)), up(V(0.03, 1.36, 0)), 0.245, 0.235, TOP3, 0.12, 0, 0, 1.05, zz); if (!back) m.Cap(up(V(0.16, 1.36, 0)), up(V(0.28, 0.98, 0)), 0.185, 0.150, TOP3, 0.10, 0, 0, 1.15, zz); }
        else if (s.hijab)
        {
            m.Carve(up(V(0, 0.76 + 3, 0)), 3, 0.02, 2); m.Layer(4); m.Cap(up(V(0.00, 1.62, 0)), up(V(0.03, 1.28, 0)), 0.245, 0.29, TOP3, 0.12, 0, 0, 1.05, zz); m.Cap(up(V(0.02, 1.30, 0)), up(V(0.03, 0.86, 0)), 0.28, 0.440, TOP3, 0.14, 0, 0, 1.26, zz); foreach (int q in new[] { 1, -1 }) m.Cap(up(V(-0.03, 1.32, q * 0.08)), up(V(0.00, 1.16, q * SW * 0.80)), 0.20, 0.205, TOP3, 0.16); m.Carve(up(V(0.1, 0.70 - 3, 0)), 3.0, 0.03, 16);
        }
        if (s.tie && !back) { m.Layer(9); m.Cap(up(V(0.24, 1.36, 0)), up(V(0.40, 1.16, 0)), 0.040, 0.034, TOP3, 0.01); m.Cap(up(V(0.415, 1.14, 0)), up(V(0.440, 0.48, 0.02)), 0.034, 0.062, TOP3, 0.01, 0, 0, 1.3, zz); }
        if (s.apron) { m.Layer(3); if (!back) { if (!s.hijab) m.Cap(up(V(0.20, 0.55, 0)), up(V(0.20, 1.02, 0)), 0.300, 0.235, CAPC, 0.04, 0, 0, 1.25, zz); m.Cap(up(V(0.16, -0.40, 0)), up(V(0.18, 0.55, 0)), 0.330, 0.310, CAPC, 0.06, 0, 0, 1.45, zz); m.Carve(Pel + V(0, -0.42 - 8, 0), 8, 0.015, 8); } m.Layer(9); if (!s.hijab) foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.36, 1.14, q * 0.18)), up(V(-0.08, 1.50, q * 0.19)), 0.020, 0.020, CAPC, 0.01); Ring(m, up, 0.48, 0, 0.385, 0.470, 0.022, CAPC, 0, 2); }
        if ((s.band & 4) != 0) Gauze(m, up, f);
        if (s.pack) // ransel
        {
            m.Layer(3); m.Cap(up(V(-0.52, 0.42, 0)), up(V(-0.50, 1.00, 0)), 0.22, 0.20, LEATHER, 0.06, 0, 0, 1.45, zz); m.Layer(9);
            foreach (int q in new[] { 1, -1 }) { var pt = new[] { V(-0.34, 1.34, q * 0.26), V(0.00, 1.50, q * 0.27), V(0.28, 1.32, q * 0.27), V(0.43, 1.02, q * 0.28), V(0.45, 0.60, q * 0.33) }; for (int i = 0; i < (back ? 2 : 4); i++) m.Cap(up(pt[i]), up(pt[i + 1]), 0.040, 0.040, LEATHER, 0.02, 0, 0, 1.6, zz); } // tali ransel
        }
    }

    static void HHead(Model m, HSpec s, int face) // face 0 biasa, 1 bicara, 2 berkedip
    {
        const double HS = 1.12; var ho = Pel + V(0.09, 1.76, 0); Func<V3, V3> hp = l => ho + l * HS; var hz = V(0, 0, 1); double f = s.fem ? 0.93 : 1, jd = face == 1 ? 0.034 : 0;
        hO = m.View(ho); hX = (m.View(ho + V(1, 0, 0)) - hO) * (1 / HS); hY = (m.View(ho + V(0, 1, 0)) - hO) * (1 / HS); hZ = (m.View(ho + V(0, 0, 1)) - hO) * (1 / HS); hHead = true; stub = s.fem ? 0 : s.beard ? 0.85 : 0.16;
        m.Layer(0); m.Cap(hp(V(-0.10, 0.13, 0)), hp(V(0.07, 0.15, 0)), 0.252 * HS, 0.235 * HS, SKIN, 0.08, 0, 0, 0.86, hz);
        m.Cap(hp(V(0.08, 0.00, 0)), hp(V(0.19, -0.07, 0)), 0.170 * HS * f, 0.125 * HS * f, SKIN, 0.09); m.Ball(hp(V(0.225, -0.200 - jd, 0)), 0.066 * HS * f, SKIN, 0.07); // wajah & dagu
        double br = (s.fem ? 0.046 : 0.054) * HS; m.Cap(hp(V(0.235, 0.105, -0.09)), hp(V(0.235, 0.105, 0.09)), br, br, SKIN, 0.06);
        m.Cap(hp(V(0.285, 0.070, 0)), hp(V(0.345, -0.020, 0)), 0.020 * HS, 0.034 * HS * f, SKIN, 0.035); // hidung
        m.Cap(hp(V(0.0, -0.02, 0)), hp(V(-0.06, -0.26, 0)), 0.150 * HS * f, 0.13 * HS * f, SKIN, 0.08);
        foreach (int q in new[] { 1, -1 })
        {
            m.Cap(hp(V(0.00, -0.07, q * 0.135 * f)), hp(V(0.19, -0.185 - jd, q * 0.05)), 0.060 * HS, 0.054 * HS, SKIN, 0.12); m.Ball(hp(V(0.185, -0.015, q * 0.115 * f)), 0.076 * HS, SKIN, 0.09); m.Ball(hp(V(0.135, -0.095, q * 0.090 * f)), 0.092 * HS, SKIN, 0.10); m.Ball(hp(V(0.325, -0.030, q * 0.030)), 0.020 * HS, SKIN, 0.02);
            if (!s.hijab) m.Cap(hp(V(-0.03, 0.090, q * 0.212)), hp(V(-0.045, 0.005, q * 0.208)), 0.040 * HS, 0.027 * HS, SKIN, 0.02, 0, 0, 0.6, hz);
            m.Carve(hp(V(0.318, 0.042, q * 0.095)), 0.052 * HS, 0.03, 1);
        }
        m.Layer(9);
        foreach (int q in new[] { 1, -1 })
        {
            m.Ball(hp(V(0.250, 0.036, q * 0.092)), 0.044 * HS, face == 2 ? SKIN : EYE, 0.01); double ly = face == 2 ? 0.022 : 0.072;
            m.Cap(hp(V(0.286, ly, q * 0.055)), hp(V(0.268, ly - 0.004, q * 0.125)), (s.fem ? 0.011 : 0.008) * HS, 0.006 * HS, DARK, 0.005);   // bulu mata
            { double bw = (s.fem ? 0.011 : 0.016) * HS; var b1 = hp(V(0.304, 0.128, q * 0.095)); m.Cap(hp(V(0.308, s.wear == "police" ? 0.114 : 0.134, q * 0.040)), b1, bw, bw, DARK, 0.005); m.Cap(b1, hp(V(0.272, 0.108, q * 0.150)), bw, bw * 0.5, DARK, 0.005); } // alis
            if (!s.glasses) continue;
            int side = q; Func<double, V3> g = t => hp(V(0.325 - 0.03 * Math.Abs(Math.Sin(t)), 0.035 + 0.058 * Math.Sin(t), side * 0.096 + 0.066 * Math.Cos(t))); const int n = 12;
            for (int i = 0; i < n; i++) m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.010, 0.010, GLASS, 0.004); m.Cap(hp(V(0.31, 0.05, q * 0.16)), hp(V(-0.02, 0.07, q * 0.222)), 0.010, 0.010, GLASS, 0.004);
        }
        if (s.glasses) m.Cap(hp(V(0.345, 0.05, -0.03)), hp(V(0.345, 0.05, 0.03)), 0.009, 0.009, GLASS, 0.004);
        // bibir
        double gx = face == 1 ? 0.272 : 0.10; m.Cap(hp(V(gx, -0.128, -0.026)), hp(V(gx, -0.128, 0.026)), 0.027 * HS, 0.027 * HS, GUM, 0.01);
        m.Cap(hp(V(0.292, -0.100, -0.036)), hp(V(0.292, -0.100, 0.036)), 0.015 * HS, 0.015 * HS, LIP, 0.01); m.Cap(hp(V(0.284, -0.126 - jd * 0.9, -0.030)), hp(V(0.284, -0.126 - jd * 0.9, 0.030)), 0.018 * HS, 0.018 * HS, LIP, 0.01);
        if (s.stache) foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.318, -0.072, q * 0.008)), hp(V(0.272, -0.100, q * 0.075)), 0.022 * HS, 0.012 * HS, HAIR, 0.01);
        if (s.beard)
        {
            m.Layer(4); m.Cap(hp(V(0.215, -0.215 - jd, -0.03)), hp(V(0.215, -0.215 - jd, 0.03)), 0.075 * HS, 0.075 * HS, HAIR, 0.04);
            foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.02, -0.06, q * 0.165)), hp(V(0.18, -0.20 - jd, q * 0.07)), 0.045 * HS, 0.055 * HS, HAIR, 0.05);
        }
        // penutup kepala
        if (s.hijab)
        {
            m.Layer(4); m.Cap(hp(V(-0.12, 0.13, 0)), hp(V(0.05, 0.16, 0)), 0.300 * HS, 0.272 * HS, TOP3, 0.08, 0, 0, 0.88, hz); m.Cap(hp(V(-0.08, 0.06, 0)), hp(V(-0.02, -0.24, 0)), 0.275 * HS, 0.220 * HS, TOP3, 0.10, 0, 0, 0.92, hz);
            m.Cap(hp(V(0.08, -0.20, 0)), hp(V(0.06, -0.26, 0)), 0.190 * HS, 0.20 * HS, TOP3, 0.08); m.Carve(hp(V(0.40, 0.020, 0)), 0.245 * HS, 0.02, 16); m.Carve(hp(V(0.37, -0.085, 0)), 0.185 * HS, 0.02, 16); return;
        }
        if ((s.band & 1) != 0) // perban melilit dahi, sedikit miring, ujungnya terikat di belakang
        {
            Hair(m, s, new ZPose(), hp, hz, new Random(s.seed * 31 + 7), HS); m.Layer(9); const int n = 18;
            for (int k = 0; k < 3; k++) for (int i = 0; i < n; i++) { Func<double, V3> g = a => hp(V(-0.01 + 0.306 * Math.Cos(a), 0.150 + k * 0.050 + 0.022 * Math.Sin(a + k * 1.3), 0.264 * Math.Sin(a))); m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.036 * HS, 0.036 * HS, BAND, 0.02); }
            m.Cap(hp(V(-0.28, 0.17, 0.05)), hp(V(-0.36, 0.02, 0.10)), 0.030, 0.018, BAND, 0.01); return;
        }
        if (s.bandana) // ikat kepala ala penembak senapan mesin: melilit dahi, simpul & dua ujung kain di belakang
        {
            Hair(m, s, new ZPose(), hp, hz, new Random(s.seed * 31 + 7), HS); m.Layer(9); const int n = 20;
            for (int k = 0; k < 2; k++) for (int i = 0; i < n; i++) { Func<double, V3> g = a => hp(V(-0.01 + 0.300 * Math.Cos(a), 0.172 + k * 0.046 + 0.026 * Math.Cos(a), 0.258 * Math.Sin(a))); m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.033 * HS, 0.033 * HS, CAPC, 0.02); }
            m.Ball(hp(V(-0.315, 0.165, 0.05)), 0.050 * HS, CAPC, 0.02); m.Cap(hp(V(-0.32, 0.16, 0.06)), hp(V(-0.44, -0.04, 0.12)), 0.032, 0.022, CAPC, 0.01, 0, 0, 1.6, hz); m.Cap(hp(V(-0.32, 0.15, 0.03)), hp(V(-0.36, -0.12, 0.04)), 0.030, 0.020, CAPC, 0.01, 0, 0, 1.6, hz); return;
        }
        if (s.hat == 1) // baret miring ke satu sisi dengan lencana
        {
            HCrop(m, hp, hz, HS); m.Layer(9); const int n = 20; for (int i = 0; i < n; i++) { Func<double, V3> g = a => hp(V(-0.02 + 0.268 * Math.Cos(a), 0.205, 0.238 * Math.Sin(a))); m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.026 * HS, 0.026 * HS, GEAR, 0.01); }
            m.Layer(5); m.Cap(hp(V(-0.07, 0.300, 0.02)), hp(V(0.05, 0.285, 0.09)), 0.315 * HS, 0.290 * HS, CAPC, 0.03, 0, 0, 0.42, V(-0.10, 1, 0.30)); m.Cap(hp(V(0.06, 0.26, 0.20)), hp(V(-0.04, 0.17, 0.27)), 0.125 * HS, 0.085 * HS, CAPC, 0.10);
            m.Layer(9); m.Cap(hp(V(0.262, 0.265, 0.10)), hp(V(0.262, 0.315, 0.10)), 0.034 * HS, 0.028 * HS, GOLD, 0.01); return;
        }
        if (s.hat == 2) // topi rimba loreng bertepi lebar
        {
            HCrop(m, hp, hz, HS); m.Layer(6); m.Cap(hp(V(-0.05, 0.24, 0)), hp(V(0.00, 0.37, 0)), 0.285 * HS, 0.240 * HS, HELM, 0.05, 0, 0, 0.95, hz); m.Carve(hp(V(0.02, 0.20 - 3, 0)), 3 * HS, 0.02, 64);
            m.Layer(7); m.Cap(hp(V(-0.06, 0.205, 0)), hp(V(0.04, 0.200, 0)), 0.430 * HS, 0.430 * HS, HELM, 0.02, 0, 0, 0.085, V(-0.10, 1, 0.04)); m.Layer(9); const int n = 18; for (int i = 0; i < n; i++) { Func<double, V3> g = a => hp(V(-0.02 + 0.285 * Math.Cos(a), 0.250, 0.258 * Math.Sin(a))); m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.020 * HS, 0.020 * HS, GEAR, 0.01); }
            return;
        }
        if (s.hat == 3 || s.hat == 4) // 3 penutup kepala bedah, 4 kupluk rajut
        {
            if (s.mask) { m.Layer(5); m.Cap(hp(V(0.07, -0.095, 0)), hp(V(0.215, -0.105, 0)), 0.196 * HS, 0.160 * HS, TOP3, 0.08); m.Carve(hp(V(0.22, 0.012 + 3, 0)), 3 * HS, 0.02, 32); m.Layer(9); foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.16, -0.02, q * 0.165)), hp(V(-0.03, 0.05, q * 0.215)), 0.010, 0.010, TOP3, 0.005); } // masker bedah
            HCrop(m, hp, hz, HS); m.Layer(6); m.Cap(hp(V(-0.11, 0.185, 0)), hp(V(0.05, 0.205, 0)), (s.hat == 3 ? 0.298 : 0.290) * HS, 0.276 * HS, CAPC, 0.05, 0, 0, 0.90, hz); m.Carve(hp(V(0.34, -0.10, 0)), 0.275 * HS, 0.02, 64); m.Carve(hp(V(0.04, -0.26, 0)), 0.345 * HS, 0.02, 64);
            if (s.hat == 4) { m.Layer(9); const int n = 20; for (int i = 0; i < n; i++) { Func<double, V3> g = a => hp(V(-0.02 + 0.300 * Math.Cos(a), 0.175 + 0.03 * Math.Cos(a), 0.272 * Math.Sin(a))); m.Cap(g(2 * Math.PI * i / n), g(2 * Math.PI * (i + 1) / n), 0.046 * HS, 0.046 * HS, CAPC, 0.02); } }
            return;
        }
        if (s.hat == 5) { Hair(m, s, new ZPose(), hp, hz, new Random(s.seed * 31 + 7), HS); return; }
        if (s.wear == "police") // topi pet: pita, mahkota lebar, pet mengilap, lambang
        {
            HCrop(m, hp, hz, HS); m.Layer(9); const int n = 20; Func<double, double, V3> g = (t, e) => hp(V(0.0 + (0.290 + e) * Math.Cos(t), 0.238 - 0.030 * Math.Cos(t), (0.238 + e) * Math.Sin(t))); var dn = V(0, -0.045, 0);
            for (int i = 0; i < n; i++) { double a0 = 2 * Math.PI * i / n, a1 = 2 * Math.PI * (i + 1) / n; m.Cap(g(a0, 0), g(a1, 0), 0.052 * HS, 0.052 * HS, HELM, 0.01); m.Cap(g(a0, 0.030) + dn, g(a1, 0.030) + dn, 0.018, 0.018, GOLD, 0.01); }
            m.Layer(5); m.Cap(hp(V(-0.08, 0.335, 0)), hp(V(0.06, 0.355, 0)), 0.330 * HS, 0.325 * HS, HELM, 0.02, 0, 0, 0.36, V(-0.12, 1, 0)); m.Cap(hp(V(-0.06, 0.285, 0)), hp(V(0.02, 0.295, 0)), 0.285 * HS, 0.280 * HS, HELM, 0.05, 0, 0, 0.35, V(-0.12, 1, 0));
            m.Layer(9); m.Cap(hp(V(0.270, 0.180, 0)), hp(V(0.410, 0.120, 0)), 0.026 * HS, 0.018 * HS, PEAK, 0.01, 0, 0, 7.6, hz); m.Cap(hp(V(0.335, 0.255, 0)), hp(V(0.345, 0.315, 0)), 0.044 * HS, 0.034 * HS, GOLD, 0.01, 0, 0, 1.3, hz); return;
        }
        if (s.mask) { m.Layer(5); m.Cap(hp(V(0.06, -0.10, 0)), hp(V(0.19, -0.115, 0)), 0.195 * HS, 0.160 * HS, TOP3, 0.08); m.Cap(hp(V(0.0, -0.10, 0)), hp(V(-0.04, -0.28, 0)), 0.205 * HS, 0.185 * HS, TOP3, 0.08); m.Carve(hp(V(0.20, 0.0 + 3, 0)), 3 * HS, 0.02, 32); } // penutup wajah
        if (s.wear == "army")
        {
            if (s.goggles) { m.Layer(9); foreach (int q in new[] { 1, -1 }) { m.Cap(hp(V(0.300, 0.262, q * 0.03)), hp(V(0.262, 0.262, q * 0.15)), 0.052 * HS, 0.048 * HS, GLASS, 0.02); m.Cap(hp(V(0.262, 0.262, q * 0.15)), hp(V(-0.04, 0.25, q * 0.285)), 0.022, 0.020, GEAR, 0.01); } } // kacamata debu di helm
            HCrop(m, hp, hz, HS); m.Layer(6); m.Cap(hp(V(-0.09, 0.185, 0)), hp(V(0.06, 0.200, 0)), 0.322 * HS, 0.302 * HS, HELM, 0.04, 0, 0, 0.94, hz); m.Carve(hp(V(0.40, -0.12, 0)), 0.315 * HS, 0.02, 64); m.Carve(hp(V(0.06, -0.32, 0)), 0.375 * HS, 0.02, 64); m.Carve(hp(V(-0.26, -0.34, 0)), 0.36 * HS, 0.02, 64);
            m.Layer(9); m.Cap(hp(V(0.335, 0.285, -0.035)), hp(V(0.335, 0.285, 0.035)), 0.042 * HS, 0.042 * HS, GEAR, 0.01); m.Cap(hp(V(0.36, 0.33, 0)), hp(V(0.375, 0.39, 0)), 0.030 * HS, 0.026 * HS, GEAR, 0.01); // dudukan NVG
            foreach (int q in new[] { 1, -1 }) { m.Cap(hp(V(-0.03, 0.065, q * 0.225)), hp(V(-0.03, 0.065, q * 0.265)), 0.074 * HS, 0.066 * HS, GEAR, 0.01); m.Cap(hp(V(0.02, 0.03, q * 0.235)), hp(V(0.215, -0.235, q * 0.05)), 0.014, 0.014, GEAR, 0.01); m.Cap(hp(V(-0.12, 0.28, q * 0.270)), hp(V(0.10, 0.28, q * 0.265)), 0.022 * HS, 0.022 * HS, GEAR, 0.01); } // peredam telinga, tali dagu, rel
            m.Cap(hp(V(0.08, -0.12, 0.235)), hp(V(0.27, -0.135, 0.09)), 0.012, 0.012, GEAR, 0.01); m.Ball(hp(V(0.29, -0.135, 0.07)), 0.026 * HS, GEAR, 0.01); return; // mikrofon
        }
        if (s.peci) { HCrop(m, hp, hz, HS); m.Layer(5); m.Cap(hp(V(-0.03, 0.22, 0)), hp(V(-0.03, 0.46, 0)), 0.285 * HS, 0.262 * HS, HELM, 0.02, 0, 0, 0.84, hz); m.Carve(hp(V(0, 0.45 + 3, 0)), 3 * HS, 0.02, 32); m.Carve(hp(V(0.06, 0.17 - 3, 0)), 3 * HS, 0.015, 32); return; }
        if (s.hair == "wavy") // rambut agak panjang, helai tebal disisir ke depan
        {
            m.Layer(4); m.Cap(hp(V(-0.12, 0.15, 0)), hp(V(0.06, 0.18, 0)), 0.280 * HS, 0.262 * HS, HAIR, 0.05, 0, 0, 0.88, hz); m.Carve(hp(V(0.36, -0.06, 0)), 0.285 * HS, 0.03, 16); m.Carve(hp(V(0.05, -0.28, 0)), 0.28 * HS, 0.04, 16); var rnd = new Random(s.seed); for (int i = 0; i < 34; i++)
            {
                double a = i * 2.399, el = 0.25 + 1.25 * rnd.NextDouble(); var d = V(Math.Cos(a) * Math.Cos(el), Math.Sin(el), Math.Sin(a) * Math.Cos(el) * 0.88); if (d.x > 0.62 && d.y < 0.62) continue;
                var b0 = V(-0.04, 0.15, 0) + d * 0.235; var b1 = b0 + (V(0.55, -0.15, 0.25 * Math.Sin(i * 1.7)) - d * (0.55 * d.x) + d * 0.22) * 0.17; m.Cap(hp(b0), hp(b1), 0.060 * HS, 0.026 * HS, HAIR, 0.022);
            }
            return;
        }
        Hair(m, s, new ZPose(), hp, hz, new Random(s.seed * 31 + 7), HS);
    }
    static void HCrop(Model m, Func<V3, V3> hp, V3 hz, double HS) // rambut pendek di bawah topi
    {
        m.Layer(4); m.Cap(hp(V(-0.13, 0.12, 0)), hp(V(0.03, 0.16, 0)), 0.260 * HS, 0.244 * HS, HAIR, 0.05, 0, 0, 0.87, hz); m.Carve(hp(V(0.36, -0.05, 0)), 0.32 * HS, 0.03, 16); m.Carve(hp(V(0.05, -0.28, 0)), 0.30 * HS, 0.04, 16);
    }

    // mode 0 jalan, 1 lari (frame 0 berdiri, 1-16 satu siklus seirama SoldierPose.phase); 2 duduk, 3 jongkok bertumpu lutut (frame 1-5: turun bertahap)
    public const double SitY = 1.20, KneelY = 1.16; // tinggi panggul akhir
    static void HLegs(Model m, HSpec s, int frame, int mode)
    {
        var P = Pel; V3 f0 = V(-0.12, 0, 0.21), f1 = V(0.14, 0, -0.21); double t0 = 0, t1 = 0; var zz = V(0, 0, 1); V3 p0 = V(1, 0.05, 0.10), p1 = V(1, 0.05, -0.10); double low = 0;
        if (mode >= 2)
        {
            low = Sm(0, 1, frame / 5.0); P.y = L(Pel.y, mode == 2 ? SitY : KneelY, low);
            if (mode == 2) { f0 = V3.Lerp(f0, V(0.62, 0, 0.23), low); f1 = V3.Lerp(f1, V(0.78, 0, -0.20), low); p0 = p1 = V(1, 0.9 * low, 0); P.x = -0.05 * low; }
            else { f0 = V3.Lerp(f0, V(-0.62, 0.10, 0.24), low); t0 = 72 * low; p0 = V3.Lerp(p0, V(0.35, -1, 0.10), low); f1 = V3.Lerp(f1, V(0.62, 0, -0.22), low); p1 = V3.Lerp(p1, V(1, 0.6, -0.10), low); }
        }
        else if (frame > 0 && mode == 1)
        {   // lari: langkah panjang, tumit terangkat ke belakang, lutut naik ke depan
            double p = 2 * Math.PI * (frame - 1) / 16.0, sn = Math.Sin(p), c = Math.Cos(p); P.y += -0.10 + 0.06 * Math.Cos(2 * p + 0.6);
            Func<double, double, V3> ft = (a, z) => { double q = Math.Max(0, -Math.Cos(a)), bk = Math.Max(0, Math.Sin(a)); return V(-0.84 * Math.Sin(a) + 0.10, 0.46 * q + 0.42 * q * bk + 0.16 * bk * bk, z); };
            f0 = ft(p, 0.12); f1 = ft(p + Math.PI, -0.12); Func<double, double> tt = a => 62 * Sm(0.1, 0.9, Math.Sin(a)) + 20 * Math.Max(0, -Math.Cos(a)) - 14 * Sm(0.5, 1, -Math.Sin(a)); t0 = tt(p); t1 = tt(p + Math.PI);
        }
        else if (frame > 0)
        {
            double p = 2 * Math.PI * (frame - 1) / 16.0, sn = Math.Sin(p), c = Math.Cos(p); const double st = 0.56, lf = 0.30; P.y += -0.045 + 0.03 * Math.Cos(2 * p);
            f0 = V(-st * sn, lf * Math.Max(0, -c), 0.15); f1 = V(st * sn, lf * Math.Max(0, c), -0.15); // kaki dekat berlawanan dengan lengan dekat
            t0 = Math.Max(34 * Sm(0.35, 1, sn), 26 * Math.Max(0, -c)) - 16 * Sm(0.5, 1, -sn); t1 = Math.Max(34 * Sm(0.35, 1, -sn), 26 * Math.Max(0, c)) - 16 * Sm(0.5, 1, sn);
        }
        double lr = s.fem ? 0.93 : 1; bool skirt = s.bottom == "skirtlong", boot = s.Armed; var kns = new V3[2]; var ans = new V3[2];
        for (int n = 0; n < 2; n++)
        {
            int q = n == 0 ? 1 : -1; var hip = P + V(0, -0.04, q * 0.20); var f = n == 0 ? f0 : f1; double te = Rad(n == 0 ? t0 : t1);
            var an = f + V(-0.04 - 0.14 * Math.Sin(te), 0.20 + 0.26 * Math.Max(0, Math.Sin(te)), 0); var kn = BossHD.Ik(hip, ref an, 0.94, 0.91, n == 0 ? p0 : p1); kns[n] = kn; ans[n] = an;
            m.Layer(0); if (!skirt) m.Cap(kn, an, 0.12 * lr, 0.085 * lr, SKIN, 0.05); var he = an + V(-0.07, -0.08, 0); var tb = an + V(Math.Cos(te), -Math.Sin(te), 0) * 0.27 + V(0, -0.105, 0);
            m.Layer(5); m.Cap(he, tb, 0.115, 0.092, SHOE, 0.07, 0, 0, 1.08, zz); m.Cap(an + V(-0.01, boot ? 0.20 : 0.04, 0), an + V(0.0, -0.04, 0), boot ? 0.125 : 0.110, 0.118, SHOE, 0.07); m.Cap(V3.Lerp(he, tb, 0.35) + V(0, 0.05, 0), V3.Lerp(he, tb, 0.7) + V(0, 0.02, 0), 0.10, 0.085, SHOE, 0.06);
            m.Layer(9); m.Cap(he + V(0, -0.085, 0), tb + V(0.01, -0.062, 0), 0.040, 0.036, SOLE, 0.01, 0, 0, 2.6, zz);
            for (int i = 0; i < 3; i++) { var lc = V3.Lerp(he, tb, 0.50 + i * 0.12) + V(0, 0.125 - 0.012 * i, 0); m.Cap(lc + V(0, 0, -0.045), lc + V(0, 0, 0.045), 0.012, 0.012, boot ? SHOE : SOLE, 0.01); } // tali sepatu
            if (skirt) continue;
            double g = s.bottom == "jeans" ? 0.022 : 0.034; m.Layer(2); m.Cap(hip + V(0, 0.04, 0), V3.Lerp(hip, kn, 0.6), 0.215 * lr + g, 0.175 * lr + g, PANTS, 0.10); m.Cap(V3.Lerp(hip, kn, 0.5), kn, 0.18 * lr + g, 0.140 * lr + g, PANTS, 0.08);
            var e1 = V3.Lerp(kn, an, boot ? 0.80 : 0.93); var cf = V3.Lerp(kn, e1, 0.32) + V(-0.045, 0, 0); // betis & lipatan di atas sepatu
            m.Cap(kn, cf, 0.138 * lr + g, 0.135 * lr + g, PANTS, 0.07); m.Cap(cf, e1, 0.135 * lr + g, 0.108 * lr + g, PANTS, 0.07); m.Cap(e1 + V(0, 0.05, 0), e1, 0.112 * lr + g, 0.118 * lr + g, PANTS, 0.04);
            if (s.wear == "army") { m.Layer(9); var kd = (kn - (hip + an) * 0.5).N; if (kd.Len < 0.1 || kd.x < 0.2) kd = V(1, 0, 0); m.Cap(kn + kd * 0.12 + V(0, 0.06, 0), kn + kd * 0.12 - V(0, 0.06, 0), 0.105, 0.095, GEAR, 0.02, 0, 0, 1.2, zz); } // pelindung lutut
            if (s.bottom == "cargo") { m.Layer(9); var pk = V3.Lerp(hip, kn, 0.66) + V(0.01, 0, q * (0.17 * lr + g)); m.Cap(pk + V(0, 0.07, 0), pk - V(0, 0.07, 0), 0.06, 0.06, PANTS, 0.02, 0, 0, 1.5, V(1, 0, 0)); }
        }
        m.Layer(2);
        if (skirt && mode >= 2) { for (int n = 0; n < 2; n++) { m.Cap(P + V(0, -0.02, (n == 0 ? 1 : -1) * 0.12), kns[n], 0.30, 0.25, PANTS, 0.22); m.Cap(kns[n], ans[n] + V(0, 0.08, 0), 0.25, 0.22, PANTS, 0.22); } return; }
        if (skirt)
        {
            m.Cap(P + V(0, 0.10, 0), P + V(0, -0.35, 0), 0.34, 0.37, PANTS, 0.15, 0, 0, 1.16, zz);
            for (int n = 0; n < 2; n++) { var lo = V(ans[n].x * 0.92, 0.16, ans[n].z); kns[n] = lo; m.Cap(P + V(0.02, -0.30, (n == 0 ? 1 : -1) * 0.07), lo, 0.31, 0.215, PANTS, 0.25); }
            m.Cap(P + V(0.02, -0.6, 0), (kns[0] + kns[1]) * 0.5, 0.31, 0.25, PANTS, 0.25); m.Carve(V(P.x, 0.20 - 8, 0), 8, 0.02, 4); return;
        }
        if (mode == 2 && frame >= 3) { m.Cap(P + V(0.02, -0.02, -0.14), P + V(0.02, -0.02, 0.14), 0.27, 0.27, PANTS, 0.12); return; } // duduk: paha digambar di depan ujung baju
        m.Cap(P + V(0, 0, -0.16), P + V(0, 0, 0.16), 0.325, 0.325, PANTS, 0.12); m.Cap(P + V(0, 0.10, 0), P + V(0, 0.22, 0), 0.325 + 0.08 * s.fat, 0.325 + 0.08 * s.fat, PANTS, 0.08, 0, 0, 1.22, zz);
    }

    // ruas lengan searah +x, sendi di (0,0). len = panjang ruas (satuan model)
    static void HLimb(Model m, HSpec s, bool fore, double len)
    {
        double ar = 0.125 * (s.fem ? 0.86 : 1), g = s.wear == "jacket" || s.wear == "hoodie" ? 0.050 : s.wear == "cardigan" ? 0.046 : 0.030; bool sh = s.shortSleeve; m.Layer(0);
        if (s.wear == "coat") g = 0.044; if (fore && (s.band & 2) != 0) { m.Layer(0); m.Cap(V(0, 0, 0), V(len * 0.35, 0, 0), ar * 0.88, ar * 0.90, SKIN, 0.05); m.Cap(V(len * 0.3, 0, 0), V(len + 0.03, 0, 0), ar * 0.90, ar * 0.60, SKIN, 0.05); m.Layer(1); m.Cap(V(0, 0, 0), V(len * 0.16, 0, 0), ar * 0.96 + g, ar * 0.96 + g, TOP, 0.05); m.Layer(9); for (int i = 0; i < 6; i++) m.Cap(V(len * (0.24 + i * 0.105), -0.02, 0), V(len * (0.31 + i * 0.105), 0.02, 0), ar * (1.06 - i * 0.045), ar * (1.04 - i * 0.045), BAND, 0.02); return; }
        if (!fore)
        {
            double en = sh ? 0.62 : 1.0; m.Cap(V(0, 0, 0), V(len, 0, 0), ar * 1.05, ar * 0.86, SKIN, 0.04); m.Cap(V(len * 0.2, 0, 0), V(len * 0.65, -0.01, 0), ar * 1.05, ar, SKIN, 0.06);
            m.Layer(1); m.Cap(V(0.02, 0, 0), V(len * 0.45, 0, 0), ar * 1.22 + g, ar * 1.06 + g, TOP, 0.10); m.Cap(V(len * 0.4, 0, 0), V(len * en, 0, 0), ar * 1.06 + g, (sh ? ar * 1.10 : ar * 0.92) + g, TOP, 0.08); if (sh) m.Carve(V(len * en + 2.98, 0, 0), 3.0, 0.01, 2);
            if (s.wear == "police") { m.Layer(9); m.Cap(V(len * 0.34, 0.02, ar + g - 0.01), V(len * 0.46, 0.02, ar + g - 0.015), 0.055, 0.045, GOLD, 0.01, 0, 0, 1.2, V(0, 1, 0)); } // lambang lengan
            return;
        }
        m.Cap(V(0, 0, 0), V(len * 0.35, 0, 0), ar * 0.88, ar * 0.90, SKIN, 0.05); m.Cap(V(len * 0.3, 0, 0), V(len + 0.03, 0, 0), ar * 0.90, ar * 0.60, SKIN, 0.05);
        if (sh) { m.Layer(9); m.Cap(V(len * 0.86, 0, -0.02), V(len * 0.90, 0, -0.02), ar * 0.75, ar * 0.75, GEAR, 0.01); m.Ball(V(len * 0.88, 0.02, ar * 0.7), 0.045, METAL, 0.01); return; } // jam tangan
        if (s.wear == "army") { m.Layer(9); m.Cap(V(0.02, -0.05, 0.02), V(0.10, -0.05, 0.02), ar * 0.98 + g, ar * 0.92 + g, GEAR, 0.02); }
        m.Layer(1); m.Cap(V(0, 0, 0), V(len * 0.5, 0, 0), ar * 0.94 + g, ar * 0.88 + g, TOP, 0.07); m.Cap(V(len * 0.45, 0, 0), V(len * 0.90, 0, 0), ar * 0.88 + g, ar * 0.68 + g, TOP, 0.06); m.Cap(V(len * 0.87, 0, 0), V(len * 0.96, 0, 0), ar * 0.72 + g, ar * 0.72 + g, s.wear == "jacket" ? TOP3 : TOP, 0.02); // manset
    }

    // telapak: pergelangan di kiri, kind 0 santai (warga), 1 genggam pelatuk, 2 genggam penyangga
    static void HHand(Model m, HSpec s, int kind)
    {
        int mt = kind == 0 ? SKIN : GEAR; double f = s.fem ? 0.88 : 1; m.Layer(0); m.Cap(V(-0.17, 0, 0), V(-0.08, 0, 0), 0.070 * f, 0.074 * f, mt, 0.04); m.Cap(V(-0.06, 0.0, 0), V(0.04, 0.0, 0), 0.082 * f, 0.080 * f, mt, 0.05, 0, 0, 1.15, V(0, 1, 0));
        for (int i = 0; i < 4; i++)
        {
            double yy = 0.072 - i * 0.047, ln = (i == 3 ? 0.80 : i == 0 ? 0.92 : 1) * f; V3 a, b, c;
            if (kind == 0) { a = V(0.05, yy * f, 0.01); b = a + V(0.085 * ln, -0.008 - 0.004 * i, -0.02); c = b + V(0.060 * ln, -0.025, -0.045); }
            else if (kind == 1 && i == 0) { a = V(0.05, yy, 0.045); b = a + V(0.09, 0.004, 0.02); c = b + V(0.05, -0.008, -0.01); }
            else { a = V(0.05, yy, 0.045); b = a + V(0.045, -0.006, 0.030); c = b + V(-0.065, -0.004, 0.030); }
            m.Cap(a, b, 0.029 * f, 0.026 * f, mt, 0.012); m.Cap(b, c, 0.026 * f, 0.020 * f, mt, 0.010);
        }
        m.Cap(V(-0.05, 0.065 * f, 0.03), V(0.04, 0.105 * f, 0.055), 0.034 * f, 0.029 * f, mt, 0.025); m.Cap(V(0.04, 0.105 * f, 0.055), V(0.10, 0.090 * f, 0.060), 0.028 * f, 0.021 * f, mt, 0.012); // jempol
    }

    // ------------------------------------------------------------ keluaran
    static byte[] Px(float[] c, int size, int x0, int y0, int w, int h) // potong w x h; warna tepi disebar supaya tidak bergaris saat diperkecil
    {
        var o = new byte[w * h * 4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int sx = x + x0, sy = y + y0; if (sx < 0 || sy < 0 || sx >= size || sy >= size) continue; int k = (sx + sy * size) * 4, i = (x + y * w) * 4; double a = c[k + 3];
                if (a < 0.004)
                {
                    double r = 0, g = 0, b = 0, t = 0; for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { int X = sx + dx, Y = sy + dy; if (X < 0 || Y < 0 || X >= size || Y >= size) continue; int q = (X + Y * size) * 4; r += c[q]; g += c[q + 1]; b += c[q + 2]; t += c[q + 3]; }
                    if (t > 0.01) { o[i] = BossHD.B8(b / t); o[i + 1] = BossHD.B8(g / t); o[i + 2] = BossHD.B8(r / t); } continue;
                }
                o[i] = BossHD.B8(c[k + 2] / a); o[i + 1] = BossHD.B8(c[k + 1] / a); o[i + 2] = BossHD.B8(c[k] / a); o[i + 3] = BossHD.B8(a);
            }
        return o;
    }
    static void Sheet(List<byte[]> fr, int w, int h, string path) // gutter 8 px di semua sisi tiap frame
    {
        const int G = 8; int cw = w + 2 * G, ch = h + 2 * G, W = cw * fr.Count; var o = new byte[W * ch * 4];
        for (int f = 0; f < fr.Count; f++) for (int y = 0; y < h; y++) Buffer.BlockCopy(fr[f], y * w * 4, o, ((y + G) * W + f * cw + G) * 4, w * 4); BossHD.Save(o, W, ch, path);
    }
    static Model New(HSpec s, double yaw, double pitch, double light) { hHead = hText = false; Yaw = yaw; Pitch = pitch; LightRot = light; return new Model { sp = s }; }

    public static void Human(HSpec s, string dir, int ss, string only)
    {
        double u0 = Unit, y0 = Yaw, p0 = Pitch; Hum = true; Unit = HUnit; const int w = (HW + 48) * 2, h = (HH + 16) * 2; const double ppu = FigPpu * 2;
        try
        {
            string b = System.IO.Path.Combine(dir, s.name + "_"); Func<string, bool> want = p => only == "" || Array.IndexOf(only.Split(','), p) >= 0;
            Action<string, bool, bool, int> body = (file, head, back, face) => // face 9 = tulisan dibalik
            { var m = New(s, back ? -HYaw : HYaw, HPitch, 0); if (head) HHead(m, s, face); else HTorso(m, s, back, face == 9); m.Done(); Sheet(new List<byte[]> { Px(Render(m, h, ppu, 8, ss), h, (h - w) / 2, 0, w, h) }, w, h, b + file + ".png"); };
            if (want("torso")) { body("torso", false, false, 0); body("torsob", false, true, 0); if (s.wear == "police") { body("torsom", false, false, 9); body("torsobm", false, true, 9); } }
            if (want("head")) { body("head", true, false, 0); body("headt", true, false, 1); body("headk", true, false, 2); body("headb", true, true, 0); }
            Action<string, int[][]> legs = (file, fr) => { var l = new List<byte[]>(); foreach (var q in fr) { var m = New(s, HYaw, HPitch, 0); HLegs(m, s, q[1], q[0]); m.Done(); l.Add(Px(Render(m, 304, ppu, 8, ss), 304, 0, 0, 304, 304)); } Sheet(l, 304, 304, b + file + ".png"); };
            if (s.still) { if (want("legs")) legs("legs", new[] { new[] { 0, 0 } }); }
            else if (want("legs")) { var q = new int[17][]; for (int i = 0; i < 17; i++) q[i] = new[] { 0, i }; legs("legs", q); }
            if (want("run") && !s.still) { var q = new int[17][]; for (int i = 0; i < 17; i++) q[i] = new[] { 1, i }; legs("run", q); }
            if (want("low") && !s.still) { var q = new int[10][]; for (int i = 0; i < 10; i++) q[i] = new[] { i < 5 ? 2 : 3, i % 5 + 1 }; legs("low", q); } // 0-4 duduk, 5-9 jongkok
            if (want("limb")) foreach (bool fore in new[] { false, true })
                {   // cahaya diputar supaya benar saat lengan atas menggantung (-75 derajat) & lengan bawah menjulur (-30)
                    double len = fore ? Fore : Upper; int lw = (int)(Math.Ceiling((len + 32) / 2) * 2) * 2; var m = New(s, 0, 0, fore ? 30 : 75); HLimb(m, s, fore, len / FigPpu * HUnit); m.Done();
                    Sheet(new List<byte[]> { Px(Render(m, 256, ppu, 128, ss), 256, 128 - 32, 128 - 32, lw, 64) }, lw, 64, b + (fore ? "fore" : "upper") + ".png");
                }
            if (want("hand")) foreach (int k in s.Armed ? new[] { 1, 2 } : new[] { 0 }) { var m = New(s, 0, 0, 20); HHand(m, s, k); m.Done(); Sheet(new List<byte[]> { Px(Render(m, 128, ppu, 64, ss), 128, 16, 32, 96, 64) }, 96, 64, System.IO.Path.Combine(dir, "hand_" + s.name + (k == 2 ? "_support" : "_trigger") + ".png")); }
        }
        finally { Hum = false; Unit = u0; Yaw = y0; Pitch = p0; LightRot = 0; }
    }

    // barang di tangan warga (96 x 64, pusat = genggaman): roti, mangkuk, cangkir, sendok, karung
    public static void Props(string dir, int ss)
    {
        double u0 = Unit, y0 = Yaw, p0 = Pitch; Hum = true; Unit = HUnit;
        try
        {
            foreach (string n in new[] { "bread", "bowl", "cup", "spoon", "sack", "medkit", "clip", "syringe", "gauze", "ladle" })
            {
                var s = new HSpec { name = n, seed = 5, topC = I(206, 146, 78), top2 = I(226, 214, 186), top3 = I(236, 196, 120), belt = I(132, 96, 60), gear = I(96, 104, 112), sole = I(232, 230, 222) }; var m = New(s, 0, 18, 0); m.Layer(0);
                if (n == "bread") { m.Cap(V(0.02, 0.02, 0), V(0.16, 0.07, 0), 0.075, 0.070, LEATHER, 0.04, 0, 0, 1.2, V(0, 0, 1)); m.Cap(V(0.17, 0.075, 0), V(0.20, 0.085, 0), 0.060, 0.052, TOP2, 0.02); }
                else if (n == "bowl") { m.Cap(V(0, 0.02, 0), V(0, 0.05, 0), 0.175, 0.185, METAL, 0.02); m.Carve(V(0, 0.05 + 2, 0), 2.0, 0.005, 1); m.Layer(9); m.Cap(V(0, 0.035, 0), V(0, 0.045, 0), 0.150, 0.150, TOP3, 0.01, 0, 0, 1, V(1, 0, 0)); m.Cap(V(-0.06, 0.09, 0.06), V(0.05, 0.10, 0.02), 0.045, 0.04, LEATHER, 0.02); }
                else if (n == "cup") { m.Cap(V(0.04, -0.02, 0), V(0.04, 0.09, 0), 0.082, 0.086, GEAR, 0.02); m.Carve(V(0.04, 0.11 + 2, 0), 2.0, 0.005, 1); m.Layer(9); m.Ball(V(0.04, 0.045, 0), 0.072, DARK, 0.01); }
                else if (n == "spoon") { m.Cap(V(-0.04, 0.01, 0), V(0.14, 0.05, 0), 0.014, 0.012, METAL, 0.01); m.Cap(V(0.14, 0.05, 0), V(0.20, 0.06, 0), 0.034, 0.028, METAL, 0.02); m.Ball(V(0.175, 0.075, 0.01), 0.026, TOP3, 0.01); }
                else if (n == "medkit") { m.Cap(V(-0.10, -0.12, 0), V(0.14, -0.12, 0), 0.130, 0.130, SOLE, 0.03, 0, 0, 1.0, V(0, 0, 1)); m.Cap(V(-0.04, 0.02, 0), V(0.08, 0.02, 0), 0.022, 0.022, GEAR, 0.01); m.Layer(9); m.Cap(V(-0.05, -0.12, 0.125), V(0.09, -0.12, 0.125), 0.026, 0.026, RED, 0.01); m.Cap(V(0.02, -0.19, 0.125), V(0.02, -0.05, 0.125), 0.026, 0.026, RED, 0.01); }
                else if (n == "clip") { m.Cap(V(0.06, -0.06, 0), V(0.10, 0.20, 0), 0.115, 0.115, LEATHER, 0.01, 0, 0, 0.16, V(0.9, -0.1, 0.42)); m.Layer(9); m.Cap(V(0.075, -0.04, 0.02), V(0.11, 0.17, 0.02), 0.095, 0.095, SOLE, 0.01, 0, 0, 0.16, V(0.9, -0.1, 0.42)); m.Cap(V(0.11, 0.22, 0.03), V(0.12, 0.25, 0.03), 0.035, 0.030, METAL, 0.01); }
                else if (n == "syringe") { m.Cap(V(0.02, 0.0, 0), V(0.15, -0.03, 0), 0.028, 0.028, TOP2, 0.01); m.Layer(9); m.Cap(V(0.15, -0.03, 0), V(0.25, -0.052, 0), 0.007, 0.005, METAL, 0.005); m.Cap(V(-0.06, 0.018, 0), V(0.02, 0.0, 0), 0.012, 0.012, METAL, 0.005); m.Cap(V(-0.065, 0.045, 0), V(-0.065, -0.01, 0), 0.012, 0.012, METAL, 0.005); }
                else if (n == "gauze") { m.Cap(V(0.05, 0.01, -0.05), V(0.05, 0.01, 0.05), 0.085, 0.085, SOLE, 0.01); m.Layer(9); m.Cap(V(0.12, -0.03, 0), V(0.20, -0.16, 0), 0.022, 0.030, SOLE, 0.01, 0, 0, 1.8, V(0, 0, 1)); m.Cap(V(0.05, 0.01, 0.085), V(0.05, 0.01, 0.09), 0.025, 0.025, DARK, 0.01); }
                else if (n == "ladle") { m.Cap(V(-0.02, 0.06, 0), V(0.16, -0.22, 0), 0.015, 0.014, METAL, 0.01); m.Cap(V(0.16, -0.22, 0), V(0.22, -0.26, 0), 0.055, 0.050, METAL, 0.02); }
                else { m.Cap(V(-0.18, -0.03, 0), V(0.18, -0.02, 0), 0.165, 0.170, TOP2, 0.08); m.Cap(V(-0.28, 0.01, 0), V(-0.37, 0.04, 0), 0.06, 0.095, TOP2, 0.04); m.Cap(V(0.28, 0.02, 0), V(0.37, 0.05, 0), 0.06, 0.095, TOP2, 0.04); m.Layer(9); m.Cap(V(-0.29, -0.04, 0), V(-0.29, 0.06, 0), 0.030, 0.030, LEATHER, 0.01, 0, 0, 2.6, V(0, 0, 1)); m.Cap(V(0.29, -0.03, 0), V(0.29, 0.07, 0), 0.030, 0.030, LEATHER, 0.01, 0, 0, 2.6, V(0, 0, 1)); }
                m.Done(); Sheet(new List<byte[]> { Px(Render(m, 128, FigPpu * 2, 64, ss), 128, 16, 32, 96, 64) }, 96, 64, System.IO.Path.Combine(dir, "hand_prop_" + n + ".png"));
            }
        }
        finally { Hum = false; Unit = u0; Yaw = y0; Pitch = p0; }
    }

    // sendi dalam piksel figur untuk SoldierLook: near, far, hip, neck
    public static string Joints()
    {
        double u0 = Unit, y0 = Yaw, p0 = Pitch; Unit = HUnit; var m = New(new HSpec(), HYaw, HPitch, 0); var up = Up(Pel, 2); string r = ""; double k = FigPpu / HUnit;
        foreach (var v in new[] { up(V(0, 1.13, HSw)), up(V(0, 1.13, -HSw)), up(V(0, 0.12, 0)), up(V(0.03, 1.46, 0)) }) { var q = m.View(v); r += (HFoot + q.x * k).ToString("0.0") + "," + (HH - q.y * k).ToString("0.0") + "  "; }
        Unit = u0; Yaw = y0; Pitch = p0; return r;
    }

    public static List<HSpec> Humans()
    {
        var sa = I(206, 152, 114); var sb = I(168, 116, 82); var sc = I(226, 180, 146); var bk = I(30, 25, 25); var l = new List<HSpec>();
        l.Add(new HSpec { name = "police", wear = "police", skin = sa, topC = I(58, 104, 184), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = bk, stache = true });
        l.Add(new HSpec { name = "civ_0", wear = "jacket", skin = sb, topC = I(168, 44, 38), top2 = I(216, 212, 202), top3 = I(96, 26, 24), pants = I(58, 78, 118), shoe = I(196, 192, 184), sole = I(226, 224, 216), hairC = bk, hair = "short" });
        l.Add(new HSpec { name = "civ_1", wear = "tunic", fem = true, hijab = true, skin = sc, topC = I(126, 92, 142), top2 = I(230, 214, 190), top3 = I(214, 182, 168), bottom = "skirtlong", pants = I(62, 52, 78), shoe = I(60, 44, 42), hairC = bk, lip = I(186, 84, 88) });
        l.Add(new HSpec { name = "civ_2", wear = "shirt", pat = 2, skin = sa, topC = I(40, 104, 72), top2 = I(24, 44, 44), bottom = "chino", pants = I(148, 124, 88), shoe = I(96, 62, 38), hairC = I(44, 32, 26), hair = "wavy", beard = true });
        l.Add(new HSpec { name = "civ_3", wear = "cardigan", fem = true, skin = sc, topC = I(206, 148, 62), top2 = I(236, 228, 214), pants = I(44, 54, 82), shoe = I(206, 200, 192), sole = I(230, 226, 220), hairC = I(62, 38, 26), hair = "pony", lip = I(190, 86, 86) });
        l.Add(new HSpec { name = "civ_4", wear = "shirt", peci = true, glasses = true, stache = true, fat = 0.30, skin = sb, topC = I(172, 188, 204), top2 = I(236, 236, 232), top3 = I(26, 26, 32), bottom = "chino", pants = I(66, 62, 64), shoe = I(44, 34, 30), hairC = I(176, 172, 168) });
        l.Add(new HSpec { name = "civ_5", wear = "hoodie", pack = true, skin = sa, topC = I(62, 112, 138), top2 = I(230, 228, 220), belt = I(72, 58, 46), pants = I(46, 50, 62), shoe = I(176, 62, 48), sole = I(228, 226, 220), hairC = bk, hair = "wavy" });
        l.Add(new HSpec { name = "civ_6", wear = "tunic", fem = true, hijab = true, skin = sa, topC = I(44, 120, 116), top2 = I(220, 206, 170), top3 = I(56, 72, 104), bottom = "chino", pants = I(50, 50, 60), shoe = I(150, 118, 88), hairC = bk, lip = I(178, 78, 78) });
        l.Add(new HSpec { name = "civ_7", wear = "polo", shortSleeve = true, pat = 1, skin = sb, topC = I(226, 220, 204), top2 = I(44, 66, 112), bottom = "chino", pants = I(92, 96, 78), shoe = I(66, 50, 40), hairC = bk, hair = "short", stache = true });
        // prajurit pos militer: 0 & 2 loreng hijau, 1 & 3 loreng gurun
        var gr = I(98, 108, 68); var tn = I(176, 154, 112); var gv = I(64, 70, 46); var tv = I(132, 112, 78);
        l.Add(new HSpec { name = "army_0", wear = "army", pat = 3, skin = sa, topC = gr, pants = gr, bottom = "cargo", top3 = gr, vestC = gv, gear = I(40, 42, 38), belt = I(52, 54, 40), shoe = I(58, 46, 34), hairC = bk, beard = true });
        l.Add(new HSpec { name = "army_1", wear = "army", pat = 3, skin = sc, topC = tn, pants = tn, bottom = "cargo", top3 = tn, vestC = tv, gear = I(60, 52, 42), belt = I(94, 78, 54), shoe = I(112, 84, 54), hairC = I(70, 48, 32), mask = true });
        l.Add(new HSpec { name = "army_2", wear = "army", pat = 3, skin = sb, topC = gr, pants = gr, bottom = "cargo", top3 = I(72, 82, 54), vestC = I(50, 54, 42), gear = I(38, 38, 40), belt = I(44, 44, 40), shoe = I(40, 36, 32), hairC = bk, mask = true });
        l.Add(new HSpec { name = "army_3", wear = "army", pat = 3, skin = sa, topC = tn, pants = tn, bottom = "cargo", top3 = I(156, 136, 98), vestC = I(104, 92, 66), gear = I(52, 48, 42), belt = I(80, 68, 50), shoe = I(96, 72, 48), hairC = bk, stache = true });
        // ---- perluasan camp: prajurit 4-7, polisi 2-3, dokter, perawat, korban luka, warga 8-13
        var ur = I(112, 116, 112);
        l.Add(new HSpec { name = "army_4", wear = "army", pat = 3, skin = sc, topC = gr, pants = gr, bottom = "cargo", top3 = gr, vestC = I(74, 78, 52), gear = I(44, 44, 40), belt = I(56, 56, 42), shoe = I(62, 48, 34), hairC = bk, hat = 1, capC = I(122, 30, 36), stache = true });
        l.Add(new HSpec { name = "army_5", wear = "army", pat = 3, skin = sb, topC = tn, pants = tn, bottom = "cargo", top3 = tn, vestC = I(120, 102, 72), gear = I(56, 50, 42), belt = I(90, 74, 52), shoe = I(104, 80, 54), hairC = bk, hat = 2, beard = true });
        l.Add(new HSpec { name = "army_6", wear = "army", fem = true, pat = 3, skin = sa, topC = gr, pants = gr, bottom = "cargo", top3 = gr, vestC = gv, gear = I(36, 38, 36), belt = I(48, 50, 38), shoe = I(50, 42, 32), hairC = I(40, 28, 24), goggles = true, lip = I(182, 92, 88) });
        l.Add(new HSpec { name = "army_7", wear = "army", pat = 3, skin = sc, topC = ur, pants = ur, bottom = "cargo", top3 = ur, vestC = I(52, 56, 60), gear = I(34, 36, 40), belt = I(40, 42, 44), shoe = I(36, 34, 34), hairC = I(70, 48, 32), goggles = true, mask = true });
        l.Add(new HSpec { name = "police_2", wear = "police", skin = sb, topC = I(58, 104, 184), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = bk, beard = true, glasses = true });
        l.Add(new HSpec { name = "police_3", wear = "police", fem = true, skin = sc, topC = I(58, 104, 184), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = I(52, 34, 26), lip = I(190, 84, 84) });
        l.Add(new HSpec { name = "doc_0", wear = "coat", skin = sa, glasses = true, topC = I(234, 236, 236), top2 = I(96, 160, 176), bottom = "chino", pants = I(58, 64, 78), shoe = I(46, 38, 34), gear = I(40, 44, 52), hairC = I(58, 54, 54), stache = true });
        l.Add(new HSpec { name = "doc_1", wear = "coat", fem = true, hijab = true, skin = sc, topC = I(238, 238, 236), top2 = I(152, 112, 150), top3 = I(120, 168, 178), bottom = "chino", pants = I(64, 60, 76), shoe = I(206, 202, 196), sole = I(230, 226, 220), gear = I(54, 40, 58), hairC = bk, lip = I(190, 86, 90) });
        l.Add(new HSpec { name = "nurse_0", wear = "scrubs", fem = true, hijab = true, shortSleeve = false, skin = sa, topC = I(70, 162, 154), top2 = I(228, 238, 236), top3 = I(232, 236, 234), bottom = "chino", pants = I(58, 138, 132), shoe = I(232, 230, 226), sole = I(236, 234, 230), hairC = bk, lip = I(186, 82, 84) });
        l.Add(new HSpec { name = "nurse_1", wear = "scrubs", shortSleeve = true, skin = sb, topC = I(62, 118, 178), top2 = I(224, 232, 240), top3 = I(176, 214, 226), bottom = "chino", pants = I(52, 100, 156), shoe = I(228, 228, 230), sole = I(236, 234, 230), gear = I(30, 32, 38), hairC = bk, hat = 3, capC = I(92, 152, 204), mask = true });
        l.Add(new HSpec { name = "hurt_0", wear = "police", novest = true, still = true, band = 4, skin = I(192, 148, 118), topC = I(58, 104, 184), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = bk, hair = "short", hat = 5, stache = true });
        l.Add(new HSpec { name = "hurt_1", wear = "police", novest = true, still = true, band = 3, skin = I(170, 122, 92), topC = I(54, 98, 174), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = bk, hair = "short" });
        l.Add(new HSpec { name = "hurt_2", wear = "polo", shortSleeve = true, still = true, band = 5, skin = I(190, 146, 114), topC = I(150, 138, 110), top2 = I(70, 60, 50), bottom = "jeans", pants = I(62, 76, 104), shoe = I(84, 62, 46), hairC = bk, hair = "short", beard = true });
        l.Add(new HSpec { name = "hurt_3", wear = "cardigan", fem = true, still = true, band = 3, skin = I(216, 176, 150), topC = I(176, 84, 96), top2 = I(232, 222, 210), pants = I(60, 62, 84), shoe = I(206, 200, 192), hairC = I(54, 34, 26), hair = "pony", lip = I(170, 90, 88) });
        l.Add(new HSpec { name = "hurt_4", wear = "police", novest = true, band = 3, skin = sa, topC = I(60, 106, 182), pants = I(34, 46, 92), bottom = "cargo", top3 = I(32, 46, 96), shoe = I(28, 27, 30), belt = I(30, 29, 32), hairC = bk, hair = "short" });
        l.Add(new HSpec { name = "civ_8", wear = "tunic", fem = true, hijab = true, apron = true, capC = I(226, 214, 186), skin = sb, topC = I(156, 62, 74), top2 = I(230, 214, 190), top3 = I(188, 132, 84), bottom = "skirtlong", pants = I(74, 48, 54), shoe = I(70, 52, 44), hairC = bk, lip = I(176, 78, 80) });
        l.Add(new HSpec { name = "civ_9", wear = "jacket", skin = sa, hat = 4, capC = I(196, 116, 44), topC = I(66, 92, 132), top2 = I(224, 220, 208), top3 = I(44, 60, 90), pants = I(60, 54, 48), shoe = I(188, 150, 96), sole = I(226, 220, 206), hairC = bk, beard = true });
        l.Add(new HSpec { name = "civ_10", wear = "hoodie", fem = true, skin = sc, topC = I(222, 178, 62), top2 = I(238, 232, 218), pants = I(56, 66, 96), shoe = I(226, 222, 216), sole = I(236, 232, 226), hairC = I(46, 30, 24), hair = "pony", lip = I(196, 92, 92) });
        l.Add(new HSpec { name = "civ_11", wear = "shirt", peci = true, pat = 2, beard = true, skin = sb, topC = I(122, 72, 40), top2 = I(58, 34, 26), top3 = I(30, 28, 32), bottom = "chino", pants = I(58, 56, 58), shoe = I(60, 46, 38), hairC = I(206, 204, 200) });
        l.Add(new HSpec { name = "civ_12", wear = "shirt", tie = true, glasses = true, skin = sc, topC = I(224, 228, 232), top2 = I(200, 204, 210), top3 = I(136, 34, 40), bottom = "chino", pants = I(48, 52, 66), shoe = I(38, 30, 28), hairC = bk, hair = "wavy" });
        l.Add(new HSpec { name = "civ_13", wear = "cardigan", fem = true, hijab = true, skin = sa, topC = I(92, 130, 84), top2 = I(234, 228, 210), top3 = I(206, 196, 170), bottom = "skirtlong", pants = I(70, 78, 66), shoe = I(120, 90, 66), hairC = bk, lip = I(184, 84, 84) });
        l.Add(new HSpec { name = "army_8", wear = "army", pat = 3, skin = sb, topC = I(98, 102, 78), pants = I(98, 102, 78), bottom = "cargo", top3 = I(98, 102, 78), vestC = I(58, 58, 46), gear = I(30, 30, 32), belt = I(44, 42, 36), shoe = I(34, 32, 32), hairC = bk, hat = 1, capC = I(30, 32, 38), glasses = true, beard = true });
        l.Add(new HSpec { name = "army_9", wear = "army", pat = 3, skin = I(150, 104, 76), topC = tn, pants = gr, bottom = "cargo", top3 = tn, vestC = I(86, 88, 60), gear = I(48, 46, 40), belt = I(66, 60, 44), shoe = I(92, 72, 50), hairC = bk, goggles = true, stache = true });
        // pasukan tambahan 10-14: medis tempur bertopi rimba, sersan berkumis, prajurit wanita bermasker, veteran berjanggut, penembak loreng kota
        l.Add(new HSpec { name = "army_10", wear = "army", pat = 3, skin = sc, topC = gr, pants = tn, bottom = "cargo", top3 = gr, vestC = I(96, 84, 60), gear = I(58, 52, 42), belt = I(74, 62, 44), shoe = I(84, 64, 44), hairC = I(96, 66, 40), hat = 2, glasses = true });
        l.Add(new HSpec { name = "army_11", wear = "army", pat = 3, skin = I(140, 94, 66), topC = gr, pants = gr, bottom = "cargo", top3 = I(64, 74, 48), vestC = I(38, 42, 36), gear = I(30, 32, 30), belt = I(36, 38, 32), shoe = I(34, 30, 28), hairC = bk, beard = true, goggles = true });
        l.Add(new HSpec { name = "army_12", wear = "army", fem = true, pat = 3, skin = sb, topC = tn, pants = tn, bottom = "cargo", top3 = tn, vestC = I(112, 96, 66), gear = I(62, 54, 44), belt = I(88, 72, 50), shoe = I(108, 82, 54), hairC = bk, mask = true, lip = I(170, 84, 80) });
        l.Add(new HSpec { name = "army_13", wear = "army", pat = 3, skin = sa, topC = ur, pants = ur, bottom = "cargo", top3 = ur, vestC = I(44, 48, 54), gear = I(30, 32, 36), belt = I(38, 40, 44), shoe = I(32, 32, 34), hairC = I(126, 122, 118), hat = 1, capC = I(36, 44, 66), beard = true });
        l.Add(new HSpec { name = "army_14", wear = "army", pat = 3, skin = sc, topC = I(112, 104, 72), pants = I(84, 88, 58), bottom = "cargo", top3 = I(112, 104, 72), vestC = I(70, 76, 48), gear = I(46, 46, 38), belt = I(60, 56, 40), shoe = I(70, 54, 38), hairC = bk, hat = 4, capC = I(58, 62, 44), stache = true, glasses = true });
        // 15-18: penembak M60 pagar listrik, sabuk peluru menyilang di dada
        l.Add(new HSpec { name = "army_15", wear = "army", pat = 3, novest = true, belts = true, shortSleeve = true, bandana = true, capC = I(172, 30, 28), skin = I(176, 128, 96), topC = I(66, 72, 46), pants = gr, bottom = "cargo", top3 = gr, vestC = gv, gear = I(40, 40, 36), belt = I(58, 50, 36), shoe = I(44, 38, 32), hairC = bk, hair = "short", stache = true });
        l.Add(new HSpec { name = "army_16", wear = "army", pat = 3, belts = true, skin = sa, topC = tn, pants = tn, bottom = "cargo", top3 = tn, vestC = I(110, 94, 64), gear = I(50, 46, 40), belt = I(84, 70, 48), shoe = I(102, 78, 52), hairC = bk, beard = true, goggles = true });
        l.Add(new HSpec { name = "army_17", wear = "army", pat = 3, novest = true, belts = true, shortSleeve = true, hat = 2, skin = I(146, 100, 72), topC = gr, pants = gr, bottom = "cargo", top3 = gr, vestC = I(76, 80, 52), gear = I(44, 42, 36), belt = I(62, 54, 38), shoe = I(60, 46, 34), hairC = bk, beard = true });
        l.Add(new HSpec { name = "army_18", wear = "army", pat = 3, belts = true, bandana = true, capC = I(34, 38, 34), skin = sc, topC = ur, pants = ur, bottom = "cargo", top3 = ur, vestC = I(46, 50, 54), gear = I(30, 32, 36), belt = I(40, 42, 44), shoe = I(34, 32, 32), hairC = I(58, 40, 28), hair = "short", stache = true });
        for (int i = 0; i < l.Count; i++) l[i].seed = 70 + i; return l;
    }
}
