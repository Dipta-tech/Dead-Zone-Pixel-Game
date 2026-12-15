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
| Q | Ganti ke senjata berikutnya |
| 1 / 2 / 3, scroll | Ganti senjata |
| F | Senter |
| N | Night vision nyala / mati |
| V | Kamera 3D miring <-> 2D atas (tersimpan) |
| Esc | Pause / kembali |

## Isi game

- 3 misi (Gerbang Karantina, Lab Kontainmen, Reaktor) dari denah Lampiran A GDD. Saat ini game tamat setelah misi 1;
  misi berikutnya dibuka lewat `Balance.LastMission` setelah chapter 2 (rumah sakit) jadi.
  Save chapter 1 yang tamat tetap disimpan: CONTINUE di menu utama menampilkan "CHAPTER 2 COMING SOON".
- Kartu akses merah/biru, pintu otomatis dan pintu berwarna, ambush dengan tanda bahaya tengkorak (gerbang tidak terkunci, cukup punya kartunya), extraction.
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

## Aset v2 (zombie kartun, senjata, item)

- Sumber: `2D Zombie Free Sprite` (craftpix), `free-guns-pixel-art` (arlantr, bebas dipakai),
  `2D Health & Ammo Pickups` (fightswithbears). Hasil konversi ada di `Resources/Art/v2`.
- Konversi ulang: `powershell -ExecutionPolicy Bypass -File Tools/art/import_v2.ps1 -Src "<folder ekstrak Asset unity.zip>"`.
  Skrip ini juga menggambar karakter pemain (`hero_*`) dan menulis `.meta` (filter Point, tanpa kompresi).
- Karakter tampil berdiri (gaya 3/4) dan menghadap kiri/kanan; senjata dipegang dan berputar ke kursor.
- Senjata: Pistol, Shotgun, Rifle (beli di Armory), SMG dan Sniper (hanya ditemukan di peta/peti/drop Tank).
- TAB membuka inventory (game dijeda). Tombol 1-7 ganti senjata.
- Item acak di peta setiap misi: medkit, medkit besar, armor, amunisi, granat, dan 1-2 senjata.

## Aset v3: tema "Retro City Hancur"

- Sumber karakter/zombie: `Post_Apocalyptic_Survivor_Zombies_pack` (KB Games/Assets) dan `MiniZombiePack` (ODDBLOT),
  keduanya boleh dipakai di game komersial.
  Konversi: `powershell -ExecutionPolicy Bypass -File Tools/art/import_v3.ps1 -Src "<folder ekstrak Asset unity v2.zip>"`
  (zip di dalamnya juga harus diekstrak). Hasil: `Resources/Art/v3`.
  - Pemain: ranger kamuflase (`hero_*`, PPU 48).
  - 23 skin zombie (`zs_walker_*`, `zs_runner_*`, `zs_tank_*`). 70% zombie memakai skin ini dengan animasi prosedural
    (langkah, ancang-ancang, terjang, roboh). Sisanya sprite v2 beranimasi. Ada juga zombie tambahan yang berkeliaran di jalan.
- Seluruh grafis kota digambar prosedural oleh `Tools/art/make_city.ps1` (+ `CityArt.cs`) ke `Resources/Art/v3/city`:
  aspal, trotoar berkerb, marka jalan, fasad toko 5 warna, atap, gerbang, barrier, 10 mobil, bus, helikopter, api, asap, neon.
  Logo, latar menu, kartu chapter, dan latar ending (`Art/v4`): `Tools/art/make_menu.ps1` (`MenuLogo.cs`, `MenuScenes.cs`).
  Layar menu disusun di `Scripts/UI/UIMenus.cs` dengan bahan dari `MenuKit.cs`.
- Denah misi tetap sama, dibangun ulang oleh `World/CityBuilder.cs`:
  - Dinding menjadi gedung. Ruangan menjadi ruas jalan, koridor menjadi gang.
  - Pintu menjadi gerbang pagar kawat. Pintu merah/biru menjadi gerbang baja yang butuh kartu.
  - Rintangan '%' menjadi barrier beton.
  - Ditambah mobil rusak/terbakar, bus, helikopter jatuh yang terbakar, dan puing. Penempatannya acak tiap main
    dan selalu dicek supaya jalur tidak terputus.
- Cahaya: malam kebiruan + bulan tipis, lampu jalan sodium (sebagian berkedip/mati), papan neon berdengung,
  jendela toko menyala, lampu lalu lintas berkedip, sirine mobil polisi, dan suar merah helikopter.
  Api punya cahaya berkedip yang memunculkan bayangan, asap, dan bara.
- Senter (tombol F) terdiri dari tiga lapis cahaya:
  - Sorot utama yang memunculkan bayangan dari gedung/mobil, dengan kabut volumetrik.
  - Pendar samping yang lebar.
  - Aura di sekitar badan.

  Senter sedikit tertinggal dari bidikan, bergoyang saat berjalan, sesekali berkedip seperti baterai lemah,
  dan debu di udara terlihat di dalam sorotannya.
- Kembali ke tema fasilitas lama: `Level.City = false`.

## Update: map 2x, evakuasi helikopter, bar darah
- **Map 2x lebih luas**: file `Resources/Levels/MissionNN.txt` tetap sama, tapi saat dimuat tiap petak
  diperbesar jadi 2x2 (`Balance.MapScale`). Set ke 1 untuk ukuran lama.
- **Lebih banyak zombie**: horde jalanan 22 (+6 per misi), penyergapan x1.6, tiap `w` di peta bisa jadi 2 zombie.
  8 skin zombie tentara baru (`v3/zs_walker_10..17`, dibuat dari pose survivor Character 1 & 2 di aset v2).
- **Lebih banyak senjata**: 3 + nomor misi senjata tersebar di peta, peti 35% berisi senjata, zombie biasa
  kadang menjatuhkan senjata (tank 40%). Senjata yang jatuh selalu senjata yang belum dimiliki; kalau sudah punya semua, yang jatuh item biasa.
- **Evakuasi** (`World/Evac.cs`): saat objektif terakhir aktif, berdiri di helipad (tanda H) -> bertahan
  60 detik (`Balance.EvacHold`) dari gelombang zombie -> helikopter terbang masuk, lampu sorot, debu rotor,
  lalu mendarat -> naik ke heli -> heli lepas landas dan terbang pergi -> misi selesai.
- **Bar darah survivor** di atas kepala (hijau/kuning/merah + armor biru), bergetar dan menyisakan jejak putih saat kena hit,
  darah lebih banyak saat terluka dan menetes saat darah kritis. Bar HP kiri atas diperbesar (angka HP/MAX).
- **Ikon item**: armor = rompi biru berperisai, amunisi = kotak amunisi hijau (`v3/city/item_armor`, `item_ammo`).

## Update: lorong, survivor, Alien Induk, audio baru, kamera 3D
- **Misi 1 diperluas** (cadangan peta lama di `Tools/levels_original/`): CORRIDOR A (timur) berisi kartu akses LV1 (merah) ->
  membuka CORRIDOR B / kamp survivor (pintu merah) -> 4 survivor ikut -> kartu LV2 (biru) di ujung jalan tol -> pintu biru ke
  CORRIDOR TERAKHIR (boss) -> landasan helikopter. Karakter peta baru: `H` = survivor.
- **Objektif bernomor** di kiri atas di bawah bar HP/armor: selesai = hijau (V), aktif = kuning berkedip (>), berikutnya = abu-abu.
- **4 survivor** (`Actors/Survivor.cs`) tidak bisa mati, ikut formasi, menembak sendiri: RAKA pistol, DIMAS shotgun,
  YOGA AR, BAYU sniper (tembus 4 zombie).
- **Boss** (`Actors/Boss.cs`): mutan raksasa dengan 6 tentakel punggung (`AlienLegs`), bar boss di atas. Gambarnya dibuat `make_boss.ps1`.
  Mati -> menjatuhkan 500 peluru AR, 150 shotgun, 90 sniper, armor penuh, 20 granat, 3 kotak darah.
- **Zombie baru**: crawler (perempuan rambut panjang merangkak, cepat & rendah) dan bloater (gendut, meledak saat mati -
  melukai pemain & zombie di sekitarnya).
- **HUD amunisi** kiri bawah dirapikan + angka melayang (+30 amunisi, +3 granat, -1 granat saat lempar).
- **Evakuasi**: timer besar 60 detik di tengah atas (merah berkedip <= 10 dtk), zombie datang terus sampai naik heli.
- **Kota lebih ramai**: 30% mobil = mobil polisi dengan sirene merah/biru menyala, 1-3 tank militer hancur, asap tebal dari api.
- **Jalan**: kaki melangkah (6 frame), badan tidak bergoyang.
- **Kamera 3D miring** (`Core/CameraRig.cs`, `View`): kamera perspektif 34 derajat, karakter/zombie/boss "berdiri" (Billboard).
  Kamera 3D sekarang permanen (tombol V dihapus).
- **Audio baru** (`Tools/audio/Synth.cs` + `make_audio.ps1`, semua prosedural; asli dicadangkan di `Tools/audio_original/`):
  erangan & jeritan mati zombie, desis crawler, ledakan bloater, teriakan pemain saat digigit & saat mati, suara tembakan
  beda untuk pistol / AR / SMG / shotgun / sniper, ledakan granat lebih menggelegar, roar Alien Induk,
  musik boss (150 BPM) dan musik tegang saat menunggu helikopter (`mus_evac`).
  Generate ulang: `powershell -ExecutionPolicy Bypass -File Tools/audio/make_audio.ps1`.

## Update: latar HD, amunisi terbatas, objektif rapi
- **Latar kota HD** (`Tools/art/CityHD.cs`): aspal, trotoar + kerb, atap, dan marka jalan digambar ulang 4x lebih detail
  (kerikil, retakan, genangan, manhole besi, nat lempeng beton, parapet atap). Mobil, fasad, tank, dan props di-upscale halus
  plus relief cahaya & tekstur. Filter trilinear + mipmap (tidak kotak-kotak lagi di kamera 3D).
  Format: tiap frame 4x + gutter 8 px; `Art.IsHd()` menangani semua gambar `v3/city/`. Versi piksel lama: `Tools/city_pixel_original/`.
  Generate ulang: `make_city.ps1` lalu `make_monsters.ps1`.
