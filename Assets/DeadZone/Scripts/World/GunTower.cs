using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Menara senapan mesin di pos militer Commander (zona pembantaian), mengapit gerbang karung pasir.
    // Menara kayu 4 kaki dengan tangga, lantai papan, dinding karung pasir, atap seng, dan senapan mesin berat
    // berpelindung baja yang berputar membidik. Diam (menyapu pelan dengan lampu sorot) sampai Commander bergabung,
    // lalu menembaki zombie yang menyerbu dari jalan tol dengan berondongan pendek (GunTower.Arm dari Level.Repopulate).
    public static partial class CampModel
    {
        static readonly Vector2[] Towers = { new Vector2(40.6f, 5.9f), new Vector2(40.4f, 16.4f) }; // (u, v) seperti benda lain
        // Commander Gazz berjaga di tengah gerbang, sedikit maju ke arah jalan tol
        // Commander Gazz memegang turret MG di depan gerbang: berdiri tepat di belakang pegangan senapan, di dalam karung pasir U
        public static Vector2 GatePost(Level lv) => O(lv) + Turret + new Vector2(-0.62f, 0f);
        static readonly Vector2 Turret = new Vector2(48.6f, 12f); // turret MG di depan gerbang, celah ~1,6 di kiri-kanannya
        const float DeckH = 3.2f;

        // ---- garis pertahanan yang dijebol zombie saat serbuan kiamat (Level.TollRush): karung pasir & kawat silet roboh
        // terdorong ke dalam pos, collider mati, dan petak peta jalur zombie dibuka supaya gerombolan menerobos lewat sana
        static readonly List<Transform[]> lineParts = new List<Transform[]>();
        static readonly int[] BreachOrder = { 1, 2, 0, 3 }; // segmen di samping gerbang jebol duluan
        static int breached;
        public static bool Breach(Level lv)
        {
            while (breached < BreachOrder.Length)
            {
                int i = BreachOrder[breached++];
                if (i >= lineParts.Count || !lineParts[i][0]) continue;
                var o = O(lv); var q = Lines[i];
                Unlock(lv, o + (Vector2)q, 3.7f, 0.5f, q.z); Unlock(lv, o + new Vector2(q.x + 3.4f, q.y), 4.2f, 0.5f, 90f);
                foreach (var t in lineParts[i])
                {
                    if (!t) continue;
                    foreach (var c in t.GetComponents<Collider2D>()) c.enabled = false;
                    t.gameObject.AddComponent<Topple>();
                }
                for (int k = 0; k < 6; k++) FX.I?.Dust(o + new Vector2(q.x + 1.5f + Random.Range(-1.5f, 2.5f), q.y - 1.9f + k * 0.75f));
                return true;
            }
            return false;
        }
        static void Unlock(Level lv, Vector2 at, float w, float h, float rot)
        {
            float a = rot * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a), R = Mathf.Sqrt(w * w + h * h) * 0.5f + 1f;
            for (int x = Mathf.FloorToInt(at.x - R); x <= at.x + R; x++)
                for (int y = Mathf.FloorToInt(at.y - R); y <= at.y + R; y++)
                {
                    var d = new Vector2(x + 0.5f, y + 0.5f) - at; float u = d.x * c + d.y * s, v = -d.x * s + d.y * c;
                    if (Mathf.Abs(u) > w * 0.5f + 0.3f || Mathf.Abs(v) > h * 0.5f + 0.3f || lv.At(x, y) != 'c') continue;
                    lv.grid[x, y] = '.'; lv.flow?.SetBlocked(x, y, false);
                }
        }

        static void LockTowers(Level lv)
        {
            var o = O(lv);
            foreach (var t in Towers) Lock(lv, o + t, 1.3f, 1.3f);
            Lock(lv, o + Turret + new Vector2(0.2f, 0f), 0.8f, 0.9f);
        }
        static void Lock(Level lv, Vector2 c, float rx, float ry)
        {
            for (int x = Mathf.FloorToInt(c.x - rx); x <= c.x + rx; x++)
                for (int y = Mathf.FloorToInt(c.y - ry); y <= c.y + ry; y++)
                { char q = lv.At(x, y); if (q == '.' || q == 'w' || q == 'q' || q == 'T') lv.grid[x, y] = 'c'; }
        }

        static void BuildTowers(Transform root, Vector2 o)
        {
            for (int i = 0; i < Towers.Length; i++)
            {
                var p = o + Towers[i];
                var t = Put(root, "GunTower", TowerMesh(), p); Solid(t, new Vector2(2.3f, 2.3f), Layers.Fence);
                var g = new GameObject("Gun").transform; g.SetParent(t, false);
                CarModel.Part(g, "model", TowerGun(), CarModel.Mat, Order.Wall + 2);
                CarModel.Part(g, "shadow", TowerGun(), CarModel.ShadowMat, Order.Blood + 1);
                // lampu sorot yang ikut arah laras
                var l = LightKit.Make("TowerBeam", g, Light2D.LightType.Point); l.transform.localPosition = new Vector3(0.6f, 0f, 0f); l.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                l.color = new Color(0.9f, 0.95f, 1f); l.pointLightOuterRadius = 17f; l.pointLightInnerRadius = 1.5f; l.pointLightOuterAngle = 34f; l.pointLightInnerAngle = 14f; l.falloffIntensity = 0.55f; l.intensity = 0.75f; l.shadowsEnabled = true; l.shadowIntensity = 0.7f;
                var beacon = Glow(root, "TowerBeacon", p + new Vector2(-0.9f, 0.9f), new Color(1f, 0.15f, 0.1f), 2.2f, 0.7f);
                var gt = t.gameObject.AddComponent<GunTower>(); gt.gun = g; gt.beacon = beacon; gt.idleYaw = i == 0 ? -12f : 12f;
            }
            // turret di depan gerbang (di depan tanggul Commander): senapan mesin berat di atas tripod, karung pasir berbentuk U
            {
                var p = o + Turret;
                var t = Put(root, "GateTurret", TurretBase(), p); Solid(t, new Vector2(0.4f, 2.3f), Layers.Fence, new Vector2(0.95f, 0f)); // dinding depan
                foreach (int s in new[] { -1, 1 }) { var sc = t.gameObject.AddComponent<BoxCollider2D>(); sc.size = new Vector2(1.2f, 0.4f); sc.offset = new Vector2(0.25f, s * 1.08f); } // dinding samping; bagian dalam kosong untuk Commander
                var g = new GameObject("Gun").transform; g.SetParent(t, false);
                CarModel.Part(g, "model", GateGun(), CarModel.Mat, Order.Wall + 2);
                CarModel.Part(g, "shadow", GateGun(), CarModel.ShadowMat, Order.Blood + 1);
                var l = LightKit.Make("TurretBeam", g, Light2D.LightType.Point); l.transform.localPosition = new Vector3(0.6f, 0f, 0f); l.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                l.color = new Color(0.9f, 0.95f, 1f); l.pointLightOuterRadius = 13f; l.pointLightInnerRadius = 1.2f; l.pointLightOuterAngle = 30f; l.pointLightInnerAngle = 12f; l.falloffIntensity = 0.6f; l.intensity = 0.6f; l.shadowsEnabled = true; l.shadowIntensity = 0.7f;
                var gt = t.gameObject.AddComponent<GunTower>(); gt.gun = g; gt.idleYaw = 0f; gt.muzzleH = GateGunH + 0.01f; gt.preRecruit = true; // menembak sebelum Commander direkrut, diam sesudahnya
            }
        }

        const float GateGunH = 1.08f;
        static Mesh TurretBase() => Get("GateTurret", b =>
        {
            var rnd = new System.Random(9);
            // dinding karung pasir: depan (timur) dan dua sisi, 3 lapis
            for (int r = 0; r < 3; r++)
            {
                float z = 0.12f + r * 0.22f;
                for (int k = 0; k < 5; k++) { float t = -0.92f + k * 0.46f + (r % 2) * 0.2f; if (t > 1.0f) continue; float j = (float)rnd.NextDouble() * 0.04f; CarModel.Box(b, P(0.95f, t, z), new Vector3(0.3f, 0.44f + j, 0.22f), Mul(Sack, 0.86f + j * 3f), 0f, 0.82f); }
                foreach (int s in new[] { -1, 1 })
                    for (int k = 0; k < 3; k++) { float t = -0.3f + k * 0.46f + (r % 2) * 0.15f; if (t > 0.8f) continue; float j = (float)rnd.NextDouble() * 0.04f; CarModel.Box(b, P(t, s * 1.08f, z), new Vector3(0.44f + j, 0.3f, 0.22f), Mul(Sack, 0.86f + j * 3f), 0f, 0.82f); }
            }
            // tripod
            for (int i = 0; i < 3; i++) { float a = (i * 120f + 60f) * Mathf.Deg2Rad; Tube(b, P(0f, 0f, GateGunH - 0.3f), P(Mathf.Cos(a) * 0.55f, Mathf.Sin(a) * 0.55f, 0f), 0.035f, Steel, 6); }
            // kotak amunisi & selongsong berserakan
            CarModel.Box(b, P(-0.35f, -0.65f, 0.11f), new Vector3(0.4f, 0.22f, 0.22f), Crate); CarModel.Box(b, P(-0.35f, 0.62f, 0.11f), new Vector3(0.4f, 0.22f, 0.22f), G(78, 88, 52));
            for (int i = 0; i < 9; i++) CarModel.Box(b, P(-0.2f + (float)rnd.NextDouble() * 0.7f, -0.5f + (float)rnd.NextDouble(), 0.02f), i % 2 == 0 ? new Vector3(0.07f, 0.03f, 0.03f) : new Vector3(0.03f, 0.07f, 0.03f), G(176, 140, 64, 0.2f));
        });
        static Mesh GateGun() => GunMesh("GateGun", GateGunH - 0.3f, GateGunH);

        static Mesh TowerMesh() => Get("GunTower", b =>
        {
            Color Plank = G(104, 76, 50), PlankD = G(70, 52, 36);
            // kaki: sedikit melebar ke bawah, palang silang tiap sisi, cincin tengah
            var c = new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(-1, -1), new Vector2(1, -1) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = c[i], n = c[(i + 1) % 4];
                Tube(b, P(a.x * 1.08f, a.y * 1.08f, 0f), P(a.x * 0.9f, a.y * 0.9f, DeckH), 0.1f, Plank, 8);
                CarModel.Box(b, P(a.x * 1.08f, a.y * 1.08f, 0.1f), new Vector3(0.36f, 0.36f, 0.2f), G(120, 116, 108)); // alas beton
                Tube(b, P(a.x * 1.06f, a.y * 1.06f, 0.3f), P(n.x * 0.93f, n.y * 0.93f, DeckH - 0.25f), 0.05f, PlankD, 6);
                Tube(b, P(n.x * 1.06f, n.y * 1.06f, 0.3f), P(a.x * 0.93f, a.y * 0.93f, DeckH - 0.25f), 0.05f, PlankD, 6);
                Tube(b, P(a.x * 1.0f, a.y * 1.0f, 1.55f), P(n.x * 1.0f, n.y * 1.0f, 1.55f), 0.05f, PlankD, 6);
            }
            // lantai papan
            for (int i = 0; i < 9; i++) CarModel.Box(b, P(-1.08f + i * 0.27f, 0, DeckH + 0.05f), new Vector3(0.25f, 2.3f, 0.1f), i % 3 == 1 ? PlankD : Plank);
            CarModel.Box(b, P(0, 0, DeckH - 0.06f), new Vector3(2.2f, 2.2f, 0.12f), PlankD);
            // dinding karung pasir setinggi pinggang (sisi barat terbuka untuk tangga)
            var rnd = new System.Random(5);
            for (int s = 0; s < 3; s++)
                for (int r = 0; r < 3; r++)
                    for (int k = 0; k < 5; k++)
                    {
                        float t = -0.92f + k * 0.46f + (r % 2) * 0.2f; if (t > 1f) continue; float z = DeckH + 0.2f + r * 0.24f, j = (float)rnd.NextDouble() * 0.04f;
                        Vector3 at = s == 0 ? P(1.02f, t, z) : s == 1 ? P(t, 1.02f, z) : P(t, -1.02f, z);
                        var size = s == 0 ? new Vector3(0.3f, 0.44f + j, 0.24f) : new Vector3(0.44f + j, 0.3f, 0.24f);
                        CarModel.Box(b, at, size, Mul(Sack, 0.88f + j * 3f), 0f, 0.82f);
                    }
            // tiang atap & atap seng bergelombang yang sedikit miring
            foreach (var a in c) Tube(b, P(a.x * 0.95f, a.y * 0.95f, DeckH), P(a.x * 0.95f, a.y * 0.95f, DeckH + 2.35f), 0.06f, PlankD, 6);
            Sheet(b, (u, v) => P(Mathf.Lerp(-1.35f, 1.35f, u), Mathf.Lerp(-1.35f, 1.35f, v), DeckH + 2.45f - 0.22f * u + 0.035f * Mathf.Sin(v * 44f)), 10, 26, Galv, 61, 0.5f);
            // tangga di sisi barat
            foreach (int s in new[] { -1, 1 }) Tube(b, P(-1.55f, s * 0.28f, 0f), P(-1.02f, s * 0.28f, DeckH + 0.6f), 0.04f, PlankD, 6);
            for (int i = 1; i < 11; i++) { float k = i / 11f; Tube(b, P(Mathf.Lerp(-1.55f, -1.02f, k * 1.16f), -0.28f, k * (DeckH + 0.6f)), P(Mathf.Lerp(-1.55f, -1.02f, k * 1.16f), 0.28f, k * (DeckH + 0.6f)), 0.03f, Plank, 5); }
            // papan tanda & kotak amunisi di lantai
            CarModel.Box(b, P(-0.5f, -0.6f, DeckH + 0.2f), new Vector3(0.4f, 0.22f, 0.2f), Crate); CarModel.Box(b, P(-0.5f, -0.3f, DeckH + 0.2f), new Vector3(0.4f, 0.22f, 0.2f), Crate);
            CarModel.Text(b, "MG 05", P(0, -1.2f, DeckH + 0.55f), Vector3.right, Vector3.back, 0.03f, White);
        });

        // senapan mesin berat di atas tiang putar; menghadap +x, titik putar di tengah menara
        static Mesh TowerGun() => GunMesh("TowerGun", DeckH + 0.1f, DeckH + 1.22f);
        static Mesh GunMesh(string key, float post, float h) => Get(key, b =>
        {
            Color Gun = G(36, 38, 40, 0.35f), GunD = G(22, 23, 25, 0.5f);
            Tube(b, P(0, 0, post), P(0, 0, h - 0.12f), 0.07f, Steel, 8);                                 // tiang putar
            CarModel.Box(b, P(0.02f, 0, h - 0.08f), new Vector3(0.36f, 0.24f, 0.08f), Steel);             // dudukan
            CarModel.Box(b, P(0.12f, 0, h), new Vector3(0.62f, 0.18f, 0.2f), Gun);                       // badan senapan
            CarModel.Box(b, P(0.14f, 0, h + 0.12f), new Vector3(0.5f, 0.14f, 0.05f), GunD);              // tutup atas
            Tube(b, P(0.43f, 0, h + 0.01f), P(1.2f, 0, h + 0.01f), 0.055f, GunD, 10);                    // selubung laras berlubang
            for (int i = 0; i < 6; i++) Tube(b, P(0.5f + i * 0.12f, 0, h + 0.01f), P(0.54f + i * 0.12f, 0, h + 0.01f), 0.062f, Gun, 10);
            Tube(b, P(1.2f, 0, h + 0.01f), P(1.58f, 0, h + 0.01f), 0.028f, GunD, 8);                     // laras
            Tube(b, P(1.58f, 0, h + 0.01f), P(1.68f, 0, h + 0.01f), 0.042f, Gun, 8);                     // peredam nyala
            foreach (int s in new[] { -1, 1 }) Tube(b, P(-0.19f, s * 0.07f, h - 0.02f), P(-0.32f, s * 0.11f, h - 0.04f), 0.03f, GunD, 6); // pegangan sekop
            CarModel.Box(b, P(0.08f, 0.2f, h - 0.04f), new Vector3(0.3f, 0.16f, 0.2f), G(78, 88, 52));   // kotak sabuk peluru
            for (int i = 0; i < 5; i++) CarModel.Box(b, P(0.0f + i * 0.045f, 0.11f, h + 0.06f - i * 0.01f), new Vector3(0.03f, 0.05f, 0.05f), G(176, 140, 64, 0.2f)); // sabuk
            // pelindung baja dengan celah bidik
            CarModel.Box(b, P(0.5f, 0.24f, h + 0.02f), new Vector3(0.05f, 0.42f, 0.56f), G(76, 84, 56));
            CarModel.Box(b, P(0.5f, -0.24f, h + 0.02f), new Vector3(0.05f, 0.42f, 0.56f), G(76, 84, 56));
            CarModel.Box(b, P(0.5f, 0, h - 0.17f), new Vector3(0.05f, 0.1f, 0.18f), G(76, 84, 56));
            CarModel.Box(b, P(0.5f, 0, h + 0.24f), new Vector3(0.05f, 0.1f, 0.12f), G(76, 84, 56));
        });
    }

    // karung pasir / kawat silet yang dijebol: rebah, gepeng, dan terdorong ke dalam pos
    public class Topple : MonoBehaviour
    {
        float t, side; Vector3 s0, p0; Quaternion r0;
        void Start() { s0 = transform.localScale; p0 = transform.position; r0 = transform.rotation; side = Random.value < 0.5f ? -1f : 1f; }
        void Update()
        {
            t += Time.deltaTime; float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
            transform.localScale = new Vector3(s0.x, s0.y, s0.z * Mathf.Lerp(1f, 0.3f, k));
            transform.position = p0 + new Vector3(-0.8f * k, 0f, 0f);
            transform.rotation = r0 * Quaternion.Euler(0f, 0f, side * 14f * k);
            if (t > 0.45f) enabled = false;
        }
    }

    public class GunTower : MonoBehaviour
    {
        public static readonly List<GunTower> All = new List<GunTower>();
        public static void ResetStatics() { All.Clear(); Manned = null; }
        // Commander bergabung: semua menara mulai menembak
        public static void Arm() { foreach (var t in All) if (t && !t.preRecruit) t.armed = true; }
        // turret gerbang yang dipegang Commander (null bila tidak ada)
        public static GunTower Manned;
        public float Yaw => yaw; public bool HasTarget => target;

        public Transform gun; public Light2D beacon; public float idleYaw, muzzleH = 4.43f;
        const float Range = 25f, Rate = 9.5f, Dmg = 30f;
        public bool preRecruit; // turret gerbang: hanya menembak selama Commander memegangnya (sebelum direkrut); sesudahnya diam & tidak bergerak
        bool armed; float yaw, recoil, scanT, cd, pauseT, sweep; int burst = 10; Enemy target;
        readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();

        Light2D beam;
        void Start() { if (preRecruit) { Manned = this; beam = gun ? gun.GetComponentInChildren<Light2D>() : null; } }
        void OnEnable() { if (!All.Contains(this)) All.Add(this); yaw = idleYaw; sweep = Random.value * 10f; }
        void OnDestroy() { All.Remove(this); if (Manned == this) Manned = null; }

        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        void Update()
        {
            if (!gun || Game.I == null || Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime; Vector2 p = transform.position;
            if (preRecruit)
            {
                armed = Survivor.CommanderManning; if (beam) beam.enabled = armed;
                if (!armed) { target = null; return; } // tanpa Commander: senapan diam di arah terakhir, tidak menembak
            }
            if (beacon) beacon.intensity = Mathf.Repeat(Time.time + idleYaw, 1.2f) < 0.15f ? 1.4f : 0.15f; // lampu suar berkedip
            scanT -= dt;
            if (armed && scanT <= 0f) { scanT = 0.2f; target = Pick(p); }
            if (target && !target.Active) target = null;
            float want = target ? Mathf.Atan2(target.transform.position.y - p.y, target.transform.position.x - p.x) * Mathf.Rad2Deg
                                : idleYaw + Mathf.Sin((sweep += dt) * 0.45f) * 38f;
            yaw = Mathf.MoveTowardsAngle(yaw, want, (target ? 150f : 22f) * dt);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 1.4f);
            gun.rotation = Quaternion.Euler(0, 0, yaw);
            gun.position = (Vector3)(p - Dir(yaw) * recoil);
            cd -= dt; pauseT -= dt;
            if (target && pauseT <= 0f && cd <= 0f && Mathf.Abs(Mathf.DeltaAngle(yaw, want)) < 5f)
            {
                Fire(p); cd = 1f / Rate;
                if (--burst <= 0) { burst = Random.Range(8, 15); pauseT = Random.Range(0.3f, 0.65f); } // berondongan pendek, laras didinginkan
            }
        }

        // zombie aktif terdekat di depan menara (sisi jalan tol) yang tidak terhalang tembok
        Enemy Pick(Vector2 p)
        {
            Enemy best = null; float bd = Range * Range;
            foreach (var e in Enemy.Alive)
            {
                if (!e || !e.Active) continue;
                Vector2 q = e.transform.position; if (q.x < p.x - 2f) continue;
                float d = (q - p).sqrMagnitude; if (d >= bd) continue;
                if (Physics2D.Linecast(p, q, Layers.WallMask)) continue;
                best = e; bd = d;
            }
            return best;
        }

        void Fire(Vector2 p)
        {
            var dir = Dir(yaw + Random.Range(-1.8f, 1.8f));
            Vector2 tip = p + dir * 1.68f; var mz = new Vector3(tip.x, tip.y, -muzzleH);
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true };
            hits.Clear(); Physics2D.Raycast(p + dir * 1.3f, dir, filter, hits, Range + 4f);
            hits.Sort((a, b) => a.distance.CompareTo(b.distance));
            Vector2 end = p + dir * (Range + 5f); int pierced = 0; var done = new HashSet<IDamageable>();
            foreach (var h in hits)
            {
                var dmg = h.collider.GetComponentInParent<IDamageable>();
                if (dmg is Player) continue;
                if (dmg is Enemy || dmg is Boss)
                {
                    if (!done.Add(dmg)) continue;
                    dmg.TakeDamage(new DamageInfo { amount = Dmg, from = p, dir = dir, knock = 0.6f });
                    if (++pierced >= 2) { end = h.point; break; }
                    continue;
                }
                if (h.collider.isTrigger) continue;
                end = h.point; FX.I.Dust(h.point - dir * 0.05f); break;
            }
            FX.I.Line3(mz, new Vector3(end.x, end.y, -0.7f), new Color(1f, 0.8f, 0.45f), 1.3f / 16f, 0.05f);
            FX.I.LightFlash(tip, new Color(1f, 0.82f, 0.5f), 3.4f, 1.4f, 0.05f);
            if (Random.value < 0.35f) FX.I.Puff3(mz, 0.35f, new Color(0.72f, 0.72f, 0.72f, 0.3f));
            var side = new Vector2(-dir.y, dir.x);
            FX.I.DropShell(new Vector3(p.x, p.y, -muzzleH + 0.05f), side * Random.Range(1.2f, 2f) - dir * 0.4f, 1);
            AudioManager.I.Play("sfx_m60_fire", 0.38f, 0.06f, tip, 0.9f);
            recoil = 0.06f;
        }
    }
}
