using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Lampu dan pembentuk bayangan yang jangkauannya tidak menyentuh layar diistirahatkan. Yang terlihat tidak berubah:
    // batasnya sama dengan batas URP sendiri ditambah beberapa unit, jadi lampu sudah menyala sebelum cahayanya masuk layar.
    // Yang dinyalakan / dimatikan oleh kode lain (senter, lampu sorot, heli, kilatan) tidak didaftarkan.
    [DefaultExecutionOrder(-200)]
    public class FarCull : MonoBehaviour
    {
        const float Every = 0.2f, Margin = 5f;
        static readonly HashSet<string> Names = new HashSet<string> { "CampGlow", "CampfireGlow", "DoorLamp", "DoorSpill", "FenceGlow", "FireCore", "FireGlow", "FloodBeam", "GateLamp",
            "Headlight", "Headlights", "KeyLight", "NeonLight", "NpcGlow", "PadLight", "PostGlow", "ShopLight", "SignLight", "StreetLight", "Taillight", "TankGlow", "TentLamp", "TowerBeacon", "GateBeacon", "HospLight", "HospGlow" };
        static readonly List<Light2D> lights = new List<Light2D>(), casting = new List<Light2D>();
        static readonly List<ShadowCaster2D> casters = new List<ShadowCaster2D>();
        static readonly HashSet<Object> off = new HashSet<Object>(); // hanya yang dimatikan di sini yang boleh dinyalakan lagi di sini
        static readonly Plane[] planes = new Plane[6]; static readonly List<Vector4> lit = new List<Vector4>();
        static FarCull inst; float t; Vector2 last;

        internal static void ResetStatics() { lights.Clear(); casting.Clear(); casters.Clear(); off.Clear(); inst = null; }
        static void Ensure() { if (!inst && Application.isPlaying) { var go = new GameObject("FarCull"); DontDestroyOnLoad(go); inst = go.AddComponent<FarCull>(); } }
        public static void Add(Light2D l) { if (l.name != "Global Light") casting.Add(l); if (Names.Contains(l.name)) lights.Add(l); Ensure(); }
        public static void Add(ShadowCaster2D c) { casters.Add(c); Ensure(); }

        void Update()
        {
            bool play = Game.I && Game.I.State == GameState.Playing && Level.I && CameraRig.I && CameraRig.I.cam;
            if (!play) { if (off.Count > 0) Restore(); return; }
            var f = CameraRig.I.Focus; t -= Time.unscaledDeltaTime;
            if (t > 0f && (f - last).sqrMagnitude < 4f) return;
            t = Every; last = f;
            GeometryUtility.CalculateFrustumPlanes(CameraRig.I.cam, planes);
            for (int i = lights.Count - 1; i >= 0; i--)
            {
                var l = lights[i]; if (!l) { Drop(lights, i); continue; }
                Set(l, Touches(l.transform.position, l.pointLightOuterRadius));
            }
            // bayangan hanya dibuat oleh lampu berbayangan yang menyentuh layar
            lit.Clear();
            for (int i = casting.Count - 1; i >= 0; i--)
            {
                var l = casting[i]; if (!l) { Drop(casting, i); continue; }
                if (!l.shadowsEnabled) continue; Vector3 p = l.transform.position; float r = l.pointLightOuterRadius;
                if (Touches(p, r)) lit.Add(new Vector4(p.x, p.y, r, 0f));
            }
            for (int i = casters.Count - 1; i >= 0; i--)
            {
                var c = casters[i]; if (!c) { Drop(casters, i); continue; }
                Vector2 p = c.transform.position; float r = Radius(c); bool near = false;
                for (int k = 0; k < lit.Count && !near; k++) { float dx = p.x - lit[k].x, dy = p.y - lit[k].y, m = lit[k].z + r + Margin; near = dx * dx + dy * dy < m * m; }
                Set(c, near);
            }
        }

        static float Radius(ShadowCaster2D c)
        {
            if (c.TryGetComponent<Renderer>(out var rd)) return rd.bounds.extents.magnitude;
            var path = c.shapePath; float m = 0f; if (path != null) foreach (var v in path) m = Mathf.Max(m, v.sqrMagnitude);
            var s = c.transform.lossyScale; return Mathf.Sqrt(m) * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y));
        }
        static bool Touches(Vector3 p, float r)
        {
            for (int i = 0; i < 6; i++) if (planes[i].GetDistanceToPoint(p) < -(r + Margin)) return false;
            return true;
        }
        static void Set(Behaviour b, bool on)
        {
            if (on) { if (off.Remove(b)) b.enabled = true; }
            else if (b.enabled && off.Add(b)) b.enabled = false;
        }
        static void Restore() { foreach (var o in off) if (o) ((Behaviour)o).enabled = true; off.Clear(); }
        static void Drop<T>(List<T> l, int i) where T : Object { off.Remove(l[i]); l[i] = l[l.Count - 1]; l.RemoveAt(l.Count - 1); }
    }
}
