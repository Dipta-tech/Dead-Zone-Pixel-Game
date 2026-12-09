# DEAD ZONE - import aset v3 (Asset unity v2.zip): karakter ranger + 23 skin zombie.
# Pemakaian: powershell -ExecutionPolicy Bypass -File Tools/art/import_v3.ps1 -Src "<folder hasil ekstrak zip>"
# (zip di dalamnya harus sudah diekstrak juga: Post_Apocalyptic_Survivor_Zombies_pack, Updated_ZombiePack_ODDBLOT)
param([Parameter(Mandatory = $true)][string]$Src)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path (Join-Path $here "Figures.cs") -ReferencedAssemblies System.Drawing
$Out = Join-Path $here "..\..\Assets\DeadZone\Resources\Art\v3"
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path

$kb = Get-ChildItem $Src -Recurse -Filter "Zombies 1.png" | Select-Object -First 1 | ForEach-Object { $_.DirectoryName }
$od = Get-ChildItem $Src -Recurse -Filter "ZombieMan_ODDBLOT_1024x.png" | Select-Object -First 1 | ForEach-Object { $_.DirectoryName }
if (-not $kb -or -not $od) { throw "Folder aset tidak ditemukan di $Src" }

$FOOT = 3
function Square($fig) { $s = [Math]::Max($fig.Width, $fig.Height) + 6; if ($s % 2) { $s++ }; [Figures]::Canvas($fig, $s, $FOOT) }
function Save($bmp, $name) { $bmp.Save((Join-Path $Out "$name.png"), [Drawing.Imaging.ImageFormat]::Png); $script:saved += $name }
$script:saved = @()

# ---- figur lembar KB (pose tunggal). Urutan sama dengan Figures.Extract (baris lalu kolom).
function KbFigs($file) {
    $res = New-Object System.Collections.ArrayList
    foreach ($x in [Figures]::Extract((Join-Path $kb $file), 800, 1, $true)) {
        $parts = if ($x.bmp.Width -gt $x.bmp.Height * 1.4 -and $x.area -gt 25000) { [Figures]::SplitWide($x.bmp) } else { @($x.bmp) }
        foreach ($p in $parts) { [void]$res.Add([Figures]::CleanBottom($p, 0.2)) }
    }
    return , $res
}
function Big($file) {
    $f = [Figures]::Extract((Join-Path $od $file), 3000, 1, $false) | Sort-Object area -Descending | Select-Object -First 1
    [Figures]::Trim($f.bmp)
}
function Px($bmp, $factor, $flip) { [Figures]::Scale($bmp, [int][Math]::Round($bmp.Height * $factor), $flip) }

$z1 = KbFigs "Zombies 1.png"; $z2 = KbFigs "Zombies 2.png"; $z3 = KbFigs "Zombies 3.png"
# figur yang di sumber menghadap kiri dibalik (game memakai flipX untuk arah kiri)
$left = @{ "z1" = @(0, 1, 2, 4); "z2" = @(1, 2, 4, 5); "z3" = @(1, 4, 6) }
function Kb($set, $name, $i, $factor) { Px $set[$i] $factor ($left[$name] -contains $i) }

