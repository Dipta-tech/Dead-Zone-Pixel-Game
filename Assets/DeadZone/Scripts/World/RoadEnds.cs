using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Kedua ujung jalan tol (ruangan R9): jalannya berlanjut, tetapi aspalnya runtuh. Petak '~' = jalan di seberang patahan
    // (tidak bisa diinjak). Dulu di sini ada gedung yang menutup jalan.
    public static partial class CampModel
    {
        static readonly Color Concrete = G(148, 144, 136), StripeR = G(168, 34, 26), StripeW = G(222, 218, 206), SignY = G(224, 168, 36), Asphalt = G(58, 58, 62);

        // pembatas beton Jersey: kaki lebar, badan miring, belang merah-putih di atas, kait besi di ujung
        static Mesh Jersey(int seed) => Get("Jersey" + seed, b =>
        {
            float[] y = { 0.30f, 0.30f, 0.155f, 0.132f, 0.10f }, h = { 0f, 0.10f, 0.30f, 0.56f, 0.86f }; const float L = 1.14f; const int N = 8;
            for (int i = 0; i < N; i++)
            {
                float x0 = Mathf.Lerp(-L, L, i / (float)N), x1 = Mathf.Lerp(-L, L, (i + 1f) / N);
                for (int k = 0; k < 4; k++)
                    foreach (int s in new[] { -1, 1 })
                    {
                        var c = k == 3 ? (i % 2 == 0 ? StripeR : StripeW) : Mul(Concrete, 0.78f + 0.34f * Mathf.PerlinNoise(i * 0.9f + seed * 3f, k * 1.7f + s + 2f));
                        b.Quad(P(x0, s * y[k], h[k]), P(x1, s * y[k], h[k]), P(x1, s * y[k + 1], h[k + 1]), P(x0, s * y[k + 1], h[k + 1]), c, false, new Vector3(0, s, -0.3f));
                    }
                b.Quad(P(x0, -0.10f, 0.86f), P(x1, -0.10f, 0.86f), P(x1, 0.10f, 0.86f), P(x0, 0.10f, 0.86f), Mul(Concrete, 1.08f), false, Vector3.back);
            }
            foreach (int s in new[] { -1, 1 })
            {
                CarModel.Box(b, P(s * L, 0, 0.05f), new Vector3(0.012f, 0.60f, 0.10f), Mul(Concrete, 0.7f)); CarModel.Box(b, P(s * L, 0, 0.45f), new Vector3(0.012f, 0.24f, 0.78f), Mul(Concrete, 0.62f));
                Tube(b, P(s * (L + 0.02f), 0, 0.26f), P(s * (L + 0.07f), 0, 0.64f), 0.018f, Rust, 5);
            }
        });

        // palang barikade kayu berbelang di dua kaki A, dengan dua lampu bulat
        static Mesh Barricade() => Get("Barricade", b =>
        {
            foreach (int s in new[] { -1, 1 }) { Tube(b, P(s * 0.8f, -0.26f, 0), P(s * 0.8f, 0, 1.02f), 0.03f, Steel, 6); Tube(b, P(s * 0.8f, 0.26f, 0), P(s * 0.8f, 0, 1.02f), 0.03f, Steel, 6); }
            for (int r = 0; r < 2; r++)
            {
                float h = 0.48f + r * 0.36f, y = -0.142f + r * 0.08f; CarModel.Box(b, P(0, -0.12f + r * 0.08f, h), new Vector3(2.0f, 0.035f, 0.22f), StripeW);
                for (int i = 0; i < 6; i++) { float x = -0.84f + i * 0.34f; b.Quad(P(x - 0.10f, y, h - 0.11f), P(x + 0.05f, y, h - 0.11f), P(x + 0.15f, y, h + 0.11f), P(x, y, h + 0.11f), StripeR, false, Vector3.down); }
            }
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(s * 0.8f, 0, 1.08f), new Vector3(0.10f, 0.08f, 0.12f), Black); CarModel.Cyl(b, P(s * 0.8f, -0.05f, 1.19f), P(s * 0.8f, 0.05f, 1.19f), 0.085f, 0.085f, SignY, 12); }
        });

        static Mesh Cone() => Get("Cone", b =>
        {
            CarModel.Box(b, P(0, 0, 0.02f), new Vector3(0.36f, 0.36f, 0.04f), Black); float[] h = { 0.04f, 0.20f, 0.32f, 0.44f, 0.60f };
            for (int i = 0; i < 4; i++) CarModel.Cyl(b, P(0, 0, h[i]), P(0, 0, h[i + 1]), Mathf.Lerp(0.135f, 0.03f, h[i] / 0.6f), Mathf.Lerp(0.135f, 0.03f, h[i + 1] / 0.6f), i % 2 == 1 ? StripeW : G(220, 84, 24), 12);
        });

        static Mesh BrokenSign() => Get("BrokenSign", b =>
        {
            foreach (int s in new[] { -1, 1 }) Tube(b, P(s * 1.45f, 0.05f, 0), P(s * 1.45f, 0.05f, 2.15f), 0.045f, Steel, 7);
            CarModel.Box(b, P(0, 0, 1.62f), new Vector3(3.3f, 0.05f, 0.98f), Black); CarModel.Box(b, P(0, -0.03f, 1.62f), new Vector3(3.18f, 0.01f, 0.86f), SignY);
            CarModel.Text(b, "JALAN TERPUTUS", P(0, -0.045f, 1.80f), Vector3.right, Vector3.back, 0.052f, Black); CarModel.Text(b, "DILARANG MASUK", P(0, -0.045f, 1.42f), Vector3.right, Vector3.back, 0.038f, StripeR);
        });

        // pelat jalan yang patah: aspal di atas, beton bertulang di tepinya, menjorok ke +x
        static Mesh Slab(int seed) => Get("RoadSlab" + seed, b =>
        {
            var rnd = new System.Random(300 + seed); float R(float a, float e) => a + (e - a) * (float)rnd.NextDouble();
            const int n = 5; float w = R(1.2f, 1.9f); var tip = new float[n + 1]; for (int i = 0; i <= n; i++) tip[i] = R(0.55f, 1.25f);
            for (int i = 0; i < n; i++)
            {
                float y0 = Mathf.Lerp(-w, w, i / (float)n) * 0.5f, y1 = Mathf.Lerp(-w, w, (i + 1f) / n) * 0.5f, a = tip[i], e = tip[i + 1];
                b.Quad(P(-0.6f, y0, 0), P(-0.6f, y1, 0), P(e, y1, 0), P(a, y0, 0), Mul(Asphalt, R(0.85f, 1.15f)), false, Vector3.back);
                b.Quad(P(a, y0, 0), P(e, y1, 0), P(e - 0.05f, y1, -0.10f), P(a - 0.05f, y0, -0.10f), Black, false, Vector3.right);
                b.Quad(P(a - 0.05f, y0, -0.10f), P(e - 0.05f, y1, -0.10f), P(e - 0.16f, y1, -0.32f), P(a - 0.16f, y0, -0.32f), Mul(Concrete, R(0.8f, 1.1f)), false, Vector3.right);
                var p = P(a - 0.1f, (y0 + y1) * 0.5f, -0.2f); var q = p + new Vector3(R(0.15f, 0.45f), R(-0.1f, 0.1f), R(-0.05f, 0.22f)); // besi tulangan bengkok
                Tube(b, p, q, 0.014f, Rust, 4); Tube(b, q, q + new Vector3(R(0.05f, 0.2f), R(-0.08f, 0.08f), R(0.05f, 0.25f)), 0.013f, Rust, 4);
            }
            b.Quad(P(-0.6f, -w * 0.5f, 0), P(tip[0], -w * 0.5f, 0), P(tip[0] - 0.16f, -w * 0.5f, -0.32f), P(-0.6f, -w * 0.5f, -0.32f), Mul(Concrete, 0.85f), false, Vector3.down);
        });

        // condongkan hanya modelnya sehingga sisi +x menukik ke bawah; bayangannya jatuh ke dalam lubang, jadi dimatikan
        static void Tip(Transform t, float deg)
        {
            t.Find("model").localRotation = Quaternion.Euler(0f, -deg, 0f); t.Find("shadow").gameObject.SetActive(false);
        }

        static void RoadEnds(Level lv, Transform parent)
        {
            var r = lv.massacre; float H = r.height; var rnd = new System.Random(19); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            var tex = Resources.Load<Texture2D>("Art/hd/v3/jalan_putus");
            var gap = tex ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 40f, 0, SpriteMeshType.FullRect) : null;
            foreach (int s in new[] { -1, 1 })
            {
                float edge = s < 0 ? r.xMin : r.xMax, into = s < 0 ? 180f : 0f;
                var inner = Level.Cell(new Vector2(edge + s, r.center.y)); if (lv.At(inner.x, inner.y) != '~') continue;
                var root = new GameObject(s < 0 ? "RoadEndWest" : "RoadEndEast").transform; root.SetParent(parent, false);
                Vector2 At(float k, float v) => new Vector2(edge + s * k, r.yMin + v); // k = jarak keluar dari batas main

                var wall = new GameObject("RoadEndBlock").transform; wall.SetParent(root, false); wall.position = At(1f, H * 0.5f); Solid(wall, new Vector2(2f, H + 2f), Layers.Fence);
                if (gap) { var g = Art.MakeSprite("Collapse", root, gap, Order.Extraction); g.transform.position = At(6.84f, H * 0.5f); g.transform.localScale = new Vector3(0.82f, H / 24f, 1f); g.flipX = s > 0; }

                // ---- bibir patahan: pelat yang menggantung di kedua sisi lubang
                int slabs = Mathf.RoundToInt(H / 3.4f), jn = Mathf.RoundToInt(H / 2.4f), mid = jn / 2; // jalan melebar: jumlah pelat & pembatas ikut
                for (int i = 0; i < slabs; i++)
                {
                    Tip(Put(root, "RoadSlab", Slab(i % 4), At(R(2.2f, 2.9f), 1.7f + i * (H - 3.2f) / (slabs - 1f)), into + R(-9f, 9f)), R(14f, 30f));
                    Tip(Put(root, "RoadSlab", Slab((i + 2) % 4), At(R(10.6f, 11.3f), 1.9f + i * (H - 3.6f) / (slabs - 1f)), into + 180f + R(-9f, 9f)), R(10f, 26f));
                }
                // ---- barisan pembatas beton; satu sudah bergeser, satu roboh ke arah lubang, satu diganti palang
                for (int i = 0; i < jn; i++)
                {
                    float v = 1.25f + i * (H - 2.5f) / (jn - 1f);
                    if (i == mid) { Put(root, "Barricade", Barricade(), At(0.75f, v), 90f + s * 12f); continue; }
                    var t = Put(root, "Jersey", Jersey(i % 3), At(i == 7 ? 1.7f : i == 2 ? 1.7f : 1f + R(-0.1f, 0.1f), v), 90f + (i == 2 ? 24f : R(-4f, 4f)));
                    if (i == 7) { var m = t.Find("model"); m.localRotation = Quaternion.Euler(80f, 0f, 0f); m.localPosition = new Vector3(0f, 0f, -0.28f); }
                }
                foreach (float v in new[] { 4.4f, 8.8f, 14.9f, 19.2f, 25.1f, 29.6f }) if (v < H - 2f)
                {
                    var t = Put(root, "Cone", Cone(), At(R(-0.5f, -0.1f), v + R(-0.5f, 0.5f)), R(0, 90));
                    if (v == 14.9f) { var m = t.Find("model"); m.localRotation = Quaternion.Euler(82f, 0, 0); m.localPosition = new Vector3(0, 0, -0.13f); } // terguling
                }
                Put(root, "RoadSign", BrokenSign(), At(-2.1f, H - 1.1f), s * 2f);

                // ---- lampu peringatan kuning berkedip di atas pembatas & palang
                foreach (float v in new[] { 1.25f, 1.25f + mid * (H - 2.5f) / (jn - 1f), H - 1.25f })
                {
                    var p = At(1f, v); var bulb = Art.MakeSprite("WarnBulb", root, Art.SoftGlow, Order.Overhead, Art.Additive); bulb.transform.position = new Vector3(p.x, p.y, -1.1f); bulb.transform.rotation = View.Upright;
                    bulb.transform.localScale = Vector3.one * 0.55f; bulb.color = new Color(1f, 0.66f, 0.15f);
                    var l = Glow(root, "WarnLight", p, new Color(1f, 0.62f, 0.16f), 5.2f, 1.1f); var fx = l.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Blink; fx.a = l; fx.baseA = 1.1f; fx.bulb = bulb;
                }
                // ---- seberang: bangkai mobil, satu menggantung di bibir patahan; api & asap dari dasar lubang
                var hang = new GameObject("HangingCar").transform; hang.SetParent(root, false); hang.position = At(10.2f, 8.2f); hang.rotation = Quaternion.Euler(0, 0, into + 188f);
                var car = CarModel.Part(hang, "model", CarModel.Get(CarModel.Grey), CarModel.Mat, Order.Wall + 1); car.localRotation = Quaternion.Euler(0f, -24f, 0f); car.localPosition = new Vector3(0f, 0f, 0.1f);
                CarModel.CreateWreck(root, At(13.4f, 16.4f), into + 18f, 2 + s); Fire.Create(root, At(12.8f, 16.6f), 0.9f, true, false, 0.5f);
                Fire.Create(root, At(6.4f, 13.2f), 0.75f, true, false); Fire.Create(root, At(7.2f, 5.4f), 0.5f, true, false);
                Glow(root, "PitGlow", At(6.6f, 11f), new Color(1f, 0.46f, 0.2f), 8f, 0.75f); Glow(root, "FarGlow", At(12f, 12f), new Color(0.6f, 0.7f, 1f), 11f, 0.4f);
                for (int i = 0; i < 16; i++) Put(root, "Chunk", Scrap(i % 5), At(R(0.2f, 2.2f), R(1f, H - 1f)), R(0, 360));
            }
        }
    }
}
