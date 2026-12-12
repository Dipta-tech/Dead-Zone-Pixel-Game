using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using K = DeadZone.CutsceneKit;

namespace DeadZone
{
    // Latar 3D lobby: peta Chapter 1 asli (gedung, mobil, api) dibangun di belakang menu utama.
    // Adegan "pos terakhir di jalan tol": tentara bersenter menahan gerombolan zombie dari kanan, mobil polisi dengan
    // sirene berkedip, bangkai mobil terbakar, helikopter berputar di atas dengan lampu sorot, zombie lain berkeliaran
    // di latar belakang. Kamera bergerak pelan seperti shot film.
    // Hidup selama layar menu (menu utama, pilih chapter, kredit, pengaturan); dibuang oleh Game.ClearWorld dan saat
    // cutscene NEW GAME dimulai. Menu memakai timeScale 0, jadi selama latar ini ada timeScale dibuat 1 supaya api,
    // darah & lampu ikut bergerak; pemain & musuh misi dimatikan jadi tidak ada logika game yang berjalan.
    [DefaultExecutionOrder(10000)]
    public class MenuWorld : MonoBehaviour
    {
        public static MenuWorld I;
        public static bool Live => I;

        // jalur tol di Mission01 (sama dengan cutscene)
        const float LaneY = 118f;
        static readonly Vector2 Anchor = new Vector2(70f, LaneY);           // titik tengah kamera
        static readonly Vector2 HeroAt = new Vector2(76.4f, LaneY - 1.3f);  // sepertiga kanan layar (kiri tertutup menu)

        class Walker { public CutZombie z; public int hp; public float wait; public bool bg; }

        Light2D global; Transform focus;
        CutHero hero; Light2D torch, muzzleL, sirenR, sirenB; SpriteRenderer sirenRG, sirenBG;
        RescueHeli heli;
        readonly List<Walker> zs = new List<Walker>();
        float savedTilt; bool savedTilted; float t, fireT = 1.2f, idleAim; int burst;
        Vector2 aim = new Vector2(1f, -0.1f);

        public static void Show()
        {
            if (I || !Game.I || !CameraRig.I) return;
            var root = new GameObject("MenuWorld");
            root.transform.SetParent(Game.I.WorldRoot, false);
            I = root.AddComponent<MenuWorld>();
            I.savedTilt = View.TiltDeg; I.savedTilted = View.Tilted;
            // peta butuh data run (nyawa/senjata pemain); saat game baru dibuka belum ada -> pinjam yang kosong
            var oldRun = Game.I.run; if (oldRun == null) Game.I.run = new RunState();
            try { I.Build(); }
            catch (System.Exception e) { Debug.LogException(e); I.Restore(); Destroy(root); I = null; }
            finally { Game.I.run = oldRun; }
        }

        public static void Hide()
        {
            if (!I) return;
            var go = I.gameObject; I.Restore(); I = null; Destroy(go);
        }

