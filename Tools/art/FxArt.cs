using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

// Efek HD DEAD ZONE: bola api ledakan, kepulan asap/debu, dan pendar cahaya halus. Dibuat dari nol (noise + gumpalan bola).
public static class FxArt
{
    internal static float Hash(int x, int y, int z) { uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
    static float S(float t) { return t * t * (3 - 2 * t); }
    static float L(float a, float b, float t) { return a + (b - a) * t; }
    static float C01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    internal static float Noise(float x, float y, int z)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float u = S(x - ix), v = S(y - iy);
        return L(L(Hash(ix, iy, z), Hash(ix + 1, iy, z), u), L(Hash(ix, iy + 1, z), Hash(ix + 1, iy + 1, z), u), v);
    }
    internal static float Fbm(float x, float y, int z) { return Noise(x, y, z) * 0.5f + Noise(x * 2.1f, y * 2.1f, z + 7) * 0.28f + Noise(x * 4.3f, y * 4.3f, z + 13) * 0.15f + Noise(x * 8.9f, y * 8.9f, z + 19) * 0.07f; }

    static readonly float[][] Ramp = {
        new[] { 0f, 30f, 27f, 26f }, new[] { 0.22f, 52f, 44f, 40f }, new[] { 0.36f, 112f, 34f, 14f }, new[] { 0.5f, 214f, 74f, 14f },
        new[] { 0.66f, 255f, 146f, 30f }, new[] { 0.82f, 255f, 214f, 98f }, new[] { 1f, 255f, 250f, 226f } };
    static void Heat(float t, float[] o)
    {
        t = C01(t); int i = 1; while (i < Ramp.Length - 1 && t > Ramp[i][0]) i++;
        float k = C01((t - Ramp[i - 1][0]) / (Ramp[i][0] - Ramp[i - 1][0]));
        for (int c = 0; c < 3; c++) o[c] = L(Ramp[i - 1][c + 1], Ramp[i][c + 1], k);
    }

