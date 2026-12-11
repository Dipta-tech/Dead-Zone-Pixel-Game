// DEAD ZONE - synth suara prosedural (C# 5, dipakai make_audio.ps1).
// Suara (zombie, teriakan manusia) = sumber glotal + resonator formant; senjata/ledakan = noise + sinus;
// musik = sequencer sederhana (bass, drum, synth brass, string, paduan suara).
using System;
using System.Collections.Generic;
using System.IO;

public static partial class Synth
{
    public const int SR = 44100;
    static Random rng = new Random(1);
    static double Rn() { return rng.NextDouble() * 2 - 1; }
    public static void Seed(int s) { rng = new Random(s); }

    // ---------------------------------------------------------------- util
    public static void Save(string path, float[] d, int sr)
    {
        Normalize(d, 0.95f);
        using (var bw = new BinaryWriter(File.Create(path)))
        {
            int n = d.Length;
            bw.Write(new[] { 'R', 'I', 'F', 'F' }); bw.Write(36 + n * 2); bw.Write(new[] { 'W', 'A', 'V', 'E' });
            bw.Write(new[] { 'f', 'm', 't', ' ' }); bw.Write(16); bw.Write((short)1); bw.Write((short)1); bw.Write(sr); bw.Write(sr * 2); bw.Write((short)2); bw.Write((short)16);
            bw.Write(new[] { 'd', 'a', 't', 'a' }); bw.Write(n * 2);
            for (int i = 0; i < n; i++) { double v = Math.Max(-1, Math.Min(1, d[i])); bw.Write((short)(v * 32000)); }
        }
    }
    public static void Normalize(float[] d, float peak)
    {
        float m = 1e-6f; for (int i = 0; i < d.Length; i++) m = Math.Max(m, Math.Abs(d[i]));
        float k = peak / m; for (int i = 0; i < d.Length; i++) d[i] *= k;
    }
    static void Fade(float[] d, double inS, double outS)
    {
        int a = (int)(inS * SR), b = (int)(outS * SR);
        for (int i = 0; i < a && i < d.Length; i++) d[i] *= (float)(i / (double)a);
        for (int i = 0; i < b && i < d.Length; i++) d[d.Length - 1 - i] *= (float)(i / (double)b);
    }
    static double Tanh(double x) { return Math.Tanh(x); }

    // 2-pole resonator (bandpass) - state kept by caller
    class Res
    {
        double a1, a2, b0, y1, y2;
        public void Set(double f, double bw, int sr)
        {
            double r = Math.Exp(-Math.PI * bw / sr), th = 2 * Math.PI * f / sr;
            a1 = 2 * r * Math.Cos(th); a2 = -r * r; b0 = 1 - r;
        }
        public double Tick(double x) { double y = b0 * x + a1 * y1 + a2 * y2; y2 = y1; y1 = y; return y; }
    }
    class LP
    {
        double y; public double a;
        public void Set(double fc, int sr) { a = 1 - Math.Exp(-2 * Math.PI * fc / sr); }
        public double Tick(double x) { y += a * (x - y); return y; }
    }
    class HP
    {
        LP lp = new LP();
        public void Set(double fc, int sr) { lp.Set(fc, sr); }
        public double Tick(double x) { return x - lp.Tick(x); }
    }

    // reverb Schroeder sederhana
    public static float[] Reverb(float[] d, double mix, double room, int sr)
    {
        int[] combs = { 1557, 1617, 1491, 1422 }; int[] aps = { 225, 556 };
        double scale = sr / 44100.0 * room;
        var outp = new float[d.Length];
        var cb = new List<float[]>(); var ci = new int[combs.Length];
        foreach (int c in combs) cb.Add(new float[Math.Max(10, (int)(c * scale))]);
        var ab = new List<float[]>(); var ai = new int[aps.Length];
        foreach (int a in aps) ab.Add(new float[Math.Max(10, (int)(a * scale))]);
        for (int i = 0; i < d.Length; i++)
        {
            double x = d[i], s = 0;
            for (int k = 0; k < cb.Count; k++)
            {
                var b = cb[k]; double y = b[ci[k]]; b[ci[k]] = (float)(x + y * 0.82); ci[k] = (ci[k] + 1) % b.Length; s += y;
            }
            s *= 0.25;
            for (int k = 0; k < ab.Count; k++)
            {
                var b = ab[k]; double y = b[ai[k]]; double v = s + y * -0.5; b[ai[k]] = (float)v; ai[k] = (ai[k] + 1) % b.Length; s = y + v * 0.5;
            }
            outp[i] = (float)(d[i] * (1 - mix) + s * mix);
        }
        return outp;
    }
    public static float[] Pad(float[] d, double seconds)
    {
        var o = new float[d.Length + (int)(seconds * SR)]; Array.Copy(d, o, d.Length); return o;
    }
    static float[] Mix(params float[][] parts)
    {
        int n = 0; foreach (var p in parts) n = Math.Max(n, p.Length);
        var o = new float[n]; foreach (var p in parts) for (int i = 0; i < p.Length; i++) o[i] += p[i]; return o;
    }

