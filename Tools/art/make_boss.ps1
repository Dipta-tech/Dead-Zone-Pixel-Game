# DEAD ZONE - BOSS ZOMBIE HD (BossHD.cs): strip animasi boss + lapisan cahayanya, ruas tentakel punggung, dan tentakel dari tanah.
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/art/make_boss.ps1 [-Only walk,roar] [-Ss 2]      (semua: sekitar 8 menit)
param([string]$Only = "", [int]$Ss = 3)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot "BossHD.cs") -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path
$mon = Join-Path $Art "hd\v3\monsters"
# impor: mipmap + trilinear, dikompresi (BC7) karena strip-nya besar
$tmpl = (Get-Content (Join-Path $mon "tentacle.png.meta") -Raw) -replace 'textureCompression: \d', 'textureCompression: 2'
function Meta($png, $t) {
    $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path "$png.meta") { $m = Select-String -Path "$png.meta" -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText("$png.meta", (($t -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
$want = if ($Only) { $Only.Split(",") } else { "idle", "walk", "run", "roar", "wind", "attack", "slamwind", "slamhit", "death", "tentacle" }
foreach ($k in $want) {
    if ($k -eq "tentacle") {
        [BossHD]::TentacleStrip(1024, 128, 2, (Join-Path $mon "tentacle.png"))
        [BossHD]::GroundTentacle(160, 320, 3, (Join-Path $Art "v3\fx\tentacle.png")); "  tentakel"; continue
    }
    # frame 544 px = 6,8 unit pada 80 px/unit; kaki 0,6 unit di atas tepi bawah (Boss.cs: PPU 20, kaki 12)
    $png = Join-Path $mon "boss_$k.png"; $glow = Join-Path $mon "boss_${k}_glow.png"
    [BossHD]::Strip($k, 544, 0.6, $Ss, $png, $glow, -1); Meta $png $tmpl; Meta $glow $tmpl; "  boss_$k"
}
"Selesai: boss"
