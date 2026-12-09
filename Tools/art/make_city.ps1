# DEAD ZONE - generator aset tema "Retro City Hancur" -> Assets/DeadZone/Resources/Art/v3/city
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_city.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs")) -ReferencedAssemblies System.Drawing
$Out = Join-Path $here "..\..\Assets\DeadZone\Resources\Art\v3\city"
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$script:saved = @()
# HD: semua gambar 4x + gutter (lihat CityHD.cs). grain = tekstur, relief = bayangan cahaya kiri-atas
$script:seed = 1
function W($cv, $name) { $cv.Save((Join-Path $Out "$name.png")); $script:saved += $name }
function S($cv, $name, $g = 0.07, $r = 1.3) { $script:seed += 101; W ([HD]::Pack1([HD]::Up($cv, $false, $g, $r, $script:seed), $false)) $name }
# SS: versi tajam untuk kendaraan & props (siluet tegas anti-alias, warna halus, shading volume)
function SS($cv, $name, $r = 0.8) { $script:seed += 101; W ([HD]::Pack1([HD]::UpSharp($cv, $r, 0.5, $script:seed, $true, $false), $false)) $name }
function L($list, $name, $wrap = $false, $g = 0.07, $r = 1.3) { $script:seed += 101; W ([HD]::Pack([HD]::UpAll($list, $wrap, $g, $r, $script:seed), $wrap)) $name }
function LN($list, $name) { W ([HD]::Pack($list, $true)) $name }  # sudah HD (digambar langsung 128 px)

LN ([HD]::Road()) "road"
foreach ($v in 0..2) { LN ([HD]::Sidewalk($v)) "side$v" }
LN ([HD]::Marks()) "marks"
LN ([HD]::Roof()) "roof"
L ([City]::RoofProps()) "roofprops"
foreach ($p in 0..4) { $fl = [City]::Facade($p); L $fl "facade$p" $true 0.09 1.5; L ([City]::Glow($fl)) "glow$p" $false 0 0 }
S ([City]::Cornice()) "cornice"
L ([City]::Gates()) "gate" $true
L ([City]::Barrier()) "barrier" $true

# api 32x48 -> kanvas persegi 48 (api di tengah, dasar di bawah)
$fire = New-Object 'System.Collections.Generic.List[Cv]'
foreach ($f in [City]::Fire()) { $sq = New-Object Cv 48, 48; $sq.Blit($f, 8, 0); $fire.Add($sq) }
L $fire "fire" $false 0 0
L ([City]::Smoke()) "smoke" $false 0 0
S ([City]::Dot(2)) "dot" 0 0

$cars = @(
    @(0, @(170, 40, 36), $false), @(0, @(46, 78, 140), $false), @(1, @(70, 110, 70), $false), @(2, @(220, 176, 40), $false),
    @(3, @(30, 30, 34), $false), @(4, @(200, 200, 196), $false), @(0, @(0, 0, 0), $true), @(4, @(0, 0, 0), $true),
    @(1, @(150, 152, 156), $false), @(0, @(60, 140, 140), $false))
$i = 0
foreach ($c in $cars) { SS ([City]::Car($c[0], [Cv]::C($c[1][0], $c[1][1], $c[1][2]), $c[2], 1000 + $i * 17)) "car$i"; $i++ }
SS ([City]::Bus(4242)) "bus"
SS ([City]::Heli()) "heli"
SS ([City]::Blade()) "blade"
S ([City]::ScorchBig()) "scorch_big"
SS ([City]::StreetLamp()) "lamp"
SS ([City]::TrafficLight()) "tlight"
SS ([City]::Dumpster()) "dumpster"
SS ([City]::Rubble()) "rubble"
SS ([City]::Barricade()) "barricade"
SS ([City]::HeliFly()) "heli_fly"
S ([City]::Rotor()) "rotor"
S ([City]::Helipad()) "helipad"
SS ([City]::ArmorIcon()) "item_armor"
SS ([City]::AmmoIcon()) "item_ammo"
L ([City]::Decor()) "decor"
$neon = @(@("BAR", 255, 60, 170), @("24H", 60, 230, 255), @("MOTEL", 255, 210, 60), @("PIZZA", 255, 70, 50), @("OPEN", 90, 255, 120), @("CLUB", 190, 90, 255), @("CAFE", 255, 140, 40), @("DINER", 80, 140, 255))
$i = 0
foreach ($n in $neon) { S ([City]::Neon($n[0], [Cv]::C($n[1], $n[2], $n[3]), 70 + $i)) "neon$i" 0 0.4; $i++ }

# .meta: tekstur HD halus (trilinear + mipmap + aniso), tanpa kompresi, maks 8192, dipotong runtime oleh Art.cs
$tmpl = Get-Content (Join-Path $here "..\..\Assets\DeadZone\Resources\Art\v2\hero_idle.png.meta") -Raw
$tmpl = $tmpl -replace 'enableMipMap: 0', 'enableMipMap: 1' -replace 'filterMode: 0', 'filterMode: 2' -replace 'aniso: 1', 'aniso: 4' -replace 'maxTextureSize: 4096', 'maxTextureSize: 8192'
foreach ($nm in $script:saved) {
    $meta = Join-Path $Out "$nm.png.meta"
    $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
if (-not (Test-Path "$Out.meta")) {
    [IO.File]::WriteAllText("$Out.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
}
"Selesai: $($script:saved.Count) gambar -> $Out"
