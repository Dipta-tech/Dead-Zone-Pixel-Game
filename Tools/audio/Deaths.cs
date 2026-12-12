// DEAD ZONE - suara mati zombie per jenis (C# 5, dikompilasi bersama Synth.cs oleh make_audio.ps1).
// walker = sfx_enemy_death_1..3 (DeathScream di Synth.cs), crawler = sfx_crawler_death; sisanya di sini:
// runner = jeritan tinggi yang putus mendadak jadi cekikan, tank = raungan berat yang turun + badan besar menghantam tanah,
// bloater = gelegak perut + desah basah yang mengempis (letusannya sendiri sfx_bloater_burst).
using System;

public static partial class Synth
{
    public static float[] RunnerDeath(int v)
    {
        double hi = 520 + v * 70;
        var g = Raspy(0.75, Pts(0, hi * 0.8, 0.08, hi, 0.32, hi * 1.08, 0.42, hi * 0.55, 1, 120), Pts(0, 900, 0.3, 1150, 1, 600), K(2100 + v * 180),
            Pts(0, 0, 0.02, 1, 0.34, 0.95, 0.4, 0.25, 0.7, 0.35, 1, 0), 1.25, 0.7, 0.55, 3800, 930 + v);
        Seed(940 + v);
        var lp = new LP(); lp.Set(520, SR);
        for (int i = 0; i < g.Length; i++)
        {
            double t = i / (double)g.Length;
            if (t > 0.42) g[i] *= (float)(0.4 + 0.6 * Math.Abs(Math.Sin(i * 2 * Math.PI * 17 / SR))); // tercekik
            g[i] += (float)(lp.Tick(Rn()) * 0.9 * Math.Max(0, t - 0.45));
        }
        return Reverb(Pad(g, 0.4), 0.22, 1.0, SR);
    }

    public static float[] TankDeath()
    {
        var a = Voice(2.2, t => 62 - 34 * t + 8 * Math.Sin(t * 9), Pts(0, 520, 0.4, 600, 1, 300), K(850), K(2100), Pts(0, 0, 0.06, 1, 0.55, 0.8, 1, 0), 0.45, 1.0, 0.7, 0.2, 960);
        var b = Voice(2.2, t => 124 - 70 * t, K(650), K(1100), K(2400), Pts(0, 0, 0.1, 0.8, 0.5, 0.6, 1, 0), 0.35, 0.9, 0.5, 0.18, 961);
        var o = Pad(Mix(a, b), 1.1);
        Seed(962);
        // badan besar roboh: dua hentakan berat + debu
        Thud(o, 1.55, 1.4, 52, 0.12); Tick(o, 1.55, 0.6, 80, 900, 0.03); Thud(o, 1.78, 0.8, 60, 0.09); Tick(o, 1.78, 0.35, 120, 1400, 0.02);
        Normalize(o, 0.95f);
        return Reverb(o, 0.3, 1.4, SR);
    }

    // badan menghantam tanah (sfx_body_fall_1..3): dentum rendah badan + tepukan daging + gesekan kain/kerikil yang menyusul
    public static float[] BodyFall(int v)
    {
        Seed(980 + v);
        var o = new float[(int)(0.75 * SR)];
        double a = 0.01, f = 68 + v * 9;
        Thud(o, a, 1.2, f, 0.07); Tick(o, a, 0.55, 90, 1100, 0.018); Slap(o, a + 0.004, 0.7);
        Thud(o, a + 0.11 + v * 0.02, 0.45, f * 1.2, 0.045); Tick(o, a + 0.11 + v * 0.02, 0.3, 120, 1600, 0.012); // anggota badan menyusul
        Cloth(o, a + 0.02, 0.22, 0.5);
        var h = new HP(); h.Set(1800, SR); var l = new LP(); l.Set(5200, SR); int s0 = (int)(0.05 * SR);
        for (int i = 0; i < (int)(0.3 * SR); i++) { double t = i / (double)SR; Put(o, s0 + i, l.Tick(h.Tick(Rn())) * Math.Exp(-t / 0.08) * 0.12 * (0.6 + 0.4 * Math.Sin(t * 90))); } // kerikil
        Normalize(o, 0.9f);
        return Reverb(o, 0.18, 0.8, SR);
    }

    public static float[] BloaterDeath()
    {
        var g = Voice(1.3, t => 70 - 25 * t + 10 * Math.Sin(t * 31), Pts(0, 380, 1, 260), K(720), K(1900), Pts(0, 0, 0.05, 1, 0.6, 0.6, 1, 0), 0.6, 0.8, 0.8, 0.3, 970);
        Seed(971);
        var o = Pad(g, 0.5);
        var r = new Res(); r.Set(260, 120, SR);
        for (int k = 0; k < 9; k++) // gelembung cairan di perut
        {
            int s = (int)((0.1 + k * 0.12 + U(0, 0.05)) * SR), n = (int)(0.06 * SR); double f = U(140, 320), ph = 0;
            for (int i = 0; i < n && s + i < o.Length; i++) { double t = i / (double)SR; ph += f * (1 + t * 8) / SR; o[s + i] += (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-t / 0.018) * 0.35); }
        }
        for (int i = 0; i < o.Length; i++) { double t = i / (double)o.Length; o[i] += (float)(r.Tick(Rn()) * 0.5 * Math.Max(0, t - 0.5)); } // desah mengempis
        Normalize(o, 0.9f);
        return Reverb(o, 0.24, 1.1, SR);
    }
}
