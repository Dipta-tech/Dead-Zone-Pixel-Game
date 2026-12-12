// DEAD ZONE - musik cutscene pembuka (Audio/mus_intro.wav), digubah mengikuti adegan IntroCutscene.cs detik per detik.
// Gaya trailer horor sinematik, D minor. Motif utama: D - F - E - A.
// Ditulis untuk kompiler C# 5 milik Windows PowerShell.
using System;
using System.Collections.Generic;

public static partial class Synth
{
    // Partitur ditulis dalam detik versi 30 detik; Warp meregangkan per bagian ke detik adegan sekarang (35 detik).
    // Ubah WarpTo bila detik di IntroCutscene.cs diubah (urutan: kota, lab, retak, pecah, kabur, pintu, gas, tabrakan,
    // terpojok, pisau, menerjang, hitam, judul, chapter, selesai).
    static readonly double[] WarpFrom = { 0, 5.0, 8.0, 9.4, 11.0, 13.8, 14.2, 17.0, 17.8, 21.6, 23.6, 24.3, 25.0, 26.0, 30.0 };
    static readonly double[] WarpTo = { 0, 5.5, 9.0, 10.5, 12.5, 15.5, 15.9, 18.7, 19.9, 24.0, 26.0, 26.7, 27.5, 28.6, 35.0 };
    static bool warp;
    static double Warp(double s)
    {
        if (!warp) return s;
        int n = WarpFrom.Length;
        for (int i = 1; i < n; i++) if (s < WarpFrom[i]) return WarpTo[i - 1] + (s - WarpFrom[i - 1]) * (WarpTo[i] - WarpTo[i - 1]) / (WarpFrom[i] - WarpFrom[i - 1]);
        return WarpTo[n - 1] + (s - WarpFrom[n - 1]) * (WarpTo[n - 1] - WarpTo[n - 2]) / (WarpFrom[n - 1] - WarpFrom[n - 2]);
    }
    static int At(double s) { return (int)(Warp(s) * SR); }
    static int Len(double s) { return (int)(s * SR); }

