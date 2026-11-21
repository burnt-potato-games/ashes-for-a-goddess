# AI-assisted: Claude Code, 21.11.2026, palace decor piece 5 (grand canopy bed for the king's room, beds for the dancers' quarters) for Merve. Reviewed by: pending.
# Builds the bed set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_beds.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it). Everything uses the pack's TFD_Atlas_1A material with
# the pack's own swatches (same palette, moulding and pointed arches as the throne, screens and mirrors).
# Pieces (pivot at the bottom centre, width along X, length along Y with the head at +Y, height along Z; metres):
#   Bed_King      grand four-poster canopy bed on a stone step: carved dark wood, gold trim, red coverlet and curtains
#   Bed_Dancer_A  low wooden bed, 1.0 x 2.05 m: light wood, orange quilt
#   Bed_Dancer_B  dark wood, grey-blue quilt
#   Bed_Dancer_C  light wood, cream quilt
#   Bed_Mat       floor mat bed for poorer rooms: thin mattress on the floor, blanket, pillow
# Each bed is humbler than the king's but uses the same arches, mouldings and palette.
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
ROW_Y = {"cloth": 256, "metal": 192, "bone": 128, "wood": 64, "stone": 0}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

PALETTE = {
    "wood":      (swatch("wood", 2), 0.10, 0.45),    # TFD_Chair_01A
    "wood_lite": (swatch("wood", 4), 0.18, 0.53),    # TFD_Chair_01B
    "gold":      (swatch("metal", 10), 0.25, 0.80),  # TFD_Box_01A
    "linen":     (swatch("bone", 0), 0.55, 0.95),
    "red":       (swatch("cloth", 9), 0.15, 0.50),
    "red_dark":  (swatch("cloth", 9), 0.05, 0.35),
    "orange":    (swatch("cloth", 5), 0.25, 0.70),
    "greyblue":  (swatch("cloth", 0), 0.45, 0.85),
    "cream":     (swatch("cloth", 3), 0.45, 0.85),
    "stone":     (swatch("stone", 0), 0.25, 0.45),   # walls, altar, stairs
}
# zones: 0 frame, 1 panel wood, 2 gold, 3 sheets / mattress, 4 coverlet / quilt, 5 curtains / canopy, 6 pillows, 7 cloth trim, 8 stone
VARIANTS = {
    "Bed_King":     {0: "wood", 1: "wood_lite", 2: "gold", 3: "linen", 4: "red", 5: "red_dark", 6: "cream", 7: "gold", 8: "stone"},
    "Bed_Dancer_A": {0: "wood_lite", 1: "wood", 2: "gold", 3: "linen", 4: "orange", 5: "orange", 6: "cream", 7: "red"},
    "Bed_Dancer_B": {0: "wood", 1: "wood_lite", 2: "gold", 3: "linen", 4: "greyblue", 5: "greyblue", 6: "cream", 7: "cream"},
    "Bed_Dancer_C": {0: "wood_lite", 1: "wood", 2: "gold", 3: "linen", 4: "cream", 5: "cream", 6: "linen", 7: "red"},
    "Bed_Mat":      {0: "wood_lite", 1: "wood", 2: "gold", 3: "linen", 4: "greyblue", 5: "orange", 6: "cream", 7: "orange"},
}
rng = random.Random(53)

# ---------------------------------------------------------------- helpers (same family as make_throne.py)
def merge(bm, pb):
    tmp = bpy.data.meshes.new("tmp")
    pb.to_mesh(tmp)
    pb.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)

def new_part():
    pb = bmesh.new()
    return pb, pb.faces.layers.int.new("zone")

def box(bm, z, centre, size, bevel=0.0, rot=None):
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

