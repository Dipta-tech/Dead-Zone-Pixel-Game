// DEAD ZONE - item drop & peti yang digambar langsung HD (vektor GDI+ 4x lalu diperkecil halus).
// Item: rompi kevlar, kotak peluru (3 jenis), granat, medkit, uang, kartu akses. Peti: tiap sisi kotak
// 3D digambar terpisah (atas, depan, samping, dalam) dan dirakit di Crate.Create (World/Props.cs).
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CityArt.cs + CityHD.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static partial class ItemsHD
{
    const int SS = 4;
    static Color C(int r, int g, int b) { return Color.FromArgb(255, Cl(r), Cl(g), Cl(b)); }
    static Color CA(int a, int r, int g, int b) { return Color.FromArgb(Cl(a), Cl(r), Cl(g), Cl(b)); }
    static int Cl(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }
    static Color Sh(Color c, double f) { return Color.FromArgb(c.A, Cl((int)(c.R * f)), Cl((int)(c.G * f)), Cl((int)(c.B * f))); }

    static GraphicsPath RR(float x, float y, float w, float h, float r)
    {
        var p = new GraphicsPath(); r = Math.Min(r, Math.Min(w, h) / 2f);
        if (r < 0.5f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
        p.AddArc(x, y, 2 * r, 2 * r, 180, 90); p.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
        p.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90); p.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
        p.CloseFigure(); return p;
    }
    static GraphicsPath Poly(params float[] v)
    {
        var pts = new PointF[v.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(v[i * 2], v[i * 2 + 1]);
        var p = new GraphicsPath(); p.AddPolygon(pts); return p;
    }
    static GraphicsPath Curve(params float[] v)
    {
        var pts = new PointF[v.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(v[i * 2], v[i * 2 + 1]);
        var p = new GraphicsPath(); p.AddClosedCurve(pts, 0.35f); return p;
    }
    // isi gradasi: ang 90 = atas ke bawah, 0 = kiri ke kanan
    static void Grad(Graphics g, GraphicsPath p, Color a, Color b, float ang)
    {
        var r = p.GetBounds(); r.Inflate(1, 1);
        using (var br = new LinearGradientBrush(r, a, b, ang)) g.FillPath(br, p);
    }
    // silinder: gelap - terang - gelap
    static void Cyl(Graphics g, GraphicsPath p, Color c, float ang)
    {
        var r = p.GetBounds(); r.Inflate(1, 1);
        using (var br = new LinearGradientBrush(r, c, c, ang))
        {
            var cb = new ColorBlend();
            cb.Colors = new[] { Sh(c, 0.5), Sh(c, 1.05), Sh(c, 1.5), Sh(c, 0.95), Sh(c, 0.42) };
            cb.Positions = new[] { 0f, 0.2f, 0.34f, 0.6f, 1f };
            br.InterpolationColors = cb; g.FillPath(br, p);
        }
    }
    static void Line(Graphics g, GraphicsPath p, Color c, float w) { using (var pen = new Pen(c, w)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); } }
    static void Seg(Graphics g, Color c, float w, float x0, float y0, float x1, float y1)
    { using (var pen = new Pen(c, w)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawLine(pen, x0, y0, x1, y1); } }

    // kanvas w x h (satuan px akhir), digambar 4x lalu dirata-rata; opsional garis tepi gelap
    static Cv Draw(int w, int h, bool outline, double noise, int seed, Action<Graphics> paint)
    {
        Cv big;
        using (var b = new Bitmap(w * SS, h * SS, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(SS, SS); paint(g);
            }
            big = new Cv(b.Width, b.Height);
            var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var ints = new int[big.p.Length];
            System.Runtime.InteropServices.Marshal.Copy(d.Scan0, ints, 0, ints.Length); b.UnlockBits(d);
            for (int i = 0; i < ints.Length; i++) big.p[i] = unchecked((uint)ints[i]);
        }
        var o = new Cv(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double r = 0, gr = 0, bl = 0, a = 0;
                for (int j = 0; j < SS; j++) for (int i = 0; i < SS; i++)
                    {
                        uint c = big.p[x * SS + i + (y * SS + j) * big.w]; double ca = Cv.A(c) / 255.0;
                        r += Cv.R(c) * ca; gr += Cv.G(c) * ca; bl += Cv.B(c) * ca; a += ca;
                    }
                if (a <= 0.02) continue;
                double f = 1 + (N.H(x, y, seed) - 0.5) * noise + (N.V(x, y, 8, 4096, seed + 3) - 0.5) * noise * 1.5;
                o.p[x + y * w] = Cv.C((int)(r / a * f), (int)(gr / a * f), (int)(bl / a * f), (int)(a / (SS * SS) * 255));
            }
        if (!outline) return o;
        var q = new Cv(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                double m = 0;
                for (int j = -3; j <= 3; j++) for (int i = -3; i <= 3; i++)
                    {
                        double dd = Math.Sqrt(i * i + j * j); if (dd > 3) continue;
                        int xx = x + i, yy = y + j; if (xx < 0 || yy < 0 || xx >= w || yy >= h) continue;
                        double v = Cv.A(o.p[xx + yy * w]) / 255.0 * Math.Min(1, 3.2 - dd); if (v > m) m = v;
                    }
                uint c = o.p[x + y * w]; double a = Cv.A(c) / 255.0, oa = m * 0.92, ta = a + oa * (1 - a);
                if (ta <= 0.01) continue;
                q.p[x + y * w] = Cv.C((int)((Cv.R(c) * a + 14 * oa * (1 - a)) / ta), (int)((Cv.G(c) * a + 15 * oa * (1 - a)) / ta), (int)((Cv.B(c) * a + 18 * oa * (1 - a)) / ta), (int)(ta * 255));
            }
        return q;
    }

    // ================================================================ ITEM
    // Rompi anti peluru: hijau zaitun dengan pelat dada, kantong magasin, tali bahu
    public static Cv Vest()
    {
        return Draw(112, 120, true, 0.10, 11, g =>
        {
            var ol = C(92, 100, 70);
            // bagian punggung terlihat di lubang leher
            using (var p = Curve(38, 14, 56, 24, 74, 14, 76, 34, 56, 42, 36, 34)) Grad(g, p, C(44, 48, 36), C(26, 28, 22), 90);
            // tali bahu
            using (var p = Poly(26, 10, 41, 8, 45, 42, 27, 42)) { Grad(g, p, Sh(ol, 1.2), Sh(ol, 0.8), 90); Line(g, p, C(44, 48, 34), 1.2f); }
            using (var p = Poly(86, 10, 71, 8, 67, 42, 85, 42)) { Grad(g, p, Sh(ol, 1.05), Sh(ol, 0.68), 90); Line(g, p, C(44, 48, 34), 1.2f); }
            // badan
            using (var p = Curve(24, 38, 40, 33, 56, 40, 72, 33, 88, 38, 93, 60, 96, 92, 92, 108, 56, 113, 20, 108, 16, 92, 19, 60))
            { Grad(g, p, Sh(ol, 1.15), Sh(ol, 0.62), 70); Line(g, p, C(40, 44, 30), 1.6f); }
            // sabuk samping
            using (var p = RR(14, 84, 14, 13, 3)) Grad(g, p, C(60, 64, 48), C(34, 37, 27), 90);
            using (var p = RR(84, 84, 14, 13, 3)) Grad(g, p, C(52, 56, 42), C(30, 33, 24), 90);
            // pelat dada
            using (var p = Poly(36, 46, 76, 46, 80, 54, 78, 72, 34, 72, 32, 54)) { Grad(g, p, Sh(ol, 1.32), Sh(ol, 0.9), 90); Line(g, p, C(50, 55, 38), 1.4f); }
            // anyaman MOLLE
            for (int k = 0; k < 3; k++) { Seg(g, C(58, 63, 44), 2.2f, 37, 53 + k * 7, 75, 53 + k * 7); Seg(g, CA(90, 190, 198, 160), 0.7f, 37, 51.6f + k * 7, 75, 51.6f + k * 7); }
            // tiga kantong magasin
            for (int k = 0; k < 3; k++)
            {
                float x = 27 + k * 20;
                using (var p = RR(x, 77, 18, 28, 3)) { Grad(g, p, Sh(ol, 1.2), Sh(ol, 0.7), 80); Line(g, p, C(42, 46, 31), 1.4f); }
                using (var p = RR(x - 0.5f, 75, 19, 11, 3)) { Grad(g, p, Sh(ol, 1.38), Sh(ol, 1.0), 90); Line(g, p, C(42, 46, 31), 1.2f); }
                using (var p = RR(x + 7, 83, 4, 5, 1)) Grad(g, p, C(30, 31, 28), C(14, 14, 13), 90);
            }
            // gesper bahu
            using (var p = RR(29, 27, 13, 7, 2)) Grad(g, p, C(62, 64, 62), C(22, 23, 22), 90);
            using (var p = RR(70, 27, 13, 7, 2)) Grad(g, p, C(56, 58, 56), C(20, 21, 20), 90);
            Seg(g, CA(120, 230, 236, 205), 1.2f, 24, 42, 20, 70);
        });
    }

    static void Round(Graphics g, float x, float yTop, float w, float h, int kind)
    {
        if (kind == 1)
        {   // selongsong shotgun: plastik merah + dasar kuningan
            using (var p = RR(x, yTop, w, h, 3)) Cyl(g, p, C(188, 34, 28), 0);
            using (var p = RR(x + 1, yTop, w - 2, 3.4f, 1.6f)) Grad(g, p, C(235, 110, 90), C(150, 26, 22), 90);
            using (var p = RR(x - 0.6f, yTop + h * 0.62f, w + 1.2f, h * 0.4f, 1.5f)) Cyl(g, p, C(206, 160, 66), 0);
            return;
        }
        float tip = kind == 2 ? h * 0.42f : h * 0.34f;
        using (var p = new GraphicsPath())
        {   // proyektil tembaga
            p.AddBezier(x + 1.2f, yTop + tip, x + 1.5f, yTop + tip * 0.4f, x + w * 0.4f, yTop + 1, x + w / 2, yTop);
            p.AddBezier(x + w / 2, yTop, x + w * 0.6f, yTop + 1, x + w - 1.5f, yTop + tip * 0.4f, x + w - 1.2f, yTop + tip);
            p.CloseFigure(); Cyl(g, p, C(186, 104, 58), 0);
        }
        using (var p = RR(x, yTop + tip - 0.5f, w, h - tip, 1.2f)) Cyl(g, p, C(212, 168, 70), 0);
        Seg(g, CA(150, 90, 62, 20), 0.8f, x + 0.6f, yTop + tip + 2.2f, x + w - 0.6f, yTop + tip + 2.2f);
    }

    // Kotak peluru logam terbuka berisi peluru: 0 = peluru biasa, 1 = shotgun, 2 = sniper
    public static Cv AmmoBox(int kind)
    {
        return Draw(120, 112, true, 0.10, 21 + kind, g =>
        {
            var m = C(84, 98, 56);
            // tutup terbuka di belakang
            using (var p = Poly(20, 12, 92, 12, 97, 42, 15, 42)) { Grad(g, p, Sh(m, 0.72), Sh(m, 0.45), 90); Line(g, p, C(32, 38, 20), 1.6f); }
            using (var p = RR(25, 16, 62, 4, 2)) Grad(g, p, Sh(m, 1.25), Sh(m, 0.8), 90);
            // rongga dalam
            using (var p = Poly(14, 42, 98, 42, 102, 58, 10, 58)) Grad(g, p, C(16, 18, 12), C(34, 38, 24), 90);
            // peluru berjajar: baris belakang lalu depan
            int n = kind == 1 ? 5 : kind == 2 ? 7 : 7; float w = kind == 1 ? 12.5f : kind == 2 ? 8 : 9;
            float span = 80f / n;
            for (int r = 0; r < 2; r++)
                for (int i = 0; i < n - (r == 0 ? 1 : 0); i++)
                    Round(g, 16 + span * (i + (r == 0 ? 0.5f : 0f)) + (span - w) / 2, (r == 0 ? 26 : 33) - (kind == 2 ? 9 : 0), w, 36 + (kind == 2 ? 9 : 0), kind);
            // badan kotak: depan + sisi kanan
            using (var p = Poly(102, 57, 110, 52, 108, 94, 100, 102)) { Grad(g, p, Sh(m, 0.6), Sh(m, 0.36), 90); Line(g, p, C(30, 35, 18), 1.2f); }
            using (var p = Poly(10, 57, 102, 57, 100, 102, 12, 102)) { Grad(g, p, Sh(m, 1.28), Sh(m, 0.72), 80); Line(g, p, C(30, 35, 18), 1.6f); }
            using (var p = RR(9, 55, 94, 6, 2)) { Grad(g, p, Sh(m, 1.6), Sh(m, 0.95), 90); Line(g, p, C(36, 42, 22), 0.9f); }
            // rusuk timbul
            using (var p = RR(17, 66, 78, 30, 4)) { Line(g, p, CA(120, 30, 36, 18), 1.6f); }
            using (var p = RR(18, 67, 78, 30, 4)) { Line(g, p, CA(90, 190, 205, 140), 0.8f); }
            // label warna jenis peluru
            var lab = kind == 1 ? C(196, 46, 36) : kind == 2 ? C(58, 110, 168) : C(226, 178, 52);
            using (var p = RR(26, 71, 60, 21, 2)) { Grad(g, p, Sh(lab, 1.15), Sh(lab, 0.85), 90); Line(g, p, CA(160, 20, 22, 16), 1f); }
            for (int i = 0; i < 3; i++)
            {   // simbol peluru tidur di label
                float y = 74.5f + i * 5.4f;
                using (var p = RR(38, y, 24, 3.6f, 0.8f)) using (var b = new SolidBrush(CA(225, 26, 26, 22))) g.FillPath(b, p);
                using (var p = Poly(63, y, 68, y, 74, y + 1.8f, 68, y + 3.6f, 63, y + 3.6f)) using (var b = new SolidBrush(CA(225, 26, 26, 22))) g.FillPath(b, p);
            }
            // pengait depan
            using (var p = RR(50, 53, 12, 13, 2)) { Grad(g, p, C(170, 172, 160), C(78, 80, 72), 90); Line(g, p, C(30, 32, 26), 1f); }
        });
    }

    // Granat nanas berdiri (bulat penuh, tuas dan cincin jelas)
    public static Cv Frag()
    {
        return Draw(96, 124, true, 0.08, 31, g =>
        {
            float cx = 45, cy = 78, rx = 29, ry = 36;
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - rx, cy - ry, rx * 2, ry * 2);
                using (var br = new PathGradientBrush(p))
                {
                    br.CenterPoint = new PointF(cx - 10, cy - 14); br.CenterColor = C(150, 162, 92);
                    br.SurroundColors = new[] { C(38, 44, 20) }; br.FocusScales = new PointF(0.12f, 0.12f);
                    g.FillPath(br, p);
                }
                var st = g.Save(); g.SetClip(p);
                // alur melengkung mengikuti bola
                foreach (float f in new[] { -0.62f, -0.22f, 0.22f, 0.62f })
                {
                    float y = cy + f * ry, w = rx * (float)Math.Sqrt(1 - f * f);
                    using (var pen = new Pen(CA(215, 26, 31, 13), 3.4f)) g.DrawArc(pen, cx - w, y - 7, 2 * w, 14, 0, 180);
                    using (var pen = new Pen(CA(95, 205, 215, 150), 1.1f)) g.DrawArc(pen, cx - w, y - 4.4f, 2 * w, 14, 20, 140);
                }
                foreach (float f in new[] { -0.66f, -0.24f, 0.24f, 0.66f })
                {
                    float w = rx * Math.Abs(f);
                    using (var pen = new Pen(CA(215, 26, 31, 13), 3.4f)) g.DrawArc(pen, cx - w, cy - ry, 2 * w, 2 * ry, f < 0 ? 90 : -90, 180);
                    using (var pen = new Pen(CA(80, 205, 215, 150), 1.1f)) g.DrawArc(pen, cx - w + 2.2f, cy - ry, 2 * w, 2 * ry, f < 0 ? 100 : -80, 160);
                }
                g.Restore(st);
            }
            using (var p = new GraphicsPath()) { p.AddEllipse(cx - 18, cy - 25, 13, 17); using (var b = new SolidBrush(CA(60, 255, 255, 225))) g.FillPath(b, p); }
            // leher & kepala sumbu
            using (var p = RR(34, 36, 22, 11, 2)) Cyl(g, p, C(118, 120, 112), 0);
            using (var p = RR(31, 19, 28, 19, 4)) { Cyl(g, p, C(146, 148, 140), 0); Line(g, p, C(48, 50, 46), 1.1f); }
            using (var p = RR(34, 13, 20, 8, 3)) Cyl(g, p, C(160, 162, 154), 0);
            // tuas pengaman melengkung di sisi kanan
            using (var pen = new Pen(C(52, 56, 44), 9f)) { pen.LineJoin = LineJoin.Round; pen.StartCap = pen.EndCap = LineCap.Round; g.DrawBezier(pen, 50, 17, 74, 14, 82, 38, 80, 84); }
            using (var pen = new Pen(C(150, 156, 128), 6f)) { pen.StartCap = pen.EndCap = LineCap.Round; g.DrawBezier(pen, 50, 17, 74, 14, 82, 38, 80, 84); }
            using (var pen = new Pen(CA(170, 224, 230, 200), 1.6f)) g.DrawBezier(pen, 51, 15.5f, 73, 13, 80, 38, 78.4f, 82);
            // cincin pin
            using (var pen = new Pen(C(62, 60, 50), 5.4f)) g.DrawEllipse(pen, 8, 15, 22, 22);
            using (var pen = new Pen(C(214, 198, 132), 3.2f)) g.DrawEllipse(pen, 8, 15, 22, 22);
            using (var pen = new Pen(C(255, 248, 214), 1.1f)) g.DrawArc(pen, 8, 15, 22, 22, 180, 110);
            Seg(g, C(190, 188, 176), 2.6f, 29, 27, 36, 27);
        });
    }

    // Kotak P3K dengan pegangan; big = hijau militer lebih besar
    public static Cv Medkit(bool big)
    {
        return Draw(120, 108, true, 0.06, big ? 42 : 41, g =>
        {
            var m = big ? C(46, 116, 66) : C(196, 38, 36);
            using (var pen = new Pen(C(34, 34, 36), 8f)) { pen.LineJoin = LineJoin.Round; g.DrawLines(pen, new[] { new PointF(42, 26), new PointF(45, 11), new PointF(71, 11), new PointF(74, 26) }); }
            using (var pen = new Pen(C(112, 112, 116), 3f)) { pen.LineJoin = LineJoin.Round; g.DrawLines(pen, new[] { new PointF(41, 25), new PointF(44, 10), new PointF(71, 10) }); }
            using (var p = Poly(16, 24, 100, 24, 106, 36, 10, 36)) { Grad(g, p, Sh(m, 1.55), Sh(m, 1.25), 90); Line(g, p, Sh(m, 0.45), 1.2f); }
            using (var p = RR(10, 35, 96, 62, 7)) { Grad(g, p, Sh(m, 1.18), Sh(m, 0.62), 80); Line(g, p, Sh(m, 0.4), 1.6f); }
            Seg(g, Sh(m, 0.42), 2.2f, 11, 54, 105, 54); Seg(g, CA(120, 255, 235, 225), 0.9f, 12, 55.6f, 104, 55.6f);
            foreach (float x in new[] { 23f, 81f }) using (var p = RR(x, 49, 12, 12, 2)) { Grad(g, p, C(214, 214, 208), C(110, 110, 106), 90); Line(g, p, C(46, 46, 46), 1f); }
            using (var p = new GraphicsPath()) { p.AddEllipse(38, 43, 40, 40); Grad(g, p, C(255, 255, 252), C(214, 214, 208), 90); Line(g, p, Sh(m, 0.5), 1.2f); }
            var cr = big ? C(36, 130, 66) : C(212, 34, 32);
            using (var p = RR(53, 49, 10, 28, 1.5f)) Grad(g, p, Sh(cr, 1.15), Sh(cr, 0.85), 90);
            using (var p = RR(44, 58, 28, 10, 1.5f)) Grad(g, p, Sh(cr, 1.05), Sh(cr, 0.95), 90);
            Seg(g, CA(110, 255, 255, 255), 2f, 16, 41, 100, 41);
        });
    }

    // Tumpukan uang dengan pita
    public static Cv Cash()
    {
        return Draw(116, 92, true, 0.10, 51, g =>
        {
            for (int k = 0; k < 4; k++)
            {
                float y = 62 - k * 9;
                using (var p = Poly(10, y, 82, y, 82, y + 10, 10, y + 10)) { Grad(g, p, C(192, 206, 168), C(120, 138, 98), 90); }
                using (var p = Poly(82, y, 106, y - 18, 106, y - 8, 82, y + 10)) Grad(g, p, C(128, 144, 106), C(84, 98, 68), 90);
                for (int i = 1; i < 4; i++) { Seg(g, CA(120, 70, 86, 54), 0.7f, 10, y + i * 2.5f, 82, y + i * 2.5f); Seg(g, CA(120, 50, 62, 38), 0.7f, 82, y + i * 2.5f, 106, y - 18 + i * 2.5f); }
            }
            using (var p = Poly(10, 35, 34, 17, 106, 17, 82, 35)) { Grad(g, p, C(150, 190, 128), C(88, 134, 78), 60); Line(g, p, C(44, 72, 40), 1.2f); }
            using (var p = Poly(18, 33, 37, 19.5f, 98, 19.5f, 79, 33)) Line(g, p, C(52, 88, 48), 1.1f);
            using (var b = new SolidBrush(C(206, 224, 184))) g.FillEllipse(b, 46, 20.5f, 24, 11.5f);
            using (var pen = new Pen(C(50, 86, 46), 1.1f)) g.DrawEllipse(pen, 46, 20.5f, 24, 11.5f);
            Seg(g, C(44, 80, 42), 2.2f, 58, 22.5f, 58, 30);
            using (var p = Poly(26, 35, 40, 35, 40, 72, 26, 72)) Grad(g, p, C(246, 214, 120), C(176, 134, 48), 90);
            using (var p = Poly(26, 35, 50, 17, 64, 17, 40, 35)) Grad(g, p, C(255, 232, 152), C(228, 188, 88), 90);
        });
    }

    // Kartu akses: foto, chip, garis magnetik, tali gantung
    public static Cv Key(bool red)
    {
        return Draw(120, 108, true, 0.04, red ? 61 : 62, g =>
        {
            g.TranslateTransform(0, 12);
            var m = red ? C(206, 40, 38) : C(36, 92, 196);
            using (var pen = new Pen(Sh(m, 0.55), 6f)) g.DrawBezier(pen, 46, 20, 30, -8, 92, -8, 74, 20);
            using (var pen = new Pen(Sh(m, 1.1), 3f)) g.DrawBezier(pen, 46, 20, 30, -8, 92, -8, 74, 20);
            using (var p = RR(52, 12, 16, 13, 3)) { Grad(g, p, C(205, 205, 200), C(104, 104, 100), 90); Line(g, p, C(44, 44, 44), 1f); }
            using (var p = RR(8, 21, 104, 70, 8)) { Grad(g, p, C(250, 250, 246), C(204, 206, 206), 80); Line(g, p, C(90, 92, 96), 1.4f); }
            using (var p = RR(8, 21, 104, 21, 8)) Grad(g, p, Sh(m, 1.25), Sh(m, 0.9), 90);
            using (var b = new SolidBrush(Sh(m, 0.92))) g.FillRectangle(b, 8.7f, 34, 102.6f, 8);
            // foto
            using (var p = RR(16, 48, 25, 33, 2)) { Grad(g, p, C(150, 172, 190), C(96, 114, 130), 90); Line(g, p, C(70, 80, 90), 1f); }
            using (var b = new SolidBrush(C(44, 50, 60))) { g.FillEllipse(b, 22.5f, 53, 12, 13); g.FillPie(b, 17.5f, 66, 22, 30, 180, 180); }
            // chip emas
            using (var p = RR(48, 49, 17, 14, 2.5f)) { Grad(g, p, C(250, 218, 120), C(180, 130, 46), 45); Line(g, p, C(112, 80, 28), 1f); }
            Seg(g, C(128, 92, 34), 0.9f, 48, 56, 65, 56); Seg(g, C(128, 92, 34), 0.9f, 56.5f, 49, 56.5f, 63);
            foreach (float y in new[] { 51f, 58f }) Seg(g, C(120, 124, 130), 2.4f, 72, y, 103, y);
            // kode batang level
            for (int i = 0; i < 18; i++) if (N.H(i, 3, red ? 5 : 9) > 0.35) Seg(g, C(36, 38, 42), 1.4f, 49 + i * 3.1f, 69, 49 + i * 3.1f, 80);
            using (var p = Poly(8, 60, 60, 21, 78, 21, 10, 80)) using (var b = new SolidBrush(CA(38, 255, 255, 255))) g.FillPath(b, p);
        });
    }

    // sisipkan gambar ke kanvas persegi sisi s (rata tengah, diperkecil bila perlu)
    public static Cv Fit(Cv src, int s)
    {
        double k = Math.Max(src.w, src.h) / (double)s; var o = new Cv(s, s);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++)
            {
                double r = 0, g = 0, b = 0, a = 0; const int q = 3;
                for (int j = 0; j < q; j++) for (int i = 0; i < q; i++)
                    {
                        int sx = (int)Math.Floor((x + (i + 0.5) / q - s / 2.0) * k + src.w / 2.0), sy = (int)Math.Floor((y + (j + 0.5) / q - s / 2.0) * k + src.h / 2.0);
                        uint c = src.Get(sx, sy); double ca = Cv.A(c) / 255.0; r += Cv.R(c) * ca; g += Cv.G(c) * ca; b += Cv.B(c) * ca; a += ca;
                    }
                if (a > 0.02) o.p[x + y * s] = Cv.C((int)(r / a), (int)(g / a), (int)(b / a), (int)(a / (q * q) * 255));
            }
        return o;
    }

    // ================================================================ PETI (256 px = 1 unit)
    static readonly Color Green = C(70, 104, 52), Steel = C(92, 98, 104), Gold = C(224, 172, 62);

    static void Rivet(Graphics g, float x, float y)
    {
        using (var b = new SolidBrush(CA(150, 12, 14, 16))) g.FillEllipse(b, x - 3.4f, y - 2.6f, 7.6f, 7.6f);
        using (var p = new GraphicsPath()) { p.AddEllipse(x - 3.2f, y - 3.2f, 6.4f, 6.4f); Grad(g, p, C(214, 218, 222), C(84, 90, 96), 60); }
    }
    // pelat hijau berusuk dengan rangka baja dan paku keling
    static void Plate(Graphics g, float w, float h, double light, float fr, int ribs, bool vertical)
    {
        var gr = Sh(Green, light); var st = Sh(Steel, light);
        using (var p = RR(0, 0, w, h, 0)) Grad(g, p, Sh(gr, 1.14), Sh(gr, 0.8), 90);
        for (int i = 0; i < ribs; i++)
        {
            float a = vertical ? fr + (w - 2 * fr) * (i + 1) / (ribs + 1f) : fr + (h - 2 * fr) * (i + 1) / (ribs + 1f);
            if (vertical) { Seg(g, Sh(gr, 0.5), 3.4f, a + 2.4f, fr, a + 2.4f, h - fr); Seg(g, Sh(gr, 1.5), 2.6f, a, fr, a, h - fr); }
            else { Seg(g, Sh(gr, 0.5), 3.4f, fr, a + 2.6f, w - fr, a + 2.6f); Seg(g, Sh(gr, 1.5), 2.6f, fr, a, w - fr, a); }
        }
        // cat terkelupas / goresan
        for (int i = 0; i < (int)(w * h / 1500); i++)
        {
            float x = fr + (float)N.H(i, 1, 71) * (w - 2 * fr), y = fr + (float)N.H(i, 2, 72) * (h - 2 * fr), l = 3 + (float)N.H(i, 3, 73) * 11;
            Seg(g, CA(120, 168, 176, 160), 0.9f, x, y, x + l, y - l * 0.35f); Seg(g, CA(90, 20, 26, 14), 0.8f, x, y + 1, x + l, y + 1 - l * 0.35f);
        }
        // rangka
        using (var b = new SolidBrush(CA(110, 8, 10, 8))) { g.FillRectangle(b, fr, fr, w - 2 * fr, 4); g.FillRectangle(b, fr, fr, 4, h - 2 * fr); }
        using (var p = RR(0, 0, w, fr, 0)) Grad(g, p, Sh(st, 1.5), Sh(st, 0.85), 90);
        using (var p = RR(0, h - fr, w, fr, 0)) Grad(g, p, Sh(st, 1.1), Sh(st, 0.55), 90);
        using (var p = RR(0, 0, fr, h, 0)) Grad(g, p, Sh(st, 1.35), Sh(st, 0.8), 0);
        using (var p = RR(w - fr, 0, fr, h, 0)) Grad(g, p, Sh(st, 1.1), Sh(st, 0.6), 0);
    }

    // face: 0 tutup atas, 1 badan depan, 2 badan samping, 3 tutup depan, 4 tutup samping, 5 bagian dalam tutup, 6 rongga badan
    public static Cv ChestFace(int face)
    {
        const int W = 240, D = 160, HB = 104, HL = 40;
        switch (face)
        {
            case 0: return Draw(W, D, false, 0.10, 81, g =>
            {
                Plate(g, W, D, 1.2, 15, 4, false);
                // dua sabuk baja melintang
                foreach (float x in new[] { 46f, W - 46f - 20 })
                {
                    using (var p = RR(x, 0, 20, D, 0)) { Grad(g, p, Sh(Steel, 1.5), Sh(Steel, 0.8), 0); }
                    Rivet(g, x + 10, 9); Rivet(g, x + 10, D - 10); Rivet(g, x + 10, D / 2f);
                }
                // lambang bintang putih pudar
                var pts = new PointF[10];
                for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 == 0 ? 33 : 13.5; pts[i] = new PointF((float)(W / 2.0 + Math.Cos(a) * r), (float)(D / 2.0 + 2 + Math.Sin(a) * r)); }
                using (var b = new SolidBrush(CA(215, 226, 226, 208))) g.FillPolygon(b, pts);
                foreach (float x in new[] { 8f, W - 8f }) foreach (float y in new[] { 8f, D - 9f }) Rivet(g, x, y);
            });
            case 1: return Draw(W, HB, false, 0.10, 82, g =>
            {
                Plate(g, W, HB, 0.98, 12, 0, false);
                foreach (float x in new[] { 46f, W - 46f - 20 }) { using (var p = RR(x, 0, 20, HB, 0)) Grad(g, p, Sh(Steel, 1.3), Sh(Steel, 0.62), 0); Rivet(g, x + 10, 14); Rivet(g, x + 10, HB - 12); }
                // strip peringatan di bawah
                var st = g.Save(); g.SetClip(new RectangleF(70, 70, W - 140, 17));
                using (var b = new SolidBrush(C(222, 178, 46))) g.FillRectangle(b, 70, 70, W - 140, 17);
                for (int i = -2; i < 12; i++) using (var p = Poly(66 + i * 18, 90, 75 + i * 18, 90, 93 + i * 18, 68, 84 + i * 18, 68)) using (var b = new SolidBrush(C(30, 30, 28))) g.FillPath(b, p);
                g.Restore(st);
                // pelat kunci emas
                using (var p = RR(W / 2f - 21, 0, 42, 48, 7)) { Grad(g, p, Sh(Gold, 1.28), Sh(Gold, 0.66), 80); Line(g, p, C(82, 56, 16), 2f); }
                using (var b = new SolidBrush(C(26, 20, 10))) { g.FillEllipse(b, W / 2f - 6, 13, 12, 12); g.FillRectangle(b, W / 2f - 2.8f, 22, 5.6f, 13); }
                foreach (float x in new[] { 6f, W - 6f }) foreach (float y in new[] { 7f, HB - 7f }) Rivet(g, x, y);
            });
            case 2: return Draw(D, HB, false, 0.10, 83, g =>
            {
                Plate(g, D, HB, 0.74, 12, 3, false);
                using (var p = RR(D / 2f - 30, 34, 60, 12, 5)) { Grad(g, p, C(40, 42, 44), C(18, 18, 20), 90); }
                using (var pen = new Pen(C(120, 126, 132), 5f)) g.DrawArc(pen, D / 2f - 24, 30, 48, 36, 10, 160);
            });
            case 3: return Draw(W, HL, false, 0.10, 84, g =>
            {
                Plate(g, W, HL, 1.06, 8, 0, false);
                foreach (float x in new[] { 46f, W - 46f - 20 }) using (var p = RR(x, 0, 20, HL, 0)) Grad(g, p, Sh(Steel, 1.35), Sh(Steel, 0.7), 0);
                using (var p = RR(W / 2f - 15, 8, 30, HL - 8, 5)) { Grad(g, p, Sh(Gold, 1.35), Sh(Gold, 0.78), 90); Line(g, p, C(82, 56, 16), 2f); }
            });
            case 4: return Draw(D, HL, false, 0.10, 85, g => Plate(g, D, HL, 0.8, 8, 0, false));
            case 5: return Draw(W, D, false, 0.08, 86, g =>
            {   // bagian dalam tutup: busa gelap dengan rangka
                using (var p = RR(0, 0, W, D, 0)) Grad(g, p, Sh(Steel, 1.1), Sh(Steel, 0.6), 90);
                using (var p = RR(13, 13, W - 26, D - 26, 5)) Grad(g, p, C(54, 58, 52), C(30, 33, 29), 90);
                for (int y = 24; y < D - 18; y += 13) for (int x = 24; x < W - 18; x += 13) using (var b = new SolidBrush(CA(120, 14, 16, 13))) g.FillEllipse(b, x, y, 7, 7);
            });
            default: return Draw(W, D, false, 0.08, 87, g =>
            {   // rongga: bibir baja, dinding dalam gelap, jerami/peluru berkilau
                using (var p = RR(0, 0, W, D, 0)) Grad(g, p, Sh(Steel, 1.4), Sh(Steel, 0.75), 90);
                using (var p = RR(12, 12, W - 24, D - 24, 3)) Grad(g, p, C(10, 12, 10), C(34, 38, 30), 90);
                using (var p = RR(26, 42, W - 52, D - 60, 4)) Grad(g, p, C(30, 34, 26), C(52, 56, 40), 90);
                for (int i = 0; i < 170; i++)
                {
                    float x = 30 + (float)N.H(i, 4, 91) * (W - 74), y = 48 + (float)N.H(i, 5, 92) * (D - 74), a = (float)(N.H(i, 6, 93) * Math.PI), l = 14;
                    int v = (int)(N.H(i, 7, 94) * 70);
                    Seg(g, C(116 + v, 94 + v, 50 + v / 2), 1.5f, x, y, x + (float)Math.Cos(a) * l, y + (float)Math.Sin(a) * l * 0.6f);
                }
            });
        }
    }
}
