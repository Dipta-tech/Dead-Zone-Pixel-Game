// DEAD ZONE - musik pertarungan: tema boss (mus_boss) & tema bertahan menunggu helikopter (mus_evac),
// plus instrumen tambahan untuk lapisan ketegangan musik cutscene (IntroScore.cs). Semua disintesis, C# 5.
// Motif utama game (D - F - E - A, dari musik cutscene) dipakai lagi di tema boss supaya terdengar satu kesatuan.
using System;

public static partial class Synth
{
    // ---------------------------------------------------------------- instrumen
    // senar spiccato: 3 saw sedikit sumbang, filter membuka sesaat lalu menutup (gesekan pendek bertenaga)
    static void Spic(float[] o, double t, double dur, int midi, double vol, double bright)
    {
        int a = At(t), n = Len(dur); double f = Note(midi), p1 = rng.NextDouble(), p2 = rng.NextDouble(), p3 = rng.NextDouble();
        var l = new LP(); var l2 = new LP();
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR;
            if ((i & 15) == 0) { double c = 350 + bright * 4200 * Math.Exp(-x / 0.045); l.Set(c, SR); l2.Set(c, SR); }
            p1 += f / SR; p2 += f * 1.004 / SR; p3 += f * 0.996 / SR;
            double s = (p1 % 1 * 2 - 1) + (p2 % 1 * 2 - 1) + (p3 % 1 * 2 - 1);
            double env = Math.Min(1, x / 0.004) * Math.Exp(-x / (dur * 0.7)) * Math.Min(1, (dur - x) / 0.008);
            o[a + i] += (float)(l2.Tick(l.Tick(s)) * vol * env / 3);
        }
    }
    // gitar distorsi power chord (root, kwint, oktaf); mute = palm mute pendek & gelap
    static void Chug(float[] o, double t, double dur, int root, double vol, bool mute)
    {
        int a = At(t), n = Len(dur); int[] iv = { 0, 7, 12 }; var ph = new double[6]; var l = new LP(); var l2 = new LP(); var h = new HP(); h.Set(90, SR);
        l.Set(mute ? 750 : 2400, SR); l2.Set(mute ? 1100 : 3600, SR);
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, s = 0;
            for (int k = 0; k < 6; k++) { ph[k] += Note(root + iv[k % 3]) * (k < 3 ? 1.0 : 1.006) / SR; s += ph[k] % 1 * 2 - 1; }
            double env = Math.Min(1, x / 0.002) * (mute ? Math.Exp(-x / 0.06) : Math.Min(1, (dur - x) / 0.03));
            o[a + i] += (float)(l2.Tick(Tanh(l.Tick(h.Tick(s)) * 3.2)) * vol * env);
        }
    }
    static void Tom(float[] o, double t, double f, double vol)
    {
        int a = At(t); double ph = 0; var lp = new LP(); lp.Set(1500, SR);
        for (int i = 0; i < Len(0.45) && a + i < o.Length; i++) { double x = i / (double)SR; ph += f * (1 + 0.7 * Math.Exp(-x / 0.03)) / SR; o[a + i] += (float)((Math.Sin(2 * Math.PI * ph) + lp.Tick(Rn()) * 0.5 * Math.Exp(-x / 0.02)) * Math.Exp(-x / 0.18) * vol); }
    }
    static void Crash(float[] o, double t, double vol)
    {
        int a = At(t); var h = new HP(); h.Set(4200, SR); var r = new Res(); r.Set(6800, 2500, SR);
        for (int i = 0; i < Len(2.2) && a + i < o.Length; i++) { double x = i / (double)SR, nz = h.Tick(Rn()); o[a + i] += (float)((nz * 0.7 + r.Tick(nz) * 1.6) * Math.Exp(-x / 0.7) * Math.Min(1, x / 0.002) * vol); }
    }
    // nada Shepard: terasa naik terus tanpa henti (ketegangan tanpa ujung)
    static void Shepard(float[] o, double t0, double dur, double vol, double rate)
    {
        int a = At(t0), n = Len(dur); const int K = 7; var ph = new double[K];
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, s = 0;
            for (int k = 0; k < K; k++)
            {
                double pos = ((k + x * rate) % K) / K, f = 55 * Math.Pow(2, pos * K), g = Math.Exp(-Math.Pow((pos - 0.5) / 0.2, 2));
                ph[k] += f / SR; s += Math.Sin(2 * Math.PI * ph[k]) * g;
            }
            double env = Math.Min(1, x / 0.4) * Math.Min(1, (dur - x) / 0.15);
            o[a + i] += (float)(s * vol * env * 0.3);
        }
    }
    // logam menjerit: senar busur pada lembaran besi (parsial tidak harmonis yang bergoyang)
    static void Scrape(float[] o, double t, double dur, double vol)
    {
        int a = At(t), n = Len(dur); double[] fs = { 523, 1127, 1789, 2611, 3307 }; var ph = new double[fs.Length]; var bp = new Res(); bp.Set(1900, 900, SR);
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, k = x / dur, s = bp.Tick(Rn()) * 0.6;
            for (int j = 0; j < fs.Length; j++) { ph[j] += fs[j] * (1 + 0.012 * Math.Sin(x * (3.1 + j) + j)) / SR; s += Math.Sin(2 * Math.PI * ph[j]) / (j + 1.5); }
            o[a + i] += (float)(s * vol * Math.Pow(k, 1.5) * Math.Min(1, (dur - x) / 0.05));
        }
    }
    // kuningan: saw berlapis dengan vibrato & filter yang membuka di awal nada
    static void Brass(float[] o, double t, double dur, int midi, double vol)
    {
        int a = At(t), n = Len(dur); double f = Note(midi); var ph = new double[3]; var l = new LP(); var l2 = new LP();
        for (int i = 0; i < n && a + i < o.Length; i++)
        {
            double x = i / (double)SR, vib = 1 + 0.004 * Math.Sin(2 * Math.PI * 5.2 * x) * Math.Min(1, x / 0.3), s = 0;
            if ((i & 15) == 0) { double c = 700 + 2600 * Math.Min(1, x / 0.08) * (0.7 + 0.3 * Math.Exp(-x / 0.4)); l.Set(c, SR); l2.Set(c, SR); }
            for (int k = 0; k < 3; k++) { ph[k] += f * vib * (1 + (k - 1) * 0.005) / SR; s += ph[k] % 1 * 2 - 1; }
            double env = Math.Min(1, x / 0.03) * Math.Min(1, (dur - x) / 0.08);
            o[a + i] += (float)(Tanh(l2.Tick(l.Tick(s)) * 0.9) * vol * env);
        }
    }
    // sidechain: lapisan pad "memompa" mengikuti ketukan kick
    static void Pump(float[] dst, float[] src, double beat, double depth)
    {
        int b = Len(beat);
        for (int i = 0; i < dst.Length && i < src.Length; i++) { double x = (i % b) / (double)SR; dst[i] += (float)(src[i] * (1 - depth * Math.Exp(-x / 0.09))); }
    }

    // mastering musik pertarungan: gema, kompresor (bagian pelan terangkat, puncak dijinakkan), lalu batasi puncak
    static float[] Master(float[] o)
    {
        var r = Reverb(o, 0.16, 1.1, SR);
        Normalize(r, 1f);
        double env = 0, aA = 1 - Math.Exp(-1.0 / (0.008 * SR)), aR = 1 - Math.Exp(-1.0 / (0.25 * SR));
        for (int i = 0; i < r.Length; i++)
        {
            double x = Math.Abs(r[i]); env += (x > env ? aA : aR) * (x - env);
            double db = 20 * Math.Log10(Math.Max(1e-5, env)), over = db + 16; // ambang -16 dB, rasio 3:1
            if (over > 0) r[i] *= (float)Math.Pow(10, -over * (1 - 1 / 3.0) / 20);
        }
        Normalize(r, 0.95f);
        for (int i = 0; i < r.Length; i++) r[i] = (float)(Tanh(r[i] * 1.4) / Tanh(1.4));
        Fade(r, 0.004, 0.004);
        return r;
    }

    static int[] Triad(int root, bool minor) { return minor ? new[] { 0, 3, 7 } : new[] { 0, 4, 7 }; }

    // ---------------------------------------------------------------- TEMA BOSS: 160 BPM, D minor, 32 bar (48 dtk), loop mulus
    // intro taiko & paduan suara -> A: riff gitar gallop + senar 16-an -> B: motif D-F-E-A di kuningan & paduan suara (setengah tempo)
    // -> C: puncak, double kick, melodi oktaf tinggi -> D: taiko membangun kembali ke awal
    public static float[] BossTheme()
    {
        Seed(2100); warp = false;
        double beat = 60.0 / 160, bar = beat * 4; const int bars = 32;
        var o = new float[Len(bar * bars)]; var pad = new float[o.Length];
        int[] prog = { 38, 34, 36, 33 }; bool[] minor = { true, false, false, false }; // Dm Bb C A
        int[] motif = { 74, 77, 76, 69 };
        int[] arp = { 0, 1, 2, 1, 0, 1, 2, 3, 0, 1, 2, 1, 2, 1, 0, 3 }; // indeks ke {root, ters, kwint, oktaf}
        int[] gallop = { 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1 };
        for (int b = 0; b < bars; b++)
        {
            double s = b * bar; int ci = (b / 2) % 4, root = prog[ci]; var tri = Triad(root, minor[ci]);
            int[] notes = { tri[0], tri[1], tri[2], 12 };
            bool I = b < 4, A = b >= 4 && b < 12, B = b >= 12 && b < 20, C = b >= 20 && b < 28, D = b >= 28;
            // ---- drum
            if (I || D)
            {
                for (int q = 0; q < 4; q++) Taiko(o, At(s + q * beat), q % 2 == 0 ? 0.85 : 0.5);
                Taiko(o, At(s + 3.5 * beat), 0.6);
                if (b == 3 || b == 31) for (int k = 0; k < 8; k++) Tom(o, s + 2 * beat + k * beat / 4, 160 - k * 12, 0.45 + k * 0.05);
                if (D) { double g = beat / (b - 26); for (double t = s; t < s + bar - 0.01; t += g) Snare(o, At(t), 0.15 + 0.25 * (b - 28) / 3.0); }
            }
            if (A || C)
            {
                for (int k = 0; k < 8; k++) { if (k % 4 == 0 || C || (b % 2 == 1 && k == 7)) Kick(o, At(s + k * beat / 2), C ? 0.75 : 0.95); }
                Snare(o, At(s + beat), 0.65); Snare(o, At(s + 3 * beat), 0.7);
                for (int k = 0; k < (C ? 16 : 8); k++) Hat(o, At(s + k * beat / (C ? 4 : 2)), k % 2 == 0 ? 0.16 : 0.09, 0.04);
            }
            if (B)
            {
                Kick(o, At(s), 1.0); Taiko(o, At(s), 0.6); Snare(o, At(s + 2 * beat), 0.75); Kick(o, At(s + 2.5 * beat), 0.6);
                Taiko(o, At(s + 3 * beat), 0.5); Taiko(o, At(s + 3.5 * beat), 0.6);
                for (int k = 0; k < 8; k++) Hat(o, At(s + k * beat / 2), 0.07, 0.05);
            }
            if (b == 4 || b == 12 || b == 20 || b == 24) Crash(o, s, 0.55);
            if (b == 0 || b == 12 || b == 20) { Braam(o, s, 0.75, 2.4); Sub(o, s, 0.7, 1.6, 80, 30); }
            if (b == 11 || b == 19 || b == 27 || b == 31) Riser(o, s + bar * 0.25, s + bar, 0.45);
            // ---- gitar & bass
            if (A || C)
                for (int k = 0; k < 16; k++)
                {
                    if (gallop[k] == 0) continue; bool open = k == 0 || k == 6;
                    Chug(o, s + k * beat / 4, beat / 4 * (open ? 2 : 0.9), root + 12, open ? 0.2 : 0.16, !open);
                    Saw(o, At(s + k * beat / 4), Len(beat / 4 * 0.85), Note(root), 0.32, 700, 0.004, 0.003, 0.02);
                }
            if (B || I) for (int k = 0; k < 8; k++) Saw(o, At(s + k * beat / 2), Len(beat / 2 * 0.8), Note(root), I ? 0.22 : 0.34, 600, 0.004, 0.004, 0.04);
            // ---- senar spiccato 16-an (kecuali dua bar pertama)
            if (b >= 2)
                for (int k = 0; k < 16; k++) Spic(o, s + k * beat / 4, beat / 4 * 0.95, root + 24 + notes[arp[k]], B ? 0.07 : 0.09, C ? 0.9 : 0.7);
            // ---- pad paduan suara & kuningan berkelanjutan (dipompa kick)
            if (I || B || C) foreach (int iv in tri) { Choir(pad, At(s), Len(bar), Note(root + 24 + iv), I ? 0.07 : 0.09); Saw(pad, At(s), Len(bar), Note(root + 12 + iv), 0.05, 1300, 0.007, 0.05, 0.08); }
            // ---- motif D-F-E-A: kuningan (B), lalu oktaf tinggi + kwint (C)
            if (B && b % 2 == 0) { int m0 = motif[((b - 12) / 2) % 2 * 2], m1 = motif[((b - 12) / 2) % 2 * 2 + 1]; Brass(o, s, bar * 0.95, m0 - 12, 0.16); Brass(o, s + bar, bar * 0.95, m1 - 12, 0.16); Brass(o, s, bar * 0.95, m0 - 24, 0.12); Brass(o, s + bar, bar * 0.95, m1 - 24, 0.12); }
            if (C) for (int k = 0; k < 4; k++) { int m = motif[k]; Brass(o, s + k * beat, beat * 0.9, m, 0.09); Brass(o, s + k * beat, beat * 0.9, m - 5, 0.06); }
            if (A && b % 4 == 3) foreach (double st in new[] { 2.0, 2.5, 3.0 }) foreach (int iv in tri) Brass(o, s + st * beat, beat * 0.35, root + 24 + iv, 0.07);
        }
        Pump(o, pad, beat, 0.55);
        return Master(o);
    }

    // ---------------------------------------------------------------- TEMA BERTAHAN: 128 BPM, E minor, 32 bar = 60 dtk (pas dengan SURVIVE 60)
    // A: jam berdetak, denyut bass, senar tegang -> B: drum penuh, bass gallop, stab kuningan, Shepard naik
    // -> C: melodi kuningan heroik (helikopter dalam perjalanan) & paduan suara -> D: puncak paling rapat, sirene
    public static float[] SurviveTheme()
    {
        Seed(3100); warp = false;
        double beat = 60.0 / 128, bar = beat * 4; const int bars = 32;
        var o = new float[Len(bar * bars)]; var pad = new float[o.Length];
        int[] prog = { 40, 36, 38, 35 }; bool[] minor = { true, false, false, false }; // Em C D B
        int[] mel = { 71, 76, 78, 79, 78, 76, 74, 71, 72, 76, 79, 81, 79, 78, 76, 75 };   // B E F# G F# E D B | C E G A G F# E D#
        for (int b = 0; b < bars; b++)
        {
            double s = b * bar; int ci = b % 4, root = prog[ci]; var tri = Triad(root, minor[ci]);
            bool A = b < 8, B = b >= 8 && b < 16, C = b >= 16 && b < 24, D = b >= 24;
            // jam berdetak (8-an), makin rapat di D
            for (int k = 0; k < (D ? 16 : 8); k++) Tick(o, s + k * beat / (D ? 4 : 2), 0.06, k % 2 == 0 ? 2400 : 1800);
            // drum
            if (A) { Kick(o, At(s), 0.8); Kick(o, At(s + 2 * beat), 0.6); if (b >= 4) { Snare(o, At(s + 3 * beat), 0.35); Heart(o, s + 1.0 * beat, 0.3); } }
            else
            {
                for (int q = 0; q < 4; q++) Kick(o, At(s + q * beat), 0.9);
                Snare(o, At(s + beat), 0.6); Snare(o, At(s + 3 * beat), 0.65);
                for (int k = 0; k < 16; k++) Hat(o, At(s + k * beat / 4), k % 4 == 2 ? 0.16 : 0.07, 0.04);
                if (C) { Taiko(o, At(s), 0.55); Taiko(o, At(s + 2.5 * beat), 0.45); }
                if (D) for (int k = 0; k < 8; k++) Snare(o, At(s + k * beat / 2 + beat / 4), 0.12 + 0.02 * (b - 24));
            }
            if (b % 4 == 3 && b > 4) for (int k = 0; k < 6; k++) Tom(o, s + 2.5 * beat + k * beat / 4, 150 - k * 14, 0.4 + k * 0.05);
            if (b == 8 || b == 16 || b == 24) { Crash(o, s, 0.5); Hit(o, s, 0.6); }
            if (b == 0 || b == 16) Braam(o, s, 0.55, 2.0);
            if (b == 7 || b == 15 || b == 23 || b == 31) Riser(o, s + bar * 0.3, s + bar, 0.4);
            // bass: denyut 8-an (A), gallop 16-an (B-D)
            if (A) for (int k = 0; k < 8; k++) Saw(o, At(s + k * beat / 2), Len(beat / 2 * 0.7), Note(root), k % 2 == 0 ? 0.36 : 0.22, 520, 0.003, 0.004, 0.05);
            else for (int k = 0; k < 16; k++) if (k % 4 != 1) Saw(o, At(s + k * beat / 4), Len(beat / 4 * 0.85), Note(root + (k % 8 == 6 ? 12 : 0)), 0.34, 800, 0.004, 0.003, 0.02);
            // senar spiccato: kwint tegang di A, arpeggio di B-D
            for (int k = 0; k < 16; k++)
            {
                int n = A ? root + 24 + (k % 2 == 0 ? 0 : (k % 4 == 1 ? 1 : 7)) : root + 24 + tri[(k / 2) % 3] + (k % 8 >= 6 ? 12 : 0);
                Spic(o, s + k * beat / 4, beat / 4 * 0.9, n, A ? 0.05 + 0.005 * b : 0.08, A ? 0.5 : 0.8);
            }
            // pad paduan suara & senar panjang (dipompa)
            foreach (int iv in tri) { Saw(pad, At(s), Len(bar), Note(root + 12 + iv), A ? 0.035 : 0.05, A ? 800 : 1400, 0.007, 0.1, 0.1); if (C || D) Choir(pad, At(s), Len(bar), Note(root + 24 + iv), 0.08); }
            // stab kuningan (B, D), melodi heroik (C)
            if (B || D) foreach (double st in new[] { 0.0, 1.5, 3.0 }) foreach (int iv in tri) Brass(o, s + st * beat, beat * 0.3, root + 24 + iv, 0.06);
            if (C) for (int k = 0; k < 2; k++) { int m = mel[((b - 16) % 4) * 4 + k * 2], m2 = mel[((b - 16) % 4) * 4 + k * 2 + 1]; Brass(o, s + k * 2 * beat, beat * 1.4, m, 0.13); Brass(o, s + k * 2 * beat + 1.5 * beat, beat * 0.45, m2, 0.11); Brass(o, s + k * 2 * beat, beat * 1.4, m - 12, 0.08); }
            // sirene jauh & Shepard naik
            if (b == 2 || b == 26) { double ph = 0; int a = At(s); for (int i = 0; i < Len(bar * 2) && a + i < o.Length; i++) { double x = i / (double)SR; ph += (620 + 260 * Math.Sin(x * 2 * Math.PI * 0.5)) / SR; o[a + i] += (float)(Math.Sin(2 * Math.PI * ph) * 0.045 * Math.Sin(Math.PI * i / Len(bar * 2))); } }
        }
        Shepard(o, 12 * bar, 4 * bar, 0.08, 0.5); Shepard(o, 24 * bar, 8 * bar, 0.1, 0.6);
        Pump(o, pad, beat, 0.6);
        return Master(o);
    }
}
