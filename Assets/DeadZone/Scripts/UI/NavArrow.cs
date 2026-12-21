using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Penunjuk arah kuning di layar: panah emas berfaset dengan cahaya, dua chevron yang mengalir ke arah tujuan, dan plakat
    // kecil berisi nama gerbang + jaraknya. Gerbang di luar layar: panah menempel di tepi layar dan menunjuk ke arahnya. Gerbang
    // sudah terlihat: panah meluncur ke atas gerbang, menunjuk ke bawah sambil memantul. Perpindahan keduanya halus.
    public class NavArrow : MonoBehaviour
    {
        static Sprite arrowSpr, pillSpr;
        internal static void ResetStatics() { arrowSpr = pillSpr = null; }
        static readonly Color Gold = new Color(1f, 0.80f, 0.24f);
        const float TextK = 0.62f;

        RectTransform hud, body; CanvasGroup group; Image halo, arrow, ring, plate; readonly Image[] flow = new Image[2];
        PixelText title, dist; float alpha, onGate, angle, popT; bool live, lastGate; Vector2 lastTarget;

        public static NavArrow Create(RectTransform hud)
        {
            var root = UIKit.Rect(hud, "NavArrow", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            var n = root.gameObject.AddComponent<NavArrow>(); n.hud = hud; n.group = root.gameObject.AddComponent<CanvasGroup>(); n.group.alpha = 0f; n.group.blocksRaycasts = false;
            n.plate = n.Img(root, Pill, 40f, 14f, Color.white); n.plate.type = Image.Type.Sliced; n.plate.pixelsPerUnitMultiplier = 0.6f;
            n.title = n.Label(new Color(1f, 0.90f, 0.62f)); n.dist = n.Label(UIKit.White);
            n.body = UIKit.Rect(root, "Body", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            n.halo = n.Img(n.body, Art.SoftGlow, 34f, 34f, Gold); n.ring = n.Img(n.body, MapArt.Icon("ring"), 16f, 16f, Gold);
            for (int i = 0; i < 2; i++) n.flow[i] = n.Img(n.body, MapArt.Icon("chevron"), 8f, 10f, Gold);
            n.arrow = n.Img(n.body, Arrow, 17f, 17f, Color.white);
            return n;
        }
        Image Img(Transform p, Sprite s, float w, float h, Color c)
        {
            var im = UIKit.Img(p, s, 0, 0, w, h, c); var r = im.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.anchoredPosition = Vector2.zero; im.raycastTarget = false; return im;
        }
        PixelText Label(Color c)
        {
            var t = UIKit.Text(transform, "", 0, 0, 160, 8, c, 1, TextAnchor.UpperCenter); var r = t.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f); r.localScale = new Vector3(TextK, TextK, 1f); return t;
        }

        static bool Card => Mission.I && Mission.I.CardCall; // sesudah bantuan udara: menuntun ke kartu akses LV 2 & tetap melayang di atasnya saat terlihat
        static string NameOf(Vector2 at, bool gate)
        {
            if (Boss.I && Boss.I.Awake && !Boss.I.IsDead) return "BOSS ZOMBIE"; // sedang bertarung melawan boss
            if (gate && CampModel.IsGateWay(at)) return "MASUK GERBANG POS MILITER";
            if (Card) return "AMBIL KARTU AKSES LV 2";
            if (!gate) return "TUJUAN";
            foreach (var d in Level.I.doors) if ((d.Center - at).sqrMagnitude < 0.5f) return !string.IsNullOrEmpty(d.mark) ? "GERBANG " + d.mark : "GERBANG";
            return "LEWAT SINI";
        }

        public void Tick(Vector2? target, bool gate, bool playing)
        {
            float dt = Time.unscaledDeltaTime, now = Time.unscaledTime; bool show = false;
            if (target.HasValue && playing && CameraRig.I && Player.I)
            {
                var at = target.Value; Vector3 vp = CameraRig.I.cam.WorldToViewportPoint(at);
                bool behind = vp.z < 0f; // kamera 3D: target jauh di belakang bidang kamera -> koordinat terbalik
                float m = onGate > 0.5f ? 0.02f : 0.05f; // histeresis: tidak bolak-balik di ambang tepi layar
                bool inside = !behind && vp.x > m && vp.x < 1f - m && vp.y > m + 0.02f && vp.y < 0.98f - m;
                show = !inside || gate || Card;
                if (show)
                {
                    var size = hud.rect.size; float k = UIRoot.PanelPerHud; Vector2 q = new Vector2((vp.x - 0.5f) * size.x, (vp.y - 0.5f) * size.y), dir = behind ? -q : q; if (dir.sqrMagnitude < 0.01f) dir = Vector2.up;
                    if ((at - lastTarget).sqrMagnitude > 4f || gate != lastGate || title.Text != NameOf(at, gate)) { lastTarget = at; lastGate = gate; popT = 0.5f; title.Text = NameOf(at, gate); } // tujuan baru: membesar sekejap
                    bool fresh = !live || alpha <= 0.01f; live = true;
                    onGate = fresh ? (inside ? 1f : 0f) : Mathf.MoveTowards(onGate, inside ? 1f : 0f, dt * 3.2f); float g = onGate * onGate * (3f - 2f * onGate);
                    // di tepi layar; sudut kanan atas dikosongkan untuk minimap
                    float hw = size.x * 0.5f - 15f * k, hh = size.y * 0.5f - 22f * k; var edge = dir * Mathf.Min(hw / Mathf.Max(0.001f, Mathf.Abs(dir.x)), hh / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                    float bx = size.x * 0.5f - 72f * k, by = size.y * 0.5f - 23f - 78f * k;
                    if (edge.x > bx && edge.y > by) { if (Mathf.Abs(dir.x) / hw > Mathf.Abs(dir.y) / hh) edge.y = by; else edge.x = bx; }
                    float bob = Mathf.Abs(Mathf.Sin(now * 3.6f)); var over = new Vector2(Mathf.Clamp(q.x, -hw, hw), Mathf.Min(q.y + (17f + 5f * bob) * k, hh));
                    float deg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, want = Mathf.LerpAngle(deg, -90f, g); angle = fresh ? want : Mathf.LerpAngle(angle, want, 1f - Mathf.Exp(-16f * dt));
                    transform.localPosition = Vector2.Lerp(edge, over, g); transform.localScale = Vector3.one * k;
                    body.localRotation = Quaternion.Euler(0f, 0f, angle);
                    popT = Mathf.Max(0f, popT - dt); body.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(now * 5f) + 0.55f * popT);
                    for (int i = 0; i < 2; i++)
                    {   // chevron mengalir dari belakang menuju panah
                        float f = Mathf.Repeat(now * 1.3f + i * 0.5f, 1f); flow[i].rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-21f, -9f, f), 0f);
                        flow[i].color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Sin(f * Mathf.PI) * 0.85f); flow[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.65f, 1f, f);
                    }
                    float w = Mathf.Repeat(now * 0.8f, 1f); ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.9f, 2.1f, w); ring.color = new Color(Gold.r, Gold.g, Gold.b, (1f - w) * 0.45f);
                    halo.color = new Color(Gold.r, Gold.g, Gold.b, 0.20f + 0.08f * Mathf.Sin(now * 5f));
                    // plakat di sisi dalam layar (tepi) atau di atas panah (gerbang terlihat)
                    dist.Text = Mathf.RoundToInt(Vector2.Distance(Player.I.transform.position, at)) + " M";
                    float pw = Mathf.Max(title.Width, dist.Width) * TextK + 9f; plate.rectTransform.sizeDelta = new Vector2(pw, 15f); var n = dir.normalized;
                    var side = new Vector2(-n.x * (24f + pw * 0.5f), -n.y * 31f); var place = Vector2.Lerp(side, new Vector2(0f, 31f), g);
                    float room = size.x * 0.5f / k - pw * 0.5f - 3f, x0 = transform.localPosition.x / k; place.x = Mathf.Clamp(place.x + x0, -room, room) - x0; // tidak keluar layar
                    if (transform.localPosition.y / k + place.y > size.y * 0.5f / k - 9f) place = new Vector2(place.x + (place.x < 0f ? -1f : 1f) * (20f + pw * 0.5f) * g, 0f);
                    plate.rectTransform.anchoredPosition = place; title.rectTransform.anchoredPosition = place + new Vector2(0f, 2.7f); dist.rectTransform.anchoredPosition = place + new Vector2(0f, -3.6f);
                }
            }
            alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, dt * 5f); group.alpha = playing ? alpha : 0f; if (alpha <= 0f) live = false;
        }

        // ------------------------------------------------------------ gambar
        static readonly Vector2[] V = { new Vector2(0.80f, 0f), new Vector2(-0.60f, 0.64f), new Vector2(-0.28f, 0f), new Vector2(-0.60f, -0.64f) };
        static float Dist(Vector2 p)
        {
            float d = 1e9f, s = 1f;
            for (int i = 0; i < 4; i++)
            {
                Vector2 a = V[i], b = V[(i + 1) % 4], e = b - a, w = p - a; d = Mathf.Min(d, (w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e))).sqrMagnitude);
                bool c1 = p.y >= a.y, c2 = p.y < b.y, c3 = e.x * w.y > e.y * w.x; if (c1 && c2 && c3 || !c1 && !c2 && !c3) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }
        // panah emas: setengah atas terkena cahaya, setengah bawah teduh, tepi gelap, dan pendar kuning di sekelilingnya
        static Sprite Arrow
        {
            get
            {
                if (arrowSpr) return arrowSpr; const int Z = 128; var px = new Color32[Z * Z]; const float aa = 2.4f / Z;
                Color hi = new Color(1f, 0.93f, 0.50f), mid = new Color(1f, 0.77f, 0.16f), lo = new Color(0.80f, 0.45f, 0.04f);
                for (int y = 0; y < Z; y++)
                    for (int x = 0; x < Z; x++)
                    {
                        var p = new Vector2((x + 0.5f) / Z * 2f - 1f, (y + 0.5f) / Z * 2f - 1f); float d = Dist(p) - 0.06f, g = Mathf.Clamp01((p.x + 0.6f) / 1.4f);
                        var c = Color.Lerp(Color.Lerp(lo, mid, 0.15f + 0.75f * g), Color.Lerp(mid, hi, 0.10f + 0.80f * g), 0.5f + p.y / 0.02f);
                        c = Color.Lerp(c, p.y > 0f ? new Color(1f, 0.97f, 0.74f) : new Color(1f, 0.80f, 0.30f), Mathf.Clamp01((d + 0.085f) / 0.02f) * 0.75f);
                        if (Mathf.Abs(p.y) < 0.016f) c = Color.Lerp(c, new Color(1f, 0.98f, 0.8f), 0.5f);
                        c = Color.Lerp(new Color(0.10f, 0.055f, 0.01f), c, 0.5f - d / aa); float o = Mathf.Clamp01(0.5f - (d - 0.085f) / aa);
                        float glow = Mathf.Exp(-Mathf.Max(0f, d - 0.06f) * 7f) * 0.42f * Mathf.Clamp01((1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) / 0.12f), all = o + glow * (1f - o);
                        c = Color.Lerp(new Color(1f, 0.72f, 0.15f), c, all > 0f ? o / all : 0f); c.a = all; px[x + y * Z] = c;
                    }
                return arrowSpr = MapArt.Make(px, Z, "NavArrow");
            }
        }
        // plakat gelap bersudut bulat dengan garis tepi emas (9-slice)
        static Sprite Pill
        {
            get
            {
                if (pillSpr) return pillSpr; const int Z = 64; const float R = 18f; var px = new Color32[Z * Z];
                for (int y = 0; y < Z; y++)
                    for (int x = 0; x < Z; x++)
                    {
                        var q = new Vector2(Mathf.Max(0f, Mathf.Abs(x + 0.5f - Z * 0.5f) - (Z * 0.5f - 2f - R)), Mathf.Max(0f, Mathf.Abs(y + 0.5f - Z * 0.5f) - (Z * 0.5f - 2f - R))); float d = q.magnitude - R;
                        var c = Color.Lerp(new Color(0.03f, 0.04f, 0.06f, 0.84f), new Color(1f, 0.78f, 0.26f, 0.95f), Mathf.Clamp01(1.8f - Mathf.Abs(d + 2.4f))); c.a *= Mathf.Clamp01(0.5f - d); px[x + y * Z] = c;
                    }
                var t = new Texture2D(Z, Z, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "NavPill" }; t.SetPixels32(px); t.Apply(false, true);
                return pillSpr = Sprite.Create(t, new Rect(0, 0, Z, Z), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * 24f);
            }
        }
    }
}
