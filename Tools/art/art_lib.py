"""Pustaka kecil untuk menggambar pixel art DEAD ZONE dengan palet DZ-28."""
import math
import numpy as np
from PIL import Image

def hx(h):
    h = h.lstrip('#')
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), 255)

VOID, WALL_D, WALL, FLOOR_D, FLOOR, METAL, HILITE, WHITE = map(hx, [
    "#0D0F14", "#1A1E27", "#2B313D", "#3D4554", "#566173", "#7A8699", "#B4BFCC", "#E8EEF5"])
BLOOD_DRY, BLOOD, BLOOD_F, RED = map(hx, ["#3D0B10", "#7A1420", "#B8222B", "#E04848"])
WK_S, WK, WK_H = map(hx, ["#1F3D22", "#3F7A3A", "#78B04A"])
RN_S, RN, RN_H = map(hx, ["#8A6A12", "#D9A62B", "#F2D46B"])
TK_S, TK, TK_H, BOSS = map(hx, ["#3A1F4D", "#6E3C8F", "#A46BC7", "#B0306E"])
PL_S, PL, PL_H = map(hx, ["#1C3F73", "#2F6FD0", "#7FB2FF"])
AMB_D, AMB, MUZ = map(hx, ["#C27A17", "#F2B134", "#FFE08A"])
CLEAR = (0, 0, 0, 0)

ALL = [VOID, WALL_D, WALL, FLOOR_D, FLOOR, METAL, HILITE, WHITE, BLOOD_DRY, BLOOD, BLOOD_F, RED,
       WK_S, WK, WK_H, RN_S, RN, RN_H, TK_S, TK, TK_H, BOSS, PL_S, PL, PL_H, AMB_D, AMB, MUZ]
assert len(ALL) == 28

LIGHT = np.array([-0.55, -0.83])  # cahaya dari kiri-atas layar


class Canvas:
    def __init__(self, w, h=None):
        h = h or w
        self.w, self.h = w, h
        self.a = np.zeros((h, w, 4), np.uint8)

    # --- dasar -------------------------------------------------------------
    def put(self, x, y, c):
        x, y = int(round(x)), int(round(y))
        if 0 <= x < self.w and 0 <= y < self.h and c is not None:
            if c[3] == 255 or self.a[y, x, 3] == 0:
                self.a[y, x] = c
            else:
                al = c[3] / 255.0
                self.a[y, x, :3] = (np.array(c[:3]) * al + self.a[y, x, :3] * (1 - al)).astype(np.uint8)
                self.a[y, x, 3] = max(self.a[y, x, 3], c[3])

    def get(self, x, y):
        if 0 <= x < self.w and 0 <= y < self.h:
            return tuple(self.a[y, x])
        return CLEAR

    def rect(self, x0, y0, x1, y1, c):
        for y in range(int(y0), int(y1) + 1):
            for x in range(int(x0), int(x1) + 1):
                self.put(x, y, c)

    def line(self, x0, y0, x1, y1, c, w=1):
        n = int(max(abs(x1 - x0), abs(y1 - y0)) * 2) + 1
        for i in range(n + 1):
            t = i / n
            x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            if w <= 1:
                self.put(x, y, c)
            else:
                r = (w - 1) / 2
                for dy in range(-int(math.ceil(r)), int(math.ceil(r)) + 1):
                    for dx in range(-int(math.ceil(r)), int(math.ceil(r)) + 1):
                        if dx * dx + dy * dy <= r * r + 0.3:
                            self.put(x + dx, y + dy, c)

    def ellipse(self, cx, cy, rx, ry, ramp, ang=0.0, hi=0.45, sh=-0.25, rim=None, mask_fn=None):
        """Elips terisi dengan shading 3 tingkat. ramp = (gelap, dasar, terang)."""
        ca, sa = math.cos(ang), math.sin(ang)
        R = int(max(rx, ry)) + 2
        for y in range(int(cy) - R, int(cy) + R + 1):
            for x in range(int(cx) - R, int(cx) + R + 1):
                dx, dy = x + 0.5 - cx, y + 0.5 - cy
                u = (dx * ca + dy * sa) / rx
                v = (-dx * sa + dy * ca) / ry
                d = u * u + v * v
                if d > 1.0:
                    continue
                if mask_fn and not mask_fn(x, y):
                    continue
                nx, ny = dx / max(rx, 0.1), dy / max(ry, 0.1)
                l = (nx * LIGHT[0] + ny * LIGHT[1])
                c = ramp[1]
                if l > hi and d > 0.15:
                    c = ramp[2]
                elif l < sh and d > 0.35:
                    c = ramp[0]
                if rim is not None and d > 0.78:
                    c = rim
                self.put(x, y, c)

    def circle(self, cx, cy, r, ramp, **kw):
        self.ellipse(cx, cy, r, r, ramp, **kw)

    def disc(self, cx, cy, r, c):
        for y in range(int(cy - r) - 1, int(cy + r) + 2):
            for x in range(int(cx - r) - 1, int(cx + r) + 2):
                if (x + 0.5 - cx) ** 2 + (y + 0.5 - cy) ** 2 <= r * r:
                    self.put(x, y, c)

    def outline(self, c=VOID, diag=False):
        al = self.a[:, :, 3] > 0
        o = np.zeros_like(al)
        o[1:, :] |= al[:-1, :]; o[:-1, :] |= al[1:, :]
        o[:, 1:] |= al[:, :-1]; o[:, :-1] |= al[:, 1:]
        if diag:
            o[1:, 1:] |= al[:-1, :-1]; o[:-1, :-1] |= al[1:, 1:]
            o[1:, :-1] |= al[:-1, 1:]; o[:-1, 1:] |= al[1:, :-1]
        o &= ~al
        self.a[o] = c

    def paste(self, other, ox, oy):
        for y in range(other.h):
            for x in range(other.w):
                p = other.a[y, x]
                if p[3]:
                    self.put(ox + x, oy + y, tuple(p))

    def shift(self, dx, dy):
        self.a = np.roll(np.roll(self.a, dy, 0), dx, 1)
        return self

    def img(self):
        return Image.fromarray(self.a, "RGBA")

    def rotated(self, deg):
        im = self.img().rotate(deg, resample=Image.NEAREST)
        c = Canvas(self.w, self.h)
        c.a = np.array(im)
        return c

    def tinted(self, mapping):
        c = Canvas(self.w, self.h)
        c.a = self.a.copy()
        for src, dst in mapping.items():
            m = np.all(self.a == np.array(src, np.uint8), axis=2)
            c.a[m] = dst
        return c


def strip(frames):
    """Gabungkan frame persegi menjadi satu baris (aturan sheet DEAD ZONE)."""
    s = frames[0].h
    assert all(f.w == s and f.h == s for f in frames), "frame harus persegi dan seragam"
    im = Image.new("RGBA", (s * len(frames), s))
    for i, f in enumerate(frames):
        im.paste(f.img(), (i * s, 0))
    return im


def rng(seed):
    return np.random.default_rng(seed)


def snap_palette(im):
    """Paksa semua piksel buram ke warna palet terdekat (jaga konsistensi DZ-28)."""
    a = np.array(im).astype(np.int32)
    pal = np.array([c[:3] for c in ALL], np.int32)
    flat = a.reshape(-1, 4)
    vis = flat[:, 3] > 0
    d = ((flat[vis, None, :3] - pal[None, :, :]) ** 2).sum(2)
    flat[vis, :3] = pal[d.argmin(1)]
    return Image.fromarray(flat.reshape(a.shape).astype(np.uint8), "RGBA")
