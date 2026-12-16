using UnityEngine;

namespace DeadZone
{
    // Versi 3D zombie: Body3D dengan gaya gerak per jenis (walker terhuyung dengan tangan menjulur, runner berlari kalap,
    // tank membungkuk berat, bloater gendut berayun, crawler merayap tengkurap), ancang-ancang & cakaran, makan mayat,
    // tersentak saat tertembak, roboh (telentang / tersungkur / lutut lemas ke samping), lalu dibekukan jadi mayat 3D.
    public partial class Enemy
    {
        Body3D z3; float yawZ = -999f, hitZ; bool posed, flat = true; // posed = sudah pernah dipose sejak lahir; flat = gambar 2D lama sedang dipakai
        bool Use3D => z3 != null && Body3DKit.On;

        void Create3D()
        {
            if (!Body3DKit.Actors3D) return; // gambar lama (lihat Body3DKit.Actors3D)
            z3 = new Body3D(transform, "Body3D");
            z3.Show(false);
        }

        void Init3D()
        {
            if (z3 == null) return;
            z3.Build(Body3DKit.Zombie(def.id, SkinIndex()));
            z3.root.localScale = Vector3.one; yawZ = -999f; hitZ = 0f; posed = false;
            z3.Show(false);
        }

        void Hit3D() { hitZ = 1f; }

        // nomor skin sprite lama (v3/zs_<jenis>_<n>_...): model 3D memakai penampilan yang sama persis
        int SkinIndex()
        {
            if (skin)
            {
                var m = System.Text.RegularExpressions.Regex.Match(skin.name, @"zs_[a-z]+_(\d+)");
                if (m.Success && int.TryParse(m.Groups[1].Value, out int n)) return n;
            }
            return Random.Range(0, Body3DKit.ZombieCount(def.id));
        }

