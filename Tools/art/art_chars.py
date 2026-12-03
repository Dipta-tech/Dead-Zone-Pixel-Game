"""Sprite karakter: pemain, Walker, Runner, Tank, Mutant Boss. Semua menghadap kanan (+x)."""
import math
from art_lib import *


def blood_pool(C, cx, cy, r, seed):
    if r <= 0:
        return
    g = rng(seed)
    C.ellipse(cx, cy, r, r * 0.8, (BLOOD_DRY, BLOOD, BLOOD), hi=2, sh=-0.6)
    for _ in range(int(3 + r)):
        a = g.uniform(0, 6.28); d = g.uniform(0.5, 1.0) * r
        C.disc(cx + math.cos(a) * d, cy + math.sin(a) * d * 0.8, g.uniform(1, max(1.2, r * 0.35)), BLOOD)
    for _ in range(int(r)):
        a = g.uniform(0, 6.28); d = g.uniform(0, 0.6) * r
        C.put(cx + math.cos(a) * d, cy + math.sin(a) * d, BLOOD_F)


def corpse(C, cx, cy, s, skin, cloth, pool, seed, head_r=3.3, boots=(VOID, WALL_D, FLOOR_D)):
    blood_pool(C, cx - 2 * s, cy, pool, seed)
    body = Canvas(C.w, C.h)
    body.line(cx + 3 * s, cy - 2 * s, cx + 9 * s, cy - 4 * s, cloth[0], w=max(2, int(2.4 * s)))
    body.line(cx + 3 * s, cy + 2 * s, cx + 9 * s, cy + 3 * s, cloth[0], w=max(2, int(2.4 * s)))
    body.ellipse(cx + 9.5 * s, cy - 4 * s, 1.6 * s, 1.4 * s, boots)
    body.ellipse(cx + 9.5 * s, cy + 3 * s, 1.6 * s, 1.4 * s, boots)
    body.ellipse(cx, cy, 6 * s, 4.5 * s, cloth)
    body.line(cx - 2 * s, cy - 4 * s, cx - 4 * s, cy - 9 * s, skin[1], w=max(2, int(2 * s)))
    body.line(cx - 1 * s, cy + 4 * s, cx + 1 * s, cy + 9 * s, skin[1], w=max(2, int(2 * s)))
    body.circle(cx - 7 * s, cy, head_r * s, skin)
    body.outline(VOID)
    C.paste(body, 0, 0)


# ------------------------------------------------------------------ PEMAIN --
GUN = {
    "pistol": dict(len=6, body=(VOID, WALL, METAL), w=2, stock=None),
    "shotgun": dict(len=11, body=(VOID, WALL_D, METAL), w=2, stock=AMB_D),
    "rifle": dict(len=12, body=(VOID, WALL_D, FLOOR), w=2, stock=WALL),
}


def player_frame(weapon, step=0.0, recoil=0, gun_ang=0.0, lhand=None, bob=0):
    C = Canvas(32)
    cx, cy = 14.5 - recoil, 16 + bob * 0
    # kaki / sepatu
    C.ellipse(cx + 3.2 * step, cy - 3.6, 2.8, 1.9, (VOID, WALL_D, FLOOR_D))
    C.ellipse(cx - 3.2 * step, cy + 3.6, 2.8, 1.9, (VOID, WALL_D, FLOOR_D))
    # ransel
    C.ellipse(cx - 4.3, cy, 2.6, 4.2, (WALL_D, FLOOR_D, FLOOR))
    C.put(cx - 5, cy - 2, METAL); C.put(cx - 5, cy + 2, METAL)
    # badan (rompi seragam)
    C.ellipse(cx, cy, 4.6, 7.0, (PL_S, PL, PL_H))
    C.rect(cx + 2, cy - 4, cx + 3, cy - 3, PL_S); C.rect(cx + 2, cy + 3, cx + 3, cy + 4, PL_S)
    g = GUN[weapon]
    a = gun_ang
    hx_, hy_ = cx + 6, cy + 1.5
    ex, ey = hx_ + math.cos(a) * g["len"], hy_ + math.sin(a) * g["len"]
    # lengan
    C.line(cx + 1, cy + 5.2, hx_, hy_ + 0.5, PL, w=2)
    lx, ly = lhand if lhand else (hx_ + math.cos(a) * 3.5, hy_ + math.sin(a) * 3.5 - 1)
    C.line(cx + 1, cy - 5.2, lx, ly, PL, w=2)
    # senjata
    if g["stock"]:
        C.line(hx_ - 3, hy_, hx_, hy_, g["stock"], w=2)
    C.line(hx_, hy_, ex, ey, g["body"][1], w=g["w"])
    C.line(hx_ + 1, hy_ - 0.5, ex - 1, ey - 0.5, g["body"][2], w=1)
    if weapon == "rifle":
        C.rect(hx_ + 3 + math.cos(a) * 2, hy_ + 1 + math.sin(a) * 2, hx_ + 4 + math.cos(a) * 2, hy_ + 3 + math.sin(a) * 2, WALL)
    if weapon == "shotgun":
        C.line(hx_ + 3, hy_ + 1, hx_ + 7, hy_ + 1 + math.sin(a) * 6, AMB_D, w=1)
    # tangan
    C.disc(hx_, hy_ + 0.5, 1.2, FLOOR_D)
    C.disc(lx, ly, 1.2, FLOOR_D)
    # kepala (helm)
    C.circle(cx + 0.6, cy, 3.7, (WALL_D, WALL, METAL))
    C.put(cx + 4, cy, AMB)  # lampu helm
    C.line(cx - 2, cy, cx + 2, cy, PL_S)
    C.outline(VOID)
    return C


