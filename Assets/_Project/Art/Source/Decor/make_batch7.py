# AI-assisted: Claude Code, 22.11.2026, palace decor batch 7 (Practice Room instruments, musician seat, low dining table with tea set) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch7.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# Same pack language as the other decor (decor_common.py). Pivot at the bottom centre, front toward -Y (Unity +Z), metres.
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import decor_common as dc
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

# zones: 0 wood, 1 wood alt, 2 gold, 3 cloth, 4 cloth trim, 5 skin (drum heads), 6 brass, 7 clay, 8 dark (strings, holes), 9 glass/tea
ZONES = {0: "wood_red", 1: "wood_lite", 2: "gold", 3: "teal", 4: "gold", 5: "skin", 6: "brass", 7: "clay", 8: "wood", 9: "greyblue"}
ZONES_RED = {**ZONES, 3: "red", 4: "gold"}

def daf():
    """Frame drum lying face up."""
    bm = dc.new_mesh()
    R, D = 0.23, 0.065
    dc.lathe(bm, 0, (0, 0, 0), [(0, R - 0.012), (0, R), (D, R), (D, R - 0.012)], sides=24, caps=False)
    dc.lathe(bm, 0, (0, 0, 0), [(0.004, R - 0.012), (D - 0.004, R - 0.012)], sides=24, caps=False)
    dc.lathe(bm, 5, (0, 0, D - 0.004), [(0, R - 0.012), (0.004, R - 0.012), (0.006, 0.0)], sides=24)      # skin head
    dc.lathe(bm, 2, (0, 0, D - 0.003), [(0, R + 0.004), (0.006, R + 0.004)], sides=24, caps=False)       # gold hoop
    for i in range(6):                                                                                  # jingle rings inside
        a = 2 * math.pi * i / 6
        dc.lathe(bm, 6, (math.cos(a) * (R - 0.03), math.sin(a) * (R - 0.03), 0.015), [(0, 0.018), (0.006, 0.018), (0.008, 0.0)], sides=8)
    dc.lathe(bm, 2, (0, 0, D - 0.0), [(0, 0.05), (0.003, 0.05), (0.004, 0.0)], sides=12)                 # painted rosette
    dc.finish(bm)
    return bm

def darbuka():
    """Goblet drum standing upright."""
    bm = dc.new_mesh()
    prof = [(0, 0.085), (0.02, 0.09), (0.05, 0.075), (0.13, 0.05), (0.17, 0.055), (0.24, 0.1), (0.32, 0.125), (0.38, 0.13), (0.4, 0.125)]
    dc.lathe(bm, 7, (0, 0, 0), prof, sides=16, caps=False)
    dc.lathe(bm, 5, (0, 0, 0.4), [(0, 0.125), (0.006, 0.12), (0.01, 0.0)], sides=16)                     # head
    for z, r in ((0.395, 0.131), (0.3, 0.126), (0.2, 0.087), (0.03, 0.091)):
        dc.lathe(bm, 2, (0, 0, z - 0.008), [(0, r), (0.016, r)], sides=16, caps=False)                    # gold bands
    dc.finish(bm)
    return bm

def oud_body():
    bm = dc.new_mesh()
    # pear-shaped bowl: lathe along the body axis (Z), flattened at the back, soundboard at y = 0 facing -Y
    prof = [(0.0, 0.0), (0.03, 0.1), (0.1, 0.17), (0.2, 0.185), (0.3, 0.17), (0.4, 0.13), (0.47, 0.08), (0.5, 0.04)]
    dc.lathe(bm, 1, (0, 0, 0), prof, sides=16)
    for v in bm.verts:
        if v.co.y < 0:
            v.co.y *= 0.08          # flat soundboard
        else:
            v.co.y *= 0.75          # rounded back
    dc.lathe(bm, 0, (0, -0.012, 0.19), [(0, 0.045), (0.004, 0.045), (0.006, 0.0)], sides=12,
             matrix=Matrix.Rotation(math.radians(90), 3, "X"))                                               # rosette
    dc.box(bm, 2, (0, -0.016, 0.08), (0.12, 0.012, 0.02))                                                    # bridge
    dc.box(bm, 0, (0, 0.0, 0.66), (0.055, 0.035, 0.34), bevel=0.006)                                         # neck
    dc.box(bm, 0, (0, 0.06, 0.88), (0.05, 0.03, 0.18), bevel=0.006, rot=Matrix.Rotation(math.radians(-55), 3, "X"))  # pegbox
    for x in (-0.03, 0.03):
        for k in range(3):
            dc.rod(bm, 2, (x * 1.6, 0.05 + k * 0.03, 0.86 + k * 0.03), (x * 0.3, 0.05 + k * 0.03, 0.86 + k * 0.03), 0.006, sides=6)
    for x in (-0.018, -0.006, 0.006, 0.018):
        dc.rod(bm, 8, (x, -0.022, 0.08), (x * 0.6, -0.02, 0.82), 0.0018, sides=4)                          # strings
    dc.finish(bm)
    return bm

