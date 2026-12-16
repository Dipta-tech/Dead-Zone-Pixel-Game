using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// Cat badan helikopter serbu bantuan udara (GunshipModel.cs). Ukuran & arti alpha sama dengan HeliSkin.cs.
// Abu-abu baja loreng halus, sambungan panel + paku keling, kaca kokpit dengan awak di dalamnya, kisi mesin, jelaga knalpot,
// garis merah-putih di ekor, dan strip lampu formasi yang menyala redup.
public static partial class HeliSkin
{
    static readonly Color GBase = C(122, 134, 142), GDark = C(84, 95, 103), GDeep = C(60, 68, 75), GLite = C(150, 161, 167), GBelly = C(72, 79, 85),
        GLine = CA(170, 26, 30, 34), GHi = CA(90, 214, 226, 232), GRed = C(196, 40, 30), GBone = C(224, 222, 210), GYel = C(222, 176, 44);

    static void Seam(Pen2 c, params float[] p)
    {
        var q = new float[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = p[i] + 0.016f; q[i + 1] = p[i + 1] - 0.014f; }
        c.Path(GHi, 0.010f, q); c.Path(GLine, 0.017f, p);
    }
    static void Rivets(Pen2 c, float x0, float y0, float x1, float y1, float gap)
    {
        float l = (float)Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int n = Math.Max(1, (int)(l / gap));
        for (int i = 0; i <= n; i++) { float k = i / (float)n, x = x0 + (x1 - x0) * k, y = y0 + (y1 - y0) * k; c.Dot(CA(120, 30, 34, 38), x, y, 0.0115f); c.Dot(CA(120, 210, 220, 226), x - 0.004f, y + 0.005f, 0.005f); }
    }
    static void Hatch(Pen2 c, float x0, float y0, float x1, float y1, Color fill)
    {
        c.Rect(fill, x0, y0, x1, y1); Seam(c, x0, y0, x1, y0, x1, y1, x0, y1, x0, y0);
        foreach (float x in new[] { x0 + 0.035f, x1 - 0.035f }) foreach (float y in new[] { y0 + 0.035f, y1 - 0.035f }) c.Dot(CA(190, 34, 38, 42), x, y, 0.014f);
    }
    static void Grille(Pen2 c, float x0, float y0, float x1, float y1, float gap)
    {
        c.Rect(C(24, 27, 30), x0, y0, x1, y1); for (float x = x0 + gap * 0.5f; x < x1; x += gap) { c.Path(C(78, 87, 94), gap * 0.34f, x, y0 + 0.01f, x, y1 - 0.01f); c.Path(C(120, 130, 136), gap * 0.1f, x - gap * 0.14f, y0 + 0.01f, x - gap * 0.14f, y1 - 0.01f); }
        c.Frame(C(50, 57, 63), 0.022f, x0, y0, x1, y1);
    }
    // loreng lembut bertepi bergelombang
    static void Camo(Pen2 c, Random r, int n, float y0, float y1, float size)
    {
        for (int i = 0; i < n; i++)
        {
            float x = X0 + (float)r.NextDouble() * XW, y = y0 + (float)r.NextDouble() * (y1 - y0), q = size * (0.7f + 0.7f * (float)r.NextDouble()); var col = i % 3 == 0 ? GLite : i % 3 == 1 ? GDark : C(102, 113, 121);
            c.Blob(CA(110, col.R, col.G, col.B), x, y, q * 1.07f, r); c.Blob(CA(150, col.R, col.G, col.B), x, y, q, r);
        }
    }
    static void Crew(Pen2 c, float x, float y)
    {
        c.Poly(CA(210, 44, 50, 40), x - 0.20f, y - 0.42f, x + 0.12f, y - 0.42f, x + 0.11f, y - 0.16f, x - 0.15f, y - 0.16f); c.Rect(CA(220, 22, 24, 26), x - 0.26f, y - 0.42f, x - 0.17f, y + 0.02f);
        c.Dot(C(86, 94, 72), x, y, 0.125f); c.Poly(C(16, 18, 20), x + 0.02f, y - 0.07f, x + 0.13f, y - 0.06f, x + 0.12f, y + 0.05f, x + 0.03f, y + 0.07f); c.Path(C(150, 180, 196), 0.014f, x + 0.07f, y + 0.03f, x + 0.11f, y + 0.02f);
    }
    // kaca: dasar gelap, awak, pantulan langit, bingkai
    static void Pane(Pen2 c, Pen2 m, float crewX, float crewY, params float[] p)
    {
        m.Poly(C(255, 0, 0), p); var st = c.g.Save();
        using (var gp = new GraphicsPath()) { var q = new PointF[p.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = c.map(p[i * 2], p[i * 2 + 1]); gp.AddPolygon(q); c.g.SetClip(gp, CombineMode.Intersect); }
        float x0 = 99, x1 = -99, y0 = 99, y1 = -99; for (int i = 0; i < p.Length; i += 2) { x0 = Math.Min(x0, p[i]); x1 = Math.Max(x1, p[i]); y0 = Math.Min(y0, p[i + 1]); y1 = Math.Max(y1, p[i + 1]); }
        for (int i = 0; i < 12; i++) { float k = i / 12f; c.Rect(C(10 + (int)(26 * k), 20 + (int)(44 * k), 28 + (int)(56 * k)), x0, y0 + (y1 - y0) * k, x1, y1); }
        if (crewX > -50) Crew(c, crewX, crewY);
        float w = x1 - x0; c.Poly(CA(64, 176, 214, 236), x0 + w * 0.10f, y0, x0 + w * 0.34f, y0, x0 + w * 0.74f, y1, x0 + w * 0.50f, y1); c.Poly(CA(44, 190, 224, 240), x0 + w * 0.44f, y0, x0 + w * 0.52f, y0, x0 + w * 0.92f, y1, x0 + w * 0.84f, y1);
        c.g.Restore(st); var loop = new float[p.Length + 2]; p.CopyTo(loop, 0); loop[p.Length] = p[0]; loop[p.Length + 1] = p[1]; c.Path(C(40, 46, 52), 0.052f, loop); c.Path(C(112, 122, 130), 0.012f, loop);
    }
    static void Glow(Pen2 c, Pen2 m, float x0, float y0, float x1, float y1) { c.Rect(C(46, 52, 48), x0 - 0.02f, y0 - 0.02f, x1 + 0.02f, y1 + 0.02f); c.Rect(C(190, 226, 120), x0, y0, x1, y1); m.Rect(C(0, 255, 0), x0, y0, x1, y1); }

    static void GunSide(Pen2 c, Pen2 m, bool flip)
    {
        var r = new Random(31); c.Rect(GBase, X0, 0, X0 + XW, HH); Camo(c, r, 34, 0.9f, 3.2f, 0.34f);
        for (int i = 0; i < 10; i++) c.Rect(CA(44, GBelly.R, GBelly.G, GBelly.B), X0, 0, X0 + XW, 0.92f - i * 0.035f); // perut menggelap halus
        // sambungan panel badan
        foreach (float x in new[] { 2.16f, 1.86f, 1.28f, 0.72f, 0.12f, -0.46f, -1.04f, -1.62f, -2.16f, -2.74f, -3.3f, -4.34f }) { Seam(c, x, 0.3f, x, 2.4f); Rivets(c, x - 0.045f, 0.4f, x - 0.045f, 2.3f, 0.082f); }
        Seam(c, 2.5f, 0.82f, 0.7f, 0.80f, -1.2f, 0.80f); Rivets(c, 1.8f, 0.845f, -1.1f, 0.845f, 0.09f); Seam(c, 1.9f, 1.16f, 0.1f, 1.22f, -1.4f, 1.22f); Seam(c, -1.6f, 1.36f, -5.2f, 1.66f); Rivets(c, -1.8f, 1.42f, -5.0f, 1.70f, 0.10f);
        // pintu perawatan, kisi, tutup bahan bakar, tanda
        Hatch(c, 0.82f, 0.90f, 1.20f, 1.12f, GDark); Hatch(c, 0.20f, 0.88f, 0.62f, 1.14f, C(112, 123, 131)); Hatch(c, -0.96f, 0.62f, -0.56f, 0.76f, GDark); Hatch(c, -1.54f, 1.24f, -1.12f, 1.46f, C(112, 123, 131)); Hatch(c, -2.64f, 1.46f, -2.26f, 1.66f, GDark);
        Grille(c, 1.34f, 0.92f, 1.74f, 1.08f, 0.05f); Grille(c, -2.06f, 1.18f, -1.72f, 1.36f, 0.05f); Grille(c, -3.22f, 1.60f, -2.96f, 1.72f, 0.045f);
        c.Dot(GDeep, -0.16f, 1.02f, 0.085f); c.Dot(GLite, -0.16f, 1.02f, 0.060f); c.Path(GRed, 0.022f, -0.2f, 1.02f, -0.12f, 1.02f);
        c.Poly(GYel, 1.06f, 0.66f, 1.28f, 0.60f, 1.28f, 0.72f); c.Rect(GYel, 1.28f, 0.645f, 1.46f, 0.675f); c.Text("RESCUE", GYel, 1.62f, 0.66f, 0.07f, flip, 0f);
        // lencana
        c.Dot(GBone, -0.74f, 1.03f, 0.19f); c.Dot(C(40, 46, 52), -0.74f, 1.03f, 0.163f); c.Poly(GRed, -0.74f, 1.16f, -0.63f, 0.95f, -0.85f, 0.95f); c.Poly(GBone, -0.74f, 1.10f, -0.70f, 1.00f, -0.78f, 1.00f);
        // mesin: mulut, panel, kisi, garis bahaya, jelaga
        c.Rect(CA(255, 108, 119, 127), -1.5f, 1.54f, 0.44f, 2.2f); Camo(c, new Random(8), 5, 1.6f, 2.1f, 0.16f); c.Rect(C(34, 38, 42), 0.30f, 1.5f, 0.46f, 2.2f);
        foreach (float x in new[] { 0.14f, -0.42f, -1.02f }) { Seam(c, x, 1.54f, x, 2.2f); Rivets(c, x - 0.04f, 1.6f, x - 0.04f, 2.12f, 0.075f); }
        Seam(c, 0.3f, 1.84f, -1.4f, 1.84f); Grille(c, -0.34f, 1.90f, 0.04f, 2.04f, 0.048f); Grille(c, -0.94f, 1.64f, -0.54f, 1.78f, 0.048f); Hatch(c, -0.32f, 1.62f, 0.04f, 1.78f, GDark); c.Rect(GRed, 0.20f, 1.5f, 0.235f, 2.2f); c.Rect(GYel, -1.12f, 1.5f, -1.09f, 2.2f);
        for (int i = 0; i < 16; i++) c.Blob(CA(30, 12, 12, 13), -1.42f - i * 0.11f, 1.92f - i * 0.006f, 0.15f + i * 0.006f, r);
        // ekor: pita, nama, strip lampu formasi, sirip berujung merah
        c.Rect(GRed, -3.86f, 0, -3.56f, HH); c.Rect(GBone, -3.95f, 0, -3.86f, HH); c.Rect(GBone, -3.56f, 0, -3.50f, HH); c.Text("ELANG", GBone, -2.74f, 1.56f, 0.21f, flip, 0f); Glow(c, m, -4.28f, 1.60f, -4.04f, 1.645f); Glow(c, m, -1.02f, 1.28f, -0.62f, 1.325f);
        c.Poly(GRed, -5.6f, 2.92f, -4.9f, 2.92f, -4.9f, 3.4f, -5.6f, 3.4f); c.Rect(GBone, -5.6f, 2.86f, -4.9f, 2.92f); Seam(c, -5.6f, 2.36f, -4.7f, 2.36f); Seam(c, -4.96f, 1.8f, -5.36f, 3.1f); c.Text("07", GBone, -5.14f, 2.18f, 0.22f, flip, 0f); Glow(c, m, -5.34f, 2.58f, -5.12f, 2.625f);
        // kokpit bertingkat
        c.Poly(GDeep, 2.2f, 1.14f, 1.62f, 1.72f, 1.0f, 1.9f, 1.0f, 1.14f); c.Poly(GDeep, 1.08f, 1.48f, 1.02f, 1.86f, 0.72f, 2.24f, 0.36f, 2.36f, 0.36f, 1.48f);
        Pane(c, m, -99, 0, 1.98f, 1.21f, 1.66f, 1.21f, 1.66f, 1.60f); Pane(c, m, 1.34f, 1.56f, 1.60f, 1.23f, 1.12f, 1.25f, 1.12f, 1.75f, 1.34f, 1.74f, 1.60f, 1.63f);
        Pane(c, m, -99, 0, 0.99f, 1.56f, 0.82f, 1.56f, 0.82f, 2.00f, 0.99f, 1.80f); Pane(c, m, 0.60f, 1.98f, 0.76f, 1.56f, 0.42f, 1.56f, 0.42f, 2.22f, 0.58f, 2.21f, 0.76f, 2.09f);
        // hidung
        c.Poly(C(46, 52, 57), 2.28f, 0.5f, 2.9f, 0.5f, 2.9f, 1.3f, 2.22f, 1.3f); Seam(c, 2.28f, 0.5f, 2.22f, 1.2f); c.Text("07", GBone, 2.02f, 1.0f, 0.15f, flip, 0f);
        Weather(c, 17); for (int i = 0; i < 26; i++) { float x = -4.6f + (float)r.NextDouble() * 6.4f, y = 1.0f + (float)r.NextDouble() * 0.9f; c.Path(CA(34, 28, 24, 20), 0.014f, x, y, x - 0.03f, y - 0.12f - 0.2f * (float)r.NextDouble()); } // lelehan oli & hujan
    }

    static void GunTop(Pen2 c, Pen2 m)
    {
        var r = new Random(44); c.Rect(C(128, 140, 148), X0, -2.1f, X0 + XW, 2.1f); Camo(c, r, 46, -2f, 2f, 0.34f);
        foreach (float x in new[] { 2.16f, 1.86f, 0.12f, -0.46f, -1.04f, -1.62f, -2.16f, -2.74f, -3.3f, -4.34f }) { Seam(c, x, -0.96f, x, 0.96f); Rivets(c, x - 0.045f, -0.5f, x - 0.045f, 0.5f, 0.082f); }
        // punggung: jalur pijak & tutup transmisi
        c.Rect(GDeep, -2.3f, -0.13f, -0.2f, 0.13f); Grille(c, -1.5f, -0.10f, -0.9f, 0.10f, 0.05f); Rivets(c, -2.2f, 0.11f, -0.3f, 0.11f, 0.08f); Rivets(c, -2.2f, -0.11f, -0.3f, -0.11f, 0.08f); c.Path(GLine, 0.016f, -2.3f, 0f, -5.2f, 0f);
        foreach (int s in new[] { -1, 1 })
        {
            // mesin
            c.Rect(C(116, 127, 135), -1.5f, s * 0.44f, 0.44f, s * 0.98f); Seam(c, 0.44f, s * 0.46f, -1.5f, s * 0.46f); c.Rect(C(34, 38, 42), 0.30f, s * 0.42f, 0.46f, s * 1.0f);
            foreach (float x in new[] { 0.14f, -0.42f, -1.02f }) Seam(c, x, s * 0.46f, x, s * 0.98f);
            float a = Math.Min(s * 0.54f, s * 0.86f), b = Math.Max(s * 0.54f, s * 0.86f); Grille(c, -0.36f, a, 0.06f, b, 0.05f); Hatch(c, -0.94f, a, -0.50f, b, GDark); c.Rect(GRed, 0.20f, s * 0.44f, 0.235f, s * 0.98f);
            for (int i = 0; i < 12; i++) c.Blob(CA(30, 12, 12, 13), -1.4f - i * 0.12f, s * (0.74f - i * 0.02f), 0.16f, r);
            // sayap pendek: pita merah-putih, tulisan larangan injak
            c.Rect(GRed, -0.8f, s * 1.30f, 0.4f, s * 1.46f); c.Rect(GBone, -0.8f, s * 1.46f, 0.4f, s * 1.50f); c.Rect(GBone, -0.8f, s * 1.26f, 0.4f, s * 1.30f); Seam(c, -0.46f, s * 0.98f, -0.46f, s * 2.0f); Rivets(c, -0.40f, s * 1.0f, -0.40f, s * 1.95f, 0.08f); Rivets(c, 0.02f, s * 1.0f, 0.02f, s * 1.95f, 0.08f);
            float g0 = Math.Min(s * 1.60f, s * 1.84f), g1 = Math.Max(s * 1.60f, s * 1.84f); Glow(c, m, -0.12f, g0, -0.08f, g1);
            // sayap ekor
            c.Rect(GRed, -5.6f, s * 0.92f, -4.6f, s * 1.3f); c.Rect(GBone, -5.6f, s * 0.87f, -4.6f, s * 0.92f); Seam(c, -5.16f, s * 0.2f, -5.16f, s * 1.2f);
            // kaca kokpit
            Pane(c, m, -99, 0, 1.98f, s * 0.035f, 1.66f, s * 0.035f, 1.66f, s * 0.25f); Pane(c, m, -99, 0, 1.60f, s * 0.035f, 1.12f, s * 0.035f, 1.12f, s * 0.33f, 1.60f, s * 0.28f);
            Pane(c, m, -99, 0, 0.99f, s * 0.035f, 0.80f, s * 0.035f, 0.80f, s * 0.31f, 0.99f, s * 0.22f); Pane(c, m, -99, 0, 0.74f, s * 0.035f, 0.42f, s * 0.035f, 0.42f, s * 0.36f, 0.74f, s * 0.33f);
        }
        c.Rect(GRed, -3.86f, -2, -3.56f, 2); c.Rect(GBone, -3.95f, -2, -3.86f, 2); c.Rect(GBone, -3.56f, -2, -3.50f, 2); c.Rect(C(46, 52, 57), 2.28f, -1f, 2.9f, 1f); Weather(c, 23);
    }

    public static Bitmap GunshipSide()
    {
        using (var c = new Pen2(W, H * 2)) using (var m = new Pen2(W, H * 2))
        {
            m.g.Clear(Color.Black);
            for (int s = 0; s < 2; s++)
            {
                int off = s == 0 ? H : 0; Func<float, float, PointF> f = (x, h) => new PointF((x - X0) * K * SS, (off + H - h * K) * SS);
                c.map = m.map = f; var clip = new Rectangle(0, off * SS, W * SS, H * SS); c.g.SetClip(clip); m.g.SetClip(clip); GunSide(c, m, s == 1);
            }
            return Join(c.bmp, m.bmp, W, H * 2);
        }
    }
    public static Bitmap GunshipTop()
    {
        using (var c = new Pen2(W, H)) using (var m = new Pen2(W, H)) { m.g.Clear(Color.Black); c.map = m.map = (x, y) => new PointF((x - X0) * K * SS, (H / 2f - y * K) * SS); GunTop(c, m); return Join(c.bmp, m.bmp, W, H); }
    }
}
