using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Kamera top-down: follow + look-ahead ke kursor (25%, maks. 2,5 unit), SmoothDamp 0,12 dtk,
    // screen shake, dibatasi batas peta (GDD 27.2).
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I;
        public Camera cam;
        public Transform target;
        public Rect bounds;
        Vector3 vel;
        Vector2 basePos;
        float shakeAmp, shakeDur, shakeT;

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
            var ppc = cam.GetComponent<PixelPerfectCamera>();
            if (!ppc) ppc = cam.gameObject.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = 16;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
            var rig = cam.GetComponent<CameraRig>();
            if (!rig) rig = cam.gameObject.AddComponent<CameraRig>();
            rig.cam = cam;
            I = rig;
            if (!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            return rig;
        }

        public void Snap(Vector2 p)
        {
            basePos = Clamp(p);
            vel = Vector3.zero;
            transform.position = new Vector3(basePos.x, basePos.y, -10);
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
            var w = cam.ScreenToWorldPoint(new Vector3(m.x, m.y, 10f));
            return w;
        }

        Vector2 Clamp(Vector2 p)
        {
            if (bounds.width <= 0) return p;
            float hh = cam.orthographicSize, hw = hh * cam.aspect;
            float x = bounds.width > hw * 2 ? Mathf.Clamp(p.x, bounds.xMin + hw, bounds.xMax - hw) : bounds.center.x;
            float y = bounds.height > hh * 2 ? Mathf.Clamp(p.y, bounds.yMin + hh, bounds.yMax - hh) : bounds.center.y;
            return new Vector2(x, y);
        }

        void LateUpdate()
        {
            if (!target) return;
            Vector2 tp = target.position;
            Vector2 look = Vector2.zero;
            if (Game.I && Game.I.State == GameState.Playing)
            {
                look = (MouseWorld() - tp) * 0.25f;
                look = Vector2.ClampMagnitude(look, 2.5f);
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
            transform.position = new Vector3(basePos.x + off.x, basePos.y + off.y, -10);
        }
    }
}
