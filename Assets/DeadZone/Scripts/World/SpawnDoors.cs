using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Pintu bangunan di kiri-kanan jalan: tempat zombie gelombang (serbuan, penyergapan, evakuasi, panggilan boss) muncul.
    // Letaknya dicatat CityBuilder3D saat gedung dibangun, lalu disaring di sini setelah semua properti jalan terpasang.
    //   utara = pintu toko di fasad, barat/timur = pintu baja di dinding samping, selatan = keluar dari balik gedung (tanpa model pintu)
    // Zombie yang "tidur" di jalan sejak awal tidak lewat sini.
    public class SpawnDoors : MonoBehaviour
    {
        class Exit
        {
            public Vector2 at, dir; public bool model; // at = ambang di garis tembok, dir = arah keluar
            public float free, hold = -1f, open;       // free = kapan boleh dipakai lagi, hold = daun terbuka sampai
            public Transform leaf; public SpriteRenderer bulb; public Light2D spill;
            public Vector2 Step => at + dir * 0.5f;
            public bool Facade => dir.y < -0.5f;
        }

        static readonly List<Exit> plan = new List<Exit>();
        static readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
        static SpawnDoors I;
        readonly List<Exit> exits = new List<Exit>();
        Transform models;
        internal static void ResetStatics() { plan.Clear(); art.Clear(); I = null; }

        // x tengah pintu pada gambar tiap toko (Tools/art/CityShops.cs); yang tidak ada di daftar = bagian depannya terbuka
        static readonly Dictionary<string, float> ShopDoor = new Dictionary<string, float>
        {
            { "mart", 3.65f }, { "apotek", 3f }, { "kopi", 2.5f }, { "bank", 3.5f }, { "laundry", 3.2f }, { "senjata", 3f }, { "hotel", 3f }, { "apart", 2f }, { "roti", 3.15f }, { "burger", 3f },
            { "bengkel", 5.35f }, { "kantor", 3.03f }, { "klinik", 3f }, { "mini", 3.2f }, { "bioskop", 3.45f }, { "cukur", 2.3f },
        };

        internal static void Clear() => plan.Clear();
        internal static void Plan(Vector2 at, Vector2 dir, bool model) => plan.Add(new Exit { at = at, dir = dir, model = model });
        internal static void PlanShop(string shop, float x0, float w, float y)
        {
            bool has = ShopDoor.TryGetValue(shop, out float x);
            Plan(new Vector2(x0 + (has ? x : w * 0.5f), y), Vector2.down, has);
        }

        static bool Usable(Level lv, Exit e)
        {
            if (lv.camp.Contains(e.Step) || (lv.massacre.Contains(e.Step) && e.at.x < CampModel.O(lv).x + CampModel.SafeU + 1f)) return false;
            for (int k = 0; k < 2; k++)
            {
                var c = Level.Cell(e.at + e.dir * (k + 0.5f)); if (lv.At(c.x, c.y) != '.') return false;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        char q = lv.At(c.x + dx, c.y + dy);
                        if (q == 'D' || q == 'R' || q == 'B' || lv.slideCells.Contains(new Vector2Int(c.x + dx, c.y + dy))) return false;
                    }
            }
            foreach (var o in I.exits) if ((o.at - e.at).sqrMagnitude < 4.4f) return false;
            return true;
        }

        public static void Build(Level lv)
        {
            var go = new GameObject("SpawnDoors"); go.transform.SetParent(lv.transform, false); I = go.AddComponent<SpawnDoors>();
            I.models = new GameObject("Models").transform; I.models.SetParent(go.transform, false);
            foreach (var e in plan) if (Usable(lv, e)) { I.exits.Add(e); if (e.model) I.Model(e); }
            plan.Clear();
        }

        // Keluarkan satu zombie dari pintu berjarak min..max dari `near`. Pintu yang terkurung gerbang terkunci dilewati.
        // false = tidak ada pintu yang cocok saat ini.
        public static bool Spawn(EnemyDef def, Vector2 near, float min, float max, out Enemy z, Func<Vector2, bool> ok = null)
        {
            z = null; if (!I || !Level.I) return false;
            Exit best = null; float bs = float.MaxValue, now = Time.time; var fl = Level.I.flow; var pl = Player.I ? (Vector2)Player.I.transform.position : near;
            for (int pass = 0; pass < 2 && best == null; pass++, max *= 1.7f)
                foreach (var e in I.exits)
                {
                    float d = (e.at - near).magnitude; if (d < min || d > max || (e.at - pl).sqrMagnitude < 16f || e.free - now > 1.6f) continue;
                    var p = e.Step; if (ok != null && !ok(p)) continue;
                    var c = Level.Cell(p); int far = fl.Dist(c.x, c.y); if (far == FlowField.Unreached || far > 10f * (max * 2f + 12f)) continue;
                    float s = d * 0.55f + Random.value * 11f + Mathf.Max(0f, e.free - now) * 14f + (e.model ? 0f : 5f);
                    if (s < bs) { bs = s; best = e; }
                }
            if (best == null) return false;
            bool closed = best.model && best.hold < now; float wait = Mathf.Max(closed ? 0.2f : 0f, best.free - now); // daun pintu sempat terayun dulu
            if (closed) AudioManager.I.Play("sfx_door_open", 0.45f, 0.15f, best.at);
            best.free = now + wait + 0.42f; best.hold = now + wait + 1.1f;
            z = Enemy.Spawn(def, best.at + best.dir * (def.radius + 0.12f), true, best.dir, wait, best.Facade ? (def.radius + 0.12f) * 0.75f : def.radius + 0.6f);
            return true;
        }

        // ------------------------------------------------------------ model pintu
        static Sprite Pic(string n, Vector2 pivot)
        {
            if (art.TryGetValue(n, out var s) && s) return s;
            var tex = Resources.Load<Texture2D>("Art/hd/v3/" + n); if (!tex) return null;
            return art[n] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, 128f, 0, SpriteMeshType.FullRect);
        }

        void Model(Exit e)
        {
            var dark = Pic("pintu_gelap", new Vector2(0.5f, 0f)); var leaf = Pic("pintu_daun", Vector2.zero); if (!dark || !leaf) return;
            var lean = Quaternion.Euler(-View.TiltDeg, 0f, 0f);
            var root = new GameObject("Door").transform; root.SetParent(models, false); root.position = (Vector3)e.at;
            var hole = Art.MakeSprite("Opening", root, dark, Order.Wall + 3, Art.LitStand).transform;
            e.leaf = Art.MakeSprite("Leaf", root, leaf, Order.Wall + 4, Art.LitStand).transform;
            e.bulb = Art.MakeSprite("Bulb", root, Art.SoftGlow, Order.Wall + 5, Art.Additive); e.bulb.transform.localScale = Vector3.one * 0.26f;
            if (e.Facade)
            {   // fasad condong ke kamera: kusen menempel di gambar toko, engsel di kiri
                root.rotation = lean; hole.localPosition = new Vector3(0f, 0f, -0.10f); e.leaf.localPosition = new Vector3(-0.38f, 0f, -0.13f); e.bulb.transform.localPosition = new Vector3(0f, 1.78f, -0.16f);
                // daun pintu baja 3D bertebal (gambar datar hanya cadangan)
                var l3 = Item3D.Put(e.leaf, "Leaf3D", Item3D.DoorLeaf(), Order.Wall + 4);
                l3.gameObject.AddComponent<Only3D>().Bind(l3.GetComponent<Renderer>(), e.leaf.GetComponent<SpriteRenderer>());
            }
            else
            {   // dinding samping: lubang rebah di tembok, daunnya terbuka ke arah jalan dan menghadap kamera
                hole.GetComponent<SpriteRenderer>().sharedMaterial = Art.LitDown; hole.localPosition = new Vector3(e.dir.x * 0.03f, 0f, 0f);
                hole.localRotation = Quaternion.LookRotation(new Vector3(-e.dir.x, 0f, 0f), Vector3.back); hole.localScale = new Vector3(1f, 0.6f, 1f);
                e.leaf.localPosition = new Vector3(e.dir.x * 0.04f, 0.46f, 0f); e.leaf.localRotation = lean;
                e.bulb.transform.localPosition = new Vector3(e.dir.x * 0.10f, 0.1f, -1.12f); e.bulb.transform.localRotation = lean;
            }
            Swing(e);
        }

        void Swing(Exit e)
        {
            float k = Mathf.SmoothStep(0f, 1f, e.open);
            if (e.Facade) e.leaf.localRotation = Quaternion.Euler(0f, k * 112f, 0f);
            else { e.leaf.gameObject.SetActive(k > 0.03f); e.leaf.localScale = new Vector3(e.dir.x * Mathf.Max(0.04f, k * 0.92f), 0.82f, 1f); }
            if (!e.spill && k > 0f)
            {   // cahaya dari dalam bangunan jatuh ke trotoar; dibuat saat pintunya pertama kali terbuka
                e.spill = LightKit.Make("DoorSpill", transform, Light2D.LightType.Point); e.spill.transform.position = e.at + e.dir * 0.35f;
                e.spill.color = new Color(1f, 0.42f, 0.24f); e.spill.pointLightOuterRadius = 2.6f; e.spill.pointLightInnerRadius = 0.3f; e.spill.falloffIntensity = 0.6f;
            }
            if (e.spill) { e.spill.enabled = k > 0.01f; e.spill.intensity = 1.15f * k; }
        }

        void Update()
        {
            if (models.gameObject.activeSelf != View.On) models.gameObject.SetActive(View.On);
            float now = Time.time, dt = Time.deltaTime;
            foreach (var e in exits)
            {
                if (!e.leaf) continue;
                float want = now < e.hold ? 1f : 0f;
                if (e.open != want) { e.open = Mathf.MoveTowards(e.open, want, dt * (want > 0f ? 6f : 1.8f)); Swing(e); }
                float glow = e.open > 0f ? 0.35f + 0.6f * Mathf.PingPong(now * 5f, 1f) : 0.22f;
                if (e.bulb.color.a != glow) e.bulb.color = new Color(1f, 0.16f, 0.1f, glow);
            }
        }

        void OnDestroy() { if (I == this) I = null; }
    }
}
