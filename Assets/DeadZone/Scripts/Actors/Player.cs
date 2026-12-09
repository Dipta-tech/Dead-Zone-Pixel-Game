using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Pemain: gerak WASD terpisah dari bidikan mouse, senjata hitscan, granat, health/armor (GDD 11–13).
    // Tampilan v2: tentara berdiri (gaya 3/4) yang menghadap kiri/kanan, senjata dipegang dan berputar ke kursor.
    public class Player : MonoBehaviour, IDamageable
    {
        public static Player I;
        internal static void ResetStatics() { I = null; hitBuf.Clear(); hitDone.Clear(); }
        Rigidbody2D rb;
        Transform visual, gunT;
        SpriteRenderer sr, flashSr, gunSr;
        SpriteAnim anim;
        Light2D torch, spill, aura;
        bool torchOn = true;
        float torchAng, torchVel, walkPh, batteryT = 25f, batteryFlick;

        public float hp, maxHp, armor, armorCap;
        public bool Dead;
        PlayerBar bar;
        float dripT;
        public bool Evacuated; // sudah naik helikopter: tak terlihat, tak bisa diserang
        public static int WeaponCount => Balance.Weapons.Length;
        public readonly int[] mag = new int[Balance.Weapons.Length];
        public readonly int[] reserve = new int[Balance.Weapons.Length];
        public WeaponId cur = WeaponId.Pistol;
        public WeaponDef Def => Balance.Weapons[(int)cur];

        float cooldown, reloadT, reloadDur, switchT, invulnT, grenadeCd, bufferT, flashT, kickT, autoReloadT = -1f, heartT;
        Vector2 aimDir = Vector2.right, walkVel, knockVel, moveInput;
        bool sprinting;
        public Crate NearCrate { get; private set; }
        public Vector2 AimDir => aimDir;
        public bool Reloading => reloadT > 0;
        public float ReloadProgress => reloadDur > 0 ? 1f - reloadT / reloadDur : 0f;
        public float SpreadDeg => Def.id == WeaponId.Shotgun ? Def.cone * 0.5f : Def.spread + (sprinting ? Balance.SprintSpread : 0f);
        public bool Moving => moveInput.sqrMagnitude > 0.01f;
        RunState Run => Game.I.run;

        // posisi relatif pusat collider
        const float Feet = -0.45f;
        static readonly Vector2 Shoulder = new Vector2(0.1f, 0.42f);
        // Ranger kamuflase dari aset v3 (Tools/art/import_v3.ps1), PPU 48, kaki 3 piksel dari dasar.
        static Sprite[] Idle => Art.Strip("v3/hero_idle", 48f, 3);
        static Sprite[] Walk => Art.Strip("v3/hero_walk", 48f, 3);
        static Sprite[] DeathAnim => Art.Strip("v3/hero_death", 48f, 3);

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

        void OnDestroy() { if (I == this) I = null; }

        void Setup()
        {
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
            sr = Art.MakeSprite("sprite", visual, null, Order.Player);
            flashSr = Art.MakeSprite("flash", sr.transform, null, Order.Player + 1, Art.Flash);
            flashSr.enabled = false;
            anim = sr.gameObject.AddComponent<SpriteAnim>();
            anim.target = sr;

            gunT = new GameObject("Gun").transform;
            gunT.SetParent(transform, false);
            gunT.localPosition = Shoulder;
            gunSr = Art.MakeSprite("sprite", gunT, null, Order.Player + 1);

            gameObject.AddComponent<Billboard>().target = sr.transform;
            gameObject.AddComponent<Billboard>().target = gunSr.transform;
            var ds = gameObject.AddComponent<DepthSort>();
            ds.renderers = new[] { sr, flashSr, gunSr };
            ds.offsets = new[] { 0, 1, 1 };
            ds.feet = visual;

            // SENTER (3 lapis):
            //  1. sorot utama: kerucut 62 derajat, inti terang 22 derajat, jangkauan 11 unit, putih hangat,
            //     memunculkan BAYANGAN dari gedung/mobil dan kabut volumetrik tipis di dalam sorot.
            //  2. pendar samping: kerucut lebar 140 derajat, pendek & redup (cahaya bocor dari reflektor).
            //  3. aura: cahaya sekitar badan supaya karakter tetap terbaca di gelap.
            torch = LightKit.Make("Flashlight", transform, Light2D.LightType.Point);
            torch.transform.localPosition = Shoulder;
            torch.pointLightOuterRadius = 11f; torch.pointLightInnerRadius = 1.2f;
            torch.pointLightOuterAngle = 62f; torch.pointLightInnerAngle = 22f;
            torch.intensity = 1.25f; torch.color = new Color(1f, 0.95f, 0.84f);
            torch.falloffIntensity = 0.5f;
            torch.shadowsEnabled = true; torch.shadowIntensity = 0.92f; torch.shadowSoftness = 0.22f;
            torch.volumetricEnabled = true; torch.volumeIntensity = 0.06f;
            spill = LightKit.Make("FlashlightSpill", transform, Light2D.LightType.Point);
            spill.pointLightOuterRadius = 4.6f; spill.pointLightInnerRadius = 0.4f;
            spill.pointLightOuterAngle = 140f; spill.pointLightInnerAngle = 50f;
            spill.intensity = 0.3f; spill.color = new Color(1f, 0.93f, 0.8f); spill.falloffIntensity = 0.8f;
            aura = LightKit.Make("Aura", transform, Light2D.LightType.Point);
            aura.pointLightOuterRadius = 2.2f; aura.intensity = 0.38f; aura.color = new Color(0.78f, 0.86f, 1f);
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
            foreach (var w in new[] { WeaponId.Rifle, WeaponId.Smg, WeaponId.Shotgun, WeaponId.Sniper })
                if (run.Owns(w)) { cur = w; break; }
            gunSr.sprite = Art.Gun(Def);
            anim.Play(Idle, 3f);
        }

        public void WriteBack(RunState run)
        {
            for (int i = 0; i < WeaponCount; i++) run.SetReserve((WeaponId)i, reserve[i]);
        }

        Vector2 GunPivot => (Vector2)transform.position + new Vector2(sr && sr.flipX ? -Shoulder.x : Shoulder.x, Shoulder.y);

        // ----------------------------------------------------------------- loop
        void Update()
        {
            if (Dead || Evacuated || Game.I.State != GameState.Playing) { moveInput = Vector2.zero; return; }
            float dt = Time.deltaTime;
            invulnT -= dt; cooldown -= dt; switchT -= dt; grenadeCd -= dt; bufferT -= dt; kickT -= dt;
            if (flashT > 0) { flashT -= dt; flashSr.enabled = flashT > 0; flashSr.sprite = sr.sprite; flashSr.flipX = sr.flipX; }
            bool blink = invulnT <= 0 || Mathf.Repeat(Time.time * 10f, 1f) > 0.35f; // kedip 10 Hz saat kebal
            sr.enabled = blink; gunSr.enabled = blink;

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
                if (tt) { aimDir = ((Vector2)tt.position - GunPivot).normalized; mouse = pos + aimDir * 4f; devFire = true; }
            }
            UpdateGunVisual();

            moveInput = Controls.Move();
            sprinting = Controls.Sprint && moveInput.sqrMagnitude > 0.01f;

            // ganti senjata
            int k = Controls.WeaponKey();
            if (k >= 0 && k < WeaponCount) Equip((WeaponId)k);
            float sc = Controls.Scroll;
            if (Mathf.Abs(sc) > 0.1f) CycleWeapon(sc > 0 ? -1 : 1);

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

            // animasi badan: 2 pose langkah + ayunan badan prosedural
            float face = sr.flipX ? -1f : 1f;
            if (Moving)
            {
                float sp = Mathf.Clamp(rb.linearVelocity.magnitude / Balance.WalkSpeed, 0.5f, 1.6f);
                // badan tegak & diam, hanya kaki yang melangkah (6 frame siklus kaki)
                anim.Play(Walk, 10f);
                anim.speed = sp;
                walkPh += dt * 11f * sp;
                visual.localPosition = new Vector3(0, Feet, 0);
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
            }
            else
            {
                anim.Play(Idle, 3f); anim.speed = 1f;
                walkPh += dt * 1.6f;
                visual.localPosition = new Vector3(0, Feet, 0);
                visual.localScale = Vector3.one;
                visual.localRotation = Quaternion.identity;
            }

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

        // Badan menghadap kursor; senjata berputar di bahu, dibalik saat membidik ke kiri,
        // mundur sedikit saat menembak, dan menunduk saat reload.
        void UpdateGunVisual()
        {
            bool left = aimDir.x < 0;
            sr.flipX = left;
            flashSr.flipX = left;
            gunT.localPosition = new Vector3(left ? -Shoulder.x : Shoulder.x, Shoulder.y, 0);
            float ang = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            if (reloadT > 0)
            {
                float dip = Mathf.Sin(ReloadProgress * Mathf.PI) * 35f;
                ang += left ? dip : -dip;
            }
            gunT.localRotation = Quaternion.Euler(0, 0, ang);
            gunT.localScale = new Vector3(1f, left ? -1f : 1f, 1f);
            if (kickT > 0) gunT.localPosition -= (Vector3)(aimDir * Def.kickPx * 0.04f);
            torch.transform.localPosition = gunT.localPosition;
            // senjata di belakang badan saat membidik ke atas
            var ds = GetComponent<DepthSort>();
            if (ds) ds.offsets[2] = aimDir.y > 0.45f ? -1 : 1;
        }

        // Sorot senter sedikit tertinggal dari bidikan (terasa dipegang tangan), bergoyang saat berjalan,
        // dan sesekali berkedip seperti baterai yang mulai lemah.
        void UpdateTorch(float dt)
        {
            float target = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg - 90f;
            torchAng = Mathf.SmoothDampAngle(torchAng, target, ref torchVel, 0.06f);
            float sway = Moving ? Mathf.Sin(walkPh * 0.5f) * 2.2f : Mathf.Sin(Time.time * 0.9f) * 0.6f;
            torch.transform.rotation = Quaternion.Euler(0, 0, torchAng + sway);
            // Mode 3D: cahaya 2D hidup di bidang tanah. Sumber senter harus di tanah tempat pemain berdiri
            // (pusat collider, selalu di luar tembok), sedikit ke depan bidikan - bukan di "bahu" sprite yang
            // di dunia jatuh ~0,9 unit di belakang/di dalam gedung dan membuat bayangan berantakan.
            torch.transform.localPosition = View.On ? (Vector3)(aimDir * 0.12f) : (Vector3)Shoulder;
            spill.transform.localPosition = torch.transform.localPosition;
            spill.transform.rotation = torch.transform.rotation;

            batteryT -= dt;
            if (batteryT <= 0) { batteryT = Random.Range(18f, 40f); batteryFlick = Random.Range(0.25f, 0.6f); }
            float k = 1f;
            if (batteryFlick > 0)
            {
                batteryFlick -= dt;
                k = Mathf.PerlinNoise(Time.time * 40f, 3f) > 0.45f ? 1f : 0.15f;
            }
            k *= 0.97f + Mathf.PerlinNoise(Time.time * 3f, 7f) * 0.06f;
            float on = torchOn ? 1f : 0f;
            torch.intensity = 1.25f * k * on;
            spill.intensity = 0.3f * k * on;
            torch.volumeIntensity = 0.06f * k * on;
            aura.intensity = torchOn ? 0.38f : 0.22f;
        }

        Vector2 MuzzleWorld()
        {
            var w = Def;
            var local = new Vector2(w.muzzlePx.x, aimDir.x < 0 ? -w.muzzlePx.y : w.muzzlePx.y) / Balance.GunPPU;
            float a = Mathf.Atan2(aimDir.y, aimDir.x);
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return (Vector2)gunT.position + new Vector2(local.x * c - local.y * s, local.x * s + local.y * c);
        }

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
            reloadT = 0; autoReloadT = -1;
            gunSr.sprite = Art.Gun(Def);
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
            AudioManager.I.Play("sfx_reload_" + w.Fx, 0.8f, 0.02f, null, w.reload / reloadDur);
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

        static readonly List<RaycastHit2D> hitBuf = new List<RaycastHit2D>();
        static readonly HashSet<IDamageable> hitDone = new HashSet<IDamageable>();

        void Fire()
        {
            var w = Def;
            int i = (int)cur;
            mag[i]--;
            cooldown = 1f / (w.rate * Run.FireRateMul);
            kickT = 0.06f;
            Vector2 pos = rb.position;
            Vector2 muzzle = MuzzleWorld();
            if (Physics2D.Linecast(pos, muzzle, Layers.WallMask)) muzzle = pos;
            float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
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
                FX.I.Line(muzzle, end, w.tracer, w.pellets > 1 ? 0.6f / 16f : (w.pierce > 1 ? 1.6f : 1f) / 16f, w.pellets > 1 ? 0.05f : (w.pierce > 1 ? 0.12f : 0.06f));
            }
            Mission.I.shotsFired++;
            if (anyHit) Mission.I.shotsHit++;
            FX.I.Anim("muzzle_" + w.Fx, muzzle, baseAng, 40f, Order.Fx + 3, Art.Additive, w.muzzleSize);
            FX.I.LightFlash(muzzle, new Color(1f, 0.85f, 0.5f), 3f, 1.5f, w.lightTime);
            if (cur != WeaponId.Shotgun) FX.I.EjectShell(gunT.position, aimDir, w.shellKind);
            string fireKey = AudioManager.I.Clip("sfx_" + w.key + "_fire") ? "sfx_" + w.key + "_fire" : "sfx_" + w.Fx + "_fire"; // suara tiap senjata beda
            AudioManager.I.Play(fireKey, cur == WeaponId.Sniper || cur == WeaponId.Shotgun ? 1f : 0.85f, 0.05f);
            CameraRig.I.Shake(w.shakeAmp, w.shakeTime);
            Enemy.Noise(pos, Balance.HearRange);
            if (mag[i] == 0 && reserve[i] != 0) autoReloadT = Balance.AutoReloadDelay; // [usulan] auto-reload
        }

        // ------------------------------------------------------- health & pickup
        public void TakeDamage(DamageInfo d)
        {
            if (Dead || Evacuated || invulnT > 0) return;
            float absorbed = Mathf.Min(armor, d.amount * 0.5f);
            armor -= absorbed;
            hp = Mathf.Max(0, hp - (d.amount - absorbed));
            invulnT = Balance.Invuln;
            if (d.knock > 0) knockVel += d.dir.normalized * d.knock * 8f;
            flashT = 0.08f;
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

        // Naik ke helikopter: pemain berjalan ke pintu lalu menghilang ke dalam kabin.
        public void Board(Vector2 door)
        {
            if (Evacuated || Dead) return;
            Evacuated = true;
            rb.linearVelocity = Vector2.zero; walkVel = Vector2.zero; knockVel = Vector2.zero;
            rb.position = door; transform.position = door;
            visual.gameObject.SetActive(false);
            var shadow = transform.Find("shadow"); if (shadow) shadow.gameObject.SetActive(false);
            if (bar) bar.gameObject.SetActive(false);
            gunSr.enabled = false; flashSr.enabled = false;
            torch.enabled = false; spill.enabled = false; aura.enabled = false;
            foreach (var c in GetComponents<Collider2D>()) c.enabled = false;
        }

        void Die()
        {
            Dead = true;
            rb.linearVelocity = Vector2.zero;
            flashSr.enabled = false; sr.enabled = true;
            gunSr.enabled = false;
            anim.speed = 1f;
            visual.localRotation = Quaternion.identity; visual.localScale = Vector3.one;
            visual.localPosition = new Vector3(0, Feet, 0);
            anim.Play(DeathAnim, 7f, false, true);
            AudioManager.I.Play("sfx_player_death");
            FX.I.BloodSplat(transform.position, true);
            torch.intensity = 0.3f; spill.intensity = 0.1f; torchOn = false;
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
