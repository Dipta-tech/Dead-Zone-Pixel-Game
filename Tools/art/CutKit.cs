// DEAD ZONE - alat lukis untuk gambar cutscene pembuka (dipakai CutScenes.cs dan CutPeople.cs).
// Ditulis untuk kompiler C# 5 milik Windows PowerShell (tanpa =>, $"", out var).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class CutKit
{
    public static string Dir;

    public static int Cl(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
    public static Color C(int a, int r, int g, int b) { return Color.FromArgb(Cl(a), Cl(r), Cl(g), Cl(b)); }
    public static Color C(int r, int g, int b) { return Color.FromArgb(255, Cl(r), Cl(g), Cl(b)); }
    public static Color A(Color c, int a) { return Color.FromArgb(Cl(a), c.R, c.G, c.B); }
    public static Color Mix(Color a, Color b, float t) { return Color.FromArgb(Cl((int)(a.A + (b.A - a.A) * t)), Cl((int)(a.R + (b.R - a.R) * t)), Cl((int)(a.G + (b.G - a.G) * t)), Cl((int)(a.B + (b.B - a.B) * t))); }
    public static Color Mul(Color c, float k) { return Color.FromArgb(c.A, Cl((int)(c.R * k)), Cl((int)(c.G * k)), Cl((int)(c.B * k))); }
    public static float Rf(Random r, float a, float b) { return a + (b - a) * (float)r.NextDouble(); }

    public static Bitmap New(int w, int h) { return new Bitmap(w, h, PixelFormat.Format32bppArgb); }
    public static Graphics G(Bitmap b)
    {
        var g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingQuality = CompositingQuality.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        return g;
    }

    public static PointF[] Pts(float[] xy) { var p = new PointF[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new PointF(xy[i * 2], xy[i * 2 + 1]); return p; }
    public static GraphicsPath Poly(params float[] xy) { var p = new GraphicsPath(); p.AddPolygon(Pts(xy)); return p; }
    public static GraphicsPath Blob(float tension, params float[] xy) { var p = new GraphicsPath(); p.AddClosedCurve(Pts(xy), tension); return p; }
    public static GraphicsPath Oval(float x, float y, float rx, float ry) { var p = new GraphicsPath(); p.AddEllipse(x - rx, y - ry, rx * 2, ry * 2); return p; }
    public static GraphicsPath Box(float x, float y, float w, float h) { var p = new GraphicsPath(); p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
    public static GraphicsPath RBox(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath(); r = Math.Min(r, Math.Min(w, h) * 0.5f); if (r < 0.5f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, r * 2, r * 2, 180, 90); p.AddArc(x + w - r * 2, y, r * 2, r * 2, 270, 90); p.AddArc(x + w - r * 2, y + h - r * 2, r * 2, r * 2, 0, 90); p.AddArc(x, y + h - r * 2, r * 2, r * 2, 90, 90); p.CloseFigure(); return p;
    }

    public static void Fill(Graphics g, GraphicsPath p, Color c) { using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    public static void FillP(Graphics g, Color c, params float[] xy) { using (var p = Poly(xy)) Fill(g, p, c); }
    public static void Rect(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
    public static void Ell(Graphics g, Color c, float x, float y, float rx, float ry) { using (var b = new SolidBrush(c)) g.FillEllipse(b, x - rx, y - ry, rx * 2, ry * 2); }
    public static void Line(Graphics g, Color c, float w, float x0, float y0, float x1, float y1) { using (var p = new Pen(c, w)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLine(p, x0, y0, x1, y1); } }
    public static void Lines(Graphics g, Color c, float w, params float[] xy) { using (var p = new Pen(c, w)) { p.LineJoin = LineJoin.Round; p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLines(p, Pts(xy)); } }
    public static void Curve(Graphics g, Color c, float w, params float[] xy) { using (var p = new Pen(c, w)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawCurve(p, Pts(xy), 0.5f); } }

    // gradien linear pada bentuk; ang 90 = atas -> bawah
    public static void Shade(Graphics g, GraphicsPath p, Color a, Color b, float ang)
    {
        var r = p.GetBounds(); r.Inflate(2, 2);
        using (var br = new LinearGradientBrush(r, a, b, ang)) g.FillPath(br, p);
    }
    public static void VGrad(Graphics g, float x, float y, float w, float h, Color top, Color bot)
    {
        using (var br = new LinearGradientBrush(new RectangleF(x, y - 1, w, h + 2), top, bot, 90f)) g.FillRectangle(br, x, y, w, h);
    }
    public static void HGrad(Graphics g, float x, float y, float w, float h, Color l, Color r)
    {
        using (var br = new LinearGradientBrush(new RectangleF(x - 1, y, w + 2, h), l, r, 0f)) g.FillRectangle(br, x, y, w, h);
    }
    // cahaya lembut (elips bergradien ke transparan)
    public static void Glow(Graphics g, float x, float y, float rx, float ry, Color c, int a)
    {
        if (rx < 1 || ry < 1) return;
        using (var p = new GraphicsPath())
        {
            p.AddEllipse(x - rx, y - ry, rx * 2, ry * 2);
            using (var b = new PathGradientBrush(p)) { b.CenterColor = A(c, a); b.SurroundColors = new[] { A(c, 0) }; g.FillPath(b, p); }
        }
    }
    // cahaya rim: bagian bentuk yang tidak tertutup salinannya yang digeser (dx, dy)
    public static void Rim(Graphics g, GraphicsPath p, Color c, float dx, float dy)
    {
        using (var q = (GraphicsPath)p.Clone())
        using (var m = new Matrix())
        {
            m.Translate(dx, dy); q.Transform(m);
            using (var rg = new Region(p)) { rg.Exclude(q); using (var b = new SolidBrush(c)) g.FillRegion(b, rg); }
        }
    }
    // isi bayangan/kilau di dalam bentuk saja
    public static void Inside(Graphics g, GraphicsPath p, Action<Graphics> paint)
    {
        var st = g.Save(); g.SetClip(p, CombineMode.Intersect); paint(g); g.Restore(st);
    }
    // sorot cahaya berbentuk kerucut dari (x,y) ke bawah selebar w sampai y1
    public static void Beam(Graphics g, float x, float y, float w0, float w1, float y1, Color c, int a)
    {
        using (var p = Poly(x - w0, y, x + w0, y, x + w1, y1, x - w1, y1))
        using (var br = new LinearGradientBrush(new RectangleF(x - w1, y - 1, w1 * 2, y1 - y + 2), A(c, a), A(c, 0), 90f)) g.FillPath(br, p);
    }

    public static void Text(Graphics g, string s, string font, float size, FontStyle st, Color c, float x, float y, float spacing, bool center)
    {
        using (var f = new Font(font, size, st, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(c))
        {
            if (spacing <= 0f)
            {
                var sz = g.MeasureString(s, f, PointF.Empty, StringFormat.GenericTypographic);
                g.DrawString(s, f, b, center ? x - sz.Width * 0.5f : x, y, StringFormat.GenericTypographic); return;
            }
            float tot = 0; var ws = new float[s.Length];
            for (int i = 0; i < s.Length; i++) { ws[i] = s[i] == ' ' ? size * 0.32f : g.MeasureString(s[i].ToString(), f, PointF.Empty, StringFormat.GenericTypographic).Width; tot += ws[i] + (i < s.Length - 1 ? spacing : 0); }
            float cx = center ? x - tot * 0.5f : x;
            for (int i = 0; i < s.Length; i++) { g.DrawString(s[i].ToString(), f, b, cx, y, StringFormat.GenericTypographic); cx += ws[i] + spacing; }
        }
    }
    public static GraphicsPath TextPath(string s, string font, float size, FontStyle st, float x, float y, bool center)
    {
        var p = new GraphicsPath();
        using (var ff = new FontFamily(font)) p.AddString(s, ff, (int)st, size, new PointF(0, 0), StringFormat.GenericTypographic);
        var r = p.GetBounds(); using (var m = new Matrix()) { m.Translate(center ? x - r.Width * 0.5f - r.X : x - r.X, y - r.Y); p.Transform(m); }
        return p;
    }

    // ---- olah piksel
    public static int[] Get(Bitmap b) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var a = new int[b.Width * b.Height]; Marshal.Copy(d.Scan0, a, 0, a.Length); b.UnlockBits(d); return a; }
    public static void Set(Bitmap b, int[] a) { var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(a, 0, d.Scan0, a.Length); b.UnlockBits(d); }

    // butiran film; alpha tetap
    public static void Grain(Bitmap b, int amt, int seed)
    {
        var a = Get(b); var r = new Random(seed);
        for (int i = 0; i < a.Length; i++)
        {
            int v = a[i]; int al = (v >> 24) & 255; if (al == 0) continue; int n = r.Next(-amt, amt + 1);
            a[i] = (al << 24) | (Cl(((v >> 16) & 255) + n) << 16) | (Cl(((v >> 8) & 255) + n) << 8) | Cl((v & 255) + n);
        }
        Set(b, a);
    }
    // vignette gelap ke tepi
    public static void Vignette(Bitmap b, float k)
    {
        var a = Get(b); int w = b.Width, h = b.Height;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f); float d = (float)Math.Sqrt(dx * dx * 0.8f + dy * dy);
            float m = 1f - k * Math.Max(0f, Math.Min(1f, (d - 0.45f) / 0.75f)); int i = y * w + x, v = a[i];
            a[i] = (v & unchecked((int)0xFF000000)) | (Cl((int)(((v >> 16) & 255) * m)) << 16) | (Cl((int)(((v >> 8) & 255) * m)) << 8) | Cl((int)((v & 255) * m));
        }
        Set(b, a);
    }
    // blur kotak 3 lintasan (premultiplied supaya tepi transparan tidak menghitam)
    public static void Blur(Bitmap b, int rad)
    {
        if (rad < 1) return;
        int w = b.Width, h = b.Height; var a = Get(b); var ch = new float[4][];
        for (int c = 0; c < 4; c++) ch[c] = new float[w * h];
        for (int i = 0; i < a.Length; i++) { float al = ((a[i] >> 24) & 255) / 255f; ch[3][i] = al * 255f; ch[0][i] = ((a[i] >> 16) & 255) * al; ch[1][i] = ((a[i] >> 8) & 255) * al; ch[2][i] = (a[i] & 255) * al; }
        var tmp = new float[w * h];
        for (int pass = 0; pass < 3; pass++)
            for (int c = 0; c < 4; c++)
            {
                var s = ch[c];
                for (int y = 0; y < h; y++) { float acc = 0; int row = y * w; for (int x = -rad; x <= rad; x++) acc += s[row + Math.Max(0, Math.Min(w - 1, x))]; for (int x = 0; x < w; x++) { tmp[row + x] = acc / (rad * 2 + 1); acc += s[row + Math.Min(w - 1, x + rad + 1)] - s[row + Math.Max(0, x - rad)]; } }
                for (int x = 0; x < w; x++) { float acc = 0; for (int y = -rad; y <= rad; y++) acc += tmp[Math.Max(0, Math.Min(h - 1, y)) * w + x]; for (int y = 0; y < h; y++) { s[y * w + x] = acc / (rad * 2 + 1); acc += tmp[Math.Min(h - 1, y + rad + 1) * w + x] - tmp[Math.Max(0, y - rad) * w + x]; } }
            }
        for (int i = 0; i < a.Length; i++) { float al = ch[3][i]; if (al < 0.5f) { a[i] = 0; continue; } float k = 255f / al; a[i] = (Cl((int)al) << 24) | (Cl((int)(ch[0][i] * k)) << 16) | (Cl((int)(ch[1][i] * k)) << 8) | Cl((int)(ch[2][i] * k)); }
        Set(b, a);
    }
    // tempel bitmap lain dengan transparansi
    public static void Draw(Graphics g, Bitmap src, float x, float y, float alpha)
    {
        using (var ia = new ImageAttributes())
        {
            var cm = new ColorMatrix(); cm.Matrix33 = alpha; ia.SetColorMatrix(cm);
            g.DrawImage(src, new Rectangle((int)x, (int)y, src.Width, src.Height), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
        }
    }
    // pantulan basah: salinan terbalik yang diburamkan di bawah garis y0
    public static void Reflect(Bitmap b, int y0, int len, float alpha, int blur)
    {
        int w = b.Width; using (var part = b.Clone(new Rectangle(0, Math.Max(0, y0 - len), w, Math.Min(len, y0)), PixelFormat.Format32bppArgb))
        {
            part.RotateFlip(RotateFlipType.RotateNoneFlipY); Blur(part, blur);
            var pa = Get(part); int ph = part.Height;
            for (int y = 0; y < ph; y++) { float k = alpha * (1f - (float)y / ph); for (int x = 0; x < w; x++) { int i = y * w + x; int al = (int)(((pa[i] >> 24) & 255) * k); pa[i] = (al << 24) | (pa[i] & 0xFFFFFF); } }
            Set(part, pa);
            using (var g = G(b)) g.DrawImage(part, 0, y0, w, ph);
        }
    }

    // retakan kaca: garis bercabang dari titik (x,y)
    public static void Crack(Graphics g, Random r, float x, float y, float len, int arms, Color c, float w)
    {
        for (int i = 0; i < arms; i++)
        {
            double ang = i * Math.PI * 2 / arms + Rf(r, -0.25f, 0.25f); float px = x, py = y, L = len * Rf(r, 0.55f, 1.1f), ww = w;
            int seg = 7;
            for (int s = 0; s < seg; s++)
            {
                ang += Rf(r, -0.35f, 0.35f); float st = L / seg; float nx = px + (float)Math.Cos(ang) * st, ny = py + (float)Math.Sin(ang) * st;
                Line(g, c, ww, px, py, nx, ny); Line(g, A(Color.White, c.A / 3), ww * 0.4f, px + 1, py - 1, nx + 1, ny - 1);
                if (r.NextDouble() < 0.35) { double a2 = ang + Rf(r, -1.1f, 1.1f); Line(g, A(c, c.A * 2 / 3), ww * 0.6f, nx, ny, nx + (float)Math.Cos(a2) * st * 0.8f, ny + (float)Math.Sin(a2) * st * 0.8f); }
                px = nx; py = ny; ww *= 0.85f;
            }
        }
        // cincin retak di sekitar titik benturan
        for (int k = 1; k <= 3; k++)
        {
            float rr = len * 0.12f * k; var pts = new List<float>();
            for (int i = 0; i <= 14; i++) { double a = i * Math.PI * 2 / 14; float q = rr * Rf(r, 0.8f, 1.2f); pts.Add(x + (float)Math.Cos(a) * q); pts.Add(y + (float)Math.Sin(a) * q); }
            Lines(g, A(c, c.A / 2), w * 0.5f, pts.ToArray());
        }
    }

    // gedung siluet berjendela untuk latar kota
    public static void Skyline(Graphics g, Random r, int x0, int x1, int baseY, int hMin, int hMax, Color body, Color lit, float litChance, int seed)
    {
        int x = x0;
        while (x < x1)
        {
            int w = r.Next(60, 190), h = r.Next(hMin, hMax), top = baseY - h; Rect(g, body, x, top, w, h + 4);
            if (r.NextDouble() < 0.3) Rect(g, body, x + w * 0.3f, top - r.Next(20, 70), w * 0.12f, 80); // antena
            if (r.NextDouble() < 0.4) Ell(g, C(255, 255, 40, 30), x + w * 0.5f, top - 4, 2.5f, 2.5f);
            for (int wy = top + 10; wy < baseY - 6; wy += 14)
                for (int wx = x + 6; wx < x + w - 8; wx += 11)
                    if (r.NextDouble() < litChance) Rect(g, Mix(lit, body, Rf(r, 0f, 0.6f)), wx, wy, 5, 7);
            x += w + r.Next(-20, 16);
        }
    }

    // kawat berduri melingkar di atas pagar
    public static void Coil(Graphics g)
    {
        using (var p = new Pen(C(200, 150, 156, 160), 2.2f)) for (float x = -10; x < 330; x += 14) g.DrawEllipse(p, x - 12, -4, 26, 32);
        using (var p = new Pen(C(220, 170, 176, 180), 1.6f)) for (float x = 0; x < 320; x += 10) { g.DrawLine(p, x - 3, 2, x + 3, 10); }
    }

    public static void Png(Bitmap b, string name) { b.Save(Path.Combine(Dir, name + ".png"), ImageFormat.Png); Console.WriteLine(name + ".png"); }
    public static void Jpg(Bitmap b, string name)
    {
        ImageCodecInfo ci = null; foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") ci = c;
        using (var flat = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(flat)) { g.Clear(Color.Black); g.DrawImage(b, 0, 0, b.Width, b.Height); }
            using (var e = new EncoderParameters(1)) { e.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L); flat.Save(Path.Combine(Dir, name + ".jpg"), ci, e); }
        }
        Console.WriteLine(name + ".jpg");
    }
}
