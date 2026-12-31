using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace DeadZone
{
    // Semua efek singkat yang di-pool: animasi sekali jalan, tracer, cahaya kilat,
    // decal darah/bangkai/hangus (maks. 200, yang tertua dipakai ulang), selongsong, aba-aba serangan.
    public class FX : MonoBehaviour
    {
        public static FX I;
        internal static void ResetStatics() { I = null; beam = null; solid = null; }
        Transform root;

        class OneShot { public SpriteRenderer sr; public SpriteAnim anim; public float life; public Vector3 vel; public float drag; }
        class Tracer { public SpriteRenderer sr; public float t, life; public Color c; }
        class Flash { public Light2D l; public float t, life, intensity; }
        class Shell { public bool air; public SpriteRenderer sr; public Vector2 vel; public float spin, t; public float z, vz; public Vector2 pos; }

        readonly List<OneShot> shots = new List<OneShot>();
        readonly Stack<OneShot> shotPool = new Stack<OneShot>();
        readonly List<Tracer> tracers = new List<Tracer>();
        readonly Stack<Tracer> tracerPool = new Stack<Tracer>();
        readonly List<Flash> flashes = new List<Flash>();
        readonly Stack<Flash> flashPool = new Stack<Flash>();
        readonly List<Shell> shells = new List<Shell>();
        readonly Queue<SpriteRenderer> decals = new Queue<SpriteRenderer>();
        readonly Queue<SpriteRenderer> shellDecals = new Queue<SpriteRenderer>();

        public static void Create(Transform parent)
        {
            var go = new GameObject("FX");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<FX>();
            I.root = go.transform;
        }

        // Dipanggil saat level dibangun ulang: semua efek level lama dibuang.
        public void Clear()
        {
            foreach (Transform c in root) Destroy(c.gameObject);
            shots.Clear(); shotPool.Clear(); tracers.Clear(); tracerPool.Clear(); flashes.Clear(); flashPool.Clear();
            shells.Clear(); decals.Clear(); shellDecals.Clear();
        }

        // ------------------------------------------------------------ animasi
        public SpriteRenderer Anim(string sheet, Vector2 pos, float angle = 0f, float fps = 20f, int order = Order.Fx,
            Material mat = null, float scale = 1f, Color? color = null, Vector2 vel = default, float drag = 0f, float velZ = 0f)
        {
            OneShot s = shotPool.Count > 0 ? shotPool.Pop() : NewShot();
            s.sr.gameObject.SetActive(true);
            s.sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            s.sr.transform.localScale = Vector3.one * scale;
            s.sr.sortingOrder = order;
            s.sr.sharedMaterial = mat ? mat : Art.Unlit;
            s.sr.color = color ?? Color.white; s.sr.flipX = false;
            var frames = Art.Frames(sheet);
            s.anim.Play(frames, fps, false, true);
            s.life = frames.Length / fps;
            s.vel = new Vector3(vel.x, vel.y, velZ); s.drag = drag;
            shots.Add(s);
            return s.sr;
        }

        OneShot NewShot()
        {
            var sr = Art.MakeSprite("fx", root, null, Order.Fx);
            var a = sr.gameObject.AddComponent<SpriteAnim>();
            a.target = sr;
            return new OneShot { sr = sr, anim = a };
        }

        // ------------------------------------------------------------- tracer
        public void Line(Vector2 a, Vector2 b, Color c, float width = 1f / 16f, float life = 0.06f) => Line3(a, b, c, width, life);

        // tracer di ruang 3D (z negatif = di atas tanah)
        public void Line3(Vector3 a, Vector3 b, Color c, float width, float life, bool flat = false) // flat: tebalnya rata (petir), bukan meruncing seperti peluru
        {
            Tracer t = tracerPool.Count > 0 ? tracerPool.Pop() : NewTracer();
            t.sr.gameObject.SetActive(true);
            t.sr.sprite = flat ? SolidBeam() : BeamSprite(); Stretch(t.sr.transform, a, b, width);
            t.c = c; t.t = 0; t.life = life; t.sr.color = c;
            tracers.Add(t);
        }
        // berkas cahaya tetap (kawat listrik pagar): pemanggil yang mengatur warnanya
        public SpriteRenderer Beam(Transform parent, Vector3 a, Vector3 b, float width)
        {
            var sr = Art.MakeSprite("beam", parent, SolidBeam(), Order.Tracer, Art.Additive); Stretch(sr.transform, a, b, width); return sr;
        }
        // sprite berkas (pangkal di kiri) direntangkan dari a ke b, sisi lebarnya menghadap kamera
        static void Stretch(Transform t, Vector3 a, Vector3 b, float width)
        {
            var d = b - a; float len = Mathf.Max(0.01f, d.magnitude); d /= len;
            var f = CameraRig.I ? CameraRig.I.cam.transform.forward : Vector3.forward;
            var z = f - d * Vector3.Dot(f, d);
            z = z.sqrMagnitude > 1e-4f ? z.normalized : Vector3.Cross(d, Vector3.up).normalized;
            t.SetPositionAndRotation(a, Quaternion.LookRotation(z, Vector3.Cross(z, d)));
            t.localScale = new Vector3(len, width * 2f, 1f); // tinggi sprite 0,5 unit
        }

        Tracer NewTracer()
        {
            return new Tracer { sr = Art.MakeSprite("tracer", root, BeamSprite(), Order.Tracer, Art.Additive) };
        }

        // Bukan LineRenderer: buffer garis yang dibuat ulang tiap tembakan dicurigai ikut memicu crash GPU Intel.
        static Sprite beam, solid;
        // berkas rata dari ujung ke ujung, hanya pinggirnya memudar (sprite beam meruncing seperti peluru)
        static Sprite SolidBeam()
        {
            if (solid) return solid; const int W = 64, H = 32; var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "SolidBeam" }; var px = new Color32[W * H];
            for (int y = 0; y < H; y++) { float f = Mathf.Abs((y + 0.5f) / H * 2f - 1f), a = Mathf.Pow(1f - f, 1.8f); for (int x = 0; x < W; x++) px[x + y * W] = new Color(1f, 1f, 1f, a); }
            tex.SetPixels32(px); tex.Apply(); solid = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0f, 0.5f), W, 0, SpriteMeshType.FullRect); return solid; // 1 x 0,5 unit
        }
        static Sprite BeamSprite()
        {
            if (beam) return beam;
            var tex = Resources.Load<Texture2D>("Art/v3/fx/beam");
            beam = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width, 0, SpriteMeshType.FullRect);
            return beam;
        }

        // -------------------------------------------------------- cahaya kilat
        public void LightFlash(Vector2 pos, Color c, float radius, float intensity, float life)
        {
            Flash f = flashPool.Count > 0 ? flashPool.Pop() : NewFlash();
            f.l.gameObject.SetActive(true);
            f.l.transform.position = pos;
            f.l.color = c; f.l.pointLightOuterRadius = radius; f.l.pointLightInnerRadius = radius * 0.2f;
            f.intensity = intensity; f.l.intensity = intensity; f.t = 0; f.life = life;
            flashes.Add(f);
        }

        Flash NewFlash()
        {
            var l = LightKit.Make("flash", root, Light2D.LightType.Point);
            l.falloffIntensity = 0.7f;
            return new Flash { l = l };
        }

        // ------------------------------------------------------------- decal
        public SpriteRenderer Decal(Sprite s, Vector2 pos, float angle, int order, float scale = 1f, Color? color = null)
        {
            SpriteRenderer sr;
            if (decals.Count >= Balance.DecalCap) sr = decals.Dequeue();
            else sr = Art.MakeSprite("decal", root, null, order);
            sr.sprite = s;
            sr.sortingOrder = order;
            sr.flipX = false;
            sr.color = color ?? Color.white;
            sr.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            sr.transform.localScale = Vector3.one * scale;
            decals.Enqueue(sr);
            return sr;
        }

        public void BloodSplat(Vector2 pos, bool big, float chance = 1f)
        {
            if (Random.value > chance) return;
            var s = big ? Art.Frame("blood_big", Random.Range(0, 3)) : Art.Frame("blood_small", Random.Range(0, 6));
            Decal(s, pos + Random.insideUnitCircle * 0.2f, Random.Range(0, 360f), Order.Blood, Random.Range(0.85f, 1.15f));
        }

        public void BloodHit(Vector2 pos, Vector2 dir)
        {
            Anim("blood_hit", pos, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 24f, Order.Fx, Art.Lit);
        }

        public void Dust(Vector2 pos) => Smoke(pos, 0.9f, new Color(0.62f, 0.58f, 0.52f, 0.5f), 18f);

        // kepulan asap/debu HD (Tools/art/make_fx.ps1); scale 1 = lebar ~0,8 unit
        public SpriteRenderer Smoke(Vector2 pos, float scale, Color c, float fps = 14f, Vector2 vel = default, float drag = 0f)
            => Anim("v3/fx/smoke", pos, Random.Range(0, 360f), fps, Order.Fx, Art.Lit, scale * 0.21f, c, vel, drag);

        // --------------------------------------------------------- selongsong
        public void EjectShell(Vector2 pos, Vector2 aimDir, int kind)
        {
            var perp = new Vector2(-aimDir.y, aimDir.x);
            var sr = Art.MakeSprite("shell", root, Art.Frame("shells", kind), Order.Fx - 1);
            var sh = new Shell { sr = sr, pos = pos, vel = (perp * ((aimDir.x < 0 ? -1f : 1f) * Random.Range(-1.2f, 1.8f)) - aimDir * Random.Range(1.6f, 4.2f)), spin = Random.Range(-900f, 900f), z = 0.3f, vz = Random.Range(1.5f, 2.5f) };
            sr.transform.position = pos;
            sr.transform.localScale = Vector3.one * 0.42f; // kira-kira ukuran asli dibanding senjata
            shells.Add(sh);
        }

        // selongsong jatuh dari udara (helikopter): z = ketinggian sungguhan
        public void DropShell(Vector3 from, Vector2 vel, int kind)
        {
            var sr = Art.MakeSprite("shell", root, Art.Frame("shells", kind), Order.Fx - 1);
            sr.transform.position = from; sr.transform.localScale = Vector3.one * 0.5f;
            shells.Add(new Shell { sr = sr, pos = from, vel = vel, spin = Random.Range(-900f, 900f), z = -from.z, vz = 0.5f, air = true, t = -0.9f });
        }

        // gumpalan asap di udara
        public void Puff3(Vector3 pos, float scale, Color c)
        {
            var sr = Smoke(pos, scale, c, 12f);
            sr.transform.SetPositionAndRotation(pos, View.Upright * Quaternion.Euler(0, 0, Random.Range(0, 360f)));
        }

        // ----------------------------------------------------- aba-aba serangan
        public Telegraph Tele(int shape, Vector2 pos, float angleDeg, Vector2 size, float duration, Color? color = null)
        {
            var go = new GameObject("telegraph");
            go.transform.SetParent(root, false);
            var t = go.AddComponent<Telegraph>();
            t.Init(shape, pos, angleDeg, size, duration, color ?? new Color(0.88f, 0.28f, 0.28f, 0.55f));
            return t;
        }

        // ------------------------------------------------------------ ledakan
        public void ExplosionFx(Vector2 pos)
        {
            var boom = Anim("v3/fx/blast", pos, Random.Range(-25f, 25f), 19f, Order.Fx + 2, Art.Unlit, 0.46f);
            // bola api berdiri menghadap kamera, tidak rebah di tanah
            if (View.On) boom.transform.SetPositionAndRotation((Vector3)pos + View.Upright * new Vector3(0, 0.6f, -1.8f), View.Upright * Quaternion.Euler(0, 0, Random.Range(-25f, 25f)));
            boom.flipX = Random.value < 0.5f;
            Anim("glow", pos, 0, 6f, Order.Fx + 1, Art.Additive, 6f, new Color(1f, 0.6f, 0.2f, 0.8f));
            if (!Chapter2Intro.Active) Decal(Art.Frame("scorch", Random.Range(0, 2)), pos, Random.Range(0, 360f), Order.Scorch, 1.2f); // cutscene atap: bekas hangus diganti kawah beton + darah (RoofScars)
            LightFlash(pos, new Color(1f, 0.6f, 0.25f), 5f, 2.2f, 0.15f);
            for (int i = 0; i < 9; i++) // cincin debu terdorong keluar
            {
                float a = i * 0.698f + Random.Range(-0.3f, 0.3f); var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Smoke(pos + d * 0.8f, Random.Range(1.6f, 2.6f), new Color(0.55f, 0.5f, 0.45f, 0.6f), 11f, d * Random.Range(4f, 7f), 3.5f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.life -= dt;
                if (s.vel != Vector3.zero)
                {
                    s.sr.transform.position += s.vel * dt;
                    s.vel *= Mathf.Exp(-s.drag * dt);
                }
                if (s.life <= 0) { s.sr.gameObject.SetActive(false); shots.RemoveAt(i); shotPool.Push(s); }
            }
            for (int i = tracers.Count - 1; i >= 0; i--)
            {
                var t = tracers[i];
                t.t += dt;
                float a = 1f - t.t / t.life;
                t.sr.color = new Color(t.c.r, t.c.g, t.c.b, t.c.a * a);
                if (t.t >= t.life) { t.sr.gameObject.SetActive(false); tracers.RemoveAt(i); tracerPool.Push(t); }
            }
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                var f = flashes[i];
                f.t += dt;
                f.l.intensity = f.intensity * Mathf.Clamp01(1f - f.t / f.life);
                if (f.t >= f.life) { f.l.gameObject.SetActive(false); flashes.RemoveAt(i); flashPool.Push(f); }
            }
            for (int i = shells.Count - 1; i >= 0; i--)
            {
                var s = shells[i];
                s.t += dt;
                s.vz -= 12f * dt; s.z += s.vz * dt;
                if (s.z < 0) { s.z = 0; s.vz = -s.vz * 0.35f; s.vel *= 0.5f; if (s.t < 0.5f && Random.value < 0.5f) AudioManager.I.Play("sfx_shell_drop", 0.5f, 0.15f, s.pos); }
                s.pos += s.vel * dt; s.vel *= Mathf.Exp(-3f * dt);
                s.sr.transform.position = s.air && View.On ? new Vector3(s.pos.x, s.pos.y, -s.z) : (Vector3)(s.pos + Vector2.up * s.z * 0.3f);
                s.sr.transform.Rotate(0, 0, s.spin * dt); s.spin *= Mathf.Exp(-3f * dt);
                if (s.t > 0.9f)
                {
                    shells.RemoveAt(i);
                    s.sr.sortingOrder = Order.Blood + 1;
                    shellDecals.Enqueue(s.sr);
                    if (shellDecals.Count > 40) Destroy(shellDecals.Dequeue().gameObject);
                }
            }
        }
    }

    // Bentuk merah di lantai yang terisi selama aba-aba (GDD 14.2, 15.2).
    public class Telegraph : MonoBehaviour
    {
        // shape: 0 sektor 100°, 1 sektor 120°, 2 lingkaran, 3 persegi panjang (dari titik asal ke depan)
        SpriteRenderer outline, fill;
        float dur, t;
        int shape;

        public void Init(int shapeIdx, Vector2 pos, float angleDeg, Vector2 size, float duration, Color c)
        {
            shape = shapeIdx; dur = Mathf.Max(0.05f, duration);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angleDeg));
            int frame = shape == 3 ? 3 : shape;
            outline = Art.MakeSprite("outline", transform, Art.Frame("telegraph", frame), Order.Telegraph, Art.Unlit);
            fill = Art.MakeSprite("fill", transform, Art.Frame("telegraph", frame), Order.Telegraph + 1, Art.Unlit);
            outline.color = new Color(c.r, c.g, c.b, Mathf.Min(1f, c.a * 1.5f));
            fill.color = new Color(c.r, c.g, c.b, c.a * 0.75f);
            // sprite 64 px = 4 unit. size = (panjang/diameter, lebar)
            if (shape == 3)
            {
                outline.transform.localScale = new Vector3(size.x / 4f, size.y / 4f, 1);
                outline.transform.localPosition = new Vector3(size.x / 2f, 0, 0);
            }
            else
            {
                float s = size.x * 2f / 4f; // size.x = radius
                outline.transform.localScale = new Vector3(s, s, 1);
            }
            UpdateFill(0);
        }

        void UpdateFill(float p)
        {
            var o = outline.transform;
            if (shape == 3)
            {
                fill.transform.localScale = new Vector3(o.localScale.x * p, o.localScale.y, 1);
                fill.transform.localPosition = new Vector3(o.localPosition.x * 2f * p / 2f, 0, 0);
            }
            else fill.transform.localScale = o.localScale * Mathf.Max(0.02f, p);
        }

        public void Stop() { if (this) Destroy(gameObject); }

        void Update()
        {
            t += Time.deltaTime;
            UpdateFill(Mathf.Clamp01(t / dur));
            if (t > dur + 0.08f) Destroy(gameObject);
        }
    }
}
