using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using K = DeadZone.CutsceneKit;

namespace DeadZone
{
    // Adegan pembuka Chapter 2 (langsung sesudah chapter 1 tamat), dimainkan di peta rumah sakit yang sudah dibangun:
    // atap penuh gerombolan zombie -> helikopter datang menyisir dengan minigun & rudal membersihkan helipad -> mendarat ->
    // pemain turun sendirian -> helikopter terbang pergi -> judul "CHAPTER II". Tahan spasi untuk melewati.
    public class Chapter2Intro : MonoBehaviour
    {
        public static bool Active { get; private set; }
        internal static void ResetStatics() { Active = false; }

        const float Land = 15.5f, Out = 16.4f, Lift = 19.2f, TitleIn = 24.2f, End = 30f;
        float T; int cue; bool done, shown;
        RescueHeli heli; FlightPath path, away; Vector2 pad, leaveDir;
        Image fade, title, skipBar, skipBack; Text caption, hint; float skipK, hintT;
        readonly List<Enemy> horde = new List<Enemy>();

        public static void Play()
        {
            var go = new GameObject("Chapter2Intro");
            go.AddComponent<Chapter2Intro>().Begin();
        }

        void Begin()
        {
            Active = true;
            pad = HospitalWorld.Pad;
            RoofScars.Wipe(); // bekas rudal dibuat ulang dari hantaman cutscene ini
            UIRoot.I.Blank();
            AudioManager.I?.StopMusic();
            BuildUi();
            Player.Cine = true; Player.CineTo = null;
            var p = Player.I; if (p) { p.Teleport(pad); p.CineHide(true); }
            CameraRig.I.bounds = HospitalWorld.RoofRect;
            Horde(84, true);
            heli = RescueHeli.Create(Level.I.transform);
            heli.Zone = q => HospitalWorld.InRoof(q) && (q - pad).sqrMagnitude < 17f * 17f;
            var from = pad + new Vector2(-34f, -26f);
            path = new FlightPath { keepStart = true }
                .Add(0f, from, 10f)
                .Add(4.5f, pad + new Vector2(-10f, -8f), 6f)
                .Add(7f, pad + new Vector2(-3f, -9.5f), 5f)
                .Add(9.5f, pad + new Vector2(6f, -8f), 5f)
                .Add(12f, pad + new Vector2(4f, -3f), 3.5f)
                .Add(14f, pad + new Vector2(0f, -0.5f), 1.6f)
                .Add(Land, pad, 0f);
            leaveDir = new Vector2(0.55f, 0.83f).normalized;
            away = new FlightPath { keepEnd = true }.Add(Lift, pad, 0f).Add(Lift + 1f, pad, 0.9f).Add(Lift + 2.8f, pad + leaveDir * 2.2f, 4.6f)
                .Add(Lift + 5f, pad + leaveDir * 14f, 8f).Add(Lift + 7.5f, pad + leaveDir * 40f, 12f);
            heli.Fly(from, 10f, Mathf.Atan2(pad.y - from.y, pad.x - from.x) * Mathf.Rad2Deg, 0f, 0f);
        }

        // gerombolan di atap: makin rapat ke arah helipad, tidak di depan pintu lift
        void Horde(int n, bool cine = false)
        {
            var r = HospitalWorld.RoofRect; var lv = Level.I; int tries = 0;
            while (horde.Count < n && tries++ < n * 40)
            {
                var q = pad + HospitalWorld.Rot(Vector2.right, Random.value * 360f) * (2.6f + 13f * Mathf.Sqrt(Random.value));
                if (!r.Contains(q)) continue;
                var c = Level.Cell(q); if (lv.At(c.x, c.y) != '.' || (q - HospitalWorld.RoofLift).sqrMagnitude < 16f) continue;
                float k = Random.value;
                var def = k < 0.13f ? Balance.Runner : k < 0.2f ? Balance.Crawler : k < 0.22f ? Balance.Bloater : Balance.Walker;
                var e = Enemy.Spawn(def, q, false); if (e) { e.noLoot = cine; horde.Add(e); } // zombie cutscene tidak menjatuhkan barang
            }
        }

