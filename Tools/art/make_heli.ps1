# DEAD ZONE - cat badan helikopter penyelamat 3D (HeliSkin.cs) -> Resources/Art/v3/heli/heli_side.png + heli_top.png
# dan helikopter serbu bantuan udara (GunshipSkin.cs) -> gunship_side.png + gunship_top.png
# Bentuk 3D-nya dibangun di game oleh Scripts/World/HeliModel.cs & GunshipModel.cs.
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_heli.ps1 [-Only gunship_side,gunship_top]
param([string[]]$Only)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path (Join-Path $here "HeliSkin.cs"), (Join-Path $here "GunshipSkin.cs") -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$dir = Join-Path $Art "v3\heli"; New-Item -ItemType Directory -Force $dir | Out-Null
if (-not (Test-Path "$dir.meta")) { [IO.File]::WriteAllText("$dir.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n") }
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'alphaIsTransparency: 1', 'alphaIsTransparency: 0'
foreach ($n in "heli_side", "heli_top", "gunship_side", "gunship_top") {
    if ($Only -and $Only -notcontains $n) { continue }
    $b = switch ($n) { "heli_side" { [HeliSkin]::Side() } "heli_top" { [HeliSkin]::Top() } "gunship_side" { [HeliSkin]::GunshipSide() } "gunship_top" { [HeliSkin]::GunshipTop() } }
    $png = Join-Path $dir "$n.png"; $b.Save($png, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
"Selesai: cat helikopter"
