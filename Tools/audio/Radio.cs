// DEAD ZONE - suara radio saat menunggu helikopter di helipad (Evac, 60 detik).
//   amb_radio_chatter : latar radio militer yang diputar berulang (desis statis, gemerisik, dan obrolan radio jauh yang
//                       tidak jelas kata-katanya: suara mirip ucapan dari pulsa pita suara + formant, terpotong pita radio,
//                       diawali "klik-kssh" squelch dan diakhiri bunyi bip "roger").
//   sfx_radio_in      : satu pesan masuk (klik squelch + semburan statis + bip dua nada), diputar tiap baris chat radio.
// C# 5, dikompilasi bersama Synth.cs oleh make_audio.ps1 (-Only radio).
using System;

public static partial class Synth
{
    // ucapan radio tanpa kata: rangkaian suku kata dengan nada & formant acak, lalu disaring seperti speaker radio
    static void RadioVoice(float[] o, double t, double dur, double f0, double vol)
    {
        int a = (int)(t * SR), n = (int)(dur * SR); var r1 = new Res(); var r2 = new Res(); var r3 = new Res();
        var hp = new HP(); hp.Set(420, SR); var lp = new LP(); lp.Set(2700, SR); var lp2 = new LP(); lp2.Set(3000, SR);
        double ph = 0, sylT = 0, sylLen = 0.12, fa = 600, fb = 1400, ta = fa, tb = fb, pitch = f0; bool voiced = true;
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR;
            if (x >= sylT + sylLen)
            {   // suku kata baru: vokal acak (formant), kadang jeda pendek atau konsonan desis
                sylT = x; sylLen = 0.07 + rng.NextDouble() * 0.16; voiced = rng.NextDouble() > 0.14;
                ta = 300 + rng.NextDouble() * 550; tb = 900 + rng.NextDouble() * 1500; pitch = f0 * (0.85 + rng.NextDouble() * 0.35);
            }
            if ((i & 31) == 0) { fa += (ta - fa) * 0.25; fb += (tb - fb) * 0.25; r1.Set(fa, 90, SR); r2.Set(fb, 140, SR); r3.Set(2500, 300, SR); }
            double k = (x - sylT) / sylLen, env = Math.Sin(Math.PI * Math.Min(1, Math.Max(0, k))); env = Math.Pow(env, 0.6);
            ph += pitch * (1 + 0.02 * Math.Sin(x * 31)) / SR; double glot = Math.Pow(1 - ph % 1, 3) * 2 - 0.5; // pulsa pita suara
            double src = voiced ? glot : Rn() * 0.6;
            double s = r1.Tick(src) * 1.1 + r2.Tick(src) * 0.8 + r3.Tick(src) * 0.25;
            s = lp2.Tick(lp.Tick(hp.Tick(s))) * 6;
            double edge = Math.Min(1, x / 0.03) * Math.Min(1, (dur - x) / 0.05);
            o[a + i] += (float)(Tanh(s * 2.5) * 0.55 * env * edge * vol);
        }
    }

    // klik tombol PTT + semburan statis "kssh"
    static void Squelch(float[] o, double t, double vol, double len)
    {
        int a = (int)(t * SR); var hp = new HP(); hp.Set(900, SR); var lp = new LP(); lp.Set(5200, SR);
        for (int i = 0; i < (int)(len * SR) && a + i < o.Length; i++)
        {
            double x = i / (double)SR, click = x < 0.004 ? (1 - x / 0.004) * (i % 2 == 0 ? 1 : -1) : 0;
            o[a + i] += (float)((click * 0.9 + lp.Tick(hp.Tick(Rn())) * Math.Exp(-x / (len * 0.45)) * 0.75) * vol);
        }
    }

    // bip "roger" dua nada
    static void Roger(float[] o, double t, double vol)
    {
        int a = (int)(t * SR);
        for (int i = 0; i < (int)(0.16 * SR) && a + i < o.Length; i++)
        {
            double x = i / (double)SR, f = x < 0.07 ? 1450 : 1100, env = Math.Min(1, x / 0.004) * Math.Min(1, (0.16 - x) / 0.01) * (x > 0.065 && x < 0.075 ? 0.2 : 1);
            o[a + i] += (float)(Math.Sign(Math.Sin(2 * Math.PI * f * x)) * 0.22 * env * vol);
        }
    }

    // desis & gemerisik statis yang terus menerus
    static void Static(float[] o, double vol)
    {
        var hp = new HP(); hp.Set(350, SR); var lp = new LP(); lp.Set(3400, SR);
        for (int i = 0; i < o.Length; i++)
        {
            double x = i / (double)SR, sw = 0.75 + 0.25 * Math.Sin(x * 1.3) * Math.Sin(x * 0.37 + 1);
            double crackle = rng.NextDouble() < 0.0009 ? Rn() * 3 : 0;
            o[i] += (float)((lp.Tick(hp.Tick(Rn())) * sw + crackle) * vol);
        }
    }

    public static float[] RadioChatter()
    {
        double D = 18.0; var o = new float[(int)(D * SR)]; Seed(4242);
        Static(o, 0.07);
        // beberapa transmisi dengan suara berbeda (nada dasar beda = orang berbeda), jeda statis di antaranya
        double t = 0.6; double[] voices = { 118, 96, 142, 108, 130 }; int v = 0;
        while (t < D - 3.2)
        {
            double len = 1.4 + rng.NextDouble() * 2.0;
            Squelch(o, t, 0.5, 0.16);
            RadioVoice(o, t + 0.12, len, voices[v++ % voices.Length], v % 3 == 0 ? 0.55 : 0.8);
            Squelch(o, t + 0.12 + len, 0.4, 0.22);
            if (rng.NextDouble() < 0.5) Roger(o, t + 0.16 + len, 0.7);
            t += len + 1.0 + rng.NextDouble() * 1.8;
        }
        // ujung awal & akhir disamakan supaya putaran ulangnya mulus
        int f = (int)(0.25 * SR);
        for (int i = 0; i < f; i++) { double k = i / (double)f; o[i] = (float)(o[i] * k + o[o.Length - f + i] * (1 - k)); } // ekor dilebur ke awal
        Array.Resize(ref o, o.Length - f);
        return o;
    }

    public static float[] RadioIn()
    {
        var o = new float[(int)(0.75 * SR)]; Seed(77);
        Squelch(o, 0.0, 0.85, 0.3);
        Roger(o, 0.3, 1.0);
        { var hp = new HP(); hp.Set(350, SR); var lp = new LP(); lp.Set(3400, SR); for (int i = (int)(0.25 * SR); i < o.Length; i++) { double x = i / (double)SR - 0.25; o[i] += (float)(lp.Tick(hp.Tick(Rn())) * 0.12 * Math.Exp(-x / 0.25)); } }
        return o;
    }
}
