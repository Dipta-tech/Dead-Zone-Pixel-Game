using System;

namespace DeadZone
{
    // Ukuran satu tentara hasil potongan Tools/art/Soldier.cs (piksel figur sumber, kiri atas = 0,0).
    public class SoldierLook
    {
        public string name;
        public bool faces; // manusia 3D HD: punya _headt (bicara), _headk (berkedip), _run, _low & tangan hand_<name>_*
        public bool text;  // rompi bertulisan (POLISI): punya _torsom/_torsobm supaya tulisan tidak terbalik saat hadap kiri
        public bool still; // korban di tandu: kaki hanya satu gambar
        public bool armed; // tangan bersarung: genggam pelatuk & penyangga
        public float w, h, foot, ppu;                                   // ppu = piksel figur per unit
        public float nearX, nearY, farX, farY, hipX, hipY, neckX, neckY; // sendi
        public float upper, fore, armK;                                 // panjang ruas lengan (px) & skala

        static SoldierLook Tan(string n) { return new SoldierLook { name = n, w = 115, h = 212, foot = 57, ppu = 140, nearX = 27, nearY = 54, farX = 91, farY = 57, hipX = 58, hipY = 108, neckX = 64, neckY = 42, upper = 31.8f, fore = 26f, armK = 1f }; }
        static SoldierLook Green(string n) { return new SoldierLook { name = n, w = 104, h = 236, foot = 53, ppu = 155, nearX = 16, nearY = 55, farX = 81, farY = 55, hipX = 50, hipY = 114, neckX = 48, neckY = 42, upper = 28.3f, fore = 26f, armK = 1.14f }; }
        public static readonly SoldierLook Hero = new SoldierLook { name = "hero", w = 103, h = 201, foot = 46, ppu = 133, nearX = 18, nearY = 53, farX = 74, farY = 56, hipX = 47, hipY = 106, neckX = 49, neckY = 41, upper = 26.7f, fore = 24.5f, armK = 1.06f };
        // prajurit pos militer 3D HD: 0 & 2 loreng hijau, 1 & 3 loreng gurun (CampCrowd)
        public static readonly SoldierLook[] Soldiers = Squad(19); // 15-18: penembak M60 pagar listrik; 4-14: perluasan pos (baret, topi rimba, prajurit wanita, loreng kota, awak tank, veteran, ...)
        static SoldierLook[] Squad(int n) { var a = new SoldierLook[n]; for (int i = 0; i < n; i++) a[i] = Human("army_" + i, true); return a; }
        // warga sipil pos militer: 14 orang berbeda, dirender dari model 3D (Tools/art/HumanSDF.cs)
        public static readonly SoldierLook[] Civilians = Civ(14);
        static SoldierLook[] Civ(int n) { var a = new SoldierLook[n]; for (int i = 0; i < n; i++) a[i] = Human("civ_" + i); return a; }
        public static readonly SoldierLook Police = Officer("police"); // seragam biru & rompi
        public static readonly SoldierLook[] Officers = { Police, Officer("police_2"), Officer("police_3") };
        static SoldierLook Officer(string n) { var k = Human(n, true); k.text = true; return k; }
        // pos medis: 0-1 dokter, 2-3 perawat; korban luka berperban: 0-1 polisi, 2-3 warga (terbaring), 4 polisi (duduk)
        public static readonly SoldierLook[] Medics = { Human("doc_0"), Human("doc_1"), Human("nurse_0"), Human("nurse_1") };
        public static readonly SoldierLook[] Wounded = { Hurt("hurt_0", true), Hurt("hurt_1", true), Hurt("hurt_2", true), Hurt("hurt_3", true), Hurt("hurt_4", false) };
        static SoldierLook Hurt(string n, bool still) { var k = Human(n); k.still = still; k.text = n == "hurt_0" || n == "hurt_1" || n == "hurt_4"; return k; }
        // manusia 3D HD (Tools/art/make_humans.ps1): punya tangan sendiri, kepala berkedip & bicara
        static SoldierLook Human(string n, bool gun = false) { return new SoldierLook { name = n, armed = gun, w = 112, h = 208, foot = 56, ppu = 133, nearX = 39.3f, nearY = 63.6f, farX = 75.5f, farY = 58f, hipX = 56.1f, hipY = 107.3f, neckX = 58.8f, neckY = 45.8f, upper = 32f, fore = 28f, armK = 1f, faces = true }; }
        // cutscene pembuka: pemain berkemeja putih, dasi & celana hitam (Tools/art/make_cutscene.ps1 -only rig)
        public static readonly SoldierLook Exec = new SoldierLook { name = "exec", w = 103, h = 201, foot = 46, ppu = 133, nearX = 18, nearY = 53, farX = 74, farY = 56, hipX = 47, hipY = 106, neckX = 49, neckY = 41, upper = 26.7f, fore = 24.5f, armK = 1.06f };
        // 0 RAKA (pistol), 1 DIMAS (shotgun), 2 YOGA (rifle), 3 BAYU (sniper), 4 COMMANDER GAZZ (M60, Tools/art/make_rambo.ps1)
        public static readonly SoldierLook[] Survivors = { Green("surv_0"), Tan("surv_1"), Green("surv_2"), Tan("surv_3"), Tan("surv_4") };
    }

