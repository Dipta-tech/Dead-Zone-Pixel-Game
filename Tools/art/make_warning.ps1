# DEAD ZONE - tanda bahaya segitiga merah berlogo tengkorak untuk penyergapan (HUD.Warning) -> Resources/Art/hd/v3/warning.png
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_warning.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class WarnArt
{
    const int W = 1200, H = 1080; // digambar 2x lalu diperkecil
    static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
    static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }
    static GraphicsPath Tri(double s, double rad) // segitiga bersudut bulat, s = jarak tepi ke dalam
    {
        double cx = 600, top = 92 + s * 2, bot = 968 - s, half = (bot - top) * 0.588; var v = new[] { P(cx, top), P(cx + half, bot), P(cx - half, bot) }; var g = new GraphicsPath();
        for (int i = 0; i < 3; i++)
        {
            PointF a = v[(i + 2) % 3], b = v[i], c = v[(i + 1) % 3]; Func<PointF, PointF, PointF> t = (p, q) => { double dx = q.X - p.X, dy = q.Y - p.Y, l = Math.Sqrt(dx * dx + dy * dy); return P(p.X + dx / l * rad, p.Y + dy / l * rad); };
            var p0 = t(b, a); var p1 = t(b, c); g.AddBezier(p0, P(p0.X + (b.X - p0.X) * 0.6, p0.Y + (b.Y - p0.Y) * 0.6), P(p1.X + (b.X - p1.X) * 0.6, p1.Y + (b.Y - p1.Y) * 0.6), p1);
        }
        g.CloseFigure(); return g;
    }
    static GraphicsPath Mirror(params double[] q) // separuh kanan -> bentuk simetris halus (x relatif ke 600)
    {
        int n = q.Length / 2; var p = new PointF[n * 2 - 2]; for (int i = 0; i < n; i++) p[i] = P(600 + q[i * 2], q[i * 2 + 1]); for (int i = 1; i < n - 1; i++) p[2 * n - 2 - i] = P(600 - q[i * 2], q[i * 2 + 1]);
        var g = new GraphicsPath(); g.AddClosedCurve(p, 0.42f); return g;
    }
    static GraphicsPath Eye(int s) { var q = new[] { 30, 618, 54, 578, 110, 532, 158, 532, 156, 600, 114, 648, 58, 652 }; var p = new PointF[7]; for (int i = 0; i < 7; i++) p[i] = P(600 + s * q[i * 2], q[i * 2 + 1]); var g = new GraphicsPath(); g.AddClosedCurve(p, 0.45f); return g; }
    static Bitmap Blur(Bitmap b, int down) { var s = new Bitmap(W / down, H / down); using (var g = Graphics.FromImage(s)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, 0, 0, s.Width, s.Height); } return s; }
    public static void Make(string dst, int seed)
    {
        var rnd = new Random(seed); using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb)) using (var fin = new Bitmap(W / 2, H / 2, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using (var o = Tri(0, 110)) using (var f = new LinearGradientBrush(new Rectangle(0, 60, W, 940), C(255, 255, 70, 48), C(255, 168, 8, 12), 90f)) { g.FillPath(f, o); using (var p = new Pen(C(255, 255, 140, 110), 6)) g.DrawPath(p, o); }
                using (var o = Tri(46, 80)) using (var f = new LinearGradientBrush(new Rectangle(0, 60, W, 940), C(255, 58, 6, 8), C(255, 16, 2, 4), 90f)) { g.FillPath(f, o); using (var p = new Pen(C(255, 90, 4, 6), 8)) g.DrawPath(p, o); }
                using (var gp = new GraphicsPath()) { gp.AddEllipse(260, 360, 680, 600); using (var pg = new PathGradientBrush(gp)) { pg.CenterColor = C(150, 255, 30, 20); pg.SurroundColors = new[] { C(0, 255, 30, 20) }; using (var clip = Tri(50, 78)) { g.SetClip(clip); g.FillPath(pg, gp); g.ResetClip(); } } }
                g.TranslateTransform(600, 700); g.ScaleTransform(0.84f, 0.84f); g.TranslateTransform(-600, -668);
                // rahang, lalu tempurung
                var jaw = Mirror(0, 742, 96, 738, 118, 760, 108, 830, 70, 868, 0, 876); var skull = Mirror(0, 362, 84, 370, 156, 416, 188, 494, 180, 572, 160, 622, 166, 668, 122, 700, 104, 748, 52, 768, 0, 770);
                foreach (var s in new[] { jaw, skull })
                {
                    using (var p = new Pen(C(255, 20, 0, 2), 26)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, s); }
                    using (var f = new LinearGradientBrush(new Rectangle(380, 340, 440, 560), C(255, 255, 244, 232), C(255, 226, 96, 78), 78f)) g.FillPath(f, s);
                    // sisi teduh kanan bawah
                    g.SetClip(s); using (var gp = new GraphicsPath()) { gp.AddEllipse(300, 250, 520, 560); using (var r = new Region(new Rectangle(0, 0, W, H))) { r.Exclude(gp); using (var sh = new SolidBrush(C(120, 150, 12, 14))) g.FillRegion(sh, r); } } g.ResetClip();
                }
                using (var dark = new SolidBrush(C(255, 22, 0, 2)))
                {
                    foreach (int s in new[] { -1, 1 }) using (var e = Eye(s)) g.FillPath(dark, e);
                    using (var n = Mirror(0, 634, 18, 652, 36, 694, 12, 700, 0, 688)) g.FillPath(dark, n);
                    // celah gigi atas & bawah
                    using (var p = new Pen(C(255, 40, 0, 2), 9)) { p.StartCap = p.EndCap = LineCap.Round; for (int i = -3; i <= 3; i++) { g.DrawLine(p, 600 + i * 27, 724 + Math.Abs(i) * -2, 600 + i * 27, 764 - Math.Abs(i) * 3); g.DrawLine(p, 600 + i * 25, 790, 600 + i * 24, 822 - Math.Abs(i) * 2); } }
                    using (var p = new Pen(C(255, 22, 0, 2), 16)) { p.StartCap = p.EndCap = LineCap.Round; g.DrawCurve(p, new[] { P(500, 764), P(550, 780), P(600, 783), P(650, 780), P(700, 764) }); }
                }
                // bara di rongga mata
                foreach (int s in new[] { -1, 1 }) using (var gp = new GraphicsPath()) { gp.AddEllipse(600 + s * 94 - 46, 548, 92, 84); using (var pg = new PathGradientBrush(gp)) { pg.CenterColor = C(255, 255, 70, 30); pg.SurroundColors = new[] { C(0, 255, 20, 10) }; pg.FocusScales = new PointF(0.12f, 0.12f); g.FillPath(pg, gp); } }
                // retakan di dahi
                using (var p = new Pen(C(230, 60, 2, 4), 7)) { p.LineJoin = LineJoin.Round; g.DrawLines(p, new[] { P(664, 372), P(652, 412), P(676, 440), P(660, 482), P(672, 512) }); p.Width = 4; g.DrawLines(p, new[] { P(676, 440), P(704, 456), P(712, 482) }); }
                g.ResetTransform();
                // goresan pada tepi: cat terkelupas
                g.CompositingMode = CompositingMode.SourceCopy; using (var o = Tri(-4, 112)) using (var i = Tri(52, 78)) using (var r = new Region(o)) { r.Exclude(i); g.Clip = r; for (int k = 0; k < 90; k++) { double x = rnd.Next(W), y = rnd.Next(60, 1000), l = 6 + rnd.NextDouble() * 34, a = -0.6 + rnd.NextDouble() * 0.5; using (var p = new Pen(C(255, 70, 4, 6), (float)(1.5 + rnd.NextDouble() * 4.5))) g.DrawLine(p, P(x, y), P(x + Math.Cos(a) * l, y + Math.Sin(a) * l)); } g.ResetClip(); }
            }
            // pendar merah di luar segitiga
            using (var s1 = Blur(b, 24)) using (var s2 = Blur(b, 60)) using (var g = Graphics.FromImage(fin))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                foreach (var s in new[] { s2, s1 }) using (var at = new ImageAttributes()) { var m = new ColorMatrix(); m.Matrix00 = m.Matrix11 = m.Matrix22 = 0; m.Matrix33 = 0.55f; m.Matrix40 = 1f; m.Matrix41 = 0.08f; m.Matrix42 = 0.05f; at.SetColorMatrix(m); g.DrawImage(s, new Rectangle(0, 0, W / 2, H / 2), 0, 0, s.Width, s.Height, GraphicsUnit.Pixel, at); }
                g.DrawImage(b, new Rectangle(0, 0, W / 2, H / 2), 0, 0, W, H, GraphicsUnit.Pixel);
            }
            fin.Save(dst, ImageFormat.Png);
        }
    }
}
'@
$dir = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art\hd")).Path; $png = Join-Path $dir "v3\warning.png"
[WarnArt]::Make($png, 5)
if (-not (Test-Path "$png.meta")) { [IO.File]::WriteAllText("$png.meta", (((Get-Content (Join-Path $dir "logo.png.meta") -Raw) -replace 'guid: \w+', ("guid: " + [guid]::NewGuid().ToString("N"))).Replace("`r`n", "`n").TrimEnd() + "`n")) }
"Selesai: warning.png"
