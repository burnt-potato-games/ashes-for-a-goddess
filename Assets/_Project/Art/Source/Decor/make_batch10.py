# AI-assisted: Claude Code, 08.12.2026, palace decor batch 10 (fountains with water, rugs, plant pots; rebuilt closer to the Toon pack) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch10.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Same pack language (decor_common.py). Mesh "X" becomes prefab P_Decor_X; mesh "X_Water" is its water (material
# M_Decor_Water, remapped to the Toon pack water TFD_Water_Shallow_01A in Unity).
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix
import decor_common as dc

ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = sys.argv[sys.argv.index("--") + 1:][:4]
dc.PALETTE.update({
    "leaf":      (dc.swatch("veg", 3), 0.02, 0.16),
    "leaf_dark": (dc.swatch("veg", 3), 0.0, 0.10),
    "palm":      (dc.swatch("veg", 4), 0.25, 0.65),
    "pink":      (dc.swatch("veg", 9), 0.50, 0.85),
    "yellow":    (dc.swatch("veg", 8), 0.60, 0.95),
    "blue":      (dc.swatch("clay", 6), 0.20, 0.36),
    "soil":      (dc.swatch("wood", 3), 0.05, 0.22),
    "dark":      (dc.swatch("clay", 9), 0.05, 0.25),
    "sack":      (dc.swatch("cloth", 4), 0.40, 0.90),
    "grain":     (dc.swatch("bone", 6), 0.45, 0.85),
    "bread":     (dc.swatch("stone", 8), 0.45, 0.85),
    "terracotta": (dc.swatch("clay", 2), 0.35, 0.80),
    "copper":    (dc.swatch("metal", 7), 0.40, 0.95),
    "stone_rim": (dc.swatch("stone", 0), 0.38, 0.52),
    "red_top":   (dc.swatch("cloth", 9), 0.15, 0.36),
    "stone":     (dc.swatch("stone", 0), 0.16, 0.42),
    "stone_rim": (dc.swatch("stone", 1), 0.12, 0.42),
    "stone_dim": (dc.swatch("stone", 0), 0.10, 0.34),
    "gold":      (dc.swatch("metal", 10), 0.12, 0.48),
    "tile":      (dc.swatch("clay", 6), 0.08, 0.24),
    "tile_lite": (dc.swatch("clay", 6), 0.18, 0.36),
    "cream_tile": (dc.swatch("bone", 0), 0.25, 0.45),
    "crack":     (dc.swatch("stone", 0), 0.0, 0.05),
    "clay_soft": (dc.swatch("stone", 0), 0.15, 0.45),
    "clay_rim":  (dc.swatch("stone", 1), 0.15, 0.40),
    "fringe":    (dc.swatch("bone", 0), 0.35, 0.65),
})
Z = {n: i + 1 for i, n in enumerate(dc.PALETTE)}
ZONES = {i: n for n, i in Z.items()}
GLOW = dc.GLASS_ZONE
ZONES[GLOW] = "glow"
TAU = 2 * math.pi
rnd = random.Random(10)

def rz(a): return Matrix.Rotation(a, 4, "Z")
def rz3(a): return Matrix.Rotation(a, 3, "Z")

def done(bm, floor=False):
    dc.finish(bm)
    if floor: dc.floor_to_zero(bm)
    return bm

def lathe(bm, z, prof, at=(0, 0, 0), sides=12, rot=None):
    dc.lathe(bm, Z[z], at, prof, sides=sides, matrix=rot)

def ring(bm, z, prof, at=(0, 0, 0), sides=12, rot=None):
    """Closed ring: the (height, radius) profile is a loop, so there is a real hole in the middle."""
    pb, pz = dc.new_part()
    rot = Matrix.Identity(3) if rot is None else rot
    rings = [[pb.verts.new(rot @ Vector((math.cos(TAU * i / sides) * r, math.sin(TAU * i / sides) * r, h)) + Vector(at))
              for i in range(sides)] for h, r in prof]
    for k in range(len(rings)):
        a, b = rings[k], rings[(k + 1) % len(rings)]
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((a[i], a[j], b[j], b[i]))
    dc._finish_part(bm, pb, pz, Z[z])

def leaf(bm, z, base, az, length, width, rise, droop, segs=3, thick=0.012):
    """Thin closed leaf that arches outward: up by 'rise', then down by 'droop' (no double-sided material needed)."""
    pb, pz = dc.new_part()
    base, out = Vector(base), Vector((math.cos(az), math.sin(az), 0))
    side = Vector((-out.y, out.x, 0))
    def pt(t): return base + out * length * t + Vector((0, 0, rise * t * (2 - t) - droop * t * t))
    rows = []
    for k in range(segs):
        t = k / segs
        w = width * (0.25 + 1.5 * t * (1.4 - t)) * 0.5
        p = pt(t)
        rows.append([pb.verts.new(p + side * w), pb.verts.new(p + Vector((0, 0, thick))),
                     pb.verts.new(p - side * w), pb.verts.new(p - Vector((0, 0, thick)))])
    tip = pb.verts.new(pt(1.0))
    for k in range(segs - 1):
        for i in range(4):
            pb.faces.new((rows[k][i], rows[k][(i + 1) % 4], rows[k + 1][(i + 1) % 4], rows[k + 1][i]))
    for i in range(4):
        pb.faces.new((rows[-1][i], rows[-1][(i + 1) % 4], tip))
    pb.faces.new(list(reversed(rows[0])))
    dc._finish_part(bm, pb, pz, Z[z])

def frond(bm, base, az, length, rise, droop, pairs=6):
    """Palm frond: an arched rib with leaflets on both sides."""
    base, out = Vector(base), Vector((math.cos(az), math.sin(az), 0))
    leaf(bm, "leaf_dark", base, az, length, 0.05, rise, droop, segs=5)
    for k in range(pairs):
        t = 0.28 + 0.66 * k / (pairs - 1)
        p = base + out * length * t + Vector((0, 0, rise * t * (2 - t) - droop * t * t))
        l = 0.34 * length * (1.15 - 1.05 * abs(t - 0.5))
        for s in (-1, 1):
            leaf(bm, "palm" if k % 2 else "leaf", p, az + s * 0.85, l, 0.075, 0.02, 0.16 * length, segs=2, thick=0.006)

def blob(bm, z, at, r, flat=1.0, jit=0.12):
    pb, pz = dc.new_part()
    bmesh.ops.create_icosphere(pb, subdivisions=2, radius=r)
    for v in pb.verts:
        v.co *= 1 + rnd.uniform(-jit, jit)
        v.co.z *= flat
        v.co += Vector(at)
    dc._finish_part(bm, pb, pz, Z[z])

