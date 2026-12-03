"""Tile lantai, dinding (autotile 16), cover, pintu, properti, pickup."""
import math
from art_lib import *

THEMES = {
    # lantai: (dasar, garis gelap, sorotan, aksen)
    "facility": dict(base=FLOOR_D, dark=WALL, hi=FLOOR, acc=AMB_D, rivet=METAL),
    "lab": dict(base=FLOOR, dark=FLOOR_D, hi=METAL, acc=PL_S, rivet=HILITE),
    "reactor": dict(base=WALL, dark=WALL_D, hi=FLOOR_D, acc=AMB_D, rivet=FLOOR),
}


def floor_tiles(theme):
    t = THEMES[theme]
    out = []
    for v in range(8):
        C = Canvas(16)
        g = rng(100 + v + len(theme) * 13)
        C.rect(0, 0, 15, 15, t["base"])
        if theme == "lab":
            # ubin putih 8x8 dengan nat
            for k in (0, 8):
                C.line(k, 0, k, 15, t["dark"]); C.line(0, k, 15, k, t["dark"])
            for k in (1, 9):
                C.line(k, 1, k, 7 if k == 1 else 7, t["hi"]); C.line(k, 9, k, 15, t["hi"])
                C.line(1, k, 7, k, t["hi"]); C.line(9, k, 15, k, t["hi"])
        else:
            C.line(0, 0, 15, 0, t["hi"]); C.line(0, 0, 0, 15, t["hi"])
            C.line(0, 15, 15, 15, t["dark"]); C.line(15, 0, 15, 15, t["dark"])
            for (x, y) in ((2, 2), (13, 2), (2, 13), (13, 13)):
                C.put(x, y, t["rivet"])
        if v == 1:  # goresan
            for _ in range(3):
                x, y = g.integers(3, 12), g.integers(3, 12)
                C.line(x, y, x + g.integers(2, 4), y + g.integers(-1, 2), t["dark"])
        elif v == 2:  # lubang drainase bulat kecil
            C.disc(8, 8, 3.2, t["dark"])
            C.disc(8, 8, 2.2, VOID)
            C.put(7, 8, t["dark"]); C.put(9, 8, t["dark"]); C.put(8, 7, t["dark"]); C.put(8, 9, t["dark"])
        elif v == 3:  # noda oli / darah kering
            C.ellipse(8 + g.integers(-2, 3), 8 + g.integers(-2, 3), 4, 3, (WALL_D, WALL_D, t["dark"]), hi=2, sh=-2)
            C.put(6, 7, BLOOD_DRY); C.put(9, 9, BLOOD_DRY)
        elif v == 4:  # garis bahaya
            if theme != "lab":
                for k in range(-16, 16, 4):
                    C.line(k, 15, k + 15, 0, t["acc"])
                    C.line(k + 1, 15, k + 16, 0, t["acc"])
                C.rect(0, 0, 15, 1, t["dark"]); C.rect(0, 14, 15, 15, t["dark"])
            else:
                C.rect(2, 2, 6, 6, PL_S)
        elif v == 5:  # retak
            x, y = 4, 3
            for _ in range(8):
                nx, ny = x + g.integers(0, 3), y + g.integers(1, 3)
                C.line(x, y, nx, ny, VOID); x, y = nx, ny
        elif v == 6:  # kertas / sampah
            C.rect(5, 6, 9, 9, HILITE); C.line(6, 7, 8, 7, METAL)
        out.append(C)
    return out


def wall_tiles():
    """Autotile 16 varian. bit: N=1 E=2 S=4 W=8 (1 = tetangga dinding)."""
    out = []
    for m in range(16):
        C = Canvas(16)
        C.rect(0, 0, 15, 15, WALL_D)
        # pola atap
        for k in range(-16, 16, 6):
            for q in range(0, 16, 2):
                C.put(k + q, 15 - q, WALL)
        C.put(4, 4, WALL); C.put(11, 11, WALL)
        n, e, s, w = m & 1, m & 2, m & 4, m & 8
        if not n:
            C.line(0, 0, 15, 0, METAL); C.line(0, 1, 15, 1, WALL)
        if not w:
            C.line(0, 0, 0, 15, METAL); C.line(1, 0, 1, 15, WALL)
        if not e:
            C.line(15, 0, 15, 15, VOID); C.line(14, 0, 14, 15, WALL)
        if not s:
            # muka depan dinding (memberi kesan tebal)
            C.rect(0, 10, 15, 15, FLOOR)
            C.line(0, 10, 15, 10, METAL)
            for k in range(1, 16, 4):
                C.line(k, 11, k, 14, FLOOR_D)
            C.line(0, 15, 15, 15, VOID)
            C.rect(0, 12, 15, 12, AMB_D if (m % 3 == 0) else FLOOR)
            if not w:
                C.line(0, 10, 0, 15, METAL)
            if not e:
                C.line(15, 10, 15, 15, VOID)
        out.append(C)
    return out


