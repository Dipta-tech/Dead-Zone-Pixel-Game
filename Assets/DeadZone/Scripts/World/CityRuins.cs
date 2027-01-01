using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Model 3D reruntuhan kota (hanya hiasan, TANPA collider sehingga jalan & trotoar tetap bisa dilewati):
    // rangka beton lantai atas yang runtuh & hangus di atap gedung, gundukan puing di kaki fasad, dan pecahan dinding/pelat
    // beton yang jatuh ke trotoar lengkap dengan besi beton yang mencuat.
    public static partial class CampModel
    {
        static readonly Color RuinCon = G(132, 128, 120), RuinConD = G(96, 94, 90), RuinChar = G(36, 34, 32), RuinSoot = G(58, 54, 50), RuinBrick = G(124, 64, 46), RuinRebar = G(112, 66, 42, 0.6f);

        // rangka beton hangus: kolom patah dengan tinggi acak, sisa pelat lantai (sebagian menggantung miring), besi beton
        // mencuat dari ujung kolom, dan puing di lantai atap. Tapak ~3,4 x 2,4 di sekitar titik pusat, alasnya di h = 0.
        internal static Mesh RuinFloors(int v) => Get("RuinFloors" + v, b =>
        {
            var r = new System.Random(7919 * (v + 3));
            float F(float a, float c) => a + (float)r.NextDouble() * (c - a);
            float[] xs = { -1.5f, -0.5f, 0.5f, 1.5f }, ys = { -1.0f, 0.0f, 1.0f };
            var hgt = new float[4, 3];
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 3; j++)
                {
                    float h = r.NextDouble() < 0.2 ? F(0.15f, 0.4f) : F(0.7f, 2.3f); hgt[i, j] = h;
                    var col = Color.Lerp(RuinCon, RuinChar, Mathf.Clamp01(h / 2.3f) * 0.8f); // makin ke atas makin hangus
                    CarModel.Box(b, P(xs[i], ys[j], h * 0.5f), new Vector3(0.24f, 0.24f, h), col);
                    CarModel.Box(b, P(xs[i], ys[j], h - 0.04f), new Vector3(0.27f, 0.27f, 0.09f), Mul(col, 0.8f)); // ujung patah
                    int nr = r.Next(1, 4);
                    for (int k = 0; k < nr; k++)
                    {   // besi beton bengkok mencuat dari patahan
                        Vector3 a = P(xs[i] + F(-0.08f, 0.08f), ys[j] + F(-0.08f, 0.08f), h - 0.02f), m = a + new Vector3(F(-0.1f, 0.1f), F(-0.1f, 0.1f), -F(0.2f, 0.38f)), e = m + new Vector3(F(-0.22f, 0.22f), F(-0.22f, 0.22f), -F(0.05f, 0.2f));
                        CampModel.Tube(b, a, m, 0.016f, RuinRebar, 5); CampModel.Tube(b, m, e, 0.016f, RuinRebar, 5);
                    }
                }
            // sisa pelat lantai 2 di h 1,1: hanya petak yang keempat kolomnya masih cukup tinggi; sebagian lain runtuh miring
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 2; j++)
                {
                    float lo = Mathf.Min(Mathf.Min(hgt[i, j], hgt[i + 1, j]), Mathf.Min(hgt[i, j + 1], hgt[i + 1, j + 1]));
                    Vector3 c = P((xs[i] + xs[i + 1]) * 0.5f, (ys[j] + ys[j + 1]) * 0.5f, 1.1f);
                    if (lo > 1.15f) { CarModel.Box(b, c, new Vector3(1.04f, 1.04f, 0.13f), RuinSoot); CarModel.Box(b, c + new Vector3(0, 0, 0.08f), new Vector3(0.98f, 0.98f, 0.03f), RuinConD); }
                    else if (r.NextDouble() < 0.55)
                    {   // pelat patah: satu sisi masih menggantung di kolom, sisi lain jatuh ke lantai atap
                        float side = r.NextDouble() < 0.5 ? -1f : 1f;
                        b.m = Matrix4x4.TRS(c + new Vector3(side * 0.5f, 0, 0.55f), Quaternion.Euler(0, side * F(28f, 40f), F(-8f, 8f)), Vector3.one);
                        CarModel.Box(b, new Vector3(-side * 0.5f, 0, 0), new Vector3(1.0f, 0.95f, 0.12f), Color.Lerp(RuinSoot, RuinCon, 0.4f));
                        b.m = Matrix4x4.identity;
                    }
                }
            // puing di lantai atap
            for (int k = 0; k < 16; k++)
            {
                float s = F(0.1f, 0.34f);
                b.m = Matrix4x4.TRS(P(F(-1.6f, 1.6f), F(-1.1f, 1.1f), s * 0.35f), Quaternion.Euler(F(-30f, 30f), F(-30f, 30f), F(0f, 360f)), Vector3.one);
                CarModel.Box(b, Vector3.zero, new Vector3(s, s * F(0.6f, 1.1f), s * F(0.4f, 0.8f)), k % 4 == 0 ? RuinChar : k % 3 == 0 ? RuinBrick : RuinCon);
                b.m = Matrix4x4.identity;
            }
        });

        // gundukan puing di kaki fasad: bongkahan beton, bata, pecahan hangus & besi beton, setinggi < 0,45
        internal static Mesh RuinRubble(int v) => Get("RuinRubble" + v, b =>
        {
            var r = new System.Random(4513 * (v + 5));
            float F(float a, float c) => a + (float)r.NextDouble() * (c - a);
            CarModel.Box(b, P(0, 0, 0.05f), new Vector3(1.7f, 0.8f, 0.1f), Mul(RuinConD, 0.85f), 0f, 0.8f); // alas debu
            CarModel.Box(b, P(F(-0.3f, 0.3f), 0, 0.14f), new Vector3(1.1f, 0.55f, 0.1f), RuinConD, 0f, 0.7f);
            for (int k = 0; k < 18; k++)
            {
                float s = F(0.12f, 0.42f), x = F(-0.8f, 0.8f), y = F(-0.34f, 0.34f), h = 0.1f + (1f - Mathf.Abs(x) / 0.9f) * 0.16f;
                b.m = Matrix4x4.TRS(P(x, y, h + s * 0.2f), Quaternion.Euler(F(-35f, 35f), F(-35f, 35f), F(0f, 360f)), Vector3.one);
                var col = k % 5 == 0 ? RuinChar : k % 3 == 0 ? RuinBrick : k % 2 == 0 ? RuinCon : RuinConD;
                CarModel.Box(b, Vector3.zero, new Vector3(s, s * F(0.55f, 1f), s * F(0.35f, 0.7f)), col);
                b.m = Matrix4x4.identity;
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 a = P(F(-0.6f, 0.6f), F(-0.25f, 0.25f), 0.15f), e = a + new Vector3(F(-0.35f, 0.35f), F(-0.2f, 0.2f), -F(0.12f, 0.3f));
                CampModel.Tube(b, a, e, 0.015f, RuinRebar, 5);
            }
        });

        // pecahan dinding/pelat beton yang jatuh dari gedung ke trotoar: miring bertumpu pada puing, besi beton mencuat di tepi patahnya
        internal static Mesh RuinSlab(int v) => Get("RuinSlab" + v, b =>
        {
            var r = new System.Random(2671 * (v + 7));
            float F(float a, float c) => a + (float)r.NextDouble() * (c - a);
            b.m = Matrix4x4.TRS(P(0, 0, 0.2f), Quaternion.Euler(F(10f, 16f), F(-6f, 6f), 0), Vector3.one);
            CarModel.Box(b, Vector3.zero, new Vector3(1.6f, 0.8f, 0.13f), RuinCon);
            CarModel.Box(b, new Vector3(0, 0, -0.07f), new Vector3(1.5f, 0.72f, 0.02f), Color.Lerp(RuinCon, RuinSoot, 0.5f)); // sisi atas kotor jelaga
            CarModel.Box(b, new Vector3(-0.35f, 0.05f, -0.075f), new Vector3(0.42f, 0.36f, 0.02f), RuinChar); // bekas jendela hangus
            for (int k = 0; k < 5; k++)
            {
                Vector3 a = new Vector3(0.8f, F(-0.35f, 0.35f), 0f), e = a + new Vector3(F(0.15f, 0.32f), F(-0.08f, 0.08f), F(-0.12f, 0.05f));
                CampModel.Tube(b, a, e, 0.016f, RuinRebar, 5);
            }
            b.m = Matrix4x4.identity;
            for (int k = 0; k < 7; k++)
            {
                float s = F(0.1f, 0.26f);
                b.m = Matrix4x4.TRS(P(F(-0.9f, 1.0f), F(-0.5f, 0.5f), s * 0.3f), Quaternion.Euler(F(-30f, 30f), F(-30f, 30f), F(0f, 360f)), Vector3.one);
                CarModel.Box(b, Vector3.zero, new Vector3(s, s, s * 0.6f), k % 2 == 0 ? RuinConD : RuinBrick);
                b.m = Matrix4x4.identity;
            }
        });

        internal static Transform PutRuin(Transform root, string name, Mesh me, Vector3 pos, float rot)
        {
            var t = Put(root, name, me, pos, rot); t.position = pos; return t;
        }
    }

    public static partial class CityBuilder
    {
        // 0 = biasa, 1 = calon gedung terbakar, 2 = lantai atas runtuh (rangka beton hangus menggantikan benda atap depan)
        static int RuinOf(Block b, int seed, float cy)
        {
            float f = Hf(b.x0, b.yf, seed + 91);
            float yTop = b.yf + b.L * cy, yMid = b.yf + Mathf.Min(b.depth, b.kMin);
            bool fits = b.w >= 4 && yMid - yTop >= 2.9f;
            if (fits && f < 0.2f) return 2;
            if (f < 0.5f) return 1;
            return 0;
        }

        // Hiasan kota hancur di atas gedung 3D: api & asap tebal di atap (dibatasi jumlahnya & dijaga jaraknya supaya ringan),
        // jelaga hitam di fasad gedung terbakar, rangka lantai atas yang runtuh, dan puing + pecahan beton di trotoar kaki fasad.
        // Semua tanpa collider: jalur jalan & trotoar tetap bebas dilewati.
        static void Ruins(Transform parent, List<Block> blocks, int seed, Vector3 U, Vector3 into, float cy, float sz)
        {
            var root = new GameObject("CityRuins").transform; root.SetParent(parent, false);
            var fires = new List<Vector2>(); var soot = Art.Frame("glow", 0); var face = Quaternion.LookRotation(into, U);
            bool Spaced(Vector2 p, float d) { foreach (var q in fires) if ((q - p).sqrMagnitude < d * d) return false; return true; }
            bool Near(Vector2 p) => p.x > -6f && p.y > -6f && p.x < W + 6f && p.y < H + 6f;
            int rubble = 0;

            foreach (var b in blocks)
            {
                int kind = RuinOf(b, seed, cy);
                float xa = b.x0, xb = b.x0 + b.w, yTop = b.yf + b.L * cy, yMid = b.yf + Mathf.Min(b.depth, b.kMin), Ht = b.L * sz;
                Vector2 mid = new Vector2((xa + xb) * 0.5f, (yTop + yMid) * 0.5f);
                bool front = b.yf > -M && Floor(b.x0 + b.w / 2, b.yf - 1); // fasadnya menghadap jalan/trotoar

                if (kind == 2)
                {   // rangka lantai atas runtuh, kadang masih berasap tipis
                    CampModel.PutRuin(root, "RuinFloors", CampModel.RuinFloors(Hs(b.x0, b.yf, seed + 92) % 4), new Vector3(mid.x, mid.y, -Ht), Hs(b.x0, b.yf, seed + 93) % 2 == 0 ? 0f : 180f);
                    if (Near(mid) && Hf(b.x0, b.yf, seed + 94) < 0.45f && fires.Count < 16 && Spaced(mid, 8f)) { Fire.Create(root, mid + new Vector2(0.4f, 0.2f), 0.45f, true, false, Ht + 0.3f); fires.Add(mid); }
                }
                else if (kind == 1 && Near(mid) && fires.Count < 11 && yMid - yTop > 1.2f && Spaced(mid, 10f))
                {   // atap terbakar hebat + asap tebal membubung
                    float s = 0.95f + 0.6f * Hf(b.x0, b.yf, seed + 95);
                    Vector2 at = new Vector2(Mathf.Lerp(xa + 1f, xb - 1f, Hf(b.x0, b.yf, seed + 96)), Mathf.Lerp(yTop + 0.5f, yMid - 0.5f, 0.4f));
                    Fire.Create(root, at, s, true, false, Ht + 0.05f);
                    if (b.w >= 6) Fire.Create(root, at + new Vector2(at.x < mid.x ? 1.6f : -1.6f, 0.3f), s * 0.6f, true, false, Ht + 0.05f);
                    fires.Add(mid);
                    if (front)
                    {   // jelaga hitam di fasad, dari jendela atas ke atap
                        int n = 1 + b.w / 3;
                        for (int i = 0; i < n; i++)
                        {
                            float x = Mathf.Lerp(xa + 0.6f, xb - 0.6f, (i + 0.5f) / n) + (Hf(b.x0 + i, b.yf, seed + 97) - 0.5f) * 0.6f, h = Mathf.Max(0.8f, b.L * (0.55f + 0.3f * Hf(b.x0 + i, b.yf, seed + 98)));
                            var sr = Art.MakeSprite("Soot", root, soot, Order.Wall + 3, Art.Unlit);
                            sr.transform.position = new Vector3(x, b.yf, 0f) + U * h - into * 0.03f;
                            sr.transform.rotation = face;
                            sr.transform.localScale = new Vector3(1.7f + Hf(i, b.yf, seed + 99), 2.6f, 1f);
                            sr.color = new Color(0.02f, 0.02f, 0.02f, 0.62f);
                        }
                    }
                }

                // puing di trotoar kaki fasad (lebih banyak di depan gedung terbakar / runtuh)
                if (!front || rubble > 90) continue;
                bool slab = false;
                for (int i = 1; i < b.w - 1; i += 3)
                {
                    int x = b.x0 + i, y = b.yf - 1;
                    if (!Side(x, y) || !InG(x, y) || lv.At(x, y) != '.' || NearDoor(x, y, 2)) continue;
                    if (Hf(x, y, seed + 101) > (kind > 0 ? 0.75f : 0.3f)) continue;
                    bool big = kind > 0 && !slab && Hf(x, y, seed + 102) < 0.5f;
                    var p = new Vector3(x + 0.5f, b.yf - 0.5f, 0f); float rot = (Hf(x, y, seed + 103) - 0.5f) * 24f;
                    CampModel.PutRuin(root, big ? "RuinSlab" : "Rubble", big ? CampModel.RuinSlab(Hs(x, y, seed + 104) % 3) : CampModel.RuinRubble(Hs(x, y, seed + 104) % 4), p, rot);
                    slab |= big; rubble++;
                }
            }
            root.gameObject.AddComponent<Only3D>();
        }
    }

    // Prop jalanan kota yang dulu sprite datar (tampak gepeng di kamera 3D miring), kini model mesh sungguhan:
    // tank tempur rusak (model tank pos militer, versi hangus), gundukan puing beton, kontainer sampah, bangkai helikopter.
    public static partial class CampModel
    {
        static readonly Dictionary<string, Mesh> charred = new Dictionary<string, Mesh>();
        // salinan mesh yang terbakar: cat gosong kehitaman berbercak, karat di sana-sini; kanal alfa (jenis bahan) tetap
        static Mesh Charred(Mesh src, int seed)
        {
            string key = src.name + "_burnt";
            if (charred.TryGetValue(key, out var m) && m) return m;
            m = UnityEngine.Object.Instantiate(src); m.name = key;
            var cols = new List<Color>(); src.GetColors(cols); var vs = new List<Vector3>(); src.GetVertices(vs);
            var soot = new Color(0.07f, 0.064f, 0.058f); var rust = new Color(0.34f, 0.16f, 0.075f);
            for (int i = 0; i < cols.Count; i++)
            {
                var q = vs[i]; float n = Mathf.PerlinNoise(q.x * 1.6f + seed, q.y * 1.6f - q.z * 0.9f), n2 = Mathf.PerlinNoise(q.x * 4.9f - seed, q.y * 4.3f + q.z * 3.1f);
                var c = cols[i]; var o = Color.Lerp(c, soot, 0.68f + 0.27f * n);
                o = Color.Lerp(o, rust, Mathf.Clamp01((n2 - 0.6f) * 3f) * 0.55f); o.a = c.a; cols[i] = o;
            }
            m.SetColors(cols); return charred[key] = m;
        }

        // tank tempur rusak di jalan (skala 0.68 dari tank pos militer), kubah berputar ke arah acak, sebagian hangus terbakar
        internal static Transform CityTank(Transform root, Vector2 pos, float rot, bool burnt, int seed)
        {
            const float K = 0.68f; int id = 2 + (seed & 1);
            Mesh hull = TankHull(id), tur = TankTurret(id), gun = TankGun();
            if (burnt) { hull = Charred(hull, 3 + seed); tur = Charred(tur, 5 + seed); gun = Charred(gun, 7 + seed); }
            var t = Put(root, "MilitaryTank", hull, pos, rot); t.localScale = Vector3.one * K;
            Solid(t, new Vector2(TankL - 0.3f, TankW - 0.35f), Layers.Wall);
            ShadowKit.Rect(t, new Rect(pos.x - 2.8f, pos.y - 1.3f, 5.6f, 2.6f));
            var tr = new GameObject("Turret").transform; tr.SetParent(t, false); tr.localPosition = TurretAt;
            tr.localRotation = Quaternion.Euler(0f, 0f, (seed * 73 % 110) - 55f);
            CarModel.Part(tr, "model", tur, CarModel.Mat, Order.Wall + 2); CarModel.Part(tr, "shadow", tur, CarModel.ShadowMat, Order.Blood + 1);
            var g = new GameObject("Gun").transform; g.SetParent(tr, false);
            if (burnt) { g.localPosition = new Vector3(1.2f, 0f, -GunH); g.localRotation = Quaternion.Euler(0f, -7f, 0f); g.localPosition -= g.localRotation * new Vector3(1.2f, 0f, -GunH); } // laras terkulai
            CarModel.Part(g, "model", gun, CarModel.Mat, Order.Wall + 2); CarModel.Part(g, "shadow", gun, CarModel.ShadowMat, Order.Blood + 1);
            return t;
        }

        // gundukan puing beton menggantikan sprite "rubble" (dengan collider seperti dulu)
        internal static Transform CityRubble(Transform root, Vector2 pos, float rot, int seed)
        {
            var t = Put(root, "Rubble", RuinRubble(seed & 3), pos, rot); t.localScale = new Vector3(1.05f, 1.45f, 1.5f);
            Solid(t, new Vector2(1.5f, 0.8f), Layers.Wall);
            var t2 = Put(root, "Rubble", RuinRubble((seed + 1) & 3), pos + (Vector2)(Quaternion.Euler(0, 0, rot) * new Vector3(0.2f, 0.35f)), rot + 90f); t2.localScale = new Vector3(0.7f, 0.9f, 1.1f);
            return t;
        }

        // kontainer sampah beroda: bak baja hijau tua berusuk, tutup plastik (satu terbuka), kantong sampah meluber, karat
        static Mesh Dumpster() => Get("CityDumpster", b =>
        {
            var body = G(46, 82, 58, 0.6f); var bodyD = G(30, 54, 38, 0.6f); var lid = G(26, 30, 28, 0.9f); var steel = G(120, 124, 126, 0.4f); var bag = G(22, 24, 26, 0.85f);
            int t0 = b.t.Count;
            CarModel.Box(b, P(0f, 0f, 0.58f), new Vector3(1.36f, 0.82f, 0.9f), body, 0f, 0.9f);                      // bak (sedikit meruncing ke bawah)
            for (int i = 0; i < 5; i++) CarModel.Box(b, P(-0.56f + i * 0.28f, 0f, 0.58f), new Vector3(0.05f, 0.86f, 0.84f), bodyD); // rusuk penguat
            CarModel.Box(b, P(0f, 0f, 1.04f), new Vector3(1.42f, 0.88f, 0.05f), bodyD);                               // bibir atas
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * 0.74f, 0f, 0.78f), new Vector3(0.06f, 0.5f, 0.08f), steel); // pegangan angkat
            foreach (int sx in new[] { -1, 1 }) foreach (int sy in new[] { -1, 1 }) CarModel.Cyl(b, P(sx * 0.56f, sy * 0.3f - 0.02f, 0.07f), P(sx * 0.56f, sy * 0.3f + 0.02f, 0.07f), 0.07f, 0.07f, G(20, 20, 22), 10);
            Worn(b, 17, body, bodyD);
            CarModel.Box(b, P(-0.35f, 0.02f, 1.1f), new Vector3(0.7f, 0.86f, 0.05f), lid, 0f);                       // tutup tertutup
            b.m = Matrix4x4.TRS(P(0f, 0.43f, 1.08f), Quaternion.Euler(112f, 0f, 0f), Vector3.one); CarModel.Box(b, new Vector3(0.35f, -0.43f, 0f), new Vector3(0.68f, 0.86f, 0.05f), lid); b.m = Matrix4x4.identity; // tutup terbuka, bersandar ke belakang (engsel di sisi belakang)
            CarModel.Ball(b, P(0.33f, 0.02f, 1.08f), new Vector3(0.3f, 0.3f, 0.18f), bag, 0f, 10); CarModel.Ball(b, P(0.5f, 0.2f, 1.15f), new Vector3(0.18f, 0.16f, 0.13f), G(40, 52, 70, 0.85f), 0f, 8);
            CarModel.Ball(b, P(0.95f, 0.36f, 0.16f), new Vector3(0.24f, 0.2f, 0.16f), bag, 0f, 10); CarModel.Ball(b, P(0.78f, 0.62f, 0.12f), new Vector3(0.16f, 0.15f, 0.12f), G(210, 206, 196, 0.85f), 0f, 8); // kantong jatuh di aspal
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(0.6f + (i % 3) * 0.22f, 0.55f + (i / 3) * 0.16f, 0.01f), new Vector3(0.12f, 0.08f, 0.01f), G(170 + i * 10, 160, 140));
        });
        internal static Transform CityDumpster(Transform root, Vector2 pos, float rot)
        {
            // tanpa penghalang cahaya: kontainer lebih rendah dari senter, sorot lewat di atasnya (dulu bayangannya membelah sorot jadi dua)
            var t = Put(root, "Dumpster", Dumpster(), pos, rot); Solid(t, new Vector2(1.4f, 0.85f), Layers.Wall);
            return t;
        }

        // helikopter jatuh di ruas jalan: badan rebah miring dengan ekor patah di belakangnya, satu bilah rotor terkulai
        internal static Transform CityHeli(Transform root, Vector2 c, float rot)
        {
            if (!wreckMat)
            {
                wreckMat = new Material(Resources.Load<Shader>("Shaders/DZHeli")) { name = "HeliWreck" }; wreckMat.SetTexture("_SideTex", Resources.Load<Texture2D>("Art/v3/heli/heli_side"));
                wreckMat.SetTexture("_TopTex", Resources.Load<Texture2D>("Art/v3/heli/heli_top")); wreckMat.SetTexture("_NoiseTex", CarModel.Noise); wreckMat.SetFloat("_Burn", 1f);
            }
            const float K = 0.7f;
            var root2 = new GameObject("CrashedHeli").transform; root2.SetParent(root, false); root2.position = c; root2.rotation = Quaternion.Euler(0, 0, rot); root2.localScale = Vector3.one * K;
            void Piece(string n, Mesh me, Material m, Vector3 local, Quaternion q)
            {
                var go = new GameObject(n).transform; go.SetParent(root2, false); go.localPosition = new Vector3(local.x, local.y, 0f);
                var body = CarModel.Part(go, "model", me, m, Order.Wall + 1); body.localPosition = new Vector3(0, 0, local.z); body.localRotation = q;
                var bd = me.bounds; me.bounds = new Bounds(bd.center, Vector3.Max(bd.size, Vector3.one * 12f));
                var sh = CarModel.Part(go, "shadow", me, CarModel.ShadowMat, Order.CharShadow); sh.localPosition = body.localPosition; sh.localRotation = q;
            }
            Piece("HeliWreck", HeliPart(0), wreckMat, new Vector3(0.9f, 0f, -0.22f), Quaternion.Euler(30f, 4f, 0f));
            Piece("HeliTail", HeliPart(1), wreckMat, new Vector3(1.4f, 0.55f, 0.9f), Quaternion.Euler(0f, 0f, 14f) * Quaternion.Euler(-30f, 7f, 0f));
            var hub = Quaternion.Euler(30f, 4f, 0f) * new Vector3(0.05f, 0f, -2.5f);
            Piece("RotorBlade", Blade(0), CarModel.Mat, new Vector3(0.9f + hub.x, hub.y, -0.22f + hub.z), Quaternion.Euler(0, 0, 150f));
            Piece("RotorBlade", Blade(2), CarModel.Mat, new Vector3(-3.1f, 2.2f, 0.08f), Quaternion.Euler(0, 0, 200f)); // bilah patah tergeletak di aspal
            var col = new GameObject("HeliCollider").transform; col.SetParent(root2, false); col.localPosition = new Vector3(0.9f, 0f, 0f); Solid(col, new Vector2(5.2f, 2.1f), Layers.Wall);
            ShadowKit.Rect(col, new Rect(c.x - 2.2f, c.y - 0.8f, 4.4f, 1.6f));
            return root2;
        }
    }

    // hiasan 3D (model mesh) hanya tampil di kamera 3D miring; di tampilan 2D lama disembunyikan
    public class Only3D : MonoBehaviour
    {
        Renderer[] rs; Renderer flat; bool on = true, bound;
        // model 3D tertentu + gambar datar penggantinya (tampil bergantian)
        public void Bind(Renderer r3, Renderer flat2D) { rs = new[] { r3 }; flat = flat2D; bound = true; on = !View.On; Sync(); }
        void Start() { if (!bound) rs = GetComponentsInChildren<MeshRenderer>(true); Sync(); }
        void LateUpdate() { if (on != View.On) Sync(); }
        void Sync() { on = View.On; if (rs != null) foreach (var r in rs) if (r) r.enabled = on; if (flat) flat.enabled = !on; }
    }
}
