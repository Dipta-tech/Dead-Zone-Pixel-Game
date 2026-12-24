using System;
using System.Collections;
using UnityEngine;

namespace DeadZone
{
    public enum GameState { Boot, MainMenu, Armory, Briefing, Playing, Paused, MissionComplete, GameOver, Victory, Inventory }

    // Titik masuk game dan satu-satunya sumber state (GDD 27.2 GameStateManager).
    // Dibuat otomatis saat scene apa pun dimuat, jadi cukup tekan Play di SampleScene.
    public class Game : MonoBehaviour
    {
        public static Game I;
        internal static void ResetStatics() { I = null; }
        public GameState State { get; private set; } = GameState.Boot;
        public RunState run;
        RunState snapshot;
        public Level level;
        public Mission mission;
        Transform worldRoot;
        public Transform WorldRoot => worldRoot;
        public event Action<GameState, GameState> OnStateChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I) return;
            var go = new GameObject("DEAD ZONE");
            DontDestroyOnLoad(go);
            I = go.AddComponent<Game>();
            I.Init();
        }

        void Init()
        {
            Application.targetFrameRate = Settings.FpsOpt[Settings.FpsIndex]; // diatur di menu Settings (PostFX.Apply)
            QualitySettings.vSyncCount = Settings.VSync ? 1 : 0;
            Physics2D.gravity = Vector2.zero;
            var job = Physics2D.jobOptions; job.useMultithreading = true; Physics2D.jobOptions = job; // serbuan ratusan zombie dibagi ke beberapa inti prosesor
            for (int a = 8; a <= 13; a++) Physics2D.IgnoreLayerCollision(Layers.Trigger, a, a != Layers.Player);
#if UNITY_EDITOR
            Application.runInBackground = true; // agar bisa diuji saat Editor tidak fokus
#else
            Screen.fullScreen = Settings.Fullscreen;
#endif
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // Diagnosa: error build ditulis ke Builds/macOS/DeadZone_log.txt (di samping DeadZone.app)
            var logPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../DeadZone_log.txt"));
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type == LogType.Log) return;
                try { System.IO.File.AppendAllText(logPath, "[" + type + "] " + msg + "\n" + stack + "\n"); } catch { }
            };
