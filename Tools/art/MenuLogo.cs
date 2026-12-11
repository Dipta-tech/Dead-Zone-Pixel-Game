// DEAD ZONE - logo judul: huruf stensil militer berwarna tulang yang aus dan tersayat, ZONE merah bata redup dengan O lingkar bidik.
// Dipakai oleh make_menu.ps1 (C# 5, System.Drawing).
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class Nz
{
    static float H(int x, int y, int s)
    {
        unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f; }
    }
    public static float V(float x, float y, int s)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = H(ix, iy, s), b = H(ix + 1, iy, s), c = H(ix, iy + 1, s), d = H(ix + 1, iy + 1, s); return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    public static float F(float x, float y, int s, int oct)
    {
        float v = 0, a = 0.5f, n = 0; for (int i = 0; i < oct; i++) { v += a * V(x, y, s + i * 17); n += a; a *= 0.5f; x = x * 2.03f + 11.3f; y = y * 2.03f + 5.7f; } return v / n;
    }
    // garis retak: mendekati 1 tepat di tengah garis
    public static float Crack(float x, float y, int s, float w) { float v = Math.Abs(F(x, y, s, 4) - 0.5f); return Math.Max(0, 1 - v / w); }
    public static float C01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    public static float L(float a, float b, float t) { return a + (b - a) * t; }
    public static float S(float a, float b, float v) { v = C01((v - a) / (b - a)); return v * v * (3 - 2 * v); }

    public static float[] Alpha(Bitmap b)
    {
        int w = b.Width, h = b.Height; var r = new float[w * h]; var px = Get(b); for (int i = 0; i < r.Length; i++) r[i] = ((px[i] >> 24) & 255) / 255f; return r;
    }
    public static int[] Get(Bitmap b)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var px = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, px, 0, px.Length); b.UnlockBits(d); return px;
    }
    public static void Set(Bitmap b, int[] px)
    {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(px, 0, d.Scan0, px.Length); b.UnlockBits(d);
    }
    public static float[] Blur(float[] a, int w, int h, int r)
    {
        var t = new float[a.Length]; var o = (float[])a.Clone();
        for (int pass = 0; pass < 2; pass++)
        {
            for (int y = 0; y < h; y++) { float s = 0; for (int x = -r; x < w; x++) { if (x + r < w) s += o[y * w + x + r]; if (x - r - 1 >= 0) s -= o[y * w + x - r - 1]; if (x >= 0) t[y * w + x] = s / (2 * r + 1); } }
            for (int x = 0; x < w; x++) { float s = 0; for (int y = -r; y < h; y++) { if (y + r < h) s += t[(y + r) * w + x]; if (y - r - 1 >= 0) s -= t[(y - r - 1) * w + x]; if (y >= 0) o[y * w + x] = s / (2 * r + 1); } }
        }
        return o;
    }
    public static int Rgb(float a, float r, float g, float b) { return ((int)(C01(a) * 255) << 24) | ((int)(C01(r) * 255) << 16) | ((int)(C01(g) * 255) << 8) | (int)(C01(b) * 255); }
}

public static class MenuLogo
{
    const int W = 1600, H = 760;

    static void Word(GraphicsPath to, string s, RectangleF box)
    {
        using (var p = new GraphicsPath()) using (var ff = new FontFamily("Impact"))
        {
            p.AddString(s, ff, 0, 400, new PointF(0, 0), StringFormat.GenericTypographic); var b = p.GetBounds();
            using (var m = new Matrix()) { m.Translate(box.X, box.Y); m.Scale(box.Width / b.Width, box.Height / b.Height); m.Translate(-b.X, -b.Y); p.Transform(m); } to.AddPath(p, false);
        }
    }

