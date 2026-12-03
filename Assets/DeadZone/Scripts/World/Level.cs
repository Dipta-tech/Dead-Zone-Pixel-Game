using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace DeadZone
{
    [Serializable] public class RoomJson { public string id, name; public int x, y, w, h; }
    [Serializable] public class AmbushJson { public string id, room; public int walkers, runners, tanks; }
    [Serializable] public class ObjectiveJson { public string type, param, text, target; }
    [Serializable]
    public class LevelJson
    {
        public int id; public string name, theme, briefing, music;
        public int width, height;
        public RoomJson[] rooms; public AmbushJson[] ambush; public ObjectiveJson[] objectives;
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
        public LevelJson data;
        public int W, H;
        public char[,] grid;
        public FlowField flow;
        public FlowField bossFlow; // rintangan diperbesar 2 sel untuk badan boss yang besar
        public readonly List<Room> rooms = new List<Room>();
        public readonly List<Door> doors = new List<Door>();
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
            var txt = Resources.Load<TextAsset>($"Levels/Mission0{mission}");
            var js = Resources.Load<TextAsset>($"Levels/Mission0{mission}_meta");
            data = JsonUtility.FromJson<LevelJson>(js.text);
            W = data.width; H = data.height;
            var lines = txt.text.Replace("\r", "").Split('\n');
            grid = new char[W, H];
            for (int gy = 0; gy < H; gy++)
                for (int x = 0; x < W; x++)
                {
                    int row = H - 1 - gy;
                    string line = row < lines.Length ? lines[row] : "";
                    grid[x, gy] = x < line.Length ? line[x] : ' ';
                }
            foreach (var r in data.rooms)
            {
                var rect = new Rect(r.x, H - (r.y + r.h), r.w, r.h);
                rooms.Add(new Room { id = r.id, name = r.name, rect = rect, interior = new Rect(rect.x + 1, rect.y + 1, rect.width - 2, rect.height - 2) });
            }
            BuildTiles();
            BuildLights();
            flow = new FlowField(W, H);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    flow.SetBlocked(x, y, IsSolidChar(grid[x, y]));
            BuildEntities();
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

        public static bool IsSolidChar(char c) => c == '#' || c == '%' || c == ' ' || c == 'o' || c == 'C';
        public char At(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? ' ' : grid[x, y];
        public static Vector2 Center(int x, int y) => new Vector2(x + 0.5f, y + 0.5f);
        public static Vector2Int Cell(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));

        public Room RoomAt(Vector2 p)
        {
            foreach (var r in rooms) if (r.interior.Contains(p)) return r;
            return null;
        }

        public Room RoomById(string id) => rooms.Find(r => r.id == id);

        // ------------------------------------------------------------------ tiles
        Tilemap NewTilemap(Transform grid, string n, int order, bool collide)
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

        static Tile T(Sprite s, bool collide)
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
            globalLight.intensity = 0.22f;
            globalLight.color = new Color32(0x8A, 0xA0, 0xC8, 255);
            Color roomCol = data.theme == "lab" ? new Color(0.75f, 0.85f, 1f) : data.theme == "reactor" ? new Color(1f, 0.55f, 0.35f) : new Color(0.7f, 0.8f, 1f);
            foreach (var r in rooms)
            {
                var l = LightKit.Make("RoomLight " + r.id, transform, Light2D.LightType.Point);
                l.transform.position = r.interior.center;
                l.pointLightOuterRadius = Mathf.Max(r.interior.width, r.interior.height) * 0.55f;
                l.pointLightInnerRadius = l.pointLightOuterRadius * 0.15f;
                l.intensity = 0.34f;
                l.falloffIntensity = 0.6f;
                l.color = roomCol;
                r.light = l;
            }
        }

        // ----------------------------------------------------------------- objek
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
                        case 'X': if (xMin == null || x < xMin.Value.x || (x == xMin.Value.x && y < xMin.Value.y)) xMin = new Vector2Int(x, y); break;
                        case 'r': keycards.Add(Keycard.Create(ents, pos, true)); break;
                        case 'b': keycards.Add(Keycard.Create(ents, pos, false)); break;
                        case 'S': vents.Add(SpawnVent.Create(ents, pos)); break;
                        case 'C': crates.Add(Crate.Create(ents, pos)); break;
                        case 'o': Barrel.Create(ents, pos); break;
                        case '+': Pickup.Create(ents, pos, PickupKind.Health, 0, false); break;
                        case 'a': Pickup.Create(ents, pos, PickupKind.Ammo, 0, false); break;
                        case 'v': Pickup.Create(ents, pos, PickupKind.Armor, 0, false); break;
                        case 'w': Enemy.Spawn(Balance.Walker, pos, false); break;
                        case 'q': Enemy.Spawn(Balance.Runner, pos, false); break;
                        case 'T': Enemy.Spawn(Balance.Tank, pos, false); break;
                        case 'M': bossPos = pos; break;
                        case 'D':
                        case 'R':
                        case 'B':
                            if (!doneDoor[x, y]) doors.Add(MakeDoor(ents, x, y, c, doneDoor));
                            break;
                    }
                }
            if (xMin.HasValue) extraction = Extraction.Create(ents, new Vector2(xMin.Value.x + 2f, xMin.Value.y + 2f));

            foreach (var d in doors)
                foreach (var r in rooms)
                    if (r.rect.Overlaps(d.Bounds)) d.rooms.Add(r);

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

            player = Player.Create(transform, start);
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
            return Door.Create(parent, cells, vertical, kind);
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
