# AI-assisted: Claude Code, 08.12.2026, palace decor batch 11 (statues: Sun Goddess x2, phoenix x2, veil dancer, guardian lion) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch11.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# The women are the CC0 Quaternius base body (decor_figure.py) in modelled drapery; the animals are solids fused by a voxel remesh.
# Fronts face -Y, pivot at the bottom centre of the pedestal. Mesh "X" becomes prefab P_Decor_X.
import sys, os, math
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
from mathutils import Vector, Matrix
import decor_common as dc

ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = sys.argv[sys.argv.index("--") + 1:][:4]
dc.PALETTE.update({
    "statue":    (dc.swatch("stone", 1), 0.26, 0.60),    # pale carved stone
    "statue_hair": (dc.swatch("stone", 1), 0.2, 0.48),
    "stone":     (dc.swatch("stone", 0), 0.16, 0.42),
    "stone_rim": (dc.swatch("stone", 1), 0.12, 0.42),
    "gold":      (dc.swatch("metal", 10), 0.25, 0.70),
    "flame":     (dc.swatch("veg", 8), 0.35, 0.80),
})
Z = {n: i + 1 for i, n in enumerate(dc.PALETTE)}
ZONES = {i: n for n, i in Z.items()}
TAU = 2 * math.pi
V = Vector

# ---------------------------------------------------------------- solids to carve from
def ell(bm, c, r, rot=None):
    pb, pz = dc.new_part()
    bmesh.ops.create_icosphere(pb, subdivisions=3, radius=1.0)
    for v in pb.verts:
        p = V((v.co.x * r[0], v.co.y * r[1], v.co.z * r[2]))
        v.co = (rot @ p if rot else p) + V(c)
    dc._finish_part(bm, pb, pz, 1)

def limb(bm, pts, radii):
    """Round limb through the points, with a ball at every joint."""
    for p, r in zip(pts, radii): ell(bm, p, (r, r, r))
    for (a, b), (ra, rb) in zip(zip(pts[:-1], pts[1:]), zip(radii[:-1], radii[1:])):
        d = V(b) - V(a)
        dc.lathe(bm, 1, V(a), [(0, ra), (d.length, rb)], sides=14, matrix=d.to_track_quat("Z", "Y").to_matrix())

