# AI-assisted: Claude Code, 22.11.2026, Sahra and Zafir in their portrait look (Merve's 2D portraits: "can you make characters similar to these visually?"), toon low-poly, on the Quaternius Universal rig. Reviewed by: pending.
#   blender -b --factory-startup --python make_portrait_outfits.py -- <quaternius base dir> <out dir> <render dir>
# Same method as make_outfits.py (whose helpers it uses): clothes are made from the body itself (so they carry its skin
# weights), loose parts (hair locks, veil, skirt, jewellery) get bone weights by height/side, the skin under the clothes
# is removed. Long parts (hair, veil, robe skirt) stay close to the body so they follow it without cloth simulation.
#  Sahra: long wavy dark-brown hair, sheer red-orange dupatta with a gold border, gold matha patti with a red drop,
#         red drop earrings, gold choker with a red pendant, deep red gown (fitted top, flared knee-length skirt over
#         loose trousers) with gold borders, orange-gold patterned shawl over the shoulders, bangles, soft slippers.
#  Zafir: long messy wavy plum hair, gold laurel ornament, long gold tassel earrings, near-black burgundy kaftan with
#         a high stiff collar and gold embroidery on shoulders, cuffs and hem, dark shirt, layered gold chains, rings,
#         a gold bracer, loose dark trousers, soft boots, sash with a knife sheath (hilt is its own mesh: Ch2 hides it).
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, Matrix

sys.path.insert(0, os.path.dirname(os.path.abspath(sys.argv[sys.argv.index("--python") + 1])))
import make_outfits as mo
from make_outfits import garment, remainder, rigged, ring, disc, prism, cone, smooth, Body, load, export_and_render

args = sys.argv[sys.argv.index("--") + 1:]
BASE_DIR, OUT_DIR, RENDER_DIR = args[:3]
TEX_DIR = os.path.normpath(os.path.join(OUT_DIR, "..", "..", "Textures", "Characters"))

mo.COLOURS.update({
    "M_Sahra_LongHair": (0.16, 0.09, 0.06, 1), "M_Gown_Red": (0.42, 0.06, 0.05, 1), "M_Gown_Rust": (0.3, 0.07, 0.05, 1),
    "M_Shawl_Pattern": (0.9, 0.48, 0.12, 1), "M_Dupatta": (0.9, 0.33, 0.16, 1), "M_Jewel_Gold": (0.86, 0.64, 0.24, 1),
    "M_Jewel_Red": (0.7, 0.04, 0.05, 1), "M_Zafir_LongHair": (0.22, 0.08, 0.19, 1), "M_Kaftan": (0.16, 0.03, 0.06, 1),
    "M_Kaftan_Embroidery": (0.6, 0.42, 0.15, 1), "M_Kaftan_Shirt": (0.1, 0.06, 0.08, 1), "M_Kaftan_Trousers": (0.09, 0.06, 0.08, 1),
    "M_Dancer_Leather": (0.32, 0.2, 0.12, 1), "M_Dancer_Gold": (0.85, 0.62, 0.22, 1),
})
mat = mo.mat
random.seed(7)

# ---------------------------------------------------------------- pattern textures (tiling, for Unity's materials)
def write_texture(name, size, pixel):
    os.makedirs(TEX_DIR, exist_ok=True)
    img = bpy.data.images.new(name, size, size)
    px = []
    for y in range(size):
        for x in range(size):
            px.extend(pixel(x / size, y / size))
    img.pixels = px
    img.filepath_raw = os.path.join(TEX_DIR, name + ".png")
    img.file_format = "PNG"
    img.save()

def shawl_pixel(u, v):
    # orange ground, gold diamonds with a red centre, thin gold stripes: a simple woven pattern
    du, dv = abs((u * 4) % 1 - 0.5), abs((v * 4) % 1 - 0.5)
    d = du + dv
    if d < 0.12: return (0.62, 0.06, 0.05, 1)
    if d < 0.3: return (0.93, 0.7, 0.25, 1)
    if abs((v * 8) % 1 - 0.5) > 0.46: return (0.9, 0.66, 0.24, 1)
    return (0.88, 0.42, 0.1, 1)

def embroidery_pixel(u, v):
    # gold baroque swirls on near-black burgundy: two mirrored spirals per tile and a border line
    cu, cv = (u * 2) % 1 - 0.5, (v * 2) % 1 - 0.5
    r = math.hypot(cu, cv)
    a = math.atan2(cv, cu)
    spiral = abs(((a / (2 * math.pi) + r * 3.2) % 1) - 0.5) < 0.09 and r < 0.42
    border = abs(v % 0.5 - 0.25) > 0.235
    if spiral or border: return (0.85, 0.62, 0.22, 1)
    return (0.16, 0.03, 0.06, 1)

