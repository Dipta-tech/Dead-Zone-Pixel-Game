using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using K = DeadZone.CutsceneKit;

namespace DeadZone
{
    // Cutscene pembuka Chapter 1 (NEW GAME -> MAIN, sebelum persiapan misi), sekitar 23 detik, dimainkan DI DUNIA GAME 3D:
    // peta kota Chapter 1 yang asli (gedung, lampu jalan, mobil) dengan kamera sinematik, set lab dibangun di luar peta,
    // zombie memakai animasi v3 asli, pemain memakai rangka game berkemeja putih (SoldierLook.Exec).
    //  1 kota malam + judul   2 lab: subjek uji kejang, tabung retak lalu pecah   3 kabur ke mobil di jalan tol, dikejar runner
    //  4 mobil melindas zombie lalu menghantam barikade bangkai mobil   5 terpojok, pisau lipat dari saku   6 gerombolan menerjang
    //  -> layar hitam   7 DEADZONE / CHAPTER 1
    // Musik Audio/mus_intro.wav digubah tepat pada detik-detik di bawah (Tools/audio/IntroScore.cs). Tekan dua kali untuk melewati.
    [DefaultExecutionOrder(10000)] // kamera diatur SETELAH CameraRig
    public class IntroCutscene : MonoBehaviour
    {
        // ---- detik adegan (samakan dengan IntroScore.cs bila diubah)
        public const float Lab = 5.5f, Crack = 9.0f, Burst = 10.5f, Run = 12.5f, Door = 15.5f, Drive = 15.9f, Crash = 18.7f,
            Cornered = 19.9f, Knife = 24.0f, Lunge = 26.0f, Black = 26.7f, Title = 27.5f, Chapter = 28.6f, End = 35.0f;

        // narasi singkat di bawah layar (mulai, selesai, teks); diketik huruf demi huruf
        static readonly (float a, float b, string s)[] Lines =
        {
            (Burst + 0.3f, Run - 0.1f, "SUBJEK 07 LEPAS KENDALI."),
            (Run + 0.3f, Door - 0.1f, "DALAM SATU MALAM, VIRUS MENYEBAR KE SELURUH KOTA."),
            (Drive + 0.2f, Crash - 0.1f, "SATU-SATUNYA JALAN KELUAR: JALAN TOL."),
            (Cornered + 0.5f, Knife - 0.3f, "JALAN BUNTU. TIDAK ADA TEMPAT LARI."),
        };

        // ---- tempat (unit dunia peta Chapter 1; set lab di luar peta)
        const float LaneY = 118f;                                        // jalan tol R9
        static readonly Vector2 LabAt = new Vector2(-80f, 60f);
        static readonly Vector2 RunFrom = new Vector2(99f, LaneY - 0.6f), DoorAt = new Vector2(110.3f, LaneY - 0.3f);
        static readonly Vector2 CarStart = new Vector2(111.6f, LaneY + 0.45f), HeroCorner = new Vector2(147.0f, LaneY - 2.0f);

        public static bool Active { get; private set; }
        public static void ResetStatics() { Active = false; }

        public static void Play(Action done)
        {
            MenuWorld.Hide(); // latar 3D lobby dibuang dulu (cutscene membangun petanya sendiri)
            var go = new GameObject("IntroCutscene"); DontDestroyOnLoad(go);
            var c = go.AddComponent<IntroCutscene>(); c.done = done; c.BuildUi();
            c.StartCoroutine(c.Begin());
        }

        Action done;
        AudioSource src; float T, clock; bool running;
        readonly HashSet<string> fired = new HashSet<string>();
        // UI
        Image fade, flash, tPlace, tDate, tLab, tDead, tChap, tGlow; RawImage grain; Text hint, caption;
        Image skipBar, skipBack; float skipK; // tahan spasi untuk melewati: bar terisi selama ditahan
        float hintT, flashA, flashDecay = 3f; Color flashC = Color.white;
        // dunia
        Transform root, camFocus; Level level; Light2D global, heroLight, tubeLight, fill, screenLight; Light2D[] alarms, heads; SpriteRenderer[] headGlow;
        float globalBase; bool savedTilted; float savedTilt;
        Vector2 camF, camVel; float camH = 13.5f, camTilt = 34f, camRoll, shakeAmp, shakeT, shakeDur;
        // pemeran
        CutHero hero; CutZombie subject; CutShards shards; GameObject car;
        readonly List<CutZombie> chasers = new List<CutZombie>(), roadZ = new List<CutZombie>(), horde = new List<CutZombie>(), extras = new List<CutZombie>();
        SpriteRenderer tubeBack, tubeFront, spill;
        float carX, carSpeed, crashK; int heartN;

        static float MusicVol => Settings.Master / 100f * Settings.Music / 100f;

