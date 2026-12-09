// Alat bantu import_v3.ps1: memotong tiap figur dari lembar pose (komponen terhubung pada alpha),
// membuang bayangan lantai abu-abu semi-transparan, lalu menskalakan ke tinggi target.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

public static class Figures
{
    public class Fig { public Rectangle box; public int area; public Bitmap bmp; }

    static int[] Pixels(Bitmap b)
    {
        var r = new Rectangle(0, 0, b.Width, b.Height);
        var d = b.LockBits(r, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
        b.UnlockBits(d);
        return px;
    }

    public static Bitmap FromPixels(int[] px, int w, int h)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length);
        b.UnlockBits(d);
        return b;
    }

    // bayangan: abu-abu (saturasi rendah), semi transparan atau terang kebiruan pucat
    static bool IsShadow(int c)
    {
        int a = (c >> 24) & 255, r = (c >> 16) & 255, g = (c >> 8) & 255, bl = c & 255;
        int mx = Math.Max(r, Math.Max(g, bl)), mn = Math.Min(r, Math.Min(g, bl));
        return a < 235 && (mx - mn) < 26;
    }

    public static List<Fig> Extract(string path, int minArea, int dilate, bool dropShadow)
    {
        var src = new Bitmap(path);
        int w = src.Width, h = src.Height;
        var px = Pixels(src);
        src.Dispose();
        if (dropShadow)
            for (int i = 0; i < px.Length; i++) if (IsShadow(px[i])) px[i] = 0;
        var solid = new bool[w * h];
        for (int i = 0; i < px.Length; i++) solid[i] = ((px[i] >> 24) & 255) > 60;
        // dilasi untuk menyatukan bagian yang terpisah tipis (laras senapan, jari)
        var dil = new bool[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!solid[x + y * w]) continue;
                for (int dy = -dilate; dy <= dilate; dy++)
                    for (int dx = -dilate; dx <= dilate; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h) dil[nx + ny * w] = true;
                    }
            }
        var lab = new int[w * h];
        var figs = new List<Fig>();
        var st = new Stack<int>();
        int id = 0;
        for (int i = 0; i < w * h; i++)
        {
            if (!dil[i] || lab[i] != 0) continue;
            id++;
            int x0 = w, y0 = h, x1 = -1, y1 = -1, area = 0;
            st.Push(i); lab[i] = id;
            while (st.Count > 0)
            {
                int p = st.Pop(); int px_ = p % w, py = p / w;
                if (solid[p]) { area++; if (px_ < x0) x0 = px_; if (py < y0) y0 = py; if (px_ > x1) x1 = px_; if (py > y1) y1 = py; }
                for (int k = 0; k < 4; k++)
                {
                    int nx = px_ + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = py + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    int q = nx + ny * w;
                    if (dil[q] && lab[q] == 0) { lab[q] = id; st.Push(q); }
                }
            }
            if (area < minArea || x1 < 0) continue;
            int bw = x1 - x0 + 1, bh = y1 - y0 + 1;
            var cp = new int[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    int q = (x0 + x) + (y0 + y) * w;
                    cp[x + y * bw] = lab[q] == id && solid[q] ? px[q] : 0;
                }
            figs.Add(new Fig { box = new Rectangle(x0, y0, bw, bh), area = area, bmp = FromPixels(cp, bw, bh) });
        }
        // urut baris lalu kolom
        figs.Sort((a, b) =>
        {
            int ra = (a.box.Y + a.box.Height / 2) / (h / 3), rb = (b.box.Y + b.box.Height / 2) / (h / 3);
            return ra != rb ? ra.CompareTo(rb) : a.box.X.CompareTo(b.box.X);
        });
        return figs;
    }

    // Skala ke tinggi target dengan supersampling area lalu alpha dipertegas (tepi bersih, tetap detail).
    public static Bitmap Scale(Bitmap src, int targetH, bool flip)
    {
        double s = targetH / (double)src.Height;
        int tw = Math.Max(1, (int)Math.Round(src.Width * s));
        var sp = Pixels(src);
        int sw = src.Width, sh = src.Height;
        var outp = new int[tw * targetH];
        for (int y = 0; y < targetH; y++)
            for (int x = 0; x < tw; x++)
            {
                double fx0 = x / s, fx1 = (x + 1) / s, fy0 = y / s, fy1 = (y + 1) / s;
                double ar = 0, ag = 0, ab = 0, aa = 0, wsum = 0;
                for (int yy = (int)fy0; yy < Math.Min(sh, (int)Math.Ceiling(fy1)); yy++)
                    for (int xx = (int)fx0; xx < Math.Min(sw, (int)Math.Ceiling(fx1)); xx++)
                    {
                        double wx = Math.Min(fx1, xx + 1) - Math.Max(fx0, xx), wy = Math.Min(fy1, yy + 1) - Math.Max(fy0, yy);
                        double wgt = wx * wy; if (wgt <= 0) continue;
                        int c = sp[xx + yy * sw]; double a = ((c >> 24) & 255) / 255.0;
                        ar += ((c >> 16) & 255) * a * wgt; ag += ((c >> 8) & 255) * a * wgt; ab += (c & 255) * a * wgt;
                        aa += a * wgt; wsum += wgt;
                    }
                if (wsum <= 0 || aa / wsum < 0.42) continue;
                int R = (int)(ar / aa), G = (int)(ag / aa), B = (int)(ab / aa);
                int ox = flip ? tw - 1 - x : x;
                outp[ox + y * tw] = (255 << 24) | (Clamp(R) << 16) | (Clamp(G) << 8) | Clamp(B);
            }
        // garis tepi gelap 1px agar figur terbaca di jalan malam
        var res = (int[])outp.Clone();
        for (int y = 0; y < targetH; y++)
            for (int x = 0; x < tw; x++)
            {
                if (outp[x + y * tw] != 0) continue;
                bool n = false;
                for (int k = 0; k < 4 && !n; k++)
                {
                    int nx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (nx >= 0 && ny >= 0 && nx < tw && ny < targetH && outp[nx + ny * tw] != 0) n = true;
                }
                if (n) res[x + y * tw] = unchecked((int)0xC0101014);
            }
        return FromPixels(res, tw, targetH);
    }

    static int Clamp(int v) { return v < 0 ? 0 : v > 255 ? 255 : v; }

    // Sisa bayangan lantai di bagian bawah figur (abu-abu terang) dibuang, lalu dipangkas.
    public static Bitmap CleanBottom(Bitmap b, double frac)
    {
        var p = Pixels(b); int w = b.Width, h = b.Height;
        for (int y = (int)(h * (1 - frac)); y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int c = p[x + y * w]; if (((c >> 24) & 255) == 0) continue;
                int r = (c >> 16) & 255, g = (c >> 8) & 255, bl = c & 255;
                int mx = Math.Max(r, Math.Max(g, bl)), mn = Math.Min(r, Math.Min(g, bl));
                if (mx - mn < 26 && mx > 78) p[x + y * w] = 0;
            }
        return Trim(FromPixels(p, w, h));
    }

    public static Bitmap Trim(Bitmap b)
    {
        var p = Pixels(b); int w = b.Width, h = b.Height, x0 = w, y0 = h, x1 = -1, y1 = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (((p[x + y * w] >> 24) & 255) > 0) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        if (x1 < 0) return b;
        return b.Clone(new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), PixelFormat.Format32bppArgb);
    }

    // Dua figur yang menempel dipisah pada kolom paling tipis di tengah.
    public static Bitmap[] SplitWide(Bitmap b)
    {
        var p = Pixels(b); int w = b.Width, h = b.Height, best = w / 2, bestN = int.MaxValue;
        for (int x = (int)(w * 0.35); x < (int)(w * 0.65); x++)
        {
            int n = 0; for (int y = 0; y < h; y++) if (((p[x + y * w] >> 24) & 255) > 60) n++;
            if (n < bestN) { bestN = n; best = x; }
        }
        return new[] { Trim(b.Clone(new Rectangle(0, 0, best, h), PixelFormat.Format32bppArgb)), Trim(b.Clone(new Rectangle(best, 0, w - best, h), PixelFormat.Format32bppArgb)) };
    }

    // Variasi warna (tank: lebih gelap & kemerahan).
    public static Bitmap Tint(Bitmap b, double rm, double gm, double bm)
    {
        var p = Pixels(b);
        for (int i = 0; i < p.Length; i++)
        {
            int c = p[i]; int a = (c >> 24) & 255; if (a == 0) continue;
            int r = Clamp((int)(((c >> 16) & 255) * rm)), g = Clamp((int)(((c >> 8) & 255) * gm)), bl = Clamp((int)((c & 255) * bm));
            p[i] = (a << 24) | (r << 16) | (g << 8) | bl;
        }
        return FromPixels(p, b.Width, b.Height);
    }

    // Siklus jalan dari satu pose berdiri: badan atas diam, tiap kaki (kiri/kanan dari garis tengah
    // selangkangan) diayun dari pinggul dan diangkat bergantian. frames = jumlah frame per siklus.
    public static List<Bitmap> WalkLegs(Bitmap b, int frames, double hipFrac, double lift, double swing)
    {
        int w = b.Width, h = b.Height;
        var p = Pixels(b);
        int top = h, bot = -1, minX = w, maxX = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                if (((p[x + y * w] >> 24) & 255) > 40) { if (y < top) top = y; if (y > bot) bot = y; if (x < minX) minX = x; if (x > maxX) maxX = x; }
        int hip = top + (int)((bot - top) * hipFrac);
        // garis tengah kaki = rata-rata x piksel di 18% bawah
        double sx = 0; int n = 0;
        for (int y = bot - (int)((bot - top) * 0.18); y <= bot; y++) for (int x = 0; x < w; x++)
                if (((p[x + y * w] >> 24) & 255) > 40) { sx += x; n++; }
        int mid = n > 0 ? (int)Math.Round(sx / n) : w / 2;
        int len = Math.Max(1, bot - hip);
        var res = new List<Bitmap>();
        for (int f = 0; f < frames; f++)
        {
            double ph = f * 2 * Math.PI / frames;
            var o = new int[p.Length];
            for (int y = 0; y < hip; y++) for (int x = 0; x < w; x++) o[x + y * w] = p[x + y * w];
            for (int side = 0; side < 2; side++)
            {
                double s = Math.Sin(ph) * (side == 0 ? 1 : -1);
                double up = Math.Max(0, s) * lift;            // kaki yang melangkah terangkat
                double sw = Math.Cos(ph) * swing * (side == 0 ? 1 : -1); // ayun maju/mundur
                double k = (len - up) / len;
                for (int y = hip; y < h; y++)
                {
                    double t = (y - hip) / (double)len;           // 0 di pinggul, 1 di telapak
                    double srcY = hip + (y - hip) / k;
                    int syi = (int)Math.Round(srcY);
                    if (syi >= h) continue;
                    for (int x = 0; x < w; x++)
                    {
                        int srcX = (int)Math.Round(x - sw * Math.Min(1.0, t * 1.2));
                        if (srcX < 0 || srcX >= w) continue;
                        bool isSide = side == 0 ? srcX < mid : srcX >= mid;
                        if (!isSide) continue;
                        int c = p[srcX + syi * w];
                        if (((c >> 24) & 255) == 0) continue;
                        int di = x + y * w;
                        // kaki yang terangkat digambar sedikit lebih gelap (di belakang)
                        if (up > 0.5 && ((o[di] >> 24) & 255) > 0) continue;
                        o[di] = up > 0.5 ? Shade(c, 0.86) : c;
                    }
                }
            }
            res.Add(FromPixels(o, w, h));
        }
        return res;
    }
    static int Shade(int c, double m)
    {
        int a = (c >> 24) & 255, r = (c >> 16) & 255, g = (c >> 8) & 255, bb = c & 255;
        return (a << 24) | (Clamp((int)(r * m)) << 16) | (Clamp((int)(g * m)) << 8) | Clamp((int)(bb * m));
    }

    // Survivor -> zombie: kulit/kain dibuat pucat kehijauan, lebih gelap, plus bercak darah.
    public static Bitmap Zombify(Bitmap b, int seed)
    {
        var p = Pixels(b); int w = b.Width, h = b.Height;
        var r = new Random(seed);
        for (int i = 0; i < p.Length; i++)
        {
            int c = p[i]; int a = (c >> 24) & 255; if (a == 0) continue;
            int R = (c >> 16) & 255, G = (c >> 8) & 255, B = c & 255;
            double l = (R * 0.3 + G * 0.59 + B * 0.11);
            bool skin = R > G + 12 && R > B + 25 && R > 90; // kulit (wajah/tangan)
            double nr, ng, nb;
            if (skin) { nr = l * 0.62; ng = l * 0.98 + 16; nb = l * 0.5; }
            else { nr = R * 0.55 + l * 0.2; ng = G * 0.62 + l * 0.22 + 6; nb = B * 0.5 + l * 0.18; }
            p[i] = (a << 24) | (Clamp((int)nr) << 16) | (Clamp((int)ng) << 8) | Clamp((int)nb);
        }
        for (int k = 0; k < 5; k++)
        {
            int cx = r.Next(w / 5, w * 4 / 5), cy = r.Next(h / 6, h * 5 / 6), rad = r.Next(3, 9);
            for (int y = cy - rad; y <= cy + rad; y++) for (int x = cx - rad; x <= cx + rad; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > rad * rad || r.NextDouble() < 0.3) continue;
                    int q = p[x + y * w]; if (((q >> 24) & 255) < 200) continue;
                    p[x + y * w] = unchecked((int)0xFF000000) | ((90 + r.Next(50)) << 16) | (8 << 8) | 10;
                }
            for (int d = 0; d < rad * 2; d++) { int x = cx + r.Next(-1, 2), y = cy + rad + d; if (y < h && x >= 0 && x < w && ((p[x + y * w] >> 24) & 255) > 200) p[x + y * w] = unchecked((int)0xFF6A0808); }
        }
        return FromPixels(p, w, h);
    }

    // Rotasi sekitar titik kaki (untuk animasi mati karakter).
    public static Bitmap RotateCanvas(Bitmap canvas, float deg, int footPx)
    {
        int s = canvas.Width;
        var o = new Bitmap(s, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(o))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.TranslateTransform(s / 2f, s - footPx);
            g.RotateTransform(deg);
            g.TranslateTransform(-s / 2f, -(s - footPx));
            g.DrawImage(canvas, 0, 0, s, s);
        }
        return o;
    }

    // Tempel figur ke kanvas persegi, kaki di footPx dari dasar, tengah horizontal.
    public static Bitmap Canvas(Bitmap fig, int size, int footPx)
    {
        var c = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(c))
        {
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            int x = (size - fig.Width) / 2, y = size - footPx - fig.Height;
            g.DrawImage(fig, new Rectangle(x, y, fig.Width, fig.Height), 0, 0, fig.Width, fig.Height, GraphicsUnit.Pixel);
        }
        return c;
    }

    public static Bitmap Sheet(List<Bitmap> frames)
    {
        int s = frames[0].Height;
        var b = new Bitmap(s * frames.Count, s, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
            for (int i = 0; i < frames.Count; i++) g.DrawImageUnscaled(frames[i], i * s, 0);
        return b;
    }

    // Figur yang menghadap kiri di sumber dibalik agar semua menghadap kanan (konvensi flipX game).
    public static bool FacesLeft(Bitmap b)
    {
        // massa bagian atas (kepala/tangan) condong ke arah hadap
        var p = Pixels(b); int w = b.Width, h = b.Height; double sx = 0, n = 0;
        for (int y = 0; y < h / 2; y++) for (int x = 0; x < w; x++) if (((p[x + y * w] >> 24) & 255) > 60) { sx += x; n++; }
        return n > 0 && sx / n < w * 0.47;
    }
}
