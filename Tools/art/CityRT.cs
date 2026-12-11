// DEAD ZONE - RAY TRACER GEDUNG: model 3D (balok, silinder, elips, bentuk 2D yang diekstrusi) -> gambar fasad / atap beresolusi tinggi
// dengan bayangan lembut, ambient occlusion, cahaya lampu toko, kaca, dan kedalaman. Dipakai CityShops.cs lewat make_buildings.ps1. C# 5.
//   x = kanan, y = ke atas dinding, z = menonjol ke arah kamera (bidang dinding z = 0). 1 unit = 1 sel game.
// Hasil: <nama>.png  = warna, alpha = kedalaman (0 kosong; 0,1..1 = z -0,7..+0,7), <nama>_e.png = cahaya sendiri (lampu, neon, jendela menyala).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public class RTex
{
    public int w, h; public float[] px; // r g b a (linear, a 0..1)
    public RTex(Bitmap b)
    {
        w = b.Width; h = b.Height; px = new float[w * h * 4]; var raw = new byte[w * h * 4];
        var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d.Scan0, raw, 0, raw.Length); b.UnlockBits(d);
        for (int i = 0; i < w * h; i++) { px[i * 4] = (float)RT.Lin(raw[i * 4 + 2]); px[i * 4 + 1] = (float)RT.Lin(raw[i * 4 + 1]); px[i * 4 + 2] = (float)RT.Lin(raw[i * 4]); px[i * 4 + 3] = raw[i * 4 + 3] / 255f; }
    }
    public double A(double u, double v) { int x = (int)(u * w), y = (int)((1 - v) * h); if (x < 0 || y < 0 || x >= w || y >= h) return 0; return px[(y * w + x) * 4 + 3]; }
    public void Get(double u, double v, out V3 c, out double a)
    {
        double X = u * w - 0.5, Y = (1 - v) * h - 0.5; int x0 = (int)Math.Floor(X), y0 = (int)Math.Floor(Y); double fx = X - x0, fy = Y - y0, r = 0, g = 0, b = 0; a = 0;
        for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++)
        {
            int x = Math.Max(0, Math.Min(w - 1, x0 + i)), y = Math.Max(0, Math.Min(h - 1, y0 + j)), k = (y * w + x) * 4; double q = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy) * px[k + 3];
            r += px[k] * q; g += px[k + 1] * q; b += px[k + 2] * q; a += q;
        }
        c = a > 1e-5 ? new V3(r / a, g / a, b / a) : new V3(0, 0, 0);
    }
}

public class Mat
{
    public V3 c, c2; public int pat; public double s = 1, bump = 1, dirt = 0.5, spec, em, opa = 0.25; public bool glass, thru; public RTex tex; public bool texEm; public V3 emc; public double seed;
    public Mat Clone() { return (Mat)MemberwiseClone(); }
    public Mat Em(double e) { var m = Clone(); m.em = e; m.emc = m.c; return m; }
    public Mat Dirt(double d) { var m = Clone(); m.dirt = d; return m; }
    public Mat Col(V3 k) { var m = Clone(); m.c = k; return m; }
    public Mat T(RTex t, bool glow) { var m = Clone(); m.tex = t; m.texEm = glow; return m; }
}

