# DEAD ZONE - versi HD (4x, tepi halus + relief cahaya) untuk karakter, zombie, monster, senjata & item.
# File asli TIDAK diubah: hasil ditulis ke Assets/DeadZone/Resources/Art/hd/<path asli>.png dan
# Art.cs otomatis memakai versi hd/ bila ada (hapus folder hd/ untuk kembali ke pixel art).
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_chars_hd.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "PropsHD.cs")) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.6'
function Dir-Meta($d) {
    New-Item -ItemType Directory -Force $d | Out-Null
    if (-not (Test-Path "$d.meta")) { [IO.File]::WriteAllText("$d.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n") }
}
$script:n = 0
function Save-Hd($cv, $rel) { Save-At $cv ("hd\" + $rel) }
function Save-At($cv, $relFromArt) {
    $png = Join-Path $Art $relFromArt
    Dir-Meta (Split-Path -Parent $png)
    $cv.Save($png); $script:n++
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
Dir-Meta (Join-Path $Art "hd")
$seed = 500
# strip frame persegi (tinggi = sisi frame)
$strips = @()
$strips += Get-ChildItem (Join-Path $Art "v3") -Filter "*.png" | Where-Object { $_.Name -match '^(hero_|survivor|zs_)' } | ForEach-Object { "v3\" + $_.Name }
$strips += Get-ChildItem (Join-Path $Art "v3\monsters") -Filter "*.png" | ForEach-Object { "v3\monsters\" + $_.Name }
$strips += Get-ChildItem (Join-Path $Art "v2") -Filter "*.png" | Where-Object { $_.Name -match '^z(walker|runner|tank)_' } | ForEach-Object { "v2\" + $_.Name }
foreach ($rel in $strips) {
    $seed += 37
    $src = [HD]::LoadPng((Join-Path $Art $rel))
    $fr = [HD]::Slice($src)
    Save-Hd ([HD]::Pack([HD]::UpSharpAll($fr, 0.9, 0.55, $seed), $false)) $rel
    Write-Host ("  " + $rel + "  x" + $fr.Count)
}
# gambar tunggal (senjata, item)
$singles = Get-ChildItem (Join-Path $Art "v2") -Filter "*.png" | Where-Object { $_.Name -match '^item_' } | ForEach-Object { "v2\" + $_.Name }
foreach ($rel in $singles) {
    $seed += 37
    $src = [HD]::LoadPng((Join-Path $Art $rel))
    Save-Hd ([HD]::Pack1([HD]::UpSharp($src, 0.8, 0.6, $seed), $false)) $rel
    Write-Host ("  " + $rel)
}
# sprite lama 16 PPU (Art.Frames): tajam / lembut (efek) / font halus
foreach ($nm in "crate", "shells") {
    $seed += 37
    $fr = [HD]::Slice([HD]::LoadPng((Join-Path $Art "$nm.png")))
    Save-Hd ([HD]::Pack([HD]::UpSharpAll($fr, 0.8, 0.5, $seed, $true, $false), $false)) "$nm.png"; Write-Host "  $nm"
}
foreach ($nm in "explosion", "muzzle_pistol", "muzzle_rifle", "muzzle_shotgun", "blood_big", "blood_small", "blood_hit", "telegraph", "emerge", "scorch", "dust") {
    $seed += 37
    $fr = [HD]::Slice([HD]::LoadPng((Join-Path $Art "$nm.png")))
    Save-Hd ([HD]::Pack([HD]::UpAll($fr, $false, 0, 0.6, $seed), $false)) "$nm.png"; Write-Host "  $nm"
}
$fr = [HD]::Slice([HD]::LoadPng((Join-Path $Art "font.png")))
Save-Hd ([HD]::Pack([HD]::UpGlyphAll($fr), $false)) "font.png"; Write-Host "  font (8x)"
Save-Hd ([HD]::Pack1([HD]::UpSharp([HD]::LoadPng((Join-Path $Art "logo.png")), 0.6, 0.5, 991, $true, $false), $false)) "logo.png"; Write-Host "  logo"
# digambar langsung HD: granat (2 frame: normal, lampu bip) & drum minyak (utuh, rusak)
$g = New-Object 'System.Collections.Generic.List[Cv]'; $g.Add([PropsHD]::Grenade($false)); $g.Add([PropsHD]::Grenade($true))
Save-Hd ([HD]::Pack($g, $false)) "grenade.png"; Write-Host "  grenade (native HD)"
Save-At ([HD]::Pack1([PropsHD]::OilDrum($false), $false)) "v3\city\oildrum0.png"
Save-At ([HD]::Pack1([PropsHD]::OilDrum($true), $false)) "v3\city\oildrum1.png"; Write-Host "  oildrum (native HD)"
# gerbang pagar 3D (berdiri, diayun buka-tutup): 0 kawat, 1 merah, 2 biru + tiang engsel
for ($k = 0; $k -lt 3; $k++) { Save-At ([HD]::Pack1([PropsHD]::GatePanel($k), $false)) "v3\city\gate3d_$k.png" }
Save-At ([HD]::Pack1([PropsHD]::GatePost(), $false)) "v3\city\gate3d_post.png"; Write-Host "  gate3d (native HD)"
"Selesai: $script:n gambar HD"
# animasi jalan zombie dibuat dari pose HD di atas
& (Join-Path $here "make_zombie_walk.ps1")
# 5 senjata digambar langsung HD
& (Join-Path $here "make_guns.ps1")