def flower(bm, z, at, r):
    for i in range(5):
        leaf(bm, z, at, TAU * i / 5, r, r * 0.95, r * 0.35, 0.0, segs=2, thick=0.006)
    dc.dome(bm, Z["yellow"], at, (0, 0, 1), r * 0.36, r * 0.4, sides=6)

OCT = rz3(math.pi / 8)     # octagon with a flat side to the front

def hollow(bm, z, outer, inner, z0, z1, zf):
    """Straight-walled trough with an inside floor at zf; outer and inner outlines have the same point count."""
    pb, pz = dc.new_part()
    mk = lambda pts, h: [pb.verts.new((x, y, h)) for x, y in pts]
    ob, ot, it, ib = mk(outer, z0), mk(outer, z1), mk(inner, z1), mk(inner, zf)
    n = len(outer)
    for a, b in ((ob, ot), (ot, it), (it, ib)):
        for i in range(n):
            j = (i + 1) % n
            pb.faces.new((a[i], a[j], b[j], b[i]))
    pb.faces.new(ob); pb.faces.new(ib)
    dc._finish_part(bm, pb, pz, Z[z])

# ---------------------------------------------------------------- fountains (08.12.2026: rebuilt as weathered masonry, smooth like the pack)
R45 = math.pi / 4
def ARCH(w, z0, h): return dc.arch_outline(w, z0, z0 + (h - z0) * 0.55, h, n=6)

def stone_ring(bm, r0, r1, z0, z1, n, seed, bevel=0.025, z="stone", chip_every=4):
    """Ring of separate stones with small gaps, slightly uneven."""
    r = random.Random(seed)
    for i in range(n):
        a0, a1 = TAU * i / n, TAU * (i + 1) / n
        g = 0.006 / r1
        dz = r.uniform(-0.006, 0.006)
        dc.arc_block(bm, Z[z if r.random() < 0.72 else "stone_dim"], r0, r1 + r.uniform(-0.008, 0.008), z0, z1 + dz, a0 + g, a1 - g, bevel, 1 if i % chip_every == 1 else 0, seed * 50 + i)

def rosette(bm, z, at, rot, r, petals=8, thick=0.02):
    """Carved flower lying on a surface; rot turns local +Z to the outside."""
    at = Vector(at)
    n = rot @ Vector((0, 0, 1))
    for i in range(petals):
        a = TAU * i / petals
        d, s = rot @ Vector((math.cos(a), math.sin(a), 0)), rot @ Vector((-math.sin(a), math.cos(a), 0))
        pb, pz = dc.new_part()
        vs = [pb.verts.new(p) for p in (at + d * r * 0.2, at + d * r * 0.65 + s * r * 0.26, at + d * r, at + d * r * 0.65 - s * r * 0.26)]
        top = pb.verts.new(at + d * r * 0.6 + n * thick)
        for k in range(4): pb.faces.new((vs[k], vs[(k + 1) % 4], top))
        pb.faces.new(vs)
        dc._finish_part(bm, pb, pz, Z[z])
    dc.dome(bm, Z["gold"], at, n, r * 0.28, thick * 1.6, sides=10)

def lotus(bm, at, r, h, n=8, z="stone_rim"):
    """Stone lotus bud."""
    at = Vector(at)
    for row, (k, lean) in enumerate(((1.0, 0.75), (0.7, 0.45))):
        for i in range(n):
            a = TAU * (i + 0.5 * row) / n
            leaf(bm, z, at + Vector((math.cos(a), math.sin(a), 0)) * r * 0.35 * k, a, r * lean, r * 0.75, h * (0.75 + 0.3 * row), 0.0, segs=4, thick=r * 0.1)
    lathe(bm, "gold", [(at.z, r * 0.3), (at.z + h * 0.55, r * 0.42), (at.z + h * 0.9, r * 0.2), (at.z + h * 1.15, r * 0.03)], at=(at.x, at.y, 0), sides=14)

def bowl(bm, z0, r, h, lobes=16):
    """Scalloped stone bowl, like an open shell."""
    dc.flute(bm, Z["stone"], [(z0, r * 0.2, 0), (z0 + h * 0.12, r * 0.3, 0.03), (z0 + h * 0.4, r * 0.66, 0.06), (z0 + h * 0.72, r * 0.92, 0.07), (z0 + h * 0.92, r * 1.0, 0.06),
                               (z0 + h, r * 0.98, 0.05), (z0 + h, r * 0.9, 0.03), (z0 + h * 0.8, r * 0.82, 0.0), (z0 + h * 0.5, r * 0.6, 0)], lobes, sides=lobes * 6)

def crack_on(bm, r, z0, z1, n):
    """Cracks down a round wall."""
    for k in range(n):
        a = TAU * k / n + 0.21
        pts = []
        for i in range(rnd.randint(3, 5)):
            b = a + rnd.uniform(-0.03, 0.03)
            pts.append(Vector((math.cos(b) * (r + 0.005), math.sin(b) * (r + 0.005), z1 + (z0 - z1) * i / 4)))
        dc.crack(bm, Z["crack"], pts, 0.018, (math.cos(a), math.sin(a), 0), seed=k)

FACE = Matrix.Rotation(math.pi / 2, 3, "X")       # local +Z -> -Y

