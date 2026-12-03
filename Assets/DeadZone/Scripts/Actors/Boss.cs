using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Mutant Boss (GDD 15): Approach → Telegraph → Attack → Recovery, disela PhaseTransition di 66% dan 33%.
    public class Boss : MonoBehaviour, IDamageable
    {
        public static Boss I;
        enum S { Hidden, Intro, Approach, Telegraph, Charging, Recovery, Stunned, Phase, Dead }
        enum Atk { Punch, Charge, Slam }

        S state = S.Hidden;
        Atk atk;
        public float hp = Balance.BossHP;
        public float MaxHP => Balance.BossHP;
        public int phase = 1;
        public bool Awake => state != S.Hidden;
        public bool IsDead => state == S.Dead;
        public string StateName => state + " v=" + (rb ? rb.linearVelocity.magnitude.ToString("F1") : "-");
        public List<SpawnVent> vents;
        BossTrigger trig;
        readonly List<Enemy> summons = new List<Enemy>();
        readonly Queue<EnemyDef> summonQueue = new Queue<EnemyDef>();
        float t, cdT, summonT, flashT, chargeDist;
        int chargesLeft, pendingPhase;
        bool chargeHit;
        Vector2 lockedDir = Vector2.right, face = Vector2.left;
        Rigidbody2D rb;
        CircleCollider2D col;
        Transform visual;
        SpriteRenderer sr, flashSr, shadow;
        SpriteAnim anim;
        Telegraph tele;
        Light2D eyeGlow;

        float Speed => Balance.BossWalk * (phase >= 3 ? Balance.BossP3Speed : 1f);
        float ChargeSpeed => Balance.BossCharge * (phase >= 3 ? Balance.BossP3Speed : 1f);

        public static Boss Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("MutantBoss");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Enemy;
            var b = go.AddComponent<Boss>();
            b.rb = go.AddComponent<Rigidbody2D>();
            b.rb.gravityScale = 0; b.rb.freezeRotation = true; b.rb.mass = 50f;
            b.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            b.rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            b.col = go.AddComponent<CircleCollider2D>();
            b.col.radius = Balance.BossRadius;
            b.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            b.shadow.color = new Color(0, 0, 0, 0.6f);
            b.shadow.transform.localScale = Vector3.one * 2.6f;
            b.visual = new GameObject("Visual").transform;
            b.visual.SetParent(go.transform, false);
            b.sr = Art.MakeSprite("sprite", b.visual, Art.Frame("boss_walk", 0), Order.Boss);
            b.flashSr = Art.MakeSprite("flash", b.sr.transform, null, Order.Boss + 1, Art.Flash);
            b.flashSr.enabled = false;
            b.anim = b.sr.gameObject.AddComponent<SpriteAnim>();
            b.anim.target = b.sr;
            b.eyeGlow = LightKit.Make("EyeGlow", b.visual, Light2D.LightType.Point);
            b.eyeGlow.transform.localPosition = new Vector3(1.0f, 0, 0);
            b.eyeGlow.color = new Color(1f, 0.3f, 0.2f); b.eyeGlow.pointLightOuterRadius = 3f; b.eyeGlow.intensity = 0.8f;
            go.SetActive(false);
            I = b;
            return b;
        }

        void OnDestroy() { if (I == this) I = null; }

        public void Wake(BossTrigger trigger)
        {
            trig = trigger;
            gameObject.SetActive(true);
            state = S.Intro;
            t = Balance.BossIntro;
            face = ((Vector2)Player.I.transform.position - rb.position).normalized;
            visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg);
            anim.Play(Art.Frames("boss_roar"), 6f);
            FX.I.Anim("emerge", rb.position, 0, 8f, Order.Vent + 1, Art.Lit, 3f);
            for (int i = 0; i < 8; i++) FX.I.Dust(rb.position + Random.insideUnitCircle * 2.5f);
            AudioManager.I.Play("sfx_boss_roar", 1f, 0f);
            AudioManager.I.PlayMusic("mus_boss", false, 0.5f);
            CameraRig.I.Shake(0.3f, 1.2f);
            HUD.I?.Banner("MUTANT", UIKit.Magenta);
        }

        void Update()
        {
            if (state == S.Hidden || state == S.Dead || Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            var pl = Player.I;
            if (flashT > 0) { flashT -= dt; flashSr.enabled = flashT > 0; flashSr.sprite = sr.sprite; }
            if (state == S.Intro) sr.color = new Color(1, 1, 1, Mathf.Clamp01(1.2f - t / Balance.BossIntro));
            ProcessSummons(dt);
            if (!pl) return;
            Vector2 pos = rb.position, pp = pl.transform.position;
            Vector2 toP = (pp - pos).normalized;
            float edge = Vector2.Distance(pos, pp) - Balance.BossRadius - Balance.PlayerRadius;

            if (pendingPhase > 0 && (state == S.Approach || state == S.Recovery || state == S.Stunned)) BeginPhase();

            switch (state)
            {
                case S.Intro:
                    t -= dt;
                    if (t <= 0) { sr.color = Color.white; state = S.Approach; cdT = 1.0f; }
                    break;
                case S.Approach:
                    face = toP;
                    anim.Play(Art.Frames("boss_walk"), 5f);
                    cdT -= dt;
                    if (cdT <= 0 && !pl.Dead) ChooseAttack(edge, pos, pp, toP);
                    break;
                case S.Telegraph:
                    t -= dt;
                    if (t <= 0) Execute();
                    break;
                case S.Charging:
                    break;
                case S.Recovery:
                    t -= dt;
                    if (t <= 0) { state = S.Approach; cdT = phase >= 3 ? Balance.BossCooldownP3 : Balance.BossCooldown; }
                    break;
                case S.Stunned:
                    t -= dt;
                    anim.Play(Art.Frames("boss_stun"), 4f);
                    if (t <= 0) { state = S.Approach; cdT = 0.6f; }
                    break;
                case S.Phase:
                    t -= dt;
                    if (t <= 0) { state = S.Approach; cdT = 1.0f; }
                    break;
            }
            float ang = Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg;
            if (state != S.Charging) visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.Euler(0, 0, ang), 200f * dt);
        }

        void ChooseAttack(float edge, Vector2 pos, Vector2 pp, Vector2 toP)
        {
            bool los = !Physics2D.Linecast(pos, pp, Layers.WallMask);
            if (edge <= 1.6f) Begin(phase >= 2 && Random.value < 0.5f ? Atk.Slam : Atk.Punch, toP);
            else if (edge > 6f && los) { chargesLeft = phase >= 3 ? 1 : 0; Begin(Atk.Charge, toP); }
            else if (phase >= 2 && edge <= 6f && Random.value < 0.5f) Begin(Atk.Slam, toP);
            else cdT = 0.25f; // terus mendekat
        }

        void Begin(Atk a, Vector2 dir, float windOverride = -1f)
        {
            atk = a;
            lockedDir = dir;
            face = dir;
            visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            state = S.Telegraph;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 pos = rb.position;
            switch (a)
            {
                case Atk.Punch:
                    t = Balance.BossPunchWind;
                    tele = FX.I.Tele(1, pos, ang, new Vector2(Balance.BossPunchRadius, 0), t);
                    anim.Play(Art.Frames("boss_punch_wind"), 2f / t, false, true);
                    break;
                case Atk.Slam:
                    t = Balance.BossSlamWind;
                    tele = FX.I.Tele(2, pos, 0, new Vector2(Balance.BossSlamRadius + Balance.BossRadius * 0.3f, 0), t);
                    anim.Play(Art.Frames("boss_slam_wind"), 3f / t, false, true);
                    AudioManager.I.Play("sfx_boss_roar", 0.6f, 0.05f, pos, 1.2f);
                    break;
                case Atk.Charge:
                    t = windOverride > 0 ? windOverride : Balance.BossChargeWind;
                    var hit = Physics2D.CircleCast(pos, 1.0f, dir, Balance.BossChargeMax, Layers.WallMask);
                    float len = hit.collider ? hit.distance + 1.0f : Balance.BossChargeMax;
                    tele = FX.I.Tele(3, pos, ang, new Vector2(len, 3f), t);
                    anim.Play(Art.Frames("boss_charge_wind"), 2f / t, false, true);
                    AudioManager.I.Play("sfx_boss_charge_windup", 0.9f, 0.03f, pos);
                    break;
            }
        }

        void Execute()
        {
            var pl = Player.I;
            Vector2 pos = rb.position;
            switch (atk)
            {
                case Atk.Punch:
                    anim.Play(Art.Frames("boss_punch"), 10f, false, true);
                    AudioManager.I.Play("sfx_tank_slam", 0.8f, 0.05f, pos, 0.8f);
                    CameraRig.I.Shake(0.12f, 0.15f);
                    if (pl && !pl.Dead)
                    {
                        Vector2 d = (Vector2)pl.transform.position - pos;
                        if (d.magnitude - Balance.PlayerRadius <= Balance.BossPunchRadius && Vector2.Angle(lockedDir, d) <= 60f)
                            pl.TakeDamage(new DamageInfo { amount = Balance.BossPunchDmg, from = pos, dir = d.normalized, knock = Balance.BossPunchPush });
                    }
                    state = S.Recovery; t = Balance.BossPunchRecover;
                    break;
                case Atk.Slam:
                    anim.Play(Art.Frames("boss_slam"), 8f, false, true);
                    AudioManager.I.Play("sfx_boss_slam", 1f, 0.03f);
                    CameraRig.I.Shake(0.35f, 0.35f);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i / 14f * Mathf.PI * 2f;
                        var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        FX.I.Anim("dust", pos + dir * 2.5f, Random.Range(0, 360f), 10f, Order.Fx, Art.Lit, 2f, null, dir * 3f, 4f);
                    }
                    float reach = Balance.BossSlamRadius + Balance.BossRadius * 0.3f;
                    if (pl && !pl.Dead && Vector2.Distance(pl.transform.position, pos) - Balance.PlayerRadius <= reach)
                        pl.TakeDamage(new DamageInfo { amount = Balance.BossSlamDmg, from = pos, dir = ((Vector2)pl.transform.position - pos).normalized, knock = Balance.BossSlamPush });
                    foreach (var c in Physics2D.OverlapCircleAll(pos, reach, 1 << Layers.Prop))
                        c.GetComponentInParent<Barrel>()?.TakeDamage(new DamageInfo { amount = 999, from = pos, explosion = true });
                    state = S.Recovery; t = Balance.BossSlamRecover;
                    break;
                case Atk.Charge:
                    anim.Play(Art.Frames("boss_charge"), 10f);
                    state = S.Charging;
                    chargeDist = 0; chargeHit = false;
                    break;
            }
            if (tele) tele.Stop();
        }

        void FixedUpdate()
        {
            if (state == S.Hidden || state == S.Dead) return;
            if (Game.I.State != GameState.Playing) { rb.linearVelocity = Vector2.zero; return; }
            var pl = Player.I;
            float dt = Time.fixedDeltaTime;
            if (state == S.Approach && pl)
            {
                Vector2 pos = rb.position, pp = pl.transform.position;
                float edge = Vector2.Distance(pos, pp) - Balance.BossRadius - Balance.PlayerRadius;
                Vector2 dir = Physics2D.CircleCast(pos, Balance.BossRadius * 0.9f, (pp - pos).normalized, Vector2.Distance(pos, pp), Layers.WallMask)
                    ? Level.I.bossFlow.Dir(pos) : (pp - pos).normalized;
                if (dir == Vector2.zero) dir = (pp - pos).normalized;
                dir = Steer(pos, dir);
                rb.linearVelocity = edge > 1.0f ? dir * Speed : Vector2.zero;
            }
            else if (state == S.Charging)
            {
                Vector2 pos = rb.position;
                float step = ChargeSpeed * dt;
                var hit = Physics2D.CircleCast(pos, Balance.BossRadius * 0.85f, lockedDir, step + 0.1f, Layers.WallMask | (1 << Layers.Prop));
                if (hit.collider)
                {
                    var barrel = hit.collider.GetComponentInParent<Barrel>();
                    if (barrel) barrel.TakeDamage(new DamageInfo { amount = 999, from = pos, explosion = true });
                    else { Stun(); return; }
                }
                rb.linearVelocity = lockedDir * ChargeSpeed;
                chargeDist += step;
                if (pl && !pl.Dead && !chargeHit && Vector2.Distance(pl.transform.position, pos) <= Balance.BossRadius + Balance.PlayerRadius + 0.3f)
                {
                    chargeHit = true;
                    var side = (Vector2)pl.transform.position - pos;
                    pl.TakeDamage(new DamageInfo { amount = Balance.BossChargeDmg, from = pos, dir = (lockedDir + side.normalized).normalized, knock = Balance.BossChargePush });
                }
                if (chargeDist >= Balance.BossChargeMax) EndCharge();
            }
            else rb.linearVelocity = Vector2.zero;
        }

        // Badan boss besar: cari arah bebas di sekitar arah flow field agar tidak tersangkut di sudut.
        static readonly float[] SteerAngles = { 0f, 35f, -35f, 70f, -70f, 105f, -105f };
        Vector2 Steer(Vector2 pos, Vector2 dir)
        {
            foreach (var a in SteerAngles)
            {
                var d = (Vector2)(Quaternion.Euler(0, 0, a) * dir);
                if (!Physics2D.CircleCast(pos, Balance.BossRadius * 0.95f, d, 0.7f, Layers.WallMask | (1 << Layers.Prop))) return d;
            }
            return dir;
        }

        void EndCharge()
        {
            rb.linearVelocity = Vector2.zero;
            if (chargesLeft > 0 && Player.I && !Player.I.Dead)
            {
                chargesLeft--;
                Begin(Atk.Charge, ((Vector2)Player.I.transform.position - rb.position).normalized, Balance.BossChargeWind2);
                return;
            }
            state = S.Recovery; t = Balance.BossChargeRecover;
        }

        void Stun()
        {
            rb.linearVelocity = Vector2.zero;
            AudioManager.I.Play("sfx_boss_charge_impact", 1f, 0.03f);
            CameraRig.I.Shake(0.3f, 0.3f);
            for (int i = 0; i < 6; i++) FX.I.Dust(rb.position + lockedDir * 1.6f + Random.insideUnitCircle);
            chargesLeft = 0;
            state = S.Stunned; t = Balance.BossStun;
            HUD.I?.Toast("MUTANT PINGSAN!", UIKit.Amber);
        }

        void BeginPhase()
        {
            int target = pendingPhase;
            pendingPhase = target == 2 && hp <= MaxHP * 0.33f ? 3 : 0;
            phase = target;
            state = S.Phase; t = Balance.BossPhaseTime;
            anim.Play(Art.Frames("boss_roar"), 6f);
            AudioManager.I.Play("sfx_boss_roar");
            CameraRig.I.Shake(0.25f, 1.0f);
            int w = target == 2 ? Level.I.data.summon66[0] : Level.I.data.summon33[0];
            int q = target == 2 ? Level.I.data.summon66[1] : Level.I.data.summon33[1];
            for (int i = 0; i < w; i++) summonQueue.Enqueue(Balance.Walker);
            for (int i = 0; i < q; i++) summonQueue.Enqueue(Balance.Runner);
            summonT = 0.6f;
            HUD.I?.Banner(target == 3 ? "MUTANT MENGAMUK!" : "BANTUAN DATANG!", UIKit.Magenta);
        }

        void ProcessSummons(float dt)
        {
            if (summonQueue.Count == 0 || vents == null || vents.Count == 0) return;
            summonT -= dt;
            if (summonT > 0) return;
            var pl = Player.I;
            var ok = vents.FindAll(v => !pl || Vector2.Distance(v.transform.position, pl.transform.position) > Balance.SpawnMinDist);
            if (ok.Count == 0) { summonT = 0.3f; return; }
            summons.Add(Enemy.Spawn(summonQueue.Dequeue(), ok[Random.Range(0, ok.Count)].transform.position, true));
            summonT = 0.3f;
        }

        public void TakeDamage(DamageInfo d)
        {
            if (state == S.Hidden || state == S.Dead || state == S.Intro || state == S.Phase) return;
            hp -= d.amount;
            flashT = 0.06f;
            FX.I.BloodHit((Vector2)transform.position - d.dir * 1.2f, d.dir);
            FX.I.BloodSplat((Vector2)transform.position + d.dir * 1.5f, false, 0.25f);
            AudioManager.I.Play("sfx_hit_flesh", 0.5f, 0.12f, transform.position, 0.8f);
            if (phase == 1 && hp <= MaxHP * 0.66f && pendingPhase == 0) pendingPhase = 2;
            else if (phase == 2 && hp <= MaxHP * 0.33f && pendingPhase == 0) pendingPhase = 3;
            if (hp <= 0) Die();
        }

        void Die()
        {
            hp = 0;
            state = S.Dead;
            if (tele) tele.Stop();
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            col.enabled = false;
            flashSr.enabled = false;
            shadow.enabled = false;
            eyeGlow.intensity = 0;
            summonQueue.Clear();
            anim.Play(Art.Frames("boss_death"), 8f / 2.5f, false, true);
            AudioManager.I.Play("sfx_boss_death");
            AudioManager.I.StopMusic();
            CameraRig.I.Shake(0.3f, 2.0f);
            for (int i = 0; i < 6; i++)
            {
                var p = rb.position + Random.insideUnitCircle * 2.5f;
                Game.I.Delay(i * 0.35f, () => { FX.I.BloodSplat(p, true); FX.I.BloodHit(p, Random.insideUnitCircle.normalized); });
            }
            foreach (var e in summons) if (e && !e.IsDead) e.Kill(); // [usulan] musuh panggilan ikut mati
            trig?.Release();
            Mission.I.OnBossDied(this);
            anim.onDone = () => FX.I.Decal(sr.sprite, transform.position, visual.eulerAngles.z, Order.Corpse);
        }
    }
}
