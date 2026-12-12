// DEAD ZONE - peringatan kiamat zombie (sfx_doom_warning), diputar saat Commander Gazz direkrut dan gerombolan menyerbu camp
// (HUD.Doom). Isinya: desis yang membengkak, dentuman "BRAAAM" kuningan rendah yang terdistorsi, sirene serangan udara
// dua nada (interval minor yang sumbang) naik-turun, paduan suara erangan zombie, detak jantung berat, dan dentuman kedua.
// C# 5, dikompilasi bersama Synth.cs oleh make_audio.ps1 (-Only doom).
using System;

public static partial class Synth
{
    static int Ix(double s) { return (int)(s * SR); }

    // kuningan rendah terdistorsi (cluster beberapa nada): filter membuka cepat lalu menutup perlahan
    static void Braam(float[] o, double t, double dur, double[] midis, double vol)
    {
        int a = Ix(t), n = Ix(dur);
        foreach (var m in midis)
        {
            double f = Note((int)m); var ph = new double[4]; var l = new LP(); var l2 = new LP();
            for (int i = 0; i < n && a + i < o.Length; i++)
            {
                double x = i / (double)SR, s = 0;
                if ((i & 15) == 0) { double c = 180 + 2400 * Math.Min(1, x / 0.05) * Math.Exp(-x / 0.9); l.Set(c, SR); l2.Set(c, SR); }
                for (int k = 0; k < 4; k++) { ph[k] += f * (1 + (k - 1.5) * 0.006) / SR; s += ph[k] % 1 * 2 - 1; }
                double env = Math.Min(1, x / 0.02) * Math.Min(1, (dur - x) / 0.6);
                o[a + i] += (float)(Tanh(l2.Tick(l.Tick(s)) * 2.2) * vol * env / midis.Length);
            }
        }
        // sub dentum di bawahnya
        double sp = 0;
        for (int i = 0; i < Ix(1.6) && a + i < o.Length; i++) { double x = i / (double)SR; sp += 36 * (1 + 1.4 * Math.Exp(-x / 0.03)) / SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * sp) * Math.Exp(-x / 0.55) * Math.Min(1, x / 0.002) * vol * 1.1); }
        Tick(o, t, 0.9 * vol, 60, 3200, 0.05);
    }

    public static float[] DoomWarning()
    {
        double D = 6.0; var o = new float[Ix(D)]; Seed(1313);

        // 1. desis membengkak (seperti kaset diputar terbalik) menuju dentuman pertama
        { var lp = new LP(); for (int i = 0; i < Ix(0.5); i++) { double x = i / 0.5 / SR; lp.Set(300 + 5000 * x * x, SR); o[i] += (float)(lp.Tick(Rn()) * Math.Pow(x, 3) * 0.9); } }

        // 2. BRAAAM pertama + simbal
        Braam(o, 0.5, 2.6, new double[] { 28, 34, 40, 41 }, 0.95);
        Crash(o, 0.5, 0.35);

        // 3. sirene serangan udara: dua rotor (nada & minor ketiga di atasnya), naik pelan, meraung, lalu turun melolong
        {
            double p1 = 0, p2 = 0; var l = new LP(); l.Set(2600, SR); var h = new HP(); h.Set(120, SR);
            int a = Ix(0.55), n = Ix(5.3);
            for (int i = 0; i < n && a + i < o.Length; i++)
            {
                double x = i / (double)SR, f;
                if (x < 1.7) f = 140 + 430 * Math.Sin(x / 1.7 * Math.PI / 2);
                else if (x < 3.0) f = 570 + 14 * Math.Sin(x * 7);
                else f = 570 - 390 * Math.Pow((x - 3.0) / 2.3, 1.4);
                p1 += f / SR; p2 += f * 1.189 / SR;
                double s = Math.Sin(2 * Math.PI * p1) + 0.45 * Math.Sin(4 * Math.PI * p1) + 0.8 * Math.Sin(2 * Math.PI * p2) + 0.3 * Math.Sin(6 * Math.PI * p2);
                double env = Math.Min(1, x / 0.9) * Math.Min(1, (5.3 - x) / 0.5) * (0.82 + 0.18 * Math.Sin(2 * Math.PI * 4.2 * x));
                o[a + i] += (float)(h.Tick(l.Tick(Tanh(s * 1.6))) * env * 0.32);
            }
        }

        // 4. paduan suara erangan zombie yang ikut naik (banyak mulut, nada berbeda, tersebar dalam waktu)
        for (int k = 0; k < 7; k++)
        {
            double b = 52 + k * 11, st = 0.7 + k * 0.33;
            var g = Raspy(3.2 - k * 0.15, t => b * (1 + 0.3 * t + 0.08 * Math.Sin(t * 13 + k)), Pts(0, 420, 0.5, 680, 1, 450), Pts(0, 760, 0.5, 1050, 1, 800),
                Pts(0, 0, 0.2, 1, 0.8, 0.9, 1, 0), 0.9, 1.1, 0.6, 2600, 1400 + k * 7);
            int a = Ix(st); for (int i = 0; i < g.Length && a + i < o.Length; i++) o[a + i] += g[i] * 0.16f;
        }

        // 5. detak jantung berat (lub-dub) yang makin cepat
        for (double t = 1.2, gap = 0.82; t < D - 0.5; t += gap, gap = Math.Max(0.5, gap * 0.93))
        { Thud(o, t, 0.85, 46, 0.11); Thud(o, t + 0.17, 0.6, 40, 0.09); }

        // 6. dentuman kedua yang lebih rendah + logam menjerit, lalu raungan tank di kejauhan
        Braam(o, 3.1, 2.7, new double[] { 26, 33, 38 }, 0.9);
        Crash(o, 3.1, 0.25);
        { var r = TankRoar(); int a = Ix(3.25); for (int i = 0; i < r.Length && a + i < o.Length; i++) o[a + i] += r[i] * 0.35f; }

        // ujung memudar
        for (int i = 0; i < o.Length; i++) { double x = i / (double)SR; if (x > D - 0.8) o[i] *= (float)((D - x) / 0.8); }
        var w = Reverb(o, 0.28, 1.5, SR);
        Normalize(w, 1f);
        for (int i = 0; i < w.Length; i++) w[i] = (float)(Tanh(w[i] * 2.4) / Tanh(2.4)); // saturasi: lebih padat & menekan
        Normalize(w, 0.97f);
        return w;
    }
}