        void Drive3D(float dt)
        {
            if (z3 == null) return;
            bool on = Body3DKit.On && gameObject.activeSelf && !(state == S.Dead && corpsed);
            z3.Show(on && sr.color.a > 0.35f); // menunggu di balik pintu / memudar: belum terlihat
            // selama model 3D dipakai, gambar 2D lama (tak terlihat) beserta pengatur arah & urutannya dimatikan
            if (flat == Body3DKit.On) { flat = !flat; sr.enabled = bb.enabled = sorter.enabled = flat; }
            if (!flat && flashSr.enabled) flashSr.enabled = false;
            if (!on) return;
            var d = z3.dim; float time = Time.time + gaitSeed;
            bool runner = def.id == "runner", tank = def.id == "tank", crawler = def.id == "crawler", bloater = def.id == "bloater";
            hitZ = Mathf.MoveTowards(hitZ, 0f, dt * 5f);

            // arah hadap: arah lari, atau ke pemain saat menyerang, atau arah terakhir
            Vector2 vel = rb && rb.simulated ? rb.linearVelocity : Vector2.zero; Vector2 want = faceDir;
            if (vel.sqrMagnitude > 0.04f && state != S.Dead) want = vel;
            if ((state == S.WindUp || state == S.Strike || state == S.Recover) && Player.I) want = (Vector2)Player.I.transform.position - (Vector2)transform.position;
            if (state == S.Dormant && feeding) want = feedAt - (Vector2)transform.position;
            if (state == S.Emerge && exitDir != Vector2.zero) want = exitDir;
            if (wire) want = wireFace;
            if (want.sqrMagnitude < 1e-4f) want = Vector2.right;
            float wy = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
            if (state != S.Dead) yawZ = yawZ < -900f ? wy : Mathf.MoveTowardsAngle(yawZ, wy, dt * (runner ? 540f : 300f));
            float yr = yawZ * Mathf.Deg2Rad; var face = new Vector2(Mathf.Cos(yr), Mathf.Sin(yr));
            Vector2 feet = visual.position;
            // jauh di luar layar: tetap bergerak, menyerang & berputar, hanya tulangnya yang tidak perlu dipose. Yang mati selalu dipose (dibekukan jadi mayat)
            if (posed && state != S.Dead && CameraRig.OffScreen(feet)) return;
            posed = true;

            float spd = vel.magnitude, pace = Mathf.Clamp01(spd / Mathf.Max(0.1f, def.speed));
            bool moving = (state == S.Chase || state == S.Dormant) && spd > 0.12f;
            float ph = animPh, mv = moving ? (runner ? 1.45f : tank ? 0.8f : 0.75f) * Mathf.Max(0.5f, pace) : 0f;
            float stag = (Mathf.PerlinNoise(time * 0.7f, 3.1f) - 0.5f) * (runner ? 8f : 16f);

            // ---- pose dasar per jenis
            float hipY = d.hip, fall = 0f, side = 0f, lift = 0f, spineP = 10f, spineR = stag * 0.4f, headP = -10f, headR = stag * 0.8f;
            float armUp = -70f, armOut = 10f, elbow = -15f, armSwing = 0f;
            if (runner) { spineP = 22f + 6f * pace; armUp = -20f; armSwing = 60f; elbow = -70f; armOut = 18f; }
            else if (tank) { spineP = 28f; armUp = -15f; armOut = 28f; elbow = -25f; armSwing = 18f; headP = -30f; }
            else if (bloater) { spineP = 2f; armUp = -40f; armOut = 40f; elbow = -20f; armSwing = 12f; spineR += Mathf.Sin(ph) * 6f; }
            else { spineP = 14f + d.H * 2f; armUp = -78f + Mathf.Sin(time * 2.3f) * 8f; armOut = 6f; elbow = -12f; armSwing = 10f; }
            if (!moving) { armSwing *= 0.3f; spineP *= 0.7f; }

            float legA = runner ? 1.5f : 1f;
            Vector3 thL = Vector3.zero, thR = Vector3.zero; float knL = 0f, knR = 0f;
            void Legs(float p, float amp, ref Vector3 th, ref float kn)
            {
                float sw = -Mathf.Sin(p) * amp * Mathf.Min(1f, mv * 1.1f);
                th = new Vector3(sw, 0, 0); kn = (Mathf.Max(0f, Mathf.Cos(p)) * (runner ? 70f : 35f) + 5f) * Mathf.Min(1f, mv) + 4f;
            }
            Legs(ph, 28f * legA, ref thL, ref knL); Legs(ph + Mathf.PI, 28f * legA, ref thR, ref knR);
            if (!runner && moving) { knL *= 0.6f; knR *= 0.6f; thR.x *= 0.7f; } // menyeret satu kaki
            float bob = moving ? Mathf.Abs(Mathf.Cos(ph)) * (runner ? 0.06f : 0.035f) : 0f;
            float aL = armUp + Mathf.Sin(ph) * armSwing, aR = armUp - Mathf.Sin(ph) * armSwing, eL = elbow, eR = elbow;
            if (!runner) { aL += Mathf.Sin(time * 3.1f) * 5f; aR += Mathf.Sin(time * 2.7f + 1f) * 5f; }

            // ---- serangan: ancang-ancang (lengan terangkat, badan mundur) lalu menerjang & mencakar
            if (state == S.WindUp)
            {
                float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.windup));
                aL = Mathf.Lerp(aL, -165f, k); aR = Mathf.Lerp(aR, -150f, k); eL = eR = -30f * k; spineP = Mathf.Lerp(spineP, -10f, k); headP = Mathf.Lerp(headP, -25f, k);
            }
            else if (state == S.Strike || state == S.Recover)
            {
                float k = 1f - Mathf.Clamp01(t / Mathf.Max(0.01f, def.recover)), s = state == S.Strike ? 1f : 1f - k;
                aL = Mathf.Lerp(-165f, -45f, Mathf.Clamp01(k * 2.5f)); aR = Mathf.Lerp(-150f, -35f, Mathf.Clamp01(k * 2.2f)); eL = eR = -20f;
                spineP = Mathf.Lerp(-10f, 32f, Mathf.Clamp01(k * 3f)) * (0.5f + 0.5f * s); headP = 5f;
            }
            else if (state == S.Dormant && feeding)
            {   // berlutut membungkuk di atas mayat, mengunyah
                float chew = Mathf.Sin(Time.time * 9f + gaitSeed);
                hipY = d.hip * 0.45f; thL = thR = new Vector3(-85f, 0, 0); knL = knR = 140f; spineP = 55f + chew * 4f; headP = 10f + chew * 10f;
                aL = -40f + chew * 10f; aR = -50f - chew * 10f; eL = eR = -40f; mv = 0f; bob = 0f;
            }

            if (hurtAnimT > 0f || hitZ > 0f) { float h = Mathf.Max(hitZ, Mathf.Clamp01(hurtAnimT * 4f)); spineP -= 16f * h; headP -= 14f * h; }

            // ---- crawler: tengkurap, menarik badan dengan kedua lengan bergantian
            if (crawler)
            {
                fall = 78f; hipY = 0.13f; lift = 0f;
                float pull = moving ? Mathf.Sin(ph) : Mathf.Sin(time * 1.5f) * 0.2f;
                aL = -150f + pull * 40f; aR = -150f - pull * 40f; eL = -10f - Mathf.Max(0f, pull) * 50f; eR = -10f - Mathf.Max(0f, -pull) * 50f;
                armOut = 25f; spineP = -8f; headP = -55f; thL = new Vector3(8f, 0, -6f); thR = new Vector3(4f, 0, 6f); knL = 10f + pull * 15f; knR = 10f - pull * 15f; bob = 0f;
            }

            if (wire && !crawler && state == S.Chase) { WirePose(ref fall, ref side, ref lift, ref spineP, ref spineR, ref headP, ref headR, ref aL, ref aR, ref eL, ref eR, ref armOut, ref thL, ref thR, ref knL, ref knR); mv = 0f; bob = 0f; }

