# AI-assisted: Claude Code, 22.11.2026, palace decor batch 9 (clothes rack with robes and veils, writing desk, wardrobe, chest of drawers, brass lanterns, incense burner) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch9.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# Same pack language (decor_common.py). Lantern glass is material slot 1 "M_Decor_LanternGlow" (emissive URP material in Unity).
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import decor_common as dc
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

GLOW = dc.GLASS_ZONE   # zone of glowing glass faces
# zones: 0 wood, 1 wood alt / panels, 2 gold, 3 cloth A, 4 cloth B, 5 cloth C, 6 brass, 7 iron, 8 paper, 9 dark (ink)
ZONES = {0: "wood", 1: "wood_lite", 2: "gold", 3: "red", 4: "teal", 5: "cream", 6: "brass", 7: "iron", 8: "linen", 9: "wood", GLOW: "glow"}
ZONES_LITE = {**ZONES, 0: "wood_lite", 1: "wood"}
ZONES_RED = {**ZONES, 0: "wood_red", 1: "wood_lite"}

# ---------------------------------------------------------------- clothes rack
def robe(bm, z, x, y, top, length, width, sleeves=True):
    """A robe on a hanger: flat silhouette with flared hem and sleeves, slightly folded."""
    w = width / 2
    outline = [(-w * 1.25, top - length), (w * 1.25, top - length), (w, top - length * 0.55)]
    if sleeves:
        outline += [(w * 1.35, top - length * 0.45), (w * 1.5, top - 0.12), (w * 1.05, top - 0.02)]
    outline += [(w * 0.35, top), (-w * 0.35, top)]
    if sleeves:
        outline += [(-w * 1.05, top - 0.02), (-w * 1.5, top - 0.12), (-w * 1.35, top - length * 0.45)]
    outline += [(-w, top - length * 0.55)]
    dc.prism(bm, z, [(px + x, pz) for px, pz in outline], y - 0.035, y + 0.035)
    for k in (-0.5, 0.0, 0.5):                                                              # folds
        dc.bar(bm, z, (x + k * w, top - length + 0.02), (x + k * w * 0.6, top - length * 0.5), y - 0.04, 0.03, 0.01)
    dc.box(bm, 2, (x, y - 0.037, top - length * 0.35), (width * 0.9, 0.006, 0.03))           # gold sash
    dc.rod(bm, 1, (x - w * 0.9, y, top + 0.01), (x + w * 0.9, y, top + 0.01), 0.012, sides=6)  # hanger
    dc.rod(bm, 7, (x, y, top + 0.01), (x, y, top + 0.09), 0.005, sides=4)                     # hook

def veil(bm, z, x, y, top, length):
    dc.prism(bm, z, [(x - 0.12, top - length), (x + 0.12, top - length + 0.06), (x + 0.1, top), (x - 0.1, top)], y - 0.008, y + 0.008)
    dc.box(bm, 2, (x, y - 0.01, top - length + 0.04), (0.24, 0.004, 0.015))
    dc.rod(bm, 7, (x, y, top), (x, y, top + 0.08), 0.005, sides=4)

def clothes_rack(dressed):
    bm = dc.new_mesh()
    W, H = 1.5, 1.85
    for sx in (-1, 1):
        x = sx * W / 2
        dc.lathe(bm, 0, (x, 0, 0.06), [(0, 0.03), (0.1, 0.025), (H - 0.1, 0.022), (H - 0.06, 0.03)], sides=8)
        dc.box(bm, 0, (x, 0, 0.03), (0.08, 0.55, 0.06), bevel=0.01)
        for sy in (-1, 1):
            dc.dome(bm, 0, (x, sy * 0.27, 0.0), (0, 0, 1), 0.035, 0.03, sides=6)
        dc.finial(bm, 2, (x, 0, H), 0.035)
    dc.rod(bm, 0, (-W / 2, 0, H - 0.08), (W / 2, 0, H - 0.08), 0.02, sides=8)
    dc.rod(bm, 0, (-W / 2, 0, 0.25), (W / 2, 0, 0.25), 0.018, sides=8)
    if dressed:
        top = H - 0.17
        robe(bm, 3, -0.45, 0.0, top, 1.3, 0.38)
        veil(bm, 5, -0.12, 0.0, top + 0.02, 1.1)
        robe(bm, 4, 0.18, 0.02, top, 1.25, 0.36)
        veil(bm, 3, 0.48, 0.0, top + 0.02, 0.95)
        robe(bm, 5, 0.62, -0.02, top, 1.15, 0.3, sleeves=False)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

