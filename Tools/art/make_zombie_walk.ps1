# DEAD ZONE - animasi semua zombie skin v3 (zs_*) dari pose HD tunggal:
#   _walk 16 frame (melangkah), _idle 20 frame (diam bernapas), _attack 8 frame (0-3 ancang-ancang, 4-7 mencakar).
# Hasil: Resources/Art/hd/v3/zs_<jenis>_<n>_<anim>.png, 2x resolusi asli, frame diberi ruang di tepi
# supaya ayunan tangan/kaki tidak terpotong, + gutter 8 px. Dipakai Enemy.cs (AnimStrip).
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_zombie_walk.ps1 [-Only zs_walker_0] [-OutDir <folder>]
param([string]$Only = "zs_*", [string]$OutDir = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "Walk.cs")) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
# kompresi kualitas tinggi (BC7) supaya 93 strip tetap ringan di VRAM; sisi frame selalu kelipatan 4
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.3' -replace 'textureCompression: 0', 'textureCompression: 2'
function Save-Strip($frames, $name) {
    $dir = if ($OutDir) { $OutDir } else { Join-Path $Art "hd\v3" }
    $png = Join-Path $dir "$name.png"
    ([HD]::Pack([Walk]::HalfAll($frames), $false)).Save($png)
    if ($OutDir) { return }
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
$n = 0
foreach ($f in Get-ChildItem (Join-Path $Art "hd\v3") -Filter "$Only.png" | Where-Object { $_.Name -match '^zs_[a-z]+_\d+\.png$' }) {
    $kind = ($f.BaseName -split '_')[1]
    $stride = switch ($kind) { "runner" { 0.32 } "tank" { 0.2 } default { 0.27 } }
    $bob = switch ($kind) { "runner" { 0.03 } "tank" { 0.025 } default { 0.02 } }
    $src = [Walk]::Inner([HD]::LoadPng($f.FullName), 8)
    $pad = [int]([math]::Ceiling($src.w * 0.1 / 8) * 8)
    $src = [Walk]::Pad($src, $pad)
    Save-Strip ([Walk]::Cycle($src, 16, $stride, $bob, 0.14)) "$($f.BaseName)_walk"
    $cut = [math]::Round([Walk]::LastCut, 2)
    Save-Strip ([Walk]::Idle($src, 20)) "$($f.BaseName)_idle"
    Save-Strip ([Walk]::Attack($src)) "$($f.BaseName)_attack"
    $n++; Write-Host "  $($f.BaseName) (potongan kaki $cut)"
}
"Selesai: $n zombie x 3 animasi"
