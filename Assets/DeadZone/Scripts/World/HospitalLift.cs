using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Lift rumah sakit (chapter 2). Pintu baja geser di dinding utara, kabin berlampu di baliknya, panel tombol & angka lantai.
    // Lift atap: pemain mendekat -> pintu terbuka, layar langsung hitam, dengung mesin lift, bunyi "ting" -> pemain muncul di depan
    // lift lantai 5, pintu terbuka di belakangnya dan ia melangkah keluar. Semua suara dibuat dari kode (tanpa berkas audio).
    public class HospitalLift : MonoBehaviour
    {
        public static bool Down;               // sudah turun ke lantai 5 (tujuan "lift" di Mission)
        public static HospitalLift Roof, Floor;
        public static bool ReachedFloor;      // titik simpan: Retry setelah sampai lantai 5 langsung mulai di depan lift lantai 5
        internal static void ResetStatics() { Down = false; Roof = Floor = null; ReachedFloor = false; clips = null; }

        public Vector2 Front => new Vector2(doorX, faceY - 1.35f); // titik berdiri di depan pintu
        bool roof, busy;
        float doorX, faceY, open, openTo;
        Transform left, right;
        Light2D glow;
        AudioSource src;
        const float Half = 0.7f, Opening = 1.42f; // daun pintu: lebar 1,42 (dua daun = celah 2,84)

        public static HospitalLift Create(Transform parent, Vector2 marker, bool roof)
        {
            var lv = Level.I; var c = Level.Cell(marker);
            int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++;
            float face = wy, h = HospitalWorld.InRoof(marker) ? HospitalWorld.HouseH : HospitalWorld.TallH, depth = roof ? 1.6f : 0.95f;
            var go = new GameObject(roof ? "LiftRoof" : "LiftFloor"); go.transform.SetParent(parent, false); go.transform.position = new Vector2(c.x + 0.5f, face);
            var l = go.AddComponent<HospitalLift>(); l.roof = roof; l.doorX = c.x + 0.5f; l.faceY = face;
            CarModel.Part(go.transform, "frame", HospitalWorld.Get("LiftFrame" + roof, b => Frame(b, h, depth, roof)), CarModel.Mat, Order.Wall + 1);
            var door = HospitalWorld.Get("LiftDoor", Door);
            l.left = new GameObject("doorL").transform; l.left.SetParent(go.transform, false); CarModel.Part(l.left, "m", door, CarModel.Mat, Order.Wall + 1);
            l.right = new GameObject("doorR").transform; l.right.SetParent(go.transform, false); CarModel.Part(l.right, "m", door, CarModel.Mat, Order.Wall + 1);
            l.Place();
            l.glow = LightKit.Make("HospGlow", go.transform, Light2D.LightType.Point); l.glow.transform.localPosition = new Vector3(0f, -0.6f, 0f);
            l.glow.pointLightOuterRadius = 3.6f; l.glow.pointLightInnerRadius = 0.4f; l.glow.color = new Color(1f, 0.93f, 0.8f); l.glow.intensity = 0f; l.glow.falloffIntensity = 0.6f;
            l.src = go.AddComponent<AudioSource>(); l.src.playOnAwake = false; l.src.spatialBlend = 0f;
            if (roof) { Roof = l; Down = false; } else Floor = l;
            return l;
        }

        void Place()
        {
            float k = Mathf.SmoothStep(0f, 1f, open);
            left.localPosition = new Vector3(-Half - k * Opening * 0.98f, 0f, 0f);
            right.localPosition = new Vector3(Half + k * Opening * 0.98f, 0f, 0f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (!Mathf.Approximately(open, openTo)) { open = Mathf.MoveTowards(open, openTo, dt / 0.75f); Place(); }
            if (glow) glow.intensity = open * 0.85f;
            if (!roof || busy || Down) return;
            var p = Player.I;
            if (!p || p.Dead || Player.Cine || Game.I.State != GameState.Playing) return;
            Vector2 pp = p.transform.position;
            if (Mathf.Abs(pp.x - doorX) < 1.8f && pp.y < faceY && faceY - pp.y < 2.3f) StartCoroutine(Ride(p));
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
            p.Teleport(at); p.Face(Vector2.down);
            Play(clips[0], 0.9f);                            // "ting"
            yield return Wait(0.55f);
            p.CineHide(false);
            if (fl) { fl.Play(clips[2], 0.5f); fl.openTo = 1f; }
            ScreenFade.To(0f, 0.8f);
            Player.CineTo = at + Vector2.down * 1.9f;
            yield return Wait(1.1f);
            Player.Cine = false; Player.CineTo = null; Down = true; ReachedFloor = true;
            HUD.I?.Banner("LANTAI 5", UIKit.Amber);
            HUD.I?.Toast("CARI TANGGA DARURAT", UIKit.White);
            AudioManager.I?.Play("sfx_walker_groan_2", 0.7f);
            yield return Wait(2.5f);
            if (fl) { fl.Play(clips[2], 0.4f); fl.openTo = 0f; }
            busy = false;
        }

        // Retry sesudah sampai lantai 5: mulai di depan lift lantai 5
        public static void Checkpoint()
        {
            var p = Player.I; if (!p || !Floor) return;
            p.Teleport(Floor.Front + Vector2.down * 1.3f); p.Face(Vector2.down); Down = true;
        }

        static IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }
        void Play(AudioClip c, float v) { if (!src || !c) return; src.PlayOneShot(c, v * Settings.Master / 100f * Settings.Sfx / 100f); }

        // ------------------------------------------------------------ suara buatan: 0 ting, 1 dengung lift, 2 pintu geser
        static AudioClip[] clips;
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
            clips = new[] { Clip("lift_ting", ting), Clip("lift_hum", hum), Clip("lift_door", door) };
        }

        // ------------------------------------------------------------ model
        // asal = tengah pintu di muka dinding; +y masuk ke dinding (kabin), -y ke arah koridor/atap
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static void Frame(MB b, float h, float depth, bool roof)
        {
            var steel = G(176, 180, 184, 0.22f); var dark = G(52, 54, 58, 0.5f); var wall = roof ? G(150, 146, 138) : G(214, 212, 204);
            float W = 1.42f, Hd = 2.2f;
            // kabin: lantai karet, dinding baja, pegangan, plafon berlampu
            CarModel.Box(b, P(0f, depth * 0.5f, 0.01f), new Vector3(W * 2f, depth, 0.02f), G(40, 42, 44));
            CarModel.Box(b, P(0f, depth, Hd * 0.5f), new Vector3(W * 2f, 0.04f, Hd), steel);
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * W, depth * 0.5f, Hd * 0.5f), new Vector3(0.04f, depth, Hd), steel);
            CarModel.Box(b, P(0f, depth - 0.06f, 0.95f), new Vector3(W * 1.8f, 0.04f, 0.05f), G(210, 214, 218, 0.1f));
            CarModel.Box(b, P(0f, depth * 0.5f, Hd), new Vector3(W * 2f, depth, 0.03f), G(200, 200, 196));
            CarModel.Box(b, P(0f, depth * 0.5f, Hd - 0.02f), new Vector3(W * 1.4f, depth * 0.6f, 0.01f), G(255, 248, 226, 1f), 3f);
            CarModel.Box(b, P(0f, depth - 0.03f, 1.45f), new Vector3(W * 1.2f, 0.01f, 0.9f), G(120, 130, 140, 0.05f)); // cermin
            CarModel.Box(b, P(-W + 0.06f, 0.4f, 1.1f), new Vector3(0.02f, 0.3f, 0.5f), G(36, 38, 40)); // panel dalam
            // kusen & ambang
            foreach (int s in new[] { -1, 1 }) CarModel.Box(b, P(s * (W + 0.1f), -0.02f, (Hd + 0.2f) * 0.5f), new Vector3(0.2f, 0.16f, Hd + 0.2f), steel);
            CarModel.Box(b, P(0f, -0.02f, Hd + 0.12f), new Vector3(W * 2f + 0.4f, 0.16f, 0.24f), steel);
            CarModel.Box(b, P(0f, -0.02f, 0.006f), new Vector3(W * 2f, 0.2f, 0.012f), G(150, 154, 158, 0.15f));
            // dinding di atas kusen (muka dinding asli di depan kabin dibuang)
            CarModel.Box(b, P(0f, 0.5f, (Hd + 0.24f + h) * 0.5f), new Vector3(3f, 1f, h - Hd - 0.24f), wall, 10f);
            // penunjuk lantai & panah
            CarModel.Box(b, P(0f, -0.11f, Hd + 0.42f), new Vector3(0.7f, 0.04f, 0.26f), G(16, 16, 18));
            CarModel.Text(b, roof ? "R" : "5", P(-0.12f, -0.135f, Hd + 0.42f), Vector3.right, Vector3.back, 0.03f, G(255, 60, 40, 1f), 3f);
            CarModel.Text(b, "-", P(0.14f, -0.135f, Hd + 0.42f), Vector3.right, Vector3.back, 0.03f, G(255, 60, 40, 1f), 3f);
            // panel tombol panggil di kanan
            CarModel.Box(b, P(W + 0.5f, -0.03f, 1.15f), new Vector3(0.2f, 0.04f, 0.42f), steel);
            CarModel.Box(b, P(W + 0.5f, -0.055f, 1.24f), new Vector3(0.07f, 0.02f, 0.07f), G(255, 190, 80, 1f), 3f);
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

    // Tangga darurat lantai 5: masuk ke lubang tangga = chapter 2 selesai (untuk sekarang)
    public class StairExit : MonoBehaviour
    {
        Vector2 at; bool fired;
        public static StairExit Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("StairExit"); go.transform.SetParent(parent, false); go.transform.position = pos;
            var s = go.AddComponent<StairExit>(); s.at = pos; return s;
        }
        void Update()
        {
            if (fired || !HospitalLift.Down) return;
            var p = Player.I; if (!p || p.Dead || Game.I.State != GameState.Playing) return;
            if (((Vector2)p.transform.position - at).sqrMagnitude < 1.7f * 1.7f) { fired = true; Mission.I?.Extract(); }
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
