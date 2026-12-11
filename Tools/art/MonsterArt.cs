// DEAD ZONE - generator piksel monster: Alien Induk (boss), zombie merangkak berambut panjang,
// zombie gendut yang meledak, dan tank militer rusak. Dipakai oleh make_monsters.ps1 (C# 5, System.Drawing).
using System;
using System.Collections.Generic;

public static class Monster
{
    static Random rng = new Random(7);
    static double Rn() { return rng.NextDouble(); }

    // ------------------------------------------------------------------ ALIEN INDUK
    // Tampak 3/4 depan, 128x128, dasar badan di bawah. pulse 0..1 (urat menyala), mouth 0..1 (mulut terbuka),
    // lean -1..1 (condong ke belakang/depan), squash 0..1 (roboh saat mati), dim 0..1 (mata/cahaya padam).
    public static Cv Alien(double pulse, double mouth, double lean, double squash, double dim)
    {
        rng = new Random(4242);
        var c = new Cv(128, 128);
        double sq = 1 - squash * 0.55;
        int baseY = 122;
        // bayangan kontak
        c.Ell(64, baseY - 2, 44, 7, Cv.C(0, 0, 0, 90));
        // --- kantung perut (tempat tentakel menempel)
        double aCx = 64, aCy = baseY - 18 * sq, aRx = 42 + squash * 8, aRy = 18 * sq;
        ShadeBlob(c, aCx, aCy, aRx, aRy, Cv.C(78, 30, 112), 0.0, lean, 0);
        // --- kepala/torso kubah besar
        double hCx = 64 + lean * 10, hCy = baseY - 62 * sq, hRx = 40 + squash * 6, hRy = 42 * sq;
        ShadeBlob(c, hCx, hCy, hRx, hRy, Cv.C(126, 52, 178), 0.0, lean, 1);
        // leher (sambungan) -> isi celah
        for (int y = (int)(hCy + hRy * 0.5); y < (int)aCy; y++)
        {
            double t = (y - (hCy + hRy * 0.5)) / Math.Max(1, aCy - (hCy + hRy * 0.5));
            double cx = hCx + (aCx - hCx) * t, half = 28 + 8 * t;
            for (int x = (int)(cx - half); x <= (int)(cx + half); x++)
                if (Cv.A(c.Get(x, y)) < 200) c.Set(x, y, Cv.Mul(Cv.C(96, 38, 138), 0.9 - 0.25 * Math.Abs(x - cx) / half));
        }
        // --- pelat kitin gelap di atas kubah
        for (int k = 0; k < 5; k++)
        {
            double px = hCx - 26 + k * 13, py = hCy - hRy * 0.62 + Math.Abs(k - 2) * 6;
            c.Ell(px, py, 9, 6 * sq, Cv.C(52, 18, 74));
            c.Ell(px - 1, py - 2, 7, 3 * sq, Cv.C(92, 40, 128));
            c.Line(px - 6, py - 4, px + 4, py - 5, Cv.C(170, 110, 220));
        }
        // --- urat bercahaya (berdenyut)
        uint vein = Cv.Mix(Cv.C(150, 60, 190), Cv.C(255, 120, 255), pulse * (1 - dim));
        for (int v = 0; v < 9; v++)
        {
            double x = hCx + (Rn() - 0.5) * hRx * 1.4, y = hCy + (Rn() - 0.3) * hRy * 1.2, a = Rn() * 6.28;
            for (int s = 0; s < 26; s++)
            {
                a += (Rn() - 0.5) * 0.9; x += Math.Cos(a) * 1.2; y += Math.Sin(a) * 1.0;
                if (Cv.A(c.Get((int)x, (int)y)) > 200) { c.Set((int)x, (int)y, vein); if (s % 3 == 0) c.Set((int)x + 1, (int)y, Cv.WithA(vein, 160)); }
            }
        }
        // --- bintik bioluminesen
        for (int k = 0; k < 16; k++)
        {
            double x = hCx + (Rn() - 0.5) * hRx * 1.6, y = hCy + (Rn() - 0.1) * hRy * 1.4;
            if (Cv.A(c.Get((int)x, (int)y)) < 200) continue;
            uint dc = k % 2 == 0 ? Cv.C(90, 240, 255) : Cv.C(255, 110, 220);
            dc = Cv.Mix(Cv.Mul(dc, 0.5), dc, (0.4 + 0.6 * pulse) * (1 - dim));
            c.Set((int)x, (int)y, dc); c.Set((int)x + 1, (int)y, Cv.WithA(dc, 120));
        }
        // --- wajah: mulut lebar + mandibula + gigi
        double mCx = hCx + lean * 4, mCy = hCy + hRy * 0.55, mRx = 22, mRy = (4 + mouth * 13) * sq;
        // mandibula kiri/kanan (kait kitin), terbuka saat mengaum
        for (int side = -1; side <= 1; side += 2)
        {
            double ox = mCx + side * (mRx + 2 + mouth * 6), oy = mCy - 2;
            for (int s = 0; s < 16; s++)
            {
                double t = s / 15.0;
                double x = ox + side * (Math.Sin(t * 2.4) * (8 + mouth * 4)) - side * t * t * 10, y = oy + t * (16 + mouth * 6) * sq;
                c.Disc(x, y, 3.2 - t * 2.2, Cv.C(34, 12, 44));
                c.Set((int)(x - side), (int)y - 1, Cv.C(120, 70, 150));
            }
        }
        c.Ell(mCx, mCy, mRx + 2, mRy + 2, Cv.C(40, 10, 40));
        c.Ell(mCx, mCy, mRx, mRy, Cv.C(70, 8, 30));
        c.Ell(mCx, mCy + mRy * 0.3, mRx * 0.7, mRy * 0.55, Cv.C(120, 20, 50)); // lidah/kerongkongan
        if (mouth > 0.4) c.Ell(mCx, mCy + 1, mRx * 0.35, mRy * 0.35, Cv.C(20, 0, 10));
        for (int k = -5; k <= 5; k++)
        {
            double tx = mCx + k * (mRx / 5.5);
            int tl = (int)(3 + (5 - Math.Abs(k)) * 0.6 + mouth * 2);
            for (int j = 0; j < tl; j++) { int w = Math.Max(0, (tl - j) / 2); for (int q = -w; q <= w; q++) { c.Set((int)tx + q, (int)(mCy - mRy) + j, Cv.C(236, 228, 196)); c.Set((int)tx + q, (int)(mCy + mRy) - j, Cv.C(214, 206, 170)); } }
        }
        // lendir hijau menetes
        for (int k = 0; k < 4; k++)
        {
            double dx = mCx + (Rn() - 0.5) * mRx * 1.4; int len = 4 + (int)(Rn() * 10 * (0.5 + mouth));
            for (int j = 0; j < len; j++) c.Set((int)dx, (int)(mCy + mRy) + j, Cv.C(140, 255, 90, 230 - j * 12));
            c.Disc(dx, mCy + mRy + len, 1.3, Cv.C(160, 255, 110, 200));
        }
        // --- 5 mata menyala (2 besar, 3 kecil) di atas mulut
        double eyeY = hCy + hRy * 0.12;
        double[][] eyes = { new double[] { -15, 0, 6.5 }, new double[] { 15, 0, 6.5 }, new double[] { 0, -8, 4.5 }, new double[] { -27, -9, 3.5 }, new double[] { 27, -9, 3.5 } };
        uint eyeOn = Cv.C(210, 255, 80), eyeOff = Cv.C(70, 80, 40);
        foreach (var e in eyes)
        {
            double ex = hCx + e[0] + lean * 3, ey = eyeY + e[1] * sq, r = e[2];
            c.Ell(ex, ey, r + 1.5, (r + 1.5) * sq, Cv.C(30, 8, 40));
            uint ec = Cv.Mix(eyeOn, eyeOff, dim);
            c.Ell(ex, ey, r, r * sq * 0.85, ec);
            c.Ell(ex - r * 0.25, ey - r * 0.3 * sq, r * 0.45, r * 0.3 * sq, Cv.Mix(Cv.C(250, 255, 200), eyeOff, dim));
            c.Rect((int)(ex - 0.5), (int)(ey - r * 0.7 * sq), 1, Math.Max(1, (int)(r * 1.4 * sq)), Cv.C(20, 10, 0)); // pupil celah
        }
        // --- duri di sepanjang punggung kubah
        for (int k = 0; k < 7; k++)
        {
            double a = Math.PI * (1.15 + k * 0.12);
            double sx = hCx + Math.Cos(a) * hRx * 0.98, sy = hCy + Math.Sin(a) * hRy * 0.98;
            double nx = Math.Cos(a), ny = Math.Sin(a);
            for (int j = 0; j < 7; j++) c.Disc(sx + nx * j, sy + ny * j, 2.4 - j * 0.32, Cv.C(60, 22, 80));
        }
        c.Outline(Cv.C(14, 4, 20, 230));
        return c;
    }

    // blob berbayang (cahaya dari kiri atas), sedikit tekstur bintil
    static void ShadeBlob(Cv c, double cx, double cy, double rx, double ry, uint col, double tex, double lean, int seed)
    {
        for (int y = (int)(cy - ry - 1); y <= (int)(cy + ry + 1); y++)
            for (int x = (int)(cx - rx - 2); x <= (int)(cx + rx + 2); x++)
            {
                double yy = (y + 0.5 - cy) / ry;
                double sx = cx + lean * 6 * (-yy); // bagian atas ikut condong
                double xx = (x + 0.5 - sx) / rx;
                double d = xx * xx + yy * yy;
                if (d > 1) continue;
                double nz = Math.Sqrt(1 - d);
                double l = 0.35 + 0.75 * Math.Max(0, -xx * 0.45 - yy * 0.55 + nz * 0.7);
                double n = N.F(x * 1.7, y * 1.7, 256, 50 + seed) - 0.5;
                uint p = Cv.Mul(col, Math.Min(1.35, l + n * 0.18));
                if (d > 0.86) p = Cv.Mul(p, 0.75);
                c.Set(x, y, p);
                if (nz > 0.86 && xx < -0.1 && yy < -0.2 && ((x + y) % 3 == 0)) c.Set(x, y, Cv.Add(p, 40)); // kilau basah
            }
    }