- **Amunisi terbatas**: pistol tidak lagi tak terbatas - mulai 200 peluru (minimal 200 tiap awal misi, maks 400).
  Kotak amunisi lebih banyak & lebih besar (pistol +40, shotgun +14, AR +60, SMG +70, sniper +10), drop zombie lebih sering.
- **Bar darah di atas kepala dihapus** (HP cukup di HUD kiri atas).
- **Objektif** lebih kecil dan rapi: kotak status (hijau = selesai, kuning berkedip = aktif, abu = berikutnya). "Lorong" -> "Corridor".

## Update: tampilan semi-3D

Semua efek di bawah aktif di mode kamera 3D (tombol **V** untuk ganti 3D/2D).

- **Gedung 3D** (`World/CityBuilder3D.cs`, shader `Resources/Shaders/DZFacade3D.shader`, gedungnya diperbarui, lihat pembaruan terakhir):
  - Setiap blok gedung jadi mesh berisi fasad, atap, dan dinding samping (ada perspektif saat kamera bergeser).
  - Gedung menulis depth, jadi zombie atau karakter di belakang gedung ikut tertutup.
  - Gedung yang menghalangi pemain dilubangi dengan pola dither supaya pemain tetap terlihat.
  - Papan neon ikut menempel di fasad. Collider tetap pakai tilemap lama.
- **Kendaraan & props 3D** (`World/Stack3D.cs`):
  - Mobil, bus, tank, heli jatuh, kontainer, puing, tong, peti, dan barrier beton punya badan bertinggi (sprite stacking).
  - Urutan gambarnya ikut posisi Y seperti karakter.
- **Karakter & senjata HD**:
  - `Tools/art/make_chars_hd.ps1` membuat versi 4x yang halus, dengan relief cahaya, untuk hero, survivor, zombie, monster, senjata, dan item.
  - Hasilnya ada di `Resources/Art/hd/`. File asli tidak diubah; hapus folder `hd/` kalau mau kembali ke pixel art.
- **Post-processing** (`Core/PostFX.cs`): bloom, tonemapping, kontras, vignette, film grain, dan sedikit chromatic aberration.

## Update: peta, boss lebih sulit, eskalasi evakuasi

- **Peta** (`UI/MapUI.cs`):
  - Minimap di kanan atas mengikuti pemain. Tekan **M** untuk membuka peta penuh.
  - Gambar dasarnya (`UI/MapArt.cs`) dibuat dari denah level: kavling gedung, trotoar, jalan, mobil/puing, pagar, dan helipad.
  - Area yang belum dijelajahi tertutup kabut dan namanya "?". Peti, obat, peluru, dan survivor baru tampak setelah areanya terbuka.
  - Penanda: pemain (panah + arah pandang), zombie yang memburu, boss, survivor, tujuan + rute, gerbang (merah/biru bila terkunci, huruf A/B), helipad.
  - Panel kanan peta penuh: objektif, jarak, status, kartu akses, dan legenda.
- **Boss Zombie**:
  - HP 8000 (sebelumnya 3200), lebih cepat, jeda serangan lebih pendek, damage naik, dan pingsan lebih singkat.
  - Saat ganti fase, banner "BOSS ZOMBIE MEMANGGIL PASUKAN!" muncul dan jumlah pasukannya x1,6.
  - Di fase 2 dan 3, boss juga memanggil pasukan secara berkala (tiap 14 dtk, lalu 9 dtk). Atur di `Core/Balance.cs`.
- **Survive 60 second**:
  - Saat timer tersisa 40 dtk, banner "ZOMBIE SEMAKIN BANYAK!" muncul dan gelombang zombie makin rapat.
  - Saat tersisa 30 dtk sampai helikopter tiba, banner "HORDE DATANG!" muncul dan gelombang jauh lebih padat, dengan lebih banyak runner dan tank.
- **Sprite HD lebih tajam**: `make_chars_hd.ps1` sekarang memakai `HD.UpSharp`. Siluetnya tegas dan anti-alias, warnanya halus, plus shading volume (cahaya kiri-atas, rim light, AO) dan mip bias -0,6.

## Update: HD tambahan & drum minyak

- **Drum minyak** (`Tools/art/PropsHD.cs`):
  - Barel peledak sekarang drum minyak merah HD yang berdiri: ada label api, ring, karat, dan kilap cat.
  - Saat ditembak, gambarnya ganti ke versi rusak (penyok, lubang peluru, bocor, gosong).
  - Gambar: `Resources/Art/v3/city/oildrum0/1.png`.
- **Granat**: digambar ulang langsung dalam HD (frame normal dan frame lampu bip).
- **Font HD**:
  - Huruf font piksel di-upscale 8x jadi halus membulat. Bentuk dan ukuran tetap sama.
  - Logo juga dibuat HD.
- **Efek & item lama** (ledakan, muzzle flash, darah, selongsong, telegraph, debu, peti, kartu akses) sekarang punya versi HD di `Resources/Art/hd/`.
- **Kendaraan, helikopter, tank, dan props kota** dibuat ulang dengan upscaler tajam (`HD.UpSharp`). Versi sebelumnya disimpan di `Tools/city_hd_prev/`.
- Semua dibuat ulang lewat `Tools/art/make_chars_hd.ps1` dan `Tools/art/make_city.ps1`.

## Update: animasi zombie, gerbang pagar 3D, bayangan senter

- **Animasi jalan zombie** (sudah diganti zombie 3D, lihat pembaruan terakhir):
  - Semua 31 skin zombie biasa, runner, dan tank sekarang punya siklus jalan 12 frame. Kaki melangkah bergantian, badan naik-turun.
  - Dibuat otomatis dari pose tunggal: kaki dipisah lewat celah di antara kaki, lalu diayun dari pinggul.
  - Hasil: `Resources/Art/hd/v3/zs_*_walk.png`.
- **Gerbang pagar 3D** (`PropsHD.GatePanel/GatePost`, `Door.Build3D`):
  - Di mode 3D, pintu antar area jadi gerbang berdiri dengan 2 daun berengsel di tiang.
  - (Sekarang gerbang bergeser, lihat pembaruan terakhir.)
  - Jenisnya: pagar kawat (pintu biasa), gerbang baja merah (kartu LV 1), dan biru (kartu LV 2).
  - Mode 2D tetap memakai pintu geser lama.
- **Bayangan senter**:
  - Sumber senter di mode 3D sekarang di posisi badan pemain (sebelumnya ±0,9 unit di depan kaki, bisa masuk ke tembok).
  - Fasad, dinding samping, dan atap gedung 3D mengambil cahaya dari titik tanahnya sendiri (shader `DZFacade3D`, UV2).
  - Karakter memakai shader `DZSpriteStand`, jadi cahaya diambil di tanah di bawah tiap piksel. Mobil, peti, dan gerbang mengambil cahaya tepat di bawahnya.
  - Caster bayangan gedung digabung dan sedikit ditumpuk supaya tidak ada garis cahaya bocor.
  - Atap tidak ikut tersorot senter dari jalan.

## Update: animasi zombie lengkap, peti 3D, item drop jelas

- **Zombie** (sudah diganti zombie 3D, lihat pembaruan terakhir):
  - 31 skin punya 3 animasi: `_walk` (16 frame, lutut menekuk dan tangan berayun), `_idle` (20 frame, bernapas), `_attack` (8 frame, ancang-ancang lalu mencakar).
  - Skin yang kakinya rapat tidak dipotong; kaki belakang memakai salinan yang digelapkan.
  - Sprite v2 lama tidak lagi dicampur dengan skin v3.
  - Zombie yang belum melihat pemain mondar-mandir pelan di sekitar tempatnya (`Enemy.Wander`).
- **Peti perbekalan** (`Crate.Create`): kotak 3D dari sisi-sisi HD (`chest_*.png`), tutup berengsel yang terayun saat dibuka.
- **Item drop** (`Tools/art/ItemsHD.cs`, `Tools/art/make_items.ps1`, hasil `v3/city/drop_*.png`):
  - Semua item digambar ulang dan berdiri menghadap kamera, jadi granat tidak gepeng lagi (juga granat yang dilempar).
  - Gambar senjata = pasti senjata yang belum dimiliki. Peluru = selalu kotak peluru, tanpa gambar senjata di atasnya.
  - Armor sekarang rompi hijau, menggantikan ikon lembaran biru.

## Update: rangka tentara (hero & survivor) dan senjata HD

- **Rangka tentara** (`Actors/SoldierPose.cs`, `Actors/SoldierRig.cs`): hero dan 4 survivor memakai sistem yang sama.
  - Kepala, badan, kaki, lengan, dan tangan adalah bagian terpisah. Kedua tangan menggenggam senjata (IK dua ruas) dan ikut membidik.
  - Gerakan: langkah 16 frame (mundur bila menjauhi arah bidik), napas, recoil, reload dengan magasin, pompa shotgun, baut sniper, ganti senjata, lempar granat, lari dengan senjata diturunkan, tumbang.
  - Survivor melambai sebelum diselamatkan, lalu membidik, menembak, dan reload seperti hero.
  - Garis tembak = garis laras di layar (`SoldierRig.GunPivot`, `Muzzle`).
  - Menu utama memakai rangka yang sama (`SoldierRigUI`).
- **Gambar rangka** (`Tools/art/Soldier.cs`, `make_soldier.ps1 -Src <folder pack KB Games>`): dipotong dari figur sumber resolusi penuh, hasil di `Resources/Art/hd/v3/rig/`.
- **5 senjata** digambar ulang langsung HD (`Tools/art/GunsHD.cs`, `make_guns.ps1`). Ukuran di tangan diatur `GunHold.scale`.
- **Kilatan tembakan** baru (`Tools/art/Flash.cs`, `SoldierRig.Shoot`) menempel di ujung laras; selongsong peluru diperkecil.
- **Shader sprite** `DZSpriteUnlit`, `DZSpriteAdditive`, `DZSpriteFlash` ditulis ulang ke HLSL URP. Versi CG lama membuat item yang tampil bersamaan memakai gambar yang sama di Unity 6.6.

## Update: helikopter penyelamat 3D

- **Model 3D** (`World/HeliModel.cs`): badan, kabin terbuka, mesin, rotor utama & ekor, roda, tabung roket, dan penembak pintu dibangun
  sebagai mesh dari kode. Catnya dari `Tools/art/make_heli.ps1`; shader `DZHeli` (cahaya, kaca, kilat senjata) dan `DZHeliShadow` (bayangan asli).
