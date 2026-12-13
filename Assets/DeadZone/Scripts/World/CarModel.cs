using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Bentuk 3D kendaraan jalanan, dibangun dari kode (tanpa file model) seperti HeliModel. Ruang model: +x depan,
    // +y sisi kiri, tinggi h = -z (ban menyentuh tanah di h = 0). Digambar oleh shader DZCar.
    // Bodi & kabin = deretan penampang (ring) sepanjang x; detail (lampu, gril, spion, pelek, dsb.) ditempel di atasnya.
    public static class CarModel
    {
        public const int Red = 0, Pickup = 1, Green = 2, Taxi = 3, Police = 4, Ambulance = 5, BurntSedan = 6, BurntVan = 7, Grey = 8, Suv = 9, Bus = 10;

        class Spec
        {
            public float L, W, H;                 // panjang, lebar, tinggi
            public float sill = 0.17f, wheel = 0.23f, axF, axR;
            public float[,] deck, roof;           // profil samping: garis kap/bagasi dan garis atap (x, h)
            public float[,] win;                  // jendela samping (x0, x1)
            public float wsA, wsB, rwA, rwB;      // rentang x kaca depan & kaca belakang
            public float inset = 0.87f, tumble = 0.30f, crown = 0.025f, corner = 0.22f;
            public float[] doors;                 // garis pintu
            public int cells;                     // panjang tapak di peta (sel), lebar selalu 2
        }

        static readonly Spec Sedan = new Spec
        {
            L = 2.9f, W = 1.26f, H = 1.02f, axF = 0.90f, axR = -0.88f, cells = 3,
            deck = new[,] { { -1.45f, 0.42f }, { -1.43f, 0.54f }, { -1.36f, 0.64f }, { -1.1f, 0.675f }, { -0.8f, 0.68f }, { 0.55f, 0.68f }, { 0.95f, 0.645f }, { 1.25f, 0.59f }, { 1.39f, 0.53f }, { 1.45f, 0.42f } },
            roof = new[,] { { -1.04f, 0.665f }, { -0.66f, 0.95f }, { -0.45f, 1.0f }, { -0.1f, 1.02f }, { 0.12f, 0.985f }, { 0.22f, 0.95f }, { 0.68f, 0.665f } },
            win = new[,] { { -0.82f, -0.30f }, { -0.24f, 0.44f } }, wsA = 0.24f, wsB = 0.64f, rwA = -0.99f, rwB = -0.68f, doors = new[] { -0.74f, -0.27f, 0.50f },
        };
        static readonly Spec Hatch = new Spec
        {
            L = 2.5f, W = 1.22f, H = 1.06f, axF = 0.78f, axR = -0.76f, cells = 3,
            deck = new[,] { { -1.25f, 0.42f }, { -1.23f, 0.58f }, { -1.18f, 0.68f }, { 0.45f, 0.69f }, { 0.8f, 0.65f }, { 1.08f, 0.59f }, { 1.2f, 0.52f }, { 1.25f, 0.42f } },
            roof = new[,] { { -1.21f, 0.67f }, { -1.12f, 0.86f }, { -1.0f, 0.985f }, { -0.8f, 1.04f }, { -0.3f, 1.06f }, { 0.0f, 1.02f }, { 0.12f, 0.98f }, { 0.58f, 0.675f } },
            win = new[,] { { -0.92f, -0.42f }, { -0.36f, 0.34f } }, wsA = 0.14f, wsB = 0.54f, rwA = -1.17f, rwB = -1.01f, doors = new[] { -0.39f, 0.40f },
        };
        static readonly Spec Jeep = new Spec
        {
            L = 2.95f, W = 1.36f, H = 1.30f, sill = 0.24f, wheel = 0.275f, axF = 0.94f, axR = -0.88f, cells = 3, inset = 0.92f, tumble = 0.16f,
            deck = new[,] { { -1.42f, 0.46f }, { -1.41f, 0.66f }, { -1.37f, 0.78f }, { 0.6f, 0.80f }, { 1.15f, 0.775f }, { 1.36f, 0.73f }, { 1.45f, 0.64f }, { 1.475f, 0.46f } },
            roof = new[,] { { -1.39f, 0.77f }, { -1.35f, 1.1f }, { -1.28f, 1.25f }, { -1.1f, 1.29f }, { -0.1f, 1.30f }, { 0.22f, 1.27f }, { 0.34f, 1.22f }, { 0.68f, 0.79f } },
            win = new[,] { { -1.18f, -0.66f }, { -0.58f, -0.10f }, { -0.03f, 0.46f } }, wsA = 0.36f, wsB = 0.65f, rwA = -1.385f, rwB = -1.30f, doors = new[] { -0.62f, -0.065f, 0.54f },
        };
        static readonly Spec Truck = new Spec
        {
            L = 2.95f, W = 1.32f, H = 1.18f, sill = 0.22f, wheel = 0.265f, axF = 0.94f, axR = -0.86f, cells = 3, inset = 0.90f, tumble = 0.2f,
            deck = new[,] { { -1.475f, 0.46f }, { -1.46f, 0.62f }, { -1.43f, 0.72f }, { 0.6f, 0.755f }, { 1.1f, 0.725f }, { 1.34f, 0.68f }, { 1.43f, 0.60f }, { 1.475f, 0.46f } },
            roof = new[,] { { -0.42f, 0.74f }, { -0.37f, 1.0f }, { -0.30f, 1.13f }, { -0.1f, 1.17f }, { 0.15f, 1.16f }, { 0.28f, 1.11f }, { 0.68f, 0.745f } },
            win = new[,] { { -0.24f, 0.44f } }, wsA = 0.30f, wsB = 0.65f, rwA = -0.41f, rwB = -0.32f, doors = new[] { -0.28f, 0.52f },
        };
        static readonly Spec Van = new Spec
        {
            L = 3.5f, W = 1.40f, H = 1.50f, sill = 0.19f, wheel = 0.25f, axF = 1.12f, axR = -1.06f, cells = 4, inset = 0.985f, tumble = 0.07f, corner = 0.16f,
            deck = new[,] { { -1.75f, 0.44f }, { -1.74f, 0.66f }, { -1.72f, 0.80f }, { 1.05f, 0.82f }, { 1.4f, 0.76f }, { 1.64f, 0.67f }, { 1.72f, 0.58f }, { 1.75f, 0.44f } },
            roof = new[,] { { -1.73f, 0.79f }, { -1.71f, 1.2f }, { -1.66f, 1.42f }, { -1.55f, 1.49f }, { 0.35f, 1.50f }, { 0.62f, 1.46f }, { 0.76f, 1.39f }, { 1.3f, 0.79f } },
            win = new[,] { { 0.42f, 1.02f } }, wsA = 0.80f, wsB = 1.26f, rwA = -1.725f, rwB = -1.69f, doors = new[] { -0.62f, 0.34f, 1.06f },
        };
        static readonly Spec Coach = new Spec
        {
            L = 5.6f, W = 1.56f, H = 1.96f, sill = 0.22f, wheel = 0.29f, axF = 1.85f, axR = -1.65f, cells = 6, inset = 0.99f, tumble = 0.05f, corner = 0.14f,
            deck = new[,] { { -2.8f, 0.44f }, { -2.79f, 0.8f }, { -2.77f, 0.96f }, { 2.72f, 0.96f }, { 2.77f, 0.9f }, { 2.8f, 0.44f } },
            roof = new[,] { { -2.77f, 0.95f }, { -2.75f, 1.5f }, { -2.7f, 1.84f }, { -2.55f, 1.94f }, { 2.35f, 1.94f }, { 2.52f, 1.89f }, { 2.6f, 1.78f }, { 2.74f, 0.95f } },
            win = new[,] { { -2.52f, -1.98f }, { -1.90f, -1.36f }, { -1.28f, -0.74f }, { -0.66f, -0.12f }, { -0.04f, 0.50f }, { 0.58f, 1.12f }, { 1.20f, 1.74f }, { 1.84f, 2.48f } },
            wsA = 2.61f, wsB = 2.725f, rwA = -2.765f, rwB = -2.715f, doors = new float[0],
        };

        static Spec Of(int kind)
        {
            switch (kind)
            {
                case Pickup: return Truck;
                case Green: case Grey: return Hatch;
                case Suv: return Jeep;
                case Ambulance: case BurntVan: return Van;
                case Bus: return Coach;
                default: return Sedan;
            }
        }
        public static bool Burnt(int kind) => kind == BurntSedan || kind == BurntVan;
        public static int Cells(int kind) => Of(kind).cells;
        public static Vector3 Size(int kind) { var s = Of(kind); return new Vector3(s.L, s.W, s.H); }
        public static float HoodH(int kind) => Interp(Of(kind).deck, HoodX(kind));
        public static float HoodX(int kind) { var s = Of(kind); return Mathf.Lerp(s.wsB, s.L * 0.5f, 0.45f); }
        public static float BarX => -0.12f; // lampu bar polisi

        // ------------------------------------------------------------ alat bantu
        static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte);
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static readonly Color Rubber = G(40, 40, 43), Rim = G(112, 116, 122, 0.35f), Hub = G(38, 40, 43, 0.6f), RustD = G(96, 62, 42), Dark = G(34, 35, 38, 0.8f), Black = G(10, 10, 11), Chrome = G(150, 154, 160, 0f), Steel = G(92, 96, 102, 0.2f), Glass = G(16, 22, 30),
            Plate = G(214, 214, 206), LampW = G(250, 240, 206), LampR = G(196, 22, 16), Amber = G(238, 132, 22), White = G(222, 222, 218);

        static float Interp(float[,] p, float x)
        {
            int n = p.GetLength(0);
            if (x <= p[0, 0]) return p[0, 1];
            for (int i = 1; i < n; i++) if (x <= p[i, 0]) return Mathf.Lerp(p[i - 1, 1], p[i, 1], Mathf.InverseLerp(p[i - 1, 0], p[i, 0], x));
            return p[n - 1, 1];
        }

        // beri bahan (lihat DZCar: 1 cat, 2 kaca, 3 lampu) pada semua titik sejak indeks 'from'
        internal static void Tag(MB b, int from, float mat) { for (int i = from; i < b.uv.Count; i++) b.uv[i] = new Vector2(mat, 0f); }
        internal static void Box(MB b, Vector3 c, Vector3 s, Color col, float mat = 0f, float taper = 1f) { int f = b.v.Count; b.Box(c, s, col, false, taper); Tag(b, f, mat); }
        internal static void Cyl(MB b, Vector3 a, Vector3 e, float ra, float rb, Color col, int seg = 8, Color? cap = null, float mat = 0f) { int f = b.v.Count; b.Cyl(a, e, ra, rb, col, seg, cap); Tag(b, f, mat); }
        internal static void Ball(MB b, Vector3 c, Vector3 r, Color col, float mat = 0f, int seg = 10) { int f = b.v.Count; b.Ball(c, r, col, seg); Tag(b, f, mat); }

        static float HalfW(Spec s, float x)
        {
            float d = s.L * 0.5f - Mathf.Abs(x), k = Mathf.Clamp01(1f - d / s.corner);
            return s.W * 0.5f - s.corner * 0.62f * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)));
        }

        // penampang bodi bawah di posisi x: dari ambang kiri, naik ke bahu, melintasi kap, turun ke ambang kanan
        const int BN = 15;
        static Vector3[] BodyRing(Spec s, float x)
        {
            float w = HalfW(s, x), top = Interp(s.deck, x), low = s.sill, ra = s.wheel + 0.05f, end = Mathf.Clamp01(1f - (s.L * 0.5f - Mathf.Abs(x)) / 0.12f);
            low += 0.07f * end;
            foreach (float ax in new[] { s.axF, s.axR })
            {
                float d = Mathf.Abs(x - ax);
                if (d <= ra) low = Mathf.Max(low, s.wheel + Mathf.Sqrt(Mathf.Max(0f, ra * ra - d * d)));
            }
            low = Mathf.Min(low, top - 0.05f);
            float T(float k) => Mathf.Lerp(low, top, k);
            var r = new Vector3[BN];
            var h = new[] { P(x, w * 0.95f, low), P(x, w * 0.99f, T(0.12f)), P(x, w, T(0.52f)), P(x, w * 0.985f, T(0.80f)), P(x, w * 0.955f, T(0.93f)), P(x, w * 0.88f, top - 0.004f), P(x, w * 0.5f, top + s.crown * 0.7f), P(x, 0f, top + s.crown) };
            for (int i = 0; i < 8; i++) { r[i] = h[i]; r[BN - 1 - i] = new Vector3(h[i].x, -h[i].y, h[i].z); }
            return r;
        }

        // penampang kabin: pita 0-1 kaca samping, 2 rangka atas, 3-5 atap / kaca depan / kaca belakang
        const int CN = 11;
        static Vector3[] CabRing(Spec s, float x)
        {
            float bs = Interp(s.deck, x) - 0.02f, top = Mathf.Max(bs + 0.012f, Interp(s.roof, x)), k = top - bs;
            float wb = Mathf.Min(HalfW(s, x), s.W * 0.5f) * s.inset, wt = wb - k * s.tumble, e = Mathf.Min(1f, k / 0.3f);
            var h = new[] { P(x, wb, bs), P(x, Mathf.Lerp(wb, wt, 0.5f) + 0.006f * e, bs + k * 0.46f), P(x, wt, bs + k * 0.84f), P(x, wt - 0.045f * e, bs + k * 0.965f), P(x, wt * 0.6f, top + s.crown * 0.6f * e), P(x, 0f, top + s.crown * e) };
            var r = new Vector3[CN];
            for (int i = 0; i < 6; i++) { r[i] = h[i]; r[CN - 1 - i] = new Vector3(h[i].x, -h[i].y, h[i].z); }
            return r;
        }

        delegate Color Painter(float x, float h, int band, out float mat);

        // permukaan dari deretan ring, normal halus; bahan & warna ditentukan per petak
        static void Skin(MB b, List<Vector3[]> r, Painter paint)
        {
            int K = r.Count, N = r[0].Length;
            var n = new Vector3[K, N];
            for (int k = 0; k < K; k++)
                for (int i = 0; i < N; i++)
                {
                    var du = r[k][Mathf.Min(i + 1, N - 1)] - r[k][Mathf.Max(i - 1, 0)];
                    var dv = r[Mathf.Min(k + 1, K - 1)][i] - r[Mathf.Max(k - 1, 0)][i];
                    var c = Vector3.Cross(dv, du); n[k, i] = c.sqrMagnitude > 1e-14f ? c.normalized : Vector3.back; // + = keluar
                }
            for (int k = 0; k + 1 < K; k++)
                for (int i = 0; i + 1 < N; i++)
                {
                    var m = (r[k][i] + r[k + 1][i + 1] + r[k][i + 1] + r[k + 1][i]) * 0.25f;
                    var col = paint(m.x, -m.z, Mathf.Min(i, N - 2 - i), out float mat);
                    int f = b.v.Count;
                    b.Add(r[k][i], n[k, i], col); b.Add(r[k + 1][i], n[k + 1, i], col); b.Add(r[k + 1][i + 1], n[k + 1, i + 1], col); b.Add(r[k][i + 1], n[k, i + 1], col);
                    b.Tri(f, f + 1, f + 2); b.Tri(f, f + 2, f + 3); Tag(b, f, mat);
                }
            foreach (int k in new[] { 0, K - 1 })
            {
                var nor = k == 0 ? Vector3.left : Vector3.right;
                var mid = (r[k][0] + r[k][N - 1] + r[k][N / 2] * 2f) * 0.25f;
                var col = paint(mid.x, -mid.z, 2, out float mat);
                int f = b.v.Count; b.Add(mid, nor, col);
                for (int i = 0; i < N; i++) { b.Add(r[k][i], nor, col); if (i > 0) b.Tri(f, f + i, f + i + 1); }
                Tag(b, f, mat);
            }
        }

        // garis/pita yang menempel di permukaan ring, dari x0 ke x1, pita i0..i1 (kedua sisi bila both)
        static void Decal(MB b, System.Func<float, Vector3[]> ring, float x0, float x1, int i0, int i1, Color col, float mat = 0f, float off = 0.006f, bool both = true)
        {
            var a = ring(x0); var c = ring(x1); int N = a.Length;
            for (int sd = 0; sd < (both ? 2 : 1); sd++)
                for (int i = i0; i < i1; i++)
                {
                    int p = sd == 0 ? i : N - 1 - i, q = sd == 0 ? i + 1 : N - 2 - i;
                    var nor = Vector3.Cross(c[p] - a[p], a[q] - a[p]).normalized; if (sd == 1) nor = -nor;
                    var o = nor * off; int f = b.v.Count;
                    b.Add(a[p] + o, nor, col); b.Add(c[p] + o, nor, col); b.Add(c[q] + o, nor, col); b.Add(a[q] + o, nor, col);
                    b.Tri(f, f + 1, f + 2); b.Tri(f, f + 2, f + 3); Tag(b, f, mat);
                }
        }

        // ---- garis yang mengikuti lekuk permukaan: dari (x0, u0) ke (x1, u1); u = posisi pecahan di sepanjang ring
        static Vector3 At(Vector3[] r, float u) { int i = Mathf.Clamp((int)u, 0, r.Length - 2); return Vector3.Lerp(r[i], r[i + 1], u - i); }
        static void Trim(MB b, System.Func<float, Vector3[]> ring, float x0, float u0, float x1, float u1, float width, Color col, float mat = 0f, float off = 0.006f, bool both = true)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(x1 - x0) / 0.12f + Mathf.Abs(u1 - u0) * 3f), 1, 40);
            for (int sd = 0; sd < (both ? 2 : 1); sd++)
            {
                var pt = new Vector3[n + 1]; var nr = new Vector3[n + 1];
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(x0, x1, i / (float)n), u = Mathf.Lerp(u0, u1, i / (float)n);
                    var r = ring(x); var ra = ring(x - 0.02f); var rb = ring(x + 0.02f); float q = sd == 0 ? u : r.Length - 1 - u;
                    pt[i] = At(r, q); nr[i] = Vector3.Cross(At(rb, q) - At(ra, q), At(r, q + 0.12f) - At(r, q - 0.12f)).normalized;
                    if (nr[i].sqrMagnitude < 0.5f) nr[i] = Vector3.back;
                }
                int f = b.v.Count;
                for (int i = 0; i <= n; i++)
                {
                    var t = pt[Mathf.Min(i + 1, n)] - pt[Mathf.Max(i - 1, 0)]; var w = Vector3.Cross(nr[i], t).normalized * (width * 0.5f); var o = pt[i] + nr[i] * off;
                    b.Add(o - w, nr[i], col); b.Add(o + w, nr[i], col);
                    if (i > 0) { int k = f + i * 2; b.Tri(k - 2, k - 1, k + 1); b.Tri(k - 2, k + 1, k); }
                }
                Tag(b, f, mat);
            }
        }
        // data kabin untuk shader kaca: jenis (0 = dua baris, 1 = satu baris, 2 = bus), tinggi garis jendela, x tepi atap depan
        static float GlassData(Spec s) => (s == Coach ? 2 : s == Truck || s == Van ? 1 : 0) * 10000f + Mathf.Round(Interp(s.deck, s.wsA) * 100f) * 10f + s.wsA + 5f;

        static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            { 'P', "111/101/111/100/100" }, { 'O', "111/101/101/101/111" }, { 'L', "100/100/100/100/111" }, { 'I', "111/010/010/010/111" }, { 'S', "111/100/111/001/111" },
            { 'A', "010/101/111/101/101" }, { 'M', "10001/11011/10101/10001/10001" }, { 'B', "110/101/110/101/110" }, { 'U', "101/101/101/101/111" }, { 'N', "1001/1101/1011/1001/1001" },
            { 'T', "111/010/010/010/010" }, { 'X', "101/101/010/101/101" }, { 'K', "101/101/110/101/101" }, { 'E', "111/100/110/100/111" }, { 'H', "101/101/111/101/101" }, { ' ', "00/00/00/00/00" }, { 'W', "10001/10001/10101/11011/10001" },
            { 'R', "110/101/110/101/101" }, { 'V', "101/101/101/101/010" }, { 'C', "111/100/100/100/111" }, { 'D', "110/101/101/101/110" }, { 'G', "111/100/101/101/111" }, { 'F', "111/100/110/100/100" }, { 'Y', "101/101/010/010/010" },
            { 'J', "001/001/001/101/111" }, { '0', "111/101/101/101/111" }, { '3', "111/001/111/001/111" }, { '4', "101/101/111/001/001" }, { '5', "111/100/111/001/111" }, { '6', "111/100/111/101/111" },
            { '-', "000/000/111/000/000" }, { '1', "010/110/010/010/111" }, { '2', "111/001/111/100/111" }, { '7', "111/001/010/010/010" }, { '8', "111/101/111/101/111" }, { '9', "111/101/111/001/111" },
            { 'Q', "111/101/101/111/001" }, { 'Z', "111/001/010/100/111" }, { '+', "000/010/111/010/000" },
        };

        // tulisan kotak-kotak di bidang datar: c = tengah, r = arah kanan pembaca, u = arah atas
        // huruf yang tidak ada di font kecil ini digambar sebagai spasi (dulu KeyNotFoundException -> level gagal dibangun)
        static string Glyph(char ch) => Font.TryGetValue(ch, out var g) ? g : Font[' '];
        internal static void Text(MB b, string s, Vector3 c, Vector3 r, Vector3 u, float px, Color col, float mat = 0f)
        {
            int w = -1; foreach (char ch in s) w += Glyph(ch).IndexOf('/') + 1;
            var o = c - r * (w * px * 0.5f) + u * (2.5f * px); var nor = Vector3.Cross(r, u); int f = b.v.Count, x = 0;
            foreach (char ch in s)
            {
                var rows = Glyph(ch).Split('/');
                for (int y = 0; y < 5; y++)
                    for (int i = 0; i < rows[y].Length; i++)
                    {
                        if (rows[y][i] != '1') continue;
                        var p = o + r * ((x + i) * px) - u * (y * px);
                        b.Quad(p, p + r * px, p + r * px - u * px, p - u * px, col, false, nor);
                    }
                x += rows[0].Length + 1;
            }
            Tag(b, f, mat);
        }
        static void SideText(MB b, Spec s, string t, float x, float h, float px, Color col)
        {
            foreach (int sd in new[] { -1, 1 }) Text(b, t, P(x, sd * (s.W * 0.5f + 0.014f), h), Vector3.right * -sd, Vector3.back, px, col);
        }

        static List<float> Stations(float a, float b, float step, params float[] extra)
        {
            var l = new List<float>();
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a) / step));
            for (int i = 0; i <= n; i++) l.Add(Mathf.Lerp(a, b, i / (float)n));
            foreach (float e in extra) if (e > a && e < b) l.Add(e);
            l.Sort();
            for (int i = l.Count - 2; i > 0; i--) if (l[i + 1] - l[i] < 0.002f) l.RemoveAt(i);
            return l;
        }

        // ------------------------------------------------------------ rakit
        static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();
        static Material mat, shadowMat;
        static Texture2D noise;
        public static Texture2D Noise => noise ? noise : noise = NoiseTex(); // juga dipakai api & asap
        internal static void ResetStatics() { cache.Clear(); mat = shadowMat = holeMat = null; noise = null; }

        static Color Paint(int kind)
        {
            switch (kind)
            {
                case Red: return G(170, 26, 22);
                case Pickup: return G(34, 76, 152);
                case Green: return G(52, 112, 66);
                case Taxi: return G(236, 178, 22);
                case Police: return G(22, 24, 32);
                case Ambulance: return G(220, 220, 214);
                case Grey: return G(146, 150, 156);
                case Suv: return G(26, 116, 122);
                case Bus: return G(230, 150, 20);
                default: return G(120, 70, 40);
            }
        }

        // hoodUp: kap mesin terbuka (mogok)
        public static Mesh Get(int kind, bool hoodUp = false)
        {
            int key = kind * 2 + (hoodUp ? 1 : 0);
            if (cache.TryGetValue(key, out var me) && me) return me;
            var s = Of(kind); var b = new MB(); bool burnt = Burnt(kind), bus = kind == Bus, van = s == Van;
            var body = Paint(kind);
            float hl = s.L * 0.5f, hw = s.W * 0.5f;
            System.Func<float, Vector3[]> br = x => BodyRing(s, x), cr = x => CabRing(s, x);

            // ---- bodi bawah dengan lengkung roda
            var ex = new List<float>();
            float ra = s.wheel + 0.05f;
            foreach (float ax in new[] { s.axF, s.axR })
                for (int i = 0; i <= 12; i++) ex.Add(ax - Mathf.Cos(i * Mathf.PI / 12f) * ra * 1.0001f);
            for (int i = 0; i < s.deck.GetLength(0); i++) ex.Add(s.deck[i, 0]);
            foreach (int e in new[] { -1, 1 }) foreach (float d in new[] { 0.004f, 0.012f, 0.03f, 0.06f, 0.1f, 0.15f, 0.21f }) ex.Add(e * (hl - d));
            if (kind == Police) { ex.Add(s.doors[0]); ex.Add(s.doors[2]); }
            var rings = new List<Vector3[]>();
            foreach (float x in Stations(-hl, hl, 0.16f, ex.ToArray())) rings.Add(BodyRing(s, x));
            Skin(b, rings, (float x, float h, int band, out float m) =>
            {
                m = 1f;
                if (band == 0) { m = 0f; return Dark; }
                if (kind == Police && band <= 4 && x > s.doors[0] && x < s.doors[2]) return White;
                return body;
            });
            Box(b, P((s.axF + s.axR) * 0.5f, 0f, (s.sill + 0.5f) * 0.5f), new Vector3(s.axF - s.axR + s.wheel * 2.4f, s.W - 0.36f, 0.5f - s.sill + 0.1f), Black); // kolong & rongga roda

            // ---- kabin
            float r0 = s.roof[0, 0], r1 = s.roof[s.roof.GetLength(0) - 1, 0];
            ex.Clear();
            for (int i = 0; i < s.roof.GetLength(0); i++) ex.Add(s.roof[i, 0]);
            for (int i = 0; i < s.win.GetLength(0); i++) { ex.Add(s.win[i, 0]); ex.Add(s.win[i, 1]); }
            ex.Add(s.wsA); ex.Add(s.wsB); ex.Add(s.rwA); ex.Add(s.rwB);
            rings.Clear();
            foreach (float x in Stations(r0, r1, 0.14f, ex.ToArray())) rings.Add(CabRing(s, x));
                        Skin(b, rings, (float x, float h, int band, out float m) =>
            {
                m = 1f; bool gl = false;
                if (band <= 1) { for (int i = 0; i < s.win.GetLength(0); i++) if (x > s.win[i, 0] && x < s.win[i, 1]) gl = true; if (band == 0 && (van || bus) && !gl) gl = false; }
                else if (band >= 3) gl = (x > s.wsA && x < s.wsB) || (x > s.rwA && x < s.rwB && !(van && !burnt && band == 3));
                if (!gl) return kind == Police && x > s.rwB && x < s.wsA ? White : body;
                if (burnt) { m = 0f; return Black; }
                m = band >= 3 && x > s.wsA ? 2.3f : 2f; var g = Glass; g.a = GlassData(s); return g;
            });
            for (int i = 0; i < b.uv.Count; i++) if (b.uv[i].x > 2.2f && b.uv[i].x < 2.5f) b.uv[i] = new Vector2(2.3f, Mathf.InverseLerp(s.wsA, s.wsB, b.v[i].x)); // koordinat retakan kaca depan
            // lis karet di kaki kabin & pilar kaca
            if (!bus) foreach (float x in s.doors) if (x > r0 && x < r1) Decal(b, cr, x - 0.007f, x + 0.007f, 0, 2, Black);

            // ---- bingkai jendela: karet hitam di sekeliling kaca, lis krom di garis jendela, talang atap
            var lite = Color.Lerp(body, G(255, 255, 255), 0.34f); var deep = Color.Lerp(body, Black, 0.55f); lite.a = deep.a = 1f;
            var lis = burnt ? RustD : bus || van || s == Jeep || s == Truck ? Dark : Chrome;
            int wn = s.win.GetLength(0);
            for (int i = 0; i < wn; i++)
            {
                float a0 = s.win[i, 0], a1 = s.win[i, 1];
                Trim(b, cr, a0, 2f, a1, 2f, 0.022f, Black); Trim(b, cr, a0, 0.1f, a0, 2f, 0.022f, Black); Trim(b, cr, a1, 0.1f, a1, 2f, 0.022f, Black);
            }
            Trim(b, cr, s.win[0, 0] - 0.02f, 0.14f, s.win[wn - 1, 1] + 0.03f, 0.14f, 0.026f, lis, 0f, 0.009f);
            Trim(b, cr, s.rwB + 0.02f, 2.95f, s.wsA - 0.01f, 2.95f, 0.014f, deep, 1f);
            foreach (float x in new[] { s.wsA, s.wsB - 0.012f }) Trim(b, cr, x, 3f, x, 5f, 0.026f, Black);
            if (!van) foreach (float x in new[] { s.rwA + 0.012f, s.rwB }) Trim(b, cr, x, 3f, x, 5f, 0.026f, Black);

            // ---- lekuk bodi: garis bahu (gelap di bawah, terang di atas), lis pelindung pintu, ambang samping
            float w0 = s.axR + s.wheel + 0.07f, w1 = s.axF - s.wheel - 0.07f;
            if (!bus)
            {
                Trim(b, br, -hl + 0.14f, 3.05f, hl - 0.16f, 3.05f, 0.02f, deep, 1f, 0.004f); Trim(b, br, -hl + 0.14f, 3.3f, hl - 0.16f, 3.3f, 0.014f, lite, 1f, 0.005f);
                if (kind != Taxi && kind != Ambulance && kind != Police) Trim(b, br, w0, 1.75f, w1, 1.75f, 0.034f, Dark, 0f, 0.012f);
                Trim(b, br, w0, 0.75f, w1, 0.75f, 0.05f, Dark, 0f, 0.008f);
            }
            else for (int i = 0; i < 3; i++) Trim(b, br, -hl + 0.2f, 1.25f + i * 0.35f, hl - 0.25f, 1.25f + i * 0.35f, 0.012f, deep, 1f, 0.006f);
            if (van || bus) // rusuk atap
                for (float x = s.rwB + 0.35f; x < s.wsA - 0.3f; x += 0.42f) Trim(b, cr, x, 3.2f, x, 5f, 0.02f, deep, 1f, 0.006f);
            else if (kind == Red || kind == Grey) // atap kaca hitam mengilap
                for (float x = s.wsA - 0.5f; x < s.wsA - 0.12f; x += 0.095f) Decal(b, cr, x, x + 0.096f, 4, 5, Black, 1f, 0.007f);

            // ---- garis pintu, kap mesin, bagasi
            foreach (float x in s.doors) Decal(b, br, x - 0.007f, x + 0.007f, 1, 5, Black);
            if (!bus)
            {
                float hx0 = s.wsB + 0.055f, hx1 = hl - 0.13f;
                Trim(b, br, s.wsB + 0.025f, 4.9f, s.wsB + 0.025f, 7f, 0.05f, Dark, 0f, 0.01f);                  // kisi udara di kaki kaca
                Trim(b, br, hx0, 5.06f, hx1, 5.06f, 0.013f, Black);                                             // celah kap dengan spatbor
                Trim(b, br, hx1, 5.06f, hx1 + 0.015f, 7f, 0.013f, Black);                                       // ujung depan kap
                Trim(b, br, hx0 + 0.06f, 6.0f, hx1 - 0.03f, 5.75f, 0.022f, deep, 1f, 0.004f); Trim(b, br, hx0 + 0.06f, 6.16f, hx1 - 0.03f, 5.91f, 0.018f, lite, 1f, 0.005f); // lekuk kap
                if (s == Sedan) Trim(b, br, -hl + 0.1f, 5.1f, s.roof[0, 0] - 0.05f, 5.1f, 0.013f, Black);       // celah tutup bagasi
                Cyl(b, P(-hl * 0.80f, hw * 0.97f, Interp(s.deck, -hl * 0.8f) - 0.15f), P(-hl * 0.80f, hw * 1.0f + 0.004f, Interp(s.deck, -hl * 0.8f) - 0.15f), 0.052f, 0.05f, deep, 12, body, 1f); // tutup bensin
                foreach (int sd in new[] { -1, 1 }) Box(b, P(s.axF + s.wheel + 0.11f, sd * (HalfW(s, s.axF + s.wheel + 0.11f) + 0.004f), s.sill + 0.24f), new Vector3(0.08f, 0.014f, 0.03f), Amber, burnt ? 0f : 3f); // lampu samping
            }
            if (!bus)
            {
                Decal(b, br, s.wsB + 0.045f, s.wsB + 0.062f, 3, 7, Black);                                    // pangkal kap mesin
                if (s == Sedan) Decal(b, br, s.roof[0, 0] - 0.055f, s.roof[0, 0] - 0.04f, 4, 7, Black);          // tutup bagasi
                for (int i = 0; i < s.doors.Length - 1; i++)                                                     // gagang pintu
                    foreach (int sd in new[] { -1, 1 })
                    {
                        float dh = Interp(s.deck, s.doors[i]) - 0.145f;
                        Box(b, P(s.doors[i] + 0.115f, sd * (hw * 0.992f), dh), new Vector3(0.15f, 0.012f, 0.05f), deep); Box(b, P(s.doors[i] + 0.115f, sd * (hw * 0.992f + 0.012f), dh + 0.004f), new Vector3(0.12f, 0.022f, 0.022f), kind == Police || kind == Suv || kind == Pickup ? Black : Chrome);
                    }
            }

            // ---- roda
            foreach (float ax in new[] { s.axF, s.axR })
                foreach (int sd in new[] { -1, 1 })
                {
                    float R = s.wheel, y = sd * (hw - 0.015f);
                    if (!burnt) Cyl(b, P(ax, sd * (hw - 0.21f), R), P(ax, y, R), R, R * 0.96f, Rubber, 20);
                    float rr = burnt ? R * 0.74f : R * 0.64f, hc = burnt ? R * 0.80f : R;
                    Cyl(b, P(ax, sd * (hw - 0.16f), hc), P(ax, y + sd * 0.004f, hc), rr, rr, burnt ? RustD : Steel, 18, Hub);
                    Cyl(b, P(ax, y, hc), P(ax, y + sd * 0.016f, hc), rr * 1.04f, rr * 0.95f, burnt ? RustD : Rim, 18, Hub); // bibir pelek
                    var hold = b.m;
                    if (!burnt) Cyl(b, P(ax, y - sd * 0.02f, hc), P(ax, y - sd * 0.01f, hc), rr * 0.72f, rr * 0.72f, G(132, 130, 126, 0.1f), 16); // piringan rem
                    for (int i = 0; i < (bus || van ? 8 : 10); i++)
                    {
                        float an = bus || van ? i * 45f : (i / 2) * 72f + (i % 2 == 0 ? -11f : 11f);
                        b.m = Matrix4x4.Translate(P(ax, y + sd * 0.012f, hc)) * Matrix4x4.Rotate(Quaternion.Euler(0f, an + ax * 50f, 0f));
                        Box(b, new Vector3(rr * 0.52f, sd * 0.006f, 0f), new Vector3(rr * 0.88f, 0.022f, rr * (bus || van ? 0.26f : 0.15f)), burnt ? RustD : Rim);
                    }
                    b.m = hold;
                    if (!burnt) for (int i = 0; i < 5; i++) { float an = i * Mathf.PI * 0.4f; Cyl(b, P(ax + Mathf.Cos(an) * rr * 0.19f, y + sd * 0.026f, hc + Mathf.Sin(an) * rr * 0.19f), P(ax + Mathf.Cos(an) * rr * 0.19f, y + sd * 0.038f, hc + Mathf.Sin(an) * rr * 0.19f), 0.009f, 0.008f, Hub, 5); }
                    Cyl(b, P(ax, y, hc), P(ax, y + sd * 0.03f, hc), rr * 0.28f, rr * 0.2f, burnt ? RustD : Steel, 8);
                    // bibir lengkung roda
                    float w = s == Jeep || s == Truck ? 0.07f : 0.028f, yo = hw + (w > 0.05f ? 0.03f : 0.008f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a0 = i * Mathf.PI / 12f, a1 = (i + 1) * Mathf.PI / 12f;
                        Vector3 Q(float a, float rad, float yy) => P(ax + Mathf.Cos(a) * rad, sd * yy, s.wheel + Mathf.Sin(a) * rad);
                        var col = w > 0.05f ? Dark : Color.Lerp(body, Black, 0.45f); int f = b.v.Count;
                        b.Quad(Q(a0, ra - 0.01f, yo), Q(a1, ra - 0.01f, yo), Q(a1, ra + w, yo), Q(a0, ra + w, yo), col, false, Vector3.up * sd);
                        b.Quad(Q(a0, ra + w, yo), Q(a1, ra + w, yo), Q(a1, ra + w, hw - 0.04f), Q(a0, ra + w, hw - 0.04f), col, false, Vector3.back);
                        Tag(b, f, w > 0.05f ? 0f : 1f);
                    }
                }

            // ---- wajah depan: bumper, gril, lampu, pelat
            float nose = Interp(s.deck, hl - 0.06f), by = s.sill + 0.12f, lampH = bus ? 0.62f : nose - 0.07f;
            var bumper = s == Jeep || s == Truck || bus || van ? Dark : Color.Lerp(body, Black, 0.18f); float bm = bumper == Dark ? 0f : 1f;
            Box(b, P(hl - 0.015f, 0f, by), new Vector3(0.10f, s.W * 0.80f, 0.15f), bumper, bm, 0.94f);
            Box(b, P(-hl + 0.015f, 0f, by + 0.02f), new Vector3(0.09f, s.W * 0.82f, 0.15f), bumper, bm);
            Box(b, P(hl + 0.002f, 0f, by + 0.005f), new Vector3(0.08f, s.W * 0.42f, 0.055f), Black);
            Box(b, P(hl - 0.005f, 0f, lampH - 0.015f), new Vector3(0.045f, s.W * 0.40f, 0.12f), Black);
            for (int i = 0; i < 4; i++) Box(b, P(hl + 0.018f, 0f, lampH - 0.06f + i * 0.03f), new Vector3(0.012f, s.W * 0.39f, 0.009f), burnt ? RustD : Steel);
            foreach (int e in new[] { -1, 1 }) { Box(b, P(hl + 0.016f, 0f, lampH - 0.015f + e * 0.062f), new Vector3(0.026f, s.W * 0.42f, 0.014f), burnt ? RustD : Chrome); Box(b, P(hl + 0.016f, e * s.W * 0.208f, lampH - 0.015f), new Vector3(0.026f, 0.014f, 0.13f), burnt ? RustD : Chrome); }
            if (!burnt) Cyl(b, P(hl + 0.016f, 0f, lampH - 0.012f), P(hl + 0.034f, 0f, lampH - 0.012f), 0.034f, 0.03f, Chrome, 12); // emblem
            Box(b, P(hl + 0.04f, 0f, by + 0.005f), new Vector3(0.012f, 0.26f, 0.075f), Plate); Box(b, P(-hl - 0.036f, 0f, by + 0.02f), new Vector3(0.012f, 0.26f, 0.075f), Plate);
            foreach (int sd in new[] { -1, 1 })
            {
                float ly = sd * s.W * 0.335f;
                Ball(b, P(hl - 0.058f, ly, lampH), new Vector3(0.088f, 0.152f, 0.070f), burnt ? Black : Dark);      // rumah lampu
                if (!burnt) // dua proyektor di dalam rumah lampu + garis lampu siang
                {
                    foreach (int e in new[] { -1, 1 }) { Ball(b, P(hl - 0.012f, ly + e * 0.058f, lampH + 0.004f), new Vector3(0.048f, 0.047f, 0.044f), Chrome, 0f, 10); Ball(b, P(hl + 0.006f, ly + e * 0.058f, lampH + 0.004f), new Vector3(0.042f, 0.036f, 0.034f), LampW, 3f, 10); }
                    Box(b, P(hl - 0.008f, ly, lampH - 0.048f), new Vector3(0.06f, 0.19f, 0.012f), LampW, 3f);
                }
                Box(b, P(hl - 0.075f, sd * s.W * 0.43f, lampH - 0.005f), new Vector3(0.07f, 0.05f, 0.05f), Amber, burnt ? 0f : 3f);
                Cyl(b, P(hl + 0.0f, sd * s.W * 0.32f, by - 0.01f), P(hl + 0.045f, sd * s.W * 0.32f, by - 0.01f), 0.035f, 0.035f, Chrome, 10, LampW);
                float th = bus ? 0.72f : van ? 0.62f : Interp(s.deck, -hl + 0.04f) - 0.095f;                         // lampu belakang
                float tz = van ? 0.2f : 0.1f;
                Box(b, P(-hl + 0.018f, sd * s.W * 0.335f, th), new Vector3(0.07f, s.W * 0.225f, tz + 0.03f), burnt ? Black : Dark);                                         // bingkai
                for (int i = 0; i < 3; i++) Box(b, P(-hl + 0.012f, sd * s.W * (0.418f - i * 0.052f), th), new Vector3(0.07f, s.W * 0.043f, tz), burnt ? Black : i == 1 ? G(150, 12, 10) : LampR, burnt ? 0f : 3f);
                Box(b, P(-hl + 0.012f, sd * s.W * 0.256f, th + tz * 0.22f), new Vector3(0.066f, s.W * 0.045f, tz * 0.5f), burnt ? Black : White, burnt ? 0f : 3f); Box(b, P(-hl + 0.012f, sd * s.W * 0.256f, th - tz * 0.27f), new Vector3(0.066f, s.W * 0.045f, tz * 0.42f), burnt ? Black : Amber, burnt ? 0f : 3f);
                // spion
                float mx = s.wsB - (bus ? 0f : 0.14f), mh = (bus ? 1.45f : Interp(s.deck, mx) + 0.10f), my = hw * s.inset;
                if (!burnt || sd > 0)
                {
                    // rumah spion pipih menempel di pangkal pilar depan, cerminnya menghadap ke belakang
                    float zz = bus ? 0.26f : van ? 0.17f : 0.095f, yy = bus || van ? 0.11f : 0.15f; var mc = bus || van || burnt ? Dark : body; float mm = mc == Dark ? 0f : 1f;
                    if (!bus) mh -= 0.05f;
                    Box(b, P(mx, sd * (my + 0.01f), mh - zz * 0.3f), new Vector3(0.06f, 0.06f, 0.03f), Dark);
                    Box(b, P(mx + 0.016f, sd * (my + 0.02f + yy * 0.5f), mh), new Vector3(0.062f, yy, zz), mc, mm, 0.8f);
                    Box(b, P(mx - 0.018f, sd * (my + 0.02f + yy * 0.5f), mh), new Vector3(0.012f, yy * 0.96f, zz * 0.94f), Dark); Box(b, P(mx - 0.025f, sd * (my + 0.02f + yy * 0.5f), mh), new Vector3(0.006f, yy * 0.84f, zz * 0.8f), G(120, 136, 150, 0f));
                }
            }
            Cyl(b, P(-hl + 0.08f, -s.W * 0.28f, s.sill), P(-hl - 0.05f, -s.W * 0.28f, s.sill), 0.034f, 0.036f, Steel, 10, Black); // knalpot
            // wiper & antena
            if (!burnt)
            {
                foreach (float y in new[] { -0.22f, 0.12f })
                {
                    var p0 = P(s.wsB + 0.01f, y * s.W, Interp(s.roof, s.wsB) + 0.03f); float xe = Mathf.Lerp(s.wsB, s.wsA, 0.62f);
                    Cyl(b, p0, P(xe, (y + 0.13f) * s.W, Interp(s.roof, xe) + 0.035f), 0.009f, 0.007f, Black, 5);
                }
                if (!bus) Cyl(b, P(r0 + 0.1f, s.W * 0.26f, Interp(s.roof, r0 + 0.1f)), P(r0 - 0.12f, s.W * 0.28f, s.H + 0.28f), 0.009f, 0.005f, Black, 5);
            }

            // ---- ciri khas tiap kendaraan
            switch (kind)
            {
                case Taxi:
                    for (int i = 0; i < 26; i++) { float x = -1.22f + i * 0.094f; Decal(b, br, x, x + 0.094f, i % 2 == 0 ? 2 : 3, i % 2 == 0 ? 3 : 4, Black, 1f); }
                    Box(b, P(-0.2f, 0f, 1.075f), new Vector3(0.2f, 0.62f, 0.05f), Black); Box(b, P(-0.2f, 0f, 1.165f), new Vector3(0.15f, 0.56f, 0.15f), G(250, 232, 170), 3f);
                    Text(b, "TAXI", P(-0.117f, 0f, 1.165f), Vector3.up, Vector3.back, 0.022f, Black); Text(b, "TAXI", P(-0.283f, 0f, 1.165f), Vector3.down, Vector3.back, 0.022f, Black);
                    break;
                case Police:
                    SideText(b, s, "POLISI", -0.12f, 0.455f, 0.032f, G(20, 44, 120)); Text(b, "POLISI", P(-0.5f, 0f, 1.052f), Vector3.up, Vector3.left, 0.026f, G(20, 44, 120));
                    Box(b, P(BarX, 0f, 1.065f), new Vector3(0.22f, 0.80f, 0.035f), Black);
                    Box(b, P(BarX, 0.24f, 1.125f), new Vector3(0.17f, 0.32f, 0.09f), G(214, 18, 14), 3f); Box(b, P(BarX, -0.24f, 1.125f), new Vector3(0.17f, 0.32f, 0.09f), G(20, 52, 230), 3f);
                    Box(b, P(BarX, 0f, 1.12f), new Vector3(0.15f, 0.14f, 0.08f), Chrome);
                    foreach (int sd in new[] { -1, 1 }) { Box(b, P(hl + 0.07f, sd * 0.2f, 0.36f), new Vector3(0.04f, 0.05f, 0.34f), Dark); Cyl(b, P(s.wsB + 0.02f, sd * 0.56f, 0.74f), P(s.wsB + 0.12f, sd * 0.58f, 0.76f), 0.035f, 0.045f, Chrome, 8, LampW); }
                    foreach (float h in new[] { 0.28f, 0.42f, 0.5f }) Cyl(b, P(hl + 0.08f, -0.34f, h), P(hl + 0.08f, 0.34f, h), 0.02f, 0.02f, Dark, 6);
                    break;
                case Ambulance:
                    {
                        var red = G(196, 24, 20); var blue = G(24, 74, 170);
                        for (float x = -1.6f; x < 1.6f; x += 0.1f) Decal(b, br, x, x + 0.1f, 2, 3, red, 1f);
                        SideText(b, s, "AMBULANS", -0.55f, 1.12f, 0.036f, red);
                        for (int i = 0; i < 3; i++) // bintang enam di atap & samping
                        {
                            var q = Quaternion.Euler(0, 0, i * 60f);
                            Vector3 A(float u, float v) => P(-0.75f, 0f, s.H + s.crown + 0.012f) + q * new Vector3(u, v, 0f);
                            int f = b.v.Count; b.Quad(A(-0.3f, -0.075f), A(0.3f, -0.075f), A(0.3f, 0.075f), A(-0.3f, 0.075f), blue, false, Vector3.back); Tag(b, f, 1f);
                        }
                        Box(b, P(0.45f, 0f, s.H + 0.03f), new Vector3(0.24f, 0.92f, 0.04f), Dark);
                        foreach (int sd in new[] { -1, 1 }) Box(b, P(0.45f, sd * 0.28f, s.H + 0.095f), new Vector3(0.18f, 0.34f, 0.1f), red, 3f);
                        Decal(b, cr, -1.72f, -1.60f, 4, 5, White, 1f);
                        Box(b, P(-hl + 0.0f, 0f, 0.95f), new Vector3(0.05f, 0.016f, 0.9f), Black);
                        break;
                    }
                case Suv:
                    Cyl(b, P(-hl - 0.02f, 0.12f, 0.80f), P(-hl - 0.15f, 0.12f, 0.80f), 0.25f, 0.25f, Rubber, 18, Dark); Cyl(b, P(-hl - 0.14f, 0.12f, 0.80f), P(-hl - 0.17f, 0.12f, 0.80f), 0.14f, 0.1f, Steel, 12);
                    foreach (int sd in new[] { -1, 1 }) Cyl(b, P(-1.15f, sd * 0.5f, 1.39f), P(0.1f, sd * 0.5f, 1.39f), 0.02f, 0.02f, Dark, 6);
                    for (int i = 0; i < 5; i++) Cyl(b, P(-1.1f + i * 0.28f, -0.5f, 1.38f), P(-1.1f + i * 0.28f, 0.5f, 1.38f), 0.014f, 0.014f, Dark, 6);
                    Box(b, P(-0.82f, 0.12f, 1.49f), new Vector3(0.42f, 0.5f, 0.19f), G(96, 66, 40)); Box(b, P(-0.82f, 0.12f, 1.5f), new Vector3(0.05f, 0.52f, 0.2f), G(52, 36, 24));
                    Box(b, P(-0.36f, -0.16f, 1.46f), new Vector3(0.32f, 0.36f, 0.13f), G(70, 82, 52)); Cyl(b, P(-0.36f, 0.12f, 1.45f), P(-0.36f, 0.44f, 1.45f), 0.07f, 0.07f, G(120, 112, 84), 10);
                    Cyl(b, P(hl + 0.07f, -0.36f, 0.58f), P(hl + 0.07f, 0.36f, 0.58f), 0.026f, 0.026f, Dark, 8); foreach (int sd in new[] { -1, 1 }) Cyl(b, P(hl + 0.07f, sd * 0.3f, 0.58f), P(hl + 0.04f, sd * 0.3f, 0.3f), 0.024f, 0.024f, Dark, 8);
                    break;
                case Pickup:
                    {
                        float x0 = -hl + 0.05f, x1 = r0 - 0.04f, bh = 0.775f, iy = hw * 0.86f;
                        Box(b, P((x0 + x1) * 0.5f, 0f, bh), new Vector3(x1 - x0 - 0.05f, iy * 2f - 0.08f, 0.012f), G(26, 27, 30)); // lantai bak
                        for (int i = 0; i < 6; i++) Box(b, P((x0 + x1) * 0.5f, -0.42f + i * 0.168f, bh + 0.008f), new Vector3(x1 - x0 - 0.08f, 0.03f, 0.014f), Dark);
                        foreach (int sd in new[] { -1, 1 }) Box(b, P((x0 + x1) * 0.5f, sd * iy, bh + 0.05f), new Vector3(x1 - x0, 0.085f, 0.17f), body, 1f);
                        Box(b, P(x0, 0f, bh + 0.05f), new Vector3(0.07f, iy * 2f, 0.17f), body, 1f); Box(b, P(x1, 0f, bh + 0.05f), new Vector3(0.05f, iy * 2f, 0.17f), body, 1f);
                        Cyl(b, P(-1.12f, 0.22f, bh + 0.02f), P(-1.12f, 0.22f, bh + 0.17f), 0.24f, 0.24f, Rubber, 18); Cyl(b, P(-1.12f, 0.22f, bh + 0.1f), P(-1.12f, 0.22f, bh + 0.18f), 0.13f, 0.12f, Steel, 12, Dark);
                        Box(b, P(-0.72f, -0.24f, bh + 0.14f), new Vector3(0.36f, 0.36f, 0.26f), G(124, 88, 50)); foreach (float q in new[] { -0.86f, -0.58f }) Box(b, P(q, -0.24f, bh + 0.145f), new Vector3(0.04f, 0.38f, 0.28f), G(82, 56, 32));
                        Cyl(b, P(-0.68f, 0.3f, bh), P(-0.68f, 0.3f, bh + 0.3f), 0.12f, 0.12f, G(168, 34, 24), 14, Steel);
                        foreach (int sd in new[] { -1, 1 }) Cyl(b, P(x1 + 0.02f, sd * 0.46f, bh), P(x1 + 0.06f, sd * 0.42f, s.H + 0.08f), 0.026f, 0.026f, Dark, 8);
                        Cyl(b, P(x1 + 0.06f, -0.42f, s.H + 0.08f), P(x1 + 0.06f, 0.42f, s.H + 0.08f), 0.026f, 0.026f, Dark, 8);
                        foreach (float y in new[] { -0.27f, -0.09f, 0.09f, 0.27f }) Cyl(b, P(x1 + 0.05f, y, s.H + 0.14f), P(x1 + 0.13f, y, s.H + 0.14f), 0.055f, 0.065f, Dark, 12, LampW);
                        break;
                    }
                case Bus:
                    for (float x = -2.7f; x < 2.65f; x += 0.15f) { Decal(b, br, x, x + 0.152f, 3, 4, Black); }
                    SideText(b, s, "BUS KOTA", -0.1f, 0.57f, 0.05f, Black);
                    for (int i = 0; i < 4; i++) { float x = -2.0f + i * 1.2f; Box(b, P(x, 0f, s.H + 0.02f), new Vector3(0.56f, 0.62f, 0.06f), G(176, 178, 176)); Box(b, P(x, 0f, s.H + 0.05f), new Vector3(0.44f, 0.5f, 0.04f), G(110, 112, 114)); } // ventilasi atap
                    Box(b, P(2.585f, 0f, 1.83f), new Vector3(0.13f, 0.86f, 0.17f), Black); Text(b, "KOTA", P(2.655f, 0f, 1.83f), Vector3.up, Vector3.back, 0.026f, Amber, 3f);
                    Box(b, P(2.16f, -hw - 0.004f, 0.94f), new Vector3(0.58f, 0.03f, 1.34f), Dark); // pintu lipat
                    for (int i = 0; i < 2; i++) Box(b, P(2.02f + i * 0.28f, -hw - 0.016f, 1.0f), new Vector3(0.23f, 0.02f, 1.1f), Glass, 2f);
                    foreach (int sd in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Ball(b, P(e > 0 ? 2.5f : -2.66f, sd * 0.56f, 1.93f), new Vector3(0.05f, 0.07f, 0.05f), e > 0 ? Amber : LampR, 3f, 8);
                    break;
            }

            if (hoodUp && !bus)
            {
                float x0 = s.wsB + 0.07f, x1 = hl - 0.14f, h0 = Interp(s.deck, x0) + s.crown, len = x1 - x0;
                for (float x = x0; x < x1 - 0.01f; x += len / 5f) Decal(b, br, x - 0.004f, x + len / 5f + 0.004f, 5, 7, Black, 0f, 0.012f); // ruang mesin
                Box(b, P((x0 + x1) * 0.5f, 0.02f, h0 + 0.0f), new Vector3(len * 0.50f, 0.40f, 0.10f), Hub); Box(b, P((x0 + x1) * 0.5f, 0.02f, h0 + 0.06f), new Vector3(len * 0.38f, 0.13f, 0.05f), G(104, 34, 26)); for (int i = 0; i < 4; i++) Cyl(b, P(Mathf.Lerp(x0, x1, 0.34f + i * 0.11f), 0.08f, h0 + 0.05f), P(Mathf.Lerp(x0, x1, 0.34f + i * 0.11f), 0.26f, h0), 0.016f, 0.016f, Rim, 6);
                Cyl(b, P(x0 + 0.12f, -0.34f, h0 + 0.03f), P(x1 - 0.1f, -0.3f, h0), 0.03f, 0.03f, Rubber, 8); Box(b, P(x0 + 0.16f, 0.36f, h0 + 0.02f), new Vector3(0.2f, 0.14f, 0.1f), Black);
                b.m = Matrix4x4.Translate(P(x0, 0f, h0 + 0.02f)) * Matrix4x4.Rotate(Quaternion.Euler(0f, 52f, 0f));
                Box(b, new Vector3(len * 0.5f, 0f, 0f), new Vector3(len, s.W * 0.78f, 0.035f), body, 1f, 0.9f);
                Box(b, new Vector3(len * 0.5f, 0f, 0.022f), new Vector3(len * 0.84f, s.W * 0.64f, 0.012f), Dark, 0f, 0.9f);
                b.m = Matrix4x4.identity;
                Cyl(b, P(x0 + len * 0.6f, 0.4f, h0), P(x0 + len * 0.38f, 0.4f, h0 + len * 0.5f), 0.01f, 0.01f, Steel, 5);
            }
            if (burnt) for (int i = 0; i < b.uv.Count; i++) b.uv[i] = new Vector2(b.uv[i].x, 1f);
            Weld(b);
            return cache[key] = b.Build("Car" + kind);
        }

        // siluet sederhana untuk bayangan di tanah (bodi + kabin saja)
        static Mesh Shadow(int kind)
        {
            int key = -1 - kind;
            if (cache.TryGetValue(key, out var me) && me) return me;
            var s = Of(kind); var b = new MB(); float hl = s.L * 0.5f;
            Painter p = (float x, float h, int band, out float m) => { m = 0f; return Color.black; };
            var ex = new List<float> { s.corner - hl, s.corner * 0.4f - hl, s.corner * 0.1f - hl, hl - s.corner, hl - s.corner * 0.4f, hl - s.corner * 0.1f };
            var r = new List<Vector3[]>();
            foreach (float x in Stations(-hl, hl, 0.5f, ex.ToArray())) r.Add(BodyRing(s, x));
            Skin(b, r, p); r.Clear(); ex.Clear();
            for (int i = 0; i < s.roof.GetLength(0); i++) ex.Add(s.roof[i, 0]);
            foreach (float x in Stations(s.roof[0, 0], s.roof[s.roof.GetLength(0) - 1, 0], 2f, ex.ToArray())) r.Add(CabRing(s, x));
            Skin(b, r, p);
            for (int i = 0; i < b.n.Count; i++) b.n[i] = Vector3.back;
            Weld(b); me = b.Build("CarShadow" + kind);
            var bd = me.bounds; bd.Expand(1.6f); me.bounds = bd; // bayangan jatuh di luar bodi, jangan ikut ter-cull
            return cache[key] = me;
        }

        // gabungkan titik kembar (petak bertetangga) supaya mesh ringan
        internal static void Weld(MB b)
        {
            var map = new Dictionary<(Vector3Int, Vector3Int, Color, Vector2), int>(); var to = new int[b.v.Count]; int n = 0;
            for (int i = 0; i < b.v.Count; i++)
            {
                var k = (Vector3Int.RoundToInt(b.v[i] * 4000f), Vector3Int.RoundToInt(b.n[i] * 60f), b.c[i], b.uv[i]);
                if (!map.TryGetValue(k, out int j)) { j = n++; map[k] = j; b.v[j] = b.v[i]; b.n[j] = b.n[i]; b.c[j] = b.c[i]; b.uv[j] = b.uv[i]; }
                to[i] = j;
            }
            b.v.RemoveRange(n, b.v.Count - n); b.n.RemoveRange(n, b.n.Count - n); b.c.RemoveRange(n, b.c.Count - n); b.uv.RemoveRange(n, b.uv.Count - n);
            int w = 0;
            for (int i = 0; i < b.t.Count; i += 3)
            {
                int p = to[b.t[i]], q = to[b.t[i + 1]], r = to[b.t[i + 2]];
                if (p == q || q == r || p == r) continue;
                b.t[w] = p; b.t[w + 1] = q; b.t[w + 2] = r; w += 3;
            }
            b.t.RemoveRange(w, b.t.Count - w);
        }

        // noise bertumpuk yang bisa diulang: R = kasar (debu, karat besar), G = halus, B = lembut (pantulan)
        static Texture2D NoiseTex()
        {
            const int N = 256;
            var rnd = new System.Random(7); var g = new float[128 * 128]; for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
            float V(float u, float v, int f, int o)
            {
                float x = u * f, y = v * f; int x0 = (int)x, y0 = (int)y; float a = x - x0, c = y - y0; a = a * a * (3 - 2 * a); c = c * c * (3 - 2 * c);
                float S(int i, int j) => g[((i % f) + o * 17) % 128 + (((j % f) + o * 31) % 128) * 128];
                return Mathf.Lerp(Mathf.Lerp(S(x0, y0), S(x0 + 1, y0), a), Mathf.Lerp(S(x0, y0 + 1), S(x0 + 1, y0 + 1), a), c);
            }
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    px[x + y * N] = new Color(V(u, v, 8, 0) * 0.55f + V(u, v, 17, 1) * 0.3f + V(u, v, 34, 2) * 0.15f, V(u, v, 22, 3) * 0.55f + V(u, v, 46, 4) * 0.3f + V(u, v, 94, 5) * 0.15f, V(u, v, 8, 6));
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, name = "CarNoise" };
            t.SetPixels(px); t.Apply(true, true);
            return t;
        }

        internal static Transform Part(Transform parent, string n, Mesh mesh, Material m, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return go.transform;
        }

        internal static Material Mat { get { if (!mat) { mat = new Material(Resources.Load<Shader>("Shaders/DZCar")) { name = "Car" }; mat.SetTexture("_NoiseTex", Noise); } return mat; } }
        // bahan yang sama + lubang tembus pandang di depan pemain (fasad gedung 3D, CityFacade3D)
        static Material holeMat;
        internal static Material HoleMat { get { if (!holeMat) { holeMat = new Material(Mat) { name = "CarHole" }; holeMat.EnableKeyword("DZ_HOLE"); } return holeMat; } }
        internal static Material ShadowMat { get { if (!shadowMat) { shadowMat = new Material(Resources.Load<Shader>("Shaders/DZHeliShadow")) { name = "CarShadow" }; shadowMat.SetFloat("_Alpha", 0.62f); } return shadowMat; } }

        // Kendaraan lengkap: mesh, bayangan di tanah, penghalang cahaya, dan collider.
        public static GameObject Create(Transform parent, string name, int kind, Vector2 pos, float rot, bool hoodUp = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, 0, rot);
            go.layer = Layers.Wall;
            var size = Size(kind); var mesh = Get(kind, hoodUp);
            var body = Part(go.transform, "body", mesh, Mat, Order.Wall + 1);
            // ban kempes / per patah: bodi sedikit oleng, tiap mobil beda
            float a = Mathf.Sin(pos.x * 12.9f + pos.y * 78.2f), c = Mathf.Sin(pos.x * 39.3f + pos.y * 11.1f), k = kind == Bus ? 0.4f : 1.3f;
            body.localRotation = Quaternion.Euler(a * k, c * k * 0.6f, 0f);
            Part(go.transform, "shadow", Shadow(kind), ShadowMat, Order.Blood + 1);
            ShadowKit.Rect(go.transform, new Rect(pos.x - size.x * 0.5f + 0.06f, pos.y - size.y * 0.5f + 0.05f, size.x - 0.12f, size.y - 0.1f));
            var bc = go.AddComponent<BoxCollider2D>(); bc.size = new Vector2(size.x - 0.04f, size.y - 0.02f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var v = parent.GetComponent<CarView>(); if (!v) v = parent.gameObject.AddComponent<CarView>();
            v.Add(body);
            return go;
        }

        // Mobil polisi hancur terbakar (World/MassacreModel.cs): depan & atap hangus dengan batas tak beraturan, kaca pecah semua,
        // bodi penyok; buntut dan tulisan POLISI masih terbaca.
        public static GameObject CreateWreck(Transform parent, Vector2 pos, float rot, int seed)
        {
            var go = Create(parent, "PoliceWreck", Police, pos, rot, seed % 2 == 0);
            var body = go.transform.Find("body"); body.GetComponent<MeshFilter>().sharedMesh = PoliceWreck(seed % 3, seed % 2 == 0);
            body.localRotation = Quaternion.Euler(seed % 2 == 0 ? 3.5f : -3f, seed % 3 == 0 ? 2.2f : -1.2f, 0f); // ban habis terbakar: bodi ambles sebelah
            return go;
        }
        static Mesh PoliceWreck(int kind, bool hoodUp)
        {
            int key = 1000 + kind * 2 + (hoodUp ? 1 : 0); if (cache.TryGetValue(key, out var me) && me) return me;
            var src = Get(Police, hoodUp); var v = src.vertices; var n = src.normals; var c = src.colors; var uv = src.uv; float s = kind * 17.3f;
            for (int i = 0; i < v.Length; i++)
            {
                var p = v[i]; float h = -p.z, a = Mathf.PerlinNoise(p.x * 1.7f + s, p.y * 1.7f + h * 1.4f + s) - 0.5f, d = Mathf.PerlinNoise(p.x * 4.3f + s, h * 4f + p.y + s) - 0.5f;
                bool glass = uv[i].x > 1.5f && uv[i].x < 2.5f, lamp = uv[i].x > 2.5f;
                float soot = 0.62f * p.x + 0.9f * (h - 0.55f) + 1.5f * a + 0.5f * d + 0.12f;
                if (glass) { uv[i] = new Vector2(0f, 1f); c[i] = new Color(0.012f, 0.012f, 0.014f, 1f); }
                else if (lamp) { uv[i] = new Vector2(0f, soot > 0f ? 1f : 0f); var q = c[i] * 0.22f; q.a = 1f; c[i] = q; }
                else { uv[i].y = soot > 0f ? 1f : 0f; if (soot <= 0f) { float k = Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(1f + soot * 2.2f)); var q = c[i]; c[i] = new Color(q.r * k, q.g * k, q.b * k, q.a); } }
                float dent = Mathf.Clamp01(h * 2f - 0.4f); p += new Vector3(d * 0.06f, a * 0.16f, a * 0.16f) * dent; // penyok
                if (h > 0.8f) p.z += 0.10f * (h - 0.8f) / 0.2f * (0.6f + a);                                                  // atap melesak
                v[i] = p;
            }
            me = new Mesh { name = "PoliceWreck" + key, indexFormat = src.indexFormat }; me.SetVertices(v); me.SetNormals(n); me.SetColors(c); me.SetUVs(0, uv); me.SetTriangles(src.triangles, 0); me.bounds = src.bounds;
            return cache[key] = me;
        }
    }

    // Kamera 2D (tombol V) tegak lurus dan karakter digambar datar di z = 0: bodi mobil digeser ke belakang bidang itu
    // supaya karakter tidak terpotong. Di kamera 3D bodi berdiri di tanah.
    public class CarView : MonoBehaviour
    {
        readonly List<Transform> bodies = new List<Transform>();
        bool state = true;
        static float Z(bool on) => on ? 0f : 3f;
        public void Add(Transform t) { bodies.Add(t); t.localPosition = new Vector3(0, 0, Z(state)); }
        void LateUpdate()
        {
            if (View.On == state) return;
            state = View.On;
            foreach (var t in bodies) if (t) t.localPosition = new Vector3(0, 0, Z(state));
        }
    }
}
