# AI-assisted: Claude Code, 08.12.2026, palace decor batch 12 (fancy lanterns and candle holders) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch12.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Pivot at the bottom centre, wall piece with its back at y = 0. Candles are the pack's, added in Unity (DecorBatch12Builder).
import sys, os, math
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
from mathutils import Vector, Matrix
import decor_common as dc

ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = sys.argv[sys.argv.index("--") + 1:][:4]
dc.PALETTE.update({"brass": (dc.swatch("metal", 10), 0.03, 0.32), "gold": (dc.swatch("metal", 10), 0.25, 0.70), "iron": (dc.swatch("metal", 2), 0.15, 0.45), "stone": (dc.swatch("stone", 0), 0.16, 0.42)})
Z = {n: i + 1 for i, n in enumerate(dc.PALETTE)}
ZONES = {i: n for n, i in Z.items()}
GLOW = dc.GLASS_ZONE
ZONES[GLOW] = "glow"
TAU, V = 2 * math.pi, Vector
FACE = Matrix.Rotation(math.pi / 2, 3, "X")       # local +Z -> -Y

def L(bm, z, prof, at=(0, 0, 0), sides=28, rot=None): dc.lathe(bm, Z.get(z, GLOW), at, prof, sides=sides, matrix=rot)
def polar(a, r, h): return V((math.cos(a) * r, math.sin(a) * r, h))

def curve(pts, n=7):
    P = [V(p) for p in pts]
    P = [2 * P[0] - P[1]] + P + [2 * P[-1] - P[-2]]
    out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i - 1:i + 3]
        for k in range(n):
            t = k / n
            out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [P[-2]]

def tube(bm, z, pts, r, sides=10, end=None, smooth=True):
    """Bent metal rod through the points; 'end' = radius at the end."""
    path = curve(pts) if smooth else [V(p) for p in pts]
    pb, pz = dc.new_part()
    rings, ref = [], V((0.3, 0.2, 1)).normalized()
    for i, p in enumerate(path):
        d = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized()
        s = (ref - d * ref.dot(d)).normalized(); t = d.cross(s); ref = s
        rr = r + ((end or r) - r) * i / (len(path) - 1)
        rings.append([pb.verts.new(p + s * math.cos(TAU * k / sides) * rr + t * math.sin(TAU * k / sides) * rr) for k in range(sides)])
    for a, b in zip(rings[:-1], rings[1:]):
        for k in range(sides): pb.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
    pb.faces.new(rings[0]); pb.faces.new(rings[-1])
    dc._finish_part(bm, pb, pz, Z[z])

def spiral(bm, z, c, out, r, thick, turns=1.4, start=math.pi, flip=1):
    """Scroll in the upright plane of 'out', starting at angle 'start' and winding inward round c."""
    n = 22
    tube(bm, z, [V(c) + V(out) * math.cos(start + flip * TAU * turns * i / n) * r * (1 - 0.75 * i / n) + V((0, 0, 1)) * math.sin(start + flip * TAU * turns * i / n) * r * (1 - 0.75 * i / n) for i in range(n + 1)], thick, 8, thick * 0.6, smooth=False)

def loop(bm, z, at, r, thick, rot=None, n=20):
    rot = rot or Matrix.Identity(3)
    tube(bm, z, [V(at) + rot @ V((math.cos(TAU * i / n) * r, math.sin(TAU * i / n) * r, 0)) for i in range(n + 1)], thick, 6, smooth=False)

def chain(bm, a, b, link=0.06):
    a, b = V(a), V(b); n = max(1, round((b - a).length / link)); d = (b - a).normalized()
    side = d.cross(V((0.37, 0.71, 0.2))).normalized()
    for i in range(n):
        s = side if i % 2 else d.cross(side)
        c, h, w = a.lerp(b, (i + 0.5) / n), (b - a).length / n * 0.62, link * 0.24
        tube(bm, "brass", [c + d * math.cos(TAU * k / 10) * h + s * math.sin(TAU * k / 10) * w for k in range(11)], 0.006, 5, smooth=False)

def cup(bm, at, r=0.055):
    """Petal-edged candle cup; the candle stands at 'at' + 0.02 m."""
    x, y, h = at
    dc.flute(bm, Z["gold"], [(h - 0.05, 0.012, 0), (h - 0.03, r * 0.45, 0.03), (h - 0.005, r * 0.8, 0.06), (h + 0.02, r * 1.12, 0.1), (h + 0.024, r * 1.08, 0.1), (h + 0.015, r * 0.75, 0.0)], 8, sides=40, centre=(x, y, 0))

