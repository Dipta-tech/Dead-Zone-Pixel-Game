using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Walker / Runner / Tank: Dormant → Emerge → Chase → WindUp → Strike → Recover → Dead (GDD 14.3).
    public partial class Enemy : MonoBehaviour, IDamageable
    {
        public enum S { Dormant, Emerge, Chase, WindUp, Strike, Recover, Dead }

        public static readonly List<Enemy> Alive = new List<Enemy>();
        static readonly Dictionary<string, Stack<Enemy>> pools = new Dictionary<string, Stack<Enemy>>();
        static Transform root;

        public EnemyDef def;
        public S state;
        // yang sedang memburu pemain; zombie yang masih tidur di peta tidak dihitung (Balance.EnemyCap)
        public static int ActiveCount { get { int n = 0; foreach (var e in Alive) if (e.Active) n++; return n; } }
        public bool Active => state != S.Dormant && state != S.Dead;
        public bool IsDead => state == S.Dead;
        public float hp;
        float speed, t, cooldownT, flinchT, flashT, checkT, alertT = -1f, stuckT, sidestepT, groanT, hurtAnimT, shockT; bool charred; // shockT = sedang kejang tersetrum pagar listrik; charred = mati gosong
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
        Billboard bb; DepthSort sorter; Vector3 visAt; bool away; // away = jauh di luar layar: gambarnya tidak disetel sampai mendekat lagi
        // sedang memakan mayat (tidur/belum melihat pemain): membungkuk mengunyah; bangun bila melihat/mendengar pemain
        bool feeding; Vector2 feedAt; float feedT;
        public void Feed(Vector2 at)
        {
            feeding = true; feedAt = at; feedT = Random.Range(0.4f, 2.5f);
            var d = at - (Vector2)transform.position; if (d.sqrMagnitude > 0.001f) { faceDir = d.normalized; Face(d); }
        }
        // animasi roboh: 0 = terjengkang ke belakang, 1 = tersungkur ke depan, 2 = lutut lemas lalu ambruk ke samping
        int deathStyle; float deathAng; bool deathHit; Vector2 slideV;
        float feetY, animPh, deathT, tiltS, gaitSeed = -1f; // tiltS = condong yang dihaluskan, gaitSeed = pola terhuyung tiap zombie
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
        internal static void ResetStatics() { Alive.Clear(); pools.Clear(); cellTime = -1f; skins.Clear(); skinIx.Clear(); animOf.Clear(); animCache.Clear(); root = null; }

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
            string n = "v3/zs_" + id + "_" + Random.Range(0, Mathf.Max(1, id == "walker" ? Ch1Walkers : SkinCount(id)));
            if (!animCache.ContainsKey(n))
                foreach (var part in new[] { "_walk", "_idle", "_attack" }) yield return Resources.LoadAsync<Texture2D>("Art/hd/" + n + part);
            done(LoadAnims(n, AnimPpu(id)));
        }

        // jumlah penampilan tiap jenis (daftar di Tools/art/ZombieSDF.cs, Cast); dihitung tanpa memuat gambarnya
        static int SkinCount(string id) { switch (id) { case "walker": return 19; case "runner": return 6; case "tank": return 4; case "bloater": return 2; case "crawler": return 3; default: return 0; } }

        // penampilan walker 12-18 = zombie rumah sakit (suster, satpam, dokter, dokter bedah, pasien): hanya dimuat di chapter 2
        const int Ch1Walkers = 12;
        static readonly int[] HospWalk = { 12, 12, 13, 13, 14, 14, 15, 16, 16, 17, 17, 18, 18, 18, 5, 5, 6, 6, 1, 2, 8, 9 }; // + dokter & polisi chapter 1, sedikit warga
        static readonly Dictionary<string, int[]> skinIx = new Dictionary<string, int[]>();
        static bool Hosp => Level.I && Level.I.Hospital;

        static Sprite PickSkin(string id, Sprite[] pool)
        {
            if (pool.Length == 0) return null;
            var ix = skinIx[id + (Hosp ? "+" : "")];
            if (Hosp && id == "walker") { int k = System.Array.IndexOf(ix, HospWalk[Random.Range(0, HospWalk.Length)]); if (k >= 0) return pool[k]; }
            if (Hosp && id == "runner" && Random.value < 0.5f) { int k = System.Array.IndexOf(ix, 4); if (k >= 0) return pool[k]; } // pasien kabur
            return pool[Random.Range(0, pool.Length)];
        }

        static Sprite[] Skins(string id)
        {
            string key = id + (Hosp ? "+" : "");
            if (skins.TryGetValue(key, out var s)) return s;
            var list = new List<Sprite>(); var ixs = new List<int>();
            for (int i = 0, c = id == "walker" && !Hosp ? Ch1Walkers : SkinCount(id); i < c; i++)
            {
                string n = "v3/zs_" + id + "_" + i;
                var a = LoadAnims(n, AnimPpu(id));
                if (a == null) continue;
                var dead = AnimStrip(n + "_dead", AnimPpu(id));
                var pose = dead != null ? dead[0] : a.idle[0];
                list.Add(pose); animOf[pose] = a; ixs.Add(i);
            }
            skinIx[key] = ixs.ToArray();
            return skins[key] = list.ToArray();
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
            // kotak sasaran tembak hanya dibaca raycast peluru / ledakan. Tanpa ini ratusan kotak yang bertumpuk menghasilkan belasan ribu
            // laporan sentuhan per frame yang tidak dipakai siapa pun
            e.hurtbox.excludeLayers = ~0; e.hurtbox.callbackLayers = e.col.callbackLayers = 0; e.hurtbox.contactCaptureLayers = e.col.contactCaptureLayers = 0;
            e.hurtbox.size = new Vector2(def.radius * 2f + 0.15f, def.height * 0.85f);
            e.hurtbox.offset = new Vector2(0, feet + def.height * 0.47f);
            (e.bb = go.AddComponent<Billboard>()).target = e.sr.transform;
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = new[] { e.sr, e.flashSr };
            ds.offsets = new[] { 0, 1 };
            ds.feet = e.visual; e.sorter = ds;
            e.Create3D();
            return e;
        }

        const float ExitTime = 0.7f;
        Vector2 exitDir; float exitWait, exitIn;

        void Init(Vector2 pos, bool emerge, Vector2 exit, float wait, float inset)
        {
            exitDir = exit; exitWait = wait; exitIn = inset; gaitSeed = Random.value * 100f; tiltS = 0f; feeding = false; horde = byAlly = noLoot = false; stall = 0; lured = false; lureCop = null; scripted = false;
            transform.position = pos;
            rb.position = pos;
            rb.simulated = true;
            rb.linearVelocity = Vector2.zero;
            col.enabled = true;
            hurtbox.enabled = true;
            hp = def.hp; hurtbox.transform.localScale = Vector3.one; if (aura) aura.enabled = false;
            speed = def.speed * (1f + Random.Range(-Balance.SpeedVariance, Balance.SpeedVariance));
            knockVel = Vector2.zero; flinchT = 0; flashT = 0; cooldownT = 0; alertT = -1; sidestepT = 0; hurtAnimT = 0; shockT = 0f; charred = false; plan = Plan.None; WireReset();
            flashSr.enabled = false;
            sr.color = Color.white;
            shadow.enabled = true;
            faceDir = Random.insideUnitCircle.normalized;
            if (faceDir == Vector2.zero) faceDir = Vector2.right;
            visual.localRotation = Quaternion.identity;
            visual.localScale = Vector3.one; shadow.transform.localScale = new Vector3(def.radius * 1.5f, def.radius * 0.7f, 1f);
            sr.transform.localScale = Vector3.one; if (bb) { bb.roll = 0f; bb.lay = 0f; }
            visual.localPosition = visAt = new Vector3(0, feetY, 0); At = pos; thinkN = 0; fresh = true; sep = Vector2.zero; sees = false;
            var pool = Skins(def.id);
            skin = PickSkin(def.id, pool); // semua zombie memakai skin v3 beranimasi penuh
            an = skin && animOf.TryGetValue(skin, out var ao) ? ao : null;
            anim.enabled = !skin;
            if (skin) sr.sprite = an != null ? an.idle[0] : skin;
            Init3D();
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

        // kalap: lebih cepat dari biasanya (serbuan jalan tol setelah Commander Gazz ikut)
        public void Frenzy(float mul) { speed *= mul; }
        // raksasa serbuan kiamat: badan jauh lebih besar, darah berlipat (Level.RoadHorde)
        public void Giant() { hp *= 2.4f; visual.localScale = Vector3.one * Random.Range(1.4f, 1.6f); shadow.transform.localScale = new Vector3(def.radius * 2.3f, def.radius * 1.1f, 1f); speed *= 0.92f; hurtbox.transform.localScale = Vector3.one * 1.35f;
            if (!aura) { aura = LightKit.Make("GiantAura", transform, UnityEngine.Rendering.Universal.Light2D.LightType.Point); aura.color = new Color(1f, 0.12f, 0.06f); aura.pointLightOuterRadius = 3.2f; aura.falloffIntensity = 0.65f; aura.intensity = 0.85f; } aura.enabled = true; }
        UnityEngine.Rendering.Universal.Light2D aura; // cahaya merah di sekeliling raksasa

        public void Activate(bool propagate)
        {
            if (state != S.Dormant || scripted && PoliceStandoff.Scene) return;
            state = S.Chase; feeding = false;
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

        // Baku tembak polisi (PoliceStandoff): zombie yang didatangkan adegan itu memburu polisi terdekat selama pemain tidak dekat.
        public bool lured;
        public Cop lureCop; // sasaran paksa (zombie besar adegan polisi): diburu walau pemain dekat
        public bool scripted; // pemeran adegan polisi (PoliceLastStand): hanya memburu polisi & sulit dibunuh selama adegan
        public Vector2 Pos => transform.position;
        public Vector2 At; // Pos yang disalin sekali per frame: untuk pemindai yang memeriksa semua zombie
        // berhenti memburu dan memakan jasad di titik at; bangkit lagi lewat Activate
        public void Eat(Vector2 at)
        {
            if (state == S.Dead) return;
            if (tele) tele.Stop();
            state = S.Dormant; home = transform.position; wandering = false; wanderT = 60f; alertT = -1; checkT = 0.5f; sr.color = Color.white; exitDir = Vector2.zero; exitWait = 0f; rb.simulated = true; shadow.enabled = true; Feed(at);
        }
        // Serbuan ke pos militer: Raid = menerobos gerbang tengah sampai dekat tank, lalu memburu tentara di sana; Rush = menyelinap
        // lewat celah kawat berduri dan menabrak pagar listrik, atau (rushGap >= 4) menabrak kawatnya dan tersangkut. Batal bila pemain sangat dekat atau terlalu lama.
        enum Plan { None, Raid, Rush }
        Plan plan; Vector2 raidAt; float planT; int rushGap;
        public bool Raiding => plan == Plan.Raid;
        public void Raid() { if (!CampModel.FenceOn) return; plan = Plan.Raid; raidAt = CampModel.RaidGoal; planT = 40f; lured = true; }
        public void Rush() { if (!CampModel.FenceOn || def.id == "tank") return; plan = Plan.Rush; rushGap = Random.value < 0.62f ? 4 + Random.Range(0, 60) : Random.Range(0, 4); planT = 16f; }
        public bool byAlly;                    // peluru terakhir dari tentara pos (Siege.Ally)
        public bool noLoot;                    // tidak menjatuhkan barang saat mati (zombie cutscene helikopter Chapter 2)
        public bool horde;                     // lahir dari serbuan pos militer: tidak menjatuhkan barang (serbuannya tidak ada habisnya)
        int stall; public bool Stalled => stall >= 4; // beberapa detik tidak maju (tersangkut bangkai mobil jauh di jalan tol)
        public void Warp(Vector2 p) { rb.position = p; transform.position = p; At = p; lastPos = p; stall = 0; knockVel = Vector2.zero; } // dipindah diam-diam di luar layar (CampCrowd)
        void PlanStep(Vector2 pos, Player pl, float dt)
        {
            if (plan == Plan.None) return; planT -= dt;
            if (planT <= 0f || (raidAt - pos).sqrMagnitude < 1.3f * 1.3f && plan == Plan.Raid || pl && !pl.Dead && ((Vector2)pl.transform.position - pos).sqrMagnitude < 3.2f * 3.2f) plan = Plan.None;
        }
        Cop CopTarget(Vector2 pos, Player pl)
        {
            if (plan == Plan.Rush) return null;
            if (plan == Plan.Raid) return Cop.Nearest(pos, 0.95f); // menyerbu lurus; hanya menyerang tentara yang benar-benar menghalangi
            if (!lured) return null;
            if (lureCop && lureCop.Alive) return lureCop;
            if (!PoliceStandoff.Scene && pl && !pl.Dead && ((Vector2)pl.transform.position - pos).sqrMagnitude < 6f * 6f) return null;
            return Cop.Nearest(pos, 24f);
        }

        // -------------------------------------------------------------- loop
        void Update()
        {
            At = transform.position;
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
            var cop = state == S.Chase ? CopTarget(pos, pl) : null;
            if (cop) { pp = cop.Pos; dist = Vector2.Distance(pos, pp); edge = dist - def.radius - Cop.Radius; toP = dist > 0.001f ? (pp - pos) / dist : Vector2.right; }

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
                    if (wire) { WireStep(dt); break; } // tersangkut di kawat berduri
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
                    if ((cop || !pl.Dead) && edge <= def.range && cooldownT <= 0) BeginWindUp(toP);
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
            var cop = CopTarget(rb.position, pl);
            if (cop)
            {
                Vector2 dc = cop.Pos - rb.position;
                if (dc.magnitude - def.radius - Cop.Radius <= def.range + 0.25f && Vector2.Angle(lockedDir, dc) <= 70f) cop.Hit(def.damage, rb.position);
                return;
            }
            if (!pl || pl.Dead) return;
            Vector2 d = (Vector2)pl.transform.position - rb.position;
            float edge = d.magnitude - def.radius - Balance.PlayerRadius;
            if (edge <= def.range + 0.2f && Vector2.Angle(lockedDir, d) <= 60f)
                pl.TakeDamage(new DamageInfo { amount = def.damage, from = rb.position, dir = d.normalized, knock = def.push });
        }

        int thinkN; Vector2 sep; bool sees, fresh = true; // tetangga & garis pandang diperiksa tiap 2 langkah fisika (25x per detik)
        void FixedUpdate()
        {
            if (state == S.Dead) return;
            if (Game.I.State != GameState.Playing || PoliceStandoff.Scene && !lured) { rb.linearVelocity = Vector2.zero; return; } // adegan polisi: zombie lain menunggu
            float dt = Time.fixedDeltaTime;
            if (wire) { if (state != S.Chase) WireFree(false); else { rb.linearVelocity = (wireAt - rb.position) * 7f + Random.insideUnitCircle * 0.5f; return; } }
            knockVel *= Mathf.Exp(-10f * dt);
            Vector2 desired = Vector2.zero, pos = rb.position;
            var pl = Player.I;
            PlanStep(pos, pl, dt); bool going = plan != Plan.None;
            var cop = state == S.Chase && pl ? CopTarget(pos, pl) : null;
            if (state == S.Chase && pl && (cop || going || !pl.Dead) && flinchT <= 0)
            {
                Vector2 pp = cop ? cop.Pos : plan == Plan.Raid ? raidAt : (Vector2)pl.transform.position;
                float dist = Vector2.Distance(pos, pp);
                Vector2 dir; bool think = --thinkN <= 0; if (think) thinkN = fresh ? Random.Range(1, 3) : 2; fresh = false;
                if (plan == Plan.Rush) dir = CampModel.RushDir(pos, rushGap);
                else if (cop || going) dir = CampModel.GateDir(pos, pp, gaitSeed > 50f, Mathf.Repeat(gaitSeed, 50f) / 50f); // langsung (anti-macet di bawah menyamping melewati mobil); di pos militer lewat gerbang tengah
                else if (dist < Balance.DirectChaseRange && Sees(pos, pp, think)) dir = (pp - pos).normalized;
                else
                {
                    dir = Level.I.flow.Dir(pos);
                    if (dir == Vector2.zero) dir = (pp - pos).normalized;
                }
                if (going && !cop && CampModel.FarRoad(pos)) { var fd = Level.I.flow.Dir(pos); if (fd.x < -0.2f) dir = fd; } // di jalan tol: ikuti jalur yang menghindari bangkai mobil & helikopter
                // separation
                if (think) sep = Crowd(pos);
                // anti-macet
                stuckT -= dt;
                if (stuckT <= 0)
                {
                    stall = (pos - lastPos).sqrMagnitude < 0.5f * 0.5f && dist > 4f ? stall + 1 : 0;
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
            else if (state == S.Dormant && pl && ((Vector2)pl.transform.position - pos).sqrMagnitude < 26f * 26f) desired = Wander(dt);
            rb.linearVelocity = desired + knockVel;
        }

        // Tetangga dicari lewat petak 1,6 unit yang diisi sekali per langkah fisika, bukan satu pencarian fisika per zombie.
        const int Cells = 2048; const float CellSize = 1.6f; static readonly int[] cellHead = new int[Cells]; static int[] cellNext = new int[256]; static Vector2[] cellPos = new Vector2[256]; static float[] cellR = new float[256];
        static float cellTime = -1f; static int cellN;
        static int CellOf(int x, int y) => (x * 73856093 ^ y * 19349663) & (Cells - 1);
        static void FillCells()
        {
            cellTime = Time.fixedTime; cellN = 0; System.Array.Clear(cellHead, 0, Cells); // 0 = kosong, isi = nomor + 1
            if (cellNext.Length < Alive.Count + 1) { int c = Alive.Count * 2; cellNext = new int[c]; cellPos = new Vector2[c]; cellR = new float[c]; }
            foreach (var e in Alive)
            {
                if (!e || e.wire || !e.rb.simulated) continue; var p = e.rb.position; int k = CellOf(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.y / CellSize));
                cellPos[cellN] = p; cellR[cellN] = e.def.radius + Balance.SeparationRadius; cellNext[cellN] = cellHead[k]; cellHead[k] = ++cellN;
            }
        }
        // dorongan menjauh dari tetangga; di kerumunan padat dihitung setara 8 tetangga
        static Vector2 Crowd(Vector2 pos)
        {
            if (cellTime != Time.fixedTime) FillCells();
            Vector2 s = Vector2.zero; int c = 0, cx = Mathf.FloorToInt(pos.x / CellSize), cy = Mathf.FloorToInt(pos.y / CellSize);
            for (int y = cy - 1; y <= cy + 1; y++)
                for (int x = cx - 1; x <= cx + 1; x++)
                    for (int i = cellHead[CellOf(x, y)]; i != 0; i = cellNext[i - 1])
                    {
                        float dx = pos.x - cellPos[i - 1].x, dy = pos.y - cellPos[i - 1].y, m = dx * dx + dy * dy, r = cellR[i - 1];
                        if (m > r * r || m < 1e-6f) continue; s.x += dx / m; s.y += dy / m; c++; // m < 1e-6: diri sendiri
                    }
            var b = Boss.I; if (b && !b.IsDead) { Vector2 d = pos - (Vector2)b.transform.position; float m = d.sqrMagnitude, r = Balance.BossRadius + Balance.SeparationRadius; if (m < r * r && m > 1e-6f) { s += d / m; c++; } }
            return c > 8 ? s * (8f / c) : s;
        }

        bool Sees(Vector2 a, Vector2 b, bool look) { if (look) sees = !Physics2D.Linecast(a, b, Layers.MoveMask); return sees; }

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
        // disambar pagar listrik (ElectricFence): kejang di tempat, terdorong mundur sedikit, kulit gosong bila mati. false = belum bisa disambar lagi
        public bool Shock(float amount, Vector2 from)
        {
            if (state == S.Dead || state == S.Emerge || shockT > 0.10f || scripted && PoliceStandoff.Scene) return false;
            bool heavy = def.id == "tank"; shockT = 0.60f; flinchT = Mathf.Max(flinchT, heavy ? 0.20f : 0.48f);
            if (state == S.Dormant) Activate(false);
            if (state == S.WindUp && !heavy) { if (tele) tele.Stop(); state = S.Chase; cooldownT = 0.4f; }
            var d = Pos - from; d = d.sqrMagnitude > 0.0004f ? d.normalized : Vector2.right; knockVel += d * (2.4f * def.knockMul);
            flashT = 0.05f; Hit3D(); hp -= amount; if (hp <= 0f) { charred = byAlly = true; Die(d); }
            return true;
        }

        public void TakeDamage(DamageInfo d)
        {
            if (state == S.Dead) return;
            bool tough = scripted && PoliceStandoff.Scene; if (tough) { d.amount *= 0.06f; d.knock = 0f; }
            bool ally = byAlly; byAlly = false; hp -= d.amount;
            if (!d.rapid || flashT <= 0f && Random.value < 0.15f) { flashT = 0.06f; Hit3D(); }
            bool stagger = !(ally && horde) || Siege.Stagger; // penyerbu pos tidak tersentak oleh tiap peluru tentara
            if (def.flinch && !d.explosion && !tough && stagger) flinchT = 0.08f;
            if (def.flinch && state == S.Chase && d.amount >= 8f && stagger) hurtAnimT = 0.2f;
            if (d.knock > 0) knockVel += d.dir.normalized * d.knock * def.knockMul * 10f;
            Vector2 p = transform.position;
            FX.I.BloodHit(p - d.dir * 0.2f, d.dir);
            FX.I.BloodSplat(p + d.dir * 0.4f, false, 0.3f);
            AudioManager.I.Play("sfx_hit_flesh", 0.55f, 0.12f, p);
            if (state == S.Dormant) Activate(true);
            if (hp <= 0) { byAlly = ally; Die(d.dir); }
        }

        static string DeathSfx(string id)
        {
            switch (id)
            {
                case "crawler": return "sfx_crawler_death";
                case "runner": return "sfx_runner_death";
                case "tank": return "sfx_tank_death";
                case "bloater": return "sfx_bloater_death";
                default: return "sfx_enemy_death";
            }
        }

        public void Kill() { if (state != S.Dead) Die(Random.insideUnitCircle.normalized, false); }

        void Die(Vector2 dir, bool reward = true)
        {
            state = S.Dead; if (aura) aura.enabled = false;
            Alive.Remove(this);
            if (tele) tele.Stop();
            col.enabled = false;
            hurtbox.enabled = false;
            Vector2 mv = rb.linearVelocity, sd = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector2.zero;
            bool fast = def.id == "runner" && mv.magnitude > 2f;
            float rs = Random.value;
            deathStyle = fast ? (rs < 0.7f ? 1 : 0) : rs < 0.55f ? 0 : rs < 0.8f ? 2 : 1;
            slideV = deathStyle == 1 ? mv * 0.5f + sd * 0.5f : sd * (def.id == "tank" ? 0.8f : 2.2f); // terdorong peluru / terbawa laju lari
            deathAng = Random.Range(80f, 96f); deathHit = false; deathT = 0f;
            draped = WireDie(); if (draped) { slideV = Vector2.zero; deathStyle = 1; }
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
            AudioManager.I.Play(DeathSfx(def.id), def.id == "tank" ? 1f : 0.8f, 0.1f, p); // suara mati beda per jenis
            AudioManager.I.Play("sfx_gore_splat", 0.5f, 0.1f, p);
            if (def.id == "tank") CameraRig.I.Shake(0.06f, 0.15f);
            if (!reward || horde && byAlly) return; // zombie serbuan yang dibunuh tentara / pagar listrik tidak memberi uang: serbuannya tak berujung
            Mission.I.OnEnemyKilled(this);
            if (horde || noLoot || Level.I && Level.I.Apocalypse) return; // serbuan kiamat: tanpa barang jatuh supaya tidak lag
            float wdrop = def.weaponDrop * (Level.I && (Level.I.Hospital || Level.I.Street) ? 2.5f : 1f); // chapter 2 mulai tanpa senjata: zombie lebih sering menjatuhkan senjata
            if (wdrop > 0 && Random.value < wdrop && Pickup.RandomWeapon(out var wid))
                Pickup.CreateWeapon(Level.I.transform, p + Random.insideUnitCircle * 0.3f, wid, true, p);
            else if (Random.value < def.dropChance)
                { var k = Pickup.RandomDrop(); Pickup.Create(Level.I.transform, p + Random.insideUnitCircle * 0.3f, k, k == PickupKind.Credit ? Random.Range(5, 11) : 0, true, p); }
        }

        // Zombie gendut pecah: isi perut hijau berhamburan, melukai pemain dan zombie di sekitarnya (bisa berantai).
        void BloaterBurst(Vector2 p)
        {
            FX.I.ExplosionFx(p);
            // genangan isi perut + cipratan asam HD (Tools/art/make_gore.ps1); sedikit darah merah di antaranya
            var gore = Art.Image("v3/monsters/gore_green", 64f, new Vector2(0.5f, 0.5f)); // 768 px = 3 unit
            if (gore) FX.I.Decal(gore, p, Random.Range(0, 360f), Order.Blood + 1, Random.Range(1.1f, 1.4f));
            for (int i = 0; i < 6; i++)
            {
                var acid = Art.Image("v3/monsters/acid_" + (i % 3), 58f, new Vector2(0.5f, 0.5f)); // 512 px = 2,2 unit
                var at = p + Random.insideUnitCircle * 1.8f;
                if (acid) FX.I.Decal(acid, at, Random.Range(0, 360f), Order.Blood + 1, Random.Range(0.55f, 1.0f));
            }
            for (int i = 0; i < 2; i++) FX.I.BloodSplat(p + Random.insideUnitCircle * 1.2f, false);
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

        void LateUpdate() { LateUpdate2D(); if (gameObject.activeSelf) Drive3D(Time.deltaTime); }

        void Show(Sprite s) { if (!ReferenceEquals(sr.sprite, s)) sr.sprite = s; }

        // Di luar layar: hanya irama langkah yang diteruskan, jadi saat masuk layar gerakannya sudah berjalan seperti biasa.
        // Roboh, kejang, makan mayat, dan keluar dari pintu selalu dihitung penuh.
        bool Far()
        {
            bool far = flat && View.On && shockT <= 0f && (state == S.Chase || state == S.Dormant && !feeding) && CameraRig.OffScreen(At);
            if (far != away) { away = far; bb.enabled = sorter.enabled = !far; }
            if (!far) return false;
            float spd = rb.linearVelocity.magnitude; bool moving = spd > 0.12f;
            float freq = def.id == "runner" ? 14f : def.id == "crawler" ? 12.5f : def.id == "tank" ? 5.5f : 7.5f;
            animPh += Time.deltaTime * (moving ? freq * Mathf.Clamp(spd / Mathf.Max(0.1f, def.speed), an != null ? 0.36f : 0.5f, 1.5f) : an != null ? 2.4f : 1.7f);
            return true;
        }

        // Animasi prosedural untuk skin pose tunggal: titik putar di telapak kaki.
        void LateUpdate2D()
        {
            if (!skin) return;
            if (Far()) return;
            float dt = Time.deltaTime;
            float face = sr.flipX ? -1f : 1f;
            float tilt = 0f, sy = 1f, bob = 0f, lay = 0f;
            bool runner = def.id == "runner", tank = def.id == "tank";
            bool crawler = def.id == "crawler", bloater = def.id == "bloater";
            if (state == S.Dead && bloater) { if (!corpsed) { corpsed = true; Pool(); } return; } // hancur tanpa mayat
            if (crawler && state == S.Dead)
            {
                // sudah di tanah: ambruk rata, tanpa berputar
                if (corpsed) return;
                deathT += dt;
                float q = Mathf.Clamp01(deathT / 0.3f);
                if (an != null) Show(an.attack[q < 0.5f ? 7 : 1]);
                sr.transform.localScale = new Vector3(1f + q * 0.06f, 1f - q * 0.35f, 1f);
                visual.localRotation = Quaternion.identity; tiltS = 0f;
                if (View.On) { sr.transform.localRotation = Billboard.Pose(0f, q); bb.roll = 0f; bb.lay = q; }
                if (deathT >= 0.35f) ToCorpse();
                return;
            }
            if (state == S.Dead)
            {
                // Roboh realistis (diputar di bidang gambar, bukan sumbu tegak): tersentak kena peluru -> lutut lemas ->
                // jatuh makin cepat (gravitasi) sambil rebah ke tanah -> menghantam tanah, memantul kecil, lalu diam jadi mayat.
                if (corpsed) return;
                deathT += dt;
                Slide(dt);
                float T = deathT / (tank ? 1.35f : 1f), side = deathStyle == 1 ? -face : face, jolt = deathStyle == 1 ? -0.5f : 1f;
                float a0 = 0.09f, a1 = deathStyle == 2 ? 0.44f : 0.22f, a2 = a1 + (deathStyle == 2 ? 0.3f : 0.34f);
                if (T >= a0 && an != null) Show(skin); // pose lemas
                if (T < a0) { float q = T / a0; tilt = face * 10f * jolt * Mathf.Sin(q * 1.571f); sy = 1f + 0.05f * q; }
                else if (T < a1)
                {
                    float q = Mathf.SmoothStep(0f, 1f, (T - a0) / (a1 - a0));
                    tilt = face * 10f * jolt * (1f - q) + side * 14f * q; sy = 1f + 0.05f * (1f - q) - (deathStyle == 2 ? 0.4f : 0.12f) * q;
                }
                else if (T < a2)
                {
                    float q = (T - a1) / (a2 - a1), g = q * q;
                    tilt = side * Mathf.Lerp(14f, deathAng, g); lay = g; sy = Mathf.Lerp(deathStyle == 2 ? 0.6f : 0.88f, 1f, q);
                }
                else
                {
                    if (!deathHit) { deathHit = true; if (draped) FX.I.BloodSplat(transform.position, true); else FallImpact(side * deathAng); }
                    float u = T - a2, e = Mathf.Exp(-u * 9f);
                    tilt = side * (deathAng + 6f * e * Mathf.Sin(u * 26f)); lay = 1f - 0.1f * e * Mathf.Abs(Mathf.Sin(u * 18f));
                    if (u > 0.4f) { tiltS = side * deathAng; Apply(tiltS, 1f, 1f); ToCorpse(); return; }
                }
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
                        Show(an.attack[Mathf.Min(3, (int)(k * 4f))]); tilt = face * 5f * k;
                    }
                    else if (state == S.Strike || state == S.Recover)
                    {
                        float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.recover));
                        Show(an.attack[4 + Mathf.Min(3, (int)(k * 4f))]); tilt = -face * 8f * (1f - k);
                    }
                    else if (state == S.Dormant && feeding)
                    {
                        // mengunyah: frame ancang-ancang (badan membungkuk) bolak-balik, kepala menyentak, badan jongkok
                        int k = (int)(Time.time * 4.5f + gaitSeed) % 4; Show(an.attack[k == 3 ? 2 : k + 1]);
                        tilt = -face * (crawler ? 4f : 20f) + Mathf.Sin(Time.time * 9f + gaitSeed) * 2.5f;
                        sy = (crawler ? 0.95f : 0.84f) + 0.03f * Mathf.Sin(Time.time * 9f + gaitSeed);
                        feedT -= dt;
                        if (feedT <= 0f)
                        {
                            feedT = Random.Range(1.4f, 3.4f);
                            var pl = Player.I;
                            if (pl && Vector2.Distance(pl.transform.position, feedAt) < 16f)
                            {
                                FX.I.BloodHit(feedAt + Random.insideUnitCircle * 0.3f, Random.insideUnitCircle.normalized);
                                AudioManager.I.Play("sfx_gore_splat", 0.22f, 0.15f, feedAt, 0.8f);
                            }
                        }
                    }
                    else
                    {
                        var cyc = moving ? an.walk : an.idle;
                        Show(cyc[(int)(animPh / (2f * Mathf.PI) * cyc.Length) % cyc.Length]);
                        if (moving && state == S.Chase)
                        {
                            // condong sebanding laju + hentakan tiap langkah (2 langkah per siklus) + terhuyung acak khas zombie
                            float pace = Mathf.Clamp01(spd / Mathf.Max(0.1f, def.speed));
                            float lean = runner ? 9f : tank || bloater ? 2.5f : 4f, pulse = runner ? 2.6f : tank ? 1.6f : 2f;
                            float stag = crawler ? 0f : (Mathf.PerlinNoise(Time.time * (runner ? 1.4f : 0.7f), gaitSeed) - 0.5f) * (runner ? 4f : tank ? 3f : 7f);
                            tilt = -face * (lean * (0.5f + 0.5f * pace) + Mathf.Cos(2f * animPh) * pulse) + stag;
                            sy = 1f - Mathf.Abs(Mathf.Cos(animPh)) * (tank ? 0.02f : 0.012f); // badan sedikit memendek saat kaki menapak
                        }
                        else if (!moving) tilt = (Mathf.PerlinNoise(Time.time * 0.5f, gaitSeed) - 0.5f) * 4f; // berdiri goyah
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
            if (shockT > 0f)
            {   // kejang: badan menegang, tangan tersentak, gemetar cepat; kebiruan terkena kilat
                shockT -= dt; float q = Mathf.Clamp01(shockT / 0.25f); bool on = (int)(Time.time * 26f + gaitSeed) % 2 == 0;
                if (state != S.Dead)
                {
                    if (an != null) Show(an.attack[on ? 2 : 1]); tiltS += (Random.value - 0.5f) * 16f * q; tilt = face * -7f * q; sy = 1f + (on ? 0.045f : -0.02f) * q; bob += Random.value * 0.035f * q;
                    sr.color = shockT <= 0f ? Color.white : Color.Lerp(Color.white, on ? new Color(0.55f, 0.78f, 1f) : new Color(0.30f, 0.34f, 0.42f), 0.8f * q);
                }
            }
            if (state == S.Dead && charred) sr.color = new Color(0.36f, 0.34f, 0.34f);
            // perpindahan antar-pose (jalan -> ancang-ancang -> serang) dihaluskan; roboh saat mati tetap langsung
            tiltS = state == S.Dead ? tilt : Mathf.LerpAngle(tiltS, tilt, 1f - Mathf.Exp(-16f * dt));
            Apply(tiltS, lay, sy);
            var off = state == S.Emerge && exitDir != Vector2.zero ? -exitDir * (exitIn * Mathf.SmoothStep(0f, 1f, t / ExitTime)) : Vector2.zero; // digambar dari balik pintu
            var va = new Vector3(off.x, feetY + bob + off.y, 0); if (va != visAt) visual.localPosition = visAt = va;
        }

        // condong/roboh diputar pada sumbu hadap gambar; di kamera 3D sumbu z tanah = sumbu tegak (dulu bikin "berputar")
        void Apply(float roll, float lay, float sy)
        {
            if (!flat) { bb.roll = roll; bb.lay = lay; return; } // model 3D: gambar 2D-nya mati, tidak perlu diputar
            if (View.On) { visual.localRotation = Quaternion.identity; sr.transform.localRotation = Billboard.Pose(roll, lay); bb.roll = roll; bb.lay = lay; }
            else { visual.localRotation = Quaternion.Euler(0, 0, roll); bb.roll = 0f; bb.lay = 0f; }
            sr.transform.localScale = new Vector3(2f - sy, sy, 1f); // squash pada sumbu badan
        }

        // badan terseret sisa dorongan peluru / laju lari, berhenti di tembok
        void Slide(float dt)
        {
            if (slideV.sqrMagnitude < 0.0004f) return;
            var step = slideV * dt; Vector2 p = transform.position;
            if (Physics2D.Raycast(p, step.normalized, step.magnitude + 0.25f, Layers.WallMask)) slideV = Vector2.zero;
            else transform.position = p + step;
            slideV *= Mathf.Exp(-(deathHit ? 9f : 4.5f) * dt);
        }

        // badan menghantam tanah: debu, genangan darah di bawah kepala/badan, suara jatuh
        void FallImpact(float roll)
        {
            Vector2 p = (Vector2)transform.position + new Vector2(0f, feetY);
            float len = sr.sprite ? sr.sprite.bounds.size.y : 1.4f, r = roll * Mathf.Deg2Rad;
            var axis = new Vector2(-Mathf.Sin(r), Mathf.Cos(r)); // arah kepala saat rebah
            FX.I.Dust(p + axis * len * 0.45f);
            if (def.id == "tank") { FX.I.Dust(p + axis * len * 0.8f); CameraRig.I.Shake(0.1f, 0.2f); }
            FX.I.BloodSplat(p + axis * len * 0.7f, true);
            FX.I.BloodSplat(p + axis * len * 0.35f, false, 0.7f);
            AudioManager.I.Play("sfx_body_fall", def.id == "tank" ? 0.9f : 0.55f, 0.12f, p, def.id == "tank" ? 0.7f : 1f);
        }

        void ToCorpse()
        {
            if (!this || !gameObject.activeSelf) return;
            corpsed = true;
            if (Corpse3DNow()) { sr.transform.localScale = Vector3.one; bb.roll = 0f; bb.lay = 0f; Pool(); return; }
            var corpse = FX.I.Decal(sr.sprite, visual.position, skin ? tiltS : 0f, Order.Corpse, visual.localScale.x, charred ? new Color(0.30f, 0.28f, 0.28f) : skin ? new Color(0.72f, 0.7f, 0.7f) : (Color?)null);
            sr.transform.localScale = Vector3.one; bb.roll = 0f; bb.lay = 0f;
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
