using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Bahan bersama layar menu: latar lukisan (Resources/Art/v4, dibuat Tools/art/make_menu.ps1), panel, tombol bergaya baru,
    // dan efek suasana (kabut, bara api, lampu sorot). Koordinat mengikuti UIKit: bingkai 320x180, y ke bawah.
    static class MenuKit
    {
        public static readonly Color Blood = new Color(0.47f, 0.18f, 0.14f), Gold = new Color(0.84f, 0.66f, 0.42f), Bone = new Color(0.86f, 0.82f, 0.76f), Ink = new Color(0.025f, 0.022f, 0.032f), Edge = new Color(0.62f, 0.50f, 0.46f, 0.45f), Soft = new Color(0.72f, 0.70f, 0.70f);
        static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>();
        internal static void ResetStatics() => made.Clear();

        public static Texture2D Tex(string name) => Resources.Load<Texture2D>("Art/v4/" + name);

        // ------------------------------------------------------------ tekstur kecil dari kode
        static Texture2D Make(string key, int w, int h, TextureWrapMode wrap, Func<float, float, float> alpha)
        {
            if (made.TryGetValue(key, out var t) && t) return t;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[x + y * w] = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha((x + 0.5f) / w, (y + 0.5f) / h)));
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Menu " + key, filterMode = FilterMode.Bilinear, wrapMode = wrap };
            t.SetPixels32(px); t.Apply(false, true);
            return made[key] = t;
        }

        public static Texture2D FadeRight => Make("fadeX", 64, 1, TextureWrapMode.Clamp, (x, y) => Mathf.Pow(1f - x, 1.4f));
        public static Texture2D FadeUp => Make("fadeY", 1, 64, TextureWrapMode.Clamp, (x, y) => Mathf.Pow(1f - y, 1.3f)); // pekat di bawah
        public static Texture2D Edges => Make("edges", 96, 54, TextureWrapMode.Clamp, (x, y) => { float a = x * 2f - 1f, b = y * 2f - 1f; return Mathf.Pow(Mathf.Clamp01((a * a + b * b) * 0.62f), 1.6f); });
        public static Texture2D Beam => Make("beam", 128, 48, TextureWrapMode.Clamp, (x, y) => { float half = 0.03f + 0.47f * x, d = Mathf.Abs(y - 0.5f) / half; return Mathf.Clamp01(1f - d * d) * Mathf.Pow(1f - x, 1.3f); });
        // kabut yang bisa diulang ke samping: gelombang sinus bertumpuk yang digeser derau
        public static Texture2D Mist => Make("mist", 256, 64, TextureWrapMode.Repeat, (x, y) =>
        {
            float a = x * Mathf.PI * 2f, n = 0f, k = 0.5f;
            for (int i = 1; i <= 5; i++) { n += k * Mathf.PerlinNoise(Mathf.Cos(a) * 0.9f * i + 7.3f * i, Mathf.Sin(a) * 0.9f * i + y * 2.2f * i + 3.1f); k *= 0.62f; }
            return Mathf.Clamp01((n - 0.42f) * 2f) * Mathf.Sin(y * Mathf.PI);
        });

        // ------------------------------------------------------------ elemen
        public static RawImage Raw(Transform p, Texture t, float x, float y, float w, float h, Color c)
        {
            var r = UIKit.TL(p, "Raw", x, y, w, h).gameObject.AddComponent<RawImage>();
            r.texture = t; r.color = c; r.raycastTarget = false;
            return r;
        }

        public static RawImage Cover(Transform screen, Texture t, Color c) // memenuhi layar
        {
            var r = UIKit.Stretch(screen, "Cover").gameObject.AddComponent<RawImage>();
            r.texture = t; r.color = c; r.raycastTarget = false;
            return r;
        }

        // latar lukisan 16:9 memenuhi layar; drift = bergerak pelan supaya tidak diam
        public static RawImage Backdrop(Transform screen, string name, Color tint, bool drift)
        {
            UIKit.Stretch(screen, "Black").gameObject.AddComponent<Image>().color = Color.black;
            var r = Cover(screen, Tex(name), tint);
            var fit = r.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = 16f / 9f;
            if (drift) r.gameObject.AddComponent<MenuDrift>();
            return r;
        }

        // gambar dipotong supaya memenuhi kotak tanpa gepeng
        public static RawImage Photo(Transform p, Texture t, float x, float y, float w, float h, Color c)
        {
            var r = Raw(p, t, x, y, w, h, c);
            if (!t) { r.color = new Color(0.08f, 0.08f, 0.1f, 1f); return r; }
            float have = (float)t.width / t.height, want = w / h;
            r.uvRect = have > want ? new Rect((1f - want / have) * 0.5f, 0, want / have, 1) : new Rect(0, (1f - have / want) * 0.5f, 1, have / want);
            return r;
        }

        public static PixelText Txt(Transform p, string s, float x, float y, float w, float h, Color c, float k = 1f, TextAnchor al = TextAnchor.UpperLeft, bool wrap = false)
        {
            var t = UIKit.Text(p, s, x, y, w / k, h / k, c, 1, al, wrap);
            t.rectTransform.localScale = new Vector3(k, k, 1f);
            return t;
        }

        public static void Border(Transform p, float x, float y, float w, float h, Color c, float s = 0.5f)
        {
            UIKit.Fill(p, x, y, w, s, c); UIKit.Fill(p, x, y + h - s, w, s, c); UIKit.Fill(p, x, y + s, s, h - 2 * s, c); UIKit.Fill(p, x + w - s, y + s, s, h - 2 * s, c);
        }

        // panel gelap bergaris tipis dengan siku merah di sudut
        public static void Panel(Transform p, float x, float y, float w, float h, float alpha = 0.82f, string title = null)
        {
            UIKit.Fill(p, x, y, w, h, new Color(Ink.r, Ink.g, Ink.b, alpha));
            Raw(p, FadeUp, x, y, w, h, new Color(0.28f, 0.12f, 0.09f, 0.14f));
            Border(p, x, y, w, h, Edge);
            foreach (bool r in new[] { false, true })
                foreach (bool b in new[] { false, true })
                {
                    UIKit.Fill(p, r ? x + w - 8 : x, b ? y + h - 1 : y, 8, 1, Blood);
                    UIKit.Fill(p, r ? x + w - 1 : x, b ? y + h - 8 : y, 1, 8, Blood);
                }
            if (title == null) return;
            Raw(p, FadeRight, x + 1, y + 1, w - 2, 9, new Color(Blood.r, Blood.g, Blood.b, 0.75f));
            Txt(p, title, x + 5, y + 2.8f, w - 10, 7, Bone, 0.75f);
        }

        // judul layar: garis merah, tulisan besar, keterangan kecil
        public static void Title(Transform p, string title, string sub)
        {
            UIKit.Fill(p, 8, 8, 2f, 12, Blood);
            Txt(p, title, 14, 8.5f, 220, 16, Bone, 1.6f);
            float w = PixelText.Measure(title) * 1.6f;
            if (!string.IsNullOrEmpty(sub)) Txt(p, sub, 20 + w, 13.5f, 200, 8, Soft, 0.75f);
            Raw(p, FadeRight, 8, 24.5f, 304, 0.5f, new Color(1f, 0.8f, 0.75f, 0.6f));
        }

        public static void Pips(Transform p, float x, float y, int n, int max, Color on, float s = 3f)
        {
            for (int i = 0; i < max; i++) UIKit.Fill(p, x + i * (s + 1f), y, s, s, i < n ? on : new Color(1f, 1f, 1f, 0.13f));
        }

        // tombol: garis merah di kiri melebar dan latar menyala saat disorot. primary = tombol utama layar.
        public static Button Btn(Transform p, string label, float x, float y, float w, float h, Action act, bool primary = false, bool on = true, bool center = true, float k = 1f)
        {
            var rt = UIKit.TL(p, "Button " + label, x, y, w, h);
            var hit = rt.gameObject.AddComponent<Image>();
            hit.sprite = Art.Frame("pixel", 0); hit.color = new Color(Ink.r, Ink.g, Ink.b, center ? 0.8f : 0.35f);
            var b = rt.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None; b.interactable = on;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var m = rt.gameObject.AddComponent<MenuEntry>();
            m.glow = Raw(rt, FadeRight, 0, 0, w, h, Blood);
            if (center) Border(rt, 0, 0, w, h, primary ? new Color(0.66f, 0.42f, 0.34f, 0.8f) : Edge);
            m.bar = UIKit.Fill(rt, 0, 0, 2, h, on ? Blood : new Color(0.3f, 0.3f, 0.33f)).rectTransform;
            m.label = Txt(rt, label, center ? 0 : 8, 0, center ? w : w - 8, h, !on ? UIKit.Grey : primary ? Gold : Bone, k, center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            m.button = b; m.primary = primary; m.normal = m.label.color; m.slide = center ? 0f : 4f; m.x0 = m.label.rectTransform.anchoredPosition.x;
            m.Apply(0f);
            b.onClick.AddListener(() => { AudioManager.I.Play("sfx_ui_click", 1f, 0f); act?.Invoke(); });
            return b;
        }
    }

    // sorotan tombol menu (waktu unscaled: timeScale menu 0)
    class MenuEntry : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Button button; public PixelText label; public RawImage glow; public RectTransform bar;
        public Color normal; public bool primary; public float slide, x0;
        bool over; float k;

        public void OnPointerEnter(PointerEventData e) { if (!button.interactable) return; over = true; AudioManager.I.Play("sfx_ui_hover", 1f, 0f); }
        public void OnPointerExit(PointerEventData e) => over = false;
        void Update() { k = Mathf.MoveTowards(k, over ? 1f : 0f, Time.unscaledDeltaTime * 7f); Apply(k); }

        public void Apply(float v)
        {
            float s = Mathf.SmoothStep(0f, 1f, v), idle = !button.interactable ? 0f : primary ? 0.55f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f) : 0.12f;
            glow.color = new Color(MenuKit.Blood.r, MenuKit.Blood.g, MenuKit.Blood.b, Mathf.Lerp(idle, 0.95f, s));
            bar.sizeDelta = new Vector2(Mathf.Lerp(2f, 4f, s), bar.sizeDelta.y);
            label.color = Color.Lerp(normal, Color.white, s);
            label.rectTransform.anchoredPosition = new Vector2(x0 + slide * s, label.rectTransform.anchoredPosition.y);
        }
    }

    // latar membesar dan bergeser sangat pelan
    class MenuDrift : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime;
            transform.localScale = Vector3.one * (1.06f + 0.03f * Mathf.Sin(t * 0.11f));
            ((RectTransform)transform).anchoredPosition = new Vector2(Mathf.Sin(t * 0.07f) * 4f, Mathf.Cos(t * 0.09f) * 2f);
        }
    }

    // muncul halus: memudar masuk + turun/mengecil ke tempatnya, dengan jeda
    class MenuIntro : MonoBehaviour
    {
        public float delay, time = 0.5f, scale = 1f; public Vector2 from;
        CanvasGroup g; Vector2 home; float t;

        public static T On<T>(T c, float delay, Vector2 from, float scale = 1f, float time = 0.5f) where T : Component
        {
            var m = c.gameObject.AddComponent<MenuIntro>();
            m.delay = delay; m.from = from; m.scale = scale; m.time = time; m.Set(0f);
            return c;
        }

        void Set(float k)
        {
            if (!g) { g = gameObject.AddComponent<CanvasGroup>(); home = ((RectTransform)transform).anchoredPosition; }
            float e = 1f - Mathf.Pow(1f - k, 3f);
            var rt = (RectTransform)transform; float z = Mathf.Lerp(scale, 1f, e);
            g.alpha = k; rt.localScale = Vector3.one * z;
            rt.anchoredPosition = home + from * (1f - e) + Vector2.Scale(rt.rect.size, rt.pivot - new Vector2(0.5f, 0.5f)) * (z - 1f); // membesar dari tengah, bukan dari sudut
        }

        void Update()
        {
            t += Mathf.Min(Time.unscaledDeltaTime, 0.05f); if (t < delay) return;
            float k = Mathf.Clamp01((t - delay) / time); Set(k);
            if (k >= 1f) enabled = false;
        }
    }

    // Suasana: kabut berjalan di dua lapis, bara api naik, dan (lobby) lampu sorot menara yang menyapu.
    class MenuFx : MonoBehaviour
    {
        struct Spark { public RectTransform rt; public Image im; public float x, y, v, phase, life, age; }
        Spark[] sparks; RawImage fogA, fogB; RectTransform[] beams; Color ember; float t;

        public static MenuFx Add(RectTransform screen, int embers, Color ember, float fog, Color fogTint)
        {
            var f = UIKit.Stretch(screen, "Ambience").gameObject.AddComponent<MenuFx>();
            f.ember = ember;
            if (fog > 0f)
            {
                fogTint.a = fog; f.fogA = f.Fog(0.18f, 0.56f, fogTint);
                fogTint.a = fog * 0.8f; f.fogB = f.Fog(-0.04f, 0.36f, fogTint);
            }
            f.sparks = new Spark[embers];
            for (int i = 0; i < embers; i++)
            {
                var im = UIKit.Img(f.transform, Art.SoftGlow, 0, 0, 1, 1, ember);
                im.rectTransform.anchorMin = im.rectTransform.anchorMax = Vector2.zero; im.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                f.sparks[i] = new Spark { im = im, rt = im.rectTransform, age = 99f, phase = Random.value * 9f, life = Random.Range(0f, 5f) };
                f.Reset(ref f.sparks[i], true);
            }
            return f;
        }

        RawImage Fog(float y0, float y1, Color c)
        {
            var r = MenuKit.Cover(transform, MenuKit.Mist, c);
            r.rectTransform.anchorMin = new Vector2(0, y0); r.rectTransform.anchorMax = new Vector2(1, y1); r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero;
            return r;
        }

        // lampu sorot ditaruh di latar supaya pas dengan menaranya pada semua rasio layar
        public void Beams(RectTransform backdrop, params Vector2[] at)
        {
            beams = new RectTransform[at.Length];
            for (int i = 0; i < at.Length; i++)
            {
                var r = MenuKit.Raw(backdrop, MenuKit.Beam, 0, 0, 190, 58, new Color(1f, 0.93f, 0.78f, 0.20f)).rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(at[i].x / 320f, 1f - at[i].y / 180f); r.pivot = new Vector2(0f, 0.5f); r.anchoredPosition = Vector2.zero;
                beams[i] = r;
            }
        }

        void Reset(ref Spark s, bool spread)
        {
            var z = ((RectTransform)transform).rect.size; if (z.x < 10f) z = new Vector2(320, 180);
            s.x = Random.Range(0f, z.x); s.y = spread ? Random.Range(0f, z.y * 0.8f) : Random.Range(-6f, z.y * 0.45f); s.v = Random.Range(7f, 20f); s.life = Random.Range(2.5f, 6f); s.age = spread ? Random.Range(0f, 2f) : 0f;
            s.rt.sizeDelta = Vector2.one * Random.Range(1.4f, 3.6f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); t += dt;
            if (fogA) { fogA.uvRect = new Rect(t * 0.012f, 0, 1.3f, 1); fogB.uvRect = new Rect(0.4f - t * 0.02f, 0, 0.9f, 1); }
            for (int i = 0; i < sparks.Length; i++)
            {
                ref var s = ref sparks[i]; s.age += dt; if (s.age > s.life) Reset(ref s, false);
                s.y += s.v * dt; s.x += Mathf.Sin(t * 1.3f + s.phase) * 7f * dt + 3f * dt;
                s.rt.anchoredPosition = new Vector2(s.x, s.y);
                var c = ember; c.a *= Mathf.Sin(Mathf.Clamp01(s.age / s.life) * Mathf.PI) * (0.65f + 0.35f * Mathf.Sin(t * 11f + s.phase * 5f)); s.im.color = c;
            }
            if (beams != null) for (int i = 0; i < beams.Length; i++) beams[i].localRotation = Quaternion.Euler(0, 0, (i % 2 == 0 ? 205f : 150f) + Mathf.Sin(t * (0.23f + i * 0.07f) + i * 2f) * 34f);
        }
    }
}
