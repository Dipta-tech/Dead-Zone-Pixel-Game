# DEAD ZONE - aset cutscene pembuka 3D
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_cutscene.ps1 [-only rig|props]
#   rig  : Art/hd/v3/rig/exec_* + hand_exec_* (pemain berkemeja putih & berdasi, dari hero_*)
#   police: Art/hd/v3/rig/police_* (polisi berseragam cokelat untuk baku tembak JALAN UTAMA, dari hero_*)
#   civ   : Art/hd/v3/rig/civ_0..7_* (warga sipil di pos militer, dari hero_*)
#   props: Art/cut (set lab, pisau lipat, teks pembuka & judul)
param([string]$only = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$src = @("CutKit.cs", "CutProps.cs") | ForEach-Object { Join-Path $PSScriptRoot $_ }
Add-Type -IgnoreWarnings -ReferencedAssemblies System.Drawing -Path $src
$art = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path
$rig = Join-Path $art "hd\v3\rig"
$out = Join-Path $art "cut"
if (-not (Test-Path $out)) { New-Item -ItemType Directory $out | Out-Null }
[CutKit]::Dir = $out
if ($only -eq "" -or $only -eq "rig") { [ExecRig]::All($rig) }
if ($only -eq "" -or $only -eq "police") { [ExecRig]::Police($rig) }
if ($only -eq "" -or $only -eq "civ") { [ExecRig]::Civilians($rig) }
if ($only -eq "" -or $only -eq "police" -or $only -eq "civ" -or $only -eq "arms") { [ExecRig]::Arms($rig) }
if ($only -eq "" -or $only -eq "props") { [CutProps]::All() }

function Meta($file, $text) { if (-not (Test-Path "$file.meta")) { [IO.File]::WriteAllText("$file.meta", $text.Replace("`r`n", "`n").TrimEnd() + "`n") } }
$guid = { [guid]::NewGuid().ToString("N") }
# rangka: pengaturan impor sama persis dengan gambar asal (hero_* / hand_*)
Get-ChildItem $rig -File | Where-Object { $_.Name -like "*exec*.png" -or $_.Name -like "police_*.png" -or $_.Name -like "civ_*.png" -or $_.Name -like "army_*.png" } | ForEach-Object {
    $from = Join-Path $rig ((($_.Name -replace '^exec_', 'hero_') -replace '^hand_exec_', 'hand_') -replace '^police_', 'hero_' -replace '^civ_\d+_', 'hero_' -replace '^army_', 'surv_')
    Meta $_.FullName ((Get-Content "$from.meta" -Raw) -replace 'guid: \w+', ("guid: " + (& $guid)))
}
Meta $out ("fileFormatVersion: 2`nguid: " + (& $guid) + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: ")
# sama seperti logo, tetapi tanpa mipmap dan dikompres
$base = (Get-Content (Join-Path $art "hd\logo.png.meta") -Raw) -replace 'enableMipMap: 1', 'enableMipMap: 0' -replace 'textureCompression: 0', 'textureCompression: 1'
Get-ChildItem $out -File | Where-Object { $_.Extension -ne ".meta" } | ForEach-Object { Meta $_.FullName ($base -replace 'guid: \w+', ("guid: " + (& $guid))); "{0}  {1} KB" -f $_.Name, [int]($_.Length / 1KB) }
