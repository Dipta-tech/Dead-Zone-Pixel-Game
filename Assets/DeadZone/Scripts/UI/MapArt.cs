using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Gambar dasar peta dan ikon penandanya, semuanya dibuat dari kode (dipakai MapUI).
    static class MapArt
    {
        const int N = 5; // piksel per petak
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        static Sprite cone;
        internal static void ResetStatics() { icons.Clear(); cone = null; }

        public static bool Wall(char c) => c == '#' || c == ' ';

        static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // jarak tiap petak gedung ke jalan terdekat (0 = jalan)
        static int[] Depth(Level lv)
        {
            int W = lv.W, H = lv.H; var far = new int[W * H];
            for (int i = 0; i < far.Length; i++) far[i] = Wall(lv.At(i % W, i / W)) ? 99 : 0;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = x + y * W;
                    if (x > 0) far[i] = Mathf.Min(far[i], far[i - 1] + 1);
                    if (y > 0) far[i] = Mathf.Min(far[i], far[i - W] + 1);
                }
            for (int y = H - 1; y >= 0; y--)
                for (int x = W - 1; x >= 0; x--)
                {
                    int i = x + y * W;
                    if (x < W - 1) far[i] = Mathf.Min(far[i], far[i + 1] + 1);
                    if (y < H - 1) far[i] = Mathf.Min(far[i], far[i + W] + 1);
                }
            return far;
        }

        public static Texture2D Draw(Level lv)
        {
            int W = lv.W, H = lv.H, tw = W * N, th = H * N;
            var px = new Color32[tw * th];
            var far = Depth(lv);
            Color back = new Color(0.035f, 0.05f, 0.07f), road = new Color(0.20f, 0.235f, 0.28f), walk = new Color(0.31f, 0.35f, 0.40f), rim = new Color(0.50f, 0.64f, 0.74f);
            Color roofA = new Color(0.085f, 0.11f, 0.145f), roofB = new Color(0.15f, 0.18f, 0.225f), bags = new Color(0.45f, 0.40f, 0.28f), car = new Color(0.33f, 0.38f, 0.44f), wire = new Color(0.62f, 0.68f, 0.72f), pad = new Color(0.25f, 0.62f, 0.38f);
            for (int cy = 0; cy < H; cy++)
                for (int cx = 0; cx < W; cx++)
                {
                    char ch = lv.At(cx, cy), l = lv.At(cx - 1, cy), r = lv.At(cx + 1, cy), d = lv.At(cx, cy - 1), u = lv.At(cx, cy + 1);
                    bool wall = Wall(ch), side = Wall(l) || Wall(r) || Wall(d) || Wall(u);
                    // kavling gedung 7x6 petak, tiap baris digeser supaya atapnya tidak berbaris rapi
                    int ly = cy / 6, sx = cx + (ly % 2) * 3, lx = sx / 7;
                    float tone = Hash(lx, ly), fade = Mathf.Clamp01((far[cx + cy * W] - 5) / 6f);
                    var roof = Color.Lerp(roofA, roofB, tone);
                    for (int j = 0; j < N; j++)
                        for (int i = 0; i < N; i++)
                        {
                            bool el = i == 0, er = i == N - 1, ed = j == 0, eu = j == N - 1;
                            Color c;
                            if (wall)
                            {
                                c = roof;
                                if ((el && sx % 7 == 0) || (ed && cy % 6 == 0)) c *= 0.6f;          // batas kavling
                                else if (tone > 0.55f && (i + j) % N == 0) c *= 1.14f;              // atap bergaris miring
                                c = Color.Lerp(c, back, fade);
                                if ((el && !Wall(l)) || (er && !Wall(r)) || (ed && !Wall(d)) || (eu && !Wall(u))) c = rim;
                            }
                            else
                            {
                                c = (side ? walk : road) * (0.97f + 0.06f * Hash(cx * N + i, cy * N + j));
                                if ((cx % 8 == 0 && el) || (cy % 8 == 0 && ed)) c = Color.Lerp(c, rim, 0.13f); // kisi taktis
                                if (ch == '%' || ch == 'c')
                                {
                                    // karung pasir/puing (kekuningan) dan mobil/tenda (kebiruan): blok bertepi gelap, sisi atas terang
                                    bool lit = eu && u != ch, edge = (el && l != ch) || (er && r != ch) || (ed && d != ch);
                                    c = ch == '%' ? bags : car;
                                    if (lit) c *= 1.35f; else if (edge) c *= 0.45f;
                                }
                                else if (ch == 'f') { if (j == N / 2 || (i + j) % N == 0) c = wire; }
                                else if (ch == '~') c = Color.Lerp(c, back, (i + j) % N < 2 ? 0.85f : 0.55f); // jalan tol yang runtuh
                                else if (ch != 'X' && lv.field.Contains(new Vector2(cx + 0.5f, cy + 0.5f))) c = Color.Lerp(c, new Color(0.20f, 0.36f, 0.19f), 0.6f); // rumput helipad
                                else if (ch == 'X') c = Color.Lerp(c, pad, (cx + cy) % 2 == 0 ? 0.42f : 0.3f);
                            }
                            c.a = 1f;
                            px[cx * N + i + (cy * N + j) * tw] = c;
                        }
                }
            var t = new Texture2D(tw, th, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "MapBase" };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        // ------------------------------------------------------------ ikon
        // Putih bertepi gelap (diwarnai lewat Image.color); bentuknya dihitung sebagai jarak bertanda pada bidang -1..1.
        public static Sprite Icon(string n)
        {
            if (icons.TryGetValue(n, out var s) && s) return s;
            const int Z = 48;
            var px = new Color32[Z * Z];
            float rim = n == "ring" || n == "spot" || n == "dots" ? 0f : 0.16f, aa = 2.2f / Z;
            for (int y = 0; y < Z; y++)
                for (int x = 0; x < Z; x++)
                {
                    float d = Shape(n, new Vector2((x + 0.5f) / Z * 2f - 1f, (y + 0.5f) / Z * 2f - 1f));
                    float fill = Mathf.Clamp01(0.5f - d / aa), all = Mathf.Clamp01(0.5f - (d - rim) / aa);
                    float w = rim <= 0f ? 1f : Mathf.Lerp(0.05f, 1f, all > 0f ? fill / all : 0f);
                    px[x + y * Z] = new Color(w, w, w, all);
                }
            return icons[n] = Make(px, Z, "MapIcon " + n);
        }

        static Sprite Make(Color32[] px, int z, string name)
        {
            var t = new Texture2D(z, z, TextureFormat.RGBA32, true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = name };
            t.SetPixels32(px); t.Apply(true, true);
            return Sprite.Create(t, new Rect(0, 0, z, z), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        static float Box(Vector2 p, float x, float y, float w, float h) => Mathf.Max(Mathf.Abs(p.x - x) - w, Mathf.Abs(p.y - y) - h);
        static float Ball(Vector2 p, float x, float y, float r) => new Vector2(p.x - x, p.y - y).magnitude - r;
        static float Min(float a, float b, float c) => Mathf.Min(a, Mathf.Min(b, c));

        static float Shape(string n, Vector2 p)
        {
            float q = Mathf.Abs(p.x);
            switch (n)
            {
                case "ring": return Mathf.Abs(p.magnitude - 0.82f) - 0.08f;
                case "spot": return p.magnitude - 0.8f;
                case "dots": return Min(Ball(p, -0.6f, 0, 0.2f), Ball(p, 0, 0, 0.2f), Ball(p, 0.6f, 0, 0.2f));
                case "diamond": return (q + Mathf.Abs(p.y) - 0.78f) * 0.707f;
                case "box": return Mathf.Max(Box(p, 0, 0, 0.6f, 0.5f), -Box(p, 0, 0.12f, 0.6f, 0.06f));
                case "cross": return Mathf.Min(Box(p, 0, 0, 0.24f, 0.68f), Box(p, 0, 0, 0.68f, 0.24f));
                case "ammo": return Min(Box(p, -0.5f, 0, 0.14f, 0.58f), Box(p, 0, 0, 0.14f, 0.58f), Box(p, 0.5f, 0, 0.14f, 0.58f));
                case "bar": return Box(p, 0, 0, 0.75f, 0.2f);
                case "heli": return Mathf.Max(p.magnitude - 0.8f, -Mathf.Min(Box(p, 0, 0, 0.3f, 0.09f), Mathf.Max(q - 0.37f, Mathf.Max(0.19f - q, Mathf.Abs(p.y) - 0.4f)))); // huruf H berlubang
                case "arrow": return Mathf.Max((p.x * 0.5f + Mathf.Abs(p.y)) * 0.894f - 0.36f, -(p.x + Mathf.Abs(p.y) * 0.55f + 0.38f) * 0.876f); // ujung di kanan, pangkal berlekuk
                case "skull":
                    {
                        float head = Mathf.Min(Ball(p, 0, 0.14f, 0.62f), Box(p, 0, -0.48f, 0.34f, 0.24f));
                        var m = new Vector2(q, p.y); // simetris kiri-kanan
                        return Mathf.Max(head, -Mathf.Min(Ball(m, 0.25f, 0.08f, 0.17f), Box(m, 0.12f, -0.6f, 0.04f, 0.14f)));
                    }
                default: return p.magnitude - 0.68f;
            }
        }

        // sorot pandang pemain: kipas 70 derajat ke kanan, memudar ke ujung
        public static Sprite Cone
        {
            get
            {
                if (cone) return cone;
                const int Z = 96;
                var px = new Color32[Z * Z];
                for (int y = 0; y < Z; y++)
                    for (int x = 0; x < Z; x++)
                    {
                        var p = new Vector2((x + 0.5f) / Z * 2f - 1f, (y + 0.5f) / Z * 2f - 1f);
                        float a = Mathf.Abs(Mathf.Atan2(p.y, p.x)) * Mathf.Rad2Deg;
                        px[x + y * Z] = new Color(1f, 1f, 1f, Mathf.Clamp01((35f - a) / 5f) * Mathf.Clamp01(1f - p.magnitude));
                    }
                return cone = Make(px, Z, "MapCone");
            }
        }
    }
}