            // ---- mati: tersentak -> lutut lemas -> jatuh makin cepat -> menghantam tanah & memantul kecil
            if (state == S.Dead)
            {
                float T = deathT / (tank ? 1.35f : 1f), a1 = deathStyle == 2 ? 0.44f : 0.22f, a2 = a1 + (deathStyle == 2 ? 0.3f : 0.34f);
                float g = T < a1 ? 0f : T < a2 ? Mathf.Pow((T - a1) / (a2 - a1), 2f) : 1f;
                float bounce = T > a2 ? Mathf.Exp(-(T - a2) * 9f) * Mathf.Abs(Mathf.Sin((T - a2) * 20f)) * 5f : 0f;
                float jolt = T < 0.09f ? Mathf.Sin(T / 0.09f * 1.57f) : Mathf.Max(0f, 1f - (T - 0.09f) * 6f);
                float sgn = deathStyle == 1 ? 1f : -1f; // 1 = tersungkur ke depan, lainnya telentang
                if (crawler) { g = 1f; bounce = 0f; jolt = 0f; }
                if (deathStyle == 2 && !crawler)
                {   // lutut lemas: jongkok dulu lalu ambruk ke samping
                    float kneel = Mathf.Clamp01(T / a1);
                    hipY = Mathf.Lerp(d.hip, d.hip * 0.5f, kneel); thL = thR = new Vector3(-60f * kneel, 0, 0); knL = knR = 110f * kneel;
                    side = (gaitSeed % 2f < 1f ? 1f : -1f) * (deathAng * g - bounce);
                }
                else fall = crawler ? 78f : sgn * (deathAng * g - bounce) - jolt * 12f * sgn;
                spineP = (deathStyle == 1 ? 10f : -15f) * g + jolt * -14f; headP = deathStyle == 1 ? -30f * g : 25f * g;
                aL = Mathf.Lerp(aL, deathStyle == 1 ? -170f : -10f, g); aR = Mathf.Lerp(aR, deathStyle == 1 ? -160f : -30f, g); armOut = Mathf.Lerp(armOut, 55f, g); eL = eR = -25f;
                if (deathStyle != 2) { thL = new Vector3(-8f * g, 0, -6f * g); thR = new Vector3(-20f * g, 0, 8f * g); knL = 12f * g; knR = 30f * g; }
                mv = 0f; bob = 0f;
            }

            if (state == S.Dead && draped) DrapePose(z3, ref hipY, ref fall, ref side, ref lift, ref spineP, ref spineR, ref headP, ref headR, ref aL, ref aR, ref eL, ref eR, ref armOut, ref thL, ref thR, ref knL, ref knR);

            // ---- muncul dari tanah (tanpa pintu): naik perlahan
            float rise = state == S.Emerge && exitDir == Vector2.zero ? Mathf.Clamp01(1f - t / 0.5f) : 1f;
            z3.root.localScale = new Vector3(1f, 1f, 1f) * Mathf.Lerp(0.35f, 1f, rise);
            if (rise < 1f) lift = -(1f - rise) * 0.02f;

            z3.Place(feet, face, 0f, fall, side, lift);
            z3.hips.localPosition = new Vector3(0, hipY - bob, 0);
            z3.hips.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(ph) * (bloater ? 7f : 3f) * Mathf.Min(1f, mv));
            z3.spine.localRotation = Quaternion.Euler(spineP + d.H * 0f + (tank ? 0f : 0f) + (z3.spec.hunch * 30f), 0, spineR);
            z3.head.localRotation = Quaternion.Euler(headP, Mathf.Sin(time * 1.3f) * 12f, headR);
            z3.upL.localRotation = Quaternion.Euler(aL, 0, -armOut); z3.upR.localRotation = Quaternion.Euler(aR, 0, armOut);
            z3.foL.localRotation = Quaternion.Euler(eL, 0, 0); z3.foR.localRotation = Quaternion.Euler(eR, 0, 0);
            z3.haL.localRotation = z3.haR.localRotation = Quaternion.Euler(-15f, 0, 0);
            z3.thL.localRotation = Quaternion.Euler(thL); z3.thR.localRotation = Quaternion.Euler(thR);
            z3.shnL.localRotation = Quaternion.Euler(knL, 0, 0); z3.shnR.localRotation = Quaternion.Euler(knR, 0, 0);
            z3.ftL.localRotation = Quaternion.Euler(-(thL.x + knL) * 0.7f, 0, 0); z3.ftR.localRotation = Quaternion.Euler(-(thR.x + knR) * 0.7f, 0, 0);
        }

        // badan 3D dibekukan jadi mayat di tanah
        bool Corpse3DNow()
        {
            if (!Use3D) return false;
            Corpse3D.Make(z3, Level.I ? Level.I.transform : transform.parent, draped);
            z3.Show(false);
            return true;
        }
    }
}