def fountain_tiered():
    bm = dc.new_mesh()
    R = 1.62
    stone_ring(bm, 1.2, R, 0, 0.09, 14, 1)
    lathe(bm, "stone", [(0.08, 1.5), (0.13, 1.5), (0.17, 1.45), (0.2, 1.42), (0.34, 1.42), (0.38, 1.45), (0.42, 1.5), (0.45, 1.5), (0.45, 1.24), (0.14, 1.22)], sides=72)
    for k in range(16):                                        # carved arches and zigzag round the wall
        m = rz(TAU * k / 16)
        dc.prism(bm, Z["stone_rim"], ARCH(0.2, 0.18, 0.37), -1.455, -1.38, matrix=m)
        dc.prism(bm, Z["tile"], ARCH(0.15, 0.195, 0.335), -1.462, -1.38, matrix=m)
        if k % 2 == 0: rosette(bm, "stone_rim", m @ Vector((0, -1.462, 0.255)), m.to_3x3() @ FACE, 0.055)
        dc.box(bm, Z["stone_dim"], (0, -1.43, 0.275), (0.07, 0.09, 0.2), bevel=0.015, matrix=m @ rz(TAU / 32))
    for k in range(32): dc.zigzag(bm, Z["stone_rim"], -0.14, 0.14, 0.415, 0.05, -1.478, 0.02, 4, matrix=rz(TAU * k / 32))
    stone_ring(bm, 1.23, 1.6, 0.45, 0.55, 18, 2, bevel=0.03, z="stone_rim")
    ring(bm, "tile", [(0.15, 1.235), (0.44, 1.235), (0.44, 1.21), (0.15, 1.21)], sides=72)
    lathe(bm, "stone", [(0.13, 0.52), (0.44, 0.5), (0.5, 0.46), (0.53, 0.38)], sides=40)
    for k in range(8): dc.block(bm, Z["stone_rim"], (0, -0.5, 0.36), (0.16, 0.1, 0.34), bevel=0.03, seed=k, matrix=rz(k * R45))
    lathe(bm, "stone_rim", [(0.5, 0.4), (0.56, 0.42), (0.6, 0.38), (0.62, 0.28)], sides=40)
    dc.flute(bm, Z["stone"], [(0.6, 0.26, 0.02), (0.68, 0.2, 0.06), (0.95, 0.15, 0.08), (1.05, 0.17, 0.06), (1.1, 0.24, 0.0)], 12)
    lathe(bm, "gold", [(0.73, 0.2), (0.75, 0.215), (0.77, 0.2)], sides=28)
    bowl(bm, 1.02, 0.84, 0.3, 16)
    lathe(bm, "stone_rim", [(1.12, 0.22), (1.3, 0.2), (1.36, 0.14)], sides=28)
    dc.flute(bm, Z["stone"], [(1.34, 0.13, 0.03), (1.4, 0.105, 0.08), (1.58, 0.09, 0.08), (1.66, 0.14, 0.0)], 10)
    bowl(bm, 1.62, 0.46, 0.22, 12)
    lathe(bm, "stone_rim", [(1.7, 0.12), (1.82, 0.1), (1.87, 0.06), (1.93, 0.06), (1.97, 0.09)], sides=20)
    lotus(bm, (0, 0, 1.95), 0.16, 0.2)
    crack_on(bm, 1.42, 0.16, 0.36, 5)
    return done(bm)

def fountain_basin():
    bm = dc.new_mesh()
    OUT, IN, H = 2.6, 2.28, 0.46                               # corner radii
    ap, side = OUT * math.cos(math.pi / 8), 2 * OUT * math.sin(math.pi / 8)
    lathe(bm, "stone", [(0, 2.68), (0.07, 2.68), (0.09, 2.64)], sides=8, rot=OCT)
    lathe(bm, "stone", [(0.08, OUT), (H - 0.1, OUT - 0.02), (H - 0.1, IN), (0.14, IN)], sides=8, rot=OCT)
    ring(bm, "tile", [(0.15, IN + 0.01), (H - 0.1, IN + 0.01), (H - 0.1, IN - 0.02), (0.15, IN - 0.02)], sides=8, rot=OCT)
    for k in range(8):
        m = rz(k * R45)
        for i in range(4):                                     # rim stones
            w = (side - 0.34) / 4
            dc.block(bm, Z["stone_rim" if (i * 3 + k) % 4 else "stone_dim"], ((i - 1.5) * w, -ap + 0.13, H - 0.05 + rnd.uniform(-0.006, 0.006)), (w - 0.012, 0.44, 0.12), bevel=0.028, chips=1 if (i + k) % 3 == 0 else 0, seed=k * 9 + i, matrix=m)
        dc.box(bm, Z["stone_rim"], (0, -ap - 0.01, 0.12), (side, 0.07, 0.07), bevel=0.02, matrix=m)
        for i in range(3):
            mm = m @ Matrix.Translation(((i - 1) * side * 0.26, 0, 0))
            dc.prism(bm, Z["stone_rim"], ARCH(0.2, 0.16, 0.34), -ap - 0.03, -ap + 0.03, matrix=mm)
            dc.prism(bm, Z["tile"], ARCH(0.155, 0.175, 0.315), -ap - 0.038, -ap + 0.03, matrix=mm)
            rosette(bm, "stone_rim", mm @ Vector((0, -ap - 0.038, 0.235)), m.to_3x3() @ FACE, 0.05)
        a = math.pi / 8 + k * R45                              # corner posts
        x, y = math.cos(a) * 2.46, math.sin(a) * 2.46
        pm = Matrix.Translation((x, y, 0)) @ rz(a)
        dc.block(bm, Z["stone"], (0, 0, 0.29), (0.42, 0.42, 0.58), bevel=0.035, chips=1 if k % 2 else 0, seed=k + 70, matrix=pm)
        dc.block(bm, Z["stone_rim"], (0, 0, 0.6), (0.52, 0.52, 0.1), bevel=0.03, chips=1 if k % 3 == 0 else 0, seed=k + 90, matrix=pm)
        dc.block(bm, Z["stone_rim"], (0, 0, 0.08), (0.52, 0.52, 0.16), bevel=0.03, seed=k + 80, matrix=pm)
        lotus(bm, (x, y, 0.64), 0.2, 0.18)
    for k in range(5):                                         # a few lily pads
        a, r = 0.7 + k * 1.9, 0.9 + 0.22 * k
        c = (math.cos(a) * r, math.sin(a) * r)
        pts = [c] + [(c[0] + math.cos(t) * 0.2, c[1] + math.sin(t) * 0.2) for t in (a + 0.25 + (TAU - 0.5) * i / 14 for i in range(15))]
        dc.prism_z(bm, Z["leaf"], pts, 0.335, 0.358)
    return done(bm)

WALL_IN = [(math.cos(math.pi + math.pi * i / 16) * 0.48, -0.1 + math.sin(math.pi + math.pi * i / 16) * 0.5) for i in range(17)]

