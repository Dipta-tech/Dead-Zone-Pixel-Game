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
        public bool Active => state != S.Dormant && state != S.Dead;
        public bool IsDead => state == S.Dead;
        public float hp;
        float speed, t, cooldownT, flinchT, flashT, checkT, alertT = -1f, stuckT, sidestepT, groanT;
        Vector2 lastPos, lockedDir, knockVel, sidestep, faceDir = Vector2.right;
        Rigidbody2D rb;
        CircleCollider2D col;
        Transform visual;
        SpriteRenderer sr, flashSr, shadow;
        SpriteAnim anim;
        Telegraph tele;
        string walkSheet;

        // ------------------------------------------------------------ pool
        public static void ResetAll(Transform parent)
        {
            Alive.Clear();
            pools.Clear();
            root = parent;
            filter = new ContactFilter2D { useLayerMask = true, layerMask = 1 << Layers.Enemy, useTriggers = false };
        }

        public static Enemy Spawn(EnemyDef def, Vector2 pos, bool emerge)
        {
            if (!root) root = Level.I ? Level.I.transform : null;
            Enemy e;
            if (pools.TryGetValue(def.id, out var st) && st.Count > 0) { e = st.Pop(); e.gameObject.SetActive(true); }
            else e = Create(def);
            e.Init(pos, emerge);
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
            e.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            e.shadow.color = new Color(0, 0, 0, 0.5f);
            e.shadow.transform.localScale = Vector3.one * (def.radius * 1.3f);
            e.visual = new GameObject("Visual").transform;
            e.visual.SetParent(go.transform, false);
            e.sr = Art.MakeSprite("sprite", e.visual, null, Order.Enemy + (def == Balance.Tank ? 2 : 0));
            e.flashSr = Art.MakeSprite("flash", e.sr.transform, null, e.sr.sortingOrder + 1, Art.Flash);
            e.anim = e.sr.gameObject.AddComponent<SpriteAnim>();
            e.anim.target = e.sr;
            e.walkSheet = def.id == "runner" ? "runner_run" : def.id + "_walk";
            return e;
        }

        void Init(Vector2 pos, bool emerge)
        {
            transform.position = pos;
            rb.position = pos;
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            col.enabled = true;
            hp = def.hp;
            speed = def.speed * (1f + Random.Range(-Balance.SpeedVariance, Balance.SpeedVariance));
            knockVel = Vector2.zero; flinchT = 0; flashT = 0; cooldownT = 0; alertT = -1; sidestepT = 0;
            flashSr.enabled = false;
            sr.color = Color.white;
            shadow.enabled = true;
            faceDir = Random.insideUnitCircle.normalized;
            if (faceDir == Vector2.zero) faceDir = Vector2.right;
            visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(faceDir.y, faceDir.x) * Mathf.Rad2Deg);
            lastPos = pos; stuckT = 1f;
            groanT = Random.Range(2f, 6f);
            checkT = Random.value * 0.2f;
            anim.speed = 1f;
            if (emerge)
            {
                state = S.Emerge; t = 0.5f;
                sr.color = new Color(1, 1, 1, 0);
                FX.I.Anim("emerge", pos, 0, 10f, Order.Vent + 1, Art.Lit);
                AudioManager.I.Play("sfx_enemy_emerge", 0.7f, 0.1f, pos);
                anim.Play(Art.Frames(walkSheet), 8f);
            }
            else
            {
                state = S.Dormant;
                anim.Play(Idle(), 2f);
            }
        }

        Sprite[] Idle() => def.id == "tank" ? new[] { Art.Frame("tank_walk", 0), Art.Frame("tank_walk", 1) } : Art.Frames(def.id + "_idle");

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
            if (def.id == "runner") AudioManager.I.Play("sfx_runner_screech", 0.8f, 0.1f, transform.position);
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
            flinchT -= dt; cooldownT -= dt;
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
                    t -= dt;
                    sr.color = new Color(1, 1, 1, Mathf.Clamp01(1f - t / 0.5f));
                    if (t <= 0) { sr.color = Color.white; state = S.Chase; }
                    break;
                case S.Chase:
                    anim.Play(Art.Frames(walkSheet), def.id == "runner" ? 12f : 7f);
                    anim.speed = Mathf.Clamp(rb.linearVelocity.magnitude / Mathf.Max(0.1f, def.speed), 0.3f, 1.6f);
                    if (rb.linearVelocity.sqrMagnitude > 0.05f) faceDir = rb.linearVelocity.normalized;
                    if (dist < 4f) faceDir = toP;
                    groanT -= dt;
                    if (groanT <= 0)
                    {
                        groanT = Random.Range(3f, 8f);
                        AudioManager.I.Play(def.id == "runner" ? "sfx_runner_screech" : def.id == "tank" ? "sfx_tank_roar" : "sfx_walker_groan", 0.5f, 0.12f, pos);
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
            float ang = Mathf.Atan2(faceDir.y, faceDir.x) * Mathf.Rad2Deg;
            visual.rotation = Quaternion.RotateTowards(visual.rotation, Quaternion.Euler(0, 0, ang), 540f * dt);
        }

        void BeginWindUp(Vector2 dir)
        {
            state = S.WindUp;
            t = def.windup;
            lockedDir = dir;
            faceDir = dir;
            anim.speed = 1f;
            anim.Play(Art.Frames(def.id + "_windup"), Mathf.Max(1, Art.Frames(def.id + "_windup").Length) / def.windup, false, true);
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
            string atk = def.id == "tank" ? "tank_slam" : def.id + "_attack";
            anim.Play(Art.Frames(atk), 14f, false, true);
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
                if (dist < Balance.DirectChaseRange && LOS(pos, pp)) dir = (pp - pos).normalized;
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
            rb.linearVelocity = desired + knockVel;
        }

        // ------------------------------------------------------------- damage
        public void TakeDamage(DamageInfo d)
        {
            if (state == S.Dead) return;
            hp -= d.amount;
            flashT = 0.06f;
            if (def.flinch && !d.explosion) flinchT = 0.08f;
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
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            flashSr.enabled = false;
            shadow.enabled = false;
            sr.color = Color.white;
            Vector2 p = transform.position;
            if (dir.sqrMagnitude > 0.01f) visual.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(-dir.y, -dir.x) * Mathf.Rad2Deg);
            anim.speed = 1f;
            anim.Play(Art.Frames(def.id + "_death"), 12f, false, true);
            anim.onDone = ToCorpse;
            FX.I.BloodSplat(p, true);
            AudioManager.I.Play("sfx_enemy_death", 0.7f, 0.1f, p);
            AudioManager.I.Play("sfx_gore_splat", 0.5f, 0.1f, p);
            if (def.id == "tank") CameraRig.I.Shake(0.06f, 0.15f);
            if (!reward) return;
            Mission.I.OnEnemyKilled(this);
            if (Random.value < def.dropChance)
            {
                float r = Random.value;
                var k = r < 0.4f ? PickupKind.Ammo : r < 0.7f ? PickupKind.Health : PickupKind.Credit;
                Pickup.Create(Level.I.transform, p + Random.insideUnitCircle * 0.3f, k, Random.Range(5, 11), true, p);
            }
        }

        void ToCorpse()
        {
            if (!this || !gameObject.activeSelf) return;
            FX.I.Decal(sr.sprite, transform.position, visual.eulerAngles.z, Order.Corpse);
            gameObject.SetActive(false);
            if (!pools.TryGetValue(def.id, out var st)) pools[def.id] = st = new Stack<Enemy>();
            st.Push(this);
        }
    }
}