        // Mulai bermain chapter 2 (sesudah cutscene + armory, atau Retry): lanjut dari lantai 5 bila sudah pernah sampai,
        // kalau belum mulai di helipad dengan sisa gerombolan di atap
        public static void Stragglers()
        {
            if (HospitalLift.Stage > 0) { HospitalLift.Checkpoint(); return; }
            HUD.I?.Toast("CARI PINTU LIFT DI ATAP", UIKit.White);
            var go = new GameObject("Stragglers"); var c = go.AddComponent<Chapter2Intro>(); c.pad = HospitalWorld.Pad; c.Horde(22);
            foreach (var e in c.horde) if (e && ((Vector2)e.transform.position - c.pad).sqrMagnitude < 36f) e.Kill();
            c.done = true; Destroy(go);
        }

        // ------------------------------------------------------------ UI
        void BuildUi()
        {
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 480;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            foreach (var top in new[] { true, false })
            {
                var b = K.Img(top ? "BarTop" : "BarBot", transform, null, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(0.5f, top ? 1f : 0f));
                b.color = Color.black; b.rectTransform.sizeDelta = new Vector2(4000, 128);
            }
            var mid = new Vector2(0.5f, 0.5f);
            title = K.Img("Chapter2", transform, K.Spr("t_chapter2"), mid, new Vector2(0, 0), mid, 0.9f); title.color = new Color(1, 1, 1, 0);
            var cr = K.Node("Caption", transform, Vector2.zero, new Vector2(150, 150), new Vector2(1600, 50), Vector2.zero);
            caption = cr.gameObject.AddComponent<Text>(); caption.font = UIKit.SmoothFont; caption.fontSize = 32; caption.alignment = TextAnchor.LowerLeft; caption.raycastTarget = false;
            caption.color = new Color(0.9f, 0.9f, 0.86f, 0f); caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            var csh = cr.gameObject.AddComponent<Shadow>(); csh.effectColor = new Color(0, 0, 0, 0.9f); csh.effectDistance = new Vector2(2, -2);
            var rt = K.Node("Hint", transform, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(800, 40), new Vector2(1f, 0f));
            hint = rt.gameObject.AddComponent<Text>(); hint.font = UIKit.SmoothFont; hint.fontSize = 22; hint.alignment = TextAnchor.LowerRight; hint.raycastTarget = false;
            hint.text = "TAHAN SPASI UNTUK MELEWATI"; hint.color = new Color(1, 1, 1, 0); hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            var white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            skipBack = K.Node("SkipBack", transform, new Vector2(1f, 0f), new Vector2(-40, 22), new Vector2(300, 4), new Vector2(1f, 0f)).gameObject.AddComponent<Image>();
            skipBack.raycastTarget = false; skipBack.color = new Color(1, 1, 1, 0);
            skipBar = K.Node("SkipBar", transform, new Vector2(1f, 0f), new Vector2(-40, 22), new Vector2(300, 4), new Vector2(1f, 0f)).gameObject.AddComponent<Image>();
            skipBar.raycastTarget = false; skipBar.sprite = white; skipBar.type = Image.Type.Filled; skipBar.fillMethod = Image.FillMethod.Horizontal; skipBar.fillAmount = 0f; skipBar.color = new Color(1f, 0.82f, 0.4f, 0f);
            fade = K.Stretch("Fade", transform, Color.black);
        }

        static readonly (float a, float b, string s)[] Lines =
        {
            (0.8f, 4.6f, "ATAP RUMAH SAKIT BAKTI HUSADA  -  03:12 DINI HARI"),
            (5.2f, 9.4f, "PILOT:  Landasannya penuh zombie! Pegangan, aku bersihkan dulu!"),
            (9.8f, 13.2f, "PILOT:  Rudal meluncur! Kepala ke bawah!"),
            (16.8f, 20.2f, "PILOT:  Cuma sampai sini, bahan bakarku hampir habis."),
            (20.4f, 23.8f, "PILOT:  Cari jalan turun lewat lift. Semoga kau selamat!"),
        };

        // ------------------------------------------------------------ jalan cerita
        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            T += dt;
            // lewati: tahan spasi
            float ud = Time.unscaledDeltaTime; hintT -= ud;
            if (Controls.Pause || Controls.Confirm || Controls.FirePressed) hintT = 3f;
            bool hold = Controls.SpaceHeld; if (hold) hintT = Mathf.Max(hintT, 1f);
            skipK = Mathf.Clamp01(skipK + (hold ? ud / 1.2f : -ud * 2f));
            float ha = Mathf.Clamp01(hintT) * 0.75f;
            hint.color = new Color(1, 1, 1, ha); skipBack.color = new Color(1, 1, 1, ha * 0.25f);
            skipBar.color = new Color(1f, 0.82f, 0.4f, Mathf.Max(ha, skipK > 0f ? 0.9f : 0f)); skipBar.fillAmount = skipK;
            if (skipK >= 1f || T >= End) { Finish(skipK >= 1f); return; }