    // ---------------------------------------------------------------- VOKAL
    // f0(t), formant F1..F3 (t), napas, distorsi, kekasaran (subharmonik/growl).
    public delegate double Curve(double t);
    public static float[] Voice(double dur, Curve f0, Curve f1, Curve f2, Curve f3, Curve amp, double breath, double drive, double rough, double jitter, int seed)
    {
        Seed(seed);
        int n = (int)(dur * SR);
        var o = new float[n];
        Res r1 = new Res(), r2 = new Res(), r3 = new Res(), r4 = new Res();
        LP tilt = new LP(); tilt.Set(2600, SR);
        HP dc = new HP(); dc.Set(60, SR);
        double ph = 0, jit = 0, sub = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n, sec = i / (double)SR;
            if (i % 64 == 0) { jit = jit * 0.6 + Rn() * jitter * 0.4; r1.Set(f1(t), 90, SR); r2.Set(f2(t), 120, SR); r3.Set(f3(t), 170, SR); r4.Set(3500, 260, SR); }
            double f = Math.Max(20, f0(t) * (1 + jit));
            ph += f / SR;
            if (ph >= 1) { ph -= 1; sub = rough > 0 && rng.NextDouble() < rough ? (rng.NextDouble() * 0.9 + 0.1) : 1; }
            // pulsa glotal: buka cepat, tutup tajam (kaya harmonik)
            double g = ph < 0.6 ? Math.Sin(Math.PI * ph / 0.6) : 0; g = g * g;
            double src = (g - 0.3) * sub;
            src = tilt.Tick(src) * 2.2 + Rn() * breath;
            double v = r1.Tick(src) * 1.0 + r2.Tick(src) * 0.7 + r3.Tick(src) * 0.45 + r4.Tick(src) * 0.2 * breath * 3;
            v *= 6;
            if (drive > 0) v = Tanh(v * (1 + drive * 6)) / Tanh(1 + drive * 6) * 1.2;
            o[i] = (float)(dc.Tick(v) * amp(t));
        }
        return o;
    }
    static Curve K(double v) { return t => v; }
    static Curve Ln(double a, double b) { return t => a + (b - a) * t; }
    static Curve Pts(params double[] p) // pasangan (t, v)
    {
        return t =>
        {
            if (t <= p[0]) return p[1];
            for (int i = 2; i < p.Length; i += 2) if (t <= p[i]) { double k = (t - p[i - 2]) / Math.Max(1e-6, p[i] - p[i - 2]); return p[i - 1] + (p[i + 1] - p[i - 1]) * k; }
            return p[p.Length - 1];
        };
    }
    static Curve Env(double att, double rel) { return t => Math.Min(1, t / Math.Max(1e-4, att)) * Math.Min(1, (1 - t) / Math.Max(1e-4, rel)); }

    // ---- zombie: erangan rendah serak, bergetar, sub-harmonik
    public static float[] Groan(int v)
    {
        double dur = 1.3 + v * 0.25, b = 68 + v * 9;
        var g = Voice(dur, t => b * (1 + 0.25 * Math.Sin(t * 3.1 + v) - 0.2 * t) * (1 + 0.06 * Math.Sin(t * 60)),
            Pts(0, 450, 0.4, 700, 1, 380), Pts(0, 800, 0.4, 1100, 1, 760), K(2350), Pts(0, 0, 0.15, 1, 0.75, 0.9, 1, 0),
            0.35, 0.5, 0.45, 0.12, 10 + v);
        // napas basah: noise berformant + growl AM
        Seed(40 + v);
        var res = new Res(); res.Set(600, 400, SR);
        for (int i = 0; i < g.Length; i++) { double t = i / (double)g.Length; g[i] += (float)(res.Tick(Rn()) * 0.6 * Math.Sin(Math.PI * t)); g[i] *= (float)(0.75 + 0.25 * Math.Sin(i * 2 * Math.PI * 31 / SR)); }
        return Reverb(Pad(g, 0.4), 0.22, 1.0, SR);
    }
    // ---- suara serak organik (bukan "8-bit"): 2 pita suara sedikit detune + desah tenggorokan
    // (noise berformant mengikuti pola nada), distorsi lembut, lalu low-pass supaya tidak melengking.
    static float[] Raspy(double dur, Curve f0, Curve f1, Curve f2, Curve amp, double noise, double drive, double rough, double lpHz, int seed)
    {
        var a = Voice(dur, f0, f1, f2, K(2500), amp, 0.55, drive, rough, 0.12, seed);
        var b = Voice(dur, t => f0(t) * 1.031, t => f1(t) * 1.06, t => f2(t) * 0.95, K(2300), amp, 0.55, drive, rough, 0.14, seed + 1);
        var c = Voice(dur, t => f0(t) * 0.5, f1, f2, K(2100), amp, 0.4, drive * 0.6, Math.Min(0.8, rough + 0.25), 0.18, seed + 2); // sub-oktaf (growl)
        Seed(seed + 3);
        int n = a.Length; var o = new float[n];
        Res r1 = new Res(), r2 = new Res(), r3 = new Res();
        var lp = new LP(); lp.Set(lpHz, SR); var lp2 = new LP(); lp2.Set(lpHz, SR);
        var hp = new HP(); hp.Set(90, SR);
        double shimmer = 1;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n;
            if (i % 64 == 0) { r1.Set(f1(t), 260, SR); r2.Set(f2(t), 380, SR); r3.Set(2900, 700, SR); shimmer = shimmer * 0.8 + (0.75 + 0.5 * rng.NextDouble()) * 0.2; }
            double nz = Rn();
            double asp = (r1.Tick(nz) * 1.0 + r2.Tick(nz) * 0.8 + r3.Tick(nz) * 0.35) * 5.0 * noise * amp(t);
            double v = (a[i] * 0.55 + b[i] * 0.45 + c[i] * 0.5) * shimmer + asp;
            v = Tanh(v * 1.4);
            o[i] = (float)hp.Tick(lp2.Tick(lp.Tick(v)));
        }
        return o;
    }
    public static float[] Snarl()
    {
        var g = Raspy(0.6, t => 95 + 55 * Math.Sin(t * Math.PI), Pts(0, 480, 0.3, 760, 1, 520), Pts(0, 1050, 1, 1250), Env(0.04, 0.45), 0.9, 0.45, 0.55, 2600, 77);
        return Reverb(Pad(g, 0.35), 0.2, 0.9, SR);
    }
    // ---- zombie mati tertembak: raungan serak pecah, turun nada, lalu berdeguk (tidak melengking)
    public static float[] DeathScream(int v)
    {
        double peak = 210 + v * 35;
        var g = Raspy(1.05 + v * 0.15, Pts(0, 110, 0.1, peak, 0.45, peak * 0.8, 1, 70), Pts(0, 560, 0.15, 800, 1, 420), Pts(0, 1100, 0.2, 1350 + v * 90, 1, 800),
            Pts(0, 0, 0.04, 1, 0.55, 0.85, 1, 0), 1.0, 0.5, 0.5, 3000, 200 + v * 7);
        Seed(300 + v);
        var lp = new LP(); lp.Set(420, SR);
        for (int i = 0; i < g.Length; i++)
        {
            double t = i / (double)g.Length;
            if (t > 0.5) g[i] *= (float)(0.55 + 0.45 * Math.Abs(Math.Sin(i * 2 * Math.PI * 11 / SR + Rn() * 0.3))); // degukan
            g[i] += (float)(lp.Tick(Rn()) * 1.2 * Math.Max(0, t - 0.4));
        }
        return Reverb(Pad(g, 0.5), 0.26, 1.15, SR);
    }
    // ---- runner: jeritan marah yang serak dan kasar (nada sedang, banyak desah)
    public static float[] Screech(int v)
    {
        var g = Raspy(0.8, t => (300 + v * 45) * (1 + 0.05 * Math.Sin(t * 70)) * (1 - 0.3 * t * t), Pts(0, 700, 0.3, 900, 1, 650), K(1600 + v * 150),
            Env(0.03, 0.5), 1.15, 0.55, 0.45, 3400, 500 + v * 5);
        return Reverb(Pad(g, 0.4), 0.24, 1.0, SR);
    }
    public static float[] TankRoar()
    {
        var a = Voice(1.6, t => 48 + 25 * Math.Sin(t * Math.PI), Pts(0, 400, 0.5, 650, 1, 400), K(900), K(2200), Env(0.1, 0.4), 0.4, 0.9, 0.6, 0.18, 600);
        var b = Voice(1.6, t => 96 + 50 * Math.Sin(t * Math.PI), K(700), K(1150), K(2500), Env(0.15, 0.4), 0.3, 0.9, 0.4, 0.15, 601);
        return Reverb(Pad(Mix(a, b), 0.5), 0.25, 1.3, SR);
    }
    // ---- merangkak: desis + derak tenggorokan (vocal fry) yang menyeramkan
    public static float[] CrawlerHiss()
    {
        Seed(700);
        double dur = 1.6; int n = (int)(dur * SR);
        var o = new float[n];
        Res r1 = new Res(), r2 = new Res(); r1.Set(2600, 900, SR); r2.Set(5200, 1500, SR);
        double next = 0;
        Res f1 = new Res(), f2 = new Res(); f1.Set(500, 120, SR); f2.Set(1400, 160, SR);
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)n, sec = i / (double)SR;
            double hiss = (r1.Tick(Rn()) + r2.Tick(Rn()) * 0.6) * Math.Sin(Math.PI * Math.Min(1, t * 2.2)) * (t < 0.45 ? 1 : 0.3);
            double click = 0;
            if (t > 0.35 && sec >= next) { next = sec + 1.0 / (18 + 14 * Math.Sin(t * 9) + rng.NextDouble() * 6); click = 1; }
            double fry = f1.Tick(click * 3) + f2.Tick(click * 2);
            o[i] = (float)(hiss * 1.4 + fry * 2.5 * Math.Sin(Math.PI * Math.Min(1, (t - 0.35) / 0.65 * 1.0 + 0.0)));
        }
        return Reverb(Pad(o, 0.5), 0.3, 1.2, SR);
    }
    public static float[] CrawlerDeath()
    {
        var g = Raspy(1.2, Pts(0, 160, 0.1, 380, 0.5, 300, 1, 90), K(800), K(1900), Pts(0, 0, 0.03, 1, 0.6, 0.6, 1, 0), 1.2, 0.5, 0.5, 3200, 710);
        return Reverb(Pad(Mix(g, CrawlerHiss()), 0.4), 0.3, 1.2, SR);
    }
    public static float[] BloaterGroan()
    {
        var g = Voice(1.5, t => 55 + 12 * Math.Sin(t * 5), Pts(0, 350, 1, 450), K(700), K(2000), Env(0.2, 0.4), 0.3, 0.6, 0.6, 0.2, 800);
        Seed(801);
        double bub = 0; var lp = new LP(); lp.Set(300, SR);
        for (int i = 0; i < g.Length; i++) { if (rng.NextDouble() < 0.0006) bub = 1; bub *= 0.9993; g[i] += (float)(Math.Sin(i * 0.05 * (1 + bub)) * bub * 0.5 + lp.Tick(Rn()) * 0.6); }
        return Reverb(Pad(g, 0.4), 0.2, 1.0, SR);
    }
    public static float[] BloaterBurst()
    {
        var boom = Explosion(5, 0.7);
        Seed(820);
        int n = boom.Length; var lp = new LP(); lp.Set(1200, SR);
        for (int i = 0; i < n; i++) { double t = i / (double)SR; double splat = lp.Tick(Rn()) * Math.Exp(-t * 6) * 2.5; if (rng.NextDouble() < 0.002 * Math.Exp(-t * 3)) splat += Rn() * 2; boom[i] = (float)(boom[i] * 0.7 + splat); }
        return boom;
    }

    // ---- manusia: teriak kesakitan saat digigit, jeritan keras saat mati
    public static float[] PlayerHurt(int v)
    {
        // "AARGH!" / "UGH!" - pria, cepat & kasar
        Curve f0 = v == 0 ? Pts(0, 150, 0.15, 260, 0.6, 210, 1, 120) : Pts(0, 140, 0.2, 230, 1, 110);
        Curve f1 = v == 0 ? Pts(0, 650, 0.5, 800, 1, 450) : Pts(0, 400, 0.5, 600, 1, 380);
        Curve f2 = v == 0 ? Pts(0, 1150, 1, 1000) : Pts(0, 900, 1, 800);
        var g = Voice(0.42 + v * 0.06, f0, f1, f2, K(2500), Pts(0, 0, 0.06, 1, 0.6, 0.8, 1, 0), 0.35, 0.55, 0.12, 0.05, 900 + v);
        return Reverb(Pad(g, 0.25), 0.15, 0.7, SR);
    }
    public static float[] PlayerDeath()
    {
        // "AAAAAAAHHHH!" panjang, pecah, vibrato, lalu tercekik
        var g = Voice(2.0, t => (t < 0.08 ? 200 + 2600 * t : 410 - 120 * t) * (1 + 0.035 * Math.Sin(t * 2.0 * 6.2 * 2 * Math.PI)),
            Pts(0, 750, 0.5, 900, 1, 600), Pts(0, 1250, 0.6, 1350, 1, 1000), K(2800), Pts(0, 0, 0.04, 1, 0.7, 0.9, 0.9, 0.4, 1, 0), 0.45, 0.65, 0.08, 0.04, 950);
        Seed(951);
        for (int i = 0; i < g.Length; i++) { double t = i / (double)g.Length; if (t > 0.7) g[i] *= (float)(0.5 + 0.5 * Math.Abs(Math.Sin(i * 2 * Math.PI * 9 / SR))); }
        return Reverb(Pad(g, 0.8), 0.28, 1.2, SR);
    }

    // ---------------------------------------------------------------- SENJATA
    static float[] Gun(double dur, double crack, double crackDecay, double hpCut, double body, double bodyF, double bodyDecay, double tail, double tailDecay, double lpTail, int seed)
    {
        Seed(seed);
        int n = (int)(dur * SR);
        var o = new float[n];
        var hp = new HP(); hp.Set(hpCut, SR);
        var lp = new LP(); lp.Set(lpTail, SR);
        var lp2 = new LP(); lp2.Set(900, SR);
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR;
            double nz = Rn();
            double c = hp.Tick(nz) * crack * Math.Exp(-t / crackDecay);
            double f = bodyF * (1 + 1.5 * Math.Exp(-t / 0.01));
            ph += f / SR;
            double b = Math.Sin(2 * Math.PI * ph) * body * Math.Exp(-t / bodyDecay) + lp2.Tick(nz) * body * 0.8 * Math.Exp(-t / bodyDecay);
            double tl = lp.Tick(nz) * tail * Math.Exp(-t / tailDecay) * Math.Min(1, t / 0.004);
            o[i] = (float)Tanh((c + b + tl) * 1.6);
        }
        return o;
    }
    // Lapisan "menggelegar": dentuman sub (sinus turun nada), punch badan, gemuruh low-pass panjang,
    // pantulan gedung (slapback), lalu saturasi agar keras & padat.
    static float[] Boom(float[] gun, double dur, double sub, double subF, double subDecay, double rumble, double rumbleDecay, double echo, double drive, int seed)
    {
        Seed(seed);
        int n = (int)(dur * SR);
        var o = new float[Math.Max(n, gun.Length)];
        var lpR = new LP(); lpR.Set(380, SR); var lpR2 = new LP(); lpR2.Set(380, SR);
        var lpP = new LP(); lpP.Set(1200, SR);
        double ph = 0;
        for (int i = 0; i < o.Length; i++)
        {
            double t = i / (double)SR;
            double g = i < gun.Length ? gun[i] : 0;
            double f = subF * (0.45 + 1.6 * Math.Exp(-t / 0.025));
            ph += f / SR;
            double sb = Math.Sin(2 * Math.PI * ph) * sub * Math.Exp(-t / subDecay) * Math.Min(1, t / 0.0015);
            double nz = Rn();
            double punch = lpP.Tick(nz) * sub * 0.9 * Math.Exp(-t / 0.018);
            double rm = lpR2.Tick(lpR.Tick(nz)) * rumble * 9 * Math.Exp(-t / rumbleDecay) * Math.Min(1, t / 0.01);
            o[i] = (float)(g + sb + punch + rm);
        }
        // pantulan antar gedung
        int[] dl = { (int)(0.085 * SR), (int)(0.19 * SR), (int)(0.33 * SR) }; double[] eg = { 0.42, 0.26, 0.14 };
        var src = (float[])o.Clone(); var lpE = new LP(); lpE.Set(1600, SR);
        var dry = new float[src.Length]; for (int i = 0; i < src.Length; i++) dry[i] = (float)lpE.Tick(src[i]);
        for (int k = 0; k < dl.Length; k++) for (int i = 0; i + dl[k] < o.Length; i++) o[i + dl[k]] += (float)(dry[i] * eg[k] * echo);
        for (int i = 0; i < o.Length; i++) o[i] = (float)(Tanh(o[i] * drive) / Tanh(drive));
        Fade(o, 0, 0.08);
        return o;
    }
    public static float[] Pistol()
    {
        var g = Gun(0.5, 1.0, 0.012, 1800, 1.0, 150, 0.05, 0.6, 0.12, 2200, 1001);
        return Reverb(Boom(g, 0.9, 1.1, 95, 0.09, 0.5, 0.22, 0.6, 2.2, 1101), 0.16, 1.0, SR);
    }
    public static float[] Rifle()
    {
        var g = Gun(0.45, 1.25, 0.009, 2200, 1.2, 115, 0.055, 0.6, 0.1, 2600, 1002);
        return Reverb(Boom(g, 0.85, 1.25, 85, 0.08, 0.55, 0.2, 0.55, 2.4, 1102), 0.15, 1.0, SR);
    }
    public static float[] Smg()
    {
        var g = Gun(0.32, 0.95, 0.006, 2400, 0.85, 170, 0.035, 0.4, 0.07, 3000, 1003);
        return Reverb(Boom(g, 0.6, 0.85, 105, 0.06, 0.35, 0.14, 0.4, 2.2, 1103), 0.12, 0.8, SR);
    }
    public static float[] Shotgun()
    {
        var a = Gun(1.0, 1.2, 0.02, 900, 1.8, 70, 0.13, 1.2, 0.26, 1300, 1004);
        return Reverb(Pad(Boom(a, 1.6, 1.9, 62, 0.16, 1.0, 0.42, 0.75, 2.6, 1104), 0.2), 0.26, 1.4, SR);
    }
    public static float[] M60() // berat & dalam, baut besar ikut berdentang
    {
        var g = Gun(0.5, 1.35, 0.011, 1700, 1.6, 88, 0.075, 0.75, 0.13, 2000, 1006);
        return Reverb(Boom(g, 1.15, 1.55, 68, 0.10, 0.65, 0.26, 0.7, 2.6, 1106), 0.17, 1.1, SR);
    }
    public static float[] Scar() // kering & tajam
    {
        var g = Gun(0.42, 1.4, 0.007, 2700, 1.1, 132, 0.045, 0.55, 0.09, 3200, 1007);
        return Reverb(Boom(g, 0.85, 1.15, 94, 0.07, 0.5, 0.18, 0.5, 2.3, 1107), 0.14, 0.95, SR);
    }
    public static float[] Sniper()
    {
        var a = Gun(0.6, 1.7, 0.006, 3000, 1.4, 90, 0.09, 0.9, 0.13, 2400, 1005);
        var b = Boom(a, 2.4, 1.7, 70, 0.14, 0.9, 0.55, 1.0, 2.5, 1105);
        return Reverb(b, 0.3, 1.6, SR);
    }

    // ---------------------------------------------------------------- LEDAKAN
    public static float[] Explosion(int seed, double size)
    {
        Seed(seed);
        double dur = 2.2 + size; int n = (int)(dur * SR);
        var o = new float[n];
        var lp = new LP(); lp.Set(320, SR);
        var lp2 = new LP(); lp2.Set(90, SR);
        var lp3 = new LP(); lp3.Set(2500, SR);
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR, nz = Rn();
            double crack = lp3.Tick(nz) * 2.5 * Math.Exp(-t / 0.02);
            double f = 28 + 70 * Math.Exp(-t / 0.18);
            ph += f / SR;
            double sub = Math.Sin(2 * Math.PI * ph) * 2.2 * Math.Exp(-t / (0.5 * size + 0.3));
            double rumble = lp.Tick(nz) * 3.0 * Math.Exp(-t / (0.7 * size + 0.4)) * Math.Min(1, t / 0.01);
            double deep = lp2.Tick(nz) * 6 * Math.Exp(-t / (1.0 * size + 0.5));
            double deb = 0;
            if (t > 0.08 && rng.NextDouble() < 0.0012 * Math.Exp(-t * 1.5)) deb = Rn() * 0.8;
            o[i] = (float)Tanh((crack + sub + rumble + deep + deb) * 1.3);
        }
        return Reverb(o, 0.3, 1.6, SR);
    }

    // ---------------------------------------------------------------- ALIEN INDUK
    public static float[] AlienRoar(int seed, double dur)
    {
        var a = Voice(dur, t => 45 + 30 * Math.Sin(t * Math.PI), Pts(0, 380, 0.5, 700, 1, 420), K(1000), K(2300), Env(0.08, 0.35), 0.4, 0.95, 0.7, 0.2, seed);
        var b = Voice(dur, t => (380 + 260 * Math.Sin(t * Math.PI)) * (1 + 0.05 * Math.Sin(t * 120)), K(900), K(2000), K(3300), Env(0.15, 0.4), 0.6, 1.0, 0.3, 0.08, seed + 1);
        var c = Voice(dur, t => 92 + 40 * Math.Sin(t * Math.PI * 1.3), K(600), K(1300), K(2600), Env(0.1, 0.4), 0.3, 0.9, 0.5, 0.15, seed + 2);
        for (int i = 0; i < b.Length; i++) b[i] *= 0.55f;
        return Reverb(Pad(Mix(a, b, c), 0.8), 0.32, 1.6, SR);
    }
    public static float[] AlienDeath()
    {
        var a = Voice(3.2, t => 300 * (1 - 0.8 * t) + 40, Pts(0, 900, 1, 400), Pts(0, 1800, 1, 900), K(2800), Pts(0, 0, 0.05, 1, 0.8, 0.7, 1, 0), 0.6, 1.0, 0.5, 0.1, 1200);
        var b = Explosion(1201, 0.6);
        for (int i = 0; i < b.Length; i++) b[i] *= 0.5f;
        return Reverb(Pad(Mix(a, b), 1.0), 0.35, 1.7, SR);
    }

    // ---------------------------------------------------------------- LAMPU JALAN RUSAK
    // dengung listrik 100 Hz yang putus-sambung + derak busur listrik
    public static float[] LampBuzz()
    {
        Seed(5100);
        double dur = 1.1; int n = (int)(dur * SR);
        var o = new float[n];
        var hp = new HP(); hp.Set(2500, SR);
        double gate = 1, nextGate = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR, T = i / (double)n;
            if (t >= nextGate) { gate = rng.NextDouble() < 0.6 ? 1 : 0.08; nextGate = t + 0.02 + rng.NextDouble() * 0.09; }
            double hum = 0;
            for (int h = 1; h <= 9; h++) hum += Math.Sin(2 * Math.PI * 100 * h * t + h) / (h * 0.8);
            hum = Tanh(hum * 1.8) * 0.55;
            double crack = rng.NextDouble() < 0.004 * gate ? Rn() * 1.5 : 0;
            double fizz = hp.Tick(Rn()) * 0.35 * gate;
            o[i] = (float)((hum * gate + fizz + crack) * Math.Sin(Math.PI * Math.Min(1, T * 8)) * Math.Min(1, (1 - T) * 6));
        }
        return Reverb(Pad(o, 0.3), 0.2, 0.9, SR);
    }
    // letupan percikan saat lampu menyala kembali
    public static float[] LampSpark()
    {
        Seed(5200);
        double dur = 0.45; int n = (int)(dur * SR);
        var o = new float[n];
        var hp = new HP(); hp.Set(1800, SR);
        double ph = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR;
            double pop = hp.Tick(Rn()) * 2.2 * Math.Exp(-t / 0.012);
            double crackle = rng.NextDouble() < 0.02 * Math.Exp(-t / 0.15) ? Rn() * 1.4 : 0;
            ph += (3000 * Math.Exp(-t / 0.05) + 400) / SR;
            double zap = Math.Sin(2 * Math.PI * ph) * 0.5 * Math.Exp(-t / 0.06);
            o[i] = (float)Tanh(pop + crackle + zap);
        }
        return Reverb(Pad(o, 0.3), 0.22, 0.9, SR);
    }

    // ---------------------------------------------------------------- MUSIK
    static double Note(int midi) { return 440.0 * Math.Pow(2, (midi - 69) / 12.0); }
    static void Kick(float[] o, int at, double vol)
    {
        double ph = 0;
        for (int i = 0; i < SR * 0.35 && at + i < o.Length; i++) { double t = i / (double)SR; ph += (45 + 110 * Math.Exp(-t / 0.03)) / SR; o[at + i] += (float)(Math.Sin(2 * Math.PI * ph) * Math.Exp(-t / 0.12) * vol); }
    }
    static void Snare(float[] o, int at, double vol)
    {
        var hp = new HP(); hp.Set(1200, SR);
        for (int i = 0; i < SR * 0.25 && at + i < o.Length; i++) { double t = i / (double)SR; o[at + i] += (float)((hp.Tick(Rn()) * 0.9 * Math.Exp(-t / 0.07) + Math.Sin(2 * Math.PI * 190 * t) * 0.6 * Math.Exp(-t / 0.04)) * vol); }
    }
    static void Hat(float[] o, int at, double vol, double len)
    {
        var hp = new HP(); hp.Set(7000, SR);
        for (int i = 0; i < SR * len && at + i < o.Length; i++) { double t = i / (double)SR; o[at + i] += (float)(hp.Tick(Rn()) * Math.Exp(-t / (len * 0.3)) * vol); }
    }
    static void Taiko(float[] o, int at, double vol)
    {
        var lp = new LP(); lp.Set(400, SR); double ph = 0;
        for (int i = 0; i < SR * 0.8 && at + i < o.Length; i++) { double t = i / (double)SR; ph += (70 + 40 * Math.Exp(-t / 0.05)) / SR; o[at + i] += (float)((Math.Sin(2 * Math.PI * ph) * 1.2 + lp.Tick(Rn()) * 1.5) * Math.Exp(-t / 0.25) * vol); }
    }
    static void Saw(float[] o, int at, int len, double f, double vol, double cutoff, double detune, double att, double rel)
    {
        var lp = new LP(); lp.Set(cutoff, SR); var lp2 = new LP(); lp2.Set(cutoff, SR);
        double p1 = rng.NextDouble(), p2 = rng.NextDouble(), p3 = rng.NextDouble();
        for (int i = 0; i < len && at + i < o.Length; i++)
        {
            double t = i / (double)SR, T = len / (double)SR;
            p1 += f / SR; p2 += f * (1 + detune) / SR; p3 += f * (1 - detune) / SR;
            double s = (p1 % 1 * 2 - 1) + (p2 % 1 * 2 - 1) + (p3 % 1 * 2 - 1);
            double env = Math.Min(1, t / att) * Math.Min(1, (T - t) / rel);
            o[at + i] += (float)(lp2.Tick(lp.Tick(s)) * vol * env / 3);
        }
    }
    static void Choir(float[] o, int at, int len, double f, double vol)
    {
        Res r1 = new Res(), r2 = new Res(); r1.Set(750, 110, SR); r2.Set(1150, 140, SR);
        double ph = 0, ph2 = 0;
        for (int i = 0; i < len && at + i < o.Length; i++)
        {
            double t = i / (double)SR, T = len / (double)SR;
            double vib = 1 + 0.006 * Math.Sin(t * 2 * Math.PI * 5);
            ph += f * vib / SR; ph2 += f * 1.004 * vib / SR;
            double g = (ph % 1 < 0.5 ? 1 : -1) * 0.5 + (ph2 % 1 * 2 - 1) * 0.5 + Rn() * 0.05;
            double env = Math.Min(1, t / 0.25) * Math.Min(1, (T - t) / 0.3);
            o[at + i] += (float)((r1.Tick(g) + r2.Tick(g) * 0.7) * vol * env * 3);
        }
    }

    // pertarungan boss: 150 BPM, D minor, 16 bar, loop mulus
    public static float[] BossMusic()
    {
        Seed(2000);
        double bpm = 150; int beat = (int)(SR * 60 / bpm), bar = beat * 4, bars = 16;
        var o = new float[bar * bars];
        int[] prog = { 50, 46, 48, 45 }; // D, Bb, C, A (bass root midi oktaf 3)
        int[] riff = { 0, 0, 12, 0, 3, 0, 12, 1 };
        for (int b = 0; b < bars; b++)
        {
            int root = prog[(b / 2) % 4];
            int s = b * bar;
            // bass 16-an
            for (int k = 0; k < 16; k++)
            {
                int m = root - 12 + riff[k % 8] * (k % 4 == 2 ? 1 : 0) + (k % 8 == 6 ? 12 : 0);
                Saw(o, s + k * beat / 4, beat / 4 - 200, Note(m), 0.55, 900 + 600 * (b % 4) / 3.0, 0.004, 0.003, 0.02);
            }
            // drum
            for (int k = 0; k < 4; k++)
            {
                Kick(o, s + k * beat, 0.9);
                if (k == 1 || k == 3) Snare(o, s + k * beat, 0.55);
                if (b % 2 == 1 && k == 3) Kick(o, s + k * beat + beat / 2, 0.7);
            }
            for (int k = 0; k < 16; k++) Hat(o, s + k * beat / 4, k % 2 == 0 ? 0.18 : 0.1, 0.05);
            if (b % 4 == 0) Taiko(o, s, 0.9);
            if (b % 4 == 3) { Taiko(o, s + beat * 2, 0.7); Taiko(o, s + beat * 3, 0.8); Taiko(o, s + beat * 3 + beat / 2, 0.9); }
            // brass power chord (stab di ketuk 1 dan "and" ketuk 2)
            int[] chord = { 0, 7, 12 };
            foreach (int st in new[] { 0, beat + beat / 2 })
                foreach (int iv in chord) Saw(o, s + st, beat, Note(root + 12 + iv), 0.22, 2400, 0.008, 0.01, 0.15);
            // paduan suara di paruh kedua
            if (b >= 8) { Choir(o, s, bar, Note(root + 12), 0.18); Choir(o, s, bar, Note(root + 19), 0.12); }
            // lead seram melengking (setiap 4 bar)
            if (b % 4 == 2) Saw(o, s, bar * 2 / 3, Note(root + 24 + 1), 0.08, 3500, 0.015, 0.2, 0.3);
        }
        return LoopSafe(o);
    }

    // menunggu helikopter: 120 BPM, tegang, detak jam, denyut bass, string tremolo naik
    public static float[] EvacMusic()
    {
        Seed(3000);
        double bpm = 120; int beat = (int)(SR * 60 / bpm), bar = beat * 4, bars = 16;
        var o = new float[bar * bars];
        int[] roots = { 40, 40, 41, 40, 43, 41, 40, 39 }; // E, E, F, E, G, F, E, Eb - kromatis gelisah
        for (int b = 0; b < bars; b++)
        {
            int s = b * bar, root = roots[b % 8];
            // detak jam (tik-tok)
            for (int k = 0; k < 4; k++)
            {
                int at = s + k * beat;
                for (int i = 0; i < 900 && at + i < o.Length; i++) o[at + i] += (float)(Math.Sin(i * 2 * Math.PI * (k % 2 == 0 ? 2400 : 1800) / SR) * Math.Exp(-i / 120.0) * 0.35);
            }
            // denyut bass seperti detak jantung (8-an)
            for (int k = 0; k < 8; k++) Saw(o, s + k * beat / 2, beat / 2 - 400, Note(root - 12), k % 2 == 0 ? 0.5 : 0.3, 500, 0.003, 0.004, 0.05);
            // drum makin rapat di paruh kedua
            Kick(o, s, 0.85); Kick(o, s + beat * 2, 0.7);
            if (b >= 4) { Snare(o, s + beat, 0.4); Snare(o, s + beat * 3, 0.45); }
            if (b >= 8) for (int k = 0; k < 8; k++) Hat(o, s + k * beat / 2, 0.14, 0.04);
            if (b >= 12) { Kick(o, s + beat, 0.7); Kick(o, s + beat * 3, 0.7); Taiko(o, s + beat * 3 + beat / 2, 0.6); }
            // string tremolo disonan (root + minor 2nd), naik oktaf perlahan
            for (int k = 0; k < 16; k++)
            {
                int at = s + k * beat / 4;
                Saw(o, at, beat / 4 - 100, Note(root + 24), 0.06 + 0.004 * b, 2000, 0.006, 0.004, 0.03);
                Saw(o, at, beat / 4 - 100, Note(root + 25 + (b >= 8 ? 12 : 0)), 0.04 + 0.003 * b, 2600, 0.006, 0.004, 0.03);
            }
            // sirine jauh tiap 4 bar
            if (b % 4 == 1)
            {
                double ph = 0;
                for (int i = 0; i < bar && s + i < o.Length; i++) { double t = i / (double)SR; ph += (600 + 250 * Math.Sin(t * 2 * Math.PI * 0.5)) / SR; o[s + i] += (float)(Math.Sin(2 * Math.PI * ph) * 0.05 * Math.Sin(Math.PI * i / bar)); }
            }
        }
        return LoopSafe(o);
    }

    static float[] LoopSafe(float[] o)
    {
        // gema ekor dibungkus ke awal agar loop mulus, lalu batasi puncak
        var r = Reverb(o, 0.18, 1.2, SR);
        Normalize(r, 0.9f);
        for (int i = 0; i < r.Length; i++) r[i] = (float)Tanh(r[i] * 1.2) / (float)Tanh(1.2);
        Fade(r, 0.005, 0.005);
        return r;
    }
}
