using UnityEngine;

namespace DeadZone
{
    // Versi 3D rangka tentara (pemain, Commander, survivor): Body3D digerakkan oleh SoldierMotion yang sama dengan rangka
    // sprite (fase langkah, recoil, reload, ganti senjata, lempar granat, melambai). Titik moncong / lensa senter / pivot
    // laras diambil dari senjata 3D supaya peluru & cahaya keluar tepat dari laras yang terlihat.
    public partial class SoldierRig
    {
        Body3D b3; float yaw3 = -999f, legYaw, dead3, muz3T; Vector2 vel3;
        SpriteRenderer muz3, lens3, flare3; float lampOn3;
        public bool Is3D => b3 != null && Body3DKit.On;
        public Transform GunNode => b3 != null ? b3.gun : null; // simpul senjata 3D di tangan (cutscene: mesh diganti linggis)

        // dipanggil pemain & survivor (bukan tokoh cutscene)
        public void Enable3D()
        {
            if (b3 != null || !Body3DKit.Actors3D) return; // gambar lama (lihat Body3DKit.Actors3D)
            b3 = new Body3D(transform.parent, "Body3D");
            b3.Build(Body3DKit.Soldier(look.name));
            b3.SetGun(noGun ? (WeaponId?)null : motion.weapon);
            b3.Show(false);
            muz3 = Art.MakeSprite("muzzle3D", transform.parent, null, 40, Art.Additive); muz3.enabled = false;
            flare3 = Art.MakeSprite("flare3D", transform.parent, Art.SoftGlow, 41, Art.Additive); flare3.enabled = false;
            lens3 = Art.MakeSprite("lens3D", transform.parent, Art.SoftGlow, 42, Art.Additive); lens3.enabled = false;
        }

        void Shoot3D(Sprite s, float k)
        {
            if (b3 == null) return;
            muz3.sprite = s; muz3T = FlashTime; muz3.color = Color.white;
            muz3.transform.localScale = new Vector3(k, Random.value < 0.5f ? k : -k, 1f);
        }
        void Lamp3D(bool vis, float on) { lampOn3 = vis ? on : 0f; }

        Gun3D.Info GunInfo => Gun3D.Of(motion.weapon);
        Vector3 GunPoint(Vector3 local) => b3.gun.TransformPoint(local);

