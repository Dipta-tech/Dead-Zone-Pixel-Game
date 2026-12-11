# DEAD ZONE - GEDUNG KOTA 3D: 20 toko/gedung (CityShops.cs), benda atap, dinding samping, kanopi, papan neon (CityRoofs.cs), rintangan jalan (CityBlocks.cs), semuanya di-ray-trace (CityRT.cs).
# Hasil: Resources/Art/hd/v3/bld/*.png (alpha = kedalaman untuk relief), *_e.png (cahaya sendiri), dan daftar.txt untuk World/CityBuilder3D.cs.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_buildings.ps1 [-Only ramen,mart,atap_hvac] [-Ppu 128] [-Ss 3] [-Ao 10]      (semua: sekitar 20 menit)
param([string]$Only = "", [double]$Ppu = 128, [int]$Ss = 3, [int]$Ao = 10)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -Path (@("BossHD.cs", "CityRT.cs", "CityKit.cs", "CityShops.cs", "CityRoofs.cs", "CityBlocks.cs") | % { Join-Path $PSScriptRoot $_ }) -ReferencedAssemblies System.Drawing -IgnoreWarnings
$art = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path
$dir = Join-Path $art "hd\v3\bld"; New-Item -ItemType Directory -Force $dir | Out-Null
$list = Join-Path $dir "daftar.txt"; $rows = [ordered]@{}
if (Test-Path $list) { Get-Content $list | ? { $_ -and -not $_.StartsWith("#") } | % { $rows[$_.Split(" ")[0]] = $_ } }
$pick = if ($Only) { $Only.Split(",") } else { $null }
function Want($n) { return -not $pick -or $pick -contains $n }
foreach ($n in [CityShops]::Names) { if (Want $n) { $rows[$n] = [CityShops]::Render($n, $dir, $Ppu, $Ss, $Ao); "  $n" } }
foreach ($n in [CityRoofs]::Props) { if (Want "atap_$n") { $rows["atap_$n"] = [CityRoofs]::Prop($n, $dir, $Ppu, $Ss, $Ao); "  atap_$n" } }
for ($i = 0; $i -lt 3; $i++) { if (Want "lantai$i") { $rows["lantai$i"] = [CityRoofs]::Base($i, $dir, 96, 2, $Ao); "  lantai$i" } }
for ($i = 0; $i -lt 4; $i++) { if (Want "samping$i") { $rows["samping$i"] = [CityRoofs]::Side($i, $dir, $Ppu, 2, $Ao); "  samping$i" } }
for ($i = 0; $i -lt 6; $i++) { if (Want "kanopi$i") { $rows["kanopi$i"] = [CityRoofs]::Awning($i, $dir, $Ppu, $Ss, $Ao); "  kanopi$i" } }
for ($i = 0; $i -lt 8; $i++) { if (Want "plang$i") { $rows["plang$i"] = [CityRoofs]::Blade($i, $dir, $Ppu, $Ss, $Ao); "  plang$i" } }
foreach ($n in [CityBlocks]::Names) { if (Want $n) { $rows[$n] = [CityBlocks]::Render($n, $dir, $Ppu, $Ss, $Ao); "  $n" } }
[IO.File]::WriteAllText($list, "# nama lebar lantai tinggi sisi-atas lalu lampu (x y r g b radius); benda lain: nama lebar tinggi. Dibuat oleh make_buildings.ps1`n" + (($rows.Values) -join "`n") + "`n")
# .meta: tekstur biasa, mipmap trilinear, BC7; alpha = data kedalaman jadi alphaIsTransparency mati. lantai* diulang cermin.
$tmpl = (Get-Content (Join-Path $art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.4' -replace 'textureCompression: 0', 'textureCompression: 2' -replace 'alphaIsTransparency: 1', 'alphaIsTransparency: 0' -replace 'textureType: 8', 'textureType: 0' -replace 'spriteMode: 1', 'spriteMode: 0'
Get-ChildItem $dir -Filter *.png | % {
    $m = "$($_.FullName).meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $m) { $g = Select-String -Path $m -Pattern '^guid: (\w+)'; if ($g) { $guid = $g.Matches[0].Groups[1].Value } }
    $t = $tmpl -replace 'guid: \w+', "guid: $guid"; if ($_.Name -like "lantai*") { $t = $t -replace 'wrap([UVW]): 1', 'wrap$1: 2' }
    [IO.File]::WriteAllText($m, $t.Replace("`r`n", "`n").TrimEnd() + "`n")
}
