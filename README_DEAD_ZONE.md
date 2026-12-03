# DEAD ZONE — Zombie Survival (Unity 6.3, URP 2D)

Game top-down shooter 2D sesuai **GDD v4.0**. Seluruh game dibangun dari kode saat Play, jadi cukup:

1. Buka proyek ini di Unity 6.3 (6000.3.26f1).
2. Buka `Assets/Scenes/SampleScene.unity` (scene default).
3. Tekan **Play**. Game langsung masuk ke Main Menu.

Tip: atur Game view ke **1920x1080** atau **Full HD** agar skala pixel-perfect pas (resolusi referensi 320x180).

## Kontrol

| Tombol | Aksi |
|---|---|
| W A S D | Bergerak |
| Mouse | Membidik (karakter menghadap kursor) |
| Klik kiri | Menembak (pistol per klik; shotgun/rifle boleh ditahan) |
| Klik kanan / G | Lempar granat ke kursor |
| R | Reload |
| E | Buka peti perbekalan |
| Shift | Sprint |
| 1 / 2 / 3, scroll | Ganti senjata |
| Esc | Pause / kembali |

## Isi game

- 3 misi (Gerbang Karantina, Lab Kontainmen, Reaktor) dari denah Lampiran A GDD.
- Kartu akses merah/biru, pintu otomatis dan pintu berwarna, ambush yang mengunci ruangan, extraction.
- Pistol, shotgun, rifle, granat, barel peledak berantai.
- Walker, Runner, Tank (flow field + separation), Mutant Boss 3 fase dengan aba-aba di lantai.
- Armory (senjata, amunisi, granat, 6 upgrade), save otomatis (Continue), Retry, Pause, Settings.
- HUD lengkap: health/armor, objektif, bar boss, credit/kills, ammo, granat, kartu, crosshair, panah objektif.
- Pencahayaan URP 2D: senter pemain, cahaya ruangan, muzzle flash, ledakan, lampu darurat saat ambush.
- Darah dan bangkai permanen (maks. 200), selongsong peluru, screen shake, hit flash, knockback.
- Musik adaptif (lapisan combat), ambience, 56 efek suara.

## Struktur folder

```
Assets/DeadZone/
  Scripts/Core     Game (state), RunState (save), Balance (semua angka), Audio, Kamera, Mission, Input
  Scripts/Actors   Player, Enemy (Walker/Runner/Tank), Boss
  Scripts/World    Level (denah -> Tilemap), FlowField, Props (pintu, barel, peti, pickup, ambush), FX
  Scripts/UI       PixelText (font pixel), UIKit, UIRoot (semua menu), HUD
  Resources/Art    77 sprite sheet PNG (sudah di-slice, PPU 16, filter Point)
  Resources/Audio  SFX + musik WAV
  Resources/Levels Mission01-03 (.txt denah + _meta.json)
  Resources/Shaders  shader sprite unlit / flash / additive
  Editor           menu "DEAD ZONE/Build ..." + nama layer
Tools/             generator Python untuk sprite, audio, dan data level
```

## Mengubah game

- **Balancing**: semua angka ada di `Scripts/Core/Balance.cs` (health, damage, harga, dll.).
- **Level**: edit `Resources/Levels/Mission0N.txt` (legenda karakter ada di GDD Bab 16.2).
- **Sprite**: ganti PNG di `Resources/Art` dengan ukuran dan jumlah frame yang sama, atau jalankan
  `python3 Tools/art/gen_art.py Assets/DeadZone/Resources/Art` (butuh Pillow + numpy).
- **Audio**: `python3 Tools/sfx/gen_audio.py Assets/DeadZone/Resources/Audio` (butuh numpy + scipy).

## Build

Menu **DEAD ZONE → Build Windows (x86_64)** atau **Build macOS**. Hasil di folder `Builds/`.
Build Windows dari Mac butuh modul *Windows Build Support (Mono)* di Unity Hub.

## Catatan

- Folder `ClaudeBridge/` dan `Assets/DeadZone/Editor/Bridge` adalah alat uji yang dipakai Claude
  (baca hasil compile, Play, screenshot). Hanya aktif di Editor dan tidak ikut ke build. Boleh dihapus.
- `Scripts/Core/DevCommands.cs` berisi perintah uji (lompat misi, god mode). Tidak dipakai di gameplay normal.