        void Build()
        {
            var level = Level.Build(1, transform);
            foreach (var m in level.GetComponentsInChildren<MonoBehaviour>(true))
                if (m is Enemy || m is Survivor || m is Boss || m is Player || m is Pickup) m.gameObject.SetActive(false); // senjata & barang pungutan juga disembunyikan (cuma latar)
            foreach (var tr in level.GetComponentsInChildren<Transform>(true)) if (tr.name == "GunCrate" || tr.name == "MilitarySign") tr.gameObject.SetActive(false); // peti bertulisan M60 & papan AREA MILITER (di jalur zombie lobby)
            // barang kecil di sekitar adegan disingkirkan supaya tidak menutupi
            var clear = new Rect(HeroAt.x - 3f, HeroAt.y - 2.5f, 20f, 5.5f);
            var wreckSpot = new Rect(HeroAt.x - 4.6f - 2.6f, HeroAt.y - 3.7f - 1.3f, 5.2f, 2.6f); // tempat bangkai mobil terbakar
            foreach (var col in level.GetComponentsInChildren<Collider2D>(true))
            {
                if (!col || col.isTrigger || col.gameObject == level.gameObject) continue;
                var b = col.bounds; if (b.size.x > 9f || b.size.y > 9f) continue;
                if (clear.Contains(new Vector2(b.center.x, b.center.y)) || wreckSpot.Contains(new Vector2(b.center.x, b.center.y))) col.gameObject.SetActive(false);
            }
            foreach (var l in level.GetComponentsInChildren<Light2D>(true)) if (l.lightType == Light2D.LightType.Global) { global = l; break; }
            if (global) { global.intensity *= 1.3f; global.color = Color.Lerp(global.color, new Color(0.7f, 0.78f, 1f), 0.35f); } // cahaya bulan kebiruan

            // bangkai mobil terbakar: kiri depan di jalan di bawah garis kuning, di ruang kosong antara peti senjata pos
            // dan sarang karung pasir (bukan lagi di belakang, yang kini penuh rak & peti senjata), jauh dari kepala tentara
            var wa = HeroAt + new Vector2(-4.6f, -3.7f);
            var wreck = CarModel.CreateWreck(transform, wa, 10f, 3); NoCollide(wreck);
            Fire.Create(transform, wa + new Vector2(-0.2f, 0.2f), 1.1f, false);
            Point("WreckLight", wa + new Vector2(0.2f, -0.7f), 7f, 1.0f, new Color(1f, 0.52f, 0.22f));
            // mobil polisi melintang di belakang tentara, sirene merah-biru
            var police = CarModel.Create(transform, "Police", 4, HeroAt + new Vector2(1.6f, 3.3f), -18f); NoCollide(police);
            var roof = HeroAt + new Vector2(1.5f, 3.35f);
            sirenR = Point("SirenRed", roof + new Vector2(-0.35f, 0f), 6.5f, 0f, new Color(1f, 0.12f, 0.1f));
            sirenB = Point("SirenBlue", roof + new Vector2(0.35f, 0f), 6.5f, 0f, new Color(0.15f, 0.35f, 1f));
            sirenRG = Glow(roof + new Vector2(-0.3f, 0f), new Color(1f, 0.15f, 0.1f));
            sirenBG = Glow(roof + new Vector2(0.3f, 0f), new Color(0.2f, 0.4f, 1f));
            // bangkai van di kanan jauh: dari baliknya zombie berdatangan
            var van = CarModel.Create(transform, "Van", 7, HeroAt + new Vector2(12.5f, 3.6f), 100f); NoCollide(van);
            Fire.Create(transform, HeroAt + new Vector2(13.2f, 4.4f), 0.7f, false);
            Point("VanFire", HeroAt + new Vector2(13f, 3.8f), 5f, 0.7f, new Color(1f, 0.5f, 0.2f));

            // tentara bersenter
            hero = CutHero.MakeSoldier(transform, HeroAt);
            torch = LightKit.Make("MenuTorch", transform, Light2D.LightType.Point);
            torch.pointLightOuterRadius = 12f; torch.pointLightInnerRadius = 2f; torch.pointLightOuterAngle = 70f; torch.pointLightInnerAngle = 28f;
            torch.color = new Color(1f, 0.965f, 0.88f); torch.falloffIntensity = 0.45f; torch.intensity = 2.6f;
            torch.volumetricEnabled = true; torch.volumeIntensity = 0.03f;
            muzzleL = Point("MuzzleLight", HeroAt, 5f, 0f, new Color(1f, 0.75f, 0.4f));
            Point("HeroFill", HeroAt + new Vector2(0f, -0.4f), 3.2f, 0.45f, new Color(0.8f, 0.86f, 1f));

            // gerombolan penyerang + zombie yang berkeliaran di latar belakang
            string[] kinds = { "walker", "walker", "runner", "walker", "tank", "walker", "walker" };
            for (int i = 0; i < kinds.Length; i++)
            {
                int skin = kinds[i] == "walker" ? (i * 5) % 12 : kinds[i] == "runner" ? 2 : 1;
                var w = new Walker { z = CutZombie.Make(transform, kinds[i], skin, Spawn()), hp = Hp(kinds[i]), wait = 0.6f + i * 1.6f };
                w.z.gameObject.SetActive(false); zs.Add(w);
            }
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector2(Anchor.x - 14f + i * 8f, LaneY + 5.2f + (i % 2) * 1.6f);
                var w = new Walker { z = CutZombie.Make(transform, "walker", (i * 7 + 2) % 12, p), bg = true };
                w.z.vel = new Vector2(i % 2 == 0 ? 0.32f : -0.28f, 0f); zs.Add(w);
            }

