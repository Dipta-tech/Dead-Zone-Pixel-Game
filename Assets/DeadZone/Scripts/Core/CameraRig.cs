using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Mode tampilan. Tilted = kamera perspektif miring (gaya shooter isometrik): lantai menjauh ke atas
    // layar, karakter/zombie/boss/api "berdiri" menghadap kamera (Billboard) dan bayangannya di tanah.
    // Tombol V berganti 3D <-> 2D (tersimpan).
    public static class View
    {
        public static float TiltDeg = 34f;       // kemiringan kamera dari tegak lurus
        public const float BaseHeight3D = 13.5f;  // tinggi area tanah yang terlihat di tengah layar (unit)
        public static float Zoom = 1f, WantZoom = 1f; // >1 = kamera mundur (adegan helikopter); WantZoom diisi tiap frame
        public static Vector2 Bias;               // geseran pandangan, diisi tiap frame
        public static float ViewHeight3D => BaseHeight3D * Zoom;
        public static bool Tilted
        {
            get => PlayerPrefs.GetInt("dz_view3d", 1) == 1;
            set { PlayerPrefs.SetInt("dz_view3d", value ? 1 : 0); cached = value ? 1 : 0; }
        }
        static int cached = -1;
        public static bool On { get { if (cached < 0) cached = Tilted ? 1 : 0; return cached == 1 && Active; } }
        public static bool Active; // hanya saat ada level (menu tetap 2D)
        internal static void ResetStatics() { cached = -1; Active = false; Zoom = WantZoom = 1f; Bias = Vector2.zero; }
        public static Quaternion Upright => On ? Quaternion.Euler(-TiltDeg, 0, 0) : Quaternion.identity;
    }

    // Kamera top-down: follow + look-ahead ke kursor (25%, maks. 2,5 unit), SmoothDamp 0,12 dtk,
    // screen shake, dibatasi batas peta (GDD 27.2). Mode 3D: kamera perspektif miring View.TiltDeg.
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        internal static void ResetStatics() { I = null; }
        public Camera cam;
        public Transform target;
        public Transform ears; // titik dengar di tanah (tengah layar), dipakai AudioManager
        public Rect bounds;
        PixelPerfectCamera ppc;
        Vector3 vel;
        Vector2 basePos;
        float shakeAmp, shakeDur, shakeT;
        const float FOV = 32f;

        public Vector2 Focus => basePos; // titik tanah di tengah layar

        public static CameraRig Setup()
        {
            var cam = Camera.main;
            if (!cam)
            {
                var go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                cam = go.AddComponent<Camera>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color32(0x0D, 0x0F, 0x14, 255);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(0, 0, -10);
            cam.nearClipPlane = 0.3f; cam.farClipPlane = 200f;
            var ppc = cam.GetComponent<PixelPerfectCamera>();
            if (!ppc) ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            var rig = cam.GetComponent<CameraRig>();
            if (!rig) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.cam = cam;
            rig.ppc = ppc;
            var ears = new GameObject("CameraEars");
            DontDestroyOnLoad(ears);
            rig.ears = ears.transform;
            I = rig;
            if (!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            return rig;
        }

        public void Snap(Vector2 p)
        {
            basePos = Clamp(p);
            vel = Vector3.zero;
            Place(basePos);
        }

        public void Shake(float amp, float time)
        {
            if (!Settings.Shake) return;
            float cur = shakeT > 0 ? shakeAmp * (shakeT / Mathf.Max(0.001f, shakeDur)) : 0f;
            if (amp >= cur) { shakeAmp = amp; shakeDur = time; shakeT = time; }
        }

        public Vector2 MouseWorld()
        {
            var m = Controls.MousePos();
            if (cam.orthographic)
                return cam.ScreenToWorldPoint(new Vector3(m.x, m.y, 10f));
            // perspektif: titik potong sinar kursor dengan bidang tanah z = 0
            var r = cam.ScreenPointToRay(new Vector3(m.x, m.y, 0f));
            if (Mathf.Abs(r.direction.z) < 1e-4f) return basePos;
            float t = -r.origin.z / r.direction.z;
            return r.origin + r.direction * t;
        }

        float HalfH => View.On ? View.ViewHeight3D * 0.5f : cam.orthographicSize;

        Vector2 Clamp(Vector2 p)
        {
            if (bounds.width <= 0) return p;
            float hh = HalfH, hw = hh * cam.aspect;
            float x = bounds.width > hw * 2 ? Mathf.Clamp(p.x, bounds.xMin + hw, bounds.xMax - hw) : bounds.center.x;
            float y = bounds.height > hh * 2 ? Mathf.Clamp(p.y, bounds.yMin + hh * 0.8f, bounds.yMax - hh * 1.1f) : bounds.center.y;
            return new Vector2(x, y);
        }

        // Pasang kamera agar titik tanah 'focus' berada di tengah layar.
        void Place(Vector2 focus)
        {
            if (View.On)
            {
                if (ppc && ppc.enabled) ppc.enabled = false;
                cam.orthographic = false;
                cam.fieldOfView = FOV;
                var rot = Quaternion.Euler(-View.TiltDeg, 0, 0);
                float dist = View.ViewHeight3D * 0.5f / Mathf.Tan(FOV * 0.5f * Mathf.Deg2Rad);
                transform.rotation = rot;
                transform.position = (Vector3)focus - rot * Vector3.forward * dist;
            }
            else
            {
                if (ppc && !ppc.enabled) ppc.enabled = true;
                cam.orthographic = true;
                cam.orthographicSize = 5.625f;
                transform.rotation = Quaternion.identity;
                transform.position = new Vector3(focus.x, focus.y, -10);
            }
            if (ears) ears.position = new Vector3(focus.x, focus.y, 0);
        }

        static readonly int CotId = Shader.PropertyToID("_DZCot");
        void LateUpdate()
        {
            View.Active = target && Level.I;
            if (View.Active) ShadowKit.FixPerspective();
            Shader.SetGlobalFloat(CotId, View.On ? 1f / Mathf.Tan(View.TiltDeg * Mathf.Deg2Rad) : 0f);
            if (Controls.ToggleView && Game.I && Game.I.State == GameState.Playing)
            {
                View.Tilted = !View.Tilted;
                HUD.I?.Toast(View.Tilted ? "KAMERA 3D (TEKAN V UNTUK 2D)" : "KAMERA 2D (TEKAN V UNTUK 3D)", UIKit.Grey);
            }
            View.Zoom = target ? Mathf.Lerp(View.Zoom, View.WantZoom, 1f - Mathf.Exp(-1.6f * Time.deltaTime)) : 1f;
            Vector2 bias = View.Bias;
            if (Time.deltaTime > 0f) { View.WantZoom = 1f; View.Bias = Vector2.zero; }
            if (!target) { Place(basePos); return; }
            Vector2 tp = (Vector2)target.position + bias;
            Vector2 look = Vector2.zero;
            if (Game.I && Game.I.State == GameState.Playing)
            {
                look = (MouseWorld() - tp) * 0.25f;
                look = Vector2.ClampMagnitude(look, View.On ? 3f : 2.5f);
            }
            Vector3 cur = basePos;
            Vector3 desired = Clamp(tp + look);
            basePos = Vector3.SmoothDamp(cur, desired, ref vel, 0.12f, Mathf.Infinity, Time.unscaledDeltaTime);
            Vector2 off = Vector2.zero;
            if (shakeT > 0)
            {
                shakeT -= Time.unscaledDeltaTime;
                off = Random.insideUnitCircle * shakeAmp * Mathf.Clamp01(shakeT / Mathf.Max(0.001f, shakeDur));
            }
            Place(basePos + off);
            if (ears) ears.position = new Vector3(basePos.x, basePos.y, 0);
        }
    }
}
