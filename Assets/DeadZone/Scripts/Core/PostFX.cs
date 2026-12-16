using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Post-processing sinematik (URP Volume): bloom pada api/neon/lampu, tonemapping netral, kontras
    // sedikit naik, vignette, film grain halus dan sedikit chromatic aberration -> kesan "pre-rendered 3D".
    // UI (Canvas Screen Space Overlay) tidak terkena efek ini.
    public static class PostFX
    {
        static Volume volume;
        static Camera cam;
        static Bloom bloomC; static FilmGrain grainC; static ChromaticAberration caC; static ColorAdjustments adjC;
        static float baseScale = -1f, baseLight = -1f; static bool hooked;

        // Menerapkan pengaturan grafis dari menu Settings: FPS, VSync, resolusi 3D, anti-aliasing, kecerahan, bloom, efek film.
        public static void Apply()
        {
            QualitySettings.vSyncCount = Settings.VSync ? 1 : 0;
            Application.targetFrameRate = Settings.FpsOpt[Settings.FpsIndex];
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp)
            {
                if (baseScale < 0f) { baseScale = urp.renderScale; Application.quitting += () => { if (urp) urp.renderScale = baseScale; }; } // aset proyek kembali seperti semula
                urp.renderScale = Settings.ScaleOpt[Settings.ScaleIndex];
                LightScale(urp, Settings.LightOpt[Settings.LightIndex]);
            }
            var data = cam ? cam.GetUniversalAdditionalCameraData() : null;
            if (data)
            {
                int aa = Settings.AaIndex;
                data.antialiasing = aa == 0 ? AntialiasingMode.None : aa == 1 ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            if (bloomC) bloomC.active = Settings.Bloom;
            if (grainC) grainC.active = Settings.FilmFx;
            if (caC) caC.active = Settings.FilmFx;
            if (adjC) adjC.postExposure.Override(0.18f + (Settings.Brightness - 50) / 50f * 0.6f);
            FpsCounter.Ensure(Settings.ShowFps);
        }

        // Ketajaman cahaya & bayangan: URP hanya menyediakannya di aset Renderer2D, jadi nilainya diisi lewat refleksi.
        // Aset proyek dikembalikan saat permainan berhenti.
        static void LightScale(UniversalRenderPipelineAsset urp, float k)
        {
            var f = typeof(Renderer2DData).GetField("m_LightRenderTextureScale", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance); if (f == null) return;
            foreach (var d in urp.rendererDataList)
            {
                if (!(d is Renderer2DData r)) continue;
                if (baseLight < 0f) { baseLight = (float)f.GetValue(r); Application.quitting += () => { if (r) f.SetValue(r, baseLight); }; }
                f.SetValue(r, k);
            }
        }

        public static void Setup(Camera cam)
        {
            PostFX.cam = cam;
            if (!hooked) { hooked = true; Settings.OnChanged += Apply; }
            Build(cam);
            Apply();
        }

        static void Build(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable; // tanah & dinding yang dilihat miring tetap tajam
            if (data)
            {
                data.renderPostProcessing = true;
                // tepi model 3D (mobil, truk, heli, gedung) dihaluskan: tanpa ini garis miring tampak bergerigi seperti piksel
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            if (volume) return;

            var go = new GameObject("PostFX");
            Object.DontDestroyOnLoad(go);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = bloomC = p.Add<Bloom>(true);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.72f);
            bloom.highQualityFiltering.Override(true); // pendar lembut tanpa kotak-kotak
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));

            var tm = p.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);

            var ca = adjC = p.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.18f);
            ca.contrast.Override(20f);
            ca.saturation.Override(-6f);
            // gradasi film: bayangan sedikit biru-kehijauan, bagian terang hangat (api, lampu) -> kesan sinematik realistis
            var st = p.Add<SplitToning>(true);
            st.shadows.Override(new Color(0.36f, 0.47f, 0.52f));
            st.highlights.Override(new Color(0.62f, 0.52f, 0.40f));
            st.balance.Override(-12f);
            var smh = p.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.97f, 0.99f, 1.03f, -0.04f));   // bayangan lebih pekat
            smh.highlights.Override(new Vector4(1.02f, 1.0f, 0.97f, 0.03f));
            var wb = p.Add<WhiteBalance>(true);
            wb.temperature.Override(-4f);

            var vg = p.Add<Vignette>(true);
            vg.intensity.Override(0.32f);
            vg.smoothness.Override(0.5f);
            vg.color.Override(new Color(0.02f, 0.01f, 0.03f));

            var fg = grainC = p.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Thin2);
            fg.intensity.Override(0.12f); // butir halus saja: butir kasar terbaca seperti piksel
            fg.response.Override(0.85f);

            var cab = caC = p.Add<ChromaticAberration>(true);
            cab.intensity.Override(0.05f);

            volume.sharedProfile = p;
        }

        internal static void ResetStatics() { volume = null; cam = null; bloomC = null; grainC = null; caC = null; adjC = null; hooked = false; }
    }

    // penghitung FPS kecil di pojok kanan atas (Settings > LAINNYA > TAMPILKAN FPS)
    public class FpsCounter : MonoBehaviour
    {
        static FpsCounter inst;
        float acc, shown; int frames; GUIStyle st;
        public static void Ensure(bool on)
        {
            if (on && !inst) { var go = new GameObject("FpsCounter"); Object.DontDestroyOnLoad(go); inst = go.AddComponent<FpsCounter>(); }
            else if (!on && inst) { Object.Destroy(inst.gameObject); inst = null; }
        }
        void Update()
        {
            acc += Time.unscaledDeltaTime; frames++;
            if (acc >= 0.5f) { shown = frames / acc; acc = 0f; frames = 0; }
        }
        void OnGUI()
        {
            if (st == null) st = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(14, Screen.height / 45), fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperRight };
            var r = new Rect(Screen.width - 160, 8, 150, 40);
            st.normal.textColor = new Color(0, 0, 0, 0.8f); GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), Mathf.RoundToInt(shown) + " FPS", st);
            st.normal.textColor = shown >= 55f ? new Color(0.5f, 1f, 0.5f) : shown >= 30f ? new Color(1f, 0.85f, 0.35f) : new Color(1f, 0.4f, 0.4f);
            GUI.Label(r, Mathf.RoundToInt(shown) + " FPS", st);
        }
    }
}
