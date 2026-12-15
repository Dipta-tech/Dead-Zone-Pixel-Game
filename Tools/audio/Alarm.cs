// DEAD ZONE - alarm kebakaran pos militer (amb_camp_alarm), berputar terus setelah peringatan kiamat zombie (AudioManager, Level.HoldCamp).
// "KRIIIING - KRIIIING": dua lonceng besi dipukul palu listrik belasan kali per detik (nadanya sedikit berbeda sehingga sumbang
// dan bergetar), berhenti sebentar sambil bergaung, lalu meraung lagi. Di bawahnya ada dentum dan dengung rendah yang mencekam.
// Panjangnya dua dering (6 dtk); ekor gemanya dilipat ke awal supaya sambungannya mulus.
// C# 5, dikompilasi bersama Synth.cs oleh make_audio.ps1 (-Only alarm).
using System;

public static partial class Synth
{
    // satu lonceng yang dipukul terus selama dur detik; tiap pukulan menambah getaran pada nada-nada logamnya
    static void FireBell(float[] o, double t, double dur, double rate, double f0, double vol)
    {
        double[] part = { 1, 1.52, 2.03, 2.74, 3.61, 4.48, 5.83 }, amp = { 0.75, 0.55, 1.0, 0.85, 0.65, 0.5, 0.3 }, decay = { 0.55, 0.45, 0.38, 0.28, 0.2, 0.14, 0.09 };
        int K = part.Length, a = Ix(t), n = Ix(dur + 1.4); var e = new double[K]; var ph = new double[K]; double next = 0, click = 0; var hp = new HP(); hp.Set(2500, SR);
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR;
            if (x < dur && x >= next)
            {
                next += 1 / rate * (1 + 0.05 * Rn()); double hit = 0.85 + 0.15 * Rn(); click = 1;
                for (int k = 0; k < K; k++) e[k] = Math.Min(1.25, e[k] + 0.7 * hit);
            }
            double s = 0;
            for (int k = 0; k < K; k++) { ph[k] += f0 * part[k] / SR; s += Math.Sin(2 * Math.PI * ph[k]) * e[k] * amp[k]; e[k] *= Math.Exp(-1 / (decay[k] * (x < dur ? 0.35 : 1) * SR)); }
            click *= Math.Exp(-1 / (0.0025 * SR));
            o[a + i] += (float)((s * 0.3 + hp.Tick(Rn()) * click * 0.5) * vol);
        }
    }

    public static float[] CampAlarm()
    {
        const double D = 6.0; int n = Ix(D); var bell = new float[n * 2]; var low = new float[n * 2]; Seed(911); // dua putaran: yang kedua sudah berisi ekor gema putaran pertama
        for (int rep = 0; rep < 4; rep++)
        {
            double t = rep * 3.0;
            FireBell(bell, t, 2.35, 17, 655, 0.9); FireBell(bell, t + 0.02, 2.33, 19, 698, 0.6); // nada kedua hampir semitone di atasnya: sumbang
            Thud(low, t, 0.9, 44, 0.22); if (rep % 2 == 0) Thud(low, t + 1.5, 0.6, 38, 0.2);
        }
        for (int i = 0; i < low.Length; i++)
        {
            double x = i / (double)SR; // 55 & 58 Hz berdenyut 3x per detik, utuh dalam 6 detik
            low[i] += (float)(0.16 * (Math.Sin(2 * Math.PI * 55 * x) + Math.Sin(2 * Math.PI * 58 * x) + 0.5 * Math.Sin(2 * Math.PI * 82.5 * x)));
        }
        var w = Reverb(bell, 0.26, 1.9, SR); var o = new float[n];
        for (int i = 0; i < n; i++) o[i] = w[n + i];
        Normalize(o, 1f);
        for (int i = 0; i < n; i++) o[i] = (float)Tanh(o[i] * 2.3 + low[n + i] * 0.8); // dipadatkan: keras & menusuk
        Normalize(o, 0.97f);
        return o;
    }
}