# ---------------------------------------------------------------- writing desk
def writing_desk(dressed):
    bm = dc.new_mesh()
    W, D, H = 1.1, 0.6, 0.76
    dc.box(bm, 0, (0, 0, H - 0.02), (W, D, 0.04), bevel=0.01)                                   # top
    dc.box(bm, 1, (0, 0.18, H + 0.07), (W - 0.1, 0.22, 0.14), bevel=0.01)                       # back cubby
    for x in (-0.3, 0.0, 0.3):
        dc.box(bm, 0, (x, 0.18, H + 0.07), (0.015, 0.22, 0.14))
    dc.prism(bm, 1, [(x * 0.9, z + H + 0.14) for x, z in dc.arch_outline(W / 2 - 0.05, 0.0, 0.05, 0.14)], 0.27, 0.29)  # arch crest
    for sx in (-1, 1):
        dc.box(bm, 0, (sx * (W / 2 - 0.16), -0.02, H / 2 - 0.02), (0.3, D - 0.06, H - 0.08), bevel=0.01)  # drawer pedestals
        for k in range(3):
            z = 0.12 + k * 0.21
            dc.box(bm, 1, (sx * (W / 2 - 0.16), -D / 2 + 0.01, z), (0.26, 0.02, 0.17), bevel=0.006)
            dc.dome(bm, 2, (sx * (W / 2 - 0.16), -D / 2 - 0.002, z), (0, -1, 0), 0.016, 0.014, sides=6)
    dc.box(bm, 2, (0, -D / 2 - 0.003, H - 0.02), (W - 0.02, 0.006, 0.012))
    if dressed:
        for i, (x, y, r) in enumerate(((-0.28, -0.05, 15), (-0.18, 0.02, -10), (0.32, 0.16, 80))):
            rot = Matrix.Rotation(math.radians(90), 3, "Y") @ Matrix.Rotation(math.radians(r), 3, "X")
            dc.lathe(bm, 8, (x, y, H + 0.03), [(-0.15, 0.025), (0.15, 0.025)], sides=8, matrix=rot)        # scrolls
            dc.lathe(bm, 2, (x, y, H + 0.03), [(-0.17, 0.012), (-0.15, 0.012)], sides=6, matrix=rot)
        dc.box(bm, 8, (0.12, -0.08, H + 0.003), (0.3, 0.22, 0.004))                                       # open page
        dc.lathe(bm, 9, (0.35, -0.12, H), [(0, 0.03), (0.04, 0.035), (0.05, 0.02), (0.06, 0.014)], sides=8)  # inkwell
        dc.rod(bm, 5, (0.35, -0.12, H + 0.05), (0.42, -0.06, H + 0.24), 0.006, sides=4)                   # quill
        dc.box(bm, 6, (-0.32, 0.18, H + 0.17), (0.1, 0.08, 0.04))                                         # seal box
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

