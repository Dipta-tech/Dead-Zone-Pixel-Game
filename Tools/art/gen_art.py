"""Hasilkan semua sprite DEAD ZONE + file .meta Unity (sudah di-slice) + FontData.cs.

Aturan sheet: satu PNG = satu baris frame persegi (ukuran frame = tinggi gambar).
Sprite di dalam sheet bernama <nama>_<indeks>. PNG 'single' adalah satu sprite utuh.
"""
import hashlib, os, sys
from PIL import Image
from art_lib import *
import art_chars as ch
import art_world as wd
import art_fx as fx

OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/dz/out/Assets/DeadZone/Resources/Art"
os.makedirs(OUT, exist_ok=True)
written = []


def guid(name):
    return hashlib.md5(("deadzone-art-" + name).encode()).hexdigest()


def meta_common(name, sprite_mode, border=(0, 0, 0, 0)):
    return f"""fileFormatVersion: 2
guid: {guid(name)}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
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
  maxTextureSize: 2048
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
  spriteMode: {sprite_mode}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 16
  spriteBorder: {{x: {border[0]}, y: {border[1]}, z: {border[2]}, w: {border[3]}}}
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
    maxTextureSize: 2048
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
"""


def sprite_entry(sname, x, y, w, h, iid):
    sid = hashlib.md5(("sid-" + sname).encode()).hexdigest()
    return f"""    - serializedVersion: 2
      name: {sname}
      rect:
        serializedVersion: 2
        x: {x}
        y: {y}
        width: {w}
        height: {h}
      alignment: 0
      pivot: {{x: 0.5, y: 0.5}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: -1
      bones: []
      spriteID: {sid}
      internalID: {iid}
      vertices: []
      indices:
      edges: []
      weights: []
"""