- **Terbang** (`World/RescueHeli.cs`): jalur mulus di `Evac.cs`; badan menukik, miring, dan mendongak mengikuti percepatannya.
- **Tembakan bantuan**: heli datang 14 dtk sebelum mendarat (`ArriveTime`) dan langsung menembak dengan minigun dagu, 2 minigun pintu, dan
  salvo roket. Roketnya tidak melukai pemain. Atur kekuatannya di `Balance.HeliGunRate / HeliGunDamage / HeliRocketRadius / HeliRocketDamage`.
- **Naik**: hero dan survivor berlari ke pintu kabin, lalu kamera mengikuti heli pergi.
- **Efek HD** (`Tools/art/make_fx.ps1`): bola api, asap, dan pendar cahaya baru. Dipakai semua ledakan, termasuk granat dan tong.

## Update: mobil 3D, laser sniper, crosshair

- **Mobil 3D** (`World/CarModel.cs`, shader `DZCar`): sedan, hatchback, SUV, pickup, taksi, polisi, ambulans, bus, dan bangkai terbakar adalah
  mesh dari kode, bukan lagi gambar bertumpuk. Sebagian mogok dengan kap mesin terbuka. Ukurannya lebih besar: tapak 3x2 sel (van 4x2, bus 6x2).
- **Laser sniper** (`Actors/LaserSight.cs`): garis merah dari moncong, berhenti di zombie/benda pertama. Mati saat reload, ganti senjata, dan lari.
- **Crosshair** shotgun & SMG sekarang seukuran rifle (`Player.CrosshairSpread`); sebaran pelurunya tidak berubah.
- **Ukuran UI fullscreen** (`UI/UIRoot.cs`): HUD punya kanvas sendiri. Teks HUD ~1/2 ukuran menu (`HudScale`); peta, crosshair, dan panel
  pause/inventory ~2/3 (`PanelScale`). Banner menyesuaikan panjang teks agar selalu muat, dan hitung mundur helikopter ada di tepi atas layar.

## Update: serangan boss baru, anti-crash GPU

- **9 jurus boss** (`Actors/Boss.cs`, bahaya di arena di `Actors/BossAttacks.cs`). Jurus dipilih acak menurut jarak dan fase, dan jarang diulang berturut-turut:
  - Fase 1: pukulan tentakel, hantaman, seruduk, muntahan asam (meninggalkan genangan), tentakel yang mengejar dari tanah.
  - Fase 2: bunga tentakel ke segala arah, semburan asam menyapu, lompatan maut.
  - Fase 3: hujan asam, semburan bolak-balik, cipratan asam saat mendarat, gelombang tentakel lebih banyak.
- **Area serangan lebih besar**: pukulan 5,6, hantaman 6,2, seruduk selebar 5,1 sejauh 18 unit. Penanda di lantai sama dengan area kenanya
  (merah = hantaman, hijau = asam, ungu = tentakel). Semua angka ada di `Core/Balance.cs` (`Boss...`).
- **Gambar efek** (`Tools/art/BossFx.cs`, dijalankan `make_fx.ps1`): penanda area halus, asam, genangan, tentakel, berkas peluru.
- **Anti-crash**: Windows memakai Direct3D 11 (Direct3D 12 hanya cadangan) karena driver Intel Iris Xe pernah berhenti merespons di Direct3D 12.
  Garis peluru dan laser memakai sprite, bukan `LineRenderer`. Setelah mengganti Graphics API, Unity Editor perlu dibuka ulang.
- **Memori tidak menumpuk**: mesh dan material gedung dihapus saat ganti misi (`City3DView.OnDestroy`), sisanya dibersihkan `Game.FreeUnused`.

## Pembaruan: gerak zombie, lobi hidup, dan CONTINUE

- **Semua zombie melangkah**: zombie gendut dan merangkak digambar ulang HD dengan anggota badan terpisah
  (16 frame jalan, 20 diam, 8 serang; sekarang sudah diganti zombie 3D). Zombie jongkok dan tank memakai `Walk.Stomp`
  (kaki bergantian diangkat, badan condong, tangan berayun). Serpihan gambar yang melayang dibuang (`Walk.Clean`).
- **Lobi**: zombie memakai animasi yang sama dengan di dalam game, rupa dan jenisnya acak tiap muncul, punya bayangan,
  mencakar saat sampai di depan tentara, dan roboh / meletus saat mati. Gambarnya dimuat di latar belakang.
- **CONTINUE** selalu ada: belum ada save = pesan "BELUM ADA SAVE"; save misi 1 = ke armory; chapter 1 sudah tamat =
  "CHAPTER 2 COMING SOON". Setelah chapter 2 jadi, cukup naikkan `Balance.LastMission`.

## Pembaruan: senter di senjata, mobil detail, api mulus, lampu lalu lintas, gerbang 3D

- **Senter menempel di senjata** (`SoldierRig.Lamp/LampPoint`, `Player.UpdateTorch`):
  - Kelima senjata punya senter taktis (`GunsHD.TacLight`); posisi lensanya di `Balance.Weapons.lampPx`.
  - Sorot keluar dari lensa, lebih lebar (118 derajat) dan lebih terang. Arahnya ikut laras saat menembak, lari, dan reload.
  - Bayangan mobil dan gedung tetap memotong cahaya, termasuk kabut tipis di dalam sorotnya. Bila pemain mepet tembok,
    sumber cahayanya ditahan di luar tembok.
  - Atur terangnya di `Player.TorchPower`, `SpillPower`, dan `HazePower`.
- **Mobil** (`World/CarModel.cs`, `DZCar.shader`): bingkai jendela, lekuk bodi, celah kap & pintu, gril, lampu proyektor,
  pelek + piringan rem, spion baru. Jok, dasbor, dan setir terlihat di balik kaca. Sisi yang menghadap senter lebih terang,
  dan bangkai terbakar sekarang hangus berkarat.
- **Api & asap** (`Fire`, `DZFire.shader`, `DZSmoke.shader`): bentuk api dihitung tiap frame, jadi tidak patah-patah.
  Asap bergulung naik tertiup angin dan bawahnya menyala oranye. Api di lobby memakai shader yang sama.
- **Bayangan senter di kamera 3D** (`DZLight2D.shader`, `ShadowKit.FixPerspective`): shader lampu bawaan URP 2D menggeser bayangan
  lebih dari 1 unit di kamera miring. Game memakai salinan yang sudah dibetulkan, jadi bayangan menempel di mobil dan gedung.
- **Lampu lalu lintas** (`StreetModel.TrafficLight`, `TrafficSignal`): tiang 3D dengan lampu merah, kuning, dan hijau di dekat tiap gerbang
  dan sudut jalan. Kuningnya berkedip terus karena rusak, kadang korslet.
- **Gerbang** (`StreetModel.Leaf/Post`, `Door.Build3D`): rangka, tiang beton, engsel, dan roda berupa mesh 3D. Pagar biasa memakai
  jaring kawat; gerbang merah & biru memakai pelat baja. Di atasnya ada gulungan kawat silet dan kawat duri.

## Pembaruan: boss baru, gerbang geser, suara reload, night vision

- **Boss zombie baru** (`Tools/art/BossHD.cs`, `make_boss.ps1`, hasil `Resources/Art/hd/v3/monsters/boss_*.png`):
  - Model 3D yang dirender jadi 9 animasi: diam, jalan, lari, mengaum, ancang-ancang, cakar, angkat tangan, hantam, dan mati.
  - Tiap strip punya pasangan `_glow` untuk mata, inti infeksi di dada, dan bisul. Lapisan ini menyala dalam gelap dan makin terang tiap fase.
  - Tentakel punggung berupa pita bertekstur (`AlienLegs`). Terang senter di kulit boss dilandaikan lewat `_Knee` di `DZSpriteStand.shader`.
- **Gerbang geser** (`Door.SlidePlan`, `Level.FindSlideCells`, `StreetModel.Leaf/Rail/Post`): daun gerbang bergeser di rel di depan tembok gedung.
  Jalur gesernya dijaga kosong dari mobil, lampu, dan puing.
- **Suara reload** (`Tools/audio/Foley.cs`): suara sendiri untuk tiap senjata, mengikuti gerakan tangan. Berhenti bila senjata diganti.
  Buat ulang hanya suara ini: `make_audio.ps1 -Only reload`.
- **Night vision** (`Core/NightVision.cs`): tombol N, statusnya di kiri bawah di samping granat. Atur terangnya di `Ambient` dan `Gain`.
- **Lampu lalu lintas** (`StreetModel.TrafficLight`): kotak kuning tiga lampu di tiang lurus, dengan kotak penyeberangan dan tombolnya.

## Pembaruan: kota 3D, kamp survivor, M60 & SCAR-L, zombie 3D

- **Gedung kota 3D** (`Tools/art/CityRT.cs`, `CityKit.cs`, `CityShops.cs`, `CityRoofs.cs`, `make_buildings.ps1`, hasil `Resources/Art/hd/v3/bld/`):
  - 20 bangunan rusak: supermarket, kedai ramen, apotek, kafe, bank, laundry, arkade, toko senjata, hotel, apartemen, toko roti, burger,
    bengkel, kantor kaca, klinik, gedung terbakar, minimarket, gang, bioskop, dan tukang cukur.
  - Tiap bangunan adalah model 3D yang di-ray-trace: bayangan, cahaya lampu, kaca pecah, dan isi toko. Alpha gambarnya menyimpan kedalaman,
    jadi etalase, papan nama, dan AC bergeser sesuai sudut kamera (shader `DZFacade3D`). `*_e.png` = lampu dan neon yang menyala sendiri.
  - `World/CityBuilder3D.cs` membagi tiap deretan menjadi bangunan yang berbeda-beda, tinggi 1-3 lantai. Atapnya berisi AC, tangki air, panel surya,
    kebun, antena, dan atap runtuh. Di jalan utara-selatan ada kanopi dan papan neon yang menjorok.
  - Buat ulang semua: `powershell -ExecutionPolicy Bypass -File Tools/art/make_buildings.ps1` (sekitar 20 menit), atau satu saja: `-Only ramen`.
    Menambah toko: tulis fungsinya di `CityShops.cs`, daftarkan di `Names` dan `Make`. Lebarnya 3-8 sel.
- **Rintangan jalan 3D** (`Tools/art/CityBlocks.cs`, gambar `rin_<lebar>x<dalam>_<n>`): petak `%` di peta sekarang menjadi blokade beton, karung pasir,
  puing runtuhan, pipa gorong-gorong, peti militer, atau hesco (tembok kamp). Kedalamannya dihitung per piksel, jadi karakter di belakangnya tertutup benar.
