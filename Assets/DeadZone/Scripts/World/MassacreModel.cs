using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Zona pembantaian: ruas panjang di ujung Corridor B (ruangan "R9" di peta). Dari timur ke barat:
    // gerombolan zombie -> ladang mayat warga sipil, 5 mobil polisi terbakar, bangkai helikopter -> kawat silet & karung pasir ->
    // pos militer: 3 truk suplai, tenda, peti, prajurit M60 ('J'), senjata M60 ('G'), dan kartu akses LV 2 ('b').
    // Posisi di bawah memakai (u, v) = jarak dari sudut barat daya ruangan, dalam sel.
    public static partial class CampModel
    {
        internal const float LineU = 43.3f;                       // garis karung pasir; di baratnya pos militer
        public const float SafeU = 52f;                  // zombie tidak disebar di barat garis ini
        static readonly Color Army = G(80, 88, 54, 0.75f), ArmyD = G(54, 60, 38, 0.8f), Canvas = G(112, 106, 74), CanvasD = G(70, 66, 48), Tyre = G(30, 30, 32), Glassy = G(22, 32, 38, 0f), Lampy = G(232, 226, 200, 0.6f);

        static readonly Vector3[] Trucks = { new Vector3(9f, 19.8f, 4f), new Vector3(18.6f, 20.1f, 177f), new Vector3(11f, 3.5f, -5f),
            new Vector3(-9.8f, 15.0f, 3f), new Vector3(-10.0f, 18.8f, -2f), new Vector3(-9.6f, 22.6f, 4f), new Vector3(-3.6f, 31.2f, 182f), new Vector3(-10.6f, 31.0f, 176f) }; // taman kendaraan di barat; z = arah (derajat)
        static readonly int[] TruckKind = { 0, 1, 2, 1, 0, 3, 0, 1 }; // 3 = truk tangki bahan bakar
        static readonly Vector3[] Police = { new Vector3(55.4f, 19.2f, 98f), new Vector3(55.8f, 5.4f, 74f), new Vector3(66.5f, 4.2f, 14f), new Vector3(69.4f, 19.2f, -28f), new Vector3(77f, 11.5f, 96f), new Vector3(57.4f, 27.6f, 24f), new Vector3(71f, 29.2f, 158f), new Vector3(82f, 25.4f, 100f) };
        static readonly Vector3 Heli = new Vector3(60f, 13.6f, 24f), HeliTail = new Vector3(55.2f, 10.4f, 62f);
        static readonly Vector3[] ArmyTents = { new Vector3(27.8f, 31.0f, 0), new Vector3(33.2f, 31.1f, 1), new Vector3(38.6f, 31.0f, 0), new Vector3(3.6f, 7.6f, 2), new Vector3(26.4f, 3.0f, 0), new Vector3(21.9f, 2.3f, 2), new Vector3(-12.8f, 8.7f, 0), new Vector3(-7.4f, 8.9f, 2), new Vector3(-2.0f, 8.8f, 0) }; // z = jenis
        static readonly Vector3[] Stacks = { new Vector3(3.2f, 17.4f, 0), new Vector3(22f, 16.9f, 8f), new Vector3(25.6f, 9.4f, -6f), new Vector3(18.2f, 7f, 4f), new Vector3(8.2f, 10.2f, 90f), new Vector3(-13.6f, 26.6f, 90f), new Vector3(1.6f, 24.6f, 4f), new Vector3(23.6f, 24.6f, 88f) };
        static readonly Vector3[] Pallets = { new Vector3(13.6f, 12.2f, 3f), new Vector3(34.6f, 16.6f, -4f), new Vector3(38.4f, 24.6f, 92f), new Vector3(-4.6f, 21.4f, 3f), new Vector3(-4.8f, 17.6f, -4f) };
        // Garis pertahanan dari timur (arah zombie) ke barat: gulungan kawat berduri besar (RazorWire.cs), karung pasir depan, karung pasir utama, lalu pagar besi
        // beraliran listrik (ElectricFence.cs) yang menyatu dengan gedung di utara & selatan; satu-satunya jalan masuk gerbang tengah.
        const float RazorU = 7.4f, FrontU = 4.9f;        // jarak kawat berduri & karung pasir depan dari LineU
        static readonly Vector3[] Lines = { new Vector3(LineU + 2.2f, 2.1f, 88f), new Vector3(LineU + 2.2f, 7.1f, 91f), new Vector3(LineU + 2.2f, 16.9f, 89f), new Vector3(LineU + 2.15f, 21.9f, 92f), new Vector3(LineU + 2.25f, 26.9f, 88f), new Vector3(LineU + 2.2f, 31.9f, 91f) };
        // karung pasir di dalam pos: sarang M60, lapis kedua, dan pelindung peti & kartu
        static readonly Vector3[] Nests = { new Vector3(40.5f, 12.0f, 92f), new Vector3(37.4f, 16.2f, 96f), new Vector3(37.6f, 4.0f, 84f), new Vector3(29f, 12.6f, 4f), new Vector3(24.2f, 7f, 92f), new Vector3(7.2f, 12.6f, 88f), new Vector3(4.2f, 15.2f, 2f), new Vector3(4.4f, 10f, -3f), new Vector3(14.9f, 5f, 88f), new Vector3(38.9f, 21.2f, 94f), new Vector3(36.3f, 28.0f, 12f), new Vector3(24.4f, 28.0f, 90f) };
        static readonly Vector2 ArmyFire = new Vector2(21f, 12.2f);
        static readonly Vector2 SouthFire = new Vector2(-7.2f, 4.0f); // api unggun perkemahan warga sipil

        // titik nol (u, v): sudut barat daya pos yang lama. Peta diperluas 16 unit ke barat (u negatif), 10 ke utara (v sampai 34) &
        // 16 ke timur (u sampai 132); dengan titik nol ini semua posisi lama tetap berlaku.
        public const float West = 16f;
        internal static Vector2 O(Level lv) => lv.massacre.min + new Vector2(West, 0f);

        // Dipanggil sebelum properti kota disebar: kunci petak semua benda besar.
        public static bool PlanMassacre(Level lv)
        {
            ResetFence(); lv.massacre = default; var room = lv.RoomById("R9"); if (room == null || room.interior.width < 100f) return false;
            lv.massacre = room.interior; var o = O(lv);
            void Lock(Vector2 at, float w, float h, float rot)
            {
                float a = rot * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), R = Mathf.Sqrt(w * w + h * h) * 0.5f + 1f; at += o;
                for (int x = Mathf.FloorToInt(at.x - R); x <= at.x + R; x++)
                    for (int y = Mathf.FloorToInt(at.y - R); y <= at.y + R; y++)
                    {
                        var d = new Vector2(x + 0.5f, y + 0.5f) - at; float u = d.x * c + d.y * s, v = -d.x * s + d.y * c;
                        if (Mathf.Abs(u) > w * 0.5f + 0.3f || Mathf.Abs(v) > h * 0.5f + 0.3f) continue;
                        char q = lv.At(x, y); if (q == '.' || q == 'w' || q == 'q' || q == 'T') lv.grid[x, y] = 'c';
                    }
            }
            foreach (var t in Trucks) Lock(t, 5.6f, 2.1f, t.z);
            foreach (var t in Police) Lock(t, 3.2f, 1.4f, t.z);
            Lock(Heli, 5.2f, 2.2f, Heli.z); Lock(HeliTail, 2.8f, 0.8f, HeliTail.z);
            foreach (var t in ArmyTents) Lock(t, 3.3f, 2.5f, 0f);
            foreach (var t in Stacks) Lock(t, 1.9f, 0.9f, t.z);
            foreach (var t in Pallets) Lock(t, 2.2f, 1.2f, t.z);
            foreach (var t in Lines) { Lock(t, 3.7f, 0.5f, t.z); Lock(new Vector2(LineU + RazorU, t.y), RazorLen, RazorW, 90f); Lock(new Vector2(LineU + FrontU, t.y), 3.3f, 0.4f, 90f); }
            LockFence((at, w, h, rot) => Lock(at, w, h, rot));
            foreach (var t in Nests) Lock(t, 2.3f, 0.4f, t.z);
            Lock(ArmyFire, 1.2f, 1.2f, 0f);
            Lock(SouthFire, 1.2f, 1.2f, 0f); foreach (var t in Tanks) Lock(t, TankL + 0.2f, TankW + 0.2f, t.z); LockHospital((at, w, h, rot) => Lock(at, w, h, rot));
            LockTowers(lv); LockArmory(lv);
            return true;
        }

        static void Grounded(Transform root, string n, Sprite s, Vector2 pos, float rot, float scale, int order, Color c)
        {
            var g = Art.MakeSprite(n, root, s, order); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, 0, rot); g.transform.localScale = Vector3.one * scale; g.color = c;
        }
        internal static Sprite Body(string file)
        {
            var tex = Resources.Load<Texture2D>("Art/hd/v3/" + file); if (!tex) return null;
            int sz = tex.height - 16; return Sprite.Create(tex, new Rect(8, 8, sz, sz), new Vector2(0.5f, 0.42f), 128f, 0, SpriteMeshType.FullRect);
        }
        static Light2D Glow(Transform root, string n, Vector2 p, Color c, float r, float k)
        {
            var l = LightKit.Make(n, root, Light2D.LightType.Point); l.transform.position = p; l.color = c; l.pointLightOuterRadius = r; l.pointLightInnerRadius = r * 0.12f; l.intensity = k; l.falloffIntensity = 0.6f; return l;
        }

        public static void BuildMassacre(Level lv, Transform parent)
        {
            var root = new GameObject("MassacreZone").transform; root.SetParent(parent, false);
            lineParts.Clear(); breached = 0; ResetFence();
            var o = O(lv); var rnd = new System.Random(77); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            Vector2 At(float u, float v) => o + new Vector2(u, v);

            // ---- pos militer: truk suplai, tenda, peti, api unggun
            for (int i = 0; i < Trucks.Length; i++)
            {
                var t = Put(root, "ArmyTruck", Truck(TruckKind[i]), o + (Vector2)Trucks[i], Trucks[i].z); Solid(t, new Vector2(5.5f, 1.95f), Layers.Wall);
                ShadowKit.Rect(t, new Rect(t.position.x - 2.7f, t.position.y - 0.9f, 5.4f, 1.8f));
            }
            var hood = (Vector2)(Quaternion.Euler(0, 0, Trucks[2].z) * new Vector3(2.05f, 0)); Fire.Create(root, o + (Vector2)Trucks[2] + hood, 0.34f, true, false, 1.3f); // truk ketiga mogok berasap
            foreach (var q in ArmyTents)
            {
                var t = Put(root, "ArmyTent", Tent((int)q.z), o + (Vector2)q, R(-3f, 3f)); Solid(t, new Vector2(3.3f, 2.5f), Layers.Wall); ShadowKit.Rect(t, new Rect(t.position.x - 1.25f, t.position.y - 0.7f, 2.5f, 1.8f));
                Glow(root, "TentLamp", (Vector2)t.position + new Vector2(0, -1.7f), new Color(1f, 0.74f, 0.4f), 3.4f, 1.0f);
            }
            foreach (var q in Stacks) Solid(Put(root, "Supplies", Supplies(), o + (Vector2)q, q.z), new Vector2(1.9f, 0.9f), Layers.Fence);
            for (int i = 0; i < Pallets.Length; i++) Solid(Put(root, "AmmoPallet", Pallet(i), o + (Vector2)Pallets[i], Pallets[i].z), new Vector2(2.2f, 1.2f), Layers.Fence);
            Solid(Put(root, "Campfire", Campfire(), o + ArmyFire), new Vector2(1.2f, 1.0f), Layers.Fence); Fire.Create(root, o + ArmyFire, 0.62f, true, true, 0.10f);
            Solid(Put(root, "Campfire", Campfire(), o + SouthFire), new Vector2(1.2f, 1.0f), Layers.Fence); Fire.Create(root, o + SouthFire, 0.55f, true, true, 0.10f); Glow(root, "CampfireGlow", o + SouthFire, new Color(1f, 0.56f, 0.22f), 6.5f, 1.2f);
            foreach (var q in new[] { ArmyFire, SouthFire }) { Put(root, "Log", Log(), o + q + new Vector2(-1.8f, -0.2f), 74f); Put(root, "Log", Log(), o + q + new Vector2(1.8f, -0.3f), -70f); }
            foreach (var q in new[] { new Vector3(38.3f, 19.0f, 0), new Vector3(38.9f, 18.7f, 1), new Vector3(5.6f, 15.4f, 1), new Vector3(15.8f, 16.9f, 0), new Vector3(28.2f, 10.6f, 1), new Vector3(-13.9f, 20.6f, 1), new Vector3(-13.2f, 19.95f, 1), new Vector3(-13.8f, 13.0f, 0), new Vector3(-0.4f, 28.4f, 1), new Vector3(24.8f, 22.6f, 0) }) Put(root, "Drum", Drum((int)q.z), At(q.x, q.y));
            Put(root, "GunCrate", GunCrate(), At(32.6f, 16.7f), -8f); // digeser ke belakang-kanan supaya tidak menutupi M60 (u 30,5, v 14,5)
            BuildArmory(root, o); // rak & peti senjata hiasan di sekitar M60 (ArmoryModel.cs)
            Put(root, "PostSign", Board("POS MILITER", "KOTA TIMUR"), At(39.7f, 19.55f), 1f);
            Put(root, "MilitarySign", Sign("AREA", "MILITER"), At(54.0f, 16.0f), -3f); // papan kayu di luar gerbang, seperti papan kamp survivor
            Glow(root, "CampfireGlow", o + ArmyFire, new Color(1f, 0.56f, 0.22f), 7f, 1.3f);
            // penerangan umum pos: lima lampu lebar yang rata (redup di tepi saja), supaya tank, tenda, dan truk terbaca tanpa senter
            foreach (var q in new[] { new Vector4(20f, 11f, 19f, 0.50f), new Vector4(-6f, 15f, 19f, 0.50f), new Vector4(30f, 26f, 17f, 0.50f), new Vector4(36f, 9f, 14f, 0.46f), new Vector4(8f, 24f, 16f, 0.46f) })
            { var l = Glow(root, "PostGlow", At(q.x, q.y), new Color(0.92f, 0.90f, 0.88f), q.z, q.w); l.falloffIntensity = 0.35f; l.pointLightInnerRadius = q.z * 0.35f; }
            Glow(root, "KeyGlow", At(4.5f, 12.5f), new Color(0.35f, 0.6f, 1f), 3.2f, 0.9f);
            // komandan pos yang gugur di samping kartu akses LV 2: seolah kartunya terlepas dari tangan pemiliknya
            var fallen = Body("korban_8");
            if (fallen)
            {
                var fp = At(5.8f, 12.9f);
                Grounded(root, "BloodPool", Art.Frame("blood_big", 1), fp + new Vector2(0.15f, 0.35f), 40f, 1.6f, Order.Blood, new Color(0.62f, 0.55f, 0.55f));
                Grounded(root, "BloodPool", Art.Frame("blood_small", 2), At(4.9f, 12.3f), 110f, 1.0f, Order.Blood, new Color(0.62f, 0.55f, 0.55f));
                Grounded(root, "BloodPool", Art.Frame("blood_small", 4), At(6.6f, 11.6f), 200f, 0.9f, Order.Blood, new Color(0.55f, 0.48f, 0.48f));
                Grounded(root, "BloodPool", Art.Frame("blood_big", 0), fp + new Vector2(-0.5f, -0.3f), 175f, 1.15f, Order.Blood, new Color(0.5f, 0.42f, 0.42f)); // darah menghitam di bawah badan
                // jejak seretan darah: dia menyeret badannya yang terluka sebelum roboh di samping kartunya
                for (int i = 1; i <= 7; i++)
                    Grounded(root, "BloodTrail", Art.Frame("blood_small", i % 6), fp + new Vector2(0.45f * i, 0.2f * i + 0.12f * Mathf.Sin(i * 1.7f)), 20f + i * 47f, Mathf.Lerp(0.85f, 0.45f, i / 7f), Order.Blood, new Color(0.6f, 0.5f, 0.5f, Mathf.Lerp(0.95f, 0.6f, i / 7f)));
                // cipratan di sekitar badan dan tetesan kecil di dekat kartu (tanpa menutupi kartunya)
                for (int i = 0; i < 5; i++) Grounded(root, "BloodSplat", Art.Frame("blood_small", (i * 2 + 1) % 6), fp + new Vector2(Mathf.Cos(i * 1.3f + 0.4f), Mathf.Sin(i * 1.3f + 0.4f)) * (1.1f + 0.15f * i), i * 73f, 0.55f, Order.Blood, new Color(0.62f, 0.55f, 0.55f));
                for (int i = 0; i < 3; i++) Grounded(root, "BloodDrop", Art.Frame("blood_small", i + 3), At(4.5f, 12.5f) + new Vector2(0.75f + 0.25f * i, -0.6f + 0.45f * i), i * 120f, 0.3f, Order.Blood, new Color(0.62f, 0.55f, 0.55f));
                var g = Art.MakeSprite("FallenCommander", root, fallen, Order.Corpse); g.transform.position = fp; g.transform.rotation = Quaternion.Euler(0, 0, -62f);
                g.color = new Color(0.86f, 0.84f, 0.84f);
                // versi 3D: tentara tewas tergeletak (gambar datar disembunyikan di kamera 3D)
                if (Body3DKit.Actors3D) { var c3 = Corpse3DProp.Make(root, fp, 118f, Body3DKit.Civilian(8), new System.Random(77)); // korban_8: komandan pos yang gugur
                c3.AddComponent<Only3D>().Bind(c3.GetComponent<Renderer>(), g); }
            }

            // ---- korban yang sempat dikumpulkan: ditutup kain
            for (int j = 0; j < 2; j++) for (int i = 0; i < 4; i++) Put(root, "CoveredBody", Shroud((i + j * 2) % 3), At(15.6f + i * 1.15f, 2.1f + j * 2.3f), R(-5f, 5f));

            // ---- garis pertahanan: karung pasir, gulungan kawat silet, lampu sorot
            for (int i = 0; i < Lines.Length; i++)
            {
                var q = Lines[i]; var bags = Put(root, "Sandbags", Bags(7, 4), o + (Vector2)q, q.z); Solid(bags, new Vector2(3.8f, 0.5f), Layers.Fence);
                var bbase = Put(root, "SandbagsBase", Bags(7, 2), o + new Vector2(q.x + 0.34f, q.y), q.z + 1.5f);
                var razor = Put(root, "RazorWire", Razor(5 + i), At(LineU + RazorU, q.y), 90f); Solid(razor, new Vector2(RazorLen, RazorW), Layers.Fence); razor.gameObject.AddComponent<RazorWire>();
                var front = Put(root, "SandbagsFront", Bags(6, 3), At(LineU + FrontU, q.y), 90f + (i % 2 == 0 ? 2f : -2f)); Solid(front, new Vector2(3.3f, 0.4f), Layers.Fence);
                lineParts.Add(new[] { bags, bbase, razor, front }); // bisa dijebol zombie saat serbuan kiamat (Breach, GunTower.cs); pagar listrik di belakangnya tidak
            }
            BuildFence(root, o); // pagar besi beraliran listrik (ElectricFence.cs)
            foreach (var q in Nests) Solid(Put(root, "Sandbags", Bags(4, 4), o + (Vector2)q, q.z), new Vector2(2.2f, 0.4f), Layers.Fence);
            foreach (int s in new[] { -1, 1 }) Solid(Put(root, "Sandbags", Bags(4, 4), At(LineU + 1.45f, 12f + s * 2.82f), 0f), new Vector2(2.0f, 0.4f), Layers.Fence); // sayap gerbang: menutup lorong di antara pagar & karung pasir
            for (int i = 0; i < 2; i++)
            {
                var p = At(42.1f, i == 0 ? 9.9f : 18.9f); var t = Put(root, "Floodlight", Floodlight(), p, i == 0 ? 6f : -14f);
                var l = LightKit.Make("FloodBeam", root, Light2D.LightType.Point); l.transform.position = p + new Vector2(0.6f, 0); l.transform.up = Quaternion.Euler(0, 0, i == 0 ? 6f : -14f) * Vector3.right;
                l.color = new Color(0.86f, 0.93f, 1f); l.pointLightOuterRadius = 24f; l.pointLightInnerRadius = 2f; l.pointLightOuterAngle = 62f; l.pointLightInnerAngle = 30f; l.falloffIntensity = 0.55f; l.intensity = 1.0f; l.shadowsEnabled = true; l.shadowIntensity = 0.8f;
                if (i == 1) { var fx = l.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Neon; fx.a = l; fx.baseA = 1.0f; }
            }

            BuildTanks(root, o);    // dua tank tempur: satu di tengah jalan menghadap gerbang, satu di sisi utara (BattleTank.cs)
            BuildHospital(lv, root, o); // rumah sakit lapangan: ambulans, tandu, dokter & perawat (FieldHospital.cs)
            BuildTowers(root, o); // menara senapan mesin mengapit gerbang (GunTower.cs)
            BuildCrowd(lv, root, o); // warga sipil & prajurit pos (CampCrowd.cs)

            // ---- ladang pembantaian
            WreckHeli(root, o, rnd);
            for (int i = 0; i < Police.Length; i++)
            {
                var p = o + (Vector2)Police[i]; float rot = Police[i].z; var go = CarModel.CreateWreck(root, p, rot, i); var fwd = (Vector2)(Quaternion.Euler(0, 0, rot) * Vector3.right);
                Grounded(root, "Scorch", Art.Frame("scorch", 0), p + fwd * 0.4f, R(0, 360), 3.6f, Order.Scorch, Color.white);
                Fire.Create(root, p + fwd * 1.0f, i % 2 == 0 ? 1.15f : 0.8f, true, i < 2, 0.5f); if (i % 2 == 1 && i < 5) Fire.Create(root, p - fwd * 0.35f, 0.6f, false, false, 0.75f);
            }
            // pecahan bodi berserakan
            for (int i = 0; i < 46; i++) { var c = i < 18 ? (Vector2)Heli : (Vector2)Police[i % 8]; Put(root, "Debris", Scrap(i % 5), o + c + new Vector2(R(-5.5f, 5.5f), R(-4f, 4f)), R(0, 360)); }

            // mayat warga sipil: bergerombol di sekitar mobil dan di jalur menuju gerbang
            var dead = new Sprite[8]; for (int i = 0; i < 8; i++) dead[i] = Body("korban_" + i);
            var zed = new Sprite[6]; for (int i = 0; i < 6; i++) zed[i] = Body("zs_walker_" + i * 2 + "_dead");
            var spots = new List<Vector2>();
            void Corpse(Sprite s, float u, float v, int k)
            {
                var p = At(u, v); var c = Level.Cell(p); char q = lv.At(c.x, c.y); if (!s || q == 'c' || Level.IsSolidChar(q)) return;
                foreach (var e in spots) if ((e - p).sqrMagnitude < 1.1f) return; spots.Add(p);
                Grounded(root, "BloodPool", Art.Frame("blood_big", k % 3), p + new Vector2(R(-0.2f, 0.2f), R(-0.2f, 0.2f)), R(0, 360), R(1.0f, 1.6f), Order.Blood, new Color(0.62f, 0.55f, 0.55f));
                var g = Art.MakeSprite("Victim", root, s, Order.Corpse); g.transform.position = p; g.transform.rotation = Quaternion.Euler(0, 0, R(0, 360)); g.flipX = rnd.Next(2) == 0; g.color = new Color(0.86f, 0.84f, 0.84f);
                // versi 3D: warga sipil / zombie mati tergeletak dengan pose acak
                // penampilan sama dengan gambarnya: korban_<n> -> warga ke-n, zs_walker_<2i>_dead -> walker skin 2i
                int zi = System.Array.IndexOf(zed, s), ci = System.Array.IndexOf(dead, s);
                if (!Body3DKit.Actors3D) return;
                var c3 = Corpse3DProp.Make(root, p, R(0, 360), zi >= 0 ? Body3DKit.Zombie("walker", zi * 2) : Body3DKit.Civilian(ci >= 0 ? ci : k), rnd);
                c3.AddComponent<Only3D>().Bind(c3.GetComponent<Renderer>(), g);
            }
            for (int i = 0; i < 64; i++)
            {
                float u, v;
                if (i < 26) { var c = Police[i % 8]; u = c.x + R(-3.4f, 3.4f); v = c.y + R(-3f, 3f); } else if (i < 36) { u = R(47.5f, 57f); v = 12f + R(-3.4f, 3.4f); } else if (i < 52) { u = R(48f, 86f); v = R(1.5f, 32f); } else { u = R(86f, 122f); v = R(3f, 31f); }
                Corpse(dead[i % 8], u, Mathf.Clamp(v, 1.3f, 32.6f), i);
            }
            for (int i = 0; i < 22; i++) Corpse(zed[i % 6], R(45f, 57f), R(2f, 32f), i + 1);
            for (int i = 0; i < 16; i++) { var p = spots.Count > 0 ? spots[rnd.Next(spots.Count)] : At(60, 12); Put(root, "Suitcase", Suitcase(i % 4), p + new Vector2(R(-1f, 1f), R(-0.9f, 0.9f)), R(0, 360)); }
            for (int i = 0; i < 40; i++) Grounded(root, "Blood", Art.Frame("blood_big", i % 3), At(R(46f, 110f), R(2f, 32f)), R(0, 360), R(0.8f, 1.5f), Order.Blood, new Color(0.5f, 0.44f, 0.44f));

            RoadEnds(lv, root);
            root.gameObject.AddComponent<MassacreHorde>();
        }

        // ------------------------------------------------------------ bangkai helikopter penyelamat
        static Material wreckMat;
        internal static void ResetMassacre() { ResetFence(); wreckMat = null; lineParts.Clear(); breached = 0; }

        // potong mesh helikopter: part 0 = badan, 1 = ekor. Penembak pintu dibuang, hidung ringsek, kulit penyok.
        static Mesh HeliPart(int part) => Get("HeliWreck" + part, b =>
        {
            const float Cut = -2.35f; var src = HeliModel.Body(); var v = src.vertices; var n = src.normals; var c = src.colors; var uv = src.uv; var t = src.triangles;
            var map = new Dictionary<int, int>();
            Vector3 Bend(Vector3 p)
            {
                float a = Mathf.PerlinNoise(p.x * 1.3f + 9f, p.y * 1.3f - p.z * 1.1f + 4f) - 0.5f, d = Mathf.PerlinNoise(p.x * 3.1f + 2f, p.z * 3f + p.y + 7f) - 0.5f;
                if (part == 0)
                {
                    if (p.x > 1.1f) { float k = p.x - 1.1f; p.x = 1.1f + k * 0.62f; p.y += k * 0.22f; p.z += k * 0.20f * Mathf.Clamp01(-p.z); } // hidung menghantam aspal
                    p.z += Mathf.Clamp01(-p.z - 1.5f) * 0.35f * (0.6f + a); // atap melesak
                }
                return p + new Vector3(d * 0.10f, a * 0.24f, a * 0.16f);
            }
            for (int i = 0; i < t.Length; i += 3)
            {
                var m = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f; float jag = 0.35f * Mathf.Sin(m.y * 9f + m.z * 7f); bool tail = m.x < Cut + jag;
                if (tail != (part == 1)) continue;
                bool paint = uv[t[i]].x > 0.5f; float h = -m.z, ay = Mathf.Abs(m.y);
                if (!paint && m.x > -0.4f && m.x < 0.3f && ay > 0.62f && h > 0.44f && h < 1.75f) continue;           // penembak pintu
                if (!paint && m.x > 0.75f && m.x < 1.35f && ay > 0.85f && m.y > 0f && h < 0.55f) continue;               // roda kiri lepas
                if (paint && Mathf.PerlinNoise(m.x * 2.2f + 30f, h * 2.2f + m.y) > 0.74f) continue;                      // kulit bolong
                int[] k = new int[3];
                for (int j = 0; j < 3; j++)
                {
                    int q = t[i + j];
                    if (!map.TryGetValue(q, out int to)) { to = b.v.Count; b.v.Add(Bend(v[q])); b.n.Add(n[q]); b.c.Add(c[q]); b.uv.Add(new Vector2(paint ? 1f : 0f, 0f)); map[q] = to; }
                    k[j] = to;
                }
                b.Tri(k[0], k[1], k[2]);
            }
        });

        static Mesh Blade(int kind) => Get("HeliBlade" + kind, b =>
        {
            const int N = 12; float len = kind == 0 ? 3.7f : kind == 1 ? 2.6f : 3.2f, droop = kind == 0 ? 0.9f : kind == 1 ? -0.5f : 0.05f;
            for (int i = 0; i < N; i++)
            {
                float a = i / (float)N, e = (i + 1) / (float)N; float Hh(float q) => -droop * q * q * 1.6f + 0.05f * Mathf.Sin(q * 7f); var col = i > N - 3 ? G(190, 150, 40) : G(40, 42, 44, 0.5f);
                foreach (int s in new[] { 0, 1 }) b.Quad(P(a * len, -0.15f, Hh(a) + s * 0.03f), P(e * len, -0.15f, Hh(e) + s * 0.03f), P(e * len, 0.16f, Hh(e) - 0.03f + s * 0.03f), P(a * len, 0.16f, Hh(a) - 0.03f + s * 0.03f), col, false, s == 1 ? Vector3.back : Vector3.forward);
            }
            for (int i = 0; i < b.uv.Count; i++) b.uv[i] = new Vector2(0f, b.v[i].x < len * 0.55f ? 1f : 0f);
        });

        static void WreckHeli(Transform root, Vector2 o, System.Random rnd)
        {
            if (!wreckMat)
            {
                wreckMat = new Material(Resources.Load<Shader>("Shaders/DZHeli")) { name = "HeliWreck" }; wreckMat.SetTexture("_SideTex", Resources.Load<Texture2D>("Art/v3/heli/heli_side"));
                wreckMat.SetTexture("_TopTex", Resources.Load<Texture2D>("Art/v3/heli/heli_top")); wreckMat.SetTexture("_NoiseTex", CarModel.Noise); wreckMat.SetFloat("_Burn", 1f);
            }
            Transform Piece(string n, Mesh me, Material m, Vector2 pos, float lift, Quaternion q)
            {
                var go = new GameObject(n).transform; go.SetParent(root, false); go.position = new Vector3(pos.x, pos.y, 0f); var body = CarModel.Part(go, "model", me, m, Order.Wall + 1); body.localPosition = new Vector3(0, 0, -lift); body.localRotation = q;
                var bd = me.bounds; me.bounds = new Bounds(bd.center, Vector3.Max(bd.size, Vector3.one * 12f)); var sh = CarModel.Part(go, "shadow", me, CarModel.ShadowMat, Order.CharShadow); sh.localPosition = body.localPosition; sh.localRotation = q; return go;
            }
            Vector2 c = o + (Vector2)Heli, tl = o + (Vector2)HeliTail; var big = Art.Image("v3/city/scorch_big", 32f, new Vector2(0.5f, 0.5f));
            Grounded(root, "Crater", big, c, 40f, 2.6f, Order.Scorch, Color.white); Grounded(root, "Crater", big, tl, 200f, 1.4f, Order.Scorch, Color.white);
            var dir = (Vector2)(Quaternion.Euler(0, 0, Heli.z) * Vector3.right);
            for (int i = 1; i <= 5; i++) Grounded(root, "Skid", Art.Frame("scorch", i % 2), c - dir * (2f + i * 1.5f), i * 70f, 2.4f - i * 0.2f, Order.Scorch, new Color(1, 1, 1, 0.9f)); // bekas terseret
            // badan rebah miring ke kanan dengan hidung menukik; ekor patah terpelanting
            Piece("HeliWreck", HeliPart(0), wreckMat, c, 0.22f, Quaternion.Euler(0, 0, Heli.z) * Quaternion.Euler(30f, 4f, 0f));
            var col = new GameObject("HeliCollider").transform; col.SetParent(root, false); col.position = c; col.rotation = Quaternion.Euler(0, 0, Heli.z); Solid(col, new Vector2(4.9f, 2.0f), Layers.Wall); ShadowKit.Rect(col, new Rect(c.x - 1.9f, c.y - 0.7f, 3.8f, 1.4f));
            Piece("HeliTail", HeliPart(1), wreckMat, tl - (Vector2)(Quaternion.Euler(0, 0, HeliTail.z) * new Vector3(-3.7f, 0)), -1.05f, Quaternion.Euler(0, 0, HeliTail.z) * Quaternion.Euler(-34f, 9f, 0f));
            var tc = new GameObject("TailCollider").transform; tc.SetParent(root, false); tc.position = tl; tc.rotation = Quaternion.Euler(0, 0, HeliTail.z); Solid(tc, new Vector2(2.6f, 0.6f), Layers.Wall);
            // rotor: satu bilah masih menempel terkulai, dua tertekuk, satu terlempar
            var hub = Quaternion.Euler(0, 0, Heli.z) * Quaternion.Euler(30f, 4f, 0f) * new Vector3(0.05f, 0f, -2.5f); var hp = c + (Vector2)hub; float hz = 0.22f - hub.z;
            Piece("RotorBlade", Blade(0), CarModel.Mat, hp, hz, Quaternion.Euler(0, 0, 150f)); Piece("RotorBlade", Blade(1), CarModel.Mat, hp, hz, Quaternion.Euler(0, 0, 52f) * Quaternion.Euler(0, 12f, 0)); Piece("RotorBlade", Blade(0), CarModel.Mat, hp, hz, Quaternion.Euler(0, 0, -38f));
            Piece("RotorBlade", Blade(2), CarModel.Mat, c + new Vector2(5.4f, -2.6f), 0.08f, Quaternion.Euler(0, 0, 200f));
            // api besar di mesin & kabin, asap hitam, bara di ekor
            Fire.Create(root, c - dir * 0.9f, 1.7f, true, true, 1.35f); Fire.Create(root, c + dir * 0.7f + new Vector2(0.2f, -0.3f), 1.0f, true, false, 0.7f); Fire.Create(root, c - dir * 2.3f, 0.9f, true, false, 0.5f); Fire.Create(root, tl, 0.6f, true, false, 0.4f);
            Glow(root, "WreckGlow", c, new Color(1f, 0.5f, 0.2f), 9f, 0.8f);
        }

        // ------------------------------------------------------------ truk suplai tentara. 0 = terpal utuh, 1 = bak terbuka penuh peti, 2 = terpal sobek & kap terbuka,
        // 4 = truk evakuasi (terpal utuh, pintu belakang diturunkan, bak kosong berbangku panjang; cutscene penjemputan chapter 2)
        internal static Mesh ArmyTruck(int kind) => Truck(kind);
        static Mesh Truck(int kind) => Get("ArmyTruck" + kind, b =>
        {
            const float Wr = 0.37f; var lamp = new List<int>();
            void Wheel(float x, float y, float w)
            {
                float s = Mathf.Sign(y); CarModel.Cyl(b, P(x, y - s * w * 0.5f, Wr), P(x, y + s * w * 0.5f, Wr), Wr, Wr, Tyre, 20); CarModel.Cyl(b, P(x, y + s * w * 0.5f, Wr), P(x, y + s * (w * 0.5f + 0.02f), Wr), 0.21f, 0.18f, Army, 14); CarModel.Cyl(b, P(x, y + s * w * 0.5f, Wr), P(x, y + s * (w * 0.5f + 0.07f), Wr), 0.08f, 0.06f, Steel, 8);
                for (int i = 0; i < 16; i++) { float a = i * Mathf.PI / 8f; b.m = Matrix4x4.TRS(P(x + Mathf.Cos(a) * Wr, y, Wr + Mathf.Sin(a) * Wr), Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0), Vector3.one); CarModel.Box(b, Vector3.zero, new Vector3(0.035f, w, 0.07f), Tyre); } b.m = Matrix4x4.identity; // kembangan ban
            }
            foreach (int s in new[] { -1, 1 })
            {
                Wheel(1.95f, s * 0.84f, 0.26f); Wheel(-1.12f, s * 0.78f, 0.42f); Wheel(-1.95f, s * 0.78f, 0.42f);
                CarModel.Box(b, P(0f, s * 0.36f, 0.66f), new Vector3(5.3f, 0.11f, 0.17f), ArmyD);
                // sepatbor depan + tangga + tangki
                CarModel.Box(b, P(1.95f, s * 0.80f, 0.86f), new Vector3(0.92f, 0.40f, 0.06f), Army); b.Quad(P(2.41f, s * 0.60f, 0.89f), P(2.41f, s * 1.0f, 0.89f), P(2.62f, s * 1.0f, 0.66f), P(2.62f, s * 0.60f, 0.66f), Army, false, new Vector3(1, 0, -1)); b.Quad(P(1.49f, s * 0.60f, 0.89f), P(1.49f, s * 1.0f, 0.89f), P(1.20f, s * 1.0f, 0.55f), P(1.20f, s * 0.60f, 0.55f), Army, false, new Vector3(-1, 0, -1));
                CarModel.Box(b, P(0.95f, s * 0.90f, 0.50f), new Vector3(0.62f, 0.24f, 0.05f), Steel); CarModel.Cyl(b, P(-0.45f, s * 0.82f, 0.60f), P(0.30f, s * 0.82f, 0.60f), 0.19f, 0.19f, ArmyD, 14);
                int f = b.v.Count; CarModel.Cyl(b, P(2.60f, s * 0.46f, 0.98f), P(2.68f, s * 0.46f, 0.98f), 0.13f, 0.13f, ArmyD, 14); CarModel.Cyl(b, P(2.68f, s * 0.46f, 0.98f), P(2.69f, s * 0.46f, 0.98f), 0.10f, 0.10f, Lampy, 12);
                CarModel.Box(b, P(-2.84f, s * 0.80f, 0.78f), new Vector3(0.04f, 0.18f, 0.10f), G(150, 24, 18));
                Tube(b, P(1.42f, s * 0.86f, 1.45f), P(1.55f, s * 1.10f, 1.52f), 0.012f, Steel, 5); CarModel.Box(b, P(1.55f, s * 1.12f, 1.56f), new Vector3(0.03f, 0.14f, 0.22f), ArmyD);
            }
            for (int i = 0; i < 3; i++) CarModel.Cyl(b, P(i == 0 ? 1.95f : -0.28f - i * 0.83f, -0.7f, Wr), P(i == 0 ? 1.95f : -0.28f - i * 0.83f, 0.7f, Wr), 0.07f, 0.07f, ArmyD, 8);
            // moncong: kap, kisi-kisi, bemper, kait derek
            CarModel.Box(b, P(1.98f, 0f, 1.02f), new Vector3(1.24f, 1.06f, 0.62f), Army, 0f, 0.92f);
            if (kind == 2) { CarModel.Box(b, P(2.0f, 0f, 1.335f), new Vector3(1.0f, 0.88f, 0.02f), Black); CarModel.Box(b, P(2.05f, 0f, 1.30f), new Vector3(0.62f, 0.42f, 0.12f), Steel); b.m = Matrix4x4.TRS(P(1.46f, 0, 1.38f), Quaternion.Euler(0, 62f, 0), Vector3.one); CarModel.Box(b, new Vector3(0.55f, 0, 0), new Vector3(1.1f, 1.02f, 0.04f), Army); b.m = Matrix4x4.identity; }
            else { CarModel.Box(b, P(1.96f, 0f, 1.345f), new Vector3(1.16f, 0.72f, 0.05f), Army, 0f, 0.92f); for (int i = 0; i < 5; i++) foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(1.62f + i * 0.14f, s * 0.515f, 1.08f), new Vector3(0.05f, 0.02f, 0.28f), ArmyD); }
            CarModel.Box(b, P(2.585f, 0f, 1.0f), new Vector3(0.03f, 0.62f, 0.50f), Black); for (int i = 0; i < 8; i++) CarModel.Box(b, P(2.615f, -0.28f + i * 0.08f, 1.0f), new Vector3(0.03f, 0.028f, 0.52f), Army);
            CarModel.Box(b, P(2.80f, 0f, 0.62f), new Vector3(0.12f, 2.0f, 0.20f), Army); foreach (int s in new[] { -1, 1 }) CarModel.Cyl(b, P(2.86f, s * 0.6f, 0.62f), P(2.96f, s * 0.6f, 0.62f), 0.05f, 0.04f, Steel, 8);
            // kabin: pintu, kaca, atap terpal
            CarModel.Box(b, P(0.90f, 0f, 1.10f), new Vector3(0.98f, 1.72f, 0.86f), Army); CarModel.Box(b, P(0.90f, 0f, 1.72f), new Vector3(0.90f, 1.58f, 0.42f), Glassy, 0f, 0.97f);
            foreach (int s in new[] { -1, 1 })
            {
                foreach (float x in new[] { 0.44f, 1.36f }) CarModel.Box(b, P(x, s * 0.80f, 1.73f), new Vector3(0.07f, 0.07f, 0.46f), Army); CarModel.Box(b, P(0.98f, s * 0.81f, 1.73f), new Vector3(0.04f, 0.04f, 0.44f), Army);
                CarModel.Box(b, P(0.46f, s * 0.865f, 1.10f), new Vector3(0.015f, 0.01f, 0.78f), Black); CarModel.Box(b, P(1.30f, s * 0.865f, 1.10f), new Vector3(0.015f, 0.01f, 0.78f), Black); CarModel.Box(b, P(0.60f, s * 0.88f, 1.32f), new Vector3(0.14f, 0.02f, 0.035f), Steel);
            }
            CarModel.Box(b, P(1.37f, 0f, 1.73f), new Vector3(0.05f, 0.06f, 0.46f), Army); CarModel.Box(b, P(1.36f, 0f, 1.52f), new Vector3(0.06f, 1.64f, 0.06f), Army);
            Sheet(b, (u, v) => P(Mathf.Lerp(0.36f, 1.44f, u), Mathf.Lerp(-0.88f, 0.88f, v), 1.93f + 0.10f * Mathf.Sin(v * Mathf.PI) + 0.015f * Mathf.Sin(u * 13f + v * 9f)), 8, 10, CanvasD, 21, 0f); CarModel.Box(b, P(0.90f, 0f, 1.94f), new Vector3(1.06f, 1.70f, 0.05f), CanvasD);
            if (kind == 3)
            {   // tangki bahan bakar elips, pita penguat, lubang isi, tangga, pipa & selang di belakang, rambu bahaya
                var steel = G(92, 100, 64, 0.5f); int shell = b.t.Count; float El(float a) => 1.48f + 0.56f * Mathf.Sin(a); const int N = 22; float[] xs = { -2.74f, -2.60f, 0.16f, 0.28f }, ks = { 0.80f, 1f, 1f, 0.80f };
                for (int j = 0; j < 3; j++) for (int i = 0; i < N; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N; Vector3 Q(int k, float a) => P(xs[k], Mathf.Cos(a) * 0.96f * ks[k], 1.48f + (El(a) - 1.48f) * ks[k]); float am = (a0 + a1) * 0.5f;
                        b.Quad(Q(j, a0), Q(j, a1), Q(j + 1, a1), Q(j + 1, a0), Mul(steel, 0.86f + 0.12f * Mathf.PerlinNoise(i * 0.7f, j * 2f)), false, new Vector3(0, Mathf.Cos(am), -Mathf.Sin(am)));
                    }
                Edges(b, shell, SteelMat, 5f); // tangki: bercak karat & cat terkelupas di sambungan
                foreach (int e in new[] { 0, 3 }) for (int i = 0; i < N; i++) { float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N; var c = P(xs[e], 0, 1.48f); b.Quad(c, P(xs[e], Mathf.Cos(a0) * 0.77f, 1.48f + 0.448f * Mathf.Sin(a0)), P(xs[e], Mathf.Cos(a1) * 0.77f, 1.48f + 0.448f * Mathf.Sin(a1)), c, ArmyD, false, e == 0 ? Vector3.left : Vector3.right); }
                foreach (float x in new[] { -2.3f, -1.24f, -0.2f }) for (int i = 0; i < N; i++) { float a0 = i * Mathf.PI * 2f / N, a1 = (i + 1) * Mathf.PI * 2f / N; Tube(b, P(x, Mathf.Cos(a0) * 0.975f, 1.48f + 0.575f * Mathf.Sin(a0)), P(x, Mathf.Cos(a1) * 0.975f, 1.48f + 0.575f * Mathf.Sin(a1)), 0.022f, Steel, 5); }
                CarModel.Box(b, P(-1.24f, 0, 2.06f), new Vector3(2.5f, 0.36f, 0.04f), Steel); foreach (float x in new[] { -1.9f, -0.6f }) { CarModel.Cyl(b, P(x, 0, 2.06f), P(x, 0, 2.18f), 0.20f, 0.20f, ArmyD, 16, Army); CarModel.Box(b, P(x, 0.1f, 2.20f), new Vector3(0.06f, 0.24f, 0.04f), Steel); }
                CarModel.Box(b, P(-1.24f, 0, 0.84f), new Vector3(3.0f, 1.3f, 0.14f), ArmyD); foreach (int s in new[] { -1, 1 }) { CarModel.Cyl(b, P(-2.4f, s * 0.86f, 0.80f), P(-0.2f, s * 0.86f, 0.80f), 0.07f, 0.07f, G(150, 44, 30), 8); Tube(b, P(-2.80f, s * 0.22f, 0.7f), P(-2.80f, s * 0.22f, 2.1f), 0.02f, Steel, 5); }
                for (int i = 0; i < 6; i++) Tube(b, P(-2.80f, -0.22f, 0.8f + i * 0.24f), P(-2.80f, 0.22f, 0.8f + i * 0.24f), 0.016f, Steel, 5); for (int i = 0; i < 18; i++) { float a0 = i * 0.7f, a1 = (i + 1) * 0.7f; Tube(b, P(-2.78f - 0.012f * i, 0.62f + 0.20f * Mathf.Cos(a0), 0.95f + 0.20f * Mathf.Sin(a0)), P(-2.78f - 0.012f * (i + 1), 0.62f + 0.20f * Mathf.Cos(a1), 0.95f + 0.20f * Mathf.Sin(a1)), 0.035f, Black, 6); }
                foreach (int s in new[] { -1, 1 }) { CarModel.Text(b, "BAHAN BAKAR", P(-1.24f, s * 1.005f, 1.52f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.044f, White); CarModel.Text(b, "AWAS API", P(-1.24f, s * 1.005f, 1.25f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.034f, G(255, 96, 60)); }
                foreach (int s in new[] { -1, 1 }) CarModel.Text(b, "06", P(0.88f, s * 0.872f, 1.06f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.050f, G(232, 226, 204)); Worn(b, 11, Army, ArmyD, Steel, G(150, 44, 30)); return;
            }
            // bak kayu berpapan
            CarModel.Box(b, P(-1.24f, 0f, 0.96f), new Vector3(3.16f, 1.98f, 0.12f), ArmyD); for (int i = 0; i < 11; i++) WoodBox(b, P(-1.24f, -0.9f + i * 0.18f, 1.03f), new Vector3(3.12f, 0.165f, 0.03f), i % 2 == 0 ? Wood : WoodD);
            foreach (int s in new[] { -1, 1 }) { for (int i = 0; i < 3; i++) CarModel.Box(b, P(-1.24f, s * 0.97f, 1.15f + i * 0.19f), new Vector3(3.14f, 0.045f, 0.155f), Army); for (int i = 0; i < 5; i++) CarModel.Box(b, P(-2.74f + i * 0.75f, s * 1.0f, 1.28f), new Vector3(0.07f, 0.035f, 0.62f), ArmyD); }
            CarModel.Box(b, P(0.31f, 0f, 1.30f), new Vector3(0.05f, 1.94f, 0.60f), Army);
            b.m = Matrix4x4.TRS(P(-2.82f, 0, 0.96f), Quaternion.Euler(0, kind == 0 ? 0f : 96f, 0), Vector3.one); CarModel.Box(b, new Vector3(-0.02f, 0, -0.26f), new Vector3(0.05f, 1.92f, 0.52f), Army); b.m = Matrix4x4.identity; // pintu belakang (terbuka di 1 & 2)
            // muatan (truk evakuasi: bangku kayu memanjang di kedua sisi bak, tanpa peti)
            if (kind == 4) foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(-1.25f, s * 0.72f, 1.36f), new Vector3(2.9f, 0.34f, 0.06f), Wood); foreach (float x in new[] { -2.5f, -1.25f, 0f }) CarModel.Box(b, P(x, s * 0.72f, 1.19f), new Vector3(0.06f, 0.3f, 0.3f), WoodD); }
            else {
            CrateAt(b, P(-2.25f, -0.45f, 1.30f), new Vector3(0.78f, 0.74f, 0.50f), Crate); CrateAt(b, P(-2.2f, 0.45f, 1.28f), new Vector3(0.84f, 0.70f, 0.46f), Wood); CrateAt(b, P(-1.30f, -0.42f, 1.32f), new Vector3(0.80f, 0.80f, 0.54f), Crate);
            CrateAt(b, P(-1.28f, 0.46f, 1.28f), new Vector3(0.80f, 0.70f, 0.46f), Crate); CrateAt(b, P(-0.35f, -0.42f, 1.30f), new Vector3(0.86f, 0.74f, 0.50f), Wood); CrateAt(b, P(-0.36f, 0.45f, 1.32f), new Vector3(0.86f, 0.74f, 0.54f), Crate);
            if (kind == 1) { CrateAt(b, P(-1.75f, -0.38f, 1.80f), new Vector3(0.80f, 0.66f, 0.42f), Wood); CrateAt(b, P(-0.75f, -0.1f, 1.83f), new Vector3(0.86f, 0.76f, 0.46f), Crate); CrateAt(b, P(-1.72f, 0.42f, 1.74f), new Vector3(0.66f, 0.62f, 0.40f), Crate); }
            }
            // tulang atap + terpal
            float Top(float a) => 1.52f + 1.02f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.55f); float Wid(float a) => 1.0f * Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 0.55f);
            for (int i = 0; i < 5; i++) { float x = -2.74f + i * 0.75f; var pr = P(x, -1.0f, 1.2f); for (int k = 0; k <= 14; k++) { float a = Mathf.PI * (1f - k / 14f); var p = P(x, Wid(a), Top(a)); Tube(b, pr, p, 0.022f, Steel, 5); pr = p; } }
            if (kind != 1)
            {
                Sheet(b, (u, v) =>
                {
                    float a = Mathf.PI * (1f - v), x1 = kind == 0 || kind == 4 ? 0.30f : -0.75f + 0.28f * Mathf.Sin(v * 17f) + 0.16f * Mathf.Sin(v * 41f), x = Mathf.Lerp(-2.82f, x1, u); float sag = 0.055f * Mathf.Abs(Mathf.Sin((x + 2.74f) / 0.75f * Mathf.PI));
                    float low = v < 0.06f || v > 0.94f ? 0.12f : 0f; return P(x, Wid(a) * (1.035f - sag * 0.6f), Top(a) + 0.03f - sag - low + 0.012f * Mathf.Sin(x * 21f + v * 15f));
                }, 40, 30, Canvas, 31 + kind, 0.1f);
                if (kind == 0 || kind == 4) Sheet(b, (u, v) => { float y = Mathf.Lerp(-1f, 1f, u) * 1.0f; float a = Mathf.Acos(Mathf.Clamp(Mathf.Sign(y) * Mathf.Pow(Mathf.Abs(y), 1f / 0.55f), -1f, 1f)); return P(0.31f, y, Mathf.Lerp(1.3f, Top(a), v)); }, 14, 8, Mul(Canvas, 0.8f), 35, 0f);
                foreach (int s in new[] { -1, 1 }) CarModel.Text(b, kind == 4 ? "EVAKUASI" : "LOGISTIK", P(-1.75f, s * 1.075f, 1.86f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.052f, G(232, 226, 204));
            }
            foreach (int s in new[] { -1, 1 }) CarModel.Text(b, "0" + (kind + 3), P(0.88f, s * 0.872f, 1.06f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.050f, G(232, 226, 204));
            Worn(b, 13 + kind * 4, Army, ArmyD);
        });

        // ------------------------------------------------------------ benda kecil
        static Mesh Pallet(int kind) => Get("AmmoPallet" + kind, b =>
        {
            for (int i = 0; i < 6; i++) WoodBox(b, P(0, -0.52f + i * 0.21f, 0.13f), new Vector3(2.2f, 0.17f, 0.04f), i % 2 == 0 ? Wood : WoodD); for (int i = -1; i <= 1; i++) WoodBox(b, P(i * 0.98f, 0, 0.06f), new Vector3(0.14f, 1.2f, 0.10f), WoodD);
            CrateAt(b, P(-0.62f, 0, 0.42f), new Vector3(0.86f, 0.95f, 0.52f), Crate); CrateAt(b, P(0.42f, 0.05f, 0.40f), new Vector3(1.0f, 0.86f, 0.48f), kind == 1 ? Wood : Crate); CrateAt(b, P(-0.35f, 0.05f, 0.90f), new Vector3(0.96f, 0.72f, 0.40f), kind == 2 ? Wood : Crate);
            for (int i = 0; i < 4; i++) { float x = 0.36f + (i % 2) * 0.36f, y = -0.12f + (i / 2) * 0.34f; CarModel.Box(b, P(x, y, 0.75f), new Vector3(0.30f, 0.17f, 0.20f), G(74, 84, 50, 0.6f)); CarModel.Box(b, P(x, y, 0.86f), new Vector3(0.12f, 0.03f, 0.03f), Steel); } // kotak peluru
            foreach (int s in new[] { -1, 1 }) CarModel.Text(b, "AMMO", P(-0.35f, s * 0.43f, 0.90f), s < 0 ? Vector3.right : Vector3.left, Vector3.back, 0.040f, G(236, 216, 124));
        });

        // peti senjata terbuka tempat M60 disimpan
        static Mesh GunCrate() => Get("GunCrate", b =>
        {
            WoodBox(b, P(0, 0, 0.04f), new Vector3(1.5f, 0.6f, 0.06f), Crate); foreach (int s in new[] { -1, 1 }) { WoodBox(b, P(0, s * 0.29f, 0.22f), new Vector3(1.5f, 0.05f, 0.34f), Crate); WoodBox(b, P(s * 0.73f, 0, 0.22f), new Vector3(0.05f, 0.6f, 0.34f), Crate); }
            Sheet(b, (u, v) => P(Mathf.Lerp(-0.7f, 0.7f, u), Mathf.Lerp(-0.26f, 0.26f, v), 0.20f + 0.05f * Mathf.PerlinNoise(u * 8f, v * 5f)), 14, 6, G(172, 150, 96), 4, 0f); // jerami
            b.m = Matrix4x4.TRS(P(0, 0.32f, 0.39f), Quaternion.Euler(68f, 0, 0), Vector3.one); WoodBox(b, new Vector3(0, 0.30f, 0), new Vector3(1.5f, 0.6f, 0.05f), Crate); b.m = Matrix4x4.identity;
            CarModel.Text(b, "M60", P(0, -0.322f, 0.215f), Vector3.right, Vector3.back, 0.046f, G(226, 208, 120));
        });

        static Mesh Board(string a, string c) => Get("Board" + a, b =>
        {
            foreach (int s in new[] { -1, 1 }) Tube(b, P(s * 1.1f, 0.04f, 0), P(s * 1.1f, 0.04f, 1.95f), 0.04f, Steel, 7);
            CarModel.Box(b, P(0, 0, 1.45f), new Vector3(2.5f, 0.05f, 0.86f), Army); CarModel.Box(b, P(0, -0.03f, 1.45f), new Vector3(2.36f, 0.01f, 0.74f), ArmyD);
            CarModel.Text(b, a, P(0, -0.045f, 1.62f), Vector3.right, Vector3.back, 0.050f, White); CarModel.Text(b, c, P(0, -0.045f, 1.27f), Vector3.right, Vector3.back, 0.044f, G(226, 178, 52));
            Worn(b, 17, Army, ArmyD);
        });

        // lampu sorot di tripod, menghadap +x
        static Mesh Floodlight() => Get("Floodlight", b =>
        {
            for (int i = 0; i < 3; i++) { float a = i * Mathf.PI * 2f / 3f + 0.5f; Tube(b, P(0, 0, 1.15f), P(Mathf.Cos(a) * 0.48f, Mathf.Sin(a) * 0.48f, 0), 0.022f, Steel, 6); }
            Tube(b, P(0, 0, 1.0f), P(0, 0, 1.72f), 0.03f, Steel, 7); CarModel.Box(b, P(0, 0, 1.72f), new Vector3(0.06f, 0.9f, 0.06f), Steel);
            foreach (int s in new[] { -1, 1 }) { CarModel.Box(b, P(0.08f, s * 0.26f, 1.86f), new Vector3(0.20f, 0.42f, 0.32f), G(196, 148, 34)); CarModel.Box(b, P(0.19f, s * 0.26f, 1.86f), new Vector3(0.02f, 0.36f, 0.26f), new Color(1.6f, 1.7f, 1.8f), 3f); }
            CarModel.Box(b, P(-0.55f, 0.1f, 0.22f), new Vector3(0.6f, 0.4f, 0.4f), G(150, 44, 30)); CarModel.Box(b, P(-0.55f, 0.1f, 0.45f), new Vector3(0.5f, 0.06f, 0.06f), Steel); // genset
            Worn(b, 19, G(196, 148, 34), G(150, 44, 30));
        });

        static Mesh Scrap(int kind) => Get("Scrap" + kind, b =>
        {
            var rnd = new System.Random(90 + kind); float R() => (float)rnd.NextDouble();
            for (int i = 0; i < 4; i++)
            {
                b.m = Matrix4x4.TRS(P(R() * 0.7f - 0.35f, R() * 0.6f - 0.3f, 0.05f + R() * 0.06f), Quaternion.Euler(R() * 30f - 15f, R() * 40f - 20f, R() * 360f), Vector3.one);
                CarModel.Box(b, Vector3.zero, new Vector3(0.12f + R() * 0.5f, 0.08f + R() * 0.26f, 0.015f), R() < 0.4f ? Army : R() < 0.5f ? G(176, 178, 182, 0.3f) : Rust);
            }
            b.m = Matrix4x4.identity; if (kind % 2 == 0) Tube(b, P(-0.3f, 0.1f, 0.03f), P(0.35f, -0.12f, 0.14f), 0.018f, Steel, 5);
            for (int i = 0; i < b.uv.Count; i++) if (i % 3 != 0) b.uv[i] = new Vector2(0f, kind < 3 ? 1f : 0f);
        });

        static Mesh Suitcase(int kind) => Get("Suitcase" + kind, b =>
        {
            var c = new[] { G(128, 42, 40), G(46, 74, 110), G(120, 86, 52), G(60, 62, 66) }[kind]; bool open = kind == 2;
            CarModel.Box(b, P(0, 0, 0.10f), new Vector3(0.62f, 0.42f, 0.18f), c); foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * 0.17f, 0, 0.10f), new Vector3(0.04f, 0.43f, 0.19f), Mul(c, 0.55f)); CarModel.Box(b, P(0, -0.24f, 0.10f), new Vector3(0.18f, 0.03f, 0.04f), Black);
            if (!open) return; CarModel.Box(b, P(0, 0.42f, 0.05f), new Vector3(0.62f, 0.42f, 0.06f), c); for (int i = 0; i < 5; i++) CarModel.Ball(b, P(-0.3f + i * 0.2f, (i % 2) * 0.5f - 0.1f, 0.17f - (i % 2) * 0.06f), new Vector3(0.16f, 0.11f, 0.035f), new[] { White, G(170, 70, 60), G(70, 100, 130), G(200, 170, 90), G(90, 120, 80) }[i]); // baju berhamburan
        });

        // jenazah ditutup kain putih bernoda darah
        static Mesh Shroud(int kind) => Get("Shroud" + kind, b =>
        {
            int f = b.v.Count;
            Sheet(b, (u, v) =>
            {
                float x = (u - 0.5f) * 0.92f, y = (v - 0.5f) * 2.1f; float w = y > 0.62f ? 0.13f : y > -0.1f ? 0.24f : 0.19f, hh = y > 0.95f || y < -0.95f ? 0f : y > 0.62f ? 0.24f : y > -0.1f ? 0.25f : y < -0.78f ? 0.26f : 0.17f;
                float k = Mathf.Exp(-(x * x) / (w * w * 2f)); return P(x + 0.02f * Mathf.Sin(y * 9f + kind), y, 0.015f + hh * k + 0.018f * Mathf.Sin(x * 26f + y * 7f + kind * 2f) * (1f - k));
            }, 16, 30, kind == 1 ? G(150, 156, 160) : G(206, 200, 186), 70 + kind, 0f);
            for (int i = f; i < b.v.Count; i++)
            {
                var p = b.v[i]; float d = (new Vector2(p.x - 0.05f * kind, p.y - 0.35f + 0.5f * (kind % 2)) - Vector2.zero).magnitude + 0.2f * (Mathf.PerlinNoise(p.x * 7f + kind * 3f, p.y * 7f) - 0.5f);
                if (d < 0.30f) { var q = Color.Lerp(b.c[i], new Color(0.20f, 0.012f, 0.01f, 1f), Mathf.Clamp01((0.30f - d) * 6f)); b.c[i] = q; }
            }
        });
    }

    // Gerombolan zombie di depan pos militer: pecah begitu pemain masuk ke ruas ini, terus berdatangan dari arah ladang mayat
    // sampai habis, pemain mencapai garis karung pasir, atau kartu LV 2 didapat.
    public class MassacreHorde : MonoBehaviour
    {
        int left = Balance.MassacreTotal, state; float t = 1.4f;

        void Update()
        {
            var pl = Player.I; var lv = Level.I; if (!pl || !lv || pl.Dead || Game.I.State != GameState.Playing || state == 2) return;
            Vector2 p = pl.transform.position; var r = lv.massacre; float u = p.x - CampModel.O(lv).x;
            if (!r.Contains(p)) return;
            if (state == 0)
            {
                if (p.y < r.yMin + 1.5f) return; state = 1;
                HUD.I?.TollTitle(); HUD.I?.Toast("COMMANDER GAZZ (RADIO): \"TERUS KE BARAT! AKU LINDUNGI DARI POS MILITER!\"", UIKit.Amber);
                AudioManager.I.Play("sfx_tank_roar", 0.9f, 0.05f); CameraRig.I?.Shake(0.18f, 0.6f);
                foreach (var e in Enemy.Alive.ToArray()) if (!e.Active && r.Contains(e.transform.position) && ((Vector2)e.transform.position - p).sqrMagnitude < 30f * 30f) e.Activate(false);
                for (int i = 0; i < Balance.MassacreBurst; i++) Spawn(p); return;
            }
            int near = 0, all = 0; foreach (var e in Enemy.Alive) if (e.Active) { all++; if (r.Contains(e.transform.position)) near++; }
            if (u < CampModel.SafeU || lv.massacre.width < 1f || (Mission.I && Mission.I.blueKey)) left = 0; // sudah di balik karung pasir
            if (left <= 0)
            {
                if (near > 0) return; state = 2; AudioManager.I.Play("sfx_area_clear"); return;
            }
            t -= Time.deltaTime; if (t > 0f) return; t = Random.Range(0.3f, 0.65f);
            for (int i = 0, n = near < Balance.MassacreAlive / 2 ? 3 : 1; i < n && near + i < Balance.MassacreAlive && all + i < Balance.EnemyCap && left > 0; i++) Spawn(p);
        }

        void Spawn(Vector2 p)
        {
            // keluar dari pintu bangunan di kiri-kanan jalan tol; kebanyakan dari depan (barat) pemain
            var r = Level.I.massacre; float a = Random.value; var d = left % 19 == 7 ? Balance.Tank : a < 0.10f ? Balance.Bloater : a < 0.24f ? Balance.Crawler : a < 0.56f ? Balance.Runner : Balance.Walker;
            if ((Random.value < 0.75f && SpawnDoors.Spawn(d, p, 7f, 24f, out _, q => r.Contains(q) && q.x < p.x + 2f)) || SpawnDoors.Spawn(d, p, 7f, 24f, out _, q => r.Contains(q))) left--;
        }
    }
}
