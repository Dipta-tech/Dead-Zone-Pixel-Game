// DEAD ZONE - 5 senjata digambar langsung HD (224 px per unit), kanvas & titik genggam sama dengan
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