def lantern(bm, z0, R, H, n=8, dome=0.9):
    """Pierced lantern: glowing glass behind ribs, stars and a trellis, with an onion dome. Returns its top height."""
    z1 = z0 + H
    L(bm, "brass", [(z0 - 0.16 * R, R * 0.5), (z0 - 0.1 * R, R * 0.95), (z0, R * 1.1), (z0 + 0.07 * R, R * 1.1), (z0 + 0.1 * R, R)], sides=n * 5)
    L(bm, None, [(z0 + 0.05 * R, R * 0.72), (z0 + H * 0.5, R * 0.86), (z1 - 0.02, R * 0.72)], sides=n * 4)
    prof = lambda t: R * (0.86 + 0.16 * math.sin(math.pi * t))
    for i in range(n):
        a = TAU * i / n
        tube(bm, "gold", [polar(a, prof(t), z0 + H * t) for t in (0, 0.25, 0.5, 0.75, 1)], R * 0.055, 8)
        am = a + TAU / n / 2
        for sg in (-1, 1):                                  # pointed arch and crossing trellis in every window
            w = TAU / n / 2 * sg
            tube(bm, "brass", [polar(am - w, prof(0.55), z0 + H * 0.55), polar(am - w * 0.75, prof(0.74) * 0.985, z0 + H * 0.76), polar(am, prof(0.9) * 0.96, z0 + H * 0.93)], R * 0.028, 6)
            tube(bm, "brass", [polar(am - w, prof(0.05), z0 + H * 0.05), polar(am, prof(0.2) * 0.965, z0 + H * 0.2), polar(am + w, prof(0.36), z0 + H * 0.36)], R * 0.022, 6)
            tube(bm, "brass", [polar(am - w, prof(0.36), z0 + H * 0.36), polar(am, prof(0.2) * 0.965, z0 + H * 0.2), polar(am + w, prof(0.05), z0 + H * 0.05)], R * 0.022, 6)
        d = polar(am, 1, 0)
        c = polar(am, prof(0.56) * 0.95, z0 + H * 0.57); s = V((-d.y, d.x, 0))
        for k in range(8):                                  # star
            q = TAU * k / 8
            e = s * math.cos(q) + V((0, 0, 1)) * math.sin(q); g = s * -math.sin(q) + V((0, 0, 1)) * math.cos(q)
            pb, pz = dc.new_part(); rr = R * 0.17
            vs = [pb.verts.new(p) for p in (c + g * rr * 0.3, c + e * rr, c - g * rr * 0.3, c + d * R * 0.05)]
            for f in ((0, 1, 3), (1, 2, 3), (2, 0, 3), (2, 1, 0)): pb.faces.new([vs[x] for x in f])
            dc._finish_part(bm, pb, pz, Z["gold"])
    for h in (0.02, 0.98): L(bm, "gold", [(z0 + H * h - 0.04 * R, R * 0.9), (z0 + H * h - 0.03 * R, R * 1.0), (z0 + H * h + 0.03 * R, R * 1.0), (z0 + H * h + 0.04 * R, R * 0.9)], sides=n * 5)
    k = R * dome
    dc.flute(bm, Z["brass"], [(z1, R * 1.08, 0), (z1 + 0.07 * k, R * 1.1, 0), (z1 + 0.12 * k, R * 0.92, 0.02), (z1 + 0.4 * k, R * 1.02, 0.04), (z1 + 0.75 * k, R * 0.82, 0.05), (z1 + 1.1 * k, R * 0.42, 0.04), (z1 + 1.35 * k, R * 0.17, 0.0), (z1 + 1.5 * k, R * 0.1, 0)], n, sides=n * 6)
    for i in range(n * 2):                                  # crown of small leaves round the dome
        a = TAU * (i + 0.5) / (n * 2)
        p = polar(a, R * 1.06, z1 + 0.07 * k); o = polar(a, 1, 0)
        pb, pz = dc.new_part(); s = V((-o.y, o.x, 0)) * R * 0.12
        vs = [pb.verts.new(q) for q in (p - s, p + s, p + o * R * 0.06 + V((0, 0, R * 0.3)), p + o * R * 0.07 + V((0, 0, R * 0.1)))]
        for f in ((0, 1, 3), (1, 2, 3), (2, 0, 3), (0, 2, 1)): pb.faces.new([vs[x] for x in f])
        dc._finish_part(bm, pb, pz, Z["gold"])
    t = z1 + 1.45 * k
    L(bm, "gold", [(t, R * 0.1), (t + R * 0.08, R * 0.2), (t + R * 0.16, R * 0.1), (t + R * 0.26, R * 0.14), (t + R * 0.4, R * 0.03)], sides=14)
    return t + R * 0.4