- **Zombie 3D** (`Tools/art/ZombieSDF.cs`, `make_zombies.ps1`): semua zombie digambar ulang sebagai model 3D yang dirender per frame.
  12 walker, 6 runner, 4 tank, 2 bloater, 3 crawler, masing-masing `_walk` 16, `_idle` 16, `_attack` 8, dan `_dead` 1 frame.
  Menambah penampilan: isi `ZombieSDF.Cast`, jalankan skripnya, lalu naikkan angka di `Enemy.SkinCount`.
- **Kamp survivor** (`World/CampModel.cs`): pagar kawat berduri, gerbang, karung pasir, tiga tenda, api unggun, jemuran, dan lampu gantung.
  Pagar memakai layer 13: menahan badan, tetapi peluru dan pandangan tembus.
- **Gelombang menuju kartu LV 2** (`EscortHorde` di `CampModel.cs`): setelah survivor diselamatkan, zombie terus berdatangan sampai ruang kartu.
  Atur di `Balance.EscortBurst / EscortAlive / EscortTotal`.
- **Jalan tol** (zona pembantaian, `World/MassacreModel.cs`, ruangan `R9` di peta, di utara gudang logistik):
  - Urutannya dari timur ke barat: gerombolan zombie (`MassacreHorde`, atur di `Balance.MassacreBurst / MassacreAlive / MassacreTotal`), lalu
    ladang mayat warga sipil, 5 mobil polisi terbakar, dan bangkai helikopter, lalu kawat silet dan karung pasir, lalu pos militer.
  - Pos militer berisi 3 truk suplai, 4 tenda, api unggun, peti suplai, peti senjata M60, dan kartu akses LV 2.
  - Bangkai helikopter memakai mesh dan cat helikopter penyelamat (`HeliModel.Body`), dipotong ekornya dan dibakar lewat `_Burn` di shader `DZHeli`.
    Mobil polisinya dari `CarModel.CreateWreck`.
  - Mayat warga = `korban_0..7.png`, dibuat ulang dengan `make_zombies.ps1 -Only korban`.
  - Posisi semua benda ada di tabel paling atas `MassacreModel.cs`, dalam petak dari sudut barat daya ruangan.
  - Kedua ujungnya terputus (`World/RoadEnds.cs`): jalan berlanjut sampai tepi peta, tetapi aspalnya runtuh. Petaknya `~`, tidak bisa diinjak.
- **Latar lobby 3D** (`UI/MenuWorld.cs`): menu utama, pilih chapter, kredit & pengaturan memakai peta Chapter 1 asli
  (jalan tol, gedung) di belakang menu: tentara bersenter menahan gerombolan zombie dari kanan, mobil polisi dengan sirene
  merah-biru, bangkai mobil & van terbakar, helikopter (`RescueHeli`) berputar dengan lampu sorot, zombie berkeliaran di
  latar belakang, kamera bergerak pelan. Saat game baru dibuka `Game.run` masih kosong, jadi dipinjamkan `RunState` kosong
  selama peta dibangun (Player butuh data run). Pemain & musuh misi dimatikan; selama latar ini ada `Time.timeScale` = 1 supaya api & darah bergerak.
  Dibuang oleh `Game.ClearWorld` (CONTINUE / Armory) dan saat cutscene NEW GAME dimulai. Kalau gagal dibangun, menu kembali
  memakai lukisan `menu_night` + tentara 2D yang lama.
- **Cutscene pembuka Chapter 1** (`UI/IntroCutscene.cs`, `UI/CutsceneKit.cs`): diputar saat NEW GAME -> MAIN, sebelum persiapan misi, 35 detik.
  Dimainkan di dunia game 3D: peta kota Chapter 1 yang asli dibangun (`Level.Build(1)`), tokoh misi disembunyikan, lalu kamera sinematik
  (sudut, tinggi, guling, guncangan) bergerak di atasnya. Set lab dibangun di luar peta (x = -80).
  Alur: kota malam + "SHENZHEN, CHINA / 27 OKTOBER 2012" -> lab RS Huaxin, subjek uji kejang lalu memecahkan tabung -> pemain (kemeja putih,
  dasi hitam) kabur ke mobil di jalan tol dikejar runner -> mobil melindas dua zombie lalu menghantam barikade bangkai mobil -> terpojok,
  pisau lipat dari saku -> gerombolan menerjang -> hening, DEADZONE / CHAPTER 1.
  - Pemeran: `CutHero` (rangka pemain `SoldierLook.Exec`, senjata disembunyikan, pisau di `GunMount`), `CutZombie` (strip zombie v3 asli),
    `CutShards` (pecahan kaca). Detik tiap kejadian ada di atas `IntroCutscene.cs` (`Lab`, `Burst`, `Run`, `Crash`, `Knife`, `Lunge`, ...).
  - Musik `Audio/mus_intro.wav` digubah tepat pada detik-detik itu (`Tools/audio/IntroScore.cs`, buat ulang: `make_audio.ps1 -Only intro`).
    Kalau detik adegan diubah, samakan `WarpTo` di `IntroScore.cs` (partitur diregangkan per bagian), lalu buat ulang.
  - Tanpa kilatan layar putih & asap ledakan (asap naik ke kamera rendah dan menutupi layar). Judul akhir: layar hitam, DEADZONE merah
    dibanting masuk, darahnya menetes pelan, pendar merah berdenyut, CHAPTER 1 di bawahnya.
  - Gambar: `Tools/art/make_cutscene.ps1` (`CutKit.cs`, `CutProps.cs`): `-only rig` mewarnai ulang `hero_*` jadi `exec_*` & `hand_exec_*`;
    `-only props` membuat set lab, pisau, teks pembuka & judul di `Art/cut`.
  - Narasi singkat diketik di bawah layar tiap babak (`Lines` di `IntroCutscene.cs`).
  - Tekan Spasi/Enter/Esc/klik dua kali untuk melewati.
- **Jalan di belakang titik awal** (`World/StartRoad.cs`): jalan tembus ke barat sampai keluar peta (petak `=`, tidak bisa diinjak), dengan barikade
  yang baru diterobos dan SUV tempur berbumper duri yang masih menyala. Jalan yang keluar peta (`=` dan `~`) diteruskan di margin gedung (`CityBuilder.Ext`).
- **Pintu kemunculan zombie** (`World/SpawnDoors.cs`): semua zombie gelombang (jalan menuju kartu, jalan tol, penyergapan, evakuasi, panggilan boss) keluar
  dari pintu bangunan di kiri-kanan jalan. Pintunya berayun, lampunya berkedip merah, dan pintu di balik gerbang terkunci tidak dipakai.
  Zombie yang tidur di jalan sejak awal tetap ada. Lubang ventilasi hanya cadangan.
- **Lapangan helipad** (`World/HeliField.cs`, shader `DZGrass`, ruangan `R6`): rumput 3D bergoyang tertiup angin, menyibak saat diinjak, dan rebah
  tersapu baling-baling helikopter. Ada semak, bunga, batu, kantong angin, kunang-kunang, dan daun kering.
  Gambar rumput, lubang jalan, dan pintu dibuat `Tools/art/make_outdoor.ps1` (`Outdoor.cs`).
- **Tulisan area** (`HUD.Area`): CORRIDOR A, CORRIDOR B, dan AREA HELIPAD muncul besar setelah melewati gerbangnya. Kalau berbarengan dengan WARNING, tampil sesudahnya.
- **Tanda bahaya penyergapan** (`HUD.Warning`): segitiga merah berlogo tengkorak, dibuat `Tools/art/make_warning.ps1`. Pergi lebih dari 20 petak dari
  ruangannya menghentikan sisa gelombang.
- **Jumlah zombie** (`Balance.cs`): `HordeBase` = zombie di jalan (sekitar titik awal tetap sepi), `AmbushMul` dan `alive` di meta = penyergapan,
  `ReturnHorde` = zombie yang mengisi lagi jalan yang sudah dilewati setelah Commander Gazz ikut, `TollRush*` = serbuan dari jalan tol pada saat yang sama (`Level.Repopulate`).
  `EnemyCap` hanya menghitung zombie yang sedang memburu pemain, bukan yang tidur.
- **Panah petunjuk** (`GuidePath`): mencari jalan nyata ke tujuan lalu menunjuk gerbang berikutnya, menghindari gerbang yang kartunya belum dipunya.
- **Objektif** (`Mission01_meta.json`): `objectives` = urutan di dalam game (tipe `room` selesai begitu pemain masuk ruangannya), `goals` = ringkasan di
  layar briefing. Boss sengaja tidak disebut. `mark` pada ruangan = huruf besar (A/B) di gerbang yang menuju ke sana.
- **Commander Gazz** (karakter `J` di peta, `Survivor.Sergeant`): prajurit M60 yang menembaki zombie dari balik karung pasir lalu ikut saat dihampiri.
  Gambarnya `rig/surv_4_*.png`, dibuat `Tools/art/make_rambo.ps1`.
- **Senjata baru**: M60 (tombol 6, 100 peluru, menembus 2 zombie) dan SCAR-L (tombol 7) sebelum kamp. M60 hanya ada di ujung jalan tol,
  tidak keluar dari peti, zombie, atau item acak. Damage sniper naik menjadi 150.
- **Tampak belakang** hero dan survivor (`rig/*_torsob.png`, `*_headb.png`): kepala dan badan terlihat dari belakang saat membidik ke atas.

## Pembaruan: nama area, suara warning & zombie, reload baru, serbuan lebih brutal
- **Nama area Mission 1** (`Resources/Levels/Mission01_meta.json`): POS JAGA -> PERBATASAN KOTA, RUANG KEAMANAN -> JALAN UTAMA.
- **Suara WARNING**: `HUD.Warning()` sendiri yang membunyikan sirene `sfx_ambush_alarm`, jadi semua tanda bahaya (ambush,
  serbuan jalan tol, kamp, evakuasi) pasti bersuara.
- **Suara mati zombie per jenis** (`Tools/audio/Deaths.cs`, `make_audio.ps1 -Only deaths`): walker `sfx_enemy_death_1..3`,
  runner `sfx_runner_death_1..2` (jeritan tinggi yang tercekik), tank `sfx_tank_death` (raungan turun + roboh berat),
  bloater `sfx_bloater_death` (gelegak perut), crawler `sfx_crawler_death`. Dipilih di `Enemy.DeathSfx`.
