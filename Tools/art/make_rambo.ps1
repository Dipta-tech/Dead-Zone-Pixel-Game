# DEAD ZONE - prajurit M60 (surv_4): dibuat dari potongan surv_1, seragam jadi hijau hutan, rambut gelap, dan ikat kepala merah.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_rambo.ps1      (jalankan ulang setelah make_soldier.ps1)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging; using System.Runtime.InteropServices;
public static class Rambo
{
    public static void Make(string src, string dst, string part)
    {
        using (var s = new Bitmap(src)) using (var b = new Bitmap(s.Width, s.Height, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(b)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(s, new Rectangle(0, 0, s.Width, s.Height), 0, 0, s.Width, s.Height, GraphicsUnit.Pixel); }
            bool head = part == "head", back = part == "headb"; int w = b.Width, h = b.Height;
            byte[] band = null;
            if (head || back) using (var m = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(m))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; var c = head ? new[] { P(154, 71), P(180, 70), P(204, 66), P(224, 65) } : new[] { P(124, 68), P(150, 72), P(180, 71), P(208, 64) };
                    using (var p = new Pen(Color.FromArgb(255, 0, 0), 10)) g.DrawCurve(p, c);                       // R = pita (hanya di atas kepala)
                    var t = head ? new[] { new[] { P(160, 71), P(149, 78), P(143, 92) }, new[] { P(160, 72), P(152, 86), P(152, 101) } } : new[] { new[] { P(148, 72), P(141, 86), P(143, 104) }, new[] { P(150, 72), P(156, 88), P(152, 108) } };
                    using (var p = new Pen(Color.FromArgb(0, 0, 255), 6)) { p.EndCap = LineCap.Flat; foreach (var q in t) g.DrawCurve(p, q); } // B = ujung ikatan
                }
                band = Read(m);
            }
            var d = Read(b);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                int i = (x + y * w) * 4; double B = d[i], G = d[i + 1], R = d[i + 2], a = d[i + 3]; double L = 0.3 * R + 0.59 * G + 0.11 * B;
                bool skin = R > 95 && R > G * 1.28 && R > B * 1.15;
                if (band != null)
                {
                    if (y < 64 || (!skin && y < 74)) { R *= 0.46; G *= 0.44; B *= 0.50; }
                    double k = band[i + 2] / 255.0 * (band[i + 3] / 255.0), t = band[i] / 255.0 * (band[i + 3] / 255.0); if (a < 20) k = 0;
                    double f = Math.Max(k, t); if (f > 0) { double sh = 0.70 + 0.35 * Math.Sin(x * 0.30 + y * 0.2) * 0.22 + (head ? 0.22 * (x - 150) / 75.0 : 0.12); if (t > k) sh *= 0.8; R = R * (1 - f) + 206 * sh * f; G = G * (1 - f) + 30 * sh * f; B = B * (1 - f) + 26 * sh * f; a = Math.Max(a, 255 * t); }
                }
                else if (!skin) { double q = 0.78; R = R * (1 - q) + L * 0.74 * q; G = G * (1 - q) + L * 0.98 * q; B = B * (1 - q) + L * 0.60 * q; }
                d[i] = C(B); d[i + 1] = C(G); d[i + 2] = C(R); d[i + 3] = C(a);
            }
            var bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb); Marshal.Copy(d, 0, bd.Scan0, d.Length); b.UnlockBits(bd); b.Save(dst, ImageFormat.Png);
        }
    }
    static PointF P(float x, float y) { return new PointF(x, y); }
    static byte C(double v) { return (byte)Math.Max(0, Math.Min(255, v)); }
    static byte[] Read(Bitmap m) { var bd = m.LockBits(new Rectangle(0, 0, m.Width, m.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb); var d = new byte[bd.Stride * m.Height]; Marshal.Copy(bd.Scan0, d, 0, d.Length); m.UnlockBits(bd); return d; }
}
'@
$rig = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art\hd\v3\rig")).Path
foreach ($p in "torso", "head", "legs", "upper", "fore", "torsob", "headb") {
    $s = Join-Path $rig "surv_1_$p.png"; $d = Join-Path $rig "surv_4_$p.png"; [Rambo]::Make($s, $d, $p)
    $guid = [guid]::NewGuid().ToString("N"); if (Test-Path "$d.meta") { $m = Select-String -Path "$d.meta" -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText("$d.meta", (((Get-Content "$s.meta" -Raw) -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
"Selesai: surv_4 (prajurit M60)"
