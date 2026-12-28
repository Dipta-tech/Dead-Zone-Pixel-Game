using UnityEngine;

namespace DeadZone
{
    public class MissionResult
    {
        public int number, kills, creditsKill, creditsPickup, bonus;
        public float time, accuracy;
        public int Total => creditsKill + creditsPickup + bonus;
    }

    // Objektif, kartu akses, credit, statistik, dan akhir misi (GDD 16, 27.2 MissionManager).
    public class Mission : MonoBehaviour
    {
        public static Mission I;
        internal static void ResetStatics() { I = null; }
        public int number;
        public Level level;
        public bool redKey, blueKey;
        public int objIndex;
        public float time;
        public int kills, creditsKill, creditsPickup, shotsFired, shotsHit;
        public bool done, failed;
        bool bossTriggered, bossDead;
        int ambushActive;
        Room lastRoom;

        ObjectiveJson[] Objs => level.data.objectives;
        public ObjectiveJson Current => objIndex < Objs.Length ? Objs[objIndex] : null;
        public string objectiveOverride; // diisi selama evakuasi helikopter (hitung mundur)
        public bool CardCall => level && level.HoldDone && Current != null && Current.type == "key" && Current.param == "blue"; // camp sudah dipertahankan, kartu LV 2 belum diambil
        public string ObjectiveText => !string.IsNullOrEmpty(objectiveOverride) ? objectiveOverride : Current != null ? Current.text : "";

        public void Init(int n, Level lv)
        {
            I = this;
            number = n;
            level = lv;
            Evaluate(false);
        }

        void OnDestroy() { if (I == this) I = null; }

        public bool HasKey(bool red) => red ? redKey : blueKey;

        public void CollectKey(bool red)
        {
            if (red) redKey = true; else blueKey = true;
            AudioManager.I.Play("sfx_keycard_pickup");
            HUD.I?.Banner(red ? "KARTU AKSES LV 1" : "KARTU AKSES LV 2", red ? UIKit.Red : UIKit.Blue);
            Evaluate(true);
        }

        public void OnDoorUnlocked(Door d)
        {
            AudioManager.I.Play("sfx_door_open");
            HUD.I?.Toast(d.kind == DoorKind.Red ? "PINTU AKSES LV 1 TERBUKA" : "PINTU AKSES LV 2 TERBUKA", d.kind == DoorKind.Red ? UIKit.Red : UIKit.Blue);
        }

        float payAcc; // sisa pecahan bayaran kill (KillPay < 1)
        public void AddCredits(int amount, bool fromKill)
        {
            if (fromKill)
            {
                payAcc += amount * Balance.KillPay(number);
                amount = Mathf.FloorToInt(payAcc); payAcc -= amount;
                if (amount <= 0) return;
            }
            if (number == 1) { amount = Mathf.Min(amount, Balance.Ch1EarnCap - creditsKill - creditsPickup); if (amount <= 0) return; }
            Game.I.run.AddCredits(amount);
            if (fromKill) creditsKill += amount; else creditsPickup += amount;
        }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
            Game.I.run.kills++;
            AddCredits(e.def.credit, true);
            // Tiap 10 kill dalam satu misi muncul pesan dan bonus credit kecil.
            if (kills % 10 == 0)
            {
                AddCredits(25, true); // tanpa pesan "xx KILL!": uang & jumlah kill sudah tampil di kanan atas HUD
            }
        }

        public void OnSurvivorsRescued() => Evaluate(true);
        public void Refresh() => Evaluate(true);
        public ObjectiveJson[] Objectives => Objs;

        public void OnBossTriggered() { bossTriggered = true; Evaluate(true); }

        public void OnBossDied(Boss b)
        {
            bossDead = true;
            kills++;
            Game.I.run.kills++;
            AddCredits(Balance.BossCredit, true);
            Game.I.Delay(2.5f, () => { HUD.I?.Banner("MENUJU LANDASAN HELIKOPTER!", UIKit.Green); Evaluate(true); });
        }

