// DEAD ZONE - BOSS ZOMBIE HD: raksasa mutan yang dipahat sebagai model 3D (signed distance field) lalu dirender ke strip sprite.
// Kerangka berpose (IK lengan & kaki) -> otot & kulit dilebur halus -> tekstur kulit busuk, otot robek, tulang, inti infeksi ->
// cahaya kunci + rim + bayangan lembut + ambient occlusion. Menghadap kanan, agak ke kamera. C# 5, dipakai make_boss.ps1.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

public struct V3
{
    public double x, y, z;
    public V3(double a, double b, double c) { x = a; y = b; z = c; }
    public static V3 operator +(V3 a, V3 b) { return new V3(a.x + b.x, a.y + b.y, a.z + b.z); }
    public static V3 operator -(V3 a, V3 b) { return new V3(a.x - b.x, a.y - b.y, a.z - b.z); }
    public static V3 operator *(V3 a, double k) { return new V3(a.x * k, a.y * k, a.z * k); }
    public double Dot(V3 b) { return x * b.x + y * b.y + z * b.z; }
    public V3 Cross(V3 b) { return new V3(y * b.z - z * b.y, z * b.x - x * b.z, x * b.y - y * b.x); }
    public double Len { get { return Math.Sqrt(x * x + y * y + z * z); } }
    public V3 N { get { double l = Len; return l < 1e-9 ? new V3(1, 0, 0) : new V3(x / l, y / l, z / l); } }
    public static V3 Lerp(V3 a, V3 b, double t) { return a + (b - a) * t; }
}

// pose satu frame; semua dalam unit game, kaki di y = 0, depan = +x, z+ = sisi dekat kamera
public class BossPose
{
    public V3 pelvis = new V3(-0.25, 1.50, 0);
    public double lean, twist, roll, headPitch, headYaw, jaw = 0.2, breathe, spread = 0.3, power = 1, headRoll;
    public V3 hand0 = new V3(0.35, 0.80, 1.45), hand1 = new V3(1.05, 0.95, -1.15); // 0 = lengan raksasa (dekat), 1 = lengan jauh
    public V3 claw0 = new V3(0.35, -1, 0), claw1 = new V3(0.45, -1, 0);            // arah jari
    public V3 foot0 = new V3(-0.45, 0, 0.55), foot1 = new V3(0.15, 0, -0.50);
    public double toe0, toe1;
}

public static class BossHD
{
    const int SKIN = 0, CLOTH = 1, BONE = 2, CORE = 3, EYE = 4, PUS = 5, GUM = 6, SLIME = 7;
    const double Yaw = 40, Pitch = 9;

    struct Pr
    {
        public double ax, ay, az, bx, by, bz, inv, r0, r1, fl, k; public V3 u, v, w;
        public int mat; public double raw, blood, seed; public bool flat;
    }
    class Grp { public int from, to; public double cx, cy, cz, r; public bool hard; }
    struct Cut { public double x, y, z, r, k; }

