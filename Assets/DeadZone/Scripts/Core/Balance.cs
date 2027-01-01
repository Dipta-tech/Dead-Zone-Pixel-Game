using UnityEngine;

namespace DeadZone
{
    // Semua angka gameplay dari GDD v4.0 (Bab 12–18). Ubah angka di sini untuk balancing.
    public enum WeaponId { Pistol = 0, Shotgun = 1, Rifle = 2, Smg = 3, Sniper = 4, M60 = 5, Scar = 6 }

    public class WeaponDef
    {
        public WeaponId id;
        public string name, key;
        public bool auto;
        public float damage; public int pellets;
        public float rate; public int mag; public int startReserve; public int maxReserve; // -1 = tak terbatas
        public float reload, range, spread, cone, knock;
        public float shakeAmp, shakeTime; public int kickPx;
        public Color tracer; public float lightTime; public int shellKind;
        public int muzzleFrames; public float muzzleSize;
        // --- aset v2 (Tools/art/import_v2.ps1): sprite senjata dipegang, pivot = grip, moncong dalam piksel dari grip
        public string fx;          // kunci muzzle flash & suara (senjata baru memakai milik senjata lama)
        public Vector2 gripPivot;  // pivot sprite (0..1)
        public Vector2 muzzlePx;   // posisi moncong relatif grip (piksel, y ke atas)
        public Vector2 lampPx;     // lensa senter taktis relatif grip (piksel, y ke atas); Tools/art/GunsHD.cs TacLight
        public int pierce = 1;     // jumlah musuh yang bisa ditembus satu peluru
        public int pickupAmmo;     // isi kotak amunisi untuk senjata ini
        public string desc;        // keterangan di inventory
        public string Fx => string.IsNullOrEmpty(fx) ? key : fx;
    }

    public class EnemyDef
    {
        public string id;
        public float hp, speed, damage, windup, interval, recover, range, radius, knockMul;
        public int credit; public float dropChance; public bool flinch;
        public float mass; public float spriteUnits; public float push;
        public Color shadowTint;
        public float height;       // tinggi badan sprite v2 (unit) untuk hurtbox
        public float weaponDrop;   // peluang menjatuhkan senjata yang belum dimiliki
    }

    public class ShopItem
    {
        public string id, name, desc, category;
        public int[] prices;
    }

    public static class Balance
    {
        // ---------------------------------------------------------- pemain
        public const float PlayerHP = 100f, ArmorCapBase = 50f, WalkSpeed = 4f, SprintSpeed = 6f, Accel = 70f;
        public const float Invuln = 0.5f, GrenadeRange = 8f, SprintSpread = 4f, PlayerRadius = 0.45f;
        public const int StartGrenades = 5, MaxGrenades = 30, GrenadePickup = 3;
        public const float GrenadeCooldown = 0.6f, GrenadeFlight = 0.45f, GrenadeFuse = 1.2f;
        public const float SwitchTime = 0.25f, InputBuffer = 0.1f, AutoReloadDelay = 0.15f;