- **Suara reload** (`Tools/audio/Foley.cs`): gaya shooter kompetitif, klik pelepas tajam, magasin masuk "chunk" berat,
  baut menutup keras, kain dikurangi, ruang lebih kering.
- **Titik kuning survivor/Commander** (`Survivor.MarkPose`): di tampilan 3D melayang di atas kepala (dulu tergeletak di
  belakang badan dan tertutup karung pasir). Hilang begitu direkrut.
- **Serbuan setelah Commander Gazz ikut** (`Level.TollRush`, `Balance.TollRush*`): 160 zombie (dulu 120), lebih banyak runner,
  semua kalap `TollRushFrenzy` x1,25 lebih cepat (`Enemy.Frenzy`), raungan tiap 40 zombie.
- **Evakuasi**: gelombang saat menunggu helikopter sedikit lebih rapat & banyak (`Evac.Waves`).
- **Tangan tokoh cutscene** (`SoldierPose.Empty`, aktif lewat `SoldierRig.HideGun`): lengan menggantung dan berayun saat
  lari; saat pisau keluar, tangan dekat memegang pisau rendah di depan dan tangan jauh melindungi dada.

## Pembaruan: poles HD (hilangkan kesan piksel)
- **Font HUD & menu halus** (`Tools/art/make_font_hd.ps1` -> `Resources/Art/hd/font.png`): huruf kotak 5x7 diganti
  Bahnschrift SemiBold Condensed yang dirender halus. Tata letak sama persis (lebar huruf tetap dari `FontData.Widths`),
  jadi `PixelText` tidak berubah.
- **Filter tekstur** (`Art.Strip/Image`): hanya pixel art lama setinggi <= 64 px yang memakai filter Point. Efek besar
  non-HD (asap, ledakan, asam, tentakel boss, heli) kini halus, dulu tepinya bergerigi.
- **Darah & asam realistis** (`Tools/art/make_gore.ps1`): genangan, bercak, semburan tembakan, isi perut bloater dan cipratan
  asam (`v3/monsters/acid_0..2`) digambar per piksel: tetesan memanjang, kabut percikan, tepi kering, kilap basah.
  Bloater meledak kini meninggalkan genangan hijau + cipratan asam (`Enemy.BloaterBurst`).
- **Gradasi sinematik** (`Core/PostFX.cs`): split toning (bayangan biru-kehijauan, terang hangat), bayangan lebih pekat,
  white balance sedikit dingin, bloom kualitas tinggi, butir film lebih halus; color grading HDR (`Settings/UniversalRP.asset`).
- **Anti-aliasing SMAA High** di kamera + anisotropic filtering: tepi model 3D & tanah miring tidak bergerigi.
- **Mobil, truk militer & bangkai** (`Shaders/DZCar.shader`): penyok halus/kulit jeruk pada cat, permukaan bangkai lebih
  kasar, titik kilap lapisan bening.
- Karakter, zombie, Commander dan boss tetap sprite 2D HD (bukan model 3D); model 3D asli butuh aset 3D dari luar.

## Pembaruan: animasi lebih hidup
- **Tangan tokoh cutscene saat lari** (`SoldierPose.RunArms/FK`): lengan digerakkan dari bahu (bukan IK ke titik tangan),
  berayun maju-mundur berlawanan, siku menekuk sampai ~95 derajat saat lari, lengan bawah selalu ke depan. Pose pisau tetap IK.
- **Lobby**: logo DEADZONE (lebar 152) dan tombol NEW GAME / CONTINUE / dst. (tinggi 13, teks skala 1) diperbesar.
- **Zombie jalan/lari** (`Enemy` bagian visual): condong sebanding laju, hentakan maju tiap langkah, terhuyung acak per zombie
  (`gaitSeed`), badan sedikit memendek saat kaki menapak, berdiri goyah saat diam, dan perpindahan pose (jalan -> ancang-ancang
  -> serang) dihaluskan (`tiltS`).
- **Boss** (`Boss.Weight`): tiap kaki menapak tanah bergetar, debu mengepul, suara hentakan berat, badan menahan bobot; bernapas saat diam.
- **Helikopter** (`RescueHeli.Fly`): saat roda menyentuh tanah badan menekan peredam lalu memantul pelan, kamera sedikit bergetar.
- **Commander & rekrutmen** (`Survivor`): Commander yang belum direkrut menoleh dan melambai memanggil pemain bila tidak ada
  zombie untuk ditembak; begitu bergabung (Commander maupun 4 survivor) mereka menoleh & melambai sebentar baru ikut bertempur.

## Pembaruan: animasi zombie mati
- **Penyebab "muter-muter"**: condong/roboh diputar pada sumbu z, padahal di kamera 3D sumbu z tanah = sumbu tegak, jadi
  badan berputar seperti gasing. Sekarang diputar di bidang gambar lewat `Billboard.roll` + `Billboard.lay`
  (0 = berdiri, 1 = rebah rata di tanah; `Billboard.Pose`). Squash badan dipindah ke `sr.transform.localScale`.
- **Zombie in-game** (`Enemy.Die/LateUpdate/FallImpact/Slide`): 3 gaya acak - terjengkang ke belakang, tersungkur ke depan
  (runner yang sedang lari biasanya ini), atau lutut lemas lalu ambruk ke samping. Urutannya tersentak kena peluru -> lutut
  lemas -> jatuh makin cepat sambil rebah -> menghantam tanah (debu, genangan darah di bawah kepala, `sfx_body_fall_1..3`,
  tank menggetarkan kamera) -> memantul kecil -> jadi mayat. Badan terseret sisa dorongan peluru / laju lari, berhenti di tembok.
- **Zombie lobby & cutscene** (`CutZombie.Kill/Fling`): yang ditembak di lobby roboh dengan urutan yang sama (dulu terlempar
  sambil berputar); yang ditabrak mobil di cutscene terguling setengah putaran di udara lalu terkapar dan terseret.
- **Boss** (`Boss.DeathFx/SlowMo`): gerak lambat 0,9 dtk, terhuyung & kejang, inti infeksi meledup (kilat hijau, isi perut),
  lutut patah lalu ambruk cepat ke depan; saat menghantam tanah gempa, debu mengepul, genangan darah, badan memantul sekali.
- Suara baru `sfx_body_fall_1..3` dari `Tools/audio/Deaths.cs` (`BodyFall`), dibuat lewat `make_audio.ps1 -Only deaths`.

## Pembaruan: serbuan nonstop, menara senapan mesin, panggilan boss
- **Serbuan setelah Commander bergabung** (`Level.TollRush`): tidak ada batas jumlah lagi - zombie terus keluar selama pemain
  masih di jalan tol. Tiap 22 dtk gelombang besar (`TollRushWave` 28 zombie sekaligus, raungan tank, layar bergetar), batas
  zombie hidup naik dari 64 ke hampir `EnemyCap` (kini 84) dalam 90 dtk, zombie makin kalap dan jeda keluar makin pendek.
- **Menara senapan mesin** (`World/GunTower.cs`): dua menara kayu (tangga, lantai papan, dinding karung pasir, atap seng,
  lampu suar merah) mengapit gerbang pos militer di (u, v) 40,6/5,9 dan 40,4/16,4. Senapan mesin berat berpelindung baja
  dan lampu sorot berputar membidik; diam menyapu pelan sampai Commander bergabung (`GunTower.Arm`), lalu menembak zombie
  di depan menara (jarak 25) dengan berondongan pendek: pelacak dari moncong, kilat, asap, selongsong jatuh, suara M60,
  peluru tembus 2 zombie.
- **Boss memanggil lebih banyak**: ganti fase x2,1 (dulu x1,6), panggilan berkala tiap 12/8 dtk (dulu 14/9) sebanyak 5/8
  zombie (dulu 3/5) + crawler di fase 3, batas zombie hidup 40 (dulu 30).

## Pembaruan: musik cutscene, boss & bertahan
- Dibuat ulang lewat `powershell -ExecutionPolicy Bypass -File Tools/audio/make_audio.ps1 -Only music`.
- **Cutscene** (`IntroScore.cs`): lapisan ketegangan baru di atas partitur lama - denyut senar & detak jantung di kota,
  ostinato semitone yang memburu di lab, senar 16-an + tom + nada Shepard (terasa naik tanpa henti) saat kabur & mengebut,
  detak jantung & jam yang makin cepat + logam menjerit saat terpojok, ostinato & tom sebelum menerjang.
- **Boss** (`BattleScore.cs`, `BossTheme` -> `mus_boss`): 160 BPM D minor, 48 dtk loop. Intro taiko & paduan suara, riff
  gitar distorsi gallop + senar 16-an, motif D-F-E-A (motif cutscene) di kuningan & paduan suara, puncak double kick.
- **Bertahan menunggu helikopter** (`SurviveTheme` -> `mus_evac`): 128 BPM E minor, 32 bar = 60 dtk (pas SURVIVE 60).
  Jam berdetak & denyut bass -> drum penuh & stab kuningan -> melodi kuningan heroik -> puncak paling rapat + sirene.
- Instrumen baru: senar spiccato, gitar power chord, tom, crash, nada Shepard, logam menjerit, kuningan, sidechain pump,
  mastering dengan kompresor (`Master`). `BossMusic`/`EvacMusic` lama di `Synth.cs` tidak dipakai lagi.

## Pembaruan: menu Settings bertab
- `UIRoot.ShowSettings` kini punya tab **AUDIO** (master, musik, SFX), **GRAFIS**, dan **LAINNYA** (fullscreen,
  screen shake, tampilkan FPS).
- **GRAFIS**: batas FPS 30/60/90/120/144/240/MAX (memilih batas FPS mematikan VSync; saat VSync ON tertulis MONITOR),
  VSync, resolusi 3D 50-100% (`renderScale` URP; nilai aset dikembalikan saat keluar Play/game), anti-aliasing
  OFF/FXAA/SMAA, kecerahan (post exposure), bloom, efek film (grain + chromatic aberration).
- Disimpan di PlayerPrefs (`Settings` di `RunState.cs`), diterapkan oleh `PostFX.Apply` setiap kali berubah.
  `FpsCounter` (di `PostFX.cs`) menampilkan FPS di pojok kanan atas.
- Default sama seperti sebelumnya: VSync ON, SMAA, resolusi 100%, bloom & efek film ON.

