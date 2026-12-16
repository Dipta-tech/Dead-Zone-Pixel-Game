using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Huruf papan & stensil untuk model 3D (CarModel.Text): garis tebal rata dengan sudut membulat, dibuat sebagai mesh sehingga
    // tetap tajam sedekat apa pun kamera. Tinggi huruf 5 satuan (px), lebar tiap huruf di depan tanda '|'.
    // Jalur: titik "kolom baris" (0 kiri/atas, 1 tengah, 2 kanan/bawah; baris a, b = seperempat), 'o' = sudut membulat, 'z' = tertutup.
    // "d x0,y0,x1,y1" = garis miring yang ujungnya dipotong datar.
    internal static class SignFont
    {
        const float Th = 0.92f, Round = 0.95f;
        static readonly Dictionary<char, string> Src = new Dictionary<char, string>
        {
            { 'A', "3|02 00o 20o 22|01 21" }, { 'B', "3|00 20o 21o 01|01 21o 22o 02|00 02" }, { 'C', "3|20 00o 02o 22" }, { 'D', "3|00 20o 22o 02|00 02" }, { 'E', "3|20 00 02 22|01 21" },
            { 'F', "3|20 00 02|01 21" }, { 'G', "3|20 00o 02o 22o 21 11" }, { 'H', "3|00 02|20 22|01 21" }, { 'I', "1|00 02" }, { 'J', "3|20 22o 02o 0b" }, { 'K', "3|00 02|d2.42,0,0.8,2.8|d1.0,2.0,2.45,5" },
            { 'L', "3|00 02 22" }, { 'M', "5|00 02|20 22|d0.6,0,2.5,3.7|d4.4,0,2.5,3.7" }, { 'N', "4|00 02|20 22|d0.55,0,3.45,5" }, { 'O', "3|00o 20o 22o 02oz" }, { 'P', "3|02 00 20o 21o 01" },
            { 'Q', "3|00o 20o 22o 02oz|d1.6,3.1,2.6,5" }, { 'R', "3|02 00 20o 21o 01|d1.2,2.7,2.45,5" }, { 'S', "3|20 00o 01o 21o 22o 02" }, { 'T', "3|00 20|10 12" }, { 'U', "3|00 02o 22o 20" },
            { 'V', "3|d0.5,0,1.5,5|d2.5,0,1.5,5" }, { 'W', "5|d0.5,0,1.4,5|d2.5,0.9,1.4,5|d2.5,0.9,3.6,5|d4.5,0,3.6,5" }, { 'X', "3|d0.5,0,2.5,5|d2.5,0,0.5,5" }, { 'Y', "3|d0.5,0,1.5,2.8|d2.5,0,1.5,2.8|11 12" },
            { 'Z', "3|00 20|02 22|d2.4,0.5,0.6,4.5" }, { '0', "3|00o 20o 22o 02oz" }, { '1', "3|10 12|02 22|d0.5,1.7,1.4,0" }, { '2', "3|00 20o 21o 01o 02 22" }, { '3', "3|00 20o 21o 11|11 21o 22o 02" },
            { '4', "3|00 01 21|20 22" }, { '5', "3|20 00 01 21o 22o 02" }, { '6', "3|20 00o 02o 22o 21o 01" }, { '7', "3|00 20|d2.5,0.4,1.2,5" }, { '8', "3|00o 20o 21o 01oz|01o 21o 22o 02oz" },
            { '9', "3|21 01o 00o 20o 22o 02" }, { '-', "3|01 21" }, { '+', "3|01 21|1a 1b" }, { ' ', "2" },
        };
        class Shape { public float w; public readonly List<Vector2[]> poly = new List<Vector2[]>(); } // potongan cembung, y ke bawah
        static readonly Dictionary<char, Shape> made = new Dictionary<char, Shape>();

        // huruf yang tidak ada digambar sebagai spasi
        static Shape Get(char ch)
        {
            if (made.TryGetValue(ch, out var s)) return s;
            var part = (Src.TryGetValue(ch, out var g) ? g : Src[' ']).Split('|'); s = made[ch] = new Shape { w = Num(part[0]) };
            for (int i = 1; i < part.Length; i++) if (part[i][0] == 'd') Slant(s, part[i].Substring(1)); else Path(s, part[i]);
            return s;
        }
        static float Num(string t) => float.Parse(t, CultureInfo.InvariantCulture);

        static void Slant(Shape s, string t)
        {
            var q = t.Split(','); float x0 = Num(q[0]), y0 = Num(q[1]), x1 = Num(q[2]), y1 = Num(q[3]), h = Th * 0.5f * new Vector2(x1 - x0, y1 - y0).magnitude / Mathf.Abs(y1 - y0);
            var p = new List<Vector2> { new Vector2(x0 - h, y0), new Vector2(x0 + h, y0), new Vector2(x1 + h, y1), new Vector2(x1 - h, y1) };
            p = Cut(p, 1f, 0f); p = Cut(p, -1f, -s.w); if (p.Count > 2) s.poly.Add(p.ToArray()); // tidak keluar dari kotak hurufnya
        }
        static List<Vector2> Cut(List<Vector2> p, float k, float at) // sisakan k * x >= at
        {
            var r = new List<Vector2>();
            for (int i = 0; i < p.Count; i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Count]; float da = k * a.x - at, db = k * b.x - at;
                if (da >= 0f) r.Add(a); if (da >= 0f != db >= 0f) r.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
            return r;
        }

        static void Path(Shape s, string t)
        {
            bool closed = t.EndsWith("z"); if (closed) t = t.Substring(0, t.Length - 1);
            var tok = t.Split(' '); int n = tok.Length; var c = new Vector2[n]; const float e = Th * 0.5f;
            for (int i = 0; i < n; i++)
            {
                char x = tok[i][0], y = tok[i][1];
                c[i] = new Vector2(x == '0' ? e : x == '1' ? s.w * 0.5f : s.w - e, y == '0' ? e : y == '1' ? 2.5f : y == '2' ? 5f - e : y == 'a' ? 1.6f : 3.4f);
            }
            var p = new List<Vector2>();
            for (int i = 0; i < n; i++)
            {
                bool end = !closed && (i == 0 || i == n - 1);
                if (end) { var d = (c[i] - c[i == 0 ? 1 : n - 2]).normalized; p.Add(c[i] + d * e); continue; } // ujung rata dengan tepi kotak huruf
                if (tok[i].Length < 3) { p.Add(c[i]); continue; }
                Vector2 a = c[(i + n - 1) % n] - c[i], b = c[(i + 1) % n] - c[i]; float r = Mathf.Min(Round, Mathf.Min(a.magnitude, b.magnitude) * 0.5f); a = a.normalized * r; b = b.normalized * r;
                for (int k = 0; k <= 5; k++) { float f = k / 5f * Mathf.PI * 0.5f; p.Add(c[i] + a * (1f - Mathf.Sin(f)) + b * (1f - Mathf.Cos(f))); } // seperempat lingkaran
            }
            for (int i = p.Count - 1; i > 0; i--) if ((p[i] - p[i - 1]).sqrMagnitude < 1e-6f) p.RemoveAt(i);
            if (closed && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-6f) p.RemoveAt(p.Count - 1);
            int m = p.Count; var off = new Vector2[m]; Vector2 Nor(Vector2 d) => new Vector2(-d.y, d.x).normalized;
            for (int i = 0; i < m; i++)
            {
                var n0 = closed || i > 0 ? Nor(p[i] - p[(i + m - 1) % m]) : Nor(p[1] - p[0]); var n1 = closed || i < m - 1 ? Nor(p[(i + 1) % m] - p[i]) : n0;
                var q = (n0 + n1).normalized; off[i] = q * (e / Mathf.Max(0.5f, Vector2.Dot(q, n1)));
            }
            for (int i = 0; i + (closed ? 0 : 1) < m; i++) { int j = (i + 1) % m; s.poly.Add(new[] { p[i] + off[i], p[j] + off[j], p[j] - off[j], p[i] - off[i] }); }
        }

        internal static float Width(string t) { float w = -1f; foreach (char ch in t) w += Get(ch).w + 1f; return Mathf.Max(0f, w); }

        // c = tengah tulisan, r = arah kanan pembaca, u = arah atas, px = 1/5 tinggi huruf
        internal static void Draw(MB b, string t, Vector3 c, Vector3 r, Vector3 u, float px, Color col)
        {
            var o = c - r * (Width(t) * px * 0.5f) + u * (2.5f * px); var nor = Vector3.Cross(r, u); float x = 0f;
            foreach (char ch in t)
            {
                var s = Get(ch);
                foreach (var q in s.poly)
                {
                    int f = b.v.Count; foreach (var v in q) b.Add(o + r * ((x + v.x) * px) - u * (v.y * px), nor, col);
                    for (int i = 2; i < q.Length; i++) b.Tri(f, f + i - 1, f + i);
                }
                x += s.w + 1f;
            }
        }
    }
}
