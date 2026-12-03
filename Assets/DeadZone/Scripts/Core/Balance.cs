using UnityEngine;

namespace DeadZone
{
    // Semua angka gameplay dari GDD v4.0 (Bab 12–18). Ubah angka di sini untuk balancing.
    public enum WeaponId { Pistol = 0, Shotgun = 1, Rifle = 2 }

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
    }

    public class EnemyDef
    {
        public string id;
        public float hp, speed, damage, windup, interval, recover, range, radius, knockMul;
        public int credit; public float dropChance; public bool flinch;
        public float mass; public float spriteUnits; public float push;
        public Color shadowTint;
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
        public const int StartGrenades = 3, MaxGrenades = 9;
        public const float GrenadeCooldown = 0.6f, GrenadeFlight = 0.45f, GrenadeFuse = 1.2f;
        public const float SwitchTime = 0.25f, InputBuffer = 0.1f, AutoReloadDelay = 0.15f;

        // ---------------------------------------------------------- senjata
        public static readonly WeaponDef[] Weapons =
        {
            new WeaponDef { id = WeaponId.Pistol, name = "PISTOL", key = "pistol", auto = false, damage = 20, pellets = 1, rate = 3, mag = 12,
                startReserve = -1, maxReserve = -1, reload = 1.2f, range = 14, spread = 1.5f, knock = 0.15f,
                shakeAmp = 0.04f, shakeTime = 0.06f, kickPx = 1, tracer = new Color(0.95f, 0.69f, 0.2f), lightTime = 0.05f,
                shellKind = 0, muzzleFrames = 3, muzzleSize = 1f },
            new WeaponDef { id = WeaponId.Shotgun, name = "SHOTGUN", key = "shotgun", auto = true, damage = 10, pellets = 8, rate = 1, mag = 6,
                startReserve = 36, maxReserve = 60, reload = 2.0f, range = 7, spread = 1.5f, cone = 24, knock = 0.35f,
                shakeAmp = 0.12f, shakeTime = 0.10f, kickPx = 2, tracer = new Color(1f, 0.88f, 0.54f), lightTime = 0.07f,
                shellKind = 1, muzzleFrames = 3, muzzleSize = 1.5f },
            new WeaponDef { id = WeaponId.Rifle, name = "RIFLE", key = "rifle", auto = true, damage = 12, pellets = 1, rate = 9, mag = 30,
                startReserve = 150, maxReserve = 300, reload = 1.8f, range = 18, spread = 3f, knock = 0.10f,
                shakeAmp = 0.03f, shakeTime = 0.05f, kickPx = 1, tracer = new Color(0.95f, 0.55f, 0.2f), lightTime = 0.04f,
                shellKind = 2, muzzleFrames = 2, muzzleSize = 1f },
        };

        // --------------------------------------------------------- ledakan
        public const float ExplRadius = 3f, ExplCenter = 120f, ExplEdge = 40f, ChainDelay = 0.15f, BarrelHP = 20f, SelfDamageMul = 1f;

        // ----------------------------------------------------------- musuh
        public static readonly EnemyDef Walker = new EnemyDef { id = "walker", hp = 40, speed = 1.6f, damage = 8, windup = 0.25f, interval = 1.0f,
            recover = 0.3f, range = 0.9f, radius = 0.40f, knockMul = 1f, credit = 10, dropChance = 0.08f, flinch = true, mass = 1, spriteUnits = 2, push = 0 };
        public static readonly EnemyDef Runner = new EnemyDef { id = "runner", hp = 25, speed = 3.8f, damage = 6, windup = 0.15f, interval = 0.8f,
            recover = 0.2f, range = 0.8f, radius = 0.35f, knockMul = 1f, credit = 15, dropChance = 0.08f, flinch = true, mass = 0.8f, spriteUnits = 2, push = 0 };
        public static readonly EnemyDef Tank = new EnemyDef { id = "tank", hp = 220, speed = 1.2f, damage = 28, windup = 0.8f, interval = 2.0f,
            recover = 0.6f, range = 1.2f, radius = 0.75f, knockMul = 0.3f, credit = 60, dropChance = 0.35f, flinch = false, mass = 6, spriteUnits = 3, push = 2f };

        public const float SightRange = 9f, HearRange = 12f, AlertRadius = 4f, AlertDelay = 0.2f;
        public const float DirectChaseRange = 6f, SpeedVariance = 0.10f;
        public const float SeparationRadius = 0.8f, SeparationWeight = 1.2f;

        // ------------------------------------------------------------ boss
        public const float BossHP = 1800f, BossWalk = 2.2f, BossCharge = 7.0f, BossRadius = 1.6f, BossCooldown = 2.5f, BossCooldownP3 = 2.0f;
        public const float BossPunchDmg = 30f, BossPunchRadius = 3.2f, BossPunchWind = 0.5f, BossPunchRecover = 0.6f, BossPunchPush = 1.5f;
        public const float BossChargeWind = 0.9f, BossChargeWind2 = 0.6f, BossChargeMax = 14f, BossChargeDmg = 30f, BossChargePush = 3f, BossStun = 1.5f, BossChargeRecover = 0.8f;
        public const float BossSlamDmg = 40f, BossSlamRadius = 3f, BossSlamWind = 1.0f, BossSlamPush = 2.5f, BossSlamRecover = 0.8f;
        public const float BossIntro = 2.0f, BossPhaseTime = 1.5f, BossP3Speed = 1.15f;
        public const int BossCredit = 500;

        // ------------------------------------------------- pickup & spawn
        public const float PickupHealth = 30, PickupArmor = 20; public const int PickupShotgun = 6, PickupRifle = 30;
        public const int EnemyCap = 40, AmbushAlive = 12, DecalCap = 200;
        public const float SpawnInterval = 0.6f, SpawnMinDist = 2.5f, FlowInterval = 0.25f, AmbushDelay = 1.0f;

        // -------------------------------------------------------- ekonomi
        public static readonly ShopItem[] Shop =
        {
            new ShopItem { id = "shotgun", category = "SENJATA", name = "SHOTGUN", prices = new[] { 350 }, desc = "8 PELLET, KUAT DI JARAK DEKAT. DATANG DENGAN 36 PELURU." },
            new ShopItem { id = "rifle", category = "SENJATA", name = "RIFLE", prices = new[] { 800 }, desc = "OTOMATIS 9 TEMBAKAN/DTK. SENJATA UTAMA MELAWAN HORDE." },
            new ShopItem { id = "ammo_shotgun", category = "AMUNISI", name = "AMMO SHOTGUN +12", prices = new[] { 40 }, desc = "CADANGAN SHOTGUN +12 (MAKS. 60)." },
            new ShopItem { id = "ammo_rifle", category = "AMUNISI", name = "AMMO RIFLE +60", prices = new[] { 80 }, desc = "CADANGAN RIFLE +60 (MAKS. 300)." },
            new ShopItem { id = "grenade", category = "AMUNISI", name = "GRANAT X3", prices = new[] { 90 }, desc = "LEDAKAN RADIUS 3. MAKSIMUM 9 DIBAWA." },
            new ShopItem { id = "armor", category = "UPGRADE", name = "ARMOR VEST +25", prices = new[] { 200, 300, 400 }, desc = "ARMOR AWAL MISI +25 DAN BATAS ARMOR +25." },
            new ShopItem { id = "damage", category = "UPGRADE", name = "DAMAGE +10%", prices = new[] { 150, 250, 350 }, desc = "BERLAKU UNTUK PISTOL, SHOTGUN, DAN RIFLE." },
            new ShopItem { id = "firerate", category = "UPGRADE", name = "FIRE RATE +8%", prices = new[] { 150, 250, 350 }, desc = "SEMUA SENJATA MENEMBAK LEBIH CEPAT." },
            new ShopItem { id = "maxhealth", category = "UPGRADE", name = "MAX HEALTH +20", prices = new[] { 120, 200, 300 }, desc = "HEALTH MAKSIMUM +20 PER LEVEL." },
            new ShopItem { id = "reload", category = "UPGRADE", name = "RELOAD +12%", prices = new[] { 100, 180, 260 }, desc = "WAKTU RELOAD = DASAR / (1 + 0,12 X LEVEL)." },
            new ShopItem { id = "move", category = "UPGRADE", name = "SPEED +6%", prices = new[] { 150, 300 }, desc = "KECEPATAN JALAN DAN SPRINT +6% PER LEVEL." },
        };

        public static readonly string[] MissionNames = { "", "GERBANG KARANTINA", "LAB KONTAINMEN", "REAKTOR" };
    }

    // Lapisan fisika (dipakai lewat indeks; nama diberikan oleh editor setup bila ada).
    public static class Layers
    {
        public const int Wall = 8, Player = 9, Enemy = 10, Prop = 11, Trigger = 12;
        public static int WallMask => 1 << Wall;
        public static int ShotMask => (1 << Wall) | (1 << Enemy) | (1 << Prop);
        public static int SightMask => 1 << Wall;
        public static int BlastMask => (1 << Player) | (1 << Enemy) | (1 << Prop);
    }

    // Urutan gambar (GDD 21.1): lantai < darah < bangkai < aba-aba < pickup < karakter < efek < dinding < HUD
    public static class Order
    {
        public const int Floor = -100, Track = -98, Shadow = -97, FloorDecor = -96, Scorch = -92, Blood = -90, Corpse = -85, Vent = -84,
            Telegraph = -70, Extraction = -95, Pickup = -50, Prop = -40, CharShadow = -30, Enemy = 0, Boss = 5, Player = 10,
            Fx = 50, Tracer = 45, Door = 95, Cover = 90, Wall = 100, Overhead = 110;
    }
}