## Pembaruan: Commander di garis kuning & serbuan kiamat
- **Commander Gazz** (`CampModel.GatePost`): berjaga di tengah gerbang pos, sedikit maju ke arah jalan tol
  (tanpa turret: tempat itu khusus untuk Commander).
- **Serbuan pembuka**: 1 dtk setelah Commander bergabung, 70 zombie kalap (banyak runner, beberapa tank) langsung muncul di
  jalan tol tepat di depan gerbang dan menerjang masuk camp (`TollRushOpening`), plus 70 zombie dari pintu bangunan.
- **Serbuan kiamat** setelah Commander bergabung (`Level.TollRush`, `RoadHorde`): selain dari pintu bangunan, tiap 15 dtk
  gelombang 55 zombie + gerombolan 30-40 zombie membanjir dari ujung timur jalan tol; tank tiap 10 zombie; semua kalap x1,45.
  Batas zombie aktif (`EnemyCap`) kini 112, batas zombie di jalan tol naik dari 90. Selama serbuan (`Level.Apocalypse`)
  zombie tidak menjatuhkan barang dan pesan "xx KILL! MANTAP" tidak muncul (bonusnya tetap masuk) supaya tidak lag.
- **Pertahanan jebol** (`CampModel.Breach`, `Topple` di `GunTower.cs`): mulai detik 9, tiap 13 dtk satu segmen karung pasir
  + kawat silet roboh terdorong ke dalam pos (collider mati, petak peta jalur dibuka) sampai keempatnya jebol dan zombie
  menerobos dari segala arah, bukan cuma lewat gerbang. Ada WARNING, getaran, dan suara hantaman.
- **Komandan pos yang gugur**: mayat tentara berseragam loreng gurun (`korban_8.png`, spec "komandan gugur" di
  `Tools/art/ZombieSDF.cs`, `make_zombies.ps1 -Only korban -Index 8`) tergeletak di genangan darah di samping kartu akses
  LV 2 di dalam pos militer, seolah kartu itu terlepas dari tangannya.
- **Kartu akses LV 1** (`Level.Feast`): polisi pemilik kartu (`korban_9.png`, spec "polisi dimakan") tergeletak 2,4 unit dari
  kartu, dikerumuni 4 zombie yang jongkok mengunyah dari sisi yang jauh dari kartu (`Enemy.Feed`: frame ancang-ancang
  bolak-balik, cipratan darah + suara saat pemain dekat). Mereka bangun menyerang saat melihat/mendengar pemain. Ada genangan,
  cipratan, dan tetesan darah menuju kartu.
- Komandan gugur di kartu LV 2 kini juga punya darah menghitam di bawah badan, jejak seretan darah, cipratan, dan tetesan.
- **Peringatan kiamat** (`HUD.Doom`, dipanggil `Level.TollRush` 1 dtk setelah Commander bergabung): kilat putih, layar merah
  berkedip seperti lampu alarm, tengkorak kepala zombie (`doom_skull.png`, `Tools/art/make_doom.ps1`) menghantam layar lalu
  berdenyut & bergetar dengan bayangan merah glitch, tulisan WARNING raksasa yang tersentak-sentak, dan teks
  "GEROMBOLAN ZOMBIE MENYERBU CAMP!". Suaranya `sfx_doom_warning` (`Tools/audio/Doom.cs`, `make_audio.ps1 -Only doom`):
  desis membengkak, dentuman BRAAAM kuningan rendah, sirene serangan udara dua nada sumbang, paduan suara erangan zombie,
  detak jantung yang makin cepat, dan raungan tank.
- **M60 berkilau merah** (`Pickup.Heavy3` di `Props.cs`): sebelum diambil, M60 punya cahaya merah terang berdenyut di tanah,
  aura merah besar, lampu merah, pilar cahaya tipis ke atas, kilatan merah yang menyapu badan senjata tiap ~2 dtk, dan
  bintik kilau yang berkelip, supaya terasa sebagai senjata berat.
- **Gudang senjata hiasan** di sekitar M60 (`World/ArmoryModel.cs`, model 3D dari kotak & tabung, tidak bisa diambil):
  rak kayu berisi AKM, SCAR & sniper yang bersandar, peti AKM terbuka berisi dua AKM di atas jerami, tumpukan peti hijau
  bertuliskan SCAR / AKM / SNIPER dengan SCAR di atasnya, sniper berkaki dua di atas peti dengan peluru berdiri, dan satu
  AKM tergeletak di tanah. Semuanya padat (collider + petak peta jalur terkunci).
- **Uang pakai logo dollar**: font HD kini punya huruf `$` (`FontData.Chars`, `make_font_hd.ps1`; huruf lain tidak berubah).
  HUD menampilkan `$18154` (dulu `CREDITS 18154`), toast `+$10`, toko `$harga` / `BELI  $harga`, layar hasil "UANG DARI KILL".
- **Lewati cutscene pembuka**: kini TAHAN SPASI ~1,2 dtk (bar emas di pojok kanan bawah terisi; lepas = bar turun lagi).
  Petunjuk "TAHAN SPASI UNTUK MELEWATI" tampil 4 dtk di awal dan muncul lagi bila menekan tombol apa pun.
- **Warning tidak dobel**: selama peringatan kiamat (+2 dtk) `HUD.Warning` diabaikan, dan pagar yang jebol tidak lagi
  memunculkan WARNING kedua (cukup toast "ZOMBIE MENEROBOS PAGAR KAWAT!").
- **Gerbang geser kamp survivor** (`CampSlideGate` di `CampModel.cs`): dua daun pagar di atas rel baja, tertutup saat sepi,
  menggeser terbuka ke balik panel pagar (~1,6 dtk) saat pemain/survivor mendekat, lalu menutup lagi; motor gerbang dengan
  lampu putar kuning berkedip dan bunyi `sfx_gate_slide` selama bergerak.
- **Papan AREA MILITER**: papan kayu bertiang (gaya papan KAMP SURVIVOR, `CampModel.Sign(top, bottom)`) di luar gerbang pos
  militer Commander. Di lobby disembunyikan karena berada di jalur zombie.
- Toast "GELOMBANG ZOMBIE BERIKUTNYA..." dihapus (gelombangnya tetap datang, hanya tanpa tulisan).
- **Tanggul karung pasir di depan Commander** (`CampModel.GateCover` di `GunTower.cs`): satu tanggul pendek setinggi dada
  (~1,5 unit) tepat di depan Commander + karung merosot di kakinya; celah kiri & kanan (~1,1-1,4 unit) tetap jalan masuk camp.
- **HUD lebih bersih**: pesan "xx KILL! MANTAP +$25" dihapus (bonusnya tetap masuk; kill & uang sudah tampil di kanan atas),
  banner kartu kini cukup "KARTU AKSES LV 1" / "KARTU AKSES LV 2".
- **Serbuan kiamat lebih brutal**: pembuka 100 zombie + 90 dari pintu bangunan, gelombang 80 zombie tiap 12 dtk, banjir jalan
  tol 45-55, batas zombie di jalan tol 110 naik ke `TollRushCap` 140 (khusus serbuan ini; di luar itu tetap `EnemyCap` 112), kalap x1,5.
- **Senter tidak dobel**: senter kecil Commander Gazz padam perlahan saat ia ikut pemain dan berada < 9 unit darinya
  (sorotnya bertumpuk dengan senter pemain); menyala lagi saat menjauh / berjaga di pos.
- **Karung pasir di tengah gerbang geser kamp survivor**: celah tengah yang tidak tertutup daun gerbang (2 unit) diisi tanggul
  karung pasir + karung tambahan di depannya; jalan masuk tetap di kiri & kanan saat gerbang terbuka.
- **Serbuan pembuka lebih liar**: 130 zombie, 85% runner, kalap x1,85 (`TollRushOpeningFrenzy`), muncul 9+ unit dari pemain
  di jalan tol tepat di depan pos dan langsung berlari menyerbu Commander.
- Toast pagar jebol kini "ZOMBIE MENEROBOS PAGAR KAWAT PERTAHANAN!".
- **Persediaan pos militer** (`Level.CampStock`): 6 kotak peluru M60 RAMBO (isi 100 per ambil,
  `Balance.CampM60Ammo`; hanya bisa diambil setelah M60 dimiliki, `Pickup.ownedOnly`) di depan dua truk militer, 6 medkit (depan truk selatan &
  dekat api unggun), 3 armor, dan 2 peti tambahan yang bisa dihancurkan. Petak yang terhalang dilewati otomatis.
- **Turret MG di depan gerbang pos militer** (`GunTower.cs`, `Turret` (48,6; 12), `preRecruit`): senapan mesin berat di atas
  tripod dalam karung pasir berbentuk U, di depan tanggul Commander (celah ~1,6 unit di kiri-kanannya). Menembaki zombie yang
  menyerbu SEBELUM Commander direkrut; begitu Commander bergabung turret ini berhenti menembak (hanya menyapu pelan),
  sementara dua menara MG justru mulai menembak.
- **Commander memegang turret MG** (`Survivor.manning`, `GunTower.Manned`): Commander Gazz kini berdiri tepat di belakang
  pegangan turret MG di depan gerbang (di dalam karung pasir U; collider turret dipecah jadi dinding depan & samping supaya
  bagian dalamnya kosong), membidik searah laras dan melambai ke pemain bila MG tidak punya sasaran. Turret hanya menembak
  selama Commander memegangnya; setelah Commander direkrut & ikut pemain, MG diam di arah terakhir (tidak menembak, tidak
  menyapu, lampu sorot mati). Tanggul karung pasir lama di belakangnya (`GateCover`) dihapus karena kini Commander berlindung
  di balik karung pasir turret.
- Deskripsi shotgun di armory/toko: "8 AMMO" (sebelumnya "8 PELLET").
- **Serbuan pembuka lebih masif**: 190 zombie dalam dua gelombang beruntun (depan gerbang lalu sedikit lebih jauh, 2,2 dtk),
  batas zombie aktif sementara 190 (`TollRushOpeningCap`) selama 25 dtk pertama; banjir dari ujung timur ditunda 8 dtk
  supaya serbuan pembuka yang paling dulu menghantam pos Commander.
