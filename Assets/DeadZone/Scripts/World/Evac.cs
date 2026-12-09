using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // ------------------------------------------------------------- evakuasi
    // Helipad di zona X. Setelah objektif "extract" aktif, pemain berdiri di helipad untuk
    // memanggil helikopter -> bertahan dari gelombang zombie -> helikopter terbang masuk dan
    // mendarat -> pemain naik -> helikopter lepas landas dan terbang pergi -> misi selesai.
    public class Extraction : MonoBehaviour
    {
        public enum Phase { Locked, Ready, Holding, Arriving, Landed, Boarding, Leaving, Done }

        public bool active;
        public Phase phase = Phase.Locked;
        SpriteRenderer pad;
        Light2D glow;
        readonly SpriteRenderer[] corner = new SpriteRenderer[4];
        readonly Light2D[] cornerL = new Light2D[4];

        float t, holdLeft, waveT, dustT;
        int stage; // 0 = awal, 1 = sisa <= 40 dtk (makin banyak), 2 = sisa <= 30 dtk sampai heli tiba (horde)
        Vector2 center, from, exitTo;
        RescueHeli heli;

        const float CallRadius = 3.2f, BoardRadius = 2.4f, ArriveTime = 6f, LiftTime = 1.8f, FlyOutTime = 2.8f;

        public static Extraction Create(Transform parent, Vector2 center)
        {
            var go = new GameObject("ExtractionZone");
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var e = go.AddComponent<Extraction>();
            e.center = center;
            float size = 4f * Balance.MapScale; // blok X 4x4 di peta asli
            var spr = Level.City ? Art.Image("v3/city/helipad", 128f / size, new Vector2(0.5f, 0.5f)) : null;
            if (spr)
            {
                e.pad = Art.MakeSprite("helipad", go.transform, spr, Order.Extraction, Art.Lit);
                for (int i = 0; i < 4; i++)
                {
                    var off = new Vector2(i % 2 == 0 ? -1 : 1, i < 2 ? -1 : 1) * (size * 0.5f - 0.35f);
                    var dot = Art.MakeSprite("padLight", go.transform, Art.Frame("glow", 0), Order.Extraction + 1, Art.Unlit);
                    dot.transform.localPosition = off; dot.transform.localScale = Vector3.one * 0.3f;
                    dot.color = new Color(1f, 0.25f, 0.2f, 0.8f);
                    e.corner[i] = dot;
                    var l = LightKit.Make("PadLight", dot.transform, Light2D.LightType.Point);
                    l.color = new Color(1f, 0.3f, 0.2f); l.pointLightOuterRadius = 1.6f; l.intensity = 0.5f; l.falloffIntensity = 0.7f;
                    e.cornerL[i] = l;
                }
            }
            else
            {
                e.pad = Art.MakeSprite("pad", go.transform, Art.Frame("extraction", 0), Order.Extraction, Art.Unlit);
                e.pad.color = new Color(0.6f, 0.6f, 0.65f);
            }
            e.glow = LightKit.Make("ExtractLight", go.transform, Light2D.LightType.Point);
            e.glow.color = new Color(0.47f, 0.69f, 0.29f);
            e.glow.pointLightOuterRadius = 2.5f * Balance.MapScale;
            e.glow.intensity = 0f;
            return e;
        }

        public void Activate()
        {
            if (active) return;
            active = true;
            phase = Phase.Ready;
            if (!Level.City) pad.sprite = Art.Frame("extraction", 1);
            AudioManager.I.Play("sfx_extraction_ready");
            HUD.I?.Toast("HELIPAD AKTIF - BERDIRI DI TANDA H UNTUK MEMANGGIL HELIKOPTER", UIKit.Green);
        }

        bool PlayerOk(out Player pl)
        {
            pl = Player.I;
            return pl && !pl.Dead && Game.I.State == GameState.Playing && Mission.I && !Mission.I.failed;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 4; i++)
            {
                if (!corner[i]) continue;
                bool on = active && Mathf.Repeat(Time.time * 1.6f + i * 0.25f, 1f) < 0.5f;
                var c = phase >= Phase.Arriving ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.2f);
                corner[i].color = new Color(c.r, c.g, c.b, on ? 0.9f : 0.15f);
                cornerL[i].color = c; cornerL[i].intensity = on ? 0.7f : 0.05f;
            }
            if (!active) return;
            glow.intensity = phase == Phase.Ready ? 0.8f + 0.4f * Mathf.Sin(Time.time * 4f) : 0.5f;
            if (!Level.City) { float p = 0.75f + 0.25f * Mathf.Sin(Time.time * 4f); pad.color = new Color(p, p, p, 1); }

            bool ok = PlayerOk(out var pl);
            if (!ok && phase < Phase.Boarding) { if (Mission.I && Mission.I.failed && heli) heli.SetVolume(0); return; }
            float dist = pl ? Vector2.Distance(pl.transform.position, center) : 99f;

            switch (phase)
            {
                case Phase.Ready:
                    if (dist < CallRadius) StartHold();
                    break;

                case Phase.Holding:
                    holdLeft -= dt;
                    Waves(dt);
                    SetTimer();
                    if (holdLeft <= ArriveTime) StartArrive();
                    break;

                case Phase.Arriving:
                    {
                        t += dt; holdLeft -= dt; Waves(dt); SetTimer();
                        float k = Mathf.Clamp01(t / ArriveTime);
                        float e = 1f - (1f - k) * (1f - k) * (1f - k); // ease-out
                        Vector2 pos = Vector2.Lerp(from, center, e);
                        float alt = k < 0.55f ? 1f : Mathf.SmoothStep(1f, 0f, (k - 0.55f) / 0.45f);
                        Vector2 dir = center - from;
                        float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                        heli.Set(pos, alt, Mathf.LerpAngle(ang, 0f, Mathf.SmoothStep(0, 1, (k - 0.5f) / 0.5f)), 1f);
                        DustAround(dt, alt);
                        if (k >= 1f)
                        {
                            phase = Phase.Landed;
                            CameraRig.I.Shake(0.1f, 0.3f);
                            HUD.I?.Banner("NAIK KE HELIKOPTER!", UIKit.Green);
                            Mission.I.objectiveOverride = "NAIK KE HELIKOPTER! (BERDIRI DI HELIPAD)";
                        }
                        break;
                    }

                case Phase.Landed:
                    heli.Set(center, 0f, 0f, 1f);
                    DustAround(dt, 0f);
                    Waves(dt);
                    if (dist < BoardRadius)
                    {
                        if (HUD.I) HUD.I.EvacTime = -1f;
                        AudioManager.I.PlayMusic("mus_victory", false, 0.6f);
                        phase = Phase.Boarding; t = 0f;
                        pl.Board(center + new Vector2(0.4f, -0.2f));
                        AudioManager.I.Play("sfx_door_open", 0.9f);
                        HUD.I?.Banner("EVAKUASI BERHASIL!", UIKit.Green);
                        Mission.I.objectiveOverride = "EVAKUASI...";
                        Enemy.Noise(center, 30f);
                    }
                    break;

                case Phase.Boarding:
                    t += dt;
                    heli.Set(center, 0f, 0f, 1f);
                    DustAround(dt, 0f);
                    if (t > 0.9f) { phase = Phase.Leaving; t = 0f; }
                    break;

                case Phase.Leaving:
                    {
                        t += dt;
                        DustAround(dt, Mathf.Clamp01(t / LiftTime));
                        if (t < LiftTime)
                        {
                            float a = Mathf.SmoothStep(0f, 1f, t / LiftTime);
                            Vector2 d = exitTo - center;
                            heli.Set(center, a, Mathf.LerpAngle(0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a), 1f);
                        }
                        else
                        {
                            float k = Mathf.Clamp01((t - LiftTime) / FlyOutTime);
                            Vector2 d = exitTo - center;
                            heli.Set(Vector2.Lerp(center, exitTo, k * k), 1f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 1f - k * 0.8f);
                            if (k >= 1f)
                            {
                                phase = Phase.Done;
                                Mission.I.objectiveOverride = null;
                                Mission.I.Extract();
                            }
                        }
                        break;
                    }
            }
        }

        void SetTimer()
        {
            float left = Mathf.Max(0f, holdLeft);
            if (HUD.I) HUD.I.EvacTime = left;
            int sec = Mathf.CeilToInt(left);
            Mission.I.objectiveOverride = "SURVIVE " + (sec / 60) + ":" + (sec % 60).ToString("00");
        }

        void OnDisable() { if (HUD.I) HUD.I.EvacTime = -1f; }

        void StartHold()
        {
            phase = Phase.Holding;
            holdLeft = Balance.EvacHold; // total sampai helikopter mendarat (heli mulai terlihat 6 dtk terakhir)
            AudioManager.I.PlayMusic("mus_evac", false, 0.8f);
            waveT = 1.5f; stage = 0;
            AudioManager.I.Play("sfx_extraction_ready");
            HUD.I?.Banner("SURVIVE 60 SECOND!", UIKit.Amber);
            HUD.I?.Toast("ZOMBIE MENDENGAR SINYALNYA... TAHAN POSISI DI SEKITAR HELIPAD", UIKit.Red);
            Enemy.Noise(center, 18f);
        }

        void StartArrive()
        {
            phase = Phase.Arriving; t = 0f;
            var lv = Level.I;
            // masuk dari sisi peta terjauh dari helipad, keluar ke sisi berlawanan
            Vector2 mid = new Vector2(lv.W * 0.5f, lv.H * 0.5f);
            Vector2 away = (center - mid).sqrMagnitude > 1f ? (center - mid).normalized : Vector2.right;
            Vector2 dirIn = (-away + new Vector2(0.3f, 0.5f)).normalized;
            from = center + dirIn * 34f;
            exitTo = center + (away + new Vector2(0.2f, 0.6f)).normalized * 42f;
            heli = RescueHeli.Create(transform.parent);
            heli.Set(from, 1f, 0f, 1f);
            HUD.I?.Toast("SUARA ROTOR TERDENGAR...", UIKit.Amber);
        }

        // gelombang zombie muncul dari tanah di sekitar helipad
        void Waves(float dt)
        {
            int m = Mission.I ? Mathf.Max(1, Mission.I.number) : 1;
            // eskalasi: sisa 40 dtk -> zombie makin banyak, sisa 30 dtk sampai heli tiba -> horde
            int want = holdLeft <= 30f ? 2 : holdLeft <= 40f ? 1 : 0;
            if (want > stage)
            {
                stage = want;
                if (stage == 1) { HUD.I?.Banner("ZOMBIE SEMAKIN BANYAK!", UIKit.Amber); Burst(6, m); }
                else { HUD.I?.Banner("HORDE DATANG! BERTAHAN SAMPAI HELIKOPTER TIBA!", new Color(1f, 0.3f, 0.25f)); Burst(10, m); CameraRig.I.Shake(0.25f, 0.8f); }
                AudioManager.I.Play("sfx_tank_roar", 0.8f, 0.05f);
                Enemy.Noise(center, 30f);
            }
            waveT -= dt;
            if (waveT > 0) return;
            float prog = Mathf.Clamp01(1f - holdLeft / Mathf.Max(1f, Balance.EvacHold));
            float baseT = stage == 2 ? 0.36f : stage == 1 ? 0.55f : Mathf.Lerp(1.1f, 0.75f, prog);
            waveT = baseT / (1f + 0.1f * (m - 1));
            int alive = 0;
            foreach (var e in Enemy.Alive) if (e.Active) alive++;
            if (alive > 45 + 5 * m + 15 * stage) return;
            int n = stage == 2 ? Random.Range(3, 5) : stage == 1 ? Random.Range(2, 4) : Random.Range(1, 3);
            SpawnSome(n);
        }

        void Burst(int n, int m) { SpawnSome(n + m); }

        void SpawnSome(int n)
        {
            for (int i = 0; i < n; i++)
            {
                for (int tr = 0; tr < 20; tr++)
                {
                    Vector2 p = center + Random.insideUnitCircle.normalized * Random.Range(9f, 15f);
                    var c = Level.Cell(p);
                    if (Level.I.At(c.x, c.y) != '.' || Level.I.RoomAt(p) == null) continue;
                    float r = Random.value;
                    float tk = stage == 2 ? 0.1f : 0.06f, rn = stage == 2 ? 0.65f : stage == 1 ? 0.6f : 0.55f;
                    var def = r < tk ? Balance.Tank : r < tk + 0.1f ? Balance.Bloater : r < tk + 0.24f ? Balance.Crawler : r < rn ? Balance.Runner : Balance.Walker;
                    Enemy.Spawn(def, Level.Center(c.x, c.y), true);
                    break;
                }
            }
        }

        void DustAround(float dt, float alt)
        {
            if (alt > 0.7f) return;
            dustT -= dt;
            if (dustT > 0) return;
            dustT = Mathf.Lerp(0.05f, 0.25f, alt);
            Vector2 p = center + Random.insideUnitCircle.normalized * Random.Range(1.5f, 3.6f);
            FX.I.Dust(p);
        }
    }

    // ------------------------------------------------------- helikopter penyelamat
    public class RescueHeli : MonoBehaviour
    {
        Transform body, rotor, bodyShadow, rotorShadow;
        SpriteRenderer bodySr, rotorSr, shadowSr, rotorShadowSr;
        Light2D search, cabin, navR, navG, strobe;
        AudioSource src;
        float spin, sweep, vol = 1f;
        Vector2 ground;
        float alt;

        public static RescueHeli Create(Transform parent)
        {
            var go = new GameObject("RescueHeli");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<RescueHeli>();
            const float ppu = 26f;
            var bodySpr = Art.Image("v3/city/heli_fly", ppu, new Vector2(0.62f, 0.5f));
            var rotorSpr = Art.Image("v3/city/rotor", ppu, new Vector2(0.5f, 0.5f));

            h.bodyShadow = new GameObject("shadow").transform; h.bodyShadow.SetParent(go.transform, false);
            h.shadowSr = Art.MakeSprite("s", h.bodyShadow, bodySpr, Order.CharShadow, Art.Unlit);
            h.shadowSr.color = new Color(0, 0, 0, 0.45f);
            h.rotorShadow = new GameObject("rshadow").transform; h.rotorShadow.SetParent(go.transform, false);
            h.rotorShadowSr = Art.MakeSprite("s", h.rotorShadow, rotorSpr, Order.CharShadow, Art.Unlit);
            h.rotorShadowSr.color = new Color(0, 0, 0, 0.22f);

            h.body = new GameObject("body").transform; h.body.SetParent(go.transform, false);
            h.bodySr = Art.MakeSprite("sprite", h.body, bodySpr, Order.Overhead + 10, Art.Lit);
            h.rotor = new GameObject("rotor").transform; h.rotor.SetParent(h.body, false);
            h.rotor.localPosition = new Vector3(0.15f, 0f, 0f);
            h.rotorSr = Art.MakeSprite("sprite", h.rotor, rotorSpr, Order.Overhead + 11, Art.Lit);

            h.cabin = LightKit.Make("HeliCabin", h.body, Light2D.LightType.Point);
            h.cabin.color = new Color(1f, 0.85f, 0.65f); h.cabin.pointLightOuterRadius = 3.6f; h.cabin.intensity = 0.7f; h.cabin.falloffIntensity = 0.6f;
            h.navR = Nav(h.body, new Vector2(0.4f, 1.15f), new Color(1f, 0.15f, 0.1f));
            h.navG = Nav(h.body, new Vector2(0.4f, -1.15f), new Color(0.2f, 1f, 0.3f));
            h.strobe = Nav(h.body, new Vector2(-4.2f, 0f), Color.white);
            h.search = LightKit.Make("Searchlight", go.transform, Light2D.LightType.Point);
            h.search.color = new Color(0.9f, 0.95f, 1f); h.search.pointLightOuterRadius = 3.2f; h.search.pointLightInnerRadius = 0.6f;
            h.search.intensity = 1.6f; h.search.falloffIntensity = 0.4f;
            h.search.volumetricEnabled = true; h.search.volumeIntensity = 0.12f;

            h.src = go.AddComponent<AudioSource>();
            h.src.clip = RotorClip(); h.src.loop = true; h.src.spatialBlend = 0f; h.src.volume = 0f; h.src.Play();
            return h;
        }

        static Light2D Nav(Transform parent, Vector2 local, Color c)
        {
            var l = LightKit.Make("Nav", parent, Light2D.LightType.Point);
            l.transform.localPosition = local; l.color = c; l.pointLightOuterRadius = 1.3f; l.intensity = 0.9f; l.falloffIntensity = 0.7f;
            var dot = Art.MakeSprite("bulb", l.transform, Art.Frame("glow", 0), Order.Overhead + 12, Art.Unlit);
            dot.color = new Color(c.r, c.g, c.b, 0.9f); dot.transform.localScale = Vector3.one * 0.18f;
            return l;
        }

        public void SetVolume(float v) { vol = v; }

        // pos = titik di tanah tepat di bawah heli; alt 0 = mendarat, 1 = terbang tinggi
        public void Set(Vector2 pos, float altitude, float angle, float volume)
        {
            ground = pos; alt = altitude; vol = volume;
            float scale = 1f + alt * 0.45f;
            Vector2 lift = new Vector2(0f, alt * 1.6f);
            body.position = pos + lift;
            body.rotation = Quaternion.Euler(0, 0, angle);
            body.localScale = Vector3.one * scale;
            Vector2 sh = new Vector2(alt * 2.2f, -alt * 2.6f) + new Vector2(0.15f, -0.2f);
            bodyShadow.position = pos + sh; bodyShadow.rotation = body.rotation;
            bodyShadow.localScale = Vector3.one * (1f - alt * 0.1f);
            rotorShadow.position = (Vector2)bodyShadow.position + (Vector2)(body.rotation * new Vector3(0.15f, 0, 0));
            rotorShadow.localScale = bodyShadow.localScale;
            shadowSr.color = new Color(0, 0, 0, Mathf.Lerp(0.5f, 0.2f, alt));
        }

        void Update()
        {
            float dt = Time.deltaTime;
            spin += dt * 1500f;
            rotor.localRotation = Quaternion.Euler(0, 0, spin);
            rotorShadow.rotation = Quaternion.Euler(0, 0, spin);
            sweep += dt;
            Vector2 fwd = body.right;
            Vector2 side = new Vector2(-fwd.y, fwd.x);
            search.transform.position = ground + fwd * (1.5f + alt * 2.5f) + side * Mathf.Sin(sweep * 1.3f) * (0.6f + alt * 2.2f);
            search.intensity = 1.2f + 0.3f * alt;
            bool blink = Mathf.Repeat(Time.time * 1.2f, 1f) < 0.12f;
            strobe.intensity = blink ? 1.4f : 0f;
            float nb = 0.6f + 0.3f * Mathf.Sin(Time.time * 3f);
            navR.intensity = nb; navG.intensity = nb;
            // volume mengikuti jarak ke kamera
            float d = CameraRig.I ? Vector2.Distance(CameraRig.I.Focus, body.position) : 0f;
            src.volume = Mathf.Clamp01(1f - d / 40f) * 0.8f * vol * (Settings.Master / 100f) * (Settings.Sfx / 100f);
            if (Player.I && Player.I.Evacuated) CameraRig.I.Shake(0.015f, 0.05f);
        }

        // suara rotor prosedural: noise rendah yang "dipukul" ~11 kali per detik
        static AudioClip cached;
        internal static void ResetStatics() { cached = null; }
        static AudioClip RotorClip()
        {
            if (cached) return cached;
            const int rate = 22050;
            int len = rate; // 1 detik, loop mulus (11 pukulan pas)
            var data = new float[len];
            var rnd = new System.Random(5);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float n = (float)(rnd.NextDouble() * 2 - 1);
                lp += (n - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.15f;
                float ph = (i * 11f / len) % 1f;
                float env = Mathf.Exp(-ph * 7f);
                float hum = Mathf.Sin(i * 2f * Mathf.PI * 44f / rate) * 0.15f; // turbin
                float whine = Mathf.Sin(i * 2f * Mathf.PI * 880f / rate) * 0.02f;
                data[i] = Mathf.Clamp(lp2 * 6f * (0.25f + env) + hum * (0.6f + env * 0.4f) + whine, -1f, 1f) * 0.8f;
            }
            cached = AudioClip.Create("heli_rotor", len, 1, rate, false);
            cached.SetData(data, 0);
            return cached;
        }
    }
}
