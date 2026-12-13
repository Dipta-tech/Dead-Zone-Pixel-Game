// DEAD ZONE - aset cutscene pembuka 3D (IntroCutscene.cs / CutStage.cs).
//  ExecRig : rangka pemain (hero_*) diwarnai ulang jadi kemeja putih, dasi hitam, celana & sepatu hitam -> v3/rig/exec_*
//  CutProps: properti set laboratorium (berdiri di dunia 3D, kena cahaya game), pisau lipat, teks pembuka & judul -> Art/cut
// C# 5 (Windows PowerShell Add-Type), dikompilasi bersama CutKit.cs.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using K = CutKit;

public static class ExecRig
{
    static int Ar(int c) { return (c >> 24) & 255; }
    static int Rr(int c) { return (c >> 16) & 255; }
    static int Gg(int c) { return (c >> 8) & 255; }
    static int Bb(int c) { return c & 255; }
    static int Pk(int a, int r, int g, int b) { return (K.Cl(a) << 24) | (K.Cl(r) << 16) | (K.Cl(g) << 8) | K.Cl(b); }
    static bool Skin(int c) { int r = Rr(c), g = Gg(c), b = Bb(c); return r > 95 && r > g * 1.28 && r > b * 1.15; }
    static double Lum(int c) { return 0.3 * Rr(c) + 0.59 * Gg(c) + 0.11 * Bb(c); }

