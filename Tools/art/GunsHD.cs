// DEAD ZONE - 7 senjata digambar langsung HD (224 px per unit), kanvas & titik genggam sama dengan
// sprite v2/gun_* lama (Balance.Weapons: gripPivot, muzzlePx) sehingga bidikan & moncong tetap pas.
// layer: 0 = utuh (ikon, pickup), 1 = tanpa bagian bergerak, 2 = hanya bagian bergerak
// (magasin; untuk shotgun = pompa) yang digerakkan tangan kiri di SoldierRig.cs.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

public static partial class ItemsHD
{
    static readonly Color GSteel = C(58, 62, 70), GDark = C(34, 36, 42), GPoly = C(44, 46, 50), GWood = C(138, 78, 40), GTan = C(150, 124, 84), GOlive = C(82, 96, 58);

    static void Metal(Graphics g, GraphicsPath p, Color c) { Grad(g, p, Sh(c, 1.75), Sh(c, 0.55), 90); Line(g, p, CA(150, 10, 10, 14), 1.2f); }
    static void Tube(Graphics g, float x, float y, float w, float h, Color c) { var p = RR(x, y, w, h, 1.5f); Cyl(g, p, c, 90); Line(g, p, CA(140, 8, 8, 12), 1f); }
    static void Hi(Graphics g, float x0, float y0, float x1, float y1, int a) { Seg(g, CA(a, 220, 228, 240), 1.1f, x0, y0, x1, y1); }
    static void Screw(Graphics g, float x, float y) { using (var b = new SolidBrush(C(20, 20, 24))) g.FillEllipse(b, x - 1.8f, y - 1.8f, 3.6f, 3.6f); using (var b = new SolidBrush(C(112, 118, 126))) g.FillEllipse(b, x - 1.2f, y - 1.4f, 2f, 2f); }
    static void Guard(Graphics g, float x, float y, float w, float h)
    {
        using (var pen = new Pen(C(30, 32, 38), 3f)) { pen.LineJoin = LineJoin.Round; g.DrawPath(pen, Curve(x, y, x + 1, y + h * 0.7f, x + w * 0.3f, y + h, x + w * 0.75f, y + h, x + w, y + h * 0.5f, x + w, y)); }
        Seg(g, C(96, 100, 108), 2f, x + w * 0.42f, y, x + w * 0.5f, y + h * 0.62f);
    }
    static void Grain(Graphics g, GraphicsPath p, Color c, int seed)
    {
        var st = g.Save(); g.SetClip(p, CombineMode.Intersect); var r = p.GetBounds(); var rnd = new Random(seed);
        for (int i = 0; i < 9; i++) { float y = r.Y + (float)rnd.NextDouble() * r.Height; Seg(g, CA(70, (int)(c.R * 0.45), (int)(c.G * 0.4), (int)(c.B * 0.4)), 0.9f, r.X, y, r.Right, y + (float)(rnd.NextDouble() * 6 - 3)); }
        g.Restore(st);
    }
    static void WoodPart(Graphics g, GraphicsPath p, Color c, int seed) { Grad(g, p, Sh(c, 1.5), Sh(c, 0.55), 90); Grain(g, p, c, seed); Line(g, p, CA(170, 24, 14, 10), 1.2f); }
    static void Rail(Graphics g, float x, float y, float w) { for (float i = x; i < x + w - 2; i += 5) { using (var b = new SolidBrush(C(30, 32, 36))) g.FillRectangle(b, i, y, 3, 3); using (var b = new SolidBrush(C(92, 96, 104))) g.FillRectangle(b, i, y, 3, 1); } }
    static void GripPart(Graphics g, GraphicsPath p, Color c)
    {
        Grad(g, p, Sh(c, 1.6), Sh(c, 0.6), 0); var st = g.Save(); g.SetClip(p, CombineMode.Intersect); var r = p.GetBounds();
        for (float y = r.Y + 8; y < r.Bottom - 4; y += 4) for (float x = r.X + 2; x < r.Right; x += 4) using (var b = new SolidBrush(CA(95, 0, 0, 0))) g.FillEllipse(b, x + (((int)(y / 4)) % 2) * 2, y, 1.8f, 1.8f);
        g.Restore(st); Line(g, p, CA(170, 10, 10, 12), 1.2f);
    }

    // Senter taktis di bawah laras: penjepit rel, tabung bergerigi, kepala corong, lensa. (x, y) = ujung kiri atas,
    // w = panjang total. Titik tengah lensa = (x + w, y + 5.5): lihat Balance.Weapons.lampPx.
    static void TacLight(Graphics g, float x, float y, float w)
    {
        Metal(g, Poly(x + 5, y - 4, x + w * 0.5f, y - 4, x + w * 0.5f, y + 3, x + 5, y + 3), GDark);                 // penjepit
        Tube(g, x, y + 2f, w * 0.72f, 7.5f, C(52, 55, 62));                                                          // tabung baterai
        for (float i = x + 5; i < x + w * 0.55f; i += 3.2f) Seg(g, CA(190, 12, 12, 15), 1.1f, i, y + 3, i, y + 9);   // gerigi
        Metal(g, RR(x - 2, y + 3, 4, 5.5f, 1), C(150, 46, 30));                                                      // tombol
        Metal(g, Poly(x + w * 0.62f, y + 2, x + w * 0.76f, y, x + w, y, x + w, y + 11, x + w * 0.76f, y + 11, x + w * 0.62f, y + 9), C(66, 70, 78)); // kepala
        Seg(g, C(168, 176, 188), 1.4f, x + w * 0.78f, y + 1.5f, x + w - 1.5f, y + 1.5f);
        using (var b = new SolidBrush(C(24, 25, 28))) g.FillEllipse(b, x + w - 3.2f, y, 5.6f, 11);                   // bibir lensa
        using (var b = new SolidBrush(C(255, 244, 206))) g.FillEllipse(b, x + w - 2f, y + 1.4f, 3.8f, 8.2f);         // lensa
    }

    public static Cv Gun(string id, int layer)
    {
        bool body = layer != 2, part = layer != 1;
        if (id == "pistol") return Draw(128, 88, true, 0.05, 201, g =>
        {
            if (part) { var m = Poly(10, 70, 33, 70, 31, 84, 6, 84); Metal(g, m, GSteel); Hi(g, 9, 80, 30, 80, 70); }
            if (!body) return;
            GripPart(g, Poly(16, 33, 46, 33, 41, 56, 35, 80, 7, 80, 12, 54), GPoly);
            Guard(g, 44, 36, 24, 17);
            Metal(g, Poly(16, 28, 110, 28, 110, 36, 72, 38, 68, 40, 18, 40), GDark);                // rangka
            Metal(g, Poly(12, 14, 16, 11, 112, 11, 115, 14, 115, 30, 12, 30), GSteel);             // slide
            Hi(g, 16, 13.5f, 111, 13.5f, 150);
            for (float x = 18; x < 36; x += 4) Seg(g, C(22, 24, 28), 1.8f, x + 2, 15, x, 28);       // alur
            using (var b = new SolidBrush(C(18, 19, 22))) g.FillRectangle(b, 58, 14, 22, 7);          // lubang selongsong
            Seg(g, C(176, 140, 70), 2f, 61, 18, 76, 18);
            Tube(g, 112, 18, 8, 8, C(40, 42, 48));
            Metal(g, Poly(14, 7, 22, 7, 22, 12, 14, 12), GDark); Metal(g, Poly(102, 6, 107, 6, 109, 12, 101, 12), GDark);
            using (var b = new SolidBrush(C(120, 240, 130))) g.FillEllipse(b, 103, 7, 2.6f, 2.6f);
            TacLight(g, 78, 39, 32);
            Screw(g, 50, 34); Screw(g, 28, 46);
        });
        if (id == "rifle") return Draw(264, 96, true, 0.05, 202, g =>
        {
            if (part)
            {
                var m = Curve(112, 38, 137, 38, 141, 54, 153, 80, 148, 88, 132, 92, 126, 84, 114, 58); Metal(g, m, C(52, 50, 48));
                var st = g.Save(); g.SetClip(m, CombineMode.Intersect);
                for (int i = 0; i < 5; i++) Seg(g, CA(150, 16, 16, 18), 1.6f, 110 + i * 4, 52 + i * 8, 152 + i * 2, 46 + i * 8);
                Seg(g, CA(90, 210, 214, 220), 1.6f, 133, 42, 148, 80); g.Restore(st);
            }
            if (!body) return;
            WoodPart(g, Poly(60, 24, 62, 43, 46, 47, 18, 66, 9, 64, 6, 33, 10, 30), GWood, 5);       // popor
            Metal(g, Poly(5, 32, 11, 30, 14, 65, 8, 66), GDark);
            GripPart(g, Poly(72, 42, 95, 42, 90, 58, 85, 78, 65, 78, 70, 58), C(60, 42, 32));
            Guard(g, 94, 44, 20, 15);
            Metal(g, Poly(58, 24, 66, 17, 146, 17, 146, 44, 58, 44), GSteel);                        // receiver
            Hi(g, 66, 19.5f, 144, 19.5f, 130); Seg(g, C(24, 25, 30), 1.4f, 60, 31, 145, 31);
            using (var b = new SolidBrush(C(16, 17, 20))) g.FillRectangle(b, 102, 21, 30, 7); Seg(g, C(150, 156, 166), 2.4f, 104, 24, 118, 24);
            Seg(g, C(150, 156, 166), 3f, 126, 24, 134, 21); Seg(g, C(20, 20, 24), 2.4f, 76, 36, 98, 36); Screw(g, 66, 38); Screw(g, 138, 38);
            Tube(g, 146, 14, 62, 7, GSteel);                                                           // tabung gas
            Tube(g, 200, 22, 46, 7, GSteel);                                                           // laras
            WoodPart(g, Poly(146, 20, 200, 20, 206, 24, 204, 38, 146, 41), GWood, 9);
            for (float x = 154; x < 196; x += 12) using (var b = new SolidBrush(C(40, 22, 16))) g.FillRectangle(b, x, 24, 7, 3.2f);
            Metal(g, Poly(220, 9, 226, 9, 230, 24, 217, 24), GDark);                                  // pisir depan
            Metal(g, RR(238, 19, 20, 13, 2), GDark); for (float x = 242; x < 255; x += 5) Seg(g, C(14, 14, 16), 2f, x, 21, x, 30);
            TacLight(g, 170, 41, 42);
            Rail(g, 76, 14, 60);                                                                     // red dot
            Metal(g, Poly(88, 15, 92, 11, 116, 11, 120, 15), GDark); Metal(g, RR(86, 3, 36, 10, 3), GPoly);
            using (var b = new SolidBrush(C(190, 40, 36))) g.FillEllipse(b, 117, 4.5f, 4, 7); Hi(g, 90, 5, 112, 5, 120);
        });
        if (id == "shotgun") return Draw(264, 72, true, 0.05, 203, g =>
        {
            if (body)
            {
                WoodPart(g, Poly(84, 14, 84, 34, 92, 46, 80, 52, 66, 44, 50, 42, 12, 54, 6, 50, 5, 24, 10, 20, 56, 20, 72, 12), C(126, 66, 34), 6);
                Metal(g, Poly(4, 22, 10, 20, 13, 54, 7, 53), GDark);
                Guard(g, 92, 34, 22, 15);
                Tube(g, 136, 10, 122, 9, GSteel);                                                      // laras
                Tube(g, 136, 22, 92, 8, C(46, 48, 54));                                               // tabung peluru
                Metal(g, Poly(80, 12, 90, 8, 140, 8, 140, 35, 84, 35), GSteel);
                Hi(g, 90, 10.5f, 138, 10.5f, 140); using (var b = new SolidBrush(C(16, 17, 20))) g.FillRectangle(b, 106, 14, 26, 7);
                for (int i = 0; i < 5; i++) { Metal(g, RR(88 + i * 9, 23, 7, 10, 1.5f), C(178, 40, 30)); using (var b = new SolidBrush(C(214, 172, 80))) g.FillRectangle(b, 88 + i * 9, 30, 7, 3); }
                Metal(g, RR(222, 8, 7, 24, 2), GDark); Metal(g, Poly(248, 5, 253, 5, 255, 11, 246, 11), GDark);
                using (var b = new SolidBrush(C(255, 120, 50))) g.FillEllipse(b, 249, 5.5f, 3, 3); Rail(g, 92, 5, 44);
                TacLight(g, 212, 33, 40);
            }
            if (part)
            {
                var p = Poly(154, 20, 204, 20, 208, 24, 206, 36, 156, 37, 151, 32); WoodPart(g, p, C(126, 66, 34), 12);
                for (float x = 160; x < 202; x += 5) Seg(g, CA(170, 30, 14, 8), 1.6f, x, 23, x, 35);
            }
        });
        if (id == "smg") return Draw(204, 104, true, 0.05, 204, g =>
        {
            if (part)
            {
                var m = Poly(104, 44, 127, 44, 131, 70, 139, 97, 117, 100, 109, 72); Metal(g, m, C(50, 52, 58));
                for (int i = 0; i < 4; i++) Seg(g, CA(150, 14, 14, 18), 1.5f, 110 + i * 2, 58 + i * 10, 129 + i * 2, 56 + i * 10);
                Hi(g, 123, 48, 133, 92, 80);
            }
            if (!body) return;
            Tube(g, 12, 27, 44, 5, GSteel); Tube(g, 12, 40, 44, 5, GSteel); Metal(g, RR(5, 22, 10, 34, 3), GPoly);   // popor lipat
            GripPart(g, Poly(58, 46, 84, 46, 79, 62, 75, 84, 51, 84, 56, 62), GPoly);
            Guard(g, 83, 48, 20, 15);
            Metal(g, Poly(50, 26, 58, 21, 132, 21, 132, 48, 50, 48), C(54, 58, 64)); Hi(g, 58, 23.5f, 130, 23.5f, 130);
            using (var b = new SolidBrush(C(16, 17, 20))) g.FillRectangle(b, 92, 26, 26, 7); Seg(g, C(150, 156, 166), 2.2f, 94, 29, 106, 29);
            using (var b = new SolidBrush(C(214, 54, 44))) g.FillEllipse(b, 62, 36, 4, 4); Seg(g, C(20, 20, 24), 2.2f, 68, 38, 84, 38); Screw(g, 124, 42);
            Tube(g, 166, 30, 24, 8, GSteel);
            Metal(g, Poly(130, 23, 172, 25, 174, 40, 168, 49, 130, 49), GPoly);
            for (float x = 136; x < 166; x += 9) using (var b = new SolidBrush(C(14, 15, 18))) g.FillEllipse(b, x, 29, 6, 4.5f);
            Metal(g, RR(184, 28, 16, 12, 2), GDark); Metal(g, Poly(160, 13, 165, 13, 168, 25, 157, 25), GDark);
            TacLight(g, 144, 52, 38);
            Rail(g, 62, 18, 62); Metal(g, RR(76, 6, 32, 12, 3), GPoly); using (var b = new SolidBrush(C(80, 210, 120))) g.FillEllipse(b, 103, 8, 4, 8); Hi(g, 80, 8, 99, 8, 120);
        });
        if (id == "m60") return Draw(308, 120, true, 0.05, 206, g =>                                  // senapan mesin sabuk peluru
        {
            if (part)
            {
                // sabuk peluru kuningan keluar dari kotak, masuk ke sisi receiver
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f, bx = 120 + 30 * (float)Math.Sin(t * 1.5f), by = 72 - t * 34;
                    var st = g.Save(); g.TranslateTransform(bx, by); g.RotateTransform(-8 + t * 14);
                    Metal(g, RR(0, 0, 18, 4.6f, 1.4f), C(206, 158, 62)); Metal(g, Poly(18, 0.4f, 26, 2.2f, 18, 4.4f), C(176, 96, 50)); using (var b = new SolidBrush(C(34, 34, 38))) g.FillRectangle(b, 5, 0, 3.4f, 4.8f);
                    g.Restore(st);
                }
                var box = Poly(116, 66, 166, 66, 168, 70, 166, 108, 162, 111, 119, 111, 115, 107, 113, 70); Metal(g, box, GOlive); // kotak amunisi
                var sv = g.Save(); g.SetClip(box, CombineMode.Intersect);
                Seg(g, CA(150, 30, 36, 20), 2f, 112, 78, 170, 78); Seg(g, CA(130, 190, 206, 150), 1.4f, 114, 68.5f, 166, 68.5f); Seg(g, CA(120, 24, 28, 16), 2f, 128, 78, 128, 112); Seg(g, CA(120, 24, 28, 16), 2f, 152, 78, 152, 112);
                using (var b = new SolidBrush(CA(210, 216, 196, 96))) { g.FillRectangle(b, 133, 88, 15, 2.4f); g.FillRectangle(b, 133, 93, 11, 2.4f); } g.Restore(sv);
                Metal(g, RR(136, 63, 10, 7, 2), GDark);
            }
            if (!body) return;
            Metal(g, Poly(8, 33, 30, 29, 72, 31, 72, 54, 44, 58, 26, 72, 12, 72, 7, 66), GPoly);               // popor polimer
            Hi(g, 14, 33.5f, 68, 33.5f, 110); Metal(g, Poly(4, 31, 11, 30, 14, 73, 7, 73), GDark); for (int i = 0; i < 3; i++) Seg(g, CA(150, 18, 18, 22), 2f, 30 + i * 11, 37, 25 + i * 11, 55 - i * 2);
            GripPart(g, Poly(86, 54, 110, 54, 106, 70, 102, 92, 79, 92, 84, 70), GPoly);
            Guard(g, 109, 56, 22, 16);
            Tube(g, 176, 46, 88, 7, C(50, 53, 60));                                                            // tabung gas
            Tube(g, 170, 31, 118, 9, GSteel);                                                                  // laras berat
            Metal(g, Poly(166, 29, 218, 31, 222, 36, 220, 50, 214, 55, 166, 56), GPoly);                       // pelindung laras berongga
            for (float x = 172; x < 212; x += 9) { using (var b = new SolidBrush(C(14, 15, 18))) g.FillEllipse(b, x, 34, 6, 7); Seg(g, CA(120, 120, 126, 136), 1f, x + 1, 34.5f, x + 5, 34.5f); }
            for (float x = 174; x < 214; x += 5) Seg(g, CA(170, 16, 16, 20), 1.5f, x, 46, x, 54);
            Metal(g, Poly(70, 30, 78, 26, 168, 26, 168, 57, 70, 57), GSteel); Hi(g, 78, 39.5f, 166, 39.5f, 80); Seg(g, C(22, 23, 28), 1.4f, 72, 41, 167, 41);
            Metal(g, Poly(86, 17, 92, 14, 152, 14, 158, 18, 160, 28, 84, 28), C(50, 54, 61)); Hi(g, 92, 16.5f, 152, 16.5f, 150); // tutup pengisi
            for (float x = 98; x < 150; x += 13) { using (var b = new SolidBrush(C(26, 28, 33))) g.FillRectangle(b, x, 20, 8, 4); }
            using (var b = new SolidBrush(C(15, 16, 19))) g.FillRectangle(b, 122, 31, 36, 8); Seg(g, C(206, 158, 62), 3f, 126, 35, 152, 35); Seg(g, C(120, 70, 36), 1f, 126, 37, 152, 37);
            Seg(g, C(160, 166, 176), 3.2f, 92, 46, 108, 46); Metal(g, RR(105, 42, 6, 8, 2), GDark);              // tuas kokang
            Screw(g, 78, 50); Screw(g, 160, 50); Screw(g, 78, 33); Screw(g, 146, 47);
            Seg(g, C(34, 36, 42), 4f, 168, 24, 176, 11); Seg(g, C(34, 36, 42), 4f, 198, 24, 196, 11); Metal(g, RR(172, 6, 30, 7, 3), GPoly); Hi(g, 176, 8, 198, 8, 110); Metal(g, RR(166, 22, 36, 8, 2), GDark); // gagang jinjing
            Metal(g, Poly(258, 14, 264, 14, 268, 32, 253, 32), GDark); Seg(g, C(160, 166, 176), 1.4f, 261, 13, 261, 18);   // pisir depan
            Metal(g, RR(272, 28, 28, 15, 3), GDark); for (float x = 277; x < 296; x += 5) Seg(g, C(12, 12, 14), 2.2f, x, 30, x, 41);
            Tube(g, 226, 55, 58, 4, C(62, 64, 70)); Tube(g, 228, 60.5f, 56, 4, C(62, 64, 70)); Metal(g, RR(222, 42, 11, 23, 2), GDark); Metal(g, RR(280, 54, 8, 11, 2), GPoly); // bipod terlipat
            TacLight(g, 184, 59, 40);
        });
        if (id == "scar") return Draw(276, 116, true, 0.05, 207, g =>                                  // senapan serbu modern warna gurun
        {
            Color tan = C(134, 114, 88), tan2 = C(112, 94, 72); g.TranslateTransform(0, 8);
            if (part)
            {
                var m = Curve(113, 46, 138, 46, 141, 62, 148, 90, 146, 95, 124, 99, 121, 92, 116, 66); Metal(g, m, C(62, 64, 68));
                var st = g.Save(); g.SetClip(m, CombineMode.Intersect); for (int i = 0; i < 4; i++) Seg(g, CA(150, 16, 16, 20), 1.6f, 122 + i * 5, 56, 130 + i * 5, 90); Seg(g, CA(90, 214, 220, 228), 1.4f, 136, 50, 144, 88); g.Restore(st);
                Metal(g, Poly(121, 92, 148, 88, 150, 94, 124, 100), GDark);
            }
            if (!body) return;
            Metal(g, Poly(8, 28, 16, 24, 60, 26, 66, 30, 66, 47, 52, 50, 40, 62, 34, 70, 12, 70, 7, 64), tan);    // popor lipat "sepatu"
            Metal(g, Poly(18, 21, 52, 21, 55, 27, 15, 27), tan2); Metal(g, Poly(4, 26, 11, 25, 14, 71, 7, 71), GDark);
            Seg(g, CA(150, 60, 44, 26), 2f, 20, 40, 56, 40); Seg(g, CA(120, 60, 44, 26), 1.6f, 20, 54, 38, 54); Hi(g, 16, 27, 60, 29, 130); Screw(g, 60, 38);
            GripPart(g, Poly(78, 50, 101, 50, 97, 65, 93, 86, 71, 86, 76, 66), GPoly);
            Guard(g, 100, 52, 18, 14);
            Tube(g, 204, 28, 46, 7, GSteel); Tube(g, 200, 20, 22, 5, GSteel);                                     // laras & pengatur gas
            Metal(g, Poly(70, 40, 146, 40, 146, 50, 138, 54, 110, 54, 106, 51, 70, 52), tan2);                    // receiver bawah
            Metal(g, Poly(62, 22, 70, 18, 200, 18, 208, 22, 208, 38, 204, 43, 62, 43), tan);                      // receiver atas monolitik
            Hi(g, 70, 20.5f, 202, 20.5f, 160); Seg(g, CA(150, 70, 52, 32), 1.4f, 64, 33, 207, 33);
            using (var b = new SolidBrush(C(18, 18, 21))) g.FillRectangle(b, 112, 24, 30, 7); Seg(g, C(160, 166, 176), 2.6f, 114, 27.5f, 130, 27.5f); Seg(g, C(40, 40, 46), 4f, 146, 27, 153, 25); // jendela selongsong & tuas kokang
            for (float x = 158; x < 202; x += 9) { using (var b = new SolidBrush(C(40, 32, 22))) g.FillEllipse(b, x, 23, 6, 5); }
            Rail(g, 156, 43, 46); Screw(g, 68, 38); Screw(g, 150, 38); Screw(g, 200, 38); Screw(g, 74, 46); Screw(g, 140, 46);
            Seg(g, C(30, 30, 34), 2.6f, 96, 46, 106, 46); using (var b = new SolidBrush(C(200, 44, 36))) g.FillEllipse(b, 90, 44, 3, 3);
            Rail(g, 70, 15, 134);
            Metal(g, RR(242, 25, 20, 13, 2), GDark); for (float x = 246; x < 259; x += 5) Seg(g, C(12, 12, 14), 2f, x, 27, x, 36);
            Metal(g, Poly(192, 6, 198, 6, 201, 16, 189, 16), GDark);                                               // pisir depan lipat
            Metal(g, Poly(88, 15, 94, 11, 128, 11, 132, 15), GDark); Tube(g, 90, 1.5f, 34, 11, GPoly); Tube(g, 122, 0.5f, 13, 13, C(40, 42, 48)); Metal(g, RR(102, 0, 9, 4, 1), GDark); // teropong pendek
            using (var b = new SolidBrush(C(230, 120, 40))) g.FillEllipse(b, 131, 2, 4, 10); using (var b = new SolidBrush(C(226, 60, 40))) g.FillRectangle(b, 96, 3, 22, 1.8f);
            TacLight(g, 168, 48, 40);
        });
        return Draw(256, 80, true, 0.05, 205, g =>                                                    // sniper
        {
            if (part) { var m = Poly(104, 50, 130, 50, 128, 68, 106, 68); Metal(g, m, GDark); Hi(g, 107, 64, 127, 64, 70); }
            if (!body) return;
            GripPart(g, Poly(58, 46, 82, 46, 79, 62, 76, 77, 53, 77, 56, 62), GPoly);
            Guard(g, 82, 50, 20, 13);
            WoodPart(g, Poly(80, 34, 80, 50, 56, 52, 40, 54, 30, 66, 9, 68, 6, 64, 5, 36, 10, 32, 54, 32, 62, 34), GOlive, 15);
            Metal(g, RR(26, 27, 30, 8, 3), GPoly); Metal(g, Poly(4, 34, 10, 32, 13, 68, 7, 69), GDark);
            Tube(g, 160, 35, 84, 7, GSteel);
            WoodPart(g, Poly(76, 38, 176, 38, 184, 42, 180, 50, 148, 54, 78, 54), GOlive, 17);
            Metal(g, Poly(74, 31, 156, 31, 160, 35, 160, 42, 74, 42), GSteel); Hi(g, 76, 33, 156, 33, 140);
            using (var b = new SolidBrush(C(16, 17, 20))) g.FillRectangle(b, 104, 33, 26, 5); Seg(g, C(168, 174, 184), 3.4f, 92, 38, 84, 47); Screw(g, 84, 48);
            Metal(g, RR(232, 32, 18, 13, 2), GDark); for (float x = 236; x < 248; x += 5) Seg(g, C(12, 12, 14), 2f, x, 34, x, 43);
            Metal(g, RR(98, 19, 7, 14, 1), GDark); Metal(g, RR(134, 19, 7, 14, 1), GDark);               // teropong
            Tube(g, 86, 9, 70, 11, C(40, 42, 48)); Tube(g, 78, 6, 16, 17, C(40, 42, 48)); Tube(g, 150, 4, 20, 20, C(40, 42, 48)); Metal(g, RR(112, 3, 11, 8, 2), GDark);
            using (var b = new SolidBrush(C(96, 170, 226))) g.FillEllipse(b, 166, 6, 5, 16); Hi(g, 90, 11, 148, 11, 110);
            Tube(g, 176, 46, 46, 4, C(60, 62, 68)); Tube(g, 178, 51, 44, 4, C(60, 62, 68)); Metal(g, RR(170, 42, 10, 14, 2), GDark); // bipod terlipat
            TacLight(g, 196, 24, 38);                                                                  // di atas laras (bawahnya bipod)
            for (int i = 0; i < 3; i++) Seg(g, CA(110, 40, 48, 26), 5f, 20 + i * 12, 38, 14 + i * 12, 60);
        });
    }
}
