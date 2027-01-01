using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Perabot jalan 3D yang dibangun dari kode: gerbang antar-area (rangka, jaring kawat / pelat baja, kawat silet melingkar
    // di atasnya, bergeser di rel) dan tiang lampu lalu lintas. Ruang model sama dengan CarModel: tinggi h = -z, digambar shader DZCar.
    public static class StreetModel
    {
        static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte);
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static readonly Color Galv = G(150, 156, 162, 0.25f), GalvD = G(96, 102, 108, 0.3f), Wire = G(136, 142, 148, 0.2f), Razor = G(190, 196, 204, 0f), Black = G(12, 12, 13), Dark = G(36, 38, 42, 0.7f),
            Concrete = G(116, 114, 108), Yellow = G(232, 178, 24), Rubber = G(30, 30, 32), White = G(226, 226, 220);
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();
        internal static void ResetStatics() { cache.Clear(); }

        public const float GateH = 1.95f, CoilR = 0.18f;

        static void Box(MB b, Vector3 c, Vector3 s, Color col, float mat = 0f, float taper = 1f) => CarModel.Box(b, c, s, col, mat, taper);
        static void Tube(MB b, Vector3 a, Vector3 e, float r, Color col, int seg = 6, float mat = 0f) => CarModel.Cyl(b, a, e, r, r, col, seg, null, mat);

        // kawat tipis tanpa tutup ujung (3 sisi): ribuan batang tetap ringan
        internal static void Strand(MB b, Vector3 a, Vector3 e, float r, Color col)
        {
            var ax = (e - a).normalized; var u = Vector3.Cross(ax, Mathf.Abs(ax.z) < 0.9f ? Vector3.forward : Vector3.up).normalized; var w = Vector3.Cross(ax, u);
            int f = b.v.Count;
            for (int i = 0; i < 3; i++) { float an = i * Mathf.PI * 2f / 3f; var d = u * Mathf.Cos(an) + w * Mathf.Sin(an); b.Add(a + d * r, d, col); b.Add(e + d * r, d, col); }
            for (int i = 0; i < 3; i++) { int p = f + i * 2, q = f + (i + 1) % 3 * 2; b.Tri(p, p + 1, q + 1); b.Tri(p, q + 1, q); }
        }

        // jaring kawat belah ketupat di bidang xz antara (x0, h0) dan (x1, h1)
        internal static void Netting(MB b, float x0, float x1, float h0, float h1, float y, float gap)
        {
            float w = x1 - x0, h = h1 - h0;
            foreach (int dir in new[] { -1, 1 })
                for (float s = gap * 0.5f; s < w + h; s += gap)
                {
                    // garis miring 45 derajat: mulai di tepi bawah / kanan, berakhir di tepi kiri / atas
                    float ax = s < w ? s : w, ah = s < w ? 0f : s - w, ex = s < h ? 0f : s - h, eh = s < h ? s : h;
                    if (dir > 0) { ax = w - ax; ex = w - ex; }
                    Strand(b, P(x0 + ax, y + dir * 0.006f, h0 + ah), P(x0 + ex, y + dir * 0.006f, h0 + eh), 0.0085f, Wire);
                }
        }

        // duri silet: belah ketupat pipih kecil menyilang kawat
        internal static void Barb(MB b, Vector3 c, Vector3 along, Vector3 side, float len, float wid, Color? col = null)
        {
            var Razor = col ?? StreetModel.Razor;
            var n = Vector3.Cross(along, side).normalized; int f = b.v.Count;
            b.Add(c + side * len, n, Razor); b.Add(c + along * wid, n, Razor); b.Add(c - side * len, n, Razor); b.Add(c - along * wid, n, Razor);
            b.Tri(f, f + 1, f + 2); b.Tri(f, f + 2, f + 3);
        }

        // gulungan kawat silet (concertina) sepanjang x0..x1, pusat di (y, h)
        internal static void Coil(MB b, float x0, float x1, float y, float h, float r, float pitch, int seed)
        {
            const int N = 13; int n = Mathf.RoundToInt((x1 - x0) / pitch) * N;
            var rnd = new System.Random(seed); float wob = 0f; Vector3 prev = default;
            for (int i = 0; i <= n; i++)
            {
                if (i % N == 0) wob = (float)rnd.NextDouble() * 0.16f - 0.08f;
                float a = i * Mathf.PI * 2f / N, rr = r * (1f + wob * Mathf.Sin(a * 0.5f));
                // gulungan condong bergantian seperti per yang ditarik
                var p = P(Mathf.Lerp(x0, x1, i / (float)n) + Mathf.Sin(a) * pitch * 0.42f, y + Mathf.Cos(a) * rr, h + Mathf.Sin(a) * rr);
                if (i > 0)
                {
                    Strand(b, prev, p, 0.0105f, Razor);
                    if (i % 2 == 0)
                    {
                        var al = (p - prev).normalized; var rad = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)); var sd = Vector3.Cross(al, rad).normalized;
                        Barb(b, (p + prev) * 0.5f, al, i % 4 == 0 ? rad : sd, 0.042f, 0.014f);
                    }
                }
                prev = p;
            }
        }

        internal static void BarbedLine(MB b, Vector3 a, Vector3 e)
        {
            float len = (e - a).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.5f)); var al = (e - a) / len; var p0 = a;
            for (int i = 1; i <= n; i++) // sedikit kendur di antara tiang
            {
                var p1 = Vector3.Lerp(a, e, i / (float)n) + Vector3.forward * (0.02f * Mathf.Sin(i / (float)n * Mathf.PI));
                Strand(b, p0, p1, 0.008f, Wire); p0 = p1;
            }
            for (float x = 0.12f; x < len; x += 0.17f) { var c = a + al * x; Barb(b, c, al, Vector3.Cross(al, Vector3.forward).normalized, 0.035f, 0.01f); Barb(b, c, al, Vector3.back, 0.035f, 0.01f); }
        }

        static Color Paint(DoorKind k) => k == DoorKind.Red ? G(172, 28, 22) : k == DoorKind.Blue ? G(28, 72, 176) : Galv;

        // Satu daun gerbang geser: ujung luar di x = 0 (tepi bukaan), memanjang ke +x sejauh len sel (mirror: ke -x). Tipis dan tanpa
        // penyangga menyamping supaya bisa lewat di celah antara tiang pemandu dan muka gedung.
        public static Mesh Leaf(DoorKind kind, int len, bool mirror)
        {
            int key = (int)kind * 100 + len * 2 + (mirror ? 1 : 0);
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); float sg = mirror ? -1f : 1f; bool fence = kind == DoorKind.Auto;
            var body = Paint(kind); float bm = fence ? 0f : 1f; var dark = fence ? GalvD : Color.Lerp(body, Black, 0.5f); dark.a = 1f;
            float x0 = -LeafTail, x1 = len - 0.02f, lo = 0.19f, t = fence ? 0.075f : 0.10f, mid = fence ? 1.02f : 1.08f;
            float X(float x) => sg * x;
            void B(float x, float y, float h, float sx, float sy, float sh, Color c, float m = 0f) => Box(b, P(X(x), y, h), new Vector3(sx, sy, sh), c, m);
            float cx = (x0 + x1) * 0.5f, w = x1 - x0;

            // ---- rangka luar & palang tengah
            B(cx, 0f, lo, w, t, t, body, bm); B(cx, 0f, GateH, w, t, t, body, bm); B(cx, 0f, mid, w, t * 0.8f, t * 0.8f, body, bm);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f)); float bay = w / bays;
            foreach (int sd in new[] { -1, 1 }) B(cx, sd * 0.11f, GateH, w, 0.045f, 0.06f, body, bm); // rangka puncak kembar berpalang: pejal dilihat dari atas
            for (float x = x0 + 0.02f; x < x1; x += 0.38f) B(x, 0f, GateH, 0.04f, 0.24f, 0.045f, dark, fence ? 0f : bm);
            for (int i = 0; i <= bays; i++)
            {
                float x = x0 + i * bay;
                B(x, 0f, (lo + GateH) * 0.5f, t, t * 1.05f, GateH - lo, body, bm);
                Tube(b, P(X(x), 0f, GateH), P(X(x), 0f, GateH + CoilR * 2f + 0.08f), 0.016f, GalvD, 5); // pasak penahan kawat silet
                // roda di bawah daun, berjalan di alur rel
                float wx = i == 0 ? x + 0.22f : i == bays ? x - 0.22f : x;
                CarModel.Cyl(b, P(X(wx), -0.03f, WheelR + 0.02f), P(X(wx), 0.03f, WheelR + 0.02f), WheelR, WheelR, Rubber, 14, Galv);
                foreach (int sd in new[] { -1, 1 }) B(wx, sd * 0.042f, 0.13f, 0.07f, 0.014f, 0.16f, dark);
            }
            for (int k = 0; k < 5; k++) B(x1 - 0.012f, 0f, 0.42f + k * 0.34f, 0.03f, t * 1.15f, 0.17f, k % 2 == 0 ? Yellow : Black, 1f); // bibir depan berpita bahaya

            for (int i = 0; i < bays; i++)
            {
                float a = x0 + i * bay + t * 0.5f, e = x0 + (i + 1) * bay - t * 0.5f, c = (a + e) * 0.5f;
                if (fence)
                {
                    float m0 = Mathf.Min(X(a), X(e)), m1 = Mathf.Max(X(a), X(e));
                    Netting(b, m0, m1, lo + t * 0.5f, mid - t * 0.4f, 0f, 0.125f); Netting(b, m0, m1, mid + t * 0.4f, GateH - t * 0.5f, 0f, 0.125f);
                    bool up = i % 2 == 0; Tube(b, P(X(a), 0.03f, up ? lo : GateH), P(X(e), 0.03f, up ? GateH : lo), 0.017f, GalvD, 5); // skur miring
                }
                else
                {
                    // pelat baja bergelombang di bawah, jeruji di atas
                    float bot = lo + t * 0.5f, top = mid - t * 0.4f;
                    Box(b, P(X(c), 0f, (bot + top) * 0.5f), new Vector3(e - a, 0.03f, top - bot), body, 1f);
                    int ribs = Mathf.Max(3, Mathf.RoundToInt((e - a) / 0.17f));
                    for (int k = 0; k < ribs; k++) { float x = Mathf.Lerp(a, e, (k + 0.5f) / ribs); B(x, 0f, (bot + 0.24f + top) * 0.5f, (e - a) / ribs * 0.5f, 0.062f, top - bot - 0.26f, k % 2 == 0 ? body : Color.Lerp(body, dark, 0.35f), 1f); }
                    // garis bahaya kuning-hitam di kaki gerbang, dua sisi
                    B(c, 0f, bot + 0.11f, e - a, 0.066f, 0.2f, Yellow, 1f);
                    foreach (int sd in new[] { -1, 1 })
                        for (float x = a; x < e - 0.02f; x += 0.2f)
                        {
                            float q0 = bot + 0.012f, q1 = bot + 0.208f, y = sd * 0.036f;
                            float s0 = Mathf.Min(x, e), s1 = Mathf.Min(x + 0.1f, e), s2 = Mathf.Min(x + 0.2f, e), s3 = Mathf.Min(x + 0.1f, e); int f = b.v.Count;
                            b.Quad(P(X(s0), y, q0), P(X(s1), y, q0), P(X(s2), y, q1), P(X(s3), y, q1), Black, false, Vector3.up * sd); CarModel.Tag(b, f, 1f);
                        }
                    int bars = Mathf.Max(3, Mathf.RoundToInt((e - a) / 0.16f));
                    for (int k = 1; k < bars; k++) { float x = X(Mathf.Lerp(a, e, k / (float)bars)); Tube(b, P(x, 0f, mid), P(x, 0f, GateH), 0.019f, body, 6, 1f); }
                    B(c, 0f, (mid + GateH) * 0.5f + 0.06f, e - a, 0.035f, 0.035f, body, 1f);
                }
            }

            // ---- papan peringatan & kotak kunci
            float sx0 = x0 + bay * 0.5f;
            foreach (int sd in new[] { -1, 1 })
            {
                var r = Vector3.right * -sd; float y = sd * (t * 0.5f + 0.014f);
                if (!fence && sd > 0) { } // gerbang kartu selalu dilihat dari selatan: punggung papan hanya mengintip di balik jeruji
                else if (fence)
                {
                    Box(b, P(X(sx0), y, 1.30f), new Vector3(0.66f, 0.016f, 0.34f), Black, 1f); Box(b, P(X(sx0), y + sd * 0.005f, 1.30f), new Vector3(0.61f, 0.016f, 0.29f), Yellow, 1f);
                    CarModel.Text(b, "AWAS", P(X(sx0), y + sd * 0.017f, 1.30f), r, Vector3.back, 0.034f, Black);
                }
                else
                {
                    Box(b, P(X(sx0), y, 1.46f), new Vector3(0.70f, 0.018f, 0.34f), White, 1f); Box(b, P(X(sx0), y + sd * 0.005f, 1.46f), new Vector3(0.65f, 0.018f, 0.29f), body, 1f);
                    CarModel.Text(b, "STOP", P(X(sx0), y + sd * 0.018f, 1.46f), r, Vector3.back, 0.036f, White);
                }
                B(x1 - 0.13f, sd * (t * 0.5f + 0.03f), mid + 0.02f, 0.17f, 0.07f, 0.26f, Dark);
                if (!fence) { var lc = body * 1.9f; lc.a = 1f; B(x1 - 0.13f, sd * (t * 0.5f + 0.07f), mid + 0.08f, 0.10f, 0.012f, 0.05f, lc, 3f); } // lampu pembaca kartu
                else B(x1 - 0.13f, sd * (t * 0.5f + 0.07f), mid + 0.02f, 0.05f, 0.02f, 0.06f, Yellow);                                              // gembok
            }

            // ---- kawat silet: gulungan besar di atas rangka + kawat duri lurus yang mengikat puncaknya
            Coil(b, Mathf.Min(X(x0), X(x1)), Mathf.Max(X(x0), X(x1)), 0f, GateH + CoilR + 0.05f, CoilR, 0.15f, key);
            BarbedLine(b, P(X(x0), 0f, GateH + CoilR * 2f + 0.07f), P(X(x1), 0f, GateH + CoilR * 2f + 0.07f));
            CarModel.Weld(b);
            return cache[key] = Build(b, "Gate" + key);
        }

        // Pelat huruf corridor (A/B) di daun gerbang, menghadap kamera.
        public static Mesh MarkPlate(string s, DoorKind kind)
        {
            int key = 9000 + s[0] * 4 + (int)kind; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); Plate(b, s, 1.12f); return cache[key] = Build(b, "Mark" + key);
        }

        // Papan bertiang dengan tulisan CORRIDOR + huruf, untuk gerbang yang membujur.
        public static Mesh MarkSign(string s)
        {
            int key = 9900 + s[0]; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); Tube(b, P(0, 0.05f, 0), P(0, 0.05f, 3.5f), 0.05f, GalvD, 8); Plate(b, s, 2.75f);
            Box(b, P(0, 0, 2.02f), new Vector3(1.96f, 0.03f, 0.40f), Black, 1f); CarModel.Text(b, "CORRIDOR", P(0, -0.02f, 2.02f), Vector3.right, Vector3.back, 0.055f, White);
            return cache[key] = Build(b, "Mark" + key);
        }

        static void Plate(MB b, string s, float h)
        {
            Box(b, P(0, 0, h), new Vector3(1.22f, 0.03f, 1.22f), Black, 1f); Box(b, P(0, -0.008f, h), new Vector3(1.12f, 0.03f, 1.12f), Yellow, 1f);
            // huruf tebal 5x7; selain A/B memakai huruf papan biasa
            string[] g = s == "A" ? new[] { "01110", "11011", "11011", "11111", "11011", "11011", "11011" } : s == "B" ? new[] { "11110", "11011", "11011", "11110", "11011", "11011", "11110" } : null;
            if (g == null) { CarModel.Text(b, s, P(0, -0.028f, h), Vector3.right, Vector3.back, 0.185f, Black); return; }
            const float px = 0.14f;
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < 5; x++)
                {
                    if (g[y][x] != '1') continue; int e = x; while (e < 4 && g[y][e + 1] == '1') e++;
                    Box(b, P(((x + e) * 0.5f - 2f) * px, -0.024f, h + (3f - y) * px), new Vector3((e - x + 1) * px, 0.02f, px * 1.02f), Black, 1f); x = e;
                }
        }

        internal static Mesh Build(MB b, string name)
        {
            if (b.v.Count <= 65000) return b.Build(name);
            var me = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            me.SetVertices(b.v); me.SetNormals(b.n); me.SetColors(b.c); me.SetUVs(0, b.uv); if (b.l.Count > 0) { b.Pad(); me.SetUVs(1, b.l); } me.SetTriangles(b.t, 0); me.RecalculateBounds();
            return me;
        }

        public const float LeafTail = 0.15f, LeafLip = 0.2f, PostBack = 0.46f;
        const float WheelR = 0.075f;

        // Rel di tanah: membentang di bukaan (0..n) dan sepanjang muka gedung di kedua sisinya, dengan penahan di ujung.
        public static Mesh Rail(int n, int leaf)
        {
            int key = 3000 + n * 20 + leaf; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); float a = -leaf + 0.02f, e = n + leaf - 0.02f, c = (a + e) * 0.5f, len = e - a;
            Box(b, P(c, 0f, 0.006f), new Vector3(len, 0.17f, 0.012f), G(58, 60, 62, 0.8f));
            foreach (int sd in new[] { -1, 1 }) Box(b, P(c, sd * 0.052f, 0.016f), new Vector3(len, 0.022f, 0.022f), GalvD);
            for (float x = a + 0.3f; x < e; x += 0.8f) Box(b, P(x, 0f, 0.007f), new Vector3(0.10f, 0.26f, 0.014f), Dark);
            foreach (float x in new[] { a + 0.04f, e - 0.04f }) for (int k = 0; k < 4; k++) Box(b, P(x, 0f, 0.05f + k * 0.1f), new Vector3(0.09f, 0.16f, 0.1f), k % 2 == 0 ? Yellow : Black, 1f);
            CarModel.Weld(b); return cache[key] = b.Build("GateRail" + key);
        }

        // Tiang pemandu: berdiri di mulut bukaan menempel sudut gedung, di belakang jalur daun (arm = arah daun di sumbu y).
        // Rol penjepit menahan daun tetap tegak, lampu tanda di puncak.
        public static Mesh Post(DoorKind kind, int arm)
        {
            int key = 1000 + (int)kind * 2 + (arm > 0 ? 1 : 0);
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); var body = kind == DoorKind.Auto ? GalvD : Color.Lerp(Paint(kind), Black, 0.25f); body.a = kind == DoorKind.Auto ? 0.3f : 1f; float m = kind == DoorKind.Auto ? 0f : 1f;
            const float H = 2.55f;
            Box(b, P(0, 0, 0.09f), new Vector3(0.36f, 0.36f, 0.18f), Concrete); Box(b, P(0, 0, 0.195f), new Vector3(0.28f, 0.28f, 0.03f), GalvD);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) CarModel.Cyl(b, P(sx * 0.115f, sy * 0.115f, 0.2f), P(sx * 0.115f, sy * 0.115f, 0.24f), 0.016f, 0.013f, Galv, 6);
            Box(b, P(0, 0, H * 0.5f + 0.1f), new Vector3(0.18f, 0.18f, H - 0.2f), body, m);
            for (int i = 0; i < 6; i++) Box(b, P(0, 0, 0.62f + i * 0.1f), new Vector3(0.192f, 0.192f, 0.1f), i % 2 == 0 ? Yellow : Black, 1f);
            foreach (float h in new[] { 0.42f, 1.72f }) // lengan rol
            {
                Box(b, P(0, 0, h), new Vector3(0.23f, 0.23f, 0.10f), Dark); Box(b, P(0, arm * (PostBack - 0.12f) * 0.5f, h), new Vector3(0.07f, PostBack - 0.12f, 0.06f), Dark);
                CarModel.Cyl(b, P(0, arm * (PostBack - 0.10f), h - 0.07f), P(0, arm * (PostBack - 0.10f), h + 0.07f), 0.045f, 0.045f, Rubber, 12, Galv);
            }
            Box(b, P(0, -arm * 0.13f, 1.28f), new Vector3(0.15f, 0.09f, 0.28f), Dark); // kotak motor
            Box(b, P(0, 0, H), new Vector3(0.26f, 0.26f, 0.06f), Dark); Box(b, P(0, 0, H + 0.05f), new Vector3(0.18f, 0.18f, 0.05f), Dark);
            CarModel.Cyl(b, P(0, 0, H + 0.07f), P(0, 0, H + 0.13f), 0.08f, 0.08f, Dark, 12);
            var lc = LampColor(kind) * 1.5f; lc.a = 1f;
            CarModel.Ball(b, P(0, 0, H + 0.17f), new Vector3(0.072f, 0.072f, 0.10f), lc, 3f, 12);
            foreach (float a in new[] { 0f, 60f, 120f }) { var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f) * 0.09f; Tube(b, P(d.x, d.y, H + 0.1f), P(0, 0, H + 0.29f), 0.008f, Dark, 4); Tube(b, P(-d.x, -d.y, H + 0.1f), P(0, 0, H + 0.29f), 0.008f, Dark, 4); }
            CarModel.Weld(b);
            return cache[key] = b.Build("GatePost" + key);
        }
        public const float PostLampH = 2.72f;
        public static Color LampColor(DoorKind k) => k == DoorKind.Red ? new Color(1f, 0.16f, 0.1f) : k == DoorKind.Blue ? new Color(0.16f, 0.42f, 1f) : new Color(1f, 0.6f, 0.12f);

        // ------------------------------------------------------------ lampu lalu lintas
        // Bentuk klasik: tiang tegak, kotak tiga lampu berdiri di puncaknya, kotak penyeberang dan tombolnya di sisi tiang,
        // Semua bagian menempel pada tiang, jadi mudah dikenali dari sudut kamera.
        const float HeadH = 2.22f, LensR = 0.122f, LensV = 0.160f, LensGap = 0.375f, HeadY = -0.15f; // LensV > LensR: kamera melihat dari atas, lensa dibuat agak tinggi supaya tampak bulat
        static readonly Color Pole0 = G(44, 60, 56, 0.45f), Body0 = G(238, 176, 22), Face = G(20, 22, 22);
        static float LensH(int i) => HeadH + (1 - i) * LensGap;

        static Mesh Pole(int side)
        {
            int key = 2000 + (side > 0 ? 1 : 0); if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); const float top = 3.02f;
            CarModel.Cyl(b, P(0, 0, 0), P(0, 0, 0.06f), 0.22f, 0.21f, Concrete, 16);
            CarModel.Cyl(b, P(0, 0, 0.06f), P(0, 0, 0.12f), 0.16f, 0.15f, Pole0, 16); CarModel.Cyl(b, P(0, 0, 0.12f), P(0, 0, 0.46f), 0.125f, 0.085f, Pole0, 16); CarModel.Cyl(b, P(0, 0, 0.46f), P(0, 0, 0.51f), 0.1f, 0.1f, Pole0, 16);
            CarModel.Cyl(b, P(0, 0, 0.51f), P(0, 0, top), 0.06f, 0.052f, Pole0, 14); CarModel.Ball(b, P(0, 0, top + 0.03f), new Vector3(0.075f, 0.075f, 0.07f), Pole0, 0f, 14);
            for (int i = 0; i < 2; i++) CarModel.Cyl(b, P(0, 0, 0.70f + i * 0.17f), P(0, 0, 0.78f + i * 0.17f), 0.064f, 0.064f, White, 14, null, 1f); // pita pantul
            // tombol penyeberang + kotak orang berdiri/berjalan, di sisi jalan
            float x = side * 0.06f;
            Box(b, P(x, -0.07f, 1.06f), new Vector3(0.13f, 0.09f, 0.20f), Body0, 1f); CarModel.Cyl(b, P(x, -0.112f, 1.04f), P(x, -0.135f, 1.04f), 0.036f, 0.032f, Galv, 14); Box(b, P(x, -0.117f, 1.12f), new Vector3(0.09f, 0.006f, 0.035f), White, 1f);
            x = side * 0.22f; Box(b, P(side * 0.08f, 0f, 1.36f), new Vector3(0.18f, 0.05f, 0.05f), Pole0);
            Box(b, P(x, -0.03f, 1.36f), new Vector3(0.28f, 0.13f, 0.42f), Body0, 1f); Box(b, P(x, -0.097f, 1.36f), new Vector3(0.235f, 0.012f, 0.365f), Face, 1f);
            var man = new Color(1.5f, 0.22f, 0.14f); // orang merah: jangan menyeberang
            CarModel.Ball(b, P(x, -0.106f, 1.475f), new Vector3(0.028f, 0.008f, 0.037f), man, 3f, 12); Box(b, P(x, -0.106f, 1.365f), new Vector3(0.062f, 0.008f, 0.125f), man, 3f);
            foreach (int sd in new[] { -1, 1 }) { Box(b, P(x + sd * 0.047f, -0.106f, 1.372f), new Vector3(0.018f, 0.008f, 0.115f), man, 3f); Box(b, P(x + sd * 0.018f, -0.106f, 1.25f), new Vector3(0.025f, 0.008f, 0.11f), man, 3f); }
            CarModel.Weld(b); return cache[key] = b.Build("TrafficPole" + key);
        }

        // Kotak tiga lampu (merah, kuning, hijau) menghadap -y, menempel di depan tiang. Titik nol = kaki tiang.
        static Mesh Head()
        {
            const int key = 2005; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); const float w = 0.36f, d = 0.19f; float lo = LensH(2) - 0.2f, hi = LensH(0) + 0.2f;
            foreach (float h in new[] { lo + 0.07f, hi - 0.07f }) { Box(b, P(0, HeadY * 0.4f, h), new Vector3(0.07f, 0.14f, 0.05f), Pole0); CarModel.Cyl(b, P(0, 0, h - 0.035f), P(0, 0, h + 0.035f), 0.075f, 0.075f, Pole0, 14); }
            for (int i = 0; i < 3; i++) // tiga modul dengan celah sambungan, sudut dibulatkan
            {
                float h = LensH(i), mh = LensGap - 0.014f;
                Box(b, P(0, HeadY, h), new Vector3(w - 0.07f, d, mh), Body0, 1f); Box(b, P(0, HeadY, h), new Vector3(w, d - 0.07f, mh), Body0, 1f);
                foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) CarModel.Cyl(b, P(sx * (w * 0.5f - 0.035f), HeadY + sy * (d * 0.5f - 0.035f), h - mh * 0.5f), P(sx * (w * 0.5f - 0.035f), HeadY + sy * (d * 0.5f - 0.035f), h + mh * 0.5f), 0.035f, 0.035f, Body0, 10, null, 1f);
            }
            Box(b, P(0, HeadY, HeadH), new Vector3(w - 0.05f, d - 0.03f, hi - lo - 0.03f), Face, 1f);
            Box(b, P(0, HeadY, hi + 0.005f), new Vector3(w - 0.07f, d - 0.05f, 0.05f), Body0, 1f, 0.8f); Box(b, P(0, HeadY, lo - 0.005f), new Vector3(w - 0.09f, d - 0.06f, 0.04f), Body0, 1f);
            float f = HeadY - d * 0.5f;
            for (int i = 0; i < 3; i++)
            {
                float h = LensH(i); var off = i == 0 ? G(128, 20, 16, 0.2f) : i == 1 ? G(138, 88, 14, 0.2f) : G(14, 96, 58, 0.2f);
                CarModel.Ball(b, P(0, f - 0.002f, h), new Vector3(LensR + 0.022f, 0.02f, LensV + 0.022f), Face, 0f, 22);
                CarModel.Ball(b, P(0, f - 0.012f, h), new Vector3(LensR, 0.03f, LensV), off, 0f, 20);
                for (int k = 0; k < 10; k++) // topi pelindung melengkung di atas tiap lampu
                {
                    float a0 = Mathf.PI * (0.06f + k * 0.088f), a1 = Mathf.PI * (0.06f + (k + 1) * 0.088f), r = LensR + 0.022f;
                    Vector3 Q(float a, float y, float rr) => P(Mathf.Cos(a) * rr, y, h + Mathf.Sin(a) * (rr + LensV - LensR));
                    float l0 = 0.02f + 0.030f * Mathf.Sin(a0), l1 = 0.02f + 0.030f * Mathf.Sin(a1); var nr = P(Mathf.Cos((a0 + a1) * 0.5f), 0, Mathf.Sin((a0 + a1) * 0.5f));
                    b.Quad(Q(a0, f, r), Q(a1, f, r), Q(a1, f - l1, r), Q(a0, f - l0, r), Body0, false, nr); b.Quad(Q(a0, f, r - 0.012f), Q(a1, f, r - 0.012f), Q(a1, f - l1, r - 0.012f), Q(a0, f - l0, r - 0.012f), Face, false, -nr);
                }
            }
            CarModel.Weld(b); return cache[key] = b.Build("TrafficHead");
        }
        // lensa menyala (menutupi lensa padam); warnanya > 1 supaya berpendar lewat bloom
        static Mesh Lens(int i)
        {
            int key = 2010 + i; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); var col = i == 0 ? new Color(1.6f, 0.20f, 0.12f) : i == 1 ? new Color(1.9f, 1.05f, 0.14f) : new Color(0.16f, 1.6f, 0.7f);
            CarModel.Ball(b, P(0, HeadY - 0.112f, LensH(i)), new Vector3(LensR * 0.98f, 0.034f, LensV * 0.98f), col, 3f, 20);
            return cache[key] = b.Build("TrafficLens" + i);
        }

        // ------------------------------------------------------------ tiang lampu jalan (dulu gambar datar tampak atas)
        // Kaki beton di trotoar (lokal y = -0.45), tiang meruncing 4 m, leher melengkung lalu lengan lurus menjulur ke jalan (+y),
        // kepala lampu "kobra" dengan kaca bawah yang berpendar (padam: kaca gelap). Titik nol = titik gambar lama.
        public const float LampTop = 4.05f, LampBase = -0.45f, LampHead = 0.95f;
        static Mesh LampPost(bool broken)
        {
            int key = 2100 + (broken ? 1 : 0); if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); const float top = LampTop, by = LampBase, hy = LampHead, bend = 0.34f;
            var pole = G(58, 64, 66, 0.4f); var poleD = G(38, 42, 44, 0.5f); var rust = G(92, 58, 38, 0.9f);
            CarModel.Cyl(b, P(0, by, 0), P(0, by, 0.07f), 0.21f, 0.2f, Concrete, 16);
            CarModel.Cyl(b, P(0, by, 0.07f), P(0, by, 0.16f), 0.15f, 0.145f, poleD, 16);
            CarModel.Cyl(b, P(0, by, 0.16f), P(0, by, 0.62f), 0.12f, 0.092f, pole, 16);
            CarModel.Cyl(b, P(0, by, 0.62f), P(0, by, 0.68f), 0.1f, 0.1f, poleD, 16);
            CarModel.Cyl(b, P(0, by, 0.68f), P(0, by, top), 0.074f, 0.054f, pole, 14);
            CarModel.Cyl(b, P(0, by, 2.35f), P(0, by, 2.42f), 0.07f, 0.07f, poleD, 14);                       // sambungan tiang
            Box(b, P(0, by - 0.085f, 0.42f), new Vector3(0.09f, 0.03f, 0.16f), poleD);                            // pintu panel kabel
            CarModel.Cyl(b, P(0, by, 0.17f), P(0, by, 0.3f), 0.125f, 0.118f, rust, 16, null, 0f);                 // karat di kaki
            // leher melengkung seperempat lingkaran, lalu lengan lurus
            Vector3 prev = P(0, by, top);
            for (int i = 1; i <= 7; i++)
            {
                float th = Mathf.PI - i / 7f * Mathf.PI * 0.5f; var q = P(0, by + bend + bend * Mathf.Cos(th), top + bend * Mathf.Sin(th));
                CarModel.Cyl(b, prev, q, 0.054f, 0.05f, pole, 12); prev = q;
            }
            var end = P(0, hy - 0.22f, top + bend + 0.03f);
            CarModel.Cyl(b, prev, end, 0.05f, 0.044f, pole, 12);
            CarModel.Cyl(b, P(0, by + 0.08f, top - 0.25f), P(0, by + bend + 0.42f, top + bend - 0.02f), 0.022f, 0.022f, poleD, 8); // batang penopang
            // kepala kobra: rumah lampu meruncing + tutup atas
            Box(b, P(0, hy, top + bend - 0.02f), new Vector3(0.3f, 0.66f, 0.13f), G(70, 76, 80, 0.35f), 0f, 0.8f);
            CarModel.Ball(b, P(0, hy + 0.02f, top + bend + 0.045f), new Vector3(0.15f, 0.34f, 0.055f), G(62, 68, 72, 0.35f), 0f, 16);
            var lens = broken ? G(30, 32, 36, 0.1f) : new Color(1.9f, 1.45f, 0.85f);
            CarModel.Ball(b, P(0, hy + 0.03f, top + bend - 0.085f), new Vector3(0.115f, 0.25f, 0.035f), lens, broken ? 0f : 3f, 16);
            CarModel.Weld(b); return cache[key] = b.Build("StreetLampPost" + key);
        }
        // model tiang lampu; kembalikan titik tanah tepat di bawah kepala lampu
        public static Transform LampPost(Transform parent, Vector2 pos, float rot, bool broken)
        {
            var go = new GameObject("StreetLamp"); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, 0, rot);
            var me = LampPost(broken);
            CarModel.Part(go.transform, "model", me, CarModel.Mat, Order.Wall + 1); CarModel.Part(go.transform, "shadow", me, CarModel.ShadowMat, Order.Blood + 1);
            return go.transform;
        }

        // dir = arah jalan dari trotoar. Semua lampu rusak: hanya kuning yang berkedip. Kepala lampu selalu ke selatan (ke kamera),
        // hanya menyerong sedikit ke arah jalan.
        public static void TrafficLight(Transform parent, Vector2 pos, Vector2 dir, int seed)
        {
            var rnd = new System.Random(seed); float R() => (float)rnd.NextDouble();
            var go = new GameObject("TrafficLight"); go.transform.SetParent(parent, false); go.transform.position = pos;
            int side = dir.x > 0.3f ? 1 : dir.x < -0.3f ? -1 : R() < 0.5f ? 1 : -1;
            var rot = new GameObject("body").transform; rot.SetParent(go.transform, false); rot.localRotation = Quaternion.Euler(0, 0, side * (3f + R() * 6f)); rot.localScale = Vector3.one * 1.12f;
            foreach (var me in new[] { Pole(side), Head() })
            {
                CarModel.Part(rot, "model", me, CarModel.Mat, Order.Wall + 1); CarModel.Part(rot, "shadow", me, CarModel.ShadowMat, Order.Blood + 1);
            }
            var fx = go.AddComponent<TrafficSignal>();
            for (int i = 0; i < 3; i++) { fx.lens[i] = CarModel.Part(rot, "lens" + i, Lens(i), CarModel.Mat, Order.Wall + 2).GetComponent<MeshRenderer>(); fx.lensPos[i] = P(0, HeadY - 0.18f, LensH(i)); }
            fx.light2d = LightKit.Make("Signal", go.transform, Light2D.LightType.Point);
            fx.light2d.transform.position = new Vector3(pos.x, pos.y - 0.6f, 0f);
            fx.light2d.pointLightOuterRadius = 4.2f; fx.light2d.pointLightInnerRadius = 0.3f; fx.light2d.falloffIntensity = 0.6f;
            fx.halo = Art.MakeSprite("halo", rot, Art.SoftGlow, Order.Overhead, Art.Additive);
            fx.phase = R() * 1.1f;
            fx.Apply(1, 1f);
        }
    }

    // Lampu lalu lintas rusak: kuning berkedip terus (menyala & padam dengan pijar lampu halus, tidak patah-patah). Sesekali
    // korslet: kuningnya tersendat, atau merah/hijau ikut menyambar sesaat.
    public class TrafficSignal : MonoBehaviour
    {
        public readonly MeshRenderer[] lens = new MeshRenderer[3];
        public readonly Vector3[] lensPos = new Vector3[3];
        public Light2D light2d;
        public SpriteRenderer halo;
        public float phase;
        float glow, glitchIn = 5f, glitch, noiseT;
        int wrong = -1, shown = -1;
        static readonly Color[] Col = { new Color(1f, 0.16f, 0.1f), new Color(1f, 0.66f, 0.14f), new Color(0.2f, 1f, 0.5f) };

        public void Apply(int which, float k)
        {
            if (shown != which)
            {
                for (int i = 0; i < 3; i++) if (lens[i]) lens[i].enabled = false;
                shown = which; halo.transform.localPosition = lensPos[which]; light2d.color = Col[which];
            }
            lens[which].enabled = k > 0.3f;
            light2d.intensity = 1.25f * k;
            var c = Col[which]; c.a = 0.7f * k; halo.color = c; halo.transform.localScale = Vector3.one * (1.0f + 0.5f * k);
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            if (CameraRig.I && ((Vector2)transform.position - CameraRig.I.Focus).sqrMagnitude > 22f * 22f) return;
            bool on = Mathf.Repeat(Time.time + phase, 1.1f) < 0.55f;
            glitchIn -= dt;
            if (glitchIn <= 0f) { glitchIn = Random.Range(5f, 13f); glitch = Random.Range(0.25f, 0.7f); wrong = Random.value < 0.45f ? (Random.value < 0.5f ? 0 : 2) : -1; }
            int which = 1;
            if (glitch > 0f)
            {
                glitch -= dt; noiseT += dt * 26f;
                on = Mathf.PerlinNoise(noiseT, phase * 9f) > 0.48f;
                if (wrong >= 0) which = wrong;
            }
            glow = Mathf.MoveTowards(glow, on ? 1f : 0f, dt * (on ? 14f : 8f));
            Apply(which, glow);
        }
        void LateUpdate() { if (halo) halo.transform.rotation = View.Upright; }
    }
}
