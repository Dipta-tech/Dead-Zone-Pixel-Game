// DEAD ZONE - SEMUA ZOMBIE 3D HD: tiap zombie dipahat sebagai model 3D (signed distance field) lalu dirender ke strip sprite, sama
// seperti boss. Kerangka berpose (IK tangan & kaki) -> badan, baju, celana, rambut, helm, luka -> tekstur kain/kulit busuk ->
// cahaya kunci + rim + bayangan + ambient occlusion. Ukuran model 2,5 unit = 1 unit game; menghadap kanan, agak ke kamera.
// C# 5, dikompilasi bersama BossHD.cs (memakai V3 dan noise-nya). Dipakai make_zombies.ps1.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;

public class ZSpec // satu jenis penampilan
{
    public string name; public int seed;
    public double fat, bulk = 1, sh = 1, arm = 1, leg = 1, head = 1.12, blood = 0.5, raw = 0.2; public bool fem, ribs, jawless, skull, noNose;
    public int stump = -1;      // 0 = tangan dekat buntung, 1 = tangan jauh
    public int style;           // gaya tangan: 0 menjulur dua, 1 menggantung, 2 satu menjulur, 3 satu patah ke dada
    public string top = "tee";  // none tee tank plaid suit hoodie armor hivis coat dress
    public string bottom = "jeans"; // jeans shorts cargo skirt torn
    public string hair = "short";   // bald short long messy helmet cap hard hood pony
    public bool shoes = true, pack, mask, boil, crawl;
    public bool steth, badge, ncap, surg; // rumah sakit: stetoskop, kartu pengenal, topi perawat, masker bedah turun ke leher
    public int[] skin = { 128, 140, 104 }, topC = { 120, 46, 40 }, top2 = { 190, 186, 176 }, pants = { 50, 62, 88 }, shoe = { 40, 34, 32 }, hairC = { 44, 32, 24 }, eye = { 255, 214, 96 };
    public int pat;             // corak baju: 0 polos, 1 garis, 2 kotak-kotak, 3 loreng
}

public class ZPose // tangan = jarak dari bahu; kaki di tanah y = 0
{
    public V3 pelvis = new V3(-0.05, 2.12, 0); public double lean = 14, twist, roll, hp, hy, hr, jaw = 0.25, br, curl = 0.45, sway;
    public V3 h0 = new V3(0.30, -1.42, 0.14), h1 = new V3(0.30, -1.42, -0.14), c0 = new V3(0.25, -1, 0), c1 = new V3(0.25, -1, 0);
    public V3 f0 = new V3(-0.18, 0, 0.24), f1 = new V3(0.20, 0, -0.24); public double t0, t1;
}

public static partial class ZombieSDF // bagian manusia hidup (polisi & warga): HumanSDF.cs
{
    const int SKIN = 0, TOP = 1, PANTS = 2, SHOE = 3, HAIR = 4, GEAR = 5, HELM = 6, TOP2 = 7, BONE = 8, GUM = 9, EYE = 10, SOLE = 11, BOIL = 12, METAL = 13, HIVIS = 14, TEETH = 15;
    static double Yaw = 36, Pitch = 11, Unit = 2.5, LightRot = 0; static bool Hum; // diubah sementara oleh HumanSDF.cs
    static V3 Lt(V3 v) { double a = Rad(LightRot), c = Math.Cos(a), s = Math.Sin(a); return new V3(v.x * c - v.y * s, v.x * s + v.y * c, v.z); }
    static double Fb(double x, double y, double z) { return BossHD.Fb(x, y, z); }
    static double Ns(double x, double y, double z) { return BossHD.Ns(x, y, z); }
    static double C1(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    static double Sm(double a, double b, double v) { v = C1((v - a) / (b - a)); return v * v * (3 - 2 * v); }
    static double L(double a, double b, double t) { return a + (b - a) * t; }
    static double Rad(double d) { return d * Math.PI / 180; }
    static V3 V(double x, double y, double z) { return new V3(x, y, z); }

    struct Pr { public double ax, ay, az, bx, by, bz, inv, r0, r1, fl, k; public V3 u, v, w; public int mat; public double raw, blood, seed; public bool flat; }
    class Grp { public int from, to, layer; public double cx, cy, cz, r; public bool hard; }
    struct Cut { public double x, y, z, r, k; public int mask; }

    // Lapisan: 0 badan, 1 baju dalam, 2 celana, 3 jaket/rompi, 4 rambut/helm, 5 sepatu, 9 benda keras. Dalam satu lapisan bentuknya
    // melebur halus; antar lapisan batasnya tajam seperti kain di atas kulit.
    class Model
    {
        public List<Pr> p = new List<Pr>(); public List<Grp> g = new List<Grp>(); public List<Cut> cuts = new List<Cut>(); public Pr[] P; public Grp[] G; public Cut[] X; public ZSpec sp; Grp cur; double seed;
        readonly double cy = Math.Cos(Rad(Yaw)), sy = Math.Sin(Rad(Yaw)), cp = Math.Cos(Rad(Pitch)), sn = Math.Sin(Rad(Pitch));
        public V3 View(V3 m) { double X0 = m.x * cy - m.z * sy, Z0 = m.x * sy + m.z * cy; return new V3(X0, m.y * cp - Z0 * sn, m.y * sn + Z0 * cp); }
        public void Layer(int l) { cur = new Grp { from = p.Count, to = p.Count, layer = l, hard = l == 9 }; g.Add(cur); }
        public void Cap(V3 a, V3 b, double r0, double r1, int mat, double k, double raw = 0, double blood = 0, double fl = 1, V3? refv = null)
        {
            V3 A = View(a), B = View(b), d = B - A; if (d.Len < 1e-4) { B = A + new V3(0, 1e-3, 0); d = B - A; }
            var rf = View(refv ?? new V3(0, 0, 1)); var w = d.N; var u = rf - w * rf.Dot(w); if (u.Len < 0.05) u = new V3(0, 1, 0) - w * w.y; u = u.N; seed += 3.71;
            p.Add(new Pr { ax = A.x, ay = A.y, az = A.z, bx = d.x, by = d.y, bz = d.z, inv = 1 / d.Dot(d), r0 = r0, r1 = r1, fl = fl, flat = Math.Abs(fl - 1) > 0.01, k = k, u = u, v = w.Cross(u), w = w, mat = mat, raw = raw, blood = blood, seed = seed + sp.seed * 13.7 });
            cur.to = p.Count;
        }
        public void Ball(V3 a, double r, int mat, double k, double raw = 0, double blood = 0) { Cap(a, a + new V3(0, 0.002, 0), r, r, mat, k, raw, blood); }
        public void Carve(V3 a, double r, double k, int mask) { var A = View(a); cuts.Add(new Cut { x = A.x, y = A.y, z = A.z, r = r, k = k, mask = mask }); }
        public void Done()
        {
            P = p.ToArray(); X = cuts.ToArray(); var q = new List<Grp>(); g.Sort((a, b) => a.layer != b.layer ? a.layer.CompareTo(b.layer) : a.from.CompareTo(b.from));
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
        double Cuts(double f, int layer, double x, double y, double z)
        {
            for (int i = 0; i < X.Length; i++)
            {
                if ((X[i].mask & (1 << layer)) == 0) continue; double dx = x - X[i].x, dy = y - X[i].y, dz = z - X[i].z, d = X[i].r - Math.Sqrt(dx * dx + dy * dy + dz * dz), k = X[i].k, h = k - Math.Abs(d - f); f = Math.Max(f, d); if (h > 0) f += h * h / (4 * k);
            }
            return f;
        }
        public double Map(double x, double y, double z)
        {
            double best = 1e9, cur = 1e9; int last = -1;
            for (int q = 0; q < G.Length; q++)
            {
                var gr = G[q]; if (gr.layer != last) { if (cur < best) { if (last >= 0 && last != 9) cur = Cuts(cur, last, x, y, z); if (cur < best) best = cur; } cur = 1e9; last = gr.layer; }
                double dx = x - gr.cx, dy = y - gr.cy, dz = z - gr.cz, bd = Math.Sqrt(dx * dx + dy * dy + dz * dz) - gr.r;
                if (bd > best + 0.08 || bd > cur + 0.2) continue; if (bd > 0.8) { if (bd < cur) cur = bd; continue; }
                if (gr.hard) { for (int i = gr.from; i < gr.to; i++) { double d = One(i, x, y, z); if (d < cur) cur = d; } }
                else for (int i = gr.from; i < gr.to; i++) { double d = One(i, x, y, z), k = P[i].k, h = k - Math.Abs(d - cur); if (d < cur) cur = d; if (h > 0) cur -= h * h / (4 * k); }
            }
            if (cur < best) { if (last != 9) cur = Cuts(cur, last, x, y, z); if (cur < best) best = cur; } return best;
        }
        // dua ruas terdekat di lapisan teratas pada titik ini (untuk tekstur)
        public void Near(double x, double y, double z, out int i1, out int i2, out double w1)
        {
            double best = 1e9; i1 = i2 = 0; w1 = 1; int q = 0;
            while (q < G.Length)
            {
                int lay = G[q].layer, a = 0, b = 0; double cur = 1e9, d1 = 1e9, d2 = 1e9;
                for (; q < G.Length && G[q].layer == lay; q++)
                    for (int i = G[q].from; i < G[q].to; i++) { double d = One(i, x, y, z), k = P[i].k, h = k - Math.Abs(d - cur); if (d < cur) cur = d; if (h > 0 && lay != 9) cur -= h * h / (4 * k); if (d < d1) { d2 = d1; b = a; d1 = d; a = i; } else if (d < d2) { d2 = d; b = i; } }
                if (lay != 9) cur = Cuts(cur, lay, x, y, z); if (cur >= best) continue; best = cur; i1 = a; if (lay == 9) { i2 = a; w1 = 1; } else { i2 = b; w1 = C1(0.5 + 0.5 * (d2 - d1) / 0.06); }
            }
        }
    }

    // ------------------------------------------------------------ rakit satu zombie berpose
    static Model Build(ZSpec s, ZPose o)
    {
        var m = new Model { sp = s }; var rnd = new Random(s.seed * 31 + 7); Func<double> R = () => rnd.NextDouble(); double bk = s.bulk, ft = s.fat, br = o.br, bw = s.fem ? 0.90 : 1; var P = o.pelvis; P.y *= s.leg;
        double RW = s.raw, BL = s.blood; Func<V3, V3> lo = l => P + BossHD.Rot(l, o.lean * 0.35, o.twist * 0.3, o.roll * 0.5);
        var wl = V(0.02, 0.30, 0); var W = lo(wl); Func<V3, V3> ud = l => BossHD.Rot(l, o.lean, o.twist, o.roll); Func<V3, V3> up = l => W + ud(l - wl); var zz = ud(V(0, 0, 1)); var hz0 = BossHD.Rot(V(0, 0, 1), 0, o.twist * 0.3, 0);
        double SW = 0.62 * s.sh * bw, tr = 0.40 * bk; // lebar bahu, tebal dada
        bool dress = s.top == "dress", bare = s.top == "none"; string tp = s.top;

        // ---- badan (kulit)
        m.Layer(0);
        m.Cap(up(V(0.02, 0.66, 0)), up(V(0.04 + br * 0.4, 1.04 + br, 0)), tr * 0.97 + br * 0.4, tr * 1.03 + br * 0.4, SKIN, 0.12, RW, BL * 0.6, 1.36 * bw * Math.Sqrt(s.sh), zz);
        m.Cap(lo(V(0, 0.0, 0)), up(V(0.03, 0.56, 0)), 0.33 * bk, 0.345 * bk, SKIN, 0.14, RW, BL * 0.6, 1.24, zz);
        if (ft > 0.01) { m.Cap(lo(V(0.10 + 0.30 * ft, 0.16 - 0.12 * ft, 0)), up(V(0.10 + 0.30 * ft, 0.62, 0)), 0.36 + 0.62 * ft, 0.34 + 0.56 * ft + br, SKIN, 0.20, RW * 0.6, BL * 0.5, 1.08, zz); m.Cap(up(V(0.20 * ft + 0.05, 0.98, -0.22)), up(V(0.20 * ft + 0.05, 0.98, 0.22)), 0.34 + 0.30 * ft, 0.34 + 0.30 * ft, SKIN, 0.18, RW * 0.5, BL * 0.4); }
        foreach (int q in new[] { 1, -1 })
        {
            m.Cap(up(V(-0.08, 1.34, q * 0.10)), up(V(0, 1.17 + br, q * SW * 0.95)), 0.17 * bk, 0.19 * bk * s.arm, SKIN, 0.12, RW);
            if (bk > 1.15) { m.Cap(up(V(0.28, 0.94, q * 0.16)), up(V(0.22, 1.10, q * SW * 0.75)), 0.22 * bk, 0.24 * bk, SKIN, 0.09, RW + 0.2, BL * 0.5); for (int i = 0; i < 3; i++) m.Cap(up(V(0.34 * bk, 0.34 + i * 0.16, q * 0.06)), up(V(0.31 * bk, 0.35 + i * 0.16, q * 0.20)), 0.10, 0.09, SKIN, 0.05, RW + 0.2); }
            if (s.fem) m.Cap(up(V(0.28, 0.86, q * 0.19)), up(V(0.33, 0.85, q * 0.19)), 0.17, 0.15, SKIN, 0.08);
            else if (bare) for (int i = 0; i < 4; i++) { var a0 = up(V(0.10 + 0.30 * Math.Cos(0.4), 0.52 + i * 0.12, q * 0.16)); m.Cap(a0, up(V(0.06, 0.56 + i * 0.12, q * 0.50)), 0.045, 0.04, SKIN, 0.05, RW); } // rusuk menonjol
        }
        m.Cap(up(V(-0.02, 1.22, 0)), up(V(0.15, 1.62, 0)), 0.18 * bk, 0.155 * Math.Sqrt(bk), SKIN, 0.10, RW + 0.15, BL);
        foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.10, 1.26, q * 0.07)), up(V(0.22, 1.60, q * 0.12)), 0.045, 0.04, SKIN, 0.04, RW + 0.3);
        m.Cap(P + hz0 * -0.18, P + hz0 * 0.18, 0.33 * bk, 0.33 * bk, SKIN, 0.12);

