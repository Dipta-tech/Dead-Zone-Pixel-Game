# DEAD ZONE - potongan rangka hero & 4 survivor (Soldier.cs) -> Resources/Art/hd/v3/rig/<nama>_{torso,head,legs,upper,fore,torsob,headb}.png
# + hand_trigger/hand_support. Dirakit di game oleh SoldierRig.cs (pose: SoldierPose.cs).
# Sumber: Post_Apocalyptic_Survivor_Zombies_pack (KB Games) yang sudah diekstrak; lembar aslinya tidak disimpan di repo.
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_soldier.ps1 -Src "<folder berisi Character3.png>"
param([Parameter(Mandatory = $true)][string]$Src, [switch]$BackOnly)
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
Add-Type -Path (Join-Path $here "Figures.cs") -ReferencedAssemblies System.Drawing
Add-Type -Path @("CityArt.cs", "CityHD.cs", "Walk.cs", "Soldier.cs" | ForEach-Object { Join-Path $here $_ }) -ReferencedAssemblies System.Drawing
$Art = (Resolve-Path (Join-Path $here "..\..\Assets\DeadZone\Resources\Art")).Path
$kb = Get-ChildItem $Src -Recurse -Filter "Character3.png" | Select-Object -First 1 | ForEach-Object { $_.DirectoryName }
if (-not $kb) { throw "Character3.png tidak ditemukan di $Src" }
$rig = Join-Path $Art "hd\v3\rig"; New-Item -ItemType Directory -Force $rig | Out-Null
$tmpl = (Get-Content (Join-Path $Art "v3\city\car0.png.meta") -Raw) -replace 'mipBias: 0\b', 'mipBias: -0.5'
$tmplC = $tmpl -replace 'textureCompression: 0', 'textureCompression: 2'
function Save($cv, $name, $t) {
    $png = Join-Path $rig "$name.png"; $cv.Save($png)
    $meta = "$png.meta"; $guid = [guid]::NewGuid().ToString("N")
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    [IO.File]::WriteAllText($meta, (($t -replace 'guid: \w+', "guid: $guid").Replace("`r`n", "`n").TrimEnd() + "`n"))
}
# figur bersih (tanpa figur tetangga) lewat ekstraktor yang sama dengan import_v3.ps1
function Clean($file, $index) {
    $res = New-Object System.Collections.ArrayList
    foreach ($x in [Figures]::Extract((Join-Path $kb $file), 800, 1, $true)) {
        $parts = if ($x.bmp.Width -gt $x.bmp.Height * 1.4 -and $x.area -gt 25000) { [Figures]::SplitWide($x.bmp) } else { @($x.bmp) }
        foreach ($p in $parts) { [void]$res.Add([Figures]::CleanBottom($p, 0.2)) }
    }
    $tmp = [IO.Path]::GetTempFileName(); $res[$index].Save($tmp); $cv = [HD]::LoadPng($tmp); Remove-Item $tmp; return $cv
}
$who = [ordered]@{ hero = @("Character3.png", 0); surv_0 = @("Character 1.png", 1); surv_1 = @("Character 2.png", 4); surv_2 = @("Character 1.png", 1); surv_3 = @("Character 2.png", 4) }
$seed = 900
foreach ($n in $who.Keys) {
    $d = [Soldier]::Def($n); $f = $null; $seed += 10
    if (-not $BackOnly) { $f = [Soldier]::Figure([HD]::LoadPng((Join-Path $kb $who[$n][0])), $d, (Clean $who[$n][0] $who[$n][1])) }
    if (-not $BackOnly) {
    Save ([HD]::Pack1([Soldier]::Torso($f, $d, $seed), $false)) "${n}_torso" $tmpl
    Save ([HD]::Pack1([Soldier]::Head($f, $d, $seed + 1), $false)) "${n}_head" $tmpl
    }
    # tampak belakang (badan + kepala), dipakai saat membidik ke atas / menjauhi kamera
    $bd = [Soldier]::BackDef($n); $bf = [Soldier]::BackFigure([HD]::LoadPng((Join-Path $kb $who[$n][0])), $bd)
    Save ([HD]::Pack1([Soldier]::Torso($bf, $bd, $seed + 5), $false)) "${n}_torsob" $tmpl
    Save ([HD]::Pack1([Soldier]::Head($bf, $bd, $seed + 6), $false)) "${n}_headb" $tmpl
    if ($BackOnly) { Write-Host "  $n (belakang)"; continue }
    Save ([HD]::Pack([Soldier]::Legs($f, $d, 16, $seed + 2), $false)) "${n}_legs" $tmplC
    Save ([HD]::Pack1([Soldier]::Limb($f, $d, $d.upper, $seed + 3), $false)) "${n}_upper" $tmpl
    Save ([HD]::Pack1([Soldier]::Limb($f, $d, $d.fore, $seed + 4), $false)) "${n}_fore" $tmpl
    Write-Host "  $n"
}
if ($BackOnly) { "Selesai: tampak belakang"; return }
Save ([HD]::Pack1([Soldier]::Hand($true, [Cv]::C(46, 46, 52), 1.0, 16), $false)) "hand_trigger" $tmpl
Save ([HD]::Pack1([Soldier]::Hand($false, [Cv]::C(46, 46, 52), 1.0, 17), $false)) "hand_support" $tmpl
"Selesai: hero + 4 survivor"