        // ---------------------------------------------------------- senjata
        public static readonly WeaponDef[] Weapons =
        {
            new WeaponDef { id = WeaponId.Pistol, name = "PISTOL", key = "pistol", auto = false, damage = 20, pellets = 1, rate = 3, mag = 12,
                startReserve = 200, maxReserve = 400, reload = 1.2f, range = 14, spread = 1.5f, knock = 0.15f,
                shakeAmp = 0.04f, shakeTime = 0.06f, kickPx = 1, tracer = new Color(0.95f, 0.69f, 0.2f), lightTime = 0.05f,
                shellKind = 0, muzzleFrames = 3, muzzleSize = 1f,
                gripPivot = new Vector2(0.203f, 0.432f), muzzlePx = new Vector2(23, 7), lampPx = new Vector2(21.0f, 1.4f), pickupAmmo = 40,
                desc = "SENJATA CADANGAN. MULAI DENGAN 200 PELURU." },
            new WeaponDef { id = WeaponId.Shotgun, name = "SHOTGUN", key = "shotgun", auto = true, damage = 10, pellets = 8, rate = 1, mag = 6,
                startReserve = 36, maxReserve = 200, reload = 2.0f, range = 7, spread = 1.5f, cone = 24, knock = 0.35f,
                shakeAmp = 0.12f, shakeTime = 0.10f, kickPx = 2, tracer = new Color(1f, 0.88f, 0.54f), lightTime = 0.07f,
                shellKind = 1, muzzleFrames = 3, muzzleSize = 1.5f,
                gripPivot = new Vector2(0.295f, 0.472f), muzzlePx = new Vector2(45, 5), lampPx = new Vector2(43.5f, -0.1f), pickupAmmo = 14,
                desc = "8 AMMO. MEMBELAH HORDE DI JARAK DEKAT." },
            new WeaponDef { id = WeaponId.Rifle, name = "RIFLE", key = "rifle", auto = true, damage = 12, pellets = 1, rate = 9, mag = 30,
                startReserve = 150, maxReserve = 600, reload = 1.8f, range = 18, spread = 3f, knock = 0.10f,
                shakeAmp = 0.03f, shakeTime = 0.05f, kickPx = 1, tracer = new Color(0.95f, 0.55f, 0.2f), lightTime = 0.04f,
                shellKind = 2, muzzleFrames = 2, muzzleSize = 1f,
                gripPivot = new Vector2(0.311f, 0.396f), muzzlePx = new Vector2(43, 8), lampPx = new Vector2(32.5f, 2.9f), pickupAmmo = 60,
                desc = "SENAPAN SERBU OTOMATIS. ANDAL DI SEMUA JARAK." },
            new WeaponDef { id = WeaponId.Smg, name = "SMG", key = "smg", fx = "rifle", auto = true, damage = 8, pellets = 1, rate = 13, mag = 35,
                startReserve = 105, maxReserve = 280, reload = 1.4f, range = 12, spread = 5f, knock = 0.06f,
                shakeAmp = 0.025f, shakeTime = 0.04f, kickPx = 1, tracer = new Color(1f, 0.75f, 0.35f), lightTime = 0.03f,
                shellKind = 0, muzzleFrames = 2, muzzleSize = 0.8f,
                gripPivot = new Vector2(0.343f, 0.404f), muzzlePx = new Vector2(32, 7), lampPx = new Vector2(28.0f, 1.1f), pickupAmmo = 70,
                desc = "13 TEMBAKAN/DTK. RINGAN TAPI KURANG AKURAT." },
            new WeaponDef { id = WeaponId.Sniper, name = "SNIPER", key = "sniper", fx = "shotgun", auto = false, damage = 150, pellets = 1, rate = 0.9f, mag = 5,
                startReserve = 15, maxReserve = 120, reload = 2.4f, range = 26, spread = 0.3f, knock = 0.6f,
                shakeAmp = 0.14f, shakeTime = 0.12f, kickPx = 3, tracer = new Color(0.75f, 0.95f, 1f), lightTime = 0.08f,
                shellKind = 2, muzzleFrames = 3, muzzleSize = 1.2f,
                gripPivot = new Vector2(0.273f, 0.225f), muzzlePx = new Vector2(44, 6), lampPx = new Vector2(41.0f, 8.1f), pierce = 4, pickupAmmo = 10,
                desc = "150 DAMAGE, PELURU MENEMBUS 4 MUSUH. LAMBAT." },
            new WeaponDef { id = WeaponId.M60, name = "M60 RAMBO", key = "m60", fx = "rifle", auto = true, damage = 17, pellets = 1, rate = 10.5f, mag = 100,
                startReserve = 200, maxReserve = 600, reload = 3.8f, range = 18, spread = 4.2f, knock = 0.18f,
                shakeAmp = 0.05f, shakeTime = 0.06f, kickPx = 2, tracer = new Color(1f, 0.62f, 0.22f), lightTime = 0.05f,
                shellKind = 2, muzzleFrames = 3, muzzleSize = 1.35f,
                gripPivot = new Vector2(0.318f, 0.40f), muzzlePx = new Vector2(50.5f, 9), lampPx = new Vector2(31.5f, 1.9f), pierce = 2, pickupAmmo = 100,
                desc = "SABUK 100 PELURU, TEMBUS 2 MUSUH. ISI ULANG LAMA." },
            new WeaponDef { id = WeaponId.Scar, name = "SCAR-L", key = "scar", fx = "rifle", auto = true, damage = 19, pellets = 1, rate = 8.5f, mag = 30,
                startReserve = 150, maxReserve = 480, reload = 1.6f, range = 21, spread = 1.4f, knock = 0.13f,
                shakeAmp = 0.028f, shakeTime = 0.05f, kickPx = 1, tracer = new Color(1f, 0.78f, 0.42f), lightTime = 0.04f,
                shellKind = 2, muzzleFrames = 2, muzzleSize = 1f,
                gripPivot = new Vector2(0.319f, 0.362f), muzzlePx = new Vector2(42.5f, 8.6f), lampPx = new Vector2(30, 3.1f), pickupAmmo = 60,
                desc = "PELURU KERAS, SANGAT AKURAT, RELOAD CEPAT." },
        };

