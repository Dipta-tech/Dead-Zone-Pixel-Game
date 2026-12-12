# DEAD ZONE - font HUD/menu HD halus (menggantikan huruf kotak-kotak) -> Resources/Art/hd/font.png
# Tata letak sama persis dengan font 5x7 lama (FontData.Chars / Widths): sel 80 px (gutter 8, isi 64 = 8x sel lama),
# huruf setinggi 7 baris lama (56 px) di kotak selebar Widths x 8. Jadi semua tata letak UI tidak berubah.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_font_hd.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Drawing.Imaging;
public static class FontHD
{
    public static void Make(string dst, string chars, int[] widths, string family)
    {
        const int Cell = 80, G = 8, Cap = 56, SS = 3; // digambar 3x lalu diperkecil -> tepi halus
        int n = chars.Length;
        var big = new Bitmap(n * Cell * SS, Cell * SS, PixelFormat.Format32bppArgb);
        var ff = new FontFamily(family);
        using (var g = Graphics.FromImage(big))
        {
            g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias;
            // ukuran huruf: tinggi "H" = Cap
            var hp = new GraphicsPath(); hp.AddString("H", ff, (int)FontStyle.Regular, 100f, new PointF(0, 0), StringFormat.GenericTypographic);
            var hb = hp.GetBounds(); float em = 100f * Cap * SS / hb.Height, capTop = hb.Top * em / 100f;
            for (int i = 0; i < n; i++)
            {
                char c = chars[i]; if (c == ' ') continue;
                var p = new GraphicsPath(); p.AddString(c.ToString(), ff, (int)FontStyle.Regular, em, new PointF(0, 0), StringFormat.GenericTypographic);
                p.FillMode = FillMode.Winding; // font variabel: kontur saling tumpuk, Alternate membuat lubang
                var b = p.GetBounds(); if (b.Width <= 0) continue;
                float box = widths[i] * 8f * SS, sx = 1f;
                if (b.Width > box + 5 * SS) sx = (box + 5 * SS) / b.Width; // huruf lebar (M, W) dirapatkan sedikit
                float x0 = (i * Cell + G) * SS + (box - b.Width * sx) / 2f;
                var m = new Matrix(); m.Translate(x0, G * SS - capTop); m.Scale(sx, 1f); m.Translate(-b.Left, 0);
                p.Transform(m);
                using (var br = new SolidBrush(Color.White)) g.FillPath(br, p);
            }
        }
        var outb = new Bitmap(n * Cell, Cell, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(outb))
        {
            g.Clear(Color.Transparent); g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.CompositingMode = CompositingMode.SourceCopy;
            g.DrawImage(big, new Rectangle(0, 0, outb.Width, outb.Height));
        }
        outb.Save(dst, ImageFormat.Png);
    }
}
'@
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$src = Get-Content (Join-Path $root 'Assets/DeadZone/Scripts/FontData.cs') -Raw
$chars = [regex]::Match($src, 'Chars = "((?:[^"\\]|\\.)*)"').Groups[1].Value -replace '\\"', '"'
$widths = [int[]]([regex]::Match($src, 'Widths = \{([^}]*)\}').Groups[1].Value -split ',' | ForEach-Object { [int]$_.Trim() })
if ($chars.Length -ne $widths.Length) { throw "Chars ($($chars.Length)) dan Widths ($($widths.Length)) tidak sama panjang" }
$dst = Join-Path $root 'Assets/DeadZone/Resources/Art/hd/font.png'
[FontHD]::Make($dst, $chars, $widths, 'Bahnschrift SemiBold Condensed')
Write-Host "font HD: $($chars.Length) huruf -> $dst"
