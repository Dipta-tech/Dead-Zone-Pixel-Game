using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Listrik lantai 3 (chapter 2). Generator mati karena fuse utama di panel lorong listrik putus.
    // Tujuan: MENUJU GENERATOR -> CARI FUSE (fuse cadangan di meja ruang teknisi, [E] ambil) -> NYALAKAN LISTRIK ([E] pasang fuse
    // di panel utama). Saat dipasang: percikan api, tuas diturunkan, generator dihidupkan (starter, batuk mesin, deru), lampu seluruh
    // lantai menyala bergelombang, suara mesin memancing zombie mendekat, lift ke lantai dasar kembali berfungsi.
    // Semua suara dibuat dari kode.
    public class HospitalPower : MonoBehaviour
    {
        public static bool On, HasFuse;
        public static Vector2? PromptAt; public static string PromptText; // prompt [E] di HUD (diisi tiap frame)
        internal static void ResetStatics() { On = HasFuse = false; PromptAt = null; PromptText = null; clips = null; }

        Vector2 fusePos, panelPos; float wallY;
        Transform fuseItem, fuseInPanel, ledRed, ledGreen, lever;
        Light2D fuseGlow, panelGlow;
        AudioSource src, hum;
        readonly List<Vector2> sparks = new List<Vector2>();
        float sparkT, toastT; bool busy, genHint;

        public static HospitalPower Create(Transform parent)
        {
            On = false; HasFuse = false;
            var go = new GameObject("HospitalPower"); go.transform.SetParent(parent, false);
            var hp = go.AddComponent<HospitalPower>();
            hp.fusePos = HospitalWorld.FusePos + Vector2.up * 0.15f; hp.panelPos = HospitalWorld.PanelPos;
            var lv = Level.I; var c = Level.Cell(hp.panelPos); int wy = c.y; while (wy < lv.H - 1 && lv.At(c.x, wy) != '#') wy++; hp.wallY = wy;
            hp.sparks.AddRange(HospitalWorld.BrokenBreakers());

            // fuse cadangan di atas meja kerja + cahaya kuning kecil agar terlihat dalam gelap
            hp.fuseItem = new GameObject("Fuse").transform; hp.fuseItem.SetParent(go.transform, false); hp.fuseItem.position = hp.fusePos;
            CarModel.Part(hp.fuseItem, "m", HospitalWorld.Get("FuseBox", FuseBoxM), CarModel.Mat, Order.Wall + 3);
            hp.fuseGlow = LightKit.Make("HospGlow", hp.fuseItem, Light2D.LightType.Point); hp.fuseGlow.transform.localPosition = new Vector3(0f, -0.2f, 0f);
            hp.fuseGlow.pointLightOuterRadius = 1.6f; hp.fuseGlow.pointLightInnerRadius = 0.1f; hp.fuseGlow.intensity = 0.55f; hp.fuseGlow.color = new Color(1f, 0.8f, 0.35f);

            // panel fuse utama di dinding utara lorong listrik
            var panel = new GameObject("MainPanel").transform; panel.SetParent(go.transform, false); panel.position = new Vector2(hp.panelPos.x, hp.wallY); panel.rotation = Quaternion.Euler(0, 0, 180f);
            CarModel.Part(panel, "m", HospitalWorld.Get("MainPanel", MainPanelM), CarModel.Mat, Order.Wall + 2);
            hp.fuseInPanel = Part(panel, "FuseIn", HospitalWorld.Get("FuseIn", FuseInM)); hp.fuseInPanel.gameObject.SetActive(false);
            hp.ledRed = Part(panel, "LedRed", HospitalWorld.Get("LedRed", b => Led(b, new Color(1f, 0.15f, 0.1f, 1f))));
            hp.ledGreen = Part(panel, "LedGreen", HospitalWorld.Get("LedGreen", b => Led(b, new Color(0.2f, 1f, 0.35f, 1f)))); hp.ledGreen.gameObject.SetActive(false);
            hp.lever = Part(panel, "Lever", HospitalWorld.Get("Lever", LeverM)); hp.lever.localPosition = new Vector3(0.48f, 0f, -1.62f);
            hp.panelGlow = LightKit.Make("HospGlow", go.transform, Light2D.LightType.Point); hp.panelGlow.transform.position = new Vector2(hp.panelPos.x, hp.wallY - 0.6f);
            hp.panelGlow.pointLightOuterRadius = 2.2f; hp.panelGlow.pointLightInnerRadius = 0.2f; hp.panelGlow.intensity = 0.4f; hp.panelGlow.color = new Color(1f, 0.15f, 0.1f);
            hp.panelGlow.gameObject.AddComponent<HospFlicker>().mode = 2;

            hp.src = go.AddComponent<AudioSource>(); hp.src.playOnAwake = false; hp.src.spatialBlend = 0f;
            hp.hum = go.AddComponent<AudioSource>(); hp.hum.playOnAwake = false; hp.hum.spatialBlend = 0f; hp.hum.loop = true; hp.hum.volume = 0f;
            return hp;
        }
        static Transform Part(Transform parent, string n, Mesh me)
        {
            var t = new GameObject(n).transform; t.SetParent(parent, false); CarModel.Part(t, "m", me, CarModel.Mat, Order.Wall + 3); return t;
        }

        void Update()
        {
            PromptAt = null;
            var p = Player.I; if (!p || p.Dead) return;
            Vector2 pp = p.transform.position;
            bool playing = Game.I.State == GameState.Playing && !Player.Cine;
            toastT -= Time.deltaTime;

            // tiba di ruang generator: penjelasan sekali
            if (!genHint && !On)
            {
                var room = Level.I.RoomAt(pp);
                if (room != null && room.id == "3G")
                {
                    genHint = true;
                    HUD.I?.Toast(HasFuse ? "GENERATOR MATI  -  PASANG FUSE DI PANEL LORONG LISTRIK" : "GENERATOR MATI  -  FUSE UTAMA PUTUS. CARI FUSE CADANGAN", UIKit.Amber);
                }
            }

            if (!HasFuse && fuseItem)
            {
                fuseGlow.intensity = 0.4f + 0.2f * Mathf.Sin(Time.time * 3f);
                if ((pp - fusePos).sqrMagnitude < 1.5f * 1.5f && playing)
                {
                    PromptAt = fusePos; PromptText = "[E] AMBIL FUSE";
                    if (Controls.Interact)
                    {
                        HasFuse = true; Destroy(fuseItem.gameObject); fuseItem = null;
                        Clips(); Play(clips[0], 0.8f); AudioManager.I?.Play("sfx_ui_click", 0.8f);
                        HUD.I?.Toast("FUSE DIDAPAT  -  PASANG DI PANEL LORONG LISTRIK", UIKit.Green);
                        Mission.I?.Refresh();
                    }
                }
            }

            if (!On && !busy && playing && Mathf.Abs(pp.x - panelPos.x) < 1.6f && pp.y < wallY && wallY - pp.y < 2.4f)
            {
                PromptAt = new Vector2(panelPos.x, wallY - 0.5f); PromptText = HasFuse ? "[E] PASANG FUSE" : "[E] PERIKSA PANEL";
                if (Controls.Interact)
                {
                    if (HasFuse) StartCoroutine(Install(p));
                    else if (toastT <= 0f) { toastT = 2f; Clips(); Play(clips[0], 0.5f); HUD.I?.Toast("FUSE UTAMA PUTUS  -  CARI FUSE CADANGAN DI RUANG TEKNISI", UIKit.Red); }
                }
            }

            // panel rusak memercikkan api selama listrik padam (hanya bila pemain dekat)
            if (!On && sparks.Count > 0)
            {
                sparkT -= Time.deltaTime;
                if (sparkT <= 0f)
                {
                    sparkT = Random.Range(0.4f, 1.6f);
                    var s = sparks[Random.Range(0, sparks.Count)];
                    if ((s - pp).sqrMagnitude < 16f * 16f) Spark(new Vector3(s.x, s.y - 0.22f, -1.6f), 0.7f);
                }
            }

            // deru generator: makin keras makin dekat ruang generator
            if (On && hum.clip)
            {
                float d = Vector2.Distance(pp, HospitalWorld.GenPos);
                hum.volume = Mathf.Lerp(0.5f, 0.04f, Mathf.Clamp01(d / 45f)) * Settings.Master / 100f * Settings.Sfx / 100f;
            }
        }

        IEnumerator Install(Player p)
        {
            busy = true; Player.Cine = true; Player.CineTo = new Vector2(panelPos.x, wallY - 0.9f);
            Clips();
            yield return Wait(0.5f);
            p.Face(Vector2.up);
            Play(clips[0], 1f); fuseInPanel.gameObject.SetActive(true);     // fuse masuk ke dudukan
            yield return Wait(0.45f);
            Play(clips[1], 1f); Spark(new Vector3(panelPos.x, wallY - 0.25f, -1.4f), 1.4f); CameraRig.I?.Shake(0.08f, 0.3f); // busur listrik
            FX.I?.LightFlash(new Vector2(panelPos.x, wallY - 0.5f), new Color(0.6f, 0.8f, 1f), 4f, 1.6f, 0.15f);
            yield return Wait(0.7f);
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f) { lever.localRotation = Quaternion.Euler(-t * 100f, 0f, 0f); yield return null; } // tuas diturunkan
            lever.localRotation = Quaternion.Euler(-100f, 0f, 0f);
            Play(clips[0], 1f); ledRed.gameObject.SetActive(false); ledGreen.gameObject.SetActive(true);
            panelGlow.color = new Color(0.25f, 1f, 0.4f); Destroy(panelGlow.GetComponent<HospFlicker>()); panelGlow.intensity = 0.5f;
            yield return Wait(0.4f);
            Play(clips[2], 1f);                                              // starter genset, batuk, lalu menderu
            HUD.I?.Toast("MENGHIDUPKAN GENERATOR...", UIKit.Amber);
            yield return Wait(2.2f);
            On = true;
            hum.clip = clips[3]; hum.Play();
            Player.Cine = false; Player.CineTo = null;
            StartCoroutine(LightsOn(p.transform.position));
            HUD.I?.Banner("LISTRIK MENYALA", UIKit.Green);
            HUD.I?.Toast("LIFT KEMBALI BERFUNGSI  -  NAIK KE LANTAI DASAR", UIKit.White);
            Enemy.Noise(HospitalWorld.GenPos, 34f); Enemy.Noise(panelPos, 22f); // deru mesin memancing zombie
            Mission.I?.Refresh();
            busy = false;
        }

        // lampu menyala bergelombang dari panel ke seluruh lantai, sebagian berkedip dulu sebelum stabil
        IEnumerator LightsOn(Vector2 from)
        {
            var mains = HospitalWorld.Mains3; if (!mains) yield break;
            var ls = mains.GetComponentsInChildren<Light2D>(true);
            var target = new float[ls.Length]; for (int i = 0; i < ls.Length; i++) { target[i] = ls[i].intensity; ls[i].intensity = 0f; }
            mains.SetActive(true);
            var flick = new List<HospFlicker>(mains.GetComponentsInChildren<HospFlicker>(true)); foreach (var f in flick) f.enabled = false;
            float t = 0f;
            while (t < 4f)
            {
                t += Time.deltaTime;
                for (int i = 0; i < ls.Length; i++)
                {
                    if (!ls[i]) continue;
                    float d = Vector2.Distance(ls[i].transform.position, from), on = t - d / 28f; // gelombang 28 unit/detik
                    ls[i].intensity = on <= 0f ? 0f : on < 0.45f ? (Mathf.PerlinNoise(i * 1.7f, t * 22f) > 0.5f ? target[i] : target[i] * 0.05f) : target[i];
                }
                yield return null;
            }
            for (int i = 0; i < ls.Length; i++) if (ls[i]) ls[i].intensity = target[i];
            foreach (var f in flick) if (f) f.enabled = true;
        }

        void Spark(Vector3 at, float k)
        {
            var fx = FX.I; if (!fx) return;
            fx.LightFlash(new Vector2(at.x, at.y), new Color(1f, 0.8f, 0.45f), 1.8f * k, 0.9f * k, 0.12f);
            for (int i = 0; i < Mathf.RoundToInt(9 * k); i++)
            {
                var d = new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.9f, -0.1f), Random.Range(-0.4f, 0.5f)) * k;
                fx.Line3(at, at + d, new Color(1f, Random.Range(0.75f, 1f), 0.4f), 0.025f, Random.Range(0.08f, 0.22f));
            }
            if (src && clips != null) src.PlayOneShot(clips[1], 0.25f * k * Settings.Master / 100f * Settings.Sfx / 100f);
        }

        static IEnumerator Wait(float s) { float t = 0f; while (t < s) { t += Time.deltaTime; yield return null; } }
        void Play(AudioClip c, float v) { if (src && c) src.PlayOneShot(c, v * Settings.Master / 100f * Settings.Sfx / 100f); }

        // ------------------------------------------------------------ suara buatan: 0 klik logam, 1 busur listrik, 2 genset hidup, 3 deru genset (loop)
        static AudioClip[] clips;
        static void Clips()
        {
            if (clips != null && clips[0]) return;
            const int sr = 44100; var r = new System.Random(9); const float Tau = Mathf.PI * 2f;
            float[] Make(float len, System.Func<float, float> f) { var d = new float[(int)(len * sr)]; for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)sr); return d; }
            AudioClip Clip(string n, float[] d) { var c = AudioClip.Create(n, d.Length, 1, sr, false); c.SetData(d, 0); return c; }
            var click = Make(0.35f, t =>
            {   // klak logam: transien tajam + resonansi pendek
                float n = (float)r.NextDouble() * 2f - 1f;
                return n * Mathf.Exp(-t * 90f) * 0.7f + Mathf.Sin(Tau * 1400f * t) * Mathf.Exp(-t * 30f) * 0.25f + Mathf.Sin(Tau * 230f * t) * Mathf.Exp(-t * 25f) * 0.3f;
            });
            float zp = 0f;
            var zap = Make(0.6f, t =>
            {   // busur listrik: dengung kasar 120 Hz + desis berderak
                float n = (float)r.NextDouble() * 2f - 1f; zp += (n - zp) * 0.5f;
                float env = Mathf.Exp(-t * 6f); float crack = Mathf.PerlinNoise(t * 300f, 3f) > 0.6f ? n : zp * 0.3f;
                return (Mathf.Sign(Mathf.Sin(Tau * 120f * t)) * 0.18f + crack * 0.6f) * env;
            });
            float ph = 0f, lp = 0f;
            var start = Make(3.4f, t =>
            {   // starter mendesing, dua kali batuk mesin, lalu menyala & menderu stabil
                float n = (float)r.NextDouble() * 2f - 1f; lp += (n - lp) * 0.05f;
                float starter = t < 1.3f ? Mathf.Sin(Tau * (180f + 60f * Mathf.Sin(Tau * 9f * t)) * t) * 0.18f * Mathf.Clamp01(t / 0.1f) : 0f;
                float cough = 0f; foreach (float k in new[] { 0.7f, 1.1f }) { float d = t - k; if (d > 0f && d < 0.3f) cough += (lp * 6f + Mathf.Sin(Tau * 50f * d) * 0.6f) * Mathf.Exp(-d * 14f); }
                float run = Mathf.Clamp01((t - 1.3f) / 0.6f); float f0 = 25f + 5f * run; ph += f0 / sr;
                float engine = run * (Mathf.Sin(Tau * ph) * 0.35f + Mathf.Sin(Tau * ph * 2f) * 0.18f + Mathf.Sin(Tau * ph * 4f) * 0.08f + lp * 2.2f) * (0.8f + 0.2f * Mathf.Sin(Tau * ph * 0.5f));
                return Mathf.Clamp(starter + cough + engine, -1f, 1f);
            });
            float ph2 = 0f, lp2 = 0f; const float L = 2f;
            var loop = Make(L, t =>
            {   // deru genset 30 Hz (frekuensi pas dalam 2 detik supaya loop mulus)
                float n = (float)r.NextDouble() * 2f - 1f; lp2 += (n - lp2) * 0.04f; ph2 = 30f * t;
                return Mathf.Sin(Tau * ph2) * 0.35f + Mathf.Sin(Tau * ph2 * 2f) * 0.18f + Mathf.Sin(Tau * ph2 * 4f) * 0.07f + Mathf.Sin(Tau * 15f * t) * 0.08f + lp2 * 1.8f;
            });
            clips = new[] { Clip("pwr_click", click), Clip("pwr_zap", zap), Clip("pwr_start", start), Clip("pwr_hum", loop) };
        }

        // ------------------------------------------------------------ model
        static Vector3 P(float x, float y, float h) => new Vector3(x, y, -h);
        static Color G(int r, int g, int b, float m = 1f) => new Color(r / 255f, g / 255f, b / 255f, m);
        static void FuseBoxM(MB b)
        {   // kotak fuse cadangan terbuka di atas meja (tinggi meja 0,89): fuse keramik bertutup kuningan + label merah
            CarModel.Box(b, P(0f, 0f, 0.93f), new Vector3(0.36f, 0.22f, 0.07f), G(200, 40, 30));
            CarModel.Box(b, P(0f, 0f, 0.965f), new Vector3(0.32f, 0.18f, 0.01f), G(30, 30, 32));
            CarModel.Cyl(b, P(-0.11f, 0f, 1.0f), P(0.11f, 0f, 1.0f), 0.045f, 0.045f, G(236, 232, 222), 10);
            foreach (float x in new[] { -0.13f, 0.13f }) CarModel.Cyl(b, P(x - 0.02f, 0f, 1.0f), P(x + 0.02f, 0f, 1.0f), 0.05f, 0.05f, G(210, 170, 70, 0.2f), 10);
            CarModel.Box(b, P(0f, -0.046f, 1.0f), new Vector3(0.1f, 0.005f, 0.04f), G(200, 30, 30));
        }
        // panel utama: asal = muka dinding, diputar 180 sehingga +y lokal menghadap koridor
        static void MainPanelM(MB b)
        {
            var c = G(150, 156, 158, 0.4f); var dk = G(50, 54, 58);
            CarModel.Box(b, P(0f, 0.12f, 1.35f), new Vector3(1.4f, 0.24f, 1.6f), c);                         // kabinet
            CarModel.Box(b, P(0f, 0.245f, 1.35f), new Vector3(1.3f, 0.01f, 1.5f), dk);                        // bagian dalam
            var m = b.m; b.m = m * Matrix4x4.TRS(P(-0.7f, 0.24f, 0f), Quaternion.Euler(0f, 0f, -115f), Vector3.one); CarModel.Box(b, P(0.7f, 0f, 1.35f), new Vector3(1.4f, 0.02f, 1.6f), c); b.m = m; // pintu terbuka
            for (int i = 0; i < 6; i++) CarModel.Box(b, P(-0.45f + i * 0.13f, 0.25f, 1.85f), new Vector3(0.08f, 0.02f, 0.2f), G(220, 220, 214));   // MCB
            CarModel.Box(b, P(-0.1f, 0.25f, 1.35f), new Vector3(0.6f, 0.03f, 0.36f), G(30, 30, 30));          // dudukan fuse utama
            foreach (float x in new[] { -0.33f, 0.13f }) CarModel.Box(b, P(x, 0.27f, 1.35f), new Vector3(0.08f, 0.03f, 0.2f), G(210, 170, 70, 0.2f)); // penjepit kuningan
            CarModel.Box(b, P(0.48f, 0.25f, 1.45f), new Vector3(0.14f, 0.03f, 0.5f), G(70, 70, 72));          // rel tuas
            CarModel.Box(b, P(-0.1f, 0.25f, 0.85f), new Vector3(0.9f, 0.02f, 0.16f), G(236, 196, 30)); CarModel.Text(b, "FUSE UTAMA", P(-0.1f, 0.262f, 0.85f), Vector3.right, Vector3.back, 0.011f, G(20, 20, 20));
            CarModel.Box(b, P(0f, 0.12f, 2.25f), new Vector3(1.5f, 0.3f, 0.2f), c);                           // kotak terminal & pipa kabel
            foreach (float x in new[] { -0.5f, -0.2f, 0.2f, 0.5f }) CarModel.Cyl(b, P(x, 0.12f, 2.35f), P(x, 0.12f, 2.9f), 0.05f, 0.05f, G(120, 124, 128, 0.4f), 8);
            CarModel.Box(b, P(0f, 0.02f, 0.006f), new Vector3(1.6f, 0.9f, 0.01f), G(30, 30, 30));            // keset karet
        }
        static void FuseInM(MB b)
        {   // fuse terpasang di dudukan
            CarModel.Cyl(b, P(-0.3f, 0.29f, 1.35f), P(0.1f, 0.29f, 1.35f), 0.05f, 0.05f, G(236, 232, 222), 10);
            foreach (float x in new[] { -0.33f, 0.13f }) CarModel.Cyl(b, P(x - 0.03f, 0.29f, 1.35f), P(x + 0.03f, 0.29f, 1.35f), 0.056f, 0.056f, G(210, 170, 70, 0.2f), 10);
        }
        static void Led(MB b, Color c) => CarModel.Box(b, P(0.3f, 0.27f, 1.95f), new Vector3(0.07f, 0.02f, 0.07f), c, 3f);
        static void LeverM(MB b)
        {   // tuas utama (asal = engsel); berputar ke bawah saat listrik dinyalakan
            CarModel.Box(b, new Vector3(0f, 0.27f, -0.2f), new Vector3(0.05f, 0.05f, 0.4f), G(60, 60, 62));
            CarModel.Box(b, new Vector3(0f, 0.27f, -0.42f), new Vector3(0.16f, 0.07f, 0.06f), G(200, 40, 30));
        }
    }
}
