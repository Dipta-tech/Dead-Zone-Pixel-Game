// DEAD ZONE - PERALATAN BANGUN TOKO: jendela, pintu, rolling door, tenda kanopi, papan nama, AC, pipa, balkon, tanaman rambat, puing, dsb.
// untuk model gedung 3D (CityRT.cs). Desain tiap gedung ada di CityShops.cs. C# 5.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

public class ShopLight { public double x, y, r, g, b, rad; }

public class Shop
{
    public const double F0 = 2.0, F1 = 1.5; // tinggi lantai dasar & lantai atas
    public string name; public int w, floors; public RT r = new RT(); public Random Rn; public List<ShopLight> lights = new List<ShopLight>(); public double top = 1.1; // ruang di atas garis atap
    readonly List<double[]> holes = new List<double[]>();
    public double L { get { return F0 + F1 * (floors - 1); } }
    public Shop(string n, int width, int fl) { name = n; w = width; floors = fl; Rn = new Random(n.GetHashCode2()); }

    // ------------------------------------------------------------ bahan
    static Mat M(int pat, V3 c, V3 c2, double dirt) { return new Mat { pat = pat, c = c, c2 = c2, dirt = dirt }; }
    static V3 I(double r, double g, double b) { return RT.I(r, g, b); }
    public static Mat Brick(double r, double g, double b) { return M(RT.BRICK, I(r, g, b), I(168, 158, 142), 0.8); }
    public static Mat Plast(double r, double g, double b) { return M(RT.PLAST, I(r, g, b), I(150, 78, 56), 0.85); }
    public static Mat Conc(double r, double g, double b) { return M(RT.CONC, I(r, g, b), I(60, 60, 60), 0.85); }
    public static Mat Tile(double r, double g, double b) { return M(RT.TILE, I(r, g, b), I(70, 66, 60), 0.8); }
    public static Mat Wood(double r, double g, double b) { return M(RT.WOOD, I(r, g, b), I(40, 30, 20), 0.5); }
    public static Mat WoodH(double r, double g, double b) { return M(RT.WOODH, I(r, g, b), I(40, 30, 20), 0.5); }
    public static Mat Metal(double r, double g, double b) { return new Mat { pat = RT.METAL, c = I(r, g, b), dirt = 0.6, spec = 0.35 }; }
    public static Mat Stone(double r, double g, double b) { return M(RT.STONE, I(r, g, b), I(60, 60, 60), 0.8); }
    public static Mat Plain(double r, double g, double b) { return M(RT.PLAIN, I(r, g, b), I(0, 0, 0), 0.4); }
    public static Mat Pan(double r, double g, double b) { return new Mat { pat = RT.PANEL, c = I(r, g, b), dirt = 0.7, spec = 0.12 }; }
    public static Mat Siding(double r, double g, double b) { return M(RT.SIDING, I(r, g, b), I(0, 0, 0), 0.8); }
    public static Mat Fab(double r, double g, double b) { return M(RT.FAB, I(r, g, b), I(0, 0, 0), 0.6); }
    public static Mat Stripe(V3 a, V3 b) { return M(RT.STRIPE, a, b, 0.6); }
    public static Mat Glow(double r, double g, double b, double e) { var m = Plain(r, g, b); m.dirt = 0; m.em = e; m.emc = m.c; m.bump = 0; return m; }
    public static readonly Mat Glass = new Mat { glass = true, c = new V3(0.30, 0.40, 0.46), opa = 0.16 }, Crack = new Mat { c = new V3(0.62, 0.72, 0.76), thru = true, dirt = 0, bump = 0 };
    public static readonly Mat Iron = Metal(52, 54, 60), Steel = Metal(150, 154, 160), Dark = Plain(16, 16, 19), Frame = Metal(44, 46, 52), Char = M(RT.CHAR, I(40, 38, 36), I(0, 0, 0), 0.2), Plank = WoodH(146, 112, 74), PlankV = Wood(146, 112, 74), Blood = new Mat { c = I(112, 10, 8), dirt = 0, spec = 0.3, thru = true };
    public double N(double a, double b) { return a + (b - a) * Rn.NextDouble(); }
    public bool P(double p) { return Rn.NextDouble() < p; }
    public Mat Any(params Mat[] m) { return m[Rn.Next(m.Length)]; }
    static readonly V3[] Prod = { I(196, 46, 40), I(40, 92, 170), I(222, 176, 50), I(58, 140, 70), I(226, 222, 210), I(226, 118, 40), I(130, 64, 150), I(90, 170, 190) };
    public Mat Product() { var m = Plain(0, 0, 0); m.c = Prod[Rn.Next(Prod.Length)] * N(0.6, 1.0); return m; }