def drop(bm, h, r):
    """Pointed pendant below a hanging piece."""
    L(bm, "gold", [(h - r * 1.6, r * 0.03), (h - r * 1.2, r * 0.25), (h - r * 0.9, r * 0.1), (h - r * 0.5, r * 0.45), (h, r * 0.6)], sides=18)

# ---------------------------------------------------------------- pieces
def lantern_hanging():
    bm = dc.new_mesh()
    t = lantern(bm, 0.2, 0.2, 0.34)
    drop(bm, 0.175, 0.16)
    loop(bm, "gold", (0, 0, t + 0.02), 0.035, 0.008, FACE)
    chain(bm, (0, 0, t + 0.05), (0, 0, t + 0.5))
    L(bm, "gold", [(t + 0.5, 0.02), (t + 0.52, 0.09), (t + 0.54, 0.09)], sides=20)
    for i in range(8):                                      # little hanging drops
        p = polar(TAU * (i + 0.5) / 8, 0.21, 0.18)
        chain(bm, p, p - V((0, 0, 0.07)), 0.035); dc.dome(bm, Z["gold"], p - V((0, 0, 0.07)), (0, 0, -1), 0.016, 0.035, sides=8)
    dc.finish(bm); dc.floor_to_zero(bm); return bm

def lantern_floor():
    """Tall floor lantern, 1.25 m, on lion feet; good beside thrones, doors and stairs."""
    bm = dc.new_mesh()
    L(bm, "brass", [(0.12, 0.2), (0.15, 0.34), (0.2, 0.34), (0.23, 0.27)], sides=40)
    for i in range(6):
        a = TAU * (i + 0.5) / 6
        tube(bm, "gold", [polar(a, 0.24, 0.17), polar(a, 0.34, 0.14), polar(a, 0.31, 0.06), polar(a, 0.36, 0.02)], 0.026, 10, 0.022)
        dc.dome(bm, Z["gold"], polar(a, 0.36, 0.0), (0, 0, 1), 0.038, 0.04, sides=12)
    lantern(bm, 0.27, 0.27, 0.5)
    dc.finish(bm); dc.floor_to_zero(bm); return bm

def lantern_stand():
    """Lantern hanging from a scrolled stand, 1.95 m."""
    bm = dc.new_mesh()
    for i in range(3):
        a = TAU * i / 3 + math.pi / 2
        tube(bm, "brass", [polar(a, 0.02, 0.3), polar(a, 0.14, 0.22), polar(a, 0.26, 0.06), polar(a, 0.34, 0.025)], 0.02, 10, 0.016)
        spiral(bm, "gold", polar(a, 0.35, 0.065), polar(a, 1, 0), 0.045, 0.012, start=-math.pi / 2)
    L(bm, "brass", [(0.24, 0.005), (0.3, 0.05), (0.36, 0.028), (0.9, 0.022), (0.93, 0.045), (0.97, 0.045), (1.0, 0.022), (1.6, 0.018)], sides=16)
    for h in (0.33, 0.95): L(bm, "gold", [(h - 0.03, 0.02), (h, 0.06), (h + 0.03, 0.02)], sides=18)
    tube(bm, "brass", [(0, 0, 1.55), (0, 0, 1.8), (0.12, 0, 1.95), (0.3, 0, 1.92), (0.36, 0, 1.8)], 0.018, 10, 0.012)
    spiral(bm, "gold", (0.3, 0, 1.79), (1, 0, 0), 0.06, 0.012, start=0, flip=-1)
    tube(bm, "gold", [(0, 0, 1.6), (0.1, 0, 1.64), (0.15, 0, 1.78), (0.14, 0, 1.955)], 0.011, 8)
    lb = dc.new_mesh()
    t = lantern(lb, 0.1, 0.13, 0.23)
    drop(lb, 0.08, 0.1); loop(lb, "gold", (0, 0, t + 0.015), 0.025, 0.006, FACE)
    dc.add(bm, lb, Matrix.Translation((0.3, 0, 1.69 - t)))
    dc.finish(bm); dc.floor_to_zero(bm); return bm