    // ------------------------------------------------------------ noise 3D
    static readonly double[] rv = new double[4096]; static readonly int[] pm = new int[8192];
    static BossHD()
    {
        var r = new Random(77); for (int i = 0; i < 4096; i++) { rv[i] = r.NextDouble(); pm[i] = i; }
        for (int i = 4095; i > 0; i--) { int j = r.Next(i + 1), t = pm[i]; pm[i] = pm[j]; pm[j] = t; }
        for (int i = 0; i < 4096; i++) pm[i + 4096] = pm[i];
    }
    static double H(int x, int y, int z) { return rv[pm[pm[pm[x & 4095] + (y & 4095)] + (z & 4095)]]; }
    internal static double Ns(double x, double y, double z)
    {
        int X = (int)Math.Floor(x), Y = (int)Math.Floor(y), Z = (int)Math.Floor(z); x -= X; y -= Y; z -= Z; x = x * x * (3 - 2 * x); y = y * y * (3 - 2 * y); z = z * z * (3 - 2 * z);
        double a = H(X, Y, Z), b = H(X + 1, Y, Z), c = H(X, Y + 1, Z), d = H(X + 1, Y + 1, Z), e = H(X, Y, Z + 1), f = H(X + 1, Y, Z + 1), g = H(X, Y + 1, Z + 1), h = H(X + 1, Y + 1, Z + 1);
        a += (b - a) * x; c += (d - c) * x; e += (f - e) * x; g += (h - g) * x; a += (c - a) * y; e += (g - e) * y; return a + (e - a) * z;
    }
    internal static double Fb(double x, double y, double z) { return Ns(x, y, z) * 0.53 + Ns(x * 2.1 + 9, y * 2.1, z * 2.1) * 0.28 + Ns(x * 4.3, y * 4.3 + 5, z * 4.3) * 0.19; }
    static double C1(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double a, double b, double v) { v = C1((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    static double L(double a, double b, double t) { return a + (b - a) * t; }
    static double Rad(double d) { return d * Math.PI / 180; }

    // ------------------------------------------------------------ rakitan model untuk satu pose
    class Model
    {
        public List<Pr> p = new List<Pr>(); public List<Grp> g = new List<Grp>(); public List<Cut> cuts = new List<Cut>(); public Pr[] P; public Grp[] G; public Cut[] X;
        public V3 core; public double power; Grp cur; double seed; double cy = Math.Cos(Rad(Yaw)), sy = Math.Sin(Rad(Yaw)), cp = Math.Cos(Rad(Pitch)), sp = Math.Sin(Rad(Pitch));
        public V3 View(V3 m) { double X0 = m.x * cy - m.z * sy, Z0 = m.x * sy + m.z * cy; return new V3(X0, m.y * cp - Z0 * sp, m.y * sp + Z0 * cp); }
        public void Group(bool hard) { cur = new Grp { from = p.Count, hard = hard }; g.Add(cur); }
        // ruas dari a ke b; refv = arah acuan tekstur & arah melebar (fl > 1 = lebih lebar ke arah itu)
        public void Cap(V3 a, V3 b, double r0, double r1, int mat, double k, double raw = 0, double blood = 0, double fl = 1, V3? refv = null)
        {
            V3 A = View(a), B = View(b), d = B - A; if (d.Len < 1e-4) { B = A + new V3(0, 1e-3, 0); d = B - A; }
            var rf = View(refv ?? new V3(0, 0, 1)); var w = d.N; var u = (rf - w * rf.Dot(w)); if (u.Len < 0.05) u = new V3(0, 1, 0) - w * w.y; u = u.N; seed += 3.71;
            p.Add(new Pr { ax = A.x, ay = A.y, az = A.z, bx = d.x, by = d.y, bz = d.z, inv = 1 / d.Dot(d), r0 = r0, r1 = r1, fl = fl, flat = Math.Abs(fl - 1) > 0.01, k = k, u = u, v = w.Cross(u), w = w, mat = mat, raw = raw, blood = blood, seed = seed });
            cur.to = p.Count;
        }
        public void Ball(V3 a, double r, int mat, double k, double raw = 0, double blood = 0) { Cap(a, a + new V3(0, 0.002, 0), r, r, mat, k, raw, blood); }
        public void Carve(V3 a, double r, double k) { var A = View(a); cuts.Add(new Cut { x = A.x, y = A.y, z = A.z, r = r, k = k }); }
        public void Done()
        {
            P = p.ToArray(); X = cuts.ToArray(); var q = new List<Grp>();
            foreach (var gr in g)
            {
                if (gr.to <= gr.from) continue; double x0 = 1e9, y0 = 1e9, z0 = 1e9, x1 = -1e9, y1 = -1e9, z1 = -1e9;
                for (int i = gr.from; i < gr.to; i++) for (int e = 0; e < 2; e++)
                    { var c = P[i]; double x = c.ax + e * c.bx, y = c.ay + e * c.by, z = c.az + e * c.bz, r = Math.Max(c.r0, c.r1) * Math.Max(1, c.fl); x0 = Math.Min(x0, x - r); x1 = Math.Max(x1, x + r); y0 = Math.Min(y0, y - r); y1 = Math.Max(y1, y + r); z0 = Math.Min(z0, z - r); z1 = Math.Max(z1, z + r); }
                gr.cx = (x0 + x1) / 2; gr.cy = (y0 + y1) / 2; gr.cz = (z0 + z1) / 2; double R = 0;
                for (int i = gr.from; i < gr.to; i++) for (int e = 0; e < 2; e++)
                    { var c = P[i]; double x = c.ax + e * c.bx - gr.cx, y = c.ay + e * c.by - gr.cy, z = c.az + e * c.bz - gr.cz; R = Math.Max(R, Math.Sqrt(x * x + y * y + z * z) + Math.Max(c.r0, c.r1) * Math.Max(1, c.fl)); }
                gr.r = R; q.Add(gr);
            }
            G = q.ToArray();
        }

        double One(int i, double x, double y, double z)
        {
            double px = x - P[i].ax, py = y - P[i].ay, pz = z - P[i].az, h = (px * P[i].bx + py * P[i].by + pz * P[i].bz) * P[i].inv; h = h < 0 ? 0 : h > 1 ? 1 : h;
            px -= P[i].bx * h; py -= P[i].by * h; pz -= P[i].bz * h; double r = P[i].r0 + (P[i].r1 - P[i].r0) * h;
            if (P[i].flat) { double f = P[i].fl, q = (px * P[i].u.x + py * P[i].u.y + pz * P[i].u.z) * (1 - 1 / f); px -= P[i].u.x * q; py -= P[i].u.y * q; pz -= P[i].u.z * q; }
            return Math.Sqrt(px * px + py * py + pz * pz) - r;
        }
        public double Map(double x, double y, double z)
        {
            double fl = 1e9, hd = 1e9;
            for (int q = 0; q < G.Length; q++)
            {
                var gr = G[q]; double dx = x - gr.cx, dy = y - gr.cy, dz = z - gr.cz, bd = Math.Sqrt(dx * dx + dy * dy + dz * dz) - gr.r;
                if (gr.hard) { if (bd > hd || bd > 0.25 && bd > fl) continue; for (int i = gr.from; i < gr.to; i++) { double d = One(i, x, y, z); if (d < hd) hd = d; } }
                else
                {
                    if (bd > fl + 0.3) continue; if (bd > 1.2) { if (bd < fl) fl = bd; continue; }
                    for (int i = gr.from; i < gr.to; i++) { double d = One(i, x, y, z), k = P[i].k, h = k - Math.Abs(d - fl); fl = Math.Min(fl, d); if (h > 0) fl -= h * h / (4 * k); }
                }
            }
            for (int i = 0; i < X.Length; i++) { double dx = x - X[i].x, dy = y - X[i].y, dz = z - X[i].z, d = X[i].r - Math.Sqrt(dx * dx + dy * dy + dz * dz), k = X[i].k, h = k - Math.Abs(d - fl); fl = Math.Max(fl, d); if (h > 0) fl += h * h / (4 * k); }
            return fl < hd ? fl : hd;
        }
        // dua ruas terdekat (untuk tekstur) dan apakah titik di dalam rongga
        public void Near(double x, double y, double z, out int i1, out int i2, out double w1)
        {
            double d1 = 1e9, d2 = 1e9; i1 = i2 = 0; double hb = 1e9; int hi = -1;
            foreach (var gr in G)
                for (int i = gr.from; i < gr.to; i++) { double d = One(i, x, y, z); if (gr.hard) { if (d < hb) { hb = d; hi = i; } continue; } if (d < d1) { d2 = d1; i2 = i1; d1 = d; i1 = i; } else if (d < d2) { d2 = d; i2 = i; } }
            if (hi >= 0 && hb < 0.012) { i1 = i2 = hi; w1 = 1; return; }
            w1 = C1(0.5 + 0.5 * (d2 - d1) / 0.12);
        }
    }

    internal static V3 Rot(V3 p, double lean, double twist, double roll) // lean: membungkuk ke depan; twist: memutar badan; roll: miring ke sisi
    {
        double c = Math.Cos(Rad(roll)), s = Math.Sin(Rad(roll)); p = new V3(p.x, p.y * c - p.z * s, p.y * s + p.z * c);
        c = Math.Cos(Rad(lean)); s = Math.Sin(Rad(lean)); p = new V3(p.x * c + p.y * s, -p.x * s + p.y * c, p.z);
        c = Math.Cos(Rad(twist)); s = Math.Sin(Rad(twist)); return new V3(p.x * c - p.z * s, p.y, p.x * s + p.z * c);
    }
    internal static V3 Ik(V3 a, ref V3 b, double l0, double l1, V3 pole)
    {
        var d = b - a; double n = d.Len, mx = (l0 + l1) * 0.992; if (n > mx) { b = a + d * (mx / n); d = b - a; n = mx; } n = Math.Max(n, Math.Abs(l0 - l1) + 0.02);
        double t = (l0 * l0 - l1 * l1 + n * n) / (2 * n), h = Math.Sqrt(Math.Max(0, l0 * l0 - t * t)); var w = d.N; var q = (pole - w * pole.Dot(w)).N; return a + w * t + q * h;
    }

    static Model Build(BossPose o)
    {
        var m = new Model { power = o.power }; var P = o.pelvis; double br = o.breathe;
        Func<V3, V3> lo = l => P + Rot(l, o.lean * 0.35, o.twist * 0.3, o.roll * 0.5);
        var wl = new V3(0.06, 0.48, 0); var W = lo(wl); Func<V3, V3> up = l => W + Rot(l - wl, o.lean, o.twist, o.roll); Func<V3, V3> ud = l => Rot(l, o.lean, o.twist, o.roll);
        var zz = ud(new V3(0, 0, 1));

        // ---- badan
        m.Group(false);
        m.Cap(up(new V3(0.12, 0.78, 0)), up(new V3(0.20 + br * 0.5, 1.36 + br, 0)), 0.60 + br * 0.4, 0.66 + br * 0.5, SKIN, 0.22, 0.45, 0.35, 1.28, zz);
        m.Cap(lo(new V3(0.0, 0.02, 0)), up(new V3(0.08, 0.66, 0)), 0.44, 0.50, SKIN, 0.22, 0.55, 0.25, 1.18, zz);
        m.Cap(up(new V3(-0.30, 1.15, 0)), up(new V3(-0.16, 1.72, 0)), 0.54, 0.50, SKIN, 0.25, 0.35, 0, 1.35, zz);
        foreach (int s in new[] { 1, -1 })
        {
            double big = s > 0 ? 1.12 : 0.94;
            m.Cap(up(new V3(-0.10, 1.80, s * 0.20)), up(new V3(0.14, 1.66 + br, s * 0.92)), 0.32, 0.33 * big, SKIN, 0.18, 0.4);           // trapezius
            m.Cap(up(new V3(0.66, 1.16 + br, s * 0.20)), up(new V3(0.44, 1.42 + br, s * 0.78)), 0.20, 0.27, SKIN, 0.10, s > 0 ? 0.75 : 0.3, 0.45); // dada
            m.Cap(up(new V3(-0.14, 0.72, s * 0.46)), up(new V3(-0.06, 1.34, s * 0.84)), 0.22, 0.36, SKIN, 0.16, 0.3);                                // lat
            for (int i = 0; i < 3; i++) m.Cap(up(new V3(0.44 - i * 0.02, 0.30 + i * 0.19, s * 0.09)), up(new V3(0.40 - i * 0.02, 0.31 + i * 0.19, s * 0.26)), 0.115, 0.10, SKIN, 0.05, 0.8, 0.4); // perut kering berotot
        }
        m.Cap(up(new V3(0.18, 1.64, 0)), up(new V3(0.74, 1.74, 0)), 0.36, 0.25, SKIN, 0.14, 0.75, 0.3, 1.1, zz);
        foreach (int s in new[] { 1, -1 }) m.Cap(up(new V3(0.30, 1.50, s * 0.22)), up(new V3(0.80, 1.78, s * 0.14)), 0.085, 0.06, SKIN, 0.05, 1, 0.3); // urat leher
        m.Cap(P + new V3(0, 0, -0.26), P + new V3(0, 0, 0.26), 0.43, 0.43, CLOTH, 0.14);

        // ---- rongga dada terbuka: inti infeksi di balik rusuk
        var cc = up(new V3(0.80, 0.98, 0.20)); m.Carve(cc, 0.40, 0.05); m.Carve(up(new V3(0.72, 0.66, 0.28)), 0.26, 0.05); m.core = m.View(up(new V3(0.62, 0.94, 0.20)));
        m.Group(true);
        m.Ball(up(new V3(0.40, 0.96, 0.16)), 0.285 + br * 0.5, CORE, 0.05); m.Ball(up(new V3(0.50, 0.76, 0.24)), 0.15, CORE, 0.05); m.Ball(up(new V3(0.54, 1.10, 0.02)), 0.13 + br * 0.4, CORE, 0.05);
        for (int i = 0; i < 5; i++)
        {
            V3 q = new V3(); double y = 0.62 + i * 0.165;
            for (int j = 0; j <= 6; j++)
            {
                double a = Rad(-34 + j * 18.5), bul = 1 + br * 0.5; if (i == 2 && j == 3) { q = new V3(); continue; } // satu rusuk patah
                var c = up(new V3(0.14 + 0.68 * Math.Cos(a) * bul * (1 - 0.06 * Math.Abs(i - 2.5)), y - 0.09 * Math.Cos(a) + 0.06 * Math.Sin(a), 0.10 + 0.80 * Math.Sin(a)));
                if (q.Len > 0) m.Cap(q, c, 0.046, 0.044 - (j == 6 ? 0.012 : 0), BONE, 0.02, 0, 0.5); q = c;
            }
        }
        m.Cap(up(new V3(0.80, 1.42, -0.06)), up(new V3(0.80, 1.06, -0.06)), 0.06, 0.05, BONE, 0.02, 0, 0.6);

        // ---- duri tulang belakang
        for (int i = 0; i < 7; i++)
        {
            double t = i / 6.0, ang = Rad(L(62, 188, t)); var b0 = new V3(-0.20 + 0.62 * Math.Cos(ang) * 0.95, 1.42 + 0.74 * Math.Sin(ang), 0); double ln = 0.30 + 0.34 * Math.Sin(Math.PI * (0.15 + t * 0.75));
            var dr = new V3(Math.Cos(ang) * 0.8 - 0.35, Math.Sin(ang) + 0.05, 0).N; var t1 = b0 + dr * (ln * 0.6); var t2 = t1 + (dr + new V3(-0.45, 0.10, 0)).N * (ln * 0.55);
            m.Cap(up(b0 - dr * 0.1), up(t1), 0.105, 0.066, BONE, 0.02, 0, 0.35); m.Cap(up(t1), up(t2), 0.064, 0.008, BONE, 0.02, 0, 0.1);
            if (i > 0 && i < 6) foreach (int s in new[] { 1, -1 }) { var c0 = new V3(b0.x * 0.9, b0.y - 0.05, s * 0.34); var cd = (dr + new V3(0, 0, s * 0.6)).N; m.Cap(up(c0 - cd * 0.08), up(c0 + cd * ln * 0.6), 0.07, 0.008, BONE, 0.02, 0, 0.3); }
        }

        // ---- kepala: tengkorak separuh telanjang, rahang menganga
        const double HS = 1.42; var ho = up(new V3(0.94, 1.80, 0)); double lv = o.lean * 0.30 + o.headPitch; Func<V3, V3> hp = l => ho + Rot(l * HS, lv, o.twist * 0.6 + o.headYaw, o.roll * 0.4 + o.headRoll);
        double ja = Rad(6 + o.jaw * 40); var hg = new V3(0.02, -0.08, 0); Func<V3, V3> jw = l => { var r = l - hg; return hp(hg + new V3(r.x * Math.Cos(ja) + r.y * Math.Sin(ja), -r.x * Math.Sin(ja) + r.y * Math.Cos(ja), r.z)); };
        var hz = hp(new V3(0, 0, 1)) - ho;
        m.Group(false);
        m.Cap(hp(new V3(-0.12, 0.11, 0)), hp(new V3(0.10, 0.13, 0)), 0.27 * HS, 0.255 * HS, SKIN, 0.10, 0.5, 0.2, 0.88, hz);
        m.Cap(hp(new V3(0.275, 0.125, -0.13)), hp(new V3(0.275, 0.125, 0.13)), 0.075 * HS, 0.075 * HS, SKIN, 0.06, 0.3);
        m.Cap(hp(new V3(0.16, -0.05, 0)), hp(new V3(0.335, -0.065, 0)), 0.165 * HS, 0.12 * HS, SKIN, 0.06, 0.85, 0.5);
        foreach (int s in new[] { 1, -1 })
        {
            m.Cap(hp(new V3(0.12, -0.02, s * 0.185)), hp(new V3(0.29, -0.055, s * 0.135)), 0.072 * HS, 0.06 * HS, SKIN, 0.04, 0.4, 0.2);
            m.Cap(jw(new V3(0.0, -0.10, s * 0.18)), jw(new V3(0.35, -0.225, s * 0.085)), 0.066 * HS, 0.058 * HS, SKIN, 0.03, 0.8, 0.5);
            m.Cap(hp(new V3(0.06, 0.0, s * 0.20)), jw(new V3(0.10, -0.14, s * 0.175)), 0.045 * HS, 0.035 * HS, SKIN, 0.05, 1, 0.5); // otot rahang teregang
        }
        m.Cap(jw(new V3(0.355, -0.23, -0.07)), jw(new V3(0.355, -0.23, 0.07)), 0.066 * HS, 0.066 * HS, SKIN, 0.03, 0.8, 0.6);
        m.Cap(jw(new V3(0.02, -0.17, 0)), jw(new V3(0.27, -0.185, 0)), 0.075 * HS, 0.05 * HS, GUM, 0.02, 1, 0.4, 1.3, hz); // lidah
        foreach (int s in new[] { 1, -1 }) m.Carve(hp(new V3(0.338, 0.030, s * 0.118)), 0.092 * HS, 0.02);
        m.Carve(hp(new V3(0.465, -0.005, 0.0)), 0.045 * HS, 0.02); m.Carve(hp(new V3(0.28, -0.165, 0)), 0.07 * HS, 0.04);
        m.Group(true);
        foreach (int s in new[] { 1, -1 }) m.Ball(hp(new V3(0.288, 0.030, s * 0.112)), 0.041 * HS, EYE, 0.01);
        for (int i = -5; i <= 5; i++)
        {
            double q = i / 5.0, x = 0.425 - 0.17 * q * q, z = q * 0.135, ln = (i % 2 == 0 ? 0.085 : 0.055) * (Math.Abs(i) == 2 ? 1.45 : 1);
            m.Cap(hp(new V3(x, -0.125, z)), hp(new V3(x + 0.012, -0.135 - ln, z)), 0.021 * HS, 0.004, BONE, 0.005, 0, 0.45);
            double x2 = 0.395 - 0.17 * q * q, l2 = (i % 2 != 0 ? 0.080 : 0.052) * (Math.Abs(i) == 3 ? 1.4 : 1); m.Cap(jw(new V3(x2, -0.185, z * 0.86)), jw(new V3(x2 + 0.02, -0.165 + l2, z * 0.88)), 0.020 * HS, 0.004, BONE, 0.005, 0, 0.45);
        }
        for (int i = 0; i < 3; i++) // liur asam menetes
        {
            var a = jw(new V3(0.37 - i * 0.07, -0.24, (i - 1) * 0.075)); double ln = 0.16 + 0.17 * ((i * 7 + 3) % 5) / 5.0 + 0.10 * o.jaw; m.Cap(a, a + new V3(-0.02, -ln, 0), 0.013, 0.005, SLIME, 0.01); m.Ball(a + new V3(-0.02, -ln, 0), 0.014, SLIME, 0.01);
        }

        // ---- lengan: yang dekat membengkak raksasa bercakar tulang, yang jauh panjang & kurus
        for (int n = 0; n < 2; n++)
        {
            int s = n == 0 ? 1 : -1; double q = n == 0 ? 1.0 : 0.76; var sh = up(new V3(0.18, 1.50 + br, s * 1.06)); var hd = n == 0 ? o.hand0 : o.hand1; double l0 = n == 0 ? 1.12 : 1.16, l1 = n == 0 ? 1.10 : 1.16;
            var el = Ik(sh, ref hd, l0, l1, new V3(-0.9, 0.15, s * 0.75)); var fw = (hd - el).N; var uw = (el - sh).N; var sd = uw.Cross(fw); sd = sd.Len < 0.05 ? new V3(0, 0, s) : sd.N; var bk = sd.Cross(uw).N;
            m.Group(false);
            m.Cap(sh, V3.Lerp(sh, el, 0.35), 0.47 * q, 0.40 * q, SKIN, 0.20, n == 0 ? 0.35 : 0.5);
            m.Cap(V3.Lerp(sh, el, 0.2), el, 0.36 * q, 0.27 * q, SKIN, 0.12, 0.5);
            m.Cap(V3.Lerp(sh, el, 0.30) + bk * (0.13 * q), V3.Lerp(sh, el, 0.75) + bk * (0.11 * q), 0.25 * q, 0.18 * q, SKIN, 0.07, 0.75, 0.2);
            m.Cap(V3.Lerp(sh, el, 0.25) - bk * (0.14 * q), V3.Lerp(sh, el, 0.80) - bk * (0.12 * q), 0.25 * q, 0.17 * q, SKIN, 0.07, 0.3);
            var mid = V3.Lerp(el, hd, 0.38); double fat = n == 0 ? 1.18 : 0.9;
            m.Cap(el, mid, 0.27 * q, 0.35 * q * fat, SKIN, 0.12, 0.55, 0.2); m.Cap(mid, hd, 0.34 * q * fat, 0.21 * q, SKIN, 0.10, 0.6, 0.5);
            m.Cap(V3.Lerp(el, hd, 0.12) + sd * (0.12 * q), V3.Lerp(el, hd, 0.75) + sd * (0.10 * q), 0.20 * q, 0.11 * q, SKIN, 0.05, 0.9, 0.5); // otot lengan bawah terkelupas
            var cd = (n == 0 ? o.claw0 : o.claw1).N; var pl = hd + cd * (0.20 * q); var ac = (new V3(0, 0, s) - cd * cd.z * s); ac = ac.Len < 0.1 ? new V3(1, 0, 0) : ac.N; var fwd = ac.Cross(cd) * (double)(s);
            m.Cap(hd, pl, 0.23 * q, 0.24 * q, SKIN, 0.08, 0.6, 0.7, 1.25, ac);
            for (int f = 0; f < 4; f++)
            {
                double a = (f - 1.5) * (0.20 + 0.16 * o.spread), crv = 0.35 - 0.3 * o.spread; var d0 = (cd + ac * a).N; var d1 = (d0 + fwd * crv).N; var d2 = (d1 + fwd * (crv + 0.25)).N; double fs = f == 3 ? 0.8 : 1;
                var k0 = pl + ac * ((f - 1.5) * 0.135 * q) + cd * (0.10 * q); var k1 = k0 + d0 * (0.21 * q * fs); var k2 = k1 + d1 * (0.16 * q * fs); var k3 = k2 + d1 * (0.24 * q * fs); var k4 = k3 + d2 * (0.26 * q * fs);
                m.Cap(k0, k1, 0.105 * q, 0.088 * q, SKIN, 0.04, 0.5, 0.8); m.Cap(k1, k2, 0.088 * q, 0.07 * q, SKIN, 0.03, 0.5, 0.9);
                m.Group(true); m.Cap(k2 - d1 * 0.03, k3, 0.066 * q, 0.047 * q, BONE, 0.01, 0, 0.75); m.Cap(k3, k4, 0.047 * q, 0.005, BONE, 0.01, 0, 1.0); m.Group(false);
            }
            { var th = (cd * 0.6 + fwd * 0.9 - ac * 0.2).N; var k0 = hd + cd * (0.08 * q) + fwd * (0.14 * q); var k1 = k0 + th * (0.22 * q); var k2 = k1 + (th + cd * 0.6).N * (0.30 * q); m.Cap(k0, k1, 0.10 * q, 0.08 * q, SKIN, 0.05, 0.5, 0.7); m.Group(true); m.Cap(k1, k2, 0.058 * q, 0.005, BONE, 0.01, 0, 0.9); }
            // duri siku & lengan
            var eo = (uw - fw).N; m.Cap(el - eo * 0.05, el + eo * (0.42 * q), 0.11 * q, 0.006, BONE, 0.02, 0, 0.3);
            for (int i = 0; i < 3; i++) { var b0 = V3.Lerp(el, hd, 0.22 + i * 0.2) - (eo * -0.2 + sd * -0.1) * q; var dr = (eo - fw * 0.5).N; m.Cap(b0, b0 + dr * ((0.36 - i * 0.07) * q), 0.06 * q, 0.005, BONE, 0.02, 0, 0.3); }
            if (n == 0) for (int i = 0; i < 4; i++) { double a = Rad(-20 + i * 42); var b0 = sh + ud(new V3(Math.Cos(a) * -0.25, 0.36, 0.22 * Math.Sin(a) + 0.05)); var dr = ud(new V3(Math.Cos(a) * -0.5, 1, Math.Sin(a) * 0.45)).N; m.Cap(b0 - dr * 0.12, b0 + dr * (0.20 + 0.16 * Math.Abs(Math.Sin(i * 2.2 + 1))), 0.088, 0.006, BONE, 0.02, 0, 0.3); }
        }

        // ---- bisul asam menyala di bahu, punuk, dan lengan
        m.Group(true);
        double[,] pu = { { 0.46, 1.62, 1.12, 0.12 }, { 0.36, 1.84, 0.92, 0.09 }, { 0.54, 1.46, 1.26, 0.085 }, { 0.22, 1.90, 0.62, 0.13 }, { 0.34, 1.98, 0.42, 0.08 }, { 0.02, 2.02, 0.74, 0.10 }, { 0.40, 1.34, 1.42, 0.07 }, { -0.28, 1.86, 0.80, 0.11 }, { 0.36, 1.86, -0.62, 0.10 }, { 0.46, 1.70, -0.90, 0.08 }, { 0.48, 0.50, 0.40, 0.07 }, { 0.40, 0.38, 0.48, 0.055 } };
        for (int i = 0; i < 12; i++) m.Ball(up(new V3(pu[i, 0], pu[i, 1], pu[i, 2])), pu[i, 3] * (1 + br * 1.5 * Math.Sin(i * 2.1)), PUS, 0.02);

        // ---- kaki
        for (int n = 0; n < 2; n++)
        {
            int s = n == 0 ? 1 : -1; var hip = P + Rot(new V3(0, -0.10, s * 0.36), 0, o.twist * 0.3, 0); var ft = n == 0 ? o.foot0 : o.foot1; double te = Rad(n == 0 ? o.toe0 : o.toe1); var an = ft + new V3(-0.06 - 0.10 * Math.Sin(te), 0.24 + 0.34 * Math.Sin(te), 0); var kn = Ik(hip, ref an, 0.78, 0.76, new V3(1, 0.1, s * 0.35));
            m.Group(false); m.Cap(hip, V3.Lerp(hip, kn, 0.5), 0.40, 0.36, CLOTH, 0.14); m.Cap(V3.Lerp(hip, kn, 0.5), kn, 0.36, 0.255, CLOTH, 0.12); m.Ball(kn + new V3(0.06, 0, 0), 0.20, SKIN, 0.10, 0.5, 0.4);
            var cf = V3.Lerp(kn, an, 0.35) + new V3(-0.09, 0, 0); m.Cap(kn, an, 0.23, 0.135, SKIN, 0.10, 0.45, 0.2); m.Cap(cf + new V3(0, 0.14, 0), cf - new V3(0, 0.16, 0), 0.17, 0.14, SKIN, 0.10, 0.6);
            var td = new V3(Math.Cos(te), -Math.Sin(te), 0); var bl = an + td * 0.28 + new V3(0, -0.12 - 0.02, 0); m.Cap(an + new V3(-0.10, -0.10, 0), bl, 0.145, 0.125, SKIN, 0.08, 0.35, 0.2, 1.25);
            for (int f = 0; f < 3; f++) { var d0 = (td + new V3(0, 0, (f - 1) * 0.32)).N; var k0 = bl + new V3(0, 0, (f - 1) * 0.115); var k1 = k0 + d0 * 0.19 + new V3(0, -0.02, 0); m.Cap(k0, k1, 0.092, 0.07, SKIN, 0.04, 0.4, 0.3); m.Group(true); m.Cap(k1, k1 + d0 * 0.18 + new V3(0, -0.035, 0), 0.052, 0.006, BONE, 0.01, 0, 0.5); m.Group(false); }
        }
        m.Done(); return m;
    }

    // ------------------------------------------------------------ tekstur & cahaya
    static void Local(ref Pr q, double x, double y, double z, out double a, out double b, out double c)
    { double px = x - q.ax, py = y - q.ay, pz = z - q.az; a = px * q.u.x + py * q.u.y + pz * q.u.z + q.seed; b = px * q.v.x + py * q.v.y + pz * q.v.z + q.seed * 1.7; c = px * q.w.x + py * q.w.y + pz * q.w.z; }
    static double Raw(ref Pr q, double a, double b, double c) { if (q.mat != SKIN) return 0; double n = Fb(a * 2.3, b * 2.3, c * 2.0); return Sm(0.80 - q.raw * 0.46, 0.87 - q.raw * 0.46, n); }
    static double Bump(ref Pr q, double x, double y, double z)
    {
        double a, b, c; Local(ref q, x, y, z, out a, out b, out c);
        switch (q.mat)
        {
            case CLOTH: return Fb(a * 5, b * 5, c * 2.2) * 1.5 + Ns(a * 38, b * 38, c * 38) * 0.14;
            case BONE: return Fb(a * 16, b * 16, c * 4) * 0.55;
            case CORE: return Fb(a * 8, b * 8, c * 8) * 2.0;
            case PUS: case EYE: case SLIME: return Fb(a * 9, b * 9, c * 9) * 0.15;
            case GUM: return Fb(a * 14, b * 14, c * 7) * 0.7;
        }
        double r = Raw(ref q, a, b, c), sk = Fb(a * 5.5, b * 5.5, c * 5.5) * 1.15 + Ns(a * 21, b * 21, c * 21) * 0.34 + Ns(a * 44, b * 44, c * 44) * 0.12, vn = Math.Abs(Fb(a * 3.1 + 40, b * 3.1, c * 3.1) - 0.5); sk += 0.34 * (1 - Sm(0, 0.05, vn));
        double st = Ns(a * 30 + Ns(c * 5, a * 3, 1) * 2.2, b * 30, c * 3.2) * 1.0 + Fb(a * 8, b * 8, c * 4) * 0.8; return L(sk, st - 0.55, r);
    }
    static double[] Albedo(ref Pr q, double x, double y, double z, out double gloss, out double em, out double sss)
    {
        double a, b, c; Local(ref q, x, y, z, out a, out b, out c); double n1 = Fb(a * 2.6 + 11, b * 2.6, c * 2.6), n2 = Fb(a * 7 + 3, b * 7, c * 7), n3 = Ns(a * 26, b * 26, c * 26); em = 0; sss = 0.35; double R, G, B;
        double bl = Sm(0.74 - q.blood * 0.34, 0.86 - q.blood * 0.30, Fb(a * 3.4 + 70, b * 3.4, c * 1.9));
        switch (q.mat)
        {
            case CLOTH:
                { double t = Sm(0.35, 0.7, n2); R = L(58, 92, t); G = L(60, 88, t); B = L(52, 70, t); gloss = 0.05; double cam = Sm(0.50, 0.54, n1); R = L(R, R * 0.58, cam); G = L(G, G * 0.62, cam); B = L(B, B * 0.62, cam); double bs = Sm(0.55, 0.75, Fb(a * 2.1 + 31, b * 2.1, c * 2.1)); R = L(R, 64, bs * 0.8); G = L(G, 18, bs * 0.8); B = L(B, 16, bs * 0.8); sss = 0; return new[] { R, G, B }; }
            case BONE:
                { double t = Sm(0.3, 0.75, n2); R = L(168, 226, t); G = L(146, 208, t); B = L(106, 168, t); double cr = Math.Abs(Fb(a * 12, b * 12, c * 4) - 0.5); double k = 1 - Sm(0, 0.04, cr); R *= 1 - 0.35 * k; G *= 1 - 0.4 * k; B *= 1 - 0.42 * k; R = L(R, 84, bl * 0.8); G = L(G, 12, bl * 0.85); B = L(B, 10, bl * 0.85); gloss = 0.35 + bl * 0.5; sss = 0.15; return new[] { R, G, B }; }
            case CORE:
                { double v = Math.Abs(Fb(a * 4.5, b * 4.5, c * 4.5) - 0.5), k = 1 - Sm(0.0, 0.10, v); R = L(120, 236, k); G = L(150, 255, k); B = L(20, 110, k); em = 0.55 + 0.75 * k; gloss = 0.9; return new[] { R, G, B }; }
            case EYE: R = 255; G = 176; B = 48; em = 1.5; gloss = 1; return new[] { R, G, B };
            case PUS: { double t = Sm(0.3, 0.7, n2); R = L(172, 226, t); G = L(196, 236, t); B = L(58, 96, t); em = 0.42 + 0.2 * t; gloss = 1.3; sss = 0.8; return new[] { R, G, B }; }
            case SLIME: R = 190; G = 236; B = 90; em = 0.35; gloss = 1.4; return new[] { R, G, B };
            case GUM: R = 150; G = 40; B = 50; gloss = 1.0; return new[] { R, G, B };
        }
        double r = Raw(ref q, a, b, c), m1 = Sm(0.36, 0.64, n1), m2 = Sm(0.46, 0.72, Fb(a * 1.7 + 90, b * 1.7, c * 1.7));
        R = L(96, 146, m1); G = L(100, 146, m1); B = L(78, 114, m1);                                    // kulit mayat kehijauan
        R = L(R, 82, m2 * 0.75); G = L(G, 60, m2 * 0.75); B = L(B, 72, m2 * 0.75);                       // lebam ungu
        double vn = 1 - Sm(0, 0.05, Math.Abs(Fb(a * 3.1 + 40, b * 3.1, c * 3.1) - 0.5)); R = L(R, 62, vn * 0.55); G = L(G, 44, vn * 0.55); B = L(B, 70, vn * 0.55); // urat
        double sp = Sm(0.70, 0.82, n3); R *= 1 - 0.22 * sp; G *= 1 - 0.26 * sp; B *= 1 - 0.22 * sp;
        double sr = Ns(a * 30 + Ns(c * 5, a * 3, 1) * 2.2, b * 30, c * 3.2), fr = Sm(0.25, 0.8, sr), mr = L(58, 142, fr), mg = L(13, 40, fr), mb = L(15, 36, fr); double fat = Sm(0.66, 0.78, Fb(a * 9, b * 9, c * 2.4)); mr = L(mr, 176, fat * 0.45); mg = L(mg, 138, fat * 0.4); mb = L(mb, 104, fat * 0.4);
        double rn = Fb(a * 2.3, b * 2.3, c * 2.0), ed = Sm(0.72 - q.raw * 0.46, 0.80 - q.raw * 0.46, rn) * (1 - r); R = L(R, 70, ed * 0.8); G = L(G, 28, ed * 0.8); B = L(B, 30, ed * 0.8); // tepi luka meradang
        R = L(R, mr, r); G = L(G, mg, r); B = L(B, mb, r); double bd = bl * (1 - 0.5 * r); R = L(R, 74, bd * 0.85); G = L(G, 9, bd * 0.9); B = L(B, 9, bd * 0.9);
        gloss = L(0.30, 0.85, Math.Max(r, bl)); sss = 0.45; return new[] { R, G, B };
    }

    public const double PPU = 80; // piksel hasil per unit
    static void Render(BossPose pose, int size, double foot, int ss, out float[] col, out float[] glow) { Render(Build(pose), size, foot, ss, out col, out glow); }
    static void Render(Model m, int size, double foot, int ss, out float[] col, out float[] glow)
    {
        int N = size * ss; var C = new float[size * size * 4]; var E = new float[size * size * 3]; double k = 1.0 / (PPU * ss), ik = 1.0 / (ss * ss); var locks = new object[size]; for (int i = 0; i < size; i++) locks[i] = new object();
        var K = new V3(-0.50, 0.72, 0.56).N; var F = new V3(0.72, 0.10, 0.66).N; var Rm = new V3(0.66, 0.48, -0.58).N; var Rm2 = new V3(-0.80, 0.25, -0.54).N; var pw = m.power;
        double bx0 = 1e9, bx1 = -1e9, by0 = 1e9, by1 = -1e9, zTop = -1e9, zBot = 1e9; foreach (var g in m.G) { bx0 = Math.Min(bx0, g.cx - g.r); bx1 = Math.Max(bx1, g.cx + g.r); by0 = Math.Min(by0, g.cy - g.r); by1 = Math.Max(by1, g.cy + g.r); zTop = Math.Max(zTop, g.cz + g.r); zBot = Math.Min(zBot, g.cz - g.r); }
        Parallel.For(0, N, j =>
        {
            double vy = (N - 1 - j + 0.5) * k - foot; if (vy < by0 || vy > by1) return; var row = new double[size * 4]; var er = new double[size * 3];
            for (int i = 0; i < N; i++)
            {
                double vx = (i + 0.5) * k - size / PPU * 0.5; if (vx < bx0 || vx > bx1) continue; double z = zTop; bool hit = false;
                for (int s = 0; s < 90; s++) { double d = m.Map(vx, vy, z); if (d < 0.0035) { hit = true; break; } z -= d * 0.86; if (z < zBot) break; }
                if (!hit) continue;
                const double e = 0.006; double d1 = m.Map(vx + e, vy - e, z - e), d2 = m.Map(vx - e, vy - e, z + e), d3 = m.Map(vx - e, vy + e, z - e), d4 = m.Map(vx + e, vy + e, z + e);
                var n = new V3(d1 - d2 - d3 + d4, -d1 - d2 + d3 + d4, -d1 + d2 - d3 + d4).N; var gn = n; int i1, i2; double w1; m.Near(vx, vy, z, out i1, out i2, out w1);
                // relief halus
                var t1 = (Math.Abs(n.y) < 0.9 ? new V3(0, 1, 0) : new V3(1, 0, 0)).Cross(n).N; var t2 = n.Cross(t1); const double be = 0.009; double h0 = 0, h1 = 0, h2 = 0;
                for (int q = 0; q < 2; q++) { int id = q == 0 ? i1 : i2; double w = q == 0 ? w1 : 1 - w1; if (w < 0.02) continue; h0 += w * Bump(ref m.P[id], vx, vy, z); h1 += w * Bump(ref m.P[id], vx + t1.x * be, vy + t1.y * be, z + t1.z * be); h2 += w * Bump(ref m.P[id], vx + t2.x * be, vy + t2.y * be, z + t2.z * be); }
                double amp = 0.030 / be; n = (n - t1 * ((h1 - h0) * amp) - t2 * ((h2 - h0) * amp)).N; if (n.z < 0.02) n = new V3(n.x, n.y, 0.02).N;
                bool eye = m.P[i1].mat == EYE; double gl = 0, em = 0, ss0 = 0, R = 0, G = 0, B = 0; for (int q = 0; q < 2; q++) { int id = q == 0 ? i1 : i2; double w = q == 0 ? w1 : 1 - w1; if (w < 0.02) continue; double g0, e0, s0; var c = Albedo(ref m.P[id], vx, vy, z, out g0, out e0, out s0); R += c[0] * w; G += c[1] * w; B += c[2] * w; gl += g0 * w; em += e0 * w; ss0 += s0 * w; }
                if (eye) { double q = C1(gn.z); q = q * q * q; R = 255; G = L(40, 214, q); B = L(10, 120, q * q); em = L(0.5, 1.7, q); }
                // oklusi & bayangan
                double ao = 0, sc = 1; for (int q = 1; q <= 5; q++) { double hh = 0.035 * q * q * 0.6 + 0.01; ao += (hh - m.Map(vx + gn.x * hh, vy + gn.y * hh, z + gn.z * hh)) * sc; sc *= 0.72; } ao = C1(1 - ao * 1.7);
                double sh = 1, st = 0.05; for (int q = 0; q < 16 && st < 2.4; q++) { double d = m.Map(vx + gn.x * 0.02 + K.x * st, vy + gn.y * 0.02 + K.y * st, z + gn.z * 0.02 + K.z * st); if (d < 0.002) { sh = 0; break; } sh = Math.Min(sh, 9 * d / st); st += Math.Max(0.03, d); } sh = 0.12 + 0.88 * C1(sh);
                double nk = n.Dot(K), kd = Math.Max(0, nk), wr = C1((nk + 0.35) / 1.35), fd = Math.Max(0, n.Dot(F)), up = 0.5 + 0.5 * n.y; double lr = 1.30 * L(kd, wr, ss0) * sh, lg = 1.22 * L(kd, wr, ss0 * 0.35) * sh, lb = 1.08 * L(kd, wr, ss0 * 0.25) * sh;
                double am = L(0.13, 0.36, up) * ao; lr += am * 0.95 + fd * 0.24 * ao; lg += am * 1.0 + fd * 0.27 * ao; lb += am * 1.18 + fd * 0.34 * ao;
                double fr = Math.Pow(1 - C1(n.z), 2.2), rm = Math.Max(0, n.Dot(Rm)) * 0.9 + fr * Math.Max(0, gn.x * 0.8 + 0.2) * 0.55, r2 = (Math.Max(0, n.Dot(Rm2)) * 0.5 + fr * Math.Max(0, -gn.x) * 0.25); rm *= 0.35 + 0.65 * ao; r2 *= 0.35 + 0.65 * ao;
                // cahaya inti infeksi dari dalam dada
                var tc = new V3(m.core.x - vx, m.core.y - vy, m.core.z - z); double dc = tc.Len, cg = (0.25 + 0.75 * Math.Max(0, n.Dot(tc.N))) * 0.85 / (1 + 16 * dc * dc) * pw;
                double r = R / 255, g1 = G / 255, b1 = B / 255; r = Math.Pow(r, 1.25); g1 = Math.Pow(g1, 1.25); b1 = Math.Pow(b1, 1.25);
                double or = r * (lr + rm * 0.55 + r2 * 0.75 + cg * 0.75), og = g1 * (lg + rm * 0.75 + r2 * 0.55 + cg * 1.35), ob = b1 * (lb + rm * 1.15 + r2 * 0.6 + cg * 0.35); or += cg * 0.05; og += cg * 0.10;
                var hv = new V3(K.x, K.y, K.z + 1).N; double sp = Math.Pow(Math.Max(0, n.Dot(hv)), 34) * gl * 0.75 * sh + Math.Pow(Math.Max(0, n.Dot(new V3(Rm.x, Rm.y, Rm.z + 1.2).N)), 20) * gl * 0.30 * ao; or += sp; og += sp * 0.98; ob += sp * 0.94;
                double er0 = R / 255 * em * pw, eg0 = G / 255 * em * pw, eb0 = B / 255 * em * pw; or = L(or, Math.Max(or, er0), C1(em * 1.2)); og = L(og, Math.Max(og, eg0), C1(em * 1.2)); ob = L(ob, Math.Max(ob, eb0), C1(em * 1.2));
                or = 1 - Math.Exp(-or * 1.6); og = 1 - Math.Exp(-og * 1.6); ob = 1 - Math.Exp(-ob * 1.6); or = Math.Pow(or, 0.92); og = Math.Pow(og, 0.92); ob = Math.Pow(ob, 0.92);
                int px = i / ss; row[px * 4] += or; row[px * 4 + 1] += og; row[px * 4 + 2] += ob; row[px * 4 + 3] += 1; er[px * 3] += er0; er[px * 3 + 1] += eg0; er[px * 3 + 2] += eb0;
            }
            int py = j / ss; lock (locks[py]) { for (int i = 0; i < size * 4; i++) C[py * size * 4 + i] += (float)(row[i] * ik); for (int i = 0; i < size * 3; i++) E[py * size * 3 + i] += (float)(er[i] * ik); }
        });
        col = C; glow = E;
    }

    // ------------------------------------------------------------ gerakan
    static V3 V(double x, double y, double z) { return new V3(x, y, z); }
    static BossPose Mix(BossPose a, BossPose b, double t)
    {
        return new BossPose { pelvis = V3.Lerp(a.pelvis, b.pelvis, t), lean = L(a.lean, b.lean, t), twist = L(a.twist, b.twist, t), roll = L(a.roll, b.roll, t), headPitch = L(a.headPitch, b.headPitch, t), headYaw = L(a.headYaw, b.headYaw, t), headRoll = L(a.headRoll, b.headRoll, t), jaw = L(a.jaw, b.jaw, t), breathe = L(a.breathe, b.breathe, t), spread = L(a.spread, b.spread, t), power = L(a.power, b.power, t),
            hand0 = V3.Lerp(a.hand0, b.hand0, t), hand1 = V3.Lerp(a.hand1, b.hand1, t), claw0 = V3.Lerp(a.claw0, b.claw0, t), claw1 = V3.Lerp(a.claw1, b.claw1, t), foot0 = V3.Lerp(a.foot0, b.foot0, t), foot1 = V3.Lerp(a.foot1, b.foot1, t), toe0 = L(a.toe0, b.toe0, t), toe1 = L(a.toe1, b.toe1, t) };
    }
    // deretan pose kunci (waktu 0..1) -> n frame dengan perpindahan halus
    static List<BossPose> Keys(int n, double[] at, params BossPose[] k)
    {
        var l = new List<BossPose>(); for (int i = 0; i < n; i++) { double t = n == 1 ? 0 : i / (double)(n - 1); int a = 0; while (a < at.Length - 2 && t > at[a + 1]) a++; l.Add(Mix(k[a], k[a + 1], Sm(at[a], at[a + 1], t))); }
        return l;
    }
    static BossPose Stand() { return new BossPose { lean = 12, jaw = 0.22 }; }
    static BossPose Windup() { return new BossPose { pelvis = V(-0.45, 1.42, 0), lean = -6, twist = 34, roll = 6, jaw = 0.75, headYaw = -30, headPitch = -4, hand0 = V(-0.95, 4.55, 1.75), claw0 = V(0.1, 1, 0.1), hand1 = V(1.25, 1.75, -1.0), claw1 = V(0.9, 0.2, 0), spread = 0.9, power = 1.25, foot0 = V(-0.85, 0, 0.6), foot1 = V(0.30, 0, -0.5) }; }
    static BossPose SlamUp() { return new BossPose { pelvis = V(-0.30, 1.62, 0), lean = -16, jaw = 1, headPitch = -8, hand0 = V(0.15, 5.05, 1.45), claw0 = V(0.45, 1, -0.1), hand1 = V(0.75, 4.95, -1.25), claw1 = V(0.45, 1, 0.1), spread = 0.5, power = 1.4, breathe = 0.05, toe0 = 18, toe1 = 18 }; }
    static BossPose SlamDown() { return new BossPose { pelvis = V(-0.40, 1.02, 0), lean = 46, jaw = 0.9, headPitch = -34, hand0 = V(1.30, 0.42, 0.95), claw0 = V(0.6, -0.7, 0.2), hand1 = V(1.45, 0.42, -0.70), claw1 = V(0.6, -0.7, -0.2), spread = 1, power = 1.5, foot0 = V(-0.75, 0, 0.70), foot1 = V(-0.10, 0, -0.65) }; }

    public static List<BossPose> Seq(string kind)
    {
        var l = new List<BossPose>();
        switch (kind)
        {
            case "idle": // napas berat, kepala mengendus, cakar mengepal-membuka
                for (int i = 0; i < 8; i++)
                {
                    double p = 2 * Math.PI * i / 8, s = Math.Sin(p), c = Math.Cos(p); var q = Stand(); q.breathe = 0.028 * s; q.pelvis = V(-0.25 + 0.02 * c, 1.48 - 0.03 * s, 0); q.lean = 13 - 2.5 * s; q.twist = 3 * c; q.headYaw = 7 * Math.Sin(p - 0.8); q.headPitch = 3 * Math.Sin(p - 0.4); q.headRoll = 4 * c; q.jaw = 0.25 + 0.16 * Math.Max(0, s); q.spread = 0.35 + 0.3 * Math.Sin(p - 1);
                    q.hand0 = q.hand0 + V(0.05 * c, 0.05 * s, 0.03 * s); q.hand1 = q.hand1 + V(-0.05 * c, 0.06 * Math.Sin(p - 0.5), 0); q.power = 1 + 0.18 * s; l.Add(q);
                }
                break;
            case "walk": // langkah berat: badan berayun, lengan raksasa hampir menyapu tanah
                for (int i = 0; i < 8; i++)
                {
                    double p = 2 * Math.PI * i / 8, s = Math.Sin(p), c = Math.Cos(p); var q = Stand(); q.pelvis = V(-0.22, 1.50 - 0.075 * Math.Abs(s) + 0.02, 0.05 * c); q.lean = 17 + 2.5 * Math.Cos(2 * p); q.twist = -11 * s; q.roll = 4.5 * c; q.headYaw = 8 * s; q.headRoll = -4 * c; q.headPitch = 2 * Math.Cos(2 * p - 0.6); q.jaw = 0.30 + 0.12 * Math.Cos(2 * p); q.breathe = 0.015 * s;
                    q.foot0 = V(-0.12 + 0.58 * s, 0.30 * Math.Max(0, c), 0.50); q.foot1 = V(-0.12 - 0.58 * s, 0.30 * Math.Max(0, -c), -0.46); q.toe0 = c > 0 ? 22 * c * (s < 0 ? 1.3 : -0.2) : s < -0.5 ? 16 : 0; q.toe1 = c < 0 ? 22 * -c * (s > 0 ? 1.3 : -0.2) : s > 0.5 ? 16 : 0;
                    q.hand0 = V(0.42 - 0.55 * s, 0.78 + 0.14 * Math.Abs(s), 1.42); q.hand1 = V(0.90 + 0.55 * s, 0.98 + 0.16 * Math.Abs(s), -1.12); q.claw0 = V(0.35 - 0.35 * s, -1, 0); q.claw1 = V(0.45 + 0.35 * s, -1, 0); q.power = 1 + 0.12 * c; l.Add(q);
                }
                break;
            case "run": // menyeruduk: membungkuk rendah, mulut menganga, mengayuh dengan cakar
                for (int i = 0; i < 8; i++)
                {
                    double p = 2 * Math.PI * i / 8, s = Math.Sin(p), c = Math.Cos(p); var q = new BossPose { pelvis = V(-0.55, 1.36 + 0.10 * Math.Cos(2 * p), 0.04 * c), lean = 47 + 3 * Math.Cos(2 * p - 0.5), twist = -17 * s, roll = 5 * c, headPitch = -38, headYaw = 12 * s, jaw = 0.85 + 0.15 * c, spread = 1, power = 1.45 };
                    q.foot0 = V(-0.45 + 0.92 * s, 0.50 * Math.Max(0, c), 0.48); q.foot1 = V(-0.45 - 0.92 * s, 0.50 * Math.Max(0, -c), -0.46); q.toe0 = s < -0.3 ? 38 : 0; q.toe1 = s > 0.3 ? 38 : 0;
                    q.hand0 = V(0.85 - 0.95 * s, 0.82 + 0.42 * Math.Max(0, -c), 1.22); q.hand1 = V(1.10 + 0.85 * s, 0.86 + 0.42 * Math.Max(0, c), -1.0); q.claw0 = V(0.8 - 0.5 * s, -0.8, 0); q.claw1 = V(0.8 + 0.5 * s, -0.8, 0); l.Add(q);
                }
                break;
            case "roar": // membusungkan dada, tangan terbentang
                for (int i = 0; i < 6; i++)
                {
                    double p = 2 * Math.PI * i / 6, s = Math.Sin(p), c = Math.Cos(p); l.Add(new BossPose { pelvis = V(-0.35, 1.52 + 0.02 * s, 0), lean = -11 + 2 * s, twist = 3 * c, headPitch = -13 + 3 * c, headYaw = 6 * Math.Sin(2 * p), headRoll = 5 * s, jaw = 0.94 + 0.06 * c, breathe = 0.05 + 0.02 * s, spread = 1, power = 1.45 + 0.2 * s,
                        hand0 = V(0.55 + 0.05 * c, 2.55 + 0.08 * s, 2.75), claw0 = V(0.55, 0.75, 0.35), hand1 = V(1.05 + 0.04 * s, 3.20 + 0.08 * c, -2.35), claw1 = V(0.6, 0.9, -0.25), foot0 = V(-0.70, 0, 0.66), foot1 = V(0.22, 0, -0.58) });
                }
                break;
            case "wind": l = Keys(6, new[] { 0.0, 0.7, 1.0 }, Stand(), Windup(), Mix(Windup(), Stand(), -0.12)); break;
            case "attack": // sabetan cakar dari atas ke depan
                {
                    var hit = new BossPose { pelvis = V(0.02, 1.26, 0), lean = 36, twist = -24, roll = -6, jaw = 1, headPitch = -24, headYaw = 14, hand0 = V(1.85, 1.35, 0.62), claw0 = V(1, -0.35, -0.1), hand1 = V(0.25, 1.25, -1.45), claw1 = V(-0.2, -1, 0), spread = 1, power = 1.5, foot0 = V(-0.95, 0, 0.6), toe0 = 24, foot1 = V(0.62, 0, -0.5) };
                    var low = Mix(hit, hit, 0); low.pelvis = V(0.05, 1.12, 0); low.lean = 44; low.twist = -34; low.hand0 = V(1.10, 0.55, 0.10); low.claw0 = V(0.4, -0.9, -0.4); low.headPitch = -30; low.jaw = 0.7;
                    l = Keys(7, new[] { 0.0, 0.17, 0.42, 1.0 }, Mix(Windup(), hit, 0.35), hit, low, Stand()); break;
                }
            case "slamwind": { var cr = new BossPose { pelvis = V(-0.35, 1.06, 0), lean = 32, jaw = 0.4, headPitch = -18, hand0 = V(-0.10, 0.62, 1.40), hand1 = V(0.55, 0.60, -1.20), foot0 = V(-0.65, 0, 0.66), foot1 = V(0.10, 0, -0.60) }; l = Keys(5, new[] { 0.0, 0.35, 1.0 }, Stand(), cr, SlamUp()); break; }
            case "slamhit": { var bo = Mix(SlamDown(), Stand(), 0.22); bo.jaw = 1; l = Keys(6, new[] { 0.0, 0.2, 0.5, 1.0 }, Mix(SlamUp(), SlamDown(), 0.55), SlamDown(), bo, Mix(SlamDown(), Stand(), 0.75)); break; }
            case "death": // terhuyung, inti meledup, lutut patah, lalu ambruk ke depan
                {
                    var a = new BossPose { pelvis = V(-0.55, 1.50, 0), lean = -20, twist = 18, jaw = 1, headPitch = -18, headRoll = 12, hand0 = V(-0.75, 2.35, 1.85), claw0 = V(-0.3, 0.6, 0.5), hand1 = V(0.85, 2.75, -1.55), claw1 = V(0.5, 0.8, -0.3), spread = 1, power = 1.8, breathe = 0.07, foot0 = V(-0.95, 0, 0.6), foot1 = V(0.0, 0.10, -0.5) };
                    var c = new BossPose { pelvis = V(-0.35, 0.82, 0), lean = 14, twist = -8, jaw = 0.7, headPitch = 18, headRoll = -10, hand0 = V(0.35, 1.45, 1.20), claw0 = V(0.6, -0.4, -0.6), hand1 = V(0.75, 1.25, -0.50), claw1 = V(0.2, 0.3, 0.6), spread = 0.4, power = 1.1, foot0 = V(-1.00, 0.02, 0.55), foot1 = V(-0.90, 0.02, -0.50), toe0 = 60, toe1 = 60 };
                    var d = new BossPose { pelvis = V(-0.75, 0.60, 0), lean = 62, twist = -12, jaw = 0.6, headPitch = -12, headRoll = -18, hand0 = V(0.95, 0.30, 1.45), claw0 = V(1, -0.15, 0.2), hand1 = V(1.35, 0.32, -0.95), claw1 = V(1, -0.15, -0.2), spread = 0.6, power = 0.6, foot0 = V(-1.75, 0.06, 0.50), foot1 = V(-1.65, 0.06, -0.48), toe0 = 78, toe1 = 78 };
                    var e = new BossPose { pelvis = V(-0.95, 0.44, 0), lean = 86, twist = -14, roll = 0, jaw = 0.75, headPitch = -20, headRoll = -28, hand0 = V(0.72, 0.20, 1.75), claw0 = V(1, -0.10, 0.35), hand1 = V(1.35, 0.20, -1.25), claw1 = V(1, -0.10, -0.2), spread = 0.8, power = 0.12, breathe = -0.03, foot0 = V(-2.15, 0.06, 0.55), foot1 = V(-2.00, 0.06, -0.50), toe0 = 84, toe1 = 84 };
                    l = Keys(12, new[] { 0.0, 0.2, 0.42, 0.66, 0.82, 1.0 }, Stand(), a, c, d, e, Mix(e, e, 0)); foreach (var q in l) { q.pelvis = q.pelvis + V(-0.1 + 0.25 * Sm(0.4, 1, l.IndexOf(q) / 11.0), 0, 0); }
                    break;
                }
        }
        return l;
    }

    // ------------------------------------------------------------ keluaran strip (gutter 8 px seperti aset HD lain)
    internal static void Save(byte[] px, int w, int h, string path)
    {
        using (var b = new Bitmap(w, h, PixelFormat.Format32bppArgb)) { var d = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); for (int y = 0; y < h; y++) Marshal.Copy(px, y * w * 4, new IntPtr(d.Scan0.ToInt64() + (long)y * d.Stride), w * 4); b.UnlockBits(d); b.Save(path, ImageFormat.Png); }
    }
    internal static byte B8(double v) { return (byte)(v <= 0 ? 0 : v >= 1 ? 255 : v * 255 + 0.5); }
    // size = sisi frame, foot = jarak garis kaki dari bawah frame (unit). glowPath: lapisan cahaya setengah ukuran (mata, inti, bisul) untuk digambar aditif.
    public static void Strip(string kind, int size, double foot, int ss, string path, string glowPath, int only)
    {
        const int G = 8; var seq = Seq(kind); if (only >= 0) seq = new List<BossPose> { seq[Math.Min(only, seq.Count - 1)] }; int cell = size + 2 * G, W = cell * seq.Count, gs = size / 2, gc = gs + 2 * G, GW = gc * seq.Count; var o = new byte[W * cell * 4]; var go = new byte[GW * gc * 4];
        for (int f = 0; f < seq.Count; f++)
        {
            float[] c, e; Render(seq[f], size, foot, ss, out c, out e);
            for (int y = 0; y < cell; y++) for (int x = 0; x < cell; x++)
                {
                    int sx = x - G, sy = y - G, i = ((f * cell + x) + y * W) * 4; if (sx < 0 || sy < 0 || sx >= size || sy >= size) continue; int s = (sx + sy * size) * 4; double a = c[s + 3];
                    if (a < 0.004) { // warna tepi dilebarkan supaya tidak ada garis gelap saat difilter
                        double r = 0, g = 0, b = 0, w = 0; for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { int X = sx + dx, Y = sy + dy; if (X < 0 || Y < 0 || X >= size || Y >= size) continue; int q = (X + Y * size) * 4; r += c[q]; g += c[q + 1]; b += c[q + 2]; w += c[q + 3]; }
                        if (w > 0.01) { o[i] = B8(b / w); o[i + 1] = B8(g / w); o[i + 2] = B8(r / w); } continue; }
                    o[i] = B8(c[s + 2] / a); o[i + 1] = B8(c[s + 1] / a); o[i + 2] = B8(c[s] / a); o[i + 3] = B8(a);
                }
            if (glowPath == null) continue;
            var hf = new double[gs * gs * 3]; for (int y = 0; y < gs; y++) for (int x = 0; x < gs; x++) for (int q = 0; q < 3; q++) hf[(x + y * gs) * 3 + q] = (e[(x * 2 + y * 2 * size) * 3 + q] + e[(x * 2 + 1 + y * 2 * size) * 3 + q] + e[(x * 2 + (y * 2 + 1) * size) * 3 + q] + e[(x * 2 + 1 + (y * 2 + 1) * size) * 3 + q]) * 0.25;
            var b1 = Blur(hf, gs, 2.0); var b2 = Blur(hf, gs, 7.0);
            for (int y = 0; y < gs; y++) for (int x = 0; x < gs; x++)
                {
                    int s = (x + y * gs) * 3, i = ((f * gc + x + G) + (y + G) * GW) * 4; double r = hf[s] * 0.75 + b1[s] * 0.45 + b2[s] * 0.7, g = hf[s + 1] * 0.75 + b1[s + 1] * 0.45 + b2[s + 1] * 0.7, b = hf[s + 2] * 0.75 + b1[s + 2] * 0.45 + b2[s + 2] * 0.7, a = Math.Max(r, Math.Max(g, b)); if (a < 0.004) continue;
                    double ed = Math.Min(1, Math.Min(Math.Min(x, gs - 1 - x), Math.Min(y, gs - 1 - y)) / 10.0); go[i] = B8(b / a); go[i + 1] = B8(g / a); go[i + 2] = B8(r / a); go[i + 3] = B8(a * ed);
                }
        }
        Save(o, W, cell, path); if (glowPath != null) Save(go, GW, gc, glowPath);
    }
    // ------------------------------------------------------------ tentakel: otot telanjang berduri tulang, senada dengan badannya
    static Bitmap Flat(Model m, int size, double foot, int ss, int x0, int w)
    {
        float[] c, e; m.core = new V3(0, -99, 0); m.Done(); Render(m, size, foot, ss, out c, out e); var b = new Bitmap(w, size, PixelFormat.Format32bppArgb);
        for (int y = 0; y < size; y++) for (int x = 0; x < w; x++) { int s = (x + x0 + y * size) * 4; double a = c[s + 3]; if (a > 0.004) b.SetPixel(x, y, Color.FromArgb(B8(a), B8(c[s] / a), B8(c[s + 1] / a), B8(c[s + 2] / a))); }
        return b;
    }
    public static void TentacleStrip(int w, int h, int ss, string path) // pita lurus: kiri = pangkal, kanan = ujung cakar tulang; Boss.cs menipiskan & melengkungkannya
    {
        var m = new Model { power = 1 }; double c = Math.Cos(Rad(Yaw)), s = Math.Sin(Rad(Yaw)), W = w / PPU, r = h / PPU * 0.31, Y = W * 0.5;
        Func<double, double, double, V3> at = (X, dy, Z) => new V3(X * c + Z * s, Y + dy, -X * s + Z * c);
        Func<double, double> rad = X => r * (1 + 0.07 * Math.Sin(X * 9) + 0.04 * Math.Sin(X * 23));
        m.Group(false); const int n = 48; for (int i = -1; i < n; i++) { double a = -W / 2 + W * 0.96 * i / n, b = a + W * 0.96 / n; m.Cap(at(a, 0, 0), at(b, 0, 0), rad(a), rad(b), SKIN, 0.05, 0.7, 0.4); }
        m.Group(true); for (int i = 0; i < 15; i++) { double X = -W / 2 + W * (0.08 + i * 0.058), sg = i % 2 == 0 ? 1 : -1; m.Cap(at(X, sg * r * 0.72, r * 0.55), at(X + 0.16, sg * r * 1.42, r * 0.75), 0.085, 0.008, BONE, 0.01, 0, 0.5); }
        m.Cap(at(W * 0.45, 0, 0), at(W * 0.495, 0, 0), r * 0.75, 0.03, BONE, 0.02, 0, 0.6);
        using (var b = Flat(m, w, 0, ss, 0, w))
        {
            int y0 = w, y1 = 0; for (int y = 0; y < w; y++) for (int x = 0; x < w; x += 4) if (b.GetPixel(x, y).A > 20) { y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
            int mid = (y0 + y1) / 2; using (var o = new Bitmap(w, h, PixelFormat.Format32bppArgb)) { for (int y = 2; y < h - 2; y++) for (int x = 0; x < w; x++) { int q = mid - h / 2 + y; if (q >= 0 && q < w) o.SetPixel(x, y, b.GetPixel(x, q)); } o.Save(path, ImageFormat.Png); }
        }
    }
    public static void GroundTentacle(int w, int h, int ss, string path) // 3 bentuk berdampingan, pangkal di bawah
    {
        using (var o = new Bitmap(w * 3, h, PixelFormat.Format32bppArgb)) using (var g = Graphics.FromImage(o))
        {
            for (int f = 0; f < 3; f++)
            {
                var m = new Model { power = 1 }; double dir = f == 1 ? -1 : 1, bend = f == 0 ? 0.42 : f == 1 ? 0.50 : 0.28, H = h / PPU * 0.93; const int n = 22; double c = Math.Cos(Rad(Yaw)), s = Math.Sin(Rad(Yaw));
                Func<double, V3> at = t => { double X = dir * (bend * Math.Sin(t * 3.6 + f * 0.5) - 0.28 * t) - dir * bend * Math.Sin(f * 0.5) * 0.7, Z = 0.12 * Math.Sin(t * 5 + f); return new V3(X * c + Z * s, 0.08 + H * t, -X * s + Z * c); }; // X = kanan layar
                Func<double, double> rad = t => L(0.40, 0.035, Math.Pow(t, 0.8)) * (1 + 0.05 * Math.Sin(t * 46));
                m.Group(false); for (int i = 0; i < n; i++) { double a = i / (double)n, b = (i + 1) / (double)n; m.Cap(at(a), at(b), rad(a), rad(b), SKIN, 0.06, 0.72, 0.4); }
                m.Group(true); for (int i = 0; i < 9; i++) { double t = 0.16 + i * 0.09; var p = at(t); double r = rad(t); var d = new V3(0.5 * c * (i % 2 == 0 ? 1 : -1) + 0.6 * s, 0.35, 0.6 * c - 0.5 * s * (i % 2 == 0 ? 1 : -1)).N; m.Cap(p + d * (r * 0.8), p + d * (r * 1.15 + 0.16 * (1 - t * 0.6)), 0.06 * (1.1 - t * 0.6), 0.006, BONE, 0.01, 0, 0.5); }
                { var p = at(0.995); m.Cap(at(0.96), p + (p - at(0.9)).N * 0.16, 0.05, 0.005, BONE, 0.01, 0, 0.8); }
                using (var b = Flat(m, h, 0.02, ss, (h - w) / 2, w)) g.DrawImage(b, f * w, 0, w, h);
            }
            o.Save(path, ImageFormat.Png);
        }
    }
    static double[] Blur(double[] a, int n, double sg)
    {
        int R = (int)(sg * 2.6) + 1; var k = new double[R + 1]; double t = 0; for (int i = 0; i <= R; i++) { k[i] = Math.Exp(-i * i / (2 * sg * sg)); t += i == 0 ? k[i] : 2 * k[i]; } for (int i = 0; i <= R; i++) k[i] /= t;
        for (int pass = 0; pass < 2; pass++) { var o = new double[a.Length]; var src = a; int ps = pass; Parallel.For(0, n, y => { for (int x = 0; x < n; x++) for (int i = -R; i <= R; i++) { int X = ps == 0 ? x + i : x, Y = ps == 0 ? y : y + i; if (X < 0 || Y < 0 || X >= n || Y >= n) continue; double w = k[Math.Abs(i)]; for (int q = 0; q < 3; q++) o[(x + y * n) * 3 + q] += src[(X + Y * n) * 3 + q] * w; } }); a = o; }
        return a;
    }
}