def player_sheets(weapon):
    idle = [player_frame(weapon), player_frame(weapon, recoil=0, step=0.15)]
    walk = [player_frame(weapon, step=s) for s in (1, 0, -1, 0)]
    walk[1] = player_frame(weapon, step=0.3); walk[3] = player_frame(weapon, step=-0.3)
    shoot = [player_frame(weapon, recoil=1 if weapon != "shotgun" else 2), player_frame(weapon)]
    cx, cy = 14.5, 16
    reload = [player_frame(weapon, gun_ang=0.5),
              player_frame(weapon, gun_ang=0.7, lhand=(cx + 1, cy + 6)),
              player_frame(weapon, gun_ang=0.6, lhand=(cx + 5, cy + 5)),
              player_frame(weapon, gun_ang=0.2)]
    return dict(idle=idle, walk=walk, shoot=shoot, reload=reload)


def player_death():
    f0 = player_frame("pistol", recoil=2, gun_ang=-0.4)
    f1 = f0.rotated(18).shift(-1, 0)
    out = [f0, f1]
    for pool in (0, 7, 11):
        C = Canvas(32)
        corpse(C, 16, 16, 1.0, (WALL_D, WALL, METAL), (PL_S, PL, PL_H), pool, 7)
        out.append(C)
    return out


# ------------------------------------------------------------------- ZOMBIE --
def walker_frame(step=0.0, reach=0.0, spread=0.0, sway=0.0, lean=0.0, seed=3):
    C = Canvas(32)
    cx, cy = 14.5 + lean, 16
    g = rng(seed)
    C.ellipse(cx - 1 + 2.8 * step, cy - 3.4, 2.6, 1.8, (VOID, WALL_D, FLOOR_D))
    C.ellipse(cx - 1 - 2.8 * step, cy + 3.4, 2.6, 1.8, (VOID, WALL_D, FLOOR_D))
    # lengan menjulur ke depan
    for side in (-1, 1):
        sx, sy = cx + 1, cy + side * 5
        hx_ = cx + 8 + reach - spread * 2 + sway * side
        hy_ = cy + side * (3.2 + spread * 4)
        C.line(sx, sy, hx_, hy_, WK, w=2)
        C.line(sx, sy - 0.5 * side, hx_ - 1, hy_ - 0.5 * side, WK_H, w=1)
        C.put(hx_ + 1, hy_ - 1, WK_H); C.put(hx_ + 1, hy_ + 1, WK_H); C.put(hx_ + 1.5, hy_, WK_S)
    # baju sobek
    C.ellipse(cx, cy, 4.4, 6.6, (WALL, FLOOR_D, FLOOR))
    for _ in range(6):
        C.put(cx + g.integers(-3, 3), cy + g.integers(-5, 5), WK)
    for _ in range(4):
        C.put(cx + g.integers(-2, 3), cy + g.integers(-4, 4), BLOOD)
    C.rect(cx - 1, cy + 2, cx, cy + 3, BLOOD_F)
    # kepala
    C.circle(cx + 1.5, cy, 3.4, (WK_S, WK, WK_H))
    C.put(cx + 2, cy - 1, WK_S); C.put(cx, cy + 1, BLOOD); C.put(cx + 1, cy + 1, BLOOD_F)
    C.outline(VOID)
    return C