def fountain_wall():
    bm = dc.new_mesh()
    r = random.Random(4)
    shell = dict(lobes=20, sides=120, centre=(0, -0.14, 0), flat_y=-0.05)
    dc.flute(bm, Z["stone_dim"], [(0, 0.5, 0), (0.08, 0.5, 0), (0.1, 0.44, 0)], **shell)
    dc.flute(bm, Z["stone"], [(0.08, 0.26, 0.02), (0.16, 0.22, 0.05), (0.26, 0.3, 0.07), (0.42, 0.52, 0.06), (0.52, 0.6, 0.05), (0.58, 0.6, 0.04), (0.58, 0.53, 0.0), (0.5, 0.49, 0), (0.3, 0.3, 0)], **shell)
    dc.prism(bm, Z["stone"], dc.arch_outline(0.62, 0, 1.3, 1.82), -0.1, 0)
    rise, half, spring = 0.46, 0.56, 1.28                      # arch stones
    arch = [(half * math.cos(math.pi * i / 13), spring + rise * abs(math.sin(math.pi * i / 13)) ** 0.8) for i in range(14)]
    for i in range(13):
        a, b = Vector((arch[i][0], 0, arch[i][1])), Vector((arch[i + 1][0], 0, arch[i + 1][1]))
        d = b - a
        rot = Matrix.Translation((a + b) / 2) @ Matrix.Rotation(-math.atan2(d.z, d.x), 4, "Y")
        dc.block(bm, Z["stone_rim" if i % 3 else "stone_dim"], (0, -0.1, 0), (d.length + 0.035, 0.18 + 0.02 * (i % 2), 0.2), bevel=0.02, chips=1 if i % 5 == 2 else 0, seed=i, matrix=rot)
    dc.block(bm, Z["stone_rim"], (0, -0.12, 1.76), (0.2, 0.26, 0.3), bevel=0.03, seed=44)                 # keystone
    rosette(bm, "gold", (0, -0.255, 1.76), FACE, 0.075)
    for sx in (-1, 1):
        for i in range(3):
            dc.block(bm, Z["stone" if (i + (sx > 0)) % 2 else "stone_dim"], (sx * 0.58, -0.11, 0.2 + i * 0.4), (0.2 + r.uniform(-0.01, 0.01), 0.2, 0.39), bevel=0.025, chips=i % 2, seed=i + 20 + sx)
        dc.block(bm, Z["stone_rim"], (sx * 0.58, -0.12, 1.245), (0.28, 0.25, 0.09), bevel=0.025, chips=1, seed=33 + sx)
    dc.prism(bm, Z["tile"], dc.arch_outline(0.48, 0.5, 1.24, 1.62), -0.125, -0.05)
    for ix in range(-3, 4):                                    # old diamond tiles, some missing
        for iz in range(9):
            x, zz = ix * 0.135 + (iz % 2) * 0.0675, 0.62 + iz * 0.1
            if abs(x) > 0.42 - max(0, zz - 1.2) * 0.75 or r.random() < 0.14: continue
            dc.prism(bm, Z["tile_lite" if (ix + iz) % 3 else "cream_tile"], [(x - 0.06, zz), (x, zz - 0.09), (x + 0.06, zz), (x, zz + 0.09)], -0.135, -0.1)
    lathe(bm, "stone_rim", [(0, 0.24), (0.04, 0.24), (0.07, 0.2), (0.07, 0.17)], at=(0, -0.12, 1.14), sides=36, rot=FACE)
    for i in range(16):                                        # sun with a brass spout
        a = TAU * i / 16
        d, s, c, l = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))), Vector((0, -0.17, 1.14)), 0.31 if i % 2 else 0.26
        pb, pz = dc.new_part()
        vs = [pb.verts.new(p) for p in (c + d * 0.16 + s * 0.035, c + d * l, c + d * 0.16 - s * 0.035, c + d * 0.18 + Vector((0, -0.045, 0)))]
        for k in range(3): pb.faces.new((vs[k], vs[(k + 1) % 3], vs[3]))
        pb.faces.new(vs[:3])
        dc._finish_part(bm, pb, pz, Z["gold"])
    dc.dome(bm, Z["stone_rim"], (0, -0.18, 1.14), (0, -1, 0), 0.16, 0.1, sides=24)
    lathe(bm, "gold", [(0, 0.06), (0.05, 0.06), (0.06, 0.04), (0.16, 0.035), (0.17, 0.05), (0.19, 0.05)], at=(0, -0.25, 1.12), sides=16, rot=Matrix.Rotation(0.2, 3, "X") @ FACE)
    dc.crack(bm, Z["crack"], [(0.6, -0.212, 0.78), (0.57, -0.212, 0.7), (0.62, -0.212, 0.62), (0.58, -0.212, 0.5)], 0.02, (0, -1, 0))
    return done(bm)

# ---- water meshes (one transparent material, flat surfaces plus thin falling streams)
def w_poly(bm, pts, h):
    f = bm.faces.new([bm.verts.new((x, y, h)) for x, y in pts])
    f.normal_update()
    if f.normal.z < 0: f.normal_flip()

def disc(r, n=32, cx=0.0, cy=0.0, off=0.0):
    return [(cx + math.cos(TAU * i / n + off) * r, cy + math.sin(TAU * i / n + off) * r) for i in range(n)]

def water_object(name, bm, mat):
    dc.finish(bm)
    me = bpy.data.meshes.new(name)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (l.vert.co.x, l.vert.co.y)
    bm.to_mesh(me); bm.free()
    me.materials.append(mat)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

def tube(bm, pts, r0, r1, sides=8):
    """Stream of falling water along the points; opens out a little at the bottom."""
    rows = []
    for k, p in enumerate(pts):
        rr = r0 + (r1 - r0) * k / (len(pts) - 1)
        rows.append([bm.verts.new(Vector(p) + Vector((math.cos(TAU * i / sides) * rr, math.sin(TAU * i / sides) * rr, 0))) for i in range(sides)])
    for a, b in zip(rows[:-1], rows[1:]):
        for i in range(sides): bm.faces.new((a[i], b[i], b[(i + 1) % sides], a[(i + 1) % sides]))

def foam(bm, x, y, h, r, n=22):
    """Wobbly white ring on the water."""
    o, q = [], []
    for i in range(n):
        a = TAU * i / n
        w = 1 + 0.12 * math.sin(3 * a + x * 9) + 0.07 * math.sin(7 * a + y * 5)
        iw = w * (0.6 + 0.12 * math.sin(5 * a))
        o.append(bm.verts.new((x + math.cos(a) * r * w, y + math.sin(a) * r * w, h)))
        q.append(bm.verts.new((x + math.cos(a) * r * iw, y + math.sin(a) * r * iw, h)))
    for i in range(n): bm.faces.new((o[i], o[(i + 1) % n], q[(i + 1) % n], q[i]))

def arc(az, r0, z0, r1, z1, n=8, c=(0, 0)):
    return [(c[0] + math.cos(az) * (r0 + (r1 - r0) * t), c[1] + math.sin(az) * (r0 + (r1 - r0) * t), z0 + (z1 - z0) * t * t) for t in (i / n for i in range(n + 1))]

def water_tiered():
    bm = bmesh.new()
    w_poly(bm, disc(1.225, 48), 0.39); w_poly(bm, disc(0.73, 32), 1.275); w_poly(bm, disc(0.395, 24), 1.805)
    return bm

def fall_tiered():
    bm = bmesh.new()
    for i in range(8):
        a = TAU * (i + 0.5) / 8
        tube(bm, arc(a, 0.76, 1.325, 0.98, 0.39), 0.035, 0.055); foam(bm, math.cos(a) * 0.98, math.sin(a) * 0.98, 0.398, 0.14)
    for i in range(6):
        a = TAU * (i + 0.5) / 6
        tube(bm, arc(a, 0.41, 1.845, 0.55, 1.275), 0.024, 0.036); foam(bm, math.cos(a) * 0.55, math.sin(a) * 0.55, 1.283, 0.09)
        c, s = math.cos(TAU * i / 6), math.sin(TAU * i / 6)
        tube(bm, [(c * (0.02 + 0.23 * t), s * (0.02 + 0.23 * t), 2.17 + 0.5 * t - 0.865 * t * t) for t in (k / 8 for k in range(9))], 0.012, 0.02, 6)
    foam(bm, 0, 0, 0.398, 0.62, 40)
    return bm

def water_wall():
    bm = bmesh.new(); w_poly(bm, WALL_IN, 0.5); return bm

def fall_wall():
    bm = bmesh.new()
    tube(bm, arc(-math.pi / 2, 0, 1.09, 0.06, 0.5, c=(0, -0.42)), 0.03, 0.05); foam(bm, 0, -0.46, 0.508, 0.1)
    return bm

def water_basin():
    bm = bmesh.new(); w_poly(bm, disc(2.265, 8, off=math.pi / 8), 0.34); return bm

# ---------------------------------------------------------------- rugs (08.12.2026: painted textures, soft wavy wool, real fringes)
WINE, WINE2, OCHRE, CREAM, INDIGO, TEAL, RUST = [np.array(c) for c in ((0.45, 0.10, 0.09), (0.32, 0.06, 0.07), (0.76, 0.52, 0.22), (0.87, 0.76, 0.56), (0.11, 0.19, 0.25), (0.20, 0.36, 0.36), (0.64, 0.28, 0.13))]
PPM = 420                                                      # texture pixels per metre

class Paint:
    """A small canvas in metres: shapes are signed distances (below 0 = inside), painted with soft edges."""
    def __init__(s, hx, hy):
        s.hx, s.hy = hx, hy
        w, h = int(2 * hx * PPM), int(2 * hy * PPM)
        s.X, s.Y = np.meshgrid((np.arange(w) + 0.5) / PPM - hx, (np.arange(h) + 0.5) / PPM - hy)
        s.img = np.zeros((h, w, 3)) + WINE
    def put(s, sdf, col, mask=None):
        a = np.clip(0.5 - sdf * PPM * 0.7, 0, 1)
        if mask is not None: a = a * mask
        s.img = s.img * (1 - a[..., None]) + col * a[..., None]
    def flower(s, x, y, R, cols, n=8, mask=None):
        r, t = np.hypot(x, y), np.arctan2(y, x)
        for k, c in zip((1.0, 0.66, 0.3), cols): s.put(r - R * k * (0.8 + 0.2 * np.cos(n * t)), c, mask)
    def leafs(s, x, y, R, col, mask=None):
        for q in range(4):
            a = math.pi / 4 + q * math.pi / 2
            u, v = x * math.cos(a) + y * math.sin(a) - R, -x * math.sin(a) + y * math.cos(a)
            s.put((np.hypot(u / (R * 0.42), v / (R * 0.16)) - 1) * R * 0.16, col, mask)
    def field(s, mask, step=0.26):
        for off, c in ((0, (OCHRE, WINE2, CREAM)), (step / 2, (TEAL, CREAM, OCHRE))):
            x, y = (s.X + off + step / 2) % step - step / 2, (s.Y + off + step / 2) % step - step / 2
            s.leafs(x, y, step * 0.27, TEAL if off else RUST, mask); s.flower(x, y, step * 0.17, c, 6 if off else 8, mask)
    def medal(s, x, y, a, b, n=8):
        q, t = np.hypot(x / a, y / b), np.arctan2(y / b, x / a)
        lob = 0.9 + 0.1 * np.abs(np.cos(n * t)) ** 0.6
        m = min(a, b)
        for k, c in ((1.0, OCHRE), (0.955, INDIGO), (0.66, OCHRE), (0.63, CREAM), (0.56, WINE), (0.33, OCHRE), (0.3, TEAL)): s.put((q / lob - k) * m, c)
        seg = TAU / (2 * n)
        tt = (t + seg / 2) % seg - seg / 2
        for rad, R, cols in ((0.79, 0.085, (OCHRE, RUST, CREAM)), (0.445, 0.06, (CREAM, OCHRE, WINE2))): s.flower((q * np.cos(tt) - rad) * m, q * np.sin(tt) * m, R * m, cols, 6)
        s.flower(x / a * m, y / b * m, 0.22 * m, (CREAM, RUST, OCHRE), 8)
    def band(s, e, lo, hi, col): s.put(np.maximum(lo - e, e - hi), col)
    def vine(s, u, p, t, mask):
        """Running vine with flowers: u = along the edge, p = period, t = across (0 in the middle of the border)."""
        k = u / p
        s.put(np.abs(t - 0.035 * np.sin(TAU * k)) - 0.006, OCHRE, mask)
        for off, sg in ((0.25, 1), (0.75, -1)):
            x = ((k + off + 0.5) % 1 - 0.5) * p
            s.put((np.hypot((x + t * sg) / 0.05, (t - x * sg) / 0.016) - 1) * 0.014, TEAL * 1.35, mask)
        for off, cols, R in ((0.0, (CREAM, RUST, OCHRE), 0.058), (0.5, (OCHRE, WINE, CREAM), 0.048)):
            s.flower(((k + off + 0.5) % 1 - 0.5) * p, t, R, cols, 8, mask)
    def frame(s, e, u, length, wide):
        """Border from the edge inward: teeth, vine band up to 'wide', dotted line. e = distance to the edge."""
        s.band(e, -1, 0.03, WINE2); s.band(e, 0.03, 0.075, OCHRE)
        tri = np.abs(((u / 0.09) % 1) - 0.5) * 2
        s.put(np.maximum(0.03 - e, e - (0.03 + 0.045 * tri)), RUST)
        s.band(e, 0.075, 0.085, CREAM); s.band(e, 0.085, wide, INDIGO)
        s.vine(u + length / 2, length / np.maximum(1, np.round(length / 0.3)), e - (0.085 + wide) / 2, ((e > 0.09) & (e < wide)).astype(float))
        s.band(e, wide, wide + 0.012, CREAM); s.band(e, wide + 0.012, wide + 0.05, RUST)
        s.put(np.hypot(((u / 0.07) % 1 - 0.5) * 0.07, e - wide - 0.031) - 0.012, OCHRE); s.band(e, wide + 0.05, wide + 0.06, OCHRE)
    def edges(s, wide):
        ex, ey = s.hx - np.abs(s.X), s.hy - np.abs(s.Y)
        mid = 0.085 + wide
        return np.minimum(ex, ey), np.where(ex < ey, s.Y, s.X), np.where(ex < ey, 2 * s.hy - mid, 2 * s.hx - mid)
    def save(s, name, e):
        r = np.random.default_rng(3)
        h, w = s.img.shape[:2]
        rows = 1 + 0.05 * np.sin(np.arange(h) * TAU / 5)[:, None] * (0.6 + 0.4 * np.sin(np.arange(w) * TAU / 7))[None, :]      # weave
        g = r.random((10, 10)); yi, xi = np.linspace(0, 8.99, h), np.linspace(0, 8.99, w)                                       # faded patches
        y0, x0 = yi.astype(int), xi.astype(int); fy, fx = (yi - y0)[:, None], (xi - x0)[None, :]
        fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
        n = (g[y0][:, x0] * (1 - fx) + g[y0][:, x0 + 1] * fx) * (1 - fy) + (g[y0 + 1][:, x0] * (1 - fx) + g[y0 + 1][:, x0 + 1] * fx) * fy
        k = rows * (0.86 + 0.26 * n) * (0.72 + 0.28 * np.clip(e / 0.12, 0, 1)) * (1 + 0.03 * (r.random((h, w)) - 0.5))
        px = np.ones((h, w, 4), np.float32); px[..., :3] = np.clip(s.img * k[..., None], 0, 1)
        im = bpy.data.images.new(name, w, h)
        im.pixels.foreach_set(px.ravel()); im.filepath_raw = os.path.join(TEX, name + ".png"); im.file_format = "PNG"; im.save()
        return im

