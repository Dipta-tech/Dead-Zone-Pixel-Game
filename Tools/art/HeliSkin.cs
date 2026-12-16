using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

// Cat badan helikopter penyelamat 3D (HeliModel.cs). Satuan = unit dunia model: x = depan, h = tinggi, y = lebar.
//  Side(): 1024x1024, setengah bawah = sisi kanan (-y), setengah atas = sisi kiri (+y, tulisan tidak terbalik).
//  Top() : 1024x512, dilihat dari atas.
// Alpha = jenis permukaan: 255 cat, 128 kaca, 200 menyala (kabin). Alpha 0 tidak dipakai.
public static partial class HeliSkin
{
    public const float X0 = -5.6f, XW = 8.2f, HH = 4.1f; const int W = 1024, H = 512, SS = 2; const float K = W / XW;
    static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }
    static Color CA(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }
    static readonly Color Olive = C(104, 114, 78), OliveD = C(74, 84, 56), Tan = C(134, 128, 92), Line = CA(150, 34, 38, 26), Lite = CA(70, 210, 215, 170);

    class Pen2 : IDisposable
    {
        public Bitmap bmp; public Graphics g; public Func<float, float, PointF> map;
        public Pen2(int w, int h) { bmp = new Bitmap(w * SS, h * SS, PixelFormat.Format32bppArgb); g = Graphics.FromImage(bmp); g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; }
        PointF[] M(float[] p) { var r = new PointF[p.Length / 2]; for (int i = 0; i < r.Length; i++) r[i] = map(p[i * 2], p[i * 2 + 1]); return r; }
        public void Poly(Color c, params float[] p) { using (var b = new SolidBrush(c)) g.FillPolygon(b, M(p)); }
        public void Path(Color c, float wid, params float[] p) { using (var q = new Pen(c, wid * K * SS)) { q.LineJoin = LineJoin.Round; q.StartCap = q.EndCap = LineCap.Round; g.DrawLines(q, M(p)); } }
        public void Rect(Color c, float x0, float y0, float x1, float y1) { Poly(c, x0, y0, x1, y0, x1, y1, x0, y1); }
        public void Frame(Color c, float wid, float x0, float y0, float x1, float y1) { Path(c, wid, x0, y0, x1, y0, x1, y1, x0, y1, x0, y0); }
        public void Dot(Color c, float x, float y, float r) { var p = map(x, y); float R = r * K * SS; using (var b = new SolidBrush(c)) g.FillEllipse(b, p.X - R, p.Y - R, 2 * R, 2 * R); }
        public void Blob(Color c, float x, float y, float r, Random rnd)
        {
            var pts = new PointF[9]; for (int i = 0; i < 9; i++) { double a = i * Math.PI * 2 / 9, q = r * (0.6 + 0.7 * rnd.NextDouble()); pts[i] = map(x + (float)(Math.Cos(a) * q * 1.5), y + (float)(Math.Sin(a) * q * 0.75)); }
            using (var b = new SolidBrush(c)) g.FillClosedCurve(b, pts, FillMode.Winding, 0.6f);
        }
        public void Text(string s, Color c, float x, float y, float size, bool flipX, float angle)
        {
            var st = g.Save(); var p = map(x, y); g.TranslateTransform(p.X, p.Y); if (flipX) g.ScaleTransform(-1, 1); g.RotateTransform(angle);
            using (var f = new Font("Arial", size * K * SS, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var sf = new StringFormat()) { sf.Alignment = StringAlignment.Center; sf.LineAlignment = StringAlignment.Center; g.DrawString(s, f, b, 0, 0, sf); }
            g.Restore(st);
        }
        public void Dispose() { g.Dispose(); bmp.Dispose(); }
    }

    // gambar = warna, lalu m = peta jenis permukaan (merah: kaca, hijau: menyala)
    static void Glass(Pen2 c, Pen2 m, params float[] p)
    {
        c.Poly(C(30, 46, 58), p); m.Poly(C(255, 0, 0), p);
        // pantulan langit diagonal
        float x0 = 99, x1 = -99, y0 = 99, y1 = -99; for (int i = 0; i < p.Length; i += 2) { x0 = Math.Min(x0, p[i]); x1 = Math.Max(x1, p[i]); y0 = Math.Min(y0, p[i + 1]); y1 = Math.Max(y1, p[i + 1]); }
        var st = c.g.Save(); using (var gp = new GraphicsPath()) { var q = new PointF[p.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = c.map(p[i * 2], p[i * 2 + 1]); gp.AddPolygon(q); c.g.SetClip(gp); }
        float w = x1 - x0; c.Poly(CA(130, 150, 190, 215), x0 + w * 0.25f, y0, x0 + w * 0.5f, y0, x0 + w * 0.85f, y1, x0 + w * 0.6f, y1); c.Poly(CA(80, 150, 190, 215), x0 + w * 0.6f, y0, x0 + w * 0.68f, y0, x0 + w * 1.03f, y1, x0 + w * 0.95f, y1);
        c.g.Restore(st);
        var loop = new float[p.Length + 2]; p.CopyTo(loop, 0); loop[p.Length] = p[0]; loop[p.Length + 1] = p[1]; c.Path(C(38, 42, 32), 0.035f, loop);
    }

    static void DrawSide(Pen2 c, Pen2 m, bool flipText)
    {
        var rnd = new Random(7);
        c.Rect(Olive, X0, 0, X0 + XW, HH);
        for (int i = 0; i < 26; i++) c.Blob(i % 3 == 0 ? Tan : OliveD, X0 + (float)rnd.NextDouble() * XW, 0.3f + (float)rnd.NextDouble() * 2.6f, 0.2f + (float)rnd.NextDouble() * 0.22f, rnd);
        c.Rect(CA(60, 20, 24, 14), X0, 0, X0 + XW, 0.75f); c.Rect(CA(60, 20, 24, 14), X0, 0, X0 + XW, 0.55f);
        // panel + paku keling
        foreach (float x in new[] { 1.1f, 0.62f, -0.66f, -1.55f, -2.1f, -2.75f, -3.4f, -4.0f }) { c.Path(Line, 0.02f, x, 0.2f, x, 3f); c.Path(Lite, 0.012f, x + 0.02f, 0.2f, x + 0.02f, 3f); for (float h = 0.3f; h < 2.4f; h += 0.09f) c.Dot(CA(110, 40, 44, 30), x - 0.045f, h, 0.011f); }
        foreach (float h in new[] { 0.5f, 1.98f }) { c.Path(Line, 0.018f, X0, h, 1.7f, h); for (float x = -2; x < 1.6f; x += 0.1f) c.Dot(CA(110, 40, 44, 30), x, h + 0.045f, 0.011f); }
        // jelaga knalpot
        for (int i = 0; i < 9; i++) c.Blob(CA(34, 12, 12, 12), -1.7f - i * 0.12f, 2.05f, 0.22f, rnd);
        // ruang kabin terbuka, lampu dalam
        c.Rect(C(26, 22, 18), -0.6f, 0.52f, 0.56f, 1.86f); m.Rect(C(0, 255, 0), -0.58f, 0.56f, 0.54f, 1.84f);
        for (int i = 0; i < 7; i++) c.Rect(CA(26, 255, 170, 90), -0.56f + i * 0.04f, 1.1f + i * 0.08f, 0.52f - i * 0.04f, 1.84f);
        c.Rect(C(120, 84, 48), -0.5f, 0.56f, 0.46f, 0.68f); c.Rect(C(70, 50, 34), -0.5f, 0.68f, -0.2f, 1.25f); c.Rect(C(255, 214, 150), -0.22f, 1.74f, 0.2f, 1.8f);
        c.Frame(C(40, 44, 30), 0.05f, -0.6f, 0.52f, 0.56f, 1.86f); c.Path(C(214, 170, 40), 0.045f, -0.6f, 0.5f, 0.56f, 0.5f);
        // pintu geser terbuka di belakang
        c.Rect(CA(255, 112, 122, 84), -1.5f, 0.58f, -0.68f, 1.84f); c.Frame(C(44, 48, 34), 0.035f, -1.5f, 0.58f, -0.68f, 1.84f);
        Glass(c, m, -1.42f, 1.18f, -1.13f, 1.18f, -1.13f, 1.7f, -1.42f, 1.7f); Glass(c, m, -1.05f, 1.18f, -0.76f, 1.18f, -0.76f, 1.7f, -1.05f, 1.7f);
        c.Path(C(44, 48, 34), 0.03f, -1.6f, 1.93f, 0.6f, 1.93f);
        // kokpit
        Glass(c, m, 0.7f, 1.2f, 1.04f, 1.2f, 1.04f, 1.9f, 0.7f, 1.9f); Glass(c, m, 1.16f, 1.16f, 1.98f, 1.06f, 1.86f, 1.36f, 1.46f, 1.82f, 1.16f, 1.92f);
        c.Frame(Line, 0.02f, 0.66f, 0.5f, 1.08f, 1.94f); c.Rect(C(40, 42, 34), 0.74f, 1.06f, 0.86f, 1.1f);
        // moncong gelap anti silau, tulisan, pita ekor
        c.Poly(C(44, 48, 40), 1.95f, 0.98f, 2.6f, 0.86f, 2.6f, 1.3f, 1.9f, 1.3f);
        c.Text("RESCUE", C(236, 236, 220), -2.72f, 1.56f, 0.36f, flipText, 0f);
        c.Text("07", C(236, 236, 220), 1.3f, 0.78f, 0.3f, flipText, 0f);
        c.Rect(C(226, 112, 30), -4.2f, 0, -3.98f, HH); c.Rect(C(236, 236, 220), -4.34f, 0, -4.2f, HH); c.Rect(C(226, 112, 30), -4.48f, 0, -4.34f, HH);
        c.Rect(C(226, 112, 30), -5.6f, 2.62f, -4.5f, 3.2f); c.Rect(C(236, 236, 220), -5.6f, 2.54f, -4.5f, 2.62f); c.Text("07", C(236, 236, 220), -4.98f, 2.3f, 0.26f, flipText, 0f);
        Weather(c, 11);
    }

    static void Weather(Pen2 c, int seed)
    {
        var rnd = new Random(seed);
        for (int i = 0; i < 260; i++) { float x = X0 + (float)rnd.NextDouble() * XW, y = (float)(rnd.NextDouble() * HH), l = 0.02f + (float)rnd.NextDouble() * 0.08f; c.Path(i % 2 == 0 ? CA(60, 24, 26, 18) : CA(60, 190, 190, 160), 0.008f, x, y, x + l, y + (float)(rnd.NextDouble() - 0.5) * 0.02f); }
    }

    public static Bitmap Side()
    {
        using (var c = new Pen2(W, H * 2)) using (var m = new Pen2(W, H * 2))
        {
            m.g.Clear(Color.Black);
            for (int s = 0; s < 2; s++) // 0 = sisi kanan (setengah bawah gambar)
            {
                int off = s == 0 ? H : 0; Func<float, float, PointF> f = (x, h) => new PointF((x - X0) * K * SS, (off + H - h * K) * SS);
                c.map = m.map = f; var clip = new Rectangle(0, off * SS, W * SS, H * SS); c.g.SetClip(clip); m.g.SetClip(clip);
                DrawSide(c, m, s == 1);
            }
            return Join(c.bmp, m.bmp, W, H * 2);
        }
    }

    public static Bitmap Top()
    {
        using (var c = new Pen2(W, H)) using (var m = new Pen2(W, H))
        {
            m.g.Clear(Color.Black); var rnd = new Random(21);
            c.map = m.map = (x, y) => new PointF((x - X0) * K * SS, (H / 2f - y * K) * SS);
            c.Rect(C(112, 122, 84), X0, -2.05f, X0 + XW, 2.05f);
            for (int i = 0; i < 30; i++) c.Blob(i % 3 == 0 ? Tan : OliveD, X0 + (float)rnd.NextDouble() * XW, -1f + (float)rnd.NextDouble() * 2f, 0.2f + (float)rnd.NextDouble() * 0.22f, rnd);
            foreach (float x in new[] { 1.1f, 0.62f, 0.1f, -0.66f, -1.55f, -2.1f, -2.75f, -3.4f }) { c.Path(Line, 0.02f, x, -1f, x, 1f); for (float y = -0.8f; y < 0.8f; y += 0.09f) c.Dot(CA(110, 40, 44, 30), x - 0.045f, y, 0.011f); }
            foreach (float y in new[] { -0.7f, 0.7f }) { c.Path(Line, 0.018f, -1.6f, y, 1.2f, y); for (float x = -1.6f; x < 1.2f; x += 0.1f) c.Dot(CA(110, 40, 44, 30), x, y + 0.04f, 0.011f); }
            // jalur pijak & kisi mesin
            c.Rect(C(58, 62, 50), -1.45f, -0.1f, 0.5f, 0.1f);
            foreach (int s in new[] { -1, 1 })
            {
                for (float x = -0.15f; x > -0.62f; x -= 0.08f) c.Path(C(30, 32, 26), 0.035f, x, s * 0.24f, x, s * 0.56f);
                c.Frame(Line, 0.02f, -1.2f, s * 0.2f, -0.72f, s * 0.6f);
                Glass(c, m, 0.72f, s * 0.14f, 1.05f, s * 0.14f, 1.05f, s * 0.6f, 0.72f, s * 0.6f); // jendela atap
                Glass(c, m, 1.2f, s * 0.05f, 1.98f, s * 0.04f, 1.84f, s * 0.46f, 1.5f, s * 0.66f, 1.2f, s * 0.7f); // kaca depan
            }
            c.Path(C(30, 32, 26), 0.02f, 1.5f, 0.1f, 1.86f, 0.36f); c.Path(C(30, 32, 26), 0.02f, 1.5f, -0.1f, 1.86f, -0.36f);
            c.Rect(C(44, 48, 40), 2.02f, -1f, 2.6f, 1f);
            for (int i = 0; i < 12; i++) c.Blob(CA(34, 12, 12, 12), -1.5f - i * 0.1f, i % 2 == 0 ? 0.4f : -0.4f, 0.22f, rnd);
            c.Rect(C(226, 112, 30), -4.2f, -2, -3.98f, 2); c.Rect(C(236, 236, 220), -4.34f, -2, -4.2f, 2); c.Rect(C(226, 112, 30), -4.48f, -2, -4.34f, 2);
            foreach (int s in new[] { -1, 1 }) { c.Rect(C(226, 112, 30), -5.6f, s * 0.82f, -4.3f, s * 1.3f); c.Rect(C(236, 236, 220), -5.6f, s * 0.75f, -4.3f, s * 0.82f); }
            Weather(c, 5);
            return Join(c.bmp, m.bmp, W, H);
        }
    }

    static Bitmap Join(Bitmap c, Bitmap m, int w, int h)
    {
        var o = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var a = new Bitmap(w, h, PixelFormat.Format32bppArgb)) using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            foreach (var t in new[] { new { d = a, s = c }, new { d = b, s = m } }) using (var g = Graphics.FromImage(t.d)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(t.s, 0, 0, w, h); }
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                var p = a.GetPixel(x, y); var q = b.GetPixel(x, y);
                int al = q.R > 127 ? 128 : q.G > 127 ? 200 : 255;
                o.SetPixel(x, y, Color.FromArgb(al, p.R, p.G, p.B));
            }
        }
        return o;
    }
}