def walker_sheets():
    idle = [walker_frame(sway=0.5), walker_frame(sway=-0.5, reach=-0.5)]
    walk = [walker_frame(step=1, sway=1), walker_frame(step=0.2), walker_frame(step=-1, sway=-1), walker_frame(step=-0.2)]
    windup = [walker_frame(spread=0.6, reach=-2, lean=-0.5), walker_frame(spread=1.0, reach=-3, lean=-1)]
    attack = [walker_frame(reach=3, lean=1.5), walker_frame(reach=1.5, lean=0.5)]
    f0 = walker_frame(reach=-2, spread=1.0, lean=-1.5)
    death = [f0, f0.rotated(-20).shift(-1, 0)]
    for pool in (0, 7, 11):
        C = Canvas(32)
        corpse(C, 16, 16, 1.0, (WK_S, WK, WK_H), (WALL, FLOOR_D, FLOOR), pool, 11)
        death.append(C)
    return dict(idle=idle, walk=walk, windup=windup, attack=attack, death=death)


def runner_frame(step=0.0, sweep=0.0, crouch=0.0, lunge=0.0, mouth=False):
    C = Canvas(32)
    cx, cy = 13.5 + lunge, 16
    C.ellipse(cx - 2 + 4 * step, cy - 3, 2.4, 1.6, (VOID, RN_S, RN_S))
    C.ellipse(cx - 2 - 4 * step, cy + 3, 2.4, 1.6, (VOID, RN_S, RN_S))
    for side in (-1, 1):
        sx, sy = cx, cy + side * 4
        hx_ = cx - 4 + sweep * side * 3 + lunge * 2.5
        hy_ = cy + side * (6 - lunge * 1.5)
        C.line(sx, sy, hx_, hy_, RN, w=2)
        C.put(hx_ - 1, hy_, RN_H)
    C.ellipse(cx, cy, 3.6 - crouch * 0.4, 5.4 + crouch * 0.6, (RN_S, RN, RN_H))
    for i in range(-3, 4, 2):
        C.put(cx - 1, cy + i, RN_S)
    C.rect(cx - 2, cy - 1, cx - 1, cy + 1, FLOOR_D)  # celana sobek
    hx2 = cx + 4 - crouch
    C.circle(hx2, cy, 2.9, (RN_S, RN, RN_H))
    if mouth:
        C.rect(hx2 + 2, cy - 1, hx2 + 3, cy + 1, BLOOD_DRY)
        C.put(hx2 + 3, cy, RED)
    C.put(hx2 + 1, cy - 1, RN_S)
    C.outline(VOID)
    return C


def runner_sheets():
    idle = [runner_frame(), runner_frame(sweep=0.3)]
    run = [runner_frame(step=1, sweep=1), runner_frame(step=0.3, sweep=0.2),
           runner_frame(step=-1, sweep=-1), runner_frame(step=-0.3, sweep=-0.2)]
    windup = [runner_frame(crouch=2, mouth=True)]
    attack = [runner_frame(lunge=3, mouth=True), runner_frame(lunge=1.5, mouth=True)]
    f0 = runner_frame(sweep=1.5, lunge=-2)
    death = [f0, f0.rotated(30).shift(-2, 0)]
    for pool in (6, 10):
        C = Canvas(32)
        corpse(C, 16, 16, 0.9, (RN_S, RN, RN_H), (RN_S, RN, RN_H), pool, 21, head_r=3.0, boots=(VOID, RN_S, RN_S))
        death.append(C)
    return dict(idle=idle, run=run, windup=windup, attack=attack, death=death)


def tank_frame(step=0.0, fist=(12, 8, 4.5), lean=0.0, glow=False):
    C = Canvas(48)
    cx, cy = 22.5 + lean, 24
    C.ellipse(cx - 3 + 4 * step, cy - 6, 4.2, 3, (VOID, TK_S, TK))
    C.ellipse(cx - 3 - 4 * step, cy + 6, 4.2, 3, (VOID, TK_S, TK))
    fx, fy, fr = fist
    for side in (-1, 1):
        C.line(cx + 2, cy + side * 10, cx + fx, cy + side * fy, TK, w=5)
        C.line(cx + 2, cy + side * 10 - side, cx + fx - 1, cy + side * fy - side, TK_H, w=1)
        C.circle(cx + fx, cy + side * fy, fr, (TK_S, TK, TK_H))
        C.put(cx + fx + fr - 1, cy + side * fy, WHITE)
    C.ellipse(cx, cy, 9.5, 13, (TK_S, TK, TK_H))
    # pelat tulang
    for side in (-1, 1):
        C.circle(cx + 1, cy + side * 9.5, 3.6, (TK_S, TK_H, WHITE))
    for i in range(-6, 7, 3):
        C.line(cx - 6, cy + i, cx - 3, cy + i, TK_S)
    C.rect(cx + 2, cy - 2, cx + 4, cy + 3, BLOOD)
    C.circle(cx + 6, cy, 4.2, (TK_S, TK, TK_H))
    C.put(cx + 9, cy - 1, RED if not glow else MUZ); C.put(cx + 9, cy + 1, RED if not glow else MUZ)
    C.outline(VOID)
    return C


