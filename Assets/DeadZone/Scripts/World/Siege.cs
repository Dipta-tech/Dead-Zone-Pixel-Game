using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Pengatur irama serbuan zombie ke pos militer. Serbuannya sendiri tidak pernah berhenti (CampCrowd sebelum Commander direkrut,
    // Level.TollRush sesudahnya); yang berganti-ganti adalah siapa yang unggul:
    //   Press   = tekanan biasa: zombie terus berdatangan, garis depan bertahan
    //   Break   = terobosan: tembakan tentara kewalahan, gerombolan masuk lewat gerbang tengah sampai tank, garis depan terpukul mundur
    //   Counter = serangan balik: tembakan digandakan, zombie di dalam dibabat habis, tentara maju merebut gerbang lagi
    // Kekuatan tembakan sekutu (Ally) diatur mengikuti jumlah zombie di dalam pos, jadi terobosannya pasti terlihat tapi tidak pernah
    // kebablasan. Senjata pemain tidak terpengaruh.
    public static class Siege
    {
        public enum Beat { Press, Break, Counter }
        public static Beat Now { get; private set; }
        public static bool Opening { get; private set; } // terobosan pertama saat Commander bergabung: paling brutal & paling dalam
        public static int Inside { get; private set; }   // zombie aktif yang sudah melewati pagar
        static float power = 1f, beatT, scanT, sayT; static int overrun; static bool seen;

        internal static void ResetStatics() { Now = Beat.Press; Opening = false; Inside = 0; power = 1f; beatT = 9f; scanT = sayT = 0f; overrun = 0; seen = false; }

        // Commander bergabung: langsung terobosan besar
        public static void Open() { Now = Beat.Break; Opening = true; beatT = 24f; power = 0.10f; }

        static bool Hold => Level.I && Level.I.HoldLeft >= 0f; // hitung mundur "PERTAHANKAN CAMP": terobosan beruntun hampir tanpa jeda
        // helikopter serbu datang: tentara menyerang balik & merebut gerbang sementara jalan tol dihujani rudal
        public static void AirSupport() { Now = Beat.Counter; Opening = false; beatT = AirStrike.Show + 3f; overrun = 0; seen = false; }

        static bool Armed => Level.I && Level.I.Apocalypse;
        static int Goal => Opening || Hold ? 54 : Armed ? 30 : 15;  // zombie di dalam pos saat terobosan

        // bagian gerombolan yang menerobos gerbang tengah (Raid) dan yang menabrak kawat berduri / pagar listrik (Rush)
        public static float RaidShare => Now == Beat.Break ? 0.80f : Armed ? 0.62f : 0.50f;
        public static float RushShare => Now == Beat.Break ? 0.16f : 0.26f;
        // tujuan terobosan: saat terobosan sebagian menembus sampai ke sisi & belakang tank
        public static bool Deep => Now == Beat.Break && Random.value < (Opening ? 0.65f : 0.45f);

        // kerusakan tembakan sekutu pada zombie z. Penyerbu gerbang lebih tahan sampai mereka masuk
        public static float Ally(Enemy z, float dmg)
        {
            if (!z || !CampModel.FenceOn) return dmg;
            z.byAlly = true;
            return dmg * power * (Now != Beat.Counter && z.Raiding && !CampModel.InsideGate(z.Pos) ? 0.55f : 1f);
        }
        // puluhan peluru per detik ke zombie terdepan: kalau tiap peluru mendorong & menyentakkan, barisan depan terpaku di tempat dan
        // tidak pernah sampai gerbang. Saat menerobos mereka hampir tak tergoyahkan
        public static float Knock => Now == Beat.Break ? 0.04f : Now == Beat.Counter ? 1f : 0.35f;
        public static bool Stagger => Now == Beat.Counter || Now == Beat.Press && Random.value < 0.25f;

        // dipanggil tiap frame oleh CampCrowd selama pemain berada di sekitar pos
        internal static void Step(float dt)
        {
            scanT -= dt; sayT -= dt;
            if (scanT <= 0f)
            {
                scanT = 0.15f; int n = 0; foreach (var e in Enemy.Alive) if (e && e.Active && CampModel.InsideGate(e.Pos)) n++;
                Inside = n; overrun = n >= Goal ? overrun + 1 : 0;
            }
            float want = Now == Beat.Counter ? 1.7f : Now == Beat.Break ? Mathf.Lerp(Opening || Hold ? 0.08f : 0.14f, 0.75f, Inside / (Goal * 1.25f)) : Mathf.Lerp(Armed ? 0.42f : 0.55f, 1.25f, Inside / 9f);
            power = Mathf.MoveTowards(power, want, dt * (want > power ? 0.8f : 1.6f));
            beatT -= dt;
            if (Now == Beat.Break && (beatT <= 0f || overrun >= 40 && (!Opening || beatT < 11f))) // ~6 dtk penuh sesak: saatnya membalas
            {
                Now = Beat.Counter; Opening = false; beatT = Hold ? 2.2f : Armed ? 7f : 6f; overrun = 0;
                if (seen && !Hold) Say("SERANG BALIK! REBUT GERBANG ITU LAGI!", UIKit.Green, 5f); seen = false;
            }
            else if (Now == Beat.Counter && beatT <= 0f) { Now = Beat.Press; beatT = Hold ? 1.2f : Armed ? Random.Range(6f, 9f) : Random.Range(11f, 16f); }
            else if (Now == Beat.Press && beatT <= 0f)
            {
                Now = Beat.Break; beatT = Armed ? 17f : 15f; overrun = 0;
                AudioManager.I?.Play("sfx_tank_roar", 0.95f, 0.08f); AudioManager.I?.Play("sfx_runner_screech", 0.8f, 0.1f); CameraRig.I?.Shake(0.14f, 0.5f);
            }
        }

        // pemain meninggalkan pos: tentara membersihkan sisa zombie
        internal static void Rest(float dt) { Now = Beat.Press; Opening = false; Inside = 0; beatT = Mathf.Max(beatT, 5f); power = Mathf.MoveTowards(power, 1.6f, dt); }

        // prajurit garis depan terpaksa mundur
        internal static void FellBack() { if (seen || Now != Beat.Break) return; seen = true; Say("MEREKA TERLALU BANYAK! MUNDUR KE TANK, TERUS TEMBAK!", UIKit.Red, 9f); }
        static void Say(string s, Color c, float gap) { if (sayT > 0f) return; sayT = gap; HUD.I?.Toast(s, c); }
    }
}