        void Drive3D(float dt, Vector2 aimGround, Vector2 vel)
        {
            if (b3 == null || !Body3DKit.On) return;
            var p = motion.pose; var d = b3.dim; var gi = GunInfo;
            Vector2 feet = transform.position; vel3 = vel;
            // arah hadap: ke titik bidik saat membidik, ke arah jalan saat santai
            Vector2 aimDir = aimGround - feet; float speed = vel.magnitude;
            Vector2 want = (!motion.aiming && speed > 0.4f) || aimDir.sqrMagnitude < 0.04f ? (speed > 0.2f ? vel : (Left ? Vector2.left : Vector2.right)) : aimDir;
            float wy = Mathf.Atan2(want.y, want.x) * Mathf.Rad2Deg;
            yaw3 = yaw3 < -900f ? wy : Mathf.MoveTowardsAngle(yaw3, wy, dt * 720f);
            float yr = yaw3 * Mathf.Deg2Rad; var face = new Vector2(Mathf.Cos(yr), Mathf.Sin(yr));
            // kaki mengikuti arah jalan (menyamping / mundur), badan tetap ke arah bidik
            float lw = 0f;
            if (speed > 0.3f)
            {
                float dv = Mathf.DeltaAngle(yaw3, Mathf.Atan2(vel.y, vel.x) * Mathf.Rad2Deg);
                if (Mathf.Abs(dv) > 110f) dv = Mathf.DeltaAngle(0f, dv + 180f); // mundur: kaki tetap menghadap depan
                lw = Mathf.Clamp(dv, -60f, 60f);
            }
            legYaw = Mathf.LerpAngle(legYaw, lw, 1f - Mathf.Exp(-10f * dt));
            b3.Place(feet, face);

            float mv = Mathf.Min(p.move, 1.5f), ph = p.phase, run = Mathf.Clamp01(p.move - 1f) * 2f;
            float bob = mv > 0f ? Mathf.Abs(Mathf.Cos(ph)) * 0.035f * mv : 0f;
            b3.hips.localPosition = new Vector3(0, d.hip - bob + (mv > 0 ? 0.02f : 0f), 0);
            b3.hips.localRotation = Quaternion.Euler(0, -legYaw, Mathf.Sin(ph) * 3f * mv); // putaran lokal +y = searah jarum jam di peta
            float breathe = Mathf.Sin(p.time * 1.9f) * 1.2f, lean = 4f * mv + 6f * run - 12f * p.hurt;
            b3.spine.localRotation = Quaternion.Euler(lean + breathe, legYaw, -Mathf.Sin(ph) * 3f * mv);
            b3.head.localRotation = Quaternion.Euler(-lean * 0.5f - 6f * p.hurt, 0, 0);
            Leg(b3.thL, b3.shnL, b3.ftL, ph, mv);
            Leg(b3.thR, b3.shnR, b3.ftR, ph + Mathf.PI, mv);

            // ---- senjata: bidik (setinggi bahu, popor di bahu) <-> diturunkan; recoil, reload, ganti senjata
            bool hasGun = !noGun;
            b3.gun.gameObject.SetActive(hasGun);
            float rd = p.ready, k = p.kick * motion.Hold.kick * 9f, swap = p.swap;
            Vector3 aimPos = gi.pistol ? new Vector3(0.02f, d.torso * 0.86f, 0.34f * d.H / 1.62f) : new Vector3(d.sw * 0.45f, d.torso * 0.84f, -gi.stock.z * 0.85f);
            Vector3 lowPos = gi.pistol ? new Vector3(0.06f, d.torso * 0.45f, 0.22f) : new Vector3(d.sw * 0.5f, d.torso * 0.55f, 0.12f);
            float pitch = Mathf.Lerp(gi.pistol ? 55f : 38f, 0f, rd) - k * 9f + 60f * swap;
            float roll = 0f; Vector3 pos = Vector3.Lerp(lowPos, aimPos, rd) + new Vector3(0, 0, -k * 0.05f);
            if (p.reload >= 0f)
            {   // magasin diganti: senjata dimiringkan & sedikit diturunkan
                float r = Mathf.Sin(Mathf.Clamp01(p.reload) * Mathf.PI);
                pitch += 18f * r; roll += 28f * r; pos += new Vector3(-0.04f, -0.06f, -0.04f) * r;
            }
            b3.gun.localPosition = pos; b3.gun.localRotation = Quaternion.Euler(pitch, gi.pistol ? 0f : -2f, roll);

            var up = b3.root.up; var right = b3.root.right; var fwd = b3.root.forward;
            if (hasGun)
            {
                b3.ArmIK(b3.shR, b3.upR, b3.foR, b3.haR, GunPoint(Vector3.zero), right * 0.8f - up, b3.gun.rotation * Quaternion.Euler(90f, 0, 0));
                Vector3 lt = GunPoint(gi.fore);
                if (p.reload >= 0f)
                {   // tangan kiri: ke magasin, turun ke kantong, kembali
                    float r = Mathf.Clamp01(p.reload);
                    Vector3 mag = GunPoint(gi.mag), pouch = b3.spine.TransformPoint(new Vector3(-0.08f, d.torso * 0.35f, 0.14f));
                    lt = r < 0.3f ? Vector3.Lerp(lt, mag, r / 0.3f) : r < 0.6f ? Vector3.Lerp(mag, pouch, (r - 0.3f) / 0.3f) : r < 0.85f ? Vector3.Lerp(pouch, mag, (r - 0.6f) / 0.25f) : Vector3.Lerp(mag, lt, (r - 0.85f) / 0.15f);
                }
                if (p.toss >= 0f)
                {   // lempar granat: tangan kiri ke belakang kepala lalu mengayun ke depan
                    float t = p.toss; var sh = b3.shL.position;
                    lt = t < 0.45f ? Vector3.Lerp(lt, sh + up * 0.22f - fwd * 0.25f, t / 0.45f) : Vector3.Lerp(sh + up * 0.22f - fwd * 0.25f, sh + fwd * 0.45f + up * 0.05f, (t - 0.45f) / 0.55f);
                }
                if (p.wave > 0.01f)
                {   // melambai "ke sini!"
                    var sh = b3.shL.position; var wv = sh + up * 0.32f + fwd * 0.1f - right * (0.08f + 0.1f * Mathf.Sin(Time.time * 11f));
                    lt = Vector3.Lerp(lt, wv, p.wave);
                }
                b3.ArmIK(b3.shL, b3.upL, b3.foL, b3.haL, lt, -right * 0.8f - up, p.wave > 0.5f ? (Quaternion?)null : b3.gun.rotation * Quaternion.Euler(90f, 0, 0));
            }
            else
            {   // tanpa senjata: lengan berayun saat jalan
                float sw = Mathf.Sin(ph) * 28f * Mathf.Min(1f, mv);
                b3.upL.localRotation = Quaternion.Euler(sw, 0, -6f); b3.upR.localRotation = Quaternion.Euler(-sw, 0, 6f);
                b3.foL.localRotation = b3.foR.localRotation = Quaternion.Euler(-20f - 30f * run, 0, 0);
                b3.haL.localRotation = b3.haR.localRotation = Quaternion.identity;
            }
        }