        public const float GunPPU = 56f; // kerapatan piksel sprite senjata v2
        public const float HeliGunRate = 15f, HeliGunDamage = 9f;  // tiap minigun heli: peluru/dtk & damage
        public const float HeliRocketRadius = 2.6f, HeliRocketDamage = 130f;
        public const float EvacHold = 60f;                     // detik bertahan setelah memanggil helikopter (sebelum heli mulai datang)
        public const int MapScale = 2;                         // peta ASCII diperbesar 2x (tiap petak jadi 2x2)
        public const int HordeBase = 52, HordePerMission = 6;   // zombie tambahan yang berkeliaran di jalan kota (makin jauh dari titik awal makin ramai)
        public const int ReturnHorde = 60;  // setelah Commander Gazz ikut: zombie baru di jalan yang sudah dilewati
        public const int TollRushBurst = 160, TollRushAlive = 190, TollRushWave = 150, TollRushHorde = 110, TollRushOpening = 400, TollRushCap = 240, TollRushOpeningCap = 290; // serbuan kiamat (Level.TollRush)
        public const float HoldCamp = 40f, AlarmLoud = 1f, AlarmLow = 0.28f; // hitung mundur "PERTAHANKAN CAMP" (dtk) & keras alarm darurat selama / sesudahnya
        public const int HoldCap = 340, HoldHorde = 170; public const float HoldFrenzy = 1.85f, HoldWaveEvery = 4.5f; // serbuan selama hitung mundur itu: batas zombie aktif, isi & jarak gelombang
        public const int SiegeAlive = 66, SiegeCap = 140; // serbuan ke pos sebelum Commander direkrut: zombie di sekitar gerbang & batas seluruh peta (CampCrowd)
        public const int CampM60Ammo = 100; // peluru M60 per kotak di pos militer (Level.CampStock)
        public const float TollRushOpeningFrenzy = 1.95f, TollRushFrenzy = 1.65f, TollRushWaveEvery = 8f, TollRushBreachEvery = 13f; // serbuan dari jalan tol saat Commander Gazz ikut (Level.TollRush)
        public const float AmbushMul = 2.4f;                   // pengali jumlah zombie penyergapan

        public const int MassacreBurst = 22, MassacreAlive = 32, MassacreTotal = 100; // gerombolan zona pembantaian (MassacreModel.cs)
        public const int EscortBurst = 14, EscortAlive = 24, EscortTotal = 110; // gelombang menuju kartu akses LV 2 (CampModel.cs)

        // --------------------------------------------------------- ledakan
        public const float ExplRadius = 3f, ExplCenter = 120f, ExplEdge = 40f, ChainDelay = 0.15f, BarrelHP = 20f, SelfDamageMul = 1f;

        // ----------------------------------------------------------- musuh
        public static readonly EnemyDef Walker = new EnemyDef { id = "walker", hp = 40, speed = 1.6f, damage = 8, windup = 0.25f, interval = 1.0f,
            recover = 0.3f, range = 0.9f, radius = 0.40f, knockMul = 1f, credit = 10, dropChance = 0.22f, flinch = true, mass = 1, spriteUnits = 2, push = 0, height = 1.75f, weaponDrop = 0.03f };
        public static readonly EnemyDef Runner = new EnemyDef { id = "runner", hp = 25, speed = 3.8f, damage = 6, windup = 0.15f, interval = 0.8f,
            recover = 0.2f, range = 0.8f, radius = 0.35f, knockMul = 1f, credit = 15, dropChance = 0.22f, flinch = true, mass = 0.8f, spriteUnits = 2, push = 0, height = 1.62f, weaponDrop = 0.04f };
        public static readonly EnemyDef Tank = new EnemyDef { id = "tank", hp = 220, speed = 1.2f, damage = 28, windup = 0.8f, interval = 2.0f,
            recover = 0.6f, range = 1.2f, radius = 0.75f, knockMul = 0.3f, credit = 60, dropChance = 0.8f, flinch = false, mass = 6, spriteUnits = 3, push = 2f, height = 2.35f, weaponDrop = 0.4f };

