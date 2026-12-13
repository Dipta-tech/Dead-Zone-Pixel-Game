using UnityEngine;

namespace DeadZone
{
    // Boss mutan 3D: Body3D (Body3DKit.Mutant) diperbesar ~2,5x, digerakkan dari klip animasi yang sedang diputar
    // (gambar sprite tetap jalan tersembunyi supaya waktu serangan, hentakan langkah, dll. tidak berubah):
    // berjalan berat, mengaum (dada membusung, lengan terbuka), ancang-ancang & pukulan tangan kanan, angkat dua
    // tangan lalu menghantam tanah, menerjang lari, melompat (kaki ditekuk), kejang lalu ambruk tersungkur & memantul.
    public partial class Boss
    {
        Body3D b3; float yaw3 = -999f, runPh;
        const float Scale3 = 2.5f;
        bool On3 => b3 != null && Body3DKit.On;

        void Create3D()
        {
            if (!Body3DKit.Actors3D) return; // gambar lama (lihat Body3DKit.Actors3D)
            b3 = new Body3D(transform, "Boss3D");
            b3.Build(Body3DKit.Mutant());
            b3.SetOrder(Order.Boss);
            b3.root.localScale = Vector3.one * Scale3;
            b3.Show(false);
        }

        // titik di badan 3D (ruang dunia) atau null bila tidak 3D
        Vector3? MouthWorld()
        {
            if (!On3 || !b3.Shown) return null;
            var d = b3.dim; return b3.head.TransformPoint(new Vector3(0, d.neck + d.head * 0.25f, d.head * 0.6f));
        }
        // pangkal tentakel di punggung (dipakai AlienLegs)
        public Vector3? TentacleRoot(float rad)
        {
            if (!On3 || !b3.Shown) return null;
            var d = b3.dim; float w = d.sw, dp = 0.19f * d.bulk;
            return b3.spine.TransformPoint(new Vector3(Mathf.Cos(rad) * w * 0.8f, d.torso * (0.72f + 0.12f * Mathf.Sin(rad)), -dp * 0.6f));
        }

