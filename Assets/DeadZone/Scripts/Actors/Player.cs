using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Pemain: gerak WASD terpisah dari bidikan mouse, senjata hitscan, granat, health/armor (GDD 11–13).
    // Tampilan: rangka tentara (SoldierRig) yang menggenggam senjata dengan kedua tangan dan membidik ke kursor.
    public class Player : MonoBehaviour, IDamageable
    {
        public static Player I;
        internal static void ResetStatics() { I = null; hitBuf.Clear(); hitDone.Clear(); Cine = false; CineTo = null; }
        // adegan chapter 2 (helikopter mendarat, lift): pemain dipegang skrip, tidak bisa dikendalikan & kebal
        public static bool Cine;
        public static Vector2? CineTo; // bila diisi, pemain berjalan sendiri ke titik ini
        bool hidden;
        Rigidbody2D rb;
        Transform visual;
        SoldierRig rig; // badan, kepala, kaki, kedua tangan & senjata (lihat SoldierRig.cs)
        Light2D torch, spill, aura;
        bool torchOn = true;
        public bool TorchOn { get => torchOn; set => torchOn = value; }

        // pindah peta di tengah misi (rumah sakit -> jalanan kota): darah, armor, isi magasin, cadangan peluru & senjata dibawa
        public void Restore(float h, float ar, int[] mg, int[] rs, WeaponId w, bool torch)
        {
            hp = Mathf.Min(h, maxHp); armor = Mathf.Min(ar, armorCap); torchOn = torch;
            for (int i = 0; i < mag.Length && i < mg.Length; i++) { mag[i] = mg[i]; reserve[i] = rs[i]; }
            cur = w; rig.Equip(cur);
        }
        NightVision nightVision;
        float torchAng, torchVel, walkPh, batteryT = 25f, batteryFlick, torchOut = 1f;

        public float hp, maxHp, armor, armorCap;
        public bool Dead;
        PlayerBar bar;
        LaserSight laser;
        float dripT;
        public bool Evacuated; // sedang/sudah naik helikopter: tak bisa diserang
        public bool Inside;    // sudah di dalam kabin
        public Vector2 BoardTo { get; private set; }
        public static int WeaponCount => Balance.Weapons.Length;
        public readonly int[] mag = new int[Balance.Weapons.Length];
        public readonly int[] reserve = new int[Balance.Weapons.Length];
        public WeaponId cur = WeaponId.Pistol;
        public WeaponDef Def => Balance.Weapons[(int)cur];

        float cooldown, reloadT, reloadDur, switchT, invulnT, grenadeCd, bufferT, autoReloadT = -1f, heartT;
        float lowerT;           // detik sejak terakhir menembak/membidik aktif (senjata diturunkan saat lari)
        Vector2 aimPoint;       // titik tanah di bawah kursor
        Vector2 aimDir = Vector2.right, walkVel, knockVel, moveInput;
        bool sprinting;
        public Crate NearCrate { get; private set; }
        public Vector2 AimDir => aimDir;
        public bool Reloading => reloadT > 0;
        public float ReloadProgress => reloadDur > 0 ? 1f - reloadT / reloadDur : 0f;
        public float SpreadDeg => Def.id == WeaponId.Shotgun ? Def.cone * 0.5f : Def.spread + (sprinting ? Balance.SprintSpread : 0f);
        // Lebar crosshair di layar: shotgun & SMG dibatasi seukuran rifle (sebaran pelurunya tetap).
        public float CrosshairSpread => Def.id == WeaponId.Shotgun || Def.id == WeaponId.Smg
            ? Balance.Weapons[(int)WeaponId.Rifle].spread + (sprinting ? Balance.SprintSpread : 0f) : SpreadDeg;
        public bool Moving => moveInput.sqrMagnitude > 0.01f;
        RunState Run => Game.I.run;

        // posisi relatif pusat collider
        const float Feet = -0.45f;

        public static Player Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Player");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Player;
            var p = go.AddComponent<Player>();
            p.Setup();
            I = p;
            return p;
        }

        void OnDestroy() { if (I == this) I = null; Shader.SetGlobalVector(TorchPos, Vector4.zero); }

        void Setup()
        {
            nightVision = gameObject.AddComponent<NightVision>();
            rb = gameObject.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0; rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.mass = 4f; // tidak mudah terdorong horde
            rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // trigger pickup tetap terdeteksi saat diam
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = Balance.PlayerRadius;

            var sh = Art.MakeSprite("shadow", transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.55f);
            sh.transform.localPosition = new Vector3(0, Feet, 0);
            sh.transform.localScale = new Vector3(0.65f, 0.32f, 1f);

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            visual.localPosition = new Vector3(0, Feet, 0);
            rig = SoldierRig.Create(visual, SoldierLook.Hero, WeaponId.Pistol); rig.Enable3D();
            if (Run != null && Run.hasSilencer) rig.SetSilencer(true); // peredam dari armory

            // SENTER TAKTIS yang menempel di senjata (4 lapis):
            //  1. sorot utama: kerucut lebar 118 derajat, inti terang 54 derajat, jangkauan 17 unit. Memunculkan BAYANGAN
            //     dari gedung & mobil; kabut tipis di dalam sorot ikut terpotong bayangan itu.
            //  2. pendar samping: kerucut 170 derajat, pendek & lembut (cahaya bocor dari reflektor).
            //  3. aura: pantulan samar di sekitar badan supaya karakter tetap terbaca di gelap.
            //  4. lensa, silau, dan batang cahaya di senjata itu sendiri: SoldierRig.Lamp.
            torch = LightKit.Make("Flashlight", transform, Light2D.LightType.Point);
            torch.pointLightOuterRadius = 17f; torch.pointLightInnerRadius = 3.5f;
            torch.pointLightOuterAngle = 118f; torch.pointLightInnerAngle = 54f;
            torch.color = new Color(1f, 0.965f, 0.88f);
            torch.falloffIntensity = 0.42f;
            torch.shadowsEnabled = true; torch.shadowIntensity = 0.94f; torch.shadowSoftness = 0.16f;
            torch.volumetricEnabled = true; torch.volumetricShadowsEnabled = true; torch.shadowVolumeIntensity = 0.9f;
            spill = LightKit.Make("FlashlightSpill", transform, Light2D.LightType.Point);
            spill.pointLightOuterRadius = 6.5f; spill.pointLightInnerRadius = 0.5f;
            spill.pointLightOuterAngle = 170f; spill.pointLightInnerAngle = 70f;
            spill.color = new Color(1f, 0.95f, 0.85f); spill.falloffIntensity = 0.7f;
            aura = LightKit.Make("Aura", transform, Light2D.LightType.Point);
            aura.pointLightOuterRadius = 3.4f; aura.pointLightInnerRadius = 0f; aura.falloffIntensity = 0.75f; aura.color = new Color(0.82f, 0.88f, 1f);
            DustMotes.Create(transform);
            // bar darah di atas kepala dihapus (HP sudah ada di HUD kiri atas)

            var run = Run;
            maxHp = run.MaxHP; hp = maxHp;
            armorCap = run.ArmorCap; armor = run.StartArmor;
            for (int i = 0; i < WeaponCount; i++)
            {
                var w = (WeaponId)i;
                mag[i] = run.Owns(w) ? Balance.Weapons[i].mag : 0;
                reserve[i] = run.Reserve(w);
                if (w == WeaponId.Pistol) reserve[i] = Mathf.Max(reserve[i], Balance.Weapons[i].startReserve); // tiap misi minimal 200
            }
            cur = WeaponId.Pistol;
            foreach (var w in new[] { WeaponId.Scar, WeaponId.Rifle, WeaponId.M60, WeaponId.Smg, WeaponId.Shotgun, WeaponId.Sniper })
                if (run.Owns(w)) { cur = w; break; }
            rig.Equip(cur);
            laser = LaserSight.Create(transform);
        }

        public void WriteBack(RunState run)
        {
            for (int i = 0; i < WeaponCount; i++) run.SetReserve((WeaponId)i, reserve[i]);
        }

        Vector2 GunPivot => rig.GunPivot;

        // ----------------------------------------------------------------- loop
        void Update()
        {
            if (Evacuated && !Dead) BoardStep(Time.deltaTime);
            if (Dead || Evacuated || Game.I.State != GameState.Playing) { moveInput = Vector2.zero; return; }
            float dt = Time.deltaTime;
            invulnT -= dt; cooldown -= dt; switchT -= dt; grenadeCd -= dt; bufferT -= dt; lowerT += dt;
            bool blink = invulnT <= 0 || Mathf.Repeat(Time.time * 10f, 1f) > 0.35f; // kedip 10 Hz saat kebal
            rig.SetVisible(blink);
            if (PoliceStandoff.Scene)
            {   // adegan polisi: berdiri terpaku menghadap barikade, tidak bisa dikendalikan & kebal
                moveInput = Vector2.zero; sprinting = false; bufferT = 0f;
                if (reloadT > 0) { reloadT -= dt; if (reloadT <= 0) FinishReload(); }
                aimPoint = PoliceStandoff.I.Center; var sd = aimPoint - GunPivot; if (sd.sqrMagnitude > 0.3f) aimDir = sd.normalized;
                rig.Face(aimDir.x < 0); rig.motion.aiming = true; rig.Tick(dt, aimPoint, rb.linearVelocity, Reloading ? ReloadProgress : -1f, 0f);
                UpdateTorch(dt); return;
            }
            if (Cine)
            {
                moveInput = Vector2.zero; sprinting = false; bufferT = 0f;
                if (reloadT > 0) { reloadT -= dt; if (reloadT <= 0) FinishReload(); }
                if (hidden) return;
                if (CineTo.HasValue)
                {
                    var cd = CineTo.Value - rb.position;
                    if (cd.magnitude > 0.12f) { moveInput = cd.normalized * Mathf.Clamp01(cd.magnitude * 1.6f + 0.35f); aimDir = cd.normalized; }
                }
                var cl = rb.position + aimDir * 4f;
                rig.Face(aimDir.x < 0); rig.motion.aiming = false; rig.Tick(dt, cl, rb.linearVelocity, Reloading ? ReloadProgress : -1f, 0f);
                UpdateTorch(dt); return;
            }

            // bidik: dari bahu ke kursor, supaya garis tembakan tepat ke crosshair
            Vector2 pos = rb.position;
            var mouse = CameraRig.I.MouseWorld();
            var d = mouse - GunPivot;
            if (d.magnitude > 0.6f) aimDir = d.normalized; // kursor di atas pemain: pakai arah terakhir
            bool devFire = false;
            if (DevCommands.AutoAim)
            {
                Enemy tgt = null; float bd = 12f;
                foreach (var e in Enemy.Alive)
                    if (e.Active && Vector2.Distance(e.transform.position, pos) < bd && !Physics2D.Linecast(pos, e.transform.position, Layers.WallMask)) { bd = Vector2.Distance(e.transform.position, pos); tgt = e; }
                Transform tt = tgt ? tgt.transform : null;
                if (!tt && Boss.I && Boss.I.Awake && !Boss.I.IsDead && !Physics2D.Linecast(pos, Boss.I.transform.position, Layers.WallMask)) tt = Boss.I.transform;
                if (tt) { aimDir = ((Vector2)tt.position - GunPivot).normalized; mouse = tt.position; devFire = true; }
            }
            aimPoint = (mouse - GunPivot).magnitude > 0.6f ? mouse : GunPivot + aimDir * 4f;

            moveInput = Controls.Move();
            sprinting = Controls.Sprint && moveInput.sqrMagnitude > 0.01f;

            // ganti senjata
            int k = Controls.WeaponKey();
            if (k >= 0 && k < WeaponCount) Equip((WeaponId)k);
            float sc = Controls.Scroll;
            if (Mathf.Abs(sc) > 0.1f) CycleWeapon(sc > 0 ? -1 : 1);
            if (Controls.NextWeapon) CycleWeapon(1); // Q: senjata berikutnya yang dimiliki

            // reload
            if (Controls.Reload) StartReload();
            if (reloadT > 0)
            {
                reloadT -= dt;
                if (reloadT <= 0) FinishReload();
            }
            if (autoReloadT > 0) { autoReloadT -= dt; if (autoReloadT <= 0) StartReload(); }

            // tembak
            var w = Def;
            bool pressed = Controls.FirePressed;
            if (pressed && cooldown > 0 && cooldown <= Balance.InputBuffer) bufferT = Balance.InputBuffer;
            bool want = devFire || (w.auto ? Controls.FireHeld : (pressed || bufferT > 0));
            if (want && cooldown <= 0 && switchT <= 0 && reloadT <= 0)
            {
                bufferT = 0;
                if (mag[(int)cur] > 0) Fire();
                else if (pressed)
                {
                    AudioManager.I.Play("sfx_dryfire");
                    HUD.I?.FlashAmmo();
                    cooldown = 0.25f;
                    if (reserve[(int)cur] != 0) autoReloadT = Balance.AutoReloadDelay;
                }
            }

            // granat
            if (Controls.Grenade && grenadeCd <= 0)
            {
                if (Run.grenades > 0)
                {
                    Run.grenades--;
                    HUD.I?.AmmoPop("-1", false, true);
                    grenadeCd = Balance.GrenadeCooldown;
                    rig.motion.Toss();
                    Grenade.Throw(pos + aimDir * 0.5f, mouse);
                }
                else { AudioManager.I.Play("sfx_ui_error", 0.6f); HUD.I?.Toast("GRANAT HABIS", UIKit.Red); grenadeCd = 0.4f; }
            }

            // peti
            NearCrate = null;
            float best = 1.7f;
            foreach (var c in Level.I.crates)
            {
                if (c.opened) continue;
                float dd = Vector2.Distance(c.transform.position, pos);
                if (dd < best) { best = dd; NearCrate = c; }
            }
            if (NearCrate && Controls.Interact) NearCrate.Open(pos);

            // animasi: kaki melangkah (mundur bila menjauhi arah bidik), badan, tangan & senjata
            if (Controls.FireHeld || devFire || reloadT > 0) lowerT = 0f;
            walkPh += dt * (Moving ? 11f : 1.6f);
            rig.Face(aimDir.x < 0);
            rig.motion.aiming = !(sprinting && lowerT > 0.45f); // lari: senjata diturunkan, terangkat lagi saat menembak
            rig.Tick(dt, aimPoint, rb.linearVelocity, Reloading ? ReloadProgress : -1f, 0f);

            if (Controls.NightVision) nightVision.Toggle(); // N

            // senter: F nyala/mati
            if (Controls.Flashlight)
            {
                torchOn = !torchOn;
                AudioManager.I.Play("sfx_ui_click", 0.8f);
                HUD.I?.Toast(torchOn ? "SENTER NYALA" : "SENTER MATI", UIKit.Grey);
            }
            UpdateTorch(dt);

            // detak jantung saat health < 25%
            heartT -= dt;
            if (hp < maxHp * 0.25f && heartT <= 0) { heartT = 1.0f; AudioManager.I.Play("sfx_heartbeat_low", 0.6f, 0f); }
            // darah menetes saat luka parah
            if (hp < maxHp * 0.35f)
            {
                dripT -= dt;
                if (dripT <= 0) { dripT = Random.Range(0.35f, 0.8f) * (hp < maxHp * 0.15f ? 0.5f : 1f); FX.I.BloodSplat(rb.position + new Vector2(Random.Range(-0.15f, 0.15f), -0.1f), false, 1f); }
            }
        }

        // Senter terpasang kaku di senjata: sumber cahayanya titik tanah yang di layar tepat berada di balik lensa, arahnya
        // ikut laras (hentakan tembakan, senjata diturunkan saat lari / reload), dan sesekali berkedip seperti baterai lemah.
        const float TorchPower = 4.8f, SpillPower = 1.5f, HazePower = 0.028f;
        void UpdateTorch(float dt)
        {
            float target = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg - 90f + Mathf.Clamp(rig.LampSway * 0.55f, -16f, 16f);
            torchAng = Mathf.SmoothDampAngle(torchAng, target, ref torchVel, 0.028f);
            float sway = Moving ? Mathf.Sin(walkPh * 0.5f) * 1.6f : Mathf.Sin(Time.time * 0.9f) * 0.5f;
            torch.transform.rotation = Quaternion.Euler(0, 0, torchAng + sway);
            // Cahaya 2D hidup di bidang tanah. Bila titik di balik lensa jatuh di dalam tembok/mobil (pemain mepet di depannya),
            // sumbernya ditahan di luar benda itu supaya bayangannya tetap benar; lensa & batang cahaya tetap di senjata.
            Vector2 body = rb.position, lens = rig.LampPoint, to = lens - body;
            float len = to.magnitude, free = 1f;
            if (len > 0.01f)
            {
                var hit = Physics2D.CircleCast(body, 0.09f, to / len, len, Layers.WallMask);
                if (hit) free = Mathf.Clamp01((hit.distance - 0.04f) / len);
            }
            torchOut = free < torchOut ? free : Mathf.MoveTowards(torchOut, free, dt * 5f);
            Vector2 src = body + to * torchOut;
            torch.transform.position = spill.transform.position = src;
            spill.transform.rotation = torch.transform.rotation;

            batteryT -= dt;
            if (batteryT <= 0) { batteryT = Random.Range(25f, 50f); batteryFlick = Random.Range(0.2f, 0.45f); }
            float k = 1f;
            if (batteryFlick > 0)
            {
                batteryFlick -= dt;
                k = Mathf.PerlinNoise(Time.time * 40f, 3f) > 0.45f ? 1f : 0.3f;
            }
            k *= 0.98f + Mathf.PerlinNoise(Time.time * 3f, 7f) * 0.04f;
            float on = torchOn ? k : 0f;
            float dim = 1f - 0.72f * NightVision.K; // penguat cahaya sudah menerangkan: senter diredam supaya tidak silau
            torch.intensity = TorchPower * on * dim;
            spill.intensity = SpillPower * on * dim;
            torch.volumeIntensity = HazePower * on * dim;
            aura.intensity = HospitalWorld.Blackout ? (torchOn ? 0.55f : 0.16f) : torchOn ? 1.35f : 0.5f; // listrik padam: hanya siluet tipis di sekitar badan
            aura.transform.position = Vector2.Lerp(body, lens, 0.45f); // cukup terang agar badan & senjata di tangan terbaca
            float beam = 3.4f;
            if (torchOn)
            {
                var bh = Physics2D.Raycast(src, aimDir, beam, Layers.WallMask);
                if (bh) beam = Mathf.Max(0f, bh.distance);
                if (torchOut < 0.98f) beam *= torchOut * torchOut;
            }
            rig.BeamSide = Mathf.Clamp01((Mathf.Abs(aimDir.x) - 0.2f) / 0.3f); // bidik lurus ke atas/bawah layar: batang gambar pudar (anti dobel)
            rig.Lamp(on, beam);
            // shader mobil/gerbang (DZCar) menyorot sisi yang menghadap senter, jadi bentuknya terasa pejal
            var dirv = torch.transform.up;
            Shader.SetGlobalVector(TorchPos, new Vector4(src.x, src.y, -1.0f, on));
            Shader.SetGlobalVector(TorchDir, new Vector4(dirv.x, dirv.y, 0f, torch.pointLightOuterRadius));
        }
        static readonly int TorchPos = Shader.PropertyToID("_DZTorch"), TorchDir = Shader.PropertyToID("_DZTorchDir");

        void FixedUpdate()
        {
            if (Dead || Evacuated || Game.I.State != GameState.Playing) { rb.linearVelocity = Vector2.zero; walkVel = Vector2.zero; return; }
            float speed = (sprinting ? Balance.SprintSpeed : Balance.WalkSpeed) * Run.MoveMul;
            walkVel = Vector2.MoveTowards(walkVel, moveInput * speed, Balance.Accel * Time.fixedDeltaTime);
            knockVel *= Mathf.Exp(-8f * Time.fixedDeltaTime);
            rb.linearVelocity = walkVel + knockVel;
        }

        // -------------------------------------------------------------- senjata
        void CycleWeapon(int dir)
        {
            int n = WeaponCount;
            for (int i = 1; i <= n; i++)
            {
                var w = (WeaponId)((((int)cur + dir * i) % n + n) % n);
                if (Run.Owns(w)) { Equip(w); return; }
            }
        }

        public bool Equip(WeaponId w)
        {
            if (w == cur || !Run.Owns(w)) return false;
            cur = w;
            switchT = Balance.SwitchTime;
            if (reloadT > 0) AudioManager.I.Stop("sfx_reload_"); // ganti senjata membatalkan isi ulang
            reloadT = 0; autoReloadT = -1;
            rig.Equip(w);
            AudioManager.I.Play("sfx_weapon_switch", 0.7f);
            return true;
        }

        void StartReload()
        {
            int i = (int)cur;
            var w = Def;
            if (reloadT > 0 || switchT > 0 || mag[i] >= w.mag || reserve[i] == 0) return;
            reloadDur = w.reload / Run.ReloadDiv;
            reloadT = reloadDur;
            autoReloadT = -1;
            string snd = "sfx_reload_" + w.key;
            if (cur == WeaponId.Shotgun)
            {   // suara & gerak tangan mengikuti jumlah selongsong yang benar-benar masuk (1 peluru = 1 kali dorong)
                int n = Mathf.Clamp(reserve[i] < 0 ? w.mag - mag[i] : Mathf.Min(w.mag - mag[i], reserve[i]), 1, 6);
                rig.motion.shells = n; snd += n;
            }
            AudioManager.I.Play(snd, 1f, 0.015f, null, w.reload / reloadDur);
        }

        void FinishReload()
        {
            int i = (int)cur;
            int need = Def.mag - mag[i];
            int take = reserve[i] < 0 ? need : Mathf.Min(need, reserve[i]);
            mag[i] += take;
            if (reserve[i] >= 0) reserve[i] -= take;
            if (cur == WeaponId.Shotgun)
                for (int s = 0; s < Mathf.Min(take, 4); s++) FX.I.EjectShell(rb.position, aimDir, 1);
        }

        // Laser bidik merah, khusus sniper: dari moncong lurus ke arah tembak, berhenti di zombie/tembok pertama.
        void LateUpdate()
        {
            if (!laser) return;
            bool on = cur == WeaponId.Sniper && !Dead && !Evacuated && Game.I.State == GameState.Playing
                && reloadT <= 0f && switchT <= 0f && rig.motion.aiming;
            if (!on) { laser.Hide(); return; }
            ShotLine(out var tip, out var from, out var dir);
            laser.Show(tip, from, dir, Def.range);
        }

        // moncong yang terlihat (tip), titik awal peluru, dan arah tembak. Bila moncong menembus tembok di dekat
        // pemain, peluru berangkat dari badan menuju kursor.
        void ShotLine(out Vector2 tip, out Vector2 from, out Vector2 dir)
        {
            Vector2 pos = rb.position;
            tip = from = rig.Muzzle; dir = aimDir;
            if (!Physics2D.Linecast(pos, from, Layers.WallMask)) return;
            from = pos;
            var d = aimPoint - pos;
            if (d.sqrMagnitude > 0.5f) dir = d.normalized;
        }

        static readonly List<RaycastHit2D> hitBuf = new List<RaycastHit2D>();
        static readonly HashSet<IDamageable> hitDone = new HashSet<IDamageable>();

        void Fire()
        {
            var w = Def;
            int i = (int)cur;
            mag[i]--;
            cooldown = 1f / (w.rate * Run.FireRateMul);
            lowerT = 0f;
            Vector2 pos = rb.position;
            // angkat senjata & bidik titik kursor sekarang juga, baru ambil posisi moncong
            rig.Face(aimDir.x < 0); rig.motion.aiming = true; rig.motion.Raise(); rig.Tick(0f, aimPoint, rb.linearVelocity, -1f, 0f);
            ShotLine(out var tip, out var muzzle, out var shotDir); // kilatan & jejak selalu keluar dari moncong (tip)
            float baseAng = Mathf.Atan2(shotDir.y, shotDir.x) * Mathf.Rad2Deg;
            float extra = sprinting ? Balance.SprintSpread : 0f;
            bool anyHit = false;
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true };
            for (int p = 0; p < w.pellets; p++)
            {
                float a = w.pellets > 1
                    ? baseAng + Mathf.Lerp(-w.cone / 2f, w.cone / 2f, p / (float)(w.pellets - 1)) + Random.Range(-w.spread, w.spread)
                    : baseAng + Random.Range(-(w.spread + extra), w.spread + extra);
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                // urutkan semua yang kena; peluru berhenti di dinding/prop atau setelah menembus 'pierce' musuh
                hitBuf.Clear(); hitDone.Clear();
                Physics2D.Raycast(muzzle, dir, filter, hitBuf, w.range);
                hitBuf.Sort((x, y) => x.distance.CompareTo(y.distance));
                Vector2 end = muzzle + dir * w.range;
                int pierced = 0;
                foreach (var hit in hitBuf)
                {
                    var dmg = hit.collider.GetComponentInParent<IDamageable>();
                    if (dmg is Player) continue;
                    if (dmg != null && (dmg is Enemy || dmg is Boss))
                    {
                        if (hitDone.Contains(dmg)) continue;
                        hitDone.Add(dmg);
                        dmg.TakeDamage(new DamageInfo { amount = w.damage * Run.DamageMul, from = pos, dir = dir, knock = w.knock });
                        anyHit = true;
                        if (++pierced >= w.pierce) { end = hit.point; break; }
                        continue;
                    }
                    if (hit.collider.isTrigger) continue;
                    end = hit.point;
                    if (dmg != null) dmg.TakeDamage(new DamageInfo { amount = w.damage * Run.DamageMul, from = pos, dir = dir, knock = w.knock });
                    else
                    {
                        FX.I.Dust(hit.point - dir * 0.05f);
                        if (p == 0 && Random.value < 0.5f) AudioManager.I.Play("sfx_hit_wall", 0.5f, 0.15f, hit.point);
                    }
                    break;
                }
                FX.I.Line(tip, end, w.tracer, w.pellets > 1 ? 0.6f / 16f : (w.pierce > 2 ? 1.6f : w.pierce > 1 ? 1.2f : 1f) / 16f, w.pellets > 1 ? 0.05f : (w.pierce > 2 ? 0.12f : 0.06f));
            }
            Mission.I.shotsFired++;
            if (anyHit) Mission.I.shotsHit++;
            rig.Shoot();
            bool quiet = rig.Silenced; // peredam: kilatan redup, suara pelan, zombie tidur yang jauh tidak bangun
            FX.I.LightFlash(tip, new Color(1f, 0.85f, 0.5f), quiet ? 1.6f : 3f, quiet ? 0.55f : 1.5f, w.lightTime);
            if (cur != WeaponId.Shotgun) FX.I.EjectShell(rig.Ejector, aimDir, w.shellKind);
            string fireKey = AudioManager.I.Clip("sfx_" + w.key + "_fire") ? "sfx_" + w.key + "_fire" : "sfx_" + w.Fx + "_fire"; // suara tiap senjata beda
            if (quiet) AudioManager.I.Play(fireKey, cur == WeaponId.Sniper ? 0.4f : 0.3f, 0.05f, null, 1.22f);
            else AudioManager.I.Play(fireKey, cur == WeaponId.Sniper || cur == WeaponId.Shotgun ? 1f : 0.85f, 0.05f);
            CameraRig.I.Shake(w.shakeAmp, w.shakeTime);
            Enemy.Noise(pos, quiet ? Balance.SilencedHear : Balance.HearRange);
            if (mag[i] == 0 && reserve[i] != 0) autoReloadT = Balance.AutoReloadDelay; // [usulan] auto-reload
        }

        // ------------------------------------------------------- health & pickup
        public void TakeDamage(DamageInfo d)
        {
            if (Dead || Evacuated || invulnT > 0 || PoliceStandoff.Scene || AirStrike.On || Cine) return; // kebal selama adegan: kamera sedang jauh
            float absorbed = Mathf.Min(armor, d.amount * 0.5f);
            armor -= absorbed;
            hp = Mathf.Max(0, hp - (d.amount - absorbed));
            invulnT = Balance.Invuln;
            if (d.knock > 0) knockVel += d.dir.normalized * d.knock * 8f;
            rig.Flash();
            HUD.I?.Hurt();
            AudioManager.I.Play("sfx_player_hurt", 0.9f);
            CameraRig.I.Shake(0.08f, 0.12f);
            FX.I.BloodHit(transform.position, d.dir);
            FX.I.BloodSplat(transform.position, false, 1f);
            FX.I.BloodSplat((Vector2)transform.position + d.dir.normalized * 0.5f, false, 0.6f);
            if (d.amount >= 15f) FX.I.BloodSplat(transform.position, true, 0.7f);
            if (bar) bar.Hit();
            if (hp <= 0) Die();
        }

        // adegan chapter 2: sembunyikan pemain (masih di dalam helikopter / lift gelap) dan pindahkan seketika
        public void CineHide(bool h)
        {
            hidden = h;
            visual.gameObject.SetActive(!h);
            var shadow = transform.Find("shadow"); if (shadow) shadow.gameObject.SetActive(!h);
            torch.enabled = spill.enabled = aura.enabled = !h;
            if (h) { rig.Lamp(0f, 0f); Shader.SetGlobalVector(TorchPos, Vector4.zero); }
            rb.simulated = !h;
            if (bar) bar.gameObject.SetActive(!h);
        }
        public void Teleport(Vector2 p)
        {
            rb.position = p; transform.position = p; rb.linearVelocity = Vector2.zero; walkVel = Vector2.zero; knockVel = Vector2.zero;
            CameraRig.I?.Snap(p);
        }
        public void Face(Vector2 dir) { if (dir.sqrMagnitude > 0.01f) aimDir = dir.normalized; }

        // Naik ke helikopter: pemain berlari ke pintu lalu menghilang ke dalam kabin.
        public void Board(Vector2 door)
        {
            if (Evacuated || Dead) return;
            Evacuated = true;
            rb.linearVelocity = Vector2.zero; walkVel = Vector2.zero; knockVel = Vector2.zero;
            rb.simulated = false;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
            BoardTo = door;
            if (bar) bar.gameObject.SetActive(false);
            rig.SetVisible(true);
        }

        void BoardStep(float dt)
        {
            if (Inside || dt <= 0f) return;
            Vector2 p = transform.position, d = BoardTo - p;
            float len = d.magnitude, v = Mathf.Max(6f, len / 0.8f);
            if (len > 0.12f)
            {
                var dir = d / len;
                transform.position = p + dir * Mathf.Min(len, v * dt);
                if (Mathf.Abs(dir.x) > 0.15f) rig.Face(dir.x < 0);
                rig.motion.aiming = false;
                rig.Tick(dt, p + dir * 4f, dir * v, -1f, 0f);
                return;
            }
            Inside = true;
            visual.gameObject.SetActive(false);
            var shadow = transform.Find("shadow"); if (shadow) shadow.gameObject.SetActive(false);
            torch.enabled = false; spill.enabled = false; aura.enabled = false; rig.Lamp(0f, 0f); Shader.SetGlobalVector(TorchPos, Vector4.zero);
        }

        void Die()
        {
            Dead = true;
            rb.linearVelocity = Vector2.zero;
            rig.Die();
            AudioManager.I.Play("sfx_player_death");
            FX.I.BloodSplat(transform.position, true);
            torch.intensity = 0.3f; spill.intensity = 0.1f; torchOn = false; nightVision.TurnOff(); Shader.SetGlobalVector(TorchPos, Vector4.zero);
            Mission.I.PlayerDied();
        }

        public bool Heal(float amount)
        {
            if (hp >= maxHp) return false;
            hp = Mathf.Min(maxHp, hp + amount);
            return true;
        }

        public bool AddArmor(float amount)
        {
            if (armor >= armorCap) return false;
            armor = Mathf.Min(armorCap, armor + amount);
            return true;
        }

        // Perbekalan boss: amunisi besar langsung masuk cadangan (senjata ikut diberikan bila belum punya).
        public void AddSupply(WeaponId w, int amount)
        {
            int i = (int)w;
            if (!Run.Owns(w)) { Run.Give(w); mag[i] = Balance.Weapons[i].mag; reserve[i] = 0; }
            if (reserve[i] < 0) return;
            reserve[i] += amount;
            HUD.I?.AmmoPop("+" + amount + " " + Balance.Weapons[i].name, true);
        }

        public void FillArmor()
        {
            armor = armorCap;
        }

        public bool Full(WeaponId w) => reserve[(int)w] >= Balance.Weapons[(int)w].maxReserve;

        // GDD 13.6: masuk ke senjata aktif; bila pistol, ke senjata dengan cadangan paling sedikit (%);
        // bila hanya punya pistol jadi +10 credit; bila semua penuh tidak diambil.
        public string AddAmmoPickup()
        {
            // masuk ke senjata aktif; kalau penuh, ke senjata (termasuk pistol) dengan cadangan paling sedikit (%)
            WeaponId target = cur;
            if (Full(cur))
            {
                float bestPct = 2f; bool found = false;
                for (int i = 0; i < WeaponCount; i++)
                {
                    var w = (WeaponId)i;
                    if (!Run.Owns(w) || Full(w)) continue;
                    float pct = reserve[i] / (float)Balance.Weapons[i].maxReserve;
                    if (pct < bestPct) { bestPct = pct; target = w; found = true; }
                }
                if (!found) return null;
            }
            return AddAmmo(target, Balance.Weapons[(int)target].pickupAmmo);
        }

        string AddAmmo(WeaponId w, int add)
        {
            int ti = (int)w;
            int before = reserve[ti];
            reserve[ti] = Mathf.Min(Balance.Weapons[ti].maxReserve, reserve[ti] + add);
            int got = reserve[ti] - before;
            HUD.I?.AmmoPop("+" + got + (w == cur ? "" : " " + Balance.Weapons[ti].name), true);
            return "+" + got + " " + Balance.Weapons[ti].name;
        }

        // Senjata yang ditemukan di peta: belum punya -> dapat senjata + amunisi awal dan langsung dipegang;
        // sudah punya -> jadi amunisi (2 kotak). Null bila cadangan penuh (tidak diambil).
        public string PickUpWeapon(WeaponId w)
        {
            var def = Balance.Weapons[(int)w];
            if (!Run.Owns(w))
            {
                Run.Give(w);
                int i = (int)w;
                mag[i] = def.mag;
                reserve[i] = Mathf.Min(def.maxReserve, Mathf.Max(reserve[i], 0) + def.startReserve);
                Equip(w);
                HUD.I?.AmmoPop("+" + (def.mag + reserve[i]), true);
                return "new";
            }
            if (Full(w)) return null;
            return AddAmmo(w, def.pickupAmmo * 2);
        }
    }
    // Bar darah (+armor) di atas kepala survivor. Selalu tampil tipis; menyala penuh, bergetar,
    // dan menyisakan jejak putih saat kena hit; berdenyut merah saat darah kritis.
    public class PlayerBar : MonoBehaviour
    {
        Player pl;
        SpriteRenderer bg, trail, fill, arBg, arFill;
        float shown = 1f, trailV = 1f, showT, shakeT;
        const float W = 1.25f, H = 0.14f, Y = 1.32f;
        static Sprite px;
        internal static void ResetStatics() { px = null; }

        public static PlayerBar Create(Player p)
        {
            if (!px) px = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0f, 0.5f), 4f);
            var go = new GameObject("HealthBar");
            go.transform.SetParent(p.transform, false);
            go.transform.localPosition = new Vector3(0, Y, 0);
            var b = go.AddComponent<PlayerBar>();
            b.pl = p;
            b.bg = b.Part("bg", -W / 2 - 0.0625f, 0, W + 0.125f, H + 0.125f, new Color(0.03f, 0.03f, 0.04f, 0.85f), 0);
            b.trail = b.Part("trail", -W / 2, 0, W, H, new Color(1f, 0.95f, 0.85f, 0.9f), 1);
            b.fill = b.Part("fill", -W / 2, 0, W, H, new Color(0.85f, 0.1f, 0.1f), 2);
            b.arBg = b.Part("arBg", -W / 2 - 0.0625f, -0.16f, W + 0.125f, 0.125f, new Color(0.03f, 0.03f, 0.04f, 0.8f), 0);
            b.arFill = b.Part("ar", -W / 2, -0.16f, W, 0.0625f, new Color(0.3f, 0.6f, 1f), 2);
            return b;
        }

        SpriteRenderer Part(string n, float x, float y, float w, float h, Color c, int o)
        {
            var sr = Art.MakeSprite(n, transform, px, Order.Overhead + 20 + o, Art.Unlit);
            sr.transform.localPosition = new Vector3(x, y, 0);
            sr.transform.localScale = new Vector3(w, h, 1);
            sr.color = c;
            return sr;
        }

        public void Hit() { showT = 2.5f; shakeT = 0.25f; }

        void LateUpdate()
        {
            if (!pl) return;
            float dt = Time.deltaTime;
            float v = Mathf.Clamp01(pl.hp / Mathf.Max(1f, pl.maxHp));
            if (v > shown) showT = Mathf.Max(showT, 1.2f); // disembuhkan
            shown = Mathf.MoveTowards(shown, v, dt * 3f);
            if (trailV < shown) trailV = shown; else if (showT < 2.0f) trailV = Mathf.MoveTowards(trailV, shown, dt * 0.8f);
            showT -= dt; shakeT -= dt;
            bool crit = v < 0.3f && !pl.Dead;
            float a = pl.Dead ? 0f : showT > 0 || crit ? 1f : 0.55f;

            fill.transform.localScale = new Vector3(W * shown, H, 1);
            trail.transform.localScale = new Vector3(W * trailV, H, 1);
            Color c = v > 0.6f ? new Color(0.35f, 0.85f, 0.3f) : v > 0.3f ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.9f, 0.12f, 0.1f);
            if (crit && Mathf.Repeat(Time.time * 3f, 1f) < 0.4f) c = Color.Lerp(c, Color.white, 0.5f);
            if (shakeT > 0) c = Color.Lerp(c, Color.white, shakeT * 2f);
            fill.color = new Color(c.r, c.g, c.b, a);
            trail.color = new Color(1f, 0.95f, 0.85f, 0.9f * a);
            bg.color = new Color(0.03f, 0.03f, 0.04f, 0.85f * a);

            float ar = pl.armorCap > 0 ? Mathf.Clamp01(pl.armor / pl.armorCap) : 0f;
            bool showAr = pl.armor > 0.5f;
            arBg.enabled = arFill.enabled = showAr;
            arFill.transform.localScale = new Vector3(W * ar, 0.0625f, 1);
            arFill.color = new Color(0.3f, 0.6f, 1f, a);
            arBg.color = new Color(0.03f, 0.03f, 0.04f, 0.8f * a);

            // getar saat kena hit (dalam kelipatan piksel 1/16)
            float sx = shakeT > 0 ? Mathf.Round(Random.Range(-1f, 1f)) / 16f : 0f;
            transform.localPosition = new Vector3(sx, Y, 0);
        }
    }
}
