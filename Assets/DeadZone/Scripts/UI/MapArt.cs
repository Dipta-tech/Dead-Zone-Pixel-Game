using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Gambar dasar peta dan ikon penandanya, semuanya dibuat dari kode (dipakai MapUI).
    static class MapArt
    {
        const int N = 7; // piksel per petak
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        static Sprite cone, vignette;
        internal static void ResetStatics() { icons.Clear(); cone = vignette = null; }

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

        // warna khas tiap area
        static Color? Tint(string id)
        {
            switch (id)
            {
                case "R3": return new Color(0.26f, 0.24f, 0.40f);  // gudang logistik
                case "R5": return new Color(0.50f, 0.10f, 0.10f);  // arena boss
                case "R6": return new Color(0.14f, 0.42f, 0.22f);  // landasan helikopter
                case "R7": return new Color(0.48f, 0.34f, 0.10f);  // gudang senjata
                case "R8": return new Color(0.16f, 0.36f, 0.46f);  // kamp survivor
                case "R9": return new Color(0.40f, 0.36f, 0.16f);  // jalan tol
                default: return null;
            }
        }

        // Peta bergaya relief: gedung dengan bibir atap terang & perlengkapan atap, bayangan gedung jatuh ke jalan, trotoar, garis
        // tepi bercahaya, warna khas tiap area, marka jalan tol, dan tanah loreng di pos militer.
        public static Texture2D Draw(Level lv)
        {
            int W = lv.W, H = lv.H, tw = W * N, th = H * N;
            var px = new Color32[tw * th];
            var far = Depth(lv);
            Color back = new Color(0.030f, 0.043f, 0.062f), road = new Color(0.175f, 0.205f, 0.245f), walk = new Color(0.285f, 0.32f, 0.365f), rim = new Color(0.42f, 0.70f, 0.84f);
            Color roofA = new Color(0.075f, 0.10f, 0.135f), roofB = new Color(0.155f, 0.185f, 0.23f), bags = new Color(0.47f, 0.41f, 0.28f), car = new Color(0.36f, 0.42f, 0.48f), wire = new Color(0.62f, 0.68f, 0.72f), pad = new Color(0.25f, 0.75f, 0.42f);
            Color army = new Color(0.30f, 0.36f, 0.17f), danger = new Color(0.95f, 0.25f, 0.2f), amber = new Color(0.80f, 0.62f, 0.18f), paint = new Color(0.85f, 0.88f, 0.9f);
            bool toll = lv.massacre.width > 100f; float campX = toll ? CampModel.O(lv).x + 45f : 0f, midY = lv.massacre.center.y;
            var near = new bool[9]; var bossId = lv.data.hasBoss ? lv.data.bossRoom : "";
            for (int cy = 0; cy < H; cy++)
                for (int cx = 0; cx < W; cx++)
                {
                    char ch = lv.At(cx, cy), l = lv.At(cx - 1, cy), r = lv.At(cx + 1, cy), dn = lv.At(cx, cy - 1), up = lv.At(cx, cy + 1);
                    bool wall = Wall(ch), any = false; // near = tetangga yang jenisnya berlawanan (gedung <-> jalan)
                    for (int k = 0; k < 9; k++) any |= near[k] = k != 4 && Wall(lv.At(cx + k % 3 - 1, cy + k / 3 - 1)) != wall;
                    int ly = cy / 6, sx = cx + (ly % 2) * 3, lx = sx / 7; // kavling gedung 7x6 petak, tiap baris digeser
                    float tone = Hash(lx, ly), k2 = Hash(lx + 91, ly + 17), fade = wall ? Mathf.Clamp01((far[cx + cy * W] - 4) / 6f) : 0f;
                    var mid = new Vector2(cx + 0.5f, cy + 0.5f); var room = wall ? null : lv.RoomAt(mid); if (room != null && !room.interior.Contains(mid)) room = null;
                    var tint = room != null ? Tint(room.id) : null; bool arena = room != null && room.id == bossId, highway = toll && !wall && lv.massacre.Contains(mid), camp = highway && cx < campX; if (camp) tint = army;
                    for (int j = 0; j < N; j++)
                        for (int i = 0; i < N; i++)
                        {
                            Color c; float d = 99f, sh = 99f;
                            if (any)
                                for (int k = 0; k < 9; k++)
                                {
                                    if (!near[k]) continue; int p = k % 3 - 1, q = k / 3 - 1; float dx = p == 0 ? 0f : p < 0 ? i + 1 : N - i, dy = q == 0 ? 0f : q < 0 ? j + 1 : N - j, e = Mathf.Sqrt(dx * dx + dy * dy);
                                    d = Mathf.Min(d, e); if (p <= 0 && q >= 0) sh = Mathf.Min(sh, e);
                                }
                            if (wall)
                            {
                                if (fade >= 1f) c = back;
                                else
                                {
                                    const int U = 7 * N - 1, V = 6 * N - 1; int u = sx % 7 * N + i, v = cy % 6 * N + j, e = Mathf.Min(Mathf.Min(u, v), Mathf.Min(U - u, V - v));
                                    c = Color.Lerp(roofA, roofB, tone);
                                    if (e == 0) c *= 0.45f;
                                    else if (e <= 2) c *= v >= V - 2 || u <= 2 ? 1.5f : 0.72f; // bibir atap: terang di kiri & atas
                                    else
                                    {
                                        float a = u - U * (0.28f + 0.4f * k2), b = v - V * (0.3f + 0.35f * tone);
                                        if (k2 < 0.45f) { if (Mathf.Abs(a) < 5f && Mathf.Abs(b) < 3.5f) c *= b > 1.5f ? 1.75f : 1.4f; else if (Mathf.Abs(a - 2f) < 5f && Mathf.Abs(b + 2f) < 3.5f) c *= 0.55f; } // unit AC
                                        else if (k2 < 0.7f) { if (a * a + b * b < 20f) c *= 1.7f - 0.06f * (a - b); else if ((a - 2f) * (a - 2f) + (b + 2f) * (b + 2f) < 20f) c *= 0.55f; } // tangki air
                                        else if (v % 6 == 0) c *= 0.8f; // atap seng
                                    }
                                    c = Color.Lerp(c, back, fade);
                                }
                                if (d < 1.5f) c = rim; else if (d < 4.5f) c = Color.Lerp(c, rim, 0.28f * (4.5f - d) / 3f);
                            }
                            else
                            {
                                c = Color.Lerp(walk, road, (d - 4f) / 1.2f) * (0.965f + 0.07f * Hash(cx * N + i, cy * N + j));
                                if (d >= 4f && d < 5f) c *= 1.16f; // tepi trotoar
                                if (tint.HasValue) c = Color.Lerp(c, tint.Value, 0.30f);
                                if (camp) { float m = Mathf.PerlinNoise((cx + (float)i / N) * 0.16f, (cy + (float)j / N) * 0.22f + 7f); c *= m > 0.56f ? 1.16f : m < 0.40f ? 0.84f : 1f; } // tanah loreng
                                if (sh < N) c *= 0.55f + 0.45f * sh / N; // bayangan gedung
                                if ((cx % 10 == 0 && i == 0) || (cy % 10 == 0 && j == 0)) c = Color.Lerp(c, rim, 0.12f); // kisi taktis
                                if (arena && d < 7f && (cx * N + i + cy * N + j) % 14 < 2) c = Color.Lerp(c, danger, 0.35f); // garis bahaya
                                if (highway && !camp && cx > campX + 2f)
                                {
                                    float yy = Mathf.Abs(cy + (j + 0.5f) / N - midY);
                                    if (Mathf.Abs(yy - 0.35f) < 0.12f) c = amber; else if (Mathf.Abs(yy - 7f) < 0.1f && cx % 6 < 3) c = Color.Lerp(c, paint, 0.6f); // marka jalan tol
                                }
                                if (ch == '%' || ch == 'c')
                                {
                                    // karung pasir/puing (kekuningan) dan mobil/tenda/tank (kebiruan; hijau di pos militer): sisi atas terang, tepi gelap
                                    bool lit = j >= N - 2 && up != ch, edge = (i == 0 && l != ch) || (i == N - 1 && r != ch) || (j == 0 && dn != ch);
                                    c = ch == '%' ? bags : camp ? Color.Lerp(car, army, 0.6f) * 1.15f : car; c *= lit ? 1.35f : edge ? 0.45f : 0.95f + 0.1f * ((i / 3 + j / 2) % 2);
                                }
                                else if (ch == 'f') { if (j == N / 2 || (i + j) % N == 0) c = wire; }
                                else if (ch == '~') c = Color.Lerp(c, back, (i + j) % N < 2 ? 0.85f : 0.55f); // jalan tol yang runtuh
                                else if (ch == 'X') c = Color.Lerp(c, pad, (cx + cy) % 2 == 0 ? 0.42f : 0.3f);
                                else if (lv.field.Contains(mid)) c = Color.Lerp(c, new Color(0.20f, 0.36f, 0.19f), 0.5f); // rumput helipad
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
                    float w = rim <= 0f ? 1f : Mathf.Lerp(0.05f, 0.80f + 0.20f * Mathf.Clamp01((y + 0.5f) / Z * 1.6f - 0.2f), all > 0f ? fill / all : 0f); // sisi atas lebih terang
                    px[x + y * Z] = new Color(w, w, w, all);
                }
            return icons[n] = Make(px, Z, "MapIcon " + n);
        }

        internal static Sprite Make(Color32[] px, int z, string name)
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
                case "chevron": return Mathf.Max(Mathf.Abs(p.x + Mathf.Abs(p.y) * 0.8f - 0.3f) * 0.78f - 0.22f, Mathf.Abs(p.y) - 0.72f);
                case "lock": return Mathf.Min(Box(p, 0, -0.26f, 0.5f, 0.38f), Mathf.Max(Mathf.Abs(Ball(p, 0, 0.16f, 0.34f)) - 0.1f, 0.1f - p.y)); // gembok
                case "tower": return Min(Box(p, 0, 0.42f, 0.5f, 0.22f), Mathf.Max(Mathf.Abs(q - 0.36f + p.y * 0.12f) - 0.1f, Mathf.Abs(p.y + 0.22f) - 0.5f), Box(p, 0, -0.26f, 0.36f, 0.08f)); // menara jaga
                case "tank": return Min(Box(p, -0.05f, -0.28f, 0.72f, 0.24f), Box(p, -0.12f, 0.12f, 0.34f, 0.2f), Box(p, 0.5f, 0.16f, 0.36f, 0.07f));
                case "medic": return Mathf.Max(p.magnitude - 0.8f, -Mathf.Min(Box(p, 0, 0, 0.15f, 0.48f), Box(p, 0, 0, 0.48f, 0.15f))); // palang berlubang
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

        // tepi peta menggelap halus (bingkai kaca)
        public static Sprite Vignette
        {
            get
            {
                if (vignette) return vignette; const int Z = 64; var px = new Color32[Z * Z];
                for (int y = 0; y < Z; y++) for (int x = 0; x < Z; x++) { float a = Mathf.Abs((x + 0.5f) / Z * 2f - 1f), b = Mathf.Abs((y + 0.5f) / Z * 2f - 1f), k = Mathf.Pow(a * a * a * a + b * b * b * b, 0.25f); px[x + y * Z] = new Color(0.01f, 0.02f, 0.035f, 0.72f * Mathf.SmoothStep(0f, 1f, (k - 0.72f) / 0.36f)); }
                return vignette = Make(px, Z, "MapVignette");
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
