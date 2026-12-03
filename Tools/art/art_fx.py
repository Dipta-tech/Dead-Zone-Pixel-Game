"""Efek visual, decal, telegraph, ikon dan elemen UI, serta font pixel 5x7."""
import math
from art_lib import *


def muzzle(size, frames, spread):
    out = []
    for f in range(frames):
        C = Canvas(size)
        cy = size / 2
        L = size * (0.9 - f * 0.25)
        for k, ang in enumerate(spread):
            a = math.radians(ang)
            C.line(1, cy, 1 + math.cos(a) * L, cy + math.sin(a) * L, AMB, w=3 if f == 0 else 2)
            C.line(1, cy, 1 + math.cos(a) * L * 0.6, cy + math.sin(a) * L * 0.6, MUZ, w=1)
        C.disc(3, cy, 3 - f, WHITE if f == 0 else MUZ)
        out.append(C)
    return out


def explosion():
    out = []
    g = rng(5)
    blobs = [(g.uniform(0, 6.28), g.uniform(0.2, 0.9)) for _ in range(9)]
    for f in range(8):
        C = Canvas(48)
        t = f / 7
        r = 6 + 16 * min(1, t * 1.8)
        if f < 6:
            for a, d in blobs:
                x, y = 24 + math.cos(a) * d * r * 0.8, 24 + math.sin(a) * d * r * 0.8
                rr = r * (0.55 - t * 0.25)
                cols = (AMB_D, AMB, MUZ) if f < 2 else ((BLOOD_F, AMB_D, AMB) if f < 4 else (WALL_D, WALL, FLOOR_D))
                C.circle(x, y, max(1.5, rr), cols, hi=0.2, sh=-0.2)
            if f < 3:
                C.disc(24, 24, r * 0.45, WHITE if f == 0 else MUZ)
        else:
            for a, d in blobs:
                x, y = 24 + math.cos(a) * d * r, 24 + math.sin(a) * d * r
                C.disc(x, y, 3.5 - (f - 6) * 1.2, WALL if f == 6 else FLOOR_D)
        # serpihan
        for k in range(10):
            a = k * 0.628 + f * 0.1
            d = r * (1.0 + t * 0.4)
            if f < 7:
                C.put(24 + math.cos(a) * d, 24 + math.sin(a) * d, AMB if f < 4 else FLOOR)
        out.append(C)
    return out


def blood_hit():
    out = []
    g = rng(9)
    drops = [(g.uniform(-0.9, 0.9), g.uniform(3, 7)) for _ in range(9)]
    for f in range(4):
        C = Canvas(16)
        for a, d in drops:
            dd = d * (0.4 + f * 0.25)
            x, y = 4 + math.cos(a) * dd, 8 + math.sin(a) * dd
            C.disc(x, y, max(0.6, 1.6 - f * 0.35), BLOOD_F if f < 2 else BLOOD)
        if f == 0:
            C.disc(4, 8, 2, RED)
        out.append(C)
    return out


def blood_decals(size, n, seed):
    out = []
    for i in range(n):
        g = rng(seed + i)
        C = Canvas(size)
        c = size / 2
        C.ellipse(c, c, size * g.uniform(0.18, 0.28), size * g.uniform(0.14, 0.24), (BLOOD_DRY, BLOOD, BLOOD), hi=2, sh=-0.5)
        for _ in range(int(size * 0.6)):
            a = g.uniform(0, 6.28); d = g.uniform(0.2, 0.46) * size
            C.disc(c + math.cos(a) * d, c + math.sin(a) * d, g.uniform(0.5, size / 12), BLOOD if g.random() < 0.7 else BLOOD_DRY)
        for _ in range(int(size / 4)):
            C.put(c + g.uniform(-size / 6, size / 6), c + g.uniform(-size / 6, size / 6), BLOOD_F)
        out.append(C)
    return out


def scorch():
    out = []
    for i in range(2):
        g = rng(70 + i)
        C = Canvas(32)
        C.ellipse(16, 16, 11, 10, (VOID, WALL_D, WALL_D), hi=2, sh=-0.3)
        for _ in range(18):
            a = g.uniform(0, 6.28); d = g.uniform(8, 15)
            C.line(16, 16, 16 + math.cos(a) * d, 16 + math.sin(a) * d, WALL_D)
        C.disc(16, 16, 4, VOID)
        out.append(C)
    return out


def shells():
    out = []
    for col, hi in ((AMB_D, AMB), (BLOOD_F, RED), (AMB_D, MUZ)):
        C = Canvas(8)
        C.rect(2, 3, 5, 4, col); C.put(2, 3, hi); C.put(5, 3, METAL if col != BLOOD_F else AMB)
        out.append(C)
    return out


def dust():
    out = []
    for f in range(4):
        C = Canvas(8)
        for k in range(5):
            a = k * 1.25
            d = 1 + f * 0.9
            C.put(4 + math.cos(a) * d, 4 + math.sin(a) * d, METAL if f < 2 else FLOOR)
        out.append(C)
    return out