    // pola loreng dihaluskan: luminans dirata-rata dalam jari-jari rad (hanya piksel kain)
    static double[] SmoothLum(int[] p, int w, int h, bool[] cloth, int rad)
    {
        var L = new double[p.Length]; var n = new double[p.Length]; var o = new double[p.Length];
        for (int i = 0; i < p.Length; i++) if (cloth[i]) { L[i] = Lum(p[i]); n[i] = 1; }
        // integral image
        var sl = new double[(w + 1) * (h + 1)]; var sn = new double[(w + 1) * (h + 1)];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = x + y * w, j = (x + 1) + (y + 1) * (w + 1);
                sl[j] = L[i] + sl[j - 1] + sl[j - (w + 1)] - sl[j - (w + 1) - 1];
                sn[j] = n[i] + sn[j - 1] + sn[j - (w + 1)] - sn[j - (w + 1) - 1];
            }
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = x + y * w; if (!cloth[i]) continue;
                int x0 = Math.Max(0, x - rad), x1 = Math.Min(w, x + rad + 1), y0 = Math.Max(0, y - rad), y1 = Math.Min(h, y + rad + 1);
                double s = sl[x1 + y1 * (w + 1)] - sl[x0 + y1 * (w + 1)] - sl[x1 + y0 * (w + 1)] + sl[x0 + y0 * (w + 1)];
                double c = sn[x1 + y1 * (w + 1)] - sn[x0 + y1 * (w + 1)] - sn[x1 + y0 * (w + 1)] + sn[x0 + y0 * (w + 1)];
                o[i] = c > 0 ? s / c : L[i];
            }
        return o;
    }

    // jarak (piksel) ke tepi transparan, dibatasi 'lim'
    static int[] EdgeDist(int[] p, int w, int h, int lim)
    {
        var d = new int[p.Length];
        for (int i = 0; i < p.Length; i++) d[i] = Ar(p[i]) < 100 ? 0 : lim;
        for (int it = 0; it < lim; it++)
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                {
                    int i = x + y * w; if (d[i] == 0) continue; int m = d[i];
                    if (x > 0) m = Math.Min(m, d[i - 1] + 1); if (x < w - 1) m = Math.Min(m, d[i + 1] + 1);
                    if (y > 0) m = Math.Min(m, d[i - w] + 1); if (y < h - 1) m = Math.Min(m, d[i + w] + 1);
                    d[i] = m;
                }
        return d;
    }

    // mode: "shirt" (kemeja putih), "pants" (hitam), "collar" (kerah putih di bawah dagu), "glove" (sarung tangan -> kulit)
    // warna pakaian warga sipil (mode civshirt / civpants / civcollar / civhair); Plaid = kemeja kotak-kotak
    static int[] CivShirt = { 200, 200, 200 }, CivPants = { 50, 50, 56 }, CivHair = null; static bool Plaid;
    static void Recolor(string src, string dst, string mode, int collarY, bool tie)
    {
        var bmp = new Bitmap(src); var b = new Bitmap(bmp.Width, bmp.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) g.DrawImage(bmp, 0, 0, bmp.Width, bmp.Height);
        bmp.Dispose();
        int w = b.Width, h = b.Height; var p = K.Get(b);
        var cloth = new bool[p.Length];
        for (int i = 0; i < p.Length; i++)
        {
            int c = p[i]; if (Ar(c) < 20) continue;
            bool sk = Skin(c); int y = i / w;
            if (mode == "collar" || mode == "polcollar" || mode == "civcollar") cloth[i] = !sk && y >= collarY && Lum(c) < 150;
            else if (mode == "civhair") cloth[i] = !sk && y < collarY && Lum(c) < 120;
            else if (mode == "glove") cloth[i] = !sk;
            else cloth[i] = !sk;
        }
        bool sharp = mode.StartsWith("civ") || mode.StartsWith("pol");
        var sm = SmoothLum(p, w, h, cloth, mode == "glove" ? 2 : sharp ? 6 : 13);
        var ed = EdgeDist(p, w, h, 4);
        var ed2 = sharp ? EdgeDist(p, w, h, 12) : null; // bayangan membulat dari tepi siluet (kain halus tanpa sisa loreng)
        double mean = 0, cnt = 0; for (int i = 0; i < p.Length; i++) if (cloth[i]) { mean += sm[i]; cnt++; }
        mean = cnt > 0 ? mean / cnt : 80;
        for (int i = 0; i < p.Length; i++)
        {
            if (!cloth[i]) continue;
            int c = p[i]; int a = Ar(c);
            double local = Lum(c) - sm[i];                         // detail halus (lipatan) dipertahankan sedikit
            double k = 0.88 + (sm[i] - mean) / 190.0 + local / 900.0;
            if (sharp && mode != "civhair")
            {   // warga & polisi: kain bersih bergradasi (tengah terang, tepi gelap, atas sedikit lebih terang) + lipatan tipis
                double round = 0.7 + 0.38 * ed2[i] / 12.0, lip = Math.Max(-0.07, Math.Min(0.07, local / 520.0));
                k = round * (1.06 - 0.14 * (i / w) / (double)h) * (1.0 + lip);
            }
            double edge = ed[i] <= 1 ? 0.45 : ed[i] == 2 ? 0.72 : 1.0; // garis tepi tetap gelap: siluet terbaca
            int r, gg, bl;
            if (mode == "civshirt" || mode == "civcollar")
            {
                k = Math.Max(0.4, Math.Min(1.1, k)) * edge;
                if (Plaid) { int x = i % w, yy = i / w; bool a1 = (x / 9) % 2 == 0, b1 = (yy / 9) % 2 == 0; k *= a1 && b1 ? 0.62 : a1 || b1 ? 0.82 : 1.0; }
                r = (int)(CivShirt[0] * k); gg = (int)(CivShirt[1] * k); bl = (int)(CivShirt[2] * k);
            }
            else if (mode == "civpants")
            {
                k = Math.Max(0.5, Math.Min(1.3, k)) * (edge < 1 ? 0.72 : 1);
                r = (int)(CivPants[0] * k); gg = (int)(CivPants[1] * k); bl = (int)(CivPants[2] * k);
            }
            else if (mode == "civhair")
            {   // rambut (& janggut) diwarnai ulang, terang-gelapnya dipertahankan
                double l = Math.Max(0.35, Math.Min(1.5, Lum(c) / 60.0));
                r = (int)(CivHair[0] * l); gg = (int)(CivHair[1] * l); bl = (int)(CivHair[2] * l);
            }
            else if (mode == "polshirt" || mode == "polcollar")
            {   // seragam dinas polisi: kemeja biru
                k = Math.Max(0.4, Math.Min(1.15, k)) * edge;
                r = (int)(62 * k); gg = (int)(98 * k); bl = (int)(172 * k);
            }
            else if (mode == "polpants")
            {   // celana biru tua
                k = Math.Max(0.5, Math.Min(1.3, k)) * (edge < 1 ? 0.72 : 1);
                r = (int)(32 * k); gg = (int)(42 * k); bl = (int)(82 * k);
            }
            else if (mode == "shirt" || mode == "collar")
            {
                k = Math.Max(0.42, Math.Min(1.06, k)) * edge;
                r = (int)(236 * k); gg = (int)(238 * k); bl = (int)(242 * k + (1 - k) * 18);
            }
            else if (mode == "pants")
            {
                k = Math.Max(0.55, Math.Min(1.5, 0.9 + (sm[i] - mean) / 90.0 + local / 400.0)) * (edge < 1 ? 0.7 : 1);
                r = (int)(30 * k); gg = (int)(31 * k); bl = (int)(36 * k);
            }
            else
            {
                k = Math.Max(0.5, Math.Min(1.15, 0.85 + (sm[i] - mean) / 120.0)) * (edge < 1 ? 0.75 : 1);
                r = (int)(214 * k); gg = (int)(150 * k); bl = (int)(112 * k);
            }
            if ((mode == "civpants" || mode == "polpants") && i / w > h * 0.86) { double s = Math.Max(0.6, k); r = (int)(36 * s); gg = (int)(32 * s); bl = (int)(30 * s); } // sepatu gelap
            p[i] = Pk(a, r, gg, bl);
        }
        if (tie && (mode == "polshirt" || mode == "civshirt")) Belt(p, w, h, cloth);
        else if (tie) { Tie(p, w, h, cloth); Belt(p, w, h, cloth); }
        K.Set(b, p);
        b.Save(dst, System.Drawing.Imaging.ImageFormat.Png); b.Dispose();
        Console.WriteLine(System.IO.Path.GetFileName(dst));
    }

    // dasi hitam di garis tengah dada (figur menghadap kanan, 3/4): simpul di bawah dagu, melebar ke bawah, ujung lancip di atas sabuk
    static void Tie(int[] p, int w, int h, bool[] cloth)
    {
        using (var bmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
        {
            using (var g = K.G(bmp))
            {
                K.FillP(g, Color.White, 160, 112, 173, 112, 175, 124, 158, 124);                     // simpul
                K.FillP(g, Color.White, 159, 124, 174, 124, 181, 214, 172, 228, 162, 216);          // badan dasi
            }
            var m = K.Get(bmp);
            for (int i = 0; i < p.Length; i++)
            {
                if (!cloth[i] || Ar(m[i]) < 128) continue;
                int x = i % w, y = i / w;
                bool knot = y < 124;
                double sh = 1.0 - 0.25 * Math.Abs(x - 167 - (y - 124) * 0.07) / 9.0 + (x < 165 + (y - 124) * 0.06 ? 0.15 : 0); // kilap satin di sisi kiri
                if (knot) sh *= 0.85;
                int v = (int)(26 * sh);
                p[i] = Pk(Ar(p[i]), v + 4, v + 4, v + 10);
            }
        }
    }

    // sabuk hitam di pinggang; sisa tali senapan di bahu belakang dibuang
    static void Belt(int[] p, int w, int h, bool[] cloth)
    {
        for (int i = 0; i < p.Length; i++)
        {
            int x = i % w, y = i / w;
            if (x < 108 && y < 126) { p[i] = 0; continue; }
            if (!cloth[i] || y < 226) continue;
            bool buckle = x >= 176 && x <= 186 && y <= 236;
            int v = buckle ? 150 : 26 + (y == 226 ? 14 : 0);
            p[i] = Pk(Ar(p[i]), v, v, buckle ? v - 20 : v + 4);
        }
    }

    // polisi (adegan baku tembak di JALAN UTAMA): rangka pemain diwarnai seragam cokelat, kepala tanpa helm (exec_head)
    public static void Police(string rig)
    {
        Func<string, string> P = n => System.IO.Path.Combine(rig, n + ".png");
        Recolor(P("hero_torso"), P("police_torso"), "polshirt", 0, true);
        Recolor(P("hero_torsob"), P("police_torsob"), "polshirt", 0, false);
        Recolor(P("hero_head"), P("police_head"), "polcollar", 108, false);
        Recolor(P("hero_headb"), P("police_headb"), "polcollar", 108, false);
        Recolor(P("hero_upper"), P("police_upper"), "polshirt", 0, false);
        Recolor(P("hero_fore"), P("police_fore"), "polshirt", 0, false);
        Recolor(P("hero_legs"), P("police_legs"), "polpants", 0, false);
        // perlengkapan: rompi taktis hitam bertulisan POLISI, lencana & epolet; topi pet polisi (cokelat tua, lidah hitam, lambang emas)
        Vest(P("police_torso"), true); Vest(P("police_torsob"), false);
        Cap(P("police_head"), false); Cap(P("police_headb"), true);
    }

    // ------------------------------------------------------------ lengan rapi (pengganti lengan asli yang menggumpal)
    // Lengan atas & bawah digambar ulang sebagai tabung halus meruncing di kanvas & batas isi yang sama dengan aslinya
    // (sendi tetap pas): kain bergradasi, garis tepi tipis, ujung kulit (lengan pendek / pergelangan), manset, loreng.
    static int[] SkinC = { 214, 150, 112 };
    static void Limb(string src, string dst, int[] cloth, double skinFrom, int camo, bool plaid, bool pad)
    {
        var o = new Bitmap(src); int w = o.Width, h = o.Height; var op = K.Get(o); o.Dispose();
        int x0 = w, x1 = 0, y0 = h, y1 = 0;
        for (int i = 0; i < op.Length; i++) if (Ar(op[i]) > 60) { int x = i % w, y = i / w; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
        var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        float cy = (y0 + y1) * 0.5f, r0 = (y1 - y0) * 0.43f, r1 = (y1 - y0) * 0.36f;
        float ax = x0 + r0, bx = x1 - r1;
        Func<float, GraphicsPath> Tube = grow =>
        {
            var p = new GraphicsPath();
            p.AddArc(ax - r0 - grow, cy - r0 - grow, (r0 + grow) * 2, (r0 + grow) * 2, 90, 180);
            p.AddLine(ax, cy - r0 - grow, bx, cy - r1 - grow);
            p.AddArc(bx - r1 - grow, cy - r1 - grow, (r1 + grow) * 2, (r1 + grow) * 2, 270, 180);
            p.AddLine(bx, cy + r1 + grow, ax, cy + r0 + grow);
            p.CloseFigure(); return p;
        };
        Func<int[], double, Color> Sh = (c, k) => K.C(c[0] * k > 255 ? 255 : (int)(c[0] * k), c[1] * k > 255 ? 255 : (int)(c[1] * k), c[2] * k > 255 ? 255 : (int)(c[2] * k));
        using (var g = K.G(b))
        using (var outer = Tube(0f))
        using (var inner = Tube(-2.2f))
        {
            K.Fill(g, outer, Sh(cloth, 0.32));                                          // garis tepi
            g.SetClip(inner);
            using (var br = new LinearGradientBrush(new PointF(0, cy - r0), new PointF(0, cy + r0 + 1), Sh(cloth, 1.18), Sh(cloth, 0.62))) g.FillRectangle(br, 0, 0, w, h);
            var rnd = new Random(camo * 7 + w);
            if (camo > 0)
            {   // loreng: bercak berlapis (hijau hutan / gurun)
                int[][] pal = camo == 1 ? new[] { new[] { 52, 62, 38 }, new[] { 122, 116, 82 }, new[] { 34, 38, 28 } } : new[] { new[] { 128, 106, 70 }, new[] { 200, 182, 142 }, new[] { 96, 78, 54 } };
                for (int i = 0; i < 26; i++)
                {
                    var c = pal[i % 3]; float x = (float)(x0 + rnd.NextDouble() * (x1 - x0)), y = (float)(y0 + rnd.NextDouble() * (y1 - y0));
                    using (var bl = K.Blob(0.6f, x - 9, y - 3, x - 2, y - 7, x + 8, y - 4, x + 10, y + 3, x + 1, y + 6, x - 7, y + 4)) K.Fill(g, bl, K.C(200, c[0], c[1], c[2]));
                }
                using (var br = new LinearGradientBrush(new PointF(0, cy - r0), new PointF(0, cy + r0 + 1), K.C(60, 255, 255, 255), K.C(90, 0, 0, 0))) g.FillRectangle(br, 0, 0, w, h);
            }
            if (plaid)
                for (int x = x0; x < x1; x += 9) { K.Rect(g, K.C(70, 0, 0, 0), x, 0, 4, h); }
            if (plaid)
                for (int y = y0; y < y1; y += 9) { K.Rect(g, K.C(60, 0, 0, 0), 0, y, w, 4); }
            // lipatan kain
            for (int i = 0; i < 3; i++) { float x = x0 + (x1 - x0) * (0.25f + 0.22f * i); K.Line(g, K.C(24, 0, 0, 0), 1.4f, x, cy - r0 * 0.55f, x + 4, cy + r0 * 0.45f); }
            if (pad) { using (var pp = K.Blob(0.7f, x0 + 4, cy - r0 * 0.8f, x0 + 22, cy - r0 * 0.85f, x0 + 24, cy + r0 * 0.7f, x0 + 4, cy + r0 * 0.75f)) K.Fill(g, pp, K.C(34, 36, 34)); } // pelindung siku
            if (skinFrom < 1.0)
            {   // kulit (lengan pendek / pergelangan) + manset kain
                float sx = (float)(x0 + (x1 - x0) * skinFrom);
                using (var br = new LinearGradientBrush(new PointF(0, cy - r0), new PointF(0, cy + r0 + 1), Sh(SkinC, 1.12), Sh(SkinC, 0.7))) g.FillRectangle(br, sx, 0, w - sx, h);
                K.Rect(g, Sh(cloth, 0.55), sx - 4, 0, 5, h);
            }
            // kilau tipis di sisi atas
            K.Line(g, K.C(70, 255, 255, 255), 2f, ax, cy - r0 * 0.62f, bx, cy - r1 * 0.62f);
            g.ResetClip();
        }
        b.Save(dst, System.Drawing.Imaging.ImageFormat.Png); b.Dispose();
        Console.WriteLine(System.IO.Path.GetFileName(dst) + " (lengan)");
    }

    // lengan rapi untuk polisi, warga sipil & prajurit pos (army_0..3 = lengan untuk badan surv_0..3)
    public static void Arms(string rig)
    {
        Func<string, string> P = n => System.IO.Path.Combine(rig, n + ".png");
        int[] brown = { 62, 98, 172 }; // biru seragam polisi
        Limb(P("hero_upper"), P("police_upper"), brown, 1.0, 0, false, false);
        Limb(P("hero_fore"), P("police_fore"), brown, 0.8, 0, false, false);
        int[][] shirt = { new[] { 178, 40, 36 }, new[] { 196, 152, 48 }, new[] { 118, 120, 124 }, new[] { 222, 222, 226 }, new[] { 64, 116, 72 }, new[] { 44, 62, 112 }, new[] { 186, 78, 118 }, new[] { 222, 112, 30 } };
        bool[] longS = { false, false, true, true, true, true, false, false };
        for (int n = 0; n < shirt.Length; n++)
        {
            Limb(P("hero_upper"), P("civ_" + n + "_upper"), shirt[n], longS[n] ? 1.0 : 0.5, 0, n == 4, false);
            Limb(P("hero_fore"), P("civ_" + n + "_fore"), shirt[n], longS[n] ? 0.82 : 0.0, 0, n == 4, false);
        }
        for (int n = 0; n < 4; n++)
        {
            int[] baseC = n % 2 == 0 ? new[] { 86, 96, 60 } : new[] { 168, 148, 108 };
            Limb(P("surv_" + n + "_upper"), P("army_" + n + "_upper"), baseC, 1.0, n % 2 == 0 ? 1 : 2, false, false);
            Limb(P("surv_" + n + "_fore"), P("army_" + n + "_fore"), baseC, 1.0, n % 2 == 0 ? 1 : 2, false, true);
        }
    }

    static void Edit(string file, Action<Bitmap> f)
    {
        var src = new Bitmap(file); var b = new Bitmap(src.Width, src.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height);
        src.Dispose(); f(b); b.Save(file, System.Drawing.Imaging.ImageFormat.Png); b.Dispose();
        Console.WriteLine(System.IO.Path.GetFileName(file) + " +gear");
    }

    // rompi: kain badan antara kerah & sabuk jadi hitam doff (lipatan dipertahankan), tepi tetap gelap, tulisan POLISI putih
    static void Vest(string file, bool front)
    {
        Edit(file, b =>
        {
            int w = b.Width, h = b.Height; var p = K.Get(b);
            int top = 98, bot = 212;
            for (int i = 0; i < p.Length; i++)
            {
                int c = p[i], y = i / w; if (Ar(c) < 100 || y < top || y > bot) continue;
                double l = Math.Max(0.6, Math.Min(1.5, Lum(c) / 110.0));
                p[i] = Pk(Ar(c), (int)(30 * l), (int)(31 * l), (int)(35 * l));
            }
            K.Set(b, p);
            using (var g = K.G(b))
            {
                // jalur reflektif kuning di bawah tulisan
                var reg = new Region(); var path = new GraphicsPath(); bool any = false;
                for (int y = top; y <= bot; y++) for (int x = 0; x < w; x++) if (Ar(p[x + y * w]) >= 100) { path.AddRectangle(new Rectangle(x, y, 1, 1)); any = true; }
                if (any) g.SetClip(path);
                K.Rect(g, K.C(210, 196, 60), 0, front ? 178 : 182, w, 7);
                K.Text(g, "POLISI", "Arial Black", front ? 15 : 19, FontStyle.Bold, K.C(240, 240, 236), front ? 150 : 142, front ? 132 : 128, 1, true);
                if (front)
                {   // lencana emas di dada kiri + kantong
                    K.Ell(g, K.C(120, 90, 20), 174, 112, 7, 8); K.Ell(g, K.C(230, 190, 70), 174, 112, 5, 6);
                    K.Rect(g, K.C(20, 20, 24), 112, 186, 26, 22); K.Rect(g, K.C(20, 20, 24), 150, 186, 26, 22);
                }
                g.ResetClip(); path.Dispose(); reg.Dispose();
            }
        });
    }

    // topi pet polisi di atas rambut: mahkota cokelat tua menonjol ke depan, pita hitam, lidah hitam mengilap, lambang emas
    static void Cap(string file, bool back)
    {
        Edit(file, b =>
        {
            using (var g = K.G(b))
            {
                float dx = back ? 22f : 0f, dy = back ? 2f : 0f;
                Color crown = K.C(34, 46, 88), crownL = K.C(62, 80, 136), band = K.C(18, 18, 22), visor = K.C(16, 16, 18);
                // mahkota (bagian depan lebih tinggi)
                K.FillP(g, K.C(14, 18, 34), 117 + dx, 58 + dy, 115 + dx, 42 + dy, 124 + dx, 27 + dy, 148 + dx, 17 + dy, 180 + dx, 15 + dy, 196 + dx, 24 + dy, 193 + dx, 58 + dy);
                K.FillP(g, crown, 120 + dx, 56 + dy, 118 + dx, 42 + dy, 126 + dx, 29 + dy, 149 + dx, 20 + dy, 179 + dx, 18 + dy, 192 + dx, 26 + dy, 189 + dx, 56 + dy);
                K.FillP(g, crownL, 140 + dx, 26 + dy, 152 + dx, 21 + dy, 178 + dx, 20 + dy, 186 + dx, 26 + dy, 160 + dx, 29 + dy);
                // pita & tali dagu
                K.FillP(g, band, 119 + dx, 47 + dy, 190 + dx, 47 + dy, 190 + dx, 58 + dy, 120 + dx, 58 + dy);
                K.Rect(g, K.C(190, 160, 70), 120 + dx, 56 + dy, 70, 2);
                // lidah topi
                if (!back) { K.FillP(g, visor, 170, 56, 206, 59, 208, 64, 196, 67, 168, 63); K.FillP(g, K.C(70, 70, 76), 176, 57, 200, 59, 196, 61, 176, 60); }
                else K.FillP(g, visor, 196 + dx * 0.4f, 57, 222, 60, 214, 65, 196 + dx * 0.4f, 63);
                // lambang emas di depan
                if (!back) { K.Ell(g, K.C(110, 84, 20), 180, 37, 7, 8); K.Ell(g, K.C(236, 198, 72), 180, 37, 5, 6); K.Rect(g, K.C(236, 198, 72), 170, 36, 20, 2); }
            }
        });
    }

    // warga sipil di pos militer (CampCrowd.cs): kaus/kemeja & celana berbeda-beda, sebagian rambut dicat ulang (beruban, cokelat)
    public static void Civilians(string rig)
    {
        Func<string, string> P = n => System.IO.Path.Combine(rig, n + ".png");
        int[][] shirt = { new[] { 178, 40, 36 }, new[] { 196, 152, 48 }, new[] { 118, 120, 124 }, new[] { 222, 222, 226 }, new[] { 64, 116, 72 }, new[] { 44, 62, 112 }, new[] { 186, 78, 118 }, new[] { 222, 112, 30 } };
        int[][] pants = { new[] { 52, 70, 112 }, new[] { 46, 46, 50 }, new[] { 28, 28, 32 }, new[] { 150, 130, 92 }, new[] { 58, 76, 118 }, new[] { 100, 72, 48 }, new[] { 30, 30, 36 }, new[] { 84, 86, 90 } };
        int[][] hair = { null, new[] { 92, 62, 38 }, null, new[] { 150, 150, 154 }, null, new[] { 70, 46, 30 }, new[] { 60, 34, 22 }, new[] { 170, 170, 172 } };
        for (int n = 0; n < shirt.Length; n++)
        {
            CivShirt = shirt[n]; CivPants = pants[n]; Plaid = n == 4; string c = "civ_" + n + "_";
            Recolor(P("hero_torso"), P(c + "torso"), "civshirt", 0, true);
            Recolor(P("hero_torsob"), P(c + "torsob"), "civshirt", 0, false);
            Recolor(P("hero_upper"), P(c + "upper"), "civshirt", 0, false);
            Recolor(P("hero_fore"), P(c + "fore"), "civshirt", 0, false);
            Recolor(P("hero_legs"), P(c + "legs"), "civpants", 0, false);
            foreach (var hd in new[] { "head", "headb" })
            {
                Recolor(P("hero_" + hd), P(c + hd), "civcollar", 108, false);
                if (hair[n] != null) { CivHair = hair[n]; Recolor(P(c + hd), P(c + hd), "civhair", 108, false); }
            }
        }
        Plaid = false;
    }

    public static void All(string rig)
    {
        Func<string, string> P = n => System.IO.Path.Combine(rig, n + ".png");
        Recolor(P("hero_torso"), P("exec_torso"), "shirt", 0, true);
        Recolor(P("hero_torsob"), P("exec_torsob"), "shirt", 0, false);
        Recolor(P("hero_head"), P("exec_head"), "collar", 108, false);
        Recolor(P("hero_headb"), P("exec_headb"), "collar", 108, false);
        Recolor(P("hero_upper"), P("exec_upper"), "shirt", 0, false);
        Recolor(P("hero_fore"), P("exec_fore"), "shirt", 0, false);
        Recolor(P("hero_legs"), P("exec_legs"), "pants", 0, false);
        Recolor(P("hand_trigger"), P("hand_exec_trigger"), "glove", 0, false);
        Recolor(P("hand_support"), P("hand_exec_support"), "glove", 0, false);
    }
}

public static class CutProps
{
    static Color Steel(int v) { return K.C(v, v + 4, v + 9); }

    // ------------------------------------------------------------ lantai lab (tampak atas, 16 x 16 unit)
    static void Floor()
    {
        const int S = 1024; var b = K.New(S, S); var g = K.G(b); var r = new Random(31);
        K.Rect(g, K.C(64, 70, 76), 0, 0, S, S);
        for (int ty = 0; ty < 8; ty++) for (int tx = 0; tx < 8; tx++)
            {
                int v = r.Next(-7, 8);
                K.VGrad(g, tx * 128 + 2, ty * 128 + 2, 124, 124, K.C(84 + v, 92 + v, 98 + v), K.C(74 + v, 81 + v, 88 + v));
            }
        for (int i = 0; i <= 8; i++) { K.Rect(g, K.C(34, 38, 42), i * 128 - 2, 0, 4, S); K.Rect(g, K.C(34, 38, 42), 0, i * 128 - 2, S, 4); }
        // pantulan lampu langit-langit (garis panjang samar)
        for (int i = 0; i < 3; i++) { float x = 170 + i * 340; K.Glow(g, x, 520, 60, 520, K.C(210, 230, 255), 22); }
        // garis bahaya kuning-hitam di depan dinding & lingkar di sekitar tabung
        for (int x = 0; x < S; x += 40) { K.FillP(g, K.C(210, 170, 30), x, 70, x + 20, 70, x + 10, 88, x - 10, 88); K.FillP(g, K.C(24, 24, 24), x + 20, 70, x + 40, 70, x + 30, 88, x + 10, 88); }
        using (var pen = new Pen(K.C(200, 160, 28), 10)) { pen.DashPattern = new float[] { 2.2f, 1.4f }; g.DrawEllipse(pen, 512 - 150, 300 - 70, 300, 140); }
        // saluran pembuangan
        K.Rect(g, K.C(30, 34, 38), 700, 640, 96, 64);
        for (int i = 0; i < 6; i++) K.Rect(g, K.C(14, 16, 18), 708 + i * 15, 648, 8, 48);
        // goresan & noda
        for (int i = 0; i < 90; i++) { float x = K.Rf(r, 0, S), y = K.Rf(r, 0, S), l = K.Rf(r, 10, 60), a = K.Rf(r, 0, 6.28f); K.Line(g, K.C(r.Next(20, 50), 20, 22, 24), K.Rf(r, 1, 2.5f), x, y, x + (float)Math.Cos(a) * l, y + (float)Math.Sin(a) * l); }
        for (int i = 0; i < 14; i++) K.Glow(g, K.Rf(r, 0, S), K.Rf(r, 0, S), K.Rf(r, 30, 90), K.Rf(r, 20, 60), K.C(30, 36, 34), 60);
        g.Dispose(); K.Grain(b, 7, 3); K.Png(b, "lab_floor"); b.Dispose();
    }

    // ------------------------------------------------------------ dinding belakang lab (16 x 6 unit) + lapisan cahaya
    static void Wall()
    {
        const int W = 2048, H = 768; var b = K.New(W, H); var g = K.G(b); var r = new Random(41);
        var gl = K.New(W, H); var q = K.G(gl);
        K.VGrad(g, 0, 0, W, 96, K.C(18, 21, 25), K.C(30, 34, 39));
        K.VGrad(g, 0, 96, W, 610, K.C(156, 166, 174), K.C(112, 120, 128));
        for (int x = 0; x < W; x += 256) { K.Rect(g, K.C(70, 76, 82), x, 96, 3, 610); K.Rect(g, K.C(190, 198, 205), x + 3, 96, 1, 610); }
        K.Rect(g, K.C(90, 98, 106), 0, 470, W, 6);
        // lampu neon langit-langit
        for (int i = 0; i < 4; i++)
        {
            float x = 120 + i * 500; K.Rect(g, K.C(200, 210, 220), x, 40, 360, 22); K.Rect(q, K.C(235, 245, 255), x, 40, 360, 22);
            K.Glow(q, x + 180, 52, 260, 70, K.C(200, 225, 255), 90);
        }
        // jendela pengamatan: para petinggi menonton dari balik kaca gelap
        K.Rect(g, K.C(38, 42, 48), 280, 150, 1000, 290);
        K.VGrad(g, 296, 166, 968, 258, K.C(16, 24, 32), K.C(8, 12, 18));
        var figs = new float[] { 520, 640, 1010 };
        foreach (float fx in figs)
        {
            K.Ell(g, K.C(6, 8, 10), fx, 300, 34, 40);
            using (var pth = K.Blob(0.5f, fx - 90, 424, fx - 80, 360, fx - 40, 344, fx + 40, 344, fx + 80, 360, fx + 90, 424)) K.Fill(g, pth, K.C(6, 8, 10));
            K.Line(g, K.C(60, 70, 80), 2, fx - 22, 270, fx + 6, 262);                  // kilau tipis di rambut
            K.Rect(g, K.C(120, 30, 30), fx + 10, 356, 6, 40);                            // dasi merah petinggi
        }
        for (int i = 0; i < 5; i++) { float x = 330 + i * 200; using (var pth = K.Poly(x, 166, x + 60, 166, x - 60, 424, x - 120, 424)) K.Fill(g, pth, K.C(18, 200, 220, 255)); }
        K.Rect(q, K.C(40, 160, 200, 220), 296, 166, 968, 3);
        // tulisan & tanda bahaya biologis
        K.Text(g, "实验室 B-4", "Microsoft YaHei", 40, FontStyle.Bold, K.C(150, 20, 18), 780, 452, 4, true);
        K.Text(g, "AKSES TERBATAS  -  SUBJEK UJI 07", "Consolas", 22, FontStyle.Bold, K.C(60, 64, 70), 780, 506, 3, true);
        K.FillP(g, K.C(30, 26, 10), 1400, 330, 1470, 210, 1540, 330); K.FillP(g, K.C(232, 186, 30), 1408, 324, 1470, 222, 1532, 324);
        foreach (var a in new[] { -90.0, 30.0, 150.0 }) { float cx = 1470 + (float)Math.Cos(a * Math.PI / 180) * 18, cy = 290 + (float)Math.Sin(a * Math.PI / 180) * 18; K.Ell(g, K.C(20, 18, 10), cx, cy, 15, 15); K.Ell(g, K.C(232, 186, 30), cx, cy, 8, 8); }
        K.Ell(g, K.C(20, 18, 10), 1470, 290, 7, 7);
        // pintu baja geser + papan kunci
        K.Rect(g, K.C(60, 66, 74), 1600, 210, 300, 496); K.Rect(g, K.C(84, 92, 100), 1612, 222, 136, 484); K.Rect(g, K.C(84, 92, 100), 1752, 222, 136, 484);
        K.Rect(g, K.C(20, 26, 32), 1640, 280, 80, 120); K.Rect(g, K.C(20, 26, 32), 1780, 280, 80, 120);
        for (int x = 1612; x < 1888; x += 34) K.FillP(g, K.C(200, 160, 28), x, 650, x + 17, 650, x + 34, 700, x + 17, 700);
        K.Rect(g, K.C(26, 28, 32), 1930, 380, 50, 80); K.Rect(g, K.C(255, 40, 30), 1944, 394, 22, 10); K.Ell(q, K.C(255, 40, 30), 1955, 399, 16, 10); K.Glow(q, 1955, 399, 60, 50, K.C(255, 30, 20), 110);
        // pipa
        foreach (int y in new[] { 590, 628 })
        {
            K.VGrad(g, 0, y, W, 26, K.C(140, 150, 158), K.C(60, 66, 72));
            for (int x = 60; x < W; x += 300) K.Rect(g, K.C(44, 48, 54), x, y - 4, 14, 34);
        }
        K.HGrad(g, 1310, 96, 30, 610, K.C(80, 88, 96), K.C(150, 160, 168));
        K.Rect(g, K.C(26, 30, 34), 0, 706, W, 62);
        // lampu alarm (rumah lampu; cahayanya dari Light2D)
        foreach (int x in new[] { 200, 1150, 1560 }) { K.Rect(g, K.C(40, 40, 44), x - 26, 100, 52, 20); K.Ell(g, K.C(170, 26, 20), x, 132, 22, 16); K.Ell(q, K.C(255, 70, 50), x, 132, 20, 14); }
        g.Dispose(); q.Dispose(); K.Grain(b, 6, 5); K.Vignette(b, 0.25f);
        K.Png(b, "lab_wall"); K.Png(gl, "lab_wall_glow"); b.Dispose(); gl.Dispose();
    }

    // ------------------------------------------------------------ tabung kaca subjek (1,5 x 3,5 unit)
    const int TW = 384, TH = 900, G0 = 150, G1 = 760, GX0 = 50, GX1 = 334;
    static void Caps(Graphics g, bool front)
    {
        if (!front)
        {
            K.VGrad(g, 20, 0, TW - 40, 150, Steel(54), Steel(30));
            K.Rect(g, Steel(80), 120, 0, 30, 60); K.Rect(g, Steel(80), 230, 0, 30, 60);
            K.VGrad(g, 12, G1, TW - 24, TH - G1, Steel(62), Steel(26));
            K.Ell(g, Steel(40), TW / 2, G1, TW / 2 - 12, 26);
        }
        // bibir depan tutup atas & bawah (menutupi isi tabung)
        using (var p = new GraphicsPath()) { p.AddRectangle(new RectangleF(20, 118, TW - 40, 32)); K.Shade(g, p, Steel(96), Steel(40), 0f); }
        using (var p = new GraphicsPath()) { p.AddRectangle(new RectangleF(12, G1 - 6, TW - 24, 40)); K.Shade(g, p, Steel(110), Steel(46), 0f); }
        K.Rect(g, K.C(255, 255, 255, 50), 20, 120, TW - 40, 3); K.Rect(g, K.C(255, 255, 255, 60), 12, G1 - 4, TW - 24, 3);
        K.Rect(g, K.C(60, 200, 150), TW / 2 - 40, G1 + 14, 80, 8);                         // lampu status
    }
    static void Tubes()
    {
        var r = new Random(51);
        // belakang: cairan hijau-toska menyala, gelembung
        var b = K.New(TW, TH); var g = K.G(b);
        Caps(g, false);
        K.HGrad(g, GX0, G0, (GX1 - GX0) / 2f, G1 - G0, K.C(10, 46, 44), K.C(30, 120, 108));
        K.HGrad(g, (GX0 + GX1) / 2f, G0, (GX1 - GX0) / 2f, G1 - G0, K.C(30, 120, 108), K.C(8, 40, 40));
        K.Glow(g, TW / 2, 470, 150, 300, K.C(140, 255, 220), 70);
        for (int i = 0; i < 70; i++) { float x = K.Rf(r, GX0 + 20, GX1 - 20), y = K.Rf(r, G0 + 10, G1 - 10), s = K.Rf(r, 2, 7); K.Ell(g, K.C(r.Next(60, 140), 200, 255, 240), x, y, s, s); }
        Caps(g, true); g.Dispose(); K.Png(b, "tube_back"); b.Dispose();
        // belakang setelah pecah: kering, basah menetes
        b = K.New(TW, TH); g = K.G(b);
        Caps(g, false);
        K.HGrad(g, GX0, G0, (GX1 - GX0) / 2f, G1 - G0, K.C(8, 14, 16), K.C(24, 40, 40));
        K.HGrad(g, (GX0 + GX1) / 2f, G0, (GX1 - GX0) / 2f, G1 - G0, K.C(24, 40, 40), K.C(6, 12, 14));
        for (int i = 0; i < 26; i++) { float x = K.Rf(r, GX0 + 10, GX1 - 10), y = K.Rf(r, G0, G1 - 200); K.Line(g, K.C(r.Next(60, 120), 60, 160, 120), K.Rf(r, 2, 5), x, y, x + K.Rf(r, -4, 4), y + K.Rf(r, 60, 260)); }
        K.Rect(g, K.C(140, 40, 120, 90), GX0, G1 - 30, GX1 - GX0, 30);
        Caps(g, true); g.Dispose(); K.Png(b, "tube_back_dry"); b.Dispose();
        // kaca depan utuh: kilau tegak, tepi cerah, cairan tembus pandang
        b = K.New(TW, TH); g = K.G(b);
        K.Rect(g, K.C(70, 40, 160, 140), GX0, G0, GX1 - GX0, G1 - G0);
        K.HGrad(g, GX0, G0, 40, G1 - G0, K.C(110, 200, 255, 240), K.C(0, 200, 255, 240));
        K.HGrad(g, GX1 - 40, G0, 40, G1 - G0, K.C(0, 200, 255, 240), K.C(110, 200, 255, 240));
        K.Rect(g, K.C(120, 255, 255, 255), GX0 + 56, G0 + 10, 14, G1 - G0 - 20); K.Rect(g, K.C(60, 255, 255, 255), GX0 + 80, G0 + 10, 5, G1 - G0 - 20);
        K.Rect(g, K.C(50, 255, 255, 255), GX1 - 70, G0 + 10, 8, G1 - G0 - 20);
        for (int i = 0; i < 3; i++) K.Rect(g, Steel(70), GX0 - 6, 300 + i * 160, GX1 - GX0 + 12, 8);     // cincin penguat
        Caps(g, true); g.Dispose(); K.Png(b, "tube_front"); b.Dispose();
        // kaca depan pecah: tinggal pecahan bergerigi di atas & bawah
        b = K.New(TW, TH); g = K.G(b);
        var bot = new List<float> { GX0, G1 }; var top = new List<float> { GX0, G0 };
        for (float x = GX0; x <= GX1; x += 18) { bot.Add(x); bot.Add(G1 - K.Rf(r, 10, 150)); top.Add(x); top.Add(G0 + K.Rf(r, 6, 90)); }
        bot.Add(GX1); bot.Add(G1); top.Add(GX1); top.Add(G0);
        foreach (var pts in new[] { bot, top })
            using (var pth = K.Poly(pts.ToArray())) { K.Fill(g, pth, K.C(90, 60, 170, 170)); using (var pen = new Pen(K.C(200, 220, 255, 255), 2)) g.DrawPath(pen, pth); }
        for (int i = 0; i < 3; i++) K.Rect(g, Steel(70), GX0 - 6, 300 + i * 160, 26, 8);
        Caps(g, true); g.Dispose(); K.Png(b, "tube_broken"); b.Dispose();
    }

    // ------------------------------------------------------------ meja konsol dengan 3 monitor (3,4 x 1,7 unit) + lapisan layar
    static void Console_()
    {
        const int W = 900, H = 440; var b = K.New(W, H); var g = K.G(b); var gl = K.New(W, H); var q = K.G(gl); var r = new Random(61);
        using (var p = K.Poly(30, 250, 870, 250, 840, 440, 60, 440)) K.Shade(g, p, Steel(52), Steel(22), 90f);
        K.VGrad(g, 20, 228, 860, 26, Steel(96), Steel(58));
        for (int i = 0; i < 10; i++) { K.Rect(g, Steel(30), 120 + i * 66, 300, 40, 10); K.Ell(q, i % 3 == 0 ? K.C(255, 60, 40) : K.C(60, 220, 120), 700 + (i % 5) * 26, 320 + (i / 5) * 24, 5, 5); }
        K.Rect(g, Steel(26), 300, 236, 300, 12);                                               // papan ketik
        int[] mx = { 70, 340, 600 }; int[] mw = { 250, 240, 250 };
        for (int m = 0; m < 3; m++)
        {
            int x = mx[m], w = mw[m];
            K.Rect(g, Steel(34), x + w / 2 - 12, 190, 24, 44); K.Rect(g, K.C(14, 16, 20), x, 36, w, 160);
            var sc = new RectangleF(x + 10, 46, w - 20, 140);
            K.Rect(g, K.C(4, 10, 8), sc.X, sc.Y, sc.Width, sc.Height);
            if (m == 0)
            {   // EKG kacau
                for (int i = 0; i < 6; i++) K.Rect(q, K.C(30, 40, 255, 120), sc.X, sc.Y + i * 24, sc.Width, 1);
                var pts = new List<float>(); for (float t = 0; t <= sc.Width; t += 4) { float y = sc.Y + 70 + (float)Math.Sin(t * 0.21) * 10 + ((int)t % 46 < 8 ? -50 : 0) + K.Rf(r, -6, 6); pts.Add(sc.X + t); pts.Add(y); }
                K.Lines(q, K.C(80, 255, 120), 3, pts.ToArray()); K.Text(q, "HR 212", "Consolas", 20, FontStyle.Bold, K.C(80, 255, 120), sc.X + 40, sc.Y + 4, 2, true);
            }
            else if (m == 1)
            {   // data sel / DNA
                for (int i = 0; i < 9; i++) K.Rect(q, K.C(60, 190, 255), sc.X + 12, sc.Y + 10 + i * 14, K.Rf(r, 40, sc.Width - 30), 6);
                for (int i = 0; i < 14; i++) { float y = sc.Y + 10 + i * 9; K.Line(q, K.C(150, 120, 255, 200), 2, sc.Right - 60 + (float)Math.Sin(i * 0.8) * 22, y, sc.Right - 60 - (float)Math.Sin(i * 0.8) * 22, y); }
            }
            else
            {   // peringatan merah
                K.Rect(q, K.C(150, 200, 20, 16), sc.X, sc.Y, sc.Width, sc.Height);
                K.Text(q, "WARNING", "Bahnschrift", 34, FontStyle.Bold, K.C(255, 70, 50), sc.X + sc.Width / 2, sc.Y + 26, 6, true);
                K.Text(q, "SUBJEK 07: MUTASI", "Consolas", 16, FontStyle.Bold, K.C(255, 190, 170), sc.X + sc.Width / 2, sc.Y + 84, 1, true);
            }
            K.Glow(q, sc.X + sc.Width / 2, sc.Y + sc.Height / 2, sc.Width * 0.6f, sc.Height * 0.7f, m == 2 ? K.C(255, 40, 30) : m == 0 ? K.C(60, 255, 120) : K.C(60, 160, 255), 40);
        }
        g.Dispose(); q.Dispose(); K.Grain(b, 5, 9); K.Png(b, "console"); K.Png(gl, "console_glow"); b.Dispose(); gl.Dispose();
    }

    // ------------------------------------------------------------ pisau lipat: gagang (pivot di genggaman) & bilah (pivot di engsel)
    static void Knife()
    {
        var h = K.New(150, 40); var g = K.G(h); var r = new Random(71);
        using (var p = K.RBox(6, 8, 138, 24, 10)) { K.Shade(g, p, K.C(52, 54, 60), K.C(14, 14, 16), 90f); }
        for (int i = 0; i < 60; i++) K.Ell(g, K.C(r.Next(20, 50), 255, 255, 255), K.Rf(r, 16, 136), K.Rf(r, 12, 28), 1.2f, 1.2f);
        K.Ell(g, Steel(170), 132, 20, 6, 6); K.Ell(g, Steel(170), 22, 20, 5, 5); K.Rect(g, K.C(255, 255, 255, 60), 14, 10, 120, 2);
        g.Dispose(); K.Png(h, "knife_handle"); h.Dispose();
        var bl = K.New(200, 36); g = K.G(bl);
        using (var p = K.Poly(4, 8, 150, 6, 196, 18, 150, 30, 4, 28)) K.Shade(g, p, K.C(236, 240, 246), K.C(118, 124, 134), 90f);
        using (var p = K.Poly(4, 20, 150, 22, 196, 18, 150, 30, 4, 28)) K.Fill(g, p, K.C(80, 255, 255, 255));   // mata pisau mengilap
        K.Line(g, K.C(255, 255, 255), 2, 20, 9, 150, 7); K.Ell(g, Steel(60), 10, 18, 5, 5);
        g.Dispose(); K.Png(bl, "knife_blade"); bl.Dispose();
    }

    // ------------------------------------------------------------ teks pembuka & judul
    static void Titles()
    {
        var p = K.New(1700, 170); var g = K.G(p);
        K.Glow(g, 850, 85, 760, 70, K.C(255, 255, 255), 25);
        K.Text(g, "SHENZHEN, CHINA", "Bahnschrift", 104, FontStyle.Regular, K.C(236, 232, 226), 850, 24, 20, true);
        g.Dispose(); K.Png(p, "t_place"); p.Dispose();
        var d = K.New(1100, 90); g = K.G(d);
        K.Text(g, "27 OKTOBER 2012", "Consolas", 50, FontStyle.Regular, K.C(220, 50, 40), 550, 18, 14, true);
        g.Dispose(); K.Png(d, "t_date"); d.Dispose();
        var l = K.New(1500, 130); g = K.G(l);
        K.Text(g, "LABORATORIUM RAHASIA RS HUAXIN", "Bahnschrift", 46, FontStyle.Regular, K.C(230, 226, 220), 750, 6, 8, true);
        K.Text(g, "UJI COBA VIRUS PADA WARGA SIPIL", "Consolas", 30, FontStyle.Regular, K.C(220, 60, 46), 750, 76, 6, true);
        g.Dispose(); K.Png(l, "t_lab"); l.Dispose();

        // DEADZONE merah berlumur darah
        var t = K.New(2300, 640); g = K.G(t); var r = new Random(121);
        K.Glow(g, 1150, 300, 1100, 220, K.C(160, 0, 0), 70);
        using (var path = K.TextPath("DEADZONE", "Impact", 300, FontStyle.Regular, 1150, 120, true))
        {
            var bb = path.GetBounds();
            for (int i = 0; i < 46; i++)
            {
                float x = K.Rf(r, bb.Left + 20, bb.Right - 20), y0 = bb.Bottom - 16, len = (float)Math.Pow(r.NextDouble(), 2.2) * 230 + 20, w = K.Rf(r, 6, 18);
                if (!path.IsVisible(x, y0 - 4)) continue;
                K.Line(g, K.C(120, 0, 0), w, x, y0, x, y0 + len); K.Ell(g, K.C(140, 0, 0), x, y0 + len, w * 0.75f, w * 0.95f); K.Line(g, K.C(255, 90, 80, 120), w * 0.25f, x - w * 0.2f, y0, x - w * 0.2f, y0 + len * 0.8f);
            }
            K.Shade(g, path, K.C(255, 40, 30), K.C(110, 0, 0), 90f);
            K.Inside(g, path, q =>
            {
                for (int i = 0; i < 160; i++) K.Ell(q, K.C(r.Next(60, 160), 40, 0, 0), K.Rf(r, bb.Left, bb.Right), K.Rf(r, bb.Top, bb.Bottom), K.Rf(r, 2, 16), K.Rf(r, 2, 10));
                K.HGrad(q, bb.Left, bb.Top, bb.Width, 30, K.C(120, 255, 200, 180), K.C(40, 255, 160, 140));
            });
            K.Rim(g, path, K.C(255, 140, 120), 0, 4);
            using (var pen = new Pen(K.C(40, 0, 0), 4)) g.DrawPath(pen, path);
            for (int i = 0; i < 70; i++) { float x = K.Rf(r, bb.Left - 80, bb.Right + 80), y = K.Rf(r, bb.Top - 80, bb.Bottom + 120); if (path.IsVisible(x, y)) continue; K.Ell(g, K.C(r.Next(120, 230), 150, 0, 0), x, y, K.Rf(r, 2, 9), K.Rf(r, 2, 9)); }
        }
        g.Dispose(); K.Png(t, "t_deadzone"); t.Dispose();
        var c = K.New(1200, 200); g = K.G(c);
        K.Rect(g, K.C(170, 150, 20, 20), 300, 96, 600, 3);
        K.Text(g, "CHAPTER 1", "Bahnschrift", 76, FontStyle.Regular, K.C(236, 228, 220), 600, 6, 18, true);
        K.Text(g, "KOTA HANCUR", "Bahnschrift", 40, FontStyle.Regular, K.C(200, 60, 50), 600, 120, 16, true);
        g.Dispose(); K.Png(c, "t_chapter"); c.Dispose();
    }

    public static void All() { Titles(); Floor(); Wall(); Tubes(); Console_(); Knife(); }
}
