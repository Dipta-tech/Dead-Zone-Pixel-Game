# DEAD ZONE - sprite panel hint kontrol (keycap 9-slice + mouse dengan overlay klik) -> Assets/DeadZone/Resources/Art
#   powershell -ExecutionPolicy Bypass -File Tools/art/make_keyhints.ps1 [-out folder]
# Pixel art murni: setiap piksel alpha 0 atau 255, tanpa anti-alias. Amber = UIKit.Amber (teks OBJEKTIF di HUD).
param([string]$out = "")
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Drawing.Imaging; using System.IO;
public static class KeyHintArt
{
    static Color Hex(int v) { return Color.FromArgb(255, (v >> 16) & 255, (v >> 8) & 255, v & 255); }
    static readonly Color Amber = Hex(0xF2B134), AmberHi = Hex(0xFFD873), AmberLo = Hex(0xC4851F), Skirt = Hex(0x8A5A16), SkirtLo = Hex(0x573709);
    static readonly Color Fill = Hex(0x0B0F16), FillHi = Hex(0x1C2533);
    static readonly Color Orange = Hex(0xE8601C), OrangeHi = Hex(0xFF9350), OrangeLo = Hex(0xA93F0E);

    // Persegi bersudut bulat: ins[i] = jumlah piksel yang dipotong di baris ke-i dari tepi atas/bawah.
    static bool[,] Shape(int W, int H, int x0, int y0, int w, int h, int[] top, int[] bot)
    {
        var m = new bool[W, H];
        for (int y = 0; y < h; y++)
        {
            int c = 0; if (y < top.Length) c = top[y]; if (h - 1 - y < bot.Length) c = Math.Max(c, bot[h - 1 - y]);
            for (int x = c; x < w - c; x++) m[x0 + x, y0 + y] = true;
        }
        return m;
    }
    static bool At(bool[,] m, int x, int y) { return x >= 0 && y >= 0 && x < m.GetLength(0) && y < m.GetLength(1) && m[x, y]; }
    // diag = langkah terakhir ikut memeriksa tetangga diagonal, supaya tebal garis di lengkungan sama dengan di sisi lurus.
    static bool[,] Erode(bool[,] m, int n, bool diag)
    {
        for (; n > 0; n--)
        {
            int W = m.GetLength(0), H = m.GetLength(1); var r = new bool[W, H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) r[x, y] = At(m, x, y) && At(m, x - 1, y) && At(m, x + 1, y) && At(m, x, y - 1) && At(m, x, y + 1)
                && (!diag || n > 1 || At(m, x - 1, y - 1) && At(m, x + 1, y - 1) && At(m, x - 1, y + 1) && At(m, x + 1, y + 1));
            m = r;
        }
        return m;
    }
    static void Paint(Bitmap b, bool[,] m, Color c) { for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if (m[x, y]) b.SetPixel(x, y, c); }
    // Garis terang di tepi atas dan gelap di tepi bawah sebuah bidang (bevel 1 px).
    static void Bevel(Bitmap b, bool[,] m, Color hi, Color lo, bool bottom)
    {
        for (int y = 0; y < b.Height; y++) for (int x = 0; x < b.Width; x++) if (m[x, y])
        {
            if (!At(m, x, y - 1)) b.SetPixel(x, y, hi); else if (bottom && !At(m, x, y + 1)) b.SetPixel(x, y, lo);
        }
    }
    static Bitmap New(int w, int h) { return new Bitmap(w, h, PixelFormat.Format32bppArgb); }
    static void Save(Bitmap b, string dir, string n) { b.Save(Path.Combine(dir, n), ImageFormat.Png); b.Dispose(); }

    // Badan tombol/mouse: sisi samping (skirt) tergeser ke bawah, lalu muka dengan outline 2 px.
    static bool[,] Body(Bitmap b, bool[,] face, bool[,] under, bool diag)
    {
        Paint(b, under, SkirtLo); Paint(b, Up(under), Skirt); Paint(b, face, Amber);
        var inner = Erode(face, 2, diag); Paint(b, inner, Fill);
        return inner;
    }
    static bool[,] Up(bool[,] m) // bidang tanpa piksel terbawahnya, supaya dasar skirt lebih gelap 1 px
    {
        int W = m.GetLength(0), H = m.GetLength(1); var r = new bool[W, H];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) r[x, y] = m[x, y] && At(m, x, y + 1);
        return r;
    }

    public static void Make(string dir)
    {
        // ---- keycap 32x32, border 9-slice 8 px: sudut + skirt seluruhnya di dalam border, bagian tengah polos
        var kr = new[] { 4, 2, 1, 1 };
        var key = New(32, 32);
        var ki = Body(key, Shape(32, 32, 0, 0, 32, 28, kr, kr), Shape(32, 32, 0, 4, 32, 28, kr, kr), false); Bevel(key, ki, FillHi, Fill, false);
        Save(key, dir, "keycap.png");

        // ---- mouse 48x72 (bentuk 44 px, simetris terhadap garis tengah x = 23|24)
        const int MW = 48, MH = 72, X0 = 2, TopY = 1, FaceH = 67, SplitY = 30;
        var mt = new[] { 14, 11, 9, 7, 6, 5, 4, 4, 3, 3, 2, 2, 1, 1, 1, 1 };
        var mb = new[] { 15, 12, 10, 8, 7, 6, 5, 4, 4, 3, 3, 2, 2, 2, 1, 1, 1, 1, 1 };
        var mouse = New(MW, MH);
        var inner = Body(mouse, Shape(MW, MH, X0, TopY, 44, FaceH, mt, mb), Shape(MW, MH, X0, TopY + 3, 44, FaceH, mt, mb), true);
        for (int y = 0; y < MH; y++) for (int x = 0; x < MW; x++) if (inner[x, y])
        {
            if ((x == 23 || x == 24) && y < SplitY || y == SplitY || y == SplitY + 1) mouse.SetPixel(x, y, Amber); // pemisah kiri/kanan + batas tombol
            else if (y == SplitY + 2) mouse.SetPixel(x, y, FillHi);
        }
        Save(mouse, dir, "mouse_body.png");

        // ---- overlay tombol: bidang di dalam outline, menyisakan celah gelap 1 px dari semua garis amber
        for (int s = 0; s < 2; s++)
        {
            var a = new bool[MW, MH];
            for (int y = 0; y < SplitY; y++) for (int x = 0; x < MW; x++) a[x, y] = inner[x, y] && (s == 0 ? x < 23 : x > 24);
            a = Erode(a, 1, true);
            var o = New(MW, MH); Paint(o, a, s == 0 ? Amber : Orange); Bevel(o, a, s == 0 ? AmberHi : OrangeHi, s == 0 ? AmberLo : OrangeLo, true);
            Save(o, dir, s == 0 ? "mouse_left.png" : "mouse_right.png");
        }
    }
}
'@
if (-not $out) { $out = (Resolve-Path (Join-Path $PSScriptRoot "..\..\Assets\DeadZone\Resources\Art")).Path }
[KeyHintArt]::Make($out)
"keycap", "mouse_body", "mouse_left", "mouse_right" | ForEach-Object { Join-Path $out "$_.png" }
