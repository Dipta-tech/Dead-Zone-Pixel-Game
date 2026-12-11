# DEAD ZONE - lubang jalan tol runtuh, rumput helipad, dan pintu bangunan -> Assets/DeadZone/Resources/Art/hd/v3
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_outdoor.ps1
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -IgnoreWarnings -ReferencedAssemblies System.Drawing -Path (Join-Path $PSScriptRoot "MenuLogo.cs"), (Join-Path $PSScriptRoot "Outdoor.cs")
$hd = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art\hd")).Path
$out = Join-Path $hd "v3"
[Outdoor]::Gap((Join-Path $out "jalan_putus.png"))
[Outdoor]::Grass((Join-Path $out "rumput.png"))
[Outdoor]::DoorDark((Join-Path $out "pintu_gelap.png"))
[Outdoor]::DoorLeaf((Join-Path $out "pintu_daun.png"))
$base = Get-Content (Join-Path $hd "logo.png.meta") -Raw
foreach ($n in "jalan_putus", "rumput", "pintu_gelap", "pintu_daun") {
    $f = Join-Path $out "$n.png"
    if (-not (Test-Path "$f.meta")) { [IO.File]::WriteAllText("$f.meta", ($base -replace 'guid: \w+', ("guid: " + [guid]::NewGuid().ToString("N"))).Replace("`r`n", "`n").TrimEnd() + "`n") }
    "{0}  {1} KB" -f $n, [int]((Get-Item $f).Length / 1KB)
}