        // ---- kepala
        double HS = s.head; var ho = up(V(0.17, 1.74, 0)); double lv = o.lean * 0.35 + o.hp; Func<V3, V3> hp = l => ho + BossHD.Rot(l * HS, lv, o.twist * 0.6 + o.hy, o.roll * 0.4 + o.hr); var hz = (hp(V(0, 0, 1)) - ho).N; var hup = (hp(V(0, 1, 0)) - ho).N;
        double ja = Rad(4 + o.jaw * 34); var hg = V(0.02, -0.08, 0); Func<V3, V3> jw = l => { var r = l - hg; return hp(hg + V(r.x * Math.Cos(ja) + r.y * Math.Sin(ja), -r.x * Math.Sin(ja) + r.y * Math.Cos(ja), r.z)); };
        m.Cap(hp(V(-0.10, 0.12, 0)), hp(V(0.08, 0.14, 0)), 0.262 * HS, 0.245 * HS, SKIN, 0.08, s.skull ? 0.9 : RW, BL * 0.6, 0.86, hz);
        m.Cap(hp(V(0.262, 0.105, -0.11)), hp(V(0.262, 0.105, 0.11)), 0.056 * HS, 0.056 * HS, SKIN, 0.06, RW);                     // alis
        m.Cap(hp(V(0.16, -0.04, 0)), hp(V(0.285, -0.06, 0)), 0.155 * HS, 0.115 * HS, SKIN, 0.06, RW + 0.2, BL);                     // rahang atas
        if (!s.noNose) { m.Cap(hp(V(0.32, 0.055, 0)), hp(V(0.375, -0.025, 0)), 0.026 * HS, 0.042 * HS, SKIN, 0.03, RW); }
        else m.Carve(hp(V(0.395, 0.00, 0)), 0.045 * HS, 0.02, 1);
        foreach (int q in new[] { 1, -1 })
        {
            m.Cap(hp(V(0.12, 0.0, q * 0.165)), hp(V(0.26, -0.015, q * 0.125)), 0.058 * HS, 0.052 * HS, SKIN, 0.04, RW + 0.1);           // tulang pipi
            if (!s.jawless) { m.Cap(jw(V(0.0, -0.10, q * 0.155)), jw(V(0.30, -0.215, q * 0.07)), 0.056 * HS, 0.05 * HS, SKIN, 0.04, RW + 0.25, BL); m.Cap(hp(V(0.05, 0.0, q * 0.175)), jw(V(0.10, -0.14, q * 0.15)), 0.045 * HS, 0.038 * HS, SKIN, 0.05, RW + 0.3, BL); }
            m.Cap(hp(V(-0.04, 0.085, q * 0.222)), hp(V(-0.055, 0.0, q * 0.222)), 0.042 * HS, 0.028 * HS, SKIN, 0.02, RW, 0, 0.6, hz);   // telinga
            m.Carve(hp(V(0.318, 0.035, q * 0.098)), 0.074 * HS, 0.018, 1);                                                             // rongga mata
        }
        if (!s.jawless) { m.Cap(jw(V(0.30, -0.22, -0.05)), jw(V(0.30, -0.22, 0.05)), 0.054 * HS, 0.054 * HS, SKIN, 0.03, RW + 0.2, BL); m.Cap(jw(V(0.04, -0.15, 0)), jw(V(0.23, -0.17, 0)), 0.07 * HS, 0.05 * HS, GUM, 0.02, 0, 0, 1.2, hz); }
        else { m.Cap(hp(V(0.08, -0.12, 0)), hp(V(0.20, -0.36, 0)), 0.06 * HS, 0.025 * HS, GUM, 0.03); m.Cap(hp(V(0.08, -0.10, -0.06)), hp(V(0.08, -0.10, 0.06)), 0.09 * HS, 0.09 * HS, GUM, 0.04); }
        m.Carve(hp(V(0.27, -0.145, 0)), (0.045 + 0.03 * o.jaw) * HS, 0.03, 1);
        m.Layer(9);
        foreach (int q in new[] { 1, -1 }) m.Ball(hp(V(0.262, 0.034, q * 0.097)), 0.034 * HS, EYE, 0.01);
        for (int i = -4; i <= 4; i++)
        {
            if ((i * 7 + s.seed) % 5 == 0) continue; double q = i / 4.0, x = 0.372 - 0.11 * q * q, z = q * 0.10; m.Cap(hp(V(x, -0.105, z)), hp(V(x + 0.004, -0.150, z)), 0.019 * HS, 0.013 * HS, TEETH, 0.005);
            if (!s.jawless) m.Cap(jw(V(x - 0.035, -0.18, z * 0.9)), jw(V(x - 0.03, -0.135, z * 0.9)), 0.018 * HS, 0.012 * HS, TEETH, 0.005);
        }
        if (s.skull) { m.Cap(hp(V(-0.05, 0.24, 0.06)), hp(V(0.10, 0.23, 0.07)), 0.155 * HS, 0.15 * HS, BONE, 0.02, 0, 0.6); }

