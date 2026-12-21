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
                if (!e) continue; Vector2 d = e.At - p; float len = d.magnitude; if (len > Reach || len < 3f || d.x < -4f) continue;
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

    // Penembak yang berdiri tinggi (palka tank, lantai menara), memegang senapan mesin berat dengan kedua telapak menempel di
    // pegangannya. Di tank: berdiri di dalam lubang palka, pinggang ke bawah tertutup bibir palka, memutar senapan di cincinnya,
    // berondongan panjang ke zombie terdekat, dan menunduk saat meriam meledak. Di menara: melangkah mengitari dudukan senapan
    // mengikuti larasnya. Keduanya mengganti sabuk peluru saat habis.
    public class HighGunner : MonoBehaviour
    {
        SoldierRig rig; float h, sink, yaw, yawV, scanT, cd, pauseT, beltT, aimedT, duckT, duck, recoil, fireT, hip, t; int burst = 12, shots; Enemy target; bool left, placed;
        Vector2 posS, posV, velS;
        static readonly List<RaycastHit2D> hits = new List<RaycastHit2D>();
        const float Range = 26f, Dmg = 26f, Rate = 9.5f, BeltTime = 2.5f; const int Belt = 130;
        public float Yaw => yaw;

        public static HighGunner Create(Transform parent, SoldierLook look, WeaponId gun, float height)
        {
            var go = new GameObject("HighGunner " + look.name); go.transform.SetParent(parent, false);
            var g = go.AddComponent<HighGunner>(); g.h = height; g.t = Random.value * 9f;
            g.rig = SoldierRig.Create(go.transform, look, gun); g.rig.SoftTurn = true; Cop.Fill(go.transform);
            g.hip = (look.h - look.hipY) / look.ppu; g.rig.HideGun(true); g.rig.motion.pose.gesture = SoldierPose.Gesture.Grip;
            var glow = go.transform.Find("NpcGlow"); if (glow) { glow.localPosition = new Vector3(0f, -height * 1.48f, 0f); var l = glow.GetComponent<Light2D>(); l.pointLightOuterRadius = 1.2f; l.intensity = 0.5f; } // cahaya gambar tokoh diambil di titik tanah di balik badannya (Art.LitStand)
            return g;
        }
        // Masuk ke dalam palka tank: badan diturunkan (dada ke atas yang menyembul) dan semua yang lebih rendah dari bibir cincin
        // palka (rimH) tidak digambar, jadi tidak lagi tampak berdiri di atas kubah. Kaki tidak perlu digambar sama sekali.
        static Material hatchMat; static float hatchH;
        public void Sink(float rimH, float depth)
        {
            if (!hatchMat || !Mathf.Approximately(hatchH, rimH)) { hatchMat = new Material(Art.LitStand) { name = "DZSpriteStandHatch" }; hatchMat.SetFloat("_ClipH", rimH); hatchH = rimH; }
            rig.UseMaterial(hatchMat); rig.HideLegs(); sink = depth;
        }
        static Vector2 Dir(float a) => new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
        static float Sm(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3f - 2f * v); }
        void Place(Vector2 p, float height) { transform.position = new Vector3(p.x, p.y, -height); }
        void Turn() { var d = Dir(yaw); if (left ? d.x > 0.3f : d.x < -0.3f) left = !left; rig.Face(left); } // histeresis: tidak bolak-balik saat laras lewat atas/bawah
        // kepala: menatap sasaran sedikit ke bawah; tanpa sasaran menengok pelan ke sekeliling
        void Look(bool busy, float dt) { float want = busy ? -3f : 5f * Mathf.Sin(t * 0.63f) + 2.5f * Mathf.Sin(t * 1.37f + 1f); var p = rig.motion.pose; p.glance = Mathf.Lerp(p.glance, want, 1f - Mathf.Exp(-5f * dt)); }
        public void Kick() { rig.motion.Shot(); }

        // menara: gun = senapan mesin (pegangan di x -0,3, y +-0,11), belt01 = 0..1 sedang mengganti sabuk peluru, negatif = tidak
        public void Follow(float dt, Vector2 p, float gunYaw, Transform gun, float handleH, bool busy, bool firing, float belt01)
        {
            t += dt; yaw = gunYaw; var want = p - Dir(yaw) * 0.62f;
            if (!placed) { placed = true; posS = want; }
            var prev = posS;
            if (dt > 1e-5f) { posS = Vector2.SmoothDamp(posS, want, ref posV, 0.07f, 20f, dt); velS = Vector2.Lerp(velS, (posS - prev) / dt, 1f - Mathf.Exp(-10f * dt)); }
            Place(posS, h); Turn(); Look(busy, dt);
            Hands(gun, -0.30f, 0.11f, handleH, new Vector2(0.08f, 0.22f), belt01);
            rig.motion.brace = firing ? 1f : 0f; rig.motion.aiming = true; rig.talking = belt01 >= 0f && belt01 < 0.5f || busy && Mathf.Repeat(t, 4.6f) < 1.4f;
            rig.Tick(dt, posS + Dir(yaw) * 7f, velS.sqrMagnitude > 0.09f ? velS : Vector2.zero, -1f, 0f);
        }

        // titik pegangan di dunia -> bidang gambar tokoh: telapak selalu menempel di senapan, ke mana pun larasnya.
        // gx, gy = letak pegangan di senapan, box = kotak sabuk peluru
        void Hands(Transform gun, float gx, float gy, float handleH, Vector2 box, float belt01)
        {
            Vector2 H(float x, float y) { var q = gun.TransformPoint(new Vector3(x, y, 0f)); q.z = -handleH; return rig.WorldToPlane(q); }
            float side = -Mathf.Clamp(Mathf.Cos(yaw * Mathf.Deg2Rad) * 3f, -1f, 1f) * gy; Vector2 n = H(gx, side), f = H(gx, -side), ax = H(gx + 0.65f, 0f) - H(gx, 0f);
            if (belt01 >= 0f)
            {   // satu tangan membuka tutup, menarik sabuk dari kotak tiga kali, lalu kembali ke pegangan
                float w = Sm(0f, 0.14f, belt01) * (1f - Sm(0.84f, 1f, belt01)), pull = Mathf.Abs(Mathf.Sin(belt01 * Mathf.PI * 3f)); var at = Vector2.Lerp(H(box.x, box.y), H(box.x - 0.06f, box.y * 0.4f) + new Vector2(0f, 0.10f), pull);
                if (side > 0f) n = Vector2.Lerp(n, at, w); else f = Vector2.Lerp(f, at, w);
            }
            var s = rig.motion.pose; s.gripOn = true; s.gripNX = n.x; s.gripNY = n.y; s.gripFX = f.x; s.gripFY = f.y; s.gripA = Mathf.Clamp(Mathf.Atan2(ax.y, Mathf.Max(0.02f, ax.x)) * Mathf.Rad2Deg, -65f, 65f);
        }

        // meriam tank meledak: kaget, menunduk di balik perisai palka, berhenti menembak sebentar
        public void Blast() { duckT = 0.55f; pauseT = Mathf.Max(pauseT, 0.75f); rig.motion.Hurt(); }

        // Badan tepat di dalam lubang palka. Gambar tokoh condong ke arah kamera, jadi yang dipaskan ke tengah lubang adalah
        // pinggangnya (bukan telapak kakinya), sedikit di depan dasar lubang: pinggang ke bawah tertutup bibir depan palka & atap kubah
        // lewat kedalaman, tidak lagi berdiri di balik kubah. down = menunduk (sepanjang badan).
        void InHatch(Vector2 c, float down)
        {
            var up = View.Upright * Vector3.up; var fwd = View.Upright * Vector3.forward; float lean = 0.03f * Mathf.Sin(t * 1.7f) * (1f - rig.motion.brace);
            transform.position = new Vector3(c.x + lean * 0.5f, c.y, -(h - 0.05f)) - up * (hip + sink + down) - fwd * 0.12f;
        }

        // tank: membidik & menembak sendiri. p = tengah lubang palka, armed = Commander sudah bergabung (jangkauan & tembus peluru penuh)
        public void Fight(float dt, Vector2 p, float rest, bool armed, Transform mount, Transform mg)
        {
            t += dt; scanT -= dt; cd -= dt; pauseT -= dt; beltT -= dt; duckT -= dt; fireT -= dt; duck = Mathf.Lerp(duck, duckT > 0f ? 1f : 0f, 1f - Mathf.Exp(-(duckT > 0f ? 16f : 5f) * dt)); recoil = Mathf.MoveTowards(recoil, 0f, dt * 1.1f);
            if (!placed) { placed = true; yaw = rest; }
            float range = armed ? Range : 17f;
            if (scanT <= 0f) { scanT = 0.18f; var old = target; target = Nearest(p, range, target); if (target != old) aimedT = 0f; }
            if (target && !target.Active) { target = null; aimedT = 0f; }
            Vector2 tp = target ? (Vector2)target.transform.position : p; float want = target ? Mathf.Atan2(tp.y - p.y, tp.x - p.x) * Mathf.Rad2Deg : rest + 34f * Mathf.Sin(t * 0.33f) + 9f * Mathf.Sin(t * 0.91f);
            if (dt > 1e-5f) yaw = Mathf.SmoothDampAngle(yaw, want, ref yawV, target ? 0.14f : 0.55f, target ? 210f : 40f, dt); // berat senapan terasa: mempercepat lalu melambat sebelum mengunci
            aimedT += dt; bool belt = beltT > 0f, ready = target && !belt && duckT <= 0f && aimedT > 0.16f && Mathf.Abs(Mathf.DeltaAngle(yaw, want)) < 6f;
            mount.rotation = Quaternion.Euler(0f, 0f, yaw + (fireT > 0f ? Random.Range(-0.5f, 0.5f) : 0f)); mg.localPosition = new Vector3(-recoil, 0f, 0f);
            InHatch(p, 0.30f * duck); Turn(); Look(target, dt); Hands(mg, CampModel.MgGrip, 0.085f, CampModel.MgGripH, new Vector2(0.60f, 0.19f), belt ? 1f - beltT / BeltTime : -1f);
            rig.motion.aiming = true; rig.motion.brace = Mathf.Max(fireT > 0f ? 1f : 0f, duck); rig.talking = duckT > 0f || target && Mathf.Repeat(t, 5.2f) < 1.3f || belt && beltT > BeltTime * 0.5f;
            rig.Tick(dt, p + Dir(yaw) * 7f, Vector2.zero, -1f, 0f);
            if (dt <= 0f || !ready || cd > 0f || pauseT > 0f) return;
            Shoot(p, range, armed); cd = 1f / Rate; fireT = 0.16f; recoil = 0.045f; if (--burst <= 0) { burst = Random.Range(10, 20); pauseT = Random.Range(0.25f, 0.5f); }
            if (++shots >= Belt) { shots = 0; beltT = BeltTime; AudioManager.I?.Play("sfx_reload_m60", 0.4f, 0.05f, p); }
        }
        // sasaran yang sedang ditembak dipertahankan kecuali ada yang jauh lebih dekat
        static Enemy Nearest(Vector2 p, float range, Enemy keep)
        {
            Enemy best = null; float bd = range * range;
            foreach (var e in Enemy.Alive) { if (!e || !e.Active) continue; float d = (e.At - p).sqrMagnitude; if (d > range * range) continue; if (e == keep) d *= 0.45f; if (d >= bd || Physics2D.Linecast(p, e.transform.position, Layers.WallMask)) continue; best = e; bd = d; }
            return best;
        }
        void Shoot(Vector2 p, float range, bool armed)
        {
            var dir = Dir(yaw + Random.Range(-2.2f, 2.2f)); rig.motion.Shot(); Vector2 end = Trace(p, dir, range + 2f, armed ? Dmg : 13f, armed ? 2 : 1, hits), tip = p + Dir(yaw) * CampModel.MgMuzzle; var m = new Vector3(tip.x, tip.y, -CampModel.MgH);
            FX.I.Line3(m, new Vector3(end.x, end.y, -0.7f), new Color(1f, 0.80f, 0.45f), 1.4f / 16f, 0.05f); FX.I.LightFlash(tip, new Color(1f, 0.82f, 0.5f), 3.4f, 1.4f, 0.05f);
            FX.I.Anim("glow", tip, 0, 22f, Order.Fx + 1, Art.Additive, Random.Range(0.75f, 1.05f), new Color(1f, 0.74f, 0.36f, 0.95f)).transform.position = m; if (Random.value < 0.3f) FX.I.Puff3(m, 0.35f, new Color(0.72f, 0.72f, 0.72f, 0.3f)); // kilatan & asap di corong laras
            var q = p + Dir(yaw) * 0.6f; FX.I.DropShell(new Vector3(q.x, q.y, -CampModel.MgH), new Vector2(dir.y, -dir.x) * Random.Range(0.9f, 1.6f), 1); AudioManager.I?.Play("sfx_m60_fire", 0.38f, 0.06f, tip, 0.95f);
        }

        // peluru dari ketinggian: lewat di atas pagar & barikade, tertahan tembok, menembus `pierce` zombie. Pemain & sekutu aman.
        internal static Vector2 Trace(Vector2 p, Vector2 dir, float range, float dmg, int pierce, List<RaycastHit2D> buf)
        {
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = Layers.ShotMask, useTriggers = true }; buf.Clear(); Physics2D.Raycast(p + dir * 0.5f, dir, filter, buf, range);
            buf.Sort((a, b) => a.distance.CompareTo(b.distance)); IDamageable last = null; int n = 0;
            foreach (var h in buf)
            {
                var d = h.collider.GetComponentInParent<IDamageable>(); if (d is Player) continue;
                if (d is Enemy || d is Boss) { if (d == last) continue; last = d; d.TakeDamage(new DamageInfo { amount = Siege.Ally(d as Enemy, dmg), from = p, dir = dir, knock = 0.35f * Siege.Knock }); if (++n >= pierce) return h.point; continue; }
                if (h.collider.isTrigger) continue; FX.I.Dust(h.point - dir * 0.05f); return h.point;
            }
            return p + dir * range;
        }
    }
}
