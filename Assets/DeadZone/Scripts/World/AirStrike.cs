using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Bantuan udara camp militer: begitu hitung mundur "PERTAHANKAN CAMP" habis (Level.HoldCamp), dua helikopter serbu (GunshipModel)
    // melintas di atas camp dari barat lalu membantai gerombolan di jalan tol di luar pagar dengan rudal & senapan. Selama aksinya
    // (Show detik) kamera mundur memperlihatkan bagian luar camp; pemain tetap bisa bergerak & menembak tetapi kebal, karena
    // pandangannya sedang jauh. Setelah itu kamera kembali normal dan kedua helikopter terbang pergi ke timur.
    public class AirStrike : MonoBehaviour
    {
        public const float Lead = 2.4f, Show = 15f; // detik terbang mendekat sebelum adegan, lama adegan
        const float Zoom = 2.0f;
        public static bool On { get; private set; } // kamera sedang memperlihatkan serangan
        internal static void ResetStatics() { On = false; }

        class Ship { public RescueHeli h; public FlightPath path; public Vector2 aim, want; public float aimT; public float[] salvo; public int cue; }
        readonly List<Ship> ships = new List<Ship>();
        Level lv; Vector2 o; float t, cam; bool shown;
        public bool Finished => t >= Lead + Show;

        public static AirStrike Begin(Level lv)
        {
            var a = new GameObject("AirStrike").AddComponent<AirStrike>(); a.transform.SetParent(lv.transform, false); a.lv = lv; a.o = CampModel.O(lv);
            // (detik, u, v, ketinggian); utara & selatan jalan tol supaya baling-balingnya tidak pernah bersinggungan
            a.Add(new[] { 4.4f, 7.4f, 10.4f, 13.2f, 16f }, 0f, 8f, 23.5f, 9f, 2.4f, 38f, 23f, 7.6f, 4.2f, 49f, 21.5f, 5.8f, 7f, 53f, 20f, 4.9f, 9.5f, 62f, 22f, 5.1f, 12f, 69f, 20f, 5.2f, 14.5f, 60f, 22.5f, 5f,
                17.2f, 52f, 21.5f, 5.6f, 19f, 62f, 23.5f, 7.2f, 21.6f, 108f, 28f, 10f);
            a.Add(new[] { 5.6f, 8.8f, 11.8f, 14.6f, 16.8f }, 0f, 0f, 4.5f, 9.6f, 3.1f, 36f, 6f, 8f, 5.2f, 48f, 7f, 6.2f, 8f, 54f, 8f, 4.9f, 10.5f, 48f, 7.5f, 5.2f, 13f, 65f, 7f, 5f, 15.4f, 57f, 8.2f, 4.9f,
                17.4f, 50f, 7f, 5.8f, 19.4f, 60f, 6f, 7.4f, 22f, 108f, 4.5f, 10.5f);
            return a;
        }

        void Add(float[] salvo, params float[] q)
        {
            var s = new Ship { path = new FlightPath { keepStart = true, keepEnd = true }, salvo = salvo };
            for (int i = 0; i < q.Length; i += 4) s.path.Add(q[i], o + new Vector2(q[i + 1], q[i + 2]), q[i + 3]);
            s.aim = s.want = o + new Vector2(64f, 12f); s.h = RescueHeli.Create(transform, true); s.h.Zone = Outside;
            s.h.Fly(s.path.At(0f), s.path.At(0f).z, 0f, 0f, 0f); ships.Add(s);
        }

        // sasaran hanya di luar camp: dari depan karung pasir sampai ujung jalan tol
        bool Outside(Vector2 p) => p.x > o.x + CampModel.LineU + 2.6f && lv.massacre.Contains(p);

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            var pl = Player.I; t += dt; if (lv.HoldLeft > 0f) t = Mathf.Min(t, Lead); // menunggu hitung mundur selesai
            On = t >= Lead && !Finished && pl && !pl.Dead && lv.HoldLeft < 0f;
            if (On && !shown)
            {
                shown = true; Siege.AirSupport(); CameraRig.I?.Shake(0.12f, 0.6f);
                HUD.I?.Banner("BANTUAN UDARA TIBA!", UIKit.Green); AudioManager.I.Play("sfx_extraction_ready");
            }
            float fire = Mathf.Clamp01((t - Lead) / 1.2f) * (1f - Mathf.Clamp01((t - Lead - Show) / 1.2f)), end = 0f;
            foreach (var s in ships)
            {
                end = Mathf.Max(end, s.path.End); var p = s.path.At(t); Vector2 pos = p, v = (Vector2)s.path.At(t + 0.05f) - pos;
                s.aimT -= dt; if (s.aimT <= 0f) { s.aimT = 0.9f; s.want = Crowd(pos); }
                s.aim = Vector2.Lerp(s.aim, s.want, 1f - Mathf.Exp(-2.5f * dt));
                Vector2 to = s.aim - pos; float fly = v.sqrMagnitude > 1e-5f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg : 0f; // terbang lurus mengikuti laju; saat menyerang hidungnya ke gerombolan
                s.h.Fly(pos, p.z, Mathf.LerpAngle(fly, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 0.92f, fire)), dt, 0.62f * Mathf.Clamp01(t / 1.4f) * (1f - Mathf.Clamp01((t - s.path.End + 1.6f) / 1.6f)));
                s.h.weapons = shown && t < Lead + Show + 1.6f;
                if (shown && s.cue < s.salvo.Length && t >= s.salvo[s.cue]) { s.cue++; s.h.Salvo(6); }
            }

            // kamera: mundur & bergeser ke jalan tol di depan gerbang, sedapat mungkin pemain tetap di tepi layar
            cam = Mathf.MoveTowards(cam, On ? 1f : 0f, dt / 1.1f);
            if (cam > 0f && pl)
            {
                Vector2 p = pl.transform.position; float k = Mathf.SmoothStep(0f, 1f, cam);
                var at = o + new Vector2(Mathf.Clamp(p.x - o.x + 17f, 50f, 60f), Mathf.Lerp(14f, Mathf.Clamp(p.y - o.y, 6f, 22f), 0.2f));
                k *= 1f - Mathf.Clamp01(((at - p).magnitude - 44f) / 8f); // pemain sudah pergi jauh: kamera tetap bersamanya
                if (On) View.WantZoom = Mathf.Lerp(1f, Zoom, k); View.Bias = (at - p) * k;
            }
            if (t >= end) Destroy(gameObject);
        }

        // gerombolan terpadat di luar camp yang berada dalam jangkauan
        Vector2 Crowd(Vector2 from)
        {
            Vector2 best = o + new Vector2(66f, 12f); float bs = 0f;
            for (int i = 0; i < 10 && Enemy.Alive.Count > 0; i++)
            {
                var e = Enemy.Alive[Random.Range(0, Enemy.Alive.Count)]; if (!e || !e.Active || !Outside(e.Pos)) continue;
                float d = (e.Pos - from).magnitude; if (d < 5f || d > 24f) continue;
                float s = 0f; Vector2 ep = e.At; foreach (var z in Enemy.Alive) if (z && (z.At - ep).sqrMagnitude < 9f) s += 1f;
                if (s > bs) { bs = s; best = e.Pos; }
            }
            return best;
        }

        void OnDestroy() { On = false; }
    }
}
