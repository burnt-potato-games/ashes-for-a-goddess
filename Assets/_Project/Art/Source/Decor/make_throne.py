# AI-assisted: Claude Code, 20.11.2026 (v2 same day: more realistic, pack wood/stone palette), palace decor piece 3 (throne for Vashir's Throne Hall + footstool) for Merve. Reviewed by: pending.
# Builds the throne set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_throne.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it). Everything uses the pack's own TFD_Atlas_1A material,
# with the same atlas swatches and shade ranges the pack's own pieces use (measured from the pack's models):
#   wood   = wood swatch 2, shade 0.10-0.45 (TFD_Chair_01A) and wood swatch 4, 0.18-0.53 (TFD_Chair_01B)
#   stone  = stone swatch 0, shade 0.25-0.45 (walls, altar, stairs, columns, building blocks, beams)
#   gold   = metal swatch 10 / 9, shade 0.20-0.81 (TFD_Box_01A / 02A)
# Pieces (pivot at the bottom centre, width along X, height along Z, the seat faces -Y; metres):
#   Throne_A     king's throne: carved dark wood frame with gold trim and sunburst crest, deep red cushions
#   Throne_B     lesser seat: sandstone frame (pack stone), grey-blue cushions, simple crest
#   Footstool_A  wooden footstool with gold feet and a red cushion
# Throne: platform 0.3 m, seat about 0.5 m above it, about 2.7 m tall, 1.3 m wide (platform 2.0 x 1.75 m).
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
ROW_Y = {"cloth": 256, "metal": 192, "wood": 64, "stone": 0}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

# name -> (swatch, shade at the bottom of the part, shade at its top)
PALETTE = {
    "wood":      (swatch("wood", 2), 0.10, 0.45),
    "wood_lite": (swatch("wood", 4), 0.18, 0.53),
    "stone":     (swatch("stone", 0), 0.25, 0.45),
    "stone_alt": (swatch("stone", 1), 0.06, 0.42),
    "gold":      (swatch("metal", 10), 0.25, 0.80),
    "gold_dark": (swatch("metal", 9), 0.20, 0.70),
    "red":       (swatch("cloth", 9), 0.12, 0.50),
    "greyblue":  (swatch("cloth", 0), 0.50, 0.88),
}
# zones: 0 frame, 1 panel / secondary, 2 trim (gold), 3 cushion, 4 platform, 5 piping / tassels
VARIANTS = {
    "A": {0: "wood", 1: "wood_lite", 2: "gold", 3: "red", 4: "stone", 5: "gold"},
    "B": {0: "stone", 1: "stone_alt", 2: "stone_alt", 3: "greyblue", 4: "stone", 5: "stone_alt"},
}
rng = random.Random(31)

PLINTH = 0.30
SEAT = PLINTH + 0.40        # top of the seat frame; the cushion brings the seat to about 0.5 m above the platform

# ---------------------------------------------------------------- helpers: every part is built in its own bmesh and merged
def merge(bm, pb):
    tmp = bpy.data.meshes.new("tmp")
    pb.to_mesh(tmp)
    pb.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)

def new_part():
    pb = bmesh.new()
    return pb, pb.faces.layers.int.new("zone")

def box_tagged(bm, _unused, z, centre, size, bevel=0.0, rot=None):
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    for v in pb.verts:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if rot is not None:
            p = rot @ p
        v.co = p + Vector(centre)
    if bevel > 0:
        bmesh.ops.bevel(pb, geom=list(pb.verts) + list(pb.edges), offset=bevel, segments=1, affect="EDGES", profile=0.5)
    for f in pb.faces:
        f[pz] = z
    merge(bm, pb)

def lathe(bm, z, centre, profile, sides=10):
    """Turned part around Z: profile = [(height, radius), ...] from bottom to top."""
    pb, pz = new_part()
    cx, cy, cz = centre
    rings = []
    for h, r in profile:
        rings.append([pb.verts.new((cx + math.cos(a) * r, cy + math.sin(a) * r, cz + h))
                      for a in (2 * math.pi * i / sides for i in range(sides))])
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
    pb.faces.new(list(reversed(rings[0])))
    pb.faces.new(rings[-1])
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def prism(bm, z, outline, y0, y1):
    """Extrude a 2D outline (X/Z plane) from y0 to y1."""
    pb, pz = new_part()
    front = [pb.verts.new((x, y0, zz)) for x, zz in outline]
    back = [pb.verts.new((x, y1, zz)) for x, zz in outline]
    pb.faces.new(front)
    pb.faces.new(back)
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((front[i], front[j], back[j], back[i]))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def bar(bm, z, a, b, y, width, depth):
    """Bar in the X/Z plane from 2D point a to b at depth y."""
    a3, b3 = Vector((a[0], y, a[1])), Vector((b[0], y, b[1]))
    d = b3 - a3
    if d.length < 1e-3:
        return
    rot = Matrix.Rotation(-math.atan2(d.z, d.x), 3, "Y")
    box_tagged(bm, None, z, (a3 + b3) / 2, (d.length + width * 0.5, depth, width), rot=rot)