# ---------------------------------------------------------------- body surface helpers
class Surface:
    """Where the body's back/front surface is, for parts that hang just off it (hair, veil, chains)."""
    def __init__(self, B):
        self.B = B
        self.pts = B.pos

    def near(self, x, z, rx=0.03, rz=0.02):
        return [p for p in self.pts if abs(p.x - x) < rx and abs(p.z - z) < rz]

    def back_y(self, x, z):
        pts = self.near(x, z) or self.near(x, z, 0.08, 0.05)
        return min(p.y for p in pts) if pts else -0.12

    def front_y(self, x, z):
        pts = self.near(x, z, 0.02, 0.012) or self.near(x, z, 0.05, 0.03)
        return max(p.y for p in pts) if pts else 0.1

    def radius(self, centre, z, angle, dz=0.02):
        """Largest horizontal distance of the body from centre in the direction 'angle' (degrees, 0 = +Y front)."""
        a = math.radians(angle)
        d = Vector((math.sin(a), math.cos(a), 0))
        best = 0.0
        for p in self.pts:
            if abs(p.z - z) > dz: continue
            v = Vector((p.x - centre.x, p.y - centre.y, 0))
            if v.length < 1e-4: continue
            if v.normalized().dot(d) > 0.97:
                best = max(best, v.length)
        return best

def head_frame(B):
    head = [p for i, p in enumerate(B.pos) if B.bone(i, "Head") > 0.6]
    lo = Vector((min(p.x for p in head), min(p.y for p in head), min(p.z for p in head)))
    hi = Vector((max(p.x for p in head), max(p.y for p in head), max(p.z for p in head)))
    top = hi.z
    centre = Vector((0.0, (lo.y + hi.y) / 2, top - 0.11))
    radii = Vector((hi.x - 0.0 + 0.005, (hi.y - lo.y) / 2, 0.11))
    return centre, radii, top

def on_head(c, R, azimuth, elevation, extra):
    """Point on the head ellipsoid; azimuth 0 = straight back (-Y), positive toward the character's left (+X... see below)."""
    a, e = math.radians(azimuth), math.radians(elevation)
    d = Vector((math.sin(a) * math.cos(e) * R.x, -math.cos(a) * math.cos(e) * R.y, math.sin(e) * R.z))
    n = Vector((d.x / R.x ** 2, d.y / R.y ** 2, d.z / R.z ** 2)).normalized()
    return c + d + n * extra

def tube(bm, pts, width, thick, outward, sides=6, uv=None):
    """A flat-ish strand through pts; width/thick are functions of t (0..1); outward(p) gives the 'away from body' direction."""
    rings = []
    n_pts = len(pts)
    for i, p in enumerate(pts):
        t = i / (n_pts - 1)
        tan = (pts[min(i + 1, n_pts - 1)] - pts[max(i - 1, 0)]).normalized()
        out = outward(p)
        out = (out - tan * out.dot(tan)).normalized()
        side = tan.cross(out).normalized()
        rings.append([bm.verts.new(p + side * math.cos(a) * width(t) + out * math.sin(a) * thick(t))
                      for a in (2 * math.pi * k / sides for k in range(sides))])
    for i in range(n_pts - 1):
        for k in range(sides):
            a, b = rings[i], rings[i + 1]
            bm.faces.new((a[k], a[(k + 1) % sides], b[(k + 1) % sides], b[k]))
    tip = bm.verts.new(pts[-1] + (pts[-1] - pts[-2]).normalized() * 0.01)
    for k in range(sides):
        bm.faces.new((rings[-1][k], rings[-1][(k + 1) % sides], tip))
    top = bm.verts.new(pts[0] - (pts[1] - pts[0]).normalized() * 0.005)
    for k in range(sides):
        bm.faces.new((rings[0][(k + 1) % sides], rings[0][k], top))

def hair_weights(neck_top, shoulder):
    def w(p):
        if p.z >= neck_top: return {"Head": 1.0}
        if p.z >= shoulder:
            t = (neck_top - p.z) / (neck_top - shoulder)
            return {"Head": 1 - t, "neck_01": t * 0.5, "spine_03": t * 0.5}
        t = min(1.0, (shoulder - p.z) / 0.25)
        return {"spine_03": 1 - 0.4 * t, "spine_02": 0.4 * t}
    return w

