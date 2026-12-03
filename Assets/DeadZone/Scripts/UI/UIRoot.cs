using System;
using System.Collections;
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
            if (!FindFirstObjectByType<EventSystem>())
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(parent, false);
            }
            I.UpdateScale();
        }

        int lastW, lastH;
        void UpdateScale()
        {
            if (Screen.width == lastW && Screen.height == lastH) return;
            lastW = Screen.width; lastH = Screen.height;
            int s = Mathf.Max(1, Mathf.Min(Screen.width / 320, Screen.height / 180));
            GetComponent<CanvasScaler>().scaleFactor = s;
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
            var f = Frame(modal);
            UIKit.Panel(f, 70, 60, 180, 60);
            UIKit.Text(f, text, 78, 70, 164, 24, UIKit.White, 1, TextAnchor.UpperCenter, true);
            UIKit.Button(f, "YA", 90, 98, 64, 14, () => { CloseModal(); yes(); }, true, UIKit.Red);
            UIKit.Button(f, "TIDAK", 166, 98, 64, 14, CloseModal);
            modalBack = null;
        }

        // ------------------------------------------------------- main menu
        public void ShowMainMenu()
        {
            var s = NewScreen();
            var bg = UIKit.Stretch(s, "Background").gameObject.AddComponent<Image>();
            bg.sprite = Art.Single("menu_bg");
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            var flicker = UIKit.Stretch(s, "Flicker").gameObject.AddComponent<Image>();
            flicker.color = new Color(0, 0, 0, 0); flicker.raycastTarget = false;
            StartCoroutine(Flicker(flicker));
            var f = Frame(s);
            UIKit.Fill(f, 0, 0, 150, 180, new Color(0.03f, 0.03f, 0.05f, 0.55f));
            UIKit.Img(f, Art.Single("logo"), 8, 10, 168, 64);
            UIKit.Text(f, "ZOMBIE SURVIVAL", 22, 76, 140, 8, UIKit.Grey);
            bool hasSave = RunState.HasSave();
            float y = 92;
            UIKit.Button(f, "NEW GAME", 20, y, 100, 14, () =>
            {
                if (hasSave) Confirm("TIMPA PROGRES YANG TERSIMPAN?", Game.I.NewGame); else Game.I.NewGame();
            }, true, UIKit.Amber);
            y += 17;
            if (hasSave) { UIKit.Button(f, "CONTINUE", 20, y, 100, 14, Game.I.Continue); y += 17; }
            UIKit.Button(f, "SETTINGS", 20, y, 100, 14, () => ShowSettings(ShowMainMenu)); y += 17;
            UIKit.Button(f, "KREDIT TIM", 20, y, 100, 14, ShowCredits); y += 17;
            UIKit.Button(f, "KELUAR", 20, y, 100, 14, Game.I.Quit);
            UIKit.Text(f, "V1.0  GAME DEVELOPMENT COURSE", 4, 171, 200, 8, new Color(0.48f, 0.53f, 0.6f, 0.8f));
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
            var f = Frame(s);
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
            string load = "HP " + (int)run.MaxHP + "  ARMOR " + (int)run.StartArmor + "/" + (int)run.ArmorCap + "\n" +
                          "PISTOL" + (run.hasShotgun ? "  SHOTGUN " + run.shotgunReserve : "") + (run.hasRifle ? "\nRIFLE " + run.rifleReserve : "") +
                          "\nGRANAT " + run.grenades;
            UIKit.Text(f, load, 186, 118, 126, 36, UIKit.Grey);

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
            if (!hud) hud = HUD.Create(root);
            hud.gameObject.SetActive(true);
            back = null;
        }

        public void ShowPause()
        {
            var s = NewScreen(true);
            Dim(s, 0.6f);
            var f = Frame(s);
            UIKit.Panel(f, 100, 34, 120, 112);
            UIKit.Text(f, "PAUSE", 100, 42, 120, 16, UIKit.Amber, 2, TextAnchor.UpperCenter);
            UIKit.Button(f, "LANJUTKAN", 115, 66, 90, 14, Game.I.Resume, true, UIKit.Amber);
            UIKit.Button(f, "ULANGI MISI", 115, 84, 90, 14, () => Confirm("ULANGI MISI DARI AWAL?", Game.I.Retry));
            UIKit.Button(f, "SETTINGS", 115, 102, 90, 14, () => ShowSettings(ShowPause));
            UIKit.Button(f, "MAIN MENU", 115, 120, 90, 14, () => Confirm("PROGRES MISI INI HILANG?", Game.I.ShowMainMenu));
            back = Game.I.Resume;
        }

        // --------------------------------------------------------- hasil misi
        public void ShowMissionComplete(MissionResult r)
        {
            var s = NewScreen();
            Dim(s, 0.8f);
            var f = Frame(s);
            UIKit.Panel(f, 60, 16, 200, 150);
            UIKit.Text(f, "MISI " + r.number + " SELESAI", 60, 24, 200, 16, UIKit.Green, 2, TextAnchor.UpperCenter);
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
            UIKit.Button(f, r.number >= 3 ? "LANJUT" : "KE ARMORY", 110, 144, 100, 14, () => Game.I.AfterMissionComplete(r), true, UIKit.Amber);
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
            bg.sprite = Art.Single("menu_bg");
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
