using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Teropong malam (tombol N): penguat cahaya hijau. Cahaya sekitar dinaikkan sehingga jalan gelap terbaca tanpa senter,
    // lalu gambar dijadikan satu warna fosfor hijau dengan bintik sensor, bloom lembut, dan tepi lensa gelap.
    // K (0..1) dibaca senter (diredam supaya tidak silau) dan HUD.
    public class NightVision : MonoBehaviour
    {
        public static bool On { get; private set; }
        public static float K { get; private set; }
        internal static void ResetStatics() { On = false; K = 0f; }

        const float Ambient = 1.05f, Gain = 0.6f; // cahaya sekitar saat menyala (malam biasa 0,16) & penguatan gambar
        Volume volume;
        ColorAdjustments grade;
        float baseLight = -1f, surge, wrote = -1f;
        Color baseColor, wroteColor;

        void Awake()
        {
            On = false; K = 0f;
            var go = new GameObject("NightVisionFX"); go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 20f; volume.weight = 0f;
            var p = ScriptableObject.CreateInstance<VolumeProfile>();
            // semua kanal -> terang-gelap, lalu diwarnai hijau fosfor
            var mix = p.Add<ChannelMixer>();
            mix.redOutRedIn.Override(8f); mix.redOutGreenIn.Override(14f); mix.redOutBlueIn.Override(6f);
            mix.greenOutRedIn.Override(38f); mix.greenOutGreenIn.Override(62f); mix.greenOutBlueIn.Override(24f);
            mix.blueOutRedIn.Override(10f); mix.blueOutGreenIn.Override(18f); mix.blueOutBlueIn.Override(10f);
            grade = p.Add<ColorAdjustments>(); grade.postExposure.Override(Gain); grade.contrast.Override(20f);
            var bloom = p.Add<Bloom>(); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.8f); bloom.scatter.Override(0.72f); bloom.tint.Override(new Color(0.7f, 1f, 0.75f));
            var vg = p.Add<Vignette>(); vg.intensity.Override(0.5f); vg.smoothness.Override(0.42f); vg.color.Override(new Color(0f, 0.015f, 0f));
            var fg = p.Add<FilmGrain>(); fg.type.Override(FilmGrainLookup.Medium4); fg.intensity.Override(0.6f); fg.response.Override(0.35f);
            var ld = p.Add<LensDistortion>(); ld.intensity.Override(-0.12f); ld.scale.Override(1.03f);
            volume.sharedProfile = p;
        }

        public void Toggle()
        {
            On = !On;
            if (On) surge = 1f;
            AudioManager.I.Play(On ? "sfx_nv_on" : "sfx_nv_off", 0.75f, 0f);
            HUD.I?.Toast(On ? "NIGHT VISION NYALA" : "NIGHT VISION MATI", On ? new Color(0.5f, 1f, 0.5f) : UIKit.Grey);
        }
        public void TurnOff() { On = false; }

        void Update()
        {
            float dt = Time.deltaTime;
            K = Mathf.MoveTowards(K, On ? 1f : 0f, dt / (On ? 0.22f : 0.16f));
            surge = Mathf.MoveTowards(surge, 0f, dt * 1.8f); // tabung penguat cahaya menyala: silau sekejap lalu normal
            volume.weight = K;
            grade.postExposure.Override(Gain + surge * surge * 1.7f);
            var gl = Level.I ? Level.I.globalLight : null;
            if (!gl) return;
            // cahaya dasar diambil ulang setiap kali skrip lain mengubahnya (zona lantai rumah sakit: padam / menyala). Dulu hanya
            // diambil sekali di awal, sehingga gelap-terangnya lantai bergantung pada tempat misi dimulai (turun tangga ke lantai 3
            // tidak gelap, tapi setelah Retry di lantai 3 gelap gulita).
            if (baseLight < 0f || gl.intensity != wrote || gl.color != wroteColor) { baseLight = gl.intensity; baseColor = gl.color; }
            gl.intensity = Mathf.Lerp(baseLight, Ambient, K); gl.color = Color.Lerp(baseColor, Color.white, K * 0.8f);
            wrote = gl.intensity; wroteColor = gl.color;
        }

        void OnDestroy() { On = false; K = 0f; }
    }
}