def oud_on_stand():
    bm = dc.new_mesh()
    for sx in (-1, 1):
        dc.rod(bm, 0, (sx * 0.2, -0.15, 0.0), (sx * 0.08, 0.05, 0.75), 0.018, sides=6)                    # front legs
    dc.rod(bm, 0, (0, 0.3, 0.0), (0, 0.07, 0.75), 0.018, sides=6)                                           # back leg
    dc.box(bm, 0, (0, -0.15, 0.2), (0.4, 0.06, 0.05), bevel=0.01)                                            # cradle
    dc.box(bm, 3, (0, -0.15, 0.228), (0.36, 0.05, 0.012))                                                    # felt
    dc.finial(bm, 2, (0, 0.06, 0.74), 0.03)
    body = oud_body()
    dc.add(bm, body, Matrix.Translation((0, -0.2, 0.2)) @ Matrix.Rotation(math.radians(-16), 4, "X"))
    dc.finish(bm)
    return bm

def musician_seat():
    """Small rug with two floor cushions and a bolster: a seat for the musicians."""
    bm = dc.new_mesh()
    dc.soft_slab(bm, 3, (0, 0, 0.008), (1.6, 1.0, 0.016), sag=0.0, m=3)                                       # rug
    for sx in (-1, 1):
        dc.box(bm, 4, (sx * 0.77, 0, 0.012), (0.04, 0.98, 0.02))
    for sy in (-1, 1):
        dc.box(bm, 4, (0, sy * 0.47, 0.012), (1.58, 0.04, 0.02))
    for sx in (-1, 1):
        dc.cushion(bm, 0.28, 0.28, 0.1, Matrix.Translation((sx * 0.38, -0.05, 0.07)), 3, 4, buttons=((0, 0),), m=8)
    dc.lathe(bm, 3, (-0.62, 0.36, 0.12), [(0, 0.03), (0.02, 0.09), (0.1, 0.1), (1.14, 0.1), (1.22, 0.09), (1.24, 0.03)],
             sides=12, matrix=Matrix.Rotation(math.radians(90), 3, "Y"))                                     # bolster
    for sx in (-1, 1):
        dc.dome(bm, 2, (sx * 0.63, 0.36, 0.12), (sx, 0, 0), 0.05, 0.03, sides=8)
    dc.finish(bm)
    return bm

def dining_table():
    """Low round table: brass tray top on an eight-sided wooden stand with arched openings."""
    bm = dc.new_mesh()
    R, H = 0.48, 0.36
    dc.lathe(bm, 6, (0, 0, H - 0.02), [(0, 0.0), (0, R), (0.03, R + 0.01), (0.035, R - 0.02), (0.012, R - 0.04), (0.012, 0.0)], sides=24)  # tray
    for i in range(12):                                                                                     # engraved ring dots
        a = 2 * math.pi * i / 12
        dc.dome(bm, 2, (math.cos(a) * 0.3, math.sin(a) * 0.3, H - 0.008), (0, 0, 1), 0.02, 0.004, sides=6)
    dc.dome(bm, 2, (0, 0, H - 0.008), (0, 0, 1), 0.06, 0.006, sides=12)
    n = 8
    for i in range(n):                                                                                       # stand panels
        a = 2 * math.pi * (i + 0.5) / n
        c = Vector((math.cos(a), math.sin(a), 0)) * 0.24
        rot = Matrix.Rotation(a + math.pi / 2, 4, "Z")
        panel = [(-0.1, 0.0), (0.1, 0.0), (0.1, H - 0.02), (-0.1, H - 0.02)]
        dc.prism(bm, 0, panel, -0.012, 0.012, matrix=Matrix.Translation(c) @ rot)
        dc.prism(bm, 1, [(x * 0.7, z) for x, z in dc.arch_outline(0.1, 0.04, 0.16, 0.25)], -0.016, -0.012, matrix=Matrix.Translation(c) @ rot)
    dc.lathe(bm, 0, (0, 0, 0), [(0, 0.3), (0.03, 0.3), (0.03, 0.26)], sides=16)                             # base ring
    dc.finish(bm)
    return bm