def robe(bm, rows, folds=11, twist=0.0):
    """Cloth / torso: rows = (z, rx, ry, cx, cy, fold depth) from the bottom up."""
    pb, pz = dc.new_part()
    n = 66
    rings = []
    for z, rx, ry, cx, cy, f in rows:
        ring = []
        for i in range(n):
            a = TAU * i / n
            k = 1 + f * math.cos(folds * a + twist * z)
            ring.append(pb.verts.new((cx + math.cos(a) * rx * k, cy + math.sin(a) * ry * k, z)))
        rings.append(ring)
    for a, b in zip(rings[:-1], rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            pb.faces.new((a[i], a[j], b[j], b[i]))
    pb.faces.new(rings[0]); pb.faces.new(rings[-1])
    dc._finish_part(bm, pb, pz, 1)

def ribbon(bm, pts, height, thick):
    """Cloth band along a smooth path (Catmull-Rom), standing on edge."""
    P = [V(p) for p in pts]
    P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    path = []
    for i in range(1, len(P) - 2):
        for k in range(6):
            t = k / 6
            a, b, c, d = P[i - 1:i + 3]
            path.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    path.append(P[-2])
    pb, pz = dc.new_part()
    rows = []
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        up = (V((0, 0, 1)) - d * d.z).normalized()
        s = d.cross(up) * thick / 2
        h = up * height * (0.45 + 0.55 * math.sin(math.pi * min(1, max(0, i / (len(path) - 1))))) / 2
        rows.append([pb.verts.new(p + s + h), pb.verts.new(p + s - h), pb.verts.new(p - s - h), pb.verts.new(p - s + h)])
    for a, b in zip(rows[:-1], rows[1:]):
        for i in range(4):
            pb.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
    pb.faces.new(rows[0]); pb.faces.new(rows[-1])
    dc._finish_part(bm, pb, pz, 1)

def carve(bm, zone, src, voxel, tris, smooth=2):
    """Fuse the solids in 'src' into one skin (voxel remesh), soften, reduce to about 'tris' triangles, add to bm."""
    me = bpy.data.meshes.new("carve"); src.to_mesh(me); src.free()
    ob = bpy.data.objects.new("carve", me); bpy.context.scene.collection.objects.link(ob)
    r = ob.modifiers.new("r", "REMESH"); r.mode = "VOXEL"; r.voxel_size = voxel
    s = ob.modifiers.new("s", "SMOOTH"); s.factor = 0.5; s.iterations = smooth
    def baked():
        dg = bpy.context.evaluated_depsgraph_get(); dg.update()
        return bpy.data.meshes.new_from_object(ob.evaluated_get(dg))
    full = baked()
    count = sum(len(p.vertices) - 2 for p in full.polygons)
    d = ob.modifiers.new("d", "DECIMATE"); d.ratio = min(1.0, tris / max(1, count))
    low = baked()
    pb = bmesh.new(); pb.from_mesh(low)
    pz = pb.faces.layers.int.get("zone") or pb.faces.layers.int.new("zone")
    dc._finish_part(bm, pb, pz, Z[zone])
    bpy.data.objects.remove(ob)

# ---------------------------------------------------------------- crisp parts
def ring(bm, z, prof, at=(0, 0, 0), sides=16, rot=None):
    pb, pz = dc.new_part()
    rot = Matrix.Identity(3) if rot is None else rot
    rings = [[pb.verts.new(rot @ V((math.cos(TAU * i / sides) * r, math.sin(TAU * i / sides) * r, h)) + V(at)) for i in range(sides)] for h, r in prof]
    for k in range(len(rings)):
        a, b = rings[k], rings[(k + 1) % len(rings)]
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((a[i], a[j], b[j], b[i]))
    dc._finish_part(bm, pb, pz, Z[z])

def hoop(bm, z, at, rx, ry, h, t):
    """Gold band around the body (belt, collar, crown)."""
    ring(bm, z, [(-h / 2, 1.0), (-h / 2, 1 + t), (h / 2, 1 + t), (h / 2, 1.0)], at=at, rot=Matrix.Diagonal((rx, ry, 1.0)))

def blade(bm, z, base, tip, width, normal, thick=0.02, bend=(0, 0, 0), segs=4):
    """Feather / flame: pointed blade from base to tip, widest past the middle, bowed by 'bend'."""
    pb, pz = dc.new_part()
    base, tip, bend = V(base), V(tip), V(bend)
    d = (tip - base).normalized()
    nrm = (V(normal) - d * V(normal).dot(d)).normalized()
    side = d.cross(nrm)
    rows = []
    for k in range(segs):
        t = k / segs
        w = width * 0.5 * (0.45 + 1.1 * t * (1.5 - t)) * (1.0 if t < 0.7 else 0.85)
        p = base.lerp(tip, t) + bend * 4 * t * (1 - t)
        rows.append([pb.verts.new(p + side * w), pb.verts.new(p + nrm * thick), pb.verts.new(p - side * w), pb.verts.new(p - nrm * thick)])
    end = pb.verts.new(tip)
    for a, b in zip(rows[:-1], rows[1:]):
        for i in range(4):
            pb.faces.new((a[i], a[(i + 1) % 4], b[(i + 1) % 4], b[i]))
    for i in range(4): pb.faces.new((rows[-1][i], rows[-1][(i + 1) % 4], end))
    pb.faces.new(rows[0])
    dc._finish_part(bm, pb, pz, Z[z])

FACE = Matrix.Rotation(math.pi / 2, 3, "X")        # local +Z -> -Y (toward the viewer)

def sun(bm, at, r, rays=16, hollow=False, z="gold", depth=0.05):
    """Sun disc (or halo ring) facing the viewer, with alternating long and short rays."""
    at = V(at)
    if hollow:
        ring(bm, z, [(-depth / 2, r * 0.82), (-depth / 2, r), (depth / 2, r), (depth / 2, r * 0.82)], at=at, sides=24, rot=FACE)
    else:
        dc.lathe(bm, Z[z], at, [(-depth, r * 0.9), (-depth * 0.6, r), (depth * 0.6, r), (depth, r * 0.9)], sides=24, matrix=FACE)
        ring(bm, "gold_dark", [(depth, r * 0.6), (depth * 1.4, r * 0.6), (depth * 1.4, r * 0.72), (depth, r * 0.72)], at=at, sides=24, rot=FACE)
        dc.dome(bm, Z["flame"], at + V((0, -depth, 0)), (0, -1, 0), r * 0.38, r * 0.16, sides=12)
    for i in range(rays):
        a = TAU * (i + 0.5) / rays
        d = V((math.cos(a), 0, math.sin(a)))
        blade(bm, z, at + d * r * 0.95, at + d * r * (1.5 if i % 2 else 1.28), r * 0.22, (0, -1, 0), thick=depth * 0.5, segs=3)

def flames(bm, at, r, h, n=7):
    at = V(at)
    for i in range(n):
        a = TAU * i / n
        o = V((math.cos(a), math.sin(a), 0))
        hh = h * (0.6 + 0.25 * (i % 3) / 2)
        blade(bm, "flame" if i % 2 else "gold", at + o * r * 0.6, at + o * r * 0.45 + V((0, 0, hh)), r * 0.7, o, thick=r * 0.18, bend=o * r * 0.3)
    blade(bm, "flame", at, at + V((0, 0, h)), r * 0.9, (0, -1, 0), thick=r * 0.3)

def pedestal(bm, w, h, emblem=True):
    """Weathered square plinth: stepped foot, carved border like the pack's chests, a sun in an arched panel."""
    dc.block(bm, Z["stone"], (0, 0, 0.06), (w + 0.2, w + 0.2, 0.12), bevel=0.03, chips=2, seed=int(w * 100))
    dc.block(bm, Z["stone_rim"], (0, 0, 0.16), (w + 0.08, w + 0.08, 0.1), bevel=0.03, chips=1, seed=int(w * 100) + 1)
    dc.box(bm, Z["stone"], (0, 0, (0.2 + h - 0.14) / 2), (w - 0.06, w - 0.06, h - 0.34), bevel=0.015)
    dc.block(bm, Z["stone_rim"], (0, 0, h - 0.07), (w + 0.1, w + 0.1, 0.14), bevel=0.035, chips=2, seed=int(w * 100) + 2)
    y = -(w - 0.06) / 2
    for k in range(4):
        m = Matrix.Rotation(k * math.pi / 2, 4, "Z")
        dc.zigzag(bm, Z["stone_rim"], -w / 2 + 0.05, w / 2 - 0.05, h - 0.175, 0.06, y, 0.03, max(5, int(w * 9)), matrix=m)
        if not emblem: continue
        dc.prism(bm, Z["stone_rim"], dc.arch_outline(w * 0.36, 0.23, h * 0.5, h - 0.22, n=8), y - 0.025, y + 0.02, matrix=m)
        dc.prism(bm, Z["stone"], dc.arch_outline(w * 0.3, 0.26, h * 0.49, h - 0.26, n=8), y - 0.032, y + 0.02, matrix=m)
        for s in (-1, 1): dc.block(bm, Z["stone_rim"], (s * (w / 2 - 0.06), y - 0.005, (0.2 + h - 0.2) / 2), (0.08, 0.05, h - 0.42), bevel=0.015, seed=k, matrix=m)
    if emblem: sun(bm, (0, y - 0.04, 0.26 + (h - 0.52) * 0.46), min(w * 0.11, (h - 0.5) * 0.26), rays=12, depth=0.014)

def on_pedestal(bm, fig, h, scale):
    dc.add(bm, fig, Matrix.Translation((0, 0, h - 0.01)) @ Matrix.Scale(scale, 4))
    dc.finish(bm)
    return bm

# ---------------------------------------------------------------- women (08.12.2026: real figures from the CC0 base body, with carved drapery)
import decor_figure as df
from mathutils.bvhtree import BVHTree
_rest = None

def rest():
    """The unposed body: which faces are torso, and a ray tree of the torso only (no arms) to lay the dress on."""
    global _rest
    if _rest is None:
        parts, _ = df.figure([])
        v, f = next((v, f) for k, v, f in parts if k == "body")
        mid = [sum((v[i] for i in p), V()) / len(p) for p in f]
        torso = [p for p, m in zip(f, mid) if abs(m.x) < 0.2 and m.z < 1.44]
        _rest = (mid, BVHTree.FromPolygons(v, torso))
    return _rest

def sheet(bm, rows, z="statue", closed=False, thick=0.012):
    """Cloth from a grid of points, given a little thickness."""
    pb, pz = dc.new_part()
    vs = [[pb.verts.new(p) for p in r] for r in rows]
    n = len(vs[0])
    for a, b in zip(vs[:-1], vs[1:]):
        for i in range(n if closed else n - 1):
            j = (i + 1) % n
            pb.faces.new((a[i], a[j], b[j], b[i]))
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    if thick: bmesh.ops.solidify(pb, geom=list(pb.faces), thickness=thick)
    dc._finish_part(bm, pb, pz, Z[z])

_field = None
Z0, DZ, NZ, NA = 0.88, 0.01, 53, 144

def chest():
    """Smooth radius of the clothed torso on an (angle, height) grid: cloth spans the hollows instead of copying them."""
    global _field
    if _field is None:
        import numpy as np
        _, tree = rest()
        F = np.full((NZ, NA), np.nan)
        for zi in range(NZ):
            o = V((0, 0.02, Z0 + zi * DZ))
            for ai in range(NA):
                a = TAU * ai / NA
                d = V((math.cos(a), math.sin(a), 0))
                hit = tree.ray_cast(o + d * 0.7, -d, 0.68)[0]
                if hit is not None: F[zi, ai] = min((hit - o).length, 0.2)
        for zi in range(NZ):                                    # gaps at the armpits: carry the form up from below
            bad = np.isnan(F[zi])
            F[zi, bad] = F[zi - 1, bad] if zi else 0.14
        ang = np.arange(NA) * TAU / NA
        H = F.copy()                                            # taut cloth: horizontal hull of every slice
        for zi in range(NZ):
            p = np.stack([np.cos(ang) * F[zi], np.sin(ang) * F[zi]], 1)
            th = np.arange(NA) * TAU / NA
            sup = (p @ np.stack([np.cos(th), np.sin(th)])).max(0)        # support function
            c = np.cos(ang[:, None] - th[None, :])
            q = np.where(c > 0.2, sup[None, :] / np.where(c > 0.2, c, 1), 9).min(1)
            H[zi] = q
        F = F * 0.45 + H * 0.55
        for _ in range(10):                                     # soften both ways
            F = (np.roll(F, 1, 1) + 2 * F + np.roll(F, -1, 1)) / 4
        for _ in range(14):
            P = np.pad(F, ((1, 1), (0, 0)), "edge")
            F = (P[:-2] + 2 * P[1:-1] + P[2:]) / 4
        F = (F + F[:, (NA // 2 - np.arange(NA)) % NA]) / 2      # left = right
        _field = F
    return _field

def skin(a, z):
    F = chest()
    zi = min(max((z - Z0) / DZ, 0), NZ - 1.001); ai = (a % TAU) / TAU * NA
    i, k = int(zi), int(ai) % NA
    u, w = zi - i, ai - int(ai)
    return float((F[i, k] * (1 - w) + F[i, (k + 1) % NA] * w) * (1 - u) + (F[i + 1, k] * (1 - w) + F[i + 1, (k + 1) % NA] * w) * u)

def on_skin(a, z, out):
    r = skin(a, z) + out
    return V((math.cos(a) * r, 0.02 + math.sin(a) * r, z))

BODICE = 0.012
def neckline(a):
    front = max(0.0, -math.sin(a))
    return 1.31 + 0.05 * front ** 1.5 - 0.05 * math.exp(-((a - 1.5 * math.pi) / 0.2) ** 2)

def dress(bm, hem, flare, fold, twist=0.0, z_hem=0.0, sway=0.0, overfold=True):
    """Gown laid on the torso: follows the body down to the hips, then falls in folds to the hem."""
    N = 108
    def folds(a, z, k):
        t = twist * (1.0 - z)
        s = 0.55 * math.cos(11 * a + t * 3 + 0.4 * math.sin(2 * a)) + 0.3 * math.cos(19 * a + 1.3 + t * 4) + 0.25 * math.cos(7 * a + 2.1 + t * 2)
        return k * (abs(s) ** 0.8 * math.copysign(1, s))
    def grid(z_low, flare_, out, amp, z_top=None):
        rows = []
        steps = [0.0 + i / 20 for i in range(20)] + [1 + i / 22 for i in range(23)] if not z_top else [1 + i / 20 for i in range(21)]
        for k in steps:
            row = []
            for i in range(N):
                a = TAU * i / N
                zt = z_top or neckline(a)
                mid = z_top or 1.06
                z = zt + (mid - zt) * k if k < 1 else mid + (z_low(a) - mid) * (k - 1)
                r = skin(a, z) + BODICE + out
                drop = max(0.0, min(1.0, 1.0 - z))
                r += flare_ * drop ** 1.35
                r += folds(a, z, amp * min(1, max(0, (1.1 - z) * 1.8)) ** 0.9)
                if z >= 1.06: r += 0.003 * math.cos(26 * a) * min(1, max(0, 1.2 - z) * 14)      # gathers above the belt
                row.append(V((math.cos(a) * r + sway * drop ** 2, 0.02 + math.sin(a) * r * (1 - 0.04 * min(1, drop * 6)), z)))
            rows.append(row)
        return rows
    sheet(bm, grid(lambda a: z_hem + 0.012 * math.cos(11 * a), flare, 0.0, fold), closed=True, thick=0.0)
    if overfold:                                                # shorter layer over the hips, hem rising at the sides
        rows = grid(lambda a: 0.66 + 0.13 * abs(math.cos(a)) + 0.03 * math.cos(13 * a), flare * 0.75, 0.01, fold * 0.8, 1.085)
        sheet(bm, rows, closed=True, thick=0.01)

def wrap(f, waist=1.1):
    """Grecian bodice: a pleated band from each shoulder over the chest, crossing to the other hip; same at the back."""
    for s in (-1, 1):
        for face in (-1, 1):                                    # front, back
            rows = []
            for k in range(29):
                t = k / 28
                row = []
                for j in range(17):
                    u = j / 8 - 1                               # -1 = inner (neck) edge, 1 = outer edge
                    # side angle from the middle of the chest: outer at the shoulder, over to the other side at the waist
                    off = (0.64 + 0.36 * u) * (1 - t) + (-0.42 + 0.34 * u) * t
                    z = 1.375 - 0.012 * u + (waist - 1.375) * t
                    a = face * math.pi / 2 + (off * s if face < 0 else -off * s)
                    p = on_skin(a, z, BODICE + 0.008 + (0.013 if s > 0 else 0.0) + 0.0065 * math.cos(u * 3.5 * math.pi))
                    if t < 0.22:                                # run up over the shoulder
                        w = (1 - t / 0.22); w = w * w * (3 - 2 * w)
                        p = p.lerp(V((s * (0.118 + 0.035 * u), -0.004, 1.474 - 0.008 * (u + 0.3) ** 2 + 0.003 * math.cos(u * 4 * math.pi))), w)
                        p.z += 0.02 * math.sin(math.pi * w); p.y += face * 0.035 * math.sin(math.pi * w)
                    row.append(p)
                rows.append(row)
            sheet(f, rows, thick=0.008)
        dc.dome(f, Z["gold"], (s * 0.12, -0.012, 1.478), (s * 0.3, -0.3, 1), 0.028, 0.016, sides=14)

def woman(f, aims, turns=(), hair="Hair_Long", curl=0.25, feet=False):
    """Adds the posed body without its hidden torso and legs; returns the joint positions."""
    parts, joints = df.figure(aims, turns, hair, curl)
    mid, _ = rest()
    for kind, v, faces in parts:
        if kind == "body":
            faces = [p for p, m in zip(faces, mid) if m.z > 1.27 or abs(m.x) > 0.26 or (feet and m.z < 0.6)]
        pb, pz = dc.new_part()
        used = sorted({i for p in faces for i in p})
        at = {i: pb.verts.new(v[i]) for i in used}
        for p in faces:
            try: pb.faces.new([at[i] for i in p]).__setitem__(pz, Z["statue_hair" if kind in ("hair", "brow") else "statue"])
            except ValueError: pass
        bmesh.ops.remove_doubles(pb, verts=list(pb.verts), dist=0.0004)
        dc.merge(f, pb)
    return joints

def spline(pts, n=5):
    P = [V(p) for p in pts]
    P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for k in range(n):
            t = k / n
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-2]]

def scarf(bm, pts, wide, side=(0, 0, 1), z="statue", waves=3, amp=0.02):
    """Long folded cloth along a path; 'side' is the direction across it."""
    path = spline(pts)
    rows = []
    for i, p in enumerate(path):
        t = i / (len(path) - 1)
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        s = (V(side) - d * V(side).dot(d)).normalized(); n = d.cross(s)
        w = (wide(t) if callable(wide) else wide) / 2
        rows.append([p + s * w * u + n * amp * math.cos(waves * math.pi * u + 2.5 * t) for u in (j / 4 - 1 for j in range(9))])
    sheet(bm, rows, z, thick=0.014)

def cape(bm, wide, length=1.38, back=0.26, z_top=1.43):
    """Cloak hanging from the shoulders down the back."""
    rows = []
    for k in range(13):
        t = k / 12
        row = []
        for j in range(33):
            u = j / 16 - 1
            x = u * (0.17 + (wide - 0.17) * t ** 0.8)
            y = 0.085 + 0.07 * math.sin(min(1, t * 3) * math.pi / 2) + back * t ** 1.2 - (0.1 + 0.12 * t) * u * u
            fold = (0.004 + 0.03 * t) * (math.cos(13 * u + 0.6) + 0.5 * math.cos(23 * u))
            row.append(V((x, y + fold, z_top - 0.02 * u * u - (length + 0.012 * math.cos(13 * u)) * t)))
        rows.append(row)
    sheet(bm, rows, thick=0.016)

def jewels(f, belt_z=1.085, collar=True):
    top = BODICE + 0.02
    for dz, t in ((-0.022, 0.004), (0.0, 0.009), (0.022, 0.004)):   # three cords that follow the waist
        pb, pz = dc.new_part()
        loops = []
        for i in range(60):
            a = TAU * i / 60
            loops.append([pb.verts.new(on_skin(a, belt_z, top - 0.016 + o) + V((0, 0, dz + h))) for o, h in ((-0.02, -0.012), (t + 0.006, -0.011), (t + 0.012, 0), (t + 0.006, 0.011), (-0.02, 0.012))])
        for a, b in zip(loops, loops[1:] + loops[:1]):
            for k in range(5): pb.faces.new((a[k], a[(k + 1) % 5], b[(k + 1) % 5], b[k]))
        dc._finish_part(f, pb, pz, Z["gold"])
    c = on_skin(1.5 * math.pi, belt_z, top)
    dc.dome(f, Z["gold"], c, (0, -1, 0), 0.04, 0.022, sides=16)
    dc.dome(f, Z["red"], c + V((0, -0.016, 0)), (0, -1, 0), 0.018, 0.013, sides=12)
    if collar:                                                 # necklace of small suns
        for i in range(15):
            a = math.pi * (1.02 + 0.96 * i / 14)
            p = V((math.cos(a) * 0.105, -0.02 + math.sin(a) * 0.085, 1.44 + 0.035 * abs(math.cos(a)) ** 2 - 0.03 * -math.sin(a)))
            dc.dome(f, Z["gold"], p, (math.cos(a) * 0.5, -1, 0.5), 0.013 if i % 2 else 0.018, 0.012, sides=8)

def crown(f, head, rays=9, l=0.13):
    """Radiant crown round the brow; head = the head joint."""
    c = V((0, head.y - 0.005, head.z + 0.175))
    hoop(f, "gold", c, 0.093, 0.112, 0.026, 0.07)
    for i in range(rays):
        a = math.pi * (1.0 + i / (rays - 1))
        d = V((math.cos(a) * 0.097, math.sin(a) * 0.117, 0))
        h = l * (0.6 + 0.4 * math.sin(math.pi * i / (rays - 1)))
        blade(f, "gold", c + d, c + d * 1.28 + V((0, 0, h)), 0.032, (d.x, d.y, 0), thick=0.007, segs=3)
    dc.dome(f, Z["red"], c + V((0, -0.118, 0.002)), (0, -1, 0), 0.014, 0.012, sides=10)

def long_hair(f, waves=5):
    """Wavy hair down the back."""
    for j in range(waves):
        x = (j - (waves - 1) / 2) * 0.042
        pts = [(x * 0.8, 0.09, 1.62), (x * 1.3 + 0.012, 0.125, 1.5), (x * 1.5 - 0.016, 0.15, 1.36), (x * 1.4 + 0.016, 0.15, 1.22), (x * 0.9, 0.16, 1.1 - 0.03 * (j % 2))]
        path = spline(pts, 5)
        rows = []
        for k, p in enumerate(path):
            t = k / (len(path) - 1)
            r = 0.038 * (1 - 0.85 * t ** 2)
            rows.append([p + V((math.cos(TAU * q / 10) * r, math.sin(TAU * q / 10) * r, 0)) for q in range(10)])
        sheet(f, rows, "statue_hair", closed=True, thick=0.0)

def arm_rings(f, joints):
    for s in "lr":
        a, b = joints["lowerarm_" + s], joints["hand_" + s]
        d = b - a
        for t, r in ((0.9, 0.034),):
            ring(f, "gold", [(-0.02, r), (-0.018, r + 0.01), (0.018, r + 0.01), (0.02, r)], at=a + d * t, sides=18, rot=d.to_track_quat("Z", "Y").to_matrix())

def both(up, low, hand):
    out = []
    for s, k in (("r", 1), ("l", -1)):
        m = lambda d: (d[0] * k, d[1], d[2])
        out += [("upperarm_" + s, "lowerarm_" + s, m(up)), ("lowerarm_" + s, "hand_" + s, m(low)), ("hand_" + s, "middle_01_" + s, m(hand))]
    return out

def goddess_sun():
    """Sun Goddess lifting the sun above her head, cloak falling behind her."""
    f = dc.new_mesh()
    j = woman(f, both((0.75, 0.12, 0.65), (-0.32, 0.1, 0.95), (-0.2, 0.1, 1)), [("Head", (1, 0, 0), 0.08)], curl=0.15)
    dress(f, 0, 0.17, 0.055)
    cape(f, 0.46)
    long_hair(f); wrap(f); jewels(f); crown(f, j["Head"]); arm_rings(f, j)
    for s in (-1, 1):                                           # veil from the wrists down to the hips
        h = j["hand_l"] if s > 0 else j["hand_r"]
        scarf(f, [(h.x * 0.98, h.y + 0.03, h.z - 0.02), (s * 0.36, 0.07, 1.5), (s * 0.34, 0.1, 1.2), (s * 0.3, 0.06, 0.85), (s * 0.36, 0.0, 0.55)], lambda t: 0.07 + 0.16 * math.sin(math.pi * min(1, t * 1.2) * 0.5), (0, 1, 0), waves=3, amp=0.022)
    sun(f, (0, j["hand_l"].y - 0.02, j["hand_l"].z + 0.31), 0.25, rays=18, depth=0.04)
    bm = dc.new_mesh(); pedestal(bm, 1.1, 0.8)
    return on_pedestal(bm, f, 0.8, 1.3)

def goddess_flame():
    """Veiled Sun Goddess offering the sacred fire in a bowl, with a sun halo."""
    f = dc.new_mesh()
    j = woman(f, both((0.3, 0.2, -0.95), (-0.28, 0.95, 0.08), (-0.2, 0.95, 0.15)), [("Head", (1, 0, 0), -0.14)], curl=0.1)
    dress(f, 0, 0.15, 0.055)
    hd = j["Head"]
    rows = []                                                   # veil: over the head, opening round the face, down the back
    for k in range(20):
        t = k / 19
        row = []
        for q in range(37):
            u = q / 18 - 1
            if t < 0.3:
                e = t / 0.3 * math.pi / 2                       # dome over the head
                a = u * (0.35 + 1.25 * t / 0.3)
                p = V((math.sin(a) * 0.128 * math.sin(e) ** 0.7, 0.03 + math.cos(a) * 0.14 * math.sin(e) ** 0.7, hd.z + 0.13 + 0.14 * math.cos(e)))
            else:
                w = (t - 0.3) / 0.7
                a = u * (1.6 - 0.25 * w)
                rr = 0.128 + 0.13 * min(1, w * 4) ** 0.8 + 0.24 * w ** 1.4
                fold = (0.002 + 0.028 * w) * (math.cos(15 * u + 0.4) + 0.5 * math.cos(25 * u))
                p = V((math.sin(a) * (rr + fold), 0.03 + math.cos(a) * (rr * 0.72 + fold) + 0.02 * w, hd.z + 0.13 - 1.64 * w ** 1.05))
            row.append(p)
        rows.append(row)
    sheet(f, rows, thick=0.014)
    wrap(f); jewels(f); arm_rings(f, j)
    hoop(f, "gold", (0, hd.y + 0.005, hd.z + 0.16), 0.086, 0.104, 0.022, 0.06)
    hands = (j["hand_l"] + j["hand_r"]) / 2 + V((0, -0.1, 0))
    b = hands + V((0, 0, -0.01))
    dc.lathe(f, Z["gold"], b, [(-0.035, 0.05), (-0.01, 0.045), (0.02, 0.1), (0.07, 0.15), (0.095, 0.165), (0.1, 0.155), (0.06, 0.1)], sides=28)
    flames(f, b + V((0, 0, 0.06)), 0.11, 0.3)
    sun(f, (0, 0.13, hd.z + 0.13), 0.27, rays=20, hollow=True, depth=0.035)
    bm = dc.new_mesh(); pedestal(bm, 0.95, 0.75)
    return on_pedestal(bm, f, 0.75, 1.15)

def dancer():
    """Veil dancer in a turn: swirling skirt, one arm up, the veil flying between her hands."""
    f = dc.new_mesh()
    j = woman(f, [("upperarm_r", "lowerarm_r", (0.6, 0.1, 0.75)), ("lowerarm_r", "hand_r", (-0.5, 0.15, 0.85)), ("hand_r", "middle_01_r", (-0.6, 0.2, 0.6)),
                  ("upperarm_l", "lowerarm_l", (-0.92, 0.15, -0.1)), ("lowerarm_l", "hand_l", (-0.85, 0.3, 0.35)), ("hand_l", "middle_01_l", (-0.95, 0.2, -0.05))],
              [], hair="Hair_Long", curl=0.2, feet=True)
    dress(f, 0, 0.29, 0.075, twist=2.4, z_hem=0.1, sway=0.05)
    long_hair(f); wrap(f); jewels(f, 1.07); arm_rings(f, j)
    for i in range(16):                                         # belt coins
        a = TAU * i / 16
        dc.dome(f, Z["gold"], on_skin(a, 1.02, BODICE + 0.034), (math.cos(a), math.sin(a), 0), 0.017, 0.008, sides=10)
    hoop(f, "gold", (0.0, j["Head"].y, j["Head"].z + 0.16), 0.091, 0.11, 0.02, 0.07)
    r, l = j["hand_r"], j["hand_l"]
    scarf(f, [(r.x + 0.02, r.y - 0.02, r.z - 0.02), (r.x - 0.2, 0.08, r.z - 0.1), (r.x - 0.3, 0.16, 1.5), (-0.42, 0.28, 1.25), (-0.1, 0.36, 1.02), (0.3, 0.3, 1.08), (l.x - 0.06, 0.1, l.z - 0.18), (l.x + 0.02, l.y, l.z + 0.02), (l.x + 0.16, l.y - 0.02, l.z - 0.18), (l.x + 0.1, l.y + 0.02, l.z - 0.5)],
          lambda t: 0.05 + 0.2 * abs(math.sin(1.5 * math.pi * t)) ** 0.7, (0, 0.5, 1), waves=3, amp=0.02)
    bm = dc.new_mesh(); pedestal(bm, 0.95, 0.75)
    return on_pedestal(bm, f, 0.75, 1.15)

# ---------------------------------------------------------------- phoenix
def phoenix_head(src, f, c, s=1.0):
    c = V(c)
    ell(src, c, (0.085 * s, 0.11 * s, 0.09 * s))
    limb(src, [c + V((0, -0.08, -0.005)) * s, c + V((0, -0.17, -0.02)) * s, c + V((0, -0.215, -0.07)) * s], [0.05 * s, 0.03 * s, 0.012 * s])    # hooked beak
    for k in (-1, 1):
        dc.dome(f, Z["gold"], c + V((k * 0.074, -0.055, 0.02)) * s, (k, -0.4, 0), 0.02 * s, 0.014 * s, sides=8)
    for i, (x, zz, l) in enumerate(((0, 0.07, 0.34), (-0.035, 0.065, 0.28), (0.035, 0.065, 0.28), (-0.06, 0.05, 0.2), (0.06, 0.05, 0.2))):     # flame crest
        base = c + V((x, 0.03, zz)) * s
        blade(f, "flame" if i else "gold", base, base + V((x * 2.2, 0.16, l)) * s, 0.06 * s, (0, -1, 0.3), thick=0.012 * s, bend=(0, -0.04 * s, 0))

def feathers_neck(f, at, r, n, l, col):
    at = V(at)
    for i in range(n):
        a = TAU * i / n
        o = V((math.cos(a), math.sin(a) * 0.9, 0))
        blade(f, col, at + o * r, at + o * (r + l * 0.35) + V((0, 0, -l)), l * 0.6, o, thick=0.012, segs=3)

def wing(f, src, s):
    """One raised wing: three rows of feathers fanning from the arm; s = -1 left, +1 right."""
    arm = [V((s * 0.14, 0.04, 0.95)), V((s * 0.46, 0.06, 1.32)), V((s * 0.84, 0.03, 1.5)), V((s * 1.1, -0.02, 1.78))]
    limb(src, arm, [0.11, 0.075, 0.055, 0.03])
    def along(t):
        t *= 3
        i = min(2, int(t))
        return arm[i].lerp(arm[i + 1], t - i)
    for row, (n, col, w, y, l0, l1) in enumerate(((12, "statue", 0.15, 0.04, 0.5, 1.0), (11, "gold_dark", 0.135, 0.0, 0.34, 0.58), (10, "statue", 0.12, -0.04, 0.2, 0.32))):
        for i in range(n):
            t = i / (n - 1)
            ang = math.radians(-82 + 140 * t ** 1.25)                                       # down at the body, up at the tip
            l = l0 + (l1 - l0) * math.sin(t * math.pi * 0.62)
            b = along(0.06 + 0.94 * t) + V((0, y, 0))
            tip = b + V((s * math.cos(ang), 0.1 * t - 0.03, math.sin(ang))) * l
            blade(f, "gold" if row == 0 and i % 3 == 2 else col, b, tip, w, (0, -1, 0), thick=0.018, bend=(0, -0.03, -0.03 * t), segs=4)

def phoenix_rising(fire=True, lift=0.0, w=1.0, h=0.85, scale=1.15):
    """Phoenix rising out of flames, wings open wide."""
    src, f = dc.new_mesh(), dc.new_mesh()
    ell(src, (0, 0.02, 0.82), (0.2, 0.2, 0.33), Matrix.Rotation(0.18, 3, "X"))
    ell(src, (0, -0.09, 0.95), (0.16, 0.14, 0.19))                                          # breast
    limb(src, [(0, -0.06, 1.05), (0, 0.0, 1.25), (0, 0.0, 1.42), (0, -0.07, 1.54)], [0.13, 0.09, 0.07, 0.072])
    for s in (-1, 1):
        wf, ws = dc.new_mesh(), dc.new_mesh()
        wing(wf, ws, s)
        sh = V((s * 0.14, 0.04, 0.95))
        m = Matrix.Translation(sh) @ Matrix.Rotation(-s * lift, 4, "Y") @ Matrix.Translation(-sh)       # raise the wing at the shoulder
        dc.add(f, wf, m); dc.add(src, ws, m)
        limb(src, [(s * 0.1, 0, 0.62), (s * 0.12, -0.06, 0.42), (s * 0.11, -0.02, 0.18)], [0.1, 0.06, 0.035])
        for k in (-1, 0, 1): limb(src, [(s * 0.11, -0.02, 0.16), (s * 0.11 + k * 0.05, -0.13, 0.12), (s * 0.11 + k * 0.06, -0.16, 0.07)], [0.034, 0.024, 0.01])
    ell(src, (0, 0, 0.05), (0.3, 0.3, 0.1))                                                 # rock
    phoenix_head(src, f, (0, -0.1, 1.58), 1.1)
    carve(f, "statue", src, 0.015, 3600)
    feathers_neck(f, (0, -0.01, 1.2), 0.095, 10, 0.16, "gold_dark")
    feathers_neck(f, (0, -0.05, 1.08), 0.14, 12, 0.18, "statue")
    for i in range(7):                                                                      # tail sweeping down behind
        x = (i - 3) / 3
        blade(f, "gold" if i % 2 else "flame", (x * 0.1, 0.16, 0.62), (x * 0.5, 0.4, 0.06 + 0.1 * abs(x)), 0.15, (0, 1, 0.5), thick=0.02, bend=(0, 0.1, 0.06))
    for i in range(11 if fire else 0):                                                                     # fire it rises from
        a = TAU * i / 11
        o = V((math.cos(a), math.sin(a), 0))
        blade(f, "flame" if i % 2 else "gold", o * 0.3 + V((0, 0, 0.0)), o * 0.36 + V((0, 0, 0.3 + 0.12 * (i % 3))), 0.17, o, thick=0.04, bend=o * 0.07)
    bm = dc.new_mesh(); pedestal(bm, w, h)
    return on_pedestal(bm, f, h, scale)

def phoenix_small():
    """Small phoenix on a pillar, wings held high; good in pairs beside doors or stairs."""
    return phoenix_rising(fire=False, lift=0.55, w=0.6, h=1.1, scale=0.62)

# ---------------------------------------------------------------- lion
def lion():
    """Seated guardian lion with a sun on its chest; place two beside a door."""
    src, f = dc.new_mesh(), dc.new_mesh()
    ell(src, (0, 0.2, 0.36), (0.25, 0.32, 0.3)); ell(src, (0, 0.02, 0.58), (0.21, 0.24, 0.36), Matrix.Rotation(-0.35, 3, "X"))
    ell(src, (0, -0.14, 0.72), (0.2, 0.17, 0.24))                                           # chest
    for s in (-1, 1):
        ell(src, (s * 0.2, 0.2, 0.26), (0.12, 0.24, 0.24))                                  # haunch
        limb(src, [(s * 0.23, 0.06, 0.08), (s * 0.24, -0.13, 0.06)], [0.085, 0.075])
        limb(src, [(s * 0.13, -0.16, 0.66), (s * 0.14, -0.2, 0.3), (s * 0.14, -0.22, 0.08), (s * 0.14, -0.31, 0.06)], [0.1, 0.075, 0.07, 0.072])
        for k in (-1, 0, 1): ell(src, (s * 0.14 + k * 0.04, -0.365, 0.05), (0.024, 0.035, 0.035))
    ell(src, (0, -0.19, 1.07), (0.175, 0.18, 0.18))                                         # head
    ell(src, (0, -0.35, 1.02), (0.088, 0.1, 0.075)); ell(src, (0, -0.4, 0.955), (0.06, 0.055, 0.04))   # muzzle, jaw
    ell(src, (0, -0.435, 1.055), (0.042, 0.03, 0.028)); limb(src, [(0, -0.42, 1.06), (0, -0.33, 1.15)], [0.034, 0.044])   # nose
    for s in (-1, 1):
        ell(src, (s * 0.045, -0.4, 1.0), (0.05, 0.055, 0.04)); ell(src, (s * 0.075, -0.335, 1.15), (0.055, 0.035, 0.022))
        ell(src, (s * 0.15, -0.16, 1.24), (0.055, 0.032, 0.06))
    limb(src, [(0, 0.46, 0.12), (0.2, 0.5, 0.08), (0.36, 0.36, 0.07), (0.4, 0.1, 0.08)], [0.05, 0.04, 0.036, 0.03]); ell(src, (0.4, 0.04, 0.09), (0.05, 0.09, 0.055))
    ell(src, (0, -0.04, 1.0), (0.25, 0.2, 0.28))
    carve(f, "statue", src, 0.0135, 3800)
    for row, (n, r, y, l, col) in enumerate(((18, 0.15, -0.02, 0.3, "stone_rim"), (16, 0.15, -0.12, 0.2, "statue"), (14, 0.15, -0.2, 0.12, "stone_rim"))):     # mane
        for i in range(n):
            a = TAU * (i + 0.5 * (row % 2)) / n
            o = V((math.cos(a), 0, math.sin(a)))
            k = 1.35 if o.z < -0.2 else 1.0
            b = V((0, y, 1.05)) + o * r
            blade(f, col, b, b + o * l * k + V((0, 0.12, -0.05)), 0.13, (o.x, -0.8, o.z), thick=0.03, bend=o * 0.02 + V((0, -0.03, 0)), segs=3)
    for s in (-1, 1): dc.dome(f, Z["gold"], (s * 0.08, -0.352, 1.105), (s * 0.35, -1, 0.1), 0.024, 0.016, sides=8)
    dc.dome(f, Z["leather"], (0, -0.45, 1.062), (0, -1, 0.3), 0.034, 0.018, sides=6)
    sun(f, (0, -0.325, 0.66), 0.075, rays=12, depth=0.02)
    bm = dc.new_mesh(); pedestal(bm, 1.1, 0.75)
    return on_pedestal(bm, f, 0.75, 1.05)

# ---------------------------------------------------------------- build
dc.reset_scene()
pieces = [("Statue_SunGoddess", goddess_sun), ("Statue_SunGoddess_Flame", goddess_flame), ("Statue_Dancer", dancer),
          ("Statue_Phoenix_Rising", phoenix_rising), ("Statue_Phoenix_Small", phoenix_small), ("Statue_Lion", lion)]
objects = [dc.make_object(name, make(), ZONES, ATLAS) for name, make in pieces]
for o in objects: dc.shade(o, 50)
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=40.0)
# One row, straight from the front and a little above, close enough to judge the faces.
sc = bpy.context.scene
w = max((o.matrix_world @ V(c)).x for o in objects for c in o.bound_box) * 2
cam = sc.camera
cam.data.type = "ORTHO"; cam.data.ortho_scale = w + 0.6; cam.data.clip_end = 200
cam.location = (0, -20, 4.2)
cam.rotation_euler = (V((0, 0, 1.75)) - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x, sc.render.resolution_y = 2400, 1000
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
