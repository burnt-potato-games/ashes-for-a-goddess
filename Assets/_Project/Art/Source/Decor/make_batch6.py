# AI-assisted: Claude Code, 22.11.2026, palace decor batch 6 (benches, wall shelves, weapon racks and guards' weapons) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch6.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# Same pack language as pieces 1-5 (decor_common.py): pack palette, pointed arches, gold mouldings, plump cushions.
# Pivot at the bottom centre, width X, front toward -Y (Unity +Z), height Z; metres. Wall pieces have their back at y = 0.
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import decor_common as dc
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

# zones: 0 wood frame, 1 wood alt, 2 gold, 3 cloth, 4 cloth trim, 5 stone, 6 stone alt, 7 steel, 8 iron, 9 leather, 10 paint
WOOD_LITE = {0: "wood_lite", 1: "wood", 2: "gold", 3: "red", 4: "gold", 5: "stone", 6: "stone_alt", 7: "steel", 8: "iron", 9: "leather", 10: "red_paint"}
WOOD_DARK = {**WOOD_LITE, 0: "wood", 1: "wood_lite", 3: "greyblue", 4: "cream"}
STONE = {**WOOD_LITE, 0: "stone", 1: "stone_alt", 2: "stone_alt"}

# ---------------------------------------------------------------- benches
def bench_wood():
    bm = dc.new_mesh()
    L, D, H = 1.4, 0.42, 0.42
    dc.box(bm, 0, (0, 0, H - 0.03), (L, D, 0.06), bevel=0.012)
    dc.box(bm, 0, (0, -D / 2 + 0.02, H - 0.1), (L - 0.12, 0.03, 0.09), bevel=0.008)          # front apron
    dc.box(bm, 1, (0, -D / 2 + 0.002, H - 0.1), (L - 0.4, 0.012, 0.05))                     # inset panel
    dc.box(bm, 2, (0, -D / 2 - 0.004, H - 0.06), (L - 0.14, 0.008, 0.012))                  # gold strip
    leg = [(0, 0.03), (0.03, 0.035), (0.06, 0.024), (0.15, 0.03), (0.2, 0.022), (0.3, 0.028), (H - 0.06, 0.03)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            dc.lathe(bm, 0, (sx * (L / 2 - 0.07), sy * (D / 2 - 0.06), 0), leg, sides=8)
        dc.box(bm, 0, (sx * (L / 2 - 0.07), 0, 0.1), (0.025, D - 0.14, 0.025))
    dc.box(bm, 0, (0, 0, 0.1), (L - 0.14, 0.025, 0.025))
    for sx in (-1, 1):
        dc.cushion(bm, L / 4 - 0.02, D / 2 - 0.03, 0.06, Matrix.Translation((sx * L / 4, 0, H + 0.03)), 3, 4, buttons=((0, 0),), m=6)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

def bench_stone():
    bm = dc.new_mesh()
    L, D, H = 1.6, 0.45, 0.44
    dc.box(bm, 0, (0, 0, H - 0.04), (L, D, 0.08), bevel=0.02)                               # slab
    dc.box(bm, 1, (0, 0, H - 0.09), (L - 0.06, D - 0.05, 0.03), bevel=0.008)                # moulding
    for sx in (-1, 1):
        x = sx * (L / 2 - 0.22)
        dc.box(bm, 0, (x, 0, (H - 0.1) / 2), (0.26, D - 0.08, H - 0.1), bevel=0.015)        # support
        dc.prism(bm, 1, [(x + px * 0.6, pz) for px, pz in dc.arch_outline(0.1, 0.05, 0.2, 0.28)], -D / 2 + 0.035, -D / 2 + 0.045)
        dc.box(bm, 1, (x, 0, 0.02), (0.32, D - 0.02, 0.04), bevel=0.01)                     # foot
    dc.jitter(bm, 0.002); dc.finish(bm)
    return bm

# ---------------------------------------------------------------- wall shelves (back at y = 0, front at -Y)
def shelf(width):
    bm = dc.new_mesh()
    D = 0.24
    boards = (0.08, 0.5)
    dc.prism(bm, 1, dc.arch_outline(width / 2 - 0.03, 0.0, 0.62, 0.8), -0.02, 0.0)          # back plate with arch top
    dc.band(bm, 2, dc.arch_outline(width / 2 - 0.1, 0.58, 0.64, 0.74)[2:], -0.025, 0.014, 0.01, closed=False)
    dc.finial(bm, 2, (0, -0.01, 0.8), 0.03)
    for z in boards:
        dc.box(bm, 0, (0, -D / 2, z), (width, D, 0.035), bevel=0.008)
        dc.box(bm, 2, (0, -D - 0.003, z), (width - 0.04, 0.006, 0.012))                       # gold lip
    # side brackets (S-curve outline drawn in the depth/height plane, then turned to face sideways)
    outline = [(0.0, -0.02), (0.0, 0.56), (-0.05, 0.56), (-0.12, 0.5), (-D + 0.02, 0.48), (-D, 0.44), (-D + 0.02, 0.4),
               (-0.14, 0.36), (-0.1, 0.25), (-D + 0.03, 0.1), (-D, 0.06), (-D + 0.02, 0.03), (-0.12, -0.02)]
    for sx in (-1, 1):
        rot = Matrix.Translation((sx * (width / 2 - 0.02), 0, 0)) @ Matrix.Rotation(math.radians(-90), 4, "Z")
        dc.prism(bm, 0, outline, -0.015, 0.015, matrix=rot)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

# ---------------------------------------------------------------- weapons (upright along Z, pivot at the bottom)
def spear(length=2.1):
    bm = dc.new_mesh()
    dc.lathe(bm, 0, (0, 0, 0), [(0, 0.016), (0.03, 0.02), (0.06, 0.016), (length - 0.28, 0.016), (length - 0.27, 0.0)], sides=8)
    dc.lathe(bm, 2, (0, 0, length - 0.3), [(0, 0.022), (0.05, 0.02), (0.06, 0.012)], sides=8)          # gold collar
    blade = [(0, length - 0.26), (0.035, length - 0.18), (0.028, length - 0.08), (0, length), (-0.028, length - 0.08), (-0.035, length - 0.18)]
    dc.prism(bm, 7, blade, -0.006, 0.006)
    dc.tassel(bm, 3, 4, (0, -0.02, length - 0.3))
    dc.finish(bm)
    return bm

def scimitar():
    bm = dc.new_mesh()
    dc.lathe(bm, 9, (0, 0, 0.03), [(0, 0.017), (0.12, 0.019), (0.14, 0.015)], sides=8)                  # grip
    dc.dome(bm, 2, (0, 0, 0.035), (0, 0, -1), 0.026, 0.035, sides=8)                                     # pommel
    dc.box(bm, 2, (0, 0, 0.18), (0.16, 0.03, 0.025), bevel=0.006)                                        # guard
    pts_out, pts_in = [], []
    n = 10
    for i in range(n + 1):
        t = i / n
        x = 0.16 * t * t
        z = 0.19 + 0.72 * t
        w = 0.045 * (1 - t) + 0.01 + (0.02 if 0.6 < t < 0.85 else 0)
        pts_out.append((x + w, z))
        pts_in.append((x - 0.012, z))
    blade = pts_in + list(reversed(pts_out))
    dc.prism(bm, 7, blade, -0.005, 0.005)
    dc.finish(bm)
    return bm

def shield():
    bm = dc.new_mesh()
    R = 0.34
    face = [(0, 0.0), (0.04, 0.0), (R * 0.6, 0.02), (R - 0.02, 0.045), (R, 0.06), (R, 0.075), (R - 0.03, 0.075), (0.05, 0.06), (0, 0.06)]
    rot = Matrix.Rotation(math.radians(90), 3, "X")                        # face points to -Y
    dc.lathe(bm, 10, (0, 0.03, R), [(z, r) for r, z in face if r < R - 0.025] + [(0.075, 0.0)], sides=20, matrix=rot)
    dc.lathe(bm, 8, (0, 0.03, R), [(0.0, R - 0.03), (0.0, R), (0.075, R + 0.005), (0.075, R - 0.03)], sides=20, matrix=rot)  # iron rim
    dc.dome(bm, 2, (0, -0.035, R), (0, -1, 0), 0.08, 0.06, sides=12)                                      # boss
    for i in range(8):
        a = 2 * math.pi * i / 8
        dc.dome(bm, 2, (math.cos(a) * (R - 0.06), -0.03, R + math.sin(a) * (R - 0.06)), (0, -1, 0), 0.012, 0.01, sides=6)
    dc.finish(bm)
    dc.floor_to_zero(bm)
    return bm

# ---------------------------------------------------------------- racks
def rack_wall():
    bm = dc.new_mesh()
    W = 1.3
    dc.prism(bm, 1, dc.arch_outline(W / 2, 0.0, 0.95, 1.2), -0.03, 0.0)                    # back board with arch top
    dc.band(bm, 2, dc.arch_outline(W / 2 - 0.06, 0.06, 0.92, 1.12), -0.035, 0.02, 0.012)
    for z in (0.35, 0.8):
        dc.box(bm, 0, (0, -0.05, z), (W - 0.1, 0.06, 0.06), bevel=0.01)                     # rails
        for x in (-0.48, -0.16, 0.16, 0.48):
            dc.lathe(bm, 2, (x, -0.08, z + 0.02), [(0, 0.014), (0.06, 0.012), (0.07, 0.02), (0.08, 0.0)], sides=6,
                     matrix=Matrix.Rotation(math.radians(90), 3, "X") @ Matrix.Rotation(math.radians(180), 3, "Y"))
    dc.finial(bm, 2, (0, -0.015, 1.2), 0.04)
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

def rack_standing():
    bm = dc.new_mesh()
    W, D, H = 1.3, 0.45, 1.5
    dc.box(bm, 0, (0, 0, 0.05), (W, D, 0.1), bevel=0.015)                                    # base
    for x in [-0.45 + 0.18 * i for i in range(6)]:
        dc.box(bm, 1, (x, 0, 0.1), (0.07, 0.07, 0.012))                                     # butt cups
    for sx in (-1, 1):
        dc.box(bm, 0, (sx * (W / 2 - 0.05), 0, H / 2), (0.08, 0.08, H - 0.05), bevel=0.012)
        dc.finial(bm, 2, (sx * (W / 2 - 0.05), 0, H - 0.03), 0.045)
    dc.box(bm, 0, (0, 0, H - 0.35), (W - 0.1, 0.08, 0.06), bevel=0.01)                     # top rail
    for x in [-0.45 + 0.18 * i for i in range(6)]:
        dc.box(bm, 1, (x, -0.045, H - 0.35), (0.03, 0.02, 0.07))                            # slot dividers
    dc.box(bm, 2, (0, -0.042, H - 0.31), (W - 0.14, 0.008, 0.012))
    dc.jitter(bm, 0.001); dc.finish(bm)
    return bm

def dressed_wall_rack():
    bm = rack_wall()
    rot_h = Matrix.Rotation(math.radians(90), 4, "Y")               # lying along +X
    dc.add(bm, spear(1.25), Matrix.Translation((-0.62, -0.1, 0.86)) @ rot_h)
    dc.add(bm, scimitar(), Matrix.Translation((-0.45, -0.1, 0.4)) @ rot_h)
    dc.add(bm, shield(), Matrix.Translation((0.25, -0.12, 0.1)) @ Matrix.Rotation(math.radians(-6), 4, "X"))
    dc.finish(bm)
    return bm

def dressed_standing_rack():
    bm = rack_standing()
    for i, x in enumerate([-0.45 + 0.18 * i for i in range(6)]):
        if i in (2, 4):
            continue
        dc.add(bm, spear(2.0), Matrix.Translation((x, 0.0, 0.1)) @ Matrix.Rotation(math.radians(3 * (i - 2)), 4, "X"))
    dc.add(bm, shield(), Matrix.Translation((0.12, -0.33, 0.0)) @ Matrix.Rotation(math.radians(-14), 4, "X"))
    dc.finish(bm)
    return bm

# ---------------------------------------------------------------- build all
dc.reset_scene()
pieces = [
    ("Bench_Wood", bench_wood(), WOOD_LITE),
    ("Bench_Stone", bench_stone(), STONE),
    ("Shelf_Wall_S", shelf(0.8), WOOD_DARK),
    ("Shelf_Wall_L", shelf(1.4), WOOD_DARK),
    ("WeaponRack_Wall", rack_wall(), WOOD_DARK),
    ("WeaponRack_Wall_Dressed", dressed_wall_rack(), WOOD_DARK),
    ("WeaponRack_Standing", rack_standing(), WOOD_DARK),
    ("WeaponRack_Standing_Dressed", dressed_standing_rack(), WOOD_DARK),
    ("Spear", spear(), WOOD_LITE),
    ("Scimitar", scimitar(), WOOD_LITE),
    ("Shield_Round", shield(), WOOD_LITE),
]
objects = [dc.make_object(name, bm, zones, ATLAS) for name, bm, zones in pieces]
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=7.5)
