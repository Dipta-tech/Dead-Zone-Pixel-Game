using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // HUD sesuai GDD 19.3 (koordinat piksel resolusi referensi 320x180, diangkur ke sudut layar).
    public class HUD : MonoBehaviour
    {
        public static HUD I;
        RectTransform rt;
        UIKit.Bar hp, ar, boss, reload;
        PixelText hpText, objective, credits, kills, weaponName, ammo, grenades, banner, hint, roomText, prompt, bossName, reloadLabel;
        Image weaponIcon, cardR, cardB, vignette, crossImg;
        RectTransform crosshair, arrow, bossRoot;
        Image crossReloadBg, crossReloadFill;
        readonly List<(PixelText t, float life)> toasts = new List<(PixelText, float)>();
        float hurtT, bannerT, hintT, roomT, ammoFlashT, objFlashT;
        int shownCredits, shownKills;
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

            // kiri atas: health/armor
            var tl = Corner("TopLeft", new Vector2(0, 1));
            UIKit.Text(tl, "HP", 4, 4, 12, 8, UIKit.Red);
            hp = UIKit.MakeBar(tl, 16, 5, 64, 5, UIKit.Red);
            ar = UIKit.MakeBar(tl, 16, 12, 64, 3, UIKit.Blue);
            hpText = UIKit.Text(tl, "100", 84, 4, 40, 8, UIKit.White);

            // tengah atas: objektif + boss
            var tc = Corner("TopCenter", new Vector2(0.5f, 1));
            objective = UIKit.Text(tc, "", 76, 4, 168, 8, UIKit.White, 1, TextAnchor.UpperCenter);
            roomText = UIKit.Text(tc, "", 76, 36, 168, 8, UIKit.Grey, 1, TextAnchor.UpperCenter);
            bossRoot = UIKit.TL(tc, "Boss", 0, 0, 320, 40);
            bossName = UIKit.Text(bossRoot, "MUTANT", 80, 14, 160, 8, UIKit.Magenta, 1, TextAnchor.UpperCenter);
            boss = UIKit.MakeBar(bossRoot, 80, 24, 160, 5, UIKit.Magenta);
            UIKit.Fill(bossRoot, 80 + 160 * 0.66f, 23, 1, 7, UIKit.White);
            UIKit.Fill(bossRoot, 80 + 160 * 0.33f, 23, 1, 7, UIKit.White);
            bossRoot.gameObject.SetActive(false);

            // kanan atas: credit / kills
            var tr = Corner("TopRight", new Vector2(1, 1));
            credits = UIKit.Text(tr, "", 196, 4, 120, 8, UIKit.Amber, 1, TextAnchor.UpperRight);
            kills = UIKit.Text(tr, "", 196, 13, 120, 8, UIKit.White, 1, TextAnchor.UpperRight);

            // kiri bawah: senjata / ammo
            var bl = Corner("BottomLeft", new Vector2(0, 0));
            weaponIcon = UIKit.Img(bl, Art.Frame("weapon_icons", 0), 2, 146, 32, 32);
            weaponName = UIKit.Text(bl, "", 36, 150, 80, 8, UIKit.Grey);
            ammo = UIKit.Text(bl, "", 36, 159, 120, 16, UIKit.White, 2);
            reload = UIKit.MakeBar(bl, 36, 176, 50, 2, UIKit.Amber, false);
            reloadLabel = UIKit.Text(bl, "RELOAD", 90, 172, 40, 8, UIKit.Amber);

            // kanan bawah: granat / kartu
            var br = Corner("BottomRight", new Vector2(1, 0));
            grenades = UIKit.Text(br, "", 196, 156, 120, 8, UIKit.White, 1, TextAnchor.UpperRight);
            UIKit.Text(br, "KARTU", 248, 168, 30, 8, UIKit.Grey);
            cardR = UIKit.Img(br, Art.Frame("pickups", 4), 280, 164, 16, 16);
            cardB = UIKit.Img(br, Art.Frame("pickups", 5), 298, 164, 16, 16);

            // tengah bawah: toast, banner, hint
            var bc = Corner("BottomCenter", new Vector2(0.5f, 0));
            hint = UIKit.Text(bc, "", 10, 112, 300, 20, UIKit.White, 1, TextAnchor.UpperCenter);
            var mid = Corner("Center", new Vector2(0.5f, 0.5f));
            banner = UIKit.Text(mid, "", 0, 50, 320, 16, UIKit.Red, 2, TextAnchor.UpperCenter);

            prompt = UIKit.Text(rt, "[E] BUKA", 0, 0, 60, 8, UIKit.Amber, 1, TextAnchor.UpperCenter);
            prompt.gameObject.SetActive(false);

            arrow = (RectTransform)UIKit.Img(rt, Art.Frame("arrow", 0), 0, 0, 8, 8).transform;
            arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchorMin = arrow.anchorMax = new Vector2(0.5f, 0.5f);

            crosshair = UIKit.Rect(rt, "Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16));
            crossImg = crosshair.gameObject.AddComponent<Image>();
            crossImg.sprite = Art.Frame("crosshair", 0);
            crossImg.raycastTarget = false;
            crossReloadBg = UIKit.Fill(crosshair, 1, 18, 14, 2, new Color(0, 0, 0, 0.7f));
            crossReloadFill = UIKit.Fill(crosshair, 1, 18, 14, 2, UIKit.Amber);
        }

        static Sprite MakeVignette()
        {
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
            return Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16);
        }

        // ------------------------------------------------------------ API
        public void Toast(string s, Color c)
        {
            var bc = rt.Find("BottomCenter");
            var t = UIKit.Text(bc, s, 10, 146, 300, 8, c, 1, TextAnchor.UpperCenter);
            toasts.Add((t, 1.5f));
            if (toasts.Count > 3) { Destroy(toasts[0].t.gameObject); toasts.RemoveAt(0); }
        }

        public void Banner(string s, Color c) { banner.Text = s; banner.color = c; bannerT = 1.6f; }
        public void Hint(string s) { hint.Text = s; hintT = 9f; }
        public void RoomName(string s) { roomText.Text = s; roomT = 2.2f; }
        public void Hurt() { hurtT = 0.15f; }
        public void FlashAmmo() { ammoFlashT = 0.5f; }
        public void ObjectiveChanged() { objFlashT = 0.6f; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var g = Game.I;
            var pl = Player.I;
            var ms = Mission.I;
            bool playing = g.State == GameState.Playing;
            crosshair.gameObject.SetActive(playing && pl && !pl.Dead);

            if (pl)
            {
                hp.Set(pl.hp / pl.maxHp, dt);
                ar.Set(pl.armor / Mathf.Max(1, pl.armorCap), dt);
                hpText.Text = Mathf.CeilToInt(pl.hp) + (pl.armor > 0 ? "  +" + Mathf.CeilToInt(pl.armor) : "");
                bool low = pl.hp < pl.maxHp * 0.25f && !pl.Dead;
                hp.fill.color = low && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.5f ? UIKit.White : UIKit.Red;

                var w = pl.Def;
                weaponIcon.sprite = Art.Frame("weapon_icons", (int)w.id);
                weaponName.Text = w.name;
                int m = pl.mag[(int)w.id], r = pl.reserve[(int)w.id];
                ammo.Text = m + " / " + (r < 0 ? "INF" : r.ToString());
                bool lowAmmo = m <= w.mag / 4;
                ammo.color = ammoFlashT > 0 && Mathf.Repeat(Time.unscaledTime * 8, 1) < 0.5f ? UIKit.Red : lowAmmo ? UIKit.Red : UIKit.White;
                ammoFlashT -= dt;
                reload.bg.gameObject.SetActive(pl.Reloading); reload.fill.gameObject.SetActive(pl.Reloading);
                reloadLabel.gameObject.SetActive(pl.Reloading);
                if (pl.Reloading) reload.Set(pl.ReloadProgress, dt);
                grenades.Text = "GRANAT X" + g.run.grenades;
                if (ms)
                {
                    cardR.color = ms.redKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f);
                    cardB.color = ms.blueKey ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.5f);
                }

                // vignette: kena hit + denyut saat health rendah
                hurtT -= dt;
                float va = hurtT > 0 ? 0.45f : 0f;
                if (low) va = Mathf.Max(va, 0.18f + 0.12f * Mathf.Sin(Time.unscaledTime * 6f));
                vignette.color = new Color(0.9f, 0.1f, 0.1f, va);

                // crosshair
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, Controls.MousePos(), null, out var lp);
                crosshair.localPosition = new Vector3(Mathf.Round(lp.x), Mathf.Round(lp.y), 0);
                float sp = 1f + pl.SpreadDeg / 12f;
                crosshair.localScale = new Vector3(Mathf.Round(sp * 2) / 2f, Mathf.Round(sp * 2) / 2f, 1);
                crossImg.sprite = Art.Frame("crosshair", pl.SpreadDeg > 6 ? 1 : 0);
                crossReloadBg.gameObject.SetActive(pl.Reloading);
                crossReloadFill.gameObject.SetActive(pl.Reloading);
                crossReloadFill.rectTransform.sizeDelta = new Vector2(Mathf.Round(14 * pl.ReloadProgress), 2);

                // prompt peti
                var crate = pl.NearCrate;
                prompt.gameObject.SetActive(crate && playing);
                if (crate) prompt.rectTransform.localPosition = WorldToHud((Vector2)crate.transform.position + Vector2.up * 1.1f) + new Vector2(-30, 4);
            }

            if (ms)
            {
                objective.Text = ms.ObjectiveText;
                objFlashT -= dt;
                objective.color = objFlashT > 0 && Mathf.Repeat(Time.unscaledTime * 6f, 1f) < 0.5f ? UIKit.Amber : UIKit.White;
                UpdateArrow(ms.Target(), playing);
            }

            int cr = g.run.credits;
            if (shownCredits != cr)
            {
                creditAcc += dt * Mathf.Max(60, Mathf.Abs(cr - shownCredits) * 4);
                int step = Mathf.FloorToInt(creditAcc);
                creditAcc -= step;
                shownCredits = (int)Mathf.MoveTowards(shownCredits, cr, Mathf.Max(1, step));
            }
            credits.Text = "CREDITS " + shownCredits;
            kills.Text = "KILLS " + (ms ? ms.kills : 0);

            var bs = Boss.I;
            bool showBoss = bs && bs.Awake && !bs.IsDead;
            bossRoot.gameObject.SetActive(showBoss);
            if (showBoss) boss.Set(bs.hp / bs.MaxHP, dt);

            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                var (t, life) = toasts[i];
                life -= dt;
                if (life <= 0 || !t) { if (t) Destroy(t.gameObject); toasts.RemoveAt(i); continue; }
                toasts[i] = (t, life);
                int fromTop = toasts.Count - 1 - i;
                ((RectTransform)t.transform).anchoredPosition = new Vector2(10, -146 + fromTop * 10);
                var c = t.color; c.a = Mathf.Clamp01(life / 0.3f); t.color = c;
            }
            bannerT -= dt;
            banner.gameObject.SetActive(bannerT > 0);
            if (bannerT > 0) banner.rectTransform.localScale = Vector3.one * (bannerT > 1.45f ? 1.5f : 1f);
            hintT -= dt;
            hint.color = new Color(1, 1, 1, Mathf.Clamp01(hintT / 1f));
            roomT -= dt;
            roomText.color = new Color(UIKit.Grey.r, UIKit.Grey.g, UIKit.Grey.b, Mathf.Clamp01(roomT / 0.5f));
        }

        Vector2 WorldToHud(Vector2 world)
        {
            var cam = CameraRig.I.cam;
            var sp = cam.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, sp, null, out var lp);
            return lp;
        }

        void UpdateArrow(Vector2? target, bool playing)
        {
            if (!target.HasValue || !playing) { arrow.gameObject.SetActive(false); return; }
            var cam = CameraRig.I.cam;
            Vector3 vp = cam.WorldToViewportPoint(target.Value);
            bool inside = vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.05f && vp.y < 0.95f;
            arrow.gameObject.SetActive(!inside);
            if (inside) return;
            var size = rt.rect.size;
            Vector2 dir = new Vector2(vp.x - 0.5f, vp.y - 0.5f);
            dir = new Vector2(dir.x * size.x, dir.y * size.y);
            float halfW = size.x / 2f - 24f, halfH = size.y / 2f - 34f;
            float k = Mathf.Min(halfW / Mathf.Max(0.001f, Mathf.Abs(dir.x)), halfH / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            var p = dir * k;
            arrow.localPosition = new Vector3(Mathf.Round(p.x), Mathf.Round(p.y), 0);
            arrow.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            arrow.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f));
        }
    }
}
