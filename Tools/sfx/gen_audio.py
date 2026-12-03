"""Synthesizer SFX dan musik DEAD ZONE. Semua suara dibuat dari nol (bebas lisensi).
Keluaran: WAV 44,1 kHz mono 16-bit, puncak dinormalkan ke -1 dBFS."""
import os, sys, wave
import numpy as np
from scipy.signal import butter, lfilter

SR = 44100
OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/dz/out/Assets/DeadZone/Resources/Audio"
os.makedirs(OUT, exist_ok=True)
R = np.random.default_rng(1234)


def t_(d):
    return np.arange(int(SR * d)) / SR


def env(n, a=0.002, d=0.1, s=0.0, r=0.05, sus_t=0.0):
    """ADSR sederhana dalam sampel."""
    A, D, S, Rl = int(a * SR), int(d * SR), int(sus_t * SR), int(r * SR)
    e = np.concatenate([np.linspace(0, 1, max(A, 1)), np.linspace(1, s, max(D, 1)),
                        np.full(S, s), np.linspace(s, 0, max(Rl, 1))])
    if len(e) < n:
        e = np.concatenate([e, np.zeros(n - len(e))])
    return e[:n]


def expdec(n, tau):
    return np.exp(-np.arange(n) / (tau * SR))


def noise(d):
    return R.uniform(-1, 1, int(SR * d))


def lp(x, f, o=2):
    b, a = butter(o, min(f, SR / 2 - 100) / (SR / 2), "low")
    return lfilter(b, a, x)


def hp(x, f, o=2):
    b, a = butter(o, f / (SR / 2), "high")
    return lfilter(b, a, x)


def bp(x, f0, f1, o=2):
    b, a = butter(o, [f0 / (SR / 2), min(f1, SR / 2 - 100) / (SR / 2)], "band")
    return lfilter(b, a, x)


def sweep(f0, f1, d, kind="sin", curve=1.0):
    n = int(SR * d)
    f = f0 + (f1 - f0) * np.linspace(0, 1, n) ** curve
    ph = 2 * np.pi * np.cumsum(f) / SR
    if kind == "sin":
        return np.sin(ph)
    if kind == "saw":
        return 2 * ((ph / (2 * np.pi)) % 1) - 1
    if kind == "sq":
        return np.sign(np.sin(ph))
    if kind == "tri":
        return 2 * np.abs(2 * ((ph / (2 * np.pi)) % 1) - 1) - 1


def osc(f, d, kind="sin", detune=0.0):
    return sweep(f * (1 + detune), f * (1 + detune), d, kind)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros(n)
    for p in parts:
        out[:len(p)] += p
    return out


def at(x, sec, total=None):
    pad = np.zeros(int(sec * SR))
    y = np.concatenate([pad, x])
    if total:
        y = np.concatenate([y, np.zeros(max(0, int(total * SR) - len(y)))])[:int(total * SR)]
    return y


def dist(x, k=3.0):
    return np.tanh(x * k) / np.tanh(k)


def save(name, x, peak_db=-1.0, fade=0.004):
    x = np.asarray(x, np.float64)
    x = x - np.mean(x[: min(len(x), 2000)]) * 0
    m = np.max(np.abs(x)) or 1
    x = x / m * (10 ** (peak_db / 20))
    f = int(fade * SR)
    if f and len(x) > 2 * f:
        x[-f:] *= np.linspace(1, 0, f)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype(np.int16).tobytes())


# ======================================================================== SFX
def gunshot(d, thump_f, body_lp, tau, crack=1.0, boom=0.8):
    n = int(SR * d)
    nz = noise(d)
    crackp = hp(nz, 2500) * expdec(n, 0.012) * crack
    bodyp = lp(nz, body_lp) * expdec(n, tau) * 1.2
    th = sweep(thump_f, thump_f * 0.35, d) * expdec(n, tau * 0.8) * boom
    return dist(crackp + bodyp + th, 2.0)


