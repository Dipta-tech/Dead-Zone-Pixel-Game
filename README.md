# DEAD ZONE — Zombie Survival

Game 2D top-down shooter bergaya *Alien Shooter*, dibuat dengan **Unity 6.3 (6000.3.26f1)** dan **URP 2D**.
Selamatkan diri dari fasilitas karantina yang dipenuhi zombie: cari kartu akses, bertahan dari ambush,
kalahkan Mutant Boss, lalu kabur lewat titik evakuasi.

Dibuat sebagai proyek mata kuliah pengembangan gim. Desain lengkapnya ada di dokumen **DEAD ZONE GDD v4.0**.

## Fitur

- 3 misi berbasis ruangan: **Gerbang Karantina**, **Lab Kontainmen**, **Reaktor**.
- Kartu akses merah/biru, pintu terkunci, ambush (gerbang tetap bisa dibuka), extraction.
- 7 senjata (pistol, shotgun, rifle, SMG, sniper, M60, SCAR-L), granat, dan barel peledak berantai.
- Zombie **Walker**, **Runner**, **Tank** (pathfinding flow field) dan **Mutant Boss** 3 fase dengan aba-aba serangan di lantai.
- **Pos militer Commander**: pagar besi beraliran listrik, 4 penembak M60, 3 menara senapan mesin, dan 2 tank menahan serbuan zombie tanpa henti yang hanya bisa masuk lewat gerbang tengah; gulungan kawat berduri besar di garis terluar menjerat zombie yang menabraknya; garis depan bisa terdesak mundur sampai ke tank lalu menyerang balik. Saat Commander direkrut, alarm kebakaran berdering dan hitung mundur 40 detik "PERTAHANKAN CAMP" berjalan sampai dua helikopter serbu datang membantai zombie di luar camp dengan rudal.
- **Armory** antar-misi (senjata, amunisi, granat, 6 upgrade), credit dari kill dan peti, simpan otomatis (Continue), Retry.
- Pixel art 28 warna, pencahayaan URP 2D, 56 efek suara, musik adaptif. Semua aset dibuat lewat skrip di `Tools/`.

## Menjalankan

1. Buka proyek dengan **Unity 6000.3.26f1** (Unity Hub → Add → Add project from disk). Import pertama butuh beberapa menit.
2. Buka `Assets/Scenes/SampleScene.unity`, atur Game view ke **Full HD (1920x1080)**, lalu tekan **Play**.

Game membangun dirinya sendiri dari kode saat Play, jadi tidak ada objek yang perlu ditambahkan ke scene.

## Kontrol

| Tombol | Aksi |
|---|---|
| W A S D | Bergerak |
| Mouse / klik kiri | Membidik / menembak |
| Klik kanan atau G | Lempar granat |
| R / E / Shift | Reload / buka peti / sprint |
| Q, 1 sampai 7, atau scroll | Ganti senjata |
| N | Night vision nyala / mati |
| F / V / M | Senter / kamera 3D atau 2D / peta |
| Esc | Pause |

## Build

Menu **DEAD ZONE → Build macOS** atau **Build Windows (x86_64)**; hasilnya di `Builds/` (tidak masuk repo).
Build Windows dari Mac butuh modul *Windows Build Support (Mono)* di Unity Hub.
Build macOS sudah dicoba; build Windows belum dicoba.

## Struktur dan cara mengubah game

Ringkasan folder, lokasi angka balancing (`Scripts/Core/Balance.cs`), denah level (`Resources/Levels`),
dan generator sprite/audio ada di [README_DEAD_ZONE.md](README_DEAD_ZONE.md).

## Bekerja dalam tim

- Buat branch sendiri, commit, lalu buka Pull Request.
- Commit file `.meta` bersama asetnya (pemotongan sprite disimpan di sana).
- Jangan jalankan ulang generator di `Tools/` bila sprite/suara sudah diedit manual, karena akan menimpanya.
 
di coba di coba
