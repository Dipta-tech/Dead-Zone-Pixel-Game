# DEAD ZONE - item drop & peti HD (ItemsHD.cs). Hasil: Resources/Art/v3/city/drop_*.png, chest_*.png
# dan ikon kartu/uang/medkit di Resources/Art/hd/pickups.png (dipakai HUD).
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_items.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path @((Join-Path $here "CityArt.cs"), (Join-Path $here "CityHD.cs"), (Join-Path $here "ItemsHD.cs")) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.6'
function Save($cv, $rel) {
    $png = Join-Path $Art $rel; $cv.Save($png)
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
    Write-Host "  $rel"
}
$it = [ordered]@{
    vest = [ItemsHD]::Vest(); ammo = [ItemsHD]::AmmoBox(0); ammo_shotgun = [ItemsHD]::AmmoBox(1); ammo_sniper = [ItemsHD]::AmmoBox(2)
    grenade = [ItemsHD]::Frag(); medkit = [ItemsHD]::Medkit($false); medkit_big = [ItemsHD]::Medkit($true)
    cash = [ItemsHD]::Cash(); key_red = [ItemsHD]::Key($true); key_blue = [ItemsHD]::Key($false)
}
foreach ($k in $it.Keys) { Save ([HD]::Pack1($it[$k], $false)) "v3\city\drop_$k.png" }
$fr = New-Object 'System.Collections.Generic.List[Cv]'
foreach ($k in "medkit", "vest", "ammo", "cash", "key_red", "key_blue") { $fr.Add([ItemsHD]::Fit($it[$k], 128)) }
Save ([HD]::Pack($fr, $false)) "hd\pickups.png"
$i = 0
foreach ($n in "lid_top", "front", "side", "lid_front", "lid_side", "lid_inner", "inside") { Save ([HD]::Pack1([ItemsHD]::ChestFace($i), $false)) "v3\city\chest_$n.png"; $i++ }
"Selesai"
