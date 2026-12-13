using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Gedung 3D untuk mode kamera miring (V). Deretan sel gedung dibagi menjadi bangunan-bangunan: supermarket, kedai ramen,
    // apotek, hotel, bioskop, gang, dst. (gambar & kedalamannya dari Tools/art/make_buildings.ps1, daftar di bld/daftar.txt).
    //   - fasad depan "condong" tegak lurus arah pandang kamera, jadi seninya tampil utuh; relief diurus shader DZFacade3D
    //   - bagian depan bertingkat sesuai jumlah lantainya, bagian belakang satu lantai, atapnya penuh benda
    //   - dinding samping timur/barat terlihat lewat perspektif; di tepi jalan ada kanopi dan papan neon yang menjorok
    // Mesh menulis depth -> karakter di belakang gedung tertutup dengan benar. Collider tetap tilemap 2D yang lama.
    public static partial class CityBuilder
    {
        internal static bool Has3D;
        const float Below = 0.45f; // bagian gambar fasad di bawah garis tembok (puing di trotoar)
        const float LowL = 2f;     // tinggi bangunan satu lantai, diukur sepanjang fasad

        class Def { public string name; public float w, h, top; public float[] lamps; public int floors; }
        class Block
        {
            public int x0, w, yf, depth;   // depth = jumlah baris bagian depan yang bertingkat penuh
            public float L, back;          // tinggi bagian depan & belakang (sepanjang fasad)
            public int side, roof, kMin; public Def shop; public int[] k;
        }

        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>(), an = new List<Vector2>(); // an = titik tanah untuk cahaya 2D
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector2 ua, Vector2 ub, Vector2 ud, Vector2 ue, Color lo, Color hi, Vector2 an0, Vector2 an1, Vector2 an2, Vector2 an3)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(d); v.Add(e); uv.Add(ua); uv.Add(ub); uv.Add(ud); uv.Add(ue);
                c.Add(lo); c.Add(lo); c.Add(hi); c.Add(hi); an.Add(an0); an.Add(an1); an.Add(an2); an.Add(an3);
                t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2);
            }
        }

        static Color Gray(float g, float a = 0f) => new Color(g, g, g, a);

        static Dictionary<string, Def> LoadDefs()
        {
            var d = new Dictionary<string, Def>();
            var txt = Resources.Load<TextAsset>("Art/hd/v3/bld/daftar");
            if (!txt) return d;
            foreach (var raw in txt.text.Split('\n'))
            {
                var p = raw.Trim().Split(' ');
                if (p.Length < 3 || p[0].StartsWith("#")) continue;
                float N(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
                var q = new Def { name = p[0], w = N(1), h = N(2) };
                if (p.Length >= 5)
                {   // bangunan: nama lebar lantai tinggi sisi-atas lampu...
                    q.floors = Mathf.RoundToInt(N(2)); q.h = N(3); q.top = N(4); q.lamps = new float[p.Length - 5];
                    for (int i = 5; i < p.Length; i++) q.lamps[i - 5] = N(i);
                }
                d[q.name] = q;
            }
            return d;
        }

        static Material Mat3D(Shader sh, string name, Vector3 up, Vector3 into, Def d, float hImg, float relief, float slope, float glow)
        {
            var tex = Resources.Load<Texture2D>("Art/hd/v3/bld/" + name);
            if (!tex) { Debug.LogWarning("[DeadZone] Gambar gedung hilang: " + name); tex = Texture2D.whiteTexture; }
            var m = new Material(sh) { mainTexture = tex, name = name };
            var em = Resources.Load<Texture2D>("Art/hd/v3/bld/" + name + "_e");
            m.SetTexture("_EmTex", em ? em : Texture2D.blackTexture);
            m.SetVector("_Up", up); m.SetVector("_In", into); m.SetVector("_PerUnit", new Vector4(1f / d.w, 1f / hImg));
            m.SetFloat("_Relief", relief); m.SetFloat("_Slope", slope); m.SetFloat("_Glow", glow);
            if (name.StartsWith("lantai") || name.StartsWith("atap_")) { m.SetFloat("_Knee", 0.05f); m.SetFloat("_Span", 0.12f); }
            return m;
        }

        // bagi satu deret selebar n sel menjadi bangunan; yang paling jarang dipakai didahulukan, tetangga tidak boleh kembar
        static List<Def> Split(int n, List<Def> shops, Dictionary<Def, int> used, int salt)
        {
            var res = new List<Def>(); Def last = null;
            for (int guard = 0; n > 0 && guard < 60; guard++)
            {
                Def best = null; float bs = float.MaxValue;
                foreach (var d in shops)
                {
                    int rem = n - (int)d.w;
                    if (d == last || rem < 0 || rem == 1 || rem == 2) continue;
                    used.TryGetValue(d, out int u);
                    float s = u * 10f + Hf((int)(d.w * 31) + d.name.GetHashCode() % 997, guard, salt) * 9f;
                    if (s < bs) { bs = s; best = d; }
                }
                if (best == null) return null;
                used.TryGetValue(best, out int c); used[best] = c + 1;
                res.Add(best); last = best; n -= (int)best.w;
            }
            return res;
        }

        static void Build3D(Transform parent, int seed, Renderer[] flat, List<Renderer> cover)
        {
            Has3D = false;
            var sh = Resources.Load<Shader>("Shaders/DZFacade3D");
            if (!sh) sh = Shader.Find("DeadZone/Facade3D");
            var defs = LoadDefs();
            if (!sh || !sh.isSupported || defs.Count == 0) { Debug.LogWarning("[DeadZone] Shader / daftar gedung 3D tidak tersedia, gedung tetap 2D."); return; }

            float a = View.TiltDeg * Mathf.Deg2Rad, cy = Mathf.Cos(a), sz = Mathf.Sin(a);
            var U = new Vector3(0f, cy, -sz);         // "atas" fasad (tegak lurus arah pandang)
            var into = new Vector3(0f, sz, cy);       // arah masuk ke fasad
            var shops = new List<Def>(); var props = new List<Def>();
            foreach (var d in defs.Values) { if (d.lamps != null) shops.Add(d); else if (d.name.StartsWith("atap_")) props.Add(d); }

            // ---- kolom -> deret -> blok bangunan
            int X0 = -M, X1 = W + M, Y0 = -M, Y1 = H + M;
            var blocks = new List<Block>(); var at = new Block[X1 - X0, Y1 - Y0];
            var kOf = new int[X1 - X0, Y1 - Y0];
            for (int x = X0; x < X1; x++)
                for (int y = Y0; y < Y1;)
                {
                    if (!Bld(x, y)) { y++; continue; }
                    int yf = y; while (y < Y1 && Bld(x, y)) y++;
                    kOf[x - X0, yf - Y0] = y - yf;
                }
            var used = new Dictionary<Def, int>();
            for (int y = Y0; y < Y1; y++)
                for (int x = X0; x < X1;)
                {
                    if (kOf[x - X0, y - Y0] == 0) { x++; continue; }
                    bool fac = Floor(x, y - 1);
                    int xe = x; while (xe < X1 && kOf[xe - X0, y - Y0] > 0 && Floor(xe, y - 1) == fac) xe++;
                    var line = fac ? Split(xe - x, shops, used, seed + x * 7 + y * 131) : null;
                    int cx = x, part = 0;
                    while (cx < xe)
                    {
                        var b = new Block { x0 = cx, yf = y, side = Hs(cx, y, seed + 41) % 4, roof = Hs(cx, y, seed + 42) % 3 };
                        if (line != null) { b.shop = line[part++]; b.w = (int)b.shop.w; b.L = b.shop.h; }
                        else { b.w = Mathf.Min(xe - cx, 5 + Hs(cx, y, seed + 43) % 5); if (xe - cx - b.w < 3) b.w = xe - cx; b.L = Hs(cx, y, seed + 44) % 3 == 0 ? 3.5f : LowL; }
                        b.k = new int[b.w]; b.kMin = 999;
                        for (int i = 0; i < b.w; i++) { b.k[i] = kOf[cx + i - X0, y - Y0]; b.kMin = Mathf.Min(b.kMin, b.k[i]); }
                        b.L = Mathf.Min(b.L, (b.kMin - 0.12f) / cy);
                        b.back = Mathf.Min(b.L, LowL);
                        b.depth = Mathf.Min(b.kMin, Mathf.CeilToInt(b.L * cy) + 2 + Hs(cx, y, seed + 45) % 2);
                        if (b.kMin - b.depth < 3 && b.L < 4f) b.depth = 999;
                        blocks.Add(b);
                        for (int i = 0; i < b.w; i++) for (int j = 0; j < b.k[i]; j++) at[cx + i - X0, y + j - Y0] = b;
                        cx += b.w;
                    }
                    x = xe;
                }

            // tinggi bangunan (unit dunia) di titik yy pada baris 'row' kolom x
            float Prof(int x, int row, float yy)
            {
                if (x < X0 || x >= X1 || row < Y0 || row >= Y1) return 0f;
                var b = at[x - X0, row - Y0]; if (b == null) return 0f;
                if (row - b.yf >= b.depth) return b.back * sz;
                return Mathf.Min(b.L * sz, (yy - b.yf) * sz / cy);
            }

            var solid = new Dictionary<string, MB>(); var mats = new Dictionary<string, Material>();
            MB Get(string n, System.Func<Material> make) { if (!solid.TryGetValue(n, out var m)) { solid[n] = m = new MB(); mats[n] = make(); } return m; }
            Def D(string n) => defs.TryGetValue(n, out var q) ? q : new Def { name = n, w = 8, h = 8 };
            MB Flat(string n) => Get(n, () => Mat3D(sh, n, Vector3.up, Vector3.forward, D(n), D(n).h, 0f, 0f, 1f));

            // kotak beton kecil (tembok tepi atap): atas + empat sisi
            void Box(float x0, float y0, float z0, float x1, float y1, float z1, float g)
            {
                var m = Flat("lantai2"); Vector2 T(float p, float q) => new Vector2(p / 8f, q / 8f);
                m.Quad(new Vector3(x0, y0, -z1), new Vector3(x1, y0, -z1), new Vector3(x1, y1, -z1), new Vector3(x0, y1, -z1), T(x0, y0), T(x1, y0), T(x1, y1), T(x0, y1), Gray(g), Gray(g), new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1));
                m.Quad(new Vector3(x0, y0, -z0), new Vector3(x1, y0, -z0), new Vector3(x1, y0, -z1), new Vector3(x0, y0, -z1), T(x0, z0), T(x1, z0), T(x1, z1), T(x0, z1), Gray(g * 0.55f), Gray(g * 0.7f), new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y0), new Vector2(x0, y0));
                for (int s = 0; s < 2; s++)
                {
                    float X = s == 0 ? x0 : x1, q = g * (s == 0 ? 0.5f : 0.62f); var an0 = new Vector2(X, y0); var an1 = new Vector2(X, y1);
                    m.Quad(new Vector3(X, y0, -z0), new Vector3(X, y1, -z0), new Vector3(X, y1, -z1), new Vector3(X, y0, -z1), T(y0, z0), T(y1, z0), T(y1, z1), T(y0, z1), Gray(q * 0.85f), Gray(q), an0, an1, an1, an0);
                }
            }

            void Roof(Block b, float x0, float x1, float y0, float y1, float z)
            {
                if (y1 - y0 < 0.02f) return;
                float ox = Hs(b.x0, b.yf, 5) % 8, oy = Hs(b.x0, b.yf, 6) % 8, g = 0.72f + 0.28f * Hf(b.x0, b.yf, 7);
                Vector2 T(float p, float q) => new Vector2((p + ox) / 8f, (q + oy) / 8f);
                Flat("lantai" + b.roof).Quad(new Vector3(x0, y0, -z), new Vector3(x1, y0, -z), new Vector3(x1, y1, -z), new Vector3(x0, y1, -z), T(x0, y0), T(x1, y0), T(x1, y1), T(x0, y1),
                    Gray(g), Gray(g), new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1));
            }

            // susun benda atap di dalam persegi
            void Fill(Rect r, float z, int salt)
            {
                float y = r.yMin + 0.15f; int n = 0; string last = "";
                while (y < r.yMax - 1.6f && n < 60)
                {
                    float x = r.xMin + 0.1f + 0.9f * Hf(n, salt, 1), row = 0f;
                    while (x < r.xMax - 2f && n < 60)
                    {
                        n++; float left = r.xMax - x, up = r.yMax - y; Def p = null;
                        for (int tr = 0; tr < 8 && p == null; tr++) { var q = props[Hs(n * 9 + tr, salt, 2) % props.Count]; if (q.w <= left && q.h <= up && q.name != last && !(q.name == "atap_runtuh" && Hs(n, salt, 3) % 2 == 0)) p = q; }
                        if (p == null) break;
                        if (Hf(n, salt, 4) < 0.24f) { x += 1.6f; continue; }
                        last = p.name; row = Mathf.Max(row, p.h); float yy = y + Hf(n, salt, 5) * Mathf.Min(0.5f, up - p.h);
                        var m = Get(p.name, () => Mat3D(sh, p.name, Vector3.up, Vector3.forward, p, p.h, 0.9f, Mathf.Tan(a), 1.1f));
                        m.Quad(new Vector3(x, yy, -z - 0.006f), new Vector3(x + p.w, yy, -z - 0.006f), new Vector3(x + p.w, yy + p.h, -z - 0.006f), new Vector3(x, yy + p.h, -z - 0.006f), Vector2.zero, Vector2.right, Vector2.one, Vector2.up,
                            Gray(0.95f), Gray(0.95f), new Vector2(x, yy), new Vector2(x + p.w, yy), new Vector2(x + p.w, yy + p.h), new Vector2(x, yy + p.h));
                        x += p.w + 0.2f + Hf(n, salt, 6);
                    }
                    y += (row > 0f ? row : 1.5f) + 0.1f + 0.5f * Hf(n, salt, 8);
                }
            }

            var fac3d = new HeliModel.MB();
            foreach (var b in blocks)
            {
                float xa = b.x0, xb = b.x0 + b.w, yTop = b.yf + b.L * cy, Ht = b.L * sz, Hb = b.back * sz;
                var foot = new Vector3(0f, b.yf, 0f);
                // ---- fasad
                if (b.shop != null)
                {
                    var d = b.shop; float img = Below + d.h + d.top;
                    var m = Get(d.name, () => Mat3D(sh, d.name, U, into, d, img, 1f, 0f, 1.15f));
                    float seedA = Hf(b.x0, b.yf, seed + 51) < 0.34f ? 0.05f + 0.9f * Hf(b.x0, b.yf, seed + 52) : 0f, tone = 0.90f + 0.16f * Hf(b.x0, b.yf, seed + 53);
                    float cut = Mathf.Min(d.h, b.L) + d.top; // gedung yang terlalu dangkal dipotong di atas
                    // lantai atas 3D sungguhan (CityFacade3D): gambar toko dipotong di atas lantai dasar
                    if (d.floors >= 2 && b.L - GroundCut >= 0.9f) { cut = GroundCut; Facade3D(fac3d, b, U, seed, GroundCut, b.L); }
                    Vector3 p0 = new Vector3(xa, 0, 0) + foot - U * Below, p1 = new Vector3(xb, 0, 0) + foot - U * Below, q0 = new Vector3(xa, 0, 0) + foot + U * cut, q1 = new Vector3(xb, 0, 0) + foot + U * cut;
                    Vector2 g0 = new Vector2(xa, b.yf - 0.10f), g1 = new Vector2(xb, b.yf - 0.10f);
                    m.Quad(p0, p1, q1, q0, Vector2.zero, Vector2.right, new Vector2(1f, (Below + cut) / img), new Vector2(0f, (Below + cut) / img), Gray(tone, seedA), Gray(tone * Mathf.Lerp(0.92f, 0.66f, (cut - 2f) / 4f), seedA), g0, g1, g1, g0);
                }
                else if (b.yf > Y0)
                {
                    var m = Flat("samping" + b.side); float u0 = 0.02f, u1 = Mathf.Min(1f, u0 + b.w / 8f); Vector2 g0 = new Vector2(xa, b.yf - 0.1f), g1 = new Vector2(xb, b.yf - 0.1f);
                    m.Quad(new Vector3(xa, b.yf, 0), new Vector3(xb, b.yf, 0), new Vector3(xb, b.yf, 0) + U * b.L, new Vector3(xa, b.yf, 0) + U * b.L, new Vector2(u0, 0), new Vector2(u1, 0), new Vector2(u1, b.L / 5f), new Vector2(u0, b.L / 5f), Gray(0.9f), Gray(0.8f), g0, g1, g1, g0);
                }

                // ---- atap depan & belakang + tembok tepinya
                for (int i = 0; i < b.w; i++)
                {
                    float x = b.x0 + i, yEnd = b.yf + b.k[i], yMid = Mathf.Min(yEnd, b.yf + b.depth);
                    Roof(b, x, x + 1, yTop, yMid, Ht); Roof(b, x, x + 1, yMid, yEnd, Hb);
                    if (yMid < yEnd && Ht > Hb + 0.05f) Box(x, yMid - 0.14f, Ht, x + 1, yMid, Ht + 0.16f, 0.9f);
                    if (yEnd < Y1) Box(x, yEnd - 0.14f, yMid < yEnd ? Hb : Ht, x + 1, yEnd, (yMid < yEnd ? Hb : Ht) + 0.16f, 0.95f);
                }
                for (int s = 0; s < 2; s++)
                {
                    int nx = s == 0 ? b.x0 - 1 : b.x0 + b.w, kk = s == 0 ? b.k[0] : b.k[b.w - 1]; float X = s == 0 ? xa : xb - 0.14f;
                    int run = -1;
                    for (int j = 0; j <= kk; j++)
                    {   // tembok tepi hanya bila tetangganya lebih rendah atau beda bangunan
                        bool on = j < kk && Prof(nx, b.yf + j, b.yf + j + 1f) <= Prof(s == 0 ? b.x0 : b.x0 + b.w - 1, b.yf + j, b.yf + j + 1f) + 0.01f;
                        if (on && run >= 0 && j == b.depth) { Wall(run, j); run = j; }
                        if (on && run < 0) run = j; else if (!on && run >= 0) { Wall(run, j); run = -1; }
                    }
                    void Wall(int j0, int j1) { bool bk = j0 >= b.depth; float z = bk ? Hb : Ht, ya = Mathf.Max(b.yf + j0, bk ? b.yf : yTop), yb = b.yf + j1; if (yb - ya > 0.1f) Box(X, ya, z, X + 0.14f, yb, z + 0.16f, 0.95f); }
                }

                // ---- benda di atap
                if (props.Count > 0)
                {
                    float yMid = b.yf + Mathf.Min(b.depth, b.kMin);
                    if (RuinOf(b, seed, cy) != 2) Fill(Rect.MinMaxRect(xa + 0.2f, yTop + 0.1f, xb - 0.2f, yMid - 0.1f), Ht, b.x0 * 13 + b.yf); // atap runtuh: diisi rangka beton (CityRuins)
                    if (b.depth < b.kMin) Fill(Rect.MinMaxRect(xa + 0.2f, yMid + Mathf.Max(0f, (Ht - Hb) * 0.2f), xb - 0.2f, b.yf + b.kMin - 0.1f), Hb, b.x0 * 17 + b.yf + 3);
                }

                // ---- dinding samping: hanya bagian yang lebih tinggi dari tetangganya
                for (int s = 0; s < 2; s++)
                {
                    int col = s == 0 ? b.x0 : b.x0 + b.w - 1, nx = s == 0 ? col - 1 : col + 1, kk = s == 0 ? b.k[0] : b.k[b.w - 1]; float X = s == 0 ? xa : xb, tone = s == 0 ? 0.80f : 0.95f;
                    var m = Flat("samping" + b.side);
                    for (int j = 0; j < kk; j++)
                    {
                        int row = b.yf + j; float yk = b.yf + b.L * cy; var cuts = new List<float> { row, row + 1f };
                        if (yk > row + 0.01f && yk < row + 0.99f) cuts.Insert(1, yk);
                        for (int c = 0; c + 1 < cuts.Count; c++)
                        {
                            float ya = cuts[c], yb = cuts[c + 1], ha = Prof(col, row, ya + 1e-3f), hb = Prof(col, row, yb - 1e-3f), la = Mathf.Min(ha, Prof(nx, row, ya + 1e-3f)), lb = Mathf.Min(hb, Prof(nx, row, yb - 1e-3f));
                            if (ha - la < 0.01f && hb - lb < 0.01f) continue;
                            float uu(float yy) { float q = (yy - row + (j % 8)) / 8f; return s == 1 ? q : 1f - q; }
                            float vv(float h) => h / (sz * 5f);
                            Vector2 g0 = new Vector2(X + (s == 1 ? 0.10f : -0.10f), ya), g1 = new Vector2(g0.x, yb);
                            m.Quad(new Vector3(X, ya, -la), new Vector3(X, yb, -lb), new Vector3(X, yb, -hb), new Vector3(X, ya, -ha), new Vector2(uu(ya), vv(la)), new Vector2(uu(yb), vv(lb)), new Vector2(uu(yb), vv(hb)), new Vector2(uu(ya), vv(ha)),
                                Gray(tone), Gray(tone * 0.86f), g0, g1, g1, g0);
                        }
                    }
                    SideShops(b, s, kk, X, nx, seed, (n, mk) => Get(n, () => Mat3D(sh, n, mk ? U : Vector3.up, mk ? into : Vector3.forward, D(n), D(n).h, 0f, 0f, 1.2f)), parent, U, cy, sz);
                }
            }

            // ---- rintangan jalan '%': tiap kumpulan petak diisi benda yang pas ukurannya (sumbu tegak = tinggi asli, lihat DZ_DEPTH)
            var taken = new HashSet<int>(); var sizes = new[] { new Vector2Int(8, 4), new Vector2Int(6, 4), new Vector2Int(4, 4), new Vector2Int(4, 2), new Vector2Int(2, 4), new Vector2Int(2, 2) };
            bool Free(int x, int y) => x < W && y < H && lv.At(x, y) == '%' && !taken.Contains(y * 4096 + x);
            bool coverOk = defs.ContainsKey("rin_2x2_0"); if (coverOk) for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                if (!Free(x, y)) continue;
                bool put = false;
                foreach (var q in sizes)
                {
                    bool fit = true; for (int j = 0; j < q.y && fit; j++) for (int i = 0; i < q.x && fit; i++) if (!Free(x + i, y + j)) fit = false;
                    // kumpulan yang lebih lebar dari ukuran ini dan tipis (pagar) tidak boleh terpotong ganjil
                    if (!fit) continue;
                    var opts = new List<Def>(); for (int v = 0; v < 4; v++) if (defs.TryGetValue("rin_" + q.x + "x" + q.y + "_" + v, out var o)) opts.Add(o);
                    if (opts.Count == 0) continue;
                    var d = opts[(Hs(x, y, seed + 71) & 0x7fffffff) % opts.Count];
                    var m = Get(d.name, () => { var mt = Mat3D(sh, d.name, Vector3.up, Vector3.forward, d, d.h, 1f, Mathf.Tan(a), 1.2f); mt.EnableKeyword("DZ_DEPTH"); return mt; });
                    float px = x - 0.25f, py = y - 0.4f, z = -0.004f;
                    m.Quad(new Vector3(px, py, z), new Vector3(px + d.w, py, z), new Vector3(px + d.w, py + d.h, z), new Vector3(px, py + d.h, z), Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Gray(0.95f), Gray(0.95f), new Vector2(px, py), new Vector2(px + d.w, py), new Vector2(px + d.w, py + d.h), new Vector2(px, py + d.h));
                    for (int j = 0; j < q.y; j++) for (int i = 0; i < q.x; i++) taken.Add((y + j) * 4096 + x + i);
                    put = true; break;
                }
                if (!put) coverOk = false; // bentuk aneh: tetap pakai petak beton lama
            }
            if (!coverOk) foreach (var n in new List<string>(solid.Keys)) if (n.StartsWith("rin_")) { Object.Destroy(mats[n]); solid.Remove(n); }
            if (coverOk) { var fl = new List<Renderer>(flat); fl.AddRange(cover); flat = fl.ToArray(); }

            var root = new GameObject("City3D").transform;
            root.SetParent(parent, false);
            var meshes = new List<Renderer>();
            foreach (var kv in solid)
            {
                string n = kv.Key; int o = n.StartsWith("lantai") || n.StartsWith("samping") ? Order.Wall : n.StartsWith("atap_") ? Order.Wall + 1 : n.StartsWith("rin_") ? Order.Cover : Order.Wall + 2;
                meshes.Add(MakeMesh(root, "Bld_" + n, kv.Value, mats[n], o));
            }
            Has3D = true;
            foreach (var b in blocks)
            {
                if (b.shop != null) { ShopLights(root, b, seed); SpawnDoors.PlanShop(b.shop.name, b.x0, b.w, b.yf); }
                for (int i = 1; i < b.w; i += 4) if (Floor(b.x0 + i, b.yf + b.k[i])) SpawnDoors.Plan(new Vector2(b.x0 + i + 0.5f, b.yf + b.k[i]), Vector2.up, false); // sisi utara gedung: keluar dari baliknya
            }
            FacadeMesh(root, fac3d); // lantai atas toko 3D
            Ruins(root, blocks, seed, U, into, cy, sz); // api, asap, jelaga, lantai runtuh & puing (CityRuins.cs)
            var view = root.gameObject.AddComponent<City3DView>();
            view.flat = flat; view.solid = meshes.ToArray();
            view.Apply(View.On);
        }

        // kanopi toko dan papan neon yang menjorok ke trotoar di sepanjang jalan utara-selatan
        static void SideShops(Block b, int s, int kk, float X, int nx, int seed, System.Func<string, bool, MB> get, Transform parent, Vector3 U, float cy, float sz)
        {
            float dir = s == 1 ? 1f : -1f;
            for (int j = 1; j + 3 < kk;)
            {
                int y = b.yf + j; bool free = true;
                for (int q = -1; q < 4 && free; q++) if (!Floor(nx, y + q) || NearDoor(nx, y + q, 2) || NearSlide(nx, y + q)) free = false;
                if (!free) { j++; continue; }
                int h = Hs(nx, y, seed + 61);
                if (h % 5 < 2)
                {   // kanopi: kain miring dari tembok ke arah jalan, tulisannya terbaca dari jalan
                    var m = get("kanopi" + (h / 5) % 6, false); float y0 = y + 0.05f, y1 = y0 + 2.9f, z0 = 1.12f, z1 = 0.86f, o = 0.82f; Vector2 g = new Vector2(dir * 0.5f, 0);
                    var i0 = new Vector3(X, s == 1 ? y0 : y1, -z0); var i1 = new Vector3(X, s == 1 ? y1 : y0, -z0); var e0 = i0 + new Vector3(dir * o, 0, z0 - z1); var e1 = i1 + new Vector3(dir * o, 0, z0 - z1);
                    m.Quad(e0, e1, i1, i0, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1), Gray(1f), Gray(0.8f), (Vector2)i0 + g, (Vector2)i1 + g, (Vector2)i1 + g, (Vector2)i0 + g);
                    j += 4;
                }
                else if (h % 5 == 2)
                {   // papan neon menghadap kamera, tergantung di tembok
                    int k = (h / 5) % 8; var m = get("plang" + k, true); float w = 0.62f, hh = 1.24f, yy = y + 0.5f, z = 0.95f; float x0 = s == 1 ? X + 0.06f : X - 0.06f - w; var p = new Vector3(x0, yy, -z); var r = new Vector3(w, 0, 0);
                    float a = Hf(nx, y, seed + 62) < 0.4f ? 0.1f + 0.8f * Hf(nx, y, seed + 63) : 0f; var g = new Vector2(x0 + w * 0.5f, yy - 0.2f);
                    m.Quad(p, p + r, p + r + U * hh, p + U * hh, Vector2.zero, Vector2.right, Vector2.one, Vector2.up, Gray(1f, a), Gray(0.9f, a), g, g, g, g);
                    var l = LightKit.Make("SignLight", parent, Light2D.LightType.Point); l.transform.position = new Vector3(x0 + w * 0.5f, yy, 0); l.color = SignCol[k]; l.pointLightOuterRadius = 2.4f; l.pointLightInnerRadius = 0.2f; l.falloffIntensity = 0.6f; l.intensity = 0.85f;
                    if (a > 0f) { var fx = l.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Neon; fx.a = l; fx.baseA = 0.85f; }
                    j += 3;
                }
                else { SpawnDoors.Plan(new Vector2(X, y + 1f), new Vector2(dir, 0f), true); j += 4; } // pintu samping tempat zombie keluar
            }
        }
        static readonly Color[] SignCol = { new Color(1f, 0.3f, 0.65f), new Color(1f, 0.66f, 0.3f), new Color(1f, 0.36f, 0.26f), new Color(0.35f, 0.9f, 1f), new Color(0.45f, 1f, 0.5f), new Color(0.78f, 0.45f, 1f), new Color(0.4f, 0.65f, 1f), new Color(1f, 0.82f, 0.35f) };

        // cahaya etalase & papan nama yang jatuh ke trotoar
        static void ShopLights(Transform root, Block b, int seed)
        {
            var v = b.shop.lamps;
            for (int i = 0; i + 5 < v.Length; i += 6)
            {
                var l = LightKit.Make("ShopLight", root, Light2D.LightType.Point);
                l.transform.position = new Vector3(b.x0 + v[i], b.yf - v[i + 1] - 0.15f, 0);
                l.color = new Color(v[i + 2], v[i + 3], v[i + 4]); l.pointLightOuterRadius = v[i + 5]; l.pointLightInnerRadius = 0.4f; l.falloffIntensity = 0.62f; l.intensity = 0.95f;
                if (Hf(b.x0 + i, b.yf, seed + 51) < 0.34f && i == 0) { var fx = l.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Neon; fx.a = l; fx.baseA = 0.95f; }
            }
        }

        static Renderer MakeMesh(Transform root, string name, MB b, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(b.v); mesh.SetUVs(0, b.uv); mesh.SetUVs(1, b.an); mesh.SetColors(b.c); mesh.SetTriangles(b.t, 0);
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = order;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }
    }

    // Ganti tampilan gedung 2D (tilemap) <-> 3D (mesh) mengikuti mode kamera, dan atur lubang see-through.
    public class City3DView : MonoBehaviour
    {
        public Renderer[] flat, solid;
        bool state;
        bool init;
        static readonly int HoleId = Shader.PropertyToID("_DZHolePos"), AmbId = Shader.PropertyToID("_DZAmb");
        public const float HoleRadius = 2.3f;

        public void Apply(bool on)
        {
            state = on; init = true;
            if (flat != null) foreach (var r in flat) if (r) r.enabled = !on;
            if (solid != null) foreach (var r in solid) if (r) r.enabled = on;
        }

        void LateUpdate()
        {
            bool on = View.On;
            if (Level.I && Level.I.globalLight) Shader.SetGlobalFloat(AmbId, Level.I.globalLight.intensity);
            if (!init || on != state) Apply(on);
            var p = Player.I;
            if (on && p)
            {
                float a = View.TiltDeg * Mathf.Deg2Rad;
                var c = p.transform.position + new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)) * 0.6f;
                Shader.SetGlobalVector(HoleId, new Vector4(c.x, c.y, c.z, HoleRadius));
            }
            else Shader.SetGlobalVector(HoleId, Vector4.zero);
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(HoleId, Vector4.zero);
            // mesh & material gedung dibuat baru tiap misi: hapus supaya memori GPU tidak menumpuk
            if (solid == null) return;
            foreach (var r in solid)
            {
                if (!r) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf && mf.sharedMesh) Destroy(mf.sharedMesh);
                if (r.sharedMaterial) Destroy(r.sharedMaterial);
            }
        }
    }

    // Papan neon lama hanya untuk gedung 2D; di mode 3D tiap toko sudah punya papan nama sendiri.
    public class Only2D : MonoBehaviour
    {
        Renderer r;
        void Awake() { r = GetComponent<Renderer>(); }
        void LateUpdate() { if (r && r.enabled == View.On) r.enabled = !View.On; }
    }
}
