using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Peta: minimap kecil di pojok kanan atas (mengikuti pemain) + peta penuh dengan tombol M.
    // Gambar peta dibuat dari denah level (1 piksel = 1 sel). Penanda: pemain (panah cyan), zombie (merah),
    // boss (ungu), survivor (biru muda / hijau saat mengikuti), target objektif (kuning berkedip),
    // helipad (hijau berkedip saat aktif).
    public class MapUI : MonoBehaviour
    {
        class View
        {
            public RectTransform root;
            public RawImage img;
            public Vector2 size;
            public Image player, boss, target, heli;
            public readonly List<Image> enemies = new List<Image>();
            public readonly List<Image> survivors = new List<Image>();
            public float dot = 2f;
        }

        View mini, full;
        RectTransform fullRoot, miniRoot, fullFrame;
        PixelText mapHint;
        Texture2D tex;
        Level texFor;
        bool open;
        public static bool Open { get; private set; } // peta penuh sedang tampil: pesan HUD disembunyikan
        internal static void ResetStatics() { Open = false; }
        const float MiniCells = 36f; // lebar area dunia yang terlihat di minimap (sel)

        public static MapUI Create(RectTransform hud)
        {
            var go = new GameObject("Map", typeof(RectTransform));
            go.transform.SetParent(hud, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var m = go.AddComponent<MapUI>();
            m.Build(rt);
            return m;
        }

        void Build(RectTransform rt)
        {
            // ---- minimap: kanan atas, di bawah credit/kill
            var tr = UIKit.Rect(rt, "MiniCorner", new Vector2(1, 1), Vector2.zero, new Vector2(320, 180), new Vector2(1, 1));
            miniRoot = UIKit.Rect(tr, "Minimap", new Vector2(1, 1), new Vector2(-2, -23), new Vector2(46, 46)); // pivot kanan atas
            UIKit.Fill(miniRoot, 0, 0, 46, 46, new Color(0.02f, 0.03f, 0.05f, 0.75f));
            UIKit.Fill(miniRoot, 0, 0, 46, 1, new Color(1, 1, 1, 0.25f));
            UIKit.Fill(miniRoot, 0, 45, 46, 1, new Color(1, 1, 1, 0.25f));
            UIKit.Fill(miniRoot, 0, 0, 1, 46, new Color(1, 1, 1, 0.25f));
            UIKit.Fill(miniRoot, 45, 0, 1, 46, new Color(1, 1, 1, 0.25f));
            mini = MakeView(miniRoot, 2, 2, 42, 42, 1.5f);
            mapHint = UIKit.Text(tr, "[M] PETA", 248, 71, 70, 8, new Color(0.48f, 0.53f, 0.6f, 0.85f), 1, TextAnchor.UpperRight);

            // ---- peta penuh (M)
            fullRoot = UIKit.Stretch(rt, "FullMap");
            var dim = fullRoot.gameObject.AddComponent<Image>();
            dim.sprite = Art.Frame("pixel", 0); dim.color = new Color(0.01f, 0.01f, 0.02f, 0.78f); dim.raycastTarget = false;
            var c = fullFrame = UIKit.Rect(fullRoot, "Center", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 180));
            UIKit.Text(c, "PETA KOTA", 0, 6, 320, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
            full = MakeView(c, 10, 18, 300, 140, 3f);
            UIKit.Text(c, "PEMAIN   ZOMBIE   SURVIVOR   TARGET   HELIPAD        [M] TUTUP", 0, 166, 320, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            fullRoot.gameObject.SetActive(false);
        }

        View MakeView(RectTransform parent, float x, float y, float w, float h, float dot)
        {
            var v = new View { size = new Vector2(w, h), dot = dot };
            v.root = UIKit.TL(parent, "View", x, y, w, h);
            v.img = v.root.gameObject.AddComponent<RawImage>();
            v.img.raycastTarget = false;
            v.heli = Marker(v, new Color(0.35f, 1f, 0.45f), dot * 2.5f);
            v.target = Marker(v, new Color(1f, 0.85f, 0.2f), dot * 2f);
            v.boss = Marker(v, new Color(0.8f, 0.35f, 1f), dot * 2.5f);
            v.player = Marker(v, new Color(0.3f, 0.95f, 1f), dot * 2.5f, Art.Frame("arrow", 0));
            return v;
        }

        static Image Marker(View v, Color c, float s, Sprite spr = null)
        {
            var im = UIKit.Img(v.root, spr ? spr : Art.Frame("pixel", 0), 0, 0, s, s, c);
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0, 0);
            im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            im.gameObject.SetActive(false);
            return im;
        }

        void EnsureTexture()
        {
            var lv = Level.I;
            if (!lv || lv == texFor) return;
            texFor = lv;
            if (tex) Destroy(tex);
            tex = new Texture2D(lv.W, lv.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[lv.W * lv.H];
            var bld = new Color32(18, 20, 26, 255);
            var edge = new Color32(70, 76, 88, 255);
            var road = new Color32(92, 98, 108, 255);
            var cover = new Color32(150, 138, 100, 255);
            for (int y = 0; y < lv.H; y++)
                for (int x = 0; x < lv.W; x++)
                {
                    char ch = lv.At(x, y);
                    Color32 col;
                    if (ch == '#' || ch == ' ')
                    {
                        bool nearFloor = false;
                        for (int dy = -1; dy <= 1 && !nearFloor; dy++) for (int dx = -1; dx <= 1 && !nearFloor; dx++)
                            { char n = lv.At(x + dx, y + dy); if (n != '#' && n != ' ') nearFloor = true; }
                        col = nearFloor ? edge : bld;
                    }
                    else if (ch == '%' || ch == 'f') col = cover;
                    else if (ch == 'R') col = new Color32(220, 60, 50, 255);
                    else if (ch == 'B') col = new Color32(60, 110, 230, 255);
                    else if (ch == 'D') col = new Color32(170, 170, 170, 255);
                    else col = road;
                    px[x + y * lv.W] = col;
                }
            tex.SetPixels32(px);
            tex.Apply(false);
            mini.img.texture = tex; full.img.texture = tex;
        }

        void Update()
        {
            var g = Game.I;
            bool playing = g && g.State == GameState.Playing && Level.I && Player.I;
            if (Controls.Map && playing) open = !open;
            if (!playing) open = false;
            Open = open;
            float k = UIRoot.PanelPerHud; // peta lebih besar dari teks HUD supaya tetap terbaca
            miniRoot.localScale = fullFrame.localScale = new Vector3(k, k, 1f);
            mapHint.rectTransform.anchoredPosition = new Vector2(248, -(23 + 46 * k + 2));
            mapHint.gameObject.SetActive(playing && !open);
            miniRoot.gameObject.SetActive(playing && !open);
            fullRoot.gameObject.SetActive(playing && open);
            if (!playing) return;
            EnsureTexture();
            if (!tex) return;
            var lv = Level.I;
            var pp = (Vector2)Player.I.transform.position;
            if (open)
            {
                // muat seluruh peta ke kotak 300x140 dengan rasio aspek tetap
                float s = Mathf.Min(300f / lv.W, 140f / lv.H);
                var sz = new Vector2(lv.W * s, lv.H * s);
                full.root.anchoredPosition = new Vector2(10 + (300 - sz.x) * 0.5f, -(18 + (140 - sz.y) * 0.5f));
                full.root.sizeDelta = sz; full.size = sz;
                full.img.uvRect = new Rect(0, 0, 1, 1);
                Draw(full, new Rect(0, 0, lv.W, lv.H));
            }
            else
            {
                float hw = MiniCells * 0.5f;
                var r = new Rect(pp.x - hw, pp.y - hw, MiniCells, MiniCells);
                mini.img.uvRect = new Rect(r.x / lv.W, r.y / lv.H, r.width / lv.W, r.height / lv.H);
                Draw(mini, r);
            }
        }

        bool Place(View v, Image m, Rect world, Vector2 p, bool clampEdge = false)
        {
            var k = new Vector2((p.x - world.x) / world.width, (p.y - world.y) / world.height);
            bool inside = k.x >= 0 && k.x <= 1 && k.y >= 0 && k.y <= 1;
            if (!inside && !clampEdge) { m.gameObject.SetActive(false); return false; }
            k.x = Mathf.Clamp01(k.x); k.y = Mathf.Clamp01(k.y);
            m.gameObject.SetActive(true);
            m.rectTransform.anchoredPosition = new Vector2(Mathf.Round(k.x * v.size.x), Mathf.Round(k.y * v.size.y));
            return true;
        }

        void Draw(View v, Rect world)
        {
            float blink = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f);
            var pl = Player.I;

            // musuh
            int n = 0;
            foreach (var e in Enemy.Alive)
            {
                if (!e || !e.Active) continue;
                if (n >= v.enemies.Count) { var im = Marker(v, new Color(1f, 0.22f, 0.18f), v.dot); im.transform.SetSiblingIndex(0); v.enemies.Add(im); }
                if (Place(v, v.enemies[n], world, e.transform.position)) n++;
                if (n >= 160) break;
            }
            for (int i = n; i < v.enemies.Count; i++) v.enemies[i].gameObject.SetActive(false);

            // survivor
            n = 0;
            foreach (var s in Survivor.All)
            {
                if (!s) continue;
                if (n >= v.survivors.Count) v.survivors.Add(Marker(v, Color.white, v.dot * 1.6f));
                var im = v.survivors[n];
                im.color = s.following ? new Color(0.4f, 1f, 0.5f) : new Color(0.45f, 0.8f, 1f);
                if (Place(v, im, world, s.transform.position)) n++;
            }
            for (int i = n; i < v.survivors.Count; i++) v.survivors[i].gameObject.SetActive(false);

            // boss
            var b = Boss.I;
            if (b && b.Awake && !b.IsDead) Place(v, v.boss, world, b.transform.position, true);
            else v.boss.gameObject.SetActive(false);

            // helipad
            var ex = Level.I.extraction;
            if (ex && ex.active) { Place(v, v.heli, world, ex.transform.position, true); v.heli.enabled = blink < 0.6f; }
            else v.heli.gameObject.SetActive(false);

            // target objektif (di tepi minimap bila di luar jangkauan)
            var t = Mission.I ? Mission.I.Target() : null;
            if (t.HasValue) { Place(v, v.target, world, t.Value, true); v.target.enabled = blink < 0.65f; }
            else v.target.gameObject.SetActive(false);

            // pemain (panah sesuai arah bidik)
            Place(v, v.player, world, pl.transform.position, true);
            var a = pl.AimDir;
            v.player.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg);
            v.player.transform.SetAsLastSibling();
        }

        void OnDestroy() { Open = false; if (tex) Destroy(tex); }
    }
}
