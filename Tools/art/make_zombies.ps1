# DEAD ZONE - SEMUA ZOMBIE 3D HD (ZombieSDF.cs): tiap penampilan -> _walk 16, _idle 16, _attack 8 (0-3 ancang-ancang, 4-7 sabetan), _dead 1 frame.
# korban = mayat warga sipil (1 frame, korban_<n>.png) untuk zona pembantaian (World/MassacreModel.cs).
# Hasil: Resources/Art/hd/v3/zs_<jenis>_<n>_<anim>.png, gutter 8 px, telapak kaki 12 px dari bawah frame. Dipakai Enemy.cs (AnimStrip).
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_zombies.ps1 [-Only walker,tank,korban] [-Index 0,3] [-Ss 3]      (semua: sekitar 20 menit)
param([string]$Only = "walker,runner,tank,bloater,crawler,korban", [string]$Index = "", [int]$Ss = 3)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot "BossHD.cs"), (Join-Path $PSScriptRoot "ZombieSDF.cs"), (Join-Path $PSScriptRoot "HumanSDF.cs") -ReferencedAssemblies System.Drawing
$dir = Join-Path (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path "hd\v3"
# impor: mipmap + trilinear, kompresi BC7 supaya ringan di VRAM
$tmpl = (Get-Content (Join-Path $dir "..\..\v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.3' -replace 'textureCompression: 0', 'textureCompression: 2'
foreach ($kind in $Only.Split(",")) {
    $size = switch ($kind) { "tank" { 352 } "bloater" { 320 } "crawler" { 320 } default { 288 } }
    $ppu = if ($kind -eq "tank") { 112 } else { 128 }
    $cast = [ZombieSDF]::Cast($kind)
    for ($i = 0; $i -lt $cast.Count; $i++) {
        if ($Index -and ($Index.Split(",") -notcontains "$i")) { continue }
        foreach ($a in $(if ($kind -eq "korban") { @("dead") } else { "walk", "idle", "attack", "dead" })) {
            $png = Join-Path $dir $(if ($kind -eq "korban") { "korban_$i.png" } else { "zs_${kind}_${i}_$a.png" })
            [ZombieSDF]::Strip($kind, $cast[$i], $a, $size, $ppu, 12, $Ss, $png, -1)
            $guid = [guid]::NewGuid().ToString("N")
            if (Test-Path "$png.meta") { $m = Select-String -Path "$png.meta" -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
            [IO.File]::WriteAllText("$png.meta", (($tmpl -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
        }
        "  zs_${kind}_$i $($cast[$i].name)"
    }
}