        void Drive3D(float dt)
        {
            if (b3 == null) return;
            bool on = Body3DKit.On && gameObject.activeInHierarchy;
            b3.Show(on && sr.color.a > 0.04f);
            if (Body3DKit.On) { sr.enabled = false; flashSr.enabled = false; if (glowSr) glowSr.enabled = false; }
            if (!on) return;
            var d = b3.dim;
            float time = Time.time;

            // arah hadap
            Vector2 want = state == S.Charging ? lockedDir : face;
            if (want.sqrMagnitude < 1e-4f) want = Vector2.left;
            float wy = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
            if (state != S.Dead) yaw3 = yaw3 < -900f ? wy : Mathf.MoveTowardsAngle(yaw3, wy, dt * (state == S.Charging ? 600f : 220f));
            float yr = yaw3 * Mathf.Deg2Rad; var fdir = new Vector2(Mathf.Cos(yr), Mathf.Sin(yr));

            // klip yang sedang diputar & kemajuannya (0..1)
            var fr = anim.frames; int idx = fr != null ? System.Array.IndexOf(fr, sr.sprite) : -1;
            float k = fr != null && fr.Length > 1 && idx >= 0 ? idx / (float)(fr.Length - 1) : 0f;
            bool walk = fr == Walk, charge = fr == Charge || state == S.Charging, roar = fr == Roar, wind = fr == Wind, hit = fr == Hit, sWind = fr == SlamWind, sHit = fr == SlamHit, death = state == S.Dead;
            float spd = rb && rb.simulated ? rb.linearVelocity.magnitude : 0f;

            // ---- pose dasar: membungkuk berat, lutut sedikit ditekuk, lengan menggantung, bernapas
            float hipY = d.hip * 0.93f, spineP = 18f + Mathf.Sin(time * 1.6f) * 3f, spineY = 0f, spineR = 0f, headP = -22f, headY = Mathf.Sin(time * 0.9f) * 10f;
            float aL = -18f, aR = -18f, oL = 26f, oR = 26f, eL = -35f, eR = -35f, fall = 0f, side = 0f;
            Vector3 thL = new Vector3(-14f, 0, -6f), thR = new Vector3(-14f, 0, 6f); float knL = 28f, knR = 28f;

            if (walk || charge)
            {
                float ph;
                if (walk && idx >= 0) ph = k * Mathf.PI * 2f; else { runPh += dt * Mathf.Clamp(spd, 2f, 12f) * 0.9f; ph = runPh; }
                float amp = charge ? 40f : 26f, s = Mathf.Sin(ph);
                thL = new Vector3(-14f - s * amp, 0, -6f); thR = new Vector3(-14f + s * amp, 0, 6f);
                knL = 25f + Mathf.Max(0f, Mathf.Cos(ph)) * (charge ? 75f : 45f); knR = 25f + Mathf.Max(0f, -Mathf.Cos(ph)) * (charge ? 75f : 45f);
                hipY -= Mathf.Abs(Mathf.Cos(ph)) * d.hip * 0.04f;
                spineR = s * 5f; spineY = s * 8f;
                if (charge) { spineP = 48f; headP = -45f; aL = 40f + s * 20f; aR = 40f - s * 20f; oL = oR = 35f; eL = eR = -50f; } // menunduk menyeruduk, lengan ke belakang
                else { aL = -18f + s * 22f; aR = -18f - s * 22f; }
            }
            if (roar)
            {   // mengaum: dada membusung, kepala mendongak, lengan terbuka lebar, gemetar
                float sh = Mathf.Sin(time * 40f) * 2f, r = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, k * 3f));
                spineP = Mathf.Lerp(spineP, -12f, r); headP = Mathf.Lerp(headP, -42f + sh, r);
                aL = aR = Mathf.Lerp(-18f, -70f, r); oL = oR = Mathf.Lerp(26f, 75f, r); eL = eR = -55f + sh; spineR = sh;
            }
            if (wind)
            {   // ancang-ancang: tangan kanan ditarik ke belakang, badan memutar
                aR = Mathf.Lerp(-18f, 70f, k); eR = Mathf.Lerp(-35f, -110f, k); oR = 30f; aL = Mathf.Lerp(-18f, -55f, k); eL = -60f;
                spineY = -28f * k; spineP = Mathf.Lerp(18f, 8f, k); headP = -30f;
            }
            if (hit)
            {   // pukulan: tangan kanan menghantam ke depan
                float p = Mathf.Clamp01(k * 3f);
                aR = Mathf.Lerp(70f, -95f, p); eR = Mathf.Lerp(-110f, -8f, p); oR = 15f; aL = -40f; eL = -50f;
                spineY = Mathf.Lerp(-28f, 30f, p); spineP = Mathf.Lerp(8f, 40f, p); headP = -35f;
                thL.x -= 18f * p; knR += 15f * p;
            }
            if (sWind)
            {   // dua tangan terangkat tinggi
                float p = Mathf.SmoothStep(0f, 1f, k);
                aL = aR = Mathf.Lerp(-18f, -170f, p); oL = oR = Mathf.Lerp(26f, 18f, p); eL = eR = -40f;
                spineP = Mathf.Lerp(18f, -14f, p); headP = Mathf.Lerp(-22f, -35f, p);
            }
            if (sHit)
            {   // menghantam tanah: badan membungkuk dalam, jongkok
                float p = Mathf.Clamp01(k * 3.5f);
                aL = aR = Mathf.Lerp(-170f, -55f, p); eL = eR = -15f; oL = oR = 20f;
                spineP = Mathf.Lerp(-14f, 62f, p); headP = -50f; hipY = Mathf.Lerp(d.hip * 0.93f, d.hip * 0.68f, p);
                thL = new Vector3(Mathf.Lerp(-14f, -55f, p), 0, -14f); thR = new Vector3(Mathf.Lerp(-14f, -55f, p), 0, 14f); knL = knR = Mathf.Lerp(28f, 95f, p);
            }
            if (Air > 0.05f && !death)
            {   // melompat: kaki ditekuk, lengan di atas kepala
                thL = new Vector3(-60f, 0, -10f); thR = new Vector3(-50f, 0, 10f); knL = knR = 100f;
                aL = aR = -150f; oL = oR = 30f; eL = eR = -30f; spineP = 5f;
            }
            if (flashT > 0f && !death) { float h = Mathf.Clamp01(flashT * 8f); spineP -= 6f * h; headP -= 8f * h; }