            fade.color = new Color(0, 0, 0, Mathf.Clamp01(1f - T / 1.4f));
            // teks
            string line = null; float la = 0f;
            foreach (var l in Lines) if (T >= l.a && T < l.b) { line = l.s; la = Mathf.Clamp01((T - l.a) / 0.4f) * Mathf.Clamp01((l.b - T) / 0.4f); }
            if (line != null) caption.text = line;
            caption.color = new Color(0.92f, 0.92f, 0.88f, la);
            title.color = new Color(1, 1, 1, Mathf.Clamp01((T - TitleIn) / 1.2f) * Mathf.Clamp01((End - 0.4f - T) / 1.2f));
            if (T >= TitleIn && cue < 9) { cue = 9; AudioManager.I?.Play("sfx_doom_warning", 0.5f, 0f); }

            if (heli)
            {
                if (T < Lift) Arrive(dt); else Leave(dt);
            }
            // kamera: gerombolan dulu, lalu condong ke helikopter
            Vector2 hg = heli ? heli.Ground : pad + leaveDir * 40f;
            float zoom = T < 4f ? Mathf.Lerp(1.75f, 1.6f, T / 4f) : T < Land ? 1.55f : T < Lift ? Mathf.Lerp(1.55f, 1.25f, (T - Land) / 3f) : 1.35f;
            View.WantZoom = zoom;
            var bias = Vector2.ClampMagnitude((hg - pad) * (T < 5f ? 0.3f : 0.45f), T < Lift ? 9f : 7f);
            if (T >= Lift && heli) bias = Vector2.up * Mathf.Min(heli.Alt * 0.75f, 6.5f);
            View.Bias = bias;
        }

