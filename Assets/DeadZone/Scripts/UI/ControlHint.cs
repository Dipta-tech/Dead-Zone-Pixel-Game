using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Diagram kontrol di tengah bawah HUD: keycap + mouse, tiap tombol dihubungkan garis titik-titik ke label aksinya.
    // Koordinat "p" = 1/3 satuan HUD (1 piksel layar di 1920x1080), diukur dari kiri-atas panel.
    // Kapan muncul/hilang tetap diatur HUD (hintT); di sini hanya gambar dan posisinya.
    public class ControlHint : MonoBehaviour
    {
        const float P = 1f / 3f, W = 958f, H = 194f;   // tinggi 194p = 18% layar 1080p
        const float TextK = 2f / 3f;                   // label & huruf tombol: 2/3 teks HUD
        const float TextH = 14f, CharP = 2f;           // tinggi huruf dan lebar satu piksel font, dalam p
        const float Margin = 4f, SideW = 156f, SideH = 62f; // jarak dari tepi bawah; panel senjata kiri bawah (satuan HUD)
        static readonly Color Line = new Color(0.91f, 0.93f, 0.96f, 0.6f);

        RectTransform rt;
        CanvasGroup group;
        float builtScale = -1f;
        static Texture2D dashTex;
        static Sprite dotSprite;
        internal static void ResetStatics() { dashTex = null; dotSprite = null; }

        // Tepi atas panel (satuan HUD dari bawah layar) selama panel duduk di tepi bawah; 0 = tidak perlu dihindari toast.
        public float Top => gameObject.activeSelf && rt.anchoredPosition.y <= Margin ? Margin + H * P : 0f;

        public static ControlHint Create(Transform parent)
        {
            var r = UIKit.Rect(parent, "ControlHint", new Vector2(0.5f, 0f), new Vector2(0, Margin), new Vector2(W * P, H * P));
            var c = r.gameObject.AddComponent<ControlHint>();
            c.rt = r;
            c.group = r.gameObject.AddComponent<CanvasGroup>();
            c.group.blocksRaycasts = c.group.interactable = false;
            r.gameObject.SetActive(false);
            return c;
        }

        public void Tick(float alpha, Vector2 hudSize)
        {
            bool on = alpha > 0f;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on) return;
            group.alpha = alpha;
            if (!Mathf.Approximately(builtScale, UIRoot.HudScale)) Build(UIRoot.HudScale);
            // layar sempit: naik ke atas panel senjata supaya tidak menimpanya
            bool clash = hudSize.x * 0.5f - W * P * 0.5f < SideW;
            rt.anchoredPosition = new Vector2(0f, clash ? SideH + Margin : Margin);
        }

        // ------------------------------------------------------------ isi panel
        void Build(float scale)
        {
            builtScale = scale;
            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
            // piksel layar per piksel sprite, dibulatkan supaya pixel art tetap tajam di semua HudScale
            float thick = Mathf.Max(1f, Mathf.Round(scale * 2f / 3f)), thin = scale < 3f ? 0.5f : Mathf.Round(scale / 3f); // layar kecil: outline 1 px supaya huruf muat
            float big = thick / scale, small = thin / scale; // satuan HUD per piksel sprite

            // ---- kiri: WASD (T terbalik) + Shift, label di sisi kiri
            const float K = 42f, G = 3f, KX = 136f, Lab = 96f;
            float y3 = H - K, y2 = y3 - K - 5f, y1 = y2 - K - G;
            Key("W", KX + K + G, y1, K, K, big);
            Key("A", KX, y2, K, K, big); Key("S", KX + K + G, y2, K, K, big); Key("D", KX + (K + G) * 2f, y2, K, K, big);
            Key("SHIFT", KX, y3, K * 2f + G, K, big);
            LeftLabel("BERGERAK", Lab, y2 + 17f, KX);
            LeftLabel("SPRINT", Lab, y3 + 17f, KX);

            // ---- tengah: mouse, label ke atas (bidik), kiri (tembak), kanan (granat)
            const float MX = 448f;
            float px = big / P, mw = 48f * px, mh = 72f * px, mx = MX - mw * 0.5f, my = H - mh;
            foreach (var n in new[] { "mouse_body", "mouse_left", "mouse_right" }) Img(Art.Single(n), mx, my, mw, mh);
            float edge = 3f * px, btn = my + 20f * px; // tepi badan mouse & tengah tombolnya
            Label("BIDIK", MX, 0f, 1);
            VLine(MX, TextH + 4f, my + 2f * px); Dot(MX, my + 2f * px);
            LeftLabel("TEMBAK", mx - 34f, btn, mx + edge);
            float gx = mx + mw + 26f;
            Key("G", gx, btn - 11f, 30f, 26f, small);
            HLine(mx + mw - edge, gx - 3f, btn); Dot(mx + mw - edge, btn);
            RightLabel("GRANAT", gx + 30f, gx + 58f, btn);

            // ---- kanan: kolom tombol lain, label rata kiri
            const float CX = 678f, LX = 806f, Step = 28f;
            string[,] rows = { { "R", "", "RELOAD" }, { "E", "", "BUKA PETI" }, { "Q", "1-7", "GANTI SENJATA" }, { "F", "", "SENTER" }, { "N", "", "NIGHT VISION" }, { "TAB", "", "INVENTORY" }, { "M", "", "PETA" } };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = i * Step, x = CX;
                for (int k = 0; k < 2; k++)
                {
                    string s = rows[i, k]; if (s == "") continue;
                    float w = s.Length == 1 ? 30f : 52f;
                    if (k > 0) x += 3f;
                    Key(s, x, y, w, 26f, small); x += w;
                }
                RightLabel(rows[i, 2], x, LX, y + 11f);
            }
        }

        // Label di kiri, garis ke kanan, dot di tepi tombol (x = tepi kiri tombol, cy = garis tengah).
        void LeftLabel(string s, float right, float cy, float x) { Label(s, right, cy - TextH * 0.5f, 2); HLine(right + 6f, x, cy); Dot(x, cy); }
        // Dot di tepi kanan tombol, garis ke kanan, label di ujungnya.
        void RightLabel(string s, float x, float left, float cy) { Label(s, left, cy - TextH * 0.5f, 0); HLine(x, left - 5f, cy); Dot(x, cy); }

        // Keycap 9-slice. Muka tombol = tinggi dikurangi skirt 4 piksel sprite di bawah; huruf ditaruh di tengah muka.
        void Key(string s, float x, float y, float w, float h, float unit)
        {
            var im = Img(Art.Single("keycap"), x, y, w, h);
            im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1f / unit; // sprite 16 PPU di kanvas 16 PPU
            float face = h - 4f * unit / P;
            Text(s, x + (w - PixelText.Measure(s) * CharP) * 0.5f, y + (face - TextH) * 0.5f, false);
        }

        void Label(string s, float x, float y, int align) => Text(s, x - PixelText.Measure(s) * CharP * 0.5f * align, y, true); // 0 kiri, 1 tengah, 2 kanan

        void Text(string s, float x, float y, bool outline)
        {
            var t = UIKit.Text(rt, s, x * P, y * P, PixelText.Measure(s), 8, UIKit.White);
            t.rectTransform.localScale = new Vector3(TextK, TextK, 1f);
            t.shadow = false;
            if (!outline) return;
            var o = t.gameObject.AddComponent<Outline>(); // terbaca di atas jalan yang terang
            o.effectColor = new Color(0f, 0f, 0f, 0.9f); o.effectDistance = new Vector2(0.8f, -0.8f);
        }

        Image Img(Sprite s, float x, float y, float w, float h) => UIKit.Img(rt, s, x * P, y * P, w * P, h * P);

        // ------------------------------------------------------------ garis titik-titik
        void HLine(float x0, float x1, float cy) => Dashes(x0, cy - 1f, x1 - x0, 2f, true);
        void VLine(float cx, float y0, float y1) => Dashes(cx - 1f, y0, 2f, y1 - y0, false);

        void Dashes(float x, float y, float w, float h, bool horizontal)
        {
            if (w <= 0f || h <= 0f) return;
            if (!dashTex)
            {
                dashTex = new Texture2D(6, 6, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                for (int i = 0; i < 36; i++) dashTex.SetPixel(i % 6, i / 6, new Color(1, 1, 1, i % 6 < 2 && i / 6 < 2 ? 1f : 0f)); // titik 2p, jarak 4p
                dashTex.Apply();
            }
            var r = UIKit.TL(rt, "Leader", x * P, y * P, w * P, h * P);
            var im = r.gameObject.AddComponent<RawImage>();
            im.texture = dashTex; im.color = Line; im.raycastTarget = false;
            im.uvRect = horizontal ? new Rect(0, 0, w / 6f, 2f / 6f) : new Rect(0, 0, 2f / 6f, h / 6f);
            Shade(r);
        }

        void Dot(float cx, float cy)
        {
            if (!dotSprite)
            {
                var t = new Texture2D(6, 6, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
                for (int i = 0; i < 36; i++) { int x = i % 6, y = i / 6; t.SetPixel(x, y, new Color(1, 1, 1, (x == 0 || x == 5) && (y == 0 || y == 5) ? 0f : 1f)); }
                t.Apply();
                dotSprite = Sprite.Create(t, new Rect(0, 0, 6, 6), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            }
            var im = Img(dotSprite, cx - 3f, cy - 3f, 6f, 6f);
            im.color = new Color(Line.r, Line.g, Line.b, 1f); // penanda sentuh: penuh, supaya terlihat di atas outline amber
            Shade(im.rectTransform);
        }

        static void Shade(RectTransform r)
        {
            var s = r.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.8f); s.effectDistance = new Vector2(P, -P);
        }
    }
}