    public static List<Cv> AlienSeq(string kind)
    {
        var L = new List<Cv>();
        switch (kind)
        {
            case "idle": for (int i = 0; i < 4; i++) L.Add(Alien(0.5 + 0.5 * Math.Sin(i * Math.PI / 2), 0.08 + 0.06 * Math.Sin(i * Math.PI / 2), 0, 0, 0)); break;
            case "roar": L.Add(Alien(0.8, 0.5, -0.4, 0, 0)); L.Add(Alien(1, 1, -0.6, 0, 0)); L.Add(Alien(1, 0.9, -0.5, 0, 0)); break;
            case "wind": L.Add(Alien(0.6, 0.2, -0.3, 0, 0)); L.Add(Alien(0.8, 0.35, -0.6, 0, 0)); L.Add(Alien(1, 0.5, -0.9, 0, 0)); break;
            case "attack": L.Add(Alien(1, 1, 0.8, 0, 0)); L.Add(Alien(0.9, 0.8, 1, 0, 0)); L.Add(Alien(0.6, 0.4, 0.4, 0, 0)); break;
            case "jump": L.Add(Alien(0.6, 0.3, -0.3, 0.05, 0)); L.Add(Alien(0.8, 0.5, -0.5, 0.12, 0)); L.Add(Alien(1, 0.7, -0.7, 0.18, 0));
                L.Add(Alien(1, 1, 0.3, 0.3, 0)); L.Add(Alien(1, 1, 0.2, 0.2, 0)); L.Add(Alien(0.8, 0.7, 0.1, 0.1, 0)); L.Add(Alien(0.6, 0.4, 0, 0.04, 0)); break;
            case "run": for (int i = 0; i < 4; i++) L.Add(Alien(0.7 + 0.3 * Math.Sin(i * 1.6), 0.5, 0.7 + 0.15 * Math.Sin(i * Math.PI / 2), 0, 0)); break;
            case "death": for (int i = 0; i < 6; i++) { double t = i / 5.0; L.Add(Alien(1 - t, 1 - t * 0.7, -0.4 * (1 - t), t, t)); } break;
        }
        return L;
    }

    // segmen tentakel (dipakai berantai, mengecil ke ujung) - 24x24
    public static Cv TentacleSeg()
    {
        var c = new Cv(24, 24);
        for (int y = 0; y < 24; y++) for (int x = 0; x < 24; x++)
            {
                double dx = (x + 0.5 - 12) / 11, dy = (y + 0.5 - 12) / 11, d = dx * dx + dy * dy;
                if (d > 1) continue;
                double nz = Math.Sqrt(1 - d), l = 0.4 + 0.8 * Math.Max(0, -dx * 0.4 - dy * 0.6 + nz * 0.7);
                uint p = Cv.Mul(Cv.C(118, 46, 168), Math.Min(1.3, l));
                if (dy > 0.35) p = Cv.Mix(p, Cv.C(206, 150, 210), 0.35); // sisi bawah pucat
                c.Set(x, y, p);
            }
        // mangkuk penghisap
        foreach (int sx in new[] { 8, 15 }) { c.Disc(sx, 17, 2.2, Cv.C(230, 180, 225)); c.Disc(sx, 17, 1.0, Cv.C(120, 50, 120)); }
        c.Line(6, 6, 12, 4, Cv.C(200, 130, 240));
        c.Outline(Cv.C(20, 6, 28, 220));
        return c;
    }