def tank_sheets():
    walk = [tank_frame(step=1), tank_frame(step=0.3), tank_frame(step=-1), tank_frame(step=-0.3)]
    windup = [tank_frame(fist=(9, 11, 5.0), lean=-1, glow=True), tank_frame(fist=(6, 13, 5.6), lean=-2, glow=True),
              tank_frame(fist=(4, 14, 6.2), lean=-3, glow=True)]
    slam = [tank_frame(fist=(17, 4, 6.0), lean=2, glow=True), tank_frame(fist=(18, 3.5, 5.5), lean=3),
            tank_frame(fist=(15, 5, 5.0), lean=1.5)]
    f0 = tank_frame(fist=(8, 12, 4.5), lean=-2)
    death = [f0, f0.rotated(-12).shift(-1, 0), f0.rotated(-28).shift(-3, 0)]
    for pool in (6, 13, 18):
        C = Canvas(48)
        corpse(C, 24, 24, 1.6, (TK_S, TK, TK_H), (TK_S, TK, TK_H), pool, 31, head_r=2.6, boots=(VOID, TK_S, TK))
        death.append(C)
    return dict(walk=walk, windup=windup, slam=slam, death=death)


# --------------------------------------------------------------------- BOSS --
def boss_frame(step=0.0, rfist=(26, 18, 8), lfist=(24, -18, 8), body=(20, 27), head=(13, 0, 9),
               mouth=0.0, eyes=MUZ, stars=False, streak=False, lean=0.0, seed=41):
    C = Canvas(96)
    cx, cy = 44.5 + lean, 48
    g = rng(seed)
    if streak:
        for i in range(7):
            y = cy - 24 + i * 8
            C.line(cx - 40, y, cx - 26, y, WALL, w=2)
    C.ellipse(cx - 6 + 7 * step, cy - 13, 8, 6, (VOID, TK_S, TK))
    C.ellipse(cx - 6 - 7 * step, cy + 13, 8, 6, (VOID, TK_S, TK))
    for (fx, fy, fr), claw in ((rfist, True), (lfist, False)):
        sy = 1 if fy > 0 else -1
        C.line(cx + 2, cy + sy * 20, cx + fx, cy + fy, TK, w=9)
        C.line(cx + 2, cy + sy * 20 - sy * 2, cx + fx, cy + fy - sy * 2, TK_H, w=2)
        C.circle(cx + fx, cy + fy, fr, (TK_S, BOSS, TK_H))
        if claw:
            for k in (-1, 0, 1):
                C.line(cx + fx + fr - 2, cy + fy + k * 4, cx + fx + fr + 5, cy + fy + k * 5, HILITE, w=2)
                C.put(cx + fx + fr + 5, cy + fy + k * 5, WHITE)
    bx, by = body
    C.ellipse(cx, cy, bx, by, (BLOOD, BOSS, TK_H))
    # tumor dan duri tulang
    for _ in range(7):
        a = g.uniform(1.6, 4.7); d = g.uniform(0.35, 0.8)
        C.circle(cx + math.cos(a) * bx * d, cy + math.sin(a) * by * d, g.uniform(2.5, 4.5), (TK_S, TK, TK_H))
    for i in range(-3, 4):
        x0, y0 = cx - bx * 0.55, cy + i * 6
        C.line(x0, y0, x0 - 9, y0 + i * 0.8, HILITE, w=3)
        C.put(x0 - 9, y0 + i * 0.8, WHITE)
    for i in (-1, 1):
        C.line(cx - 4, cy + i * 6, cx + 6, cy + i * 12, BLOOD, w=1)
        C.line(cx + 6, cy + i * 12, cx + 10, cy + i * 11, BLOOD, w=1)
    hx_, hy_, hr = head
    C.circle(cx + hx_, cy + hy_, hr, (TK_S, BOSS, TK_H))
    for s in (-1, 1):
        C.rect(cx + hx_ + 4, cy + hy_ + s * 4 - 1, cx + hx_ + 5, cy + hy_ + s * 4, eyes)
    if mouth > 0:
        C.ellipse(cx + hx_ + hr - 2, cy + hy_, 2 + mouth * 2, 3 + mouth * 3, (BLOOD_DRY, BLOOD_DRY, BLOOD))
        for k in range(-2, 3):
            C.put(cx + hx_ + hr - 1, cy + hy_ + k * 2, WHITE)
    C.outline(VOID)
    if stars:
        for k in range(5):
            a = k * 1.256 + seed * 0.5
            C.disc(cx + hx_ + math.cos(a) * 12, cy + hy_ + math.sin(a) * 12, 1.3, AMB)
    return C


