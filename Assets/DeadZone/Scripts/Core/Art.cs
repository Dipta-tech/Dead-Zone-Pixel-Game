using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadZone
{
    // Memuat sprite dari Resources/Art. Setiap PNG adalah satu baris frame persegi
    // (sudah di-slice lewat .meta). Bila slice tidak terbaca, dipotong ulang di sini.
    public static class Art
    {
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>();
        static Material lit, unlit, flash, additive;

        public static Sprite[] Frames(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c;
            var all = Resources.LoadAll<Sprite>("Art/" + name);
            var tex = Resources.Load<Texture2D>("Art/" + name);
            int expected = tex ? Mathf.Max(1, tex.width / Mathf.Max(1, tex.height)) : 0;
            Sprite[] res;
            if (all != null && all.Length == expected && expected > 0)
                res = all.OrderBy(s => Index(s.name)).ToArray();
            else if (tex)
            {
                int s = tex.height;
                res = new Sprite[expected];
                for (int i = 0; i < expected; i++)
                {
                    res[i] = Sprite.Create(tex, new Rect(i * s, 0, s, s), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
                    res[i].name = name + "_" + i;
                }
            }
            else
            {
                Debug.LogError("[DeadZone] Sprite tidak ditemukan: " + name);
                res = new Sprite[0];
            }
            cache[name] = res;
            return res;
        }

        static int Index(string n)
        {
            int u = n.LastIndexOf('_');
            return u >= 0 && int.TryParse(n.Substring(u + 1), out var i) ? i : 0;
        }

        public static Sprite Frame(string name, int i)
        {
            var f = Frames(name);
            return f.Length == 0 ? null : f[Mathf.Clamp(i, 0, f.Length - 1)];
        }

        public static Sprite Single(string name)
        {
            if (cache.TryGetValue(name, out var c)) return c.Length > 0 ? c[0] : null;
            var s = Resources.Load<Sprite>("Art/" + name);
            if (!s)
            {
                var tex = Resources.Load<Texture2D>("Art/" + name);
                if (tex) s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, new Vector4(4, 4, 4, 4));
            }
            cache[name] = s ? new[] { s } : new Sprite[0];
            return s;
        }

        public static Material Lit
        {
            get
            {
                if (!lit)
                {
                    // Di build, default2DMaterial kosong dan Shader.Find tidak menemukan shader URP; material ini
                    // dibuat Editor (DeadZoneEditor.EnsureLitMaterial) di Resources agar ikut ter-build.
                    lit = Resources.Load<Material>("Materials/DZSpriteLit");
                    if (!lit) { var rp = GraphicsSettings.currentRenderPipeline; lit = rp ? rp.default2DMaterial : null; }
                    if (!lit) lit = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
                }
                return lit;
            }
        }

        public static Material Unlit => unlit ? unlit : (unlit = Mat("Shaders/DZSpriteUnlit", "DeadZone/SpriteUnlit"));
        public static Material Flash => flash ? flash : (flash = Mat("Shaders/DZSpriteFlash", "DeadZone/SpriteFlash"));
        public static Material Additive => additive ? additive : (additive = Mat("Shaders/DZSpriteAdditive", "DeadZone/SpriteAdditive"));

        static Material Mat(string res, string shaderName)
        {
            var sh = Resources.Load<Shader>(res);
            if (!sh) sh = Shader.Find(shaderName);
            if (!sh) { Debug.LogError("[DeadZone] Shader hilang: " + shaderName); return Lit; }
            return new Material(sh) { name = shaderName };
        }

        public static SpriteRenderer MakeSprite(string goName, Transform parent, Sprite s, int order, Material mat = null)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.sharedMaterial = mat ? mat : Lit;
            return sr;
        }
    }

    // Animator sprite sederhana (frame + fps). Lebih ringan daripada Animator untuk horde.
    public class SpriteAnim : MonoBehaviour
    {
        public SpriteRenderer target;
        public Sprite[] frames;
        public float fps = 8f;
        public bool loop = true;
        public float speed = 1f;
        public bool unscaled;
        public System.Action onDone;
        float t;
        int last = -1;
        public bool Done { get; private set; }

        public void Play(Sprite[] f, float framesPerSec, bool looping = true, bool restart = false)
        {
            if (f == frames && !restart && !Done) { fps = framesPerSec; loop = looping; return; }
            frames = f; fps = framesPerSec; loop = looping; t = 0; last = -1; Done = false;
            Apply(0);
        }

        public float Progress => frames == null || frames.Length == 0 ? 1f : Mathf.Clamp01(t * fps / frames.Length);

        void Update()
        {
            if (frames == null || frames.Length == 0 || Done) return;
            t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) * speed;
            int i = Mathf.FloorToInt(t * fps);
            if (i >= frames.Length)
            {
                if (loop) { t -= frames.Length / fps; i %= frames.Length; }
                else { i = frames.Length - 1; Done = true; Apply(i); var cb = onDone; onDone = null; cb?.Invoke(); return; }
            }
            Apply(i);
        }

        void Apply(int i)
        {
            if (i == last || !target || frames == null || frames.Length == 0) return;
            last = i;
            target.sprite = frames[Mathf.Clamp(i, 0, frames.Length - 1)];
        }
    }
}

namespace DeadZone
{
    // Light2D dibuat dari salinan Global Light 2D bawaan scene agar "Target Sorting Layers" sudah benar.
    public static class LightKit
    {
        static UnityEngine.Rendering.Universal.Light2D template;

        public static void Capture()
        {
            var all = Object.FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (all.Length > 0 && !template)
            {
                all[0].gameObject.SetActive(false); // cegah "more than one global light" saat disalin
                template = Object.Instantiate(all[0]);
                template.name = "Light2D Template";
                template.gameObject.SetActive(false);
                Object.DontDestroyOnLoad(template.gameObject);
            }
            foreach (var l in all) if (l != template) Object.Destroy(l.gameObject);
        }

        public static UnityEngine.Rendering.Universal.Light2D Make(string name, Transform parent, UnityEngine.Rendering.Universal.Light2D.LightType type)
        {
            UnityEngine.Rendering.Universal.Light2D l;
            GameObject go;
            if (template)
            {
                go = Object.Instantiate(template.gameObject, parent); // salinan masih nonaktif
                l = go.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
            }
            else
            {
                go = new GameObject();
                go.transform.SetParent(parent, false);
                l = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            }
            go.name = name;
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            var f = typeof(UnityEngine.Rendering.Universal.Light2D).GetField("m_ApplyToSortingLayers",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(l, SortingLayer.layers.Select(s => s.id).ToArray());
            l.lightType = type;
            l.color = Color.white;
            l.intensity = 1f;
            go.SetActive(true); // aktifkan setelah tipe diganti agar tidak ada global light ganda
            return l;
        }
    }
}