def paint_rect():
    p = Paint(1.5, 1.0); e, u, L = p.edges(0.27); inner = 0.33
    inside = (e > inner).astype(float)
    p.field(inside)
    cx, cy = np.abs(p.X) - (1.5 - inner), np.abs(p.Y) - (1.0 - inner)
    q, t = np.hypot(cx, cy), np.arctan2(cy, cx)
    lob = 0.9 + 0.1 * np.abs(np.cos(4 * t))
    for k, c in ((0.46, OCHRE), (0.44, INDIGO), (0.25, OCHRE), (0.235, TEAL)): p.put(q / lob - k, c, inside)
    for k in range(5):
        a = math.pi + math.pi / 2 * (k + 0.5) / 5
        p.flower(cx - 0.34 * math.cos(a), cy - 0.34 * math.sin(a), 0.042, (CREAM, RUST, OCHRE), 6, inside)
    for s in (-1, 1):
        x = p.X - s * 0.86
        p.put((np.abs(x) / 0.13 + np.abs(p.Y) / 0.1 - 1) * 0.08, OCHRE); p.put((np.abs(x) / 0.11 + np.abs(p.Y) / 0.08 - 1) * 0.08, INDIGO); p.flower(x, p.Y, 0.045, (CREAM, RUST, OCHRE))
    p.medal(p.X, p.Y, 0.76, 0.55)
    p.frame(e, u, L, 0.27)
    return p.save("T_Decor_Rug_Rect", e)

def paint_runner():
    p = Paint(0.6, 2.0); e, u, L = p.edges(0.19)
    p.field((e > 0.25).astype(float), 0.2)
    for i in range(5): p.medal(p.X, p.Y - (i - 2) * 0.68, 0.3, 0.32, 6)
    p.frame(e, u, L, 0.19)
    return p.save("T_Decor_Rug_Runner", e)

def paint_round():
    p = Paint(1.2, 1.2); r, t = np.hypot(p.X, p.Y), np.arctan2(p.Y, p.X); e = 1.2 - r
    p.field((e > 0.35).astype(float), 0.24)
    p.medal(p.X, p.Y, 0.66, 0.66)
    p.frame(e, t * 6.3 / TAU, 6.3, 0.29)
    return p.save("T_Decor_Rug_Round", e)

def strand(bm, a, d, l):
    """One knotted fringe strand from a in direction d."""
    a, d = Vector(a), Vector(d).normalized()
    s = Vector((-d.y, d.x, 0))
    d = (d + s * rnd.uniform(-0.25, 0.25)).normalized()
    pb, pz = dc.new_part()
    rows = [[pb.verts.new(a + d * l * t + s * w + Vector((0, 0, h))) for w, h in ((-w0, 0.002), (0, 0.004 + hh), (w0, 0.002))] for t, w0, hh in ((-0.1, 0.012, 0.012), (0.2, 0.013, 0.016), (0.32, 0.008, 0.008), (1.0, 0.015, 0.004))]
    for x, y in zip(rows[:-1], rows[1:]):
        for k in range(2):
            f = pb.faces.new((x[k], x[k + 1], y[k + 1], y[k]))
            f.normal_update()
            if f.normal.z < 0: f.normal_flip()
            f[pz] = Z["fringe"]
    dc.merge(bm, pb)

def wave(x, y): return 0.016 + 0.0035 * (math.sin(2.1 * x + 0.8 * y) + math.sin(1.3 * y - 1.1 * x + 1)) + 0.004 * math.sin(5 * x + 2) * math.sin(4.3 * y)

def rug_mesh(hx, hy, round_=False):
    bm = dc.new_mesh(); pb, pz = dc.new_part()
    if round_: w, rows = 64, 10
    else: w, rows = int(hx * 12) + 2, int(hy * 12) + 2
    def at(k, i):
        if round_: return math.cos(TAU * i / w) * hx * (k + 1) / rows, math.sin(TAU * i / w) * hx * (k + 1) / rows
        return -hx + 2 * hx * i / (w - 1), -hy + 2 * hy * k / (rows - 1)
    vs = [[pb.verts.new((*at(k, i), wave(*at(k, i)))) for i in range(w)] for k in range(rows)]
    up = lambda *q: pb.faces.new(q)
    for k in range(rows - 1):
        for i in range(w if round_ else w - 1):
            j = (i + 1) % w
            f = up(vs[k][i], vs[k][j], vs[k + 1][j], vs[k + 1][i])
    if round_:
        c = pb.verts.new((0, 0, wave(0, 0)))
        for i in range(w): up(vs[0][i], vs[0][(i + 1) % w], c)
    for f in pb.faces:
        f.normal_update()
        if f.normal.z < 0: f.normal_flip()
    rim = [e for e in pb.edges if e.is_boundary]
    for a, b, o in [(e.verts[0], e.verts[1], (e.verts[0].co + e.verts[1].co) / 2) for e in rim]:       # edge down to the floor
        f = pb.faces.new((a, b, pb.verts.new((b.co.x * 1.004, b.co.y * 1.004, 0)), pb.verts.new((a.co.x * 1.004, a.co.y * 1.004, 0))))
        f.normal_update()
        if f.normal.dot(Vector((o.x, o.y, 0))) < 0: f.normal_flip()
    for f in pb.faces: f[pz] = GLOW                                   # slot 1 = the painted rug
    dc.merge(bm, pb)
    return bm

