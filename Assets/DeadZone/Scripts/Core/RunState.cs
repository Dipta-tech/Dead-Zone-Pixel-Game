using System;
using System.IO;
using UnityEngine;

namespace DeadZone
{
    // Data satu run (GDD 28.2). Disalin (Clone) saat misi dimulai untuk Retry.
    [Serializable]
    public class RunState
    {
        public int version = 1;
        public int nextMission = 1;
        public int credits;
        public int creditsEarnedTotal;
        public bool hasShotgun, hasRifle, hasSmg, hasSniper, hasM60, hasScar;
        public int shotgunReserve, rifleReserve, smgReserve, sniperReserve, m60Reserve, scarReserve;
        public int pistolReserve = 200; // pistol tidak lagi tak terbatas
        public bool hasSilencer;  // peredam dari armory (pistol, SMG, rifle, SCAR-L, sniper)
        public bool ch2Stripped;  // senjata chapter 1 sudah dilepas untuk chapter 2 (beli di armory sesudahnya tidak ikut dilepas saat CONTINUE)
        public int grenades = Balance.StartGrenades;
        public int upArmor, upDamage, upFireRate, upMaxHealth, upReload, upMove;
        public int kills;
        public float timeSeconds;

        public RunState Clone() => (RunState)MemberwiseClone();

        public float MaxHP => Balance.PlayerHP + 20f * upMaxHealth;
        public float ArmorCap => Balance.ArmorCapBase + 25f * upArmor;
        public float StartArmor => 25f * upArmor;
        public float DamageMul => 1f + 0.10f * upDamage;
        public float FireRateMul => 1f + 0.08f * upFireRate;
        public float ReloadDiv => 1f + 0.12f * upReload;
        public float MoveMul => 1f + 0.06f * upMove;

        public bool Owns(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Pistol: return true;
                case WeaponId.Shotgun: return hasShotgun;
                case WeaponId.Rifle: return hasRifle;
                case WeaponId.Smg: return hasSmg;
                case WeaponId.Sniper: return hasSniper;
                case WeaponId.M60: return hasM60;
                case WeaponId.Scar: return hasScar;
            }
            return false;
        }