    // ------------------------------------------------------------ tekstur gambar (satuan unit, asal kiri atas)
    public static RTex Draw(double wu, double hu, Action<Graphics> f) { return Draw(wu, hu, 240, f); }
    public static RTex Draw(double wu, double hu, double ppu, Action<Graphics> f)
    {
        using (var b = new Bitmap(Math.Max(4, (int)(wu * ppu)), Math.Max(4, (int)(hu * ppu)), PixelFormat.Format32bppArgb))
        { using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias; g.ScaleTransform((float)ppu, (float)ppu); f(g); } return new RTex(b); }
    }
    public static Color C(int r, int g, int b) { return Color.FromArgb(r, g, b); }
    public static Brush B(int r, int g, int b) { return new SolidBrush(C(r, g, b)); }
    public static GraphicsPath Path(string s, string font, FontStyle st, double x, double y, double w, double h)
    {
        var p = new GraphicsPath(); using (var ff = new FontFamily(font)) p.AddString(s, ff, (int)(ff.IsStyleAvailable(st) ? st : FontStyle.Regular), 10, new PointF(0, 0), StringFormat.GenericTypographic); var b = p.GetBounds(); var m = new Matrix();
        m.Translate((float)x, (float)y); m.Scale((float)(w / b.Width), (float)(h / b.Height)); m.Translate(-b.X, -b.Y); p.Transform(m); return p;
    }
    public static void Txt(Graphics g, string s, string font, Brush br, double x, double y, double w, double h) { using (var p = Path(s, font, FontStyle.Bold, x, y, w, h)) g.FillPath(br, p); }
    public static void Outl(Graphics g, string s, string font, Color c, double t, double x, double y, double w, double h) { using (var p = Path(s, font, FontStyle.Bold, x, y, w, h)) using (var pn = new Pen(c, (float)t)) { pn.LineJoin = LineJoin.Round; g.DrawPath(pn, p); } }
    // gores & karat pada papan
    public void Wear(Graphics g, double w, double h, int n)
    {
        for (int i = 0; i < n; i++) { double x = N(0, w), y = N(0, h); using (var b = new SolidBrush(Color.FromArgb((int)N(50, 150), 70 + Rn.Next(50), 46 + Rn.Next(22), 30))) { double a = N(0.01, 0.07); g.FillEllipse(b, (float)x, (float)y, (float)a, (float)(a * N(0.5, 1.2))); g.FillRectangle(b, (float)(x + a * 0.3), (float)(y + a * 0.4), (float)(a * 0.25), (float)N(0.02, 0.22)); } }
        for (int i = 0; i < n / 2; i++) { double x = N(0, w), y = N(0, h); using (var p = new Pen(Color.FromArgb(110, 30, 30, 32), 0.006f)) g.DrawLine(p, (float)x, (float)y, (float)(x + N(-0.3, 0.3)), (float)(y + N(-0.1, 0.1))); }
    }

    // ------------------------------------------------------------ dinding berlubang + ruang di baliknya
    public void Hole(double x0, double y0, double x1, double y1) { holes.Add(new[] { x0, y0, x1, y1 }); }
    // dinding baru dibangun saat Save, setelah semua lubang jendela & pintu tercatat
    public void Wall(Mat m, double x0, double y0, double x1, double y1, double z0, double z1) { walls.Add(() => Cut(m, x0, y0, x1, y1, z0, z1)); }
    readonly List<Action> walls = new List<Action>(); public void Flush() { foreach (var a in walls) a(); walls.Clear(); }
    void Cut(Mat m, double x0, double y0, double x1, double y1, double z0, double z1)
    {
        var ys = new List<double> { y0, y1 }; foreach (var h in holes) { if (h[2] <= x0 || h[0] >= x1) continue; if (h[1] > y0 && h[1] < y1) ys.Add(h[1]); if (h[3] > y0 && h[3] < y1) ys.Add(h[3]); } ys.Sort();
        for (int i = 0; i + 1 < ys.Count; i++)
        {
            double a = ys[i], b = ys[i + 1]; if (b - a < 1e-6) continue; double mid = (a + b) / 2; var cut = new List<double[]>(); foreach (var h in holes) if (h[1] < mid && h[3] > mid && h[2] > x0 && h[0] < x1) cut.Add(h); cut.Sort((p, q) => p[0].CompareTo(q[0])); double x = x0;
            foreach (var h in cut) { if (h[0] > x) r.Box(x, a, z0, h[0], b, z1, m); x = Math.Max(x, h[2]); } if (x < x1) r.Box(x, a, z0, x1, b, z1, m);
        }
    }
    // badan gedung: lantai, plafon, dinding belakang
    public void Shell(Mat inner)
    {
        r.Box(0, -0.05, -1.25, w, L, -1.15, inner); for (int f = 0; f <= floors; f++) { double y = f == 0 ? 0 : F0 + F1 * (f - 1); r.Box(0, y - 0.07, -1.2, w, y, -0.05, Conc(96, 92, 86)); }
        r.Box(-0.02, 0, -1.2, 0.04, L, -0.02, inner); r.Box(w - 0.04, 0, -1.2, w + 0.02, L, -0.02, inner);
    }
    public void Parapet(Mat m, double h, Mat cap) { r.Box(0, L, -0.24, w, L + h, 0, m); r.Box(-0.02, L + h, -0.28, w + 0.02, L + h + 0.06, 0.05, cap); }
    public void Cornice(double y, double s, Mat m, bool dent) { r.Box(0, y, 0, w, y + 0.05 * s, 0.05 * s, m); r.Box(0, y + 0.05 * s, 0, w, y + 0.11 * s, 0.10 * s, m); r.Box(0, y + 0.11 * s, 0, w, y + 0.15 * s, 0.15 * s, m); if (dent) for (double x = 0.04; x < w - 0.05; x += 0.14) r.Box(x, y - 0.06, 0, x + 0.07, y, 0.06 * s, m); }

    // ------------------------------------------------------------ kaca
    // pecahan kaca: sisa kaca di tepi bingkai + retakan
    public void Shards(double x0, double y0, double x1, double y1, double z, double gone)
    {
        double W = x1 - x0, H = y1 - y0; var pts = new List<PointF>(); double cx = W * N(0.38, 0.62), cy = H * N(0.38, 0.62); int n = 15; for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n + N(-0.15, 0.15), k = (i % 2 == 0 ? N(0.70, 1.15) : N(0.35, 0.75)) * gone; pts.Add(new PointF((float)(cx + Math.Cos(a) * k * W * 0.62), (float)(cy + Math.Sin(a) * k * H * 0.62))); }
        var arr = pts.ToArray();
        var mask = Draw(W, H, 200, g => { g.FillRectangle(Brushes.White, 0, 0, (float)W, (float)H); g.CompositingMode = CompositingMode.SourceCopy; g.FillPolygon(Brushes.Transparent, arr); });
        r.Ext(x0, y0, z - 0.004, x1, y1, z, mask, Glass);
        var line = Draw(W, H, 200, g => { using (var p = new Pen(Color.White, 0.011f)) { g.DrawPolygon(p, arr); for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n; var q = arr[i]; var e = new PointF((float)(q.X + Math.Cos(a) * N(0.1, 0.6)), (float)(q.Y + Math.Sin(a) * N(0.1, 0.6))); g.DrawLine(p, q, e); } } });
        r.Ext(x0, y0, z, x1, y1, z + 0.006, line, Crack);
    }
    public void Pane(double x0, double y0, double x1, double y1, double z, int state) // 0 utuh, 1 pecah, 2 hilang
    { if (state == 0) { var g = Glass.Clone(); g.seed = N(0, 1); r.Box(x0, y0, z - 0.006, x1, y1, z, g); if (P(0.3)) Shards(x0, y0, x1, y1, z + 0.001, 0.12); } else if (state == 1) Shards(x0, y0, x1, y1, z, N(0.6, 1.0)); }
    public void Bars(double x0, double y0, double x1, double y1, double z, double t, int nx, int ny, Mat m)
    { r.Box(x0, y0, z - t, x0 + t, y1, z, m); r.Box(x1 - t, y0, z - t, x1, y1, z, m); r.Box(x0, y0, z - t, x1, y0 + t, z, m); r.Box(x0, y1 - t, z - t, x1, y1, z, m); for (int i = 1; i < nx; i++) { double x = x0 + (x1 - x0) * i / nx; r.Box(x - t / 2, y0, z - t, x + t / 2, y1, z - 0.004, m); } for (int i = 1; i < ny; i++) { double y = y0 + (y1 - y0) * i / ny; r.Box(x0, y - t / 2, z - t, x1, y + t / 2, z - 0.004, m); } }

    // papan kayu dipaku silang
    public void Boards(double x0, double y0, double x1, double y1, double z, int n)
    { for (int i = 0; i < n; i++) { double y = y0 + (y1 - y0) * (i + 0.5) / n + N(-0.04, 0.04), a = N(-9, 9); if (i == n / 2 && P(0.5)) a = N(18, 32) * (P(0.5) ? 1 : -1); var m = Plank.Clone(); m.seed = N(0, 50); m.c = m.c * N(0.62, 1.05); double hl = (x1 - x0) / 2 + N(0.02, 0.10), cx = (x0 + x1) / 2 + N(-0.03, 0.03), hh = N(0.055, 0.08); r.RBox(cx, y, z + 0.02 + i * 0.004, hl, hh, 0.016, 0, 0, a, m); for (int s = -1; s <= 1; s += 2) { double k = a * Math.PI / 180; r.Ell(cx + s * (hl - 0.05) * Math.Cos(k), y + s * (hl - 0.05) * Math.Sin(k), z + 0.04 + i * 0.004, 0.010, 0.010, 0.008, Iron); } } }

    // jendela lantai atas. jenis: d gelap, b pecah, w dipapan, l menyala, s kosong + gorden robek, a AC, h krei setengah
    public void Window(double cx, double y, double ww, double hh, char kind, Mat frame, Mat sill, int nx, int ny)
    {
        double x0 = cx - ww / 2, x1 = cx + ww / 2, y1 = y + hh, zf = -0.10; Hole(x0, y, x1, y1);
        Bars(x0, y, x1, y1, zf, 0.035, nx, ny, frame); if (sill != null) { r.Box(x0 - 0.05, y - 0.06, -0.08, x1 + 0.05, y, 0.07, sill); r.Box(x0 - 0.03, y1, -0.02, x1 + 0.03, y1 + 0.07, 0.03, sill); }
        bool lit = kind == 'l'; var room = lit ? Plain(196, 168, 120) : Plain(52, 50, 54); room.dirt = 0.9; r.Box(x0 - 0.2, y - 0.1, -0.78, x1 + 0.2, y1 + 0.1, -0.72, room);
        for (int i = 0; i < 2; i++) { double bx = N(x0, x1 - 0.2), bh = N(0.15, 0.5) * hh; r.Box(bx, y - 0.1, -0.7, bx + N(0.14, 0.3), y + bh, -0.5, Plain(60, 44, 34)); }
        if (kind != 'w' && kind != 'b') for (int s = 0; s < 2; s++) if (P(0.75)) { var cu = Fab(150 + Rn.Next(60), 120 + Rn.Next(60), 100 + Rn.Next(60)); cu.c = cu.c * N(0.5, 1); double cw = ww * N(0.16, 0.34), bot = P(0.4) ? y + hh * N(0.1, 0.45) : y; for (int i = 0; i < 4; i++) { double q = s == 0 ? x0 + cw * i / 4 : x1 - cw * (i + 1) / 4; r.Cyl(q + cw / 8, bot + N(0, 0.05), -0.17 - (i % 2) * 0.02, q + cw / 8, y1, -0.17 - (i % 2) * 0.02, cw / 7, cu); } }
        if (lit) { r.Light(cx + N(-0.1, 0.1), y1 - 0.10, -0.38, new V3(1.0, 0.62, 0.28), 0.95, 2.2); r.Ell(cx, y1 - 0.02, -0.40, 0.06, 0.05, 0.06, Glow(255, 214, 150, 2.2)); if (P(0.5)) { var sil = Plain(12, 10, 10); double sx = cx + N(-0.15, 0.15); r.Ell(sx, y + hh * 0.52, -0.5, 0.075, 0.10, 0.07, sil); r.Ell(sx, y + hh * 0.18, -0.5, 0.15, 0.22, 0.08, sil); } }
        for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { double a = x0 + ww * i / nx, b = x0 + ww * (i + 1) / nx, c = y + hh * j / ny, d = y + hh * (j + 1) / ny; int st = kind == 'b' ? (P(0.75) ? 1 : 2) : kind == 's' ? (P(0.6) ? 2 : 1) : P(0.18) ? 1 : 0; Pane(a + 0.02, c + 0.02, b - 0.02, d - 0.02, zf - 0.015, st); }
        if (kind == 'w') Boards(x0, y + 0.04, x1, y1 - 0.02, 0.0, 4 + Rn.Next(2)); if (kind == 'a') AC(cx, y - 0.36 + 0.02, 1.0);
        if (kind == 'h') { double bt = y + hh * N(0.3, 0.6); for (double q = y1 - 0.03; q > bt; q -= 0.035) r.RBox(cx, q, zf - 0.05, ww / 2 - 0.04, 0.003, 0.018, 35, 0, N(-1.2, 1.2), Plain(176, 170, 156)); }
        if (kind == 's') { var rag = Fab(170, 160, 146); var t = Rag(ww * 0.5, hh * 0.9); r.RExt(cx - ww * 0.1, y + hh * 0.15, 0.05, ww * 0.25, hh * 0.45, 0.008, -14, 0, 6, t, rag); }
        if (kind == 'b' && P(0.4)) Soot(cx, y1, ww);
    }
    public RTex Rag(double W, double H)
    {
        var pts = new List<PointF> { new PointF(0, 0), new PointF((float)W, 0) }; int n = 9; for (int i = 0; i <= n; i++) pts.Add(new PointF((float)(W * (1 - i / (double)n)), (float)(H * ((i % 2 == 0 ? N(0.72, 1.0) : N(0.45, 0.8)))))); var a = pts.ToArray();
        return Draw(W, H, 160, g => { g.FillPolygon(Brushes.White, a); g.CompositingMode = CompositingMode.SourceCopy; for (int i = 0; i < 3; i++) g.FillEllipse(Brushes.Transparent, (float)N(0, W), (float)N(0.1 * H, 0.6 * H), (float)N(0.03, 0.1), (float)N(0.04, 0.14)); });
    }
    // jelaga api di atas jendela
    public void Soot(double cx, double y, double ww) { var t = Draw(ww * 1.5, 0.9, 120, g => { for (int i = 0; i < 260; i++) { double h = Rn.NextDouble(); h = h * h; double x = ww * 0.75 + (Rn.NextDouble() - 0.5) * ww * (1.1 - h * 0.6); int a = (int)(20 * (1 - h)); using (var b = new SolidBrush(Color.FromArgb(a, 10, 9, 9))) g.FillEllipse(b, (float)(x - 0.09), (float)(0.9 - h * 0.85 - 0.12), 0.18f, 0.16f); } }); DecalSoft(cx - ww * 0.75, y, cx + ww * 0.75, y + 0.9, 0.003, t); }
    // stiker menempel: bagian transparan memperlihatkan benda di belakangnya (dipotong di alpha 0,5)
    public void Decal(double x0, double y0, double x1, double y1, double z, RTex t) { var m = Plain(200, 200, 200); m.tex = t; m.bump = 0; m.dirt = 0.5; m.thru = true; r.Ext(x0, y0, z, x1, y1, z + 0.004, t, m); }
    // stiker lembut: dianggap kaca tipis berwarna gelap
    void DecalSoft(double x0, double y0, double x1, double y1, double z, RTex t) { for (int i = 0; i < 5; i++) { double th = 0.12 + i * 0.13; var b = new Mat { glass = true, c = new V3(0.004, 0.004, 0.004), opa = 0.24, seed = 0.1 }; var mk = new RTexThr(t, th); r.Ext(x0, y0, z + i * 0.0012, x1, y1, z + i * 0.0012 + 0.0006, mk, b); } }

    // ------------------------------------------------------------ pelengkap dinding
    public void AC(double cx, double y, double s)
    {
        var b = Plain(206, 204, 192); b.dirt = 0.9; double hw = 0.23 * s, hh = 0.16 * s, d = 0.26 * s; r.Box(cx - hw, y, 0.03, cx + hw, y + hh * 2, 0.03 + d, b); r.Box(cx - hw, y - 0.03, 0, cx - hw + 0.03, y, d, Iron); r.Box(cx + hw - 0.03, y - 0.03, 0, cx + hw, y, d, Iron);
        double rr = 0.125 * s, fx = cx - 0.06 * s, fy = y + hh; r.Cyl(fx, fy, d + 0.01, fx, fy, d + 0.034, rr, Dark); var gr = Draw(rr * 2, rr * 2, 300, g => { using (var p = new Pen(Color.White, 0.012f)) { for (int i = 1; i <= 4; i++) { float q = (float)(rr * i / 4) - 0.006f; g.DrawEllipse(p, (float)rr - q, (float)rr - q, q * 2, q * 2); } g.DrawLine(p, 0, (float)rr, (float)rr * 2, (float)rr); g.DrawLine(p, (float)rr, 0, (float)rr, (float)rr * 2); } }); r.Ext(fx - rr, fy - rr, d + 0.034, fx + rr, fy + rr, d + 0.044, gr, Steel);
        for (int i = 0; i < 6; i++) r.Box(cx + 0.09 * s, y + hh * 0.4 + i * 0.035 * s, d + 0.028, cx + hw - 0.03, y + hh * 0.4 + i * 0.035 * s + 0.014, d + 0.036, Dark); r.Cyl(cx + hw - 0.02, y + 0.05, 0.05, cx + hw + 0.06, y - 0.4, 0.03, 0.014, Plain(60, 60, 60));
    }
    public void Pipe(double x, double y0, double y1, double rad, Mat m) { r.Cyl(x, y0, rad + 0.02, x, y1, rad + 0.02, rad, m); for (double y = y0 + 0.3; y < y1; y += 0.75) { r.Cyl(x, y, rad + 0.02, x, y + 0.05, rad + 0.02, rad * 1.3, m); r.Box(x - rad * 1.9, y + 0.01, 0, x + rad * 1.9, y + 0.04, rad, m); } }
    public void Wire(double x0, double y0, double z0, double x1, double y1, double z1, double sag, double rad, Mat m) { int n = 14; double px = x0, py = y0, pz = z0; for (int i = 1; i <= n; i++) { double t = i / (double)n, x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t - sag * 4 * t * (1 - t), z = z0 + (z1 - z0) * t; r.Cyl(px, py, pz, x, y, z, rad, m); px = x; py = y; pz = z; } }
    public void Meter(double x, double y) { r.Box(x - 0.09, y, 0, x + 0.09, y + 0.26, 0.09, Metal(128, 132, 130)); r.Cyl(x, y + 0.17, 0.09, x, y + 0.17, 0.115, 0.055, Glass); r.Cyl(x, y + 0.17, 0.09, x, y + 0.17, 0.10, 0.05, Plain(220, 220, 214)); Pipe(x, y + 0.26, y + 0.9, 0.016, Steel); }
    // lampu dinding leher angsa
    public void Goose(double x, double y, bool on) { r.Cyl(x, y, 0, x, y + 0.10, 0.10, 0.012, Iron); r.Cyl(x, y + 0.10, 0.10, x, y + 0.08, 0.20, 0.012, Iron); r.Cone(x, y - 0.02, 0.22, x, y + 0.07, 0.20, 0.085, 0.025, Metal(40, 70, 60)); if (on) { r.Ell(x, y - 0.02, 0.22, 0.03, 0.03, 0.03, Glow(255, 220, 160, 3)); r.Light(x, y - 0.06, 0.24, new V3(1, 0.72, 0.40), 0.42, 1.7); } }
    public void Ivy(double x, double y, double len, int vines)
    {
        for (int v = 0; v < vines; v++) { double px = x + N(-0.12, 0.12), py = y, a = N(60, 120); int n = (int)(len * N(0.5, 1) / 0.07); for (int i = 0; i < n; i++) { a += N(-26, 26); a = Math.Max(20, Math.Min(160, a)); double nx = px + Math.Cos(a * Math.PI / 180) * 0.07, ny = py + Math.Sin(a * Math.PI / 180) * 0.07; if (nx < 0.03 || nx > w - 0.03) { a = 180 - a; continue; } r.Cyl(px, py, 0.015, nx, ny, 0.015, 0.007, Wood(70, 56, 36)); px = nx; py = ny; int lf = 2 + Rn.Next(3); for (int k = 0; k < lf; k++) Leaf(px + N(-0.07, 0.07), py + N(-0.06, 0.06), N(0.02, 0.07), N(0.022, 0.042)); } }
    }
    public void Leaf(double x, double y, double z, double s) { var m = new Mat { pat = RT.LEAF, c = I(58 + Rn.Next(40), 92 + Rn.Next(40), 34 + Rn.Next(16)), dirt = 0, bump = 0 }; r.RBox(x, y, z, s, s * 0.8, 0.003, N(-50, 10), N(-40, 40), N(0, 360), m); }
    public void Bush(double x, double y, double z, double s, int n) { for (int i = 0; i < n; i++) { double a = N(0, 6.28), b = N(0, 1.5), q = s * N(0.5, 1); Leaf(x + Math.Cos(a) * Math.Cos(b) * q, y + Math.Sin(b) * q, z + Math.Sin(a) * Math.Cos(b) * q, N(0.025, 0.05)); } }

    // ------------------------------------------------------------ kanopi & papan nama
    public void Awning(double x0, double x1, double y, double depth, double drop, Mat m, double torn, string text, Color tc)
    {
        double len = Math.Sqrt(depth * depth + drop * drop), an = Math.Asin(drop / len) * 180 / Math.PI, W = x1 - x0; var mm = m.Clone(); mm.seed = N(0, 9);
        var holesP = new List<RectangleF>(); for (int i = 0; i < (int)(torn * 7); i++) holesP.Add(new RectangleF((float)N(0, W), (float)N(0, len), (float)N(0.05, 0.32), (float)N(0.04, 0.18)));
        var mask = Draw(W, len, 170, g => { g.FillRectangle(Brushes.White, 0, 0, (float)W, (float)len); g.CompositingMode = CompositingMode.SourceCopy; foreach (var h in holesP) g.FillPolygon(Brushes.Transparent, new[] { new PointF(h.X, h.Y), new PointF(h.Right, h.Y + h.Height * 0.3f), new PointF(h.X + h.Width * 0.6f, h.Bottom), new PointF(h.X + h.Width * 0.2f, h.Y + h.Height * 0.7f) }); });
        // kain: papan tipis yang direbahkan; mask menghadap z lokal, jadi sumbu y lokal = arah turun
        r.RExt((x0 + x1) / 2, y - drop / 2, depth / 2, W / 2, len / 2, 0.008, -(90 - an), 0, 0, mask, mm);
        double sc = 0.12; var val = Draw(W, sc, 200, g => { g.FillRectangle(Brushes.White, 0, 0, (float)W, (float)sc * 0.5f); for (double q = 0; q < W; q += 0.18) if (Rn.NextDouble() > torn * 0.25) g.FillEllipse(Brushes.White, (float)q, 0, 0.18f, (float)sc); });
        r.Ext(x0, y - drop - sc, depth - 0.006, x1, y - drop, depth + 0.006, val, mm); for (int s = 0; s < 2; s++) { double x = s == 0 ? x0 + 0.03 : x1 - 0.03; r.Cyl(x, y - drop, depth - 0.02, x, y - drop - 0.02, 0, 0.012, Iron); r.Cyl(x, y, 0.01, x, y - drop, depth - 0.02, 0.012, Iron); }
        if (text != null) { double th = Math.Min(len * 0.42, 0.26), tw = Math.Min(W * 0.8, text.Length * th * 0.72); var tt = Draw(tw, th, g => Txt(g, text, "Bahnschrift", new SolidBrush(tc), 0, 0, tw, th)); var tm = Plain(220, 220, 220); tm.tex = tt; tm.thru = true; tm.bump = 0; double c = an * Math.PI / 180; r.RExt((x0 + x1) / 2, y - drop * 0.52 + Math.Cos(c) * 0.014, depth * 0.52 + Math.Sin(c) * 0.014, tw / 2, th / 2, 0.004, -(90 - an), 0, 0, tt, tm); }
    }
    // papan nama: kotak + gambar di muka (menyala bila glow > 0)
    public void Sign(double x0, double y0, double x1, double y1, double z0, double z1, Mat side, double glow, Action<Graphics, double, double> art)
    {
        double W = x1 - x0, H = y1 - y0; var t = Draw(W, H, g => { art(g, W, H); Wear(g, W, H, 10); }); var m = side.Clone(); m.tex = t; m.em = glow; m.texEm = glow > 0; m.emc = new V3(0, 0, 0); r.Box(x0, y0, z0, x1, y1, z1, m); double e = 0.025; r.Box(x0 - e, y0 - e, z0, x1 + e, y0, z1 + 0.02, side); r.Box(x0 - e, y1, z0, x1 + e, y1 + e, z1 + 0.02, side); r.Box(x0 - e, y0, z0, x0, y1, z1 + 0.02, side); r.Box(x1, y0, z0, x1 + e, y1, z1 + 0.02, side);
        if (glow > 0) for (double x = x0 + 0.4; x < x1; x += 0.8) r.Light(x, y0 - 0.12, z1 + 0.16, new V3(0.9, 0.9, 1.0), 0.14 * glow, 1.2);
    }
    // huruf timbul 3D
    public void Letters(string s, string font, double x0, double y0, double x1, double y1, double z0, double z1, Mat m, double glow, V3 lc)
    {
        double W = x1 - x0, H = y1 - y0; var t = Draw(W, H, 260, g => Txt(g, s, font, Brushes.White, 0.005, 0.005, W - 0.01, H - 0.01)); var q = m.Clone(); q.em = glow; q.emc = q.c; if (glow > 0) { q.bump = 0; q.dirt = 0.1; } r.Ext(x0, y0, z0, x1, y1, z1, t, q);
        if (glow > 0) for (double x = x0 + 0.25; x < x1; x += 0.55) r.Light(x, (y0 + y1) / 2, z1 + 0.20, lc, 0.16 * glow, 1.5);
    }
    // neon: garis tabung menyala
    public void Neon(double x0, double y0, double x1, double y1, double z, V3 c, double power, Action<Graphics, Pen, double, double> art)
    {
        double W = x1 - x0, H = y1 - y0; var t = Draw(W, H, 320, g => { using (var p = new Pen(Color.White, 0.026f)) { p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round; art(g, p, W, H); } }); var m = new Mat { c = c * 0.5 + new V3(0.35, 0.35, 0.35), dirt = 0, bump = 0, thru = true, em = 1.5 * power, emc = c * 0.95 + new V3(0.08, 0.08, 0.08) }; r.Ext(x0, y0, z, x1, y1, z + 0.025, t, m);
        for (double x = x0 + W * 0.2; x < x1; x += 0.5) r.Light(x, (y0 + y1) / 2, z + 0.12, c, 0.20 * power, 1.6);
    }
    public void Poster(double x, double y, double ww, double hh, double z, double rot, Action<Graphics, double, double> art) { var t = Draw(ww, hh, g => { art(g, ww, hh); Wear(g, ww, hh, 4); }); var m = Plain(210, 204, 188); m.tex = t; m.bump = 0.4; r.RBox(x, y, z + 0.004, ww / 2, hh / 2, 0.003, 0, 0, rot, m); }
    public void Graffiti(double x0, double y0, double x1, double y1, double z, string s, string font, Color fill, Color line) { double W = x1 - x0, H = y1 - y0; var t = Draw(W, H, g => { Outl(g, s, font, line, 0.05, 0.05, 0.05, W - 0.1, H - 0.1); using (var b = new SolidBrush(fill)) Txt(g, s, font, b, 0.05, 0.05, W - 0.1, H - 0.1); }); Decal(x0, y0, x1, y1, z, t); }
    public void BloodAt(double cx, double cy, double s, double z)
    {
        var t = Draw(s * 2, s * 2, 160, g => { float c = (float)s; g.FillEllipse(Brushes.Red, c - (float)s * 0.34f, c - (float)s * 0.30f, (float)s * 0.68f, (float)s * 0.6f); for (int i = 0; i < 34; i++) { double a = N(0, 6.28), d = N(0.2, 0.95) * s, q = N(0.02, 0.10) * s * 1.6 * (1.15 - d / s); g.FillEllipse(Brushes.Red, (float)(s + Math.Cos(a) * d - q), (float)(s + Math.Sin(a) * d - q), (float)q * 2, (float)q * 2); } for (int i = 0; i < 5; i++) g.FillRectangle(Brushes.Red, (float)(s + N(-0.3, 0.3) * s), c, (float)N(0.015, 0.035), (float)(N(0.3, 0.95) * s)); });
        r.Ext(cx - s, cy - s, z, cx + s, cy + s, z + 0.003, t, Blood);
    }

    // ------------------------------------------------------------ lantai dasar
    public void Shutter(double x0, double y0, double x1, double y1, double open, Mat m)
    {
        double yb = y0 + (y1 - y0) * open; Hole(x0, y0, x1, y1); var q = m.Clone(); q.pat = RT.SHUT; q.seed = N(0, 40); q.spec = 0.1; r.RBox((x0 + x1) / 2, (yb + y1) / 2, -0.10, (x1 - x0) / 2, (y1 - yb) / 2, 0.02, 0, 0, open > 0.1 ? N(-1.6, 1.6) : 0, q);
        r.Box(x0 - 0.04, y0, -0.14, x0 + 0.03, y1, 0.03, Iron); r.Box(x1 - 0.03, y0, -0.14, x1 + 0.04, y1, 0.03, Iron); r.Box(x0 - 0.04, y1 - 0.04, -0.12, x1 + 0.04, y1 + 0.12, 0.10, Metal(96, 98, 100)); if (open > 0.05) r.Box(x0 + 0.03, yb - 0.03, -0.13, x1 - 0.03, yb + 0.02, -0.06, Iron);
    }
    // etalase kaca: bingkai + kaca (state 0 utuh, 1 pecah, 2 hilang), dinding bawah setinggi base
    public void Front(double x0, double y0, double x1, double y1, int nx, int ny, int state, Mat frame) { Hole(x0, y0, x1, y1); Bars(x0, y0, x1, y1, -0.06, 0.045, nx, ny, frame); for (int i = 0; i < nx; i++) for (int j = 0; j < ny; j++) { double W = (x1 - x0) / nx, H = (y1 - y0) / ny; Pane(x0 + W * i + 0.025, y0 + H * j + 0.025, x0 + W * (i + 1) - 0.025, y0 + H * (j + 1) - 0.025, -0.08, state < 0 ? (P(0.45) ? 1 : P(0.25) ? 2 : 0) : state); } }
    public void Door(double cx, double y, double ww, double hh, Mat m, double openDeg, bool glass)
    {
        double x0 = cx - ww / 2, x1 = cx + ww / 2; Hole(x0, y, x1, y + hh); Bars(x0, y, x1, y + hh, -0.04, 0.05, 1, 1, Frame); double a = openDeg * Math.PI / 180, hw = ww / 2 - 0.05; double X = x0 + 0.05 + hw * Math.Cos(a), Z = -0.09 - hw * Math.Sin(a);
        if (!glass) { r.RBox(X, y + hh / 2, Z, hw, hh / 2 - 0.05, 0.025, 0, openDeg, 0, m); for (int i = 0; i < 2; i++) r.RBox(X, y + hh * (0.28 + i * 0.42), Z + 0.02, hw * 0.68, hh * 0.15, 0.018, 0, openDeg, 0, m.Dirt(1)); }
        else { r.RBox(X, y + hh / 2, Z, hw, hh / 2 - 0.05, 0.004, 0, openDeg, 0, Glass); r.RBox(X, y + 0.14, Z, hw, 0.09, 0.02, 0, openDeg, 0, m); r.RBox(X, y + hh - 0.10, Z, hw, 0.05, 0.02, 0, openDeg, 0, m); r.RBox(X - (hw - 0.03) * Math.Cos(a), y + hh / 2, Z + (hw - 0.03) * Math.Sin(a), 0.03, hh / 2 - 0.05, 0.02, 0, openDeg, 0, m); r.RBox(X + (hw - 0.03) * Math.Cos(a), y + hh / 2, Z - (hw - 0.03) * Math.Sin(a), 0.03, hh / 2 - 0.05, 0.02, 0, openDeg, 0, m); }
        r.Ell(X + hw * 0.78 * Math.Cos(a), y + hh * 0.47, Z - hw * 0.78 * Math.Sin(a) + 0.045, 0.028, 0.028, 0.02, Metal(190, 160, 80)); r.Box(x0 - 0.04, 0, -0.1, x1 + 0.04, y, 0.14, Conc(130, 126, 118));
    }
    // rak toko berisi barang (separuh berantakan)
    public void Shelf(double x0, double y0, double x1, double h, double z, double tilt, double full)
    {
        double W = x1 - x0, cx = (x0 + x1) / 2; double k = tilt * Math.PI / 180; Func<double, double, V3> T = (dx, dy) => new V3(cx + dx * Math.Cos(k) - dy * Math.Sin(k), y0 + dx * Math.Sin(k) + dy * Math.Cos(k), z);
        var m = Metal(168, 170, 170); for (int s = -1; s <= 1; s += 2) { var p = T(s * W / 2, h / 2); r.RBox(p.x, p.y, p.z, 0.018, h / 2, 0.12, 0, 0, tilt, m); } { var p = T(0, h / 2); r.RBox(p.x, p.y, p.z - 0.11, W / 2, h / 2, 0.01, 0, 0, tilt, Metal(120, 122, 124)); }
        int rows = (int)Math.Round(h / 0.27); for (int i = 0; i < rows; i++) { double yy = h * i / rows + 0.03; var p = T(0, yy); r.RBox(p.x, p.y, p.z, W / 2, 0.012, 0.13, 0, 0, tilt, m); var pr = Product(); for (double x = -W / 2 + 0.05; x < W / 2 - 0.04; ) { double bw = N(0.045, 0.095), bh = N(0.09, 0.19); if (P(0.16)) pr = Product(); if (P(full)) { var q = T(x + bw / 2, yy + 0.012 + bh / 2); double lean = P(0.15) ? N(-25, 25) : 0; if (P(0.35)) r.Cyl(q.x, q.y - bh / 2, q.z + 0.05, q.x, q.y + bh / 2, q.z + 0.05, bw / 2 * 0.9, pr); else r.RBox(q.x, q.y, q.z + N(0.02, 0.07), bw / 2 * 0.9, bh / 2, 0.04, 0, 0, tilt + lean, pr); } x += bw + 0.008; } }
    }
    public void CeilLamp(double x, double y, double z, double ww, bool on, V3 c, double pw) { r.Box(x - ww / 2, y - 0.05, z - 0.06, x + ww / 2, y, z + 0.06, Plain(190, 190, 186)); if (on) { r.Box(x - ww / 2 + 0.02, y - 0.065, z - 0.045, x + ww / 2 - 0.02, y - 0.05, z + 0.045, Glow(236, 244, 255, 3.2)); r.Light(x, y - 0.12, z + 0.05, c, pw, 3.2); } }

    // ------------------------------------------------------------ puing & benda di trotoar
    public void Rubble(double x0, double x1, double z0, double z1, int n, Mat m)
    { for (int i = 0; i < n; i++) { double s = N(0.02, 0.075) * (P(0.12) ? 1.9 : 1); r.RBox(N(x0, x1), s * 0.6, N(z0, z1), s * N(0.8, 1.5), s * N(0.5, 0.9), s * N(0.6, 1), N(-30, 30), N(0, 180), N(-30, 30), m); } }
    public void GlassBits(double x0, double x1, double z0, double z1, int n) { var g = new Mat { c = new V3(0.50, 0.62, 0.66), dirt = 0, bump = 0, spec = 0.8, thru = true }; for (int i = 0; i < n; i++) r.RBox(N(x0, x1), 0.008, N(z0, z1), N(0.008, 0.03), N(0.006, 0.02), 0.003, 90 + N(-25, 25), N(-25, 25), N(0, 180), g); }
    public void Bag(double x, double z, double s) { var m = Plain(30, 32, 36); m.spec = 0.5; m.bump = 4; r.Ell(x, s * 0.78, z, s, s * 0.85, s * 0.85, m); r.Cone(x, s * 1.5, z, x + 0.02, s * 1.95, z, s * 0.20, s * 0.34, m); }
    public void Crate(double x, double y, double z, double s, double rot) { var m = Plank.Clone(); m.s = 0.7; m.seed = N(0, 30); r.RBox(x, y + s, z, s, s, s, 0, rot, 0, m); }
    public void Drum(double x, double z, double s, Mat m) { r.Cyl(x, 0, z, x, 0.62 * s, z, 0.19 * s, m); for (int i = 0; i < 3; i++) r.Cyl(x, (0.02 + i * 0.28) * s, z, x, (0.05 + i * 0.28) * s, z, 0.20 * s, m); }
    public void Planter(double x, double z, double ww, bool alive) { r.Box(x - ww / 2, 0, z - 0.11, x + ww / 2, 0.26, z + 0.11, Conc(136, 124, 108)); r.Box(x - ww / 2 + 0.02, 0.22, z - 0.09, x + ww / 2 - 0.02, 0.265, z + 0.09, Plain(58, 42, 30)); if (alive) for (double q = x - ww / 2 + 0.1; q < x + ww / 2; q += 0.16) Bush(q, 0.28, z, 0.17, 34); }
    public void Chair(double x, double z, double rot, bool fallen, Mat m) { double b = fallen ? 78 : 0, k = rot * Math.PI / 180; double y = fallen ? 0.12 : 0.30; r.RBox(x, y, z, 0.13, 0.015, 0.13, b, rot, 0, m); if (!fallen) { for (int i = 0; i < 4; i++) { double lx = (i % 2 * 2 - 1) * 0.11, lz = (i / 2 * 2 - 1) * 0.11; double X = x + lx * Math.Cos(k) + lz * Math.Sin(k), Z = z - lx * Math.Sin(k) + lz * Math.Cos(k); r.Cyl(X, 0, Z, X, y, Z, 0.012, Iron); } r.RBox(x - Math.Sin(k) * 0.12, y + 0.18, z - Math.Cos(k) * 0.12, 0.12, 0.09, 0.012, 0, rot, 0, m); } else { r.RBox(x, 0.13, z + 0.15, 0.12, 0.012, 0.10, 10, rot, 0, m); for (int i = 0; i < 2; i++) r.Cyl(x + (i * 2 - 1) * 0.11, 0.02, z, x + (i * 2 - 1) * 0.11, 0.05, z - 0.28, 0.012, Iron); } }
    public void Table(double x, double z, bool fallen, Mat m) { if (!fallen) { r.Cyl(x, 0.46, z, x, 0.49, z, 0.24, m); r.Cyl(x, 0, z, x, 0.46, z, 0.025, Iron); r.Cyl(x, 0, z, x, 0.03, z, 0.14, Iron); } else { r.Cyl(x, 0.22, z, x + 0.02, 0.23, z + 0.03, 0.22, m); r.Cyl(x, 0.22, z, x - 0.26, 0.12, z - 0.18, 0.02, Iron); } }
    public void Extinguish(double x, double y) { r.Cyl(x, y, 0.09, x, y + 0.26, 0.09, 0.055, Plain(190, 30, 24)); r.Ell(x, y + 0.26, 0.09, 0.055, 0.04, 0.055, Plain(190, 30, 24)); r.Cyl(x, y + 0.29, 0.09, x + 0.05, y + 0.32, 0.09, 0.015, Iron); }
    public void Tape(double x0, double y0, double x1, double y1, double z) { double W = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); var t = Draw(W, 0.07, g => { g.FillRectangle(B(228, 182, 30), 0, 0, (float)W, 0.07f); for (double q = 0; q < W; q += 0.62) { Txt(g, "DILARANG MASUK", "Bahnschrift", B(20, 20, 20), q + 0.04, 0.018, 0.5, 0.034); } }); var m = Plain(230, 190, 40); m.tex = t; m.bump = 0; m.dirt = 0.4; r.RBox((x0 + x1) / 2, (y0 + y1) / 2, z, W / 2, 0.035, 0.003, 8, 0, Math.Atan2(y1 - y0, x1 - x0) * 180 / Math.PI, m); }
    // balkon + pagar
    public void Balcony(double x0, double x1, double y, double d, Mat slab, Mat rail) { r.Box(x0, y - 0.08, 0, x1, y, d, slab); for (double x = x0 + 0.03; x <= x1 - 0.02; x += 0.085) r.Box(x - 0.008, y, d - 0.03, x + 0.008, y + 0.42, d - 0.014, rail); r.Box(x0, y + 0.42, d - 0.045, x1, y + 0.455, d, rail); r.Box(x0, y + 0.06, d - 0.035, x1, y + 0.08, d - 0.01, rail); for (double z = 0.03; z < d; z += 0.09) { r.Box(x0, y, z, x0 + 0.014, y + 0.42, z + 0.014, rail); r.Box(x1 - 0.014, y, z, x1, y + 0.42, z + 0.014, rail); } r.Box(x0, y + 0.42, 0, x0 + 0.03, y + 0.455, d, rail); r.Box(x1 - 0.03, y + 0.42, 0, x1, y + 0.455, d, rail); }
    public void Laundry(double x0, double x1, double y, double z) { Wire(x0, y, z, x1, y, z, 0.05, 0.006, Plain(200, 200, 190)); for (double x = x0 + 0.12; x < x1 - 0.14; x += N(0.20, 0.30)) { double ww = N(0.12, 0.2), hh = N(0.18, 0.32); var t = Rag(ww, hh); var m = Product(); m.pat = RT.FAB; r.RExt(x, y - 0.04 - hh / 2, z, ww / 2, hh / 2, 0.008, N(-8, 8), 0, N(-4, 4), t, m); } }
    public void FireEscape(double x0, double x1, int f0, int f1, Mat m)
    {
        for (int f = f0; f <= f1; f++)
        {
            double y = F0 + F1 * (f - 1) + 0.10, d = 0.42; var gr = Draw(x1 - x0, d, 200, g => { using (var p = new Pen(Color.White, 0.016f)) { for (double q = 0; q <= x1 - x0; q += 0.05) g.DrawLine(p, (float)q, 0, (float)q, (float)d); g.DrawRectangle(p, 0.01f, 0.01f, (float)(x1 - x0) - 0.02f, (float)d - 0.02f); } });
            r.RExt((x0 + x1) / 2, y, d / 2, (x1 - x0) / 2, d / 2, 0.012, -90, 0, 0, gr, m); for (double x = x0; x <= x1 + 0.001; x += (x1 - x0) / 10) r.Box(x - 0.007, y, d - 0.015, x + 0.007, y + 0.40, d, m); r.Box(x0 - 0.01, y + 0.39, d - 0.02, x1 + 0.01, y + 0.415, d + 0.005, m); r.Box(x0 - 0.01, y + 0.20, d - 0.015, x1 + 0.01, y + 0.215, d, m); r.Box(x0 - 0.01, y - 0.02, 0, x0 + 0.02, y + 0.01, d, m); r.Box(x1 - 0.02, y - 0.02, 0, x1 + 0.01, y + 0.01, d, m);
            if (f < f1) { double a0 = f % 2 == 0 ? x0 + 0.2 : x1 - 0.2, a1 = f % 2 == 0 ? x1 - 0.3 : x0 + 0.3; for (int s = 0; s < 2; s++) r.Cyl(a0, y, 0.12 + s * 0.16, a1, y + F1, 0.12 + s * 0.16, 0.014, m); for (int i = 1; i < 11; i++) { double t = i / 11.0; r.Box(a0 + (a1 - a0) * t - 0.045, y + F1 * t - 0.006, 0.12, a0 + (a1 - a0) * t + 0.045, y + F1 * t + 0.006, 0.28, m); } }
        }
        double yl = F0 + F1 * (f0 - 1) + 0.1, lx = x1 - 0.28; for (int s = 0; s < 2; s++) r.Cyl(lx + s * 0.18, yl - 1.0, 0.36, lx + s * 0.18, yl, 0.36, 0.012, m); for (double q = yl - 0.95; q < yl; q += 0.12) r.Cyl(lx, q, 0.36, lx + 0.18, q, 0.36, 0.009, m);
    }
    public void Lit(double x, double y, double rr, double g, double b, double rad) { lights.Add(new ShopLight { x = x, y = y, r = rr, g = g, b = b, rad = rad }); }
    // deretan jendela lantai atas
    public void Upper(string kinds, double ww, double hh, double y, int nx, int ny, Mat frame, Mat sill) { for (int f = 1; f < floors; f++) { string k = kinds.Split('/')[(f - 1) % kinds.Split('/').Length]; int n = k.Length; for (int i = 0; i < n; i++) if (k[i] != '.') Window(w * (i + 0.5) / n, F0 + F1 * (f - 1) + y, ww, hh, k[i], frame, sill, nx, ny); } }
    public void Save(string dir, double ppu, int ss, int ao) { double m = 0.45; Flush(); r.Render(System.IO.Path.Combine(dir, name + ".png"), 0, w, -m, L + top, ppu, 0.42, ss, ao, false, 1.0); }
}

// tekstur dengan ambang alpha (untuk jelaga berlapis)
public class RTexThr : RTex { public RTexThr(RTex t, double th) : base(new Bitmap(1, 1)) { w = t.w; h = t.h; px = new float[w * h * 4]; for (int i = 0; i < w * h; i++) px[i * 4 + 3] = t.px[i * 4 + 3] > th ? 1 : 0; } }
public static class StrEx { public static int GetHashCode2(this string s) { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }
