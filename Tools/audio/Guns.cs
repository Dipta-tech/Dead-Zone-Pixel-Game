// DEAD ZONE - suara tembakan generasi 2 (C# 5, dikompilasi bersama Synth.cs & Foley.cs oleh make_audio.ps1).
// Tiap tembakan dirakit berlapis seperti rekaman senjata sungguhan, masing-masing lapisan dinormalisasi lalu diberi bobot:
//   crack  : letupan supersonik (gelombang-N + noise sangat tinggi) -> ketajaman / "melengking"
//   snap   : ledakan gas di moncong, pita tengah (1-4 kHz)            -> karakter senjata
//   punch  : dentum badan (sinus menukik + noise rendah)             -> tenaga
//   sub    : getaran sangat rendah                                    -> berat (dikecilkan pada sniper)
//   mech   : baut / pegas / badan senjata berdentang
//   ring   : logam berdering tinggi (laras panjang sniper)
//   tail   : gemuruh ekor, lalu pantulan gedung dan reverb pendek
using System;

public static partial class Synth
{
    class GunSpec
    {
        public double len = 1.0;
        public double crack = 1.0, crackHp = 3500, crackDecay = 0.0035, nwave = 0.0007;
        public double snap = 0.9, snapF = 1700, snapBw = 1400, snapDecay = 0.014;
        public double punch = 1.0, punchF = 150, punchDecay = 0.045;
        public double sub = 0.4, subF = 58, subDecay = 0.09;
        public double mech = 0.35, mechSize = 1.0, mechBright = 1.0, mechAt = 0.004, bolt = 0.0, boltAt = 0.06;
        public double ring = 0.0, ringF0 = 2600, ringF1 = 8000, ringDecay = 0.12, whine = 0.0;
        public double tail = 0.6, tailDecay = 0.22, tailLp = 2400, tailHp = 110;
        public double echo = 0.55, echoLp = 2200;
        public double drive = 2.4, presence = 0.3, presF = 3000, verb = 0.14, room = 1.0;
        public double loud = 0.4; // target RMS 0,35 dtk pertama (setara suara lama supaya campuran tidak berubah)
        public int seed = 1;
    }

    static float[] Layer(int n) { return new float[n]; }
    static void AddN(float[] o, float[] l, double g) { Normalize(l, 1f); for (int i = 0; i < o.Length && i < l.Length; i++) o[i] += (float)(l[i] * g); }

    static float[] Shot(GunSpec s)
    {
        Seed(s.seed);
        int n = (int)(s.len * SR); var o = new float[n];

        // crack: gelombang-N (dorong lalu tarik tekanan udara) + desis noise di atas crackHp
        var lc = Layer(n); var h1 = new HP(); h1.Set(s.crackHp, SR); var h2 = new HP(); h2.Set(s.crackHp, SR);
        int nw = Math.Max(4, (int)(s.nwave * SR));
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR; if (t > s.crackDecay * 9) break;
            double v = h2.Tick(h1.Tick(Rn())) * Math.Exp(-t / s.crackDecay) * Math.Min(1, t / 0.00015);
            if (i < nw) v += 0.9 * (1 - 2.0 * i / nw);
            lc[i] = (float)v;
        }
        AddN(o, lc, s.crack);

