# DEAD ZONE - 7 senjata HD (GunsHD.cs): gambar utuh hd/v2/gun_*.png (ikon, pickup, inventory) dan
# potongan untuk dipegang rangka tentara: hd/v3/rig/gunb_* (badan) + gunm_* (magasin / pompa).
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_guns.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @("CityArt.cs", "CityHD.cs", "ItemsHD.cs", "GunsHD.cs", "Flash.cs" | ForEach-Object { Join-Path $here $_ }) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.6'
$rig = Join-Path $Art "hd\v3\rig"; New-Item -ItemType Directory -Force $rig | Out-Null
if (-not (Test-Path "$rig.meta")) { [IO.File]::WriteAllText("$rig.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n") }
function Save($cv, $rel) { SaveRaw ([HD]::Pack1($cv, $false)) $rel }
function SaveRaw($cv, $rel) {
    $png = Join-Path $Art $rel; $cv.Save($png)
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
foreach ($n in "pistol", "rifle", "shotgun", "smg", "sniper", "m60", "scar") {
    Save ([ItemsHD]::Gun($n, 0)) "hd\v2\gun_$n.png"; Save ([ItemsHD]::Gun($n, 1)) "hd\v3\rig\gunb_$n.png"; Save ([ItemsHD]::Gun($n, 2)) "hd\v3\rig\gunm_$n.png"
    Write-Host "  $n"
}
SaveRaw ([HD]::Pack([Flash]::Frames(), $false)) "hd\v3\rig\flash.png" # kilatan moncong
"Selesai: 7 senjata + kilatan"
