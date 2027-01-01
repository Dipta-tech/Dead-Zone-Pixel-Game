using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace DeadZone
{
    // Semua layar menu (GDD 19.2). Setiap layar dibangun ulang dari kode saat ditampilkan.
    public partial class UIRoot : MonoBehaviour
    {
        public static UIRoot I;
        internal static void ResetStatics() { I = null; }
        Canvas canvas;
        RectTransform root, screen, modal;
        HUD hud;
        Action back;      // aksi tombol Esc untuk layar saat ini
        Action modalBack;
        string selectedItem = "shotgun";
        string shopTab = "SENJATA"; // tab daftar armory: SENJATA / AMUNISI / UPGRADE

        public static void Create(Transform parent)
        {
            var go = new GameObject("UI", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            I = go.AddComponent<UIRoot>();
            I.canvas = go.AddComponent<Canvas>();
            I.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            I.canvas.sortingOrder = 100;
            I.canvas.pixelPerfect = true;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            sc.referencePixelsPerUnit = 16;
            go.AddComponent<GraphicRaycaster>();
            I.root = (RectTransform)go.transform;

            // HUD punya kanvas sendiri (di bawah menu) dengan skala lebih kecil dari menu, lihat HudScale
            var hgo = new GameObject("HUD Canvas", typeof(RectTransform));
            hgo.transform.SetParent(parent, false);
            var hc = hgo.AddComponent<Canvas>();
            hc.renderMode = RenderMode.ScreenSpaceOverlay;
            hc.sortingOrder = 90;
            hc.pixelPerfect = true;
            I.hudScaler = hgo.AddComponent<CanvasScaler>();
            I.hudScaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            I.hudScaler.referencePixelsPerUnit = 16;
            if (!FindFirstObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }
            I.UpdateScale();
        }

        int lastW, lastH;
        CanvasScaler hudScaler;
        // Piksel layar per piksel UI. Menu memenuhi layar (kelipatan 320x180). Di atas permainan lebih kecil supaya tidak
        // menutupi saat fullscreen: teks HUD ~1/2, sedangkan peta, crosshair, dan panel (pause/inventory) ~2/3.
        // Selalu bulat agar font piksel tajam. 1920x1080: menu 6, panel 4, HUD 3.
        public static int MenuScale => Mathf.Max(1, Mathf.Min(Screen.width / 320, Screen.height / 180));
        public static int HudScale => MenuScale <= 2 ? MenuScale : Mathf.Max(2, Mathf.FloorToInt(MenuScale * 0.5f + 0.5f));
        public static int PanelScale => MenuScale <= 2 ? MenuScale : Mathf.Max(2, Mathf.FloorToInt(MenuScale * 0.65f + 0.5f));
        public static float PanelPerHud => (float)PanelScale / HudScale; // skala elemen seukuran panel di dalam kanvas HUD

        void UpdateScale()
        {
            if (Screen.width == lastW && Screen.height == lastH) return;
            lastW = Screen.width; lastH = Screen.height;
            GetComponent<CanvasScaler>().scaleFactor = MenuScale;
            hudScaler.scaleFactor = HudScale;
            if (overFrame) overFrame.localScale = OverScale;
            if (modalFrame) modalFrame.localScale = OverScale;
        }

        // Panel yang muncul di atas permainan (pause, inventory, settings, konfirmasi) memakai PanelScale.
        RectTransform overFrame, modalFrame;
        static Vector3 OverScale { get { float k = (float)PanelScale / MenuScale; return new Vector3(k, k, 1f); } }
        static RectTransform OverFrame(Transform parent)
        {
            var f = Frame(parent);
            f.localScale = OverScale;
            return f;
        }

        void Update() => UpdateScale();

        // ---------------------------------------------------------- dasar
        public void Blank() => NewScreen(); // layar kosong (cutscene pembuka menampilkan dunia game)

        RectTransform NewScreen(bool keepHud = false)
        {
            if (screen) Destroy(screen.gameObject);
            CloseModal();
            if (!keepHud && hud) { Destroy(hud.gameObject); hud = null; }
            screen = UIKit.Stretch(root, "Screen");
            back = null;
            return screen;
        }

        static RectTransform Frame(Transform parent)
        {
            return UIKit.Rect(parent, "Frame", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 180));
        }

        static void Dim(Transform parent, float a = 0.6f)
        {
            var img = UIKit.Stretch(parent, "Dim").gameObject.AddComponent<Image>();
            img.color = new Color(0.03f, 0.03f, 0.05f, a);
            img.raycastTarget = true;
        }

        public void Back()
        {
            if (modal) { var m = modalBack; CloseModal(); m?.Invoke(); return; }
            back?.Invoke();
        }

        void CloseModal()
        {
            if (modal) Destroy(modal.gameObject);
            modal = null; modalBack = null;
        }

        public void Confirm(string text, Action yes)
        {
            CloseModal();
            modal = UIKit.Stretch(root, "Modal");
            Dim(modal, 0.55f);
            var f = hud ? modalFrame = OverFrame(modal) : Frame(modal);
            MenuKit.Panel(f, 70, 60, 180, 60, 0.97f);
            UIKit.Text(f, text, 78, 70, 164, 24, UIKit.White, 1, TextAnchor.UpperCenter, true);
            UIKit.Button(f, "YA", 90, 98, 64, 14, () => { CloseModal(); yes(); }, true, UIKit.Red);
            UIKit.Button(f, "TIDAK", 166, 98, 64, 14, CloseModal);
            modalBack = null;
        }

        // Pesan dengan satu tombol KEMBALI. locked: ikon gembok di atas judul (chapter yang belum dibuat).
        void Notice(string title, string text, bool locked)
        {
            CloseModal();
            modal = UIKit.Stretch(root, "Modal");
            Dim(modal, 0.7f);
            var f = hud ? modalFrame = OverFrame(modal) : Frame(modal);
            float top = locked ? 40 : 56, h = locked ? 104 : 72;
            UIKit.Fill(f, 51, top + 1, 218, h - 2, new Color(0.04f, 0.04f, 0.06f, 1f)); // tombol menu di belakang tidak tembus
            MenuKit.Panel(f, 50, top, 220, h, 0.97f);
            if (locked) { Padlock(f, 160, top + 22); top += 30; }
            UIKit.Text(f, title, 50, top + 12, 220, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            UIKit.Text(f, text, 62, top + 34, 196, 16, UIKit.White, 1, TextAnchor.UpperCenter, true);
            UIKit.Button(f, "KEMBALI", 120, top + 52, 80, 14, CloseModal);
            modalBack = null;
        }

        // CONTINUE saat chapter 1 sudah tamat / saat belum ada save
        public void ShowComingSoon(int chapter) => Notice("CHAPTER " + chapter + "\nCOMING SOON", chapter == 3 ? "STASIUN BAWAH TANAH" : "", true);
        public void ShowNoSave() => Notice("BELUM ADA SAVE", "MULAI DARI NEW GAME DULU.", false);

        // ------------------------------------------- adegan main menu
        // Tentara di kanan panel menembaki zombie yang berdatangan dari kanan. Waktu unscaled (menu: timeScale 0).
        // Koordinat frame 320x180 (y ke bawah), 1 unit dunia = 16 unit UI. Zombie memakai animasi yang sama
        // dengan di dalam game (Enemy.RandomAnims); rupa & jenisnya diacak tiap kali muncul.
        class MenuZombie
        {
            public RectTransform rt; public Image img, shadow, gore;
            public Enemy.Anims an; public string kind;
            public float x, y, speed, cycle, scale, chest, wait; // cycle: jarak satu putaran langkah (unit UI)
            public float phase, flash, hurtT, deadT, atk = -1, push;
            public int hp; public bool dead;
        }
        class MenuBlood { public Image img; public float x, y, vx, vy, floor, life; }

        void Spawn(MenuZombie z, float delay)
        {
            var R = UnityEngine.Random.value;
            z.kind = R < 0.46f ? "walker" : R < 0.70f ? "runner" : R < 0.80f ? "tank" : R < 0.90f ? "bloater" : "crawler";
            z.an = null; // belum terlihat sampai gambarnya selesai dimuat
            StartCoroutine(Enemy.RandomAnims(z.kind, a => { if (z.rt && a != null) Dress(z, a); }));
            z.wait = delay; z.x = 345; z.dead = false; z.deadT = z.flash = z.hurtT = z.push = 0; z.atk = -1;
            z.phase = UnityEngine.Random.value;
            float v = UnityEngine.Random.Range(0.9f, 1.12f);
            switch (z.kind)
            {
                case "runner": z.speed = 25 * v; z.cycle = 18; z.hp = 5; z.chest = 14; break;
                case "tank": z.speed = 8 * v; z.cycle = 13; z.hp = 13; z.chest = 17; break;
                case "bloater": z.speed = 9 * v; z.cycle = 12; z.hp = 10; z.chest = 16; break;
                case "crawler": z.speed = 15 * v; z.cycle = 15; z.hp = 5; z.chest = 6; break;
                default: z.speed = 11.5f * v; z.cycle = 15; z.hp = 6; z.chest = 16; break;
            }
        }

        static void Dress(MenuZombie z, Enemy.Anims a)
        {
            z.an = a;
            var sp = a.idle[0];
            z.rt.sizeDelta = sp.rect.size * (16f / sp.pixelsPerUnit);
            z.rt.pivot = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
            float sw = z.kind == "crawler" ? 30 : z.kind == "bloater" ? 25 : z.kind == "tank" ? 27 : 20;
            z.shadow.rectTransform.sizeDelta = new Vector2(sw, sw * 0.32f);
        }

        // satu langkah animasi zombie menu
        void Animate(MenuZombie z, float dt, float heroX)
        {
            float rot = 0, sx = 1, sy = 1, alpha = 1;
            z.img.enabled = z.shadow.enabled = z.an != null && z.wait <= 0;
            z.gore.enabled = false;
            if (z.wait > 0 || z.an == null) { z.wait -= dt; return; }
            z.flash -= dt; z.hurtT -= dt;
            z.push = Mathf.MoveTowards(z.push, 0, 14f * dt);
            if (z.dead)
            {
                z.deadT += dt;
                alpha = Mathf.Clamp01((3.2f - z.deadT) / 0.7f);
                if (z.kind == "bloater")
                {
                    // membengkak sekejap lalu meletus menjadi cipratan hijau
                    float k = Mathf.Clamp01(z.deadT / 0.16f);
                    z.img.sprite = z.an.attack[3]; sx = sy = 1 + 0.22f * k;
                    z.img.enabled = k < 1;
                    z.gore.enabled = k >= 1;
                    float g = Mathf.Min(1, (z.deadT - 0.16f) / 0.12f);
                    z.gore.rectTransform.localScale = new Vector3(0.4f + 0.6f * g, (0.4f + 0.6f * g) * 0.5f, 1) * z.scale;
                    z.gore.color = new Color(1, 1, 1, alpha);
                }
                else if (z.kind == "crawler")
                {
                    float k = Mathf.Clamp01(z.deadT / 0.3f);
                    z.img.sprite = z.an.attack[k < 0.5f ? 7 : 1]; sy = 1 - 0.35f * k;
                }
                else
                {
                    // tersentak, roboh ke belakang, memantul sedikit saat menyentuh tanah
                    float k = Mathf.Clamp01(z.deadT / 0.45f), land = Mathf.Clamp01((z.deadT - 0.45f) / 0.22f);
                    z.img.sprite = k < 0.35f ? z.an.attack[2] : z.an.idle[0];
                    rot = -88f * k * k + 7f * Mathf.Sin(land * Mathf.PI);
                    sy = 1 - 0.08f * k;
                }
                if (z.deadT > 3.2f) { Spawn(z, UnityEngine.Random.Range(0.3f, 4f)); return; }
            }
            else if (z.atk >= 0)
            {
                // sampai di depan tentara: mencakar berulang sampai ditembak
                z.atk += dt / (z.kind == "tank" || z.kind == "bloater" ? 1.1f : 0.8f);
                float k = z.atk % 1f;
                z.img.sprite = k < 0.45f ? z.an.attack[Mathf.Min(3, (int)(k / 0.45f * 4))] : k < 0.75f ? z.an.attack[4 + Mathf.Min(3, (int)((k - 0.45f) / 0.3f * 4))]
                    : z.an.idle[(int)((k - 0.75f) / 0.25f * 4) % z.an.idle.Length];
            }
            else
            {
                float v = z.speed * (z.hurtT > 0 ? 0.25f : 1f) * dt;
                z.x -= v; z.phase += v / (z.cycle * z.scale);
                z.img.sprite = z.an.walk[(int)(z.phase * z.an.walk.Length) % z.an.walk.Length];
                rot = z.kind == "runner" ? 6 : z.kind == "walker" ? 2.5f : 0;
                if (z.x < heroX + 34) z.atk = 0;
            }
            if (!z.dead && z.hurtT > 0) rot -= (z.kind == "crawler" ? 3 : 9) * Mathf.Clamp01(z.hurtT / 0.12f);
            z.img.color = z.flash > 0 && !z.dead ? new Color(1f, 0.5f, 0.5f) : new Color(1, 1, 1, alpha);
            z.shadow.color = new Color(0, 0, 0, 0.6f * alpha);
            var pos = new Vector2(z.x + z.push, -z.y);
            z.rt.anchoredPosition = z.shadow.rectTransform.anchoredPosition = z.gore.rectTransform.anchoredPosition = pos;
            z.rt.localRotation = Quaternion.Euler(0, 0, rot);
            z.rt.localScale = new Vector3(-sx * z.scale, sy * z.scale, 1); // menghadap kiri
            z.shadow.rectTransform.localScale = Vector3.one * z.scale;
        }

        IEnumerator MenuScene(RectTransform layer)
        {
            var rigUi = new SoldierRigUI(layer, SoldierLook.Hero, WeaponId.Rifle); // tentara yang sama dengan di game
            const float heroX = 182, heroY = 132; float heroT = 0;
            var flash = UIKit.Img(layer, SoldierArt.Flash()[0], 0, 0, 17, 17, null);
            flash.rectTransform.pivot = new Vector2(0.16f, 0.5f);
            var tracer = UIKit.Fill(layer, 0, 0, 1, 1, new Color(1f, 0.75f, 0.3f, 0f));
            tracer.rectTransform.pivot = new Vector2(0, 0.5f);

            Image Sprite0(string name, Sprite sp, Vector2 size)
            {
                var im = UIKit.Rect(layer, name, new Vector2(0, 1), Vector2.zero, size, new Vector2(0.5f, 0.5f)).gameObject.AddComponent<Image>();
                im.sprite = sp; im.raycastTarget = false; im.enabled = false;
                return im;
            }
            var glow = Art.Frame("glow", 0);
            var goreSpr = Art.Image("v3/monsters/gore_green", 64f, new Vector2(0.5f, 0.5f));
            var zs = new List<MenuZombie>();
            float[] lanes = { 110, 119, 129, 139, 149, 159 }, startX = { 262, 318, 290, 345, 274, 332 }; // menu langsung ramai saat dibuka
            for (int i = 0; i < lanes.Length; i++)
            {
                var z = new MenuZombie { y = lanes[i], scale = Mathf.Lerp(0.9f, 1.1f, (lanes[i] - 110) / 49f) }; // makin dekat makin besar
                z.shadow = Sprite0("Shadow", glow, Vector2.one);
                z.gore = Sprite0("Gore", goreSpr, new Vector2(44, 44));
                z.img = Sprite0("Zombie", null, Vector2.one); z.rt = z.img.rectTransform;
                Spawn(z, 0); z.x = startX[i];
                zs.Add(z);
            }
            var heroShadow = Sprite0("Shadow", glow, new Vector2(20, 6.5f));
            heroShadow.enabled = true; heroShadow.color = new Color(0, 0, 0, 0.6f);
            heroShadow.rectTransform.anchoredPosition = new Vector2(heroX, -heroY);
            var blood = new List<MenuBlood>();
            for (int i = 0; i < 28; i++) blood.Add(new MenuBlood { img = Sprite0("Blood", null, new Vector2(1.2f, 1.2f)) });
            int bloodAt = 0;
            void Bleed(MenuZombie z, float px, float py, int n)
            {
                var col = z.kind == "bloater" ? new Color(0.55f, 0.72f, 0.2f) : new Color(0.55f, 0.06f, 0.06f);
                for (int i = 0; i < n; i++)
                {
                    var b = blood[bloodAt++ % blood.Count];
                    b.x = px; b.y = py; b.vx = UnityEngine.Random.Range(8f, 46f); b.vy = UnityEngine.Random.Range(-40f, 6f);
                    b.floor = z.y + UnityEngine.Random.Range(-1f, 2f); b.life = UnityEngine.Random.Range(0.7f, 1.3f);
                    b.img.color = col; b.img.enabled = true;
                }
            }

            float fireT = 1f, burstLeft = 0, flashT = 0, tracerT = 0;
            Vector2 aim = Vector2.right;
            while (layer)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

                foreach (var z in zs) Animate(z, dt, heroX);
                foreach (var b in blood)
                {
                    if (b.life <= 0) { b.img.enabled = false; continue; }
                    b.life -= dt;
                    if (b.y < b.floor) { b.vy += 170f * dt; b.x += b.vx * dt; b.y += b.vy * dt; }
                    var bc = b.img.color; bc.a = Mathf.Clamp01(b.life * 3f); b.img.color = bc;
                    b.img.rectTransform.anchoredPosition = new Vector2(b.x, -b.y);
                }

                // tentara: idle + bidik zombie hidup terdekat yang sudah masuk layar
                heroT += dt;
                Fire.SetUiTime(heroT);
                rigUi.root.anchoredPosition = new Vector2(heroX, -heroY);
                MenuZombie target = null;
                foreach (var z in zs) if (!z.dead && z.wait <= 0 && z.an != null && z.x < 272 && (target == null || z.x < target.x)) target = z;
                var shoulder = new Vector2(heroX + rigUi.Pivot.x, heroY - rigUi.Pivot.y);
                if (target != null)
                {
                    var tp = new Vector2(target.x, target.y - target.chest * target.scale);
                    var want = (tp - shoulder).normalized;
                    aim = Vector2.Lerp(aim, want, 1f - Mathf.Exp(-12f * dt)).normalized;
                }
                float ang = Mathf.Atan2(-aim.y, aim.x) * Mathf.Rad2Deg; // y frame ke bawah -> rotasi UI
                rigUi.Tick(dt, heroT, ang);
                var muzzleUi = new Vector2(heroX, -heroY) + rigUi.Muzzle;

                fireT -= dt; flashT -= dt; tracerT -= dt;
                if (target != null && fireT <= 0)
                {
                    if (burstLeft <= 0) burstLeft = 3;
                    burstLeft--;
                    fireT = burstLeft > 0 ? 0.11f : UnityEngine.Random.Range(0.8f, 1.5f);
                    flashT = 0.05f; tracerT = 0.06f;
                    rigUi.motion.Shot();
                    var tUi = new Vector2(target.x + UnityEngine.Random.Range(-2f, 2f), -(target.y - target.chest * target.scale + UnityEngine.Random.Range(-3f, 3f)));
                    var d = tUi - muzzleUi;
                    var trt = tracer.rectTransform;
                    trt.anchoredPosition = muzzleUi; trt.sizeDelta = new Vector2(d.magnitude, 1);
                    trt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    target.flash = 0.06f; target.push = Mathf.Min(4f, target.push + 1.6f);
                    bool kill = --target.hp <= 0;
                    Bleed(target, tUi.x, -tUi.y, kill ? (target.kind == "bloater" ? 12 : 7) : 3);
                    if (kill) { target.dead = true; target.deadT = 0; }
                    else if (target.kind != "tank" && target.kind != "bloater") target.hurtT = 0.16f;
                }
                if (!flash.enabled && flashT > 0) flash.sprite = SoldierArt.Flash()[UnityEngine.Random.Range(0, 2)];
                flash.enabled = flashT > 0;
                flash.rectTransform.anchoredPosition = muzzleUi;
                flash.rectTransform.localRotation = Quaternion.Euler(0, 0, ang);
                tracer.color = new Color(1f, 0.75f, 0.3f, tracerT > 0 ? 0.9f : 0f);

                // urutan gambar: yang lebih bawah di depan
                int order = 0; bool heroDone = false;
                foreach (var z in zs) { z.shadow.transform.SetSiblingIndex(order++); z.gore.transform.SetSiblingIndex(order++); }
                heroShadow.transform.SetSiblingIndex(order++);
                foreach (var z in zs) // zs sudah berurutan menurut y
                {
                    if (!heroDone && z.y > heroY) { heroDone = true; rigUi.root.SetSiblingIndex(order++); }
                    z.rt.SetSiblingIndex(order++);
                }
                foreach (var b in blood) b.img.transform.SetAsLastSibling();
                flash.transform.SetAsLastSibling(); tracer.transform.SetAsLastSibling();
                yield return null;
            }
        }

        IEnumerator Flicker(Image img)
        {
            while (img)
            {
                float a = UnityEngine.Random.value < 0.04f ? UnityEngine.Random.Range(0.15f, 0.4f) : UnityEngine.Random.Range(0f, 0.06f);
                img.color = new Color(0, 0, 0, a);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.05f, 0.2f));
            }
        }

        // ikon gembok piksel (pusat di cx, cy), digambar dari kotak-kotak agar tetap tajam
        static void Padlock(Transform f, float cx, float cy)
        {
            var dark = new Color(0.05f, 0.05f, 0.07f, 1f);
            var metal = new Color(0.78f, 0.8f, 0.86f, 1f);
            var body = new Color(0.95f, 0.72f, 0.22f, 1f);
            // bayangan
            UIKit.Fill(f, cx - 7, cy - 6, 15, 15, new Color(0, 0, 0, 0.45f));
            // lengkung gembok
            UIKit.Fill(f, cx - 5, cy - 9, 2, 8, metal);
            UIKit.Fill(f, cx + 3, cy - 9, 2, 8, metal);
            UIKit.Fill(f, cx - 4, cy - 11, 8, 2, metal);
            // badan
            UIKit.Fill(f, cx - 7, cy - 2, 14, 11, body);
            UIKit.Fill(f, cx - 7, cy + 7, 14, 2, new Color(0.7f, 0.48f, 0.1f, 1f));
            UIKit.Fill(f, cx - 7, cy - 2, 14, 1, new Color(1f, 0.88f, 0.5f, 1f));
            // lubang kunci
            UIKit.Fill(f, cx - 1, cy + 1, 2, 2, dark);
            UIKit.Fill(f, cx - 0.5f, cy + 3, 1, 3, dark);
        }

        // ------------------------------------------------------- settings
        static int settingsTab;
        public void ShowSettings(Action onBack)
        {
            bool overHud = Game.I.State == GameState.Paused;
            var s = NewScreen(overHud);
            if (overHud) Dim(s, 0.7f);
            else { MenuBack(s, new Color(0.30f, 0.26f, 0.30f), false); MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f)); }
            var f = overHud ? overFrame = OverFrame(s) : Frame(s);
            MenuKit.Panel(f, 50, 10, 220, 162, 0.92f);
            UIKit.Text(f, "SETTINGS", 50, 15, 220, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            // tab: AUDIO / GRAFIS / LAINNYA
            string[] tabs = { "AUDIO", "GRAFIS", "LAINNYA" };
            for (int i = 0; i < tabs.Length; i++) { int k = i; UIKit.Button(f, tabs[i], 62 + i * 66, 33, 64, 12, () => { settingsTab = k; ShowSettings(onBack); }, true, settingsTab == i ? UIKit.Amber : UIKit.Grey); }
            bool tight = settingsTab == 1; float y = tight ? 48f : 52f, rowH = tight ? 11.8f : 14f, btnH = tight ? 10.8f : 12f, ty = tight ? 2.4f : 3f;
            void Volume(string label, Func<int> get, Action<int> set)
            {
                UIKit.Text(f, label, 64, y + ty, 80, 8, UIKit.White);
                UIKit.Button(f, "-", 156, y, 14, btnH, () => { set(get() - 10); ShowSettings(onBack); });
                UIKit.Text(f, get().ToString(), 172, y + ty, 40, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
                UIKit.Button(f, "+", 214, y, 14, btnH, () => { set(get() + 10); ShowSettings(onBack); });
                y += rowH;
            }
            void Toggle(string label, Func<bool> get, Action<bool> set)
            {
                UIKit.Text(f, label, 64, y + ty, 90, 8, UIKit.White);
                UIKit.Button(f, get() ? "ON" : "OFF", 156, y, 72, btnH, () => { set(!get()); ShowSettings(onBack); }, true, get() ? UIKit.Green : UIKit.Red);
                y += rowH;
            }
            void Cycle(string label, Func<string> show, Action<int> step, Color? col = null)
            {
                UIKit.Text(f, label, 64, y + ty, 90, 8, UIKit.White);
                UIKit.Button(f, "<", 156, y, 14, btnH, () => { step(-1); ShowSettings(onBack); });
                UIKit.Text(f, show(), 172, y + ty, 40, 8, col ?? UIKit.Amber, 1, TextAnchor.UpperCenter);
                UIKit.Button(f, ">", 214, y, 14, btnH, () => { step(1); ShowSettings(onBack); });
                y += rowH;
            }
            if (settingsTab == 0)
            {
                Volume("MASTER", () => Settings.Master, v => Settings.Master = v);
                Volume("MUSIC", () => Settings.Music, v => Settings.Music = v);
                Volume("SFX", () => Settings.Sfx, v => Settings.Sfx = v);
            }
            else if (settingsTab == 1)
            {
                // memilih batas FPS mematikan VSync (VSync mengunci FPS ke refresh rate monitor)
                Cycle("BATAS FPS", () => Settings.VSync ? "MONITOR" : Settings.FpsOpt[Settings.FpsIndex] < 0 ? "MAX" : Settings.FpsOpt[Settings.FpsIndex].ToString(),
                      d => { if (Settings.VSync) Settings.VSync = false; else Settings.FpsIndex += d; }, Settings.VSync ? UIKit.Grey : (Color?)null);
                Toggle("VSYNC", () => Settings.VSync, v => Settings.VSync = v);
                Cycle("RESOLUSI 3D", () => Mathf.RoundToInt(Settings.ScaleOpt[Settings.ScaleIndex] * 100f) + "%", d => Settings.ScaleIndex += d);
                Cycle("MUTU CAHAYA", () => Settings.LightName[Settings.LightIndex], d => Settings.LightIndex += d);
                Cycle("ANTI-ALIASING", () => Settings.AaOpt[Settings.AaIndex], d => Settings.AaIndex += d);
                Volume("KECERAHAN", () => Settings.Brightness, v => Settings.Brightness = v);
                Toggle("BLOOM (PENDAR)", () => Settings.Bloom, v => Settings.Bloom = v);
                Toggle("EFEK FILM", () => Settings.FilmFx, v => Settings.FilmFx = v);
                UIKit.Text(f, "FPS RENDAH? KECILKAN RESOLUSI/CAHAYA", 50, y + 1.5f, 220, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            }
            else
            {
                Toggle("FULLSCREEN", () => Settings.Fullscreen, v => Settings.Fullscreen = v);
                Toggle("SCREEN SHAKE", () => Settings.Shake, v => Settings.Shake = v);
                Toggle("TAMPILKAN FPS", () => Settings.ShowFps, v => Settings.ShowFps = v);
            }
            UIKit.Button(f, "KEMBALI", 120, 156, 80, 13, onBack);
            back = onBack;
        }

        // ---------------------------------------------------------- armory
        // barang senjata di toko -> senjatanya (null = bukan senjata)
        public static WeaponId? ShopGun(string id)
        {
            switch (id)
            {
                case "shotgun": return WeaponId.Shotgun;
                case "rifle": return WeaponId.Rifle;
                case "smg": return WeaponId.Smg;
                case "sniper": return WeaponId.Sniper;
                case "scar": return WeaponId.Scar;
            }
            return null;
        }
        // amunisi baru (SMG, sniper, SCAR-L): senjata, jumlah per beli, batas cadangan
        static bool ShopAmmo(string id, out WeaponId w, out int add)
        {
            switch (id)
            {
                case "ammo_smg": w = WeaponId.Smg; add = 70; return true;
                case "ammo_sniper": w = WeaponId.Sniper; add = 10; return true;
                case "ammo_scar": w = WeaponId.Scar; add = 60; return true;
            }
            w = WeaponId.Pistol; add = 0; return false;
        }
        static int AmmoCap(WeaponId w) => Balance.Weapons[(int)w].maxReserve;

        string Preview(ShopItem it)
        {
            var r = Game.I.run;
            if (ShopAmmo(it.id, out var aw, out int add))
            {
                int res = r.Reserve(aw);
                return r.Owns(aw) ? "CADANGAN " + res + " > " + Mathf.Min(AmmoCap(aw), res + add) : "BELUM PUNYA " + Balance.Weapons[(int)aw].name;
            }
            switch (it.id)
            {
                case "silencer": return r.hasSilencer ? "SUDAH TERPASANG" : "SUARA TEMBAKAN PELAN\nRADIUS TERDENGAR " + Balance.HearRange + " > " + Balance.SilencedHear;
                case "shotgun": return "8X10 DMG - 1/DTK - MAG 6";
                case "rifle": return "12 DMG - 9/DTK - MAG 30";
                case "ammo_shotgun": return r.hasShotgun ? "CADANGAN " + r.shotgunReserve + " > " + Mathf.Min(60, r.shotgunReserve + 12) : "BELUM PUNYA SHOTGUN";
                case "ammo_rifle": return r.hasRifle ? "CADANGAN " + r.rifleReserve + " > " + Mathf.Min(300, r.rifleReserve + 60) : "BELUM PUNYA RIFLE";
                case "grenade": return "GRANAT " + r.grenades + " > " + Mathf.Min(Balance.MaxGrenades, r.grenades + 3);
                case "armor": return "ARMOR AWAL " + (int)r.StartArmor + " > " + (int)(r.StartArmor + 25) + "\nBATAS " + (int)r.ArmorCap + " > " + (int)(r.ArmorCap + 25);
                case "damage": return "DAMAGE +" + r.upDamage * 10 + "% > +" + (r.upDamage + 1) * 10 + "%";
                case "firerate": return "FIRE RATE +" + r.upFireRate * 8 + "% > +" + (r.upFireRate + 1) * 8 + "%";
                case "maxhealth": return "HP " + (int)r.MaxHP + " > " + (int)(r.MaxHP + 20);
                case "reload": return "RELOAD +" + r.upReload * 12 + "% > +" + (r.upReload + 1) * 12 + "%";
                case "move": return "SPEED +" + r.upMove * 6 + "% > +" + (r.upMove + 1) * 6 + "%";
            }
            return "";
        }

        // Validasi Armory (GDD 17.3): credit kurang, level maks, sudah dimiliki, cadangan/granat penuh.
        public static bool CanBuy(ShopItem it, out string reason, out int price)
        {
            var r = Game.I.run;
            reason = ""; price = it.prices[0];
            switch (it.id)
            {
                case "shotgun": if (r.hasShotgun) reason = "DIMILIKI"; break;
                case "rifle": if (r.hasRifle) reason = "DIMILIKI"; break;
                case "smg": if (r.hasSmg) reason = "DIMILIKI"; break;
                case "sniper": if (r.hasSniper) reason = "DIMILIKI"; break;
                case "scar": if (r.hasScar) reason = "DIMILIKI"; break;
                case "silencer": if (r.hasSilencer) reason = "DIMILIKI"; break;
                case "ammo_smg": case "ammo_sniper": case "ammo_scar":
                    ShopAmmo(it.id, out var aw, out _);
                    if (!r.Owns(aw)) reason = "BUTUH " + Balance.Weapons[(int)aw].name; else if (r.Reserve(aw) >= AmmoCap(aw)) reason = "PENUH";
                    break;
                case "ammo_shotgun": if (!r.hasShotgun) reason = "BUTUH SHOTGUN"; else if (r.shotgunReserve >= 60) reason = "PENUH"; break;
                case "ammo_rifle": if (!r.hasRifle) reason = "BUTUH RIFLE"; else if (r.rifleReserve >= 300) reason = "PENUH"; break;
                case "grenade": if (r.grenades >= Balance.MaxGrenades) reason = "PENUH"; break;
                default:
                    {
                        int lv = r.Level(it.id);
                        if (lv >= it.prices.Length) { reason = "MAKS"; price = 0; }
                        else price = it.prices[lv];
                        break;
                    }
            }
            if (reason == "" && r.credits < price) reason = "UANG KURANG";
            return reason == "";
        }

        void Buy(ShopItem it)
        {
            if (!CanBuy(it, out _, out int price)) { AudioManager.I.Play("sfx_ui_error"); return; }
            var r = Game.I.run;
            r.credits -= price;
            switch (it.id)
            {
                case "shotgun": r.hasShotgun = true; r.SetReserve(WeaponId.Shotgun, 36); break;
                case "rifle": r.hasRifle = true; r.SetReserve(WeaponId.Rifle, 150); break;
                case "smg": case "sniper": case "scar":
                    { var w = ShopGun(it.id).Value; r.Give(w); r.SetReserve(w, Mathf.Max(r.Reserve(w), Balance.Weapons[(int)w].startReserve)); break; }
                case "silencer": r.hasSilencer = true; break;
                case "ammo_smg": case "ammo_sniper": case "ammo_scar":
                    { ShopAmmo(it.id, out var w, out int add); r.SetReserve(w, r.Reserve(w) + add); break; }
                case "ammo_shotgun": r.SetReserve(WeaponId.Shotgun, r.shotgunReserve + 12); break;
                case "ammo_rifle": r.SetReserve(WeaponId.Rifle, r.rifleReserve + 60); break;
                case "grenade": r.grenades = Mathf.Min(Balance.MaxGrenades, r.grenades + 3); break;
                default: r.LevelUp(it.id); break;
            }
            r.Save();
            AudioManager.I.Play("sfx_ui_buy");
            ShowArmory();
        }

        // -------------------------------------------------------------- HUD
        public void ShowHUD()
        {
            if (screen) Destroy(screen.gameObject);
            screen = null;
            CloseModal();
            if (!hud) hud = HUD.Create(hudScaler.transform);
            hud.gameObject.SetActive(true);
            back = null;
        }

        public void ShowPause()
        {
            var s = NewScreen(true);
            Dim(s, 0.6f);
            var f = overFrame = OverFrame(s);
            UIKit.Panel(f, 100, 34, 120, 112);
            UIKit.Text(f, "PAUSE", 100, 42, 120, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            UIKit.Button(f, "LANJUTKAN", 115, 66, 90, 14, Game.I.Resume, true, UIKit.Amber);
            UIKit.Button(f, "ULANGI MISI", 115, 84, 90, 14, () => Confirm("ULANGI MISI DARI AWAL?", Game.I.Retry));
            UIKit.Button(f, "SETTINGS", 115, 102, 90, 14, () => ShowSettings(ShowPause));
            UIKit.Button(f, "MAIN MENU", 115, 120, 90, 14, () => Confirm("PROGRES MISI INI HILANG?", Game.I.ShowMainMenu));
            back = Game.I.Resume;
        }

        // ------------------------------------------------------- inventory
        // TAB: daftar 7 senjata (klik untuk memegang), status, granat, kartu, dan detail senjata aktif.
        // --------------------------------------------------------- hasil misi
        IEnumerator CountUp(PixelText[] vals, (string, string)[] lines)
        {
            for (int i = 0; i < vals.Length; i++)
            {
                yield return new WaitForSecondsRealtime(0.25f);
                if (!vals[i]) yield break;
                string target = lines[i].Item2;
                string digits = target.TrimEnd(' ', 'C', 'R', '%');
                if (int.TryParse(digits, out int n) && n > 0)
                {
                    string suffix = target.Substring(digits.Length);
                    float t = 0;
                    while (t < 0.5f)
                    {
                        t += Time.unscaledDeltaTime;
                        if (!vals[i]) yield break;
                        vals[i].Text = Mathf.RoundToInt(Mathf.Lerp(0, n, t / 0.5f)) + suffix;
                        AudioManager.I.Play("sfx_ui_count_tick", 0.5f, 0f);
                        yield return new WaitForSecondsRealtime(0.04f);
                    }
                }
                vals[i].Text = target;
            }
        }

        public static string Clock(float sec)
        {
            int s = Mathf.FloorToInt(sec);
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }
    }
}