            // ---- mati: kejang -> lutut patah -> ambruk tersungkur -> memantul sekali lalu diam
            if (death)
            {
                float i = Mathf.Max(0, idx), g;
                if (deadStage < 2) g = i < 5 ? 0f : Mathf.Pow(Mathf.Clamp01((i - 5f) / 4f), 2f);
                else g = 1f;
                float bounce = deadStage == 2 ? Mathf.Exp(-deadT * 7f) * Mathf.Abs(Mathf.Sin(deadT * 18f)) * 6f : 0f;
                float twitch = deadStage < 2 && i < 6 ? (Mathf.PerlinNoise(time * 13f, 3.7f) - 0.5f) * 14f : 0f;
                spineR = twitch; headY = twitch * 2f;
                if (i < 5 && deadStage < 2) { spineP = -18f; headP = -50f; aL = aR = -60f; oL = oR = 60f; eL = eR = -70f; } // tersentak ke belakang
                else
                {
                    fall = 84f * g - bounce; hipY = Mathf.Lerp(d.hip * 0.93f, d.hip * 0.55f, g);
                    thL = new Vector3(-50f * (1f - g) - 5f, 0, -10f); thR = new Vector3(-40f * (1f - g) - 10f, 0, 12f); knL = knR = Mathf.Lerp(90f, 20f, g);
                    aL = Mathf.Lerp(-60f, -165f, g); aR = Mathf.Lerp(-60f, -120f, g); oL = 40f; oR = 55f; eL = eR = -20f; spineP = 10f * g; headP = Mathf.Lerp(-30f, 10f, g);
                }
            }

            // ---- tempatkan & tekuk sendi
            float sq = stompK * stompK * 0.035f, appear = state == S.Intro ? Mathf.Clamp01(sr.color.a * 1.2f) : 1f;
            b3.root.localScale = new Vector3(1f + sq * 0.6f, 1f - sq, 1f + sq * 0.6f) * Scale3 * Mathf.Lerp(0.55f, 1f, appear);
            Vector2 feet = visual.position;
            b3.Place(feet, fdir, 0f, fall, side, Air);
            b3.hips.localPosition = new Vector3(0, hipY, 0);
            b3.hips.localRotation = Quaternion.Euler(0, -spineY * 0.4f, 0);
            b3.spine.localRotation = Quaternion.Euler(spineP + b3.spec.hunch * 30f, spineY, spineR);
            b3.head.localRotation = Quaternion.Euler(headP, headY, 0f);
            b3.upL.localRotation = Quaternion.Euler(aL, 0, -oL); b3.upR.localRotation = Quaternion.Euler(aR, 0, oR);
            b3.foL.localRotation = Quaternion.Euler(eL, 0, 0); b3.foR.localRotation = Quaternion.Euler(eR, 0, 0);
            b3.haL.localRotation = b3.haR.localRotation = Quaternion.Euler(-20f, 0, 0);
            b3.thL.localRotation = Quaternion.Euler(thL); b3.thR.localRotation = Quaternion.Euler(thR);
            b3.shnL.localRotation = Quaternion.Euler(knL, 0, 0); b3.shnR.localRotation = Quaternion.Euler(knR, 0, 0);
            b3.ftL.localRotation = Quaternion.Euler(-(thL.x + knL) * 0.7f, 0, 0); b3.ftR.localRotation = Quaternion.Euler(-(thR.x + knR) * 0.7f, 0, 0);

            // cahaya mata mengikuti kepala 3D
            if (eyeGlow) eyeGlow.transform.position = b3.head.TransformPoint(new Vector3(0, d.neck + d.head * 0.55f, d.head * 0.9f));
        }
    }
}
