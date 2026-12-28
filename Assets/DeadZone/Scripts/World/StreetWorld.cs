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
        static float stationWall;
        static readonly List<(Vector2 pos, float rot, int kind)> parked = new List<(Vector2, float, int)>();
        internal static void ResetStatics() { Station = HospDoor = Vector2.zero; parked.Clear(); }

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
            parked.Add((HospDoor + new Vector2(14f, -10.5f), 120f, CarModel.Police));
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
            Fire.Create(root, HospDoor + new Vector2(3f, -12f), 0.35f, true, false);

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

        // dipanggil setelah peta jalanan dibangun (Game.GoStreet): keluar dari pintu kaca, kamera memperlihatkan jalanan
        public static IEnumerator Arrive()
        {
            var p = Player.I; if (!p) yield break;
            Player.Cine = true; Vector2 at = p.transform.position; p.Face(Vector2.down);
            Player.CineTo = at + Vector2.down * 2.2f;
            ScreenFade.To(0f, 1.1f);
            float t = 0f; while (t < 1.2f) { t += Time.deltaTime; yield return null; }
            Player.Cine = false; Player.CineTo = null;
            HUD.I?.Banner("JALANAN KOTA", UIKit.Amber);
            HUD.I?.Toast("STASIUN BAWAH TANAH ADA DI UJUNG JALAN TIMUR", UIKit.White);
            AudioManager.I?.Play("sfx_runner_screech", 0.5f, 0.1f);
            Mission.I?.Refresh();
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
            // kanopi kaca melengkung
            for (int i = 0; i < 8; i++)
            {
                float a0 = Mathf.PI * i / 8f, a1 = Mathf.PI * (i + 1) / 8f; float R = Wd * 0.5f + 0.35f;
                Vector3 A(float a, float y) => P(-Mathf.Cos(a) * R, y, 2.6f + Mathf.Sin(a) * 0.8f);
                b.Quad(A(a0, -0.1f), A(a1, -0.1f), A(a1, L + 0.4f), A(a0, L + 0.4f), G(120, 170, 200, 0.2f), false, Vector3.back);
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
