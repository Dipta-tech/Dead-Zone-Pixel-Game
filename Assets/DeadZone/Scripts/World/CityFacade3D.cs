using System.Collections.Generic;
using UnityEngine;
using HMB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Fasad gedung 3D sungguhan untuk lantai atas toko (lantai dasar tetap gambar toko aslinya: papan nama, etalase, pintu):
    // dinding bertebal dengan pilaster di tepi, jendela yang menjorok ke dalam lengkap dengan kusen, ambang & lintel,
    // kaca gelap / pecah / ditutup papan / menyala hangat, balkon berlantai beton dengan pagar besi, unit AC, talang air,
    // list tiap lantai, cornice & parapet di puncak, dan papan nama vertikal menyala. Semua satu mesh (ringan) dengan
    // bahan mobil (DZCar) yang diterangi lampu 2D & senter, plus lubang tembus pandang di depan pemain.
    // Ruang lokal: x = sepanjang jalan, y = naik di bidang fasad (U), z = keluar dari gedung mendatar (ke arah jalan).
    public static partial class CityBuilder
    {
        public const float GroundCut = 2.0f; // tinggi lantai dasar yang tetap memakai gambar toko

        static Color Cf(int r, int g, int b, float m = 0.9f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static readonly Color[] WallPal = { Cf(176, 160, 128), Cf(142, 140, 134), Cf(132, 72, 54), Cf(104, 62, 48), Cf(146, 154, 132), Cf(190, 180, 156), Cf(120, 112, 100), Cf(160, 128, 100) };
        static readonly Dictionary<string, string> SignOf = new Dictionary<string, string> {
            { "hotel", "HOTEL" }, { "bank", "BANK" }, { "bioskop", "BIOSKOP" }, { "klinik", "KLINIK" }, { "apotek", "APOTEK" }, { "kantor", "KANTOR" },
            { "apart", "APARTEMEN" }, { "kopi", "KOPI" }, { "laundry", "LAUNDRY" }, { "mart", "MART" }, { "cukur", "CUKUR" }, { "roti", "ROTI" },
            { "ramen", "RAMEN" }, { "arcade", "ARCADE" }, { "senjata", "SENJATA" }, { "mini", "MINI MART" } };
        static readonly Color[] NeonPal = { Cf(255, 70, 60, 1f), Cf(255, 190, 80, 1f), Cf(80, 220, 255, 1f), Cf(255, 90, 200, 1f), Cf(120, 255, 130, 1f) };

        // titik: ruang lokal -> dunia (non-ortogonal: y mengikuti bidang fasad, z mendatar keluar)
        static Matrix4x4 FacadeFrame(float x0, float yf, Vector3 U)
            => new Matrix4x4(new Vector4(1, 0, 0, 0), new Vector4(U.x, U.y, U.z, 0), new Vector4(0, -1, 0, 0), new Vector4(x0, yf, 0, 1));

        static void FBox(HMB b, float x0, float y0, float z0, float x1, float y1, float z1, Color c, float mat = 0f)
            => CarModel.Box(b, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0)), c, mat);

        // satu fasad: lebar W, dari ketinggian y0 (atas lantai dasar) sampai y1 (puncak dinding)
        static void Facade3D(HMB b, Block blk, Vector3 U, int seed, float y0, float y1)
        {
            float W = blk.w; var r = new System.Random(Hs(blk.x0, blk.yf, seed + 301));
            float F() => (float)r.NextDouble();
            string nm = blk.shop != null ? blk.shop.name : "";
            bool burnt = nm == "hangus";
            Color wall = burnt ? Cf(52, 48, 44) : WallPal[r.Next(WallPal.Length)], trim = Color.Lerp(wall, Cf(214, 208, 192), 0.45f), shade = Color.Lerp(wall, Cf(30, 28, 26), 0.35f);
            trim.a = wall.a = shade.a = 0.9f;
            Color glass = Cf(24, 30, 38, 0.18f), metal = Cf(40, 42, 46, 0.3f), wood = Cf(118, 82, 50, 0.9f), lit = Cf(255, 194, 118, 1f);
            b.m = FacadeFrame(blk.x0, blk.yf, U);

            float H = y1 - y0; int floors = Mathf.Max(1, Mathf.RoundToInt(H / 1.55f)); float fh = H / floors;
            int bays = Mathf.Max(1, Mathf.RoundToInt(W / 1.7f)); float bw = W / bays;
            const float D = 0.09f; // tebal dinding depan

            // list pemisah dengan lantai dasar (menutup sambungan gambar toko) + pilaster di kedua tepi
            FBox(b, -0.06f, y0 - 0.1f, 0f, W + 0.06f, y0 + 0.1f, 0.2f, trim);
            FBox(b, 0f, y0, 0f, 0.18f, y1 + 0.32f, 0.15f, trim); FBox(b, W - 0.18f, y0, 0f, W, y1 + 0.32f, 0.15f, trim);

            int sign = SignOf.ContainsKey(nm) && floors >= 1 && H >= 1.3f ? r.Next(bays) : -1;
            for (int f = 0; f < floors; f++)
            {
                float yb = y0 + f * fh, yt = yb + fh;
                if (f > 0) FBox(b, 0.1f, yb - 0.045f, 0f, W - 0.1f, yb + 0.045f, 0.14f, trim); // list lantai
                for (int i = 0; i < bays; i++)
                {
                    float xa = i * bw, xb = xa + bw, cx = (xa + xb) * 0.5f;
                    bool balcony = !burnt && bw >= 1.3f && F() < 0.32f, signBay = i == sign;
                    float ww = Mathf.Min(0.86f, bw * 0.5f), wh = balcony ? fh * 0.74f : Mathf.Min(1.0f, fh * 0.6f);
                    float wy0 = balcony ? yb + 0.06f : yb + fh * 0.24f, wy1 = wy0 + wh, wx0 = cx - ww * 0.5f, wx1 = cx + ww * 0.5f;
                    if (signBay) { wx0 = cx - 0.12f; wx1 = cx + 0.12f; } // tempat papan nama: jendela sempit
                    // dinding di sekeliling bukaan jendela
                    FBox(b, xa, yb, 0f, xb, wy0, D, wall); FBox(b, xa, wy1, 0f, xb, yt, D, wall);
                    FBox(b, xa, wy0, 0f, wx0, wy1, D, wall); FBox(b, wx1, wy0, 0f, xb, wy1, D, wall);
                    // ruang dalam yang gelap & kaca di belakang bukaan (menjorok)
                    float kind = F();
                    var g = burnt ? Cf(14, 12, 12, 0.6f) : kind < 0.12f ? lit : glass;
                    FBox(b, wx0, wy0, -0.06f, wx1, wy1, -0.02f, g, kind < 0.12f && !burnt ? 3f : 0f);
                    if (!burnt && kind >= 0.12f && kind < 0.4f) FBox(b, wx0 + 0.02f, wy0 + 0.02f, -0.02f, cx - 0.02f, wy1 - 0.04f, 0.0f, Cf(120 + r.Next(80), 90 + r.Next(60), 80 + r.Next(40))); // gorden
                    // kusen
                    float k = 0.045f;
                    FBox(b, wx0 - k, wy0, 0.0f, wx0, wy1, D + 0.03f, trim); FBox(b, wx1, wy0, 0.0f, wx1 + k, wy1, D + 0.03f, trim);
                    FBox(b, wx0 - k, wy1, 0.0f, wx1 + k, wy1 + k, D + 0.03f, trim);
                    if (!balcony) FBox(b, cx - 0.015f, wy0, -0.02f, cx + 0.015f, wy1, 0.02f, trim);                // tiang tengah kusen
                    FBox(b, wx0, (wy0 + wy1) * 0.5f - 0.015f, -0.02f, wx1, (wy0 + wy1) * 0.5f + 0.015f, 0.02f, trim);
                    FBox(b, wx0 - 0.08f, wy1 + k, 0f, wx1 + 0.08f, wy1 + k + 0.07f, D + 0.06f, shade);            // lintel
                    if (!balcony) FBox(b, wx0 - 0.08f, wy0 - 0.06f, 0f, wx1 + 0.08f, wy0, 0.2f, trim);             // ambang menjorok
                    // kaca pecah / ditutup papan
                    float dmg = F();
                    if (dmg < 0.25f && !burnt) for (int s = 0; s < 3; s++) { float sx = Mathf.Lerp(wx0, wx1 - 0.1f, F()), sy = Mathf.Lerp(wy0, wy1 - 0.12f, F()); FBox(b, sx, sy, -0.015f, sx + 0.05f + 0.08f * F(), sy + 0.06f + 0.1f * F(), -0.005f, Cf(170, 190, 210, 0.15f)); }
                    else if (dmg < 0.38f || (burnt && dmg < 0.6f))
                    {   // papan kayu dipaku miring
                        var m0 = b.m;
                        for (int p = 0; p < 3; p++)
                        {
                            float py = Mathf.Lerp(wy0 + 0.12f, wy1 - 0.12f, p / 2f), ang = (p - 1) * 14f + (F() - 0.5f) * 10f;
                            b.m = m0 * Matrix4x4.TRS(new Vector3(cx, py, D + 0.045f), Quaternion.Euler(0, 0, ang), Vector3.one);
                            CarModel.Box(b, Vector3.zero, new Vector3(ww + 0.18f, 0.1f, 0.025f), Mul(wood, 0.8f + 0.3f * F()));
                        }
                        b.m = m0;
                    }
                    // balkon: lantai beton menjorok + pagar besi + pot tanaman / jemuran
                    if (balcony)
                    {
                        float bx0 = cx - bw * 0.42f, bx1 = cx + bw * 0.42f, depth = 0.5f;
                        FBox(b, bx0, yb - 0.02f, 0f, bx1, yb + 0.05f, depth, shade);
                        FBox(b, bx0, yb - 0.06f, depth - 0.04f, bx1, yb + 0.05f, depth, trim);
                        float rh = 0.42f;
                        for (float x = bx0 + 0.03f; x <= bx1 - 0.02f; x += 0.11f) FBox(b, x - 0.012f, yb + 0.05f, depth - 0.04f, x + 0.012f, yb + rh, depth - 0.016f, metal);
                        FBox(b, bx0, yb + rh, depth - 0.05f, bx1, yb + rh + 0.035f, depth, metal);
                        for (int s = 0; s < 2; s++) { float x = s == 0 ? bx0 : bx1 - 0.03f; FBox(b, x, yb + 0.05f, D, x + 0.03f, yb + rh + 0.03f, depth, metal); FBox(b, x, yb + rh, D, x + 0.03f, yb + rh + 0.035f, depth, metal); }
                        if (F() < 0.5f) { var pc = new Vector3(bx0 + 0.15f, yb + 0.12f, depth * 0.5f); b.Ball(pc + new Vector3(0, 0.14f, 0), new Vector3(0.12f, 0.12f, 0.12f), Cf(60, 96, 48, 0.9f), 8); FBox(b, pc.x - 0.07f, yb + 0.05f, pc.z - 0.07f, pc.x + 0.07f, yb + 0.16f, pc.z + 0.07f, Cf(150, 80, 50)); }
                        else FBox(b, bx0 + 0.1f, yb + 0.12f, depth - 0.06f, bx0 + 0.45f, yb + rh - 0.02f, depth - 0.045f, Cf(80 + r.Next(150), 80 + r.Next(100), 80 + r.Next(120))); // kain dijemur
                    }
                    else if (!signBay && F() < 0.2f)
                    {   // unit AC di bawah jendela
                        float ax = Mathf.Clamp(cx + ww * 0.4f, xa + 0.25f, xb - 0.25f), ay = wy0 - 0.38f;
                        FBox(b, ax - 0.2f, ay, D, ax + 0.2f, ay + 0.28f, D + 0.26f, Cf(196, 194, 184, 0.7f));
                        CarModel.Cyl(b, new Vector3(ax, ay + 0.14f, D + 0.26f), new Vector3(ax, ay + 0.14f, D + 0.27f), 0.1f, 0.1f, Cf(40, 40, 42, 0.5f), 10);
                        FBox(b, ax - 0.16f, ay - 0.04f, D + 0.04f, ax - 0.13f, ay, D + 0.2f, metal); FBox(b, ax + 0.13f, ay - 0.04f, D + 0.04f, ax + 0.16f, ay, D + 0.2f, metal);
                    }
                }
            }

            // cornice & parapet di puncak
            FBox(b, -0.08f, y1 - 0.12f, 0f, W + 0.08f, y1 + 0.02f, 0.26f, trim);
            FBox(b, -0.04f, y1 + 0.02f, 0f, W + 0.04f, y1 + 0.3f, 0.1f, wall);
            FBox(b, -0.06f, y1 + 0.3f, -0.02f, W + 0.06f, y1 + 0.36f, 0.14f, trim);
            // talang air di satu sisi
            float px = r.NextDouble() < 0.5 ? 0.28f : W - 0.28f;
            CarModel.Cyl(b, new Vector3(px, y0 - 0.05f, 0.17f), new Vector3(px, y1 + 0.1f, 0.17f), 0.035f, 0.035f, burnt ? Cf(30, 30, 30, 0.4f) : Cf(110, 78, 60, 0.6f), 8);
            for (float y = y0 + 0.4f; y < y1; y += 0.9f) FBox(b, px - 0.05f, y, D, px + 0.05f, y + 0.04f, 0.2f, metal);
            // papan nama vertikal menyala
            if (sign >= 0)
            {
                string txt = SignOf[nm]; float cx = (sign + 0.5f) * bw, px2 = 0.048f, lh = 6f * px2; int n = txt.Length;
                float top = y1 - 0.25f, h = Mathf.Min(n * lh + 0.2f, H - 0.4f), bot = top - h; int fit = Mathf.Min(n, Mathf.FloorToInt((h - 0.2f) / lh));
                var neon = NeonPal[r.Next(NeonPal.Length)];
                FBox(b, cx - 0.2f, bot, D, cx + 0.2f, top, D + 0.12f, Cf(70, 20, 18, 0.8f));
                FBox(b, cx - 0.22f, bot - 0.03f, D + 0.1f, cx + 0.22f, top + 0.03f, D + 0.13f, Cf(190, 160, 90, 0.3f), 0f);
                for (int i = 0; i < fit; i++)
                    CarModel.Text(b, txt[i].ToString(), new Vector3(cx, top - 0.16f - i * lh, D + 0.135f), Vector3.right, Vector3.up, px2, neon, 3f);
            }
            b.m = Matrix4x4.identity;
        }

        static Color Mul(Color c, float k) { c.r *= k; c.g *= k; c.b *= k; return c; }

        static void FacadeMesh(Transform parent, HMB b)
        {
            if (b.v.Count == 0) return;
            // dipotong per ruas jalan: yang di luar layar tidak ikut digambar. Semua ruas tetap di titik asal yang sama (corak noda di shader memakainya)
            const float Span = 14f; var parts = new SortedDictionary<int, HMB>(); var map = new Dictionary<(int, int), int>();
            for (int i = 0; i < b.t.Count; i += 3)
            {
                int k = Mathf.FloorToInt((b.v[b.t[i]].x + b.v[b.t[i + 1]].x + b.v[b.t[i + 2]].x) / 3f / Span);
                if (!parts.TryGetValue(k, out var q)) parts[k] = q = new HMB();
                for (int j = 0; j < 3; j++)
                {
                    int o = b.t[i + j]; if (!map.TryGetValue((k, o), out int at)) { map[(k, o)] = at = q.v.Count; q.v.Add(b.v[o]); q.n.Add(b.n[o]); q.c.Add(b.c[o]); q.uv.Add(b.uv[o]); }
                    q.t.Add(at);
                }
            }
            foreach (var q in parts.Values) FacadePart(parent, q);
        }

        static void FacadePart(Transform parent, HMB b)
        {
            var me = StreetModel.Build(b, "Facade3D");
            var bd = me.bounds; bd.Expand(1f); me.bounds = bd;
            var go = new GameObject("Facade3D"); go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = me; go.AddComponent<OwnMesh>().mesh = me;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = CarModel.HoleMat; mr.sortingOrder = Order.Wall + 2;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            go.AddComponent<Only3D>();
        }
    }
}
