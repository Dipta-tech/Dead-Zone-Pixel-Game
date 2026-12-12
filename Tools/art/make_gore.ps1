# DEAD ZONE - darah & asam realistis HD (menggantikan bercak kartun). Digambar per piksel dari "medan ketebalan" cairan
# (metaball genangan + tetesan memanjang + kabut percikan, tepi diacak noise), lalu diberi warna tipis/tebal, tepi kering
# yang lebih gelap, bayangan dari kemiringan permukaan, dan kilap basah (specular) dari kiri atas.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_gore.ps1
# Hasil (Resources/Art/hd, sel persegi + gutter 8 seperti aset HD lain):
#   blood_big.png   3 genangan besar (sel 528)     blood_small.png  6 bercak kecil (sel 272)
#   blood_hit.png   4 frame semburan tembakan (sel 272, menyembur ke kanan)
#   v3/monsters/gore_green.png  genangan isi perut bloater (784)   v3/monsters/acid_0..2.png  cipratan asam (528)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Gore
{
    const int G = 8;
    static Random rng;
    static double R(double a, double b) { return a + (b - a) * rng.NextDouble(); }
    static double Sm(double a, double b, double v) { v = Math.Max(0, Math.Min(1, (v - a) / (b - a))); return v * v * (3 - 2 * v); }
    static double L(double a, double b, double t) { return a + (b - a) * t; }

    // ---- noise
    static int seedN;
    static double Hash(int x, int y) { unchecked { int h = x * 374761393 + y * 668265263 + seedN * 982451653; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0x7fffffff) / (double)0x7fffffff; } }
    static double VN(double x, double y)
    {
        int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y); double fx = x - xi, fy = y - yi; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return L(L(Hash(xi, yi), Hash(xi + 1, yi), fx), L(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), fx), fy);
    }
    static double Fbm(double x, double y) { double s = 0, a = 0.5, f = 1; for (int i = 0; i < 5; i++) { s += a * VN(x * f, y * f); f *= 2.03; a *= 0.5; } return s; }

    // ---- bentuk cairan: gaussian anisotropik (dx,dy = arah memanjang)
    class Blob { public double x, y, r, a, dx = 1, dy = 0, st = 1; }
    static Blob B(double x, double y, double r, double a) { return new Blob { x = x, y = y, r = r, a = a }; }
    static Blob D(double x, double y, double r, double a, double ang, double st) { return new Blob { x = x, y = y, r = r, a = a, dx = Math.Cos(ang), dy = Math.Sin(ang), st = st }; }

    public class Pal { public double[] thin, thick, rim; public double gloss, edgeNoise, alpha; }
    public static Pal Blood() { return new Pal { thin = new double[] { 150, 14, 14 }, thick = new double[] { 62, 3, 5 }, rim = new double[] { 34, 1, 2 }, gloss = 0.85, edgeNoise = 0.32, alpha = 0.97 }; }
    public static Pal Acid() { return new Pal { thin = new double[] { 196, 214, 60 }, thick = new double[] { 104, 132, 16 }, rim = new double[] { 46, 52, 8 }, gloss = 1.0, edgeNoise = 0.36, alpha = 0.95 }; }

    // medan ketebalan -> warna; fade = pengali alpha (frame semburan)
    static int[] Render(int S, List<Blob> bl, Pal p, int seed, double fade, double bubbles)
    {
        seedN = seed; int N = S + 2 * G; var h = new double[S * S];
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                double u = (i + 0.5) / S - 0.5, v = (j + 0.5) / S - 0.5, s = 0;
                foreach (var b in bl)
                {
                    double ox = u - b.x, oy = v - b.y; if (Math.Abs(ox) > b.r * b.st * 3.2 || Math.Abs(oy) > b.r * b.st * 3.2) continue;
                    double along = ox * b.dx + oy * b.dy, side = -ox * b.dy + oy * b.dx;
                    double d2 = (along * along) / (b.st * b.st) + side * side; s += b.a * Math.Exp(-d2 / (b.r * b.r));
                }
                double n = Fbm(u * 9 + 3.1, v * 9 + 7.7) - 0.5, n2 = Fbm(u * 38 + 1.3, v * 38 + 5.2) - 0.5;
                h[j * S + i] = s * (1 + n * p.edgeNoise * 1.6 + n2 * 0.18);
            }
        const double thr = 0.5;
        var px = new int[N * N]; double lx = -0.48, ly = -0.58, lz = 0.66, hx = lx, hy = ly, hz = lz + 1; double hl = Math.Sqrt(hx * hx + hy * hy + hz * hz); hx /= hl; hy /= hl; hz /= hl;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                double v = h[j * S + i]; if (v < thr - 0.06) continue;
                double a = Sm(thr - 0.05, thr + 0.03, v), t = Math.Max(0, v - thr);
                double gx = (h[j * S + Math.Min(S - 1, i + 1)] - h[j * S + Math.Max(0, i - 1)]) * 0.5, gy = (h[Math.Min(S - 1, j + 1) * S + i] - h[Math.Max(0, j - 1) * S + i]) * 0.5;
                double k = 15.0 * 512 / S, nx = -gx * k, ny = -gy * k, nz = 1, nl = Math.Sqrt(nx * nx + ny * ny + nz * nz); nx /= nl; ny /= nl; nz /= nl;
                double thick = Sm(0.0, 0.7, t), rim = Sm(0.0, 0.04, t) * (1 - Sm(0.05, 0.16, t));
                double var = (Fbm((double)i / S * 22, (double)j / S * 22) - 0.5) * 0.22;
                double[] c = new double[3];
                for (int q = 0; q < 3; q++) { c[q] = L(p.thin[q], p.thick[q], thick); c[q] = L(c[q], p.rim[q], rim * 0.55); c[q] *= 1 + var; }
                double dif = 0.78 + 0.32 * Math.Max(0, nx * lx + ny * ly + nz * lz);
                double spec = Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 46) * p.gloss * Sm(0.02, 0.12, t);
                double spec2 = Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 8) * 0.12 * p.gloss * Sm(0.02, 0.2, t);
                if (bubbles > 0) // gelembung asam: cincin terang kecil di bagian tebal
                {
                    double bn = Fbm((double)i / S * 60 + 11, (double)j / S * 60 + 3);
                    if (bn > 0.66 && t > 0.15) { double ring = Sm(0.66, 0.69, bn) * (1 - Sm(0.71, 0.75, bn)); spec += ring * bubbles * 0.8; dif *= 1 - Sm(0.69, 0.74, bn) * 0.25; }
                }
                double al = a * L(0.72, p.alpha, Sm(0, 0.25, t)) * fade;
                int r = Cl(c[0] * dif + 255 * (spec + spec2)), g = Cl(c[1] * dif + 255 * (spec + spec2)), b2 = Cl(c[2] * dif + 245 * (spec + spec2));
                px[(j + G) * N + i + G] = (Cl(al * 255) << 24) | (r << 16) | (g << 8) | b2;
            }
        return px;
    }
    static int Cl(double v) { return v < 0 ? 0 : v > 255 ? 255 : (int)v; }

    static void Save(string path, List<int[]> frames, int S)
    {
        int N = S + 2 * G; var bmp = new Bitmap(N * frames.Count, N, PixelFormat.Format32bppArgb); var all = new int[bmp.Width * N];
        for (int f = 0; f < frames.Count; f++) for (int y = 0; y < N; y++) Array.Copy(frames[f], y * N, all, y * bmp.Width + f * N, N);
        var d = bmp.LockBits(new Rectangle(0, 0, bmp.Width, N), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(all, 0, d.Scan0, all.Length); bmp.UnlockBits(d);
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)); bmp.Save(path, ImageFormat.Png); Console.WriteLine(path);
    }

    // ---- komposisi
    static List<Blob> Splat(double size, int lobes, int drops, int mist, double reach)
    {
        var bl = new List<Blob>();
        double ang0 = R(0, 6.28);
        bl.Add(B(R(-0.02, 0.02), R(-0.02, 0.02), size, 1.15));
        for (int i = 0; i < lobes; i++) { double a = ang0 + i * 6.28 / lobes + R(-0.4, 0.4), d = size * R(0.55, 1.1); bl.Add(D(Math.Cos(a) * d, Math.Sin(a) * d, size * R(0.35, 0.7), R(0.7, 1.0), a, R(1.0, 1.8))); }
        for (int i = 0; i < drops; i++)
        {
            double a = R(0, 6.28), d = R(size * 1.4, reach), r = R(0.008, 0.028) * (1.2 - d / reach * 0.5);
            bl.Add(D(Math.Cos(a) * d, Math.Sin(a) * d, r, R(0.75, 1.1), a, R(1.3, 3.2))); // tetesan memanjang menjauhi pusat
            if (rng.NextDouble() < 0.4) bl.Add(D(Math.Cos(a) * (d - r * 3), Math.Sin(a) * (d - r * 3), r * 0.45, 0.8, a, 3.5)); // ekor
        }
        for (int i = 0; i < mist; i++) { double a = R(0, 6.28), d = R(size * 1.2, reach * 1.05); bl.Add(B(Math.Cos(a) * d, Math.Sin(a) * d, R(0.003, 0.008), R(0.7, 1.0))); }
        return bl;
    }
    static List<Blob> Spray(int f)
    {
        var bl = new List<Blob>(); double t = (f + 1) / 4.0;
        bl.Add(D(0.02 + 0.06 * t, 0, 0.05 * (1.2 - t * 0.6), 1.0, 0, 1.6)); // gumpalan di titik kena
        for (int i = 0; i < 26; i++)
        {
            double a = R(-0.55, 0.55) * (0.6 + t * 0.6), d = R(0.05, 0.46) * (0.45 + t * 0.85), r = R(0.006, 0.02) * (1.1 - t * 0.4);
            bl.Add(D(Math.Cos(a) * d, Math.Sin(a) * d, r, R(0.75, 1.05), a, R(1.5, 3.5) * (0.6 + t)));
        }
        for (int i = 0; i < 40; i++) { double a = R(-0.7, 0.7), d = R(0.04, 0.46) * (0.3 + t * 0.8); bl.Add(B(Math.Cos(a) * d, Math.Sin(a) * d, R(0.003, 0.007), R(0.6, 0.95))); }
        return bl;
    }

    public static void All(string dir)
    {
        var blood = Blood(); var acid = Acid();
        rng = new Random(9101); var big = new List<int[]>(); for (int i = 0; i < 3; i++) big.Add(Render(512, Splat(R(0.13, 0.16), 7 + i, 18 + i * 4, 70, 0.46), blood, 100 + i, 1, 0));
        Save(dir + "/blood_big.png", big, 512);
        rng = new Random(9202); var sm = new List<int[]>(); for (int i = 0; i < 6; i++) sm.Add(Render(256, Splat(R(0.09, 0.13), 4 + i % 3, 8 + i, 26, 0.42), blood, 200 + i, 1, 0));
        Save(dir + "/blood_small.png", sm, 256);
        rng = new Random(9303); var hit = new List<int[]>(); double[] fade = { 1.0, 0.92, 0.7, 0.4 }; for (int f = 0; f < 4; f++) hit.Add(Render(256, Spray(f), blood, 300 + f, fade[f], 0));
        Save(dir + "/blood_hit.png", hit, 256);
        rng = new Random(9404);
        var gg = Splat(0.17, 9, 30, 90, 0.47);
        for (int i = 0; i < 9; i++) { double a = R(0, 6.28), d = R(0.02, 0.2); gg.Add(D(Math.Cos(a) * d, Math.Sin(a) * d, R(0.012, 0.03), 1.6, a, R(1, 2))); } // gumpalan isi perut (lebih tebal)
        Save(dir + "/v3/monsters/gore_green.png", new List<int[]> { Render(768, gg, acid, 400, 1, 1) }, 768);
        for (int i = 0; i < 3; i++) { rng = new Random(9505 + i); Save(dir + "/v3/monsters/acid_" + i + ".png", new List<int[]> { Render(512, Splat(R(0.1, 0.14), 5 + i, 16, 50, 0.45), acid, 500 + i, 1, 1) }, 512); }
    }
}
'@
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
[Gore]::All((Join-Path $root 'Assets/DeadZone/Resources/Art/hd'))
