using System;
using System.Collections.Generic;

// Kilatan moncong senjata HD: 2 bentuk menyala + 2 bentuk memudar. Moncong di (PivotX, tengah), arah +x.
public static class Flash
{
    public const int Size = 256; public const double PivotX = 0.16;
    static double Hash(int n) { double s = Math.Sin(n * 127.1 + 311.7) * 43758.5453; return s - Math.Floor(s); }
    static double Noise(double t, int seed) { int i = (int)Math.Floor(t); double f = t - i; f = f * f * (3 - 2 * f); return Hash(i + seed * 57) * (1 - f) + Hash(i + 1 + seed * 57) * f; }

    // satu semburan api: meruncing di pangkal & ujung, tepinya bergerigi
    static double Jet(double x, double y, double deg, double len, double wid, int seed)
    {
        double a = deg * Math.PI / 180, u = x * Math.Cos(a) + y * Math.Sin(a), v = -x * Math.Sin(a) + y * Math.Cos(a), t = u / len;
        if (t <= -0.04 || t >= 1) return 0;
        double tt = Math.Max(0, t), shape = Math.Pow(tt + 0.05, 0.45) * Math.Pow(1 - tt, 0.8) * 1.5;
        double w = wid * shape * (0.65 + 0.7 * Noise(tt * 7, seed + (v > 0 ? 1 : 2)));
        if (w < 0.3) return 0;
        double q = v / w;
        double b = Math.Min(1, (t + 0.04) / 0.14); b = b * b * (3 - 2 * b); // pangkal halus
        return Math.Exp(-q * q * 1.6) * (1 - 0.55 * tt) * b;
    }

    static uint Ramp(double h)
    {
        if (h <= 0.03) return 0;
        h = Math.Min(1, (h - 0.03) / 0.97);
        int[] hs = { 0, 30, 60, 82, 100 };
        uint[] cs = { Cv.C(255, 60, 10, 0), Cv.C(255, 96, 20, 120), Cv.C(255, 168, 56, 225), Cv.C(255, 228, 150, 255), Cv.C(255, 252, 236, 255) };
        double p = h * 100;
        for (int i = 0; i < 4; i++) if (p <= hs[i + 1]) return Cv.Mix(cs[i], cs[i + 1], (p - hs[i]) / (hs[i + 1] - hs[i]));
        return cs[4];
    }

    public static List<Cv> Frames()
    {
        var res = new List<Cv>();
        for (int f = 0; f < 4; f++)
        {
            var c = new Cv(Size, Size); bool fade = f >= 2; int sd = 40 + f * 13; double ox = Size * PivotX, oy = Size * 0.5;
            for (int j = 0; j < Size; j++) for (int i = 0; i < Size; i++)
            {
                double x = i + 0.5 - ox, y = j + 0.5 - oy, r = Math.Sqrt(x * x + y * y), h = 0;
                if (!fade)
                {
                    h += 1.25 * Jet(x, y, f == 0 ? 1 : -2, f == 0 ? 205 : 180, 24, sd);
                    h += 0.95 * Jet(x, y, f == 0 ? 17 : -19, 128, 13, sd + 3) + 0.9 * Jet(x, y, f == 0 ? -20 : 15, 112, 12, sd + 5);
                    h += 0.8 * Jet(x, y, f == 0 ? 58 : 66, f == 0 ? 74 : 60, 9, sd + 7) + 0.8 * Jet(x, y, f == 0 ? -64 : -55, f == 0 ? 62 : 76, 9, sd + 9);
                    h += 1.1 * Math.Exp(-r * r / 320.0) + 0.16 * Math.Exp(-r * r / 2600.0);
                }
                else
                {
                    h += 0.62 * Jet(x - 14, y, f == 2 ? 3 : -4, 130, 15, sd) + 0.4 * Jet(x - 10, y, f == 2 ? -22 : 24, 70, 9, sd + 3);
                    h += 0.35 * Math.Exp(-r * r / 260.0);
                }
                // memudar ke tepi gambar supaya tidak terpotong
                double e = Math.Min(Math.Min(i, Size - 1 - i), Math.Min(j, Size - 1 - j)) / 14.0;
                c.p[i + j * Size] = Ramp(h * Math.Min(1, e));
            }
            res.Add(c);
        }
        return res;
    }
}