#endif
            LightKit.Capture();
            var rig = CameraRig.Setup();
            DontDestroyOnLoad(rig.gameObject);
            PostFX.Setup(rig.cam);
            AudioManager.Create(transform);
            AudioManager.I.listener = rig.ears;
            FX.Create(transform);
            worldRoot = new GameObject("World").transform;
            worldRoot.SetParent(transform, false);
            UIRoot.Create(transform);
            ShowMainMenu();
        }

        void SetState(GameState s)
        {
            var old = State;
            State = s;
            bool playing = s == GameState.Playing;
            Cursor.visible = !playing;
            Cursor.lockState = playing ? CursorLockMode.Confined : CursorLockMode.None;
            Time.timeScale = playing ? 1f : 0f;
            AudioManager.I.PauseWorld(!playing);
            OnStateChanged?.Invoke(old, s);
        }

        public void Delay(float seconds, Action a) => StartCoroutine(DelayCo(seconds, a));

        IEnumerator DelayCo(float s, Action a)
        {
            yield return new WaitForSeconds(s);
            a?.Invoke();
        }

        void ClearWorld()
        {
            MenuWorld.Hide(); // latar 3D lobby (kalau ada) dibuang sekarang, bukan di akhir frame
            foreach (Transform c in worldRoot) Destroy(c.gameObject);
            level = null; mission = null;
            FX.I.Clear();
            CameraRig.I.target = null;
            AudioManager.I.Ambience(false);
            StartCoroutine(FreeUnused());
        }

        // mesh bayangan & tile milik misi lama dibuang, supaya memori tidak menumpuk setiap ganti misi
        IEnumerator FreeUnused()
        {
            yield return null; // tunggu objek misi lama benar-benar terhapus
            yield return Resources.UnloadUnusedAssets();
        }

        // ------------------------------------------------------------ alur
        public void ShowMainMenu()
        {
            ClearWorld();
            SetState(GameState.MainMenu);
            AudioManager.I.PlayMusic("mus_menu");
            UIRoot.I.ShowMainMenu();
        }

        public void NewGame()
        {
            run = new RunState();
            run.Save();
            IntroCutscene.Play(ShowArmory); // cutscene pembuka Chapter 1, lalu persiapan misi
        }

        public void Continue()
        {
            var saved = RunState.Load();
            if (saved == null) { UIRoot.I.ShowNoSave(); return; }
            if (saved.nextMission > Balance.LastMission) { UIRoot.I.ShowComingSoon(saved.nextMission); return; } // chapter terakhir tamat, lanjutannya belum dibuat
            run = saved;
            if (run.nextMission == 2) { StartChapter2(); return; }
            ShowArmory();
        }

        public void ShowArmory()
        {
            ClearWorld();
            SetState(GameState.Armory);
            AudioManager.I.PlayMusic("mus_armory");
            UIRoot.I.ShowArmory();
        }

        public void StartMission()
        {
            snapshot = run.Clone();
            Build(run.nextMission);
            SetState(GameState.Briefing);
            AudioManager.I.PlayMusic("mus_armory");
            UIRoot.I.ShowBriefing(run.nextMission, level.data);
        }

        // Chapter 2: langsung sesudah chapter 1 tamat. Mulai lagi dengan pistol saja (upgrade & kredit tetap), adegan helikopter
        // mendarat di atap rumah sakit, lalu bermain (tanpa toko senjata & layar briefing).
        public void StartChapter2()
        {
            run.nextMission = 2;
            run.hasShotgun = run.hasRifle = run.hasSmg = run.hasSniper = run.hasM60 = run.hasScar = false;
            run.shotgunReserve = run.rifleReserve = run.smgReserve = run.sniperReserve = run.m60Reserve = run.scarReserve = 0;
            run.pistolReserve = Mathf.Max(run.pistolReserve, 200); run.grenades = Balance.StartGrenades;
            run.Save();
            snapshot = run.Clone();
            HospitalLift.ReachedFloor = false;
            Build(2);
            SetState(GameState.Playing);
            Chapter2Intro.Play();
        }

        void Build(int n)
        {
            ClearWorld();
            level = Level.Build(n, worldRoot);
            mission = level.gameObject.AddComponent<Mission>();
            mission.Init(n, level);
            CameraRig.I.target = level.player.transform;
            CameraRig.I.bounds = new Rect(0, 0, level.W, level.H);
            CameraRig.I.Snap(level.player.transform.position);
        }

        public void BeginPlay()
        {
            SetState(GameState.Playing);
            AudioManager.I.PlayMusic("mus_mission", true);
            AudioManager.I.Ambience(true);
            UIRoot.I.ShowHUD();
            HUD.I?.Banner("SIAP TEMPUR!", UIKit.Amber);
            if (mission.number == 1) HUD.I?.ShowControls();
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            SetState(GameState.Paused);
            UIRoot.I.ShowPause();
        }

        // TAB: inventory menjeda game (seperti pause) dan bisa ditutup dengan TAB/Esc.
        public void OpenInventory()
        {
            if (State != GameState.Playing || !Player.I || Player.I.Dead) return;
            SetState(GameState.Inventory);
            AudioManager.I.Play("sfx_ui_click", 0.8f, 0f);
            UIRoot.I.ShowInventory();
        }

        public void CloseInventory()
        {
            if (State != GameState.Inventory) return;
            SetState(GameState.Playing);
            UIRoot.I.ShowHUD();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            SetState(GameState.Playing);
            UIRoot.I.ShowHUD();
        }

        public void Retry()
        {
            run = snapshot.Clone();
            snapshot = run.Clone();
            Build(run.nextMission);
            BeginPlay();
            if (level.Hospital) Chapter2Intro.Retry();
        }

        public void MissionComplete(MissionResult r)
        {
            run.nextMission = Mathf.Min(4, r.number + 1);
            if (r.number < 3) run.Save(); else RunState.DeleteSave(); // misi 3 = akhir cerita
            SetState(GameState.MissionComplete);
            AudioManager.I.PlayMusic("mus_victory");
            UIRoot.I.ShowMissionComplete(r);
        }

        public void AfterMissionComplete(MissionResult r)
        {
            if (r.number >= 3) ShowVictory();
            else if (r.number == 1 && Balance.LastMission >= 2) StartChapter2(); // chapter 1 tamat: langsung adegan chapter 2
            else if (r.number >= Balance.LastMission) ShowMainMenu();
            else ShowArmory();
        }

        void ShowVictory()
        {
            ClearWorld();
            SetState(GameState.Victory);
            RunState.DeleteSave();
            AudioManager.I.PlayMusic("mus_menu");
            UIRoot.I.ShowVictory(run);
        }

        public void ShowGameOver(MissionResult r)
        {
            if (State != GameState.Playing) return;
            SetState(GameState.GameOver);
            AudioManager.I.PlayMusic("mus_gameover");
            UIRoot.I.ShowGameOver(r);
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            if (IntroCutscene.Active || Chapter2Intro.Active) return; // Esc/Spasi dipakai untuk melewati cutscene
            if (Controls.Pause)
            {
                if (State == GameState.Playing) Pause();
                else if (State == GameState.Paused) UIRoot.I.Back();
                else UIRoot.I.Back();
            }
            if (State == GameState.Briefing && (Controls.Confirm)) BeginPlay();
            if (Controls.Inventory)
            {
                if (State == GameState.Playing) OpenInventory();
                else if (State == GameState.Inventory) CloseInventory();
            }
        }
    }
}
