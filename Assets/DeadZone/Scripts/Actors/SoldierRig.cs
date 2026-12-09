using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace DeadZone
{
    // Sprite potongan rangka tentara (Tools/art/make_soldier.ps1 & make_guns.ps1).
    public static class SoldierArt
    {
        static readonly Dictionary<string, Sprite[]> legs = new Dictionary<string, Sprite[]>();
        static Sprite[] flash;
        internal static void ResetStatics() { legs.Clear(); flash = null; }

        const float PadX = 24, PadTop = 12, PadBot = 4; // sama dengan Soldier.cs
        public static Sprite Body(SoldierLook k, string part, float px, float py) =>
            Art.Image("v3/rig/" + k.name + "_" + part, k.ppu * 0.5f, new Vector2((px + PadX) / (k.w + 2 * PadX), 1f - (py + PadTop) / (k.h + PadTop + PadBot)));
        public static Sprite Limb(SoldierLook k, string part, float len)
        {
            float w = Mathf.Ceil((len + 32f) / 2f) * 2f;
            return Art.Image("v3/rig/" + k.name + "_" + part, k.ppu * 0.5f / k.armK, new Vector2(16f / w, 0.5f));
        }
        public static Sprite Hand(string n) => Art.Image("v3/rig/hand_" + n, 66.5f, new Vector2(0.5f, 0.5f));
        public static Sprite Gun(WeaponDef w, bool part) => Art.Image("v3/rig/" + (part ? "gunm_" : "gunb_") + w.key, Balance.GunPPU, w.gripPivot);

        // kilatan moncong: 0-1 menyala, 2-3 memudar; pivot di ujung laras, 1 cell = 1,6 unit (Tools/art/Flash.cs)
        public static Sprite[] Flash()
        {
            if (flash != null && flash.Length > 0 && flash[0]) return flash;
            var tex = Resources.Load<Texture2D>("Art/hd/v3/rig/flash");
            if (!tex) { Debug.LogError("[DeadZone] Sprite kilatan tidak ditemukan"); return new Sprite[0]; }
            const int g = 8;
            int cell = tex.height, sz = cell - 2 * g, n = tex.width / cell;
            flash = new Sprite[n];
            for (int i = 0; i < n; i++) flash[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), new Vector2(0.16f, 0.5f), sz / 1.6f, 0, SpriteMeshType.FullRect);
            return flash;
        }

        // frame 0 = berdiri, 1..n = satu siklus langkah
        public static Sprite[] Legs(SoldierLook k)
        {
            if (legs.TryGetValue(k.name, out var c) && c.Length > 0 && c[0]) return c;
            var tex = Resources.Load<Texture2D>("Art/hd/v3/rig/" + k.name + "_legs");
            if (!tex) { Debug.LogError("[DeadZone] Sprite kaki tidak ditemukan: " + k.name); return new Sprite[0]; }
            const int g = 8;
            int cell = tex.height, sz = cell - 2 * g, n = tex.width / cell;
            var res = new Sprite[n];
            var pivot = new Vector2(0.5f + (k.foot - k.w * 0.5f) * 2f / sz, PadBot * 2f / sz);
            for (int i = 0; i < n; i++)
            {
                res[i] = Sprite.Create(tex, new Rect(i * cell + g, g, sz, sz), pivot, k.ppu * 2f, 0, SpriteMeshType.FullRect);
                res[i].name = k.name + "_legs_" + i;
            }
            legs[k.name] = res;
            return res;
        }
    }

    // Keadaan animasi tentara (dipakai rangka dunia dan rangka menu): fase langkah, recoil, reload, dll.
    public class SoldierMotion
    {
        public readonly SoldierPose pose = new SoldierPose();
        public WeaponId weapon;
        public bool aiming = true;
        float readyV = 1f, kick, shotT = 9f, swap, toss = -1f, hurt, move;
        readonly float seed = (count++ % 16) * 0.63f; // napas tiap tentara tidak serempak (bukan Random: dilarang Unity di konstruktor)
        static int count;
        public int legFrame;

        public GunHold Hold => GunHold.All[(int)weapon];
        public void Raise() { readyV = 1f; }
        public void Shot() { kick = 1f; shotT = 0f; readyV = 1f; }
        public void Swap(WeaponId w) { weapon = w; swap = 1f; shotT = 9f; kick = 0f; }
        public void Toss() { toss = 0.26f; }
        public void Hurt() { hurt = 1f; }

        // speed = laju di tanah (unit/dtk), forward = false bila berjalan mundur dari arah hadap
        public void Tick(SoldierLook look, float dt, float time, float aimDeg, float speed, bool forward, float reload01, float wave, int legCount)
        {
            float target = speed < 0.25f ? 0f : Mathf.Clamp(speed / Balance.WalkSpeed, 0.55f, 1.5f);
            move = Mathf.MoveTowards(move, target, dt * 7f);
            if (target > 0f) pose.phase = Mathf.Repeat(pose.phase + (forward ? 1f : -1f) * dt * 2f * Mathf.PI * (0.55f + 0.36f * speed), 2f * Mathf.PI);
            else pose.phase = 0f;
            legFrame = target > 0f && legCount > 1 ? 1 + (int)(pose.phase / (2f * Mathf.PI) * (legCount - 1)) % (legCount - 1) : 0;
            kick *= Mathf.Exp(-15f * dt); shotT += dt;
            swap = Mathf.MoveTowards(swap, 0f, dt / Balance.SwitchTime);
            hurt = Mathf.MoveTowards(hurt, 0f, dt * 5f);
            if (toss >= 0f) { toss += dt / 0.5f; if (toss >= 1f) toss = -1f; }
            readyV = Mathf.MoveTowards(readyV, aiming ? 1f : 0f, dt * (aiming ? 9f : 3.5f));
            pose.aim = aimDeg; pose.ready = readyV * readyV * (3f - 2f * readyV); pose.move = move; pose.time = time + seed;
            pose.kick = kick; pose.shotT = shotT; pose.reload = reload01; pose.swap = swap; pose.toss = toss; pose.hurt = hurt; pose.wave = wave;
            pose.Solve(look, Hold);
        }
    }

    // Rangka tentara di dunia game: hero & survivor. Semua bagian berada di satu bidang yang berdiri menghadap
    // kamera, diurutkan sebagai satu kesatuan (SortingGroup) dengan karakter lain.
    public class SoldierRig : MonoBehaviour
    {
        public SoldierLook look;
        public readonly SoldierMotion motion = new SoldierMotion();
        public bool Left { get; private set; }
        SortingGroup group;
        Transform flip;
        SpriteRenderer legs, torso, head, farU, farF, farH, gun, mag, nearU, nearF, nearH;
        SpriteRenderer[] all;
        SpriteRenderer muzzle; // kilatan tembakan, menempel di ujung laras
        float muzzleT;
        Sprite[] legFr;
        bool visible = true, dead;
        float flashT, aimDeg, deadT;

        public static SoldierRig Create(Transform feet, SoldierLook look, WeaponId w)
        {
            var go = new GameObject("Rig");
            go.transform.SetParent(feet, false);
            var r = go.AddComponent<SoldierRig>();
            r.look = look;
            r.group = go.AddComponent<SortingGroup>();
            r.flip = new GameObject("Flip").transform;
            r.flip.SetParent(go.transform, false);
            r.legFr = SoldierArt.Legs(look);
            r.legs = r.Part("legs", r.legFr.Length > 0 ? r.legFr[0] : null, 2);
            r.torso = r.Part("torso", SoldierArt.Body(look, "torso", look.hipX, look.hipY), 3);
            r.head = r.Part("head", SoldierArt.Body(look, "head", look.neckX, look.neckY), 5);
            var u = SoldierArt.Limb(look, "upper", look.upper); var f = SoldierArt.Limb(look, "fore", look.fore);
            r.farU = r.Part("farUpper", u, 1); r.farF = r.Part("farFore", f, 6);
            r.mag = r.Part("mag", null, 7); r.gun = r.Part("gun", null, 8);
            r.farH = r.Part("farHand", SoldierArt.Hand("support"), 9); r.nearH = r.Part("nearHand", SoldierArt.Hand("trigger"), 10);
            r.nearF = r.Part("nearFore", f, 11); r.nearU = r.Part("nearUpper", u, 12);
            r.farU.color = r.farF.color = new Color(0.72f, 0.72f, 0.74f); r.farH.color = new Color(0.86f, 0.86f, 0.86f);
            r.muzzle = Art.MakeSprite("muzzleFlash", r.gun.transform, null, 13, Art.Additive);
            r.muzzle.enabled = false;
            r.all = new[] { r.legs, r.torso, r.head, r.farU, r.farF, r.farH, r.gun, r.mag, r.nearU, r.nearF, r.nearH };
            r.motion.weapon = w;
            r.SetGun(w);
            r.Tick(0f, (Vector2)feet.position + Vector2.right * 4f, Vector2.zero, -1f, 0f);
            return r;
        }

        SpriteRenderer Part(string n, Sprite s, int order) => Art.MakeSprite(n, flip, s, order, Art.LitStand);

        void SetGun(WeaponId w)
        {
            var d = Balance.Weapons[(int)w];
            gun.sprite = SoldierArt.Gun(d, false); mag.sprite = SoldierArt.Gun(d, true);
        }

        public void Equip(WeaponId w) { motion.Swap(w); SetGun(w); }
        // Satu tembakan: recoil + kilatan di moncong.
        public void Shoot()
        {
            motion.Shot();
            var fr = SoldierArt.Flash(); var d = Balance.Weapons[(int)motion.weapon];
            if (fr.Length < 4) return;
            muzzleT = FlashTime;
            muzzle.sprite = fr[Random.Range(0, 2)];
            float k = (d.muzzleSize * 0.42f + 0.28f) * Random.Range(0.88f, 1.15f) / Mathf.Max(0.1f, motion.Hold.scale);
            muzzle.transform.localPosition = (Vector3)(d.muzzlePx / Balance.GunPPU);
            muzzle.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-5f, 5f));
            muzzle.transform.localScale = new Vector3(k, Random.value < 0.5f ? k : -k, 1f);
            muzzle.color = Color.white; muzzle.enabled = visible;
        }
        const float FlashTime = 0.075f;

        public void Flash() { flashT = 0.08f; motion.Hurt(); foreach (var r in all) r.sharedMaterial = Art.Flash; }
        public void SetVisible(bool on) { if (on == visible) return; visible = on; foreach (var r in all) r.enabled = on; }

        // ------------------------------------------------------------ bidang gambar <-> tanah
        Vector3 PlaneToWorld(Vector2 p) => transform.position + View.Upright * new Vector3(Left ? -p.x : p.x, p.y, 0f);

        // titik di tanah yang terlihat tepat di balik titik dunia w (dari kamera)
        public static Vector2 ToGround(Vector3 w)
        {
            var cam = CameraRig.I ? CameraRig.I.cam : null;
            if (!View.On || !cam || cam.orthographic) return w;
            var c = cam.transform.position;
            float dz = w.z - c.z;
            if (Mathf.Abs(dz) < 1e-4f) return w;
            return c + (w - c) * (-c.z / dz);
        }

        // titik tanah g dilihat dari kamera, jatuh di mana pada bidang tentara (unit, menghadap kanan)
        Vector2 GroundToPlane(Vector2 g)
        {
            Vector3 p = g;
            var cam = CameraRig.I ? CameraRig.I.cam : null;
            if (View.On && cam && !cam.orthographic)
            {
                var n = View.Upright * Vector3.forward;
                var c = cam.transform.position;
                var dir = p - c;
                float d = Vector3.Dot(dir, n);
                if (Mathf.Abs(d) > 1e-4f) p = c + dir * (Vector3.Dot(transform.position - c, n) / d);
            }
            var l = Quaternion.Inverse(View.Upright) * (p - transform.position);
            return new Vector2(Left ? -l.x : l.x, l.y);
        }

        // Titik tanah di balik sumbu laras: garis tembak = dari sini ke kursor (segaris dengan laras di layar).
        public Vector2 GunPivot { get { SoldierPose.Pivot(look, out float x, out float y); return ToGround(PlaneToWorld(new Vector2(x, y))); } }

        public Vector2 Muzzle
        {
            get
            {
                var p = motion.pose.gun; var m = Balance.Weapons[(int)motion.weapon].muzzlePx / Balance.GunPPU * p.s;
                return ToGround(PlaneToWorld(Along(p, m)));
            }
        }
        public Vector2 Ejector { get { var p = motion.pose.gun; return ToGround(PlaneToWorld(Along(p, new Vector2(0.12f, 0.1f)))); } }
        static Vector2 Along(SoldierPose.P p, Vector2 m)
        {
            float c = Mathf.Cos(p.a * Mathf.Deg2Rad), s = Mathf.Sin(p.a * Mathf.Deg2Rad);
            return new Vector2(p.x + m.x * c - m.y * s, p.y + m.x * s + m.y * c);
        }

        public void Face(bool left) { Left = left; }

        // aimGround = titik tanah yang dibidik; vel = kecepatan di tanah; reload01 < 0 = tidak reload
        public void Tick(float dt, Vector2 aimGround, Vector2 vel, float reload01, float wave)
        {
            if (dead) return;
            transform.localRotation = View.Upright;
            var l = GroundToPlane(aimGround);
            SoldierPose.Pivot(look, out float px, out float py);
            var d = new Vector2(Mathf.Max(0.02f, l.x - px), l.y - py);
            if (d.sqrMagnitude > 0.09f) aimDeg = Mathf.Clamp(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, -88f, 88f);
            float speed = vel.magnitude;
            bool fwd = vel.x * (Left ? -1f : 1f) > -0.3f * speed;
            motion.Tick(look, dt, Time.time, aimDeg, speed, fwd, reload01, wave, legFr.Length);
            Apply();
            if (flashT > 0f) { flashT -= dt; if (flashT <= 0f) foreach (var r in all) r.sharedMaterial = Art.LitStand; }
        }

        void Apply()
        {
            var p = motion.pose;
            flip.localScale = new Vector3(Left ? -1f : 1f, 1f, 1f);
            if (legFr.Length > 0) legs.sprite = legFr[Mathf.Clamp(motion.legFrame, 0, legFr.Length - 1)];
            Put(torso, p.torso); Put(head, p.head);
            Put(farU, p.farU); Put(farF, p.farF); Put(farH, p.farH);
            Put(nearU, p.nearU); Put(nearF, p.nearF); Put(nearH, p.nearH);
            Put(gun, p.gun); Put(mag, p.mag);
            gun.transform.localScale = new Vector3(p.gun.s, p.gun.s, 1f); mag.transform.localScale = new Vector3(p.mag.s, p.mag.s, 1f);
            mag.enabled = visible && p.magOn;
            // membidik ke atas (menjauhi kamera): senjata & lengan bawah berada di balik badan
            int o = p.behind ? -20 : 0;
            farU.sortingOrder = p.behind ? -20 : 1;
            farF.sortingOrder = 6 + o; mag.sortingOrder = 7 + o; gun.sortingOrder = 8 + o;
            farH.sortingOrder = 9 + o; nearH.sortingOrder = 10 + o; nearF.sortingOrder = 11 + o;
            muzzle.sortingOrder = p.behind ? -5 : 13;
        }

        static void Put(SpriteRenderer r, SoldierPose.P p)
        {
            var t = r.transform;
            t.localPosition = new Vector3(p.x, p.y, 0f);
            t.localRotation = Quaternion.Euler(0f, 0f, p.a);
            t.localScale = new Vector3(p.s, 1f, 1f);
        }

        // Tumbang: badan rebah ke belakang, senjata terlepas ke tanah.
        public void Die()
        {
            if (dead) return;
            dead = true; deadT = 0f;
            SetVisible(true);
            foreach (var r in all) r.sharedMaterial = Art.LitStand;
        }

        void LateUpdate()
        {
            if (muzzle.enabled)
            {
                muzzleT -= Time.deltaTime;
                if (muzzleT <= 0f || dead) muzzle.enabled = false;
                else if (muzzleT < FlashTime * 0.5f && muzzle.color.a > 0.99f)
                {
                    muzzle.sprite = SoldierArt.Flash()[Random.Range(2, 4)];
                    muzzle.color = new Color(1f, 1f, 1f, 0.85f);
                }
            }
            transform.localRotation = View.Upright;
            group.sortingOrder = DepthSort.OrderFor(transform.position.y);
            if (!dead) return;
            deadT += Time.deltaTime;
            float k = Mathf.Clamp01(deadT / 0.75f);
            float fall = k * k * (1f + 0.12f * Mathf.Sin(Mathf.Clamp01((deadT - 0.75f) / 0.3f) * Mathf.PI));
            flip.localRotation = Quaternion.Euler(0f, 0f, (Left ? -1f : 1f) * 86f * Mathf.Min(1f, fall));
            flip.localPosition = new Vector3(0f, 0.16f * k, 0f);
            // lengan terkulai, senjata jatuh
            var p = motion.pose;
            float q = Mathf.Clamp01(deadT / 0.5f);
            gun.transform.localPosition = new Vector3(p.gun.x + 0.35f * q, Mathf.Lerp(p.gun.y, p.gun.y + 0.15f, q), 0f);
            gun.transform.localRotation = Quaternion.Euler(0f, 0f, p.gun.a + 70f * q);
            mag.transform.SetPositionAndRotation(gun.transform.position, gun.transform.rotation);
            farH.transform.localPosition = farF.transform.TransformPointLocal(new Vector3(look.fore / look.ppu * look.armK, 0f, 0f));
            var c = Color.Lerp(Color.white, new Color(0.62f, 0.58f, 0.6f), k);
            legs.color = torso.color = head.color = nearU.color = nearF.color = nearH.color = c;
        }
    }

    static class TransformLocalExt
    {
        // titik lokal t -> ruang lokal induknya
        public static Vector3 TransformPointLocal(this Transform t, Vector3 p) => t.localPosition + t.localRotation * Vector3.Scale(t.localScale, p);
    }

    // Rangka yang sama untuk layar menu (UI Image). 1 unit = 16 satuan UI.
    public class SoldierRigUI
    {
        public readonly RectTransform root;
        public readonly SoldierMotion motion = new SoldierMotion();
        readonly SoldierLook look;
        readonly Image legs, torso, head, farU, farF, farH, gun, mag, nearU, nearF, nearH;
        readonly Sprite[] legFr;
        const float U = 16f;

        public SoldierRigUI(RectTransform parent, SoldierLook look, WeaponId w)
        {
            this.look = look;
            root = UIKit.Rect(parent, "Hero", new Vector2(0, 1), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            legFr = SoldierArt.Legs(look);
            var u = SoldierArt.Limb(look, "upper", look.upper); var f = SoldierArt.Limb(look, "fore", look.fore);
            var d = Balance.Weapons[(int)w];
            farU = Part(u); legs = Part(legFr.Length > 0 ? legFr[0] : null);
            torso = Part(SoldierArt.Body(look, "torso", look.hipX, look.hipY)); head = Part(SoldierArt.Body(look, "head", look.neckX, look.neckY));
            farF = Part(f); mag = Part(SoldierArt.Gun(d, true)); gun = Part(SoldierArt.Gun(d, false));
            farH = Part(SoldierArt.Hand("support")); nearH = Part(SoldierArt.Hand("trigger")); nearF = Part(f); nearU = Part(u);
            farU.color = farF.color = new Color(0.72f, 0.72f, 0.74f);
            motion.weapon = w;
        }

        Image Part(Sprite s)
        {
            var size = s ? s.rect.size / s.pixelsPerUnit * U : Vector2.zero;
            var piv = s ? new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height) : Vector2.zero;
            var rt = UIKit.Rect(root, "Part", new Vector2(0.5f, 0f), Vector2.zero, size, piv);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = s; img.raycastTarget = false; img.enabled = s;
            return img;
        }

        // pivot laras & moncong, satuan UI relatif ke telapak kaki (y ke atas)
        public Vector2 Pivot { get { SoldierPose.Pivot(look, out float x, out float y); return new Vector2(x, y) * U; } }
        public Vector2 Muzzle
        {
            get
            {
                var p = motion.pose.gun; var m = Balance.Weapons[(int)motion.weapon].muzzlePx / Balance.GunPPU * p.s;
                float c = Mathf.Cos(p.a * Mathf.Deg2Rad), s = Mathf.Sin(p.a * Mathf.Deg2Rad);
                return new Vector2(p.x + m.x * c - m.y * s, p.y + m.x * s + m.y * c) * U;
            }
        }

        public void Tick(float dt, float time, float aimDeg)
        {
            motion.Tick(look, dt, time, aimDeg, 0f, true, -1f, 0f, legFr.Length);
            var p = motion.pose;
            Put(torso, p.torso); Put(head, p.head); Put(farU, p.farU); Put(farF, p.farF); Put(farH, p.farH);
            Put(nearU, p.nearU); Put(nearF, p.nearF); Put(nearH, p.nearH); Put(gun, p.gun); Put(mag, p.mag);
            gun.rectTransform.localScale = mag.rectTransform.localScale = new Vector3(p.gun.s, p.gun.s, 1f);
        }

        static void Put(Image i, SoldierPose.P p)
        {
            var t = i.rectTransform;
            t.anchoredPosition = new Vector2(p.x, p.y) * U;
            t.localRotation = Quaternion.Euler(0f, 0f, p.a);
            t.localScale = new Vector3(p.s, 1f, 1f);
        }
    }
}