def emerge():
    out = []
    for f in range(5):
        C = Canvas(32)
        C.rect(9, 9, 22, 22, METAL)
        C.rect(10, 10, 21, 21, VOID)
        lid = max(0, 3 - f)
        for k in range(10, 22, 2):
            if (k - 10) // 2 < lid * 2:
                C.line(10, k, 21, k, WALL)
        if f >= 1:
            for side in (-1, 1):
                C.line(16 + side * 3, 16, 16 + side * (3 + f), 16 - f * 2, WK, w=2)
                C.put(16 + side * (3 + f), 15 - f * 2, WK_H)
        if f >= 3:
            C.circle(16, 17 - f, 3.2, (WK_S, WK, WK_H))
        for k in range(f * 2):
            a = k * 0.9
            C.put(16 + math.cos(a) * 12, 16 + math.sin(a) * 12, FLOOR)
        C.outline(VOID)
        out.append(C)
    return out


def telegraphs():
    """Bentuk putih (ditint merah di kode): [sektor100, sektor120, lingkaran, persegi, cincin]."""
    out = []
    for deg in (100, 120):
        C = Canvas(64)
        for y in range(64):
            for x in range(64):
                dx, dy = x + 0.5 - 32, y + 0.5 - 32
                r = math.hypot(dx, dy)
                ang = abs(math.degrees(math.atan2(dy, dx)))
                if r <= 31.5 and ang <= deg / 2:
                    edge = r > 29.5 or ang > deg / 2 - 2.5
                    C.put(x, y, (255, 255, 255, 255 if edge else 150))
        out.append(C)
    C = Canvas(64)
    for y in range(64):
        for x in range(64):
            r = math.hypot(x + 0.5 - 32, y + 0.5 - 32)
            if r <= 31.5:
                C.put(x, y, (255, 255, 255, 255 if r > 29.5 else 150))
    out.append(C)
    C = Canvas(64)
    C.rect(0, 0, 63, 63, (255, 255, 255, 150))
    C.rect(0, 0, 63, 1, WHITE); C.rect(0, 62, 63, 63, WHITE); C.rect(0, 0, 1, 63, WHITE); C.rect(62, 0, 63, 63, WHITE)
    out.append(C)
    C = Canvas(64)
    for y in range(64):
        for x in range(64):
            r = math.hypot(x + 0.5 - 32, y + 0.5 - 32)
            if 29.5 < r <= 31.5:
                C.put(x, y, WHITE)
    out.append(C)
    return out


def glow():
    C = Canvas(32)
    for y in range(32):
        for x in range(32):
            r = math.hypot(x + 0.5 - 16, y + 0.5 - 16) / 16
            if r < 1:
                C.put(x, y, (255, 255, 255, int(255 * (1 - r) ** 2)))
    return C


def grenade():
    out = []
    for blink in (False, True):
        C = Canvas(8)
        C.circle(4, 4, 2.6, (WK_S, WK, WK_H))
        C.put(4, 1, RED if blink else METAL); C.put(5, 1, METAL)
        C.outline(VOID)
        out.append(C)
    return out


def pixel():
    C = Canvas(4)
    C.rect(0, 0, 3, 3, WHITE)
    return C


# ------------------------------------------------------------------------ UI
def crosshair():
    out = []
    for gap in (2, 4):
        C = Canvas(16)
        for d in range(gap, gap + 4):
            for (dx, dy) in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                C.put(8 + dx * d - (1 if dx > 0 else 0) * 0, 8 + dy * d, WHITE)
        C.put(8, 8, RED)
        C.outline((0x0D, 0x0F, 0x14, 255))
        out.append(C)
    return out


def arrow():
    C = Canvas(8)
    for y in range(8):
        for x in range(8):
            if x >= 1 and abs(y - 3.5) <= (7 - x) * 0.55:
                C.put(x, y, AMB)
    C.outline(VOID)
    return C


def panel(border_col, fill):
    C = Canvas(16)
    C.rect(0, 0, 15, 15, fill)
    C.rect(0, 0, 15, 0, border_col); C.rect(0, 15, 15, 15, border_col)
    C.rect(0, 0, 0, 15, border_col); C.rect(15, 0, 15, 15, border_col)
    for (x, y) in ((1, 1), (14, 1), (1, 14), (14, 14)):
        C.put(x, y, border_col)
    return C


def weapon_icons():
    out = []
    for kind in ("pistol", "shotgun", "rifle"):
        C = Canvas(32)
        y = 16
        if kind == "pistol":
            C.rect(9, y - 3, 22, y - 1, METAL); C.line(9, y - 3, 22, y - 3, HILITE)
            C.rect(10, y - 1, 13, y + 5, WALL); C.rect(14, y, 15, y + 1, WALL)
        elif kind == "shotgun":
            C.rect(2, y - 1, 9, y + 2, AMB_D); C.line(2, y - 1, 9, y - 1, AMB)
            C.rect(9, y - 2, 29, y, WALL_D); C.line(9, y - 2, 29, y - 2, METAL)
            C.rect(14, y + 1, 22, y + 2, AMB_D)
        else:
            C.rect(2, y - 2, 8, y + 1, WALL); C.rect(8, y - 2, 30, y - 1, WALL_D); C.line(8, y - 2, 30, y - 2, METAL)
            C.rect(14, y, 16, y + 5, WALL_D); C.rect(20, y - 4, 23, y - 3, FLOOR)
        C.outline(VOID)
        out.append(C)
    return out


