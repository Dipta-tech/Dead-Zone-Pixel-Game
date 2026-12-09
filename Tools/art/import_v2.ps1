# DEAD ZONE - impor aset v2 (zombie kartun, senjata pixel, pickup) ke Resources/Art/v2.
# Pemakaian (PowerShell, dari folder proyek):
#   powershell -ExecutionPolicy Bypass -File Tools/art/import_v2.ps1 -Src "<folder hasil ekstrak Asset unity.zip>"
# Folder Src harus berisi:
#   2D_Zombie_Free_Sprite/PNG/Zombie1..3/animation/*.png
#   free_guns_pixel_art/free-guns-pixel-art/*.png
#   2D_Health___Ammo_Pickups_v6_2/2D Health & Ammo Pickups v6.2/32px/*.png
# Karakter pemain (hero_*) digambar dari kode di bawah, tidak butuh file sumber.
param(
    [Parameter(Mandatory = $true)][string]$Src,
    [string]$Out = ""
)
$ErrorActionPreference = "Stop"
if (-not $Out) { $Out = Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) "..\..\Assets\DeadZone\Resources\Art\v2" }
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class DZArt
{
    // ----------------------------------------------------------- piksel mentah
    public class Px
    {
        public int W, H, Tag; public int[] D; // ARGB non-premultiplied; Tag = posisi kaki (x)
        public Px(int w, int h) { W = w; H = h; D = new int[w * h]; }
        public int A(int x, int y) { return (int)((uint)D[y * W + x] >> 24); }
        public int Get(int x, int y) { return (x < 0 || y < 0 || x >= W || y >= H) ? 0 : D[y * W + x]; }
        public void Set(int x, int y, int c) { if (x >= 0 && y >= 0 && x < W && y < H) D[y * W + x] = c; }
    }

    public static Px Load(string path)
    {
        using (var src = new Bitmap(path))
        {
            var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) { g.DrawImageUnscaled(src, 0, 0); }
            var p = FromBitmap(b); b.Dispose(); return p;
        }
    }

    public static Px FromBitmap(Bitmap b)
    {
        var p = new Px(b.Width, b.Height);
        var bd = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < b.Height; y++) Marshal.Copy(bd.Scan0 + y * bd.Stride, p.D, y * b.Width, b.Width);
        b.UnlockBits(bd);
        return p;
    }

    public static Bitmap ToBitmap(Px p)
    {
        var b = new Bitmap(p.W, p.H, PixelFormat.Format32bppArgb);
        var bd = b.LockBits(new Rectangle(0, 0, p.W, p.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        for (int y = 0; y < p.H; y++) Marshal.Copy(p.D, y * p.W, bd.Scan0 + y * bd.Stride, p.W);
        b.UnlockBits(bd);
        return b;
    }

    public static void Save(Px p, string path) { using (var b = ToBitmap(p)) b.Save(path, ImageFormat.Png); }

    public static Rectangle BBox(Px p, int minA)
    {
        int x0 = p.W, y0 = p.H, x1 = -1, y1 = -1;
        for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++)
            if (p.A(x, y) > minA) { if (x < x0) x0 = x; if (y < y0) y0 = y; if (x > x1) x1 = x; if (y > y1) y1 = y; }
        if (x1 < 0) return new Rectangle(0, 0, 1, 1);
        return new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    // Pusat horizontal kaki: rata-rata kolom berpiksel di 12% baris terbawah.
    static float FootX(Px p, Rectangle bb)
    {
        int band = Math.Max(2, bb.Height * 12 / 100);
        double sum = 0; int n = 0;
        for (int y = bb.Bottom - band; y < bb.Bottom; y++) for (int x = bb.Left; x < bb.Right; x++)
            if (p.A(x, y) > 128) { sum += x; n++; }
        return n > 0 ? (float)(sum / n) : bb.Left + bb.Width / 2f;
    }

    static Px Scale(Px src, Rectangle bb, float s)
    {
        int w = Math.Max(1, (int)Math.Round(bb.Width * s)), h = Math.Max(1, (int)Math.Round(bb.Height * s));
        using (var sb = ToBitmap(src))
        using (var pb = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
        {
            using (var g = Graphics.FromImage(pb))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(sb, new Rectangle(0, 0, w, h), bb.X, bb.Y, bb.Width, bb.Height, GraphicsUnit.Pixel, ia);
                }
            }
            using (var nb = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (var g2 = Graphics.FromImage(nb)) g2.DrawImageUnscaled(pb, 0, 0);
                return FromBitmap(nb);
            }
        }
    }

    // Alpha jadi 0/255 (tepi tajam ala pixel art), warna dikali tint, kontras sedikit dinaikkan.
    static void Crisp(Px p, float tr, float tg, float tb, float contrast)
    {
        for (int i = 0; i < p.D.Length; i++)
        {
            int c = p.D[i]; int a = (int)((uint)c >> 24);
            if (a < 110) { p.D[i] = 0; continue; }
            float r = ((c >> 16) & 255) / 255f, g = ((c >> 8) & 255) / 255f, b = (c & 255) / 255f;
            r = Cl((r - 0.5f) * contrast + 0.5f) * tr; g = Cl((g - 0.5f) * contrast + 0.5f) * tg; b = Cl((b - 0.5f) * contrast + 0.5f) * tb;
            p.D[i] = Argb(255, (int)(Cl(r) * 255), (int)(Cl(g) * 255), (int)(Cl(b) * 255));
        }
    }

    static float Cl(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    public static int Argb(int a, int r, int g, int b) { return (a << 24) | (r << 16) | (g << 8) | b; }
    public static int Hex(string h) { return Argb(255, Convert.ToInt32(h.Substring(0, 2), 16), Convert.ToInt32(h.Substring(2, 2), 16), Convert.ToInt32(h.Substring(4, 2), 16)); }

    // Garis tepi 1 piksel gelap di sekitar sprite agar terbaca di lantai gelap.
    public static void Outline(Px p, int col)
    {
        var add = new List<int>();
        for (int y = 0; y < p.H; y++) for (int x = 0; x < p.W; x++)
        {
            if (p.A(x, y) != 0) continue;
            if (((uint)p.Get(x - 1, y) >> 24) > 0 || ((uint)p.Get(x + 1, y) >> 24) > 0 || ((uint)p.Get(x, y - 1) >> 24) > 0 || ((uint)p.Get(x, y + 1) >> 24) > 0)
                add.Add(y * p.W + x);
        }
        foreach (var i in add) p.D[i] = col;
    }

    static void Blit(Px dst, Px src, int ox, int oy)
    {
        for (int y = 0; y < src.H; y++) for (int x = 0; x < src.W; x++)
        {
            int c = src.D[y * src.W + x];
            if (((uint)c >> 24) > 0) dst.Set(ox + x, oy + y, c);
        }
    }

    // ------------------------------------------------------------ zombie
    // Semua animasi satu zombie memakai skala sama (dari tinggi Walk1) dan frame persegi yang sama.
    // Kaki diletakkan di tengah bawah frame (margin 2 piksel) -> pivot (0,5 ; 2/size).
    public static int Zombie(string animDir, string outDir, string prefix, int standH, float tr, float tg, float tb, string[] anims)
    {
        var refImg = Load(System.IO.Path.Combine(animDir, "Walk1.png"));
        float s = standH / (float)BBox(refImg, 10).Height;
        var sets = new List<KeyValuePair<string, List<Px>>>();
        int size = 0;
        foreach (var spec in anims)
        {
            // spec: "outName=SrcBase:from-to"
            var eq = spec.Split('='); var rest = eq[1].Split(':'); var rng = rest[1].Split('-');
            var frames = new List<Px>();
            for (int i = int.Parse(rng[0]); i <= int.Parse(rng[1]); i++)
            {
                string f = System.IO.Path.Combine(animDir, rest[0] + i + ".png");
                if (!System.IO.File.Exists(f)) f = System.IO.Path.Combine(animDir, rest[0].Replace("Attack", "Attaxk") + i + ".png");
                var img = Load(f);
                var bb = BBox(img, 10);
                float fx = rest[0] == "Dead" ? bb.Left + bb.Width / 2f : FootX(img, bb);
                var sc = Scale(img, bb, s);
                Crisp(sc, tr, tg, tb, 1.12f);
                sc.Tag = (int)Math.Round((fx - bb.Left) * s);
                frames.Add(sc);
                size = Math.Max(size, Math.Max(2 * Math.Max(sc.Tag, sc.W - sc.Tag) + 4, sc.H + 6));
            }
            sets.Add(new KeyValuePair<string, List<Px>>(eq[0], frames));
        }
        if (size % 2 == 1) size++;
        foreach (var kv in sets)
        {
            var strip = new Px(size * kv.Value.Count, size);
            for (int i = 0; i < kv.Value.Count; i++)
            {
                var f = kv.Value[i];
                var cell = new Px(size, size);
                Blit(cell, f, size / 2 - f.Tag, size - 2 - f.H);
                Outline(cell, Hex("16121a"));
                Blit(strip, cell, i * size, 0);
            }
            Save(strip, System.IO.Path.Combine(outDir, prefix + "_" + kv.Key + ".png"));
        }
        return size;
    }

    // ----------------------------------------------------------- senjata
    // Dipotong ke bounding box (+2 piksel), ditambah sarung tangan di grip & pegangan depan.
    public static string Gun(string src, string dst, int gx, int gy, int fx, int fy, int mx, int my)
    {
        var img = Load(src);
        var bb = BBox(img, 10);
        int pad = 2;
        var o = new Px(bb.Width + pad * 2, bb.Height + pad * 2);
        for (int y = 0; y < bb.Height; y++) for (int x = 0; x < bb.Width; x++) o.Set(x + pad, y + pad, img.Get(bb.X + x, bb.Y + y));
        int ox = pad - bb.X, oy = pad - bb.Y;
        int glove = Hex("2b2722"), gloveHi = Hex("4a433a"), edge = Hex("0f0d10");
        Action<int, int> hand = (hx, hy) =>
        {
            if (hx < 0) return;
            hx += ox; hy += oy;
            for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++)
            {
                bool border = Math.Abs(x) == 2 || Math.Abs(y) == 2;
                if (Math.Abs(x) == 2 && Math.Abs(y) == 2) continue;
                o.Set(hx + x, hy + y, border ? edge : (y < 0 && x < 1 ? gloveHi : glove));
            }
        };
        hand(fx, fy);
        hand(gx, gy);
        Save(o, dst);
        // kembalikan pivot (0..1, dari kiri-bawah) dan muzzle (piksel relatif pivot, y ke atas)
        float px = (gx + ox + 0.5f) / o.W, py = 1f - (gy + oy + 0.5f) / o.H;
        return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.###},{1:0.###},{2},{3},{4},{5}", px, py, mx - gx, gy - my, o.W, o.H);
    }

    public static void Crop(string src, string dst)
    {
        var img = Load(src); var bb = BBox(img, 10);
        var o = new Px(bb.Width + 2, bb.Height + 2);
        for (int y = 0; y < bb.Height; y++) for (int x = 0; x < bb.Width; x++) o.Set(x + 1, y + 1, img.Get(bb.X + x, bb.Y + y));
        Save(o, dst);
    }

    // ------------------------------------------------------------ pemain
    static readonly string[] Upper =
    {
        "..........kkkkkk..........",
        "........kkhhhhhhkk........",
        ".......khhhhHHHHHHk.......",
        "......khhHHHHHHHHHHk......",
        "......kHHHHHHHHHHHHHk.....",
        ".....kjHHHHHHHHHHHHHk.....",
        ".....kjjHHHHHHHHHHHHHk....",
        ".....kjjjjjjjjjjjjjjjjk...",
        "......kkkkkkkkkkkkkkkkk...",
        "......kssSSkggggggggk.....",
        "......ksSSSkgGGGGGGgk.....",
        "......ksSSSSkgggggggSk....",
        "......ksSSSSSSSSSSSSSk....",
        ".......kMMMMMMMMMMMMMk....",
        ".......kMMMMMMMMMMMMk.....",
        "........kkkkMMMMMkkk......",
        "..kkkkkkkvvvkkkkkvvk......",
        ".kbBBBBkvvvvvvvvvvvvk.....",
        ".kbBBBBkVvvVVVVVVVVVVk....",
        ".kbBBBBkVVVVVVVVVVVVVk....",
        ".kbBBBBkVVPPPVVVPPPVVk....",
        ".kbbBBBkVVPpPVVVPpPVVk....",
        ".kbbBBBkVVPPPVVVPPPVwk....",
        ".kbbbBBkVVVVVVVVVVVVwk....",
        ".kbbbbBkwVVVVVVVVVVwwk....",
        "..kkkkkkwwVVVVVVVVwwk.....",
        ".......kLLLLLLLYYLLLk.....",
        ".......kLLLLLLLYYLLLk.....",
        ".......kkkkkkkkkkkkkk.....",
    };

    static Dictionary<char, int> pal;
    static Dictionary<char, int> Pal()
    {
        if (pal != null) return pal;
        pal = new Dictionary<char, int>();
        pal['k'] = Hex("141218"); pal['H'] = Hex("4f6140"); pal['h'] = Hex("6b8255"); pal['j'] = Hex("343f2a");
        pal['S'] = Hex("d9a066"); pal['s'] = Hex("a86f45"); pal['G'] = Hex("6fd0ea"); pal['g'] = Hex("23262c");
        pal['M'] = Hex("2e333b"); pal['V'] = Hex("2f3b4a"); pal['v'] = Hex("46596f"); pal['w'] = Hex("1f2833");
        pal['P'] = Hex("4a5840"); pal['p'] = Hex("62744f"); pal['B'] = Hex("56673f"); pal['b'] = Hex("3b4730");
        pal['L'] = Hex("2b2420"); pal['Y'] = Hex("c8a45a");
        pal['T'] = Hex("3f4b37"); pal['t'] = Hex("2c3527"); pal['K'] = Hex("23272c"); pal['O'] = Hex("1e1b19"); pal['o'] = Hex("0c0b0a"); pal['Q'] = Hex("37322c");
        return pal;
    }

    const int HS = 56, TopM = 3;        // frame 56x56, kaki di baris 52
    const int Ux = 15;                  // kolom kiri ASCII badan (pusat kolom 13 -> x 28)

    static void Leg(Px p, int hipX, int footX, int lift, bool back)
    {
        var P = Pal();
        int pants = back ? P['t'] : P['T'], pantsD = P['t'], knee = P['K'];
        int top = TopM + 29, bottom = TopM + 44 - lift;
        for (int r = top; r <= bottom; r++)
        {
            float t = (r - top) / (float)Math.Max(1, bottom - top);
            int cx = (int)Math.Round(hipX + (footX - hipX) * t);
            for (int x = cx - 2; x <= cx + 2; x++)
            {
                int c = x == cx + 2 ? pantsD : pants;
                if (!back && (r == top + 8 || r == top + 9) && x >= cx - 1) c = knee;
                p.Set(x, r, c);
            }
        }
        int by = bottom + 1;
        for (int r = 0; r < 5; r++)
            for (int x = footX - 2; x <= footX + 4; x++)
            {
                if (r == 0 && x > footX + 2) continue;
                int c = r == 4 ? P['o'] : (r == 1 && x <= footX ? P['Q'] : P['O']);
                if (back && r < 4) c = P['O'];
                p.Set(x, by + r, c);
            }
    }

    static Px Hero(int frontFoot, int backFoot, int frontLift, int backLift, int bob)
    {
        var P = Pal();
        var p = new Px(HS, HS);
        int hipF = 28 + 2, hipB = 28 - 2;
        Leg(p, hipB, 28 + backFoot - 1, backLift, true);
        Leg(p, hipF, 28 + frontFoot, frontLift, false);
        for (int r = 0; r < Upper.Length; r++)
            for (int c = 0; c < Upper[r].Length; c++)
            {
                char ch = Upper[r][c];
                if (ch == '.') continue;
                p.Set(Ux + c, TopM + r + bob, P[ch]);
            }
        Outline(p, P['k']);
        return p;
    }

    static void Strip(List<Px> frames, string path)
    {
        var s = new Px(HS * frames.Count, HS);
        for (int i = 0; i < frames.Count; i++) Blit(s, frames[i], i * HS, 0);
        Save(s, path);
    }

    static Px Rotate(Px src, float deg, float darken)
    {
        var o = new Px(HS, HS);
        double a = deg * Math.PI / 180.0, ca = Math.Cos(a), sa = Math.Sin(a);
        float cx = 28, cy = 30;
        var tmp = new Px(HS * 2, HS * 2);
        for (int y = 0; y < tmp.H; y++) for (int x = 0; x < tmp.W; x++)
        {
            double dx = x - HS, dy = y - HS;
            double sx = ca * dx - sa * dy + cx, sy = sa * dx + ca * dy + cy;
            int c = src.Get((int)Math.Round(sx), (int)Math.Round(sy));
            if (((uint)c >> 24) == 0) continue;
            int r = (int)(((c >> 16) & 255) * darken), g = (int)(((c >> 8) & 255) * darken), b = (int)((c & 255) * darken);
            tmp.Set(x, y, Argb(255, r, g, b));
        }
        var bb = BBox(tmp, 0);
        for (int y = 0; y < bb.Height; y++) for (int x = 0; x < bb.Width; x++)
            o.Set(HS / 2 - bb.Width / 2 + x, HS - 3 - bb.Height + y, tmp.Get(bb.X + x, bb.Y + y));
        return o;
    }

    public static void HeroSheets(string outDir)
    {
        var idle = new List<Px> { Hero(1, 0, 0, 0, 0), Hero(1, 0, 0, 0, 0), Hero(1, 0, 0, 0, 1), Hero(1, 0, 0, 0, 1) };
        Strip(idle, System.IO.Path.Combine(outDir, "hero_idle.png"));
        int[][] cyc = { new[] { 4, -4, 0, 0, 0 }, new[] { 2, -2, 0, 2, 1 }, new[] { 0, 0, 0, 2, 1 }, new[] { -4, 4, 0, 0, 0 }, new[] { -2, 2, 2, 0, 1 }, new[] { 0, 0, 2, 0, 1 } };
        var walk = new List<Px>();
        foreach (var c in cyc) walk.Add(Hero(c[0], c[1], c[2], c[3], c[4]));
        Strip(walk, System.IO.Path.Combine(outDir, "hero_walk.png"));
        var baseF = Hero(1, 0, 0, 0, 0);
        var death = new List<Px>();
        float[] ang = { 0, -12, -35, -60, -82, -90 };
        for (int i = 0; i < ang.Length; i++) death.Add(Rotate(baseF, ang[i], 1f - i * 0.06f));
        Strip(death, System.IO.Path.Combine(outDir, "hero_death.png"));
    }
}
'@ -ErrorAction Stop