COVER = {
    "facility": dict(top=(WALL, FLOOR_D, FLOOR), face=FLOOR_D, stripe=AMB_D, detail=METAL),
    "lab": dict(top=(METAL, HILITE, WHITE), face=METAL, stripe=PL, detail=FLOOR),
    "reactor": dict(top=(WALL_D, WALL, FLOOR_D), face=WALL, stripe=AMB, detail=RED),
}


def cover_tiles(theme):
    c = COVER[theme]
    out = []
    for m in range(16):
        C = Canvas(16)
        n, e, s, w = m & 1, m & 2, m & 4, m & 8
        C.rect(0, 0, 15, 15, c["top"][1])
        # sambungan antar-blok
        if theme == "facility":
            C.line(0, 0, 15, 15, c["top"][0]); C.line(15, 0, 0, 15, c["top"][0])
        elif theme == "lab":
            C.rect(3, 3, 12, 12, c["top"][2]); C.put(5, 5, PL_H); C.rect(9, 8, 11, 10, FLOOR)
        else:
            C.line(0, 7, 15, 7, METAL); C.line(0, 8, 15, 8, c["top"][0])
            C.put(4, 4, c["detail"]); C.put(11, 11, WK_H)
        if not n:
            C.line(0, 0, 15, 0, c["top"][2])
        if not w:
            C.line(0, 0, 0, 15, c["top"][2])
        if not e:
            C.line(15, 0, 15, 15, c["top"][0])
        if not s:
            C.rect(0, 12, 15, 15, c["face"])
            C.line(0, 12, 15, 12, c["top"][0])
            for k in range(0, 16, 4):
                C.line(k, 13, k + 1, 13, c["stripe"])
            C.line(0, 15, 15, 15, VOID)
        out.append(C)
    return out


def shadow_tiles():
    """Bayangan di lantai di bawah dinding: [utara, barat, sudut]."""
    out = []
    for kind in range(3):
        C = Canvas(16)
        for k in range(5):
            al = int(150 * (1 - k / 5))
            col = (0, 0, 0, al)
            if kind in (0, 2):
                C.line(0, k, 15, k, col)
            if kind in (1, 2):
                for y in range(16):
                    if kind == 2 and y < 5:
                        continue
                    C.put(k, y, col)
        out.append(C)
    return out


def door_tiles():
    """[track, slab auto, slab merah, slab biru] — pintu horizontal (memanjang sepanjang x)."""
    out = []
    T = Canvas(16)
    T.rect(0, 6, 15, 9, VOID); T.line(0, 6, 15, 6, WALL_D); T.line(0, 9, 15, 9, FLOOR)
    out.append(T)
    for col in (AMB, RED, PL):
        C = Canvas(16)
        C.rect(0, 4, 15, 11, METAL)
        C.line(0, 4, 15, 4, HILITE); C.line(0, 11, 15, 11, WALL)
        C.rect(0, 7, 15, 8, col)
        for k in range(1, 16, 5):
            C.line(k, 5, k, 6, FLOOR); C.line(k, 9, k, 10, FLOOR)
        C.line(15, 4, 15, 11, WALL)
        out.append(C)
    return out


def vent_tile():
    C = Canvas(16)
    C.rect(1, 1, 14, 14, METAL)
    C.rect(2, 2, 13, 13, VOID)
    for k in range(3, 13, 2):
        C.line(3, k, 12, k, WALL)
    C.line(1, 1, 14, 1, HILITE); C.line(1, 14, 14, 14, WALL_D)
    for (x, y) in ((1, 1), (14, 1), (1, 14), (14, 14)):
        C.put(x, y, FLOOR)
    return C


def extraction():
    out = []
    for active in (False, True):
        C = Canvas(64)
        edge = WK_H if active else METAL
        edge2 = WK if active else FLOOR
        C.rect(1, 1, 62, 62, FLOOR_D if not active else WALL)
        for k in range(0, 64, 6):
            for t in range(3):
                C.line(k + t, 1, k + t - 4, 5, edge)
                C.line(k + t, 58, k + t - 4, 62, edge)
                C.line(1, k + t, 5, k + t - 4, edge)
                C.line(58, k + t, 62, k + t - 4, edge)
        C.rect(6, 6, 57, 57, WALL if not active else WK_S)
        C.ellipse(32, 32, 19, 19, (edge2, edge2, edge2), hi=3, sh=-3)
        C.ellipse(32, 32, 16, 16, (WALL_D, WALL if not active else WK_S, WALL), hi=3, sh=-3)
        # huruf H
        C.rect(24, 22, 27, 42, edge); C.rect(37, 22, 40, 42, edge); C.rect(24, 30, 40, 33, edge)
        for (x, y) in ((8, 8), (55, 8), (8, 55), (55, 55)):
            C.disc(x, y, 1.5, RED if not active else WK_H)
        out.append(C)
    return out