        // zombie merangkak berambut panjang: rendah (susah dilihat), cepat merayap
        public static readonly EnemyDef Crawler = new EnemyDef { id = "crawler", hp = 32, speed = 2.6f, damage = 9, windup = 0.22f, interval = 0.9f,
            recover = 0.3f, range = 0.8f, radius = 0.36f, knockMul = 1f, credit = 20, dropChance = 0.22f, flinch = true, mass = 0.7f, spriteUnits = 2, push = 0, height = 0.8f, weaponDrop = 0.03f };
        // zombie gendut: lambat, tebal, MELEDAK saat mati (melukai pemain & zombie di dekatnya)
        public static readonly EnemyDef Bloater = new EnemyDef { id = "bloater", hp = 75, speed = 1.35f, damage = 14, windup = 0.6f, interval = 1.4f,
            recover = 0.6f, range = 1.0f, radius = 0.62f, knockMul = 0.5f, credit = 30, dropChance = 0.4f, flinch = false, mass = 3, spriteUnits = 2, push = 1f, height = 1.6f, weaponDrop = 0.05f };
        public const float BloaterBlastRadius = 2.8f, BloaterBlastPlayer = 22f, BloaterBlastEnemy = 70f;

        public const float SilencedHear = 3.5f; // radius suara tembakan berperedam (zombie tidur di luar radius ini tidak bangun)
        public static bool Silenceable(WeaponId w) => w != WeaponId.Shotgun && w != WeaponId.M60; // peredam tidak muat di shotgun & M60
        public const float SightRange = 9f, HearRange = 12f, AlertRadius = 4f, AlertDelay = 0.2f;
        public const float DirectChaseRange = 6f, SpeedVariance = 0.10f;
        public const float SeparationRadius = 0.8f, SeparationWeight = 1.2f;

        // ------------------------------------------------------------ boss
        public const float BossHP = 8000f, BossWalk = 2.6f, BossCharge = 8.5f, BossRadius = 1.9f, BossCooldown = 1.5f, BossCooldownP3 = 0.9f;
        public const float BossPunchDmg = 35f, BossPunchRadius = 5.6f, BossPunchWind = 0.7f, BossPunchRecover = 0.6f, BossPunchPush = 1.5f;
        public const float BossChargeWind = 0.9f, BossChargeWind2 = 0.6f, BossChargeMax = 18f, BossChargeReach = 0.65f, BossChargeDmg = 35f, BossChargePush = 3f, BossStun = 1.0f, BossChargeRecover = 0.8f;
        public const float BossSlamDmg = 45f, BossSlamRadius = 6.2f, BossSlamWind = 1.25f, BossSlamPush = 2.5f, BossSlamRecover = 0.8f;
        public const float BossIntro = 2.0f, BossPhaseTime = 1.5f, BossP3Speed = 1.25f;
        public const float BossSummonEvery = 12f, BossSummonEveryP3 = 8f; // panggil pasukan berkala di fase 2-3
        public const float BossSummonMul = 2.1f; // jumlah pasukan saat ganti fase x2,1
        // serangan tambahan (Actors/BossAttacks.cs)
        public const float BossSpitRadius = 2.5f, BossSpitDmg = 22f, BossPoolDmg = 6f, BossPoolLife = 5f;         // muntahan asam + genangan
        public const float BossTentRadius = 2.4f, BossTentDmg = 24f, BossTentDelay = 0.85f;                       // tentakel mengejar dari tanah
        public const float BossSpikeLen = 15f, BossSpikeWidth = 2.3f, BossSpikeDmg = 26f, BossSpikeDelay = 1.05f, BossSpikeGap = 0.95f; // bunga tentakel
        public const float BossSprayLen = 12f, BossSprayDmg = 14f, BossSprayTime = 1.9f;                           // semburan menyapu
        public const float BossLeapRadius = 5.8f, BossLeapDmg = 45f, BossLeapTime = 1.45f, BossLeapMax = 16f;      // lompatan maut
        public const float BossRainRadius = 2.3f, BossRainDmg = 14f, BossRainTime = 3.4f;                          // hujan asam (fase 3)
        public const int BossCredit = 500;

