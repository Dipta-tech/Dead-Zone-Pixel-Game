using System.Linq;
using UnityEngine;

namespace DeadZone
{
    // Perintah uji untuk Claude (dipanggil lewat ClaudeBridge "exec DeadZone.DevCommands.X arg").
    // Tidak dipakai oleh gameplay biasa.
    public static class DevCommands
    {
        public static bool AutoAim;

        public static string Status()
        {
            var g = Game.I;
            if (!g) return "no game";
            var pl = Player.I;
            string s = $"state={g.State} t={Time.time:F1} fps={1f / Mathf.Max(0.0001f, Time.smoothDeltaTime):F0} scale={Time.timeScale}";
            if (g.run != null) s += $" credits={g.run.credits} next={g.run.nextMission} kills={g.run.kills}";
            if (pl) s += $" player=({pl.transform.position.x:F1},{pl.transform.position.y:F1}) hp={pl.hp:F0} ar={pl.armor:F0} weapon={pl.cur} mag={pl.mag[(int)pl.cur]} res={pl.reserve[(int)pl.cur]}";
            s += $" enemies={Enemy.Alive.Count} active={Enemy.Alive.Count(e => e.Active)}";
            if (Mission.I) s += $" obj='{Mission.I.ObjectiveText}' keys={Mission.I.redKey}/{Mission.I.blueKey} time={Mission.I.time:F0}";
            if (Boss.I) s += $" boss={Boss.I.hp:F0}/{Boss.I.phase} {Boss.I.StateName} at {Boss.I.transform.position}";
            return s;
        }

        public static string Call(string what)
        {
            var g = Game.I;
            switch (what)
            {
                case "newgame": g.NewGame(); break;
                case "start": g.StartMission(); break;
                case "begin": g.BeginPlay(); break;
                case "pause": g.Pause(); break;
                case "resume": g.Resume(); break;
                case "menu": g.ShowMainMenu(); break;
                case "retry": g.Retry(); break;
                case "armory": g.ShowArmory(); break;
                case "after": g.AfterMissionComplete(new MissionResult { number = g.run.nextMission - 1 }); break;
                case "extract": DeadZone.Mission.I.Extract(); break;
                case "grenade": Grenade.Throw(Player.I.transform.position, (Vector2)Player.I.transform.position + Player.I.AimDir * 5f); break;
                case "die": Player.I.maxHp = 100; Player.I.hp = 1; Player.I.TakeDamage(new DamageInfo { amount = 999, dir = Vector2.right }); break;
                default: return "?";
            }
            return Status();
        }

        // Lompat ke misi N dengan semua senjata (uji cepat).
        public static string GoMission(string n)
        {
            var g = Game.I;
            g.run = new RunState { nextMission = int.Parse(n), hasShotgun = true, hasRifle = true, hasSmg = true, hasSniper = true, hasM60 = true, hasScar = true, m60Reserve = 200, scarReserve = 300, shotgunReserve = 60, rifleReserve = 300, smgReserve = 280, sniperReserve = 40, grenades = 9, credits = 500 };
            g.StartMission();
            g.BeginPlay();
            if (Level.I && Level.I.Hospital) Chapter2Intro.Retry(); // uji cepat chapter 2: sisa gerombolan di atap
            return Status();
        }

        public static string God() { if (Player.I) { Player.I.maxHp = Player.I.hp = 99999; } return Status(); }
        public static string Auto(string on) { AutoAim = on == "on"; return "auto=" + AutoAim; }

        public static string Teleport(string xy)
        {
            var p = xy.Split(' ');
            var pos = new Vector2(float.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture), float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            Player.I.transform.position = pos;
            Player.I.GetComponent<Rigidbody2D>().position = pos;
            CameraRig.I.Snap(pos);
            return Status();
        }

        public static string KillAll()
        {
            foreach (var e in Enemy.Alive.ToArray()) e.TakeDamage(new DamageInfo { amount = 9999, dir = Vector2.right });
            return Status();
        }

        public static string Near()
        {
            var p = Player.I.transform.position;
            return string.Join(" ", Physics2D.OverlapCircleAll(p, 1.5f).Select(c => c.name + "@" + c.gameObject.layer));
        }

        public static string Keys() { Mission.I.CollectKey(true); Mission.I.CollectKey(false); return Status(); }

        public static string Where(string what)
        {
            var lv = Level.I;
            if (!lv) return "no level";
            switch (what)
            {
                case "keys": return string.Join(" ", lv.keycards.Select(k => (k.red ? "R" : "B") + k.pos));
                case "doors": return string.Join(" ", lv.doors.Select(d => d.kind + "" + d.Center + (d.BlocksPath ? "#" : "")));
                case "rooms": return string.Join(" ", lv.rooms.Select(r => r.id + r.interior.center.ToString()));
                case "extract": return lv.extraction ? lv.extraction.transform.position + " active=" + lv.extraction.active : "-";
                case "boss": return Boss.I ? Boss.I.transform.position + " awake=" + Boss.I.Awake : "-";
                case "ambush": return string.Join(" ", lv.ambushes.Select(a => a.data.id + " " + a.zone.center + " trig=" + a.triggered + " clr=" + a.cleared));
            }
            return "?";
        }
    }
}
