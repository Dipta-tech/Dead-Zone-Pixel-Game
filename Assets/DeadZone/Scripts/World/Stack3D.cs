using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace DeadZone
{
    // "Sprite stacking": sprite tampak-atas ditumpuk berlapis-lapis ke atas (sumbu -z) dengan lapisan bawah
    // lebih gelap, sehingga di kamera 3D miring mobil, bus, tank, peti, dan tong terlihat punya badan/tinggi
    // (bukan stiker datar). Sprite asli tetap dipakai logika game (ganti sprite, kedip kena tembak, dll.);
    // ia hanya disembunyikan dan disalin ke lapisan setiap frame. Urutan gambar mengikuti posisi y seperti
    // karakter, jadi karakter di belakang kendaraan tertutup badannya.
    public class Stack3D : MonoBehaviour
    {
        public SpriteRenderer baseSr;
        public bool depthSort = true;
        public float sortYOffset;
        public float height;
        SpriteRenderer[] layers;
        float[] shade;
        readonly System.Collections.Generic.List<SpriteRenderer> attached = new System.Collections.Generic.List<SpriteRenderer>();

        public const float LayerGap = 0.045f;

        // Tempel sprite lain (lampu sirine dsb.) di atap tumpukan: ikut urutan gambar tumpukan.
        public void Attach(SpriteRenderer r, float extraZ = 0.02f)
        {
            if (!r) return;
            var p = r.transform.position;
            r.transform.position = new Vector3(p.x, p.y, transform.position.z - height - extraZ);
            attached.Add(r);
        }

        public static Stack3D Add(SpriteRenderer sr, float height, bool depthSort = true, float bottomShade = 0.45f)
        {
            if (!sr || height <= 0f) return null;
            int n = Mathf.Clamp(Mathf.CeilToInt(height / LayerGap) + 1, 3, 28);
            var st = sr.gameObject.AddComponent<Stack3D>();
            st.baseSr = sr; st.depthSort = depthSort; st.height = height;
            st.layers = new SpriteRenderer[n];
            st.shade = new float[n];
            float sz = Mathf.Max(0.0001f, Mathf.Abs(sr.transform.lossyScale.z));
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1);
                var go = new GameObject("Layer" + i);
                go.transform.SetParent(sr.transform, false);
                go.transform.localPosition = new Vector3(0f, 0f, -height * k / sz);
                var l = go.AddComponent<SpriteRenderer>();
                l.sortingLayerID = sr.sortingLayerID;
                l.sharedMaterial = sr.sharedMaterial == Art.Lit ? Art.LitDown : sr.sharedMaterial;
                l.sprite = sr.sprite;
                st.layers[i] = l;
                // sisi bawah gelap (bayangan kontak), makin ke atas makin terang; lapisan teratas = warna asli
                st.shade[i] = i == n - 1 ? 1f : Mathf.Lerp(bottomShade, 0.88f, k);
            }
            sr.forceRenderingOff = true;
            st.Sync();
            return st;
        }

        void LateUpdate() => Sync();

        void Sync()
        {
            if (!baseSr || layers == null) return;
            int order = depthSort ? DepthSort.OrderFor(transform.position.y + sortYOffset) - 1 : baseSr.sortingOrder;
            var c = baseSr.color;
            bool on = baseSr.enabled;
            for (int i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                if (!l) continue;
                l.enabled = on;
                if (!on) continue;
                if (l.sprite != baseSr.sprite) l.sprite = baseSr.sprite;
                var want = baseSr.sharedMaterial == Art.Lit ? Art.LitDown : baseSr.sharedMaterial;
                if (l.sharedMaterial != want) l.sharedMaterial = want;
                l.flipX = baseSr.flipX; l.flipY = baseSr.flipY;
                float s = shade[i];
                l.color = new Color(c.r * s, c.g * s, c.b * s, c.a);
                l.sortingOrder = order;
            }
            for (int i = 0; i < attached.Count; i++) if (attached[i]) attached[i].sortingOrder = order;
        }

        // Tilemap rendah (barrier beton): salinan tilemap ditumpuk ke atas tanpa collider.
        public static List<Renderer> StackTilemap(Tilemap src, float height, int layersCount)
        {
            var all = new List<Renderer>(); if (!src) return all;
            var b = src.cellBounds;
            var tiles = src.GetTilesBlock(b);
            var srcR = src.GetComponent<TilemapRenderer>();
            int order = srcR ? srcR.sortingOrder : 0; if (srcR) all.Add(srcR);
            src.color = new Color(0.5f, 0.5f, 0.5f, 1f);
            for (int i = 1; i < layersCount; i++)
            {
                float k = i / (float)(layersCount - 1);
                var tm = Level.NewTilemap(src.transform.parent, src.name + "_L" + i, order, false);
                tm.transform.localPosition = src.transform.localPosition + new Vector3(0f, 0f, -height * k);
                tm.SetTilesBlock(b, tiles);
                for (int x = b.xMin; x < b.xMax; x++)
                    for (int y = b.yMin; y < b.yMax; y++)
                    {
                        var p = new Vector3Int(x, y, 0);
                        if (src.HasTile(p)) tm.SetTransformMatrix(p, src.GetTransformMatrix(p));
                    }
                float s = i == layersCount - 1 ? 1f : Mathf.Lerp(0.55f, 0.88f, k);
                tm.color = new Color(s, s, s, 1f); all.Add(tm.GetComponent<TilemapRenderer>());
            }
            return all;
        }
    }
}