$n = 0
# RUNNER: zombie menerjang / merunduk
foreach ($i in 0..5) { Save (Square (Kb $z1 "z1" $i 0.42)) ("zs_runner_" + $n); $n++ }
foreach ($i in 0, 5) { Save (Square (Kb $z3 "z3" $i 0.42)) ("zs_runner_" + $n); $n++ }
Save (Square (Px (Big "ZombieWoman2_ODDBLOT_1024x.png") 0.09 $false)) ("zs_runner_" + $n); $n++
# WALKER
$n = 0
foreach ($i in 0..5) { Save (Square (Kb $z2 "z2" $i 0.42)) ("zs_walker_" + $n); $n++ }
foreach ($i in 2, 3) { Save (Square (Kb $z3 "z3" $i 0.42)) ("zs_walker_" + $n); $n++ }
Save (Square (Px (Big "ZombieMan_ODDBLOT_1024x.png") 0.086 $false)) ("zs_walker_" + $n); $n++
Save (Square (Px (Big "ZombieWoman_ODDBLOT_1024x.png") 0.09 $false)) ("zs_walker_" + $n); $n++
# zombie tentara: pose survivor (Character 1 & 2) yang terinfeksi
$c1 = KbFigs "Character 1.png"; $c2 = KbFigs "Character 2.png"
foreach ($i in 0, 1, 2) { Save (Square ([Figures]::Zombify((Px $c1[$i] 0.37 ($i -eq 2)), 300 + $i))) ("zs_walker_" + $n); $n++ }
foreach ($i in 0, 1, 3, 4, 5) { Save (Square ([Figures]::Zombify((Px $c2[$i] 0.37 $false), 400 + $i))) ("zs_walker_" + $n); $n++ }
# SURVIVOR yang bisa diselamatkan (pose asli, tidak dizombiekan): 0 pistol, 1 shotgun, 2 AR, 3 sniper
$sv = @(@($c1, 1, $false), @($c2, 0, $false), @($c1, 0, $false), @($c2, 1, $false))
$k = 0
foreach ($e in $sv) { Save (Square (Px $e[0][$e[1]] 0.36 $e[2])) ("survivor_" + $k); $k++ }
# TANK: brute besar, lebih gelap & kemerahan + makhluk bertentakel
$n = 0
foreach ($i in 1, 4, 6) { Save (Square ([Figures]::Tint((Kb $z3 "z3" $i 0.62), 1.08, 0.86, 0.82))) ("zs_tank_" + $n); $n++ }
Save (Square (Px (Big "ZM2_ODDBLOT_1024x.png") 0.12 $true)) ("zs_tank_" + $n); $n++

# ---- HERO: ranger kamuflase (Character 3). idle = pose 0, jalan = pose 2 <-> 0.
$c3 = KbFigs "Character3.png"
$idle = Square (Px $c3[0] 0.36 $false); $walk = Square (Px $c3[2] 0.36 $false)
$s = [Math]::Max($idle.Width, $walk.Width)
$idle = [Figures]::Canvas([Figures]::Trim($idle), $s, $FOOT); $walk = [Figures]::Canvas([Figures]::Trim($walk), $s, $FOOT)
$L = New-Object 'System.Collections.Generic.List[System.Drawing.Bitmap]'
$L.Add($idle); Save ([Figures]::Sheet($L)) "hero_idle"
# jalan: 6 frame dari pose idle - badan diam, kaki bergantian melangkah
$L = [Figures]::WalkLegs($idle, 6, 0.58, 3.0, 1.6)
Save ([Figures]::Sheet($L)) "hero_walk"
foreach ($k in 0..3) { $si = Square (Px $sv[$k][0][$sv[$k][1]] 0.36 $sv[$k][2]); $L = [Figures]::WalkLegs($si, 6, 0.58, 3.0, 1.6); Save ([Figures]::Sheet($L)) ("survivor_walk_" + $k) }
$L = New-Object 'System.Collections.Generic.List[System.Drawing.Bitmap]'
foreach ($a in 0, 18, 40, 64, 84, 90) { $L.Add([Figures]::RotateCanvas([Figures]::Tint($idle, 1 - $a / 300, 1 - $a / 300, 1 - $a / 300), -$a, $FOOT)) }
Save ([Figures]::Sheet($L)) "hero_death"

# ---- .meta (sprite tunggal, Point, tanpa kompresi; dipotong saat runtime oleh Art.cs)
$tmpl = Get-Content (Join-Path $here "..\..\Assets\DeadZone\Resources\Art\v2\hero_idle.png.meta") -Raw
foreach ($nm in $script:saved) {
    $meta = Join-Path $Out "$nm.png.meta"
    $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    $txt = ($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"
    [IO.File]::WriteAllText($meta, $txt)
}
$fm = "$Out.meta"
if (-not (Test-Path $fm)) {
    [IO.File]::WriteAllText($fm, "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n")
}
"Selesai: $($script:saved.Count) gambar -> $Out"