New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$zom = Join-Path $Src "2D_Zombie_Free_Sprite\PNG"
$guns = Join-Path $Src "free_guns_pixel_art\free-guns-pixel-art"
$pick = Join-Path $Src "2D_Health___Ammo_Pickups_v6_2\2D Health & Ammo Pickups v6.2\32px"

# ---- zombie: nama keluaran = <prefix>_<anim>. Tinggi berdiri dalam piksel (PPU 32).
$common = @("idle=Idle:1-4", "walk=Walk:1-6", "run=Run:1-10", "windup=Attack:1-3", "attack=Attack:4-6", "hurt=Hurt:1-5", "death=Dead:1-8")
$sizes = [ordered]@{}
$sizes.zwalker = [DZArt]::Zombie("$zom\Zombie1\animation", $Out, "zwalker", 56, 1.0, 1.0, 1.0, $common)
$sizes.zrunner = [DZArt]::Zombie("$zom\Zombie3\animation", $Out, "zrunner", 52, 1.0, 0.97, 0.92, $common)
$sizes.ztank   = [DZArt]::Zombie("$zom\Zombie2\animation", $Out, "ztank", 76, 0.92, 0.82, 0.8, $common)
$sizes.zboss   = [DZArt]::Zombie("$zom\Zombie1\animation", $Out, "zboss", 118, 0.9, 0.62, 1.0, ($common + @("jump=Jump:1-7")))
$sizes.GetEnumerator() | ForEach-Object { "{0} frame {1}px" -f $_.Key, $_.Value }

