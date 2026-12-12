using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Teks pixel dari atlas font 5x7 (Resources/Art/font). Skala bilangan bulat agar tetap tajam.
    [RequireComponent(typeof(CanvasRenderer))]
    public class PixelText : MaskableGraphic
    {
        [SerializeField] string text = "";
        public int scale = 1;
        public TextAnchor align = TextAnchor.UpperLeft;
        public bool shadow = true;
        public bool wrap;
        public Color shadowColor = new Color(0.05f, 0.06f, 0.08f, 0.9f);
        public int lineGap = 2;

        static Sprite[] glyphs;
        static Dictionary<char, int> index;
        internal static void ResetStatics() { glyphs = null; index = null; }

        public static Sprite[] Glyphs
        {
            get
            {
                if (glyphs == null)
                {
                    glyphs = Art.Frames("font");
                    index = new Dictionary<char, int>();
                    for (int i = 0; i < FontData.Chars.Length; i++) index[FontData.Chars[i]] = i;
                }
                return glyphs;
            }
        }

        public override Texture mainTexture => Glyphs.Length > 0 ? Glyphs[0].texture : s_WhiteTexture;

        public int Width => Measure(text, scale);

        public string Text
        {
            get => text;
            set { if (value != text) { text = value ?? ""; SetVerticesDirty(); } }
        }

        static char Norm(char c)
        {
            c = char.ToUpperInvariant(c);
            switch (c)
            {
                case '·': case '•': return '-';
                case '×': return 'X';
                case '—': case '–': return '-';
                case '→': return '>';
                case '←': return '<';
            }
            return c;
        }

        static int Advance(char c)
        {
            var g = Glyphs;
            return index.TryGetValue(c, out var i) ? FontData.Widths[i] + 1 : 4;
        }

        public static int Measure(string s, int scale = 1)
        {
            int best = 0, cur = 0;
            foreach (var raw in s)
            {
                if (raw == '\n') { best = Mathf.Max(best, cur); cur = 0; continue; }
                cur += Advance(Norm(raw));
            }
            return (Mathf.Max(best, cur) - 1) * scale;
        }

        List<string> Lines(float maxW)
        {
            var res = new List<string>();
            foreach (var para in text.Split('\n'))
            {
                if (!wrap || maxW <= 0) { res.Add(para); continue; }
                string line = "";
                foreach (var word in para.Split(' '))
                {
                    string t = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && Measure(t, scale) > maxW) { res.Add(line); line = word; }
                    else line = t;
                }
                res.Add(line);
            }
            return res;
        }

        public int PreferredHeight(float width)
        {
            var saved = wrap;
            int n = Lines(width).Count;
            return n * (7 + lineGap) * scale - lineGap * scale;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var g = Glyphs;
            if (g.Length == 0 || string.IsNullOrEmpty(text)) return;
            var r = rectTransform.rect;
            var lines = Lines(r.width);
            int lh = (7 + lineGap) * scale;
            int totalH = lines.Count * lh - lineGap * scale;
            float y0;
            int v = (int)align / 3; // 0 atas, 1 tengah, 2 bawah
            int h = (int)align % 3; // 0 kiri, 1 tengah, 2 kanan
            if (v == 0) y0 = r.yMax;
            else if (v == 1) y0 = r.center.y + totalH / 2f;
            else y0 = r.yMin + totalH;
            y0 = Mathf.Round(y0);
            var tex = g[0].texture;
            float tw = tex.width, th = tex.height;
            for (int pass = shadow ? 0 : 1; pass < 2; pass++)
            {
                Color32 col = pass == 0 ? (Color32)new Color(shadowColor.r, shadowColor.g, shadowColor.b, shadowColor.a * color.a) : (Color32)color;
                float off = pass == 0 ? scale : 0;
                for (int li = 0; li < lines.Count; li++)
                {
                    string line = lines[li];
                    int w = Measure(line, scale);
                    float x = h == 0 ? r.xMin : h == 1 ? r.center.x - w / 2f : r.xMax - w;
                    x = Mathf.Round(x);
                    float top = y0 - li * lh;
                    foreach (var raw in line)
                    {
                        char c = Norm(raw);
                        if (!index.TryGetValue(c, out var gi) || gi >= g.Length) { x += 4 * scale; continue; }
                        var s = g[gi];
                        var tr = s.textureRect;
                        var uv0 = new Vector2(tr.xMin / tw, tr.yMin / th);
                        var uv1 = new Vector2(tr.xMax / tw, tr.yMax / th);
                        float x0 = x + off, x1 = x + 8 * scale + off;
                        float yt = top - off, yb = top - 8 * scale - off;
                        int i = vh.currentVertCount;
                        vh.AddVert(new Vector3(x0, yb), col, uv0);
                        vh.AddVert(new Vector3(x0, yt), col, new Vector2(uv0.x, uv1.y));
                        vh.AddVert(new Vector3(x1, yt), col, uv1);
                        vh.AddVert(new Vector3(x1, yb), col, new Vector2(uv1.x, uv0.y));
                        vh.AddTriangle(i, i + 1, i + 2);
                        vh.AddTriangle(i + 2, i + 3, i);
                        x += (FontData.Widths[gi] + 1) * scale;
                    }
                }
            }
        }
    }
}