def long_hair(B, S, arm, name, material, length_z, strands, messy, neck_top, shoulder):
    """Scalp cover (from the head's own faces) + wavy locks hanging down the back, kept just off the body."""
    c, R, top = head_frame(B)
    def scalp_pred(i):
        if B.bone(i, "Head") < 0.5: return False
        d = B.pos[i] - c
        if d.y > 0.035: return d.z > 0.07               # forehead: hairline high
        if d.y > -0.02: return d.z > 0.02               # temples / above the ears
        return d.z > -0.085                             # back of the head, down to the nape
    cap, covered = garment(arm, B.ob, B, name + "_HairCap", scalp_pred,
                           lambda i: 0.012 + 0.012 * smooth((B.pos[i].z - c.z) / 0.1), material, smooth_steps=4)
    def build(bm):
        for k in range(strands):
            az = -118 + 236 * k / (strands - 1) + random.uniform(-4, 4)
            el = (42 if k % 2 else 22) + random.uniform(-5, 5)
            end_z = length_z + random.uniform(-0.04, 0.05) * (2 if messy else 1)
            if abs(az) > 95: end_z = max(end_z, shoulder - 0.02)       # side locks stop at the shoulder
            phase = random.uniform(0, 6.3)
            pts, z = [], None
            root = on_head(c, R, az, el, 0.016)
            pts.append(root)
            # down the head: same azimuth, elevation dropping; below the widest point hang straight down
            for e in range(int(el) - 8, -20, -10):
                p = on_head(c, R, az, max(e, 0), 0.03 + 0.01 * (el - e) / 60)
                if e < 0: p = on_head(c, R, az, 0, 0.035); p.z = c.z + math.sin(math.radians(e)) * R.z
                pts.append(p)
            z = pts[-1].z - 0.04
            limit = 48 + 10 * random.random()
            while z > end_z:
                a = max(-limit, min(limit, az)) if z < shoulder + 0.05 else az * (0.8 if abs(az) > 60 else 1)
                width_here = 0.1 + 0.05 * smooth((neck_top - z) / 0.12)
                x = math.sin(math.radians(a)) * width_here
                wave = math.sin(z * (22 if not messy else 26) + phase) * (0.012 if not messy else 0.018)
                x += wave
                y = min(S.back_y(x, z) - 0.03, c.y - R.y * 0.9 if z > neck_top - 0.05 else 0) + 0.006 * math.cos(z * 20 + phase)
                if abs(a) > 70 and z > shoulder: y = c.y - math.cos(math.radians(a)) * (R.y + 0.03)
                pts.append(Vector((x, y, z)))
                z -= 0.035
            if len(pts) < 3: continue
            w0 = 0.032 if not messy else 0.03
            tube(bm, pts, lambda t: w0 * (1 - 0.6 * t) + 0.006, lambda t: 0.011 * (1 - 0.5 * t) + 0.004,
                 lambda p: Vector((p.x - c.x, p.y - c.y, 0)).normalized() if p.z < c.z else (p - c).normalized())
    rigged(arm, name + "_HairLocks", build, hair_weights(neck_top, shoulder), material)
    return covered, c, R, top

def skirt(arm, S, name, material, centre_y, z_top, z_hem, flare, gaps=(), hem_material=None, hem_rows=0, side_weights=True):
    """Procedural flared skirt around the hips/legs: rows of points at the body's outer envelope plus 'flare'.
    gaps: (azimuth_deg, half_width_deg, below_z) openings (coat front, side slits). Weighted pelvis -> thighs going down."""
    angles = list(range(0, 360, 12))
    rows = []
    n_rows = 10
    prev = None
    for r in range(n_rows + 1):
        t = r / n_rows
        z = z_top + (z_hem - z_top) * t
        row = []
        for k, a in enumerate(angles):
            rad = max(S.radius(Vector((0, centre_y, 0)), max(z, 0.62), a, 0.03), 0.12)
            rad = rad + 0.025 + flare * smooth(t * 1.2)
            if prev: rad = max(rad, prev[k])
            row.append(rad)
        prev = row
        rows.append((z, row))
    def build(bm, hem):
        uvl = bm.loops.layers.uv.new("UV")
        verts = [[bm.verts.new(Vector((math.sin(math.radians(a)) * rad, centre_y + math.cos(math.radians(a)) * rad, z)))
                  for a, rad in zip(angles, row)] for z, row in rows]
        n = len(angles)
        for r in range(n_rows):
            in_hem = r >= n_rows - hem_rows
            if hem_material and in_hem != hem: continue
            if not hem_material and hem: continue
            for k in range(n):
                a_mid = (angles[k] + 6) % 360
                z_mid = (rows[r][0] + rows[r + 1][0]) / 2
                if any(min(abs(a_mid - g), 360 - abs(a_mid - g)) < hw and z_mid < below for g, hw, below in gaps): continue
                f = bm.faces.new((verts[r][k], verts[r][(k + 1) % n], verts[r + 1][(k + 1) % n], verts[r + 1][k]))
                for loop, (kk, rr) in zip(f.loops, ((k, r), (k + 1, r), (k + 1, r + 1), (k, r + 1))):
                    loop[uvl].uv = (kk / n * 8, 1 - rr / n_rows * 2)
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    def weights(p):
        t = max(0.0, min(1.0, (z_top - p.z) / (z_top - z_hem)))
        leg = smooth(t * 1.3) * 0.85
        if not side_weights: return {"pelvis": 1.0}
        side = max(-1.0, min(1.0, p.x / 0.09))   # +X = the character's right in this rig? decided by the thigh bones below
        l, r = 0.5 * (1 - side), 0.5 * (1 + side)
        return {"pelvis": 1 - leg, "thigh_l" if THIGH_L_X > 0 else "thigh_r": leg * r, "thigh_r" if THIGH_L_X > 0 else "thigh_l": leg * l}
    rigged(arm, name, lambda bm: build(bm, False), weights, material)
    if hem_material:
        rigged(arm, name + "Hem", lambda bm: build(bm, True), weights, hem_material)

