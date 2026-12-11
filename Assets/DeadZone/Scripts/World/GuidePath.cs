using System.Collections.Generic;
using UnityEngine;

namespace DeadZone
{
    // Penunjuk arah: mencari jalan nyata ke tujuan lalu memberi titik berikutnya yang harus didatangi, yaitu gerbang
    // (atau mulut lorong) tempat jalan itu keluar dari ruangan pemain. Gerbang kartu yang kuncinya belum dipunya dihindari.
    public class GuidePath
    {
        readonly Level lv; readonly FlowField field; readonly Dictionary<Vector2Int, Door> gates = new Dictionary<Vector2Int, Door>();
        Vector2 goal; int keys = -1; float timer; Vector2 point; bool passage;

        public GuidePath(Level level)
        {
            lv = level; field = new FlowField(lv.W, lv.H);
            for (int x = 0; x < lv.W; x++) for (int y = 0; y < lv.H; y++) field.SetBlocked(x, y, Level.IsSolidChar(lv.At(x, y)));
            foreach (var d in lv.doors) foreach (var c in d.cells) gates[c] = d;
        }

        // pass = titiknya gerbang/lorong yang harus dilewati; false = tujuannya sendiri
        public Vector2 Next(Vector2 from, Vector2 to, out bool pass)
        {
            var ms = Mission.I; int k = (ms.redKey ? 1 : 0) + (ms.blueKey ? 2 : 0); foreach (var d in lv.doors) if (d.unlockedByKey) k += 4;
            timer -= Time.deltaTime;
            if (k != keys || (to - goal).sqrMagnitude > 9f) { keys = k; goal = to; timer = 0f; Solve(from, ms); }
            if (timer <= 0f) { timer = 0.15f; passage = Walk(from, out point); }
            pass = passage; return passage ? point : to;
        }

        void Solve(Vector2 from, Mission ms)
        {
            var g = Level.Cell(goal); var p = Level.Cell(from); int far = int.MaxValue; var o = g;
            if (field.Blocked(g.x, g.y)) // titik tujuan tertimpa properti: pakai petak kosong terdekat
                for (int x = -8; x <= 8; x++) for (int y = -8; y <= 8; y++) if (x * x + y * y < far && Open(o.x + x, o.y + y)) { far = x * x + y * y; g = new Vector2Int(o.x + x, o.y + y); }
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (var kv in gates)
                {
                    var d = kv.Value; bool shut = pass == 0 && !d.unlockedByKey && ((d.kind == DoorKind.Red && !ms.redKey) || (d.kind == DoorKind.Blue && !ms.blueKey));
                    field.SetBlocked(kv.Key.x, kv.Key.y, shut);
                }
                field.Compute(g.x, g.y);
                if (Nearest(ref p)) return; // kalau buntu tanpa kartu, tunjukkan saja jalan lewat gerbang terkunci
            }
        }

        bool Open(int x, int y) => !field.Blocked(x, y) && !field.Blocked(x + 1, y) && !field.Blocked(x - 1, y) && !field.Blocked(x, y + 1) && !field.Blocked(x, y - 1);

        bool Nearest(ref Vector2Int c)
        {
            int best = FlowField.Unreached; var o = c;
            if (field.Dist(c.x, c.y) != best) return true;
            for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) { int d = field.Dist(o.x + x, o.y + y); if (d < best) { best = d; c = new Vector2Int(o.x + x, o.y + y); } }
            return best != FlowField.Unreached;
        }

        // satu petak lebih dekat ke tujuan; false = sudah sampai / buntu
        bool Step(ref Vector2Int c)
        {
            int best = field.Dist(c.x, c.y); if (best == 0) return false;
            var n = c;
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (x != 0 && y != 0 && (field.Blocked(c.x + x, c.y) || field.Blocked(c.x, c.y + y))) continue;
                    int q = field.Dist(c.x + x, c.y + y); if (q < best) { best = q; n = new Vector2Int(c.x + x, c.y + y); }
                }
            if (n == c) return false;
            c = n; return true;
        }

        // Jalan lengkap ke tujuan untuk peta: satu titik tiap 3 petak, dihitung dari tujuan supaya titiknya tidak bergeser saat pemain berjalan.
        public void Path(Vector2 from, List<Vector2> pts)
        {
            pts.Clear(); var c = Level.Cell(from);
            if (keys < 0 || !Nearest(ref c)) return;
            for (int i = 0; i < 2000; i++) { pts.Add(Level.Center(c.x, c.y)); if (!Step(ref c)) break; }
            int n = pts.Count, k = 0;
            for (int i = 0; i < n; i++) if ((n - 1 - i) % 3 == 0) pts[k++] = pts[i];
            pts.RemoveRange(k, n - k);
        }

        bool Walk(Vector2 from, out Vector2 at)
        {
            at = goal; var c = Level.Cell(from); var room = lv.RoomAt(from); if (room != null && room == lv.RoomAt(goal)) return false;
            gates.TryGetValue(c, out var inside); if (!Nearest(ref c)) return false;
            int left = -1; var mouth = goal;
            for (int i = 0; i < 2000; i++)
            {
                if (gates.TryGetValue(c, out var d) && d != inside) { at = d.Center; return true; }
                if (left < 0 && (room != null ? !room.interior.Contains(Level.Center(c.x, c.y)) : lv.RoomAt(Level.Center(c.x, c.y)) != null)) { left = 16; mouth = Level.Center(c.x, c.y); }
                if (left >= 0 && left-- == 0) { at = mouth; return true; } // keluar ruangan dan gerbangnya masih jauh: tunjuk mulut lorongnya
                if (!Step(ref c)) return false;
            }
            return false;
        }
    }
}
