using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Layar di luar permainan: lobby, pilih chapter, armory, briefing, hasil misi/ending, dan game over.
    // Adegan tentara vs zombie di lobby ada di UIRoot.MenuScene; bahan gambarnya di MenuKit.
    public partial class UIRoot
    {
        static readonly Color EmberCol = new Color(1f, 0.5f, 0.18f, 0.95f), MistCol = new Color(0.62f, 0.34f, 0.30f), DawnMist = new Color(1f, 0.80f, 0.62f);

        static RawImage Logo(Transform p, float x, float y, float w) => MenuKit.Raw(p, MenuKit.Tex("logo"), x, y, w, w * 760f / 1600f, Color.white);

        // layar memudar dari hitam
        IEnumerator FromBlack(RectTransform s, float time)
        {
            var im = UIKit.Stretch(s, "Fade").gameObject.AddComponent<Image>(); im.raycastTarget = false;
            for (float t = 0; t < time && im; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { im.color = new Color(0, 0, 0, 1f - t / time); yield return null; }
            if (im) Destroy(im.gameObject);
        }

        // ------------------------------------------------------------ lobby
        public void ShowMainMenu()
        {
            var s = NewScreen();
            MenuWorld.Show(); // latar 3D: kota Chapter 1 di belakang menu
            if (MenuWorld.Live) MenuFx.Add(s, 26, EmberCol, 0f, MistCol);
            else MainMenuPainted(s);

            // sisi kiri digelapkan supaya menu terbaca
            var shade = MenuKit.Cover(s, MenuKit.FadeRight, new Color(0.012f, 0.008f, 0.014f, 0.94f)).rectTransform;
            shade.anchorMax = new Vector2(0.62f, 1f);
            var flicker = UIKit.Stretch(s, "Flicker").gameObject.AddComponent<Image>();
            flicker.color = new Color(0, 0, 0, 0); flicker.raycastTarget = false;
            StartCoroutine(Flicker(flicker));
            MainMenuButtons(s);
        }

        // cadangan bila latar 3D gagal dibangun: lukisan malam + tentara 2D
        void MainMenuPainted(RectTransform s)
        {
            var bg = MenuKit.Backdrop(s, "menu_night", Color.white, false).rectTransform;
            // api di dua bangkai mobil (titiknya sama dengan Tools/art/MenuScenes.cs, piksel / 6)
            foreach (var p in new[] { new Vector3(291, 99, 1.5f), new Vector3(281, 101, 1.0f), new Vector3(135, 99, 1.15f), new Vector3(128, 101, 0.75f) })
            {
                var r = UIKit.Rect(bg, "Fire", new Vector2(p.x / 320f, 1f - p.y / 180f), Vector2.zero, new Vector2(29, 29) * p.z, new Vector2(0.5f, 0.03f));
                var fi = r.gameObject.AddComponent<Image>(); fi.sprite = Fire.Flame; fi.material = Fire.FlameUi; fi.raycastTarget = false;
                fi.color = Fire.FlameData(Mathf.Repeat(p.x * 0.0137f, 0.9f) + 0.06f, 1f);
            }
            StartCoroutine(MenuScene(Frame(s)));
            var fx = MenuFx.Add(s, 34, EmberCol, 0.34f, MistCol);
            fx.Beams(bg, new Vector2(164, 53.6f), new Vector2(300, 53.6f));
        }

        void MainMenuButtons(RectTransform s)
        {
            var f = Frame(s);
            MenuIntro.On(Logo(f, 3, 6, 152), 0.15f, new Vector2(0, 6), 1.12f, 0.7f); // logo & tombol diperbesar
            bool save = RunState.HasSave();
            float y = 86; int i = 0;
            void Item(string label, Action act, bool main = false, bool dim = false)
            {
                var b = MenuKit.Btn(f, label, 12, y, 108, 13f, act, main, true, false, 1.0f);
                if (dim) { var m = b.GetComponent<MenuEntry>(); m.normal = UIKit.Grey; }
                MenuIntro.On(b, 0.55f + 0.07f * i++, new Vector2(-20, 0)); y += 15f;
            }
            Item("NEW GAME", ShowChapterSelect, true);
            Item("CONTINUE", Game.I.Continue, false, !save);
            Item("SETTINGS", () => ShowSettings(ShowMainMenu));
            Item("KREDIT TIM", ShowCredits);
            Item("KELUAR", Game.I.Quit);
            MenuKit.Txt(f, "CHAPTER 1: KOTA HANCUR", 190, 171, 122, 6, MenuKit.Soft, 0.6f, TextAnchor.UpperRight);
            StartCoroutine(FromBlack(s, 0.9f));
        }

        // latar layar menu lain: kota 3D yang diredupkan bila ada, kalau tidak lukisan malam
        static void MenuBack(RectTransform s, Color tint, bool blur)
        {
            if (!MenuWorld.Live) { MenuKit.Backdrop(s, "menu_night", tint, blur); return; }
            var im = UIKit.Stretch(s, "WorldDim").gameObject.AddComponent<Image>();
            im.color = new Color(0.01f, 0.008f, 0.012f, 1f - tint.r * 1.2f); im.raycastTarget = false;
        }

        // ------------------------------------------------------------ pilih chapter
        // Chapter 1 bisa dimainkan; chapter 2 (rumah sakit) terbuka setelah chapter 1 tamat (save), chapter 3 stasiun bawah tanah
        // & 4-5 masih terkunci (gembok + SEGERA HADIR).
        void ShowChapterSelect()
        {
            var s = NewScreen();
            MenuBack(s, new Color(0.34f, 0.30f, 0.34f), true);
            MenuFx.Add(s, 16, EmberCol, 0.22f, MistCol);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f));
            var f = Frame(s);
            f.localScale = Vector3.one * 0.84f;
            MenuKit.Title(f, "PILIH CHAPTER", "PERJALANAN KELUAR DARI DEAD ZONE");
            const float top = 32, h = 122;

            // kartu besar chapter 1
            var c = UIKit.TL(f, "Chapter1", 8, top, 118, h); const float W = 118;
            MenuKit.Photo(c, MenuKit.Tex("chapter_1"), 0, 0, W, h, Color.white);
            MenuKit.Raw(c, MenuKit.FadeUp, 0, h * 0.25f, W, h * 0.75f, new Color(0.02f, 0.01f, 0.015f, 1f));
            MenuKit.Border(c, 0, 0, W, h, new Color(0.62f, 0.40f, 0.32f, 0.9f), 1f);
            UIKit.Fill(c, 5, 5, 36, 8, MenuKit.Blood); MenuKit.Txt(c, "TERSEDIA", 5, 5, 36, 8, MenuKit.Bone, 0.6f, TextAnchor.MiddleCenter);
            MenuKit.Txt(c, "CHAPTER 1", 7, 60, W - 14, 6, MenuKit.Gold, 0.75f);
            MenuKit.Txt(c, "KOTA HANCUR", 7, 68.5f, W - 14, 12, MenuKit.Bone, 1.25f);
            MenuKit.Txt(c, "SELAMATKAN SURVIVOR YANG TERTINGGAL, LALU CARI JALAN KELUAR DARI KOTA KARANTINA.", 7, 82, W - 12, 20, MenuKit.Soft, 0.55f, TextAnchor.UpperLeft, true);
            bool save = RunState.HasSave();
            MenuKit.Btn(c, "MAIN", 7, 102, W - 14, 14, () => { if (save) Confirm("TIMPA PROGRES YANG TERSIMPAN?", Game.I.NewGame); else Game.I.NewGame(); }, true);
            MenuIntro.On(c, 0.05f, new Vector2(0, -12));

            var saved = RunState.Load(); bool ch2Open = saved != null && saved.nextMission >= 2 && Balance.LastMission >= 2; // chapter 1 sudah tamat
            for (int i = 1; i < 5; i++)
            {
                const float w = 43; var k = UIKit.TL(f, "Chapter" + (i + 1), 131 + (i - 1) * 46f, top, w, h);
                bool hosp = i == 1, metro = i == 2, known = hosp || metro, open = hosp && ch2Open;
                MenuKit.Photo(k, MenuKit.Tex(hosp ? "chapter_2" : metro ? "chapter_3" : "chapter_1"), 0, 0, w, h, open ? new Color(0.92f, 0.96f, 0.96f) : known ? new Color(0.62f, 0.66f, 0.66f) : new Color(0.10f, 0.09f, 0.11f));
                MenuKit.Raw(k, MenuKit.FadeUp, 0, open ? h * 0.3f : 0, w, open ? h * 0.7f : h, new Color(0.01f, 0.01f, 0.015f, 0.95f));
                MenuKit.Border(k, 0, 0, w, h, open ? new Color(0.62f, 0.40f, 0.32f, 0.9f) : MenuKit.Edge);
                if (!known) UIKit.Text(k, "?", 0, 30, w, 24, new Color(1f, 1f, 1f, 0.14f), 3, TextAnchor.UpperCenter);
                if (open) { UIKit.Fill(k, 3, 4, 37, 8, MenuKit.Blood); MenuKit.Txt(k, "TERSEDIA", 3, 4, 37, 8, MenuKit.Bone, 0.5f, TextAnchor.MiddleCenter); }
                else Padlock(k, w * 0.5f, 66);
                MenuKit.Txt(k, "CHAPTER " + (i + 1), 0, 82, w, 6, open ? MenuKit.Gold : UIKit.Grey, 0.6f, TextAnchor.UpperCenter);
                if (metro) MenuKit.Txt(k, "STASIUN\nBAWAH TANAH", 0, 89, w, 14, MenuKit.Bone, 0.55f, TextAnchor.UpperCenter, true);
                else MenuKit.Txt(k, hosp ? "RUMAH SAKIT" : "???", 0, 90, w, 8, known ? MenuKit.Bone : UIKit.Grey, 0.6f, TextAnchor.UpperCenter);
                if (open) MenuKit.Btn(k, "MAIN", 3, 102, w - 6, 13, () => Confirm("MULAI ULANG CHAPTER 2?", Game.I.PlayChapter2), true);
                else if (hosp) MenuKit.Txt(k, "TAMATKAN\nCHAPTER 1", 0, 105, w, 12, MenuKit.Soft, 0.45f, TextAnchor.UpperCenter, true);
                else MenuKit.Txt(k, "SEGERA HADIR", 0, 108, w, 6, MenuKit.Gold, 0.5f, TextAnchor.UpperCenter);
                MenuIntro.On(k, 0.05f + i * 0.07f, new Vector2(0, -12));
            }
            MenuKit.Btn(f, "KEMBALI", 8, 161, 70, 13, ShowMainMenu);
            back = ShowMainMenu;
        }

        // ------------------------------------------------------------ kredit tim
        void ShowCredits()
        {
            var s = NewScreen();
            MenuBack(s, new Color(0.30f, 0.26f, 0.30f), true);
            MenuFx.Add(s, 16, EmberCol, 0.22f, MistCol);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f));
            var f = Frame(s);
            f.localScale = Vector3.one * 0.9f;
            Logo(f, 102, 10, 116);
            MenuKit.Panel(f, 52, 76, 216, 78, 0.85f, "TIM PENGEMBANG");
            var team = new[] { ("24523034", "MOCHAMMAD HANIF"), ("24523052", "PRADIPTA PRAMATYA PANHAR"), ("24523062", "MUHAMMAD HAFIZH HAKIM"), ("24523135", "JANU FARRAS SAGUNA") };
            for (int i = 0; i < team.Length; i++)
            {
                float y = 91 + i * 10.5f;
                MenuKit.Txt(f, team[i].Item1, 62, y + 1, 50, 8, MenuKit.Gold, 0.75f); UIKit.Text(f, team[i].Item2, 104, y, 160, 8, MenuKit.Bone);
            }
            MenuKit.Txt(f, "UNITY 6 - URP 2D. SPRITE, SFX, DAN MUSIK DIBUAT PROSEDURAL.", 56, 141, 208, 8, MenuKit.Soft, 0.6f, TextAnchor.UpperCenter);
            MenuKit.Btn(f, "KEMBALI", 120, 160, 80, 13, ShowMainMenu);
            back = ShowMainMenu;
        }

        // ------------------------------------------------------------ armory
        static Sprite ShopIcon(string id)
        {
            switch (id)
            {
                case "shotgun": return Art.Gun(Balance.Weapons[(int)WeaponId.Shotgun]);
                case "rifle": return Art.Gun(Balance.Weapons[(int)WeaponId.Rifle]);
                case "smg": return Art.Gun(Balance.Weapons[(int)WeaponId.Smg]);
                case "sniper": return Art.Gun(Balance.Weapons[(int)WeaponId.Sniper]);
                case "scar": return Art.Gun(Balance.Weapons[(int)WeaponId.Scar]);
                case "silencer": return SoldierArt.Suppressor(WeaponId.Rifle);
                case "ammo_smg": case "ammo_scar": return Art.Icon("v3/city/drop_ammo");
                case "ammo_sniper": return Art.Icon("v3/city/drop_ammo_sniper");
                case "ammo_shotgun": return Art.Icon("v3/city/drop_ammo_shotgun");
                case "ammo_rifle": return Art.Icon("v3/city/drop_ammo");
                case "grenade": return Art.Icon("v3/city/drop_grenade");
                case "armor": return Art.Icon("v3/city/drop_vest");
                case "maxhealth": return Art.Icon("v3/city/drop_medkit_big");
                case "damage": return MapArt.Icon("skull");
                case "firerate": return MapArt.Icon("ammo");
                case "reload": return MapArt.Icon("ring");
                default: return MapArt.Icon("arrow");
            }
        }

        static Image Fit(Transform p, Sprite sp, float x, float y, float w, float h, Color c) // gambar utuh di tengah kotak
        {
            if (!sp) return null;
            float k = Mathf.Min(w / sp.rect.width, h / sp.rect.height), a = sp.rect.width * k, b = sp.rect.height * k;
            return UIKit.Img(p, sp, x + (w - a) * 0.5f, y + (h - b) * 0.5f, a, b, c);
        }

        public void ShowArmory()
        {
            var s = NewScreen();
            MenuKit.Backdrop(s, "menu_night", new Color(0.20f, 0.18f, 0.22f), false);
            MenuFx.Add(s, 10, EmberCol, 0.14f, MistCol);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f));
            var run = Game.I.run; var f = Frame(s); int m = run.nextMission;
            MenuKit.Title(f, "ARMORY", (m == 2 ? "CHAPTER II: " : "MISI " + m + ": ") + Balance.MissionNames[Mathf.Clamp(m, 1, 3)]);
            MenuKit.Txt(f, "UANG", 230, 8, 82, 6, MenuKit.Soft, 0.55f, TextAnchor.UpperRight);
            UIKit.Text(f, "$" + run.credits, 230, 13.5f, 82, 8, MenuKit.Gold, 1, TextAnchor.UpperRight);

            // ---- daftar barang: tab SENJATA / AMUNISI / UPGRADE (semua barang tidak muat dalam satu daftar)
            MenuKit.Panel(f, 8, 29, 122, 126);
            string[] tabs = { "SENJATA", "AMUNISI", "UPGRADE" };
            if (Array.IndexOf(tabs, shopTab) < 0) shopTab = tabs[0];
            var selIt = Array.Find(Balance.Shop, x => x.id == selectedItem && !Balance.ShopHidden(m, x.id));
            if (selIt == null || selIt.category != shopTab) { var first = Array.Find(Balance.Shop, x => x.category == shopTab && !Balance.ShopHidden(m, x.id)); if (first != null) selectedItem = first.id; }
            for (int ti = 0; ti < tabs.Length; ti++)
            {
                string tab = tabs[ti]; bool on = tab == shopTab; float tx = 10 + ti * 39.6f;
                var tb = UIKit.Fill(f, tx, 31, 38.6f, 9, on ? new Color(0.47f, 0.18f, 0.14f, 0.75f) : new Color(1f, 1f, 1f, 0.05f));
                if (on) UIKit.Fill(f, tx, 39.4f, 38.6f, 0.8f, MenuKit.Gold);
                tb.raycastTarget = true; tb.gameObject.name = "Tab " + tab;
                var tbb = tb.gameObject.AddComponent<Button>(); tbb.transition = Selectable.Transition.None;
                tbb.onClick.AddListener(() => { if (shopTab == tab) return; shopTab = tab; AudioManager.I.Play("sfx_ui_click"); ShowArmory(); });
                var tl = MenuKit.Txt(f, tab, tx, 33.2f, 38.6f, 6, on ? MenuKit.Gold : MenuKit.Soft, 0.58f, TextAnchor.UpperCenter);
                if (!on) { var th = tb.gameObject.AddComponent<UIHover>(); th.label = tl; th.normal = tl.color; th.button = tbb; }
            }
            float y = 44;
            foreach (var it in Balance.Shop)
            {
                if (Balance.ShopHidden(m, it.id) || it.category != shopTab) continue;
                var item = it; bool sel = it.id == selectedItem; const float RH = 9.3f;
                var row = UIKit.Fill(f, 10, y, 118, RH - 0.5f, sel ? new Color(0.47f, 0.18f, 0.14f, 0.6f) : new Color(1f, 1f, 1f, 0.035f));
                if (sel) UIKit.Fill(f, 10, y, 1.5f, RH - 0.5f, MenuKit.Gold);
                row.raycastTarget = true; row.gameObject.name = "Item " + it.id;
                var b = row.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { selectedItem = item.id; AudioManager.I.Play("sfx_ui_click"); ShowArmory(); });
                CanBuy(it, out var reason, out var price);
                Fit(f, ShopIcon(it.id), 13, y + 0.6f, 15, RH - 1.8f, Color.white);
                var nt = MenuKit.Txt(f, it.name, 31, y + 1.6f, 70, 7, sel ? MenuKit.Bone : MenuKit.Bone, 0.75f);
                var hv = row.gameObject.AddComponent<UIHover>(); hv.label = nt; hv.normal = nt.color; hv.button = b;
                bool done = reason == "DIMILIKI" || reason == "MAKS";
                MenuKit.Txt(f, done ? reason : "$" + price, 86, y + 1.9f, 39, 7, done ? new Color(0.58f, 0.72f, 0.50f) : reason == "" ? MenuKit.Gold : UIKit.Grey, 0.65f, TextAnchor.UpperRight);
                if (it.category == "UPGRADE") MenuKit.Pips(f, 94, y + 3.2f, run.Level(it.id), it.prices.Length, MenuKit.Gold, 1.8f);
                y += RH;
            }

            // ---- barang terpilih
            var cur = Array.Find(Balance.Shop, x => x.id == selectedItem && !Balance.ShopHidden(m, x.id)) ?? Array.Find(Balance.Shop, x => !Balance.ShopHidden(m, x.id));
            shopTab = cur.category;
            MenuKit.Panel(f, 134, 29, 94, 126, 0.82f, cur.name);
            UIKit.Img(f, Art.SoftGlow, 139, 37, 84, 46, new Color(0.9f, 0.25f, 0.12f, 0.35f));
            Fit(f, ShopIcon(cur.id), 147, 45, 68, 28, Color.white);
            MenuKit.Txt(f, cur.desc, 139, 80, 86, 18, MenuKit.Bone, 0.6f, TextAnchor.UpperLeft, true);
            var gunId = ShopGun(cur.id);
            if (gunId.HasValue)
            {
                var w = Balance.Weapons[(int)gunId.Value];
                GunBars(f, w, 139, 99, 84, 7f);
            }
            else
            {
                MenuKit.Txt(f, Preview(cur), 139, 101, 86, 18, new Color(0.58f, 0.72f, 0.50f), 0.65f, TextAnchor.UpperLeft, true);
                if (cur.category == "UPGRADE") { MenuKit.Txt(f, "LEVEL", 139, 120, 30, 6, MenuKit.Soft, 0.55f); MenuKit.Pips(f, 160, 119.6f, run.Level(cur.id), cur.prices.Length, MenuKit.Gold, 4f); }
            }
            bool can = CanBuy(cur, out var why, out var cost);
            MenuKit.Btn(f, can ? "BELI  $" + cost : why == "" ? "BELI" : why, 139, 136, 84, 14, () => Buy(cur), true, can);

            // ---- perlengkapan
            MenuKit.Panel(f, 232, 29, 80, 126, 0.82f, "PERLENGKAPAN");
            UIKit.Img(f, Art.SoftGlow, 238, 42, 68, 54, new Color(0.9f, 0.4f, 0.2f, 0.28f));
            var best = WeaponId.Pistol;
            foreach (var id in new[] { WeaponId.Shotgun, WeaponId.Smg, WeaponId.Rifle, WeaponId.Scar, WeaponId.M60 }) if (run.Owns(id)) best = id;
            var stage = UIKit.TL(f, "Soldier", 264, 91, 0, 0); stage.localScale = Vector3.one * 1.55f;
            StartCoroutine(IdleSoldier(stage, best));
            string[] heads = { "HP", "ARMOR", "GRANAT" }, vals = { ((int)run.MaxHP).ToString(), (int)run.StartArmor + "/" + (int)run.ArmorCap, run.grenades + "/" + Balance.MaxGrenades };
            for (int i = 0; i < 3; i++) { float by = 97 + i * 6.2f; MenuKit.Txt(f, heads[i], 237, by, 40, 6, MenuKit.Soft, 0.6f); MenuKit.Txt(f, vals[i], 237, by, 70, 6, MenuKit.Bone, 0.6f, TextAnchor.UpperRight); }
            UIKit.Fill(f, 237, 116.5f, 70, 0.5f, MenuKit.Edge);
            // senjata yang dimiliki (M60 hanya bisa ditemukan di lapangan)
            var owned = new List<string>();
            for (int i = 0; i < Balance.Weapons.Length; i++)
            {
                var id = (WeaponId)i; if (!run.Owns(id)) continue;
                int res = run.Reserve(id); owned.Add(Balance.Weapons[i].name + (res >= 0 ? " " + res : ""));
            }
            if (run.hasSilencer) owned.Add("+ PEREDAM");
            MenuKit.Txt(f, string.Join("  ", owned), 237, 119.5f, 71, 22, MenuKit.Bone, 0.55f, TextAnchor.UpperLeft, true);
            MenuKit.Txt(f, "M60 HANYA ADA DI LAPANGAN", 237, 148.5f, 72, 6, UIKit.Grey, 0.42f);

            MenuKit.Btn(f, "MAIN MENU", 8, 160, 76, 14, Game.I.ShowMainMenu);
            MenuKit.Btn(f, m == 2 ? "MULAI CHAPTER II" : "MULAI MISI " + m, 196, 160, 116, 14, Game.I.StartMission, true);
            back = null;
        }

        IEnumerator IdleSoldier(RectTransform stage, WeaponId w)
        {
            var rig = new SoldierRigUI(stage, SoldierLook.Hero, w); float t = 0;
            rig.root.anchoredPosition = Vector2.zero;
            while (stage) { float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); t += dt; rig.Tick(dt, t, Mathf.Sin(t * 0.7f) * 3f - 4f); yield return null; }
        }

        // ------------------------------------------------------------ inventory (di atas permainan, [TAB])
        // Kiri daftar senjata (klik untuk ganti), tengah detail senjata di tangan, kanan kondisi tentara, bawah objektif.
        static void GunBars(Transform f, WeaponDef w, float x, float y, float width, float step)
        {
            var bars = new[] { ("DAMAGE", w.damage * w.pellets / 90f), ("KECEPATAN", w.rate / 10f), ("MAGASIN", w.mag / 40f), ("JARAK", w.range / 22f) };
            for (int i = 0; i < bars.Length; i++)
            {
                float by = y + i * step; MenuKit.Txt(f, bars[i].Item1, x, by, 34, 6, MenuKit.Soft, 0.5f);
                UIKit.Fill(f, x + 32, by + 0.5f, width - 32, 2.5f, new Color(1f, 1f, 1f, 0.10f)); UIKit.Fill(f, x + 32, by + 0.5f, (width - 32) * Mathf.Clamp(bars[i].Item2, 0.06f, 1f), 2.5f, MenuKit.Gold);
            }
        }

        static void StatBar(Transform f, string name, float v, float max, float x, float y, float w, Color c)
        {
            MenuKit.Txt(f, name, x, y, w, 6, MenuKit.Soft, 0.5f); MenuKit.Txt(f, Mathf.CeilToInt(v) + "/" + Mathf.CeilToInt(max), x, y - 1f, w, 7, MenuKit.Bone, 0.75f, TextAnchor.UpperRight);
            UIKit.Fill(f, x, y + 6f, w, 3f, new Color(1f, 1f, 1f, 0.10f)); UIKit.Fill(f, x, y + 6f, w * Mathf.Clamp01(v / Mathf.Max(1f, max)), 3f, c);
        }

        public void ShowInventory()
        {
            var pl = Player.I; var run = Game.I.run; var ms = Mission.I;
            if (!pl || run == null) return;
            var s = NewScreen(true);
            Dim(s, 0.6f);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f));
            var f = overFrame = OverFrame(s);
            MenuKit.Panel(f, 2, 1, 316, 178, 0.88f);
            MenuKit.Title(f, "INVENTORY", "");
            MenuKit.Btn(f, "TUTUP [TAB]", 252, 8, 60, 12, Game.I.CloseInventory, false, true, true, 0.75f);

            // ---- senjata
            MenuKit.Panel(f, 8, 29, 116, 126, 0.6f);
            const float RH = 17.4f;
            for (int i = 0; i < Balance.Weapons.Length; i++)
            {
                var w = Balance.Weapons[i]; var id = w.id; float y = 31.2f + i * RH;
                bool owned = run.Owns(id), held = pl.cur == id;
                var row = UIKit.Fill(f, 10, y, 112, RH - 1f, held ? new Color(MenuKit.Blood.r, MenuKit.Blood.g, MenuKit.Blood.b, 0.6f) : new Color(1f, 1f, 1f, owned ? 0.05f : 0.015f));
                if (held) UIKit.Fill(f, 10, y, 1.5f, RH - 1f, MenuKit.Gold);
                MenuKit.Txt(f, (i + 1).ToString(), 13.5f, y, 6, RH - 1f, held ? MenuKit.Gold : UIKit.Grey, 0.75f, TextAnchor.MiddleLeft);
                Fit(f, Art.Gun(w), 20, y + 1.5f, 40, RH - 4f, owned ? Color.white : new Color(0f, 0f, 0f, 0.6f));
                var nt = MenuKit.Txt(f, owned ? w.name : "???", 64, y + 3f, 58, 7, held ? MenuKit.Gold : owned ? MenuKit.Bone : UIKit.Grey, 0.75f);
                string res = pl.reserve[i] < 0 ? "TANPA BATAS" : pl.reserve[i].ToString();
                MenuKit.Txt(f, owned ? pl.mag[i] + " / " + res : "BELUM DITEMUKAN", 64, y + 10f, 58, 5, owned ? MenuKit.Soft : UIKit.Grey, 0.5f);
                if (!owned || held) continue;
                row.raycastTarget = true;
                var b = row.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { if (Player.I && Player.I.Equip(id)) AudioManager.I.Play("sfx_ui_click"); ShowInventory(); });
                var hv = row.gameObject.AddComponent<UIHover>(); hv.label = nt; hv.normal = nt.color; hv.button = b;
            }

            // ---- senjata di tangan
            var d = pl.Def; int c = (int)pl.cur;
            MenuKit.Panel(f, 127, 29, 104, 126, 0.6f, d.name);
            UIKit.Img(f, Art.SoftGlow, 133, 36, 92, 48, new Color(0.85f, 0.55f, 0.35f, 0.22f));
            Fit(f, Art.Gun(d), 137, 43, 84, 32, Color.white);
            UIKit.Text(f, pl.mag[c].ToString(), 127, 80, 49, 8, MenuKit.Gold, 1, TextAnchor.UpperRight);
            MenuKit.Txt(f, pl.reserve[c] < 0 ? "/ TANPA BATAS" : "/ " + pl.reserve[c], 179, 81, 50, 7, MenuKit.Soft, 0.75f);
            MenuKit.Txt(f, d.desc ?? "", 133, 93, 94, 30, MenuKit.Bone, 0.5f, TextAnchor.UpperLeft, true);
            UIKit.Fill(f, 133, 120, 92, 0.5f, MenuKit.Edge);
            GunBars(f, d, 133, 125, 92, 7f);

            // ---- tentara
            MenuKit.Panel(f, 234, 29, 78, 126, 0.6f, "KONDISI");
            UIKit.Img(f, Art.SoftGlow, 241, 38, 64, 52, new Color(0.85f, 0.55f, 0.35f, 0.2f));
            var stage = UIKit.TL(f, "Soldier", 266, 86, 0, 0); stage.localScale = Vector3.one * 1.4f;
            StartCoroutine(IdleSoldier(stage, pl.cur));
            StatBar(f, "HP", pl.hp, pl.maxHp, 239, 92, 68, new Color(0.68f, 0.24f, 0.20f));
            StatBar(f, "ARMOR", pl.armor, pl.armorCap, 239, 104, 68, new Color(0.35f, 0.50f, 0.64f));
            for (int i = 0; i < 3; i++)
            {
                float x = 239 + i * 23.5f; bool has = i == 0 ? run.grenades > 0 : ms && (i == 1 ? ms.redKey : ms.blueKey);
                UIKit.Fill(f, x, 117, 21, 21, new Color(1f, 1f, 1f, 0.05f)); MenuKit.Border(f, x, 117, 21, 21, has ? MenuKit.Gold : MenuKit.Edge);
                Fit(f, i == 0 ? Art.Icon("v3/city/drop_grenade") : Art.Frame("pickups", i == 1 ? 4 : 5), x + 3, 118.5f, 15, 12, has ? Color.white : new Color(0.3f, 0.3f, 0.34f, 0.6f));
                MenuKit.Txt(f, i == 0 ? "X" + run.grenades : "LV " + i, x, 132, 21, 5, has ? MenuKit.Bone : UIKit.Grey, 0.5f, TextAnchor.UpperCenter);
            }
            MenuKit.Txt(f, "KILLS", 239, 142, 30, 5, MenuKit.Soft, 0.5f); MenuKit.Txt(f, (ms ? ms.kills : 0).ToString(), 239, 141, 68, 6, MenuKit.Bone, 0.75f, TextAnchor.UpperRight);
            MenuKit.Txt(f, "UANG", 239, 149, 30, 5, MenuKit.Soft, 0.5f); MenuKit.Txt(f, "$" + run.credits, 239, 148, 68, 6, MenuKit.Gold, 0.75f, TextAnchor.UpperRight);

            // ---- objektif
            MenuKit.Panel(f, 8, 158, 304, 14, 0.6f);
            MenuKit.Txt(f, "OBJEKTIF", 14, 158, 40, 14, MenuKit.Gold, 0.75f, TextAnchor.MiddleLeft);
            MenuKit.Txt(f, ms ? ms.ObjectiveText : "", 56, 158, 250, 14, MenuKit.Bone, 0.75f, TextAnchor.MiddleLeft);
            back = Game.I.CloseInventory;
        }

        // ------------------------------------------------------------ briefing
        public void ShowBriefing(int n, LevelJson data)
        {
            var s = NewScreen();
            MenuKit.Backdrop(s, "menu_night", new Color(0.26f, 0.23f, 0.27f), true);
            MenuFx.Add(s, 14, EmberCol, 0.2f, MistCol);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0, 0, 0, 0.9f));
            var f = Frame(s);

            // ---- berkas misi: foto lokasi + cap
            var left = UIKit.TL(f, "Dossier", 12, 12, 108, 142);
            MenuKit.Photo(left, MenuKit.Tex("chapter_" + n) ?? MenuKit.Tex("chapter_1"), 0, 0, 108, 142, Color.white);
            MenuKit.Raw(left, MenuKit.FadeUp, 0, 60, 108, 82, new Color(0.02f, 0.01f, 0.015f, 1f));
            MenuKit.Border(left, 0, 0, 108, 142, new Color(0.62f, 0.40f, 0.32f, 0.8f), 1f);
            var stamp = UIKit.TL(left, "Stamp", 46, 13, 54, 13); stamp.localRotation = Quaternion.Euler(0, 0, -9);
            MenuKit.Border(stamp, 0, 0, 54, 13, new Color(0.72f, 0.30f, 0.24f, 0.9f), 1f); UIKit.Text(stamp, "RAHASIA", 0, 0, 54, 13, new Color(0.76f, 0.33f, 0.27f), 1, TextAnchor.MiddleCenter);
            MenuKit.Txt(left, "LOKASI", 7, 108, 60, 6, MenuKit.Soft, 0.55f); MenuKit.Txt(left, "KOTA KARANTINA", 7, 113.5f, 98, 8, MenuKit.Bone, 0.8f);
            MenuKit.Txt(left, "TINGKAT ANCAMAN", 7, 124, 60, 6, MenuKit.Soft, 0.55f);
            for (int i = 0; i < 5; i++) UIKit.Img(left, MapArt.Icon("skull"), 7 + i * 9, 129, 8, 8, i < Mathf.Min(5, n + 3) ? new Color(0.74f, 0.34f, 0.27f) : new Color(1f, 1f, 1f, 0.2f));
            MenuIntro.On(left, 0.05f, new Vector2(-18, 0));

            // ---- isi perintah
            var r = UIKit.TL(f, "Orders", 128, 12, 180, 142);
            MenuKit.Panel(r, 0, 0, 180, 142);
            MenuKit.Txt(r, "MISI " + n, 10, 9, 100, 7, MenuKit.Gold, 0.8f);
            MenuKit.Txt(r, data.name, 10, 18, 166, 16, MenuKit.Bone, Mathf.Min(2f, 160f / Mathf.Max(1, PixelText.Measure(data.name)))); // sebesar mungkin tanpa keluar panel
            MenuKit.Raw(r, MenuKit.FadeRight, 10, 36, 160, 1, MenuKit.Blood);
            var bt = UIKit.Text(r, data.briefing, 10, 43, 160, 30, MenuKit.Bone, 1, TextAnchor.UpperLeft, true);
            float y = 43 + bt.PreferredHeight(160) + 9;
            MenuKit.Txt(r, "OBJEKTIF", 10, y, 100, 7, MenuKit.Gold, 0.8f); y += 10;
            var goals = data.goals != null && data.goals.Length > 0 ? data.goals : Array.ConvertAll(data.objectives, o => o.text); // ringkas: sisanya kejutan di dalam game
            float step = Mathf.Min(13f, (136f - y) / Mathf.Max(1, goals.Length));
            for (int i = 0; i < goals.Length; i++)
            {
                var row = UIKit.TL(r, "Goal", 10, y, 162, step - 1.5f); float h = step - 1.5f;
                MenuKit.Raw(row, MenuKit.FadeRight, 0, 0, 162, h, new Color(1f, 1f, 1f, 0.09f)); UIKit.Fill(row, 0, 0, h, h, MenuKit.Blood);
                MenuKit.Txt(row, (i + 1).ToString(), 0, 0, h, h, MenuKit.Bone, 0.8f, TextAnchor.MiddleCenter); MenuKit.Txt(row, goals[i], h + 5, 0, 150, h, MenuKit.Bone, 0.8f, TextAnchor.MiddleLeft);
                MenuIntro.On(row, 0.45f + i * 0.22f, new Vector2(14, 0)); y += step;
            }
            MenuIntro.On(r, 0.15f, new Vector2(18, 0));
            MenuKit.Btn(f, "ARMORY", 12, 160, 70, 14, Game.I.ShowArmory);
            MenuKit.Btn(f, "MULAI  [SPASI]", 188, 160, 120, 14, Game.I.BeginPlay, true);
            back = Game.I.ShowArmory;
        }

        // ------------------------------------------------------------ hasil misi & ending
        // Misi terakhir yang bisa dimainkan = ending chapter: fajar, helikopter pergi, nilai, dan bocoran chapter berikutnya.
        public void ShowMissionComplete(MissionResult r)
        {
            var lines = new (string, string)[]
            {
                ("KILLS", r.kills.ToString()), ("WAKTU", Clock(r.time)), ("AKURASI", Mathf.RoundToInt(r.accuracy * 100) + "%"),
                ("UANG DARI KILL", "$" + r.creditsKill), ("UANG DARI PICKUP", "$" + r.creditsPickup),
                ("BONUS MISI", "$" + r.bonus), ("TOTAL", "$" + r.Total),
            };
            int score = (r.accuracy >= 0.6f ? 2 : r.accuracy >= 0.4f ? 1 : 0) + (r.time <= 720f ? 2 : r.time <= 1200f ? 1 : 0) + (r.kills >= 150 ? 2 : r.kills >= 80 ? 1 : 0);
            string rank = score >= 5 ? "S" : score >= 4 ? "A" : score >= 2 ? "B" : "C";
            bool ch1 = r.number == 1, last = r.number >= Balance.LastMission, next = ch1 && Balance.LastMission >= 2; // chapter 1 tamat -> langsung chapter 2
            Ending(ch1 ? "KAMU SELAMAT" : last ? "CHAPTER II SELESAI" : "MISI " + r.number + " SELESAI",
                ch1 ? "HELIKOPTER MEMBAWAMU DAN PARA SURVIVOR MENINGGALKAN KOTA. DI BAWAH SANA, DEAD ZONE BELUM BERAKHIR."
                    : last ? "KAMU MENEMBUS RUMAH SAKIT YANG DIKUASAI ZOMBIE, KELUAR KE JALANAN KOTA, DAN TURUN KE STASIUN BAWAH TANAH." : "ZONA INI SUDAH BERSIH. SIAPKAN DIRI UNTUK MISI BERIKUTNYA.",
                lines, rank, ch1 || last, r.number >= 3 ? "LANJUT" : next ? "CHAPTER II" : last ? "SELESAI" : "KE ARMORY", () => Game.I.AfterMissionComplete(r),
                next ? "MENU UTAMA" : null, Game.I.ShowMainMenu); // progres tersimpan: LANJUTKAN di menu membuka chapter 2
        }

        public void ShowVictory(RunState run)
        {
            Ending("DEAD ZONE BERAKHIR", "MUTANT TUMBANG DAN FASILITAS DITINGGALKAN. KAMU SELAMAT.",
                new (string, string)[] { ("TOTAL KILLS", run.kills.ToString()), ("TOTAL UANG", "$" + run.creditsEarnedTotal), ("TOTAL WAKTU", Clock(run.timeSeconds)) }, null, false, "MAIN MENU", Game.I.ShowMainMenu);
        }

        // kartu penutup sesudah chapter terakhir: "CHAPTER III - STASIUN BAWAH TANAH - COMING SOON"
        public void ShowTeaser(int chapter)
        {
            var s = NewScreen();
            MenuKit.Backdrop(s, "menu_night", new Color(0.55f, 0.65f, 0.9f), true);
            MenuFx.Add(s, 18, new Color(0.6f, 0.75f, 1f, 0.6f), 0.2f, DawnMist);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0.01f, 0.02f, 0.05f, 0.85f));
            MenuKit.Cover(s, MenuKit.FadeUp, new Color(0.01f, 0.015f, 0.03f, 0.92f));
            foreach (bool top in new[] { true, false })
            {
                var bar = UIKit.Stretch(s, "Letterbox"); bar.gameObject.AddComponent<Image>().color = Color.black;
                bar.anchorMin = new Vector2(0, top ? 0.9f : 0f); bar.anchorMax = new Vector2(1, top ? 1f : 0.1f); bar.offsetMin = bar.offsetMax = Vector2.zero;
            }
            var f = Frame(s);
            string roman = chapter == 3 ? "III" : chapter == 4 ? "IV" : chapter.ToString();
            var a = UIKit.TL(f, "Chapter", 0, 46, 320, 12); MenuKit.Txt(a, "CHAPTER " + roman, 0, 0, 320, 12, MenuKit.Gold, 1.1f, TextAnchor.UpperCenter);
            MenuIntro.On(a, 0.6f, Vector2.zero);
            var b = UIKit.TL(f, "Name", 0, 64, 320, 22); MenuKit.Txt(b, chapter == 3 ? "STASIUN BAWAH TANAH" : "???", 0, 0, 320, 22, MenuKit.Bone, 2.2f, TextAnchor.UpperCenter);
            MenuIntro.On(b, 1.3f, Vector2.zero, 1.2f, 0.9f);
            var c = UIKit.TL(f, "Soon", 0, 96, 320, 10); MenuKit.Txt(c, "COMING SOON", 0, 0, 320, 10, new Color(0.7f, 0.82f, 1f), 1f, TextAnchor.UpperCenter);
            MenuIntro.On(c, 2.4f, Vector2.zero);
            var d = UIKit.TL(f, "Line", 0, 112, 320, 10); MenuKit.Txt(d, "KERETA TERAKHIR TIDAK PERNAH BERANGKAT. SESUATU MENUNGGU DI BAWAH SANA.", 0, 0, 320, 10, MenuKit.Soft, 0.6f, TextAnchor.UpperCenter);
            MenuIntro.On(d, 3.0f, Vector2.zero);
            MenuIntro.On(MenuKit.Btn(f, "MENU UTAMA", 110, 140, 100, 13, Game.I.ShowMainMenu, true), 3.6f, new Vector2(0, -8));
            StartCoroutine(FromBlack(s, 1.6f));
            back = null;
        }

        void Ending(string title, string story, (string, string)[] lines, string rank, bool teaser, string button, Action act, string button2 = null, Action act2 = null)
        {
            var s = NewScreen();
            MenuKit.Backdrop(s, "menu_dawn", Color.white, true);
            MenuFx.Add(s, 22, new Color(1f, 0.82f, 0.5f, 0.8f), 0.26f, DawnMist);
            MenuKit.Cover(s, MenuKit.Edges, new Color(0.05f, 0.02f, 0.02f, 0.75f));
            MenuKit.Cover(s, MenuKit.FadeUp, new Color(0.03f, 0.015f, 0.02f, 0.9f));
            // pita hitam atas-bawah ala film
            foreach (bool top in new[] { true, false })
            {
                var bar = UIKit.Stretch(s, "Letterbox"); bar.gameObject.AddComponent<Image>().color = Color.black;
                bar.anchorMin = new Vector2(0, top ? 0.955f : 0f); bar.anchorMax = new Vector2(1, top ? 1f : 0.045f); bar.offsetMin = bar.offsetMax = Vector2.zero;
            }
            var f = Frame(s);
            f.localScale = Vector3.one * 0.86f;
            var head = UIKit.TL(f, "Title", 0, 19, 320, 16); MenuKit.Txt(head, title, 0, 0, 320, 16, MenuKit.Bone, 1.8f, TextAnchor.UpperCenter);
            MenuIntro.On(head, 0.8f, Vector2.zero, 1.15f, 0.9f);
            var tale = UIKit.TL(f, "Story", 60, 39, 200, 14); MenuKit.Txt(tale, story, 0, 0, 200, 14, new Color(1f, 0.90f, 0.78f), 0.65f, TextAnchor.UpperCenter, true);
            MenuIntro.On(tale, 1.5f, Vector2.zero);

            // ---- hasil
            float pw = rank == null ? 170 : 160, px = rank == null ? 75 : 14, rh = lines.Length > 4 ? 11.2f : 16f, ph = 16 + lines.Length * rh;
            var panel = UIKit.TL(f, "Result", px, 60, pw, ph); MenuKit.Panel(panel, 0, 0, pw, ph, 0.80f, "HASIL MISI");
            var vals = new PixelText[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                float y = 14 + i * rh; bool total = lines[i].Item1 == "TOTAL";
                if (total) MenuKit.Raw(panel, MenuKit.FadeRight, 4, y - 2, pw - 8, rh, new Color(MenuKit.Blood.r, MenuKit.Blood.g, MenuKit.Blood.b, 0.6f));
                MenuKit.Txt(panel, lines[i].Item1, 8, y + 0.5f, 110, 8, total ? MenuKit.Bone : MenuKit.Soft, 0.8f);
                vals[i] = UIKit.Text(panel, "", pw - 78, y, 70, 8, MenuKit.Gold, 1, TextAnchor.UpperRight);
            }
            MenuIntro.On(panel, 2.0f, new Vector2(-14, 0));
            StartCoroutine(Later(s, 2.4f, () => StartCoroutine(CountUp(vals, lines))));

            if (rank != null)
            {
                // ---- nilai
                float rx = 180, rw = teaser ? 60 : 126;
                var badge = UIKit.TL(f, "Rank", rx, 60, rw, ph); MenuKit.Panel(badge, 0, 0, rw, ph, 0.80f, "NILAI");
                var col = rank == "S" ? new Color(0.92f, 0.76f, 0.42f) : rank == "A" ? new Color(0.58f, 0.72f, 0.50f) : rank == "B" ? new Color(0.52f, 0.64f, 0.74f) : MenuKit.Soft;
                UIKit.Img(badge, Art.SoftGlow, rw * 0.5f - 34, 14, 68, 68, new Color(col.r, col.g, col.b, 0.35f));
                var letter = UIKit.TL(badge, "Letter", 0, 30, rw, 40); UIKit.Text(letter, rank, 0, 3, rw, 40, col, 4, TextAnchor.UpperCenter);
                MenuIntro.On(letter, 4.6f, Vector2.zero, 2.6f, 0.35f);
                MenuKit.Txt(badge, rank == "S" ? "LEGENDA" : rank == "A" ? "PEMBURU" : rank == "B" ? "PEJUANG" : "PENYINTAS", 0, ph - 14, rw, 8, MenuKit.Bone, 0.75f, TextAnchor.UpperCenter);
                MenuIntro.On(badge, 2.2f, new Vector2(0, -12));
                if (teaser)
                {
                    // ---- chapter berikutnya
                    var nx = UIKit.TL(f, "Next", 246, 60, 60, ph);
                    bool ch3 = title.StartsWith("CHAPTER II"); // chapter 2 tamat: teaser chapter 3
                    MenuKit.Photo(nx, MenuKit.Tex("chapter_2"), 0, 0, 60, ph, ch3 ? new Color(0.45f, 0.55f, 0.8f) : new Color(0.85f, 0.9f, 0.9f)); MenuKit.Raw(nx, MenuKit.FadeUp, 0, 20, 60, ph - 20, new Color(0.01f, 0.015f, 0.02f, 1f)); MenuKit.Border(nx, 0, 0, 60, ph, MenuKit.Edge);
                    MenuKit.Txt(nx, "BERIKUTNYA", 0, ph - 34, 60, 6, MenuKit.Soft, 0.5f, TextAnchor.UpperCenter); MenuKit.Txt(nx, ch3 ? "STASIUN\nBAWAH TANAH" : "RUMAH SAKIT", 0, ch3 ? ph - 29 : ph - 27, 60, ch3 ? 14 : 8, MenuKit.Bone, ch3 ? 0.62f : 0.75f, TextAnchor.UpperCenter, ch3); MenuKit.Txt(nx, ch3 ? "SEGERA HADIR" : Balance.LastMission >= 2 ? "CHAPTER II" : "SEGERA HADIR", 0, ph - 14, 60, 6, MenuKit.Gold, 0.55f, TextAnchor.UpperCenter);
                    MenuIntro.On(nx, 2.4f, new Vector2(14, 0));
                }
            }
            if (button2 == null) MenuIntro.On(MenuKit.Btn(f, button, 105, 157, 110, 13, act, true), 2.8f, new Vector2(0, -8));
            else
            {   // dua pilihan: lanjut (utama, kanan) atau kembali ke lobby
                MenuIntro.On(MenuKit.Btn(f, button2, 48, 157, 104, 13, act2), 2.8f, new Vector2(0, -8));
                MenuIntro.On(MenuKit.Btn(f, button, 168, 157, 104, 13, act, true), 2.8f, new Vector2(0, -8));
            }
            StartCoroutine(FromBlack(s, 1.6f));
            back = null;
        }

        IEnumerator Later(RectTransform s, float wait, Action act)
        {
            yield return new WaitForSecondsRealtime(wait);
            if (s) act();
        }

        // ------------------------------------------------------------ game over
        static readonly string[] Tips =
        {
            "TARIK GEROMBOLAN KE DEKAT BARREL, LALU TEMBAK BARRELNYA.", "SIMPAN GRANAT UNTUK SAAT TERKEPUNG.", "BUKA PETA DENGAN [M] UNTUK MELIHAT OBAT DAN PELURU.",
            "SPRINT DENGAN [SHIFT] UNTUK KELUAR DARI KEPUNGAN.", "AMUNISI TERBATAS. CARI PETI DI SETIAP AREA."
        };

        public void ShowGameOver(MissionResult r)
        {
            var s = NewScreen();
            Dim(s, 0.72f); // tempat pemain gugur masih terlihat samar
            MenuKit.Cover(s, MenuKit.Edges, new Color(0.26f, 0.05f, 0.04f, 1f));
            MenuFx.Add(s, 26, new Color(1f, 0.25f, 0.12f, 0.9f), 0.25f, new Color(0.5f, 0.08f, 0.06f));
            var f = Frame(s);
            MenuIntro.On(UIKit.Img(f, MapArt.Icon("skull"), 138, 14, 44, 44, new Color(0.70f, 0.25f, 0.20f)), 0.2f, Vector2.zero, 1.8f, 0.6f);
            var head = UIKit.TL(f, "Title", 0, 60, 320, 24); MenuKit.Txt(head, "KAMU TEWAS", 0, 5, 320, 18, new Color(0.74f, 0.27f, 0.22f), 2f, TextAnchor.UpperCenter);
            MenuIntro.On(head, 0.45f, Vector2.zero, 1.5f, 0.6f);
            var boxes = new[] { ("KILLS", r.kills.ToString()), ("WAKTU", Clock(r.time)), ("AKURASI", Mathf.RoundToInt(r.accuracy * 100) + "%") };
            for (int i = 0; i < 3; i++)
            {
                var b = UIKit.TL(f, "Box", 76 + i * 57, 90, 54, 22); MenuKit.Panel(b, 0, 0, 54, 22, 0.75f);
                MenuKit.Txt(b, boxes[i].Item1, 0, 4, 54, 6, MenuKit.Soft, 0.55f, TextAnchor.UpperCenter); UIKit.Text(b, boxes[i].Item2, 0, 10.5f, 54, 8, MenuKit.Bone, 1, TextAnchor.UpperCenter);
                MenuIntro.On(b, 0.9f + i * 0.1f, new Vector2(0, -8));
            }
            MenuIntro.On(MenuKit.Btn(f, "ULANGI MISI", 100, 121, 120, 14, Game.I.Retry, true), 1.2f, new Vector2(0, -8));
            MenuIntro.On(MenuKit.Btn(f, "MAIN MENU", 100, 138, 120, 14, Game.I.ShowMainMenu), 1.3f, new Vector2(0, -8));
            MenuKit.Txt(f, "TIPS: " + Tips[UnityEngine.Random.Range(0, Tips.Length)], 20, 162, 280, 8, MenuKit.Soft, 0.65f, TextAnchor.UpperCenter);
            back = null;
        }
    }
}
