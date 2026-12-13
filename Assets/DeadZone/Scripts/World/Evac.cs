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

        float t, holdLeft, waveT;
        int stage; // 0 = awal, 1 = sisa <= 40 dtk (makin banyak), 2 = sisa <= 30 dtk sampai heli tiba (horde)
        Vector2 center, from, exitTo;
        RescueHeli heli;
        FlightPath path;
        float landYaw;
        int cue;

        const float CallRadius = 3.2f, BoardRadius = 3.4f, ArriveTime = 14f; // heli terlihat & menembak di 14 dtk terakhir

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
                    holdLeft -= dt; RadioTick();
                    Waves(dt);
                    SetTimer();
                    if (holdLeft <= ArriveTime) StartArrive();
                    break;

                case Phase.Arriving:
                    {
                        t += dt; holdLeft -= dt; Waves(dt); SetTimer(); RadioTick();
                        var p = path.At(t);
                        Vector2 pos = p, v = (Vector2)path.At(t + 0.05f) - pos;
                        // hidung: mengikuti laju saat datang, menghadap zombie saat menyisir, lalu lurus untuk mendarat
                        float fly = v.sqrMagnitude > 1e-5f ? Mathf.Atan2(v.y, v.x) * Mathf.Rad2Deg : landYaw;
                        Vector2 toPad = center + Vector2.down * 2f - pos;
                        float strafe = Mathf.SmoothStep(0f, 1f, (t - 2.6f) / 1.2f) * 0.72f;
                        float yaw = Mathf.LerpAngle(fly, Mathf.Atan2(toPad.y, toPad.x) * Mathf.Rad2Deg, strafe);
                        yaw = Mathf.LerpAngle(yaw, landYaw, Mathf.SmoothStep(0f, 1f, (t - 9.6f) / 1.6f));
                        heli.Fly(pos, p.z, yaw, dt);
                        heli.weapons = t > 1.7f; // begitu terlihat langsung menembak
                        Frame(pl, 1.3f, 0.3f);
                        if (cue == 0 && t > 1.9f) { cue = 1; HUD.I?.Banner("HELIKOPTER DATANG! TEMBAKAN BANTUAN!", UIKit.Green); AudioManager.I.Play("sfx_extraction_ready"); }
                        if (cue == 1 && t > 4.3f) { cue = 2; heli.Salvo(5); }
                        if (cue == 2 && t > 7.8f) { cue = 3; heli.Salvo(6); }
                        if (t >= ArriveTime)
                        {
                            phase = Phase.Landed;
                            CameraRig.I.Shake(0.12f, 0.35f);
                            HUD.I?.Banner("NAIK KE HELIKOPTER!", UIKit.Green);
                            Mission.I.objectiveOverride = "NAIK KE HELIKOPTER! (DEKATI PINTUNYA)";
                        }
                        break;
                    }

                case Phase.Landed:
                    heli.Fly(center, 0f, landYaw, dt);
                    Frame(pl, 1.15f, 0f);
                    Waves(dt);
                    if (dist < BoardRadius)
                    {
                        if (HUD.I) HUD.I.EvacTime = -1f; RadioBed(false);
                        AudioManager.I.PlayMusic("mus_victory", false, 0.6f);
                        phase = Phase.Boarding; t = 0f;
                        pl.Board(heli.Door(pl.transform.position));
                        AudioManager.I.Play("sfx_door_open", 0.9f);
                        HUD.I?.Banner("EVAKUASI BERHASIL!", UIKit.Green);
                        Mission.I.objectiveOverride = "EVAKUASI...";
                        Enemy.Noise(center, 30f);
                    }
                    break;

                case Phase.Boarding:
                    t += dt;
                    heli.Fly(center, 0f, landYaw, dt);
                    Frame(pl, 1.15f, 0f);
                    if ((pl && pl.Inside && Survivor.AllAboard && t > 0.9f) || t > 4f)
                    {
                        Survivor.HideAll();
                        AudioManager.I.Play("sfx_door_open", 0.7f);
                        phase = Phase.Leaving; t = 0f; cue = 0;
                        Vector2 d = (exitTo - center).normalized;
                        path = new FlightPath { keepEnd = true }.Add(0f, center, 0f).Add(0.9f, center, 0.8f).Add(2.5f, center + d * 1.4f, 4.6f)
                            .Add(4.2f, center + d * 11f, 7f).Add(6f, exitTo, 9f);
                        CameraRig.I.target = heli.Anchor; // kamera ikut helikopter
                    }
                    break;

                case Phase.Leaving:
                    {
                        t += dt;
                        var p = path.At(t);
                        Vector2 d = exitTo - center;
                        heli.Fly(p, p.z, Mathf.LerpAngle(landYaw, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, Mathf.SmoothStep(0f, 1f, (t - 1.1f) / 1.8f)), dt, 1f - Mathf.Clamp01((t - 4.2f) / 1.8f) * 0.8f);
                        heli.weapons = t < 4.6f;
                        View.WantZoom = 1.35f; View.Bias = Vector2.up * Mathf.Min(heli.Alt * 0.75f, 6.5f);
                        if (cue == 0 && t > 1.5f) { cue = 1; heli.Salvo(6); }
                        if (cue == 1 && t > 2.9f) { cue = 2; heli.Salvo(8); }
                        if (t >= path.End)
                        {
                            phase = Phase.Done;
                            Mission.I.objectiveOverride = null;
                            Mission.I.Extract();
                        }
                        break;
                    }
            }
        }

        // kamera mundur sedikit dan condong ke helikopter supaya aksinya terlihat
        void Frame(Player pl, float zoom, float lean)
        {
            View.WantZoom = zoom;
            if (!pl || lean <= 0f) return;
            Vector2 seen = heli.Ground + Vector2.up * heli.Alt * 0.55f - (Vector2)pl.transform.position;
            View.Bias = Vector2.ClampMagnitude(seen * lean, 3f);
        }

        void SetTimer()
        {
            float left = Mathf.Max(0f, holdLeft);
            if (HUD.I) HUD.I.EvacTime = left;
            int sec = Mathf.CeilToInt(left);
            Mission.I.objectiveOverride = "SURVIVE " + (sec / 60) + ":" + (sec % 60).ToString("00");
        }

        void OnDisable() { if (HUD.I) HUD.I.EvacTime = -1f; RadioBed(false); }

        // ---- obrolan radio selama menunggu helikopter: (sisa detik, pengirim, pesan); latar radio statis diputar berulang
        static readonly (float left, string who, string msg)[] Chatter = {
            (59f, "ALPHA 1", "BASE, INI ALPHA 1. ON COMING KE HELIPAD, ETA 60 DETIK."),
            (53f, "BASE", "ROGER ALPHA 1. LZ PANAS, ZOMBIE MENGEPUNG HELIPAD."),
            (46f, "ALPHA 1", "COPY. SURVIVOR, TAHAN POSISI DI LZ. KAMI DATANG!"),
            (38f, "BASE", "ALPHA 1, KOTA TERBAKAR. ASAP TEBAL DI ARAH TIMUR."),
            (30f, "ALPHA 1", "30 DETIK. MENYIAPKAN SENAPAN MESIN PINTU."),
            (21f, "ALPHA 1", "VISUAL KE ASAP KOTA. TERUS TEMBAK, JANGAN BERHENTI!"),
            (15f, "ALPHA 1", "ALPHA 1 MASUK AREA. MERUNDUK, KAMI MENEMBAK!"),
            (4f, "ALPHA 1", "TOUCHDOWN! NAIK SEKARANG, CEPAT!"),
        };
        int chat; AudioSource radioBed;
        void RadioTick()
        {
            if (chat < Chatter.Length && holdLeft <= Chatter[chat].left)
            {
                var c = Chatter[chat++]; HUD.I?.Radio(c.who, c.msg, c.who == "BASE" ? UIKit.Amber : UIKit.Green);
            }
            if (radioBed) radioBed.volume = Mathf.MoveTowards(radioBed.volume, RadioBedVol, Time.deltaTime * 0.2f);
        }
        void LateUpdate()
        {   // latar radio ikut berhenti saat game dijeda / selesai
            if (!radioBed) return;
            bool run = Time.timeScale > 0f && Game.I && Game.I.State == GameState.Playing;
            if (!run && radioBed.isPlaying) radioBed.Pause(); else if (run && !radioBed.isPlaying) radioBed.UnPause();
        }
        static float RadioBedVol => 0.22f * Settings.Master / 100f * Settings.Sfx / 100f;
        void RadioBed(bool on)
        {
            if (on && !radioBed)
            {
                var clip = AudioManager.I ? AudioManager.I.Clip("amb_radio_chatter") : null; if (!clip) return;
                radioBed = gameObject.AddComponent<AudioSource>(); radioBed.clip = clip; radioBed.loop = true; radioBed.playOnAwake = false; radioBed.spatialBlend = 0f; radioBed.volume = 0f; radioBed.Play();
            }
            else if (!on && radioBed) { Destroy(radioBed); radioBed = null; HUD.I?.RadioClear(); }
        }

        void StartHold()
        {
            chat = 0; RadioBed(true);
            phase = Phase.Holding;
            holdLeft = Balance.EvacHold; // total sampai helikopter mendarat (heli datang & menembak di 14 dtk terakhir)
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
            // datang rendah & cepat, menyisir zombie dari sisi utara helipad, berbalik, lalu turun mendarat
            float s = from.x >= center.x ? 1f : -1f;
            landYaw = s > 0 ? 0f : 180f; cue = 0;
            path = new FlightPath { keepStart = true }
                .Add(0f, from, 8.5f)
                .Add(3.2f, center + new Vector2(s * 9f, 2f), 4.6f)
                .Add(5.2f, center + new Vector2(s * 3.4f, 2.2f), 3.9f)
                .Add(7.2f, center + new Vector2(-s * 4.2f, 1.8f), 3.9f)
                .Add(9f, center + new Vector2(-s * 6.5f, 0.6f), 4f)
                .Add(10.8f, center + new Vector2(-s * 2.8f, 0.2f), 3.6f)
                .Add(12.4f, center, 2.2f)
                .Add(ArriveTime, center, 0f);
            heli.Fly(from, 8.5f, Mathf.Atan2(center.y - from.y, center.x - from.x) * Mathf.Rad2Deg, 0f);
            HUD.I?.Toast("SUARA ROTOR TERDENGAR...", UIKit.Amber);
        }

        // gelombang zombie keluar dari pintu bangunan di sekeliling lapangan helipad
        void Waves(float dt)
        {
            int m = Mission.I ? Mathf.Max(1, Mission.I.number) : 1;
            // eskalasi: sisa 40 dtk -> zombie makin banyak, sisa 30 dtk sampai heli tiba -> horde
            int want = holdLeft <= 30f ? 2 : holdLeft <= 40f ? 1 : 0;
            if (want > stage)
            {
                stage = want;
                if (stage == 1) { HUD.I?.Banner("ZOMBIE SEMAKIN BANYAK!", UIKit.Amber); Burst(11, m); }
                else { HUD.I?.Warning(); Burst(18, m); CameraRig.I.Shake(0.25f, 0.8f); }
                AudioManager.I.Play("sfx_tank_roar", 0.8f, 0.05f);
                Enemy.Noise(center, 30f);
            }
            waveT -= dt;
            if (waveT > 0) return;
            float prog = Mathf.Clamp01(1f - holdLeft / Mathf.Max(1f, Balance.EvacHold));
            float baseT = stage == 2 ? 0.27f : stage == 1 ? 0.42f : Mathf.Lerp(0.85f, 0.58f, prog);
            waveT = baseT / (1f + 0.1f * (m - 1));
            int alive = 0;
            foreach (var e in Enemy.Alive) if (e.Active) alive++;
            if (alive > 58 + 5 * m + 15 * stage) return;
            int n = stage == 2 ? Random.Range(3, 5) : stage == 1 ? Random.Range(2, 4) : Random.Range(1, 3);
            SpawnSome(n);
        }

        void Burst(int n, int m) { SpawnSome(n + m); }

        void SpawnSome(int n)
        {
            for (int i = 0; i < n; i++)
            {
                float r = Random.value;
                float tk = stage == 2 ? 0.1f : 0.06f, rn = stage == 2 ? 0.65f : stage == 1 ? 0.6f : 0.55f;
                var def = r < tk ? Balance.Tank : r < tk + 0.1f ? Balance.Bloater : r < tk + 0.24f ? Balance.Crawler : r < rn ? Balance.Runner : Balance.Walker;
                if (!SpawnDoors.Spawn(def, center, 5f, 26f, out _)) return;
            }
        }
    }
}