def teapot(bm, at):
    x, y, z = at
    dc.lathe(bm, 6, (x, y, z), [(0, 0.05), (0.01, 0.06), (0.06, 0.075), (0.1, 0.06), (0.12, 0.035), (0.135, 0.04), (0.14, 0.0)], sides=12)
    dc.finial(bm, 2, (x, y, z + 0.14), 0.012)
    dc.rod(bm, 6, (x + 0.06, y, z + 0.04), (x + 0.14, y, z + 0.13), 0.008, sides=6)                         # spout
    pts = [(-0.05, 0.11), (-0.1, 0.12), (-0.12, 0.08), (-0.1, 0.04), (-0.065, 0.03)]
    for a, b in zip(pts[:-1], pts[1:]):
        dc.rod(bm, 6, (x + a[0], y, z + a[1]), (x + b[0], y, z + b[1]), 0.007, sides=6)                     # handle

def tea_glass(bm, at):
    x, y, z = at
    dc.lathe(bm, 9, (x, y, z), [(0, 0.018), (0.02, 0.014), (0.05, 0.021), (0.07, 0.024), (0.07, 0.02)], sides=10)
    dc.lathe(bm, 2, (x, y, z + 0.04), [(0, 0.02), (0.006, 0.021)], sides=10, caps=False)

def tea_set():
    bm = dc.new_mesh()
    dc.lathe(bm, 6, (0, 0, 0), [(0, 0.0), (0, 0.2), (0.015, 0.21), (0.018, 0.19), (0.006, 0.17), (0.006, 0.0)], sides=20)  # small tray
    teapot(bm, (0.0, 0.03, 0.006))
    for i in range(4):
        a = 2 * math.pi * i / 4 + 0.6
        tea_glass(bm, (math.cos(a) * 0.13, math.sin(a) * 0.13, 0.006))
    dc.lathe(bm, 6, (-0.09, -0.12, 0.006), [(0, 0.025), (0.03, 0.035), (0.045, 0.03), (0.05, 0.02), (0.055, 0.0)], sides=10)  # sugar bowl
    dc.finish(bm)
    return bm

def dining_set():
    bm = dining_table()
    dc.add(bm, tea_set(), Matrix.Translation((0.05, 0.05, 0.36)))
    for i in range(3):                                                                                      # plates of dates
        a = 2 * math.pi * i / 3 + 2.2
        c = Vector((math.cos(a), math.sin(a), 0)) * 0.32
        dc.lathe(bm, 6, (c.x, c.y, 0.355), [(0, 0.0), (0, 0.07), (0.012, 0.08), (0.012, 0.0)], sides=12)
        for k in range(4):
            dc.dome(bm, 0, (c.x + math.cos(k * 1.6) * 0.03, c.y + math.sin(k * 1.6) * 0.03, 0.368), (0, 0, 1), 0.012, 0.018, sides=6)
    dc.finish(bm)
    return bm

dc.reset_scene()
pieces = [
    ("Daf", daf(), ZONES),
    ("Darbuka", darbuka(), ZONES),
    ("Oud", oud_body(), ZONES),
    ("Oud_On_Stand", oud_on_stand(), ZONES_RED),
    ("Musician_Seat", musician_seat(), ZONES_RED),
    ("DiningTable_Low", dining_table(), ZONES),
    ("TeaSet", tea_set(), ZONES),
    ("DiningTable_Low_Dressed", dining_set(), ZONES),
]
objects = [dc.make_object(name, bm, zones, ATLAS) for name, bm, zones in pieces]
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=5.0)