# ---------------------------------------------------------------- wardrobe and chest of drawers
def wardrobe():
    bm = dc.new_mesh()
    W, D, H = 1.2, 0.55, 2.1
    dc.box(bm, 0, (0, 0, H / 2 + 0.04), (W, D, H - 0.08), bevel=0.015)
    dc.box(bm, 0, (0, 0, H + 0.02), (W + 0.08, D + 0.06, 0.08), bevel=0.012)                    # cornice
    dc.prism(bm, 1, [(x, z + H + 0.06) for x, z in dc.arch_outline(W / 2, 0.0, 0.05, 0.25)], -D / 2 + 0.02, -D / 2 + 0.05)
    dc.finial(bm, 2, (0, -D / 2 + 0.035, H + 0.31), 0.035)
    for sx in (-1, 1):
        dc.dome(bm, 0, (sx * (W / 2 - 0.06), -D / 2 + 0.06, 0.04), (0, 0, -1), 0.05, 0.04, sides=6)
        dc.dome(bm, 0, (sx * (W / 2 - 0.06), D / 2 - 0.06, 0.04), (0, 0, -1), 0.05, 0.04, sides=6)
        x = sx * W / 4
        dc.box(bm, 1, (x, -D / 2 - 0.005, H / 2 + 0.05), (W / 2 - 0.04, 0.015, H - 0.25), bevel=0.006)   # doors
        dc.prism(bm, 0, [(px * 0.7 + x, pz) for px, pz in dc.arch_outline(W / 4 - 0.06, 0.3, 1.55, 1.85)], -D / 2 - 0.02, -D / 2 - 0.012)
        dc.band(bm, 2, [(px * 0.7 + x, pz) for px, pz in dc.arch_outline(W / 4 - 0.08, 0.34, 1.53, 1.8)], -D / 2 - 0.024, 0.012, 0.008)
        dc.dome(bm, 2, (sx * 0.04, -D / 2 - 0.02, 1.0), (0, -1, 0), 0.02, 0.02, sides=6)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

def drawers():
    bm = dc.new_mesh()
    W, D, H = 1.0, 0.5, 0.88
    dc.box(bm, 0, (0, 0, H / 2 + 0.04), (W, D, H - 0.08), bevel=0.015)
    dc.box(bm, 0, (0, 0, H + 0.015), (W + 0.05, D + 0.04, 0.03), bevel=0.01)
    for k in range(3):
        z = 0.2 + k * 0.24
        dc.box(bm, 1, (0, -D / 2 - 0.006, z), (W - 0.1, 0.015, 0.2), bevel=0.006)
        dc.prism(bm, 2, [(px, pz + z - 0.05) for px, pz in dc.arch_outline(0.06, 0.0, 0.05, 0.09)], -D / 2 - 0.018, -D / 2 - 0.012)
        for sx in (-1, 1):
            dc.dome(bm, 2, (sx * 0.28, -D / 2 - 0.016, z), (0, -1, 0), 0.016, 0.014, sides=6)
    for sx in (-1, 1):
        for sy in (-1, 1):
            dc.lathe(bm, 0, (sx * (W / 2 - 0.06), sy * (D / 2 - 0.06), 0), [(0, 0.035), (0.03, 0.04), (0.05, 0.03)], sides=8)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

# ---------------------------------------------------------------- lanterns
def lantern_body(bm, at, r, h):
    """Hexagonal brass lantern: glowing glass panels, brass ribs, pierced cap, base."""
    x, y, z = at
    sides = 6
    dc.lathe(bm, 6, (x, y, z), [(0, r * 0.7), (0.03, r * 1.05), (0.05, r)], sides=sides)                   # base
    dc.lathe(bm, GLOW, (x, y, z + 0.05), [(0, r * 0.92), (h * 0.5, r * 0.98), (h, r * 0.85)], sides=sides, caps=False)
    for i in range(sides):
        a = 2 * math.pi * i / sides
        dc.rod(bm, 6, (x + math.cos(a) * r, y + math.sin(a) * r, z + 0.05), (x + math.cos(a) * r * 0.9, y + math.sin(a) * r * 0.9, z + 0.05 + h), 0.008, sides=4)
    dc.lathe(bm, 6, (x, y, z + 0.05 + h), [(0, r * 1.05), (0.02, r * 1.05), (h * 0.35, r * 0.45), (h * 0.5, r * 0.15), (h * 0.55, 0.0)], sides=sides)  # cap
    for i in range(sides):
        a = 2 * math.pi * (i + 0.5) / sides
        dc.dome(bm, GLOW, (x + math.cos(a) * r * 0.78, y + math.sin(a) * r * 0.78, z + 0.05 + h + h * 0.12), (math.cos(a), math.sin(a), 0.6), 0.012, 0.004, sides=4)
    return z + 0.05 + h + h * 0.55

