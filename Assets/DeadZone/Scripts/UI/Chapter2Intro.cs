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
            UIRoot.I.Blank();
            AudioManager.I?.StopMusic();
            BuildUi();
            Player.Cine = true; Player.CineTo = null;
            var p = Player.I; if (p) { p.Teleport(pad); p.CineHide(true); }
            CameraRig.I.bounds = HospitalWorld.RoofRect;
            Horde(84);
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
        void Horde(int n)
        {
            var r = HospitalWorld.RoofRect; var lv = Level.I; int tries = 0;
            while (horde.Count < n && tries++ < n * 40)
            {
                var q = pad + HospitalWorld.Rot(Vector2.right, Random.value * 360f) * (2.6f + 13f * Mathf.Sqrt(Random.value));
                if (!r.Contains(q)) continue;
                var c = Level.Cell(q); if (lv.At(c.x, c.y) != '.' || (q - HospitalWorld.RoofLift).sqrMagnitude < 16f) continue;
                float k = Random.value;
                var def = k < 0.13f ? Balance.Runner : k < 0.2f ? Balance.Crawler : k < 0.22f ? Balance.Bloater : Balance.Walker;
                var e = Enemy.Spawn(def, q, false); if (e) horde.Add(e);
            }
        }

        // Retry chapter 2: lanjut dari lantai 5 bila sudah pernah sampai, kalau belum atap berisi sisa gerombolan
        public static void Retry()
        {
            if (HospitalLift.ReachedFloor) { HospitalLift.Checkpoint(); return; }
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

        void Finish(bool skipped)
        {
            done = true;
            if (skipped)
            {
                Clear(10f, false);
                var left = new List<Enemy>(); foreach (var e in horde) if (e && e.Active) left.Add(e);
                left.Sort((a, b) => ((Vector2)b.transform.position - pad).sqrMagnitude.CompareTo(((Vector2)a.transform.position - pad).sqrMagnitude));
                for (int i = 22; i < left.Count; i++) left[i].Kill(); // sisa gerombolan sama seperti kalau adegan ditonton sampai habis
            }
            if (heli) Destroy(heli.gameObject);
            var pl = Player.I;
            if (pl)
            {
                if (cue < 7) pl.Teleport(pad + Vector2.down * 4f);
                pl.CineHide(false);
            }
            Player.Cine = false; Player.CineTo = null; Active = false;
            ScreenFade.To(0f, 0f);
            UIRoot.I.ShowHUD();
            AudioManager.I?.PlayMusic("mus_mission", true);
            AudioManager.I?.Ambience(true);
            HUD.I?.Banner("CHAPTER II  -  RUMAH SAKIT", UIKit.Amber);
            HUD.I?.Toast("SENJATA HANYA PISTOL  -  CARI PINTU LIFT DI ATAP", UIKit.White);
            Destroy(gameObject);
        }

        void OnDestroy() { if (!done) { Active = false; Player.Cine = false; Player.CineTo = null; } }
    }
}