def arms(bm, n, r, h, lift, cr=0.055, off=0.0, thick=0.014):
    for i in range(n):
        a = TAU * i / n + off
        tube(bm, "brass", [polar(a, 0.02, h), polar(a, r * 0.45, h - 0.1 * r / 0.3), polar(a, r * 0.92, h - 0.02), polar(a, r, h + lift)], thick, 10, thick * 0.75)
        spiral(bm, "gold", polar(a, r * 0.5, h + 0.02), polar(a, 1, 0), r * 0.2, thick * 0.65, start=-math.pi / 2, flip=1)
        cup(bm, polar(a, r, h + lift + 0.03), cr)

def candelabra_standing():
    """1.6 m floor candelabra: six arms and a middle candle."""
    bm = dc.new_mesh()
    dc.flute(bm, Z["brass"], [(0, 0.24, 0.03), (0.03, 0.25, 0.03), (0.06, 0.2, 0.03), (0.1, 0.1, 0.02), (0.16, 0.05, 0)], 8, sides=48)
    for i in range(4): tube(bm, "gold", [polar(TAU * i / 4 + 0.4, 0.16, 0.08), polar(TAU * i / 4 + 0.4, 0.27, 0.07), polar(TAU * i / 4 + 0.4, 0.28, 0.0)], 0.024, 10)
    dc.flute(bm, Z["brass"], [(0.14, 0.045, 0), (0.2, 0.06, 0.05), (0.5, 0.03, 0.08), (0.9, 0.026, 0.08), (1.18, 0.04, 0.03), (1.36, 0.028, 0)], 8, sides=40)
    for h, r in ((0.2, 0.075), (0.62, 0.055), (1.2, 0.08)): L(bm, "gold", [(h - 0.035, 0.03), (h - 0.01, r), (h + 0.01, r), (h + 0.035, 0.03)], sides=22)
    arms(bm, 6, 0.34, 1.2, 0.08)
    cup(bm, (0, 0, 1.41), 0.065)
    dc.finish(bm); return bm

def candelabra_table():
    """Small three-armed candle holder, 0.4 m."""
    bm = dc.new_mesh()
    dc.flute(bm, Z["brass"], [(0, 0.1, 0.03), (0.015, 0.105, 0.03), (0.03, 0.085, 0.03), (0.05, 0.035, 0), (0.07, 0.02, 0)], 8, sides=40)
    dc.flute(bm, Z["brass"], [(0.06, 0.02, 0), (0.1, 0.03, 0.05), (0.2, 0.014, 0.05), (0.27, 0.016, 0)], 6, sides=30)
    for h in (0.1, 0.2): L(bm, "gold", [(h - 0.015, 0.014), (h, 0.034), (h + 0.015, 0.014)], sides=18)
    arms(bm, 2, 0.14, 0.2, 0.04, 0.036, thick=0.009)
    cup(bm, (0, 0, 0.31), 0.04)
    dc.finish(bm); return bm

def sconce_sun():
    """Wall candle holder: a sun plate with two arms; back at y = 0, hang it at about 1.6 m."""
    bm = dc.new_mesh(); c = V((0, -0.02, 0.3))
    L(bm, "brass", [(0, 0.15), (0.015, 0.16), (0.03, 0.14), (0.03, 0.12)], at=(0, 0, 0.3), sides=40, rot=FACE)
    dc.dome(bm, Z["gold"], c + V((0, -0.005, 0)), (0, -1, 0), 0.1, 0.06, sides=28)
    for i in range(16):
        a = TAU * i / 16
        d, s, l = V((math.cos(a), 0, math.sin(a))), V((-math.sin(a), 0, math.cos(a))), 0.3 if i % 2 == 0 else 0.22
        pb, pz = dc.new_part()
        vs = [pb.verts.new(p) for p in (c + d * 0.13 + s * 0.032, c + d * 0.17 + s * 0.02, c + d * l, c + d * 0.13 - s * 0.032, c + d * 0.16 + V((0, -0.025, 0)), c + d * 0.16 + V((0, 0.018, 0)))]
        for t in (4, 5):
            for q in ((0, 2), (2, 3), (3, 0)): pb.faces.new((vs[q[0]], vs[q[1]], vs[t]))
        pb.verts.remove(vs[1])
        dc._finish_part(bm, pb, pz, Z["gold"])
    for s in (-1, 1):
        tube(bm, "brass", [(s * 0.03, -0.05, 0.22), (s * 0.08, -0.14, 0.12), (s * 0.15, -0.17, 0.13), (s * 0.16, -0.17, 0.2)], 0.012, 10)
        spiral(bm, "gold", (s * 0.075, -0.1, 0.2), (s * 0.7, -0.7, 0), 0.04, 0.008, start=-math.pi / 2)
        cup(bm, (s * 0.16, -0.17, 0.23), 0.045)
    tube(bm, "gold", [(0, -0.05, 0.22), (0, -0.08, 0.08), (0, -0.05, 0.0)], 0.012, 8, 0.005)
    dc.finish(bm); dc.floor_to_zero(bm); return bm

