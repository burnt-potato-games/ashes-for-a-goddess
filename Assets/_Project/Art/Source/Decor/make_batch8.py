# AI-assisted: Claude Code, 22.11.2026, palace decor batch 8 (gate doors, interior doors, barrels, crates) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch8.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# Same pack language (decor_common.py). Door leaves have their pivot ON THE HINGE (bottom of the hinge edge) so they
# swing when rotated about their up axis; DecorSetBuilder puts the two leaves of each gate into one prefab.
#   Gate_Leaf_L/R        one leaf of a large arched gate, 1.6 x 4.4 m (pair = 3.2 m wide)
#   GateNarrow_Leaf_L/R  one leaf for the pack's gate opening (TFD_Gate_01A_Module_03: about 1.4 x 6.9 m)
#   Door_Interior        arched wooden door, 1.0 x 2.5 m (fits the TFD_Wall_09A openings)
#   Barrel_Large, Barrel_Small, Crate_Large, Crate_Small, Crate_Stack (dressed)
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bmesh
import decor_common as dc
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

# zones: 0 planks, 1 planks alt / panels, 2 gold, 5 stone, 7 iron straps, 8 iron dark (studs, hinges), 9 rope/cork
ZONES = {0: "wood", 1: "wood_red", 2: "gold", 5: "stone", 7: "iron", 8: "iron", 9: "leather"}
ZONES_LITE = {**ZONES, 0: "wood_lite", 1: "wood"}

