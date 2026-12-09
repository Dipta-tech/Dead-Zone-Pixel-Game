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

        public static void Setup(Camera cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data) data.renderPostProcessing = true;
            if (volume) return;

            var go = new GameObject("PostFX");
            Object.DontDestroyOnLoad(go);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;

            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = p.Add<Bloom>(true);
            bloom.threshold.Override(0.82f);
            bloom.intensity.Override(0.95f);
            bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.85f));

            var tm = p.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);

            var ca = p.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.15f);
            ca.contrast.Override(16f);
            ca.saturation.Override(-4f);

            var vg = p.Add<Vignette>(true);
            vg.intensity.Override(0.32f);
            vg.smoothness.Override(0.5f);
            vg.color.Override(new Color(0.02f, 0.01f, 0.03f));

            var fg = p.Add<FilmGrain>(true);
            fg.type.Override(FilmGrainLookup.Thin2);
            fg.intensity.Override(0.2f);
            fg.response.Override(0.85f);

            var cab = p.Add<ChromaticAberration>(true);
            cab.intensity.Override(0.07f);

            volume.sharedProfile = p;
        }

        internal static void ResetStatics() { volume = null; }
    }
}