        // ------------------------------------------------------------ UI di atas dunia: garis sinematik, judul, kilat, butiran film
        void BuildUi()
        {
            Active = true;
            var cv = gameObject.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 500;
            var sc = gameObject.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            var block = K.Stretch("Block", transform, new Color(0, 0, 0, 0)); block.raycastTarget = true; // menahan klik ke menu di belakang
            var vig = K.Stretch("Vignette", transform, new Color(0, 0, 0, 0.7f)); vig.sprite = Vig();
            grain = new GameObject("Grain", typeof(RectTransform)).AddComponent<RawImage>(); grain.transform.SetParent(transform, false);
            var grt = grain.rectTransform; grt.anchorMin = Vector2.zero; grt.anchorMax = Vector2.one; grt.offsetMin = grt.offsetMax = Vector2.zero;
            grain.texture = Noise(); grain.color = new Color(1, 1, 1, 0.05f); grain.raycastTarget = false;
            foreach (var top in new[] { true, false }) // layar lebar 2,35:1
            {
                var b = K.Img(top ? "BarTop" : "BarBot", transform, null, new Vector2(0.5f, top ? 1f : 0f), Vector2.zero, new Vector2(0.5f, top ? 1f : 0f));
                b.color = Color.black; b.rectTransform.sizeDelta = new Vector2(4000, 128);
            }
            var mid = new Vector2(0.5f, 0.5f);
            tPlace = K.Img("Place", transform, K.Spr("t_place"), mid, new Vector2(0, 70), mid, 0.62f);
            tDate = K.Img("Date", transform, K.Spr("t_date"), mid, new Vector2(0, -30), mid, 0.62f);
            tLab = K.Img("Lab", transform, K.Spr("t_lab"), new Vector2(0.5f, 0f), new Vector2(0, 150), new Vector2(0.5f, 0f), 0.6f);
            fade = K.Stretch("Fade", transform, Color.black);
            flash = K.Stretch("Flash", transform, new Color(1, 1, 1, 0));
            tGlow = K.Img("BloodGlow", transform, K.Soft, mid, new Vector2(0, 60), mid, 1f); tGlow.rectTransform.sizeDelta = new Vector2(2000, 760); tGlow.color = new Color(0.55f, 0f, 0f, 0f);
            tDead = K.Img("DeadZone", transform, K.Spr("t_deadzone"), mid, new Vector2(0, 70), mid, 0.6f);
            // darah di bawah huruf mengalir turun: gambar dibuka dari atas (huruf tampil dulu, tetesannya menyusul)
            tDead.type = Image.Type.Filled; tDead.fillMethod = Image.FillMethod.Vertical; tDead.fillOrigin = (int)Image.OriginVertical.Top; tDead.fillAmount = 0.7f;
            tChap = K.Img("Chapter", transform, K.Spr("t_chapter"), mid, new Vector2(0, -200), mid, 0.75f);
            foreach (var im in new[] { tPlace, tDate, tLab, tDead, tChap, tGlow }) Alpha(im, 0f);
            var cr = K.Node("Caption", transform, new Vector2(0f, 0f), new Vector2(150, 150), new Vector2(1600, 50), new Vector2(0f, 0f));
            caption = cr.gameObject.AddComponent<Text>(); caption.font = UIKit.SmoothFont; caption.fontSize = 32; caption.alignment = TextAnchor.LowerLeft; caption.raycastTarget = false;
            caption.color = new Color(0.9f, 0.9f, 0.86f, 0f); caption.horizontalOverflow = HorizontalWrapMode.Overflow;
            var csh = cr.gameObject.AddComponent<Shadow>(); csh.effectColor = new Color(0, 0, 0, 0.9f); csh.effectDistance = new Vector2(2, -2);
            var rt = K.Node("Hint", transform, new Vector2(1f, 0f), new Vector2(-40, 30), new Vector2(800, 40), new Vector2(1f, 0f));
            hint = rt.gameObject.AddComponent<Text>(); hint.font = UIKit.SmoothFont; hint.fontSize = 22; hint.alignment = TextAnchor.LowerRight; hint.raycastTarget = false;
            hint.text = "TAHAN SPASI UNTUK MELEWATI"; hint.color = new Color(1, 1, 1, 0); hint.horizontalOverflow = HorizontalWrapMode.Overflow;
            var br = K.Node("SkipBack", transform, new Vector2(1f, 0f), new Vector2(-40, 22), new Vector2(300, 4), new Vector2(1f, 0f));
            skipBack = br.gameObject.AddComponent<Image>(); skipBack.raycastTarget = false; skipBack.color = new Color(1, 1, 1, 0);
            var bf = K.Node("SkipBar", transform, new Vector2(1f, 0f), new Vector2(-40, 22), new Vector2(300, 4), new Vector2(1f, 0f));
            skipBar = bf.gameObject.AddComponent<Image>(); skipBar.raycastTarget = false; skipBar.color = new Color(1f, 0.82f, 0.4f, 0f);
            skipBar.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f)); skipBar.type = Image.Type.Filled; skipBar.fillMethod = Image.FillMethod.Horizontal; skipBar.fillOrigin = (int)Image.OriginHorizontal.Left; skipBar.fillAmount = 0f;
        }

        IEnumerator Begin()
        {
            AudioManager.I?.StopMusic(); AudioManager.I?.Ambience(false);
            UIRoot.I?.Blank();
            yield return null; // layar hitam tampil dulu, baru peta dibangun (butuh sekejap)
            try { BuildWorld(); }
            catch (Exception e) { Debug.LogException(e); Finish(); yield break; }
            Time.timeScale = 1f; // menu memakai timeScale 0: tanpa ini api, darah & kedip lampu peta membeku
            yield return null;
            var clip = Resources.Load<AudioClip>("Audio/mus_intro");
            src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.loop = false; src.spatialBlend = 0f; src.clip = clip; src.volume = MusicVol;
            if (clip) src.Play(); else Debug.LogWarning("Cutscene: Audio/mus_intro tidak ditemukan, adegan berjalan tanpa musik");
            running = true; hintT = 4f; // petunjuk "TAHAN SPASI" tampil di awal cutscene
        }

        // ------------------------------------------------------------ dunia: peta Chapter 1 + set lab + pemeran
        void BuildWorld()
        {
            root = new GameObject("IntroWorld").transform;
            if (Game.I) root.SetParent(Game.I.WorldRoot, false);
            level = Level.Build(1, root);
            // tokoh-tokoh misi disembunyikan; pemeran cutscene dibuat sendiri
            foreach (var m in level.GetComponentsInChildren<MonoBehaviour>(true))
                if (m is Enemy || m is Survivor || m is Boss || m is Player || m is Pickup) m.gameObject.SetActive(false); // senjata & barang pungutan juga disembunyikan (cuma latar)
            foreach (var tr in level.GetComponentsInChildren<Transform>(true)) if (tr.name == "GunCrate") tr.gameObject.SetActive(false); // peti bertulisan M60
            ClearPath(new Rect(86f, LaneY - 5f, 72f, 10f));
            foreach (var l in level.GetComponentsInChildren<Light2D>(true)) if (l.lightType == Light2D.LightType.Global) { global = l; break; }
            if (global) { globalBase = global.intensity * 2.0f; global.intensity = globalBase; }
            shards = new CutShards(root);
            BuildLab(); BuildRoad();
            hero = CutHero.Make(root, new Vector2(LabAt.x + 3.4f, LabAt.y + 1.65f)); hero.left = true;
            heroLight = Point("HeroLight", hero.transform.position, 4.2f, 0.6f, new Color(0.8f, 0.86f, 1f));
            camFocus = new GameObject("CutCamFocus").transform; camFocus.SetParent(root, false);
            savedTilt = View.TiltDeg; savedTilted = View.Tilted; if (!savedTilted) View.Tilted = true;
            if (CameraRig.I) { CameraRig.I.bounds = new Rect(0, 0, 0, 0); CameraRig.I.target = camFocus; }
            camF = new Vector2(72f, 104f); camH = 46f; camTilt = 26f;
        }

        // benda penghalang kecil di jalur mobil & orang (peti, tong, bangkai mobil) disingkirkan
        void ClearPath(Rect r)
        {
            foreach (var col in level.GetComponentsInChildren<Collider2D>(true))
            {
                if (!col || col.isTrigger || col.gameObject == level.gameObject) continue;
                var b = col.bounds; if (b.size.x > 9f || b.size.y > 9f) continue;
                if (r.Contains(new Vector2(b.center.x, b.center.y))) col.gameObject.SetActive(false);
            }
        }

        Light2D Point(string n, Vector2 at, float radius, float intensity, Color c)
        {
            var l = LightKit.Make(n, root, Light2D.LightType.Point);
            l.transform.position = at; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * 0.1f;
            l.falloffIntensity = 0.65f; l.intensity = intensity; l.color = c;
            return l;
        }

        void BuildLab()
        {
            var L = LabAt;
            var floor = Art.MakeSprite("LabFloor", root, K.World("lab_floor", 64f, new Vector2(0.5f, 0.5f)), Order.Floor + 2, Art.Lit);
            floor.transform.position = new Vector3(L.x, L.y + 2f, 0f);
            var wall = K.Stand("LabWall", root, K.World("lab_wall", 128f, new Vector2(0.5f, 0f)), new Vector3(L.x, L.y + 5.4f, 0f), Order.Wall, Art.LitStand);
            Art.MakeSprite("LabWallGlow", wall.transform, K.World("lab_wall_glow", 128f, new Vector2(0.5f, 0f)), Order.Wall + 1, Art.Additive);
            var tube = new Vector3(L.x - 0.8f, L.y + 3.0f, 0f);
            tubeBack = K.Stand("TubeBack", root, K.World("tube_back", 265f, new Vector2(0.5f, 0f)), tube, 6, Art.LitStand);
            tubeFront = K.Stand("TubeFront", root, K.World("tube_front", 265f, new Vector2(0.5f, 0f)), tube, 8, Art.LitStand);
            var con = K.Stand("Console", root, K.World("console", 265f, new Vector2(0.5f, 0f)), new Vector3(L.x + 3.4f, L.y + 2.6f, 0f), 4, Art.LitStand);
            Art.MakeSprite("ConsoleGlow", con.transform, K.World("console_glow", 265f, new Vector2(0.5f, 0f)), 5, Art.Additive);
            spill = Art.MakeSprite("Spill", root, K.Soft, Order.Floor + 3, Art.Lit);
            spill.transform.position = tube + new Vector3(0.6f, -0.9f, 0f); spill.color = new Color(0.12f, 0.32f, 0.27f, 0.6f); spill.transform.localScale = Vector3.zero;
            // subjek uji di dalam tabung: berdiri di alas (0,53 unit), berwarna kehijauan karena cairan
            subject = CutZombie.Make(root, "walker", 5, tube); subject.lift = 0.53f; subject.order = 7; subject.faceLeft = false; subject.tint = new Color(0.72f, 1f, 0.88f);
            alarms = new Light2D[3]; float[] ax = { -6.44f, 0.98f, 4.19f };
            for (int i = 0; i < 3; i++) alarms[i] = Point("Alarm", new Vector2(L.x + ax[i], L.y + 4.6f), 6.5f, 0f, new Color(1f, 0.1f, 0.06f));
            tubeLight = Point("TubeLight", new Vector2(tube.x, tube.y - 0.4f), 3.2f, 1.1f, new Color(0.3f, 1f, 0.85f));
            fill = Point("LabFill", new Vector2(L.x + 1.5f, L.y + 1f), 10f, 0.5f, new Color(0.65f, 0.75f, 1f));
            screenLight = Point("Screens", new Vector2(L.x + 3.4f, L.y + 2.2f), 2.6f, 0.7f, new Color(0.4f, 1f, 0.7f));
        }

        void BuildRoad()
        {
            car = CarModel.Create(root, "IntroCar", CarModel.Grey, CarStart, 0f);
            Strip(car);
            heads = new Light2D[2]; headGlow = new SpriteRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;
                var l = LightKit.Make("Headlight", car.transform, Light2D.LightType.Point);
                l.transform.localPosition = new Vector3(1.35f, s * 0.42f, 0f); l.transform.localRotation = Quaternion.Euler(0, 0, -90f);
                l.pointLightOuterRadius = 11f; l.pointLightInnerRadius = 0.5f; l.pointLightOuterAngle = 62f; l.pointLightInnerAngle = 18f;
                l.falloffIntensity = 0.55f; l.intensity = 0f; l.color = new Color(1f, 0.95f, 0.82f); heads[i] = l;
                var g = Art.MakeSprite("HeadGlow", car.transform, K.Soft, Order.Fx, Art.Additive);
                g.transform.localPosition = new Vector3(1.47f, s * 0.45f, -0.42f); g.transform.localScale = Vector3.one * 0.7f; g.color = new Color(1f, 0.95f, 0.8f, 0f); headGlow[i] = g;
            }
            var tail = LightKit.Make("Taillight", car.transform, Light2D.LightType.Point);
            tail.transform.localPosition = new Vector3(-1.5f, 0f, 0f); tail.pointLightOuterRadius = 1.8f; tail.intensity = 0.7f; tail.color = new Color(1f, 0.1f, 0.06f);
            // barikade bangkai mobil di ujung jalan tol
            Strip(CarModel.CreateWreck(root, new Vector2(150.7f, LaneY + 0.4f), 84f, 1));
            Strip(CarModel.CreateWreck(root, new Vector2(151.2f, LaneY - 2.4f), 102f, 2));
            Strip(CarModel.Create(root, "BurntVan", CarModel.BurntVan, new Vector2(151.6f, LaneY + 3.3f), 76f));
            // pengejar & zombie di jalan
            int[] rs = { 0, 2, 3 }; Vector2[] rp = { new Vector2(93.5f, LaneY - 0.4f), new Vector2(92.2f, LaneY + 0.5f), new Vector2(90.6f, LaneY - 1.2f) };
            for (int i = 0; i < 3; i++) chasers.Add(CutZombie.Make(root, "runner", rs[i], rp[i]));
            Vector2[] wp = { new Vector2(103.5f, LaneY + 3.4f), new Vector2(106f, LaneY - 3.3f), new Vector2(100.5f, LaneY + 4.6f) };
            for (int i = 0; i < 3; i++) extras.Add(CutZombie.Make(root, "walker", 3 + i * 3, wp[i]));
            roadZ.Add(CutZombie.Make(root, "walker", 2, new Vector2(128f, LaneY + 0.75f)));
            roadZ.Add(CutZombie.Make(root, "runner", 1, new Vector2(137f, LaneY + 0.3f)));
            foreach (var z in roadZ) z.faceLeft = true;
        }

        static void Strip(GameObject go)
        {
            if (!go) return;
            foreach (var c in go.GetComponents<Collider2D>()) Destroy(c);
            var rb = go.GetComponent<Rigidbody2D>(); if (rb) Destroy(rb);
        }

        // ------------------------------------------------------------ waktu
        void Update()
        {
            if (!running) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            clock = src && src.clip && src.isPlaying ? Mathf.Max(clock, (float)src.timeSamples / src.clip.frequency) : clock + dt;
            T = clock;
            // lewati: TAHAN spasi ~1,2 dtk (bar terisi); lepas = bar turun lagi. Tombol lain hanya memunculkan petunjuknya.
            float ud = Time.unscaledDeltaTime;
            hintT -= ud;
            if (Controls.Pause || Controls.Confirm || Controls.FirePressed) hintT = 3f;
            bool hold = Controls.SpaceHeld;
            if (hold) hintT = Mathf.Max(hintT, 1f);
            skipK = Mathf.Clamp01(skipK + (hold ? ud / 1.2f : -ud * 2f));
            if (skipK >= 1f) { Finish(); return; }
            float ha = Mathf.Clamp01(hintT) * 0.75f;
            hint.color = new Color(1, 1, 1, ha);
            skipBack.color = new Color(1, 1, 1, ha * 0.25f); skipBar.color = new Color(1f, 0.82f, 0.4f, Mathf.Max(ha, skipK > 0f ? 0.9f : 0f)); skipBar.fillAmount = skipK;
            if (T >= End) { Finish(); return; }

            if (T < Lab) Aerial(); else if (T < Run) LabShot(dt); else if (T < Cornered) Chase(dt); else if (T < Black) Corner(dt); else TitleCard();

            Caption();
            // pemeran & efek
            hero.Tick(dt);
            if (heroLight) heroLight.transform.position = hero.transform.position + new Vector3(0f, -0.3f, 0f);
            if (subject) subject.Tick(dt);
            foreach (var l in new[] { chasers, roadZ, horde, extras }) foreach (var z in l) if (z) z.Tick(dt);
            shards.Tick(dt);
            if (global) global.intensity = globalBase;
            flashA = Mathf.Max(0f, flashA - flashDecay * dt); flash.color = new Color(flashC.r, flashC.g, flashC.b, flashA);
            shakeT -= dt; grain.uvRect = new Rect(UnityEngine.Random.value, UnityEngine.Random.value, 7.5f, 4.2f);
            View.TiltDeg = camTilt; // sprite berdiri ikut sudut kamera
            if (src) src.volume = MusicVol * (1f - K.Seg(T, End - 1.0f, End));
        }

        void Caption()
        {
            string s = ""; float a = 0f;
            foreach (var l in Lines) if (T >= l.a && T < l.b) { int n = Mathf.Min(l.s.Length, (int)((T - l.a) * 34f)); s = "\u25A0  " + l.s.Substring(0, n); a = 1f - K.Seg(T, l.b - 0.35f, l.b); }
            caption.text = s; caption.color = new Color(0.9f, 0.9f, 0.86f, a);
        }

        bool Once(string k, float at) { if (T < at || fired.Contains(k)) return false; fired.Add(k); return true; }
        float Lightning(float at) { float u = T - at; return u < 0f || u > 0.45f ? 0f : (u < 0.06f ? 1f : u < 0.12f ? 0.2f : u < 0.18f ? 0.8f : Mathf.Exp(-(u - 0.18f) * 12f) * 0.6f); }
        static void Sfx(string key, float vol, float pitch = 1f) => AudioManager.I?.Play(key, vol, 0.03f, null, pitch);
        void Flash(Color c, float a, float decay) { flashC = c; flashA = Mathf.Max(flashA, a); flashDecay = decay; }
        void Shake(float amp, float dur) { if (!Settings.Shake) return; shakeAmp = amp; shakeDur = shakeT = dur; }
        static void Alpha(Image im, float a) { var c = im.color; c.a = a; im.color = c; }
        float In(float a, float b) => K.Ease(K.Seg(T, a, b));
        float InOut(float a, float b, float c, float d) => In(a, b) * (1f - In(c, d));

        // ------------------------------------------------------------ 1. kota malam dari atas, judul tempat & tanggal
        void Aerial()
        {
            float k = K.Seg(T, 0f, Lab);
            camF = Vector2.Lerp(new Vector2(72f, 104f), new Vector2(100f, 114f), K.Ease(k));
            camH = Mathf.Lerp(46f, 19f, K.EaseOut(k)); camTilt = Mathf.Lerp(26f, 36f, k); camRoll = Mathf.Lerp(-3f, 0f, k);
            Alpha(fade, Mathf.Max(1f - In(0f, 1.2f), In(Lab - 0.3f, Lab)));
            Alpha(tPlace, InOut(0.6f, 1.3f, Lab - 1.0f, Lab - 0.4f)); Alpha(tDate, InOut(1.2f, 1.8f, Lab - 1.0f, Lab - 0.4f));
            if (Once("thunder", 2.2f)) Sfx("sfx_explosion_2", 0.35f, 0.55f); // guntur jauh: suara saja, tanpa kilatan layar
        }

        // ------------------------------------------------------------ 2. lab: subjek kejang, tabung retak lalu pecah, pemain lari
        void LabShot(float dt)
        {
            var L = LabAt;
            if (Once("lab", Lab)) { Alpha(tPlace, 0f); Alpha(tDate, 0f); Sfx("sfx_ambush_alarm", 0.5f); camF = new Vector2(L.x + 1.2f, L.y + 2.3f); }
            Alpha(fade, 1f - In(Lab, Lab + 0.25f));
            Alpha(tLab, InOut(Lab + 0.4f, Lab + 0.9f, Crack - 0.5f, Crack - 0.1f));
            float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Sin((T - Lab) * Mathf.PI * 2f * 1.1f)), 2f);
            foreach (var a in alarms) a.intensity = 1.5f * pulse;
            subject.jitter = T < Burst ? Mathf.Lerp(0.15f, 1f, K.Seg(T, Lab, Burst)) : 0f;
            if (T < Burst) tubeLight.intensity = 1.1f * (T > Crack ? (Mathf.PerlinNoise(T * 20f, 0f) > 0.3f ? 1f : 0.25f) : 1f);
            if (Once("crack", Crack))
            {
                Sfx("sfx_hit_wall", 0.9f, 1.5f); Sfx("sfx_walker_attack", 0.7f); Shake(0.08f, 0.3f);
                shards.Burst(new Vector3(L.x - 0.8f, L.y + 2.95f, -1.4f), new Vector2(0.4f, -1f), 6, 2f, new Color(0.8f, 0.86f, 0.9f, 0.7f));
                subject.Attack();
            }
            if (Once("crackEnd", Crack + 0.45f)) subject.attack = false;
            if (Once("burst", Burst))
            {
                tubeFront.sprite = K.World("tube_broken", 265f, new Vector2(0.5f, 0f)); tubeBack.sprite = K.World("tube_back_dry", 265f, new Vector2(0.5f, 0f));
                shards.Burst(new Vector3(L.x - 0.8f, L.y + 2.9f, -1.3f), new Vector2(0.5f, -1f), 30, 4.5f, new Color(0.8f, 0.86f, 0.9f, 0.75f));
                Sfx("sfx_barrel_hit", 1f, 1.3f); Sfx("sfx_hit_wall", 1f, 0.8f); Sfx("sfx_runner_screech_1", 0.9f);
                Shake(0.22f, 0.5f);
                subject.order = int.MinValue; subject.tint = new Color(0.9f, 1f, 0.95f); subject.Attack();
                subject.vel = new Vector2(3.0f, -1.0f);
            }
            if (T >= Burst)
            {
                subject.lift = Mathf.MoveTowards(subject.lift, 0f, dt * 2.5f);
                tubeLight.intensity = Mathf.MoveTowards(tubeLight.intensity, 0f, dt * 3f);
                float s = K.EaseOut(K.Seg(T, Burst, Burst + 1.2f)); spill.transform.localScale = new Vector3(3.6f * s, 1.9f * s, 1f);
                if (T > Burst + 0.8f) { subject.attack = false; }
            }
            // pemain: mendekat & mengamati tabung, terhentak mundur, lalu kabur ke kanan
            if (T < Lab + 1.6f) { hero.vel = new Vector2(-0.5f, 0.03f); hero.left = true; } // mendekati tabung untuk mengamati
            else if (T < Burst + 0.15f) { hero.vel = Vector2.zero; hero.left = true; }
            else if (T < Burst + 0.45f) { hero.vel = new Vector2(0.9f, -0.3f); hero.left = true; }
            else { hero.vel = new Vector2(4.8f, -0.9f); hero.left = false; }
            // kamera: dorong pelan ke tabung, guncang saat pecah, lalu ikut pemain
            float pk = K.Ease(K.Seg(T, Lab, Burst));
            var want = Vector2.Lerp(new Vector2(L.x + 1.2f, L.y + 2.3f), new Vector2(L.x + 0.6f, L.y + 2.5f), pk);
            if (T > Burst + 0.5f) want.x = Mathf.Max(want.x, hero.transform.position.x - 1.0f);
            camF = Vector2.SmoothDamp(camF, want, ref camVel, 0.25f);
            camH = T < Burst ? Mathf.Lerp(7.8f, 6.0f, pk) : Mathf.Lerp(6.0f, 6.8f, K.Seg(T, Burst, Run)); camTilt = 40f; camRoll = Mathf.Lerp(0f, 2f, pk);
        }

        // ------------------------------------------------------------ 3-4. jalan tol: lari ke mobil, mobil melaju, melindas, menabrak
        float CarX(float t)
        {
            float u = t - Drive; if (u <= 0f) return CarStart.x;
            const float a = 12f, vmax = 18f; float t1 = vmax / a;
            return CarStart.x + (u < t1 ? 0.5f * a * u * u : 0.5f * a * t1 * t1 + vmax * (u - t1));
        }

        void Chase(float dt)
        {
            if (Once("road", Run))
            {
                Alpha(tLab, 0f); subject.gameObject.SetActive(false);
                foreach (var a in alarms) a.intensity = 0f;
                hero.transform.position = RunFrom; hero.left = false; hero.aim = false;
                AudioManager.I?.Ambience(true); Sfx("sfx_runner_screech_2", 0.8f);
                camF = new Vector2(RunFrom.x + 1.6f, LaneY + 0.2f); camVel = Vector2.zero;
            }
            Alpha(fade, 1f - In(Run, Run + 0.15f));
            // pemain berlari tepat sampai pintu mobil pada detik Door
            if (T < Door)
            {
                float s = K.Seg(T, Run, Door);
                var p = Vector2.Lerp(RunFrom, DoorAt, s); var v = (DoorAt - RunFrom) / (Door - Run);
                hero.transform.position = p - v * dt; hero.vel = v; // Tick menambah v*dt -> tepat di p
            }
            else if (Once("enter", Door)) { hero.vel = Vector2.zero; hero.Show(false); Sfx("sfx_door_open", 0.9f, 1.2f); }
            if (Once("lights", Door + 0.2f)) Sfx("sfx_weapon_switch", 0.6f, 0.7f);
            float on = K.Seg(T, Door + 0.2f, Door + 0.3f);
            float hk = T < Crash ? 1f : 0.3f + 0.3f * Mathf.PerlinNoise(T * 9f, 3f); // setelah tabrakan: satu lampu pecah, sisanya berkedip
            for (int i = 0; i < 2; i++) { heads[i].intensity = 1.6f * on * (i == 0 && T > Crash ? 0f : hk); headGlow[i].color = new Color(1f, 0.95f, 0.8f, on * (i == 0 && T > Crash ? 0f : hk)); }
            if (Once("engine", Drive)) { Sfx("sfx_tank_roar", 0.55f, 1.6f); Sfx("sfx_tank_roar", 0.35f, 2.2f); }
            // mobil
            float prev = carX; carX = T < Crash ? CarX(T) : CarX(Crash) + 0.7f * K.EaseOut(K.Seg(T, Crash, Crash + 0.35f));
            carSpeed = T < Crash ? (carX - prev) / Mathf.Max(dt, 1e-4f) : 0f; carSpeed = Mathf.Clamp(carSpeed, 0f, 20f);
            crashK = K.EaseOut(K.Seg(T, Crash, Crash + 0.35f));
            car.transform.position = new Vector3(carX, CarStart.y - 0.5f * crashK, 0f);
            car.transform.rotation = Quaternion.Euler(0, 0, 27f * crashK);
            // pengejar: lari ke pemain lalu ke mobil; satu melompat ke buntut mobil dan terpental
            Vector2 goal = T < Door ? (Vector2)hero.transform.position : new Vector2(carX - 1.6f, CarStart.y);
            for (int i = 0; i < chasers.Count; i++)
            {
                var z = chasers[i]; if (z.Flying) continue;
                Vector2 d = goal - (Vector2)z.transform.position + new Vector2(-0.7f * i, (i - 1) * 0.6f);
                z.vel = d.magnitude > 0.3f ? d.normalized * (4.6f - i * 0.3f) : Vector2.zero;
            }
            if (Once("leap", Drive + 0.35f)) { chasers[0].Fling(new Vector2(-4f, -2.2f)); Sfx("sfx_hit_flesh_2", 0.8f); FX.I?.BloodHit(chasers[0].transform.position, Vector2.left); }
            foreach (var z in extras) { var d = goal - (Vector2)z.transform.position; z.vel = d.normalized * 0.9f; }
            // zombie di jalan dilindas
            if (T > Drive) foreach (var z in roadZ) if (!z.Flying) z.vel = new Vector2(z.runner ? -3f : -0.8f, 0f);
            float front = carX + 1.45f;
            foreach (var z in roadZ)
            {
                if (z.Flying || T >= Crash) continue;
                var zp = (Vector2)z.transform.position;
                if (front >= zp.x - 0.35f && Mathf.Abs(zp.y - CarStart.y) < 1.3f)
                {
                    z.Fling(new Vector2(15f, zp.y >= CarStart.y ? 4.5f : -4.5f));
                    FX.I?.BloodSplat(zp, true); FX.I?.BloodHit(zp, Vector2.right);
                    Sfx("sfx_gore_splat", 1f); Sfx("sfx_hit_flesh_2", 0.9f, 0.8f); Shake(0.12f, 0.25f);
                }
            }
            if (Once("crash", Crash))
            {
                var hit = new Vector2(carX + 1.5f, CarStart.y);
                FX.I?.LightFlash(hit, new Color(1f, 0.55f, 0.25f), 5f, 1.1f, 0.5f);
                Fire.Create(root, hit + new Vector2(0.9f, 0.35f), 0.9f, false); // di kap depan, jauh dari tokoh (api selalu digambar di atas karakter)
                Sfx("sfx_explosion_1", 1f); Sfx("sfx_hit_wall", 1f, 0.6f); Sfx("sfx_barrel_hit", 1f, 0.7f);
                Shake(0.5f, 0.7f);
            }
            Alpha(fade, Mathf.Max(fade.color.a, In(Cornered - 0.3f, Cornered)));
            // kamera: satu bidikan panjang mengikuti pemain lalu mobil, makin lebar seiring kecepatan
            float sp = carSpeed / 18f;
            float subjX = T < Door ? hero.transform.position.x : carX;
            float lead = T < Door ? 1.6f : Mathf.Lerp(1.4f, 4.2f, sp);
            var want = new Vector2(subjX + lead, LaneY + 0.2f + (T > Crash ? 0.4f : 0f));
            camF = Vector2.SmoothDamp(camF, want, ref camVel, T < Crash ? 0.22f : 0.5f);
            float wide = T < Door ? Mathf.Lerp(6.4f, 7.2f, K.Seg(T, Run, Door)) : Mathf.Lerp(7.2f, 11.5f, sp);
            if (T > Crash) wide = Mathf.Lerp(11.5f, 8.5f, crashK);
            camH = Mathf.Lerp(camH, wide, 1f - Mathf.Exp(-4f * dt));
            camTilt = Mathf.Lerp(40f, 32f, sp); camRoll = Mathf.Lerp(2f, -3.5f, sp);
        }

        // ------------------------------------------------------------ 5-6. terpojok: gerombolan mendekat, pisau dari saku, menerjang
        void Corner(float dt)
        {
            if (Once("corner", Cornered))
            {
                foreach (var l in new[] { chasers, roadZ, extras }) foreach (var z in l) if (z) z.gameObject.SetActive(false);
                hero.transform.position = HeroCorner; hero.Show(true); hero.left = true; hero.aim = false;
                for (int i = 0; i < 10; i++)
                {
                    float ang = Mathf.Lerp(105f, 255f, i / 9f) + UnityEngine.Random.Range(-6f, 6f), r = UnityEngine.Random.Range(6.5f, 9.5f);
                    bool run = i % 3 == 0;
                    var z = CutZombie.Make(root, run ? "runner" : "walker", run ? (i / 3) % 6 : (i * 5) % 12, HeroCorner + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * r);
                    horde.Add(z);
                }
                horde.Add(CutZombie.Make(root, "walker", 10, HeroCorner + new Vector2(2.2f, 4.6f)));
                horde.Add(CutZombie.Make(root, "walker", 11, HeroCorner + new Vector2(0.6f, -4.8f)));
                Sfx("sfx_walker_groan_1", 0.8f); Sfx("sfx_walker_groan_3", 0.6f, 0.9f);
                camF = HeroCorner + new Vector2(-1.4f, 0.5f); camVel = Vector2.zero; camH = 7.6f;
            }
            Alpha(fade, T < Lunge ? 1f - In(Cornered, Cornered + 0.35f) : 0f);
            var hp = (Vector2)hero.transform.position;
            // pemain: terhuyung keluar dari bangkai mobil, berhenti, merogoh saku, mengibaskan pisau, kuda-kuda
            if (T < Cornered + 0.8f) hero.vel = new Vector2(-0.5f, -0.1f);
            else if (T < Lunge) hero.vel = Vector2.zero;
            else if (T < Lunge + 0.25f) hero.vel = new Vector2(-2.4f, 0.1f);
            else hero.vel = Vector2.zero;
            if (Once("knife", Knife)) { hero.Knife(); hero.aim = true; Sfx("sfx_weapon_switch", 0.9f, 1.5f); Shake(0.05f, 0.2f); }
            if (hero.aim) hero.aimAt = hp + new Vector2(-3f, 0.3f);
            // detak jantung
            if (T > Cornered + 0.4f && T < Knife && T > Cornered + 0.4f + heartN * 0.75f) { heartN++; Sfx("sfx_heartbeat_low", 0.9f); }
            // gerombolan menutup jalan, berhenti di jarak serang, lalu menerjang bersama
            for (int i = 0; i < horde.Count; i++)
            {
                var z = horde[i]; var d = hp - (Vector2)z.transform.position; float r = d.magnitude;
                if (T < Lunge) { float stop = 1.7f + 0.35f * (i % 3); z.vel = r > stop ? d.normalized * (z.runner ? 1.5f : 0.95f) : Vector2.zero; }
                else { z.Attack(); z.vel = r > 0.7f ? d.normalized * 3.4f : Vector2.zero; }
            }
            if (Once("groan", Knife + 0.5f)) Sfx("sfx_walker_groan_2", 0.9f, 0.85f);
            if (Once("lunge", Lunge)) { Sfx("sfx_walker_attack", 1f); Sfx("sfx_runner_screech_1", 0.9f, 0.9f); Shake(0.3f, 0.6f); }
            // kamera: dorong pelan ke wajah, sentak saat pisau terbuka, mundur memperlihatkan gerombolan, lalu menghantam masuk
            float k = K.Ease(K.Seg(T, Cornered, Knife));
            Vector2 want; float h;
            if (T < Knife) { want = hp + Vector2.Lerp(new Vector2(-1.4f, 0.5f), new Vector2(-0.3f, 0.35f), k); h = Mathf.Lerp(7.6f, 4.3f, k); }
            else if (T < Lunge) { float b = K.Ease(K.Seg(T, Knife + 0.4f, Lunge)); want = hp + Vector2.Lerp(new Vector2(-0.3f, 0.35f), new Vector2(-1.7f, 0.6f), b); h = Mathf.Lerp(4.0f, 6.6f, b); }
            else { want = hp + new Vector2(-0.6f, 0.3f); h = 3.6f; }
            camF = Vector2.SmoothDamp(camF, want, ref camVel, T < Lunge ? 0.3f : 0.08f);
            camH = Mathf.Lerp(camH, h, 1f - Mathf.Exp(-(T < Lunge ? 5f : 14f) * dt));
            camTilt = Mathf.Lerp(38f, 43f, k); camRoll = T < Lunge ? Mathf.Lerp(0f, -2.5f, k) : 3f;
        }

        // ------------------------------------------------------------ 7. layar hitam -> DEADZONE / CHAPTER 1
        void TitleCard()
        {
            Alpha(fade, 1f);
            if (Once("dead", Title)) { Flash(new Color(0.45f, 0f, 0f), 0.45f, 1.2f); }
            float out_ = 1f - K.Seg(T, End - 1.2f, End - 0.2f);
            float s = K.Seg(T, Title, Title + 0.22f);
            // DEADZONE dibanting masuk, layar bergetar sebentar, lalu darahnya menetes pelan
            float jolt = T > Title && T < Title + 0.45f && Settings.Shake ? (1f - K.Seg(T, Title, Title + 0.45f)) * 14f : 0f;
            tDead.rectTransform.anchoredPosition = new Vector2(0, 70) + (jolt > 0f ? UnityEngine.Random.insideUnitCircle * jolt : Vector2.zero);
            Alpha(tDead, T < Title ? 0f : out_);
            tDead.rectTransform.localScale = Vector3.one * 0.6f * (Mathf.Lerp(1.35f, 1f, K.EaseOut(s)) + 0.04f * K.Seg(T, Title + 0.3f, End));
            tDead.fillAmount = Mathf.Lerp(0.7f, 1f, K.EaseOut(K.Seg(T, Title + 0.3f, Title + 3.2f)));
            // pendar merah samar di belakang huruf, berdenyut seperti detak jantung
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin((T - Title) * Mathf.PI * 1.1f)), 6f);
            Alpha(tGlow, T < Title ? 0f : (0.35f + 0.25f * beat) * out_ * K.Seg(T, Title, Title + 0.4f));
            Alpha(tChap, InOut(Chapter, Chapter + 0.8f, End - 1.2f, End - 0.2f));
        }

        // ------------------------------------------------------------ kamera sinematik (setelah CameraRig.LateUpdate)
        void LateUpdate()
        {
            if (!running || !CameraRig.I) return;
            var rig = CameraRig.I; var cam = rig.cam;
            if (camFocus) camFocus.position = camF;
            rig.Snap(camF); // titik fokus untuk urutan gambar & pendengar suara
            Vector2 sk = Vector2.zero; float sr = 0f;
            if (shakeT > 0f) { float a = shakeAmp * (shakeT / Mathf.Max(0.01f, shakeDur)); sk = UnityEngine.Random.insideUnitCircle * a * camH * 0.12f; sr = UnityEngine.Random.Range(-1f, 1f) * a * 4f; }
            const float fov = 32f;
            var rot = Quaternion.Euler(-camTilt, 0f, 0f) * Quaternion.Euler(0f, 0f, camRoll + sr);
            float dist = camH * 0.5f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            var f = new Vector3(camF.x + sk.x, camF.y + sk.y, 0f);
            cam.orthographic = false; cam.fieldOfView = fov;
            cam.transform.rotation = rot; cam.transform.position = f - rot * Vector3.forward * dist;
        }

        void Finish()
        {
            if (!Active) return;
            Active = false; running = false;
            if (src) src.Stop();
            View.TiltDeg = savedTilt > 0f ? savedTilt : 34f;
            if (!savedTilted && View.Tilted) View.Tilted = false;
            if (CameraRig.I && CameraRig.I.target == camFocus) CameraRig.I.target = null;
            AudioManager.I?.Ambience(false);
            if (Game.I && Game.I.State != GameState.Playing) Time.timeScale = 0f;
            if (root) Destroy(root.gameObject);
            var d = done; done = null; Destroy(gameObject); d?.Invoke();
        }
        void OnDestroy() { if (Active) Active = false; }

        static Sprite vigS; static Texture2D noiseT;
        static Sprite Vig()
        {
            if (vigS) return vigS;
            var t = new Texture2D(256, 144, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[256 * 144];
            for (int y = 0; y < 144; y++) for (int x = 0; x < 256; x++) { float dx = (x - 128f) / 128f, dy = (y - 72f) / 72f; float d = Mathf.Sqrt(dx * dx * 0.85f + dy * dy); px[y * 256 + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01((d - 0.6f) / 0.75f) * 255)); }
            t.SetPixels32(px); t.Apply(); return vigS = Sprite.Create(t, new Rect(0, 0, 256, 144), new Vector2(0.5f, 0.5f));
        }
        static Texture2D Noise()
        {
            if (noiseT) return noiseT;
            noiseT = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var px = new Color32[256 * 256]; var r = new System.Random(5);
            for (int i = 0; i < px.Length; i++) { byte v = (byte)r.Next(0, 256); px[i] = new Color32(v, v, v, 255); }
            noiseT.SetPixels32(px); noiseT.Apply(); return noiseT;
        }
    }
}