        public void Give(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Shotgun: hasShotgun = true; break;
                case WeaponId.Rifle: hasRifle = true; break;
                case WeaponId.Smg: hasSmg = true; break;
                case WeaponId.Sniper: hasSniper = true; break;
                case WeaponId.M60: hasM60 = true; break;
                case WeaponId.Scar: hasScar = true; break;
            }
        }

        public int Reserve(WeaponId w)
        {
            switch (w)
            {
                case WeaponId.Shotgun: return shotgunReserve;
                case WeaponId.Rifle: return rifleReserve;
                case WeaponId.Smg: return smgReserve;
                case WeaponId.Sniper: return sniperReserve;
                case WeaponId.M60: return m60Reserve;
                case WeaponId.Scar: return scarReserve;
                case WeaponId.Pistol: return pistolReserve;
            }
            return 0;
        }

        public void SetReserve(WeaponId w, int v)
        {
            int c = Mathf.Clamp(v, 0, Mathf.Max(0, Balance.Weapons[(int)w].maxReserve));
            switch (w)
            {
                case WeaponId.Shotgun: shotgunReserve = c; break;
                case WeaponId.Rifle: rifleReserve = c; break;
                case WeaponId.Smg: smgReserve = c; break;
                case WeaponId.Sniper: sniperReserve = c; break;
                case WeaponId.M60: m60Reserve = c; break;
                case WeaponId.Scar: scarReserve = c; break;
                case WeaponId.Pistol: pistolReserve = c; break;
            }
        }

        public int Level(string id)
        {
            switch (id)
            {
                case "armor": return upArmor;
                case "damage": return upDamage;
                case "firerate": return upFireRate;
                case "maxhealth": return upMaxHealth;
                case "reload": return upReload;
                case "move": return upMove;
                default: return 0;
            }
        }

        public void LevelUp(string id)
        {
            switch (id)
            {
                case "armor": upArmor++; break;
                case "damage": upDamage++; break;
                case "firerate": upFireRate++; break;
                case "maxhealth": upMaxHealth++; break;
                case "reload": upReload++; break;
                case "move": upMove++; break;
            }
        }

        public void AddCredits(int amount)
        {
            credits = Mathf.Max(0, credits + amount);
            if (amount > 0) creditsEarnedTotal += amount;
        }

        // ----------------------------------------------------------------- save
        static string PathSave => Path.Combine(Application.persistentDataPath, "save.json");

        public static bool HasSave() => Load() != null;

        public static RunState Load()
        {
            try
            {
                if (!File.Exists(PathSave)) return null;
                var r = JsonUtility.FromJson<RunState>(File.ReadAllText(PathSave));
                if (r == null || r.version != 1 || r.nextMission < 1 || r.nextMission > 3) throw new Exception("save tidak valid");
                return r;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[DeadZone] Save rusak, dipindah ke save.bak: " + e.Message);
                try { File.Copy(PathSave, PathSave.Replace(".json", ".bak"), true); File.Delete(PathSave); } catch { }
                return null;
            }
        }

        public void Save()
        {
            try
            {
                var tmp = PathSave + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(this, true));
                if (File.Exists(PathSave)) File.Delete(PathSave);
                File.Move(tmp, PathSave); // tulis ke file sementara lalu ganti: aman bila crash
            }
            catch (Exception e) { Debug.LogError("[DeadZone] Gagal menyimpan: " + e.Message); }
        }

        public static void DeleteSave()
        {
            try { if (File.Exists(PathSave)) File.Delete(PathSave); } catch { }
        }
    }

    // Pengaturan disimpan di PlayerPrefs (GDD 28.2).
    public static class Settings
    {
        public static int Master { get => PlayerPrefs.GetInt("dz_master", 80); set { PlayerPrefs.SetInt("dz_master", Mathf.Clamp(value, 0, 100)); Changed(); } }
        public static int Music { get => PlayerPrefs.GetInt("dz_music", 70); set { PlayerPrefs.SetInt("dz_music", Mathf.Clamp(value, 0, 100)); Changed(); } }
        public static int Sfx { get => PlayerPrefs.GetInt("dz_sfx", 85); set { PlayerPrefs.SetInt("dz_sfx", Mathf.Clamp(value, 0, 100)); Changed(); } }
        public static bool Shake { get => PlayerPrefs.GetInt("dz_shake", 1) == 1; set { PlayerPrefs.SetInt("dz_shake", value ? 1 : 0); Changed(); } }
        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt("dz_full", 1) == 1;
            set { PlayerPrefs.SetInt("dz_full", value ? 1 : 0); Screen.fullScreen = value; Changed(); }
        }

        // ---- grafis (diterapkan oleh PostFX.Apply)
        public static readonly int[] FpsOpt = { 30, 60, 90, 120, 144, 240, -1 };         // -1 = tanpa batas
        public static readonly float[] ScaleOpt = { 0.5f, 0.67f, 0.75f, 0.85f, 1f };      // resolusi render dunia 3D
        public static readonly string[] AaOpt = { "OFF", "FXAA", "SMAA" };
        public static readonly string[] LightName = { "NORMAL", "TINGGI", "ULTRA" };
        public static readonly float[] LightOpt = { 0.5f, 0.75f, 1f };                    // resolusi cahaya & bayangan terhadap resolusi 3D
        static int Idx(string k, int def, int n) => Mathf.Clamp(PlayerPrefs.GetInt(k, def), 0, n - 1);
        static void SetIdx(string k, int v, int n) { PlayerPrefs.SetInt(k, ((v % n) + n) % n); Changed(); }
        public static int FpsIndex { get => Idx("dz_fps", 3, FpsOpt.Length); set => SetIdx("dz_fps", value, FpsOpt.Length); }
        public static bool VSync { get => PlayerPrefs.GetInt("dz_vsync", 1) == 1; set { PlayerPrefs.SetInt("dz_vsync", value ? 1 : 0); Changed(); } }
        public static int ScaleIndex { get => Idx("dz_rscale", ScaleOpt.Length - 1, ScaleOpt.Length); set => SetIdx("dz_rscale", value, ScaleOpt.Length); }
        public static int AaIndex { get => Idx("dz_aa", 2, AaOpt.Length); set => SetIdx("dz_aa", value, AaOpt.Length); }
        public static int LightIndex { get => Idx("dz_light", AutoLight, LightOpt.Length); set => SetIdx("dz_light", value, LightOpt.Length); }
        // bawaan: kartu grafis terpisah langsung ULTRA; grafis bawaan prosesor (Intel Iris/UHD, Radeon Graphics) tetap NORMAL supaya lancar
        static int autoLight = -1;
        static int AutoLight
        {
            get
            {
                if (autoLight >= 0) return autoLight;
                string g = (SystemInfo.graphicsDeviceName ?? "").ToLowerInvariant();
                bool weak = g.Contains("intel") && !g.Contains("arc") || g.Contains("radeon(tm) graphics") || g.Contains("radeon graphics") || g.Contains("vega") || SystemInfo.graphicsMemorySize < 1500;
                return autoLight = weak ? 0 : 2;
            }
        }
        public static int Brightness { get => PlayerPrefs.GetInt("dz_bright", 50); set { PlayerPrefs.SetInt("dz_bright", Mathf.Clamp(value, 0, 100)); Changed(); } }
        public static bool Bloom { get => PlayerPrefs.GetInt("dz_bloom", 1) == 1; set { PlayerPrefs.SetInt("dz_bloom", value ? 1 : 0); Changed(); } }
        public static bool FilmFx { get => PlayerPrefs.GetInt("dz_film", 1) == 1; set { PlayerPrefs.SetInt("dz_film", value ? 1 : 0); Changed(); } }
        public static bool ShowFps { get => PlayerPrefs.GetInt("dz_showfps", 0) == 1; set { PlayerPrefs.SetInt("dz_showfps", value ? 1 : 0); Changed(); } }

        public static event Action OnChanged;
        internal static void ResetStatics() { OnChanged = null; }
        static void Changed() { PlayerPrefs.Save(); OnChanged?.Invoke(); }
    }
}
