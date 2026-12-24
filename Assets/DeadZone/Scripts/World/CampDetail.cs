using System;
using System.Collections.Generic;
using UnityEngine;
using MB = DeadZone.HeliModel.MB;

namespace DeadZone
{
    // Bahan HD benda pos militer. Polanya dihitung per piksel di shader DZCar (uv.x = 5..8), jadi tetap tajam dari dekat:
    // 5 loreng baja, 6 kayu berpapan, 7 baja bercat yang usang (truk, drum, menara), 8 karung goni berjahit.
    // Data bentuknya dititipkan di MB.l (TEXCOORD1): jarak ke tepi untuk 5 & 7, posisi di papan untuk 6, arah di karung untuk 8.
    public static partial class CampModel
    {
        internal const float CamoMat = 5f, WoodMat = 6f, SteelMat = 7f, SackMat = 8f;

        // Segitiga sejak `tri` (yang warnanya lolos `pick`) diberi bahan `mat`, dan tiap titiknya menyimpan jarak ke 4 tepi terdekat
        // dari bidangnya: dipakai shader untuk cat terkelupas tepat di tepi pelat.
        internal static void Edges(MB b, int tri, float mat, float code, Func<Color, bool> pick = null)
        {
            var list = new List<int>(); int keep = tri;
            for (int i = tri; i < b.t.Count; i += 3)
            {
                int p = b.t[i], q = b.t[i + 1], r = b.t[i + 2]; bool flat = Vector3.Cross(b.v[q] - b.v[p], b.v[r] - b.v[p]).sqrMagnitude < 1e-12f;
                if (!flat && b.uv[p].x < 0.5f && (pick == null || pick(b.c[p]))) { list.Add(p); list.Add(q); list.Add(r); }
                else if (!flat) { b.t[keep] = p; b.t[keep + 1] = q; b.t[keep + 2] = r; keep += 3; }
            }
            b.t.RemoveRange(keep, b.t.Count - keep); int n = list.Count / 3; if (n == 0) return;

            // sambungan halus antar segitiga (normal kedua titiknya sama) digabung jadi satu bidang; sisanya tepi
            var ids = new Dictionary<Vector3Int, int>(); int Id(Vector3 v) { var k = Vector3Int.RoundToInt(v * 2000f); if (!ids.TryGetValue(k, out int j)) ids[k] = j = ids.Count; return j; }
            var map = new Dictionary<(int, int), List<int>>(); var at = new int[n * 3]; for (int i = 0; i < at.Length; i++) at[i] = Id(b.v[list[i]]);
            (int, int) Key(int e) { int x = at[e], y = at[e / 3 * 3 + (e + 1) % 3]; return x < y ? (x, y) : (y, x); }
            Vector3 NormalAt(int e, int id) { int s = e / 3 * 3; for (int k = 0; k < 3; k++) if (at[s + k] == id) return b.n[list[s + k]]; return Vector3.zero; }
            for (int e = 0; e < at.Length; e++) { var k = Key(e); if (!map.TryGetValue(k, out var l)) map[k] = l = new List<int>(2); l.Add(e); }
            var root = new int[n]; for (int i = 0; i < n; i++) root[i] = i; int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
            var hard = new bool[at.Length];
            foreach (var kv in map)
            {
                bool soft = kv.Value.Count == 2; if (soft) { int x = kv.Value[0], y = kv.Value[1]; soft = Vector3.Dot(NormalAt(x, kv.Key.Item1), NormalAt(y, kv.Key.Item1)) > 0.97f && Vector3.Dot(NormalAt(x, kv.Key.Item2), NormalAt(y, kv.Key.Item2)) > 0.97f; if (soft) root[Find(x / 3)] = Find(y / 3); }
                if (!soft) foreach (int e in kv.Value) hard[e] = true;
            }
            var rim = new Dictionary<int, List<(Vector3 a, Vector3 d, float len)>>();
            for (int e = 0; e < at.Length; e++)
            {
                if (!hard[e]) continue; int g = Find(e / 3); if (!rim.TryGetValue(g, out var l)) rim[g] = l = new List<(Vector3, Vector3, float)>();
                Vector3 p = b.v[list[e]], q = b.v[list[e / 3 * 3 + (e + 1) % 3]]; l.Add((p, (q - p).normalized, (q - p).magnitude));
            }

            b.Pad(); float[] best = new float[4]; int[] pickE = new int[4];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 4; k++) { best[k] = 1e9f; pickE[k] = -1; }
                var mid = (b.v[list[i * 3]] + b.v[list[i * 3 + 1]] + b.v[list[i * 3 + 2]]) / 3f;
                if (rim.TryGetValue(Find(i), out var l))
                    for (int j = 0; j < l.Count; j++)
                    {
                        var s = l[j]; float d = (s.a + s.d * Mathf.Clamp(Vector3.Dot(mid - s.a, s.d), 0f, s.len) - mid).sqrMagnitude;
                        for (int k = 0; k < 4; k++) if (d < best[k]) { for (int m = 3; m > k; m--) { best[m] = best[m - 1]; pickE[m] = pickE[m - 1]; } best[k] = d; pickE[k] = j; break; }
                    }
                int f = b.v.Count;
                for (int c = 0; c < 3; c++)
                {
                    int o = list[i * 3 + c]; var v = b.v[o]; var w = new Vector4(9f, 9f, 9f, 9f);
                    for (int k = 0; k < 4; k++) if (pickE[k] >= 0) { var s = l[pickE[k]]; w[k] = Mathf.Round(Vector3.Cross(v - s.a, s.d).magnitude * 1000f) / 1000f; }
                    b.v.Add(v); b.n.Add(b.n[o]); b.c.Add(b.c[o]); b.uv.Add(new Vector2(mat, code)); b.l.Add(w);
                }
                b.Tri(f, f + 1, f + 2);
            }
        }

        // cat loreng: semua segitiga sejak `tri`; lumpur naik dari bawah sampai mudH
        static void Paint(MB b, int tri, float seed, float mudH) => Edges(b, tri, CamoMat, Mathf.Round(seed) + Mathf.Clamp(mudH, 0f, 0.95f));

        // baja bercat usang untuk semua bagian yang warnanya salah satu dari `cols`
        internal static void Worn(MB b, int seed, params Color[] cols)
        {
            var lin = new Color[cols.Length]; for (int i = 0; i < cols.Length; i++) lin[i] = Lin(cols[i]);
            Edges(b, 0, SteelMat, seed, c => { foreach (var q in lin) if (Mathf.Abs(c.r - q.r) + Mathf.Abs(c.g - q.g) + Mathf.Abs(c.b - q.b) < 0.002f) return true; return false; });
        }

        // balok / bilah kayu: serat mengikuti sisi terpanjang, bidang lebar terbagi jadi papan-papan
        internal static void WoodBox(MB b, Vector3 c, Vector3 s, Color col)
        {
            b.Pad(); int f = b.v.Count; var m = b.m; b.m = Matrix4x4.identity; b.Box(Vector3.zero, s, col); b.m = m;
            int a = s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2; var w = m.MultiplyPoint3x4(c); float seed = Mathf.Floor(Mathf.Repeat(w.x * 12.9f + w.y * 37.7f + w.z * 71.3f + s.x * 9f, 60f));
            for (int i = f; i < b.v.Count; i++)
            {
                var p = b.v[i]; var n = b.n[i]; int k = Mathf.Abs(n.x) > 0.5f ? 0 : Mathf.Abs(n.y) > 0.5f ? 1 : 2; // sumbu bidang
                int u = k == a ? (a + 1) % 3 : a, v = 3 - k - u;
                b.l.Add(new Vector4(p[u], p[v], s[u] * 0.5f, s[v] * 0.5f)); b.uv[i] = new Vector2(WoodMat, seed + (k == a ? 0.5f : 0f));
                b.v[i] = m.MultiplyPoint3x4(c + p); b.n[i] = m.MultiplyVector(n).normalized;
            }
        }

        // karung goni: elips dengan jahitan; `r.x` atau `r.y` yang terpanjang jadi arah panjang karung
        static void Bag(MB b, Vector3 c, Vector3 r, Color col, int seg)
        {
            b.Pad(); int f = b.v.Count; var m = b.m; b.m = Matrix4x4.identity; b.Ball(Vector3.zero, r, col, seg); b.m = m; bool turn = r.y > r.x; var w = m.MultiplyPoint3x4(c); float seed = Mathf.Floor(Mathf.Repeat(w.x * 31.7f + w.y * 17.3f + w.z * 53.9f, 60f));
            for (int i = f; i < b.v.Count; i++)
            {
                var p = b.v[i]; var d = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z);
                b.l.Add(new Vector4(turn ? d.y : d.x, turn ? d.x : d.y, d.z, Mathf.Max(r.x, r.y))); b.uv[i] = new Vector2(SackMat, seed);
                b.v[i] = m.MultiplyPoint3x4(c + p); b.n[i] = m.MultiplyVector(b.n[i]).normalized;
            }
        }
    }
}