        // ------------------------------------------------- pickup & spawn
        public const float PickupHealth = 30, PickupArmor = 20, PickupBigHealth = 60; public const int PickupShotgun = 6, PickupRifle = 30;
        public const int LootBase = 30, LootPerMission = 5; // item acak yang disebar di peta per misi
        public const float LootMinDistStart = 5f, LootSpacing = 3f;
        public const int EnemyCap = 112, AmbushAlive = 18, DecalCap = 200;
        public const float SpawnInterval = 0.4f, SpawnMinDist = 2.5f, FlowInterval = 0.25f, AmbushDelay = 1.0f;

        // -------------------------------------------------------- ekonomi
        public static readonly ShopItem[] Shop =
        {
            new ShopItem { id = "shotgun", category = "SENJATA", name = "SHOTGUN", prices = new[] { 350 }, desc = "8 AMMO, KUAT DI JARAK DEKAT. DATANG DENGAN 36 PELURU." },
            new ShopItem { id = "rifle", category = "SENJATA", name = "RIFLE", prices = new[] { 800 }, desc = "OTOMATIS 9 TEMBAKAN/DTK. SENJATA UTAMA MELAWAN HORDE." },
            new ShopItem { id = "smg", category = "SENJATA", name = "SMG", prices = new[] { 250 }, desc = "13 TEMBAKAN/DTK, RINGAN. DATANG DENGAN 105 PELURU." },
            new ShopItem { id = "sniper", category = "SENJATA", name = "SNIPER", prices = new[] { 350 }, desc = "150 DAMAGE, MENEMBUS 4 ZOMBIE, LASER BIDIK. DATANG DENGAN 15 PELURU." },
            new ShopItem { id = "scar", category = "SENJATA", name = "SCAR-L", prices = new[] { 450 }, desc = "SENAPAN SERBU AKURAT, RELOAD CEPAT. DATANG DENGAN 150 PELURU." },
            new ShopItem { id = "silencer", category = "SENJATA", name = "PEREDAM (SILENCER)", prices = new[] { 200 }, desc = "TERPASANG DI PISTOL, SMG, RIFLE, SCAR-L & SNIPER. TEMBAKAN SENYAP: ZOMBIE TIDUR TIDAK TERBANGUN, KILATAN KECIL." },
            new ShopItem { id = "ammo_shotgun", category = "AMUNISI", name = "AMMO SHOTGUN +12", prices = new[] { 40 }, desc = "CADANGAN SHOTGUN +12 (MAKS. 60)." },
            new ShopItem { id = "ammo_rifle", category = "AMUNISI", name = "AMMO RIFLE +60", prices = new[] { 80 }, desc = "CADANGAN RIFLE +60 (MAKS. 300)." },
            new ShopItem { id = "ammo_smg", category = "AMUNISI", name = "AMMO SMG +70", prices = new[] { 40 }, desc = "CADANGAN SMG +70 (MAKS. 280)." },
            new ShopItem { id = "ammo_sniper", category = "AMUNISI", name = "AMMO SNIPER +10", prices = new[] { 50 }, desc = "CADANGAN SNIPER +10 (MAKS. 120)." },
            new ShopItem { id = "ammo_scar", category = "AMUNISI", name = "AMMO SCAR-L +60", prices = new[] { 60 }, desc = "CADANGAN SCAR-L +60 (MAKS. 480)." },
            new ShopItem { id = "grenade", category = "AMUNISI", name = "GRANAT X3", prices = new[] { 90 }, desc = "LEDAKAN RADIUS 3. MAKSIMUM 9 DIBAWA." },
            new ShopItem { id = "armor", category = "UPGRADE", name = "ARMOR VEST +25", prices = new[] { 200, 300, 400 }, desc = "ARMOR AWAL MISI +25 DAN BATAS ARMOR +25." },
            new ShopItem { id = "damage", category = "UPGRADE", name = "DAMAGE +10%", prices = new[] { 150, 250, 350 }, desc = "BERLAKU UNTUK SEMUA SENJATA." },
            new ShopItem { id = "firerate", category = "UPGRADE", name = "FIRE RATE +8%", prices = new[] { 150, 250, 350 }, desc = "SEMUA SENJATA MENEMBAK LEBIH CEPAT." },
            new ShopItem { id = "maxhealth", category = "UPGRADE", name = "MAX HEALTH +20", prices = new[] { 120, 200, 300 }, desc = "HEALTH MAKSIMUM +20 PER LEVEL." },
            new ShopItem { id = "reload", category = "UPGRADE", name = "RELOAD +12%", prices = new[] { 100, 180, 260 }, desc = "WAKTU RELOAD = DASAR / (1 + 0,12 X LEVEL)." },
            new ShopItem { id = "move", category = "UPGRADE", name = "SPEED +6%", prices = new[] { 150, 300 }, desc = "KECEPATAN JALAN DAN SPRINT +6% PER LEVEL." },
        };