def half_arch(w, spring, apex, n=8):
    """Outline of one gate leaf (hinge at x = 0, meeting edge at x = w) under a pointed arch spanning 2w."""
    if apex <= spring + 1e-3:
        return [(0, 0), (w, 0), (w, spring), (0, spring)]
    rise = apex - spring
    right = [(w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]     # from (w,spring) up to (0,apex)
    # left half of the full arch, shifted by +w: from near the apex down to (0, spring)
    return [(0, 0), (w, 0), (w, apex)] + [(w - x, z) for x, z in reversed(right[:-1])]

def leaf(w, spring, apex, thick=0.12, studs=True, bands=(0.5, 1.6, 2.8)):
    bm = dc.new_mesh()
    outline = half_arch(w, spring, apex)
    dc.prism(bm, 0, outline, -thick / 2, thick / 2)                                          # leaf body
    # vertical planks (grooves) on the front
    n = max(3, int(w / 0.22))
    for i in range(1, n):
        x = w * i / n
        top = spring if apex <= spring + 1e-3 else spring + (apex - spring) * math.sqrt(max(0.0, 1 - (w - x) / w)) - 0.05
        dc.box(bm, 1, (x, -thick / 2 - 0.004, top / 2), (0.025, 0.01, top - 0.04))
    # iron hinge straps from the hinge side, with rivets and hinge knuckles
    for z in bands:
        if z > spring - 0.2:
            continue
        dc.box(bm, 7, (w * 0.42, -thick / 2 - 0.012, z), (w * 0.84, 0.014, 0.09), bevel=0.004)
        dc.dome(bm, 8, (w * 0.84, -thick / 2 - 0.02, z), (1, 0, 0), 0.05, 0.06, sides=6)                  # strap end
        for k in range(1, 6):
            dc.dome(bm, 8, (w * 0.84 * k / 6, -thick / 2 - 0.02, z), (0, -1, 0), 0.016, 0.012, sides=6)
        dc.lathe(bm, 8, (0.0, 0.0, z - 0.09), [(0, 0.04), (0.18, 0.04)], sides=8)                         # knuckle
    if studs:
        for zi in range(int(spring / 0.4)):
            z = 0.3 + zi * 0.4
            if any(abs(z - b) < 0.15 for b in bands):
                continue
            for k in range(1, 4):
                dc.dome(bm, 8, (w * k / 4, -thick / 2 - 0.01, z), (0, -1, 0), 0.02, 0.016, sides=6)
    # ring pull on the meeting edge
    rz = min(1.1, spring * 0.5)
    dc.dome(bm, 8, (w - 0.15, -thick / 2 - 0.01, rz + 0.08), (0, -1, 0), 0.05, 0.02, sides=8)
    ring = dc.circle(0.07, rz, 10, cx=w - 0.15)
    dc.band(bm, 2, ring, -thick / 2 - 0.035, 0.014, 0.014)
    dc.jitter(bm, 0.002); dc.finish(bm)
    return bm

def mirrored(bm):
    for v in bm.verts:
        v.co.x = -v.co.x
    bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return bm

def door_interior():
    """Single arched door 1.0 x 2.5 m with raised panels; hinge at x = 0."""
    bm = dc.new_mesh()
    W, spring, apex, T = 1.0, 2.0, 2.5, 0.07
    outline = [(x + W / 2, z) for x, z in dc.arch_outline(W / 2, 0.0, spring, apex)]
    dc.prism(bm, 0, outline, -T / 2, T / 2)
    for (x0, x1, z0, z1) in ((0.1, 0.45, 0.15, 0.95), (0.55, 0.9, 0.15, 0.95), (0.1, 0.45, 1.05, 1.85), (0.55, 0.9, 1.05, 1.85)):
        dc.box(bm, 1, ((x0 + x1) / 2, -T / 2 - 0.012, (z0 + z1) / 2), (x1 - x0, 0.024, z1 - z0), bevel=0.01)
    dc.prism(bm, 1, [(x * 0.55 + W / 2, z) for x, z in dc.arch_outline(0.3, 1.95, 2.05, 2.35)], -T / 2 - 0.02, -T / 2)
    dc.band(bm, 2, [(x + W / 2, z) for x, z in dc.arch_outline(W / 2 - 0.05, 0.05, spring, apex - 0.06)][1:], -T / 2 - 0.006, 0.02, 0.012, closed=False)
    for z in (0.35, 1.9):
        dc.box(bm, 7, (0.2, -T / 2 - 0.01, z), (0.38, 0.01, 0.06))
        dc.lathe(bm, 8, (0.0, 0.0, z - 0.08), [(0, 0.025), (0.16, 0.025)], sides=8)
    dc.dome(bm, 2, (W - 0.12, -T / 2 - 0.02, 1.05), (0, -1, 0), 0.04, 0.02, sides=8)
    dc.band(bm, 2, dc.circle(0.05, 0.98, 10, cx=W - 0.12), -T / 2 - 0.04, 0.012, 0.012)
    dc.jitter(bm, 0.0015); dc.finish(bm)
    return bm

def barrel(h, r, oil=False):
    bm = dc.new_mesh()
    prof = [(0, r * 0.85), (h * 0.15, r * 0.95), (h * 0.5, r), (h * 0.85, r * 0.95), (h, r * 0.85)]
    dc.lathe(bm, 0, (0, 0, 0), prof, sides=14)
    for i in range(14):                                                                     # stave grooves
        a = 2 * math.pi * (i + 0.5) / 14
        dc.rod(bm, 1, (math.cos(a) * r * 0.86, math.sin(a) * r * 0.86, 0.01), (math.cos(a) * r * 1.0, math.sin(a) * r * 1.0, h * 0.5), 0.006, sides=4)
        dc.rod(bm, 1, (math.cos(a) * r * 1.0, math.sin(a) * r * 1.0, h * 0.5), (math.cos(a) * r * 0.86, math.sin(a) * r * 0.86, h - 0.01), 0.006, sides=4)
    for z in (0.08, 0.3, 0.7, 0.92):
        rr = r * (0.9 + 0.1 * math.sin(math.pi * z)) + 0.008
        dc.lathe(bm, 7, (0, 0, h * z - 0.02), [(0, rr), (0.04, rr)], sides=14, caps=False)
    dc.lathe(bm, 1, (0, 0, h - 0.025), [(0, r * 0.8), (0.02, r * 0.8)], sides=14)            # lid
    if oil:
        dc.lathe(bm, 9, (0, 0, h - 0.01), [(0, 0.04), (0.05, 0.035), (0.06, 0.0)], sides=8)   # cork
    else:
        dc.lathe(bm, 8, (0, -r - 0.02, h * 0.22), [(0, 0.02), (0.06, 0.016)], sides=6,
                 matrix=Matrix.Rotation(math.radians(90), 3, "X"))                           # tap
    dc.jitter(bm, 0.0015); dc.finish(bm)
    return bm

def crate(s):
    bm = dc.new_mesh()
    dc.box(bm, 1, (0, 0, s / 2), (s - 0.02, s - 0.02, s - 0.02))
    e = 0.06
    for sx in (-1, 1):                                                                       # corner battens
        for sy in (-1, 1):
            dc.box(bm, 0, (sx * (s / 2 - e / 2), sy * (s / 2 - e / 2), s / 2), (e, e, s), bevel=0.006)
    for z in (e / 2, s - e / 2):
        for sy in (-1, 1):
            dc.box(bm, 0, (0, sy * (s / 2 - e / 2), z), (s, e, e), bevel=0.006)
        for sx in (-1, 1):
            dc.box(bm, 0, (sx * (s / 2 - e / 2), 0, z), (e, s, e), bevel=0.006)
    ang = math.atan2(s - 2 * e, s - 2 * e)
    for sy in (-1, 1):                                                                       # diagonal braces front/back
        dc.box(bm, 0, (0, sy * (s / 2 + 0.005), s / 2), ((s - 2 * e) * 1.35, 0.02, e * 0.8), rot=Matrix.Rotation(ang * sy, 3, "Y"))
    for sx in (-1, 1):
        for sy in (-1, 1):
            for z in (0.0, s):
                dc.box(bm, 7, (sx * (s / 2 - 0.02), sy * (s / 2 - 0.02), z + (0.03 if z == 0 else -0.03)), (0.07, 0.07, 0.07))
    dc.jitter(bm, 0.0015); dc.finish(bm)
    return bm

def crate_stack():
    bm = crate(0.8)
    dc.add(bm, crate(0.8), Matrix.Translation((0.85, 0.05, 0)) @ Matrix.Rotation(math.radians(8), 4, "Z"))
    dc.add(bm, crate(0.5), Matrix.Translation((0.1, 0.05, 0.8)) @ Matrix.Rotation(math.radians(-12), 4, "Z"))
    dc.add(bm, barrel(0.6, 0.22, oil=True), Matrix.Translation((-0.7, -0.15, 0)))
    dc.finish(bm)
    return bm

dc.reset_scene()
pieces = [
    ("Gate_Leaf_L", leaf(1.6, 3.4, 4.4), ZONES),
    ("Gate_Leaf_R", mirrored(leaf(1.6, 3.4, 4.4)), ZONES),
    ("GateNarrow_Leaf_L", leaf(0.7, 6.9, 6.9, thick=0.14, bands=(0.6, 2.4, 4.2, 6.0)), ZONES),
    ("GateNarrow_Leaf_R", mirrored(leaf(0.7, 6.9, 6.9, thick=0.14, bands=(0.6, 2.4, 4.2, 6.0))), ZONES),
    ("Door_Interior", door_interior(), ZONES),
    ("Barrel_Large", barrel(0.9, 0.32), ZONES_LITE),
    ("Barrel_Small", barrel(0.6, 0.22, oil=True), ZONES_LITE),
    ("Crate_Large", crate(0.8), ZONES_LITE),
    ("Crate_Small", crate(0.5), ZONES_LITE),
    ("Crate_Stack", crate_stack(), ZONES_LITE),
]
objects = [dc.make_object(name, bm, zones, ATLAS) for name, bm, zones in pieces]
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=9.0, cam_height=5.0)
