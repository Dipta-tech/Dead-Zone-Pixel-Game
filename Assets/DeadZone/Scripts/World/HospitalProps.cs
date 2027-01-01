using System;
using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Perabot rumah sakit chapter 2, semua mesh dari kode. Ruang model: +y = depan (menghadap ke ruangan), -y = punggung (menempel
    // dinding), tinggi h = -z. Penataan per jenis ruangan (Furnish) menjaga ambang pintu & jalur tetap kosong; sel yang tertutup
    // perabot ditandai 'c' supaya zombie memutarinya, dan tiap perabot padat diberi collider kotak.
    public static partial class HospitalWorld
    {
        static readonly Color Steel = G(156, 160, 164, 0.35f), SteelD = G(92, 96, 100, 0.4f), Chrome = G(196, 200, 204, 0.15f), Lam = G(206, 198, 180),
            Sheet = G(226, 228, 222), Blue = G(70, 112, 150), Vinyl = G(58, 92, 128), Black = G(24, 24, 26), Rubber = G(34, 34, 36), RedC = G(176, 30, 28),
            Plastic = G(222, 222, 216), Green = G(60, 132, 96), Yellow = G(226, 184, 36), Blood = G(96, 8, 8);
        static readonly List<Rect> pits = new List<Rect>(); // lubang tangga darurat: lantai tidak digambar di sini

        static void Bx(MB b, float x, float y, float h, float sx, float sy, float sz, Color c, float mat = 0f) => CarModel.Box(b, P(x, y, h), new Vector3(sx, sy, sz), c, mat);
        static void Cy(MB b, float x0, float y0, float h0, float x1, float y1, float h1, float r, Color c, int seg = 8, float r1 = -1f) => CarModel.Cyl(b, P(x0, y0, h0), P(x1, y1, h1), r, r1 < 0f ? r : r1, c, seg);
        static void Bl(MB b, float x, float y, float h, float rx, float ry, float rz, Color c, int seg = 10, float mat = 0f) => CarModel.Ball(b, P(x, y, h), new Vector3(rx, ry, rz), c, mat, seg);
        static void Wheel(MB b, float x, float y, float r = 0.05f) { Cy(b, x, y, r * 2.2f, x, y, r * 1.2f, 0.012f, Chrome, 5); Cy(b, x - 0.02f, y, r, x + 0.02f, y, r, r, Rubber, 8); }

        // kain menutup permukaan sx*sy setinggi h, sisi kiri-kanan menggantung `hang`; bump(u, v) = tonjolan (badan di bawah selimut)
        static void Cloth(MB b, float cx, float cy, float sx, float sy, float h, float hang, Color col, int seed, Func<float, float, float> bump = null, float blood = 0f)
        {
            const int nx = 12, ny = 18; float ex = hang / sx;
            Vector3 Pos(int i, int j)
            {
                float u = -0.5f - ex + (1f + 2f * ex) * i / nx, v = -0.5f + j / (float)ny;
                float over = Mathf.Max(0f, Mathf.Abs(u) - 0.5f) * sx, x = cx + (over > 0f ? Mathf.Sign(u) * (0.5f * sx + over * 0.18f) : u * sx), y = cy + v * sy;
                float z = h - over * 1.05f + (Mathf.PerlinNoise(u * 4.1f + seed, v * 5.3f + seed * 0.7f) - 0.5f) * 0.07f + (bump != null && over <= 0f ? bump(u, v) : 0f);
                if (over > 0f) z -= Mathf.Sin(v * 17f + seed) * 0.02f;
                return P(x, y, z);
            }
            int s0 = b.v.Count;
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                {
                    var p = Pos(i, j); var du = Pos(Mathf.Min(nx, i + 1), j) - Pos(Mathf.Max(0, i - 1), j); var dv = Pos(i, Mathf.Min(ny, j + 1)) - Pos(i, Mathf.Max(0, j - 1));
                    float n1 = Mathf.PerlinNoise(i * 0.4f + seed * 1.3f, j * 0.3f), n2 = Mathf.PerlinNoise(i * 0.9f + seed, j * 0.8f + 7f);
                    var c = col * (0.84f + 0.22f * n1); c.a = col.a;
                    if (blood > 0f) c = Color.Lerp(c, Color.Lerp(Blood, G(150, 20, 20), n2), Mathf.Clamp01((n2 + n1 * 0.4f - 1.12f + blood) * 5f));
                    b.Add(p, Vector3.Cross(du, dv).normalized, c);
                }
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++) { int a = s0 + j * (nx + 1) + i; b.Tri(a, a + 1, a + nx + 2); b.Tri(a, a + nx + 2, a + nx + 1); }
            CarModel.Tag(b, s0, 4f); // bahan kain
        }
        static float BodyBump(float u, float v) // badan telentang di bawah kain: kepala di v = -0.5
        {
            float head = Mathf.Exp(-((u * u) / 0.012f + Mathf.Pow(v + 0.36f, 2) / 0.004f)) * 0.15f;
            float torso = Mathf.Exp(-((u * u) / 0.05f + Mathf.Pow(v + 0.08f, 2) / 0.03f)) * 0.17f;
            float legs = Mathf.Exp(-(Mathf.Pow(Mathf.Abs(u) - 0.09f, 2) / 0.006f + Mathf.Pow(v - 0.26f, 2) / 0.04f)) * 0.10f;
            float feet = Mathf.Exp(-(Mathf.Pow(Mathf.Abs(u) - 0.1f, 2) / 0.004f + Mathf.Pow(v - 0.46f, 2) / 0.002f)) * 0.12f;
            return Mathf.Max(Mathf.Max(head, torso), Mathf.Max(legs, feet));
        }

        // ------------------------------------------------------------ penataan
        static bool Place(string kind, Vector2 c, float rot, Vector2 size, bool solid = true, string text = null, float margin = 0.12f)
        {
            bool turn = Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(rot, 0f)) - 90f) < 1f;
            var s = turn ? new Vector2(size.y, size.x) : size; var r = new Rect(c - s * 0.5f, s);
            if (solid)
            {
                for (int x = Mathf.FloorToInt(r.xMin - margin); x <= Mathf.FloorToInt(r.xMax + margin - 0.001f); x++)
                    for (int y = Mathf.FloorToInt(r.yMin - margin); y <= Mathf.FloorToInt(r.yMax + margin - 0.001f); y++)
                        if (!Plain(x, y) || keep[x, y]) return false;
                var inner = new Rect(r.xMin + 0.22f, r.yMin + 0.22f, r.width - 0.44f, r.height - 0.44f);
                for (int x = Mathf.FloorToInt(r.xMin); x <= Mathf.FloorToInt(r.xMax - 0.001f); x++)
                    for (int y = Mathf.FloorToInt(r.yMin); y <= Mathf.FloorToInt(r.yMax - 0.001f); y++)
                        if (inner.Overlaps(new Rect(x, y, 1, 1))) lv.grid[x, y] = 'c';
            }
            else { var q = Level.Cell(c); if (!Open(q.x, q.y)) return false; }
            items.Add(new Item { kind = kind, pos = c, rot = rot, size = size, solid = solid, text = text, seed = rnd.Next(1000) });
            return true;
        }
        static Vector2 Fwd(float rot) => Rot(Vector2.up, rot);
        static Vector2 Side(float rot) => Rot(Vector2.right, rot);
        // benda menempel dinding (tanpa collider): pos = titik di muka dinding
        static void OnWall(string kind, Vector2 at, float rot, string text = null) { items.Add(new Item { kind = kind, pos = at, rot = rot, solid = false, text = text, seed = rnd.Next(1000) }); }

        static void Furnish()
        {
            foreach (var room in lv.rooms)
            {
                string k = KindOf(room.id); var it = room.interior;
                switch (k)
                {
                    case "ward": Ward(it, false, false); break;
                    case "icu": Ward(it, true, false); break;
                    case "iso": Ward(it, false, true); break;
                    case "or": Operating(it); break;
                    case "radio": Radiology(it); break;
                    case "wait": Waiting(it); break;
                    case "pharm": Pharmacy(it); break;
                    case "store": if (room.name.Contains("ARSIP")) Archive(it); else Storage(it); break;
                    case "lab": Lab(it); break;
                    case "staff": Staff(it); break;
                    case "morgue": Morgue(it); break;
                    case "lobby": if (room.id == "1L") MainLobby(it); else Lobby(it); break;
                    case "foyer": Foyer(it); break;
                    case "stairs": Stairs(it); break;
                    case "svc": Service(it); break;
                    case "tech": Tech(it); break;
                    case "vhall": VHall(it); break;
                    case "elec": Elec(it); break;
                    case "gen": Gen(it); break;
                    case "hall": if (room.id == Squad4) PoliceHall(it); else Hall(it); break;
                    case "hallv": HallV(it); break;
                    case "roof": Roof(it); break;
                }
                if (k != "roof" && k != "hall" && k != "vhall" && k != "hallv" && k != "elec")
                {
                    Dress(it, k); if (!Roomy(k)) Dress(it, k); // lobi & ruang tunggu: satu putaran isian dinding saja supaya lega dilewati
                    Center(it, k); Decor(it, k);
                }
                if (k != "roof" && k != "stairs") Litter(it, k);
            }
        }

        // ---- isian dinding: setelah perabot utama ruangan, sisa dinding diisi barang yang wajar untuk jenis ruangannya (nakas, lemari,
        // kardus, tabung oksigen, troli...). Place menolak yang bertabrakan / menutup pintu, jadi hanya celah kosong yang terisi.
        struct Fill { public string kind, text; public float w, d; public bool solid, along; }
        // ruangan yang harus lega (banyak dilewati & tempat bertarung): perabot lebih jarang, tanpa kursi roda/brankar berserakan
        static bool Roomy(string k) => k == "lobby" || k == "foyer" || k == "wait";
        static Fill Fi(string k, float w, float d, bool solid = true, bool along = false, string text = null) => new Fill { kind = k, w = w, d = d, solid = solid, along = along, text = text };
        static Fill[] PoolOf(string k)
        {
            switch (k)
            {
                case "ward": case "iso": return new[] { Fi("cab", 0.55f, 0.5f), Fi("iv", 0.4f, 0.4f, false), Fi("chair", 0.55f, 0.55f, false), Fi("bin", 0.45f, 0.45f), Fi("oxy1", 0.4f, 0.4f), Fi("linen", 0.9f, 0.6f), Fi("wheelchair", 0.7f, 0.95f), Fi("wardrobe", 0.92f, 0.58f), Fi("wardrobe", 0.92f, 0.58f), Fi("pilltrolley", 0.75f, 0.55f), Fi("sanit", 0.36f, 0.3f, false), Fi("biobin", 0.6f, 0.6f), Fi("overbed", 0.95f, 0.5f), Fi("monitor", 0.5f, 0.5f), Fi("crash", 0.75f, 0.6f) };
                case "icu": return new[] { Fi("cab", 0.55f, 0.5f), Fi("iv", 0.4f, 0.4f, false), Fi("oxy1", 0.4f, 0.4f), Fi("crash", 0.75f, 0.6f), Fi("vent", 0.6f, 0.6f), Fi("pilltrolley", 0.75f, 0.55f), Fi("sanit", 0.36f, 0.3f, false), Fi("biobin", 0.6f, 0.6f), Fi("linen", 0.9f, 0.6f), Fi("trolley", 0.9f, 0.5f), Fi("monitor", 0.5f, 0.5f), Fi("ultrasound", 0.62f, 0.8f) };
                case "or": return new[] { Fi("trolley", 0.9f, 0.5f), Fi("crash", 0.75f, 0.6f), Fi("oxy1", 0.4f, 0.4f), Fi("bin", 0.45f, 0.45f), Fi("biobin", 0.6f, 0.6f), Fi("iv", 0.4f, 0.4f, false), Fi("glasscab", 2.2f, 0.5f), Fi("linen", 0.9f, 0.6f), Fi("monitor", 0.5f, 0.5f), Fi("ultrasound", 0.62f, 0.8f) };
                case "radio": return new[] { Fi("shelf", 2.2f, 0.55f), Fi("filecab", 0.5f, 0.64f), Fi("chair", 0.55f, 0.55f, false), Fi("bin", 0.45f, 0.45f), Fi("wheelchair", 0.7f, 0.95f), Fi("linen", 0.9f, 0.6f), Fi("boxes", 0.9f, 0.9f), Fi("ultrasound", 0.62f, 0.8f), Fi("recordrack", 2.0f, 0.5f), Fi("exam", 0.75f, 1.95f, true, true) };
                case "wait": return new[] { Fi("seats", 2.6f, 0.75f), Fi("plant", 0.55f, 0.55f), Fi("bin", 0.45f, 0.45f), Fi("water", 0.45f, 0.45f), Fi("sanit", 0.36f, 0.3f, false) };
                case "pharm": return new[] { Fi("shelf", 2.2f, 0.55f), Fi("boxes", 0.9f, 0.9f), Fi("filecab", 0.5f, 0.64f), Fi("pilltrolley", 0.75f, 0.55f), Fi("fridge", 0.9f, 0.75f), Fi("bin", 0.45f, 0.45f) };
                case "store": return new[] { Fi("shelf", 2.2f, 0.55f), Fi("boxes", 0.9f, 0.9f), Fi("boxes", 0.9f, 0.9f), Fi("linen", 0.9f, 0.6f), Fi("oxy1", 0.4f, 0.4f), Fi("wheelchair", 0.7f, 0.95f), Fi("gurney", 0.75f, 2.2f, true, true, "sheet"), Fi("filecab", 0.5f, 0.64f), Fi("ladder", 0.62f, 0.8f), Fi("recordrack", 2.0f, 0.5f) };
                case "lab": return new[] { Fi("labbench", 2.6f, 0.8f), Fi("fridge", 0.9f, 0.75f), Fi("filecab", 0.5f, 0.64f), Fi("bin", 0.45f, 0.45f), Fi("biobin", 0.6f, 0.6f), Fi("shelf", 2.2f, 0.55f), Fi("chair", 0.55f, 0.55f, false), Fi("pcdesk", 1.8f, 0.8f) };
                case "staff": return new[] { Fi("filecab", 0.5f, 0.64f), Fi("filecab", 0.5f, 0.64f), Fi("locker", 0.58f, 0.55f), Fi("desk", 1.7f, 0.8f), Fi("pcdesk", 1.8f, 0.8f), Fi("plant", 0.55f, 0.55f), Fi("bin", 0.45f, 0.45f), Fi("water", 0.45f, 0.45f), Fi("wardrobe", 0.92f, 0.58f), Fi("shelf", 2.2f, 0.55f), Fi("recordrack", 2.0f, 0.5f), Fi("exam", 0.75f, 1.95f, true, true) };
                case "morgue": return new[] { Fi("gurney", 0.75f, 2.2f, true, true, "bag"), Fi("gurney", 0.75f, 2.2f, true, true, "sheet"), Fi("trolley", 0.9f, 0.5f), Fi("bin", 0.45f, 0.45f), Fi("biobin", 0.6f, 0.6f), Fi("shelf", 2.2f, 0.55f), Fi("linen", 0.9f, 0.6f) };
                case "lobby": case "foyer": return new[] { Fi("seats", 2.6f, 0.75f), Fi("plant", 0.55f, 0.55f), Fi("bin", 0.45f, 0.45f), Fi("water", 0.45f, 0.45f), Fi("sanit", 0.36f, 0.3f, false) };
                case "svc": case "stairs": return new[] { Fi("boxes", 0.9f, 0.9f), Fi("linen", 0.9f, 0.6f), Fi("gurney", 0.75f, 2.2f, true, true, "sheet"), Fi("wheelchair", 0.7f, 0.95f), Fi("bin", 0.45f, 0.45f), Fi("oxy1", 0.4f, 0.4f) };
                case "tech": case "gen": return new[] { Fi("toolcab", 2.2f, 0.6f), Fi("shelf", 2.2f, 0.55f), Fi("boxes", 0.9f, 0.9f), Fi("drum", 1.1f, 1.1f), Fi("reel", 0.95f, 0.8f), Fi("ladder", 0.62f, 0.8f), Fi("filecab", 0.5f, 0.64f), Fi("server", 0.66f, 0.92f) };
            }
            return null;
        }
        static void Dress(Rect r, string k)
        {
            var pool = PoolOf(k); if (pool == null) return;
            for (int side = 0; side < 4; side++)
            {
                bool horiz = side == 0 || side == 3; float len = horiz ? r.width : r.height, t = 0.3f + Rf(0f, 0.7f);
                while (t < len - 0.5f)
                {
                    var f = pool[rnd.Next(pool.Length)];
                    float run = f.along ? f.d : f.w, depth = f.along ? f.w : f.d;
                    if (t + run > len - 0.2f || R01() < (Roomy(k) ? 0.45f : 0.1f)) { t += Roomy(k) ? 1.4f : 0.6f; continue; }
                    float c = t + run * 0.5f, off = depth * 0.5f + 0.04f; Vector2 pos; float rot;
                    if (side == 0) { pos = new Vector2(r.xMin + c, r.yMin + off); rot = 0f; }
                    else if (side == 1) { pos = new Vector2(r.xMin + off, r.yMin + c); rot = -90f; }
                    else if (side == 2) { pos = new Vector2(r.xMax - off, r.yMin + c); rot = 90f; }
                    else { pos = new Vector2(r.xMin + c, r.yMax - off); rot = 180f; }
                    if (f.along) rot += 90f; else if (!f.solid || f.kind == "wheelchair") rot += Rf(-25f, 25f);
                    if (!f.solid) { var q = Level.Cell(pos); if (!Plain(q.x, q.y)) { t += 0.6f; continue; } } // barang kecil tanpa collider jangan menembus perabot
                    if (Place(f.kind, pos, rot, new Vector2(f.w, f.d), f.solid, f.text, 0.05f)) t += run + (Roomy(k) ? 1.2f + Rf(0f, 1.6f) : 0.25f + Rf(0f, 0.7f)); else t += 0.6f;
                }
            }
        }
        // ---- isian tengah ruangan: grid jarang (ada lorong jalan di antaranya), tidak di depan pintu, isinya sesuai jenis ruangan
        static Fill[] CenterPool(string k)
        {
            switch (k)
            {
                case "ward": case "iso": return new[] { Fi("monitor", 0.5f, 0.5f), Fi("wheelchair", 0.7f, 0.95f), Fi("iv", 0.4f, 0.4f, false), Fi("pilltrolley", 0.75f, 0.55f), Fi("oxy1", 0.4f, 0.4f) };
                case "icu": return new[] { Fi("monitor", 0.5f, 0.5f), Fi("crash", 0.75f, 0.6f), Fi("vent", 0.6f, 0.6f), Fi("ultrasound", 0.62f, 0.8f), Fi("trolley", 0.9f, 0.5f) };
                case "or": return new[] { Fi("trolley", 0.9f, 0.5f), Fi("monitor", 0.5f, 0.5f), Fi("ultrasound", 0.62f, 0.8f), Fi("iv", 0.4f, 0.4f, false), Fi("crash", 0.75f, 0.6f) };
                case "radio": return new[] { Fi("exam", 0.75f, 1.95f), Fi("ultrasound", 0.62f, 0.8f), Fi("monitor", 0.5f, 0.5f), Fi("wheelchair", 0.7f, 0.95f), Fi("gurney", 0.75f, 2.2f, true, false, "sheet") };
                case "lab": return new[] { Fi("labbench", 2.6f, 0.8f), Fi("trolley", 0.9f, 0.5f), Fi("fridge", 0.9f, 0.75f), Fi("chair", 0.55f, 0.55f, false) };
                case "staff": return new[] { Fi("table", 1.2f, 0.6f), Fi("exam", 0.75f, 1.95f), Fi("recordrack", 2.0f, 0.5f), Fi("desk", 1.7f, 0.8f), Fi("chair", 0.55f, 0.55f, false), Fi("monitor", 0.5f, 0.5f) };
                case "store": return new[] { Fi("shelf", 2.2f, 0.55f), Fi("recordrack", 2.0f, 0.5f), Fi("boxes", 0.9f, 0.9f), Fi("linen", 0.9f, 0.6f), Fi("gurney", 0.75f, 2.2f, true, false, null), Fi("wheelchair", 0.7f, 0.95f) };
                case "pharm": return new[] { Fi("island", 2.2f, 1.05f), Fi("boxes", 0.9f, 0.9f), Fi("pilltrolley", 0.75f, 0.55f), Fi("fridge", 0.9f, 0.75f) };
                case "wait": case "lobby": case "foyer": return new[] { Fi("seats", 2.6f, 0.75f), Fi("plant", 0.55f, 0.55f), Fi("table", 1.2f, 0.6f) };
                case "morgue": return new[] { Fi("autopsy", 0.85f, 2.2f), Fi("gurney", 0.75f, 2.2f, true, false, "bag"), Fi("gurney", 0.75f, 2.2f, true, false, "sheet"), Fi("trolley", 0.9f, 0.5f) };
                case "tech": case "gen": return new[] { Fi("workbench", 2.0f, 0.8f), Fi("drum", 1.1f, 1.1f), Fi("reel", 0.95f, 0.8f), Fi("toolcab", 2.2f, 0.6f), Fi("boxes", 0.9f, 0.9f) };
                case "svc": return new[] { Fi("boxes", 0.9f, 0.9f), Fi("linen", 0.9f, 0.6f), Fi("gurney", 0.75f, 2.2f, true, false, "sheet") };
            }
            return null;
        }
        static bool NearDoor(Vector2 p, float d)
        {
            foreach (var g in gaps)
            {
                float c = (g.x0 + g.x1 + 1) * 0.5f; var q = g.vert ? new Vector2(g.y + 0.5f, c) : new Vector2(c, g.y + 0.5f);
                if ((q - p).sqrMagnitude < d * d) return true;
            }
            return false;
        }
        static void Center(Rect r, string k)
        {
            var pool = CenterPool(k); if (pool == null) return;
            bool roomy = Roomy(k); float M = roomy ? 2.2f : 1.6f, SX = roomy ? 5.2f : 3.2f, SY = roomy ? 4.6f : 2.9f; // lobi: grid jauh lebih jarang
            var a = new Rect(r.xMin + M, r.yMin + M, r.width - 2f * M, r.height - 2f * M);
            if (a.width < 0.5f || a.height < 0.5f) return;
            int nx = Mathf.Max(1, Mathf.RoundToInt(a.width / SX) + 1), ny = Mathf.Max(1, Mathf.RoundToInt(a.height / SY) + 1);
            for (int iy = 0; iy < ny; iy++)
                for (int ix = 0; ix < nx; ix++)
                {
                    if (R01() < (roomy ? 0.5f : 0.2f)) continue;
                    var pos = new Vector2(nx == 1 ? a.center.x : a.xMin + a.width * ix / (nx - 1), ny == 1 ? a.center.y : a.yMin + a.height * iy / (ny - 1)) + new Vector2(Rf(-0.3f, 0.3f), Rf(-0.25f, 0.25f));
                    if (NearDoor(pos, 2.8f)) continue;
                    for (int tr = 0; tr < 3; tr++)
                    {
                        var f = pool[rnd.Next(pool.Length)];
                        float rot = f.solid && f.kind != "wheelchair" ? rnd.Next(4) * 90f : Rf(0f, 360f);
                        if (!f.solid) { var q = Level.Cell(pos); if (!Plain(q.x, q.y)) break; }
                        if (Place(f.kind, pos, rot, new Vector2(f.w, f.d), f.solid, f.text, 0.3f)) break;
                    }
                }
        }

        // ruang arsip: rak rekam medis berderet (lorong di antaranya), troli map, meja petugas
        static void Archive(Rect r)
        {
            for (float y = r.yMax - 0.3f; y > r.yMin + 1.6f; y -= 2.2f)
                for (float x = r.xMin + 1.3f; x < r.xMax - 1.1f; x += 2.3f) Place("recordrack", new Vector2(x, y), 180f, new Vector2(2.0f, 0.5f), true, null, 0.05f);
            Place("desk", new Vector2(r.xMax - 1.2f, r.yMin + 0.6f), 0f, new Vector2(1.7f, 0.8f));
            Place("pilltrolley", new Vector2(r.center.x, r.yMin + 0.6f), 0f, new Vector2(0.75f, 0.55f));
            Place("boxes", new Vector2(r.xMin + 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
        }

        // hiasan dinding utara (sisi yang menghadap kamera): poster kesehatan, papan pengumuman, APAR, jam, lemari obat dinding,
        // rambu tegangan tinggi di ruang teknik. Tidak di celah pintu, kusen lift, atau dekat hiasan lain.
        static void Decor(Rect r, string k)
        {
            string[] pool = k == "tech" || k == "gen" ? new[] { "hvsign", "extinguisher", "poster", "board" }
                : k == "staff" ? new[] { "board", "poster", "clock", "extinguisher" }
                : k == "ward" || k == "icu" || k == "iso" || k == "or" || k == "lab" ? new[] { "poster", "poster", "medcab", "extinguisher", "clock", "board" }
                : new[] { "poster", "poster", "extinguisher", "board", "clock" };
            int wy = Mathf.FloorToInt(r.yMax + 0.01f);
            for (float x = r.xMin + 1.0f + Rf(0f, 1f); x < r.xMax - 1.0f; x += Rf(1.9f, 3.0f))
            {
                if (R01() < 0.3f) continue;
                int x0 = Mathf.FloorToInt(x - 0.5f), x1 = Mathf.FloorToInt(x + 0.5f);
                if (!IsWall(x0, wy) || !IsWall(x1, wy) || shaft.Contains(new Vector2Int(x0, wy)) || shaft.Contains(new Vector2Int(x1, wy))) continue;
                bool near = false;
                foreach (var it in items) if (!it.solid && Mathf.Abs(it.pos.y - r.yMax) < 0.1f && Mathf.Abs(it.pos.x - x) < 1.2f) { near = true; break; }
                if (!near) OnWall(pool[rnd.Next(pool.Length)], new Vector2(x, r.yMax), 180f);
            }
        }

        // sampah medis di lantai: kertas, botol obat, kasa berdarah, pecahan kaca, kantong infus, suntikan (tanpa collider)
        static void Litter(Rect r, string k)
        {
            int n = Mathf.RoundToInt(r.width * r.height / (k == "hall" ? 4f : 5.5f));
            for (int i = 0, t = 0; i < n && t < n * 6; t++)
            {
                var p = new Vector2(Rf(r.xMin + 0.4f, r.xMax - 0.4f), Rf(r.yMin + 0.4f, r.yMax - 0.4f));
                var q = Level.Cell(p); if (!Plain(q.x, q.y) || InPit(q.x, q.y)) continue;
                items.Add(new Item { kind = "debris", pos = p, rot = Rf(0f, 360f), solid = false, seed = rnd.Next(1000) }); i++;
            }
        }

        static void Bed(Vector2 c, float rot, bool icu, int v = -1)
        {
            if (!Place("bed", c, rot, new Vector2(1.15f, 2.45f), true, v < 0 ? null : v.ToString())) return;
            var f = Fwd(rot); var s = Side(rot); var head = c - f * 0.95f;
            Place("cab", head + s * 0.95f, rot, new Vector2(0.55f, 0.5f));
            if (icu) { Place("monitor", head - s * 1.0f, rot, new Vector2(0.5f, 0.5f)); Place("vent", head - s * 1.0f + f * 0.85f, rot, new Vector2(0.6f, 0.6f)); }
            else { Place("iv", head - s * 0.85f + f * 0.25f, rot, new Vector2(0.4f, 0.4f), false); if (R01() < 0.45f) Place("monitor", head - s * 1.0f + f * 0.9f, rot, new Vector2(0.5f, 0.5f)); }
            if (R01() < 0.8f) Place("overbed", c + f * 0.75f + s * 0.92f, rot, new Vector2(0.95f, 0.5f));          // meja makan pasien
            if (!icu && R01() < 0.6f) Place("chair", c - s * 1.05f + f * 0.9f, rot + Rf(-40f, 40f), new Vector2(0.55f, 0.55f), false); // kursi penunggu
            if (icu && R01() < 0.7f) Place("oxy1", c + f * 0.2f + s * 0.95f, rot, new Vector2(0.4f, 0.4f));
        }

        static void Ward(Rect r, bool icu, bool iso)
        {
            float sp = icu ? 3.7f : iso ? 4.4f : 3.2f; int n = Mathf.Max(1, Mathf.FloorToInt((r.width - 0.8f) / sp)); float x0 = r.center.x - (n - 1) * sp * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var c = new Vector2(x0 + i * sp, r.yMax - 1.32f); Bed(c, 180f, icu);
                OnWall("headwall", new Vector2(c.x, r.yMax), 180f);
                if (i < n - 1 && rnd.NextDouble() < 0.7) Place(iso ? "plastic" : "curtain", new Vector2(c.x + sp * 0.5f, r.yMax - 1.25f), 0f, new Vector2(0.12f, 2.3f), false);
            }
            for (int i = 0; i < n; i++)
            {
                var c = new Vector2(x0 + i * sp, r.yMin + 1.32f); Bed(c, 0f, icu);
                if (i < n - 1 && rnd.NextDouble() < 0.6) Place(iso ? "plastic" : "curtain", new Vector2(c.x + sp * 0.5f, r.yMin + 1.25f), 0f, new Vector2(0.12f, 2.3f), false);
            }
            if (iso) { Place("biobin", new Vector2(r.xMin + 0.6f, r.center.y), -90f, new Vector2(0.6f, 0.6f)); Place("biobin", new Vector2(r.xMax - 0.6f, r.center.y + 1f), 90f, new Vector2(0.6f, 0.6f)); }
            else { Place("wheelchair", new Vector2(r.xMax - 0.8f, r.center.y), 90f + Rf(-30f, 30f), new Vector2(0.7f, 0.95f)); Place("chair", new Vector2(r.xMin + 0.7f, r.center.y - 0.6f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false); }
            OnWall("clock", new Vector2(r.center.x, r.yMax), 180f);
            if (icu) Place("crash", new Vector2(r.xMin + 0.7f, r.center.y + 0.6f), -90f, new Vector2(0.75f, 0.6f));
            // wastafel & lemari obat di dinding samping, troli obat & sekat di lorong tengah antar-ranjang
            Place("sink", new Vector2(r.xMin + 0.26f, r.center.y + 1.3f), -90f, new Vector2(0.7f, 0.5f));
            OnWall("medcab", new Vector2(r.xMax, r.center.y + 0.9f), 90f);
            // lemari pakaian pasien berderet di dinding barat
            for (int i = 0; i < 2; i++) Place("wardrobe", new Vector2(r.xMin + 0.31f, r.center.y + 0.35f - i * 0.95f), -90f, new Vector2(0.92f, 0.58f), true, null, 0.02f);
            Place("pilltrolley", new Vector2(r.center.x + Rf(-2f, 2f), r.center.y + Rf(-0.4f, 0.4f)), Rf(-20f, 20f), new Vector2(0.75f, 0.55f));
            if (!iso) Place("screen", new Vector2(r.center.x + Rf(-4f, 4f), r.center.y + Rf(-0.5f, 0.5f)), Rf(-30f, 30f), new Vector2(1.6f, 0.5f));
            if (R01() < 0.5f) Place("boxes", new Vector2(r.xMax - 0.5f, r.center.y - 1.4f), 90f, new Vector2(0.9f, 0.9f));
        }

        static void Operating(Rect r)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var c = new Vector2(r.center.x + s * r.width * 0.25f, r.center.y + 0.4f);
                if (!Place("ortable", c, 0f, new Vector2(0.8f, 2.3f), true, rnd.NextDouble() < 0.6 ? "1" : null)) continue;
                Place("orlight", c, 0f, new Vector2(0.5f, 0.5f), false);
                Place("anes", c + new Vector2(0f, 2.0f), 180f, new Vector2(0.9f, 0.7f));
                Place("trolley", c + new Vector2(1.35f, -0.4f), 90f, new Vector2(0.9f, 0.5f));
                Place("monitor", c + new Vector2(-1.25f, 1.0f), 90f, new Vector2(0.5f, 0.5f));
            }
            for (float x = r.xMin + 1.4f; x < r.xMax - 1f; x += 2.6f) Place("glasscab", new Vector2(x, r.yMax - 0.3f), 180f, new Vector2(2.2f, 0.5f));
            Place("bin", new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), 0f, new Vector2(0.45f, 0.45f));
            Place("sink", new Vector2(r.xMin + 0.26f, r.center.y), -90f, new Vector2(0.7f, 0.5f)); Place("sink", new Vector2(r.xMin + 0.26f, r.center.y + 0.9f), -90f, new Vector2(0.7f, 0.5f));
            Place("crash", new Vector2(r.xMax - 0.4f, r.center.y - 1.2f), 90f, new Vector2(0.75f, 0.6f));
            Place("oxy1", new Vector2(r.xMax - 0.4f, r.center.y + 0.3f), 90f, new Vector2(0.4f, 0.4f));
            Place("boxes", new Vector2(r.xMax - 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
        }

        static void Radiology(Rect r)
        {
            var c = new Vector2(r.center.x, r.yMax - 1.4f);
            if (Place("ct", c, 0f, new Vector2(2.8f, 1.2f))) Place("cttable", c + new Vector2(0f, -2.1f), 0f, new Vector2(0.75f, 2.6f));
            Place("desk", new Vector2(r.xMin + 1.2f, r.center.y - 1.5f), -90f, new Vector2(1.7f, 0.8f));
            OnWall("xray", new Vector2(r.xMin + 2.5f, r.yMax), 180f); OnWall("xray", new Vector2(r.xMax - 2.5f, r.yMax), 180f);
            Place("shelf", new Vector2(r.xMax - 0.3f, r.center.y), 90f, new Vector2(2.2f, 0.55f));
            Place("chair", new Vector2(r.xMin + 2.2f, r.center.y - 1.4f), 100f, new Vector2(0.55f, 0.55f), false);
            Place("pilltrolley", new Vector2(r.center.x + 2.4f, r.center.y - 1.5f), 0f, new Vector2(0.75f, 0.55f));
            Place("boxes", new Vector2(r.xMax - 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("wheelchair", new Vector2(r.center.x - 2.6f, r.yMin + 0.9f), Rf(-30f, 30f), new Vector2(0.7f, 0.95f));
        }

        static void Waiting(Rect r)
        {
            var desk = new Vector2(r.center.x, r.yMax - 0.95f);
            if (Place("reception", desk, 180f, new Vector2(4.5f, 1.3f), true, "INFORMASI")) items.Add(new Item { kind = "hsign", pos = desk + Vector2.down * 0.2f, solid = false, text = "INFORMASI" });
            Place("table", new Vector2(r.center.x, r.yMin + 2.4f), 0f, new Vector2(1.2f, 0.6f));
            Place("plant", new Vector2(r.xMin + 0.5f, r.yMin + 2.6f), 0f, new Vector2(0.55f, 0.55f));
            for (float y = r.yMax - 3.2f; y > r.yMin + 3.5f; y -= 3.1f) // deret kursi berjarak: lorong di antaranya cukup lebar untuk lewat
                for (int s = -1; s <= 1; s += 2) Place("seats", new Vector2(r.center.x + s * 2.6f, y), 180f, new Vector2(2.6f, 0.75f));
            Place("vending", new Vector2(r.xMin + 0.8f, r.yMax - 0.45f), 180f, new Vector2(1.0f, 0.85f));
            Place("vending", new Vector2(r.xMin + 2.0f, r.yMax - 0.45f), 180f, new Vector2(1.0f, 0.85f));
            Place("water", new Vector2(r.xMax - 0.5f, r.yMax - 0.45f), 180f, new Vector2(0.45f, 0.45f));
            Place("plant", new Vector2(r.xMax - 0.5f, r.yMin + 2.6f), 0f, new Vector2(0.55f, 0.55f));
            OnWall("tv", new Vector2(r.center.x, r.yMax), 180f);
        }

        static void Pharmacy(Rect r)
        {
            for (float x = r.xMin + 1.3f; x < r.xMax - 1f; x += 2.4f) Place("shelf", new Vector2(x, r.yMax - 0.3f), 180f, new Vector2(2.2f, 0.55f));
            for (float y = r.yMax - 2.4f; y > r.yMin + 1.5f; y -= 2.4f) { Place("shelf", new Vector2(r.xMin + 0.3f, y), -90f, new Vector2(2.2f, 0.55f)); Place("shelf", new Vector2(r.xMax - 0.3f, y), 90f, new Vector2(2.2f, 0.55f)); }
            var ctr = new Vector2(r.center.x - 1.5f, r.center.y - 1.6f);
            if (Place("counter", ctr, 0f, new Vector2(4.2f, 0.75f))) items.Add(new Item { kind = "hsign", pos = ctr + Vector2.up * 0.1f, solid = false, text = "APOTEK" });
            // rak obat dua sisi di tengah, troli obat, kardus kiriman obat
            Place("island", new Vector2(r.center.x - 2.4f, r.center.y + 1.2f), 0f, new Vector2(2.2f, 1.05f));
            Place("island", new Vector2(r.center.x + 2.2f, r.center.y + 1.2f), 0f, new Vector2(2.2f, 1.05f));
            Place("pilltrolley", new Vector2(r.center.x + 2.6f, r.center.y - 1.5f), 15f, new Vector2(0.75f, 0.55f));
            Place("pilltrolley", new Vector2(r.xMin + 1.5f, r.yMin + 0.6f), 0f, new Vector2(0.75f, 0.55f));
            Place("boxes", new Vector2(r.xMax - 1.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("boxes", new Vector2(r.xMax - 2.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("fridge", new Vector2(r.center.x + 0.9f, r.yMin + 0.45f), 0f, new Vector2(0.9f, 0.75f));
        }

        static void Storage(Rect r)
        {
            for (float y = r.yMax - 0.4f; y > r.yMin + 2f; y -= 2.6f)
                for (float x = r.xMin + 1.4f; x < r.xMax - 1.2f; x += 2.5f) Place("shelf", new Vector2(x, y), 180f, new Vector2(2.2f, 0.55f));
            Place("oxygen", new Vector2(r.xMax - 0.6f, r.yMin + 1.2f), 0f, new Vector2(0.9f, 0.6f));
            Place("linen", new Vector2(r.xMin + 0.8f, r.yMin + 1.3f), 0f, new Vector2(0.9f, 0.6f));
            for (int i = 0; i < 6; i++) Place("boxes", new Vector2(Rf(r.xMin + 0.8f, r.xMax - 0.8f), Rf(r.yMin + 0.8f, r.yMax - 1f)), Rf(-20f, 20f), new Vector2(0.9f, 0.9f));
            Place("pilltrolley", new Vector2(r.center.x, r.yMin + 0.6f), 0f, new Vector2(0.75f, 0.55f));
            Place("wheelchair", new Vector2(r.xMin + 2.2f, r.yMin + 0.9f), Rf(-20f, 20f), new Vector2(0.7f, 0.95f));
        }

        static void Lab(Rect r)
        {
            for (float x = r.xMin + 1.5f; x < r.xMax - 1.2f; x += 2.8f) Place("labbench", new Vector2(x, r.yMax - 0.42f), 180f, new Vector2(2.6f, 0.8f));
            Place("labbench", new Vector2(r.center.x - 1.5f, r.center.y - 0.4f), 0f, new Vector2(2.6f, 0.8f));
            Place("labbench", new Vector2(r.center.x + 1.3f, r.center.y - 0.4f), 0f, new Vector2(2.6f, 0.8f));
            Place("fridge", new Vector2(r.xMax - 0.45f, r.center.y - 1.5f), 90f, new Vector2(0.9f, 0.75f));
            Place("biobin", new Vector2(r.xMin + 0.5f, r.yMin + 0.8f), 0f, new Vector2(0.6f, 0.6f));
            Place("sink", new Vector2(r.xMin + 0.26f, r.center.y + 1.2f), -90f, new Vector2(0.7f, 0.5f));
            Place("pilltrolley", new Vector2(r.center.x, r.yMin + 0.6f), 0f, new Vector2(0.75f, 0.55f));
            Place("boxes", new Vector2(r.xMax - 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("chair", new Vector2(r.center.x - 1.3f, r.center.y - 1.3f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false);
        }

        static void Staff(Rect r)
        {
            for (float x = r.xMin + 0.5f; x < r.xMin + 6.4f; x += 0.62f) Place("locker", new Vector2(x, r.yMax - 0.3f), 180f, new Vector2(0.58f, 0.55f));
            Place("desk", new Vector2(r.xMax - 4.5f, r.yMax - 1.6f), 180f, new Vector2(1.7f, 0.8f));
            Place("desk", new Vector2(r.xMax - 2.2f, r.yMax - 1.6f), 180f, new Vector2(1.7f, 0.8f));
            Place("sofa", new Vector2(r.center.x - 1.5f, r.yMin + 1.0f), 0f, new Vector2(2.1f, 0.9f));
            Place("table", new Vector2(r.center.x - 1.5f, r.yMin + 2.5f), 0f, new Vector2(1.2f, 0.6f));
            Place("water", new Vector2(r.xMax - 0.5f, r.yMin + 0.6f), 0f, new Vector2(0.45f, 0.45f));
            OnWall("board", new Vector2(r.xMax - 3.3f, r.yMax), 180f);
            Place("fridge", new Vector2(r.xMax - 0.45f, r.center.y), 90f, new Vector2(0.9f, 0.75f));
            Place("sink", new Vector2(r.xMax - 0.26f, r.center.y + 1.4f), 90f, new Vector2(0.7f, 0.5f));
            Place("boxes", new Vector2(r.xMin + 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("chair", new Vector2(r.xMax - 4.5f, r.yMax - 2.4f), Rf(150f, 210f), new Vector2(0.55f, 0.55f), false);
            // ruang dokter: lemari arsip, lemari baju jaga, ranjang periksa bersekat
            for (int i = 0; i < 3; i++) Place("filecab", new Vector2(r.xMax - 6.6f - i * 0.52f, r.yMax - 0.33f), 180f, new Vector2(0.5f, 0.64f), true, null, 0.02f);
            Place("wardrobe", new Vector2(r.xMin + 0.31f, r.center.y), -90f, new Vector2(0.92f, 0.58f), true, null, 0.02f);
            var cc = new Vector2(r.center.x + 2.6f, r.yMin + 1.1f);
            if (Place("couch", cc, 90f, new Vector2(0.75f, 1.9f))) Place("screen", cc + new Vector2(0f, 1.0f), 0f, new Vector2(1.6f, 0.5f));
        }

        static void Morgue(Rect r)
        {
            Place("drawers", new Vector2(r.center.x, r.yMax - 0.55f), 180f, new Vector2(Mathf.Min(10.2f, r.width - 1.2f), 1.1f));
            Place("autopsy", new Vector2(r.center.x - 3f, r.center.y - 0.8f), 0f, new Vector2(0.85f, 2.2f), true, "1");
            Place("autopsy", new Vector2(r.center.x + 3f, r.center.y - 0.8f), 0f, new Vector2(0.85f, 2.2f));
            Place("gurney", new Vector2(r.xMax - 0.7f, r.center.y - 1f), 0f, new Vector2(0.75f, 2.2f), true, "bag");
            Place("gurney", new Vector2(r.xMin + 0.7f, r.center.y - 1.6f), 0f, new Vector2(0.75f, 2.2f), true, "sheet");
            for (int i = 0; i < 4; i++) Place("bodybag", new Vector2(Rf(r.xMin + 1.5f, r.xMax - 1.5f), Rf(r.yMin + 1.2f, r.center.y - 2f)), Rf(-30f, 30f) + (i % 2) * 90f, new Vector2(0.7f, 2.0f), false);
            Place("sink", new Vector2(r.xMax - 0.26f, r.center.y + 1.6f), 90f, new Vector2(0.7f, 0.5f));
            Place("trolley", new Vector2(r.center.x, r.center.y - 0.8f), 0f, new Vector2(0.9f, 0.5f));
        }

        static void Lobby(Rect r)
        {
            Place("nurse", new Vector2(r.xMax - 2.3f, r.yMin + 2.1f), 90f, new Vector2(3.4f, 1.0f));
            Place("plant", new Vector2(r.xMin + 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.55f, 0.55f));
            Place("plant", new Vector2(r.xMax - 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.55f, 0.55f));
            Place("seats", new Vector2(r.xMin + 1.8f, r.yMin + 1.6f), 0f, new Vector2(2.6f, 0.75f));
            Place("seats", new Vector2(r.xMin + 0.42f, r.center.y), -90f, new Vector2(2.6f, 0.75f));
            Place("wheelchair", new Vector2(r.xMin + 2.6f, r.center.y + 1.6f), Rf(-40f, 40f), new Vector2(0.7f, 0.95f));
            Place("bin", new Vector2(r.xMax - 0.4f, r.yMax - 1.4f), 0f, new Vector2(0.45f, 0.45f));
            OnWall("board", new Vector2(r.xMin + 2.4f, r.yMax), 180f);
        }

        // lobi utama lantai dasar: meja informasi di tengah, deret kursi tunggu, pot tanaman, mesin minuman, papan petunjuk,
        // barikade darurat & kantong mayat dari hari pertama wabah
        static void MainLobby(Rect r)
        {
            var desk = new Vector2(r.center.x, r.center.y + 1.5f);
            if (Place("reception", desk, 180f, new Vector2(4.5f, 1.3f), true, "INFORMASI")) items.Add(new Item { kind = "hsign", pos = desk + Vector2.down * 0.2f, solid = false, text = "INFORMASI" });
            Place("chair", desk + new Vector2(-1f, 1.1f), Rf(150f, 210f), new Vector2(0.55f, 0.55f), false);
            foreach (int s in new[] { -1, 1 })
            {
                for (int row = 0; row < 3; row++)
                    for (int c = 0; c < 3; c++)
                    {
                        var at = new Vector2(r.center.x + s * (9f + c * 3.4f), r.yMin + 3.5f + row * 2.6f);
                        if (R01() < 0.18f) Place("seats", at, 180f + Rf(-35f, 35f), new Vector2(2.6f, 0.75f)); else Place("seats", at, 180f, new Vector2(2.6f, 0.75f));
                    }
                Place("vending", new Vector2(r.center.x + s * 22f, r.yMax - 0.45f), 180f, new Vector2(1.0f, 0.85f));
                Place("vending", new Vector2(r.center.x + s * 23.2f, r.yMax - 0.45f), 180f, new Vector2(1.0f, 0.85f));
                Place("plant", new Vector2(r.center.x + s * 6f, r.yMin + 0.6f), 0f, new Vector2(0.55f, 0.55f));
                Place("plant", new Vector2(r.center.x + s * 5f, r.yMax - 0.6f), 0f, new Vector2(0.55f, 0.55f));
                Place("barricade", new Vector2(r.center.x + s * Rf(3f, 6f), r.yMin + Rf(1.5f, 3f)), Rf(-30f, 30f), new Vector2(2.6f, 1.3f));
                for (int i = 0; i < 3; i++) Place("bodybag", new Vector2(r.center.x + s * Rf(12f, 24f), Rf(r.center.y + 3f, r.yMax - 2.5f)), Rf(-30f, 30f) + (i % 2) * 90f, new Vector2(0.7f, 2.0f), false);
                Place("gurney", new Vector2(r.center.x + s * Rf(14f, 20f), r.center.y + Rf(-1f, 1f)), Rf(-40f, 40f), new Vector2(0.75f, 2.2f), true, R01() < 0.5f ? "bag" : "sheet");
                Place("wheelchair", new Vector2(r.center.x + s * Rf(2f, 8f), r.center.y - Rf(2f, 4f)), Rf(0f, 360f), new Vector2(0.7f, 0.95f));
                OnWall("board", new Vector2(r.center.x + s * 10f, r.yMax), 180f);
            }
            Place("island", new Vector2(r.center.x, r.yMin + 5f), 0f, new Vector2(2.2f, 1.05f));
            Place("screen", new Vector2(r.center.x + Rf(-4f, 4f), r.center.y - 3f), Rf(-30f, 30f), new Vector2(1.6f, 0.5f));
        }

        // ruang depan pintu utama: bangku, pot, barikade bangku & meja yang ditumpuk ke pintu kaca, rambu lantai basah
        static void Foyer(Rect r)
        {
            foreach (int s in new[] { -1, 1 })
            {
                Place("seats", new Vector2(r.center.x + s * (r.width * 0.5f - 0.42f), r.center.y + 0.5f), s < 0 ? -90f : 90f, new Vector2(2.6f, 0.75f));
                Place("plant", new Vector2(r.center.x + s * (r.width * 0.5f - 0.5f), r.yMax - 0.6f), 0f, new Vector2(0.55f, 0.55f));
                Place("plant", new Vector2(r.center.x + s * (r.width * 0.5f - 0.5f), r.yMin + 0.6f), 0f, new Vector2(0.55f, 0.55f));
                Place("barricade", new Vector2(r.center.x + s * Rf(5f, 8f), r.yMin + Rf(1.2f, 2.2f)), Rf(-25f, 25f), new Vector2(2.6f, 1.3f));
            }
            Place("wet", new Vector2(r.center.x + Rf(-3f, 3f), r.center.y + 1f), Rf(0f, 360f), new Vector2(0.5f, 0.5f), false);
            Place("bodybag", new Vector2(r.xMin + 3f, r.center.y + 2f), 90f, new Vector2(0.7f, 2.0f), false);
        }

        static void Stairs(Rect r)
        {
            // ruang depan tangga darurat lantai 3: pintu EMERGENCY EXIT di dinding sisi barat gedung (StairExit), di ruangan ini barang yang
            // diseret ke tangga saat evakuasi: brankar, kursi roda, kardus, tabung oksigen, kursi tunggu
            Place("bin", new Vector2(r.xMin + 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.45f, 0.45f));
            Place("gurney", new Vector2(r.xMax - 0.7f, r.center.y + 0.6f), 0f, new Vector2(0.75f, 2.2f), true, "sheet");
            Place("wheelchair", new Vector2(r.xMax - 1.9f, r.yMin + 1.0f), Rf(-40f, 40f), new Vector2(0.7f, 0.95f));
            Place("boxes", new Vector2(r.xMin + 0.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("boxes", new Vector2(r.xMin + 1.6f, r.yMin + 0.6f), Rf(-15f, 15f), new Vector2(0.9f, 0.9f));
            Place("seats", new Vector2(r.center.x - 1.2f, r.yMax - 0.42f), 180f, new Vector2(2.6f, 0.75f));
            Place("oxy1", new Vector2(r.xMax - 0.4f, r.yMin + 0.5f), 0f, new Vector2(0.4f, 0.4f));
            Place("barricade", new Vector2(r.center.x + 1.5f, r.yMin + 1.6f), Rf(-25f, 25f), new Vector2(2.6f, 1.3f));
        }

        // lorong darurat lantai 4: barikade polisi di kedua sisi celah sekat timur, kotak amunisi & logistik, kasur lipat dan kursi
        // warga yang mengungsi, troli obat, tabung oksigen
        static void PoliceHall(Rect r)
        {
            float cx = r.xMax, cy = r.center.y;
            Place("barricade", new Vector2(cx - 0.9f, cy + 1.65f), 90f, new Vector2(2.6f, 1.3f), true, null, 0.02f);
            Place("barricade", new Vector2(cx - 0.9f, cy - 1.65f), 90f, new Vector2(2.6f, 1.3f), true, null, 0.02f);
            Place("boxes", new Vector2(cx - 4.6f, r.yMax - 0.55f), 0f, new Vector2(0.9f, 0.9f));
            Place("boxes", new Vector2(cx - 5.6f, r.yMax - 0.55f), Rf(-15f, 15f), new Vector2(0.9f, 0.9f));
            Place("gurney", new Vector2(r.xMin + 13.2f, r.yMin + 0.55f), 90f, new Vector2(0.75f, 2.2f), true, "sheet");
            Place("pilltrolley", new Vector2(r.xMin + 7.0f, r.yMin + 0.45f), 0f, new Vector2(0.75f, 0.55f));
            Place("oxy1", new Vector2(r.xMin + 5.6f, r.yMin + 0.4f), 0f, new Vector2(0.4f, 0.4f));
            Place("crash", new Vector2(cx - 7.2f, r.yMax - 0.45f), 180f, new Vector2(0.75f, 0.6f));
            Place("chair", new Vector2(r.xMin + 9.6f, cy - 0.9f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false);
            Place("chair", new Vector2(r.xMin + 11.4f, cy - 0.4f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false);
            Place("linen", new Vector2(r.xMin + 1.0f, r.yMin + 0.6f), 0f, new Vector2(0.8f, 0.6f));
            Place("water", new Vector2(r.xMin + 3.4f, r.yMax - 0.45f), 180f, new Vector2(0.45f, 0.45f));
        }

        // lobi lift barang lantai 5: palet kardus, troli linen, brankar, rambu lantai basah, kotak sampah medis
        static void Service(Rect r)
        {
            for (int i = 0; i < 4; i++) Place("boxes", new Vector2(r.xMin + 0.8f + i * 1.05f, r.yMin + 0.7f), Rf(-12f, 12f), new Vector2(0.9f, 0.9f));
            Place("linen", new Vector2(r.xMax - 0.8f, r.yMin + 1.3f), 0f, new Vector2(0.9f, 0.6f));
            Place("gurney", new Vector2(r.xMin + 0.7f, r.center.y), 0f, new Vector2(0.75f, 2.2f), true, "sheet");
            Place("biobin", new Vector2(r.xMax - 0.5f, r.center.y - 1f), 90f, new Vector2(0.6f, 0.6f));
            Place("wet", new Vector2(r.center.x - 1.5f, r.center.y - 1.5f), Rf(0f, 360f), new Vector2(0.5f, 0.5f), false);
            Place("pilltrolley", new Vector2(r.center.x + 1.2f, r.yMin + 0.6f), 0f, new Vector2(0.75f, 0.55f));
        }

        // ---- lantai 3
        static void Tech(Rect r)
        {   // ruang teknisi: meja kerja (fuse cadangan tergeletak di salah satunya), lemari perkakas, rak suku cadang, gulungan kabel
            if (FusePos != Vector2.zero) Place("workbench", FusePos + Vector2.up * 0.15f, 0f, new Vector2(2.0f, 0.8f), true, null, 0.05f);
            for (float x = r.xMin + 1.3f; x < r.xMax - 1f; x += 2.5f) Place(R01() < 0.5f ? "shelf" : "toolcab", new Vector2(x, r.yMax - 0.35f), 180f, new Vector2(2.2f, 0.6f));
            Place("workbench", new Vector2(r.xMin + 0.5f, r.center.y), -90f, new Vector2(2.0f, 0.8f));
            Place("drum", new Vector2(r.xMax - 0.8f, r.yMin + 0.9f), 0f, new Vector2(1.1f, 1.1f));
            Place("drum", new Vector2(r.xMax - 2.1f, r.yMin + 0.8f), 0f, new Vector2(1.1f, 1.1f));
            Place("boxes", new Vector2(r.xMin + 1.6f, r.yMin + 0.6f), 0f, new Vector2(0.9f, 0.9f));
            Place("chair", new Vector2(FusePos.x - 0.4f, FusePos.y - 0.8f), Rf(150f, 210f), new Vector2(0.55f, 0.55f), false);
            OnWall("hvsign", new Vector2(r.center.x + 3f, r.yMax), 180f);
            // meja komputer pemantau gedung (BMS) di dinding selatan, rak server & lemari arsip di timur, meja kerja tengah,
            // tangga lipat, gulungan kabel, papan tulis jadwal perawatan
            Place("pcdesk", new Vector2(r.center.x - 2.0f, r.yMin + 0.45f), 0f, new Vector2(1.8f, 0.8f));
            Place("pcdesk", new Vector2(r.center.x + 0.1f, r.yMin + 0.45f), 0f, new Vector2(1.8f, 0.8f));
            for (int i = 0; i < 2; i++) Place("server", new Vector2(r.xMax - 0.5f, r.center.y + 1.6f - i * 0.72f), 90f, new Vector2(0.66f, 0.92f), true, null, 0.02f);
            for (int i = 0; i < 2; i++) Place("filecab", new Vector2(r.xMax - 0.36f, r.center.y - 0.6f - i * 0.52f), 90f, new Vector2(0.5f, 0.64f), true, null, 0.02f);
            if (Place("workbench", new Vector2(r.center.x + 4.0f, r.center.y + 1.7f), 0f, new Vector2(2.0f, 0.8f))) Place("chair", new Vector2(r.center.x + 3.8f, r.center.y + 0.8f), Rf(150f, 210f), new Vector2(0.55f, 0.55f), false);
            Place("ladder", new Vector2(r.center.x - 2.6f, r.center.y + 1.3f), 0f, new Vector2(0.62f, 0.8f));
            Place("reel", new Vector2(r.xMax - 2.0f, r.yMin + 2.2f), 0f, new Vector2(0.95f, 0.8f));
            Place("reel", new Vector2(r.center.x + 3.0f, r.center.y - 1.6f), 90f, new Vector2(0.95f, 0.8f));
            Place("toolcab", new Vector2(r.xMin + 0.36f, r.yMin + 2.4f), -90f, new Vector2(2.2f, 0.6f));
        }

        static void VHall(Rect r)
        {   // koridor tegak panjang: barang di sepanjang dinding barat & timur, barikade dan brankar terguling di tengah
            string[] pool = { "gurney", "gurney", "bed", "wheelchair", "iv", "bin", "seats", "linen", "crash", "gurney", "pilltrolley", "oxy1", "boxes", "screen", "wet" };
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s < 0 ? r.xMin : r.xMax; float rot = s < 0 ? -90f : 90f;
                for (float y = r.yMin + 1.6f + Rf(0f, 2f); y < r.yMax - 1.6f; y += Rf(2.4f, 4.4f))
                {
                    switch (pool[rnd.Next(pool.Length)])
                    {
                        case "gurney": Place("gurney", new Vector2(x - s * 0.45f, y), Rf(-8f, 8f), new Vector2(0.75f, 2.2f), true, R01() < 0.4f ? "bag" : R01() < 0.5f ? "sheet" : null); break;
                        case "bed": Place("bed", new Vector2(x - s * 0.62f, y), 0f, new Vector2(1.15f, 2.45f), true, R01() < 0.5f ? "3" : "1"); break;
                        case "seats": Place("seats", new Vector2(x - s * 0.42f, y), rot, new Vector2(2.6f, 0.75f)); break;
                        case "wheelchair": Place("wheelchair", new Vector2(x - s * 0.6f, y), rot + Rf(-50f, 50f), new Vector2(0.7f, 0.95f)); break;
                        case "linen": Place("linen", new Vector2(x - s * 0.4f, y), rot, new Vector2(0.9f, 0.6f)); break;
                        case "crash": Place("crash", new Vector2(x - s * 0.35f, y), rot, new Vector2(0.75f, 0.6f)); break;
                        case "bin": Place("bin", new Vector2(x - s * 0.3f, y), rot, new Vector2(0.45f, 0.45f)); break;
                        case "pilltrolley": Place("pilltrolley", new Vector2(x - s * 0.33f, y), rot, new Vector2(0.75f, 0.55f)); break;
                        case "oxy1": Place("oxy1", new Vector2(x - s * 0.25f, y), rot, new Vector2(0.4f, 0.4f)); break;
                        case "boxes": Place("boxes", new Vector2(x - s * 0.5f, y), rot + Rf(-15f, 15f), new Vector2(0.9f, 0.9f)); break;
                        case "screen": Place("screen", new Vector2(x - s * 0.3f, y), rot, new Vector2(1.6f, 0.5f)); break;
                        case "wet": Place("wet", new Vector2(x - s * 1.2f, y), Rf(0f, 360f), new Vector2(0.5f, 0.5f), false); break;
                        default: Place("iv", new Vector2(x - s * 0.35f, y), rot, new Vector2(0.4f, 0.4f), false); break;
                    }
                    if (R01() < 0.3f) { double w = rnd.NextDouble(); OnWall(w < 0.4 ? "extinguisher" : w < 0.75 ? "poster" : "medcab", new Vector2(x, y + 1.3f), s < 0 ? -90f : 90f); }
                }
            }
            for (int i = 0; i < 3; i++) Place("barricade", new Vector2(r.center.x + Rf(-1f, 1f), Rf(r.yMin + 8f, r.yMax - 8f)), 90f + Rf(-25f, 25f), new Vector2(2.6f, 1.3f));
        }

        static void Elec(Rect r)
        {   // lorong panel listrik: deret panel MCB di dinding utara, trafo & lemari kontrol di selatan, rak kabel di kedua dinding
            for (float x = r.xMin + 0.9f; x < r.xMax - 0.6f; x += 1.15f)
            {
                if (PanelPos != Vector2.zero && Mathf.Abs(x - PanelPos.x) < 1.6f) continue; // tempat panel fuse utama
                items.Add(new Item { kind = "breaker", pos = new Vector2(x, r.yMax), rot = 180f, solid = false, seed = rnd.Next(1000), text = R01() < 0.12f ? "x" : null });
            }
            for (float x = r.xMin + 1.4f; x < r.xMax - 1.4f; x += Rf(3.6f, 5.2f))
            {
                double q = rnd.NextDouble();
                if (q < 0.45) Place("xformer", new Vector2(x, r.yMin + 0.6f), 0f, new Vector2(1.6f, 1.0f));
                else if (q < 0.75) Place("toolcab", new Vector2(x, r.yMin + 0.35f), 0f, new Vector2(2.2f, 0.6f), true, "e");
                else Place("drum", new Vector2(x, r.yMin + 0.7f), 0f, new Vector2(1.1f, 1.1f));
            }
            foreach (int s in new[] { -1, 1 }) items.Add(new Item { kind = "tray", pos = new Vector2(r.center.x, s < 0 ? r.yMin + 0.15f : r.yMax - 0.15f), size = new Vector2(r.width, 0.3f), rot = s < 0 ? 0f : 180f, solid = false, seed = s < 0 ? 0 : 1 });
            for (float x = r.xMin + 4f; x < r.xMax - 2f; x += 11f) OnWall("hvsign", new Vector2(x, r.yMax), 180f);
            for (float x = r.xMin + 6f; x < r.xMax - 4f; x += Rf(9f, 13f)) Place(R01() < 0.5f ? "reel" : "ladder", new Vector2(x, r.center.y + Rf(-0.6f, 0.6f)), Rf(-20f, 20f), new Vector2(0.95f, 0.8f), false);
        }

        static void Gen(Rect r)
        {   // ruang generator: genset diesel utama (mati) & cadangan rusak, tangki solar, meja kontrol, drum oli, pipa knalpot ke plafon
            if (GenPos != Vector2.zero) Place("genset", GenPos + new Vector2(2.6f, 0f), 0f, new Vector2(6.0f, 2.4f), true, "main");
            Place("genset", new Vector2(r.center.x + 8f, r.center.y), 0f, new Vector2(6.0f, 2.4f), true, "dead");
            Place("fueltank", new Vector2(r.xMax - 2.2f, r.yMax - 1.0f), 0f, new Vector2(3.4f, 1.4f));
            Place("fueltank", new Vector2(r.xMin + 2.2f, r.yMin + 1.0f), 0f, new Vector2(3.4f, 1.4f));
            Place("genpanel", new Vector2(r.center.x - 4f, r.yMax - 0.45f), 180f, new Vector2(2.6f, 0.8f));
            for (int i = 0; i < 5; i++) Place("drum", new Vector2(r.xMax - 1f - i * 1.15f, r.yMin + 0.7f), 0f, new Vector2(1.1f, 1.1f));
            Place("xformer", new Vector2(r.center.x + 2f, r.yMin + 0.6f), 0f, new Vector2(1.6f, 1.0f));
            Place("workbench", new Vector2(r.center.x - 4f, r.yMin + 0.45f), 0f, new Vector2(2.0f, 0.8f));
            Place("pcdesk", new Vector2(r.center.x - 7f, r.yMax - 0.45f), 180f, new Vector2(1.8f, 0.8f));
            Place("ladder", new Vector2(r.center.x - 1f, r.center.y + 2.5f), 15f, new Vector2(0.62f, 0.8f), false);
            Place("reel", new Vector2(r.xMin + 5f, r.yMin + 0.6f), 0f, new Vector2(0.95f, 0.8f));
            for (float x = r.xMin + 6f; x < r.xMax - 3f; x += 12f) OnWall("hvsign", new Vector2(x, r.yMax), 180f);
        }

        static void Hall(Rect r)
        {
            // reruntuhan plafon yang menutup koridor (blok dinding di tengah koridor): tumpukan beton, plafon, pipa, besi
            for (int x = (int)r.xMin + 1; x < (int)r.xMax - 1; x++)
                if (IsWall(x, (int)r.center.y) && !IsWall(x - 1, (int)r.center.y))
                {
                    int x1 = x; while (IsWall(x1 + 1, (int)r.center.y)) x1++;
                    items.Add(new Item { kind = "collapse", pos = new Vector2((x + x1 + 1) * 0.5f, r.center.y), size = new Vector2(x1 - x + 1, r.height), solid = false, seed = x });
                    Place("barricade", new Vector2(x - 2.2f, r.center.y + Rf(-1.5f, 1.5f)), Rf(-30f, 30f), new Vector2(2.6f, 1.3f));
                    Place("barricade", new Vector2(x1 + 3.2f, r.center.y + Rf(-1.5f, 1.5f)), Rf(-30f, 30f), new Vector2(2.6f, 1.3f));
                    x = x1;
                }
            // pos perawat menempel dinding utara, sekitar tengah koridor (meja jaga, monitor, map rekam medis, papan POS PERAWAT)
            if (r.width > 24f)
                for (int t = 0; t < 8; t++)
                {
                    var at = new Vector2(Mathf.Round(r.center.x + (t % 2 == 0 ? 1 : -1) * (t / 2) * 3.5f) + 0.5f, r.yMax - 0.55f);
                    if (!Place("nursepost", at, 0f, new Vector2(3.4f, 1.1f), true, null, 0.3f)) continue;
                    items.Add(new Item { kind = "hsign", pos = at + Vector2.down * 0.75f, solid = false, text = "POS PERAWAT" });
                    Place("chair", at + new Vector2(2.3f, -0.6f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false);
                    Place("bin", at + new Vector2(-2.05f, 0.1f), 0f, new Vector2(0.45f, 0.45f));
                    break;
                }
            // di sepanjang kedua dinding: brankar, kursi roda, tiang infus, tempat sampah, hand sanitizer, deret kursi, troli
            string[] pool = { "gurney", "gurney", "bed", "bed", "wheelchair", "iv", "bin", "sanit", "seats", "linen", "crash", "wet", "gurney", "chair", "pilltrolley", "oxy1", "boxes", "screen" };
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s < 0 ? r.yMin : r.yMax; float rot = s < 0 ? 0f : 180f;
                for (float x = r.xMin + 1.6f + Rf(0f, 2f); x < r.xMax - 1.6f; x += Rf(2.4f, 4.6f))
                {
                    string k = pool[rnd.Next(pool.Length)];
                    switch (k)
                    {
                        case "gurney": Place("gurney", new Vector2(x, y - s * 0.45f), rot + 90f + Rf(-8f, 8f), new Vector2(0.75f, 2.2f), true, rnd.NextDouble() < 0.3 ? "bag" : rnd.NextDouble() < 0.4 ? "sheet" : null); break;
                        case "seats": Place("seats", new Vector2(x, y - s * 0.42f), rot, new Vector2(2.6f, 0.75f)); break;
                        case "bed": Place("bed", new Vector2(x, y - s * 0.62f), rot + 90f, new Vector2(1.15f, 2.45f), true, R01() < 0.5f ? "3" : R01() < 0.5f ? "1" : "2"); break; // pasien luapan di koridor
                        case "pilltrolley": Place("pilltrolley", new Vector2(x, y - s * 0.33f), rot, new Vector2(0.75f, 0.55f)); break;
                        case "oxy1": Place("oxy1", new Vector2(x, y - s * 0.25f), rot, new Vector2(0.4f, 0.4f)); break;
                        case "boxes": Place("boxes", new Vector2(x, y - s * 0.5f), rot + Rf(-15f, 15f), new Vector2(0.9f, 0.9f)); break;
                        case "screen": Place("screen", new Vector2(x, y - s * 0.3f), rot, new Vector2(1.6f, 0.5f)); break;
                        case "wheelchair": Place("wheelchair", new Vector2(x, y - s * 0.6f), rot + Rf(-50f, 50f), new Vector2(0.7f, 0.95f)); break;
                        case "linen": Place("linen", new Vector2(x, y - s * 0.4f), rot, new Vector2(0.9f, 0.6f)); break;
                        case "crash": Place("crash", new Vector2(x, y - s * 0.35f), rot, new Vector2(0.75f, 0.6f)); break;
                        case "bin": Place("bin", new Vector2(x, y - s * 0.3f), rot, new Vector2(0.45f, 0.45f)); break;
                        case "sanit": Place("sanit", new Vector2(x, y - s * 0.3f), rot, new Vector2(0.4f, 0.4f), false); break;
                        case "wet": Place("wet", new Vector2(x, y - s * 1.2f), Rf(0f, 360f), new Vector2(0.5f, 0.5f), false); break;
                        case "chair": Place("chair", new Vector2(x, y - s * 1.3f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false); break;
                        default: Place("iv", new Vector2(x, y - s * 0.35f), rot, new Vector2(0.4f, 0.4f), false); break;
                    }
                    bool clear = true; for (int wx = Mathf.FloorToInt(x + 1.3f - 1.8f); wx <= Mathf.FloorToInt(x + 1.3f + 1.8f) && clear; wx++) clear = IsWall(wx, (int)y); // jauh dari pintu (papan nama & hand rub)
                    if (s > 0 && clear && rnd.NextDouble() < 0.45) { double w = rnd.NextDouble(); OnWall(w < 0.35 ? "extinguisher" : w < 0.75 ? "poster" : "medcab", new Vector2(x + 1.3f, y), 180f); }
                }
            }
            // barikade dari ranjang terbalik & kursi di tengah koridor
            for (int i = 0; i < 3; i++) Place("barricade", new Vector2(Rf(r.xMin + 14f, r.xMax - 14f), r.center.y + Rf(-1f, 1f)), Rf(-25f, 25f), new Vector2(2.6f, 1.3f));
        }

        static void HallV(Rect r)
        {
            Place("vending", new Vector2(r.xMin + 0.5f, r.center.y), -90f, new Vector2(1.0f, 0.85f));
            Place("seats", new Vector2(r.xMax - 0.45f, r.center.y + 1.5f), 90f, new Vector2(2.6f, 0.75f));
            Place("gurney", new Vector2(r.center.x, r.center.y - 2.5f), 15f, new Vector2(0.75f, 2.2f), true, "sheet");
            Place("plant", new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), 0f, new Vector2(0.55f, 0.55f));
            Place("bed", new Vector2(r.xMax - 0.65f, r.center.y - 2.2f), 0f, new Vector2(1.15f, 2.45f), true, "3");
            Place("wheelchair", new Vector2(r.xMin + 0.9f, r.center.y - 3f), Rf(-40f, 40f), new Vector2(0.7f, 0.95f));
            Place("oxy1", new Vector2(r.xMax - 0.3f, r.center.y + 3.2f), 90f, new Vector2(0.4f, 0.4f));
        }

        static void Roof(Rect r)
        {
            for (float y = r.yMin + 1.6f; y < r.yMax - 3f; y += 2.4f) Place("ac", new Vector2(r.xMin + 1.2f, y), -90f, new Vector2(1.8f, 1.2f));
            for (float y = r.yMin + 2f; y < r.yMax - 8f; y += 3.0f) Place("ac", new Vector2(r.xMax - 1.2f, y), 90f, new Vector2(1.8f, 1.2f));
            Place("tank", new Vector2(r.xMin + 4.5f, r.yMax - 3f), 0f, new Vector2(2.4f, 2.4f));
            Place("tank", new Vector2(r.xMin + 8f, r.yMax - 3f), 0f, new Vector2(2.4f, 2.4f));
            Place("tank", new Vector2(r.xMax - 4.5f, r.yMax - 3f), 0f, new Vector2(2.4f, 2.4f));
            Place("antenna", new Vector2(r.xMax - 9f, r.yMax - 2.5f), 0f, new Vector2(1.0f, 1.0f));
            Place("windsock", new Vector2(Pad.x + 10.5f, Pad.y + 4f), 0f, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < 6; i++) Place("vstack", new Vector2(Rf(r.xMin + 3f, r.xMax - 3f), Rf(r.yMin + 2f, r.yMax - 2f)), 0f, new Vector2(0.6f, 0.6f));
            for (int i = 0; i < 16; i++) items.Add(new Item { kind = "padlight", pos = Pad + Rot(Vector2.right, i * 22.5f) * 6.9f, solid = false, seed = i });
            foreach (var c in new[] { new Vector2(r.xMin + 0.7f, r.yMin + 0.7f), new Vector2(r.xMax - 0.7f, r.yMin + 0.7f), new Vector2(r.xMin + 0.7f, r.yMax - 0.7f) })
                items.Add(new Item { kind = "flood", pos = c, rot = Mathf.Atan2(Pad.y - c.y, Pad.x - c.x) * Mathf.Rad2Deg - 90f, solid = false });
        }

        // ------------------------------------------------------------ bangun benda
        static void BuildItems(Transform root)
        {
            var props = new GameObject("Props").transform; props.SetParent(root, false);
            foreach (var it in items)
            {
                int v = it.seed % 4; string key = it.kind + "_" + v + (it.text ?? "");
                Mesh me = null; int order = Order.Wall + 1; bool shadow = true; Material mat = null;
                switch (it.kind)
                {
                    case "bed": { int bv = it.text != null ? int.Parse(it.text) : v; key = "bed" + bv; me = Get(key, b => BedM(b, bv)); break; }
                    case "cab": me = Get("cab", CabM); break;
                    case "wardrobe": me = Get("wardrobe" + v, b => WardrobeM(b, v)); break;
                    case "filecab": me = Get("filecab" + v, b => FileCabM(b, v)); break;
                    case "couch": me = Get("couch", CouchM); break;
                    case "pcdesk": me = Get("pcdesk" + (v % 2), b => PcDeskM(b, v % 2)); break;
                    case "server": me = Get("server" + (v % 2), b => ServerM(b, v % 2)); break;
                    case "ladder": me = Get("ladder", LadderM); break;
                    case "reel": me = Get("reel" + (v % 2), b => ReelM(b, v % 2)); break;
                    case "iv": me = Get("iv" + (v % 2), b => IvM(b, v % 2)); break;
                    case "monitor": me = Get("monitor", MonitorM); break;
                    case "vent": me = Get("vent", VentM); break;
                    case "curtain": me = Get("curtain" + v, b => CurtainM(b, v, G(150, 186, 178))); break;
                    case "plastic": me = Get("plastic" + v, b => CurtainM(b, v, G(210, 220, 214, 0.6f))); break;
                    case "gurney": me = Get("gurney" + (it.text ?? "") + (v % 2), b => GurneyM(b, it.text, v % 2)); break;
                    case "wheelchair": me = Get("wheelchair", WheelchairM); break;
                    case "chair": me = Get("chair" + (v % 2), b => ChairM(b, v % 2 == 1)); break;
                    case "seats": me = Get("seats", b => SeatsM(b, 4)); break;
                    case "nurse": me = Get("nurse", NurseM); break;
                    case "desk": me = Get("desk", DeskM); break;
                    case "counter": me = Get("counter", CounterM); break;
                    case "vending": me = Get("vending" + (v % 2), b => VendingM(b, v % 2)); break;
                    case "water": me = Get("water", WaterM); break;
                    case "shelf": me = Get("shelf" + v, b => ShelfM(b, v)); break;
                    case "glasscab": me = Get("glasscab", GlassCabM); break;
                    case "ortable": me = Get("ortable" + (it.text ?? ""), b => OrTableM(b, it.text != null)); break;
                    case "orlight": me = Get("orlight", OrLightM); shadow = false; order = Order.Wall + 3; break;
                    case "anes": me = Get("anes", AnesM); break;
                    case "trolley": me = Get("trolley", TrolleyM); break;
                    case "ct": me = Get("ct", CtM); break;
                    case "cttable": me = Get("cttable", CtTableM); break;
                    case "drawers": me = Get("drawers" + it.size.x, b => DrawersM(b, it.size.x)); break;
                    case "autopsy": me = Get("autopsy" + (it.text ?? ""), b => AutopsyM(b, it.text != null)); break;
                    case "locker": me = Get("locker" + v, b => LockerM(b, v)); break;
                    case "labbench": me = Get("labbench" + (v % 2), b => LabBenchM(b, v % 2)); break;
                    case "fridge": me = Get("fridge", FridgeM); break;
                    case "sofa": me = Get("sofa", SofaM); break;
                    case "table": me = Get("table", TableM); break;
                    case "plant": me = Get("plant", PlantM); break;
                    case "bin": me = Get("bin", b => BinM(b, false)); break;
                    case "biobin": me = Get("biobin", b => BinM(b, true)); break;
                    case "sanit": me = Get("sanit", SanitM); break;
                    case "wet": me = Get("wet", WetM); break;
                    case "linen": me = Get("linen", LinenM); break;
                    case "crash": me = Get("crash", CrashM); break;
                    case "oxygen": me = Get("oxygen", OxygenM); break;
                    case "barricade": me = Get("barricade" + v, b => BarricadeM(b, v)); break;
                    case "stairs": me = Get("stairs", b => StairsM(b, it.size)); shadow = false; order = Order.Floor - 1; break;
                    case "headwall": me = Get("headwall", HeadwallM); shadow = false; break;
                    case "clock": me = Get("clock", ClockM); shadow = false; break;
                    case "tv": me = Get("tv", TvM); shadow = false; break;
                    case "board": me = Get("board", BoardM); shadow = false; break;
                    case "xray": me = Get("xray", XrayM); shadow = false; break;
                    case "extinguisher": me = Get("extinguisher", ExtinguisherM); shadow = false; break;
                    case "poster": me = Get("poster" + (v % 2), b => PosterM(b, v % 2)); shadow = false; break;
                    case "ac": me = Get("ac", AcM); break;
                    case "tank": me = Get("tank", TankM); break;
                    case "antenna": me = Get("antenna", AntennaM); break;
                    case "windsock": me = Get("windsock", WindsockM); break;
                    case "vstack": me = Get("vstack", VentStackM); break;
                    case "padlight": me = Get("padlight", PadLightM); shadow = false; break;
                    case "flood": me = Get("flood", FloodM); break;
                    case "overbed": me = Get("overbed" + (v % 2), b => OverbedM(b, v % 2)); break;
                    case "sink": me = Get("sink", SinkM); break;
                    case "medcab": me = Get("medcab" + (v % 2), b => MedCabM(b, v % 2)); shadow = false; break;
                    case "pilltrolley": me = Get("pilltrolley" + (v % 2), b => PillTrolleyM(b, v % 2)); break;
                    case "island": me = Get("island" + (v % 2), b => IslandM(b, v % 2)); break;
                    case "boxes": me = Get("boxes" + v, b => BoxesM(b, v)); break;
                    case "screen": me = Get("screen" + (v % 2), b => ScreenM(b, v % 2)); break;
                    case "oxy1": me = Get("oxy1", Oxy1M); break;
                    case "bodybag": me = Get("bodybag" + (v % 2), b => BodyBagM(b, v % 2)); break;
                    case "reception": me = Get("reception", ReceptionM); break;
                    case "hsign": me = Get("HangSign" + it.text, b => HangSign(b, it.text, false)); shadow = false; break;
                    case "workbench": me = Get("workbench" + (v % 2), b => WorkbenchM(b, v % 2)); break;
                    case "recordrack": me = Get("recordrack" + (v % 3), b => RecordRackM(b, v % 3)); break;
                    case "ultrasound": me = Get("ultrasound", UltrasoundM); break;
                    case "exam": me = Get("exam" + (v % 2), b => ExamM(b, v % 2)); break;
                    case "nursepost": me = Get("nursepost" + (v % 2), b => NursePostM(b, v % 2)); break;
                    case "toolcab": me = Get("toolcab" + (it.text ?? "") + (v % 2), b => ToolCabM(b, v % 2, it.text == "e")); break;
                    case "drum": me = Get("drum" + (v % 2), b => DrumM(b, v % 2)); break;
                    case "breaker": me = Get("breaker" + (v % 3) + (it.text ?? ""), b => BreakerM(b, v % 3, it.text == "x")); shadow = false; break;
                    case "xformer": me = Get("xformer", XformerM); break;
                    case "tray": { float len = it.size.x; me = Get("tray" + len, b => TrayM(b, len)); shadow = false; break; }
                    case "hvsign": me = Get("hvsign", HvSignM); shadow = false; break;
                    case "genset": me = Get("genset" + it.text, b => GensetM(b, it.text == "dead")); break;
                    case "fueltank": me = Get("fueltank", FuelTankM); break;
                    case "genpanel": me = Get("genpanel", GenPanelM); break;
                    case "collapse": { var sz = it.size; me = Get("collapse" + it.seed, b => CollapseM(b, sz, it.seed)); order = Order.Wall + 2; break; }
                    case "debris": { int dv = it.seed % 8; me = Get("debris" + dv, b => DebrisM(b, dv)); } shadow = false; mat = Flat; order = Order.Floor + 2; break;
                }
                if (!me) continue;
                var t = Put(props, it.kind, me, it.pos, it.rot, shadow, mat, order);
                if (it.solid) Solid(t, it.size * (it.kind == "tank" ? 0.8f : 0.92f)); // collider ikut berputar bersama objek
            }
        }

        // ---- ranjang pasien: rangka baja, kasur, sprei & selimut kusut, bantal, papan kepala/kaki, roda. 0 rapi, 1 berdarah, 2 pagar naik & berantakan, 3 jenazah tertutup kain
        static void BedM(MB b, int v)
        {   // ranjang rawat elektrik: kolom angkat ganda, roda kastor & bumper sudut, sandaran kepala ditegakkan, pagar samping panel plastik
            // bertombol, papan kepala/kaki melengkung dengan layar kontrol, remote gantung, bantal, selimut
            bool tilt = v != 3; float ang = v == 2 ? 16f : 32f;
            Color panel = G(234, 236, 232), trim = G(78, 132, 172), matt = G(150, 176, 194), dark = G(40, 44, 50);
            Bx(b, 0f, 0f, 0.40f, 0.98f, 2.18f, 0.07f, Steel); Bx(b, 0f, 0f, 0.15f, 0.46f, 1.8f, 0.05f, SteelD);
            foreach (int sy in new[] { -1, 1 }) { Bx(b, 0f, sy * 0.58f, 0.27f, 0.24f, 0.24f, 0.22f, Plastic); Bx(b, 0f, sy * 0.58f, 0.385f, 0.28f, 0.28f, 0.03f, SteelD); }
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 })
            {
                Bx(b, sx * 0.3f, sy * 0.98f, 0.15f, 0.32f, 0.08f, 0.05f, SteelD); Wheel(b, sx * 0.42f, sy * 0.98f, 0.065f);
                Cy(b, sx * 0.47f, sy * 1.1f, 0.34f, sx * 0.47f, sy * 1.1f, 0.46f, 0.045f, Rubber, 8);   // roller bumper sudut
            }
            Bx(b, 0.42f, 1.02f, 0.16f, 0.1f, 0.05f, 0.03f, RedC);                                           // pedal rem sentral
            // kasur bagian kaki (datar)
            Bx(b, 0f, 0.38f, 0.53f, 0.94f, 1.26f, 0.18f, matt); Bx(b, 0f, 0.38f, 0.445f, 0.96f, 1.28f, 0.03f, Steel);
            // bagian kepala: sandaran & kasur & pagar ikut miring
            var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, -0.25f, 0.43f), Quaternion.Euler(tilt ? ang : 0f, 0f, 0f), Vector3.one);
            Bx(b, 0f, -0.39f, 0.10f, 0.94f, 0.78f, 0.18f, matt); Bx(b, 0f, -0.39f, 0.0f, 0.96f, 0.8f, 0.03f, Steel);
            if (v != 3) { Bl(b, 0f, -0.56f, 0.27f, 0.36f, 0.17f, 0.08f, Sheet, 10); Bl(b, 0.05f, -0.5f, 0.24f, 0.3f, 0.12f, 0.05f, G(214, 222, 226), 8); }
            foreach (int sx in new[] { -1, 1 })
            {   // pagar kepala: panel plastik berjendela, tombol pasien
                Bx(b, sx * 0.53f, -0.4f, 0.36f, 0.035f, 0.62f, 0.26f, panel); Bx(b, sx * 0.548f, -0.44f, 0.37f, 0.006f, 0.36f, 0.1f, dark);
                Bx(b, sx * 0.53f, -0.4f, 0.495f, 0.045f, 0.64f, 0.025f, trim);
                for (int k = 0; k < 3; k++) Bx(b, sx * 0.55f, -0.17f - k * 0.05f, 0.38f, 0.008f, 0.03f, 0.03f, k == 0 ? RedC : G(120, 190, 120));
                Cy(b, sx * 0.53f, -0.3f, 0.22f, sx * 0.53f, -0.3f, 0.06f, 0.012f, Chrome, 4); Cy(b, sx * 0.53f, -0.55f, 0.22f, sx * 0.53f, -0.55f, 0.06f, 0.012f, Chrome, 4);
            }
            b.m = m;
            // pagar kaki: naik (berantakan/berdarah) atau terlipat turun
            bool up = v == 1 || v == 2;
            foreach (int sx in new[] { -1, 1 })
            {
                float h = up ? 0.8f : 0.5f;
                Bx(b, sx * 0.53f, 0.42f, h, 0.035f, 0.7f, up ? 0.24f : 0.1f, panel); Bx(b, sx * 0.53f, 0.42f, h + (up ? 0.13f : 0.06f), 0.045f, 0.72f, 0.025f, trim);
                if (up) Bx(b, sx * 0.548f, 0.42f, h, 0.006f, 0.44f, 0.09f, dark);
            }
            // remote pasien tergantung di pagar
            Cy(b, 0.55f, 0.0f, up ? 0.9f : 0.58f, 0.57f, 0.05f, 0.42f, 0.006f, G(220, 220, 214), 4); Bx(b, 0.57f, 0.05f, 0.36f, 0.04f, 0.03f, 0.13f, G(214, 214, 206));
            // papan kepala & kaki: panel melengkung, tiang trim biru, layar kontrol perawat di kaki
            Bx(b, 0f, -1.14f, 0.82f, 0.98f, 0.06f, 0.6f, panel); Cy(b, -0.5f, -1.14f, 1.12f, 0.5f, -1.14f, 1.12f, 0.045f, trim, 10);
            foreach (int sx in new[] { -1, 1 }) Cy(b, sx * 0.51f, -1.14f, 0.42f, sx * 0.51f, -1.14f, 1.12f, 0.04f, trim, 8);
            Bx(b, 0f, 1.14f, 0.66f, 0.98f, 0.06f, 0.42f, panel); Cy(b, -0.5f, 1.14f, 0.88f, 0.5f, 1.14f, 0.88f, 0.04f, trim, 10);
            foreach (int sx in new[] { -1, 1 }) Cy(b, sx * 0.51f, 1.14f, 0.42f, sx * 0.51f, 1.14f, 0.88f, 0.035f, trim, 8);
            Bx(b, -0.2f, 1.175f, 0.7f, 0.3f, 0.02f, 0.13f, dark); Bx(b, -0.2f, 1.186f, 0.71f, 0.18f, 0.005f, 0.06f, v == 1 ? G(255, 70, 60, 0.8f) : G(90, 200, 255, 0.8f), LampMat);
            Bx(b, 0.24f, 1.19f, 0.68f, 0.3f, 0.02f, 0.38f, G(236, 232, 214)); Bx(b, 0.24f, 1.2f, 0.86f, 0.08f, 0.02f, 0.03f, Chrome); // clipboard rekam medis
            // selimut: di bagian kaki saat sandaran miring, menutup penuh untuk jenazah
            Func<float, float, float> bump = v == 3 ? BodyBump : (Func<float, float, float>)((u, w) => w > 0.1f ? 0.03f * Mathf.Sin(u * 9f + w * 4f) : 0f);
            if (tilt) Cloth(b, 0f, v == 2 ? 0.5f : 0.4f, 0.94f, v == 2 ? 1.05f : 1.22f, 0.64f, 0.26f, G(214, 222, 226), v * 13 + 5, bump, v == 1 ? 0.55f : 0f);
            else Cloth(b, 0f, 0.12f, 0.94f, 1.65f, 0.64f, 0.26f, G(214, 214, 206), v * 13 + 5, bump, 0.35f);
            if (v == 2) Bl(b, -0.2f, 0.9f, 0.66f, 0.28f, 0.2f, 0.05f, G(200, 210, 216), 8);        // selimut terlempar ke kaki
            CampModel.Worn(b, 11 + v, Steel, SteelD, panel);
        }
        static void CabM(MB b)
        {   // nakas pasien: badan putih, laci & pintu warna, roda, rel handuk, kendi air, gelas, kotak tisu, botol obat
            Color body = G(236, 236, 232), front = G(150, 186, 210);
            Bx(b, 0f, 0f, 0.42f, 0.5f, 0.45f, 0.72f, body); Bx(b, 0f, 0f, 0.045f, 0.44f, 0.4f, 0.05f, SteelD);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.19f, sy * 0.16f, 0.03f);
            Bx(b, 0f, 0.228f, 0.67f, 0.46f, 0.01f, 0.17f, front); Bx(b, 0f, 0.238f, 0.69f, 0.2f, 0.02f, 0.018f, Chrome);
            Bx(b, 0f, 0.228f, 0.33f, 0.46f, 0.01f, 0.44f, front); Bx(b, 0.18f, 0.238f, 0.36f, 0.018f, 0.02f, 0.14f, Chrome);
            Bx(b, 0f, 0f, 0.795f, 0.53f, 0.48f, 0.03f, G(204, 198, 188)); Bx(b, 0f, -0.23f, 0.83f, 0.53f, 0.02f, 0.06f, G(204, 198, 188));
            Cy(b, -0.265f, -0.14f, 0.62f, -0.265f, 0.14f, 0.62f, 0.008f, Chrome, 4); Bx(b, -0.272f, 0f, 0.52f, 0.012f, 0.2f, 0.2f, G(240, 240, 236));
            Cy(b, 0.13f, 0.04f, 0.81f, 0.13f, 0.04f, 0.99f, 0.05f, G(190, 214, 226, 0.08f), 10); Cy(b, 0.13f, 0.04f, 0.99f, 0.13f, 0.04f, 1.01f, 0.03f, G(90, 150, 200), 8);
            Cy(b, 0.0f, 0.12f, 0.81f, 0.0f, 0.12f, 0.9f, 0.03f, G(226, 226, 222), 8);
            Bx(b, -0.12f, -0.07f, 0.85f, 0.2f, 0.11f, 0.08f, G(90, 150, 190)); Bx(b, -0.12f, -0.07f, 0.9f, 0.05f, 0.02f, 0.03f, G(245, 245, 240));
            Cy(b, -0.17f, 0.12f, 0.81f, -0.17f, 0.12f, 0.88f, 0.022f, G(200, 110, 40, 0.6f), 6);
        }
        // lemari pakaian pasien: dua pintu laminasi, gagang, label nama, kisi angin; varian ganjil satu pintu terbuka berisi gaun & tas
        static void WardrobeM(MB b, int v)
        {
            float w = 0.9f, d = 0.55f; Color body = G(228, 224, 214), door = v % 2 == 0 ? G(176, 198, 210) : G(212, 200, 178);
            Bx(b, 0f, 0f, 1.0f, w, d, 1.9f, body); Bx(b, 0f, 0f, 0.03f, w - 0.04f, d - 0.04f, 0.06f, SteelD); Bx(b, 0f, 0f, 1.965f, w + 0.03f, d + 0.03f, 0.03f, G(200, 196, 186));
            float fy = d * 0.5f + 0.008f;
            Bx(b, -w * 0.25f, fy, 1.0f, w * 0.5f - 0.02f, 0.016f, 1.82f, door); Bx(b, -0.04f, fy + 0.012f, 1.05f, 0.018f, 0.02f, 0.22f, Chrome);
            Bx(b, -w * 0.25f, fy + 0.009f, 1.7f, 0.18f, 0.004f, 0.06f, G(240, 236, 220));
            for (int i = 0; i < 4; i++) Bx(b, -w * 0.25f, fy + 0.009f, 0.24f + i * 0.04f, 0.26f, 0.004f, 0.012f, G(60, 64, 68));
            if (v % 2 == 1)
            {   // isi lemari yang terbuka: dinding dalam gelap, rak, gantungan, gaun pasien, tas
                Bx(b, w * 0.25f, d * 0.5f + 0.002f, 1.0f, w * 0.5f - 0.05f, 0.006f, 1.8f, G(52, 50, 48));
                Bx(b, w * 0.25f, d * 0.5f + 0.03f, 1.68f, w * 0.5f - 0.06f, 0.06f, 0.02f, body);
                Cy(b, 0.05f, d * 0.5f + 0.06f, 1.6f, w * 0.5f - 0.04f, d * 0.5f + 0.06f, 1.6f, 0.008f, Chrome, 4);
                Bx(b, w * 0.22f, d * 0.5f + 0.06f, 1.2f, 0.28f, 0.05f, 0.76f, G(140, 180, 204)); Bx(b, w * 0.3f, d * 0.5f + 0.09f, 1.25f, 0.2f, 0.04f, 0.6f, G(226, 226, 220));
                Bx(b, w * 0.25f, d * 0.5f + 0.1f, 0.18f, 0.3f, 0.18f, 0.26f, G(64, 52, 44)); Bx(b, w * 0.25f, d * 0.5f + 0.1f, 0.34f, 0.12f, 0.02f, 0.06f, G(40, 34, 30));
                var m = b.m; b.m = m * Matrix4x4.TRS(P(w * 0.5f, fy, 0f), Quaternion.Euler(0f, 0f, -68f), Vector3.one);
                Bx(b, -w * 0.25f, 0f, 1.0f, w * 0.5f - 0.02f, 0.016f, 1.82f, door); Bx(b, -w * 0.46f, 0.012f, 1.05f, 0.018f, 0.02f, 0.22f, Chrome); b.m = m;
            }
            else { Bx(b, w * 0.25f, fy, 1.0f, w * 0.5f - 0.02f, 0.016f, 1.82f, door); Bx(b, 0.04f, fy + 0.012f, 1.05f, 0.018f, 0.02f, 0.22f, Chrome); }
            CampModel.Worn(b, 151 + v, body, door);
        }
        // lemari arsip baja 4 laci: satu laci tertarik berisi map rekam medis
        static void FileCabM(MB b, int v)
        {
            Color c = v % 2 == 0 ? G(150, 156, 160, 0.4f) : G(186, 182, 170, 0.4f); float w = 0.48f, d = 0.62f;
            Bx(b, 0f, 0f, 0.67f, w, d, 1.32f, c);
            for (int i = 0; i < 4; i++)
            {
                float h = 0.2f + i * 0.32f; bool open = i == (v + 1) % 4 && v != 2;
                float y = d * 0.5f + 0.008f + (open ? 0.38f : 0f);
                if (open) { Bx(b, 0f, d * 0.5f + 0.19f, h, w - 0.06f, 0.38f, 0.26f, Color.Lerp(c, Black, 0.35f)); for (int k = 0; k < 7; k++) Bx(b, -0.16f + k * 0.053f, d * 0.5f + 0.2f, h + 0.13f + 0.02f * (k % 2), 0.012f, 0.34f, 0.2f, k % 3 == 0 ? G(220, 190, 90) : k % 3 == 1 ? G(236, 226, 190) : G(130, 170, 200)); }
                Bx(b, 0f, y, h, w - 0.03f, 0.016f, 0.29f, c); Bx(b, 0f, y + 0.014f, h + 0.06f, 0.16f, 0.02f, 0.025f, Chrome); Bx(b, 0f, y + 0.009f, h - 0.04f, 0.1f, 0.004f, 0.04f, G(240, 236, 220));
            }
            if (v == 3) Bx(b, 0.05f, 0f, 1.39f, 0.3f, 0.24f, 0.1f, G(220, 190, 90));
            CampModel.Worn(b, 161 + v, c);
        }
        // meja komputer: daun lebar, dua monitor (mati), CPU di bawah meja, keyboard & mouse, telepon, map, kertas berserakan,
        // headset, cangkir, kursi kantor beroda. Varian 1: monitor terguling & kursi menjauh
        static void PcDeskM(MB b, int v)
        {
            Color leg = G(70, 74, 80, 0.4f), top = v == 0 ? G(176, 166, 146) : G(150, 154, 158);
            Bx(b, 0f, 0f, 0.74f, 1.8f, 0.75f, 0.04f, top); foreach (int s in new[] { -1, 1 }) Bx(b, s * 0.86f, 0f, 0.36f, 0.05f, 0.7f, 0.72f, leg);
            Bx(b, 0f, -0.33f, 0.45f, 1.66f, 0.03f, 0.48f, leg);
            Bx(b, 0.6f, -0.05f, 0.27f, 0.22f, 0.46f, 0.46f, G(30, 30, 32)); Bx(b, 0.6f, 0.181f, 0.4f, 0.16f, 0.005f, 0.02f, G(60, 200, 255, 0.8f), LampMat);
            for (int i = 0; i < 2; i++)
            {
                float x = -0.45f + i * 0.62f; bool down = v == 1 && i == 1;
                Bx(b, x, -0.22f, 0.765f, 0.22f, 0.16f, 0.02f, Black);
                if (down) { Bx(b, x + 0.05f, -0.05f, 0.79f, 0.56f, 0.34f, 0.04f, Black); continue; }
                Cy(b, x, -0.24f, 0.77f, x, -0.24f, 0.9f, 0.02f, Black, 5); Bx(b, x, -0.24f, 1.08f, 0.56f, 0.04f, 0.34f, Black); Bx(b, x, -0.217f, 1.08f, 0.52f, 0.004f, 0.3f, G(18, 26, 34, 0.05f));
            }
            Bx(b, -0.15f, 0.08f, 0.765f, 0.46f, 0.15f, 0.015f, G(40, 40, 42)); Bl(b, 0.18f, 0.1f, 0.77f, 0.03f, 0.05f, 0.015f, G(40, 40, 42), 6);
            Bx(b, 0.62f, -0.2f, 0.79f, 0.2f, 0.17f, 0.06f, G(44, 44, 46)); Cy(b, 0.55f, -0.2f, 0.84f, 0.69f, -0.2f, 0.84f, 0.02f, G(44, 44, 46), 6);
            for (int i = 0; i < 6; i++) Bx(b, -0.75f + (i % 3) * 0.06f, 0.05f - (i / 3) * 0.12f, 0.765f + i * 0.004f, 0.22f, 0.3f, 0.004f, G(236, 234, 226));
            for (int i = 0; i < 3; i++) Bx(b, 0.38f, 0.16f, 0.775f + i * 0.03f, 0.24f, 0.31f, 0.028f, i % 2 == 0 ? G(220, 190, 90) : G(120, 170, 210));
            Cy(b, -0.82f, 0.22f, 0.76f, -0.82f, 0.22f, 0.85f, 0.035f, G(236, 236, 230), 8); Bl(b, 0.05f, 0.25f, 0.8f, 0.09f, 0.08f, 0.04f, Black, 8);
            float cyy = v == 1 ? 0.95f : 0.62f, cx = v == 1 ? 0.3f : 0f;
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.up, i * 72f) * 0.28f; Cy(b, cx, cyy, 0.09f, cx + d.x, cyy + d.y, 0.07f, 0.018f, G(40, 40, 42), 4); Wheel(b, cx + d.x, cyy + d.y, 0.03f); }
            Cy(b, cx, cyy, 0.09f, cx, cyy, 0.42f, 0.025f, Chrome, 6); Bx(b, cx, cyy, 0.46f, 0.48f, 0.46f, 0.07f, G(40, 46, 60)); Bx(b, cx, cyy + 0.24f, 0.8f, 0.44f, 0.06f, 0.5f, G(40, 46, 60));
            CampModel.Worn(b, 171 + v, top, leg);
        }
        // rak server / panel BMS: pintu berlubang, deret lampu status hijau & kuning (baterai UPS masih menyala)
        static void ServerM(MB b, int v)
        {
            Color body = G(34, 36, 40, 0.4f);
            Bx(b, 0f, 0f, 1.0f, 0.62f, 0.86f, 2.0f, body); Bx(b, 0f, 0.435f, 1.0f, 0.56f, 0.01f, 1.9f, G(22, 24, 26, 0.5f));
            for (int u = 0; u < 9; u++)
            {
                float h = 0.3f + u * 0.18f; Bx(b, 0f, 0.442f, h, 0.5f, 0.004f, 0.012f, G(60, 62, 66, 0.4f));
                if ((u + v) % 3 != 2) Bx(b, -0.18f + 0.06f * (u % 3), 0.446f, h + 0.06f, 0.025f, 0.004f, 0.02f, (u + v) % 4 == 0 ? G(255, 190, 40, 0.8f) : G(60, 255, 120, 0.8f), LampMat);
            }
            Bx(b, 0.24f, 0.45f, 1.05f, 0.03f, 0.03f, 0.2f, Chrome); Bx(b, 0f, 0.446f, 1.86f, 0.2f, 0.004f, 0.05f, G(240, 236, 220));
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.24f, sy * 0.34f, 0.03f);
        }
        // tangga lipat aluminium (A), anak tangga beralur, baki cat di atas
        static void LadderM(MB b)
        {
            Color al = G(190, 194, 198, 0.2f);
            foreach (int sx in new[] { -1, 1 }) { Cy(b, sx * 0.24f, -0.32f, 0f, sx * 0.18f, -0.02f, 1.5f, 0.022f, al, 5); Cy(b, sx * 0.24f, 0.32f, 0f, sx * 0.18f, 0.02f, 1.5f, 0.022f, al, 5); }
            for (int i = 0; i < 4; i++) { float h = 0.32f + i * 0.33f, y = -0.32f + (h / 1.5f) * 0.3f; Bx(b, 0f, y, h, 0.44f, 0.09f, 0.025f, al); }
            Bx(b, 0f, 0f, 1.52f, 0.4f, 0.14f, 0.04f, G(220, 120, 40)); Cy(b, 0f, 0.3f, 0.6f, 0f, 0.3f, 0.6f, 0.01f, G(200, 60, 40), 4);
        }
        // gulungan kabel kayu: dua piringan, poros, kabel hitam / oranye
        static void ReelM(MB b, int v)
        {
            Color wood = G(146, 110, 70);
            foreach (int s in new[] { -1, 1 }) Cy(b, s * 0.36f, 0f, 0.4f, s * 0.31f, 0f, 0.4f, 0.4f, wood, 14);
            Cy(b, -0.31f, 0f, 0.4f, 0.31f, 0f, 0.4f, 0.27f, v == 0 ? G(30, 30, 32) : G(220, 110, 30), 14);
            Cy(b, -0.38f, 0f, 0.4f, 0.38f, 0f, 0.4f, 0.06f, G(80, 60, 40), 8);
            Cy(b, 0.1f, 0.25f, 0.2f, 0.4f, 0.65f, 0.02f, 0.03f, v == 0 ? G(30, 30, 32) : G(220, 110, 30), 6);
        }
        // ranjang periksa: rangka baja, matras vinil, sandaran naik, gulungan kertas, tangga pijakan dua anak tangga
        static void CouchM(MB b)
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * 0.28f, sy * 0.82f, 0f, sx * 0.28f, sy * 0.82f, 0.6f, 0.022f, Steel, 6);
            Bx(b, 0f, 0f, 0.6f, 0.64f, 1.84f, 0.05f, Steel); Bx(b, 0f, 0f, 0.2f, 0.6f, 1.7f, 0.02f, SteelD);
            Bx(b, 0f, 0.3f, 0.68f, 0.66f, 1.3f, 0.12f, Vinyl);
            var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, -0.35f, 0.62f), Quaternion.Euler(28f, 0f, 0f), Vector3.one); Bx(b, 0f, -0.28f, 0.06f, 0.66f, 0.56f, 0.12f, Vinyl); b.m = m;
            Bx(b, 0f, 0.25f, 0.745f, 0.5f, 1.4f, 0.006f, G(240, 238, 230)); Cy(b, -0.3f, 0.95f, 0.66f, 0.3f, 0.95f, 0.66f, 0.06f, G(240, 238, 230), 10);
            Bx(b, 0.55f, 0.5f, 0.11f, 0.32f, 0.4f, 0.04f, SteelD); Bx(b, 0.55f, 0.42f, 0.27f, 0.32f, 0.24f, 0.04f, SteelD);
            foreach (int sy in new[] { -1, 1 }) Cy(b, 0.55f, 0.5f + sy * 0.18f, 0f, 0.55f, 0.5f + sy * 0.18f, 0.27f, 0.012f, Steel, 4);
        }
        static void IvM(MB b, int v)
        {
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.right, i * 72f) * 0.26f; Cy(b, 0f, 0f, 0.08f, d.x, d.y, 0.05f, 0.012f, Chrome, 4); Bl(b, d.x, d.y, 0.03f, 0.03f, 0.03f, 0.03f, Rubber, 5); }
            Cy(b, 0f, 0f, 0.05f, 0f, 0f, 2.05f, 0.014f, Chrome, 6); Cy(b, -0.16f, 0f, 2.0f, 0.16f, 0f, 2.0f, 0.01f, Chrome, 4);
            Bx(b, 0.12f, 0f, 1.83f, 0.13f, 0.04f, 0.24f, v == 0 ? G(220, 210, 160, 0.9f) : G(150, 16, 16, 0.9f)); Cy(b, 0.12f, 0f, 1.7f, 0.2f, 0.3f, 0.7f, 0.006f, G(230, 230, 220), 4);
            Bx(b, 0f, 0.03f, 1.1f, 0.18f, 0.12f, 0.2f, G(210, 214, 216)); Bx(b, 0f, 0.09f, 1.12f, 0.12f, 0.01f, 0.08f, G(80, 255, 140, 0.8f), LampMat); // pompa infus
        }
        static void MonitorM(MB b)
        {
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.right, i * 72f) * 0.24f; Cy(b, 0f, 0f, 0.07f, d.x, d.y, 0.04f, 0.014f, Chrome, 4); }
            Cy(b, 0f, 0f, 0.05f, 0f, 0f, 1.35f, 0.02f, Chrome, 6);
            Bx(b, 0f, 0f, 1.5f, 0.46f, 0.16f, 0.36f, G(222, 222, 216)); Bx(b, 0f, 0.083f, 1.5f, 0.38f, 0.01f, 0.28f, G(6, 10, 8, 1f), LampMat);
            Color[] wc = { G(60, 255, 120, 1f), G(255, 220, 60, 1f), G(80, 200, 255, 1f) };
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < 9; i++)
                {   // garis jantung, napas, oksigen
                    float x0 = -0.17f + i * 0.038f, h = 1.58f - k * 0.08f, a = k == 0 && i % 4 == 2 ? 0.05f : 0.008f * Mathf.Sin(i * 2.1f + k);
                    Bx(b, x0 + 0.019f, 0.09f, h + a * 0.5f, 0.04f, 0.005f, 0.006f + Mathf.Abs(a), wc[k], LampMat);
                }
        }
        static void VentM(MB b)
        {
            Bx(b, 0f, 0f, 0.55f, 0.5f, 0.45f, 0.7f, G(214, 216, 212)); Bx(b, 0f, 0.23f, 0.78f, 0.3f, 0.01f, 0.2f, G(10, 30, 40, 0.8f), LampMat);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.2f, sy * 0.18f);
            Cy(b, 0.15f, 0.2f, 0.6f, 0.3f, 0.9f, 0.7f, 0.025f, G(200, 220, 230), 6); Cy(b, -0.1f, 0.2f, 0.6f, 0.1f, 0.9f, 0.68f, 0.025f, G(120, 170, 220), 6);
        }
        // tirai sekat ranjang: rel plafon + gantungan, kain tebal berlipat-lipat (dua permukaan + keliman) yang sebagian ditarik.
        // Lipatannya dalam (+-0.11) supaya dari kamera miring terbaca sebagai kain bergelombang, bukan garis tipis.
        static void CurtainM(MB b, int v, Color c)
        {
            const float len = 2.3f, top = 2.22f, bottom = 0.30f, th = 0.022f;
            Cy(b, 0f, -len * 0.5f, 2.3f, 0f, len * 0.5f, 2.3f, 0.02f, Chrome, 6);                       // rel plafon
            foreach (float y in new[] { -len * 0.5f, len * 0.5f }) Cy(b, 0f, y, 2.3f, 0f, y, 2.62f, 0.012f, Chrome, 5); // batang gantung ke plafon
            float open = 0.5f + 0.45f * (v % 3) / 2f, span = len * open;                                  // sebagian ditarik ke satu sisi
            int folds = Mathf.Max(4, Mathf.RoundToInt(span / 0.17f)); const int per = 6; int n = folds * per;
            float amp = 0.105f, k = folds * Mathf.PI / span, y0 = -len * 0.5f + 0.03f;
            float X(float y, float hk) => Mathf.Sin((y - y0) * k + v * 0.7f) * amp * (0.85f + 0.3f * hk) + hk * hk * 0.05f * Mathf.Sin(v * 1.7f + y * 2.3f);
            for (int i = 0; i <= folds; i++) { float y = y0 + span * i / folds; Cy(b, X(y, 0f), y, 2.3f, X(y, 0f), y, top + 0.02f, 0.01f, Chrome, 4); } // ring gantungan
            int fab = b.v.Count;
            for (int side = -1; side <= 1; side += 2)
            {
                int s0 = b.v.Count;
                for (int i = 0; i <= n; i++)
                {
                    float y = y0 + span * i / n; float ph = (y - y0) * k + v * 0.7f;
                    for (int r = 0; r < 2; r++)
                    {
                        float hk = r == 0 ? 0f : 1f, h = r == 0 ? top : bottom + 0.04f * Mathf.Sin(y * 7f + v);
                        float x = X(y, hk), dx = Mathf.Cos(ph) * amp * k * (0.85f + 0.3f * hk);
                        var nor = new Vector3(1f, -dx, 0f).normalized * side;
                        float shade = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Cos(ph)) - hk * 0.06f; var col = c * shade; col.a = c.a;
                        b.Add(P(x + nor.x * th, y + nor.y * th, h), nor, col);
                    }
                    if (i > 0) { int q = s0 + i * 2; if (side > 0) { b.Tri(q - 2, q - 1, q + 1); b.Tri(q - 2, q + 1, q); } else { b.Tri(q - 2, q + 1, q - 1); b.Tri(q - 2, q, q + 1); } }
                }
            }
            // keliman bawah: pita gelap yang menutup celah antara dua permukaan kain
            for (int i = 0; i < n; i++)
            {
                float ya = y0 + span * i / n, yb = y0 + span * (i + 1) / n;
                float ha = bottom + 0.04f * Mathf.Sin(ya * 7f + v), hb = bottom + 0.04f * Mathf.Sin(yb * 7f + v);
                var hem = c * 0.6f; hem.a = c.a;
                b.Quad(P(X(ya, 1f) - th, ya, ha), P(X(ya, 1f) + th, ya, ha), P(X(yb, 1f) + th, yb, hb), P(X(yb, 1f) - th, yb, hb), hem, false, Vector3.forward);
            }
            CarModel.Tag(b, fab, 4f); // bahan kain
        }
        static void GurneyM(MB b, string load, int v)
        {
            Bx(b, 0f, 0f, 0.62f, 0.66f, 2.0f, 0.06f, Steel); Bx(b, 0f, 0f, 0.30f, 0.5f, 1.8f, 0.04f, SteelD);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Cy(b, sx * 0.26f, sy * 0.85f, 0.6f, sx * 0.26f, sy * 0.85f, 0.1f, 0.02f, Steel, 5); Wheel(b, sx * 0.26f, sy * 0.85f, 0.06f); }
            foreach (int sx in new[] { -1, 1 }) Bx(b, sx * 0.35f, 0f, 0.74f, 0.03f, 1.5f, 0.03f, Chrome);
            Bx(b, 0f, 0.1f, 0.69f, 0.6f, 1.75f, 0.08f, G(52, 68, 92));
            if (load == "bag") { Bl(b, 0f, 0.05f, 0.82f, 0.27f, 0.86f, 0.12f, G(20, 22, 24, 0.7f), 14); Bl(b, 0f, -0.72f, 0.85f, 0.15f, 0.14f, 0.1f, G(20, 22, 24, 0.7f), 10); Cy(b, -0.05f, -0.8f, 0.94f, 0.0f, 0.8f, 0.92f, 0.008f, Chrome, 4); }
            else if (load == "sheet") Cloth(b, 0f, 0.06f, 0.6f, 1.8f, 0.74f, 0.22f, G(220, 220, 212), 9 + v, BodyBump, 0.45f);
            else Bx(b, 0f, -0.55f, 0.86f, 0.56f, 0.5f, 0.06f, G(210, 214, 216));
            CampModel.Worn(b, 7 + v, Steel, SteelD);
        }
        static void WheelchairM(MB b)
        {
            foreach (int s in new[] { -1, 1 })
            {
                for (int i = 0; i < 16; i++) { var a = Rot(Vector2.up, i * 22.5f) * 0.3f; var e = Rot(Vector2.up, (i + 1) * 22.5f) * 0.3f; Cy(b, s * 0.31f, -0.1f + a.x, 0.31f + a.y, s * 0.31f, -0.1f + e.x, 0.31f + e.y, 0.022f, Rubber, 5); }
                Cy(b, s * 0.31f, -0.1f, 0.31f, s * 0.31f, -0.1f, 0.31f + 0.27f, 0.006f, Chrome, 3); Wheel(b, s * 0.22f, 0.32f, 0.05f);
                Cy(b, s * 0.24f, -0.25f, 0.5f, s * 0.24f, -0.3f, 1.0f, 0.016f, Chrome, 5); Cy(b, s * 0.24f, -0.3f, 1.0f, s * 0.24f, -0.42f, 1.0f, 0.02f, Rubber, 5);
                Cy(b, s * 0.2f, 0.25f, 0.5f, s * 0.18f, 0.42f, 0.12f, 0.014f, Chrome, 5); Bx(b, s * 0.12f, 0.45f, 0.1f, 0.16f, 0.12f, 0.02f, SteelD);
            }
            Bx(b, 0f, 0f, 0.5f, 0.46f, 0.44f, 0.05f, Black); Bx(b, 0f, -0.25f, 0.76f, 0.46f, 0.04f, 0.42f, Black);
        }
        static void ChairM(MB b, bool fallen)
        {   // kursi penunggu: rangka pipa krom kaki ski, dudukan & sandaran busa vinil, sandaran tangan
            var m = b.m; if (fallen) b.m = m * Matrix4x4.TRS(P(0f, 0f, 0.22f), Quaternion.Euler(80f, 0f, 0f), Vector3.one);
            foreach (int s in new[] { -1, 1 })
            {
                Cy(b, s * 0.24f, 0.22f, 0.02f, s * 0.24f, -0.22f, 0.02f, 0.014f, Chrome, 5);
                Cy(b, s * 0.24f, 0.2f, 0.02f, s * 0.24f, 0.18f, 0.43f, 0.013f, Chrome, 5); Cy(b, s * 0.24f, -0.2f, 0.02f, s * 0.24f, -0.22f, 0.92f, 0.013f, Chrome, 5);
                Cy(b, s * 0.24f, 0.18f, 0.62f, s * 0.24f, -0.21f, 0.62f, 0.013f, Chrome, 5); Cy(b, s * 0.24f, 0.18f, 0.43f, s * 0.24f, 0.18f, 0.62f, 0.013f, Chrome, 5);
                Bx(b, s * 0.24f, -0.02f, 0.64f, 0.06f, 0.32f, 0.025f, Black);
            }
            Bx(b, 0f, 0.0f, 0.45f, 0.44f, 0.42f, 0.04f, G(60, 62, 66)); Bx(b, 0f, 0.0f, 0.49f, 0.42f, 0.4f, 0.06f, Vinyl);
            Bx(b, 0f, -0.21f, 0.74f, 0.42f, 0.04f, 0.32f, G(60, 62, 66)); Bx(b, 0f, -0.18f, 0.74f, 0.4f, 0.04f, 0.3f, Vinyl);
            b.m = m;
        }
        static void SeatsM(MB b, int n)
        {
            float w = 0.62f, L = n * w; Bx(b, 0f, -0.05f, 0.38f, L, 0.06f, 0.05f, SteelD);
            foreach (int s in new[] { -1, 1 }) { Cy(b, s * L * 0.42f, -0.05f, 0.38f, s * L * 0.42f, -0.2f, 0f, 0.02f, SteelD, 5); Cy(b, s * L * 0.42f, -0.05f, 0.38f, s * L * 0.42f, 0.15f, 0f, 0.02f, SteelD, 5); }
            for (int i = 0; i < n; i++)
            {
                float x = -L * 0.5f + w * (i + 0.5f); var c = i == 2 ? G(40, 66, 96) : Vinyl;
                Bx(b, x, 0.04f, 0.45f, w - 0.06f, 0.44f, 0.06f, c); Bx(b, x, -0.2f, 0.72f, w - 0.06f, 0.05f, 0.42f, c);
                if (i > 0) Bx(b, x - w * 0.5f, 0f, 0.6f, 0.04f, 0.36f, 0.03f, SteelD);
            }
        }
        static void NurseM(MB b)
        {
            // meja jaga perawat: dinding depan tinggi, meja kerja di belakang, 2 komputer menyala, map, telepon
            Bx(b, 0f, 0.42f, 0.55f, 3.4f, 0.12f, 1.1f, G(186, 160, 120)); Bx(b, 0f, 0.42f, 1.12f, 3.5f, 0.28f, 0.04f, G(226, 222, 212));
            Bx(b, 0f, 0.42f, 0.4f, 3.36f, 0.13f, 0.06f, G(120, 150, 170));
            Bx(b, 0f, 0f, 0.76f, 3.3f, 0.7f, 0.04f, G(210, 206, 196)); foreach (int s in new[] { -1, 1 }) Bx(b, s * 1.6f, -0.05f, 0.38f, 0.05f, 0.6f, 0.76f, Lam);
            foreach (float x in new[] { -0.9f, 0.6f })
            {
                Bx(b, x, -0.05f, 0.95f, 0.5f, 0.04f, 0.32f, Black); Bx(b, x, -0.025f, 0.96f, 0.46f, 0.005f, 0.27f, G(40, 90, 130, 0.9f), LampMat); Bx(b, x, -0.1f, 0.8f, 0.1f, 0.1f, 0.06f, Black);
                Bx(b, x, 0.15f, 0.785f, 0.42f, 0.14f, 0.015f, G(40, 40, 42));
            }
            Bx(b, 1.3f, 0.1f, 0.81f, 0.24f, 0.32f, 0.06f, G(64, 110, 170)); Bx(b, -1.4f, 0.05f, 0.8f, 0.18f, 0.2f, 0.05f, Black);
            for (int i = 0; i < 6; i++) Bx(b, -0.2f + i * 0.05f, 0.1f, 0.85f + 0.01f * (i % 2), 0.03f, 0.24f, 0.16f, i % 2 == 0 ? G(226, 214, 150) : G(160, 200, 226));
            Bx(b, -0.2f, -0.6f, 0.46f, 0.46f, 0.44f, 0.06f, Black); Cy(b, -0.2f, -0.6f, 0.44f, -0.2f, -0.6f, 0.08f, 0.025f, Chrome, 5); Bx(b, -0.2f, -0.82f, 0.76f, 0.44f, 0.05f, 0.4f, Black);
        }
        static void DeskM(MB b)
        {   // meja dokter: daun laminasi berbibir, kabinet laci, panel kaki; monitor, keyboard & mouse, telepon, map rekam medis, lampu meja,
            // stetoskop, cangkir kopi; kursi kantor kaki bintang beroda
            Color leg = G(150, 146, 136), drw = G(172, 168, 158);
            Bx(b, 0f, 0f, 0.74f, 1.6f, 0.75f, 0.04f, Lam); Bx(b, 0f, 0f, 0.715f, 1.62f, 0.77f, 0.012f, G(120, 110, 96));
            Bx(b, -0.76f, 0f, 0.36f, 0.04f, 0.7f, 0.72f, leg); Bx(b, -0.05f, -0.33f, 0.45f, 1.36f, 0.03f, 0.5f, leg);
            Bx(b, 0.56f, 0f, 0.36f, 0.44f, 0.7f, 0.72f, leg);
            for (int i = 0; i < 3; i++) { Bx(b, 0.56f, 0.352f, 0.14f + i * 0.22f, 0.4f, 0.01f, 0.19f, drw); Bx(b, 0.56f, 0.362f, 0.2f + i * 0.22f, 0.14f, 0.015f, 0.015f, Chrome); }
            Bx(b, 0.4f, -0.2f, 0.96f, 0.52f, 0.04f, 0.34f, Black); Bx(b, 0.4f, -0.175f, 0.97f, 0.48f, 0.005f, 0.29f, G(30, 80, 120, 0.7f), LampMat); Bx(b, 0.4f, -0.25f, 0.8f, 0.1f, 0.1f, 0.06f, Black);
            Bx(b, 0.35f, 0.05f, 0.765f, 0.44f, 0.15f, 0.015f, G(40, 40, 42)); Bl(b, 0.66f, 0.08f, 0.77f, 0.03f, 0.05f, 0.015f, G(40, 40, 42), 6);
            for (int i = 0; i < 5; i++) Bx(b, -0.4f + i * 0.04f, 0.0f, 0.77f + i * 0.004f, 0.22f, 0.3f, 0.004f, G(236, 234, 226));
            for (int i = 0; i < 4; i++) Bx(b, -0.12f, -0.18f, 0.775f + i * 0.03f, 0.24f, 0.31f, 0.028f, i % 2 == 0 ? G(220, 190, 90) : G(120, 170, 210));
            Bx(b, -0.6f, -0.22f, 0.79f, 0.2f, 0.17f, 0.06f, G(44, 44, 46)); Cy(b, -0.67f, -0.22f, 0.84f, -0.53f, -0.22f, 0.84f, 0.02f, G(44, 44, 46), 6);
            Cy(b, -0.68f, 0.05f, 0.76f, -0.68f, 0.05f, 0.78f, 0.06f, G(40, 40, 42), 8); Cy(b, -0.68f, 0.05f, 0.78f, -0.62f, -0.05f, 1.08f, 0.012f, Chrome, 4);
            Cy(b, -0.62f, -0.05f, 1.08f, -0.5f, 0.06f, 1.05f, 0.05f, G(226, 226, 220), 8, 0.03f);
            Cy(b, -0.35f, 0.18f, 0.765f, -0.22f, 0.24f, 0.765f, 0.008f, Black, 4); Cy(b, -0.22f, 0.24f, 0.765f, -0.3f, 0.1f, 0.765f, 0.008f, Black, 4); Cy(b, -0.35f, 0.18f, 0.765f, -0.38f, 0.26f, 0.765f, 0.02f, Chrome, 6);
            Cy(b, 0.0f, 0.26f, 0.76f, 0.0f, 0.26f, 0.85f, 0.035f, G(236, 236, 230), 8); Cy(b, 0.0f, 0.26f, 0.85f, 0.0f, 0.26f, 0.852f, 0.03f, G(60, 36, 24), 8);
            // kursi kantor
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.up, i * 72f) * 0.28f; Cy(b, 0f, 0.62f, 0.09f, d.x, 0.62f + d.y, 0.07f, 0.018f, G(40, 40, 42), 4); Wheel(b, d.x, 0.62f + d.y, 0.03f); }
            Cy(b, 0f, 0.62f, 0.09f, 0f, 0.62f, 0.42f, 0.025f, Chrome, 6);
            Bx(b, 0f, 0.62f, 0.46f, 0.48f, 0.46f, 0.07f, Black); Bx(b, 0f, 0.86f, 0.8f, 0.44f, 0.06f, 0.5f, Black);
            foreach (int s in new[] { -1, 1 }) { Bx(b, s * 0.25f, 0.6f, 0.62f, 0.04f, 0.3f, 0.03f, G(40, 40, 42)); Cy(b, s * 0.25f, 0.68f, 0.48f, s * 0.25f, 0.68f, 0.62f, 0.012f, G(40, 40, 42), 4); }
        }
        // rak rekam medis (depan = +y): rak baja terbuka 5 tingkat penuh map berwarna dengan tab, label REKAM MEDIS. Varian 2: berantakan
        static void RecordRackM(MB b, int v)
        {
            Color st = G(150, 156, 160, 0.3f); var r = new System.Random(71 + v);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Bx(b, sx * 0.98f, sy * 0.23f, 1.0f, 0.04f, 0.04f, 2.0f, st);
            Color[] fc = { G(214, 70, 60), G(60, 120, 200), G(236, 196, 60), G(80, 160, 100), G(230, 226, 214), G(170, 110, 190), G(236, 150, 60) };
            for (int lv = 0; lv < 5; lv++)
            {
                float h = 0.08f + lv * 0.42f; Bx(b, 0f, 0f, h, 2.0f, 0.48f, 0.025f, st); Bx(b, 0f, 0.235f, h + 0.03f, 1.96f, 0.012f, 0.05f, G(120, 126, 132, 0.3f));
                if (lv == 4) break;
                float x = -0.94f;
                while (x < 0.92f)
                {
                    float w = 0.025f + (float)r.NextDouble() * 0.03f; if (r.NextDouble() < (v == 2 ? 0.22 : 0.06)) { x += 0.08f; continue; }
                    var c = fc[r.Next(fc.Length)]; float hh = 0.28f + (float)r.NextDouble() * 0.06f, lean = v == 2 && r.NextDouble() < 0.2 ? 0.04f : 0f;
                    Bx(b, x + w * 0.5f + lean, 0.02f, h + 0.0125f + hh * 0.5f, w, 0.36f, hh, c);
                    Bx(b, x + w * 0.5f + lean, 0.205f, h + 0.0125f + hh * 0.72f, w * 0.9f, 0.01f, 0.05f, Color.Lerp(c, Color.white, 0.6f));
                    x += w + 0.004f;
                }
            }
            Bx(b, 0f, 0.245f, 1.95f, 0.62f, 0.01f, 0.1f, G(236, 236, 230)); CarModel.Text(b, "REKAM MEDIS", P(0f, 0.252f, 1.95f), Vector3.left, Vector3.back, 0.0085f, G(30, 60, 140));
            if (v == 2) for (int i = 0; i < 5; i++) Bx(b, -0.6f + i * 0.3f, 0.45f + (float)r.NextDouble() * 0.25f, 0.006f + i * 0.002f, 0.24f, 0.32f, 0.01f, fc[i]);
            CampModel.Worn(b, 401 + v, st);
        }
        // mesin USG beroda: alas 5 roda, tiang, konsol dengan keyboard & trackball, layar di lengan (gambar kipas abu), tiga probe
        // di dudukan dengan kabel melingkar, printer termal kecil
        static void UltrasoundM(MB b)
        {
            Color body = G(226, 228, 224), dark = G(54, 58, 64);
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.up, i * 72f) * 0.28f; Cy(b, 0f, 0f, 0.08f, d.x, d.y, 0.06f, 0.025f, dark, 5); Wheel(b, d.x, d.y, 0.035f); }
            Bx(b, 0f, -0.05f, 0.42f, 0.44f, 0.4f, 0.62f, body); Bx(b, 0f, 0.155f, 0.4f, 0.36f, 0.01f, 0.4f, G(200, 202, 198));
            Bx(b, 0f, 0.02f, 0.78f, 0.56f, 0.5f, 0.08f, body); Bx(b, 0f, 0.1f, 0.825f, 0.42f, 0.22f, 0.012f, dark);
            for (int i = 0; i < 18; i++) Bx(b, -0.18f + (i % 6) * 0.072f, 0.04f + (i / 6) * 0.06f, 0.835f, 0.05f, 0.04f, 0.008f, G(90, 96, 104));
            Cy(b, 0.14f, 0.16f, 0.83f, 0.14f, 0.16f, 0.845f, 0.025f, G(40, 40, 44), 10); Bl(b, 0.14f, 0.16f, 0.85f, 0.018f, 0.018f, 0.014f, G(120, 180, 230, 1f), 8);
            Cy(b, 0f, -0.2f, 0.82f, 0f, -0.2f, 1.2f, 0.025f, Chrome, 6);
            Bx(b, 0f, -0.18f, 1.38f, 0.5f, 0.06f, 0.36f, dark); Bx(b, 0f, -0.148f, 1.38f, 0.44f, 0.006f, 0.3f, G(8, 10, 14, 1f), LampMat);
            for (int i = 0; i < 7; i++) { float t = i / 6f; Bx(b, (t - 0.5f) * 0.18f * (0.3f + t), -0.144f, 1.48f - t * 0.2f, 0.03f + t * 0.06f, 0.004f, 0.025f, G(150, 156, 160, 1f), LampMat); }
            for (int i = 0; i < 3; i++)
            {
                float x = -0.22f + i * 0.08f; Bx(b, x, 0.27f, 0.74f, 0.05f, 0.05f, 0.1f, G(70, 74, 80));
                Bl(b, x, 0.27f, 0.84f, 0.022f, 0.022f, 0.05f, G(236, 236, 232), 8);
                Cy(b, x, 0.29f, 0.7f, x + 0.05f, 0.34f, 0.35f, 0.006f, G(40, 40, 44), 4); Cy(b, x + 0.05f, 0.34f, 0.35f, x + 0.1f, 0.24f, 0.55f, 0.006f, G(40, 40, 44), 4);
            }
            Bx(b, 0.22f, -0.05f, 0.72f, 0.14f, 0.16f, 0.08f, G(60, 64, 70)); Bx(b, 0.22f, 0.04f, 0.74f, 0.08f, 0.01f, 0.03f, G(240, 240, 236));
        }
        // ranjang periksa: kabinet baja berlaci, matras vinil toska dengan sandaran kepala terangkat, gulungan kertas penutup,
        // anak tangga dua undakan di samping. Varian 1: kertas sobek & bercak darah
        static void ExamM(MB b, int v)
        {
            Color cab = G(214, 216, 212), vin = G(60, 130, 136, 0.4f), white = G(240, 240, 234);
            Bx(b, 0f, 0f, 0.3f, 0.66f, 1.8f, 0.52f, cab);
            for (int i = 0; i < 3; i++) { Bx(b, 0.335f, -0.5f + i * 0.5f, 0.32f, 0.01f, 0.44f, 0.34f, G(196, 198, 194)); Bx(b, 0.343f, -0.5f + i * 0.5f, 0.42f, 0.012f, 0.14f, 0.02f, Chrome); }
            Bx(b, 0f, 0.15f, 0.62f, 0.7f, 1.45f, 0.12f, vin);
            var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, -0.58f, 0.62f), Quaternion.Euler(-28f, 0f, 0f), Vector3.one);
            Bx(b, 0f, -0.2f, 0.06f, 0.7f, 0.42f, 0.12f, vin); b.m = m;
            Bx(b, 0f, 0.1f, 0.685f, 0.5f, 1.5f, 0.006f, white);
            if (v == 1) { Bx(b, 0.1f, 0.5f, 0.69f, 0.3f, 0.4f, 0.004f, G(250, 250, 246)); Bl(b, -0.05f, 0.2f, 0.69f, 0.12f, 0.08f, 0.006f, Blood, 8); }
            Cy(b, -0.28f, 0.9f, 0.6f, 0.28f, 0.9f, 0.6f, 0.05f, white, 10); Cy(b, -0.3f, 0.9f, 0.6f, -0.3f, 0.9f, 0.5f, 0.008f, Chrome, 4); Cy(b, 0.3f, 0.9f, 0.6f, 0.3f, 0.9f, 0.5f, 0.008f, Chrome, 4);
            Bx(b, 0.55f, 0.2f, 0.1f, 0.34f, 0.5f, 0.2f, G(170, 174, 178, 0.3f)); Bx(b, 0.55f, 0.12f, 0.25f, 0.34f, 0.3f, 0.1f, G(170, 174, 178, 0.3f));
            Bx(b, 0.55f, 0.2f, 0.205f, 0.32f, 0.46f, 0.01f, G(40, 40, 42)); Bx(b, 0.55f, 0.12f, 0.305f, 0.32f, 0.26f, 0.01f, G(40, 40, 42));
            CampModel.Worn(b, 451 + v, cab);
        }
        // kursi kantor kaki bintang beroda (dipakai pos perawat)
        static void OChair(MB b, float x, float y, float yaw, Color seat)
        {
            var m = b.m; b.m = m * Matrix4x4.TRS(P(x, y, 0f), Quaternion.Euler(0f, 0f, yaw), Vector3.one);
            for (int i = 0; i < 5; i++) { var d = Rot(Vector2.up, i * 72f) * 0.27f; Cy(b, 0f, 0f, 0.09f, d.x, d.y, 0.07f, 0.018f, G(40, 40, 42), 4); Wheel(b, d.x, d.y, 0.03f); }
            Cy(b, 0f, 0f, 0.09f, 0f, 0f, 0.42f, 0.025f, Chrome, 6);
            Bx(b, 0f, 0f, 0.46f, 0.48f, 0.46f, 0.07f, seat); Bx(b, 0f, 0.24f, 0.8f, 0.44f, 0.06f, 0.5f, seat);
            foreach (int s in new[] { -1, 1 }) { Bx(b, s * 0.25f, -0.02f, 0.62f, 0.04f, 0.3f, 0.03f, G(40, 40, 42)); Cy(b, s * 0.25f, 0.06f, 0.48f, s * 0.25f, 0.06f, 0.62f, 0.012f, G(40, 40, 42), 4); }
            b.m = m;
        }
        // pos perawat (depan = -y, menghadap koridor): panel konter tinggi toska + bibir kayu, meja kerja di baliknya, dua monitor,
        // keyboard, telepon, rak map rekam medis berwarna, printer, papan jadwal jaga, kursi kantor. Varian 1: berantakan (kertas, darah)
        static void NursePostM(MB b, int v)
        {
            Color teal = G(64, 140, 136, 0.5f), wood = G(176, 130, 86, 0.6f), top = G(214, 210, 200, 0.4f), white = G(238, 238, 232);
            const float W = 3.3f;
            Bx(b, 0f, -0.46f, 0.54f, W, 0.14f, 1.08f, teal);                                   // panel depan
            Bx(b, 0f, -0.5f, 1.1f, W + 0.06f, 0.3f, 0.04f, wood);                               // bibir konter
            Bx(b, 0f, -0.535f, 0.08f, W - 0.04f, 0.02f, 0.16f, G(40, 46, 50));                    // plint
            for (int i = -1; i <= 1; i += 2) Bx(b, i * 1.1f, -0.535f, 0.6f, 0.02f, 0.01f, 0.9f, G(48, 110, 108, 0.5f));
            CarModel.Text(b, "POS PERAWAT", P(0f, -0.54f, 0.72f), Vector3.right, Vector3.back, 0.026f, white);
            CarModel.Box(b, P(-1.32f, -0.54f, 0.72f), new Vector3(0.16f, 0.01f, 0.16f), G(200, 40, 40)); CarModel.Box(b, P(-1.32f, -0.546f, 0.72f), new Vector3(0.1f, 0.01f, 0.035f), white); CarModel.Box(b, P(-1.32f, -0.546f, 0.72f), new Vector3(0.035f, 0.01f, 0.1f), white);
            foreach (int s in new[] { -1, 1 }) Bx(b, s * (W * 0.5f - 0.05f), 0f, 0.54f, 0.1f, 0.9f, 1.08f, teal);   // sisi samping
            Bx(b, 0f, -0.08f, 0.74f, W - 0.2f, 0.62f, 0.04f, top);                              // meja kerja
            Bx(b, -1.15f, -0.08f, 0.36f, 0.42f, 0.56f, 0.7f, G(190, 190, 184));                // laci
            for (int i = 0; i < 3; i++) Bx(b, -1.15f, 0.205f, 0.16f + i * 0.22f, 0.3f, 0.01f, 0.02f, Chrome);
            // monitor (punggung menghadap koridor), keyboard, mouse
            foreach (float mx in new[] { -0.45f, 0.35f })
            {
                Bx(b, mx, -0.2f, 0.77f, 0.2f, 0.14f, 0.02f, G(36, 36, 38)); Cy(b, mx, -0.22f, 0.77f, mx, -0.22f, 0.92f, 0.02f, G(36, 36, 38), 6);
                Bx(b, mx, -0.24f, 1.07f, 0.56f, 0.05f, 0.34f, G(30, 30, 32)); Bx(b, mx, -0.211f, 1.07f, 0.52f, 0.006f, 0.3f, v == 1 && mx > 0f ? G(20, 22, 26) : G(80, 150, 200, 1f), LampMat);
                Bx(b, mx, 0.05f, 0.77f, 0.44f, 0.14f, 0.02f, G(50, 50, 52)); Bl(b, mx + 0.32f, 0.06f, 0.775f, 0.03f, 0.05f, 0.015f, G(50, 50, 52), 6);
            }
            // telepon, rak map berwarna, tumpukan kertas, cangkir, stetoskop
            Bx(b, 0.95f, -0.15f, 0.79f, 0.22f, 0.18f, 0.06f, G(40, 40, 42)); Bx(b, 0.95f, -0.2f, 0.835f, 0.2f, 0.05f, 0.03f, G(40, 40, 42));
            Bx(b, 1.3f, -0.2f, 0.9f, 0.4f, 0.26f, 0.3f, G(170, 172, 176, 0.3f));
            for (int i = 0; i < 9; i++) Bx(b, 1.13f + i * 0.04f, -0.2f, 0.92f, 0.03f, 0.22f, 0.3f, i % 4 == 0 ? G(200, 60, 50) : i % 4 == 1 ? G(60, 120, 200) : i % 4 == 2 ? G(230, 190, 50) : G(80, 160, 90));
            for (int i = 0; i < 4; i++) Bx(b, -0.05f + i * 0.004f, 0.12f, 0.765f + i * 0.008f, 0.21f, 0.29f, 0.008f, white);
            Cy(b, 0.62f, 0.15f, 0.76f, 0.62f, 0.15f, 0.86f, 0.035f, white, 8); Cy(b, 0.62f, 0.15f, 0.86f, 0.62f, 0.15f, 0.862f, 0.03f, G(60, 36, 24), 8);
            Cy(b, -0.8f, 0.05f, 0.765f, -0.68f, 0.14f, 0.765f, 0.008f, Black, 4); Cy(b, -0.68f, 0.14f, 0.765f, -0.75f, 0.0f, 0.765f, 0.008f, Black, 4);
            // di bibir konter: map pendaftaran, wadah pulpen, hand rub, bel
            Bx(b, -0.6f, -0.52f, 1.13f, 0.24f, 0.32f, 0.01f, G(130, 92, 60)); Bx(b, -0.6f, -0.52f, 1.136f, 0.2f, 0.27f, 0.004f, white);
            Cy(b, 0.2f, -0.5f, 1.12f, 0.2f, -0.5f, 1.22f, 0.03f, G(40, 40, 44), 8); Cy(b, 0.19f, -0.5f, 1.2f, 0.17f, -0.48f, 1.3f, 0.005f, G(30, 60, 180), 3);
            Cy(b, 0.75f, -0.5f, 1.12f, 0.75f, -0.5f, 1.3f, 0.035f, G(170, 210, 230, 0.6f), 8); Cy(b, 0.75f, -0.5f, 1.3f, 0.75f, -0.5f, 1.34f, 0.015f, white, 6);
            Bl(b, 1.25f, -0.5f, 1.135f, 0.05f, 0.05f, 0.03f, Chrome, 8);
            // printer di ujung meja, papan jadwal jaga di belakang
            Bx(b, -1.15f, -0.12f, 0.86f, 0.38f, 0.32f, 0.2f, G(220, 220, 214)); Bx(b, -1.15f, -0.29f, 0.93f, 0.26f, 0.04f, 0.01f, white);
            OChair(b, -0.1f, 0.42f, 180f + (v == 1 ? 35f : 8f), G(46, 66, 92));
            if (v == 1)
            {
                for (int i = 0; i < 6; i++) Bx(b, -1.2f + i * 0.45f, -0.75f - 0.05f * (i % 2), 0.004f, 0.21f, 0.29f, 0.004f, white);
                Bl(b, 0.4f, -0.5f, 1.123f, 0.14f, 0.08f, 0.01f, Blood, 8); Bx(b, 0.3f, -0.535f, 0.9f, 0.1f, 0.006f, 0.3f, Blood);
            }
            CampModel.Worn(b, 311 + v, teal, top);
        }
        static void CounterM(MB b)
        {
            Bx(b, 0f, 0f, 0.5f, 4.1f, 0.7f, 1.0f, G(200, 196, 186)); Bx(b, 0f, 0f, 1.02f, 4.2f, 0.75f, 0.04f, G(90, 96, 104, 0.6f));
            Bx(b, 0f, 0.1f, 1.35f, 4.0f, 0.03f, 0.6f, G(180, 210, 220, 0.6f), LampMat); // kaca loket
            for (int i = 0; i < 8; i++) Bx(b, -1.6f + i * 0.45f, -0.05f, 1.08f, 0.16f, 0.1f, 0.08f, i % 3 == 0 ? G(220, 90, 70) : G(226, 226, 220));
        }
        static void VendingM(MB b, int v)
        {
            var body = v == 0 ? G(180, 30, 36) : G(36, 80, 150);
            Bx(b, 0f, 0f, 0.93f, 0.96f, 0.8f, 1.86f, body); Bx(b, -0.1f, 0.405f, 1.05f, 0.62f, 0.01f, 1.3f, G(200, 220, 255, 0.85f), LampMat);
            for (int r = 0; r < 5; r++) for (int c = 0; c < 5; c++) Bx(b, -0.36f + c * 0.13f, 0.39f, 0.55f + r * 0.24f, 0.08f, 0.04f, 0.14f, (r + c) % 3 == 0 ? G(220, 60, 40, 1f) : (r + c) % 3 == 1 ? G(60, 160, 220, 1f) : G(240, 200, 60, 1f), LampMat);
            Bx(b, 0.34f, 0.41f, 1.1f, 0.16f, 0.02f, 0.5f, Black); Bx(b, 0f, 0.41f, 0.22f, 0.8f, 0.02f, 0.2f, Black);
            CarModel.Text(b, v == 0 ? "COLA" : "AQUA", P(-0.1f, 0.42f, 1.78f), Vector3.left, Vector3.back, 0.03f, G(255, 255, 255, 1f), LampMat);
            CampModel.Worn(b, 51 + v, body);
        }
        static void WaterM(MB b)
        {   // dispenser galon: badan putih, panel depan abu, keran merah & biru, nampan tetes, galon biru terbalik, tabung gelas kertas
            Bx(b, 0f, 0f, 0.5f, 0.34f, 0.34f, 1.0f, G(232, 232, 228)); Bx(b, 0f, 0.172f, 0.66f, 0.28f, 0.006f, 0.48f, G(130, 136, 144));
            Bx(b, 0f, 0.15f, 1.005f, 0.36f, 0.36f, 0.03f, G(210, 210, 206));
            Cy(b, -0.07f, 0.18f, 0.78f, -0.07f, 0.22f, 0.78f, 0.02f, G(220, 40, 40), 6); Cy(b, 0.07f, 0.18f, 0.78f, 0.07f, 0.22f, 0.78f, 0.02f, G(40, 100, 220), 6);
            Bx(b, 0f, 0.2f, 0.55f, 0.26f, 0.1f, 0.025f, G(70, 72, 76)); Bx(b, 0f, 0.2f, 0.565f, 0.22f, 0.08f, 0.006f, G(40, 42, 46));
            Cy(b, 0f, 0f, 1.02f, 0f, 0f, 1.08f, 0.06f, G(80, 140, 200, 0.6f), 10);
            Cy(b, 0f, 0f, 1.08f, 0f, 0f, 1.5f, 0.15f, G(120, 180, 230, 0.6f), 14); Bl(b, 0f, 0f, 1.5f, 0.15f, 0.15f, 0.05f, G(120, 180, 230, 0.6f), 14);
            for (int i = 0; i < 2; i++) Cy(b, 0f, 0f, 1.2f + i * 0.18f, 0f, 0f, 1.22f + i * 0.18f, 0.153f, G(90, 150, 210, 0.6f), 14);
            Cy(b, 0.2f, 0.08f, 0.55f, 0.2f, 0.08f, 0.95f, 0.035f, G(200, 204, 208, 0.3f), 8); Cy(b, 0.2f, 0.08f, 0.55f, 0.2f, 0.08f, 0.6f, 0.033f, G(240, 240, 236), 8);
        }
        static void ShelfM(MB b, int v)
        {
            float w = 2.1f, d = 0.5f; foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * w * 0.5f, sy * d * 0.45f, 0f, sx * w * 0.5f, sy * d * 0.45f, 1.95f, 0.018f, Steel, 4);
            var r = new System.Random(v * 31 + 7);
            for (int lv5 = 0; lv5 < 5; lv5++)
            {
                float h = 0.12f + lv5 * 0.44f; Bx(b, 0f, 0f, h, w, d, 0.025f, Steel);
                if (lv5 == 4) break;
                for (float x = -w * 0.45f; x < w * 0.45f;)
                {
                    float bw = 0.12f + (float)r.NextDouble() * 0.22f, bh = 0.1f + (float)r.NextDouble() * 0.22f; if (r.NextDouble() < 0.18) { x += bw; continue; } // rak dijarah
                    var c = r.Next(4) == 0 ? G(90, 150, 200) : r.Next(3) == 0 ? G(230, 170, 60) : G(232, 230, 224);
                    Bx(b, x + bw * 0.5f, (float)r.NextDouble() * 0.06f, h + 0.015f + bh * 0.5f, bw - 0.01f, d * 0.8f, bh, c); x += bw;
                }
            }
            CampModel.Worn(b, 61 + v, Steel);
        }
        static void GlassCabM(MB b)
        {
            Bx(b, 0f, 0f, 1.0f, 2.1f, 0.45f, 2.0f, G(220, 222, 218)); Bx(b, 0f, 0.226f, 1.35f, 1.9f, 0.01f, 1.1f, G(140, 170, 180, 0.6f), LampMat);
            for (int i = 0; i < 3; i++) for (int k = 0; k < 9; k++) Bx(b, -0.8f + k * 0.2f, 0.18f, 0.95f + i * 0.36f, 0.08f, 0.06f, 0.14f, k % 2 == 0 ? G(232, 232, 226) : G(120, 170, 210));
            Bx(b, 0f, 0.226f, 0.4f, 1.9f, 0.01f, 0.6f, G(196, 198, 194));
        }
        static void OrTableM(MB b, bool body)
        {
            Bx(b, 0f, 0.3f, 0.06f, 0.6f, 0.9f, 0.1f, SteelD); Cy(b, 0f, 0.3f, 0.1f, 0f, 0.3f, 0.75f, 0.12f, Steel, 12);
            Bx(b, 0f, 0f, 0.82f, 0.56f, 2.1f, 0.1f, G(40, 44, 50)); Bx(b, 0f, 0f, 0.9f, 0.52f, 2.06f, 0.06f, G(30, 34, 40));
            foreach (int s in new[] { -1, 1 }) Bx(b, s * 0.5f, -0.35f, 0.86f, 0.5f, 0.16f, 0.04f, G(30, 34, 40));
            if (body) { Cloth(b, 0f, 0.05f, 0.56f, 1.95f, 0.94f, 0.25f, G(90, 150, 140), 33, BodyBump, 0.7f); Bl(b, 0.15f, 0.2f, 0.95f, 0.2f, 0.15f, 0.04f, Blood, 8); }
        }
        static void OrLightM(MB b)
        {
            Cy(b, 0f, 0f, 3.0f, 0f, 0f, 2.75f, 0.06f, Plastic, 8);
            foreach (var (x, y) in new[] { (0.7f, 0.5f), (-0.6f, -0.4f) })
            {
                Cy(b, 0f, 0f, 2.75f, x * 0.6f, y * 0.6f, 2.55f, 0.03f, Plastic, 6); Cy(b, x * 0.6f, y * 0.6f, 2.55f, x, y, 2.3f, 0.03f, Plastic, 6);
                Cy(b, x, y, 2.3f, x, y, 2.18f, 0.36f, Plastic, 18, 0.42f); CarModel.Cyl(b, P(x, y, 2.17f), P(x, y, 2.16f), 0.34f, 0.34f, G(255, 252, 236, 1f), 18, null, LampMat);
            }
        }
        static void AnesM(MB b)
        {
            Bx(b, 0f, 0f, 0.6f, 0.8f, 0.6f, 1.0f, G(214, 216, 210)); Bx(b, 0f, 0.1f, 1.12f, 0.8f, 0.4f, 0.04f, G(196, 198, 194));
            Bx(b, 0f, -0.15f, 1.42f, 0.5f, 0.12f, 0.36f, G(30, 30, 34)); Bx(b, 0f, -0.08f, 1.42f, 0.44f, 0.01f, 0.3f, G(20, 60, 50, 0.9f), LampMat);
            foreach (int s in new[] { -1, 1 }) Cy(b, s * 0.48f, -0.1f, 0.05f, s * 0.48f, -0.1f, 0.85f, 0.08f, s < 0 ? G(60, 140, 80) : G(226, 226, 226), 10);
            Cy(b, 0.2f, 0.25f, 1.15f, 0.2f, 0.25f, 1.4f, 0.06f, G(80, 110, 160, 0.7f), 10);
        }
        static void TrolleyM(MB b)
        {   // troli tindakan stainless: tiang persegi, nampan atas berbibir, unit 2 laci, rak bawah, pegangan dorong, set alat steril
            Color st = G(196, 200, 204, 0.15f);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Bx(b, sx * 0.4f, sy * 0.21f, 0.47f, 0.03f, 0.03f, 0.86f, st); Wheel(b, sx * 0.4f, sy * 0.21f, 0.04f); }
            Bx(b, 0f, 0f, 0.88f, 0.86f, 0.46f, 0.025f, st);
            foreach (int sy in new[] { -1, 1 }) Bx(b, 0f, sy * 0.225f, 0.905f, 0.86f, 0.012f, 0.03f, st);
            foreach (int sx in new[] { -1, 1 }) Bx(b, sx * 0.425f, 0f, 0.905f, 0.012f, 0.46f, 0.03f, st);
            Bx(b, 0f, 0f, 0.48f, 0.82f, 0.44f, 0.02f, st); Bx(b, 0f, 0f, 0.14f, 0.82f, 0.44f, 0.02f, st);
            Bx(b, -0.2f, 0f, 0.72f, 0.4f, 0.42f, 0.28f, G(206, 210, 214, 0.15f));
            for (int i = 0; i < 2; i++) { Bx(b, -0.2f, 0.212f, 0.65f + i * 0.14f, 0.38f, 0.004f, 0.008f, G(120, 124, 128)); Bx(b, -0.2f, 0.22f, 0.62f + i * 0.14f, 0.12f, 0.015f, 0.015f, Chrome); }
            Cy(b, 0.46f, -0.18f, 0.92f, 0.46f, 0.18f, 0.92f, 0.014f, Chrome, 6);
            Bx(b, 0f, 0f, 0.895f, 0.74f, 0.4f, 0.006f, G(70, 130, 116));                        // duk hijau
            for (int i = 0; i < 7; i++) Bx(b, -0.25f + i * 0.06f, -0.06f, 0.902f, 0.012f, 0.2f, 0.008f, Chrome);
            Bl(b, 0.2f, 0.06f, 0.905f, 0.1f, 0.06f, 0.02f, Chrome, 10);                           // nierbekken
            Bx(b, 0.22f, -0.12f, 0.905f, 0.12f, 0.1f, 0.02f, G(240, 240, 236)); Cy(b, 0.0f, 0.12f, 0.905f, 0.12f, 0.13f, 0.905f, 0.008f, G(220, 230, 240, 0.6f), 5);
            for (int i = 0; i < 3; i++) Bx(b, -0.25f + i * 0.2f, 0.05f, 0.18f, 0.16f, 0.24f, 0.06f, i == 1 ? G(80, 140, 200) : G(236, 236, 230));
            Bl(b, 0.25f, -0.1f, 0.9f, 0.08f, 0.06f, 0.015f, Blood, 6);
        }
        static void CtM(MB b)
        {
            // gantry CT: cincin besar putih, lubang gelap, panel kendali; sumbu lubang searah y (meja masuk dari depan)
            const int n = 28; float R0 = 0.42f, R1 = 1.12f, hc = 1.2f;
            for (int i = 0; i < n; i++)
            {
                float a0 = i * Mathf.PI * 2f / n, a1 = (i + 1) * Mathf.PI * 2f / n;
                Vector3 O(float a, float r, float y) => P(Mathf.Cos(a) * r, y, hc + Mathf.Sin(a) * r);
                var w = Plastic;
                b.Quad(O(a0, R1, 0.5f), O(a1, R1, 0.5f), O(a1, R0, 0.5f), O(a0, R0, 0.5f), w, false, Vector3.up);
                b.Quad(O(a0, R1, -0.5f), O(a1, R1, -0.5f), O(a1, R0, -0.5f), O(a0, R0, -0.5f), w, false, Vector3.down);
                b.Quad(O(a0, R1, -0.5f), O(a1, R1, -0.5f), O(a1, R1, 0.5f), O(a0, R1, 0.5f), G(206, 208, 204), false, new Vector3(Mathf.Cos(a0), 0f, -Mathf.Sin(a0)));
                b.Quad(O(a0, R0, -0.5f), O(a1, R0, -0.5f), O(a1, R0, 0.5f), O(a0, R0, 0.5f), G(70, 76, 84), false, new Vector3(-Mathf.Cos(a0), 0f, Mathf.Sin(a0)));
            }
            Bx(b, 0f, 0f, 0.1f, 2.0f, 1.0f, 0.2f, G(196, 198, 194)); Bx(b, 0f, 0.51f, 1.2f, 2.3f, 0.02f, 0.1f, G(70, 130, 200));
            Bx(b, 0.75f, 0.52f, 1.9f, 0.3f, 0.02f, 0.14f, G(20, 120, 220, 0.9f), LampMat);
            CarModel.Text(b, "CT 128", P(-0.6f, 0.53f, 1.92f), Vector3.left, Vector3.back, 0.025f, G(80, 90, 100));
        }
        static void CtTableM(MB b) { Bx(b, 0f, 0.2f, 0.35f, 0.5f, 1.6f, 0.7f, Plastic); Bx(b, 0f, 0f, 0.78f, 0.5f, 2.6f, 0.08f, G(226, 226, 222)); Bx(b, 0f, 0.2f, 0.84f, 0.42f, 1.8f, 0.04f, G(60, 90, 140)); }
        static void DrawersM(MB b, float w)
        {
            Bx(b, 0f, -0.05f, 1.05f, w, 1.0f, 2.1f, G(168, 172, 176, 0.25f)); int cols = Mathf.Max(2, Mathf.FloorToInt(w / 0.85f)); float cw = w / cols;
            for (int c = 0; c < cols; c++)
                for (int r = 0; r < 3; r++)
                {
                    float x = -w * 0.5f + cw * (c + 0.5f), h = 0.4f + r * 0.66f; bool open = c == cols / 2 && r == 0;
                    Bx(b, x, 0.46f, h, cw - 0.08f, 0.03f, 0.58f, G(188, 192, 196, 0.15f)); Bx(b, x + cw * 0.3f, 0.49f, h, 0.06f, 0.05f, 0.18f, Chrome);
                    Bx(b, x, 0.475f, h + 0.22f, 0.16f, 0.01f, 0.06f, G(240, 236, 220));
                    if (open) { Bx(b, x, 1.3f, h, cw - 0.12f, 1.7f, 0.04f, Chrome); Bl(b, x, 1.3f, h + 0.12f, 0.24f, 0.8f, 0.1f, G(18, 20, 22, 0.7f), 12); }
                }
            CampModel.Worn(b, 71, G(168, 172, 176, 0.25f));
        }
        static void AutopsyM(MB b, bool body)
        {
            Cy(b, 0f, 0.3f, 0f, 0f, 0.3f, 0.8f, 0.14f, Chrome, 10); Bx(b, 0f, 0f, 0.86f, 0.8f, 2.1f, 0.06f, Chrome);
            foreach (int s in new[] { -1, 1 }) { Bx(b, s * 0.39f, 0f, 0.92f, 0.03f, 2.1f, 0.08f, Chrome); Bx(b, 0f, s * 1.04f, 0.92f, 0.8f, 0.03f, 0.08f, Chrome); }
            Cy(b, 0f, 0.95f, 0.9f, 0f, 0.95f, 0.88f, 0.05f, Black, 8);
            if (body) { Cloth(b, 0f, -0.05f, 0.6f, 1.9f, 0.95f, 0.12f, G(216, 214, 204), 51, BodyBump, 0.8f); Bl(b, 0.1f, 0.4f, 0.9f, 0.28f, 0.4f, 0.01f, Blood, 10); }
        }
        static void LockerM(MB b, int v)
        {
            var c = v % 2 == 0 ? G(120, 138, 150, 0.6f) : G(110, 128, 140, 0.6f);
            Bx(b, 0f, 0f, 0.95f, 0.56f, 0.52f, 1.9f, c);
            for (int i = 0; i < 4; i++) Bx(b, 0f, 0.265f, 1.6f + i * 0.04f, 0.3f, 0.005f, 0.015f, G(40, 44, 48));
            Bx(b, 0.2f, 0.27f, 1.0f, 0.03f, 0.03f, 0.12f, Chrome); Bx(b, 0f, 0.265f, 1.4f, 0.14f, 0.005f, 0.04f, G(236, 232, 214));
            if (v == 3) { Bx(b, -0.05f, 0.45f, 0.95f, 0.5f, 0.03f, 1.8f, c); }
            CampModel.Worn(b, 81 + v, c);
        }
        static void LabBenchM(MB b, int v)
        {
            Bx(b, 0f, 0f, 0.44f, 2.5f, 0.72f, 0.86f, G(200, 204, 200)); Bx(b, 0f, 0f, 0.9f, 2.6f, 0.78f, 0.05f, G(34, 36, 40));
            Bx(b, -0.8f, 0.05f, 0.88f, 0.5f, 0.38f, 0.04f, G(120, 124, 128, 0.2f)); Cy(b, -0.8f, -0.25f, 0.92f, -0.8f, -0.25f, 1.2f, 0.015f, Chrome, 5); Cy(b, -0.8f, -0.25f, 1.2f, -0.8f, -0.05f, 1.15f, 0.015f, Chrome, 5);
            Bx(b, 0.2f, 0f, 1.08f, 0.2f, 0.3f, 0.3f, G(40, 40, 44)); Cy(b, 0.2f, 0.1f, 1.22f, 0.24f, 0.05f, 1.42f, 0.03f, G(40, 40, 44), 6); // mikroskop
            for (int i = 0; i < 7; i++) Cy(b, 0.6f + i * 0.08f, -0.1f + 0.06f * Mathf.Sin(i), 0.93f, 0.6f + i * 0.08f, -0.1f + 0.06f * Mathf.Sin(i), 1.05f + 0.06f * (i % 3), 0.03f, i % 3 == 0 ? G(200, 60, 50, 0.6f) : G(170, 210, 220, 0.6f), 6);
            if (v == 1) { Bl(b, -0.2f, 0.1f, 0.93f, 0.25f, 0.18f, 0.01f, Blood, 8); }
            Bx(b, 0f, -0.3f, 1.5f, 2.4f, 0.25f, 0.03f, Steel);
        }
        static void FridgeM(MB b) { Bx(b, 0f, 0f, 0.95f, 0.86f, 0.7f, 1.9f, G(226, 226, 222)); Bx(b, 0f, 0.355f, 1.1f, 0.7f, 0.01f, 1.4f, G(150, 190, 220, 0.6f), LampMat); Bx(b, 0.36f, 0.37f, 1.0f, 0.03f, 0.04f, 0.4f, Chrome); CarModel.Text(b, "DARAH", P(0f, 0.37f, 1.75f), Vector3.left, Vector3.back, 0.03f, RedC); }
        static void SofaM(MB b) { var c = G(96, 66, 48); Bx(b, 0f, 0f, 0.22f, 2.0f, 0.82f, 0.3f, c); Bx(b, 0f, -0.32f, 0.6f, 2.0f, 0.2f, 0.5f, c); foreach (int s in new[] { -1, 1 }) Bx(b, s * 0.92f, 0f, 0.45f, 0.18f, 0.82f, 0.35f, c); for (int i = 0; i < 3; i++) Bx(b, -0.6f + i * 0.6f, 0.05f, 0.42f, 0.56f, 0.6f, 0.12f, Color.Lerp(c, G(130, 96, 70), 0.3f)); }
        static void TableM(MB b) { Bx(b, 0f, 0f, 0.42f, 1.15f, 0.55f, 0.04f, Lam); foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * 0.52f, sy * 0.23f, 0.4f, sx * 0.52f, sy * 0.23f, 0f, 0.02f, SteelD, 4); Cy(b, 0.2f, 0f, 0.44f, 0.2f, 0f, 0.53f, 0.04f, G(240, 240, 236), 8); }
        static void PlantM(MB b)
        {
            Cy(b, 0f, 0f, 0f, 0f, 0f, 0.45f, 0.18f, G(170, 160, 150), 10, 0.24f); var r = new System.Random(3);
            for (int i = 0; i < 14; i++) { var d = Rot(Vector2.right, i * 51f) * (0.08f + 0.18f * (float)r.NextDouble()); float h = 0.55f + 0.6f * (float)r.NextDouble(); Cy(b, 0f, 0f, 0.42f, d.x, d.y, h, 0.01f, G(60, 90, 40), 3); Bl(b, d.x * 1.3f, d.y * 1.3f, h, 0.16f, 0.07f, 0.03f, Color.Lerp(G(50, 104, 50), G(90, 120, 50), (float)r.NextDouble()), 6); }
        }
        static void BinM(MB b, bool bio)
        {
            if (bio)
            {   // wadah limbah infeksius kuning: badan meruncing, tutup engsel, pedal, simbol biohazard & tulisan
                Cy(b, 0f, 0f, 0f, 0f, 0f, 0.76f, 0.25f, Yellow, 16, 0.28f); Cy(b, 0f, 0f, 0.76f, 0f, 0f, 0.82f, 0.29f, G(214, 170, 30), 16);
                Bl(b, 0f, 0f, 0.82f, 0.27f, 0.27f, 0.04f, G(226, 184, 36), 14); Bx(b, 0f, -0.27f, 0.84f, 0.1f, 0.04f, 0.04f, G(150, 120, 20));
                Bx(b, 0f, 0.27f, 0.03f, 0.16f, 0.12f, 0.03f, G(60, 60, 62));
                Cy(b, 0f, 0.27f, 0.48f, 0f, 0.275f, 0.48f, 0.08f, Black, 14); Cy(b, 0f, 0.268f, 0.48f, 0f, 0.278f, 0.48f, 0.06f, Yellow, 14);
                for (int i = 0; i < 3; i++) { var d = Rot(Vector2.up, i * 120f) * 0.045f; Cy(b, d.x, 0.272f, 0.48f + d.y, d.x, 0.28f, 0.48f + d.y, 0.03f, Black, 10); }
                CarModel.Text(b, "LIMBAH INFEKSIUS", P(0f, 0.285f, 0.25f), Vector3.left, Vector3.back, 0.0095f, Black);
                return;
            }
            // tempat sampah injak stainless: badan silinder, sabuk karet bawah, tutup kubah, pedal hitam, label hijau (non-medis)
            Cy(b, 0f, 0f, 0.02f, 0f, 0f, 0.6f, 0.19f, G(176, 180, 184, 0.15f), 16); Cy(b, 0f, 0f, 0f, 0f, 0f, 0.05f, 0.2f, G(40, 40, 42), 16);
            Cy(b, 0f, 0f, 0.6f, 0f, 0f, 0.63f, 0.2f, G(150, 154, 158, 0.2f), 16); Bl(b, 0f, 0f, 0.63f, 0.19f, 0.19f, 0.05f, G(186, 190, 194, 0.15f), 14);
            Bx(b, 0f, 0.21f, 0.04f, 0.12f, 0.1f, 0.025f, Black); Bx(b, 0f, -0.2f, 0.62f, 0.06f, 0.03f, 0.03f, G(60, 62, 66));
            Bx(b, 0f, 0.192f, 0.4f, 0.14f, 0.006f, 0.08f, G(40, 140, 70)); CarModel.Text(b, "NON MEDIS", P(0f, 0.197f, 0.4f), Vector3.left, Vector3.back, 0.0045f, G(240, 240, 236));
        }
        static void SanitM(MB b)
        {   // tiang hand rub: alas berat, tiang krom, dispenser putih dengan tuas, nampan tetes, papan cara cuci tangan
            Cy(b, 0f, 0f, 0f, 0f, 0f, 0.03f, 0.17f, SteelD, 12); Cy(b, 0f, 0f, 0.03f, 0f, 0f, 1.15f, 0.022f, Chrome, 6);
            Bx(b, 0f, 0.03f, 1.25f, 0.14f, 0.1f, 0.24f, G(236, 236, 232)); Bx(b, 0f, 0.081f, 1.29f, 0.08f, 0.004f, 0.08f, G(90, 160, 220, 0.6f), LampMat);
            Bx(b, 0f, 0.07f, 1.17f, 0.1f, 0.04f, 0.05f, G(130, 134, 140)); Bx(b, 0f, 0.04f, 0.98f, 0.12f, 0.1f, 0.015f, G(200, 200, 196));
            Bx(b, 0f, 0.01f, 1.5f, 0.22f, 0.01f, 0.18f, G(46, 120, 200)); CarModel.Text(b, "CUCI TANGAN", P(0f, 0.017f, 1.52f), Vector3.left, Vector3.back, 0.0045f, G(240, 240, 236));
            Bx(b, 0f, 0.017f, 1.46f, 0.16f, 0.004f, 0.05f, G(240, 240, 236));
        }
        static void WetM(MB b)
        {
            foreach (int s in new[] { -1, 1 }) { var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, s * 0.12f, 0.33f), Quaternion.Euler(s * 18f, 0f, 0f), Vector3.one); Bx(b, 0f, 0f, 0f, 0.36f, 0.02f, 0.66f, Yellow); CarModel.Text(b, "AWAS", P(0f, s * 0.012f, 0.1f), Vector3.right * (s < 0 ? 1f : -1f), Vector3.back, 0.022f, Black); b.m = m; }
        }
        static void LinenM(MB b)
        {   // troli linen ganda: rangka krom, dua kantong kain (biru: linen bersih, merah: infeksius) yang melendut, tutup, linen menyembul
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Cy(b, sx * 0.4f, sy * 0.24f, 0.92f, sx * 0.4f, sy * 0.24f, 0.08f, 0.014f, Chrome, 5); Wheel(b, sx * 0.4f, sy * 0.24f, 0.045f); }
            foreach (float h in new[] { 0.92f, 0.12f }) foreach (int sy in new[] { -1, 1 }) Cy(b, -0.4f, sy * 0.24f, h, 0.4f, sy * 0.24f, h, 0.013f, Chrome, 5);
            foreach (int sx in new[] { -1, 0, 1 }) Cy(b, sx * 0.4f, -0.24f, 0.92f, sx * 0.4f, 0.24f, 0.92f, 0.013f, Chrome, 5);
            Cy(b, 0.46f, -0.2f, 0.96f, 0.46f, 0.2f, 0.96f, 0.018f, Rubber, 6); foreach (int sy in new[] { -1, 1 }) Cy(b, 0.4f, sy * 0.2f, 0.9f, 0.46f, sy * 0.2f, 0.96f, 0.012f, Chrome, 4);
            Bl(b, -0.2f, 0f, 0.58f, 0.19f, 0.22f, 0.34f, G(60, 104, 160), 12); Bx(b, -0.2f, 0f, 0.88f, 0.38f, 0.46f, 0.06f, G(60, 104, 160));
            Bl(b, 0.2f, 0f, 0.56f, 0.19f, 0.22f, 0.36f, G(170, 40, 40), 12); Bx(b, 0.2f, 0f, 0.88f, 0.38f, 0.46f, 0.06f, G(170, 40, 40));
            Bx(b, 0.2f, 0.02f, 0.945f, 0.4f, 0.48f, 0.02f, G(140, 30, 30)); CarModel.Text(b, "INFEKSIUS", P(0.2f, 0.235f, 0.7f), Vector3.left, Vector3.back, 0.006f, G(240, 240, 236));
            Cloth(b, -0.2f, 0f, 0.9f, 0.34f, 0.42f, 0.06f, Sheet, 4, null, 0.2f); Cloth(b, -0.3f, 0.22f, 0.7f, 0.2f, 0.06f, 0.3f, Sheet, 5, null, 0.15f);
        }
        static void CrashM(MB b)
        {   // troli emergency: badan merah 5 laci berlabel, pegangan laci, rel atas, defibrilator, tabung O2 di sisi, papan RJP, kotak benda tajam, tiang infus
            Bx(b, 0f, 0f, 0.52f, 0.7f, 0.55f, 0.92f, RedC);
            string[] lab = { "AIRWAY", "OBAT", "INFUS", "SIRKULASI", "LAIN" };
            for (int i = 0; i < 5; i++)
            {
                float h = 0.18f + i * 0.17f;
                Bx(b, 0f, 0.277f, h, 0.64f, 0.008f, 0.012f, G(90, 14, 14));
                Bx(b, 0f, 0.29f, h + 0.07f, 0.42f, 0.022f, 0.022f, G(200, 204, 208, 0.15f));
                Bx(b, -0.22f, 0.282f, h + 0.1f, 0.14f, 0.004f, 0.035f, G(240, 240, 232)); CarModel.Text(b, lab[4 - i], P(-0.22f, 0.286f, h + 0.1f), Vector3.left, Vector3.back, 0.0035f, G(30, 30, 30));
            }
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.3f, sy * 0.22f, 0.055f);
            Bx(b, 0f, 0f, 0.07f, 0.74f, 0.58f, 0.05f, G(50, 52, 56));
            Bx(b, 0f, 0f, 1.0f, 0.74f, 0.58f, 0.04f, G(60, 62, 66));
            foreach (int sy in new[] { -1, 1 }) Cy(b, -0.37f, sy * 0.28f, 1.06f, 0.37f, sy * 0.28f, 1.06f, 0.012f, Chrome, 5);
            Cy(b, 0.39f, -0.2f, 0.85f, 0.39f, 0.2f, 0.85f, 0.016f, Chrome, 6); foreach (int sy in new[] { -1, 1 }) Cy(b, 0.35f, sy * 0.2f, 0.85f, 0.39f, sy * 0.2f, 0.85f, 0.012f, Chrome, 4);
            // defibrilator: badan abu-abu, layar EKG hijau menyala, tombol oranye, pedal kejut di kantong samping
            Bx(b, -0.1f, -0.05f, 1.13f, 0.38f, 0.3f, 0.22f, G(150, 154, 160)); Bx(b, -0.1f, 0.1f, 1.17f, 0.22f, 0.012f, 0.12f, G(12, 30, 20, 0.8f), LampMat);
            for (int i = 0; i < 6; i++) Bx(b, -0.19f + i * 0.035f, 0.108f, 1.17f + 0.025f * Mathf.Sin(i * 2.2f), 0.03f, 0.004f, 0.008f, G(60, 255, 120, 1f), LampMat);
            Cy(b, 0.06f, 0.1f, 1.18f, 0.06f, 0.11f, 1.18f, 0.025f, G(230, 120, 30), 8);
            foreach (int s in new[] { -1, 1 }) { Bx(b, -0.1f + s * 0.24f, -0.05f, 1.1f, 0.08f, 0.16f, 0.14f, G(230, 190, 40)); Bx(b, -0.1f + s * 0.24f, -0.05f, 1.18f, 0.06f, 0.1f, 0.04f, G(40, 40, 42)); }
            Cy(b, -0.34f, -0.05f, 1.15f, -0.3f, 0.2f, 1.02f, 0.008f, G(40, 40, 42), 4);
            // kotak benda tajam kuning, sarung tangan, tabung O2 di sisi kanan, papan RJP di punggung, tiang infus di sudut
            Bx(b, 0.24f, 0.12f, 1.1f, 0.16f, 0.14f, 0.16f, Yellow); Bx(b, 0.24f, 0.12f, 1.185f, 0.17f, 0.15f, 0.015f, RedC);
            Bx(b, 0.24f, -0.15f, 1.06f, 0.18f, 0.12f, 0.08f, G(226, 226, 220)); Bx(b, 0.24f, -0.15f, 1.1f, 0.1f, 0.03f, 0.01f, G(80, 140, 220));
            Cy(b, 0.43f, 0.12f, 0.2f, 0.43f, 0.12f, 0.9f, 0.06f, G(236, 236, 232), 10); Cy(b, 0.43f, 0.12f, 0.9f, 0.43f, 0.12f, 0.98f, 0.06f, G(50, 140, 80), 10, 0.025f);
            Bx(b, 0.39f, 0.12f, 0.4f, 0.03f, 0.14f, 0.03f, Chrome); Bx(b, 0.39f, 0.12f, 0.75f, 0.03f, 0.14f, 0.03f, Chrome);
            Bx(b, 0f, -0.3f, 0.6f, 0.6f, 0.03f, 0.8f, G(226, 150, 40)); CarModel.Text(b, "RJP", P(0f, -0.318f, 0.75f), Vector3.right, Vector3.back, 0.012f, G(30, 30, 30));
            Cy(b, -0.33f, 0.24f, 1.0f, -0.33f, 0.24f, 1.95f, 0.012f, Chrome, 5); Cy(b, -0.43f, 0.24f, 1.95f, -0.23f, 0.24f, 1.95f, 0.01f, Chrome, 4);
            CampModel.Worn(b, 91, RedC);
        }
        static void OxygenM(MB b) { for (int i = 0; i < 5; i++) Cy(b, -0.32f + i * 0.16f, 0.05f * (i % 2), 0f, -0.32f + i * 0.16f, 0.05f * (i % 2), 1.35f, 0.075f, i % 2 == 0 ? G(240, 240, 236) : G(60, 140, 80), 10); Bx(b, 0f, -0.18f, 0.8f, 0.9f, 0.04f, 0.06f, SteelD); }
        static void BarricadeM(MB b, int v)
        {
            var m = b.m;
            b.m = m * Matrix4x4.TRS(P(-0.3f, 0f, 0.6f), Quaternion.Euler(0f, 78f + v * 6f, 90f), Vector3.one); BedM(b, 1); b.m = m;
            b.m = m * Matrix4x4.TRS(P(0.9f, 0.3f, 0f), Quaternion.Euler(0f, 0f, 30f + v * 20f), Vector3.one); ChairM(b, true); b.m = m;
            b.m = m * Matrix4x4.TRS(P(1.0f, -0.3f, 0f), Quaternion.Euler(0f, 0f, -40f), Vector3.one); CabM(b); b.m = m;
            b.m = m * Matrix4x4.TRS(P(-1.1f, 0.35f, 0f), Quaternion.Euler(70f, 0f, 20f), Vector3.one); ChairM(b, false); b.m = m;
        }
        static void StairsM(MB b, Vector2 size)
        {
            // lubang tangga turun: dinding beton gelap, anak tangga menurun ke arah utara, pegangan besi, lampu hijau keluar
            float w = size.x, d = size.y, deep = 2.6f; var con = G(120, 118, 112); var dark = G(40, 40, 42);
            foreach (int s in new[] { -1, 1 }) { b.Quad(P(s * w * 0.5f, -d * 0.5f, 0f), P(s * w * 0.5f, d * 0.5f, 0f), P(s * w * 0.5f, d * 0.5f, -deep), P(s * w * 0.5f, -d * 0.5f, -deep), dark, false, new Vector3(-s, 0f, 0f)); }
            b.Quad(P(-w * 0.5f, d * 0.5f, 0f), P(w * 0.5f, d * 0.5f, 0f), P(w * 0.5f, d * 0.5f, -deep), P(-w * 0.5f, d * 0.5f, -deep), G(30, 30, 32), false, Vector3.down);
            int n = 14;
            for (int i = 0; i < n; i++)
            {
                float y0 = -d * 0.5f + i * d / n, h = -i * deep / n;
                Bx(b, 0f, y0 + d / n * 0.5f, h - 0.02f, w - 0.02f, d / n, 0.04f, Color.Lerp(con, dark, i / (float)n));
                Bx(b, 0f, y0 + 0.01f, h - deep / n * 0.5f, w - 0.02f, 0.02f, deep / n, Color.Lerp(con, dark, i / (float)n) * 0.8f);
                Bx(b, 0f, y0 + 0.03f, h + 0.005f, w - 0.04f, 0.05f, 0.012f, G(226, 184, 40));
            }
            foreach (int s in new[] { -1, 1 }) { Cy(b, s * (w * 0.5f - 0.1f), -d * 0.5f, 0.9f, s * (w * 0.5f - 0.1f), d * 0.5f, 0.9f - deep, 0.03f, G(200, 170, 30), 6); }
            Bx(b, 0f, -d * 0.5f - 0.05f, 2.2f, 1.2f, 0.05f, 0.35f, G(16, 118, 64, 1f), LampMat); CarModel.Text(b, "KELUAR", P(0f, -d * 0.5f - 0.08f, 2.2f), Vector3.right, Vector3.back, 0.04f, G(240, 255, 240, 1f), LampMat);
        }
        static void HeadwallM(MB b)
        {
            Bx(b, 0f, 0.06f, 1.25f, 1.9f, 0.12f, 0.28f, G(210, 212, 206)); Bx(b, 0f, 0.125f, 1.4f, 1.6f, 0.005f, 0.03f, G(255, 246, 220, 0.6f), LampMat);
            Color[] gas = { G(40, 150, 70), G(230, 230, 230), G(240, 200, 40), G(40, 40, 44) };
            for (int i = 0; i < 4; i++) Cy(b, -0.6f + i * 0.18f, 0.12f, 1.2f, -0.6f + i * 0.18f, 0.16f, 1.2f, 0.035f, gas[i], 8);
            Bx(b, 0.55f, 0.13f, 1.2f, 0.3f, 0.02f, 0.14f, G(236, 236, 230)); Bx(b, 0.55f, 0.145f, 1.2f, 0.06f, 0.01f, 0.06f, RedC);
        }
        static void ClockM(MB b) { Cy(b, 0f, 0f, 1.95f, 0f, 0.05f, 1.95f, 0.16f, G(236, 236, 230), 16); Cy(b, 0f, 0.05f, 1.95f, 0f, 0.06f, 2.03f, 0.006f, Black, 3); Cy(b, 0f, 0.05f, 1.95f, 0.09f, 0.06f, 1.95f, 0.006f, Black, 3); }
        static void TvM(MB b) { Bx(b, 0f, 0.05f, 2.0f, 1.2f, 0.06f, 0.7f, Black); Bx(b, 0f, 0.085f, 2.0f, 1.12f, 0.005f, 0.62f, G(30, 40, 60, 0.9f), LampMat); CarModel.Text(b, "DARURAT", P(0f, 0.09f, 2.0f), Vector3.left, Vector3.back, 0.03f, G(255, 60, 50, 1f), LampMat); }
        static void BoardM(MB b) { Bx(b, 0f, 0.03f, 1.45f, 1.8f, 0.04f, 0.9f, G(240, 240, 236)); Bx(b, 0f, 0.05f, 1.45f, 1.84f, 0.02f, 0.94f, Chrome); CarModel.Text(b, "JADWAL JAGA", P(0f, 0.06f, 1.75f), Vector3.left, Vector3.back, 0.025f, G(30, 60, 150)); CarModel.Text(b, "KODE MERAH", P(0.2f, 0.06f, 1.3f), Vector3.left, Vector3.back, 0.034f, RedC); }
        static void XrayM(MB b) { Bx(b, 0f, 0.04f, 1.5f, 1.0f, 0.08f, 0.6f, Plastic); Bx(b, 0f, 0.082f, 1.5f, 0.9f, 0.005f, 0.5f, G(200, 220, 240, 0.9f), LampMat); Bl(b, 0f, 0.09f, 1.52f, 0.22f, 0.005f, 0.2f, G(60, 70, 80), 10); }
        static void ExtinguisherM(MB b) { Bx(b, 0f, 0.1f, 1.1f, 0.42f, 0.2f, 0.7f, RedC); Bx(b, 0f, 0.205f, 1.15f, 0.34f, 0.01f, 0.5f, G(200, 220, 230, 0.6f), LampMat); Cy(b, 0f, 0.1f, 0.85f, 0f, 0.1f, 1.3f, 0.08f, G(200, 20, 20), 8); }
        static void PosterM(MB b, int v)
        {
            Bx(b, 0f, 0.01f, 1.45f, 0.6f, 0.01f, 0.8f, v == 0 ? G(230, 240, 236) : G(240, 230, 200));
            CarModel.Text(b, v == 0 ? "CUCI" : "DILARANG", P(0f, 0.02f, 1.7f), Vector3.left, Vector3.back, 0.03f, v == 0 ? G(30, 120, 160) : RedC);
            CarModel.Text(b, v == 0 ? "TANGAN" : "MEROKOK", P(0f, 0.02f, 1.52f), Vector3.left, Vector3.back, 0.03f, v == 0 ? G(30, 120, 160) : RedC);
            Bl(b, 0f, 0.02f, 1.25f, 0.14f, 0.005f, 0.12f, v == 0 ? G(60, 170, 210) : RedC, 10);
        }
        // ---- perabot tambahan (ramai seperti rumah sakit sungguhan)
        static void OverbedM(MB b, int v)
        {   // meja makan pasien beroda: kaki-U, tiang, papan menggantung di atas ranjang; nampan, gelas, kotak makan
            Bx(b, -0.38f, 0f, 0.03f, 0.08f, 0.5f, 0.04f, SteelD); Bx(b, 0.0f, -0.22f, 0.03f, 0.8f, 0.06f, 0.04f, SteelD);
            Wheel(b, -0.38f, 0.22f, 0.035f); Wheel(b, -0.38f, -0.22f, 0.035f); Wheel(b, 0.38f, -0.22f, 0.035f);
            Cy(b, -0.38f, 0f, 0.05f, -0.38f, 0f, 0.88f, 0.03f, Steel, 6); Bx(b, 0f, 0f, 0.9f, 0.9f, 0.42f, 0.035f, v == 0 ? Lam : G(150, 170, 186));
            Bx(b, 0.12f, 0.02f, 0.925f, 0.46f, 0.32f, 0.015f, G(200, 200, 196)); Cy(b, 0.3f, 0.08f, 0.93f, 0.3f, 0.08f, 1.03f, 0.035f, G(236, 236, 232), 8);
            if (v == 0) Bx(b, 0.0f, -0.02f, 0.96f, 0.2f, 0.15f, 0.06f, G(230, 230, 224)); else Bl(b, 0.05f, 0f, 0.935f, 0.14f, 0.1f, 0.01f, Blood, 8);
        }
        static void SinkM(MB b)
        {   // wastafel dinding: bak keramik, keran, cermin, sabun, kotak tisu
            Bx(b, 0f, -0.02f, 0.86f, 0.62f, 0.44f, 0.16f, Plastic); Bx(b, 0f, 0.0f, 0.935f, 0.5f, 0.32f, 0.01f, G(150, 162, 172, 0.15f));
            Cy(b, 0f, -0.2f, 0.95f, 0f, -0.2f, 1.08f, 0.02f, Chrome, 6); Cy(b, 0f, -0.2f, 1.08f, 0f, -0.06f, 1.06f, 0.015f, Chrome, 6);
            Cy(b, 0f, -0.15f, 0.78f, 0f, -0.15f, 0.5f, 0.03f, Chrome, 6);
            Bx(b, 0f, -0.235f, 1.55f, 0.56f, 0.02f, 0.66f, G(150, 168, 182, 0.04f)); Bx(b, 0f, -0.24f, 1.55f, 0.6f, 0.015f, 0.7f, Chrome);
            Bx(b, 0.42f, -0.18f, 1.2f, 0.26f, 0.1f, 0.34f, Plastic); Bx(b, -0.42f, -0.2f, 1.25f, 0.1f, 0.08f, 0.2f, G(90, 160, 210));
        }
        static void MedCabM(MB b, int v)
        {   // lemari obat dinding: rak terbuka berisi botol & kotak warna-warni, pintu kaca setengah terbuka, palang merah
            float w = 0.9f; var body = G(230, 230, 226);
            Bx(b, 0f, 0.08f, 1.55f, w, 0.16f, 0.78f, body);
            for (int i = 0; i < 3; i++)
            {
                float h = 1.24f + i * 0.24f; Bx(b, 0f, 0.1f, h, w - 0.06f, 0.12f, 0.015f, G(210, 210, 206));
                for (int k = 0; k < 7; k++)
                {
                    if ((k + i + v) % 5 == 4) continue; // ada yang sudah diambil
                    float x = -0.36f + k * 0.12f; var c = (k + i) % 4 == 0 ? G(200, 120, 40) : (k + i) % 4 == 1 ? G(240, 240, 236) : (k + i) % 4 == 2 ? G(90, 150, 210) : G(200, 60, 60);
                    if (k % 2 == 0) Cy(b, x, 0.12f, h + 0.01f, x, 0.12f, h + 0.13f + 0.03f * ((k + v) % 2), 0.035f, c, 6); else Bx(b, x, 0.12f, h + 0.08f, 0.09f, 0.08f, 0.14f, c);
                }
            }
            var gl = G(170, 196, 206, 0.05f); Bx(b, -w * 0.25f, 0.165f, 1.55f, w * 0.48f, 0.01f, 0.74f, gl);
            var m = b.m; b.m = m * Matrix4x4.TRS(P(w * 0.5f, 0.17f, 0f), Quaternion.Euler(0f, 0f, v == 0 ? 55f : 20f), Vector3.one); Bx(b, -w * 0.24f, 0f, 1.55f, w * 0.48f, 0.01f, 0.74f, gl); b.m = m;
            Bx(b, 0f, 0.17f, 2.02f, 0.18f, 0.01f, 0.06f, RedC); Bx(b, 0f, 0.17f, 2.02f, 0.06f, 0.01f, 0.18f, RedC);
        }
        static void PillTrolleyM(MB b, int v)
        {   // troli obat: laci bernomor, kotak obat & botol di atas, pegangan, roda
            var body = v == 0 ? G(70, 120, 170) : G(200, 200, 196);
            Bx(b, 0f, 0f, 0.5f, 0.7f, 0.5f, 0.8f, body);
            for (int i = 0; i < 5; i++) { Bx(b, 0f, 0.252f, 0.2f + i * 0.15f, 0.64f, 0.01f, 0.012f, Color.Lerp(body, Black, 0.5f)); Bx(b, 0f, 0.26f, 0.26f + i * 0.15f, 0.16f, 0.02f, 0.02f, Chrome); Bx(b, -0.25f, 0.256f, 0.26f + i * 0.15f, 0.08f, 0.005f, 0.04f, G(236, 232, 214)); }
            Bx(b, 0f, 0f, 0.92f, 0.74f, 0.54f, 0.04f, G(220, 220, 214));
            for (int i = 0; i < 6; i++) { float x = -0.28f + i * 0.11f; if (i % 2 == 0) Bx(b, x, -0.1f + 0.05f * (i % 3), 0.99f, 0.09f, 0.12f, 0.1f, i % 4 == 0 ? G(230, 230, 226) : G(226, 180, 60)); else Cy(b, x, 0.08f, 0.94f, x, 0.08f, 1.06f, 0.03f, G(200, 110, 40, 0.6f), 6); }
            Cy(b, 0.37f, -0.2f, 0.9f, 0.37f, 0.2f, 0.9f, 0.015f, Chrome, 5);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.28f, sy * 0.2f, 0.045f);
            CampModel.Worn(b, 141 + v, body);
        }
        static void IslandM(MB b, int v)
        {   // rak obat dua sisi (apotek)
            var m = b.m;
            b.m = m * Matrix4x4.TRS(P(0f, -0.26f, 0f), Quaternion.identity, Vector3.one); ShelfM(b, v * 2 + 1);
            b.m = m * Matrix4x4.TRS(P(0f, 0.26f, 0f), Quaternion.Euler(0f, 0f, 180f), Vector3.one); ShelfM(b, v * 2 + 2);
            b.m = m;
            Bx(b, 1.08f, 0f, 1.0f, 0.04f, 1.0f, 1.96f, G(60, 110, 150)); Bx(b, -1.08f, 0f, 1.0f, 0.04f, 1.0f, 1.96f, G(60, 110, 150));
        }
        static void BoxesM(MB b, int v)
        {   // tumpukan kardus kiriman obat & alat medis: lakban, label, tanda panah
            var r = new System.Random(v * 13 + 5); var card = G(176, 136, 90); float h = 0f;
            int n = 2 + r.Next(3);
            for (int i = 0; i < n; i++)
            {
                float sx = 0.55f + (float)r.NextDouble() * 0.3f, sy = 0.45f + (float)r.NextDouble() * 0.3f, sz = 0.3f + (float)r.NextDouble() * 0.22f;
                float ox = ((float)r.NextDouble() - 0.5f) * 0.12f, oy = ((float)r.NextDouble() - 0.5f) * 0.12f;
                var c = card * (0.88f + 0.18f * (float)r.NextDouble()); c.a = 1f;
                if (i == n - 1 && r.Next(2) == 0) { ox += 0.32f; h = 0f; } // satu kardus di samping tumpukan
                Bx(b, ox, oy, h + sz * 0.5f, sx, sy, sz, c);
                Bx(b, ox, oy, h + sz + 0.001f, 0.08f, sy + 0.005f, 0.004f, G(200, 186, 150, 0.4f));
                Bx(b, ox + sx * 0.2f, oy + sy * 0.5f + 0.003f, h + sz * 0.55f, sx * 0.3f, 0.004f, sz * 0.3f, G(240, 238, 230));
                if (i % 2 == 0) Bx(b, ox - sx * 0.25f, oy + sy * 0.5f + 0.003f, h + sz * 0.6f, 0.08f, 0.004f, 0.08f, RedC);
                h += sz;
            }
        }
        static void ScreenM(MB b, int v)
        {   // sekat lipat 3 panel: rangka baja, kain hijau rumah sakit
            var cloth = v == 0 ? G(150, 186, 178) : G(196, 204, 210);
            float[] xs = { -0.52f, 0f, 0.52f }; float[] ys = { -0.12f, 0.1f, -0.12f };
            for (int i = 0; i < 3; i++)
            {
                var m = b.m; b.m = m * Matrix4x4.TRS(P(xs[i], ys[i], 0f), Quaternion.Euler(0f, 0f, i == 1 ? 0f : (i == 0 ? 25f : -25f)), Vector3.one);
                foreach (int s in new[] { -1, 1 }) { Cy(b, s * 0.26f, 0f, 0.02f, s * 0.26f, 0f, 1.75f, 0.015f, Steel, 5); Wheel(b, s * 0.26f, 0f, 0.03f); }
                Bx(b, 0f, 0f, 1.72f, 0.54f, 0.025f, 0.025f, Steel); Bx(b, 0f, 0f, 0.3f, 0.54f, 0.025f, 0.025f, Steel);
                Bx(b, 0f, 0f, 1.0f, 0.5f, 0.012f, 1.38f, cloth, 4f);
                if (v == 0 && i == 2) Bl(b, 0.05f, -0.01f, 1.1f, 0.12f, 0.005f, 0.22f, Blood, 8);
                b.m = m;
            }
        }
        static void Oxy1M(MB b)
        {   // tabung oksigen di troli roda dua, regulator & selang
            Bx(b, 0f, 0.05f, 0.03f, 0.3f, 0.2f, 0.04f, SteelD); Wheel(b, -0.12f, 0.08f, 0.05f); Wheel(b, 0.12f, 0.08f, 0.05f);
            Cy(b, 0f, 0f, 0.06f, 0f, 0f, 1.08f, 0.11f, G(236, 236, 232), 12); Cy(b, 0f, 0f, 1.08f, 0f, 0f, 1.2f, 0.11f, G(50, 140, 80), 12, 0.05f);
            Cy(b, 0f, 0f, 1.2f, 0f, 0f, 1.3f, 0.03f, Chrome, 6); Bl(b, 0.05f, 0f, 1.3f, 0.05f, 0.05f, 0.05f, Chrome, 8);
            Cy(b, -0.14f, -0.12f, 0.3f, -0.14f, -0.12f, 1.1f, 0.012f, SteelD, 4); Cy(b, 0.08f, 0f, 1.3f, 0.3f, 0.25f, 0.3f, 0.008f, G(200, 230, 240, 0.6f), 4);
        }
        static void BodyBagM(MB b, int v)
        {   // kantong jenazah di lantai: hitam/putih, resleting, label
            var c = v == 0 ? G(22, 24, 26, 0.6f) : G(214, 214, 208);
            Bl(b, 0f, 0.05f, 0.11f, 0.3f, 0.92f, 0.11f, c, 14); Bl(b, 0f, -0.78f, 0.12f, 0.17f, 0.16f, 0.1f, c, 10);
            Bx(b, 0f, 0f, 0.225f, 0.015f, 1.5f, 0.006f, G(150, 150, 150, 0.2f)); Bx(b, 0.12f, 0.4f, 0.2f, 0.12f, 0.08f, 0.01f, G(236, 232, 214));
        }
        static void ReceptionM(MB b)
        {   // meja informasi/pendaftaran: muka depan tinggi berpanel kayu (+y, menghadap pengunjung), meja kerja di belakang, 2 komputer
            var wood = G(170, 140, 100); var top = G(230, 226, 216);
            Bx(b, 0f, 0.56f, 0.56f, 4.4f, 0.12f, 1.12f, wood); Bx(b, 0f, 0.6f, 1.14f, 4.5f, 0.34f, 0.04f, top);
            Bx(b, 0f, 0.625f, 0.32f, 4.38f, 0.01f, 0.1f, G(60, 110, 150)); Bx(b, 0f, 0.625f, 0.82f, 4.38f, 0.01f, 0.03f, G(60, 110, 150));
            for (int i = -3; i <= 3; i++) Bx(b, i * 0.62f, 0.625f, 0.58f, 0.01f, 0.012f, 0.8f, Color.Lerp(wood, Black, 0.35f));
            foreach (int s in new[] { -1, 1 }) Bx(b, s * 2.16f, 0f, 0.56f, 0.12f, 1.22f, 1.12f, wood);
            Bx(b, 0f, 0.02f, 0.76f, 4.2f, 0.82f, 0.04f, G(210, 206, 196)); foreach (int s in new[] { -1, 1 }) Bx(b, s * 1.6f, 0.02f, 0.37f, 0.5f, 0.72f, 0.74f, Lam);
            foreach (float x in new[] { -1.1f, 0.9f })
            {
                Bx(b, x, 0.22f, 0.96f, 0.5f, 0.04f, 0.32f, Black); Bx(b, x, 0.198f, 0.97f, 0.46f, 0.005f, 0.27f, G(40, 90, 130, 0.9f), LampMat); Bx(b, x, 0.27f, 0.8f, 0.1f, 0.1f, 0.06f, Black);
                Bx(b, x, -0.05f, 0.785f, 0.42f, 0.14f, 0.015f, G(40, 40, 42));
                Bx(b, x, -0.62f, 0.46f, 0.46f, 0.44f, 0.06f, Black); Cy(b, x, -0.62f, 0.44f, x, -0.62f, 0.08f, 0.025f, Chrome, 5); Bx(b, x, -0.84f, 0.76f, 0.44f, 0.05f, 0.4f, Black);
            }
            for (int i = 0; i < 8; i++) Bx(b, -0.25f + i * 0.05f, 0.1f, 0.85f + 0.01f * (i % 2), 0.03f, 0.24f, 0.16f, i % 3 == 0 ? G(226, 214, 150) : i % 3 == 1 ? G(160, 200, 226) : G(220, 120, 110));
            Bx(b, 1.7f, 0.15f, 0.8f, 0.2f, 0.24f, 0.05f, Black); Bl(b, -1.8f, 0.6f, 1.18f, 0.05f, 0.05f, 0.03f, Chrome, 8); // telepon, bel meja
            Bx(b, 0.2f, 0.62f, 1.25f, 0.5f, 0.12f, 0.18f, G(236, 236, 232)); Bx(b, 0.2f, 0.685f, 1.26f, 0.42f, 0.005f, 0.1f, G(255, 60, 40, 1f), LampMat); // papan nomor antrean
            for (int i = 0; i < 5; i++) Bx(b, -0.8f + i * 0.07f, 0.55f + 0.02f * (i % 2), 1.165f, 0.2f, 0.28f, 0.004f, G(240, 238, 230)); // formulir berserakan
            CampModel.Worn(b, 151, wood);
        }
        // ---- benda lantai 3 (teknik & listrik)
        static void WorkbenchM(MB b, int v)
        {   // meja kerja baja: papan kayu tebal, laci, ragum, perkakas berserakan, lampu kerja
            var top = G(130, 100, 70); var frame = G(70, 90, 110, 0.4f);
            Bx(b, 0f, 0f, 0.86f, 2.0f, 0.8f, 0.06f, top);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Bx(b, sx * 0.92f, sy * 0.33f, 0.42f, 0.06f, 0.06f, 0.84f, frame);
            Bx(b, 0f, 0f, 0.18f, 1.9f, 0.7f, 0.03f, frame); Bx(b, 0.55f, 0.05f, 0.6f, 0.7f, 0.66f, 0.4f, frame);
            for (int i = 0; i < 3; i++) Bx(b, 0.55f, -0.29f, 0.48f + i * 0.13f, 0.6f, 0.01f, 0.1f, Color.Lerp(frame, Black, 0.4f));
            Bx(b, -0.75f, -0.3f, 0.95f, 0.16f, 0.12f, 0.12f, G(40, 70, 110)); Bx(b, -0.75f, -0.38f, 0.95f, 0.04f, 0.05f, 0.06f, Steel); // ragum
            Bx(b, 0.2f, 0.1f, 0.9f, 0.4f, 0.06f, 0.02f, G(200, 40, 30)); Cy(b, -0.2f, 0.2f, 0.9f, 0.1f, 0.25f, 0.9f, 0.015f, Chrome, 5); // obeng & kunci
            Bx(b, -0.25f, -0.1f, 0.92f, 0.2f, 0.12f, 0.05f, G(220, 180, 40)); // multimeter
            Cy(b, 0.9f, 0.32f, 0.89f, 0.9f, 0.32f, 1.4f, 0.012f, SteelD, 5); Cy(b, 0.9f, 0.32f, 1.4f, 0.7f, 0.15f, 1.3f, 0.012f, SteelD, 5); Bl(b, 0.68f, 0.13f, 1.27f, 0.07f, 0.07f, 0.05f, G(60, 60, 60));
            if (v == 1) for (int i = 0; i < 4; i++) Bx(b, -0.4f + i * 0.12f, 0.2f, 0.91f, 0.08f, 0.2f, 0.01f, G(236, 232, 214)); // skema kabel
            CampModel.Worn(b, 161 + v, top, frame);
        }
        static void ToolCabM(MB b, int v, bool elec)
        {   // lemari perkakas beroda merah / lemari kontrol listrik abu-abu dengan lampu indikator
            var c = elec ? G(150, 156, 160) : v == 0 ? G(170, 40, 36) : G(60, 90, 140);
            Bx(b, 0f, 0f, elec ? 0.95f : 0.55f, 2.1f, 0.55f, elec ? 1.9f : 1.0f, c);
            if (elec)
            {
                foreach (int s in new[] { -1, 1 }) { Bx(b, s * 0.52f, 0.28f, 0.95f, 1.0f, 0.01f, 1.8f, Color.Lerp(c, Black, 0.15f)); Bx(b, s * 0.12f, 0.29f, 1.0f, 0.03f, 0.02f, 0.2f, Chrome); }
                for (int i = 0; i < 4; i++) Bx(b, -0.8f + i * 0.14f, 0.29f, 1.6f, 0.06f, 0.01f, 0.06f, i == 1 ? G(255, 40, 30, 1f) : G(60, 50, 40), i == 1 ? 3f : 0f);
                Bx(b, 0.6f, 0.29f, 1.55f, 0.32f, 0.01f, 0.2f, G(236, 196, 30)); Bx(b, 0.6f, 0.295f, 1.55f, 0.16f, 0.01f, 0.1f, Black);
            }
            else
            {
                for (int i = 0; i < 5; i++) { Bx(b, 0f, 0.28f, 0.2f + i * 0.17f, 2.0f, 0.01f, 0.012f, Color.Lerp(c, Black, 0.5f)); Bx(b, 0f, 0.29f, 0.27f + i * 0.17f, 0.5f, 0.02f, 0.025f, Chrome); }
                Bx(b, 0f, 0f, 1.08f, 2.12f, 0.57f, 0.04f, Black);
                foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.95f, sy * 0.22f, 0.04f);
            }
            CampModel.Worn(b, 171 + v + (elec ? 2 : 0), c);
        }
        static void DrumM(MB b, int v)
        {   // gulungan kabel kayu raksasa (v0) / drum oli (v1)
            if (v == 0)
            {
                var w = G(150, 112, 70);
                Cy(b, -0.38f, 0f, 0.5f, -0.32f, 0f, 0.5f, 0.5f, w, 16); Cy(b, 0.32f, 0f, 0.5f, 0.38f, 0f, 0.5f, 0.5f, w, 16);
                Cy(b, -0.32f, 0f, 0.5f, 0.32f, 0f, 0.5f, 0.36f, G(30, 30, 32), 14); Cy(b, -0.4f, 0f, 0.5f, 0.4f, 0f, 0.5f, 0.08f, w, 8);
                Cy(b, 0.2f, 0.3f, 0.75f, 0.6f, 0.9f, 0.02f, 0.035f, G(30, 30, 32), 6);
            }
            else
            {
                foreach (float x in new[] { -0.26f, 0.26f })
                {
                    var c = x < 0f ? G(40, 80, 140) : G(190, 60, 30);
                    Cy(b, x, 0f, 0.02f, x, 0f, 0.92f, 0.28f, c, 14); for (int i = 1; i < 3; i++) Cy(b, x, 0f, i * 0.3f, x, 0f, i * 0.3f + 0.03f, 0.29f, Color.Lerp(c, Black, 0.3f), 14);
                    Cy(b, x + 0.1f, 0.1f, 0.92f, x + 0.1f, 0.1f, 0.95f, 0.04f, Steel, 6);
                }
                Bl(b, 0.1f, -0.3f, 0.005f, 0.5f, 0.3f, 0.005f, G(20, 18, 14, 0.05f), 10); // ceceran oli
            }
        }
        static void BreakerM(MB b, int v, bool broken)
        {   // panel MCB di dinding: kotak abu-abu, pintu terbuka/tertutup, deret saklar, label, kabel masuk dari atas; rusak = gosong & terbuka
            var c = G(170, 174, 172, 0.5f);
            Bx(b, 0f, 0.1f, 1.45f, 0.9f, 0.2f, 1.0f, c);
            Cy(b, 0f, 0.15f, 1.95f, 0f, 0.15f, 2.6f, 0.06f, G(120, 124, 128, 0.4f), 8); // pipa kabel ke plafon
            if (broken || v == 2)
            {   // pintu terbuka: deret MCB & kabel kusut
                for (int row = 0; row < 3; row++) for (int i = 0; i < 8; i++) Bx(b, -0.33f + i * 0.095f, 0.21f, 1.2f + row * 0.25f, 0.07f, 0.02f, 0.13f, broken && (i + row) % 3 == 0 ? G(30, 26, 22) : G(236, 236, 230));
                for (int i = 0; i < 8; i++) Bx(b, -0.33f + i * 0.095f, 0.225f, 1.22f + (i % 3) * 0.25f, 0.025f, 0.01f, 0.04f, broken ? G(20, 20, 20) : (i % 2 == 0 ? G(30, 30, 30) : G(200, 30, 20)));
                var m = b.m; b.m = m * Matrix4x4.TRS(P(-0.45f, 0.2f, 0f), Quaternion.Euler(0f, 0f, 110f), Vector3.one); Bx(b, 0.45f, 0f, 1.45f, 0.9f, 0.02f, 1.0f, c); b.m = m;
                if (broken) { Bl(b, 0f, 0.21f, 1.7f, 0.35f, 0.01f, 0.3f, G(16, 14, 12), 10); for (int i = 0; i < 3; i++) Cy(b, -0.2f + i * 0.2f, 0.22f, 1.0f, -0.3f + i * 0.25f, 0.4f, 0.6f, 0.01f, i == 1 ? G(200, 40, 30) : G(30, 60, 160), 4); }
            }
            else
            {
                Bx(b, 0f, 0.205f, 1.45f, 0.86f, 0.01f, 0.96f, Color.Lerp(c, Black, 0.1f)); Bx(b, 0.36f, 0.21f, 1.45f, 0.03f, 0.02f, 0.14f, Chrome);
                Bx(b, -0.1f, 0.21f, 1.78f, 0.3f, 0.01f, 0.18f, G(236, 196, 30)); Bx(b, -0.1f, 0.215f, 1.78f, 0.12f, 0.01f, 0.1f, Black); // tanda petir
                Bx(b, -0.2f, 0.21f, 1.15f, 0.3f, 0.01f, 0.08f, G(236, 234, 226)); // label
            }
        }
        static void XformerM(MB b)
        {   // trafo kering: lemari berkisi, sirip pendingin, isolator di atas, tanda bahaya
            var c = G(120, 140, 128, 0.5f);
            Bx(b, 0f, 0f, 0.7f, 1.6f, 1.0f, 1.4f, c);
            for (int i = 0; i < 9; i++) Bx(b, -0.64f + i * 0.16f, 0.51f, 0.7f, 0.05f, 0.02f, 1.1f, Color.Lerp(c, Black, 0.35f));
            foreach (float x in new[] { -0.5f, 0f, 0.5f }) { Cy(b, x, 0f, 1.4f, x, 0f, 1.65f, 0.06f, G(150, 90, 60), 8); for (int k = 0; k < 3; k++) Cy(b, x, 0f, 1.45f + k * 0.07f, x, 0f, 1.47f + k * 0.07f, 0.09f, G(150, 90, 60), 8); }
            Bx(b, 0.5f, 0.52f, 1.15f, 0.3f, 0.01f, 0.3f, G(236, 196, 30)); Bx(b, 0.5f, 0.525f, 1.15f, 0.1f, 0.01f, 0.16f, Black);
            Bx(b, 0f, 0f, 0.03f, 1.8f, 1.2f, 0.06f, G(60, 62, 60));
            CampModel.Worn(b, 181, c);
        }
        static void TrayM(MB b, float len)
        {   // rak kabel di bawah plafon sepanjang lorong: talang berlubang, ikatan kabel warna-warni, penggantung
            var c = G(150, 154, 156, 0.3f); float h = 2.15f;
            Bx(b, 0f, 0f, h, len, 0.35f, 0.02f, c); foreach (int s in new[] { -1, 1 }) Bx(b, 0f, s * 0.17f, h + 0.05f, len, 0.015f, 0.1f, c);
            Color[] cc = { G(30, 30, 32), G(40, 70, 150), G(190, 50, 30), G(220, 180, 30), G(30, 30, 32) };
            for (int i = 0; i < cc.Length; i++) Cy(b, -len * 0.5f, -0.12f + i * 0.06f, h + 0.04f, len * 0.5f, -0.12f + i * 0.06f, h + 0.04f, 0.022f, cc[i], 5);
            for (float x = -len * 0.5f + 1f; x < len * 0.5f; x += 2.5f) { Cy(b, x, 0f, h, x, 0f, 2.9f, 0.01f, c, 4); if ((int)(x * 3) % 4 == 0) Cy(b, x + 0.2f, -0.1f, h, x + 0.5f, -0.25f, h - 0.6f, 0.015f, G(30, 30, 32), 4); } // kabel lepas menjuntai
        }
        static void HvSignM(MB b)
        {   // tanda "BAHAYA TEGANGAN TINGGI" kuning
            Bx(b, 0f, 0.02f, 1.6f, 0.7f, 0.02f, 0.45f, G(236, 196, 30));
            Bx(b, 0f, 0.035f, 1.68f, 0.14f, 0.01f, 0.18f, Black); Bx(b, 0.03f, 0.036f, 1.62f, 0.05f, 0.01f, 0.12f, G(236, 196, 30));
            CarModel.Text(b, "BAHAYA", P(0f, 0.04f, 1.48f), Vector3.left, Vector3.back, 0.011f, Black);
        }
        static void GensetM(MB b, bool dead)
        {   // genset diesel: rumah peredam kuning/hijau, kisi radiator, panel kontrol, knalpot ke plafon, kabel tebal ke lantai
            var body = dead ? G(90, 110, 80, 0.6f) : G(220, 170, 40, 0.5f); var dk = Color.Lerp(body, Black, 0.55f);
            Bx(b, 0f, 0f, 0.08f, 6.0f, 2.4f, 0.16f, G(60, 62, 64));                                  // alas baja
            Bx(b, 0f, 0f, 1.05f, 5.6f, 2.1f, 1.8f, body);
            for (int i = 0; i < 14; i++) Bx(b, -2.81f, -0.9f + i * 0.13f, 1.05f, 0.02f, 0.06f, 1.5f, dk);            // kisi radiator
            for (int i = 0; i < 4; i++) Bx(b, -1.5f + i * 1.1f, -1.06f, 1.2f, 0.9f, 0.01f, 1.4f, Color.Lerp(body, Black, 0.12f)); // pintu servis
            for (int i = 0; i < 4; i++) Bx(b, -1.15f + i * 1.1f, -1.07f, 1.2f, 0.05f, 0.02f, 0.18f, Chrome);
            Bx(b, 2.2f, -1.07f, 1.4f, 0.7f, 0.02f, 0.5f, G(30, 32, 34));                                                // panel kontrol
            for (int i = 0; i < 3; i++) Cy(b, 1.98f + i * 0.22f, -1.09f, 1.5f, 1.98f + i * 0.22f, -1.1f, 1.5f, 0.06f, G(230, 230, 224), 10); // meteran
            Bx(b, 2.2f, -1.09f, 1.25f, 0.12f, 0.01f, 0.06f, dead ? G(60, 20, 20) : G(255, 50, 30, 1f), dead ? 0f : 3f);
            CarModel.Text(b, dead ? "GENSET 2" : "GENSET 1", P(0f, -1.07f, 1.82f), Vector3.right, Vector3.back, 0.02f, Black);
            Cy(b, 1.5f, 0.5f, 1.95f, 1.5f, 0.5f, 2.9f, 0.16f, G(90, 84, 78, 0.4f), 10); Cy(b, 1.5f, 0.5f, 2.9f, 1.5f, 1.2f, 2.9f, 0.16f, G(90, 84, 78, 0.4f), 10); // knalpot
            Cy(b, 2.8f, 0.6f, 0.4f, 3.4f, 0.9f, 0.05f, 0.07f, Black, 8); Cy(b, 2.8f, 0.3f, 0.4f, 3.5f, 0.2f, 0.05f, 0.07f, Black, 8);
            if (dead) { Bl(b, -0.5f, -1.07f, 1.4f, 0.6f, 0.01f, 0.5f, G(20, 18, 16), 10); Bl(b, 0.6f, -1.6f, 0.005f, 1.2f, 0.6f, 0.005f, G(16, 14, 12, 0.05f), 12); } // gosong & oli bocor
            CampModel.Worn(b, dead ? 191 : 192, body);
        }
        static void FuelTankM(MB b)
        {   // tangki solar mendatar di dudukan, tangga kecil, pipa ke genset
            var c = G(160, 60, 40, 0.5f);
            foreach (float x in new[] { -1.2f, 1.2f }) Bx(b, x, 0f, 0.25f, 0.2f, 1.2f, 0.5f, G(70, 72, 74));
            Cy(b, -1.65f, 0f, 0.95f, 1.65f, 0f, 0.95f, 0.62f, c, 16);
            Cy(b, -1.7f, 0f, 0.95f, -1.62f, 0f, 0.95f, 0.6f, Color.Lerp(c, Black, 0.3f), 16); Cy(b, 1.62f, 0f, 0.95f, 1.7f, 0f, 0.95f, 0.6f, Color.Lerp(c, Black, 0.3f), 16);
            Cy(b, 0.4f, 0f, 1.55f, 0.4f, 0f, 1.68f, 0.12f, Steel, 8); Cy(b, -1.4f, -0.5f, 0.5f, -2.2f, -0.6f, 0.1f, 0.04f, SteelD, 6);
            CarModel.Text(b, "SOLAR", P(0f, -0.63f, 0.95f), Vector3.right, Vector3.back, 0.03f, G(240, 236, 220));
        }
        static void GenPanelM(MB b)
        {   // meja kontrol generator: konsol miring penuh tombol & lampu, layar, kursi
            var c = G(140, 146, 150, 0.4f);
            Bx(b, 0f, 0f, 0.45f, 2.6f, 0.8f, 0.9f, c);
            var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, -0.1f, 0.95f), Quaternion.Euler(-30f, 0f, 0f), Vector3.one);
            Bx(b, 0f, 0f, 0f, 2.5f, 0.6f, 0.04f, G(50, 54, 58));
            for (int i = 0; i < 12; i++) Bx(b, -1.1f + i * 0.2f, 0.1f, 0.03f, 0.08f, 0.08f, 0.03f, i % 4 == 0 ? G(200, 40, 30) : i % 4 == 1 ? G(40, 160, 70) : G(220, 220, 214));
            Bx(b, 0.6f, -0.12f, 0.03f, 0.6f, 0.25f, 0.01f, G(20, 30, 30));
            b.m = m;
            Bx(b, 0f, 0.45f, 1.3f, 2.6f, 0.1f, 0.8f, c); Bx(b, -0.7f, 0.39f, 1.35f, 0.9f, 0.01f, 0.5f, G(230, 230, 224)); // papan skema
        }

        static void CollapseM(MB b, Vector2 size, int seed)
        {   // plafon ambruk menutup koridor: lempeng beton miring bertumpuk, panel plafon pecah, pipa & kabel menjuntai, besi beton
            var r = new System.Random(seed * 31 + 7); var conc = G(132, 128, 120); var dk = G(84, 82, 78);
            float hw = size.x * 0.5f + 1.4f, hh = size.y * 0.5f;
            float R() => (float)r.NextDouble();
            for (int i = 0; i < 16; i++)
            {
                float x = (R() - 0.5f) * hw * 1.6f, y = (R() - 0.5f) * size.y * 0.95f, h = 0.2f + R() * (1.6f - Mathf.Abs(x) / hw * 1.1f);
                var m = b.m; b.m = m * Matrix4x4.TRS(P(x, y, 0f), Quaternion.Euler(R() * 50f - 25f, R() * 50f - 25f, R() * 360f), Vector3.one);
                Bx(b, 0f, 0f, h, 0.6f + R() * 1.4f, 0.5f + R() * 1.1f, 0.14f + R() * 0.16f, Color.Lerp(conc, dk, R() * 0.6f));
                if (i % 3 == 0) for (int k = 0; k < 3; k++) Cy(b, -0.4f + k * 0.4f, 0f, h + 0.05f, -0.4f + k * 0.4f + R() * 0.3f, 0.6f, h + 0.25f + R() * 0.3f, 0.012f, G(90, 60, 40, 0.4f), 4); // besi beton
                b.m = m;
            }
            for (int i = 0; i < 10; i++)
            {   // panel plafon putih & rangka aluminium
                float x = (R() - 0.5f) * hw * 2.1f, y = (R() - 0.5f) * size.y;
                var m = b.m; b.m = m * Matrix4x4.TRS(P(x, y, 0f), Quaternion.Euler(R() * 70f - 35f, R() * 40f - 20f, R() * 360f), Vector3.one);
                Bx(b, 0f, 0f, 0.15f + R() * 0.9f, 0.6f, 0.6f, 0.02f, G(226, 224, 216)); Bx(b, 0.3f, 0f, 0.16f + R() * 0.9f, 0.03f, 0.62f, 0.03f, G(170, 174, 178, 0.3f));
                b.m = m;
            }
            for (int i = 0; i < 4; i++)
            {   // pipa & kabel menjuntai dari plafon yang jebol
                float y = -hh * 0.8f + i * hh * 0.5f, x = (R() - 0.5f) * size.x;
                Cy(b, x - 1.5f, y, 2.4f, x + R() * 1.5f, y + R() * 0.6f, 0.5f + R() * 0.8f, 0.05f, i % 2 == 0 ? G(150, 152, 156, 0.3f) : G(190, 60, 40, 0.5f), 8);
                Cy(b, x, y + 0.3f, 2.5f, x + 0.6f - R() * 1.2f, y + 0.5f, 0.3f + R() * 0.6f, 0.01f, G(20, 20, 22), 4);
            }
            for (int i = 0; i < 30; i++) Bl(b, (R() - 0.5f) * hw * 2.4f, (R() - 0.5f) * size.y, 0.03f, 0.05f + R() * 0.12f, 0.05f + R() * 0.1f, 0.03f + R() * 0.05f, Color.Lerp(conc, dk, R()), 6); // kerikil & debu
        }

        static void DebrisM(MB b, int v)
        {   // sampah medis di lantai (bahan datar, digambar di atas lantai di bawah mayat)
            var r = new System.Random(v * 7 + 3);
            int n = 5 + r.Next(5);
            for (int i = 0; i < n; i++)
            {
                float x = ((float)r.NextDouble() - 0.5f) * 1.4f, y = ((float)r.NextDouble() - 0.5f) * 1.4f, a = (float)r.NextDouble() * 360f;
                var m = b.m; b.m = m * Matrix4x4.TRS(P(x, y, 0f), Quaternion.Euler(0f, 0f, a), Vector3.one);
                switch (r.Next(7))
                {
                    case 0: case 1: Bx(b, 0f, 0f, 0.004f, 0.21f, 0.29f, 0.004f, G(236, 234, 226)); Bx(b, 0f, 0.05f, 0.007f, 0.15f, 0.01f, 0.002f, G(120, 120, 130)); break; // kertas
                    case 2: Cy(b, -0.05f, 0f, 0.035f, 0.05f, 0f, 0.035f, 0.035f, G(200, 110, 40, 0.6f), 6); Bx(b, 0.07f, 0f, 0.035f, 0.03f, 0.075f, 0.07f, G(236, 236, 232)); for (int k = 0; k < 4; k++) Bl(b, 0.12f + k * 0.04f, 0.04f * (k % 2), 0.01f, 0.012f, 0.012f, 0.006f, G(240, 240, 236), 4); break; // botol obat & pil
                    case 3: Bl(b, 0f, 0f, 0.02f, 0.12f, 0.09f, 0.02f, G(236, 232, 226), 8); Bl(b, 0.03f, 0.01f, 0.03f, 0.06f, 0.05f, 0.012f, Blood, 6); break; // kasa berdarah
                    case 4: for (int k = 0; k < 5; k++) Bx(b, k * 0.05f - 0.1f, (k % 3) * 0.04f - 0.04f, 0.003f, 0.05f, 0.03f, 0.003f, G(190, 214, 224, 0.05f)); break; // pecahan kaca
                    case 5: Bx(b, 0f, 0f, 0.02f, 0.16f, 0.24f, 0.03f, G(214, 228, 236, 0.4f)); Cy(b, 0f, 0.12f, 0.01f, 0.25f, 0.4f, 0.01f, 0.006f, G(230, 230, 220), 4); break; // kantong infus
                    default: Cy(b, -0.07f, 0f, 0.012f, 0.07f, 0f, 0.012f, 0.011f, G(230, 236, 240, 0.4f), 6); Cy(b, 0.07f, 0f, 0.012f, 0.12f, 0f, 0.012f, 0.002f, Chrome, 3); break; // suntikan
                }
                b.m = m;
            }
        }

        // ---- atap
        static void AcM(MB b)
        {
            var c = G(206, 206, 198, 0.6f); Bx(b, 0f, 0f, 0.55f, 1.7f, 1.1f, 1.0f, c); Bx(b, 0f, 0f, 1.06f, 1.74f, 1.14f, 0.04f, G(180, 180, 172, 0.5f));
            Cy(b, 0.35f, 0f, 1.08f, 0.35f, 0f, 1.1f, 0.42f, G(40, 42, 44), 18); for (int i = 0; i < 4; i++) { var d = Rot(Vector2.right, i * 45f) * 0.4f; Bx(b, 0.35f, 0f, 1.11f, Mathf.Abs(d.x) * 2f + 0.03f, Mathf.Abs(d.y) * 2f + 0.03f, 0.01f, G(120, 122, 124)); }
            for (int i = 0; i < 10; i++) Bx(b, -0.85f + 0.06f + i * 0.16f, 0.555f, 0.5f, 0.02f, 0.01f, 0.8f, G(120, 120, 116));
            Cy(b, -0.6f, -0.55f, 0.2f, -0.6f, -0.9f, 0.2f, 0.04f, G(60, 60, 60), 6);
            CampModel.Worn(b, 101, c);
        }
        static void TankM(MB b)
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * 0.8f, sy * 0.8f, 0f, sx * 0.8f, sy * 0.8f, 0.9f, 0.05f, SteelD, 6);
            Bx(b, 0f, 0f, 0.92f, 1.9f, 1.9f, 0.08f, SteelD); Cy(b, 0f, 0f, 0.96f, 0f, 0f, 2.7f, 1.0f, G(70, 110, 170, 0.6f), 24); Cy(b, 0f, 0f, 2.7f, 0f, 0f, 2.95f, 1.0f, G(70, 110, 170, 0.6f), 24, 0.25f);
            for (int i = 0; i < 3; i++) Cy(b, 0f, 0f, 1.3f + i * 0.5f, 0f, 0f, 1.34f + i * 0.5f, 1.02f, G(50, 84, 140, 0.5f), 24);
            Cy(b, 0.9f, -0.5f, 1.0f, 1.5f, -0.5f, 0.2f, 0.06f, G(120, 120, 120), 6);
            CampModel.Worn(b, 111, G(70, 110, 170, 0.6f), SteelD);
        }
        static void AntennaM(MB b)
        {
            for (int s = 0; s < 3; s++) { var d = Rot(Vector2.right, s * 120f) * 0.35f; Cy(b, d.x, d.y, 0f, d.x * 0.3f, d.y * 0.3f, 6f, 0.03f, G(200, 200, 196, 0.4f), 5); }
            for (int i = 1; i < 12; i++) { float h = i * 0.5f, k = 1f - h / 6f * 0.7f; for (int s = 0; s < 3; s++) { var a = Rot(Vector2.right, s * 120f) * 0.35f * k; var e = Rot(Vector2.right, (s + 1) * 120f) * 0.35f * k; Cy(b, a.x, a.y, h, e.x, e.y, h + 0.25f, 0.012f, G(200, 60, 50, 0.5f), 3); } }
            Bl(b, 0f, 0f, 6.1f, 0.09f, 0.09f, 0.09f, G(255, 40, 30, 1f), 8, LampMat);
        }
        static void WindsockM(MB b)
        {
            Cy(b, 0f, 0f, 0f, 0f, 0f, 3.2f, 0.04f, Steel, 6); Cy(b, 0f, 0f, 3.1f, 0.5f, 0f, 3.1f, 0.02f, Steel, 4);
            for (int i = 0; i < 5; i++) { float x0 = 0.5f + i * 0.28f, r0 = 0.22f - i * 0.03f; Cy(b, x0, 0f, 3.1f - i * 0.06f, x0 + 0.28f, 0f, 3.04f - i * 0.06f, r0, i % 2 == 0 ? G(240, 110, 30) : G(236, 236, 232), 10, r0 - 0.03f); }
        }
        static void VentStackM(MB b) { Cy(b, 0f, 0f, 0f, 0f, 0f, 0.9f, 0.14f, Steel, 10); Cy(b, 0f, 0f, 0.95f, 0f, 0f, 1.05f, 0.24f, Steel, 10); Cy(b, 0f, 0f, 1.05f, 0f, 0f, 1.12f, 0.12f, Steel, 10, 0.02f); }
        static void PadLightM(MB b) { Cy(b, 0f, 0f, 0f, 0f, 0f, 0.06f, 0.1f, G(60, 60, 60), 8); Bl(b, 0f, 0f, 0.08f, 0.07f, 0.07f, 0.05f, G(80, 255, 110, 1f), 8, LampMat); }
        static void FloodM(MB b) { Cy(b, 0f, 0f, 0f, 0f, 0f, 2.6f, 0.05f, SteelD, 6); Bx(b, 0f, 0.15f, 2.6f, 0.5f, 0.2f, 0.32f, G(50, 52, 56)); Bx(b, 0f, 0.255f, 2.6f, 0.44f, 0.01f, 0.26f, G(255, 240, 210, 1f), LampMat); }
    }
}