    // Titik genggam tiap senjata, dalam unit relatif ke genggaman utama (x = searah laras, y = ke atas).
    public class GunHold
    {
        public float hold, barrelY, foreX, foreY, magX, magY, kick, rise;
        public float scale = 0.92f; // ukuran di tangan (ikon & pickup tidak berubah)
        public int reload;      // 0 = ganti magasin, 1 = isi selongsong satu-satu (shotgun)
        public float action;    // lama gerakan pompa / baut setelah menembak (detik), 0 = tidak ada
        // urutan = WeaponId: pistol, shotgun, rifle, smg, sniper, m60, scar
        public static readonly GunHold[] All =
        {
            new GunHold { hold = 0.31f, barrelY = 0.125f, foreX = 0.015f, foreY = -0.045f, magX = -0.03f, magY = -0.16f, kick = 0.05f, rise = 9f, scale = 0.72f },
            new GunHold { hold = 0.17f, barrelY = 0.089f, foreX = 0.446f, foreY = 0.02f, magX = 0.14f, magY = 0.0f, kick = 0.11f, rise = 11f, reload = 1, action = 0.42f },
            new GunHold { hold = 0.17f, barrelY = 0.143f, foreX = 0.40f, foreY = 0.065f, magX = 0.25f, magY = -0.07f, kick = 0.035f, rise = 2.2f },
            new GunHold { hold = 0.21f, barrelY = 0.125f, foreX = 0.36f, foreY = 0.055f, magX = 0.24f, magY = -0.09f, kick = 0.025f, rise = 1.8f, scale = 0.86f },
            new GunHold { hold = 0.17f, barrelY = 0.107f, foreX = 0.37f, foreY = 0.04f, magX = 0.21f, magY = -0.01f, kick = 0.13f, rise = 9f, action = 0.62f },
            new GunHold { hold = 0.15f, barrelY = 0.163f, foreX = 0.40f, foreY = 0.08f, magX = 0.19f, magY = -0.09f, kick = 0.045f, rise = 2.6f, scale = 0.95f },
            new GunHold { hold = 0.17f, barrelY = 0.154f, foreX = 0.40f, foreY = 0.09f, magX = 0.183f, magY = -0.05f, kick = 0.032f, rise = 1.7f, scale = 0.9f },
        };
    }

    // Menghitung pose rangka tentara: senjata dibidik, kedua tangan menggenggamnya (IK dua ruas), badan & kepala
    // ikut, plus langkah, napas, recoil, reload, pompa, ganti senjata, lempar granat, dan melambai minta tolong.
    // Ruang gambar: menghadap kanan, titik 0,0 di telapak kaki, satuan unit. Tidak memakai UnityEngine supaya
    // bisa disimulasikan di luar Unity (Tools/art/make_soldier.ps1 -Preview).
    public class SoldierPose
    {
        public struct P { public float x, y, a, s; } // posisi, sudut (derajat), regangan ruas

        // ---- masukan
        public float aim;            // sudut bidik di layar (derajat, 0 = kanan, + = atas) saat menghadap kanan
        public float ready = 1f;     // 1 = membidik, 0 = senjata diturunkan
        public float phase;          // fase langkah (radian)
        public float move;           // 0 diam .. 1 jalan .. 1.5 lari
        public float time;           // untuk napas
        public float kick;           // recoil 1 -> 0
        public float shotT = 9f;     // detik sejak tembakan terakhir (pompa / baut)
        public float reload = -1f;   // 0..1, negatif = tidak reload
        public float swap;           // 1 -> 0 saat baru ganti senjata
        public float toss = -1f;     // 0..1 lempar granat
        public float wave;           // 0..1 melambai minta tolong
        public int shells = 4;       // jumlah selongsong yang dimasukkan saat reload shotgun (1..6)
        public float hurt;           // 1 -> 0
        public float dt;             // selang waktu frame, untuk menghaluskan tangan
        public float low;            // 0..1 turun (duduk / jongkok), sudah dibulatkan ke frame kaki
        public bool sitting;         // low = duduk (true) atau jongkok bertumpu lutut
        public Gesture gesture;      // kegiatan tangan kosong (warga sipil)
        public float gestT;          // jam kegiatan
        public bool unarmed;         // tanpa senjata (tokoh cutscene): lengan berayun saat lari, ready = pisau di tangan