def click(d=0.03, f=3000, tau=0.004):
    n = int(SR * d)
    return bp(noise(d), f * 0.6, f * 1.6) * expdec(n, tau)


def metal(d, freqs, tau):
    n = int(SR * d)
    return sum(np.sin(2 * np.pi * f * t_(d)) * expdec(n, tau * (1 - i * 0.15)) for i, f in enumerate(freqs))


def sfx():
    save("sfx_pistol_fire", gunshot(0.25, 170, 3500, 0.045))
    pump = mix(at(click(0.06, 1800, 0.01), 0), at(click(0.06, 1200, 0.012), 0.09))
    save("sfx_shotgun_fire", mix(gunshot(0.5, 110, 2200, 0.11, crack=0.8, boom=1.2), at(pump * 0.35, 0.36)))
    save("sfx_rifle_fire", gunshot(0.16, 220, 4200, 0.03, crack=1.1, boom=0.7))
    mag_out = click(0.05, 1500, 0.01); mag_in = mix(click(0.05, 1100, 0.015), metal(0.08, [2200, 3400], 0.02) * 0.2)
    slide = mix(bp(noise(0.12), 2000, 6000) * env(int(SR * 0.12), 0.01, 0.1) * 0.5, at(click(0.04, 2500, 0.006), 0.1))
    save("sfx_reload_pistol", mix(at(mag_out, 0.05), at(mag_in, 0.6), at(slide, 0.95), np.zeros(int(SR * 1.2))))
    shells = mix(*[at(mix(click(0.05, 900, 0.01), metal(0.05, [1800], 0.01) * 0.2), 0.15 + i * 0.4) for i in range(4)])
    save("sfx_reload_shotgun", mix(shells, at(pump, 1.75), np.zeros(int(SR * 2.0))))
    save("sfx_reload_rifle", mix(at(mag_out, 0.1), at(mag_in, 0.85), at(slide, 1.4), np.zeros(int(SR * 1.8))))
    save("sfx_dryfire", click(0.05, 2200, 0.006), peak_db=-8)
    tink = lambda: metal(0.12, [4200, 5900, 7300], 0.03)
    save("sfx_shell_drop", mix(tink(), at(tink() * 0.5, 0.09), at(tink() * 0.25, 0.15)), peak_db=-10)
    save("sfx_weapon_switch", mix(bp(noise(0.12), 400, 2000) * env(int(SR * 0.12), 0.02, 0.1) * 0.5, at(click(0.05, 1800, 0.01), 0.12)))
    wh = bp(noise(0.35), 300, 3000) * np.sin(np.linspace(0, np.pi, int(SR * 0.35))) ** 2
    save("sfx_grenade_throw", wh, peak_db=-4)
    save("sfx_grenade_beep", osc(2100, 0.07, "sq") * env(int(SR * 0.07), 0.002, 0.06) * 0.6, peak_db=-6)
    for v in (1, 2):
        d = 1.8
        n = int(SR * d)
        nz = noise(d)
        boom = sweep(70 + 15 * v, 30, d) * expdec(n, 0.35)
        body = lp(nz, 900 + 300 * v) * expdec(n, 0.45)
        crack = hp(nz, 3000) * expdec(n, 0.03) * 0.6
        crackle = (R.random(n) > 0.9985) * R.uniform(-1, 1, n) * expdec(n, 0.6) * 1.5
        save(f"sfx_explosion_{v}", dist(boom * 1.4 + body + crack + lp(crackle, 4000), 1.8))
    save("sfx_barrel_hit", mix(metal(0.6, [310, 487, 822, 1290], 0.18) * 0.6, click(0.04, 1500, 0.01)))
    for v in range(1, 4):
        d = 0.16
        n = int(SR * d)
        thud = lp(noise(d), 500 + 150 * v) * expdec(n, 0.03)
        squelch = bp(noise(d), 600 + 200 * v, 2200) * expdec(n, 0.05) * 0.6
        save(f"sfx_hit_flesh_{v}", thud + squelch, peak_db=-3)
    save("sfx_hit_wall", mix(click(0.05, 4000, 0.004), hp(noise(0.12), 1500) * expdec(int(SR * 0.12), 0.03) * 0.4), peak_db=-6)
    d = 0.35
    save("sfx_gore_splat", mix(lp(noise(d), 700) * expdec(int(SR * d), 0.06),
                               bp(noise(d), 500, 1800) * expdec(int(SR * d), 0.1) * 0.7,
                               at(lp(noise(0.1), 900) * expdec(int(SR * 0.1), 0.02) * 0.5, 0.12)))

    def groan(f0, f1, d, form=(350, 900), vib=5.0, rough=0.3):
        n = int(SR * d)
        f = np.linspace(f0, f1, n) * (1 + 0.04 * np.sin(2 * np.pi * vib * t_(d)))
        ph = 2 * np.pi * np.cumsum(f) / SR
        saw = 2 * ((ph / (2 * np.pi)) % 1) - 1
        x = bp(saw, form[0], form[1]) + bp(saw, form[0] * 2.2, form[1] * 2.2) * 0.4
        x += bp(noise(d), 300, 2500) * rough
        x *= np.sin(np.linspace(0, np.pi, n)) ** 0.7
        return dist(x * 2, 2.0)

    for v, (a, b) in enumerate(((95, 78), (110, 88), (85, 100)), 1):
        save(f"sfx_walker_groan_{v}", groan(a, b, 1.2 + 0.2 * v, form=(300 + 40 * v, 800)), peak_db=-4)
    save("sfx_walker_attack", mix(groan(120, 90, 0.35, rough=0.5), at(bp(noise(0.2), 800, 4000) * expdec(int(SR * 0.2), 0.05) * 0.6, 0.15)))
    for v in (1, 2):
        save(f"sfx_runner_screech_{v}", groan(380 + v * 60, 620 + v * 80, 0.6, form=(900, 3200), vib=11, rough=0.6), peak_db=-3)
    save("sfx_tank_roar", groan(62, 48, 1.4, form=(150, 600), vib=3, rough=0.4))
    d = 0.9
    save("sfx_tank_slam", dist(sweep(80, 30, d) * expdec(int(SR * d), 0.18) * 1.5 + lp(noise(d), 700) * expdec(int(SR * d), 0.15), 1.6))
    save("sfx_enemy_emerge", mix(metal(0.4, [520, 870, 1300], 0.08) * 0.4, *[at(click(0.04, 1200, 0.01) * 0.6, i * 0.07) for i in range(5)],
                                 at(groan(100, 80, 0.6) * 0.6, 0.2)))
    for v in range(1, 4):
        save(f"sfx_enemy_death_{v}", mix(groan(130 - v * 10, 60, 0.55, rough=0.5), at(lp(noise(0.2), 400) * expdec(int(SR * 0.2), 0.04), 0.45)))
    boss_roar = mix(groan(55, 42, 2.0, form=(120, 700), vib=4, rough=0.5), groan(82, 60, 2.0, form=(200, 1200), vib=6, rough=0.2) * 0.6)
    save("sfx_boss_roar", boss_roar)
    save("sfx_boss_charge_windup", mix(groan(50, 90, 0.9, form=(150, 900), rough=0.6), at(sweep(60, 30, 0.3) * expdec(int(SR * 0.3), 0.08), 0.6)))
    d = 1.0
    save("sfx_boss_charge_impact", dist(sweep(90, 25, d) * expdec(int(SR * d), 0.2) * 1.5 + lp(noise(d), 1500) * expdec(int(SR * d), 0.18)
                                        + metal(d, [180, 290, 455], 0.3) * 0.5, 1.8))
    d = 2.0
    save("sfx_boss_slam", dist(sweep(60, 22, d) * expdec(int(SR * d), 0.4) * 1.6 + lp(noise(d), 600) * expdec(int(SR * d), 0.35), 2.0))
    save("sfx_boss_death", mix(groan(70, 30, 3.0, form=(120, 800), vib=3, rough=0.6),
                               *[at(lp(noise(0.8), 800) * expdec(int(SR * 0.8), 0.2) * 0.8, 0.8 + i * 0.5) for i in range(3)]))
    for v in (1, 2):
        save(f"sfx_player_hurt_{v}", groan(160 + 30 * v, 120, 0.22, form=(400, 1100), rough=0.25), peak_db=-3)
    save("sfx_player_death", mix(groan(170, 70, 1.0, form=(400, 1000), rough=0.3), at(lp(noise(0.2), 400) * expdec(int(SR * 0.2), 0.05), 0.9)))
    beat = lambda: sweep(70, 40, 0.15) * expdec(int(SR * 0.15), 0.05)
    save("sfx_heartbeat_low", mix(beat(), at(beat() * 0.7, 0.22), np.zeros(int(SR * 0.85))), peak_db=-3)
    d = 0.5
    hiss = bp(noise(d), 1500, 7000) * env(int(SR * d), 0.01, 0.45) * 0.5
    save("sfx_door_open", mix(hiss, lp(noise(d), 300) * env(int(SR * d), 0.05, 0.4) * 0.6, at(click(0.05, 900, 0.02), 0.42)), peak_db=-4)
    buzz = lp(osc(110, 0.14, "sq"), 1800) * env(int(SR * 0.14), 0.005, 0.0, 1.0, 0.01, 0.12)
    save("sfx_door_locked", mix(buzz, at(buzz, 0.18)), peak_db=-5)
    notes = lambda fs, step, kind="sq", dur=0.09: mix(*[at(osc(f, dur, kind) * env(int(SR * dur), 0.003, dur * 0.9) * 0.5, i * step) for i, f in enumerate(fs)])
    save("sfx_keycard_pickup", lp(notes([880, 1175, 1760], 0.07), 6000), peak_db=-4)
    save("sfx_crate_open", mix(sweep(200, 120, 0.25, "saw") * env(int(SR * 0.25), 0.05, 0.2) * 0.2, lp(noise(0.3), 1200) * expdec(int(SR * 0.3), 0.06),
                               at(metal(0.2, [700, 1100], 0.05) * 0.4, 0.2)), peak_db=-3)
    save("sfx_pickup_health", notes([660, 990], 0.08, "sin", 0.18), peak_db=-5)
    save("sfx_pickup_ammo", mix(click(0.05, 1600, 0.01), at(click(0.05, 1100, 0.012), 0.07), at(metal(0.1, [3000], 0.02) * 0.2, 0.07)), peak_db=-4)
    save("sfx_pickup_armor", mix(bp(noise(0.2), 600, 3000) * env(int(SR * 0.2), 0.01, 0.18) * 0.5, at(notes([440, 554], 0.06, "tri", 0.15), 0.05)), peak_db=-4)
    save("sfx_pickup_credit", notes([1318, 1975], 0.06, "sq", 0.1), peak_db=-8)
    d = 1.6
    f = 750 + 180 * np.sign(np.sin(2 * np.pi * 2.5 * t_(d)))
    alarm = np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR))
    save("sfx_ambush_alarm", lp(alarm, 2500) * env(int(SR * d), 0.01, 0.0, 1.0, 0.2, d - 0.25), peak_db=-5)
    save("sfx_area_clear", lp(notes([587, 740, 880, 1175], 0.09, "sq", 0.2), 5000), peak_db=-5)
    save("sfx_extraction_ready", mix(lp(notes([440, 554, 659, 880], 0.1, "sq", 0.3), 4000),
                                     at(mix(osc(440, 0.8, "tri"), osc(554, 0.8, "tri"), osc(659, 0.8, "tri")) * env(int(SR * 0.8), 0.05, 0.7) * 0.25, 0.4)), peak_db=-4)
    save("sfx_ui_hover", osc(2600, 0.025, "sin") * expdec(int(SR * 0.025), 0.006), peak_db=-14)
    save("sfx_ui_click", mix(click(0.04, 2000, 0.006), osc(900, 0.04, "sq") * expdec(int(SR * 0.04), 0.008) * 0.3), peak_db=-8)
    save("sfx_ui_buy", mix(notes([1046, 1318, 1568], 0.05, "sq", 0.12), at(metal(0.3, [2637, 3951], 0.08) * 0.3, 0.12)), peak_db=-6)
    save("sfx_ui_error", lp(osc(140, 0.18, "sq"), 1500) * env(int(SR * 0.18), 0.005, 0.0, 1.0, 0.03, 0.14), peak_db=-8)
    save("sfx_ui_count_tick", osc(1800, 0.02, "sq") * expdec(int(SR * 0.02), 0.004), peak_db=-14)


