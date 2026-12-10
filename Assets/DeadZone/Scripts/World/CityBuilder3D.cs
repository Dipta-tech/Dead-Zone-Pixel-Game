using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Tilemaps;

namespace DeadZone
{
    // Gedung 3D untuk mode kamera miring (V). Setiap kolom gedung (deretan sel '#'/' ' yang bersambung ke
    // utara) diekstrusi menjadi balok: fasad depan "condong" tegak lurus arah pandang kamera (jadi seni
    // fasad tampil utuh, tidak gepeng), atap di atasnya, dan dinding samping timur/barat yang terlihat
    // dengan perspektif saat kamera bergeser. Mesh opaque + depth -> karakter di belakang gedung tertutup
    // dengan benar; lubang dither see-through di sekitar pemain. Collider tetap tilemap 2D yang lama.
    public static partial class CityBuilder
    {
        const float FloorLen = 1.15f; // panjang satu lantai fasad di sepanjang sumbu tegak kamera

        struct Run { public int yf, k, hf, pal; public float L; public bool fac; }
        // panjang satu lantai fasad per kolom (key = x, y depan); dipakai papan neon dsb. di mode 3D
        internal static readonly Dictionary<Vector2Int, float> floorLen = new Dictionary<Vector2Int, float>();
        internal static bool Has3D;

        class MB
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<Vector2> an = new List<Vector2>();   // titik tanah untuk cahaya 2D (shader DZBuilding3D)
            public readonly List<Color> c = new List<Color>();
            public readonly List<int> t = new List<int>();

            public void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3,
                             Color c0, Color c1, Color c2, Color c3, Vector3 normal)
            {
                // Unity: segitiga searah jarum jam (dilihat dari depan) = sisi depan
                if (Vector3.Dot(Vector3.Cross(p2 - p0, p3 - p1), normal) < 0f)
                {
                    var tp = p1; p1 = p3; p3 = tp;
                    var tu = u1; u1 = u3; u3 = tu;
                    var tc = c1; c1 = c3; c3 = tc;
                }
                int b = v.Count;
                v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
                uv.Add(u0); uv.Add(u1); uv.Add(u2); uv.Add(u3);
                c.Add(c0); c.Add(c1); c.Add(c2); c.Add(c3);
                for (int i = 0; i < 4; i++) n.Add(normal);
                an.Add(Anchor(p0, normal)); an.Add(Anchor(p1, normal)); an.Add(Anchor(p2, normal)); an.Add(Anchor(p3, normal));
                t.Add(b); t.Add(b + 1); t.Add(b + 2);
                t.Add(b); t.Add(b + 2); t.Add(b + 3);
            }