# ---- pemain
[DZArt]::HeroSheets($Out)

# ---- senjata: file, grip(x,y), pegangan depan(x,y; -1 = tidak ada), moncong(x,y) dalam koordinat file sumber
$gunSpec = [ordered]@{
    gun_pistol  = @("Pistol-3", 6, 17, -1, -1, 29, 10)
    gun_shotgun = @("Shotgun-1", 18, 16, 42, 13, 63, 11)
    gun_rifle   = @("Assaut-rifle-1", 19, 18, 44, 12, 62, 10)
    gun_smg     = @("SMG-3", 23, 18, 44, 14, 55, 11)
    gun_sniper  = @("Sniper-rifle-3-scoped", 17, 21, 40, 17, 61, 15)
}
foreach ($k in $gunSpec.Keys) {
    $s = $gunSpec[$k]
    $info = [DZArt]::Gun("$guns\$($s[0]).png", "$Out\$k.png", $s[1], $s[2], $s[3], $s[4], $s[5], $s[6])
    "{0}: pivot/muzzle/size = {1}" -f $k, $info
}

# ---- item
[DZArt]::Crop("$pick\health-red 32px.png", "$Out\item_medkit.png")
[DZArt]::Crop("$pick\health-green 32px.png", "$Out\item_medkit_big.png")
[DZArt]::Crop("$pick\health-armor 32px.png", "$Out\item_armor.png")
[DZArt]::Crop("$pick\ammo-rifle 32px.png", "$Out\item_ammo.png")
[DZArt]::Crop("$pick\ammo-shotgun 32px.png", "$Out\item_ammo_shotgun.png")
[DZArt]::Crop("$pick\ammo-pistol 32px.png", "$Out\item_ammo_pistol.png")
[DZArt]::Crop("$guns\Grenade-2.png", "$Out\item_grenade.png")

# ---- .meta: sprite tunggal, filter Point, tanpa kompresi (dipotong per frame oleh Art.cs saat runtime)
$template = @'
fileFormatVersion: 2
guid: GUID
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 4096
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 1
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 32
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  spriteTessellationDetail: -1
  textureType: 8
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings:
  - serializedVersion: 4
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 4096
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    spriteCustomMetadata:
      entries: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'@
Get-ChildItem $Out -Filter *.png | ForEach-Object {
    $meta = $_.FullName + ".meta"
    $guid = $null
    if (Test-Path $meta) { $m = Select-String -Path $meta -Pattern '^guid: (\w+)'; if ($m) { $guid = $m.Matches[0].Groups[1].Value } }
    if (-not $guid) { $guid = [guid]::NewGuid().ToString("N") }
    [IO.File]::WriteAllText($meta, $template.Replace("GUID", $guid).Replace("`r`n", "`n").TrimEnd() + "`n")
}
"Selesai: " + (Get-ChildItem $Out -Filter *.png).Count + " PNG di " + $Out