# ====================================================================== MUSIK
def midi(n):
    return 440.0 * 2 ** ((n - 69) / 12)


class Song:
    def __init__(self, bpm, bars, tail=2.0):
        self.bpm, self.bars = bpm, bars
        self.beat = 60.0 / bpm
        self.len = self.beat * 4 * bars
        self.buf = np.zeros(int(SR * (self.len + tail)))

    def add(self, x, beat_pos, gain=1.0):
        i = int(beat_pos * self.beat * SR)
        j = min(len(self.buf), i + len(x))
        self.buf[i:j] += x[: j - i] * gain

    def render(self):
        # bungkus ekor ke awal supaya loop mulus
        L = int(SR * self.len)
        out = self.buf[:L].copy()
        tail = self.buf[L:]
        out[: len(tail)] += tail
        return out


def inst_bass(f, d, cut=600, k=1.5):
    x = osc(f, d, "saw") + osc(f * 0.5, d, "sq") * 0.5
    return dist(lp(x, cut), k) * env(int(SR * d), 0.005, d * 0.6, 0.6, 0.05, d * 0.3)


def inst_pad(fs, d, cut=1400):
    x = sum(osc(f, d, "saw", dt) for f in fs for dt in (-0.004, 0.004))
    return lp(x, cut) * env(int(SR * d), d * 0.25, d * 0.3, 0.7, d * 0.3, d * 0.2) / len(fs)


