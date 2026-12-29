# DEAD ZONE - logo judul dan latar layar menu (lobby, chapter, ending) -> Assets/DeadZone/Resources/Art/v4
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_menu.ps1 [-only logo|scenes|chapter3]
param([string]$only = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$src = @("MenuLogo.cs", "MenuScenes.cs") | ForEach-Object { Join-Path $PSScriptRoot $_ } | Where-Object { Test-Path $_ }
Add-Type -IgnoreWarnings -ReferencedAssemblies System.Drawing -Path $src
$art = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path
$out = Join-Path $art "v4"
if (-not (Test-Path $out)) { New-Item -ItemType Directory $out | Out-Null }
if ($only -eq "chapter3") { [MenuScenes]::Chapter3($out) }
else {
    if ($only -ne "scenes") { [MenuLogo]::Make((Join-Path $out "logo.png")) }
    if ($only -ne "logo" -and ($src.Count -gt 1)) { [MenuScenes]::All($out) }
}

function Meta($file, $text) { if (-not (Test-Path "$file.meta")) { [IO.File]::WriteAllText("$file.meta", $text.Replace("`r`n", "`n").TrimEnd() + "`n") } }
$guid = { [guid]::NewGuid().ToString("N") }
Meta $out ("fileFormatVersion: 2`nguid: " + (& $guid) + "`nfolderAsset: yes`nDefaultImporter:`n  externalObjects: {}`n  userData: `n  assetBundleName: `n  assetBundleVariant: ")
$base = Get-Content (Join-Path $art "hd\logo.png.meta") -Raw
Get-ChildItem $out -File | Where-Object { $_.Extension -ne ".meta" } | ForEach-Object { Meta $_.FullName ($base -replace 'guid: \w+', ("guid: " + (& $guid))); "{0}  {1} KB" -f $_.Name, [int]($_.Length / 1KB) }
