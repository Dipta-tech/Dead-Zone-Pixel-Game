using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace DeadZone
{
    // Rumah sakit lapangan di utara pos militer: tenda besar berpalang merah, dua ambulans dengan lampu darurat, empat tandu berisi
    // polisi & warga sipil yang terluka, seorang polisi berperban yang duduk menunggu giliran, dua dokter, dan dua perawat yang
    // masing-masing punya pekerjaan sendiri. Mesh: CampHD.cs; posisi (u, v) seperti benda pos lainnya.
    public static partial class CampModel
    {
        static readonly Vector2 Hosp = new Vector2(14.5f, 31.0f);
        static readonly Vector3[] Ambulances = { new Vector3(21.8f, 28.9f, 6f), new Vector3(6.4f, 30.8f, 172f) }; // pintu belakang menghadap tandu
        static readonly Vector2[] Cots = { new Vector2(10.4f, 25.6f), new Vector2(13.4f, 25.3f), new Vector2(16.4f, 25.6f), new Vector2(19.3f, 25.2f) };
        static readonly Vector2 WaitLog = new Vector2(7.9f, 27.2f), CartAt = new Vector2(14.95f, 24.1f), CratesAt = new Vector2(18.9f, 31.4f), CratesAt2 = new Vector2(10.3f, 31.9f);
        const float AmbK = 1.2f;

        // bangunan penting untuk peta (MapUI)
        public static void Landmarks(Level lv, List<(Vector2 at, string icon)> list)
        {
            if (lv.massacre.width <= 0f) return; var o = O(lv);
            foreach (var t in Towers) list.Add((o + t, "tower")); foreach (var t in Tanks) list.Add((o + (Vector2)t, "tank")); list.Add((o + Hosp, "medic"));
        }

        static void LockHospital(Action<Vector2, float, float, float> mark)
        {
            mark(Hosp, HospW, HospD, 0f);
            foreach (var a in Ambulances) mark(a, 3.5f * AmbK, 1.4f * AmbK, a.z);
            foreach (var c in Cots) mark(c, 2.3f, 0.9f, 0f);
            mark(WaitLog, 0.7f, 1.7f, 0f); mark(CartAt, 0.9f, 0.6f, 0f); mark(CratesAt, 1.6f, 0.7f, 0f); mark(CratesAt2, 1.6f, 0.7f, 0f);
        }

        static void BuildHospital(Level lv, Transform root, Vector2 o)
        {
            var h = new GameObject("FieldHospital").transform; h.SetParent(root, false); Vector2 At(float u, float v) => o + new Vector2(u, v);
            var tent = Put(h, "HospitalTent", HospitalTent(), o + Hosp); Solid(tent, new Vector2(HospW, HospD), Layers.Wall); ShadowKit.Rect(tent, new Rect(tent.position.x - 2.9f, tent.position.y - 0.4f, 5.8f, 1.8f));
            foreach (float x in new[] { -1.9f, 0f, 1.9f }) Glow(h, "HospitalLamp", o + Hosp + new Vector2(x, -1.1f), new Color(0.94f, 0.97f, 1f), 3.4f, 0.95f);
            Glow(h, "HospitalSpill", o + Hosp + new Vector2(0f, -4.4f), new Color(0.95f, 0.95f, 0.92f), 8.5f, 0.75f);

            for (int i = 0; i < Ambulances.Length; i++)
            {
                var a = Ambulances[i]; var car = CarModel.Create(h, "Ambulance", CarModel.Ambulance, o + (Vector2)a, a.z).transform; car.localScale = Vector3.one * AmbK;
                Emergency(car, i);
            }
            for (int i = 0; i < Cots.Length; i++)
            {
                Solid(Put(h, "Cot", Cot(i), o + Cots[i]), new Vector2(2.2f, 0.78f), Layers.Fence);
                if (i != 1) Put(h, "Drip", Drip(i), o + Cots[i] + new Vector2(0.2f, 0.56f));
                if (i != 3) Grounded(h, "BloodDrops", Art.Frame("blood_small", i * 2 % 6), o + Cots[i] + new Vector2(-0.3f, -0.62f), i * 80f, 0.5f, Order.Blood, new Color(0.62f, 0.55f, 0.55f));
            }
            Solid(Put(h, "MedCart", MedCart(), o + CartAt, 4f), new Vector2(0.84f, 0.56f), Layers.Fence);
            Solid(Put(h, "MedCrates", MedCrates(), o + CratesAt, 3f), new Vector2(1.5f, 0.6f), Layers.Fence); Solid(Put(h, "MedCrates", MedCrates(), o + CratesAt2, -4f), new Vector2(1.5f, 0.6f), Layers.Fence);
            Put(h, "Log", Log(), o + WaitLog, 86f);

            // ---- korban: 0 polisi (menahan sakit), 1 warga tak sadar (dipijat jantungnya), 2 polisi (dibalut), 3 warga (mengigau)
            int[] who = { 0, 2, 1, 3 };
            for (int i = 0; i < Cots.Length; i++) Patient.Create(h, o + Cots[i], SoldierLook.Wounded[who[i]], i);
            Patient.Seated(h, o + WaitLog + new Vector2(0.1f, 0.6f), SoldierLook.Wounded[4]); // polisi berperban duduk menunggu giliran

            // ---- tenaga medis. N = berdiri / berlutut di sisi utara tandu
            Vector2 N(int c, float dx, float dy) => o + Cots[c] + new Vector2(dx, dy + 0.45f); // pusat badan 0,45 di atas kaki
            Sprite S(string s) => SoldierArt.Hand("prop_" + s); var L = SoldierLook.Medics; const SoldierPose.Gesture Tr = SoldierPose.Gesture.Treat, Cl = SoldierPose.Gesture.Clip;
            Medic.Stop Via(float u, float v) => new Medic.Stop(At(u, v), 1, SoldierPose.Gesture.None, 0.02f, null, null); // titik lewat supaya tidak menabrak perawat yang sedang berlutut
            // dokter senior: keliling memeriksa tandu sambil mencatat, lalu kembali ke meja alat
            Medic.Create(h, L[0], 0,
                new Medic.Stop(N(0, -0.55f, 0.72f), 1, Cl, 7f, null, S("clip")), new Medic.Stop(N(0, -0.62f, 0.5f), 1, Tr, 5f, null, null, true), new Medic.Stop(N(2, -1.45f, 0.8f), 1, Cl, 5f, null, S("clip")), Via(16.2f, 28.0f),
                new Medic.Stop(N(3, -0.7f, 0.5f), 1, Tr, 6f, S("syringe"), null, true), new Medic.Stop(N(3, -0.9f, 0.85f), -1, Cl, 6f, null, S("clip")), Via(17.0f, 28.0f), Via(12.2f, 28.0f));
            // dokter kedua: pijat jantung warga yang tak sadar, sesekali memeriksa napasnya
            Medic.Create(h, L[1], 1, new Medic.Stop(N(1, -0.62f, 0.5f), 1, SoldierPose.Gesture.Press, 9f, null, null, true), new Medic.Stop(N(1, -0.62f, 0.5f), 1, Tr, 3.2f, null, null, true));
            // perawat: bolak-balik tenda - tandu membawa kotak P3K
            Medic.Create(h, L[2], 2,
                new Medic.Stop(At(14.9f, 28.75f), -1, SoldierPose.Gesture.None, 2.4f, S("medkit"), null), new Medic.Stop(At(8.72f, 27.8f), -1, Tr, 7f, S("gauze"), null, true, S("medkit")),
                new Medic.Stop(At(12.6f, 28.75f), 1, Cl, 4f, null, S("clip")), new Medic.Stop(N(0, 0.95f, 0.75f), -1, SoldierPose.Gesture.Talk, 5f, null, null, false, S("medkit")));
            // perawat kedua: melilit perban & menyuntik polisi di tandu ketiga
            Medic.Create(h, L[3], 3, new Medic.Stop(N(2, -0.62f, 0.5f), 1, Tr, 10f, S("gauze"), null, true), new Medic.Stop(N(2, -0.62f, 0.5f), 1, Tr, 5f, S("syringe"), null, true), new Medic.Stop(N(2, -0.62f, 0.5f), 1, SoldierPose.Gesture.Talk, 3f, null, null, true));
        }

        // lampu darurat ambulans: dua lampu merah di atap bergantian, sorot merah & putih di tanah
        static void Emergency(Transform car, int i)
        {
            var roof = Vector3.back * ((CarModel.Size(CarModel.Ambulance).z + 0.12f) * AmbK); Vector2 p = car.position, fwd = car.right, side = new Vector2(-fwd.y, fwd.x) * (0.28f * AmbK); p += fwd * (0.45f * AmbK);
            SpriteRenderer Bulb(string n, Vector2 at) { var s = Art.MakeSprite(n, car, Art.Frame("glow", 0), Order.Prop + 3, Art.Additive); s.transform.position = (Vector3)at + roof; s.transform.localScale = Vector3.one * 0.45f; s.color = new Color(1f, 0.2f, 0.15f, 0.9f); return s; }
            var r = Bulb("SirenBulbR", p + side); var b = Bulb("SirenBulbB", p - side);
            Light2D Lamp(string n, Vector2 at, Color c) { var l = LightKit.Make(n, car, Light2D.LightType.Point); l.transform.position = at; l.color = c; l.pointLightOuterRadius = 4.4f; l.falloffIntensity = 0.6f; return l; }
            var fx = car.gameObject.AddComponent<LampFX>(); fx.mode = LampFX.Mode.Police; fx.a = Lamp("SirenRed", p + side * 2f, new Color(1f, 0.15f, 0.12f)); fx.b = Lamp("SirenWhite", p - side * 2f, new Color(1f, 0.42f, 0.36f)); fx.baseA = 1.1f; fx.baseB = 0.9f;
            var bl = car.gameObject.AddComponent<SirenBlink>(); bl.r = r; bl.b = b;
        }
    }

    // Korban luka. Terbaring di tandu: napas berat, menahan luka, mengerang, sesekali menoleh; yang tak sadar diam terpejam dan
    // badannya tersentak mengikuti pijatan jantung. Versi duduk: polisi berperban menunggu giliran sambil memegangi lengannya.
    public class Patient : MonoBehaviour
    {
        static float nextTalk; public static void ResetStatics() { nextTalk = 0f; }
        SoldierRig rig; Transform vis; int kind; bool seated; float t, jerk;

        static Patient Make(Transform parent, Vector2 pos, SoldierLook look, float lift)
        {
            var go = new GameObject("Patient " + look.name); go.transform.SetParent(parent, false); go.transform.position = pos; var p = go.AddComponent<Patient>(); p.t = Random.value * 9f;
            p.vis = new GameObject("Visual").transform; p.vis.SetParent(go.transform, false); p.vis.localPosition = new Vector3(0f, 0f, -lift);
            p.rig = SoldierRig.Create(p.vis, look, WeaponId.Pistol); p.rig.HideGun(true); p.rig.motion.aiming = true; Cop.Fill(go.transform); return p;
        }
        public static void Create(Transform parent, Vector2 cot, SoldierLook look, int kind)
        {
            var p = Make(parent, cot, look, CampModel.CotH); p.kind = kind; p.rig.Lie(); p.rig.shut = kind == 1;
            p.rig.motion.pose.gesture = kind == 1 ? SoldierPose.Gesture.Limp : SoldierPose.Gesture.Pain;
        }
        public static void Seated(Transform parent, Vector2 pos, SoldierLook look)
        {
            var p = Make(parent, pos, look, 0f); p.vis.localPosition = new Vector3(0f, -0.45f, 0f); p.seated = true; p.kind = 4; p.rig.motion.sit = true; p.rig.motion.pose.gesture = SoldierPose.Gesture.Pain;
            var sh = Art.MakeSprite("shadow", p.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit); sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, -0.45f, 0); sh.transform.localScale = new Vector3(0.66f, 0.3f, 1f);
        }

        void Update()
        {
            if (Game.I == null || !rig) return; float dt = Time.deltaTime; t += dt; Vector2 p = transform.position; var pl = Player.I;
            bool near = pl && !pl.Dead && ((Vector2)pl.transform.position - p).sqrMagnitude < 3f * 3f;
            if (seated)
            {
                rig.talking = near && Mathf.Repeat(t, 5f) < 2.4f; float look = near ? Mathf.Clamp(pl.transform.position.y - p.y, -2f, 2f) : Mathf.Sin(t * 0.37f);
                if (near) { bool left = pl.transform.position.x < p.x - 0.4f; rig.Face(left); } else rig.Face(false);
                rig.motion.pose.gesture = Mathf.Repeat(t, 19f) < 13f ? SoldierPose.Gesture.Pain : SoldierPose.Gesture.Rest;
                rig.Tick(dt, p + new Vector2(rig.Left ? -5f : 5f, look), Vector2.zero, -1f, 0f);
                if (near && Time.time > nextTalk && Game.I.State == GameState.Playing) { nextTalk = Time.time + 25f; HUD.I?.Toast("POLISI: \"AKU SATU-SATUNYA YANG SELAMAT DARI REGUKU...\"", new Color(0.85f, 0.85f, 0.8f)); }
                return;
            }
            if (kind == 1) { float q = Mathf.Sin(Time.time * 11.5f); jerk = q > 0f ? q : 0f; vis.localPosition = new Vector3(0f, 0f, -CampModel.CotH + 0.03f * jerk); } // tersentak oleh pijatan
            else
            {   // gelisah: mengerang, menggeliat sebentar, menoleh
                float c = Mathf.Repeat(t + kind * 3.1f, 11f); rig.talking = c < 2.6f; rig.shut = c > 3.2f && c < 8f; float w = c < 1.6f ? Mathf.Sin(c / 1.6f * Mathf.PI) : 0f;
                vis.localPosition = new Vector3(0.015f * w * Mathf.Sin(t * 13f), 0f, -CampModel.CotH);
            }
            rig.Tick(dt, p + new Vector2(6f, 1.4f + (kind == 1 ? -0.4f : 0.9f * Mathf.Sin(t * 0.6f))), Vector2.zero, -1f, 0f);
        }
    }

    // Dokter & perawat: mengulang daftar pekerjaan di beberapa titik (berjalan membawa barang, berlutut merawat, mencatat).
    // Zombie aktif mendekat: menunduk di tempat sampai aman; jalurnya sudah dirancang bebas rintangan.
    public class Medic : MonoBehaviour
    {
        public struct Stop
        {
            public Vector2 at; public int face; public SoldierPose.Gesture g; public float time; public Sprite near, far, carry; public bool kneel;
            public Stop(Vector2 at, int face, SoldierPose.Gesture g, float time, Sprite near, Sprite far, bool kneel = false, Sprite carry = null) { this.at = at; this.face = face; this.g = g; this.time = time; this.near = near; this.far = far; this.kneel = kneel; this.carry = carry; } // carry = dibawa selama berjalan ke titik ini
        }
        static float nextTalk; public static void ResetStatics() { nextTalk = 0f; }
        static readonly string[] Lines = { "DOKTER: \"LUKANYA DALAM, TAPI DIA AKAN SELAMAT.\"", "DOKTER: \"BERTAHANLAH! AYO, BERNAPAS!\"", "PERAWAT: \"PERBAN KAMI HAMPIR HABIS...\"", "PERAWAT: \"TENANG, TAHAN SEBENTAR YA PAK.\"" };
        const float Feet = -0.45f;
        Stop[] stops; int cur, id; float t, left, scanT, hideT, lookAng; bool faceLeft, greeted; SoldierRig rig;

        public static void Create(Transform parent, SoldierLook look, int id, params Stop[] stops)
        {
            var go = new GameObject("Medic " + look.name); go.transform.SetParent(parent, false); go.transform.position = stops[0].at;
            var m = go.AddComponent<Medic>(); m.stops = stops; m.id = id; m.left = stops[0].time; m.t = Random.value * 9f; m.faceLeft = stops[0].face < 0; m.lookAng = m.faceLeft ? 180f : 0f;
            var sh = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit); sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, Feet, 0); sh.transform.localScale = new Vector3(0.66f, 0.3f, 1f);
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false); vis.localPosition = new Vector3(0, Feet, 0);
            m.rig = SoldierRig.Create(vis, look, WeaponId.Pistol); m.rig.SoftTurn = true; m.rig.HideGun(true); Cop.Fill(go.transform);
        }

        void Do(SoldierPose.Gesture g, Sprite n, Sprite f) { rig.motion.pose.gesture = g; rig.Hold(n, f); }

        void Update()
        {
            if (Game.I == null || !rig) return; float dt = Time.deltaTime; t += dt; Vector2 p = transform.position, vel = Vector2.zero; var s = stops[cur]; rig.talking = false;
            var look = new Vector2(s.face, -0.35f); bool play = Game.I.State == GameState.Playing;
            if (play) { scanT -= dt; hideT -= dt; if (scanT <= 0f) { scanT = 0.25f; foreach (var e in Enemy.Alive) if (e && e.Active && ((Vector2)e.transform.position - p).sqrMagnitude < 5.5f * 5.5f) { hideT = 1.4f; break; } } }
            if (hideT > 0f) { rig.motion.kneel = true; Do(SoldierPose.Gesture.Cold, null, null); rig.talking = Mathf.Repeat(t, 1.6f) < 0.9f; look = new Vector2(Mathf.Sin(t * 2.3f) > 0f ? 1f : -1f, -0.4f); Pose(dt, vel, look); return; }
            Vector2 to = s.at - p; float len = to.magnitude;
            if (len > 0.05f)
            {   // berjalan ke pekerjaan berikutnya
                rig.motion.kneel = false; Do(SoldierPose.Gesture.None, s.carry, null);
                if (play && rig.motion.Low < 0.25f) { var d = to / len; float v = s.carry ? 2.1f : 1.5f; transform.position = p + d * Mathf.Min(len, v * dt); vel = d * v; look = d; }
            }
            else
            {
                rig.motion.kneel = s.kneel; bool ready = !s.kneel || rig.motion.Low > 0.85f; if (ready) Do(s.g, s.near, s.far); else Do(SoldierPose.Gesture.None, null, null);
                rig.talking = s.g == SoldierPose.Gesture.Talk || s.g == SoldierPose.Gesture.Press && Mathf.Repeat(t, 4f) < 1.2f || s.g == SoldierPose.Gesture.Treat && Mathf.Repeat(t + id, 7f) < 1.8f;
                if (play && (left -= dt) <= 0f) { cur = (cur + 1) % stops.Length; left = stops[cur].time * Random.Range(0.85f, 1.2f); }
                var pl = Player.I; bool near = pl && !pl.Dead && ((Vector2)pl.transform.position - p).sqrMagnitude < 3.2f * 3.2f;
                if (near && !greeted && play) { greeted = true; if (Time.time > nextTalk) { nextTalk = Time.time + 7f; HUD.I?.Toast(Lines[id % Lines.Length], new Color(0.8f, 0.92f, 0.95f)); } }
                else if (!near && pl && ((Vector2)pl.transform.position - p).sqrMagnitude > 9f * 9f) greeted = false;
            }
            Pose(dt, vel, look);
        }

        void Pose(float dt, Vector2 vel, Vector2 look)
        {
            lookAng = Mathf.MoveTowardsAngle(lookAng, Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg, 240f * dt); var sd = new Vector2(Mathf.Cos(lookAng * Mathf.Deg2Rad), Mathf.Sin(lookAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.3f : sd.x < -0.3f) faceLeft = !faceLeft; rig.Face(faceLeft);
            bool hands = rig.motion.pose.gesture != SoldierPose.Gesture.None; rig.motion.aiming = hands; rig.Tick(dt, (Vector2)transform.position + sd * 5f + new Vector2(0f, hands ? -0.8f : 0f), vel, -1f, 0f);
        }
    }
}