            // helikopter berputar di atas, lampu sorotnya menyapu jalan
            heli = RescueHeli.Create(transform); heli.SetVolume(0.35f);

            focus = new GameObject("MenuCamFocus").transform; focus.SetParent(transform, false);
            if (!savedTilted) View.Tilted = true;
            CameraRig.I.bounds = new Rect(0, 0, 0, 0); CameraRig.I.target = focus;
            Time.timeScale = 1f;
        }

        static void NoCollide(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider2D>()) c.enabled = false;
            foreach (var r in go.GetComponentsInChildren<Rigidbody2D>()) r.simulated = false;
        }

        Light2D Point(string n, Vector2 at, float radius, float intensity, Color c)
        {
            var l = LightKit.Make(n, transform, Light2D.LightType.Point);
            l.transform.position = at; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * 0.1f;
            l.falloffIntensity = 0.65f; l.intensity = intensity; l.color = c;
            return l;
        }

        SpriteRenderer Glow(Vector2 at, Color c)
        {
            var g = Art.MakeSprite("SirenGlow", transform, K.Soft, Order.Fx, Art.Additive);
            g.transform.position = new Vector3(at.x, at.y, -1.05f); g.transform.localScale = Vector3.one * 0.55f; c.a = 0f; g.color = c;
            return g;
        }

        static int Hp(string kind) => kind == "tank" ? 9 : kind == "runner" ? 2 : 3;
        static Vector2 Spawn() => new Vector2(HeroAt.x + Random.Range(10f, 12.5f), LaneY + Random.Range(-2.4f, 2.4f));

        void Update()
        {
            if (!hero) return;
            Time.timeScale = 1f; // tetap jalan meski layar menu lain sempat mengubahnya
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); t += dt;

            // zombie: penyerang berjalan ke tentara, yang tumbang menghilang lalu muncul lagi dari balik van
            CutZombie target = null;
            foreach (var w in zs)
            {
                var z = w.z; if (!z) continue;
                if (w.bg)
                {
                    float x = z.transform.position.x;
                    if (x > Anchor.x + 18f || x < Anchor.x - 18f) z.vel = -z.vel; // berbalik di tepi layar
                    z.Tick(dt); continue;
                }
                if (w.wait > 0f) { w.wait -= dt; if (w.wait <= 0f) z.gameObject.SetActive(true); continue; }
                if (z.Flying)
                {
                    z.Tick(dt);
                    if (z.FlyTime > 3.2f) { z.Revive(Spawn()); w.hp = Hp(z.name.Replace("CutZombie ", "")); w.wait = Random.Range(0.8f, 3f); z.gameObject.SetActive(false); }
                    continue;
                }
                Vector2 p = z.transform.position;
                float dx = p.x - HeroAt.x;
                bool tank = z.name.Contains("tank");
                float sp = z.runner ? 2.4f : tank ? 0.5f : 0.7f;
                z.vel = dx > 2.0f ? new Vector2(-sp, (HeroAt.y - p.y) * 0.1f) : Vector2.zero;
                if (dx <= 2.0f) z.Attack();
                z.Tick(dt);
                if (dx < 8.5f && (target == null || p.x < target.transform.position.x)) target = z;
            }

            // tentara: bidik zombie terdekat, tembak berondong pendek; tanpa sasaran, senter menyapu pelan
            Vector2 hp0 = hero.transform.position;
            idleAim += dt;
            Vector2 want = target ? ((Vector2)target.transform.position + new Vector2(0f, 0.1f) - hp0).normalized
                                  : new Vector2(1f, Mathf.Sin(idleAim * 0.45f) * 0.35f - 0.05f).normalized;
            aim = Vector2.Lerp(aim, want, 1f - Mathf.Exp(-(target ? 9f : 2.5f) * dt)).normalized;
            hero.left = false; hero.aim = true; hero.aimAt = hp0 + aim * 5f; hero.vel = Vector2.zero;
            hero.Tick(dt);
            fireT -= dt;
            if (target && fireT <= 0f && Vector2.Angle(aim, want) < 6f)
            {
                if (burst <= 0) burst = Random.Range(3, 5);
                burst--;
                fireT = burst > 0 ? 0.1f : Random.Range(0.6f, 1.3f);
                hero.rig.Shoot();
                Vector2 tp = target.transform.position;
                FX.I?.BloodHit(tp + new Vector2(0f, 0.05f), aim);
                foreach (var w in zs) if (w.z == target && --w.hp <= 0) { target.Kill(aim); FX.I?.BloodSplat(tp, false); }
            }

            // senter di laras + kilatan moncong
            var muzzle = hero.rig.Muzzle;
            float ang = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg - 90f;
            torch.transform.position = muzzle; torch.transform.rotation = Quaternion.Euler(0, 0, ang + Mathf.Sin(t * 0.9f) * 0.6f);
            torch.intensity = 2.6f * (0.98f + Mathf.PerlinNoise(t * 3f, 7f) * 0.04f);
            muzzleL.transform.position = muzzle; muzzleL.intensity = hero.rig.MuzzleOn ? 2.2f : 0f;

            // sirene: dua kedip merah, dua kedip biru
            float s = Mathf.Repeat(t * 1.6f, 1f);
            float r = (s < 0.1f || (s > 0.18f && s < 0.28f)) ? 1f : 0f, b = (s > 0.5f && s < 0.6f) || (s > 0.68f && s < 0.78f) ? 1f : 0f;
            sirenR.intensity = r * 2.2f; sirenB.intensity = b * 2.4f;
            sirenRG.color = new Color(1f, 0.15f, 0.1f, r * 0.9f); sirenBG.color = new Color(0.2f, 0.4f, 1f, b * 0.9f);

            // helikopter: orbit lebar di belakang adegan
            if (heli)
            {
                float a = t * 0.11f;
                var hp = Anchor + new Vector2(5f + Mathf.Cos(a) * 17f, 8.5f + Mathf.Sin(a) * 4.5f);
                var tan = new Vector2(-Mathf.Sin(a) * 17f, Mathf.Cos(a) * 4.5f);
                heli.Fly(hp, 7.5f, Mathf.Atan2(tan.y, tan.x) * Mathf.Rad2Deg, dt, 0.35f);
            }
        }

        void LateUpdate()
        {
            var rig = CameraRig.I; if (!rig || !focus) return;
            var cam = rig.cam;
            // kamera bergerak pelan seperti shot film: geser samping, maju-mundur halus
            var f = Anchor + new Vector2(Mathf.Sin(t * 0.08f) * 1.8f, -0.5f + Mathf.Sin(t * 0.06f + 1f) * 0.45f);
            float h = 12.8f + Mathf.Sin(t * 0.05f) * 0.8f, tilt = 31f;
            focus.position = f; rig.Snap(f);
            View.TiltDeg = tilt;
            const float fov = 32f;
            var rot = Quaternion.Euler(-tilt, 0f, 0f);
            float dist = h * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            cam.orthographic = false; cam.fieldOfView = fov;
            cam.transform.rotation = rot; cam.transform.position = new Vector3(f.x, f.y, 0f) - rot * Vector3.forward * dist;
        }

        void Restore()
        {
            View.TiltDeg = savedTilt > 0f ? savedTilt : 34f;
            if (!savedTilted && View.Tilted) View.Tilted = false;
            if (CameraRig.I && focus && CameraRig.I.target == focus) CameraRig.I.target = null;
            if (Game.I && Game.I.State != GameState.Playing) Time.timeScale = 0f;
        }

        void OnDestroy() { if (I == this) { Restore(); I = null; } }

        internal static void ResetStatics() { I = null; }
    }
}
