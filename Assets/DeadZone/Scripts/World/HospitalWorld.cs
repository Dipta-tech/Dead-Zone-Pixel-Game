using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Chapter 2: gedung rumah sakit (Resources/Levels/Mission02, tema "hospital", 1 karakter denah = 1 unit).
    // Tiga zona di satu peta: ATAP (helipad, rumah mesin lift), LANTAI 5 (dua koridor, bangsal, ICU, ruang operasi, radiologi,
    // farmasi, gudang, lab, kamar jenazah, isolasi, lift barang) dan LANTAI 4 (ruangan id "4..", listrik padam & gelap gulita,
    // koridor C tertutup reruntuhan, tangga darurat di barat daya). Lift atap -> lobi lift lantai 5; lift barang lantai 5 macet
    // di antara lantai -> pintu lift lantai 4 dibuka paksa (HospitalLift). Tangga darurat lantai 4 turun ke LANTAI 3 (ruangan id "3..",
    // gedung berbentuk L: sayap utara barat-timur + sayap timur yang turun ke selatan lewat koridor tegak, lorong panel listrik &
    // ruang generator di ujungnya). Listrik lantai 3 padam sampai fuse dipasang di panel (HospitalPower), lalu lift ke lantai dasar.
    // Semua bangunan dibuat dari kode: lantai & dinding satu mesh besar dengan bahan DZCar 9/10/11 (pola dihitung per piksel, tetap
    // tajam dari dekat), perabot dari HospitalProps.cs. Collider: tilemap tak terlihat untuk dinding + kotak per perabot.
    public static partial class HospitalWorld
    {
        public const float WallH = 1.8f, TallH = 2.7f, ParapetH = 1.05f, HouseH = 3.3f;
        const float FloorMat = 9f, PaintMat = 10f, ConcreteMat = 11f, LampMat = 3f;
        static Level lv;
        public static Vector2? Exit { get; private set; }  // pintu tangga darurat lantai 4 (akhir chapter 2 untuk sekarang)
        public static Rect RoofRect, FloorRect, Floor4Rect, Floor3Rect, Floor1Rect; // batas kamera tiap zona (termasuk dinding)
        public static Vector2 F1Lift, MainExit;             // lantai dasar: lift tiba di lobi, pintu utama keluar ke jalanan kota
        public static Vector2 F3Stairs, F3Lift, GenPos, FusePos, PanelPos; // lantai 3: tangga tiba, lift ke lantai dasar, generator, fuse, panel
        public static GameObject Mains3;                    // lampu utama lantai 3 (padam sampai listrik dinyalakan)
        public static Vector2 Pad, RoofLift, FloorLift;     // titik turun helikopter, depan lift atap, depan lift lantai 5
        public static Vector2 SvcLift, F4Lift;              // lift barang lantai 5, lift macet lantai 4 (satu sumur lift)
        static readonly HashSet<Vector2Int> shaft = new HashSet<Vector2Int>(); // sel dinding sumur lift: setinggi dinding luar
        static readonly Dictionary<string, Mesh> cache = new Dictionary<string, Mesh>();
        // bidang lantai: tidak menulis kedalaman. Kedalaman DZCar = titik tanah di bawah piksel, jadi lantai sama dalamnya dengan
        // mayat & darah yang tergeletak di atasnya (berkedip), dan bidang kota 30 unit di bawah atap bisa menimpa atap (area hitam).
        static Material flat;
        static Material Flat { get { if (!flat) { flat = new Material(CarModel.Mat) { name = "HospFloor" }; flat.SetFloat("_ZWrite", 0f); } return flat; } }
        static readonly List<Item> items = new List<Item>();
        static readonly List<Gap> gaps = new List<Gap>();
        static readonly HashSet<Vector3Int> skipFace = new HashSet<Vector3Int>(); // (x, y, arah) muka dinding yang dilubangi pintu lift
        static bool[,] keep;
        static string[,] kindAt;
        static System.Random rnd;
        internal static void ResetStatics() { codes.Clear(); lv = null; Exit = null; SvcLift = F4Lift = F3Stairs = F3Lift = GenPos = FusePos = PanelPos = F1Lift = MainExit = Vector2.zero; Mains3 = null; pits.Clear(); cache.Clear(); items.Clear(); gaps.Clear(); skipFace.Clear(); shaft.Clear(); keep = null; kindAt = null; Indoor(false); }

        internal class Item { public string kind, text; public Vector2 pos, size; public float rot; public int seed; public bool solid = true; }
        // celah di dinding mendatar (x0..x1 pada baris y; roomSide = +1 ruangan di utara) atau tegak (vert: baris x0..x1 pada kolom y;
        // diputar 90 derajat sehingga +y lokal = barat, roomSide = +1 ruangan di barat)
        class Gap { public int x0, x1, y; public bool door, vert; public int roomSide; public string sign; public Room room; }

        public static bool InRoof(Vector2 p) => RoofRect.width > 0f && RoofRect.Contains(p);
        public static bool InF4(Vector2 p) => Floor4Rect.width > 0f && Floor4Rect.Contains(p);
        public static Vector2 CineSpot => new Vector2(Floor4Rect.center.x, Floor4Rect.yMin - 9.5f); // ruang kosong antara lantai 4 & 3 (set cutscene lift)
        public static bool InF3(Vector2 p) => Floor3Rect.width > 0f && Floor3Rect.Contains(p);
        static bool F4Room(string id) => id.StartsWith("4");
        static bool F3Room(string id) => id.StartsWith("3");
        public static bool InF1(Vector2 p) => Floor1Rect.width > 0f && Floor1Rect.Contains(p);
        static bool F1Room(string id) => id.StartsWith("1");
        public static Rect ZoneRect(Vector2 p) => InRoof(p) ? RoofRect : InF4(p) ? Floor4Rect : InF3(p) ? Floor3Rect : InF1(p) ? Floor1Rect : FloorRect;
        // peta (MapUI): hanya lantai tempat pemain berada; Rect.zero = bukan level rumah sakit (peta utuh)
        public static Rect MapArea(Vector2 p) => lv != null && lv == Level.I && FloorRect.width > 0f ? ZoneRect(p) : Rect.zero;
        public static bool OnFloor(Rect area, Vector2 p) => area.Contains(p) && ZoneRect(p) == area;
        public static string FloorName(Vector2 p) => InRoof(p) ? "ATAP" : InF4(p) ? "LANTAI 4" : InF3(p) ? "LANTAI 3" : InF1(p) ? "LANTAI 1 - LOBI" : "LANTAI 5";

        // ------------------------------------------------------------ alat
        internal static Color G(int r, int g, int b, float matte = 1f) => new Color(r / 255f, g / 255f, b / 255f, matte);
        internal static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static bool IsWall(int x, int y) => lv.At(x, y) == '#';
        static bool Open(int x, int y) { char c = lv.At(x, y); return c != '#' && c != ' '; }
        static bool Plain(int x, int y) => lv.At(x, y) == '.';
        internal static Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
        static float R01() => (float)rnd.NextDouble();
        static float Rf(float a, float b) => a + (b - a) * R01();

        internal static Mesh Get(string key, Action<MB> make)
        {
            if (cache.TryGetValue(key, out var me) && me) return me;
            var b = new MB(); make(b); CarModel.Weld(b); return cache[key] = StreetModel.Build(b, key);
        }
        internal static Transform Put(Transform root, string name, Mesh me, Vector2 pos, float rot = 0f, bool shadow = true, Material mat = null, int order = Order.Wall + 1)
        {
            var go = new GameObject(name).transform; go.SetParent(root, false); go.position = pos; go.rotation = Quaternion.Euler(0, 0, rot);
            CarModel.Part(go, "model", me, mat ? mat : CarModel.Mat, order);
            if (shadow) CarModel.Part(go, "shadow", me, CarModel.ShadowMat, Order.Blood + 1);
            return go;
        }
        static void Solid(Transform t, Vector2 size)
        {
            t.gameObject.layer = Layers.Wall;
            t.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            var bc = t.gameObject.AddComponent<BoxCollider2D>(); bc.size = size;
        }
        // satu segi empat dengan normal tertentu; uv = (bahan, benih)
        static void Quad(MB b, Vector3 a, Vector3 c, Vector3 d, Vector3 e, Vector3 n, Color col, float mat, float seed)
        {
            int i = b.Add(a, n, col); b.Add(c, n, col); b.Add(d, n, col); b.Add(e, n, col);
            for (int k = i; k < i + 4; k++) b.uv[k] = new Vector2(mat, seed);
            b.Tri(i, i + 1, i + 2); b.Tri(i, i + 2, i + 3);
        }

        static string KindOf(string id) { foreach (var r in lv.data.rooms) if (r.id == id) return r.kind ?? ""; return ""; }
        static string KindAt(int x, int y) { if (x < 0 || y < 0 || x >= lv.W || y >= lv.H) return null; return kindAt[x, y]; }

        // ------------------------------------------------------------ rencana: titik penting, celah pintu, perabot
        public static void Plan(Level level)
        {
            codes.Clear();
            ResetStatics(); lv = level; rnd = new System.Random(5021);
            int W = lv.W, H = lv.H;
            RoofRect = Rect.zero; FloorRect = Rect.zero; Floor4Rect = Rect.zero; Floor3Rect = Rect.zero; Floor1Rect = Rect.zero;
            Rect Grow(Rect a, Rect b) => a.width <= 0f ? b : Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
            foreach (var r in lv.rooms)
            {
                if (KindOf(r.id) == "roof") { RoofRect = r.rect; continue; }
                if (F4Room(r.id)) Floor4Rect = Grow(Floor4Rect, r.rect); else if (F3Room(r.id)) Floor3Rect = Grow(Floor3Rect, r.rect); else if (F1Room(r.id)) Floor1Rect = Grow(Floor1Rect, r.rect); else FloorRect = Grow(FloorRect, r.rect);
            }
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = lv.grid[x, y]; var p = Level.Center(x, y);
                    if (c == 'L') { RoofLift = p; lv.grid[x, y] = '.'; }
                    else if (c == 'l') { FloorLift = p; lv.grid[x, y] = '.'; }
                    else if (c == 'm') { SvcLift = p; lv.grid[x, y] = '.'; }
                    else if (c == 'k') { F4Lift = p; lv.grid[x, y] = '.'; }
                    else if (c == 's' && InF3(p)) { F3Stairs = p; lv.grid[x, y] = '.'; }
                    else if (c == 'n' && InF3(p)) { F3Lift = p; lv.grid[x, y] = '.'; }
                    else if (c == 'G' && InF3(p)) { GenPos = p; lv.grid[x, y] = '.'; }
                    else if (c == 'u' && InF3(p)) { FusePos = p; lv.grid[x, y] = '.'; }
                    else if (c == 'Z' && InF3(p)) { PanelPos = p; lv.grid[x, y] = '.'; }
                    else if (c == 'h' && InF1(p)) { F1Lift = p; lv.grid[x, y] = '.'; }
                    else if (c == 'e' && InF1(p)) { MainExit = p; lv.grid[x, y] = '.'; }
                    else if (c == 'X') { Exit = p; lv.grid[x, y] = '.'; }
                    else if (c == 'P') Pad = p;
                }
            foreach (var m in new[] { RoofLift, FloorLift, SvcLift, F4Lift, F3Lift, F1Lift })
            {   // muka dinding di depan kabin lift dibuang (diganti kusen & kabin dari HospitalLift)
                if (m == Vector2.zero) continue;
                var q = Level.Cell(m);
                if (m != RoofLift && HospitalLift.EastWall(lv, m, out int wx))
                {   // lift di dinding timur (lift barang lantai 5): muka barat dinding dilubangi
                    for (int d = -1; d <= 1; d++) skipFace.Add(new Vector3Int(wx, q.y + d, 2));
                    for (int d = -2; d <= 2; d++) shaft.Add(new Vector2Int(wx, q.y + d));
                    continue;
                }
                int wy = q.y; while (wy < H - 1 && lv.At(q.x, wy) != '#') wy++;
                for (int dx = -1; dx <= 1; dx++) skipFace.Add(new Vector3Int(q.x + dx, wy, 0));
                if (m != RoofLift) for (int dx = -2; dx <= 2; dx++) shaft.Add(new Vector2Int(q.x + dx, wy)); // kusen lift 2,44 lebih tinggi dari dinding dalam 1,8
            }
            foreach (var m in new[] { Exit ?? Vector2.zero, F3Stairs })
            {   // pintu darurat (lantai 4 keluar, lantai 3 tiba; di dinding sisi barat gedung): dinding di sekitar kusen setinggi papan EMERGENCY EXIT
                if (m == Vector2.zero) continue;
                var q = Level.Cell(m);
                if (StairExit.WestWall(lv, m, out int w)) for (int d = -1; d <= 1; d++) shaft.Add(new Vector2Int(w, q.y + d));
                else for (int dx = -1; dx <= 1; dx++) shaft.Add(new Vector2Int(q.x + dx, w));
            }
            kindAt = new string[W, H];
            foreach (var r in lv.rooms)
            {
                string k = KindOf(r.id);
                for (int x = (int)r.interior.xMin; x < (int)r.interior.xMax; x++)
                    for (int y = (int)r.interior.yMin; y < (int)r.interior.yMax; y++) if (Open(x, y)) kindAt[x, y] = k;
            }
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) if (kindAt[x, y] == null && Open(x, y)) kindAt[x, y] = InRoof(Level.Center(x, y)) ? "roof" : "hall";
            FindGaps();
            keep = new bool[W, H];
            foreach (var g in gaps) Keep(g.vert ? new Rect(g.y - 2.5f, g.x0 - 1.5f, 6f, g.x1 - g.x0 + 4f) : new Rect(g.x0 - 1.5f, g.y - 2.5f, g.x1 - g.x0 + 4f, 6f));
            Keep(new Rect(RoofLift.x - 2.5f, RoofLift.y - 2.5f, 5f, 4f)); Keep(new Rect(FloorLift.x - 4.5f, FloorLift.y - 3f, 9f, 6f));
            Keep(new Rect(SvcLift.x - 4.5f, SvcLift.y - 4.5f, 9f, 9f)); Keep(new Rect(F4Lift.x - 4.5f, F4Lift.y - 4.5f, 9f, 9f)); // lift lantai 4 di dinding timur (satu sumur dengan lift barang lantai 5)
            if (F3Lift != Vector2.zero) Keep(new Rect(F3Lift.x - 4.5f, F3Lift.y - 4f, 9f, 7f));
            if (F1Lift != Vector2.zero) Keep(new Rect(F1Lift.x - 4.5f, F1Lift.y - 4f, 9f, 7f));
            if (MainExit != Vector2.zero) Keep(new Rect(MainExit.x - 6f, MainExit.y - 2.5f, 12f, 7f));
            if (PanelPos != Vector2.zero) Keep(new Rect(PanelPos.x - 2.5f, PanelPos.y - 3f, 5f, 4f));
            if (Exit.HasValue) Keep(new Rect(Exit.Value.x - 2.5f, Exit.Value.y - 2f, 5f, 4f));
            if (F3Stairs != Vector2.zero) Keep(new Rect(F3Stairs.x - 2.5f, F3Stairs.y - 2.2f, 5.5f, 4.4f));
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) if ((Level.Center(x, y) - Pad).sqrMagnitude < 8.2f * 8.2f) keep[x, y] = true;
            // celah besar (aula penghubung, lobi, ruang tunggu) juga dijaga supaya jalur tidak tertutup perabot
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                    if (Open(x, y) && ((IsWall(x - 1, y) && IsWall(x + 1, y)) || (IsWall(x, y - 1) && IsWall(x, y + 1)))) Keep(new Rect(x - 1.5f, y - 1.5f, 4f, 4f));
            Furnish();
        }

        static void Keep(Rect r)
        {
            for (int x = Mathf.FloorToInt(r.xMin); x < Mathf.CeilToInt(r.xMax); x++)
                for (int y = Mathf.FloorToInt(r.yMin); y < Mathf.CeilToInt(r.yMax); y++)
                    if (x >= 0 && y >= 0 && x < lv.W && y < lv.H) keep[x, y] = true;
        }

        // celah pintu di dinding mendatar setebal 1: kedua ujungnya dinding yang di atas & bawahnya lantai
        static void FindGaps()
        {
            for (int y = 1; y < lv.H - 1; y++)
                for (int x = 1; x < lv.W - 1; x++)
                {
                    if (!Open(x, y) || !IsWall(x - 1, y)) continue;
                    int x1 = x; while (x1 + 1 < lv.W && Open(x1 + 1, y)) x1++;
                    bool ok = IsWall(x1 + 1, y) && x1 - x < 9 && Open(x - 1, y - 1) && Open(x - 1, y + 1) && Open(x1 + 1, y - 1) && Open(x1 + 1, y + 1);
                    for (int i = x; i <= x1 && ok; i++) ok = Open(i, y - 1) && Open(i, y + 1);
                    if (ok)
                    {
                        var g = new Gap { x0 = x, x1 = x1, y = y, door = x1 - x <= 4 };
                        string up = KindAt(x, y + 1);
                        g.roomSide = up == "hall" || up == "hallv" || up == "vhall" || up == "elec" ? -1 : 1;
                        var room = lv.RoomAt(new Vector2(x + 0.5f, y + 0.5f + g.roomSide * 2f));
                        g.sign = room != null ? Short(room.name) : null; g.room = room;
                        gaps.Add(g);
                    }
                    x = x1;
                }
            // celah di dinding tegak (koridor tegak sayap timur lantai 3)
            for (int x = 1; x < lv.W - 1; x++)
                for (int y = 1; y < lv.H - 1; y++)
                {
                    if (!Open(x, y) || !IsWall(x, y - 1)) continue;
                    int y1 = y; while (y1 + 1 < lv.H && Open(x, y1 + 1)) y1++;
                    bool ok = IsWall(x, y1 + 1) && y1 - y < 9 && Open(x - 1, y - 1) && Open(x + 1, y - 1) && Open(x - 1, y1 + 1) && Open(x + 1, y1 + 1);
                    for (int i = y; i <= y1 && ok; i++) ok = Open(x - 1, i) && Open(x + 1, i);
                    if (ok)
                    {
                        string west = KindAt(x - 1, y);
                        gaps.Add(new Gap { vert = true, x0 = y, x1 = y1, y = x, door = y1 - y <= 4, roomSide = west == "hall" || west == "hallv" || west == "vhall" ? -1 : 1 });
                    }
                    y = y1;
                }
        }

        internal static IEnumerable<Vector2> BrokenBreakers() { foreach (var it in items) if (it.kind == "breaker" && it.text == "x") yield return it.pos; }

        static string Short(string n) => n.Replace("RUANG RAWAT", "R RAWAT").Replace("RUANG ", "R ").Replace("LABORATORIUM", "LAB").Replace("GUDANG MEDIS", "GUDANG").Replace("KEPALA PERAWAT", "K PERAWAT");

        // ------------------------------------------------------------ bangun: collider, lantai, dinding, pintu, perabot
        public static void Build(Level level, Transform gridT)
        {
            lv = level;
            var wallTM = Level.NewTilemap(gridT, "HospitalWalls", Order.Wall, true);
            var tile = Level.T(Art.Frame("walls", 0), true);
            for (int x = 0; x < lv.W; x++) for (int y = 0; y < lv.H; y++) if (lv.grid[x, y] == '#') wallTM.SetTile(new Vector3Int(x, y, 0), tile);
            wallTM.GetComponent<TilemapRenderer>().enabled = false; // dinding terlihat = mesh 3D

            var root = new GameObject("Hospital").transform; root.SetParent(lv.transform, false);
            root.gameObject.AddComponent<HospitalZone>();
            Floors(root);
            Walls(root);
            Casters(root);
            Doors(root);
            Markings(root);
            CityBelow(root);
            BuildItems(root);
            HospitalLift.Create(root, RoofLift, LiftKind.Roof);
            HospitalLift.Create(root, FloorLift, LiftKind.Floor);
            if (SvcLift != Vector2.zero) HospitalLift.Create(root, SvcLift, LiftKind.Service);
            if (F4Lift != Vector2.zero) HospitalLift.Create(root, F4Lift, LiftKind.Broken);
            if (F3Lift != Vector2.zero) HospitalLift.Create(root, F3Lift, LiftKind.Ground);
            if (F1Lift != Vector2.zero) HospitalLift.Create(root, F1Lift, LiftKind.Lobby);
            if (MainExit != Vector2.zero) HospitalExit.Create(root, MainExit);
            if (PanelPos != Vector2.zero && FusePos != Vector2.zero) HospitalPower.Create(root);
            if (Exit.HasValue) StairExit.Create(root, Exit.Value);
            if (F3Stairs != Vector2.zero) StairExit.ArrivalDoor(root, F3Stairs);
            RoofScars.Place(root); // bekas hantaman rudal helikopter di atap
        }

        // ---- lantai: ubin vinil (dalam) dan beton (atap); warna per jenis ruangan
        static Color FloorCol(string k)
        {
            switch (k)
            {
                case "ward": case "iso": return G(166, 176, 178);
                case "icu": return G(168, 180, 174);
                case "or": return G(118, 152, 142);
                case "radio": return G(152, 156, 166);
                case "morgue": return G(146, 150, 150);
                case "stairs": case "svc": return G(132, 130, 124);
                case "elec": case "gen": return G(118, 120, 118);
                case "tech": return G(150, 148, 140);
                case "roof": return G(150, 146, 138);
                case "pharm": case "store": case "lab": case "staff": return G(172, 168, 156);
                default: return G(182, 174, 158); // koridor, lobi, ruang tunggu: teraso krem
            }
        }

        static bool InPit(int x, int y) { var c = new Vector2(x + 0.5f, y + 0.5f); foreach (var p in pits) if (p.Contains(c)) return true; return false; }
        static void Floors(Transform root)
        {
            var b = new MB(); var roof = new MB();
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    if (!Open(x, y) || InPit(x, y)) continue;
                    string k = kindAt[x, y]; int x1 = x;
                    while (x1 + 1 < lv.W && Open(x1 + 1, y) && !InPit(x1 + 1, y) && kindAt[x1 + 1, y] == k) x1++;
                    bool r = k == "roof"; var c = FloorCol(k);
                    Quad(r ? roof : b, P(x, y, 0), P(x1 + 1, y, 0), P(x1 + 1, y + 1, 0), P(x, y + 1, 0), Vector3.back, c, r ? ConcreteMat : FloorMat, k.Length * 7 + 3);
                    x = x1;
                }
            Put(root, "Floor5", StreetModel.Build(b, "HospFloor"), Vector2.zero, 0f, false, Flat, Order.Floor);
            Put(root, "RoofDeck", StreetModel.Build(roof, "HospRoofDeck"), Vector2.zero, 0f, false, Flat, Order.Floor);
        }

        // ---- dinding: muka per sel yang menghadap lantai, pita warna (plint, cat bawah, bumper troli, cat atas), tutup atas gelap
        static Color Lower(string k)
        {
            switch (k)
            {
                case "ward": case "iso": return G(150, 176, 190);
                case "icu": return G(146, 184, 178);
                case "or": return G(118, 166, 150);
                case "morgue": return G(186, 190, 188);
                case "radio": return G(160, 162, 178);
                case "stairs": case "svc": return G(134, 132, 126);
                case "elec": case "gen": return G(120, 126, 124);
                case "tech": return G(150, 160, 150);
                case "lobby": case "wait": return G(176, 156, 124);
                case "roof": return G(150, 146, 138);
                case "pharm": case "store": case "lab": case "staff": return G(166, 178, 168);
                default: return G(144, 170, 152);
            }
        }
        static bool Railed(string k) => k == "hall" || k == "hallv" || k == "vhall" || k == "lobby" || k == "wait";

        static float HeightAt(int x, int y)
        {
            var p = Level.Center(x, y);
            if (InRoof(p))
            {   // rumah mesin lift = blok dinding yang tidak menempel tepi atap
                bool edge = x <= RoofRect.xMin || x >= RoofRect.xMax - 1 || y <= RoofRect.yMin || y >= RoofRect.yMax - 1;
                return edge ? ParapetH : HouseH;
            }
            if (shaft.Contains(new Vector2Int(x, y))) return TallH;
            return y >= ZoneRect(p).yMax - 1 ? TallH : WallH; // dinding luar utara lebih tinggi (di belakangnya langit)
        }

        static void Walls(Transform root)
        {
            var b = new MB(); var rf = new MB();
            int[] dx = { 0, 0, -1, 1 }, dy = { -1, 1, 0, 0 };
            for (int x = 0; x < lv.W; x++)
                for (int y = 0; y < lv.H; y++)
                {
                    if (!IsWall(x, y)) continue;
                    bool roof = InRoof(Level.Center(x, y)); var m = roof ? rf : b; float h = HeightAt(x, y);
                    for (int d = 0; d < 4; d++)
                    {
                        int nx = x + dx[d], ny = y + dy[d];
                        Vector3 n = new Vector3(dx[d], dy[d], 0);
                        Vector2 a0, a1; // ujung muka (dilihat dari luar: kiri -> kanan)
                        if (d == 0) { a0 = new Vector2(x, y); a1 = new Vector2(x + 1, y); }
                        else if (d == 1) { a0 = new Vector2(x + 1, y + 1); a1 = new Vector2(x, y + 1); }
                        else if (d == 2) { a0 = new Vector2(x, y + 1); a1 = new Vector2(x, y); }
                        else { a0 = new Vector2(x + 1, y); a1 = new Vector2(x + 1, y + 1); }
                        if (IsWall(nx, ny))
                        {   // sisi dinding yang lebih tinggi dari tetangganya (sumur lift): tutup celah di atas dinding tetangga
                            if (roof || (d < 2 && !shaft.Contains(new Vector2Int(x, y)))) continue; float nh = HeightAt(nx, ny); if (nh >= h - 0.01f) continue;
                            Band(m, a0, a1, n, nh, h, G(196, 194, 186), PaintMat, 3f); continue;
                        }
                        if (skipFace.Contains(new Vector3Int(x, y, d))) continue;
                        string k = Open(nx, ny) ? KindAt(nx, ny) : null;
                        float seed = (x * 7 + y * 13 + d * 5) % 59;
                        if (k == null) { Band(m, a0, a1, n, 0f, h, G(116, 114, 108), PaintMat, 1f); continue; } // muka luar gedung: beton polos
                        if (roof) { Band(m, a0, a1, n, 0f, h, Lower("roof"), PaintMat, 1f); continue; }
                        bool window = d == 0 && y >= ZoneRect(Level.Center(x, y)).yMax - 1 && k != "lobby" && k != "stairs" && k != "svc" && k != "elec" && k != "gen" && x % 3 != 1 && !shaft.Contains(new Vector2Int(x, y));
                        WallFace(m, a0, a1, n, k, h, seed, window);
                    }
                    // tutup atas: potongan dinding gelap dengan bibir sedikit lebih terang
                    float hc = h; var cap = roof && h < 2f ? G(132, 128, 120) : G(50, 50, 53);
                    Quad(m, P(x, y, hc), P(x + 1, y, hc), P(x + 1, y + 1, hc), P(x, y + 1, hc), Vector3.back, cap, 0f, 0f);
                }
            Put(root, "Walls", StreetModel.Build(b, "HospWalls"), Vector2.zero, 0f, false, CarModel.HoleMat, Order.Wall + 1);
            Put(root, "RoofWalls", StreetModel.Build(rf, "HospRoofWalls"), Vector2.zero, 0f, false, CarModel.HoleMat, Order.Wall + 1);
            Railing(root);
        }

        static void Band(MB m, Vector2 a0, Vector2 a1, Vector3 n, float h0, float h1, Color c, float mat, float seed, float off = 0f)
        {
            var o = (Vector2)n * off;
            Quad(m, P(a0.x + o.x, a0.y + o.y, h0), P(a1.x + o.x, a1.y + o.y, h0), P(a1.x + o.x, a1.y + o.y, h1), P(a0.x + o.x, a0.y + o.y, h1), n, c, mat, seed);
        }

        static void WallFace(MB m, Vector2 a0, Vector2 a1, Vector3 n, string k, float h, float seed, bool window)
        {
            var low = Lower(k); var up = k == "or" || k == "morgue" ? low : k == "stairs" || k == "svc" || k == "elec" || k == "gen" ? G(150, 148, 140) : G(214, 212, 204);
            var skirt = Color.Lerp(low, G(40, 46, 44), 0.6f);
            Band(m, a0, a1, n, 0f, 0.11f, skirt, PaintMat, seed, 0.012f);
            Quad(m, P(a0.x + n.x * 0.012f, a0.y + n.y * 0.012f, 0.11f), P(a1.x + n.x * 0.012f, a1.y + n.y * 0.012f, 0.11f), P(a1.x, a1.y, 0.11f), P(a0.x, a0.y, 0.11f), Vector3.back, skirt, PaintMat, seed);
            if (Railed(k))
            {
                Band(m, a0, a1, n, 0.11f, 0.80f, low, PaintMat, seed);
                var rail = G(190, 180, 160); var rd = Color.Lerp(rail, G(60, 54, 46), 0.45f);
                Band(m, a0, a1, n, 0.80f, 0.94f, rail, 0f, 0f, 0.055f);                                  // bumper troli
                Quad(m, P(a0.x, a0.y, 0.94f), P(a1.x, a1.y, 0.94f), P(a1.x + n.x * 0.055f, a1.y + n.y * 0.055f, 0.94f), P(a0.x + n.x * 0.055f, a0.y + n.y * 0.055f, 0.94f), Vector3.back, rail, 0f, 0f);
                Quad(m, P(a0.x + n.x * 0.055f, a0.y + n.y * 0.055f, 0.80f), P(a1.x + n.x * 0.055f, a1.y + n.y * 0.055f, 0.80f), P(a1.x, a1.y, 0.80f), P(a0.x, a0.y, 0.80f), Vector3.forward, rd, 0f, 0f);
                Band(m, a0, a1, n, 0.94f, h, up, PaintMat, seed);
                return;
            }
            if (!window) { Band(m, a0, a1, n, 0.11f, 0.86f, low, PaintMat, seed); Band(m, a0, a1, n, 0.86f, 0.90f, Color.Lerp(low, up, 0.5f) * 0.8f, PaintMat, seed); Band(m, a0, a1, n, 0.90f, h, up, PaintMat, seed); return; }
            // jendela kamar ke luar: kusen aluminium, kaca malam kebiruan, cahaya kota di kejauhan, kerai sebagian
            Band(m, a0, a1, n, 0.11f, 0.78f, low, PaintMat, seed);
            var alu = G(150, 154, 158, 0.4f); var glass = G(26, 36, 58, 0.55f);
            Band(m, a0, a1, n, 0.78f, 0.84f, alu, 0f, 0f, 0.07f);
            Quad(m, P(a0.x, a0.y, 0.84f), P(a1.x, a1.y, 0.84f), P(a1.x + n.x * 0.07f, a1.y + n.y * 0.07f, 0.84f), P(a0.x + n.x * 0.07f, a0.y + n.y * 0.07f, 0.84f), Vector3.back, alu, 0f, 0f);
            Band(m, a0, a1, n, 0.84f, 2.18f, glass, LampMat, 0f, -0.02f);
            var t = (a1 - a0).normalized; var sd = (Vector2)n;
            for (int i = 0; i < 4; i++)
            {   // lampu kota (titik hangat & dingin) di balik kaca
                float u = (Mathf.Sin(a0.x * 17.3f + a0.y * 5.1f + i * 3.7f) * 0.5f + 0.5f) * 0.8f + 0.1f, v = 0.95f + (Mathf.Sin(a0.x * 9.1f + i * 1.9f) * 0.5f + 0.5f) * 0.5f;
                var q = a0 + t * u - sd * 0.01f; var lc = i % 2 == 0 ? G(255, 196, 120, 1f) : G(170, 200, 255, 0.8f); float s = 0.018f + 0.012f * (i % 3);
                Quad(m, P(q.x - t.x * s, q.y - t.y * s, v - s), P(q.x + t.x * s, q.y + t.y * s, v - s), P(q.x + t.x * s, q.y + t.y * s, v + s), P(q.x - t.x * s, q.y - t.y * s, v + s), n, lc, LampMat, 0f);
            }
            foreach (float e in new[] { 0.03f, 0.97f })
            {   // tiang kusen
                var c = a0 + t * e;
                CarBox(m, new Vector3(c.x + sd.x * 0.03f, c.y + sd.y * 0.03f, -1.51f), new Vector3(Mathf.Abs(t.x) * 0.06f + Mathf.Abs(sd.x) * 0.07f, Mathf.Abs(t.y) * 0.06f + Mathf.Abs(sd.y) * 0.07f, 1.34f), alu);
            }
            if (Mathf.Sin(a0.x * 3.7f + a0.y) > -0.2f)
            {   // kerai: bilah mendatar, sebagian miring/jatuh
                bool broke = Mathf.Sin(a0.x * 7.9f) > 0.55f;
                for (int i = 0; i < 14; i++)
                {
                    float hh = 2.12f - i * 0.085f; if (hh < 1.0f + (broke ? 0.5f : 0f)) break;
                    float tilt = broke && i > 8 ? (i - 8) * 0.04f : 0f;
                    var c0 = a0 + t * (0.04f + tilt) + sd * 0.05f; var c1 = a1 - t * 0.04f + sd * 0.05f;
                    Quad(m, P(c0.x, c0.y, hh), P(c1.x, c1.y, hh - tilt * 0.6f), P(c1.x + sd.x * 0.035f, c1.y + sd.y * 0.035f, hh - 0.045f - tilt * 0.6f), P(c0.x + sd.x * 0.035f, c0.y + sd.y * 0.035f, hh - 0.045f), n, G(196, 196, 190), 0f, 0f);
                }
            }
            Band(m, a0, a1, n, 2.18f, h, G(214, 212, 204), PaintMat, seed);
        }
        static void CarBox(MB m, Vector3 c, Vector3 s, Color col) => CarModel.Box(m, c, s, col);

        // pagar besi di atas tembok pembatas atap
        static void Railing(Transform root)
        {
            var b = new MB(); var steel = G(70, 74, 78, 0.45f);
            var r = RoofRect; float h = ParapetH;
            Vector2[] cs = { new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), new Vector2(r.xMax - 0.5f, r.yMin + 0.5f), new Vector2(r.xMax - 0.5f, r.yMax - 0.5f), new Vector2(r.xMin + 0.5f, r.yMax - 0.5f) };
            for (int i = 0; i < 4; i++)
            {
                var a = cs[i]; var e = cs[(i + 1) % 4]; float len = Vector2.Distance(a, e); int n = Mathf.Max(1, Mathf.RoundToInt(len / 2.2f));
                CarModel.Cyl(b, P(a.x, a.y, h + 0.62f), P(e.x, e.y, h + 0.62f), 0.035f, 0.035f, steel, 6);
                CarModel.Cyl(b, P(a.x, a.y, h + 0.30f), P(e.x, e.y, h + 0.30f), 0.025f, 0.025f, steel, 6);
                for (int k = 0; k <= n; k++) { var q = Vector2.Lerp(a, e, k / (float)n); CarModel.Cyl(b, P(q.x, q.y, h), P(q.x, q.y, h + 0.64f), 0.03f, 0.03f, steel, 6); }
            }
            CampModel.Worn(b, 17, steel);
            Put(root, "RoofRailing", StreetModel.Build(b, "HospRail"), Vector2.zero, 0f, true);
        }

        // penghalang cahaya: senter & lampu tidak tembus dinding (deret dinding mendatar & tegak digabung)
        static void Casters(Transform root)
        {
            var done = new bool[lv.W, lv.H];
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    if (!IsWall(x, y) || done[x, y]) continue;
                    int x1 = x; while (x1 + 1 < lv.W && IsWall(x1 + 1, y) && !done[x1 + 1, y]) x1++;
                    if (x1 > x) { for (int i = x; i <= x1; i++) done[i, y] = true; ShadowKit.Rect(root, new Rect(x, y, x1 - x + 1, 1)); continue; }
                    int y1 = y; while (y1 + 1 < lv.H && IsWall(x, y1 + 1) && !done[x, y1 + 1] && !IsWall(x - 1, y1 + 1) && !IsWall(x + 1, y1 + 1)) y1++;
                    for (int j = y; j <= y1; j++) done[x, j] = true;
                    ShadowKit.Rect(root, new Rect(x, y, 1, y1 - y + 1));
                }
        }

        // ---- pintu: kusen di kedua sisi celah, daun pintu terbuka (sebagian rusak), papan nama gantung di sisi koridor
        static void Doors(Transform root)
        {
            int i = 0;
            foreach (var g in gaps)
            {
                i++;
                float w = g.x1 - g.x0 + 1, cx = g.x0 + w * 0.5f; var face = g.vert ? new Vector2(g.y + 0.5f, cx) : new Vector2(cx, g.y + 0.5f);
                float br = g.vert ? 90f : 0f; Vector2 At(float lx, float ly) => face + Rot(new Vector2(lx, ly), br); // lokal (sepanjang celah, tegak lurus) -> dunia
                Put(root, "DoorFrame", Get("DoorFrame" + w, b => DoorFrame(b, w)), face, br, false);
                if (g.door)
                {
                    int sd = g.roomSide; bool dbl = w >= 3;
                    float leaf = dbl ? w * 0.5f - 0.06f : w - 0.12f;
                    for (int s = 0; s < (dbl ? 2 : 1); s++)
                    {
                        int side = dbl ? (s == 0 ? -1 : 1) : -1;
                        float hinge = cx + side * (w * 0.5f - 0.06f);
                        float open = (78f + 22f * Mathf.Sin(i * 3.1f + s)) * (i % 5 == 3 && s == 1 ? 0.45f : 1f); // derajat terbuka ke dalam ruangan
                        // daun berengsel di ujung celah, berputar dari bidang dinding ke dalam ruangan
                        float a0 = side < 0 ? 0f : 180f; float a = a0 + (side < 0 ? sd * open : -sd * open);
                        Put(root, "DoorLeaf", Get("DoorLeaf" + leaf.ToString("0.00") + (i % 3), b => DoorLeaf(b, leaf, i % 3)), At(hinge - cx, sd * 0.5f), a + br, true);
                    }
                }
                if (g.door && !g.vert && g.room != null && !g.sign.StartsWith("TANGGA") && !g.sign.StartsWith("LIFT") && KindOf(g.room.id) != "hall")
                {   // papan nama ruangan & lampu panggil perawat di sisi koridor, hand rub di dinding seberang engsel
                    if (g.roomSide > 0)
                    {
                        string code = RoomCode(g.room), nm = PlateName(g.room.name);
                        Put(root, "RoomPlate", Get("RoomPlate" + code + nm, b => RoomPlate(b, code, nm)), new Vector2(g.x1 + 1.46f, g.y), 0f, false);
                        if (KindOf(g.room.id) == "ward" || KindOf(g.room.id) == "icu" || KindOf(g.room.id) == "iso") Put(root, "CallLamp", Get("CallLamp" + (i % 4 == 1 ? 1 : 0), b => CallLamp(b, i % 4 == 1)), new Vector2(cx, g.y), 0f, false);
                        Put(root, "HandRub", Get("HandRub", HandRub), new Vector2(g.x0 - 0.42f, g.y), 0f, false);
                    }
                    else Put(root, "HandRub", Get("HandRub", HandRub), new Vector2(g.x1 + 1.42f, g.y), 0f, false);
                }
                if (g.sign != null && !g.vert) Put(root, "Sign " + g.sign, Get("HangSign" + g.sign, b => HangSign(b, g.sign, g.sign.StartsWith("TANGGA") || g.sign.StartsWith("LIFT"))), new Vector2(cx, g.y + 0.5f - g.roomSide * 0.95f), 0f, false);
            }
            // papan arah di koridor: lift & lift barang (lantai 5) / lift & tangga darurat (lantai 4)
            foreach (var r in lv.rooms)
            {
                if (KindOf(r.id) != "hall") continue;
                bool f4 = F4Room(r.id), f3 = F3Room(r.id); float tx = f3 ? GenPos.x : f4 ? (Exit.HasValue ? Exit.Value.x : 0f) : SvcLift.x; string to = f3 ? "GENERATOR" : f4 ? "TANGGA" : "LIFT BARANG";
                for (float x = r.interior.xMin + 12f; x < r.interior.xMax - 8f; x += 26f)
                {
                    bool east = tx > x;
                    Put(root, "WaySign", Get("WaySign" + (east ? 1 : 0) + to, b => WaySign(b, east, to)), new Vector2(x, r.interior.center.y + 0.6f), 0f, false);
                }
            }
        }

        // nomor ruangan: angka dari namanya (RUANG RAWAT 501 -> 501) atau lantai + urutan (5.07)
        static readonly Dictionary<Room, string> codes = new Dictionary<Room, string>();
        static string RoomCode(Room r)
        {
            if (codes.TryGetValue(r, out var c)) return c;
            string digits = ""; foreach (char ch in r.name) if (char.IsDigit(ch)) digits += ch;
            char fl = char.IsDigit(r.id[0]) ? r.id[0] : '5'; int n = 1; foreach (var k in codes.Keys) if ((char.IsDigit(k.id[0]) ? k.id[0] : '5') == fl) n++;
            c = digits.Length >= 3 ? digits : fl + "." + n.ToString("00"); codes[r] = c; return c;
        }
        static string PlateName(string n)
        {
            n = n.Replace("RUANG RAWAT", "RAWAT INAP").Replace("RUANG ", "").Trim();
            var s = new System.Text.StringBuilder(); foreach (char ch in n) if (!char.IsDigit(ch)) s.Append(ch); return s.ToString().Trim();
        }
        // papan nama di dinding (menghadap -y): pelat biru tua, pita atas putih, nomor besar, nama kecil, lampu status
        static void RoomPlate(MB b, string code, string name)
        {
            var navy = G(28, 56, 96, 0.3f); var white = G(240, 240, 236);
            CarModel.Box(b, P(0f, -0.008f, 1.55f), new Vector3(0.46f, 0.016f, 0.3f), navy);
            CarModel.Box(b, P(0f, -0.017f, 1.685f), new Vector3(0.46f, 0.004f, 0.03f), G(70, 170, 150));
            CarModel.Text(b, code, P(-0.03f, -0.02f, 1.6f), Vector3.right, Vector3.back, 0.022f, white);
            float px = Mathf.Min(0.0085f, 0.42f / Mathf.Max(1f, SignFont.Width(name)));
            CarModel.Text(b, name, P(0f, -0.02f, 1.47f), Vector3.right, Vector3.back, px, G(200, 214, 230));
            CarModel.Box(b, P(0.19f, -0.02f, 1.6f), new Vector3(0.03f, 0.006f, 0.03f), G(60, 220, 110, 1f), LampMat);
            CarModel.Box(b, P(0f, -0.004f, 1.55f), new Vector3(0.48f, 0.008f, 0.32f), G(160, 164, 170, 0.3f));       // bingkai
        }
        // lampu panggil perawat di atas pintu kamar rawat (sebagian masih menyala merah)
        static void CallLamp(MB b, bool on)
        {
            CarModel.Box(b, P(0f, -0.03f, 2.18f), new Vector3(0.16f, 0.06f, 0.07f), G(226, 226, 220));
            CarModel.Box(b, P(0f, -0.062f, 2.18f), new Vector3(0.12f, 0.006f, 0.05f), on ? G(255, 50, 40, 1f) : G(120, 40, 36), on ? LampMat : 0f);
        }
        // dispenser hand rub di dinding: badan putih, jendela isi biru, tuas tekan abu-abu, nampan tetes, stiker
        static void HandRub(MB b)
        {
            CarModel.Box(b, P(0f, -0.05f, 1.22f), new Vector3(0.12f, 0.1f, 0.24f), G(236, 236, 232));
            CarModel.Box(b, P(0f, -0.101f, 1.26f), new Vector3(0.07f, 0.004f, 0.08f), G(90, 160, 220, 0.6f), LampMat);
            CarModel.Box(b, P(0f, -0.09f, 1.15f), new Vector3(0.09f, 0.03f, 0.05f), G(130, 134, 140));
            CarModel.Box(b, P(0f, -0.05f, 1.06f), new Vector3(0.1f, 0.08f, 0.015f), G(200, 200, 196));
            CarModel.Box(b, P(0f, -0.004f, 1.43f), new Vector3(0.16f, 0.008f, 0.1f), G(46, 120, 200));
            CarModel.Text(b, "HAND RUB", P(0f, -0.01f, 1.43f), Vector3.right, Vector3.back, 0.0042f, G(240, 240, 236));
        }

        static void DoorFrame(MB b, float w)
        {
            var fr = G(176, 178, 176, 0.5f);
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (w * 0.5f + 0.02f);
                CarModel.Box(b, P(x, 0f, WallH * 0.5f), new Vector3(0.12f, 1.12f, WallH - 0.02f), fr);
                CarModel.Box(b, P(x - s * 0.03f, -0.57f, 0.06f), new Vector3(0.16f, 0.04f, 0.12f), G(60, 62, 64));
            }
            CampModel.Worn(b, 41, fr);
        }

        static void DoorLeaf(MB b, float len, int v)
        {
            // daun pintu: bidang di sumbu x dari engsel (x = 0) sampai len, tebal 0,05; jendela intip, pelat tendang, gagang
            var face = v == 1 ? G(170, 150, 118) : G(200, 202, 196); var kick = G(150, 154, 160, 0.3f);
            CarModel.Box(b, P(len * 0.5f, 0f, 0.88f), new Vector3(len, 0.05f, 1.70f), face);
            CarModel.Box(b, P(len * 0.5f, 0f, 0.13f), new Vector3(len - 0.04f, 0.065f, 0.22f), kick);
            CarModel.Box(b, P(len * 0.5f, 0f, 1.30f), new Vector3(Mathf.Min(0.32f, len * 0.4f), 0.06f, 0.42f), G(24, 32, 46, 0.5f), LampMat);
            CarModel.Box(b, P(len - 0.10f, 0f, 0.95f), new Vector3(0.05f, 0.12f, 0.24f), G(160, 162, 166, 0.25f));
            if (v == 2) { CarModel.Box(b, P(len * 0.35f, 0.035f, 0.6f), new Vector3(0.25f, 0.01f, 0.5f), G(110, 14, 14)); } // bekas tangan berdarah
            CampModel.Worn(b, 23 + v, face, kick);
        }

        static void HangSign(MB b, string text, bool exit)
        {
            float w = Mathf.Max(1.1f, SignFont.Width(text) * 0.040f + 0.35f), h0 = 2.06f, h1 = 2.38f;
            var plate = exit ? G(16, 118, 64) : G(26, 52, 98); var white = G(240, 240, 236);
            CarModel.Box(b, P(0f, 0f, (h0 + h1) * 0.5f), new Vector3(w, 0.05f, h1 - h0), plate);
            foreach (int s in new[] { -1, 1 }) CarModel.Cyl(b, P(s * (w * 0.5f - 0.1f), 0f, h1), P(s * (w * 0.5f - 0.1f), 0f, 2.95f), 0.012f, 0.012f, G(90, 92, 96, 0.4f), 4);
            CarModel.Text(b, text, P(0f, -0.03f, (h0 + h1) * 0.5f), Vector3.right, Vector3.back, 0.040f, white, exit ? LampMat : 0f);
        }

        static void WaySign(MB b, bool east, string to)
        {
            const float h0 = 2.06f, h1 = 2.42f; float w = 2.6f; var plate = G(30, 56, 104); var green = G(18, 124, 66); var white = G(240, 240, 236);
            CarModel.Box(b, P(0f, 0f, (h0 + h1) * 0.5f), new Vector3(w, 0.05f, h1 - h0), plate);
            CarModel.Box(b, P(east ? 0.62f : -0.62f, -0.028f, (h0 + h1) * 0.5f), new Vector3(1.3f, 0.01f, h1 - h0 - 0.04f), green);
            CarModel.Text(b, "LIFT", P(east ? -0.78f : 0.78f, -0.035f, (h0 + h1) * 0.5f), Vector3.right, Vector3.back, 0.034f, white);
            float ts = Mathf.Min(0.030f, 1.0f / Mathf.Max(1f, SignFont.Width(to)));
            CarModel.Text(b, to, P(east ? 0.52f : -0.72f, -0.035f, (h0 + h1) * 0.5f), Vector3.right, Vector3.back, ts, white, LampMat);
            Arrow(b, new Vector2(east ? 1.12f : -1.12f, -0.035f), (h0 + h1) * 0.5f, east ? 1 : -1, white);
            Arrow(b, new Vector2(east ? -1.12f : 1.12f, -0.035f), (h0 + h1) * 0.5f, east ? -1 : 1, white);
            foreach (int s in new[] { -1, 1 }) CarModel.Cyl(b, P(s * (w * 0.5f - 0.1f), 0f, h1), P(s * (w * 0.5f - 0.1f), 0f, 2.95f), 0.012f, 0.012f, G(90, 92, 96, 0.4f), 4);
        }
        static void Arrow(MB b, Vector2 c, float h, int dir, Color col)
        {
            int i = b.Add(P(c.x + dir * 0.10f, c.y, h), Vector3.down, col); b.Add(P(c.x - dir * 0.05f, c.y, h + 0.09f), Vector3.down, col); b.Add(P(c.x - dir * 0.05f, c.y, h - 0.09f), Vector3.down, col);
            b.Tri(i, i + 1, i + 2);
        }

        // ---- marka lantai: garis penunjuk arah di koridor, tulisan, dan helipad di atap
        static void Markings(Transform root)
        {
            var b = new MB();
            foreach (var r in lv.rooms)
            {
                if (KindOf(r.id) != "hall") continue;
                float y0 = r.interior.center.y;
                foreach (var (dy, col) in new[] { (-0.9f, G(46, 142, 92)), (-0.62f, G(52, 104, 170)) })
                    Quad(b, P(r.interior.xMin + 0.5f, y0 + dy, 0.004f), P(r.interior.xMax - 0.5f, y0 + dy, 0.004f), P(r.interior.xMax - 0.5f, y0 + dy + 0.14f, 0.004f), P(r.interior.xMin + 0.5f, y0 + dy + 0.14f, 0.004f), Vector3.back, col, FloorMat, 9f);
            }
            var floorText = G(46, 142, 92);
            int t0 = b.v.Count;
            CarModel.Text(b, "LIFT BARANG", P(FloorLift.x + 9f, FloorLift.y - 11.6f, 0.005f), Vector3.right, Vector3.up, 0.075f, floorText);
            CarModel.Text(b, "LIFT", P(FloorLift.x - 7f, FloorLift.y - 11.6f, 0.005f), Vector3.right, Vector3.up, 0.075f, G(52, 104, 170));
            if (MainExit != Vector2.zero) CarModel.Text(b, "PINTU KELUAR", P(MainExit.x, MainExit.y + 5.5f, 0.005f), Vector3.right, Vector3.up, 0.075f, floorText);
            if (F3Stairs != Vector2.zero) CarModel.Text(b, "GENERATOR", P(F3Stairs.x + 18f, F3Stairs.y - 6.2f, 0.005f), Vector3.right, Vector3.up, 0.075f, G(200, 150, 30));
            foreach (var r in lv.rooms)
            {   // lorong panel listrik: garis peringatan kuning-hitam di kedua sisi
                if (KindOf(r.id) != "elec") continue;
                foreach (float yy in new[] { r.interior.yMin + 0.9f, r.interior.yMax - 1.2f })
                    for (float x = r.interior.xMin + 0.3f; x < r.interior.xMax - 0.6f; x += 0.6f)
                    {
                        Quad(b, P(x, yy, 0.004f), P(x + 0.3f, yy, 0.004f), P(x + 0.6f, yy + 0.3f, 0.004f), P(x + 0.3f, yy + 0.3f, 0.004f), Vector3.back, G(220, 176, 30), FloorMat, 9f);
                        Quad(b, P(x + 0.3f, yy, 0.004f), P(x + 0.6f, yy, 0.004f), P(x + 0.9f, yy + 0.3f, 0.004f), P(x + 0.6f, yy + 0.3f, 0.004f), Vector3.back, G(26, 26, 26), FloorMat, 9f);
                    }
            }
            if (F4Lift != Vector2.zero) CarModel.Text(b, "TANGGA DARURAT", P(F4Lift.x - 18f, F4Lift.y - 11.6f, 0.005f), Vector3.right, Vector3.up, 0.075f, floorText);
            for (int i = t0; i < b.uv.Count; i++) b.uv[i] = new Vector2(FloorMat, 9f);
            // helipad: lingkaran kuning, huruf H putih, segi empat batas & tanda sudut
            var pad = new MB(); var yel = G(226, 176, 40); var wht = G(232, 230, 222);
            Ring(pad, Pad, 6.0f, 6.4f, yel);
            Ring(pad, Pad, 7.35f, 7.5f, wht, 40, true);
            void Bar(float x0, float y0, float x1, float y1, Color c) => Quad(pad, P(Pad.x + x0, Pad.y + y0, 0.004f), P(Pad.x + x1, Pad.y + y0, 0.004f), P(Pad.x + x1, Pad.y + y1, 0.004f), P(Pad.x + x0, Pad.y + y1, 0.004f), Vector3.back, c, ConcreteMat, 5f);
            Bar(-1.45f, -2.0f, -0.85f, 2.0f, wht); Bar(0.85f, -2.0f, 1.45f, 2.0f, wht); Bar(-0.85f, -0.3f, 0.85f, 0.3f, wht);
            int p0 = pad.v.Count;
            CarModel.Text(pad, "RS BAKTI HUSADA", P(Pad.x, Pad.y - 4.6f, 0.004f), Vector3.right, Vector3.up, 0.11f, wht);
            for (int i = p0; i < pad.uv.Count; i++) pad.uv[i] = new Vector2(ConcreteMat, 5f);
            Put(root, "FloorMarks", StreetModel.Build(b, "HospMarks"), Vector2.zero, 0f, false, Flat, Order.Floor + 1);
            Put(root, "Helipad", StreetModel.Build(pad, "HospPad"), Vector2.zero, 0f, false, Flat, Order.Floor + 1);
        }
        static void Ring(MB b, Vector2 c, float r0, float r1, Color col, int seg = 64, bool dashed = false)
        {
            for (int i = 0; i < seg; i++)
            {
                if (dashed && i % 2 == 1) continue;
                float a = i * Mathf.PI * 2f / seg, e = (i + 1) * Mathf.PI * 2f / seg;
                var d0 = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var d1 = new Vector2(Mathf.Cos(e), Mathf.Sin(e));
                Quad(b, P(c.x + d0.x * r0, c.y + d0.y * r0, 0.004f), P(c.x + d1.x * r0, c.y + d1.y * r0, 0.004f), P(c.x + d1.x * r1, c.y + d1.y * r1, 0.004f), P(c.x + d0.x * r1, c.y + d0.y * r1, 0.004f), Vector3.back, col, ConcreteMat, 5f);
            }
        }

        // ---- kota di bawah gedung: atap-atap gelap, jalan berlampu, jendela menyala & api, 30 unit di bawah atap (terlihat dari tepi atap)
        static void CityBelow(Transform root)
        {
            var b = new MB(); var r = new System.Random(77); float depth = 30f;
            float x0 = RoofRect.xMin - 40f, x1 = RoofRect.xMax + 40f, y0 = RoofRect.yMin - 40f, y1 = RoofRect.yMax + 30f;
            Quad(b, P(x0, y0, -depth), P(x1, y0, -depth), P(x1, y1, -depth), P(x0, y1, -depth), Vector3.back, G(14, 15, 18), 0f, 0f);
            for (float y = y0; y < y1; y += 9f) Quad(b, P(x0, y, -depth + 0.01f), P(x1, y, -depth + 0.01f), P(x1, y + 0.5f, -depth + 0.01f), P(x0, y + 0.5f, -depth + 0.01f), Vector3.back, G(150, 92, 40, 0.35f), LampMat, 0f);
            for (float x = x0; x < x1; x += 11f) Quad(b, P(x, y0, -depth + 0.01f), P(x + 0.5f, y0, -depth + 0.01f), P(x + 0.5f, y1, -depth + 0.01f), P(x, y1, -depth + 0.01f), Vector3.back, G(150, 92, 40, 0.3f), LampMat, 0f);
            for (int i = 0; i < 900; i++)
            {
                float x = x0 + (float)r.NextDouble() * (x1 - x0), y = y0 + (float)r.NextDouble() * (y1 - y0), s = 0.05f + 0.09f * (float)r.NextDouble();
                bool warm = r.Next(3) > 0; var c = warm ? G(255, 186, 110, 0.6f + 0.4f * (float)r.NextDouble()) : G(160, 200, 255, 0.5f);
                Quad(b, P(x - s, y - s, -depth + 0.02f), P(x + s, y - s, -depth + 0.02f), P(x + s, y + s, -depth + 0.02f), P(x - s, y + s, -depth + 0.02f), Vector3.back, c, LampMat, 0f);
            }
            for (int i = 0; i < 6; i++)
            {   // kebakaran di kota
                float x = x0 + (float)r.NextDouble() * (x1 - x0), y = y0 + (float)r.NextDouble() * (y1 - y0); float s = 0.8f + (float)r.NextDouble();
                Quad(b, P(x - s, y - s, -depth + 0.03f), P(x + s, y - s, -depth + 0.03f), P(x + s, y + s, -depth + 0.03f), P(x - s, y + s, -depth + 0.03f), Vector3.back, G(255, 110, 30, 1f), LampMat, 0f);
            }
            Put(root, "CityBelow", StreetModel.Build(b, "HospCityBelow"), Vector2.zero, 0f, false, Flat, Order.Floor - 5);
        }

        // ------------------------------------------------------------ cahaya
        public static void Lights(Level level, Transform parent)
        {
            lv = level; var root = new GameObject("HospitalLights").transform; root.SetParent(parent, false);
            var r2 = new System.Random(911);
            // lantai 3: lampu utama disiapkan tapi padam (Mains3 nonaktif) sampai fuse dipasang; sementara itu hanya lampu darurat
            var mains = new GameObject("Mains3"); mains.transform.SetParent(root, false); mains.SetActive(false); Mains3 = mains;
            foreach (var r in lv.rooms)
            {
                string k = KindOf(r.id); var it = r.interior;
                if (k == "roof") continue;
                bool f3 = F3Room(r.id);
                if (F4Room(r.id) || f3)
                {   // listrik padam: lampu darurat merah redup berdenyut, sebagian mati; ruangan kebanyakan gelap total
                    if (k == "hall")
                        for (float x = it.xMin + 6f + (float)r2.NextDouble() * 4f; x < it.xMax - 3f; x += 17f + (float)r2.NextDouble() * 6f)
                        {
                            if (r2.NextDouble() < 0.25) continue;
                            var e = LightKit.Make("HospLight", root, Light2D.LightType.Point); e.transform.position = new Vector2(x, it.yMax - 0.6f);
                            e.pointLightOuterRadius = 3.4f; e.pointLightInnerRadius = 0.4f; e.falloffIntensity = 0.65f; e.intensity = 0.42f; e.color = new Color(1f, 0.12f, 0.08f);
                            e.gameObject.AddComponent<HospFlicker>().mode = 2; FarCull.Add(e);
                        }
                    else if (r2.NextDouble() < 0.3)
                    {
                        var e = LightKit.Make("HospLight", root, Light2D.LightType.Point); e.transform.position = new Vector2(it.xMin + 1f + (float)r2.NextDouble() * (it.width - 2f), it.yMax - 0.6f);
                        e.pointLightOuterRadius = 2.8f; e.pointLightInnerRadius = 0.3f; e.falloffIntensity = 0.7f; e.intensity = 0.3f; e.color = new Color(1f, 0.14f, 0.1f);
                        e.gameObject.AddComponent<HospFlicker>().mode = r2.NextDouble() < 0.5 ? 1 : 2; FarCull.Add(e);
                    }
                    if (!f3) continue;
                }
                var lroot = f3 ? mains.transform : root;
                float step = k == "hall" ? 5.5f : 5f;
                int nx = Mathf.Max(1, Mathf.RoundToInt(it.width / step)), ny = Mathf.Max(1, Mathf.RoundToInt(it.height / (k == "hall" ? 99f : step)));
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < ny; j++)
                    {
                        var p = new Vector2(it.xMin + it.width * (i + 0.5f) / nx, it.yMin + it.height * (j + 0.5f) / ny);
                        double roll = r2.NextDouble();
                        if (roll < 0.12) continue; // lampu mati
                        bool red = k == "hall" && roll > 0.93;
                        var l = LightKit.Make("HospLight", lroot, Light2D.LightType.Point); l.transform.position = p;
                        l.pointLightOuterRadius = red ? 4.2f : k == "or" ? 6.5f : 5.4f; l.pointLightInnerRadius = l.pointLightOuterRadius * 0.25f;
                        l.falloffIntensity = 0.55f; l.intensity = red ? 0.7f : k == "or" ? 0.95f : k == "morgue" ? 0.5f : 0.62f;
                        l.color = red ? new Color(1f, 0.16f, 0.12f) : k == "morgue" || k == "iso" ? new Color(0.72f, 0.92f, 1f) : new Color(0.86f, 0.94f, 1f);
                        FarCull.Add(l);
                        if (red) l.gameObject.AddComponent<HospFlicker>().mode = 2;
                        else if (roll < 0.34) l.gameObject.AddComponent<HospFlicker>().mode = roll < 0.2 ? 1 : 0;
                    }
            }
            // atap: lampu sorot di sudut, lampu helipad, lampu rumah lift
            var rr = RoofRect;
            foreach (var c in new[] { new Vector2(rr.xMin + 2f, rr.yMin + 2f), new Vector2(rr.xMax - 2f, rr.yMin + 2f), new Vector2(rr.xMin + 2f, rr.yMax - 2f) })
            {
                var l = LightKit.Make("HospLight", root, Light2D.LightType.Point); l.transform.position = c;
                l.pointLightOuterRadius = 15f; l.pointLightInnerRadius = 2f; l.intensity = 0.55f; l.falloffIntensity = 0.5f; l.color = new Color(1f, 0.9f, 0.74f);
                var d = Pad - c; l.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90f); l.pointLightOuterAngle = 95f; l.pointLightInnerAngle = 40f;
                FarCull.Add(l);
            }
            for (int i = 0; i < 4; i++)
            {
                var l = LightKit.Make("HospGlow", root, Light2D.LightType.Point); l.transform.position = Pad + Rot(Vector2.right, 45f + i * 90f) * 6.9f;
                l.pointLightOuterRadius = 2.4f; l.pointLightInnerRadius = 0.2f; l.intensity = 0.8f; l.color = new Color(0.35f, 1f, 0.45f); l.falloffIntensity = 0.7f;
                l.gameObject.AddComponent<HospFlicker>().mode = 3; FarCull.Add(l);
            }
            var lamp = LightKit.Make("HospLight", root, Light2D.LightType.Point); lamp.transform.position = RoofLift + Vector2.up * 0.3f;
            lamp.pointLightOuterRadius = 5f; lamp.pointLightInnerRadius = 0.5f; lamp.intensity = 0.8f; lamp.color = new Color(1f, 0.86f, 0.62f); FarCull.Add(lamp);
            if (Exit.HasValue)
            {
                var ex = LightKit.Make("HospGlow", root, Light2D.LightType.Point); ex.transform.position = Exit.Value;
                ex.pointLightOuterRadius = 3.6f; ex.pointLightInnerRadius = 0.4f; ex.intensity = 0.55f; ex.color = new Color(0.3f, 1f, 0.5f); FarCull.Add(ex); // tanda keluar berbaterai: satu-satunya cahaya hijau di lantai 4
            }
            foreach (var it in items)
            {   // layar monitor, mesin minuman, lampu operasi
                if ((it.kind == "monitor" || it.kind == "vending" || it.kind == "orlight") && !InF4(it.pos))
                {
                    var l = LightKit.Make("HospGlow", InF3(it.pos) ? mains.transform : root, Light2D.LightType.Point); l.transform.position = it.pos;
                    bool big = it.kind == "orlight"; l.pointLightOuterRadius = big ? 4.2f : it.kind == "vending" ? 3.2f : 1.8f; l.pointLightInnerRadius = 0.2f;
                    l.intensity = big ? 0.9f : 0.6f; l.falloffIntensity = 0.7f;
                    l.color = it.kind == "monitor" ? new Color(0.4f, 1f, 0.7f) : it.kind == "vending" ? new Color(0.7f, 0.85f, 1f) : new Color(1f, 0.98f, 0.92f);
                    FarCull.Add(l);
                }
            }
        }

        // atap / dalam gedung: cahaya bulan, batas kamera, lubang tembus pandang dinding di depan pemain
        public static void Indoor(bool on) => Indoor(on, false);
        // listrik padam (lantai 4, lantai 3 sebelum generator): 2 = gelap gulita, cahaya bulan & pantulan langit dimatikan di shader,
        // yang tersisa hanya lampu 2D (lampu darurat merah, senter, night vision yang menaikkan cahaya global)
        public static bool Blackout { get; private set; }
        public static void Indoor(bool on, bool dark) { Blackout = on && dark; Shader.SetGlobalFloat("_DZIndoor", !on ? 0f : dark ? 2f : 1f); }

        // ------------------------------------------------------------ penghuni
        public static void Populate(Level level, Transform ents)
        {
            lv = level; var r = new System.Random(Environment.TickCount);
            foreach (var room in lv.rooms)
            {
                string k = KindOf(room.id); if (k == "roof") continue;
                int n;
                switch (k)
                {
                    case "hall": n = 26; break; case "wait": n = 12; break; case "morgue": n = 9; break; case "icu": n = 8; break; case "iso": n = 8; break;
                    case "or": n = 7; break; case "staff": n = 7; break; case "ward": n = 5; break; case "hallv": n = 6; break; case "lobby": n = 2; break;
                    case "stairs": n = 3; break; default: n = 5; break;
                }
                if (room.id == Squad4) continue; // lorong darurat: dijaga regu polisi
                if (k == "vhall") n = 24; else if (k == "elec") n = 7; else if (k == "gen") n = 10; else if (k == "tech") n = 5;
                bool f3 = F3Room(room.id); if (f3) n = Mathf.RoundToInt(n * 1.45f); // lantai 3: rumah sakit yang benar-benar kacau
                if (F1Room(room.id)) n = Mathf.RoundToInt(n * (k == "lobby" ? 2.2f : 1.3f)); // lobi utama: gerombolan yang terkurung di gedung
                var it = room.interior; int tries = 0;
                for (int i = 0; i < n && tries < n * 30; tries++)
                {
                    var p = new Vector2(it.xMin + 0.6f + (float)r.NextDouble() * (it.width - 1.2f), it.yMin + 0.6f + (float)r.NextDouble() * (it.height - 1.2f));
                    var c = Level.Cell(p); if (lv.At(c.x, c.y) != '.' || (p - FloorLift).sqrMagnitude < 11f * 11f || (p - F4Lift).sqrMagnitude < 10f * 10f || (p - F3Stairs).sqrMagnitude < 10f * 10f || (p - F1Lift).sqrMagnitude < 9f * 9f) continue;
                    double q = r.NextDouble();
                    var def = k == "morgue" && q < 0.35 ? Balance.Crawler : q < 0.11 ? Balance.Runner : q < 0.16 ? Balance.Crawler : q < 0.19 ? Balance.Bloater : Balance.Walker;
                    Enemy.Spawn(def, p, false); i++;
                }
            }
            // raksasa: ruang tunggu lantai 5, koridor B dekat lift barang, dan di lantai 4 di koridor D dekat tangga darurat
            var wait = lv.rooms.Find(x => KindOf(x.id) == "wait" && !F4Room(x.id)); if (wait != null) Enemy.Spawn(Balance.Tank, wait.interior.center, false);
            void TankAt(Vector2 p) { var c = Level.Cell(p); if (lv.At(c.x, c.y) == '.') Enemy.Spawn(Balance.Tank, p, false); }
            if (SvcLift != Vector2.zero) TankAt(SvcLift + new Vector2(-16f, 9f)); // posisi lama tetap (penanda lift pindah 2 kanan, 3 ke bawah)
            if (Exit.HasValue) TankAt(Exit.Value + new Vector2(24f, -1f)); // koridor D, tepat di luar sekat lorong darurat
            // mayat warga & petugas di lantai, sebagian sedang dimakan
            var bodies = new GameObject("Bodies").transform; bodies.SetParent(ents, false);
            int made = 0;
            foreach (var room in lv.rooms)
            {
                string k = KindOf(room.id); if (k == "roof" || k == "lobby" || k == "stairs" || room.id == Squad4) continue;
                bool f3 = F3Room(room.id);
                int want = k == "hall" ? 5 : k == "vhall" ? 4 : k == "morgue" ? 2 : 1;
                if (f3) want = want * 3 + 1; else if (F1Room(room.id)) want = k == "lobby" ? 14 : want * 2 + 1;
                for (int i = 0, t = 0; i < want && t < 40; t++)
                {
                    var it = room.interior; var p = new Vector2(it.xMin + 1f + (float)r.NextDouble() * (it.width - 2f), it.yMin + 1f + (float)r.NextDouble() * (it.height - 2f));
                    var c = Level.Cell(p); bool ok = true;
                    for (int dx = -1; dx <= 1 && ok; dx++) for (int dy = -1; dy <= 1 && ok; dy++) ok = lv.At(c.x + dx, c.y + dy) == '.';
                    if (!ok || (p - FloorLift).sqrMagnitude < 25f || (p - F4Lift).sqrMagnitude < 25f || (p - F3Stairs).sqrMagnitude < 16f || (p - F1Lift).sqrMagnitude < 16f) continue;
                    Body(bodies, p, (float)r.NextDouble() * 360f, made++, r); i++;
                    if (f3 && r.NextDouble() < 0.5) Drag(bodies, p, (float)r.NextDouble() * 360f, r); // jejak darah diseret
                    if (r.NextDouble() < (f3 ? 0.5 : 0.35))
                        for (int z = 0; z < 2; z++) { var e = Enemy.Spawn(Balance.Walker, p + Rot(Vector2.right, z * 160f + 20f) * 1.0f, false); if (e) e.Feed(p); }
                }
            }
            Squad(ents);
            Guns(ents, r);
        }

        // senjata di setiap lantai rumah sakit (chapter 2 dimulai hanya dengan pistol + belanja armory): 2 di lantai 5, 4 & 3, 3 di
        // lantai dasar, di ruangan acak (bukan lorong/atap/tangga). Yang belum dimiliki lebih dulu; kalau semua sudah dimiliki atau
        // sudah tergeletak di peta, senjata yang sama tetap ditaruh (diambil = tambahan peluru).
        static readonly WeaponId[] FloorGuns = { WeaponId.Shotgun, WeaponId.Rifle, WeaponId.Smg, WeaponId.Sniper, WeaponId.Scar };
        static void Guns(Transform ents, System.Random r)
        {
            var used = new List<Vector2>();
            foreach (char f in new[] { '5', '4', '3', '1' })
            {
                var rooms = lv.rooms.FindAll(x =>
                {
                    string k = KindOf(x.id); char fl = char.IsDigit(x.id[0]) ? x.id[0] : '5';
                    return fl == f && x.id != Squad4 && k != "roof" && k != "hall" && k != "vhall" && k != "hallv" && k != "stairs" && x.interior.width >= 4f && x.interior.height >= 4f;
                });
                if (rooms.Count == 0) continue;
                int want = f == '1' ? 3 : 2;
                for (int i = 0, t = 0; i < want && t < 200; t++)
                {
                    var room = rooms[r.Next(rooms.Count)]; var it = room.interior;
                    var p = new Vector2(it.xMin + 1.2f + (float)r.NextDouble() * (it.width - 2.4f), it.yMin + 1.2f + (float)r.NextDouble() * (it.height - 2.4f));
                    var c = Level.Cell(p); bool ok = true;
                    for (int dx = -1; dx <= 1 && ok; dx++) for (int dy = -1; dy <= 1 && ok; dy++) ok = lv.At(c.x + dx, c.y + dy) == '.';
                    foreach (var u in used) if (ok && (u - p).sqrMagnitude < 12f * 12f) ok = false; // tersebar, tidak bertumpuk di satu ruangan
                    foreach (var fu in items) if (ok && fu.solid) { float rr = Mathf.Max(fu.size.x, fu.size.y) * 0.5f + 0.9f; if ((fu.pos - p).sqrMagnitude < rr * rr) ok = false; } // tidak tertutup ranjang/meja
                    if (!ok) continue;
                    if (!Pickup.RandomMissingWeapon(out var w)) w = FloorGuns[r.Next(FloorGuns.Length)];
                    Pickup.CreateWeapon(ents, p, w, false);
                    used.Add(p); i++;
                }
            }
        }

        // regu lantai 4: 4 polisi (2 pistol, 2 shotgun) di balik barikade sekat timur lorong darurat, 2 warga sipil meringkuk
        // di belakang mereka. Sudah lewat lantai 4 (Retry di lantai 3 ke atas): langsung ikut pemain.
        public const string Squad4 = "4KE";
        // anggota regu (slot 0-3 polisi: 2 shotgun, 2 pistol; 4-5 warga sipil tanpa senjata). Dipakai juga di jalanan kota
        // untuk cutscene truk militer (StreetWorld.Rescue), dengan wajah & senjata yang sama.
        public static Survivor SquadMember(Transform ents, Vector2 pos, int slot, bool joined)
        {
            var cops = SoldierLook.Officers; var civ = SoldierLook.Civilians;
            switch (slot)
            {
                case 0: return Survivor.CreateSquad(ents, pos, 0, cops[0], WeaponId.Shotgun, false, joined);
                case 1: return Survivor.CreateSquad(ents, pos, 1, cops[1], WeaponId.Shotgun, false, joined);
                case 2: return Survivor.CreateSquad(ents, pos, 2, cops[2], WeaponId.Pistol, false, joined);
                case 3: return Survivor.CreateSquad(ents, pos, 3, cops[0], WeaponId.Pistol, false, joined);
                case 4: return Survivor.CreateSquad(ents, pos, 4, civ[3 % civ.Length], WeaponId.Pistol, true, joined);
                default: return Survivor.CreateSquad(ents, pos, 5, civ[8 % civ.Length], WeaponId.Pistol, true, joined);
            }
        }
        static void Squad(Transform ents)
        {
            var room = lv.RoomById(Squad4); if (room == null) return;
            var it = room.interior; float cx = it.xMax, cy = it.center.y; bool joined = HospitalLift.Stage >= 3 && HospitalLift.Stage < 5;
            SquadMember(ents, new Vector2(cx - 1.9f, cy + 0.55f), 0, joined);
            SquadMember(ents, new Vector2(cx - 1.9f, cy - 0.6f), 1, joined);
            SquadMember(ents, new Vector2(cx - 3.2f, cy + 1.9f), 2, joined);
            SquadMember(ents, new Vector2(cx - 3.4f, cy - 1.8f), 3, joined);
            SquadMember(ents, new Vector2(it.xMin + 8.6f, cy - 2.0f), 4, joined);
            SquadMember(ents, new Vector2(it.xMin + 10.2f, cy - 1.6f), 5, joined);
            // lentera baterai: satu-satunya cahaya hangat di lantai 4
            var l = LightKit.Make("HospLight", ents, Light2D.LightType.Point); l.transform.position = new Vector2(cx - 5.5f, cy - 1.2f);
            l.pointLightOuterRadius = 4.6f; l.pointLightInnerRadius = 0.4f; l.intensity = 0.55f; l.color = new Color(1f, 0.78f, 0.5f); l.falloffIntensity = 0.7f;
            l.gameObject.AddComponent<HospFlicker>().mode = 0;
        }

        // jejak darah panjang (tubuh diseret) dari mayat
        static void Drag(Transform root, Vector2 p, float rot, System.Random r)
        {
            var d = Rot(Vector2.right, rot); var col = new Color(0.55f, 0.46f, 0.46f); int n = 5 + r.Next(5);
            for (int k = 1; k <= n; k++)
            {
                var s = Art.Frame("blood_small", (k + r.Next(6)) % 6); if (!s) return;
                var at = p + d * (0.7f * k) + Rot(d, 90f) * (float)(r.NextDouble() - 0.5) * 0.3f;
                var c = Level.Cell(at); if (lv.At(c.x, c.y) != '.') return;
                var g = Art.MakeSprite("BloodDrag", root, s, Order.Blood); g.transform.position = at; g.transform.rotation = Quaternion.Euler(0, 0, rot + (float)r.NextDouble() * 30f);
                g.transform.localScale = new Vector3(1.1f, 0.55f, 1f) * (1f - k * 0.05f); g.color = col;
            }
        }

        static void Body(Transform root, Vector2 p, float rot, int i, System.Random r)
        {
            void Flat(string n, Sprite s, Vector2 at, float a, float scale, int order, Color c)
            {
                if (!s) return; var g = Art.MakeSprite(n, root, s, order); g.transform.position = at; g.transform.rotation = Quaternion.Euler(0, 0, a); g.transform.localScale = Vector3.one * scale; g.color = c;
            }
            var col = new Color(0.62f, 0.55f, 0.55f);
            Flat("BloodPool", Art.Frame("blood_big", i % 3), p + Rot(Vector2.right, rot) * 0.3f, rot + 40f, 1.4f + 0.4f * (float)r.NextDouble(), Order.Blood, col);
            Flat("Victim", CampModel.Body("korban_" + (new[] { 6, 3, 0, 1, 5, 2, 4, 7 })[i % 8]), p, rot, 1f, Order.Corpse, new Color(0.86f, 0.84f, 0.84f));
            for (int k = 0; k < 3; k++) Flat("BloodSplat", Art.Frame("blood_small", (i + k) % 6), p + Rot(Vector2.right, rot + k * 120f) * (1.1f + 0.5f * (float)r.NextDouble()), (float)r.NextDouble() * 360f, 0.7f, Order.Blood, col);
        }
    }

    // Lampu neon rumah sakit: 0 berkedip sesekali, 1 rusak (padam-nyala tak teratur), 2 lampu darurat merah berdenyut, 3 lampu helipad berkedip
    public class HospFlicker : MonoBehaviour
    {
        public int mode; Light2D l; float baseI, t, next, ph;
        void Awake() { l = GetComponent<Light2D>(); baseI = l ? l.intensity : 0f; ph = UnityEngine.Random.value * 10f; next = UnityEngine.Random.Range(1f, 6f); }
        void Update()
        {
            if (!l) return; float now = Time.time + ph;
            switch (mode)
            {
                case 0: t += Time.deltaTime; if (t > next) { t = 0f; next = UnityEngine.Random.Range(2f, 7f); } l.intensity = t < 0.25f && Mathf.Sin(now * 80f) > 0f ? baseI * 0.15f : baseI; break;
                case 1: l.intensity = Mathf.PerlinNoise(now * 7f, 0.3f) > 0.55f ? baseI : baseI * 0.05f; break;
                case 2: l.intensity = baseI * (0.45f + 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Sin(now * 1.6f)), 3f)); break;
                default: l.intensity = Mathf.Repeat(now, 1.2f) < 0.25f ? baseI : baseI * 0.1f; break;
            }
        }
    }

    // Zona pemain (atap / lantai 5 / lantai 4): batas kamera, cahaya bulan, cahaya global, lubang tembus pandang dinding di depan pemain
    public class HospitalZone : MonoBehaviour
    {
        static readonly int HoleId = Shader.PropertyToID("_DZHolePos"), AmbId = Shader.PropertyToID("_DZAmb");
        // cutscene (LiftScene): kamera dikunci ke set kabin, cahaya seperti lantai padam (hanya lampu 2D set)
        public static Rect CineRect;
        internal static void ResetStatics() { CineRect = Rect.zero; }
        int zone = -1;
        void LateUpdate()
        {
            var p = Player.I; var lv = Level.I; if (!p || !lv) return;
            Vector2 pp = p.transform.position; bool cine = CineRect.width > 0f;
            int z = cine ? 20 : HospitalWorld.InRoof(pp) ? 0 : HospitalWorld.InF4(pp) ? 2 : HospitalWorld.InF3(pp) ? (HospitalPower.On ? 1 : 2) + 10 : 1;
            if (z != zone)
            {
                zone = z; if (z >= 20) z = 2; else if (z >= 10) z -= 10; HospitalWorld.Indoor(z != 0, z == 2); // 10+: lantai 3 (gelap seperti lantai 4 sampai listrik menyala)
                if (CameraRig.I) CameraRig.I.bounds = cine ? CineRect : HospitalWorld.ZoneRect(pp);
                // lantai 4: listrik padam, nyaris gelap total (hanya senter, night vision & lampu darurat merah)
                if (lv.globalLight)
                {
                    lv.globalLight.intensity = z == 0 ? 0.16f : z == 1 ? 0.13f : 0.004f; // lantai menyala 0,13 = terang yang selama ini terlihat (dulu tertimpa night vision)
                    lv.globalLight.color = z == 0 ? new Color(0.52f, 0.6f, 0.86f) : z == 1 ? new Color(0.62f, 0.72f, 0.9f) : new Color(0.45f, 0.5f, 0.7f);
                }
            }
            if (lv.globalLight) Shader.SetGlobalFloat(AmbId, lv.globalLight.intensity);
            if (cine) Shader.SetGlobalVector(HoleId, Vector4.zero);
            else if (View.On)
            {
                float a = View.TiltDeg * Mathf.Deg2Rad;
                var c = p.transform.position + new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)) * 0.6f;
                Shader.SetGlobalVector(HoleId, new Vector4(c.x, c.y, c.z, 2.1f));
            }
        }
        void OnDestroy() { Shader.SetGlobalVector(HoleId, Vector4.zero); HospitalWorld.Indoor(false); }
    }
}
