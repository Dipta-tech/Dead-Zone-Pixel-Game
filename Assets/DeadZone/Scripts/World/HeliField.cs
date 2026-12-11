using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Lapangan rumput helipad (ruangan R6): tanah berumput, ribuan helai rumput 3D yang bergoyang, semak, bunga, batu, jalan setapak
    // dari gerbang, kantong angin, kunang-kunang, dan daun kering. Semuanya ikut tersapu angin saat helikopter datang.
    // Titik (u, v) = jarak dari sudut barat daya lapangan; pusat landasan (14, 14), gerbang di sisi timur v 10..18.
    public static partial class CampModel
    {
        public const float FieldW = 32f, FieldH = 28f;

        // pengumpul helai: vertex + titik akar untuk shader DZGrass
        class Tuft
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Color> c = new List<Color>();
            public readonly List<Vector2> uv = new List<Vector2>(), root = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public int Add(Vector3 p, Color q, float k, float ph, Vector2 r)
            {
                v.Add(p); c.Add(QualitySettings.activeColorSpace == ColorSpace.Linear ? q.linear : q); uv.Add(new Vector2(k, ph)); root.Add(r);
                return v.Count - 1;
            }
            public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
            public Mesh Build(string n)
            {
                var me = new Mesh { name = n, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                me.SetVertices(v); me.SetColors(c); me.SetUVs(0, uv); me.SetUVs(1, root); me.SetTriangles(t, 0); me.RecalculateBounds();
                var b = me.bounds; b.Expand(1.6f); me.bounds = b; // ruang untuk goyangan
                return me;
            }
        }

        static float PathC(float u) => 14f + 0.55f * Mathf.Sin(u * 0.55f); // sama dengan gambar rumput.png (Tools/art/Outdoor.cs)

        // 0 = tanah gundul (landasan, jalan setapak, tepi gedung), 1 = rumput penuh
        static float Lush(float u, float v)
        {
            float q = Mathf.Max(Mathf.Abs(u - 14f), Mathf.Abs(v - 14f)) - 5.0f;
            if (q < 0f) return 0f;
            float k = Mathf.Clamp01(q / 1.2f + 0.25f);
            if (u > 18f) k = Mathf.Min(k, Mathf.Clamp01((Mathf.Abs(v - PathC(u)) - 1.55f) / 0.9f));
            float e = Mathf.Min(Mathf.Min(u, v), FieldH - v);
            e = Mathf.Min(e, v > 10.4f && v < 17.6f ? FieldW - u + 0.2f : FieldW - u);
            return Mathf.Min(k, Mathf.Clamp01((e - 0.75f) / 0.5f));
        }

        static void Blade(Tuft m, Vector2 r, float h, float w, float ang, float lean, Color lo, Color hi, float ph)
        {
            var side = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.35f, 0f) * w;
            var d = new Vector3(Mathf.Cos(ang * 1.7f), Mathf.Sin(ang * 1.7f), 0f) * lean; var o = (Vector3)r;
            int a = m.Add(o - side, lo, 0f, ph, r), b = m.Add(o + side, lo, 0f, ph, r);
            var mid = o + d * 0.32f + Vector3.back * h * 0.58f; var cm = Color.Lerp(lo, hi, 0.62f);
            int e = m.Add(mid - side * 0.72f, cm, 0.55f, ph, r), f = m.Add(mid + side * 0.72f, cm, 0.55f, ph, r), g = m.Add(o + d + Vector3.back * h, hi, 1f, ph, r);
            m.Tri(a, b, f); m.Tri(a, f, e); m.Tri(e, f, g);
        }

        static void Flower(Tuft m, Vector2 r, float h, Color petal, float ph)
        {
            Blade(m, r, h, 0.014f, ph * 6f, 0f, G(34, 62, 22), G(74, 116, 44), ph);
            var top = (Vector3)r + Vector3.back * h;
            Vector3 D(float q, float k, float z) => new Vector3(Mathf.Cos(q) * k, Mathf.Sin(q) * k, -z);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f + ph * 5f, e = a + 0.9f;
                int c = m.Add(top, G(236, 190, 64), 1f, ph, r), p = m.Add(top + D(a, 0.062f, 0.02f), petal, 1f, ph, r);
                int q = m.Add(top + D((a + e) * 0.5f, 0.092f, 0.026f), petal, 1f, ph, r), s = m.Add(top + D(e, 0.062f, 0.02f), petal, 1f, ph, r);
                m.Tri(c, p, q); m.Tri(c, q, s);
            }
        }

        static void Bush(Tuft m, Vector2 o, float size, System.Random rnd)
        {
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            bool dry = R(0f, 1f) < 0.25f;
            for (int i = 0; i < 230; i++)
            {
                float a = R(0f, 6.283f), z = Mathf.Pow(R(0f, 1f), 0.7f), k = Mathf.Sqrt(1f - z * z) * size * (0.82f + 0.22f * Mathf.Sin(a * 3f + o.x));
                float h = 0.06f + z * size * 1.05f, s = R(0.055f, 0.105f), ph = R(0f, 1f);
                var r = o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * k; var c = (Vector3)r + Vector3.back * h;
                var n = new Vector3(Mathf.Cos(a) * k / size, Mathf.Sin(a) * k / size, -z - 0.15f).normalized;
                var x = Vector3.Cross(n, new Vector3(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f))).normalized * s;
                var y = Vector3.Cross(n, x).normalized * s * 1.7f + n * s * 0.5f;
                var q = Mul(dry ? G(132, 104, 48) : Color.Lerp(G(40, 86, 34), G(84, 122, 46), R(0f, 1f)), (0.45f + 0.75f * z) * R(0.75f, 1.2f));
                float t = 0.35f + 0.4f * z; var foot = o + (r - o) * 0.6f;
                int i0 = m.Add(c - y, Mul(q, 0.7f), t, ph, foot), i1 = m.Add(c + x, q, t, ph, foot), i2 = m.Add(c + y, Mul(q, 1.15f), t, ph, foot), i3 = m.Add(c - x, q, t, ph, foot);
                m.Tri(i0, i1, i2); m.Tri(i0, i2, i3);
            }
        }

        // batu kali berlumut
        static Mesh Rock(int seed) => Get("Rock" + seed, b =>
        {
            const int N = 14, M = 8; int s0 = b.v.Count; float ph = seed * 3.7f;
            for (int j = 0; j <= M; j++)
                for (int i = 0; i <= N; i++)
                {
                    float a = (i % N) * Mathf.PI * 2f / N, e = j * Mathf.PI * 0.5f / M;
                    var d = new Vector3(Mathf.Cos(a) * Mathf.Cos(e), Mathf.Sin(a) * Mathf.Cos(e), -Mathf.Sin(e));
                    float n = 0.63f + 0.55f * Mathf.PerlinNoise(d.x * 1.6f + ph + 5f, d.y * 1.6f - d.z * 1.3f + ph + 5f) + 0.16f * Mathf.PerlinNoise(d.x * 5f + ph + 9f, d.y * 5f - d.z * 4f + 9f);
                    n = Mathf.Round(n * 9f) / 9f * 0.6f + n * 0.4f; // bersudut
                    float moss = Mathf.Clamp01(Mathf.PerlinNoise(d.x * 3f + ph, d.y * 3f + 4f) * 2.2f - 1.0f) * Mathf.Clamp01(-d.z * 1.4f);
                    var col = Color.Lerp(Mul(G(124, 122, 116), 0.7f + 0.5f * Mathf.PerlinNoise(d.x * 4f + ph, d.y * 4f + 2f)), G(70, 92, 42), moss); col.a = 1f;
                    b.Add(new Vector3(d.x * n, d.y * n * 0.8f, d.z * n * 0.72f), d, col);
                }
            for (int j = 0; j < M; j++)
                for (int i = 0; i < N; i++) { int a = s0 + j * (N + 1) + i; b.Tri(a, a + 1, a + N + 2); b.Tri(a, a + N + 2, a + N + 1); }
        });

        // bibir beton landasan bercat kuning-hitam
        static Mesh PadRim() => Get("PadRim", b =>
        {
            const float R = 4.22f, w = 0.26f, h = 0.075f;
            for (int k = 0; k < 4; k++)
            {
                b.m = Matrix4x4.Rotate(Quaternion.Euler(0, 0, k * 90f));
                for (int i = 0; i < 18; i++)
                {
                    float x0 = Mathf.Lerp(-R, R, i / 18f), x1 = Mathf.Lerp(-R, R, (i + 1) / 18f); var c = i % 2 == 0 ? Mul(SignY, 0.82f) : G(36, 36, 38);
                    b.Quad(P(x0, -R - w * 0.5f, h), P(x1, -R - w * 0.5f, h), P(x1, -R + w * 0.5f, h), P(x0, -R + w * 0.5f, h), c, false, Vector3.back);
                }
                b.Quad(P(-R - w * 0.5f, -R - w * 0.5f, 0), P(R + w * 0.5f, -R - w * 0.5f, 0), P(R + w * 0.5f, -R - w * 0.5f, h), P(-R - w * 0.5f, -R - w * 0.5f, h), Mul(Concrete, 0.8f), false, Vector3.down);
            }
            b.m = Matrix4x4.identity;
        });

        static Mesh SockPole() => Get("SockPole", b =>
        {
            CarModel.Cyl(b, P(0, 0, 0), P(0, 0, 0.10f), 0.26f, 0.22f, Concrete, 14); Tube(b, P(0, 0, 0.08f), P(0, 0, 2.62f), 0.045f, StripeW, 9, 0.035f);
            for (int i = 0; i < 3; i++) CarModel.Cyl(b, P(0, 0, 0.45f + i * 0.72f), P(0, 0, 0.80f + i * 0.72f), 0.049f, 0.047f, StripeR, 9);
            CarModel.Ball(b, P(0, 0, 2.66f), new Vector3(0.06f, 0.06f, 0.06f), StripeR);
        });
        // satu ruas kantong angin, memanjang ke +x; ruas berikutnya menempel di ujungnya
        const float SockSeg = 0.34f;
        static Mesh SockPart(int i) => Get("SockPart" + i, b =>
            CarModel.Cyl(b, P(0, 0, 0), new Vector3(SockSeg + 0.02f, 0, 0), 0.235f - i * 0.028f, 0.235f - (i + 1) * 0.028f, i % 2 == 0 ? G(226, 92, 26) : StripeW, 14));

        static Mesh Bollard() => Get("Bollard", b =>
        {
            Tube(b, P(0, 0, 0), P(0, 0, 0.42f), 0.055f, G(52, 56, 58, 0.7f), 10);
            CarModel.Cyl(b, P(0, 0, 0.42f), P(0, 0, 0.54f), 0.062f, 0.062f, new Color(1.5f, 1.15f, 0.62f), 10, null, 3f);
            CarModel.Cyl(b, P(0, 0, 0.54f), P(0, 0, 0.58f), 0.095f, 0.07f, G(40, 42, 44, 0.6f), 10);
        });
        static Mesh DryLeaf(int i) => Get("DryLeaf" + i, b =>
            b.Quad(new Vector3(-0.10f, 0, 0), new Vector3(0, -0.045f, -0.012f), new Vector3(0.10f, 0, 0), new Vector3(0, 0.045f, -0.012f), i == 0 ? G(150, 92, 36) : i == 1 ? G(128, 116, 46) : G(112, 60, 30), false, Vector3.back));

        static readonly Vector3[] Bushes = {
            new Vector3(1.9f, 1.9f, 0.62f), new Vector3(3.0f, 1.5f, 0.45f), new Vector3(1.6f, 9.6f, 0.5f), new Vector3(1.5f, 19.0f, 0.55f), new Vector3(2.1f, 25.9f, 0.7f), new Vector3(3.3f, 26.4f, 0.48f),
            new Vector3(12.2f, 26.5f, 0.5f), new Vector3(20.6f, 26.3f, 0.6f), new Vector3(30.2f, 26.0f, 0.66f), new Vector3(30.4f, 20.4f, 0.5f), new Vector3(30.3f, 7.4f, 0.56f), new Vector3(30.1f, 1.9f, 0.64f),
            new Vector3(28.8f, 1.5f, 0.46f), new Vector3(18.8f, 1.6f, 0.55f), new Vector3(9.4f, 1.6f, 0.5f), new Vector3(23.4f, 5.6f, 0.42f), new Vector3(24.2f, 21.6f, 0.44f) };
        static readonly Vector3[] Rocks = {
            new Vector3(3.9f, 2.3f, 0.5f), new Vector3(2.7f, 25.2f, 0.42f), new Vector3(29.3f, 2.5f, 0.46f), new Vector3(19.9f, 17.6f, 0.26f), new Vector3(21.4f, 10.9f, 0.22f),
            new Vector3(27.6f, 17.0f, 0.24f), new Vector3(7.0f, 20.6f, 0.30f), new Vector3(6.4f, 7.2f, 0.28f), new Vector3(24.6f, 24.6f, 0.34f), new Vector3(24.9f, 24.0f, 0.2f) };

        // dipanggil sebelum ubin digambar: marka jalan, mobil, dan hiasan kota tidak boleh masuk ke lapangan
        public static bool PlanField(Level lv)
        {
            lv.field = default; var r = lv.RoomById("R6");
            if (r == null || Mathf.Abs(r.interior.width - FieldW) > 0.1f || Mathf.Abs(r.interior.height - FieldH) > 0.1f) return false;
            lv.field = r.interior; return true;
        }

        public static void BuildField(Level lv, Transform parent)
        {
            var f = lv.field; if (f.width < 1f) return;
            var root = new GameObject("HeliField").transform; root.SetParent(parent, false); var rnd = new System.Random(23);
            float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            Vector2 At(float u, float v) => f.min + new Vector2(u, v);
            bool Open(Vector2 p) { var c = Level.Cell(p); return lv.At(c.x, c.y) != '%'; }
            var tex = Resources.Load<Texture2D>("Art/hd/v3/rumput");
            if (tex)
            {
                var g = Art.MakeSprite("Ground", root, Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 36f, 0, SpriteMeshType.FullRect), Order.Track);
                g.transform.position = f.center;
            }

            // ---- helai rumput, dibagi 4x4 petak supaya yang di luar layar tidak digambar
            var field = root.gameObject.AddComponent<GrassField>(); var sh = Resources.Load<Shader>("Shaders/DZGrass");
            if (sh && sh.isSupported)
            {
                var part = new Tuft[16]; for (int i = 0; i < 16; i++) part[i] = new Tuft();
                Tuft In(float u, float v) => part[Mathf.Clamp((int)(u / 8f), 0, 3) + 4 * Mathf.Clamp((int)(v / 7f), 0, 3)];
                const float step = 0.185f;
                for (float y = 0.4f; y < FieldH - 0.3f; y += step)
                    for (float x = 0.4f; x < FieldW; x += step)
                    {
                        float u = x + R(-0.12f, 0.12f), v = y + R(-0.12f, 0.12f), k = Lush(u, v);
                        if (R(0f, 1f) > k * 0.95f) continue;
                        var p = At(u, v); if (!Open(p)) continue;
                        float n = Mathf.PerlinNoise(u * 0.24f + 7f, v * 0.24f + 3f), n2 = Mathf.PerlinNoise(u * 0.8f + 31f, v * 0.8f + 11f);
                        float dry = Mathf.Clamp01((Mathf.PerlinNoise(u * 0.3f + 50f, v * 0.3f + 20f) - 0.52f) * 4f);
                        float h = (0.15f + 0.34f * n * n + 0.14f * n2 * n2) * Mathf.Lerp(0.5f, 1f, k) * R(0.7f, 1.3f); // rendah: zombie merayap tetap terlihat
                        var hi = Mul(Color.Lerp(Color.Lerp(G(86, 138, 48), G(64, 112, 44), n2), G(172, 148, 74), dry * R(0.4f, 1f)), R(0.82f, 1.18f));
                        var lo = Mul(Color.Lerp(G(34, 64, 24), G(82, 72, 36), dry), R(0.8f, 1.1f));
                        Blade(In(u, v), p, h, R(0.020f, 0.036f), R(0f, 6.283f), h * R(0.15f, 0.55f), lo, hi, R(0f, 1f));
                    }
                var petals = new[] { G(232, 230, 222), G(238, 206, 86), G(176, 128, 206), G(214, 92, 80) };
                for (int i = 0; i < 34; i++)
                {   // bunga tumbuh bergerombol
                    float cu = R(1.5f, 30.5f), cv = R(1.5f, 26.5f); var col = petals[rnd.Next(petals.Length)];
                    for (int j = 0, m = rnd.Next(4, 10); j < m; j++)
                    {
                        float u = cu + R(-0.8f, 0.8f), v = cv + R(-0.7f, 0.7f); if (Lush(u, v) < 0.8f || !Open(At(u, v))) continue;
                        Flower(In(u, v), At(u, v), R(0.24f, 0.46f), Mul(col, R(0.85f, 1.1f)), R(0f, 1f));
                    }
                }
                foreach (var q in Bushes) if (Open(At(q.x, q.y))) Bush(In(q.x, q.y), At(q.x, q.y), q.z, rnd);
                field.mat = new Material(sh) { name = "Grass" };
                for (int i = 0; i < 16; i++)
                {
                    if (part[i].v.Count == 0) continue;
                    var me = part[i].Build("Grass" + i); field.meshes.Add(me); CarModel.Part(root, "Grass" + i, me, field.mat, Order.Wall + 1);
                }
            }

            // ---- landasan, batu, lampu jalan setapak, drum bahan bakar
            Put(root, "PadRim", PadRim(), At(14f, 14f));
            foreach (var q in Rocks) { var t = Put(root, "Rock", Rock(rnd.Next(4)), At(q.x, q.y), R(0, 360)); t.localScale = Vector3.one * q.z; }
            for (int i = 0; i < 6; i++)
            {
                float u = 20f + (i / 2) * 4.2f, v = PathC(u) + (i % 2 == 0 ? -2.0f : 2.0f); Put(root, "PathLamp", Bollard(), At(u, v));
                var l = Glow(root, "PathLight", At(u, v), new Color(1f, 0.80f, 0.48f), 2.9f, 0.62f);
                if (i == 3) { var fx = l.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Neon; fx.a = l; fx.baseA = 0.62f; }
            }
            Put(root, "Drum", Drum(1), At(1.5f, 6.2f)); Put(root, "Drum", Drum(0), At(2.15f, 5.9f)); Put(root, "Drum", Drum(1), At(1.75f, 5.4f));
            Glow(root, "FieldMoon", At(14f, 14f), new Color(0.55f, 0.70f, 1f), 19f, 0.34f);

            // ---- kantong angin
            var pole = Put(root, "Windsock", SockPole(), At(22.4f, 22.6f)); var prev = new GameObject("Sock").transform; prev.SetParent(pole, false); prev.localPosition = P(0, 0, 2.46f);
            for (int i = 0; i < 5; i++)
            {
                var s = CarModel.Part(prev, "Seg" + i, SockPart(i), CarModel.Mat, Order.Wall + 1); s.localPosition = i == 0 ? Vector3.zero : new Vector3(SockSeg, 0, 0);
                field.sock.Add(s); prev = s;
            }
            var tip = Art.MakeSprite("PoleLamp", pole, Art.SoftGlow, Order.Overhead + 1, Art.Additive); tip.transform.localPosition = P(0, 0, 2.7f); tip.transform.localRotation = View.Upright; tip.transform.localScale = Vector3.one * 0.5f; field.tip = tip;

            // ---- kunang-kunang, daun kering, kabut tipis
            for (int i = 0; i < 26; i++)
            {
                var s = Art.MakeSprite("Firefly", root, Art.SoftGlow, Order.Overhead, Art.Additive); s.transform.localScale = Vector3.one * R(0.10f, 0.17f); s.transform.rotation = View.Upright;
                field.AddFly(s, At(R(1.5f, 30f), R(1.5f, 26f)), R(0.3f, 1.3f), R(0f, 50f));
            }
            for (int i = 0; i < 22; i++)
                field.leaves.Add(new GrassField.Leaf { t = CarModel.Part(root, "Leaf", DryLeaf(i % 3), CarModel.Mat, Order.Wall + 2), p = At(R(0f, 32f), R(0f, 28f)), seed = R(0f, 50f), h = R(0.05f, 1.1f) });
            for (int i = 0; i < 6; i++)
            {
                var s = Art.MakeSprite("Mist", root, Art.SoftGlow, Order.Overhead - 3, Art.Additive); s.transform.localScale = new Vector3(R(9f, 13f), R(3.5f, 5f), 1f);
                field.AddMist(s, At(R(4f, 28f), R(3f, 25f)), R(0f, 50f));
            }
        }
    }

    // Menggerakkan lapangan: kirim posisi kaki & angin rotor ke shader rumput, ayunkan kantong angin, terbangkan daun dan kunang-kunang.
    public class GrassField : MonoBehaviour
    {
        internal class Leaf { public Transform t; public Vector2 p, v; public float seed, h, lift; }
        class Drift { public SpriteRenderer s; public Vector2 home; public float h, seed; }
        internal Material mat; internal SpriteRenderer tip;
        internal readonly List<Mesh> meshes = new List<Mesh>();
        internal readonly List<Transform> sock = new List<Transform>();
        internal readonly List<Leaf> leaves = new List<Leaf>();
        readonly List<Drift> flies = new List<Drift>(), mist = new List<Drift>();
        const int Max = 12; // = BENDS di DZGrass
        readonly Vector4[] bend = new Vector4[Max];
        float yaw = 13f;
        static readonly int BendId = Shader.PropertyToID("_DZBend"), WashId = Shader.PropertyToID("_DZWash");

        internal void AddFly(SpriteRenderer s, Vector2 p, float h, float seed) => flies.Add(new Drift { s = s, home = p, h = h, seed = seed });
        internal void AddMist(SpriteRenderer s, Vector2 p, float seed) => mist.Add(new Drift { s = s, home = p, seed = seed });

        void OnEnable() { Shader.SetGlobalVectorArray(BendId, bend); Shader.SetGlobalVector(WashId, Vector4.zero); }
        void OnDestroy()
        {
            foreach (var m in meshes) if (m) Destroy(m);
            if (mat) Destroy(mat);
            Shader.SetGlobalVector(WashId, Vector4.zero);
        }

        static Vector4 Foot(Vector2 p, float r) => new Vector4(p.x, p.y - 0.15f, r, 0f);

        void LateUpdate()
        {
            if (!Level.I || !CameraRig.I) return;
            var f = Level.I.field; Vector2 eye = CameraRig.I.Focus; float T = Time.time, dt = Time.deltaTime;
            if (eye.x < f.xMin - 22f || eye.x > f.xMax + 22f || eye.y < f.yMin - 18f || eye.y > f.yMax + 18f) return; // jauh dari layar

            // ---- siapa saja yang menginjak rumput
            int n = 0; var pl = Player.I;
            if (pl) bend[n++] = Foot(pl.transform.position, 0.72f);
            foreach (var s in Survivor.All) if (s && n < 6 && f.Contains(s.transform.position)) bend[n++] = Foot(s.transform.position, 0.66f);
            foreach (var e in Enemy.Alive)
            {
                if (n >= Max) break; if (!e || e.IsDead) continue;
                Vector2 p = e.transform.position; if (f.Contains(p) && (p - eye).sqrMagnitude < 13f * 13f) bend[n++] = Foot(p, 0.45f + e.def.radius);
            }
            while (n < Max) bend[n++] = Vector4.zero;
            Shader.SetGlobalVectorArray(BendId, bend);

            // ---- angin baling-baling: makin rendah helikopter makin kuat
            var heli = RescueHeli.Now; float wash = heli ? Mathf.Clamp01(1.15f - heli.Alt / 7.5f) : 0f; Vector2 hub = heli ? heli.Ground : f.center;
            Shader.SetGlobalVector(WashId, new Vector4(hub.x, hub.y, 12f, wash));

            // ---- kantong angin: mengikuti angin, berkibar; menjauhi helikopter saat rotor dekat
            if (sock.Count > 0)
            {
                Vector2 away = (Vector2)sock[0].position - hub; float pull = wash * Mathf.Clamp01(1.3f - away.magnitude / 14f), gust = 0.5f + 0.5f * Mathf.Sin(T * 0.9f) * Mathf.Sin(T * 0.37f + 1f);
                yaw = Mathf.LerpAngle(yaw, pull > 0.1f ? Mathf.Atan2(away.y, away.x) * Mathf.Rad2Deg : 13f + 16f * Mathf.Sin(T * 0.5f), 1f - Mathf.Exp(-3f * dt));
                float power = Mathf.Max(pull, 0.45f + 0.45f * gust), sag = Mathf.Lerp(26f, 2f, power), fq = pull > 0.1f ? 14f : 3.5f;
                for (int i = 0; i < sock.Count; i++)
                {
                    float w = Mathf.Sin(T * fq - i * 1.1f) * (3f + 2.2f * i) * (0.5f + power * 0.7f), drop = sag * (i == 0 ? 0.6f : 0.45f) + 2.5f * Mathf.Sin(T * fq * 0.8f - i);
                    sock[i].localRotation = i == 0 ? Quaternion.Euler(0, 0, yaw + w) * Quaternion.Euler(0, -drop, 0) : Quaternion.Euler(0, -drop, w);
                }
            }
            if (tip) tip.color = new Color(1f, 0.2f, 0.14f, Mathf.Repeat(T, 1.6f) < 0.22f ? 1f : 0.12f);

            // ---- kunang-kunang menyala-padam, menghilang saat ada angin rotor
            foreach (var q in flies)
            {
                float a = T * 0.35f + q.seed, z = q.h + 0.2f * Mathf.Sin(a * 3.1f);
                var p = q.home + new Vector2(Mathf.Sin(a) + 0.6f * Mathf.Sin(a * 2.3f + 1f), 0.8f * Mathf.Cos(a * 0.8f) + 0.4f * Mathf.Sin(a * 1.9f)) * 1.3f;
                q.s.transform.position = new Vector3(p.x, p.y, -z);
                float k = Mathf.Pow(Mathf.Clamp01(0.5f + 0.8f * Mathf.Sin(T * 1.7f + q.seed * 7f)), 2f) * (1f - Mathf.Clamp01(wash * 2f)); q.s.color = new Color(0.78f, 1f, 0.36f, k);
            }
            foreach (var q in mist)
            {
                float u = Mathf.Repeat(q.home.x - f.xMin + T * 0.35f, f.width) / f.width; q.s.transform.position = new Vector3(f.xMin + u * f.width, q.home.y + 0.6f * Mathf.Sin(T * 0.2f + q.seed), -0.3f);
                q.s.color = new Color(0.55f, 0.68f, 0.85f, 0.075f * Mathf.Sin(u * Mathf.PI) * (1f - wash));
            }

            // ---- daun kering terseret angin dan terlempar menjauh dari rotor
            foreach (var q in leaves)
            {
                var d = q.p - hub; float l = d.magnitude, k = wash * Mathf.Clamp01(1.2f - l / 12f), g = 0.5f + 0.5f * Mathf.Sin(q.p.x * 0.46f + q.p.y * 0.21f - T * 1.5f);
                var want = new Vector2(1f, 0.24f) * (0.15f + 1.5f * g * g) + (l > 0.1f ? d / l : Vector2.right) * k * 9f + new Vector2(-d.y, d.x) / Mathf.Max(l, 1f) * k * 3f;
                q.v = Vector2.Lerp(q.v, want, 1f - Mathf.Exp(-2.5f * dt)); q.p += q.v * dt; q.lift = Mathf.Lerp(q.lift, Mathf.Clamp01(q.v.magnitude * 0.5f), 1f - Mathf.Exp(-2f * dt));
                if (q.p.x > f.xMax) q.p.x -= f.width; else if (q.p.x < f.xMin) q.p.x += f.width;
                if (q.p.y > f.yMax) q.p.y -= f.height; else if (q.p.y < f.yMin) q.p.y += f.height;
                float spin = T * 3.2f + q.seed, tumble = 60f * q.lift;
                q.t.position = new Vector3(q.p.x, q.p.y, -0.05f - q.h * q.lift * (0.7f + 0.3f * Mathf.Sin(spin * 0.7f)));
                q.t.rotation = Quaternion.Euler(tumble * Mathf.Sin(spin), tumble * Mathf.Cos(spin * 1.3f), spin * 24f);
            }
        }
    }
}
