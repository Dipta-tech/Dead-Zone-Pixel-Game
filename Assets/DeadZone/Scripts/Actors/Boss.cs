using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Mutant Boss (GDD 15): Approach → Telegraph → Attack → Recovery, disela PhaseTransition di 66% dan 33%.
    public class Boss : MonoBehaviour, IDamageable
    {
        public static Boss I;
        internal static void ResetStatics() { I = null; }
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
        AlienLegs legs;

        BoxCollider2D hurtbox;
        const float Feet = -1.15f, Height = 4.6f;
        public float lashT; public Vector2 lashDir = Vector2.right; public bool slamming; // dibaca AlienLegs (tentakel)

        // Alien Induk (Tools/art/make_monsters.ps1): badan 128 px, PPU 26 (~4,9 unit), dasar 6 px dari bawah frame.
        static readonly System.Collections.Generic.Dictionary<string, string> Map = new System.Collections.Generic.Dictionary<string, string>
            { { "walk", "idle" }, { "hurt", "roar" }, { "windup", "wind" }, { "attack", "attack" }, { "jump", "jump" }, { "run", "run" }, { "death", "death" } };
        static Sprite[] A(string a) => Art.Strip("v3/monsters/alien_" + Map[a], 26f, 6);
        static Sprite[] Walk => A("walk");
        static Sprite[] Roar => A("hurt");
        static Sprite[] Wind => A("windup");
        static Sprite[] Hit => A("attack");
        static Sprite[] SlamWind => Art.Sub(A("jump"), 0, 3);
        static Sprite[] SlamHit => Art.Sub(A("jump"), 3, 4);
        static Sprite[] Charge => A("run");
        static Sprite[] Death => A("death");

        void Face(Vector2 d)
        {
            if (Mathf.Abs(d.x) > 0.08f) sr.flipX = d.x < 0;
            flashSr.flipX = sr.flipX;
            eyeGlow.transform.localPosition = new Vector3(0, Height * 0.55f, 0);
        }

        float Speed => Balance.BossWalk * (phase >= 3 ? Balance.BossP3Speed : 1f);
        float ChargeSpeed => Balance.BossCharge * (phase >= 3 ? Balance.BossP3Speed : 1f);

        public static Boss Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("AlienInduk");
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
            b.shadow.transform.localPosition = new Vector3(0, Feet, 0);
            b.shadow.transform.localScale = new Vector3(5.5f, 2.4f, 1f);
            b.visual = new GameObject("Visual").transform;
            b.visual.SetParent(go.transform, false);
            b.visual.localPosition = new Vector3(0, Feet, 0);
            b.sr = Art.MakeSprite("sprite", b.visual, Walk.Length > 0 ? Walk[0] : null, Order.Boss);
            b.flashSr = Art.MakeSprite("flash", b.sr.transform, null, Order.Boss + 1, Art.Flash);
            b.flashSr.enabled = false;
            b.anim = b.sr.gameObject.AddComponent<SpriteAnim>();
            b.anim.target = b.sr;
            b.eyeGlow = LightKit.Make("EyeGlow", b.visual, Light2D.LightType.Point);
            b.eyeGlow.color = new Color(0.75f, 1f, 0.3f); b.eyeGlow.pointLightOuterRadius = 4.5f; b.eyeGlow.intensity = 1.0f;
            var aura = LightKit.Make("AlienAura", go.transform, Light2D.LightType.Point);
            aura.color = new Color(0.7f, 0.25f, 1f); aura.pointLightOuterRadius = 7f; aura.intensity = 0.55f; aura.falloffIntensity = 0.6f;
            go.AddComponent<Billboard>().target = b.sr.transform;
            b.legs = AlienLegs.Create(b, b.sr);
            var hb = new GameObject("Hurtbox");
            hb.layer = Layers.Enemy;
            hb.transform.SetParent(go.transform, false);
            b.hurtbox = hb.AddComponent<BoxCollider2D>();
            b.hurtbox.isTrigger = true;
            b.hurtbox.size = new Vector2(3.6f, Height * 0.8f);
            b.hurtbox.offset = new Vector2(0, Feet + Height * 0.47f);
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = new[] { b.sr, b.flashSr };
            ds.offsets = new[] { 0, 1 };
            ds.feet = b.visual;
            b.Face(Vector2.left);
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
            Face(face);
            anim.Play(Roar, 8f);
            FX.I.Anim("emerge", rb.position, 0, 8f, Order.Vent + 1, Art.Lit, 3f);
            for (int i = 0; i < 8; i++) FX.I.Dust(rb.position + Random.insideUnitCircle * 2.5f);
            AudioManager.I.Play("sfx_boss_roar", 1f, 0f);
            AudioManager.I.PlayMusic("mus_boss", false, 0.5f);
            CameraRig.I.Shake(0.3f, 1.2f);
            HUD.I?.Banner("BOSS ZOMBIE!", new Color(0.8f, 0.4f, 1f));
        }

        void Update()
        {
            if (state == S.Hidden || state == S.Dead || Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            lashT -= dt;
            var pl = Player.I;
            if (flashT > 0) { flashT -= dt; flashSr.enabled = flashT > 0; flashSr.sprite = sr.sprite; flashSr.flipX = sr.flipX; }
            if (state == S.Intro) sr.color = new Color(1, 1, 1, Mathf.Clamp01(1.2f - t / Balance.BossIntro));
            PeriodicSummon(dt);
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
                    anim.Play(Walk, 7f);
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
                    anim.Play(Roar, 5f);
                    if (t <= 0) { state = S.Approach; cdT = 0.6f; }
                    break;
                case S.Phase:
                    t -= dt;
                    if (t <= 0) { state = S.Approach; cdT = 1.0f; }
                    break;
            }
            if (state != S.Charging) Face(face);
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
            Face(dir);
            state = S.Telegraph;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Vector2 pos = rb.position;
            switch (a)
            {
                case Atk.Punch:
                    t = Balance.BossPunchWind;
                    tele = FX.I.Tele(1, pos, ang, new Vector2(Balance.BossPunchRadius, 0), t);
                    anim.Play(Wind, Wind.Length / t, false, true);
                    break;
                case Atk.Slam:
                    slamming = true;
                    t = Balance.BossSlamWind;
                    tele = FX.I.Tele(2, pos, 0, new Vector2(Balance.BossSlamRadius + Balance.BossRadius * 0.3f, 0), t);
                    anim.Play(SlamWind, SlamWind.Length / t, false, true);
                    AudioManager.I.Play("sfx_boss_roar", 0.6f, 0.05f, pos, 1.2f);
                    break;
                case Atk.Charge:
                    t = windOverride > 0 ? windOverride : Balance.BossChargeWind;
                    var hit = Physics2D.CircleCast(pos, 1.0f, dir, Balance.BossChargeMax, Layers.WallMask);
                    float len = hit.collider ? hit.distance + 1.0f : Balance.BossChargeMax;
                    tele = FX.I.Tele(3, pos, ang, new Vector2(len, 3f), t);
                    anim.Play(Wind, Wind.Length / t, false, true);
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
                    lashT = 0.45f; lashDir = lockedDir;
                    anim.Play(Hit, 12f, false, true);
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
                    slamming = false; lashT = 0.35f;
                    anim.Play(SlamHit, 12f, false, true);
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
                    anim.Play(Charge, 18f);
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
            HUD.I?.Toast("BOSS ZOMBIE PINGSAN! TEMBAK SEKARANG!", UIKit.Amber);
        }

        void BeginPhase()
        {
            int target = pendingPhase;
            pendingPhase = target == 2 && hp <= MaxHP * 0.33f ? 3 : 0;
            phase = target;
            state = S.Phase; t = Balance.BossPhaseTime;
            anim.Play(Roar, 8f);
            AudioManager.I.Play("sfx_boss_roar");
            CameraRig.I.Shake(0.25f, 1.0f);
            int w = Mathf.CeilToInt((target == 2 ? Level.I.data.summon66[0] : Level.I.data.summon33[0]) * Balance.BossSummonMul);
            int q = Mathf.CeilToInt((target == 2 ? Level.I.data.summon66[1] : Level.I.data.summon33[1]) * Balance.BossSummonMul);
            if (target == 3) summonQueue.Enqueue(Balance.Tank);
            periodicT = target == 3 ? Balance.BossSummonEveryP3 : Balance.BossSummonEvery;
            for (int i = 0; i < w; i++) summonQueue.Enqueue(Balance.Walker);
            for (int i = 0; i < q; i++) summonQueue.Enqueue(Balance.Runner);
            summonT = 0.6f;
            HUD.I?.Banner(target == 3 ? "BOSS ZOMBIE MENGAMUK! MEMANGGIL PASUKAN!" : "BOSS ZOMBIE MEMANGGIL PASUKAN!", new Color(0.8f, 0.4f, 1f));
        }

        float periodicT;
        // fase 2-3: boss memanggil pasukan tambahan secara berkala
        void PeriodicSummon(float dt)
        {
            if (phase < 2 || state == S.Phase || state == S.Intro) return;
            periodicT -= dt;
            if (periodicT > 0) return;
            periodicT = phase >= 3 ? Balance.BossSummonEveryP3 : Balance.BossSummonEvery;
            int alive = 0;
            foreach (var e in Enemy.Alive) if (e.Active) alive++;
            if (alive > 30) return;
            int n = phase >= 3 ? 5 : 3;
            for (int i = 0; i < n; i++) summonQueue.Enqueue(i % 2 == 0 ? Balance.Runner : Balance.Walker);
            if (phase >= 3) summonQueue.Enqueue(Random.value < 0.5f ? Balance.Bloater : Balance.Crawler);
            AudioManager.I.Play("sfx_boss_roar", 0.7f, 0.05f);
            HUD.I?.Toast("BOSS ZOMBIE MEMANGGIL PASUKAN!", new Color(0.8f, 0.4f, 1f));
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
            hurtbox.enabled = false;
            flashSr.enabled = false;
            shadow.enabled = false;
            eyeGlow.intensity = 0;
            summonQueue.Clear();
            anim.Play(Death, Death.Length / 2.5f, false, true);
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
            anim.onDone = () => { var c = FX.I.Decal(sr.sprite, visual.position, 0f, Order.Corpse); c.flipX = sr.flipX; };
            // hadiah: perbekalan besar untuk bertahan 60 detik menunggu helikopter
            var center = rb.position;
            void Drop(int i, int n, PickupKind k, int amount, WeaponId w = WeaponId.Pistol)
            {
                float a = i / (float)n * Mathf.PI * 2f + 0.3f;
                var spot = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(2.2f, 3.2f);
                var c = Level.Cell(spot);
                if (Level.IsSolidChar(Level.I.At(c.x, c.y))) spot = center + Random.insideUnitCircle;
                Pickup.Create(Level.I.transform, spot, k, amount, true, center, w);
            }
            Drop(0, 8, PickupKind.Supply, 500, WeaponId.Rifle);
            Drop(1, 8, PickupKind.Supply, 150, WeaponId.Shotgun);
            Drop(2, 8, PickupKind.Supply, 90, WeaponId.Sniper);
            Drop(3, 8, PickupKind.ArmorMax, 0);
            Drop(4, 8, PickupKind.Grenade, 20);
            Drop(5, 8, PickupKind.BigHealth, 0);
            Drop(6, 8, PickupKind.BigHealth, 0);
            Drop(7, 8, PickupKind.Health, 0);
            HUD.I?.Toast("PERBEKALAN JATUH: 500 PELURU AR, 150 SHOTGUN, 90 SNIPER, ARMOR MAX, 20 GRANAT", UIKit.Amber);
        }
    }
    // 6 kaki tentakel Alien Induk: rantai segmen di tanah yang berayun bergantian saat berjalan (tripod),
    // menyabet ke arah serangan, terangkat lalu menghantam saat slam, dan lemas saat mati.
    public class AlienLegs : MonoBehaviour
    {
        const int Legs = 6, Segs = 12;
        static readonly float[] BaseAng = { 18f, 62f, 118f, 162f, 228f, 312f };
        Boss boss;
        SpriteRenderer body;
        Rigidbody2D rb;
        readonly SpriteRenderer[,] seg = new SpriteRenderer[Legs, Segs];
        readonly float[] curl = new float[Legs];
        float walkPh, deadT;
        Vector2 lastPos;
        const float RootY = -0.75f, Len = 4.2f;

        public static AlienLegs Create(Boss b, SpriteRenderer body)
        {
            var l = b.gameObject.AddComponent<AlienLegs>();
            l.boss = b; l.body = body; l.rb = b.GetComponent<Rigidbody2D>();
            var spr = Art.Image("v3/monsters/tentacle", 24f, new Vector2(0.5f, 0.5f));
            for (int i = 0; i < Legs; i++)
            {
                var root = new GameObject("Tentacle" + i).transform;
                root.SetParent(b.transform, false);
                for (int k = 0; k < Segs; k++)
                {
                    var sr = Art.MakeSprite("seg", root, spr, Order.Boss - 2, Art.Lit);
                    l.seg[i, k] = sr;
                }
                l.curl[i] = Random.Range(-1f, 1f);
            }
            l.lastPos = b.transform.position;
            return l;
        }

        void LateUpdate()
        {
            if (!boss) return;
            float dt = Time.deltaTime;
            Vector2 pos = transform.position;
            float moved = (pos - lastPos).magnitude;
            lastPos = pos;
            bool dead = boss.IsDead;
            if (dead) deadT += dt;
            float moveK = Mathf.Clamp01(moved / Mathf.Max(0.0001f, dt) / 2.5f);
            walkPh += moved * 2.4f + dt * 0.9f;
            int bo = body ? body.sortingOrder : Order.Boss;
            float lashAng = Mathf.Atan2(boss.lashDir.y, boss.lashDir.x) * Mathf.Rad2Deg;
            float limp = Mathf.Clamp01(deadT / 1.2f);
            for (int i = 0; i < Legs; i++)
            {
                int group = i % 2;
                float swing = Mathf.Sin(walkPh + group * Mathf.PI) * 24f * moveK;
                float lift = Mathf.Max(0f, Mathf.Sin(walkPh + group * Mathf.PI)) * moveK;
                float a = BaseAng[i] + swing;
                float len = Len;
                // menyabet: 2 tentakel terdekat dengan arah serangan meluncur lurus ke target
                if (boss.lashT > 0f && !dead)
                {
                    float diff = Mathf.Abs(Mathf.DeltaAngle(a, lashAng));
                    if (diff < 70f) { float k = Mathf.Clamp01(boss.lashT / 0.45f); a = Mathf.LerpAngle(a, lashAng, 0.85f * k); len *= 1f + 0.35f * k; lift = 0f; }
                }
                if (boss.slamming && !dead) lift = Mathf.Max(lift, 0.9f); // terangkat sebelum menghantam
                if (dead) { len *= 1f + 0.08f * limp; lift = 0f; }
                float rad = a * Mathf.Deg2Rad;
                Vector2 p = new Vector2(Mathf.Cos(rad) * 0.9f, RootY + Mathf.Sin(rad) * 0.45f);
                float t0 = Time.time * (dead ? 0f : 2.2f);
                bool front = Mathf.Sin(rad) < -0.1f;
                for (int k = 0; k < Segs; k++)
                {
                    float t = k / (float)(Segs - 1);
                    float wave = Mathf.Sin(t0 + i * 1.3f - t * 3.2f) * 16f * t * (1f - limp);
                    float curlA = (curl[i] * 50f + (dead ? 60f * curl[i] : 0f)) * t * t;
                    float ar = (a + wave + curlA) * Mathf.Deg2Rad;
                    // perspektif 3/4: komponen y dipendekkan agar tentakel tampak menapak di tanah
                    p += new Vector2(Mathf.Cos(ar), Mathf.Sin(ar) * 0.62f) * (len / Segs);
                    var sr = seg[i, k];
                    float sc = Mathf.Lerp(0.95f, 0.22f, t);
                    sr.transform.localPosition = new Vector3(p.x, p.y + lift * Mathf.Sin(t * Mathf.PI) * 0.9f, 0);
                    sr.transform.localScale = new Vector3(sc, sc * 0.85f, 1f);
                    sr.sortingOrder = front ? bo + 2 : bo - 2 - (k > 6 ? 1 : 0);
                    float dark = dead ? Mathf.Lerp(1f, 0.45f, limp) : 1f;
                    sr.color = new Color(dark, dark, dark, 1f);
                }
            }
        }
    }
}