        // kegiatan tangan: hangat di api, makan roti, makan dari mangkuk, minum, memeluk badan kedinginan, bicara dengan
        // kedua tangan, memanggul karung, bertumpu di lutut saat duduk
        public enum Gesture { None, Warm, Bread, Bowl, Cup, Cold, Talk, Carry, Rest,
            Press, Treat, Clip, Pray, Stir, Pain, Limp, Grip } // pijat jantung, merawat luka, mencatat di papan, berdoa, mengaduk panci, menahan luka, terkulai, memegang senapan mesin
        public float brace;          // 0..1 menahan hentakan senapan mesin: badan condong, lutut mengunci, bahu & kepala bergetar
        public float glance;         // derajat tambahan arah kepala (menengok sasaran)
        public bool gripOn;          // Gesture.Grip: telapak ditempel tepat di titik pegangan senapan (gn = tangan dekat, gf = tangan jauh, gripA = arah pegangan)
        public float gripNX, gripNY, gripFX, gripFY, gripA;
        public bool atMouth;         // keluaran: makanan sedang di mulut
        public float Drop;           // keluaran: badan turun sejauh ini (unit)

        // ---- keluaran
        public P torso, head, farU, farF, farH, gun, mag, nearU, nearF, nearH;
        public bool behind;          // senjata di belakang badan (membidik ke atas)
        public bool rear;            // tampak belakang: badan & kepala memakai gambar punggung (menjauhi kamera)
        public float fs = 1f;        // senjata memendek ke arah laras saat menunjuk menjauhi kamera
        public bool magOn;
        public float pivotX, pivotY; // sumbu laras: garis bidik selalu melewati titik ini