            // Fasad condong: turun sepanjang sumbu tegak kamera ke kakinya, lalu sedikit ke depan (di luar
            // bayangan gedung sendiri). Dinding samping: sedikit keluar dari dinding. Atap: tepat di bawahnya.
            static Vector2 Anchor(Vector3 p, Vector3 nrm)
            {
                if (nrm.z < -0.95f) return new Vector2(p.x, p.y);
                if (Mathf.Abs(nrm.x) > 0.5f) return new Vector2(p.x + nrm.x * 0.08f, p.y);
                float cot = 1f / Mathf.Tan(View.TiltDeg * Mathf.Deg2Rad);
                return new Vector2(p.x, p.y + p.z * cot - 0.08f);
            }
        }

        static Vector2 UV(Sprite s, float u, float v)
        {
            var r = s.textureRect;
            var tex = s.texture;
            return new Vector2((r.x + u * r.width) / tex.width, (r.y + v * r.height) / tex.height);
        }

        static MB Get(Dictionary<Texture, MB> d, Texture t)
        {
            if (!d.TryGetValue(t, out var m)) { m = new MB(); d[t] = m; }
            return m;
        }

        static void Build3D(Transform parent, int seed, Renderer[] flat)
        {
            floorLen.Clear(); Has3D = false;
            var shader = Resources.Load<Shader>("Shaders/DZBuilding3D");
            if (!shader) shader = Shader.Find("DeadZone/Building3D");
            if (!shader || !shader.isSupported) { Debug.LogWarning("[DeadZone] Shader gedung 3D tidak tersedia, gedung tetap 2D."); return; }

            float a = View.TiltDeg * Mathf.Deg2Rad;
            float cy = Mathf.Cos(a), sz = Mathf.Sin(a);
            var U = new Vector3(0f, cy, -sz);          // "atas" fasad (tegak lurus arah pandang)
            var front = new Vector3(0f, -sz, -cy);     // normal fasad (menghadap kamera)

            var facS = new Sprite[5][]; var glowS = new Sprite[5][];
            for (int p = 0; p < 5; p++) { facS[p] = Art.Strip("v3/city/facade" + p, 32f, 16); glowS[p] = Art.Strip("v3/city/glow" + p, 32f, 16); }
            var roofS = Art.Strip("v3/city/roof", 32f, 16);
            var rpS = Art.Strip("v3/city/roofprops", 32f, 16);
            if (roofS.Length < 32 || facS[0].Length < 12) return;

            int X0 = -M, X1 = W + M, Y0 = -M, Y1 = H + M;
            int GW = X1 - X0, GH = Y1 - Y0;
            var runs = new List<Run>();
            var runAt = new int[GW, GH];
            for (int x = X0; x < X1; x++)
            {
                int y = Y0;
                while (y < Y1)
                {
                    if (!Bld(x, y)) { runAt[x - X0, y - Y0] = -1; y++; continue; }
                    int yf = y;
                    while (y < Y1 && Bld(x, y)) y++;
                    var r = new Run { yf = yf, k = y - yf };
                    if (FR(x, yf) == 0)
                    {
                        r.fac = true;
                        int hf = 0;
                        while (yf + hf < Y1 && FR(x, yf + hf) == hf) { hf++; if (facTop[x + M, yf + hf - 1 + M]) break; }
                        r.hf = Mathf.Max(1, hf);
                        r.pal = facPal[x + M, yf + M];
                    }
                    else { r.hf = 2; r.pal = Hs(x / 6, yf, seed + 13) % 5; }
                    r.L = Mathf.Min(r.hf * FloorLen, (r.k - 0.12f) / cy);
                    floorLen[new Vector2Int(x, yf)] = r.L / r.hf;
                    int id = runs.Count; runs.Add(r);
                    for (int j = yf; j < y; j++) runAt[x - X0, j - Y0] = id;
                }
            }

            int RunOf(int x, int y) => x < X0 || x >= X1 || y < Y0 || y >= Y1 ? -1 : runAt[x - X0, y - Y0];
            bool RoofCovers(int x, int y, float L)
            {
                int id = RunOf(x, y);
                if (id < 0) return false;
                var q = runs[id];
                return Mathf.Abs(q.L - L) < 0.01f && y + 1 > q.yf + q.L * cy + 0.02f;
            }

            var solid = new Dictionary<Texture, MB>();
            var glow = new Dictionary<Texture, MB>();
            var white = Color.white;

            for (int x = X0; x < X1; x++)
            {
                int y = Y0;
                while (y < Y1)
                {
                    int id = RunOf(x, y);
                    if (id < 0) { y++; continue; }
                    var r = runs[id];
                    y = r.yf + r.k;
                    float L = r.L, Ht = L * sz, yTop = r.yf + L * cy, fl = L / r.hf, hF = Ht / r.hf;
                    var pal = facS[r.pal];

                    // ---- fasad depan (condong), satu quad per lantai
                    for (int f = 0; f < r.hf; f++)
                    {
                        int fr;
                        if (r.fac && r.yf + f < Y1 && FR(x, r.yf + f) == f) fr = facFrame[x + M, r.yf + f + M];
                        else { float h = Hf(x, r.yf + f, seed + 21); fr = f == 0 ? (int)(h * 6) : 6 + (int)(h * 6); }
                        fr = Mathf.Clamp(fr, 0, pal.Length - 1);
                        var b0 = new Vector3(x, r.yf, 0f) + U * (f * fl);
                        var b1 = new Vector3(x, r.yf, 0f) + U * ((f + 1) * fl);
                        float s0 = Mathf.Lerp(0.66f, 1f, f / (float)r.hf), s1 = Mathf.Lerp(0.66f, 1f, (f + 1) / (float)r.hf);
                        Color c0 = new Color(s0, s0, s0, 1f), c1 = new Color(s1, s1, s1, 1f);
                        var spr = pal[fr];
                        Get(solid, spr.texture).Quad(b0, b0 + Vector3.right, b1 + Vector3.right, b1,
                            UV(spr, 0, 0), UV(spr, 1, 0), UV(spr, 1, 1), UV(spr, 0, 1), c0, c0, c1, c1, front);
                        if ((fr == 4 || fr == 7) && fr < glowS[r.pal].Length)
                        {
                            var g = glowS[r.pal][fr];
                            var off = front * 0.012f;
                            Get(glow, g.texture).Quad(b0 + off, b0 + Vector3.right + off, b1 + Vector3.right + off, b1 + off,
                                UV(g, 0, 0), UV(g, 1, 0), UV(g, 1, 1), UV(g, 0, 1), white, white, white, white, front);
                        }
                    }

                    // ---- atap
                    for (int j = r.yf; j < r.yf + r.k; j++)
                    {
                        float y0 = Mathf.Max(j, yTop);
                        if (j + 1 - y0 < 0.03f) continue;
                        int m = 0;
                        if (j + 1 < r.yf + r.k) m |= 1;
                        if (RoofCovers(x + 1, j, L)) m |= 2;
                        if (j > yTop + 0.02f) m |= 4;
                        if (RoofCovers(x - 1, j, L)) m |= 8;
                        int v = Hs(x / 7, j / 6, seed + 5) % 2;
                        var rs = roofS[v * 16 + m];
                        var z = new Vector3(0f, 0f, -Ht);
                        Get(solid, rs.texture).Quad(new Vector3(x, y0) + z, new Vector3(x + 1, y0) + z, new Vector3(x + 1, j + 1) + z, new Vector3(x, j + 1) + z,
                            UV(rs, 0, 0), UV(rs, 1, 0), UV(rs, 1, 1), UV(rs, 0, 1), white, white, white, white, Vector3.back);
                        // AC / tangki air di atap: sprite ditumpuk berlapis -> kotak 3D kecil
                        if (m == 15 && rpS.Length > 0 && Hf(x, j, seed + 6) < 0.06f)
                        {
                            var ps = rpS[Hs(x, j, seed + 7) % rpS.Length];
                            const int layers = 8;
                            for (int l = 0; l < layers; l++)
                            {
                                float k = l / (float)(layers - 1), s = l == layers - 1 ? 1f : Mathf.Lerp(0.45f, 0.85f, k);
                                var col = new Color(s, s, s, 1f);
                                var zz = new Vector3(0f, 0f, -Ht - 0.012f - k * 0.34f);
                                Get(solid, ps.texture).Quad(new Vector3(x, j) + zz, new Vector3(x + 1, j) + zz, new Vector3(x + 1, j + 1) + zz, new Vector3(x, j + 1) + zz,
                                    UV(ps, 0, 0), UV(ps, 1, 0), UV(ps, 1, 1), UV(ps, 0, 1), col, col, col, col, Vector3.back);
                            }
                        }
                    }

                    // ---- dinding samping (hanya di tepi yang tidak bersambung dengan kolom identik)
                    for (int sd = 0; sd < 2; sd++)
                    {
                        int nx = sd == 0 ? x + 1 : x - 1;
                        int nid = RunOf(nx, r.yf);
                        if (nid >= 0) { var q = runs[nid]; if (q.yf == r.yf && q.k == r.k && Mathf.Abs(q.L - L) < 0.001f) continue; }
                        float X = sd == 0 ? x + 1 : x;
                        var nrm = sd == 0 ? Vector3.right : Vector3.left;
                        float baseShade = sd == 0 ? 0.74f : 0.6f;
                        var bp = new List<float>();
                        for (int j = r.yf; j <= r.yf + r.k; j++) bp.Add(j);
                        bp.Add(yTop);
                        for (int f = 1; f < r.hf; f++) bp.Add(r.yf + f * fl * cy);
                        bp.Sort();
                        for (int i = 0; i + 1 < bp.Count; i++)
                        {
                            float ya = bp[i], yb = bp[i + 1];
                            if (yb - ya < 1e-3f || ya < r.yf - 1e-4f || yb > r.yf + r.k + 1e-4f) continue;
                            int cj = Mathf.FloorToInt(ya + 1e-3f);
                            float ha = Mathf.Min(Ht, (ya - r.yf) * sz / cy), hb = Mathf.Min(Ht, (yb - r.yf) * sz / cy);
                            for (int f = 0; f < r.hf; f++)
                            {
                                float lo = f * hF, hi = (f + 1) * hF;
                                float pa = Mathf.Min(ha, hi), pb = Mathf.Min(hb, hi);
                                if (pa <= lo + 1e-4f && pb <= lo + 1e-4f) continue;
                                pa = Mathf.Max(pa, lo); pb = Mathf.Max(pb, lo);
                                var spr = pal[6 + Hs(cj, f, seed + 77 + x) % 6];
                                float ua = ya - cj, ub = yb - cj;
                                if (sd == 1) { ua = 1f - ua; ub = 1f - ub; }
                                float sl = baseShade * Mathf.Lerp(0.7f, 1f, lo / Mathf.Max(0.01f, Ht));
                                float sh = baseShade * Mathf.Lerp(0.7f, 1f, Mathf.Max(pa, pb) / Mathf.Max(0.01f, Ht));
                                Color cl = new Color(sl, sl, sl, 1f), ch = new Color(sh, sh, sh, 1f);
                                Get(solid, spr.texture).Quad(
                                    new Vector3(X, ya, -lo), new Vector3(X, yb, -lo), new Vector3(X, yb, -pb), new Vector3(X, ya, -pa),
                                    UV(spr, ua, 0), UV(spr, ub, 0), UV(spr, ub, (pb - lo) / hF), UV(spr, ua, (pa - lo) / hF),
                                    cl, cl, ch, ch, nrm);
                            }
                        }
                    }
                }
            }

            var root = new GameObject("City3D").transform;
            root.SetParent(parent, false);
            var meshes = new List<Renderer>();
            foreach (var kv in solid) meshes.Add(MakeMesh(root, "Bld_" + kv.Key.name, kv.Value, new Material(shader) { mainTexture = kv.Key }, Order.Wall));
            foreach (var kv in glow)
            {
                var mat = new Material(Art.Unlit) { mainTexture = kv.Key };
                meshes.Add(MakeMesh(root, "Glow_" + kv.Key.name, kv.Value, mat, Order.Wall + 2));
            }
            Has3D = true;
            var view = root.gameObject.AddComponent<City3DView>();
            view.flat = flat; view.solid = meshes.ToArray();
            view.Apply(View.On);
        }

        static Renderer MakeMesh(Transform root, string name, MB b, Material mat, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(b.v); mesh.SetNormals(b.n); mesh.SetUVs(0, b.uv); mesh.SetUVs(1, b.an); mesh.SetColors(b.c); mesh.SetTriangles(b.t, 0);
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
        static readonly int HoleId = Shader.PropertyToID("_DZHolePos");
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

    // Sprite yang menempel di fasad (papan neon): di mode 3D dipindah ke bidang fasad yang condong dan
    // diputar sejajar fasad; di mode 2D kembali ke posisi tilemap semula.
    public class FacadeMount : MonoBehaviour
    {
        Vector3 pos2D, pos3D;
        bool state, init;

        public static void Attach(Transform t, Vector2 frontBase, float along)
        {
            if (!CityBuilder.Has3D) return;
            var key = new Vector2Int(Mathf.FloorToInt(frontBase.x), Mathf.RoundToInt(frontBase.y));
            if (!CityBuilder.floorLen.TryGetValue(key, out float fl)) return;
            var m = t.gameObject.AddComponent<FacadeMount>();
            float a = View.TiltDeg * Mathf.Deg2Rad;
            var U = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a));
            var front = new Vector3(0f, -Mathf.Sin(a), -Mathf.Cos(a));
            m.pos2D = t.position;
            m.pos3D = new Vector3(frontBase.x, frontBase.y, 0f) + U * (along * fl) + front * 0.03f;
            m.Apply(View.On);
        }

        void Apply(bool on)
        {
            state = on; init = true;
            transform.position = on ? pos3D : pos2D;
            transform.rotation = on ? View.Upright : Quaternion.identity;
            transform.localScale = on ? new Vector3(1f, 1.15f, 1f) : Vector3.one;
        }

        void LateUpdate() { bool on = View.On; if (!init || on != state) Apply(on); }
    }
}