- **Kota hancur** (`World/CityRuins.cs`, dipanggil di akhir `CityBuilder.Build3D`): sebagian gedung terbakar di atapnya
  (maks. 11 api besar, berjarak >= 10 unit) dengan asap tebal & jelaga hitam di fasad; sebagian lain lantai atasnya runtuh
  (rangka kolom beton hangus, pelat menggantung miring, besi beton mencuat, kadang berasap tipis) menggantikan benda atap;
  gundukan puing & pecahan dinding beton di trotoar kaki fasad (tidak di dekat pintu). Semua TANPA collider sehingga jalan
  utama & trotoar tetap bisa dilewati. Model mesh disembunyikan di tampilan 2D (`Only3D`).
- **Judul seram JALAN TOL** (`HUD.TollTitle`, khusus saat pertama masuk jalan tol, menggantikan banner "AREA JALAN TOL"):
  tulisan "JALAN TOL" merah darah besar yang menghantam lalu bergetar & berdenyut, bayangan hitam, tiga cipratan darah di
  belakangnya, 11 tetes darah yang mengalir turun dari huruf, dan subjudul "TIDAK ADA YANG KELUAR HIDUP-HIDUP" yang berkedip;
  disertai suara cipratan + jeritan runner. Tidak tampil bersamaan dengan peringatan kiamat.
- **Chat radio saat menunggu helikopter** (`Evac.Chatter`, `HUD.Radio`): selama 60 detik di helipad muncul obrolan radio
  ALPHA 1 (hijau) & BASE (kuning) di kiri layar, misalnya "BASE, INI ALPHA 1. ON COMING KE HELIPAD, ETA 60 DETIK." Tiap pesan
  diawali semburan statis (huruf acak bergetar), diketik huruf per huruf dengan kursor & lampu TX berkedip, lalu memudar
  (maks. 3 pesan). Suara: `sfx_radio_in` (klik PTT + kssh + bip roger) tiap pesan, dan latar `amb_radio_chatter` (desis
  statis + obrolan radio jauh tanpa kata, 17,8 dtk berulang) selama menunggu sampai naik heli; ikut jeda saat game dijeda.
  Dibuat oleh `Tools/audio/Radio.cs` (`make_audio.ps1 -Only radio`).

## Mode 3D (karakter, zombie, senjata, fasad gedung)
Semua model dibuat dari kode (tanpa aset unduhan) dan diterangi lampu 2D + senter lewat shader mobil `DZCar`.
Logika game (fisika 2D, AI, peluru, misi) tidak berubah; hanya tampilannya. Game selalu 3D: toggle
KARAKTER 3D dan tombol V (kamera 2D) sudah dihapus (`View.Tilted` selalu true).
- **Karakter bersendi** (`Actors/Body3D.cs`): panggul, badan, kepala, lengan atas/bawah, tangan, paha, betis, sepatu
  dari potongan mesh. `Body3DKit.Soldier` (pemain: rompi taktis & janggut; Commander Gazz: bandana merah, lengan
  telanjang, rompi amunisi; survivor: helm / topi / kacamata) dan `Body3DKit.Zombie` (6 variasi per jenis: kulit pucat
  kehijauan, baju robek & noda darah, mulut menganga; tank besar membungkuk, bloater perut buncit berbisul, crawler
  kadang tanpa kaki).
- **Tentara** (`Actors/Soldier3D.cs`, digerakkan `SoldierMotion` yang sama): badan menghadap titik bidik, kaki mengikuti
  arah jalan (menyamping/mundur), IK dua ruas kedua tangan menggenggam senjata, recoil, reload (tangan kiri ke magasin
  & kantong), ganti senjata, lempar granat, melambai, roboh telentang. Moncong / lensa senter / pivot laras diambil
  dari senjata 3D (`Muzzle`, `LampPoint`, `GunPivot`), kilatan & lensa ditempel di laras 3D.
- **Zombie** (`Actors/Zombie3D.cs`): walker terhuyung dengan tangan menjulur & menyeret kaki, runner berlari kalap,
  tank berat, bloater berayun, crawler merayap tengkurap; ancang-ancang & cakaran, makan mayat sambil berlutut,
  tersentak saat tertembak, muncul dari tanah, roboh (telentang / tersungkur / lutut lemas ke samping), lalu dibekukan
  jadi mayat 3D satu mesh (`Corpse3D`, maks. 160).
- **Senjata 3D** (`Actors/Gun3D.cs`): pistol, shotgun pompa kayu, rifle + red dot, SMG, sniper + teropong & bipod,
  M60 + kotak amunisi & sabuk peluru, SCAR tan; semuanya dengan senter di laras. Pickup senjata di tanah berputar
  melayang (`GunSpin3D`).
- **Fasad 3D** (`World/CityFacade3D.cs`): lantai atas toko berlantai >= 2 kini geometri sungguhan (lantai dasar tetap
  gambar toko asli, dipotong di `GroundCut` 2 unit): dinding bertebal & pilaster, jendela menjorok dengan kusen, ambang,
  lintel, gorden, kaca pecah / ditutup papan / menyala hangat, balkon beton berpagar besi dengan pot / jemuran, AC,
  talang air, list lantai, cornice & parapet, papan nama vertikal neon (HOTEL, BANK, BIOSKOP, ...). Satu mesh dengan
  `CarModel.HoleMat` (keyword `DZ_HOLE` di DZCar: lubang tembus pandang di depan pemain seperti fasad lama).
- **Boss mutan 3D** (`Actors/Boss3D.cs`, `Body3DKit.Mutant`): badan bersendi diperbesar 2,5x, kulit ungu kelabu, inti
  infeksi hijau menyala di dada, mata oranye, duri tulang di punggung & kepala, cakar panjang, bisul asam bercahaya.
  Pose diambil dari klip sprite yang tetap berjalan tersembunyi (waktu serangan tidak berubah): jalan berat, mengaum,
  ancang-ancang & pukulan, angkat dua tangan lalu menghantam tanah, menyeruduk, melompat, kejang lalu ambruk & memantul.
  Tentakel (AlienLegs) & mulut (ludah asam) menempel di badan 3D.
- **Barang 3D** (`World/Items3D.cs`): medkit, tas medis besar, rompi armor (+ helm untuk ARMOR MAX), kotak peluru,
  peti amunisi per senjata (shotgun/sniper/M60 dengan sabuk peluru), granat & peti granat, kartu akses merah/biru,
  tumpukan uang. Barang kecil melayang berputar, peti besar diam menghadap kamera. Granat yang dilempar berputar 3D.
- **Tong minyak 3D** (rusuk, label bahaya; penyok & bocor setelah ditembak), **ventilasi lantai 3D**, dan
  **daun pintu baja 3D** di pintu toko tempat zombie keluar.
- **Mayat hiasan jalan tol** (`Corpse3DProp`): warga sipil, zombie, dan tentara tewas di dekat kartu akses kini badan 3D
  dengan pose acak (tidak ikut batas 160 mayat).
- Mobil, bus, helikopter, truk, kamp militer, turret, gerbang & reruntuhan sudah model 3D sebelumnya.
- Masih gambar: tokoh intro cutscene & lobby menu, pintu baja di dinding samping gedung, efek (api, asap, darah).
- **Penampilan 3D = gambar lama**: zombie 3D memakai daftar yang sama dengan render sprite-nya (`ZombieSDF.Cast`:
  12 walker, 6 runner, 4 tank, 2 bloater, 3 crawler; nomor skin sprite dipakai juga untuk modelnya) - baju (kaos, jas,
  gaun, kemeja kotak, rompi proyek, jas dokter, rompi polisi, hoodie, kaos kutang), celana/rok/celana pendek/robek,
  rambut/helm/topi/helm proyek/tudung, kepala besar, mata kuning menyala, rahang copot, tengkorak terbuka, rusuk,
  tangan buntung, bisul. Korban jalan tol = `korban_0..9`. Tentara memakai seragam loreng seperti figur lama
  (hero loreng gelap, survivor loreng hutan/gurun, helm, ransel, Commander bandana merah). Boss meniru mutan BossHD.
  Corak kain digambar shader `DZCar` (tag 4: garis, kotak-kotak, loreng hutan/gurun/gelap).
- **Senjata di tanah lebih jelas**: model 3D diperbesar (pistol 3x, SMG 2,5x, lainnya ~2x), dipamerkan menyamping ke
  kamera sambil bergoyang pelan (bukan berputar cepat), lampu sorot lebih terang, dan papan nama menyala di atasnya
  (PISTOL, SHOTGUN, RIFLE, SMG, SNIPER, M60 RAMBO merah, SCAR-L). Font kotak `CarModel.Text` ditambah - 1 2 7 8 9 Q Z +.
- **Tokoh kembali ke gambar HD lama** (permintaan): pemain, Commander, survivor, zombie, boss & mayat hiasan memakai
  gambar lama yang berdiri di dunia 3D, persis seperti sebelumnya. Model 3D bersendi tetap di kode tapi dimatikan
  (`Body3DKit.Actors3D = false`). Gedung, kendaraan, heli, kamp, senjata & barang di tanah tetap 3D.
- **Pickup kembali ke gambar HD lama** (permintaan): senjata (SCAR-L, rifle, dll.), armor, medkit, peluru, granat,
  kartu & uang memakai gambar lama berketebalan seperti sebelumnya (`Item3D.Pickups3D = false`; model 3D & papan nama
  tetap di kode). Lampu sorot senjata tetap sedikit lebih terang. Tong, granat lempar, ventilasi & pintu tetap 3D.
- **Pickup: gambar lama + animasi melayang**: barang tetap memakai gambar HD lama, tapi melayang naik-turun dan
  bergoyang kiri-kanan di sumbu tegaknya (`Billboard.yaw`) dengan ketebalan sungguhan (5-6 lapisan gelap bertumpuk ke
  belakang, terlihat sebagai sisi tebal saat berputar). Kartu akses (1,45x) dan granat (1,5x) diperbesar dan diberi
  cahaya tipis di belakangnya supaya tidak gepeng & jelas. Peti besar hanya bergoyang sedikit.
- Granat di tanah diperkecil (1,1x). M60 di pos militer digeser sedikit ke depan dan peti senapan (GunCrate) dipindah ke
  belakang-kanan supaya tidak menutupi M60. Judul JALAN TOL kini tanpa kalimat di bawahnya.
- Senter tidak dobel lagi saat berjalan/membidik ke atas atau bawah layar: batang cahaya gambar di senjata hanya memudar
  saat membidik lurus ke atas/bawah layar (`SoldierRig.BeamSide` dari arah bidik pemain di tanah). Senter di senjata Commander selalu
  menyala; sorotnya hanya diredupkan (55%) saat mengikuti pemain dari dekat, tidak dimatikan.