        const float D2R = (float)(Math.PI / 180.0);
        static float Sin(float v) { return (float)Math.Sin(v); }
        static float Cos(float v) { return (float)Math.Cos(v); }
        static float Cl(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        static float Sm(float a, float b, float v) { v = Cl((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }
        static float L(float a, float b, float t) { return a + (b - a) * t; }
        static void Rot(float x, float y, float deg, out float ox, out float oy) { float c = Cos(deg * D2R), s = Sin(deg * D2R); ox = x * c - y * s; oy = x * s + y * c; }

        // pivot laras saat badan diam: dipakai Player untuk menghitung arah tembak
        public static void Pivot(SoldierLook k, out float x, out float y)
        {
            float nx = (k.nearX - k.foot) / k.ppu, fx = (k.farX - k.foot) / k.ppu;
            x = L(nx, fx, 0.30f); y = (k.h - k.nearY) / k.ppu - 0.05f;
        }

        public void Solve(SoldierLook k, GunHold g)
        {
            Pivot(k, out pivotX, out pivotY);
            float walk = Cl(move, 0, 1), run = Cl(move - 1f, 0, 1);
            rear = wave < 0.3f && toss < 0f && aim > (rear ? 33f : 41f); // histeresis: tidak berkedip di batas sudut
            // ---- badan: condong ikut bidikan, naik-turun tiap langkah, napas saat diam
            float up = aim / 90f;
            float bob = walk * (0.016f + 0.012f * run) * Cos(2 * phase) + (1 - walk) * 0.006f * Sin(time * 2.1f);
            float lean = -up * 5f - 2f - run * 7f - walk * 1.5f + walk * Sin(phase) * 1.3f + kick * g.rise * 0.35f + hurt * 7f + (1 - walk) * Sin(time * 2.1f - 0.6f) * 0.5f;
            if (wave > 0) lean += Sin(time * 5f) * 2f * wave;
            if (unarmed) lean -= gesture == Gesture.Press ? 15f + 6f * PressQ : gesture == Gesture.Treat ? 13f : gesture == Gesture.Stir ? 8f : gesture == Gesture.Grip ? 4f : 0f;
            float hx = (k.hipX - k.foot) / k.ppu, hy = (k.h - k.hipY) / k.ppu;
            Drop = DropOf(k, low, sitting); hy -= Drop; if (sitting) { hx -= 0.02f * low; lean += gesture == Gesture.Warm ? -7f * low : -3f * low; } else if (k.faces) lean -= 4f * low; // duduk / jongkok: condong ke depan
            if (brace > 0f) { lean += brace * (-4.5f + 0.7f * Sin(time * 71f)); hy -= 0.018f * brace; }
            if (rear) lean = lean * 0.35f + Cl(60f - aim, -28f, 26f) * -0.10f; // punggung tetap tegak
            torso.x = hx; torso.y = hy + bob; torso.a = lean; torso.s = 1;
            float nkx, nky; OnTorso(k, k.neckX, k.neckY, out nkx, out nky);
            head.x = nkx; head.y = nky; head.s = 1;
            head.a = lean * 0.35f + Cl(aim * L(0.12f, 0.30f, ready), -13, 17) - (1 - ready) * 4f + (1 - walk) * Sin(time * 0.7f) * 1.5f * (1 - ready) + hurt * 8f;
            if (rear) head.a = lean * 0.5f + Cl(aim - 70f, -35f, 18f) * 0.09f + walk * Sin(phase) * 0.8f; // dilihat dari belakang: kepala tidak mendongak ke samping
            head.a += glance + brace * (-2.5f + 0.8f * Sin(time * 63f));
            if (reload >= 0) head.a -= 9f * Sm(0.02f, 0.15f, reload) * (1 - Sm(0.8f, 0.97f, reload)); // melirik magasin

            // ---- senjata
            float a = aim, hold = g.hold, dropY = 0;
            float lw = 1 - ready;
            a = L(a, -38f + up * 10f, lw); hold = L(hold, Math.Min(g.hold, 0.2f) - 0.06f, lw); dropY -= 0.10f * lw;
            if (swap > 0) { float q = Sm(0, 1, swap); a -= 55f * q; dropY -= 0.14f * q; }
            float rl = 0;
            if (reload >= 0)
            {
                rl = Sm(0f, 0.10f, reload) * (1 - Sm(0.86f, 1f, reload));
                a = L(a, 16f + up * 25f, rl * 0.75f); hold = L(hold, Math.Min(hold, 0.22f) - 0.05f, rl); dropY -= 0.03f * rl;
                if (g.reload == 0) a += 7f * Bump(reload, 0.64f, 0.06f) - 5f * Bump(reload, 0.18f, 0.06f); // sentakan cabut & pasang
                else a += 2.5f * Sin(reload * 46f) * rl;
            }
            float act = g.action > 0 && reload < 0 ? Cl((shotT - 0.13f) / g.action, 0, 1) : 1f;
            float cyc = act < 1f ? Sin(act * (float)Math.PI) : 0f;
            a += kick * g.rise + cyc * (g.reload == 1 ? -2.5f : 3f);
            // goyang saat berjalan / bernapas
            a += walk * Sin(phase * 2 + 0.6f) * (0.7f + run * 1.6f) + (1 - walk) * Sin(time * 2.1f - 1f) * 0.5f;
            dropY += bob * 0.9f + walk * Sin(phase + 0.4f) * 0.005f;
            hold -= kick * g.kick;
            fs = 1f - 0.24f * Sm(35f, 85f, a);
            float dx = Cos(a * D2R), dy = Sin(a * D2R), gs = g.scale, barrelY = g.barrelY * gs, magX = g.magX * gs * fs, magY = g.magY * gs;
            float px = pivotX - TorsoShift(lean), py = pivotY + dropY - Drop;
            gun.x = px + dx * hold + dy * barrelY; gun.y = py + dy * hold - dx * barrelY; gun.a = a; gun.s = gs;
            behind = rear || a > 40f && wave < 0.5f;

            // ---- tangan kanan (dekat) di genggaman; baut sniper ditarik setelah menembak
            float nhx = gun.x, nhy = gun.y;
            if (cyc > 0 && g.reload == 0) { float bx = -0.02f - 0.09f * cyc, by = 0.11f * Sm(0, 0.35f, cyc); nhx += dx * bx - dy * by; nhy += dy * bx + dx * by; }
            nearH.x = nhx; nearH.y = nhy; nearH.a = a; nearH.s = 1;

            // ---- tangan kiri (jauh): penyangga laras, magasin, pompa, granat, melambai
            float fx = g.foreX * gs * fs, fy = g.foreY * gs, slide = 0;
            if (g.reload == 1 && cyc > 0) slide = -0.11f * cyc;                    // pompa shotgun
            float hxL = gun.x + dx * (fx + slide) - dy * fy, hyL = gun.y + dy * (fx + slide) + dx * fy, hA = a;
            mag.x = gun.x + dx * slide; mag.y = gun.y + dy * slide; mag.a = a; mag.s = gs; magOn = true;
            float farSx, farSy; OnTorso(k, k.farX, k.farY, out farSx, out farSy);
            float reach = (k.upper + k.fore) / k.ppu * k.armK + 0.045f;
            if (reload < 0)
            {
                // laras terlalu jauh (bidik ke atas/bawah): tangan bergeser mendekat di sepanjang senjata
                for (int i = 0; i < 12 && Dist(hxL, hyL, farSx, farSy) > reach * 1.02f && fx > 0.06f; i++)
                { fx -= 0.03f; hxL = gun.x + dx * (fx + slide) - dy * fy; hyL = gun.y + dy * (fx + slide) + dx * fy; }
            }
            else
            {
                float mx = gun.x + dx * magX - dy * magY, my = gun.y + dy * magX + dx * magY;
                float pxh = hx + 0.10f, pyh = hy + 0.05f;                          // kantong magasin di pinggang
                if (g.reload == 0)
                {
                    float toMag = Sm(0.02f, 0.13f, reload), toBelt = Sm(0.17f, 0.36f, reload), back = Sm(0.42f, 0.62f, reload), home = Sm(0.74f, 0.95f, reload);
                    float ox = L(hxL, mx, toMag), oy = L(hyL, my, toMag);
                    ox = L(ox, pxh, toBelt); oy = L(oy, pyh, toBelt) - 0.06f * Bump(reload, 0.2f, 0.06f);
                    ox = L(ox, mx, back); oy = L(oy, my - 0.05f * (1 - Sm(0.60f, 0.66f, reload)), back);
                    ox = L(ox, hxL, home); oy = L(oy, hyL, home);
                    // magasin ikut tangan selama dipegang; yang lama dibuang, yang baru diambil dari pinggang
                    bool held = reload > 0.15f && reload < 0.66f;
                    if (held) { float lx = mag.x + ox - mx, ly = mag.y + oy - my; mag.x = lx; mag.y = ly; mag.a = a - 25f * (toBelt - back); magOn = reload < 0.27f || reload > 0.40f; }
                    hxL = ox; hyL = oy; hA = L(a, a + 35f, toMag * (1 - home));
                }
                else
                {
                    float w = Sm(0.02f, 0.12f, reload) * (1 - Sm(0.84f, 0.95f, reload));
                    float q = 0.5f - 0.5f * Cos(Cl((reload - 0.06f) / 0.78f, 0, 1) * Math.Max(1, Math.Min(6, shells)) * 2f * (float)Math.PI); // satu ayunan tangan per selongsong
                    hxL = L(hxL, L(mx, pxh, q), w); hyL = L(hyL, L(my - 0.03f, pyh, q), w); hA = L(a, a + 25f, w);
                }
            }
            if (toss >= 0)
            {
                // ayun dari belakang kepala ke depan
                float w = Sm(0f, 0.12f, toss) * (1 - Sm(0.72f, 1f, toss)), ta = L(128f, 8f, Sm(0.22f, 0.5f, toss)) + up * 25f;
                hxL = L(hxL, farSx - 0.05f + Cos(ta * D2R) * reach * 0.97f, w); hyL = L(hyL, farSy + Sin(ta * D2R) * reach * 0.97f, w); hA = L(hA, ta - 60f, w);
            }
            if (wave > 0)
            {
                float wa = 74f + Sin(time * 7.5f) * 24f;
                hxL = L(hxL, farSx + Cos(wa * D2R) * reach * 0.98f, wave); hyL = L(hyL, farSy + Sin(wa * D2R) * reach * 0.98f, wave); hA = L(hA, wa - 90f, wave);
            }
            farH.x = hxL; farH.y = hyL; farH.a = hA; farH.s = 1;

            float nSx, nSy; OnTorso(k, k.nearX, k.nearY, out nSx, out nSy);
            if (unarmed) { float wx = farH.x, wy = farH.y, wa = farH.a; Empty(k, nSx, nSy, farSx, farSy, reach); if (gesture != Gesture.None) Hands(nSx, nSy, farSx, farSy, hx, hy); if (wave > 0f) { farH.x = L(farH.x, wx, wave); farH.y = L(farH.y, wy, wave); farH.a = L(farH.a, wa, wave); } }
            Arm(k, nSx, nSy, ref nearU, ref nearF, ref nearH, -1f);
            Arm(k, farSx, farSy, ref farU, ref farF, ref farH, toss >= 0 || wave > 0.3f ? 1f : -1f);
            if (unarmed) RunArms(k, nSx, nSy, farSx, farSy, walk, Sm(0.8f, 1.3f, move)); // lari penuh sudah di laju ~1,3x jalan
            if (rear) // dari belakang: kedua siku turun di sisi badan, lengan bawah tertutup punggung
            {
                Elbow(k, ref nearU, ref nearF, nearH, -112f, 1f);
                Elbow(k, ref farU, ref farF, farH, -62f, Sm(52f, 78f, aim));
            }
        }

        // Tangan kosong. Pisau (ready = 1): tangan dekat memegang pisau rendah di depan, tangan jauh melindungi dada (IK).
        // Selain itu (ready = 0) lengan digerakkan langsung dari bahu seperti orang berlari sungguhan: lengan atas berayun
        // maju-mundur berlawanan, siku menekuk makin dalam saat lari (sampai ~95 derajat), lengan bawah selalu ke depan.
        void Empty(SoldierLook k, float nSx, float nSy, float fSx, float fSy, float reach)
        {
            float kA = Cl(aim, -30f, 20f) * 0.4f - 22f;
            nearH.x = nSx + Cos(kA * D2R) * reach * 0.86f; nearH.y = nSy + Sin(kA * D2R) * reach * 0.86f; nearH.a = kA + 12f; nearH.s = 1;
            farH.x = fSx + Cos(18f * D2R) * reach * 0.55f; farH.y = fSy + Sin(18f * D2R) * reach * 0.55f; farH.a = 60f; farH.s = 1;
        }

        // seberapa jauh badan turun; tokoh tanpa gambar kaki jongkok (hero & survivor) hanya menekuk lutut sedikit
        public static float DropOf(SoldierLook k, float low, bool sit) { float q = low * low * (3 - 2 * low); return k.faces ? q * (sit ? 0.302f : 0.316f) : q * 0.13f; }

        float PressQ { get { float q = Sin(gestT * 11.5f); return q > 0f ? q : 0f; } } // ~110 tekanan per menit
        float gnx, gny, gfx, gfy; bool gInit;
        static float Pulse(float t, float period, float up, float hold) // 0 -> 1 -> tahan -> 0 tiap period detik
        { float u = t % period; return Sm(0f, up, u) * (1f - Sm(up + hold, up * 2f + hold, u)); }
        void Hands(float nx, float ny, float fx, float fy, float hipX, float hipY)
        {
            float t = gestT, mx = head.x + 0.175f, my = head.y - 0.015f, ax, ay, bx, by, aa = 10f, ba = 10f; atMouth = false; // mulut
            switch (gesture)
            {
                case Gesture.Warm: // telapak menghadap api, sesekali digosok
                    { float rub = Sm(0.2f, 0.5f, Sin(t * 0.7f)); ax = nx + 0.37f - 0.05f * rub; ay = ny - 0.12f - 0.04f * rub + 0.02f * rub * Sin(t * 13f); bx = fx + L(0.21f, 0.06f, rub); by = fy - L(0.09f, 0.16f, rub) - 0.02f * rub * Sin(t * 13f); aa = ba = L(38f, 8f, rub); break; }
                case Gesture.Bread: // roti: ke mulut, gigit, turun, kunyah
                    { float q = Pulse(t, 4.2f, 0.55f, 0.7f); atMouth = q > 0.9f; ax = L(hipX + 0.25f, mx - 0.01f, q); ay = L(hipY + 0.13f, my - 0.02f, q); aa = L(0f, 35f, q); bx = hipX + 0.33f; by = hipY + 0.09f; ba = -12f; break; }
                case Gesture.Bowl: // mangkuk di tangan jauh, sendok di tangan dekat
                    { float q = Pulse(t, 2.7f, 0.5f, 0.35f); atMouth = q > 0.9f; bx = hipX + 0.30f; by = hipY + 0.19f; ba = 0f; ax = L(bx - 0.10f, mx - 0.07f, q) + (1 - q) * 0.015f * Sin(t * 9f); ay = L(by + 0.05f, my - 0.02f, q); aa = L(-22f, 22f, q); break; }
                case Gesture.Cup:
                    { float q = Pulse(t, 6.5f, 0.6f, 0.9f); atMouth = q > 0.9f; ax = L(hipX + 0.24f, mx - 0.03f, q); ay = L(hipY + 0.18f, my - 0.03f, q); aa = L(0f, 30f, q); bx = L(hipX + 0.30f, ax + 0.05f, q * 0.4f); by = hipY + 0.10f; ba = -8f; break; }
                case Gesture.Cold: // memeluk badan, menggosok lengan
                    { float r = 0.018f * Sin(t * 6f) * Sm(0f, 0.4f, Sin(t * 0.6f)); ax = fx - 0.04f; ay = fy - 0.17f + r; aa = 28f; bx = nx + 0.10f; by = ny - 0.25f - r; ba = 168f; break; }
                case Gesture.Talk:
                    ax = nx + 0.25f + 0.05f * Sin(t * 2.3f); ay = ny - 0.22f + 0.08f * Sin(t * 3.1f); aa = 25f + 18f * Sin(t * 2.7f); bx = fx + 0.17f + 0.06f * Sin(t * 1.9f + 1f); by = fy - 0.17f + 0.09f * Sin(t * 2.6f + 2f); ba = 30f + 18f * Sin(t * 2.1f); break;
                case Gesture.Carry:
                    ax = nx + 0.28f; ay = ny - 0.25f; aa = 12f; bx = fx + 0.11f; by = fy - 0.23f; ba = 12f; break;
                case Gesture.Press: // kedua telapak bertumpuk menekan dada
                    { float q = PressQ; ax = nx + 0.30f; ay = ny - 0.36f - 0.06f * q; bx = ax + 0.02f; by = ay + 0.02f; aa = ba = -62f; break; }
                case Gesture.Treat: // tangan dekat bekerja kecil-kecil (menyuntik, melilit perban), tangan jauh menahan
                    ax = nx + 0.33f + 0.035f * Sin(t * 3.3f); ay = ny - 0.31f + 0.025f * Cos(t * 3.3f) + 0.01f * Sin(t * 7.1f); aa = -28f + 16f * Sin(t * 3.3f); bx = fx + 0.22f + 0.012f * Sin(t * 1.1f); by = fy - 0.35f; ba = -30f; break;
                case Gesture.Clip: // papan catatan di tangan jauh, tangan dekat menulis lalu sesekali berhenti membaca
                    { float w = Sm(-0.3f, 0.1f, Sin(t * 0.8f)); bx = fx + 0.15f; by = fy - 0.24f; ba = 14f; ax = L(hipX + 0.18f, bx - 0.02f + 0.03f * Sin(t * 2.1f), w); ay = L(hipY + 0.10f, by + 0.07f + 0.008f * Sin(t * 23f), w); aa = L(-20f, 32f, w); break; }
                case Gesture.Pray: // kedua telapak menengadah di depan dada
                    ax = nx + 0.28f; ay = ny - 0.13f + 0.008f * Sin(t * 1.3f); aa = 42f; bx = fx + 0.17f; by = fy - 0.09f + 0.008f * Sin(t * 1.3f); ba = 46f; break;
                case Gesture.Stir: // sendok sayur berputar di panci
                    ax = nx + 0.36f + 0.055f * Cos(t * 2.6f); ay = ny - 0.21f + 0.03f * Sin(t * 2.6f); aa = -8f + 7f * Cos(t * 2.6f); bx = hipX + 0.10f; by = hipY + 0.07f; ba = -35f; break;
                case Gesture.Pain: // memegangi luka di perut & dada, napas berat
                    { float q = 0.012f * Sin(t * 3.4f); ax = hipX + 0.17f; ay = hipY + 0.17f + q; aa = 62f; bx = fx + 0.03f; by = fy - 0.21f + q; ba = 118f; break; }
                case Gesture.Limp: // tak sadar: satu lengan terkulai di sisi badan
                    ax = nx - 0.03f; ay = ny - 0.46f; aa = -86f; bx = hipX + 0.16f; by = hipY + 0.14f; ba = 70f; break;
                case Gesture.Grip: // dua tangan di pegangan sekop senapan mesin
                    if (gripOn) { ax = gripNX; ay = gripNY; bx = gripFX; by = gripFY; aa = ba = gripA; break; }
                    ax = nx + 0.39f; ay = ny - 0.17f + 0.02f * kick; aa = 6f; bx = fx + 0.17f; by = fy - 0.14f + 0.02f * kick; ba = 6f; break;
                default: ax = hipX + 0.24f; ay = hipY + 0.08f; aa = -10f; bx = hipX + 0.35f; by = hipY + 0.08f; ba = -10f; break;
            }
            float e = gInit && !(gripOn && gesture == Gesture.Grip) ? 1f - (float)Math.Exp(-14f * dt) : 1f; gInit = true; gnx += (ax - gnx) * e; gny += (ay - gny) * e; gfx += (bx - gfx) * e; gfy += (by - gfy) * e;
            nearH.x = gnx; nearH.y = gny; nearH.a = aa; farH.x = gfx; farH.y = gfy; farH.a = ba;
            if (gesture == Gesture.Bread || gesture == Gesture.Bowl || gesture == Gesture.Cup) head.a -= atMouth ? 3f : 6f; // menunduk ke makanan
            else if (gesture == Gesture.Press || gesture == Gesture.Treat || gesture == Gesture.Clip || gesture == Gesture.Stir) head.a -= 9f; // menunduk ke pekerjaannya
            else if (gesture == Gesture.Pray) head.a -= 5f; else if (gesture == Gesture.Pain) head.a += 5f * Sin(t * 0.9f);
        }

        void RunArms(SoldierLook k, float nSx, float nSy, float fSx, float fSy, float walk, float run)
        {
            float t = 1f - ready; // 1 = lengan bebas, 0 = pose pisau
            if (t > 0f)
            {
                float s = Sin(phase), br = (1 - walk) * Sin(time * 2.1f) * 1.2f;
                float amp = walk * (20f + 34f * run), bend = 9f + walk * (22f + 70f * run), bas = -90f + torso.a * 0.6f - walk * (3f + 6f * run);
                FK(k, nSx, nSy, bas + br + amp * s, bend + walk * 8f * Math.Max(0f, s), t, ref nearU, ref nearF, ref nearH);
                FK(k, fSx, fSy, bas - br - amp * s, bend + walk * 8f * Math.Max(0f, -s), t * (1f - Cl(wave, 0f, 1f)), ref farU, ref farF, ref farH); // lambaian tangan jauh tidak tertimpa ayunan lengan
            }
            gun.x = nearH.x; gun.y = nearH.y; gun.a = nearH.a; behind = false; magOn = false; // pisau di GunMount ikut tangan
        }

        // lengan dari sudut: bahu -> siku (upperDeg), siku menekuk ke depan sebesar bend; dicampur ke pose yang ada sebesar t
        static void FK(SoldierLook k, float sx, float sy, float upperDeg, float bend, float t, ref P u, ref P f, ref P h)
        {
            float l1 = k.upper / k.ppu * k.armK, l2 = k.fore / k.ppu * k.armK + 0.045f, fa = upperDeg + bend;
            float ex = sx + Cos(upperDeg * D2R) * l1, ey = sy + Sin(upperDeg * D2R) * l1, hx = ex + Cos(fa * D2R) * l2, hy = ey + Sin(fa * D2R) * l2;
            u.x = L(u.x, sx, t); u.y = L(u.y, sy, t); u.a = LA(u.a, upperDeg, t); u.s = L(u.s, 1f, t);
            f.x = L(f.x, ex, t); f.y = L(f.y, ey, t); f.a = LA(f.a, fa, t); f.s = L(f.s, 1f, t);
            h.x = L(h.x, hx, t); h.y = L(h.y, hy, t); h.a = LA(h.a, fa + 8f, t); h.s = 1;
        }
        static float LA(float a, float b, float t) { float d = b - a; while (d > 180f) d -= 360f; while (d < -180f) d += 360f; return a + d * t; }

        static void Elbow(SoldierLook k, ref P u, ref P f, P hand, float deg, float t)
        {
            if (t <= 0f) return;
            float d = deg - u.a; while (d > 180f) d -= 360f; while (d < -180f) d += 360f;
            u.a += d * t; u.s = L(u.s, 0.9f, t);
            float l1 = k.upper / k.ppu * k.armK * u.s, l2 = k.fore / k.ppu * k.armK + 0.045f;
            f.x = u.x + Cos(u.a * D2R) * l1; f.y = u.y + Sin(u.a * D2R) * l1;
            f.a = (float)Math.Atan2(hand.y - f.y, hand.x - f.x) / D2R; f.s = Cl(Dist(f.x, f.y, hand.x, hand.y) / l2, 0.6f, 1.5f);
        }

        static float TorsoShift(float lean) { return Sin(lean * D2R) * 0.28f; }
        static float Bump(float v, float c, float w) { v = (v - c) / w; return v > -1 && v < 1 ? (1 - v * v) : 0; }
        static float Dist(float x, float y, float x1, float y1) { return (float)Math.Sqrt((x - x1) * (x - x1) + (y - y1) * (y - y1)); }

        void OnTorso(SoldierLook k, float px, float py, out float x, out float y)
        {
            float lx = (px - k.hipX) / k.ppu, ly = (k.hipY - py) / k.ppu;
            Rot(lx, ly, torso.a, out x, out y); x += torso.x; y += torso.y;
        }

        // IK dua ruas: bahu -> siku -> telapak. bend -1 = siku ke bawah/belakang, +1 = siku ke atas/depan.
        static void Arm(SoldierLook k, float sx, float sy, ref P u, ref P f, ref P hand, float bend)
        {
            float l1 = k.upper / k.ppu * k.armK, l2 = k.fore / k.ppu * k.armK + 0.045f, max = (l1 + l2) * 0.995f;
            float dx = hand.x - sx, dy = hand.y - sy, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f) { dx = 0; dy = -1e-3f; d = 1e-3f; }
            float ux = dx / d, uy = dy / d;
            float pro = Cl(d - max * 0.94f, 0, 0.07f); sx += ux * pro; sy += uy * pro; d -= pro; // bahu ikut maju
            float stretch = 1f;
            if (d > max) { stretch = Math.Min(1.12f, d / max); l1 *= stretch; l2 *= stretch; max *= stretch; if (d > max) { d = max; hand.x = sx + ux * d; hand.y = sy + uy * d; } }
            float min = Math.Abs(l1 - l2) + 0.06f; if (d < min) d = min;
            float ca = Cl((l1 * l1 + d * d - l2 * l2) / (2 * l1 * d), -1, 1), ang = (float)Math.Acos(ca);
            // siku jatuh ke sisi bawah, apa pun arah lengan
            float side = ux >= -0.05f ? 1f : -1f;
            float baseA = (float)Math.Atan2(uy, ux), ea = baseA + bend * side * ang;
            float ex = sx + Cos(ea) * l1, ey = sy + Sin(ea) * l1;
            u.x = sx; u.y = sy; u.a = ea / D2R; u.s = stretch;
            f.x = ex; f.y = ey; f.a = (float)Math.Atan2(hand.y - ey, hand.x - ex) / D2R; f.s = stretch;
        }
    }
}