def barrel():
    out = []
    for hurt in (False, True):
        C = Canvas(16)
        C.circle(8, 8, 6.2, (BLOOD, BLOOD_F, RED))
        C.disc(8, 8, 4.3, BLOOD)
        C.disc(8, 8, 3.6, BLOOD_F)
        # simbol bahaya
        C.rect(7, 5, 8, 8, AMB); C.rect(7, 10, 8, 10, AMB)
        C.put(5, 4, MUZ)
        if hurt:
            C.put(10, 6, VOID); C.put(11, 7, VOID); C.put(5, 10, VOID); C.put(10, 11, AMB)
        C.outline(VOID)
        out.append(C)
    return out


def crate():
    out = []
    for opened in (False, True):
        C = Canvas(16)
        C.rect(1, 2, 14, 14, WALL_D)
        C.rect(2, 3, 13, 13, FLOOR_D if opened else WK_S)
        if not opened:
            C.rect(2, 3, 13, 13, WK)
            C.line(2, 3, 13, 3, WK_H); C.line(2, 3, 2, 13, WK_H)
            C.rect(2, 7, 13, 8, WK_S)
            C.rect(6, 6, 9, 9, AMB)
            C.put(7, 7, WHITE)
        else:
            C.rect(3, 4, 12, 12, VOID)
            C.line(3, 4, 12, 4, WALL)
            C.rect(1, 0, 14, 2, WK)  # tutup terbuka
            C.line(1, 0, 14, 0, WK_H)
        C.outline(VOID)
        out.append(C)
    return out


def pickups():
    """[health, armor, ammo, credit, kartu merah, kartu biru]"""
    out = []
    C = Canvas(16)  # health
    C.rect(3, 4, 12, 12, WHITE); C.line(3, 4, 12, 4, WHITE); C.line(3, 12, 12, 12, METAL)
    C.rect(7, 5, 8, 11, RED); C.rect(4, 7, 11, 8, RED)
    C.outline(VOID); out.append(C)
    C = Canvas(16)  # armor vest
    C.ellipse(8, 8.5, 5, 5.5, (PL_S, PL, PL_H))
    C.rect(6, 3, 9, 5, CLEAR); C.line(8, 4, 8, 13, PL_S)
    C.put(5, 9, PL_H); C.put(10, 9, PL_H)
    C.outline(VOID); out.append(C)
    C = Canvas(16)  # ammo box
    C.rect(3, 6, 12, 12, AMB_D); C.line(3, 6, 12, 6, AMB)
    for k in (4, 6, 8, 10):
        C.rect(k, 2, k + 1, 6, AMB); C.put(k, 2, MUZ)
    C.line(4, 9, 11, 9, WALL_D)
    C.outline(VOID); out.append(C)
    C = Canvas(16)  # credit chip
    C.circle(8, 8, 5, (AMB_D, AMB, MUZ))
    C.rect(7, 5, 8, 11, AMB_D); C.rect(6, 6, 9, 6, AMB_D); C.rect(6, 10, 9, 10, AMB_D)
    C.outline(VOID); out.append(C)
    for col, dk in ((RED, BLOOD), (PL, PL_S)):
        C = Canvas(16)
        C.rect(3, 4, 12, 11, col); C.line(3, 4, 12, 4, WHITE)
        C.rect(4, 7, 7, 9, AMB); C.line(9, 7, 11, 7, dk); C.line(9, 9, 11, 9, dk)
        C.line(3, 11, 12, 11, dk)
        C.outline(VOID); out.append(C)
    return out


def decor():
    """Hiasan lantai acak: [kabel, kertas, bercak oli, baut]"""
    out = []
    C = Canvas(16)
    pts = [(1, 9), (5, 7), (9, 10), (14, 8)]
    for a, b in zip(pts, pts[1:]):
        C.line(a[0], a[1], b[0], b[1], VOID, w=2)
    out.append(C)
    C = Canvas(16); C.rect(4, 4, 10, 11, HILITE); C.line(5, 6, 9, 6, METAL); C.line(5, 8, 8, 8, METAL)
    C.rect(9, 9, 13, 13, WHITE); out.append(C)
    C = Canvas(16); C.ellipse(8, 8, 5, 3.5, (VOID, WALL_D, WALL_D), hi=2, sh=-2); out.append(C)
    C = Canvas(16); C.put(4, 5, METAL); C.put(10, 11, METAL); C.put(12, 4, FLOOR); out.append(C)
    return out
