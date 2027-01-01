using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DeadZone
{
    // Tema "Retro City Hancur": denah ASCII yang sama dibangun ulang sebagai kota.
    //   '#' / ' '  -> gedung: fasad toko & jendela di sisi yang menghadap jalan, atap dengan pagar & AC
    //   lantai     -> trotoar (menempel gedung, lengkap dengan kerb) atau aspal (retak, lubang, manhole)
    //   ruangan    -> ruas jalan dengan marka (putus-putus, kuning ganda, zebra cross, garis parkir)
    //   D / R / B  -> gerbang pagar kawat / gerbang baja merah / biru (butuh kartu)
    //   '%'        -> barrier beton
    // Ditambah mobil rusak & terbakar, bus, helikopter jatuh yang terbakar, lampu jalan, neon, lampu lalu lintas.
    public static partial class CityBuilder
    {
        const int M = 16; // margin gedung di luar peta (supaya tepi layar tetap kota, juga di sudut atas kamera miring)
        static Level lv;
        static int W, H;
        static bool[,] side;          // trotoar
        static int[,] facRow;         // baris fasad (0 = lantai dasar), -1 = bukan fasad
        static bool[,] facTop;
        static int[,] facFrame, facPal;
        static readonly List<Vector2Int> special = new List<Vector2Int>();
        internal static void ResetStatics() { lv = null; special.Clear(); policeLights = 0; Has3D = false; }

        public static readonly Color[] NeonCol = {
            new Color(1f, 0.24f, 0.67f), new Color(0.24f, 0.9f, 1f), new Color(1f, 0.82f, 0.24f), new Color(1f, 0.27f, 0.2f),
            new Color(0.35f, 1f, 0.47f), new Color(0.75f, 0.35f, 1f), new Color(1f, 0.55f, 0.16f), new Color(0.31f, 0.55f, 1f) };

        static int Hs(int x, int y, int s)
        {
            unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1442695041); h = (h ^ (h >> 13)) * 1274126177; return (int)((h ^ (h >> 16)) & 0x7FFFFFFF); }
        }
        static float Hf(int x, int y, int s) => (Hs(x, y, s) & 0xFFFF) / 65536f;

        // jalan yang keluar dari tepi peta ('~' jalan tol, '=' jalan di belakang titik awal) diteruskan di margin
        static bool Ext(int x, int y)
        {
            if (y < 0 || y >= H || (x >= 0 && x < W)) return false;
            char e = lv.grid[x < 0 ? 0 : W - 1, y]; return e == '~' || e == '=';
        }
        static bool Bld(int x, int y) { if (!InG(x, y)) return !Ext(x, y); char c = lv.At(x, y); return c == '#' || c == ' '; }
        static bool InG(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        static bool Floor(int x, int y) => (InG(x, y) && !Bld(x, y)) || Ext(x, y);
        static bool Field(int x, int y) => lv.field.Contains(new Vector2(x + 0.5f, y + 0.5f));
        static bool IsDoor(char c) => c == 'D' || c == 'R' || c == 'B';
        static bool Side(int x, int y) => InG(x, y) ? side[x, y] : Ext(x, y) && (Bld(x, y + 1) || Bld(x, y - 1));
        static bool Road(int x, int y) => Floor(x, y) && !Side(x, y) && lv.At(x, y) != '%';
        static int FR(int x, int y) => facRow[x + M, y + M];

        static Tile[] Tiles(string name, bool collide)
        {
            var s = Art.Strip(name, 32f, 16);
            return Array.ConvertAll(s, sp => Level.T(sp, collide));
        }

        // ============================================================ TILE
        public static void BuildTiles(Level level, Transform gridT)
        {
            lv = level; W = lv.W; H = lv.H;
            int seed = lv.data.id * 7919;
            side = new bool[W, H];
            facRow = new int[W + 2 * M, H + 2 * M];
            facTop = new bool[W + 2 * M, H + 2 * M];
            facFrame = new int[W + 2 * M, H + 2 * M];
            facPal = new int[W + 2 * M, H + 2 * M];
            for (int x = 0; x < W + 2 * M; x++) for (int y = 0; y < H + 2 * M; y++) facRow[x, y] = -1;

            var floorTM = Level.NewTilemap(gridT, "Street", Order.Floor, false);
            var markTM = Level.NewTilemap(gridT, "RoadMarks", Order.Floor + 1, false);
            var trackTM = Level.NewTilemap(gridT, "GateTracks", Order.Track, false);
            var shadowTM = Level.NewTilemap(gridT, "Shadow", Order.Shadow, false);
            var decorTM = Level.NewTilemap(gridT, "Decor", Order.FloorDecor, false);
            var wallTM = Level.NewTilemap(gridT, "Buildings", Order.Wall, true);
            var roofTM = Level.NewTilemap(gridT, "Rooftops", Order.Wall, false);
            var topTM = Level.NewTilemap(gridT, "Cornice", Order.Wall + 1, false);
            var rpropTM = Level.NewTilemap(gridT, "RoofProps", Order.Wall + 1, false);
            var glowTM = Level.NewTilemap(gridT, "WindowGlow", Order.Wall + 2, false);
            glowTM.GetComponent<TilemapRenderer>().sharedMaterial = Art.Unlit;
            var coverTM = Level.NewTilemap(gridT, "Barriers", Order.Cover, true);

            var road = Tiles("v3/city/road", false);
            var sideT = new[] { Tiles("v3/city/side0", false), Tiles("v3/city/side1", false), Tiles("v3/city/side2", false) };
            var marks = Tiles("v3/city/marks", false);
            var roofW = Tiles("v3/city/roof", true);
            var roofN = Tiles("v3/city/roof", false);
            var rprops = Tiles("v3/city/roofprops", false);
            var facW = new Tile[5][]; var facN = new Tile[5][]; var glow = new Tile[5][];
            for (int p = 0; p < 5; p++) { facW[p] = Tiles("v3/city/facade" + p, true); facN[p] = Tiles("v3/city/facade" + p, false); glow[p] = Tiles("v3/city/glow" + p, false); }
            var cornice = Tiles("v3/city/cornice", false)[0];
            var barrier = Tiles("v3/city/barrier", true);
            var decor = Tiles("v3/city/decor", false);
            var shadows = Array.ConvertAll(Art.Frames("shadow"), s => Level.T(s, false));

            // ---- trotoar = lantai yang bersebelahan (8 arah) dengan gedung
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (Bld(x, y) || IsDoor(lv.At(x, y))) continue;
                    bool s = false;
                    for (int dx = -1; dx <= 1 && !s; dx++) for (int dy = -1; dy <= 1 && !s; dy++) if (Bld(x + dx, y + dy) && !IsDoor(lv.At(x + dx, y + dy))) s = true;
                    side[x, y] = s;
                }

            // ---- fasad: gedung yang di bawahnya (selatan) ada lantai
            for (int x = -M; x < W + M; x++)
                for (int y = -M + 1; y < H + M; y++)
                {
                    if (!Bld(x, y) || !Floor(x, y - 1)) continue;
                    int k = 0;
                    while (k < 12 && y + k < H + M && Bld(x, y + k)) k++;
                    int hf = k <= 2 ? 1 : k == 3 ? 2 : (Hs(x / 5, y, seed) % 3 == 0 ? 2 : 3);
                    int seg = (x + Hs(y, 3, seed) % 7) / (5 + Hs(y, 9, seed) % 4);
                    int pal = Hs(seg, y, seed + 11) % 5;
                    for (int r = 0; r < hf; r++)
                    {
                        int cx = x + M, cy = y + r + M;
                        facRow[cx, cy] = r; facTop[cx, cy] = r == hf - 1; facPal[cx, cy] = pal;
                        float h = Hf(x, y + r, seed + 21);
                        int f;
                        if (r == 0) f = h < 0.28f ? 0 : h < 0.46f ? 1 : h < 0.6f ? 2 : h < 0.74f ? 3 : h < 0.84f ? 4 : 5;
                        else f = 6 + (h < 0.34f ? 0 : h < 0.5f ? 1 : h < 0.7f ? 2 : h < 0.82f ? 3 : h < 0.92f ? 4 : 5);
                        facFrame[cx, cy] = f;
                    }
                }

            var rnd = new System.Random(seed);
            for (int x = -M; x < W + M; x++)
                for (int y = -M; y < H + M; y++)
                {
                    var p = new Vector3Int(x, y, 0);
                    if (Bld(x, y))
                    {
                        bool solid = InG(x, y) && lv.At(x, y) == '#';
                        int fr = FR(x, y);
                        if (fr >= 0)
                        {
                            int pal = facPal[x + M, y + M], f = facFrame[x + M, y + M];
                            (solid ? wallTM : roofTM).SetTile(p, (solid ? facW : facN)[pal][f]);
                            if (f == 4 || f == 7) glowTM.SetTile(p, glow[pal][f]);
                            if (facTop[x + M, y + M]) topTM.SetTile(p, cornice);
                        }
                        else
                        {
                            int m = 0;
                            if (Bld(x, y + 1)) m |= 1;
                            if (Bld(x + 1, y)) m |= 2;
                            if (Bld(x, y - 1)) m |= 4;
                            if (Bld(x - 1, y)) m |= 8;
                            int v = Hs(x / 7, y / 6, seed + 5) % 2;
                            (solid ? wallTM : roofTM).SetTile(p, (solid ? roofW : roofN)[v * 16 + m]);
                            if (m == 15 && Hf(x, y, seed + 6) < 0.06f) rpropTM.SetTile(p, rprops[Hs(x, y, seed + 7) % rprops.Length]);
                        }
                        continue;
                    }
                    if (!InG(x, y) && !Ext(x, y)) continue;
                    char c = lv.At(x, y);
                    if (Side(x, y))
                    {
                        int m = 0;
                        if (Road(x, y + 1) || IsDoor(lv.At(x, y + 1))) m |= 1;
                        if (Road(x + 1, y) || IsDoor(lv.At(x + 1, y))) m |= 2;
                        if (Road(x, y - 1) || IsDoor(lv.At(x, y - 1))) m |= 4;
                        if (Road(x - 1, y) || IsDoor(lv.At(x - 1, y))) m |= 8;
                        float hv = Hf(x, y, seed + 30);
                        floorTM.SetTile(p, sideT[hv < 0.72f ? 0 : hv < 0.86f ? 1 : 2][m]);
                    }
                    else
                    {
                        int h = rnd.Next(100);
                        floorTM.SetTile(p, road[h < 78 ? 0 : 1 + rnd.Next(road.Length - 1)]);
                    }
                    if (c == '%') { int m = 0; if (lv.At(x, y + 1) == '%') m |= 1; if (lv.At(x + 1, y) == '%') m |= 2; if (lv.At(x, y - 1) == '%') m |= 4; if (lv.At(x - 1, y) == '%') m |= 8; coverTM.SetTile(p, barrier[m]); continue; }
                    if (IsDoor(c))
                    {
                        continue; // rel gerbang geser digambar Door (StreetModel.Rail)
                    }
                    bool n = Bld(x, y + 1) || lv.At(x, y + 1) == '%';
                    bool w = Bld(x - 1, y) || lv.At(x - 1, y) == '%';
                    if (n || w) shadowTM.SetTile(p, shadows[n && w ? 2 : n ? 0 : 1]);
                    if (c == '~' || c == '=' || !InG(x, y) || Field(x, y)) continue; // patahan jalan tol & rumput helipad punya hiasan sendiri
                    float dh = Hf(x, y, seed + 40);
                    if (side[x, y] && dh < 0.07f)
                    {
                        int[] pool = { 3, 3, 4, 8, 1, 8, 3, 10 };
                        decorTM.SetTile(p, decor[pool[Hs(x, y, seed + 41) % pool.Length]]);
                    }
                    else if (!side[x, y] && dh < 0.045f)
                    {
                        int[] pool = { 0, 0, 1, 2, 5, 6, 7, 9, 11, 2 };
                        decorTM.SetTile(p, decor[pool[Hs(x, y, seed + 42) % pool.Length]]);
                        decorTM.SetTransformMatrix(p, Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90 * (Hs(x, y, seed + 43) % 4))));
                    }
                }

            Markings(markTM, marks);
            var cover = Stack3D.StackTilemap(coverTM, 0.42f, 7); // barrier beton bertinggi
            BuildingShadows(gridT.parent);
            Build3D(gridT.parent, seed, new Renderer[] { wallTM.GetComponent<TilemapRenderer>(), roofTM.GetComponent<TilemapRenderer>(), topTM.GetComponent<TilemapRenderer>(), rpropTM.GetComponent<TilemapRenderer>(), glowTM.GetComponent<TilemapRenderer>() }, cover);
        }

        // --------------------------------------------------------- marka jalan
        static bool NearDoor(int x, int y, int r)
        {
            for (int dx = -r; dx <= r; dx++) for (int dy = -r; dy <= r; dy++) if (IsDoor(lv.At(x + dx, y + dy))) return true;
            return false;
        }

        static void Mark(Tilemap tm, Tile t, int x, int y, float rot = 0)
        {
            if (!Road(x, y) || !Free(lv.At(x, y)) || Field(x, y)) return;
            var p = new Vector3Int(x, y, 0);
            tm.SetTile(p, t);
            if (rot != 0) tm.SetTransformMatrix(p, Matrix4x4.Rotate(Quaternion.Euler(0, 0, rot)));
        }
        static bool Open(char c) => c == '~' || c == '=';
        static bool Free(char c) => c != '%' && !IsDoor(c);

        static void Markings(Tilemap tm, Tile[] mk)
        {
            foreach (var r in lv.rooms)
            {
                int x0 = (int)r.interior.x, y0 = (int)r.interior.y, w = (int)r.interior.width, h = (int)r.interior.height;
                bool horiz = w >= h;
                if (horiz)
                {
                    int cx = x0 + w / 2, ry0 = int.MaxValue, ry1 = int.MinValue;
                    for (int y = y0; y < y0 + h; y++) if (Road(cx, y) || Road(cx - 2, y) || Road(cx + 2, y)) { ry0 = Mathf.Min(ry0, y); ry1 = Mathf.Max(ry1, y); }
                    if (ry0 == int.MaxValue || ry1 - ry0 < 2) continue;
                    int width = ry1 - ry0 + 1, yc = (ry0 + ry1) / 2;
                    if (Open(lv.At(x0 - 1, yc))) { w += x0 + M; x0 = -M; } if (Open(lv.At(x0 + w, yc))) w = W + M - x0; // marka berlanjut sampai keluar peta
                    for (int x = x0; x < x0 + w; x++)
                    {
                        if (NearDoor(x, yc, 3)) continue;
                        bool faded = Hf(x, yc, 77) < 0.18f;
                        if (width >= 8)
                        {
                            Mark(tm, mk[2], x, yc);
                            if ((x & 1) == 0) { Mark(tm, mk[faded ? 10 : 0], x, yc - 2); Mark(tm, mk[faded ? 10 : 0], x, yc + 2); }
                            if (x % 3 == 0) { Mark(tm, mk[9], x, ry1); Mark(tm, mk[9], x, ry0, 180); }
                        }
                        else if ((x & 1) == 0) Mark(tm, mk[faded ? 10 : 0], x, yc);
                    }
                }
                else
                {
                    int cy = y0 + h / 2, rx0 = int.MaxValue, rx1 = int.MinValue;
                    for (int x = x0; x < x0 + w; x++) if (Road(x, cy) || Road(x, cy - 2) || Road(x, cy + 2)) { rx0 = Mathf.Min(rx0, x); rx1 = Mathf.Max(rx1, x); }
                    if (rx0 == int.MaxValue || rx1 - rx0 < 2) continue;
                    int width = rx1 - rx0 + 1, xc = (rx0 + rx1) / 2;
                    for (int y = y0; y < y0 + h; y++)
                    {
                        if (NearDoor(xc, y, 3)) continue;
                        bool faded = Hf(xc, y, 78) < 0.18f;
                        if (width >= 8)
                        {
                            Mark(tm, mk[3], xc, y);
                            if ((y & 1) == 0) { Mark(tm, mk[faded ? 11 : 1], xc - 2, y); Mark(tm, mk[faded ? 11 : 1], xc + 2, y); }
                            if (y % 3 == 0) { Mark(tm, mk[9], rx1, y, -90); Mark(tm, mk[9], rx0, y, 90); }
                        }
                        else if ((y & 1) == 0) Mark(tm, mk[faded ? 11 : 1], xc, y);
                    }
                }
            }
            // zebra cross di depan setiap gerbang + garis henti
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = lv.At(x, y);
                    if (!IsDoor(c)) continue;
                    bool vertical = lv.At(x, y + 1) == c || lv.At(x, y - 1) == c;
                    if (vertical)
                        foreach (int s in new[] { -1, 1 }) { for (int d = 2; d <= 3; d++) Mark(tm, mk[4], x + s * d, y); Mark(tm, mk[7], x + s * 4, y); }
                    else
                        foreach (int s in new[] { -1, 1 }) { for (int d = 2; d <= 3; d++) Mark(tm, mk[5], x, y + s * d); Mark(tm, mk[6], x, y + s * 4); }
                }
        }

        // --------------------------------------------- bayangan dari gedung
        // Fasad tidak menghalangi cahaya (supaya etalase & jendela tetap tersorot senter);
        // yang menghalangi adalah garis atap di atas fasad dan dinding sisi lainnya.
        static void BuildingShadows(Transform parent)
        {
            var root = new GameObject("BuildingShadows").transform;
            root.SetParent(parent, false);
            root.gameObject.AddComponent<CompositeShadowCaster2D>();
            root.gameObject.AddComponent<ShadowSelfSync>();
            // persegi per baris dikumpulkan dulu, lalu yang bertumpuk tepat (x sama, sel penuh) digabung vertikal
            var open = new Dictionary<long, Rect>();
            var done = new List<Rect>();
            for (int y = 0; y < H; y++)
            {
                var rowRects = new List<Rect>();
                int runX = -1; float runY = 0, runH = 0;
                for (int x = 0; x <= W; x++)
                {
                    bool has = false; float yy = 0, hh = 0;
                    if (x < W && Bld(x, y) && (Floor(x + 1, y) || Floor(x - 1, y) || Floor(x, y + 1) || Floor(x, y - 1)))
                    {
                        int fr = FR(x, y);
                        if (fr < 0) { has = true; yy = y; hh = 1; }
                        else if (facTop[x + M, y + M]) { has = true; yy = y + 0.62f; hh = 0.38f; }
                    }
                    if (runX >= 0 && (!has || yy != runY || hh != runH))
                    {
                        rowRects.Add(new Rect(runX, runY, x - runX, runH));
                        runX = -1;
                    }
                    if (has && runX < 0) { runX = x; runY = yy; runH = hh; }
                }
                var next = new Dictionary<long, Rect>();
                foreach (var r in rowRects)
                {
                    long key = ((long)Mathf.RoundToInt(r.xMin) << 20) | (long)Mathf.RoundToInt(r.xMax);
                    // sambung ke persegi baris sebelumnya bila lebarnya sama & bersentuhan
                    if (open.TryGetValue(key, out var prev) && Mathf.Abs(prev.yMax - r.yMin) < 0.001f)
                    { open.Remove(key); next[key] = Rect.MinMaxRect(prev.xMin, prev.yMin, r.xMax, r.yMax); }
                    else next[key] = r;
                }
                foreach (var kv in open) done.Add(kv.Value);
                open = next;
            }
            foreach (var kv in open) done.Add(kv.Value);
            const float pad = 0.03f; // tumpang tindih kecil: menutup celah cahaya di antara caster yang bersebelahan
            foreach (var r in done) ShadowKit.Rect(root, Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad));
        }

        // ============================================================ PROPS
        static int BFS(Vector2Int s)
        {
            if (!InG(s.x, s.y)) return 0;
            var seen = new bool[W, H];
            var q = new Queue<Vector2Int>();
            q.Enqueue(s); seen[s.x, s.y] = true;
            int n = 0;
            while (q.Count > 0)
            {
                var c = q.Dequeue(); n++;
                for (int k = 0; k < 4; k++)
                {
                    int nx = c.x + (k == 0 ? 1 : k == 1 ? -1 : 0), ny = c.y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (!InG(nx, ny) || seen[nx, ny]) continue;
                    char ch = lv.grid[nx, ny];
                    if (Level.IsSolidChar(ch) && !IsDoor(ch)) continue;
                    seen[nx, ny] = true; q.Enqueue(new Vector2Int(nx, ny));
                }
            }
            return n;
        }

        static bool Fits(int x, int y, int w, int h, bool allowSide)
        {
            for (int i = x - 1; i < x + w + 1; i++)
                for (int j = y - 1; j < y + h + 1; j++)
                {
                    if (!InG(i, j) || lv.grid[i, j] != '.' || lv.slideCells.Contains(new Vector2Int(i, j))) return false;
                    bool fp = i >= x && i < x + w && j >= y && j < y + h;
                    if (fp && !allowSide && side[i, j]) return false;
                }
            if (lv.standoff.width > 1f && x < lv.standoff.xMax && x + w > lv.standoff.xMin && y < lv.standoff.yMax && y + h > lv.standoff.yMin) return false; // barikade polisi
            if (lv.camp.width > 1f && x < lv.camp.xMax + 1 && x + w > lv.camp.xMin - 1 && y < lv.camp.yMax && y + h > lv.camp.yMin - 3) return false; // kamp survivor & jalan masuknya
            if (lv.massacre.width > 1f && x < CampModel.O(lv).x + 86f && x + w > lv.massacre.xMin && y < lv.massacre.yMax && y + h > lv.massacre.yMin) return false; // ladang pembantaian sudah ditata sendiri
            if (lv.field.width > 1f && x < lv.field.xMax && x + w > lv.field.xMin && y < lv.field.yMax && y + h > lv.field.yMin) return false; // lapangan rumput helipad
            if (lv.Street) foreach (var ln in new[] { StreetWorld.Lane, StreetWorld.Walk }) if (ln.width > 0 && x < ln.xMax && x + w > ln.xMin && y < ln.yMax && y + h > ln.yMin) return false; // jalur truk penjemput chapter 2
            foreach (var s in special)
            {
                int dx = Mathf.Max(x - s.x, 0, s.x - (x + w - 1)), dy = Mathf.Max(y - s.y, 0, s.y - (y + h - 1));
                if (Mathf.Max(dx, dy) < 3) return false;
            }
            return true;
        }

        // tandai sel sebagai rintangan ('c'); batalkan kalau memutus jalur dari titik awal
        static bool Claim(int x, int y, int w, int h, Vector2Int start, ref int reach)
        {
            for (int i = x; i < x + w; i++) for (int j = y; j < y + h; j++) lv.grid[i, j] = 'c';
            int n = BFS(start);
            if (n < reach - w * h)
            {
                for (int i = x; i < x + w; i++) for (int j = y; j < y + h; j++) lv.grid[i, j] = '.';
                return false;
            }
            reach = n;
            return true;
        }

        static GameObject Prop(Transform parent, string name, Sprite s, Vector2 pos, float rot, Vector2 col, bool shadow, int order = Order.Prop, float height = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, 0, rot);
            go.layer = Layers.Wall;
            var sr = Art.MakeSprite("sprite", go.transform, s, order);
            if (shadow) ShadowKit.ForSprite(sr.gameObject);
            if (height > 0f) Stack3D.Add(sr, height); // badan 3D (sprite stacking)
            if (col != Vector2.zero)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = col;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
            }
            return go;
        }

        public static void PlaceProps(Level level, Transform parent)
        {
            lv = level;
            var root = new GameObject("CityProps").transform;
            root.SetParent(parent, false);
            special.Clear();
            policeLights = 0;
            Vector2Int start = Vector2Int.zero;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = lv.grid[x, y];
                    if (c == '.' || c == '#' || c == ' ' || c == '%' || c == '~' || c == '=') continue;
                    special.Add(new Vector2Int(x, y));
                    if (c == 'P') start = new Vector2Int(x, y);
                    if (IsDoor(c)) for (int d = -2; d <= 2; d++) { special.Add(new Vector2Int(x + d, y)); special.Add(new Vector2Int(x, y + d)); }
                }
            PoliceStandoff.Build(lv, root); // barikade polisi JALAN UTAMA (sebelum mobil acak, petaknya sudah terisi)
            int reach = BFS(start);
            var rnd = new System.Random(lv.data.id * 104729 + Environment.TickCount);
            var rooms = new List<Room>(lv.rooms);
            rooms.Sort((a, b) => (b.interior.width * b.interior.height).CompareTo(a.interior.width * a.interior.height));
            string bossRoom = lv.data.hasBoss ? lv.data.bossRoom : null;

            // ---- helikopter jatuh di ruas jalan terbesar (bukan titik awal / arena boss)
            foreach (var r in rooms)
            {
                if (r.id == bossRoom || r.id == "R9" || r.interior.Contains(new Vector2(start.x + 0.5f, start.y + 0.5f))) continue;
                bool placed = false;
                for (int t = 0; t < 60 && !placed; t++)
                {
                    int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - 5)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - 3));
                    if (!Fits(x, y, 5, 3, false) || !Claim(x, y, 5, 3, start, ref reach)) continue;
                    Heli(root, new Vector2(x + 2.5f, y + 1.5f), rnd);
                    placed = true;
                }
                if (placed) break;
            }

            // ---- tank militer rusak (1-3 per misi), satu terbakar hebat
            int tanks = 0, tankMax = 1 + rnd.Next(3);
            foreach (var r in rooms)
            {
                if (tanks >= tankMax) break;
                if (r.id == bossRoom || r.interior.Contains(new Vector2(start.x + 0.5f, start.y + 0.5f))) continue;
                if (r.interior.width < 9 || r.interior.height < 7) continue;
                for (int t = 0; t < 50; t++)
                {
                    int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - 4)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - 2));
                    if (!Fits(x, y, 4, 2, false) || !Claim(x, y, 4, 2, start, ref reach)) continue;
                    bool burnt = tanks == 0 || rnd.NextDouble() < 0.5;
                    float rot = (rnd.NextDouble() < 0.5 ? 0 : 180) + (float)(rnd.NextDouble() - 0.5) * 30f;
                    var pos = new Vector2(x + 2f, y + 1f);
                    CampModel.CityTank(root, pos, rot, burnt, rnd.Next(1000)); // model 3D (dulu sprite datar)
                    float a = rot * Mathf.Deg2Rad;
                    var fwd = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Ground(root, Art.Image("v3/city/scorch_big", 32f, new Vector2(0.5f, 0.5f)) ?? Art.Frame("scorch", 0), pos, (float)rnd.NextDouble() * 360f, 1.6f);
                    if (burnt) { Fire.Create(root, pos - fwd * 1.3f, 1.2f, true, true, 0.78f); Fire.Create(root, pos + fwd * 0.1f, 0.6f, true, false, 1.25f); } // dek mesin & palka kubah
                    else Fire.Create(root, pos - fwd * 1.6f, 0.35f, true, false, 0.78f); // mesin berasap
                    tanks++;
                    break;
                }
            }

            // ---- bus (sekali per misi, di ruas lebar)
            foreach (var r in rooms)
            {
                bool horiz = r.interior.width >= r.interior.height;
                if (Mathf.Max(r.interior.width, r.interior.height) < 12 || rnd.NextDouble() < 0.3) continue;
                bool ok = false;
                for (int t = 0; t < 40 && !ok; t++)
                {
                    int len = CarModel.Cells(CarModel.Bus), w = horiz ? len : 2, h = horiz ? 2 : len;
                    int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - w)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - h));
                    if (!Fits(x, y, w, h, false) || !Claim(x, y, w, h, start, ref reach)) continue;
                    float rot = (horiz ? 0 : 90) + (rnd.NextDouble() < 0.5 ? 180 : 0) + (float)(rnd.NextDouble() - 0.5) * 8f;
                    CarModel.Create(root, "Bus", CarModel.Bus, new Vector2(x + w * 0.5f, y + h * 0.5f), rot);
                    ok = true;
                }
                if (ok) break;
            }

            // ---- mobil per ruas jalan
            foreach (var r in rooms)
            {
                float area = r.interior.width * r.interior.height;
                int count = Mathf.Clamp(Mathf.RoundToInt(area / 55f), 1, r.id == "R9" ? 18 : 14);
                bool horiz = r.interior.width >= r.interior.height;
                int placed = 0;
                for (int t = 0; t < 200 && placed < count; t++)
                {
                    int kind = rnd.NextDouble() < 0.3 ? 4 : rnd.Next(10); // mobil polisi di mana-mana
                    bool hor = rnd.NextDouble() < 0.75 ? horiz : !horiz; // kebanyakan searah jalan
                    int len = CarModel.Cells(kind), w = hor ? len : 2, h = hor ? 2 : len;
                    int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - w)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - h));
                    if (!Fits(x, y, w, h, false) || !Claim(x, y, w, h, start, ref reach)) continue;
                    float rot = (hor ? 0 : 90) + (rnd.NextDouble() < 0.5 ? 180 : 0) + (float)(rnd.NextDouble() - 0.5) * 18f;
                    var pos = new Vector2(x + w * 0.5f, y + h * 0.5f);
                    bool burnt = CarModel.Burnt(kind), broken = !burnt && kind != CarModel.Police && rnd.NextDouble() < 0.28; // mogok: kap mesin terbuka
                    var car = CarModel.Create(root, "Car", kind, pos, rot, broken);
                    float hoodX = CarModel.HoodX(kind), hoodH = CarModel.HoodH(kind) + 0.04f; // api & asap keluar dari ruang mesin
                    float a = rot * Mathf.Deg2Rad;
                    var fwd = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    if (burnt)
                    {
                        if (rnd.NextDouble() < 0.6) Fire.Create(root, pos + fwd * hoodX * 0.6f, 0.8f + (float)rnd.NextDouble() * 0.4f, true, true, hoodH);
                        else Fire.Create(root, pos + fwd * hoodX, 0.35f, true, false, hoodH);
                        Ground(root, Art.Frame("scorch", 0), pos, (float)rnd.NextDouble() * 360f, 3f);
                    }
                    else if (rnd.NextDouble() < (broken ? 0.4 : 0.06)) Fire.Create(root, pos + fwd * hoodX, broken ? 0.3f : 0.55f, true, !broken, hoodH);
                    if (kind == CarModel.Police) PoliceLights(car.transform, pos + fwd * CarModel.BarX, fwd); // sirine masih menyala
                    placed++;
                }
            }

            // ---- tumpukan puing & kontainer sampah
            foreach (var r in rooms)
            {
                if (rnd.NextDouble() < 0.55)
                    for (int t = 0; t < 30; t++)
                    {
                        int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - 2)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - 2));
                        if (!Fits(x, y, 2, 2, true) || !Claim(x, y, 2, 2, start, ref reach)) continue;
                        CampModel.CityRubble(root, new Vector2(x + 1f, y + 1f), (float)(rnd.NextDouble() - 0.5) * 30f, rnd.Next(1000)); // model 3D
                        if (rnd.NextDouble() < 0.45) Fire.Create(root, new Vector2(x + 1f, y + 1.1f), 0.35f, true, false); // puing berasap
                        break;
                    }
                if (rnd.NextDouble() < 0.45)
                    for (int t = 0; t < 30; t++)
                    {
                        int x = (int)r.interior.x + rnd.Next(Mathf.Max(1, (int)r.interior.width - 2)), y = (int)r.interior.y + rnd.Next(Mathf.Max(1, (int)r.interior.height - 1));
                        if (!Fits(x, y, 2, 1, true) || !Claim(x, y, 2, 1, start, ref reach)) continue;
                        CampModel.CityDumpster(root, new Vector2(x + 1f, y + 0.5f), rnd.NextDouble() < 0.5 ? 0 : 180); // model 3D
                        break;
                    }
            }
        }

        static void Ground(Transform root, Sprite s, Vector2 pos, float rot, float scale)
        {
            var g = Art.MakeSprite("Scorch", root, s, Order.Scorch);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, 0, rot); g.transform.localScale = Vector3.one * scale;
        }

        static int policeLights;
        internal static void PoliceLights(Transform car, Vector2 pos, Vector2 fwd)
        {
            var side = new Vector2(-fwd.y, fwd.x) * 0.24f;
            var roof = Vector3.back * (CarModel.Size(CarModel.Police).z + 0.17f);
            // lampu bar sirine (sprite) selalu berkedip; cahaya Light2D dibatasi demi performa
            var glowSpr = Art.Frame("glow", 0);
            var br = Art.MakeSprite("SirenBulbR", car, glowSpr, Order.Prop + 3, Art.Additive);
            br.transform.position = (Vector3)(pos + side) + roof; br.transform.localScale = Vector3.one * 0.42f; br.color = new Color(1f, 0.2f, 0.15f, 0.9f);
            var bb = Art.MakeSprite("SirenBulbB", car, glowSpr, Order.Prop + 3, Art.Additive);
            bb.transform.position = (Vector3)(pos - side) + roof; bb.transform.localScale = Vector3.one * 0.42f; bb.color = new Color(0.25f, 0.4f, 1f, 0.9f);
            if (++policeLights > 26) { var blink = car.gameObject.AddComponent<SirenBlink>(); blink.r = br; blink.b = bb; return; }
            var a = LightKit.Make("SirenRed", car, Light2D.LightType.Point);
            a.transform.position = pos + side; a.color = new Color(1f, 0.15f, 0.12f); a.pointLightOuterRadius = 3.6f; a.falloffIntensity = 0.6f;
            var b = LightKit.Make("SirenBlue", car, Light2D.LightType.Point);
            b.transform.position = pos - side; b.color = new Color(0.2f, 0.35f, 1f); b.pointLightOuterRadius = 3.6f; b.falloffIntensity = 0.6f;
            var fx = car.gameObject.AddComponent<LampFX>();
            fx.mode = LampFX.Mode.Police; fx.a = a; fx.b = b; fx.baseA = 1.1f; fx.baseB = 1.2f;
            var bl = car.gameObject.AddComponent<SirenBlink>(); bl.r = br; bl.b = bb;
        }

        static void Heli(Transform root, Vector2 c, System.Random rnd)
        {
            Ground(root, Art.Image("v3/city/scorch_big", 32f, new Vector2(0.5f, 0.5f)), c + new Vector2(0.3f, -0.2f), (float)rnd.NextDouble() * 360f, 1.5f);
            var h = CampModel.CityHeli(root, c, (float)(rnd.NextDouble() - 0.5) * 16f).gameObject; // model 3D (bangkai heli chapter 1), bilah rotor ikut di modelnya
            Fire.Create(root, c + new Vector2(0.5f, 0.2f), 1.4f, true, true, 0.7f);
            Fire.Create(root, c + new Vector2(-0.8f, -0.1f), 0.8f, true, true, 0.4f);
            Fire.Create(root, c + new Vector2(2.0f, -0.6f), 0.6f, true, false);
            // lampu suar merah di ujung ekor masih berkedip
            var beacon = LightKit.Make("Beacon", h.transform, Light2D.LightType.Point);
            beacon.transform.localPosition = new Vector3(-3.9f, 0.9f, 0);
            beacon.color = new Color(1f, 0.1f, 0.08f); beacon.pointLightOuterRadius = 2.4f;
            var bulb = Art.MakeSprite("BeaconBulb", beacon.transform, Art.Frame("glow", 0), Order.Fx, Art.Unlit);
            bulb.color = new Color(1f, 0.2f, 0.15f); bulb.transform.localScale = Vector3.one * 0.35f;
            var fx = h.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Beacon; fx.a = beacon; fx.baseA = 1.4f; fx.bulb = bulb;
        }

        // ============================================================ LAMPU
        public static void BuildLights(Level level, Transform parent)
        {
            lv = level;
            var root = new GameObject("CityLights").transform;
            root.SetParent(parent, false);
            int seed = lv.data.id * 31;
            var lampSpr = Art.Image("v3/city/lamp", 32f, new Vector2(0.5f, 0.5f));
            var glowSpr = Art.Frame("glow", 0);
            var used = new HashSet<Vector2Int>();

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!side[x, y] || lv.grid[x, y] != '.' || NearDoor(x, y, 2) || lv.slideCells.Contains(new Vector2Int(x, y))) continue;
                    // ---- lampu jalan: lengan menjulur dari sisi gedung ke arah jalan
                    float rot = float.NaN;
                    if (Bld(x, y + 1) && Road(x, y - 1) && (x + Hs(y, 1, seed) % 7) % 7 == 0) rot = 180f;
                    else if (Bld(x, y - 1) && Road(x, y + 1) && (x + Hs(y, 2, seed) % 8) % 8 == 0) rot = 0f;
                    else if (Bld(x - 1, y) && Road(x + 1, y) && (y + Hs(x, 3, seed) % 7) % 7 == 0) rot = -90f;
                    else if (Bld(x + 1, y) && Road(x - 1, y) && (y + Hs(x, 4, seed) % 7) % 7 == 0) rot = 90f;
                    if (!float.IsNaN(rot))
                    {
                        bool nearUsed = false;
                        foreach (var u in used) if (Mathf.Abs(u.x - x) + Mathf.Abs(u.y - y) < 5) { nearUsed = true; break; }
                        if (nearUsed) continue;
                        used.Add(new Vector2Int(x, y));
                        StreetLamp(root, new Vector2(x + 0.5f, y + 0.5f), rot, lampSpr, glowSpr, Hf(x, y, seed + 9));
                        continue;
                    }
                }

            TrafficLights(root, used, seed);

            // ---- papan neon di atas toko (lantai dasar fasad)
            for (int y = 1; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (FR(x, y) != 0 || !Floor(x, y - 1) || Hf(x, y, seed + 20) > 0.12f) continue;
                    int f = facFrame[x + M, y + M];
                    if (f == 3) continue; // toko ditutup papan
                    int i = Hs(x, y, seed + 21) % NeonCol.Length;
                    var s = Art.MakeSprite("Neon", root, Art.Image("v3/city/neon" + i, 32f, new Vector2(0.5f, 0.5f)), Order.Wall + 3, Art.Unlit);
                    s.transform.position = new Vector2(x + 0.5f, y + 0.84f);
                    if (Has3D) { s.gameObject.AddComponent<Only2D>(); x += 3; continue; }
                    var l = LightKit.Make("NeonLight", s.transform, Light2D.LightType.Point);
                    l.transform.localPosition = new Vector3(0, -0.4f, 0);
                    l.color = NeonCol[i]; l.pointLightOuterRadius = 2.8f; l.pointLightInnerRadius = 0.3f; l.falloffIntensity = 0.55f;
                    var fx = s.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Neon; fx.a = l; fx.baseA = 0.95f;
                    x += 3;
                }
        }

        static bool NearSlide(int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) if (lv.slideCells.Contains(new Vector2Int(x + dx, y + dy))) return true;
            return false;
        }

        // Lampu lalu lintas 3D (rusak, kuning berkedip) di sudut trotoar: dua di tiap penyeberangan dekat gerbang, menyilang,
        // ditambah beberapa di sudut jalan lain. Berdiri di tepi trotoar, kotak penyeberangnya di sisi jalan.
        static void TrafficLights(Transform root, HashSet<Vector2Int> lamps, int seed)
        {
            var spots = new List<Vector2Int>();
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                    if (side[x, y] && lv.grid[x, y] == '.' && !Field(x, y) && !NearDoor(x, y, 1) && !NearSlide(x, y) && (Road(x, y + 1) || Road(x + 1, y) || Road(x, y - 1) || Road(x - 1, y))) spots.Add(new Vector2Int(x, y));
            var done = new List<Vector2Int>();
            bool Free(Vector2Int p, int gap)
            {
                foreach (var q in done) if (Mathf.Abs(q.x - p.x) + Mathf.Abs(q.y - p.y) < gap) return false;
                foreach (var q in lamps) if (Mathf.Abs(q.x - p.x) + Mathf.Abs(q.y - p.y) < 2) return false;
                return true;
            }
            void Put(Vector2Int p, Vector2 to)
            {
                // sisi jalan yang paling searah dengan 'to'
                Vector2 best = Vector2.zero; float bs = -9f;
                foreach (var d in new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down })
                    if (Road(p.x + d.x, p.y + d.y)) { float s = Vector2.Dot(d, to.normalized); if (s > bs) { bs = s; best = d; } }
                StreetModel.TrafficLight(root, new Vector2(p.x + 0.5f, p.y + 0.5f) + best * 0.18f, best, seed + p.x * 131 + p.y * 17);
                done.Add(p);
            }
            foreach (var d in lv.doors)
            {
                var c = d.Bounds.center; Vector2 al = d.vertical ? Vector2.up : Vector2.right, ac = d.vertical ? Vector2.right : Vector2.up;
                float half = d.cells.Count * 0.5f; int put = 0;
                foreach (var q in new[] { new Vector2(1, 1), new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1) })
                {
                    if (put >= 2) break;
                    var want = c + al * (q.x * half) + ac * (q.y * 3.2f); const float reach = 4.6f; float bd = reach; Vector2Int bp = default; // sisi jalur geser gerbang: digeser ke ujungnya
                    foreach (var p in spots)
                    {
                        var v = new Vector2(p.x + 0.5f, p.y + 0.5f); float dd = (v - want).magnitude;
                        if (dd < bd && Vector2.Dot(v - c, ac) * q.y > 1f && Free(p, 4)) { bd = dd; bp = p; }
                    }
                    if (bd < reach) { Put(bp, c + ac * (q.y * 3.2f) - new Vector2(bp.x + 0.5f, bp.y + 0.5f)); put++; }
                }
            }
            foreach (var p in spots)
            {
                int curbs = (Road(p.x, p.y + 1) ? 1 : 0) + (Road(p.x + 1, p.y) ? 1 : 0) + (Road(p.x, p.y - 1) ? 1 : 0) + (Road(p.x - 1, p.y) ? 1 : 0);
                if (curbs >= 2 && Hf(p.x, p.y, seed + 12) < 0.6f && Free(p, 7)) Put(p, new Vector2(Hf(p.x, p.y, seed + 13) - 0.5f, Hf(p.x, p.y, seed + 14) - 0.5f));
            }
        }

        static void StreetLamp(Transform root, Vector2 pos, float rot, Sprite spr, Sprite glowSpr, float roll)
        {
            // tiang lampu 3D (dulu gambar datar tampak atas yang tampak tergambar di aspal); gambar lama hanya cadangan tampilan 2D
            bool dead = roll > 0.88f; // lampu mati
            var post = StreetModel.LampPost(root, pos, rot, dead);
            var s = Art.MakeSprite("StreetLampFlat", post, spr, Order.Overhead);
            s.transform.position = pos; s.transform.rotation = Quaternion.Euler(0, 0, rot);
            if (dead) s.color = new Color(0.55f, 0.55f, 0.6f);
            post.gameObject.AddComponent<Only3D>().Bind(post.Find("model").GetComponent<Renderer>(), s);
            var head = post.TransformPoint(new Vector3(0, StreetModel.LampHead, 0));
            if (dead) return;
            var l = LightKit.Make("StreetLight", root, Light2D.LightType.Point);
            l.transform.position = head;
            l.color = new Color(1f, 0.72f, 0.4f);
            l.pointLightOuterRadius = 5.2f; l.pointLightInnerRadius = 0.6f; l.falloffIntensity = 0.7f;
            var b = Art.MakeSprite("LampGlare", l.transform, glowSpr, Order.Overhead + 1, Art.Unlit);
            b.color = new Color(1f, 0.8f, 0.5f, 0.55f); b.transform.localScale = Vector3.one * 0.55f;
            if (View.On) { b.transform.localPosition = new Vector3(0f, 0.03f, -(StreetModel.LampTop + 0.25f)); b.transform.localRotation = View.Upright; } // pendar di kepala lampu, bukan di aspal
            var fx = l.gameObject.AddComponent<LampFX>();
            fx.mode = roll > 0.4f ? LampFX.Mode.Horror : LampFX.Mode.Hum; // hampir separuh lampu sekarat (horor)
            fx.a = l; fx.baseA = 0.9f; fx.bulb = b;
        }
    }
    // kedip bergantian merah/biru untuk lampu bar sirine mobil polisi
    public class SirenBlink : MonoBehaviour
    {
        public SpriteRenderer r, b;
        float ph;
        void Awake() { ph = UnityEngine.Random.value * 2f; }
        void Update()
        {
            float t = Mathf.Repeat(Time.time * 2.6f + ph, 1f);
            bool red = t < 0.5f, flash = Mathf.Repeat(t * 2f, 1f) < 0.55f;
            if (r) r.color = new Color(1f, 0.2f, 0.15f, red && flash ? 1f : 0.12f);
            if (b) b.color = new Color(0.25f, 0.4f, 1f, !red && flash ? 1f : 0.12f);
        }
    }
}
