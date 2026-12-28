using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // HUD sesuai GDD 19.3 (koordinat piksel resolusi referensi 320x180, diangkur ke sudut layar).
    // Digambar di kanvas sendiri yang skalanya lebih kecil dari menu (UIRoot.HudScale).
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        internal static void ResetStatics() { I = null; }
        RectTransform rt;
        UIKit.Bar hp, ar, boss, reload;
        PixelText hpText, objective, credits, kills, weaponName, ammo, grenades, banner, roomText, prompt, bossName, reloadLabel;
        Image weaponIcon, cardR, cardB, vignette, crossImg;
        RectTransform crosshair, bossRoot; NavArrow arrow; ControlHint hint;
        Image crossReloadBg, crossReloadFill;
        readonly List<(PixelText t, float life)> toasts = new List<(PixelText, float)>();
        // tanda bahaya penyergapan: segitiga merah berlogo tengkorak + tulisan WARNING, berdenyut bersama tepi layar
        RectTransform warnRoot; Image warnIcon, warnL, warnR; PixelText warnText; float warnT;
        // peringatan kiamat (Commander direkrut): layar merah berkedip, tengkorak zombie menghantam layar, WARNING raksasa glitch
        RectTransform doomRoot; Image doomFlash, doomSkull, doomGhost, doomBarL, doomBarR; PixelText doomText, doomText2, doomSub; float doomT;
        public const float DoomTime = 4.6f; static readonly Vector2 SkullAt = new Vector2(100, -52), WarnAt = new Vector2(100, -104);
        const float WarnTime = 2.8f;
        float hurtT, bannerT, hintT, roomT, ammoFlashT, objFlashT;
        int shownCredits, shownKills;
        PixelText arText, evacLabel, evacTimer, grenadeCount;
        PixelText objHeader;
        readonly PixelText[] objLines = new PixelText[8]; // font sama dengan teks HUD lain (mis. [TAB] INVENTORY)
        readonly Image[] objMarks = new Image[8];
        const float ObjStep = 9f;
        float objOutlineScale = -1;
        Image objBg, grenadeIcon;
        RectTransform blRoot;
        readonly List<(PixelText t, float life, Vector2 start)> pops = new List<(PixelText, float, Vector2)>();
        RectTransform evacRoot;
        const float EvacW = 140f, EvacH = 31f;
        const float ToastW = 250f, ToastBottom = 154f; // toast panjang dipecah jadi beberapa baris
        public float EvacTime = -1f; // detik tersisa sampai helikopter tiba (-1 = sembunyi)
        float creditAcc;

        public static HUD Create(Transform parent)
        {
            var r = UIKit.Stretch(parent, "HUD");
            r.SetSiblingIndex(0);
            var h = r.gameObject.AddComponent<HUD>();
            h.rt = r;
            I = h;
            h.Build();
            return h;
        }

        void OnDestroy() { if (I == this) I = null; }

        RectTransform Corner(string n, Vector2 anchor)
        {
            var c = UIKit.Rect(rt, n, anchor, Vector2.zero, new Vector2(320, 180), anchor);
            return c;
        }

        void Build()
        {
            vignette = UIKit.Stretch(rt, "Vignette").gameObject.AddComponent<Image>();
            vignette.sprite = MakeVignette();
            vignette.color = new Color(1, 0.1f, 0.1f, 0);
            vignette.raycastTarget = false;
            // garis pindai halus layar night vision
            nvLines = UIKit.Stretch(rt, "NightVisionLines").gameObject.AddComponent<RawImage>();
            if (!lineTex)
            {
                lineTex = new Texture2D(1, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                for (int i = 0; i < 4; i++) lineTex.SetPixel(0, i, new Color(1, 1, 1, i < 2 ? 1f : 0f));
                lineTex.Apply();
            }
            nvLines.texture = lineTex; nvLines.raycastTarget = false; nvLines.enabled = false;

            // kiri atas: health/armor (ukuran sedang) + daftar objektif bernomor
            var tl = Corner("TopLeft", new Vector2(0, 1));
            UIKit.Fill(tl, 2, 2, 150, 21, new Color(0.02f, 0.03f, 0.05f, 0.55f));
            UIKit.Text(tl, "HP", 5, 4, 14, 8, UIKit.Red);
            hp = UIKit.MakeBar(tl, 20, 5, 92, 7, UIKit.Red);
            hpText = UIKit.Text(tl, "100", 116, 4, 40, 8, UIKit.White);
            UIKit.Text(tl, "AR", 5, 14, 14, 8, UIKit.Blue);
            ar = UIKit.MakeBar(tl, 20, 15, 92, 5, UIKit.Blue);
            arText = UIKit.Text(tl, "0", 116, 14, 40, 8, UIKit.Blue);
            objBg = UIKit.Fill(tl, 2, 25, 150, 20, new Color(0.02f, 0.03f, 0.05f, 0.72f));
            objHeader = UIKit.Text(tl, "OBJEKTIF", 5, 27, 200, 8, UIKit.Amber);
            for (int i = 0; i < objLines.Length; i++)
            {
                float y = 36 + i * ObjStep;
                objMarks[i] = UIKit.Fill(tl, 6, y + 2.5f, 4, 4, UIKit.Grey);
                objLines[i] = UIKit.Text(tl, "", 13, y + 2, 400, 8, UIKit.Grey);
            }

            // tengah atas: objektif + boss
            var tc = Corner("TopCenter", new Vector2(0.5f, 1));
            objective = UIKit.Text(tc, "", 76, 4, 168, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            objective.gameObject.SetActive(false); // diganti daftar objektif di kiri atas
            roomText = UIKit.Text(tc, "", 156, 4, 160, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            // bar boss di tengah bawah layar (kiri atas dipakai daftar objektif)
            var bossCorner = Corner("BossBar", new Vector2(0.5f, 0));
            bossRoot = UIKit.TL(bossCorner, "Boss", 0, 0, 320, 180);
            UIKit.Fill(bossRoot, 85, 157, 150, 21, new Color(0.04f, 0.0f, 0.06f, 0.6f));
            bossName = UIKit.Text(bossRoot, "BOSS ZOMBIE", 85, 159, 150, 8, new Color(0.85f, 0.45f, 1f), 1, TextAnchor.UpperCenter);
            boss = UIKit.MakeBar(bossRoot, 89, 169, 142, 6, new Color(0.7f, 0.25f, 0.95f));
            UIKit.Fill(bossRoot, 89 + 142 * 0.66f, 168, 1, 8, UIKit.White);
            UIKit.Fill(bossRoot, 89 + 142 * 0.33f, 168, 1, 8, UIKit.White);
            bossRoot.gameObject.SetActive(false);
            // hitung mundur helikopter: kotak kecil di tepi atas layar (posisinya diatur PlaceTop)
            evacRoot = UIKit.Rect(rt, "Evac", new Vector2(0.5f, 1), Vector2.zero, new Vector2(EvacW, EvacH), new Vector2(0.5f, 1));
            UIKit.Fill(evacRoot, 0, 0, EvacW, EvacH, new Color(0.02f, 0.03f, 0.05f, 0.55f));
            evacLabel = UIKit.Text(evacRoot, "HELIKOPTER TIBA DALAM", 0, 3, EvacW, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
            evacTimer = UIKit.Text(evacRoot, "", 0, 13, EvacW, 16, UIKit.White, 2, TextAnchor.UpperCenter);
            evacRoot.gameObject.SetActive(false);

            // kanan atas: credit / kills
            var tr = Corner("TopRight", new Vector2(1, 1));
            credits = UIKit.Text(tr, "", 196, 4, 120, 8, UIKit.Amber, 1, TextAnchor.UpperRight);
            kills = UIKit.Text(tr, "", 196, 13, 120, 8, UIKit.White, 1, TextAnchor.UpperRight);

            // kiri bawah: panel senjata / amunisi / granat / night vision (+N / -N melayang saat bertambah/berkurang)
            var bl = Corner("BottomLeft", new Vector2(0, 0));
            blRoot = bl;
            UIKit.Fill(bl, 2, 120, 184, 58, new Color(0.02f, 0.03f, 0.05f, 0.55f));
            torchBack = UIKit.Fill(bl, 155, 121, 30, 40, new Color(1f, 0.85f, 0.5f, 0f));
            nvBack = UIKit.Fill(bl, 121, 121, 30, 40, new Color(0.3f, 1f, 0.35f, 0f));
            // ikon senjata v2 digambar seukuran piksel aslinya (tajam), di atas nama & amunisi
            weaponIcon = UIKit.Img(bl, null, 4, 124, 66, 24);
            weaponIcon.enabled = false; // aktif setelah sprite senjata diisi (Image tanpa sprite = kotak putih)
            weaponName = UIKit.Text(bl, "", 6, 149, 80, 8, UIKit.Grey);
            ammo = UIKit.Text(bl, "", 6, 158, 80, 16, UIKit.White, 2);
            reload = UIKit.MakeBar(bl, 6, 175, 50, 2, UIKit.Amber, false);
            reloadLabel = UIKit.Text(bl, "RELOAD", 60, 171, 40, 8, UIKit.Amber);
            UIKit.Fill(bl, 84, 124, 1, 22, new Color(1, 1, 1, 0.12f));
            grenadeIcon = UIKit.Img(bl, Art.Icon("v3/city/drop_grenade"), 91, 123, 13, 17);
            grenadeCount = UIKit.Text(bl, "", 88, 141, 30, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            UIKit.Text(bl, "[G]", 88, 150, 30, 8, new Color(0.48f, 0.53f, 0.6f, 0.85f), 1, TextAnchor.UpperCenter);
            UIKit.Fill(bl, 119, 124, 1, 22, new Color(1, 1, 1, 0.12f));
            nvIcon = UIKit.Img(bl, Art.Icon("v3/city/icon_nvg"), 126, 124, 20, 16);
            nvText = UIKit.Text(bl, "OFF", 121, 141, 30, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            UIKit.Text(bl, "[N]", 121, 150, 30, 8, new Color(0.48f, 0.53f, 0.6f, 0.85f), 1, TextAnchor.UpperCenter);
            // slot senter di sebelah night vision: F nyala/mati
            UIKit.Fill(bl, 153, 124, 1, 22, new Color(1, 1, 1, 0.12f));
            torchIcon = UIKit.Img(bl, Art.Icon("v3/city/icon_torch_on"), 160, 124, 20, 16);
            torchText = UIKit.Text(bl, "ON", 155, 141, 30, 8, TorchGold, 1, TextAnchor.UpperCenter);
            UIKit.Text(bl, "[F]", 155, 150, 30, 8, new Color(0.48f, 0.53f, 0.6f, 0.85f), 1, TextAnchor.UpperCenter);

            // kanan bawah: kartu akses
            var br = Corner("BottomRight", new Vector2(1, 0));
            UIKit.Text(br, "[TAB] INVENTORY", 196, 146, 120, 8, new Color(0.48f, 0.53f, 0.6f, 0.85f), 1, TextAnchor.UpperRight);
            grenades = UIKit.Text(br, "", 196, 156, 120, 8, UIKit.White, 1, TextAnchor.UpperRight);
            grenades.gameObject.SetActive(false);
            UIKit.Text(br, "AKSES", 238, 168, 40, 8, UIKit.Grey);
            cardR = UIKit.Img(br, Art.Frame("pickups", 4), 280, 164, 16, 16);
            cardB = UIKit.Img(br, Art.Frame("pickups", 5), 298, 164, 16, 16);

            // tengah bawah: toast, diagram kontrol; atas: banner
            Corner("BottomCenter", new Vector2(0.5f, 0)); // induk toast
            hint = ControlHint.Create(rt);
            banner = UIKit.Text(rt, "", 0, 0, 320, 8, UIKit.Red, 1, TextAnchor.UpperCenter);
            banner.rectTransform.anchorMin = banner.rectTransform.anchorMax = banner.rectTransform.pivot = new Vector2(0.5f, 1f);

            warnRoot = UIKit.Rect(rt, "Warning", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(220, 118), new Vector2(0.5f, 1f));
            var wt = Resources.Load<Texture2D>("Art/hd/v3/warning");
            warnIcon = UIKit.Img(warnRoot, wt ? Sprite.Create(wt, new Rect(0, 0, wt.width, wt.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect) : null, 60, 0, 100, 90);
            warnIcon.rectTransform.pivot = new Vector2(0.5f, 0.5f); warnIcon.rectTransform.anchoredPosition = new Vector2(110, -45); warnIcon.enabled = wt;
            warnText = UIKit.Text(warnRoot, "WARNING", 70, 92, 80, 8, UIKit.Red, 1, TextAnchor.UpperCenter);
            warnText.rectTransform.pivot = new Vector2(0.5f, 1f); warnText.rectTransform.anchoredPosition = new Vector2(110, -91); warnText.rectTransform.localScale = new Vector3(2f, 2f, 1f);
            warnL = UIKit.Fill(warnRoot, 0, 0, 60, 1, UIKit.Red); warnR = UIKit.Fill(warnRoot, 0, 0, 60, 1, UIKit.Red);
            warnL.rectTransform.pivot = new Vector2(1f, 0.5f); warnL.rectTransform.anchoredPosition = new Vector2(62, -99);
            warnR.rectTransform.pivot = new Vector2(0f, 0.5f); warnR.rectTransform.anchoredPosition = new Vector2(158, -99);
            warnRoot.gameObject.SetActive(false);

            doomRoot = UIKit.Stretch(rt, "Doom");
            doomFlash = UIKit.Stretch(doomRoot, "DoomFlash").gameObject.AddComponent<Image>(); doomFlash.raycastTarget = false;
            var dm = UIKit.Rect(doomRoot, "DoomMid", new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(200, 140), new Vector2(0.5f, 0.5f));
            var st = Resources.Load<Texture2D>("Art/hd/v3/doom_skull");
            var ss = st ? Sprite.Create(st, new Rect(0, 0, st.width, st.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect) : null;
            doomGhost = UIKit.Img(dm, ss, 0, 0, 92, 92); doomSkull = UIKit.Img(dm, ss, 0, 0, 92, 92);
            foreach (var im in new[] { doomGhost, doomSkull }) { im.rectTransform.pivot = new Vector2(0.5f, 0.5f); im.rectTransform.anchoredPosition = SkullAt; im.enabled = ss; im.raycastTarget = false; }
            doomText2 = UIKit.Text(dm, "WARNING", 0, 0, 80, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            doomText = UIKit.Text(dm, "WARNING", 0, 0, 80, 8, UIKit.Red, 1, TextAnchor.UpperCenter);
            foreach (var tx in new[] { doomText2, doomText }) { tx.rectTransform.pivot = new Vector2(0.5f, 1f); tx.rectTransform.anchoredPosition = WarnAt; tx.rectTransform.localScale = new Vector3(3f, 3f, 1f); }
            doomSub = UIKit.Text(dm, "GEROMBOLAN ZOMBIE MENYERBU CAMP!", 0, 0, 200, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            doomSub.rectTransform.pivot = new Vector2(0.5f, 1f); doomSub.rectTransform.anchoredPosition = new Vector2(100, -132);
            doomBarL = UIKit.Fill(dm, 0, 0, 80, 2, UIKit.Red); doomBarR = UIKit.Fill(dm, 0, 0, 80, 2, UIKit.Red);
            doomBarL.rectTransform.pivot = new Vector2(1f, 0.5f); doomBarL.rectTransform.anchoredPosition = new Vector2(28, -116);
            doomBarR.rectTransform.pivot = new Vector2(0f, 0.5f); doomBarR.rectTransform.anchoredPosition = new Vector2(172, -116);
            doomRoot.gameObject.SetActive(false);
            BuildToll();
            radioRoot = UIKit.Rect(rt, "RadioChat", new Vector2(1f, 1f), Vector2.zero, new Vector2(RadioW, 140f), new Vector2(1f, 1f)); // sisi kanan, tepat di bawah minimap

            prompt = UIKit.Text(rt, "[E] BUKA", 0, 0, 100, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
            prompt.gameObject.SetActive(false);

            arrow = NavArrow.Create(rt);

            crosshair = UIKit.Rect(rt, "Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            crossImg = crosshair.gameObject.AddComponent<Image>();
            crossImg.sprite = Art.Frame("crosshair", 0);
            crossImg.raycastTarget = false;
            crossReloadBg = UIKit.Fill(crosshair, 1, 18, 14, 2, new Color(0, 0, 0, 0.7f));
            crossReloadFill = UIKit.Fill(crosshair, 1, 18, 14, 2, UIKit.Amber);

            MapUI.Create(rt); // minimap kanan atas + peta penuh [M]
        }

        Image nvIcon, nvBack; PixelText nvText; RawImage nvLines;
        Image torchIcon, torchBack; PixelText torchText; bool torchShown = true; string promptShown = "[E] BUKA";
        static readonly Color TorchGold = new Color(1f, 0.86f, 0.5f);
        static Texture2D lineTex;
        static readonly Color NvGreen = new Color(0.5f, 1f, 0.5f);
        static Sprite vignetteSprite; // dibuat sekali, dipakai ulang tiap misi
        static Sprite MakeVignette()
        {
            if (vignetteSprite) return vignetteSprite;
            int w = 64, h = 36;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f) / w * 2 - 1, dy = (y + 0.5f) / h * 2 - 1;
                    float d = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy) * 1.1f);
                    float a = Mathf.Clamp01((d - 0.72f) / 0.28f);
                    t.SetPixel(x, y, new Color(1, 1, 1, a * a));
                }
            t.Apply();
            return vignetteSprite = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16);
        }

        // ------------------------------------------------------------ API
        public void Toast(string s, Color c)
        {
            var bc = rt.Find("BottomCenter");
            var t = UIKit.Text(bc, s, (320 - ToastW) / 2f, 146, ToastW, 8, c, 1, TextAnchor.UpperCenter, true);
            int h = t.PreferredHeight(ToastW);
            t.rectTransform.sizeDelta = new Vector2(ToastW, h);
            toasts.Add((t, h > 8 ? 3f : 1.5f)); // yang lebih dari satu baris tampil lebih lama supaya sempat dibaca
            if (toasts.Count > 3) { Destroy(toasts[0].t.gameObject); toasts.RemoveAt(0); }
        }

        public void Banner(string s, Color c) { banner.Text = s; banner.color = c; bannerT = 1.6f; areaName = null; }
        // tanda bahaya selalu berbunyi (sirene), dari mana pun dipanggil
        float doomUntil = -99f; // selama peringatan kiamat (+2 dtk) WARNING biasa tidak ditampilkan supaya tidak dobel
        public void Warning() { if (Time.unscaledTime < doomUntil) return; if (warnT < WarnTime - 1.2f) AudioManager.I?.Play("sfx_ambush_alarm", 0.9f, 0f); if (areaName != null && bannerT > 0.3f && areaNext == null) areaNext = areaName; warnT = WarnTime; bannerT = 0f; }
        // peringatan kiamat: menggantikan WARNING biasa & banner yang sedang tampil, dengan suara sirene + dentuman seram
        public void Doom() { doomUntil = Time.unscaledTime + DoomTime + 2f; doomT = DoomTime; warnT = 0f; bannerT = 0f; hurtT = 0.2f; AudioManager.I?.Play("sfx_doom_warning", 1f, 0f); }
        // nama area setelah melewati gerbang; kalau berbarengan dengan WARNING / banner lain, ditampilkan sesudahnya
        string areaName, areaNext;
        public void Area(string s) { areaNext = s; }
        public void ShowControls() { hintT = 9f; } // diagram tombol di tengah bawah (ControlHint)
        public void RoomName(string s) { roomText.Text = s; roomT = 2.2f; }
        public void Hurt() { hurtT = 0.15f; }

        // Angka melayang di panel kiri bawah: ammo = di samping angka amunisi, grenade = di bawah ikon granat.
        public void AmmoPop(string text, bool good, bool grenade = false)
        {
            if (!blRoot) return;
            var start = grenade ? new Vector2(100, 132) : new Vector2(60, 150);
            var t = UIKit.Text(blRoot, text, start.x, start.y, 60, 8, good ? new Color(0.45f, 1f, 0.45f) : new Color(1f, 0.35f, 0.3f), 1);
            pops.Add((t, 1.2f, start));
            if (pops.Count > 6) { if (pops[0].t) Destroy(pops[0].t.gameObject); pops.RemoveAt(0); }
        }
        public void FlashAmmo() { ammoFlashT = 0.5f; }
        public void ObjectiveChanged() { objFlashT = 0.6f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var g = Game.I;
            var pl = Player.I;
            var ms = Mission.I;
            bool playing = g.State == GameState.Playing;
            bool quiet = MapUI.Open || !playing; // peta/panel terbuka: pesan HUD disembunyikan supaya tidak bertumpuk
            crosshair.gameObject.SetActive(playing && pl && !pl.Dead);

            if (pl)
            {
                hp.Set(pl.hp / pl.maxHp, dt);
                ar.Set(pl.armor / Mathf.Max(1, pl.armorCap), dt);
                hpText.Text = Mathf.CeilToInt(pl.hp) + "/" + Mathf.CeilToInt(pl.maxHp);
                arText.Text = Mathf.CeilToInt(pl.armor) + "/" + Mathf.CeilToInt(pl.armorCap);
                bool low = pl.hp < pl.maxHp * 0.25f && !pl.Dead;
                hp.fill.color = low && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f ? UIKit.White : UIKit.Red;

                var w = pl.Def;
                var gs = Art.Gun(w);
                if (weaponIcon.sprite != gs && gs)
                {
                    weaponIcon.sprite = gs;
                    weaponIcon.enabled = true;
                    var irt = weaponIcon.rectTransform;
                    var gsz = Art.Size(gs);
                    irt.sizeDelta = gsz;
                    irt.anchoredPosition = new Vector2(Mathf.Round(4 + Mathf.Max(0, (78 - gsz.x) / 2f)), -(147 - gsz.y));
                }
                weaponName.Text = "[" + ((int)w.id + 1) + "] " + w.name;
                int m = pl.mag[(int)w.id], r = pl.reserve[(int)w.id];
                ammo.Text = m + " / " + (r < 0 ? "INF" : r.ToString());
                bool lowAmmo = m <= w.mag / 4;
                ammo.color = ammoFlashT > 0 && Mathf.Repeat(Time.unscaledTime * 8, 1) < 0.5f ? UIKit.Red : lowAmmo ? UIKit.Red : UIKit.White;
                ammoFlashT -= dt;
                reload.bg.gameObject.SetActive(pl.Reloading); reload.fill.gameObject.SetActive(pl.Reloading);
                reloadLabel.gameObject.SetActive(pl.Reloading);
                if (pl.Reloading) reload.Set(pl.ReloadProgress, dt);
                grenadeCount.Text = "X" + g.run.grenades;
                grenadeCount.color = g.run.grenades == 0 ? UIKit.Red : UIKit.White;
                // slot night vision: ikon menyala hijau & latar berdenyut pelan selama dipakai
                bool nv = NightVision.On;
                nvIcon.sprite = Art.Icon(nv ? "v3/city/icon_nvg_on" : "v3/city/icon_nvg");
                nvIcon.color = nv ? Color.white : new Color(0.72f, 0.76f, 0.8f, 0.9f);
                nvText.Text = nv ? "ON" : "OFF"; nvText.color = nv ? NvGreen : UIKit.Grey;
                nvBack.color = new Color(0.3f, 1f, 0.35f, NightVision.K * (0.16f + 0.05f * Mathf.Sin(Time.unscaledTime * 3f)));
                nvLines.color = new Color(0f, 0.05f, 0f, 0.2f * NightVision.K); nvLines.enabled = NightVision.K > 0.01f;
                bool torch = pl.TorchOn;
                if (torch != torchShown)
                {
                    torchShown = torch;
                    torchIcon.sprite = Art.Icon(torch ? "v3/city/icon_torch_on" : "v3/city/icon_torch");
                    torchIcon.color = torch ? Color.white : new Color(0.72f, 0.76f, 0.8f, 0.9f);
                    torchText.Text = torch ? "ON" : "OFF"; torchText.color = torch ? TorchGold : UIKit.Grey;
                }
                torchBack.color = new Color(1f, 0.85f, 0.5f, torch ? 0.1f : 0f);
                nvLines.uvRect = new Rect(0, Time.unscaledTime * 0.05f, 1, Mathf.Max(1f, Screen.height / 4f));

                if (ms)
                {
                    cardR.color = ms.redKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f);
                    cardB.color = ms.blueKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f);
                }

                // vignette: kena hit + denyut saat health rendah
                hurtT -= dt;
                float va = hurtT > 0 ? 0.45f : 0f;
                if (low) va = Mathf.Max(va, 0.18f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
                if (doomT > 0f && !quiet) va = Mathf.Max(va, Mathf.Clamp01(doomT / 0.6f) * (0.45f + 0.25f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin((DoomTime - doomT) * 7.5f)), 6f)));
                if (Level.I && Level.I.HoldLeft >= 0f && Level.I.Apocalypse && doomT <= 0f && !quiet) va = Mathf.Max(va, 0.16f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.8f), 2f)); // tepi layar berdenyut merah mengikuti klakson alarm
                if (warnT > 0f && !quiet) va = Mathf.Max(va, 0.28f * Mathf.Clamp01(warnT / 0.5f) * (0.55f + 0.45f * Mathf.Cos((WarnTime - warnT) * 9f)));
                vignette.color = new Color(0.9f, 0.1f, 0.1f, va);

                // crosshair
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Controls.MousePos(), null, out var lp);
                crosshair.localPosition = new Vector3(Mathf.Round(lp.x), Mathf.Round(lp.y), 0);
                float spread = pl.CrosshairSpread, sp = 1f + spread / 12f;
                float cs = Mathf.Round(sp * 2) / 2f * UIRoot.PanelPerHud;
                crosshair.localScale = new Vector3(cs, cs, 1);
                crossImg.sprite = Art.Frame("crosshair", spread > 6 ? 1 : 0);
                crossReloadBg.gameObject.SetActive(pl.Reloading);
                crossReloadFill.gameObject.SetActive(pl.Reloading);
                crossReloadFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(14 * pl.ReloadProgress), 2);

                // prompt peti
                var crate = pl.NearCrate; var use = HospitalPower.PromptAt; // prompt [E]: peti, atau fuse/panel listrik (chapter 2 lantai 3)
                prompt.gameObject.SetActive((crate || use.HasValue) && playing);
                string ptxt = crate ? "[E] BUKA" : use.HasValue ? HospitalPower.PromptText : null;
                if (ptxt != null && ptxt != promptShown) { promptShown = ptxt; prompt.Text = ptxt; }
                if (crate) prompt.rectTransform.localPosition = WorldToHud((Vector2)crate.transform.position + Vector2.up * 1.1f) + new Vector2(-50, 4);
                else if (use.HasValue) prompt.rectTransform.localPosition = WorldToHud(use.Value + Vector2.up * 1.1f) + new Vector2(-50, 4);
            }

            if (ms)
            {
                objective.Text = ms.ObjectiveText;
                objFlashT -= dt;
                UpdateObjectives(ms);
                var way = ms.Waypoint(out bool gate); if (Level.I && Level.I.NavHidden) way = null; // sedang mempertahankan camp: tanpa panah
                arrow.Tick(way, gate, playing && !MapUI.Open);
            }

            int cr = g.run.credits;
            if (shownCredits != cr)
            {
                creditAcc += dt * Mathf.Max(60, Mathf.Abs(cr - shownCredits) * 4);
                int step = Mathf.FloorToInt(creditAcc);
                creditAcc -= step;
                shownCredits = (int)Mathf.MoveTowards(shownCredits, cr, Mathf.Max(1, step));
            }
            credits.Text = "$" + shownCredits;
            kills.Text = "KILLS " + (ms ? ms.kills : 0);

            var bs = Boss.I;
            bool showBoss = bs && bs.Awake && !bs.IsDead;
            bossRoot.gameObject.SetActive(showBoss);
            if (showBoss) boss.Set(bs.hp / bs.MaxHP, dt);

            // panel hitung mundur: helikopter, atau "PERTAHANKAN CAMP" selama alarm darurat pos berbunyi (Level.HoldCamp)
            var lvl = Level.I; bool heli = EvacTime >= 0f, hold = !heli && lvl && lvl.HoldLeft >= 0f && lvl.Apocalypse, evac = (heli || hold) && playing;
            evacRoot.gameObject.SetActive(evac);
            if (evac)
            {
                int sec = Mathf.CeilToInt(heli ? EvacTime : lvl.HoldLeft);
                evacTimer.Text = (sec / 60) + ":" + (sec % 60).ToString("00");
                evacTimer.color = sec <= 10 && Mathf.Repeat(Time.unscaledTime * 2f, 1f) < 0.5f ? UIKit.Red : UIKit.White;
                evacLabel.color = hold ? Color.Lerp(UIKit.Amber, UIKit.Red, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.8f)) : UIKit.Amber;
                evacLabel.Text = hold ? "PERTAHANKAN CAMP" : sec > 0 ? "HELIKOPTER TIBA DALAM" : "HELIKOPTER MENDARAT!";
            }

            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var (t, life, st) = pops[i];
                life -= dt;
                if (life <= 0 || !t) { if (t) Destroy(t.gameObject); pops.RemoveAt(i); continue; }
                pops[i] = (t, life, st);
                ((RectTransform)t.transform).anchoredPosition = new Vector2(st.x, -(st.y - (1.2f - life) * 12f));
                var c = t.color; c.a = Mathf.Clamp01(life / 0.4f); t.color = c;
            }

            hintT -= dt;
            hint.Tick(quiet ? 0f : Mathf.Clamp01(hintT / 1f), rt.rect.size);
            float toastY = Mathf.Min(ToastBottom, 180f - hint.Top - 3f); // toast naik ke atas diagram kontrol selama diagram tampil
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var (t, life) = toasts[i];
                life -= dt;
                if (life <= 0 || !t) { if (t) Destroy(t.gameObject); toasts.RemoveAt(i); continue; }
                toasts[i] = (t, life);
                float th = t.rectTransform.sizeDelta.y; // terbaru paling bawah, yang lama naik
                t.rectTransform.anchoredPosition = new Vector2((320 - ToastW) / 2f, -(toastY - th));
                toastY -= th + 3f;
                var c = t.color; c.a = quiet ? 0f : Mathf.Clamp01(life / 0.3f); t.color = c;
            }
            bannerT -= dt;
            if (areaNext != null && bannerT <= 0f && warnT <= 0f && !quiet) { string s = areaNext; areaNext = null; Banner(s, UIKit.Red); areaName = s; }
            banner.gameObject.SetActive(bannerT > 0 && !quiet);
            UpdateWarning(dt, quiet);
            UpdateDoom(dt, quiet);
            UpdateToll(dt, quiet);
            UpdateRadio(dt, quiet);
            PlaceTop(evac);
            roomT -= dt;
            roomText.color = new Color(UIKit.Grey.r, UIKit.Grey.g, UIKit.Grey.b, Mathf.Clamp01(roomT / 0.5f));
        }

        void UpdateWarning(float dt, bool quiet)
        {
            warnT -= dt; bool on = warnT > 0f && !quiet;
            if (warnRoot.gameObject.activeSelf != on) warnRoot.gameObject.SetActive(on);
            if (!on) return;
            float age = WarnTime - warnT, pulse = 0.5f + 0.5f * Mathf.Cos(age * 9f), fade = Mathf.Clamp01(warnT / 0.45f) * Mathf.Clamp01(age / 0.08f);
            warnRoot.anchoredPosition = new Vector2(age < 0.35f ? Random.Range(-1.6f, 1.6f) * (1f - age / 0.35f) : 0f, -Mathf.Round(rt.rect.size.y * 0.06f));
            float pop = age < 0.16f ? Mathf.Lerp(1.7f, 1f, Mathf.SmoothStep(0f, 1f, age / 0.16f)) : 1f + 0.05f * pulse; // menghantam masuk, lalu berdenyut
            warnIcon.rectTransform.localScale = Vector3.one * pop; warnIcon.color = new Color(1f, 1f, 1f, fade * (0.8f + 0.2f * pulse));
            var c = Color.Lerp(new Color(0.75f, 0.08f, 0.06f), new Color(1f, 0.28f, 0.2f), pulse); c.a = fade; warnText.color = c;
            c.a *= 0.8f; warnL.color = warnR.color = c;
            float w = 60f * Mathf.SmoothStep(0f, 1f, age / 0.35f); warnL.rectTransform.sizeDelta = warnR.rectTransform.sizeDelta = new Vector2(w, 1f);
        }

        // ---- Judul khusus saat masuk JALAN TOL: tulisan merah darah besar yang bergetar, cipratan darah di belakangnya,
        // tetesan darah yang mengalir turun dari huruf, dan subjudul seram yang berkedip. Menggantikan banner area biasa.
        RectTransform tollRoot; PixelText tollText, tollShadow, tollSub; Image[] tollDrip, tollDrop, tollSplat; float[] dripLen, dripAt; float tollT;
        const float TollTime = 4.4f; static readonly Vector2 TollAt = new Vector2(100, -34);
        void BuildToll()
        {
            tollRoot = UIKit.Rect(rt, "TollTitle", new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(200, 110), new Vector2(0.5f, 0.5f));
            tollSplat = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var im = UIKit.Img(tollRoot, Art.Frame("blood_big", i), 0, 0, i == 0 ? 120 : 70, i == 0 ? 70 : 46); im.raycastTarget = false;
                im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                im.rectTransform.anchoredPosition = new[] { new Vector2(100, -44), new Vector2(38, -40), new Vector2(166, -50) }[i];
                im.rectTransform.localRotation = Quaternion.Euler(0, 0, new[] { 0f, 35f, -50f }[i]);
                tollSplat[i] = im;
            }
            tollShadow = UIKit.Text(tollRoot, "JALAN TOL", 0, 0, 80, 8, Color.black, 1, TextAnchor.UpperCenter);
            tollText = UIKit.Text(tollRoot, "JALAN TOL", 0, 0, 80, 8, UIKit.Red, 1, TextAnchor.UpperCenter);
            foreach (var tx in new[] { tollShadow, tollText }) { tx.rectTransform.pivot = new Vector2(0.5f, 1f); tx.rectTransform.anchoredPosition = TollAt; tx.rectTransform.localScale = new Vector3(3.4f, 3.4f, 1f); }
            int n = 11; tollDrip = new Image[n]; tollDrop = new Image[n]; dripLen = new float[n]; dripAt = new float[n];
            for (int i = 0; i < n; i++)
            {
                float x = 100f - 92f + 184f * (i + 0.5f) / n + Random.Range(-4f, 4f);
                tollDrip[i] = UIKit.Fill(tollRoot, 0, 0, Random.Range(1.6f, 3f), 1, new Color(0.45f, 0f, 0.02f));
                tollDrip[i].rectTransform.pivot = new Vector2(0.5f, 1f); tollDrip[i].rectTransform.anchoredPosition = new Vector2(x, TollAt.y - 26f);
                tollDrop[i] = UIKit.Fill(tollRoot, 0, 0, tollDrip[i].rectTransform.sizeDelta.x + 1.4f, 3f, new Color(0.55f, 0.02f, 0.03f));
                tollDrop[i].rectTransform.pivot = new Vector2(0.5f, 1f);
                dripLen[i] = Random.Range(5f, 30f); dripAt[i] = Random.Range(0.15f, 0.9f);
            }
            tollSub = UIKit.Text(tollRoot, "TIDAK ADA YANG KELUAR HIDUP-HIDUP", 0, 0, 200, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            tollSub.rectTransform.pivot = new Vector2(0.5f, 1f); tollSub.rectTransform.anchoredPosition = new Vector2(100, -96);
            tollSub.gameObject.SetActive(false); // cukup judul JALAN TOL saja (permintaan)
            tollRoot.gameObject.SetActive(false);
        }
        public void TollTitle()
        {
            tollT = TollTime; bannerT = 0f; areaNext = null; areaName = null;
            AudioManager.I?.Play("sfx_gore_splat", 1f, 0f); AudioManager.I?.Play("sfx_runner_screech", 0.55f, 0.05f);
        }
        void UpdateToll(float dt, bool quiet)
        {
            tollT -= dt; bool on = tollT > 0f && !quiet && doomT <= 0f;
            if (tollRoot.gameObject.activeSelf != on) tollRoot.gameObject.SetActive(on);
            if (!on) return;
            float age = TollTime - tollT, fade = Mathf.Clamp01(tollT / 0.7f);
            // muncul dengan hentakan, lalu bergetar pelan; warna darah gelap yang berdenyut
            float slam = age < 0.18f ? Mathf.Lerp(5f, 3.4f, Mathf.SmoothStep(0f, 1f, age / 0.18f)) : 3.4f, sh = age < 0.4f ? 3f * (1f - age / 0.4f) + 0.5f : 0.5f;
            var jit = new Vector2(Random.Range(-sh, sh), Random.Range(-sh, sh) * 0.5f);
            var c = Color.Lerp(new Color(0.5f, 0f, 0.02f), new Color(0.85f, 0.04f, 0.04f), 0.5f + 0.5f * Mathf.Sin(age * 5f)); c.a = fade;
            tollText.color = c; tollText.rectTransform.localScale = new Vector3(slam, slam, 1f); tollText.rectTransform.anchoredPosition = TollAt + jit;
            tollShadow.color = new Color(0f, 0f, 0f, fade * 0.85f); tollShadow.rectTransform.localScale = tollText.rectTransform.localScale; tollShadow.rectTransform.anchoredPosition = TollAt + jit + new Vector2(1.5f, -1.5f);
            for (int i = 0; i < tollSplat.Length; i++)
            {
                float k = Mathf.Clamp01((age - i * 0.06f) / 0.12f);
                tollSplat[i].color = new Color(0.42f, 0f, 0.02f, fade * k * (i == 0 ? 0.75f : 0.6f));
                tollSplat[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, k);
            }
            for (int i = 0; i < tollDrip.Length; i++)
            {   // tetesan mengalir turun pelan lalu menggantung
                float k = Mathf.Clamp01((age - dripAt[i]) / 2.2f), len = 1f + dripLen[i] * (1f - Mathf.Pow(1f - k, 2f));
                var d = tollDrip[i].rectTransform; d.sizeDelta = new Vector2(d.sizeDelta.x, len);
                tollDrip[i].color = new Color(0.45f, 0f, 0.02f, fade);
                tollDrop[i].rectTransform.anchoredPosition = d.anchoredPosition + new Vector2(0, -len + 1f);
                tollDrop[i].color = new Color(0.55f, 0.02f, 0.03f, fade * (k > 0f ? 1f : 0f));
            }
            tollSub.color = new Color(1f, 0.78f, 0.74f, fade * Mathf.Clamp01((age - 0.8f) / 0.4f) * (Random.value < 0.06f ? 0.25f : 1f));
        }

        // ---- Chat radio (menunggu helikopter): tiap pesan muncul dengan semburan statis, huruf diketik satu per satu dengan
        // kursor berkedip, lampu "TX" berkedip saat bicara, lalu memudar. Maks. 3 pesan bertumpuk, yang terbaru di bawah.
        class RadioMsg { public RectTransform root; public Image bg, bar, led; public PixelText who, text; public string msg; public float age; }
        RectTransform radioRoot; readonly List<RadioMsg> radio = new List<RadioMsg>();
        const float RadioW = 172f, RadioLife = 9f, RadioCps = 34f;
        public void Radio(string who, string msg, Color c)
        {
            var m = new RadioMsg { msg = msg };
            m.root = UIKit.Rect(radioRoot, "RadioMsg", new Vector2(0f, 1f), Vector2.zero, new Vector2(RadioW, 24f), new Vector2(0f, 1f));
            m.bg = UIKit.Fill(m.root, 0, 0, RadioW, 24f, new Color(0.02f, 0.04f, 0.03f, 0.72f));
            m.bar = UIKit.Fill(m.root, RadioW - 2f, 0, 2f, 24f, c); // garis warna di tepi luar (kanan)
            m.led = UIKit.Fill(m.root, 6f, 3f, 4f, 4f, UIKit.Red);
            m.who = UIKit.Text(m.root, who + " >>", 13f, 2f, RadioW - 16f, 8f, c);
            m.text = UIKit.Text(m.root, "", 6f, 12f, RadioW - 10f, 8f, UIKit.White, 1, TextAnchor.UpperLeft, true);
            radio.Add(m);
            if (radio.Count > 3) { Destroy(radio[0].root.gameObject); radio.RemoveAt(0); }
            AudioManager.I?.Play("sfx_radio_in", 0.75f, 0.03f);
        }
        public void RadioClear() { foreach (var m in radio) if (m.root) Destroy(m.root.gameObject); radio.Clear(); }
        const string Garble = "#%*/=+<>|";
        void UpdateRadio(float dt, bool quiet)
        {
            radioRoot.gameObject.SetActive(!quiet && radio.Count > 0);
            float y = 0f;
            for (int i = 0; i < radio.Count; i++)
            {
                var m = radio[i]; m.age += dt;
                if (m.age > RadioLife) { Destroy(m.root.gameObject); radio.RemoveAt(i--); continue; }
                int n = Mathf.Clamp(Mathf.FloorToInt((m.age - 0.25f) * RadioCps), 0, m.msg.Length); bool typing = n < m.msg.Length;
                string s = m.msg.Substring(0, n);
                if (m.age < 0.25f) { var g = new char[Mathf.Min(m.msg.Length, 14)]; for (int k = 0; k < g.Length; k++) g[k] = Garble[Random.Range(0, Garble.Length)]; s = new string(g); } // semburan statis sebelum suara jelas
                else if (typing || Mathf.Repeat(m.age * 2.5f, 1f) < 0.5f && m.age < 3f) s += "_";
                if (m.text.Text != s) m.text.Text = s;
                float h = Mathf.Max(8f, m.text.PreferredHeight(RadioW - 10f)) + 15f;
                m.root.sizeDelta = new Vector2(RadioW, h); m.bg.rectTransform.sizeDelta = new Vector2(RadioW, h); m.bar.rectTransform.sizeDelta = new Vector2(2f, h);
                float fade = Mathf.Clamp01((RadioLife - m.age) / 1f) * Mathf.Clamp01(m.age / 0.12f), jit = m.age < 0.25f ? Random.Range(-1.5f, 1.5f) : 0f;
                m.root.anchoredPosition = new Vector2(jit, -y); y += h + 3f;
                m.bg.color = new Color(0.02f, 0.04f, 0.03f, 0.72f * fade);
                var bc = m.bar.color; bc.a = fade; m.bar.color = bc; var wc = m.who.color; wc.a = fade; m.who.color = wc;
                m.text.color = new Color(0.9f, 0.95f, 0.9f, fade * (m.age < 0.25f ? 0.6f : 1f));
                m.led.color = new Color(1f, 0.15f, 0.1f, fade * (typing ? (Mathf.Repeat(m.age * 6f, 1f) < 0.5f ? 1f : 0.2f) : 0.2f));
            }
            // di bawah minimap & tulisan [M] PETA; pesan baru menumpuk ke bawah
            radioRoot.sizeDelta = new Vector2(RadioW, Mathf.Max(1f, y)); radioRoot.anchoredPosition = new Vector2(-3f, -(MapUI.MiniBottom + 6f));
        }

        void UpdateDoom(float dt, bool quiet)
        {
            doomT -= dt; bool on = doomT > 0f && !quiet;
            if (doomRoot.gameObject.activeSelf != on) doomRoot.gameObject.SetActive(on);
            if (!on) return;
            float age = DoomTime - doomT, fade = Mathf.Clamp01(doomT / 0.6f);
            // layar: kilat putih saat menghantam, lalu kedip merah seperti lampu alarm
            bool strobe = Mathf.Repeat(age * 2.2f, 1f) < 0.16f;
            doomFlash.color = age < 0.07f ? new Color(1f, 0.85f, 0.8f, 0.8f) : new Color(0.5f, 0f, 0.02f, (strobe ? 0.34f : 0.12f + 0.06f * Mathf.Sin(age * 20f)) * fade);
            // tengkorak menghantam dari besar, lalu berdenyut seperti detak jantung dan terus bergetar
            float slam = age < 0.22f ? Mathf.Lerp(3.4f, 1f, Mathf.SmoothStep(0f, 1f, age / 0.22f)) : 1f;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(age * 7.5f)), 8f) * 0.09f, sh = age < 0.5f ? 4f * (1f - age / 0.5f) + 0.6f : 0.6f;
            bool glitch = age < 0.3f || Random.value < 0.12f;
            doomSkull.rectTransform.localScale = Vector3.one * (slam + beat);
            doomSkull.rectTransform.anchoredPosition = SkullAt + new Vector2(Random.Range(-sh, sh), Random.Range(-sh, sh));
            doomSkull.color = new Color(1f, 1f, 1f, fade * (Random.value < 0.04f ? 0.35f : 1f));
            doomGhost.rectTransform.localScale = Vector3.one * (slam + beat) * 1.07f;
            doomGhost.rectTransform.anchoredPosition = SkullAt + (glitch ? new Vector2(Random.Range(-6f, 6f), Random.Range(-2f, 2f)) : Vector2.zero);
            doomGhost.color = new Color(1f, 0.08f, 0.06f, fade * (glitch ? 0.6f : 0.22f));
            // WARNING raksasa: berdenyut merah, sesekali tersentak (glitch) dengan bayangan putih bergeser
            float tp = 0.5f + 0.5f * Mathf.Cos(age * 12f);
            var c = Color.Lerp(new Color(0.72f, 0.03f, 0.03f), new Color(1f, 0.3f, 0.22f), tp); c.a = fade * Mathf.Clamp01((age - 0.12f) / 0.06f);
            doomText.color = c; doomText.rectTransform.anchoredPosition = WarnAt + (glitch ? new Vector2(Random.Range(-3f, 3f), 0f) : Vector2.zero);
            doomText2.color = new Color(1f, 1f, 1f, glitch ? c.a * 0.55f : 0f); doomText2.rectTransform.anchoredPosition = WarnAt + new Vector2(Random.Range(-5f, 5f), 1f);
            doomSub.color = new Color(1f, 0.86f, 0.8f, fade * Mathf.Clamp01((age - 0.6f) / 0.3f) * (Mathf.Repeat(age * 3f, 1f) < 0.75f ? 1f : 0.3f));
            float w = 80f * Mathf.SmoothStep(0f, 1f, (age - 0.15f) / 0.4f); doomBarL.rectTransform.sizeDelta = doomBarR.rectTransform.sizeDelta = new Vector2(w, 2f);
            doomBarL.color = doomBarR.color = c;
        }

        // Hitung mundur helikopter + pengumuman besar (banner) di sepertiga atas layar, tidak di tengah permainan.
        // Besar banner menyesuaikan panjang teks: pendek = 1,5x teks HUD, panjang = seukuran teks HUD, dan selalu muat di layar.
        void PlaceTop(bool evac)
        {
            var size = rt.rect.size;
            float y = Mathf.Round(size.y * 0.21f);
            roomText.rectTransform.anchoredPosition = new Vector2(size.x >= 480f ? 80f : 156f, -4f); // layar sempit: geser agar tidak menimpa panel HP
            if (evac)
            {
                // di tepi atas; turun ke bawah kotak objektif bila layarnya sempit
                bool clash = objBg.rectTransform.sizeDelta.x + 6f > (size.x - EvacW) * 0.5f;
                float ey = clash ? 25f + objBg.rectTransform.sizeDelta.y + 3f : 14f;
                evacRoot.anchoredPosition = new Vector2(0, -ey);
                y = Mathf.Max(y, ey + EvacH + 5f);
            }
            if (bannerT <= 0) return;
            if (warnT > 0f) y = Mathf.Max(y, size.y * 0.06f + 116f); // di bawah tanda bahaya
            float u = UIRoot.HudScale, full = size.x * u, w = Mathf.Max(1, banner.Width);
            float px = Mathf.Clamp(Mathf.Floor(full * 0.55f / w), u, Mathf.Round(u * 1.5f));
            if (bannerT > 1.48f) px += 1f; // hentakan kecil saat muncul
            px = Mathf.Max(1f, Mathf.Min(px, Mathf.Floor(full * 0.94f / w)));
            banner.rectTransform.localScale = new Vector3(px / u, px / u, 1f);
            banner.rectTransform.anchoredPosition = new Vector2(0, -y);
        }

        // Teks objektif sedikit lebih kecil dari teks HUD bila layarnya cukup rapat, dibulatkan supaya tiap piksel huruf
        // jatuh tepat di piksel layar (skala pecahan biasa membuat huruf piksel terlihat blur/tidak rata).
        float objUnit = 1f, objHeadUnit = 1f;
        void SyncObjectiveScale()
        {
            var cv = GetComponentInParent<Canvas>();
            float sf = cv ? Mathf.Max(1f, cv.scaleFactor) : 1f;
            if (Mathf.Approximately(sf, objOutlineScale)) return;
            objOutlineScale = sf;
            objUnit = Mathf.Max(1f, Mathf.Round(0.85f * sf)) / sf;
            objHeadUnit = 1f;
            foreach (var t in objLines) t.rectTransform.localScale = new Vector3(objUnit, objUnit, 1f);
            objHeader.rectTransform.localScale = new Vector3(objHeadUnit, objHeadUnit, 1f);
        }

        // Objektif muncul satu per satu: hanya objektif aktif yang tampil. Saat selesai, baris lama
        // berubah hijau lalu memudar, dan objektif berikutnya masuk dengan efek geser + kedip.
        int objShown = -1, objDoneIdx = -1;
        float objDoneT, objNewT;
        const float ObjDoneTime = 1.8f;

        void UpdateObjectives(Mission ms)
        {
            SyncObjectiveScale();
            var objs = ms.Objectives;
            int n = objs != null ? objs.Length : 0;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < objLines.Length; i++) { objLines[i].gameObject.SetActive(false); objMarks[i].gameObject.SetActive(false); }
            if (n == 0) { objHeader.Text = "OBJEKTIF"; objBg.rectTransform.sizeDelta = new Vector2(150, 16); return; }

            int cur = Mathf.Clamp(ms.objIndex, 0, n - 1);
            if (objShown < 0) { objShown = cur; objNewT = 1f; }          // awal misi: langsung tampil
            else if (cur != objShown)
            {
                objDoneIdx = cur > objShown ? objShown : -1;
                objDoneT = objDoneIdx >= 0 ? ObjDoneTime : 0f;
                objShown = cur; objNewT = 0f;
            }
            objDoneT -= dt; objNewT += dt;
            bool blink = Mathf.Repeat(Time.unscaledTime * 2.5f, 1f) < 0.6f;
            int row = 0;

            // baris objektif yang baru selesai (hijau, memudar)
            if (objDoneT > 0 && objDoneIdx >= 0 && objDoneIdx < n && !ms.done)
            {
                float a = Mathf.Clamp01(objDoneT / 0.6f);
                SetObjRow(row++, (objDoneIdx + 1) + ". " + objs[objDoneIdx].text + "  - SELESAI",
                    new Color(0.55f, 0.92f, 0.5f, a), new Color(0.4f, 0.85f, 0.35f, a), 0f);
            }

            if (ms.done)
                SetObjRow(row++, "SEMUA OBJEKTIF SELESAI", new Color(0.55f, 0.92f, 0.5f), new Color(0.4f, 0.85f, 0.35f), 0f);
            else
            {
                // objektif aktif: masuk dengan geser + memudar masuk, kedip sebentar
                string txt = objs[cur].text;
                if (ms.CardCall) txt = "AMBIL KARTU AKSES LV 2";
                if (!string.IsNullOrEmpty(ms.objectiveOverride)) txt = ms.objectiveOverride;
                float k = Mathf.Clamp01(objNewT / 0.35f);
                bool flash = objNewT < 1.4f || objFlashT > 0;
                Color tc = flash ? (blink ? UIKit.White : UIKit.Amber) : new Color(1f, 0.88f, 0.55f);
                tc.a = k;
                Color mc = blink ? UIKit.Amber : new Color(0.55f, 0.4f, 0.1f, 0.9f);
                mc.a *= k;
                SetObjRow(row++, (cur + 1) + ". " + txt, tc, mc, (1f - k) * 10f);
            }

            objHeader.Text = ms.done ? "OBJEKTIF  " + n + "/" + n : "OBJEKTIF  " + (cur + 1) + "/" + n;
            objBg.rectTransform.sizeDelta = new Vector2(Mathf.Max(120, 13 + Longest(row) + 8), 16 + row * ObjStep);
        }

        void SetObjRow(int i, string text, Color textCol, Color markCol, float slide)
        {
            var t = objLines[i]; var mk = objMarks[i];
            t.gameObject.SetActive(true); mk.gameObject.SetActive(true);
            t.Text = text; t.color = textCol; mk.color = markCol;
            var p = t.rectTransform.anchoredPosition;
            t.rectTransform.anchoredPosition = new Vector2(13f + Mathf.Round(slide * objOutlineScale) / Mathf.Max(1f, objOutlineScale), p.y);
        }

        int Longest(int n)
        {
            float m = 0;
            for (int i = 0; i < n; i++) m = Mathf.Max(m, objLines[i].Width * objUnit);
            return Mathf.CeilToInt(m);
        }

        Vector2 WorldToHud(Vector2 world)
        {
            var cam = CameraRig.I.cam;
            var sp = cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, null, out var lp);
            return lp;
        }
    }
}