        public void OnAmbushStarted(AmbushZone z) => ambushActive++;
        public void OnAmbushCleared(AmbushZone z) { ambushActive = Mathf.Max(0, ambushActive - 1); Evaluate(true); }

        bool Complete(ObjectiveJson o)
        {
            // Retry di lobi (titik simpan 4): urusan lantai 3 sudah beres walau petanya dibangun ulang
            if (level.Hospital && HospitalLift.Stage >= 4 && (o.type == "room" || o.type == "fuse" || o.type == "power")) return true;
            switch (o.type)
            {
                case "key": return o.param == "red" ? redKey : blueKey;
                case "room":
                    {
                        var r = level.RoomById(o.param);
                        return r != null && Player.I && r.interior.Contains(Player.I.transform.position);
                    }
                case "bossroom": return bossTriggered || bossDead;
                case "boss": return bossDead;
                case "rescue": return Survivor.Rescued;
                case "lift": return HospitalLift.Down; // lift atap -> lantai 5 (HospitalLift.cs)
                case "svclift": return HospitalLift.Fell; // lift barang lantai 5 -> macet -> lantai 4
                case "stairs": return HospitalLift.Stage >= 3; // tangga darurat lantai 4 -> lantai 3
                case "fuse": return HospitalPower.HasFuse;
                case "power": return HospitalPower.On;
                case "exitlift": return HospitalLift.Stage >= 4; // lift lantai 3 -> lobi lantai dasar
                // hexit (pintu utama -> jalanan kota) & subway (turun ke stasiun -> Extract) selesai karena ganti peta / tamat
                default: return false; // extract: selesai lewat Extract()
            }
        }

        void Evaluate(bool announce)
        {
            bool changed = false;
            while (Current != null && Current.type != "extract" && Complete(Current)) { objIndex++; changed = true; }
            if (Current != null && Current.type == "extract" && level.extraction && !level.extraction.active)
            {
                if (!level.data.hasBoss || bossDead) level.extraction.Activate();
            }
            if (changed && announce) HUD.I?.ObjectiveChanged();
        }

        // Titik tujuan untuk panah penunjuk objektif.
        public Vector2? Target()
        {
            var o = Current;
            if (o == null) return null;
            switch (o.type)
            {
                case "key":
                    {
                        var k = level.keycards.Find(c => c.red == (o.param == "red"));
                        return k != null && k.pickup ? (Vector2?)k.pos : null;
                    }
                case "room":
                    if (!string.IsNullOrEmpty(o.target) && o.target.StartsWith("door:"))
                    {
                        var kind = o.target.EndsWith("R") ? DoorKind.Red : DoorKind.Blue;
                        var d = level.doors.Find(x => x.kind == kind);
                        if (d) return d.Center;
                    }
                    return level.RoomById(o.param)?.interior.center;
                case "rescue":
                    {
                        var d = level.doors.Find(x => x.kind == DoorKind.Red);
                        if (d && !d.unlockedByKey) return d.Center;
                        if (Survivor.All.Count > 0 && Survivor.All[0]) return Survivor.All[0].transform.position;
                        return level.RoomById(o.param)?.interior.center;
                    }
                case "bossroom":
                    {
                        Door d = null; Vector2 at = Player.I ? (Vector2)Player.I.transform.position : Vector2.zero; // arena boss punya dua gerbang biru: pilih yang terdekat
                        foreach (var x in level.doors) { if (x.kind != DoorKind.Blue) continue; if (x.unlockedByKey) { d = x; break; } if (!d || (x.Center - at).sqrMagnitude < (d.Center - at).sqrMagnitude) d = x; }
                        if (d && !d.unlockedByKey && !string.IsNullOrEmpty(o.target)) return d.Center;
                        return level.bossTrigger ? (Vector2?)level.bossTrigger.zone.center : null;
                    }
                case "boss": return level.boss ? (Vector2?)level.boss.transform.position : null;
                case "lift": return HospitalLift.Roof ? (Vector2?)HospitalLift.Roof.Front : null;
                case "svclift": return HospitalLift.Service ? (Vector2?)HospitalLift.Service.Front : null;
                case "fuse": return HospitalWorld.FusePos;
                case "power": return HospitalWorld.PanelPos + Vector2.down * 0.4f;
                case "exitlift": return HospitalLift.Ground ? (Vector2?)HospitalLift.Ground.Front : null;
                case "hexit": return HospitalWorld.MainExit + Vector2.down * 2.5f;
                case "subway": return StreetWorld.Station;
                case "stairs": return HospitalWorld.Exit;
                case "extract": if (bossTriggered && !bossDead && level.boss) return level.boss.transform.position; return level.extraction ? (Vector2?)level.extraction.transform.position : null;
            }
            return null;
        }

