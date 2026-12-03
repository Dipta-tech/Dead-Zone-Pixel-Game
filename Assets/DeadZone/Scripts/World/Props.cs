using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    public struct DamageInfo
    {
        public float amount;
        public Vector2 from;     // posisi sumber
        public Vector2 dir;      // arah dorongan
        public float knock;      // jarak dorong (unit)
        public bool explosion;
    }

    public interface IDamageable
    {
        void TakeDamage(DamageInfo d);
    }

    // ---------------------------------------------------------------- ledakan
    public static class Explosion
    {
        public static void At(Vector2 pos, float delay = 0f)
        {
            if (delay > 0f) { Game.I.Delay(delay, () => At(pos)); return; }
            FX.I.ExplosionFx(pos);
            AudioManager.I.Play(Random.value < 0.5f ? "sfx_explosion_1" : "sfx_explosion_2", 1f, 0.05f);
            CameraRig.I?.Shake(0.25f, 0.2f);
            Enemy.Noise(pos, Balance.HearRange);
            var hits = Physics2D.OverlapCircleAll(pos, Balance.ExplRadius + 1.7f, Layers.BlastMask);
            var done = new HashSet<IDamageable>();
            foreach (var c in hits)
            {
                var dmg = c.GetComponentInParent<IDamageable>();
                if (dmg == null || done.Contains(dmg)) continue;
                float d = Vector2.Distance(pos, c.ClosestPoint(pos));
                if (d > Balance.ExplRadius) continue;
                done.Add(dmg);
                float amount = Mathf.Lerp(Balance.ExplCenter, Balance.ExplEdge, d / Balance.ExplRadius);
                if (dmg is Player) amount *= Balance.SelfDamageMul;
                var dir = ((Vector2)c.transform.position - pos);
                dmg.TakeDamage(new DamageInfo { amount = amount, from = pos, dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Random.insideUnitCircle.normalized, knock = 1.2f, explosion = true });
            }
        }
    }

    // ---------------------------------------------------------------- pintu
    public enum DoorKind { Auto, Red, Blue }

    public class Door : MonoBehaviour
    {
        public List<Vector2Int> cells;
        public bool vertical;
        public DoorKind kind;
        public readonly List<Room> rooms = new List<Room>();
        public int lockCount;
        public bool unlockedByKey;
        public Rect Bounds;
        bool open;
        float anim, closeTimer, lockedMsgCooldown;
        BoxCollider2D col;
        readonly List<SpriteRenderer> slabs = new List<SpriteRenderer>();
        readonly List<Vector3> slabHome = new List<Vector3>();
        Light2D lamp;

        public bool BlocksPath => lockCount > 0 || (kind != DoorKind.Auto && !unlockedByKey);
        public Vector2 Center => Bounds.center;

        public static Door Create(Transform parent, List<Vector2Int> cells, bool vertical, DoorKind kind)
        {
            var go = new GameObject("Door " + kind);
            go.transform.SetParent(parent, false);
            go.layer = Layers.Wall;
            var d = go.AddComponent<Door>();
            d.cells = cells; d.vertical = vertical; d.kind = kind;
            var a = cells[0]; var b = cells[cells.Count - 1];
            d.Bounds = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x) + 1, Mathf.Max(a.y, b.y) + 1);
            go.transform.position = d.Bounds.center;
            d.col = go.AddComponent<BoxCollider2D>();
            d.col.size = vertical ? new Vector2(0.6f, d.Bounds.height) : new Vector2(d.Bounds.width, 0.6f);
            var spr = Art.Frame("door", kind == DoorKind.Auto ? 1 : kind == DoorKind.Red ? 2 : 3);
            foreach (var c in cells)
            {
                var sr = Art.MakeSprite("slab", go.transform, spr, Order.Door);
                sr.transform.position = Level.Center(c.x, c.y);
                if (vertical) sr.transform.rotation = Quaternion.Euler(0, 0, 90);
                d.slabs.Add(sr);
                d.slabHome.Add(sr.transform.localPosition);
            }
            if (kind != DoorKind.Auto)
            {
                d.lamp = LightKit.Make("DoorLamp", go.transform, Light2D.LightType.Point);
                d.lamp.color = kind == DoorKind.Red ? new Color(1f, 0.3f, 0.3f) : new Color(0.3f, 0.5f, 1f);
                d.lamp.pointLightOuterRadius = 3f; d.lamp.intensity = 0.7f;
            }
            return d;
        }

        static bool Near(Vector2 p, Rect r, float dist)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0, p.x - r.xMax);
            float dy = Mathf.Max(r.yMin - p.y, 0, p.y - r.yMax);
            return dx * dx + dy * dy <= dist * dist;
        }

        bool EnemyNear(float dist)
        {
            foreach (var e in Enemy.Alive)
                if (e.Active && Near(e.transform.position, Bounds, dist)) return true;
            return false;
        }

        bool Occupied()
        {
            var size = vertical ? new Vector2(0.9f, Bounds.height) : new Vector2(Bounds.width, 0.9f);
            return Physics2D.OverlapBox(Bounds.center, size, 0, (1 << Layers.Player) | (1 << Layers.Enemy));
        }

        public void ForceUnlock() { unlockedByKey = true; Level.I.MarkFlowDirty(); }

        void Update()
        {
            var pl = Player.I;
            if (!pl || Game.I.State != GameState.Playing) return;
            Vector2 pp = pl.transform.position;
            bool locked = lockCount > 0;
            bool want = false;
            lockedMsgCooldown -= Time.deltaTime;
            if (!locked)
            {
                if (kind == DoorKind.Auto) want = Near(pp, Bounds, 2.2f) || EnemyNear(1.6f);
                else
                {
                    bool red = kind == DoorKind.Red;
                    if (!unlockedByKey && Near(pp, Bounds, 2.5f))
                    {
                        if (Mission.I.HasKey(red))
                        {
                            unlockedByKey = true;
                            Level.I.MarkFlowDirty();
                            Mission.I.OnDoorUnlocked(this);
                        }
                        else if (lockedMsgCooldown <= 0)
                        {
                            lockedMsgCooldown = 3f;
                            AudioManager.I.Play("sfx_door_locked", 0.8f);
                            HUD.I?.Toast(red ? "BUTUH KARTU MERAH" : "BUTUH KARTU BIRU", red ? UIKit.Red : UIKit.Blue);
                        }
                    }
                    want = unlockedByKey && (Near(pp, Bounds, 2.5f) || EnemyNear(1.6f));
                }
            }
            if (want) closeTimer = 1f; else closeTimer -= Time.deltaTime;
            bool target = !locked && (want || closeTimer > 0 || Occupied());
            if (locked && open && Occupied()) target = true; // jangan menjepit
            if (target != open)
            {
                open = target;
                col.enabled = !open;
                if (Vector2.Distance(pp, Bounds.center) < 12f) AudioManager.I.Play("sfx_door_open", 0.7f, 0.05f, Bounds.center);
                Level.I.MarkFlowDirty();
            }
            anim = Mathf.MoveTowards(anim, open ? 1 : 0, Time.deltaTime / 0.25f);
            int n = slabs.Count;
            for (int i = 0; i < n; i++)
            {
                float side = i < n / 2 ? -1f : 1f;
                var axis = vertical ? Vector3.up : Vector3.right;
                slabs[i].transform.localPosition = slabHome[i] + axis * side * anim * (n / 2f);
                slabs[i].enabled = anim < 0.99f;
            }
            if (lamp) lamp.intensity = unlockedByKey ? 0.25f : 0.7f + Mathf.Sin(Time.time * 4f) * 0.15f;
        }
    }

    // ------------------------------------------------------------ barel peledak
    public class Barrel : MonoBehaviour, IDamageable
    {
        float hp = Balance.BarrelHP;
        bool dead;
        SpriteRenderer sr;

        public static Barrel Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Barrel");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Prop;
            var b = go.AddComponent<Barrel>();
            b.sr = Art.MakeSprite("sprite", go.transform, Art.Frame("barrel", 0), Order.Prop);
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = 0.42f;
            return b;
        }

        public void TakeDamage(DamageInfo d)
        {
            if (dead) return;
            hp -= d.amount;
            sr.sprite = Art.Frame("barrel", 1);
            if (!d.explosion) AudioManager.I.Play("sfx_barrel_hit", 0.6f, 0.1f, transform.position);
            if (hp <= 0)
            {
                dead = true;
                Vector2 p = transform.position;
                Level.I?.SetCellBlocked(p, false);
                Destroy(gameObject);
                Explosion.At(p, d.explosion ? Balance.ChainDelay : 0f);
            }
        }
    }

    // ------------------------------------------------------------ peti perbekalan
    public class Crate : MonoBehaviour
    {
        public bool opened;
        SpriteRenderer sr;

        public static Crate Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("SupplyCrate");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Prop;
            var c = go.AddComponent<Crate>();
            c.sr = Art.MakeSprite("sprite", go.transform, Art.Frame("crate", 0), Order.Prop);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.9f, 0.9f);
            return c;
        }

        public void Open(Vector2 towards)
        {
            if (opened) return;
            opened = true;
            sr.sprite = Art.Frame("crate", 1);
            AudioManager.I.Play("sfx_crate_open");
            Vector2 p = transform.position;
            var dir = (towards - p).normalized;
            int n = Random.Range(1, 3);
            for (int i = 0; i < n; i++)
            {
                var spot = p + dir * 1.0f + new Vector2(-dir.y, dir.x) * (i - (n - 1) * 0.5f) * 0.7f;
                int k = Random.Range(0, 3);
                if (k == 0) Pickup.Create(transform.parent, spot, PickupKind.Health, 0, true, p);
                else if (k == 1) Pickup.Create(transform.parent, spot, PickupKind.Ammo, 0, true, p);
                else Pickup.Create(transform.parent, spot, PickupKind.Credit, Random.Range(30, 61), true, p);
            }
        }
    }

    // ------------------------------------------------------------------ pickup
    public enum PickupKind { Health, Armor, Ammo, Credit, RedKey, BlueKey }

    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int amount;
        SpriteRenderer sr;
        Vector2 home, popFrom;
        float t, pop = 1f;
        bool taken;

        public static Pickup Create(Transform parent, Vector2 pos, PickupKind kind, int amount, bool popOut, Vector2? from = null)
        {
            var go = new GameObject("Pickup " + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Trigger;
            var p = go.AddComponent<Pickup>();
            p.kind = kind; p.amount = amount; p.home = pos;
            p.popFrom = from ?? pos;
            p.pop = popOut ? 0f : 1f;
            p.t = Random.value * 3f;
            int frame = kind == PickupKind.Health ? 0 : kind == PickupKind.Armor ? 1 : kind == PickupKind.Ammo ? 2 : kind == PickupKind.Credit ? 3 : kind == PickupKind.RedKey ? 4 : 5;
            p.sr = Art.MakeSprite("sprite", go.transform, Art.Frame("pickups", frame), Order.Pickup, Art.Unlit);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var c = go.AddComponent<CircleCollider2D>();
            c.isTrigger = true; c.radius = 0.3f;
            if (kind == PickupKind.RedKey || kind == PickupKind.BlueKey)
            {
                var l = LightKit.Make("KeyLight", go.transform, Light2D.LightType.Point);
                l.color = kind == PickupKind.RedKey ? new Color(1f, 0.3f, 0.3f) : new Color(0.3f, 0.5f, 1f);
                l.pointLightOuterRadius = 2.5f; l.intensity = 0.9f;
            }
            return p;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (pop < 1f)
            {
                pop = Mathf.Min(1f, pop + Time.deltaTime / 0.3f);
                var p = Vector2.Lerp(popFrom, home, pop) + Vector2.up * Mathf.Sin(pop * Mathf.PI) * 0.6f;
                transform.position = p;
                return;
            }
            sr.transform.localPosition = new Vector3(0, Mathf.Sin(t * 3f) * 0.06f, 0);
            float blink = 0.75f + 0.25f * Mathf.Sin(t * 5f);
            sr.color = new Color(blink + 0.25f, blink + 0.25f, blink + 0.25f, 1f);
        }

        void OnTriggerEnter2D(Collider2D other) => OnTriggerStay2D(other);

        void OnTriggerStay2D(Collider2D other)
        {
            if (taken || pop < 1f || Game.I.State != GameState.Playing) return;
            var pl = other.GetComponentInParent<Player>();
            if (!pl || pl.Dead) return;
            if (TryApply(pl))
            {
                taken = true;
                Destroy(gameObject);
            }
        }

        bool TryApply(Player pl)
        {
            switch (kind)
            {
                case PickupKind.Health:
                    if (!pl.Heal(Balance.PickupHealth)) return false;
                    AudioManager.I.Play("sfx_pickup_health"); HUD.I?.Toast("+" + (int)Balance.PickupHealth + " HP", UIKit.Red); return true;
                case PickupKind.Armor:
                    if (!pl.AddArmor(Balance.PickupArmor)) return false;
                    AudioManager.I.Play("sfx_pickup_armor"); HUD.I?.Toast("+" + (int)Balance.PickupArmor + " ARMOR", UIKit.Blue); return true;
                case PickupKind.Ammo:
                    {
                        var r = pl.AddAmmoPickup();
                        if (r == null) return false;
                        AudioManager.I.Play(r == "credit" ? "sfx_pickup_credit" : "sfx_pickup_ammo");
                        HUD.I?.Toast(r == "credit" ? "+10 CR" : r, UIKit.Amber);
                        return true;
                    }
                case PickupKind.Credit:
                    Mission.I.AddCredits(amount, false);
                    AudioManager.I.Play("sfx_pickup_credit"); HUD.I?.Toast("+" + amount + " CR", UIKit.Amber); return true;
                case PickupKind.RedKey:
                case PickupKind.BlueKey:
                    Mission.I.CollectKey(kind == PickupKind.RedKey);
                    return true;
            }
            return false;
        }
    }

    public class Keycard
    {
        public static Keycard Create(Transform parent, Vector2 pos, bool red)
        {
            var p = Pickup.Create(parent, pos, red ? PickupKind.RedKey : PickupKind.BlueKey, 0, false);
            return new Keycard { red = red, pickup = p, pos = pos };
        }
        public bool red;
        public Pickup pickup;
        public Vector2 pos;
    }

    // ---------------------------------------------------------- ventilasi spawn
    public class SpawnVent : MonoBehaviour
    {
        public static SpawnVent Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("SpawnVent");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            Art.MakeSprite("sprite", go.transform, Art.Frame("vent", 0), Order.Vent);
            return go.AddComponent<SpawnVent>();
        }
    }

    // --------------------------------------------------------------- extraction
    public class Extraction : MonoBehaviour
    {
        public bool active;
        SpriteRenderer sr;
        Light2D glow;

        public static Extraction Create(Transform parent, Vector2 center)
        {
            var go = new GameObject("ExtractionZone");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var e = go.AddComponent<Extraction>();
            e.sr = Art.MakeSprite("pad", go.transform, Art.Frame("extraction", 0), Order.Extraction, Art.Unlit);
            e.sr.color = new Color(0.6f, 0.6f, 0.65f);
            e.glow = LightKit.Make("ExtractLight", go.transform, Light2D.LightType.Point);
            e.glow.color = new Color(0.47f, 0.69f, 0.29f);
            e.glow.pointLightOuterRadius = 4.5f;
            e.glow.intensity = 0f;
            return e;
        }

        public void Activate()
        {
            if (active) return;
            active = true;
            sr.sprite = Art.Frame("extraction", 1);
            AudioManager.I.Play("sfx_extraction_ready");
        }

        void Update()
        {
            if (!active) return;
            float p = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f);
            sr.color = new Color(p, p, p, 1);
            glow.intensity = 0.8f + 0.4f * Mathf.Sin(Time.time * 4f);
            var pl = Player.I;
            if (pl && !pl.Dead && Game.I.State == GameState.Playing)
            {
                Vector2 d = (Vector2)pl.transform.position - (Vector2)transform.position;
                if (Mathf.Abs(d.x) < 1.8f && Mathf.Abs(d.y) < 1.8f) Mission.I.Extract();
            }
        }
    }

    // ------------------------------------------------------------------ ambush
    public class AmbushZone : MonoBehaviour
    {
        public AmbushJson data;
        public Room room;
        public Rect zone;
        public List<SpawnVent> vents;
        public bool triggered, cleared;
        readonly List<EnemyDef> queue = new List<EnemyDef>();
        readonly List<Enemy> spawned = new List<Enemy>();
        float timer;
        List<Door> lockedDoors;

        public static AmbushZone Create(Transform parent, AmbushJson a, Room room, Rect zone, List<SpawnVent> vents)
        {
            var go = new GameObject("Ambush " + a.id);
            go.transform.SetParent(parent, false);
            var z = go.AddComponent<AmbushZone>();
            z.data = a; z.room = room; z.zone = zone; z.vents = vents;
            return z;
        }

        void Trigger()
        {
            triggered = true;
            lockedDoors = Level.I.doors.FindAll(d => d.rooms.Contains(room));
            foreach (var d in lockedDoors) d.lockCount++;
            Level.I.MarkFlowDirty();
            AudioManager.I.Play("sfx_ambush_alarm");
            AudioManager.I.SetCombat(true);
            HUD.I?.Banner("AMBUSH!", UIKit.Red);
            CameraRig.I?.Shake(0.08f, 0.3f);
            for (int i = 0; i < data.walkers; i++) queue.Add(Balance.Walker);
            for (int i = 0; i < data.runners; i++) queue.Add(Balance.Runner);
            // acak, tetapi Tank selalu di sepertiga akhir
            for (int i = queue.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (queue[i], queue[j]) = (queue[j], queue[i]); }
            for (int i = 0; i < data.tanks; i++)
            {
                int lo = Mathf.CeilToInt((queue.Count + 1) * 2f / 3f);
                queue.Insert(Random.Range(Mathf.Min(lo, queue.Count), queue.Count + 1), Balance.Tank);
            }
            timer = Balance.AmbushDelay;
            Mission.I.OnAmbushStarted(this);
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing || cleared) return;
            var pl = Player.I;
            if (!pl || pl.Dead) return;
            if (!triggered)
            {
                if (zone.Contains(pl.transform.position)) Trigger();
                return;
            }
            if (room.light) room.light.color = Color.Lerp(new Color(1f, 0.15f, 0.15f), new Color(0.4f, 0.05f, 0.05f), Mathf.PingPong(Time.time * 2.5f, 1f));
            spawned.RemoveAll(e => !e || e.IsDead);
            timer -= Time.deltaTime;
            if (queue.Count > 0 && timer <= 0)
            {
                if (spawned.Count >= Balance.AmbushAlive || Enemy.Alive.Count >= Balance.EnemyCap) { timer = 0.2f; return; }
                var ok = vents.FindAll(v => Vector2.Distance(v.transform.position, pl.transform.position) > Balance.SpawnMinDist);
                if (ok.Count == 0) { timer = 0.3f; return; }
                var v = ok[Random.Range(0, ok.Count)];
                spawned.Add(Enemy.Spawn(queue[0], v.transform.position, true));
                queue.RemoveAt(0);
                timer = Balance.SpawnInterval;
            }
            if (queue.Count == 0 && spawned.Count == 0) Clear();
        }

        void Clear()
        {
            cleared = true;
            foreach (var d in lockedDoors) d.lockCount = Mathf.Max(0, d.lockCount - 1);
            Level.I.MarkFlowDirty();
            if (room.light) room.light.color = Color.white * 0.8f;
            AudioManager.I.Play("sfx_area_clear");
            AudioManager.I.SetCombat(false);
            HUD.I?.Banner("AREA AMAN", UIKit.Green);
            Mission.I.OnAmbushCleared(this);
        }
    }

    // ------------------------------------------------------------- pemicu boss
    public class BossTrigger : MonoBehaviour
    {
        public Rect zone;
        public Room room;
        public Boss boss;
        public List<SpawnVent> vents;
        public bool fired;
        public List<Door> lockedDoors;

        public static BossTrigger Create(Transform parent, Rect zone, Room room, Boss boss, List<SpawnVent> vents)
        {
            var go = new GameObject("BossTrigger");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<BossTrigger>();
            t.zone = zone; t.room = room; t.boss = boss; t.vents = vents;
            boss.vents = vents;
            return t;
        }

        void Update()
        {
            if (fired || Game.I.State != GameState.Playing) return;
            var pl = Player.I;
            if (pl && !pl.Dead && zone.Contains(pl.transform.position))
            {
                fired = true;
                lockedDoors = Level.I.doors.FindAll(d => d.rooms.Contains(room));
                foreach (var d in lockedDoors) d.lockCount++;
                Level.I.MarkFlowDirty();
                boss.Wake(this);
                Mission.I.OnBossTriggered();
            }
        }

        public void Release()
        {
            if (lockedDoors == null) return;
            foreach (var d in lockedDoors) d.lockCount = Mathf.Max(0, d.lockCount - 1);
            Level.I.MarkFlowDirty();
        }
    }

    // ------------------------------------------------------------------ granat
    public class Grenade : MonoBehaviour
    {
        Vector2 from, to;
        float t;
        SpriteRenderer sr, shadow;
        float beep;

        public static void Throw(Vector2 from, Vector2 target)
        {
            var dir = target - from;
            float dist = Mathf.Min(dir.magnitude, Balance.GrenadeRange);
            dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            var hit = Physics2D.CircleCast(from, 0.2f, dir, dist, Layers.WallMask | (1 << Layers.Prop));
            if (hit.collider) dist = Mathf.Max(0f, hit.distance - 0.3f);
            var go = new GameObject("Grenade");
            go.transform.SetParent(Level.I.transform, false);
            var g = go.AddComponent<Grenade>();
            g.from = from; g.to = from + dir * dist;
            g.shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            g.shadow.color = new Color(0, 0, 0, 0.5f);
            g.shadow.transform.localScale = Vector3.one * 0.3f;
            g.sr = Art.MakeSprite("sprite", go.transform, Art.Frame("grenade", 0), Order.Fx, Art.Unlit);
            AudioManager.I.Play("sfx_grenade_throw", 0.8f);
        }

        void Update()
        {
            t += Time.deltaTime;
            float f = Mathf.Clamp01(t / Balance.GrenadeFlight);
            Vector2 p = Vector2.Lerp(from, to, 1f - (1f - f) * (1f - f));
            transform.position = p;
            sr.transform.localPosition = new Vector3(0, Mathf.Sin(f * Mathf.PI) * 0.9f, 0);
            sr.transform.Rotate(0, 0, -720f * Time.deltaTime * (1f - f));
            beep -= Time.deltaTime;
            float left = Balance.GrenadeFuse - t;
            if (beep <= 0)
            {
                beep = left > 0.5f ? 0.3f : 0.12f;
                sr.sprite = Art.Frame("grenade", 1);
                AudioManager.I.Play("sfx_grenade_beep", 0.5f, 0f, p);
                Game.I.Delay(0.06f, () => { if (sr) sr.sprite = Art.Frame("grenade", 0); });
            }
            if (t >= Balance.GrenadeFuse)
            {
                Destroy(gameObject);
                Explosion.At(p);
            }
        }
    }
}
