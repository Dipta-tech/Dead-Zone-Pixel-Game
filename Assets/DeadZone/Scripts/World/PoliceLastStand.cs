using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeadZone
{
    // Adegan dramatis barikade polisi (JALAN UTAMA): begitu pemain berjalan ke tengah, kamera berpindah ke polisi yang
    // diserbu gerombolan zombie. Tiga polisi gugur satu per satu (dikeroyok, dihantam zombie besar, menahan gerombolan demi
    // temannya) dan tinggal satu yang hidup. Dunia tetap berjalan; pemain berhenti sebentar & kebal. Tahan SPASI = lewati.
    public partial class PoliceStandoff
    {
        public static bool Scene { get; private set; }

        readonly List<Enemy> cast = new List<Enemy>();
        readonly Dictionary<Enemy, float> rushOf = new Dictionary<Enemy, float>(); // pengali laju selama adegan
        Vector2 camAt, camFrom; float camT, camDur = 1f, camZoom = 1f, barK, skipK, slowT, subT; bool camOn, backing;
        GameObject ui; RectTransform barTop, barBot; Text sub, hint; Image skipBar; CanvasGroup hudGroup;

        IEnumerator LastStand(Player pl)
        {
            Beat = true; Scene = true; stopped = true;
            // paling selatan selamat; sisanya gugur dari utara ke selatan
            var alive = new List<Cop>(); foreach (var c in cops) if (c && c.Alive) alive.Add(c);
            alive.Sort((a, b) => b.Pos.y.CompareTo(a.Pos.y));
            if (alive.Count == 0) { EndScene(); yield break; }
            survivor = alive[alive.Count - 1]; alive.RemoveAt(alive.Count - 1);
            foreach (var c in alive) c.BeginDrama(); survivor.BeginDrama();
            Cop A = alive.Count > 0 ? alive[0] : null, B = alive.Count > 1 ? alive[1] : null, C = alive.Count > 2 ? alive[2] : null;
            BuildUi();
            Look(pl.transform.position, center + new Vector2(0f, 0.6f), 1.1f, 0.86f);

            // ---- 1. gerombolan datang dari segala arah
            Say("POLISI: \"MEREKA DATANG DARI SEGALA ARAH! TAHAN POSISI!\"", 2.6f);
            AudioManager.I?.Play("sfx_doom_warning", 0.6f, 0f);
            for (int i = 0; i < 9; i++) Cast(i % 2 == 0 ? Balance.Runner : Balance.Walker, (i * 40f + 15f), i % 2 == 0 ? 7f : 5.4f, i < 4 ? A : i < 6 ? B : C, i % 2 == 0 ? 1.1f : 1.7f);
            AudioManager.I?.Play("sfx_runner_screech", 1f, 0.05f, center);
            yield return Hold(2.0f);

            // ---- 2. polisi pertama dikeroyok
            if (A)
            {
                yield return Until(() => Near(A.Pos, 1.5f) >= 1, 2.5f);
                Look(camAt, A.Pos, 0.6f, 0.66f); Say("POLISI: \"MEREKA TERLALU BANYAK! TOLOOONG!\"", 2.2f);
                A.Struggle(9f); yield return Hold(1.5f);
                Slow(0.5f); A.Fall(Closest(A.Pos)); Gore(A.Pos); yield return Hold(0.75f);
                Feast(A, 2);
            }

            // ---- 3. polisi kedua berlari menolong, dihantam zombie besar
            if (B)
            {
                Vector2 to = A ? Vector2.Lerp(B.Pos, A.Pos, 0.55f) : B.Pos;
                Say("POLISI: \"TIDAAAK! LEPASKAN DIA!\"", 2f); B.RunTo(to, 3.4f);
                // zombie besar datang berjalan kaki dari ujung jalan, di luar layar: kamera mundur menunjukkannya mendekat, lalu merapat saat ia menyerang
                var tank = tankZ = WalkIn(Balance.Tank, to, B, 3f); yield return Hold(0.5f);
                var dir = ((tank ? tank.Pos : center + Vector2.right * 5f) - to).normalized; if (dir == Vector2.zero) dir = Vector2.right;
                Look(camAt, to + dir * 4.6f, 1.0f, 0.98f);
                AudioManager.I?.Play("sfx_tank_roar", 1f, 0.03f, to); CameraRig.I?.Shake(0.16f, 0.5f);
                Say("POLISI: \"ZOMBIE BESAR! MUNDUR!\"", 2.4f);
                yield return Until(() => Stomp(tank) || (tank.Pos - B.Pos).magnitude < 6f, 4.5f);
                Look(camAt, to + dir * 0.8f, 0.9f, 0.74f); if (tank) B.RunTo(B.Pos - (tank.Pos - B.Pos).normalized * 0.7f, 1.1f); // mundur selangkah sambil menembak
                yield return Until(() => Stomp(tank) || (tank.Pos - B.Pos).magnitude < 2.35f, 4f);
                yield return Hold(0.65f); // ayunan lengan zombie besar
                Vector2 hit = tank ? (B.Pos - tank.Pos).normalized : -dir; if (hit == Vector2.zero) hit = -dir;
                Slow(0.55f); AudioManager.I?.Play("sfx_tank_slam", 1f, 0.03f, B.Pos); CameraRig.I?.Shake(0.3f, 0.45f);
                B.Throw(hit * 4.8f); Gore(B.Pos); yield return Hold(1.1f);
                Feast(B, 1);
            }

            // ---- 4. polisi ketiga maju menahan gerombolan supaya temannya sempat mundur
            if (C)
            {
                Vector2 threat = tankZ && tankZ.Active ? tankZ.Pos : C.Pos + Vector2.up * 3f, fwd = (threat - C.Pos).normalized;
                Look(camAt, C.Pos + fwd * 0.4f, 0.6f, 0.7f); Say("POLISI: \"LARI! BIAR AKU YANG MENAHAN MEREKA!\"", 2.4f);
                foreach (var e in cast) if (e && e.Active) e.lureCop = C;
                C.RunTo(C.Pos + fwd * 0.9f, 2.6f); survivor.RunTo(survivor.Pos - fwd * 1.3f, 2.4f);
                yield return Hold(0.9f);
                yield return Until(() => Near(C.Pos, 1.6f) >= 2, 3f);
                C.Struggle(9f); CameraRig.I?.Shake(0.08f, 0.8f); yield return Hold(1.4f);
                Slow(0.6f); C.Fall(Closest(C.Pos)); Gore(C.Pos); yield return Hold(0.9f);
                Feast(C, 3);
            }

            // ---- 5. tinggal satu
            foreach (var e in cast)
            {
                if (!e || !e.Active) continue; var b = Body(e.Pos);
                if ((e.Pos - b).magnitude < 2.4f) e.Eat(b); // berkerumun di jasad; bangkit lagi setelah adegan
                else { e.lureCop = survivor; e.Frenzy(0.35f); rushOf[e] *= 0.35f; } // sisanya mendekat perlahan ke yang terakhir
            }
            survivor.Cower(true); Look(camAt, survivor.Pos + new Vector2(0f, 0.35f), 0.9f, 0.56f);
            AudioManager.I?.Play("sfx_heartbeat_low", 0.9f, 0f); yield return Hold(0.8f);
            Say("POLISI: \"TIDAK... TIDAK... SEMUANYA GUGUR... TINGGAL AKU SENDIRI!\"", 2.6f);
            yield return Hold(0.6f); AudioManager.I?.Play("sfx_heartbeat_low", 0.9f, 0f); yield return Hold(1.0f);
            AudioManager.I?.Play("sfx_heartbeat_low", 0.9f, 0f); yield return Hold(0.6f);

            // ---- kembali ke pemain
            backing = true; camT = 0f; camDur = 0.9f; camFrom = camAt; camZoom = 1f;
            yield return Hold(0.9f);
            EndScene();
        }

        // jeda adegan; langsung lewat bila dilewati (tahan SPASI)
        bool skipped;
        IEnumerator Hold(float s) { while (s > 0f && !skipped) { if (Game.I.State == GameState.Playing) s -= Time.deltaTime; yield return null; } }
        IEnumerator Until(System.Func<bool> ok, float max) { while (max > 0f && !skipped && !ok()) { if (Game.I.State == GameState.Playing) max -= Time.deltaTime; yield return null; } }

        // pemeran zombie: muncul di sekeliling barikade, memburu polisi tertentu, sulit dibunuh selama adegan
        Enemy Cast(EnemyDef def, float deg, float r, Cop prey, float rush)
        {
            var mid = prey ? prey.Pos : center;
            for (int i = 0; i < 24; i++)
            {
                float a = (deg + (i % 2 == 0 ? 1f : -1f) * (i / 2) * 14f) * Mathf.Deg2Rad; var p = mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - (i / 8) * 0.8f);
                var c = Level.Cell(p); if (Level.I.At(c.x, c.y) != '.' || Physics2D.OverlapCircle(p, def.radius + 0.1f, Layers.MoveMask)) continue;
                var e = Enemy.Spawn(def, p, true); if (!e) return null;
                e.lured = e.scripted = true; e.lureCop = prey; e.Frenzy(rush); rushOf[e] = rush; cast.Add(e); return e;
            }
            return null;
        }
        // pemeran yang berjalan masuk dari ujung jalan (tidak muncul dari aspal); pace = laju langkah (unit/dtk)
        static readonly Vector2[] FarEnd = { new Vector2(33.6f, 19.6f), new Vector2(34.4f, 20f), new Vector2(20.6f, 30.8f), new Vector2(21f, 29.8f), new Vector2(20.2f, 31.2f), new Vector2(37f, 19.8f), new Vector2(33.4f, 22f) }; // timur lewat sela mobil & tong, atau utara
        Enemy WalkIn(EnemyDef def, Vector2 to, Cop prey, float pace)
        {
            Vector2 o = center - new Vector2(21.5f, 17.5f);
            int solid = Layers.MoveMask | (1 << Layers.Prop);
            for (int pass = 0; pass < 2; pass++) // utamakan titik yang jalurnya ke polisi bebas dari mobil
                foreach (var q in FarEnd)
                {
                    var p = o + q; var c = Level.Cell(p); if (Level.I.At(c.x, c.y) != '.' || Physics2D.OverlapCircle(p, def.radius + 0.1f, solid)) continue;
                    if (pass == 0 && Physics2D.CircleCast(p, def.radius, (to - p).normalized, (to - p).magnitude, solid)) continue;
                    var e = Enemy.Spawn(def, p, false); if (!e) return null;
                    e.lured = true; e.lureCop = prey; e.Activate(false); e.scripted = true; float rush = pace / def.speed; e.Frenzy(rush); rushOf[e] = rush; cast.Add(e); return e;
                }
            return Cast(def, 15f, 7f, prey, 2.1f);
        }
        // langkah berat selama ia mendekat: tanah bergetar makin kuat. true = ia sudah tidak ada
        float stompT;
        bool Stomp(Enemy e)
        {
            if (!e || !e.Active) return true;
            stompT -= Time.deltaTime; if (stompT > 0f) return false; stompT = 0.52f;
            CameraRig.I?.Shake(0.07f, 0.2f); AudioManager.I?.Play("sfx_tank_slam", 0.3f, 0.08f, null, 0.7f); FX.I?.Dust(e.Pos + Random.insideUnitCircle * 0.3f); return false;
        }
        int Near(Vector2 p, float r) { int n = 0; foreach (var e in cast) if (e && e.Active && (e.Pos - p).magnitude - e.def.radius < r - 0.4f) n++; return n; }
        Vector2 Closest(Vector2 p) { float b = 1e9f; Vector2 at = p + Vector2.up; foreach (var e in cast) if (e && e.Active) { float d = (e.Pos - p).sqrMagnitude; if (d < b) { b = d; at = e.Pos; } } return at; }
        Vector2 Body(Vector2 p) { float b = 1e9f; Vector2 at = p; foreach (var c in cops) if (c && !c.Alive) { float d = (c.Pos - p).sqrMagnitude; if (d < b) { b = d; at = c.Pos; } } return at; }
        // beberapa zombie di dekat jasad berhenti memburu dan memakannya
        void Feast(Cop c, int max) { foreach (var e in cast) if (max > 0 && e && e.Active && e != tankZ && (e.Pos - c.Pos).magnitude < 2.2f) { e.Eat(c.Pos); max--; } }
        static void Gore(Vector2 p)
        {
            for (int i = 0; i < 3; i++) { FX.I?.BloodHit(p + new Vector2(0f, 0.2f), Random.insideUnitCircle.normalized); FX.I?.BloodSplat(p + Random.insideUnitCircle * 0.7f, i == 0); }
            AudioManager.I?.Play("sfx_player_death", 0.75f, 0.1f, p); AudioManager.I?.Play("sfx_body_fall", 0.8f, 0.1f, p);
        }

        // ------------------------------------------------------------ kamera, gerak lambat, garis sinematik
        void Look(Vector2 from, Vector2 to, float dur, float zoom) { camFrom = camOn ? CamNow() : from; camAt = to; camT = 0f; camDur = dur; camZoom = zoom; camOn = true; }
        Vector2 CamNow() { float k = Mathf.SmoothStep(0f, 1f, camT / camDur); return Vector2.Lerp(camFrom, backing && Player.I ? (Vector2)Player.I.transform.position : camAt, k); }
        void Slow(float s) { slowT = s; }
        void Say(string s, float t) { if (sub) sub.text = s; subT = t; }

        // dipanggil tiap frame selama adegan (PoliceStandoff.Update)
        void SceneTick()
        {
            var pl = Player.I; if (!pl) { EndScene(); return; }
            float ud = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            slowT -= ud; Time.timeScale = slowT > 0f && !skipped ? 0.3f : 1f;
            camT = Mathf.Min(camDur, camT + ud);
            View.Bias = CamNow() - (Vector2)pl.transform.position; View.WantZoom = camZoom;
            barK = Mathf.MoveTowards(barK, backing ? 0f : 1f, ud * 2f); float k = Mathf.SmoothStep(0f, 1f, barK);
            barTop.sizeDelta = barBot.sizeDelta = new Vector2(4000f, 128f * k);
            if (hudGroup) hudGroup.alpha = 1f - k;
            subT -= ud; sub.color = new Color(0.95f, 0.93f, 0.86f, Mathf.MoveTowards(sub.color.a, subT > 0f ? 1f : 0f, ud * 5f));
            skipK = Mathf.Clamp01(skipK + (Controls.SpaceHeld ? ud / 0.9f : -ud * 2f)); skipBar.fillAmount = skipK; hint.color = new Color(1f, 1f, 1f, 0.5f * k);
            if (skipK >= 1f) skipped = true;
        }

        void BuildUi()
        {
            if (HUD.I) { hudGroup = HUD.I.GetComponent<CanvasGroup>(); if (!hudGroup) hudGroup = HUD.I.gameObject.AddComponent<CanvasGroup>(); }
            ui = new GameObject("PoliceSceneUI"); ui.transform.SetParent(transform, false);
            var cv = ui.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 95; // di atas HUD, di bawah menu jeda
            var sc = ui.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            RectTransform Bar(float y) { var r = UIKit.Rect(ui.transform, "Bar", new Vector2(0.5f, y), Vector2.zero, new Vector2(4000f, 0f)); var im = r.gameObject.AddComponent<Image>(); im.color = Color.black; im.raycastTarget = false; return r; }
            barTop = Bar(1f); barBot = Bar(0f);
            Text Txt(string n, Vector2 an, Vector2 pos, Vector2 size, int fs, TextAnchor al)
            {
                var r = UIKit.Rect(ui.transform, n, an, pos, size); var t = r.gameObject.AddComponent<Text>(); t.font = UIKit.SmoothFont; t.fontSize = fs; t.alignment = al; t.raycastTarget = false; t.color = new Color(1f, 1f, 1f, 0f);
                t.horizontalOverflow = HorizontalWrapMode.Overflow; var s = r.gameObject.AddComponent<Shadow>(); s.effectColor = new Color(0f, 0f, 0f, 0.9f); s.effectDistance = new Vector2(2f, -2f); return t;
            }
            sub = Txt("Subtitle", new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(1700f, 60f), 38, TextAnchor.LowerCenter);
            hint = Txt("Hint", new Vector2(1f, 0f), new Vector2(-40f, 34f), new Vector2(700f, 32f), 22, TextAnchor.LowerRight); hint.text = "TAHAN SPASI UNTUK MELEWATI";
            skipBar = UIKit.Rect(ui.transform, "SkipBar", new Vector2(1f, 0f), new Vector2(-40f, 24f), new Vector2(300f, 4f)).gameObject.AddComponent<Image>();
            skipBar.sprite = Art.Frame("pixel", 0); skipBar.color = new Color(1f, 0.82f, 0.4f, 0.9f); skipBar.raycastTarget = false; skipBar.type = Image.Type.Filled; skipBar.fillMethod = Image.FillMethod.Horizontal; skipBar.fillOrigin = (int)Image.OriginHorizontal.Left; skipBar.fillAmount = 0f;
        }

        // selesai / dilewati: pastikan tepat tiga gugur, zombie pemeran kembali menjadi zombie biasa
        void EndScene()
        {
            if (!Scene) return;
            foreach (var c in cops) if (c && c.Alive && c != survivor) c.Fall(c.Pos + Vector2.up);
            Scene = false;
            foreach (var e in cast) if (e && e.scripted) { e.scripted = false; e.lureCop = null; if (rushOf.TryGetValue(e, out var r)) e.Frenzy(1.15f / r); e.Activate(false); }
            cast.Clear(); rushOf.Clear(); tankZ = null;
            if (survivor) { survivor.EndDrama(); survivor.Shield = 0f; survivor.Floor = 0f; } // yang selamat tidak bisa gugur
            CloseUi();
            HUD.I?.Toast("POLISI: \"TOLONG AKU! HABISI MEREKA!\"", UIKit.Amber);
        }
        void CloseUi()
        {
            if (hudGroup) hudGroup.alpha = 1f; if (ui) Destroy(ui);
            if (Game.I && Game.I.State == GameState.Playing) Time.timeScale = 1f;
        }
        void OnDestroy() { if (I == this) I = null; if (Scene) { Scene = false; CloseUi(); } }
    }
}