        void Arrive(float dt)
        {
            var p = path.At(Mathf.Min(T, Land));
            Vector2 pos = p, v = (Vector2)path.At(Mathf.Min(T, Land) + 0.05f) - pos;
            float fly = v.sqrMagnitude > 1e-5f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg : 0f;
            Vector2 toPad = pad - pos;
            float yaw = Mathf.LerpAngle(fly, Mathf.Atan2(toPad.y, toPad.x) * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, (T - 5f) / 1.4f) * 0.8f);
            yaw = Mathf.LerpAngle(yaw, 0f, Mathf.SmoothStep(0f, 1f, (T - 12.5f) / 2f));
            heli.Fly(pos, p.z, yaw, dt, Mathf.Clamp01(T / 3f));
            heli.weapons = T > 3.6f && T < 13.4f;
            if (cue == 0 && T > 5.6f) { cue = 1; heli.Salvo(6); }
            if (cue == 1 && T > 7.6f) { cue = 2; heli.Salvo(6); }
            if (cue == 2 && T > 9.8f) { cue = 3; heli.Salvo(8); }
            if (cue == 3 && T > 11.6f) { cue = 4; heli.Salvo(6); }
            if (cue == 4 && T > 12.9f) { cue = 5; Clear(9.5f, true); }
            if (cue == 5 && T >= Land) { cue = 6; CameraRig.I.Shake(0.12f, 0.35f); AudioManager.I?.Play("sfx_door_open", 0.8f); }
            if (cue == 6 && T >= Out)
            {   // pemain melompat turun dari pintu kabin, sendirian
                cue = 7; var pl = Player.I;
                if (pl)
                {
                    var door = heli.Door(pad + Vector2.down * 3f);
                    pl.Teleport(door); pl.CineHide(false); pl.Face(Vector2.down);
                    Player.CineTo = door + Vector2.down * 2.6f + Vector2.left * 0.4f;
                    CameraRig.I.Snap(pad);
                }
                AudioManager.I?.Play("sfx_reload_pistol", 0.7f);
            }
        }

        void Leave(float dt)
        {
            if (cue < 8) { cue = 8; AudioManager.I?.Play("sfx_door_open", 0.6f); Player.CineTo = null; var pl = Player.I; if (pl) pl.Face(leaveDir); }
            var p = away.At(T);
            float yaw = Mathf.LerpAngle(0f, Mathf.Atan2(leaveDir.y, leaveDir.x) * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, (T - Lift - 1.1f) / 1.8f));
            heli.Fly(p, p.z, yaw, dt, 1f - Mathf.Clamp01((T - Lift - 4f) / 3f) * 0.95f);
            heli.weapons = false;
            if (T > away.End + 0.3f) { Destroy(heli.gameObject); heli = null; }
        }

        // ledakan rudal terakhir di sekeliling helipad, lalu sisa zombie dekat landasan tumbang
        void Clear(float radius, bool boom)
        {
            int n = 0;
            foreach (var e in Enemy.Alive.ToArray())
            {
                if (!e || !e.Active) continue;
                float d = ((Vector2)e.transform.position - pad).magnitude;
                if (d >= radius) continue;
                if (boom && heli && n < 6 && Random.value < 0.4f) { heli.RocketHit(e.transform.position); n++; }
            }
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - pad).sqrMagnitude < radius * radius) e.Kill();
        }

        // selesai (atau dilewati): ke ARMORY untuk upgrade dengan uang dari chapter 1, lalu MULAI CHAPTER II membangun atap lagi
        // (pemain di helipad, sisa gerombolan di sekeliling: Stragglers)
        void Finish(bool skipped)
        {
            done = true;
            if (heli) Destroy(heli.gameObject);
            Player.Cine = false; Player.CineTo = null; Active = false;
            ScreenFade.To(0f, 0f);
            Destroy(gameObject);
            Game.I.ShowArmory();
        }

        void OnDestroy() { if (!done) { Active = false; Player.Cine = false; Player.CineTo = null; } }
    }

    // Bekas hantaman rudal helikopter di lantai atap (Chapter 2): beton retak & cekung, puing, besi tulangan, debu, dan
    // cipratan darah zombie yang tewas di sekitarnya. Titik hantaman dicatat saat cutscene supaya bekasnya tetap ada di
    // tempat yang sama sesudah atap dibangun ulang (Armory, Retry). Tanpa catatan (mis. Continue) dipakai pola tetap.
    public static class RoofScars
    {
        static readonly List<Vector2> hits = new List<Vector2>();
        static readonly List<GameObject> made = new List<GameObject>();
        static Sprite crater;
        internal static void ResetStatics() { hits.Clear(); made.Clear(); crater = null; }

        // cutscene dimulai: atap masih mulus, catatan lama dibuang
        public static void Wipe() { hits.Clear(); foreach (var g in made) if (g) Object.Destroy(g); made.Clear(); }

        // rudal menghantam atap saat cutscene
        public static void Hit(Vector2 p)
        {
            if (!HospitalWorld.InRoof(p) || !Level.I) return;
            foreach (var h in hits) if ((h - p).sqrMagnitude < 2.6f) { Blood(Level.I.transform, p, 2, new System.Random()); return; } // berdekatan: cukup darah tambahan
            if (hits.Count >= 16) return;
            hits.Add(p);
            Scar(Level.I.transform, p, new System.Random(hits.Count * 977 + (int)(p.x * 31f)));
        }

        // atap dibangun (HospitalWorld.Build): pasang kembali semua bekas hantaman
        public static void Place(Transform root)
        {
            if (HospitalWorld.RoofRect.width <= 0f) return;
            made.Clear();
            var list = new List<Vector2>(hits);
            if (list.Count == 0)
            {   // pola tetap di sekitar helipad (bila belum pernah melihat cutscene di sesi ini)
                var rnd = new System.Random(41); var pad = HospitalWorld.Pad; var lv = Level.I;
                for (int i = 0; i < 160 && list.Count < 10; i++)
                {
                    float a = (float)rnd.NextDouble() * 360f, d = 3.2f + 9f * (float)rnd.NextDouble();
                    var q = pad + HospitalWorld.Rot(Vector2.right, a) * d;
                    if (!HospitalWorld.InRoof(q) || (q - HospitalWorld.RoofLift).sqrMagnitude < 20f) continue;
                    var c = Level.Cell(q); if (lv == null || lv.At(c.x, c.y) != '.') continue;
                    bool near = false; foreach (var o in list) if ((o - q).sqrMagnitude < 9f) near = true;
                    if (!near) list.Add(q);
                }
            }
            for (int i = 0; i < list.Count; i++) Scar(root, list[i], new System.Random(i * 977 + (int)(list[i].x * 31f)));
        }

        static void Scar(Transform parent, Vector2 p, System.Random rnd)
        {
            var sr = Art.MakeSprite("RoofCrater", parent, Crater(), Order.Scorch);
            sr.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 360f));
            sr.transform.localScale = Vector3.one * (0.85f + 0.4f * (float)rnd.NextDouble());
            made.Add(sr.gameObject);
            Blood(parent, p, 3 + rnd.Next(3), rnd);
        }

        // cipratan & genangan darah merah dari zombie yang tercabik ledakan
        static void Blood(Transform parent, Vector2 p, int n, System.Random rnd)
        {
            for (int i = 0; i < n; i++)
            {
                bool big = i == 0 || rnd.NextDouble() < 0.35;
                var s = big ? Art.Frame("blood_big", rnd.Next(3)) : Art.Frame("blood_small", rnd.Next(6)); if (!s) continue;
                float a = (float)rnd.NextDouble() * 6.283f, d = 0.5f + 1.3f * (float)rnd.NextDouble();
                var b = Art.MakeSprite("RoofBlood", parent, s, Order.Blood);
                b.transform.SetPositionAndRotation(p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d, Quaternion.Euler(0f, 0f, (float)rnd.NextDouble() * 360f));
                b.transform.localScale = Vector3.one * (big ? 0.9f + 0.4f * (float)rnd.NextDouble() : 0.8f + 0.5f * (float)rnd.NextDouble());
                made.Add(b.gameObject);
            }
        }

        // gambar kawah 512 px (~2,6 unit), dibuat sekali: cekungan beton pecah bersisi tajam, bibir terangkat, retakan
        // memancar, besi tulangan berkarat, puing berserakan, dan debu kecokelatan (bukan hangus hitam)
        static Sprite Crater()
        {
            if (crater) return crater;
            const int N = 512; var px = new Color[N * N]; var rnd = new System.Random(7);
            Vector2 L = new Vector2(-0.45f, 0.89f); // arah datang cahaya (dari atas-kiri layar)
            // bongkahan beton pecah di dasar cekungan (sel Voronoi)
            int ns = 46; var sx = new float[ns]; var sy = new float[ns]; var sg = new float[ns];
            for (int i = 0; i < ns; i++) { float a = (float)rnd.NextDouble() * 6.283f, d = 0.5f * Mathf.Sqrt((float)rnd.NextDouble()); sx[i] = Mathf.Cos(a) * d; sy[i] = Mathf.Sin(a) * d; sg[i] = ((float)rnd.NextDouble() - 0.5f) * 0.12f; }
            // retakan patah-patah bercabang memancar dari bibir kawah
            var cracks = new List<Vector4>(); // x0,y0,x1,y1
            for (int k = 0; k < 9; k++)
            {
                float a = k * 6.283f / 9f + ((float)rnd.NextDouble() - 0.5f) * 0.45f, r0 = 0.40f, len = 0.25f + 0.35f * (float)rnd.NextDouble();
                Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r0; float h = a; int seg = 4 + rnd.Next(3);
                for (int s = 0; s < seg; s++)
                {
                    h += ((float)rnd.NextDouble() - 0.5f) * 0.9f; var q = p + new Vector2(Mathf.Cos(h), Mathf.Sin(h)) * (len / seg);
                    cracks.Add(new Vector4(p.x, p.y, q.x, q.y));
                    if (rnd.NextDouble() < 0.15) { float hb = h + (rnd.NextDouble() < 0.5 ? 0.8f : -0.8f); var b = q + new Vector2(Mathf.Cos(hb), Mathf.Sin(hb)) * len * 0.22f; cracks.Add(new Vector4(q.x, q.y, b.x, b.y)); }
                    p = q;
                }
            }
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N * 2f - 1f, v = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u);
                    Vector2 dir = new Vector2(u, v) / Mathf.Max(r, 0.0001f);
                    float R = 0.37f + 0.06f * Mathf.PerlinNoise(Mathf.Cos(a) * 1.7f + 3f, Mathf.Sin(a) * 1.7f + 3f) + 0.05f * Mathf.Abs(Mathf.PerlinNoise(a * 5f + 11f, 2f) - 0.5f);
                    float n2 = Mathf.PerlinNoise(u * 34f + 5f, v * 34f + 5f);
                    Color c = new Color(0, 0, 0, 0);
                    // debu & serpihan ledakan: cokelat keabuan, bergaris memancar, lebih pekat dekat bibir
                    if (r < 1f && r > R * 0.9f)
                    {
                        float streak = Mathf.PerlinNoise(a * 9f + 1f, 0.5f) * 0.7f + Mathf.PerlinNoise(a * 23f + 7f, r * 2f) * 0.5f;
                        float k = Mathf.Pow(Mathf.Clamp01(1f - (r - R) / (0.97f - R)), 1.3f) * Mathf.Clamp01(streak * 1.1f - 0.1f);
                        float near = Mathf.Clamp01(1f - (r - R) / 0.16f);
                        c = new Color(Mathf.Lerp(0.47f, 0.33f, near), Mathf.Lerp(0.42f, 0.29f, near), Mathf.Lerp(0.36f, 0.25f, near), Mathf.Clamp01(0.55f * k + 0.35f * near * near));
                    }
                    // bibir beton pecah yang terangkat: terang menghadap cahaya, berbayang di sisi lain
                    if (r >= R && r < R + 0.06f)
                    {
                        float k = 1f - (r - R) / 0.06f, lit = Vector2.Dot(dir, L);
                        float g = 0.50f + 0.09f * lit + 0.08f * (n2 - 0.5f);
                        float broken = Mathf.PerlinNoise(a * 14f + 3f, 9f) > 0.35f ? 1f : 0.35f;
                        c = Over(c, new Color(g, g * 0.985f, g * 0.96f, Mathf.Clamp01(k * 2f) * broken));
                    }
                    // cekungan: dasar gelap, dinding yang membelakangi cahaya berbayang, bongkahan bersegi dengan celah
                    if (r < R)
                    {
                        float t = r / R; int best = 0, second = 0; float d1 = 9f, d2 = 9f;
                        for (int i = 0; i < ns; i++) { float dx = u - sx[i], dy = v - sy[i], d = dx * dx + dy * dy; if (d < d1) { d2 = d1; second = best; d1 = d; best = i; } else if (d < d2) { d2 = d; second = i; } }
                        float edge = Mathf.Sqrt(d2) - Mathf.Sqrt(d1);
                        float g = Mathf.Lerp(0.24f, 0.40f, t * t) + sg[best] + 0.05f * (n2 - 0.5f);
                        float wall = Mathf.Clamp01((t - 0.45f) / 0.55f);
                        g += wall * 0.16f * Mathf.Clamp01(-Vector2.Dot(dir, L)); // dinding di seberang cahaya menghadap cahaya: terang
                        if (edge < 0.012f) g *= 0.62f + 0.38f * edge / 0.012f; // celah antar bongkahan
                        // bayangan jatuh dari bibir di sisi yang dekat cahaya
                        float shade = Mathf.Clamp01(Vector2.Dot(dir, L)) * Mathf.Clamp01((t - 0.35f) / 0.65f);
                        g *= 1f - 0.45f * shade;
                        c = new Color(g * 1.02f, g, g * 0.96f, 1f);
                    }
                    px[x + y * N] = c;
                }
            // retakan: garis patah meruncing, celah gelap dengan tepi terang tipis
            foreach (var s in cracks)
            {
                Vector2 p0 = new Vector2(s.x, s.y), p1 = new Vector2(s.z, s.w);
                float len = (p1 - p0).magnitude; int steps = (int)(len * N * 1.2f) + 1;
                for (int i = 0; i <= steps; i++)
                {
                    var q = p0 + (p1 - p0) * (i / (float)steps); float rr = q.magnitude, w = Mathf.Lerp(2.1f, 0.6f, Mathf.Clamp01((rr - 0.4f) / 0.6f));
                    int cx = (int)((q.x + 1f) * 0.5f * N), cy = (int)((q.y + 1f) * 0.5f * N), wi = Mathf.CeilToInt(w);
                    for (int yy = -wi; yy <= wi; yy++)
                        for (int xx = -wi; xx <= wi; xx++)
                        {
                            float dd = Mathf.Sqrt(xx * xx + yy * yy); if (dd > w) continue; int ix = cx + xx, iy = cy + yy;
                            if (ix < 0 || iy < 0 || ix >= N || iy >= N) continue;
                            px[ix + iy * N] = Over(px[ix + iy * N], new Color(0.26f, 0.25f, 0.24f, 0.72f * (1f - dd / (w + 0.5f)) * Mathf.Clamp01(1.25f - rr)));
                        }
                }
            }
            // potongan besi tulangan berkarat mencuat dari dinding cekungan
            for (int k = 0; k < 3; k++)
            {
                float a0 = k * 2.1f + (float)rnd.NextDouble() * 0.8f, len = 0.13f + 0.12f * (float)rnd.NextDouble(), bend = ((float)rnd.NextDouble() - 0.5f) * 1.2f;
                Vector2 p = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.36f; float h = a0 + 3.14f + ((float)rnd.NextDouble() - 0.5f) * 0.6f;
                for (float s = 0f; s < len; s += 0.0015f)
                {
                    h += bend * 0.0015f / len; p += new Vector2(Mathf.Cos(h), Mathf.Sin(h)) * 0.0015f; Vector2 nrm = new Vector2(-Mathf.Sin(h), Mathf.Cos(h));
                    for (int w = -2; w <= 2; w++)
                    {
                        int ix = (int)((p.x + nrm.x * w * 2f / N + 1f) * 0.5f * N), iy = (int)((p.y + nrm.y * w * 2f / N + 1f) * 0.5f * N);
                        if (ix < 0 || iy < 0 || ix >= N || iy >= N) continue;
                        float sh = w == 2 ? 0.55f : w == 1 ? 0.8f : w == -1 ? 1.2f : w == -2 ? 0.9f : 1f, rib = (int)(s * 260f) % 2 == 0 ? 1f : 0.9f;
                        px[ix + iy * N] = Over(px[ix + iy * N], new Color(0.44f * sh * rib, 0.25f * sh * rib, 0.14f * sh * rib, 1f));
                    }
                }
            }
            // puing beton tak beraturan, paling banyak di dekat bibir, dengan bayangan jatuh
            for (int i = 0; i < 120; i++)
            {
                float a0 = (float)rnd.NextDouble() * 6.283f, d0 = 0.34f + 0.62f * Mathf.Pow((float)rnd.NextDouble(), 1.8f);
                int cx = (int)((Mathf.Cos(a0) * d0 + 1f) * 0.5f * N), cy = (int)((Mathf.Sin(a0) * d0 + 1f) * 0.5f * N);
                int sz = (int)(2 + (d0 < 0.55f ? 13 : 7) * Mathf.Pow((float)rnd.NextDouble(), 1.5f));
                float g = 0.40f + 0.17f * (float)rnd.NextDouble(), seed = (float)rnd.NextDouble() * 100f, warm = 0.97f + 0.05f * (float)rnd.NextDouble();
                for (int pass = 0; pass < 2; pass++)
                    for (int yy = -sz - 1; yy <= sz + 1; yy++)
                        for (int xx = -sz - 1; xx <= sz + 1; xx++)
                        {
                            float ang = Mathf.Atan2(yy, xx), rad = sz * (0.5f + 0.7f * Mathf.PerlinNoise(Mathf.Floor((ang + 3.1416f) * 0.9f) * 1.7f + seed, seed)); // sisi patah lurus: bongkahan bersudut
                            if (Mathf.Sqrt(xx * xx + yy * yy) > rad) continue;
                            int ix = cx + xx + (pass == 0 ? 2 : 0), iy = cy + yy - (pass == 0 ? 2 : 0);
                            if (ix < 0 || iy < 0 || ix >= N || iy >= N) continue;
                            float facet = (xx * L.x + yy * L.y) / Mathf.Max(1f, rad) * 0.12f;
                            var col = pass == 0 ? new Color(0.2f, 0.19f, 0.18f, 0.45f) : new Color((g + facet) * warm, (g + facet), (g + facet) * 0.96f, 1f);
                            px[ix + iy * N] = Over(px[ix + iy * N], col);
                        }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = "RoofCrater", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.SetPixels(px); tex.Apply(true, true);
            return crater = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N / 2.6f, 0, SpriteMeshType.FullRect);
        }

        static Color Over(Color b, Color f)
        {
            float a = f.a + b.a * (1f - f.a); if (a <= 0f) return new Color(0, 0, 0, 0);
            return new Color((f.r * f.a + b.r * b.a * (1f - f.a)) / a, (f.g * f.a + b.g * b.a * (1f - f.a)) / a, (f.b * f.a + b.b * b.a * (1f - f.a)) / a, a);
        }
    }
}