    // bola api: gumpalan bola mengembang, putih -> kuning -> jingga -> asap gelap yang naik & pudar
    public static Bitmap Blast(int cell, int frames)
    {
        int W = cell * frames; var buf = new float[W * cell * 4]; var col = new float[3];
        const int N = 46;
        for (int f = 0; f < frames; f++)
        {
            float t = (f + 0.6f) / frames, grow = 1f - (float)Math.Pow(1f - t, 3.2);
            for (int p = 0; p < N; p++)
            {
                float a = Hash(p, 1, 5) * 6.2832f, rr = (float)Math.Sqrt(Hash(p, 2, 5)), sz = L(0.10f, 0.2f, Hash(p, 3, 5)) * (1.25f - rr * 0.45f);
                float cx = cell * (0.5f + (float)Math.Cos(a) * rr * 0.29f * grow), cy = cell * (0.55f + (float)Math.Sin(a) * rr * 0.25f * grow - t * t * 0.12f);
                float R = cell * sz * (0.35f + 0.65f * grow) * (1f + t * 0.25f);
                float life = L(0.72f, 1f, Hash(p, 4, 5)), fade = C01((life - t) / 0.42f);            // gumpalan tepi pudar lebih dulu
                float heat = 1.18f - t * L(1.5f, 2.3f, Hash(p, 6, 5)) - rr * 0.22f;
                if (fade <= 0) continue;
                int x0 = Math.Max(0, (int)(cx - R * 1.3f)), x1 = Math.Min(cell - 1, (int)(cx + R * 1.3f)), y0 = Math.Max(0, (int)(cy - R * 1.3f)), y1 = Math.Min(cell - 1, (int)(cy + R * 1.3f));
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float dx = (x - cx) / R, dy = (y - cy) / R, n = Fbm(dx * 2.3f + p * 3.7f, dy * 2.3f + p * 1.9f - t * 2f, p);
                        float d = (float)Math.Sqrt(dx * dx + dy * dy) + (n - 0.5f) * 0.75f;
                        float al = C01((1f - d) / 0.3f); if (al <= 0) continue;
                        al *= C01(fade * 1.6f - (1f - n) * (1f - fade) * 1.4f);                            // terkikis noise saat menghilang
                        float z = (float)Math.Sqrt(Math.Max(0f, 1f - d * d)), lit = C01(0.45f + (-dx * 0.4f - dy * 0.6f) * 0.6f + z * 0.25f);
                        float h = heat + (z - 0.55f) * 0.4f + (n - 0.5f) * 0.55f;
                        Heat(h, col);
                        float sh = L(0.55f + lit * 0.95f, 1f, C01((h - 0.3f) * 3f));
                        int i = (y * W + f * cell + x) * 4;
                        for (int c = 0; c < 3; c++) buf[i + c] = L(buf[i + c], Math.Min(255f, col[c] * sh), al);
                        buf[i + 3] += (1f - buf[i + 3]) * al;
                    }
            }
            // percikan bara melesat keluar
            for (int p = 0; p < 34; p++)
            {
                float a = Hash(p, 11, 3) * 6.2832f, v = L(0.2f, 0.48f, Hash(p, 12, 3)), life = L(0.35f, 0.8f, Hash(p, 13, 3)); if (t > life) continue;
                float k = 1f - (float)Math.Pow(1f - t, 2.4), k0 = 1f - (float)Math.Pow(1f - Math.Max(0f, t - 0.05f), 2.4);
                for (int s = 0; s < 14; s++)
                {
                    float q = L(k0, k, s / 13f) * v; float px = cell * (0.5f + (float)Math.Cos(a) * q), py = cell * (0.54f + (float)Math.Sin(a) * q * 0.9f + t * t * 0.1f), r = cell * 0.0065f * (0.5f + s / 26f);
                    for (int y = (int)(py - 3); y <= py + 3; y++) for (int x = (int)(px - 3); x <= px + 3; x++)
                        {
                            if (x < 0 || y < 0 || x >= cell || y >= cell) continue;
                            float al = C01(r + 0.7f - (float)Math.Sqrt((x - px) * (x - px) + (y - py) * (y - py))) * C01((life - t) * 5f);
                            int i = (y * W + f * cell + x) * 4; buf[i] = L(buf[i], 255, al); buf[i + 1] = L(buf[i + 1], 196, al); buf[i + 2] = L(buf[i + 2], 92, al); buf[i + 3] += (1f - buf[i + 3]) * al;
                        }
                }
            }
        }
        return Out(buf, W, cell);
    }

    // kepulan debu/asap netral (diwarnai lewat kode): mengembang lalu terkikis
    public static Bitmap Smoke(int cell, int frames)
    {
        int W = cell * frames; var buf = new float[W * cell * 4];
        for (int f = 0; f < frames; f++)
        {
            float t = (f + 0.4f) / frames, grow = 0.5f + 0.5f * (1f - (float)Math.Pow(1f - t, 2.2));
            for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                {
                    float u = (x + 0.5f) / cell * 2 - 1, v = (y + 0.5f) / cell * 2 - 1, dn = 0, lit = 0;
                    for (int p = 0; p < 12; p++)
                    {
                        float a = p * 0.5712f * 4.2f, rr = p < 2 ? 0.08f * p : L(0.24f, 0.46f, Hash(p, 2, 4)) * grow, dx = u - (float)Math.Cos(a) * rr, dy = v - (float)Math.Sin(a) * rr, r = grow * L(0.24f, 0.44f, Hash(p, 1, 4));
                        float d2 = (dx * dx + dy * dy) / (r * r); if (d2 >= 1) continue;
                        float k = (1 - d2) * (1 - d2); dn += k; lit += k * (-dx * 0.5f - dy * 0.8f) / r;
                    }
                    if (dn <= 0.001f) continue;
                    float n = Fbm(u * 2.6f + 9, v * 2.6f + t * 1.5f, 31);
                    float al = C01(dn * 1.2f - (1f - n) * (0.6f + t * 1.1f)) * (1f - t * t * 0.75f);
                    float sh = C01(0.76f + lit / dn * 0.35f + (n - 0.5f) * 0.5f) * 255f;
                    int i = (y * W + f * cell + x) * 4; buf[i] = buf[i + 1] = buf[i + 2] = sh; buf[i + 3] = al * 0.9f;
                }
        }
        return Out(buf, W, cell);
    }

    // pendar halus pengganti glow 32 px: profil sama dengan aslinya
    public static Bitmap Glow(int size, int gutter)
    {
        int W = size + gutter * 2; var buf = new float[W * W * 4];
        for (int y = 0; y < W; y++) for (int x = 0; x < W; x++)
            {
                float dx = (x + 0.5f - W * 0.5f) / (size * 0.5f), dy = (y + 0.5f - W * 0.5f) / (size * 0.5f), d = C01((float)Math.Sqrt(dx * dx + dy * dy));
                int i = (y * W + x) * 4; buf[i] = buf[i + 1] = buf[i + 2] = 255; buf[i + 3] = (float)Math.Pow(1 - d, 1.75) * 0.96f;
            }
        return Out(buf, W, W);
    }

    internal static Bitmap Out(float[] b, int w, int h)
    {
        var o = new byte[w * h * 4];
        for (int i = 0; i < w * h; i++) { o[i * 4] = (byte)b[i * 4 + 2]; o[i * 4 + 1] = (byte)b[i * 4 + 1]; o[i * 4 + 2] = (byte)b[i * 4]; o[i * 4 + 3] = (byte)(C01(b[i * 4 + 3]) * 255f + 0.5f); }
        var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb); var d = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        Marshal.Copy(o, 0, d.Scan0, o.Length); bmp.UnlockBits(d); return bmp;
    }
}