    // ---------------------------------------------------------------- instrumen
    // denting piano gelap: beberapa harmonik, sedikit tidak harmonis, meluruh panjang
    static void Piano(float[] o, double t, int midi, double vol, double dur)
    {
        double f = Note(midi); int a = At(t), n = Len(dur);
        double[] h = { 1, 2.003, 3.01, 4.02, 5.04 }; double[] g = { 1, 0.45, 0.22, 0.12, 0.06 };
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, s = 0;
            for (int k = 0; k < h.Length; k++) s += Math.Sin(2 * Math.PI * f * h[k] * x) * g[k] * Math.Exp(-x / (dur * (0.5 / (k + 1) + 0.15)));
            o[a + i] += (float)(s * vol * Math.Min(1, x / 0.004));
        }
    }
    // dengung: saw berlapis lewat filter, masuk & keluar perlahan
    static void Drone(float[] o, double t0, double t1, int midi, double vol, double cut, double att, double rel)
    {
        Saw(o, At(t0), Len(t1 - t0), Note(midi), vol, cut, 0.006, att, rel);
    }
    static void Chord(float[] o, double t0, double t1, int[] ms, double vol, double cut, double att, double rel, bool choir)
    {
        foreach (int m in ms) { Drone(o, t0, t1, m, vol, cut, att, rel); if (choir) Choir(o, At(t0), Len(t1 - t0), Note(m), vol * 0.35); }
    }
    // sub "duk" untuk detak jantung (lub-dub)
    static void Heart(float[] o, double t, double vol)
    {
        foreach (var d in new[] { 0.0, 0.2 })
        {
            int a = At(t + d); double v = d == 0 ? vol : vol * 0.7, ph = 0;
            for (int i = 0; i < Len(0.25) && a + i < o.Length; i++) { double x = i / (double)SR; ph += (42 + 30 * Math.Exp(-x / 0.02)) / SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-x / 0.07) * v); }
        }
    }
    // BRAAM: tiupan kuningan berat ala trailer, filter membuka lalu menutup
    static void Braam(float[] o, double t, double vol, double dur)
    {
        int a = At(t), n = Len(dur); int[] ms = { 26, 38, 45, 50 };
        var lp = new LP(); var lp2 = new LP(); var ph = new double[ms.Length * 3];
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, k = x / dur;
            double cut = 150 + 1700 * Math.Exp(-Math.Pow((x - 0.25) / 0.35, 2)) + 250 * (1 - k);
            lp.Set(cut, SR); lp2.Set(cut, SR); double s = 0;
            for (int m = 0; m < ms.Length; m++) for (int d = 0; d < 3; d++) { ph[m * 3 + d] += Note(ms[m]) * (1 + (d - 1) * 0.005) / SR; s += (ph[m * 3 + d] % 1 * 2 - 1) * (m == 0 ? 1.2 : 0.8); }
            double env = Math.Min(1, x / 0.03) * Math.Pow(1 - k, 1.6);
            o[a + i] += (float)(Tanh(lp2.Tick(lp.Tick(s)) * 0.6) * vol * env);
        }
        Sub(o, t, vol * 0.9, 1.6, 70, 32);
    }
    // jatuhan sub (dentuman yang terasa di dada)
    static void Sub(float[] o, double t, double vol, double dur, double f0, double f1)
    {
        int a = At(t); double ph = 0;
        for (int i = 0; i < Len(dur) && a + i < o.Length; i++) { double x = i / (double)SR; ph += (f1 + (f0 - f1) * Math.Exp(-x / 0.25)) / SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-x / (dur * 0.4)) * vol); }
    }
    // hentakan: taiko + kick + desis
    static void Hit(float[] o, double t, double vol)
    {
        Taiko(o, At(t), vol); Kick(o, At(t), vol * 0.9); Noise(o, t, 0.9, vol * 0.35, 300, 6000, 0.003, 0.8, false);
    }
    // derau berfilter: hujan, angin, desis, sapuan
    static void Noise(float[] o, double t, double dur, double vol, double hp, double lpf, double att, double rel, bool swell)
    {
        int a = At(t), n = Len(dur); var h = new HP(); h.Set(hp, SR); var l = new LP(); l.Set(lpf, SR); var l2 = new LP(); l2.Set(lpf, SR);
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, k = x / dur;
            double env = swell ? Math.Pow(k, 3) : Math.Min(1, x / att) * Math.Min(1, (dur - x) / rel);
            o[a + i] += (float)(l2.Tick(l.Tick(h.Tick(Rn()))) * vol * env);
        }
    }
    // naik: derau + nada menanjak, berhenti mendadak di puncak
    static void Riser(float[] o, double t0, double t1, double vol)
    {
        int a = At(t0), n = Len(t1 - t0); var l = new LP(); double ph1 = 0, ph2 = 0;
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double k = i / (double)n; l.Set(300 + 7000 * k * k, SR);
            double f = 110 * Math.Pow(2, 3 * k); ph1 += f / SR; ph2 += f * 1.5 / SR;
            double s = l.Tick(Rn()) * 0.8 + ((ph1 % 1) * 2 - 1) * 0.35 + ((ph2 % 1) * 2 - 1) * 0.2;
            o[a + i] += (float)(s * vol * Math.Pow(k, 2.2));
        }
    }
    // denting bilah pisau: nada logam tinggi tidak harmonis + desis gesekan
    static void Shing(float[] o, double t, double vol)
    {
        Noise(o, t - 0.16, 0.2, vol * 0.5, 3000, 12000, 0.01, 0.02, true);
        double[] fs = { 2870, 4410, 6230, 8120, 9890 }; int a = At(t);
        for (int i = 0; i < Len(2.4) && a + i < o.Length; i++)
        {
            double x = i / (double)SR, s = 0;
            for (int k = 0; k < fs.Length; k++) s += Math.Sin(2 * Math.PI * fs[k] * x * (1 + 0.0015 * Math.Sin(x * 30))) * Math.Exp(-x / (1.2 / (k + 1))) / (k + 1);
            o[a + i] += (float)(s * vol * Math.Min(1, x / 0.002));
        }
        Hit(o, t, vol * 0.8);
    }
    static void Tick(float[] o, double t, double vol, double f)
    {
        int a = At(t); for (int i = 0; i < Len(0.03) && a + i < o.Length; i++) { double x = i / (double)SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * f * x) * Math.Exp(-x / 0.006) * vol); }
    }
    static void Tone(float[] o, double t, double dur, double f, double vol)
    {
        int a = At(t); for (int i = 0; i < Len(dur) && a + i < o.Length; i++) { double x = i / (double)SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * f * x) * vol * Math.Min(1, x / 0.01) * Math.Min(1, (dur - x) / 0.05)); }
    }

    // ---------------------------------------------------------------- bagian aksi (kejar-kejaran): bass 16-an, drum, senar staccato, melodi
    static void Drive(float[] o, double t0, double t1, double inten, bool hats, bool lead, double bpm)
    {
        double beat = 60.0 / bpm; int[] roots = { 38, 34, 31, 33 }; // D, Bb, G, A (bass oktaf 2)
        int[] riff = { 0, 0, 12, 0, 0, 3, 0, 12, 0, 0, 7, 0, 0, 3, 0, 10 };
        int[][] chords = { new[] { 50, 53, 57 }, new[] { 46, 50, 53 }, new[] { 43, 46, 50 }, new[] { 45, 49, 52 } };
        int[] theme = { 74, -1, 77, -1, 76, -1, 69, -1, 74, 77, 81, 79, 77, 76, 74, -1 }; // D F E A ...
        int bar = 0;
        for (double b = t0; b < t1 - 0.01; b += beat * 4, bar++)
        {
            int ci = bar % 4; int root = roots[ci];
            for (int k = 0; k < 16; k++)
            {
                double tt = b + k * beat / 4; if (tt >= t1) break;
                Saw(o, At(tt), Len(beat / 4 * 0.85), Note(root + riff[k]), 0.46 * inten, 700 + 900 * inten, 0.004, 0.003, 0.02);
            }
            for (int q = 0; q < 4; q++)
            {
                double tt = b + q * beat; if (tt >= t1) break;
                if (q == 0 || q == 2) Kick(o, At(tt), 1.0 * inten);
                if (q == 1 || q == 3) { Snare(o, At(tt), 0.62 * inten); Taiko(o, At(tt), 0.5 * inten); }
                if (hats) { Hat(o, At(tt), 0.14 * inten, 0.05); Hat(o, At(tt + beat / 2), 0.10 * inten, 0.04); }
                foreach (int m in chords[ci]) Saw(o, At(tt + beat / 2), Len(beat * 0.24), Note(m + 12), 0.15 * inten, 2600, 0.004, 0.004, 0.05);
            }
            Chord(o, b, Math.Min(t1, b + beat * 4), chords[ci], 0.10 * inten, 1100, 0.05, 0.2, false);
            if (lead) for (int k = 0; k < 8; k++)
                {
                    int m = theme[(bar % 2) * 8 + k]; double tt = b + k * beat / 2;
                    if (m < 0 || tt >= t1) continue;
                    Saw(o, At(tt), Len(beat * 0.48), Note(m), 0.24 * inten, 3200, 0.007, 0.01, 0.1);
                }
        }
    }

    // ---------------------------------------------------------------- partitur (detik = detik adegan di IntroCutscene.cs)
    // 0 kota & judul | 5.0 lab | 8.0 retak | 9.4 pecah | 11.0 kabur | 13.8 pintu mobil | 14.2 tancap gas | 17.0 tabrakan
    // 17.8 terpojok | 21.6 pisau terbuka | 23.6 menerjang | 24.3 HENING (layar hitam) | 25.0 DEADZONE | 26.0 CHAPTER 1 | 30.0 selesai
    // (detik versi lama; lihat Warp di atas untuk detik sebenarnya)
    public static float[] IntroScore()
    {
        Seed(7070); warp = true;
        const double Total = 30.1;
        var o = new float[At(Total)];   // sampai layar hitam
        var e = new float[At(Total)];   // judul (dipisah supaya gema adegan tidak bocor ke keheningan)

        // 0 - 5.0 kota malam: angin & hujan, dengung, motif piano, guntur, tarikan ke lab
        Noise(o, 0, 5.2, 0.16, 300, 6000, 0.8, 0.2, false);
        Noise(o, 0, 5.2, 0.10, 60, 400, 1.0, 0.2, false);
        Drone(o, 0.0, 5.0, 26, 0.16, 260, 1.4, 0.05); Drone(o, 0.0, 5.0, 38, 0.10, 400, 1.6, 0.05);
        Piano(o, 0.45, 74, 0.32, 3.0); Piano(o, 1.35, 77, 0.27, 2.8); Piano(o, 2.25, 76, 0.26, 2.8); Piano(o, 3.15, 69, 0.30, 3.0); Piano(o, 3.15, 50, 0.22, 3.0);
        Noise(o, 2.2, 2.4, 0.75, 20, 240, 0.02, 2.1, false); Sub(o, 2.22, 0.5, 2.0, 55, 28);       // guntur
        Riser(o, 4.0, 5.0, 0.45);
        // 5.0 lab: hentakan, alarm, detik jam memburu, klaster senar & paduan suara membesar, detak jantung
        Braam(o, 5.0, 0.75, 2.4); Hit(o, 5.0, 0.8);
        Chord(o, 5.0, 9.4, new[] { 50, 51, 57, 58 }, 0.07, 1600, 2.0, 0.05, true);
        Drone(o, 5.0, 9.4, 26, 0.2, 230, 0.3, 0.05);
        { double t = 5.1, g = 0.6; int n = 0; while (t < 9.35) { Tick(o, t, 0.12, n++ % 2 == 0 ? 2400 : 1800); t += g; g = Math.Max(0.11, g * 0.93); } }
        { double t = 5.3, g = 0.85; while (t < 9.3) { Heart(o, t, 0.45); t += g; g = Math.Max(0.36, g * 0.93); } }
        for (int i = 0; i < 8; i++) Tone(o, 5.05 + i * 0.45, 0.22, i % 2 == 0 ? 988 : 880, 0.035);  // nada alarm
        // 8.0 retak
        Hit(o, 8.0, 0.75); Braam(o, 8.0, 0.5, 1.0); Noise(o, 8.0, 0.4, 0.4, 2500, 12000, 0.002, 0.35, false);
        Riser(o, 8.4, 9.4, 0.55);
        // 9.4 pecah: hentakan terbesar di lab, jeritan paduan suara, lalu tremolo senar mengejar
        Braam(o, 9.4, 1.0, 2.4); Hit(o, 9.4, 1.0); Sub(o, 9.4, 0.7, 1.6, 75, 30); Noise(o, 9.4, 1.0, 0.7, 1500, 12000, 0.002, 0.9, false);
        Choir(o, At(9.4), Len(1.4), Note(74), 0.10); Choir(o, At(9.4), Len(1.4), Note(75), 0.08);
        for (double t = 9.6; t < 11.0; t += 0.0625) Saw(o, At(t), Len(0.05), Note(t < 10.3 ? 62 : 63), 0.10 + (t - 9.6) * 0.07, 2400, 0.005, 0.003, 0.02);
        { double t = 9.7, g = 0.34; while (t < 10.95) { Taiko(o, At(t), 0.45 + (t - 9.7) * 0.35); t += g; g = Math.Max(0.09, g * 0.82); } }
        Riser(o, 10.3, 11.0, 0.6);
        // 11.0 - 17.0 kabur & mengebut, 136 BPM
        Hit(o, 11.0, 0.9); Braam(o, 11.0, 0.55, 1.2);
        Drive(o, 11.0, 14.2, 0.9, true, false, 136);
        Hit(o, 13.8, 0.55);                                                    // pintu mobil dibanting
        Braam(o, 14.2, 0.6, 1.4); Drive(o, 14.2, 16.3, 1.05, true, true, 136);
        Hit(o, 15.67, 0.8); Hit(o, 15.98, 0.8);                                // zombie dilindas
        for (double t = 16.3, g = 0.11; t < 17.0; t += g, g = Math.Max(0.04, g * 0.93)) Snare(o, At(t), 0.25 + (t - 16.3) * 0.6);
        Drone(o, 16.3, 17.0, 38, 0.3, 1200, 0.05, 0.01); Riser(o, 16.2, 17.0, 0.7);
        // 17.0 tabrakan, telinga berdenging
        Braam(o, 17.0, 1.0, 2.2); Hit(o, 17.0, 1.0); Sub(o, 17.0, 0.9, 2.0, 80, 26); Noise(o, 17.0, 1.3, 0.8, 300, 9000, 0.002, 1.2, false);
        Tone(o, 17.1, 1.6, 3520, 0.05);
        // 17.8 terpojok: klaster rendah mengencang, paduan suara sumbang naik, tarikan napas sebelum pisau
        Noise(o, 17.8, 3.7, 0.10, 60, 420, 0.8, 0.1, false);
        Chord(o, 17.9, 21.6, new[] { 38, 39, 45 }, 0.17, 520, 1.8, 0.03, false);
        Chord(o, 18.8, 21.6, new[] { 74, 75, 80 }, 0.05, 3000, 2.2, 0.03, true);
        Noise(o, 20.9, 0.7, 0.6, 800, 9000, 0.01, 0.01, true);
        // 21.6 pisau terbuka: denting bilah + BRAAM, lalu drum perang naik
        Shing(o, 21.6, 0.95); Braam(o, 21.6, 0.85, 1.6);
        Drive(o, 21.85, 23.6, 1.0, true, false, 136);
        Chord(o, 21.85, 23.6, new[] { 50, 53, 57 }, 0.05, 2000, 0.6, 0.02, true);
        Riser(o, 22.5, 23.6, 0.7);
        // 23.6 menerjang: hentakan, jeritan, putus mendadak di 24.3
        Braam(o, 23.6, 1.0, 0.9); Hit(o, 23.6, 1.0); Sub(o, 23.6, 0.7, 0.8, 80, 35);
        Choir(o, At(23.6), Len(0.7), Note(74), 0.14); Choir(o, At(23.6), Len(0.7), Note(75), 0.12); Riser(o, 23.65, 24.3, 0.6);

        // 25.0 DEADZONE: dentuman, paduan suara D minor, motif piano di CHAPTER 1
        Hit(e, 25.0, 1.0); Sub(e, 25.0, 1.0, 3.5, 90, 26); Braam(e, 25.0, 0.9, 3.0); Shing(e, 25.05, 0.3);
        Chord(e, 25.0, 30.0, new[] { 38, 50, 53, 57, 62 }, 0.08, 1200, 0.6, 2.0, true);
        Piano(e, 26.0, 74, 0.30, 3.0); Piano(e, 26.7, 77, 0.26, 2.8); Piano(e, 27.4, 76, 0.26, 2.8); Piano(e, 28.2, 69, 0.30, 1.8); Piano(e, 28.2, 50, 0.28, 1.8);

        // ---- lapisan ketegangan (BattleScore.cs): denyut senar, detak jantung, Shepard naik, ostinato, tom, logam menjerit
        // kota: denyut senar rendah yang pelan-pelan menguat, detak jantung samar, nada Shepard tipis menuju lab
        for (double t = 0.6; t < 5.0; t += 0.5) Spic(o, t, 0.42, t % 1 < 0.5 ? 38 : 39, 0.08 + t * 0.014, 0.3);
        Heart(o, 1.2, 0.22); Heart(o, 2.6, 0.26); Heart(o, 3.8, 0.3); Shepard(o, 2.2, 2.8, 0.08, 0.6);
        // lab: ostinato semitone yang memburu bersama detik jam
        { double t = 5.1, g = 0.3; int k = 0; while (t < 9.35) { Spic(o, t, Math.Min(0.2, g), k++ % 2 == 0 ? 62 : 63, 0.1, 0.7); t += g; g = Math.Max(0.075, g * 0.95); } }
        Shepard(o, 5.0, 4.4, 0.07, 0.8);
        // kabur & mengebut: senar 16-an di atas drum, tom di ujung tiap bar, Shepard naik terus
        { double sb = 60.0 / 136 / 4; int[] ar = { 62, 65, 69, 65, 62, 65, 70, 65, 62, 65, 69, 74, 72, 69, 65, 64 }; int k = 0;
          for (double t = 11.0; t < 16.3; t += sb, k++) Spic(o, t, sb * 0.9, ar[k % 16] + (t > 14.2 ? 12 : 0), 0.07, 0.85);
          for (double t = 11.0 + 60.0 / 136 * 3; t < 16.3; t += 60.0 / 136 * 4) for (int j = 0; j < 4; j++) Tom(o, t + j * sb, 150 - j * 18, 0.4); }
        Shepard(o, 11.0, 6.0, 0.06, 0.7);
        // terpojok: detak jantung memburu, jam berdetak makin cepat, logam menjerit, Shepard naik
        { double t = 17.9, g = 0.75; while (t < 21.45) { Heart(o, t, 0.5); t += g; g = Math.Max(0.32, g * 0.92); } }
        { double t = 18.0, g = 0.5; int n = 0; while (t < 21.5) { Tick(o, t, 0.1, n++ % 2 == 0 ? 2400 : 1800); t += g; g = Math.Max(0.1, g * 0.94); } }
        Scrape(o, 18.4, 3.1, 0.05); Shepard(o, 18.0, 3.6, 0.09, 0.85);
        // pisau -> menerjang: ostinato & tom
        { double sb = 60.0 / 136 / 4; int k = 0; for (double t = 21.85; t < 23.6; t += sb, k++) Spic(o, t, sb * 0.9, k % 4 == 3 ? 75 : 74, 0.08, 0.9);
          for (int j = 0; j < 6; j++) Tom(o, 23.6 - 6 * sb + j * sb, 160 - j * 15, 0.45 + j * 0.05); }

        var a = Reverb(o, 0.26, 1.2, SR);
        int cut = At(24.3), cf = At(0.02);
        for (int i = cut; i < a.Length; i++) a[i] *= (float)Math.Max(0, 1 - (i - cut) / (double)cf);   // hening total saat layar hitam
        var b = Reverb(e, 0.32, 1.3, SR);
        var w = new float[a.Length];
        for (int i = 0; i < w.Length; i++) w[i] = (float)Tanh((a[i] + b[i]) * 1.2);
        Fade(w, 0.05, 1.2);
        warp = false;
        return w;
    }
}