    static Bitmap Draw(Action<Graphics> f) { var b = new Bitmap(W, H, PixelFormat.Format32bppArgb); using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; f(g); } return b; }
    static float At(float[] a, int x, int y) { return x < 0 || y < 0 || x >= W || y >= H ? 0 : a[y * W + x]; }

    public static void Make(string dst)
    {
        var clear = new SolidBrush(Color.FromArgb(0, 0, 0, 0)); float[] lx = { 120, 478, 786, 1142 }, lw = { 326, 276, 344, 326 };
        // DEAD: huruf stensil militer (celah tipis di tengah lengkung D dan puncak A)
        var top = Draw(g =>
        {
            for (int i = 0; i < 4; i++) using (var p = new GraphicsPath(FillMode.Winding)) { p.FillMode = FillMode.Alternate; Word(p, "DEAD".Substring(i, 1), new RectangleF(lx[i], 70, lw[i], 400)); g.FillPath(Brushes.White, p); }
            g.CompositingMode = CompositingMode.SourceCopy; foreach (int i in new[] { 0, 2, 3 }) g.FillRectangle(clear, lx[i] + lw[i] / 2 - 8, 60, 16, 420);
        });
        // ZONE: lebih kecil dan renggang, diapit garis; O = lingkar bidik
        var bot = Draw(g =>
        {
            float y = 556, h = 138; string s = "Z NE"; float[] x = { 456, 634, 836, 1020 }, w = { 118, 138, 126, 108 };
            for (int i = 0; i < 4; i++) { if (i == 1) continue; using (var p = new GraphicsPath()) { Word(p, s.Substring(i, 1), new RectangleF(x[i], y, w[i], h)); g.FillPath(Brushes.White, p); } }
            float cx = 705, cy = y + h / 2, R = 57; using (var pn = new Pen(Color.White, 22)) for (int i = 0; i < 4; i++) g.DrawArc(pn, cx - R, cy - R, R * 2, R * 2, i * 90 + 9, 72); g.FillEllipse(Brushes.White, cx - 9, cy - 9, 18, 18);
        });
        var line = Draw(g => { float y = 625; foreach (int s in new[] { 0, 1 }) { float a = s == 0 ? 120 : 1180, b = s == 0 ? 404 : 1468; g.FillRectangle(Brushes.White, a, y - 3, b - a, 6); for (int i = 0; i < 3; i++) g.FillRectangle(Brushes.White, (s == 0 ? a : b - 8) + (s == 0 ? i * 20 : -i * 20), y - 18, 8, 36); } });

        var A0 = Nz.Alpha(top); var B = Nz.Alpha(bot); var L = Nz.Alpha(line); var A = new float[W * H];
        // sayatan miring: bagian bawah DEAD bergeser sedikit, seperti huruf yang terbelah
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float d = y - (352 - (x - 120) * 0.105f) - (Nz.V(x / 60f, 1, 3) - 0.5f) * 5; float gap = Nz.S(3.5f, 5.5f, Math.Abs(d));
                A[y * W + x] = (d < 0 ? At(A0, x, y) : At(A0, x - 13, y - 3)) * gap;
            }
        // cat aus: bintik halus, bercak besar, dan goresan tipis
        for (int i = 0; i < A.Length; i++)
        {
            int x = i % W, y = i / W; float fine = Nz.F(x / 7f, y / 7f, 5, 3), patch = Nz.F(x / 95f, y / 80f, 14, 4), scr = Nz.F(x / 160f + y / 34f, y / 3.2f - x / 60f, 23, 3);
            float wear = Nz.S(0.50f, 0.66f, patch) * 0.30f; float keep = Nz.S(0.17f + wear, 0.25f + wear, fine) * (1 - 0.8f * Nz.S(0.70f, 0.74f, scr)); A[i] *= keep; B[i] *= Nz.S(0.17f + wear * 0.7f, 0.25f + wear * 0.7f, fine); L[i] *= Nz.S(0.24f + wear, 0.32f + wear, fine);
        }
        var all = new float[A.Length]; for (int i = 0; i < all.Length; i++) all[i] = Math.Max(Math.Max(A[i], B[i]), L[i]);
        var near = Nz.Blur(all, W, H, 5); var far = Nz.Blur(all, W, H, 22); var px = new int[W * H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int i = y * W + x; float a = Math.Max(Nz.C01(At(near, x - 3, y - 5) * 0.75f), Nz.C01(far[i] * 0.6f)), r = 0.02f, g = 0.017f, b = 0.02f; // bayangan gelap lembut, tanpa pendar
                float cloud = Nz.F(x / 140f, y / 110f, 41, 4), tex = 0.90f + 0.22f * (Nz.F(x / 13f, y / 13f, 43, 3) - 0.5f);
                if (A[i] > 0.004f)
                {
                    float t = (y - 70) / 400f, rust = Nz.S(0.60f, 1.05f, t * 0.75f + cloud * 0.55f) * 0.75f, k = tex * Nz.L(1f, 0.80f, t);
                    r = Nz.L(r, Nz.L(0.80f, 0.50f, rust) * k, A[i]); g = Nz.L(g, Nz.L(0.76f, 0.29f, rust) * k, A[i]); b = Nz.L(b, Nz.L(0.69f, 0.23f, rust) * k, A[i]);
                }
                float z = B[i]; if (z > 0.004f) { float k = tex * (0.92f + 0.2f * (cloud - 0.5f)); r = Nz.L(r, 0.63f * k, z); g = Nz.L(g, 0.29f * k, z); b = Nz.L(b, 0.22f * k, z); }
                z = L[i] * 0.8f; if (z > 0.004f) { r = Nz.L(r, 0.58f, z); g = Nz.L(g, 0.54f, z); b = Nz.L(b, 0.49f, z); }
                px[i] = Nz.Rgb(Math.Max(a, all[i]), r, g, b);
            }
        using (var o = new Bitmap(W, H, PixelFormat.Format32bppArgb)) { Nz.Set(o, px); o.Save(dst, ImageFormat.Png); }
    }
}