def boss_sheets():
    walk = [boss_frame(step=1), boss_frame(step=0.3, rfist=(25, 19, 8)), boss_frame(step=-1), boss_frame(step=-0.3, lfist=(23, -19, 8))]
    punch_wind = [boss_frame(rfist=(14, 26, 9), lean=-2), boss_frame(rfist=(6, 28, 10), lean=-4, eyes=RED)]
    punch = [boss_frame(rfist=(40, 10, 9), lean=4, eyes=RED), boss_frame(rfist=(38, 12, 8.5), lean=3),
             boss_frame(rfist=(30, 16, 8), lean=1)]
    charge_wind = [boss_frame(body=(22, 25), head=(17, 0, 8), rfist=(12, 24, 8), lfist=(12, -24, 8), lean=-3, eyes=RED),
                   boss_frame(body=(23, 24), head=(19, 0, 8), rfist=(8, 25, 8), lfist=(8, -25, 8), lean=-5, eyes=RED)]
    charge = [boss_frame(body=(24, 24), head=(21, 0, 8), rfist=(16, 22, 7), lfist=(16, -22, 7), lean=4, streak=True, eyes=RED, step=1),
              boss_frame(body=(24, 24), head=(21, 0, 8), rfist=(16, 22, 7), lfist=(16, -22, 7), lean=4, streak=True, eyes=RED, step=-1)]
    slam_wind = [boss_frame(rfist=(8, 22, 10), lfist=(8, -22, 10), mouth=0.3),
                 boss_frame(rfist=(4, 20, 11), lfist=(4, -20, 11), mouth=0.6, eyes=RED),
                 boss_frame(rfist=(2, 18, 12), lfist=(2, -18, 12), mouth=0.8, eyes=RED)]
    slam = [boss_frame(rfist=(26, 28, 9), lfist=(26, -28, 9), lean=2, mouth=1),
            boss_frame(rfist=(27, 29, 8.5), lfist=(27, -29, 8.5), lean=2, mouth=0.6),
            boss_frame(rfist=(24, 24, 8), lfist=(24, -24, 8), lean=1)]
    roar = [boss_frame(mouth=m, rfist=(18, 30 + m * 3, 8), lfist=(18, -30 - m * 3, 8), head=(13 + m * 2, 0, 9), eyes=RED)
            for m in (0.4, 1.0, 1.3, 0.8)]
    stun = [boss_frame(head=(10, 3, 9), stars=True, eyes=FLOOR, seed=41),
            boss_frame(head=(10, -3, 9), stars=True, eyes=FLOOR, seed=44)]
    death = []
    base = boss_frame(mouth=1.2, eyes=RED, rfist=(12, 30, 8), lfist=(12, -30, 8))
    death += [base, base.rotated(-8).shift(-2, 0), base.rotated(-18).shift(-4, 0)]
    for k, pool in enumerate((10, 18, 26, 33, 38)):
        C = Canvas(96)
        corpse(C, 50, 48, 3.0, (TK_S, BOSS, TK_H), (BLOOD, BOSS, TK_H), pool, 51, head_r=3.0, boots=(VOID, TK_S, TK))
        if k < 2:
            for i in range(10):
                g = rng(60 + i + k * 10)
                C.disc(50 + g.uniform(-30, 30), 48 + g.uniform(-30, 30), g.uniform(1, 3), BLOOD_F)
        death.append(C)
    return dict(walk=walk, punch_wind=punch_wind, punch=punch, charge_wind=charge_wind, charge=charge,
                slam_wind=slam_wind, slam=slam, roar=roar, stun=stun, death=death)