def fringe(bm, hx, hy, along):
    n = int(hx * 2 / 0.036)
    for s in (-1, 1):
        for i in range(n):
            q = -hx + (i + 0.5) * 2 * hx / n
            strand(bm, (q, s * hy, 0) if along == "x" else (s * hy, q, 0), (0, s, 0) if along == "x" else (s, 0, 0), rnd.uniform(0.1, 0.13))

def rug_runner(): bm = rug_mesh(0.6, 2.0); fringe(bm, 0.6, 2.0, "x"); return bm
def rug_rect(): bm = rug_mesh(1.5, 1.0); fringe(bm, 1.0, 1.5, "y"); return bm
def rug_round():
    bm = rug_mesh(1.2, 1.2, True)
    for i in range(150):
        a = TAU * i / 150
        strand(bm, (math.cos(a) * 1.2, math.sin(a) * 1.2, 0), (math.cos(a), math.sin(a), 0), rnd.uniform(0.06, 0.08))
    return bm

def rug_uv(ob, hx, hy):
    uv = ob.data.uv_layers.active.data
    for p in ob.data.polygons:
        if p.material_index != 1: continue
        for li in p.loop_indices:
            v = ob.data.vertices[ob.data.loops[li].vertex_index].co
            uv[li].uv = (min(0.999, max(0.001, (v.x + hx) / (2 * hx))), min(0.999, max(0.001, (v.y + hy) / (2 * hy))))

# ---------------------------------------------------------------- plant pots (the plants themselves are the pack's, added in Unity)
def rect(hx, hy, cx=0, cy=0): return [(cx - hx, cy - hy), (cx + hx, cy - hy), (cx + hx, cy + hy), (cx - hx, cy + hy)]

def soil(bm, pts, h, rx, ry):
    dc.prism_z(bm, Z["soil"], pts, h - 0.08, h)
    for i in range(10): blob(bm, "soil", (rnd.uniform(-1, 1) * rx, rnd.uniform(-1, 1) * ry, h - 0.01), rnd.uniform(0.02, 0.05), 0.5)

def jar(bm, prof, h, r, sides=40):
    lathe(bm, "clay_soft", prof, sides=sides)
    ring(bm, "clay_rim", [(h - 0.06, r * 0.97), (h - 0.05, r + 0.035), (h - 0.02, r + 0.05), (h + 0.01, r + 0.04), (h + 0.015, r), (h, r - 0.035), (h - 0.1, r - 0.045)], sides=sides)

def band(bm, z, h, r, t, n):
    """Raised rings with carved triangles between them, round a pot."""
    for k in range(n): dc.zigzag(bm, Z[z], -math.pi * r / n, math.pi * r / n, h, t, -r, 0.016, 1, matrix=rz(TAU * k / n))
    for s in (-1, 1):
        c = h + s * t * 0.7
        ring(bm, z, [(c - 0.008, r - 0.02), (c - 0.006, r + 0.008), (c + 0.006, r + 0.008), (c + 0.008, r - 0.02)], sides=40)

def pot_crack(bm, a, pts):
    """pts = (height, radius) down the pot."""
    dc.crack(bm, Z["crack"], [Vector((math.cos(a + (0.05 if i % 2 else -0.04)) * (r + 0.004), math.sin(a + (0.05 if i % 2 else -0.04)) * (r + 0.004), h)) for i, (h, r) in enumerate(pts)], 0.02, (math.cos(a), math.sin(a), 0.1))

def plant_palm():
    bm = dc.new_mesh()
    jar(bm, [(0, 0.2), (0.03, 0.225), (0.07, 0.22), (0.1, 0.2), (0.2, 0.26), (0.34, 0.335), (0.46, 0.355), (0.56, 0.335), (0.66, 0.27), (0.74, 0.23), (0.76, 0.22)], 0.82, 0.23)
    band(bm, "clay_rim", 0.45, 0.35, 0.07, 24)
    for s in (-1, 1):
        pts = [(s * 0.23, 0, 0.75), (s * 0.35, 0, 0.77), (s * 0.4, 0, 0.7), (s * 0.385, 0, 0.6), (s * 0.31, 0, 0.56)]
        for a, b in zip(pts[:-1], pts[1:]):
            dc.rod(bm, Z["clay_rim"], a, b, 0.028, sides=10); blob(bm, "clay_rim", b, 0.029, jit=0)
    pot_crack(bm, -1.1, [(0.68, 0.26), (0.63, 0.295), (0.585, 0.325), (0.555, 0.336)]); pot_crack(bm, -2.1, [(0.33, 0.33), (0.28, 0.305), (0.22, 0.272), (0.17, 0.243)])
    soil(bm, disc(0.2, 24), 0.79, 0.1, 0.1)
    return done(bm)

def plant_bush():
    bm = dc.new_mesh()
    jar(bm, [(0, 0.14), (0.02, 0.155), (0.05, 0.15), (0.14, 0.19), (0.24, 0.215), (0.28, 0.205)], 0.34, 0.2)
    band(bm, "clay_rim", 0.2, 0.205, 0.05, 18)
    pot_crack(bm, -1.3, [(0.14, 0.192), (0.11, 0.18), (0.08, 0.167), (0.05, 0.155)])
    soil(bm, disc(0.17, 20), 0.31, 0.1, 0.1)
    return done(bm)

