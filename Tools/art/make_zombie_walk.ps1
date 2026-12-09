# DEAD ZONE - animasi jalan 12 frame untuk semua zombie skin v3 (zs_*), dari pose HD tunggal.
# Hasil: Resources/Art/hd/v3/zs_<jenis>_<n>_walk.png (frame persegi 2x resolusi asli + gutter 8 px).
# Dipakai Enemy.cs (Walk frames). Jalankan setelah make_chars_hd.ps1:
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_zombie_walk.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "Walk.cs")) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.3'
$n = 0
foreach ($f in Get-ChildItem (Join-Path $Art "hd\v3") -Filter "zs_*.png" | Where-Object { $_.Name -notmatch '_walk\.png$' }) {
    $kind = ($f.BaseName -split '_')[1]
    $stride = switch ($kind) { "runner" { 0.32 } "tank" { 0.2 } default { 0.27 } }
    $bob = switch ($kind) { "runner" { 0.03 } "tank" { 0.025 } default { 0.02 } }
    $src = [Walk]::Inner([HD]::LoadPng($f.FullName), 8)
    $fr = [Walk]::HalfAll([Walk]::Cycle($src, 12, $stride, $bob, 0.14))
    $png = Join-Path $f.DirectoryName ($f.BaseName + "_walk.png")
    ([HD]::Pack($fr, $false)).Save($png)
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
    $n++; Write-Host "  $($f.BaseName)_walk"
}
"Selesai: $n animasi jalan"
