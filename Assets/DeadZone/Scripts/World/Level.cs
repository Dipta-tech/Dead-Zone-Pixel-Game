using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DeadZone
{
    [Serializable] public class RoomJson { public string id, name, mark, kind; /* kind = jenis ruangan rumah sakit (HospitalWorld) */ /* mark = huruf besar di gerbang menuju ruangan ini */ public int x, y, w, h; }
    [Serializable] public class AmbushJson { public string id, room; public int walkers, runners, tanks, alive; }
    [Serializable] public class ObjectiveJson { public string type, param, text, target; }
    [Serializable]
    public class LevelJson
    {
        public int id; public string name, theme, briefing, music;
        public int width, height;
        public RoomJson[] rooms; public AmbushJson[] ambush; public ObjectiveJson[] objectives; public string[] goals; // goals = ringkasan di layar briefing
        public bool hasBoss; public string bossRoom; public int[] summon66, summon33;
    }

    public class Room
    {
        public string id, name;
        public Rect rect;      // termasuk dinding
        public Rect interior;  // lantai saja
        public Light2D light;
    }

    // Membaca denah ASCII (Lampiran A) + JSON, lalu membangun Tilemap dan semua objek misi.
    // Koordinat: kolom -> x, baris -> y = tinggi - 1 - baris. Pusat tile = (x + 0,5, y + 0,5).
    public class Level : MonoBehaviour
    {
        public static Level I;
        internal static void ResetStatics() { I = null; }
        public LevelJson data;
        public int W, H;
        public char[,] grid;
        public FlowField flow;
        public FlowField bossFlow; // rintangan diperbesar 2 sel untuk badan boss yang besar
        public readonly List<Room> rooms = new List<Room>();
        public readonly List<Door> doors = new List<Door>();
        public readonly HashSet<Vector2Int> slideCells = new HashSet<Vector2Int>(); // jalur daun gerbang geser: harus kosong
        public readonly List<SpawnVent> vents = new List<SpawnVent>();
        public readonly List<Keycard> keycards = new List<Keycard>();
        public readonly List<Crate> crates = new List<Crate>();
        public readonly List<AmbushZone> ambushes = new List<AmbushZone>();
        public Extraction extraction;
        public BossTrigger bossTrigger;
        public Boss boss;
        public Player player;
        public Vector2 start;
        public Light2D globalLight;
        public Rect standoff; // baku tembak polisi di JALAN UTAMA (PoliceStandoff.cs); lebar 0 = tidak ada
        public Rect camp; // kamp survivor (petak 'f'); lebar 0 = tidak ada
        public Rect massacre; // zona pembantaian
        public bool Apocalypse; // serbuan kiamat sedang berjalan (TollRush) (ruangan R9, MassacreModel.cs); lebar 0 = tidak ada
        public Rect field; // lapangan rumput helipad (World/HeliField.cs)
        public bool Street;   // chapter 2 bagian akhir: jalanan kota menuju stasiun (World/StreetWorld.cs), file Mission02_street
        public static string Part = ""; // akhiran nama file peta ("_street"), diisi Game.Build
        public bool Hospital; // chapter 2: gedung rumah sakit (World/HospitalWorld.cs), 1 karakter denah = 1 unit
        Vector2? sergeantSpot;
        Tilemap floorTM, shadowTM, decorTM, wallTM, coverTM, trackTM;
        float flowTimer;
        bool flowDirty = true;

        public static Level Build(int mission, Transform parent)
        {
            var go = new GameObject("Level " + mission);
            go.transform.SetParent(parent, false);
            var lv = go.AddComponent<Level>();
            I = lv;
            lv.Load(mission);
            return lv;
        }

        void OnDestroy() { if (I == this) I = null; }

        void Load(int mission)
        {
            Enemy.ResetAll(transform);
            Survivor.ResetAll();
            // akhiran peta hanya untuk chapter 2: latar lobby & cutscene membangun Mission01 secara langsung, dan sisa "_street"
            // dari chapter 2 dulu membuat lobby gagal dibangun (jatuh ke lukisan menu lama)
            string part = mission == 2 ? Part : "";
            var txt = Resources.Load<TextAsset>($"Levels/Mission0{mission}{part}");
            var js = Resources.Load<TextAsset>($"Levels/Mission0{mission}{part}_meta");
            data = JsonUtility.FromJson<LevelJson>(js.text);
            Hospital = data.theme == "hospital"; Street = data.theme == "street";
            if (City && !Hospital && data.ambush != null)
                foreach (var a in data.ambush)
                {
                    a.walkers = Mathf.CeilToInt(a.walkers * Balance.AmbushMul);
                    a.runners = Mathf.CeilToInt(a.runners * Balance.AmbushMul);
                }
            // Peta ASCII diperbesar MapScale kali: tiap petak jadi SxS (dinding/void/cover/X penuh,
            // pintu satu lapis, objek di sub-petak kiri-bawah, sisanya lantai).
            int S = Hospital ? 1 : Mathf.Max(1, Balance.MapScale);
            int rw = data.width, rh = data.height;
            var lines = txt.text.Replace("\r", "").Split('\n');
            var raw = new char[rw, rh];
            for (int gy = 0; gy < rh; gy++)
                for (int x = 0; x < rw; x++)
                {
                    int row = rh - 1 - gy;
                    string line = row < lines.Length ? lines[row] : "";
                    raw[x, gy] = x < line.Length ? line[x] : ' ';
                }
            System.Func<int, int, char> rawAt = (x, y) => x < 0 || y < 0 || x >= rw || y >= rh ? ' ' : raw[x, y];
            W = rw * S; H = rh * S;
            grid = new char[W, H];
            for (int ry = 0; ry < rh; ry++)
                for (int rx = 0; rx < rw; rx++)
                {
                    char c = raw[rx, ry];
                    bool full = c == '#' || c == ' ' || c == '%' || c == 'X';
                    bool door = c == 'D' || c == 'R' || c == 'B';
                    bool vert = door && (rawAt(rx, ry + 1) == c || rawAt(rx, ry - 1) == c
                                || (rawAt(rx, ry + 1) == '#' && rawAt(rx, ry - 1) == '#'));
                    for (int sx = 0; sx < S; sx++)
                        for (int sy = 0; sy < S; sy++)
                        {
                            char o;
                            if (full) o = c;
                            else if (door) o = (vert ? sx == 0 : sy == 0) ? c : '.';
                            else if (c == 'f') o = sy == S - 1 ? c : '.';
                            else o = sx == 0 && sy == 0 ? c : '.';
                            grid[rx * S + sx, ry * S + sy] = o;
                        }
                }
            foreach (var r in data.rooms)
            {
                var rect = new Rect(r.x * S, H - (r.y + r.h) * S, r.w * S, r.h * S);
                rooms.Add(new Room { id = r.id, name = r.name, rect = rect, interior = new Rect(rect.x + S, rect.y + S, rect.width - 2 * S, rect.height - 2 * S) });
            }
            if (Hospital) { SpawnDoors.Clear(); HospitalWorld.Plan(this); }
            else if (City) { OpenRoad(); SpawnDoors.Clear(); CampModel.PlanField(this); CampModel.PlanStart(this); if (Street) StreetWorld.Plan(this); }
            BuildTiles();
            if (City && !Hospital) { FindSlideCells(); bool camped = CampModel.Plan(this), war = CampModel.PlanMassacre(this); CityBuilder.PlaceProps(this, transform); if (camped) CampModel.Build(this, transform); if (war) CampModel.BuildMassacre(this, transform); CampModel.BuildField(this, transform); CampModel.BuildStart(this, transform); if (Street) StreetWorld.Build(this, transform); }
            BuildLights();
            flow = new FlowField(W, H);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    flow.SetBlocked(x, y, IsSolidChar(grid[x, y]));
            BuildEntities(); SpawnDoors.Build(this);
            if (data.hasBoss)
            {
                bossFlow = new FlowField(W, H);
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                    {
                        bool b = false;
                        for (int dx = -2; dx <= 2 && !b; dx++)
                            for (int dy = -2; dy <= 2 && !b; dy++)
                                if (IsSolidChar(At(x + dx, y + dy))) b = true;
                        bossFlow.SetBlocked(x, y, b);
                    }
            }
        }

        // Jalan tol (R9) tidak buntu di dinding gedung: petak di kedua ujungnya sampai tepi peta menjadi jalan yang terputus ('~', World/RoadEnds.cs).
        void OpenRoad()
        {
            var s = RoomById("R1");
            if (s != null) // jalan di belakang titik awal: tembus ke barat sampai tepi peta (World/StartRoad.cs)
                for (int y = (int)s.interior.center.y - 8; y < (int)s.interior.center.y + 8; y++)
                    for (int x = (int)s.interior.xMin - 1; x >= 0 && (grid[x, y] == '#' || grid[x, y] == ' '); x--) grid[x, y] = '=';
            var r = RoomById("R9"); if (r == null || r.interior.width < 100f) return;
            for (int y = (int)r.interior.yMin; y < (int)r.interior.yMax; y++)
            {
                for (int x = (int)r.interior.xMin - 1; x >= 0 && (grid[x, y] == '#' || grid[x, y] == ' '); x--) grid[x, y] = '~';
                for (int x = (int)r.interior.xMax; x < W && (grid[x, y] == '#' || grid[x, y] == ' '); x++) grid[x, y] = '~';
            }
        }

        // Semua misi memakai tema kota hancur (aset v3). Set false untuk kembali ke tema fasilitas lama.
        public static readonly bool City = true;

        public static bool IsSolidChar(char c) => c == '#' || c == '%' || c == ' ' || c == 'o' || c == 'C' || c == 'c' || c == 'f' || c == '~' || c == '='; // '~' = jalan tol di seberang patahan, '=' = jalan di belakang titik awal, 'c' = mobil/puing kota, 'f' = pagar kawat kamp
        public char At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? ' ' : grid[x, y];
        public static Vector2 Center(int x, int y) => new Vector2(x + 0.5f, y + 0.5f);
        public static Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        // Huruf di gerbang: ruangan bertanda di kedua ujung lorongnya (A/B); di antara dua ruangan bertanda dipakai huruf terjauh.
        string MarkOf(Door d)
        {
            string best = null; var n = d.vertical ? Vector2.right : Vector2.up;
            foreach (int s in new[] { -1, 1 })
                for (float k = 1f; k < 32f; k++)
                {
                    var r = RoomAt(d.Center + n * (s * k)); if (r == null) continue;
                    var m = Array.Find(data.rooms, x => x.id == r.id)?.mark;
                    if (!string.IsNullOrEmpty(m) && (best == null || string.CompareOrdinal(m, best) > 0)) best = m;
                    break;
                }
            return best;
        }

        public Room RoomAt(Vector2 p)
        {
            foreach (var r in rooms) if (r.interior.Contains(p)) return r;
            return null;
        }

        public Room RoomById(string id) => rooms.Find(r => r.id == id);

        // ------------------------------------------------------------------ tiles
        public static Tilemap NewTilemap(Transform grid, string n, int order, bool collide)
        {
            var go = new GameObject(n);
            go.transform.SetParent(grid, false);
            var tm = go.AddComponent<Tilemap>();
            var tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            tr.sharedMaterial = Art.Lit;
            if (collide)
            {
                go.layer = Layers.Wall;
                var rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                var tc = go.AddComponent<TilemapCollider2D>();
                tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                var cc = go.AddComponent<CompositeCollider2D>();
                cc.geometryType = CompositeCollider2D.GeometryType.Polygons;
            }
            return tm;
        }

        public static Tile T(Sprite s, bool collide)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = s;
            t.colliderType = collide ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            t.flags = TileFlags.None;
            return t;
        }

        void BuildTiles()
        {
            var gridGo = new GameObject("Grid");
            gridGo.transform.SetParent(transform, false);
            gridGo.AddComponent<Grid>();
            if (Hospital) { HospitalWorld.Build(this, gridGo.transform); return; }
            if (City) { CityBuilder.BuildTiles(this, gridGo.transform); return; }
            floorTM = NewTilemap(gridGo.transform, "Floor", Order.Floor, false);
            trackTM = NewTilemap(gridGo.transform, "DoorTracks", Order.Track, false);
            shadowTM = NewTilemap(gridGo.transform, "Shadow", Order.Shadow, false);
            decorTM = NewTilemap(gridGo.transform, "Decor", Order.FloorDecor, false);
            wallTM = NewTilemap(gridGo.transform, "Walls", Order.Wall, true);
            coverTM = NewTilemap(gridGo.transform, "Cover", Order.Cover, true);

            string th = string.IsNullOrEmpty(data.theme) ? "facility" : data.theme;
            var floors = Array.ConvertAll(Art.Frames("floor_" + th), s => T(s, false));
            var walls = Array.ConvertAll(Art.Frames("walls"), s => T(s, true));
            var covers = Array.ConvertAll(Art.Frames("cover_" + th), s => T(s, true));
            var shadows = Array.ConvertAll(Art.Frames("shadow"), s => T(s, false));
            var decor = Array.ConvertAll(Art.Frames("decor"), s => T(s, false));
            var track = T(Art.Frame("door", 0), false);
            var rnd = new System.Random(data.id * 7919);

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = grid[x, y];
                    var p = new Vector3Int(x, y, 0);
                    if (c == ' ') continue;
                    if (c == '#')
                    {
                        wallTM.SetTile(p, walls[Mask(x, y, ch => ch == '#' || ch == ' ')]);
                        continue;
                    }
                    int h = rnd.Next(100);
                    int v = h < 82 ? 0 : h < 88 ? 1 : h < 90 ? 2 : h < 93 ? 3 : h < 95 ? 5 : h < 97 ? 6 : h < 99 ? 7 : 4;
                    floorTM.SetTile(p, floors[v]);
                    if (c == '%') { coverTM.SetTile(p, covers[Mask(x, y, ch => ch == '%')]); continue; }
                    if (c == 'D' || c == 'R' || c == 'B')
                    {
                        trackTM.SetTile(p, track);
                        bool vertical = At(x, y + 1) == c || At(x, y - 1) == c;
                        if (vertical) trackTM.SetTransformMatrix(p, Matrix4x4.Rotate(Quaternion.Euler(0, 0, 90)));
                    }
                    bool n = At(x, y + 1) == '#' || At(x, y + 1) == '%';
                    bool w = At(x - 1, y) == '#' || At(x - 1, y) == '%';
                    if (n || w) shadowTM.SetTile(p, shadows[n && w ? 2 : n ? 0 : 1]);
                    else if (rnd.Next(100) < 3) decorTM.SetTile(p, decor[rnd.Next(decor.Length)]);
                }
        }

        int Mask(int x, int y, Func<char, bool> same)
        {
            int m = 0;
            if (same(At(x, y + 1))) m |= 1;
            if (same(At(x + 1, y))) m |= 2;
            if (same(At(x, y - 1))) m |= 4;
            if (same(At(x - 1, y))) m |= 8;
            return m;
        }

        // ----------------------------------------------------------------- cahaya
        void BuildLights()
        {
            globalLight = LightKit.Make("Global Light", transform, Light2D.LightType.Global);
            globalLight.intensity = Hospital ? 0.13f : City ? 0.16f : 0.22f;
            globalLight.color = City ? new Color(0.52f, 0.6f, 0.86f) : (Color)new Color32(0x8A, 0xA0, 0xC8, 255);
            Color roomCol = data.theme == "lab" ? new Color(0.75f, 0.85f, 1f) : data.theme == "reactor" ? new Color(1f, 0.55f, 0.35f) : new Color(0.7f, 0.8f, 1f);
            if (Hospital) { HospitalWorld.Lights(this, transform); return; }
            foreach (var r in rooms)
            {
                var l = LightKit.Make("RoomLight " + r.id, transform, Light2D.LightType.Point);
                l.transform.position = r.interior.center;
                l.pointLightOuterRadius = Mathf.Max(r.interior.width, r.interior.height) * 0.55f;
                l.pointLightInnerRadius = l.pointLightOuterRadius * 0.15f;
                l.intensity = City ? 0.12f : 0.34f;
                l.falloffIntensity = 0.6f;
                l.color = City ? new Color(0.55f, 0.65f, 1f) : roomCol; // cahaya bulan tipis
                r.light = l;
            }
            if (City) CityBuilder.BuildLights(this, transform);
        }

        // ----------------------------------------------------------------- objek
        readonly List<Vector2> survivorSpots = new List<Vector2>();

        void BuildEntities()
        {
            var ents = new GameObject("Entities").transform;
            ents.SetParent(transform, false);
            var doneDoor = new bool[W, H];
            Vector2Int? xMin = null;
            Vector2 bossPos = Vector2.zero;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = grid[x, y];
                    var pos = Center(x, y);
                    switch (c)
                    {
                        case 'P': start = pos; break;
                        case 'X': if (Hospital) break; if (xMin == null || x < xMin.Value.x || (x == xMin.Value.x && y < xMin.Value.y)) xMin = new Vector2Int(x, y); break;
                        case 'r': keycards.Add(Keycard.Create(ents, pos, true)); redCard = pos; break;
                        case 'b': keycards.Add(Keycard.Create(ents, pos, false)); break;
                        case 'S': vents.Add(SpawnVent.Create(ents, pos)); break;
                        case 'C': crates.Add(Crate.Create(ents, pos)); break;
                        case 'o': Barrel.Create(ents, pos); break;
                        case '+': Pickup.Create(ents, pos, PickupKind.Health, 0, false); break;
                        case 'a': Pickup.Create(ents, pos, PickupKind.Ammo, 0, false); break;
                        case 'v': Pickup.Create(ents, pos, PickupKind.Armor, 0, false); break;
                        case 'G': Pickup.CreateWeapon(ents, pos + new Vector2(0.1f, -0.6f), WeaponId.M60, false); break; // sedikit ke depan, lepas dari peti & rak senjata
                        case 'g': Pickup.CreateWeapon(ents, pos, WeaponId.Scar, false); break;
                        case 'w': if (standoff.width > 1f && standoff.Contains(pos)) break; // area barikade polisi diisi zombie adegannya sendiri
                            Enemy.Spawn(Balance.Walker, pos, false); if (Balance.MapScale > 1 && At(x + 1, y + 1) == '.' && UnityEngine.Random.value < 0.6f) Enemy.Spawn(Balance.Walker, Center(x + 1, y + 1), false); break;
                        case 'q': Enemy.Spawn(Balance.Runner, pos, false); break;
                        case 'T': Enemy.Spawn(Balance.Tank, pos, false); break;
                        case 'M': bossPos = pos; break;
                        case 'H': survivorSpots.Add(pos); break;
                        case 'J': sergeantSpot = pos; break; // prajurit M60 di ujung zona pembantaian
                        case 'D':
                        case 'R':
                        case 'B':
                            if (!doneDoor[x, y]) doors.Add(MakeDoor(ents, x, y, c, doneDoor));
                            break;
                    }
                }
            if (xMin.HasValue) extraction = Extraction.Create(ents, new Vector2(xMin.Value.x + 2f * Balance.MapScale, xMin.Value.y + 2f * Balance.MapScale));

            foreach (var d in doors)
                foreach (var r in rooms)
                    if (r.rect.Overlaps(d.Bounds)) d.rooms.Add(r);

            foreach (var d in doors) d.Mark(MarkOf(d));

            if (data.ambush != null)
                foreach (var a in data.ambush)
                {
                    var room = RoomById(a.room);
                    if (room == null) continue;
                    var zone = new Rect(room.interior.x + 3, room.interior.y + 3, room.interior.width - 6, room.interior.height - 6);
                    var vs = vents.FindAll(v => room.rect.Contains(v.transform.position));
                    ambushes.Add(AmbushZone.Create(ents, a, room, zone, vs));
                }

            if (data.hasBoss)
            {
                var room = RoomById(data.bossRoom);
                Vector2 bang = room.interior.center;
                for (int x = 0; x < W; x++)
                    for (int y = 0; y < H; y++)
                        if (grid[x, y] == '!' && room.rect.Contains(Center(x, y))) bang = Center(x, y);
                // pemicu: seluruh lebar ruangan dari batas '!' ke bawah (lebih dalam dari pintu masuk utara)
                var zone = new Rect(room.interior.x, room.interior.y, room.interior.width, bang.y + 0.5f - room.interior.y);
                boss = Boss.Create(ents, bossPos);
                var vs = vents.FindAll(v => room.rect.Contains(v.transform.position));
                bossTrigger = BossTrigger.Create(ents, zone, room, boss, vs);
            }

            ScatterLoot(ents);
            if (City && !Hospital) SpawnHorde();
            player = Player.Create(transform, start);
            if (Hospital) HospitalWorld.Populate(this, ents);
            for (int i = 0; i < survivorSpots.Count; i++) Survivor.Create(ents, survivorSpots[i], i);
            // Commander Gazz berjaga di tengah gerbang pos, sedikit maju, tepat di belakang turret senapan mesin
            if (sergeantSpot.HasValue) Survivor.Create(ents, massacre.width > 1f ? CampModel.GatePost(this) : sergeantSpot.Value, Survivor.Sergeant);
            if (City && !Hospital && redCard.HasValue) Feast(ents, redCard.Value);
            if (massacre.width > 1f) CampStock(ents);
        }

        // Persediaan di dalam pos militer Commander: 6 peluru M60 (isi 100) di depan dua truk militer, 6 medkit (3 di depan truk
        // selatan, 3 dekat api unggun), 3 armor, dan 2 peti tambahan yang bisa dihancurkan. Petak terhalang dilewati.
        void CampStock(Transform ents)
        {
            Vector2 o = CampModel.O(this);
            bool Free(Vector2 uv) { var c = Cell(o + uv); return !IsSolidChar(At(c.x, c.y)); }
            void Put(PickupKind k, float u, float v) { if (Free(new Vector2(u, v))) Pickup.Create(ents, o + new Vector2(u, v), k, 0, false); }
            // peluru M60 (RAMBO) isi 100 per ambil; hanya bisa diambil setelah M60 dimiliki
            void Ammo(float u, float v) { if (Free(new Vector2(u, v))) Pickup.Create(ents, o + new Vector2(u, v), PickupKind.Supply, Balance.CampM60Ammo, false, null, WeaponId.M60).ownedOnly = true; }
            foreach (var u in new[] { 8.0f, 9.4f, 10.8f }) Ammo(u, 17.6f);   // depan truk barat laut
            foreach (var u in new[] { 17.2f, 18.6f, 20.0f }) Ammo(u, 17.8f); // depan truk utara
            foreach (var u in new[] { 9.2f, 10.6f, 12.0f }) Put(PickupKind.Health, u, 5.7f);   // depan truk selatan
            foreach (var u in new[] { 16.5f, 17.8f, 19.0f }) Put(PickupKind.Health, u, 10.1f); // dekat api unggun
            foreach (var u in new[] { 12.6f, 13.8f, 15.0f }) Put(PickupKind.Armor, u, 16.0f);
            foreach (var q in new[] { new Vector2(26.3f, 14.2f), new Vector2(26.0f, 15.6f) }) if (Free(q)) crates.Add(Crate.Create(ents, o + q));
        }

        // Kartu akses LV 1: polisi pemilik kartu tergeletak dikoyak, 4 zombie jongkok memakannya (bangun saat melihat/mendengar
        // pemain). Mayat >= 2,4 unit dari kartu dan zombie di sisi yang jauh, jadi kartunya tidak tertutup.
        Vector2? redCard;
        void Feast(Transform ents, Vector2 card)
        {
            bool Free(Vector2 p) { var q = Cell(p); return !IsSolidChar(At(q.x, q.y)); }
            Vector2 Rot(Vector2 v, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c); }
            Vector2 dir = Vector2.zero, at = card;
            foreach (var cand in new[] { 180f, 145f, 215f, 90f, 270f, 120f, 240f, 0f, 45f, 315f })
            {
                var d = Rot(Vector2.right, cand); var c = card + d * 2.4f; bool ok = true;
                for (int i = 0; i < 8 && ok; i++) ok = Free(c + Rot(Vector2.right, i * 45f) * 1.4f);
                if (ok && Free(c)) { dir = d; at = c; break; }
            }
            if (dir == Vector2.zero) return;
            var root = new GameObject("PoliceFeast").transform; root.SetParent(ents, false);
            var col = new Color(0.62f, 0.55f, 0.55f); float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            void Flat(string n, Sprite s, Vector2 p, float rot, float scale, int order, Color c)
            {
                if (!s) return; var g = Art.MakeSprite(n, root, s, order); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, 0, rot); g.transform.localScale = Vector3.one * scale; g.color = c;
            }
            // darah: genangan besar di bawah badan (digeser menjauhi kartu), cipratan di sekitar zombie, tetesan menuju kartu
            Flat("BloodPool", Art.Frame("blood_big", 0), at + dir * 0.35f, ang + 30f, 1.7f, Order.Blood, col);
            Flat("BloodPool", Art.Frame("blood_big", 2), at + dir * 0.6f + Rot(dir, 90f) * 0.8f, ang + 160f, 1.2f, Order.Blood, col);
            for (int i = 0; i < 6; i++) Flat("BloodSplat", Art.Frame("blood_small", i), at + Rot(dir, -150f + i * 60f) * UnityEngine.Random.Range(1.2f, 1.9f), UnityEngine.Random.Range(0, 360f), UnityEngine.Random.Range(0.6f, 1.0f), Order.Blood, col);
            for (int i = 1; i <= 3; i++) Flat("BloodDrop", Art.Frame("blood_small", (i + 2) % 6), card + dir * (0.7f + i * 0.45f) + Rot(dir, 90f) * UnityEngine.Random.Range(-0.3f, 0.3f), UnityEngine.Random.Range(0, 360f), 0.35f, Order.Blood, col);
            // mayat polisi melintang (tegak lurus arah ke kartu)
            Flat("PoliceVictim", CampModel.Body("korban_9"), at, ang, 1f, Order.Corpse, new Color(0.86f, 0.84f, 0.84f));
            // 4 zombie jongkok mengerumuni dari sisi yang jauh dari kartu
            float[] around = { -40f, 40f, -105f, 105f }; var kinds = new[] { Balance.Walker, Balance.Walker, Balance.Crawler, Balance.Walker };
            for (int i = 0; i < 4; i++)
            {
                var p = at + Rot(dir, around[i]) * (i == 2 ? 1.25f : 1.05f);
                if (!Free(p)) p = at + Rot(dir, around[i]) * 0.8f;
                var z = Enemy.Spawn(kinds[i], p, false); if (z) z.Feed(at);
            }
        }

        // Item acak di lantai ruangan (berbeda tiap main): medkit, amunisi, armor, granat,
        // plus senjata yang belum dimiliki di tempat yang jauh dari titik awal.
        void ScatterLoot(Transform ents)
        {
            var cells = new List<Vector2>();
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                {
                    if (grid[x, y] != '.') continue;
                    bool open = true;
                    for (int dx = -1; dx <= 1 && open; dx++)
                        for (int dy = -1; dy <= 1 && open; dy++)
                            if (grid[x + dx, y + dy] != '.') open = false;
                    var c = Center(x, y);
                    if (!open || RoomAt(c) == null || Vector2.Distance(c, start) < Balance.LootMinDistStart) continue;
                    cells.Add(c);
                }
            if (cells.Count == 0) return;
            var used = new List<Vector2>();
            foreach (var p in Pickup.Active) if (p && p.transform.IsChildOf(transform)) used.Add(p.transform.position);
            foreach (var c in crates) used.Add(c.transform.position);

            Vector2? Pick(float minFromStart)
            {
                for (int tries = 0; tries < 60; tries++)
                {
                    var c = cells[UnityEngine.Random.Range(0, cells.Count)];
                    if (Vector2.Distance(c, start) < minFromStart) continue;
                    bool ok = true;
                    foreach (var u in used) if (Vector2.Distance(u, c) < Balance.LootSpacing) { ok = false; break; }
                    if (!ok) continue;
                    used.Add(c);
                    return c;
                }
                return null;
            }

            int mission = data.id > 0 ? data.id : 1;
            int n = Balance.LootBase + Balance.LootPerMission * (mission - 1);
            for (int i = 0; i < n; i++)
            {
                var c = Pick(Balance.LootMinDistStart);
                if (!c.HasValue) break;
                float r = UnityEngine.Random.value;
                var k = r < 0.45f ? PickupKind.Ammo : r < 0.66f ? PickupKind.Health : r < 0.72f ? PickupKind.BigHealth : r < 0.86f ? PickupKind.Armor : PickupKind.Grenade;
                Pickup.Create(ents, c.Value, k, 0, false);
            }
            // senjata di peta: maksimal 3 (jalanan kota chapter 2: 4) dan hanya yang belum dimiliki (sisanya dari peti/zombie);
            // jatah yang tidak terpakai menjadi kotak peluru. Rumah sakit menaruh senjatanya sendiri per lantai (HospitalWorld.Guns).
            if (Hospital) return;
            int guns = 3 + mission, placed = 0, cap = Street ? 4 : 3;
            for (int i = 0; i < guns; i++)
            {
                var w = WeaponId.Pistol;
                bool gun = placed < cap && Pickup.RandomWeapon(out w);
                var c = (i == 0 ? Pick(8f) : Pick(16f)) ?? Pick(Balance.LootMinDistStart);
                if (!c.HasValue) break;
                if (gun) { placed++; Pickup.CreateWeapon(ents, c.Value, w, false); }
                else Pickup.Create(ents, c.Value, PickupKind.Ammo, 0, false);
            }
        }

        // Zombie tambahan yang "tidur" di jalanan kota (bangun saat melihat/mendengar pemain).
        void SpawnHorde()
        {
            int mission = data.id > 0 ? data.id : 1;
            var cells = HordeCells(start, 16f);
            int packs = Street ? 34 : Balance.HordeBase + Balance.HordePerMission * (mission - 1); // jalanan chapter 2 jauh lebih pendek
            for (int i = 0; i < packs; i++) SpawnPack(cells, mission);
        }

        // Dipanggil saat Commander Gazz bergabung: WARNING, zombie jalan tol menyerbu masuk ke pos dalam jumlah banyak,
        // dan jalan yang sudah dilewati terisi zombie lagi.
        public void Repopulate() { StartCoroutine(TollRush()); StartCoroutine(Refill()); GunTower.Arm(); }

        System.Collections.IEnumerator TollRush()
        {
            yield return new WaitForSeconds(0.45f); AudioManager.I.Play("sfx_boss_roar", 0.5f, 0.05f, null, 0.8f); CameraRig.I?.Shake(0.10f, 0.6f); // raungan ratusan zombie dari kejauhan, tanah mulai bergetar
            yield return new WaitForSeconds(0.55f); // banner "COMMANDER GAZZ BERGABUNG" sempat terbaca
            if (!player || player.Dead) yield break;
            HUD.I?.Doom(); // tengkorak zombie + WARNING raksasa + sirene kiamat (sfx_doom_warning)
            AudioManager.I.Play("sfx_runner_screech", 0.7f, 0.1f); CameraRig.I?.Shake(0.45f, 1.2f);
            Siege.Open(); // terobosan pembuka: garis depan kewalahan, gerombolan menembus pagar sampai melewati tank (Siege.cs)
            // SERBUAN PEMBUKA: gerombolan raksasa langsung muncul di jalan tol tepat di depan gerbang dan menerjang masuk camp
            // hampir semuanya runner yang sangat kalap: langsung berlari menyerbu pos Commander. Dua gelombang beruntun (depan
            // gerbang lalu sedikit lebih jauh) dengan batas zombie aktif sementara lebih tinggi (TollRushOpeningCap) selama 25 dtk
            openingUntil = Time.time + 25f;
            StartCoroutine(HoldCamp());
            StartCoroutine(RoadHorde(7, 55f, 60f, 7f, 0f, Balance.TollRushOpeningFrenzy * 1.25f, 1)); // para pendobrak: raksasa paling depan membuka jalan
            StartCoroutine(RoadHorde(Balance.TollRushOpening / 2, 54f, 70f, 9f, 0.85f, Balance.TollRushOpeningFrenzy, 15));
            StartCoroutine(Later(2.2f, RoadHorde(Balance.TollRushOpening * 3 / 10, 57f, 82f, 12f, 0.9f, Balance.TollRushOpeningFrenzy, 13)));
            StartCoroutine(Later(5.5f, RoadHorde(Balance.TollRushOpening / 5, 60f, 88f, 14f, 0.7f, Balance.TollRushOpeningFrenzy, 8))); // gelombang ketiga: para raksasa
            StartCoroutine(Dread());
            // yang masih tidur di jalan tol ikut bangun dan menyerbu
            foreach (var e in Enemy.Alive.ToArray()) if (!e.Active && Enemy.ActiveCount < Balance.TollRushCap && massacre.Contains(e.transform.position) && ((Vector2)(e.transform.position - player.transform.position)).sqrMagnitude < 45f * 45f) e.Activate(false);
            // NONSTOP: serbuan tidak habis selama pemain masih di jalan tol. Tiap ~22 detik gelombang besar mendobrak masuk
            // (raungan tank, layar bergetar, puluhan zombie sekaligus) dan batas zombie hidup makin naik sampai maksimum.
            // KIAMAT: selain dari pintu bangunan, tiap gelombang gerombolan besar membanjir dari ujung timur jalan tol, dan
            // karung pasir + kawat berduri luar dijebol satu per satu (CampModel.Breach). Pagar listrik di belakangnya tidak pernah jebol, jadi
            // gerombolan selalu menerobos lewat gerbang tengah, sebagian langsung ke arah tank (Enemy.Raid).
            int burst = Balance.TollRushBurst, n = 0; float t0 = Time.time, nextWave = t0 + Balance.TollRushWaveEvery, nextBreach = t0 + 1.3f; int broke = 0;
            StartCoroutine(Later(8f, RoadHorde(Balance.TollRushHorde, 60f, 88f, 20f))); // banjir susulan dari ujung timur
            StartCoroutine(Later(17f, Say("MEREKA MENJEBOL GERBANG! SEMUANYA MUNDUR KE TANK!"))); StartCoroutine(Later(30f, Say("TAHAN DI TANK! JANGAN BIARKAN MEREKA MASUK LEBIH DALAM!")));
            Apocalypse = true; // selama serbuan: zombie tidak menjatuhkan barang & pesan "xx KILL!" tidak muncul (lebih ringan)
            try {
            while (player && !player.Dead) // TIDAK ADA HABISNYA. Pemain pergi dari jalan tol = jeda, kembali = serbuan lanjut lagi
            {
                if (!massacre.Contains(player.transform.position)) { Apocalypse = false; nextWave = Time.time + 2f; yield return new WaitForSeconds(0.4f); continue; }
                if (!Apocalypse) { Apocalypse = true; StartCoroutine(Dread()); }
                float heat = Mathf.Clamp01((Time.time - t0) / 90f); // makin lama makin ganas
                int cap = Mathf.RoundToInt(Mathf.Lerp(Balance.TollRushAlive, Balance.TollRushCap - 4, heat)); if (Holding) cap = Balance.HoldCap - 8;
                if (Time.time >= nextWave) // diukur dengan jam game (bukan dikurangi deltaTime per putaran: putaran ini menunggu ~0,1 dtk)
                {
                    nextWave = Time.time + (Holding ? Balance.HoldWaveEvery : Balance.TollRushWaveEvery); burst = Balance.TollRushWave;
                    AudioManager.I.Play("sfx_tank_roar", 1f, 0.08f); AudioManager.I.Play("sfx_runner_screech", 0.8f, 0.1f); CameraRig.I?.Shake(0.16f, 0.6f);
                    if (Holding) { if (hordes < 5) StartCoroutine(RoadHorde(Balance.HoldHorde, 56f, 80f, 15f, 0.74f, Balance.HoldFrenzy, 6)); } // menunggu bantuan udara: jauh lebih brutal
                    else if (hordes < 3) StartCoroutine(RoadHorde(Balance.TollRushHorde + Mathf.RoundToInt(30 * heat), 58f, 84f, 16f, 0.62f, Balance.TollRushFrenzy, 8));
                }
                if (Time.time >= nextBreach)
                {
                    nextBreach = Time.time + (++broke < 2 ? 1.5f : Balance.TollRushBreachEvery); // dua segmen di samping gerbang langsung didobrak
                    if (CampModel.Breach(this))
                    {
                        // tanpa WARNING kedua: peringatan kiamat (HUD.Doom) sudah tampil di awal serbuan
                        HUD.I?.Toast("JERUJI BESI JEBOL! TAHAN GERBANG TENGAH!", UIKit.Red);
                        AudioManager.I.Play("sfx_boss_charge_impact", 0.9f, 0.05f); AudioManager.I.Play("sfx_tank_slam", 0.9f, 0.08f); AudioManager.I.Play("sfx_tank_roar", 0.8f, 0.1f);
                        CameraRig.I?.Shake(0.25f, 0.6f);
                    }
                }
                int near = 0; foreach (var e in Enemy.Alive) if (e.Active && massacre.Contains(e.transform.position)) near++;
                if (near < cap && Enemy.ActiveCount < AliveCap)
                {
                    // keluar dari pintu bangunan di kiri-kanan jalan tol, cukup dekat supaya cepat sampai;
                    // banyak runner, semuanya kalap (lebih cepat) dan langsung menyerbu pos Commander
                    float r = UnityEngine.Random.value; var d = n % 10 == 7 ? Balance.Tank : r < 0.1f ? Balance.Bloater : r < 0.2f ? Balance.Crawler : r < 0.72f ? Balance.Runner : Balance.Walker;
                    if (SpawnDoors.Spawn(d, player.transform.position, 8f, 40f, out var z, q => massacre.Contains(q))) { n++; if (z) { z.Frenzy(Balance.TollRushFrenzy * (1f + 0.15f * heat)); Assault(z); z.Activate(false); } }
                }
                yield return new WaitForSeconds(burst-- > 0 || Holding ? 0.035f : UnityEngine.Random.Range(0.05f, 0.14f) * (1f - 0.4f * heat));
            }
            } finally { Apocalypse = false; }
        }

        // PERTAHANKAN CAMP: begitu peringatan kiamat mereda, alarm darurat meraung, Commander meminta bantuan lewat radio, dan hitung mundur
        // berjalan di atas layar (HUD) sampai bantuan udara tiba: dua helikopter serbu membantai zombie di luar camp sementara kamera mundur
        // (AirStrike), lalu Commander menyuruh pergi ke helipad. Hitungan berhenti sementara kalau pemain keluar dari area serbuan.
        // Sesudahnya serbuan tetap tanpa henti dan alarm terus berbunyi pelan di latar.
        const string HoldText = "PERTAHANKAN CAMP DAN LINDUNGI WARGA SIPIL";
        public float HoldLeft = -1f; bool alarmOn; // detik tersisa (-1 = tidak ada)
        bool holdScene; public bool HoldDone { get; private set; } // dari Commander direkrut sampai helikopter selesai / sesudahnya
        public bool NavHidden => holdScene && Apocalypse; // panah navigasi disembunyikan supaya fokus bertahan
        bool Holding => HoldLeft >= 0f;
        int AliveCap => Holding ? Balance.HoldCap : Time.time < openingUntil ? Balance.TollRushOpeningCap : Balance.TollRushCap;
        public float AlarmLevel => !alarmOn || !Apocalypse ? 0f : HoldLeft >= 0f ? Balance.AlarmLoud : Balance.AlarmLow;
        static void HoldObjective(bool on)
        {
            var ms = Mission.I; if (!ms) return; bool was = ms.objectiveOverride == HoldText; if (was == on) return;
            ms.objectiveOverride = on ? HoldText : null; HUD.I?.ObjectiveChanged();
        }
        System.Collections.IEnumerator HoldCamp()
        {
            holdScene = true; yield return new WaitForSeconds(HUD.DoomTime);
            if (!player || player.Dead) yield break;
            alarmOn = true; HoldLeft = Balance.HoldCamp; HoldObjective(true);
            StartCoroutine(Later(0.6f, Command("BANTU AKU PERTAHANKAN CAMP INI DAN LINDUNGI WARGA SIPIL!"))); StartCoroutine(Later(5f, Command("TAHAN HINGGA BANTUAN UDARA TIBA!")));
            AirStrike air = null;
            while (HoldLeft > 0f)
            {
                yield return null;
                if (!player || player.Dead) { HoldLeft = -1f; HoldObjective(false); yield break; }
                HoldObjective(Apocalypse); if (!Apocalypse) continue;
                HoldLeft -= Time.deltaTime;
                if (!air && HoldLeft <= AirStrike.Lead) air = AirStrike.Begin(this); // suara rotor terdengar lebih dulu
            }
            HoldLeft = -1f;
            while (air && !air.Finished) yield return null; // kamera memperlihatkan serangan udara
            holdScene = false; HoldDone = true; HoldObjective(false); // panah muncul lagi: "AMBIL KARTU AKSES LV 2"
            yield return new WaitForSeconds(1f); if (!player || player.Dead) yield break;
            yield return Command("TEMPAT LANDING DI AREA INI TERBATAS.");
            yield return new WaitForSeconds(3.2f); if (!player || player.Dead) yield break;
            yield return Command("PERGI KE HELIPAD, SEGERA!!!");
        }
        System.Collections.IEnumerator Command(string s) { HUD.I?.Radio("CMDR GAZZ", s, UIKit.Amber); yield break; }

        // suasana mencekam selama serbuan: kilat menyambar di atas jalan tol (dua kedipan), raungan bersahutan dari kejauhan, detak jantung
        System.Collections.IEnumerator Dread()
        {
            float t0 = Time.time, bolt = t0 + 1.4f, howl = t0 + 3f, beat = t0 + 4f; var cold = new Color(0.72f, 0.82f, 1f);
            yield return null;
            while (player && !player.Dead && (Apocalypse || Time.time < t0 + 1f))
            {
                Vector2 p = player.transform.position;
                if (Time.time >= bolt)
                {
                    bolt = Time.time + UnityEngine.Random.Range(6f, 13f); var at = p + new Vector2(UnityEngine.Random.Range(4f, 16f), UnityEngine.Random.Range(-4f, 8f));
                    FX.I.LightFlash(at, cold, 42f, 0.95f, 0.09f); yield return new WaitForSeconds(0.13f); FX.I.LightFlash(at, cold, 48f, 1.25f, 0.28f);
                    yield return new WaitForSeconds(0.35f); AudioManager.I.Play("sfx_explosion_2", 0.35f, 0.05f, null, 0.45f); CameraRig.I?.Shake(0.05f, 0.5f); // gemuruh guntur
                }
                if (Time.time >= howl) { howl = Time.time + UnityEngine.Random.Range(3.5f, 7f); AudioManager.I.Play(UnityEngine.Random.value < 0.3f ? "sfx_boss_roar" : UnityEngine.Random.value < 0.5f ? "sfx_tank_roar" : "sfx_runner_screech", 0.5f, 0.15f, p + new Vector2(UnityEngine.Random.Range(9f, 15f), UnityEngine.Random.Range(-8f, 8f)), 0.85f); }
                if (Time.time >= beat) { beat = Time.time + 1.25f; AudioManager.I.Play("sfx_heartbeat_low", 0.35f, 0f); }
                yield return null;
            }
        }

        // gerombolan membanjir dari jalan tol di timur gerbang (u0..u1 dari tepi barat zona, minimal `away` dari pemain),
        // langsung kalap menyerbu ke barat masuk camp
        float openingUntil; int hordes; // hordes = gelombang yang masih mengantre masuk (dibatasi supaya serbuan tanpa akhir tidak menumpuk)
        System.Collections.IEnumerator Later(float s, System.Collections.IEnumerator next) { yield return new WaitForSeconds(s); if (player && !player.Dead) yield return next; }
        System.Collections.IEnumerator Say(string s) { HUD.I?.Radio("CMDR GAZZ", s, UIKit.Red); yield break; }
        System.Collections.IEnumerator RoadHorde(int count, float u0, float u1, float away, float runners = 0.6f, float frenzy = Balance.TollRushFrenzy, int tankEvery = 9)
        {
            float ox = CampModel.O(this).x, xMin = ox + u0, xMax = Mathf.Min(ox + u1, massacre.xMax - 1.5f);
            if (xMax <= xMin) yield break;
            hordes++; try {
            for (int i = 0, tries = 0; i < count && tries < count * 6 && player && !player.Dead && massacre.Contains(player.transform.position); tries++)
            {
                if (Enemy.ActiveCount >= AliveCap) { tries--; yield return new WaitForSeconds(0.25f); continue; } // penuh: menunggu giliran
                bool seen = AirStrike.On; // kamera mundur: muncul di luar tepi kanan layar, lalu berlari masuk ke hujan rudal
                var c = new Vector2(seen ? UnityEngine.Random.Range(ox + 88f, Mathf.Min(ox + 108f, massacre.xMax - 1.5f)) : UnityEngine.Random.Range(xMin, xMax), UnityEngine.Random.Range(massacre.yMin + 1f, massacre.yMax - 1f));
                var cell = Cell(c);
                char q = At(cell.x, cell.y); if (q == 'c' || IsSolidChar(q) || Vector2.Distance(c, player.transform.position) < away) continue;
                float r = UnityEngine.Random.value;
                var d = i % tankEvery == Mathf.Min(4, tankEvery - 1) ? Balance.Tank : i % 19 == 11 ? Balance.Bloater : r < runners ? Balance.Runner : r < runners + 0.06f ? Balance.Crawler : Balance.Walker;
                var z = Enemy.Spawn(d, Center(cell.x, cell.y), false);
                if (z) { z.Frenzy(frenzy); if (d == Balance.Tank ? i % 3 == 1 : i % 37 == 20) z.Giant(); Assault(z); z.Activate(false); }
                i++;
                if (i % 10 == 0) yield return null; // dicicil supaya tidak tersendat
            }
            } finally { hordes--; }
        }

        // tugas zombie serbuan: menerobos gerbang tengah sampai dekat tank, menabrak pagar listrik, atau memburu pemain
        internal static void Assault(Enemy z)
        {
            z.horde = true; float r = UnityEngine.Random.value, raid = Siege.RaidShare; if (r < raid) z.Raid(); else if (r < raid + Siege.RushShare) z.Rush();
        }

        System.Collections.IEnumerator Refill()
        {
            yield return new WaitForSeconds(2.6f);
            if (!player || player.Dead) yield break;
            var cells = HordeCells(player.transform.position, 26f);
            for (int i = 0; i < Balance.ReturnHorde; i++) { SpawnPack(cells, 1); if (i % 3 == 2) yield return null; } // dicicil supaya tidak tersendat
        }

        // petak jalan yang boleh diisi: bukan arena boss, kamp, atau pos militer, dan tidak dekat titik `from`
        List<Vector2> HordeCells(Vector2 from, float minDist)
        {
            var bossR = data.hasBoss ? RoomById(data.bossRoom) : null; var cells = new List<Vector2>();
            for (int x = 1; x < W - 1; x++)
                for (int y = 1; y < H - 1; y++)
                {
                    if (grid[x, y] != '.') continue;
                    var c = Center(x, y);
                    var r = RoomAt(c);
                    if (r == null || r == bossR || camp.Contains(c) || (massacre.Contains(c) && c.x < CampModel.O(this).x + CampModel.SafeU + 4f) || Vector2.Distance(c, start) < 16f || Vector2.Distance(c, from) < minDist) continue;
                    cells.Add(c);
                }
            return cells;
        }

        void SpawnPack(List<Vector2> cells, int mission)
        {
            for (int tries = 0; tries < 30 && cells.Count > 0; tries++)
            {
                var c = cells[UnityEngine.Random.Range(0, cells.Count)];
                if (UnityEngine.Random.value > Mathf.Lerp(0.06f, 1f, (Vector2.Distance(c, start) - 18f) / 50f)) continue; // sekitar titik awal tetap sepi
                bool ok = true;
                foreach (var e in Enemy.Alive) if (((Vector2)e.transform.position - c).sqrMagnitude < 3.2f * 3.2f) { ok = false; break; }
                if (!ok) continue;
                float r = UnityEngine.Random.value;
                var def = mission >= 2 && r < 0.06f ? Balance.Tank : r < 0.15f ? Balance.Bloater : r < 0.3f ? Balance.Crawler : r < 0.5f ? Balance.Runner : Balance.Walker;
                Enemy.Spawn(def, c, false);
                // kadang bergerombol 2-3 ekor
                var c2 = c + UnityEngine.Random.insideUnitCircle.normalized * 0.9f;
                var cc = Cell(c2);
                if (UnityEngine.Random.value < 0.45f && At(cc.x, cc.y) == '.') Enemy.Spawn(Balance.Walker, c2, false);
                var c3 = c - UnityEngine.Random.insideUnitCircle.normalized * 0.9f;
                var c3c = Cell(c3);
                if (UnityEngine.Random.value < 0.2f && At(c3c.x, c3c.y) == '.') Enemy.Spawn(UnityEngine.Random.value < 0.5f ? Balance.Runner : Balance.Walker, c3, false);
                return;
            }
        }

        void FindSlideCells()
        {
            var strip = new List<Vector2Int>();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    char c = grid[x, y]; if ((c != 'D' && c != 'R' && c != 'B') || At(x - 1, y) == c || At(x, y - 1) == c) continue;
                    bool vertical = At(x, y + 1) == c; var cells = new List<Vector2Int>();
                    for (int i = 0; At(x + (vertical ? 0 : i), y + (vertical ? i : 0)) == c; i++) cells.Add(new Vector2Int(x + (vertical ? 0 : i), y + (vertical ? i : 0)));
                    if (Door.SlidePlan(this, cells, vertical, out _, out _, strip)) slideCells.UnionWith(strip);
                    else Debug.LogWarning("[DeadZone] Gerbang tanpa ruang geser di " + cells[0]);
                }
        }

        Door MakeDoor(Transform parent, int x, int y, char c, bool[,] done)
        {
            bool vertical = At(x, y + 1) == c;
            var cells = new List<Vector2Int>();
            int cx = x, cy = y;
            while (At(cx, cy) == c && !done[cx, cy])
            {
                cells.Add(new Vector2Int(cx, cy));
                done[cx, cy] = true;
                if (vertical) cy++; else cx++;
            }
            var kind = c == 'R' ? DoorKind.Red : c == 'B' ? DoorKind.Blue : DoorKind.Auto;
            return Door.Create(this, parent, cells, vertical, kind);
        }

        // ---------------------------------------------------------- flow field
        public void MarkFlowDirty() => flowDirty = true;

        public void SetCellBlocked(Vector2 p, bool b)
        {
            var c = Cell(p);
            flow.SetBlocked(c.x, c.y, b);
            flowDirty = true;
        }

        void Update()
        {
            if (!player) return;
            flowTimer -= Time.deltaTime;
            if (flowTimer <= 0 || flowDirty)
            {
                foreach (var d in doors)
                    foreach (var c in d.cells) flow.SetBlocked(c.x, c.y, d.BlocksPath);
                var pc = Cell(player.transform.position);
                flow.Compute(pc.x, pc.y);
                if (bossFlow != null && boss && boss.Awake && !boss.IsDead) bossFlow.Compute(pc.x, pc.y);
                flowTimer = Balance.FlowInterval;
                flowDirty = false;
            }
        }
    }
}