- **Baku tembak polisi di JALAN UTAMA** (Mission 1, R4, antara PERSIMPANGAN dan CORRIDOR A; `World/PoliceStandoff.cs`):
  2 mobil polisi miring (sirine menyala) menjadi barikade dengan celah di tengah, 4 polisi berseragam cokelat
  (pistol, AR, shotgun, pistol; `SoldierLook.Police`, gambar `v3/rig/police_*` dari `Tools/art/make_cutscene.ps1 -only police`)
  menembaki zombie yang datang dari timur. Zombie adegan (`Enemy.lured`) memburu & menyerang polisi terdekat; bila pemain
  dalam 6 unit, mereka beralih ke pemain. Dimulai saat pemain mendekat (<= 42 unit), zombie baru berhenti didatangkan saat
  pemain sampai di barikade (maks 22 zombie, 5 sekaligus). Polisi bisa gugur. Setelah aman: "TERIMA KASIH!".
- **Adegan polisi lebih dramatis**: sebelum pemain tiba, polisi hanya menerima 30% damage (bertahan). Saat pemain
  masuk JALAN UTAMA (<= 19 unit dari barikade) zombie besar (tank, kalap 1,7x) menerjang dari utara dan langsung
  menghantam polisi paling utara sampai tewas di depan pemain, 2 runner ikut menyerbu; setelah itu polisi menerima damage
  penuh dan tank terus mengamuk sampai dibunuh (`Enemy.lureCop`).
- **Pos militer berpenghuni** (`World/CampCrowd.cs`, dipasang dari `MassacreModel.BuildMassacre`):
  - 8 warga sipil berbeda pakaian & rambut (`v3/rig/civ_0..7_*`, `make_cutscene.ps1 -only civ`): 2 menghangatkan tangan
    di api unggun, 2 mengobrol bergantian bergerak tangan, 2 mengobrol di depan tenda, 2 mondar-mandir cemas sambil
    menengok ke gerbang. Menoleh & melambai menyapa pemain (satu kalimat), lari panik bila zombie aktif mendekat.
  - 2 prajurit di depan gerbang dekat menara menembaki zombie yang terus berdatangan dari jalan tol (maks 3 sekaligus,
    berhenti saat serbuan kiamat dimulai). 4 penjaga di tengah: 2 berpatroli bolak-balik, 2 berjaga menyapu senter;
    menyapa pemain dan ikut menembak bila zombie dalam jangkauan. Prajurit tidak bisa gugur.
- **Polisi berseragam lengkap**: topi pet cokelat tua berlidah hitam & lambang emas, rompi taktis hitam bertulisan POLISI
  (depan & belakang) dengan strip reflektif kuning & lencana emas (`ExecRig.Vest/Cap`). Mobil polisi kini di depan
  (timur) & di belakang (barat), 4 polisi di tengah. Adegan tank: tank menghantam 3 polisi satu per satu sampai tewas,
  polisi paling selatan selamat (tidak bisa gugur) dan berterima kasih setelah aman.
- **Lengan rapi**: lengan polisi, warga sipil (lengan pendek/panjang, kotak-kotak) & prajurit pos (loreng hutan/gurun +
  pelindung siku, `army_0..3_*` via `SoldierLook.limbs`) digambar ulang sebagai tabung halus (`ExecRig.Arms`,
  `make_cutscene.ps1 -only arms`). Prajurit & polisi siaga dengan senjata terangkat saat diam; gerak tangan warga lebih tenang.
- Lobby: zombie latar yang berkeliaran menembus tenda dihapus; polisi, prajurit & warga pos tidak tampil di lobby.
- **Polisi berseragam biru**: kemeja biru, celana biru tua, sepatu gelap, topi pet biru dongker (rompi POLISI tetap).
- **Kualitas warga & polisi**: kain diwarnai ulang tanpa sisa bercak loreng (gradasi membulat dari tepi siluet + lipatan
  tipis, sepatu gelap), cahaya pengisi hangat di badan seperti survivor (`Cop.Fill`).
- **Animasi NPC pos tidak glitch**: arah bidik/menoleh berputar halus (kecepatan terbatas), arah hadap memakai histeresis,
  tembakan keluar searah laras yang terlihat & hanya bila laras sudah mengarah; prajurit gerbang tidak lagi menengok ke belakang.
- **Laser sniper survivor**: BAYU (sniper) memancarkan laser bidik merah seperti sniper pemain saat membidik.
- **Radio Commander Gazz**: saat pertama mendekati pos (<= 30 unit) muncul 3 pesan radio: SURVIVOR memanggil Commander,
  "SEBELAH SINI!!!", lalu peringatan penyerbuan susulan.
- **Polisi & 8 warga sipil model 3D HD**: bukan lagi hasil warna ulang baju loreng. Tiap orang dipahat sebagai model 3D
  (`Tools/art/HumanSDF.cs`, mesin yang sama dengan zombie 3D) lalu dirender per bagian rangka lewat `Tools/art/make_humans.ps1`:
  badan & kepala depan/belakang, kaki 16 langkah, lengan, tangan. Wajah berkedip dan bibir bergerak saat bicara
  (`SoldierRig.talking`), tulisan POLISI tidak terbalik saat menghadap kiri (`police_torsom`).
- **Penghuni pos & kota beraktivitas** (menggantikan kegiatan lama di `CampCrowd.cs`):
  - Gambar baru per orang: `_run` (lari 16 langkah) dan `_low` (duduk & jongkok bertahap), prajurit pos 3D `army_0..3`
    (helm, loreng, rompi), barang tangan `hand_prop_*`. Pose tangan: `SoldierPose.Gesture`; duduk/jongkok: `SoldierMotion.sit/kneel`.
  - Warga (`Civilian.Act`): 4 duduk di batang kayu api unggun (menghangatkan tangan, sup, roti, minum), 2 keluar-masuk tenda
    (satu mengangkut karung), 2 mengobrol. Zombie dekat = bangkit & lari, lalu kembali ke tempatnya; yang di tenda bersembunyi.
  - Prajurit (`Cop.Skirmish`): 2 penjaga gerbang + 2 regu gerak cepat berlari antar titik lindung sambil menembak, jongkok
    menembak & mengisi peluru, kembali ke pos bila aman. Polisi memakai sistem yang sama dengan geseran pendek di balik mobil.
  - Survivor: bidikan & hadap dihaluskan, mulai/berhenti bertahap, kuda-kuda saat menembak diam, menengok sekitar saat santai,
    minta tolong bergiliran (tidak melambai terus).
- **Senter tidak dobel saat lari**: batang cahaya di senjata memudar bila laras tidak searah bidikan (`SoldierRig.Lamp`), berlaku untuk
  pemain, survivor, polisi & prajurit.
- **Adegan dramatis polisi** (`World/PoliceLastStand.cs`): pemain <= 15 unit dari barikade JALAN UTAMA -> kamera pindah ke polisi,
  garis sinematik + teks, gerak lambat. Polisi 1 dikeroyok, polisi 2 dihantam zombie besar, polisi 3 menahan gerombolan, polisi
  ke-4 selamat. Pemain berhenti & kebal selama adegan; tahan SPASI = lewati (hasil akhirnya sama).

## Pembaruan: pos militer besar, tank, rumah sakit lapangan, lampu sorot
- **Peta**: ruangan `R9` (pos militer + jalan tol) diperluas 16 petak ke barat, 10 ke utara, dan 16 ke timur. `CampModel.O(lv)`
  = titik nol posisi (u, v); u negatif = sayap barat baru (taman kendaraan & perkemahan warga).
- **Menara jaga baja** (`CampHD.TowerMesh`, `GunTower.cs`): tiga menara, tiap menara dijaga prajurit yang memegang senapan mesin
  (`HighGunner.Follow`). **Lampu sorot** (`SearchLight.cs`): menyapu jalan tol, lalu mengejar zombie satu per satu 1,5-3 detik;
  tiap menara memilih zombie yang berbeda.
- **Dua tank tempur** (`BattleTank.cs`, mesh di `CampHD.cs`, posisi di tabel `Tanks`): aktif saat Commander bergabung. Meriam utama
  menembak gerombolan terpadat (tidak dalam 4-5 unit dari pemain, tidak melukai pemain & sekutu), senapan mesin di atap kubah, dan
  prajurit di palka dengan senapan serbu (`HighGunner.Fight`). Prajurit palka sudah menembak sebelum serbuan.
- **Rumah sakit lapangan** (`FieldHospital.cs`): tenda palang merah, 2 ambulans, 4 tandu, 5 korban (3 polisi, 2 warga), 2 dokter,
  2 perawat. Pekerjaan tiap tenaga medis = daftar `Medic.Stop`; mereka menunduk bila zombie mendekat.
- **Penghuni** (`CampCrowd.cs`): warga sipil 14, prajurit darat 14 + 5 awak menara/tank, 3 polisi penjaga. Wajah & baju baru di
  `Tools/art/HumanSDF.cs` (army_4..14, police_2..3, doc, nurse, hurt, civ_8..13), dibuat dengan `make_humans.ps1`.
- **Serbuan kiamat lebih besar** (`Balance.TollRush*`, `Level.TollRush`): pembuka 320 zombie dalam tiga gelombang, batas aktif 240
  (25 detik pertama) lalu 200, gelombang tiap 10 detik, raksasa beraura merah (`Enemy.Giant`), kilat & guntur, raungan bersahutan,
  detak jantung (`Level.Dread`), dan lampu alarm merah berputar (`SiegeAlarm`). Kalau berat, turunkan `TollRushOpeningCap` & `TollRushCap`.

## Pembaruan: tampilan peta & panah navigasi
- **Peta** (`UI/MapArt.cs`, `UI/MapUI.cs`): gedung bergaya relief (bibir atap, unit AC, tangki), bayangan & trotoar, warna khas tiap
  area (`MapArt.Tint`), tanah loreng di pos militer, marka jalan tol. Rute kini garis emas dengan chevron mengalir ke tujuan,
  gerbang berpendar dan diberi gembok bila terkunci. Menara, tank, dan tenda medis tampil setelah areanya dijelajahi.
- **Panah navigasi** (`UI/NavArrow.cs`): panah emas berfaset dengan chevron mengalir dan plakat nama gerbang + jarak. Di luar layar
  menempel di tepi (menghindari minimap); gerbang terlihat: meluncur ke atas gerbang dan menunjuk ke bawah.
