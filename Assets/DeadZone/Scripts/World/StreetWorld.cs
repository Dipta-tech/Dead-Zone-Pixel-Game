using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Bagian akhir chapter 2: keluar dari pintu utama rumah sakit ke JALANAN KOTA (peta Mission02_street, tema "street" =
    // kota hancur chapter 1 yang dibangun CityBuilder, tata letak baru), lalu jalan kaki sebentar ke STASIUN BAWAH TANAH.
    // Turun tangga stasiun = chapter 2 selesai (teaser chapter 3 "Stasiun Bawah Tanah").
    //   P = depan pintu rumah sakit (gedung di utaranya diberi kanopi, papan RUMAH SAKIT, ambulans)
    //   U = mulut tangga stasiun (di ceruk dinding selatan plaza)
    public static class StreetWorld
    {
        public static Vector2 Station, HospDoor; // tengah mulut tangga stasiun, muka dinding rumah sakit di atas titik awal
        public static RectInt Lane, Walk;        // jalur truk militer penjemput & jalur lari regu dari pintu ke bak truk (cutscene Rescue): tanpa prop acak
        static float stationWall;
        static readonly List<(Vector2 pos, float rot, int kind)> parked = new List<(Vector2, float, int)>();
        internal static void ResetStatics() { Station = HospDoor = Vector2.zero; Lane = Walk = new RectInt(); parked.Clear(); }

        static bool Bld(Level lv, int x, int y) { char c = lv.At(x, y); return c == '#' || c == ' '; }

        public static void Plan(Level lv)
        {
            parked.Clear(); Station = HospDoor = Vector2.zero;
            Vector2Int start = Vector2Int.zero;
            for (int x = 0; x < lv.W; x++)
                for (int y = 0; y < lv.H; y++)
                {
                    char c = lv.grid[x, y];
                    if (c == 'U') { Station = new Vector2(x + 1f, y + 1f); lv.grid[x, y] = '.'; }
                    else if (c == 'P') start = new Vector2Int(x, y);
                }
            if (Station != Vector2.zero)
            {
                int sx = Mathf.FloorToInt(Station.x), sy = Mathf.FloorToInt(Station.y);
                while (sy > 0 && !Bld(lv, sx, sy)) sy--;
                stationWall = sy + 1f;
            }
            int py = start.y; while (py < lv.H - 1 && !Bld(lv, start.x, py)) py++;
            HospDoor = new Vector2(start.x + 1f, py);
            // ambulans & mobil polisi yang ditinggalkan di depan IGD (petaknya ditandai supaya mobil acak tidak menumpuk di sini)
            parked.Add((HospDoor + new Vector2(-7.5f, -4.2f), 8f, CarModel.Ambulance));
            parked.Add((HospDoor + new Vector2(8.5f, -5.4f), 196f, CarModel.Ambulance));
            parked.Add((HospDoor + new Vector2(15.5f, -6.6f), 150f, CarModel.Police)); // digeser dari jalur truk penjemput
            // jalur truk militer: masuk dari jalan timur, memutar balik di pelataran, berhenti di depan pintu lalu keluar lagi ke timur.
            // Prop acak tidak ditaruh di sini (CityBuilder.Fits). Zombie peta tetap ada; selama adegan yang berdiri di jalur disembunyikan.
            Lane = new RectInt(Mathf.FloorToInt(HospDoor.x) - 3, Mathf.FloorToInt(HospDoor.y) - 21, 48, 12);
            Walk = new RectInt(Mathf.FloorToInt(HospDoor.x) - 2, Mathf.FloorToInt(HospDoor.y) - 10, 6, 10);
            foreach (var p in parked)
            {
                var sz = CarModel.Size(p.kind); float r = Mathf.Max(sz.x, sz.y) * 0.5f;
                for (int x = Mathf.FloorToInt(p.pos.x - r); x <= p.pos.x + r; x++)
                    for (int y = Mathf.FloorToInt(p.pos.y - 1f); y <= p.pos.y + 1f; y++)
                        if (lv.At(x, y) == '.') lv.grid[x, y] = 'c';
            }
        }

        public static void Build(Level lv, Transform parent)
        {
            var root = new GameObject("StreetSet").transform; root.SetParent(parent, false);
            // ---- depan rumah sakit
            var front = new GameObject("HospitalFront").transform; front.SetParent(root, false); front.position = HospDoor;
            CarModel.Part(front, "m", HospitalWorld.Get("StreetHospFront", HospFrontM), CarModel.Mat, Order.Wall + 2);
            foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { -1.6f, -4.0f })
            {   // tiang kanopi tidak bisa ditembus
                var pc = new GameObject("CanopyPillar"); pc.transform.SetParent(front, false); pc.transform.localPosition = new Vector3(s * 3.9f, y, 0f); pc.layer = Layers.Wall;
                pc.AddComponent<CircleCollider2D>().radius = 0.2f; pc.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            }
            var cross = LightKit.Make("HospCross", root, Light2D.LightType.Point); cross.transform.position = HospDoor + new Vector2(0f, -1.2f);
            cross.pointLightOuterRadius = 6f; cross.pointLightInnerRadius = 0.5f; cross.intensity = 0.7f; cross.color = new Color(1f, 0.25f, 0.2f);
            cross.gameObject.AddComponent<HospFlicker>().mode = 1;
            var porch = LightKit.Make("HospPorch", root, Light2D.LightType.Point); porch.transform.position = HospDoor + new Vector2(0f, -2.4f);
            porch.pointLightOuterRadius = 5.5f; porch.pointLightInnerRadius = 1f; porch.intensity = 0.55f; porch.color = new Color(0.85f, 0.92f, 1f);
            foreach (var p in parked)
            {
                var car = CarModel.Create(root, p.kind == CarModel.Ambulance ? "Ambulance" : "Car", p.kind, p.pos, p.rot);
                float a = p.rot * Mathf.Deg2Rad; var fwd = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                CityBuilder.PoliceLights(car.transform, p.pos + fwd * CarModel.BarX, fwd); // lampu rotator masih berputar
            }
            Fire.Create(root, HospDoor + new Vector2(-12f, -9f), 0.6f, true, true);
            Fire.Create(root, HospDoor + new Vector2(-6f, -13f), 0.35f, true, false);

            // ---- pintu masuk stasiun bawah tanah
            if (Station == Vector2.zero) return;
            var st = new GameObject("SubwayEntrance").transform; st.SetParent(root, false); st.position = new Vector2(Station.x, stationWall);
            CarModel.Part(st, "m", HospitalWorld.Get("StreetSubway", SubwayM), CarModel.Mat, Order.Wall + 2);
            foreach (int s in new[] { -1, 1 })
            {
                var w = new GameObject("SubwayWall").transform; w.SetParent(st, false); w.localPosition = new Vector3(s * 2.75f, 2.4f, 0f);
                var bc = w.gameObject.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.5f, 4.8f); w.gameObject.layer = Layers.Wall;
                w.gameObject.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Static;
            }
            var sign = LightKit.Make("SubwaySign", root, Light2D.LightType.Point); sign.transform.position = new Vector2(Station.x, stationWall + 5.6f);
            sign.pointLightOuterRadius = 7f; sign.pointLightInnerRadius = 1f; sign.intensity = 0.8f; sign.color = new Color(0.45f, 0.75f, 1f);
            var under = LightKit.Make("SubwayGlow", root, Light2D.LightType.Point); under.transform.position = new Vector2(Station.x, stationWall + 1.2f);
            under.pointLightOuterRadius = 3.5f; under.pointLightInnerRadius = 0.3f; under.intensity = 0.45f; under.color = new Color(1f, 0.85f, 0.6f);
            under.gameObject.AddComponent<HospFlicker>().mode = 1;
            st.gameObject.AddComponent<SubwayGate>().Init(new Vector2(Station.x, stationWall));
        }

        // dipanggil setelah peta jalanan dibangun (Game.GoStreet): keluar dari pintu kaca, kamera memperlihatkan jalanan.
        // squad = slot regu polisi/warga yang ikut keluar rumah sakit: mereka keluar di belakang pemain lalu dijemput truk militer.
        public static IEnumerator Arrive(List<int> squad = null)
        {
            var p = Player.I; if (!p) yield break;
            Player.Cine = true; Vector2 at = p.transform.position; p.Face(Vector2.down);
            Player.CineTo = at + Vector2.down * 2.2f;
            var crew = new List<Survivor>();
            if (squad != null && Level.I)
                for (int i = 0; i < squad.Count; i++)
                {
                    var s = HospitalWorld.SquadMember(Level.I.transform, HospDoor + new Vector2(-1.5f + (i % 3) * 1.5f, -0.9f - (i / 3) * 0.8f), squad[i], true);
                    if (s) crew.Add(s);
                }
            ScreenFade.To(0f, 1.1f);
            float t = 0f; while (t < 1.2f) { t += Time.deltaTime; yield return null; }
            if (crew.Count > 0) yield return Rescue(p, crew);
            Player.Cine = false; Player.CineTo = null;
            HUD.I?.Banner("JALANAN KOTA", UIKit.Amber);
            HUD.I?.Toast("STASIUN BAWAH TANAH ADA DI UJUNG JALAN TIMUR", UIKit.White);
            AudioManager.I?.Play("sfx_runner_screech", 0.5f, 0.1f);
            Mission.I?.Refresh();
        }

        // ------------------------------------------------------------ cutscene: truk militer menjemput regu rumah sakit
        // Truk masuk dari jalan timur, melambat & memutar balik di pelataran, berhenti dengan bak menghadap pintu rumah sakit.
        // Seorang tentara turun menjaga, polisi & warga berlari bergiliran naik ke bak, truk lalu pergi lagi ke timur.
        const float TurnR = 3.5f;
        static readonly Vector2 PathA = new Vector2(30f, -11.5f), PathB = new Vector2(2f, -11.5f), PathStop = new Vector2(5.6f, -18.5f); // relatif pintu RS
        static float L1 => PathA.x - PathB.x;
        static float L3 => PathStop.x - PathB.x;
        static float PathLen => L1 + Mathf.PI * TurnR + L3;
        // posisi & arah truk pada jarak s sepanjang jalur masuk
        static void PathAt(float s, out Vector2 pos, out float rot)
        {
            var d = HospDoor;
            if (s <= L1) { pos = d + PathA + Vector2.left * s; rot = 180f; return; }
            s -= L1; float arc = Mathf.PI * TurnR;
            if (s <= arc) { float th = Mathf.PI * 0.5f + s / TurnR; var c = d + PathB + Vector2.down * TurnR; pos = c + new Vector2(Mathf.Cos(th), Mathf.Sin(th)) * TurnR; rot = th * Mathf.Rad2Deg + 90f; return; }
            s -= arc; pos = d + PathB + Vector2.down * (2f * TurnR) + Vector2.right * s; rot = 0f;
        }

        static IEnumerator Rescue(Player p, List<Survivor> crew)
        {
            var d = HospDoor; var cam = CameraRig.I; var oldTarget = cam ? cam.target : null;
            var focus = new GameObject("RescueCam").transform; focus.position = p.transform.position;
            if (cam) cam.target = focus;
            Vector2 look = d + new Vector2(4f, -14f); float t = 0f; // antara pintu & tempat truk berhenti, sedikit diperlebar
            void Cam(float dt, bool back)
            {
                t += dt; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 1.6f));
                focus.position = back ? Vector2.Lerp(look, p.transform.position, k) : Vector2.Lerp(p.transform.position, look, k);
                View.WantZoom = back ? Mathf.Lerp(1.18f, 1f, k) : Mathf.Lerp(1f, 1.18f, k);
            }
            // zombie yang kebetulan berdiri di jalur truk disembunyikan selama adegan
            var laneW = new Rect(Lane.xMin, Lane.yMin, Lane.width, Lane.height); var hidden = new List<Enemy>();
            foreach (var e in new List<Enemy>(Enemy.Alive)) if (e && laneW.Contains(e.transform.position)) { e.gameObject.SetActive(false); hidden.Add(e); }

            HUD.I?.Toast("RADIO: \"TRUK EVAKUASI MENUJU PINTU IGD, SIAPKAN YANG SELAMAT!\"", UIKit.Amber);
            PathAt(0f, out var pos, out var rot);
            var truck = MilitaryTruck.Create(Level.I ? Level.I.transform : null, pos, rot);
            float s = 0f, total = PathLen;
            while (s < total - 0.02f)
            {
                float dt = Time.deltaTime; Cam(dt, false);
                float vmax = s < L1 ? 9f : 4.2f, approach = 4.2f + Mathf.Sqrt(2f * 2.6f * Mathf.Max(0f, L1 - s)), stop = 0.5f + Mathf.Sqrt(2f * 2.4f * Mathf.Max(0f, total - s));
                truck.speed = Mathf.Min(vmax, approach, stop); s = Mathf.Min(total, s + truck.speed * dt);
                PathAt(s, out pos, out rot); truck.Move(pos, rot);
                p.Face((Vector2)truck.transform.position - (Vector2)p.transform.position);
                yield return null;
            }
            truck.speed = 0f; truck.Hiss();
            float w = 0f; while (w < 0.5f) { w += Time.deltaTime; Cam(Time.deltaTime, false); yield return null; }
            // tentara melompat turun dari bak & berjaga, pintu belakang sudah diturunkan
            Vector2 rear = (Vector2)truck.transform.position + Vector2.left * 3.15f;
            AudioManager.I?.Play("sfx_crate_open", 0.8f, 0.05f, rear);
            var guard = CutHero.MakeSoldier(truck.transform.parent, rear + new Vector2(-0.5f, -1.35f), SoldierLook.Soldiers[1], WeaponId.Scar, true); guard.left = true;
            HUD.I?.Toast("TENTARA: \"CEPAT NAIK! KAMI BAWA KALIAN KE ZONA AMAN!\"", UIKit.Amber);
            Survivor.TruckDoor = rear;
            w = 0f;
            while (w < 14f)
            {
                float dt = Time.deltaTime; w += dt; Cam(dt, false); guard.Tick(dt);
                Vector2 gp = guard.transform.position; Survivor next = null; foreach (var c in crew) if (c && c.gameObject.activeSelf) { next = c; break; }
                guard.left = next == null || ((Vector2)next.transform.position).x < gp.x; // menoleh ke yang sedang berlari naik
                if (next == null) break;
                p.Face((Vector2)next.transform.position - (Vector2)p.transform.position);
                yield return null;
            }
            Survivor.TruckDoor = null; foreach (var c in crew) if (c) { Survivor.All.Remove(c); UnityEngine.Object.Destroy(c.gameObject); } // sudah di dalam bak truk: keluar dari tim pemain
            HUD.I?.Banner("POLISI & WARGA DIEVAKUASI", UIKit.Amber);
            w = 0f; while (w < 0.6f) { float dt = Time.deltaTime; w += dt; Cam(dt, false); guard.Tick(dt); yield return null; }
            UnityEngine.Object.Destroy(guard.gameObject); // naik kembali ke bak
            AudioManager.I?.Play("sfx_crate_open", 0.7f, 0.05f, rear);
            w = 0f; while (w < 0.5f) { w += Time.deltaTime; Cam(Time.deltaTime, false); yield return null; }
            // truk berangkat ke timur, kamera kembali ke pemain
            t = 0f; float x0 = truck.transform.position.x;
            while (truck && truck.transform.position.x < d.x + 44f)
            {
                float dt = Time.deltaTime; Cam(dt, true);
                truck.speed = Mathf.Min(11f, truck.speed + 3.2f * dt);
                truck.Move((Vector2)truck.transform.position + Vector2.right * truck.speed * dt, 0f);
                if (t > 1.8f && truck.transform.position.x > x0 + 14f) break; // sudah cukup jauh dari layar
                yield return null;
            }
            float fade = 0f; while (truck && fade < 1.2f) { float dt = Time.deltaTime; fade += dt; truck.speed = Mathf.Min(11f, truck.speed + 3.2f * dt); truck.Move((Vector2)truck.transform.position + Vector2.right * truck.speed * dt, 0f); truck.Fade(1f - fade / 1.2f); yield return null; }
            if (truck) UnityEngine.Object.Destroy(truck.gameObject);
            foreach (var e in hidden) if (e) e.gameObject.SetActive(true);
            if (cam && cam.target == focus) cam.target = oldTarget ? oldTarget : p.transform;
            UnityEngine.Object.Destroy(focus.gameObject);
        }

        // ------------------------------------------------------------ model
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        const float Glass = 2f, Lamp = 3f, Steel = 7f, Concrete = 11f;

        // kanopi IGD menempel di dinding gedung (asal = muka dinding, -y = ke jalan): atap beton dengan lis merah, empat tiang,
        // pintu kaca geser (salah satu pecah), papan "RUMAH SAKIT" & palang merah menyala, rambu IGD, undakan & ramp
        static void HospFrontM(MB b)
        {
            var white = G(226, 224, 216); var red = G(196, 36, 32); var dark = G(40, 44, 48);
            CarModel.Box(b, P(0f, -0.35f, 0.08f), new Vector3(8.4f, 0.7f, 0.16f), G(170, 168, 160), Concrete);           // undakan
            CarModel.Box(b, P(0f, -2.6f, 0.03f), new Vector3(9.4f, 3.8f, 0.06f), G(150, 150, 146), Concrete);             // pelataran drop-off
            for (int i = 0; i < 7; i++) CarModel.Box(b, P(-3.6f + i * 1.2f, -4.4f, 0.065f), new Vector3(0.5f, 0.2f, 0.01f), G(220, 200, 60)); // marka kuning
            // dinding kaca & pintu geser
            CarModel.Box(b, P(0f, 0.05f, 1.3f), new Vector3(6.4f, 0.12f, 2.6f), dark);
            for (int i = 0; i < 4; i++)
            {
                float x = -2.4f + i * 1.6f; bool broken = i == 2;
                CarModel.Box(b, P(x, -0.04f, 1.15f), new Vector3(1.45f, 0.04f, 2.1f), broken ? G(20, 26, 30) : G(120, 170, 190, 0.2f), broken ? 0f : Glass);
                CarModel.Box(b, P(x + 0.72f, -0.06f, 1.15f), new Vector3(0.05f, 0.05f, 2.2f), G(160, 164, 168), Steel);
            }
            for (int k = 0; k < 6; k++) CarModel.Box(b, P(0.8f + k * 0.12f, -0.4f - (k % 3) * 0.25f, 0.01f), new Vector3(0.12f, 0.08f, 0.01f), G(170, 200, 210, 0.2f), Glass); // pecahan kaca
            // atap kanopi
            CarModel.Box(b, P(0f, -2.2f, 2.85f), new Vector3(9f, 4.4f, 0.22f), white, Concrete);
            CarModel.Box(b, P(0f, -4.42f, 2.85f), new Vector3(9.1f, 0.08f, 0.3f), red);
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * 4.52f, -2.2f, 2.85f), new Vector3(0.08f, 4.5f, 0.3f), red);
            foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { -1.6f, -4.0f }) CarModel.Cyl(b, P(s * 3.9f, y, 0f), P(s * 3.9f, y, 2.75f), 0.16f, 0.16f, white, 10, null, Concrete);
            for (int i = 0; i < 3; i++) CarModel.Box(b, P(-2.5f + i * 2.5f, -2.2f, 2.73f), new Vector3(1.2f, 0.3f, 0.02f), G(255, 250, 230, 1f), Lamp);      // lampu plafon
            // papan nama di atas kanopi
            CarModel.Box(b, P(0f, -3.9f, 3.45f), new Vector3(6.2f, 0.2f, 0.9f), white);
            CarModel.Text(b, "RUMAH SAKIT", P(0.5f, -4.01f, 3.45f), Vector3.right, Vector3.back, 0.06f, red);
            CarModel.Box(b, P(-2.5f, -4.02f, 3.45f), new Vector3(0.7f, 0.02f, 0.2f), G(255, 60, 50, 1f), Lamp);
            CarModel.Box(b, P(-2.5f, -4.02f, 3.45f), new Vector3(0.2f, 0.02f, 0.7f), G(255, 60, 50, 1f), Lamp);
            // rambu IGD di tiang kiri
            CarModel.Box(b, P(-3.9f, -4.25f, 2.1f), new Vector3(1.1f, 0.06f, 0.45f), red);
            CarModel.Text(b, "IGD", P(-3.9f, -4.29f, 2.1f), Vector3.right, Vector3.back, 0.03f, white);
            // ramp kursi roda & pagar
            CarModel.Box(b, P(5.2f, -0.9f, 0.06f), new Vector3(1.4f, 1.8f, 0.12f), G(160, 158, 150), Concrete);
            CarModel.Cyl(b, P(4.5f, -1.8f, 0.9f), P(4.5f, 0f, 0.9f), 0.03f, 0.03f, G(180, 184, 188), 6, null, Steel);
            // brankar terbalik & kantong mayat di pelataran
            CarModel.Box(b, P(2.4f, -2.4f, 0.35f), new Vector3(0.7f, 2.0f, 0.06f), G(190, 194, 198), Steel);
            CarModel.Box(b, P(-1.6f, -3.0f, 0.12f), new Vector3(2.0f, 0.7f, 0.24f), G(30, 34, 30));
            CarModel.Box(b, P(-0.4f, -1.6f, 0.11f), new Vector3(0.7f, 1.9f, 0.22f), G(28, 32, 28));
        }

        // pintu masuk stasiun: tangga turun ke selatan di antara dinding granit berkaca, kanopi kaca melengkung, papan nama biru
        // menyala, gerbang besi gulung yang terbuka setengah. Asal = muka dinding selatan, +y = ke plaza.
        static void SubwayM(MB b)
        {
            var granite = G(92, 96, 100, 0.3f); var steel = G(150, 156, 160, 0.5f); var blue = G(30, 80, 170);
            const int N = 10; const float L = 4.6f, Wd = 4.6f;
            for (int i = 0; i < N; i++)
            {   // anak tangga: makin ke dalam makin gelap (kesan turun ke bawah tanah)
                float y0 = L - (i + 1) * (L / N), y1 = L - i * (L / N); float k = i / (float)(N - 1);
                var c = Color.Lerp(G(150, 148, 140), G(6, 6, 8), Mathf.Pow(k, 0.7f));
                CarModel.Box(b, P(0f, (y0 + y1) * 0.5f, 0.004f), new Vector3(Wd, y1 - y0, 0.008f), c, Concrete);
                CarModel.Box(b, P(0f, y1 - 0.04f, 0.01f), new Vector3(Wd, 0.06f, 0.01f), Color.Lerp(G(220, 190, 40), G(10, 10, 10), k)); // garis anti-selip
            }
            CarModel.Box(b, P(0f, L + 0.25f, 0.01f), new Vector3(Wd, 0.5f, 0.02f), G(210, 180, 40));                        // ubin pemandu kuning
            CarModel.Box(b, P(0f, 0.15f, 1.4f), new Vector3(Wd + 0.6f, 0.3f, 2.8f), G(10, 10, 12));                          // ujung terowongan gelap
            foreach (int s in new[] { -1, 1 })
            {
                float x = s * (Wd * 0.5f + 0.25f);
                CarModel.Box(b, P(x, L * 0.5f + 0.1f, 0.55f), new Vector3(0.5f, L + 0.2f, 1.1f), granite, Concrete);       // dinding granit
                CarModel.Box(b, P(x, L * 0.5f + 0.1f, 1.12f), new Vector3(0.56f, L + 0.26f, 0.06f), steel, Steel);
                CarModel.Box(b, P(x, L * 0.5f + 0.1f, 1.6f), new Vector3(0.04f, L + 0.2f, 0.9f), G(120, 170, 200, 0.2f), Glass); // panel kaca
                CarModel.Cyl(b, P(x - s * 0.3f, 0.2f, 0.9f), P(x - s * 0.3f, L, 0.9f), 0.035f, 0.035f, steel, 6, null, Steel);  // pegangan
                for (float y = 0.4f; y < L; y += 1.4f) CarModel.Cyl(b, P(x, y, 1.1f), P(x, y, 2.6f), 0.05f, 0.05f, steel, 6, null, Steel); // tiang kanopi
            }
            // kanopi kaca melengkung: panel kaca gelap kebiruan yang mengilap (bercak debu beda-beda) di antara rangka baja lengkung
            // tiap 0.95 m dan batang memanjang di tiap sambungan panel; lampu neon di bawah rangka. (Dulu 8 bidang biru polos.)
            {
                const int Seg = 12; float R = Wd * 0.5f + 0.35f, y0 = -0.1f, y1 = L + 0.4f; int bays = Mathf.RoundToInt((y1 - y0) / 0.95f); float bay = (y1 - y0) / bays;
                Vector3 A(float a, float y, float lift = 0f) => P(-Mathf.Cos(a) * (R + lift), y, 2.6f + Mathf.Sin(a) * (0.8f + lift) + lift * 0.2f);
                for (int i = 0; i < Seg; i++)
                    for (int j = 0; j < bays; j++)
                    {
                        float a0 = Mathf.PI * i / Seg, a1 = Mathf.PI * (i + 1) / Seg, ya = y0 + j * bay, yb = ya + bay;
                        float dirt = Mathf.PerlinNoise(i * 0.61f + 3.1f, j * 0.73f + 1.7f);
                        var pane = Color.Lerp(G(40, 62, 78, 0.12f), G(92, 98, 92, 0.6f), dirt * dirt * 0.8f);
                        b.Quad(A(a0, ya), A(a1, ya), A(a1, yb), A(a0, yb), pane, false, Vector3.back);
                    }
                var rib = G(170, 176, 180, 0.35f);
                for (int j = 0; j <= bays; j++)
                    for (int i = 0; i < Seg; i++) { float y = y0 + j * bay; CarModel.Cyl(b, A(Mathf.PI * i / Seg, y, 0.03f), A(Mathf.PI * (i + 1) / Seg, y, 0.03f), 0.045f, 0.045f, rib, 6, null, Steel); }
                for (int i = 0; i <= Seg; i++) { float a = Mathf.PI * i / Seg; CarModel.Cyl(b, A(a, y0, 0.025f), A(a, y1, 0.025f), i == 0 || i == Seg ? 0.06f : 0.028f, i == 0 || i == Seg ? 0.06f : 0.028f, rib, 6, null, Steel); }
                for (int j = 1; j < bays; j += 2) CarModel.Box(b, P(0f, y0 + j * bay, 2.62f), new Vector3(0.9f, 0.08f, 0.04f), G(235, 240, 255, 1f), Lamp); // neon di bawah kanopi
            }
            CarModel.Box(b, P(0f, L + 0.4f, 2.6f), new Vector3(Wd + 0.8f, 0.1f, 0.12f), steel, Steel);
            // papan nama stasiun di depan kanopi
            CarModel.Box(b, P(0f, L + 0.55f, 3.25f), new Vector3(4.4f, 0.16f, 0.8f), blue);
            CarModel.Text(b, "STASIUN", P(0.45f, L + 0.45f, 3.3f), Vector3.right, Vector3.back, 0.05f, G(240, 244, 255, 1f));
            CarModel.Cyl(b, P(-1.7f, L + 0.46f, 3.25f), P(-1.7f, L + 0.44f, 3.25f), 0.3f, 0.3f, G(240, 244, 255, 1f), 16, null, Lamp); // logo bulat
            CarModel.Box(b, P(-1.7f, L + 0.42f, 3.25f), new Vector3(0.36f, 0.02f, 0.08f), blue);
            CarModel.Box(b, P(0f, L + 0.45f, 2.92f), new Vector3(4.2f, 0.04f, 0.06f), G(180, 220, 255, 1f), Lamp);         // strip lampu
            // gerbang besi gulung terbuka setengah di ujung tangga
            CarModel.Box(b, P(0f, 0.35f, 2.2f), new Vector3(Wd, 0.1f, 0.8f), G(120, 124, 128, 0.5f), Steel);
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(0f, 0.3f, 1.85f + i * 0.12f), new Vector3(Wd, 0.02f, 0.02f), G(80, 84, 88, 0.5f), Steel);
        }
    }

    // pemicu turun ke stasiun: pemain menuruni tangga -> layar hitam -> chapter 2 selesai
    public class SubwayGate : MonoBehaviour
    {
        Vector2 mouth; bool fired;
        public void Init(Vector2 m) => mouth = m;
        void Update()
        {
            if (fired) return;
            var p = Player.I; if (!p || p.Dead || Player.Cine || Game.I.State != GameState.Playing) return;
            Vector2 pp = p.transform.position;
            if (Mathf.Abs(pp.x - mouth.x) < 2.1f && pp.y > mouth.y && pp.y - mouth.y < 3.6f) { fired = true; StartCoroutine(Descend(p)); }
        }
        IEnumerator Descend(Player p)
        {
            Player.Cine = true; p.Face(Vector2.down);
            Player.CineTo = new Vector2(mouth.x, mouth.y + 0.5f);
            ScreenFade.To(1f, 1.2f);
            var src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f;
            float vol = Settings.Master / 100f * Settings.Sfx / 100f;
            for (int i = 0; i < 6; i++) { src.pitch = i % 2 == 0 ? 1f : 1.12f; src.PlayOneShot(HospitalLift.StepClip, (0.45f - i * 0.05f) * vol); yield return new WaitForSeconds(0.3f); }
            p.CineHide(true);
            yield return new WaitForSeconds(0.4f);
            Player.Cine = false; Player.CineTo = null;
            Mission.I?.Extract();
            ScreenFade.To(0f, 0.8f);
        }
    }

    // truk evakuasi tentara untuk cutscene penjemputan: model truk pos militer (varian bak terbuka berbangku), lampu depan menyala,
    // lampu rem, collider kinematik (mendorong zombie yang menghalangi), suara mesin diesel prosedural yang ikut laju truk.
    public class MilitaryTruck : MonoBehaviour
    {
        public float speed;
        Rigidbody2D rb; AudioSource eng, fx; Light2D[] lamps; Light2D[] tails; float baseVol = 1f;
        static AudioClip idleClip, hissClip;

        public static MilitaryTruck Create(Transform parent, Vector2 pos, float rot)
        {
            var go = new GameObject("RescueTruck"); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.rotation = Quaternion.Euler(0, 0, rot);
            var me = CampModel.ArmyTruck(4);
            CarModel.Part(go.transform, "model", me, CarModel.Mat, Order.Wall + 1); CarModel.Part(go.transform, "shadow", me, CarModel.ShadowMat, Order.Blood + 1);
            var m = go.AddComponent<MilitaryTruck>();
            go.layer = Layers.Wall;
            m.rb = go.AddComponent<Rigidbody2D>(); m.rb.bodyType = RigidbodyType2D.Kinematic; m.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<BoxCollider2D>().size = new Vector2(5.6f, 2.0f);
            m.lamps = new Light2D[2]; m.tails = new Light2D[2];
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? -0.46f : 0.46f;
                var l = LightKit.Make("TruckLamp", go.transform, Light2D.LightType.Point); l.transform.localPosition = new Vector3(2.75f, y, 0f); l.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                l.color = new Color(1f, 0.93f, 0.78f); l.pointLightOuterRadius = 10f; l.pointLightInnerRadius = 4f; l.pointLightOuterAngle = 62f; l.pointLightInnerAngle = 26f; l.falloffIntensity = 0.42f; l.intensity = 1.5f; // jari-jari dalam besar: sorot sampai ke aspal
                m.lamps[i] = l;
                var r = LightKit.Make("TruckTail", go.transform, Light2D.LightType.Point); r.transform.localPosition = new Vector3(-2.95f, y * 1.7f, 0f);
                r.color = new Color(1f, 0.12f, 0.08f); r.pointLightOuterRadius = 1.8f; r.pointLightInnerRadius = 0.1f; r.falloffIntensity = 0.7f; r.intensity = 0.9f;
                m.tails[i] = r;
            }
            Clips();
            m.eng = go.AddComponent<AudioSource>(); m.eng.playOnAwake = false; m.eng.spatialBlend = 0f; m.eng.loop = true; m.eng.clip = idleClip; m.eng.volume = 0f; m.eng.Play();
            m.fx = go.AddComponent<AudioSource>(); m.fx.playOnAwake = false; m.fx.spatialBlend = 0f;
            return m;
        }

        public void Move(Vector2 pos, float rot) { rb.MovePosition(pos); rb.MoveRotation(rot); }
        public void Hiss() { if (fx && hissClip) fx.PlayOneShot(hissClip, 0.55f * Vol); foreach (var t in tails) if (t) t.intensity = 1.6f; }
        public void Fade(float k) { baseVol = Mathf.Clamp01(k); }
        static float Vol => Settings.Master / 100f * Settings.Sfx / 100f;

        void Update()
        {
            if (!eng) return;
            var pl = Player.I; float dist = pl ? Vector2.Distance(pl.transform.position, transform.position) : 20f;
            float near = Mathf.Lerp(0.55f, 0.05f, Mathf.Clamp01(dist / 40f));
            eng.volume = near * baseVol * Vol * (Game.I && Game.I.State == GameState.Playing ? 1f : 0f);
            eng.pitch = Mathf.Lerp(eng.pitch, 0.82f + speed * 0.055f, Time.deltaTime * 4f);
            if (speed > 0.5f) foreach (var t in tails) if (t) t.intensity = Mathf.MoveTowards(t.intensity, 0.9f, Time.deltaTime * 2f);
        }

        // suara dibuat sekali: deru diesel 2 detik yang menyambung mulus & desis rem angin
        static void Clips()
        {
            if (idleClip && hissClip) return;
            const int sr = 44100; const float Tau = Mathf.PI * 2f; var r = new System.Random(17);
            float lp = 0f, lp2 = 0f; var idle = new float[sr * 2];
            for (int i = 0; i < idle.Length; i++)
            {
                float t = i / (float)sr, n = (float)r.NextDouble() * 2f - 1f; lp += (n - lp) * 0.04f; lp2 += (n - lp2) * 0.25f;
                float fire = 0.55f + 0.45f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Tau * 16f * t), 3f); // denyut silinder (16 Hz, pas dalam 2 detik)
                float body = Mathf.Sin(Tau * 32f * t) * 0.34f + Mathf.Sin(Tau * 64f * t + 0.6f) * 0.17f + Mathf.Sin(Tau * 96f * t + 1.1f) * 0.08f + Mathf.Sin(Tau * 48f * t) * 0.1f;
                idle[i] = Mathf.Clamp((body + lp * 2.6f + lp2 * 0.08f) * fire * 0.8f, -1f, 1f);
            }
            var hiss = new float[(int)(sr * 0.9f)]; float hp = 0f, prev = 0f;
            for (int i = 0; i < hiss.Length; i++)
            {
                float t = i / (float)sr, n = (float)r.NextDouble() * 2f - 1f; hp = 0.82f * (hp + n - prev); prev = n;
                hiss[i] = hp * 0.5f * Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t / 0.02f);
            }
            idleClip = AudioClip.Create("truck_idle", idle.Length, 1, sr, false); idleClip.SetData(idle, 0);
            hissClip = AudioClip.Create("truck_hiss", hiss.Length, 1, sr, false); hissClip.SetData(hiss, 0);
        }
    }

    // pintu kaca utama di dinding selatan ruang depan lobi: mendekat (setelah tiba di lobi) -> pintu bergeser terbuka ->
    // keluar ke jalanan kota (Game.GoStreet membangun peta jalanan)
    public class HospitalExit : MonoBehaviour
    {
        Vector2 face; Transform[] panels; bool fired; float t;
        public static HospitalExit Create(Transform parent, Vector2 near)
        {
            var lv = Level.I; var c = Level.Cell(near); int y = c.y; while (y > 0 && lv.At(c.x, y) != '#') y--;
            var go = new GameObject("MainExit"); go.transform.SetParent(parent, false); go.transform.position = new Vector2(near.x, y + 1f);
            var ex = go.AddComponent<HospitalExit>(); ex.face = go.transform.position;
            CarModel.Part(go.transform, "m", HospitalWorld.Get("MainDoorFrame", FrameM), CarModel.Mat, Order.Wall + 2);
            ex.panels = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var pt = new GameObject("Panel" + i).transform; pt.SetParent(go.transform, false); pt.localPosition = new Vector3(-2.4f + i * 1.6f, 0f, 0f);
                CarModel.Part(pt, "m", HospitalWorld.Get("MainDoorPanel", PanelM), CarModel.Mat, Order.Wall + 3); ex.panels[i] = pt;
            }
            var l = LightKit.Make("ExitGlow", go.transform, Light2D.LightType.Point); l.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            l.pointLightOuterRadius = 5f; l.pointLightInnerRadius = 0.5f; l.intensity = 0.5f; l.color = new Color(0.4f, 1f, 0.55f);
            return ex;
        }
        void Update()
        {
            if (fired) { t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.9f)); for (int i = 0; i < 4; i++) panels[i].localPosition = new Vector3(-2.4f + i * 1.6f + (i < 2 ? -1f : 1f) * k * 1.5f, 0f, 0f); return; }
            if (HospitalLift.Stage < 4) return;
            var p = Player.I; if (!p || p.Dead || Player.Cine || Game.I.State != GameState.Playing) return;
            Vector2 pp = p.transform.position;
            if (Mathf.Abs(pp.x - face.x) < 3.2f && pp.y > face.y && pp.y - face.y < 2.4f) { fired = true; StartCoroutine(Out(p)); }
        }
        IEnumerator Out(Player p)
        {
            Player.Cine = true; Player.CineTo = new Vector2(face.x, face.y + 0.6f); p.Face(Vector2.down);
            AudioManager.I?.Play("sfx_door_open", 0.9f);
            yield return new WaitForSeconds(0.7f);
            ScreenFade.To(1f, 0.7f);
            yield return new WaitForSeconds(0.8f);
            Player.Cine = false; Player.CineTo = null;
            Game.I.GoStreet();
        }

        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        // kusen pintu utama: rangka aluminium, papan "PINTU UTAMA", lampu EXIT hijau, keset
        static void FrameM(MB b)
        {
            var al = G(170, 176, 182, 0.5f);
            CarModel.Box(b, P(0f, 0.06f, 2.3f), new Vector3(6.8f, 0.2f, 0.2f), al, 7f);
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * 3.3f, 0.06f, 1.1f), new Vector3(0.2f, 0.2f, 2.2f), al, 7f);
            CarModel.Box(b, P(0f, 0.08f, 2.7f), new Vector3(3.2f, 0.12f, 0.5f), G(30, 120, 70));
            CarModel.Text(b, "PINTU UTAMA", P(0f, 0.01f, 2.7f), Vector3.right, Vector3.back, 0.026f, G(240, 250, 240, 1f));
            CarModel.Box(b, P(2.6f, 0.02f, 2.62f), new Vector3(0.6f, 0.06f, 0.22f), G(60, 255, 120, 1f), 3f);
            CarModel.Box(b, P(0f, 0.9f, 0.006f), new Vector3(5.6f, 1.6f, 0.01f), G(36, 36, 38));
        }
        static void PanelM(MB b)
        {
            CarModel.Box(b, P(0f, 0.08f, 1.1f), new Vector3(1.55f, 0.05f, 2.15f), G(130, 180, 200, 0.2f), 2f);
            CarModel.Box(b, P(0f, 0.1f, 0.05f), new Vector3(1.55f, 0.07f, 0.1f), G(170, 176, 182, 0.5f), 7f);
            CarModel.Box(b, P(0.7f, 0.1f, 1.1f), new Vector3(0.06f, 0.07f, 2.2f), G(170, 176, 182, 0.5f), 7f);
            CarModel.Box(b, P(0.5f, 0.12f, 1.0f), new Vector3(0.04f, 0.04f, 0.4f), G(200, 204, 208, 0.3f), 7f);
        }
    }
}