def lathe(bm, z, centre, profile, sides=10, matrix=None):
    pb, pz = new_part()
    rings = []
    for h, r in profile:
        ring = []
        for a in (2 * math.pi * i / sides for i in range(sides)):
            p = Vector((math.cos(a) * r, math.sin(a) * r, h))
            if matrix is not None:
                p = matrix @ p
            ring.append(pb.verts.new(p + Vector(centre)))
        rings.append(ring)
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
    """Outline in the X/Z plane extruded from y0 to y1 (head- and footboards)."""
    pb, pz = new_part()
    front = [pb.verts.new((x, y0, zz)) for x, zz in outline]
    back = [pb.verts.new((x, y1, zz)) for x, zz in outline]
    pb.faces.new(front); pb.faces.new(back)
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((front[i], front[j], back[j], back[i]))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def prism_z(bm, z, outline_xy, z0, z1):
    """Outline in the X/Y plane extruded upward from z0 to z1 (pleated curtains)."""
    pb, pz = new_part()
    lo = [pb.verts.new((x, y, z0)) for x, y in outline_xy]
    hi = [pb.verts.new((x, y, z1)) for x, y in outline_xy]
    pb.faces.new(lo); pb.faces.new(hi)
    n = len(outline_xy)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((lo[i], lo[j], hi[j], hi[i]))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def bar(bm, z, a, b, y, width, depth):
    a3, b3 = Vector((a[0], y, a[1])), Vector((b[0], y, b[1]))
    d = b3 - a3
    if d.length < 1e-3:
        return
    rot = Matrix.Rotation(-math.atan2(d.z, d.x), 3, "Y")
    box(bm, z, (a3 + b3) / 2, (d.length + width * 0.5, depth, width), rot=rot)

