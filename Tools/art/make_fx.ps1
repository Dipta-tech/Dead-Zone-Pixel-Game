# DEAD ZONE - efek HD (FxArt.cs): bola api & asap -> Resources/Art/v3/fx/blast.png + smoke.png, pendar cahaya -> Resources/Art/hd/glow.png
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_fx.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path (Join-Path $here "FxArt.cs") -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$dir = Join-Path $Art "v3\fx"; New-Item -ItemType Directory -Force $dir | Out-Null
if (-not (Test-Path "$dir.meta")) { [IO.File]::WriteAllText("$dir.meta", "fileFormatVersion: 2`nguid: " + [guid]::NewGuid().ToString("N") + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: `n") }
$tmpl = Get-Content (Join-Path $Art "hd\explosion.png.meta") -Raw
function Save-Fx($b, $png) {
    $b.Save($png, [System.Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
Save-Fx ([FxArt]::Blast(256, 16)) (Join-Path $dir "blast.png")
Save-Fx ([FxArt]::Smoke(128, 10)) (Join-Path $dir "smoke.png")
Save-Fx ([FxArt]::Glow(256, 8)) (Join-Path $Art "hd\glow.png")
"Selesai: efek"