def chandelier():
    """Hanging ring of twelve candles, 1.5 m across, with a pierced lantern in the middle; for the big halls."""
    bm = dc.new_mesh()
    H, R = 0.45, 0.68
    n = 72
    for z, r0, r1, h0, h1 in (("brass", R - 0.02, R + 0.02, H - 0.05, H + 0.05), ("gold", R - 0.028, R + 0.032, H + 0.045, H + 0.065), ("gold", R - 0.028, R + 0.032, H - 0.065, H - 0.045)):
        pb, pz = dc.new_part()
        rows = [[pb.verts.new(polar(TAU * i / n, r, h)) for r, h in ((r0, h0), (r1, h0), (r1, h1), (r0, h1))] for i in range(n)]
        for i in range(n):
            for k in range(4): pb.faces.new((rows[i][k], rows[i][(k + 1) % 4], rows[(i + 1) % n][(k + 1) % 4], rows[(i + 1) % n][k]))
        dc._finish_part(bm, pb, pz, Z[z])
    for i in range(12):
        a = TAU * (i + 0.5) / 12
        m = Matrix.Rotation(a + math.pi / 2, 4, "Z")
        dc.prism(bm, Z["gold"], [(-0.05, H), (0, H - 0.045), (0.05, H), (0, H + 0.045)], -R - 0.032, -R - 0.01, matrix=m)
        tube(bm, "brass", [polar(a, R, H - 0.03), polar(a, R + 0.07, H - 0.06), polar(a, R + 0.1, H + 0.04)], 0.013, 8)
        cup(bm, polar(a, R + 0.1, H + 0.08), 0.052)
        dc.dome(bm, Z["gold"], polar(a + TAU / 24, R, H - 0.06), (0, 0, -1), 0.022, 0.07, sides=10)
    lb = dc.new_mesh(); t = lantern(lb, 0.16, 0.17, 0.3); drop(lb, 0.14, 0.14); dc.add(bm, lb)
    top = H + 0.95
    for i in range(6): chain(bm, polar(TAU * i / 6, R, H + 0.05), (0, 0, top), 0.08)
    for i in range(6): tube(bm, "brass", [polar(TAU * i / 6, R - 0.01, H), polar(TAU * i / 6, R * 0.6, H - 0.1), polar(TAU * i / 6, 0.17, 0.2)], 0.012, 8)
    chain(bm, (0, 0, t), (0, 0, top), 0.07)
    L(bm, "gold", [(top - 0.06, 0.02), (top - 0.02, 0.09), (top + 0.02, 0.09), (top + 0.08, 0.02)], sides=24)
    chain(bm, (0, 0, top + 0.08), (0, 0, top + 0.5), 0.08)
    L(bm, "gold", [(top + 0.5, 0.03), (top + 0.53, 0.14), (top + 0.56, 0.14)], sides=24)
    dc.finish(bm); dc.floor_to_zero(bm); return bm

dc.reset_scene()
glow = dc.extra_material("M_Decor_LanternGlow", (1.0, 0.62, 0.25, 1), emission=1.5)
pieces = [("Lantern_Ornate_Floor", lantern_floor, 1), ("Lantern_Ornate_Stand", lantern_stand, 1), ("Lantern_Ornate_Hanging", lantern_hanging, 1), ("Candelabra_Standing", candelabra_standing, 0),
          ("Candelabra_Table", candelabra_table, 0), ("Sconce_Sun", sconce_sun, 0), ("Chandelier_Ring", chandelier, 1)]
objects = [dc.make_object(name, make(), ZONES, ATLAS, extra=glow if lit else None) for name, make, lit in pieces]
for o in objects: dc.shade(o, 45)
for o in objects:                                           # numbers the Unity builder needs
    print("BOX", o.name, [tuple(round(c, 3) for c in o.bound_box[i]) for i in (0, 6)])
dc.export_fbx(objects, OUT_FBX)
dc.preview(objects, OUT_RENDER, OUT_BLEND, row_width=40.0)
sc = bpy.context.scene
cam = sc.camera; cam.data.type = "ORTHO"; cam.data.ortho_scale = 6.2; cam.location = (0, -20, 3.5)
cam.rotation_euler = (V((0, 0, 0.9)) - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.resolution_x, sc.render.resolution_y = 2200, 900
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
