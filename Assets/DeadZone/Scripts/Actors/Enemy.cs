using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Walker / Runner / Tank: Dormant → Emerge → Chase → WindUp → Strike → Recover → Dead (GDD 14.3).
    public class Enemy : MonoBehaviour, IDamageable
    {
        public enum S { Dormant, Emerge, Chase, WindUp, Strike, Recover, Dead }

        public static readonly List<Enemy> Alive = new List<Enemy>();
        static readonly Dictionary<string, Stack<Enemy>> pools = new Dictionary<string, Stack<Enemy>>();
        static readonly List<Collider2D> neigh = new List<Collider2D>();
        static ContactFilter2D filter;
        static Transform root;

        public EnemyDef def;
        public S state;
        // yang sedang memburu pemain; zombie yang masih tidur di peta tidak dihitung (Balance.EnemyCap)
        public static int ActiveCount { get { int n = 0; foreach (var e in Alive) if (e.Active) n++; return n; } }
        public bool Active => state != S.Dormant && state != S.Dead;
        public bool IsDead => state == S.Dead;
        public float hp;
        float speed, t, cooldownT, flinchT, flashT, checkT, alertT = -1f, stuckT, sidestepT, groanT, hurtAnimT;
        Vector2 lastPos, lockedDir, knockVel, sidestep, faceDir = Vector2.right;
        Rigidbody2D rb;
        CircleCollider2D col;
        BoxCollider2D hurtbox; // badan berdiri (gaya 3/4) supaya tembakan ke kepala/badan tetap kena
        Transform visual;
        SpriteRenderer sr, flashSr, shadow;
        SpriteAnim anim;
        Telegraph tele;
        string walkSheet;
        // Skin v3 (Tools/art/import_v3.ps1): pose tunggal PPU 48 yang dianimasikan secara prosedural
        // (ayunan langkah, condong saat ancang-ancang/menerjang, roboh saat mati). null = sprite v2 beranimasi.
        Sprite skin;
        float feetY, animPh, deathT;
        bool corpsed;
        static readonly Dictionary<string, Sprite[]> skins = new Dictionary<string, Sprite[]>();
        // semua zombie: model 3D yang dirender per frame (Tools/art/ZombieSDF.cs, make_zombies.ps1):
        // hd/v3/zs_<jenis>_<n>_walk / _idle / _attack, dan _dead = pose lemas untuk roboh & mayat
        internal class Anims { public Sprite[] walk, idle, attack; }
        static readonly Dictionary<Sprite, Anims> animOf = new Dictionary<Sprite, Anims>();
        Anims an;
        // zombie yang belum melihat pemain: mondar-mandir pelan di sekitar tempatnya
        Vector2 home, wanderTo;
        float wanderT;
        bool wandering;
        internal static void ResetStatics() { Alive.Clear(); pools.Clear(); neigh.Clear(); skins.Clear(); animOf.Clear(); animCache.Clear(); root = null; filter = default; }

        // Frame 2x resolusi asli + gutter 8 px, rata tengah, telapak kaki 12 piksel dari dasar.
        static Sprite[] AnimStrip(string n, float ppu)
        {
            var tex = Resources.Load<Texture2D>("Art/hd/" + n);
            if (!tex) return null;
            const int g = 8;
            int cell = tex.height, sz = cell - 2 * g, cnt = tex.width / cell;
            if (cnt < 1) return null;
            var res = new Sprite[cnt];
            for (int i = 0; i < cnt; i++)
            {
                res[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), new Vector2(0.5f, 12f / sz), ppu, 0, SpriteMeshType.FullRect);
                res[i].name = n + "_" + i;
            }
            return res;
        }

        static readonly Dictionary<string, Anims> animCache = new Dictionary<string, Anims>(); // per nama skin
        static float AnimPpu(string id) => id == "tank" ? 112f : 128f;

        static Anims LoadAnims(string n, float ppu)
        {
            if (animCache.TryGetValue(n, out var got)) return got;
            var a = new Anims { walk = AnimStrip(n + "_walk", ppu), idle = AnimStrip(n + "_idle", ppu), attack = AnimStrip(n + "_attack", ppu) };
            return animCache[n] = a.walk != null && a.idle != null && a.attack != null && a.attack.Length >= 8 ? a : null;
        }

        // Untuk zombie di menu utama: satu skin acak, gambarnya dimuat di latar belakang supaya menu tidak tersendat.
        internal static IEnumerator RandomAnims(string id, System.Action<Anims> done)
        {
            string n = "v3/zs_" + id + "_" + Random.Range(0, Mathf.Max(1, SkinCount(id)));
            if (!animCache.ContainsKey(n))
                foreach (var part in new[] { "_walk", "_idle", "_attack" }) yield return Resources.LoadAsync<Texture2D>("Art/hd/" + n + part);
            done(LoadAnims(n, AnimPpu(id)));
        }

        // jumlah penampilan tiap jenis (daftar di Tools/art/ZombieSDF.cs, Cast); dihitung tanpa memuat gambarnya
        static int SkinCount(string id) { switch (id) { case "walker": return 12; case "runner": return 6; case "tank": return 4; case "bloater": return 2; case "crawler": return 3; default: return 0; } }

        static Sprite[] Skins(string id)
        {
            if (skins.TryGetValue(id, out var s)) return s;
            var list = new List<Sprite>();
            for (int i = 0, c = SkinCount(id); i < c; i++)
            {
                string n = "v3/zs_" + id + "_" + i;
                var a = LoadAnims(n, AnimPpu(id));
                if (a == null) continue;
                var dead = AnimStrip(n + "_dead", AnimPpu(id));
                var pose = dead != null ? dead[0] : a.idle[0];
                list.Add(pose); animOf[pose] = a;
            }
            return skins[id] = list.ToArray();
        }

        void Play(string a, float fps, bool loop = true, bool restart = false)
        {
            if (skin) return;
            anim.Play(A(a), fps, loop, restart);
        }

        // Sprite v2 (Tools/art/import_v2.ps1): zwalker / zrunner / ztank, PPU 32, kaki 2 piksel dari dasar.
        Sprite[] A(string anim) => Art.Strip("v2/z" + def.id + "_" + anim, 32f, 2);

        void Face(Vector2 d)
        {
            if (Mathf.Abs(d.x) > 0.08f) sr.flipX = d.x < 0;
            flashSr.flipX = sr.flipX;
        }

        // ------------------------------------------------------------ pool
        public static void ResetAll(Transform parent)
        {
            Alive.Clear();
            pools.Clear();
            root = parent;
            filter = new ContactFilter2D { useLayerMask = true, layerMask = 1 << Layers.Enemy, useTriggers = false };
        }

        // exit != 0: keluar dari pintu ke arah `exit` setelah `wait` detik, digambar mulai dari `inset` unit di dalam bangunan (SpawnDoors)
        public static Enemy Spawn(EnemyDef def, Vector2 pos, bool emerge, Vector2 exit = default, float wait = 0f, float inset = 0f)
        {
            if (!root) root = Level.I ? Level.I.transform : null;
            Enemy e;
            if (pools.TryGetValue(def.id, out var st) && st.Count > 0) { e = st.Pop(); e.gameObject.SetActive(true); }
            else e = Create(def);
            e.Init(pos, emerge, exit, wait, inset);
            Alive.Add(e);
            return e;
        }

        static Enemy Create(EnemyDef def)
        {
            var go = new GameObject(def.id);
            go.transform.SetParent(root, false);
            go.layer = Layers.Enemy;
            var e = go.AddComponent<Enemy>();
            e.def = def;
            e.rb = go.AddComponent<Rigidbody2D>();
            e.rb.gravityScale = 0; e.rb.freezeRotation = true; e.rb.mass = def.mass;
            e.rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            e.col = go.AddComponent<CircleCollider2D>();
            e.col.radius = def.radius;
            float feet = -def.radius * 0.9f;
            e.feetY = feet;
            e.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            e.shadow.color = new Color(0, 0, 0, 0.55f);
            e.shadow.transform.localPosition = new Vector3(0, feet, 0);
            e.shadow.transform.localScale = new Vector3(def.radius * 1.5f, def.radius * 0.7f, 1f);
            e.visual = new GameObject("Visual").transform;
            e.visual.SetParent(go.transform, false);
            e.visual.localPosition = new Vector3(0, feet, 0);
            e.sr = Art.MakeSprite("sprite", e.visual, null, Order.Enemy, Art.LitZombie);
            e.flashSr = Art.MakeSprite("flash", e.sr.transform, null, e.sr.sortingOrder + 1, Art.Flash);
            e.anim = e.sr.gameObject.AddComponent<SpriteAnim>();
            e.anim.target = e.sr;
            e.walkSheet = def.id == "runner" ? "run" : "walk";
            var hb = new GameObject("Hurtbox");
            hb.layer = Layers.Enemy;
            hb.transform.SetParent(go.transform, false);
            e.hurtbox = hb.AddComponent<BoxCollider2D>();
            e.hurtbox.isTrigger = true;
            e.hurtbox.size = new Vector2(def.radius * 2f + 0.15f, def.height * 0.85f);
            e.hurtbox.offset = new Vector2(0, feet + def.height * 0.47f);
            go.AddComponent<Billboard>().target = e.sr.transform;
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = new[] { e.sr, e.flashSr };
            ds.offsets = new[] { 0, 1 };
            ds.feet = e.visual;
            return e;
        }

        const float ExitTime = 0.7f;
        Vector2 exitDir; float exitWait, exitIn;

        void Init(Vector2 pos, bool emerge, Vector2 exit, float wait, float inset)
        {
            exitDir = exit; exitWait = wait; exitIn = inset;
            transform.position = pos;
            rb.position = pos;
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            col.enabled = true;
            hurtbox.enabled = true;
            hp = def.hp;
            speed = def.speed * (1f + Random.Range(-Balance.SpeedVariance, Balance.SpeedVariance));
            knockVel = Vector2.zero; flinchT = 0; flashT = 0; cooldownT = 0; alertT = -1; sidestepT = 0; hurtAnimT = 0;
            flashSr.enabled = false;
            sr.color = Color.white;
            shadow.enabled = true;
            faceDir = Random.insideUnitCircle.normalized;
            if (faceDir == Vector2.zero) faceDir = Vector2.right;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one;
            visual.localPosition = new Vector3(0, feetY, 0);
            var pool = Skins(def.id);
            skin = pool.Length > 0 ? pool[Random.Range(0, pool.Length)] : null; // semua zombie memakai skin v3 beranimasi penuh
            an = skin && animOf.TryGetValue(skin, out var ao) ? ao : null;
            anim.enabled = !skin;
            if (skin) sr.sprite = an != null ? an.idle[0] : skin;
            home = pos; wandering = false; wanderT = Random.Range(0.5f, 5f);
            animPh = Random.value * 6f; deathT = 0; corpsed = false;
            Face(faceDir);
            lastPos = pos; stuckT = 1f;
            groanT = Random.Range(2f, 6f);
            checkT = Random.value * 0.2f;
            anim.speed = 1f;
            if (emerge)
            {
                state = S.Emerge; t = 0.5f;
                sr.color = new Color(1, 1, 1, 0);
                if (exit != Vector2.zero)
                {   // menunggu giliran di balik pintu: belum terlihat dan belum bisa ditembak
                    t = ExitTime; faceDir = exit; Face(exit);
                    if (wait > 0f) { rb.simulated = false; shadow.enabled = false; }
                }
                else FX.I.Anim("emerge", pos, 0, 10f, Order.Vent + 1, Art.Lit);
                AudioManager.I.Play("sfx_enemy_emerge", exit != Vector2.zero ? 0.4f : 0.7f, 0.1f, pos);
                Play(walkSheet, 9f);
            }
            else
            {
                state = S.Dormant;
                Play("idle", 5f);
                anim.speed = Random.Range(0.8f, 1.2f);
            }
        }

        Sprite[] Idle() => A("idle");

        // ---------------------------------------------------------- aktivasi
        public static void Noise(Vector2 pos, float radius)
        {
            float r2 = radius * radius;
            foreach (var e in Alive)
                if (e.state == S.Dormant && ((Vector2)e.transform.position - pos).sqrMagnitude <= r2) e.Activate(true);
        }

        public void Activate(bool propagate)
        {
            if (state != S.Dormant) return;
            state = S.Chase;
            alertT = -1;
            if (def.id == "crawler") AudioManager.I.Play("sfx_crawler_hiss", 0.9f, 0.1f, transform.position);
            else if (def.id == "bloater") AudioManager.I.Play("sfx_bloater_groan", 0.9f, 0.08f, transform.position);
            else if (def.id == "runner") AudioManager.I.Play("sfx_runner_screech", 0.8f, 0.1f, transform.position);
            else if (def.id == "tank") AudioManager.I.Play("sfx_tank_roar", 0.9f, 0.05f, transform.position);
            else if (Random.value < 0.5f) AudioManager.I.Play("sfx_walker_groan", 0.7f, 0.1f, transform.position);
            if (!propagate) return;
            Vector2 p = transform.position;
            foreach (var o in Alive)
                if (o.state == S.Dormant && o.alertT < 0 && ((Vector2)o.transform.position - p).sqrMagnitude <= Balance.AlertRadius * Balance.AlertRadius)
                    o.alertT = Balance.AlertDelay;
        }

        static bool LOS(Vector2 a, Vector2 b) => !Physics2D.Linecast(a, b, Layers.SightMask);

        // -------------------------------------------------------------- loop
        void Update()
        {
            if (state == S.Dead || Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            var pl = Player.I;
            if (!pl) return;
            if (flashT > 0) { flashT -= dt; flashSr.enabled = flashT > 0; flashSr.sprite = sr.sprite; }
            flinchT -= dt; cooldownT -= dt; hurtAnimT -= dt;
            Vector2 pos = rb.position, pp = pl.transform.position;
            float dist = Vector2.Distance(pos, pp);
            float edge = dist - def.radius - Balance.PlayerRadius;
            Vector2 toP = dist > 0.001f ? (pp - pos) / dist : Vector2.right;

            switch (state)
            {
                case S.Dormant:
                    checkT -= dt;
                    if (checkT <= 0)
                    {
                        checkT = 0.2f;
                        if (!pl.Dead && dist <= Balance.SightRange && LOS(pos, pp)) Activate(true);
                    }
                    if (alertT > 0) { alertT -= dt; if (alertT <= 0) Activate(true); }
                    break;
                case S.Emerge:
                    if (exitWait > 0f) { exitWait -= dt; if (exitWait > 0f) break; rb.simulated = true; shadow.enabled = true; }
                    t -= dt;
                    if (exitDir != Vector2.zero)
                    {   // melangkah keluar dari ambang pintu
                        faceDir = exitDir; sr.color = new Color(1, 1, 1, Mathf.Clamp01((ExitTime - t) / 0.22f));
                        if (t <= 0) { sr.color = Color.white; exitDir = Vector2.zero; state = S.Chase; }
                        break;
                    }
                    sr.color = new Color(1, 1, 1, Mathf.Clamp01(1f - t / 0.5f));
                    if (t <= 0) { sr.color = Color.white; state = S.Chase; }
                    break;
                case S.Chase:
                    if (hurtAnimT > 0) { Play("hurt", 22f, false); anim.speed = 1f; }
                    else
                    {
                        Play(walkSheet, def.id == "runner" ? 16f : 9f);
                        anim.speed = Mathf.Clamp(rb.linearVelocity.magnitude / Mathf.Max(0.1f, def.speed), 0.4f, 1.6f);
                    }
                    if (rb.linearVelocity.sqrMagnitude > 0.05f) faceDir = rb.linearVelocity.normalized;
                    if (dist < 4f) faceDir = toP;
                    groanT -= dt;
                    if (groanT <= 0)
                    {
                        groanT = Random.Range(3f, 8f);
                        AudioManager.I.Play(def.id == "runner" ? "sfx_runner_screech" : def.id == "tank" ? "sfx_tank_roar" : def.id == "crawler" ? "sfx_crawler_hiss" : def.id == "bloater" ? "sfx_bloater_groan" : "sfx_walker_groan", 0.55f, 0.12f, pos);
                    }
                    if (!pl.Dead && edge <= def.range && cooldownT <= 0) BeginWindUp(toP);
                    break;
                case S.WindUp:
                    t -= dt;
                    if (t <= 0) Strike();
                    break;
                case S.Strike:
                    break;
                case S.Recover:
                    t -= dt;
                    if (t <= 0) state = S.Chase;
                    break;
            }
            Face(faceDir);
        }

        void BeginWindUp(Vector2 dir)
        {
            state = S.WindUp;
            t = def.windup;
            lockedDir = dir;
            faceDir = dir;
            anim.speed = 1f;
            Face(dir);
            if (!skin) anim.Play(A("windup"), Mathf.Max(1, A("windup").Length) / def.windup, false, true);
            if (def.id == "tank")
            {
                tele = FX.I.Tele(0, rb.position, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, new Vector2(def.range + def.radius + 0.9f, 0), def.windup);
                AudioManager.I.Play("sfx_tank_roar", 0.8f, 0.05f, rb.position);
            }
            else if (def.id == "walker" && Random.value < 0.6f) AudioManager.I.Play("sfx_walker_attack", 0.7f, 0.1f, rb.position);
        }

        void Strike()
        {
            state = S.Recover;
            t = def.recover;
            cooldownT = def.interval;
            var pl = Player.I;
            Play("attack", 12f, false, true);
            if (def.id == "tank")
            {
                AudioManager.I.Play("sfx_tank_slam", 1f, 0.05f, rb.position);
                CameraRig.I.Shake(0.12f, 0.15f);
                FX.I.Dust(rb.position + lockedDir * 1.4f);
            }
            if (!pl || pl.Dead) return;
            Vector2 d = (Vector2)pl.transform.position - rb.position;
            float edge = d.magnitude - def.radius - Balance.PlayerRadius;
            if (edge <= def.range + 0.2f && Vector2.Angle(lockedDir, d) <= 60f)
                pl.TakeDamage(new DamageInfo { amount = def.damage, from = rb.position, dir = d.normalized, knock = def.push });
        }

        void FixedUpdate()
        {
            if (state == S.Dead) return;
            if (Game.I.State != GameState.Playing) { rb.linearVelocity = Vector2.zero; return; }
            float dt = Time.fixedDeltaTime;
            knockVel *= Mathf.Exp(-10f * dt);
            Vector2 desired = Vector2.zero;
            var pl = Player.I;
            if (state == S.Chase && pl && !pl.Dead && flinchT <= 0)
            {
                Vector2 pos = rb.position, pp = pl.transform.position;
                float dist = Vector2.Distance(pos, pp);
                Vector2 dir;
                if (dist < Balance.DirectChaseRange && !Physics2D.Linecast(pos, pp, Layers.MoveMask)) dir = (pp - pos).normalized;
                else
                {
                    dir = Level.I.flow.Dir(pos);
                    if (dir == Vector2.zero) dir = (pp - pos).normalized;
                }
                // separation
                Vector2 sep = Vector2.zero;
                int n = Physics2D.OverlapCircle(pos, Balance.SeparationRadius, filter, neigh);
                for (int i = 0, c = 0; i < n && c < 8; i++)
                {
                    if (neigh[i].attachedRigidbody == rb) continue;
                    Vector2 away = pos - (Vector2)neigh[i].transform.position;
                    float m = away.magnitude;
                    if (m > 0.001f) { sep += away / (m * m); c++; }
                }
                // anti-macet
                stuckT -= dt;
                if (stuckT <= 0)
                {
                    if (Vector2.Distance(pos, lastPos) < 0.1f && dist > 1.5f)
                    {
                        sidestep = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? 1f : -1f);
                        sidestepT = 0.4f;
                    }
                    lastPos = pos; stuckT = 1f;
                }
                if (sidestepT > 0) { sidestepT -= dt; dir = (dir + sidestep * 1.2f).normalized; }
                desired = (dir + sep * 0.25f * Balance.SeparationWeight).normalized * speed;
            }
            else if (state == S.Emerge && exitDir != Vector2.zero && exitWait <= 0f) desired = exitDir * Mathf.Min(speed, 1.5f);
            else if (state == S.Dormant && pl && ((Vector2)pl.transform.position - rb.position).sqrMagnitude < 26f * 26f) desired = Wander(dt);
            rb.linearVelocity = desired + knockVel;
        }

        // Jalan terseok ke titik dekat yang bebas halangan, berhenti sebentar, lalu jalan lagi.
        Vector2 Wander(float dt)
        {
            wanderT -= dt;
            Vector2 pos = rb.position;
            float v = speed * 0.34f;
            if (wandering)
            {
                var to = wanderTo - pos;
                if (wanderT <= 0f || to.sqrMagnitude < 0.03f) { wandering = false; wanderT = Random.Range(1.2f, 4.5f); return Vector2.zero; }
                faceDir = to.normalized;
                return faceDir * v;
            }
            if (wanderT > 0f) return Vector2.zero;
            wanderT = 0.6f; // coba lagi nanti bila arahnya terhalang
            var t2 = home + Random.insideUnitCircle * 2f;
            var d = t2 - pos;
            float len = d.magnitude;
            if (len < 0.7f || Physics2D.CircleCast(pos, def.radius + 0.1f, d / len, len, Layers.WallMask | (1 << Layers.Prop)).collider) return Vector2.zero;
            wandering = true; wanderTo = t2; wanderT = len / Mathf.Max(0.1f, v) + 0.8f;
            return Vector2.zero;
        }

        // ------------------------------------------------------------- damage
        public void TakeDamage(DamageInfo d)
        {
            if (state == S.Dead) return;
            hp -= d.amount;
            if (!d.rapid || flashT <= 0f && Random.value < 0.15f) flashT = 0.06f;
            if (def.flinch && !d.explosion) flinchT = 0.08f;
            if (def.flinch && state == S.Chase && d.amount >= 8f) hurtAnimT = 0.2f;
            if (d.knock > 0) knockVel += d.dir.normalized * d.knock * def.knockMul * 10f;
            Vector2 p = transform.position;
            FX.I.BloodHit(p - d.dir * 0.2f, d.dir);
            FX.I.BloodSplat(p + d.dir * 0.4f, false, 0.3f);
            AudioManager.I.Play("sfx_hit_flesh", 0.55f, 0.12f, p);
            if (state == S.Dormant) Activate(true);
            if (hp <= 0) Die(d.dir);
        }

        public void Kill() { if (state != S.Dead) Die(Random.insideUnitCircle.normalized, false); }

        void Die(Vector2 dir, bool reward = true)
        {
            state = S.Dead;
            Alive.Remove(this);
            if (tele) tele.Stop();
            col.enabled = false;
            hurtbox.enabled = false;
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            flashSr.enabled = false;
            shadow.enabled = false;
            sr.color = Color.white;
            Vector2 p = transform.position;
            if (dir.sqrMagnitude > 0.01f) Face(-dir); // jatuh menghadap arah datangnya tembakan
            anim.speed = 1f;
            if (skin) anim.onDone = null;
            else { anim.Play(A("death"), 14f, false, true); anim.onDone = ToCorpse; }
            if (def.id == "bloater") { BloaterBurst(p); deathT = 1f; }
            FX.I.BloodSplat(p, true);
            AudioManager.I.Play(def.id == "crawler" ? "sfx_crawler_death" : "sfx_enemy_death", 0.8f, 0.1f, p);
            AudioManager.I.Play("sfx_gore_splat", 0.5f, 0.1f, p);
            if (def.id == "tank") CameraRig.I.Shake(0.06f, 0.15f);
            if (!reward) return;
            Mission.I.OnEnemyKilled(this);
            if (def.weaponDrop > 0 && Random.value < def.weaponDrop && Pickup.RandomWeapon(out var wid))
                Pickup.CreateWeapon(Level.I.transform, p + Random.insideUnitCircle * 0.3f, wid, true, p);
            else if (Random.value < def.dropChance)
                { var k = Pickup.RandomDrop(); Pickup.Create(Level.I.transform, p + Random.insideUnitCircle * 0.3f, k, k == PickupKind.Credit ? Random.Range(5, 11) : 0, true, p); }
        }

        // Zombie gendut pecah: isi perut hijau berhamburan, melukai pemain dan zombie di sekitarnya (bisa berantai).
        void BloaterBurst(Vector2 p)
        {
            FX.I.ExplosionFx(p);
            var gore = Art.Image("v3/monsters/gore_green", 16f, new Vector2(0.5f, 0.5f));
            if (gore) FX.I.Decal(gore, p, Random.Range(0, 360f), Order.Blood + 1, Random.Range(1.1f, 1.4f));
            for (int i = 0; i < 6; i++) FX.I.BloodSplat(p + Random.insideUnitCircle * 1.6f, i < 2);
            AudioManager.I.Play("sfx_bloater_burst", 1f, 0.06f, p);
            CameraRig.I.Shake(0.22f, 0.25f);
            Noise(p, Balance.HearRange);
            var hits = Physics2D.OverlapCircleAll(p, Balance.BloaterBlastRadius, Layers.BlastMask);
            var done = new HashSet<IDamageable>();
            foreach (var c in hits)
            {
                var dmg = c.GetComponentInParent<IDamageable>();
                if (dmg == null || ReferenceEquals(dmg, this) || !done.Add(dmg)) continue;
                var dir = (Vector2)c.transform.position - p;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Random.insideUnitCircle.normalized;
                float amount = dmg is Player ? Balance.BloaterBlastPlayer : Balance.BloaterBlastEnemy;
                dmg.TakeDamage(new DamageInfo { amount = amount, from = p, dir = dir, knock = 1.4f, explosion = true });
            }
        }

        // Animasi prosedural untuk skin pose tunggal: titik putar di telapak kaki.
        void LateUpdate()
        {
            if (!skin) return;
            float dt = Time.deltaTime;
            float face = sr.flipX ? -1f : 1f;
            float tilt = 0f, sy = 1f, bob = 0f;
            bool runner = def.id == "runner", tank = def.id == "tank";
            bool crawler = def.id == "crawler", bloater = def.id == "bloater";
            if (state == S.Dead && bloater) { if (!corpsed) { corpsed = true; Pool(); } return; } // hancur tanpa mayat
            if (crawler && state == S.Dead)
            {
                // sudah di tanah: ambruk rata, tanpa berputar
                if (corpsed) return;
                deathT += dt;
                float q = Mathf.Clamp01(deathT / 0.3f);
                if (an != null) sr.sprite = an.attack[q < 0.5f ? 7 : 1];
                visual.localScale = new Vector3(1f + q * 0.06f, 1f - q * 0.35f, 1f);
                if (deathT >= 0.35f) { visual.localRotation = Quaternion.identity; ToCorpse(); }
                return;
            }
            if (state == S.Dead)
            {
                if (corpsed) return;
                if (an != null) sr.sprite = skin;
                deathT += dt;
                float k = Mathf.Clamp01(deathT / 0.42f);
                tilt = face * 88f * k * k;            // roboh ke belakang
                sy = 1f - 0.08f * k;
                if (deathT >= 0.5f) { visual.localRotation = Quaternion.Euler(0, 0, tilt); ToCorpse(); return; }
            }
            else
            {
                float spd = rb ? rb.linearVelocity.magnitude : 0f;
                bool moving = (state == S.Chase || state == S.Dormant) && spd > 0.12f;
                float freq = runner ? 14f : crawler ? 12.5f : tank ? 5.5f : 7.5f;
                animPh += dt * (moving ? freq * Mathf.Clamp(spd / Mathf.Max(0.1f, def.speed), an != null ? 0.36f : 0.5f, 1.5f) : an != null ? 2.4f : 1.7f);
                if (an != null)
                {
                    // semua gerak tubuh ada di frame (kaki, lutut, tangan, kepala); transform hanya condong sedikit
                    if (state == S.WindUp)
                    {
                        float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.windup));
                        sr.sprite = an.attack[Mathf.Min(3, (int)(k * 4f))]; tilt = face * 5f * k;
                    }
                    else if (state == S.Strike || state == S.Recover)
                    {
                        float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.recover));
                        sr.sprite = an.attack[4 + Mathf.Min(3, (int)(k * 4f))]; tilt = -face * 8f * (1f - k);
                    }
                    else
                    {
                        var cyc = moving ? an.walk : an.idle;
                        sr.sprite = cyc[(int)(animPh / (2f * Mathf.PI) * cyc.Length) % cyc.Length];
                        if (moving && state == S.Chase) tilt = -face * (runner ? 8f : tank || bloater ? 2f : 3.5f);
                    }
                }
                else if (moving)
                {
                    bob = Mathf.Abs(Mathf.Sin(animPh)) * (tank ? 0.07f : 0.05f);
                    tilt = Mathf.Sin(animPh) * (runner ? 6f : 4.5f) - face * (runner ? 9f : tank ? 2f : 4f);
                    sy = 1f - Mathf.Abs(Mathf.Cos(animPh)) * 0.035f;
                }
                else { tilt = Mathf.Sin(animPh) * 2.2f; sy = 1f + Mathf.Sin(animPh * 1.3f) * 0.016f; }
                if (an == null && state == S.WindUp) { float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.windup)); tilt = face * 13f * k; sy = 1f + 0.05f * k; }
                if (an == null && state == S.Recover) { float k = Mathf.Clamp01(t / Mathf.Max(0.01f, def.recover)); tilt = -face * 17f * k; bob = 0.04f * k; }
                if (crawler) tilt *= 0.25f; // merayap rendah: badan tidak condong
                if (hurtAnimT > 0) tilt += face * (crawler ? 3f : 9f);
                if (state == S.Emerge && exitDir == Vector2.zero) sy *= 0.4f + 0.6f * Mathf.Clamp01(1f - t / 0.5f);
            }
            visual.localRotation = Quaternion.Euler(0, 0, tilt);
            visual.localScale = new Vector3(2f - sy, sy, 1f);
            var off = state == S.Emerge && exitDir != Vector2.zero ? -exitDir * (exitIn * Mathf.SmoothStep(0f, 1f, t / ExitTime)) : Vector2.zero; // digambar dari balik pintu
            visual.localPosition = new Vector3(off.x, feetY + bob + off.y, 0);
        }

        void ToCorpse()
        {
            if (!this || !gameObject.activeSelf) return;
            corpsed = true;
            var corpse = FX.I.Decal(sr.sprite, visual.position, skin ? visual.eulerAngles.z : 0f, Order.Corpse, 1f, skin ? new Color(0.72f, 0.7f, 0.7f) : (Color?)null);
            corpse.flipX = sr.flipX;
            Pool();
        }

        void Pool()
        {
            gameObject.SetActive(false);
            if (!pools.TryGetValue(def.id, out var st)) pools[def.id] = st = new Stack<Enemy>();
            st.Push(this);
        }
    }
}
