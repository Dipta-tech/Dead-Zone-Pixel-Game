using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Perabot jalan 3D yang dibangun dari kode: gerbang antar-area (rangka, jaring kawat / pelat baja, kawat silet melingkar
    // di atasnya) dan tiang lampu lalu lintas. Ruang model sama dengan CarModel: tinggi h = -z, digambar shader DZCar.
    public static class StreetModel
    {
        static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte);
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static readonly Color Galv = G(150, 156, 162, 0.25f), GalvD = G(96, 102, 108, 0.3f), Wire = G(136, 142, 148, 0.2f), Razor = G(190, 196, 204, 0f), Black = G(12, 12, 13), Dark = G(36, 38, 42, 0.7f),
            Concrete = G(116, 114, 108), Yellow = G(232, 178, 24), Rubber = G(30, 30, 32), White = G(226, 226, 220);
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();
        internal static void ResetStatics() { cache.Clear(); }

        public const float GateH = 1.95f, CoilR = 0.18f;

        static void Box(MB b, Vector3 c, Vector3 s, Color col, float mat = 0f) => CarModel.Box(b, c, s, col, mat);
        static void Tube(MB b, Vector3 a, Vector3 e, float r, Color col, int seg = 6, float mat = 0f) => CarModel.Cyl(b, a, e, r, r, col, seg, null, mat);

        // kawat tipis tanpa tutup ujung (3 sisi): ribuan batang tetap ringan
        static void Strand(MB b, Vector3 a, Vector3 e, float r, Color col)
        {
            var ax = (e - a).normalized; var u = Vector3.Cross(ax, Mathf.Abs(ax.z) < 0.9f ? Vector3.forward : Vector3.up).normalized; var w = Vector3.Cross(ax, u);
            int f = b.v.Count;
            for (int i = 0; i < 3; i++) { float an = i * Mathf.PI * 2f / 3f; var d = u * Mathf.Cos(an) + w * Mathf.Sin(an); b.Add(a + d * r, d, col); b.Add(e + d * r, d, col); }
            for (int i = 0; i < 3; i++) { int p = f + i * 2, q = f + (i + 1) % 3 * 2; b.Tri(p, p + 1, q + 1); b.Tri(p, q + 1, q); }
        }

        // jaring kawat belah ketupat di bidang xz antara (x0, h0) dan (x1, h1)
        static void Netting(MB b, float x0, float x1, float h0, float h1, float y, float gap)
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
        static void Barb(MB b, Vector3 c, Vector3 along, Vector3 side, float len, float wid)
        {
            var n = Vector3.Cross(along, side).normalized; int f = b.v.Count;
            b.Add(c + side * len, n, Razor); b.Add(c + along * wid, n, Razor); b.Add(c - side * len, n, Razor); b.Add(c - along * wid, n, Razor);
            b.Tri(f, f + 1, f + 2); b.Tri(f, f + 2, f + 3);
        }

        // gulungan kawat silet (concertina) sepanjang x0..x1, pusat di (y, h)
        static void Coil(MB b, float x0, float x1, float y, float h, float r, float pitch, int seed)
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

        static void BarbedLine(MB b, Vector3 a, Vector3 e)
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

        // Satu daun gerbang: engsel di x = 0, memanjang ke +x sejauh len sel (mirror: ke -x).
        public static Mesh Leaf(DoorKind kind, int len, bool mirror)
        {
            int key = (int)kind * 100 + len * 2 + (mirror ? 1 : 0);
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); float sg = mirror ? -1f : 1f; bool fence = kind == DoorKind.Auto;
            var body = Paint(kind); float bm = fence ? 0f : 1f; var dark = fence ? GalvD : Color.Lerp(body, Black, 0.5f); dark.a = 1f;
            float x0 = 0.07f, x1 = len - 0.03f, lo = 0.12f, t = fence ? 0.075f : 0.10f, mid = fence ? 1.02f : 1.08f;
            float X(float x) => sg * x;
            void B(float x, float y, float h, float sx, float sy, float sh, Color c, float m = 0f) => Box(b, P(X(x), y, h), new Vector3(sx, sy, sh), c, m);
            float cx = (x0 + x1) * 0.5f, w = x1 - x0;

            // ---- rangka luar & palang tengah
            B(cx, 0f, lo, w, t, t, body, bm); B(cx, 0f, GateH, w, t, t, body, bm); B(cx, 0f, mid, w, t * 0.8f, t * 0.8f, body, bm);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / 1.5f)); float bay = w / bays;
            for (int i = 0; i <= bays; i++)
            {
                float x = x0 + i * bay;
                B(x, 0f, (lo + GateH) * 0.5f, t, t * 1.05f, GateH - lo, body, bm);
                // lengan V penahan kawat silet di puncak tiang
                foreach (int sd in new[] { -1, 1 }) Tube(b, P(X(x), 0f, GateH), P(X(x), sd * 0.23f, GateH + 0.34f), 0.018f, GalvD, 5);
                if (i == 0) continue;
                // penyangga kaki depan-belakang + roda: gerbang tetap terbaca pejal dari samping
                foreach (int sd in new[] { -1, 1 })
                {
                    Tube(b, P(X(x), 0f, 0.80f), P(X(x), sd * 0.50f, 0.12f), 0.026f, dark, 6);
                    if (i == bays) CarModel.Cyl(b, P(X(x - 0.035f), sd * 0.50f, 0.09f), P(X(x + 0.035f), sd * 0.50f, 0.09f), 0.09f, 0.09f, Rubber, 12);
                    else { Box(b, P(X(x), sd * 0.50f, 0.06f), new Vector3(0.24f, 0.24f, 0.12f), Concrete); Box(b, P(X(x), sd * 0.50f, 0.125f), new Vector3(0.18f, 0.18f, 0.012f), Yellow, 1f); }
                }
                Tube(b, P(X(x), -0.50f, 0.12f), P(X(x), 0.50f, 0.12f), 0.024f, dark, 6);
            }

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

            // ---- kawat silet: gulungan besar di tengah lengan V + dua baris kawat duri di ujung lengan
            Coil(b, Mathf.Min(X(x0), X(x1)), Mathf.Max(X(x0), X(x1)), 0f, GateH + CoilR + 0.05f, CoilR, 0.15f, key);
            foreach (int sd in new[] { -1, 1 }) BarbedLine(b, P(X(x0), sd * 0.23f, GateH + 0.34f), P(X(x1), sd * 0.23f, GateH + 0.34f));
            CarModel.Weld(b);
            return cache[key] = Build(b, "Gate" + key);
        }

        static Mesh Build(MB b, string name)
        {
            if (b.v.Count <= 65000) return b.Build(name);
            var me = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            me.SetVertices(b.v); me.SetNormals(b.n); me.SetColors(b.c); me.SetUVs(0, b.uv); me.SetTriangles(b.t, 0); me.RecalculateBounds();
            return me;
        }

        // Tiang gerbang: pondasi beton, tiang baja berpita bahaya, engsel, topi, dan lampu tanda di puncak.
        public static Mesh Post(DoorKind kind)
        {
            int key = 1000 + (int)kind;
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); var body = kind == DoorKind.Auto ? GalvD : Color.Lerp(Paint(kind), Black, 0.25f); body.a = kind == DoorKind.Auto ? 0.3f : 1f; float m = kind == DoorKind.Auto ? 0f : 1f;
            const float H = 2.55f;
            Box(b, P(0, 0, 0.13f), new Vector3(0.52f, 0.52f, 0.26f), Concrete); Box(b, P(0, 0, 0.28f), new Vector3(0.42f, 0.42f, 0.05f), Concrete);
            Box(b, P(0, 0, 0.32f), new Vector3(0.32f, 0.32f, 0.03f), GalvD);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) CarModel.Cyl(b, P(sx * 0.125f, sy * 0.125f, 0.33f), P(sx * 0.125f, sy * 0.125f, 0.37f), 0.02f, 0.016f, Galv, 6);
            Box(b, P(0, 0, H * 0.5f + 0.15f), new Vector3(0.21f, 0.21f, H - 0.3f), body, m);
            for (int i = 0; i < 6; i++) Box(b, P(0, 0, 0.62f + i * 0.1f), new Vector3(0.222f, 0.222f, 0.1f), i % 2 == 0 ? Yellow : Black, 1f);
            foreach (float h in new[] { 0.42f, 1.75f }) { Box(b, P(0, 0, h), new Vector3(0.27f, 0.27f, 0.10f), Dark); CarModel.Cyl(b, P(0.0f, -0.16f, h - 0.1f), P(0.0f, -0.16f, h + 0.1f), 0.035f, 0.035f, Galv, 8); }
            Box(b, P(0, 0, H), new Vector3(0.30f, 0.30f, 0.06f), Dark); Box(b, P(0, 0, H + 0.05f), new Vector3(0.2f, 0.2f, 0.05f), Dark);
            CarModel.Cyl(b, P(0, 0, H + 0.07f), P(0, 0, H + 0.13f), 0.085f, 0.085f, Dark, 12);
            var lc = LampColor(kind) * 1.5f; lc.a = 1f;
            CarModel.Ball(b, P(0, 0, H + 0.17f), new Vector3(0.075f, 0.075f, 0.10f), lc, 3f, 12);
            foreach (float a in new[] { 0f, 60f, 120f }) { var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f) * 0.095f; Tube(b, P(d.x, d.y, H + 0.1f), P(0, 0, H + 0.29f), 0.008f, Dark, 4); Tube(b, P(-d.x, -d.y, H + 0.1f), P(0, 0, H + 0.29f), 0.008f, Dark, 4); }
            CarModel.Weld(b);
            return cache[key] = b.Build("GatePost" + (int)kind);
        }
        public const float PostLampH = 2.72f;
        public static Color LampColor(DoorKind k) => k == DoorKind.Red ? new Color(1f, 0.16f, 0.1f) : k == DoorKind.Blue ? new Color(0.16f, 0.42f, 1f) : new Color(1f, 0.6f, 0.12f);

        // ------------------------------------------------------------ lampu lalu lintas
        public const float PoleH = 2.75f, ArmLen = 1.55f;
        static float ArmH(float k) => PoleH - 0.28f + 0.30f * Mathf.Sin(k * 1.45f);
        static Mesh Pole()
        {
            const int key = 2000; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); var steel = G(74, 80, 84, 0.45f);
            CarModel.Cyl(b, P(0, 0, 0), P(0, 0, 0.05f), 0.2f, 0.19f, Concrete, 14);
            CarModel.Cyl(b, P(0, 0, 0.05f), P(0, 0, 0.34f), 0.125f, 0.085f, steel, 12); CarModel.Cyl(b, P(0, 0, 0.34f), P(0, 0, PoleH), 0.062f, 0.048f, steel, 12);
            CarModel.Ball(b, P(0, 0, PoleH + 0.01f), new Vector3(0.06f, 0.06f, 0.05f), steel);
            for (int i = 0; i < 4; i++) CarModel.Cyl(b, P(0, 0, 0.52f + i * 0.13f), P(0, 0, 0.65f + i * 0.13f), 0.066f, 0.066f, i % 2 == 0 ? Yellow : Black, 12, null, 1f); // pita tiang
            Vector3 q = P(0, 0, ArmH(0f)); // lengan melengkung ke atas jalan + batang penguat
            for (int i = 1; i <= 8; i++) { float k = i / 8f; var p = P(ArmLen * k, 0, ArmH(k)); Tube(b, q, p, 0.034f, steel, 8); q = p; }
            Tube(b, P(0, 0, PoleH - 0.62f), P(ArmLen * 0.42f, 0, ArmH(0.42f)), 0.016f, steel, 6);
            CarModel.Cyl(b, P(0, 0, PoleH - 0.33f), P(0, 0, PoleH - 0.22f), 0.08f, 0.08f, Dark, 10); CarModel.Cyl(b, P(0, 0, PoleH - 0.67f), P(0, 0, PoleH - 0.58f), 0.075f, 0.075f, Dark, 10);
            Box(b, P(0.11f, 0f, 1.12f), new Vector3(0.11f, 0.14f, 0.22f), Yellow, 1f); CarModel.Cyl(b, P(0.165f, 0f, 1.1f), P(0.185f, 0f, 1.1f), 0.032f, 0.028f, Galv, 10); // tombol penyeberang
            Box(b, P(-0.15f, 0f, 1.0f), new Vector3(0.16f, 0.24f, 0.42f), steel); Box(b, P(-0.235f, 0f, 1.0f), new Vector3(0.012f, 0.2f, 0.37f), Dark);                    // panel listrik
            CarModel.Weld(b); return cache[key] = b.Build("TrafficPole");
        }

        const float LensR = 0.115f, LensGap = 0.295f;
        static float LensH(int i) => -0.10f - LensR - 0.03f - i * LensGap; // relatif titik gantung
        // Kepala lampu: menghadap -y (ke kamera), titik gantung di (0,0,0). Merah, kuning, hijau dari atas ke bawah.
        static Mesh Head()
        {
            const int key = 2001; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); float top = -0.08f, hh = LensGap * 3f + 0.06f, c = top - hh * 0.5f;
            Tube(b, P(0, 0, 0.02f), P(0, 0, top), 0.022f, Dark, 6);
            Box(b, P(0, 0.07f, c), new Vector3(0.50f, 0.018f, hh + 0.16f), Yellow, 1f); Box(b, P(0, 0.06f, c), new Vector3(0.45f, 0.018f, hh + 0.11f), Black, 1f); // papan latar
            Box(b, P(0, 0.02f, c), new Vector3(0.30f, 0.17f, hh), G(30, 33, 32, 0.8f), 1f);
            for (int i = 0; i < 3; i++)
            {
                float h = LensH(i);
                var off = i == 0 ? G(92, 14, 12, 0.2f) : i == 1 ? G(112, 70, 12, 0.2f) : G(10, 66, 42, 0.2f);
                CarModel.Cyl(b, P(0, -0.06f, h), P(0, -0.085f, h), LensR + 0.022f, LensR + 0.016f, Black, 18);
                CarModel.Ball(b, P(0, -0.075f, h), new Vector3(LensR, 0.035f, LensR), off, 0f, 16);
                for (int k = 0; k < 9; k++) // topi pelindung di atas tiap lampu
                {
                    float a0 = Mathf.PI * (0.02f + k * 0.96f / 9f), a1 = Mathf.PI * (0.02f + (k + 1) * 0.96f / 9f), r = LensR + 0.026f;
                    Vector3 Q(float a, float y) => P(Mathf.Cos(a) * r, y, h + Mathf.Sin(a) * r);
                    float l0 = 0.05f + 0.07f * Mathf.Sin(a0), l1 = 0.05f + 0.07f * Mathf.Sin(a1); // pendek: kamera melihat dari atas
                    b.Quad(Q(a0, -0.06f), Q(a1, -0.06f), Q(a1, -0.06f - l1), Q(a0, -0.06f - l0), G(22, 24, 24), false, P(Mathf.Cos((a0 + a1) * 0.5f), 0, Mathf.Sin((a0 + a1) * 0.5f)));
                }
            }
            CarModel.Weld(b); return cache[key] = b.Build("TrafficHead");
        }
        // lensa menyala (menutupi lensa padam); warnanya > 1 supaya berpendar lewat bloom
        static Mesh Lens(int i)
        {
            int key = 2010 + i; if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); var col = i == 0 ? new Color(1.6f, 0.20f, 0.12f) : i == 1 ? new Color(1.9f, 1.05f, 0.14f) : new Color(0.16f, 1.6f, 0.7f);
            CarModel.Ball(b, P(0, -0.08f, LensH(i)), new Vector3(LensR * 0.97f, 0.038f, LensR * 0.97f), col, 3f, 16);
            return cache[key] = b.Build("TrafficLens" + i);
        }

        // dir = arah lengan (ke atas jalan). Semua lampu rusak: hanya kuning yang berkedip.
        public static void TrafficLight(Transform parent, Vector2 pos, Vector2 dir, int seed)
        {
            var rnd = new System.Random(seed); float R() => (float)rnd.NextDouble();
            var go = new GameObject("TrafficLight"); go.transform.SetParent(parent, false); go.transform.position = pos;
            float yaw = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg + (R() - 0.5f) * 14f;
            var pole = CarModel.Part(go.transform, "pole", Pole(), CarModel.Mat, Order.Wall + 1); pole.localRotation = Quaternion.Euler(0, 0, yaw);
            var ps = CarModel.Part(go.transform, "shadow", Pole(), CarModel.ShadowMat, Order.Blood + 1); ps.localRotation = pole.localRotation;
            // kepala menghadap kamera, agak mendongak & miring (bekas tertabrak)
            var head = new GameObject("head").transform; head.SetParent(go.transform, false); head.localPosition = pole.localRotation * P(ArmLen, 0, ArmH(1f));
            head.localRotation = Quaternion.Euler(0f, 0f, (R() - 0.5f) * 22f) * Quaternion.Euler(36f, (R() - 0.5f) * 12f, 0f); head.localScale = Vector3.one * 1.3f;
            // lengan menjulur ke utara melintas di depan lampunya sendiri (dilihat dari kamera): kepala dipasang berdiri di ujung lengan
            if (dir.y > 0.5f) head.localPosition += head.localRotation * P(0f, 0f, 1.3f * (LensGap * 3f + 0.16f));
            CarModel.Part(head, "box", Head(), CarModel.Mat, Order.Wall + 1);
            CarModel.Part(head, "shadow", Head(), CarModel.ShadowMat, Order.Blood + 1);
            var fx = go.AddComponent<TrafficSignal>();
            for (int i = 0; i < 3; i++) { fx.lens[i] = CarModel.Part(head, "lens" + i, Lens(i), CarModel.Mat, Order.Wall + 2).GetComponent<MeshRenderer>(); fx.lensPos[i] = P(0, -0.16f, LensH(i)); }
            var hp = head.TransformPoint(P(0, -0.12f, LensH(1)));
            fx.light2d = LightKit.Make("Signal", go.transform, Light2D.LightType.Point);
            fx.light2d.transform.position = new Vector3(hp.x, hp.y - 0.35f, 0f);
            fx.light2d.pointLightOuterRadius = 4.2f; fx.light2d.pointLightInnerRadius = 0.3f; fx.light2d.falloffIntensity = 0.6f;
            fx.halo = Art.MakeSprite("halo", head, Art.SoftGlow, Order.Overhead, Art.Additive);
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
