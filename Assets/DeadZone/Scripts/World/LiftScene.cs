using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Cutscene lift barang macet (chapter 2, lantai 5 -> lantai 4). Kabin lift dibangun sebagai set potongan (tanpa dinding depan &
    // plafon, seperti rumah boneka) di ruang kosong antara lantai 4 dan lantai 3; kamera dikunci ke kabin (HospitalZone.CineRect).
    // Tokohnya "boneka" dengan rangka & model 3D yang sama dengan pemain:
    //   turun (lampu kabin, angka lantai) -> hentakan, lift macet, percikan api dari atas, tokoh terhuyung & jongkok
    //   -> listrik padam, lampu berkedip mati, lampu darurat merah, tokoh menyalakan senter & menyapu kabin
    //   -> menekan tombol & interkom (tidak merespons) -> memecahkan kaca kotak ALAT DARURAT, mengambil linggis
    //   -> mencongkel pintu sedikit demi sedikit (logam menjerit, percikan api, ada erangan zombie di luar)
    //   -> pintu terbuka: lantai 4 di bawah ambang kabin, tokoh melompat turun -> pemain muncul di depan lift lantai 4.
    public class LiftScene : MonoBehaviour
    {
        const float HW = 1.3f, D = 1.0f, H = 2.5f, DW = 0.64f, DH = 2.1f; // setengah lebar kabin, setengah dalam, tinggi; setengah lebar & tinggi pintu
        Vector2 o;
        Transform doorL, doorR, glass, shelfBar, led;
        Light2D lamp, red, torch, beyond; Canvas hud;
        float lampK = 1f, redK, torchK, beyondK, doorK, flickT;
        public float Zoom = 0.36f;
        // boneka
        Transform pup; SoldierRig rig; Vector2 feet, aim = Vector2.down, vel; float aimAng, waveK, drop; bool faceLeft, armed, aimInit;
        public bool Talk, Kneel, Raise;
        public Vector2 Focus => o + new Vector2(0f, 0.3f);
        Vector2 W(float x, float y) => o + new Vector2(x, y);
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);

        public static LiftScene Create(Vector2 origin)
        {
            var go = new GameObject("LiftScene"); if (Level.I) go.transform.SetParent(Level.I.transform, false); go.transform.position = origin; // ikut terhapus bersama level
            var s = go.AddComponent<LiftScene>(); s.o = origin; s.Build(); return s;
        }

        Transform Part(string key, Action<MB> make, Vector2 at, float h = 0f)
        {
            var t = new GameObject(key).transform; t.SetParent(transform, false); t.position = new Vector3(at.x, at.y, -h);
            CarModel.Part(t, "m", HospitalWorld.Get(key, make), CarModel.Mat, Order.Wall + 1); return t;
        }
        Light2D Lamp(Vector2 at, float radius, Color c, Light2D.LightType type = Light2D.LightType.Point)
        {
            var l = LightKit.Make("LiftSceneLight", transform, type); l.transform.position = at;
            l.pointLightOuterRadius = radius; l.pointLightInnerRadius = 0.2f; l.color = c; l.intensity = 0f; l.falloffIntensity = 0.65f; return l;
        }

        void Build()
        {
            Part("LsBeyond", Beyond, o);
            Part("LsCabin", Cabin, o);
            doorL = Part("LsDoorL", b => Door(b, -1), W(-DW * 0.5f, D + 0.1f));
            doorR = Part("LsDoorR", b => Door(b, 1), W(DW * 0.5f, D + 0.1f));
            Part("LsCabinet", Cabinet, W(-DW - 0.36f, D));
            glass = Part("LsGlass", b => CarModel.Box(b, P(0f, -0.135f, 1.25f), new Vector3(0.3f, 0.008f, 0.54f), G(170, 200, 215, 0.05f)), W(-DW - 0.36f, D));
            shelfBar = Part("LsBarV", BarV, W(-DW - 0.36f, D));
            led = Part("LsLed", b => { CarModel.Box(b, P(0f, -0.02f, 2.27f), new Vector3(0.2f, 0.012f, 0.14f), G(255, 70, 40, 1f), 3f); CarModel.Text(b, "5", P(0f, -0.03f, 2.27f), Vector3.right, Vector3.back, 0.018f, G(255, 230, 200, 1f), 3f); }, W(0f, D));
            lamp = Lamp(W(0f, 0.5f), 4.2f, new Color(1f, 0.93f, 0.8f)); lamp.intensity = 0.95f;
            red = Lamp(W(0f, 0.6f), 3.6f, new Color(1f, 0.1f, 0.06f));
            beyond = Lamp(W(0f, D + 1.4f), 2.4f, new Color(0.9f, 0.18f, 0.12f));
            torch = Lamp(W(0f, 0f), 5.5f, new Color(1f, 0.95f, 0.82f), Light2D.LightType.Point);
            torch.pointLightOuterAngle = 60f; torch.pointLightInnerAngle = 22f;
            // boneka: rangka & model pemain
            var go = new GameObject("LiftHero"); go.transform.SetParent(transform, false); pup = go.transform;
            var sh = Art.MakeSprite("shadow", pup, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, -0.45f, 0); sh.transform.localScale = new Vector3(0.7f, 0.32f, 1f);
            var vis = new GameObject("Visual").transform; vis.SetParent(pup, false); vis.localPosition = new Vector3(0, -0.45f, 0);
            rig = SoldierRig.Create(vis, SoldierLook.Hero, WeaponId.Shotgun); rig.SoftTurn = true; rig.Enable3D(); rig.HideGun(true);
            Cop.Fill(pup);
            SetFeet(W(0.15f, -0.25f));
            View.Zoom = View.WantZoom = Zoom;                                       // langsung dekat (layar masih hitam)
            if (HUD.I) { hud = HUD.I.GetComponentInParent<Canvas>(); if (hud) { hud = hud.rootCanvas; hud.enabled = false; } } // HUD disembunyikan selama adegan
        }

        // ---------------------------------------------------------------- kendali adegan
        public void SetFeet(Vector2 p) { feet = p; pup.position = p + new Vector2(0f, 0.45f); }
        public void Look(Vector2 dir) { if (dir.sqrMagnitude > 1e-4f) aim = dir.normalized; }
        public void LookAt(float x, float y) => Look(W(x, y) - feet);
        public IEnumerator Walk(float x, float y, float speed = 1.6f)
        {
            var to = W(x, y);
            while ((to - feet).sqrMagnitude > 0.0009f)
            {
                var d = to - feet; float step = Mathf.Min(d.magnitude, speed * Time.deltaTime);
                vel = d.normalized * speed; aim = d.normalized; SetFeet(feet + d.normalized * step); yield return null;
            }
            vel = Vector2.zero;
        }
        public void Wave(float k) => waveK = k;
        public void Hurt() => rig.motion.Hurt();
        public void Yank() { rig.motion.Shot(); rig.motion.Hurt(); }
        public void Lamp(bool on) => lampK = on ? 1f : 0f;
        public void Flicker(float t) => flickT = t;
        public void Red(bool on) => redK = on ? 1f : 0f;
        public void Torch(bool on) => torchK = on ? 1f : 0f;
        public void LedOff() { if (led) led.gameObject.SetActive(false); }
        public void Doors(float k) { doorK = k; beyondK = Mathf.Clamp01(k * 1.4f); }
        public void Drop(float d) => drop = d;
        public void BreakGlass()
        {
            if (glass) glass.gameObject.SetActive(false);
            var fx = FX.I; if (!fx) return; var c = W(-DW - 0.36f, D - 0.14f); var r = new System.Random(9);
            for (int i = 0; i < 12; i++)
            {
                var a = new Vector3(c.x + (float)(r.NextDouble() - 0.5) * 0.28f, c.y, -(1.0f + (float)r.NextDouble() * 0.5f));
                fx.Line3(a, a + new Vector3((float)(r.NextDouble() - 0.5) * 0.4f, -(0.1f + (float)r.NextDouble() * 0.4f), 0.3f + (float)r.NextDouble() * 0.6f), new Color(0.75f, 0.9f, 1f, 0.9f), 0.015f, 0.35f);
            }
        }
        public void TakeBar()
        {   // linggis dari kotak ke tangan: pose dua tangan seperti shotgun, mesh senjata diganti linggis
            if (shelfBar) shelfBar.gameObject.SetActive(false);
            armed = true; rig.HideGun(false); var g = rig.GunNode;
            if (g) g.GetComponent<MeshFilter>().sharedMesh = HospitalWorld.Get("LsBarHand", BarHand); else rig.GunSprite(BarSprite());
        }
        public void Sparks(Vector2 local, float h, int n, float spread = 0.6f)
        {
            var fx = FX.I; if (!fx) return; var c = W(local.x, local.y);
            for (int i = 0; i < n; i++)
            {
                var a = new Vector3(c.x, c.y, -h);
                var d = new Vector3(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-0.7f, -0.1f), UnityEngine.Random.Range(0.1f, 0.8f));
                fx.Line3(a, a + d, new Color(1f, UnityEngine.Random.Range(0.7f, 1f), 0.35f), 0.03f, UnityEngine.Random.Range(0.12f, 0.3f));
            }
            fx.LightFlash(c, new Color(1f, 0.75f, 0.4f), 2.2f, 1f, 0.15f);
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            View.WantZoom = Zoom;
            // lampu kabin (berkedip saat hentakan / padam), lampu darurat merah berdenyut, cahaya merah lantai 4 di balik pintu
            if (flickT > 0f) flickT -= dt;
            float lk = lampK * (flickT > 0f ? (Mathf.PerlinNoise(now * 23f, 0.4f) > 0.5f ? 1f : 0.08f) : 1f);
            lamp.intensity = Mathf.MoveTowards(lamp.intensity, 0.95f * lk, dt * 12f);
            red.intensity = redK * (0.28f + 0.42f * Mathf.Pow(Mathf.Abs(Mathf.Sin(now * 1.7f)), 3f));
            beyond.intensity = beyondK * (0.35f + 0.15f * Mathf.Sin(now * 2.3f));
            // pintu geser ke balik panel samping
            float k = Mathf.SmoothStep(0f, 1f, doorK) * DW * 0.96f;
            doorL.position = new Vector3(o.x - DW * 0.5f - k, o.y + D + 0.1f, 0f); doorR.position = new Vector3(o.x + DW * 0.5f + k, o.y + D + 0.1f, 0f);
            // boneka
            float want = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
            if (!aimInit) { aimInit = true; aimAng = want; }
            aimAng = Mathf.MoveTowardsAngle(aimAng, want, 300f * dt);
            var sd = new Vector2(Mathf.Cos(aimAng * Mathf.Deg2Rad), Mathf.Sin(aimAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.3f : sd.x < -0.3f) faceLeft = !faceLeft;
            rig.Face(faceLeft); rig.talking = Talk; rig.motion.kneel = Kneel; rig.motion.aiming = armed && Raise;
            rig.transform.localPosition = new Vector3(0f, 0f, drop);
            rig.Tick(dt, (Vector2)pup.position + sd * 2.5f, vel, -1f, waveK);
            torch.intensity = Mathf.MoveTowards(torch.intensity, torchK * 0.95f, dt * 6f);
            torch.transform.position = (Vector2)pup.position + sd * 0.25f;
            torch.transform.rotation = Quaternion.Euler(0f, 0f, aimAng - 90f);
        }

        void OnDestroy() { View.WantZoom = 1f; View.Zoom = 1f; if (hud) hud.enabled = true; }

        // linggis untuk rangka sprite: digambar di tekstur seukuran sprite shotgun (pivot genggaman & skala sama) - batang merah bergaris
        // terang, garis tepi gelap seperti sprite senjata, cakar baja melengkung di depan, ujung pipih di belakang
        static Sprite bar;
        static Sprite BarSprite()
        {
            if (bar) return bar;
            var s = SoldierArt.Gun(Balance.Weapons[(int)WeaponId.Shotgun], false); if (!s) return null;
            int tw = s.texture.width, th = s.texture.height; var px = new Color32[tw * th];
            var rc = s.rect; float gx = rc.x + s.pivot.x, gy = rc.y + s.pivot.y, L = gx + (rc.width - s.pivot.x) * 0.78f, k = rc.height / 88f;
            void Dot(float x, float y, float r, Color32 c)
            {
                for (int yy = Mathf.FloorToInt(y - r); yy <= Mathf.CeilToInt(y + r); yy++)
                    for (int xx = Mathf.FloorToInt(x - r); xx <= Mathf.CeilToInt(x + r); xx++)
                        if (xx >= 0 && yy >= 0 && xx < tw && yy < th && (xx - x) * (xx - x) + (yy - y) * (yy - y) <= r * r) px[xx + yy * tw] = c;
            }
            void Line(Vector2 a, Vector2 e, float r, Color32 c) { int n = Mathf.CeilToInt(Vector2.Distance(a, e)) + 1; for (int i = 0; i <= n; i++) { var p = Vector2.Lerp(a, e, i / (float)n); Dot(p.x, p.y, r, c); } }
            var path = new[] { new Vector2(gx - 34f * k, gy - 3f * k), new Vector2(gx - 24f * k, gy), new Vector2(L, gy) };
            var claw = new[] { new Vector2(L, gy), new Vector2(L + 8f * k, gy + 5f * k), new Vector2(L + 13f * k, gy + 14f * k), new Vector2(L + 11f * k, gy + 23f * k), new Vector2(L + 4f * k, gy + 27f * k) };
            Color32 ink = new Color32(18, 14, 14, 255), red = new Color32(168, 30, 26, 255), hi = new Color32(222, 78, 60, 255), steel = new Color32(132, 136, 142, 255), shine = new Color32(206, 210, 216, 255);
            for (int i = 1; i < path.Length; i++) Line(path[i - 1], path[i], 5.2f * k, ink);
            for (int i = 1; i < claw.Length; i++) Line(claw[i - 1], claw[i], 5.2f * k, ink);
            Line(path[0], path[1], 3f * k, steel); Line(path[1], path[2], 3.4f * k, red); Line(path[1] + new Vector2(0, 1.6f * k), path[2] + new Vector2(0, 1.6f * k), 1.1f * k, hi);
            for (int i = 1; i < claw.Length; i++) { Line(claw[i - 1], claw[i], 3.2f * k - i * 0.35f * k, steel); Line(claw[i - 1] + new Vector2(-1f, 1f) * k, claw[i] + new Vector2(-1f, 1f) * k, 0.9f * k, shine); }
            Line(path[0], path[1], 1f * k, shine);
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false) { filterMode = s.texture.filterMode, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(false);
            bar = Sprite.Create(tex, rc, new Vector2(s.pivot.x / rc.width, s.pivot.y / rc.height), s.pixelsPerUnit, 0, SpriteMeshType.FullRect); bar.name = "linggis";
            return bar;
        }

        // ---------------------------------------------------------------- model set
        // kabin: lantai pelat bordes, dinding baja bersambungan, kusen & rel pintu, pegangan, panel tombol, interkom, papan kapasitas,
        // rumah lampu, kardus & troli linen yang ikut terangkut; dinding depan & plafon dipotong supaya isi kabin terlihat
        static void Cabin(MB b)
        {
            Color steel = G(150, 154, 160, 0.25f), steelD = G(104, 108, 114, 0.35f), cap = G(38, 38, 41), trim = G(190, 194, 198, 0.15f), chrome = G(200, 204, 208, 0.15f);
            CarModel.Box(b, P(0f, 0f, -0.03f), new Vector3(2f * HW + 0.1f, 2f * D + 0.1f, 0.06f), G(46, 48, 50, 0.6f));
            for (int i = -5; i <= 5; i++) CarModel.Box(b, P(i * 0.24f, 0f, 0.003f), new Vector3(0.012f, 2f * D, 0.006f), G(66, 68, 70, 0.5f));
            for (int i = -3; i <= 3; i++) CarModel.Box(b, P(0f, i * 0.28f, 0.004f), new Vector3(2f * HW, 0.012f, 0.006f), G(62, 64, 66, 0.5f));
            float sw = HW - DW;
            foreach (int s in new[] { -1, 1 })
            {
                CarModel.Box(b, P(s * (DW + sw * 0.5f), D + 0.03f, H * 0.5f), new Vector3(sw, 0.06f, H), steel);
                for (int k = 1; k < 3; k++) CarModel.Box(b, P(s * (DW + sw * k / 3f), D - 0.002f, H * 0.5f), new Vector3(0.01f, 0.006f, H), steelD);
                CarModel.Box(b, P(s * (HW + 0.03f), 0f, H * 0.5f), new Vector3(0.06f, 2f * D + 0.06f, H), steelD);
                CarModel.Box(b, P(s * (HW + 0.03f), 0f, H + 0.005f), new Vector3(0.07f, 2f * D + 0.07f, 0.01f), cap);
                CarModel.Cyl(b, P(s * (HW - 0.06f), -D + 0.2f, 0.95f), P(s * (HW - 0.06f), D - 0.2f, 0.95f), 0.02f, 0.02f, chrome, 6);
                CarModel.Box(b, P(s * (HW - 0.01f), 0f, 0.15f), new Vector3(0.02f, 2f * D, 0.3f), G(120, 124, 128, 0.2f)); // pelat tendang samping
                CarModel.Box(b, P(s * (DW + 0.03f), D - 0.01f, DH * 0.5f), new Vector3(0.06f, 0.06f, DH), trim);
            }
            CarModel.Box(b, P(0f, D + 0.03f, (DH + H) * 0.5f), new Vector3(2f * DW, 0.06f, H - DH), steel);
            CarModel.Box(b, P(0f, D + 0.03f, H + 0.005f), new Vector3(2f * HW + 0.12f, 0.07f, 0.01f), cap);
            CarModel.Box(b, P(0f, D - 0.01f, DH + 0.03f), new Vector3(2f * DW + 0.12f, 0.06f, 0.06f), trim);
            CarModel.Box(b, P(0f, D - 0.06f, 0.006f), new Vector3(2f * DW, 0.12f, 0.012f), trim);
            CarModel.Box(b, P(0f, -D - 0.03f, 0.07f), new Vector3(2f * HW + 0.12f, 0.06f, 0.14f), steelD);                         // bibir depan (dinding depan dipotong)
            // panel tombol, bel alarm kuning, interkom darurat, papan kapasitas, rumah lampu
            float px = DW + 0.36f;
            CarModel.Box(b, P(px, D - 0.012f, 1.22f), new Vector3(0.22f, 0.02f, 0.54f), G(60, 62, 66, 0.3f));
            for (int i = 0; i < 6; i++) CarModel.Cyl(b, P(px - 0.05f + (i % 2) * 0.1f, D - 0.022f, 1.02f + (i / 2) * 0.12f), P(px - 0.05f + (i % 2) * 0.1f, D - 0.034f, 1.02f + (i / 2) * 0.12f), 0.026f, 0.026f, G(214, 214, 204), 8);
            CarModel.Box(b, P(px, D - 0.03f, 1.42f), new Vector3(0.07f, 0.012f, 0.07f), G(226, 184, 36));
            CarModel.Box(b, P(px, D - 0.012f, 1.66f), new Vector3(0.16f, 0.02f, 0.13f), G(40, 40, 42)); for (int i = 0; i < 4; i++) CarModel.Box(b, P(px, D - 0.024f, 1.62f + i * 0.025f), new Vector3(0.11f, 0.004f, 0.008f), G(90, 90, 92));
            CarModel.Box(b, P(px, D - 0.006f, 1.86f), new Vector3(0.24f, 0.006f, 0.16f), G(232, 230, 218)); CarModel.Text(b, "2000KG", P(px, D - 0.012f, 1.86f), Vector3.right, Vector3.back, 0.006f, G(30, 30, 30));
            CarModel.Box(b, P(0f, D - 0.012f, 2.42f), new Vector3(0.9f, 0.016f, 0.1f), G(226, 184, 36)); CarModel.Text(b, "LIFT BARANG", P(0f, D - 0.022f, 2.42f), Vector3.right, Vector3.back, 0.01f, G(24, 24, 24));
            CarModel.Box(b, P(0f, D - 0.12f, H - 0.05f), new Vector3(1.5f, 0.22f, 0.08f), G(226, 224, 216)); CarModel.Box(b, P(0f, D - 0.12f, H - 0.095f), new Vector3(1.4f, 0.18f, 0.01f), G(255, 246, 220, 1f), 3f);
            // muatan: kardus bertumpuk & troli linen
            CarModel.Box(b, P(HW - 0.34f, -D + 0.34f, 0.22f), new Vector3(0.5f, 0.46f, 0.44f), G(176, 140, 96)); CarModel.Box(b, P(HW - 0.36f, -D + 0.36f, 0.58f), new Vector3(0.42f, 0.38f, 0.28f), G(164, 128, 86));
            CarModel.Box(b, P(HW - 0.34f, -D + 0.34f, 0.441f), new Vector3(0.08f, 0.46f, 0.004f), G(200, 190, 150));
            CarModel.Box(b, P(-HW + 0.42f, -D + 0.5f, 0.45f), new Vector3(0.62f, 0.86f, 0.7f), G(70, 112, 150, 0.6f)); CarModel.Box(b, P(-HW + 0.42f, -D + 0.5f, 0.82f), new Vector3(0.58f, 0.8f, 0.12f), G(226, 228, 222));
            foreach (int sy in new[] { -1, 1 }) foreach (int sx in new[] { -1, 1 }) CarModel.Cyl(b, P(-HW + 0.42f + sx * 0.25f, -D + 0.5f + sy * 0.36f, 0.05f), P(-HW + 0.42f + sx * 0.25f + 0.02f, -D + 0.5f + sy * 0.36f, 0.05f), 0.045f, 0.045f, G(34, 34, 36), 8);
            // kertas berserakan (miring acak), bekas sepatu kotor
            var m = b.m; var rr = new System.Random(5);
            for (int i = 0; i < 4; i++)
            {
                b.m = m * Matrix4x4.TRS(P(-0.55f + i * 0.33f + (float)rr.NextDouble() * 0.1f, -0.55f + (float)rr.NextDouble() * 0.4f, 0.004f + i * 0.001f), Quaternion.Euler(0f, 0f, (float)rr.NextDouble() * 360f), Vector3.one);
                CarModel.Box(b, P(0f, 0f, 0f), new Vector3(0.13f, 0.18f, 0.003f), i == 2 ? G(214, 226, 236) : G(226, 224, 214));
            }
            b.m = m;
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(-0.2f + i * 0.09f, 0.15f + (i % 2) * 0.12f, 0.003f), new Vector3(0.07f, 0.12f, 0.002f), G(34, 32, 30, 0.8f));
        }
        // daun pintu baja kabin (di balik dinding: terlihat lewat bukaan, bergeser masuk ke balik panel samping)
        static void Door(MB b, int s)
        {
            CarModel.Box(b, P(0f, 0f, DH * 0.5f), new Vector3(DW - 0.01f, 0.04f, DH - 0.01f), G(170, 174, 180, 0.2f));
            CarModel.Box(b, P(s * -0.3f, -0.022f, DH * 0.5f), new Vector3(0.02f, 0.006f, DH - 0.04f), G(40, 40, 44));             // karet di sisi temu
            CarModel.Box(b, P(0f, -0.022f, 0.2f), new Vector3(DW - 0.04f, 0.004f, 0.3f), G(120, 124, 128, 0.2f));
            for (int i = 0; i < 3; i++) CarModel.Box(b, P(0f, -0.022f, 0.7f + i * 0.5f), new Vector3(DW - 0.06f, 0.003f, 0.01f), G(140, 144, 150, 0.2f));
            CampModel.Worn(b, 201 + s, G(170, 174, 180, 0.2f));
        }
        // di balik pintu: kabin tersangkut di antara lantai -> bagian atas bukaan dinding beton sumur, bagian bawah koridor lantai 4 yang gelap
        static void Beyond(MB b)
        {
            Color con = G(84, 82, 78, 0.8f), dark = G(4, 4, 5);
            CarModel.Box(b, P(0f, D + 0.75f, DH * 0.5f), new Vector3(2f * DW + 0.5f, 0.04f, DH + 0.3f), dark);
            CarModel.Box(b, P(0f, D + 0.32f, 1.65f), new Vector3(2f * DW + 0.5f, 0.05f, 1.1f), con);
            for (int i = 0; i < 9; i++) CarModel.Box(b, P(-DW + i * (2f * DW / 8f), D + 0.29f, 1.12f), new Vector3(2f * DW / 9f, 0.01f, 0.08f), i % 2 == 0 ? G(226, 184, 36) : G(24, 24, 24));
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * (DW + 0.22f), D + 0.4f, DH * 0.5f), new Vector3(0.04f, 0.7f, DH), dark);
            CarModel.Box(b, P(0f, D + 0.45f, -0.02f), new Vector3(2f * DW + 0.5f, 0.6f, 0.02f), dark);
        }
        // kotak ALAT DARURAT merah di dinding belakang (kaca terpisah, bisa dipecahkan)
        static void Cabinet(MB b)
        {
            CarModel.Box(b, P(0f, -0.07f, 1.25f), new Vector3(0.36f, 0.12f, 0.64f), G(176, 30, 28));
            CarModel.Box(b, P(0f, -0.125f, 1.25f), new Vector3(0.28f, 0.006f, 0.52f), G(30, 12, 12));
            CarModel.Box(b, P(0f, -0.07f, 1.64f), new Vector3(0.4f, 0.1f, 0.12f), G(236, 232, 224)); CarModel.Text(b, "ALAT DARURAT", P(0f, -0.122f, 1.64f), Vector3.right, Vector3.back, 0.0058f, G(176, 30, 28));
            CarModel.Box(b, P(0.15f, -0.14f, 1.25f), new Vector3(0.03f, 0.02f, 0.1f), G(200, 204, 208, 0.15f));
        }
        // linggis tegak di dalam kotak
        static void BarV(MB b)
        {
            Color red = G(170, 30, 26, 0.4f), tip = G(120, 124, 128, 0.2f);
            CarModel.Cyl(b, P(0f, -0.09f, 1.0f), P(0f, -0.09f, 1.46f), 0.016f, 0.016f, red, 6);
            CarModel.Cyl(b, P(0f, -0.09f, 1.46f), P(0.04f, -0.09f, 1.52f), 0.016f, 0.014f, tip, 6); CarModel.Cyl(b, P(0.04f, -0.09f, 1.52f), P(0.08f, -0.09f, 1.5f), 0.014f, 0.01f, tip, 6);
            CarModel.Box(b, P(-0.01f, -0.09f, 0.97f), new Vector3(0.04f, 0.012f, 0.06f), tip);
        }
        // linggis di tangan (ruang senjata 3D: titik 0 = genggaman kanan, +z ke depan, +y ke atas): batang merah, cakar melengkung, ujung pipih
        static void BarHand(MB b)
        {
            Color red = G(170, 30, 26, 0.4f), tip = G(120, 124, 128, 0.2f);
            CarModel.Cyl(b, new Vector3(0f, 0f, -0.2f), new Vector3(0f, 0f, 0.6f), 0.017f, 0.017f, red, 6);
            CarModel.Cyl(b, new Vector3(0f, 0f, 0.6f), new Vector3(0f, 0.05f, 0.69f), 0.017f, 0.016f, tip, 6);
            CarModel.Cyl(b, new Vector3(0f, 0.05f, 0.69f), new Vector3(0f, 0.12f, 0.71f), 0.016f, 0.014f, tip, 6);
            CarModel.Cyl(b, new Vector3(0f, 0.12f, 0.71f), new Vector3(0f, 0.15f, 0.67f), 0.014f, 0.008f, tip, 6);
            CarModel.Box(b, new Vector3(0f, -0.012f, -0.23f), new Vector3(0.036f, 0.012f, 0.07f), tip);
        }
    }
}
