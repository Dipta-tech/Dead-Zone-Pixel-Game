# DEAD ZONE - generate ulang SFX & musik (asli dicadangkan di Tools/audio_original).
# Jalankan: powershell -ExecutionPolicy Bypass -File Tools/audio/make_audio.ps1
# Hanya suara isi ulang: tambahkan -Only reload
# Hanya suara tembakan (Guns.cs): tambahkan -Only guns
# Hanya suara mati zombie (Deaths.cs): tambahkan -Only deaths
# Hanya musik cutscene pembuka (IntroScore.cs): tambahkan -Only intro
# Musik cutscene + boss + bertahan (BattleScore.cs): tambahkan -Only music
# Radio helipad (Radio.cs): tambahkan -Only radio
# Peringatan kiamat zombie saat Commander direkrut (Doom.cs): tambahkan -Only doom
# Alarm darurat pos militer (Alarm.cs): tambahkan -Only alarm
param([string]$Only = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
Add-Type -Path (Join-Path $PSScriptRoot 'Synth.cs'), (Join-Path $PSScriptRoot 'Foley.cs'), (Join-Path $PSScriptRoot 'Guns.cs'), (Join-Path $PSScriptRoot 'IntroScore.cs'), (Join-Path $PSScriptRoot 'Deaths.cs'), (Join-Path $PSScriptRoot 'BattleScore.cs'), (Join-Path $PSScriptRoot 'Doom.cs'), (Join-Path $PSScriptRoot 'Alarm.cs'), (Join-Path $PSScriptRoot 'Radio.cs')
$out = Join-Path $root 'Assets/DeadZone/Resources/Audio'
$sr = [Synth]::SR

function W($name, $data) {
    $p = Join-Path $out ($name + '.wav')
    [Synth]::Save($p, $data, $sr)
    Write-Host ('  ' + $name + '  ' + [Math]::Round($data.Length / $sr, 2) + ' s')
}

function Deaths {
    for ($i = 1; $i -le 2; $i++) { W ('sfx_runner_death_' + $i) ([Synth]::RunnerDeath($i - 1)) }
    W 'sfx_tank_death' ([Synth]::TankDeath())
    W 'sfx_bloater_death' ([Synth]::BloaterDeath())
    for ($i = 1; $i -le 3; $i++) { W ('sfx_body_fall_' + $i) ([Synth]::BodyFall($i - 1)) }
}
if ($Only -eq 'radio') { Write-Host 'Radio helipad...'; W 'amb_radio_chatter' ([Synth]::RadioChatter()); W 'sfx_radio_in' ([Synth]::RadioIn()); return }
if ($Only -eq 'doom') { Write-Host 'Peringatan kiamat...'; W 'sfx_doom_warning' ([Synth]::DoomWarning()); return }
if ($Only -eq 'alarm') { Write-Host 'Alarm darurat pos...'; W 'amb_camp_alarm' ([Synth]::CampAlarm()); return }
if ($Only -eq 'deaths') { Write-Host 'Suara mati zombie...'; Deaths; return }
if ($Only -eq 'music') { Write-Host 'Musik cutscene, boss & bertahan...'; W 'mus_intro' ([Synth]::IntroScore()); W 'mus_boss' ([Synth]::BossTheme()); W 'mus_evac' ([Synth]::SurviveTheme()); return }
function Guns {
    # Guns.cs (generasi 2); Pistol()/Rifle()/... lama di Synth.cs tidak dipakai lagi
    W 'sfx_pistol_fire' ([Synth]::GunPistol())
    W 'sfx_rifle_fire' ([Synth]::GunRifle())
    W 'sfx_smg_fire' ([Synth]::GunSmg())
    W 'sfx_shotgun_fire' ([Synth]::GunShotgun())
    W 'sfx_sniper_fire' ([Synth]::GunSniper())
    W 'sfx_m60_fire' ([Synth]::GunM60())
    W 'sfx_scar_fire' ([Synth]::GunScar())
}
if ($Only -eq 'guns') { Write-Host 'Suara tembakan...'; Guns; return }
if ($Only -eq 'intro') { Write-Host 'Musik cutscene pembuka...'; W 'mus_intro' ([Synth]::IntroScore()); return }

Write-Host 'Isi ulang...'
W 'sfx_reload_pistol' ([Synth]::ReloadPistol())
W 'sfx_reload_rifle' ([Synth]::ReloadRifle())
W 'sfx_reload_smg' ([Synth]::ReloadSmg())
W 'sfx_reload_shotgun' ([Synth]::ReloadShotgun())
for ($i = 1; $i -le 6; $i++) { W ('sfx_reload_shotgun' + $i) ([Synth]::ReloadShotgun($i)) } # pemain: sesuai jumlah selongsong yang masuk
W 'sfx_reload_sniper' ([Synth]::ReloadSniper())
W 'sfx_reload_m60' ([Synth]::ReloadM60())
W 'sfx_reload_scar' ([Synth]::ReloadScar())
W 'sfx_gate_slide' ([Synth]::GateSlide())
W 'sfx_nv_on' ([Synth]::NightVisionOn())
W 'sfx_nv_off' ([Synth]::NightVisionOff())
if ($Only -eq 'reload') { return }

Write-Host 'Zombie...'
for ($i = 1; $i -le 3; $i++) { W ('sfx_walker_groan_' + $i) ([Synth]::Groan($i - 1)) }
W 'sfx_walker_attack' ([Synth]::Snarl())
for ($i = 1; $i -le 2; $i++) { W ('sfx_runner_screech_' + $i) ([Synth]::Screech($i - 1)) }
W 'sfx_tank_roar' ([Synth]::TankRoar())
for ($i = 1; $i -le 3; $i++) { W ('sfx_enemy_death_' + $i) ([Synth]::DeathScream($i - 1)) }
W 'sfx_crawler_hiss' ([Synth]::CrawlerHiss())
W 'sfx_crawler_death' ([Synth]::CrawlerDeath())
W 'sfx_bloater_groan' ([Synth]::BloaterGroan())
W 'sfx_bloater_burst' ([Synth]::BloaterBurst())
Deaths
W 'sfx_doom_warning' ([Synth]::DoomWarning())
W 'amb_camp_alarm' ([Synth]::CampAlarm())
W 'amb_radio_chatter' ([Synth]::RadioChatter())
W 'sfx_radio_in' ([Synth]::RadioIn())

Write-Host 'Pemain...'
for ($i = 1; $i -le 2; $i++) { W ('sfx_player_hurt_' + $i) ([Synth]::PlayerHurt($i - 1)) }
W 'sfx_player_death' ([Synth]::PlayerDeath())

Write-Host 'Senjata...'
Guns
W 'sfx_explosion_1' ([Synth]::Explosion(11, 1.0))
W 'sfx_explosion_2' ([Synth]::Explosion(12, 1.2))

Write-Host 'Alien Induk...'
W 'sfx_boss_roar' ([Synth]::AlienRoar(1100, 2.2))
W 'sfx_boss_death' ([Synth]::AlienDeath())

Write-Host 'Lampu jalan...'
W 'sfx_lamp_buzz' ([Synth]::LampBuzz())
W 'sfx_lamp_spark' ([Synth]::LampSpark())

Write-Host 'Musik...'
W 'mus_boss' ([Synth]::BossTheme())   # BattleScore.cs (BossMusic/EvacMusic lama di Synth.cs tidak dipakai lagi)
W 'mus_evac' ([Synth]::SurviveTheme())
Write-Host 'Selesai.'