        static void Leg(Transform th, Transform sh, Transform ft, float ph, float mv)
        {
            float m = Mathf.Min(1f, mv), a = (24f + 14f * Mathf.Max(0f, mv - 1f)) * m;
            float swing = -Mathf.Sin(ph) * a, knee = (Mathf.Max(0f, Mathf.Cos(ph)) * (35f + 30f * Mathf.Max(0f, mv - 1f)) + 6f) * m + 3f;
            th.localRotation = Quaternion.Euler(swing - 2f, 0, 0);
            sh.localRotation = Quaternion.Euler(knee, 0, 0);
            ft.localRotation = Quaternion.Euler(-(swing + knee) * 0.75f, 0, 0);
        }

        // roboh telentang, senjata terlepas
        void Dead3D(float dt)
        {
            if (b3 == null || !Body3DKit.On) return;
            dead3 += dt; float k = Mathf.Clamp01(dead3 / 0.75f), fall = k * k;
            Vector2 feet = transform.position; float yr = yaw3 * Mathf.Deg2Rad;
            b3.Place(feet, new Vector2(Mathf.Cos(yr), Mathf.Sin(yr)), 0f, -88f * fall, 0f, 0.04f * k);
            b3.hips.localRotation = Quaternion.identity; b3.spine.localRotation = Quaternion.Euler(-10f * k, 0, 0);
            b3.upL.localRotation = Quaternion.Euler(-40f * k, 0, -70f * k); b3.upR.localRotation = Quaternion.Euler(-40f * k, 0, 70f * k);
            b3.foL.localRotation = b3.foR.localRotation = Quaternion.Euler(-30f * k, 0, 0);
            b3.thL.localRotation = Quaternion.Euler(-10f * k, 0, -8f * k); b3.thR.localRotation = Quaternion.Euler(-25f * k, 0, 10f * k);
            b3.shnL.localRotation = b3.shnR.localRotation = Quaternion.Euler(15f * k, 0, 0);
            if (dead3 > 0.25f) b3.gun.gameObject.SetActive(false);
        }

        // sprite disembunyikan selama mode 3D; kilatan & lensa senter ditempel di senjata 3D
        void Sync3D()
        {
            if (b3 == null) return;
            bool on = Body3DKit.On;
            b3.Show(on && visible);
            if (on)
            {
                foreach (var r in all) r.enabled = false;
                muzzle.enabled = lampLens.enabled = lampFlare.enabled = lampBeam.enabled = false;
            }
            else if (was3D) { foreach (var r in all) r.enabled = visible; }
            was3D = on;
            // kilatan moncong 3D
            if (muz3T > 0f) muz3T -= Time.deltaTime;
            muz3.enabled = on && visible && !dead && muz3T > 0f && !noGun;
            if (muz3.enabled)
            {
                if (muz3T < FlashTime * 0.5f && muz3.color.a > 0.99f) { var fr = SoldierArt.Flash(); if (fr.Length >= 4) muz3.sprite = fr[Random.Range(2, 4)]; muz3.color = new Color(1f, 1f, 1f, 0.85f); }
                Stick(muz3.transform, GunInfo.muzzle);
            }
            // lensa senter 3D
            bool lamp = on && visible && !dead && lampOn3 > 0.01f && !noGun;
            lens3.enabled = flare3.enabled = lamp;
            if (lamp)
            {
                Stick(lens3.transform, GunInfo.lamp); flare3.transform.SetPositionAndRotation(lens3.transform.position, lens3.transform.rotation);
                lens3.transform.localScale = new Vector3(0.22f, 0.3f, 1f); lens3.color = new Color(1f, 0.98f, 0.9f, lampOn3);
                flare3.transform.localScale = Vector3.one * 0.9f; flare3.color = new Color(1f, 0.93f, 0.78f, lampOn3 * 0.45f);
            }
        }
        bool was3D;

        // sprite (bidang menghadap kamera) di titik senjata 3D, diputar searah laras di layar
        void Stick(Transform t, Vector3 local)
        {
            var w = GunPoint(local); var cam = CameraRig.I ? CameraRig.I.cam : null;
            float ang = 0f;
            if (cam)
            {
                Vector3 a = cam.WorldToScreenPoint(w), c = cam.WorldToScreenPoint(w + b3.gun.forward * 0.3f);
                ang = Mathf.Atan2(c.y - a.y, c.x - a.x) * Mathf.Rad2Deg;
            }
            var cam3 = cam ? cam.transform.forward : Vector3.forward;
            t.SetPositionAndRotation(w - cam3 * 0.05f, View.Upright * Quaternion.Euler(0, 0, ang));
        }

        Vector2 Ground3D(Vector3 local) => ToGround(GunPoint(local));
    }
}
