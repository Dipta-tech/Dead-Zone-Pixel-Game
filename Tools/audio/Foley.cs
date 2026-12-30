// DEAD ZONE - suara isi ulang senjata (foley sintetis, C# 5, dikompilasi bersama Synth.cs oleh make_audio.ps1).
// Tiap gerakan dirakit dari lapisan seperti foley sungguhan: klik pegas, gesekan logam/polimer, hentakan badan senjata,
// gemerincing kecil, kain rompi, lalu kompresi + ruang pendek. Waktunya mengikuti animasi reload (SoldierPose.cs, 0..1).
using System;

public static partial class Synth
{
    static double U(double a, double b) { return a + (b - a) * rng.NextDouble(); }
    static void Put(float[] o, int i, double v) { if (i >= 0 && i < o.Length) o[i] += (float)v; }

    // dentang benda padat: banyak mode getar tak harmonis yang cepat padam (bukan nada tunggal)
    static void Ring(float[] o, double at, double gain, double f0, double f1, int modes, double decay)
    {
        for (int m = 0; m < modes; m++)
        {
            double k = (m + rng.NextDouble()) / modes, f = f0 * Math.Pow(f1 / f0, k), d = decay * U(0.5, 1.3) * Math.Pow(f0 / f, 0.35), g = gain * U(0.35, 1) / Math.Sqrt(modes) * (1 - 0.45 * k), ph = U(0, 6.28);
            int s = (int)(at * SR), n = (int)(d * 6 * SR);
            for (int i = 0; i < n; i++) { double t = i / (double)SR; Put(o, s + i, Math.Sin(2 * Math.PI * f * t + ph) * Math.Exp(-t / d) * Math.Min(1, t / 0.0004) * g); }
        }
    }
    // transien: letupan noise sangat pendek, dibatasi di antara dua frekuensi
    static void Tick(float[] o, double at, double gain, double lo, double hi, double decay)
    {
        var h = new HP(); h.Set(lo, SR); var l = new LP(); l.Set(hi, SR); var l2 = new LP(); l2.Set(hi, SR);
        int s = (int)(at * SR), n = (int)(decay * 7 * SR);
        for (int i = 0; i < n; i++) { double t = i / (double)SR; Put(o, s + i, l2.Tick(l.Tick(h.Tick(Rn()))) * Math.Exp(-t / decay) * gain * 2.4); }
    }
    static void Thud(float[] o, double at, double gain, double f, double decay)
    {
        int s = (int)(at * SR), n = (int)(decay * 6 * SR); double ph = 0;
        for (int i = 0; i < n; i++) { double t = i / (double)SR; ph += f * (1 + 0.9 * Math.Exp(-t / 0.008)) / SR; Put(o, s + i, Math.Sin(2 * Math.PI * ph) * Math.Exp(-t / decay) * Math.Min(1, t / 0.001) * gain); }
    }
    // klik kecil: tuas / pegas / pengunci
    static void Click(float[] o, double at, double gain, double bright)
    {
        Tick(o, at, gain * 0.9, 1500, 9000 * bright, 0.0016); Ring(o, at, gain * 0.55, 1500 * bright, 6500 * bright, 9, 0.011);
        Tick(o, at + U(0.006, 0.011), gain * 0.35, 2200, 9000, 0.001);
    }
    // hentakan logam berat: transien + badan senjata + dentum rendah + pantulan kecil
    static void Clack(float[] o, double at, double gain, double size, double bright)
    {
        Tick(o, at, gain * 1.1, 700, 8500 * bright, 0.0028); Tick(o, at, gain * 0.8, 250, 1600, 0.011);
        Ring(o, at, gain * 0.85, 420 / size, 1900 / size, 11, 0.021 * size); Ring(o, at, gain * 0.5, 1900, 7200 * bright, 14, 0.016);
        Thud(o, at, gain * 0.75, 135 / size, 0.022 * size);
        double b = at + U(0.013, 0.021) * size; Tick(o, b, gain * 0.4, 900, 7000 * bright, 0.0018); Ring(o, b, gain * 0.25, 900, 4600, 8, 0.012);
    }
    // gesekan (magasin meluncur, baut ditarik): noise berbutir yang warnanya bergeser
    static void Slide(float[] o, double at, double dur, double f0, double f1, double gain, double grit)
    {
        var r1 = new Res(); var r2 = new Res(); int s = (int)(at * SR), n = (int)(dur * SR); double g = 0, next = 0, amp = 0.5;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n; if (i % 64 == 0) { double f = f0 * Math.Pow(f1 / f0, t); r1.Set(f, f * 0.55, SR); r2.Set(f * 2.3, f * 0.9, SR); }
            if (i >= next) { next = i + U(0.0015, 0.006) * SR; amp = U(1 - grit, 1); }
            g += (amp - g) * 0.02; double x = Rn();
            Put(o, s + i, (r1.Tick(x) * 2.6 + r2.Tick(x) * 1.7) * g * gain * Math.Min(1, t * 9) * Math.Min(1, (1 - t) * 7));
        }
    }
    // kain & rompi bergesek
    static void Cloth(float[] o, double at, double dur, double gain)
    {
        var h = new HP(); h.Set(350, SR); var l = new LP(); l.Set(2300, SR); var l2 = new LP(); l2.Set(3200, SR); int s = (int)(at * SR), n = (int)(dur * SR); double a = 0, tgt = 0.5, next = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n; if (i >= next) { next = i + U(0.012, 0.045) * SR; tgt = Math.Pow(rng.NextDouble(), 1.6); }
            a += (tgt - a) * 0.0022; Put(o, s + i, l2.Tick(l.Tick(h.Tick(Rn()))) * a * gain * 1.0 * Math.Sin(Math.PI * Math.Min(1, t * 1.02)));
        }
    }
    // peluru / magasin bergemerincing di kantong
    static void Rattle(float[] o, double at, double dur, double gain, int n)
    { for (int i = 0; i < n; i++) { double t = at + dur * (i + rng.NextDouble()) / n, g = gain * 0.65 * U(0.3, 1); Tick(o, t, g * 0.5, 1200, 7000, 0.0013); Ring(o, t, g * 0.6, 1300, 5600, 6, 0.012); } }

    // ---- gerakan jadi
    // Gaya shooter kompetitif: tiap gerakan punya "hentakan" yang jelas (klik pelepas tajam, magasin masuk "CHUNK" berat,
    // baut menutup keras), kain & gemerincing dikecilkan, dan ruangnya kering supaya terdengar dekat dan padat.
    static void MagOut(float[] o, double at, double g, double size)
    {
        Click(o, at - 0.04, 1.0 * g, 1.15); Tick(o, at - 0.04, 0.5 * g, 2500, 11000, 0.0012); // tombol pelepas: "tik" tajam
        Slide(o, at - 0.016, 0.075, 900 / size, 2300 / size, 0.85 * g, 0.65); Clack(o, at, 0.75 * g, 0.75 * size, 1.0);
        Thud(o, at, 0.35 * g, 190 / size, 0.02); Ring(o, at + 0.02, 0.22 * g, 2400, 5600, 7, 0.03);
    }
    static void MagIn(float[] o, double at, double g, double size)
    {
        Tick(o, at - 0.1, 0.5 * g, 600, 6000, 0.003); Ring(o, at - 0.1, 0.3 * g, 700, 3200, 8, 0.012); // bibir magasin menyentuh lubang
        Slide(o, at - 0.09, 0.09, 1900 / size, 750 / size, 0.9 * g, 0.75);
        Clack(o, at, 1.45 * g, size, 1.05); Thud(o, at, 0.85 * g, 115 / size, 0.032); Tick(o, at, 0.6 * g, 150, 1200, 0.012); // "CHUNK"
        Click(o, at + 0.012, 0.9 * g, 1.25); // pengunci magasin menggigit
        Tick(o, at + 0.002, 0.45 * g, 3500, 13000, 0.0012); Ring(o, at + 0.004, 0.16 * g, 3000, 7800, 10, 0.05); // kilau logam "ting" di ujung
    }
    static void Slap(float[] o, double at, double g) { Tick(o, at, 0.8 * g, 200, 1500, 0.007); Thud(o, at, 0.6 * g, 170, 0.018); Ring(o, at, 0.3 * g, 600, 2600, 8, 0.016); }
    // tuas/baut ditarik lalu dilepas: kunci terbuka, gesek mundur + pegas, hentak di belakang, lalu menutup keras
    static void Charge(float[] o, double back, double fwd, double g, double size, double bright)
    {
        Click(o, back - 0.075, 0.5 * g, 0.9); Slide(o, back - 0.07, 0.07, 1100 / size, 2500 / size, 0.85 * g, 0.6); Ring(o, back - 0.05, 0.10 * g, 2600, 6200, 10, 0.06);
        Clack(o, back, 0.7 * g, 0.85 * size, bright); Slide(o, fwd - 0.03, 0.03, 2600 / size, 1300 / size, 0.6 * g, 0.4);
        Clack(o, fwd, 1.5 * g, size, 1.15 * bright); Thud(o, fwd, 0.6 * g, 140 / size, 0.026); Tick(o, fwd, 0.45 * g, 3000, 12000, 0.0015);
        Ring(o, fwd, 0.18 * g, 2800, 7400, 10, 0.07); // pegas masih bergetar
        Tick(o, fwd + 0.001, 0.4 * g, 4000, 14000, 0.001); Thud(o, fwd, 0.35 * g, 95 / size, 0.04); // "ka-CHAK" lebih tajam & berbobot
    }

    static float[] Finish(float[] o, double drive)
    {
        // kompresor cepat supaya detail pelan tetap terdengar di tengah musik, lalu saturasi lembut
        Normalize(o, 1f); double env = 0; for (int i = 0; i < o.Length; i++) { double a = Math.Abs(o[i]); env = a > env ? env + (a - env) * 0.25 : env * 0.9996; o[i] = (float)(o[i] / Math.Pow(0.08 + env, 0.45)); }
        Normalize(o, 1f); for (int i = 0; i < o.Length; i++) o[i] = (float)Tanh(o[i] * drive);
        // kehadiran: frekuensi 2,5 kHz ke atas ditambah sedikit supaya klik logam terdengar renyah di tengah tembakan
        var hp = new HP(); hp.Set(2500, SR); for (int i = 0; i < o.Length; i++) o[i] += (float)(hp.Tick(o[i]) * 0.45);
        Normalize(o, 0.98f);
        o = Reverb(Pad(o, 0.12), 0.06, 0.3, SR); Fade(o, 0.001, 0.08); return o;
    }
    static float[] Track(double dur, int seed) { Seed(seed); return new float[(int)(dur * SR)]; }

    public static float[] ReloadPistol() // 1,2 dtk
    {
        const double T = 1.2; var o = Track(T, 6101);
        Cloth(o, 0.0, 0.16, 0.22); MagOut(o, 0.15 * T, 0.9, 0.7); Cloth(o, 0.20 * T, 0.32, 0.34); Rattle(o, 0.36 * T, 0.10, 0.22, 4);
        MagIn(o, 0.645 * T, 0.95, 0.72); Slap(o, 0.70 * T, 0.45); Charge(o, 0.83 * T, 0.915 * T, 0.95, 0.66, 1.2); Cloth(o, 0.9 * T, 0.12, 0.15); return Finish(o, 1.9);
    }
    public static float[] ReloadRifle() // 1,8 dtk
    {
        const double T = 1.8; var o = Track(T, 6202);
        Cloth(o, 0.0, 0.24, 0.25); MagOut(o, 0.155 * T, 1.0, 1.0); Cloth(o, 0.19 * T, 0.5, 0.38); Rattle(o, 0.37 * T, 0.16, 0.26, 6); Thud(o, 0.30 * T, 0.22, 120, 0.03); Tick(o, 0.30 * T, 0.25, 300, 2500, 0.006); // magasin lama jatuh
        MagIn(o, 0.645 * T, 1.05, 1.0); Slap(o, 0.695 * T, 0.6); Charge(o, 0.835 * T, 0.905 * T, 1.05, 1.0, 1.0); Cloth(o, 0.9 * T, 0.18, 0.18); return Finish(o, 2.0);
    }
    public static float[] ReloadSmg() // 1,4 dtk: ringan, cepat, ditutup tamparan tuas
    {
        const double T = 1.4; var o = Track(T, 6303);
        Cloth(o, 0.0, 0.18, 0.22); MagOut(o, 0.155 * T, 0.9, 0.82); Cloth(o, 0.19 * T, 0.38, 0.36); Rattle(o, 0.38 * T, 0.12, 0.28, 6);
        MagIn(o, 0.645 * T, 1.0, 0.84); Charge(o, 0.80 * T, 0.895 * T, 1.0, 0.8, 1.2); Slap(o, 0.893 * T, 0.7); Cloth(o, 0.9 * T, 0.13, 0.16); return Finish(o, 2.0);
    }
    public static float[] ReloadSniper() // 2,4 dtk: magasin kotak berat + baut putar (angkat, tarik, dorong, kunci)
    {
        const double T = 2.4; var o = Track(T, 6404);
        Cloth(o, 0.0, 0.3, 0.25); MagOut(o, 0.155 * T, 0.95, 1.15); Cloth(o, 0.19 * T, 0.6, 0.36); Rattle(o, 0.38 * T, 0.18, 0.28, 5);
        MagIn(o, 0.645 * T, 1.05, 1.2); double b = 0.775 * T;
        Clack(o, b, 0.5, 0.7, 1.1); Slide(o, b + 0.03, 0.12, 900, 2300, 0.9, 0.55); Ring(o, b + 0.06, 0.10, 2300, 6000, 10, 0.06); Clack(o, b + 0.155, 0.85, 0.95, 1.0);
        Ring(o, b + 0.16, 0.14, 3200, 6800, 8, 0.05); Slide(o, b + 0.235, 0.12, 2300, 950, 0.9, 0.55); Clack(o, b + 0.36, 0.9, 1.05, 1.0); Clack(o, b + 0.425, 0.75, 0.75, 1.15); Cloth(o, 0.92 * T, 0.2, 0.18); return Finish(o, 1.9);
    }
    public static float[] ReloadM60() // 3,8 dtk: kotak peluru dilepas, sabuk berdering, tutup pengisi dibanting, tuas berat dikokang
    {
        const double T = 3.8; var o = Track(T, 6605);
        Cloth(o, 0.0, 0.4, 0.28); Clack(o, 0.06 * T, 0.6, 1.0, 0.9); Ring(o, 0.06 * T, 0.2, 500, 2600, 9, 0.05); MagOut(o, 0.155 * T, 1.0, 1.35); Rattle(o, 0.17 * T, 0.35, 0.35, 12); Thud(o, 0.28 * T, 0.5, 85, 0.05); Tick(o, 0.28 * T, 0.4, 250, 2200, 0.01);
        Cloth(o, 0.24 * T, 0.7, 0.38); Rattle(o, 0.40 * T, 0.75, 0.42, 30); MagIn(o, 0.645 * T, 1.15, 1.4); Rattle(o, 0.67 * T, 0.32, 0.34, 14);
        Slap(o, 0.755 * T, 0.8); Clack(o, 0.757 * T, 1.2, 1.35, 0.85); Ring(o, 0.757 * T, 0.2, 450, 2400, 10, 0.05); Charge(o, 0.84 * T, 0.90 * T, 1.2, 1.3, 0.85); Cloth(o, 0.92 * T, 0.25, 0.2); return Finish(o, 2.1);
    }
    public static float[] ReloadScar() // 1,6 dtk: polimer, rapi, ditutup tombol pelepas baut
    {
        const double T = 1.6; var o = Track(T, 6706);
        Cloth(o, 0.0, 0.2, 0.24); Click(o, 0.12 * T, 0.6, 1.2); MagOut(o, 0.155 * T, 0.95, 0.9); Cloth(o, 0.19 * T, 0.42, 0.36); Rattle(o, 0.37 * T, 0.12, 0.2, 5); Tick(o, 0.31 * T, 0.22, 400, 3200, 0.005);
        MagIn(o, 0.645 * T, 1.05, 0.92); Slap(o, 0.70 * T, 0.5); Click(o, 0.85 * T, 0.7, 1.1); Clack(o, 0.865 * T, 1.15, 0.9, 1.2); Ring(o, 0.865 * T, 0.18, 2600, 6800, 10, 0.06); Cloth(o, 0.9 * T, 0.14, 0.16); return Finish(o, 2.0);
    }
    public static float[] ReloadShotgun() { return ReloadShotgun(4); }
    // 2,0 dtk: n selongsong (1..6) didorong ke tabung, lalu dikokang "cek-cek". Waktunya sama dengan ayunan tangan di
    // SoldierPose (selongsong ke-k masuk pada 0,06 + 0,78 * k / n), jadi 1 peluru = 1 kali dorong.
    public static float[] ReloadShotgun(int n)
    {
        const double T = 2.0; var o = Track(T, 6505 + n * 17); n = Math.Max(1, Math.Min(6, n));
        Cloth(o, 0.0, 0.3, 0.25); Rattle(o, 0.05, 0.08, 0.16, 2); // senjata dimiringkan, lubang pengisi menghadap atas
        for (int k = 1; k <= n; k++)
        {
            double t = (0.06 + 0.78 * k / n) * T - 0.01, mid = (0.06 + 0.78 * (k - 0.5) / n) * T, g = 0.92 + 0.03 * k;
            Cloth(o, mid - 0.09, 0.18, 0.24); Rattle(o, mid - 0.03, 0.06, 0.24, 3); Tick(o, mid, 0.22, 900, 6000, 0.002); // selongsong dicabut dari sabuk
            Tick(o, t - 0.075, 0.5, 500, 4500, 0.004); Ring(o, t - 0.075, 0.12, 2200, 5200, 8, 0.02); // kuningan menyentuh bibir lubang
            Slide(o, t - 0.07, 0.085, 650 + k * 50, 1700 + k * 80, 0.8, 0.6); Ring(o, t - 0.035, 0.14, 1800, 4400, 8, 0.045); // pegas tabung tertekan
            Clack(o, t + 0.012, 0.8 * g, 0.78, 0.95); Thud(o, t + 0.012, 0.35, 160, 0.02); Click(o, t + 0.03, 0.6, 1.1); // "tek" pengunci menahan selongsong
        }
        double p = 0.905 * T; Click(o, p - 0.04, 0.5, 0.9);
        Slide(o, p - 0.03, 0.06, 800, 1900, 1.05, 0.6); Clack(o, p + 0.03, 1.15, 1.15, 0.95); Tick(o, p + 0.03, 0.5, 2500, 11000, 0.0015); // "CEK"
        Slide(o, p + 0.075, 0.055, 1900, 800, 1.05, 0.6); Clack(o, p + 0.135, 1.4, 1.2, 1.05); Thud(o, p + 0.135, 0.7, 120, 0.03); Tick(o, p + 0.135, 0.55, 3000, 12000, 0.0015); // "CEK!"
        Ring(o, p + 0.14, 0.16, 2600, 7000, 10, 0.07);
        return Finish(Pad(o, 0.12), 2.2);
    }

    // ---- teropong malam: klik sakelar, tabung penguat cahaya mengisi (dengung naik), lalu mendesis pelan
    public static float[] NightVisionOn()
    {
        var o = Track(0.95, 6601); Click(o, 0.01, 0.9, 1.0); Clack(o, 0.05, 0.35, 0.6, 1.1); double ph = 0, ph2 = 0;
        for (int i = (int)(0.06 * SR); i < o.Length; i++)
        {
            double t = i / (double)SR - 0.06, f = 5200 * (1 - Math.Exp(-t / 0.16)) + 900; ph += f / SR; ph2 += f * 0.5013 / SR; double e = Math.Min(1, t / 0.03) * Math.Exp(-t / 0.28);
            o[i] += (float)((Math.Sin(2 * Math.PI * ph) * 0.16 + Math.Sin(2 * Math.PI * ph2) * 0.10 + Rn() * 0.05) * e);
        }
        Fade(o, 0.001, 0.2); return Reverb(o, 0.08, 0.4, SR);
    }
    public static float[] NightVisionOff()
    {
        var o = Track(0.45, 6602); Click(o, 0.01, 0.9, 0.9); double ph = 0;
        for (int i = 0; i < o.Length; i++) { double t = i / (double)SR, f = 3800 * Math.Exp(-t / 0.09) + 180; ph += f / SR; o[i] += (float)(Math.Sin(2 * Math.PI * ph) * 0.15 * Math.Exp(-t / 0.10)); }
        Clack(o, 0.12, 0.3, 0.6, 0.9); Fade(o, 0.001, 0.1); return Reverb(o, 0.08, 0.4, SR);
    }

    // ---- gerbang geser: pengunci lepas, roda baja bergulir di rel dengan sambungan & rantai, lalu membentur penahan
    public static float[] GateSlide()
    {
        var o = Track(1.15, 6701); Clack(o, 0.01, 0.7, 1.2, 0.8); var r = new Res(); r.Set(95, 60, SR); var r2 = new Res(); r2.Set(420, 260, SR); var h = new HP(); h.Set(1800, SR); var l = new LP(); l.Set(4200, SR); double a = 0, g = 0;
        for (int i = (int)(0.05 * SR); i < (int)(0.78 * SR); i++)
        {
            double t = (i / (double)SR - 0.05) / 0.73, v = Math.Sin(Math.PI * Math.Min(1, t * 0.97)), x = Rn(); if (i % 400 == 0) a = U(0.4, 1); g += (a - g) * 0.004;
            Put(o, i, (r.Tick(x) * 9 + r2.Tick(x) * 2.2 + l.Tick(h.Tick(x)) * 0.16) * v * g * 0.8);
        }
        for (int k = 0; k < 5; k++) { double t = 0.14 + k * 0.125 + U(-0.015, 0.015); Thud(o, t, 0.35, 88, 0.03); Tick(o, t, 0.3, 300, 2200, 0.006); Ring(o, t, 0.16, 700, 3600, 8, 0.05); }
        Rattle(o, 0.1, 0.65, 0.16, 16); Clack(o, 0.79, 0.95, 1.7, 0.7); Ring(o, 0.79, 0.35, 320, 2600, 14, 0.13); Rattle(o, 0.82, 0.16, 0.14, 5); return Finish(o, 1.6);
    }
}
