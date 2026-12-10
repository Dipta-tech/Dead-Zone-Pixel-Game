using System;
using System.Drawing;

// Efek serangan boss DEAD ZONE: penanda area halus, asam, genangan, dan tentakel dari tanah. Memakai alat bantu FxArt.
public static class BossFx
{
    static float C01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static float L(float a, float b, float t) { return a + (b - a) * t; }

    static void Over(float[] b, int i, float r, float g, float bl, float al)
    {
        al = C01(al); if (al <= 0) return;
        float a0 = b[i + 3], a1 = al + a0 * (1 - al);
        b[i] = (r * al + b[i] * a0 * (1 - al)) / a1; b[i + 1] = (g * al + b[i + 1] * a0 * (1 - al)) / a1; b[i + 2] = (bl * al + b[i + 2] * a0 * (1 - al)) / a1; b[i + 3] = a1;
    }

    // 5 frame: sektor 100, sektor 120, lingkaran, persegi panjang, cincin. Putih (diwarnai lewat kode).
    public static Bitmap Tele(int size, int gut)
    {
        int cell = size + gut * 2, W = cell * 5; var b = new float[W * cell * 4]; float R = size * 0.5f;
        for (int f = 0; f < 5; f++)
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float u = (x + 0.5f - cell * 0.5f) / R, v = -(y + 0.5f - cell * 0.5f) / R, r = (float)Math.Sqrt(u * u + v * v), d; // d = jarak ke tepi (positif di dalam)
                    if (f < 2)
                    {
                        float h = (f == 0 ? 50f : 60f) * (float)Math.PI / 180f, a = Math.Abs((float)Math.Atan2(v, u));
                        float side = a < h ? r * (float)Math.Sin(Math.Min(h - a, Math.PI / 2)) : -r * (float)Math.Sin(Math.Min(a - h, Math.PI / 2));
                        d = Math.Min(0.985f - r, side);
                    }
                    else if (f == 3) d = Math.Min(0.99f - Math.Abs(u), 0.99f - Math.Abs(v));
                    else d = 0.985f - r;
                    if (d <= -0.01f) continue;
                    float aa = C01(d * R + 0.5f), edge = C01((0.022f - d) * R * 0.5f + 0.5f), glow = (float)Math.Exp(-Math.Max(0, d) / 0.10f);
                    float hatch = C01(((float)Math.Sin((u + v) * 24f) - 0.55f) * 4f) * 0.10f;
                    float al = f == 4 ? Math.Max(edge, glow * 0.5f) : Math.Max(edge, 0.30f + glow * 0.42f + hatch);
                    int i = (y * W + f * cell + x) * 4; b[i] = b[i + 1] = b[i + 2] = 255; b[i + 3] = al * aa;
                }
        return FxArt.Out(b, W, cell);
    }

    // berkas lembut untuk tracer: terang di pangkal (kiri), memudar ke ujung
    public static Bitmap Beam(int w, int h)
    {
        var b = new float[w * h * 4];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float v = Math.Abs((y + 0.5f) / h * 2 - 1); int i = (y * w + x) * 4;
                b[i] = b[i + 1] = b[i + 2] = 255; b[i + 3] = C01((1 - v) * 2.4f) * L(1f, 0.5f, x / (w - 1f));
            }
        return FxArt.Out(b, w, h);
    }

    static void AcidBlob(float[] b, int W, int ox, int cell, float cx, float cy, float R, float al0)
    {
        for (int y = Math.Max(0, (int)(cy - R - 2)); y < Math.Min(cell, cy + R + 2); y++)
            for (int x = Math.Max(0, (int)(cx - R - 2)); x < Math.Min(cell, cx + R + 2); x++)
            {
                float dx = (x + 0.5f - cx) / R, dy = (y + 0.5f - cy) / R, r = (float)Math.Sqrt(dx * dx + dy * dy), aa = C01((1 - r) * R + 0.5f); if (aa <= 0) continue;
                float z = (float)Math.Sqrt(Math.Max(0, 1 - r * r)), lit = C01(0.35f + (-dx * 0.45f - dy * 0.6f + z * 0.55f) * 0.75f), rim = C01((r - 0.80f) * 5f);
                float hx = dx + 0.35f, hy = dy + 0.42f, hl = C01(1 - (float)Math.Sqrt(hx * hx * 1.6f + hy * hy * 3f) * 3.4f);
                float cr = L(L(52, 196, lit), 24, rim * 0.75f), cg = L(L(112, 255, lit), 58, rim * 0.75f), cb = L(L(10, 62, lit), 8, rim * 0.75f);
                Over(b, (y * W + ox + x) * 4, L(cr, 250, hl), L(cg, 255, hl), L(cb, 214, hl), aa * al0);
            }
    }

    // 8 frame: gumpalan asam -> pecah menyebar -> habis
    public static Bitmap Spit(int cell, int frames)
    {
        int W = cell * frames; var b = new float[W * cell * 4];
        for (int f = 0; f < frames; f++)
        {
            float t = f / (float)(frames - 1);
            for (int p = 15; p >= 0; p--)
            {
                float a = FxArt.Hash(p, 1, 41) * 6.2832f, v = p == 0 ? 0 : L(0.12f, 0.43f, FxArt.Hash(p, 2, 41)), s = p == 0 ? 0.24f : L(0.05f, 0.14f, FxArt.Hash(p, 3, 41));
                float k = 1 - (float)Math.Pow(1 - t, 2), r = cell * s * (p == 0 ? 1 - t * 0.85f : (1 - t * 0.75f) * C01(0.25f + t * 5f));
                if (r < 1) continue;
                AcidBlob(b, W, f * cell, cell, cell * (0.5f + (float)Math.Cos(a) * v * (0.15f + k * 0.85f)), cell * (0.5f + (float)Math.Sin(a) * v * (0.15f + k * 0.85f)), r, C01((1 - t) * 3f + 0.12f));
            }
        }
        return FxArt.Out(b, W, cell);
    }

    public static Bitmap Glob(int cell) { var b = new float[cell * cell * 4]; AcidBlob(b, cell, 0, cell, cell * 0.5f, cell * 0.5f, cell * 0.46f, 1); return FxArt.Out(b, cell, cell); }

    // genangan asam: tepi tak beraturan, bibir terang, gelembung
    public static Bitmap Pool(int n)
    {
        var b = new float[n * n * 4];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n * 2 - 1, v = (y + 0.5f) / n * 2 - 1, r = (float)Math.Sqrt(u * u + v * v), a = (float)Math.Atan2(v, u);
                float e = 0.82f + (float)(Math.Sin(a * 3 + 1) * 0.06 + Math.Sin(a * 5 + 2.6) * 0.05 + Math.Sin(a * 9 + 0.7) * 0.025), d = e - r; if (d < -0.02f) continue;
                float aa = C01(d * n * 0.5f + 0.5f), nz = FxArt.Fbm(u * 3 + 5, v * 3 + 2, 51), lip = (float)Math.Exp(-Math.Max(0, d - 0.03f) / 0.05f), dark = C01((0.035f - d) * 30f);
                float k = C01(0.25f + nz * 0.7f - d * 0.15f + lip * 0.35f);
                Over(b, (y * n + x) * 4, L(L(34, 168, k), 18, dark), L(L(88, 240, k), 44, dark), L(L(8, 40, k), 6, dark), aa * L(0.80f, 0.95f, lip));
            }
        for (int p = 0; p < 26; p++)
        {
            float a = FxArt.Hash(p, 5, 52) * 6.2832f, rr = (float)Math.Sqrt(FxArt.Hash(p, 6, 52)) * 0.62f, R = n * L(0.012f, 0.05f, FxArt.Hash(p, 7, 52) * FxArt.Hash(p, 8, 52) + 0.1f);
            AcidBlob(b, n, 0, n, n * 0.5f * (1 + (float)Math.Cos(a) * rr), n * 0.5f * (1 + (float)Math.Sin(a) * rr), R, 0.9f);
        }
        return FxArt.Out(b, n, n);
    }

    // 3 bentuk tentakel yang menyembul dari tanah (pangkal di bawah), berduri di ujung dan berpenghisap
    public static Bitmap Tentacle(int w, int h)
    {
        int W = w * 3; var b = new float[W * h * 4];
        for (int f = 0; f < 3; f++)
        {
            const int N = 90; float dir = f == 1 ? -1 : 1, bend = f == 0 ? 0.20f : f == 1 ? 0.24f : 0.13f;
            for (int pass = 0; pass < 2; pass++)
                for (int s = 0; s < N; s++)
                {
                    float t = s / (N - 1f), cx = w * (0.5f + dir * (bend * (float)Math.Sin(t * 3.4f + f * 0.5f) - 0.1f * t)), cy = h * (0.985f - t * 0.9f);
                    float R = w * L(0.21f, 0.022f, (float)Math.Pow(t, 0.85)) + (pass == 0 ? w * 0.018f : 0);
                    for (int y = Math.Max(0, (int)(cy - R - 2)); y < Math.Min(h, cy + R + 2); y++)
                        for (int x = Math.Max(0, (int)(cx - R - 2)); x < Math.Min(w, cx + R + 2); x++)
                        {
                            float dx = (x + 0.5f - cx) / R, dy = (y + 0.5f - cy) / R, r = (float)Math.Sqrt(dx * dx + dy * dy), aa = C01((1 - r) * R + 0.5f); if (aa <= 0) continue;
                            int i = (y * W + f * w + x) * 4;
                            if (pass == 0) { Over(b, i, 22, 8, 34, aa); continue; }
                            float lit = C01(0.42f - dx * 0.62f + (1 - dx * dx) * 0.22f), band = 0.88f + 0.12f * (float)Math.Sin(t * 70f);
                            float nz = 0.85f + 0.3f * FxArt.Noise(x * 0.06f, y * 0.06f, 61 + f);
                            Over(b, i, L(52, 176, lit) * band * nz, L(16, 74, lit) * band * nz, L(86, 224, lit) * band * nz, aa);
                        }
                }
            for (int s = 0; s < 9; s++) // penghisap merah muda di sisi dalam
            {
                float t = 0.10f + s * 0.088f, cx = w * (0.5f + dir * (bend * (float)Math.Sin(t * 3.4f + f * 0.5f) - 0.1f * t)), cy = h * (0.985f - t * 0.9f), R0 = w * L(0.21f, 0.022f, (float)Math.Pow(t, 0.85)), R = R0 * 0.34f;
                cx += R0 * 0.42f;
                for (int y = (int)(cy - R - 1); y <= cy + R + 1; y++) for (int x = (int)(cx - R - 1); x <= cx + R + 1; x++)
                    {
                        if (x < 0 || y < 0 || x >= w || y >= h) continue;
                        float dx = (x + 0.5f - cx) / R, dy = (y + 0.5f - cy) / (R * 0.8f), r = (float)Math.Sqrt(dx * dx + dy * dy), aa = C01((1 - r) * R + 0.5f), hole = C01((0.5f - r) * 6f);
                        Over(b, (y * W + f * w + x) * 4, L(236, 92, hole), L(150, 22, hole), L(214, 84, hole), aa);
                    }
            }
        }
        // pudar di pangkal supaya menyatu dengan tanah
        for (int y = (int)(h * 0.93f); y < h; y++) for (int x = 0; x < W; x++) b[(y * W + x) * 4 + 3] *= C01((h - y) / (h * 0.07f));
        return FxArt.Out(b, W, h);
    }
}
