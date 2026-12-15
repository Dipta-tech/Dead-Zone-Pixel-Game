using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Dua tank tempur di tengah pos militer (mesh: CampHD.cs). Kubah berputar mengikuti sasaran, meriam utama menembakkan peluru
    // ledak ke gerombolan terpadat, senapan mesin di atap kubah menyapu zombie terdekat, dan seorang prajurit di palka menembak
    // dengan senapan serbunya. Meriam & senapan mesin aktif setelah Commander bergabung; ledakannya tidak melukai pemain & sekutu.
    public static partial class CampModel
    {
        static readonly Vector3[] Tanks = { new Vector3(33.6f, 20.7f, -3f), new Vector3(31.2f, 25.4f, 5f) }; // (u, v, arah)
        internal const float RoofGunH = 2.22f;

        static void BuildTanks(Transform root, Vector2 o)
        {
            for (int i = 0; i < Tanks.Length; i++)
            {
                var t = Put(root, "BattleTank", TankHull(i), o + (Vector2)Tanks[i], Tanks[i].z); Solid(t, new Vector2(TankL, TankW), Layers.Fence);
                ShadowKit.Rect(t, new Rect(t.position.x - 2.8f, t.position.y - 1.3f, 5.6f, 2.6f));
                Transform Piece(Transform parent, string n, Mesh me, int order) { var g = new GameObject(n).transform; g.SetParent(parent, false); CarModel.Part(g, "model", me, CarModel.Mat, order); CarModel.Part(g, "shadow", me, CarModel.ShadowMat, Order.Blood + 1); return g; }
                var tur = Piece(t, "Turret", TankTurret(i), Order.Wall + 2); tur.localPosition = TurretAt; var gun = Piece(tur, "Gun", TankGun(), Order.Wall + 2);
                // senapan mesin atap: memakai mesh senapan menara, diperkecil
                const float K = 0.62f; var mg = Piece(tur, "RoofGun", GunMesh("TankRoofGun", 1.84f / K, RoofGunH / K), Order.Wall + 3); mg.localPosition = RoofGunAt; mg.localScale = Vector3.one * K;
                var l = LightKit.Make("TankLamp", t, Light2D.LightType.Point); l.transform.localPosition = new Vector3(2.7f, 0f, 0f); l.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                l.color = new Color(1f, 0.95f, 0.82f); l.pointLightOuterRadius = 8f; l.pointLightInnerRadius = 0.8f; l.pointLightOuterAngle = 70f; l.pointLightInnerAngle = 30f; l.falloffIntensity = 0.6f; l.intensity = 0.7f;
                Glow(root, "TankGlow", (Vector2)t.position + new Vector2(0f, -0.6f), new Color(1f, 0.86f, 0.62f), 5f, 0.45f);
                var b = t.gameObject.AddComponent<BattleTank>(); b.turret = tur; b.gun = gun; b.roofGun = mg; b.index = i;
                b.gunner = HighGunner.Create(root, SoldierLook.Soldiers[i == 0 ? 8 : 6], i == 0 ? WeaponId.Scar : WeaponId.Rifle, HatchH - 0.80f, true, false);
            }
        }
    }

    public class BattleTank : MonoBehaviour
    {
        static readonly List<BattleTank> all = new List<BattleTank>();
        public static void ResetStatics() { all.Clear(); }
        public static void Arm() { foreach (var t in all) if (t) t.armed = true; }

        public Transform turret, gun, roofGun; public HighGunner gunner; public int index;
        const float Range = 36f, Near = 9f, MgRange = 24f, Blast = 2.9f, ShellSpeed = 62f;
        bool armed, hasAim; float yaw, mgYaw, loadT, recoil, rock, scanT, cd, pauseT, puffT, t; int burst = 10; Vector2 aim; Enemy mgTarget;
        Transform model;
        struct Shell { public Vector2 a, b; public float t, len; }
        readonly List<Shell> shells = new List<Shell>();
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();

        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
        void Start() { all.Add(this); yaw = mgYaw = transform.eulerAngles.z; loadT = 1.2f + index * 1.9f; t = index * 4f; model = transform.Find("model"); }
        void OnDestroy() { all.Remove(this); }

        void Update()
        {
            if (!turret || Game.I == null) return;
            float dt = Time.deltaTime; t += dt; bool play = Game.I.State == GameState.Playing;
            Vector2 p = turret.position; float rest = transform.eulerAngles.z;
            if (play)
            {
                FlyShells(dt); scanT -= dt; loadT -= dt; cd -= dt; pauseT -= dt;
                if (armed && scanT <= 0f) { scanT = 0.35f; hasAim = Cluster(p, out aim); mgTarget = Closest(p); }
            }
            // kubah berat: berputar pelan & mantap ke gerombolan; tanpa sasaran menyapu sedikit
            float want = hasAim ? Mathf.Atan2(aim.y - p.y, aim.x - p.x) * Mathf.Rad2Deg : rest + 13f * Mathf.Sin(t * 0.22f);
            yaw = Mathf.MoveTowardsAngle(yaw, want, (hasAim ? 34f : 7f) * dt); recoil = Mathf.MoveTowards(recoil, 0f, dt * 0.75f); rock *= Mathf.Exp(-5f * dt);
            turret.rotation = Quaternion.Euler(0f, 0f, yaw); gun.localPosition = new Vector3(-recoil, 0f, 0f);
            if (model) model.localPosition = -(Vector3)Dir(yaw - rest) * (0.10f * rock) + (armed ? Vector3.forward * (0.006f * Mathf.Sin(t * 61f)) : Vector3.zero); // tersentak saat menembak, bergetar saat mesin hidup
            if (armed)
            {
                puffT -= dt;
                if (puffT <= 0f) { puffT = Random.Range(0.35f, 0.7f); var ex = (Vector2)transform.position - Dir(rest) * 3.3f; FX.I?.Puff3(new Vector3(ex.x, ex.y + Random.Range(-0.6f, 0.6f), -1.0f), Random.Range(0.5f, 0.9f), new Color(0.24f, 0.23f, 0.22f, 0.34f)); }
            }
            if (play && armed && hasAim && loadT <= 0f && Mathf.Abs(Mathf.DeltaAngle(yaw, want)) < 2.5f) Cannon(p);

            // senapan mesin atap
            if (mgTarget && !mgTarget.Active) mgTarget = null;
            Vector2 mp = turret.TransformPoint(CampModel.RoofGunAt); float mw = mgTarget ? Mathf.Atan2(mgTarget.transform.position.y - mp.y, mgTarget.transform.position.x - mp.x) * Mathf.Rad2Deg : yaw + 20f * Mathf.Sin(t * 0.5f);
            mgYaw = Mathf.MoveTowardsAngle(mgYaw, mw, (mgTarget ? 190f : 30f) * dt); roofGun.rotation = Quaternion.Euler(0f, 0f, mgYaw);
            if (play && mgTarget && cd <= 0f && pauseT <= 0f && Mathf.Abs(Mathf.DeltaAngle(mgYaw, mw)) < 5f)
            {
                Burst(mp); cd = 0.1f;
                if (--burst <= 0) { burst = Random.Range(8, 16); pauseT = Random.Range(0.35f, 0.8f); }
            }
            // prajurit di palka
            if (gunner) gunner.Fight(play ? dt : 0f, turret.TransformPoint(CampModel.HatchAt), rest);
        }

        // titik gerombolan terpadat: coba beberapa zombie acak, hitung tetangganya; tidak dekat pemain
        bool Cluster(Vector2 p, out Vector2 at)
        {
            at = default; var L = Enemy.Alive; int n = L.Count; if (n == 0) return false;
            float best = 0f; Vector2 pl = Player.I ? (Vector2)Player.I.transform.position : p, old = aim;
            for (int k = 0; k < 14; k++)
            {
                var e = L[Random.Range(0, n)]; if (!e || !e.Active) continue;
                Vector2 q = e.transform.position; float d = (q - p).magnitude; if (d < Near || d > Range || q.x < p.x - 6f || (q - pl).sqrMagnitude < 5f * 5f) continue;
                float c = 0f; foreach (var o in L) if (o && o.Active && ((Vector2)o.transform.position - q).sqrMagnitude < Blast * Blast) c += 1f;
                c *= 1.2f - 0.6f * d / Range; if (hasAim && (q - old).sqrMagnitude < 9f) c *= 1.5f; // tidak gonta-ganti sasaran
                if (c > best) { best = c; at = q; }
            }
            return best > 0f;
        }
        static Enemy Closest(Vector2 p)
        {
            Enemy b = null; float bd = MgRange * MgRange;
            foreach (var e in Enemy.Alive) { if (!e || !e.Active) continue; float d = ((Vector2)e.transform.position - p).sqrMagnitude; if (d >= bd || Physics2D.Linecast(p, e.transform.position, Layers.WallMask)) continue; b = e; bd = d; }
            return b;
        }

        void Cannon(Vector2 p)
        {
            var dir = Dir(yaw); Vector2 tip = p + dir * CampModel.TankMuzzle, end = aim; var w = Physics2D.Linecast(tip, end, Layers.WallMask); if (w.collider) end = w.point - dir * 0.2f; // bangkai mobil menahan peluru
            if (Player.I && (end - (Vector2)Player.I.transform.position).sqrMagnitude < 4f * 4f) { loadT = 0.5f; return; }
            loadT = Random.Range(3.6f, 4.8f); recoil = 0.42f; rock = 1f; shells.Add(new Shell { a = tip, b = end, len = (end - tip).magnitude });
            var m = new Vector3(tip.x, tip.y, -CampModel.GunH); var side = new Vector2(-dir.y, dir.x);
            FX.I.LightFlash(tip, new Color(1f, 0.72f, 0.36f), 9f, 2.4f, 0.12f); FX.I.Anim("glow", tip, 0, 9f, Order.Fx + 1, Art.Additive, 3.6f, new Color(1f, 0.7f, 0.32f, 0.9f)).transform.position = m;
            for (int i = 0; i < 7; i++) FX.I.Puff3(m + (Vector3)(dir * (0.15f + i * 0.28f) + Random.insideUnitCircle * 0.12f), 0.7f + i * 0.16f, new Color(0.72f, 0.66f, 0.58f, 0.55f)); // asap memancar dari moncong
            foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) FX.I.Puff3(m + (Vector3)(side * (s * (0.3f + i * 0.32f)) - dir * 0.15f), 0.7f, new Color(0.7f, 0.64f, 0.56f, 0.45f)); // semburan rem moncong
            for (int i = 0; i < 10; i++) { var q = Dir(i * 36f); FX.I.Smoke((Vector2)transform.position + new Vector2(q.x * 3f, q.y * 1.8f), 1.5f, new Color(0.58f, 0.53f, 0.46f, 0.4f), 11f, q * 2.4f, 3f); } // debu terangkat di sekeliling tank
            AudioManager.I.Play("sfx_explosion_1", 0.95f, 0.06f, tip); AudioManager.I.Play("sfx_tank_slam", 0.8f, 0.06f, tip); Shake(tip, 0.16f, 0.22f);
        }
        static void Shake(Vector2 at, float amp, float time) { if (!Player.I) return; float d = Vector2.Distance(at, Player.I.transform.position); if (d < 26f) CameraRig.I?.Shake(amp * (1f - d / 30f), time); }

        void FlyShells(float dt)
        {
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                var s = shells[i]; float k0 = Mathf.Clamp01(s.t * ShellSpeed / Mathf.Max(0.1f, s.len)); s.t += dt; float k1 = Mathf.Clamp01(s.t * ShellSpeed / Mathf.Max(0.1f, s.len));
                Vector3 At(float k) { var q = Vector2.Lerp(s.a, s.b, k); return new Vector3(q.x, q.y, -Mathf.Lerp(CampModel.GunH, 0.3f, k * k)); }
                FX.I.Line3(At(Mathf.Max(0f, k0 - 0.06f)), At(k1), new Color(1f, 0.74f, 0.36f), 3.4f / 16f, 0.07f);
                if (k1 < 1f) { shells[i] = s; continue; }
                shells.RemoveAt(i); Boom(s.b);
            }
        }
        static void Boom(Vector2 at)
        {
            FX.I.ExplosionFx(at); AudioManager.I.Play("sfx_explosion_2", 0.85f, 0.08f, at); Shake(at, 0.2f, 0.25f);
            var L = Enemy.Alive;
            for (int i = L.Count - 1; i >= 0; i--) // dari belakang: yang mati langsung keluar dari daftar
            {
                if (i >= L.Count) continue; var e = L[i]; if (!e || !e.Active) continue;
                var d = (Vector2)e.transform.position - at; float r = d.magnitude; if (r > Blast) continue;
                e.TakeDamage(new DamageInfo { amount = Mathf.Lerp(150f, 45f, r / Blast), from = at, dir = r > 0.01f ? d / r : Random.insideUnitCircle.normalized, knock = 1.3f, explosion = true });
            }
        }

        void Burst(Vector2 p)
        {
            var dir = Dir(mgYaw + Random.Range(-2.2f, 2.2f)); Vector2 tip = p + dir * 1.04f, end = HighGunner.Trace(p, dir, MgRange + 3f, 15f, 2, hits);
            FX.I.Line3(new Vector3(tip.x, tip.y, -CampModel.RoofGunH), new Vector3(end.x, end.y, -0.7f), new Color(1f, 0.66f, 0.34f), 1.2f / 16f, 0.05f); FX.I.LightFlash(tip, new Color(1f, 0.8f, 0.46f), 3f, 1.2f, 0.05f);
            if (Random.value < 0.5f) FX.I.DropShell(new Vector3(p.x, p.y, -CampModel.RoofGunH), new Vector2(-dir.y, dir.x) * Random.Range(1f, 1.8f), 1);
            AudioManager.I.Play("sfx_m60_fire", 0.3f, 0.08f, tip, 1.1f);
        }
    }
}
