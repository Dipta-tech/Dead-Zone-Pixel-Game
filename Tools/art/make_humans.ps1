# DEAD ZONE - POLISI, 8 WARGA SIPIL & 4 PRAJURIT 3D HD (HumanSDF.cs + ZombieSDF.cs) -> Resources/Art/hd/v3/rig/<police|civ_n|army_n>_{torso,torsob,head,headt,headk,headb,
# legs,run,low,upper,fore}.png (run = lari 16 langkah, low = 0-4 duduk, 5-9 jongkok) + hand_prop_* (makanan, karung) + hand_<nama>_trigger/support.png. headt = mulut terbuka (bicara), headk = berkedip, police_torsom/torsobm = tulisan POLISI untuk hadap kiri. Ukuran & sendi: SoldierLook (SoldierPose.cs).
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_humans.ps1 [-Only police,civ_0] [-Part torso,head,legs,run,low,limb,hand,prop] [-Ss 3] [-Out folder]
param([string]$Only = "", [string]$Part = "", [int]$Ss = 3, [string]$Out = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot "BossHD.cs"), (Join-Path $PSScriptRoot "ZombieSDF.cs"), (Join-Path $PSScriptRoot "HumanSDF.cs") -ReferencedAssemblies System.Drawing
$dir = if ($Out) { $Out } else { Join-Path (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path "hd\v3\rig" }
"sendi: " + [ZombieSDF]::Joints()
function Metas($like) {
    foreach ($f in Get-ChildItem $dir -Filter "*.png" | Where-Object { $_.Name -like $like }) {
        if (Test-Path "$($f.FullName).meta") { continue }
        $from = Join-Path $dir $(if ($f.Name -like "hand_*") { "hand_trigger.png" } elseif ($f.Name -match "_(legs|run|low)\.png$") { "hero_legs.png" } else { "hero_head.png" })
        [IO.File]::WriteAllText("$($f.FullName).meta", (((Get-Content "$from.meta" -Raw) -replace 'guid: \w+', ("guid: " + [guid]::NewGuid().ToString("N"))).Replace("`r`n", "`n").TrimEnd() + "`n"))
    }
}
foreach ($s in [ZombieSDF]::Humans()) {
    if ($Only -and ($Only.Split(",") -notcontains $s.name)) { continue }
    if ($Part -ne "prop") { [ZombieSDF]::Human($s, $dir, $Ss, $Part); "  $($s.name)" }
    if (-not $Out) { Metas "$($s.name)_*"; Metas "hand_$($s.name)_*" }
}
if (-not $Part -or $Part.Split(",") -contains "prop") { [ZombieSDF]::Props($dir, $Ss); if (-not $Out) { Metas "hand_prop_*" }; "  barang" }