def lantern_hanging():
    bm = dc.new_mesh()
    top = lantern_body(bm, (0, 0, 0.0), 0.13, 0.3)
    dc.finial(bm, 6, (0, 0, -0.06), 0.035)
    # ring and a chain up to the ceiling hook
    dc.band(bm, 6, dc.circle(0.03, top + 0.04, 8), 0.0, 0.008, 0.008)
    for k in range(6):
        zz = top + 0.08 + k * 0.08
        rot = Matrix.Rotation(math.radians(90 * (k % 2)), 4, "Z")
        dc.band(bm, 7, dc.circle(0.025, 0.0, 6), 0.0, 0.006, 0.006) if False else None
        dc.box(bm, 7, (0, 0, zz), (0.012, 0.012, 0.07) if k % 2 else (0.05, 0.012, 0.012))
    dc.lathe(bm, 6, (0, 0, top + 0.6), [(0, 0.02), (0.02, 0.06), (0.03, 0.06), (0.04, 0.0)], sides=8)    # ceiling rose
    dc.finish(bm)
    dc.floor_to_zero(bm)
    return bm

def lantern_standing():
    bm = dc.new_mesh()
    dc.lathe(bm, 6, (0, 0, 0), [(0, 0.16), (0.03, 0.17), (0.05, 0.12), (0.08, 0.05), (0.85, 0.03), (0.9, 0.06), (0.95, 0.12)], sides=8)
    lantern_body(bm, (0, 0, 0.95), 0.15, 0.36)
    dc.finish(bm)
    return bm

def lantern_table():
    bm = dc.new_mesh()
    top = lantern_body(bm, (0, 0, 0.0), 0.08, 0.18)
    dc.band(bm, 6, [(x, z) for x, z in dc.circle(0.06, top + 0.03, 10) if z > top + 0.02], 0.0, 0.008, 0.008, closed=False)
    dc.finish(bm)
    return bm

def incense_burner():
    bm = dc.new_mesh()
    for i in range(3):
        a = 2 * math.pi * i / 3
        dc.rod(bm, 6, (math.cos(a) * 0.08, math.sin(a) * 0.08, 0.0), (math.cos(a) * 0.05, math.sin(a) * 0.05, 0.07), 0.01, sides=6)
    dc.lathe(bm, 6, (0, 0, 0.06), [(0, 0.03), (0.02, 0.09), (0.07, 0.11), (0.09, 0.1)], sides=12)                         # bowl
    dc.lathe(bm, 2, (0, 0, 0.15), [(0, 0.1), (0.05, 0.085), (0.11, 0.045), (0.14, 0.02), (0.15, 0.0)], sides=12)       # domed lid
    for i in range(8):
        a = 2 * math.pi * i / 8
        dc.dome(bm, 9, (math.cos(a) * 0.075, math.sin(a) * 0.075, 0.205), (math.cos(a), math.sin(a), 1.2), 0.01, 0.003, sides=4)  # piercings
    dc.finial(bm, 2, (0, 0, 0.29), 0.02)
    dc.finish(bm)
    return bm

dc.reset_scene()
glow = dc.extra_material("M_Decor_LanternGlow", (1.0, 0.72, 0.35, 1), emission=3.0)
pieces = [
    ("ClothesRack", clothes_rack(False), ZONES, None),
    ("ClothesRack_Dressed", clothes_rack(True), ZONES, None),
    ("WritingDesk", writing_desk(False), ZONES_RED, None),
    ("WritingDesk_Dressed", writing_desk(True), ZONES_RED, None),
    ("Wardrobe", wardrobe(), ZONES, None),
    ("ChestOfDrawers", drawers(), ZONES_LITE, None),
    ("Lantern_Hanging", lantern_hanging(), ZONES, glow),
    ("Lantern_Standing", lantern_standing(), ZONES, glow),
    ("Lantern_Table", lantern_table(), ZONES, glow),
    ("IncenseBurner", incense_burner(), ZONES, None),
]
objects = [dc.make_object(name, bm, zones, ATLAS, extra=extra) for name, bm, zones, extra in pieces]
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=7.0)
