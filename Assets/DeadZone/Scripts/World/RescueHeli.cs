using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Jalur terbang: titik (waktu, posisi tanah, ketinggian) yang disambung mulus (Hermite).
    public class FlightPath
    {
        readonly List<float> t = new List<float>();
        readonly List<Vector3> p = new List<Vector3>(); // xy = tanah, z = ketinggian
        public bool keepStart, keepEnd; // ujung jalur tetap melaju (tidak berangkat dari / berhenti di diam)
        public float End => t[t.Count - 1];
        public FlightPath Add(float time, Vector2 pos, float alt) { t.Add(time); p.Add(new Vector3(pos.x, pos.y, alt)); return this; }

        Vector3 Tan(int i)
        {
            if (i == 0 || i == t.Count - 1) return Vector3.zero;
            return (p[i + 1] - p[i - 1]) / (t[i + 1] - t[i - 1]);
        }

        public Vector3 At(float time)
        {
            if (time <= t[0]) return p[0];
            if (time >= End) return p[p.Count - 1];
            int i = 0; while (time > t[i + 1]) i++;
            float d = t[i + 1] - t[i], u = (time - t[i]) / d, u2 = u * u, u3 = u2 * u;
            var m0 = i == 0 && keepStart ? (p[1] - p[0]) / d : Tan(i);
            var m1 = i + 1 == t.Count - 1 && keepEnd ? (p[i + 1] - p[i]) / d * 1.4f : Tan(i + 1);
            return (2 * u3 - 3 * u2 + 1) * p[i] + (u3 - 2 * u2 + u) * d * m0 + (-2 * u3 + 3 * u2) * p[i + 1] + (u3 - u2) * d * m1;
        }
    }

    // Helikopter penyelamat 3D: model mesh (HeliModel), terbang miring mengikuti percepatan, menembaki zombie
    // dengan minigun dagu + 2 minigun pintu dan roket, lampu sorot, debu rotor, bayangan asli.
    public class RescueHeli : MonoBehaviour
    {
        class Gun
        {
            public Transform t; public int side; public float len, cd, rate = Balance.HeliGunRate, burst, pause, flash; public Vector3 dir; public Enemy target;
            public SpriteRenderer fl;
        }

        public bool weapons;          // boleh menembak
        public static RescueHeli Now { get; private set; } // dipakai lapangan rumput (angin baling-baling)
        public Vector2 Ground => ground;
        public float Alt => alt;
        public Transform Anchor => groundT; // titik tanah di bawah heli (untuk kamera)
        public int Kills { get; private set; }

        Transform model, rotorT, tailT, groundT;
        readonly List<Gun> guns = new List<Gun>();
        Material mat, shadowMat;
        Light2D search, cabin, strobeL;
        SpriteRenderer navR, navG, strobe, lamp, beam, core, pool, flare;
        AudioSource src, gunSrc;
        float spin, sweep, vol = 1f, yaw, yawVel, alt, dustT, gunVol, flashPow, scanT, salvoT, rotorSpeed = 1f;
        int salvoLeft, podSide = 1;
        Vector2 ground, searchPos;
        Vector3 flashPos, lastPos, vel, acc, up = Vector3.back;
        bool first = true;
        BoxCollider2D block;
        static readonly List<Enemy> hits = new List<Enemy>();

        bool gunship;                                // helikopter serbu bantuan udara (AirStrike), bukan helikopter penyelamat
        public System.Func<Vector2, bool> Zone;      // bila diisi, hanya zombie di daerah ini yang ditembak

        public static RescueHeli Create(Transform parent, bool gunship = false)
        {
            var go = new GameObject(gunship ? "Gunship" : "RescueHeli");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<RescueHeli>(); h.gunship = gunship; if (!gunship) Now = h;
            h.mat = new Material(Resources.Load<Shader>("Shaders/DZHeli")) { name = "Heli" };
            h.mat.SetTexture("_SideTex", Resources.Load<Texture2D>(gunship ? "Art/v3/heli/gunship_side" : "Art/v3/heli/heli_side"));
            h.mat.SetTexture("_TopTex", Resources.Load<Texture2D>(gunship ? "Art/v3/heli/gunship_top" : "Art/v3/heli/heli_top"));
            h.mat.SetTexture("_NoiseTex", CarModel.Noise); // deretan lampu kota di pantulan bodi & kaca
            h.shadowMat = new Material(Resources.Load<Shader>("Shaders/DZHeliShadow")) { name = "HeliShadow" };

            h.groundT = Node("ground", go.transform, Vector3.zero);
            h.model = Node("model", go.transform, Vector3.zero);
            h.Mesh3D(h.model, "body", gunship ? HeliModel.Gunship() : HeliModel.Body(), true);
            h.rotorT = Node("rotor", h.model, gunship ? HeliModel.GunRotorPos : HeliModel.RotorPos);
            h.Mesh3D(h.rotorT, "blades", gunship ? HeliModel.GunshipRotor() : HeliModel.Rotor(), true);
            h.tailT = Node("tailRotor", h.model, gunship ? HeliModel.GunTailPos : HeliModel.TailPos);
            h.Mesh3D(h.tailT, "blades", HeliModel.TailRotor(), false);
            Plain(h.rotorT, "disc", HeliModel.Disc(gunship ? new Color(0.52f, 0.16f, 0.12f) : new Color(0.50f, 0.42f, 0.20f)), Art.Unlit, Order.Overhead + 10);
            // lampu sorot: selubung cahaya lebar + inti terang + genangan di tanah + silau di lensanya
            h.beam = Art.MakeSprite("beam", go.transform, SoftBeam(), Order.Overhead + 8, Art.Additive);
            h.core = Art.MakeSprite("beamCore", go.transform, SoftBeam(), Order.Overhead + 8, Art.Additive);
            h.pool = Art.MakeSprite("beamPool", go.transform, Art.SoftGlow, Order.CharShadow - 1, Art.Additive);
            h.flare = Art.MakeSprite("beamFlare", go.transform, Art.SoftGlow, Order.Overhead + 13, Art.Additive);

            if (gunship)
            {
                h.AddGun(0, HeliModel.GunChinPos, HeliModel.ChinGun(), HeliModel.ChinLen);
                foreach (int s in new[] { -1, 1 }) { h.AddGun(0, HeliModel.WingGunPos(s), HeliModel.WingGun(), HeliModel.ChinLen); h.guns[h.guns.Count - 1].rate = 9f; }
                h.navR = h.Bulb(new Vector3(-0.25f, 1.98f, -1.4f), new Color(1f, 0.2f, 0.12f), 0.22f);
                h.navG = h.Bulb(new Vector3(-0.25f, -1.98f, -1.4f), new Color(0.25f, 1f, 0.35f), 0.22f);
                h.strobe = h.Bulb(new Vector3(-5.6f, 0f, -3.3f), new Color(1f, 0.3f, 0.2f), 0.4f);
                h.lamp = h.Bulb(new Vector3(2.5f, 0f, -0.5f), new Color(0.85f, 0.93f, 1f), 0.42f);
            }
            else
            {
                h.AddGun(0, HeliModel.ChinPos, HeliModel.ChinGun(), HeliModel.ChinLen);
                h.AddGun(-1, HeliModel.DoorGunPos(-1), HeliModel.DoorGun(), HeliModel.GunLen);
                h.AddGun(1, HeliModel.DoorGunPos(1), HeliModel.DoorGun(), HeliModel.GunLen);

                h.navR = h.Bulb(new Vector3(-0.95f, 1.75f, -1.5f), new Color(1f, 0.2f, 0.12f), 0.22f);
                h.navG = h.Bulb(new Vector3(-0.95f, -1.75f, -1.5f), new Color(0.25f, 1f, 0.35f), 0.22f);
                h.strobe = h.Bulb(new Vector3(-5.3f, 0f, -3.12f), Color.white, 0.4f);
                h.lamp = h.Bulb(new Vector3(2.36f, 0f, -0.54f), new Color(0.85f, 0.93f, 1f), 0.42f);
            }

            h.cabin = LightKit.Make("HeliCabin", h.groundT, Light2D.LightType.Point);
            h.cabin.color = new Color(1f, 0.82f, 0.6f); h.cabin.pointLightOuterRadius = 5.5f; h.cabin.falloffIntensity = 0.6f;
            h.strobeL = LightKit.Make("HeliStrobe", h.groundT, Light2D.LightType.Point);
            h.strobeL.color = Color.white; h.strobeL.pointLightOuterRadius = 5f; h.strobeL.falloffIntensity = 0.7f;
            h.search = LightKit.Make("Searchlight", go.transform, Light2D.LightType.Point);
            h.search.color = new Color(0.9f, 0.95f, 1f); h.search.pointLightOuterRadius = 4.6f; h.search.pointLightInnerRadius = 0.5f; h.search.falloffIntensity = 0.6f;

            h.src = Loop(go, HeliAudio.Rotor());
            h.gunSrc = Loop(go, HeliAudio.Minigun());
            return h;
        }

        static Transform Node(string n, Transform parent, Vector3 pos)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false); t.localPosition = pos;
            return t;
        }

        static AudioSource Loop(GameObject go, AudioClip clip)
        {
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.spatialBlend = 0f; s.volume = 0f; s.Play();
            return s;
        }

        static MeshRenderer Plain(Transform parent, string n, Mesh mesh, Material m, int order)
        {
            var go = new GameObject(n);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            return r;
        }

        // Badan digambar sebelum karakter dan menulis depth: karakter di depan/belakang heli tertutup benar per piksel.
        void Mesh3D(Transform parent, string n, Mesh mesh, bool shadow)
        {
            Plain(parent, n, mesh, mat, Order.Wall + 1);
            if (!shadow) return;
            mesh.bounds = new Bounds(mesh.bounds.center, Vector3.one * 26f); // bayangan jatuh jauh dari mesh, jangan ikut ter-cull
            Plain(parent, n + "Shadow", mesh, shadowMat, Order.CharShadow);
        }

        void AddGun(int side, Vector3 pos, Mesh mesh, float len)
        {
            var t = Node(side == 0 ? "chinGun" : "doorGun", model, pos);
            Mesh3D(t, "gun", mesh, false);
            var fl = Art.MakeSprite("flash", transform, null, Order.Overhead + 9, Art.Additive); fl.enabled = false;
            guns.Add(new Gun { t = t, side = side, len = len, fl = fl, dir = Rest(side), pause = Random.value * 0.4f });
        }

        static Vector3 Rest(int side) => side == 0 ? new Vector3(1f, 0f, 0.3f).normalized : new Vector3(0.35f, side, 0.45f).normalized;

        SpriteRenderer Bulb(Vector3 local, Color c, float s)
        {
            var b = Art.MakeSprite("bulb", model, Art.Frame("glow", 0), Order.Overhead + 12, Art.Additive);
            b.transform.localPosition = local; b.transform.localScale = Vector3.one * s; b.color = c;
            return b;
        }

        public void SetVolume(float v) { vol = v; weapons = false; }
        public void Salvo(int n) { salvoLeft += n; }

        // ------------------------------------------------------------ terbang
        // pos = titik tanah di bawah heli, height = ketinggian roda (unit), heading = arah hidung (derajat)
        float lastAlt = -1f, settle, settleT = 9f; // roda menyentuh tanah: badan menekan peredam lalu memantul pelan
        public void Fly(Vector2 pos, float height, float heading, float dt, float volume = 1f)
        {
            vol = volume; alt = Mathf.Max(0f, height); ground = pos;
            if (dt > 1e-5f)
            {
                if (lastAlt > 0.06f && alt <= 0.06f) { settle = Mathf.Clamp((lastAlt - alt) / dt * 0.05f, 0.04f, 0.14f); settleT = 0f; CameraRig.I?.Shake(0.06f, 0.2f); }
                lastAlt = alt; settleT += dt;
            }
            var p = new Vector3(pos.x, pos.y, -alt);
            if (first) { first = false; yaw = heading; lastPos = p; }
            if (dt > 1e-5f)
            {
                var v = (p - lastPos) / dt; lastPos = p;
                var a = Vector3.ClampMagnitude((v - vel) / dt, 14f);
                vel = v;
                acc = Vector3.Lerp(acc, a, 1f - Mathf.Exp(-5f * dt));
                yaw = Mathf.SmoothDampAngle(yaw, heading, ref yawVel, 0.45f, 160f, dt);
                // gaya angkat rotor = melawan gravitasi + percepatan + hambatan udara -> badan condong ke arah gerak,
                // mendongak saat mengerem, dan miring saat berbelok, seperti helikopter sungguhan
                var lean = (Vector3)((Vector2)acc * 0.62f + (Vector2)vel * 0.36f);
                lean = Vector3.ClampMagnitude(lean, 5.2f) * Mathf.Clamp01(alt / 1.2f);
                up = Vector3.Slerp(up, (Vector3.back * 9.8f + lean).normalized, 1f - Mathf.Exp(-6f * dt));
            }
            float ti = Time.time, air = Mathf.Clamp01(alt / 2f);
            var bob = new Vector3(Mathf.Sin(ti * 1.3f) * 0.06f, 0f, Mathf.Sin(ti * 1.9f) * 0.09f) * air;
            var shake = new Vector3(Mathf.PerlinNoise(ti * 23f, 1f) - 0.5f, Mathf.PerlinNoise(ti * 23f, 5f) - 0.5f, 0f) * 0.022f;
            var hd = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad), 0f);
            var u = (up + new Vector3(Mathf.Sin(ti * 1.1f), Mathf.Cos(ti * 0.9f), 0f) * 0.018f * air).normalized;
            var f = (hd - u * Vector3.Dot(hd, u)).normalized;
            model.rotation = Basis(f, -u);
            float flat = View.On ? 0f : alt; // mode 2D: ketinggian diwakili skala & geser
            if (!View.On) p.z *= 0.35f;      // kamera 2D ada di z = -10, jangan sampai rotor terpotong bidang dekatnya
            float dip = settleT < 1.5f ? settle * Mathf.Exp(-settleT * 4.5f) * Mathf.Cos(settleT * 14f) : 0f; // +z = turun ke tanah
            model.position = p + bob + shake + new Vector3(0f, flat * 0.22f, View.On ? dip : 0f);
            model.localScale = Vector3.one * (1f + flat * 0.05f);
            groundT.position = pos;
            shadowMat.SetFloat("_Alpha", Mathf.Lerp(0.62f, 0.3f, Mathf.Clamp01(alt / 7f)));
            Block(alt < 0.7f);
        }

        // rotasi dengan sumbu lokal +x = f dan +z = z
        static Quaternion Basis(Vector3 f, Vector3 z) => Quaternion.LookRotation(z, Vector3.Cross(z, f));

        // saat mendarat badan heli padat: pemain & zombie tidak menembus badannya
        void Block(bool on)
        {
            if (!block)
            {
                if (!on) return;
                var go = new GameObject("block"); go.layer = Layers.Prop; go.transform.SetParent(groundT, false);
                block = go.AddComponent<BoxCollider2D>(); block.size = new Vector2(4.2f, 1.5f); block.offset = new Vector2(0.15f, 0f);
            }
            if (block.enabled != on) block.enabled = on;
            if (on) block.transform.rotation = Quaternion.Euler(0, 0, yaw);
        }

        // pintu kabin di sisi yang menghadap titik p
        public Vector2 Door(Vector2 p)
        {
            var side = new Vector2(-Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));
            return ground + side * (Vector2.Dot(p - ground, side) >= 0 ? 1f : -1f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) { src.volume = gunSrc.volume = 0f; return; }
            rotorSpeed = Mathf.MoveTowards(rotorSpeed, alt < 0.05f ? 0.72f : 1f, dt * 0.4f);
            spin = Mathf.Repeat(spin + dt * 1370f * rotorSpeed, 360f);
            rotorT.localRotation = Quaternion.Euler(0, 0, spin);
            tailT.localRotation = Quaternion.Euler(0, spin * 2f % 360f, 0);

            bool firing = false;
            scanT -= dt;
            bool scan = scanT <= 0f; if (scan) scanT = 0.18f;
            foreach (var g in guns) firing |= GunStep(g, dt, scan);
            Rockets(dt);
            Lights(dt);
            Wash(dt);

            flashPow = Mathf.MoveTowards(flashPow, 0f, dt * 14f);
            mat.SetVector("_Flash", new Vector4(flashPos.x, flashPos.y, flashPos.z, flashPow));

            // suara mengikuti jarak ke kamera
            float d = CameraRig.I ? Vector2.Distance(CameraRig.I.Focus, ground) : 0f;
            float sfx = vol * (Settings.Master / 100f) * (Settings.Sfx / 100f), near = Mathf.Clamp01(1f - d / 40f);
            src.volume = near * 0.8f * sfx;
            src.pitch = 0.92f + 0.08f * rotorSpeed + Mathf.Clamp(vel.magnitude * 0.004f, 0f, 0.06f);
            gunVol = Mathf.MoveTowards(gunVol, firing ? 1f : 0f, dt * (firing ? 14f : 8f));
            gunSrc.volume = gunVol * near * 0.55f * sfx;
            if (firing) CameraRig.I?.Shake(0.02f, 0.06f);
            if (Player.I && Player.I.Evacuated) CameraRig.I?.Shake(0.018f, 0.05f);
        }

        // ---------------------------------------------------------- senjata
        static Vector3 Chest(Enemy e) => (Vector3)(Vector2)e.transform.position + Vector3.back * 0.45f;

        bool InArc(Gun g, Vector3 world)
        {
            var l = (Quaternion.Inverse(model.rotation) * (world - g.t.position)).normalized;
            return g.side == 0 ? l.x > -0.1f : l.y * g.side > 0.12f;
        }

        void Acquire(Gun g)
        {
            g.target = null;
            float best = 1e9f;
            Vector2 guard = Player.I && !Player.I.Evacuated ? (Vector2)Player.I.transform.position : ground;
            foreach (var e in Enemy.Alive)
            {
                if (!e || !e.Active) continue;
                Vector2 p = e.At;
                float d = Vector2.Distance(p, ground);
                if (d > (Zone != null ? 24f : 16f) || d < 0.5f || Zone != null && !Zone(p) || !InArc(g, Chest(e))) continue;
                bool taken = false; foreach (var o in guns) if (o != g && o.target == e) taken = true;
                float s = (Zone != null ? 0f : Vector2.Distance(p, guard)) + d * 0.35f + (taken ? 6f : 0f) + Random.value * 1.5f; // lindungi pemain dulu
                if (s < best) { best = s; g.target = e; }
            }
        }

        bool GunStep(Gun g, float dt, bool scan)
        {
            if (g.flash > 0f) { g.flash -= dt; if (g.flash <= 0f) g.fl.enabled = false; }
            bool ok = g.target && g.target.Active && Enemy.Alive.Contains(g.target) && InArc(g, Chest(g.target));
            if (!ok) g.target = null;
            if (weapons && (g.target == null || (scan && g.pause > 0f))) Acquire(g);
            var want = weapons && g.target ? (Quaternion.Inverse(model.rotation) * (Chest(g.target) - g.t.position)).normalized : Rest(g.side);
            g.dir = Vector3.RotateTowards(g.dir, want, dt * 7f, 1f);
            g.t.localRotation = Basis(g.dir, (Vector3.forward - g.dir * g.dir.z).normalized);
            if (!weapons || !g.target || Vector3.Angle(g.dir, want) > 9f) { g.cd = Mathf.Max(g.cd, 0f); return false; }
            if (g.pause > 0f) { g.pause -= dt; if (g.pause <= 0f) g.burst = Random.Range(0.7f, 1.25f); return false; }
            g.burst -= dt;
            if (g.burst <= 0f) { g.pause = Random.Range(0.25f, 0.5f); return false; }
            g.cd -= dt;
            int n = 0;
            while (g.cd <= 0f && n++ < 3) { g.cd += 1f / g.rate; Shot(g); }
            return true;
        }

        void Shot(Gun g)
        {
            if (!g.target) return;
            var mz = g.t.TransformPoint(new Vector3(g.len, 0, 0));
            Vector2 aim = (Vector2)g.target.transform.position + Random.insideUnitCircle * 0.75f;
            var hitAt = new Vector3(aim.x, aim.y, -0.3f);
            var dir = (hitAt - mz).normalized;
            FX.I.Line3(mz, hitAt + dir * 0.35f, new Color(1f, 0.72f, 0.28f), 0.075f, 0.055f);

            // kilatan moncong selalu menghadap kamera
            var fr = SoldierArt.Flash(); var cam = CameraRig.I ? CameraRig.I.cam : null;
            if (fr.Length > 1 && cam)
            {
                var f = cam.transform.forward; var r = dir - f * Vector3.Dot(dir, f);
                if (r.sqrMagnitude > 1e-3f)
                {
                    g.fl.sprite = fr[Random.Range(0, 2)]; g.fl.enabled = true; g.flash = 0.045f;
                    g.fl.transform.SetPositionAndRotation(mz, Basis(r.normalized, f));
                    g.fl.transform.localScale = new Vector3(1f, Random.value < 0.5f ? 1f : -1f, 1f) * Random.Range(0.75f, 1.1f);
                }
            }
            flashPos = mz; flashPow = 1f;
            if (Random.value < 0.55f)
                FX.I.DropShell(g.t.position, (Vector2)(model.rotation * new Vector3(-0.6f, g.side == 0 ? Random.Range(-1f, 1f) : g.side, 0f)) * Random.Range(0.8f, 1.8f) + (Vector2)vel * 0.4f, 2);

            hits.Clear();
            foreach (var e in Enemy.Alive) if (e && e.Active && ((Vector2)e.transform.position - aim).sqrMagnitude < 0.25f) hits.Add(e);
            if (hits.Count == 0)
            {
                FX.I.Smoke(aim, Random.Range(0.8f, 1.3f), new Color(0.8f, 0.74f, 0.64f, 0.8f), 24f);
                if (Random.value < 0.25f) FX.I.LightFlash(aim, new Color(1f, 0.7f, 0.35f), 1.1f, 0.8f, 0.06f);
                return;
            }
            Vector2 push = ((Vector2)dir).normalized;
            foreach (var e in hits.ToArray()) Damage(e, Balance.HeliGunDamage, push, 0.05f, false);
        }

        void Damage(Enemy e, float amount, Vector2 dir, float knock, bool boom)
        {
            if (!e || !Enemy.Alive.Contains(e)) return;
            if (Zone != null) e.byAlly = true;
            e.TakeDamage(new DamageInfo { amount = amount, from = ground, dir = dir, knock = knock, explosion = boom, rapid = !boom });
            if (!Enemy.Alive.Contains(e)) Kills++;
        }

        void Rockets(float dt)
        {
            salvoT -= dt;
            if (salvoLeft <= 0 || salvoT > 0f) return;
            salvoLeft--; salvoT = gunship ? 0.2f : 0.13f; podSide = -podSide;
            var from = model.TransformPoint(gunship ? HeliModel.MissilePos(podSide) : HeliModel.PodPos(podSide));
            HeliRocket.Launch(transform.parent, this, from, RocketTarget(), mat, gunship);
            flashPos = from; flashPow = 1.4f;
            CameraRig.I?.Shake(0.05f, 0.12f);
            gunSrc.PlayOneShot(HeliAudio.Rocket(), 1f);
            src.PlayOneShot(HeliAudio.Rocket(), 0.9f);
        }

        // kerumunan terpadat yang tidak terlalu dekat dengan pemain
        Vector2 RocketTarget()
        {
            if (Zone != null) return StrikeTarget();
            bool gone = Player.I && Player.I.Evacuated;
            Vector2 pl = Player.I ? (Vector2)Player.I.transform.position : ground;
            float safe = gone ? 2.5f : Balance.HeliRocketRadius + 1.4f;
            Vector2 best = Vector2.zero; float bs = -1f;
            for (int i = 0; i < 14 && Enemy.Alive.Count > 0; i++)
            {
                var e = Enemy.Alive[Random.Range(0, Enemy.Alive.Count)];
                if (!e || !e.Active) continue;
                Vector2 p = e.transform.position;
                float far = Vector2.Distance(p, pl);
                if (far > 12f || far < safe) continue;
                float s = Random.value;
                foreach (var o in Enemy.Alive) if (o && ((Vector2)o.transform.position - p).sqrMagnitude < 4f) s += 1f;
                if (s > bs) { bs = s; best = p; }
            }
            if (bs >= 0f) return best + Random.insideUnitCircle * 0.5f;
            return pl + Random.insideUnitCircle.normalized * Random.Range(6f, 8.5f);
        }

        // helikopter serbu: kerumunan terpadat di daerah sasaran yang ada di depan hidung; kalau kosong, jalan di depannya
        Vector2 StrikeTarget()
        {
            Vector2 fwd = new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad)), best = Vector2.zero; float bs = -1f;
            for (int i = 0; i < 16 && Enemy.Alive.Count > 0; i++)
            {
                var e = Enemy.Alive[Random.Range(0, Enemy.Alive.Count)]; if (!e || !e.Active) continue;
                Vector2 p = e.transform.position, to = p - ground; float d = to.magnitude;
                if (d < 4f || d > 24f || !Zone(p) || Vector2.Dot(to, fwd) < d * 0.5f) continue;
                float s = Random.value * 3f; foreach (var z in Enemy.Alive) if (z && ((Vector2)z.transform.position - p).sqrMagnitude < 6f) s += 1f;
                if (s > bs) { bs = s; best = p; }
            }
            if (bs >= 0f) return best + Random.insideUnitCircle * 0.9f;
            for (int i = 0; i < 8; i++) { best = ground + fwd * Random.Range(7f, 14f) + Random.insideUnitCircle * 3f; if (Zone(best)) break; }
            return best;
        }

        public void RocketHit(Vector2 p)
        {
            FX.I.ExplosionFx(p);
            if (Chapter2Intro.Active) RoofScars.Hit(p); // atap rumah sakit retak & cekung, bekasnya tetap ada sesudah cutscene
            AudioManager.I.Play(Random.value < 0.5f ? "sfx_explosion_1" : "sfx_explosion_2", 0.9f, 0.08f);
            CameraRig.I?.Shake(0.2f, 0.25f);
            float R = Balance.HeliRocketRadius * (gunship ? 1.3f : 1f);
            hits.Clear();
            foreach (var e in Enemy.Alive) if (e && ((Vector2)e.transform.position - p).sqrMagnitude < R * R) hits.Add(e);
            foreach (var e in hits.ToArray())
            {
                if (!e) continue;
                var d = (Vector2)e.transform.position - p;
                Damage(e, Balance.HeliRocketDamage * (gunship ? 1.5f : 1f) * Mathf.Lerp(1f, 0.4f, d.magnitude / R), d.sqrMagnitude > 0.001f ? d.normalized : Vector2.up, 1.1f, true);
            }
        }

        // ------------------------------------------------------ cahaya & angin
        void Lights(float dt)
        {
            sweep += dt;
            Vector2 fwd = new Vector2(Mathf.Cos(yaw * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad)), side = new Vector2(-fwd.y, fwd.x);
            var tg = guns[0].target;
            Vector2 want = tg ? (Vector2)tg.transform.position : ground + fwd * (2.6f + alt * 0.55f) + side * Mathf.Sin(sweep * 1.3f) * (0.5f + alt * 0.35f);
            searchPos = searchPos == Vector2.zero ? want : Vector2.Lerp(searchPos, want, 1f - Mathf.Exp(-5f * dt));
            search.transform.position = searchPos;
            cabin.intensity = Mathf.Lerp(0.95f, 0.55f, Mathf.Clamp01(alt / 6f));
            var a = lamp.transform.position; var d = (Vector3)searchPos - a;
            float len = Mathf.Max(0.5f, d.magnitude), r = Mathf.Min(2.7f, 0.6f + len * 0.25f), haze = 0.94f + 0.06f * Mathf.PerlinNoise(sweep * 1.9f, 7f); d /= len;
            search.intensity = 1.7f * haze; search.pointLightOuterRadius = r * 1.9f;
            Shine(beam, a, d, len + r * 0.5f, r * 2.3f, new Color(0.74f, 0.86f, 1f, 0.40f * haze)); Shine(core, a, d, len + r * 0.2f, r * 1.0f, new Color(0.94f, 0.97f, 1f, 0.30f * haze));
            float face = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, slant = Mathf.Clamp(1f / Mathf.Max(0.35f, -a.z / len), 1f, 1.9f); // cahaya yang jatuh miring memanjang di tanah
            pool.transform.SetPositionAndRotation(searchPos, Quaternion.Euler(0f, 0f, face)); pool.transform.localScale = new Vector3(r * 2.6f * slant, r * 2.6f, 1f); pool.color = new Color(0.82f, 0.91f, 1f, 0.30f * haze);
            flare.transform.SetPositionAndRotation(a + d * 0.08f, View.Upright); flare.transform.localScale = Vector3.one * (1.5f + 0.9f * Mathf.Clamp01(-d.y)); flare.color = new Color(0.88f, 0.95f, 1f, 0.85f * haze);

            bool blink = Mathf.Repeat(Time.time * 1.2f, 1f) < 0.1f;
            strobe.enabled = blink; strobeL.intensity = blink ? 0.7f : 0f;
            float nb = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
            var c = navR.color; c.a = nb; navR.color = c;
            c = navG.color; c.a = nb; navG.color = c;
            navR.transform.rotation = navG.transform.rotation = strobe.transform.rotation = lamp.transform.rotation = View.Upright;
        }

        // berkas cahaya dari a searah d; sisi lebarnya selalu menghadap kamera supaya tepinya tetap lembut
        static void Shine(SpriteRenderer s, Vector3 a, Vector3 d, float len, float wide, Color c)
        {
            var f = CameraRig.I ? CameraRig.I.cam.transform.forward : Vector3.forward; var z = f - d * Vector3.Dot(f, d); z = z.sqrMagnitude > 1e-4f ? z.normalized : Vector3.Cross(d, Vector3.up).normalized;
            s.transform.SetPositionAndRotation(a, Quaternion.LookRotation(z, Vector3.Cross(z, d))); s.transform.localScale = new Vector3(len, wide, 1f); s.color = c;
        }
        // kerucut cahaya 1 x 1 unit (pangkal di kiri): pinggir & ujungnya memudar mulus, butiran halus mencegah garis-garis gradasi
        static Sprite softBeam;
        static Sprite SoftBeam()
        {
            if (softBeam) return softBeam; const int W = 256; var px = new Color32[W * W]; var rnd = new System.Random(5);
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = (x + 0.5f) / W, v = Mathf.Abs((y + 0.5f) / W * 2f - 1f), w = 0.035f + 0.62f * u, q = v / w;
                    float a = Mathf.Exp(-q * q * 2.2f) * Mathf.Clamp01((1f - v) * 5f) / (0.55f + 1.5f * u) * Mathf.SmoothStep(0f, 1f, u * 22f) * Mathf.SmoothStep(0f, 1f, (1f - u) * 2.6f);
                    px[x + y * W] = new Color32(255, 255, 255, (byte)Mathf.Clamp(a * 150f + (float)rnd.NextDouble() - 0.5f, 0f, 255f));
                }
            var t = new Texture2D(W, W, TextureFormat.RGBA32, true) { name = "HeliBeam", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; t.SetPixels32(px); t.Apply(true, true);
            return softBeam = Sprite.Create(t, new Rect(0, 0, W, W), new Vector2(0f, 0.5f), W, 0, SpriteMeshType.FullRect);
        }

        // angin rotor: cincin debu tersapu keluar, makin rendah makin deras
        void Wash(float dt)
        {
            if (alt > 5f) return;
            dustT -= dt;
            if (dustT > 0f) return;
            float k = 1f - alt / 5f;
            dustT = Mathf.Lerp(0.12f, 0.03f, k);
            var d = Random.insideUnitCircle.normalized;
            FX.I.Smoke(ground + d * Random.Range(1.8f, 3.2f), Random.Range(1.8f, 3.4f),
                new Color(0.75f, 0.72f, 0.66f, 0.15f + 0.3f * k), 11f, d * Random.Range(5f, 9f) + new Vector2(-d.y, d.x) * 2f, 2.2f);
        }

        void OnDestroy() { if (mat) Destroy(mat); if (shadowMat) Destroy(shadowMat); }
        internal static void ResetStatics() { hits.Clear(); softBeam = null; HeliAudio.ResetStatics(); HeliModel.ResetStatics(); }
    }

    // Roket dari tabung sayap: melesat dengan ekor api & asap lalu meledak di tanah.
    public class HeliRocket : MonoBehaviour
    {
        RescueHeli heli;
        Vector3 from, to, bend;
        float t, dur, puffT; bool missile;
        SpriteRenderer fire;

        public static void Launch(Transform parent, RescueHeli h, Vector3 from, Vector2 target, Material mat, bool missile = false)
        {
            var go = new GameObject("HeliRocket");
            go.transform.SetParent(parent, false);
            go.transform.position = from;
            var r = go.AddComponent<HeliRocket>();
            r.heli = h; r.from = from; r.to = target;
            r.missile = missile; r.dur = missile ? Mathf.Clamp(Vector3.Distance(from, target) / 19f, 0.35f, 1.1f) : Mathf.Clamp(Vector3.Distance(from, target) / 22f, 0.22f, 0.6f);
            r.bend = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), -Random.Range(0.2f, 0.9f));
            go.AddComponent<MeshFilter>().sharedMesh = missile ? HeliModel.Missile() : HeliModel.Rocket();
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.sortingOrder = Order.Fx;
            r.fire = Art.MakeSprite("fire", go.transform, Art.Frame("glow", 0), Order.Overhead + 9, Art.Additive);
            r.fire.color = new Color(1f, 0.62f, 0.2f, 1f); r.fire.transform.localPosition = new Vector3(missile ? -0.68f : -0.32f, 0, 0);
            r.Step(0f);
        }

        Vector3 Pos(float k) => Vector3.Lerp(from, to, k * (0.45f + 0.55f * k)) + bend * Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI);

        void Step(float dt)
        {
            t += dt;
            float k = Mathf.Clamp01(t / dur);
            var p = Pos(k); var d = (Pos(Mathf.Min(1f, k + 0.03f)) - Pos(Mathf.Max(0f, k - 0.03f))).normalized;
            transform.position = p;
            if (d.sqrMagnitude > 0.1f) transform.rotation = Quaternion.FromToRotation(Vector3.right, d);
            fire.transform.rotation = View.Upright;
            fire.transform.localScale = Vector3.one * Random.Range(0.4f, 0.65f) * (missile ? 1.7f : 1f);
            puffT -= dt;
            if (puffT <= 0f) { puffT = 0.014f; FX.I.Puff3(p - d * (missile ? 0.8f : 0.4f), Random.Range(0.5f, 0.9f) * (missile ? 1.6f : 1f), new Color(0.78f, 0.76f, 0.74f, 0.5f)); }
            if (k < 1f) return;
            if (heli) heli.RocketHit(to);
            Destroy(gameObject);
        }

        void Update() => Step(Time.deltaTime);
    }

    // Suara helikopter dibuat dari kode (tanpa file audio).
    static class HeliAudio
    {
        const int Rate = 22050;
        static AudioClip rotor, gun, rocket;
        internal static void ResetStatics() { rotor = gun = rocket = null; }
        static AudioClip Clip(string n, float[] data) { var c = AudioClip.Create(n, data.Length, 1, Rate, false); c.SetData(data, 0); return c; }

        // noise rendah yang "dipukul" ~11 kali per detik; 1 detik, loop mulus
        public static AudioClip Rotor()
        {
            if (rotor) return rotor;
            var data = new float[Rate]; var rnd = new System.Random(5);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * 0.08f; lp2 += (lp - lp2) * 0.15f;
                float ph = (i * 11f / data.Length) % 1f, env = Mathf.Exp(-ph * 7f);
                float hum = Mathf.Sin(i * 2f * Mathf.PI * 44f / Rate) * 0.15f, whine = Mathf.Sin(i * 2f * Mathf.PI * 880f / Rate) * 0.02f;
                data[i] = Mathf.Clamp(lp2 * 6f * (0.25f + env) + hum * (0.6f + env * 0.4f) + whine, -1f, 1f) * 0.8f;
            }
            return rotor = Clip("heli_rotor", data);
        }

        // minigun "BRRRRT": 36 letusan per detik + dengung motor
        public static AudioClip Minigun()
        {
            if (gun) return gun;
            var data = new float[Rate]; var rnd = new System.Random(9);
            float lp = 0f, bp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * 0.38f; bp += (lp - bp) * 0.06f;
                float ph = (i * 36f / data.Length) % 1f, thump = Mathf.Sin(2f * Mathf.PI * ph * 2.1f) * Mathf.Exp(-ph * 5f);
                data[i] = Mathf.Clamp((lp - bp) * 1.1f * Mathf.Exp(-ph * 4.5f) + thump * 0.5f + Mathf.Sin(i * 2f * Mathf.PI * 252f / Rate) * 0.05f, -1f, 1f) * 0.8f;
            }
            return gun = Clip("heli_minigun", data);
        }

        public static AudioClip Rocket()
        {
            if (rocket) return rocket;
            var data = new float[(int)(Rate * 0.7f)]; var rnd = new System.Random(3);
            float lp = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float k = i / (float)data.Length;
                lp += ((float)(rnd.NextDouble() * 2 - 1) - lp) * Mathf.Lerp(0.5f, 0.08f, k);
                data[i] = Mathf.Clamp(lp * 2.2f * Mathf.Min(1f, k * 30f) * (1f - k) * (1f - k), -1f, 1f);
            }
            return rocket = Clip("heli_rocket", data);
        }
    }
}
