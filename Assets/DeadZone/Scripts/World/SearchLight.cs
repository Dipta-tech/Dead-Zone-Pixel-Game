using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Lampu sorot menara: kepala lampu berputar, batang cahaya tampak di udara dari lensa ke tanah, dan lingkaran terang yang
    // bergerak di tanah. Diam: menyapu jalan tol. Ada zombie: mengejar & menyorot satu zombie 1,5-3 detik lalu pindah ke zombie
    // lain; tiap menara memilih zombie yang berbeda.
    public class SearchLight : MonoBehaviour
    {
        static readonly List<SearchLight> all = new List<SearchLight>();
        public static void ResetStatics() { all.Clear(); }
        const float Reach = 28f;

        public Transform head; public float height; public int index;
        Light2D spot, cone; SpriteRenderer beam, pool, flare;
        Vector2 cur, vel; Enemy prey; float dwell, scanT, t;
        Vector2 Base => head.position;

        public static SearchLight Create(Transform parent, Transform head, float height, int index)
        {
            var s = new GameObject("SearchLight").AddComponent<SearchLight>(); s.transform.SetParent(parent, false); s.head = head; s.height = height; s.index = index; s.t = index * 5.3f;
            var col = new Color(0.90f, 0.95f, 1f);
            s.spot = LightKit.Make("SearchSpot", s.transform, Light2D.LightType.Point); s.spot.color = col; s.spot.pointLightOuterRadius = 3.5f; s.spot.pointLightInnerRadius = 1.1f; s.spot.falloffIntensity = 0.45f; s.spot.intensity = 1.35f;
            s.cone = LightKit.Make("SearchCone", s.transform, Light2D.LightType.Point); s.cone.color = col; s.cone.pointLightInnerRadius = 0.5f; s.cone.pointLightOuterAngle = 11f; s.cone.pointLightInnerAngle = 4f; s.cone.falloffIntensity = 0.35f; s.cone.intensity = 0.32f;
            s.pool = Art.MakeSprite("SearchPool", s.transform, Art.SoftGlow, Order.CharShadow - 1, Art.Additive); s.pool.color = new Color(0.85f, 0.93f, 1f, 0.20f);
            s.beam = Art.MakeSprite("SearchBeam", s.transform, SoldierArt.Beam(), Order.Tracer, Art.Additive); s.beam.color = new Color(0.82f, 0.91f, 1f, 0.30f);
            s.flare = Art.MakeSprite("SearchFlare", s.transform, Art.SoftGlow, Order.Tracer + 1, Art.Additive); s.flare.color = new Color(0.92f, 0.97f, 1f, 0.75f);
            s.cur = s.Idle(); return s;
        }
        void OnEnable() { all.Add(this); }
        void OnDisable() { all.Remove(this); }

        // sapuan pelan di depan gerbang, tiap menara dengan irama sendiri
        Vector2 Idle() => Base + new Vector2(14f + 6f * Mathf.Sin(t * 0.31f + index * 2f), 8.5f * Mathf.Sin(t * 0.43f + index * 1.3f) + 3f * Mathf.Sin(t * 0.17f));

        static bool Taken(Enemy e, SearchLight me) { foreach (var s in all) if (s != me && s.prey == e) return true; return false; }
        Enemy Pick()
        {
            Enemy best = null; float bs = 0f; Vector2 p = Base;
            foreach (var e in Enemy.Alive)
            {
                if (!e) continue; Vector2 d = (Vector2)e.transform.position - p; float len = d.magnitude; if (len > Reach || len < 3f || d.x < -4f) continue;
                float s = (e.Active ? 1f : 0.35f) * (1.4f - len / Reach) * Random.Range(0.3f, 1f); if (e == prey) s *= 0.3f; // yang sudah menyerbu & dekat didahulukan, tapi acak
                if (s <= bs || Taken(e, this) || Physics2D.Linecast(p, e.transform.position, Layers.WallMask)) continue;
                best = e; bs = s;
            }
            return best;
        }

        void LateUpdate()
        {
            if (!head) return; float dt = Time.deltaTime; t += dt; dwell -= dt; scanT -= dt;
            if (prey && (!prey.gameObject.activeInHierarchy || !Enemy.Alive.Contains(prey) || ((Vector2)prey.transform.position - Base).sqrMagnitude > (Reach + 3f) * (Reach + 3f))) { prey = null; dwell = 0f; }
            if (scanT <= 0f && (!prey || dwell <= 0f)) { scanT = 0.3f; prey = Pick(); if (prey) dwell = Random.Range(1.5f, 3f); }
            if (dt > 0f) cur = Vector2.SmoothDamp(cur, prey ? (Vector2)prey.transform.position : Idle(), ref vel, prey ? 0.3f : 0.8f, 34f, dt);
            var to = cur - Base; float len2 = Mathf.Max(0.5f, to.magnitude); var dir = to / len2; float yaw = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            head.rotation = Quaternion.Euler(0f, 0f, yaw);
            Vector3 a = (Vector3)(Base + dir * 0.28f) + Vector3.back * (height - 0.08f), b = cur; var d = b - a; float len = d.magnitude; d /= len;
            float hum = 1f + 0.03f * Mathf.Sin(t * 43f) + 0.04f * (Mathf.PerlinNoise(t * 1.7f, index * 9f) - 0.5f), wide = 2.6f + len2 * 0.07f;
            var f = CameraRig.I ? CameraRig.I.cam.transform.forward : Vector3.forward; var z = f - d * Vector3.Dot(f, d); z = z.sqrMagnitude > 1e-4f ? z.normalized : Vector3.Cross(d, Vector3.up).normalized; // sisi lebar batang menghadap kamera
            beam.transform.SetPositionAndRotation(a, Quaternion.LookRotation(z, Vector3.Cross(z, d))); beam.transform.localScale = new Vector3(len, wide, 1f); var bc = beam.color; bc.a = 0.30f * hum; beam.color = bc;
            flare.transform.SetPositionAndRotation(a, View.Upright); flare.transform.localScale = Vector3.one * (1.1f + 0.7f * Mathf.Clamp01(-dir.y)); // silau bila menghadap kamera
            pool.transform.SetPositionAndRotation(cur, Quaternion.Euler(0f, 0f, yaw)); pool.transform.localScale = new Vector3(wide * 1.5f, wide * 1.15f, 1f);
            spot.transform.position = cur; spot.intensity = 1.35f * hum; spot.pointLightOuterRadius = wide * 0.95f;
            cone.transform.position = Base + dir * 1.2f; cone.transform.rotation = Quaternion.Euler(0f, 0f, yaw - 90f); cone.pointLightOuterRadius = len2 + 1.5f;
        }
    }

    // Penembak yang berdiri tinggi (palka tank, lantai menara). Di tank: senapan serbu sendiri, berondongan pendek ke zombie
    // terdekat. Di menara: kedua tangan memegang senapan mesin, mengikuti arah larasnya.
    public class HighGunner : MonoBehaviour
    {
        SoldierRig rig; float h, yaw, scanT, cd, pauseT, reloadT, t; int burst = 6, shots; Enemy target; bool left;
        static readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        const float Range = 18f, Dmg = 11f;

        public static HighGunner Create(Transform parent, SoldierLook look, WeaponId gun, float height, bool hatch, bool grip)
        {
            var go = new GameObject("HighGunner " + look.name); go.transform.SetParent(parent, false);
            var g = go.AddComponent<HighGunner>(); g.h = height; g.t = Random.value * 9f;
            g.rig = SoldierRig.Create(go.transform, look, gun); g.rig.SoftTurn = true; Cop.Fill(go.transform);
            if (hatch) g.rig.HideLegs(); if (grip) { g.rig.HideGun(true); g.rig.motion.pose.gesture = SoldierPose.Gesture.Grip; }
            return g;
        }
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
        void Place(Vector2 p) { transform.position = new Vector3(p.x, p.y, -h); }
        void Pose(float dt, bool aim, float reload = -1f)
        {
            var d = Dir(yaw); if (left ? d.x > 0.3f : d.x < -0.3f) left = !left; rig.Face(left); rig.motion.aiming = aim;
            rig.talking = target && Mathf.Repeat(t, 4.6f) < 1.4f; rig.Tick(dt, (Vector2)transform.position + d * 7f, Vector2.zero, reload, 0f);
        }
        public void Kick() { rig.motion.Shot(); }
        // menara: berdiri di belakang senapan mesin
        public void Follow(float dt, Vector2 p, float gunYaw) { t += dt; yaw = gunYaw; Place(p - Dir(yaw) * 0.60f); Pose(dt, true); }

        // tank: membidik sendiri
        public void Fight(float dt, Vector2 p, float rest)
        {
            t += dt; Place(p); scanT -= dt; cd -= dt; pauseT -= dt; reloadT -= dt;
            if (scanT <= 0f) { scanT = 0.18f; target = Nearest(p); }
            if (target && !target.Active) target = null;
            float want = target ? Mathf.Atan2(target.transform.position.y - p.y, target.transform.position.x - p.x) * Mathf.Rad2Deg : rest + 48f * Mathf.Sin(t * 0.4f);
            yaw = Mathf.MoveTowardsAngle(yaw, want, (target ? 380f : 60f) * dt); Pose(dt, true, reloadT > 0f ? 1f - reloadT / 2.1f : -1f);
            if (dt <= 0f || !target || cd > 0f || pauseT > 0f || reloadT > 0f || Mathf.Abs(Mathf.DeltaAngle(yaw, want)) > 7f) return;
            Shoot(p); cd = 1f / 8f; if (--burst <= 0) { burst = Random.Range(4, 9); pauseT = Random.Range(0.25f, 0.6f); }
            if (++shots >= 30) { shots = 0; reloadT = 2.1f; AudioManager.I?.Play("sfx_reload_rifle", 0.3f, 0.05f, p); }
        }
        static Enemy Nearest(Vector2 p)
        {
            Enemy best = null; float bd = Range * Range;
            foreach (var e in Enemy.Alive) { if (!e || !e.Active) continue; float d = ((Vector2)e.transform.position - p).sqrMagnitude; if (d >= bd || Physics2D.Linecast(p, e.transform.position, Layers.WallMask)) continue; best = e; bd = d; }
            return best;
        }
        void Shoot(Vector2 p)
        {
            var dir = Dir(yaw + Random.Range(-3f, 3f)); rig.motion.Raise(); rig.Shoot(); Vector2 end = Trace(p, dir, Range + 2f, Dmg, 1, hits); var m = rig.Muzzle3;
            FX.I.Line3(m, new Vector3(end.x, end.y, -0.7f), new Color(1f, 0.82f, 0.5f), 1f / 16f, 0.05f); FX.I.LightFlash(p + dir, new Color(1f, 0.85f, 0.5f), 2.6f, 1.1f, 0.05f);
            FX.I.DropShell(m - (Vector3)dir * 0.5f, new Vector2(-dir.y, dir.x) * Random.Range(0.8f, 1.5f), 1); AudioManager.I?.Play("sfx_rifle_fire", 0.36f, 0.08f, p);
        }

        // peluru dari ketinggian: lewat di atas pagar & barikade, tertahan tembok, menembus `pierce` zombie. Pemain & sekutu aman.
        internal static Vector2 Trace(Vector2 p, Vector2 dir, float range, float dmg, int pierce, List<RaycastHit2D> buf)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true }; buf.Clear(); Physics2D.Raycast(p + dir * 0.5f, dir, filter, buf, range);
            buf.Sort((a, b) => a.distance.CompareTo(b.distance)); IDamageable last = null; int n = 0;
            foreach (var h in buf)
            {
                var d = h.collider.GetComponentInParent<IDamageable>(); if (d is Player) continue;
                if (d is Enemy || d is Boss) { if (d == last) continue; last = d; d.TakeDamage(new DamageInfo { amount = dmg, from = p, dir = dir, knock = 0.35f }); if (++n >= pierce) return h.point; continue; }
                if (h.collider.isTrigger) continue; FX.I.Dust(h.point - dir * 0.05f); return h.point;
            }
            return p + dir * range;
        }
    }
}
