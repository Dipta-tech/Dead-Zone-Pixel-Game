using UnityEngine;

namespace DeadZone
{
    // Jarak setiap sel lantai ke sel pemain (8 arah, biaya lurus 10, diagonal 14; GDD 14.4).
    // Diagonal hanya boleh bila kedua tetangga lurusnya kosong (tidak memotong sudut dinding).
    public class FlowField
    {
        public readonly int w, h;
        readonly bool[] blocked;
        readonly int[] dist;
        readonly int[] heap;
        readonly int[] heapKey;
        int heapCount;
        public const int Unreached = int.MaxValue;
        static readonly int[] DX = { 1, -1, 0, 0, 1, 1, -1, -1 };
        static readonly int[] DY = { 0, 0, 1, -1, 1, -1, 1, -1 };

        public FlowField(int width, int height)
        {
            w = width; h = height;
            blocked = new bool[w * h];
            dist = new int[w * h];
            heap = new int[w * h * 8];
            heapKey = new int[w * h * 8];
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreached;
        }

        public void SetBlocked(int x, int y, bool b) { if (In(x, y)) blocked[x + y * w] = b; }
        public bool Blocked(int x, int y) => !In(x, y) || blocked[x + y * w];
        bool In(int x, int y) => x >= 0 && y >= 0 && x < w && y < h;
        public int Dist(int x, int y) => In(x, y) ? dist[x + y * w] : Unreached;

        public void Compute(int tx, int ty)
        {
            for (int i = 0; i < dist.Length; i++) dist[i] = Unreached;
            if (!In(tx, ty)) return;
            heapCount = 0;
            int s = tx + ty * w;
            dist[s] = 0;
            Push(s, 0);
            while (heapCount > 0)
            {
                Pop(out int cur, out int d);
                if (d > dist[cur]) continue;
                int cx = cur % w, cy = cur / w;
                for (int k = 0; k < 8; k++)
                {
                    int nx = cx + DX[k], ny = cy + DY[k];
                    if (!In(nx, ny)) continue;
                    int ni = nx + ny * w;
                    if (blocked[ni]) continue;
                    if (k >= 4 && (Blocked(cx + DX[k], cy) || Blocked(cx, cy + DY[k]))) continue;
                    int nd = d + (k >= 4 ? 14 : 10);
                    if (nd < dist[ni]) { dist[ni] = nd; Push(ni, nd); }
                }
            }
        }

        // Arah gerak dari posisi dunia menuju sel tetangga dengan jarak terkecil.
        public Vector2 Dir(Vector2 p)
        {
            int cx = Mathf.FloorToInt(p.x), cy = Mathf.FloorToInt(p.y);
            int best = Dist(cx, cy);
            int bx = cx, by = cy;
            for (int k = 0; k < 8; k++)
            {
                int nx = cx + DX[k], ny = cy + DY[k];
                if (Blocked(nx, ny)) continue;
                if (k >= 4 && (Blocked(cx + DX[k], cy) || Blocked(cx, cy + DY[k]))) continue;
                int d = Dist(nx, ny);
                if (d < best) { best = d; bx = nx; by = ny; }
            }
            if (bx == cx && by == cy) return Vector2.zero;
            var v = new Vector2(bx + 0.5f, by + 0.5f) - p;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector2.zero;
        }

        void Push(int idx, int key)
        {
            int i = heapCount++;
            heap[i] = idx; heapKey[i] = key;
            while (i > 0)
            {
                int pa = (i - 1) / 2;
                if (heapKey[pa] <= heapKey[i]) break;
                Swap(i, pa); i = pa;
            }
        }

        void Pop(out int idx, out int key)
        {
            idx = heap[0]; key = heapKey[0];
            heapCount--;
            heap[0] = heap[heapCount]; heapKey[0] = heapKey[heapCount];
            int i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < heapCount && heapKey[l] < heapKey[m]) m = l;
                if (r < heapCount && heapKey[r] < heapKey[m]) m = r;
                if (m == i) break;
                Swap(i, m); i = m;
            }
        }

        void Swap(int a, int b)
        {
            (heap[a], heap[b]) = (heap[b], heap[a]);
            (heapKey[a], heapKey[b]) = (heapKey[b], heapKey[a]);
        }
    }
}
