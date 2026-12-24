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
        static Rect pit; // lubang tangga darurat: lantai tidak digambar di sini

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
                    case "store": Storage(it); break;
                    case "lab": Lab(it); break;
                    case "staff": Staff(it); break;
                    case "morgue": Morgue(it); break;
                    case "lobby": Lobby(it); break;
                    case "stairs": Stairs(it); break;
                    case "hall": Hall(it); break;
                    case "hallv": HallV(it); break;
                    case "roof": Roof(it); break;
                }
            }
        }

        static void Bed(Vector2 c, float rot, bool icu, int v = -1)
        {
            if (!Place("bed", c, rot, new Vector2(1.15f, 2.45f), true, v < 0 ? null : v.ToString())) return;
            var f = Fwd(rot); var s = Side(rot); var head = c - f * 0.95f;
            Place("cab", head + s * 0.95f, rot, new Vector2(0.55f, 0.5f));
            if (icu) { Place("monitor", head - s * 1.0f, rot, new Vector2(0.5f, 0.5f)); Place("vent", head - s * 1.0f + f * 0.85f, rot, new Vector2(0.6f, 0.6f)); }
            else Place("iv", head - s * 0.85f + f * 0.25f, rot, new Vector2(0.4f, 0.4f), false);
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
            for (int i = 0; i < n; i++) Bed(new Vector2(x0 + i * sp, r.yMin + 1.32f), 0f, icu);
            if (iso) { Place("biobin", new Vector2(r.xMin + 0.6f, r.center.y), -90f, new Vector2(0.6f, 0.6f)); Place("biobin", new Vector2(r.xMax - 0.6f, r.center.y + 1f), 90f, new Vector2(0.6f, 0.6f)); }
            else { Place("wheelchair", new Vector2(r.xMax - 0.8f, r.center.y), 90f + Rf(-30f, 30f), new Vector2(0.7f, 0.95f)); Place("chair", new Vector2(r.xMin + 0.7f, r.center.y - 0.6f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false); }
            OnWall("clock", new Vector2(r.center.x, r.yMax), 180f);
            if (icu) Place("crash", new Vector2(r.xMin + 0.7f, r.center.y + 0.6f), -90f, new Vector2(0.75f, 0.6f));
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
        }

        static void Radiology(Rect r)
        {
            var c = new Vector2(r.center.x, r.yMax - 1.4f);
            if (Place("ct", c, 0f, new Vector2(2.8f, 1.2f))) Place("cttable", c + new Vector2(0f, -2.1f), 0f, new Vector2(0.75f, 2.6f));
            Place("desk", new Vector2(r.xMin + 1.2f, r.center.y - 1.5f), -90f, new Vector2(1.7f, 0.8f));
            OnWall("xray", new Vector2(r.xMin + 2.5f, r.yMax), 180f); OnWall("xray", new Vector2(r.xMax - 2.5f, r.yMax), 180f);
            Place("shelf", new Vector2(r.xMax - 0.3f, r.center.y), 90f, new Vector2(2.2f, 0.55f));
        }

        static void Waiting(Rect r)
        {
            for (float y = r.yMax - 3.2f; y > r.yMin + 3.5f; y -= 2.1f)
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
            Place("counter", new Vector2(r.center.x - 1.5f, r.center.y - 1.6f), 0f, new Vector2(4.2f, 0.75f));
        }

        static void Storage(Rect r)
        {
            for (float y = r.yMax - 0.4f; y > r.yMin + 2f; y -= 2.6f)
                for (float x = r.xMin + 1.4f; x < r.xMax - 1.2f; x += 2.5f) Place("shelf", new Vector2(x, y), 180f, new Vector2(2.2f, 0.55f));
            Place("oxygen", new Vector2(r.xMax - 0.6f, r.yMin + 1.2f), 0f, new Vector2(0.9f, 0.6f));
            Place("linen", new Vector2(r.xMin + 0.8f, r.yMin + 1.3f), 0f, new Vector2(0.9f, 0.6f));
        }

        static void Lab(Rect r)
        {
            for (float x = r.xMin + 1.5f; x < r.xMax - 1.2f; x += 2.8f) Place("labbench", new Vector2(x, r.yMax - 0.42f), 180f, new Vector2(2.6f, 0.8f));
            Place("labbench", new Vector2(r.center.x - 1.5f, r.center.y - 0.4f), 0f, new Vector2(2.6f, 0.8f));
            Place("labbench", new Vector2(r.center.x + 1.3f, r.center.y - 0.4f), 0f, new Vector2(2.6f, 0.8f));
            Place("fridge", new Vector2(r.xMax - 0.45f, r.center.y - 1.5f), 90f, new Vector2(0.9f, 0.75f));
            Place("biobin", new Vector2(r.xMin + 0.5f, r.yMin + 0.8f), 0f, new Vector2(0.6f, 0.6f));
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
        }

        static void Morgue(Rect r)
        {
            Place("drawers", new Vector2(r.center.x, r.yMax - 0.55f), 180f, new Vector2(Mathf.Min(10.2f, r.width - 1.2f), 1.1f));
            Place("autopsy", new Vector2(r.center.x - 3f, r.center.y - 0.8f), 0f, new Vector2(0.85f, 2.2f), true, "1");
            Place("autopsy", new Vector2(r.center.x + 3f, r.center.y - 0.8f), 0f, new Vector2(0.85f, 2.2f));
            Place("gurney", new Vector2(r.xMax - 0.7f, r.center.y - 1f), 0f, new Vector2(0.75f, 2.2f), true, "bag");
            Place("gurney", new Vector2(r.xMin + 0.7f, r.center.y - 1.6f), 0f, new Vector2(0.75f, 2.2f), true, "sheet");
        }

        static void Lobby(Rect r)
        {
            Place("nurse", new Vector2(r.xMax - 2.3f, r.yMin + 2.1f), 90f, new Vector2(3.4f, 1.0f));
            Place("plant", new Vector2(r.xMin + 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.55f, 0.55f));
            Place("plant", new Vector2(r.xMax - 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.55f, 0.55f));
            Place("seats", new Vector2(r.xMin + 1.8f, r.yMin + 1.6f), 0f, new Vector2(2.6f, 0.75f));
        }

        static void Stairs(Rect r)
        {
            if (!Exit.HasValue) return;
            var e = Exit.Value; pit = new Rect(Mathf.Floor(e.x) - 1f, Mathf.Floor(e.y) - 2f, 4f, 5f);
            for (int x = (int)pit.xMin; x < (int)pit.xMax; x++) for (int y = (int)pit.yMin; y < (int)pit.yMax; y++) if (x >= 0 && y >= 0) keep[x, y] = true;
            items.Add(new Item { kind = "stairs", pos = pit.center, size = pit.size, solid = false, seed = 1 });
            Place("bin", new Vector2(r.xMin + 0.5f, r.yMax - 0.5f), 0f, new Vector2(0.45f, 0.45f));
        }

        static void Hall(Rect r)
        {
            // di sepanjang kedua dinding: brankar, kursi roda, tiang infus, tempat sampah, hand sanitizer, deret kursi, troli
            string[] pool = { "gurney", "gurney", "wheelchair", "iv", "bin", "sanit", "seats", "linen", "crash", "wet", "gurney", "chair" };
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s < 0 ? r.yMin : r.yMax; float rot = s < 0 ? 0f : 180f;
                for (float x = r.xMin + 2f + Rf(0f, 3f); x < r.xMax - 2f; x += Rf(3.5f, 7.5f))
                {
                    string k = pool[rnd.Next(pool.Length)];
                    switch (k)
                    {
                        case "gurney": Place("gurney", new Vector2(x, y - s * 0.45f), rot + 90f + Rf(-8f, 8f), new Vector2(0.75f, 2.2f), true, rnd.NextDouble() < 0.3 ? "bag" : rnd.NextDouble() < 0.4 ? "sheet" : null); break;
                        case "seats": Place("seats", new Vector2(x, y - s * 0.42f), rot, new Vector2(2.6f, 0.75f)); break;
                        case "wheelchair": Place("wheelchair", new Vector2(x, y - s * 0.6f), rot + Rf(-50f, 50f), new Vector2(0.7f, 0.95f)); break;
                        case "linen": Place("linen", new Vector2(x, y - s * 0.4f), rot, new Vector2(0.9f, 0.6f)); break;
                        case "crash": Place("crash", new Vector2(x, y - s * 0.35f), rot, new Vector2(0.75f, 0.6f)); break;
                        case "bin": Place("bin", new Vector2(x, y - s * 0.3f), rot, new Vector2(0.45f, 0.45f)); break;
                        case "sanit": Place("sanit", new Vector2(x, y - s * 0.3f), rot, new Vector2(0.4f, 0.4f), false); break;
                        case "wet": Place("wet", new Vector2(x, y - s * 1.2f), Rf(0f, 360f), new Vector2(0.5f, 0.5f), false); break;
                        case "chair": Place("chair", new Vector2(x, y - s * 1.3f), Rf(0f, 360f), new Vector2(0.55f, 0.55f), false); break;
                        default: Place("iv", new Vector2(x, y - s * 0.35f), rot, new Vector2(0.4f, 0.4f), false); break;
                    }
                    if (s > 0 && rnd.NextDouble() < 0.35) OnWall(rnd.NextDouble() < 0.5 ? "extinguisher" : "poster", new Vector2(x + 1.6f, y), 180f);
                }
            }
            // barikade dari ranjang terbalik & kursi di tengah koridor
            for (int i = 0; i < 2; i++) Place("barricade", new Vector2(Rf(r.xMin + 14f, r.xMax - 14f), r.center.y + Rf(-1f, 1f)), Rf(-25f, 25f), new Vector2(2.6f, 1.3f));
        }

        static void HallV(Rect r)
        {
            Place("vending", new Vector2(r.xMin + 0.5f, r.center.y), -90f, new Vector2(1.0f, 0.85f));
            Place("seats", new Vector2(r.xMax - 0.45f, r.center.y + 1.5f), 90f, new Vector2(2.6f, 0.75f));
            Place("gurney", new Vector2(r.center.x, r.center.y - 2.5f), 15f, new Vector2(0.75f, 2.2f), true, "sheet");
            Place("plant", new Vector2(r.xMin + 0.5f, r.yMin + 0.5f), 0f, new Vector2(0.55f, 0.55f));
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
                Mesh me = null; int order = Order.Wall + 1; bool shadow = true;
                switch (it.kind)
                {
                    case "bed": { int bv = it.text != null ? int.Parse(it.text) : v; key = "bed" + bv; me = Get(key, b => BedM(b, bv)); break; }
                    case "cab": me = Get("cab", CabM); break;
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
                }
                if (!me) continue;
                var t = Put(props, it.kind, me, it.pos, it.rot, shadow, null, order);
                if (it.solid) Solid(t, it.size * (it.kind == "tank" ? 0.8f : 0.92f)); // collider ikut berputar bersama objek
            }
        }

        // ---- ranjang pasien: rangka baja, kasur, sprei & selimut kusut, bantal, papan kepala/kaki, roda. 0 rapi, 1 berdarah, 2 pagar naik & berantakan, 3 jenazah tertutup kain
        static void BedM(MB b, int v)
        {
            Bx(b, 0f, 0f, 0.40f, 0.98f, 2.18f, 0.07f, Steel); Bx(b, 0f, -0.2f, 0.30f, 0.2f, 1.2f, 0.12f, SteelD);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Cy(b, sx * 0.42f, sy * 1.0f, 0.36f, sx * 0.42f, sy * 1.0f, 0.12f, 0.025f, Steel, 6); Wheel(b, sx * 0.42f, sy * 1.0f); }
            Bx(b, 0f, 0.04f, 0.53f, 0.94f, 2.02f, 0.18f, G(150, 176, 194));
            Bx(b, 0f, -1.14f, 0.78f, 1.04f, 0.07f, 0.66f, Lam); Bx(b, 0f, -1.14f, 1.10f, 1.06f, 0.09f, 0.06f, G(120, 126, 134));
            Bx(b, 0f, 1.14f, 0.66f, 1.04f, 0.07f, 0.44f, Lam); Bx(b, 0f, 1.19f, 0.70f, 0.32f, 0.02f, 0.4f, G(236, 232, 214)); // papan & clipboard rekam medis
            if (v == 2 || v == 1) foreach (int sx in new[] { -1, 1 }) { Bx(b, sx * 0.52f, -0.2f, 0.80f, 0.04f, 1.3f, 0.04f, Chrome); for (int i = 0; i < 4; i++) Cy(b, sx * 0.52f, -0.75f + i * 0.36f, 0.62f, sx * 0.52f, -0.75f + i * 0.36f, 0.80f, 0.012f, Chrome, 4); }
            if (v != 3) Bl(b, 0f, -0.78f, 0.69f, 0.36f, 0.2f, 0.08f, Sheet, 10);
            Func<float, float, float> bump = v == 3 ? BodyBump : (Func<float, float, float>)((u, w) => w > 0.1f ? 0.03f * Mathf.Sin(u * 9f + w * 4f) : 0f);
            Cloth(b, 0f, v == 2 ? 0.25f : 0.12f, 0.94f, v == 2 ? 1.3f : 1.65f, 0.64f, 0.26f, v == 3 ? G(214, 214, 206) : G(214, 222, 226), v * 13 + 5, bump, v == 1 ? 0.55f : v == 3 ? 0.35f : 0f);
            CampModel.Worn(b, 11 + v, Steel, SteelD);
        }
        static void CabM(MB b)
        {
            Bx(b, 0f, 0f, 0.38f, 0.5f, 0.45f, 0.74f, Lam); Bx(b, 0f, 0.226f, 0.55f, 0.44f, 0.01f, 0.02f, G(120, 110, 96)); Bx(b, 0f, 0.226f, 0.25f, 0.44f, 0.01f, 0.02f, G(120, 110, 96));
            Bx(b, 0f, 0f, 0.765f, 0.52f, 0.47f, 0.03f, G(176, 168, 150)); Cy(b, 0.12f, 0.05f, 0.78f, 0.12f, 0.05f, 0.88f, 0.035f, G(226, 226, 222), 8); Bx(b, -0.1f, -0.05f, 0.82f, 0.18f, 0.1f, 0.08f, G(90, 150, 190));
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
        static void CurtainM(MB b, int v, Color c)
        {
            float len = 2.3f; Cy(b, 0f, -len * 0.5f, 2.3f, 0f, len * 0.5f, 2.3f, 0.015f, Chrome, 5);
            int s0 = b.v.Count; const int n = 22; float open = 0.55f + 0.45f * (v % 3) / 2f; // sebagian ditarik
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n, y = -len * 0.5f + t * len * open, x = Mathf.Sin(t * 30f + v) * 0.06f; var nor = new Vector3(Mathf.Cos(t * 30f + v), 0f, 0f);
                var col = c * (0.85f + 0.15f * Mathf.Sin(t * 30f + v)); col.a = c.a;
                b.Add(P(x, y, 2.26f), nor, col); b.Add(P(x * 1.4f, y + 0.02f, 0.32f + 0.05f * Mathf.Sin(t * 9f)), nor, col * 0.9f);
                if (i > 0) { int k = s0 + i * 2; b.Tri(k - 2, k - 1, k + 1); b.Tri(k - 2, k + 1, k); }
            }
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
        {
            var m = b.m; if (fallen) b.m = m * Matrix4x4.TRS(P(0f, 0f, 0.22f), Quaternion.Euler(80f, 0f, 0f), Vector3.one);
            Bx(b, 0f, 0f, 0.45f, 0.46f, 0.44f, 0.05f, Vinyl); Bx(b, 0f, -0.21f, 0.72f, 0.44f, 0.04f, 0.38f, Vinyl);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * 0.2f, sy * 0.19f, 0.44f, sx * 0.21f, sy * 0.2f, 0f, 0.013f, Chrome, 4);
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
        {
            Bx(b, 0f, 0f, 0.74f, 1.6f, 0.75f, 0.04f, Lam); foreach (int s in new[] { -1, 1 }) Bx(b, s * 0.76f, 0f, 0.36f, 0.04f, 0.7f, 0.72f, G(150, 146, 136));
            Bx(b, 0.4f, -0.2f, 0.96f, 0.52f, 0.04f, 0.34f, Black); Bx(b, 0.4f, -0.175f, 0.97f, 0.48f, 0.005f, 0.29f, G(30, 80, 120, 0.7f), LampMat); Bx(b, 0.4f, -0.25f, 0.8f, 0.1f, 0.1f, 0.06f, Black);
            Bx(b, 0.35f, 0.05f, 0.765f, 0.44f, 0.15f, 0.015f, G(40, 40, 42)); for (int i = 0; i < 5; i++) Bx(b, -0.4f + i * 0.04f, 0.0f, 0.77f + i * 0.004f, 0.22f, 0.3f, 0.004f, G(236, 234, 226));
            Bx(b, 0f, 0.55f, 0.46f, 0.46f, 0.44f, 0.06f, Black); Cy(b, 0f, 0.55f, 0.44f, 0f, 0.55f, 0.08f, 0.025f, Chrome, 5); Bx(b, 0f, 0.77f, 0.76f, 0.44f, 0.05f, 0.4f, Black);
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
            CarModel.Text(b, v == 0 ? "COLA" : "AQUA", P(-0.1f, 0.42f, 1.78f), Vector3.right, Vector3.back, 0.03f, G(255, 255, 255, 1f), LampMat);
            CampModel.Worn(b, 51 + v, body);
        }
        static void WaterM(MB b) { Bx(b, 0f, 0f, 0.5f, 0.38f, 0.36f, 1.0f, Plastic); Cy(b, 0f, 0f, 1.0f, 0f, 0f, 1.45f, 0.15f, G(140, 190, 230, 0.6f), 12); Bx(b, 0f, 0.19f, 0.8f, 0.2f, 0.02f, 0.06f, G(60, 120, 220)); }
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
        {
            foreach (float h in new[] { 0.3f, 0.85f }) Bx(b, 0f, 0f, h, 0.85f, 0.46f, 0.03f, Chrome);
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Cy(b, sx * 0.4f, sy * 0.2f, 0.86f, sx * 0.4f, sy * 0.2f, 0.06f, 0.012f, Chrome, 4); Wheel(b, sx * 0.4f, sy * 0.2f, 0.04f); }
            Bx(b, 0f, 0f, 0.87f, 0.8f, 0.42f, 0.01f, G(70, 130, 116));
            for (int i = 0; i < 9; i++) Bx(b, -0.32f + i * 0.08f, 0.05f * Mathf.Sin(i), 0.885f, 0.015f, 0.22f, 0.012f, Chrome);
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
            CarModel.Text(b, "CT 128", P(-0.6f, 0.53f, 1.92f), Vector3.right, Vector3.back, 0.025f, G(80, 90, 100));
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
        static void FridgeM(MB b) { Bx(b, 0f, 0f, 0.95f, 0.86f, 0.7f, 1.9f, G(226, 226, 222)); Bx(b, 0f, 0.355f, 1.1f, 0.7f, 0.01f, 1.4f, G(150, 190, 220, 0.6f), LampMat); Bx(b, 0.36f, 0.37f, 1.0f, 0.03f, 0.04f, 0.4f, Chrome); CarModel.Text(b, "DARAH", P(0f, 0.37f, 1.75f), Vector3.right, Vector3.back, 0.03f, RedC); }
        static void SofaM(MB b) { var c = G(96, 66, 48); Bx(b, 0f, 0f, 0.22f, 2.0f, 0.82f, 0.3f, c); Bx(b, 0f, -0.32f, 0.6f, 2.0f, 0.2f, 0.5f, c); foreach (int s in new[] { -1, 1 }) Bx(b, s * 0.92f, 0f, 0.45f, 0.18f, 0.82f, 0.35f, c); for (int i = 0; i < 3; i++) Bx(b, -0.6f + i * 0.6f, 0.05f, 0.42f, 0.56f, 0.6f, 0.12f, Color.Lerp(c, G(130, 96, 70), 0.3f)); }
        static void TableM(MB b) { Bx(b, 0f, 0f, 0.42f, 1.15f, 0.55f, 0.04f, Lam); foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Cy(b, sx * 0.52f, sy * 0.23f, 0.4f, sx * 0.52f, sy * 0.23f, 0f, 0.02f, SteelD, 4); Cy(b, 0.2f, 0f, 0.44f, 0.2f, 0f, 0.53f, 0.04f, G(240, 240, 236), 8); }
        static void PlantM(MB b)
        {
            Cy(b, 0f, 0f, 0f, 0f, 0f, 0.45f, 0.18f, G(170, 160, 150), 10, 0.24f); var r = new System.Random(3);
            for (int i = 0; i < 14; i++) { var d = Rot(Vector2.right, i * 51f) * (0.08f + 0.18f * (float)r.NextDouble()); float h = 0.55f + 0.6f * (float)r.NextDouble(); Cy(b, 0f, 0f, 0.42f, d.x, d.y, h, 0.01f, G(60, 90, 40), 3); Bl(b, d.x * 1.3f, d.y * 1.3f, h, 0.16f, 0.07f, 0.03f, Color.Lerp(G(50, 104, 50), G(90, 120, 50), (float)r.NextDouble()), 6); }
        }
        static void BinM(MB b, bool bio)
        {
            if (bio) { Cy(b, 0f, 0f, 0f, 0f, 0f, 0.8f, 0.27f, Yellow, 14); Cy(b, 0f, 0f, 0.8f, 0f, 0f, 0.85f, 0.29f, Yellow, 14); CarModel.Text(b, "LIMBAH B3", P(0f, 0.285f, 0.5f), Vector3.right, Vector3.back, 0.022f, Black); return; }
            Cy(b, 0f, 0f, 0f, 0f, 0f, 0.62f, 0.19f, G(150, 154, 158, 0.4f), 12, 0.21f); Cy(b, 0f, 0f, 0.62f, 0f, 0f, 0.66f, 0.22f, G(60, 62, 66, 0.4f), 12);
        }
        static void SanitM(MB b) { Bx(b, 0f, 0f, 0.02f, 0.36f, 0.3f, 0.04f, SteelD); Cy(b, 0f, 0f, 0.04f, 0f, 0f, 1.15f, 0.025f, Chrome, 6); Bx(b, 0f, 0.03f, 1.25f, 0.14f, 0.1f, 0.24f, Plastic); Bx(b, 0f, 0.085f, 1.28f, 0.1f, 0.01f, 0.08f, G(60, 140, 220)); }
        static void WetM(MB b)
        {
            foreach (int s in new[] { -1, 1 }) { var m = b.m; b.m = m * Matrix4x4.TRS(P(0f, s * 0.12f, 0.33f), Quaternion.Euler(s * 18f, 0f, 0f), Vector3.one); Bx(b, 0f, 0f, 0f, 0.36f, 0.02f, 0.66f, Yellow); CarModel.Text(b, "AWAS", P(0f, s * 0.012f, 0.1f), Vector3.right * (s < 0 ? 1f : -1f), Vector3.back, 0.022f, Black); b.m = m; }
        }
        static void LinenM(MB b)
        {
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) { Cy(b, sx * 0.4f, sy * 0.25f, 0.95f, sx * 0.4f, sy * 0.25f, 0.06f, 0.015f, Chrome, 4); Wheel(b, sx * 0.4f, sy * 0.25f, 0.04f); }
            Bx(b, 0f, 0f, 0.55f, 0.8f, 0.5f, 0.75f, G(70, 110, 160)); Cloth(b, 0f, 0f, 0.7f, 0.42f, 0.98f, 0.06f, Sheet, 4, null, 0.2f);
        }
        static void CrashM(MB b)
        {
            Bx(b, 0f, 0f, 0.5f, 0.7f, 0.55f, 0.9f, RedC); for (int i = 0; i < 4; i++) { Bx(b, 0f, 0.278f, 0.22f + i * 0.2f, 0.62f, 0.01f, 0.015f, G(90, 14, 14)); Bx(b, 0f, 0.29f, 0.3f + i * 0.2f, 0.3f, 0.02f, 0.025f, Chrome); }
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) Wheel(b, sx * 0.3f, sy * 0.22f, 0.05f);
            Bx(b, 0f, 0f, 1.0f, 0.72f, 0.57f, 0.04f, G(60, 62, 66)); Bx(b, -0.1f, -0.05f, 1.12f, 0.36f, 0.28f, 0.2f, G(220, 200, 40)); Bx(b, -0.1f, 0.09f, 1.14f, 0.2f, 0.01f, 0.1f, G(10, 40, 20, 0.8f), LampMat);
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
        static void TvM(MB b) { Bx(b, 0f, 0.05f, 2.0f, 1.2f, 0.06f, 0.7f, Black); Bx(b, 0f, 0.085f, 2.0f, 1.12f, 0.005f, 0.62f, G(30, 40, 60, 0.9f), LampMat); CarModel.Text(b, "DARURAT", P(0f, 0.09f, 2.0f), Vector3.right, Vector3.back, 0.03f, G(255, 60, 50, 1f), LampMat); }
        static void BoardM(MB b) { Bx(b, 0f, 0.03f, 1.45f, 1.8f, 0.04f, 0.9f, G(240, 240, 236)); Bx(b, 0f, 0.05f, 1.45f, 1.84f, 0.02f, 0.94f, Chrome); CarModel.Text(b, "JADWAL JAGA", P(0f, 0.06f, 1.75f), Vector3.right, Vector3.back, 0.025f, G(30, 60, 150)); CarModel.Text(b, "KODE MERAH", P(0.2f, 0.06f, 1.3f), Vector3.right, Vector3.back, 0.034f, RedC); }
        static void XrayM(MB b) { Bx(b, 0f, 0.04f, 1.5f, 1.0f, 0.08f, 0.6f, Plastic); Bx(b, 0f, 0.082f, 1.5f, 0.9f, 0.005f, 0.5f, G(200, 220, 240, 0.9f), LampMat); Bl(b, 0f, 0.09f, 1.52f, 0.22f, 0.005f, 0.2f, G(60, 70, 80), 10); }
        static void ExtinguisherM(MB b) { Bx(b, 0f, 0.1f, 1.1f, 0.42f, 0.2f, 0.7f, RedC); Bx(b, 0f, 0.205f, 1.15f, 0.34f, 0.01f, 0.5f, G(200, 220, 230, 0.6f), LampMat); Cy(b, 0f, 0.1f, 0.85f, 0f, 0.1f, 1.3f, 0.08f, G(200, 20, 20), 8); }
        static void PosterM(MB b, int v)
        {
            Bx(b, 0f, 0.01f, 1.45f, 0.6f, 0.01f, 0.8f, v == 0 ? G(230, 240, 236) : G(240, 230, 200));
            CarModel.Text(b, v == 0 ? "CUCI" : "DILARANG", P(0f, 0.02f, 1.7f), Vector3.right, Vector3.back, 0.03f, v == 0 ? G(30, 120, 160) : RedC);
            CarModel.Text(b, v == 0 ? "TANGAN" : "MEROKOK", P(0f, 0.02f, 1.52f), Vector3.right, Vector3.back, 0.03f, v == 0 ? G(30, 120, 160) : RedC);
            Bl(b, 0f, 0.02f, 1.25f, 0.14f, 0.005f, 0.12f, v == 0 ? G(60, 170, 210) : RedC, 10);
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
