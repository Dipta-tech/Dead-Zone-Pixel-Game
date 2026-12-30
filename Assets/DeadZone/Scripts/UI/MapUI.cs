using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Peta taktis: minimap di pojok kanan atas (mengikuti pemain) + peta penuh dengan tombol M.
    // Gambar dasar dibuat dari denah level (MapArt), lalu ditumpuk kabut area yang belum dijelajahi, gerbang, barang, rute ke
    // tujuan, nama area, dan penanda. Area yang belum dikunjungi hanya bertanda "?" supaya isinya tetap kejutan.
    public class MapUI : MonoBehaviour
    {
        class View
        {
            public RectTransform root, gates, items, routeLo, routeHi, route, labels, foes, marks; public MapDots swarm;
            public RawImage img, fog;
            public Vector2 size;
            public Image player, cone, pulse, boss, target, ring, heli;
            public readonly List<Image> gateBars = new List<Image>(), gateGlow = new List<Image>(), gateLock = new List<Image>(), lineLo = new List<Image>(), lineHi = new List<Image>(), land = new List<Image>(), itemPool = new List<Image>(), dots = new List<Image>(), survivors = new List<Image>();
            public float dot;
        }
        class Label { public Room room; public PixelText title, sub; public string name, detail; }

        static readonly Color Cyan = new Color(0.35f, 0.92f, 1f), Gold = new Color(1f, 0.83f, 0.25f), Foe = new Color(1f, 0.27f, 0.2f), Friend = new Color(0.4f, 1f, 0.5f), Lost = new Color(0.45f, 0.78f, 1f), Pad = new Color(0.35f, 1f, 0.5f),
            GateOpen = new Color(0.78f, 0.84f, 0.9f), GateRed = new Color(1f, 0.28f, 0.22f), GateBlue = new Color(0.32f, 0.56f, 1f), Line = new Color(0.36f, 0.5f, 0.6f, 0.75f),
            Army = new Color(0.72f, 0.86f, 0.46f), Medis = new Color(0.95f, 0.97f, 1f), Chest = new Color(0.95f, 0.66f, 0.3f), Med = new Color(1f, 0.5f, 0.5f), Ammo = new Color(0.95f, 0.9f, 0.5f), Off = new Color(0.2f, 0.22f, 0.26f);

        View mini, full;
        RectTransform fullRoot, miniRoot, fullFrame;
        PixelText areaText, scaleText, mapHint, objText, distText, killText, foeText, teamText, exploreText;
        Image cardRed, cardBlue; RectTransform scaleBar;
        Texture2D tex, fogTex;
        Color32[] fogPx;
        bool[] floor;
        int floorCount;
        float fogT, scanT;
        Level texFor;
        bool open;
        // level bertingkat (rumah sakit): peta hanya menampilkan lantai pemain, lantai lain tertutup gelap
        Rect area; bool[] shown; Color32[] fogShow; bool floors;
        readonly List<Label> labels = new List<Label>();
        readonly HashSet<Room> visited = new HashSet<Room>();
        readonly List<Vector2> route = new List<Vector2>(), line = new List<Vector2>(); readonly List<(Vector2 at, string icon)> marks = new List<(Vector2, string)>();
        Pickup[] pickups = new Pickup[0];
        public static bool Open { get; private set; } // peta penuh sedang tampil: pesan HUD disembunyikan
        internal static void ResetStatics() { Open = false; MapArt.ResetStatics(); }
        const float MiniCells = 44f, MiniSize = 54f;              // lebar area dunia di minimap (sel), ukuran kotaknya
        const float MapX = 7f, MapY = 19f, MapW = 226f, MapH = 148f; // bidang peta penuh di bingkai 320x180
        const float Reveal = 17f;                                 // jarak pandang yang membuka kabut (sel)
        const byte FogA = 226;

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

        // ------------------------------------------------------------ susunan
        public static float MiniBottom => 23f + MiniSize * UIRoot.PanelPerHud + 10f; // tepi bawah minimap + petunjuk [M], diukur dari atas layar (satuan HUD)
        void Build(RectTransform rt)
        {
            // ---- minimap: kanan atas, di bawah credit/kill
            var tr = UIKit.Rect(rt, "MiniCorner", new Vector2(1, 1), Vector2.zero, new Vector2(320, 180), new Vector2(1, 1));
            miniRoot = UIKit.Rect(tr, "Minimap", new Vector2(1, 1), new Vector2(-2, -23), new Vector2(MiniSize, MiniSize));
            UIKit.Fill(miniRoot, 0, 0, MiniSize, MiniSize, new Color(0.02f, 0.03f, 0.05f, 0.85f));
            mini = MakeView(miniRoot, 1, 1, MiniSize - 2, MiniSize - 2, 2.6f);
            Frame(miniRoot, 0, 0, MiniSize, MiniSize, 8f);
            Small(miniRoot, "U", MiniSize * 0.5f - 5, 2, 10, 5, Gold, 0.6f, TextAnchor.UpperCenter); // arah utara
            foreach (var q in new[] { (s: "B", x: 1.2f, y: MiniSize * 0.5f - 2f), (s: "T", x: MiniSize - 4.2f, y: MiniSize * 0.5f - 2f), (s: "S", x: MiniSize * 0.5f - 1.4f, y: MiniSize - 6f) }) Small(miniRoot, q.s, q.x, q.y, 6, 5, new Color(0.75f, 0.82f, 0.88f, 0.8f), 0.5f);
            mapHint = UIKit.Text(tr, "[M] PETA", 198, 71, 120, 8, new Color(0.62f, 0.7f, 0.78f, 0.95f), 1, TextAnchor.UpperRight);

            // ---- peta penuh (M)
            fullRoot = UIKit.Stretch(rt, "FullMap");
            var dim = fullRoot.gameObject.AddComponent<Image>();
            dim.sprite = Art.Frame("pixel", 0); dim.color = new Color(0.01f, 0.015f, 0.025f, 0.93f); dim.raycastTarget = false;
            var c = fullFrame = UIKit.Rect(fullRoot, "Center", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 180));
            UIKit.Fill(c, 0, 0, 320, 180, new Color(0.02f, 0.03f, 0.045f, 0.75f)); Frame(c, 1, 1, 318, 178, 18f);
            UIKit.Img(c, MapArt.Icon("diamond"), MapX - 0.5f, 5.2f, 8, 8, Gold); UIKit.Text(c, "PETA TAKTIS", MapX + 10, 6, 120, 8, UIKit.Amber);
            areaText = Small(c, "", MapX + 90, 7, 130, 6, new Color(0.62f, 0.86f, 0.95f), 0.7f);
            Small(c, "[M] TUTUP", 214, 7, 100, 6, UIKit.Grey, 0.7f, TextAnchor.UpperRight);
            UIKit.Fill(c, MapX, 15.5f, 307, 0.5f, Line);
            UIKit.Fill(c, MapX, MapY, MapW, MapH, new Color(0.03f, 0.045f, 0.065f, 1f));
            full = MakeView(c, MapX, MapY, MapW, MapH, 2.8f);
            Frame(c, MapX - 1, MapY - 1, MapW + 2, MapH + 2, 14f);
            Small(c, "AREA GELAP BELUM DIJELAJAHI", MapX, 170.5f, MapW, 6, UIKit.Grey, 0.6f);
            // penunjuk utara & garis skala di atas peta
            var north = UIKit.Img(c, MapArt.Icon("arrow"), MapX + MapW - 11, MapY + 10, 7, 7, Gold).rectTransform; north.pivot = new Vector2(0.5f, 0.5f); north.anchoredPosition = new Vector2(MapX + MapW - 8, -(MapY + 12)); north.localRotation = Quaternion.Euler(0, 0, 90f);
            Small(c, "U", MapX + MapW - 13, MapY + 3, 10 * 0.6f + 4, 5, Gold, 0.6f, TextAnchor.UpperCenter);
            scaleBar = UIKit.Fill(c, MapX + MapW - 30, 172.5f, 20, 0.8f, UIKit.Grey).rectTransform; scaleText = Small(c, "20 M", MapX + MapW - 44, 170.5f, 14, 6, UIKit.Grey, 0.55f);

            // ---- panel kanan: objektif, status, legenda
            const float X = 239f, W = 75f, X2 = X + 37f;
            float y = MapY;
            UIKit.Fill(c, X - 3, MapY - 1, W + 6, MapH + 2, new Color(0.045f, 0.065f, 0.09f, 0.95f)); Frame(c, X - 3, MapY - 1, W + 6, MapH + 2, 8f); y += 3f;
            Head(c, "OBJEKTIF", X, ref y, W);
            objText = Small(c, "", X, y, W, 27, UIKit.White, 0.6f, TextAnchor.UpperLeft, true); y += 23;
            distText = Small(c, "", X, y, W, 6, Gold, 0.6f); y += 8;
            Head(c, "STATUS", X, ref y, W);
            killText = Row(c, "KILL", X, ref y, W);
            foeText = Row(c, "ZOMBIE MEMBURU", X, ref y, W);
            teamText = Row(c, "SURVIVOR IKUT", X, ref y, W);
            exploreText = Row(c, "DIJELAJAHI", X, ref y, W);
            Small(c, "KARTU AKSES", X, y, W, 6, UIKit.Grey, 0.55f);
            cardRed = UIKit.Fill(c, X + W - 17, y, 7, 4.5f, Off); cardBlue = UIKit.Fill(c, X + W - 7, y, 7, 4.5f, Off); y += 9;
            Head(c, "LEGENDA", X, ref y, W);
            float y0 = y;
            Key(c, "KAMU", "arrow", Cyan, X, ref y);
            Key(c, "SURVIVOR", "dot", Lost, X, ref y);
            Key(c, "ZOMBIE", "dot", Foe, X, ref y);
            Key(c, "TUJUAN", "diamond", Gold, X, ref y);
            Key(c, "RUTE", "dots", Gold, X, ref y);
            Key(c, "HELIPAD", "heli", Pad, X, ref y);
            Key(c, "MENARA", "tower", Army, X, ref y);
            y = y0;
            Key(c, "GERBANG", "bar", GateOpen, X2, ref y);
            Key(c, "KARTU 1", "bar", GateRed, X2, ref y);
            Key(c, "KARTU 2", "bar", GateBlue, X2, ref y);
            Key(c, "PETI", "box", Chest, X2, ref y);
            Key(c, "OBAT", "cross", Med, X2, ref y);
            Key(c, "PELURU", "ammo", Ammo, X2, ref y);
            Key(c, "TANK / MEDIS", "tank", Army, X2, ref y);
            fullRoot.gameObject.SetActive(false);
        }

        static PixelText Small(Transform p, string s, float x, float y, float w, float h, Color c, float k, TextAnchor al = TextAnchor.UpperLeft, bool wrap = false)
        {
            var t = UIKit.Text(p, s, x, y, w / k, h / k, c, 1, al, wrap);
            t.rectTransform.localScale = new Vector3(k, k, 1f);
            return t;
        }

        static void Head(Transform p, string s, float x, ref float y, float w)
        {
            UIKit.Fill(p, x, y, 1.5f, 5.5f, UIKit.Amber);
            Small(p, s, x + 4, y, w, 6, UIKit.Amber, 0.7f);
            UIKit.Fill(p, x, y + 7f, w, 0.5f, Line);
            y += 10f;
        }

        static PixelText Row(Transform p, string s, float x, ref float y, float w)
        {
            Small(p, s, x, y, w, 6, UIKit.Grey, 0.55f);
            var t = Small(p, "", x, y, w, 6, UIKit.White, 0.55f, TextAnchor.UpperRight);
            y += 6.5f;
            return t;
        }

        static void Key(Transform p, string s, string icon, Color c, float x, ref float y)
        {
            UIKit.Img(p, MapArt.Icon(icon), x, y - 0.8f, 6, 6, c);
            Small(p, s, x + 7.5f, y, 40, 6, UIKit.White, 0.5f);
            y += 6.4f;
        }

        // garis tepi tipis + siku terang di keempat sudut
        static void Frame(Transform p, float x, float y, float w, float h, float arm)
        {
            UIKit.Fill(p, x, y, w, 0.5f, Line); UIKit.Fill(p, x, y + h - 0.5f, w, 0.5f, Line);
            UIKit.Fill(p, x, y, 0.5f, h, Line); UIKit.Fill(p, x + w - 0.5f, y, 0.5f, h, Line);
            foreach (bool r in new[] { false, true })
                foreach (bool b in new[] { false, true })
                {
                    UIKit.Fill(p, r ? x + w - arm : x, b ? y + h - 1 : y, arm, 1, UIKit.Amber);
                    UIKit.Fill(p, r ? x + w - 1 : x, b ? y + h - arm : y, 1, arm, UIKit.Amber);
                }
        }

        static RawImage Raw(RectTransform p, string n)
        {
            var r = UIKit.Stretch(p, n).gameObject.AddComponent<RawImage>(); r.raycastTarget = false; return r;
        }

        View MakeView(RectTransform parent, float x, float y, float w, float h, float dot)
        {
            var v = new View { size = new Vector2(w, h), dot = dot };
            v.root = UIKit.TL(parent, "View", x, y, w, h);
            v.root.gameObject.AddComponent<RectMask2D>();
            // urutan lapisan: dasar, barang, kabut, bingkai gelap, gerbang, rute, nama area, zombie, penanda
            v.img = Raw(v.root, "Base");
            v.items = UIKit.Stretch(v.root, "Items");
            v.fog = Raw(v.root, "Fog");
            var vg = UIKit.Stretch(v.root, "Vignette").gameObject.AddComponent<Image>(); vg.sprite = MapArt.Vignette; vg.raycastTarget = false;
            v.routeLo = UIKit.Stretch(v.root, "RouteShade"); v.routeHi = UIKit.Stretch(v.root, "RouteLine");
            v.route = UIKit.Stretch(v.root, "Route");
            v.gates = UIKit.Stretch(v.root, "Gates");
            v.labels = UIKit.Stretch(v.root, "Labels");
            v.foes = UIKit.Stretch(v.root, "Foes"); v.swarm = UIKit.Stretch(v.foes, "Swarm").gameObject.AddComponent<MapDots>(); v.swarm.Bind(MapArt.Icon("dot"));
            v.marks = UIKit.Stretch(v.root, "Marks");
            v.cone = Marker(v.marks, new Color(0.5f, 0.95f, 1f, 0.35f), dot * 9f, MapArt.Cone);
            v.heli = Marker(v.marks, Pad, dot * 2.8f, MapArt.Icon("heli"));
            v.ring = Marker(v.marks, Gold, dot * 3f, MapArt.Icon("ring"));
            v.target = Marker(v.marks, Gold, dot * 2.2f, MapArt.Icon("diamond"));
            v.boss = Marker(v.marks, new Color(0.85f, 0.4f, 1f), dot * 3f, MapArt.Icon("skull"));
            v.pulse = Marker(v.marks, Cyan, dot * 3f, MapArt.Icon("ring"));
            v.player = Marker(v.marks, Cyan, dot * 3.1f, MapArt.Icon("arrow"));
            return v;
        }

        static Image Marker(RectTransform layer, Color c, float s, Sprite spr)
        {
            var im = UIKit.Img(layer, spr, 0, 0, s, s, c);
            im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0, 0);
            im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            im.gameObject.SetActive(false);
            return im;
        }

        static Image Pooled(List<Image> pool, int i, RectTransform layer, float s, Sprite spr)
        {
            while (pool.Count <= i) pool.Add(Marker(layer, Color.white, s, spr));
            return pool[i];
        }

        static void Hide(Image im) { if (im.gameObject.activeSelf) im.gameObject.SetActive(false); }
        static void HideFrom(List<Image> pool, int n) { for (int i = n; i < pool.Count; i++) Hide(pool[i]); }

        // ------------------------------------------------------------ gambar dasar, kabut, nama area
        void EnsureTexture()
        {
            var lv = Level.I;
            if (!lv || lv == texFor) return;
            texFor = lv;
            if (tex) Destroy(tex);
            if (fogTex) Destroy(fogTex);
            tex = MapArt.Draw(lv);
            fogTex = new Texture2D(lv.W, lv.H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            fogPx = new Color32[lv.W * lv.H]; floor = new bool[fogPx.Length]; floorCount = 0; fogT = scanT = 0f;
            for (int i = 0; i < fogPx.Length; i++)
            {
                fogPx[i] = new Color32(7, 10, 15, FogA);
                if (!MapArt.Wall(lv.At(i % lv.W, i / lv.W)) && lv.At(i % lv.W, i / lv.W) != '~' && lv.At(i % lv.W, i / lv.W) != '=') { floor[i] = true; floorCount++; }
            }
            shown = new bool[fogPx.Length]; fogShow = new Color32[fogPx.Length]; visited.Clear();
            mini.img.texture = full.img.texture = tex;
            mini.fog.texture = full.fog.texture = fogTex;
            marks.Clear(); CampModel.Landmarks(lv, marks);
            BuildGates(lv, mini, 0.7f);
            BuildGates(lv, full, 0.75f);
            area = new Rect(-1f, -1f, 0f, 0f); Layout(lv, Player.I ? (Vector2)Player.I.transform.position : Vector2.zero);
        }

        // ganti lantai: tutup sel lantai lain di kabut, muat lantai ini ke bidang peta penuh, susun ulang nama ruangan
        void Layout(Level lv, Vector2 pp)
        {
            if (HospitalZone.CineRect.width > 0f && area.width > 0f) return;   // cutscene: tetap lantai terakhir
            var a = HospitalWorld.MapArea(pp); floors = a.width > 0f;
            if (!floors) a = new Rect(0f, 0f, lv.W, lv.H);
            if (a == area) return;
            area = a;
            for (int i = 0; i < shown.Length; i++) shown[i] = !floors || HospitalWorld.OnFloor(area, new Vector2(i % lv.W + 0.5f, i / lv.W + 0.5f));
            UploadFog();
            // muat area ke bidangnya dengan rasio aspek tetap
            float s = Mathf.Min(MapW / area.width, MapH / area.height);
            var sz = new Vector2(area.width * s, area.height * s);
            full.root.anchoredPosition = new Vector2(MapX + (MapW - sz.x) * 0.5f, -(MapY + (MapH - sz.y) * 0.5f));
            full.root.sizeDelta = sz; full.size = sz;
            scaleBar.sizeDelta = new Vector2(20f * s, 0.8f); scaleBar.anchoredPosition = new Vector2(MapX + MapW - 20f * s, -172.5f); scaleText.rectTransform.anchoredPosition = new Vector2(MapX + MapW - 20f * s - 13f, -170.5f);
            BuildLabels(lv, s);
        }
        void UploadFog()
        {
            var hide = new Color32(7, 10, 15, 255);
            for (int i = 0; i < fogPx.Length; i++) fogShow[i] = shown[i] ? fogPx[i] : hide;
            fogTex.SetPixels32(fogShow); fogTex.Apply(false);
        }

        void BuildLabels(Level lv, float s)
        {
            foreach (var l in labels) { Destroy(l.title.gameObject); Destroy(l.sub.gameObject); }
            labels.Clear();
            const float K = 0.55f, K2 = 0.42f;
            foreach (var r in lv.rooms)
            {
                if (floors && !HospitalWorld.OnFloor(area, r.interior.center)) continue;
                // "CORRIDOR A - GUDANG SENJATA" -> judul + keterangan kecil
                int cut = r.name.IndexOf(" - ", System.StringComparison.Ordinal);
                var l = new Label { room = r, name = cut > 0 ? r.name.Substring(0, cut) : r.name, detail = cut > 0 ? r.name.Substring(cut + 3) : "" };
                float w = r.interior.width * s;
                var at = new Vector2((r.interior.center.x - area.x) * s, (r.interior.yMax - area.y) * s - 4f);
                l.title = Small(full.labels, l.name, 0, 0, w, 14, UIKit.Grey, K, TextAnchor.UpperCenter, true);
                float drop = (l.title.PreferredHeight(w / K) + 2f) * K + 0.6f;
                l.title.Text = "?";
                l.sub = Small(full.labels, "", 0, 0, w, 10, UIKit.Grey, K2, TextAnchor.UpperCenter, true);
                foreach (var t in new[] { l.title, l.sub })
                {
                    t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
                    t.rectTransform.pivot = new Vector2(0.5f, 1f);
                }
                l.title.rectTransform.anchoredPosition = at;
                l.sub.rectTransform.anchoredPosition = at - new Vector2(0, drop);
                if (visited.Contains(r)) { l.title.Text = l.name; l.title.color = UIKit.White; l.sub.Text = l.detail; }
                labels.Add(l);
            }
        }

        static void BuildGates(Level lv, View v, float k)
        {
            foreach (var im in v.gateBars) Destroy(im.gameObject);
            v.gateBars.Clear(); v.gateGlow.Clear(); v.gateLock.Clear();
            foreach (var d in lv.doors)
            {
                var im = Marker(v.gates, GateOpen, 1f, Art.Frame("pixel", 0));
                v.gateBars.Add(im);
                Image Child(Sprite s, float z) { var g = UIKit.Img(im.transform, s, 0, 0, z, z); var rt = g.rectTransform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.anchoredPosition = Vector2.zero; return g; }
                v.gateGlow.Add(Child(Art.SoftGlow, 1f)); v.gateLock.Add(Child(MapArt.Icon("lock"), v.dot * 1.9f));
                if (string.IsNullOrEmpty(d.mark)) continue;
                var q = Small(im.transform, d.mark, 0, 0, 8, 6, Gold, k, TextAnchor.MiddleCenter).rectTransform; // huruf corridor di samping gerbang
                q.anchorMin = q.anchorMax = q.pivot = new Vector2(0.5f, 0.5f);
                q.anchoredPosition = d.vertical ? new Vector2(-5f, 0) : new Vector2(0, -5.5f);
            }
        }

        // Kabut terbuka di sekitar pemain dan tetap terbuka selama misi.
        void Explore(Level lv, Vector2 p)
        {
            bool dirty = false;
            var c = Level.Cell(p);
            int R = Mathf.CeilToInt(Reveal);
            for (int y = Mathf.Max(0, c.y - R); y <= Mathf.Min(lv.H - 1, c.y + R); y++)
                for (int x = Mathf.Max(0, c.x - R); x <= Mathf.Min(lv.W - 1, c.x + R); x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), p);
                    if (d > Reveal) continue;
                    byte a = (byte)(FogA * Mathf.SmoothStep(0f, 1f, (d - Reveal + 6f) / 6f));
                    int i = x + y * lv.W;
                    if (fogPx[i].a > a) { fogPx[i].a = a; dirty = true; }
                }
            if (dirty) UploadFog();
            var room = lv.RoomAt(p);
            if (room == null || !visited.Add(room)) return;
            foreach (var l in labels) if (l.room == room) { l.title.Text = l.name; l.title.color = UIKit.White; l.sub.Text = l.detail; }
        }

        bool Seen(Vector2 p)
        {
            var c = Level.Cell(p); var lv = Level.I;
            return c.x >= 0 && c.y >= 0 && c.x < lv.W && c.y < lv.H && fogPx[c.x + c.y * lv.W].a < FogA / 2 && shown[c.x + c.y * lv.W];
        }

        // ------------------------------------------------------------ tiap frame
        void Update()
        {
            var g = Game.I;
            bool playing = g && g.State == GameState.Playing && Level.I && Player.I;
            if (Controls.Map && playing) { open = !open; scanT = 0f; }
            if (!playing) open = false;
            Open = open;
            float k = UIRoot.PanelPerHud; // peta lebih besar dari teks HUD supaya tetap terbaca
            miniRoot.localScale = fullFrame.localScale = new Vector3(k, k, 1f);
            mapHint.rectTransform.anchoredPosition = new Vector2(198, -(23 + MiniSize * k + 2));
            mapHint.gameObject.SetActive(playing && !open);
            miniRoot.gameObject.SetActive(playing && !open);
            fullRoot.gameObject.SetActive(playing && open);
            if (!playing) return;
            EnsureTexture();
            if (!tex) return;
            var lv = Level.I; var ms = Mission.I;
            var pp = (Vector2)Player.I.transform.position;
            Layout(lv, pp);

            fogT -= Time.unscaledDeltaTime;
            if (fogT <= 0f)
            {
                fogT = 0.2f;
                Explore(lv, pp);
                if (ms) ms.Route(route); else route.Clear();
            }
            scanT -= Time.unscaledDeltaTime;
            if (scanT <= 0f)
            {
                scanT = 0.6f;
                pickups = FindObjectsByType<Pickup>(FindObjectsInactive.Exclude);
                if (open) Panel(ms);
            }

            var goal = ms ? ms.Target() : null;
            string far = goal.HasValue ? Mathf.RoundToInt(Vector2.Distance(pp, goal.Value)) + " M" : "";
            mapHint.Text = far.Length > 0 ? "TUJUAN " + far + "  [M] PETA" : "[M] PETA";
            if (open)
            {
                distText.Text = far.Length > 0 ? "JARAK " + far : "";
                Draw(full, area, goal);
            }
            else Draw(mini, new Rect(pp.x - MiniCells * 0.5f, pp.y - MiniCells * 0.5f, MiniCells, MiniCells), goal);
        }

        void Panel(Mission ms)
        {
            Vector2 pp = Player.I.transform.position; var here = Level.I.RoomAt(pp);
            string fl = floors ? HospitalWorld.FloorName(pp) + "  -  " : "";
            areaText.Text = here != null ? fl + "LOKASI: " + here.name : fl.TrimEnd(' ', '-');
            if (!ms) return;
            objText.Text = ms.ObjectiveText;
            killText.Text = ms.kills.ToString();
            foeText.Text = Enemy.ActiveCount.ToString();
            int team = 0, seen = 0;
            foreach (var s in Survivor.All) if (s && s.following) team++;
            teamText.Text = team.ToString();
            for (int i = 0; i < floor.Length; i++) if (floor[i] && fogPx[i].a < FogA / 2) seen++;
            exploreText.Text = (floorCount > 0 ? seen * 100 / floorCount : 0) + "%";
            cardRed.color = ms.redKey ? GateRed : Off;
            cardBlue.color = ms.blueKey ? GateBlue : Off;
        }

        // pad = jarak dari tepi saat penanda dijepit; < 0 = disembunyikan bila di luar
        static bool Place(View v, Image m, Rect world, Vector2 p, float pad = -1f)
        {
            var q = new Vector2((p.x - world.x) / world.width * v.size.x, (p.y - world.y) / world.height * v.size.y);
            bool inside = q.x >= -2f && q.y >= -2f && q.x <= v.size.x + 2f && q.y <= v.size.y + 2f;
            if (!inside && pad < 0f) { if (pad > -2f) Hide(m); return false; } // -2: ikon pinjaman, langsung dipakai penanda berikutnya (sisanya disembunyikan HideFrom)
            if (pad >= 0f) { q.x = Mathf.Clamp(q.x, pad, v.size.x - pad); q.y = Mathf.Clamp(q.y, pad, v.size.y - pad); }
            if (!m.gameObject.activeSelf) m.gameObject.SetActive(true);
            m.rectTransform.anchoredPosition = q;
            return true;
        }

        void Draw(View v, Rect world, Vector2? goal)
        {
            var lv = Level.I;
            bool big = v == full;
            float now = Time.unscaledTime;
            v.img.uvRect = v.fog.uvRect = new Rect(world.x / lv.W, world.y / lv.H, world.width / lv.W, world.height / lv.H);
            DrawGates(v, world, big, now);
            DrawItems(v, world, big);
            DrawLandmarks(v, world, big);
            DrawRoute(v, world, big, now);
            DrawPeople(v, world);
            DrawMarks(v, world, goal, big ? 3f : 4f, now);
        }

        // gerbang: merah/biru berdenyut selama terkunci, pucat bila boleh lewat
        void DrawGates(View v, Rect world, bool big, float now)
        {
            var doors = Level.I.doors;
            float unit = v.size.x / world.width, thick = big ? 1.6f : 2f;
            for (int i = 0; i < v.gateBars.Count && i < doors.Count; i++)
            {
                var d = doors[i]; var im = v.gateBars[i];
                if (floors && !area.Contains(d.Center)) { Hide(im); continue; }
                if (!Place(v, im, world, d.Center)) continue;
                bool shut = d.kind != DoorKind.Auto && !d.unlockedByKey;
                im.rectTransform.sizeDelta = d.vertical ? new Vector2(thick, d.Bounds.height * unit) : new Vector2(d.Bounds.width * unit, thick);
                var col = !shut ? GateOpen : d.kind == DoorKind.Red ? GateRed : GateBlue;
                col.a = shut ? 0.65f + 0.35f * Mathf.Sin(now * 5f) : 0.85f;
                im.color = col;
                // pendar di sekitar gerbang; yang masih terkunci diberi gembok
                var sz = im.rectTransform.sizeDelta; v.gateGlow[i].rectTransform.sizeDelta = d.vertical ? new Vector2(thick * 7f, sz.y * 1.7f) : new Vector2(sz.x * 1.7f, thick * 7f); v.gateGlow[i].color = new Color(col.r, col.g, col.b, shut ? 0.5f * col.a : 0.22f);
                v.gateLock[i].gameObject.SetActive(shut); v.gateLock[i].color = Color.Lerp(d.kind == DoorKind.Red ? GateRed : GateBlue, Color.white, 0.45f);
            }
        }

        // barang di area yang sudah dijelajahi
        void DrawItems(View v, Rect world, bool big)
        {
            int n = 0;
            float s = v.dot * (big ? 1.5f : 1.8f);
            foreach (var c in Level.I.crates) if (c && !c.opened) Item(v, world, c.transform.position, "box", Chest, s, ref n);
            foreach (var p in pickups)
            {
                if (!p || !p.isActiveAndEnabled) continue;
                switch (p.kind)
                {
                    case PickupKind.Health: case PickupKind.BigHealth: Item(v, world, p.transform.position, "cross", Med, s, ref n); break;
                    case PickupKind.Ammo: case PickupKind.Supply: Item(v, world, p.transform.position, "ammo", Ammo, s, ref n); break;
                    case PickupKind.Armor: case PickupKind.ArmorMax: Item(v, world, p.transform.position, "box", Lost, s, ref n); break;
                    case PickupKind.Weapon: Item(v, world, p.transform.position, "diamond", Color.white, s, ref n); break;
                }
            }
            HideFrom(v.itemPool, n);
        }

        void Item(View v, Rect world, Vector2 p, string icon, Color c, float s, ref int n)
        {
            if (!Seen(p)) return;
            var im = Pooled(v.itemPool, n, v.items, s, MapArt.Icon(icon));
            if (!Place(v, im, world, p, -2f)) return;
            im.sprite = MapArt.Icon(icon); im.color = c; n++;
        }

        static Vector2 Spot(View v, Rect world, Vector2 p) => new Vector2((p.x - world.x) / world.width * v.size.x, (p.y - world.y) / world.height * v.size.y);

        // rute ke tujuan: garis emas bertepi gelap yang dihaluskan, dengan chevron yang mengalir ke arah tujuan
        void DrawRoute(View v, Rect world, bool big, float now)
        {
            int n = 0, k = 0, c = route.Count; line.Clear();
            if (c > 1)
            {
                line.Add(Spot(v, world, Player.I.transform.position));
                for (int i = 1; i < c; i++) line.Add(Spot(v, world, i < c - 1 ? (route[i - 1] + route[i] * 2f + route[i + 1]) * 0.25f : route[i]));
            }
            float lo = big ? 2.3f : 2.6f, hi = big ? 1.1f : 1.3f, gap = big ? 11f : 10f, run = 0f, flow = now * (big ? 9f : 11f), m = 3f;
            for (int i = line.Count - 1; i > 0; i--) // dari tujuan ke pemain: chevron tidak melompat saat pemain berjalan
            {
                Vector2 b = line[i], a = line[i - 1], d = b - a; float len = d.magnitude; if (len < 0.01f) continue; d /= len; float start = run; run += len;
                if (Mathf.Max(a.x, b.x) < -m || Mathf.Max(a.y, b.y) < -m || Mathf.Min(a.x, b.x) > v.size.x + m || Mathf.Min(a.y, b.y) > v.size.y + m) continue;
                var rot = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                void Seg(List<Image> pool, RectTransform layer, float w, Color col) { var im = Pooled(pool, n, layer, 1f, Art.Frame("pixel", 0)); if (!im.gameObject.activeSelf) im.gameObject.SetActive(true); im.rectTransform.anchoredPosition = (a + b) * 0.5f; im.rectTransform.localRotation = rot; im.rectTransform.sizeDelta = new Vector2(len + w * 0.45f, w); im.color = col; }
                Seg(v.lineLo, v.routeLo, lo, new Color(0.05f, 0.03f, 0.01f, 0.75f)); Seg(v.lineHi, v.routeHi, hi, new Color(1f, 0.74f, 0.18f, 0.92f)); n++;
                for (float s = Mathf.Ceil((start + flow) / gap) * gap - flow; s < run; s += gap)
                {
                    var im = Pooled(v.dots, k, v.route, big ? 3.4f : 4f, MapArt.Icon("chevron")); if (!im.gameObject.activeSelf) im.gameObject.SetActive(true);
                    im.rectTransform.anchoredPosition = b - d * (s - start); im.rectTransform.localRotation = rot; im.color = new Color(1f, 0.93f, 0.62f, 1f); k++;
                }
            }
            HideFrom(v.lineLo, n); HideFrom(v.lineHi, n); HideFrom(v.dots, k);
        }

        // bangunan penting pos militer: menara jaga, tank, tenda medis (setelah areanya dijelajahi)
        void DrawLandmarks(View v, Rect world, bool big)
        {
            int n = 0; float s = v.dot * (big ? 2.1f : 2.6f);
            foreach (var q in marks)
            {
                if (!Seen(q.at)) continue; var im = Pooled(v.land, n, v.gates, s, MapArt.Icon(q.icon)); if (!Place(v, im, world, q.at, -2f)) continue;
                im.sprite = MapArt.Icon(q.icon); im.color = q.icon == "medic" ? Medis : Army; n++;
            }
            HideFrom(v.land, n);
        }

        void DrawPeople(View v, Rect world)
        {
            // zombie yang sedang memburu (tank lebih besar dan jingga)
            int n = 0;
            foreach (var e in Enemy.Alive)
            {
                if (!e || !e.Active || (floors && !area.Contains(e.At))) continue;
                var q = Spot(v, world, e.At); if (q.x < -2f || q.y < -2f || q.x > v.size.x + 2f || q.y > v.size.y + 2f) continue;
                bool tank = e.def.id == "tank";
                v.swarm.Add(q, v.dot * (tank ? 1.6f : 1f), tank ? new Color(1f, 0.5f, 0.15f) : Foe);
                if (++n >= 160) break;
            }
            v.swarm.Flush();

            // survivor: yang belum ikut hanya tampak bila areanya sudah dijelajahi
            n = 0;
            foreach (var s in Survivor.All)
            {
                if (!s || (!s.following && !Seen(s.transform.position)) || (floors && !area.Contains(s.transform.position))) continue;
                var im = Pooled(v.survivors, n, v.foes, v.dot * 1.4f, MapArt.Icon("dot"));
                if (!Place(v, im, world, s.transform.position, -2f)) continue;
                im.color = s.following ? Friend : Lost; n++;
            }
            HideFrom(v.survivors, n);
        }

        void DrawMarks(View v, Rect world, Vector2? goal, float pad, float now)
        {
            var b = Boss.I;
            if (b && b.Awake && !b.IsDead)
            {
                Place(v, v.boss, world, b.transform.position, pad);
                v.boss.rectTransform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(now * 7f));
            }
            else Hide(v.boss);

            var ex = Level.I.extraction;
            if (ex && ex.active)
            {
                Place(v, v.heli, world, ex.transform.position, pad);
                v.heli.rectTransform.localScale = Vector3.one * (1f + 0.1f * Mathf.Sin(now * 5f));
            }
            else Hide(v.heli);

            // tujuan: permata kuning + cincin yang melebar; menempel di tepi minimap bila di luar jangkauan
            if (goal.HasValue)
            {
                Place(v, v.target, world, goal.Value, pad);
                Place(v, v.ring, world, goal.Value, pad);
                float q = Mathf.Repeat(now * 0.9f, 1f);
                v.ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 2f, q);
                v.ring.color = new Color(Gold.r, Gold.g, Gold.b, 1f - q);
            }
            else { Hide(v.target); Hide(v.ring); }

            // pemain: panah + sorot pandang ke arah bidik
            var a = Player.I.AimDir;
            Place(v, v.cone, world, Player.I.transform.position, 0f);
            Place(v, v.player, world, Player.I.transform.position, 0f); Place(v, v.pulse, world, Player.I.transform.position, 0f);
            float w = Mathf.Repeat(now * 0.7f, 1f); v.pulse.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.9f, w); v.pulse.color = new Color(Cyan.r, Cyan.g, Cyan.b, (1f - w) * 0.7f);
            v.cone.rectTransform.localRotation = v.player.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(a.y, a.x) * Mathf.Rad2Deg);
        }

        void OnDestroy() { Open = false; if (tex) Destroy(tex); if (fogTex) Destroy(fogTex); }
    }

    // Semua titik zombie di peta dalam satu gambar (satu mesh), bukan satu Image per zombie yang masing-masing dihitung ulang tiap frame.
    [RequireComponent(typeof(CanvasRenderer))]
    public class MapDots : UnityEngine.UI.MaskableGraphic
    {
        readonly List<Vector4> cur = new List<Vector4>(), shown = new List<Vector4>(); readonly List<Color32> curC = new List<Color32>(), shownC = new List<Color32>();
        Sprite sprite;
        public override Texture mainTexture => sprite ? sprite.texture : s_WhiteTexture;
        public void Bind(Sprite s) { sprite = s; raycastTarget = false; SetMaterialDirty(); }
        public void Add(Vector2 p, float size, Color c) { cur.Add(new Vector4(p.x, p.y, size, 0f)); curC.Add(c); }
        public void Flush()
        {
            if (cur.Count > 0 || shown.Count > 0) { shown.Clear(); shown.AddRange(cur); shownC.Clear(); shownC.AddRange(curC); SetVerticesDirty(); }
            cur.Clear(); curC.Clear();
        }
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear(); if (!sprite) return;
            var uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite); var r = rectTransform.rect; var m = rectTransform.localToWorldMatrix; float k = Mathf.Max(1e-4f, m.m00);
            for (int i = 0; i < shown.Count; i++)
            {
                // tepi dibulatkan ke piksel layar, sama seperti Image di kanvas pixelPerfect
                var d = shown[i]; float h = d.z * 0.5f, x = r.xMin + d.x, y = r.yMin + d.y;
                float x0 = (Mathf.Round((x - h) * k + m.m03) - m.m03) / k, x1 = (Mathf.Round((x + h) * k + m.m03) - m.m03) / k, y0 = (Mathf.Round((y - h) * k + m.m13) - m.m13) / k, y1 = (Mathf.Round((y + h) * k + m.m13) - m.m13) / k;
                int b = vh.currentVertCount; var c = shownC[i];
                vh.AddVert(new Vector3(x0, y0), c, new Vector2(uv.x, uv.y)); vh.AddVert(new Vector3(x0, y1), c, new Vector2(uv.x, uv.w)); vh.AddVert(new Vector3(x1, y1), c, new Vector2(uv.z, uv.w)); vh.AddVert(new Vector3(x1, y0), c, new Vector2(uv.z, uv.y));
                vh.AddTriangle(b, b + 1, b + 2); vh.AddTriangle(b + 2, b + 3, b);
            }
        }
    }
}