        // ---- rambut / penutup kepala
        Hair(m, s, o, hp, hz, rnd, HS);
        var hf = (hp(V(1, 0, 0)) - ho).N;
        if (s.ncap)
        {   // topi perawat putih terlipat di atas sanggul, dijepit di kedua sisi
            m.Layer(4); m.Cap(hp(V(-0.06, 0.36, -0.17)), hp(V(-0.06, 0.36, 0.17)), 0.085 * HS, 0.085 * HS, TOP2, 0.02, 0, 0.15, 2.4, hf);
            m.Cap(hp(V(0.02, 0.40, -0.15)), hp(V(0.02, 0.40, 0.15)), 0.05 * HS, 0.05 * HS, TOP2, 0.015, 0, 0.1, 2.0, hf);
            m.Layer(9); foreach (int q in new[] { 1, -1 }) m.Ball(hp(V(-0.02, 0.30, q * 0.18)), 0.016 * HS, METAL, 0.005);
            m.Cap(hp(V(-0.30, 0.16, -0.06)), hp(V(-0.30, 0.16, 0.06)), 0.11 * HS, 0.11 * HS, HAIR, 0.03); // sanggul
        }
        if (s.surg)
        {   // masker bedah melorot ke leher, talinya ke telinga
            m.Layer(9); m.Cap(hp(V(0.20, -0.36, -0.10)), hp(V(0.20, -0.36, 0.10)), 0.10 * HS, 0.10 * HS, TOP2, 0.02, 0, 0.6, 1.9, hf);
            foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.20, -0.34, q * 0.15)), hp(V(-0.04, 0.02, q * 0.225)), 0.010, 0.010, TOP2, 0.004);
        }

        // ---- luka terbuka di perut/dada: rusuk dan isi perut terlihat menembus baju
        if (s.ribs)
        {
            m.Carve(up(V(0.44, 0.74, 0.20)), 0.27, 0.03, 1 | 2 | 8); m.Carve(up(V(0.44, 0.52, 0.12)), 0.20, 0.03, 1 | 2 | 8); m.Layer(9);
            for (int i = 0; i < 4; i++) { V3 q = new V3(); for (int j = 0; j <= 4; j++) { double a = Rad(-8 + j * 19); var c = up(V(0.06 + 0.35 * Math.Cos(a), 0.58 + i * 0.115 - 0.05 * Math.Cos(a), 0.04 + 0.46 * Math.Sin(a))); if (j > 0) m.Cap(q, c, 0.028, 0.027, BONE, 0.01, 0, 0.8); q = c; } }
            m.Cap(up(V(0.10, 0.45, 0.10)), up(V(0.12, 0.95, 0.12)), 0.20, 0.20, GUM, 0.02); for (int i = 0; i < 4; i++) m.Cap(up(V(0.30 - i * 0.02, 0.46 - i * 0.05, 0.04 + i * 0.06)), up(V(0.36 - i * 0.02, 0.40 - i * 0.07, 0.14 + i * 0.04)), 0.06, 0.055, GUM, 0.02);
        }

        // ---- lengan
        var tops = new List<Action>(); bool longS = tp == "plaid" || tp == "suit" || tp == "hoodie" || tp == "armor" || tp == "coat" || tp == "guard", shortS = tp == "tee" || tp == "hivis" || tp == "scrubs" || dress; int sleeveM = tp == "hivis" ? TOP2 : TOP, jackL = tp == "armor" || tp == "hivis" || tp == "tee" || tp == "guard" || tp == "scrubs" || dress ? 1 : 3;
        for (int n = 0; n < 2; n++)
        {
            int q = n == 0 ? 1 : -1; double ar = 0.165 * s.arm * (s.fem ? 0.85 : 1), l0 = 0.82 * Math.Sqrt(s.sh), l1 = 0.80 * Math.Sqrt(s.sh); var sh = up(V(0.0, 1.14 + br, q * SW)); var hd = sh + (n == 0 ? o.h0 : o.h1) * Math.Sqrt(s.sh); var el = BossHD.Ik(sh, ref hd, l0, l1, V(-0.7, -0.35, q * 0.55)); bool cut = s.stump == n;
            var fw = (hd - el).N; var uw = (el - sh).N; var sd = uw.Cross(fw); sd = sd.Len < 0.05 ? V(0, 0, q) : sd.N;
            m.Layer(0); m.Cap(sh, V3.Lerp(sh, el, 0.5), ar * 1.12, ar * 1.0, SKIN, 0.10, RW); m.Cap(V3.Lerp(sh, el, 0.4), el, ar * 0.98, ar * 0.82, SKIN, 0.06, RW, BL * 0.5);
            if (s.arm > 1.3) { var bi = sd.Cross(uw).N; m.Cap(V3.Lerp(sh, el, 0.25) - bi * (ar * 0.4), V3.Lerp(sh, el, 0.8) - bi * (ar * 0.3), ar * 0.8, ar * 0.6, SKIN, 0.07, RW + 0.1); m.Cap(V3.Lerp(sh, el, 0.3) + bi * (ar * 0.4), V3.Lerp(sh, el, 0.75) + bi * (ar * 0.3), ar * 0.75, ar * 0.55, SKIN, 0.07, RW + 0.2); }
            if (cut) { var st = V3.Lerp(el, hd, 0.28); m.Cap(el, st, ar * 0.82, ar * 0.80, SKIN, 0.05, 0.9, 1); m.Layer(9); m.Cap(V3.Lerp(el, hd, 0.2), V3.Lerp(el, hd, 0.52), 0.042, 0.03, BONE, 0.01, 0, 0.8); m.Cap(V3.Lerp(el, hd, 0.2) + sd * 0.06, V3.Lerp(el, hd, 0.42) + sd * 0.07, 0.034, 0.02, BONE, 0.01, 0, 0.9); m.Cap(st, st + fw * 0.02, ar * 0.72, ar * 0.6, GUM, 0.01); }
            else
            {
                m.Cap(el, V3.Lerp(el, hd, 0.35), ar * 0.82, ar * 0.90, SKIN, 0.06, RW + 0.1, BL * 0.6); m.Cap(V3.Lerp(el, hd, 0.35), hd, ar * 0.88, ar * 0.56, SKIN, 0.06, RW + 0.15, BL);
                var cd = (n == 0 ? o.c0 : o.c1).N; var ac = V(0, 0, q) - cd * (cd.z * q); ac = ac.Len < 0.1 ? V(1, 0, 0) : ac.N; var fwd = cd.Cross(ac) * (double)q; double hs = 0.5 + 0.5 * s.arm; var pl = hd + cd * (0.12 * hs); m.Layer(0);
                m.Cap(hd, pl, 0.095 * hs, 0.105 * hs, SKIN, 0.05, RW, BL, 1.22, ac);
                for (int f = 0; f < 4; f++)
                {
                    double a = (f - 1.5) * 0.20, cv = o.curl, fs = f == 3 ? 0.82 : f == 1 ? 1.08 : 1; var d0 = (cd + ac * a + fwd * (cv * 0.35)).N; var d1 = (d0 + fwd * cv).N; var k0 = pl + ac * ((f - 1.5) * 0.062 * hs) + cd * (0.05 * hs); var k1 = k0 + d0 * (0.14 * hs * fs); var k2 = k1 + d1 * (0.12 * hs * fs);
                    m.Cap(k0, k1, 0.042 * hs, 0.037 * hs, SKIN, 0.018, RW, BL); m.Cap(k1, k2, 0.037 * hs, 0.026 * hs, SKIN, 0.015, RW + 0.1, 1); m.Layer(9); m.Cap(k2 - d1 * 0.01, k2 + d1 * (0.05 * hs), 0.021 * hs, 0.006, BONE, 0.005, 0, 0.5); m.Layer(0);
                }
                { var th = (cd * 0.7 + fwd * 0.35 - ac * 0.75).N; var k0 = hd + cd * (0.03 * hs) + fwd * (0.02 * hs) - ac * (0.06 * hs); var k1 = k0 + th * (0.13 * hs); m.Cap(k0, k1, 0.046 * hs, 0.04 * hs, SKIN, 0.025, RW, BL); m.Cap(k1, k1 + (th + cd).N * (0.09 * hs), 0.038 * hs, 0.024 * hs, SKIN, 0.015, RW, BL); }
            }
            if (longS)
            {
                double er = ar + 0.045, en = cut ? 0.12 : 0.80 - 0.14 * R(); m.Layer(jackL); m.Cap(sh, V3.Lerp(sh, el, 0.55), er * 1.14, er * 1.0, sleeveM, 0.09, 0, BL * 0.5); m.Cap(V3.Lerp(sh, el, 0.5), el, er, er * 0.92, sleeveM, 0.05, 0, BL * 0.5); m.Cap(el, V3.Lerp(el, hd, en), er * 0.96, er * 0.84, sleeveM, 0.05, 0, BL);
                for (int i = 0; i < 5; i++) { double a = i * 1.257 + R(); var rd = (sd * Math.Cos(a) + sd.Cross(fw) * Math.Sin(a)) * (er * 0.72); m.Cap(V3.Lerp(el, hd, en) + rd, V3.Lerp(el, hd, en + 0.05 + 0.12 * R()) + rd * 1.05, 0.045, 0.012, sleeveM, 0.03, 0, 1); }
            }
            else if (shortS)
            {
                double er = ar + 0.05, en = 0.46 + 0.1 * R(); m.Layer(1); m.Cap(sh, V3.Lerp(sh, el, en), er * 1.12, er * 1.12, sleeveM, 0.09, 0, BL * 0.5);
                for (int i = 0; i < 5; i++) { double a = i * 1.257 + R(); var rd = (sd * Math.Cos(a) + sd.Cross(uw) * Math.Sin(a)) * (er * 0.95); m.Cap(V3.Lerp(sh, el, en) + rd, V3.Lerp(sh, el, en + 0.06 + 0.14 * R()) + rd * 1.05, 0.05, 0.014, sleeveM, 0.03, 0, 1); }
            }
        }

        // ---- baju
        Action<int, int, double, double, double> torso = (lay, mat, g, hem, k) => // lapisan kain mengikuti badan, g = tebal, hem = panjang ke bawah
        {
            m.Layer(lay); m.Cap(up(V(0.02, 0.64, 0)), up(V(0.03 + br * 0.4, 1.06 + br, 0)), tr * 0.99 + g + br * 0.4, tr * 1.00 + g + br * 0.4, mat, k, 0, BL, 1.34 * bw * Math.Sqrt(s.sh), zz); m.Cap(lo(V(0.01, 0.20 - hem * 1.2, 0)), up(V(0.03, 0.60, 0)), 0.345 * bk + g, 0.35 * bk + g, mat, k, 0, BL * 0.8, 1.24, zz);
            if (ft > 0.01) m.Cap(lo(V(0.10 + 0.30 * ft, 0.22, 0)), up(V(0.10 + 0.30 * ft, 0.62, 0)), 0.36 + 0.62 * ft + g, 0.34 + 0.56 * ft + g + br, mat, k + 0.05, 0, BL * 0.7, 1.08, zz); if (ft > 0.01) m.Cap(up(V(0.20 * ft + 0.05, 0.98, -0.22)), up(V(0.20 * ft + 0.05, 0.98, 0.22)), 0.34 + 0.30 * ft + g, 0.34 + 0.30 * ft + g, mat, 0.16, 0, BL * 0.6); if (s.fem) foreach (int q in new[] { 1, -1 }) m.Ball(up(V(0.31, 0.85, q * 0.19)), 0.165 + g, mat, 0.12);
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(-0.07, 1.30, q * 0.14)), up(V(0, 1.17 + br, q * SW * 0.95)), 0.165 * bk + g, 0.19 * bk * s.arm + g, mat, 0.12);
            for (int i = 0; i < 11; i++) { double a = i * 0.571 + 0.2 * R(), rx = 0.33 * bk + g * 0.8, ln = 0.06 + 0.20 * R(); var b0 = lo(V(0.01 + rx * Math.Cos(a), 0.02 - hem * 1.2, rx * 1.2 * Math.Sin(a))); m.Cap(b0, b0 + V(-0.02 + o.sway * 0.1, -ln, 0), 0.075, 0.016, mat, 0.05, 0, 1); }
        };
        if (tp == "tee" || tp == "hivis") torso(1, tp == "hivis" ? TOP2 : TOP, 0.045, 0.10, 0.12);
        else if (tp == "scrubs")
        {   // baju jaga: lengan pendek, kerah V, saku dada, ujung baju menutup pinggul
            torso(1, TOP, 0.05, 0.16, 0.12); m.Carve(up(V(0.50, 1.20, 0)), 0.17, 0.02, 2);
            m.Layer(9); m.Cap(up(V(0.43 * bk + 0.3 * ft, 0.92, 0.19)), up(V(0.43 * bk + 0.3 * ft, 0.78, 0.19)), 0.075, 0.075, TOP, 0.015, 0, 0.3, 2.2, V(1, 0, 0));
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.30, 1.30, q * 0.13)), up(V(0.47, 1.06, q * 0.015)), 0.035, 0.03, TOP, 0.01, 0, 0.2, 1.6, zz); // tepi kerah V
        }
        else if (tp == "guard")
        {   // seragam satpam: kemeja lengan panjang, kerah, tutup bahu, lencana, sabuk & pentungan
            torso(1, TOP, 0.05, 0.06, 0.12); m.Layer(3);
            foreach (int q in new[] { 1, -1 }) { m.Cap(up(V(0.05, 1.40, q * 0.15)), up(V(0.33, 1.22, q * 0.13)), 0.07, 0.05, TOP, 0.03, 0, 0.2, 1.8, zz); m.Cap(up(V(0.16, 1.17 + br, q * SW * 0.62)), up(V(-0.16, 1.18 + br, q * SW * 0.62)), 0.055, 0.055, TOP2, 0.02, 0, 0.2, 2.2, zz); }
            m.Layer(9); m.Ball(up(V(0.46 * bk + 0.3 * ft, 0.98, 0.20)), 0.055, METAL, 0.01); m.Cap(up(V(0.45 * bk + 0.3 * ft, 0.92, -0.20)), up(V(0.45 * bk + 0.3 * ft, 0.84, -0.20)), 0.06, 0.06, TOP2, 0.015, 0, 0.3, 2.2, V(1, 0, 0));
            for (int i = 0; i < 5; i++) m.Ball(up(V(0.47 * bk + 0.3 * ft, 0.42 + i * 0.19, 0.0)), 0.022, METAL, 0.005);
            for (int i = 0; i < 14; i++) { double a0 = i * 0.4488, a1 = a0 + 0.4488; m.Cap(lo(V(0.02 + 0.38 * bk + 0.3 * ft * Math.Max(0, Math.Cos(a0)), 0.18, 0.46 * bk * Math.Sin(a0))), lo(V(0.02 + 0.38 * bk + 0.3 * ft * Math.Max(0, Math.Cos(a1)), 0.18, 0.46 * bk * Math.Sin(a1))), 0.05, 0.05, SOLE, 0.02); }
            m.Ball(lo(V(0.40 * bk + 0.3 * ft, 0.18, 0)), 0.06, METAL, 0.01); m.Cap(lo(V(0.0, 0.14, -0.50 * bk)), lo(V(0.06, -0.50, -0.56 * bk)), 0.042, 0.038, SOLE, 0.01);
        }
        else if (tp == "tank") { m.Layer(1); m.Cap(up(V(0.02, 0.64, 0)), up(V(0.03, 0.94 + br, 0)), tr * 0.99 + 0.04, tr * 0.98 + 0.04, TOP, 0.12, 0, BL, 1.30 * bw * Math.Sqrt(s.sh), zz); m.Cap(lo(V(0.01, -0.08, 0)), up(V(0.03, 0.56, 0)), 0.385 * bk, 0.385 * bk, TOP, 0.12, 0, BL, 1.24, zz); if (ft > 0.01) m.Cap(lo(V(0.10 + 0.30 * ft, 0.30, 0)), up(V(0.10 + 0.30 * ft, 0.66, 0)), 0.40 + 0.62 * ft, 0.38 + 0.56 * ft + br, TOP, 0.15, 0, BL, 1.08, zz);
            foreach (int q in new[] { 1, -1 }) { m.Cap(up(V(0.28 * bk, 1.12, q * 0.24)), up(V(-0.02, 1.36, q * 0.26)), 0.06, 0.06, TOP, 0.04, 0, 0.3, 1.6, zz); m.Cap(up(V(-0.02, 1.36, q * 0.26)), up(V(-0.28 * bk, 1.1, q * 0.24)), 0.06, 0.06, TOP, 0.04, 0, 0.3, 1.6, zz); }
            for (int i = 0; i < 9; i++) { double a = i * 0.7 + R(), rx = 0.36 * bk + 0.3 * ft; var b0 = lo(V(0.02 + 0.3 * ft + rx * Math.Cos(a), -0.16, rx * 1.2 * Math.Sin(a))); m.Cap(b0, b0 + V(0, -0.08 - 0.2 * R(), 0), 0.07, 0.014, TOP, 0.05, 0, 1); } }
        else if (dress)
        {
            torso(1, TOP, 0.035, 0.0, 0.12); m.Layer(1); var kn = P + V(0.10 + o.sway * 0.06, -0.78, 0); m.Cap(P + V(0, 0.05, 0), kn, 0.43, 0.58, TOP, 0.14, 0, BL, 1.04, hz0); for (int i = 0; i < 14; i++) { double a = i * 0.449; var b0 = kn + V(0.49 * Math.Cos(a), -0.16, 0.52 * Math.Sin(a)); m.Cap(b0 + V(0, 0.2, 0), b0 + V(0.02 * Math.Cos(a), -0.10 - 0.30 * R(), 0), 0.10, 0.02, TOP, 0.06, 0, 1); }
            m.Carve(kn + V(0, -0.62, 0), 0.50, 0.04, 2);
        }
        else if (longS)
        {
            if (tp == "armor") torso(1, TOP, 0.045, 0.05, 0.12);
            else if (tp == "hoodie") { torso(3, TOP, 0.065, 0.10, 0.12); m.Layer(3); m.Cap(up(V(0.40 * bk, 0.42, -0.16)), up(V(0.40 * bk, 0.42, 0.16)), 0.09, 0.09, TOP, 0.06); if (s.hair != "hood") m.Cap(up(V(-0.24, 1.36, -0.12)), up(V(-0.24, 1.36, 0.12)), 0.17, 0.17, TOP, 0.08); m.Layer(9); foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.40, 1.16, q * 0.08)), up(V(0.50, 0.88 + q * 0.05, q * 0.09)), 0.014, 0.014, TOP2, 0.01); }
            else // jaket terbuka di depan, kaos/kemeja di dalam
            {
                torso(1, TOP2, 0.03, 0.02, 0.12); torso(3, TOP, 0.075, tp == "coat" ? 0.22 : 0.16, 0.12); for (int i = 0; i < 6; i++) m.Carve(up(V(0.60 * Math.Max(1, bk * 0.9) + 0.5 * ft, 0.02 + i * 0.22, 0.02)), 0.27 + 0.02 * i, 0.03, 8);
                foreach (int q in new[] { 1, -1 }) { m.Layer(3); m.Cap(up(V(0.12, 1.38, q * 0.16)), up(V(0.45 * bk, 0.86, q * 0.20)), 0.065, 0.05, TOP, 0.03, 0, 0.3, 1.8, zz); } // kerah
                if (tp == "suit") { m.Layer(9); m.Cap(up(V(0.30, 1.30, 0.01)), up(V(0.44, 1.10, 0.01)), 0.05, 0.035, HIVIS, 0.01); m.Cap(up(V(0.44, 1.10, 0.01)), up(V(0.47, 0.55, 0.05)), 0.035, 0.065, HIVIS, 0.01); }
                if (tp == "coat") foreach (int q in new[] { 1, -1 }) { m.Layer(3); var kf = (q > 0 ? o.f0 : o.f1); for (int i = 0; i < 3; i++) { var b0 = P + V(-0.26 + i * 0.22, 0.05, q * 0.28); var b1 = P + V(-0.34 + i * 0.22 + kf.x * 0.35 + o.sway * 0.1, -1.0 - 0.12 * R(), q * 0.36); m.Cap(b0, b1, 0.17, 0.15, TOP, 0.12, 0, BL); } }
            }
        }
        if (tp == "armor")
        {
            m.Layer(3); m.Cap(up(V(0.04, 0.56, 0)), up(V(0.05, 1.02 + br, 0)), tr + 0.10, tr + 0.085, GEAR, 0.04, 0, BL * 0.6, 1.22, zz); foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.24, 1.14, q * 0.30)), up(V(-0.26, 1.14, q * 0.30)), 0.09, 0.09, GEAR, 0.05, 0, 0, 1.4, zz);
            m.Layer(9); for (int i = 0; i < 4; i++) { double z = -0.30 + i * 0.20; m.Cap(up(V(0.50 * bk, 0.52, z)), up(V(0.50 * bk, 0.70, z)), 0.078, 0.078, GEAR, 0.02, 0, 0.3); m.Cap(up(V(0.56 * bk, 0.70, z - 0.03)), up(V(0.56 * bk, 0.70, z + 0.03)), 0.03, 0.03, METAL, 0.01); } m.Cap(up(V(0.46 * bk, 0.98, 0.22)), up(V(0.46 * bk, 1.16, 0.22)), 0.06, 0.06, METAL, 0.01); m.Cap(up(V(0.46 * bk, 1.16, 0.25)), up(V(0.42 * bk, 1.50, 0.26)), 0.012, 0.010, METAL, 0.01);
            for (int i = 0; i < 14; i++) { double a0 = i * 0.4488, a1 = a0 + 0.4488; m.Cap(lo(V(0.02 + 0.40 * bk * Math.Cos(a0), 0.16, 0.49 * bk * Math.Sin(a0))), lo(V(0.02 + 0.40 * bk * Math.Cos(a1), 0.16, 0.49 * bk * Math.Sin(a1))), 0.055, 0.055, SHOE, 0.02); }
        }
        if (tp == "hivis") { m.Layer(3); m.Cap(up(V(0.02, 0.46, 0)), up(V(0.04, 1.02 + br, 0)), tr + 0.10 + ft * 0.7, tr + 0.095 + ft * 0.25, HIVIS, 0.05, 0, BL * 0.7, 1.42, zz); for (int i = 0; i < 5; i++) m.Carve(up(V(0.62 + 0.6 * ft, 0.26 + i * 0.24, 0.0)), 0.16 + 0.02 * i, 0.03, 8); }
        if (s.pack) { m.Layer(3); m.Cap(up(V(-0.52 * bk, 0.52, 0)), up(V(-0.50 * bk, 1.06, 0)), 0.24, 0.21, GEAR, 0.05, 0, 0.2, 1.5, zz); m.Cap(up(V(-0.74 * bk, 0.56, -0.12)), up(V(-0.74 * bk, 0.56, 0.12)), 0.11, 0.11, GEAR, 0.04); foreach (int q in new[] { 1, -1 }) { m.Layer(9); m.Cap(up(V(-0.30, 1.28, q * 0.30)), up(V(0.28, 1.20, q * 0.30)), 0.045, 0.045, GEAR, 0.02, 0, 0, 1.6, zz); m.Cap(up(V(0.28, 1.20, q * 0.30)), up(V(0.36 * bk, 0.72, q * 0.40)), 0.045, 0.04, GEAR, 0.02, 0, 0, 1.6, zz); } }
        if (s.boil)
        {
            m.Layer(9); for (int i = 0; i < 34; i++) { double a = -0.9 + 3.2 * R(), h = 0.02 + 1.0 * R(), rr = 0.36 + 0.60 * ft * Math.Sqrt(Math.Max(0.1, 1 - Math.Pow((h - 0.40) / 0.95, 2))); m.Ball(up(V(0.10 + 0.30 * ft + rr * Math.Cos(a), h, rr * 1.08 * Math.Sin(a))), (0.05 + 0.10 * R() * R()) * (1 + br * 2 * Math.Sin(i * 1.9)), BOIL, 0.02); }
            m.Carve(up(V(0.10 + 0.95 * ft + 0.2, 0.36, 0.16)), 0.24, 0.05, 1 | 2); m.Cap(up(V(0.30 + 0.5 * ft, 0.28, 0.12)), up(V(0.30 + 0.5 * ft, 0.46, 0.20)), 0.27, 0.27, GUM, 0.02);
        }

        if (s.steth)
        {   // stetoskop melingkar di leher, ujungnya menggantung di dada
            m.Layer(9); V3 q0 = up(V(-0.12, 1.40, 0));
            foreach (int q in new[] { 1, -1 })
            {
                var a = up(V(0.08, 1.34, q * 0.21)); var b = up(V(0.38 * bk, 1.10, q * 0.20)); var c = up(V(0.46 * bk + 0.3 * ft, q > 0 ? 0.70 : 0.86, q * 0.14));
                m.Cap(q0, a, 0.022, 0.022, SOLE, 0.01); m.Cap(a, b, 0.022, 0.022, SOLE, 0.01); m.Cap(b, c, 0.022, 0.02, SOLE, 0.01);
                if (q > 0) { m.Cap(c, c + V(0.01, -0.04, 0), 0.06, 0.06, METAL, 0.01, 0, 0, 1.8, V(1, 0, 0)); } else m.Ball(c, 0.03, METAL, 0.01);
            }
        }
        if (s.badge)
        {   // kartu pengenal bertali
            m.Layer(9); var k = up(V(0.47 * bk + 0.3 * ft, 0.80, -0.08));
            foreach (int q in new[] { 1, -1 }) m.Cap(up(V(0.10, 1.36, q * 0.17)), k + V(0, 0.09, q * 0.03), 0.015, 0.015, GEAR, 0.005);
            m.Cap(k + V(0, 0.08, 0), k - V(0, 0.08, 0), 0.06, 0.06, TOP2, 0.01, 0, 0.2, 2.6, V(1, 0, 0));
        }

        // ---- kaki
        if (s.crawl) { Stub(m, s, o, P, rnd); m.Done(); return m; }
        for (int n = 0; n < 2; n++)
        {
            int q = n == 0 ? 1 : -1; double lr = (s.fem ? 0.92 : 1) * (0.5 + 0.5 * bk) * (1 + 0.35 * ft), wd = 0.23 * (0.6 + 0.4 * bk) + 0.14 * ft; var hip = P + BossHD.Rot(V(0, -0.06, q * wd), 0, o.twist * 0.3, 0); var f = n == 0 ? o.f0 : o.f1; f.z *= (0.6 + 0.4 * bk) + 0.4 * ft; double te = Rad(n == 0 ? o.t0 : o.t1); var an = f + V(-0.05 - 0.16 * Math.Sin(te), 0.20 + 0.28 * Math.Sin(Math.Abs(te)), 0); var kn = BossHD.Ik(hip, ref an, 1.0 * s.leg, 0.97 * s.leg, V(1, 0.1, q * 0.18));
            m.Layer(0); m.Cap(hip, kn, 0.235 * lr, 0.165 * lr, SKIN, 0.10, RW, BL * 0.4); var cf = V3.Lerp(kn, an, 0.32) + V(-0.06, 0, 0); m.Cap(kn, an, 0.155 * lr, 0.095 * lr, SKIN, 0.08, RW + 0.1, BL * 0.5); m.Cap(cf + V(0, 0.12, 0), cf - V(0, 0.16, 0), 0.125 * lr, 0.10 * lr, SKIN, 0.08, RW);
            var td = V(Math.Cos(te), -Math.Sin(te), 0); double fs = 0.75 + 0.25 * bk; var he = an + V(-0.07, -0.07, 0) * fs; var tb = an + td * (0.27 * fs) + V(0, -0.10 * fs, 0);
            if (s.shoes) { m.Layer(5); m.Cap(he, tb, 0.125 * fs, 0.105 * fs, SHOE, 0.06, 0, 0.3, 1.12, V(0, 0, 1)); m.Cap(an + V(-0.01, 0.10, 0), an + V(-0.01, -0.03, 0), 0.125 * fs, 0.13 * fs, SHOE, 0.06); m.Layer(9); m.Cap(he + V(0, -0.095 * fs, 0), tb + V(0.01, -0.075 * fs, 0), 0.05 * fs, 0.045 * fs, SOLE, 0.01, 0, 0, 2.3, V(0, 0, 1)); for (int i = 0; i < 3; i++) { var lc = V3.Lerp(he, tb, 0.55 + i * 0.13) + V(0, 0.115 * fs, 0); m.Cap(lc + V(0, 0, -0.05), lc + V(0, 0, 0.05), 0.013, 0.013, TOP2, 0.01); } }
            else { m.Layer(0); m.Cap(he, tb, 0.095 * fs, 0.08 * fs, SKIN, 0.05, RW, BL, 1.25, V(0, 0, 1)); for (int i = 0; i < 5; i++) { double z = (i - 2) * 0.042 * fs; m.Cap(tb + V(0, 0, z), tb + td * ((0.10 - Math.Abs(i - 1) * 0.012) * fs) + V(0, -0.02, z * 1.2), 0.034 * fs, 0.028 * fs, SKIN, 0.015, RW, 0.4); } }
            // celana
            if (s.bottom == "jeans" || s.bottom == "cargo" || s.bottom == "torn" || s.bottom == "shorts" || s.bottom == "slacks")
            {
                double g = s.bottom == "cargo" ? 0.075 : 0.045, en = s.bottom == "torn" ? (n == 0 ? 0.45 : 0.92) : 0.92; m.Layer(2); m.Cap(hip + V(0, 0.05, 0), V3.Lerp(hip, kn, 0.6), 0.235 * lr + g, 0.205 * lr + g, PANTS, 0.12, 0, BL * 0.4); V3 e0, e1; double rr;
                if (s.bottom == "shorts") { e0 = V3.Lerp(hip, kn, 0.6); e1 = V3.Lerp(hip, kn, 0.92); rr = 0.20 * lr + g; m.Cap(e0, e1, 0.205 * lr + g, rr, PANTS, 0.10, 0, BL * 0.4); }
                else { m.Cap(V3.Lerp(hip, kn, 0.55), kn, 0.205 * lr + g, 0.165 * lr + g, PANTS, 0.08, 0, BL * 0.5); e0 = kn; e1 = V3.Lerp(kn, an, en); rr = 0.125 * lr + g; m.Cap(kn, e1, 0.165 * lr + g, rr, PANTS, 0.07, 0, BL * 0.5); if (en > 0.9) m.Cap(e1 + V(-0.02, 0.10, 0), e1 + V(0.02, 0.02, 0), rr * 1.08, rr * 1.12, PANTS, 0.05); m.Cap(kn + V(0.02, 0.10, -0.06), kn + V(0.02, 0.09, 0.06), 0.15 * lr + g, 0.15 * lr + g, PANTS, 0.05); } // kerutan lutut
                for (int i = 0; i < 6; i++) { double a = i * 1.047 + R(); var rd = V(Math.Cos(a) * rr * 0.8, 0, Math.Sin(a) * rr * 0.8); var dn = (e1 - e0).N; m.Cap(e1 + rd, e1 + rd + dn * (0.05 + 0.13 * R() * (en < 0.9 || s.bottom == "shorts" ? 1.5 : 0.5)), 0.05, 0.014, PANTS, 0.03, 0, 0.8); }
                if (s.bottom == "cargo") { m.Layer(9); var pk = V3.Lerp(hip, kn, 0.62) + V(0.02, 0, q * (0.225 * lr + g)); m.Cap(pk + V(0, 0.08, 0), pk - V(0, 0.08, 0), 0.07, 0.07, PANTS, 0.02, 0, 0, 1.5, V(1, 0, 0)); if (n == 0) { m.Cap(kn + V(0.17 * lr, 0.04, 0), kn + V(0.17 * lr, -0.08, 0), 0.085, 0.07, GEAR, 0.02, 0, 0, 1.3, V(0, 0, 1)); } }
            }
        }
        m.Layer(2); if (s.bottom == "skirt") { var kn = P + V(0.10 + o.sway * 0.05, -0.56, 0); m.Cap(P + V(0, 0.06, 0), kn, 0.46 + 0.2 * ft, 0.54 + 0.1 * ft, PANTS, 0.12, 0, BL, 1.06, hz0); for (int i = 0; i < 12; i++) { double a = i * 0.52; var b0 = kn + V(0.44 * Math.Cos(a), -0.16, 0.49 * Math.Sin(a)); m.Cap(b0 + V(0, 0.25, 0), b0 + V(0, -0.05 - 0.18 * R(), 0), 0.09, 0.02, PANTS, 0.06, 0, 0.8); } m.Carve(kn + V(0, -0.56, 0), 0.45, 0.04, 4); }
        else if (!dress) { m.Cap(P + hz0 * -0.18, P + hz0 * 0.18, 0.33 * bk + 0.045 + 0.1 * ft, 0.33 * bk + 0.045 + 0.1 * ft, PANTS, 0.14, 0, BL * 0.4); m.Cap(lo(V(0, 0.10, 0)), lo(V(0, 0.16, 0)), 0.365 * bk + 0.1 * ft, 0.365 * bk + 0.1 * ft, PANTS, 0.06, 0, BL * 0.4, 1.2, hz0); m.Layer(9); m.Cap(lo(V(0.40 * bk + 0.3 * ft, 0.12, -0.02)), lo(V(0.40 * bk + 0.3 * ft, 0.12, 0.06)), 0.045, 0.045, METAL, 0.01); }
        m.Done(); return m;
    }

    static void Hair(Model m, ZSpec s, ZPose o, Func<V3, V3> hp, V3 hz, Random rnd, double HS)
    {
        Func<double> R = () => rnd.NextDouble(); string h = s.hair; if (h == "bald") return;
        if (h == "helmet" || h == "hard" || h == "cap" || h == "scrub")
        {
            int mt = h == "cap" ? TOP2 : h == "scrub" ? TOP : HELM; double g = h == "cap" ? 0.030 : h == "scrub" ? 0.028 : 0.062; m.Layer(4); m.Cap(hp(V(-0.10, 0.175, 0)), hp(V(0.07, 0.185, 0)), (0.262 + g) * HS, (0.250 + g) * HS, mt, 0.04, 0, 0.3, (h == "cap" || h == "scrub") ? 0.9 : 0.98, hz);
            m.Carve(hp(V(0.36, -0.17, 0)), 0.33 * HS, 0.02, 16); m.Carve(hp(V(0.06, -0.30, 0)), 0.36 * HS, 0.02, 16); m.Carve(hp(V(-0.26, -0.30, 0)), 0.34 * HS, 0.02, 16); m.Layer(9);
            if (h == "cap") m.Cap(hp(V(0.26, 0.155, 0)), hp(V(0.47, 0.115, 0)), 0.028 * HS, 0.020 * HS, mt, 0.01, 0, 0.2, 7.0, hz);
            else if (h == "hard") { m.Cap(hp(V(0.24, 0.135, 0)), hp(V(0.40, 0.11, 0)), 0.030 * HS, 0.022 * HS, HELM, 0.01, 0, 0, 7.5, hz); m.Cap(hp(V(-0.30, 0.36, 0)), hp(V(0.24, 0.40, 0)), 0.05 * HS, 0.05 * HS, HELM, 0.01); }
            else if (h == "helmet") { m.Cap(hp(V(0.30, 0.27, -0.045)), hp(V(0.30, 0.27, 0.045)), 0.05 * HS, 0.05 * HS, METAL, 0.01); foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.02, 0.06, q * 0.245)), hp(V(0.22, -0.26, q * 0.08)), 0.016, 0.016, GEAR, 0.01); }
            if (s.mask) { m.Cap(hp(V(0.30, -0.06, 0)), hp(V(0.46, -0.10, 0)), 0.11 * HS, 0.08 * HS, SOLE, 0.02); foreach (int q in new[] { 1, -1 }) m.Cap(hp(V(0.36, -0.13, q * 0.10)), hp(V(0.42, -0.17, q * 0.19)), 0.065 * HS, 0.065 * HS, METAL, 0.01); } return;
        }
        if (h == "hood")
        {
            m.Layer(4); m.Cap(hp(V(-0.14, 0.12, 0)), hp(V(0.08, 0.16, 0)), 0.335 * HS, 0.315 * HS, TOP, 0.08, 0, 0.2, 0.95, hz); m.Cap(hp(V(-0.16, 0.08, 0)), hp(V(-0.12, -0.30, 0)), 0.32 * HS, 0.30 * HS, TOP, 0.10, 0, 0.3, 1.0, hz); m.Carve(hp(V(0.42, 0.0, 0)), 0.30 * HS, 0.05, 16); m.Carve(hp(V(0.30, -0.22, 0)), 0.26 * HS, 0.05, 16); return;
        }
        // rambut: tempurung tipis + helai-helai berkelompok
        m.Layer(4); bool lg = h == "long" || h == "pony"; m.Cap(hp(V(-0.12, 0.15, 0)), hp(V(0.06, 0.18, 0)), 0.276 * HS, 0.256 * HS, HAIR, 0.05, 0, 0, 0.88, hz); m.Carve(hp(V(0.36, -0.05, 0)), 0.295 * HS, 0.03, 16); m.Carve(hp(V(0.05, -0.28, 0)), (lg ? 0.22 : 0.30) * HS, 0.04, 16);
        int n = lg ? 26 : h == "messy" ? 26 : 15;
        for (int i = 0; i < n; i++)
        {
            double a = Rad(lg ? 62 + 236.0 * i / (n - 1) : 360.0 * R()), el = lg ? 0.10 + 0.5 * R() : 0.35 + 1.1 * R(); var d = V(Math.Cos(a) * Math.Cos(el), Math.Sin(el), Math.Sin(a) * Math.Cos(el) * 0.88); if (!lg && d.x > 0.55 && d.y < 0.55) continue;
            var b0 = hp(V(-0.03, 0.15, 0) + d * 0.235); var fl = (hp(d) - hp(V(0, 0, 0))).N;
            if (lg) { double ln = h == "pony" ? 0.28 : 0.62 + 0.45 * R(); var mid = b0 + fl * 0.09 + V(0, -ln * 0.45, 0); var en = mid + V(-0.05 + o.sway * 0.10, -ln * 0.55, 0) + fl * 0.02; m.Cap(b0, mid, 0.085 * HS, 0.075 * HS, HAIR, 0.035, 0, 0.1); m.Cap(mid, en, 0.07 * HS, 0.014, HAIR, 0.03, 0, 0.3); }
            else { double ln = h == "messy" ? 0.10 + 0.14 * R() : 0.03 + 0.05 * R(); var dr = (fl + V(-0.25, h == "messy" ? 0.25 : -0.3, 0)).N; m.Cap(b0, b0 + dr * ln, 0.075 * HS, 0.016, HAIR, 0.03); }
        }
        if (h == "pony") { var b0 = hp(V(-0.36, 0.22, 0)); var b1 = b0 + V(-0.16, -0.10, 0); var b2 = b1 + V(-0.04 + o.sway * 0.12, -0.55, 0); m.Cap(b0, b1, 0.07, 0.10, HAIR, 0.04); m.Cap(b1, b2, 0.10, 0.02, HAIR, 0.04); }
    }

    // zombie merangkak: terputus di pinggang, tulang punggung dan usus terseret
    static void Stub(Model m, ZSpec s, ZPose o, V3 P, Random rnd)
    {
        Func<double> R = () => rnd.NextDouble(); m.Layer(0); for (int i = 0; i < 9; i++) { double a = i * 0.7; var b0 = P + V(-0.05, 0.06 + 0.26 * Math.Sin(a), 0.34 * Math.Cos(a)); m.Cap(b0, b0 + V(-0.22 - 0.25 * R(), -0.10 - 0.1 * R(), 0.03), 0.11, 0.03, SKIN, 0.05, 1, 1); }
        m.Layer(9); m.Cap(P + V(0, 0.02, 0), P + V(-0.20, 0, 0), 0.27, 0.20, GUM, 0.02, 0, 0, 1.2, V(0, 0, 1)); V3 q = P + V(-0.10, 0.06, 0);
        for (int i = 0; i < 8; i++) { var c = q + V(-0.135, -0.034 + 0.012 * i * 0.4, 0.03 * Math.Sin(i * 1.1 + o.sway * 1.5)); if (c.y < 0.09) c.y = 0.09; m.Cap(q, c, 0.055 - i * 0.003, 0.05 - i * 0.003, BONE, 0.01, 0, 0.8); m.Cap(c + V(0, 0, -0.11 + i * 0.008), c + V(0, 0, 0.11 - i * 0.008), 0.032, 0.032, BONE, 0.01, 0, 0.8); m.Cap(c, c + V(-0.03, 0.12 - i * 0.008, 0), 0.032, 0.014, BONE, 0.01, 0, 0.7); q = c; }
        for (int k = 0; k < 3; k++) { var c = P + V(-0.12, -0.10, (k - 1) * 0.16); for (int i = 0; i < 9; i++) { var d = c + V(-0.13 - 0.02 * k, i < 2 ? -0.06 : 0, 0.09 * Math.Sin(i * (1.2 + k * 0.25) + k * 2 + o.sway)); if (d.y < 0.075) d.y = 0.075; m.Cap(c, d, 0.066 - i * 0.004, 0.064 - i * 0.004, GUM, 0.01); c = d; } }
    }

    // ------------------------------------------------------------ tekstur
    static void Local(ref Pr q, double x, double y, double z, out double a, out double b, out double c) { double px = x - q.ax, py = y - q.ay, pz = z - q.az; a = px * q.u.x + py * q.u.y + pz * q.u.z + q.seed; b = px * q.v.x + py * q.v.y + pz * q.v.z + q.seed * 1.7; c = px * q.w.x + py * q.w.y + pz * q.w.z; }
    static double RawK(ref Pr q, double a, double b, double c) { if (q.mat != SKIN || q.raw < 0.02) return 0; double n = Fb(a * 3.4, b * 3.4, c * 2.8); return Sm(0.82 - q.raw * 0.46, 0.88 - q.raw * 0.46, n); }
    static double Bump(ref Pr q, double x, double y, double z)
    {
        double a, b, c; Local(ref q, x, y, z, out a, out b, out c); if (Hum) return HBump(ref q, a, b, c);
        switch (q.mat)
        {
            case TOP: case TOP2: case PANTS: case HIVIS: { double wp = Ns(a * 2.4, b * 2.4, c * 2.4 + 7) * 1.6, f = Math.Abs(Ns(a * 1.9 + wp, b * 1.9, c * 5.2 + wp) - 0.5), f2 = Math.Abs(Ns(a * 4.2 + 9, b * 4.2 + wp, c * 8.5) - 0.5); return Sm(0, 0.30, f) * 1.9 + Sm(0, 0.35, f2) * 0.65 + Ns(a * 46, b * 46, c * 46) * 0.10; } // lipatan kain tajam
            case GEAR: return Fb(a * 7, b * 7, c * 7) * 0.7 + 0.22 * Math.Max(0, Math.Sin(c * 42)) + Ns(a * 45, b * 45, c * 45) * 0.12;
            case SHOE: return Fb(a * 9, b * 9, c * 9) * 0.6;
            case HAIR: return Ns(a * 34, b * 34, c * 3.2) * 1.5 + Ns(a * 14, b * 14, c * 2) * 1.2;
            case HELM: return Fb(a * 8, b * 8, c * 8) * 0.30;
            case BONE: case TEETH: return Fb(a * 16, b * 16, c * 6) * 0.45;
            case GUM: return Fb(a * 12, b * 12, c * 9) * 0.9;
            case BOIL: case EYE: case METAL: case SOLE: return Fb(a * 8, b * 8, c * 8) * 0.12;
        }
        double r = RawK(ref q, a, b, c), sk = Fb(a * 7, b * 7, c * 7) * 0.75 + Ns(a * 26, b * 26, c * 26) * 0.22, vn = Math.Abs(Fb(a * 4.2 + 40, b * 4.2, c * 3.6) - 0.5); sk += 0.22 * (1 - Sm(0, 0.045, vn)); double st = Ns(a * 34 + Ns(c * 5, a * 3, 1) * 2, b * 34, c * 4) * 0.8 + Fb(a * 9, b * 9, c * 5) * 0.7; return L(sk, st - 0.5, r);
    }
    static void Set(double[] o, double r, double g, double b) { o[0] = r; o[1] = g; o[2] = b; }
    static void Mix(double[] o, double r, double g, double b, double t) { o[0] = L(o[0], r, t); o[1] = L(o[1], g, t); o[2] = L(o[2], b, t); }
    static void Albedo(ZSpec s, ref Pr q, double x, double y, double z, double[] o, out double gloss, out double em, out double sss)
    {
        if (Hum) { HAlbedo((HSpec)s, ref q, x, y, z, o, out gloss, out em, out sss); return; }
        double a, b, c; Local(ref q, x, y, z, out a, out b, out c); double n1 = Fb(a * 3 + 11, b * 3, c * 3), n2 = Fb(a * 8 + 3, b * 8, c * 8), n3 = Ns(a * 30, b * 30, c * 30); em = 0; sss = 0; gloss = 0.06; double bl = q.blood < 0.02 ? 0 : Sm(0.80 - q.blood * 0.36, 0.90 - q.blood * 0.34, Fb(a * 4.0 + 70, b * 4.0, c * 2.4)), low = 1 - Sm(0.15, 1.1, y);
        switch (q.mat)
        {
            case TOP: case TOP2: case PANTS: case HIVIS:
                {
                    int[] k = q.mat == TOP ? s.topC : q.mat == TOP2 ? s.top2 : q.mat == PANTS ? s.pants : (s.top == "suit" ? new[] { 132, 26, 30 } : new[] { 226, 112, 26 }); double t = 0.80 + 0.36 * Sm(0.3, 0.7, n2); Set(o, k[0] * t, k[1] * t, k[2] * t);
                    if (q.mat == TOP && s.pat == 1) { double w = Math.Sin(y * 26); Mix(o, s.top2[0] * t, s.top2[1] * t, s.top2[2] * t, Sm(0.1, 0.3, w)); }
                    if (q.mat == TOP && s.pat == 2) { double w = Sm(0.15, 0.3, Math.Sin(c * 24)), v = Sm(0.15, 0.3, Math.Sin(a * 24)); Mix(o, s.top2[0] * t, s.top2[1] * t, s.top2[2] * t, (w + v) * 0.38); double li = Sm(0.96, 0.99, Math.Sin(c * 24 + 1.6)) + Sm(0.96, 0.99, Math.Sin(a * 24 + 1.6)); Mix(o, 20, 18, 18, C1(li) * 0.6); }
                    if ((q.mat == TOP || q.mat == PANTS) && s.pat == 3) { double v = Fb(a * 3.2 + 5, b * 3.2, c * 3.2), u = Fb(a * 3.6 + 55, b * 3.6, c * 3.6); Mix(o, k[0] * 0.55, k[1] * 0.60, k[2] * 0.55, Sm(0.50, 0.53, v)); Mix(o, k[0] * 1.28 + 8, k[1] * 1.18 + 4, k[2] * 1.05, Sm(0.56, 0.59, u)); }
                    if (q.mat == HIVIS && s.top != "suit") { double w = Sm(0.80, 0.86, Math.Sin(y * 11.5 + 0.6)); Mix(o, 232, 234, 214, w); gloss = 0.05 + 0.3 * w; }
                    if (q.mat == PANTS && s.bottom == "jeans") { double th = Ns(a * 60 + c * 60, b * 60, c * 60); Mix(o, k[0] * 1.5 + 18, k[1] * 1.5 + 18, k[2] * 1.4 + 18, 0.35 * Sm(0.5, 0.75, n1) + 0.10 * th); }
                    double gr = Sm(0.48, 0.74, Fb(a * 2.4 + 31, b * 2.4, c * 2.4)); Mix(o, 46, 38, 28, gr * 0.55 + low * 0.35); gloss = 0.05; break;
                }
            case SHOE: { double t = 0.8 + 0.5 * n2; Set(o, s.shoe[0] * t, s.shoe[1] * t, s.shoe[2] * t); Mix(o, 84, 70, 52, 0.4 * Sm(0.45, 0.7, n1)); gloss = 0.25; break; }
            case SOLE: Set(o, 30, 29, 30); gloss = 0.25; break;
            case GEAR: { double t = 0.75 + 0.45 * n2; Set(o, 58 * t, 62 * t, 50 * t); if (s.pat != 3) Set(o, 40 * t, 43 * t, 50 * t); gloss = 0.12; break; }
            case HELM: { double t = 0.85 + 0.3 * n2; if (s.hair == "hard") { Set(o, 226 * t, 172 * t, 34 * t); Mix(o, 120, 96, 50, Sm(0.55, 0.7, n1)); gloss = 0.55; } else { Set(o, 74 * t, 82 * t, 56 * t); Mix(o, 44, 50, 36, Sm(0.5, 0.54, n1)); if (s.pat != 3) Set(o, 38 * t, 42 * t, 52 * t); gloss = 0.28; } double sc = Sm(0.70, 0.76, Ns(a * 14, b * 14, c * 30)); Mix(o, 128, 126, 118, sc * 0.5); break; }
            case METAL: Set(o, 108, 110, 114); gloss = 0.9; break;
            case HAIR: { double t = 0.6 + 0.9 * Ns(a * 34, b * 34, c * 3.2); Set(o, s.hairC[0] * t, s.hairC[1] * t, s.hairC[2] * t); gloss = 0.34; break; }
            case BONE: { double t = Sm(0.3, 0.75, n2); Set(o, L(172, 226, t), L(152, 208, t), L(112, 170, t)); gloss = 0.3 + bl * 0.5; sss = 0.15; break; }
            case TEETH: { double t = Sm(0.3, 0.75, n2); Set(o, L(176, 224, t), L(160, 206, t), L(112, 158, t)); gloss = 0.5; break; }
            case GUM: { double t = Sm(0.3, 0.7, n2); Set(o, L(104, 176, t), L(18, 52, t), L(24, 50, t)); gloss = 1.1; sss = 0.4; return; }
            case BOIL: { double t = Sm(0.3, 0.7, n2); Set(o, L(182, 232, t), L(196, 226, t), L(56, 92, t)); em = 0.20 + 0.12 * t; gloss = 1.2; sss = 0.8; return; }
            case EYE: Set(o, s.eye[0], s.eye[1], s.eye[2]); em = 1.1; gloss = 1; return;
            default:
                {
                    double r = RawK(ref q, a, b, c), m1 = Sm(0.34, 0.66, n1), m2 = Sm(0.50, 0.74, Fb(a * 2.2 + 90, b * 2.2, c * 2.2)), t = L(0.80, 1.16, m1); Set(o, s.skin[0] * t, s.skin[1] * t, s.skin[2] * t); Mix(o, s.skin[0] * 0.62 + 10, s.skin[1] * 0.46, s.skin[2] * 0.62 + 12, m2 * 0.75); // lebam
                    double vn = 1 - Sm(0, 0.04, Math.Abs(Fb(a * 4.2 + 40, b * 4.2, c * 3.6) - 0.5)); Mix(o, 66, 50, 78, vn * 0.42); double sp = Sm(0.72, 0.84, n3); o[0] *= 1 - 0.18 * sp; o[1] *= 1 - 0.22 * sp; o[2] *= 1 - 0.18 * sp;
                    double rn = Fb(a * 3.4, b * 3.4, c * 2.8), ed = q.raw < 0.02 ? 0 : Sm(0.75 - q.raw * 0.46, 0.82 - q.raw * 0.46, rn) * (1 - r); Mix(o, 84, 34, 36, ed * 0.8); double sr = Sm(0.25, 0.8, Ns(a * 34 + Ns(c * 5, a * 3, 1) * 2, b * 34, c * 4)); Mix(o, L(66, 156, sr), L(14, 42, sr), L(16, 38, sr), r); Mix(o, 52, 44, 36, low * 0.35); gloss = L(0.26, 0.85, Math.Max(r, bl)); sss = 0.42; Mix(o, 88, 11, 11, bl * 0.82); return;
                }
        }
        if (bl > 0) { Mix(o, 84, 14, 13, bl * 0.85); gloss = Math.Max(gloss, bl * 0.35); }
    }

    // ------------------------------------------------------------ render satu frame: size px, ppu = px per unit game, foot = px garis kaki
    static float[] Render(Model m, int size, double ppu, double foot, int ss)
    {
        double pp = ppu / Unit, k = 1.0 / (pp * ss), ik = 1.0 / (ss * ss); int N = size * ss; var C = new float[size * size * 4]; var K = Lt(V(-0.46, 0.74, 0.56).N); var F = Lt(V(0.72, 0.10, 0.66).N); var Rm = Lt(V(0.66, 0.48, -0.58).N); var Rm2 = Lt(V(-0.80, 0.25, -0.54).N); var H1 = V(K.x, K.y, K.z + 1).N; var H2 = V(Rm.x, Rm.y, Rm.z + 1.2).N;
        double bx0 = 1e9, bx1 = -1e9, by0 = 1e9, by1 = -1e9, zTop = -1e9, zBot = 1e9; foreach (var g in m.G) { bx0 = Math.Min(bx0, g.cx - g.r); bx1 = Math.Max(bx1, g.cx + g.r); by0 = Math.Min(by0, g.cy - g.r); by1 = Math.Max(by1, g.cy + g.r); zTop = Math.Max(zTop, g.cz + g.r); zBot = Math.Min(zBot, g.cz - g.r); }
        Parallel.For(0, size, py =>
        {
            var o1 = new double[3]; var o2 = new double[3]; for (int sj = 0; sj < ss; sj++)
            {
                double vy = ((size - 1 - py) * ss + (ss - 1 - sj) + 0.5) * k - foot / pp; if (vy < by0 || vy > by1) continue;
                for (int i = 0; i < N; i++)
                {
                    double vx = (i + 0.5) * k - size / pp * 0.5; if (vx < bx0 || vx > bx1) continue; double z = zTop; bool hit = false; for (int s = 0; s < 80; s++) { double d = m.Map(vx, vy, z); if (d < 0.003) { hit = true; break; } z -= d * 0.88; if (z < zBot) break; } if (!hit) continue;
                    const double e = 0.005; double d1 = m.Map(vx + e, vy - e, z - e), d2 = m.Map(vx - e, vy - e, z + e), d3 = m.Map(vx - e, vy + e, z - e), d4 = m.Map(vx + e, vy + e, z + e); var n = V(d1 - d2 - d3 + d4, -d1 - d2 + d3 + d4, -d1 + d2 - d3 + d4).N; var gn = n; int i1, i2; double w1; m.Near(vx, vy, z, out i1, out i2, out w1); bool two = w1 < 0.98 && i1 != i2;
                    var t1 = (Math.Abs(n.y) < 0.9 ? V(0, 1, 0) : V(1, 0, 0)).Cross(n).N; var t2 = n.Cross(t1); const double be = 0.010; double h0 = 0, h1 = 0, h2 = 0;
                    for (int q = 0; q < (two ? 2 : 1); q++) { int id = q == 0 ? i1 : i2; double w = !two ? 1 : q == 0 ? w1 : 1 - w1; h0 += w * Bump(ref m.P[id], vx, vy, z); h1 += w * Bump(ref m.P[id], vx + t1.x * be, vy + t1.y * be, z + t1.z * be); h2 += w * Bump(ref m.P[id], vx + t2.x * be, vy + t2.y * be, z + t2.z * be); }
                    double amp = 0.024 / be; n = (n - t1 * ((h1 - h0) * amp) - t2 * ((h2 - h0) * amp)).N; if (n.z < 0.02) n = V(n.x, n.y, 0.02).N;
                    double gl, em, s0, g2, e2, s2; Albedo(m.sp, ref m.P[i1], vx, vy, z, o1, out gl, out em, out s0); if (two) { Albedo(m.sp, ref m.P[i2], vx, vy, z, o2, out g2, out e2, out s2); for (int q = 0; q < 3; q++) o1[q] = L(o2[q], o1[q], w1); gl = L(g2, gl, w1); em = L(e2, em, w1); s0 = L(s2, s0, w1); }
                    double ao = 0, sc = 1; for (int q = 1; q <= 5; q++) { double hh = 0.020 * q * q * 0.6 + 0.008; ao += (hh - m.Map(vx + gn.x * hh, vy + gn.y * hh, z + gn.z * hh)) * sc; sc *= 0.75; } ao = C1(1 - ao * 2.3);
                    double sh = 1, st = 0.04; for (int q = 0; q < 14 && st < 1.8; q++) { double d = m.Map(vx + gn.x * 0.015 + K.x * st, vy + gn.y * 0.015 + K.y * st, z + gn.z * 0.015 + K.z * st); if (d < 0.002) { sh = 0; break; } sh = Math.Min(sh, 9 * d / st); st += Math.Max(0.03, d); } sh = 0.16 + 0.84 * C1(sh);
                    double nk = n.Dot(K), kd = Math.Max(0, nk), wr = C1((nk + 0.35) / 1.35), fd = Math.Max(0, n.Dot(F)), up = 0.5 + 0.5 * n.y, lr = 1.36 * L(kd, wr, s0) * sh, lg = 1.28 * L(kd, wr, s0 * 0.4) * sh, lb = 1.14 * L(kd, wr, s0 * 0.3) * sh, am = L(0.16, 0.40, up) * ao; lr += am * 0.95 + fd * 0.28 * ao; lg += am + fd * 0.31 * ao; lb += am * 1.16 + fd * 0.37 * ao;
                    double fr = Math.Pow(1 - C1(n.z), 2.2), rm = (Math.Max(0, n.Dot(Rm)) * 0.8 + fr * Math.Max(0, gn.x * 0.8 + 0.2) * 0.5) * (0.35 + 0.65 * ao), r2 = (Math.Max(0, n.Dot(Rm2)) * 0.5 + fr * Math.Max(0, -gn.x) * 0.25) * (0.35 + 0.65 * ao);
                    double r = Math.Pow(C1(o1[0] / 255), 1.2), g1 = Math.Pow(C1(o1[1] / 255), 1.2), b1 = Math.Pow(C1(o1[2] / 255), 1.2), or = r * (lr + rm * 0.55 + r2 * 0.7), og = g1 * (lg + rm * 0.72 + r2 * 0.55), ob = b1 * (lb + rm * 1.05 + r2 * 0.6);
                    double sp = Math.Pow(Math.Max(0, n.Dot(H1)), 30) * gl * 0.7 * sh + Math.Pow(Math.Max(0, n.Dot(H2)), 18) * gl * 0.28 * ao; or += sp; og += sp * 0.98; ob += sp * 0.94;
                    if (m.P[i1].mat == EYE && !Hum) { double q = C1(gn.z); q = q * q; or = L(0.5, 1.5, q) * o1[0] / 255; og = L(0.22, 1.35, q) * o1[1] / 255; ob = L(0.1, 1.2, q) * o1[2] / 255; } else if (em > 0) { or = Math.Max(or, o1[0] / 255 * em); og = Math.Max(og, o1[1] / 255 * em); ob = Math.Max(ob, o1[2] / 255 * em); }
                    or = Math.Pow(1 - Math.Exp(-or * 1.75), 0.90); og = Math.Pow(1 - Math.Exp(-og * 1.75), 0.90); ob = Math.Pow(1 - Math.Exp(-ob * 1.75), 0.90); int px = (i / ss + py * size) * 4; C[px] += (float)(or * ik); C[px + 1] += (float)(og * ik); C[px + 2] += (float)(ob * ik); C[px + 3] += (float)ik;
                }
            }
        });
        return C;
    }

    // ------------------------------------------------------------ gerakan
    static V3 Reach(double f, double d) { return V(1.28 + f, -0.30 + d, 0); }
    static void Arms(ZSpec s, ZPose q, double sw, double bob) // gaya dasar tangan, sw = ayunan -1..1
    {
        V3 r0 = Reach(0.07 * sw, bob), r1 = Reach(-0.07 * sw, -bob), g0 = V(0.28 - 0.34 * sw, -1.42, 0.12), g1 = V(0.28 + 0.34 * sw, -1.42, -0.12); V3 cr = V(1, -0.25, 0); V3 cg0 = V(0.28 - 0.2 * sw, -1, 0), cg1 = V(0.28 + 0.2 * sw, -1, 0);
        q.h0 = g0; q.h1 = g1; q.c0 = cg0; q.c1 = cg1;
        if (s.style == 0) { q.h0 = r0 + V(0, -0.22, 0.02); q.h1 = r1; q.c0 = q.c1 = cr; } else if (s.style == 2) { q.h1 = r1 + V(0, 0.08, 0); q.c1 = cr; } else if (s.style == 3) { q.h0 = V(0.62 + 0.04 * sw, -0.55 + bob, -0.18); q.c0 = V(0.4, -1, -0.5); }
    }
    static ZPose Walk(string kind, ZSpec s, double p)
    {
        double sn = Math.Sin(p), c = Math.Cos(p), c2 = Math.Cos(2 * p); var q = new ZPose();
        if (kind == "runner") // sprint condong ke depan, tangan mencakar-cakar
        {
            q.pelvis = V(-0.18, 1.98 + 0.07 * c2, 0.03 * c); q.lean = 33 + 3 * Math.Cos(2 * p - 0.5); q.twist = -15 * sn; q.roll = 4 * c; q.hp = -26; q.hy = 8 * sn; q.hr = -5 * c; q.jaw = 0.75 + 0.2 * c; q.f0 = V(-0.10 + 0.86 * sn, 0.62 * Math.Max(0, c), 0.17); q.f1 = V(-0.10 - 0.86 * sn, 0.62 * Math.Max(0, -c), -0.17); q.t0 = c > 0 && sn < 0.3 ? 55 * c : sn < -0.4 ? 34 : 0; q.t1 = c < 0 && sn > -0.3 ? -55 * c : sn > 0.4 ? 34 : 0;
            if (s.style == 0) { q.h0 = V(1.16 - 0.22 * sn, -0.18 + 0.22 * c, 0.06); q.h1 = V(1.16 + 0.22 * sn, -0.08 - 0.22 * c, -0.02); q.c0 = q.c1 = V(1, -0.2, 0); } else { q.h0 = V(0.46 - 0.78 * sn, -0.92 + 0.30 * Math.Abs(sn), 0.10); q.h1 = V(0.46 + 0.78 * sn, -0.92 + 0.30 * Math.Abs(sn), -0.10); q.c0 = V(0.7 - 0.4 * sn, -0.6, 0); q.c1 = V(0.7 + 0.4 * sn, -0.6, 0); } q.curl = 0.6; q.sway = 1.4 * sn; return q;
        }
        if (kind == "crawler")
        {
            q = Crawl(); q.pelvis = V(-0.62 + 0.05 * c2, 0.36 + 0.03 * Math.Abs(sn), 0); q.lean = 70 + 3 * c2; q.twist = -13 * sn; q.roll = 8 * sn; q.hp = -58; q.hy = 10 * sn; q.hr = 6 * c; q.jaw = 0.45 + 0.2 * c; q.h0 = V(0.72 + 0.62 * sn, -0.62 + 0.42 * Math.Max(0, c), 0.28); q.h1 = V(0.72 - 0.62 * sn, -0.62 + 0.42 * Math.Max(0, -c), -0.28); q.c0 = V(1, -0.35 + 0.3 * Math.Max(0, c), 0.1); q.c1 = V(1, -0.35 + 0.3 * Math.Max(0, -c), -0.1); q.sway = sn; return q;
        }
        bool tk = kind == "tank", fat = kind == "bloater"; double st = tk ? 0.50 : fat ? 0.34 : 0.44, lf = tk ? 0.26 : 0.20, dr = kind == "walker" && s.style != 1 ? 0.45 : 1; // kaki jauh diseret
        q.pelvis = V(-0.06, (tk ? 2.06 : fat ? 2.10 : 2.11) - 0.055 * Math.Abs(sn) + 0.015, (fat ? 0.12 : 0.06) * c); q.lean = (tk ? 24 : fat ? 2 : 15) + 2.4 * c2; q.twist = (fat ? -8 : -9) * sn; q.roll = (fat ? 7 : tk ? 5 : 4.5) * c; q.hy = 6 * sn; q.hr = (s.seed % 3 - 1) * 14 - 5 * c; q.hp = (tk ? -16 : -4) + 3 * Math.Cos(2 * p - 0.6); q.jaw = 0.28 + 0.14 * c2 + (tk ? 0.2 : 0); q.sway = sn;
        q.f0 = V(0.02 + st * sn, lf * Math.Max(0, c), 0.24); q.f1 = V(0.02 - st * sn, lf * dr * Math.Max(0, -c), -0.24); q.t0 = c > 0 ? (sn < 0 ? 30 * c : -12 * c) : sn < -0.55 ? 18 : 0; q.t1 = c < 0 ? (sn > 0 ? 34 * -c : -10 * -c) : sn > 0.55 ? 18 : 0; Arms(s, q, sn, 0.07 * Math.Cos(p + 0.6));
        if (tk) { q.h0 = V(0.42 - 0.42 * sn, -1.28 + 0.06 * Math.Abs(sn), 0.42); q.h1 = V(0.52 + 0.42 * sn, -1.22, -0.36); q.c0 = V(0.5 - 0.3 * sn, -1, -0.1); q.c1 = V(0.5 + 0.3 * sn, -1, 0.1); q.curl = 0.7; } if (fat) { q.h0 = V(0.42 - 0.25 * sn, -1.12, 0.66); q.h1 = V(0.62 + 0.25 * sn, -1.0, -0.62); q.c0 = V(0.6, -0.8, 0.1); q.c1 = V(0.8, -0.6, -0.1); }
        return q;
    }
    static ZPose Crawl() { return new ZPose { pelvis = V(-0.62, 0.36, 0), lean = 70, hp = -58, jaw = 0.4, h0 = V(0.95, -0.62, 0.30), h1 = V(0.62, -0.62, -0.30), c0 = V(1, -0.3, 0.1), c1 = V(1, -0.3, -0.1), curl = 0.5 }; }
    static ZPose Idle(string kind, ZSpec s, double p)
    {
        double sn = Math.Sin(p), c = Math.Cos(p); var q = new ZPose(); if (kind == "crawler") { q = Crawl(); q.lean += 3 * sn; q.hy = 16 * Math.Sin(p - 0.7); q.hr = 9 * c; q.jaw = 0.35 + 0.25 * Math.Max(0, sn); q.br = 0.02 * sn; q.sway = 0.4 * sn; return q; }
        bool tk = kind == "tank", fat = kind == "bloater", rn = kind == "runner"; q.br = (tk ? 0.030 : fat ? 0.045 : 0.018) * sn; q.pelvis = V(-0.05 + 0.015 * c, (tk ? 2.06 : rn ? 2.04 : 2.12) - 0.018 * sn, 0.035 * c); q.lean = (tk ? 22 : fat ? 2 : rn ? 22 : 14) - 2 * sn; q.twist = 3.5 * c; q.roll = 2.5 * c; q.hy = 9 * Math.Sin(p - 0.9); q.hp = (tk || rn ? -14 : -2) + 4 * Math.Sin(p - 0.4); q.hr = (s.seed % 3 - 1) * 15 + 5 * c; q.jaw = 0.22 + 0.22 * Math.Max(0, sn); q.sway = 0.4 * c;
        Arms(s, q, 0.22 * Math.Sin(p - 0.5), 0.05 * c); if (s.style == 0 && !rn) { q.h0 = V(0.62, -1.18 + 0.05 * sn, 0.05); q.h1 = V(0.80, -1.0 + 0.05 * c, 0); q.c0 = V(0.8, -0.7, 0); q.c1 = V(0.9, -0.5, 0); } if (rn) { q.h0 = V(0.62, -1.10 + 0.05 * sn, 0.16); q.h1 = V(0.72, -1.0 + 0.05 * c, -0.14); q.c0 = q.c1 = V(0.7, -0.7, 0); q.curl = 0.65; }
        if (tk) { q.h0 = V(0.42, -1.28 + 0.04 * sn, 0.44); q.h1 = V(0.52, -1.22 + 0.04 * sn, -0.38); q.curl = 0.65; } if (fat) { q.h0 = V(0.40, -1.10 + 0.04 * sn, 0.70); q.h1 = V(0.62, -1.0 + 0.04 * sn, -0.64); } return q;
    }
    static V3 Lp(V3 a, V3 b, double t) { return V3.Lerp(a, b, t); }
    static ZPose Blend(ZPose a, ZPose b, double t)
    {
        return new ZPose { pelvis = Lp(a.pelvis, b.pelvis, t), lean = L(a.lean, b.lean, t), twist = L(a.twist, b.twist, t), roll = L(a.roll, b.roll, t), hp = L(a.hp, b.hp, t), hy = L(a.hy, b.hy, t), hr = L(a.hr, b.hr, t), jaw = L(a.jaw, b.jaw, t), br = L(a.br, b.br, t), curl = L(a.curl, b.curl, t), sway = L(a.sway, b.sway, t), h0 = Lp(a.h0, b.h0, t), h1 = Lp(a.h1, b.h1, t), c0 = Lp(a.c0, b.c0, t), c1 = Lp(a.c1, b.c1, t), f0 = Lp(a.f0, b.f0, t), f1 = Lp(a.f1, b.f1, t), t0 = L(a.t0, b.t0, t), t1 = L(a.t1, b.t1, t) };
    }
    static List<ZPose> Attack(string kind, ZSpec s) // 0-3 ancang-ancang, 4-7 sabetan lalu kembali
    {
        var st = Idle(kind, s, 0); ZPose w, h, e;
        if (kind == "crawler") { w = Crawl(); w.pelvis = V(-0.70, 0.36, 0); w.lean = 48; w.hp = -46; w.jaw = 0.9; w.h0 = V(0.55, 0.62, 0.30); w.c0 = V(0.6, 0.8, 0); w.h1 = V(0.70, -0.95, -0.28); h = Crawl(); h.pelvis = V(-0.45, 0.36, 0); h.lean = 74; h.twist = -22; h.jaw = 1; h.h0 = V(1.42, -0.30, -0.10); h.c0 = V(1, -0.3, -0.2); e = Blend(h, st, 0.2); e.h0 = V(1.1, -0.62, -0.25); }
        else
        {
            bool tk = kind == "tank"; w = new ZPose { pelvis = V(-0.22, tk ? 2.0 : 2.08, 0), lean = -4, twist = 20, roll = 4, hp = -6, hy = -18, jaw = 0.85, curl = 0.35, h0 = V(0.10, 1.05, 0.42), c0 = V(0.4, 1, 0), h1 = V(0.75, 0.75, -0.25), c1 = V(0.7, 0.8, 0), f0 = V(-0.50, 0, 0.26), f1 = V(0.24, 0, -0.24), t0 = 12, sway = -1 };
            h = new ZPose { pelvis = V(0.18, 1.96, 0), lean = 34, twist = -22, roll = -5, hp = -24, hy = 14, jaw = 1, curl = 0.75, h0 = V(1.45, -0.30, -0.20), c0 = V(1, -0.5, -0.2), h1 = V(1.30, -0.42, 0.10), c1 = V(1, -0.6, 0.1), f0 = V(-0.62, 0, 0.26), f1 = V(0.52, 0, -0.24), t0 = 30, sway = 1.5 }; if (tk) { w.h0 = V(0.15, 1.30, 0.40); w.h1 = V(0.30, 1.30, -0.35); w.twist = 4; h.h0 = V(1.15, -0.95, 0.10); h.h1 = V(1.15, -0.95, -0.10); h.twist = -3; h.lean = 44; h.hp = -34; h.pelvis = V(0.10, 1.84, 0); }
            if (kind == "bloater") { w.lean = -10; h.lean = 16; h.pelvis.y = 2.02; } e = Blend(h, st, 0.25); e.h0 = e.h0 + V(-0.25, -0.35, -0.1); e.h1 = e.h1 + V(-0.2, -0.3, 0.1);
        }
        return new List<ZPose> { Blend(st, w, 0.30), Blend(st, w, 0.68), Blend(st, w, 0.93), w, h, e, Blend(e, st, 0.45), Blend(e, st, 0.82) };
    }
    // mayat warga sipil: empat cara tergeletak (dilihat dari atas saat sprite-nya direbahkan di aspal)
    static ZPose Victim(int k)
    {
        var q = new ZPose { pelvis = V(0, 2.08, 0), lean = -4, jaw = 0.35, curl = 0.35 };
        if (k == 0) { q.twist = 8; q.hp = -12; q.hr = 22; q.hy = 10; q.h0 = V(0.10, 0.75, 1.10); q.c0 = V(0, 1, 0.3); q.h1 = V(0.35, -0.95, -0.95); q.c1 = V(0.3, -0.6, -0.8); q.f0 = V(0.05, 0.10, 0.62); q.f1 = V(0.22, 0.46, -0.40); q.t0 = 40; q.t1 = 30; }
        else if (k == 1) { q.roll = 9; q.hp = 10; q.hr = -26; q.h0 = V(0.45, -0.55, 0.15); q.c0 = V(0.4, 0.4, -0.8); q.h1 = V(0.10, 0.62, -1.15); q.c1 = V(0, 1, -0.4); q.f0 = V(0.45, 0.50, 0.34); q.f1 = V(-0.05, 0.02, -0.34); q.t0 = 25; q.t1 = 45; }
        else if (k == 2) { q.roll = -8; q.twist = -14; q.hp = -18; q.hr = 14; q.hy = -20; q.h0 = V(0.05, -1.00, 1.05); q.c0 = V(0.2, -0.6, 0.8); q.h1 = V(0.50, -0.75, 0.05); q.c1 = V(0.5, 0, 0.8); q.f0 = V(0, 0.04, 0.50); q.f1 = V(0.05, 0.06, -0.52); q.t0 = 50; q.t1 = 50; }
        else { q.roll = 5; q.twist = 12; q.hp = 4; q.hr = 30; q.hy = 18; q.h0 = V(0.15, 0.95, 0.75); q.c0 = V(0, 1, 0); q.h1 = V(0.15, 0.85, -0.95); q.c1 = V(0, 1, 0); q.f0 = V(0.30, 0.34, 0.50); q.f1 = V(0.02, 0.02, -0.42); q.t0 = 30; q.t1 = 40; }
        return q;
    }
    static ZPose Dead(string kind, ZSpec s) { if (kind == "korban") return Victim(s.style); if (kind == "crawler") { var q = Crawl(); q.lean = 84; q.hp = -18; q.hr = 30; q.jaw = 0.8; q.pelvis.y = 0.30; q.h0 = V(1.1, -0.36, 0.7); q.h1 = V(0.8, -0.36, -0.6); return q; } return new ZPose { pelvis = V(-0.02, 2.06, 0), lean = -8, twist = 10, roll = 4, hp = -20, hr = 24, hy = -14, jaw = 1, curl = 0.7, h0 = V(0.10, -1.02, 0.95), c0 = V(0.3, -0.5, 0.8), h1 = V(0.55, -0.9, -0.85), c1 = V(0.6, -0.3, -0.7), f0 = V(-0.10, 0.02, 0.42), f1 = V(0.34, 0.05, -0.30), t0 = 30, t1 = 20 }; }

    public static List<ZPose> Seq(string kind, ZSpec s, string anim)
    {
        var l = new List<ZPose>(); if (anim == "attack") return Attack(kind, s); if (anim == "dead") { l.Add(Dead(kind, s)); return l; } const int n = 16; for (int i = 0; i < n; i++) { double p = 2 * Math.PI * i / n; l.Add(anim == "walk" ? Walk(kind, s, p) : Idle(kind, s, p)); } return l;
    }

    // strip sprite: frame size px + gutter 8 px di semua sisi
    public static void Strip(string kind, ZSpec s, string anim, int size, double ppu, double foot, int ss, string path, int only)
    {
        const int G = 8; var seq = Seq(kind, s, anim); if (only >= 0) seq = new List<ZPose> { seq[Math.Min(only, seq.Count - 1)] }; int cell = size + 2 * G, W = cell * seq.Count; var o = new byte[W * cell * 4];
        for (int f = 0; f < seq.Count; f++)
        {
            var c = Render(Build(s, seq[f]), size, ppu, foot, ss);
            for (int sy = 0; sy < size; sy++) for (int sx = 0; sx < size; sx++)
                {
                    int i = ((f * cell + sx + G) + (sy + G) * W) * 4, k = (sx + sy * size) * 4; double a = c[k + 3];
                    if (a < 0.004) { double r = 0, g = 0, b = 0, w = 0; for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) { int X = sx + dx, Y = sy + dy; if (X < 0 || Y < 0 || X >= size || Y >= size) continue; int q = (X + Y * size) * 4; r += c[q]; g += c[q + 1]; b += c[q + 2]; w += c[q + 3]; } if (w > 0.01) { o[i] = BossHD.B8(b / w); o[i + 1] = BossHD.B8(g / w); o[i + 2] = BossHD.B8(r / w); } continue; }
                    o[i] = BossHD.B8(c[k + 2] / a); o[i + 1] = BossHD.B8(c[k + 1] / a); o[i + 2] = BossHD.B8(c[k] / a); o[i + 3] = BossHD.B8(a);
                }
        }
        BossHD.Save(o, W, cell, path);
    }

    // ------------------------------------------------------------ daftar zombie
    static int[] I(int r, int g, int b) { return new[] { r, g, b }; }
    static readonly int[] Green = I(124, 146, 100), Grey = I(150, 148, 134), Pale = I(168, 152, 132), Blue = I(120, 138, 140), Brown = I(128, 98, 74), Yel = I(158, 148, 96);
    public static List<ZSpec> Cast(string kind)
    {
        var l = new List<ZSpec>(); switch (kind)
        {
            case "walker":
                l.Add(new ZSpec { name = "warga kaos merah", style = 0, skin = Green, top = "tee", topC = I(150, 44, 38), pants = I(52, 66, 98), hair = "short", ribs = true });
                l.Add(new ZSpec { name = "kantoran", style = 2, skin = Grey, top = "suit", topC = I(48, 50, 60), top2 = I(206, 202, 192), pants = I(44, 46, 56), hair = "short", hairC = I(70, 52, 36), blood = 0.7 });
                l.Add(new ZSpec { name = "perempuan gaun", style = 2, fem = true, skin = Pale, top = "dress", topC = I(86, 108, 140), bottom = "none", shoes = false, hair = "long", hairC = I(60, 38, 26), blood = 0.7 });
                l.Add(new ZSpec { name = "kemeja kotak", style = 3, skin = Green, top = "plaid", pat = 2, topC = I(150, 56, 40), top2 = I(64, 64, 70), pants = I(74, 70, 62), hair = "messy", hairC = I(96, 66, 40), jawless = true });
                l.Add(new ZSpec { name = "pekerja bangunan", style = 1, skin = Brown, top = "hivis", top2 = I(84, 92, 108), bottom = "cargo", pants = I(70, 74, 86), hair = "hard", blood = 0.5, fat = 0.12 });
                l.Add(new ZSpec { name = "dokter", style = 0, skin = Blue, top = "coat", topC = I(206, 208, 202), top2 = I(90, 132, 140), pants = I(82, 120, 128), hair = "bald", blood = 0.85, skull = true });
                l.Add(new ZSpec { name = "polisi", style = 2, skin = Grey, top = "armor", topC = I(44, 56, 84), pants = I(36, 42, 58), bottom = "cargo", hair = "cap", top2 = I(36, 44, 66), hairC = I(30, 24, 20) });
                l.Add(new ZSpec { name = "jaket tudung", style = 1, skin = Green, top = "hoodie", topC = I(86, 88, 92), top2 = I(190, 186, 176), bottom = "torn", pants = I(48, 52, 62), hair = "hood", noNose = true });
                l.Add(new ZSpec { name = "ibu-ibu", style = 3, fem = true, fat = 0.20, skin = Yel, top = "tee", pat = 1, topC = I(126, 78, 112), top2 = I(196, 178, 170), bottom = "skirt", pants = I(58, 56, 70), hair = "pony", hairC = I(40, 30, 26), stump = 1 });
                l.Add(new ZSpec { name = "kakek kaos kutang", style = 3, skin = Pale, top = "tank", topC = I(192, 186, 166), bottom = "shorts", pants = I(98, 88, 66), hair = "short", hairC = I(168, 164, 158), shoes = false, blood = 0.6, ribs = true });
                l.Add(new ZSpec { name = "tentara", style = 2, skin = Green, top = "armor", pat = 3, topC = I(96, 106, 70), bottom = "cargo", pants = I(90, 98, 66), hair = "helmet", pack = true, shoe = I(58, 46, 34), stump = 0 });
                l.Add(new ZSpec { name = "anak punk", style = 0, skin = Blue, top = "plaid", topC = I(40, 38, 42), top2 = I(130, 44, 46), bottom = "torn", pants = I(40, 42, 50), hair = "messy", hairC = I(58, 132, 74), noNose = true });
                // 12-18: zombie chapter 2 (rumah sakit). Chapter 1 hanya memakai 0-11 (Enemy.cs)
                l.Add(new ZSpec { name = "suster jaga", style = 2, fem = true, skin = Pale, top = "scrubs", topC = I(214, 140, 160), top2 = I(226, 228, 222), bottom = "slacks", pants = I(206, 132, 152), shoe = I(214, 212, 204), hair = "pony", hairC = I(36, 26, 22), badge = true, blood = 0.85 });
                l.Add(new ZSpec { name = "suster seragam putih", style = 0, fem = true, skin = Blue, top = "dress", topC = I(222, 224, 216), top2 = I(232, 232, 226), bottom = "none", shoe = I(220, 218, 210), hair = "short", hairC = I(28, 22, 20), ncap = true, badge = true, blood = 0.95, ribs = true });
                l.Add(new ZSpec { name = "satpam", style = 2, skin = Grey, top = "guard", topC = I(40, 48, 74), top2 = I(26, 30, 48), bottom = "slacks", pants = I(30, 34, 46), hair = "cap", hairC = I(26, 22, 20), blood = 0.7, fat = 0.10 });
                l.Add(new ZSpec { name = "satpam kemeja putih", style = 1, skin = Brown, top = "guard", topC = I(214, 212, 200), top2 = I(36, 42, 66), bottom = "slacks", pants = I(36, 42, 66), hair = "cap", hairC = I(26, 22, 20), blood = 0.9, stump = 1 });
                l.Add(new ZSpec { name = "dokter perempuan", style = 3, fem = true, skin = Yel, top = "coat", topC = I(222, 224, 218), top2 = I(120, 150, 186), bottom = "slacks", pants = I(54, 58, 72), hair = "long", hairC = I(34, 24, 20), steth = true, badge = true, blood = 0.9 });
                l.Add(new ZSpec { name = "dokter bedah", style = 0, skin = Green, top = "scrubs", topC = I(70, 128, 112), top2 = I(150, 196, 200), bottom = "slacks", pants = I(66, 122, 106), shoe = I(206, 208, 204), hair = "scrub", surg = true, blood = 1.0, jawless = true });
                l.Add(new ZSpec { name = "pasien rawat inap", style = 1, skin = Pale, top = "dress", pat = 1, topC = I(150, 178, 196), top2 = I(206, 220, 226), bottom = "none", hair = "messy", hairC = I(70, 60, 52), shoes = false, raw = 0.35, blood = 0.75, stump = 0 });
                break;
            case "korban": // warga sipil yang tewas: kulit manusia, mata terpejam, tanpa luka busuk. style = cara tergeletak
                var sa = I(190, 140, 106); var sb = I(150, 106, 78); var sc = I(206, 164, 134);
                l.Add(new ZSpec { name = "bapak kemeja", style = 0, skin = sa, eye = sa, top = "plaid", pat = 2, topC = I(70, 98, 140), top2 = I(190, 186, 172), pants = I(96, 84, 64), hair = "short", hairC = I(34, 28, 26), blood = 0.75, raw = 0 });
                l.Add(new ZSpec { name = "ibu rok", style = 1, fem = true, skin = sc, eye = sc, top = "tee", topC = I(188, 96, 108), bottom = "skirt", pants = I(64, 70, 104), hair = "long", hairC = I(42, 28, 22), blood = 0.7, raw = 0 });
                l.Add(new ZSpec { name = "mahasiswa", style = 2, skin = sb, eye = sb, top = "hoodie", topC = I(196, 148, 52), top2 = I(210, 206, 196), pants = I(52, 68, 104), hair = "messy", hairC = I(26, 22, 22), pack = true, blood = 0.8, raw = 0 });
                l.Add(new ZSpec { name = "pegawai", style = 3, skin = sc, eye = sc, top = "suit", topC = I(56, 60, 74), top2 = I(214, 210, 200), pants = I(50, 52, 64), hair = "short", hairC = I(70, 52, 38), blood = 0.8, raw = 0 });
                l.Add(new ZSpec { name = "gadis gaun", style = 0, fem = true, skin = sa, eye = sa, top = "dress", topC = I(214, 204, 178), bottom = "none", hair = "pony", hairC = I(58, 36, 24), shoes = false, blood = 0.85, raw = 0 });
                l.Add(new ZSpec { name = "kakek", style = 1, skin = sc, eye = sc, top = "tee", pat = 1, topC = I(112, 128, 112), top2 = I(188, 184, 168), pants = I(84, 76, 68), hair = "short", hairC = I(186, 182, 176), fat = 0.16, blood = 0.7, raw = 0 });
                l.Add(new ZSpec { name = "perawat", style = 2, fem = true, skin = sb, eye = sb, top = "coat", topC = I(208, 214, 212), top2 = I(110, 160, 168), pants = I(104, 150, 158), hair = "pony", hairC = I(28, 22, 22), blood = 0.9, raw = 0 });
                l.Add(new ZSpec { name = "kurir paket", style = 3, skin = sb, eye = sb, top = "tee", topC = I(196, 84, 40), pants = I(48, 50, 58), bottom = "cargo", hair = "cap", top2 = I(196, 84, 40), hairC = I(24, 20, 20), blood = 0.75, raw = 0 });
                // korban_8: komandan pos yang gugur (pemilik kartu akses LV 2), seragam loreng gurun seperti Commander Gazz
                l.Add(new ZSpec { name = "komandan gugur", style = 1, skin = sa, eye = sa, top = "armor", pat = 3, topC = I(150, 130, 94), top2 = I(128, 110, 78), bottom = "cargo", pants = I(140, 122, 90), hair = "cap", hairC = I(30, 24, 20), pack = true, shoe = I(58, 46, 34), blood = 1.0, raw = 0, bulk = 1.08 });
                // korban_9: polisi yang sedang dimakan zombie di samping kartu akses LV 1 (rusuk terbuka, lengan terkoyak)
                l.Add(new ZSpec { name = "polisi dimakan", style = 2, skin = sb, eye = sb, top = "armor", topC = I(44, 56, 84), top2 = I(36, 44, 66), bottom = "cargo", pants = I(36, 42, 58), hair = "cap", hairC = I(30, 24, 20), blood = 1.0, raw = 0, ribs = true, stump = 0 });
                break;
            case "runner":
                l.Add(new ZSpec { name = "atlet", style = 1, skin = Green, top = "tank", topC = I(168, 60, 40), bottom = "shorts", pants = I(44, 48, 62), hair = "short", raw = 0.35, arm = 0.92 });
                l.Add(new ZSpec { name = "kurus telanjang dada", style = 0, skin = Grey, top = "none", bottom = "torn", pants = I(58, 52, 46), hair = "bald", raw = 0.55, shoes = false, skull = true, arm = 0.88, bulk = 0.9 });
                l.Add(new ZSpec { name = "gadis lari", style = 0, fem = true, skin = Pale, top = "tank", topC = I(70, 78, 92), bottom = "jeans", pants = I(62, 78, 108), hair = "long", hairC = I(128, 88, 48), raw = 0.3, blood = 0.8 });
                l.Add(new ZSpec { name = "kurir", style = 1, skin = Brown, top = "hoodie", topC = I(52, 104, 78), bottom = "jeans", pants = I(44, 46, 54), hair = "messy", hairC = I(28, 24, 22), pack = true, blood = 0.6 });
                l.Add(new ZSpec { name = "pasien", style = 0, skin = Blue, top = "dress", topC = I(150, 180, 178), bottom = "none", hair = "bald", raw = 0.4, shoes = false, jawless = true, blood = 0.8 });
                l.Add(new ZSpec { name = "loreng", style = 1, skin = Yel, top = "tee", pat = 3, topC = I(104, 110, 74), bottom = "cargo", pants = I(88, 92, 64), hair = "short", ribs = true });
                break;
            case "tank":
                l.Add(new ZSpec { name = "raksasa", bulk = 1.55, sh = 1.62, arm = 2.15, leg = 1.02, head = 1.16, skin = Green, top = "tank", topC = I(110, 84, 60), pants = I(58, 60, 72), hair = "bald", raw = 0.45, blood = 0.7 });
                l.Add(new ZSpec { name = "tukang jagal", bulk = 1.60, sh = 1.58, arm = 2.1, leg = 1.0, head = 1.14, fat = 0.30, skin = Pale, top = "tank", topC = I(186, 178, 160), pants = I(50, 48, 52), hair = "short", hairC = I(52, 34, 26), raw = 0.3, blood = 1.0 });
                l.Add(new ZSpec { name = "komandan", bulk = 1.55, sh = 1.60, arm = 2.05, leg = 1.04, head = 1.12, skin = Grey, top = "armor", pat = 3, topC = I(92, 98, 68), bottom = "cargo", pants = I(84, 88, 62), hair = "helmet", mask = true, raw = 0.3, blood = 0.6 });
                l.Add(new ZSpec { name = "mutan merah", bulk = 1.62, sh = 1.70, arm = 2.3, leg = 1.0, head = 1.12, skin = I(150, 92, 78), top = "none", bottom = "torn", pants = I(46, 44, 46), hair = "bald", raw = 0.85, blood = 0.8, shoes = false, jawless = true, eye = I(255, 120, 60) });
                break;
            case "bloater":
                l.Add(new ZSpec { name = "gendut hijau", fat = 1.0, bulk = 1.12, sh = 1.12, arm = 1.35, head = 1.2, skin = I(128, 152, 84), top = "none", pants = I(52, 56, 70), hair = "bald", boil = true, raw = 0.3, shoes = false, eye = I(230, 255, 110) });
                l.Add(new ZSpec { name = "koki gendut", fat = 0.95, bulk = 1.12, sh = 1.12, arm = 1.35, head = 1.2, skin = Yel, top = "tank", topC = I(196, 192, 178), pants = I(60, 62, 74), hair = "messy", hairC = I(46, 34, 26), boil = true, raw = 0.3, blood = 0.8, eye = I(230, 255, 110) });
                break;
            case "crawler":
                l.Add(new ZSpec { name = "merangkak", crawl = true, skin = Grey, top = "none", hair = "long", hairC = I(34, 28, 30), raw = 0.45, blood = 0.9 });
                l.Add(new ZSpec { name = "merangkak kaos", crawl = true, skin = Green, top = "tee", topC = I(82, 98, 120), hair = "short", raw = 0.3, blood = 1.0 });
                l.Add(new ZSpec { name = "merangkak tentara", crawl = true, skin = Brown, top = "armor", pat = 3, topC = I(96, 104, 70), hair = "helmet", raw = 0.3, blood = 0.9 });
                break;
        }
        for (int i = 0; i < l.Count; i++) l[i].seed = i + 1 + kind.Length * 10; return l;
    }
}
