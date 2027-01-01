using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Survivor yang diselamatkan (Mission 1, karakter 'H' di peta). Tidak bisa mati, mengikuti pemain
    // dalam formasi, dan menembak zombie/boss terdekat yang terlihat.
    // 0 = pistol, 1 = shotgun, 2 = AR (rifle), 3 = sniper. 4 = prajurit M60 (karakter 'J'): sendirian menjaga pos di ujung zona
    // pembantaian, menembaki zombie dari balik karung pasir, lalu ikut begitu pemain sampai di posnya.
    public class Survivor : MonoBehaviour
    {
        public static readonly List<Survivor> All = new List<Survivor>();
        public static bool Rescued;
        internal static void ResetStatics() { All.Clear(); Rescued = false; hitBuf.Clear(); TruckDoor = null; }
        public static void ResetAll() { All.Clear(); Rescued = false; TruckDoor = null; }
        // cutscene penyelamatan chapter 2 (StreetWorld.Rescue): regu rumah sakit berlari bergiliran ke bak truk militer lalu naik
        public static Vector2? TruckDoor;
        public bool Squad => hosp;   // anggota regu lantai 4 rumah sakit (polisi / warga)
        public int Slot => slotIx;

        public static readonly string[] Names = { "RAKA", "DIMAS", "YOGA", "BAYU", "COMMANDER GAZZ" };
        public const int Sergeant = 4;
        const float TorchReach = 8.5f; // jangkauan senter Commander
        static readonly WeaponId[] Guns = { WeaponId.Pistol, WeaponId.Shotgun, WeaponId.Rifle, WeaponId.Sniper, WeaponId.M60 };
        // damage, tembakan/detik, jangkauan, pellet, sebaran (derajat), tembus
        static readonly float[] Dmg = { 16f, 9f, 11f, 130f, 15f };
        static readonly float[] Rate = { 2.6f, 1.1f, 7.5f, 0.65f, 9f };
        static readonly float[] Range = { 12f, 7.5f, 15f, 22f, 19f };
        static readonly int[] Pellets = { 1, 7, 1, 1, 1 };
        static readonly float[] Spread = { 3f, 22f, 4f, 0.5f, 5f };
        static readonly int[] Pierce = { 1, 1, 1, 4, 2 };
        static readonly Vector2[] Slots = { new Vector2(-1.3f, -0.9f), new Vector2(1.3f, -0.9f), new Vector2(-1.9f, 0.7f), new Vector2(1.9f, 0.7f), new Vector2(0f, -1.8f) };

        public int kind;
        public bool following;
        // regu lantai 4 rumah sakit (chapter 2): 4 polisi + 2 warga sipil bertahan di LORONG DARURAT; polisi sudah menembak
        // sebelum diajak, setelah bergabung semua ikut pemain turun ke lantai 3. Warga sipil tanpa senjata, tidak menembak.
        bool hosp, civ; int slotIx = -1;
        static readonly Vector2[] HospSlots = { new Vector2(-1.3f, -0.9f), new Vector2(1.3f, -0.9f), new Vector2(-1.9f, 0.7f), new Vector2(1.9f, 0.7f), new Vector2(-0.6f, -2.0f), new Vector2(0.7f, -2.2f) };
        Vector2 SlotPos => slotIx >= 0 ? HospSlots[slotIx] : Slots[kind];
        public static Survivor CreateSquad(Transform parent, Vector2 pos, int slot, SoldierLook look, WeaponId gun, bool civilian, bool joined)
        {
            var s = Create(parent, pos, gun == WeaponId.Shotgun ? 1 : 0, look);
            s.hosp = true; s.civ = civilian; s.slotIx = slot; s.name = civilian ? "Warga " + slot : "Polisi " + slot;
            s.aimDir = Vector2.right;
            if (civilian) s.rig.HideGun(true);
            if (joined) { s.following = true; s.mark.enabled = false; Rescued = true; }
            return s;
        }
        Rigidbody2D rb;
        Transform visual;
        SpriteRenderer shadow, mark;
        SoldierRig rig; // rangka yang sama dengan hero: membidik, menggenggam, reload
        float waveV, reloadT;
        static readonly RaycastHit2D[] torchHits = new RaycastHit2D[8]; static ContactFilter2D torchFilter;
        Light2D torch; float torchOut, torchK = 1f; // senter kecil redup, hanya Commander Gazz
        int shots;
        float cd, scanT, helpT, stuckT;
        float greetT; // baru direkrut: menoleh ke pemain & melambai/memberi isyarat dulu sebelum ikut bertempur
        Vector2 aimDir = Vector2.right, lastPos;
        IDamageable target;
        Vector2 targetPos;
        const float Feet = -0.45f;
        static readonly List<RaycastHit2D> hitBuf = new List<RaycastHit2D>();

        public WeaponDef Gun => Balance.Weapons[(int)Guns[kind]];

        public static Survivor Create(Transform parent, Vector2 pos, int kind, SoldierLook look = null)
        {
            var go = new GameObject("Survivor " + Names[kind % 5]);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Player;
            var s = go.AddComponent<Survivor>();
            s.kind = kind % 5;
            s.rb = go.AddComponent<Rigidbody2D>();
            s.rb.gravityScale = 0; s.rb.freezeRotation = true; s.rb.mass = 2f;
            s.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.32f;
            if (Player.I) foreach (var pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, pc);
            foreach (var o in All) if (o) Physics2D.IgnoreCollision(col, o.GetComponent<Collider2D>());

            s.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            s.shadow.color = new Color(0, 0, 0, 0.55f);
            s.shadow.transform.localPosition = new Vector3(0, Feet, 0);
            s.shadow.transform.localScale = new Vector3(0.7f, 0.32f, 1f);
            s.visual = new GameObject("Visual").transform;
            s.visual.SetParent(go.transform, false);
            s.visual.localPosition = new Vector3(0, Feet, 0);
            s.rig = SoldierRig.Create(s.visual, look ?? SoldierLook.Survivors[s.kind], Guns[s.kind]); s.rig.SoftTurn = true; s.rig.Enable3D();
            s.aimDir = kind % 2 == 0 ? Vector2.right : Vector2.left;
            // tanda "!" kuning di atas kepala sebelum diselamatkan
            s.mark = Art.MakeSprite("help", go.transform, Art.Frame("glow", 0), Order.Overhead + 18, Art.Unlit);
            s.mark.transform.localPosition = new Vector3(0, 1.95f, 0);
            s.mark.transform.localScale = Vector3.one * 0.32f;
            s.mark.color = new Color(1f, 0.85f, 0.2f, 0.95f);
            var l = LightKit.Make("SurvivorGlow", go.transform, Light2D.LightType.Point);
            l.color = new Color(1f, 0.85f, 0.55f); l.pointLightOuterRadius = 1.6f; l.intensity = 0.35f; l.falloffIntensity = 0.7f;
            if (s.kind == 3) s.laser = LaserSight.Create(go.transform); // BAYU (sniper): laser bidik merah seperti sniper pemain
            if (s.kind == Sergeant)
            {
                // senter taktis di senjata Commander: lebih kecil & redup dari senter pemain, tanpa bayangan supaya ringan
                var t = s.torch = LightKit.Make("CommanderTorch", go.transform, Light2D.LightType.Point);
                // jari-jari dalam & falloff disamakan dengan senter pemain: dengan jari-jari dalam 0.6 cahayanya habis di dekat lensa
                // sehingga aspal nyaris tidak terkena (itulah kenapa senter Commander dulu "tidak ada")
                t.pointLightOuterRadius = TorchReach; t.pointLightInnerRadius = 3f; t.pointLightOuterAngle = 66f; t.pointLightInnerAngle = 24f;
                t.color = new Color(1f, 0.93f, 0.78f); t.falloffIntensity = 0.42f; t.intensity = 0f;
                t.volumetricEnabled = true; t.volumeIntensity = 0f; // kabut tipis di dalam sorot, supaya batang cahayanya terlihat
            }
            s.cd = Random.value;
            s.lastPos = pos;
            All.Add(s);
            return s;
        }

        static void RescueAll()
        {
            if (Rescued) return;
            Rescued = true;
            bool squad = false; foreach (var s in All) if (s && s.hosp) squad = true;
            if (squad)
            {
                foreach (var s in All) if (s && s.hosp) { s.following = true; s.mark.enabled = false; s.greetT = 0.8f + s.slotIx * 0.18f; }
                AudioManager.I.Play("sfx_area_clear");
                HUD.I?.Banner("REGU POLISI BERGABUNG!", UIKit.Green);
                HUD.I?.Toast("2 POLISI PISTOL - 2 POLISI SHOTGUN - 2 WARGA SIPIL IKUT TURUN KE LANTAI 3", UIKit.Green);
                return;
            }
            foreach (var s in All) if (s && s.kind != Sergeant) { s.following = true; s.mark.enabled = false; s.greetT = 0.9f + s.kind * 0.2f; }
            AudioManager.I.Play("sfx_area_clear");
            HUD.I?.Banner("4 SURVIVOR DISELAMATKAN!", UIKit.Green);
            HUD.I?.Toast("RAKA (PISTOL) - DIMAS (SHOTGUN) - YOGA (AR) - BAYU (SNIPER) IKUT BERTEMPUR", UIKit.Green);
            Mission.I?.OnSurvivorsRescued();
            EscortHorde.Begin();
        }

        // ---- radio saat pertama kali mendekati pos Commander (cukup sebagai detail, 3 pesan)
        bool radioCalled;
        System.Collections.IEnumerator RadioCall()
        {
            HUD.I?.Radio("SURVIVOR", "COMMANDER GAZZ!!! COMMANDER, KAMU DENGAR?!", UIKit.Green);
            yield return new WaitForSeconds(2.6f);
            if (Holding) HUD.I?.Radio("CMDR GAZZ", "SEBELAH SINI!!! DI GERBANG POS, CEPAT!", UIKit.Amber);
            yield return new WaitForSeconds(4.2f);
            if (Holding) HUD.I?.Radio("CMDR GAZZ", "HATI-HATI, PENYERBUAN SUSULAN BISA DATANG KAPAN SAJA!", UIKit.Amber);
        }

        // ---- prajurit M60: bertahan di pos sampai pemain datang
        bool Holding => kind == Sergeant && !following;
        // Commander masih berjaga memegang turret MG gerbang (GunTower.Manned)
        public static bool CommanderManning { get { foreach (var s in All) if (s && s.kind == Sergeant && !s.following && s.gameObject.activeInHierarchy) return true; return false; } }
        bool manning;
        void Join()
        {
            following = true; mark.enabled = false; greetT = 1.4f; AudioManager.I.Play("sfx_area_clear");
            HUD.I?.Banner("COMMANDER GAZZ BERGABUNG!", UIKit.Green);
            HUD.I?.Toast("\"AMBIL M60 DI PETI ITU, KARTU LV 2 ADA DI UJUNG POS!\"", UIKit.Amber);
            Level.I.Repopulate();
        }

        // Titik kuning "belum diajak" melayang di atas kepala. Di tampilan 3D "atas" = -z: dulu titik ini diletakkan +y
        // (di tanah, di belakang badan), sehingga tertutup karung pasir/dinding dan tidak terlihat.
        void MarkPose()
        {
            if (!mark || !mark.enabled) return;
            float bob = Mathf.Abs(Mathf.Sin(Time.time * 4f)) * 0.12f, pulse = 1f + 0.15f * Mathf.Sin(Time.time * 6f);
            if (View.On) { mark.transform.localPosition = new Vector3(0, Feet, -(2.05f + bob)); mark.transform.localRotation = View.Upright; }
            else { mark.transform.localPosition = new Vector3(0, 1.95f + bob, 0); mark.transform.localRotation = Quaternion.identity; }
            mark.transform.localScale = Vector3.one * 0.36f * pulse;
        }

        void Update()
        {
            var pl = Player.I;
            if (!following) MarkPose();
            if (!pl || Game.I.State != GameState.Playing) { if (Time.timeScale > 0f) Pose(Time.deltaTime, Vector2.zero, following); return; }
            if (pl.Evacuated || (hosp && TruckDoor.HasValue)) { BoardStep(Time.deltaTime, pl); return; } // ikut naik helikopter / truk militer
            float dt = Time.deltaTime;
            Vector2 pos = rb.position, pp = pl.transform.position;

            if (Holding && !radioCalled && !pl.Dead && Vector2.Distance(pos, pp) < 30f) { radioCalled = true; StartCoroutine(RadioCall()); }
            if (Holding) { MarkPose(); if (!pl.Dead && Vector2.Distance(pos, pp) < 5f && !Physics2D.Linecast(pos, pp, Layers.WallMask)) Join(); }
            if (!following && !Holding)
            {
                MarkPose();
                if (!pl.Dead && Vector2.Distance(pos, pp) < 4.2f && !Physics2D.Linecast(pos, pp, Layers.WallMask)) RescueAll();
                else if (!pl.Dead && Vector2.Distance(pos, pp) < 12f)
                {
                    helpT -= dt;
                    if (helpT <= 0 && (hosp ? slotIx == 0 : kind == 0)) { helpT = 6f; HUD.I?.Toast(hosp ? "POLISI: \"DI SINI! KAMI BERTAHAN DI LORONG DARURAT!\"" : "SURVIVOR: \"TOLONG! KAMI DI SINI!\"", UIKit.Amber); }
                }
                if (hosp && !civ && GuardFight(dt, pos)) return; // polisi berjaga di balik barikade: menembak zombie yang mendekat
                // minta tolong bergiliran: pemain dekat = melambai lalu istirahat; pemain jauh = jongkok waspada & mengawasi sekitar
                float dp = Vector2.Distance(pos, pp), cyc = Mathf.Repeat(Time.time + kind * 1.3f, 4.6f); bool call = dp < 14f && cyc < 2.8f;
                waveV = Mathf.MoveTowards(waveV, call ? 1f : 0f, dt * 3f); rig.motion.kneel = civ ? waveV < 0.1f : dp >= 14f && kind % 2 == 1 && waveV < 0.1f; // warga sipil meringkuk ketakutan
                if (dp < 14f) { if (Mathf.Abs(pp.x - pos.x) > 0.3f) aimDir = new Vector2(Mathf.Sign(pp.x - pos.x), 0f); }
                else LookAround(kind % 2 == 0 ? Vector2.right : Vector2.left);
                Pose(dt, Vector2.zero, false);
                return;
            }
            // rekrutmen: yang baru bergabung menoleh & melambai ke pemain; Commander yang belum direkrut memberi isyarat
            // "ke sini!" bila pemain sudah dekat dan tidak ada zombie yang harus ditembak
            bool greet = greetT > 0f; if (greet) greetT -= dt;
            bool beckon = Holding && target == null && !pl.Dead && Vector2.Distance(pos, pp) < 11f;
            waveV = Mathf.MoveTowards(waveV, greet || beckon ? 1f : 0f, dt * (greet || beckon ? 4f : 5f));
            if (greet)
            {
                if (Mathf.Abs(pp.x - pos.x) > 0.3f) aimDir = new Vector2(Mathf.Sign(pp.x - pos.x), 0f);
                target = null; aimedT = 0f; rig.motion.kneel = false; Pose(dt, rb.linearVelocity, false); return;
            }

            // memegang turret MG: tidak menembak senapannya sendiri, membidik searah laras MG; melambai bila MG tidak ada sasaran
            var mg = GunTower.Manned; manning = Holding && mg; if (manning) rig.motion.kneel = false;
            if (manning)
            {
                float a = mg.Yaw * Mathf.Deg2Rad; aimDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); aimPoint = (Vector2)mg.transform.position + aimDir * 6f;
                bool wave = !mg.HasTarget && !pl.Dead && Vector2.Distance(pos, pp) < 11f; target = null;
                waveV = Mathf.MoveTowards(waveV, wave ? 1f : 0f, dt * 4f);
                if (wave && waveV > 0.5f && Mathf.Abs(pp.x - pos.x) > 0.3f) aimDir = new Vector2(Mathf.Sign(pp.x - pos.x), 0f);
                Pose(dt, Vector2.zero, !wave); return;
            }
            // cari target tiap 0.15 dtk
            scanT -= dt;
            if (scanT <= 0) { scanT = 0.15f; if (!civ) Acquire(pos); }
            if (target != null && !Valid(target)) target = null;
            cd -= dt;
            if (target != null)
            {
                Vector2 tp = TargetPos(target);
                var d = tp - rig.GunPivot;
                if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
                aimPoint = tp;
                bool lined = Mathf.Abs(Mathf.DeltaAngle(aimAng, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg)) < 14f; // laras sudah mengarah
                if (cd <= 0 && reloadT <= 0f && aimedT > 0.12f && lined)
                {
                    Fire(pos); cd = 1f / Rate[kind] * Random.Range(0.9f, 1.15f);
                    if (++shots >= Gun.mag) { shots = 0; reloadT = Gun.reload; AudioManager.I.Play("sfx_reload_" + Gun.key, 0.4f, 0.05f, pos); }
                }
            }
            else if (rb.linearVelocity.sqrMagnitude > 0.05f) aimDir = rb.linearVelocity.normalized;
            else if (beckon && Mathf.Abs(pp.x - pos.x) > 0.3f) aimDir = new Vector2(Mathf.Sign(pp.x - pos.x), 0f); // menoleh ke pemain
            else if (Holding) aimDir = Vector2.right; // mengawasi jalan masuk
            else LookAround(following ? guardDir : Vector2.right); // diam bersama pemain: berjaga ke luar formasi, menengok pelan
            // diam menembak / mengisi peluru: lutut ditekuk (kuda-kuda); bergerak lagi = berdiri
            stillT = rb.linearVelocity.sqrMagnitude < 0.1f ? stillT + dt : 0f;
            rig.motion.kneel = stillT > 0.5f && (target != null || reloadT > 0.3f);

            aimedT = target != null ? aimedT + dt : 0f;
            reloadT -= dt;
            Pose(dt, rb.linearVelocity, target != null);
        }

        // polisi lantai 4 sebelum diajak: tetap di posnya, membidik & menembak zombie terdekat, jongkok saat mengisi peluru
        bool GuardFight(float dt, Vector2 pos)
        {
            var pl = Player.I; if (!pl || !HospitalWorld.InF4(pl.transform.position)) return false; // pemain belum turun ke lantai 4
            scanT -= dt; if (scanT <= 0f) { scanT = 0.15f; Acquire(pos); }
            if (target != null && !Valid(target)) target = null;
            cd -= dt; reloadT -= dt;
            if (target == null) { aimedT = 0f; return false; }
            Vector2 tp = TargetPos(target); var d = tp - rig.GunPivot; if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
            aimPoint = tp; aimedT += dt;
            bool lined = Mathf.Abs(Mathf.DeltaAngle(aimAng, Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg)) < 14f;
            if (cd <= 0f && reloadT <= 0f && aimedT > 0.15f && lined)
            {
                Fire(pos); cd = 1f / Rate[kind] * Random.Range(0.95f, 1.25f);
                if (++shots >= Gun.mag) { shots = 0; reloadT = Gun.reload; AudioManager.I.Play("sfx_reload_" + Gun.key, 0.4f, 0.05f, pos); }
            }
            waveV = Mathf.MoveTowards(waveV, 0f, dt * 5f); rig.motion.kneel = reloadT > 0.3f;
            Pose(dt, Vector2.zero, true);
            return true;
        }

        // berlari bergiliran ke pintu helikopter lalu masuk kabin
        float boardT;
        void BoardStep(float dt, Player pl)
        {
            if (!following) { gameObject.SetActive(false); return; }
            if (rb.simulated) { rb.linearVelocity = Vector2.zero; rb.simulated = false; target = null; }
            boardT += dt; rig.motion.kneel = false;
            bool truck = hosp && TruckDoor.HasValue;
            Vector2 p = transform.position, d = (truck ? TruckDoor.Value : pl.BoardTo) - p;
            float len = d.magnitude, v = truck ? 4.2f : Mathf.Max(5.5f, len / 1.2f); // ke truk: berlari kecil, tidak melesat
            if (len < 0.15f) { gameObject.SetActive(false); return; }
            aimDir = d / len;
            bool go = boardT > 0.25f + (hosp ? slotIx * 0.45f : kind * 0.28f);
            if (go) transform.position = p + aimDir * Mathf.Min(len, v * dt);
            Pose(dt, go ? aimDir * v : Vector2.zero, false);
        }
        public static bool AllAboard { get { foreach (var s in All) if (s && s.following && s.gameObject.activeSelf) return false; return true; } }
        public static void HideAll() { foreach (var s in All) if (s) s.gameObject.SetActive(false); }

        // mengawasi sekitar saat diam: arah jaga tiap orang berbeda, menyapu pelan & sesekali menengok ke belakang
        float stillT; Vector2 guardDir = Vector2.right;
        void LookAround(Vector2 dir)
        {
            float s = Time.time + kind * 4.1f, a = Mathf.Atan2(dir.y, dir.x) + Mathf.Sin(s * 0.5f) * 0.5f + (Mathf.Repeat(s, 15f) > 12.6f ? Mathf.PI : 0f);
            aimDir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        Vector2 aimPoint;
        float aimedT;
        LaserSight laser;

        // laser sniper: menyala saat membidik sasaran (tidak saat reload / naik helikopter), dari moncong ke arah bidik
        void LateUpdate()
        {
            if (!laser) return;
            var pl = Player.I;
            bool on = following && target != null && reloadT <= 0f && aimedT > 0.05f && pl && !pl.Evacuated && Game.I && Game.I.State == GameState.Playing;
            if (!on) { laser.Hide(); return; }
            Vector2 pos = rb.position, tip = rig.Muzzle, from = tip, dir = new Vector2(Mathf.Cos(aimAng * Mathf.Deg2Rad), Mathf.Sin(aimAng * Mathf.Deg2Rad));
            if (Physics2D.Linecast(pos, tip, Layers.WallMask)) { from = pos; if ((aimPoint - pos).sqrMagnitude > 0.2f) dir = (aimPoint - pos).normalized; }
            laser.Show(tip, from, dir, Range[kind]);
        }
        float aimAng; bool faceLeft, aimInit;
        void Pose(float dt, Vector2 vel, bool aiming)
        {
            // arah bidik berputar halus & arah hadap memakai histeresis (tidak berkedip kiri-kanan)
            float want = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            if (!aimInit) { aimInit = true; aimAng = want; faceLeft = aimDir.x < 0f; }
            aimAng = Mathf.MoveTowardsAngle(aimAng, want, (target != null ? 620f : vel.sqrMagnitude > 0.1f ? 420f : 160f) * dt);
            var sd = new Vector2(Mathf.Cos(aimAng * Mathf.Deg2Rad), Mathf.Sin(aimAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.25f : sd.x < -0.25f) faceLeft = !faceLeft;
            rig.Face(faceLeft);
            rig.motion.aiming = aiming; var gp = rig.GunPivot;
            rig.Tick(dt, gp + sd * (aiming && (target != null || manning) ? Mathf.Max(1.5f, (aimPoint - gp).magnitude) : 5f), vel, reloadT > 0f ? 1f - reloadT / Gun.reload : -1f, waveV);
            if (torch) Torch(dt);
        }

        // sorot keluar dari lensa di laras, mengikuti arah bidik, dan berhenti sebelum tembok
        void Torch(float dt)
        {
            Vector2 at = rig.LampPoint; float want = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg - 90f;
            torch.transform.position = at;
            torch.transform.rotation = Quaternion.Euler(0, 0, Mathf.LerpAngle(torch.transform.eulerAngles.z, want, 1f - Mathf.Exp(-10f * dt)));
            // sorot berhenti di tembok / kendaraan tinggi; mobil kecil dilewati (sama seperti senter pemain)
            float reach = TorchReach; torchFilter.SetLayerMask(Layers.WallMask);
            int n = Physics2D.Raycast(rb.position, torch.transform.up, torchFilter, torchHits, TorchReach);
            for (int i = 0; i < n; i++) if (torchHits[i].distance < reach && !torchHits[i].collider.GetComponent<LowCover>()) reach = torchHits[i].distance;
            torchOut = Mathf.MoveTowards(torchOut, reach < TorchReach ? Mathf.Max(1.2f, reach + 0.6f) : TorchReach, dt * 18f);
            // Senter Commander selalu menyala (dulu dipadamkan bila dekat pemain, sehingga saat ikut ia tampak tanpa senter).
            // Hanya saat berdiri rapat DAN menyorot ke arah yang sama dengan pemain sorotnya diredam, supaya tidak menumpuk
            // menjadi satu kerucut yang terlalu silau.
            var pl = Player.I; float dimTo = 1f;
            if (pl && !pl.Dead && pl.TorchOn)
            {
                float d = ((Vector2)pl.transform.position - rb.position).magnitude, same = Mathf.Clamp01(Vector2.Dot(torch.transform.up, pl.AimDir));
                dimTo = 1f - 0.45f * same * same * Mathf.Clamp01(1.6f - d / 3f);
            }
            torchK = Mathf.MoveTowards(torchK, dimTo, dt * 2.5f);
            // kira-kira setengah kekuatan senter pemain (4.8); dulu 0.95 -> di aspal gelap hampir tak terlihat
            torch.pointLightOuterRadius = torchOut; torch.pointLightInnerRadius = Mathf.Min(3f, torchOut * 0.4f); torch.intensity = 2.5f * torchK; torch.volumeIntensity = 0.02f * torchK; torch.enabled = torchK > 0.01f;
            rig.BeamSide = Mathf.Clamp01((Mathf.Abs(Mathf.Cos(aimAng * Mathf.Deg2Rad)) - 0.2f) / 0.3f);
            rig.Lamp(0.75f * Mathf.Lerp(0.35f, 1f, torchK), Mathf.Min(1.6f, torchOut * 0.3f) * torchK);
        }

        bool walking;
        void FixedUpdate()
        {
            var pl = Player.I;
            if (!following || !pl || pl.Dead || pl.Evacuated || Game.I.State != GameState.Playing) { rb.linearVelocity = Vector2.zero; return; }
            Vector2 pos = rb.position, pp = pl.transform.position;
            float distP = Vector2.Distance(pos, pp);
            // tertinggal jauh (terhalang pintu terkunci dll.) -> menyusul ke dekat pemain
            if (distP > 20f) { TeleportNear(pp); return; }
            Vector2 slot = pp + SlotPos;
            var c = Level.Cell(slot);
            if (Level.IsSolidChar(Level.I.At(c.x, c.y)) || Physics2D.Linecast(pp, slot, Layers.MoveMask)) slot = pp;
            float d = Vector2.Distance(pos, slot);
            Vector2 vel = Vector2.zero; guardDir = SlotPos.normalized;
            walking = d > (walking ? 0.3f : 0.85f) && distP > 1.1f; // histeresis: tidak maju-mundur kecil saat pemain bergeser sedikit
            if (walking)
            {
                Vector2 dir = !Physics2D.CircleCast(pos, 0.28f, (slot - pos).normalized, d, Layers.MoveMask) ? (slot - pos).normalized : Level.I.flow.Dir(pos);
                if (dir == Vector2.zero) dir = (slot - pos).normalized;
                float sp = Mathf.Clamp(d * 2.2f, 1.8f, Balance.SprintSpeed * 1.1f);
                vel = dir * sp;
            }
            rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, vel, (vel == Vector2.zero ? 30f : 22f) * Time.fixedDeltaTime); // mulai & berhenti bertahap
            stuckT -= Time.fixedDeltaTime;
            if (stuckT <= 0)
            {
                if (d > 3f && Vector2.Distance(pos, lastPos) < 0.15f && distP > 8f) TeleportNear(pp);
                lastPos = pos; stuckT = 2.5f;
            }
        }

        void TeleportNear(Vector2 pp)
        {
            for (int i = 0; i < 24; i++)
            {
                Vector2 p = pp + Random.insideUnitCircle * 2.2f;
                var c = Level.Cell(p);
                if (Level.I.At(c.x, c.y) != '.' || Physics2D.Linecast(pp, p, Layers.MoveMask)) continue;
                rb.position = p; transform.position = p; lastPos = p;
                FX.I.Dust(p);
                return;
            }
        }

        static bool Valid(IDamageable t)
        {
            if (t is Enemy e) return e && e.Active;
            if (t is Boss b) return b && b.Awake && !b.IsDead;
            return false;
        }

        static Vector2 TargetPos(IDamageable t) => ((MonoBehaviour)t).transform.position + new Vector3(0, 0.3f, 0);

        void Acquire(Vector2 pos)
        {
            float best = Range[kind];
            IDamageable bestT = null;
            var bs = Boss.I;
            if (bs && bs.Awake && !bs.IsDead)
            {
                float d = Vector2.Distance(bs.transform.position, pos);
                if (d < best + 2f && !Physics2D.Linecast(pos, bs.transform.position, Layers.WallMask)) { best = d * 0.7f; bestT = bs; }
            }
            foreach (var e in Enemy.Alive)
            {
                if (!e.Active) continue;
                float d = Vector2.Distance(e.At, pos);
                if (d >= best) continue;
                if (Physics2D.Linecast(pos, e.transform.position, Layers.WallMask)) continue;
                best = d; bestT = e;
            }
            target = bestT;
        }

        void Fire(Vector2 pos)
        {
            var w = Gun;
            rig.motion.Raise(); Pose(0f, rb.linearVelocity, true);
            Vector2 tip = rig.Muzzle, muzzle = tip, shotDir = aimDir;
            if (Physics2D.Linecast(pos, muzzle, Layers.WallMask))
            {
                muzzle = pos;
                if ((aimPoint - pos).sqrMagnitude > 0.2f) shotDir = (aimPoint - pos).normalized;
            }
            float baseAng = Mathf.Atan2(shotDir.y, shotDir.x) * Mathf.Rad2Deg;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true };
            int n = Pellets[kind];
            for (int p = 0; p < n; p++)
            {
                float a = n > 1 ? baseAng + Mathf.Lerp(-Spread[kind] / 2f, Spread[kind] / 2f, p / (float)(n - 1)) + Random.Range(-2f, 2f)
                                : baseAng + Random.Range(-Spread[kind], Spread[kind]);
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                hitBuf.Clear();
                Physics2D.Raycast(muzzle, dir, filter, hitBuf, Range[kind]);
                hitBuf.Sort((x, y) => x.distance.CompareTo(y.distance));
                Vector2 end = muzzle + dir * Range[kind];
                int pierced = 0;
                var done = new HashSet<IDamageable>();
                foreach (var hit in hitBuf)
                {
                    var dmg = hit.collider.GetComponentInParent<IDamageable>();
                    if (dmg is Player) continue;
                    if (dmg is Enemy || dmg is Boss)
                    {
                        if (!done.Add(dmg)) continue;
                        dmg.TakeDamage(new DamageInfo { amount = Dmg[kind], from = pos, dir = dir, knock = w.knock });
                        if (++pierced >= Pierce[kind]) { end = hit.point; break; }
                        continue;
                    }
                    if (hit.collider.isTrigger) continue;
                    end = hit.point;
                    if (dmg != null) dmg.TakeDamage(new DamageInfo { amount = Dmg[kind], from = pos, dir = dir, knock = w.knock });
                    else FX.I.Dust(hit.point - dir * 0.05f);
                    break;
                }
                FX.I.Line(tip, end, w.tracer, n > 1 ? 0.6f / 16f : (kind == 3 ? 1.6f : 1f) / 16f, n > 1 ? 0.05f : (kind == 3 ? 0.12f : 0.06f));
            }
            rig.Shoot();
            if (kind != 1) FX.I.EjectShell(rig.Ejector, aimDir, w.shellKind);
            FX.I.LightFlash(tip, new Color(1f, 0.85f, 0.5f), 2.6f, 1.2f, w.lightTime);
            AudioManager.I.Play(AudioManager.I.Clip("sfx_" + w.key + "_fire") ? "sfx_" + w.key + "_fire" : "sfx_" + w.Fx + "_fire", 0.5f, 0.08f, muzzle);
        }
    }

    // Membuat sprite karakter "berdiri" menghadap kamera saat kamera 3D miring (View.Tilt).
    public class Billboard : MonoBehaviour
    {
        public Transform target;
        // roll = condong/roboh di bidang gambar (derajat, + = berlawanan jarum jam), lay = 0 berdiri .. 1 rebah rata di tanah.
        // Dulu condong diputar pada sumbu tegak (sumbu z tanah) -> di kamera 3D badan "berputar" seperti gasing, bukan roboh.
        public float roll, lay, yaw; // yaw = putaran di sumbu tegak gambar (barang melayang bergoyang kiri-kanan)
        void Start()
        {
            // karakter berdiri memakai material cahaya "berdiri" (lihat Art.LitStand)
            if (!target) return;
            foreach (var r in target.GetComponentsInChildren<SpriteRenderer>(true))
                if (r.sharedMaterial == Art.Lit) r.sharedMaterial = Art.LitStand;
        }
        void LateUpdate()
        {
            if (!target) return;
            target.localRotation = yaw == 0f ? Pose(roll, lay) : Pose(roll, lay) * Quaternion.Euler(0f, yaw, 0f);
        }
        public static Quaternion Pose(float roll, float lay)
        {
            var up = View.On && lay > 0f ? Quaternion.Euler(-View.TiltDeg * (1f - lay), 0f, 0f) : View.Upright;
            return roll == 0f ? up : up * Quaternion.Euler(0f, 0f, roll);
        }
    }
}