def logo():
    from PIL import Image, ImageDraw
    txt = ["DEAD", "ZONE"]
    W, H = 168, 64
    C = Canvas(W, H)
    x = 2
    # huruf besar 5x7 diskalakan x4 dari font yang sama
    gl = GLYPHS
    for row, word in enumerate(txt):
        x = 4 if row == 0 else 20
        for ch in word:
            rows = gl[ch]
            for gy, line in enumerate(rows):
                for gx, p in enumerate(line):
                    if p == '#':
                        for sy in range(3):
                            for sx in range(4):
                                col = RED if row == 0 else WHITE
                                if sy == 0:
                                    col = (RED if row == 0 else WHITE)
                                if gy >= 5:
                                    col = BLOOD_F if row == 0 else HILITE
                                C.put(x + gx * 4 + sx, 2 + row * 30 + gy * 3 + sy, col)
            x += (len(rows[0]) + 1) * 4
    # tetesan darah di bawah DEAD
    g = rng(3)
    for k in range(9):
        dx = int(g.integers(8, 130)); L = int(g.integers(2, 8))
        if C.get(dx, 22)[3]:
            C.line(dx, 23, dx, 23 + L, BLOOD_F); C.put(dx, 24 + L, BLOOD)
    C.outline(VOID, diag=True)
    return C


# --------------------------------------------------------------------- FONT
GLYPHS = {
    'A': [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    'B': ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
    'C': [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
    'D': ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
    'E': ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
    'F': ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
    'G': [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####"],
    'H': ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
    'I': ["###", ".#.", ".#.", ".#.", ".#.", ".#.", "###"],
    'J': ["..###", "...#.", "...#.", "...#.", "#..#.", "#..#.", ".##.."],
    'K': ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
    'L': ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
    'M': ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"],
    'N': ["#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#"],
    'O': [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    'P': ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
    'Q': [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"],
    'R': ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
    'S': [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
    'T': ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
    'U': ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
    'V': ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
    'W': ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#"],
    'X': ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
    'Y': ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
    'Z': ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"],
    '0': [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
    '1': [".#.", "##.", ".#.", ".#.", ".#.", ".#.", "###"],
    '2': [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
    '3': ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
    '4': ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
    '5': ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
    '6': [".###.", "#....", "#....", "####.", "#...#", "#...#", ".###."],
    '7': ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
    '8': [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
    '9': [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
    '.': [".", ".", ".", ".", ".", ".", "#"],
    ',': ["..", "..", "..", "..", "..", ".#", "#."],
    ':': [".", "#", ".", ".", ".", "#", "."],
    ';': ["..", ".#", "..", "..", "..", ".#", "#."],
    '!': ["#", "#", "#", "#", "#", ".", "#"],
    '?': [".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.."],
    "'": ["#", "#", ".", ".", ".", ".", "."],
    '"': ["#.#", "#.#", "...", "...", "...", "...", "..."],
    '-': ["...", "...", "...", "###", "...", "...", "..."],
    '+': [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."],
    '/': ["....#", "...#.", "...#.", "..#..", ".#...", ".#...", "#...."],
    '(': [".#", "#.", "#.", "#.", "#.", "#.", ".#"],
    ')': ["#.", ".#", ".#", ".#", ".#", ".#", "#."],
    '[': ["##", "#.", "#.", "#.", "#.", "#.", "##"],
    ']': ["##", ".#", ".#", ".#", ".#", ".#", "##"],
    '%': ["##..#", "##.#.", "...#.", "..#..", ".#...", ".#.##", "#..##"],
    '=': ["...", "...", "###", "...", "###", "...", "..."],
    '<': ["...", "..#", ".#.", "#..", ".#.", "..#", "..."],
    '>': ["...", "#..", ".#.", "..#", ".#.", "#..", "..."],
    '_': [".....", ".....", ".....", ".....", ".....", ".....", "#####"],
    '#': [".#.#.", "#####", ".#.#.", ".#.#.", "#####", ".#.#.", "....."],
    '*': [".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....."],
    '|': ["#", "#", "#", "#", "#", "#", "#"],
    '&': [".##..", "#..#.", ".##..", ".#..#", "#.##.", "#..#.", ".##.#"],
    ' ': ["..", "..", "..", "..", "..", "..", ".."],
}
FONT_CHARS = "".join(GLYPHS.keys())


def font():
    out = []
    for ch in FONT_CHARS:
        C = Canvas(8)
        for gy, line in enumerate(GLYPHS[ch]):
            for gx, p in enumerate(line):
                if p == '#':
                    C.put(gx, gy, WHITE)
        out.append(C)
    return out
