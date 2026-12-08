# AI-assisted: Claude Code, 08.12.2026, palace decor batch 10 (fountains with water, rugs, potted plants) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch10.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Same pack language (decor_common.py). Mesh "X" becomes prefab P_Decor_X; mesh "X_Water" is its water (material
# M_Decor_Water, remapped to the Toon pack water TFD_Water_Shallow_01A in Unity).
import sys, os, math, random
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.dont_write_bytecode = True
import bpy, bmesh
from mathutils import Vector, Matrix
import decor_common as dc

ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = sys.argv[sys.argv.index("--") + 1:][:4]
dc.PALETTE.update({
    "leaf":      (dc.swatch("veg", 3), 0.10, 0.45),
    "leaf_dark": (dc.swatch("veg", 4), 0.15, 0.55),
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

# ---------------------------------------------------------------- fountains
OCT = rz3(math.pi / 8)     # octagon with a flat side to the front

def octagon_basin(bm, R, h, ledge, floor=0.14):
    lathe(bm, "stone", [(0, R), (0.07, R), (0.1, R - 0.06)], sides=8, rot=OCT)                                                    # step
    lathe(bm, "stone", [(0.1, R - 0.1), (h - 0.1, R - 0.1), (h - 0.1, R - ledge), (floor, R - ledge - 0.02)], sides=8, rot=OCT)   # wall + floor
    ring(bm, "stone_rim", [(h - 0.1, R - 0.05), (h - 0.06, R), (h, R), (h, R - ledge - 0.03), (h - 0.1, R - ledge - 0.03)], sides=8, rot=OCT)   # sitting ledge
    ring(bm, "teal", [(floor + 0.01, R - ledge - 0.005), (h - 0.1, R - ledge - 0.005),
                      (h - 0.1, R - ledge - 0.025), (floor + 0.01, R - ledge - 0.025)], sides=8, rot=OCT)                         # tiles inside
    ap = (R - 0.1) * math.cos(math.pi / 8)
    side = 2 * (R - 0.1) * math.sin(math.pi / 8)
    n = max(1, int(side / 0.55))
    w = side / n * 0.34
    for k in range(8):
        for i in range(n):
            m = rz(k * math.pi / 4) @ Matrix.Translation(((i - (n - 1) / 2) * side / n, 0, 0))
            dc.prism(bm, Z["stone_rim"], dc.arch_outline(w, 0.13, h * 0.45, h - 0.13, n=4), -ap - 0.025, -ap + 0.02, matrix=m)
            dc.prism(bm, Z["teal"], dc.arch_outline(w * 0.72, 0.15, h * 0.43, h - 0.17, n=4), -ap - 0.04, -ap + 0.02, matrix=m)

def bowl(bm, z0, r, h):
    lathe(bm, "stone", [(z0, r * 0.22), (z0 + h * 0.3, r * 0.6), (z0 + h * 0.75, r * 0.93), (z0 + h * 0.75, r * 0.85), (z0 + h * 0.45, r * 0.5)], sides=16)
    ring(bm, "stone_rim", [(z0 + h * 0.72, r * 0.94), (z0 + h * 0.82, r), (z0 + h, r), (z0 + h, r * 0.86), (z0 + h * 0.72, r * 0.84)], sides=16)
    for i in range(8):
        a = TAU * i / 8
        dc.dome(bm, Z["gold"], (math.cos(a) * r * 0.98, math.sin(a) * r * 0.98, z0 + h * 0.9), (math.cos(a), math.sin(a), 0), h * 0.12, h * 0.08, sides=6)

def fountain_tiered():
    bm = dc.new_mesh()
    octagon_basin(bm, 1.62, 0.5, 0.36)
    lathe(bm, "stone", [(0.13, 0.5), (0.52, 0.5), (0.56, 0.42), (0.6, 0.3)], sides=8, rot=OCT)
    lathe(bm, "stone_rim", [(0.58, 0.28), (0.66, 0.3), (0.72, 0.17), (0.95, 0.14), (1.02, 0.22), (1.08, 0.2)], sides=12)
    bowl(bm, 1.02, 0.82, 0.3)
    lathe(bm, "stone_rim", [(1.12, 0.2), (1.36, 0.16), (1.4, 0.1), (1.6, 0.085), (1.66, 0.14), (1.7, 0.12)], sides=12)
    bowl(bm, 1.62, 0.45, 0.22)
    lathe(bm, "stone_rim", [(1.7, 0.1), (1.86, 0.08), (1.9, 0.05), (1.98, 0.05)], sides=10)
    lathe(bm, "gold", [(1.97, 0.045), (2.0, 0.085), (2.06, 0.1), (2.12, 0.07), (2.18, 0.03), (2.22, 0.022)], sides=8)
    return done(bm)

def fountain_basin():
    bm = dc.new_mesh()
    octagon_basin(bm, 2.7, 0.46, 0.42)
    for k in range(8):
        a = math.pi / 8 + k * math.pi / 4
        x, y = math.cos(a) * 2.48, math.sin(a) * 2.48
        lathe(bm, "stone", [(0, 0.27), (0.56, 0.24), (0.6, 0.28), (0.66, 0.28)], at=(x, y, 0), sides=8)
        dc.dome(bm, Z["gold"], (x, y, 0.66), (0, 0, 1), 0.16, 0.15, sides=8)
    return done(bm)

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

def hollow_ring(bm, z, outer, inner, z0, z1):
    pb, pz = dc.new_part()
    mk = lambda pts, h: [pb.verts.new((x, y, h)) for x, y in pts]
    loops = [mk(outer, z0), mk(outer, z1), mk(inner, z1), mk(inner, z0)]
    n = len(outer)
    for k in range(4):
        a, b = loops[k], loops[(k + 1) % 4]
        for i in range(n):
            j = (i + 1) % n
            pb.faces.new((a[i], a[j], b[j], b[i]))
    dc._finish_part(bm, pb, pz, Z[z])

WALL_OUT = [(-0.6, -0.1), (-0.6, -0.45), (-0.34, -0.72), (0.34, -0.72), (0.6, -0.45), (0.6, -0.1)]
WALL_IN = [(-0.48, -0.2), (-0.48, -0.4), (-0.29, -0.6), (0.29, -0.6), (0.48, -0.4), (0.48, -0.2)]

def fountain_wall():
    bm = dc.new_mesh()
    grow = lambda s: [(x * s, (y + 0.1) * s - 0.1) for x, y in WALL_OUT]
    dc.prism_z(bm, Z["stone"], grow(1.06), 0, 0.08)
    hollow(bm, "stone", grow(0.96), WALL_IN, 0.08, 0.5, 0.14)
    hollow_ring(bm, "stone_rim", grow(1.04), [(x * 0.98, y) for x, y in WALL_IN], 0.48, 0.58)
    dc.prism(bm, Z["stone"], dc.arch_outline(0.66, 0, 1.35, 1.95), -0.14, 0)
    dc.prism(bm, Z["stone_rim"], dc.arch_outline(0.52, 0.5, 1.3, 1.78), -0.18, -0.1)
    dc.prism(bm, Z["teal"], dc.arch_outline(0.44, 0.5, 1.27, 1.68), -0.195, -0.1)
    dc.band(bm, Z["gold"], dc.arch_outline(0.4, 0.62, 1.25, 1.6), -0.2, 0.025, 0.02)
    for sx in (-1, 1):
        dc.box(bm, Z["stone_rim"], (sx * 0.62, -0.1, 0.68), (0.14, 0.2, 1.36), bevel=0.015)
        dc.box(bm, Z["stone_rim"], (sx * 0.62, -0.12, 1.39), (0.2, 0.24, 0.08), bevel=0.015)
    face = Matrix.Rotation(math.pi / 2, 3, "X")       # local +Z -> -Y (out of the wall): brass rosette with the spout
    lathe(bm, "gold_dark", [(0, 0.19), (0.03, 0.19), (0.05, 0.14)], at=(0, -0.19, 1.15), sides=12, rot=face)
    for i in range(8):
        a = TAU * i / 8
        dc.dome(bm, Z["gold"], (math.cos(a) * 0.15, -0.225, 1.15 + math.sin(a) * 0.15), (0, -1, 0), 0.03, 0.02, sides=6)
    dc.dome(bm, Z["gold"], (0, -0.23, 1.15), (0, -1, 0), 0.1, 0.09)
    dc.rod(bm, Z["gold"], (0, -0.28, 1.14), (0, -0.38, 1.1), 0.03)
    return done(bm)

# ---- water meshes (one transparent material, flat surfaces plus thin falling streams)
def w_poly(bm, pts, h):
    f = bm.faces.new([bm.verts.new((x, y, h)) for x, y in pts])
    f.normal_update()
    if f.normal.z < 0: f.normal_flip()

def disc(r, n=32, cx=0.0, cy=0.0, off=0.0):
    return [(cx + math.cos(TAU * i / n + off) * r, cy + math.sin(TAU * i / n + off) * r) for i in range(n)]

def w_stream(bm, az, r0, z0, r1, z1, w=0.06, segs=5, centre=(0, 0)):
    """A thin arc of falling water: two crossed ribbons, so it shows from every side."""
    out, side = Vector((math.cos(az), math.sin(az), 0)), Vector((-math.sin(az), math.cos(az), 0))
    for flat in (side, out):
        prev = None
        for k in range(segs + 1):
            t = k / segs
            p = Vector((centre[0], centre[1], 0)) + out * (r0 + (r1 - r0) * t) + Vector((0, 0, z0 + (z1 - z0) * t * t))
            ww = w * (0.6 + 0.5 * t) * 0.5
            cur = (bm.verts.new(p - flat * ww), bm.verts.new(p + flat * ww))
            if prev:                                     # both sides: the Toon water shader culls back faces
                quad = (prev[0], prev[1], cur[1], cur[0])
                bm.faces.new(quad)
                bm.faces.new([bm.verts.new(v.co) for v in reversed(quad)])
            prev = cur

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

def water_tiered():
    bm = bmesh.new()
    w_poly(bm, disc(1.245, 8, off=math.pi / 8), 0.39)
    w_poly(bm, disc(0.71, 16), 1.29)
    w_poly(bm, disc(0.39, 16), 1.815)
    for i in range(8): w_stream(bm, TAU * (i + 0.5) / 8, 0.79, 1.325, 1.02, 0.39)
    for i in range(6): w_stream(bm, TAU * (i + 0.5) / 6, 0.43, 1.845, 0.58, 1.29, w=0.045)
    for i in range(4): w_stream(bm, TAU * (i + 0.5) / 4, 0.02, 2.22, 0.24, 1.815, w=0.03)
    return bm

def water_wall():
    bm = bmesh.new()
    w_poly(bm, WALL_IN, 0.46)
    w_stream(bm, -math.pi / 2, 0.0, 1.1, 0.06, 0.46, w=0.06, centre=(0, -0.38))
    return bm

def water_basin():
    bm = bmesh.new()
    w_poly(bm, disc(2.265, 8, off=math.pi / 8), 0.34)
    return bm

# ---------------------------------------------------------------- rugs (stacked layers, 5 mm steps)
def rect(hx, hy, cx=0, cy=0): return [(cx - hx, cy - hy), (cx + hx, cy - hy), (cx + hx, cy + hy), (cx - hx, cy + hy)]
def diamond(hx, hy, cx=0, cy=0): return [(cx - hx, cy), (cx, cy - hy), (cx + hx, cy), (cx, cy + hy)]
def star(r, inner, n=8): return [(math.cos(math.pi * i / n) * (inner if i % 2 else r), math.sin(math.pi * i / n) * (inner if i % 2 else r)) for i in range(2 * n)]
def layer(bm, z, pts, k): dc.prism_z(bm, Z[z], pts, 0.0, 0.012 + 0.005 * k)

def fringe(bm, hx, hy):
    n = int(hx * 2 / 0.08)
    for s in (-1, 1):
        for i in range(n):
            dc.box(bm, Z["cream"], (-hx + (i + 0.5) * 2 * hx / n, s * (hy + 0.04), 0.005), (0.035, 0.1, 0.01))

def rug_runner():
    bm = dc.new_mesh(); hx, hy = 0.6, 2.0
    layer(bm, "red_top", rect(hx, hy), 0); layer(bm, "gold_dark", rect(hx - 0.07, hy - 0.07), 1)
    layer(bm, "blue", rect(hx - 0.1, hy - 0.1), 2); layer(bm, "gold_dark", rect(hx - 0.2, hy - 0.2), 3)
    layer(bm, "red_top", rect(hx - 0.22, hy - 0.22), 4)
    for i in range(5):
        y = (i - 2) * 0.7
        layer(bm, "gold_dark", diamond(0.3, 0.32, 0, y), 5); layer(bm, "blue", diamond(0.25, 0.27, 0, y), 6); layer(bm, "cream", diamond(0.1, 0.11, 0, y), 7)
    fringe(bm, hx, hy)
    return done(bm)

def rug_rect():
    bm = dc.new_mesh(); hx, hy = 1.5, 1.0      # 3 x 2 m, long side along X
    layer(bm, "red_top", rect(hx, hy), 0); layer(bm, "gold_dark", rect(hx - 0.08, hy - 0.08), 1)
    layer(bm, "blue", rect(hx - 0.11, hy - 0.11), 2); layer(bm, "gold_dark", rect(hx - 0.28, hy - 0.28), 3)
    layer(bm, "red_top", rect(hx - 0.31, hy - 0.31), 4)
    for s in (-1, 1):
        for i in range(13): layer(bm, "gold_dark", diamond(0.06, 0.06, (i - 6) * 0.21, s * (hy - 0.195)), 5)
        for i in range(7): layer(bm, "gold_dark", diamond(0.06, 0.06, s * (hx - 0.195), (i - 3) * 0.21), 5)
        for sy in (-1, 1):
            cx, cy = s * (hx - 0.31), sy * (hy - 0.31)
            layer(bm, "blue", [(cx, cy), (cx - s * 0.4, cy), (cx, cy - sy * 0.4)], 5)
    layer(bm, "gold_dark", diamond(0.82, 0.52), 6); layer(bm, "blue", diamond(0.76, 0.47), 7)
    layer(bm, "gold_dark", star(0.34, 0.22), 8); layer(bm, "cream", star(0.28, 0.17), 9); layer(bm, "red_top", disc(0.09, 12), 10)
    fb = dc.new_mesh(); fringe(fb, hy, hx); dc.add(bm, fb, rz(math.pi / 2))     # fringe on the short ends
    return done(bm)

def rug_round():
    bm = dc.new_mesh()
    layer(bm, "red_top", disc(1.2), 0); layer(bm, "gold_dark", disc(1.1), 1); layer(bm, "blue", disc(1.06), 2)
    layer(bm, "gold_dark", disc(0.82), 3); layer(bm, "red_top", disc(0.78), 4)
    for i in range(16):
        a = TAU * i / 16
        layer(bm, "gold_dark", disc(0.055, 6, math.cos(a) * 0.94, math.sin(a) * 0.94), 5)
    layer(bm, "gold_dark", star(0.66, 0.4), 5); layer(bm, "blue", star(0.58, 0.34), 6); layer(bm, "cream", star(0.3, 0.17), 7); layer(bm, "red_top", disc(0.1, 12), 8)
    return done(bm)

# ---------------------------------------------------------------- plants
def pot(bm, clay, r, h, trim):
    lathe(bm, clay, [(0, r * 0.6), (h * 0.06, r * 0.64), (h * 0.55, r * 0.95), (h * 0.82, r * 0.92)], sides=12)
    ring(bm, clay, [(h * 0.8, r * 0.9), (h * 0.86, r * 1.06), (h, r * 1.06), (h, r * 0.88), (h * 0.8, r * 0.85)], sides=12)
    ring(bm, trim, [(h * 0.52, r * 0.9), (h * 0.52, r * 0.97), (h * 0.66, r * 0.98), (h * 0.66, r * 0.9)], sides=12)
    lathe(bm, "soil", [(h * 0.8, r * 0.88), (h * 0.93, r * 0.88)], sides=12)

def plant_palm():
    bm = dc.new_mesh()
    lathe(bm, "clay", [(0, 0.2), (0.05, 0.22), (0.3, 0.34), (0.5, 0.36), (0.66, 0.27), (0.74, 0.22)], sides=14)
    ring(bm, "clay", [(0.72, 0.22), (0.78, 0.28), (0.83, 0.28), (0.83, 0.2), (0.72, 0.18)], sides=14)
    ring(bm, "teal", [(0.4, 0.33), (0.4, 0.365), (0.5, 0.37), (0.5, 0.33)], sides=14)
    for h, r in ((0.385, 0.366), (0.515, 0.364)):
        ring(bm, "gold", [(h - 0.01, r - 0.03), (h - 0.01, r + 0.008), (h + 0.01, r + 0.008), (h + 0.01, r - 0.03)], sides=14)
    lathe(bm, "soil", [(0.72, 0.2), (0.79, 0.2)], sides=14)
    lathe(bm, "wood", [(0.78, 0.07), (0.9, 0.06), (0.92, 0.075), (1.04, 0.06), (1.06, 0.07), (1.16, 0.04)], sides=8)
    for i in range(7): frond(bm, (0, 0, 1.1), TAU * i / 7 + 0.1, 0.8, 0.62, 0.62)
    for i in range(4): frond(bm, (0, 0, 1.12), TAU * i / 4 + 0.5, 0.5, 0.75, 0.25)
    return done(bm)

def plant_bush():
    bm = dc.new_mesh()
    pot(bm, "terracotta", 0.2, 0.32, "cream")
    blob(bm, "leaf_dark", (0, 0, 0.46), 0.2)
    for i in range(6):
        a = TAU * i / 6
        blob(bm, "leaf" if i % 2 else "leaf_dark", (math.cos(a) * 0.14, math.sin(a) * 0.14, 0.42 + 0.05 * (i % 2)), 0.13)
    blob(bm, "leaf", (0.02, -0.02, 0.6), 0.13)
    for i in range(9):
        a = TAU * i / 9 + 0.2
        leaf(bm, "leaf", (math.cos(a) * 0.16, math.sin(a) * 0.16, 0.42 + 0.07 * (i % 3)), a, 0.16, 0.08, 0.1, 0.06, segs=2)
    return done(bm)

def plant_flowers():
    bm = dc.new_mesh()
    hollow(bm, "stone", rect(0.55, 0.2), rect(0.48, 0.14), 0.05, 0.38, 0.26)
    hollow_ring(bm, "stone_rim", rect(0.59, 0.24), rect(0.48, 0.14), 0.34, 0.4)
    for sx in (-1, 1): dc.box(bm, Z["stone_rim"], (sx * 0.45, 0, 0.03), (0.16, 0.36, 0.06), bevel=0.01)
    for i in range(3):
        for s in (0, math.pi):
            dc.prism(bm, Z["teal"], dc.arch_outline(0.1, 0.09, 0.2, 0.3, n=4), -0.215, -0.19, matrix=rz(s) @ Matrix.Translation(((i - 1) * 0.34, 0, 0)))
    dc.prism_z(bm, Z["soil"], rect(0.48, 0.14), 0.27, 0.35)
    cols = ["pink", "yellow", "cream", "pink", "red_top", "yellow", "pink", "cream", "red_top"]
    for i in range(9):
        x, y = -0.42 + i * 0.105, rnd.uniform(-0.08, 0.08)
        for k in range(5):
            leaf(bm, "leaf" if k % 2 else "leaf_dark", (x, y, 0.35), TAU * k / 5 + i, 0.18, 0.07, 0.22, 0.12, segs=3)
        h = 0.56 + 0.05 * ((i * 2) % 3)
        dc.rod(bm, Z["leaf_dark"], (x, y, 0.34), (x, y, h), 0.008, sides=5)
        flower(bm, cols[i], (x, y, h), 0.085)
    return done(bm)

def plant_hanging():
    bm = dc.new_mesh()
    pot(bm, "terracotta", 0.17, 0.24, "teal")
    for i in range(3):
        a = TAU * i / 3
        dc.rod(bm, Z["brass"], (math.cos(a) * 0.175, math.sin(a) * 0.175, 0.23), (0, 0, 0.78), 0.007, sides=5)
    lathe(bm, "gold", [(0.76, 0.02), (0.78, 0.035), (0.8, 0.02)], sides=8)
    dc.rod(bm, Z["brass"], (0, 0, 0.79), (0, 0, 0.95), 0.008, sides=5)
    lathe(bm, "gold", [(0.94, 0.05), (0.96, 0.05)], sides=8)
    for i in range(10):
        a = TAU * i / 10
        leaf(bm, "leaf" if i % 2 else "leaf_dark", (math.cos(a) * 0.06, math.sin(a) * 0.06, 0.22), a, 0.26, 0.09, 0.24, 0.3, segs=4)
    for i in range(7):                                   # trailing vines
        a = TAU * i / 7 + 0.3
        n = 4 + i % 3
        x, y = math.cos(a) * 0.2, math.sin(a) * 0.2
        dc.rod(bm, Z["leaf_dark"], (x, y, 0.25), (x * 1.15, y * 1.15, 0.25 - n * 0.085), 0.006, sides=4)
        for k in range(n):
            for s in (-0.9, 0.9):
                leaf(bm, "leaf" if k % 2 else "palm", (x * 1.08, y * 1.08, 0.22 - k * 0.085), a + s, 0.09, 0.06, 0.01, 0.06, segs=2, thick=0.005)
    return done(bm, floor=True)

# ---------------------------------------------------------------- kitchen
def kitchen_oven():
    bm = dc.new_mesh()
    lathe(bm, "stone", [(0, 0.72), (0.1, 0.72), (0.13, 0.68)], sides=12)
    lathe(bm, "clay", [(0.12, 0.62), (0.35, 0.64), (0.7, 0.56), (0.92, 0.42), (0.98, 0.4)], sides=14)
    ring(bm, "terracotta", [(0.95, 0.4), (0.98, 0.46), (1.05, 0.46), (1.05, 0.31), (0.95, 0.3)], sides=14)        # mouth of the tandoor
    lathe(bm, "dark", [(0.95, 0.31), (0.99, 0.31)], sides=14)
    for i in range(7):
        a = TAU * i / 7
        blob(bm, "dark", (math.cos(a) * 0.17, math.sin(a) * 0.17, 1.0), 0.05, 0.6)
    dc.lathe(bm, GLOW, (0, 0, 0), [(0.985, 0.12), (1.01, 0.06)], sides=10)
    dc.prism(bm, Z["terracotta"], dc.arch_outline(0.3, 0.1, 0.36, 0.58), -0.72, -0.4)                              # fire mouth at the front
    dc.prism(bm, Z["dark"], dc.arch_outline(0.22, 0.13, 0.33, 0.5), -0.727, -0.45)
    for x0, x1, h in ((-0.17, 0.0, 0.15), (0.17, 0.02, 0.15), (-0.06, 0.08, 0.2)):
        dc.rod(bm, Z["wood"], (x0, -0.8, h), (x1, -0.6, h + 0.03), 0.03, sides=6)
    dc.prism(bm, GLOW, [(-0.16, 0.14), (0.16, 0.14), (0.12, 0.24), (0.06, 0.2), (0.0, 0.34), (-0.07, 0.21), (-0.12, 0.27)], -0.735, -0.6)
    ring(bm, "cream", [(0.72, 0.5), (0.72, 0.56), (0.77, 0.54), (0.77, 0.48)], sides=14)
    return done(bm)

def kitchen_table():
    bm = dc.new_mesh()
    for i in range(4):
        dc.box(bm, Z["wood_lite"], (0, -0.3 + i * 0.2, 0.83), (1.8, 0.194, 0.07), bevel=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            dc.box(bm, Z["wood"], (sx * 0.78, sy * 0.3, 0.4), (0.11, 0.11, 0.8), bevel=0.012)
        dc.box(bm, Z["wood"], (sx * 0.78, 0, 0.74), (0.07, 0.5, 0.1))
        dc.box(bm, Z["wood"], (sx * 0.78, 0, 0.17), (0.06, 0.5, 0.06))
        dc.box(bm, Z["wood"], (0, sx * 0.3, 0.74), (1.5, 0.05, 0.11))
    for i in range(3): dc.box(bm, Z["wood_red"], (0, -0.2 + i * 0.2, 0.22), (1.6, 0.18, 0.04), bevel=0.006)
    return done(bm)

def kitchen_pans():
    """Wall rail with hanging pots and pans; back at y = 0."""
    bm = dc.new_mesh()
    dc.box(bm, Z["wood"], (0, -0.015, 0.86), (1.5, 0.03, 0.12), bevel=0.008)
    for x in (-0.65, 0, 0.65): dc.rod(bm, Z["iron"], (x, -0.02, 0.85), (x, -0.13, 0.85), 0.012, sides=6)
    dc.rod(bm, Z["iron"], (-0.74, -0.13, 0.85), (0.74, -0.13, 0.85), 0.014, sides=8)
    face = Matrix.Rotation(math.pi / 2, 3, "X")          # local +Z -> -Y
    for x, r, col in ((-0.56, 0.17, "copper"), (-0.18, 0.13, "iron"), (0.2, 0.0, "copper"), (0.56, 0.12, "brass")):
        dc.rod(bm, Z["iron"], (x, -0.13, 0.87), (x, -0.13, 0.77), 0.008, sides=5)
        if r > 0:                                        # pan, open side to the room
            dc.box(bm, Z["wood"], (x, -0.13, 0.67), (0.035, 0.018, 0.26), bevel=0.004)
            lathe(bm, col, [(0, r * 0.75), (0.07, r), (0.07, r * 0.92), (0.015, r * 0.68)], at=(x, -0.09, 0.56 - r), sides=14, rot=face)
        else:                                            # pot on a bail handle
            ring(bm, "iron", [(-0.006, 0.16), (0.006, 0.16), (0.006, 0.145), (-0.006, 0.145)], at=(x, -0.175, 0.62), sides=14, rot=face)
            lathe(bm, col, [(0, 0.1), (0.04, 0.15), (0.18, 0.15), (0.2, 0.17), (0.215, 0.17), (0.215, 0.14), (0.05, 0.12)], at=(x, -0.175, 0.42), sides=14)
    return done(bm, floor=True)

def sack(bm, at, s=1.0, opened=False, seed=1, turn=0.0):
    sb = dc.new_mesh()
    if opened:
        lathe(sb, "sack", [(0, 0.2), (0.05, 0.25), (0.28, 0.26), (0.46, 0.21)])
        ring(sb, "cream", [(0.43, 0.2), (0.42, 0.25), (0.48, 0.27), (0.53, 0.24), (0.5, 0.19)])
        lathe(sb, "grain", [(0.44, 0.2), (0.5, 0.18), (0.55, 0.09), (0.57, 0.01)])
    else:
        lathe(sb, "sack", [(0, 0.19), (0.05, 0.25), (0.25, 0.27), (0.42, 0.22), (0.52, 0.09)])
        lathe(sb, "sack", [(0.52, 0.07), (0.57, 0.1), (0.62, 0.13)], sides=9)
        ring(sb, "leather", [(0.5, 0.07), (0.5, 0.1), (0.54, 0.1), (0.54, 0.07)], sides=10)
    dc.jitter(sb, 0.008, seed=seed)
    dc.floor_to_zero(sb)
    dc.add(bm, sb, Matrix.Translation(at) @ rz(turn) @ Matrix.Scale(s, 4))

def kitchen_sack():
    bm = dc.new_mesh(); sack(bm, (0, 0, 0)); return done(bm)

def kitchen_sacks():
    bm = dc.new_mesh()
    sack(bm, (-0.28, 0.12, 0), 1.05, seed=2); sack(bm, (0.3, 0.14, 0), 0.95, seed=3, turn=1.0); sack(bm, (0.02, -0.3, 0), 0.95, opened=True, seed=4)
    return done(bm)

def handle(bm, z, pts, r=0.018):
    for a, b in zip(pts[:-1], pts[1:]): dc.rod(bm, Z[z], a, b, r, sides=6)

def kitchen_amphora():
    bm = dc.new_mesh()
    lathe(bm, "terracotta", [(0, 0.12), (0.04, 0.13), (0.3, 0.25), (0.52, 0.28), (0.7, 0.2), (0.78, 0.09), (0.94, 0.08)], sides=14)
    ring(bm, "terracotta", [(0.92, 0.07), (0.94, 0.12), (0.99, 0.12), (0.99, 0.07)], sides=14)
    lathe(bm, "dark", [(0.93, 0.07), (0.95, 0.07)], sides=14)
    ring(bm, "cream", [(0.5, 0.25), (0.5, 0.287), (0.56, 0.278), (0.56, 0.24)], sides=14)
    for s in (-1, 1): handle(bm, "terracotta", [(s * 0.08, 0, 0.9), (s * 0.19, 0, 0.91), (s * 0.23, 0, 0.82), (s * 0.19, 0, 0.69)])
    return done(bm)

def kitchen_jar():
    bm = dc.new_mesh()
    lathe(bm, "clay", [(0, 0.15), (0.04, 0.18), (0.18, 0.24), (0.3, 0.22), (0.38, 0.16)], sides=14)
    ring(bm, "blue", [(0.16, 0.2), (0.16, 0.243), (0.22, 0.243), (0.22, 0.2)], sides=14)
    lathe(bm, "wood_lite", [(0.375, 0.18), (0.41, 0.18), (0.42, 0.15)], sides=14)
    lathe(bm, "wood", [(0.415, 0.025), (0.44, 0.04), (0.46, 0.02)], sides=8)
    return done(bm)

def kitchen_basket():
    bm = dc.new_mesh()
    for k in range(4):                                   # coiled rows
        h, r = k * 0.04, 0.19 + k * 0.018
        ring(bm, "grain" if k % 2 else "wood_lite", [(h, r - 0.03), (h + 0.005, r + 0.008), (h + 0.035, r + 0.012), (h + 0.042, r - 0.02)], sides=14)
    lathe(bm, "wood_lite", [(0.0, 0.18), (0.06, 0.2)], sides=14)
    ring(bm, "wood", [(0.155, 0.23), (0.16, 0.27), (0.185, 0.27), (0.185, 0.23)], sides=14)
    for s in (-1, 1): handle(bm, "wood", [(s * 0.25, -0.06, 0.17), (s * 0.29, -0.04, 0.25), (s * 0.29, 0.04, 0.25), (s * 0.25, 0.06, 0.17)], 0.012)
    for x, y, h, tx, ty in ((-0.09, -0.05, 0.11, 0.15, -0.1), (0.1, -0.06, 0.12, 0.1, 0.25), (0.0, 0.1, 0.12, -0.3, 0.0), (0.0, 0.0, 0.17, 0.1, 0.1)):
        lathe(bm, "bread", [(0, 0.08), (0.012, 0.11), (0.035, 0.1), (0.045, 0.05)], at=(x, y, h), sides=10, rot=Matrix.Rotation(tx, 3, "X") @ Matrix.Rotation(ty, 3, "Y"))
    for i in range(3):                                   # long loaves standing up
        x = -0.1 + 0.1 * i
        dc.rod(bm, Z["bread"], (x, 0.11, 0.1), (x * 1.3, 0.17, 0.4), 0.038, sides=8)
        dc.dome(bm, Z["bread"], (x * 1.3, 0.17, 0.4), (x * 0.3, 0.06, 0.3), 0.038, 0.035)
    return done(bm)

def kitchen_board():
    bm = dc.new_mesh()
    dc.box(bm, Z["wood_lite"], (0, 0, 0.0125), (0.5, 0.3, 0.025), bevel=0.006)
    dc.box(bm, Z["wood_lite"], (0.3, 0, 0.0125), (0.13, 0.07, 0.025), bevel=0.006)
    lathe(bm, "bread", [(0, 0.08), (0.02, 0.11), (0.05, 0.09), (0.07, 0.04)], at=(-0.12, 0.05, 0.025), sides=12)
    def spoon(x, y, ang, l, col, r):
        d = Vector((math.cos(ang), math.sin(ang), 0))
        a = Vector((x, y, 0.04))
        dc.rod(bm, Z[col], a, a + d * l, 0.009, sides=6)
        lathe(bm, col, [(0, r * 0.5), (r * 0.45, r), (r * 0.45, r * 0.82), (r * 0.15, r * 0.45)], at=a + d * (l + r * 0.8) - Vector((0, 0, 0.014)), sides=10)
    spoon(0.2, -0.12, math.pi, 0.26, "wood", 0.032)
    spoon(0.2, -0.05, math.pi, 0.14, "wood_red", 0.028)
    spoon(0.22, 0.1, math.pi * 1.05, 0.14, "copper", 0.05)     # ladle
    return done(bm)

BUILD_KITCHEN = False      # Merve, 08.12.2026: no kitchen in the palace for now, so these pieces are not exported
dc.reset_scene()
water = dc.extra_material("M_Decor_Water", (0.12, 0.55, 0.62, 1))
glow = dc.extra_material("M_Decor_Fire", (1.0, 0.5, 0.15, 1), emission=3.0)
pieces = [("Fountain_Tiered", fountain_tiered, water_tiered), ("Fountain_Wall", fountain_wall, water_wall), ("Fountain_Basin", fountain_basin, water_basin),
          ("Rug_Runner", rug_runner, None), ("Rug_Rect", rug_rect, None), ("Rug_Round", rug_round, None),
          ("Plant_PalmJar", plant_palm, None), ("Plant_BushPot", plant_bush, None), ("Plant_FlowerPlanter", plant_flowers, None), ("Plant_HangingPot", plant_hanging, None),
          ("Kitchen_Oven", kitchen_oven, None), ("Kitchen_Worktable", kitchen_table, None), ("Kitchen_HangingPans", kitchen_pans, None),
          ("Kitchen_Sack", kitchen_sack, None), ("Kitchen_Sacks", kitchen_sacks, None), ("Kitchen_Amphora", kitchen_amphora, None),
          ("Kitchen_Jar", kitchen_jar, None), ("Kitchen_BreadBasket", kitchen_basket, None), ("Kitchen_CuttingBoard", kitchen_board, None)]
if not BUILD_KITCHEN: pieces = [p for p in pieces if not p[0].startswith("Kitchen_")]
solids, waters = [], []
for name, make, make_water in pieces:
    ob = dc.make_object(name, make(), ZONES, ATLAS, extra=glow if name == "Kitchen_Oven" else None)
    solids.append(ob)
    if make_water: waters.append((ob, water_object(name + "_Water", make_water(), water)))
dc.export_fbx(solids + [w for _, w in waters], OUT_FBX)
for ob, w in waters: w.parent = ob                       # so the water follows its fountain in the preview
dc.preview(solids, OUT_RENDER, OUT_BLEND, row_width=11.0)
