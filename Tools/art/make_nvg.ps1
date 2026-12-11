# DEAD ZONE - ikon teropong malam untuk HUD (kiri bawah) -> Resources/Art/v3/city/icon_nvg.png (padam) & icon_nvg_on.png (menyala)
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_nvg.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$dir = Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art\v3\city"
$src = @"
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class Nvg {
  static GraphicsPath RR(float x, float y, float w, float h, float r) { var p = new GraphicsPath(); r *= 2; p.AddArc(x, y, r, r, 180, 90); p.AddArc(x + w - r, y, r, r, 270, 90); p.AddArc(x + w - r, y + h - r, r, r, 0, 90); p.AddArc(x, y + h - r, r, r, 90, 90); p.CloseFigure(); return p; }
  static void Fill(Graphics g, GraphicsPath p, RectangleF b, Color a, Color c) { using (var br = new LinearGradientBrush(new RectangleF(b.X - 1, b.Y - 1, b.Width + 2, b.Height + 2), a, c, 90f)) g.FillPath(br, p); using (var pen = new Pen(Color.FromArgb(255, 10, 12, 14), 4f)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, p); } }
  static void Part(Graphics g, float x, float y, float w, float h, float r, Color a, Color c) { using (var p = RR(x, y, w, h, r)) Fill(g, p, new RectangleF(x, y, w, h), a, c); }
  static Color C(int r, int g, int b) { return Color.FromArgb(255, r, g, b); }
  public static void Draw(string path, bool on) {
    var bmp = new Bitmap(152, 120, PixelFormat.Format32bppArgb);
    using (var g = Graphics.FromImage(bmp)) {
      g.SmoothingMode = SmoothingMode.AntiAlias; Color hi = C(112, 122, 110), lo = C(44, 50, 46), dk = C(26, 30, 30);
      Part(g, 58, 8, 36, 16, 5, C(128, 134, 130), C(60, 66, 64)); Part(g, 66, 20, 20, 18, 4, hi, lo);     // dudukan helm
      Part(g, 26, 30, 100, 24, 10, hi, lo); Part(g, 66, 44, 20, 22, 6, C(88, 98, 88), dk);                // jembatan
      foreach (int x in new[] { 14, 80 }) {
        Part(g, x + 6, 42, 46, 34, 9, hi, lo); Part(g, x, 56, 58, 54, 26, C(74, 82, 76), dk);              // tabung & rumah lensa
        using (var pen = new Pen(C(150, 160, 148), 2.4f)) g.DrawArc(pen, x + 5, 61, 48, 44, 200, 110);
        float cx = x + 29, cy = 83; var rc = new RectangleF(cx - 19, cy - 19, 38, 38);
        using (var p = new GraphicsPath()) { p.AddEllipse(rc); using (var b = new PathGradientBrush(p)) { b.CenterPoint = new PointF(cx - 4, cy - 5); b.CenterColor = on ? C(226, 255, 190) : C(70, 112, 92); b.SurroundColors = new[] { on ? C(34, 190, 62) : C(10, 26, 24) }; g.FillPath(b, p); } using (var pen = new Pen(C(8, 10, 10), 4f)) g.DrawPath(pen, p); }
        using (var b = new SolidBrush(Color.FromArgb(on ? 235 : 150, 255, 255, 255))) g.FillEllipse(b, cx - 12, cy - 13, 10, 7);
      }
    }
    bmp.Save(path, ImageFormat.Png); bmp.Dispose(); } }
"@
Add-Type -TypeDefinition $src -ReferencedAssemblies System.Drawing
$tmpl = Get-Content (Join-Path $dir "drop_grenade.png.meta") -Raw
foreach ($n in "icon_nvg", "icon_nvg_on") {
    $png = Join-Path $dir "$n.png"; [Nvg]::Draw($png, $n.EndsWith("_on")); $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path "$png.meta") { $m = Select-String -Path "$png.meta" -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText("$png.meta", (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
"Selesai"