def dome(bm, z, at, axis, r, h, sides=8):
    pb, pz = new_part()
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized(); t2 = axis.cross(t1)
    at = Vector(at)
    ring = [pb.verts.new(at + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    mid = [pb.verts.new(at + axis * h * 0.6 + (t1 * math.cos(a) + t2 * math.sin(a)) * r * 0.75) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = pb.verts.new(at + axis * h)
    for i in range(sides):
        j = (i + 1) % sides
        pb.faces.new((ring[i], ring[j], mid[j], mid[i])); pb.faces.new((mid[i], mid[j], tip))
    pb.faces.new(list(reversed(ring)))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def finial(bm, z, at, size):
    lathe(bm, z, at, [(0, size * 0.75), (size * 0.25, size * 0.75), (size * 0.35, size * 0.45),
                      (size * 0.9, size * 0.6), (size * 1.4, size * 0.35), (size * 1.9, size * 0.08), (size * 2.0, 0.0)], sides=8)

def arch_outline(half_w, z_bottom, spring, apex, n=8):
    rise = apex - spring
    right = [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    return [(-half_w, z_bottom), (half_w, z_bottom)] + right + [(-x, zz) for x, zz in reversed(right[:-1])]

def band(bm, z, pts, y, width, depth, closed=True):
    seq = pts + ([pts[0]] if closed else [])
    for a, b in zip(seq[:-1], seq[1:]):
        bar(bm, z, a, b, y, width, depth)

def cushion(bm, hx, hy, thick, matrix, z_body=6, z_trim=7, buttons=((0, 0),), m=8):
    """Plump pillow like the floor cushions (puffy, button tuft, piping). Local Z = thickness."""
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
            h -= thick * 0.3 * math.exp(-((u - bu) ** 2 + (v - bv) ** 2) / 0.03) * puff(u, v)
        return h
    T, B = {}, {}
    for i in range(m + 1):
        for j in range(m + 1):
            x, y = mapxy(g[i], g[j])
            edge = i in (0, m) or j in (0, m)
            T[i, j] = pb.verts.new((x, y, 0.0 if edge else top(g[i], g[j])))
            B[i, j] = T[i, j] if edge else pb.verts.new((x, y, -(thick * 0.5 + thick * 0.4 * puff(g[i], g[j]))))
    for i in range(m):
        for j in range(m):
            pb.faces.new((T[i, j], T[i + 1, j], T[i + 1, j + 1], T[i, j + 1]))[pz] = z_body
            pb.faces.new((B[i, j + 1], B[i + 1, j + 1], B[i + 1, j], B[i, j]))[pz] = z_body
    loop = [(i, 0) for i in range(m)] + [(m, j) for j in range(m)] + [(i, m) for i in range(m, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
    loop = loop[::2]
    rings = []
    r = min(thick * 0.15, 0.012)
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

def soft_slab(bm, z, centre, size, sag=0.0, m=6, drop=None, drop_z=None):
    """Soft cloth slab (mattress top / coverlet): a subdivided box whose top bulges a little; optional side drops
    (a coverlet hanging over the sides and the foot, with a wavy hem)."""
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    bmesh.ops.subdivide_edges(pb, edges=list(pb.edges), cuts=m, use_grid_fill=True)
    sx, sy, sz = size
    for v in pb.verts:
        x, y, zz = v.co.x * 2, v.co.y * 2, v.co.z * 2
        corner = (abs(x) * abs(y)) ** 3
        p = Vector((x * sx / 2 * (1 - 0.02 * corner), y * sy / 2 * (1 - 0.02 * corner), zz * sz / 2))
        if zz > 0.99:
            p.z += sag * max(0.0, (1 - x * x) * (1 - y * y)) ** 0.5
        v.co = p + Vector(centre)
    for f in pb.faces:
        f[pz] = z
    merge(bm, pb)

def hem_panel(bm, z, a, b, z_top, z_bottom, thick, waves=6, out=Vector((0, 0, 0))):
    """Hanging cloth panel from a to b (X/Y points) between z_top and a wavy hem at z_bottom, slightly folded."""
    pb, pz = new_part()
    a, b = Vector((a[0], a[1], 0)), Vector((b[0], b[1], 0))
    n = waves * 2
    top, bot, top2, bot2 = [], [], [], []
    for i in range(n + 1):
        t = i / n
        p = a + (b - a) * t
        fold = out * (0.015 if i % 2 else -0.005)
        hem = z_bottom + (0.03 if i % 2 else 0.0)
        top.append(pb.verts.new(p + fold + Vector((0, 0, z_top))))
        bot.append(pb.verts.new(p + fold * 1.6 + Vector((0, 0, hem))))
        top2.append(pb.verts.new(p + fold + out * thick + Vector((0, 0, z_top))))
        bot2.append(pb.verts.new(p + fold * 1.6 + out * thick + Vector((0, 0, hem))))
    for i in range(n):
        pb.faces.new((top[i], top[i + 1], bot[i + 1], bot[i]))
        pb.faces.new((top2[i + 1], top2[i], bot2[i], bot2[i + 1]))
        pb.faces.new((bot[i], bot[i + 1], bot2[i + 1], bot2[i]))
        pb.faces.new((top[i + 1], top[i], top2[i], top2[i + 1]))
    pb.faces.new((top[0], bot[0], bot2[0], top2[0]))
    pb.faces.new((top[-1], top2[-1], bot2[-1], bot[-1]))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def curtain(bm, z, at, along, width, z0, z1, pleats=5, depth=0.07, gather=0.5):
    """Pleated curtain gathered at a bed post: a zig-zag outline extruded upward; narrower ('gathered') at the bottom
    where a gold tie holds it."""
    along = Vector(along).normalized()
    side = Vector((-along.y, along.x, 0))
    pts = []
    n = pleats * 2
    for i in range(n + 1):
        t = i / n
        pts.append(Vector((at[0], at[1], 0.0)) + along * width * t + side * (depth if i % 2 else 0.0))
    back = [p + side * 0.02 for p in reversed(pts)]
    outline = [(p.x, p.y) for p in pts + back]
    prism_z(bm, z, outline, z0, z1)

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount

def finish(bm):
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

# ---------------------------------------------------------------- the king's canopy bed
def build_king():
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    W, L = 2.1, 2.4               # mattress
    px, py = 1.12, 1.27           # post centres
    H = 2.85                      # canopy top
    # Plinth-like base frame with moulding, standing on short turned feet.
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(bm, 0, (sx * (W / 2 + 0.02), sy * (L / 2 + 0.02), 0.0), [(0, 0.06), (0.04, 0.07), (0.08, 0.05), (0.12, 0.06)], sides=10)
    box(bm, 0, (0, 0, 0.24), (W + 0.12, L + 0.12, 0.24), bevel=0.02)
    box(bm, 2, (0, -L / 2 - 0.065, 0.24), (W - 0.2, 0.012, 0.04))                       # gold strip at the foot
    for sx in (-1, 1):
        box(bm, 2, (sx * (W / 2 + 0.065), 0, 0.24), (0.012, L - 0.2, 0.04))
    box(bm, 1, (0, -L / 2 - 0.07, 0.24), (0.5, 0.01, 0.12))                             # carved panel at the foot
    dome(bm, 2, (0, -L / 2 - 0.08, 0.24), (0, -1, 0), 0.04, 0.025, sides=8)
    # Mattress, turned-down sheet, red coverlet hanging over the sides and foot with a gold hem.
    soft_slab(bm, 3, (0, 0, 0.5), (W, L, 0.28), sag=0.025)
    soft_slab(bm, 4, (0, -0.25, 0.655), (W + 0.06, L - 0.45, 0.04), sag=0.015)
    for sx in (-1, 1):
        hem_panel(bm, 4, (sx * (W / 2 + 0.035), L / 2 - 0.5), (sx * (W / 2 + 0.035), -L / 2 - 0.03), 0.66, 0.34, 0.015, waves=7, out=Vector((sx, 0, 0)))
    hem_panel(bm, 4, (-W / 2 - 0.035, -L / 2 - 0.035), (W / 2 + 0.035, -L / 2 - 0.035), 0.66, 0.34, 0.015, waves=7, out=Vector((0, -1, 0)))
    box(bm, 7, (0, -L / 2 - 0.05, 0.36), (W + 0.08, 0.02, 0.03))                        # gold hem at the foot
    box(bm, 3, (0, L / 2 - 0.6, 0.685), (W + 0.04, 0.3, 0.03), bevel=0.01)              # sheet folded over
    # Pillows: two big ones against the headboard, two smaller in front, and a bolster.
    for sx in (-1, 1):
        cushion(bm, 0.42, 0.24, 0.16, Matrix.Translation((sx * 0.48, L / 2 - 0.22, 0.86)) @ Matrix.Rotation(math.radians(-62), 4, "X"))
        cushion(bm, 0.3, 0.18, 0.12, Matrix.Translation((sx * 0.36, L / 2 - 0.55, 0.76)) @ Matrix.Rotation(math.radians(-35), 4, "X"),
                z_body=4, z_trim=7)
    lathe(bm, 6, (-0.85, L / 2 - 0.78, 0.73), [(0, 0.04), (0.02, 0.085), (0.1, 0.095), (1.6, 0.095), (1.68, 0.085), (1.7, 0.04)],
          sides=12, matrix=Matrix.Rotation(math.radians(90), 3, "Y"))
    for sx in (-1, 1):
        dome(bm, 7, (sx * 0.86, L / 2 - 0.78, 0.73), (sx, 0, 0), 0.05, 0.03, sides=8)
    # Four turned posts with gold collars and finials.
    post = [(0.0, 0.08), (0.1, 0.08), (0.14, 0.055), (0.55, 0.045), (0.62, 0.065), (0.7, 0.045), (1.4, 0.04), (1.5, 0.058),
            (1.58, 0.04), (2.3, 0.036), (2.38, 0.05), (H - 0.05, 0.04), (H, 0.05)]
    for sx in (-1, 1):
        for sy in (-1, 1):
            lathe(bm, 0, (sx * px, sy * py, 0.0), post, sides=10)
            for zc in (0.62, 1.5):
                lathe(bm, 2, (sx * px, sy * py, zc - 0.03), [(0, 0.066), (0.06, 0.066)], sides=10)
            finial(bm, 2, (sx * px, sy * py, H + 0.06), 0.07)
    # Canopy frame on top: rails with gold trim, a fabric roof and a scalloped valance all round.
    for sy in (-1, 1):
        box(bm, 0, (0, sy * py, H), (2 * px + 0.1, 0.09, 0.12), bevel=0.012)
        box(bm, 2, (0, sy * (py + 0.047), H), (2 * px - 0.1, 0.01, 0.03))
    for sx in (-1, 1):
        box(bm, 0, (sx * px, 0, H), (0.09, 2 * py + 0.1, 0.12), bevel=0.012)
        box(bm, 2, (sx * (px + 0.047), 0, H), (0.01, 2 * py - 0.1, 0.03))
    soft_slab(bm, 5, (0, 0, H + 0.08), (2 * px, 2 * py, 0.03), sag=0.12, m=6)
    for (a, b, o) in (((-px, -py - 0.06), (px, -py - 0.06), Vector((0, -1, 0))), ((px, py + 0.06), (-px, py + 0.06), Vector((0, 1, 0))),
                      ((-px - 0.06, py), (-px - 0.06, -py), Vector((-1, 0, 0))), ((px + 0.06, -py), (px + 0.06, py), Vector((1, 0, 0)))):
        hem_panel(bm, 5, a, b, H + 0.07, H - 0.28, 0.012, waves=9, out=o)
    for (a, b) in (((-px, -py - 0.075), (px, -py - 0.075)), ((-px, py + 0.075), (px, py + 0.075))):
        box(bm, 7, ((a[0] + b[0]) / 2, a[1], H - 0.27), (2 * px, 0.012, 0.025))
    # Curtains gathered at the four posts, tied with gold bands.
    for sx in (-1, 1):
        for sy in (-1, 1):
            # gathered along the long side, just outside the post, so the foot of the bed stays open
            at = (sx * (px + 0.07), sy * (py - 0.05))
            along = (0, -sy, 0)
            curtain(bm, 5, at, along, 0.3, 0.06, H - 0.12, pleats=3, depth=0.05)
            box(bm, 2, (sx * (px + 0.085), sy * (py - 0.2), 1.05), (0.1, 0.34, 0.05), bevel=0.012)
    # Headboard: tall carved panel with the pointed arch, moulded frame, medallion and a sun crest.
    hb_y = L / 2 + 0.06
    spring, apex = 1.75, 2.35
    prism(bm, 1, arch_outline(px - 0.06, 0.36, spring, apex), hb_y - 0.03, hb_y + 0.03)
    band(bm, 0, arch_outline(px - 0.07, 0.38, spring, apex)[1:] + [arch_outline(px - 0.07, 0.38, spring, apex)[0]], hb_y - 0.04, 0.07, 0.07, closed=False)
    inner = arch_outline(px - 0.24, 0.8, spring - 0.08, apex - 0.18)
    band(bm, 2, inner, hb_y - 0.045, 0.03, 0.02)
    n = 12
    cz = spring - 0.05
    prism(bm, 0, [(math.cos(a) * 0.2, cz + math.sin(a) * 0.24) for a in (2 * math.pi * i / n for i in range(n))], hb_y - 0.06, hb_y - 0.03)
    prism(bm, 2, [(math.cos(a) * 0.11, cz + math.sin(a) * 0.13) for a in (2 * math.pi * i / n for i in range(n))], hb_y - 0.075, hb_y - 0.06)
    cz2 = apex + 0.13
    prism(bm, 2, [(math.cos(a) * 0.12, cz2 + math.sin(a) * 0.12) for a in (2 * math.pi * i / 16 for i in range(16))], hb_y - 0.035, hb_y + 0.035)
    for i in range(9):
        a = math.pi * (i + 0.5) / 9 - 0.15
        r0, r1, w = 0.12, (0.24 if i % 2 == 0 else 0.19), 0.04
        p = [(math.cos(a) * r0 - math.sin(a) * w / 2, cz2 + math.sin(a) * r0 + math.cos(a) * w / 2),
             (math.cos(a) * r0 + math.sin(a) * w / 2, cz2 + math.sin(a) * r0 - math.cos(a) * w / 2),
             (math.cos(a) * r1, cz2 + math.sin(a) * r1)]
        prism(bm, 2, p, hb_y - 0.02, hb_y + 0.02)
    # Low footboard with a small arch.
    fb_y = -L / 2 - 0.08
    prism(bm, 1, arch_outline(px - 0.08, 0.36, 0.72, 0.86), fb_y - 0.025, fb_y + 0.025)
    band(bm, 2, arch_outline(px - 0.2, 0.44, 0.68, 0.8), fb_y - 0.035, 0.022, 0.015)
    # Everything up onto a low stone platform with a step at the foot (pack stone, like the throne's).
    for v in bm.verts:
        v.co.z += 0.14
    box(bm, 8, (0, 0, 0.07), (2 * px + 0.5, 2 * py + 0.5, 0.14), bevel=0.02)
    box(bm, 8, (0, -py - 0.42, 0.045), (1.4, 0.3, 0.09), bevel=0.015)
    jitter(bm, 0.0015)
    finish(bm)
    return bm

# ---------------------------------------------------------------- dancers' beds
def build_dancer():
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    W, L = 0.95, 2.0
    # Low frame on short block feet, with a moulded rail.
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, 0, (sx * (W / 2 - 0.02), sy * (L / 2 - 0.02), 0.05), (0.09, 0.09, 0.1), bevel=0.01)
    box(bm, 0, (0, 0, 0.16), (W + 0.06, L + 0.06, 0.13), bevel=0.015)
    box(bm, 1, (0, -L / 2 - 0.035, 0.16), (W - 0.2, 0.01, 0.06))
    # Mattress, quilt with a hanging edge, folded blanket at the foot, pillow.
    soft_slab(bm, 3, (0, 0, 0.31), (W - 0.02, L - 0.02, 0.17), sag=0.02, m=5)
    soft_slab(bm, 4, (0, -0.18, 0.405), (W + 0.03, L - 0.38, 0.03), sag=0.01, m=5)
    for sx in (-1, 1):
        hem_panel(bm, 4, (sx * (W / 2 + 0.017), L / 2 - 0.39), (sx * (W / 2 + 0.017), -L / 2 - 0.015), 0.41, 0.22, 0.012, waves=6, out=Vector((sx, 0, 0)))
    hem_panel(bm, 4, (-W / 2 - 0.017, -L / 2 - 0.017), (W / 2 + 0.017, -L / 2 - 0.017), 0.41, 0.22, 0.012, waves=4, out=Vector((0, -1, 0)))
    box(bm, 7, (0, -L / 2 + 0.25, 0.43), (W + 0.035, 0.05, 0.012))                    # stripe across the quilt
    for k in range(3):                                                                # folded blanket
        box(bm, 7 if k == 1 else 5, (0.05, -L / 2 + 0.3, 0.44 + k * 0.03), (W - 0.2 - k * 0.02, 0.3, 0.03), bevel=0.01)
    box(bm, 3, (0, L / 2 - 0.42, 0.425), (W, 0.18, 0.025), bevel=0.008)              # sheet folded over
    cushion(bm, 0.36, 0.17, 0.12, Matrix.Translation((0, L / 2 - 0.2, 0.47)) @ Matrix.Rotation(math.radians(-20), 4, "X"))
    # Headboard: small pointed arch with a moulded frame, three slats and finials (same language as the throne).
    hb_y = L / 2 + 0.03
    prism(bm, 0, arch_outline(W / 2, 0.1, 0.75, 1.0), hb_y - 0.025, hb_y + 0.025)
    band(bm, 1, arch_outline(W / 2 - 0.09, 0.42, 0.72, 0.9), hb_y - 0.035, 0.025, 0.02)
    for x in (-0.15, 0.0, 0.15):
        box(bm, 2 if x == 0 else 1, (x, hb_y - 0.035, 0.6), (0.03, 0.02, 0.28))
    for sx in (-1, 1):
        finial(bm, 2, (sx * (W / 2 - 0.03), hb_y, 0.75), 0.04)
    jitter(bm, 0.001)
    finish(bm)
    return bm

def build_mat():
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    W, L = 0.9, 1.9
    soft_slab(bm, 3, (0, 0, 0.045), (W, L, 0.09), sag=0.012, m=5)                   # thin mattress on the floor
    box(bm, 7, (0, 0, 0.045), (W + 0.012, L + 0.012, 0.02))                           # piped edge
    soft_slab(bm, 4, (0.04, -0.2, 0.1), (W - 0.02, L - 0.6, 0.025), sag=0.008, m=4)
    hem_panel(bm, 4, (-W / 2 + 0.03, -L / 2 + 0.1), (W / 2 + 0.03, -L / 2 + 0.1), 0.11, 0.01, 0.01, waves=4, out=Vector((0, -1, 0)))
    for k in range(2):
        box(bm, 5, (-0.05, L / 2 - 0.15 - k * 0.0, 0.11 + k * 0.03), (0.5 - k * 0.04, 0.22, 0.03), bevel=0.01)
    cushion(bm, 0.3, 0.14, 0.1, Matrix.Translation((0.0, L / 2 - 0.32, 0.17)) @ Matrix.Rotation(math.radians(-12), 4, "X"))
    jitter(bm, 0.001)
    finish(bm)
    return bm

# ---------------------------------------------------------------- UVs: each connected part gets its zone's swatch and
# its own bottom-to-top shade, like the pack's pieces.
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
mat = bpy.data.materials.new("TFD_Atlas_1A")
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

pieces = [("Bed_King", build_king)] + [("Bed_Dancer_" + v, build_dancer) for v in "ABC"] + [("Bed_Mat", build_mat)]
objects = []
for name, make in pieces:
    ob = new_object(name, make())
    ob.data.materials.append(mat)
    apply_uvs(ob, name)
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
bpy.data.objects["Bed_King"].location = (-1.7, 0.6, 0)
for i, v in enumerate("ABC"):
    bpy.data.objects["Bed_Dancer_" + v].location = (0.6 + i * 1.25, 0.4, 0)
bpy.data.objects["Bed_Mat"].location = (1.85, -2.0, 0)
bpy.data.objects["Bed_Mat"].rotation_euler = (0, 0, math.radians(90))
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=7.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)
sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 28
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.2, -6.2, 3.3)
cam.rotation_euler = (Vector((0.2, 0.4, 0.9)) - cam.location).to_track_quat("-Z", "Y").to_euler()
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