        public const int LastMission = 2; // misi terakhir yang bisa dimainkan: chapter 2 (rumah sakit)
        public static readonly string[] MissionNames = { "", "GERBANG KARANTINA", "RUMAH SAKIT", "REAKTOR" };
        // Uang chapter 1. Isinya ribuan zombie, jadi bayaran kill cuma 2% dan hasil kill + pickup dibatasi $250, ditambah bonus
        // misi $300: paling banyak $550 dibawa ke chapter 2 (run baru mulai dari $0). Cukup untuk ~2 upgrade senjata
        // (damage/fire rate $150-250) ATAU ~4 upgrade perlengkapan murah, jauh dari memborong semua (total semua upgrade ~$5000).
        public static float KillPay(int mission) => mission == 1 ? 0.02f : 1f;
        public const int Ch1EarnCap = 250;
        public static int MissionBonus(int mission) => mission == 1 ? 300 : 100 * mission;
        public const int Chapter2CreditCap = 550; // save lama dari sebelum aturan ini (uang ribuan) dipangkas saat chapter 2 dimulai
        // chapter 2 mulai dengan pistol; shotgun & rifle (dan amunisinya) tidak dijual di armory chapter 2,
        // tetapi SMG, sniper, SCAR-L, peredam, dan amunisinya bisa dibeli
        public static bool ShopHidden(int mission, string id) => mission == 2 && (id == "shotgun" || id == "rifle" || id == "ammo_shotgun" || id == "ammo_rifle");
    }

    // Lapisan fisika (dipakai lewat indeks; nama diberikan oleh editor setup bila ada).
    public static class Layers
    {
        public const int Wall = 8, Player = 9, Enemy = 10, Prop = 11, Trigger = 12, Fence = 13; // Fence: menahan badan, tidak menahan peluru & pandangan
        public static int WallMask => 1 << Wall;
        public static int ShotMask => (1 << Wall) | (1 << Enemy) | (1 << Prop);
        public static int MoveMask => (1 << Wall) | (1 << Fence);
        public static int SightMask => 1 << Wall;
        public static int BlastMask => (1 << Player) | (1 << Enemy) | (1 << Prop);
    }

    // Urutan gambar (GDD 21.1): lantai < darah < bangkai < aba-aba < pickup < karakter < efek < dinding < HUD
    public static class Order
    {
        public const int Floor = -100, Track = -98, Shadow = -97, FloorDecor = -96, Scorch = -92, Blood = -90, Corpse = -85, Vent = -84,
            Telegraph = -70, Extraction = -95, Pickup = -50, Prop = -40, CharShadow = -30, Enemy = 0, Boss = 5, Player = 10,
            Fx = 50, Tracer = 45, Door = -55, Cover = -62, Wall = -60, Overhead = 110;
        // Kota: gedung/fasad digambar di BAWAH karakter (karakter berdiri di depan fasad), lampu jalan & asap di atas.
    }
}
