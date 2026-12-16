using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Gulungan kawat berduri besar di garis terluar pos militer. Bentuknya dua gulungan setinggi dada lebih dengan silet panjang;
    // zombie yang menabraknya tersangkut, meronta sambil tersayat, lalu mati terkulai di kawat atau merobek diri dan lepas.
    public static partial class CampModel
    {
        internal const float RazorLen = 3.9f, RazorW = 1.1f; // panjang & tebal penghalang satu ruas

        // -y = sisi luar (arah zombie)
        static Mesh Razor(int seed) => Get("RazorBig" + seed, b =>
        {
            BigCoil(b, -0.34f, 0.80f, 0.78f, 0.33f, seed); BigCoil(b, 0.72f, 0.60f, 0.58f, 0.30f, seed + 31);
            Color post = G(70, 62, 54, 0.6f), wire = G(150, 156, 164, 0.15f); float h = RazorLen * 0.5f; var rnd = new System.Random(seed * 7 + 3); float R(float a, float c) => a + (c - a) * (float)rnd.NextDouble();
            for (int i = 0; i < 3; i++)
            {   // pasak baja berulir menahan gulungan
                float x = (i - 1) * (h - 0.18f); Tube(b, P(x, 0.22f, 0f), P(x + R(-0.06f, 0.06f), 0.22f, 1.72f), 0.032f, post, 7);
                for (int k = 0; k < 3; k++) Tube(b, P(x, 0.22f, 0.5f + k * 0.5f), P(x, 0.12f, 0.55f + k * 0.5f), 0.018f, post, 5);
            }
            foreach (float q in new[] { 0.52f, 1.05f, 1.58f })
                for (int i = 0; i < 8; i++)
                {   // kawat lurus penegang, melendut di antara pasak
                    float a = -h + i * h / 4f, e = a + h / 4f; float Sag(float x) => 0.05f * Mathf.Abs(Mathf.Sin(x / (h - 0.18f) * Mathf.PI));
                    StreetModel.Strand(b, P(a, 0.2f, q - Sag(a)), P(e, 0.2f, q - Sag(e)), 0.013f, wire);
                }
            for (int i = 0; i < 6; i++)
            {   // sobekan baju & daging dari korban sebelumnya
                float a = R(0f, 6.28f), x = R(-h, h), y = -0.34f + Mathf.Cos(a) * 0.8f, z = 0.78f + Mathf.Sin(a) * 0.78f, w = R(0.05f, 0.11f), l = R(0.14f, 0.34f); var c = i % 3 == 0 ? G(84, 18, 14) : i % 3 == 1 ? G(58, 60, 46) : G(70, 64, 60);
                if (z - l < 0.04f) l = Mathf.Max(0.05f, z - 0.04f); var n = Vector3.down; int f = b.v.Count;
                b.Add(P(x - w, y, z), n, c); b.Add(P(x + w, y, z), n, c); b.Add(P(x + w * 0.5f, y - 0.03f, z - l), n, c); b.Add(P(x - w * 0.8f, y - 0.02f, z - l * 0.8f), n, c); b.Tri(f, f + 1, f + 2); b.Tri(f, f + 2, f + 3);
            }
        });

        // satu gulungan besar: pita baja tebal dengan silet kembar di tiap ruas, sebagian berkarat & berlumur darah
        static void BigCoil(MB b, float y, float h, float r, float pitch, int seed)
        {
            const int N = 20; int n = Mathf.RoundToInt(RazorLen / pitch) * N; var rnd = new System.Random(seed); float wob = 0f, lean = 0f; Vector3 prev = default;
            Color steel = G(196, 203, 212, 0.05f), rust = G(120, 74, 46, 0.5f), blood = G(104, 14, 12, 0.35f);
            for (int i = 0; i <= n; i++)
            {
                if (i % N == 0) { wob = (float)rnd.NextDouble() * 0.12f - 0.06f; lean = (float)rnd.NextDouble() * 0.10f - 0.05f; }
                float a = i * Mathf.PI * 2f / N, rr = r * (1f + wob * Mathf.Sin(a * 0.5f)), s = Mathf.Sin(a * 0.5f);
                var p = P(Mathf.Lerp(-RazorLen * 0.5f, RazorLen * 0.5f, i / (float)n) + Mathf.Sin(a) * pitch * 0.45f + lean * s * s, y + Mathf.Cos(a) * rr, Mathf.Max(0.03f, h + Mathf.Sin(a) * rr));
                if (i > 0)
                {
                    float k = Mathf.PerlinNoise(p.x * 1.3f + seed, a * 0.5f + seed * 0.7f); var c = k > 0.66f ? blood : k < 0.30f ? rust : steel;
                    StreetModel.Strand(b, prev, p, 0.021f, c);
                    var al = (p - prev).normalized; var rad = new Vector3(0f, Mathf.Cos(a), -Mathf.Sin(a)); var sd = Vector3.Cross(al, rad).normalized; var mid = (p + prev) * 0.5f;
                    StreetModel.Barb(b, mid, al, (rad + sd * 0.35f).normalized, 0.105f, 0.030f, c); if (i % 2 == 0) StreetModel.Barb(b, p, al, sd, 0.085f, 0.026f, c);
                }
                prev = p;
            }
        }
    }

    public class RazorWire : MonoBehaviour
    {
        const int Grip = 4, Keep = 5; // zombie hidup yang bisa dijerat bersamaan, mayat yang dibiarkan terkulai di ruas ini
        int held, hung; bool crushed; float scanT, shake, sndT, k = 1f, tilt;

        void Start() { scanT = Random.value * 0.1f; }

        // garis depan jebol: gulungan terinjak sedikit penyok tapi tetap berdiri. Zombie kini menerobos lewat kawat (dan tersangkut);
        // pemain tetap tidak bisa menembusnya
        public void Crush()
        {
            if (crushed) return; crushed = true; tilt = Random.Range(-5f, 5f); shake = 1f;
            foreach (var c in GetComponents<Collider2D>()) c.excludeLayers = 1 << Layers.Enemy;
        }
        public bool Crushed => crushed;

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f || Game.I == null || Game.I.State != GameState.Playing) return;
            scanT -= dt; sndT -= dt; if (scanT <= 0f) { scanT = 0.09f; Scan(); }
            if (crushed && k > 0f) k = Mathf.MoveTowards(k, 0f, dt / 0.5f);
            if (shake <= 0f && (k <= 0f || k >= 1f)) return;
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.6f); float q = Mathf.SmoothStep(0f, 1f, 1f - k), s = shake * shake, t = Time.time;
            // hanya gambarnya (model & bayangan) yang bergoyang; penghalangnya diam supaya fisika tidak dihitung ulang tiap frame
            var p = new Vector3(Mathf.Sin(t * 39f) * 0.02f * s, 0.25f * q + Mathf.Sin(t * 47f) * 0.035f * s, 0f); var r = Quaternion.Euler(Mathf.Sin(t * 33f) * 2.2f * s, Mathf.Sin(t * 41f) * 1.4f * s, tilt * q);
            for (int i = 0; i < transform.childCount; i++) { var c = transform.GetChild(i); c.localPosition = p; c.localRotation = r; c.localScale = new Vector3(1f, 1f + 0.10f * q, 1f - 0.14f * q); }
        }

        void Scan()
        {
            var all = Enemy.Alive; Vector2 me = transform.position;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var e = all[i]; if (!e || !e.Active) continue; Vector2 d = e.At - me; if (d.sqrMagnitude > 7f) continue;
                var q = transform.InverseTransformPoint(e.Pos); if (Mathf.Abs(q.x) > CampModel.RazorLen * 0.5f + 0.1f || q.y < -1.15f || q.y > 1.0f) continue;
                if (e.def.id == "tank") { if (crushed || Mathf.Abs(q.y) < 1.05f) { shake = Mathf.Max(shake, 0.7f); if (Random.value < 0.12f) { FX.I.BloodHit(e.Pos, Random.insideUnitCircle.normalized); Sound(0.35f); } } continue; } // raksasa menerobos tanpa tersangkut
                if (!e.CanSnag) continue;
                if (held >= Grip) { e.SkipWire(0.6f); continue; }
                if (!e.WireBound && Random.value > 0.5f) { e.SkipWire(4f); continue; }
                held++; e.Snag(this, transform.TransformPoint(new Vector3(Mathf.Clamp(q.x, -1.7f, 1.7f), Random.Range(-0.70f, -0.15f), 0f))); Rattle(1f); Sound(0.7f);
            }
        }

        public void Rattle(float a) { shake = Mathf.Max(shake, a); }
        void Sound(float v) { if (sndT > 0f) return; sndT = 0.25f; AudioManager.I?.Play("sfx_gate_slide", v * 0.35f, 0.2f, transform.position, 1.9f); }
        public void Cut(Vector2 p) { Rattle(0.75f); Sound(0.45f); FX.I?.BloodHit(p + Random.insideUnitCircle * 0.25f, Random.insideUnitCircle.normalized); }
        // satu korban selesai; true = mayatnya tetap terkulai di kawat
        public bool Let(bool dead) { held = Mathf.Max(0, held - 1); Rattle(1f); if (!dead || hung >= Keep) return false; hung++; return true; }
        // titik di luar kawat, di sisi jalan tol (kawat yang belum jebol padat: yang lepas jatuh ke belakang)
        public Vector2 Front(Vector2 p) { var q = transform.InverseTransformPoint(p); return transform.TransformPoint(new Vector3(q.x, -1.45f, 0f)); }
    }

    // zombie yang tersangkut di kawat berduri
    public partial class Enemy
    {
        RazorWire wire; Vector2 wireAt, wireFace; float wireLeft, wireTick, wireT; bool draped; // draped = mati terkulai di kawat
        internal bool WireBound => plan == Plan.Rush && rushGap >= 4;
        internal bool CanSnag => state == S.Chase && !wire && !scripted && !lureCop && Time.time >= wireT;
        internal void SkipWire(float t) { wireT = Time.time + t; }
        void WireReset() { wire = null; draped = false; wireT = 0f; col.isTrigger = false; }

        internal void Snag(RazorWire w, Vector2 at)
        {
            wire = w; wireAt = at; wireLeft = Random.Range(3.5f, 8f); wireTick = 0.12f; knockVel = Vector2.zero; col.isTrigger = true;
            var d = rb.linearVelocity; wireFace = d.sqrMagnitude > 0.05f ? d.normalized : faceDir; if (wireFace.x > -0.3f) wireFace = new Vector2(-1f, wireFace.y * 0.5f).normalized; faceDir = wireFace;
            AudioManager.I?.Play(def.id == "runner" ? "sfx_runner_screech" : def.id == "crawler" ? "sfx_crawler_hiss" : "sfx_walker_groan", 0.6f, 0.12f, at);
        }

        // meronta: tiap gerakan menyayat badannya sendiri
        void WireStep(float dt)
        {
            wireLeft -= dt; wireTick -= dt; faceDir = wireFace;
            if (wireTick <= 0f)
            {
                wireTick = Random.Range(0.28f, 0.6f); Vector2 p = rb.position; wire.Cut(p); Hit3D(); hp -= def.hp * Random.Range(0.05f, 0.11f);
                if (Random.value < 0.5f) FX.I.BloodSplat(p + Random.insideUnitCircle * 0.4f, false, 0.35f);
                if (Random.value < 0.3f) AudioManager.I.Play("sfx_hit_flesh", 0.35f, 0.15f, p);
                if (hp <= 0f) { byAlly = true; Die(wireFace); return; }
            }
            if (wireLeft > 0f) return;
            var w = wire; WireFree(false); wireT = Time.time + 5f; if (plan == Plan.Rush) plan = Plan.None; // merobek diri dan lepas
            FX.I.BloodSplat(rb.position, true); if (!w.Crushed) { rb.position = w.Front(rb.position); hurtAnimT = 0.3f; }
        }
        bool WireFree(bool dead) { if (!wire) { wire = null; return false; } var w = wire; wire = null; col.isTrigger = false; return w.Let(dead); }
        // dipanggil saat mati: true = badannya tetap terkulai di gulungan kawat
        bool WireDie() { bool body = def.id != "bloater" && def.id != "crawler"; return wire && WireFree(body) && body; }

        // pose 3D meronta: badan condong ke kawat, lengan & kaki menyentak tak beraturan
        void WirePose(ref float fall, ref float side, ref float lift, ref float spineP, ref float spineR, ref float headP, ref float headR, ref float aL, ref float aR, ref float eL, ref float eR, ref float armOut, ref Vector3 thL, ref Vector3 thR, ref float knL, ref float knR)
        {
            float w = Time.time + gaitSeed, yank = Mathf.Pow(Mathf.Abs(Mathf.Sin(w * 1.7f)), 3f); // sentakan kuat sesekali
            float S(float f, float p = 0f) => Mathf.Sin(w * f + p);
            fall = 16f + 6f * S(2.1f) - 14f * yank; side = 8f * S(3.3f); lift = 0.10f + 0.05f * Mathf.Abs(S(6f));
            spineP = 32f + 13f * S(5.2f) - 20f * yank; spineR = 17f * S(4.1f); headP = -22f + 20f * S(7.7f); headR = 22f * S(5.9f, 2f);
            aL = -100f + 42f * S(8.3f); aR = -85f + 48f * S(6.9f, 1.3f); eL = -40f + 28f * S(9.1f); eR = -35f + 28f * S(7.3f, 0.7f); armOut = 28f + 14f * S(4.7f);
            thL = new Vector3(-22f + 26f * S(7.4f), 0f, -8f); thR = new Vector3(-12f - 26f * S(7.4f, 0.6f), 0f, 8f); knL = 42f + 30f * S(7.9f, 1f); knR = 38f - 30f * S(7.1f);
        }
        // mati terkulai: pinggang tersangkut di gulungan, badan atas menggantung, lengan menjuntai
        void DrapePose(Body3D b, ref float hipY, ref float fall, ref float side, ref float lift, ref float spineP, ref float spineR, ref float headP, ref float headR, ref float aL, ref float aR, ref float eL, ref float eR, ref float armOut, ref Vector3 thL, ref Vector3 thR, ref float knL, ref float knR)
        {
            float k = Mathf.SmoothStep(0f, 1f, deathT / 0.75f), v = gaitSeed % 1f, sw = Mathf.Exp(-deathT * 3f) * Mathf.Sin(deathT * 9f) * 9f, sg = v < 0.5f ? -1f : 1f;
            hipY = b.dim.hip * 0.97f; fall = Mathf.Lerp(18f, 26f + 12f * v, k); side = sg * (5f + 8f * v) * k; lift = Mathf.Lerp(0.10f, 0.16f + 0.10f * v, k);
            spineP = Mathf.Lerp(32f, 58f + 20f * v, k) + sw; spineR = sg * 12f * k; headP = Mathf.Lerp(-20f, 38f, k) + sw; headR = sg * 18f * k;
            aL = Mathf.Lerp(-95f, -105f - 30f * v, k) + sw; aR = Mathf.Lerp(-85f, v < 0.35f ? -165f : -95f, k) + sw; eL = -14f; eR = v < 0.35f ? -50f : -10f; armOut = Mathf.Lerp(28f, 12f + 14f * v, k);
            thL = new Vector3(-6f + 18f * v, 0f, -7f) * k; thR = new Vector3(14f - 22f * v, 0f, 9f) * k; knL = 14f + 26f * v; knR = 34f - 20f * v;
        }
    }
}
