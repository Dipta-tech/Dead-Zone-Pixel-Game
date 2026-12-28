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

        public Vector2 Front => new Vector2(doorX, faceY - 1.35f); // titik berdiri di depan pintu
        LiftKind kind; bool busy, emergency; float denyT;
        float doorX, faceY, open, openTo, doorSpeed = 1f / 0.75f;
        Transform left, right;
        Light2D glow;
        AudioSource src;
        const float Half = 0.7f, Opening = 1.42f; // daun pintu: lebar 1,42 (dua daun = celah 2,84)

        public static HospitalLift Create(Transform parent, Vector2 marker, LiftKind kind)
        {
            var lv = Level.I; var c = Level.Cell(marker);
            int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++;
            bool roof = kind == LiftKind.Roof;
            float face = wy, h = HospitalWorld.InRoof(marker) ? HospitalWorld.HouseH : HospitalWorld.TallH, depth = roof ? 1.6f : 0.95f;
            var go = new GameObject("Lift" + kind); go.transform.SetParent(parent, false); go.transform.position = new Vector2(c.x + 0.5f, face);
            var l = go.AddComponent<HospitalLift>(); l.kind = kind; l.doorX = c.x + 0.5f; l.faceY = face;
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
            if (!(Mathf.Abs(pp.x - doorX) < 1.8f && pp.y < faceY && faceY - pp.y < 2.3f)) return;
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
            busy = true; Player.Cine = true; Player.CineTo = new Vector2(doorX, faceY - 0.75f);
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
            busy = true; Player.Cine = true; Player.CineTo = new Vector2(doorX, faceY - 0.75f);
            Clips(); Play(clips[2], 0.55f); openTo = 1f;
            var cine = LiftCine.Show();
            ScreenFade.To(1f, 0.45f);
            yield return Wait(0.5f);
            p.CineHide(true); openTo = 0f; open = 0f; Place();
            Play(clips[1], 0.8f);                            // lift mulai turun
            cine.Say("LIFT BARANG  -  TURUN KE LANTAI 4");
            yield return Wait(1.45f);
            src.Stop();
            Play(clips[3], 1f);                              // hentakan: rem darurat & kabel menjerit
            cine.Shake(1f); cine.Say("");
            yield return Wait(1.1f);
            cine.Say("LIFT TERHENTI DI ANTARA LANTAI...");
            yield return Wait(1.4f);
            Play(clips[4], 0.9f);                            // listrik padam: dengung mati, relai berbunyi klak
            cine.Blink(); cine.Say("LISTRIK PADAM.");
            yield return Wait(2.0f);

            // pindah ke balik pintu lift lantai 4: kabin tersangkut setengah lantai, lampu darurat merah
            var bl = Broken; Vector2 at = bl ? bl.Front + Vector2.up * 0.55f : HospitalWorld.F4Lift;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - at).sqrMagnitude < 25f) e.Kill();
            p.Teleport(at); p.Face(Vector2.down); CameraRig.I?.Snap(at + Vector2.down * 1.5f);
            Fell = true; Stage = 2;
            if (bl) bl.Emergency();
            ScreenFade.To(0.15f, 1.6f);
            cine.Say("BUKA PAKSA PINTUNYA!");
            yield return Wait(1.7f);
            if (bl)
            {
                float[] steps = { 0.1f, 0.24f, 0.42f, 0.66f, 1f };
                for (int i = 0; i < steps.Length; i++)
                {   // tiap tarikan: pintu tersentak, logam menjerit, percikan api di celah, layar bergetar
                    bl.doorSpeed = 3.5f; bl.openTo = steps[i];
                    bl.Play(clips[5], 0.75f + 0.05f * i);
                    CameraRig.I?.Shake(0.05f + 0.02f * i, 0.25f);
                    bl.Sparks(steps[i]);
                    yield return Wait(i == steps.Length - 1 ? 0.6f : 0.95f + 0.15f * (i % 2));
                }
                bl.doorSpeed = 1f / 0.75f;
            }
            cine.Say("");
            ScreenFade.To(0f, 0.6f);
            p.CineHide(false);
            Play(clips[6], 0.9f); FX.I?.Dust(at);           // melompat turun dari kabin yang tersangkut
            Player.CineTo = at + Vector2.down * 1.6f;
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
            busy = true; Player.Cine = true; Player.CineTo = new Vector2(doorX, faceY - 0.75f);
            Clips(); Play(clips[0], 0.9f);
            yield return Wait(0.4f);
            Play(clips[2], 0.55f); openTo = 1f;
            yield return Wait(0.8f);
            Player.CineTo = new Vector2(doorX, faceY - 0.1f);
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
            busy = true; Player.Cine = true; Player.CineTo = new Vector2(doorX, faceY - 0.75f);
            Clips(); Play(clips[0], 0.9f);
            yield return Wait(0.4f);
            Play(clips[2], 0.55f); openTo = 1f;
            yield return Wait(0.8f);
            Player.CineTo = new Vector2(doorX, faceY - 0.1f);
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
            fx.LightFlash(new Vector2(doorX, faceY - 0.3f), new Color(1f, 0.75f, 0.4f), 2.4f, 1.1f, 0.18f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 7; i++)
                {
                    float h = 0.4f + (float)r.NextDouble() * 1.6f;
                    var a = new Vector3(doorX + s * gx, faceY - 0.02f, -h);
                    var d = new Vector3(s * (0.15f + (float)r.NextDouble() * 0.5f), -(0.2f + (float)r.NextDouble() * 0.7f), 0.15f + (float)r.NextDouble() * 0.5f);
                    fx.Line3(a, a + d, new Color(1f, 0.8f + 0.2f * (float)r.NextDouble(), 0.35f), 0.03f, 0.12f + 0.12f * (float)r.NextDouble());
                }
        }

        // Retry: mulai di depan lift lantai 5 / lantai 4 sesuai titik simpan
        public static void Checkpoint()
        {
            var p = Player.I; if (!p) return;
            Vector2 at;
            if (Stage >= 4 && Lobby) at = Lobby.Front + Vector2.down * 1.8f;
            else if (Stage >= 3 && HospitalWorld.F3Stairs != Vector2.zero) at = StairExit.Arrival;
            else { var l = Stage >= 2 ? Broken : Floor; if (!l) return; at = l.Front + Vector2.down * 1.3f; }
            p.Teleport(at); p.Face(Vector2.down); CameraRig.I?.Snap(at); Down = true; if (Stage >= 2) Fell = true;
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

    // Tangga darurat lantai 4: masuk ke lubang tangga -> layar hitam, langkah menuruni tangga -> tiba di tangga lantai 3
    // (kalau lantai 3 tidak ada di peta: chapter 2 selesai)
    public class StairExit : MonoBehaviour
    {
        Vector2 at; bool fired;
        public static Vector2 Arrival => HospitalWorld.F3Stairs + new Vector2(0.5f, -3.6f); // di depan lubang tangga lantai 3, menghadap pintu
        public static StairExit Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("StairExit"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var s = go.AddComponent<StairExit>(); s.at = pos; return s;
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
            ScreenFade.To(1f, 0.5f);
            yield return new WaitForSeconds(0.55f);
            p.CineHide(true);
            var src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f;
            float vol = Settings.Master / 100f * Settings.Sfx / 100f;
            for (int i = 0; i < 7; i++) { src.pitch = i % 2 == 0 ? 1f : 1.12f; src.PlayOneShot(HospitalLift.StepClip, (0.45f - i * 0.03f) * vol); yield return new WaitForSeconds(0.34f); } // menuruni tangga
            var to = Arrival;
            foreach (var e in Enemy.Alive.ToArray()) if (e && e.Active && ((Vector2)e.transform.position - to).sqrMagnitude < 36f) e.Kill();
            p.Teleport(to); p.Face(Vector2.down); CameraRig.I?.Snap(to);
            HospitalLift.Stage = 3;
            yield return new WaitForSeconds(0.3f);
            p.CineHide(false);
            ScreenFade.To(0f, 0.9f);
            Player.CineTo = to + Vector2.down * 1.2f;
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
