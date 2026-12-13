using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Penghuni pos militer (zona pembantaian, MassacreModel.cs): warga sipil yang mengungsi (berbeda-beda pakaiannya) di
    // dekat tenda & api unggun, 2 prajurit di depan gerbang dekat menara yang menembaki zombie yang terus mendekat dari
    // jalan tol, dan 4 prajurit penjaga di tengah pos (2 berpatroli, 2 berjaga). Posisi (u, v) seperti benda pos lainnya.
    public static partial class CampModel
    {
        static void BuildCrowd(Level lv, Transform root, Vector2 o)
        {
            var crowd = new GameObject("CampCrowd").AddComponent<CampCrowd>(); crowd.transform.SetParent(root, false);
            crowd.gate = o + new Vector2(45f, 12f);
            // ---- warga sipil: (u, v), kegiatan, arah/teman
            Vector2 F = o + ArmyFire;
            var c0 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(19.3f, 11.0f)), 0, Civilian.Act.Warm); c0.Focus(F);
            var c1 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(22.8f, 11.1f)), 1, Civilian.Act.Warm); c1.Focus(F);
            var c2 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(19.9f, 14.0f)), 2, Civilian.Act.Talk);
            var c3 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(22.3f, 14.1f)), 3, Civilian.Act.Talk); c2.Pair(c3, true); c3.Pair(c2, false);
            var c4 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(36.3f, 17.6f)), 4, Civilian.Act.Pace); c4.Route(Free(lv, o + new Vector2(39.8f, 17.6f)));
            var c5 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(24.4f, 17.2f)), 5, Civilian.Act.Talk);
            var c6 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(26.0f, 17.7f)), 6, Civilian.Act.Talk); c5.Pair(c6, false); c6.Pair(c5, true);
            var c7 = Civilian.Create(crowd.transform, Free(lv, o + new Vector2(29.2f, 5.2f)), 7, Civilian.Act.Pace); c7.Route(Free(lv, o + new Vector2(32.6f, 5.4f)));
            // ---- prajurit: 2 di depan gerbang (menembaki zombie dari jalan tol), 4 penjaga di tengah pos
            var L = SoldierLook.Soldiers;
            Cop.Create(crowd.transform, Free(lv, o + new Vector2(45.0f, 10.0f)), L[2], WeaponId.Rifle, Cop.Role.Gate, "GateSoldier 0").Watch(Vector2.right);
            Cop.Create(crowd.transform, Free(lv, o + new Vector2(45.0f, 14.0f)), L[1], WeaponId.Scar, Cop.Role.Gate, "GateSoldier 1").Watch(Vector2.right);
            Cop.Create(crowd.transform, Vector2.zero, L[0], WeaponId.Rifle, Cop.Role.Guard, "Guard 0").Patrol(Free(lv, o + new Vector2(24.5f, 11.0f)), Free(lv, o + new Vector2(34.5f, 11.0f)));
            Cop.Create(crowd.transform, Vector2.zero, L[3], WeaponId.Scar, Cop.Role.Guard, "Guard 1").Patrol(Free(lv, o + new Vector2(10.2f, 15.5f)), Free(lv, o + new Vector2(10.2f, 7.2f)));
            Cop.Create(crowd.transform, Free(lv, o + new Vector2(16.0f, 17.6f)), L[1], WeaponId.Rifle, Cop.Role.Guard, "Guard 2").Watch(new Vector2(1f, -0.4f));
            Cop.Create(crowd.transform, Free(lv, o + new Vector2(33.0f, 5.4f)), L[2], WeaponId.Scar, Cop.Role.Guard, "Guard 3").Watch(new Vector2(1f, 0.3f));
            crowd.spawns = new[] { o + new Vector2(57f, 9f), o + new Vector2(58f, 12f), o + new Vector2(57f, 15f), o + new Vector2(61f, 11f), o + new Vector2(60f, 16.5f), o + new Vector2(60f, 7.5f) };
        }

        // titik bebas terdekat (petak lantai '.' tanpa benda) dari titik rancangan
        static Vector2 Free(Level lv, Vector2 p)
        {
            for (int r = 0; r <= 6; r++)
                for (int i = 0; i < (r == 0 ? 1 : 8 * r); i++)
                {
                    float a = r == 0 ? 0f : i * Mathf.PI * 2f / (8 * r);
                    var q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 0.4f);
                    bool ok = true;
                    foreach (var d in new[] { Vector2.zero, new Vector2(0.3f, 0), new Vector2(-0.3f, 0), new Vector2(0, 0.3f), new Vector2(0, -0.3f) })
                    { var c = Level.Cell(q + d); if (lv.At(c.x, c.y) != '.') { ok = false; break; } }
                    if (ok) return q;
                }
            return p;
        }
    }

    // Zombie terus mendekat dari jalan tol ke gerbang pos sebelum serbuan kiamat: prajurit gerbang menembakinya.
    public class CampCrowd : MonoBehaviour
    {
        public Vector2 gate;
        public Vector2[] spawns;
        float spawnT = 2f;

        void Update()
        {
            var pl = Player.I; var lv = Level.I;
            if (!pl || !lv || spawns == null || Game.I == null || Game.I.State != GameState.Playing || lv.Apocalypse) return;
            if (((Vector2)pl.transform.position - gate).sqrMagnitude > 46f * 46f) return;
            spawnT -= Time.deltaTime; if (spawnT > 0f) return;
            spawnT = Random.Range(2.8f, 4.6f);
            int n = 0; foreach (var e in Enemy.Alive) if (e.lured && e.Active && ((Vector2)e.transform.position - gate).sqrMagnitude < 22f * 22f) n++;
            if (n >= 3) return;
            for (int t = 0; t < 6; t++)
            {
                var p = spawns[Random.Range(0, spawns.Length)] + Random.insideUnitCircle; var c = Level.Cell(p);
                if (lv.At(c.x, c.y) != '.') continue;
                var z = Enemy.Spawn(Random.value < 0.25f ? Balance.Runner : Balance.Walker, p, true);
                if (z) z.lured = true;
                return;
            }
        }
    }

    // Warga sipil pengungsi: tanpa senjata, kegiatan sendiri-sendiri (menghangatkan tangan di api, mengobrol berdua
    // dengan gerak tangan bergantian, mondar-mandir cemas), menoleh & melambai menyapa pemain yang lewat (satu kalimat),
    // dan lari panik menjauh bila ada zombie aktif di dekatnya.
    public class Civilian : MonoBehaviour
    {
        public enum Act { Warm, Talk, Pace }
        static float nextTalk;
        internal static void ResetStatics() { nextTalk = 0f; }
        static readonly string[] Lines = {
            "WARGA: \"TERIMA KASIH SUDAH DATANG...\"", "WARGA: \"TOLONG KELUARKAN KAMI DARI SINI.\"", "WARGA: \"ANAKKU MASIH DI KOTA... TOLONG CARI DIA.\"",
            "WARGA: \"KAPAN HELIKOPTERNYA DATANG?\"", "WARGA: \"HATI-HATI, MEREKA MAKIN BANYAK DI JALAN TOL!\"", "WARGA: \"KAMI SUDAH DUA HARI TIDAK MAKAN.\"",
            "WARGA: \"TENTARA BILANG KITA AMAN DI SINI.\"", "WARGA: \"SEMALAM AKU DENGAR JERITAN DARI LUAR PAGAR...\"" };
        const float Feet = -0.45f;

        Act act; int id;
        SoldierRig rig; Collider2D col;
        Vector2 home, other, focus, look = Vector2.right;
        Civilian partner; bool speaker;
        float t, waveV, greetT, pauseT, panicT;
        bool toB, greeted, ignored;

        public static Civilian Create(Transform parent, Vector2 pos, int look, Act act)
        {
            var go = new GameObject("Civilian " + look); go.transform.SetParent(parent, false); go.transform.position = pos;
            go.layer = Layers.Player;
            var c = go.AddComponent<Civilian>(); c.act = act; c.id = look; c.home = pos; c.other = pos; c.t = Random.value * 5f;
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
            var cc = go.AddComponent<CircleCollider2D>(); cc.radius = 0.3f; c.col = cc;
            var sh = Art.MakeSprite("shadow", go.transform, Art.Frame("glow", 0), Order.CharShadow, Art.Unlit);
            sh.color = new Color(0, 0, 0, 0.55f); sh.transform.localPosition = new Vector3(0, Feet, 0); sh.transform.localScale = new Vector3(0.66f, 0.3f, 1f);
            var vis = new GameObject("Visual").transform; vis.SetParent(go.transform, false); vis.localPosition = new Vector3(0, Feet, 0);
            c.rig = SoldierRig.Create(vis, SoldierLook.Civilians[look % SoldierLook.Civilians.Length], WeaponId.Pistol);
            Cop.Fill(go.transform);
            c.rig.HideGun(true); c.rig.SetHands(SoldierArt.Hand("exec_trigger"), SoldierArt.Hand("exec_support"));
            return c;
        }

        public void Focus(Vector2 p) { focus = p; look = (p - home).normalized; }
        public void Pair(Civilian p, bool talksFirst) { partner = p; speaker = talksFirst; look = ((Vector2)p.transform.position - home).normalized; }
        public void Route(Vector2 b) { other = b; }
        Vector2 Pos => transform.position;

        void Update()
        {
            if (Game.I == null || !rig) return;
            float dt = Time.deltaTime; t += dt;
            if (!ignored && Player.I) { ignored = true; foreach (var pc in Player.I.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, pc); }
            if (Game.I.State != GameState.Playing) { Pose(dt, Vector2.zero, false); return; }
            var pl = Player.I;
            Vector2 vel = Vector2.zero; bool hands = false;

            // panik: zombie aktif dekat -> lari menjauh sambil melambai-lambai
            Enemy near = null; float nd = 7f * 7f;
            foreach (var e in Enemy.Alive) { if (!e.Active) continue; float d = ((Vector2)e.transform.position - Pos).sqrMagnitude; if (d < nd) { nd = d; near = e; } }
            if (near) panicT = 1.5f;
            if (panicT > 0f)
            {
                panicT -= dt;
                Vector2 away = near ? (Pos - (Vector2)near.transform.position).normalized : (home - Pos).normalized;
                vel = Move(away, 3.6f, dt);
                look = away; waveV = Mathf.MoveTowards(waveV, 1f, dt * 6f);
                Pose(dt, vel, false); return;
            }

            bool pNear = pl && !pl.Dead && ((Vector2)pl.transform.position - Pos).sqrMagnitude < 3.8f * 3.8f;
            if (pNear && !greeted)
            {
                greeted = true; greetT = 2.2f;
                if (Time.time > nextTalk) { nextTalk = Time.time + 6f; HUD.I?.Toast(Lines[id % Lines.Length], new Color(0.85f, 0.85f, 0.8f)); }
            }
            if (pl && ((Vector2)pl.transform.position - Pos).sqrMagnitude > 8f * 8f) greeted = false;

            if (greetT > 0f)
            {   // menoleh & melambai ke pemain
                greetT -= dt; look = ((Vector2)pl.transform.position - Pos).normalized;
                waveV = Mathf.MoveTowards(waveV, greetT > 0.6f ? 1f : 0f, dt * 4f);
            }
            else if (act == Act.Warm)
            {   // tangan terulur ke api, badan bergoyang pelan, sesekali menggosok (lambaian kecil)
                look = (focus - Pos).normalized; hands = true;
                waveV = Mathf.MoveTowards(waveV, Mathf.Repeat(t + id, 9f) > 7.8f ? 0.45f : 0f, dt * 3f);
            }
            else if (act == Act.Talk && partner)
            {   // mengobrol: menghadap teman, yang bicara bergerak tangan; giliran berganti
                look = ((Vector2)partner.transform.position - Pos).normalized;
                bool talking = (Mathf.Repeat(Time.time, 5.2f) < 2.6f) == speaker; // jam bersama: bergantian tepat
                float g = talking ? 0.22f + 0.16f * Mathf.Abs(Mathf.Sin(t * 2.4f)) : 0f; // gerak tangan kecil & tenang
                waveV = Mathf.MoveTowards(waveV, g, dt * 3f);
            }
            else if (act == Act.Pace)
            {   // mondar-mandir cemas, berhenti & menengok ke arah gerbang
                waveV = Mathf.MoveTowards(waveV, 0f, dt * 3f);
                if (pauseT > 0f) { pauseT -= dt; look = Mathf.Repeat(pauseT, 3f) > 1.5f ? new Vector2(1f, 0.15f) : new Vector2(0.35f, -1f); } // menengok ke gerbang, lalu ke depan
                else
                {
                    Vector2 to = (toB ? other : home) - Pos; float len = to.magnitude;
                    if (len < 0.12f) { toB = !toB; pauseT = Random.Range(1.5f, 3.5f); }
                    else { vel = Move(to / len, 1.25f, dt, len); look = to / len; }
                }
            }
            else waveV = Mathf.MoveTowards(waveV, 0f, dt * 3f);
            Pose(dt, vel, hands);
        }

        Vector2 Move(Vector2 dir, float v, float dt, float max = 99f)
        {
            var next = Pos + dir * Mathf.Min(max, v * dt);
            if (Physics2D.OverlapCircle(next + dir * 0.2f, 0.2f, Layers.MoveMask) || (next - home).sqrMagnitude > 9f * 9f) return Vector2.zero;
            transform.position = next; return dir * v;
        }

        float lookAng; bool faceLeft, lookInit;
        void Pose(float dt, Vector2 vel, bool hands)
        {
            // menoleh dihaluskan + histeresis arah hadap (tidak berkedip kiri-kanan)
            float want = Mathf.Atan2(look.y, look.x) * Mathf.Rad2Deg;
            if (!lookInit) { lookInit = true; lookAng = want; faceLeft = look.x < 0f; }
            lookAng = Mathf.MoveTowardsAngle(lookAng, want, (panicT > 0f ? 400f : 160f) * dt);
            var sd = new Vector2(Mathf.Cos(lookAng * Mathf.Deg2Rad), Mathf.Sin(lookAng * Mathf.Deg2Rad));
            if (faceLeft ? sd.x > 0.3f : sd.x < -0.3f) faceLeft = !faceLeft;
            rig.Face(faceLeft);
            rig.motion.aiming = hands;
            rig.Tick(dt, Pos + sd * 5f + new Vector2(0f, hands ? -0.8f : 0f), vel, -1f, waveV);
        }
    }
}