        // Titik yang ditunjuk panah: gerbang berikutnya di jalan menuju tujuan, atau tujuannya sendiri bila sudah seruangan.
        GuidePath guide;
        public void Route(System.Collections.Generic.List<Vector2> pts) // jalur lengkap untuk peta
        {
            if (guide == null || !Player.I || !Target().HasValue) pts.Clear(); else guide.Path(Player.I.transform.position, pts);
        }

        public Vector2? Waypoint(out bool gate)
        {
            gate = false; var t = Target(); if (!t.HasValue || !Player.I) return t;
            var o = Current; var to = t.Value;
            if (o.type == "rescue" && level.RoomById(o.param) != null) to = level.RoomById(o.param).interior.center;
            if (o.type == "bossroom" && level.bossTrigger) to = level.bossTrigger.zone.center;
            if (o.type == "rescue" && Survivor.All.Count > 0 && Survivor.All[0]) to = Survivor.All[0].transform.position;
            if (guide == null) guide = new GuidePath(level);
            Vector2 at = Player.I.transform.position; var next = guide.Next(at, to, out gate);
            if (level.massacre.width > 1f && level.massacre.Contains(at)) { var cg = CampModel.GateWay(at, to); if (cg.HasValue) { gate = true; return cg; } } // jalan tol -> pos militer: lewat gerbang dulu
            return next;
        }

        void Update()
        {
            if (Game.I.State != GameState.Playing || done || failed) return;
            time += Time.deltaTime;
            Evaluate(true);
            var pl = Player.I;
            if (!pl) return;
            var room = level.RoomAt(pl.transform.position);
            if (room != null && room != lastRoom)
            {
                lastRoom = room;
                HUD.I?.RoomName(room.name);
                // baru saja melewati gerbangnya: tulisan besar seperti di jalan tol
                string area = level.Hospital ? null : room.id == "R7" ? "CORRIDOR A" : room.id == "R8" ? "CORRIDOR B" : room.id == "R6" ? "AREA HELIPAD" : null;
                if (area != null) HUD.I?.Area(area);
            }
            int active = 0;
            foreach (var e in Enemy.Alive) if (e.Active) active++;
            bool bossFight = level.boss && level.boss.Awake && !level.boss.IsDead;
            if (!bossFight) AudioManager.I.SetCombat(active >= 6 || ambushActive > 0);
        }

        public void PlayerDied()
        {
            if (failed || done) return;
            failed = true;
            Game.I.Delay(1.5f, () => Game.I.ShowGameOver(Result()));
        }

        public void Extract()
        {
            if (done || failed) return;
            done = true;
            var r = Result();
            r.bonus = Balance.MissionBonus(number);
            Game.I.run.AddCredits(r.bonus);
            Game.I.run.timeSeconds += time;
            if (Player.I) Player.I.WriteBack(Game.I.run);
            Game.I.MissionComplete(r);
        }

        MissionResult Result() => new MissionResult
        {
            number = number, kills = kills, creditsKill = creditsKill, creditsPickup = creditsPickup, time = time,
            accuracy = shotsFired > 0 ? shotsHit / (float)shotsFired : 0f
        };
    }
}
