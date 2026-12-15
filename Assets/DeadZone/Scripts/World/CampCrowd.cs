using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Penghuni pos militer (zona pembantaian, MassacreModel.cs): warga sipil yang mengungsi (berbeda-beda pakaiannya) di
    // dekat tenda & api unggun, 2 prajurit di depan gerbang dekat menara yang menembaki zombie yang terus mendekat dari
    // jalan tol bersama 2 regu gerak cepat, dan 4 prajurit penjaga di tengah pos (2 berpatroli, 2 berjaga). Posisi (u, v) seperti benda pos lainnya.
    public static partial class CampModel
    {
        static void BuildCrowd(Level lv, Transform root, Vector2 o)
        {
            var crowd = new GameObject("CampCrowd").AddComponent<CampCrowd>(); crowd.transform.SetParent(root, false);
            crowd.gate = o + new Vector2(45f, 12f); Siege.ResetStatics();
            // ---- warga sipil: 4 duduk di batang kayu mengelilingi api unggun (menghangatkan tangan, makan sup, roti, minum),
            // 2 keluar-masuk tenda (satu mengangkut karung perbekalan), 2 mengobrol berdiri
            Vector2 F = o + ArmyFire;
            Vector2 Seat(float u, float v) => F + new Vector2(u, v + 0.45f); // tempat duduk di batang kayu (kaki 0,45 di bawah pusat)
            Civilian.Create(crowd.transform, Seat(-1.68f, 0.24f), 0, Civilian.Act.Sit).Sit(F, SoldierPose.Gesture.Warm);
            Civilian.Create(crowd.transform, Seat(-1.92f, -0.62f), 1, Civilian.Act.Sit).Sit(F, SoldierPose.Gesture.Bowl);
            Civilian.Create(crowd.transform, Seat(1.64f, 0.14f), 2, Civilian.Act.Sit).Sit(F, SoldierPose.Gesture.Bread);
            Civilian.Create(crowd.transform, Seat(1.95f, -0.70f), 3, Civilian.Act.Sit).Sit(F, SoldierPose.Gesture.Cup);
            Vector2 Door(int k) => o + (Vector2)ArmyTents[k] + new Vector2(0.45f, -1.95f); // mulut tenda (sisi selatan), di samping tiang tengah
            Civilian.Create(crowd.transform, Free(lv, o + new Vector2(38.3f, 28.7f)), 4, Civilian.Act.Tent).Tent(Door(2), false, 1f);
            var c5 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(24.6f, 18.6f)), 5, Civilian.Act.Talk);
            var c6 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(26.1f, 18.8f)), 6, Civilian.Act.Talk); c5.Pair(c6, false); c6.Pair(c5, true);
            Civilian.Create(crowd.transform, Free(lv, o + new Vector2(26.2f, 28.6f)), 7, Civilian.Act.Tent).Tent(Door(0), true, 4f);
            // ---- perkemahan selatan: ibu memasak di panci, pemuda menghangatkan tangan, kakek berdoa, gadis mondar-mandir
            // kedinginan, dan dua orang mengobrol dekat tenda
            Vector2 F2 = o + SouthFire; Vector2 Seat2(float u, float v) => F2 + new Vector2(u, v + 0.45f);
            Civilian.Create(crowd.transform, F2 + new Vector2(-0.74f, -0.06f), 8, Civilian.Act.Stand).Stand(Vector2.right, SoldierPose.Gesture.Stir, "prop_ladle");
            Civilian.Create(crowd.transform, Seat2(-1.68f, 0.24f), 9, Civilian.Act.Sit).Sit(F2, SoldierPose.Gesture.Warm);
            Civilian.Create(crowd.transform, Seat2(1.64f, 0.10f), 11, Civilian.Act.Sit).Sit(F2, SoldierPose.Gesture.Pray);
            Civilian.Create(crowd.transform, Free(lv, o + new Vector2(-11.2f, 6.1f)), 10, Civilian.Act.Pace).Pace(Free(lv, o + new Vector2(-3.6f, 6.1f)));
            var c12 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(-2.4f, 4.0f)), 12, Civilian.Act.Talk);
            var c13 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(-0.9f, 4.2f)), 13, Civilian.Act.Talk); c12.Pair(c13, true); c13.Pair(c12, false);
            // ---- prajurit: 2 di depan gerbang & 2 regu gerak cepat yang berlarian menembak antar titik lindung,
            // 4 penjaga di tengah pos
            var L = SoldierLook.Soldiers; Vector2 At(float u, float v) => Free(lv, o + new Vector2(u, v));
            var g0 = Cop.Create(crowd.transform, At(45.0f, 10.5f), L[2], WeaponId.Rifle, Cop.Role.Gate, "GateSoldier 0"); g0.Watch(Vector2.right); g0.Skirmish(3.5f, At(45.0f, 10.5f), At(46.9f, 10.0f), At(42.2f, 10.2f), At(44.2f, 11.2f));
            var g1 = Cop.Create(crowd.transform, At(45.0f, 13.5f), L[1], WeaponId.Scar, Cop.Role.Gate, "GateSoldier 1"); g1.Watch(Vector2.right); g1.Skirmish(3.5f, At(45.0f, 13.5f), At(46.9f, 14.0f), At(43.8f, 12.9f), At(45.4f, 12.8f));
            var g2 = Cop.Create(crowd.transform, At(41.9f, 13.6f), L[0], WeaponId.Scar, Cop.Role.Gate, "Runner 0"); g2.Watch(Vector2.right); g2.Power = 0.65f; g2.Skirmish(3.9f, At(41.9f, 13.6f), At(44.0f, 12.0f), At(42.6f, 12.9f), At(46.2f, 11.6f));
            var g3 = Cop.Create(crowd.transform, At(42.0f, 10.9f), L[3], WeaponId.Rifle, Cop.Role.Gate, "Runner 1"); g3.Watch(Vector2.right); g3.Power = 0.65f; g3.Skirmish(3.9f, At(42.0f, 10.9f), At(43.4f, 10.6f), At(42.2f, 11.8f), At(46.4f, 12.8f));
            // garis depan terpukul mundur langkah demi langkah ke sisi tank tengah saat diterobos, lalu merebut gerbang lagi
            Vector2[] Way(params float[] q) { var w = new Vector2[q.Length / 2]; for (int i = 0; i < w.Length; i++) w[i] = o + new Vector2(q[i * 2], q[i * 2 + 1]); return w; }
            g0.FallBack(Way(41.9f, 9.9f, 38.6f, 9.2f, 36.9f, 7.8f, 34.6f, 7.6f)); g1.FallBack(Way(42.0f, 14.0f, 38.9f, 13.4f, 36.0f, 12.5f, 33.6f, 12.5f));
            g2.FallBack(Way(41.6f, 14.2f, 38.4f, 14.3f, 36.6f, 13.6f, 34.8f, 13.3f)); g3.FallBack(Way(41.6f, 10.0f, 38.2f, 9.9f, 37.2f, 8.5f, 35.8f, 7.3f));
            // 4 penembak M60 RAMBO di belakang pagar besi: 2 di POS 01 (mengapit menara), 1 di tengah, 1 di kanan (utara)
            Cop Heavy(int look, float u, float v, float u2, float v2, string n) { var h = Cop.Create(crowd.transform, At(u, v), L[look], WeaponId.M60, Cop.Role.Gate, n); h.Watch(Vector2.right); h.Skirmish(2.4f, At(u, v), At(u2, v2)); Put(root, "BeltBox", BeltBox(look), (Vector2)h.transform.position + new Vector2(-0.95f, 0.35f), 12f); return h; }
            Heavy(15, 42.0f, 8.1f, 42.2f, 8.9f, "M60 Pos 1A"); Heavy(16, 42.0f, 3.2f, 42.0f, 2.2f, "M60 Pos 1B"); Heavy(17, 39.4f, 12.0f, 39.5f, 12.9f, "M60 Tengah").FallBack(Way(38.7f, 12.1f, 37.2f, 12.3f)); Heavy(18, 42.0f, 21.4f, 42.0f, 22.6f, "M60 Kanan");
            Cop.Create(crowd.transform, Vector2.zero, L[0], WeaponId.Rifle, Cop.Role.Guard, "Guard 0").Patrol(At(26.8f, 6.7f), At(35.8f, 6.7f));
            Cop.Create(crowd.transform, Vector2.zero, L[3], WeaponId.Scar, Cop.Role.Guard, "Guard 1").Patrol(At(10.2f, 15.5f), At(10.2f, 7.2f));
            Cop.Create(crowd.transform, At(16.0f, 17.6f), L[1], WeaponId.Rifle, Cop.Role.Guard, "Guard 2").Watch(new Vector2(1f, -0.4f));
            Cop.Create(crowd.transform, At(31.0f, 4.6f), L[2], WeaponId.Scar, Cop.Role.Guard, "Guard 3").Watch(new Vector2(1f, 0.3f));
            // 6 prajurit tambahan: regu tembak sayap utara & selatan garis karung pasir, patroli barat, penjaga tank
            var n0 = Cop.Create(crowd.transform, At(41.8f, 24.2f), L[7], WeaponId.Rifle, Cop.Role.Gate, "NorthLine 0"); n0.Watch(Vector2.right); n0.Power = 0.8f; n0.Skirmish(3.6f, At(41.8f, 24.2f), At(40.2f, 23.8f), At(41.0f, 23.4f));
            var n1 = Cop.Create(crowd.transform, At(42.2f, 28.4f), L[10], WeaponId.Scar, Cop.Role.Gate, "NorthLine 1"); n1.Watch(Vector2.right); n1.Power = 0.8f; n1.Skirmish(3.6f, At(42.2f, 28.4f), At(42.2f, 30.6f), At(42.0f, 32.4f));
            var n2 = Cop.Create(crowd.transform, At(41.6f, 1.2f), L[11], WeaponId.Rifle, Cop.Role.Gate, "SouthLine"); n2.Watch(Vector2.right); n2.Power = 0.8f; n2.Skirmish(3.6f, At(41.6f, 1.2f), At(40.0f, 1.4f), At(40.2f, 3.0f));
            Cop.Create(crowd.transform, Vector2.zero, L[12], WeaponId.Rifle, Cop.Role.Guard, "Guard 4").Patrol(At(27.0f, 20.8f), At(26.6f, 26.6f)); // di belakang tank utara
            Cop.Create(crowd.transform, Vector2.zero, L[13], WeaponId.Scar, Cop.Role.Guard, "Guard 5").Patrol(At(-2.4f, 12.6f), At(-2.4f, 26.0f)); // taman kendaraan
            Cop.Create(crowd.transform, At(-14.2f, 10.8f), L[14], WeaponId.Rifle, Cop.Role.Guard, "Guard 6").Watch(new Vector2(1f, -0.2f));
            // polisi yang selamat membantu mengamankan warga: di perkemahan selatan, api unggun utama, dan rumah sakit lapangan
            var K = SoldierLook.Officers;
            Cop.Create(crowd.transform, At(-11.4f, 3.2f), K[0], WeaponId.Pistol, Cop.Role.Guard, "Officer 0").Watch(new Vector2(1f, 0.2f));
            Cop.Create(crowd.transform, Vector2.zero, K[1], WeaponId.Shotgun, Cop.Role.Guard, "Officer 1").Patrol(At(9.4f, 23.2f), At(20.6f, 23.0f));
            Cop.Create(crowd.transform, At(24.2f, 13.6f), K[2], WeaponId.Pistol, Cop.Role.Guard, "Officer 2").Watch(new Vector2(-1f, -0.3f));
            // lampu alarm merah berputar & sirene, menyala selama serbuan kiamat
            foreach (var q in new[] { new Vector2(37.4f, 17.6f), new Vector2(24.8f, 15.2f), new Vector2(13.0f, 14.8f), new Vector2(-4.4f, 14.6f), new Vector2(21.6f, 23.6f) })
            { var ap = Free(lv, o + q); SiegeAlarm.Create(root, Put(root, "AlarmPost", AlarmPost(), ap)); }
            crowd.spawns = new[] { o + new Vector2(57f, 9f), o + new Vector2(58f, 12f), o + new Vector2(57f, 15f), o + new Vector2(61f, 11f), o + new Vector2(60f, 16.5f), o + new Vector2(60f, 7.5f), o + new Vector2(59f, 21.5f), o + new Vector2(61f, 25f), o + new Vector2(58.5f, 4.5f), o + new Vector2(64f, 18f) };
        }

        // kotak sabuk peluru M60 terbuka dengan sabuk menjuntai, di belakang tiap penembak
        static Mesh BeltBox(int k) => Get("BeltBox" + k, b =>
        {
            CarModel.Box(b, P(0, 0, 0.14f), new Vector3(0.46f, 0.26f, 0.28f), Olive); CarModel.Box(b, P(0, 0, 0.285f), new Vector3(0.40f, 0.20f, 0.01f), Black); CarModel.Box(b, P(0, 0.17f, 0.30f), new Vector3(0.46f, 0.03f, 0.26f), Mul(Olive, 0.85f));
            for (int i = 0; i < 12; i++) { float t = i / 11f; CarModel.Box(b, P(-0.15f + t * 0.55f, -0.05f - t * 0.1f, 0.30f + 0.08f * Mathf.Sin(t * 3.1f) - 0.27f * t * t), new Vector3(0.026f, 0.13f, 0.026f), G(188, 148, 62, 0.2f)); }
        });

        // titik bebas terdekat (petak lantai '.' tanpa benda) dari titik rancangan
        static Vector2 Free(Level lv, Vector2 p)
        {
            for (int r = 0; r <= 6; r++)
                for (int i = 0; i < (r == 0 ? 1 : 8 * r); i++)
                {
                    float a = r == 0 ? 0f : i * Mathf.PI * 2f / (8 * r);
                    var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 0.4f);
                    bool ok = true;
                    foreach (var d in new[] { Vector2.zero, new Vector2(0.3f, 0), new Vector2(-0.3f, 0), new Vector2(0, 0.3f), new Vector2(0, -0.3f) })
                    { var c = Level.Cell(q + d); if (lv.At(c.x, c.y) != '.') { ok = false; break; } }
                    if (ok) return q;
                }
            return p;
        }
    }

    // Sebelum Commander direkrut: begitu pemain berada di dalam pos, zombie menyerbu gerbang tanpa henti (selama apa pun ditunggu),
    // dengan irama terobosan & serangan balik dari Siege. Saat pemain masih di jalan tol hanya beberapa ekor yang mendekat.
    // Sesudah direkrut Level.TollRush yang mendatangkan zombie; di sini tinggal irama dan pembebasan zombie yang tersangkut.
    public class CampCrowd : MonoBehaviour
    {
        public Vector2 gate;
        public Vector2[] spawns;
        float spawnT = 2f, freeT;

        void Update()
        {
            var pl = Player.I; var lv = Level.I;
            if (!pl || !lv || spawns == null || Game.I == null || Game.I.State != GameState.Playing) return;
            Vector2 pp = pl.transform.position; if (!lv.massacre.Contains(pp) || pp.x > gate.x + 46f) { Siege.Rest(Time.deltaTime); return; }
            float dt = Time.deltaTime; Siege.Step(dt);
            freeT -= dt; if (freeT <= 0f) { freeT = 0.5f; Unstick(lv, pp); }
            if (lv.Apocalypse) return;
            spawnT -= dt; if (spawnT > 0f) return;
            bool home = pp.x < gate.x + 7f, push = Siege.Now == Siege.Beat.Break; // pemain sudah di balik karung pasir depan
            spawnT = home ? Random.Range(0.09f, 0.18f) : Random.Range(1.3f, 2.6f);
            if (!home)
            {
                int n = 0; foreach (var e in Enemy.Alive) if (e.lured && e.Active && ((Vector2)e.transform.position - gate).sqrMagnitude < 22f * 22f) n++;
                if (n < 7) for (int t = 0; t < 6; t++) if (Put(lv, spawns[Random.Range(0, spawns.Length)] + Random.insideUnitCircle, Random.value < 0.25f ? Balance.Runner : Balance.Walker, true, out var z)) { z.lured = true; if (Random.value < 0.35f) z.Rush(); break; }
                return;
            }
            int near = 0; foreach (var e in Enemy.Alive) if (e.Active && e.transform.position.x > gate.x - 18f && e.transform.position.x < gate.x + 34f) near++;
            for (int k = push ? 3 : 2; k > 0 && near < Balance.SiegeAlive + (push ? 26 : 0) && Enemy.ActiveCount < Balance.SiegeCap; k--)
            {
                if (!Away(lv, pp, 13f, 30f, out var p)) return;
                float r = Random.value; var d = r < 0.05f ? Balance.Tank : r < 0.12f ? Balance.Bloater : r < 0.22f ? Balance.Crawler : r < 0.62f ? Balance.Runner : Balance.Walker;
                if (Put(lv, p, d, false, out var z)) { near++; z.Frenzy(push ? 1.55f : 1.35f); Level.Assault(z); z.Activate(false); }
            }
        }

        static bool Put(Level lv, Vector2 p, EnemyDef d, bool emerge, out Enemy z)
        {
            z = null; var c = Level.Cell(p); if (lv.At(c.x, c.y) != '.') return false;
            z = Enemy.Spawn(d, p, emerge); return z;
        }

        // petak bebas di jalan tol di depan gerbang (u0..u1 dari gerbang) yang berada di luar layar pemain
        bool Away(Level lv, Vector2 pp, float u0, float u1, out Vector2 p)
        {
            for (int t = 0; t < 14; t++)
            {
                p = new Vector2(gate.x + Random.Range(u0, u1), Random.Range(lv.massacre.yMin + 1.2f, lv.massacre.yMax - 1.2f)); var c = Level.Cell(p);
                if (lv.At(c.x, c.y) == '.' && Hidden(p, pp)) return true;
            }
            p = default; return false;
        }
        static bool Hidden(Vector2 p, Vector2 pp) => Mathf.Abs(p.x - pp.x) > 15f || Mathf.Abs(p.y - pp.y) > 11f;

        // zombie yang tersangkut jauh di jalan tol memakan jatah jumlah zombie (dulu membuat serbuan tampak habis):
        // dipindahkan ke depan gerbang selama keduanya di luar layar
        void Unstick(Level lv, Vector2 pp)
        {
            int left = 6;
            for (int i = 0; i < Enemy.Alive.Count && left > 0; i++)
            {
                var e = Enemy.Alive[i]; if (!e || !e.Active || !e.Stalled || !e.horde) continue;
                if (e.Pos.x < gate.x + 13f || !lv.massacre.Contains(e.Pos) || !Hidden(e.Pos, pp) || !Away(lv, pp, 11f, 20f, out var p)) continue;
                e.Warp(p); left--;
            }
        }
    }

    // Tiang alarm pos: mati sampai serbuan kiamat (Level.Apocalypse), lalu dua sorot merah berputar menyapu tanah dan sirene meraung.
    public class SiegeAlarm : MonoBehaviour
    {
        UnityEngine.Rendering.Universal.Light2D a, b; SpriteRenderer bulb; float spin, sirenT, on;
        public static void Create(Transform root, Transform post)
        {
            var s = post.gameObject.AddComponent<SiegeAlarm>(); s.spin = Random.value * 360f; s.sirenT = Random.Range(0f, 6f);
            UnityEngine.Rendering.Universal.Light2D L()
            {
                var l = LightKit.Make("AlarmBeam", post, UnityEngine.Rendering.Universal.Light2D.LightType.Point); l.color = new Color(1f, 0.10f, 0.06f); l.pointLightOuterRadius = 11f; l.pointLightInnerRadius = 0.8f;
                l.pointLightOuterAngle = 58f; l.pointLightInnerAngle = 20f; l.falloffIntensity = 0.55f; l.intensity = 0f; return l;
            }
            s.a = L(); s.b = L(); s.bulb = Art.MakeSprite("AlarmBulb", post, Art.SoftGlow, Order.Tracer, Art.Additive); s.bulb.transform.position = post.position + Vector3.back * 2.68f; s.bulb.color = Color.clear;
        }
        void Update()
        {
            bool live = Level.I && Level.I.Apocalypse; on = Mathf.MoveTowards(on, live ? 1f : 0f, Time.deltaTime * 2f); a.enabled = b.enabled = bulb.enabled = on > 0f; if (on <= 0f) return;
            spin += Time.deltaTime * 250f; a.transform.rotation = Quaternion.Euler(0f, 0f, spin); b.transform.rotation = Quaternion.Euler(0f, 0f, spin + 180f); a.intensity = b.intensity = 1.25f * on;
            float k = 0.5f + 0.5f * Mathf.Abs(Mathf.Sin(spin * Mathf.Deg2Rad)); bulb.transform.rotation = View.Upright; bulb.transform.localScale = Vector3.one * (0.8f + 0.9f * k); bulb.color = new Color(1f, 0.16f, 0.1f, on * k);
            if (!live || Game.I == null || Game.I.State != GameState.Playing) return;
            sirenT -= Time.deltaTime; if (sirenT <= 0f) { sirenT = Random.Range(13f, 19f); AudioManager.I?.Play("sfx_ambush_alarm", 0.4f, 0.03f, transform.position, 0.85f); }
        }
    }

    // Warga sipil pengungsi: tanpa senjata, kegiatan sendiri-sendiri (duduk di dekat api unggun sambil makan/minum/menghangatkan
    // tangan, keluar-masuk tenda, mengangkut karung, mengobrol berdua), menoleh & melambai menyapa pemain yang lewat (satu
    // kalimat), dan lari panik menjauh bila ada zombie aktif di dekatnya, lalu kembali ke tempatnya setelah aman.
    public class Civilian : MonoBehaviour
    {
        public enum Act { Sit, Talk, Tent, Stand, Pace }
        static float nextTalk;
        internal static void ResetStatics() { nextTalk = 0f; }
        static readonly string[] Lines = {
            "WARGA: \"TERIMA KASIH SUDAH DATANG... HANGATKAN DIRIMU DULU.\"", "WARGA: \"SUP HANGAT INI YANG MEMBUAT KAMI BERTAHAN.\"", "WARGA: \"AKHIRNYA BISA MAKAN. KAMI DUA HARI KELAPARAN.\"",
            "WARGA: \"KAPAN HELIKOPTERNYA DATANG?\"", "WARGA: \"HATI-HATI, MEREKA MAKIN BANYAK DI JALAN TOL!\"", "WARGA: \"ANAKKU MASIH DI KOTA... TOLONG CARI DIA.\"",
            "WARGA: \"TENTARA BILANG KITA AMAN DI SINI.\"", "WARGA: \"AKU BANTU ANGKUT PERBEKALAN KE TENDA.\"",
            "WARGA: \"SUPNYA SEBENTAR LAGI MATANG, NAK.\"", "WARGA: \"DINGIN SEKALI MALAM INI...\"", "WARGA: \"KAMU DENGAR ITU? SUARANYA MAKIN DEKAT...\"",
            "WARGA: \"SEMOGA TUHAN MELINDUNGI KITA SEMUA.\"", "WARGA: \"KANTORKU, RUMAHKU... SEMUANYA HABIS.\"", "WARGA: \"DOKTER SEDANG MERAWAT SUAMIKU DI TENDA MEDIS.\"" };
        const float Feet = -0.45f;

        Act act; int id;
        SoldierRig rig; Collider2D col; SpriteRenderer shadow; UnityEngine.Rendering.Universal.Light2D glow;
        Vector2 home, focus, door, look = Vector2.right;
        SoldierPose.Gesture gesture, held; Sprite itemN, itemF;
        Civilian partner; bool speaker, hauler, seated;
        float t, waveV, greetT, panicT, phaseT, inside; int step; // keluar-masuk tenda
        bool greeted, ignored;

        public static Civilian Create(Transform parent, Vector2 pos, int look, Act act)
        {
            var go = new GameObject("Civilian " + look); go.transform.SetParent(parent, false); go.transform.position = pos;
            go.layer = Layers.Player;
            var c = go.AddComponent<Civilian>(); c.act = act; c.id = look; c.home = pos; c.t = Random.value * 5f;
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var cc = go.AddComponent<CircleCollider2D>(); cc.radius = 0.3f; c.col = cc;
            var sh = c.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, Feet, 0); sh.transform.localScale = new Vector3(0.66f, 0.3f, 1f);
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false); vis.localPosition = new Vector3(0, Feet, 0);
            c.rig = SoldierRig.Create(vis, SoldierLook.Civilians[look % SoldierLook.Civilians.Length], WeaponId.Pistol); c.rig.SoftTurn = true;
            Cop.Fill(go.transform); c.glow = go.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            c.rig.HideGun(true);
            return c;
        }

        // duduk di batang kayu menghadap api, dengan kegiatan utama g (diselingi menghangatkan tangan & mengobrol)
        public void Sit(Vector2 fire, SoldierPose.Gesture g)
        {
            focus = fire; gesture = g; seated = true; look = new Vector2(Mathf.Sign(fire.x - home.x), 0f);
            if (g == SoldierPose.Gesture.Bread) itemN = SoldierArt.Hand("prop_bread");
            else if (g == SoldierPose.Gesture.Cup) itemN = SoldierArt.Hand("prop_cup");
            else if (g == SoldierPose.Gesture.Bowl) { itemN = SoldierArt.Hand("prop_spoon"); itemF = SoldierArt.Hand("prop_bowl"); }
        }
        // keluar-masuk tenda lewat titik door; haul = mengangkut karung dari rumah (home) ke dalam tenda. wait = jeda awal di dalam
        public void Tent(Vector2 d, bool haul, float wait) { door = d; hauler = haul; if (haul) itemF = SoldierArt.Hand("prop_sack"); step = 0; phaseT = wait; inside = 1f; transform.position = d + Vector2.up * Deep; Veil(); }
        // berdiri di tempat mengerjakan sesuatu (memasak)
        public void Stand(Vector2 dir, SoldierPose.Gesture g, string item) { look = standDir = dir; gesture = g; itemN = item == null ? null : SoldierArt.Hand(item); }
        // mondar-mandir gelisah antara rumah dan b, berhenti menengok ke arah jalan tol di tiap ujung
        public void Pace(Vector2 b) { door = b; step = 0; phaseT = 2f; }
        Vector2 standDir = Vector2.right;
        public void Pair(Civilian p, bool talksFirst) { partner = p; speaker = talksFirst; look = ((Vector2)p.transform.position - home).normalized; }
        Vector2 Pos => transform.position;
        const float Deep = 1.7f; // sejauh ini masuk ke dalam tenda

        void Hold(SoldierPose.Gesture g, Sprite n, Sprite f) { rig.motion.pose.gesture = g; rig.Hold(n, f); held = g; }

        void Update()
        {
            if (Game.I == null || !rig) return;
            float dt = Time.deltaTime; t += dt; rig.talking = false;
            if (!ignored && Player.I) { ignored = true; foreach (var pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, pc); }
            if (Game.I.State != GameState.Playing) { rig.motion.sit = seated; Pose(dt, Vector2.zero); return; }
            var pl = Player.I;
            Vector2 vel = Vector2.zero;

            // panik: zombie aktif dekat -> bangkit, buang makanan, lari menjauh. Yang di dalam tenda bersembunyi diam.
            Enemy near = null; float nd = 7f * 7f;
            foreach (var e in Enemy.Alive) { if (!e.Active) continue; float d = ((Vector2)e.transform.position - Pos).sqrMagnitude; if (d < nd) { nd = d; near = e; } }
            if (inside > 0f) { if (near) { if (inside >= 1f) phaseT = Mathf.Max(phaseT, 3f); else if (step == 1) step = 5; } near = null; panicT = 0f; }
            if (near) panicT = 1.5f;
            if (panicT > 0f)
            {
                panicT -= dt; seated = rig.motion.sit = rig.motion.kneel = false; Hold(SoldierPose.Gesture.None, null, null);
                if (act == Act.Tent) step = 6;
                Vector2 away = near ? (Pos - (Vector2)near.transform.position).normalized : look;
                if (near && rig.motion.Low < 0.4f)
                {   // terhalang: coba menyerong di sepanjang penghalang
                    vel = Move(away, 3.7f, dt);
                    if (vel == Vector2.zero) vel = Move(Turn(away, 55f), 3.7f, dt);
                    if (vel == Vector2.zero) vel = Move(Turn(away, -55f), 3.7f, dt);
                }
                rig.talking = true; look = vel == Vector2.zero ? -away : vel.normalized; waveV = Mathf.MoveTowards(waveV, 0f, dt * 6f);
                Pose(dt, vel); return;
            }

            bool pNear = inside <= 0f && pl && !pl.Dead && ((Vector2)pl.transform.position - Pos).sqrMagnitude < 3.8f * 3.8f;
            if (pNear && !greeted)
            {
                greeted = true; greetT = 2.2f;
                if (Time.time > nextTalk) { nextTalk = Time.time + 6f; HUD.I?.Toast(Lines[id % Lines.Length], new Color(0.85f, 0.85f, 0.8f)); }
            }
            if (pl && ((Vector2)pl.transform.position - Pos).sqrMagnitude > 8f * 8f) greeted = false;

            bool back = act != Act.Tent && act != Act.Pace && (Pos - home).sqrMagnitude > 0.02f; // habis lari: kembali ke tempat semula
            if (greetT > 0f && !back)
            {   // menoleh & melambai ke pemain (yang duduk tetap duduk, yang memanggul karung cukup menoleh)
                greetT -= dt; rig.talking = true; if (!seated) look = ((Vector2)pl.transform.position - Pos).normalized;
                waveV = Mathf.MoveTowards(waveV, greetT > 0.6f && held != SoldierPose.Gesture.Carry && held != SoldierPose.Gesture.Bowl ? 1f : 0f, dt * 4f);
                Pose(dt, vel); return;
            }
            waveV = Mathf.MoveTowards(waveV, 0f, dt * 4f);
            if (back)
            {
                Hold(SoldierPose.Gesture.None, null, null); Vector2 to = home - Pos; float len = to.magnitude; look = to / len;
                if (rig.motion.Low < 0.2f) { if (len < 0.3f) transform.position = home; else { vel = Move(look, 1.5f, dt, len); if (vel == Vector2.zero) { vel = Move(Turn(look, 60f), 1.5f, dt); if (vel == Vector2.zero) vel = Move(Turn(look, -60f), 1.5f, dt); } } }
            }
            else if (act == Act.Sit) SitStep();
            else if (act == Act.Talk && partner)
            {   // mengobrol: menghadap teman; yang bicara menggerakkan kedua tangan, yang mendengar sesekali memeluk badan kedinginan
                look = ((Vector2)partner.transform.position - Pos).normalized;
                bool talking = (Mathf.Repeat(Time.time, 7f) < 3.5f) == speaker; // jam bersama: bergantian tepat
                rig.talking = talking;
                Hold(talking ? SoldierPose.Gesture.Talk : Mathf.Repeat(t + id * 3f, 12f) < 7f ? SoldierPose.Gesture.Cold : SoldierPose.Gesture.None, null, null);
            }
            else if (act == Act.Tent) vel = TentStep(dt);
            else if (act == Act.Stand) { look = standDir + new Vector2(0f, -0.2f); Hold(Mathf.Repeat(t, 17f) < 13.5f ? gesture : SoldierPose.Gesture.Cold, Mathf.Repeat(t, 17f) < 13.5f ? itemN : null, null); } // sesekali berhenti, kedinginan
            else if (act == Act.Pace)
            {
                Hold(SoldierPose.Gesture.Cold, null, null);
                if (phaseT > 0f) { phaseT -= dt; look = Mathf.Repeat(phaseT, 2.4f) > 1.1f ? new Vector2(1f, 0.1f) : new Vector2(-0.8f, -0.5f); rig.talking = phaseT < 0.8f; }
                else { vel = Walk(step == 0 ? door : home, 1.05f, dt, false); if (vel == Vector2.zero) { step = 1 - step; phaseT = Random.Range(1.6f, 4f); } }
            }
            Pose(dt, vel);
        }

        // Duduk: kegiatan utama, lalu sesekali menghangatkan tangan / bertumpu di lutut sambil mengobrol dengan sebelahnya.
        void SitStep()
        {
            seated = rig.motion.sit = true; look = new Vector2(Mathf.Sign(focus.x - Pos.x), -0.05f);
            if (rig.motion.Low < 0.9f) { Hold(SoldierPose.Gesture.None, null, null); return; }
            float c = Mathf.Repeat(t + id * 6f, 26f);
            if (c < 15f || gesture == SoldierPose.Gesture.Warm && c < 18f || gesture == SoldierPose.Gesture.Pray && c < 23f) { Hold(gesture, itemN, itemF); if (gesture == SoldierPose.Gesture.Pray) rig.talking = Mathf.Repeat(t, 3.2f) < 1.7f; }
            else if (c < 20f && gesture != SoldierPose.Gesture.Bowl) Hold(SoldierPose.Gesture.Warm, null, null);
            else if (gesture == SoldierPose.Gesture.Bowl) Hold(gesture, itemN, itemF);
            else { Hold(SoldierPose.Gesture.Rest, null, null); rig.talking = Mathf.Repeat(c, 3f) < 2f; look.y = 0.15f; } // mengobrol
            bool eat = held == SoldierPose.Gesture.Bread || held == SoldierPose.Gesture.Bowl;
            if (rig.AtMouth) chewT = 1.5f; else if (eat && chewT > 0f) { chewT -= Time.deltaTime; rig.talking = Mathf.Repeat(chewT, 0.5f) < 0.3f; } // mengunyah
        }
        float chewT;

        // Siklus tenda: 0 di dalam, 1 keluar, 2 berjalan ke luar, 3 berhenti di luar (menengok / mengambil karung), 4-5 kembali & masuk, 6 pulang setelah panik
        Vector2 TentStep(float dt)
        {
            var deep = door + Vector2.up * Deep; Vector2 vel = Vector2.zero; rig.motion.kneel = false;
            switch (step)
            {
                case 0: Hold(SoldierPose.Gesture.None, null, null); phaseT -= dt; look = new Vector2(0.4f, -1f); if (phaseT <= 0f) step = 1; break;
                case 1: vel = Walk(door, 1.1f, dt, true); if (vel == Vector2.zero) { step = 2; } break;
                case 2: Hold(hauler ? SoldierPose.Gesture.None : SoldierPose.Gesture.Cold, null, null); vel = Walk(home, hauler ? 1.6f : 1.2f, dt, false); if (vel == Vector2.zero) { step = 3; phaseT = hauler ? 2.2f : Random.Range(5f, 9f); } break;
                case 3:
                    phaseT -= dt;
                    if (hauler) { look = new Vector2(-1f, -0.2f); rig.motion.kneel = phaseT > 0.7f; if (phaseT < 1.2f) Hold(SoldierPose.Gesture.Carry, null, itemF); } // jongkok mengambil karung, lalu berdiri
                    else { Hold(Mathf.Repeat(t, 8f) < 5f ? SoldierPose.Gesture.Cold : SoldierPose.Gesture.None, null, null); look = Mathf.Repeat(phaseT, 5f) > 2.2f ? new Vector2(1f, -0.1f) : new Vector2(-0.8f, -0.6f); } // menengok ke gerbang, lalu ke pos
                    if (phaseT <= 0f) step = 4; break;
                case 4: if (rig.motion.Low > 0.2f) break; vel = Walk(door, hauler ? 1.15f : 1.3f, dt, false); if (vel == Vector2.zero) step = 5; break;
                case 5: vel = Walk(deep, 1.0f, dt, true); if (vel == Vector2.zero) { step = 0; phaseT = hauler ? Random.Range(3f, 5f) : Random.Range(5f, 10f); } break;
                default: Hold(SoldierPose.Gesture.None, null, null); vel = Walk(home, 1.5f, dt, false); if (vel == Vector2.zero) { step = 3; phaseT = 2.2f; } break;
            }
            if (step == 1 || step == 5 || step == 0) { inside = Mathf.Clamp01((Pos.y - door.y) / Deep); Veil(); } else if (inside > 0f) { inside = 0f; Veil(); }
            return vel;
        }
        // menuju p; 0 = sudah sampai. through = menembus dinding tenda (hanya di mulut tenda)
        Vector2 Walk(Vector2 p, float v, float dt, bool through)
        {
            Vector2 to = p - Pos; float len = to.magnitude; if (len < 0.06f) return Vector2.zero;
            var dir = look = to / len; Vector2 r;
            if (through) { transform.position = Pos + dir * Mathf.Min(len, v * dt); r = dir * v; }
            else { r = Move(dir, v, dt, len); if (r == Vector2.zero) { if (len < 0.8f) return Vector2.zero; r = Move(Turn(dir, 60f), v, dt); if (r == Vector2.zero) r = Move(Turn(dir, -60f), v, dt); if (r == Vector2.zero) r = dir * 0.01f; } }
            return r;
        }
        // makin dalam di tenda makin gelap lalu tidak terlihat; bayangan, cahaya & tabrakan ikut mati
        void Veil()
        {
            float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.97f, inside)); rig.Fade(a); rig.SetVisible(a > 0.01f);
            shadow.color = new Color(0f, 0f, 0f, 0.55f * a); if (glow) glow.intensity = 0.4f * a; bool solid = inside < 0.4f; if (solid && !col.enabled) ignored = false; col.enabled = solid; // tabrakan dengan pemain diabaikan lagi setelah dinyalakan
        }

        static Vector2 Turn(Vector2 d, float deg) { float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(d.x * c - d.y * s, d.x * s + d.y * c); }
        Vector2 Move(Vector2 dir, float v, float dt, float max = 99f)
        {
            var next = Pos + dir * Mathf.Min(max, v * dt);
            if (Physics2D.OverlapCircle(next + dir * 0.2f, 0.2f, Layers.MoveMask) || (next - home).sqrMagnitude > 9f * 9f) return Vector2.zero;
            transform.position = next; return dir * v;
        }

        float lookAng; bool faceLeft, lookInit;
        void Pose(float dt, Vector2 vel)
        {
            // menoleh dihaluskan + histeresis arah hadap (tidak berkedip kiri-kanan)
            float want = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg;
            if (!lookInit) { lookInit = true; lookAng = want; faceLeft = look.x < 0f; }
            lookAng = Mathf.MoveTowardsAngle(lookAng, want, (panicT > 0f ? 420f : 170f) * dt);
            var sd = new Vector2(Mathf.Cos(lookAng * Mathf.Deg2Rad), Mathf.Sin(lookAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.3f : sd.x < -0.3f) faceLeft = !faceLeft;
            rig.Face(faceLeft);
            bool hands = rig.motion.pose.gesture != SoldierPose.Gesture.None; rig.motion.aiming = hands; // tangan mengikuti kegiatan, bukan ayunan lengan
            rig.Tick(dt, Pos + sd * 5f + new Vector2(0f, hands ? -0.8f : 0f), vel, -1f, waveV);
        }
    }
}
