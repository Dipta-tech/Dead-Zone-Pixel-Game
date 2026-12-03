using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Pemain: gerak WASD terpisah dari bidikan mouse, senjata hitscan, granat, health/armor (GDD 11–13).
    public class Player : MonoBehaviour, IDamageable
    {
        public static Player I;
        Rigidbody2D rb;
        Transform visual;
        SpriteRenderer sr, flashSr;
        SpriteAnim anim;
        Light2D torch, aura;

        public float hp, maxHp, armor, armorCap;
        public bool Dead;
        public readonly int[] mag = new int[3];
        public readonly int[] reserve = new int[3];
        public WeaponId cur = WeaponId.Pistol;
        public WeaponDef Def => Balance.Weapons[(int)cur];

        float cooldown, reloadT, reloadDur, switchT, invulnT, grenadeCd, bufferT, flashT, kickT, shootAnimT, autoReloadT = -1f, heartT;
        Vector2 aimDir = Vector2.right, walkVel, knockVel, moveInput;
        bool sprinting;
        public Crate NearCrate { get; private set; }
        public Vector2 AimDir => aimDir;
        public bool Reloading => reloadT > 0;
        public float ReloadProgress => reloadDur > 0 ? 1f - reloadT / reloadDur : 0f;
        public float SpreadDeg => Def.id == WeaponId.Shotgun ? Def.cone * 0.5f : Def.spread + (sprinting ? Balance.SprintSpread : 0f);
        public bool Moving => moveInput.sqrMagnitude > 0.01f;
        RunState Run => Game.I.run;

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
            sh.transform.localScale = Vector3.one * 0.55f;

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            sr = Art.MakeSprite("sprite", visual, null, Order.Player);
            flashSr = Art.MakeSprite("flash", sr.transform, null, Order.Player + 1, Art.Flash);
            flashSr.enabled = false;
            anim = sr.gameObject.AddComponent<SpriteAnim>();
            anim.target = sr;

            torch = LightKit.Make("Flashlight", transform, Light2D.LightType.Point);
            torch.pointLightOuterRadius = 9f; torch.pointLightInnerRadius = 1f;
            torch.pointLightOuterAngle = 70f; torch.pointLightInnerAngle = 30f;
            torch.intensity = 1.0f; torch.color = new Color(1f, 0.94f, 0.82f);
            aura = LightKit.Make("Aura", transform, Light2D.LightType.Point);
            aura.pointLightOuterRadius = 2.5f; aura.intensity = 0.5f; aura.color = new Color(0.85f, 0.9f, 1f);

            var run = Run;
            maxHp = run.MaxHP; hp = maxHp;
            armorCap = run.ArmorCap; armor = run.StartArmor;
            for (int i = 0; i < 3; i++)
            {
                var w = (WeaponId)i;
                mag[i] = run.Owns(w) ? Balance.Weapons[i].mag : 0;
                reserve[i] = run.Reserve(w);
            }
            cur = run.hasRifle ? WeaponId.Rifle : run.hasShotgun ? WeaponId.Shotgun : WeaponId.Pistol;
            anim.Play(Frames("idle"), 2f);
        }

        Sprite[] Frames(string a) => Art.Frames("player_" + Def.key + "_" + a);

        public void WriteBack(RunState run)
        {
            run.SetReserve(WeaponId.Shotgun, reserve[1]);
            run.SetReserve(WeaponId.Rifle, reserve[2]);
        }

        // ----------------------------------------------------------------- loop
        void Update()
        {
            if (Dead || Game.I.State != GameState.Playing) { moveInput = Vector2.zero; return; }
            float dt = Time.deltaTime;
            invulnT -= dt; cooldown -= dt; switchT -= dt; grenadeCd -= dt; bufferT -= dt; shootAnimT -= dt; kickT -= dt;
            if (flashT > 0) { flashT -= dt; flashSr.enabled = flashT > 0; flashSr.sprite = sr.sprite; }
            sr.enabled = invulnT <= 0 || Mathf.Repeat(Time.time * 10f, 1f) > 0.35f; // kedip 10 Hz saat kebal

            // bidik
            Vector2 pos = rb.position;
            var mouse = CameraRig.I.MouseWorld();
            var d = mouse - pos;
            if (d.magnitude > 0.9f) aimDir = d.normalized; // kursor di atas pemain: pakai arah terakhir
            bool devFire = false;
            if (DevCommands.AutoAim)
            {
                Enemy tgt = null; float bd = 12f;
                foreach (var e in Enemy.Alive)
                    if (e.Active && Vector2.Distance(e.transform.position, pos) < bd && !Physics2D.Linecast(pos, e.transform.position, Layers.WallMask)) { bd = Vector2.Distance(e.transform.position, pos); tgt = e; }
                Transform tt = tgt ? tgt.transform : null;
                if (!tt && Boss.I && Boss.I.Awake && !Boss.I.IsDead && !Physics2D.Linecast(pos, Boss.I.transform.position, Layers.WallMask)) tt = Boss.I.transform;
                if (tt) { aimDir = ((Vector2)tt.position - pos).normalized; mouse = pos + aimDir * 4f; devFire = true; }
            }
            float ang = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            visual.rotation = Quaternion.Euler(0, 0, ang);
            torch.transform.rotation = Quaternion.Euler(0, 0, ang - 90f);
            visual.localPosition = kickT > 0 ? (Vector3)(-aimDir * Def.kickPx / 16f) : Vector3.zero;

            moveInput = Controls.Move();
            sprinting = Controls.Sprint && moveInput.sqrMagnitude > 0.01f;

            // ganti senjata
            int k = Controls.WeaponKey();
            if (k >= 0) TrySwitch((WeaponId)k);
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

            // animasi
            if (reloadT > 0) anim.Play(Frames("reload"), 4f / Mathf.Max(0.1f, reloadDur), false);
            else if (shootAnimT > 0) anim.Play(Frames("shoot"), 20f, false);
            else if (Moving) { anim.Play(Frames("walk"), 8f); anim.speed = rb.linearVelocity.magnitude / Balance.WalkSpeed; }
            else { anim.Play(Frames("idle"), 2f); anim.speed = 1f; }

            // detak jantung saat health < 25%
            heartT -= dt;
            if (hp < maxHp * 0.25f && heartT <= 0) { heartT = 1.0f; AudioManager.I.Play("sfx_heartbeat_low", 0.6f, 0f); }
        }

        void FixedUpdate()
        {
            if (Dead || Game.I.State != GameState.Playing) { rb.linearVelocity = Vector2.zero; walkVel = Vector2.zero; return; }
            float speed = (sprinting ? Balance.SprintSpeed : Balance.WalkSpeed) * Run.MoveMul;
            walkVel = Vector2.MoveTowards(walkVel, moveInput * speed, Balance.Accel * Time.fixedDeltaTime);
            knockVel *= Mathf.Exp(-8f * Time.fixedDeltaTime);
            rb.linearVelocity = walkVel + knockVel;
        }

        // -------------------------------------------------------------- senjata
        void CycleWeapon(int dir)
        {
            for (int i = 1; i <= 3; i++)
            {
                var w = (WeaponId)(((int)cur + dir * i + 3) % 3);
                if (Run.Owns(w)) { TrySwitch(w); return; }
            }
        }

        void TrySwitch(WeaponId w)
        {
            if (w == cur || !Run.Owns(w)) return;
            cur = w;
            switchT = Balance.SwitchTime;
            reloadT = 0; autoReloadT = -1;
            AudioManager.I.Play("sfx_weapon_switch", 0.7f);
            anim.Play(Frames("idle"), 2f, true, true);
        }

        void StartReload()
        {
            int i = (int)cur;
            var w = Def;
            if (reloadT > 0 || switchT > 0 || mag[i] >= w.mag || reserve[i] == 0) return;
            reloadDur = w.reload / Run.ReloadDiv;
            reloadT = reloadDur;
            autoReloadT = -1;
            AudioManager.I.Play("sfx_reload_" + w.key, 0.8f, 0.02f, null, w.reload / reloadDur);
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

        void Fire()
        {
            var w = Def;
            int i = (int)cur;
            mag[i]--;
            cooldown = 1f / (w.rate * Run.FireRateMul);
            shootAnimT = 0.1f;
            kickT = 0.05f;
            Vector2 pos = rb.position;
            var perp = new Vector2(-aimDir.y, aimDir.x);
            Vector2 muzzle = pos + aimDir * (cur == WeaponId.Pistol ? 0.8f : 1.05f) - perp * 0.1f;
            if (Physics2D.Linecast(pos, muzzle, Layers.WallMask)) muzzle = pos;
            float baseAng = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            float extra = sprinting ? Balance.SprintSpread : 0f;
            bool anyHit = false;
            for (int p = 0; p < w.pellets; p++)
            {
                float a = w.pellets > 1
                    ? baseAng + Mathf.Lerp(-w.cone / 2f, w.cone / 2f, p / (float)(w.pellets - 1)) + Random.Range(-w.spread, w.spread)
                    : baseAng + Random.Range(-(w.spread + extra), w.spread + extra);
                var dir = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                var hit = Physics2D.Raycast(muzzle, dir, w.range, Layers.ShotMask);
                Vector2 end = hit.collider ? hit.point : muzzle + dir * w.range;
                FX.I.Line(muzzle, end, w.tracer, w.pellets > 1 ? 0.6f / 16f : 1f / 16f, w.pellets > 1 ? 0.05f : 0.06f);
                if (!hit.collider) continue;
                var dmg = hit.collider.GetComponentInParent<IDamageable>();
                if (dmg != null)
                {
                    dmg.TakeDamage(new DamageInfo { amount = w.damage * Run.DamageMul, from = pos, dir = dir, knock = w.knock });
                    if (dmg is Enemy || dmg is Boss) anyHit = true;
                }
                else
                {
                    FX.I.Dust(hit.point - dir * 0.05f);
                    if (p == 0 && Random.value < 0.5f) AudioManager.I.Play("sfx_hit_wall", 0.5f, 0.15f, hit.point);
                }
            }
            Mission.I.shotsFired++;
            if (anyHit) Mission.I.shotsHit++;
            FX.I.Anim("muzzle_" + w.key, muzzle, baseAng, 40f, Order.Fx + 3, Art.Additive, w.muzzleSize);
            FX.I.LightFlash(muzzle, new Color(1f, 0.85f, 0.5f), 3f, 1.5f, w.lightTime);
            if (cur != WeaponId.Shotgun) FX.I.EjectShell(pos + aimDir * 0.3f, aimDir, w.shellKind);
            AudioManager.I.Play("sfx_" + w.key + "_fire", 0.9f, 0.05f);
            CameraRig.I.Shake(w.shakeAmp, w.shakeTime);
            Enemy.Noise(pos, Balance.HearRange);
            if (mag[i] == 0 && reserve[i] != 0) autoReloadT = Balance.AutoReloadDelay; // [usulan] auto-reload
        }

        // ------------------------------------------------------- health & pickup
        public void TakeDamage(DamageInfo d)
        {
            if (Dead || invulnT > 0) return;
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
            FX.I.BloodSplat(transform.position, false, 0.5f);
            if (hp <= 0) Die();
        }

        void Die()
        {
            Dead = true;
            rb.linearVelocity = Vector2.zero;
            flashSr.enabled = false; sr.enabled = true;
            anim.speed = 1f;
            anim.Play(Art.Frames("player_death"), 5f, false, true);
            AudioManager.I.Play("sfx_player_death");
            FX.I.BloodSplat(transform.position, true);
            torch.intensity = 0.3f;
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

        // GDD 13.6: masuk ke senjata aktif; bila pistol, ke senjata dengan cadangan paling sedikit (%);
        // bila hanya punya pistol jadi +10 credit; bila semua penuh tidak diambil.
        public string AddAmmoPickup()
        {
            if (!Run.hasShotgun && !Run.hasRifle) { Mission.I.AddCredits(10, false); return "credit"; }
            WeaponId target = cur;
            if (cur == WeaponId.Pistol || Full(cur))
            {
                float bestPct = 2f; target = WeaponId.Pistol;
                foreach (var w in new[] { WeaponId.Shotgun, WeaponId.Rifle })
                {
                    if (!Run.Owns(w) || Full(w)) continue;
                    float pct = reserve[(int)w] / (float)Balance.Weapons[(int)w].maxReserve;
                    if (pct < bestPct) { bestPct = pct; target = w; }
                }
                if (target == WeaponId.Pistol) return null;
            }
            int add = target == WeaponId.Shotgun ? Balance.PickupShotgun : Balance.PickupRifle;
            int ti = (int)target;
            reserve[ti] = Mathf.Min(Balance.Weapons[ti].maxReserve, reserve[ti] + add);
            return "+" + add + " " + Balance.Weapons[ti].name;
        }

        bool Full(WeaponId w) => w == WeaponId.Pistol || reserve[(int)w] >= Balance.Weapons[(int)w].maxReserve;
    }
}
