using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Baku tembak polisi di JALAN UTAMA (Mission 1, ruang R4, antara PERSIMPANGAN dan CORRIDOR A): 2 mobil polisi miring
    // menjadi barikade (celah di tengah untuk lewat), 4 polisi berlindung di baliknya menembaki zombie yang datang dari
    // timur, dan zombie itu menyerang polisi. Mulai saat pemain mendekat (masih di PERSIMPANGAN). Saat pemain masuk JALAN
    // UTAMA dan berjalan ke tengah, mulai adegan dramatis (PoliceLastStand.cs): tiga polisi gugur, satu selamat. Zombie adegan memburu polisi (Enemy.lured).
    public partial class PoliceStandoff : MonoBehaviour
    {
        public static PoliceStandoff I;
        internal static void ResetStatics() { I = null; Scene = false; }

        // posisi relatif terhadap sudut kiri-bawah lantai R4 (u ke timur, v ke utara)
        // mobil di depan (timur, menghadap zombie) & di belakang (barat), polisi berjaga di tengah di antara keduanya
        static readonly Vector3[] Cars = { new Vector3(26.0f, 17.4f, 172f), new Vector3(14.6f, 17.8f, 6f) }; // z = arah (derajat)
        static readonly Vector2[] Posts = { new Vector2(19.2f, 19.4f), new Vector2(21.6f, 18.6f), new Vector2(20.0f, 16.6f), new Vector2(22.2f, 15.9f) };
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Rifle, WeaponId.Shotgun, WeaponId.Smg };
        static readonly Vector2[] Spawns = { new Vector2(44f, 15.5f), new Vector2(45f, 17.5f), new Vector2(44f, 19.5f), new Vector2(38f, 25.5f), new Vector2(41f, 9f), new Vector2(36f, 28f) };
        const float StartDist = 42f, StopDist = 6f, BeatDist = 15f, Interval = 2.4f;
        const int Budget = 22, MaxLured = 5;

        readonly List<Collider2D> cars = new List<Collider2D>();
        readonly List<Vector2> spawns = new List<Vector2>();
        readonly List<Cop> cops = new List<Cop>();
        Vector2 center;
        bool started, stopped, thanked;
        public bool Beat { get; private set; } // sebelum adegan tank, polisi hanya menerima sebagian kecil damage
        int spawned;
        float spawnT;

        // Dipanggil CityBuilder.PlaceProps sebelum mobil/puing acak: menata mobil, menandai petaknya, mencatat area.
        internal static void Build(Level lv, Transform parent)
        {
            lv.standoff = default;
            if (lv.data == null || lv.data.id != 1) return;
            var room = lv.RoomById("R4"); if (room == null) return;
            Vector2 o = room.interior.min;
            var go = new GameObject("PoliceStandoff"); go.transform.SetParent(parent, false);
            var s = I = go.AddComponent<PoliceStandoff>();
            s.center = o + new Vector2(21.5f, 17.5f);
            lv.standoff = new Rect(o.x + 11f, o.y + 6f, 20f, 20f);
            foreach (var q in Cars)
            {
                Vector2 pos = o + (Vector2)q; float a = q.z * Mathf.Deg2Rad; var fwd = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                var car = CarModel.Create(go.transform, "PoliceCar", CarModel.Police, pos, q.z, false);
                CityBuilder.PoliceLights(car.transform, pos + fwd * CarModel.BarX, fwd);
                var c = car.GetComponent<Collider2D>(); if (c) s.cars.Add(c);
                Mark(lv, pos, fwd, CarModel.Size(CarModel.Police));
            }
            foreach (var p in Spawns) s.spawns.Add(o + p);
            for (int i = 0; i < Posts.Length; i++)
            {
                var c = Cop.Create(go.transform, o + Posts[i], SoldierLook.Police, Guns[i], Cop.Role.Police, "Police " + i);
                c.Shield = 0.3f; c.Floor = 40f; s.cops.Add(c); c.Watch(Vector2.right);
                Vector2 q = o + Posts[i]; c.Skirmish(1.9f, q, q + new Vector2(0.6f, 0.25f), q + new Vector2(-0.55f, -0.2f)); // bergeser pendek di balik mobil
            }
        }

        // petak di bawah mobil miring menjadi 'c' (padat), sama seperti mobil acak
        static void Mark(Level lv, Vector2 pos, Vector2 fwd, Vector3 size)
        {
            var side = new Vector2(-fwd.y, fwd.x); float hl = size.x * 0.5f - 0.2f, hw = size.y * 0.5f - 0.2f;
            for (int x = Mathf.FloorToInt(pos.x - 3f); x <= Mathf.CeilToInt(pos.x + 3f); x++)
                for (int y = Mathf.FloorToInt(pos.y - 3f); y <= Mathf.CeilToInt(pos.y + 3f); y++)
                {
                    var d = new Vector2(x + 0.5f, y + 0.5f) - pos;
                    if (Mathf.Abs(Vector2.Dot(d, fwd)) > hl || Mathf.Abs(Vector2.Dot(d, side)) > hw) continue;
                    if (x >= 0 && y >= 0 && x < lv.W && y < lv.H && lv.grid[x, y] == '.') lv.grid[x, y] = 'c';
                }
        }

        // mobil barikade tidak menghalangi pandangan & peluru polisi (menembak dari atas kap)
        public bool IsCar(Collider2D c) => cars.Contains(c);
        int AliveCops { get { int n = 0; foreach (var c in cops) if (c && c.Alive) n++; return n; } }

        void Update()
        {
            var pl = Player.I;
            if (Scene && camOn && pl) View.Bias = CamNow() - (Vector2)pl.transform.position; // juga saat dijeda: kamera tetap di adegan
            if (!pl || Game.I == null || Game.I.State != GameState.Playing) return;
            if (Scene) { SceneTick(); return; }
            float d = Vector2.Distance(pl.transform.position, center);
            if (!started) { if (d > StartDist) return; started = true; spawnT = 0f; for (int i = 0; i < 3; i++) Spawn(i == 0 ? Balance.Runner : Balance.Walker, true); }
            if (!Beat && d < BeatDist && !pl.Dead) { StartCoroutine(LastStand(pl)); return; }
            if (!stopped && (d < StopDist || spawned >= Budget || AliveCops == 0)) stopped = true;
            if (!stopped)
            {
                spawnT -= Time.deltaTime;
                if (spawnT <= 0f && Lured() < MaxLured) { spawnT = Interval * Random.Range(0.8f, 1.25f); Spawn(Random.value < 0.2f ? Balance.Runner : Balance.Walker, false); }
            }
            else if (!thanked && Beat && Lured() == 0 && AliveCops > 0 && d < 12f)
            {
                thanked = true;
                HUD.I?.Toast("POLISI: \"TERIMA KASIH... TIGA TEMANKU GUGUR. JALAN KE TIMUR SUDAH AMAN.\"", UIKit.Green);
            }
        }

        Enemy tankZ; Cop survivor;
        public Vector2 Center => center;

        public void OnCopDown(Cop c)
        {
            if (!Beat || Scene) return;
            int n = AliveCops;
            HUD.I?.Toast(n >= 3 ? "POLISI: \"AAARGH...!\"  -  \"DIA GUGUR! TEMBAK TERUS!\"" : n == 2 ? "POLISI: \"TIDAAAK! MUNDUR! MUNDUR!\"" : "POLISI: \"TOLONG! TINGGAL AKU SENDIRI!\"", UIKit.Red);
        }

        int Lured() { int n = 0; foreach (var e in Enemy.Alive) if (e.lured && e.Active && ((Vector2)e.transform.position - center).sqrMagnitude < 30f * 30f) n++; return n; }

        void Spawn(EnemyDef def, bool near)
        {
            for (int t = 0; t < 8; t++)
            {
                var p = spawns[Random.Range(0, spawns.Count)] + Random.insideUnitCircle * 1.2f;
                if (near) p = Vector2.Lerp(p, center, 0.45f);
                var c = Level.Cell(p);
                if (Level.I == null || Level.I.At(c.x, c.y) != '.') continue;
                var e = Enemy.Spawn(def, p, true);
                if (!e) return;
                e.lured = true; spawned++;
                return;
            }
        }
    }

    // Penembak NPC (polisi barikade, prajurit gerbang & penjaga pos militer): membidik & menembak zombie terdekat dalam
    // jangkauan; prajurit penjaga berpatroli bolak-balik / berjaga sambil menyapu senter, menyapa pemain yang lewat.
    // Polisi bisa gugur; prajurit tidak (hanya tersentak saat dipukul).
    public class Cop : MonoBehaviour
    {
        public enum Role { Police, Gate, Guard }
        public static readonly List<Cop> All = new List<Cop>();
        internal static void ResetStatics() { All.Clear(); near.Clear(); nearFrame = -1; hitBuf.Clear(); nextTalk = 0f; }
        public const float Radius = 0.32f;

        static float Dmg(WeaponId w) => w == WeaponId.Shotgun ? 6f : w == WeaponId.Pistol ? 11f : w == WeaponId.M60 ? 13f : w == WeaponId.Scar ? 10f : 8f;
        static float Rate(WeaponId w) => w == WeaponId.Shotgun ? 0.9f : w == WeaponId.Pistol ? 2.2f : w == WeaponId.M60 ? 10f : w == WeaponId.Scar ? 6.5f : 5.5f;
        static float Range(WeaponId w) => w == WeaponId.Shotgun ? 8f : w == WeaponId.Pistol ? 12f : w == WeaponId.M60 ? 19f : 15f;
        static float Spread(WeaponId w) => w == WeaponId.Shotgun ? 22f : w == WeaponId.Pistol ? 4f : 4.5f;
        static int Pellets(WeaponId w) => w == WeaponId.Shotgun ? 6 : 1;
        static int Mag(WeaponId w) => w == WeaponId.Shotgun ? 6 : w == WeaponId.Pistol ? 12 : w == WeaponId.M60 ? 100 : 30;
        static float Reload(WeaponId w) => w == WeaponId.Shotgun ? 2.6f : w == WeaponId.Pistol ? 1.4f : w == WeaponId.M60 ? 4.2f : 2.2f;
        const float Feet = -0.45f;
        static readonly List<RaycastHit2D> hitBuf = new List<RaycastHit2D>();
        static float nextTalk;
        static readonly string[] OfficerLines = { "POLISI: \"WARGA SIPIL AMAN BERSAMA KAMI.\"", "POLISI: \"BEBERAPA REKAN KAMI TERLUKA PARAH DI TENDA MEDIS.\"", "POLISI: \"REGUKU HABIS DI JALAN TOL... HATI-HATI.\"", "POLISI: \"TETAP DI BELAKANG GARIS, BIAR TENTARA YANG URUS DEPAN.\"" };
        static readonly string[] GuardLines = { "TENTARA: \"COMMANDER GAZZ ADA DI GERBANG DEPAN.\"", "TENTARA: \"JAGA WARGA SIPIL, KITA TAHAN GARIS INI!\"", "TENTARA: \"AMUNISI ADA DI DEPAN TRUK, AMBIL SECUKUPNYA.\"", "TENTARA: \"SELAMAT DATANG DI POS. TETAP WASPADA!\"" };

        // penembak M60: menyapa, dan membagi sabuk peluru ke pemain yang membawa M60
        static readonly string[] HeavyLines = { "PENEMBAK M60: \"GERBANG INI TIDAK AKAN JATUH SELAMA AKU DI SINI!\"", "PENEMBAK M60: \"JANGAN SENTUH PAGARNYA, LISTRIKNYA MENYALA!\"", "PENEMBAK M60: \"BIAR MEREKA DATANG. PELURUKU MASIH BANYAK!\"", "PENEMBAK M60: \"BAWA M60 JUGA? MENDEKATLAH, KUBAGI PELURU!\"" };
        const int HeavyGift = 60; const float HeavyGiftEvery = 45f; float giftT;

        public Role role;
        public bool Alive => hp > 0f;
        public Vector2 Pos => transform.position;
        public float Shield = 1f; // pengali damage yang diterima
        public float Power = 1f;  // pengali damage tembakan
        public float Floor;       // hp tidak turun di bawah ini (polisi bertahan sampai adegan tank)
        WeaponId gun;
        int shots, line, burst = 20; // burst = sisa peluru dalam satu berondongan M60
        float hp = 110f, cd, scanT, reloadT, aimedT, sway, waveV, greetT, pauseT;
        Vector2 aimDir = Vector2.right, aimPoint, post, patrolA, patrolB, watch = Vector2.right;
        bool patrol, toB = true, greeted;
        Enemy target;
        SoldierRig rig;
        Light2D torch;
        Collider2D col;

        public static Cop Create(Transform parent, Vector2 pos, SoldierLook look, WeaponId gun, Role role, string name)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
            go.layer = Layers.Player;
            var c = go.AddComponent<Cop>(); c.gun = gun; c.role = role; c.post = pos; c.cd = Random.value; c.sway = Random.value * 10f; c.line = All.Count;
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var cc = go.AddComponent<CircleCollider2D>(); cc.radius = Radius; c.col = cc;
            var sh = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, Feet, 0); sh.transform.localScale = new Vector3(0.7f, 0.32f, 1f);
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false); vis.localPosition = new Vector3(0, Feet, 0);
            c.rig = SoldierRig.Create(vis, look, gun); c.rig.SoftTurn = true; c.rig.Enable3D();
            Fill(go.transform);
            var t = c.torch = LightKit.Make("NpcTorch", go.transform, Light2D.LightType.Point);
            t.pointLightOuterRadius = 6f; t.pointLightInnerRadius = 0.5f; t.pointLightOuterAngle = 58f; t.pointLightInnerAngle = 18f;
            t.color = new Color(1f, 0.95f, 0.82f); t.falloffIntensity = 0.65f; t.intensity = role == Role.Police ? 0.75f : 0.6f;
            All.Add(c);
            return c;
        }

        // cahaya pengisi hangat di badan (sama seperti survivor), supaya tokoh terbaca jelas di malam hari
        public static void Fill(Transform t)
        {
            var l = LightKit.Make("NpcGlow", t, Light2D.LightType.Point);
            l.color = new Color(1f, 0.85f, 0.6f); l.pointLightOuterRadius = 1.7f; l.intensity = 0.4f; l.falloffIntensity = 0.7f;
        }

        // arah awasan saat tidak ada sasaran; patroli bolak-balik antara a dan b (berhenti sebentar di ujung, menengok)
        public void Watch(Vector2 dir) { watch = dir.normalized; aimDir = watch; }
        public void Patrol(Vector2 a, Vector2 b) { patrol = true; patrolA = a; patrolB = b; post = a; transform.position = a; }

        // Baku tembak bergerak: selama ada zombie, berlari antar titik lindung sambil menembak, jongkok menembak / mengisi
        // peluru di tiap titik, lalu kembali ke titik pertama (pos) setelah aman.
        Vector2[] spots; float spotV, holdT, alertT, lowT; int spot, goal = -1; Vector2 runVel;
        public void Skirmish(float speed, params Vector2[] pts) { spots = pts; spotV = speed; holdT = Random.Range(0.4f, 3f); }

        Vector2 SkirmishStep(float dt)
        {
            alertT -= dt; if (target) alertT = 5f;
            bool calm = alertT <= 0f;
            if (goal < 0)
            {
                holdT -= dt;
                if (calm ? spot == 0 : holdT > 0f || reloadT > 0f) return Vector2.zero;
                int n = calm ? 0 : (spot + Random.Range(1, spots.Length)) % spots.Length;
                Vector2 way = spots[n] - Pos; float far = way.magnitude;
                if (far < 0.1f) { spot = n; holdT = 1f; return Vector2.zero; }
                bool taken = false; foreach (var c in All) if (c && c != this && c.Alive && (c.Pos - spots[n]).sqrMagnitude < 0.7f * 0.7f) { taken = true; break; }
                if (taken || Physics2D.CircleCast(Pos, 0.24f, way / far, far, Layers.MoveMask)) { holdT = 0.6f; if (calm && !taken) spot = 0; return Vector2.zero; }
                goal = n; lowT = 0f;
            }
            if (rig.motion.Low > 0.3f) return Vector2.zero; // berdiri dulu dari jongkok
            Vector2 to = spots[goal] - Pos; float len = to.magnitude, v = calm ? 1.5f : spotV;
            if (len < 0.08f) { spot = goal; goal = -1; holdT = Random.Range(2.2f, 4.6f); lowT = !calm && Random.value < 0.65f ? holdT - 0.2f : 0f; return Vector2.zero; }
            transform.position = Pos + to / len * Mathf.Min(len, v * dt);
            return to / len * v;
        }

        // ---- terpukul mundur: selama zombie menumpuk di depannya, prajurit berjalan mundur ke titik berikutnya sambil terus menembak;
        // setelah depannya bersih ia maju lagi satu titik demi satu titik sampai posnya. fallAt -1 = di garis depan (Skirmish)
        Vector2[] fall; int fallAt = -1, fallTo = -1, crowd; float feelT, clearT, closest = 99f;
        public void FallBack(params Vector2[] pts) { fall = pts; }
        bool Falling => fall != null && (fallAt >= 0 || fallTo >= 0);
        void Feel(float dt)
        {
            clearT += dt; feelT -= dt; if (feelT > 0f) return; feelT = Random.Range(0.14f, 0.22f);
            crowd = 0; float m = 99f * 99f; Vector2 p = Pos;
            foreach (var e in Enemy.Alive) { if (!e || !e.Active) continue; float d = (e.At - p).sqrMagnitude; if (d < 3.4f * 3.4f) crowd++; if (d < m) m = d; }
            closest = Mathf.Sqrt(m); if (crowd >= 2 || closest < 1.6f || Siege.Opening && closest < 6f) clearT = 0f;
            if (fallTo != fallAt) return;
            if (clearT <= 0f && fallAt < fall.Length - 1 && (crowd >= 3 || closest < 1.5f || Siege.Opening && closest < 5f)) { fallTo = fallAt + 1; Siege.FellBack(); }
            else if (fallAt >= 0 && closest > 3.5f && clearT > (Siege.Now == Siege.Beat.Counter ? 0.5f : 2.6f)) fallTo = fallAt - 1;
        }
        Vector2 FallStep(float dt)
        {
            if (fallTo == fallAt) return Vector2.zero;
            if (rig.motion.Low > 0.3f) return Vector2.zero; // berdiri dulu dari jongkok
            bool back = fallTo > fallAt; Vector2 to = (fallTo < 0 ? spots[0] : fall[fallTo]) - Pos; float len = to.magnitude;
            if (len < 0.08f) { fallAt = fallTo; if (fallAt < 0) { spot = 0; goal = -1; holdT = Random.Range(1f, 2.5f); } return Vector2.zero; }
            float v = back ? closest < 1.6f ? 2.6f : 2.1f : 1.9f; // mundur menghadap musuh; lebih cepat kalau sudah dijangkau cakar
            transform.position = Pos + to / len * Mathf.Min(len, v * dt); return to / len * v;
        }

        // ---- adegan dramatis (PoliceLastStand.cs): gerak diatur adegan, kebal sampai gilirannya gugur
        bool drama, cower, going; float struggleT, spurtT, goV, flyT; Vector2 goAt, flyV, hold;
        public void BeginDrama() { drama = true; goal = -1; Shield = 0f; Floor = 1f; Power = 0.4f; reloadT = 0f; greetT = 0f; hold = Pos; }
        public void EndDrama() { drama = cower = going = false; struggleT = 0f; Power = 1f; post = Pos; if (spots != null) { spots = new[] { post, post + new Vector2(0.5f, 0.2f), post + new Vector2(-0.45f, -0.15f) }; spot = 0; goal = -1; } }
        public void Struggle(float t) { struggleT = t; going = false; hold = Pos; AudioManager.I?.Play("sfx_player_hurt", 0.8f, 0.1f, Pos); }
        public void RunTo(Vector2 p, float v) { goAt = p; goV = v; going = true; cower = false; }
        public void Cower(bool on) { cower = on; going = false; hold = Pos; }
        public void Fall(Vector2 from) { if (!Alive) return; struggleT = 0f; going = false; Shield = 1f; Floor = 0f; hp = 1f; Hit(99f, from); }
        public void Throw(Vector2 v) { flyV = v; flyT = 0f; Fall(Pos - v); FX.I?.Dust(Pos); }

        // terpental: melayang melengkung lalu terseret; tertahan mobil / tembok
        void Fly(float dt)
        {
            if (flyV == Vector2.zero) return;
            flyT += dt; var next = Pos + flyV * dt;
            if (Physics2D.OverlapCircle(next, 0.25f, Layers.MoveMask)) { flyV = Vector2.zero; CameraRig.I?.Shake(0.1f, 0.2f); AudioManager.I?.Play("sfx_body_fall", 0.9f, 0.1f, Pos); }
            else transform.position = next;
            bool air = flyT < 0.5f; float h = air ? Mathf.Sin(flyT / 0.5f * Mathf.PI) * 0.75f : 0f;
            rig.transform.localPosition = new Vector3(0f, 0f, -h); // tampilan 3D: "atas" = -z
            if (!air) { flyV *= Mathf.Exp(-7f * dt); spurtT -= dt; if (spurtT <= 0f) { spurtT = 0.07f; FX.I?.BloodSplat(Pos, false, 0.8f); } if (flyV.sqrMagnitude < 0.05f) flyV = Vector2.zero; }
            if (flyV == Vector2.zero) rig.transform.localPosition = Vector3.zero;
        }

        void DramaStep(float dt)
        {
            scanT -= dt; if (scanT <= 0f) { scanT = 0.1f; Acquire(); }
            if (target && !target.Active) target = null;
            cd -= dt; waveV = 0f; greetT = 0f; alertT = 5f; Vector2 vel = Vector2.zero;
            if (going && rig.motion.Low < 0.35f)
            {
                var to = goAt - Pos; float len = to.magnitude; var next = Pos + (len > 0.01f ? to / len : Vector2.zero) * Mathf.Min(len, goV * dt);
                if (len < 0.06f || Physics2D.OverlapCircle(next, 0.24f, Layers.MoveMask)) { going = false; hold = Pos; }
                else { transform.position = hold = next; vel = to / len * goV; }
            }
            runVel = vel;
            bool grabbed = struggleT > 0f;
            if (grabbed)
            {   // dikeroyok: meronta, tersentak & berdarah, makin lama makin berlutut
                struggleT -= dt; spurtT -= dt; transform.position = hold + Random.insideUnitCircle * 0.035f;
                if (spurtT <= 0f) { spurtT = Random.Range(0.16f, 0.3f); rig.motion.Hurt(); FX.I?.BloodHit(Pos + new Vector2(0f, 0.15f), Random.insideUnitCircle.normalized); if (Random.value < 0.5f) AudioManager.I?.Play("sfx_hit_flesh", 0.6f, 0.12f, Pos); }
            }
            else if (!going) transform.position = hold + (cower ? Random.insideUnitCircle * 0.012f : Vector2.zero); // gemetar ketakutan
            rig.motion.kneel = !going && (grabbed || cower);
            if (target)
            {
                aimPoint = (Vector2)target.transform.position + new Vector2(0f, 0.3f); var d = aimPoint - rig.GunPivot; if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
                bool lined = Mathf.Abs(Mathf.DeltaAngle(aimAng, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg)) < (grabbed ? 40f : 14f);
                if (cd <= 0f && lined) { Fire(); cd = 1f / Rate(gun) * (cower ? Random.Range(2.5f, 5f) : Random.Range(0.8f, 1.2f)); }
            }
            else
            {   // tidak ada yang mendekat: menengok panik ke kiri-kanan
                sway += dt; float a = Mathf.Sin(sway * 1.9f) * 1.1f + (Mathf.Repeat(sway, 3.4f) > 2f ? Mathf.PI : 0f); aimDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); aimPoint = Pos + aimDir * 5f;
            }
            Pose(dt, vel, true);
        }

        public void Hit(float dmg, Vector2 from)
        {
            if (!Alive) return;
            rig.Flash();
            FX.I?.BloodHit(Pos, (Pos - from).normalized);
            if (role != Role.Police) return; // prajurit pos: berlapis rompi & tidak gugur
            hp = Mathf.Max(hp - dmg * Shield, Floor);
            if (hp > 0f) return;
            rig.Die(); col.enabled = false; torch.enabled = false; target = null;
            FX.I?.BloodSplat(Pos, true); FX.I?.BloodSplat(Pos + Random.insideUnitCircle * 0.6f, true);
            AudioManager.I?.Play("sfx_gore_splat", 0.8f, 0.1f, Pos);
            CameraRig.I?.Shake(0.1f, 0.25f);
            PoliceStandoff.I?.OnCopDown(this);
        }

        bool ignoredPlayer;
        void Update()
        {
            if (Game.I == null) return;
            if (!Alive) { Fly(Time.deltaTime); return; }
            float dt = Time.deltaTime;
            if (!ignoredPlayer && Player.I) { ignoredPlayer = true; foreach (var pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, pc); }
            if (Game.I.State != GameState.Playing) { Pose(dt, Vector2.zero, false); return; }
            if (drama) { DramaStep(dt); return; }
            scanT -= dt;
            if (scanT <= 0f) { scanT = 0.15f; Acquire(); }
            if (target && !target.Active) target = null;
            cd -= dt; reloadT -= dt;
            Vector2 vel = Vector2.zero;
            var pl = Player.I;
            bool heavy = gun == WeaponId.M60; giftT -= dt; rig.motion.brace = heavy && target && cd < 0.3f && reloadT <= 0f ? 1f : 0f;
            if (heavy && giftT <= 0f && pl && !pl.Dead && ((Vector2)pl.transform.position - Pos).sqrMagnitude < 1.7f * 1.7f && Game.I.run.Owns(WeaponId.M60) && !pl.Full(WeaponId.M60))
            { giftT = HeavyGiftEvery; pl.AddSupply(WeaponId.M60, HeavyGift); AudioManager.I?.Play("sfx_reload_m60", 0.5f, 0.05f, Pos); HUD.I?.Toast("PENEMBAK M60: \"INI, SABUK PELURU UNTUKMU!\"", UIKit.Amber); }
            if (fall != null) Feel(dt);
            if (Falling) { goal = -1; greetT = 0f; vel = FallStep(dt); }
            else if (spots != null && greetT <= 0f) vel = SkirmishStep(dt);
            runVel = vel; lowT -= dt;
            // lari menjauhi sasaran: senjata diturunkan & menghadap arah lari; selain itu menembak sambil berlari
            bool sprint = target && !Falling && vel.sqrMagnitude > 4f && Vector2.Dot(vel.normalized, ((Vector2)target.transform.position - Pos).normalized) < -0.25f;
            rig.motion.kneel = vel == Vector2.zero && goal < 0 && !(Falling && closest < 4f) && waveV < 0.1f && (reloadT > 0.35f || target && lowT > 0f || !target && !patrol && greetT <= 0f && alertT <= 0f && role != Role.Police && Mathf.Repeat(sway + line * 7f, 24f) > 15f);
            if (sprint) { aimDir = vel.normalized; aimPoint = Pos + aimDir * 6f; aimedT = 0f; waveV = 0f; }
            else if (target)
            {
                Vector2 tp = (Vector2)target.transform.position + new Vector2(0f, 0.3f);
                var d = tp - rig.GunPivot; if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
                aimPoint = tp; aimedT += dt; waveV = 0f;
                bool lined = Mathf.Abs(Mathf.DeltaAngle(aimAng, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg)) < 10f; // laras sudah mengarah
                if (cd <= 0f && reloadT <= 0f && aimedT > 0.2f && lined)
                {
                    Fire(); cd = 1f / Rate(gun) * Random.Range(0.85f, 1.3f);
                    if (gun == WeaponId.M60)
                    {   // berondongan panjang lalu jeda sejenak; laras panas berasap
                        if (--burst <= 0) { burst = Random.Range(14, 30); cd = Random.Range(0.35f, 0.75f); FX.I.Puff3(rig.Muzzle3, 0.6f, new Color(0.7f, 0.7f, 0.7f, 0.4f)); }
                    }
                    if (++shots >= Mag(gun)) { shots = 0; reloadT = Reload(gun); AudioManager.I?.Play("sfx_reload_" + Balance.Weapons[(int)gun].key, 0.35f, 0.05f, Pos); }
                }
            }
            else
            {
                aimedT = 0f; sway += dt;
                bool near = pl && !pl.Dead && (role == Role.Guard || heavy) && ((Vector2)pl.transform.position - Pos).sqrMagnitude < 4.5f * 4.5f;
                if (near && !greeted)
                {   // menyapa pemain: menoleh, melambai, satu kalimat (bergiliran, tidak beruntun)
                    greeted = true; greetT = 1.6f;
                    if (Time.time > nextTalk) { nextTalk = Time.time + 7f; HUD.I?.Toast(heavy ? HeavyLines[line % HeavyLines.Length] : rig.look.text ? OfficerLines[line % OfficerLines.Length] : GuardLines[line % GuardLines.Length], UIKit.Amber); }
                }
                if (!near && pl && ((Vector2)pl.transform.position - Pos).sqrMagnitude > 9f * 9f) greeted = false;
                if (greetT > 0f)
                {
                    greetT -= dt; waveV = Mathf.MoveTowards(waveV, 1f, dt * 4f);
                    var tp = (Vector2)pl.transform.position; aimDir = (tp - Pos).normalized; aimPoint = tp;
                }
                else
                {
                    waveV = Mathf.MoveTowards(waveV, 0f, dt * 4f);
                    if (patrol) vel = PatrolStep(dt);
                    if (vel == Vector2.zero && alertT > 0f) aimDir = watch; // baru saja aman: tetap siaga ke arah ancaman
                    else if (vel == Vector2.zero)
                    {   // berjaga: menyapu senter kiri-kanan di sekitar arah awasan, sesekali menengok ke belakang
                        float baseA = Mathf.Atan2(watch.y, watch.x);
                        bool back = role == Role.Guard && Mathf.Repeat(sway + line * 3f, 16f) > 14f; // penjaga sesekali menengok ke belakang (berputar pelan)
                        float a = baseA + Mathf.Sin(sway * 0.45f) * 26f * Mathf.Deg2Rad + (back ? Mathf.PI : 0f);
                        aimDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    }
                    else aimDir = vel.normalized;
                    aimPoint = Pos + aimDir * 6f;
                }
            }
            if (spots != null) post = Pos; else if (!patrol || target) transform.position = post;
            // siaga: senjata terangkat di bahu saat diam berjaga (lebih gagah), diturunkan saat berjalan / melambai
            Pose(dt, vel, !sprint && (target || (vel == Vector2.zero && waveV < 0.3f)));
        }

        // jalan pelan ke ujung patroli, berhenti 2-4 dtk sambil mengawasi, lalu kembali; halangan = putar balik
        Vector2 PatrolStep(float dt)
        {
            if (pauseT > 0f) { pauseT -= dt; return Vector2.zero; }
            Vector2 to = (toB ? patrolB : patrolA) - Pos; float len = to.magnitude;
            if (len < 0.15f) { toB = !toB; pauseT = Random.Range(2f, 4f); watch = Random.value < 0.5f ? Vector2.right : new Vector2(toB ? -1f : 1f, 0.3f); return Vector2.zero; }
            var dir = to / len; float v = 1.5f;
            var next = Pos + dir * Mathf.Min(len, v * dt);
            if (Physics2D.OverlapCircle(next + dir * 0.2f, 0.22f, Layers.MoveMask)) { toB = !toB; pauseT = 1f; return Vector2.zero; }
            transform.position = next; post = next;
            return dir * v;
        }

        // Arah bidik dihaluskan (berputar dengan kecepatan terbatas) & arah hadap memakai histeresis: tidak lagi
        // menembak ke depan lalu "melompat" ke samping saat sasaran lewat di atas/bawah tokoh.
        float aimAng; bool faceLeft, aimInit;
        void Pose(float dt, Vector2 vel, bool aiming)
        {
            float want = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            if (!aimInit) { aimInit = true; aimAng = want; faceLeft = aimDir.x < 0f; }
            aimAng = Mathf.MoveTowardsAngle(aimAng, want, (target ? 420f : 140f) * dt);
            var sd = new Vector2(Mathf.Cos(aimAng * Mathf.Deg2Rad), Mathf.Sin(aimAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.3f : sd.x < -0.3f) faceLeft = !faceLeft;
            rig.Face(faceLeft);
            rig.motion.aiming = aiming;
            rig.talking = greetT > 0f || struggleT > 0f || going || cower && Mathf.Repeat(Time.time, 1.1f) < 0.7f || target && Mathf.Repeat(Time.time + line * 1.7f, 5f) < 1.3f; // menyapa / berteriak saat baku tembak
            float dist = Mathf.Max(2f, (aimPoint - Pos).magnitude);
            rig.Tick(dt, Pos + sd * dist, vel, reloadT > 0f ? 1f - reloadT / Reload(gun) : -1f, waveV);
            if (!torch) return;
            torch.transform.position = rig.LampPoint;
            torch.transform.rotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(torch.transform.eulerAngles.z, aimAng - 90f, 1f - Mathf.Exp(-10f * dt)));
            rig.BeamSide = Mathf.Clamp01((Mathf.Abs(sd.x) - 0.2f) / 0.3f);
            rig.Lamp(0.7f, 1.2f);
        }

        // garis pandang: hanya tembok yang menghalangi (mobil barikade dilewati)
        static readonly RaycastHit2D[] los = new RaycastHit2D[8];
        static bool Clear(Vector2 a, Vector2 b)
        {
            var d = b - a; float len = d.magnitude; if (len < 0.01f) return true;
            int n = Physics2D.RaycastNonAlloc(a, d / len, los, len, Layers.WallMask);
            for (int i = 0; i < n; i++) if (!(PoliceStandoff.I && PoliceStandoff.I.IsCar(los[i].collider))) return false;
            return true;
        }

        void Acquire()
        {
            float best = Range(gun); Enemy bt = null; Vector2 p = Pos;
            foreach (var e in Enemy.Alive)
            {
                if (!e.Active) continue;
                float d = Vector2.Distance(e.At, p);
                if (d >= best || !Clear(p, e.At)) continue;
                best = d; bt = e;
            }
            if (bt != target) aimedT = 0f;
            target = bt;
        }

        // polisi/prajurit hidup terdekat dalam jarak maks (sasaran zombie adegan)
        public static Cop Nearest(Vector2 pos, float max)
        {
            // ratusan zombie bertanya berkali-kali tiap frame: posisi semua tentara disalin sekali per frame
            int fr = Time.frameCount; if (nearFrame != fr) { nearFrame = fr; near.Clear(); foreach (var c in All) if (c && c.Alive) near.Add((c, c.Pos)); }
            Cop best = null; float bd = max * max;
            for (int i = 0; i < near.Count; i++) { var (c, p) = near[i]; if (!c.Alive) continue; float d = (p - pos).sqrMagnitude; if (d < bd) { bd = d; best = c; } }
            return best ? best : null;
        }
        static readonly List<(Cop c, Vector2 p)> near = new List<(Cop c, Vector2 p)>(); static int nearFrame = -1;

        void Fire()
        {
            var w = Balance.Weapons[(int)gun];
            rig.motion.Raise(); Pose(0f, runVel, true);
            Vector2 tip = rig.Muzzle, pos = Pos;
            float baseAng = aimAng, sp = Spread(gun) * (runVel.sqrMagnitude > 4f ? 1.5f : 1f), rg = Range(gun); // searah laras yang terlihat
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true };
            int n = Pellets(gun);
            for (int k = 0; k < n; k++)
            {
                float a = n > 1 ? baseAng + Mathf.Lerp(-sp / 2f, sp / 2f, k / (float)(n - 1)) + Random.Range(-2f, 2f) : baseAng + Random.Range(-sp, sp);
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                hitBuf.Clear();
                Physics2D.Raycast(tip, dir, filter, hitBuf, rg);
                hitBuf.Sort((x, y) => x.distance.CompareTo(y.distance));
                Vector2 end = tip + dir * rg; IDamageable last = null; int through = 0;
                foreach (var hit in hitBuf)
                {
                    if (PoliceStandoff.I && PoliceStandoff.I.IsCar(hit.collider)) continue;
                    var dmg = hit.collider.GetComponentInParent<IDamageable>();
                    if (dmg is Player) continue;
                    if (dmg is Enemy || dmg is Boss)
                    {   // M60 menembus dua badan
                        if (dmg == last) continue; last = dmg; dmg.TakeDamage(new DamageInfo { amount = (role == Role.Police ? Dmg(gun) : Siege.Ally(dmg as Enemy, Dmg(gun))) * Power, from = pos, dir = dir, knock = role == Role.Police ? w.knock : w.knock * Siege.Knock });
                        if (++through < (gun == WeaponId.M60 ? 2 : 1)) continue; end = hit.point; break;
                    }
                    if (hit.collider.isTrigger) continue;
                    end = hit.point; FX.I.Dust(hit.point - dir * 0.05f); break;
                }
                FX.I.Line(tip, end, w.tracer, n > 1 ? 0.6f / 16f : 1f / 16f, n > 1 ? 0.05f : 0.06f);
            }
            rig.Shoot();
            if (gun != WeaponId.Shotgun) FX.I.EjectShell(rig.Ejector, aimDir, w.shellKind);
            FX.I.LightFlash(tip, new Color(1f, 0.85f, 0.5f), 2.4f, 1.1f, w.lightTime);
            AudioManager.I.Play(AudioManager.I.Clip("sfx_" + w.key + "_fire") ? "sfx_" + w.key + "_fire" : "sfx_" + w.Fx + "_fire", 0.45f, 0.08f, tip);
        }

        void OnDestroy() { All.Remove(this); }
    }
}