    // ------------------------------------------------------------------ TANK MILITER RUSAK
    // Tampak atas, moncong ke kanan, 104x60. burnt = hangus terbakar.
    public static Cv MilTank(bool burnt, int seed)
    {
        rng = new Random(seed);
        var c = new Cv(104, 60);
        uint hull = burnt ? Cv.C(48, 44, 38) : Cv.C(86, 96, 58), hullD = Cv.Mul(hull, 0.7), hullL = Cv.Add(hull, 22);
        uint tread = Cv.C(26, 26, 26), treadL = Cv.C(52, 52, 50);
        c.RRect(6, 9, 86, 46, 6, Cv.C(0, 0, 0, 110)); // bayangan
        // rantai kiri/kanan
        foreach (int ty in new[] { 4, 44 })
        {
            c.RRect(4, ty, 88, 12, 4, tread);
            for (int x = 6; x < 90; x += 4) c.Rect(x, ty + 1, 2, 10, treadL);
            if (burnt && Rn() < 0.7) c.Rect(60 + (int)(Rn() * 20), ty, 10, 12, Cv.C(0, 0, 0, 0)); // rantai putus
        }
        // lambung
        c.RRect(8, 14, 82, 32, 4, hullD);
        c.RRect(9, 14, 80, 29, 4, hull);
        c.Rect(10, 15, 78, 2, hullL);
        // kisi mesin di belakang
        for (int y = 18; y < 40; y += 3) c.Rect(12, y, 16, 1, hullD);
        // kotak & jerigen
        c.Rect(32, 16, 8, 5, hullD); c.Rect(72, 38, 9, 5, hullD);
        // menara (sedikit berputar miring - rusak)
        double tAng = (Rn() - 0.5) * 0.9;
        double tx = 56, ty2 = 30;
        c.Ell(tx, ty2 + 2, 15, 13, Cv.C(0, 0, 0, 90));
        c.Ell(tx, ty2, 15, 13, hullD); c.Ell(tx - 1, ty2 - 1, 13, 11, hull); c.Ell(tx - 4, ty2 - 4, 6, 4, hullL);
        // laras panjang
        double ca = Math.Cos(tAng), sa = Math.Sin(tAng);
        for (int s = 10; s < 48; s++) { double x = tx + ca * s, y = ty2 + sa * s; c.Disc(x, y, s > 44 ? 2.6 : 1.8, burnt ? Cv.C(30, 28, 26) : Cv.C(58, 66, 40)); }
        // palka terbuka
        c.Disc(tx - 5, ty2 + 3, 3.5, Cv.C(20, 20, 18)); c.Ell(tx - 10, ty2 + 6, 3.5, 2, hullL);
        // bintang pudar
        if (!burnt) { c.Disc(30, 30, 4, Cv.C(200, 200, 180, 120)); c.Disc(30, 30, 2, hull); }
        // bekas hangus, karat, lubang tembakan
        int scorch = burnt ? 30 : 10;
        for (int k = 0; k < scorch; k++)
        {
            int x = (int)(10 + Rn() * 80), y = (int)(14 + Rn() * 30);
            if (Cv.A(c.Get(x, y)) < 200) continue;
            c.Disc(x, y, 1 + Rn() * (burnt ? 5 : 3), burnt ? Cv.C(14, 12, 10, 200) : Cv.C(40, 34, 26, 150));
        }
        for (int k = 0; k < 4; k++) { int x = (int)(14 + Rn() * 70), y = (int)(16 + Rn() * 26); c.Disc(x, y, 1.6, Cv.C(10, 8, 6)); c.Set(x - 1, y - 1, Cv.C(150, 90, 50)); }
        if (burnt) for (int k = 0; k < 12; k++) { int x = (int)(10 + Rn() * 80), y = (int)(14 + Rn() * 30); c.Set(x, y, Cv.C(160, 80, 30)); }
        c.Outline(Cv.C(8, 8, 8, 220));
        return c;
    }

    // percikan isi perut hijau (decal ledakan zombie gendut) 48x48
    public static Cv Gore()
    {
        rng = new Random(5);
        var c = new Cv(48, 48);
        for (int k = 0; k < 40; k++)
        {
            double a = Rn() * 6.28, d = Rn() * 20, r = 1 + Rn() * (d < 8 ? 6 : 3);
            c.Disc(24 + Math.Cos(a) * d, 24 + Math.Sin(a) * d, r, k % 3 == 0 ? Cv.C(110, 20, 16, 220) : Cv.C(120, 150, 40, 210));
        }
        for (int k = 0; k < 6; k++) c.Disc(24 + (Rn() - 0.5) * 30, 24 + (Rn() - 0.5) * 30, 1.5, Cv.C(200, 220, 120));
        return c;
    }
}
