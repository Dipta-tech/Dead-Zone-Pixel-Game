# DEAD ZONE - generator monster: Alien Induk (boss), zombie merangkak, zombie gendut, tank militer rusak.
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_monsters.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "MonsterArt.cs")) -ReferencedAssemblies System.Drawing
$Root = Join-Path $here "..\..\Assets\DeadZone\Resources\Art\v3"
$tmpl = Get-Content (Join-Path $Root "..\v2\hero_idle.png.meta") -Raw
function Out-Dir($sub) { $d = Join-Path $Root $sub; New-Item -ItemType Directory -Force $d | Out-Null; $d = (Resolve-Path $d).Path
    if (-not (Test-Path "$d.meta")) { [IO.File]::WriteAllText("$d.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n") }
    return $d }
$script:n = 0
function S($cv, $dir, $name) {
    $png = Join-Path $dir "$name.png"; $cv.Save($png); $script:n++
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
$mon = Out-Dir "monsters"
foreach ($k in "idle", "roar", "wind", "attack", "jump", "run", "death") { S ([City]::Strip([Monster]::AlienSeq($k))) $mon ("alien_" + $k) }
S ([Monster]::TentacleSeg()) $mon "tentacle"
$L = New-Object 'System.Collections.Generic.List[Cv]'; foreach ($f in 0..3) { $L.Add([Monster]::Crawler($f, $false)) }; S ([City]::Strip($L)) $mon "crawler_walk"
$L = New-Object 'System.Collections.Generic.List[Cv]'; foreach ($f in 0..1) { $L.Add([Monster]::Crawler($f, $true)) }; S ([City]::Strip($L)) $mon "crawler_attack"
$L = New-Object 'System.Collections.Generic.List[Cv]'; foreach ($f in 0..3) { $L.Add([Monster]::Bloater($f, $false)) }; S ([City]::Strip($L)) $mon "bloater_walk"
$L = New-Object 'System.Collections.Generic.List[Cv]'; foreach ($f in 0..1) { $L.Add([Monster]::Bloater($f, $true)) }; S ([City]::Strip($L)) $mon "bloater_attack"
S ([Monster]::Gore()) $mon "gore_green"
$city = Out-Dir "city"
# tank militer ikut format HD v3/city (4x + gutter, filter halus)
$tmplPix = $tmpl
$tmpl = $tmpl -replace 'enableMipMap: 0', 'enableMipMap: 1' -replace 'filterMode: 0', 'filterMode: 2' -replace 'aniso: 1', 'aniso: 4' -replace 'maxTextureSize: 4096', 'maxTextureSize: 8192'
S ([HD]::Pack1([HD]::UpSharp([Monster]::MilTank($false, 11), 0.8, 0.5, 11, $true, $false), $false)) $city "miltank0"
S ([HD]::Pack1([HD]::UpSharp([Monster]::MilTank($true, 23), 0.8, 0.5, 23, $true, $false), $false)) $city "miltank1"
$tmpl = $tmplPix
"Selesai: $script:n gambar"