public class RT
{
    public const int PLAIN = 0, BRICK = 1, TILE = 2, CONC = 3, PLAST = 4, WOOD = 5, SHUT = 6, METAL = 7, FAB = 8, STRIPE = 9, KAWARA = 10, CHAR = 11, STONE = 12, GRAVEL = 13, WOODH = 14, TAR = 15, LEAF = 16, SIDING = 17, PANEL = 18;
    const int BOX = 0, CYL = 1, ELL = 2, EXT = 3;
    public static double Lin(double b255) { return Math.Pow(b255 / 255.0, 2.2); }
    public static V3 I(double r, double g, double b) { return new V3(Lin(r), Lin(g), Lin(b)); }
    static double C1(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double a, double b, double v) { v = C1((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    static V3 Mul(V3 a, V3 b) { return new V3(a.x * b.x, a.y * b.y, a.z * b.z); }
    static V3 Mix(V3 a, V3 b, double t) { return a + (b - a) * C1(t); }
    static double Ns(double x, double y, double z) { return BossHD.Ns(x + 200, y + 200, z + 200); }
    static double Fb(double x, double y, double z) { return BossHD.Fb(x + 200, y + 200, z + 200); }
    static double Fr(double v) { return v - Math.Floor(v); }

    class P
    {
        public int t; public V3 c, h, u, v, w; public bool rot; public Mat m; public RTex mask; public double r1; public V3 lo, hi;
        public V3 L(V3 q) { return rot ? new V3(q.Dot(u), q.Dot(v), q.Dot(w)) : q; }
        public V3 W(V3 q) { return rot ? u * q.x + v * q.y + w * q.z : q; }
    }
    struct Nd { public V3 lo, hi; public int a, n; } // n > 0 daun (a = awal), n == 0 cabang (a = anak kiri, a+1 kanan)
    class Lamp { public V3 p, c; public double r; }

    readonly List<P> ps = new List<P>(); readonly List<Lamp> lamps = new List<Lamp>(); P[] pr; Nd[] nd; int nn;
    public double[] hole; // lubang elips (cx, cy, rx, ry): bagian di bawah permukaan hanya terlihat lewat sini
    public bool ground = true; // trotoar menutup cahaya dari bawah (fasad)
    public V3 sun = new V3(-0.55, 0.75, 0.80).N; public double amb = 0.62, key = 0.95;

    // ------------------------------------------------------------ rakit
    static void Axes(double rx, double ry, double rz, out V3 u, out V3 v, out V3 w)
    {
        double k = Math.PI / 180; double cx = Math.Cos(rx * k), sx = Math.Sin(rx * k), cy = Math.Cos(ry * k), sy = Math.Sin(ry * k), cz = Math.Cos(rz * k), sz = Math.Sin(rz * k);
        // R = Rz * Ry * Rx; kolomnya = sumbu lokal di dunia
        u = new V3(cz * cy, sz * cy, -sy); v = new V3(cz * sy * sx - sz * cx, sz * sy * sx + cz * cx, cy * sx); w = new V3(cz * sy * cx + sz * sx, sz * sy * cx - cz * sx, cy * cx);
    }
    P Add(P p)
    {
        V3 e = p.rot ? new V3(Math.Abs(p.u.x) * p.h.x + Math.Abs(p.v.x) * p.h.y + Math.Abs(p.w.x) * p.h.z, Math.Abs(p.u.y) * p.h.x + Math.Abs(p.v.y) * p.h.y + Math.Abs(p.w.y) * p.h.z, Math.Abs(p.u.z) * p.h.x + Math.Abs(p.v.z) * p.h.y + Math.Abs(p.w.z) * p.h.z) : p.h;
        var q = new V3(1e-4, 1e-4, 1e-4); p.lo = p.c - e - q; p.hi = p.c + e + q; ps.Add(p); return p;
    }
    public void Box(double x0, double y0, double z0, double x1, double y1, double z1, Mat m) { if (x1 <= x0 || y1 <= y0 || z1 <= z0) return; Add(new P { t = BOX, c = new V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), h = new V3((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2), m = m }); }
    public void RBox(double x, double y, double z, double hx, double hy, double hz, double rx, double ry, double rz, Mat m) { var p = new P { t = BOX, c = new V3(x, y, z), h = new V3(hx, hy, hz), m = m, rot = true }; Axes(rx, ry, rz, out p.u, out p.v, out p.w); Add(p); }
    public void Cyl(double ax, double ay, double az, double bx, double by, double bz, double r, Mat m) { Cone(ax, ay, az, bx, by, bz, r, r, m); }
    public void Cone(double ax, double ay, double az, double bx, double by, double bz, double r0, double r1, Mat m)
    {
        V3 a = new V3(ax, ay, az), b = new V3(bx, by, bz), d = b - a; double L = d.Len; if (L < 1e-6) return; double R = Math.Max(r0, r1);
        var p = new P { t = CYL, c = (a + b) * 0.5, h = new V3(R, L / 2, R), m = m, rot = true, r1 = r1 / R }; p.v = d.N; p.u = Math.Abs(p.v.y) < 0.95 ? new V3(0, 1, 0).Cross(p.v).N : new V3(1, 0, 0).Cross(p.v).N; p.w = p.u.Cross(p.v); if (r0 < r1) { p.v = p.v * -1; p.u = p.u * -1; p.r1 = r0 / R; }
        Add(p);
    }
    public void Ell(double x, double y, double z, double rx, double ry, double rz, Mat m) { Add(new P { t = ELL, c = new V3(x, y, z), h = new V3(rx, ry, rz), m = m }); }
    public void Ext(double x0, double y0, double z0, double x1, double y1, double z1, RTex mask, Mat m) { Add(new P { t = EXT, c = new V3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), h = new V3((x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2), m = m, mask = mask }); }
    public void RExt(double x, double y, double z, double hx, double hy, double hz, double rx, double ry, double rz, RTex mask, Mat m) { var p = new P { t = EXT, c = new V3(x, y, z), h = new V3(hx, hy, hz), m = m, mask = mask, rot = true }; Axes(rx, ry, rz, out p.u, out p.v, out p.w); Add(p); }
    public void Light(double x, double y, double z, V3 c, double power, double range) { lamps.Add(new Lamp { p = new V3(x, y, z), c = c * (power * (z < 0 ? 2.6 : 1.7)), r = range }); }

    // ------------------------------------------------------------ BVH
    void Build()
    {
        pr = ps.ToArray(); nd = new Nd[Math.Max(1, pr.Length * 2)]; nn = 1; Split(0, 0, pr.Length);
    }
    void Split(int id, int a, int n)
    {
        V3 lo = new V3(1e9, 1e9, 1e9), hi = new V3(-1e9, -1e9, -1e9), cl = lo, ch = hi;
        for (int i = a; i < a + n; i++) { var p = pr[i]; lo = new V3(Math.Min(lo.x, p.lo.x), Math.Min(lo.y, p.lo.y), Math.Min(lo.z, p.lo.z)); hi = new V3(Math.Max(hi.x, p.hi.x), Math.Max(hi.y, p.hi.y), Math.Max(hi.z, p.hi.z)); var c = (p.lo + p.hi) * 0.5; cl = new V3(Math.Min(cl.x, c.x), Math.Min(cl.y, c.y), Math.Min(cl.z, c.z)); ch = new V3(Math.Max(ch.x, c.x), Math.Max(ch.y, c.y), Math.Max(ch.z, c.z)); }
        nd[id].lo = lo; nd[id].hi = hi;
        if (n <= 3) { nd[id].a = a; nd[id].n = n; return; }
        var e = ch - cl; int ax = e.x > e.y && e.x > e.z ? 0 : e.y > e.z ? 1 : 2;
        Array.Sort(pr, a, n, Comparer<P>.Create((p, q) => ax == 0 ? (p.lo.x + p.hi.x).CompareTo(q.lo.x + q.hi.x) : ax == 1 ? (p.lo.y + p.hi.y).CompareTo(q.lo.y + q.hi.y) : (p.lo.z + p.hi.z).CompareTo(q.lo.z + q.hi.z)));
        int l = nn; nn += 2; nd[id].a = l; nd[id].n = 0; int h = n / 2; Split(l, a, h); Split(l + 1, a + h, n - h);
    }
    static bool Slab(ref V3 lo, ref V3 hi, ref V3 o, ref V3 inv, double tm)
    {
        double a = (lo.x - o.x) * inv.x, b = (hi.x - o.x) * inv.x, t0 = a < b ? a : b, t1 = a < b ? b : a;
        a = (lo.y - o.y) * inv.y; b = (hi.y - o.y) * inv.y; if (a > b) { double q = a; a = b; b = q; } if (a > t0) t0 = a; if (b < t1) t1 = b;
        a = (lo.z - o.z) * inv.z; b = (hi.z - o.z) * inv.z; if (a > b) { double q = a; a = b; b = q; } if (a > t0) t0 = a; if (b < t1) t1 = b;
        return t1 >= t0 && t1 > 0 && t0 < tm;
    }
    const double EPS = 1e-5;
    // potong satu bentuk; n = normal lokal
    static bool Hit(P p, V3 o, V3 d, double tm, out double t, out V3 n)
    {
        t = 0; n = new V3(0, 0, 1); V3 q = p.L(o - p.c), e = p.L(d), h = p.h;
        if (p.t == ELL)
        {
            var a = new V3(q.x / h.x, q.y / h.y, q.z / h.z); var b = new V3(e.x / h.x, e.y / h.y, e.z / h.z); double A = b.Dot(b), B = a.Dot(b), C = a.Dot(a) - 1, D = B * B - A * C; if (D < 0) return false;
            t = (-B - Math.Sqrt(D)) / A; if (t < EPS || t >= tm) return false; var s = a + b * t; n = new V3(s.x / h.x, s.y / h.y, s.z / h.z).N; return true;
        }
        if (p.t == CYL)
        {
            double best = 1e30; double k = (p.r1 - 1) * h.x / (2 * h.y), r0 = (h.x + p.r1 * h.x) / 2; // jari-jari = r0 + k*y
            double A = e.x * e.x + e.z * e.z - k * k * e.y * e.y, rr = r0 + k * q.y, B = q.x * e.x + q.z * e.z - k * e.y * rr, C = q.x * q.x + q.z * q.z - rr * rr, D = B * B - A * C;
            if (D > 0 && Math.Abs(A) > 1e-12) { double s = (-B - Math.Sqrt(D)) / A; if (A < 0) s = (-B + Math.Sqrt(D)) / A; double y = q.y + e.y * s; if (s > EPS && Math.Abs(y) <= h.y && r0 + k * y >= 0) { best = s; double X = q.x + e.x * s, Z = q.z + e.z * s; n = new V3(X, -k * (r0 + k * y), Z).N; } }
            if (Math.Abs(e.y) > 1e-12) for (int i = -1; i <= 1; i += 2) { double s = (i * h.y - q.y) / e.y; if (s > EPS && s < best && e.y * i < 0) { double X = q.x + e.x * s, Z = q.z + e.z * s, R = i < 0 ? h.x : h.x * p.r1; if (X * X + Z * Z <= R * R) { best = s; n = new V3(0, i, 0); } } }
            t = best; return best < tm;
        }
        {
            double t0 = -1e30, t1 = 1e30; int ax = 2; double sg = 1;
            for (int i = 0; i < 3; i++)
            {
                double O = i == 0 ? q.x : i == 1 ? q.y : q.z, E = i == 0 ? e.x : i == 1 ? e.y : e.z, Hh = i == 0 ? h.x : i == 1 ? h.y : h.z;
                if (Math.Abs(E) < 1e-12) { if (Math.Abs(O) > Hh) return false; continue; }
                double a = (-Hh - O) / E, b = (Hh - O) / E, s = -1; if (a > b) { double z = a; a = b; b = z; s = 1; } if (a > t0) { t0 = a; ax = i; sg = s; } if (b < t1) t1 = b;
            }
            if (t1 < t0 || t1 < EPS || t0 >= tm) return false;
            if (p.t == BOX) { if (t0 < EPS) return false; t = t0; n = ax == 0 ? new V3(sg, 0, 0) : ax == 1 ? new V3(0, sg, 0) : new V3(0, 0, sg); return true; }
            // bentuk 2D diekstrusi: berjalan menembus kotak sampai mengenai bagian yang terisi
            double L = Math.Max(Math.Abs(e.x) / (2 * h.x) * p.mask.w, Math.Abs(e.y) / (2 * h.y) * p.mask.h), st = L > 1e-9 ? 0.6 / L : 1e9, ts = Math.Max(t0, EPS); if (ts >= t1) return false; bool first = t0 >= EPS;
            for (double s = ts; s <= t1 && s < tm; s += st)
            {
                double X = q.x + e.x * s, Y = q.y + e.y * s;
                if (p.mask.A((X / h.x + 1) / 2, (Y / h.y + 1) / 2) > 0.5)
                {
                    if (first) n = ax == 0 ? new V3(sg, 0, 0) : ax == 1 ? new V3(0, sg, 0) : new V3(0, 0, sg);
                    else { double du = 1.6 / p.mask.w, dv = 1.6 / p.mask.h, U = (X / h.x + 1) / 2, V = (Y / h.y + 1) / 2; n = new V3(p.mask.A(U - du, V) - p.mask.A(U + du, V), p.mask.A(U, V - dv) - p.mask.A(U, V + dv), 0); if (n.Len < 0.1) n = new V3(-e.x, -e.y, 0); n = n.N; }
                    t = s; return true;
                }
                first = false; if (st > 1e8) break;
            }
            return false;
        }
    }
    P Trace(V3 o, V3 d, ref double tm, out V3 n)
    {
        var inv = new V3(1 / (Math.Abs(d.x) < 1e-12 ? 1e-12 : d.x), 1 / (Math.Abs(d.y) < 1e-12 ? 1e-12 : d.y), 1 / (Math.Abs(d.z) < 1e-12 ? 1e-12 : d.z)); P best = null; n = new V3(0, 0, 1);
        var st = new int[64]; int sp = 0; st[sp++] = 0;
        while (sp > 0)
        {
            int i = st[--sp]; if (!Slab(ref nd[i].lo, ref nd[i].hi, ref o, ref inv, tm)) continue;
            if (nd[i].n == 0) { st[sp++] = nd[i].a; st[sp++] = nd[i].a + 1; continue; }
            for (int k = nd[i].a; k < nd[i].a + nd[i].n; k++) { double t; V3 m; if (Hit(pr[k], o, d, tm, out t, out m)) { tm = t; best = pr[k]; n = m; } }
        }
        return best;
    }
    bool Occ(V3 o, V3 d, double tm, int[] st)
    {
        if (ground && d.y < -1e-6) { double g = -o.y / d.y; if (g > 1e-4 && g < tm && o.z + d.z * g > 0) return true; }
        var inv = new V3(1 / (Math.Abs(d.x) < 1e-12 ? 1e-12 : d.x), 1 / (Math.Abs(d.y) < 1e-12 ? 1e-12 : d.y), 1 / (Math.Abs(d.z) < 1e-12 ? 1e-12 : d.z)); int sp = 0; st[sp++] = 0;
        while (sp > 0)
        {
            int i = st[--sp]; if (!Slab(ref nd[i].lo, ref nd[i].hi, ref o, ref inv, tm)) continue;
            if (nd[i].n == 0) { st[sp++] = nd[i].a; st[sp++] = nd[i].a + 1; continue; }
            for (int k = nd[i].a; k < nd[i].a + nd[i].n; k++) { if (pr[k].m.glass || pr[k].m.thru) continue; double t; V3 m; if (Hit(pr[k], o, d, tm, out t, out m)) return true; }
        }
        return false;
    }

    // ------------------------------------------------------------ permukaan
    static double Cell(double x, double y, double s) { return Ns(Math.Floor(x) * 7.31 + s, Math.Floor(y) * 5.17, 3.5 + s); }
    static double Crack(double u, double v, double s) { double a = Fb(u * 1.1 + s, v * 1.1, 4), b = Math.Abs(Fb(u * 1.9 + 5 + a, v * 1.9 + a * 1.4, s) - 0.5); return (1 - Sm(0.004, 0.016, b)) * Sm(0.50, 0.62, Fb(u * 0.55 + 31, v * 0.55, s + 2)); }
    // warna + tinggi permukaan di (u,v) permukaan
    static void Pat(Mat m, double u, double v, double z, bool full, out V3 c, out double h)
    {
        c = m.c; h = 0; double s = m.s, sd = m.seed;
        switch (m.pat)
        {
            case BRICK:
                { double bh = 0.105 * s, bw = 0.27 * s, r = Math.Floor(v / bh), x = u / bw + (Math.Abs(r) % 2) * 0.5, fx = Fr(x) * bw, fy = Fr(v / bh) * bh, e = Math.Min(Math.Min(fx, bw - fx), Math.Min(fy, bh - fy)), g = Sm(0.004, 0.012, e + (Ns(u * 30, v * 30, 1) - 0.5) * 0.006), id = Cell(x, r, sd), chip = Sm(0.88, 0.95, Cell(x, r, sd + 9)); h = g * 0.010 * (1 - chip) + Fb(u * 22, v * 22, 2) * 0.004; if (full) { c = Mix(m.c2, Mul(m.c, new V3(0.70 + id * 0.62, 0.72 + id * 0.55, 0.74 + id * 0.5)), g); c = Mix(c, m.c * 0.35, chip * 0.8); c = c * (0.82 + 0.36 * Fb(u * 14, v * 14, 5)); } break; }
            case TILE:
                { double a = 0.16 * s, fx = Fr(u / a) * a, fy = Fr(v / a) * a, e = Math.Min(Math.Min(fx, a - fx), Math.Min(fy, a - fy)), g = Sm(0.003, 0.008, e), id = Cell(u / a, v / a, sd), gone = Sm(0.90, 0.905, Cell(u / a, v / a, sd + 4)); h = g * 0.006 * (1 - gone); if (full) { c = Mix(m.c2, m.c * (0.86 + id * 0.26), g); c = Mix(c, I(110, 104, 96) * (0.6 + 0.6 * Fb(u * 20, v * 20, 3)), gone); } break; }
            case CONC:
                { double a = 1.1 * s, fx = Fr(u / a) * a, fy = Fr(v / a) * a, e = Math.Min(Math.Min(fx, a - fx), Math.Min(fy, a - fy)), g = Sm(0.004, 0.011, e), n = Fb(u * 5, v * 5, sd), k = Crack(u, v, sd), hole = Sm(0.80, 0.84, Ns(u * 26, v * 26, sd)); h = g * 0.007 - k * 0.012 - hole * 0.006 + Fb(u * 30, v * 30, 1) * 0.003; if (full) { c = m.c * (0.74 + 0.5 * n) * (0.55 + 0.45 * g) * (1 - k * 0.6) * (1 - hole * 0.35); } break; }
            case PLAST:
                { double n = Fb(u * 1.5 + sd, v * 1.5, sd), peel = Sm(0.615, 0.635, n + (Fb(u * 14, v * 14, 2) - 0.5) * 0.10), k = Crack(u, v, sd); h = (1 - peel) * 0.016 + Fb(u * 24, v * 24, 1) * 0.004 - k * 0.010 * (1 - peel); c = m.c; if (full) c = m.c * (0.82 + 0.34 * Fb(u * 4, v * 4, 7)) * (1 - k * 0.55); if (peel > 0.02) { var b = new Mat { c = m.c2, c2 = I(150, 142, 128), pat = BRICK }; V3 bc; double bh2; Pat(b, u, v, z, full, out bc, out bh2); h += bh2 * peel; c = Mix(c, bc, peel); } break; }
            case WOOD: case WOODH:
                { double x = m.pat == WOOD ? u : v, y = m.pat == WOOD ? v : u, a = 0.17 * s, fx = Fr(x / a) * a, e = Math.Min(fx, a - fx), g = Sm(0.002, 0.008, e), id = Cell(x / a, 0, sd), gr = Fb(x * 34 + id * 40, y * 2.6 + id * 20, sd), kn = Sm(0.80, 0.9, Ns(x * 9 + id * 11, y * 3.1, 6)); h = g * 0.009 + gr * 0.006; if (full) { c = m.c * (0.52 + 0.62 * gr + 0.28 * id) * (0.35 + 0.65 * g); c = Mix(c, m.c * 0.25, kn * 0.7); double pe = Sm(0.60, 0.66, Fb(x * 8 + id * 5, y * 1.6, 9)); c = Mix(c, I(112, 100, 86) * (0.5 + 0.7 * gr), pe * 0.5); } break; }
            case SHUT:
                { double a = 0.085 * s, f = Fr(v / a); h = Math.Sin(f * Math.PI) * 0.018; double dn = Fb(u * 1.6, v * 1.2, sd + 3); h += dn * 0.05; double ru = Sm(0.56, 0.72, Fb(u * 5, v * 2.2, sd) + (f < 0.18 ? 0.10 : 0)); if (full) { c = m.c * (0.80 + 0.25 * Math.Sin(f * Math.PI)) * (0.85 + 0.3 * Fb(u * 9, v * 1.5, 4)); c = Mix(c, I(120, 66, 34) * (0.5 + 0.8 * Fb(u * 30, v * 30, 2)), ru * m.dirt * 1.3); } break; }
            case METAL:
                { double ru = Sm(0.54, 0.70, Fb(u * 6 + sd, v * 4, z * 6 + sd)); h = Fb(u * 30, v * 30, z * 20) * 0.003 + ru * 0.003; if (full) { c = m.c * (0.86 + 0.24 * Fb(u * 12, v * 3, 4)); c = Mix(c, I(116, 62, 32) * (0.45 + 0.9 * Fb(u * 34, v * 34, 2)), ru * m.dirt * 1.5); } break; }
            case FAB: case STRIPE:
                { double w = Fb(u * 3.2, v * 2.2, sd); h = w * 0.05 + Fr(u * 60) * 0.0006; c = m.c; if (m.pat == STRIPE) { double f = Fr(u / (0.36 * s)); c = Mix(m.c, m.c2, f > 0.5 ? 1 : 0); } if (full) { c = c * (0.72 + 0.45 * w); double hole = Sm(0.70, 0.74, Fb(u * 4 + 8, v * 4, sd + 5)); c = Mix(c, c * 0.35, hole * m.dirt); } break; }
            case KAWARA:
                { double a = 0.20 * s, b = 0.15 * s, f = Fr(u / a), r = Fr(v / b), id = Cell(u / a, v / b, sd), gone = Sm(0.93, 0.935, Cell(u / a, v / b, sd + 3)); h = (Math.Abs(Math.Sin(f * Math.PI)) * 0.035 + (1 - r) * 0.022) * (1 - gone); if (full) { c = m.c * (0.62 + 0.5 * id) * (0.55 + 0.45 * Sm(0, 0.18, r)); c = Mix(c, I(64, 46, 32), gone); c = Mix(c, I(70, 92, 44), Sm(0.58, 0.72, Fb(u * 4, v * 4, 3)) * 0.6); } break; }
            case CHAR:
                { double n = Fb(u * 6, v * 6, z * 5 + sd), k = Math.Abs(Fb(u * 9 + 3, v * 9, 2) - 0.5); h = Sm(0, 0.10, k) * 0.016 + n * 0.012; if (full) { c = Mix(I(16, 15, 15), I(74, 68, 62), Sm(0.42, 0.78, n) * 0.8) * (0.4 + 0.6 * Sm(0, 0.08, k)); } break; }
            case STONE:
                { double bh = 0.40 * s, bw = 0.86 * s, r = Math.Floor(v / bh), x = u / bw + (Math.Abs(r) % 2) * 0.5, fx = Fr(x) * bw, fy = Fr(v / bh) * bh, e = Math.Min(Math.Min(fx, bw - fx), Math.Min(fy, bh - fy)), g = Sm(0.006, 0.026, e), id = Cell(x, r, sd), k = Crack(u, v, sd); h = g * 0.018 + Fb(u * 16, v * 16, 2) * 0.006 - k * 0.012; if (full) { c = m.c * (0.78 + 0.3 * id) * (0.50 + 0.5 * g) * (0.8 + 0.4 * Fb(u * 7, v * 7, 4)) * (1 - k * 0.5); } break; }
            case GRAVEL:
                { double n = Ns(u * 44, v * 44, sd), n2 = Fb(u * 1.3, v * 1.3, sd); h = n * 0.012; if (full) { c = m.c * (0.45 + 0.75 * n) * (0.62 + 0.7 * n2); } break; }
            case TAR:
                { double a = 1.0 * s, fx = Fr(u / (a * 3)) * a * 3, fy = Fr(v / a) * a, e = Math.Min(fx, fy), g = Sm(0.0, 0.03, e), n = Fb(u * 1.6, v * 1.6, sd), pud = Sm(0.60, 0.66, n); h = g * 0.008 + Ns(u * 60, v * 60, 1) * 0.004 * (1 - pud); if (full) { c = m.c * (0.72 + 0.4 * Fb(u * 9, v * 9, 4)) * (0.72 + 0.28 * g); c = Mix(c, Mix(c, I(70, 74, 60), 0.5), Sm(0.45, 0.7, Fb(u * 2.2 + 9, v * 2.2, 5))); c = c * (1 - pud * 0.45); } break; }
            case LEAF:
                { if (full) c = m.c * (0.6 + 0.8 * Ns(u * 7 + z * 11, v * 7, z * 5)); h = 0; break; }
            case SIDING:
                { double a = 0.14 * s, f = Fr(v / a), id = Cell(0, v / a, sd); h = (1 - f) * 0.022; if (full) { c = m.c * (0.80 + 0.2 * Sm(0, 0.12, f)) * (0.86 + 0.2 * id) * (0.84 + 0.3 * Fb(u * 3, v * 18, 4)); double pe = Sm(0.60, 0.65, Fb(u * 3.4, v * 7, 9 + sd)); c = Mix(c, I(118, 106, 92) * (0.6 + 0.5 * Fb(u * 8, v * 40, 2)), pe * m.dirt); } break; }
            case PANEL:
                { double a = 0.62 * s, b = 0.5 * s, fx = Fr(u / a) * a, fy = Fr(v / b) * b, e = Math.Min(Math.Min(fx, a - fx), Math.Min(fy, b - fy)), g = Sm(0.003, 0.010, e), id = Cell(u / a, v / b, sd), dent = Fb(u * 2.4, v * 2.4, sd + id * 9); h = g * 0.010 + dent * 0.012; if (full) c = m.c * (0.86 + 0.16 * id) * (0.45 + 0.55 * g) * (0.88 + 0.2 * Fb(u * 5, v * 1.2, 4)); break; }
            default:
                { h = Fb(u * 18, v * 18, z * 18) * 0.004; if (full) c = m.c * (0.84 + 0.3 * Fb(u * 5, v * 5, z * 5 + sd)); break; }
        }
    }
    static double Rnd(ref uint s) { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 4294967296.0; }

    // satu sampel: lit = warna terkena cahaya umum, em = cahaya sendiri, z = kedalaman; false = kosong
    bool Shade(V3 o, V3 d, ref uint rs, int nAo, int[] st, out V3 lit, out V3 em, out double depth)
    {
        lit = new V3(0, 0, 0); em = lit; depth = 0; double T = 1;
        for (int pass = 0; pass < 7; pass++)
        {
            double tm = 60; V3 n; var p = Trace(o, d, ref tm, out n); if (p == null) return pass > 0 && T < 0.5;
            V3 w = o + d * tm; V3 q = p.L(w - p.c) + p.c; var m = p.m; // koordinat benda
            if (p.t == CYL) { q = p.L(w - p.c); q = new V3(Math.Atan2(q.x, q.z) * p.h.x + p.c.x, q.y + p.c.y, p.c.z); }
            int ax = p.t == CYL ? 2 : Math.Abs(n.z) >= Math.Abs(n.x) && Math.Abs(n.z) >= Math.Abs(n.y) ? 2 : Math.Abs(n.x) > Math.Abs(n.y) ? 0 : 1;
            double u = ax == 0 ? q.z : q.x, v = ax == 1 ? q.z : q.y, zz = ax == 0 ? q.x : ax == 1 ? q.y : q.z;
            if (m.glass)
            {
                // kaca: pantulan miring samar + noda, lalu tembus
                double fl = Sm(0.50, 0.60, Fr((q.x * 0.8 + q.y * 0.45) * 0.55 + m.seed)) * (1 - Sm(0.72, 0.80, Fr((q.x * 0.8 + q.y * 0.45) * 0.55 + m.seed))), gr = Fb(q.x * 4, q.y * 2, 3); double a = C1(m.opa * (0.45 + 0.9 * gr) + fl * 0.16); V3 N0 = p.W(n); if (Math.Abs(n.z) < 0.5 && p.t == BOX) a = Math.Max(a, 0.6);
                lit = lit + m.c * (T * a * (0.7 + 0.5 * fl)); em = em + m.emc * (m.em * T); T *= 1 - a; if (pass == 0) depth = w.z; o = w + d * 1e-4; continue;
            }
            V3 c; double h0; Pat(m, u, v, zz, true, out c, out h0); double e = 0.006, hu, hv; V3 dc; V3 N = n;
            if (m.bump > 0)
            {
                Pat(m, u + e, v, zz, false, out dc, out hu); Pat(m, u, v + e, zz, false, out dc, out hv); double gu = -(hu - h0) / e * m.bump, gv = -(hv - h0) / e * m.bump; gu = Math.Max(-1.6, Math.Min(1.6, gu)); gv = Math.Max(-1.6, Math.Min(1.6, gv));
                if (p.t == CYL && Math.Abs(n.y) < 0.9) N = (n + new V3(n.z, 0, -n.x) * gu + new V3(0, gv, 0)).N; else N = ax == 2 ? new V3(n.x + gu, n.y + gv, n.z) : ax == 0 ? new V3(n.x, n.y + gv, n.z + gu) : new V3(n.x + gu, n.y, n.z + gv); N = N.N;
            }
            V3 eme = m.em > 0 ? m.emc * m.em : new V3(0, 0, 0);
            if (m.tex != null && (p.t == EXT || n.z > 0.5 || m.thru)) { V3 tc; double ta; var l = p.L(w - p.c); m.tex.Get((l.x / p.h.x + 1) / 2, (l.y / p.h.y + 1) / 2, out tc, out ta); c = Mix(c, tc * (0.86 + 0.28 * Fb(u * 8, v * 8, 1)), ta); if (m.texEm) eme = tc * (ta * m.em); }
            V3 wn = p.W(N).N, gn = p.W(n).N; if (gn.Dot(d) > 0) { gn = gn * -1; wn = wn * -1; }
            // kotoran: noda air vertikal, kaki dinding, lumut
            if (m.dirt > 0)
            {
                double sk = Sm(0.50, 0.80, Fb(w.x * 7 + w.z * 3, w.y * 0.8, 11)) * 0.55, big = Sm(0.48, 0.75, Fb(w.x * 1.3, w.y * 1.3, w.z + 21)) * 0.45, foot = ground ? (1 - Sm(0.0, 0.55, w.y + (Fb(w.x * 3, w.y * 3, 8) - 0.5) * 0.5)) * 0.60 : 0;
                double g = C1((sk + big + foot) * m.dirt); c = Mix(c, Mul(c, new V3(0.34, 0.31, 0.27)), g); if (foot > 0.2) c = Mix(c, I(62, 70, 40), Sm(0.55, 0.75, Fb(w.x * 5, w.y * 5, 6)) * foot * m.dirt * 0.6);
            }
            // cahaya: langit (AO berwarna) + cahaya kunci + lampu
            V3 P0 = w + gn * 1e-3; V3 t1 = Math.Abs(wn.x) < 0.8 ? new V3(1, 0, 0).Cross(wn).N : new V3(0, 1, 0).Cross(wn).N, t2 = wn.Cross(t1); V3 sky = new V3(0, 0, 0); double r0 = Rnd(ref rs);
            for (int i = 0; i < nAo; i++)
            {
                double a = (i + Rnd(ref rs)) / nAo, b = Fr(r0 + i * 0.618034) * Math.PI * 2, r = Math.Sqrt(a), zc = Math.Sqrt(Math.Max(0, 1 - a)); V3 k = (t1 * (Math.Cos(b) * r) + t2 * (Math.Sin(b) * r) + wn * zc).N; if (k.Dot(gn) <= 0.01) continue;
                if (Occ(P0, k, 2.6, st)) { sky = sky + c * 0.10; continue; } // pantulan kasar dari benda sekitar
                double up = C1((ground ? k.y : k.z) * 0.5 + 0.5); sky = sky + Mix(new V3(0.40, 0.36, 0.33), new V3(0.95, 1.02, 1.14), up);
            }
            sky = sky * (amb / nAo); V3 L = new V3(sun.x + (Rnd(ref rs) - 0.5) * 0.16, sun.y + (Rnd(ref rs) - 0.5) * 0.16, sun.z + (Rnd(ref rs) - 0.5) * 0.16).N; double nl = wn.Dot(L), sh = 0;
            if (nl > 0 && gn.Dot(L) > 0) sh = Occ(P0, L, 8, st) ? 0 : nl; V3 kl = new V3(1.0, 0.95, 0.88) * (key * sh); V3 hv2 = (L - d).N; double sp = m.spec > 0 ? Math.Pow(Math.Max(0, wn.Dot(hv2)), 40) * m.spec * (sh > 0 ? 1 : 0.15) : 0;
            V3 C = Mul(c, sky + kl) + new V3(sp, sp, sp); V3 E = eme;
            for (int i = 0; i < lamps.Count; i++)
            {
                var la = lamps[i]; V3 lv = new V3(la.p.x + (Rnd(ref rs) - 0.5) * 0.08, la.p.y + (Rnd(ref rs) - 0.5) * 0.08, la.p.z + (Rnd(ref rs) - 0.5) * 0.08) - P0; double ds = lv.Len; if (ds > la.r) continue; lv = lv * (1 / ds); double q2 = wn.Dot(lv) * 0.85 + 0.15; if (q2 <= 0) continue;
                double fo = 1 - ds / la.r; if (Occ(P0, lv, ds - 0.02, st)) continue; E = E + Mul(c, la.c) * (q2 * fo * fo / (0.12 + ds * ds));
            }
            if (p.t != ELL || true) depth = pass == 0 || T > 0.35 ? w.z : depth;
            lit = lit + C * T; em = em + E * T; return true;
        }
        return true;
    }

    // ------------------------------------------------------------ render: wx lebar, y0..y1 rentang tegak; k = kemiringan pandang (atas benda terlihat bila > 0)
    static double Tone(double v) { v = v < 0 ? 0 : v; return v < 0.6 ? v : 0.6 + 0.4 * (1 - Math.Exp(-(v - 0.6) / 0.4)); }
    static double Enc(double v) { return Math.Pow(Tone(v), 1 / 2.2); }
    public void Render(string path, double x0, double x1, double y0, double y1, double ppu, double k, int ss, int nAo, bool keepEmpty, double emScale)
    {
        Build(); int W = (int)Math.Round((x1 - x0) * ppu), H = (int)Math.Round((y1 - y0) * ppu); var px = new byte[W * H * 4]; int W2 = W / 2, H2 = H / 2; var ea = new double[W2 * H2 * 3]; V3 d = new V3(0, -k, -1).N; bool any = false;
        Parallel.For(0, H, y =>
        {
            var st = new int[64]; uint rs = (uint)(y * 7919 + 1234567); for (int i = 0; i < 8; i++) Rnd(ref rs);
            for (int x = 0; x < W; x++)
            {
                V3 c = new V3(0, 0, 0), e = c; double z = 0; int hit = 0;
                for (int s = 0; s < ss * ss; s++)
                {
                    double X = x0 + (x + (s % ss + Rnd(ref rs)) / ss) / ppu, Y = y1 - (y + (s / ss + Rnd(ref rs)) / ss) / ppu; V3 a, b; double dz;
                    if (Shade(new V3(X, Y + 3 * k, 3), d, ref rs, nAo, st, out a, out b, out dz) && (hole == null || dz > -0.03 || Math.Pow((X - hole[0]) / hole[2], 2) + Math.Pow((Y - hole[1]) / hole[3], 2) < 1)) { c = c + new V3(Tone(a.x), Tone(a.y), Tone(a.z)); e = e + new V3(Tone(b.x), Tone(b.y), Tone(b.z)); z += dz; hit++; }
                }
                int i4 = (y * W + x) * 4;
                if (hit * 2 < ss * ss)
                { // tempat kosong: bayangan benda jatuh ke trotoar / atap (alpha 1..24 = kepekatan)
                    double X = x0 + (x + 0.5) / ppu, Y = y1 - (y + 0.5) / ppu, t = ground ? (k > 0 && Y < 0 ? (Y + 3 * k) / k : -1) : 3; if (t < 0) continue; var g = new V3(X, Y + 3 * k - k * t, 3 - t); g = ground ? new V3(g.x, 0.002, g.z) : new V3(g.x, g.y, 0.002); double oc = 0; const int na = 28;
                    for (int i = 0; i < na; i++) { double a = (i + Rnd(ref rs)) / na, b = i * 2.39996 + x, r = Math.Sqrt(a), zc = Math.Sqrt(1 - a); var q = ground ? new V3(Math.Cos(b) * r, zc, Math.Sin(b) * r) : new V3(Math.Cos(b) * r, Math.Sin(b) * r, zc); if (Occ(g, q, 0.7, st)) oc++; }
                    oc = oc / na * 0.9 + (Occ(g, sun, 4, st) ? 0.35 : 0); if (ground && g.z < 0) oc = 0; px[i4 + 3] = (byte)Math.Min(24, oc * 26); continue;
                } c = c * (1.0 / hit); e = e * (1.0 / hit); z /= hit;
                px[i4] = BossHD.B8(Enc(c.z)); px[i4 + 1] = BossHD.B8(Enc(c.y)); px[i4 + 2] = BossHD.B8(Enc(c.x)); px[i4 + 3] = hit * 2 >= ss * ss ? (byte)Math.Max(26, Math.Min(255, 25.5 + 229.5 * (z + 0.7) / 1.4 + 0.5)) : (byte)0;
                int ex = x / 2, ey = y / 2; if (ex < W2 && ey < H2 && hit * 2 >= ss * ss) lock (ea) { int j = (ey * W2 + ex) * 3; ea[j] += e.x * 0.25; ea[j + 1] += e.y * 0.25; ea[j + 2] += e.z * 0.25; if (e.x + e.y + e.z > 0.02) any = true; }
            }
        });
        BossHD.Save(px, W, H, path);
        if (any)
        {
            var eb = new byte[W2 * H2 * 4]; for (int i = 0; i < W2 * H2; i++) { eb[i * 4] = BossHD.B8(Enc(ea[i * 3 + 2] * emScale)); eb[i * 4 + 1] = BossHD.B8(Enc(ea[i * 3 + 1] * emScale)); eb[i * 4 + 2] = BossHD.B8(Enc(ea[i * 3] * emScale)); eb[i * 4 + 3] = 255; }
            BossHD.Save(eb, W2, H2, path.Substring(0, path.Length - 4) + "_e.png");
        }
    }
}
