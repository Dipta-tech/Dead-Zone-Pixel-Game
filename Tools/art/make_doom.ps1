# DEAD ZONE - tengkorak kepala zombie untuk peringatan kiamat (HUD.Doom, saat Commander direkrut) -> Resources/Art/hd/v3/doom_skull.png
# Tengkorak busuk: tempurung retak berlubang, sisa daging busuk kehijauan, rongga mata menyala merah, rahang menganga
# dengan gigi patah, darah menetes dari mata & mulut, plus pendar merah di sekelilingnya.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_doom.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Collections.Generic;
public static class DoomArt
{
    const int W = 1024, H = 1024; // digambar 2x lalu diperkecil
    static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
    static Color C(int a, int r, int g, int b) { return Color.FromArgb(a, r, g, b); }
    static GraphicsPath Mirror(double ten, params double[] q) // separuh kanan -> bentuk simetris halus (x relatif ke 512)
    {
        int n = q.Length / 2; var p = new PointF[n * 2 - 2]; for (int i = 0; i < n; i++) p[i] = P(512 + q[i * 2], q[i * 2 + 1]); for (int i = 1; i < n - 1; i++) p[2 * n - 2 - i] = P(512 - q[i * 2], q[i * 2 + 1]);
        var g = new GraphicsPath(); g.AddClosedCurve(p, (float)ten); return g;
    }
    static GraphicsPath Blob(Random r, double cx, double cy, double rx, double ry, int n, double jag)
    {
        var p = new PointF[n]; for (int i = 0; i < n; i++) { double a = i * Math.PI * 2 / n, k = 1 + (r.NextDouble() * 2 - 1) * jag; p[i] = P(cx + Math.Cos(a) * rx * k, cy + Math.Sin(a) * ry * k); }
        var g = new GraphicsPath(); g.AddClosedCurve(p, 0.4f); return g;
    }
    static Bitmap Down(Bitmap b, int k) { var s = new Bitmap(W / k, H / k); using (var g = Graphics.FromImage(s)) { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.DrawImage(b, 0, 0, s.Width, s.Height); } return s; }
    static void Drip(Graphics g, Random r, double x, double y, double len, double w, Color c)
    {
        using (var br = new SolidBrush(c))
        {
            double wob = 0; var pts = new List<PointF>(); int n = 10;
            for (int i = 0; i <= n; i++) { double t = i / (double)n; wob += (r.NextDouble() - 0.5) * 3; pts.Add(P(x + wob + w * 0.5 * (1 - t * 0.35), y + len * t)); }
            for (int i = n; i >= 0; i--) { double t = i / (double)n; pts.Add(P(x + pts[i].X - x - w * (1 - t * 0.35), y + len * t)); }
            g.FillPolygon(br, pts.ToArray()); g.FillEllipse(br, (float)(x + wob - w * 0.75), (float)(y + len - w * 0.6), (float)(w * 1.5), (float)(w * 1.7));
        }
    }
    public static void Make(string dst, int seed)
    {
        var rnd = new Random(seed);
        using (var b = new Bitmap(W, H, PixelFormat.Format32bppArgb)) using (var fin = new Bitmap(W / 2, H / 2, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var skull = Mirror(0.5, 0, 92, 160, 108, 270, 186, 330, 310, 332, 410, 300, 470, 296, 530, 276, 584, 210, 606, 168, 650, 140, 700, 0, 712);
                var jaw = Mirror(0.5, 0, 806, 110, 800, 186, 784, 220, 810, 212, 872, 150, 940, 0, 968);
                var mouth = Mirror(0.5, 0, 694, 132, 700, 168, 724, 196, 770, 150, 812, 0, 820);
                Color dark = C(255, 18, 4, 4);
                // garis luar tebal
                using (var p = new Pen(dark, 30)) { p.LineJoin = LineJoin.Round; g.DrawPath(p, skull); g.DrawPath(p, jaw); g.DrawPath(p, mouth); }
                g.FillPath(new SolidBrush(C(255, 26, 6, 6)), mouth);
                // tulang: gradasi kuning pucat ke coklat kotor
                foreach (var s in new[] { skull, jaw })
                {
                    using (var f = new LinearGradientBrush(new Rectangle(160, 80, 700, 900), C(255, 236, 226, 196), C(255, 132, 118, 88), 70f)) g.FillPath(f, s);
                    g.SetClip(s);
                    using (var gp = new GraphicsPath()) { gp.AddEllipse(150, 40, 640, 640); using (var r = new Region(new Rectangle(0, 0, W, H))) { r.Exclude(gp); using (var sh = new SolidBrush(C(110, 60, 40, 20))) g.FillRegion(sh, r); } }
                    // cekungan pelipis & pipi: bayangan lembut
                    foreach (var hz in new[] { new double[] { 512 - 300, 420, 90, 150 }, new double[] { 512 + 300, 420, 90, 150 }, new double[] { 512 - 190, 640, 80, 70 }, new double[] { 512 + 190, 640, 80, 70 } })
                        using (var gp = new GraphicsPath()) { gp.AddEllipse((float)(hz[0] - hz[2]), (float)(hz[1] - hz[3]), (float)(hz[2] * 2), (float)(hz[3] * 2)); using (var pg = new PathGradientBrush(gp)) { pg.CenterColor = C(150, 50, 34, 18); pg.SurroundColors = new[] { C(0, 50, 34, 18) }; g.FillPath(pg, gp); } }
                    // bintik & noda kotor
                    for (int k = 0; k < 420; k++) { double x = 170 + rnd.NextDouble() * 690, y = 90 + rnd.NextDouble() * 880, rr = 1 + rnd.NextDouble() * 5; using (var br = new SolidBrush(C(40 + rnd.Next(70), 60, 44, 24))) g.FillEllipse(br, (float)x, (float)y, (float)rr, (float)rr); }
                    g.ResetClip();
                }
                // daging busuk kehijauan yang masih menempel (pipi kiri, pelipis kanan, rahang)
                g.SetClip(skull, CombineMode.Replace); g.SetClip(jaw, CombineMode.Union);
                foreach (var bl in new[] { new double[] { 300, 590, 80, 70 }, new double[] { 770, 330, 70, 110 }, new double[] { 600, 890, 90, 45 }, new double[] { 300, 250, 50, 60 } })
                    using (var fp = Blob(rnd, bl[0], bl[1], bl[2], bl[3], 14, 0.28))
                    {
                        using (var pg = new PathGradientBrush(fp)) { pg.CenterColor = C(240, 78, 70, 40); pg.SurroundColors = new[] { C(220, 92, 104, 56) }; g.FillPath(pg, fp); }
                        using (var p = new Pen(C(230, 60, 20, 14), 7)) g.DrawPath(p, fp);
                        for (int k = 0; k < 14; k++) using (var br = new SolidBrush(C(200, 110, 16, 14))) g.FillEllipse(br, (float)(bl[0] - bl[2] * 0.7 + rnd.NextDouble() * bl[2] * 1.4), (float)(bl[1] - bl[3] * 0.6 + rnd.NextDouble() * bl[3] * 1.2), 6 + rnd.Next(14), 5 + rnd.Next(10));
                    }
                g.ResetClip();
                // lubang pecah di tempurung kanan atas + retakan menjalar
                using (var hole = Blob(rnd, 640, 190, 62, 48, 11, 0.42)) { using (var p = new Pen(C(255, 90, 70, 44), 10)) g.DrawPath(p, hole); g.FillPath(new SolidBrush(dark), hole); }
                using (var p = new Pen(dark, 8)) { p.LineJoin = LineJoin.Round; p.StartCap = p.EndCap = LineCap.Round;
                    g.DrawLines(p, new[] { P(600, 228), P(572, 270), P(586, 312), P(556, 352), P(566, 392) }); g.DrawLines(p, new[] { P(586, 312), P(626, 336), P(636, 372) });
                    g.DrawLines(p, new[] { P(690, 214), P(744, 232), P(772, 270) }); g.DrawLines(p, new[] { P(410, 140), P(430, 200), P(404, 246), P(424, 300) });
                    p.Width = 5; g.DrawLines(p, new[] { P(430, 200), P(470, 214) }); g.DrawLines(p, new[] { P(300, 470), P(276, 520), P(292, 560) }); }
                // rongga mata: lekuk dalam yang miring marah
                foreach (int s in new[] { -1, 1 })
                {
                    var q = new[] { 24, 470, 40, 408, 96, 362, 172, 368, 206, 420, 186, 498, 120, 530, 56, 512 }; var pts = new PointF[8]; for (int i = 0; i < 8; i++) pts[i] = P(512 + s * q[i * 2], q[i * 2 + 1]);
                    using (var e = new GraphicsPath()) { e.AddClosedCurve(pts, 0.45f); using (var p = new Pen(C(255, 70, 40, 24), 12)) g.DrawPath(p, e); g.FillPath(new SolidBrush(dark), e); }
                    // bara merah di dalam rongga
                    using (var gp = new GraphicsPath()) { gp.AddEllipse(512 + s * 118 - 70, 380, 140, 130); using (var pg = new PathGradientBrush(gp)) { pg.CenterColor = C(255, 255, 60, 24); pg.SurroundColors = new[] { C(0, 200, 0, 0) }; pg.FocusScales = new PointF(0.1f, 0.1f); g.FillPath(pg, gp); } }
                    using (var br = new SolidBrush(C(255, 255, 214, 150))) g.FillEllipse(br, 512 + s * 112 - 13, 428, 26, 22);
                }
                // rongga hidung
                using (var n = Mirror(0.4, 0, 548, 22, 566, 44, 620, 24, 650, 0, 636)) { using (var p = new Pen(C(255, 70, 40, 24), 8)) g.DrawPath(p, n); g.FillPath(new SolidBrush(dark), n); }
                // gigi atas (beberapa patah/hilang) & gigi bawah di rahang yang menganga
                for (int i = -4; i <= 4; i++)
                {
                    if (i == 2) continue;
                    double x = 512 + i * 26, len = 44 + (i == -1 ? 20 : 0) + (i == 1 ? 12 : 0) - Math.Abs(i) * 3 - (i == 3 ? 18 : 0);
                    using (var br = new LinearGradientBrush(new RectangleF((float)(x - 12), 690, 24, (float)len + 2), C(255, 230, 216, 170), C(255, 140, 112, 70), 90f)) g.FillRectangle(br, (float)(x - 11), 694, 22, (float)len);
                    using (var p = new Pen(dark, 4)) g.DrawRectangle(p, (float)(x - 11), 694, 22, (float)len);
                }
                for (int i = -4; i <= 4; i++)
                {
                    if (i == 1 || i == -3) continue;
                    double x = 512 + i * 25, len = 36 - Math.Abs(i) * 3 + (i == -2 ? 12 : 0);
                    using (var br = new SolidBrush(C(255, 206, 190, 146))) g.FillRectangle(br, (float)(x - 10), (float)(806 - len), 20, (float)len);
                    using (var p = new Pen(dark, 4)) g.DrawRectangle(p, (float)(x - 10), (float)(806 - len), 20, (float)len);
                }
                // darah: dari mata, dari mulut, dan cipratan di tempurung
                Color bl1 = C(255, 150, 6, 10), bl2 = C(255, 96, 0, 4);
                foreach (int s in new[] { -1, 1 }) { Drip(g, rnd, 512 + s * 100, 500, 180 + rnd.Next(60), 16, bl2); Drip(g, rnd, 512 + s * 140, 490, 110 + rnd.Next(50), 11, bl1); }
                for (int i = 0; i < 6; i++) Drip(g, rnd, 446 + i * 26 + rnd.Next(10), 812, 110 + rnd.Next(150), 9 + rnd.Next(8), i % 2 == 0 ? bl1 : bl2);
                for (int k = 0; k < 40; k++) { double x = 300 + rnd.NextDouble() * 420, y = 120 + rnd.NextDouble() * 280, rr = 4 + rnd.NextDouble() * 18; using (var br = new SolidBrush(C(200, 140, 4, 8))) g.FillEllipse(br, (float)x, (float)y, (float)rr, (float)(rr * 0.8)); }
            }
            // pendar merah di sekeliling
            using (var s1 = Down(b, 16)) using (var s2 = Down(b, 48)) using (var g = Graphics.FromImage(fin))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                foreach (var s in new[] { s2, s1 }) using (var at = new ImageAttributes()) { var m = new ColorMatrix(); m.Matrix00 = m.Matrix11 = m.Matrix22 = 0; m.Matrix33 = 0.7f; m.Matrix40 = 0.9f; m.Matrix41 = 0.02f; m.Matrix42 = 0.02f; at.SetColorMatrix(m); g.DrawImage(s, new Rectangle(0, 0, W / 2, H / 2), 0, 0, s.Width, s.Height, GraphicsUnit.Pixel, at); }
                g.DrawImage(b, new Rectangle(0, 0, W / 2, H / 2), 0, 0, W, H, GraphicsUnit.Pixel);
            }
            fin.Save(dst, ImageFormat.Png);
        }
    }
}
'@
$dir = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art\hd")).Path; $png = Join-Path $dir "v3\doom_skull.png"
[DoomArt]::Make($png, 13)
if (-not (Test-Path "$png.meta")) { [IO.File]::WriteAllText("$png.meta", (((Get-Content (Join-Path $dir "v3\warning.png.meta") -Raw) -replace 'guid: \w+', ("guid: " + [guid]::NewGuid().ToString("N"))).Replace("`r`n", "`n").TrimEnd() + "`n")) }
"Selesai: doom_skull.png"