def plant_flowers():
    """Stone plant box, 1.18 x 0.5 m, carved like the pack's chests."""
    bm = dc.new_mesh(); X, Y = 0.52, 0.18
    hollow(bm, "stone", rect(X, Y), rect(X - 0.07, Y - 0.06), 0.06, 0.4, 0.26)
    for i, x in enumerate((-0.4, 0.4)): dc.block(bm, Z["stone_dim"], (x, 0, 0.05), (0.26, 0.44, 0.1), bevel=0.025, chips=1, seed=i + 2)
    dc.block(bm, Z["stone"], (0, 0, 0.105), (1.12, 0.44, 0.07), bevel=0.025, chips=1, seed=9)
    for sy in (-1, 1):                                         # rim stones
        for i in range(3): dc.block(bm, Z["stone_rim"], ((i - 1) * 0.395, sy * 0.185, 0.41 + rnd.uniform(-0.004, 0.004)), (0.385, 0.13, 0.085), bevel=0.025, chips=1 if (i + sy) % 2 else 0, seed=i * 5 + sy)
    for sx in (-1, 1):
        dc.block(bm, Z["stone_rim"], (sx * 0.53, 0, 0.408), (0.13, 0.26, 0.085), bevel=0.025, seed=40 + sx)
        for sy in (-1, 1): dc.block(bm, Z["stone"], (sx * 0.5, sy * 0.165, 0.255), (0.11, 0.1, 0.26), bevel=0.02, seed=sx * 3 + sy)      # corner posts
    for s in (0, math.pi):
        m = rz(s)
        dc.zigzag(bm, Z["stone_rim"], -0.44, 0.44, 0.335, 0.05, -Y, 0.025, 9, matrix=m)
        for i in range(3):
            mm = m @ Matrix.Translation(((i - 1) * 0.29, 0, 0))
            dc.prism(bm, Z["stone_rim"], ARCH(0.115, 0.14, 0.305), -Y - 0.018, -Y + 0.02, matrix=mm)
            dc.prism(bm, Z["tile"], ARCH(0.085, 0.15, 0.275), -Y - 0.024, -Y + 0.02, matrix=mm)
            rosette(bm, "stone_rim", mm @ Vector((0, -Y - 0.024, 0.205)), m.to_3x3() @ FACE, 0.04)
    dc.crack(bm, Z["crack"], [(0.145, -Y, 0.31), (0.13, -Y, 0.26), (0.155, -Y, 0.22), (0.14, -Y, 0.16)], 0.016, (0, -1, 0))
    soil(bm, rect(X - 0.06, Y - 0.05), 0.37, 0.38, 0.08)
    return done(bm)

def plant_hanging():
    bm = dc.new_mesh()
    jar(bm, [(0, 0.05), (0.02, 0.09), (0.07, 0.14), (0.14, 0.17), (0.2, 0.175), (0.21, 0.165)], 0.25, 0.165)
    band(bm, "clay_rim", 0.14, 0.168, 0.035, 18)
    lathe(bm, "brass", [(-0.05, 0.005), (-0.03, 0.022), (-0.01, 0.015), (0.0, 0.05)], sides=14)
    for i in range(3):
        a = TAU * i / 3 + 0.5
        top, low, n = Vector((0, 0, 0.78)), Vector((math.cos(a) * 0.195, math.sin(a) * 0.195, 0.25)), 14
        for k in range(n): dc.rod(bm, Z["brass"], low.lerp(top, k / n), low.lerp(top, (k + 0.8) / n), 0.011 if k % 2 else 0.006, sides=6)      # chain
    ring(bm, "brass", [(-0.008, 0.028), (-0.008, 0.042), (0.008, 0.042), (0.008, 0.028)], at=(0, 0, 0.82), sides=16, rot=FACE)
    dc.rod(bm, Z["brass"], (0, 0, 0.85), (0, 0, 0.95), 0.008, sides=8)
    lathe(bm, "brass", [(0.94, 0.06), (0.95, 0.065), (0.965, 0.05)], sides=18)
    soil(bm, disc(0.135, 18), 0.22, 0.08, 0.08)
    for i in range(9):                                         # trailing vines
        a = TAU * i / 9 + 0.3; n = 4 + (i * 2) % 4
        x, y = math.cos(a) * 0.22, math.sin(a) * 0.22
        dc.rod(bm, Z["leaf_dark"], (x * 0.5, y * 0.5, 0.24), (x, y, 0.27), 0.006, sides=5)
        dc.rod(bm, Z["leaf_dark"], (x, y, 0.27), (x * 1.1, y * 1.1, 0.25 - n * 0.075), 0.006, sides=5)
        for k in range(n):
            for s in (-0.9, 0.9):
                leaf(bm, "leaf" if (k + i) % 2 else "leaf_dark", (x * 1.05, y * 1.05, 0.24 - k * 0.075), a + s, 0.1, 0.085, 0.015, 0.07, segs=3, thick=0.005)
    return done(bm, floor=True)

# ---------------------------------------------------------------- build
TEX = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../Textures/Decor"))
os.makedirs(TEX, exist_ok=True)
dc.reset_scene()
water, fall = dc.extra_material("M_Decor_Water", (0.12, 0.45, 0.5, 1)), dc.extra_material("M_Decor_WaterFall", (0.75, 0.92, 0.95, 1))
rugs = {"Rug_Rect": (paint_rect, 1.5, 1.0), "Rug_Runner": (paint_runner, 0.6, 2.0), "Rug_Round": (paint_round, 1.2, 1.2)}
pieces = [("Fountain_Tiered", fountain_tiered, water_tiered, fall_tiered), ("Fountain_Wall", fountain_wall, water_wall, fall_wall), ("Fountain_Basin", fountain_basin, water_basin, None),
          ("Rug_Runner", rug_runner, None, None), ("Rug_Rect", rug_rect, None, None), ("Rug_Round", rug_round, None, None),
          ("Plant_PalmJar", plant_palm, None, None), ("Plant_BushPot", plant_bush, None, None), ("Plant_FlowerPlanter", plant_flowers, None, None), ("Plant_HangingPot", plant_hanging, None, None)]
solids, waters = [], []
for name, make, make_water, make_fall in pieces:
    mat = None
    if name in rugs:
        paint, hx, hy = rugs[name]
        mat = dc.extra_material("M_Decor_" + name, (1, 1, 1, 1))
        tx = mat.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = paint()
        mat.node_tree.links.new(tx.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    ob = dc.make_object(name, make(), ZONES, ATLAS, extra=mat)
    dc.shade(ob, 40)
    if mat: rug_uv(ob, hx, hy)
    solids.append(ob)
    if make_water: waters.append((ob, water_object(name + "_Water", make_water(), water)))
    if make_fall: waters.append((ob, water_object(name + "_Fall", make_fall(), fall)))
for _, w in waters: dc.shade(w, 60)
dc.export_fbx(solids + [w for _, w in waters], OUT_FBX)
for ob, w in waters: w.parent = ob                       # so the water follows its fountain in the preview
dc.preview(solids, OUT_RENDER, OUT_BLEND, row_width=11.0)
