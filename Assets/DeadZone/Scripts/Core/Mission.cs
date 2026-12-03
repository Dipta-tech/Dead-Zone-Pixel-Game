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
        public string ObjectiveText => Current != null ? Current.text : "";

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
            HUD.I?.Banner(red ? "KARTU MERAH DIDAPAT" : "KARTU BIRU DIDAPAT", red ? UIKit.Red : UIKit.Blue);
            Evaluate(true);
        }

        public void OnDoorUnlocked(Door d)
        {
            AudioManager.I.Play("sfx_door_open");
            HUD.I?.Toast(d.kind == DoorKind.Red ? "PINTU MERAH TERBUKA" : "PINTU BIRU TERBUKA", d.kind == DoorKind.Red ? UIKit.Red : UIKit.Blue);
        }

        public void AddCredits(int amount, bool fromKill)
        {
            Game.I.run.AddCredits(amount);
            if (fromKill) creditsKill += amount; else creditsPickup += amount;
        }

        public void OnEnemyKilled(Enemy e)
        {
            kills++;
            Game.I.run.kills++;
            AddCredits(e.def.credit, true);
        }

        public void OnBossTriggered() { bossTriggered = true; Evaluate(true); }

        public void OnBossDied(Boss b)
        {
            bossDead = true;
            kills++;
            Game.I.run.kills++;
            AddCredits(Balance.BossCredit, true);
            Game.I.Delay(2.5f, () => { HUD.I?.Banner("EXTRACTION AKTIF", UIKit.Green); Evaluate(true); });
        }

        public void OnAmbushStarted(AmbushZone z) => ambushActive++;
        public void OnAmbushCleared(AmbushZone z) { ambushActive = Mathf.Max(0, ambushActive - 1); Evaluate(true); }

        bool Complete(ObjectiveJson o)
        {
            switch (o.type)
            {
                case "key": return o.param == "red" ? redKey : blueKey;
                case "room":
                    {
                        var r = level.RoomById(o.param);
                        return r != null && Player.I && r.interior.Contains(Player.I.transform.position);
                    }
                case "bossroom": return bossTriggered;
                case "boss": return bossDead;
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
                case "bossroom": return level.bossTrigger ? (Vector2?)level.bossTrigger.zone.center : null;
                case "boss": return level.boss ? (Vector2?)level.boss.transform.position : null;
                case "extract": return level.extraction ? (Vector2?)level.extraction.transform.position : null;
            }
            return null;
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
            r.bonus = 100 * number;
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
