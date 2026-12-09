using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeadZone
{
    // Pembuat elemen UI kecil. Satuan = piksel resolusi referensi 320x180 (canvas diskalakan bilangan bulat).
    public static class UIKit
    {
        public static readonly Color Amber = new Color32(0xF2, 0xB1, 0x34, 255);
        public static readonly Color Red = new Color32(0xE0, 0x48, 0x48, 255);
        public static readonly Color Blue = new Color32(0x7F, 0xB2, 0xFF, 255);
        public static readonly Color Green = new Color32(0x78, 0xB0, 0x4A, 255);
        public static readonly Color Magenta = new Color32(0xB0, 0x30, 0x6E, 255);
        public static readonly Color White = new Color32(0xE8, 0xEE, 0xF5, 255);
        public static readonly Color Grey = new Color32(0x7A, 0x86, 0x99, 255);
        public static readonly Color Dark = new Color32(0x0D, 0x0F, 0x14, 255);

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Rect(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        // pos diukur dari kiri-atas frame (y ke bawah) supaya mudah dibaca seperti mockup.
        public static RectTransform TL(Transform parent, string name, float x, float y, float w, float h)
            => Rect(parent, name, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h), new Vector2(0, 1));

        public static PixelText Text(Transform parent, string s, float x, float y, float w, float h, Color c, int scale = 1, TextAnchor align = TextAnchor.UpperLeft, bool wrap = false)
        {
            var rt = TL(parent, "Text", x, y, w, h);
            var t = rt.gameObject.AddComponent<PixelText>();
            t.raycastTarget = false;
            t.scale = scale; t.align = align; t.wrap = wrap;
            t.color = c;
            t.Text = s;
            return t;
        }

        // Teks halus (font sistem, bukan piksel) + outline gelap agar terbaca di atas latar ramai.
        static Font smoothFont;
        public static Font SmoothFont
        {
            get
            {
                if (smoothFont) return smoothFont;
                foreach (var n in new[] { "LegacyRuntime.ttf", "Arial.ttf" })
                {
                    try { smoothFont = Resources.GetBuiltinResource<Font>(n); } catch { smoothFont = null; }
                    if (smoothFont) break;
                }
                if (!smoothFont) smoothFont = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial", "Helvetica" }, 16);
                return smoothFont;
            }
        }
        public static Text SmoothText(Transform parent, string s, float x, float y, float w, float h, Color c, int size, bool bold = false)
        {
            var rt = TL(parent, "SmoothText", x, y, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = SmoothFont; t.fontSize = size; t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.MiddleLeft;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = false; t.alignByGeometry = true;
            t.color = c; t.text = s;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f); o.effectDistance = new Vector2(0.34f, -0.34f);
            return t;
        }

        public static Image Img(Transform parent, Sprite s, float x, float y, float w, float h, Color? c = null, bool sliced = false)
        {
            var rt = TL(parent, "Image", x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = s;
            img.color = c ?? Color.white;
            img.raycastTarget = false;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
            return img;
        }

        public static Image Panel(Transform parent, float x, float y, float w, float h, Color? tint = null)
            => Img(parent, Art.Single("panel"), x, y, w, h, tint, true);

        public static Image Fill(Transform parent, float x, float y, float w, float h, Color c)
            => Img(parent, Art.Frame("pixel", 0), x, y, w, h, c);

        public static Button Button(Transform parent, string label, float x, float y, float w, float h, Action onClick, bool interactable = true, Color? labelColor = null)
        {
            var img = Img(parent, Art.Single("button"), x, y, w, h, null, true);
            img.raycastTarget = true;
            img.gameObject.name = "Button " + label;
            var b = img.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { highlightedSprite = Art.Single("button_hover"), selectedSprite = Art.Single("button"), pressedSprite = Art.Single("button_hover"), disabledSprite = Art.Single("button_disabled") };
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            b.interactable = interactable;
            var txt = Text(img.transform, label, 0, 0, w, h, interactable ? (labelColor ?? White) : Grey, 1, TextAnchor.MiddleCenter);
            var rt = (RectTransform)txt.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(0, -1); rt.offsetMax = new Vector2(0, -1);
            var hv = img.gameObject.AddComponent<UIHover>();
            hv.label = txt; hv.normal = txt.color; hv.button = b;
            b.onClick.AddListener(() => { AudioManager.I.Play("sfx_ui_click", 1f, 0f); onClick?.Invoke(); });
            return b;
        }

        public class Bar
        {
            public Image bg, trail, fill;
            public float width;
            float shown = 1f, trailV = 1f, trailHold;

            public void Set(float v, float dt)
            {
                v = Mathf.Clamp01(v);
                if (v < shown) trailHold = 0.3f;
                shown = v;
                trailHold -= dt;
                if (trailHold <= 0) trailV = Mathf.MoveTowards(trailV, v, dt * 1.5f);
                if (trailV < v) trailV = v;
                fill.rectTransform.sizeDelta = new Vector2(Mathf.Round(width * v), fill.rectTransform.sizeDelta.y);
                if (trail) trail.rectTransform.sizeDelta = new Vector2(Mathf.Round(width * trailV), trail.rectTransform.sizeDelta.y);
            }
        }

        public static Bar MakeBar(Transform parent, float x, float y, float w, float h, Color c, bool withTrail = true)
        {
            var b = new Bar { width = w };
            b.bg = Fill(parent, x - 1, y - 1, w + 2, h + 2, new Color(0.05f, 0.06f, 0.08f, 0.85f));
            if (withTrail) b.trail = Fill(parent, x, y, w, h, new Color(1, 1, 1, 0.85f));
            b.fill = Fill(parent, x, y, w, h, c);
            return b;
        }
    }

    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public PixelText label;
        public Color normal;
        public Button button;

        public void OnPointerEnter(PointerEventData e)
        {
            if (button && !button.interactable) return;
            AudioManager.I.Play("sfx_ui_hover", 1f, 0f);
            if (label) label.color = UIKit.Amber;
        }

        public void OnPointerExit(PointerEventData e) { if (label) label.color = normal; }
    }
}
