# DEAD ZONE - latar Main Menu (640x360): jalan kota malam yang hancur, disusun dari aset v3/city
# + pencahayaan malam (lampu jalan, neon, api) yang dihitung per piksel.
# Jalankan setelah make_city.ps1:  powershell -ExecutionPolicy Bypass -File Tools/art/make_menu_bg.ps1
# Posisi api di sini harus sama dengan api beranimasi di UIRoot.MenuScene (koordinat UI = piksel / 2).
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System; using System.Drawing; using System.Drawing.Imaging; using System.Collections.Generic;
public static class Night {
    public class L { public float x, y, r, i, cr, cg, cb; }
    // hasil = albedo * (ambient + jumlah cahaya), lalu vignette
    public static void Apply(Bitmap b, float amb, float ar, float ag, float ab, List<L> ls) {
        var d = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var px = new int[b.Width * b.Height];
        System.Runtime.InteropServices.Marshal.Copy(d.Scan0, px, 0, px.Length);
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) {
            int c = px[x + y * b.Width];
            float r = ((c >> 16) & 255) / 255f, g = ((c >> 8) & 255) / 255f, bl = (c & 255) / 255f;
            float lr = amb * ar, lg = amb * ag, lb = amb * ab;
            foreach (var l in ls) {
                float dx = x - l.x, dy = (y - l.y) * 1.15f, dd = (float)Math.Sqrt(dx * dx + dy * dy) / l.r;
                if (dd >= 1) continue;
                float f = (1 - dd) * (1 - dd) * l.i;
                lr += f * l.cr; lg += f * l.cg; lb += f * l.cb;
            }
            float vx = (x - b.Width / 2f) / (b.Width / 2f), vy = (y - b.Height / 2f) / (b.Height / 2f);
            float vig = 1 - 0.45f * Math.Min(1, (vx * vx + vy * vy) * 0.6f);
            int R = Math.Min(255, (int)(r * lr * vig * 255)), G = Math.Min(255, (int)(g * lg * vig * 255)), B = Math.Min(255, (int)(bl * lb * vig * 255));
            px[x + y * b.Width] = (255 << 24) | (R << 16) | (G << 8) | B;
        }
        System.Runtime.InteropServices.Marshal.Copy(px, 0, d.Scan0, px.Length);
        b.UnlockBits(d);
    }
}
"@
$root = Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..\..\Assets\DeadZone\Resources\Art")
$art = $root.Path
$city = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..\city_pixel_original"  # versi piksel 32 px (v3/city sekarang format HD)
$out = Join-Path $art "v2\menu_bg.png"
function Img($n) { [Drawing.Image]::FromFile((Join-Path $city "$n.png")) }

$W = 640; $H = 360
$bmp = New-Object Drawing.Bitmap $W, $H
$g = [Drawing.Graphics]::FromImage($bmp)
$g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
$rnd = New-Object Random 11
function Tile($img, $f, $cx, $cy) { $g.DrawImage($img, (New-Object Drawing.Rectangle ($cx * 32), ($cy * 32), 32, 32), $f * 32, 0, 32, 32, 'Pixel') }
function Put($n, $x, $y, $rot) {
    $im = Img $n
    if ($rot) { $st = $g.Save(); $g.TranslateTransform($x + $im.Width / 2, $y + $im.Height / 2); $g.RotateTransform($rot); $g.DrawImage($im, -$im.Width / 2, -$im.Height / 2, $im.Width, $im.Height); $g.Restore($st) }
    else { $g.DrawImage($im, $x, $y, $im.Width, $im.Height) }
}

$road = Img "road"; $side = Img "side0"; $roof = Img "roof"; $marks = Img "marks"; $corn = Img "cornice"; $decor = Img "decor"
$fac = @((Img "facade0"), (Img "facade2"), (Img "facade3"), (Img "facade4"))
for ($x = 0; $x -lt 20; $x++) {
    Tile $roof 10 $x 0; Tile $roof (11 + 16) $x 0
    $p = $fac[[int][Math]::Floor($x / 5)]
    Tile $p (6 + $rnd.Next(6)) $x 1; Tile $corn 0 $x 1
    $ff = @(0, 1, 2, 3, 4, 5)[$rnd.Next(6)]; Tile $p $ff $x 2
    Tile $side 4 $x 3
    for ($y = 4; $y -lt 10; $y++) { $v = if ($rnd.Next(100) -lt 78) { 0 } else { $rnd.Next(1, 10) }; Tile $road $v $x $y }
    if ($x % 2 -eq 0) { Tile $marks 0 $x 5 }
    Tile $marks 2 $x 7
    if ($x % 2 -eq 1) { Tile $marks 0 $x 9 }
    Tile $side 1 $x 10
    Tile $roof 5 $x 11
    if ($rnd.Next(100) -lt 12) { Tile $decor (@(0, 1, 2, 7, 11)[$rnd.Next(5)]) $x (4 + $rnd.Next(6)) }
}
# kendaraan rusak & helikopter
$scorch = Img "scorch_big"; $g.DrawImage($scorch, 444, 136, 200, 200)
Put "car1" 20 150 -6
Put "car6" 232 168 8
Put "car4" 96 292 172
Put "heli" 470 150 -8
Put "car9" 580 300 4
Put "blade" 400 300 30
# lampu jalan (lengan ke jalan) & neon
Put "lamp" 88 104 180; Put "lamp" 344 104 180
$g.DrawImage((Img "neon0"), 150, 72); $g.DrawImage((Img "neon2"), 418, 70); $g.DrawImage((Img "neon5"), 520, 74)
$g.Dispose()

$ls = New-Object 'System.Collections.Generic.List[Night+L]'
function Light($x, $y, $r, $i, $cr, $cg, $cb) { $l = New-Object 'Night+L'; $l.x = $x; $l.y = $y; $l.r = $r; $l.i = $i; $l.cr = $cr; $l.cg = $cg; $l.cb = $cb; $ls.Add($l) }
Light 96 162 120 1.5 1.0 0.72 0.4      # lampu jalan
Light 352 162 120 1.3 1.0 0.72 0.4
Light 163 80 60 1.2 1.0 0.25 0.67      # neon pink
Light 434 78 60 1.1 1.0 0.82 0.25      # neon kuning
Light 540 82 60 1.0 0.75 0.35 1.0      # neon ungu
Light 552 196 190 2.2 1.0 0.5 0.18     # api helikopter
Light 268 184 120 1.6 1.0 0.5 0.18     # api mobil
Light 128 300 70 0.9 1.0 0.15 0.12     # sirine polisi merah
Light 108 300 70 0.9 0.2 0.35 1.0      # sirine polisi biru
[Night]::Apply($bmp, 0.32, 0.55, 0.62, 0.9, $ls)
$bmp.Save($out, [Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
"Selesai: $out"
