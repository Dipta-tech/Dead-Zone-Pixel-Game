using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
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
        public bool rapid;       // tembakan beruntun (minigun): kedip putih dijarangkan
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
        // Mode 3D: gerbang geser pejal (StreetModel: rangka, jaring kawat / pelat baja, kawat silet). Dua daunnya berjalan di rel yang
        // dipasang sedikit di depan muka gedung, jadi saat terbuka menyusuri dinding luar dan tidak pernah masuk ke bangunan.
        GameObject root3d;
        readonly List<Transform> leaves = new List<Transform>();
        readonly List<float> leafSign = new List<float>();
        readonly List<Vector3> leafHome = new List<Vector3>();
        readonly List<float> leafRun = new List<float>();
        readonly List<SpriteRenderer> halos = new List<SpriteRenderer>();
        float baseAngle;
        int slideSide; // sisi muka gedung tempat rel dipasang (+1/-1 pada sumbu tegak lurus gerbang)
        public const float PlaneGap = 0.32f;

        public bool BlocksPath => lockCount > 0 || (kind != DoorKind.Auto && !unlockedByKey);
        public Vector2 Center => Bounds.center;

        // Bidang geser: sel lorong di samping bukaan yang sepanjang dinding luarnya kosong. side = arah, face = koordinat muka dinding,
        // strip = sel yang dilewati daun (dikosongkan dari mobil, lampu jalan, puing oleh CityBuilder).
        public static bool SlidePlan(Level lv, List<Vector2Int> cells, bool vertical, out int side, out float face, List<Vector2Int> strip)
        {
            int n = cells.Count, run = (n + 1) / 2; var o = cells[0];
            foreach (int s in vertical ? new[] { 1, -1 } : new[] { -1, 1 })
                for (int k = 1; k <= 4; k++)
                {
                    Vector2Int Cell(int a, int d) => vertical ? new Vector2Int(o.x + s * d, o.y + a) : new Vector2Int(o.x + a, o.y + s * d);
                    bool Wall(Vector2Int c) { char q = lv.At(c.x, c.y); return q == '#' || q == ' '; }
                    if (Wall(Cell(-1, k))) continue; // masih di samping gedung
                    bool ok = true; strip.Clear();
                    for (int i = 0; i < run && ok; i++)
                        foreach (int a in new[] { -1 - i, n + i })
                        {
                            var c = Cell(a, k); if (Level.IsSolidChar(lv.At(c.x, c.y)) || !Wall(Cell(a, k - 1))) ok = false; strip.Add(c);
                        }
                    if (!ok) break;
                    int edge = (vertical ? o.x : o.y) + s * k; side = s; face = s > 0 ? edge : edge + 1; return true;
                }
            side = vertical ? 1 : -1; face = (vertical ? o.x : o.y) + 0.5f - side * PlaneGap; strip.Clear(); return false;
        }

        public static Door Create(Level lv, Transform parent, List<Vector2Int> cells, bool vertical, DoorKind kind)
        {
            var go = new GameObject("Door " + kind);
            go.transform.SetParent(parent, false);
            go.layer = Layers.Wall;
            var d = go.AddComponent<Door>();
            d.cells = cells; d.vertical = vertical; d.kind = kind;
            var a = cells[0]; var b = cells[cells.Count - 1];
            d.Bounds = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x) + 1, Mathf.Max(a.y, b.y) + 1);
            Vector3 shift = Vector3.zero;
            if (Level.City)
            {
                SlidePlan(lv, cells, vertical, out d.slideSide, out float face, new List<Vector2Int>());
                var c0 = d.Bounds.center; float plane = face + d.slideSide * PlaneGap;
                d.Bounds.center = vertical ? new Vector2(plane, c0.y) : new Vector2(c0.x, plane);
                shift = d.Bounds.center - c0;
            }
            go.transform.position = d.Bounds.center;
            d.col = go.AddComponent<BoxCollider2D>();
            d.col.size = vertical ? new Vector2(0.6f, d.Bounds.height) : new Vector2(d.Bounds.width, 0.6f);
            var spr = Level.City
                ? Art.Strip("v3/city/gate", 32f, 16)[kind == DoorKind.Auto ? 1 : kind == DoorKind.Red ? 2 : 3] // pagar kawat / gerbang baja merah / biru
                : Art.Frame("door", kind == DoorKind.Auto ? 1 : kind == DoorKind.Red ? 2 : 3);
            foreach (var c in cells)
            {
                var sr = Art.MakeSprite("slab", go.transform, spr, Order.Door);
                sr.transform.position = (Vector3)Level.Center(c.x, c.y) + shift;
                if (vertical) sr.transform.rotation = Quaternion.Euler(0, 0, 90);
                d.slabs.Add(sr);
                d.slabHome.Add(sr.transform.localPosition);
            }
            d.Build3D();
            if (kind != DoorKind.Auto)
            {
                d.lamp = LightKit.Make("DoorLamp", go.transform, Light2D.LightType.Point);
                d.lamp.color = kind == DoorKind.Red ? new Color(1f, 0.3f, 0.3f) : new Color(0.3f, 0.5f, 1f);
                d.lamp.pointLightOuterRadius = 3f; d.lamp.intensity = 0.7f;
            }
            return d;
        }

        void Build3D()
        {
            if (!Level.City) return;
            root3d = new GameObject("Gate3D");
            root3d.transform.SetParent(transform, false);
            baseAngle = vertical ? 90f : 0f;
            int n = cells.Count;
            int nl = n >= 2 ? n / 2 : n, nr = n - nl;
            Vector2 a = vertical ? new Vector2(Bounds.center.x, Bounds.yMin) : new Vector2(Bounds.xMin, Bounds.center.y);
            Vector2 b = vertical ? new Vector2(Bounds.center.x, Bounds.yMax) : new Vector2(Bounds.xMax, Bounds.center.y);
            Vector2 along = (b - a).normalized, back = vertical ? new Vector2(-slideSide, 0f) : new Vector2(0f, -slideSide); // back = menjauh dari ruangan, ke mulut lorong
            var face = Quaternion.Euler(0, 0, baseAngle); int arm = vertical ? -slideSide : slideSide;
            var rail = CarModel.Part(root3d.transform, "rail", StreetModel.Rail(n, Mathf.Max(nl, nr)), CarModel.Mat, Order.Blood + 1);
            rail.position = a; rail.rotation = face;
            for (int side = 0; side < (nr > 0 ? 2 : 1); side++)
            {
                var pv = new GameObject(side == 0 ? "LeafA" : "LeafB").transform;
                pv.SetParent(root3d.transform, false);
                pv.position = side == 0 ? a : b;
                pv.rotation = face;
                var mesh = StreetModel.Leaf(kind, side == 0 ? nl : nr, side == 1);
                CarModel.Part(pv, "leaf", mesh, CarModel.Mat, Order.Wall + 1);
                CarModel.Part(pv, "shadow", mesh, CarModel.ShadowMat, Order.Blood + 1);
                leaves.Add(pv); leafSign.Add(side == 0 ? -1f : 1f); leafHome.Add(pv.localPosition); leafRun.Add((side == 0 ? nl : nr) - StreetModel.LeafLip);
                var post = CarModel.Part(root3d.transform, "post", StreetModel.Post(kind, arm), CarModel.Mat, Order.Wall + 1);
                post.position = (side == 0 ? a + along * 0.2f : b - along * 0.2f) + back * StreetModel.PostBack; post.rotation = face;
                CarModel.Part(post, "shadow", StreetModel.Post(kind, arm), CarModel.ShadowMat, Order.Blood + 1);
                var halo = Art.MakeSprite("halo", post, Art.SoftGlow, Order.Overhead, Art.Additive);
                halo.transform.localPosition = new Vector3(0, 0, -StreetModel.PostLampH); halo.transform.localScale = Vector3.one * 1.2f;
                halos.Add(halo);
            }
            root3d.SetActive(false);
        }

        // Huruf besar corridor. Gerbang melintang: pelat di tiap daun. Gerbang membujur terlihat dari samping, jadi papannya berdiri menghadap kamera.
        public string mark; // huruf corridor di gerbang ini (juga tampil di peta)
        public void Mark(string s)
        {
            mark = s;
            if (string.IsNullOrEmpty(s) || !root3d) return;
            if (!vertical)
            {
                for (int i = 0; i < leaves.Count; i++)
                {
                    float half = cells.Count * 0.25f; var t = CarModel.Part(leaves[i], "mark", StreetModel.MarkPlate(s, kind), CarModel.Mat, Order.Wall + 2);
                    t.localPosition = new Vector3(i == 0 ? half : -half, -0.09f, 0f);
                }
                return;
            }
            foreach (float y in new[] { Bounds.yMin + 0.1f, Bounds.yMax - 0.1f })
            {
                var t = CarModel.Part(root3d.transform, "mark", StreetModel.MarkSign(s), CarModel.Mat, Order.Wall + 2);
                t.position = new Vector2(Bounds.center.x - slideSide * 1.25f, y); t.rotation = Quaternion.identity;
                CarModel.Part(t, "shadow", StreetModel.MarkSign(s), CarModel.ShadowMat, Order.Blood + 1);
            }
        }

        void Update3D()
        {
            bool on = View.On && root3d;
            if (root3d && root3d.activeSelf != on) root3d.SetActive(on);
            if (!on) return;
            // berat: mulai pelan, melaju, lalu memantul sedikit di penahan ujung rel
            float k = Mathf.SmoothStep(0f, 1f, anim); if (open) k -= Mathf.Max(0f, Mathf.Sin((anim - 0.8f) * 5f * Mathf.PI)) * 0.02f;
            var axis = vertical ? Vector3.up : Vector3.right;
            for (int i = 0; i < leaves.Count; i++) leaves[i].localPosition = leafHome[i] + axis * (leafSign[i] * leafRun[i] * k);
            // lampu di puncak tiang: berdenyut saat terkunci, tenang saat boleh lewat
            var c = StreetModel.LampColor(kind); c.a = BlocksPath ? 0.4f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 2.6f)) : 0.45f;
            foreach (var h in halos) { h.color = c; h.transform.rotation = View.Upright; }
        }

        static bool Near(Vector2 p, Rect r, float dist)
        {
            // Mathf.Max dengan 3 angka membuat array sementara; di sini dipanggil ribuan kali per frame
            float dx = Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax));
            float dy = Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax));
            return dx * dx + dy * dy <= dist * dist;
        }

        bool EnemyNear(float dist)
        {
            var b = Bounds; foreach (var e in Enemy.Alive)
                if (e.Active && Near(e.At, b, dist)) return true;
            return false;
        }

        static readonly Collider2D[] occBuf = new Collider2D[1];
        bool Occupied()
        {
            var size = vertical ? new Vector2(0.9f, Bounds.height) : new Vector2(Bounds.width, 0.9f);
            // hanya collider badan (bukan hurtbox trigger) yang dihitung menghalangi pintu
            var filter = new ContactFilter2D { useLayerMask = true, layerMask = (1 << Layers.Player) | (1 << Layers.Enemy), useTriggers = false };
            return Physics2D.OverlapBox(Bounds.center, size, 0, filter, occBuf) > 0;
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
                if (kind == DoorKind.Auto) want = Near(pp, Bounds, 2.8f) || EnemyNear(2f);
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
                            HUD.I?.Toast(red ? "BUTUH KARTU AKSES LV 1" : "BUTUH KARTU AKSES LV 2", red ? UIKit.Red : UIKit.Blue);
                        }
                    }
                    want = unlockedByKey && (Near(pp, Bounds, 2.8f) || EnemyNear(2f));
                }
            }
            if (want) closeTimer = 1f; else closeTimer -= Time.deltaTime;
            bool passable = kind == DoorKind.Auto || unlockedByKey; // pintu kartu tetap tertutup sebelum kartunya didapat
            bool target = !locked && passable && (want || closeTimer > 0 || Occupied());
            if (locked && open && Occupied()) target = true; // jangan menjepit
            if (target != open)
            {
                open = target;
                if (Vector2.Distance(pp, Bounds.center) < 12f) AudioManager.I.Play(Level.City ? "sfx_gate_slide" : "sfx_door_open", 0.8f, 0.04f, Bounds.center);
                Level.I.MarkFlowDirty();
            }
            bool g3 = View.On && root3d;
            anim = Mathf.MoveTowards(anim, open ? 1 : 0, Time.deltaTime / (g3 ? 0.7f : 0.25f));
            bool solid = !open || (g3 && anim < 0.3f); // daun harus sudah menyingkir sebelum bisa dilewati
            if (col.enabled != solid) col.enabled = solid;
            int n = slabs.Count;
            for (int i = 0; i < n; i++)
            {
                float side = i < n / 2 ? -1f : 1f;
                var axis = vertical ? Vector3.up : Vector3.right;
                slabs[i].transform.localPosition = slabHome[i] + axis * side * anim * (n / 2f);
                slabs[i].enabled = !g3 && (Level.City || anim < 0.99f);
            }
            Update3D();
            if (lamp) lamp.intensity = unlockedByKey ? 0.25f : 0.7f + Mathf.Sin(Time.time * 4f) * 0.15f;
        }
    }

    // ------------------------------------------------------------ barel peledak
    // Drum minyak merah HD (Tools/art/PropsHD.cs) yang "berdiri" menghadap kamera seperti karakter,
    // dengan bayangan di tanah dan urutan gambar mengikuti posisi Y. Rusak (penyok, bocor) saat ditembak.
    public class Barrel : MonoBehaviour, IDamageable
    {
        float hp = Balance.BarrelHP;
        bool dead;
        SpriteRenderer sr; MeshFilter m3;
        static Sprite Drum(int i) => Art.Image("v3/city/oildrum" + i, 30f, new Vector2(0.5f, 24f / 128f)) ?? Art.Frame("barrel", i);

        public static Barrel Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Barrel");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Prop;
            var b = go.AddComponent<Barrel>();
            var sh = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.6f);
            sh.transform.localScale = new Vector3(0.8f, 0.42f, 1f);
            b.sr = Art.MakeSprite("sprite", go.transform, Drum(0), Order.Prop);
            go.AddComponent<Billboard>().target = b.sr.transform;
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = new[] { b.sr }; ds.feet = go.transform;
            var c = go.AddComponent<CircleCollider2D>();
            c.radius = 0.42f;
            // tong 3D sungguhan (Item3D.Barrel); gambar datar hanya cadangan saat bukan kamera 3D
            var t3 = Item3D.Put(go.transform, "Barrel3D", Item3D.Barrel(false), Order.Prop);
            t3.rotation = Item3D.Upright(Random.Range(0f, 360f)); t3.localScale = Vector3.one * 1.05f;
            b.m3 = t3.GetComponent<MeshFilter>(); go.AddComponent<Only3D>().Bind(t3.GetComponent<Renderer>(), b.sr);
            return b;
        }

        public void TakeDamage(DamageInfo d)
        {
            if (dead) return;
            hp -= d.amount;
            sr.sprite = Drum(1);
            if (m3) m3.sharedMesh = Item3D.Barrel(true);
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
        // Model 3D: kotak dari sisi-sisi sprite HD (Tools/art/ItemsHD.cs) dengan tutup berengsel di belakang.
        const float W = 0.9375f, D = 0.625f, HB = 0.40625f, HL = 0.15625f; // ukuran = gambar / 256 px per unit
        static readonly Quaternion Stand = Quaternion.Euler(-90f, 0f, 0f);   // depan/belakang: berdiri tegak
        static readonly Quaternion StandSide = Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(-90f, 0f, 0f);
        SortingGroup group;
        Transform lid;
        SpriteRenderer lidTop, lidInner, shine;
        float openT = -1f;

        static SpriteRenderer Face(Transform parent, string img, Vector3 pos, Quaternion rot, Vector2 pivot, int order)
        {
            var r = Art.MakeSprite(img, parent, Art.Image("v3/city/chest_" + img, 64f, pivot), order, Art.LitDown);
            r.transform.localPosition = pos; r.transform.localRotation = rot;
            return r;
        }

        public static Crate Create(Transform parent, Vector2 pos)
        {
            var go = new GameObject("SupplyCrate");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Prop;
            var c = go.AddComponent<Crate>();
            var sh = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.65f);
            sh.transform.localPosition = new Vector3(0.05f, -0.06f, 0);
            sh.transform.localScale = new Vector3(0.95f, 0.66f, 1f);

            var box = new GameObject("Chest").transform;
            box.SetParent(go.transform, false);
            c.group = box.gameObject.AddComponent<SortingGroup>();
            Vector2 bottom = new Vector2(0.5f, 0f), mid = new Vector2(0.5f, 0.5f);
            Face(box, "side", new Vector3(-W / 2, 0, 0), StandSide, bottom, 0);
            Face(box, "side", new Vector3(W / 2, 0, 0), StandSide, bottom, 0);
            Face(box, "inside", new Vector3(0, 0, -HB), Quaternion.identity, mid, 1);
            Face(box, "front", new Vector3(0, -D / 2, 0), Stand, bottom, 2);
            c.lid = new GameObject("Lid").transform;
            c.lid.SetParent(box, false);
            c.lid.localPosition = new Vector3(0, D / 2, -HB);       // engsel di tepi belakang
            Face(c.lid, "lid_side", new Vector3(-W / 2, -D / 2, 0), StandSide, bottom, 4);
            Face(c.lid, "lid_side", new Vector3(W / 2, -D / 2, 0), StandSide, bottom, 4);
            Face(c.lid, "lid_front", new Vector3(0, -D, 0), Stand, bottom, 5);
            c.lidTop = Face(c.lid, "lid_top", new Vector3(0, -D / 2, -HL), Quaternion.identity, mid, 6);
            c.lidInner = Face(c.lid, "lid_inner", new Vector3(0, -D / 2, 0), Quaternion.identity, mid, 6);
            c.lidInner.enabled = false;
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.9f, 0.9f);
            return c;
        }

        void LateUpdate()
        {
            group.sortingOrder = DepthSort.OrderFor(transform.position.y) - 1;
            if (openT < 0f || openT > 1.2f) return;
            openT += Time.deltaTime;
            // tutup terayun ke belakang, sedikit memantul di akhir
            float k = Mathf.Clamp01(openT / 0.5f), q = k - 1f;
            float ang = 112f * (1f + 2.4f * q * q * q + 1.4f * q * q);
            lid.localRotation = Quaternion.Euler(ang, 0, 0);
            // sisi dalam tutup terlihat setelah tutup melewati garis pandang kamera
            bool inner = ang > 90f - (View.On ? View.TiltDeg : 0f);
            lidTop.enabled = !inner; lidInner.enabled = inner;
            if (shine) { shine.color = new Color(1f, 0.82f, 0.4f, 0.75f * Mathf.Clamp01(1.15f - openT)); if (openT > 1.15f) Destroy(shine.gameObject); }
        }

        public void Open(Vector2 towards)
        {
            if (opened) return;
            opened = true;
            openT = 0f;
            shine = Art.MakeSprite("shine", group.transform, Art.Frame("glow", 0), 3, Art.Additive);
            shine.transform.localPosition = new Vector3(0, 0, -HB - 0.03f);
            shine.transform.localScale = new Vector3(0.8f, 0.6f, 1f);
            shine.color = new Color(1f, 0.82f, 0.4f, 0.75f);
            AudioManager.I.Play("sfx_crate_open");
            Vector2 p = transform.position;
            var dir = (towards - p).normalized;
            int n = Random.Range(2, 4);
            bool weaponGiven = false;
            for (int i = 0; i < n; i++)
            {
                var spot = p + dir * 1.0f + new Vector2(-dir.y, dir.x) * (i - (n - 1) * 0.5f) * 0.7f;
                // 35% peti berisi senjata, hanya yang belum dimiliki; selain itu item biasa
                if (!weaponGiven && Random.value < 0.35f && Pickup.RandomWeapon(out var wid))
                {
                    weaponGiven = true;
                    Pickup.CreateWeapon(transform.parent, spot, wid, true, p);
                    continue;
                }
                var k = Pickup.RandomDrop();
                Pickup.Create(transform.parent, spot, k, k == PickupKind.Credit ? Random.Range(30, 61) : 0, true, p);
            }
        }
    }

    // ------------------------------------------------------------------ pickup
    public enum PickupKind { Health, Armor, Ammo, Credit, RedKey, BlueKey, BigHealth, Grenade, Weapon, Supply, ArmorMax }

    public class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        public int amount;
        public WeaponId weapon;
        public bool ownedOnly; float nextHint; // supply peluru yang hanya bisa diambil bila senjatanya sudah dimiliki (peluru M60 di pos militer)
        SpriteRenderer sr; Billboard bb; float sway = 36f, lift = 0.24f;
        Vector2 home, popFrom;
        float t, pop = 1f;
        bool taken;
        // senjata berat (M60): berkilau merah terang, aura berdenyut, pilar cahaya, kilatan bintang di badan senjata
        SpriteRenderer hvGlow, hvAura, hvRim, hvBeam; SpriteRenderer[] hvSparks; Light2D hvLight;

        // Drop acak dari zombie/peti: amunisi 34%, medkit 24%, medkit besar 8%, armor 10%, granat 10%, credit 14%.
        public static PickupKind RandomDrop()
        {
            float r = Random.value;
            if (r < 0.50f) return PickupKind.Ammo;
            if (r < 0.68f) return PickupKind.Health;
            if (r < 0.74f) return PickupKind.BigHealth;
            if (r < 0.83f) return PickupKind.Armor;
            if (r < 0.92f) return PickupKind.Grenade;
            return PickupKind.Credit;
        }

        // Drop bergambar senjata SELALU senjata sungguhan yang belum dimiliki. Kalau semua sudah punya /
        // sudah tergeletak di peta: false, dan pemanggil menjatuhkan item biasa (kotak peluru dll.).
        public static bool RandomWeapon(out WeaponId w) => RandomMissingWeapon(out w);

        // Senjata acak yang belum dimiliki pemain dan belum tergeletak di peta.
        public static bool RandomMissingWeapon(out WeaponId w)
        {
            var run = Game.I.run;
            var opts = new List<WeaponId>();
            for (int i = 1; i < Balance.Weapons.Length; i++)
            {
                var id = (WeaponId)i;
                if (run.Owns(id) || id == WeaponId.M60) continue; // M60 hanya ada di ujung zona pembantaian
                bool onMap = false;
                foreach (var p in Active)
                    if (p && Level.I && p.transform.IsChildOf(Level.I.transform) && p.kind == PickupKind.Weapon && p.weapon == id) onMap = true;
                if (!onMap) opts.Add(id);
            }
            w = WeaponId.Pistol;
            if (opts.Count == 0) return false;
            w = opts[Random.Range(0, opts.Count)];
            return true;
        }

        public static readonly List<Pickup> Active = new List<Pickup>();
        internal static void ResetStatics() { Active.Clear(); }
        void OnEnable() => Active.Add(this);
        void OnDisable() => Active.Remove(this);

        static Sprite SpriteFor(PickupKind kind, WeaponId w)
        {
            switch (kind)
            {
                case PickupKind.Health: return Drop("medkit", 150f);
                case PickupKind.BigHealth: return Drop("medkit_big", 128f);
                case PickupKind.Armor: return Drop("vest", 150f);
                case PickupKind.ArmorMax: return Drop("vest", 110f);
                case PickupKind.Ammo: return Drop("ammo", 160f);
                case PickupKind.Supply: return Drop(w == WeaponId.Shotgun ? "ammo_shotgun" : w == WeaponId.Sniper ? "ammo_sniper" : "ammo", 112f);
                case PickupKind.Grenade: return Drop("grenade", 170f);
                case PickupKind.Weapon: return Art.Image("v2/gun_" + Balance.Weapons[(int)w].key, 48f, new Vector2(0.5f, 0f));
                case PickupKind.Credit: return Drop("cash", 170f);
                case PickupKind.RedKey: return Drop("key_red", 150f);
                default: return Drop("key_blue", 150f);
            }
        }

        // gambar item HD (Tools/art/ItemsHD.cs), titik tumpu di bawah karena item berdiri; pxPerUnit = piksel gambar per unit
        static Sprite Drop(string n, float pxPerUnit) => Art.Image("v3/city/drop_" + n, pxPerUnit / 4f, new Vector2(0.5f, 0f));

        public static Pickup CreateWeapon(Transform parent, Vector2 pos, WeaponId w, bool popOut, Vector2? from = null)
        {
            var p = Create(parent, pos, PickupKind.Weapon, 0, popOut, from, w);
            return p;
        }

        public static Pickup Create(Transform parent, Vector2 pos, PickupKind kind, int amount, bool popOut, Vector2? from = null, WeaponId weapon = WeaponId.Pistol)
        {
            var go = new GameObject("Pickup " + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.layer = Layers.Trigger;
            var p = go.AddComponent<Pickup>();
            p.kind = kind; p.amount = amount; p.home = pos; p.weapon = weapon;
            p.popFrom = from ?? pos;
            p.pop = popOut ? 0f : 1f;
            p.t = Random.value * 3f;
            // Item berdiri menghadap kamera (bukan rebah di tanah, yang terlihat gepeng dari kamera miring),
            // melayang sedikit di atas bayangannya dan terurut dengan karakter.
            bool gun = kind == PickupKind.Weapon;
            var shadow = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            shadow.color = new Color(0, 0, 0, 0.6f);
            shadow.transform.localScale = new Vector3(gun ? 0.75f : 0.42f, 0.22f, 1f);
            p.sr = Art.MakeSprite("sprite", go.transform, SpriteFor(kind, weapon), Order.Pickup, Art.Unlit);
            (p.bb = go.AddComponent<Billboard>()).target = p.sr.transform;
            var sorted = new List<SpriteRenderer> { p.sr };
            var offs = new List<int> { 0 };
            // gambar lama + ketebalan sungguhan: lapisan gelap bertumpuk ke belakang, terlihat sebagai sisi tebal saat barang
            // bergoyang kiri-kanan (animasi melayang seperti model 3D); kartu akses & granat diperbesar supaya jelas
            bool key = kind == PickupKind.RedKey || kind == PickupKind.BlueKey, gren = kind == PickupKind.Grenade && amount < 10;
            bool bigItem = kind == PickupKind.Supply || kind == PickupKind.ArmorMax || (kind == PickupKind.Grenade && amount >= 10);
            if (key) p.sr.transform.localScale = Vector3.one * 1.45f;
            if (gren) p.sr.transform.localScale = Vector3.one * 1.1f;
            p.sway = gun ? 40f : bigItem ? 14f : key ? 32f : 36f; p.lift = bigItem ? 0.06f : gun ? 0.3f : 0.24f;
            int layers = key ? 6 : gun ? 6 : 5;
            for (int i = 1; i <= layers; i++)
            {
                var th = Art.MakeSprite("edge", p.sr.transform, p.sr.sprite, Order.Pickup, Art.Unlit);
                th.transform.localPosition = new Vector3(0.004f * i, -0.004f * i, (key ? 0.006f : 0.012f) * i);
                float k = Mathf.Lerp(0.42f, 0.16f, i / (float)layers);
                th.color = new Color(k, k, k * 1.08f, 1f);
                sorted.Add(th); offs.Add(-1);
            }
            if (key || gren)
            {   // cahaya tipis di belakang supaya bentuknya menonjol dari aspal
                var halo = Art.MakeSprite("halo", p.sr.transform, Art.Frame("glow", 0), Order.Pickup - 1, Art.Additive);
                halo.transform.localPosition = new Vector3(0f, 0.18f, 0.08f); halo.transform.localScale = Vector3.one * 0.75f;
                halo.color = (key ? (kind == PickupKind.RedKey ? new Color(1f, 0.3f, 0.25f) : new Color(0.3f, 0.55f, 1f)) : new Color(0.6f, 1f, 0.45f)) * new Color(1, 1, 1, 0.45f);
            }
            // model 3D: senjata berputar melayang; barang lain melayang berputar pelan; peti besar diam di tanah menghadap kamera
            bool big3 = kind == PickupKind.Supply || kind == PickupKind.ArmorMax || (kind == PickupKind.Grenade && amount >= 10);
            // Senjata & barang di tanah memakai gambar HD lama (lebih jelas, permintaan). Model 3D-nya (Gun3D/Item3D)
            // tetap ada; ubah Item3D.Pickups3D ke true untuk memakainya lagi.
            if (!Item3D.Pickups3D) { }
            else if (gun) GunSpin3D.Attach(go.transform, weapon, sorted.ToArray());
            else GunSpin3D.Attach(go.transform, Item3D.For(kind, weapon, amount), sorted.ToArray(), big3 ? 1.2f : kind == PickupKind.RedKey || kind == PickupKind.BlueKey ? 1.6f : 1.3f, big3 ? 0f : 0.22f, big3 ? 0f : 60f);
            var ds = go.AddComponent<DepthSort>();
            ds.renderers = sorted.ToArray(); ds.offsets = offs.ToArray(); ds.feet = go.transform;
            var glowSr = Art.MakeSprite("glow", go.transform, Art.Frame("glow", 0), Order.Pickup - 1, Art.Additive);
            glowSr.transform.localScale = Vector3.one * (gun ? 0.9f : 0.55f);
            glowSr.color = GlowColor(kind) * new Color(1, 1, 1, 0.35f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var c = go.AddComponent<CircleCollider2D>();
            c.isTrigger = true; c.radius = kind == PickupKind.Weapon ? 0.5f : 0.35f;
            bool big = kind == PickupKind.Supply || kind == PickupKind.ArmorMax || (kind == PickupKind.Grenade && amount >= 10);
            if (big)
            {
                glowSr.transform.localScale = Vector3.one * 1.1f;
                shadow.transform.localScale = new Vector3(0.65f, 0.32f, 1f);
                c.radius = 0.6f;
            }
            if (kind == PickupKind.RedKey || kind == PickupKind.BlueKey || kind == PickupKind.Weapon || big)
            {
                var l = LightKit.Make("KeyLight", go.transform, Light2D.LightType.Point);
                l.color = GlowColor(kind);
                l.pointLightOuterRadius = kind == PickupKind.Weapon ? 2.8f : 2.5f; l.intensity = kind == PickupKind.Weapon ? 1.35f : 0.9f; // senjata 3D diterangi lebih jelas
                if (gun && weapon == WeaponId.M60) { p.hvLight = l; l.color = Heavy; l.pointLightOuterRadius = 4.2f; l.intensity = 1.6f; }
            }
            if (gun && weapon == WeaponId.M60)
            {
                p.hvGlow = glowSr; glowSr.transform.localScale = Vector3.one * 1.6f;
                p.hvAura = Art.MakeSprite("aura", go.transform, Art.Frame("glow", 0), Order.Pickup - 2, Art.Additive); p.hvAura.transform.localScale = Vector3.one * 3.2f;
                // salinan gambar senjata bercahaya merah tepat di atasnya (kilau di badan senjata)
                p.hvRim = Art.MakeSprite("rim", p.sr.transform, p.sr.sprite, Order.Pickup + 1, Art.Additive); p.hvRim.transform.localPosition = new Vector3(0f, 0f, -0.001f);
                p.hvBeam = Art.MakeSprite("beam", p.sr.transform, Art.Frame("glow", 0), Order.Pickup - 1, Art.Additive);
                p.hvBeam.transform.localPosition = new Vector3(0f, 1.1f, 0.01f); p.hvBeam.transform.localScale = new Vector3(0.45f, 3.4f, 1f);
                p.hvSparks = new SpriteRenderer[4];
                for (int i = 0; i < 4; i++) { var s = p.hvSparks[i] = Art.MakeSprite("spark", p.sr.transform, Art.Frame("glow", 0), Order.Pickup + 2, Art.Additive); s.color = Color.clear; }
            }
            return p;
        }

        static readonly Color Heavy = new Color(1f, 0.08f, 0.05f);
        static Color GlowColor(PickupKind k)
        {
            switch (k)
            {
                case PickupKind.Health: case PickupKind.BigHealth: return new Color(1f, 0.35f, 0.35f);
                case PickupKind.Armor: return new Color(0.6f, 0.95f, 0.5f);
                case PickupKind.RedKey: return new Color(1f, 0.3f, 0.3f);
                case PickupKind.BlueKey: return new Color(0.3f, 0.5f, 1f);
                case PickupKind.Weapon: case PickupKind.Supply: return new Color(1f, 0.8f, 0.35f);
                case PickupKind.ArmorMax: return new Color(0.6f, 0.95f, 0.5f);
                default: return new Color(1f, 0.85f, 0.5f);
            }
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
            // melayang naik-turun & bergoyang kiri-kanan di sumbu tegaknya (gaya model 3D, tetap memakai gambar lama)
            sr.transform.localPosition = View.Upright * new Vector3(0, lift + Mathf.Sin(t * 2.4f) * (lift > 0.1f ? 0.06f : 0.015f), 0);
            if (bb) bb.yaw = Mathf.Sin(t * 1.3f) * sway;
            if (hvRim) Heavy3();
        }

        void Heavy3()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4.2f), sweep = Mathf.Repeat(t * 0.55f, 1f);
            hvGlow.color = new Color(1f, 0.1f, 0.06f, 0.55f + 0.35f * pulse);
            hvAura.color = new Color(1f, 0.05f, 0.03f, 0.18f + 0.14f * pulse); hvAura.transform.localScale = Vector3.one * (2.9f + 0.5f * pulse);
            hvRim.color = new Color(1f, 0.15f, 0.08f, 0.35f + 0.4f * pulse + (sweep < 0.08f ? 0.5f : 0f)); // kilatan menyapu tiap ~2 dtk
            hvRim.enabled = !Item3D.Pickups3D || !Body3DKit.On; // kilau merah di gambar M60; disembunyikan bila memakai model 3D
            hvBeam.color = new Color(1f, 0.12f, 0.06f, 0.14f + 0.12f * pulse);
            if (hvLight) hvLight.intensity = 1.2f + 0.9f * pulse;
            for (int i = 0; i < hvSparks.Length; i++)
            {
                float ph = Mathf.Repeat(t * 0.9f + i * 0.27f, 1f), a = Mathf.Sin(ph * Mathf.PI); a *= a;
                var s = hvSparks[i]; float x = Mathf.Sin(i * 2.4f + Mathf.Floor(t * 0.9f + i * 0.27f) * 1.7f) * 0.45f;
                s.transform.localPosition = new Vector3(x, 0.05f + 0.25f * ((i * 37) % 5) / 5f + ph * 0.25f, -0.002f);
                s.transform.localScale = new Vector3(0.22f, 0.22f, 1f) * (0.4f + a);
                s.color = new Color(1f, 0.55f + 0.3f * a, 0.45f, a);
            }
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
                    AudioManager.I.Play("sfx_pickup_health"); HUD.I?.Toast("MEDKIT +" + (int)Balance.PickupHealth + " HP", UIKit.Red); return true;
                case PickupKind.BigHealth:
                    if (!pl.Heal(Balance.PickupBigHealth)) return false;
                    AudioManager.I.Play("sfx_pickup_health"); HUD.I?.Toast("MEDKIT BESAR +" + (int)Balance.PickupBigHealth + " HP", UIKit.Green); return true;
                case PickupKind.Grenade:
                    {
                        var run = Game.I.run;
                        if (run.grenades >= Balance.MaxGrenades) return false;
                        int add = Mathf.Min(amount > 0 ? amount : Balance.GrenadePickup, Balance.MaxGrenades - run.grenades);
                        run.grenades += add;
                        HUD.I?.AmmoPop("+" + add, true, true);
                        AudioManager.I.Play("sfx_pickup_ammo"); HUD.I?.Toast("+" + add + " GRANAT", UIKit.Amber); return true;
                    }
                case PickupKind.Weapon:
                    {
                        var r = pl.PickUpWeapon(weapon);
                        if (r == null) return false;
                        var name = Balance.Weapons[(int)weapon].name;
                        AudioManager.I.Play(r == "new" ? "sfx_keycard_pickup" : "sfx_pickup_ammo");
                        if (r == "new") HUD.I?.Banner(name + " DIDAPAT!", UIKit.Amber);
                        HUD.I?.Toast(r == "new" ? "[" + ((int)weapon + 1) + "] " + name + " - TAB UNTUK INVENTORY" : r, UIKit.Amber);
                        return true;
                    }
                case PickupKind.Supply:
                    if (ownedOnly && !Game.I.run.Owns(weapon))
                    {
                        if (Time.time >= nextHint) { HUD.I?.Toast("PELURU " + Balance.Weapons[(int)weapon].name + " - AMBIL SENJATANYA DULU", UIKit.Grey); nextHint = Time.time + 3f; }
                        return false;
                    }
                    pl.AddSupply(weapon, amount);
                    AudioManager.I.Play("sfx_pickup_ammo"); HUD.I?.Toast("+" + amount + " PELURU " + Balance.Weapons[(int)weapon].name, UIKit.Amber); return true;
                case PickupKind.ArmorMax:
                    pl.FillArmor();
                    AudioManager.I.Play("sfx_pickup_armor"); HUD.I?.Toast("ARMOR MAKSIMAL!", UIKit.Blue); return true;
                case PickupKind.Armor:
                    if (!pl.AddArmor(Balance.PickupArmor)) return false;
                    AudioManager.I.Play("sfx_pickup_armor"); HUD.I?.Toast("+" + (int)Balance.PickupArmor + " ARMOR", UIKit.Blue); return true;
                case PickupKind.Ammo:
                    {
                        var r = pl.AddAmmoPickup();
                        if (r == null) return false;
                        AudioManager.I.Play(r == "credit" ? "sfx_pickup_credit" : "sfx_pickup_ammo");
                        HUD.I?.Toast(r == "credit" ? "+$10" : r, UIKit.Amber);
                        return true;
                    }
                case PickupKind.Credit:
                    Mission.I.AddCredits(amount, false);
                    AudioManager.I.Play("sfx_pickup_credit"); HUD.I?.Toast("+$" + amount, UIKit.Amber); return true;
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
            var flat = Art.MakeSprite("sprite", go.transform, Art.Frame("vent", 0), Order.Vent);
            var t3 = Item3D.Put(go.transform, "Vent3D", Item3D.Vent(), Order.Vent);
            t3.rotation = Item3D.Upright(-90f);
            go.AddComponent<Only3D>().Bind(t3.GetComponent<Renderer>(), flat);
            return go.AddComponent<SpawnVent>();
        }
    }

    // --------------------------------------------------------------- extraction
    // Extraction (helipad + evakuasi helikopter) ada di Evac.cs

    // ------------------------------------------------------------------ ambush
    public class AmbushZone : MonoBehaviour
    {
        public AmbushJson data;
        public Room room;
        public Rect zone;
        public List<SpawnVent> vents;
        public bool triggered, cleared;
        bool burst;
        readonly List<EnemyDef> queue = new List<EnemyDef>();
        readonly List<Enemy> spawned = new List<Enemy>();
        float timer;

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
            triggered = true; // gerbang tidak dikunci: pintu biasa tetap terbuka, pintu kartu cukup dengan kartunya
            AudioManager.I.SetCombat(true); // sirene dibunyikan oleh HUD.Warning
            HUD.I?.Warning();
            CameraRig.I?.Shake(0.08f, 0.3f);
            for (int i = 0; i < data.walkers; i++) queue.Add(i % 4 == 1 ? Balance.Crawler : i % 6 == 3 ? Balance.Bloater : Balance.Walker);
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
            if (Outside(pl.transform.position) > 20f) { End(); return; } // pemain menerobos pergi: sisa gelombang tidak dikirim lagi
            timer -= Time.deltaTime;
            if (queue.Count > 0 && timer <= 0)
            {
                int max = data.alive > 0 ? data.alive : Balance.AmbushAlive, n = !burst ? max / 2 : spawned.Count < max / 2 ? 3 : 1; burst = true; // serbuan pembuka, lalu diisi cepat selama masih sepi
                for (int i = 0; i < n && queue.Count > 0 && spawned.Count < max && Enemy.ActiveCount < Balance.EnemyCap; i++)
                {
                    if (!FromDoor(queue[0], pl.transform.position, out var z)) break;
                    spawned.Add(z); queue.RemoveAt(0);
                }
                timer = Balance.SpawnInterval;
            }
            if (queue.Count == 0 && spawned.Count == 0) Clear();
        }

        void Clear()
        {
            AudioManager.I.Play("sfx_area_clear");
            AudioManager.I.SetCombat(false);
            End();
        }

        // dari pintu bangunan di sekeliling ruangan; lubang ventilasi hanya cadangan bila tak ada pintu yang bebas
        bool FromDoor(EnemyDef def, Vector2 p, out Enemy z)
        {
            if (SpawnDoors.Spawn(def, p, 5f, 18f, out z, q => room.interior.Contains(q))) return true;
            var ok = vents.FindAll(v => Vector2.Distance(v.transform.position, p) > Balance.SpawnMinDist); if (ok.Count == 0 || Random.value > 0.25f) return false;
            z = Enemy.Spawn(def, (Vector2)ok[Random.Range(0, ok.Count)].transform.position + Random.insideUnitCircle * 0.5f, true); return true;
        }

        void End()
        {
            cleared = true; queue.Clear();
            if (room.light) room.light.color = Color.white * 0.8f;
            Mission.I.OnAmbushCleared(this);
        }

        float Outside(Vector2 p) // jarak pemain dari tepi ruangan (0 = di dalam)
        {
            var r = room.rect; return new Vector2(Mathf.Max(0f, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), Mathf.Max(0f, Mathf.Max(r.yMin - p.y, p.y - r.yMax))).magnitude;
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
        float spin;
        Vector2 from, to;
        float t;
        SpriteRenderer sr, shadow; Transform m3;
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
            g.m3 = Item3D.Put(go.transform, "Grenade3D", Item3D.Grenade(), Order.Fx); g.m3.localScale = Vector3.one * 1.3f;
            AudioManager.I.Play("sfx_grenade_throw", 0.8f);
        }

        void Update()
        {
            t += Time.deltaTime;
            float f = Mathf.Clamp01(t / Balance.GrenadeFlight);
            Vector2 p = Vector2.Lerp(from, to, 1f - (1f - f) * (1f - f));
            transform.position = p;
            // melambung ke atas dan menghadap kamera (tidak gepeng di kamera miring)
            spin -= 720f * Time.deltaTime * (1f - f);
            sr.transform.localPosition = View.Upright * new Vector3(0, 0.16f + (1f - f) * 0.95f + Mathf.Sin(f * Mathf.PI) * 0.9f, 0);
            sr.transform.localRotation = View.Upright * Quaternion.Euler(0, 0, spin);
            if (m3)
            {   // granat 3D berputar jungkir balik di udara lalu diam tergeletak
                bool on = Body3DKit.On; sr.enabled = !on; m3.gameObject.SetActive(on);
                float h = 0.06f + (1f - f) * 0.95f + Mathf.Sin(f * Mathf.PI) * 0.9f;
                m3.position = new Vector3(p.x, p.y, -h);
                m3.rotation = Item3D.Upright(Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg) * Quaternion.Euler(spin * 0.8f, 0, f >= 1f ? 90f : 0f);
            }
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
