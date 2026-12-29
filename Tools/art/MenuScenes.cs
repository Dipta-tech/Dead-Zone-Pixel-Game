// DEAD ZONE - latar layar menu 1920x1080: kota karantina di bawah bulan darah (lobby), fajar saat helikopter menjemput (ending),
// dan gambar kartu chapter. Dipakai oleh make_menu.ps1 (C# 5, System.Drawing). Garis tanah di y = 600 (= 100 pada bingkai UI 320x180).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class MenuScenes
{
    const int W = 1920, H = 1080, G = 600;
    class Pal
    {
        public float[] top, mid, hor, orb, haze, ground, fire; public float orbX, orbY, orbR, cloud, wet; public Color far, near, wall; public bool dawn, hospital, metro;
    }
    static float[] A(float r, float g, float b) { return new[] { r, g, b }; }
    static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
    static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }
    static Color Mix(Color a, Color b, float t) { return C(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }

    static Pal Night() { return new Pal { top = A(0.020f, 0.022f, 0.040f), mid = A(0.10f, 0.052f, 0.060f), hor = A(0.42f, 0.185f, 0.125f), orb = A(0.84f, 0.60f, 0.47f), haze = A(0.34f, 0.135f, 0.095f), ground = A(0.075f, 0.070f, 0.080f), fire = A(1f, 0.42f, 0.12f), orbX = 1330, orbY = 232, orbR = 168, cloud = 1f, wet = 1f, far = C(255, 72, 36, 33), near = C(255, 16, 11, 15), wall = C(255, 58, 50, 50) }; }
    static Pal Dawn() { return new Pal { top = A(0.10f, 0.17f, 0.30f), mid = A(0.52f, 0.38f, 0.40f), hor = A(1.0f, 0.70f, 0.36f), orb = A(1f, 0.93f, 0.72f), haze = A(0.95f, 0.58f, 0.30f), ground = A(0.17f, 0.14f, 0.13f), fire = A(1f, 0.6f, 0.25f), orbX = 1240, orbY = 520, orbR = 74, cloud = 0.6f, wet = 0.9f, far = C(255, 178, 116, 88), near = C(255, 44, 34, 42), wall = C(255, 86, 72, 66), dawn = true }; }
    static Pal Ward() { return new Pal { top = A(0.010f, 0.030f, 0.036f), mid = A(0.03f, 0.10f, 0.11f), hor = A(0.16f, 0.42f, 0.36f), orb = A(0.75f, 1f, 0.90f), haze = A(0.10f, 0.32f, 0.28f), ground = A(0.05f, 0.07f, 0.075f), fire = A(0.4f, 1f, 0.75f), orbX = 1480, orbY = 170, orbR = 92, cloud = 1f, wet = 1f, far = C(255, 24, 64, 60), near = C(255, 9, 20, 22), wall = C(255, 40, 58, 56), hospital = true }; }

    static Pal Metro() { return new Pal { top = A(0.012f, 0.016f, 0.040f), mid = A(0.05f, 0.06f, 0.14f), hor = A(0.22f, 0.26f, 0.46f), orb = A(0.70f, 0.80f, 1f), haze = A(0.14f, 0.17f, 0.32f), ground = A(0.06f, 0.065f, 0.085f), fire = A(1f, 0.62f, 0.25f), orbX = 420, orbY = 150, orbR = 70, cloud = 1f, wet = 1f, far = C(255, 34, 40, 72), near = C(255, 9, 10, 20), wall = C(255, 52, 56, 70), metro = true }; }

    static void Sky(int[] px, Pal p, int seed)
    {
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float t = Nz.C01(y / (float)G), k = t * t; var c = new float[3]; for (int i = 0; i < 3; i++) c[i] = t < 0.5f ? Nz.L(p.top[i], p.mid[i], Nz.S(0, 0.5f, t)) : Nz.L(p.mid[i], p.hor[i], Nz.S(0.5f, 1.05f, t));
                float dx = x - p.orbX, dy = y - p.orbY, d = (float)Math.Sqrt(dx * dx + dy * dy), halo = (float)Math.Exp(-d / (p.orbR * 2.1f)) * 0.75f + (float)Math.Exp(-d / (p.orbR * 6f)) * 0.28f;
                // awan berlapis: makin dekat kaki langit makin gepeng
                float q = 1f / (0.16f + (1 - t) * 0.9f); float n = Nz.F(x * q / 520f + 3, (y - G) * q / 210f, seed, 6), n2 = Nz.F(x * q / 190f, (y - G) * q / 90f + 9, seed + 5, 5); float cl = Nz.S(0.42f, 0.74f, n * 0.75f + n2 * 0.25f) * p.cloud;
                if (d < p.orbR + 2)
                {
                    float m = Nz.C01(p.orbR + 1 - d), cr = Nz.F(x / 62f, y / 62f, 77, 5), sph = (float)Math.Sqrt(Math.Max(0, 1 - d * d / (p.orbR * p.orbR))), lum = p.dawn ? 1.5f : (0.60f + 0.55f * Nz.S(0.36f, 0.62f, cr)) * (0.62f + 0.38f * sph);
                    for (int i = 0; i < 3; i++) c[i] = Nz.L(c[i], p.orb[i] * lum, m * (1 - cl * 0.62f));
                }
                for (int i = 0; i < 3; i++)
                {
                    c[i] += p.orb[i] * halo * (1 - cl * 0.35f); float body = Nz.L(p.top[i] * 0.8f, p.mid[i] * 0.9f, t), lit = p.orb[i] * halo * 1.5f + p.hor[i] * k * 0.45f; c[i] = Nz.L(c[i], body + lit * (0.35f + 0.9f * Nz.C01(n2 * 1.6f - 0.45f)), cl * 0.72f);
                }
                px[y * W + x] = Nz.Rgb(1, c[0], c[1], c[2]);
            }
    }

    // satu lapis gedung rusak: puncak bergerigi, jendela, antena, tangki air
    static void Row(Graphics g, Random r, int baseY, int hMin, int hMax, int wMin, int wMax, Color col, float lit, Color glow, Func<int, float> env)
    {
        int x = -40;
        using (var b = new SolidBrush(col)) using (var dk = new SolidBrush(Mix(col, Color.Black, 0.45f))) using (var edge = new Pen(Mix(col, glow, 0.35f), 2))
            while (x < W + 40)
            {
                int w = r.Next(wMin, wMax), h = (int)(r.Next(hMin, hMax) * env(x + w / 2)), top = baseY - h; var pts = new List<PointF>(); pts.Add(P(x, baseY)); bool broken = r.NextDouble() < 0.55;
                if (broken) { int n = Math.Max(4, w / 13); double lean = r.NextDouble() * 2 - 1, v = 0; for (int i = 0; i <= n; i++) { v = v * 0.45 + (r.NextDouble() - 0.35) * h * 0.13; pts.Add(P(x + w * i / (double)n, top + Math.Max(0, (lean * (i / (double)n - 0.5) + 0.5) * h * 0.22 + v))); } }
                else { pts.Add(P(x, top)); if (r.NextDouble() < 0.4) { pts.Add(P(x + w * 0.25, top)); pts.Add(P(x + w * 0.25, top - h * 0.08)); pts.Add(P(x + w * 0.7, top - h * 0.08)); pts.Add(P(x + w * 0.7, top)); } pts.Add(P(x + w, top)); }
                pts.Add(P(x + w, baseY)); g.FillPolygon(b, pts.ToArray()); for (int i = 1; i < pts.Count - 2; i++) g.DrawLine(edge, pts[i], pts[i + 1]);
                int gw = Math.Max(5, w / r.Next(6, 10)), gh = (int)(gw * 1.35);
                for (int wy = top + (broken ? (int)(h * 0.30) : 14); wy < baseY - gh; wy += gh + gh / 2 + 2)
                    for (int wx = x + gw / 2 + 2; wx < x + w - gw; wx += gw + gw / 2 + 1)
                    {
                        double q = r.NextDouble(); if (q < lit) using (var l = new SolidBrush(C(150 + r.Next(90), glow.R, (int)(glow.G * (0.7 + r.NextDouble() * 0.3)), glow.B))) g.FillRectangle(l, wx, wy, gw, gh); else if (q < 0.80) g.FillRectangle(dk, wx, wy, gw, gh);
                    }
                if (!broken) { int ax = x + r.Next(8, Math.Max(9, w - 8)), ah = r.Next(16, 60); g.DrawLine(edge, ax, top, ax, top - ah); g.DrawLine(edge, ax - 7, top - ah * 0.7f, ax + 7, top - ah * 0.7f); }
                x += w + r.Next(-6, 16);
            }
    }

    static void Haze(Graphics g, float[] c, int y0, int y1, int a) { using (var b = new LinearGradientBrush(new Rectangle(0, y0 - 1, W, y1 - y0 + 2), C(0, (int)(c[0] * 255), (int)(c[1] * 255), (int)(c[2] * 255)), C(a, (int)(c[0] * 255), (int)(c[1] * 255), (int)(c[2] * 255)), 90f)) g.FillRectangle(b, 0, y0, W, y1 - y0); }
    static void Glow(Graphics g, float x, float y, float rx, float ry, int a, float[] c) { using (var p = new GraphicsPath()) { p.AddEllipse(x - rx, y - ry, rx * 2, ry * 2); using (var b = new PathGradientBrush(p)) { var k = C(0, (int)(c[0] * 255), (int)(c[1] * 255), (int)(c[2] * 255)); b.CenterColor = Color.FromArgb(a, k); b.SurroundColors = new[] { k }; b.FocusScales = new PointF(0.02f, 0.02f); g.FillPath(b, p); } } }
    static void Smoke(Graphics g, Random r, float x, float y, float len, float drift, Color c) { for (int i = 0; i < 46; i++) { float t = i / 46f, s = 12 + t * len * 0.26f; Glow(g, x + drift * t * t + (float)(r.NextDouble() - 0.5) * s * 0.9f, y - len * t, s * 1.5f, s, (int)(105 * (1 - t) * (0.5 + r.NextDouble() * 0.5)), A(c.R / 255f, c.G / 255f, c.B / 255f)); } }

    static void Zombie(Graphics g, Random r, float x, float y, float h, Color c)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform((r.Next(2) == 0 ? -1 : 1) * h, h); g.RotateTransform((float)(r.NextDouble() - 0.5) * 12); double a = r.NextDouble() * 0.12, s = 0.06 + r.NextDouble() * 0.08;
        using (var b = new SolidBrush(c)) using (var p = new Pen(c, 0.10f)) using (var q = new Pen(c, 0.07f))
        {
            p.StartCap = p.EndCap = q.StartCap = q.EndCap = LineCap.Round; p.LineJoin = q.LineJoin = LineJoin.Round;
            g.DrawLines(p, new[] { P(-0.02, -0.46), P(0.02 - s, -0.24), P(-0.05 - s, 0) }); g.DrawLines(p, new[] { P(0.03, -0.46), P(0.07 + s, -0.24), P(0.05 + s, 0) });
            g.FillPolygon(b, new[] { P(-0.11, -0.80), P(0.10, -0.82), P(0.09, -0.42), P(-0.08, -0.42) }); g.FillEllipse(b, 0.00f + (float)a * 0.5f, -1.0f, 0.145f, 0.18f);
            g.DrawLines(q, new[] { P(0.08, -0.77), P(0.20, -0.66 + a), P(0.34, -0.70 + a * 2) }); g.DrawLines(q, new[] { P(-0.09, -0.77), P(-0.13, -0.58), P(0.02 - a, -0.40) });
        }
        g.Restore(st);
    }

    static void Coil(Graphics g, float x0, float x1, float y, float r, Color c) { using (var p = new Pen(c, 2.2f)) for (float x = x0; x < x1; x += r * 0.62f) g.DrawEllipse(p, x - r * 0.62f, y - r, r * 1.24f, r * 2); using (var p = new Pen(c, 1.6f)) for (float x = x0; x < x1; x += 9) { g.DrawLine(p, x - 3, y - r - 3, x + 3, y - r + 3); } }

    static void Sign(Graphics g, string s, float x, float y, float w, float h, Color bg, Color fg)
    {
        using (var b = new SolidBrush(Color.FromArgb(255, bg))) g.FillRectangle(b, x, y, w, h); using (var p = new Pen(fg, 3)) g.DrawRectangle(p, x + 5, y + 5, w - 10, h - 10);
        using (var ff = new FontFamily("Impact")) using (var gp = new GraphicsPath()) { gp.AddString(s, ff, 0, 100, new PointF(0, 0), StringFormat.GenericTypographic); var r = gp.GetBounds(); float k = Math.Min((w - 30) / r.Width, (h - 24) / r.Height); using (var m = new Matrix()) { m.Translate(x + w / 2, y + h / 2); m.Scale(k, k); m.Translate(-r.X - r.Width / 2, -r.Y - r.Height / 2); gp.Transform(m); } using (var b = new SolidBrush(fg)) g.FillPath(b, gp); }
    }

    // tembok karantina beton dengan kawat silet, menara jaga, dan gerbang yang jebol
    static void Wall(Graphics g, Random r, Pal p)
    {
        int y0 = 486, y1 = G + 12; const int gl = 1384, gr = 1676; var lit = Mix(p.wall, C(255, (int)(p.orb[0] * 255), (int)(p.orb[1] * 255), (int)(p.orb[2] * 255)), 0.28f); var dark = Mix(p.wall, Color.Black, 0.72f);
        for (int x = -10; x < W; x += 62)
        {
            if (x + 60 > gl && x < gr) continue; int tilt = r.Next(-3, 4), yy = y0 + r.Next(-3, 5); var q = new[] { P(x, yy + tilt), P(x + 59, yy - tilt), P(x + 59, y1), P(x, y1) };
            float far = Math.Min(1, Math.Abs(x - p.orbX) / 1000f); using (var b = new LinearGradientBrush(new Rectangle(0, y0 - 8, 10, y1 - y0 + 12), Mix(lit, p.wall, far), dark, 90f)) g.FillPolygon(b, q);
            using (var e = new Pen(Mix(lit, Color.White, 0.1f), 2)) g.DrawLine(e, q[0], q[1]); using (var e = new Pen(dark, 3)) g.DrawLine(e, q[1], q[2]);
            for (int i = 0; i < 5; i++) { float sx = x + 4 + r.Next(50); using (var b = new LinearGradientBrush(new RectangleF(sx, yy - 1, 6, 80), C(80 + r.Next(60), 8, 6, 8), C(0, 8, 6, 8), 90f)) g.FillRectangle(b, sx, yy + 2, 2 + r.Next(5), 20 + r.Next(56)); }
        }
        Coil(g, -10, gl - 8, y0 - 14, 17, Mix(lit, Color.Black, 0.25f)); Coil(g, gr + 12, W, y0 - 14, 17, Mix(lit, Color.Black, 0.25f));
        // cahaya dan gerombolan di balik gerbang yang jebol
        Glow(g, (gl + gr) / 2, G - 30, 260, 150, 190, p.hor); for (int i = 0; i < 26; i++) Zombie(g, r, gl + 14 + r.Next(gr - gl - 28), G - 2 + r.Next(10), 62 + r.Next(26), Mix(p.near, p.far, (float)r.NextDouble() * 0.35f));
        foreach (int x in new[] { gl - 26, gr - 4 })
        {
            using (var b = new LinearGradientBrush(new Rectangle(x, 400, 31, 10), lit, dark, 0f)) g.FillRectangle(b, x, 424, 30, y1 - 424); for (int i = 0; i < 6; i++) using (var b = new SolidBrush(i % 2 == 0 ? C(255, 190, 140, 30) : C(255, 16, 14, 14))) g.FillPolygon(b, new[] { P(x, 590 - i * 16), P(x + 30, 580 - i * 16), P(x + 30, 564 - i * 16), P(x, 574 - i * 16) });
        }
        using (var b = new SolidBrush(Mix(p.wall, Color.Black, 0.45f))) g.FillRectangle(b, gl - 30, 412, gr - gl + 60, 18); Sign(g, p.hospital ? "RUMAH SAKIT" : "ZONA KARANTINA", gl + 12, 366, gr - gl - 24, 62, C(255, 96, 14, 12), C(255, 236, 208, 178));
        // daun gerbang: satu roboh ke dalam, satu menggantung miring
        foreach (int s in new[] { 0, 1 })
        {
            var st = g.Save(); g.TranslateTransform(s == 0 ? gl + 4 : gr - 4, G + 8); g.RotateTransform(s == 0 ? -13 : 24); using (var pn = new Pen(Mix(p.wall, Color.Black, 0.3f), 7)) using (var bar = new Pen(Mix(p.wall, Color.Black, 0.5f), 4)) { int w = s == 0 ? 96 : -90; g.DrawLines(pn, new[] { P(0, 0), P(0, -150), P(w, -150), P(w, 0), P(0, 0) }); for (int i = 1; i < 7; i++) g.DrawLine(bar, w * i / 7f, 0, w * i / 7f, -150); g.DrawLine(pn, 0, -76, w, -76); } g.Restore(st);
        }
        foreach (int tx in new[] { 1010, 1826 }) Tower(g, tx, p, lit, dark);
        Sign(g, "DILARANG MASUK", 736, 512, 168, 44, C(255, 170, 124, 26), C(255, 20, 16, 14));
    }

    static void Tower(Graphics g, int x, Pal p, Color lit, Color dark)
    {
        using (var pn = new Pen(dark, 7)) using (var th = new Pen(dark, 4))
        {
            g.DrawLine(pn, x - 46, G, x - 32, 372); g.DrawLine(pn, x + 46, G, x + 32, 372); for (int i = 0; i < 4; i++) { float a = 372 + i * 57, b = a + 57, wa = 32 + i * 3.5f, wb = wa + 3.5f; g.DrawLine(th, x - wa, a, x + wb, b); g.DrawLine(th, x + wa, a, x - wb, b); }
            using (var b = new SolidBrush(dark)) { g.FillRectangle(b, x - 50, 340, 100, 36); g.FillPolygon(b, new[] { P(x - 60, 290), P(x, 262), P(x + 60, 290) }); } foreach (int s in new[] { -44, 44 }) g.DrawLine(th, x + s, 290, x + s, 342); using (var e = new Pen(lit, 2)) { g.DrawLine(e, x - 60, 290, x, 262); g.DrawLine(e, x - 50, 340, x + 50, 340); }
        }
        Glow(g, x - 26, 322, 34, 30, 230, A(1f, 0.92f, 0.72f));
    }

    // aspal basah dengan perspektif: genangan memantulkan langit, marka jalan mengarah ke gerbang
    static void Ground(int[] px, Pal p, int seed)
    {
        float vx = 1530; var sky = (int[])px.Clone();
        for (int y = G + 6; y < H; y++)
        {
            float z = 1f / (y - G + 26f) * 480f, fadeIn = Nz.S(G + 6, G + 30, y), near = (y - G) / (float)(H - G);
            for (int x = 0; x < W; x++)
            {
                float wx = (x - vx) * z / 100f, wz = z * 9f; float n = Nz.F(wx * 1.1f, wz * 1.6f, seed + 31, 5), fine = Nz.F(x / 3.2f, y / 2.0f, seed + 33, 2), pud = Nz.S(0.50f, 0.60f, Nz.F(wx * 0.42f + 7, wz * 0.9f, seed + 35, 4)) * p.wet;
                float alb = 0.65f + 0.6f * n + 0.35f * (fine - 0.5f); float crack = Nz.Crack(wx * 0.55f, wz * 0.75f, seed + 37, 0.010f) * (0.35f + 0.65f * near); alb *= 1 - 0.65f * crack;
                // cahaya kemerahan dari kaki langit, jalur pantulan bulan, dan api
                float mx = (x - p.orbX) / (150f + near * 260f), path = (float)Math.Exp(-mx * mx) * (0.55f + 0.6f * Nz.V(x / 46f, y / 5f, 8)), hor = (float)Math.Exp(-near * 3.2f);
                var c = new float[3]; int sy = Math.Max(0, G - 4 - (int)((y - G) * 0.95f)), sx = Math.Max(0, Math.Min(W - 1, x + (int)((Nz.V(x / 24f, y / 3.5f, 4) - 0.5f) * 26 * (0.4f + near)))), s = sky[sy * W + sx]; float[] m = { ((s >> 16) & 255) / 255f, ((s >> 8) & 255) / 255f, (s & 255) / 255f };
                for (int i = 0; i < 3; i++) { c[i] = p.ground[i] * alb * (1 + 0.5f * near) + p.hor[i] * hor * 0.30f * alb + p.orb[i] * path * (0.05f + 0.10f * (1 - near)) * alb; c[i] = Nz.L(c[i], m[i] * 0.62f + p.orb[i] * path * 0.10f, pud * (0.80f - 0.25f * near)); }
                float lane = Math.Abs(wx - 1.9f), lane2 = Math.Abs(wx + 4.4f); if ((lane < 0.11f || (lane2 < 0.11f && ((int)Math.Floor(wz * 0.62f)) % 2 == 0)) && n > 0.40f) for (int i = 0; i < 3; i++) c[i] += (lane < 0.11f ? new[] { 0.26f, 0.19f, 0.06f } : new[] { 0.20f, 0.19f, 0.18f })[i] * (0.4f + 0.5f * hor + 0.5f * path) * (1 - pud * 0.6f);
                int o = px[y * W + x]; px[y * W + x] = Nz.Rgb(1, Nz.L(((o >> 16) & 255) / 255f, c[0], fadeIn), Nz.L(((o >> 8) & 255) / 255f, c[1], fadeIn), Nz.L((o & 255) / 255f, c[2], fadeIn));
            }
        }
    }

    // bangkai mobil dari samping, menghadap kiri
    static void Wreck(Graphics g, float x, float y, float k, Color body, Color rim)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(k, k); Glow(g, 0, 2, 190, 22, 220, A(0, 0, 0));
        using (var p = new GraphicsPath())
        {
            p.AddCurve(new[] { P(-150, -18), P(-152, -46), P(-96, -60), P(-60, -66), P(-28, -98), P(48, -100), P(88, -68), P(146, -58), P(152, -20) }, 0.22f); p.CloseFigure(); using (var b = new LinearGradientBrush(new Rectangle(-160, -104, 320, 100), Mix(body, rim, 0.35f), Mix(body, Color.Black, 0.7f), 90f)) g.FillPath(b, p); using (var e = new Pen(rim, 2.4f)) g.DrawCurve(e, new[] { P(-152, -46), P(-96, -60), P(-60, -66), P(-28, -98), P(48, -100), P(88, -68), P(146, -58) }, 0.22f);
        }
        using (var b = new SolidBrush(C(255, 8, 6, 8))) { g.FillPolygon(b, new[] { P(-48, -66), P(-24, -91), P(6, -92), P(6, -66) }); g.FillPolygon(b, new[] { P(14, -66), P(14, -92), P(44, -92), P(72, -67) }); foreach (int s in new[] { -94, 94 }) g.FillEllipse(b, s - 28, -32, 56, 40); } using (var w = new Pen(Mix(body, Color.Black, 0.4f), 5)) foreach (int s in new[] { -94, 94 }) g.DrawEllipse(w, s - 14, -20, 28, 24);
        g.Restore(st);
    }

    static void Heli(Graphics g, float x, float y, float k, Color c)
    {
        var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(-7); g.ScaleTransform(k, k);
        using (var b = new SolidBrush(c)) using (var p = new Pen(c, 5)) using (var gp = new GraphicsPath())
        {
            gp.AddClosedCurve(new[] { P(-120, 6), P(-98, -26), P(-40, -44), P(36, -42), P(74, -20), P(70, 14), P(20, 32), P(-70, 32) }, 0.4f); g.FillPath(b, gp); g.FillPolygon(b, new[] { P(58, -24), P(232, -16), P(232, -6), P(60, 12) }); g.FillPolygon(b, new[] { P(214, -12), P(246, -62), P(260, -60), P(240, -4) }); g.FillRectangle(b, -18, -62, 16, 22);
            using (var q = new Pen(Color.FromArgb(170, c), 5)) g.DrawLine(q, -232, -66, 214, -62); g.DrawLine(p, -84, 52, 48, 52); g.DrawLine(p, -60, 30, -66, 52); g.DrawLine(p, 22, 30, 28, 52); using (var q = new Pen(Color.FromArgb(150, c), 3)) g.DrawEllipse(q, 222, -78, 44, 44);
            using (var w = new SolidBrush(C(150, 255, 214, 150))) g.FillPolygon(w, new[] { P(-104, -4), P(-88, -24), P(-58, -32), P(-58, -4) });
        }
        g.Restore(st);
    }

    static void Hospital(Graphics g, Random r, Pal p)
    {
        var body = Mix(p.near, p.far, 0.35f); using (var b = new LinearGradientBrush(new Rectangle(560, 130, 860, 480), Mix(body, p.far, 0.4f), p.near, 90f)) { g.FillRectangle(b, 620, 210, 700, 400); g.FillRectangle(b, 820, 120, 300, 120); }
        for (int y = 250; y < 560; y += 52) for (int x = 646; x < 1290; x += 46) { double q = r.NextDouble(); using (var b = new SolidBrush(q < 0.10 ? C(230, 150, 255, 214) : q < 0.16 ? C(220, 200, 60, 50) : C(255, 6, 14, 15))) g.FillRectangle(b, x, y, 30, 34); }
        Glow(g, 970, 180, 150, 130, 170, A(1f, 0.15f, 0.12f)); using (var b = new SolidBrush(C(255, 255, 70, 56))) { g.FillRectangle(b, 952, 138, 36, 92); g.FillRectangle(b, 924, 166, 92, 36); }
    }

    // pintu masuk stasiun bawah tanah dilihat dari jalan: dua dinding granit berkaca, kanopi kaca melengkung, papan nama biru
    // menyala, rolling door setengah terbuka, tangga yang turun ke cahaya kuning berkedip, garis polisi putus, zombie merayap naik
    static void Station(Graphics g, Random r, Pal p)
    {
        const float cx = 960, gy = 716, top = 512; float hw = 210, iw = 168; // tepi luar / dalam portal
        var granite = C(255, 46, 50, 62); var graniteLit = C(255, 92, 104, 140); var steel = C(255, 120, 132, 158); var deep = C(255, 4, 4, 8);
        Glow(g, cx, gy - 40, 420, 120, 150, A(0.25f, 0.4f, 0.9f));                                              // cahaya papan di aspal
        // lubang tangga: makin dalam makin gelap, cahaya hangat dari bawah
        using (var b = new LinearGradientBrush(new RectangleF(cx - iw, top, iw * 2, gy - top), deep, C(255, 26, 22, 24), 90f)) g.FillRectangle(b, cx - iw, top, iw * 2, gy - top);
        Glow(g, cx, top + 70, 150, 70, 200, A(1f, 0.70f, 0.32f));
        for (int i = 0; i < 13; i++)
        {   // anak tangga terdekat di bawah, makin ke atas makin sempit & gelap
            float t = i / 12f, y0 = gy - 4 - i * 13.5f; int lum = (int)(90 * (1 - t) + 10);
            using (var b = new SolidBrush(C(255, lum, lum - 4, lum - 8))) g.FillRectangle(b, cx - iw + 2, y0 - 6, iw * 2 - 4, 6);
            using (var pn = new Pen(C(255, (int)(200 * (1 - t) + 30), (int)(160 * (1 - t) + 20), 30), 2)) g.DrawLine(pn, cx - iw + 4, y0 - 6, cx + iw - 4, y0 - 6); // garis anti-selip kuning
        }
        foreach (int s in new[] { -1, 1 }) using (var pn = new Pen(steel, 4)) g.DrawLine(pn, cx + s * (iw - 18), gy - 30, cx + s * (iw - 40), top + 70); // pegangan tangga
        // rolling door setengah terbuka
        using (var b = new SolidBrush(C(255, 70, 74, 84))) g.FillRectangle(b, cx - iw, top, iw * 2, 58);
        using (var pn = new Pen(C(255, 40, 42, 50), 2)) for (float y = top + 6; y < top + 58; y += 7) g.DrawLine(pn, cx - iw, y, cx + iw, y);
        using (var b = new SolidBrush(C(255, 30, 30, 36))) g.FillRectangle(b, cx - iw, top + 56, iw * 2, 4);
        // dinding granit kiri-kanan dengan panel kaca
        foreach (int s in new[] { -1, 1 })
        {
            float x0 = s < 0 ? cx - hw : cx + iw, x1 = s < 0 ? cx - iw : cx + hw;
            using (var b = new LinearGradientBrush(new RectangleF(x0, top - 20, x1 - x0, gy - top + 20), graniteLit, granite, 90f)) g.FillRectangle(b, x0, top + 80, x1 - x0, gy - top - 80);
            using (var b = new SolidBrush(C(90, 120, 170, 210))) g.FillRectangle(b, x0 + 4, top, x1 - x0 - 8, 80);
            using (var pn = new Pen(steel, 3)) { g.DrawRectangle(pn, x0 + 4, top, x1 - x0 - 8, 80); g.DrawLine(pn, x0, top + 80, x1, top + 80); }
            for (int k = 0; k < 4; k++) using (var pn = new Pen(C(255, 30, 34, 44), 1)) g.DrawLine(pn, x0, top + 110 + k * 26, x1, top + 110 + k * 26);
        }
        // kanopi kaca melengkung
        using (var gp = new GraphicsPath())
        {
            gp.AddArc(cx - hw - 20, top - 120, (hw + 20) * 2, 200, 180, 180); gp.AddLine(cx + hw + 20, top - 20, cx - hw - 20, top - 20);
            using (var b = new LinearGradientBrush(new RectangleF(cx - hw - 20, top - 121, (hw + 20) * 2, 102), C(120, 150, 190, 255), C(60, 60, 90, 150), 90f)) g.FillPath(b, gp);
            using (var pn = new Pen(steel, 4)) g.DrawPath(pn, gp);
        }
        using (var pn = new Pen(steel, 3)) for (int k = 1; k < 8; k++) { double a = Math.PI * k / 8; float x = cx - (float)Math.Cos(a) * (hw + 20), y = top - 20 - (float)Math.Sin(a) * 100; g.DrawLine(pn, x, y, x, top - 20); }
        foreach (int s in new[] { -1, 1 }) using (var pn = new Pen(steel, 6)) g.DrawLine(pn, cx + s * (hw + 10), top - 20, cx + s * (hw + 10), top + 2);
        // papan nama STASIUN menyala + logo bulat (panah turun)
        Glow(g, cx, top - 150, 300, 80, 170, A(0.35f, 0.6f, 1f));
        Sign(g, "STASIUN", cx - 150, top - 190, 300, 62, C(255, 26, 70, 160), C(255, 236, 242, 255));
        using (var b = new SolidBrush(C(255, 236, 242, 255))) g.FillEllipse(b, cx - 214, top - 189, 60, 60);
        using (var b = new SolidBrush(C(255, 26, 70, 160))) { g.FillRectangle(b, cx - 189, top - 177, 10, 22); g.FillPolygon(b, new[] { P(cx - 200, top - 157), P(cx - 168, top - 157), P(cx - 184, top - 139) }); }
        // garis polisi putus melintang pintu
        using (var pn = new Pen(C(255, 226, 190, 40), 7)) { g.DrawCurve(pn, new[] { P(cx - hw, top + 150), P(cx - 60, top + 186), P(cx + 10, top + 214) }); g.DrawLine(pn, cx + 60, top + 230, cx + hw, top + 140); }
        using (var pn = new Pen(C(255, 16, 14, 12), 7)) { pn.DashPattern = new[] { 1.2f, 1.6f }; g.DrawCurve(pn, new[] { P(cx - hw, top + 150), P(cx - 60, top + 186), P(cx + 10, top + 214) }); g.DrawLine(pn, cx + 60, top + 230, cx + hw, top + 140); }
        // zombie naik dari tangga (siluet dengan cahaya di belakang)
        for (int i = 0; i < 6; i++) Zombie(g, r, cx - 120 + r.Next(240), top + 120 + i * 14, 70 + i * 7, C(255, 8, 7, 10));
        // kerucut & papan "JALUR DITUTUP" tergeletak
        Sign(g, "DITUTUP", cx + 60, gy + 14, 130, 40, C(255, 170, 124, 26), C(255, 20, 16, 14));
        foreach (float x in new[] { cx - hw - 60, cx - hw - 20 }) using (var b = new SolidBrush(C(255, 200, 80, 30))) g.FillPolygon(b, new[] { P(x - 16, gy), P(x + 16, gy), P(x + 3, gy - 46), P(x - 3, gy - 46) });
    }

    static Bitmap Scene(Pal p, int seed)
    {
        var r = new Random(seed); var px = new int[W * H]; Sky(px, p, seed); var b = new Bitmap(W, H, PixelFormat.Format32bppArgb); Nz.Set(b, px); var warm = C(255, (int)(p.fire[0] * 255), (int)(p.fire[1] * 220 + 30), (int)(p.fire[2] * 220 + 20));
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Row(g, r, G, 170, 330, 60, 130, p.far, 0.01f, warm, x => 0.75f + 0.45f * (float)Math.Sin(x / 270.0) * (float)Math.Sin(x / 270.0)); Haze(g, p.haze, 250, G, 150);
            Smoke(g, r, 560, 430, 380, 210, Mix(p.near, p.far, 0.35f)); Glow(g, 560, 470, 130, 90, 170, p.fire);
            Row(g, r, G, 130, 330, 80, 170, Mix(p.far, p.near, 0.55f), 0.025f, warm, x => x > 1150 && x < 1560 ? 0.5f : 1f); Haze(g, p.haze, 330, G, 135);
            if (p.hospital) Hospital(g, r, p); Smoke(g, r, 1760, 420, 400, 150, p.near); Glow(g, 1752, 470, 150, 90, 150, p.fire);
            Row(g, r, G, 90, 400, 110, 230, Mix(p.far, p.near, 0.88f), 0.04f, warm, x => x > 1010 && x < 1700 ? 0.28f : p.hospital && x > 480 ? 0.3f : 1f); Haze(g, p.haze, 420, G, 110);
            if (p.metro) { using (var kb = new SolidBrush(Mix(p.wall, Color.Black, 0.55f))) g.FillRectangle(kb, 0, G - 26, W, 38); Coil(g, -10, W, G - 34, 12, Mix(p.wall, Color.Black, 0.35f)); }
            else Wall(g, r, p);
        }
        px = Nz.Get(b); Ground(px, p, seed); Nz.Set(b, px);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; Haze(g, p.haze, 545, G + 14, 70); for (int i = 0; i < 34; i++) { float a = 1 - Math.Abs(i - 17) / 17f; Glow(g, r.Next(W), G + 4 + r.Next(26), 130 + r.Next(200), 12 + r.Next(18), (int)(46 * a), p.haze); }
            var rim = C(255, (int)(Math.Min(1, p.hor[0] + 0.1f) * 235), (int)(p.hor[1] * 235), (int)(p.hor[2] * 235)); Glow(g, 1700, 632, 280, 60, 150, p.fire); Glow(g, 806, 630, 240, 50, 130, p.fire); Wreck(g, 1742, 662, 0.86f, C(255, 40, 30, 32), rim); Wreck(g, 800, 646, 0.66f, C(255, 34, 36, 44), rim);
            for (int i = 0; i < 9; i++) Zombie(g, r, p.metro ? (i < 5 ? 560 + r.Next(170) : 1210 + r.Next(260)) : 930 + r.Next(420), G + 10 + r.Next(p.metro ? 60 : 16), 66 + r.Next(20), Mix(p.near, p.far, 0.12f));
            if (p.metro) Station(g, r, p);
            if (p.dawn) Heli(g, 640, 210, 1.15f, C(255, 40, 30, 36)); else if (!p.hospital && !p.metro) Heli(g, 1640, 116, 0.30f, C(255, 30, 10, 14));
            // latar depan gelap: puing dan kawat duri membingkai bagian bawah
            using (var d = new SolidBrush(C(255, 5, 4, 6)))
            {
                var pts = new List<PointF>(); pts.Add(P(-10, H + 10)); for (int x = -10; x <= W + 20; x += 22) { double e = Math.Abs(x - 1050) / 1050.0; pts.Add(P(x, H - 8 - e * e * 78 - r.NextDouble() * (10 + 24 * e))); } pts.Add(P(W + 20, H + 10)); g.FillPolygon(d, pts.ToArray());
                for (int i = 0; i < 9; i++) { int x = i < 5 ? i * 70 + 10 : W - (i - 5) * 78 - 20; using (var pn = new Pen(C(255, 5, 4, 6), 7)) g.DrawLine(pn, x, H, x + r.Next(-14, 14), H - 130 - r.Next(40)); }
            }
            Coil(g, -20, 330, H - 112, 30, C(255, 10, 7, 9)); Coil(g, W - 320, W + 20, H - 112, 30, C(255, 10, 7, 9));
        }
        px = Nz.Get(b);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float vx = (x - W / 2f) / (W / 2f), vy = (y - H / 2f) / (H / 2f), v = 1 - (p.dawn ? 0.30f : 0.48f) * Nz.C01((vx * vx + vy * vy) * 0.62f), gr = (Nz.V(x * 0.9f, y * 0.9f, 91) - 0.5f) * 0.035f; int c = px[y * W + x];
                px[y * W + x] = Nz.Rgb(1, ((c >> 16) & 255) / 255f * v + gr, ((c >> 8) & 255) / 255f * v + gr, (c & 255) / 255f * v + gr);
            }
        Nz.Set(b, px); return b;
    }

    static void Jpg(Bitmap b, string f) { ImageCodecInfo ci = null; foreach (var c in ImageCodecInfo.GetImageEncoders()) if (c.MimeType == "image/jpeg") ci = c; using (var e = new EncoderParameters(1)) { e.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 93L); b.Save(f, ci, e); } }
    static void Card(Bitmap src, Rectangle cut, string f) { using (var o = new Bitmap(420, 560, PixelFormat.Format24bppRgb)) using (var g = Graphics.FromImage(o)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(src, new Rectangle(0, 0, 420, 560), cut, GraphicsUnit.Pixel); Jpg(o, f); } }

    public static void Chapter3(string dir) { using (var m = Scene(Metro(), 21)) Card(m, new Rectangle(638, 60, 645, 860), dir + "\\chapter_3.jpg"); }

    public static void All(string dir)
    {
        using (var n = Scene(Night(), 7)) { Jpg(n, dir + "\\menu_night.jpg"); Card(n, new Rectangle(1150, 60, 645, 860), dir + "\\chapter_1.jpg"); }
        using (var d = Scene(Dawn(), 7)) Jpg(d, dir + "\\menu_dawn.jpg");
        using (var h = Scene(Ward(), 12)) Card(h, new Rectangle(640, 40, 645, 860), dir + "\\chapter_2.jpg");
        Chapter3(dir);
    }
}
