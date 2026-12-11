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
    public class UIRoot : MonoBehaviour
    {
        public static UIRoot I;
        internal static void ResetStatics() { I = null; }
        Canvas canvas;
        RectTransform root, screen, modal;
        HUD hud;
        Action back;      // aksi tombol Esc untuk layar saat ini
        Action modalBack;
        string selectedItem = "shotgun";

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
            UIKit.Panel(f, 70, 60, 180, 60);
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
            UIKit.Panel(f, 50, top, 220, h);
            if (locked) { Padlock(f, 160, top + 22); top += 30; }
            UIKit.Text(f, title, 50, top + 12, 220, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            UIKit.Text(f, text, 62, top + 34, 196, 16, UIKit.White, 1, TextAnchor.UpperCenter, true);
            UIKit.Button(f, "KEMBALI", 120, top + 52, 80, 14, CloseModal);
            modalBack = null;
        }

        // CONTINUE saat chapter 1 sudah tamat / saat belum ada save
        public void ShowComingSoon(int chapter) => Notice("CHAPTER " + chapter + "\nCOMING SOON", "", true);
        public void ShowNoSave() => Notice("BELUM ADA SAVE", "MULAI DARI NEW GAME DULU.", false);

        // ------------------------------------------------------- main menu
        public void ShowMainMenu()
        {
            var s = NewScreen();
            var bg = UIKit.Stretch(s, "Background").gameObject.AddComponent<Image>();
            bg.sprite = Art.Single("v2/menu_bg") ?? Art.Single("menu_bg");
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var scene = Frame(s);
            StartCoroutine(MenuScene(scene));
            var flicker = UIKit.Stretch(s, "Flicker").gameObject.AddComponent<Image>();
            flicker.color = new Color(0, 0, 0, 0); flicker.raycastTarget = false;
            StartCoroutine(Flicker(flicker));
            var f = Frame(s);
            UIKit.Fill(f, 0, 0, 150, 180, new Color(0.03f, 0.03f, 0.05f, 0.55f));
            UIKit.Img(f, Art.Single("logo"), 8, 10, 168, 64);
            UIKit.Text(f, "ZOMBIE SURVIVAL", 22, 76, 140, 8, UIKit.Grey);
            float y = 88; // tombol dirapatkan (jarak 16) agar KELUAR tidak menimpa teks versi di bawah
            UIKit.Button(f, "NEW GAME", 20, y, 100, 14, ShowChapterSelect, true, UIKit.Amber);
            y += 16;
            UIKit.Button(f, "CONTINUE", 20, y, 100, 14, Game.I.Continue, true, RunState.HasSave() ? (Color?)null : UIKit.Grey); y += 16;
            UIKit.Button(f, "SETTINGS", 20, y, 100, 14, () => ShowSettings(ShowMainMenu)); y += 16;
            UIKit.Button(f, "KREDIT TIM", 20, y, 100, 14, ShowCredits); y += 16;
            UIKit.Button(f, "KELUAR", 20, y, 100, 14, Game.I.Quit);
        }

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
            // api beranimasi di atas latar (posisi sama dengan Tools/art/make_menu_bg.ps1)
            var fires = new List<Image>();
            foreach (var fp in new[] { new Vector3(276, 100, 1.5f), new Vector3(262, 104, 1.0f), new Vector3(134, 94, 1.0f) })
            {
                var fr = UIKit.Rect(layer, "Fire", new Vector2(0, 1), new Vector2(fp.x, -fp.y), new Vector2(29 * fp.z, 29 * fp.z), new Vector2(0.5f, 0.03f));
                var fi = fr.gameObject.AddComponent<Image>(); fi.sprite = Fire.Flame; fi.material = Fire.FlameUi; fi.raycastTarget = false;
                fi.color = Fire.FlameData(Mathf.Repeat(fp.x * 0.0137f, 0.9f) + 0.06f, 1f);
                fires.Add(fi);
            }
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
            var goreSpr = Art.Image("v3/monsters/gore_green", 16f, new Vector2(0.5f, 0.5f));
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
                foreach (var f in fires) f.transform.SetAsFirstSibling(); // api di belakang aktor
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

        // ------------------------------------------------ pilih chapter
        // Chapter 1 bisa dimainkan; chapter 2-5 terkunci (gembok + COMING SOON).
        void ShowChapterSelect()
        {
            var s = NewScreen();
            var bg = UIKit.Stretch(s, "Background").gameObject.AddComponent<Image>();
            bg.sprite = Art.Single("v2/menu_bg") ?? Art.Single("menu_bg");
            bg.color = new Color(0.35f, 0.35f, 0.4f, 1f);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            Dim(s, 0.45f);
            var f = Frame(s);
            UIKit.Text(f, "PILIH CHAPTER", 0, 18, 320, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            bool hasSave = RunState.HasSave();
            var thumb = Art.Single("v2/menu_bg") ?? Art.Single("menu_bg");
            const float cw = 58, gap = 4, top = 44, ch = 104;
            for (int i = 0; i < 5; i++)
            {
                float x = 7 + i * (cw + gap);
                bool locked = i > 0;
                UIKit.Panel(f, x, top, cw, ch, locked ? new Color(0.55f, 0.55f, 0.6f, 1f) : (Color?)null);
                UIKit.Text(f, "CHAPTER " + (i + 1), x, top + 6, cw, 8, locked ? UIKit.Grey : UIKit.White, 1, TextAnchor.UpperCenter);
                if (thumb) UIKit.Img(f, thumb, x + 4, top + 18, cw - 8, 28, locked ? new Color(0.12f, 0.12f, 0.15f, 1f) : Color.white);
                else UIKit.Fill(f, x + 4, top + 18, cw - 8, 28, new Color(0.1f, 0.1f, 0.12f, 1f));
                if (!locked)
                {
                    UIKit.Text(f, "KOTA\nHANCUR", x, top + 52, cw, 16, UIKit.Amber, 1, TextAnchor.UpperCenter);
                    UIKit.Button(f, "MAIN", x + 7, top + 82, cw - 14, 14, () =>
                    {
                        if (hasSave) Confirm("TIMPA PROGRES YANG TERSIMPAN?", Game.I.NewGame); else Game.I.NewGame();
                    }, true, UIKit.Amber);
                }
                else
                {
                    Padlock(f, x + cw * 0.5f, top + 32);
                    string name = i == 1 ? "RUMAH\nSAKIT" : null; // nama chapter yang sudah direncanakan
                    if (name != null) UIKit.Text(f, name, x, top + 52, cw, 16, UIKit.Grey, 1, TextAnchor.UpperCenter);
                    UIKit.Text(f, "COMING\nSOON", x, name != null ? top + 74 : top + 60, cw, 16, UIKit.Amber, 1, TextAnchor.UpperCenter);
                }
            }
            UIKit.Button(f, "KEMBALI", 120, 158, 80, 14, ShowMainMenu);
            back = ShowMainMenu;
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

        void ShowCredits()
        {
            var s = NewScreen();
            Dim(s, 1f);
            var f = Frame(s);
            UIKit.Img(f, Art.Single("logo"), 76, 6, 168, 64);
            UIKit.Panel(f, 50, 74, 220, 82);
            UIKit.Text(f, "TIM PENGEMBANG", 50, 80, 220, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
            UIKit.Text(f, "24523034  MOCHAMMAD HANIF\n24523052  PRADIPTA PRAMATYA PANHAR\n24523062  MUHAMMAD HAFIZH HAKIM\n24523135  JANU FARRAS SAGUNA",
                58, 94, 204, 40, UIKit.White, 1, TextAnchor.UpperCenter);
            UIKit.Text(f, "UNITY 6 - URP 2D. SPRITE, SFX, DAN MUSIK DIBUAT PROSEDURAL.", 56, 136, 208, 16, UIKit.Grey, 1, TextAnchor.UpperCenter, true);
            UIKit.Button(f, "KEMBALI", 120, 160, 80, 14, ShowMainMenu);
            back = ShowMainMenu;
        }

        // ------------------------------------------------------- settings
        public void ShowSettings(Action onBack)
        {
            bool overHud = Game.I.State == GameState.Paused;
            var s = NewScreen(overHud);
            Dim(s, overHud ? 0.7f : 1f);
            var f = overHud ? overFrame = OverFrame(s) : Frame(s);
            UIKit.Panel(f, 60, 20, 200, 140);
            UIKit.Text(f, "SETTINGS", 60, 28, 200, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            float y = 52;
            void Volume(string label, Func<int> get, Action<int> set)
            {
                UIKit.Text(f, label, 72, y + 3, 70, 8, UIKit.White);
                UIKit.Button(f, "-", 150, y, 14, 12, () => { set(get() - 10); ShowSettings(onBack); });
                UIKit.Text(f, get().ToString(), 166, y + 3, 28, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
                UIKit.Button(f, "+", 196, y, 14, 12, () => { set(get() + 10); ShowSettings(onBack); });
                y += 16;
            }
            void Toggle(string label, Func<bool> get, Action<bool> set)
            {
                UIKit.Text(f, label, 72, y + 3, 90, 8, UIKit.White);
                UIKit.Button(f, get() ? "ON" : "OFF", 150, y, 60, 12, () => { set(!get()); ShowSettings(onBack); }, true, get() ? UIKit.Green : UIKit.Red);
                y += 16;
            }
            Volume("MASTER", () => Settings.Master, v => Settings.Master = v);
            Volume("MUSIC", () => Settings.Music, v => Settings.Music = v);
            Volume("SFX", () => Settings.Sfx, v => Settings.Sfx = v);
            Toggle("FULLSCREEN", () => Settings.Fullscreen, v => Settings.Fullscreen = v);
            Toggle("SCREEN SHAKE", () => Settings.Shake, v => Settings.Shake = v);
            UIKit.Button(f, "KEMBALI", 120, 140, 80, 14, onBack);
            back = onBack;
        }

        // ---------------------------------------------------------- armory
        public void ShowArmory()
        {
            var s = NewScreen();
            Dim(s, 1f);
            var run = Game.I.run;
            var f = Frame(s);
            int m = run.nextMission;
            UIKit.Text(f, "ARMORY", 6, 5, 80, 16, UIKit.Amber, 2);
            UIKit.Text(f, "MISI " + m + ": " + Balance.MissionNames[Mathf.Clamp(m, 1, 3)], 84, 10, 130, 8, UIKit.Grey);
            UIKit.Text(f, "CREDITS " + run.credits, 214, 7, 100, 8, UIKit.Amber, 1, TextAnchor.UpperRight);
            UIKit.Text(f, "KILLS " + run.kills, 214, 16, 100, 8, UIKit.White, 1, TextAnchor.UpperRight);

            UIKit.Panel(f, 4, 26, 172, 130);
            float y = 30;
            string cat = "";
            foreach (var it in Balance.Shop)
            {
                if (it.category != cat)
                {
                    cat = it.category;
                    UIKit.Text(f, cat, 10, y, 100, 8, UIKit.Grey);
                    y += 8;
                }
                var item = it;
                bool sel = it.id == selectedItem;
                var row = UIKit.Fill(f, 8, y, 164, 9, sel ? new Color(0.95f, 0.69f, 0.2f, 0.25f) : new Color(0, 0, 0, 0.01f));
                row.raycastTarget = true;
                var b = row.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { selectedItem = item.id; AudioManager.I.Play("sfx_ui_click"); ShowArmory(); });
                var hv = row.gameObject.AddComponent<UIHover>();
                CanBuy(it, out var reason, out var price);
                var nameT = UIKit.Text(f, it.name, 12, y + 1, 110, 8, sel ? UIKit.Amber : UIKit.White);
                hv.label = nameT; hv.normal = nameT.color; hv.button = b;
                string right = reason == "DIMILIKI" || reason == "MAKS" ? reason : price + " CR";
                UIKit.Text(f, right, 110, y + 1, 58, 8, reason == "" ? UIKit.Amber : UIKit.Grey, 1, TextAnchor.UpperRight);
                int maxLv = it.category == "UPGRADE" ? it.prices.Length : 0;
                if (maxLv > 0)
                {
                    int lv = run.Level(it.id);
                    for (int k = 0; k < maxLv; k++) UIKit.Fill(f, 96 + k * 4, y + 3, 3, 3, k < lv ? UIKit.Amber : new Color(0.3f, 0.33f, 0.4f));
                }
                y += 9;
            }

            // panel detail
            var sel2 = Array.Find(Balance.Shop, x => x.id == selectedItem) ?? Balance.Shop[0];
            UIKit.Panel(f, 180, 26, 136, 130);
            UIKit.Text(f, sel2.name, 186, 32, 126, 8, UIKit.Amber);
            UIKit.Text(f, sel2.desc, 186, 44, 126, 30, UIKit.White, 1, TextAnchor.UpperLeft, true);
            UIKit.Text(f, Preview(sel2), 186, 76, 126, 20, UIKit.Green, 1, TextAnchor.UpperLeft, true);
            bool can = CanBuy(sel2, out var why, out var cost);
            UIKit.Button(f, can ? "BELI  " + cost + " CR" : (why == "" ? "BELI" : why), 186, 96, 124, 14, () => Buy(sel2), can, UIKit.Amber);

            // ringkasan loadout
            UIKit.Fill(f, 186, 114, 124, 1, new Color(0.48f, 0.53f, 0.6f, 0.5f));
            string load = "HP " + (int)run.MaxHP + "  ARMOR " + (int)run.StartArmor + "/" + (int)run.ArmorCap + "  GRANAT " + run.grenades;
            UIKit.Text(f, load, 186, 118, 126, 8, UIKit.Grey);
            // senjata yang dimiliki (SMG, SNIPER, M60 & SCAR-L hanya bisa ditemukan di lapangan)
            var owned = new System.Collections.Generic.List<string>();
            for (int i = 0; i < Balance.Weapons.Length; i++)
            {
                var wid = (WeaponId)i;
                if (!run.Owns(wid)) continue;
                int res = run.Reserve(wid);
                owned.Add(Balance.Weapons[i].name + (res >= 0 ? " " + res : ""));
            }
            UIKit.Text(f, string.Join("  ", owned), 186, 128, 126, 18, UIKit.Grey, 1, TextAnchor.UpperLeft, true);
            UIKit.Text(f, "SENJATA LAIN: CARI DI PETA", 186, 147, 126, 8, new Color(0.48f, 0.53f, 0.6f, 0.8f));

            UIKit.Button(f, "MULAI MISI " + m, 196, 161, 120, 15, Game.I.StartMission, true, UIKit.Amber);
            UIKit.Button(f, "MAIN MENU", 4, 161, 80, 15, Game.I.ShowMainMenu);
            back = null;
        }

        string Preview(ShopItem it)
        {
            var r = Game.I.run;
            switch (it.id)
            {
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
            if (reason == "" && r.credits < price) reason = "CREDIT KURANG";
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
                case "ammo_shotgun": r.SetReserve(WeaponId.Shotgun, r.shotgunReserve + 12); break;
                case "ammo_rifle": r.SetReserve(WeaponId.Rifle, r.rifleReserve + 60); break;
                case "grenade": r.grenades = Mathf.Min(Balance.MaxGrenades, r.grenades + 3); break;
                default: r.LevelUp(it.id); break;
            }
            r.Save();
            AudioManager.I.Play("sfx_ui_buy");
            ShowArmory();
        }

        // --------------------------------------------------------- briefing
        public void ShowBriefing(int n, LevelJson data)
        {
            var s = NewScreen();
            Dim(s, 0.72f);
            var f = Frame(s);
            UIKit.Panel(f, 30, 8, 260, 166);
            UIKit.Text(f, "MISI " + n, 40, 15, 120, 8, UIKit.Amber);
            UIKit.Text(f, data.name, 40, 25, 240, 16, UIKit.White, 2);
            UIKit.Fill(f, 40, 42, 240, 1, new Color(0.48f, 0.53f, 0.6f, 0.6f));
            var bt = UIKit.Text(f, data.briefing, 40, 47, 240, 50, UIKit.White, 1, TextAnchor.UpperLeft, true);
            float y = 47 + bt.PreferredHeight(240) + 7;
            UIKit.Text(f, "OBJEKTIF", 40, y, 100, 8, UIKit.Amber);
            y += 10;
            foreach (var o in data.objectives) { UIKit.Text(f, "> " + o.text, 46, y, 230, 8, UIKit.Grey); y += 9; }
            UIKit.Button(f, "MULAI  [SPASI]", 110, 155, 100, 14, Game.I.BeginPlay, true, UIKit.Amber);
            back = Game.I.ShowArmory;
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
        public void ShowInventory()
        {
            var pl = Player.I;
            var run = Game.I.run;
            if (!pl || run == null) return;
            var s = NewScreen(true);
            Dim(s, 0.72f);
            var f = overFrame = OverFrame(s);
            UIKit.Panel(f, 8, 8, 304, 164);
            UIKit.Text(f, "INVENTORY", 16, 14, 150, 16, UIKit.Amber, 2);
            UIKit.Text(f, "[TAB] TUTUP", 206, 18, 98, 8, UIKit.Grey, 1, TextAnchor.UpperRight);
            UIKit.Fill(f, 14, 32, 292, 1, new Color(0.48f, 0.53f, 0.6f, 0.5f));

            // --- senjata
            UIKit.Text(f, "SENJATA", 16, 36, 80, 8, UIKit.Grey);
            float y = 46; const float RowH = 16f; // 7 baris muat di panel
            for (int i = 0; i < Balance.Weapons.Length; i++)
            {
                var w = Balance.Weapons[i];
                var id = w.id;
                bool owned = run.Owns(id), equipped = pl.cur == id;
                var row = UIKit.Fill(f, 14, y, 180, RowH, equipped ? new Color(0.95f, 0.69f, 0.2f, 0.22f) : new Color(1f, 1f, 1f, owned ? 0.05f : 0.02f));
                if (equipped) { UIKit.Fill(f, 14, y, 2, RowH, UIKit.Amber); }
                if (owned && !equipped)
                {
                    row.raycastTarget = true;
                    var b = row.gameObject.AddComponent<Button>();
                    b.transition = Selectable.Transition.None;
                    b.onClick.AddListener(() => { if (Player.I && Player.I.Equip(id)) AudioManager.I.Play("sfx_ui_click"); ShowInventory(); });
                }
                var gs = Art.Gun(w);
                if (gs)
                {
                    float gk = Mathf.Min(1f, 15f / Art.Size(gs).y), gw = Art.Size(gs).x * gk, gh = Art.Size(gs).y * gk;
                    UIKit.Img(f, gs, 20 + Mathf.Floor((66 - gw) / 2f), y + Mathf.Floor((RowH - gh) / 2f), gw, gh, owned ? Color.white : new Color(0f, 0f, 0f, 0.55f));
                }
                UIKit.Text(f, equipped ? "DIPEGANG" : "[" + (i + 1) + "]", 132, y + 1, 60, 8, equipped ? UIKit.Amber : UIKit.Grey, 1, TextAnchor.UpperRight);
                if (owned)
                {
                    UIKit.Text(f, w.name, 90, y + 1, 82, 8, equipped ? UIKit.Amber : UIKit.White);
                    string res = pl.reserve[i] < 0 ? "INF" : pl.reserve[i].ToString();
                    UIKit.Text(f, "MAG " + pl.mag[i] + "/" + w.mag + "  CAD " + res, 90, y + 8.5f, 100, 8, UIKit.Grey);
                }
                else
                {
                    UIKit.Text(f, "???", 90, y + 1, 82, 8, UIKit.Grey);
                    UIKit.Text(f, "BELUM DITEMUKAN", 90, y + 8.5f, 100, 8, new Color(0.48f, 0.53f, 0.6f, 0.7f));
                }
                y += 17.5f;
            }

            // --- status
            float x = 200;
            UIKit.Text(f, "STATUS", x, 36, 80, 8, UIKit.Grey);
            UIKit.Text(f, "HP " + Mathf.CeilToInt(pl.hp) + "/" + Mathf.CeilToInt(pl.maxHp), x, 46, 104, 8, UIKit.White);
            UIKit.Fill(f, x, 55, 104, 4, new Color(0.05f, 0.06f, 0.08f, 0.9f));
            UIKit.Fill(f, x, 55, Mathf.Round(104 * Mathf.Clamp01(pl.hp / pl.maxHp)), 4, UIKit.Red);
            UIKit.Text(f, "ARMOR " + Mathf.CeilToInt(pl.armor) + "/" + Mathf.CeilToInt(pl.armorCap), x, 62, 104, 8, UIKit.White);
            UIKit.Fill(f, x, 71, 104, 3, new Color(0.05f, 0.06f, 0.08f, 0.9f));
            UIKit.Fill(f, x, 71, Mathf.Round(104 * Mathf.Clamp01(pl.armor / Mathf.Max(1, pl.armorCap))), 3, UIKit.Blue);

            var gren = Art.Icon("v3/city/drop_grenade");
            if (gren) UIKit.Img(f, gren, x + 1, 78, 16, 20);
            UIKit.Text(f, "X" + run.grenades, x + 21, 85, 30, 8, UIKit.White);
            var ms = Mission.I;
            UIKit.Text(f, "KARTU", x + 41, 85, 30, 8, UIKit.Grey);
            UIKit.Img(f, Art.Frame("pickups", 4), x + 72, 81, 16, 16, ms && ms.redKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f));
            UIKit.Img(f, Art.Frame("pickups", 5), x + 88, 81, 16, 16, ms && ms.blueKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f));

            // --- detail senjata yang dipegang
            UIKit.Fill(f, x, 101, 104, 1, new Color(0.48f, 0.53f, 0.6f, 0.5f));
            var d = pl.Def;
            UIKit.Text(f, d.name, x, 105, 104, 8, UIKit.Amber);
            UIKit.Text(f, d.desc ?? "", x, 115, 104, 26, UIKit.White, 1, TextAnchor.UpperLeft, true);
            string dmg = d.pellets > 1 ? d.pellets + "X" + d.damage : d.damage.ToString("0");
            UIKit.Text(f, "DMG " + dmg + "  " + d.rate.ToString("0.#") + "/DTK\nMAG " + d.mag + "  JARAK " + d.range.ToString("0"), x, 142, 104, 18, UIKit.Grey);
            UIKit.Text(f, "CR " + run.credits + "   KILLS " + (ms ? ms.kills : 0), x, 162, 104, 8, UIKit.Amber);
            back = Game.I.CloseInventory;
        }

        // --------------------------------------------------------- hasil misi
        public void ShowMissionComplete(MissionResult r)
        {
            var s = NewScreen();
            Dim(s, 0.8f);
            var f = Frame(s);
            UIKit.Panel(f, 60, 16, 200, 150);
            UIKit.Text(f, r.number >= Balance.LastMission ? "MISI SELESAI" : "MISI " + r.number + " SELESAI", 60, 24, 200, 16, UIKit.Green, 2, TextAnchor.UpperCenter);
            var lines = new (string, string)[]
            {
                ("KILLS", r.kills.ToString()), ("WAKTU", Clock(r.time)), ("AKURASI", Mathf.RoundToInt(r.accuracy * 100) + "%"),
                ("CREDIT DARI KILL", r.creditsKill.ToString()), ("CREDIT DARI PICKUP", r.creditsPickup.ToString()),
                ("BONUS MISI", r.bonus.ToString()), ("TOTAL", r.Total + " CR"),
            };
            var vals = new PixelText[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                float y = 48 + i * 12;
                bool total = i == lines.Length - 1;
                if (total) UIKit.Fill(f, 76, y - 3, 168, 1, new Color(0.48f, 0.53f, 0.6f, 0.6f));
                UIKit.Text(f, lines[i].Item1, 76, y, 110, 8, total ? UIKit.Amber : UIKit.White);
                vals[i] = UIKit.Text(f, "", 180, y, 64, 8, UIKit.Amber, 1, TextAnchor.UpperRight);
            }
            StartCoroutine(CountUp(vals, lines));
            UIKit.Button(f, r.number >= 3 ? "LANJUT" : r.number >= Balance.LastMission ? "SELESAI" : "KE ARMORY", 110, 144, 100, 14, () => Game.I.AfterMissionComplete(r), true, UIKit.Amber);
            back = null;
        }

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

        public void ShowGameOver(MissionResult r)
        {
            var s = NewScreen();
            Dim(s, 0.75f);
            var f = Frame(s);
            UIKit.Text(f, "KAMU TEWAS", 0, 46, 320, 24, UIKit.Red, 3, TextAnchor.UpperCenter);
            UIKit.Text(f, "KILLS " + r.kills + "     WAKTU " + Clock(r.time), 0, 80, 320, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            UIKit.Button(f, "ULANGI MISI", 100, 104, 120, 15, Game.I.Retry, true, UIKit.Amber);
            UIKit.Button(f, "MAIN MENU", 100, 124, 120, 15, Game.I.ShowMainMenu);
            back = null;
        }

        public void ShowVictory(RunState run)
        {
            var s = NewScreen();
            var bg = UIKit.Stretch(s, "Background").gameObject.AddComponent<Image>();
            bg.sprite = Art.Single("v2/menu_bg") ?? Art.Single("menu_bg");
            bg.color = new Color(0.5f, 0.6f, 0.5f);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            Dim(s, 0.5f);
            var f = Frame(s);
            UIKit.Img(f, Art.Single("logo"), 76, 8, 168, 64);
            UIKit.Text(f, "KAMU SELAMAT!", 0, 78, 320, 16, UIKit.Green, 2, TextAnchor.UpperCenter);
            UIKit.Text(f, "MUTANT TUMBANG DAN FASILITAS DITINGGALKAN.", 0, 98, 320, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            UIKit.Panel(f, 90, 110, 140, 40);
            UIKit.Text(f, "TOTAL KILLS\nTOTAL CREDIT\nTOTAL WAKTU", 98, 116, 70, 30, UIKit.White);
            UIKit.Text(f, run.kills + "\n" + run.creditsEarnedTotal + "\n" + Clock(run.timeSeconds), 150, 116, 72, 30, UIKit.Amber, 1, TextAnchor.UpperRight);
            UIKit.Button(f, "MAIN MENU", 120, 158, 80, 14, Game.I.ShowMainMenu, true, UIKit.Amber);
            back = null;
        }
    }
}