def region_edge(body_ob, B, pred, width=1):
    """face_pred for the faces of a region that touch its outside (to make borders/trims along its edges)."""
    inside = {p.index for p in body_ob.data.polygons if all(pred(i) for i in p.vertices)}
    outside_verts = set()
    for p in body_ob.data.polygons:
        if p.index not in inside: outside_verts.update(p.vertices)
    edge = {p.index for p in body_ob.data.polygons if p.index in inside and any(v in outside_verts for v in p.vertices)}
    for _ in range(width - 1):
        verts = set(v for p in body_ob.data.polygons if p.index in edge for v in p.vertices)
        edge |= {p.index for p in body_ob.data.polygons if p.index in inside and any(v in verts for v in p.vertices)}
    return lambda poly: poly.index in edge

def lobe(B, c, side):
    """Ear lobe: the head vertex furthest to that side around ear height."""
    cand = [p for i, p in enumerate(B.pos) if B.bone(i, "Head") > 0.5 and c.z - 0.07 < p.z < c.z + 0.01 and abs(p.y - c.y) < 0.04 and p.x * side > 0]
    far = max(cand, key=lambda p: abs(p.x))
    low = [p for p in cand if abs(p.x) > abs(far.x) - 0.012]
    return min(low, key=lambda p: p.z)

THIGH_L_X = 0.0

