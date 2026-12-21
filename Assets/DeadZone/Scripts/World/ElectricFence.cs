using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Pagar besi beraliran listrik di belakang karung pasir pos militer. Rendah (bahu orang dewasa) supaya tank, menara, dan
    // tentara tetap bisa menembak melewatinya; menyatu dengan gedung di utara & selatan, jadi satu-satunya jalan masuk zombie
    // adalah gerbang tengah. Pagar ini tidak pernah jebol: yang roboh saat serbuan hanya karung pasir & kawat berduri di depannya.
    public static partial class CampModel
    {
        internal const float FenceH = 1.22f, GateLo = 9.1f, GateHi = 14.9f;                                    // celah gerbang di v GateLo..GateHi
        internal static readonly Vector2[] FenceSpans = { new Vector2(-0.6f, GateLo), new Vector2(GateHi, 34.6f) }; // ujungnya masuk ke dalam tembok gedung
        // yang tampak: berhenti tepat di muka tembok gedung (atap gedung selatan lebih rendah dari pagar, jadi ujung yang masuk tembok dulu menyembul di atasnya)
        internal static readonly Vector2[] FenceSeen = { new Vector2(0.34f, GateLo), new Vector2(GateHi, 33.66f) };
        static readonly float[] WireH = { 0.42f, 0.78f, 1.12f };                                                // tinggi tiga kawat listrik
        internal static float WireOffX => WireOff; internal static float WireHeight(int k) => WireH[Mathf.Clamp(k, 0, 2)];
        const float WireOff = 0.17f;                                                                            // kawat berdiri di sisi luar (arah zombie)

        // petak peta yang ditutup: pagar + sayap karung pasir gerbang
        static void LockFence(Action<Vector2, float, float, float> lockAt)
        {
            foreach (var s in FenceSpans) lockAt(new Vector2(LineU, (s.x + s.y) * 0.5f), 0.4f, s.y - s.x, 0f);
            foreach (int s in new[] { -1, 1 }) lockAt(new Vector2(LineU + 1.45f, 12f + s * 2.82f), 1.7f, 0.2f, 0f);
        }

        // ---- rute serbuan zombie (Enemy.Raid / Enemy.Rush). Celah kawat & karung pasir luar ada di v RushGaps.
        static Vector2 fenceO; static bool fenceOn;
        static readonly float[] RushGaps = { 4.6f, 19.4f, 24.4f, 29.4f };
        internal static void ResetFence() { fenceOn = false; gateWayOn = false; gateSide = 1f; }
        internal static bool InsideGate(Vector2 p) { float u = p.x - fenceO.x, v = p.y - fenceO.y; return fenceOn && u < LineU - 1f && u > LineU - 14f && v > 0f && v < 34f; }
        // titik serbuan di dalam pos: di depan moncong tank tengah, atau (Siege.Deep) menembus sampai ke sisi & belakang tank
        static readonly Vector2[] Goals = { new Vector2(37.7f, 10.7f), new Vector2(37.6f, 13.7f), new Vector2(37.5f, 12.7f), new Vector2(37.9f, 9.2f) }, DeepGoals = { new Vector2(35.4f, 13.3f), new Vector2(33.2f, 12.9f), new Vector2(31.6f, 12.8f), new Vector2(35.9f, 7.7f), new Vector2(33.4f, 7.3f), new Vector2(36.9f, 8.0f) };
        internal static Vector2 RaidGoal { get { var g = Siege.Deep ? DeepGoals : Goals; return fenceO + g[Random.Range(0, g.Length)] + Random.insideUnitCircle * 0.3f; } }
        // arah menuju `to` yang selalu lewat gerbang tengah bila terhalang pagar. side = jalur kiri / kanan turret gerbang, wide 0..1 = seberapa melebar
        // jalurnya setelah karung pasir di samping gerbang jebol (gerombolan mengalir masuk sebagai corong, bukan antre satu baris)
        internal static Vector2 GateDir(Vector2 p, Vector2 to, bool side, float wide = 0f)
        {
            Vector2 straight = (to - p).normalized; if (!fenceOn) return straight;
            float u = p.x - fenceO.x, v = p.y - fenceO.y, tu = to.x - fenceO.x, s = side ? 1f : -1f, lane = 12f + s * (2.15f + (Breached(side ? 2 : 1) ? 2.6f * wide : 0f)), mouth = 12f + s * Mathf.Lerp(1.75f, 2.2f, wide); if (u < LineU - 14f || u > LineU + 55f || v < -1f || v > 35f) return straight;
            Vector2 Go(float gu, float gv) => (fenceO + new Vector2(gu, gv) - p).normalized;
            if (u > LineU - 0.2f && tu < LineU - 0.2f)
            {
                if (u > LineU + 10f) return Go(LineU + 9.4f, lane);                                  // di jalan tol: kumpul di depan gerbang
                if (u > LineU + 8.2f && Mathf.Abs(v - lane) > 0.7f) return Go(LineU + 9.4f, lane);      // menyusuri kawat berduri sampai mulut gerbang
                if (u > LineU + 3.1f && Mathf.Abs(v - 12f) < 5.6f) return Go(LineU + 2.8f, mouth);      // menyempit ke mulut gerbang, di sisi turret
                if (Mathf.Abs(v - 12f) < 3.2f) return Go(LineU - 0.8f, mouth);                          // melewati pagar
                return straight;                                                                       // terjebak di antara karung pasir & pagar: tersetrum
            }
            if (u < LineU - 0.2f && tu > LineU + 0.2f && Mathf.Abs(v - 12f) > 2.4f) return Go(LineU - 1.2f, 12f + Mathf.Sign(v - 12f) * 1.8f);
            return straight;
        }
        // penyerbu pagar: lewat celah kawat nomor k, lalu menabrak pagar listrik
        internal static Vector2 RushDir(Vector2 p, int k)
        {
            if (k >= 4)
            {   // kalap: menabrak gulungan kawat berduri ruas (k - 4) % 6 di titik acak, lalu tersangkut (RazorWire)
                k -= 4; float wu = p.x - fenceO.x - LineU, wv = fenceO.y + Lines[k % Lines.Length].y + Mathf.Lerp(-1.4f, 1.4f, k / Lines.Length / 9f);
                return (new Vector2(fenceO.x + LineU + (wu > 10f && Mathf.Abs(p.y - wv) > 1.2f ? 9.6f : wu < 6.6f ? 0.3f : 6f), wv) - p).normalized;
            }
            float u = p.x - fenceO.x, gv = fenceO.y + RushGaps[k % RushGaps.Length]; bool through = u < LineU + 9.7f && Mathf.Abs(p.y - gv) < 0.5f || u < LineU + 7f;
            return (new Vector2(fenceO.x + LineU + (through ? 0.3f : 9.4f), gv) - p).normalized;
        }
        internal static bool FenceOn => fenceOn;

        // ---- panah objektif: selama pemain masih di luar pagar (jalan tol) & tujuannya di dalam pos, panah menuntun lewat gerbang tengah
        // dulu: lajur di samping turret gerbang -> lewat turret -> masuk celah pagar listrik. Tidak lagi menunjuk lurus ke kartu sehingga
        // pemain menabrak kawat berduri, karung pasir, atau pagar. Sesudah melewati pagar, panah kembali menunjuk tujuan aslinya.
        static float gateSide = 1f; static Vector2 gateWay; static bool gateWayOn;
        internal static Vector2? GateWay(Vector2 p, Vector2 to)
        {
            gateWayOn = false; if (!fenceOn) return null;
            float u = p.x - fenceO.x - LineU, v = p.y - fenceO.y, tu = to.x - fenceO.x - LineU, tv = to.y - fenceO.y;
            if (u < -0.4f || tu > -0.4f || tv < -1f || tv > 35f || v < -1f || v > 35f) return null; // sudah di dalam pos, atau tujuannya di luar
            if (Mathf.Abs(v - 12f) > 0.8f) gateSide = v > 12f ? 1f : -1f; // lajur kiri / kanan turret: yang lebih dekat, tidak bolak-balik di tengah
            float lane = 12f + gateSide * 1.95f; Vector2 W(float a, float b) => fenceO + new Vector2(LineU + a, b);
            Vector2 w;
            if (u > 8.3f) w = Mathf.Abs(v - 12f) < 2.9f && u < 11f ? W(3.6f, lane) : W(9.4f, lane);  // di jalan tol: ke mulut gerbang di depan kawat berduri
            else if (Mathf.Abs(v - 12f) > 2.8f) w = W(Mathf.Max(u, 3.6f), lane);                     // terselip di antara barisan karung pasir: menyamping ke lajur gerbang
            else w = u > 4.4f ? W(3.6f, lane) : W(-1.8f, 12f);                                        // lewat samping turret, lalu masuk celah pagar
            gateWay = w; gateWayOn = true; return w;
        }
        internal static bool IsGateWay(Vector2 at) => gateWayOn && (at - gateWay).sqrMagnitude < 0.01f;
        internal static bool FarRoad(Vector2 p) => fenceOn && p.x > fenceO.x + LineU + 10.3f; // masih di jalan tol, belum sampai kawat berduri

        static void BuildFence(Transform root, Vector2 o)
        {
            fenceO = o; fenceOn = true;
            var go = new GameObject("ElectricFence").transform; go.SetParent(root, false); go.position = o;
            for (int k = 0; k < FenceSpans.Length; k++)
            {
                var s = FenceSeen[k]; float len = s.y - s.x; int n = Mathf.Max(1, Mathf.RoundToInt(len / 4.9f)); float part = len / n;
                for (int i = 0; i < n; i++) Put(go, "IronFence", IronFence(part, i), o + new Vector2(LineU, s.x + (i + 0.5f) * part), 90f);
                Put(go, "FenceWallPost", FenceWallPost(k == 0 ? -1 : 1), o + new Vector2(LineU, k == 0 ? 0.18f : 33.82f)); // tiang beton menempel di tembok gedung: rapat tanpa celah
                s = FenceSpans[k]; len = s.y - s.x;
                var hit = new GameObject("FenceBody").transform; hit.SetParent(go, false); hit.position = o + new Vector2(LineU, (s.x + s.y) * 0.5f); Solid(hit, new Vector2(0.34f, len), Layers.Fence);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var p = o + new Vector2(LineU, s < 0 ? GateLo : GateHi); Put(go, "FenceGatePost", FenceGatePost(s), p);
                var l = Glow(go, "GateBeacon", p + new Vector2(0f, 0.2f), new Color(1f, 0.16f, 0.10f), 2.6f, 0.9f); l.gameObject.AddComponent<Beacon>().Bind(l, s < 0 ? 0f : 0.5f);
            }
            go.gameObject.AddComponent<ElectricFence>().Init(o);
        }

        // satu ruas pagar sepanjang sumbu x; -y = sisi luar (zombie)
        static Mesh IronFence(float len, int seed) => Get("IronFence" + len.ToString("0.00") + "_" + seed, b =>
        {
            Color iron = G(52, 56, 60, 0.45f), dark = G(34, 36, 40, 0.5f), cer = G(206, 198, 180), hot = new Color(0.62f, 0.86f, 1.25f), conc = G(122, 120, 112);
            float x0 = -len * 0.5f; int bays = Mathf.Max(2, Mathf.RoundToInt(len / 1.65f)); float bay = len / bays; var rnd = new System.Random(seed * 13 + 5); float R() => (float)rnd.NextDouble();
            CarModel.Box(b, P(0, 0.01f, 0.05f), new Vector3(len, 0.26f, 0.10f), conc);                                                    // sloof beton: tidak ada celah di bawah pagar
            foreach (float h in new[] { 0.22f, FenceH - 0.14f }) CarModel.Box(b, P(0, 0, h), new Vector3(len, 0.055f, 0.06f), iron);      // rel mendatar
            int bars = Mathf.RoundToInt(len / 0.145f);
            for (int i = 0; i < bars; i++)
            {
                float x = x0 + (i + 0.5f) * len / bars, top = FenceH - 0.02f; var c = R() < 0.16f ? Color.Lerp(iron, Rust, 0.55f) : iron;  // jeruji, beberapa berkarat
                CarModel.Box(b, P(x, 0, (top + 0.1f) * 0.5f), new Vector3(0.026f, 0.026f, top - 0.1f), c); CarModel.Cyl(b, P(x, 0, top), P(x, 0, top + 0.11f), 0.026f, 0.002f, dark, 5); // ujung tombak
            }
            for (int i = 0; i < bays; i++)
            {
                float x = x0 + (i + 0.5f) * bay; CarModel.Box(b, P(x, 0, 0.09f), new Vector3(0.30f, 0.34f, 0.18f), conc);                 // kaki beton
                CarModel.Box(b, P(x, 0, (FenceH + 0.12f) * 0.5f), new Vector3(0.105f, 0.105f, FenceH + 0.12f), dark); CarModel.Box(b, P(x, 0, FenceH + 0.14f), new Vector3(0.15f, 0.15f, 0.04f), iron); // tiang & tutup
                Tube(b, P(x, 0.03f, 0.86f), P(x, 0.44f, 0.03f), 0.026f, iron, 6);                                                         // penopang dari dalam
                foreach (float h in WireH)
                {   // isolator keramik bersirip
                    Tube(b, P(x, -0.04f, h), P(x, -WireOff, h), 0.016f, dark, 6);
                    for (int k = 0; k < 3; k++) CarModel.Cyl(b, P(x, -0.072f - k * 0.030f, h), P(x, -0.084f - k * 0.030f, h), 0.046f, 0.046f, cer, 9);
                }
            }
            foreach (float h in WireH)
                for (int i = 0; i < bays * 4; i++)
                {   // kawat listrik sedikit melendut di antara isolator, menyala kebiruan
                    float a = x0 + i * bay * 0.25f, e = a + bay * 0.25f; float Sag(float x) { float f = Mathf.Repeat((x - x0) / bay + 0.5f, 1f); return 0.030f * 4f * f * (1f - f); }
                    CarModel.Cyl(b, P(a, -WireOff, h - Sag(a)), P(e, -WireOff, h - Sag(e)), 0.013f, 0.013f, hot, 5, null, 3f);
                }
            // papan bahaya kuning bergambar petir
            float sx = x0 + bay * (bays / 2); CarModel.Box(b, P(sx, -0.05f, 0.62f), new Vector3(0.42f, 0.02f, 0.34f), G(224, 178, 30)); CarModel.Box(b, P(sx, -0.045f, 0.62f), new Vector3(0.46f, 0.02f, 0.38f), Black);
            Tube(b, P(sx + 0.05f, -0.065f, 0.75f), P(sx - 0.05f, -0.065f, 0.62f), 0.018f, Black, 5); Tube(b, P(sx - 0.05f, -0.065f, 0.62f), P(sx + 0.05f, -0.065f, 0.62f), 0.018f, Black, 5); Tube(b, P(sx + 0.05f, -0.065f, 0.62f), P(sx - 0.05f, -0.065f, 0.49f), 0.018f, Black, 5);
        });

        // tiang beton bertulang di ujung pagar, dibaut ke tembok gedung (s = sisi tembok: -1 selatan, 1 utara); ketiga kawat berakhir di isolatornya
        static Mesh FenceWallPost(int s) => Get("FenceWallPost" + s, b =>
        {
            Color conc = G(128, 126, 118), steel = G(58, 62, 66, 0.45f), cer = G(206, 198, 180);
            CarModel.Box(b, P(0, 0, 0.07f), new Vector3(0.46f, 0.34f, 0.14f), Mul(conc, 0.86f)); CarModel.Box(b, P(0, 0, (FenceH + 0.06f) * 0.5f), new Vector3(0.30f, 0.32f, FenceH + 0.06f), conc); CarModel.Box(b, P(0, 0, FenceH + 0.08f), new Vector3(0.36f, 0.34f, 0.05f), Mul(conc, 0.92f));
            foreach (float h in new[] { 0.30f, 0.92f }) { CarModel.Box(b, P(0, 0, h), new Vector3(0.33f, 0.335f, 0.07f), steel); foreach (int q in new[] { -1, 1 }) CarModel.Box(b, P(q * 0.168f, -s * 0.08f, h), new Vector3(0.02f, 0.05f, 0.05f), G(150, 152, 150, 0.4f)); } // gelang baja & baut
            foreach (float h in WireH) { Tube(b, P(0.14f, -s * 0.10f, h), P(WireOff, -s * 0.10f, h), 0.016f, steel, 6); for (int k = 0; k < 2; k++) CarModel.Cyl(b, P(WireOff, -s * (0.10f + k * 0.035f), h), P(WireOff, -s * (0.115f + k * 0.035f), h), 0.046f, 0.046f, cer, 9); }
        });

        // tiang gerbang baja: papan peringatan menghadap kamera, kotak listrik, dan lampu merah berkedip di puncak
        static Mesh FenceGatePost(int s) => Get("FenceGatePost" + s, b =>
        {
            Color steel = G(58, 62, 66, 0.45f), yel = G(214, 168, 30);
            CarModel.Box(b, P(0, 0, 0.12f), new Vector3(0.62f, 0.62f, 0.24f), G(122, 120, 112)); CarModel.Box(b, P(0, 0, 0.95f), new Vector3(0.24f, 0.24f, 1.7f), steel);
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(0, 0, 0.42f + i * 0.20f), new Vector3(0.25f, 0.25f, 0.10f), i % 2 == 0 ? yel : Black);      // belang peringatan
            CarModel.Cyl(b, P(0, 0, 1.80f), P(0, 0, 1.86f), 0.13f, 0.13f, G(40, 42, 46), 12); CarModel.Ball(b, P(0, 0, 1.92f), new Vector3(0.10f, 0.10f, 0.12f), new Color(1.5f, 0.22f, 0.14f), 3f, 10);
            CarModel.Box(b, P(-0.24f, 0, 0.92f), new Vector3(0.24f, 0.34f, 0.5f), G(92, 100, 84)); CarModel.Box(b, P(-0.24f, -0.18f, 0.92f), new Vector3(0.18f, 0.02f, 0.4f), G(72, 80, 66)); // kotak listrik
            CarModel.Ball(b, P(-0.30f, -0.2f, 1.05f), new Vector3(0.022f, 0.022f, 0.022f), new Color(0.3f, 1.5f, 0.4f), 3f, 6); Tube(b, P(-0.24f, 0, 0.67f), P(-0.30f, 0.02f, 0.02f), 0.03f, Black, 6);
            CarModel.Box(b, P(0.02f, -0.15f, 1.46f), new Vector3(0.86f, 0.03f, 0.42f), Black); CarModel.Box(b, P(0.02f, -0.168f, 1.46f), new Vector3(0.80f, 0.01f, 0.36f), yel);
            CarModel.Text(b, "AWAS", P(0.02f, -0.18f, 1.54f), Vector3.right, Vector3.back, 0.026f, Black); CarModel.Text(b, "LISTRIK", P(0.02f, -0.18f, 1.37f), Vector3.right, Vector3.back, 0.022f, G(150, 20, 16));
        });
    }

    // lampu merah berkedip di tiang gerbang
    public class Beacon : MonoBehaviour
    {
        Light2D l; float off, k0;
        public void Bind(Light2D light, float phase) { l = light; off = phase; k0 = light.intensity; }
        void Update() { float f = Mathf.Repeat(Time.time * 0.9f + off, 1f); l.intensity = k0 * (0.12f + Mathf.Exp(-f * 5f)); }
    }

    // Arus listrik pagar: kawat berpendar dan berdenyut, petir kecil merambat di antara kawat, dan zombie yang mendekat
    // disambar: kejang, berasap, tubuhnya dirambati petir, kadang arusnya meloncat ke zombie di sebelahnya.
    public class ElectricFence : MonoBehaviour
    {
        const float Reach = 1.15f, LowDmg = 13f; // jarak sambar dari pagar; damage dasar per sengatan (ditambah 6% darah penuh jenisnya)
        static readonly Color Core = new Color(0.92f, 0.98f, 1f, 1f), Halo = new Color(0.22f, 0.55f, 1f, 0.85f);
        class Victim { public Enemy e; public float t; }

        Vector2 o; float idleT, sweepT, sweepV = -1f, scanT, crawlT, surge, buzzT, sndT; int sweepSpan;
        readonly List<Victim> victims = new List<Victim>(); readonly List<SpriteRenderer> wires = new List<SpriteRenderer>(); readonly List<Light2D> lights = new List<Light2D>(); bool laid;

        public void Init(Vector2 origin)
        {
            o = origin;
            foreach (var v in new[] { 4.3f, 19.6f, 29.2f })
            {
                var l = LightKit.Make("FenceGlow", transform, Light2D.LightType.Point); l.transform.position = o + new Vector2(CampModel.LineU + 0.5f, v); l.color = new Color(0.42f, 0.68f, 1f);
                l.pointLightOuterRadius = 6f; l.pointLightInnerRadius = 0.4f; l.falloffIntensity = 0.7f; l.intensity = 0.3f; lights.Add(l);
            }
        }

        static Vector3 At(Vector2 p, float h) => new Vector3(p.x, p.y, -h);
        Vector3 WireAt(float v, int k) => new Vector3(o.x + CampModel.LineU + CampModel.WireOffX, o.y + v, -CampModel.WireHeight(k));

        // petir bergerigi: pendar biru lebar + inti putih tipis, kadang bercabang
        public static void Bolt(Vector3 a, Vector3 b, float jag, float width, float life, bool fork = false)
        {
            if (!FX.I) return; float len = (b - a).magnitude; int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.22f), 2, 9); var prev = a;
            for (int i = 1; i <= n; i++)
            {
                float f = i / (float)n; var p = Vector3.Lerp(a, b, f); if (i < n) p += Random.insideUnitSphere * (jag * Mathf.Sin(f * Mathf.PI) + jag * 0.25f);
                if (p.z > -0.02f) p.z = -0.02f;
                FX.I.Line3(prev, p, Halo, width * 3.4f, life, true); FX.I.Line3(prev, p, Core, width * 1.5f, life * 0.8f, true);
                if (fork && i < n && Random.value < 0.35f) { var q = p + Random.insideUnitSphere * 0.35f; if (q.z > -0.02f) q.z = -0.02f; FX.I.Line3(p, q, Halo, width * 2f, life * 0.8f, true); }
                prev = p;
            }
        }

        bool Near(float r) => Player.I && Mathf.Abs(Player.I.transform.position.x - o.x - CampModel.LineU) < r;

        void Update()
        {
            if (!FX.I || !Player.I || Game.I.State != GameState.Playing) return;
            float dt = Time.deltaTime, now = Time.time; if (!laid) Lay();
            Scan(dt); // sambaran tetap berjalan walau pemain jauh
            surge = Mathf.MoveTowards(surge, 0f, dt * 2.2f); bool seen = Near(30f);
            float hum = 0.75f + 0.25f * Mathf.PerlinNoise(now * 9f, 3f);
            for (int i = 0; i < wires.Count; i++)
            {   // pendar kawat: dengung halus, sesekali meredup, terang saat menyambar
                float f = hum * (Mathf.PerlinNoise(now * 14f, i * 5.3f) < 0.24f ? 0.45f : 1f); wires[i].enabled = seen; wires[i].color = new Color(0.35f, 0.68f, 1f, Mathf.Clamp01(0.34f * f + 0.5f * surge));
            }
            for (int i = 0; i < lights.Count; i++) lights[i].intensity = 0.24f * hum + 0.10f * Mathf.PerlinNoise(now * 6f, i * 7f) + 0.85f * surge;
            if (!seen) return;

            idleT -= dt;
            if (idleT <= 0f)
            {   // percikan diam di antara dua kawat atau ke tiang besi
                idleT = Random.Range(0.10f, 0.42f); var s = CampModel.FenceSeen[Random.value < 0.35f ? 0 : 1]; float v = Random.Range(s.x + 0.4f, s.y - 0.4f); int k = Random.Range(0, 2);
                Bolt(WireAt(v, k), WireAt(v + Random.Range(-0.35f, 0.35f), k + 1), 0.07f, 0.018f, Random.Range(0.06f, 0.13f));
                if (Random.value < 0.22f) { FX.I.LightFlash(o + new Vector2(CampModel.LineU + 0.2f, v), new Color(0.5f, 0.75f, 1f), 1.8f, 0.8f, 0.08f); if (Random.value < 0.5f) AudioManager.I.Play("sfx_lamp_spark", 0.16f, 0.25f, o + new Vector2(CampModel.LineU, v), 1.35f); }
            }
            // denyut arus merambat menyusuri kawat dari tembok ke gerbang
            if (sweepV < 0f) { sweepT -= dt; if (sweepT <= 0f) { sweepSpan = Random.value < 0.4f ? 0 : 1; sweepV = 0f; } }
            else
            {
                var s = CampModel.FenceSeen[sweepSpan]; float len = s.y - s.x, prev = sweepV; sweepV += dt * 21f;
                float a = sweepSpan == 0 ? s.x + prev : s.y - prev, e = sweepSpan == 0 ? s.x + sweepV : s.y - sweepV; int k = 2;
                Bolt(WireAt(a, k), WireAt(e, k), 0.06f, 0.022f, 0.10f); if (Random.value < 0.5f) Bolt(WireAt(e, 1), WireAt(a, 1), 0.06f, 0.016f, 0.08f);
                if (sweepV >= len) { sweepV = -1f; sweepT = Random.Range(1.1f, 2.6f); }
            }
            buzzT -= dt; if (buzzT <= 0f) { buzzT = Random.Range(1.6f, 3.2f); var p = (Vector2)Player.I.transform.position; AudioManager.I.Play("sfx_lamp_buzz", 0.20f, 0.06f, new Vector2(o.x + CampModel.LineU, Mathf.Clamp(p.y, o.y, o.y + 34f)), 0.8f); }
        }

        // pendar tetap di sepanjang kawat
        void Lay()
        {
            laid = true;
            foreach (var s in CampModel.FenceSeen)
            {
                int n = Mathf.RoundToInt((s.y - s.x) / 3.3f); float part = (s.y - s.x) / n;
                for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) wires.Add(FX.I.Beam(transform, WireAt(Mathf.Max(s.x, s.x + i * part - 0.1f), k), WireAt(Mathf.Min(s.y, s.x + (i + 1) * part + 0.1f), k), 0.17f));
            }
        }

        void Scan(float dt)
        {
            sndT -= dt; scanT -= dt;
            if (scanT <= 0f)
            {
                scanT = 0.07f; int budget = 4; float ln = o.x + CampModel.LineU;
                var all = Enemy.Alive;
                for (int i = all.Count - 1; i >= 0 && budget > 0; i--)
                {
                    if (i >= all.Count) continue; var e = all[i]; if (!e) continue; var p = e.At; float du = Mathf.Abs(p.x - ln); if (du > Reach + e.def.radius) continue;
                    float v = p.y - o.y; int span = v < CampModel.FenceSpans[0].y + 0.15f ? 0 : v > CampModel.FenceSpans[1].x - 0.15f ? 1 : -1; if (span < 0 || v < 0f || v > 34f) continue;
                    if (Zap(e, new Vector2(ln, Mathf.Clamp(p.y, o.y + CampModel.FenceSpans[span].x, o.y + CampModel.FenceSpans[span].y)), true)) budget--;
                }
            }
            crawlT -= dt; bool draw = crawlT <= 0f; if (draw) crawlT = 0.045f;
            for (int i = victims.Count - 1; i >= 0; i--)
            {   // petir kecil merambati tubuh yang kejang
                var q = victims[i]; q.t -= dt; if (q.t <= 0f || !q.e || !q.e.gameObject.activeSelf) { victims.RemoveAt(i); continue; }
                if (!draw) continue; var p = q.e.Pos; float r = q.e.def.radius * 0.95f, h = q.e.def.id == "crawler" ? 0.5f : 1.45f;
                Bolt(At(p + new Vector2(Random.Range(-r, r), -0.05f), Random.Range(0.1f, h)), At(p + new Vector2(Random.Range(-r, r), -0.05f), Random.Range(0.1f, h)), 0.11f, 0.016f, 0.06f);
            }
        }

        bool Zap(Enemy e, Vector2 from, bool chain)
        {
            var p = e.Pos; bool big = e.def.id == "tank"; if (!e.Shock(LowDmg + e.def.hp * 0.06f, from)) return false;
            float h = e.def.id == "crawler" ? 0.3f : big ? 1.3f : 1.0f; float v = from.y - o.y;
            if (chain) for (int k = 0; k < 2; k++) Bolt(WireAt(v + Random.Range(-0.3f, 0.3f), 1 + k), At(p, h * Random.Range(0.55f, 1.1f)), 0.16f, 0.034f, 0.12f, true);
            else Bolt(At(from, 0.9f), At(p, h), 0.18f, 0.026f, 0.11f, true);
            Bolt(At(p, 0.35f), At(p + Random.insideUnitCircle * 0.5f, 0.02f), 0.08f, 0.02f, 0.09f); // mengalir ke tanah
            FX.I.LightFlash(p, new Color(0.55f, 0.80f, 1f), 4.2f, 2.0f, 0.12f); surge = Mathf.Min(1f, surge + 0.45f);
            if (Random.value < 0.45f) FX.I.Puff3(At(p, h * 1.2f), 0.75f, new Color(0.20f, 0.20f, 0.22f, 0.55f));
            if (victims.Count < 10) victims.Add(new Victim { e = e, t = e.IsDead ? 0.35f : 0.5f });
            if (sndT <= 0f) { sndT = 0.10f; AudioManager.I.Play("sfx_lamp_spark", 0.6f, 0.18f, p, big ? 0.75f : 1f); if (Random.value < 0.5f) AudioManager.I.Play("sfx_lamp_buzz", 0.4f, 0.15f, p, 1.25f); }
            if (!chain || Random.value > 0.4f) return true;
            Enemy near = null; float bd = 1.9f * 1.9f; foreach (var q in Enemy.Alive) { if (!q || q == e || q.IsDead) continue; float d = (q.At - p).sqrMagnitude; if (d < bd) { bd = d; near = q; } }
            if (near) Zap(near, p, false); // arus meloncat ke sebelahnya
            return true;
        }
    }
}
