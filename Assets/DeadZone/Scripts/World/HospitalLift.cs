using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Lift rumah sakit (chapter 2). Pintu baja geser di dinding utara, kabin berlampu di baliknya, panel tombol & angka lantai.
    // Atap -> lantai 5: pemain mendekat, layar hitam, dengung mesin, "ting", muncul di depan lift lantai 5.
    // Lift barang lantai 5 -> lantai 4: lift turun, tersentak berhenti di antara lantai, listrik padam; lampu darurat merah,
    // pintu lift lantai 4 dibuka paksa sedikit demi sedikit (jeritan logam, percikan api), lalu pemain turun ke lantai 4 yang gelap gulita.
    // Semua suara dibuat dari kode (tanpa berkas audio).
    // Lift lantai 3 (Ground): mati sampai listrik dinyalakan (HospitalPower), lalu membawa pemain ke lantai dasar = chapter 2 selesai.
    // Lift lantai dasar (Lobby): tempat tiba di lobi utama; pintu utama gedung membawa pemain ke jalanan kota (StreetWorld).
    public enum LiftKind { Roof, Floor, Service, Broken, Ground, Lobby }
    public class HospitalLift : MonoBehaviour
    {
        public static bool Down;               // sudah turun ke lantai 5 (tujuan "lift" di Mission)
        public static bool Fell;               // lift barang macet & pemain keluar di lantai 4 (tujuan "svclift")
        public static HospitalLift Roof, Floor, Service, Broken, Ground, Lobby;
        public static int Stage;               // titik simpan untuk Retry: 0 atap, 1 lantai 5, 2 lantai 4, 3 lantai 3, 4 lobi, 5 jalanan kota
        internal static void ResetStatics() { Down = Fell = false; Roof = Floor = Service = Broken = Ground = Lobby = null; Stage = 0; clips = null; }

        public Vector2 Front => At(0f, 1.35f); // titik berdiri di depan pintu
        public Vector2 Out => outD;           // arah keluar dari pintu ke ruangan
        // lift menempel di dinding utara (pintu menghadap selatan) atau timur (menghadap barat): face = tengah pintu di muka dinding,
        // outD = arah keluar dari pintu ke ruangan, along = arah sumbu x lokal kusen
        Vector2 face, outD = Vector2.down, along = Vector2.right;
        Vector2 At(float a, float o) => face + along * a + outD * o;

        // dinding tempat lift menempel: yang terdekat dari penanda, utara atau timur
        public static bool EastWall(Level lv, Vector2 marker, out int wall)
        {
            var c = Level.Cell(marker);
            int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++;
            int wx = c.x; while (wx < lv.W - 1 && lv.At(wx, c.y) != '#') wx++;
            bool east = wx - c.x < wy - c.y; wall = east ? wx : wy; return east;
        }
        LiftKind kind; bool busy, emergency; float denyT;
        float open, openTo, doorSpeed = 1f / 0.75f;
        Transform left, right;
        Light2D glow;
        AudioSource src;
        const float Half = 0.7f, Opening = 1.42f; // daun pintu: lebar 1,42 (dua daun = celah 2,84)

        public static HospitalLift Create(Transform parent, Vector2 marker, LiftKind kind)
        {
            var lv = Level.I; var c = Level.Cell(marker);
            int wall = 0; bool east = !HospitalWorld.InRoof(marker) && EastWall(lv, marker, out wall);
            int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++;
            bool roof = kind == LiftKind.Roof;
            float h = HospitalWorld.InRoof(marker) ? HospitalWorld.HouseH : HospitalWorld.TallH, depth = roof ? 1.6f : 0.95f;
            var go = new GameObject("Lift" + kind); go.transform.SetParent(parent, false);
            var l = go.AddComponent<HospitalLift>(); l.kind = kind;
            if (east) { l.face = new Vector2(wall, c.y + 0.5f); l.outD = Vector2.left; l.along = Vector2.down; go.transform.rotation = Quaternion.Euler(0f, 0f, -90f); }
            else l.face = new Vector2(c.x + 0.5f, wy);
            go.transform.position = l.face;
            CarModel.Part(go.transform, "frame", HospitalWorld.Get("LiftFrame" + kind, b => Frame(b, h, depth, kind)), CarModel.Mat, Order.Wall + 1);
            var door = HospitalWorld.Get("LiftDoor", Door);
            l.left = new GameObject("doorL").transform; l.left.SetParent(go.transform, false); CarModel.Part(l.left, "m", door, CarModel.Mat, Order.Wall + 1);
            l.right = new GameObject("doorR").transform; l.right.SetParent(go.transform, false); CarModel.Part(l.right, "m", door, CarModel.Mat, Order.Wall + 1);
            l.glow = LightKit.Make("HospGlow", go.transform, Light2D.LightType.Point); l.glow.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            l.glow.pointLightOuterRadius = 3.6f; l.glow.pointLightInnerRadius = 0.4f; l.glow.color = new Color(1f, 0.93f, 0.8f); l.glow.intensity = 0f; l.glow.falloffIntensity = 0.6f;
            l.src = go.AddComponent<AudioSource>(); l.src.playOnAwake = false; l.src.spatialBlend = 0f;
            switch (kind)
            {
                case LiftKind.Roof: Roof = l; Down = false; break;
                case LiftKind.Floor: Floor = l; break;
                case LiftKind.Service: Service = l; Fell = false; break;
                case LiftKind.Ground: Ground = l; break;
                case LiftKind.Lobby: Lobby = l; break;
                default: Broken = l; if (Stage >= 2) { l.open = l.openTo = 1f; l.Emergency(); } break; // Retry di lantai 4: pintu sudah terbongkar
            }
            l.Place();
            return l;
        }

        void Place()
        {
            float k = Mathf.SmoothStep(0f, 1f, open);
            left.localPosition = new Vector3(-Half - k * Opening * 0.98f, 0f, 0f);
            right.localPosition = new Vector3(Half + k * Opening * 0.98f, 0f, 0f);
        }

        // lampu darurat merah di kabin (listrik padam)
        void Emergency() { emergency = true; glow.color = new Color(1f, 0.12f, 0.08f); glow.pointLightOuterRadius = 3.2f; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Mathf.Approximately(open, openTo)) { open = Mathf.MoveTowards(open, openTo, dt * doorSpeed); Place(); }
            if (glow) glow.intensity = emergency ? (0.25f + 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 1.7f)), 3f)) * (0.35f + 0.65f * open) : open * 0.85f;
            denyT -= dt;
            if (busy || (kind != LiftKind.Roof && kind != LiftKind.Service && kind != LiftKind.Ground)) return;
            if (kind == LiftKind.Roof ? Down : kind == LiftKind.Service ? (!Down || Fell) : Stage < 3) return;
            var p = Player.I;
            if (!p || p.Dead || Player.Cine || Game.I.State != GameState.Playing) return;
            Vector2 pp = p.transform.position;
            var dd = pp - face; float da = Vector2.Dot(dd, along), dout = Vector2.Dot(dd, outD);
            if (!(Mathf.Abs(da) < 1.8f && dout > 0f && dout < 2.3f)) return;
            if (kind == LiftKind.Ground && !HospitalPower.On)
            {   // lift lantai 3 tanpa listrik: tombol panggil tidak menyala
                if (denyT <= 0f) { denyT = 3f; AudioManager.I?.Play("sfx_ui_error", 0.6f); HUD.I?.Toast("LIFT MATI  -  NYALAKAN LISTRIK DULU", UIKit.Red); }
                return;
            }
            StartCoroutine(kind == LiftKind.Roof ? Ride(p) : kind == LiftKind.Service ? Fall(p) : Leave(p));
        }

        // ------------------------------------------------------------ naik lift
        IEnumerator Ride(Player p)
        {
            busy = true; Player.Cine = true; Player.CineTo = At(0f, 0.75f);
            Clips(); Play(clips[2], 0.55f); openTo = 1f;
            ScreenFade.To(1f, 0.35f);
            yield return Wait(0.4f);
            p.CineHide(true); openTo = 0f; open = 0f; Place();
            Play(clips[1], 0.8f);                            // dengung motor & kabel lift
            yield return Wait(2.3f);
            var fl = Floor; Vector2 at = fl ? fl.Front + Vector2.up * 0.55f : HospitalWorld.FloorLift;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - at).sqrMagnitude < 16f) e.Kill(); // jangan langsung dicakar saat pintu terbuka
            p.Teleport(at); p.Face(Vector2.down); CameraRig.I?.Snap(at);
            Play(clips[0], 0.9f);                            // "ting"
            yield return Wait(0.55f);
            p.CineHide(false);
            if (fl) { fl.Play(clips[2], 0.5f); fl.openTo = 1f; }
            ScreenFade.To(0f, 0.8f);
            Player.CineTo = at + Vector2.down * 1.9f;
            yield return Wait(1.1f);
            Player.Cine = false; Player.CineTo = null; Down = true; Stage = Mathf.Max(Stage, 1);
            HUD.I?.Banner("LANTAI 5", UIKit.Amber);
            HUD.I?.Toast("CARI LIFT BARANG", UIKit.White);
            AudioManager.I?.Play("sfx_walker_groan_2", 0.7f);
            yield return Wait(2.5f);
            if (fl) { fl.Play(clips[2], 0.4f); fl.openTo = 0f; }
            busy = false;
        }

        // ------------------------------------------------------------ lift barang: macet, listrik padam, buka paksa
        IEnumerator Fall(Player p)
        {
            busy = true; Player.Cine = true; Player.CineTo = At(0f, 0.75f);
            Clips(); Play(clips[2], 0.55f); openTo = 1f;
            var cine = LiftCine.Show();
            yield return Wait(0.75f);
            Player.CineTo = At(0f, 0.2f);                   // melangkah masuk kabin
            yield return Wait(0.4f);
            ScreenFade.To(1f, 0.4f);
            yield return Wait(0.45f);
            p.CineHide(true); openTo = 0f; open = 0f; Place();

            // ---- set kabin: kamera dikunci, pemain (tersembunyi) diparkir di tengah set
            var ls = LiftScene.Create(HospitalWorld.CineSpot);
            var f = ls.Focus; HospitalZone.CineRect = new Rect(f - new Vector2(0.05f, 0.05f), new Vector2(0.1f, 0.1f));
            p.Teleport(f); CameraRig.I?.Snap(f);
            Play(clips[1], 0.8f);                            // lift turun: dengung motor
            ScreenFade.To(0f, 0.9f);
            cine.Say("LIFT BARANG  -  TURUN KE LANTAI 4");
            ls.LookAt(0f, 1f);                               // menatap angka lantai di atas pintu
            yield return Wait(1.6f);
            ls.LookAt(-1f, -0.6f); yield return Wait(0.8f); ls.LookAt(0.6f, 1f); yield return Wait(0.5f);

            // ---- hentakan: rem darurat, kabel menjerit, percikan api dari atas, terhuyung
            src.Stop(); Play(clips[3], 1f);
            cine.Shake(1f); cine.Say(""); CameraRig.I?.Shake(0.22f, 0.7f);
            ls.Flicker(1.4f); ls.Hurt(); ls.Kneel = true; ls.Sparks(new Vector2(-0.9f, 0.9f), 2.5f, 10); ls.Sparks(new Vector2(0.8f, 0.95f), 2.5f, 8);
            AudioManager.I?.Play("sfx_lamp_spark", 0.8f);
            yield return Wait(0.5f); ls.Sparks(new Vector2(0.2f, 0.9f), 2.5f, 6);
            yield return Wait(0.8f);
            cine.Say("LIFT TERHENTI DI ANTARA LANTAI...");
            yield return Wait(1.0f); ls.Kneel = false; ls.LookAt(-1.2f, 0.3f); yield return Wait(0.7f); ls.LookAt(1.2f, 0.3f); yield return Wait(0.6f);

            // ---- listrik padam: lampu berkedip lalu mati, lampu darurat merah
            Play(clips[4], 0.9f); AudioManager.I?.Play("sfx_lamp_buzz", 0.6f);
            ls.Flicker(0.7f); yield return Wait(0.7f);
            ls.Lamp(false); ls.LedOff(); ls.Red(true); cine.Blink(); cine.Say("LISTRIK PADAM.");
            yield return Wait(1.2f);
            AudioManager.I?.Play("sfx_ui_click", 0.8f); ls.Torch(true);    // senter dinyalakan, menyapu kabin
            ls.LookAt(-1.2f, -0.5f); yield return Wait(0.7f); ls.LookAt(1.2f, -0.6f); yield return Wait(0.8f); ls.LookAt(0f, 1f); yield return Wait(0.5f);

            // ---- tombol & interkom: mati
            yield return ls.Walk(0.85f, 0.5f);
            ls.LookAt(1.0f, 1f);
            for (int i = 0; i < 3; i++) { ls.Wave(0.7f); AudioManager.I?.Play("sfx_ui_error", 0.5f); yield return Wait(0.32f); ls.Wave(0f); yield return Wait(0.22f); }
            cine.Say("TOMBOL TIDAK MERESPONS...");
            ls.Talk = true; AudioManager.I?.Play("sfx_radio_in", 0.5f);
            yield return Wait(0.5f); cine.Say("\"HALO?! ADA ORANG DI LUAR?!\"");
            yield return Wait(1.6f); ls.Talk = false; cine.Say("TIDAK ADA JAWABAN.");
            yield return Wait(1.2f);

            // ---- kotak ALAT DARURAT: pecahkan kaca, ambil linggis
            ls.LookAt(-1.0f, 1f); yield return Wait(0.5f);
            cine.Say("KOTAK ALAT DARURAT...");
            yield return ls.Walk(-0.95f, 0.5f);
            ls.LookAt(-1.0f, 1f); yield return Wait(0.35f);
            ls.Wave(1f); yield return Wait(0.18f); ls.Hurt(); ls.Wave(0f);
            ls.BreakGlass(); AudioManager.I?.Play("sfx_hit_wall", 0.9f); AudioManager.I?.Play("sfx_shell_drop", 0.8f); CameraRig.I?.Shake(0.06f, 0.2f);
            yield return Wait(0.6f);
            ls.TakeBar(); AudioManager.I?.Play("sfx_weapon_switch", 0.8f); cine.Say("LINGGIS!");
            yield return Wait(1.0f);

            // ---- congkel pintu: tiap tarikan pintu tersentak, logam menjerit, percikan api di celah
            yield return ls.Walk(0f, 0.55f, 1.4f);
            ls.LookAt(0f, 2f); ls.Raise = true; ls.Zoom = 0.3f;
            cine.Say("BUKA PAKSA PINTUNYA!");
            yield return Wait(0.8f);
            float[] steps = { 0.07f, 0.18f, 0.34f, 0.58f, 1f };
            for (int i = 0; i < steps.Length; i++)
            {
                ls.Yank(); ls.Talk = true; ls.Doors(steps[i]);
                Play(clips[5], 0.75f + 0.05f * i); CameraRig.I?.Shake(0.05f + 0.025f * i, 0.3f);
                ls.Sparks(new Vector2(-steps[i] * 0.6f, 1.02f), Random.Range(0.6f, 1.8f), 7); ls.Sparks(new Vector2(steps[i] * 0.6f, 1.02f), Random.Range(0.6f, 1.8f), 7);
                if (i == 2) { AudioManager.I?.Play("sfx_walker_groan_2", 0.6f); cine.Say("...ADA SESUATU DI LUAR SANA."); }
                yield return Wait(0.25f); ls.Talk = false;
                yield return Wait(i == steps.Length - 1 ? 0.6f : 0.75f + 0.12f * (i % 2));
            }
            ls.Raise = false; cine.Say("LANTAI 4");
            ls.LookAt(0f, 2f); yield return Wait(0.9f);

            // ---- melompat turun dari kabin yang tersangkut
            yield return ls.Walk(0f, 1.15f, 2.2f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime) { ls.Drop(t / 0.3f * 0.9f); yield return null; }
            Play(clips[6], 0.9f);
            ScreenFade.To(1f, 0.35f);
            yield return Wait(0.4f);

            // ---- pemain di depan lift lantai 4 (pintu sudah terbongkar, kabin tersangkut di atas ambang)
            var bl = Broken; Vector2 bo = bl ? bl.Out : Vector2.down, at = bl ? bl.Front - bo * 0.55f : HospitalWorld.F4Lift;
            Destroy(ls.gameObject); HospitalZone.CineRect = Rect.zero; View.WantZoom = 1f;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - at).sqrMagnitude < 25f) e.Kill();
            p.Teleport(at); p.Face(bo); CameraRig.I?.Snap(at + bo * 1.5f);
            Fell = true; Stage = 2;
            if (bl) { bl.Emergency(); bl.open = bl.openTo = 1f; bl.Place(); }
            cine.Say("");
            p.CineHide(false); FX.I?.Dust(at);
            ScreenFade.To(0f, 0.7f);
            Player.CineTo = at + bo * 1.6f;
            yield return Wait(1.2f);
            cine.Hide();
            Player.Cine = false; Player.CineTo = null;
            HUD.I?.Banner("LANTAI 4  -  LISTRIK PADAM", UIKit.Red);
            HUD.I?.Toast("GELAP TOTAL  -  [F] SENTER   [N] NIGHT VISION", UIKit.White);
            AudioManager.I?.Play("sfx_walker_groan_1", 0.8f);
            Mission.I?.Refresh();
            busy = false;
        }

        // lift lantai 3 setelah listrik menyala: "ting", pintu terbuka, masuk, layar hitam, lift meluncur turun (dengung, guncangan
        // halus), "ting" di lantai dasar, pintu lift lobi terbuka -> lobi utama
        IEnumerator Leave(Player p)
        {
            if (!Lobby) { yield return LeaveOld(p); yield break; }
            busy = true; Player.Cine = true; Player.CineTo = At(0f, 0.75f);
            Clips(); Play(clips[0], 0.9f);
            yield return Wait(0.4f);
            Play(clips[2], 0.55f); openTo = 1f;
            yield return Wait(0.8f);
            Player.CineTo = At(0f, 0.1f);
            yield return Wait(0.5f);
            ScreenFade.To(1f, 0.6f);
            yield return Wait(0.6f);
            p.CineHide(true); openTo = 0f;
            Play(clips[1], 0.8f);                            // dengung motor: meluncur dua lantai ke bawah
            yield return Wait(1.3f); CameraRig.I?.Shake(0.04f, 0.3f);
            yield return Wait(1.3f);
            var to = Lobby.Front + Vector2.up * 0.55f;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - to).sqrMagnitude < 49f) e.Kill();
            p.Teleport(to); p.Face(Vector2.down); CameraRig.I?.Snap(to);
            Stage = 4;
            Lobby.Play(clips[0], 0.9f); Lobby.openTo = 1f;
            yield return Wait(0.3f);
            p.CineHide(false);
            ScreenFade.To(0f, 0.8f);
            Player.CineTo = to + Vector2.down * 1.9f;
            yield return Wait(1.1f);
            Player.Cine = false; Player.CineTo = null;
            Lobby.StartCoroutine(Lobby.CloseLater(2.5f));
            busy = false;
            HUD.I?.Banner("LANTAI DASAR  -  LOBI UTAMA", UIKit.Amber);
            HUD.I?.Toast("KELUAR LEWAT PINTU UTAMA DI SELATAN", UIKit.White);
            AudioManager.I?.Play("sfx_walker_groan_2", 0.8f);
            Mission.I?.Refresh();
        }
        IEnumerator CloseLater(float s) { yield return Wait(s); openTo = 0f; }

        IEnumerator LeaveOld(Player p)
        {
            busy = true; Player.Cine = true; Player.CineTo = At(0f, 0.75f);
            Clips(); Play(clips[0], 0.9f);
            yield return Wait(0.4f);
            Play(clips[2], 0.55f); openTo = 1f;
            yield return Wait(0.8f);
            Player.CineTo = At(0f, 0.1f);
            ScreenFade.To(1f, 0.9f);
            yield return Wait(0.6f);
            p.CineHide(true); openTo = 0f;
            Play(clips[1], 0.8f);
            yield return Wait(1.6f);
            Player.Cine = false; Player.CineTo = null;
            Mission.I?.Extract();
            ScreenFade.To(0f, 0.6f);
        }

        void Sparks(float k)
        {
            var fx = FX.I; if (!fx) return;
            float gx = Mathf.SmoothStep(0f, 1f, k) * Opening * 0.98f; var r = new System.Random((int)(k * 1000f));
            fx.LightFlash(At(0f, 0.3f), new Color(1f, 0.75f, 0.4f), 2.4f, 1.1f, 0.18f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 7; i++)
                {
                    float h = 0.4f + (float)r.NextDouble() * 1.6f;
                    Vector3 a = At(s * gx, 0.02f); a.z = -h;
                    Vector3 d = along * (s * (0.15f + (float)r.NextDouble() * 0.5f)) + outD * (0.2f + (float)r.NextDouble() * 0.7f); d.z = 0.15f + (float)r.NextDouble() * 0.5f;
                    fx.Line3(a, a + d, new Color(1f, 0.8f + 0.2f * (float)r.NextDouble(), 0.35f), 0.03f, 0.12f + 0.12f * (float)r.NextDouble());
                }
        }

        // Retry: mulai di depan lift lantai 5 / lantai 4 sesuai titik simpan
        public static void Checkpoint()
        {
            var p = Player.I; if (!p) return;
            Vector2 at, look = Vector2.down;
            if (Stage >= 4 && Lobby) at = Lobby.Front + Vector2.down * 1.8f;
            else if (Stage >= 3 && HospitalWorld.F3Stairs != Vector2.zero) { at = StairExit.Arrival; look = StairExit.ArrivalOut; }
            else { var l = Stage >= 2 ? Broken : Floor; if (!l) return; look = l.Out; at = l.Front + look * 1.3f; }
            p.Teleport(at); p.Face(look); CameraRig.I?.Snap(at); Down = true; if (Stage >= 2) Fell = true;
            HUD.I?.Toast(Stage >= 4 ? "KELUAR LEWAT PINTU UTAMA DI SELATAN" : Stage >= 3 ? "MENUJU GENERATOR  -  [F] SENTER   [N] NIGHT VISION" : Stage >= 2 ? "CARI TANGGA DARURAT  -  [F] SENTER   [N] NIGHT VISION" : "CARI LIFT BARANG", UIKit.White);
        }

        static IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }
        void Play(AudioClip c, float v) { if (!src || !c) return; src.PlayOneShot(c, v * Settings.Master / 100f * Settings.Sfx / 100f); }

        // ------------------------------------------------------------ suara buatan: 0 ting, 1 dengung lift, 2 pintu geser
        static AudioClip[] clips;
        internal static AudioClip StepClip { get { Clips(); return clips[6]; } } // langkah berat (menuruni tangga)
        static void Clips()
        {
            if (clips != null && clips[0]) return;
            const int sr = 44100; var r = new System.Random(3);
            float[] Make(float len, System.Func<float, float> f) { var d = new float[(int)(len * sr)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)sr); return d; }
            AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, sr, false); c.SetData(d, 0); return c; }
            const float Tau = Mathf.PI * 2f;
            var ting = Make(2.2f, t =>
            {   // lonceng logam lift: nada dasar + harmonik tak bulat, serangan cepat, ekor panjang
                float a = Mathf.Clamp01(t / 0.004f);
                return a * (Mathf.Sin(Tau * 1318.5f * t) * 0.5f * Mathf.Exp(-t * 2.2f) + Mathf.Sin(Tau * 2637f * t) * 0.22f * Mathf.Exp(-t * 4.5f)
                    + Mathf.Sin(Tau * 3561f * t) * 0.12f * Mathf.Exp(-t * 7f) + Mathf.Sin(Tau * 5274f * t) * 0.05f * Mathf.Exp(-t * 11f)) * (1f + 0.04f * Mathf.Sin(Tau * 5f * t));
            });
            float lp = 0f, lp2 = 0f;
            var hum = Make(2.6f, t =>
            {   // motor (100 Hz + harmonik), gemuruh kabel, dentum rel; masuk & keluar pelan
                float env = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((2.6f - t) / 0.5f);
                float n = (float)r.NextDouble() * 2f - 1f; lp += (n - lp) * 0.02f; lp2 += (lp - lp2) * 0.05f;
                float clank = 0f; foreach (float k in new[] { 0.42f, 1.35f, 2.05f }) { float d = t - k; if (d > 0f && d < 0.25f) clank += Mathf.Sin(Tau * 180f * d) * Mathf.Exp(-d * 30f) * 0.35f; }
                return env * (Mathf.Sin(Tau * 100f * t) * 0.16f + Mathf.Sin(Tau * 200f * t) * 0.07f + Mathf.Sin(Tau * 50f * t) * 0.12f + lp2 * 3.2f + lp * 0.6f) + clank;
            });
            float bp = 0f, bp2 = 0f;
            var door = Make(0.9f, t =>
            {   // pintu geser: desis roda di rel + benturan kecil di akhir
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.75f) * Mathf.PI); float n = (float)r.NextDouble() * 2f - 1f; bp += (n - bp) * 0.25f; bp2 += (bp - bp2) * 0.3f;
                float thud = t > 0.74f ? Mathf.Sin(Tau * 90f * (t - 0.74f)) * Mathf.Exp(-(t - 0.74f) * 25f) * 0.5f : 0f;
                return env * (bp - bp2) * 0.5f + env * Mathf.Sin(Tau * 60f * t) * 0.05f + thud;
            });
            float jp = 0f, jp2 = 0f;
            var jolt = Make(2.4f, t =>
            {   // hentakan rem darurat: dentum berat, gemeretak rel, kabel baja menjerit (nada turun bergetar), denting logam
                float n = (float)r.NextDouble() * 2f - 1f; jp += (n - jp) * 0.08f; jp2 += (jp - jp2) * 0.1f;
                float boom = Mathf.Sin(Tau * (55f - 20f * t) * t) * Mathf.Exp(-t * 3.5f) * 0.9f + jp2 * 4f * Mathf.Exp(-t * 2.2f);
                float rattle = t < 0.9f ? (n * 0.35f) * Mathf.Exp(-t * 4f) * (Mathf.Sin(Tau * 23f * t) > 0f ? 1f : 0.3f) : 0f;
                float sq = Mathf.Clamp01((t - 0.05f) / 0.1f) * Mathf.Exp(-t * 1.2f);
                float scream = Mathf.Sin(Tau * (1900f - 500f * t + 40f * Mathf.Sin(Tau * 9f * t)) * t) * 0.16f * sq + Mathf.Sin(Tau * (2870f - 700f * t) * t) * 0.07f * sq;
                float ping = 0f; foreach (float k in new[] { 0.6f, 1.15f, 1.7f }) { float d = t - k; if (d > 0f) ping += Mathf.Sin(Tau * (900f + k * 300f) * d) * Mathf.Exp(-d * 9f) * 0.12f; }
                return Mathf.Clamp(boom + rattle + scream + ping, -1f, 1f);
            });
            float pp = 0f;
            var power = Make(2.8f, t =>
            {   // listrik padam: dengung 50 Hz turun ke nol, kipas berhenti, dua klak relai, lalu sunyi
                float f0 = 100f * Mathf.Max(0f, 1f - t / 1.4f); pp += f0 / sr;
                float hum2 = (Mathf.Sin(Tau * pp) * 0.22f + Mathf.Sin(Tau * pp * 2f) * 0.1f) * Mathf.Clamp01(1f - t / 1.5f);
                float n = (float)r.NextDouble() * 2f - 1f;
                float clack = 0f; foreach (float k in new[] { 0.05f, 1.55f }) { float d = t - k; if (d > 0f && d < 0.12f) clack += (n * 0.6f + Mathf.Sin(Tau * 300f * d) * 0.5f) * Mathf.Exp(-d * 60f); }
                float buzz = t < 0.6f ? Mathf.Sign(Mathf.Sin(Tau * 120f * t)) * 0.05f * (1f - t / 0.6f) * (Mathf.PerlinNoise(t * 40f, 0f) > 0.5f ? 1f : 0f) : 0f;
                return hum2 + clack + buzz;
            });
            float sp = 0f, sp2 = 0f;
            var pry = Make(0.9f, t =>
            {   // pintu dicongkel: gesekan logam berderit (nada tak stabil), sentakan, dentang di akhir
                float n = (float)r.NextDouble() * 2f - 1f; sp += (n - sp) * 0.3f; sp2 += (sp - sp2) * 0.35f;
                float env = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((0.75f - t) / 0.2f);
                float f0 = 700f + 260f * Mathf.Sin(Tau * 6f * t) + 120f * Mathf.PerlinNoise(t * 30f, 1f);
                float creak = (Mathf.Sin(Tau * f0 * t) * 0.18f + Mathf.Sin(Tau * f0 * 2.03f * t) * 0.07f) * env * (Mathf.PerlinNoise(t * 55f, 2f) > 0.35f ? 1f : 0.2f);
                float grind = (sp - sp2) * 0.9f * env;
                float clang = t > 0.7f ? Mathf.Sin(Tau * 520f * (t - 0.7f)) * Mathf.Exp(-(t - 0.7f) * 18f) * 0.3f : 0f;
                return creak + grind + clang;
            });
            float tp = 0f;
            var thud = Make(0.6f, t =>
            {   // mendarat di lantai: dentum sepatu + debu
                float n = (float)r.NextDouble() * 2f - 1f; tp += (n - tp) * 0.06f;
                return Mathf.Sin(Tau * (70f - 30f * t) * t) * Mathf.Exp(-t * 14f) * 0.8f + tp * 2.5f * Mathf.Exp(-t * 9f);
            });
            clips = new[] { Clip("lift_ting", ting), Clip("lift_hum", hum), Clip("lift_door", door), Clip("lift_jolt", jolt), Clip("lift_power", power), Clip("lift_pry", pry), Clip("lift_thud", thud) };
        }

        // ------------------------------------------------------------ model
        // asal = tengah pintu di muka dinding; +y masuk ke dinding (kabin), -y ke arah koridor/atap
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static void Frame(MB b, float h, float depth, LiftKind kind)
        {
            bool roof = kind == LiftKind.Roof, stuck = kind == LiftKind.Broken;
            var steel = G(176, 180, 184, 0.22f); var dark = G(52, 54, 58, 0.5f); var wall = roof ? G(150, 146, 138) : G(214, 212, 204);
            float W = 1.42f, Hd = 2.2f;
            // kabin: lantai karet, dinding baja, pegangan, plafon berlampu. Lift mati (lantai 4): kabin tersangkut 0,9 di atas lantai,
            // di bawahnya lubang sumur lift yang gelap, lampu plafon padam, hanya lampu darurat merah kecil
            float fh = stuck ? 0.9f : 0f;
            if (stuck)
            {
                CarModel.Box(b, P(0f, depth * 0.5f, 0.005f), new Vector3(W * 2f, depth, 0.01f), G(6, 6, 7));                      // dasar sumur
                CarModel.Box(b, P(0f, depth, fh * 0.5f), new Vector3(W * 2f, 0.04f, fh), G(18, 18, 20));                           // dinding sumur
                CarModel.Box(b, P(0f, 0.08f, fh - 0.06f), new Vector3(W * 2f, 0.12f, 0.12f), G(120, 124, 128, 0.25f));             // ambang kabin
                CarModel.Box(b, P(0f, 0.2f, fh - 0.2f), new Vector3(W * 1.9f, 0.3f, 0.2f), G(40, 40, 42, 0.4f));                  // rangka bawah kabin
                foreach (float x in new[] { -0.9f, 0.3f, 1.1f }) CarModel.Cyl(b, P(x, 0.5f, fh - 0.3f), P(x + 0.1f, 0.55f, 0.02f), 0.012f, 0.012f, G(30, 30, 32, 0.3f), 4); // kabel menjuntai
            }
            CarModel.Box(b, P(0f, depth * 0.5f, fh + 0.01f), new Vector3(W * 2f, depth, 0.02f), G(40, 42, 44));
            CarModel.Box(b, P(0f, depth, fh + Hd * 0.5f), new Vector3(W * 2f, 0.04f, Hd), steel);
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * W, depth * 0.5f, fh + Hd * 0.5f), new Vector3(0.04f, depth, Hd), steel);
            CarModel.Box(b, P(0f, depth - 0.06f, fh + 0.95f), new Vector3(W * 1.8f, 0.04f, 0.05f), G(210, 214, 218, 0.1f));
            CarModel.Box(b, P(0f, depth * 0.5f, Hd), new Vector3(W * 2f, depth, 0.03f), G(200, 200, 196));
            if (stuck) { CarModel.Box(b, P(0f, depth * 0.5f, Hd - 0.02f), new Vector3(W * 1.4f, depth * 0.6f, 0.01f), G(70, 70, 68)); CarModel.Box(b, P(-W + 0.1f, depth * 0.5f, Hd - 0.08f), new Vector3(0.1f, 0.14f, 0.06f), G(255, 30, 20, 1f), 3f); }
            else CarModel.Box(b, P(0f, depth * 0.5f, Hd - 0.02f), new Vector3(W * 1.4f, depth * 0.6f, 0.01f), G(255, 248, 226, 1f), 3f);
            CarModel.Box(b, P(0f, depth - 0.03f, fh + 1.45f), new Vector3(W * 1.2f, 0.01f, stuck ? 0.5f : 0.9f), G(120, 130, 140, 0.05f)); // cermin
            CarModel.Box(b, P(-W + 0.06f, 0.4f, fh + 1.1f), new Vector3(0.02f, 0.3f, 0.5f), G(36, 38, 40)); // panel dalam
            // kusen & ambang
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * (W + 0.1f), -0.02f, (Hd + 0.2f) * 0.5f), new Vector3(0.2f, 0.16f, Hd + 0.2f), steel);
            CarModel.Box(b, P(0f, -0.02f, Hd + 0.12f), new Vector3(W * 2f + 0.4f, 0.16f, 0.24f), steel);
            CarModel.Box(b, P(0f, -0.02f, 0.006f), new Vector3(W * 2f, 0.2f, 0.012f), G(150, 154, 158, 0.15f));
            // dinding di atas kusen (muka dinding asli di depan kabin dibuang)
            CarModel.Box(b, P(0f, 0.5f, (Hd + 0.24f + h) * 0.5f), new Vector3(3f, 1f, h - Hd - 0.24f), wall, 10f);
            // penunjuk lantai & panah
            CarModel.Box(b, P(0f, -0.11f, Hd + 0.42f), new Vector3(0.7f, 0.04f, 0.26f), G(16, 16, 18));
            var led = stuck ? G(60, 20, 18) : G(255, 60, 40, 1f); float lm = stuck ? 0f : 3f; // lift mati: angka padam
            CarModel.Text(b, roof ? "R" : stuck ? "4" : kind == LiftKind.Ground ? "3" : kind == LiftKind.Lobby ? "L" : "5", P(-0.12f, -0.135f, Hd + 0.42f), Vector3.right, Vector3.back, 0.03f, led, lm);
            CarModel.Text(b, "-", P(0.14f, -0.135f, Hd + 0.42f), Vector3.right, Vector3.back, 0.03f, led, lm);
            if (kind == LiftKind.Service) { CarModel.Box(b, P(0f, -0.11f, Hd + 0.72f), new Vector3(1.5f, 0.04f, 0.2f), G(200, 150, 30)); CarModel.Text(b, "LIFT BARANG", P(0f, -0.135f, Hd + 0.72f), Vector3.right, Vector3.back, 0.016f, G(20, 20, 20)); }
            // panel tombol panggil di kanan
            CarModel.Box(b, P(W + 0.5f, -0.03f, 1.15f), new Vector3(0.2f, 0.04f, 0.42f), steel);
            CarModel.Box(b, P(W + 0.5f, -0.055f, 1.24f), new Vector3(0.07f, 0.02f, 0.07f), stuck ? G(80, 60, 30) : G(255, 190, 80, 1f), stuck ? 0f : 3f);
            CarModel.Box(b, P(W + 0.5f, -0.055f, 1.06f), new Vector3(0.07f, 0.02f, 0.07f), G(90, 90, 92, 0.4f));
            CarModel.Text(b, "LIFT", P(W + 0.5f, -0.06f, 1.42f), Vector3.right, Vector3.back, 0.012f, dark);
            CampModel.Worn(b, 121, steel);
        }
        static void Door(MB b)
        {
            // daun pintu baja tergores, garis sambung tengah, sedikit di belakang muka dinding (bergeser masuk ke rongga dinding)
            var steel = G(168, 172, 178, 0.2f);
            CarModel.Box(b, P(0f, 0.06f, 1.1f), new Vector3(1.42f, 0.05f, 2.2f), steel);
            CarModel.Box(b, P(0f, 0.03f, 0.08f), new Vector3(1.38f, 0.01f, 0.14f), G(120, 124, 130, 0.3f));
            for (int i = 0; i < 3; i++) CarModel.Box(b, P(-0.4f + i * 0.4f, 0.032f, 1.1f + 0.1f * i), new Vector3(0.002f + 0.003f * i, 0.005f, 0.9f), G(120, 124, 128, 0.3f));
            CarModel.Box(b, P(0.2f, 0.032f, 1.0f), new Vector3(0.18f, 0.004f, 0.55f), G(84, 8, 8)); // bekas tangan berdarah
            CampModel.Worn(b, 131, steel);
        }
    }

    // Tangga darurat lantai 4: pintu baja EMERGENCY EXIT berukuran wajar di dinding sisi barat gedung (ujung lorong darurat). Pemain mendekat ->
    // pintu ditarik terbuka, masuk, layar hitam, langkah menuruni tangga -> keluar dari pintu darurat yang sama di lantai 3
    // (kalau lantai 3 tidak ada di peta: chapter 2 selesai)
    public class StairExit : MonoBehaviour
    {
        Vector2 at, face, outD = Vector2.down; bool fired; Transform leaf;
        static Transform arrLeaf; static Vector2 arrFace, arrOut = Vector2.down;
        internal static void ResetStatics() { arrLeaf = null; arrFace = Vector2.zero; arrOut = Vector2.down; }
        public static Vector2 Arrival => (arrFace != Vector2.zero ? arrFace : HospitalWorld.F3Stairs + new Vector2(0f, 0.5f)) + arrOut * 1.3f; // di depan pintu darurat lantai 3
        public static Vector2 ArrivalOut => arrOut;
        public static StairExit Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("StairExit"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var s = go.AddComponent<StairExit>(); s.at = pos; s.leaf = Door(parent, pos, out s.face, out s.outD); return s;
        }
        // pintu tiba lantai 3 (hanya tampilan; terbuka sebentar saat pemain keluar dari tangga)
        public static void ArrivalDoor(Transform parent, Vector2 marker) { arrLeaf = Door(parent, marker, out arrFace, out arrOut); }
        // pintu di dinding sisi barat gedung bila dinding barat lebih dekat ke penanda daripada dinding utara
        public static bool WestWall(Level lv, Vector2 marker, out int wall)
        {
            var c = Level.Cell(marker);
            int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++;
            int wx = c.x; while (wx > 0 && lv.At(wx, c.y) != '#') wx--;
            bool west = c.x - wx < wy - c.y; wall = west ? wx : wy; return west;
        }

        const float DW = 0.56f, DH = 2.02f; // setengah lebar & tinggi daun pintu
        static Transform Door(Transform parent, Vector2 marker, out Vector2 face, out Vector2 outD)
        {
            var lv = Level.I; var c = Level.Cell(marker); float rot = 0f;
            if (WestWall(lv, marker, out int w)) { face = new Vector2(w + 1f, c.y + 0.5f); outD = Vector2.right; rot = 90f; } // dinding barat: muka timurnya
            else { face = new Vector2(c.x + 0.5f, w); outD = Vector2.down; }
            var go = new GameObject("EmergencyDoor"); go.transform.SetParent(parent, false); go.transform.position = face; go.transform.rotation = Quaternion.Euler(0f, 0f, rot);
            CarModel.Part(go.transform, "frame", HospitalWorld.Get("EmergencyFrame", DoorFrame), CarModel.Mat, Order.Wall + 1);
            var lf = new GameObject("leaf").transform; lf.SetParent(go.transform, false); lf.localPosition = new Vector3(-DW, 0f, 0f);
            CarModel.Part(lf, "m", HospitalWorld.Get("EmergencyLeaf", DoorLeaf), CarModel.Mat, Order.Wall + 1);
            var l = LightKit.Make("HospGlow", go.transform, Light2D.LightType.Point); l.transform.localPosition = new Vector3(0f, -0.4f, 0f);
            l.pointLightOuterRadius = 2.6f; l.pointLightInnerRadius = 0.2f; l.intensity = 0.45f; l.color = new Color(0.3f, 1f, 0.5f); l.falloffIntensity = 0.7f;
            return lf;
        }
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        // kusen baja, lubang gelap di balik daun, papan EMERGENCY EXIT menyala, papan TANGGA DARURAT, garis larangan di lantai, APAR
        static void DoorFrame(MB b)
        {
            Color frame = G(70, 84, 78, 0.45f), white = G(240, 255, 240, 1f), yel = G(226, 184, 36);
            CarModel.Box(b, P(0f, 0.02f, DH * 0.5f), new Vector3(DW * 2f, 0.02f, DH), G(8, 8, 10));
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * (DW + 0.04f), -0.03f, DH * 0.5f + 0.03f), new Vector3(0.08f, 0.08f, DH + 0.06f), frame);
            CarModel.Box(b, P(0f, -0.03f, DH + 0.05f), new Vector3(DW * 2f + 0.16f, 0.08f, 0.08f), frame);
            CarModel.Box(b, P(0f, -0.06f, 0.01f), new Vector3(DW * 2f + 0.1f, 0.14f, 0.02f), G(150, 152, 150, 0.3f));
            CarModel.Box(b, P(0f, -0.07f, DH + 0.31f), new Vector3(1.0f, 0.08f, 0.36f), G(232, 236, 232));
            CarModel.Box(b, P(0f, -0.112f, DH + 0.31f), new Vector3(0.94f, 0.01f, 0.3f), G(16, 140, 64, 1f), 3f);
            CarModel.Text(b, "EMERGENCY", P(0f, -0.12f, DH + 0.35f), Vector3.right, Vector3.back, 0.0145f, white, 3f);
            CarModel.Text(b, "EXIT", P(0f, -0.12f, DH + 0.22f), Vector3.right, Vector3.back, 0.0145f, white, 3f);
            CarModel.Box(b, P(-DW - 0.42f, -0.02f, 1.55f), new Vector3(0.52f, 0.02f, 0.3f), G(20, 120, 60));
            CarModel.Text(b, "TANGGA", P(-DW - 0.42f, -0.034f, 1.6f), Vector3.right, Vector3.back, 0.013f, white);
            CarModel.Text(b, "DARURAT", P(-DW - 0.42f, -0.034f, 1.47f), Vector3.right, Vector3.back, 0.013f, white);
            for (int i = 0; i < 9; i++) CarModel.Box(b, P(-0.8f + i * 0.2f, -1.15f, 0.004f), new Vector3(0.1f, 0.08f, 0.006f), i % 2 == 0 ? yel : G(24, 24, 24));
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * 0.85f, -0.6f, 0.004f), new Vector3(0.06f, 1.1f, 0.006f), yel);
            CarModel.Text(b, "JANGAN DIHALANGI", P(0f, -0.7f, 0.006f), Vector3.right, Vector3.up, 0.012f, yel);
            CarModel.Cyl(b, P(DW + 0.36f, -0.12f, 0.32f), P(DW + 0.36f, -0.12f, 0.84f), 0.08f, 0.08f, G(176, 30, 28), 10);
            CarModel.Cyl(b, P(DW + 0.36f, -0.12f, 0.84f), P(DW + 0.36f, -0.12f, 0.92f), 0.03f, 0.03f, G(40, 40, 42), 6);
            CarModel.Box(b, P(DW + 0.36f, -0.05f, 1.15f), new Vector3(0.22f, 0.02f, 0.22f), G(236, 236, 230)); CarModel.Box(b, P(DW + 0.36f, -0.062f, 1.15f), new Vector3(0.14f, 0.01f, 0.1f), G(176, 30, 28));
        }
        // daun pintu baja (engsel di x = 0): kaca kawat kecil, palang dorong, pelat tendang, penutup pintu otomatis, stiker
        static void DoorLeaf(MB b)
        {
            Color paint = G(118, 134, 126, 0.5f);
            CarModel.Box(b, P(DW, -0.03f, DH * 0.5f), new Vector3(DW * 2f - 0.04f, 0.045f, DH - 0.04f), paint);
            CarModel.Box(b, P(DW + 0.22f, -0.054f, 1.5f), new Vector3(0.22f, 0.006f, 0.42f), G(26, 34, 40, 0.05f));
            for (int i = 0; i < 4; i++) CarModel.Box(b, P(DW + 0.22f, -0.058f, 1.33f + i * 0.11f), new Vector3(0.22f, 0.003f, 0.006f), G(150, 150, 150, 0.3f));
            CarModel.Box(b, P(DW, -0.11f, 1.0f), new Vector3(DW * 1.6f, 0.03f, 0.05f), G(200, 204, 208, 0.15f));
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(DW + s * DW * 0.82f, -0.08f, 1.0f), new Vector3(0.08f, 0.06f, 0.12f), G(60, 62, 66, 0.4f));
            CarModel.Box(b, P(DW, -0.056f, 0.16f), new Vector3(DW * 2f - 0.12f, 0.006f, 0.26f), G(186, 190, 194, 0.2f));
            CarModel.Box(b, P(DW * 0.55f, -0.08f, DH - 0.12f), new Vector3(0.34f, 0.06f, 0.06f), G(36, 36, 38, 0.4f));
            CarModel.Box(b, P(DW, -0.054f, 1.25f), new Vector3(0.36f, 0.004f, 0.1f), G(226, 184, 36));
            CarModel.Text(b, "DORONG", P(DW, -0.058f, 1.25f), Vector3.right, Vector3.back, 0.009f, G(24, 24, 24));
            CampModel.Worn(b, 191, paint);
        }
        static IEnumerator Swing(Transform t, float to, float time)
        {
            if (!t) yield break; float from = t.localEulerAngles.z; if (from > 180f) from -= 360f;
            for (float k = 0f; k < 1f; k += Time.deltaTime / time) { if (!t) yield break; t.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, k))); yield return null; }
            if (t) t.localRotation = Quaternion.Euler(0f, 0f, to);
        }
        void Update()
        {
            if (fired || !HospitalLift.Fell) return;
            var p = Player.I; if (!p || p.Dead || Game.I.State != GameState.Playing) return;
            if (((Vector2)p.transform.position - at).sqrMagnitude < 1.7f * 1.7f)
            {
                fired = true;
                if (HospitalWorld.F3Stairs != Vector2.zero) StartCoroutine(Down3(p)); else Mission.I?.Extract();
            }
        }

        IEnumerator Down3(Player p)
        {
            Player.Cine = true; Player.CineTo = at;
            yield return new WaitForSeconds(0.35f);
            AudioManager.I?.Play("sfx_door_open", 0.7f); StartCoroutine(Swing(leaf, -100f, 0.45f)); // pintu darurat ditarik terbuka
            yield return new WaitForSeconds(0.35f);
            Player.CineTo = face + outD * 0.15f;
            ScreenFade.To(1f, 0.5f);
            yield return new WaitForSeconds(0.55f);
            if (leaf) leaf.localRotation = Quaternion.identity;
            p.CineHide(true);
            var src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f;
            float vol = Settings.Master / 100f * Settings.Sfx / 100f;
            for (int i = 0; i < 7; i++) { src.pitch = i % 2 == 0 ? 1f : 1.12f; src.PlayOneShot(HospitalLift.StepClip, (0.45f - i * 0.03f) * vol); yield return new WaitForSeconds(0.34f); } // menuruni tangga
            var to = Arrival;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - to).sqrMagnitude < 36f) e.Kill();
            if (arrLeaf) arrLeaf.localRotation = Quaternion.Euler(0f, 0f, -100f);
            p.Teleport(to); p.Face(arrOut); CameraRig.I?.Snap(to);
            HospitalLift.Stage = 3;
            yield return new WaitForSeconds(0.3f);
            if (arrLeaf) StartCoroutine(Swing(arrLeaf, 0f, 1.4f));                 // pintu lantai 3 menutup sendiri di belakang pemain
            p.CineHide(false);
            ScreenFade.To(0f, 0.9f);
            Player.CineTo = to + arrOut * 1.2f;
            yield return new WaitForSeconds(1.0f);
            Player.Cine = false; Player.CineTo = null;
            HUD.I?.Banner("LANTAI 3", UIKit.Amber);
            HUD.I?.Toast("LISTRIK SELURUH GEDUNG PADAM  -  MENUJU GENERATOR", UIKit.White);
            AudioManager.I?.Play("sfx_walker_groan_3", 0.8f);
            Mission.I?.Refresh();
        }
    }

    // bingkai sinematik cutscene lift: bar hitam atas/bawah, teks narasi, kedip & getar layar
    public class LiftCine : MonoBehaviour
    {
        Text caption; Image blink; float shake, blinkT, capA, capTo; string next;
        public static LiftCine Show()
        {
            var go = new GameObject("LiftCine"); var c = go.AddComponent<LiftCine>();
            var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 470;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            foreach (var top in new[] { true, false })
            {
                var b = CutsceneKit.Img(top ? "BarTop" : "BarBot", go.transform, null, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(0.5f, top ? 1f : 0f));
                b.color = Color.black; b.rectTransform.sizeDelta = new Vector2(4000, 128);
            }
            c.blink = CutsceneKit.Stretch("Blink", go.transform, new Color(1f, 1f, 1f, 0f));
            var cr = CutsceneKit.Node("Caption", go.transform, new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(1600, 50), new Vector2(0.5f, 0f));
            c.caption = cr.gameObject.AddComponent<Text>(); c.caption.font = UIKit.SmoothFont; c.caption.fontSize = 34; c.caption.alignment = TextAnchor.LowerCenter; c.caption.raycastTarget = false;
            c.caption.horizontalOverflow = HorizontalWrapMode.Overflow; c.caption.color = new Color(0.92f, 0.9f, 0.86f, 0f);
            var sh = cr.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.9f); sh.effectDistance = new Vector2(2, -2);
            return c;
        }
        public void Say(string s) { next = s; capTo = 0f; }
        public void Shake(float k) { shake = Mathf.Max(shake, k); blinkT = 0.12f; }
        public void Blink() { blinkT = 0.35f; }
        public void Hide() { Destroy(gameObject); }
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // teks: pudar keluar lalu masuk dengan kalimat baru
            if (next != null && capA <= 0.01f) { caption.text = next; capTo = next.Length > 0 ? 1f : 0f; next = null; }
            capA = Mathf.MoveTowards(capA, next != null ? 0f : capTo, dt * 4f);
            caption.color = new Color(0.92f, 0.9f, 0.86f, capA);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.4f);
            caption.rectTransform.anchoredPosition = new Vector2(Random.Range(-1f, 1f) * 18f * shake, 150f + Random.Range(-1f, 1f) * 14f * shake);
            blinkT -= dt; blink.color = blinkT > 0f ? new Color(1f, 0.5f, 0.35f, 0.12f * (Mathf.Sin(Time.unscaledTime * 90f) > 0f ? 1f : 0f)) : new Color(0, 0, 0, 0);
        }
    }

    // layar hitam (lift, cutscene chapter 2)
    public class ScreenFade : MonoBehaviour
    {
        static ScreenFade I;
        Image img; float a, to, speed;
        public static void To(float alpha, float seconds)
        {
            if (!I)
            {
                var go = new GameObject("ScreenFade"); I = go.AddComponent<ScreenFade>();
                var cv = go.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 450;
                I.img = CutsceneKit.Stretch("Black", go.transform, new Color(0, 0, 0, 0));
            }
            I.to = alpha; I.speed = seconds > 0f ? 1f / seconds : 1000f;
        }
        void Update()
        {
            a = Mathf.MoveTowards(a, to, speed * Time.unscaledDeltaTime); img.color = new Color(0, 0, 0, a);
            if (a <= 0f && to <= 0f) { Destroy(gameObject); I = null; }
        }
    }
}