# ---------------------------------------------------------------- Sahra
def build_sahra(B, arm, body):
    S = Surface(B)
    covered = set()
    LEGS = ("pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r")
    TORSO = ("spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "pelvis")
    ARMS = ("upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r")

    hair_cov, c, R, top = long_hair(B, S, arm, "Sahra", "M_Sahra_LongHair", length_z=1.08, strands=21, messy=False,
                                    neck_top=1.55, shoulder=1.44)
    covered |= hair_cov

    # Gown top: fitted, modest neckline, sleeves to just below the elbow.
    def gown_pred(i):
        p = B.pos[i]
        if B.bone(i, "neck_01", "Head", "hand_l", "hand_r") > 0.3: return False
        if abs(p.x) > 0.5: return False
        neckline = 1.43 if p.y > 0.0 and abs(p.x) < 0.1 else 1.53
        return 0.875 < p.z < neckline and B.bone(i, *TORSO, *ARMS) > 0.6
    _, k = garment(arm, body, B, "Sahra_Gown", gown_pred, lambda i: 0.01, "M_Gown_Red", smooth_steps=3)
    covered |= k
    garment(arm, body, B, "Sahra_GownBorder", gown_pred, lambda i: 0.015, "M_Jewel_Gold",
            face_pred=lambda poly, e=region_edge(body, B, gown_pred): e(poly) and all(B.pos[i].z > 1.1 for i in poly.vertices))
    # Shawl over the shoulders (patterned), above the gown.
    def shawl_pred(i):
        p = B.pos[i]
        return 1.3 < p.z < 1.53 and abs(p.x) < 0.34 and B.bone(i, "neck_01", "Head") < 0.25 and B.bone(i, *TORSO, *ARMS) > 0.6 \
            and not (p.y > 0.0 and abs(p.x) < 0.1 and p.z > 1.36)
    garment(arm, body, B, "Sahra_Shawl", shawl_pred, lambda i: 0.028, "M_Shawl_Pattern", smooth_steps=3)
    garment(arm, body, B, "Sahra_ShawlBorder", shawl_pred, lambda i: 0.032, "M_Jewel_Gold", face_pred=region_edge(body, B, shawl_pred))
    # Waist band, skirt over loose trousers.
    band = lambda i: 0.89 < B.pos[i].z < 0.995 and B.bone(i, *TORSO, *LEGS) > 0.6
    _, k = garment(arm, body, B, "Sahra_WaistBand", band, lambda i: 0.03, "M_Jewel_Gold")
    covered |= k
    skirt(arm, S, "Sahra_Skirt", "M_Gown_Red", centre_y=-0.02, z_top=1.0, z_hem=0.42, flare=0.1,
          gaps=((90, 7, 0.62), (270, 7, 0.62)), hem_material="M_Jewel_Gold", hem_rows=1)
    def trousers_pred(i):
        return 0.085 < B.pos[i].z < 0.93 and B.bone(i, *LEGS) > 0.5
    def trousers_shape(i):
        p = B.pos[i]
        if not B.main[i].startswith(("thigh", "calf")): return B.nrm[i] * 0.008
        radial = p - B.axis[i]; radial.z = 0.0
        r = radial.length
        if r < 1e-4: return B.nrm[i] * 0.008
        d = radial / r
        billow = smooth((0.75 - p.z) / 0.3) * smooth((p.z - 0.12) / 0.15)
        inner = d.x * (1 if B.axis[i].x > 0 else -1) < -0.3
        return d * (0.008 + billow * max(0.0, (0.07 if inner else 0.088) - r))
    _, k = garment(arm, body, B, "Sahra_Trousers", trousers_pred, None, "M_Gown_Rust", smooth_steps=2, shape=trousers_shape)
    covered |= k
    slip = lambda i: B.pos[i].z < 0.11 and B.bone(i, "foot_l", "foot_r", "ball_l", "ball_r", "calf_l", "calf_r") > 0.5
    _, k = garment(arm, body, B, "Sahra_Slippers", slip, lambda i: 0.01, "M_Jewel_Gold", smooth_steps=12)
    covered |= k
    remainder(body, covered, "Sahra_Skin")

    # Dupatta: sheer, from the crown over the back of the head and down the back, with two ends over the shoulders.
    def dupatta(bm, border):
        rows = []
        for r in range(12):
            t = r / 11
            if t < 0.35:   # over the head, behind the hairline
                el = 60 - t / 0.35 * 75
                row = [on_head(c, R, az, el, 0.055) for az in range(-100, 101, 20)]
            else:
                z = 1.5 - (t - 0.35) / 0.65 * 0.42
                half = 0.13 + 0.07 * smooth((1.5 - z) / 0.1)
                row = []
                for k in range(11):
                    x = -half + 2 * half * k / 10
                    row.append(Vector((x, min(S.back_y(x, z), c.y - R.y) - 0.075 - 0.01 * math.sin(k), z)))
            rows.append(row)
        if border:
            # gold edge: the bottom row and both sides, a thin strip just outside the veil
            for edge in ([row[0] for row in rows], [row[-1] for row in rows], rows[-1]):
                prism_chain(bm, edge, 0.005)
        else:
            mo.panel(bm, rows)
        for s in (-1, 1):   # ends over the shoulders, down the front
            pts = []
            for k in range(8):
                t = k / 7
                z = 1.5 - t * 0.36
                x = s * (0.13 - 0.02 * t)
                y = (S.front_y(x, z) + 0.05) if t > 0.15 else (-0.02 + t * 0.4)
                pts.append(Vector((x, y, z if t > 0.15 else 1.52 - t * 0.2)))
            if border:
                prism_chain(bm, [p + Vector((s * 0.035, 0.004, 0)) for p in pts], 0.004)
                prism_chain(bm, [p + Vector((-s * 0.035, 0.004, 0)) for p in pts], 0.004)
            else:
                mo.panel(bm, [[p + Vector((-0.035, 0, 0)), p, p + Vector((0.035, 0, 0))] for p in pts])
    def dupatta_w(p):
        if p.z > 1.55 and p.y < 0.05 and abs(p.x) < 0.2 and p.z > 1.56: return {"Head": 1.0}
        if p.z > 1.48: return {"Head": 0.4, "neck_01": 0.3, "spine_03": 0.3}
        if p.y > 0.0: return {"spine_03": 0.7, ("clavicle_l" if p.x * THIGH_L_X > 0 else "clavicle_r"): 0.3}
        return {"spine_03": 0.8, "spine_02": 0.2}
    rigged(arm, "Sahra_Dupatta", lambda bm: dupatta(bm, False), dupatta_w, "M_Dupatta")
    rigged(arm, "Sahra_DupattaBorder", lambda bm: dupatta(bm, True), dupatta_w, "M_Jewel_Gold")

    # Jewellery: matha patti, earrings, choker with pendant, bangles.
    def matha(bm):
        pts = [on_head(c, R, 180, el, 0.026) for el in range(70, 22, -8)]
        prism_chain(bm, pts, 0.0028)
        drop_at = Vector((0, S.front_y(0, c.z + 0.045) + 0.006, c.z + 0.045))
        prism_chain(bm, [pts[-1], drop_at + Vector((0, 0, 0.012))], 0.0022)
        disc(bm, drop_at + Vector((0, 0, 0.008)), (0, 1, 0), 0.007, sides=8, thick=0.003)
    rigged(arm, "Sahra_MathaPatti", matha, lambda p: {"Head": 1.0}, "M_Jewel_Gold")
    def red_drops(bm):
        drop_at = Vector((0, S.front_y(0, c.z + 0.045) + 0.009, c.z + 0.035))
        cone(bm, drop_at, 0.016, 0.006, sides=6)
        for s in (-1, 1):
            lb = lobe(B, c, s)
            cone(bm, lb + Vector((s * 0.004, 0, -0.022)), 0.022, 0.007, sides=6)
        cone(bm, Vector((0, S.front_y(0, 1.45) + 0.02, 1.445)), 0.024, 0.01, sides=6)
    rigged(arm, "Sahra_RedGems", red_drops, lambda p: {"Head": 1.0} if p.z > 1.53 else {"spine_03": 1.0}, "M_Jewel_Red")
    def gold_bits(bm):
        for s in (-1, 1):
            lb = lobe(B, c, s)
            ring(bm, lb + Vector((s * 0.004, 0, -0.008)), (1, 0, 0), 0.007, 0.0025, sides=8, segs=4)
        disc(bm, Vector((0, S.front_y(0, 1.455) + 0.014, 1.455)), (0, 1, 0), 0.014, sides=8, thick=0.004)
        for s in (-1, 1):
            ring(bm, (s * 0.6, -0.055, 1.418), (1, 0, 0), 0.036, 0.007)
            ring(bm, (s * 0.575, -0.055, 1.418), (1, 0, 0), 0.034, 0.005)
    def gold_w(p):
        if p.z > 1.53 and abs(p.x) < 0.2: return {"Head": 1.0}
        if abs(p.x) > 0.4: return {("lowerarm_l" if p.x * THIGH_L_X > 0 else "lowerarm_r"): 1.0}
        return {"spine_03": 1.0}
    rigged(arm, "Sahra_GoldJewellery", gold_bits, gold_w, "M_Jewel_Gold")
    choker = lambda i: 1.462 < B.pos[i].z < 1.5 and B.bone(i, "neck_01", "spine_03", "Head") > 0.6
    garment(arm, body, B, "Sahra_Choker", choker, lambda i: 0.008, "M_Jewel_Gold")

def prism_chain(bm, pts, r):
    for a, b in zip(pts, pts[1:]):
        if (b - a).length > 1e-4:
            prism(bm, a, b, r, sides=5)

# ---------------------------------------------------------------- Zafir
def build_zafir(B, arm, body):
    S = Surface(B)
    covered = set()
    LEGS = ("pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r")
    TORSO = ("spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "pelvis")
    ARMS = ("upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r")

    hair_cov, c, R, top = long_hair(B, S, arm, "Zafir", "M_Zafir_LongHair", length_z=1.27, strands=19, messy=True,
                                    neck_top=1.6, shoulder=1.5)
    covered |= hair_cov

    def shirt_pred(i):
        p = B.pos[i]
        return 0.9 < p.z < 1.6 and B.bone(i, *TORSO, *ARMS) > 0.6 and B.bone(i, "hand_l", "hand_r", "neck_01", "Head") < 0.3
    _, k = garment(arm, body, B, "Zafir_Shirt", shirt_pred, lambda i: 0.01, "M_Kaftan_Shirt", smooth_steps=2)
    covered |= k
    def robe_pred(i):
        p = B.pos[i]
        opening = p.y > 0.0 and abs(p.x) < 0.075
        return 0.92 < p.z < 1.6 and B.bone(i, *TORSO, *ARMS) > 0.6 and B.bone(i, "hand_l", "hand_r", "neck_01", "Head") < 0.25 and not opening
    garment(arm, body, B, "Zafir_Robe", robe_pred, lambda i: 0.03, "M_Kaftan", smooth_steps=3)
    garment(arm, body, B, "Zafir_RobeTrim", robe_pred, lambda i: 0.034, "M_Kaftan_Embroidery",
            face_pred=lambda poly, e=region_edge(body, B, robe_pred, 2): e(poly) and any(B.pos[i].y > 0 for i in poly.vertices))
    # Embroidery on the shoulders and cuffs (raised a little above the robe).
    shoulders = lambda i: robe_pred(i) and B.pos[i].z > 1.42 and 0.08 < abs(B.pos[i].x) < 0.36
    garment(arm, body, B, "Zafir_ShoulderEmbroidery", shoulders, lambda i: 0.036, "M_Kaftan_Embroidery", smooth_steps=2)
    cuffs = lambda i: robe_pred(i) and 0.6 < abs(B.pos[i].x) < 0.72
    garment(arm, body, B, "Zafir_CuffEmbroidery", cuffs, lambda i: 0.036, "M_Kaftan_Embroidery")
    # Gold bracer on the left forearm (over the sleeve).
    bracer = lambda i: B.bone(i, "lowerarm_l") > 0.6 and 0.5 < abs(B.pos[i].x) < 0.62
    garment(arm, body, B, "Zafir_Bracer", bracer, lambda i: 0.048, "M_Dancer_Gold", smooth_steps=1)
    # Sash, trousers, boots.
    sash = lambda i: 0.93 < B.pos[i].z < 1.01 and B.bone(i, *LEGS, *TORSO) > 0.6
    _, k = garment(arm, body, B, "Zafir_Sash", sash, lambda i: 0.045, "M_Kaftan_Embroidery")
    covered |= k
    skirt(arm, S, "Zafir_RobeSkirt", "M_Kaftan", centre_y=-0.01, z_top=0.99, z_hem=0.3, flare=0.07,
          gaps=((0, 20, 2.0), (90, 6, 0.66), (270, 6, 0.66)), hem_material="M_Kaftan_Embroidery", hem_rows=2)
    trousers = lambda i: 0.3 < B.pos[i].z < 0.96 and B.bone(i, *LEGS) > 0.5
    _, k = garment(arm, body, B, "Zafir_Trousers", trousers, lambda i: 0.012 + 0.03 * smooth((0.9 - B.pos[i].z) / 0.25) * smooth((B.pos[i].z - 0.32) / 0.2),
                   "M_Kaftan_Trousers", smooth_steps=2)
    covered |= k
    boots = lambda i: B.pos[i].z < 0.36 and B.bone(i, "calf_l", "calf_r", "foot_l", "foot_r", "ball_l", "ball_r") > 0.5
    _, k = garment(arm, body, B, "Zafir_Boots", boots, lambda i: 0.018, "M_Dancer_Leather", smooth_steps=6)
    covered |= k
    remainder(body, covered, "Zafir_Skin")

    # High stiff collar, open at the front.
    def collar(bm):
        uvl = bm.loops.layers.uv.new("UV")
        neck_c = Vector((0, -0.03, 0))
        rows = []
        for r, z in enumerate((1.5, 1.545, 1.59, 1.625)):
            row = []
            for a in range(40, 330, 15):
                rad = max(S.radius(neck_c, min(z, 1.56), a, 0.02), 0.06) + 0.02 + 0.008 * r
                row.append(Vector((math.sin(math.radians(a)) * rad, neck_c.y + math.cos(math.radians(a)) * rad, z)))
            rows.append(row)
        vs = [[bm.verts.new(p) for p in row] for row in rows]
        for r in range(len(vs) - 1):
            for k in range(len(vs[r]) - 1):
                f = bm.faces.new((vs[r][k], vs[r][k + 1], vs[r + 1][k + 1], vs[r + 1][k]))
                for loop, (kk, rr) in zip(f.loops, ((k, r), (k + 1, r), (k + 1, r + 1), (k, r + 1))):
                    loop[uvl].uv = (kk / 6, rr / 6)
    rigged(arm, "Zafir_Collar", collar, lambda p: {"spine_03": 0.6, "neck_01": 0.4} if p.z > 1.56 else {"spine_03": 1.0}, "M_Kaftan_Embroidery")
    # Layered thin gold chains across the chest, rings, laurel, tassel earrings.
    def gold(bm):
        for sag, wide in ((1.4, 0.075), (1.33, 0.07), (1.27, 0.065)):
            pts = []
            for k in range(9):
                t = k / 8
                x = -wide + 2 * wide * t
                z = 1.47 - (1.47 - sag) * math.sin(t * math.pi)
                pts.append(Vector((x, S.front_y(x, z) + 0.014, z)))
            prism_chain(bm, pts, 0.0028)
        for bone_name in ("index_01_l", "middle_01_l", "index_01_r", "ring_01_r"):
            b = arm.data.bones[bone_name]
            h, t = arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local
            ring(bm, h + (t - h) * 0.5, (t - h).normalized(), 0.011, 0.0028, sides=8, segs=4)
        # laurel on his left side of the head (character's left), over the hair
        side = 1 if THIGH_L_X > 0 else -1
        for k in range(7):
            az = side * (70 + k * 9)
            p = on_head(c, R, az, 28 - k * 2, 0.045)
            for s in (-1, 1):
                leaf = p + Vector((0, 0, s * 0.012))
                n = (p - c).normalized()
                disc(bm, leaf, n, 0.011, sides=5, thick=0.003)
        for s in (-1, 1):
            lb = lobe(B, c, s)
            ring(bm, lb + Vector((s * 0.005, 0, -0.008)), (1, 0, 0), 0.007, 0.0025, sides=8, segs=4)
            prism_chain(bm, [lb + Vector((s * 0.006, 0, -0.015)), lb + Vector((s * 0.008, 0, -0.06))], 0.002)
            cone(bm, lb + Vector((s * 0.008, 0, -0.06)), 0.035, 0.008, sides=6)
    def gold_w(p):
        if p.z > 1.56 and abs(p.x) < 0.2: return {"Head": 1.0}
        if abs(p.x) > 0.7:
            side = "l" if p.x * THIGH_L_X > 0 else "r"
            return {"hand_" + side: 1.0}
        return {"spine_03": 1.0}
    rigged(arm, "Zafir_GoldJewellery", gold, gold_w, "M_Dancer_Gold")
    # Sash end and sheath on the hip, the knife hilt as its own mesh.
    hip = Vector((-0.2 if THIGH_L_X < 0 else 0.2, 0.02, 0.95))
    sheath_at = Vector((-hip.x * 1.25, 0.03, 0.88))
    up = Matrix.Rotation(math.radians(18 if sheath_at.x < 0 else -18), 3, "Y") @ Vector((0, 0, 1))
    def sheath(bm):
        pts = [(0, 0.0), (0.03, 0.02), (0.022, 0.2), (0.0, 0.24), (-0.022, 0.2), (-0.03, 0.02)]
        rot = Matrix.Rotation(math.radians(18 if sheath_at.x < 0 else -18), 3, "Y")
        front = [bm.verts.new(sheath_at + rot @ Vector((x, 0.012, -z))) for x, z in pts]
        back = [bm.verts.new(sheath_at + rot @ Vector((x, -0.012, -z))) for x, z in pts]
        bm.faces.new(front); bm.faces.new(list(reversed(back)))
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            bm.faces.new((back[i], back[j], front[j], front[i]))
    thigh_near = "thigh_l" if sheath_at.x * THIGH_L_X > 0 else "thigh_r"
    rigged(arm, "Zafir_Sheath", sheath, lambda p: {"pelvis": 0.6, thigh_near: 0.4}, "M_Dancer_Leather")
    def hilt(bm):
        prism(bm, sheath_at + up * 0.01, sheath_at + up * 0.1, 0.011, sides=6)
        prism(bm, sheath_at + up * 0.012 + Vector((-0.035, 0, 0)), sheath_at + up * 0.012 + Vector((0.035, 0, 0)), 0.008, sides=6)
        ring(bm, sheath_at + up * 0.105, up, 0.012, 0.008, sides=8, segs=5)
    rigged(arm, "Zafir_KnifeHilt", hilt, lambda p: {"pelvis": 0.6, thigh_near: 0.4}, "M_Dancer_Gold")
    def sash_end(bm):
        rows = []
        for r in range(6):
            t = r / 5
            z = hip.z - t * 0.3
            rows.append([Vector((hip.x - 0.03 * (1 - 0.3 * t), hip.y + 0.12, z)), Vector((hip.x + 0.03 * (1 - 0.3 * t), hip.y + 0.13, z))])
        mo.panel(bm, rows)
    rigged(arm, "Zafir_SashEnd", sash_end, lambda p: {"pelvis": 1.0}, "M_Kaftan_Embroidery")

# ---------------------------------------------------------------- run
write_texture("T_Shawl_Pattern", 128, shawl_pixel)
write_texture("T_Kaftan_Embroidery", 256, embroidery_pixel)
for who, fbx, builder in (("Sahra", "Superhero_Female_FullBody.fbx", build_sahra), ("Zafir", "Superhero_Male_FullBody.fbx", build_zafir)):
    arm, body = load(os.path.join(BASE_DIR, fbx))
    THIGH_L_X = (arm.matrix_world @ arm.data.bones["thigh_l"].head_local).x
    B = Body(body, arm)
    builder(B, arm, body)
    export_and_render(arm, who, "Portrait")
print("DONE")