def cylinder_x(bm, z, centre, radius, length, sides=12):
    pb, pz = new_part()
    bmesh.ops.create_cone(pb, cap_ends=True, segments=sides, radius1=radius, radius2=radius, depth=length)
    rot = Matrix.Rotation(math.radians(90), 4, "Y")
    for v in pb.verts:
        v.co = rot @ v.co + Vector(centre)
    for f in pb.faces:
        f[pz] = z
    merge(bm, pb)

def dome(bm, z, at, axis, r, h, sides=8):
    pb, pz = new_part()
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized()
    t2 = axis.cross(t1)
    at = Vector(at)
    ring = [pb.verts.new(at + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    mid = [pb.verts.new(at + axis * h * 0.6 + (t1 * math.cos(a) + t2 * math.sin(a)) * r * 0.75) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = pb.verts.new(at + axis * h)
    for i in range(sides):
        j = (i + 1) % sides
        pb.faces.new((ring[i], ring[j], mid[j], mid[i]))
        pb.faces.new((mid[i], mid[j], tip))
    pb.faces.new(list(reversed(ring)))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def finial(bm, z, at, size):
    x, y, zz = at
    lathe(bm, z, (x, y, zz), [(0, size * 0.75), (size * 0.25, size * 0.75), (size * 0.35, size * 0.45),
                              (size * 0.9, size * 0.6), (size * 1.4, size * 0.35), (size * 1.9, size * 0.08), (size * 2.0, 0.0)], sides=8)

def tassel(bm, zt, zn, at, out):
    """Knot, wrapped neck (zone zn) and a fringe with uneven strand ends, hanging from 'at'."""
    pb, pz = new_part()
    sides = 8
    def ring(ctr, rad, drop_odd=0.0, rad_odd=None):
        vs = []
        for i in range(sides):
            a = 2 * math.pi * i / sides
            rr = rad if (i % 2 == 0 or rad_odd is None) else rad_odd
            vs.append(pb.verts.new(ctr + Vector((math.cos(a) * rr, math.sin(a) * rr, drop_odd if i % 2 else 0.0))))
        return vs
    at, out = Vector(at), Vector(out)
    c0 = at
    c1 = at + out * 0.004 + Vector((0, 0, -0.012))
    c2 = at + out * 0.006 + Vector((0, 0, -0.022))
    c3 = at + out * 0.012 + Vector((0, 0, -0.06))
    r0, r1, r2 = ring(c0, 0.011), ring(c1, 0.009), ring(c2, 0.009)
    r3 = ring(c3, 0.02, drop_odd=0.008, rad_odd=0.015)
    top = pb.verts.new(c0 + Vector((0, 0, 0.012)))
    zones = []
    for i in range(sides):
        j = (i + 1) % sides
        zones.append((pb.faces.new((r0[j], r0[i], top)), zt))
        zones.append((pb.faces.new((r0[i], r0[j], r1[j], r1[i])), zt))
        zones.append((pb.faces.new((r1[i], r1[j], r2[j], r2[i])), zn))
        zones.append((pb.faces.new((r2[i], r2[j], r3[j], r3[i])), zt))
    hollow = pb.verts.new(c3 + Vector((0, 0, 0.01)))
    for i in range(sides):
        zones.append((pb.faces.new((r3[i], r3[(i + 1) % sides], hollow)), zt))
    for f, zz in zones:
        f[pz] = zz
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def cushion(bm, hx, hy, thick, matrix, z_body=3, z_trim=5, buttons=((0, 0),), tassels=(), m=10):
    """Plump cushion like the floor cushions: puffy top and bottom meeting at a seam, button tufts with dimples,
    a piping cord along the seam and optional corner tassels. Local: X/Y in the cushion plane, Z = thickness."""
    pb, pz = new_part()
    g = [-1 + 2 * i / m for i in range(m + 1)]
    def mapxy(u, v):
        dx = u * math.sqrt(max(0.0, 1 - v * v / 2)); dy = v * math.sqrt(max(0.0, 1 - u * u / 2))
        return (0.75 * u + 0.25 * dx) * hx, (0.75 * v + 0.25 * dy) * hy
    def puff(u, v):
        return max(0.0, (1 - u * u) * (1 - v * v)) ** 0.45
    def top(u, v):
        h = thick * 0.5 + thick * 0.55 * puff(u, v)
        for bu, bv in buttons:
            h -= thick * 0.35 * math.exp(-((u - bu) ** 2 + (v - bv) ** 2) / 0.03) * puff(u, v)
        return h
    T, B = {}, {}
    for i in range(m + 1):
        for j in range(m + 1):
            x, y = mapxy(g[i], g[j])
            edge = i in (0, m) or j in (0, m)
            T[i, j] = pb.verts.new((x, y, 0.0 if edge else top(g[i], g[j])))
            B[i, j] = T[i, j] if edge else pb.verts.new((x, y, -thick * 0.45 * min(1.0, puff(g[i], g[j]) * 1.5)))
    for i in range(m):
        for j in range(m):
            pb.faces.new((T[i, j], T[i + 1, j], T[i + 1, j + 1], T[i, j + 1]))[pz] = z_body
            pb.faces.new((B[i, j + 1], B[i + 1, j + 1], B[i + 1, j], B[i, j]))[pz] = z_body
    loop = [(i, 0) for i in range(m)] + [(m, j) for j in range(m)] + [(i, m) for i in range(m, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
    loop = loop[::2]
    rings = []
    r = min(thick * 0.18, 0.012)
    for (i, j) in loop:
        p = T[i, j].co.copy()
        o = Vector((p.x, p.y, 0)).normalized()
        c = p + o * r * 0.6
        rings.append([pb.verts.new(c + o * r), pb.verts.new(c + Vector((0, 0, r))), pb.verts.new(c - o * r * 0.6), pb.verts.new(c - Vector((0, 0, r)))])
    for k in range(len(rings)):
        a, b = rings[k], rings[(k + 1) % len(rings)]
        for s in range(4):
            pb.faces.new((a[s], a[(s + 1) % 4], b[(s + 1) % 4], b[s]))[pz] = z_trim
    for v in pb.verts:
        v.co = matrix @ v.co
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)
    n = (matrix.to_3x3() @ Vector((0, 0, 1))).normalized()
    for bu, bv in buttons:
        x, y = mapxy(bu, bv)
        dome(bm, z_trim, matrix @ Vector((x, y, top(bu, bv))), n, 0.018, 0.012, sides=6)
    for (cu, cv) in tassels:
        x, y = mapxy(cu, cv)
        corner = matrix @ Vector((x, y, 0.0))
        out = matrix.to_3x3() @ Vector((x, y, 0.0))
        out.z = 0
        out = out.normalized() if out.length > 0 else Vector((0, -1, 0))
        tassel(bm, z_trim, z_body, corner + out * 0.012, out)

def arch_outline(half_w, z_bottom, spring, apex, n=8):
    rise = apex - spring
    right = [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    return [(-half_w, z_bottom), (half_w, z_bottom)] + right + [(-x, zz) for x, zz in reversed(right[:-1])]

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount

def finish(bm):
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

# ---------------------------------------------------------------- throne
def build_throne(king=True):
    bm = bmesh.new()
    bm.faces.layers.int.new("zone")
    gold = 2 if king else 1
    # Platform: three moulded tiers, a front step and a trim line.
    box_tagged(bm, None, 4, (0, 0.02, 0.06), (2.0, 1.75, 0.12), bevel=0.02)
    box_tagged(bm, None, 4, (0, 0.04, 0.135), (1.88, 1.62, 0.05), bevel=0.012)
    box_tagged(bm, None, 4, (0, 0.06, 0.215), (1.76, 1.48, 0.13), bevel=0.02)
    for (cx, cyy, sx_, sy_) in ((0, 0.06 - 0.66, 1.62, 0.04), (0, 0.06 + 0.66, 1.62, 0.04), (-0.79, 0.06, 0.04, 1.36), (0.79, 0.06, 0.04, 1.36)):
        box_tagged(bm, None, gold, (cx, cyy, 0.282), (sx_, sy_, 0.012))                          # inlay border
    box_tagged(bm, None, 4, (0, -0.95, 0.075), (1.1, 0.32, 0.15), bevel=0.018)                 # front step
    # Seat frame: rails with a carved apron and inset panel.
    sw, sd = 0.98, 0.64
    box_tagged(bm, None, 0, (0, 0, SEAT - 0.06), (sw, sd, 0.12), bevel=0.015)
    box_tagged(bm, None, 0, (0, -sd / 2 - 0.012, SEAT - 0.16), (sw - 0.1, 0.03, 0.14), bevel=0.01)   # apron
    box_tagged(bm, None, 1, (0, -sd / 2 - 0.03, SEAT - 0.16), (sw - 0.3, 0.02, 0.08), bevel=0.005)   # inset panel
    dome(bm, gold, (0, -sd / 2 - 0.04, SEAT - 0.16), (0, -1, 0), 0.03, 0.02, sides=8)                # medallion
    box_tagged(bm, None, gold, (0, -0.005, SEAT + 0.003), (sw + 0.03, sd + 0.03, 0.022), bevel=0.006)  # seat moulding
    # Turned legs (front ones end in gold lion paws on the king's throne), with low stretchers.
    leg = [(0.0, 0.05), (0.04, 0.055), (0.07, 0.04), (0.14, 0.032), (0.2, 0.045), (0.24, 0.032), (0.33, 0.028), (0.37, 0.04), (0.40, 0.04)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            lx, ly = sx * (sw / 2 - 0.05), sy * (sd / 2 - 0.05)
            lathe(bm, 0, (lx, ly, PLINTH), leg, sides=10)
            if king and sy < 0:
                for t in (-1, 0, 1):
                    dome(bm, 2, (lx + t * 0.03, ly - 0.05, PLINTH + 0.012), (0, -1, 0.3), 0.022, 0.035, sides=6)
        box_tagged(bm, None, 0, (sx * (sw / 2 - 0.05), 0, PLINTH + 0.1), (0.03, sd - 0.1, 0.03))
    box_tagged(bm, None, 0, (0, 0, PLINTH + 0.1), (sw - 0.1, 0.03, 0.03))
    # Armrests: turned front post, carved slanted supports, the rail with a trim strip, a scroll end, an arm pad.
    arm_z = PLINTH + 0.70
    for sx in (-1, 1):
        ax = sx * (sw / 2 + 0.07)
        lathe(bm, 0, (ax, -sd / 2 + 0.05, SEAT - 0.02),
              [(0, 0.035), (0.05, 0.03), (0.12, 0.042), (0.2, 0.028), (0.27, 0.035), (0.30, 0.03)], sides=10)
        for k, (yy, zz, h) in enumerate([(0.02, SEAT + 0.08, 0.16), (0.16, SEAT + 0.12, 0.2)]):
            box_tagged(bm, None, 0, (ax, yy, zz), (0.05, 0.05, h), bevel=0.01,
                       rot=Matrix.Rotation(math.radians(-25 + 30 * k), 3, "X"))
        box_tagged(bm, None, 0, (ax, 0.0, arm_z), (0.11, sd + 0.04, 0.05), bevel=0.012)
        box_tagged(bm, None, gold, (ax, 0.0, arm_z - 0.032), (0.12, sd + 0.05, 0.014))
        cylinder_x(bm, 0, (ax, -sd / 2 - 0.03, arm_z - 0.01), 0.055, 0.12, sides=12)
        cylinder_x(bm, gold, (ax, -sd / 2 - 0.03, arm_z - 0.01), 0.032, 0.13, sides=10)
        cushion(bm, 0.045, sd * 0.42, 0.03, Matrix.Translation((ax, 0.02, arm_z + 0.03)), buttons=((0, 0),), m=6)
    # Back: two tall stiles with finials, a two-layer pointed-arch crest rail, a carved panel with inset relief.
    bx, back_y = sw / 2 - 0.03, sd / 2 - 0.02
    spring, apex = PLINTH + 1.54, PLINTH + 1.95
    for sx in (-1, 1):
        box_tagged(bm, None, 0, (sx * bx, back_y, (SEAT + spring) / 2), (0.085, 0.085, spring - SEAT), bevel=0.012)
        finial(bm, gold, (sx * bx, back_y, spring), 0.06)
    outer = arch_outline(bx + 0.02, spring, spring, apex)[2:]
    inner = arch_outline(bx - 0.05, spring, spring - 0.03, apex - 0.08)[2:]
    for poly, w, d, yy, zz in ((outer, 0.07, 0.08, back_y, 0), (inner, 0.03, 0.05, back_y - 0.035, gold)):
        for (xa, za), (xb, zb) in zip(poly[:-1], poly[1:]):
            bar(bm, zz, (xa, za), (xb, zb), yy, w, d)
    panel = arch_outline(bx - 0.04, SEAT + 0.02, spring - 0.03, apex - 0.1)
    prism(bm, 1, panel, back_y - 0.005, back_y + 0.025)
    frame = arch_outline(bx - 0.1, SEAT + 0.1, spring - 0.08, apex - 0.18)
    ring_pts = frame[1:] + [frame[0], frame[1]]
    for (xa, za), (xb, zb) in zip(ring_pts[:-1], ring_pts[1:]):
        bar(bm, gold if king else 0, (xa, za), (xb, zb), back_y - 0.02, 0.025, 0.02)
    med_z = spring - 0.05
    sides = 12
    prism(bm, 0, [(math.cos(a) * 0.12, med_z + math.sin(a) * 0.15) for a in (2 * math.pi * i / sides for i in range(sides))], back_y - 0.03, back_y - 0.005)
    prism(bm, gold, [(math.cos(a) * 0.07, med_z + math.sin(a) * 0.09) for a in (2 * math.pi * i / sides for i in range(sides))], back_y - 0.045, back_y - 0.03)
    # Crest on the apex: layered sunburst (king) or a turned finial (lesser seat).
    cy, cz = back_y, apex + 0.17
    if king:
        n = 16
        prism(bm, 2, [(math.cos(a) * 0.15, cz + math.sin(a) * 0.15) for a in (2 * math.pi * i / n for i in range(n))], cy - 0.04, cy + 0.04)
        prism(bm, 0, [(math.cos(a) * 0.1, cz + math.sin(a) * 0.1) for a in (2 * math.pi * i / n for i in range(n))], cy - 0.055, cy - 0.04)
        prism(bm, 2, [(math.cos(a) * 0.05, cz + math.sin(a) * 0.05) for a in (2 * math.pi * i / n for i in range(n))], cy - 0.07, cy - 0.055)
        for i in range(12):
            a = 2 * math.pi * (i + 0.5) / 12
            if math.sin(a) < -0.45:
                continue
            r0, r1, w = 0.15, (0.32 if i % 2 == 0 else 0.25), 0.05
            p = [(math.cos(a) * r0 - math.sin(a) * w / 2, cz + math.sin(a) * r0 + math.cos(a) * w / 2),
                 (math.cos(a) * r0 + math.sin(a) * w / 2, cz + math.sin(a) * r0 - math.cos(a) * w / 2),
                 (math.cos(a) * r1, cz + math.sin(a) * r1)]
            prism(bm, 2, p, cy - 0.025, cy + 0.025)
    else:
        finial(bm, 1, (0, cy, apex - 0.02), 0.08)
    # Cushions: plump seat cushion with tufts and front tassels, and a tall back cushion.
    cushion(bm, sw / 2 - 0.03, sd / 2 - 0.02, 0.1, Matrix.Translation((0, -0.02, SEAT + 0.045)),
            buttons=((0, 0), (-0.5, 0.35), (0.5, 0.35), (-0.5, -0.35), (0.5, -0.35)), tassels=((-1, -1), (1, -1)))
    cushion(bm, bx - 0.12, 0.42, 0.11,
            Matrix.Translation((0, back_y - 0.09, SEAT + 0.58)) @ Matrix.Rotation(math.radians(-82), 4, "X"),
            buttons=((0, 0.45), (-0.45, 0.0), (0.45, 0.0), (0, -0.45)), tassels=())
    jitter(bm, 0.0015)
    finish(bm)
    return bm

def build_footstool():
    bm = bmesh.new()
    bm.faces.layers.int.new("zone")
    w, d, h = 0.52, 0.34, 0.2
    box_tagged(bm, None, 0, (0, 0, h - 0.06), (w, d, 0.07), bevel=0.012)
    box_tagged(bm, None, 2, (0, 0, h - 0.02), (w + 0.02, d + 0.02, 0.015), bevel=0.005)
    box_tagged(bm, None, 1, (0, -d / 2 - 0.006, h - 0.06), (w * 0.7, 0.012, 0.04))
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(bm, 0, (sx * (w / 2 - 0.05), sy * (d / 2 - 0.05), 0.0),
                  [(0, 0.03), (0.03, 0.035), (0.06, 0.022), (0.1, 0.03), (0.13, 0.025), (0.165, 0.03)], sides=8)
    cushion(bm, w / 2 - 0.02, d / 2 - 0.02, 0.07, Matrix.Translation((0, 0, h + 0.03)), buttons=((0, 0),),
            tassels=((-1, -1), (1, -1)), m=8)
    jitter(bm, 0.001)
    finish(bm)
    return bm

# ---------------------------------------------------------------- UVs: each connected part gets the swatch of its zone
# with its own bottom-to-top shade (the pack's pieces are shaded the same way).
def apply_uvs(ob, variant):
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    zone = bm.faces.layers.int.get("zone")
    remaining = set(bm.faces)
    while remaining:
        seed = remaining.pop()
        piece, stack = {seed}, [seed]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in remaining:
                        remaining.discard(g)
                        piece.add(g)
                        stack.append(g)
        zmin = min(v.co.z for f in piece for v in f.verts)
        zmax = max(v.co.z for f in piece for v in f.verts)
        for f in piece:
            (sx, sy), t0, t1 = PALETTE[VARIANTS[variant][f[zone]]]
            for loop in f.loops:
                h = (loop.vert.co.z - zmin) / max(1e-6, zmax - zmin)
                t = t0 + (t1 - t0) * h
                u = (sx + 16 + ((loop.vert.co.x + loop.vert.co.y) * 9 % 8 - 4)) / ATLAS_PX
                v = (sy + 2 + t * 60) / ATLAS_PX
                loop[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

# ---------------------------------------------------------------- scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
atlas_img = bpy.data.images.load(ATLAS)
mat = bpy.data.materials.new("TFD_Atlas_1A")   # same name as the pack material; Unity remaps to it
mat.use_nodes = True
nt = mat.node_tree
for nd in list(nt.nodes):
    nt.nodes.remove(nd)
tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = atlas_img
diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
s2r = nt.nodes.new("ShaderNodeShaderToRGB")
ramp = nt.nodes.new("ShaderNodeValToRGB")
ramp.color_ramp.interpolation = "CONSTANT"
ramp.color_ramp.elements[0].color = (0.62, 0.58, 0.66, 1)
ramp.color_ramp.elements[1].position = 0.25; ramp.color_ramp.elements[1].color = (1.0, 0.98, 0.94, 1)
mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1.0
emit = nt.nodes.new("ShaderNodeEmission")
out = nt.nodes.new("ShaderNodeOutputMaterial")
nt.links.new(diff.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs[0], ramp.inputs[0])
nt.links.new(tex.outputs[0], mul.inputs[6]); nt.links.new(ramp.outputs[0], mul.inputs[7])
nt.links.new(mul.outputs[2], emit.inputs[0]); nt.links.new(emit.outputs[0], out.inputs[0])

pieces = [("Throne_A", lambda: build_throne(True), "A"),
          ("Throne_B", lambda: build_throne(False), "B"),
          ("Footstool_A", build_footstool, "A")]
objects = []
for name, make, variant in pieces:
    ob = new_object(name, make())
    ob.data.materials.append(mat)
    apply_uvs(ob, variant)
    for p in ob.data.polygons:
        p.use_smooth = False
    objects.append(ob)
print("TRIS", {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects})
print("SIZE", {ob.name: tuple(round(d, 2) for d in ob.dimensions) for ob in objects})

bpy.ops.object.select_all(action="DESELECT")
for ob in objects:
    ob.location = (0, 0, 0)
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")

# ---------------------------------------------------------------- preview render
bpy.data.objects["Throne_A"].location = (-1.15, 0, 0)
bpy.data.objects["Throne_B"].location = (1.25, 0.3, 0)
bpy.data.objects["Footstool_A"].location = (-1.15, -0.62, PLINTH)
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=6.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)
sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 32
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.3, -5.4, 2.1)
cam.rotation_euler = (Vector((0.0, 0.0, 1.15)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam
world = bpy.data.worlds.new("W"); world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.20, 0.17, 0.22, 1)
scene.world = world
engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else engines[0]
scene.render.resolution_x, scene.render.resolution_y = 1600, 900
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 90
scene.view_settings.view_transform = "Standard"
scene.render.filepath = OUT_RENDER
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("DONE")
