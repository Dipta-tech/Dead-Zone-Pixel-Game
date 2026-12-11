using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Titik awal (ruangan R1): jalan di belakang pemain tembus ke barat sampai keluar peta (petak '=', tidak bisa diinjak).
    // SUV tempur dengan bumper berduri baru saja menerobos barikade di sana dan berhenti; pemain seolah baru turun darinya.
    public static partial class CampModel
    {
        static Vector2 suvAt; static bool suvPlanned;
        const float SuvRot = 4f;
        static readonly Color Armor = G(64, 68, 58, 0.55f), ArmorD = G(40, 42, 38, 0.5f), Spike = G(150, 154, 156, 0.15f);

        // cat SUV diganti hijau tentara kusam (bagian bodi yang dicat, uv.x = 1)
        static Mesh WarBody()
        {
            if (cache.TryGetValue("WarSuvBody", out var me) && me) return me;
            var src = CarModel.Get(CarModel.Suv); var c = src.colors; var uv = src.uv; var paint = new Color(0.20f, 0.22f, 0.15f);
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) paint = paint.linear;
            Color dark = new Color(0.08f, 0.09f, 0.07f), sand = new Color(0.42f, 0.36f, 0.24f); // kamuflase tiga warna
            if (QualitySettings.activeColorSpace == ColorSpace.Linear) { dark = dark.linear; sand = sand.linear; }
            for (int i = 0; i < c.Length; i++) if (uv[i].x > 0.5f && uv[i].x < 1.5f)
            {
                var v = src.vertices[i]; float n = Mathf.PerlinNoise(v.x * 1.7f + 3f, v.y * 1.7f + v.z * 1.3f), m = Mathf.PerlinNoise(v.x * 2.3f - 7f, v.z * 2.1f + v.y);
                var col = n > 0.58f ? dark : m > 0.62f ? sand : paint; float k = 0.88f + 0.24f * Mathf.PerlinNoise(v.x * 6f, v.y * 6f);
                c[i] = new Color(col.r * k, col.g * k, col.b * k, 0.85f);
            }
            me = Object.Instantiate(src); me.name = "WarSuvBody"; me.colors = c;
            return cache["WarSuvBody"] = me;
        }

        // perlengkapan perang, semuanya mesh 3D: bumper penyeruduk berduri, pelat baja berpaku keling (mat 1 = cat berdebu & berkarat
        // di shader DZCar), jeruji kaca, kerangka atap, lampu sorot, snorkel, dan senapan mesin berat M2 dengan perisai di atap.
        static Mesh WarKit() => Get("WarKit2", b =>
        {
            var s = CarModel.Size(CarModel.Suv); float L = s.x * 0.5f, hw = s.y * 0.5f, H = s.z; var rnd = new System.Random(8); float R(float a, float e) => a + (e - a) * (float)rnd.NextDouble();
            Color Plate(Color c) { var q = Mul(c, R(0.85f, 1.12f)); q.a = c.a; return q; }
            void Rivets(Vector3 a, Vector3 e, int n, Vector3 nor) { for (int i = 0; i < n; i++) CarModel.Ball(b, Vector3.Lerp(a, e, (i + 0.5f) / n) + nor * 0.006f, Vector3.one * 0.016f, Spike, 0f, 6); }
            void Spk(Vector3 a, Vector3 dir, float len, float r) { CarModel.Cyl(b, a - dir * 0.02f, a + dir * len, r, 0.003f, Spike, 8); CarModel.Cyl(b, a - dir * 0.03f, a + dir * 0.02f, r * 1.35f, r * 1.35f, ArmorD, 8); }

            // ---- penyeruduk depan: rangka pipa tebal, pelat miring seperti sekop, dua baris duri
            CarModel.Box(b, P(L + 0.10f, 0, 0.38f), new Vector3(0.18f, s.y * 1.10f, 0.30f), Plate(ArmorD), 1f);
            b.m = Matrix4x4.TRS(P(L + 0.30f, 0, 0.24f), Quaternion.Euler(0, -38f, 0), Vector3.one);
            CarModel.Box(b, Vector3.zero, new Vector3(0.05f, s.y * 1.16f, 0.36f), Plate(Armor), 1f); for (int i = 0; i < 5; i++) CarModel.Box(b, new Vector3(-0.03f, Mathf.Lerp(-hw, hw, i / 4f) * 1.05f, 0), new Vector3(0.03f, 0.05f, 0.36f), ArmorD, 1f);
            b.m = Matrix4x4.identity;
            foreach (int sd in new[] { -1, 1 })
            {
                Tube(b, P(L + 0.16f, sd * hw * 0.55f, 0.36f), P(L + 0.02f, sd * hw * 0.55f, 0.98f), 0.042f, ArmorD, 10);
                Tube(b, P(L + 0.18f, sd * hw * 1.04f, 0.36f), P(L + 0.04f, sd * hw * 0.80f, 0.90f), 0.036f, ArmorD, 10);
                Tube(b, P(L + 0.02f, sd * hw * 0.55f, 0.98f), P(L - 0.10f, sd * hw * 0.92f, 1.02f), 0.036f, ArmorD, 10);
                for (int i = 0; i < 3; i++) Spk(P(L - 0.35f + i * 0.33f, sd * (hw + 0.02f), 0.74f), new Vector3(0.25f, sd, -0.15f).normalized, 0.20f, 0.028f); // duri di spatbor
            }
            Tube(b, P(L + 0.02f, -hw * 0.6f, 0.98f), P(L + 0.02f, hw * 0.6f, 0.98f), 0.042f, ArmorD, 10); Tube(b, P(L + 0.10f, -hw * 0.95f, 0.66f), P(L + 0.10f, hw * 0.95f, 0.66f), 0.036f, ArmorD, 10);
            for (int i = 0; i < 9; i++) { float y = Mathf.Lerp(-hw * 1.02f, hw * 1.02f, i / 8f); Spk(P(L + 0.36f, y, 0.30f + (i % 2) * 0.10f), new Vector3(1f, y * 0.12f, (i % 2) * 0.05f).normalized, i % 2 == 0 ? 0.50f : 0.38f, 0.048f); }
            for (int i = 0; i < 5; i++) { float y = Mathf.Lerp(-hw * 0.8f, hw * 0.8f, i / 4f); Spk(P(L + 0.11f, y, 0.66f), new Vector3(1f, y * 0.1f, 0.12f).normalized, 0.32f, 0.034f); }
            foreach (int sd in new[] { -1, 1 }) { CarModel.Cyl(b, P(L + 0.20f, sd * hw * 0.78f, 0.56f), P(L + 0.26f, sd * hw * 0.78f, 0.56f), 0.065f, 0.065f, ArmorD, 12, new Color(1.6f, 1.5f, 1.2f)); } // lampu kabut

            // ---- pelat kap mesin & pintu, paku keling, jeruji jendela samping
            CarModel.Box(b, P(0.92f, 0, 0.805f), new Vector3(0.95f, s.y * 0.82f, 0.025f), Plate(Armor), 1f); Rivets(P(0.48f, -hw * 0.8f, 0.82f), P(1.36f, -hw * 0.8f, 0.82f), 7, Vector3.back); Rivets(P(0.48f, hw * 0.8f, 0.82f), P(1.36f, hw * 0.8f, 0.82f), 7, Vector3.back);
            CarModel.Box(b, P(1.05f, 0, 0.84f), new Vector3(0.36f, 0.40f, 0.08f), ArmorD, 1f); // lubang udara
            foreach (int sd in new[] { -1, 1 })
            {
                for (int k = 0; k < 3; k++) { float x0 = -1.25f + k * 0.62f; CarModel.Box(b, P(x0 + 0.29f, sd * (hw + 0.028f), 0.52f), new Vector3(0.56f, 0.03f, 0.34f), Plate(Armor), 1f); Rivets(P(x0 + 0.04f, sd * (hw + 0.044f), 0.66f), P(x0 + 0.54f, sd * (hw + 0.044f), 0.66f), 5, new Vector3(0, sd, 0)); }
                CarModel.Box(b, P(-0.1f, sd * (hw + 0.05f), 0.30f), new Vector3(s.x * 0.70f, 0.06f, 0.10f), ArmorD, 1f); // pijakan samping
                for (int i = 0; i < 4; i++) Spk(P(-1.0f + i * 0.55f, sd * (hw + 0.08f), 0.30f), new Vector3(0, sd, 0.05f), 0.16f, 0.022f);
                for (int i = 0; i < 7; i++) { float x = Mathf.Lerp(-1.15f, 0.2f, i / 6f); Tube(b, P(x, sd * (hw * 0.93f + 0.03f), 0.82f), P(x, sd * (hw * 0.86f + 0.03f), 1.22f), 0.014f, ArmorD, 6); } // jeruji jendela
                Tube(b, P(-1.2f, sd * (hw * 0.92f + 0.03f), 1.0f), P(0.25f, sd * (hw * 0.90f + 0.03f), 1.0f), 0.016f, ArmorD, 6);
            }
            // jeruji kaca depan
            b.m = Matrix4x4.TRS(P(0.50f, 0, 1.03f), Quaternion.Euler(0, 52f, 0), Vector3.one);
            for (int i = 0; i < 9; i++) CarModel.Box(b, new Vector3(0, Mathf.Lerp(-hw * 0.82f, hw * 0.82f, i / 8f), -0.035f), new Vector3(0.44f, 0.02f, 0.02f), ArmorD);
            CarModel.Box(b, new Vector3(0.1f, 0, -0.035f), new Vector3(0.025f, s.y * 0.84f, 0.025f), ArmorD); CarModel.Box(b, new Vector3(-0.12f, 0, -0.035f), new Vector3(0.025f, s.y * 0.84f, 0.025f), ArmorD);
            b.m = Matrix4x4.identity;

            // ---- kerangka atap, lampu sorot LED, snorkel, antena
            foreach (int sd in new[] { -1, 1 }) { Tube(b, P(-1.25f, sd * hw * 0.86f, H + 0.10f), P(0.18f, sd * hw * 0.86f, H + 0.10f), 0.028f, ArmorD, 8); Tube(b, P(-1.36f, sd * hw * 0.9f, 0.82f), P(-1.25f, sd * hw * 0.86f, H + 0.10f), 0.026f, ArmorD, 8); Tube(b, P(0.30f, sd * hw * 0.86f, 0.98f), P(0.18f, sd * hw * 0.86f, H + 0.10f), 0.026f, ArmorD, 8); }
            foreach (float x in new[] { -1.25f, 0.18f }) Tube(b, P(x, -hw * 0.86f, H + 0.10f), P(x, hw * 0.86f, H + 0.10f), 0.028f, ArmorD, 8);
            CarModel.Box(b, P(0.20f, 0, H + 0.18f), new Vector3(0.09f, s.y * 0.74f, 0.10f), Black);
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(0.25f, Mathf.Lerp(-hw * 0.62f, hw * 0.62f, i / 5f), H + 0.18f), new Vector3(0.01f, 0.13f, 0.06f), new Color(1.6f, 1.55f, 1.3f), 3f);
            Tube(b, P(0.70f, hw + 0.04f, 0.70f), P(0.55f, hw + 0.04f, 1.38f), 0.05f, Black, 10); CarModel.Box(b, P(0.55f, hw + 0.04f, 1.42f), new Vector3(0.14f, 0.11f, 0.08f), Black); // snorkel
            Tube(b, P(-1.2f, -hw * 0.8f, H + 0.1f), P(-1.32f, -hw * 0.8f, H + 1.2f), 0.008f, Black, 4);
            // jeriken & karung di bagian belakang atap
            CarModel.Box(b, P(-1.05f, hw * 0.45f, H + 0.25f), new Vector3(0.26f, 0.16f, 0.30f), G(70, 84, 46, 0.7f), 1f); CarModel.Box(b, P(-1.05f, hw * 0.10f, H + 0.25f), new Vector3(0.26f, 0.16f, 0.30f), G(150, 40, 30, 0.7f), 1f);
            CarModel.Ball(b, P(-1.05f, -hw * 0.45f, H + 0.18f), new Vector3(0.16f, 0.22f, 0.09f), G(112, 104, 72));

            // ---- senapan mesin berat di atap, berputar sedikit ke kanan
            CarModel.Cyl(b, P(-0.45f, 0, H + 0.01f), P(-0.45f, 0, H + 0.08f), 0.36f, 0.34f, ArmorD, 22); // cincin palka penembak
            Tube(b, P(-0.45f, 0, H + 0.08f), P(-0.45f, 0, H + 0.42f), 0.05f, ArmorD, 10);
            b.m = Matrix4x4.TRS(P(-0.45f, 0, H + 0.46f), Quaternion.Euler(0, 0, -16f), Vector3.one);
            CarModel.Box(b, new Vector3(0.04f, 0, 0), new Vector3(0.26f, 0.12f, 0.06f), ArmorD);                                     // dudukan
            CarModel.Box(b, new Vector3(0.02f, 0, -0.12f), new Vector3(0.46f, 0.13f, 0.15f), G(46, 48, 46, 0.35f));                 // badan senapan
            CarModel.Box(b, new Vector3(0.02f, 0, -0.205f), new Vector3(0.40f, 0.11f, 0.02f), G(60, 62, 60, 0.3f));
            Tube(b, new Vector3(0.25f, 0, -0.13f), new Vector3(0.62f, 0, -0.13f), 0.045f, G(52, 54, 52, 0.3f), 12);              // selubung laras berlubang
            for (int i = 0; i < 6; i++) CarModel.Cyl(b, new Vector3(0.29f + i * 0.055f, 0, -0.13f), new Vector3(0.31f + i * 0.055f, 0, -0.13f), 0.05f, 0.05f, Black, 12);
            Tube(b, new Vector3(0.62f, 0, -0.13f), new Vector3(1.20f, 0, -0.13f), 0.022f, G(40, 40, 42, 0.2f), 10);
            CarModel.Cyl(b, new Vector3(1.18f, 0, -0.13f), new Vector3(1.30f, 0, -0.13f), 0.036f, 0.04f, Black, 10);                // peredam nyala
            CarModel.Cyl(b, new Vector3(0.66f, 0, -0.13f), new Vector3(0.72f, 0, -0.13f), 0.04f, 0.04f, ArmorD, 10);
            foreach (int sd in new[] { -1, 1 }) Tube(b, new Vector3(-0.22f, 0, -0.12f), new Vector3(-0.33f, sd * 0.07f, -0.10f), 0.018f, ArmorD, 6); // gagang ganda
            foreach (int sd in new[] { -1, 1 }) CarModel.Box(b, new Vector3(-0.34f, sd * 0.08f, -0.10f), new Vector3(0.05f, 0.03f, 0.09f), Black);
            CarModel.Box(b, new Vector3(0.0f, -0.16f, -0.07f), new Vector3(0.24f, 0.12f, 0.16f), Olive, 1f); CarModel.Box(b, new Vector3(0.0f, -0.16f, -0.155f), new Vector3(0.25f, 0.13f, 0.02f), ArmorD); // kotak amunisi
            for (int i = 0; i < 7; i++) { float a = i / 6f; CarModel.Box(b, new Vector3(-0.08f + a * 0.12f, -0.10f + a * 0.06f, -0.16f - Mathf.Sin(a * Mathf.PI) * 0.03f), new Vector3(0.022f, 0.05f, 0.022f), G(190, 150, 60, 0.15f)); } // sabuk peluru
            // perisai baja: tengah + dua sayap miring, celah bidik
            CarModel.Box(b, new Vector3(0.24f, 0, -0.20f), new Vector3(0.025f, 0.46f, 0.36f), Plate(Armor), 1f); CarModel.Box(b, new Vector3(0.235f, 0, -0.14f), new Vector3(0.03f, 0.10f, 0.05f), Black);
            foreach (int sd in new[] { -1, 1 })
            {
                var wing = Matrix4x4.TRS(new Vector3(0.18f, sd * 0.36f, -0.20f), Quaternion.Euler(0, 0, sd * 30f), Vector3.one); var keep = b.m; b.m = keep * wing;
                CarModel.Box(b, Vector3.zero, new Vector3(0.025f, 0.28f, 0.34f), Plate(Armor), 1f); b.m = keep;
            }
            Rivets(new Vector3(0.256f, -0.2f, -0.36f), new Vector3(0.256f, 0.2f, -0.36f), 6, Vector3.right);
            b.m = Matrix4x4.identity;

            // ---- belakang: bumper berduri, ban serep, rantai
            CarModel.Box(b, P(-L - 0.06f, 0, 0.38f), new Vector3(0.12f, s.y * 1.02f, 0.18f), ArmorD, 1f);
            for (int i = 0; i < 5; i++) Spk(P(-L - 0.12f, Mathf.Lerp(-hw * 0.9f, hw * 0.9f, i / 4f), 0.38f), Vector3.left, 0.20f, 0.03f);
            CarModel.Cyl(b, P(-L - 0.04f, 0.18f, 0.80f), P(-L - 0.24f, 0.18f, 0.80f), 0.30f, 0.30f, G(30, 30, 32), 20, G(60, 62, 64, 0.4f));
            for (int i = 0; i < 10; i++) { float a = i * 0.36f; CarModel.Ball(b, P(-L - 0.30f, -0.35f + Mathf.Cos(a) * 0.06f, 0.70f - i * 0.04f), new Vector3(0.022f, 0.022f, 0.012f), Spike, 0f, 6); } // rantai tergantung
        });

        // dipanggil sebelum properti kota disebar: kunci petak tempat SUV parkir
        public static void PlanStart(Level lv)
        {
            suvPlanned = false; var r = lv.RoomById("R1"); if (r == null) return;
            var e = Level.Cell(new Vector2(r.interior.xMin - 1f, r.interior.center.y)); if (lv.At(e.x, e.y) != '=') return;
            Vector2 start = Vector2.zero;
            for (int x = 0; x < lv.W; x++) for (int y = 0; y < lv.H; y++) if (lv.At(x, y) == 'P') start = Level.Center(x, y);
            suvAt = start + new Vector2(-4.4f, 0.2f);
            for (int x = Mathf.FloorToInt(suvAt.x - 2f); x <= suvAt.x + 2f; x++)
                for (int y = Mathf.FloorToInt(suvAt.y - 1f); y <= suvAt.y + 1f; y++) if (lv.At(x, y) == '.') lv.grid[x, y] = 'c';
            suvPlanned = true;
        }

        public static void BuildStart(Level lv, Transform parent)
        {
            if (!suvPlanned) return;
            var r = lv.RoomById("R1"); var root = new GameObject("StartRoad").transform; root.SetParent(parent, false);
            var rnd = new System.Random(41); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            float edge = r.interior.xMin, cy = r.interior.center.y; int y0 = (int)cy - 8, y1 = (int)cy + 8;

            // dinding tak terlihat di bekas barikade (jalan di belakangnya tidak bisa dimasuki)
            var wall = new GameObject("StartBlock").transform; wall.SetParent(root, false); wall.position = new Vector2(edge - 1f, cy); Solid(wall, new Vector2(2f, y1 - y0 + 2f), Layers.Fence);

            // ---- barikade beton yang diterobos: sebagian masih berbaris, yang di jalur SUV terlempar
            for (float y = y0 + 1.2f; y < y1 - 0.8f; y += 2.4f)
            {
                bool hit = Mathf.Abs(y - suvAt.y) < 2.6f;
                if (hit) continue; // celah yang diterobos SUV: jalur karakter masuk
                var t = Put(root, "Jersey", Jersey(rnd.Next(3)), new Vector2(edge - (hit ? R(0.3f, 1.6f) : 1.3f), y + (hit ? R(-0.6f, 0.6f) : 0f)), 90f + (hit ? R(-55f, 55f) : R(-4f, 4f)));
                if (hit && rnd.Next(2) == 0) { var m = t.Find("model"); m.localRotation = Quaternion.Euler(80f, 0f, 0f); m.localPosition = new Vector3(0f, 0f, -0.28f); }
            }
            for (int i = 0; i < 10; i++) Put(root, "Chunk", Scrap(i % 5), new Vector2(edge + R(-2.5f, 2.2f), suvAt.y + R(-2.5f, 2.5f)), R(0, 360));

            // ---- SUV tempur, mesin masih menyala
            var car = CarModel.Create(root, "WarSuv", CarModel.Suv, suvAt, SuvRot); var body = car.transform.Find("body");
            body.GetComponent<MeshFilter>().sharedMesh = WarBody(); CarModel.Part(body, "kit", WarKit(), CarModel.Mat, Order.Wall + 1);
            var fwd = (Vector2)(Quaternion.Euler(0, 0, SuvRot) * Vector3.right); var side = new Vector2(-fwd.y, fwd.x); float L = CarModel.Size(CarModel.Suv).x * 0.5f;
            var beam = LightKit.Make("Headlights", car.transform, Light2D.LightType.Point); beam.transform.position = suvAt + fwd * (L + 0.3f); beam.transform.up = fwd;
            beam.color = new Color(1f, 0.92f, 0.74f); beam.pointLightOuterRadius = 16f; beam.pointLightInnerRadius = 2f; beam.pointLightOuterAngle = 110f; beam.pointLightInnerAngle = 60f; beam.falloffIntensity = 0.45f; beam.intensity = 2.1f;
            var fill = LightKit.Make("HeadFill", car.transform, Light2D.LightType.Point); fill.transform.position = suvAt + fwd * (L + 2.2f); // pendar lebar di depan mobil
            fill.color = new Color(1f, 0.9f, 0.72f); fill.pointLightOuterRadius = 7f; fill.pointLightInnerRadius = 1.5f; fill.falloffIntensity = 0.55f; fill.intensity = 0.9f;
            foreach (int s in new[] { -1, 1 })
            {
                var g = Art.MakeSprite("HeadGlow", car.transform, Art.SoftGlow, Order.Overhead, Art.Additive); g.transform.position = new Vector3(0, 0, -0.62f) + (Vector3)(suvAt + fwd * (L + 0.05f) + side * (s * 0.48f));
                g.transform.rotation = View.Upright; g.transform.localScale = Vector3.one * 0.75f; g.color = new Color(1f, 0.92f, 0.75f, 0.85f);
            }
            var bl = Art.MakeSprite("Hazard", car.transform, Art.SoftGlow, Order.Overhead, Art.Additive); bl.transform.position = new Vector3(0, 0, -0.7f) + (Vector3)(suvAt - fwd * (L + 0.05f) + side * 0.55f);
            var br = Art.MakeSprite("Hazard", car.transform, Art.SoftGlow, Order.Overhead, Art.Additive); br.transform.position = new Vector3(0, 0, -0.7f) + (Vector3)(suvAt - fwd * (L + 0.05f) - side * 0.55f);
            foreach (var h in new[] { bl, br }) { h.transform.rotation = View.Upright; h.transform.localScale = Vector3.one * 0.38f; h.color = new Color(1f, 0.6f, 0.12f); }
            foreach (var h in new[] { bl, br })
            {   // lampu hazard kuning berkedip di kedua sudut belakang
                var hz = Glow(root, "HazardLight", (Vector2)h.transform.position - fwd * 0.3f, new Color(1f, 0.58f, 0.14f), 2.6f, 0.8f);
                var fx = hz.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Blink; fx.a = hz; fx.baseA = 0.8f; fx.bulb = h;
            }

            // bekas ban dari jalan di belakang sampai ke SUV
            foreach (int s in new[] { -1, 1 })
            {
                var a = new Vector2(edge - 9f, suvAt.y + s * 0.5f - 0.5f); var e = suvAt - fwd * L + side * (s * 0.5f); var m = (a + e) * 0.5f; var d = e - a;
                var tr = Art.MakeSprite("Skid", root, Art.SoftGlow, Order.Scorch); tr.transform.position = m; tr.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                tr.transform.localScale = new Vector3(d.magnitude * 1.1f, 0.2f, 1f); tr.color = new Color(0f, 0f, 0f, 0.5f);
            }

            // ---- jalan di belakang: bangkai mobil & api, supaya terasa baru saja dilewati
            CarModel.CreateWreck(root, new Vector2(-4.5f, cy + 4.6f), 160f, 3); Fire.Create(root, new Vector2(-4f, cy + 4.8f), 0.8f, true, false, 0.5f);
            CarModel.Create(root, "Car", CarModel.BurntSedan, new Vector2(1.2f, cy - 5.2f), -24f);
            Fire.Create(root, new Vector2(-9f, cy - 2f), 0.6f, true, false);
        }
    }
}