        // snap: dua resonator pita tengah, sangat cepat padam
        var ls = Layer(n); var b1 = new Res(); b1.Set(s.snapF, s.snapBw, SR); var b2 = new Res(); b2.Set(s.snapF * 2.15, s.snapBw * 1.7, SR); var b3 = new Res(); b3.Set(s.snapF * 0.55, s.snapBw * 0.6, SR);
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR; if (t > s.snapDecay * 10) break; double x = Rn();
            ls[i] = (float)((b1.Tick(x) + b2.Tick(x) * 0.7 + b3.Tick(x) * 0.6) * Math.Exp(-t / s.snapDecay) * Math.Min(1, t / 0.0002));
        }
        AddN(o, ls, s.snap);

        // punch: sinus yang menukik cepat + noise low-pass, memberi "dug" di dada
        var lp = Layer(n); var pl = new LP(); pl.Set(700, SR); var pl2 = new LP(); pl2.Set(700, SR); double ph = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR; if (t > s.punchDecay * 9) break;
            ph += s.punchF * (1 + 2.2 * Math.Exp(-t / 0.005)) / SR;
            lp[i] = (float)((Math.Sin(2 * Math.PI * ph) + pl2.Tick(pl.Tick(Rn())) * 4) * Math.Exp(-t / s.punchDecay) * Math.Min(1, t / 0.0006));
        }
        AddN(o, lp, s.punch);

        // sub
        if (s.sub > 0)
        {
            var lb = Layer(n); double p2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)SR; if (t > s.subDecay * 9) break;
                p2 += s.subF * (0.6 + 1.5 * Math.Exp(-t / 0.018)) / SR;
                lb[i] = (float)(Math.Sin(2 * Math.PI * p2) * Math.Exp(-t / s.subDecay) * Math.Min(1, t / 0.002));
            }
            AddN(o, lb, s.sub);
        }

        // ekor: gemuruh pita lebar yang memudar
        var lt = Layer(n); var t1 = new LP(); t1.Set(s.tailLp, SR); var t2 = new LP(); t2.Set(s.tailLp, SR); var th = new HP(); th.Set(s.tailHp, SR);
        double am = 1, tgt = 1; int next = 0;
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)SR;
            if (i >= next) { next = i + (int)(U(0.004, 0.02) * SR); tgt = U(0.55, 1); } am += (tgt - am) * 0.004; // gemuruh tidak rata
            lt[i] = (float)(th.Tick(t2.Tick(t1.Tick(Rn()))) * am * Math.Exp(-t / s.tailDecay) * Math.Min(1, t / 0.005));
        }
        AddN(o, lt, s.tail);

        // logam: baut/badan senjata, dering laras, dengung supersonik
        if (s.mech > 0) { var lm = Layer(n); Clack(lm, s.mechAt, 1.0, s.mechSize, s.mechBright); AddN(o, lm, s.mech); }
        if (s.bolt > 0) { var lo = Layer(n); Clack(lo, s.boltAt, 1.0, s.mechSize * 0.8, s.mechBright * 1.1); Click(lo, s.boltAt + 0.012, 0.7, 1.2); AddN(o, lo, s.bolt); }
        if (s.ring > 0) { var lr = Layer(n); Ring(lr, 0.0008, 1.0, s.ringF0, s.ringF1, 18, s.ringDecay); AddN(o, lr, s.ring); }
        if (s.whine > 0)
        {   // siulan peluru menjauh: sinus tinggi menurun, diselimuti noise berpita
            var lw = Layer(n); var wr = new Res(); double pw = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)SR; if (t > 0.5) break; double f = 2600 + 5200 * Math.Exp(-t / 0.08);
                if (i % 32 == 0) wr.Set(f, 500, SR); pw += f / SR;
                lw[i] = (float)((Math.Sin(2 * Math.PI * pw) * 0.5 + wr.Tick(Rn()) * 14) * Math.Exp(-t / 0.09) * Math.Min(1, t / 0.004));
            }
            AddN(o, lw, s.whine);
        }

        // saturasi + kehadiran (frekuensi tinggi ditebalkan supaya tajam di tengah musik)
        Normalize(o, 1f); for (int i = 0; i < n; i++) o[i] = (float)(Tanh(o[i] * s.drive) / Tanh(s.drive));
        var hp = new HP(); hp.Set(s.presF, SR); for (int i = 0; i < n; i++) o[i] += (float)(hp.Tick(o[i]) * s.presence);

        // pantulan antar gedung (lebih redup & gelap tiap pantulan)
        int[] dl = { (int)(0.072 * SR), (int)(0.16 * SR), (int)(0.29 * SR), (int)(0.45 * SR) }; double[] eg = { 0.38, 0.24, 0.14, 0.07 };
        var lpE = new LP(); lpE.Set(s.echoLp, SR); var dry = new float[n]; for (int i = 0; i < n; i++) dry[i] = (float)lpE.Tick(o[i]);
        for (int k = 0; k < dl.Length; k++) for (int i = 0; i + dl[k] < n; i++) o[i + dl[k]] += (float)(dry[i] * eg[k] * s.echo);

        o = Reverb(o, s.verb, s.room, SR); Normalize(o, 1f);
        // kompresor cepat (puncak crack ditekan, badan & ekor naik) lalu limiter lembut sampai kerasnya = loud
        double env = 0; for (int i = 0; i < n; i++) { double a = Math.Abs(o[i]); env = a > env ? a : env * 0.9995; o[i] = (float)(o[i] / Math.Pow(0.12 + env, 0.4)); }
        Normalize(o, 1f);
        int w = Math.Min(n, (int)(0.35 * SR)); double gLo = 1, gHi = 30, g = 1;
        for (int it = 0; it < 30; it++)
        {
            g = (gLo + gHi) * 0.5; double k = 0.97 / Tanh(g), sum = 0;
            for (int i = 0; i < w; i++) { double v = Tanh(o[i] * g) * k; sum += v * v; }
            if (Math.Sqrt(sum / w) < s.loud) gLo = g; else gHi = g;
        }
        double kk = 0.97 / Tanh(g); for (int i = 0; i < n; i++) o[i] = (float)(Tanh(o[i] * g) * kk);
        Fade(o, 0, 0.08);
        return o;
    }

    // pistol 9 mm: crack renyah, punch pendek, slide berdentang
    public static float[] GunPistol()
    {
        return Shot(new GunSpec { len = 0.85, crack = 0.9, crackHp = 3800, snap = 0.95, snapF = 2100, snapBw = 1600, snapDecay = 0.011, punch = 1.25, punchF = 165, punchDecay = 0.036,
            sub = 0.32, subF = 70, subDecay = 0.06, mech = 0.42, mechSize = 0.7, mechBright = 1.2, bolt = 0.22, boltAt = 0.045, tail = 0.5, tailDecay = 0.17, tailLp = 2600,
            echo = 0.5, echoLp = 2400, drive = 2.6, presence = 0.35, verb = 0.13, room = 0.95, seed = 2001 });
    }
    // AKM 7.62: kasar & galak, punch tebal di 120-200 Hz, crack keras, baut besar ikut berdentang, ekor sedang
    public static float[] GunRifle()
    {
        return Shot(new GunSpec { len = 0.95, crack = 1.0, crackHp = 3200, crackDecay = 0.004, snap = 1.0, snapF = 1500, snapBw = 1300, snapDecay = 0.016, punch = 1.4, punchF = 128, punchDecay = 0.05,
            sub = 0.45, subF = 60, subDecay = 0.08, mech = 0.45, mechSize = 1.0, mechBright = 0.95, bolt = 0.28, boltAt = 0.05, tail = 0.7, tailDecay = 0.21, tailLp = 2300,
            echo = 0.6, echoLp = 2100, drive = 3.0, presence = 0.32, verb = 0.14, room = 1.0, seed = 2002 });
    }
    // SMG: ringan, cepat padam, nada lebih tinggi
    public static float[] GunSmg()
    {
        return Shot(new GunSpec { len = 0.6, crack = 0.85, crackHp = 4200, crackDecay = 0.003, snap = 1.0, snapF = 2400, snapBw = 1800, snapDecay = 0.009, punch = 1.2, punchF = 178, punchDecay = 0.03,
            sub = 0.26, subF = 75, subDecay = 0.05, mech = 0.4, mechSize = 0.75, mechBright = 1.25, bolt = 0.2, boltAt = 0.032, tail = 0.45, tailDecay = 0.12, tailLp = 2900,
            echo = 0.42, echoLp = 2600, drive = 2.6, presence = 0.38, verb = 0.11, room = 0.8, loud = 0.34, seed = 2003 });
    }
    // shotgun 12 ga: ledakan lebar & tebal, crack lebih rendah, ekor panjang
    public static float[] GunShotgun()
    {
        return Shot(new GunSpec { len = 1.5, crack = 0.8, crackHp = 2400, crackDecay = 0.005, nwave = 0.0012, snap = 0.95, snapF = 1050, snapBw = 1100, snapDecay = 0.024, punch = 1.3, punchF = 92, punchDecay = 0.09,
            sub = 0.75, subF = 50, subDecay = 0.14, mech = 0.25, mechSize = 1.2, mechBright = 0.9, tail = 1.0, tailDecay = 0.4, tailLp = 1700, tailHp = 80,
            echo = 0.75, echoLp = 1700, drive = 3.0, presence = 0.25, verb = 0.22, room = 1.3, loud = 0.47, seed = 2004 });
    }
    // sniper: crack supersonik yang menusuk, dering laras logam & siulan tinggi, bass ditekan; ekor panjang tapi terang (bukan gemuruh)
    public static float[] GunSniper()
    {
        return Shot(new GunSpec { len = 2.2, crack = 1.1, crackHp = 2800, crackDecay = 0.006, nwave = 0.0009, snap = 1.0, snapF = 3000, snapBw = 2200, snapDecay = 0.018, punch = 1.1, punchF = 120, punchDecay = 0.05,
            sub = 0.35, subF = 62, subDecay = 0.07, mech = 0.18, mechSize = 0.8, mechBright = 1.3, ring = 0.55, ringF0 = 2400, ringF1 = 9500, ringDecay = 0.2, whine = 0.35,
            tail = 0.75, tailDecay = 0.55, tailLp = 4800, tailHp = 260, echo = 0.85, echoLp = 4200, drive = 2.8, presence = 0.5, presF = 2600, verb = 0.24, room = 1.5, loud = 0.42, seed = 2005 });
    }
    // M60: berat & dalam, baut besar
    public static float[] GunM60()
    {
        return Shot(new GunSpec { len = 1.1, crack = 0.95, crackHp = 3000, crackDecay = 0.0045, snap = 0.95, snapF = 1300, snapBw = 1200, snapDecay = 0.018, punch = 1.25, punchF = 105, punchDecay = 0.06,
            sub = 0.6, subF = 55, subDecay = 0.1, mech = 0.5, mechSize = 1.3, mechBright = 0.85, bolt = 0.32, boltAt = 0.055, tail = 0.8, tailDecay = 0.26, tailLp = 2100,
            echo = 0.65, echoLp = 1900, drive = 3.0, presence = 0.28, verb = 0.16, room = 1.1, loud = 0.44, seed = 2006 });
    }
    // SCAR-L 5.56: kering, tajam, modern
    public static float[] GunScar()
    {
        return Shot(new GunSpec { len = 0.9, crack = 1.05, crackHp = 3900, crackDecay = 0.0035, snap = 1.0, snapF = 2000, snapBw = 1500, snapDecay = 0.012, punch = 1.2, punchF = 145, punchDecay = 0.04,
            sub = 0.3, subF = 64, subDecay = 0.07, mech = 0.38, mechSize = 0.9, mechBright = 1.2, bolt = 0.24, boltAt = 0.045, tail = 0.6, tailDecay = 0.18, tailLp = 2800,
            echo = 0.55, echoLp = 2500, drive = 2.8, presence = 0.4, verb = 0.13, room = 0.95, seed = 2007 });
    }
}
