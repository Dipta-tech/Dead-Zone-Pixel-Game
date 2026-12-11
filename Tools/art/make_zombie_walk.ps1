# DEAD ZONE - animasi semua zombie skin v3 (zs_*) dari pose HD tunggal:
#   _walk 16 frame (melangkah), _idle 20 frame (diam bernapas), _attack 8 frame (0-3 ancang-ancang, 4-7 mencakar).
# Hasil: Resources/Art/hd/v3/zs_<jenis>_<n>_<anim>.png, 2x resolusi asli, frame diberi ruang di tepi
# supaya ayunan tangan/kaki tidak terpotong, + gutter 8 px. Dipakai Enemy.cs (AnimStrip).
# Zombie gendut & merangkak (zs_bloater_*, zs_crawler_*) digambar oleh ZombieHD.cs: -Only monsters.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_zombie_walk.ps1 [-Only zs_walker_0] [-OutDir <folder>]
param([string]$Only = "zs_*", [string]$OutDir = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "Walk.cs"), (Join-Path $here "ZombieHD.cs")) -ReferencedAssemblies System.Drawing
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
# pose jongkok / berkaki lebar: ditarik halus (Stomp), bukan dipotong per kaki
$stomp = "zs_tank_0", "zs_tank_1", "zs_tank_2", "zs_tank_3", "zs_runner_4", "zs_runner_5", "zs_runner_6", "zs_runner_7"
[Walk]::CopyStride = 1.0; [Walk]::CopyLift = 1.5   # tentara zombie (kaki rapat): langkah penuh
# serpihan yang menempel di kaki pada gambar asli: x0, y0, x1, y1 (0..1)
$bits = @{ zs_runner_5 = @(, @(0.472, 0.75, 0.59, 0.795)); zs_walker_6 = @(, @(0.32, 0.918, 0.44, 0.97)); zs_walker_7 = @(, @(0.30, 0.914, 0.38, 0.97));
    zs_runner_7 = @(@(0.32, 0.89, 0.455, 0.97), @(0.69, 0.895, 0.776, 0.97)); zs_tank_1 = @(, @(0.34, 0.85, 0.455, 0.92)); zs_tank_2 = @(, @(0.16, 0.934, 0.25, 0.97)) }
$n = 0
foreach ($f in Get-ChildItem (Join-Path $Art "hd\v3") -Filter "$Only.png" | Where-Object { $_.Name -match '^zs_[a-z]+_\d+\.png$' }) {
    $kind = ($f.BaseName -split '_')[1]
    $stride = switch ($kind) { "runner" { 0.32 } "tank" { 0.2 } default { 0.27 } }
    $bob = switch ($kind) { "runner" { 0.03 } "tank" { 0.025 } default { 0.02 } }
    $img = [HD]::LoadPng($f.FullName); $low = [Walk]::Bottom($img)
    $done = [Cv]::A($img.Get(0, 0)) -eq 1   # penanda: pose ini sudah dibersihkan, jangan dipotong lagi
    if (-not $done -and $bits.ContainsKey($f.BaseName)) { foreach ($e in $bits[$f.BaseName]) { [Walk]::Erase($img, $e[0], $e[1], $e[2], $e[3]) } }
    $src = [Walk]::Inner([Walk]::Drop([Walk]::Clean($img), $low), 8)
    if (-not $OutDir -and -not $done) { $c = [HD]::Pack1($src, $false); $c.Set(0, 0, [Cv]::C(0, 0, 0, 1)); $c.Save($f.FullName) }   # pose tunggal ikut bersih
    $pad = [int]([math]::Ceiling($src.w * 0.1 / 8) * 8)
    $src = [Walk]::Pad($src, $pad)
    if ($stomp -contains $f.BaseName) { $w = [Walk]::Stomp($src, 16, $(if ($kind -eq "runner") { 0.34 } else { 0.26 }), 0.30, $(if ($kind -eq "runner") { 1.25 } else { 1.1 })) }
    else { $w = [Walk]::Cycle($src, 16, $stride, $bob, 0.14) }
    Save-Strip $w "$($f.BaseName)_walk"
    Save-Strip ([Walk]::Idle($src, 20)) "$($f.BaseName)_idle"
    Save-Strip ([Walk]::Attack($src)) "$($f.BaseName)_attack"
    $n++; Write-Host "  $($f.BaseName)"
}
# zombie gendut & merangkak digambar utuh per anggota badan
if ($Only -eq "zs_*" -or $Only -eq "monsters") {
    foreach ($m in "Bloater", "Crawler") {
        $b = $m.ToLower()
        Save-Strip ([ZombieHD]::"${m}Walk"(16)) "zs_${b}_walk"; Save-Strip ([ZombieHD]::"${m}Idle"(20)) "zs_${b}_idle"; Save-Strip ([ZombieHD]::"${m}Attack"()) "zs_${b}_attack"
        $n++; Write-Host "  $b"
    }
}
"Selesai: $n zombie x 3 animasi"