TAIL = """  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def save_strip(name, frames, snap=True):
    im = strip(frames)
    if snap:
        im = snap_palette(im)
    im.save(os.path.join(OUT, name + ".png"))
    s = frames[0].h
    n = len(frames)
    base = int(hashlib.md5(name.encode()).hexdigest()[:8], 16) % 100000000 * 100 + 21300000000
    entries, table = "", ""
    for i in range(n):
        sname = f"{name}_{i}"
        entries += sprite_entry(sname, i * s, 0, s, s, base + i)
        table += f"      {sname}: {base + i}\n"
    meta = meta_common(name, 2) + "  spriteSheet:\n    serializedVersion: 2\n    sprites:\n" + entries + \
        "    outline: []\n    customData: \n    physicsShape: []\n    bones: []\n    spriteID: \n    internalID: 0\n" \
        "    vertices: []\n    indices: \n    edges: []\n    weights: []\n    secondaryTextures: []\n" \
        "    spriteCustomMetadata:\n      entries: []\n    nameFileIdTable:\n" + table + TAIL
    open(os.path.join(OUT, name + ".png.meta"), "w").write(meta)
    written.append((name, s, n))


def save_single(name, img, border=(0, 0, 0, 0)):
    img.save(os.path.join(OUT, name + ".png"))
    meta = meta_common(name, 1, border) + "  spriteSheet:\n    serializedVersion: 2\n    sprites: []\n" \
        "    outline: []\n    customData: \n    physicsShape: []\n    bones: []\n    spriteID: 5e97eb03825dee720800000000000000\n" \
        "    internalID: 0\n    vertices: []\n    indices: \n    edges: []\n    weights: []\n    secondaryTextures: []\n" \
        "    spriteCustomMetadata:\n      entries: []\n    nameFileIdTable: {}\n" + TAIL
    open(os.path.join(OUT, name + ".png.meta"), "w").write(meta)
    written.append((name, img.width, 1))


# --- karakter
for w in ("pistol", "shotgun", "rifle"):
    for anim, fr in ch.player_sheets(w).items():
        save_strip(f"player_{w}_{anim}", fr)
save_strip("player_death", ch.player_death())
for prefix, sheets in (("walker", ch.walker_sheets()), ("runner", ch.runner_sheets()),
                       ("tank", ch.tank_sheets()), ("boss", ch.boss_sheets())):
    for anim, fr in sheets.items():
        save_strip(f"{prefix}_{anim}", fr)

# --- dunia
for th in ("facility", "lab", "reactor"):
    save_strip(f"floor_{th}", wd.floor_tiles(th))
    save_strip(f"cover_{th}", wd.cover_tiles(th))
save_strip("walls", wd.wall_tiles())
save_strip("shadow", wd.shadow_tiles(), snap=False)
save_strip("door", wd.door_tiles())
save_strip("vent", [wd.vent_tile()])
save_strip("extraction", wd.extraction())
save_strip("barrel", wd.barrel())
save_strip("crate", wd.crate())
save_strip("pickups", wd.pickups())
save_strip("decor", wd.decor())

# --- efek
save_strip("muzzle_pistol", fx.muzzle(16, 3, (0, -25, 25)))
save_strip("muzzle_shotgun", fx.muzzle(24, 3, (0, -14, 14, -28, 28)))
save_strip("muzzle_rifle", fx.muzzle(16, 2, (0, -20, 20)))
save_strip("explosion", fx.explosion())
save_strip("blood_hit", fx.blood_hit())
save_strip("blood_small", fx.blood_decals(16, 6, 200))
save_strip("blood_big", fx.blood_decals(32, 3, 300))
save_strip("scorch", fx.scorch())
save_strip("shells", fx.shells())
save_strip("dust", fx.dust())
save_strip("emerge", fx.emerge())
save_strip("telegraph", fx.telegraphs(), snap=False)
save_strip("glow", [fx.glow()], snap=False)
save_strip("grenade", fx.grenade())
save_strip("pixel", [fx.pixel()], snap=False)

# --- UI
save_strip("crosshair", fx.crosshair())
save_strip("arrow", [fx.arrow()])
save_strip("weapon_icons", fx.weapon_icons())
save_strip("font", fx.font(), snap=False)
save_single("panel", fx.panel(METAL, (0x0D, 0x0F, 0x14, 200)).img(), (4, 4, 4, 4))
save_single("button", fx.panel(FLOOR, WALL).img(), (4, 4, 4, 4))
save_single("button_hover", fx.panel(AMB, FLOOR_D).img(), (4, 4, 4, 4))
save_single("button_disabled", fx.panel(WALL, WALL_D).img(), (4, 4, 4, 4))
save_single("logo", fx.logo().img())


# --- latar menu: potongan fasilitas gelap dengan zombie
def menu_bg():
    W, H = 320, 180
    im = Image.new("RGBA", (W, H), VOID)
    floors = [f.img() for f in wd.floor_tiles("facility")]
    walls = [f.img() for f in wd.wall_tiles()]
    g = rng(77)
    grid = [[0] * 20 for _ in range(12)]
    for x in range(20):
        grid[0][x] = grid[11][x] = 1
    for y in range(12):
        grid[y][0] = grid[y][19] = 1
    for y in range(4, 8):
        grid[y][19] = 0
    for y in range(12):
        for x in range(20):
            if grid[y][x]:
                m = 0
                for bit, (dx, dy) in ((1, (0, -1)), (2, (1, 0)), (4, (0, 1)), (8, (-1, 0))):
                    nx, ny = x + dx, y + dy
                    if not (0 <= nx < 20 and 0 <= ny < 12) or grid[ny][nx]:
                        m |= bit
                im.alpha_composite(walls[m], (x * 16, y * 16 - 4))
            else:
                v = 0 if g.random() < 0.85 else int(g.choice([1, 3, 5, 6, 7]))
                im.alpha_composite(floors[v], (x * 16, y * 16 - 4))
    for d in fx.blood_decals(32, 3, 900) + fx.blood_decals(16, 6, 950):
        im.alpha_composite(d.img(), (int(g.integers(20, 280)), int(g.integers(20, 140))))
    corpse = ch.walker_sheets()["death"][-1].img()
    im.alpha_composite(corpse, (60, 110)); im.alpha_composite(corpse.rotate(140), (210, 40))
    for i, (x, y) in enumerate(((230, 80), (255, 110), (200, 120), (270, 60), (150, 90))):
        fr = ch.walker_sheets()["walk"][i % 4] if i != 3 else ch.runner_sheets()["run"][0]
        im.alpha_composite(fr.img().rotate(180 + g.integers(-20, 20), resample=Image.NEAREST), (x, y))
    im.alpha_composite(ch.tank_sheets()["walk"][0].img().rotate(180, resample=Image.NEAREST), (285, 62))
    im = snap_palette(im)
    # vinyet gelap
    import numpy as np
    a = np.array(im).astype(np.float32)
    yy, xx = np.mgrid[0:H, 0:W]
    d = np.sqrt(((xx - W * 0.62) / (W * 0.6)) ** 2 + ((yy - H * 0.5) / (H * 0.65)) ** 2)
    k = np.clip(1.15 - d, 0.12, 0.75)
    a[:, :, :3] *= k[:, :, None]
    a[:, :, 3] = 255
    return Image.fromarray(a.astype(np.uint8), "RGBA")


save_single("menu_bg", menu_bg())

# --- data font untuk C#
widths = [len(fx.GLYPHS[c][0]) for c in fx.FONT_CHARS]
esc = fx.FONT_CHARS.replace("\\", "\\\\").replace('"', '\\"')
cs = ("// Dibuat otomatis oleh Tools/art/gen_art.py — jangan diedit manual.\n"
      "namespace DeadZone\n{\n    public static class FontData\n    {\n"
      f"        public const string Chars = \"{esc}\";\n"
      f"        public static readonly int[] Widths = {{ {', '.join(map(str, widths))} }};\n"
      "    }\n}\n")
cs_path = os.environ.get("FONTDATA_OUT")
if cs_path:
    open(cs_path, "w").write(cs)

print(f"{len(written)} file sprite ditulis ke {OUT}")