def inst_pluck(f, d=0.4, kind="sq", cut=3000):
    return lp(osc(f, d, kind), cut) * expdec(int(SR * d), d * 0.25)


def kick(d=0.35):
    return sweep(160, 42, d, curve=0.3) * expdec(int(SR * d), 0.09) * 1.3


def snare(d=0.25):
    return (bp(noise(d), 1200, 7000) * expdec(int(SR * d), 0.06) + osc(190, d) * expdec(int(SR * d), 0.03) * 0.6) * 0.8


def hat(d=0.05, open_=False):
    d = 0.25 if open_ else d
    return hp(noise(d), 7000) * expdec(int(SR * d), 0.07 if open_ else 0.012) * 0.4


CH = {  # akor (midi)
    "Dm": [50, 53, 57], "Bb": [46, 50, 53], "Gm": [43, 46, 50], "A": [45, 49, 52], "F": [41, 45, 48],
    "C": [48, 52, 55], "Eb": [51, 55, 58], "D": [50, 54, 57], "G": [43, 47, 50],
}


def music():
    # --- menu: gelap, lambat
    s = Song(70, 8)
    prog = ["Dm", "Dm", "Bb", "Bb", "Gm", "Gm", "A", "A"]
    for bar, c in enumerate(prog):
        s.add(inst_pad([midi(n + 12) for n in CH[c]], s.beat * 4 + 0.6, 1100), bar * 4, 0.6)
        s.add(inst_bass(midi(CH[c][0] - 12), s.beat * 4, 350, 1.2), bar * 4, 0.35)
        for k in range(8):
            n = CH[c][[0, 1, 2, 1][k % 4]] + 24
            s.add(inst_pluck(midi(n), 0.5, "tri", 2500), bar * 4 + k * 0.5, 0.18 if k % 2 == 0 else 0.1)
    save("mus_menu", s.render(), peak_db=-3)

    # --- armory: tegang, berdetak
    s = Song(90, 8)
    prog = ["Dm", "F", "C", "A"] * 2
    for bar, c in enumerate(prog):
        s.add(inst_pad([midi(n + 12) for n in CH[c]], s.beat * 4 + 0.4, 900), bar * 4, 0.45)
        for k in range(8):
            s.add(inst_bass(midi(CH[c][0] - 12), s.beat * 0.45, 500), bar * 4 + k * 0.5, 0.35 if k % 2 == 0 else 0.22)
        for k in range(16):
            s.add(hat(), bar * 4 + k * 0.25, 0.25 if k % 4 == 2 else 0.12)
        s.add(inst_pluck(midi(CH[c][2] + 24), 0.6, "sq", 1800), bar * 4 + 3.5, 0.12)
    save("mus_armory", s.render(), peak_db=-3)

    # --- mission (eksplorasi) dan combat (lapisan perkusi), 100 BPM, 16 bar, panjang sama
    bars = 16
    prog = ["Dm", "Dm", "Bb", "Bb", "Gm", "Gm", "A", "A"] * 2
    s = Song(100, bars)
    for bar, c in enumerate(prog):
        s.add(inst_pad([midi(n) for n in CH[c]], s.beat * 4 + 0.5, 700), bar * 4, 0.5)
        for k in range(4):
            s.add(inst_bass(midi(38 if c != "A" else 33), s.beat * 0.8, 260, 2.0), bar * 4 + k, 0.45 if k == 0 else 0.25)
        if bar % 2 == 1:
            s.add(inst_pluck(midi(CH[c][1] + 24), 1.2, "tri", 1500), bar * 4 + 2.5, 0.12)
    mission = s.render()
    save("mus_mission", mission, peak_db=-4)
    s = Song(100, bars)
    riff = [0, 0, 12, 0, 3, 0, 1, 0, 0, 0, 12, 0, 5, 3, 1, 0]
    for bar, c in enumerate(prog):
        root = 38 if c in ("Dm",) else (34 if c == "Bb" else (31 if c == "Gm" else 33))
        for k in (0, 1.5, 2, 3.5) if bar % 4 != 3 else (0, 0.75, 1.5, 2, 2.5, 3, 3.5):
            s.add(kick(), bar * 4 + k, 0.9)
        for k in (1, 3):
            s.add(snare(), bar * 4 + k, 0.7)
        for k in range(8):
            s.add(hat(open_=(k == 7)), bar * 4 + k * 0.5, 0.5)
        for k in range(16):
            n = root + riff[k]
            s.add(inst_bass(midi(n), s.beat * 0.22, 900, 3.0), bar * 4 + k * 0.25, 0.35)
    save("mus_combat", s.render(), peak_db=-3)

    # --- boss: cepat, berat (frigian)
    s = Song(140, 16)
    riff = [0, 0, 1, 0, 3, 0, 1, 0, 0, 0, 6, 5, 3, 1, 0, 1]
    stab_prog = ["Dm", "Eb", "Dm", "C"] * 4
    for bar in range(16):
        for k in (0, 0.75, 1.5, 2, 2.75, 3.5):
            s.add(kick(0.25), bar * 4 + k, 1.0)
        for k in (1, 3):
            s.add(snare(), bar * 4 + k, 0.85)
        for k in range(16):
            s.add(hat(), bar * 4 + k * 0.25, 0.35 if k % 2 == 0 else 0.2)
            s.add(inst_bass(midi(26 + riff[k] + (12 if bar % 4 == 3 and k > 11 else 0)), s.beat * 0.24, 1400, 4.0), bar * 4 + k * 0.25, 0.4)
        c = stab_prog[bar]
        s.add(dist(inst_pad([midi(n + 12) for n in CH[c]], s.beat * 0.6, 3000), 2.0), bar * 4, 0.35)
        s.add(dist(inst_pad([midi(n + 12) for n in CH[c]], s.beat * 0.6, 3000), 2.0), bar * 4 + 2.5, 0.3)
        if bar >= 8:
            for k in range(4):
                s.add(inst_pluck(midi(62 + riff[(k * 3 + bar) % 16]), 0.25, "sq", 3500), bar * 4 + k + 0.5, 0.12)
    save("mus_boss", s.render(), peak_db=-3)

    # --- jingle menang / kalah
    s = Song(110, 3, tail=1.5)
    for i, n in enumerate([62, 66, 69, 74, 78, 81]):
        s.add(inst_pluck(midi(n), 0.5, "sq", 4000), i * 0.5, 0.3)
    s.add(inst_pad([midi(n + 12) for n in CH["D"]], s.beat * 6, 2500), 3, 0.6)
    s.add(inst_pad([midi(n + 12) for n in CH["G"]], s.beat * 3, 2500), 3, 0.2)
    s.add(kick(), 3, 0.6)
    x = s.buf.copy(); save("mus_victory", x[: int(SR * 6.5)], peak_db=-3, fade=0.5)
    s = Song(70, 2, tail=2.0)
    for i, n in enumerate([62, 61, 58, 57]):
        s.add(inst_pluck(midi(n), 0.9, "tri", 2000), i * 1.0, 0.35)
    s.add(inst_pad([midi(n) for n in CH["Dm"]], s.beat * 5, 800), 3, 0.6)
    s.add(inst_bass(midi(26), s.beat * 5, 200), 3, 0.6)
    x = s.buf.copy(); save("mus_gameover", x[: int(SR * 6.0)], peak_db=-3, fade=0.8)

    # --- ambience fasilitas (loop 30 dtk)
    d = 30.0
    n = int(SR * d)
    tt = t_(d)
    hum = (np.sin(2 * np.pi * 50 * tt) + 0.5 * np.sin(2 * np.pi * 100 * tt) + 0.2 * np.sin(2 * np.pi * 150.5 * tt)) * 0.25
    air = lp(noise(d), 400) * 0.6
    amb = hum * (0.8 + 0.2 * np.sin(2 * np.pi * 0.1 * tt)) + air
    for k in range(14):
        p = R.uniform(0.5, d - 1)
        drip = osc(R.uniform(900, 1600), 0.15) * expdec(int(SR * 0.15), 0.02) * 0.25
        amb += at(drip, p, d)
    for p in (8.0, 22.0):
        f = 600 + 150 * np.sign(np.sin(2 * np.pi * 1.5 * t_(2.5)))
        far = lp(np.sign(np.sin(2 * np.pi * np.cumsum(f) / SR)), 900) * np.sin(np.linspace(0, np.pi, int(SR * 2.5))) * 0.08
        amb += at(far, p, d)
    x = int(SR * 1.0)  # crossfade ujung loop
    amb[:x] = amb[:x] * np.linspace(0, 1, x) + amb[-x:] * np.linspace(1, 0, x)
    save("amb_facility", amb[:-x], peak_db=-6, fade=0)


if __name__ == "__main__":
    sfx()
    music()
    fs = sorted(os.listdir(OUT))
    print(len(fs), "file audio;", sum(os.path.getsize(os.path.join(OUT, f)) for f in fs) // 1024, "KB")
