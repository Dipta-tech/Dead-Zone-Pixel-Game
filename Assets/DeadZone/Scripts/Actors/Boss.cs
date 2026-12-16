using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Mutant Boss (GDD 15): Approach → Telegraph → Attack → Recovery, disela PhaseTransition di 66% dan 33%.
    public partial class Boss : MonoBehaviour, IDamageable
    {
        public static Boss I;
        internal static void ResetStatics() { I = null; glowOf.Clear(); }
        enum S { Hidden, Intro, Approach, Telegraph, Charging, Casting, Recovery, Stunned, Phase, Dead }
        public enum Atk { Punch, Charge, Slam, Spit, Tentacles, Spikes, Spray, Leap, Rain }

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
        float t, cdT, summonT, flashT, flashNext, chargeDist;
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
        public float Air { get; private set; } // ketinggian saat melompat
        public float lashT; public Vector2 lashDir = Vector2.right; public bool slamming; // dibaca AlienLegs (tentakel)

        // Raksasa mutan (Tools/art/make_boss.ps1, BossHD.cs): frame 6,8 unit, dirender 80 px/unit, diperbesar sedikit di sini (PPU 18,5).
        // Tiap strip punya pasangan "_glow": mata, inti infeksi di dada, dan bisul asam yang menyala dalam gelap.
        const float Ppu = 18.5f;
        static Sprite[] A(string a)
        {
            var s = Art.Strip("v3/monsters/boss_" + a, Ppu, 12);
            if (s.Length > 0 && !glowOf.ContainsKey(s[0])) { var g = Art.Strip("v3/monsters/boss_" + a + "_glow", Ppu * 0.5f, 6); for (int i = 0; i < s.Length && i < g.Length; i++) glowOf[s[i]] = g[i]; }
            return s;
        }
        static readonly Dictionary<Sprite, Sprite> glowOf = new Dictionary<Sprite, Sprite>();
        static Sprite[] Idle => A("idle");
        static Sprite[] Walk => A("walk");
        static Sprite[] Roar => A("roar");
        static Sprite[] Wind => A("wind");
        static Sprite[] Hit => A("attack");
        static Sprite[] SlamWind => A("slamwind");
        static Sprite[] SlamHit => A("slamhit");
        static Sprite[] Airborne => Art.Sub(SlamWind, 3, 2);
        static Sprite[] Charge => A("run");
        static Sprite[] Death => A("death");
        SpriteRenderer glowSr; Light2D core; float glowK;

        void Face(Vector2 d)
        {
            if (Mathf.Abs(d.x) > 0.08f) sr.flipX = d.x < 0;
            flashSr.flipX = sr.flipX;
            float sx = sr.flipX ? -1f : 1f;
            eyeGlow.transform.localPosition = new Vector3(sx * 1.1f, Height * 0.55f, 0); // di depan wajah
        }

        float Speed => Balance.BossWalk * (phase >= 3 ? Balance.BossP3Speed : 1f);
        float ChargeSpeed => Balance.BossCharge * (phase >= 3 ? Balance.BossP3Speed : 1f);

        public static Boss Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("BossZombie");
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
            b.shadow.transform.localScale = ShadowSize;
            b.visual = new GameObject("Visual").transform;
            b.visual.SetParent(go.transform, false);
            b.visual.localPosition = new Vector3(0, Feet, 0);
            b.sr = Art.MakeSprite("sprite", b.visual, Walk.Length > 0 ? Walk[0] : null, Order.Boss, Art.LitBoss);
            b.flashSr = Art.MakeSprite("flash", b.sr.transform, null, Order.Boss + 1, Art.Flash);
            b.flashSr.enabled = false; b.flashSr.color = new Color(1f, 1f, 1f, 0.6f);
            b.glowSr = Art.MakeSprite("glow", b.sr.transform, null, Order.Boss + 1, Art.Additive);
            b.anim = b.sr.gameObject.AddComponent<SpriteAnim>();
            b.anim.target = b.sr;
            b.eyeGlow = LightKit.Make("EyeGlow", b.visual, Light2D.LightType.Point);
            b.eyeGlow.color = new Color(1f, 0.45f, 0.12f); b.eyeGlow.pointLightOuterRadius = 4.2f; b.eyeGlow.intensity = 0.8f;
            b.core = LightKit.Make("CoreGlow", go.transform, Light2D.LightType.Point); // inti infeksi menerangi tanah di sekelilingnya
            b.core.color = new Color(0.72f, 1f, 0.32f); b.core.pointLightOuterRadius = 6.5f; b.core.intensity = 0.7f; b.core.falloffIntensity = 0.6f;
            (b.bb = go.AddComponent<Billboard>()).target = b.sr.transform;
            b.legs = AlienLegs.Create(b, b.sr);
            b.Create3D(); // badan mutan 3D (Boss3D.cs)
            var hb = new GameObject("Hurtbox");
            hb.layer = Layers.Enemy;
            hb.transform.SetParent(go.transform, false);
            b.hurtbox = hb.AddComponent<BoxCollider2D>();
            b.hurtbox.isTrigger = true; b.hurtbox.excludeLayers = ~0; // hanya dibaca raycast, tidak perlu laporan sentuhan
            b.hurtbox.size = new Vector2(3.6f, Height * 0.8f);
            b.hurtbox.offset = new Vector2(0, Feet + Height * 0.47f);
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = new[] { b.sr, b.glowSr, b.flashSr };
            ds.offsets = new[] { 0, 1, 2 };
            ds.feet = b.visual;
            b.Face(Vector2.left);
            go.SetActive(false);
            I = b;
            return b;
        }

        static readonly Vector3 ShadowSize = new Vector3(5.5f, 2.4f, 1f);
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
            View.WantZoom = Mathf.Max(View.WantZoom, 1.2f); // area serangannya luas: kamera mundur sedikit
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
                    float v = rb.linearVelocity.magnitude; // kaki melangkah seirama kecepatan badan
                    if (v > 0.3f) anim.Play(Walk, Mathf.Clamp(v / 2.5f * 8f, 5f, 12f)); else anim.Play(Idle, 7f);
                    cdT -= dt;
                    if (cdT <= 0 && !pl.Dead) ChooseAttack(edge, pos, pp, toP);
                    break;
                case S.Telegraph:
                    t -= dt;
                    if (t <= 0) Execute();
                    break;
                case S.Charging:
                    break;
                case S.Casting:
                    Cast(dt, pl, pos, pp);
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

        // lapisan menyala mengikuti frame badan; berdenyut, makin ganas tiap fase, memutih saat bersiap menyerang
        // langkah berat: tiap kaki menapak (frame 0 & tengah siklus jalan) tanah bergetar, debu mengepul, badan sedikit
        // memendek menahan bobot; saat diam badan bernapas pelan. Hanya skala & efek, frame gambarnya tetap.
        Sprite lastSpr; float stompK;
        Billboard bb;
        void Weight(float dt)
        {
            if (state == S.Dead) { DeathFx(dt); return; }
            if (Air > 0.05f) { sr.transform.localScale = Vector3.one; return; }
            if (anim.frames == Walk && sr.sprite != lastSpr && Walk.Length > 1)
            {
                int idx = System.Array.IndexOf(Walk, sr.sprite);
                if (idx == 0 || idx == Walk.Length / 2)
                {
                    stompK = 1f;
                    Vector2 p = transform.position;
                    FX.I?.Dust(p + new Vector2(sr.flipX ? 0.5f : -0.5f, -0.1f));
                    var pl = Player.I; float d = pl ? Vector2.Distance(p, pl.transform.position) : 99f;
                    if (d < 16f) { CameraRig.I?.Shake(0.05f * (1f - d / 16f), 0.12f); AudioManager.I.Play("sfx_tank_slam", 0.28f * (1f - d / 16f), 0.1f, p, 0.6f); }
                }
            }
            lastSpr = sr.sprite;
            stompK = Mathf.MoveTowards(stompK, 0f, dt * 6f);
            float breathe = anim.frames == Idle ? Mathf.Sin(Time.time * 1.6f) * 0.012f : 0f, sq = stompK * stompK * 0.035f;
            sr.transform.localScale = new Vector3(1f + sq * 0.6f - breathe * 0.4f, 1f - sq + breathe, 1f); // squash pada sumbu badan
        }

        // Mati: terhuyung & kejang (lambat) -> inti infeksi meledup -> lutut patah, ambruk ke depan (cepat, gravitasi) ->
        // menghantam tanah: gempa, debu mengepul, genangan darah, badan memantul sekali lalu diam.
        float deadT; int deadStage;
        void DeathFx(float dt)
        {
            deadT += dt;
            int idx = System.Array.IndexOf(Death, sr.sprite);
            anim.speed = idx < 0 ? 1f : idx < 5 ? 0.7f : idx < 9 ? 1.8f : 1f;
            Vector2 c = rb.position; float front = sr.flipX ? -1f : 1f;
            if (deadStage == 0 && idx >= 3)
            {
                deadStage = 1;
                FX.I.LightFlash(c + new Vector2(0f, 0.4f), new Color(0.65f, 1f, 0.35f), 7f, 3f, 0.4f);
                var gore = Art.Image("v3/monsters/gore_green", 64f, new Vector2(0.5f, 0.5f));
                if (gore) FX.I.Decal(gore, c + new Vector2(front * 0.5f, 0f), Random.Range(0, 360f), Order.Blood + 1, 1.7f);
                for (int i = 0; i < 5; i++) FX.I.BloodHit(c + Random.insideUnitCircle * 0.9f, new Vector2(Random.Range(-1f, 1f), Random.Range(-0.5f, 1f)).normalized);
                AudioManager.I.Play("sfx_bloater_burst", 0.75f, 0.05f, c, 0.7f);
                CameraRig.I.Shake(0.2f, 0.3f);
            }
            if (deadStage == 1 && idx >= 9)
            {
                deadStage = 2; deadT = 0f;
                CameraRig.I.Shake(0.55f, 0.7f);
                for (int i = 0; i < 8; i++) FX.I.Dust(c + new Vector2(front * Random.Range(-1.4f, 3.4f), Random.Range(-0.9f, 0.9f)));
                FX.I.BloodSplat(c + new Vector2(front * 2.2f, 0.1f), true); FX.I.BloodSplat(c + new Vector2(front * 1.1f, -0.2f), true);
                FX.I.BloodSplat(c + new Vector2(front * 3.0f, 0.3f), false);
                AudioManager.I.Play("sfx_boss_charge_impact", 1f, 0f, c, 0.75f);
                AudioManager.I.Play("sfx_body_fall", 1f, 0f, c, 0.5f);
            }
            // kejang sebelum ambruk; setelah menghantam tanah badan memantul sekali lalu diam
            float shake = deadStage < 2 && idx < 6 ? 1f : 0f;
            bb.roll = (Mathf.PerlinNoise(Time.time * 13f, 3.7f) - 0.5f) * 7f * shake;
            float e = deadStage == 2 ? Mathf.Exp(-deadT * 7f) * Mathf.Abs(Mathf.Cos(deadT * 18f)) : 0f;
            sr.transform.localScale = new Vector3(1f + 0.07f * e, 1f - 0.07f * e, 1f);
        }

        // detik terakhir boss: gerak lambat sinematik
        // dijalankan di Game (selalu aktif), supaya timeScale pasti kembali normal walau objek boss dihapus di tengah jalan
        static System.Collections.IEnumerator SlowMo()
        {
            if (Game.I.State != GameState.Playing) yield break;
            Time.timeScale = 0.3f;
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime) yield return null;
            if (Game.I.State == GameState.Playing && Time.timeScale > 0f) Time.timeScale = 1f;
        }

        void LateUpdate()
        {
            if (sr && visual) Weight(Time.deltaTime);
            if (sr && visual) Drive3D(Time.deltaTime);
            if (!glowSr) return;
            glowSr.sprite = sr.sprite && glowOf.TryGetValue(sr.sprite, out var g) ? g : null; glowSr.flipX = sr.flipX;
            bool rage = state == S.Telegraph || state == S.Charging || state == S.Phase || state == S.Casting;
            glowK = Mathf.MoveTowards(glowK, state == S.Dead ? 0f : rage ? 1.35f : 0.85f + 0.12f * phase, Time.deltaTime * (state == S.Dead ? 0.45f : 2.5f));
            float k = glowK * (0.88f + 0.12f * Mathf.Sin(Time.time * (3f + phase * 1.5f)));
            glowSr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(k * 0.75f) * sr.color.a);
            core.intensity = 0.75f * k;
        }

        void ChooseAttack(float edge, Vector2 pos, Vector2 pp, Vector2 toP)
        {
            bool los = !Physics2D.Linecast(pos, pp, Layers.WallMask);
            if (edge > 17f) { cdT = 0.25f; return; } // terlalu jauh: terus mendekat
            bool near = edge <= 2.6f, mid = edge > 2.6f && edge <= 7f;
            // bobot tiap jurus menurut jarak & fase; jurus yang baru dipakai jarang diulang
            System.Array.Clear(weight, 0, weight.Length);
            void W(Atk a, float w) => weight[(int)a] = w * (a == last ? 0.1f : a == last2 ? 0.45f : 1f);
            W(Atk.Punch, near ? 3f : 0f);
            W(Atk.Slam, near ? 2.2f : edge <= 4.5f ? 1.5f : 0f);
            W(Atk.Charge, !los || near ? 0f : mid ? 0.8f : 2.4f);
            W(Atk.Spit, near ? 0.5f : 2f);
            W(Atk.Tentacles, near ? 0.6f : 1.8f);
            if (phase >= 2)
            {
                W(Atk.Spikes, near ? 1.4f : 1.7f);
                W(Atk.Spray, los && edge <= 8f ? 1.8f : 0f);
                W(Atk.Leap, near ? 0.5f : 1.9f);
            }
            if (phase >= 3) W(Atk.Rain, 1.8f);
            float sum = 0f;
            foreach (var w in weight) sum += w;
            float r = Random.value * sum;
            int pick = -1;
            for (int i = 0; i < weight.Length && pick < 0; i++) if (weight[i] > 0f && (r -= weight[i]) <= 0f) pick = i;
            if (pick < 0) pick = (int)Atk.Tentacles;
            Force((Atk)pick, toP);
        }

        readonly float[] weight = new float[9];
        Atk last = Atk.Leap, last2 = Atk.Leap;

        // mulai jurus tertentu (dipakai ChooseAttack dan pengujian)
        public void Force(Atk a, Vector2 dir)
        {
            chargesLeft = a == Atk.Charge && phase >= 3 ? 1 : 0;
            last2 = last; last = a;
            Begin(a, dir);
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
                    tele = FX.I.Tele(2, pos, 0, new Vector2(Balance.BossSlamRadius, 0), t);
                    anim.Play(SlamWind, SlamWind.Length / t, false, true);
                    AudioManager.I.Play("sfx_boss_roar", 0.6f, 0.05f, pos, 1.2f);
                    break;
                case Atk.Charge:
                    t = windOverride > 0 ? windOverride : Balance.BossChargeWind;
                    var hit = Physics2D.CircleCast(pos, 1.0f, dir, Balance.BossChargeMax, Layers.WallMask);
                    float len = hit.collider ? hit.distance + 1.0f : Balance.BossChargeMax;
                    tele = FX.I.Tele(3, pos, ang, new Vector2(len, 2f * (Balance.BossRadius + Balance.BossChargeReach)), t);
                    anim.Play(Wind, Wind.Length / t, false, true);
                    AudioManager.I.Play("sfx_boss_charge_windup", 0.9f, 0.03f, pos);
                    break;
                case Atk.Spray:
                    t = 1.0f;
                    tele = FX.I.Tele(1, pos, ang, new Vector2(Balance.BossSprayLen, 0), t, BossHazard.Acid);
                    anim.Play(Wind, Wind.Length / t, false, true);
                    AudioManager.I.Play("sfx_crawler_hiss", 1f, 0.05f, pos, 0.6f);
                    break;
                case Atk.Leap:
                    t = 0.45f; slamming = true;
                    anim.Play(SlamWind, SlamWind.Length / t, false, true);
                    AudioManager.I.Play("sfx_boss_charge_windup", 0.9f, 0.03f, pos, 1.2f);
                    break;
                default: // Spit, Tentacles, Spikes, Rain: penandanya dibuat oleh tiap gumpalan/tentakel
                    t = 0.5f; slamming = a == Atk.Spikes || a == Atk.Tentacles;
                    anim.Play(Wind, Wind.Length / t, false, true);
                    AudioManager.I.Play("sfx_boss_roar", a == Atk.Rain ? 1f : 0.6f, 0.05f, pos, a == Atk.Rain ? 0.9f : 1.25f);
                    break;
            }
        }

        // ------------------------------------------------------- jurus yang berlangsung beberapa saat
        struct Cue { public float at; public System.Action run; }
        readonly List<Cue> cues = new List<Cue>();
        float castT, castLen, sprayFrom, sprayTo, emitT, sprayPoolT;
        Vector2 leapFrom, leapTo;

        void At(float time, System.Action a) => cues.Add(new Cue { at = time, run = a });
        Vector3 Mouth() => MouthWorld() ?? sr.transform.TransformPoint(new Vector3(sr.flipX ? -0.6f : 0.6f, 3.25f, 0f)); // letak mulut di frame mengaum
        Vector2 Target() => Player.I ? (Vector2)Player.I.transform.position : rb.position + lockedDir * 5f;

        // titik acak di sekitar c yang tidak di dalam tembok
        static Vector2 Around(Vector2 c, float rMin, float rMax)
        {
            for (int i = 0; i < 12; i++)
            {
                var p = c + Random.insideUnitCircle.normalized * Random.Range(rMin, rMax);
                if (BossHazard.Open(p)) return p;
            }
            return c;
        }

        void StartCast(Vector2 pos)
        {
            state = S.Casting; castT = 0f; cues.Clear();
            switch (atk)
            {
                case Atk.Spit: // muntahan asam: sebagian tepat ke pemain, sisanya mengurung di sekitarnya
                    {
                        int n = phase == 1 ? 4 : phase == 2 ? 6 : 8;
                        for (int i = 0; i < n; i++)
                        {
                            int k = i;
                            At(i * 0.16f, () =>
                            {
                                Vector2 c = Target();
                                AcidGlob.Lob(Mouth(), k % 3 == 0 ? c : Around(c, 2.5f, 5.5f), 1.05f, Balance.BossSpitRadius, Balance.BossSpitDmg, Balance.BossPoolLife);
                                AudioManager.I.Play("sfx_crawler_hiss", 0.5f, 0.15f, rb.position, 1.3f);
                            });
                        }
                        castLen = n * 0.16f + 0.5f;
                        anim.Play(Roar, 7f);
                        break;
                    }
                case Atk.Tentacles: // tentakel mengejar langkah pemain dari bawah tanah
                    {
                        int n = phase == 1 ? 4 : phase == 2 ? 6 : 8; float gap = phase == 1 ? 0.5f : phase == 2 ? 0.45f : 0.42f;
                        for (int i = 0; i < n; i++)
                            At(i * gap, () =>
                            {
                                Vector2 c = Target();
                                GroundTentacle.Circle(c, Balance.BossTentDelay, Balance.BossTentRadius, Balance.BossTentDmg);
                                if (phase >= 3) GroundTentacle.Circle(Around(c, 4.5f, 7f), Balance.BossTentDelay, Balance.BossTentRadius, Balance.BossTentDmg);
                            });
                        castLen = n * gap + 0.5f;
                        anim.Play(Roar, 6f);
                        break;
                    }
                case Atk.Spikes: // bunga tentakel: garis ke segala arah, lalu sekali lagi di sela-selanya
                    {
                        int n = phase >= 3 ? 8 : 6, waves = phase >= 3 ? 3 : 2; float a0 = Mathf.Atan2(lockedDir.y, lockedDir.x) * Mathf.Rad2Deg;
                        for (int w = 0; w < waves; w++)
                        {
                            int wv = w;
                            At(w * Balance.BossSpikeGap, () =>
                            {
                                for (int i = 0; i < n; i++)
                                {
                                    float a = (a0 + (i + (wv % 2) * 0.5f) * 360f / n) * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                                    var hit = Physics2D.Raycast(rb.position, d, Balance.BossSpikeLen, Layers.WallMask);
                                    GroundTentacle.Line(rb.position, d, Balance.BossSpikeDelay, hit.collider ? hit.distance : Balance.BossSpikeLen, Balance.BossSpikeWidth, Balance.BossSpikeDmg);
                                }
                            });
                            At(w * Balance.BossSpikeGap + Balance.BossSpikeDelay, () => { anim.Play(SlamHit, 12f, false, true); lashT = 0.3f; });
                        }
                        castLen = (waves - 1) * Balance.BossSpikeGap + Balance.BossSpikeDelay + 0.4f;
                        anim.Play(SlamWind, 5f, false, true);
                        break;
                    }
                case Atk.Spray: // semburan asam menyapu; fase 3 menyapu balik
                    {
                        float a = Mathf.Atan2(lockedDir.y, lockedDir.x) * Mathf.Rad2Deg, s = Random.value < 0.5f ? 1f : -1f;
                        sprayFrom = a - 58f * s; sprayTo = a + 58f * s; emitT = 0f; sprayPoolT = 0.3f;
                        castLen = Balance.BossSprayTime * (phase >= 3 ? 1.75f : 1f);
                        anim.Play(Roar, 9f);
                        break;
                    }
                case Atk.Leap: // melompat tinggi lalu menghantam tempat pemain berdiri
                    {
                        leapFrom = pos; leapTo = LandingSpot(pos, Target());
                        castLen = Balance.BossLeapTime;
                        tele = FX.I.Tele(2, leapTo, 0, new Vector2(Balance.BossLeapRadius, 0), castLen);
                        col.enabled = false;
                        for (int i = 0; i < 10; i++) { var d = Random.insideUnitCircle.normalized; FX.I.Smoke(pos + d * 1.5f, 2.2f, new Color(0.6f, 0.55f, 0.5f, 0.6f), 12f, d * 5f, 3.5f); }
                        CameraRig.I.Shake(0.15f, 0.2f);
                        AudioManager.I.Play("sfx_boss_roar", 0.8f, 0.05f, pos, 1.35f);
                        anim.Play(Airborne, 6f);
                        break;
                    }
                case Atk.Rain: // hujan asam di seluruh area pertempuran
                    {
                        const int n = 18;
                        for (int i = 0; i < n; i++)
                        {
                            int k = i;
                            At(0.2f + i * Balance.BossRainTime / n, () =>
                            {
                                Vector2 c = Target(), p = k % 4 == 0 ? c : Around(c, 2f, 11f);
                                AcidGlob.Lob(new Vector3(p.x - 2.5f, p.y + 2.5f, View.On ? -13f : 0f), p, 1.1f, Balance.BossRainRadius, Balance.BossRainDmg, k % 3 == 0 ? 3.5f : 0f, View.On ? 0f : 9f);
                            });
                        }
                        castLen = Balance.BossRainTime + 0.5f;
                        HUD.I?.Toast("HUJAN ASAM! JAUHI LINGKARAN HIJAU!", new Color(0.6f, 1f, 0.3f));
                        anim.Play(Roar, 6f);
                        break;
                    }
            }
        }

        // tempat mendarat sedekat mungkin dengan pemain yang cukup luas untuk badannya
        Vector2 LandingSpot(Vector2 pos, Vector2 want)
        {
            want = pos + Vector2.ClampMagnitude(want - pos, Balance.BossLeapMax);
            bool Free(Vector2 p) => BossHazard.Open(p) && !Physics2D.OverlapCircle(p, Balance.BossRadius, Layers.WallMask | (1 << Layers.Prop)) && !Physics2D.Linecast(pos, p, Layers.WallMask);
            if (Free(want)) return want;
            for (float r = 0.8f; r < 6f; r += 0.8f)
                for (int i = 0; i < 12; i++)
                {
                    var p = want + (Vector2)(Quaternion.Euler(0, 0, i * 30f) * Vector2.right) * r;
                    if (Free(p)) return p;
                }
            return pos;
        }

        void Cast(float dt, Player pl, Vector2 pos, Vector2 pp)
        {
            castT += dt;
            for (int i = 0; i < cues.Count; i++)
                if (castT >= cues[i].at) { var c = cues[i]; cues.RemoveAt(i--); if (!pl.Dead) c.run(); }
            if (atk == Atk.Leap)
            {
                float k = Mathf.Clamp01(castT / castLen);
                Lift(7.5f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.8f))), 0.75f));
                Vector2 p = Vector2.Lerp(leapFrom, leapTo, Mathf.SmoothStep(0f, 1f, k));
                rb.position = p; transform.position = p;
                if ((leapTo - leapFrom).sqrMagnitude > 0.1f) face = (leapTo - leapFrom).normalized;
                if (k >= 1f) Land(pl);
                return;
            }
            if (atk == Atk.Spray) Spray(dt, pl, pos, pp);
            else face = (pp - pos).normalized;
            if (castT < castLen) return;
            slamming = false;
            state = S.Recovery; t = Balance.BossSlamRecover;
        }

        void Spray(float dt, Player pl, Vector2 pos, Vector2 pp)
        {
            float u = castT / Balance.BossSprayTime; if (u > 1f) u = 1f - (u - 1f) / 0.75f; // sapuan balik lebih cepat
            float a = Mathf.Lerp(sprayFrom, sprayTo, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(u)));
            var d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
            face = d;
            var wall = Physics2D.Raycast(pos, d, Balance.BossSprayLen, Layers.WallMask);
            float len = wall.collider ? wall.distance : Balance.BossSprayLen;
            emitT -= dt;
            int guard = 0;
            while (emitT <= 0f && guard++ < 10)
            {
                float late = Mathf.Min(-emitT, 0.12f); emitT += 0.016f; // tetes yang seharusnya sudah keluar dimajukan: alirannya rata di FPS berapa pun
                // dari mulut, melesat turun ke ujung garis sapuan di tanah
                Vector3 m = Mouth(), end = pos + (Vector2)(Quaternion.Euler(0, 0, Random.Range(-6f, 6f)) * d) * (len * Random.Range(0.85f, 1.02f));
                float life = Mathf.Max(0.08f, len / Random.Range(24f, 31f)); Vector3 v = (end - m) / life;
                var fx = FX.I.Anim("v3/fx/spit", m, 0f, 8f / life, Order.Fx + 1, Art.Unlit, Random.Range(0.18f, 0.32f), null, v, 0f, v.z);
                fx.transform.position = m + v * Mathf.Min(late, life * 0.9f);
                fx.transform.rotation = View.Upright * Quaternion.Euler(0, 0, Random.Range(0, 360f));
            }
            sprayPoolT -= dt;
            if (sprayPoolT <= 0f)
            {
                sprayPoolT = 0.22f;
                AcidPool.Create(pos + d * Mathf.Min(len - 0.5f, Random.Range(5f, 10.5f)), 1.2f, 3.2f);
                AudioManager.I.Play("sfx_crawler_hiss", 0.45f, 0.1f, pos, 0.8f);
            }
            CameraRig.I.Shake(0.03f, 0.08f);
            Vector2 to = pp - pos; float dist = to.magnitude;
            if (pl.Dead || dist > len + Balance.PlayerRadius) return;
            float off = Vector2.Angle(d, to);
            if (off < 7f + Mathf.Atan2(Balance.PlayerRadius, Mathf.Max(1f, dist)) * Mathf.Rad2Deg && !Physics2D.Linecast(pos, pp, Layers.WallMask))
                pl.TakeDamage(new DamageInfo { amount = Balance.BossSprayDmg, from = pos, dir = to / Mathf.Max(0.01f, dist), knock = 0.5f });
        }

        void Lift(float h)
        {
            Air = h;
            visual.localPosition = View.On ? new Vector3(0, Feet, -h) : new Vector3(0, Feet + h * 0.5f, 0);
            shadow.transform.localScale = ShadowSize * (1f - 0.06f * h);
            hurtbox.enabled = h < 1.5f; // di udara tidak bisa ditembak
        }

        void Land(Player pl)
        {
            Lift(0f);
            col.enabled = true;
            if (tele) tele.Stop();
            SlamImpact(rb.position, Balance.BossLeapRadius, Balance.BossLeapDmg);
            if (phase >= 3) // cipratan asam ke sekeliling
                for (int i = 0; i < 6; i++)
                {
                    var p = rb.position + (Vector2)(Quaternion.Euler(0, 0, i * 60f + 20f) * Vector2.right) * Random.Range(7f, 9f);
                    if (BossHazard.Open(p)) AcidGlob.Lob(Mouth(), p, 0.95f, 2f, Balance.BossRainDmg, 3f, 3f);
                }
            t = Balance.BossSlamRecover + 0.35f;
        }

        void SlamImpact(Vector2 pos, float reach, float dmg)
        {
            slamming = false; lashT = 0.35f;
            anim.Play(SlamHit, 12f, false, true);
            AudioManager.I.Play("sfx_boss_slam", 1f, 0.03f);
            CameraRig.I.Shake(0.4f, 0.4f);
            int n = Mathf.RoundToInt(reach * 4f);
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f; var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                FX.I.Smoke(pos + dir * reach * 0.35f, Random.Range(2.4f, 3.4f), new Color(0.6f, 0.55f, 0.5f, 0.7f), 10f, dir * reach * 2.2f, 3.2f);
            }
            FX.I.Decal(Art.Frame("scorch", Random.Range(0, 2)), pos, Random.Range(0, 360f), Order.Scorch, reach * 0.45f, new Color(1, 1, 1, 0.7f));
            BossHazard.HurtCircle(pos, reach, dmg, Balance.BossSlamPush, true);
            state = S.Recovery; t = Balance.BossSlamRecover;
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
                    SlamImpact(pos, Balance.BossSlamRadius, Balance.BossSlamDmg);
                    break;
                case Atk.Charge:
                    anim.Play(Charge, ChargeSpeed / 4f * 8f);
                    state = S.Charging;
                    chargeDist = 0; chargeHit = false;
                    break;
            }
            if (tele) tele.Stop();
            if (atk >= Atk.Spit) StartCast(pos);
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
                if (pl && !pl.Dead && !chargeHit && Vector2.Distance(pl.transform.position, pos) <= Balance.BossRadius + Balance.PlayerRadius + Balance.BossChargeReach)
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
            if (alive > 40) return;
            int n = phase >= 3 ? 8 : 5;
            for (int i = 0; i < n; i++) summonQueue.Enqueue(i % 2 == 0 ? Balance.Runner : Balance.Walker);
            if (phase >= 3) { summonQueue.Enqueue(Random.value < 0.5f ? Balance.Bloater : Balance.Crawler); summonQueue.Enqueue(Balance.Crawler); }
            AudioManager.I.Play("sfx_boss_roar", 0.7f, 0.05f);
            HUD.I?.Toast("BOSS ZOMBIE MEMANGGIL PASUKAN!", new Color(0.8f, 0.4f, 1f));
        }

        void ProcessSummons(float dt)
        {
            if (summonQueue.Count == 0 || vents == null || vents.Count == 0) return;
            summonT -= dt;
            if (summonT > 0) return;
            var pl = Player.I; var arena = Level.I.RoomAt(transform.position);
            if (arena != null && SpawnDoors.Spawn(summonQueue.Peek(), pl ? (Vector2)pl.transform.position : (Vector2)transform.position, 5f, 30f, out var z, q => arena.interior.Contains(q)))
            { summonQueue.Dequeue(); summons.Add(z); summonT = 0.3f; return; } // dari pintu bangunan di tepi arena
            var ok = vents.FindAll(v => !pl || Vector2.Distance(v.transform.position, pl.transform.position) > Balance.SpawnMinDist);
            if (ok.Count == 0) { summonT = 0.3f; return; }
            summons.Add(Enemy.Spawn(summonQueue.Dequeue(), ok[Random.Range(0, ok.Count)].transform.position, true));
            summonT = 0.3f;
        }

        public void TakeDamage(DamageInfo d)
        {
            if (state == S.Hidden || state == S.Dead || state == S.Intro || state == S.Phase) return;
            hp -= d.amount;
            if (Time.time >= flashNext) { flashT = 0.06f; flashNext = Time.time + 0.28f; } // ditembaki 5 orang sekaligus: kilat putihnya dijarangkan supaya boss tetap terlihat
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
            cues.Clear(); BossHazard.ClearAll(); Lift(0f); slamming = false;
            rb.simulated = false;
            col.enabled = false;
            hurtbox.enabled = false;
            flashSr.enabled = false;
            shadow.enabled = false;
            eyeGlow.intensity = 0;
            summonQueue.Clear();
            anim.Play(Death, Death.Length / 2.5f, false, true);
            deadT = 0f; deadStage = 0;
            AudioManager.I.Play("sfx_boss_death");
            AudioManager.I.StopMusic();
            CameraRig.I.Shake(0.18f, 1.2f);
            Game.I.StartCoroutine(SlowMo());
            for (int i = 0; i < 6; i++)
            {
                var p = rb.position + Random.insideUnitCircle * 2.5f;
                Game.I.Delay(i * 0.35f, () => { FX.I.BloodSplat(p, true); FX.I.BloodHit(p, Random.insideUnitCircle.normalized); });
            }
            foreach (var e in summons) if (e && !e.IsDead) e.Kill(); // [usulan] musuh panggilan ikut mati
            trig?.Release();
            Mission.I.OnBossDied(this);
            anim.onDone = () => { if (On3) return; var c = FX.I.Decal(sr.sprite, visual.position, 0f, Order.Corpse); c.flipX = sr.flipX; }; // 3D: badan mutan tetap tergeletak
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
            bool m60 = Game.I.run.Owns(WeaponId.M60); // M60 cuma didapat di zona pembantaian: yang tidak mengambilnya diberi peluru SCAR-L
            Drop(7, 8, PickupKind.Supply, 300, m60 ? WeaponId.M60 : WeaponId.Scar);
            HUD.I?.Toast("PERBEKALAN JATUH: 500 PELURU AR, 300 " + (m60 ? "M60" : "SCAR-L") + ", 150 SHOTGUN, 90 SNIPER, ARMOR MAX, 20 GRANAT", UIKit.Amber);
        }
    }
    // 6 tentakel yang menembus punggung boss: melengkung naik lalu turun ke tanah seperti kaki laba-laba, bergantian menapak saat
    // berjalan, menyabet ke arah serangan, terangkat lalu menghantam saat slam, dan lemas saat mati.
    // Tiap tentakel satu pita (LineRenderer) bertekstur otot berduri (Tools/art/BossHD.cs: TentacleStrip).
    public class AlienLegs : MonoBehaviour
    {
        const int Legs = 6, Pts = 26;
        static readonly float[] BaseAng = { -20f, 22f, 64f, 116f, 158f, 200f }; // semua dari belakang & samping, wajah tidak tertutup
        const float RootY = -0.85f, Len = 4.4f, RootH = 2.9f, Arch = 3.7f; // RootH = tinggi pangkal di punggung, Arch = puncak lengkung
        Boss boss;
        SpriteRenderer body;
        readonly LineRenderer[] lr = new LineRenderer[Legs];
        readonly Vector3[] pts = new Vector3[Pts];
        readonly float[] curl = new float[Legs];
        Material mat;
        float walkPh, deadT;
        Vector2 lastPos;

        public static AlienLegs Create(Boss b, SpriteRenderer body)
        {
            var l = b.gameObject.AddComponent<AlienLegs>();
            l.boss = b; l.body = body;
            l.mat = new Material(Art.LitBoss) { name = "DZTentacle", mainTexture = Resources.Load<Texture2D>("Art/hd/v3/monsters/tentacle") };
            l.mat.SetFloat("_Vertical", 1f); // cahaya diambil di tanah tepat di bawah tiap titik
            for (int i = 0; i < Legs; i++)
            {
                var r = new GameObject("Tentacle" + i).AddComponent<LineRenderer>();
                r.transform.SetParent(b.transform, false);
                r.sharedMaterial = l.mat; r.useWorldSpace = true; r.positionCount = Pts; r.alignment = LineAlignment.View;
                r.textureMode = LineTextureMode.Stretch; r.numCornerVertices = 3;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                r.widthCurve = new AnimationCurve(new Keyframe(0f, 1.05f, 0f, -0.6f), new Keyframe(0.5f, 0.62f, -0.85f, -0.85f), new Keyframe(1f, 0.16f, -0.9f, 0f));
                l.lr[i] = r;
                l.curl[i] = Random.Range(-1f, 1f);
            }
            l.lastPos = b.transform.position;
            return l;
        }

        void OnDestroy() { if (mat) Destroy(mat); }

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
            float limp = Mathf.Clamp01(deadT / 1.2f), side = body && body.flipX ? 1f : -1f;
            for (int i = 0; i < Legs; i++)
            {
                int group = i % 2;
                float step = Mathf.Sin(walkPh + group * Mathf.PI) * moveK, swing = step * 22f, lift = Mathf.Max(0f, step);
                float a = BaseAng[i] + swing, len = Len;
                // menyabet: tentakel terdekat dengan arah serangan meluncur lurus ke target
                if (boss.lashT > 0f && !dead)
                {
                    float diff = Mathf.Abs(Mathf.DeltaAngle(a, lashAng));
                    if (diff < 70f) { float k = Mathf.Clamp01(boss.lashT / 0.45f); a = Mathf.LerpAngle(a, lashAng, 0.85f * k); len *= 1f + 0.35f * k; lift = 0f; }
                }
                if (boss.slamming && !dead) lift = Mathf.Max(lift, 0.9f); // terangkat sebelum menghantam
                if (dead) { len *= 1f + 0.08f * limp; lift = 0f; }
                float rad = a * Mathf.Deg2Rad, t0 = Time.time * (dead ? 0f : 2.2f);
                // pangkal menempel di punggung gambar badan (ikut melompat), tersebar sedikit supaya tidak keluar dari satu titik
                Vector3 root = boss.TentacleRoot(rad) ?? body.transform.TransformPoint(new Vector3(side * 0.55f + Mathf.Cos(rad) * 0.45f, Mathf.Lerp(RootH + Mathf.Sin(rad) * 0.35f, 0.9f, limp), 0f));
                Vector2 p = pos + new Vector2(side * 0.3f, RootY);
                for (int k = 0; k < Pts; k++)
                {
                    float t = k / (float)(Pts - 1);
                    float wave = Mathf.Sin(t0 + i * 1.3f - t * 3.2f) * 16f * t * (1f - limp);
                    float curlA = (curl[i] * 50f + (dead ? 60f * curl[i] : 0f)) * t * t;
                    float ar = (a + wave + curlA) * Mathf.Deg2Rad;
                    if (k > 0) p += new Vector2(Mathf.Cos(ar), Mathf.Sin(ar) * 0.75f) * (len / (Pts - 1));
                    float h = Arch * (1f - Mathf.Pow(t, 2.2f)) * (1f - 0.9f * limp) + lift * 1.1f * t * t + 0.1f + boss.Air;
                    Vector3 q = View.On ? new Vector3(p.x, p.y, -h) : new Vector3(p.x, p.y + h * 0.62f, 0f);
                    pts[k] = Vector3.Lerp(root, q, Mathf.SmoothStep(0f, 1f, t / 0.4f));
                }
                var r = lr[i];
                r.SetPositions(pts);
                r.sortingOrder = bo - 2;
                float dark = dead ? Mathf.Lerp(1f, 0.5f, limp) : 1f;
                r.startColor = r.endColor = new Color(dark, dark, dark, body.color.a);
            }
        }
    }
}
