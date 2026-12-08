# AI-assisted: Claude Code, 08.12.2026, palace decor batch 16 (red carpets, stair carpets, vases, seats, small palace things) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch16.py -- <atlas> <out.fbx> <out.blend> <render prefix>
# Pivot on the floor, fronts toward -Y (Unity +Z). Carpets are painted here (Art/Textures/Decor/T_Decor_RedCarpet_*.png).
# Stair carpets: pivot at the foot of the lowest step, going up toward +Y (Unity -Z). One piece covers one Toon stair piece.
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
def shared(name, end):                                     # helpers of earlier batches, without building them
    exec(compile(open(os.path.join(HERE, name), encoding="utf-8").read().split("# ---------------------------------------------------------------- " + end)[0], name, "exec"), globals())
shared("make_batch10.py", "build"); shared("make_batch12.py", "pieces")
dc.PALETTE.update({
    "gold":   (dc.swatch("metal", 10), 0.12, 0.48),
    "brass":  (dc.swatch("metal", 10), 0.04, 0.34),
    "wood":   (dc.swatch("wood", 2), 0.08, 0.38),
    "wood2":  (dc.swatch("wood", 1), 0.12, 0.45),
    "walnut": (dc.swatch("wood", 2), 0.22, 0.52),
    "dark":   (dc.swatch("metal", 2), 0.06, 0.14),
    "cloth":  (dc.swatch("cloth", 9), 0.10, 0.42),
    "cloth_d": (dc.swatch("cloth", 9), 0.03, 0.24),
    "glaze":  (dc.swatch("clay", 6), 0.06, 0.30),
    "pot":    (dc.swatch("clay", 2), 0.10, 0.42),
    "paper":  (dc.swatch("bone", 0), 0.45, 0.70),
})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()}); ZONES[GLOW] = "glow"
TEX = os.path.normpath(os.path.join(HERE, "../../Textures/Decor"))
rnd = random.Random(16)
I3 = Matrix.Identity(3)
def at(x, y=0, z=0): return Matrix.Translation((x, y, z))
def ry(a): return Matrix.Rotation(a, 4, "Y")
def rx(a): return Matrix.Rotation(a, 4, "X")
def soft(prof, n=4): return [(p.y, max(p.x, 0.002)) for p in curve([(r, h, 0) for h, r in prof], n)]
def turned(bm, z, prof, sides=40, pos=(0, 0, 0)): lathe(bm, z, soft(prof), at=pos, sides=sides)
def rad(prof, h):
    p = soft(prof)
    return next((a[1] + (b[1] - a[1]) * (h - a[0]) / max(1e-6, b[0] - a[0]) for a, b in zip(p[:-1], p[1:]) if a[0] <= h <= b[0]), p[-1][1])
def hoop_(bm, z, h, r, t=0.012, out=0.01): ring(bm, z, [(h - t, r - 0.015), (h - t * 0.8, r + out), (h + t * 0.8, r + out), (h + t, r - 0.015)], sides=40)
def flowers(bm, n, h, r, size, z="cream_tile", off=0.0):
    for k in range(n):
        m = rz(TAU * (k + off) / n)
        rosette(bm, z, m @ V((0, -r, h)), m.to_3x3() @ FACE, size, petals=8, thick=size * 0.25)

# ---------------------------------------------------------------- carpets
def damask(p, mask, a=0.5, per=0.5):
    """Red on red: curved lattice with a small gold flower in every cell."""
    for s in (-1, 1):
        x = p.X - s * a / 4 * np.sin(TAU * p.Y / per)
        d = np.abs((x + a / 2) % a - a / 2)
        p.put(d - 0.016, WINE2, mask); p.put(d - 0.004, OCHRE * 0.8, mask)
    sx, sy = a / 2, per / 2
    x, y = (p.X + sx / 2) % sx - sx / 2, p.Y % sy - sy / 2
    p.leafs(x, y, sx * 0.17, WINE2, mask); p.flower(x, y, sx * 0.14, (OCHRE, WINE2, CREAM), 8, mask)

def canvas(hx, hy, ppm):
    globals()["PPM"] = ppm
    return Paint(hx, hy)

def paint_runner16():
    p = canvas(0.9, 4.0, 256); e, u, L = p.edges(0.24)
    damask(p, (e > 0.3).astype(float), 0.4, 0.5); p.frame(e, u, L, 0.24)
    return p.save("T_Decor_RedCarpet_Runner", e)

def paint_rect16():
    p = canvas(1.5, 2.0, 420); e, u, L = p.edges(0.3); inside = (e > 0.36).astype(float)
    damask(p, inside)
    cx, cy = np.abs(p.X) - 1.14, np.abs(p.Y) - 1.64
    q, t = np.hypot(cx, cy), np.arctan2(cy, cx)
    for k, c in ((0.5, OCHRE), (0.475, INDIGO), (0.28, OCHRE), (0.26, WINE2)): p.put(q / (0.9 + 0.1 * np.abs(np.cos(4 * t))) - k, c, inside)
    p.medal(p.X, p.Y, 0.62, 0.86); p.frame(e, u, L, 0.3)
    return p.save("T_Decor_RedCarpet_Rect", e)

def paint_round16():
    p = canvas(1.6, 1.6, 420); r, t = np.hypot(p.X, p.Y), np.arctan2(p.Y, p.X); e = 1.6 - r
    damask(p, (e > 0.38).astype(float)); p.medal(p.X, p.Y, 0.72, 0.72); p.frame(e, t * 8.4 / TAU, 8.4, 0.32)
    return p.save("T_Decor_RedCarpet_Round", e)

def paint_half():
    p = canvas(1.4, 0.7, 420); y = 0.7 - p.Y
    r, t = np.hypot(p.X, y), np.arctan2(y, p.X); e = np.minimum(1.4 - r, y); arc_ = 1.4 - r < y
    damask(p, (e > 0.32).astype(float), 0.4, 0.4)
    p.medal(p.X, p.Y - 0.02, 0.27, 0.27, 6)
    p.frame(e, np.where(arc_, t * 3.6 / math.pi - 1.8, p.X), np.where(arc_, 3.6, 2.4), 0.26)
    return p.save("T_Decor_RedCarpet_HalfRound", e)

def paint_stairs():
    p = canvas(0.8, 0.5, 640); e = 0.8 - np.abs(p.X)
    damask(p, (e > 0.31).astype(float), 0.4, 0.5); p.frame(e, p.Y * 1.26, 1.26, 0.25)
    return p.save("T_Decor_RedCarpet_Stairs", e)

def carpet(hx, hy):
    bm = rug_mesh(hx, hy); fringe(bm, hx, hy, "x")
    return bm

def carpet_round():
    bm = rug_mesh(1.6, 1.6, True)
    for i in range(200):
        a = TAU * i / 200; d = V((math.cos(a), math.sin(a), 0))
        strand(bm, d * 1.6, d, rnd.uniform(0.06, 0.08))
    return bm

def carpet_half():
    """Half circle: straight side at y = 0 (doorway, step), round side to the front."""
    bm = dc.new_mesh(); pb, pz = dc.new_part(); n, rows, R = 40, 9, 1.4
    P = lambda k, i: (math.cos(math.pi * i / n) * R * k / rows, -math.sin(math.pi * i / n) * R * k / rows)
    c = pb.verts.new((0, 0, wave(0, 0)))
    vs = [[pb.verts.new((*P(k, i), wave(*P(k, i)))) for i in range(n + 1)] for k in range(1, rows + 1)]
    for i in range(n):
        pb.faces.new((c, vs[0][i + 1], vs[0][i]))
        for a, b in zip(vs[:-1], vs[1:]): pb.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    for f in pb.faces:
        f.normal_update()
        if f.normal.z < 0: f.normal_flip()
    for a, b in [tuple(e.verts) for e in pb.edges if e.is_boundary]:
        f = pb.faces.new((a, b, pb.verts.new((b.co.x, b.co.y, 0)), pb.verts.new((a.co.x, a.co.y, 0))))
        f.normal_update()
        if f.normal.dot(f.calc_center_median() - V((0, -0.5, 0))) < 0: f.normal_flip()
    for f in pb.faces: f[pz] = GLOW
    dc.merge(bm, pb)
    for i in range(1, 110):
        a = math.pi * i / 110; d = V((math.cos(a), -math.sin(a), 0))
        strand(bm, d * R, d, rnd.uniform(0.06, 0.08))
    return bm

STAIR_UV = {}
def key(co): return tuple(round(c, 3) for c in co)

def stair(fronts, end, h0, repeats):
    """Carpet over four 0.25 m steps; fronts = where the risers are. Gold rods hold it in the corners."""
    off, HX = 0.022, 0.8
    path = [(-off, 0.0)]
    for k, y in enumerate(fronts):
        lo, hi, y1 = h0 + 0.25 * k + off, h0 + 0.25 * (k + 1) + off, (fronts + [end])[k + 1]
        path += [(y - off, lo)] if k == 0 else []
        path += [(y - off, hi - 0.03), (y - off + 0.009, hi - 0.009), (y - off + 0.03, hi), (y1 - off, hi)]
    s = [0.0]
    for a, b in zip(path[:-1], path[1:]): s.append(s[-1] + math.dist(a, b))
    skip = s[1]; full = s[-1] - skip
    bm = dc.new_mesh(); pb, pz = dc.new_part()
    xs = [-HX, -HX, -0.4, 0, 0.4, HX, HX]; rows = []
    for i, (y, h) in enumerate(path):
        a, b = path[max(i - 1, 0)], path[min(i + 1, len(path) - 1)]
        l = math.dist(a, b); ny, nz = -(b[1] - a[1]) / l, (b[0] - a[0]) / l                  # outward (front, up)
        row = []
        for j, x in enumerate(xs):
            t = -0.022 if j in (0, 6) else 0.0                                               # side edges fold down to the stone
            v = pb.verts.new((x, y + ny * t, h + nz * t)); row.append(v)
            STAIR_UV[key(v.co)] = ((x + HX) / (2 * HX) * 0.998 + 0.001, (s[i] - skip) / full * repeats)
        rows.append(row)
    for a, b in zip(rows[:-1], rows[1:]):
        for j in range(len(xs) - 1): pb.faces.new((a[j], a[j + 1], b[j + 1], b[j]))[pz] = GLOW
    dc.merge(bm, pb)
    for k, y in enumerate(fronts):
        h = h0 + 0.25 * k + off + 0.016
        dc.rod(bm, Z["gold"], (-HX - 0.05, y - off - 0.014, h), (HX + 0.05, y - off - 0.014, h), 0.012, sides=10)
        for sx in (-1, 1): blob(bm, "gold", (sx * (HX + 0.06), y - off - 0.014, h), 0.026, jit=0)
    return bm

# ---------------------------------------------------------------- vases
def handles(bm, z, pts, r=0.018):
    for s in (-1, 1): tube(bm, z, [(s * x, 0, h) for x, h in pts], r, 10)

def vase_blue():
    bm = dc.new_mesh(); prof = [(0, 0.15), (0.04, 0.17), (0.08, 0.15), (0.3, 0.23), (0.55, 0.285), (0.75, 0.28), (0.92, 0.2), (1.04, 0.115), (1.16, 0.1), (1.25, 0.14)]
    turned(bm, "glaze", prof)
    ring(bm, "gold", [(1.23, 0.11), (1.235, 0.15), (1.26, 0.175), (1.285, 0.16), (1.27, 0.12)], sides=40)
    lathe(bm, "dark", [(1.2, 0.1), (1.255, 0.125)], sides=40)
    for h in (0.04, 0.36, 0.84, 1.1): hoop_(bm, "gold", h, rad(prof, h))
    flowers(bm, 9, 0.6, rad(prof, 0.6) + 0.002, 0.085)
    flowers(bm, 9, 0.47, rad(prof, 0.47) + 0.004, 0.035, "gold", 0.5); flowers(bm, 9, 0.73, rad(prof, 0.73) + 0.004, 0.035, "gold", 0.5)
    for k in range(14): blob(bm, "cream_tile", rz(TAU * k / 14) @ V((0, -rad(prof, 0.96), 0.96)), 0.016, jit=0)
    return done(bm)

def vase_brass():
    bm = dc.new_mesh()
    turned(bm, "gold", [(0, 0.17), (0.03, 0.18), (0.07, 0.11), (0.13, 0.08), (0.17, 0.1)])
    dc.flute(bm, Z["copper"], [(h, r, 0.05 if 0.2 < h < 0.62 else 0.0) for h, r in soft([(0.15, 0.08), (0.24, 0.17), (0.38, 0.245), (0.5, 0.25), (0.6, 0.18), (0.68, 0.09)], 3)], 16, sides=96)
    turned(bm, "gold", [(0.66, 0.1), (0.72, 0.075), (0.86, 0.065), (0.96, 0.1), (1.01, 0.16), (1.02, 0.15), (0.97, 0.08)])
    hoop_(bm, "gold", 0.67, 0.1, 0.018, 0.015); hoop_(bm, "copper", 0.79, 0.072)
    handles(bm, "gold", [(0.07, 0.9), (0.2, 0.93), (0.26, 0.8), (0.21, 0.66), (0.19, 0.6)])
    return done(bm)

def urn_lidded():
    bm = dc.new_mesh(); prof = [(0, 0.17), (0.04, 0.19), (0.08, 0.17), (0.25, 0.26), (0.48, 0.32), (0.65, 0.29), (0.76, 0.2), (0.8, 0.19)]
    turned(bm, "pot", prof)
    ring(bm, "cream_tile", [(0.77, 0.17), (0.78, 0.215), (0.81, 0.23), (0.835, 0.215), (0.83, 0.17)], sides=40)
    for h in (0.3, 0.62): hoop_(bm, "cream_tile", h, rad(prof, h), 0.02, 0.007)
    r = rad(prof, 0.46)
    ring(bm, "tile", [(0.38, rad(prof, 0.38) - 0.02), (0.38, rad(prof, 0.38) + 0.006), (0.46, r + 0.007), (0.54, rad(prof, 0.54) + 0.006), (0.54, rad(prof, 0.54) - 0.02)], sides=40)
    flowers(bm, 10, 0.46, r + 0.008, 0.07)
    turned(bm, "pot", [(0.82, 0.215), (0.85, 0.22), (0.9, 0.16), (0.95, 0.07), (0.98, 0.04)]); hoop_(bm, "gold", 0.865, 0.21)
    turned(bm, "gold", [(0.96, 0.04), (0.985, 0.065), (1.0, 0.03), (1.03, 0.055), (1.06, 0.045), (1.1, 0.006)], 20)
    handles(bm, "pot", [(0.2, 0.75), (0.3, 0.77), (0.37, 0.68), (0.31, 0.58)], 0.024)
    return done(bm)

def amphora():
    bm = dc.new_mesh(); prof = [(0.06, 0.02), (0.12, 0.06), (0.3, 0.15), (0.55, 0.215), (0.75, 0.2), (0.88, 0.11), (0.95, 0.075), (1.1, 0.07), (1.16, 0.1)]
    turned(bm, "clay_soft", prof)
    ring(bm, "clay_rim", [(1.14, 0.07), (1.15, 0.105), (1.18, 0.115), (1.195, 0.1), (1.18, 0.07)], sides=40); lathe(bm, "dark", [(1.14, 0.06), (1.17, 0.085)], sides=24)
    for h in (0.57, 0.73): hoop_(bm, "tile", h, rad(prof, h), 0.014, 0.005)
    for k in range(14): dc.prism(bm, Z["tile"], [(-0.035, 0.6), (0.035, 0.6), (0, 0.69)], -0.222, -0.18, matrix=rz(TAU * k / 14))
    handles(bm, "clay_rim", [(0.07, 1.09), (0.16, 1.1), (0.2, 0.98), (0.17, 0.82)], 0.02)
    for h, r in ((0.5, 0.222), (0.12, 0.17)): ring(bm, "iron", [(h - 0.012, r - 0.012), (h - 0.012, r + 0.012), (h + 0.012, r + 0.012), (h + 0.012, r - 0.012)], sides=32)
    for k in range(3):
        a = TAU * k / 3 + 0.5
        tube(bm, "iron", [polar(a, 0.24, 0.56), polar(a, 0.238, 0.45), polar(a, 0.185, 0.15), polar(a, 0.25, 0.015), polar(a, 0.29, 0.03)], 0.014, 8)
        blob(bm, "gold", polar(a, 0.24, 0.57), 0.024, jit=0)
    return done(bm, True)

# ---------------------------------------------------------------- seats, tables, screen
def pouf(main):
    bm = dc.new_mesh(); n, amp = 12, 0.05
    prof = soft([(0, 0.3), (0.05, 0.37), (0.18, 0.41), (0.31, 0.37), (0.375, 0.25), (0.38, 0.04)], 4)
    dc.flute(bm, Z[main], [(h, r, amp) for h, r in prof], n, sides=96)
    for k in range(n):                                     # seams
        a = math.pi * (2 * k + 1) / n
        tube(bm, "gold", [polar(a, r * (1 - 1.3 * amp) + 0.004, h + (0.004 if h > 0.3 else 0)) for h, r in prof[1:-1]], 0.009, 5, smooth=False)
    rosette(bm, "gold", (0, 0, 0.38), I3, 0.2, petals=12, thick=0.014); rosette(bm, "cream_tile", (0, 0, 0.386), I3, 0.11, petals=8, thick=0.02)
    ring(bm, "gold", [(0.0, 0.28), (0.0, 0.345), (0.025, 0.36), (0.04, 0.345)], sides=48)
    return done(bm)

def plump(bm, z, size, m, puff=0.25, trim="gold"):
    """Full, rounded cushion with a gold cord round the middle. size = whole width, depth, thickness."""
    pb, pz = dc.new_part(); bmesh.ops.create_cube(pb, size=2.0)
    bmesh.ops.subdivide_edges(pb, edges=list(pb.edges), cuts=9, use_grid_fill=True)
    e = 5.0
    for v in pb.verts:
        x, y, h = v.co; n = (abs(x) ** e + abs(y) ** e + abs(h) ** e) ** (1 / e); x, y, h = x / n, y / n, h / n
        h *= 1 + puff * max(0.0, (1 - x * x) * (1 - y * y)) ** 0.7
        v.co = m @ V((x * size[0] / 2, y * size[1] / 2, h * size[2] / 2))
    dc._finish_part(bm, pb, pz, Z[z])
    out = []
    for k in range(57):
        a = TAU * k / 56; c, s = math.cos(a), math.sin(a); n = (abs(c) ** e + abs(s) ** e) ** (1 / e); out.append(m @ V((c / n * size[0] / 2, s / n * size[1] / 2, 0)))
    tube(bm, trim, out, 0.011, 6, smooth=False)

def seat():
    """Low palace sofa for two: wooden frame, arms with a roll on top, two seat cushions and three pillows."""
    bm = dc.new_mesh(); W = 0.95
    dc.block(bm, Z["walnut"], (0, 0, 0.14), (2 * W, 0.84, 0.15), bevel=0.02, seed=1); dc.box(bm, Z["gold"], (0, -0.42, 0.205), (2 * W, 0.02, 0.02), bevel=0.006)
    for x in (-W + 0.08, W - 0.08):
        for y in (-0.34, 0.34): turned(bm, "gold", [(0, 0.035), (0.03, 0.055), (0.075, 0.035)], 16, (x, y, 0))
    for k in range(-2, 3):
        m = at(k * 0.36)
        dc.prism(bm, Z["gold"], rect(0.15, 0.045, 0, 0.14), -0.432, -0.4, matrix=m); dc.prism(bm, Z["tile"], rect(0.138, 0.034, 0, 0.14), -0.436, -0.4, matrix=m)
        rosette(bm, "cream_tile", (k * 0.36, -0.436, 0.14), FACE, 0.032, thick=0.008)
    top = ((-W, 0.74), (-W * 0.6, 0.82), (-W * 0.3, 0.85), (0, 0.94), (W * 0.3, 0.85), (W * 0.6, 0.82), (W, 0.74))
    lean = at(0, 0.37, 0.2) @ rx(-0.13) @ at(0, -0.37, -0.2)      # the back leans backward
    dc.prism(bm, Z["walnut"], [(W, 0.1)] + list(top)[::-1] + [(-W, 0.1)], 0.37, 0.43, matrix=lean)
    tube(bm, "gold", [lean @ V((x, 0.4, h + 0.006)) for x, h in top], 0.038, 10, smooth=False)
    for s in (-1, 1):
        blob(bm, "gold", lean @ V((s * W, 0.4, 0.746)), 0.05, jit=0)
        x = s * (W - 0.03)                                 # arm: panel from the frame up, roll on top
        dc.block(bm, Z["walnut"], (x, 0, 0.35), (0.07, 0.8, 0.4), bevel=0.015, seed=5)
        dc.box(bm, Z["gold"], (x + s * 0.036, 0, 0.36), (0.01, 0.56, 0.24), bevel=0.003); dc.box(bm, Z["tile"], (x + s * 0.04, 0, 0.36), (0.01, 0.53, 0.21), bevel=0.003)
        rosette(bm, "cream_tile", (x + s * 0.045, 0, 0.36), Matrix.Rotation(s * math.pi / 2, 3, "Y"), 0.085, thick=0.012)
        lathe(bm, "cloth_d", [(-0.38, 0.07), (-0.365, 0.1), (0.385, 0.1), (0.4, 0.07)], at=(x, 0, 0.58), sides=28, rot=FACE)
        for y in (-0.36, 0.33): ring(bm, "gold", [(-0.016, 0.09), (-0.016, 0.109), (0.016, 0.109), (0.016, 0.09)], at=(x, y, 0.58), sides=28, rot=FACE)
        lathe(bm, "gold", [(0.395, 0.074), (0.41, 0.06)], at=(x, 0, 0.58), sides=24, rot=FACE); rosette(bm, "cream_tile", (x, -0.41, 0.58), FACE, 0.05, thick=0.01)
        plump(bm, "cloth", (0.87, 0.76, 0.19), at(s * 0.437, -0.02, 0.31))
    rosette(bm, "cream_tile", lean @ V((0, 0.368, 0.86)), lean.to_3x3() @ FACE, 0.055)
    for k, z in ((-1, "tile"), (0, "cloth_d"), (1, "tile")): 
        m = at(k * 0.53, 0.3, 0.615) @ rx(math.radians(74)); plump(bm, z, (0.52, 0.4, 0.15), m, 0.45)
        for s in (-1, 1): tb = dc.new_mesh(); dc.tassel(tb, Z["gold"], Z["cloth"], (0, 0, 0)); dc.add(bm, tb, at(*(m @ V((s * 0.23, 0.175, 0.0)))) @ at(0, -0.03, 0) @ Matrix.Scale(1.5, 4))
    return done(bm)

def screen():
    """Three-part folding screen."""
    bm = dc.new_mesh(); w, ang = 0.31, 0.42; c, s_ = math.cos(ang), math.sin(ang)
    for k in range(3):
        m = at((k - 1) * 2 * w * c, 0, 0) @ rz(ang if k % 2 == 0 else -ang)
        dc.prism(bm, Z["wood"], ARCH(0.3, 0.09, 1.85), -0.02, 0.02, matrix=m)
        for s in (-1, 1):
            dc.box(bm, Z["wood2"], (s * 0.275, 0, 0.75), (0.05, 0.055, 1.5), bevel=0.01, matrix=m)
            lathe(bm, "gold", [(1.5, 0.035), (1.53, 0.04), (1.55, 0.02), (1.59, 0.035), (1.65, 0.004)], at=m @ V((s * 0.275, 0, 0)), sides=14)
        col, low = ("tile", "cloth") if k == 1 else ("cloth", "tile")
        dc.prism(bm, Z["gold"], ARCH(0.235, 0.58, 1.72), -0.026, 0.026, matrix=m); dc.prism(bm, Z[col], ARCH(0.215, 0.6, 1.68), -0.031, 0.031, matrix=m)
        dc.prism(bm, Z["gold"], rect(0.235, 0.18, 0, 0.35), -0.026, 0.026, matrix=m); dc.prism(bm, Z[low], rect(0.215, 0.16, 0, 0.35), -0.031, 0.031, matrix=m)
        for side in (m, m @ rz(math.pi)):
            R3 = side.to_3x3() @ FACE
            rosette(bm, "cream_tile", side @ V((0, -0.031, 0.35)), R3, 0.11); rosette(bm, "cream_tile", side @ V((0, -0.031, 1.12)), R3, 0.1, petals=12)
            for s in (-1, 1):                              # gold vine curling up
                tube(bm, "gold", [side @ V((s * a, -0.034, h)) for a, h in ((0.0, 0.66), (0.09, 0.76), (0.15, 0.9), (0.13, 1.02), (0.17, 1.16), (0.14, 1.3), (0.05, 1.4), (0.0, 1.54))], 0.009, 6)
                for a, h in ((0.15, 0.9), (0.17, 1.16)): blob(bm, "gold", side @ V((s * a, -0.036, h)), 0.022, jit=0)
            for h in (0.78, 1.46): rosette(bm, "gold", side @ V((0, -0.031, h)), R3, 0.05, petals=6)
    return done(bm)

def octagon_table():
    bm = dc.new_mesh(); R = 0.3; ap = R * math.cos(math.pi / 8)
    lathe(bm, "wood", [(0.05, R), (0.5, R)], sides=8, rot=OCT)
    for k in range(8):
        m = rz(k * R45); f3 = m.to_3x3() @ FACE
        dc.box(bm, Z["wood2"], (R, 0, 0.26), (0.045, 0.045, 0.52), bevel=0.008, matrix=rz((k + 0.5) * R45))
        dc.prism(bm, Z["gold"], ARCH(0.092, 0.04, 0.4), -ap - 0.01, -ap + 0.02, matrix=m); dc.prism(bm, Z["dark"], ARCH(0.08, 0.04, 0.385), -ap - 0.014, -ap + 0.02, matrix=m)
        for x, r, n in ((0, 0.038, 8), (-0.075, 0.022, 4), (0.075, 0.022, 4)): rosette(bm, "cream_tile", m @ V((x, -ap - 0.002, 0.45)), f3, r, petals=n, thick=0.012)
    lathe(bm, "wood2", [(0.5, R + 0.02), (0.515, R + 0.05), (0.545, R + 0.05), (0.555, R + 0.03)], sides=8, rot=OCT)
    ring(bm, "gold", [(0.515, R + 0.04), (0.515, R + 0.06), (0.54, R + 0.06), (0.54, R + 0.04)], sides=8, rot=OCT)
    ring(bm, "cream_tile", [(0.55, R - 0.03), (0.56, R - 0.028), (0.56, R - 0.01), (0.55, R - 0.008)], sides=8, rot=OCT)
    lathe(bm, "tile", [(0.55, 0.2), (0.56, 0.2)], sides=40); ring(bm, "gold", [(0.55, 0.195), (0.565, 0.197), (0.565, 0.21), (0.55, 0.212)], sides=40)
    rosette(bm, "cream_tile", (0, 0, 0.5605), I3, 0.17, petals=12, thick=0.006)
    return done(bm)

def tray_table():
    bm = dc.new_mesh(); H = 0.47
    for k in range(3):
        a = math.pi * k / 3 + 0.3; A = polar(a, 0.28, 0.02); d = polar(a + math.pi, 0.28, H) - A
        dc.lathe(bm, Z["wood2"], A, [(h * d.length, r) for h, r in ((0, 0.018), (0.05, 0.026), (0.1, 0.018), (0.2, 0.026), (0.4, 0.02), (0.5, 0.03), (0.6, 0.02), (0.8, 0.026), (0.95, 0.018), (1, 0.022))], sides=12, matrix=d.to_track_quat("Z", "Y").to_matrix())
        blob(bm, "gold", A, 0.028, jit=0)
    ring(bm, "wood2", [(H - 0.02, 0.25), (H - 0.02, 0.31), (H + 0.005, 0.31), (H + 0.005, 0.25)], sides=40)
    lathe(bm, "gold", [(H, 0.38), (H + 0.012, 0.42), (H + 0.05, 0.455), (H + 0.055, 0.445), (H + 0.02, 0.405), (H + 0.017, 0.4)], sides=64)
    for k in range(32): blob(bm, "gold", polar(TAU * k / 32, 0.452, H + 0.054), 0.016, jit=0)
    for r in (0.36, 0.22): ring(bm, "copper", [(H + 0.012, r), (H + 0.023, r + 0.004), (H + 0.023, r + 0.016), (H + 0.012, r + 0.02)], sides=56)
    for k in range(12): rosette(bm, "copper", polar(TAU * k / 12, 0.3, H + 0.018), rz3(TAU * k / 12), 0.045, petals=6, thick=0.008)
    rosette(bm, "copper", (0, 0, H + 0.018), I3, 0.18, petals=16, thick=0.009)
    return done(bm)

# ---------------------------------------------------------------- small palace things
def incense_tall():
    bm = dc.new_mesh()
    turned(bm, "gold", [(0, 0.1), (0.05, 0.11), (0.09, 0.08), (0.12, 0.05), (0.15, 0.035)])
    turned(bm, "brass", [(0.12, 0.035), (0.24, 0.05), (0.3, 0.025), (0.5, 0.03), (0.53, 0.06), (0.56, 0.03), (0.72, 0.03), (0.78, 0.07)], 24)
    dc.flute(bm, Z["gold"], [(0.76, 0.04, 0), (0.8, 0.1, 0.04), (0.87, 0.165, 0.06), (0.93, 0.18, 0.06), (0.95, 0.17, 0.0), (0.94, 0.12, 0)], 12, sides=72)
    lid = [(0.94, 0.155), (1.0, 0.16), (1.08, 0.12), (1.15, 0.05), (1.18, 0.02)]
    turned(bm, "copper", lid); hoop_(bm, "gold", 0.955, 0.155)
    turned(bm, "gold", [(1.16, 0.03), (1.19, 0.045), (1.21, 0.02), (1.24, 0.035), (1.29, 0.004)], 16)
    for h, size, off in ((1.01, 0.03, 0), (1.075, 0.022, 0.5)):                              # pierced holes
        for k in range(10):
            a = TAU * (k + off) / 10
            dc.dome(bm, Z["dark"], polar(a, rad(lid, h), h), (math.cos(a), math.sin(a), 0.6), size, 0.006, sides=4)
    for k in range(3):
        a = TAU * k / 3
        tube(bm, "gold", [polar(a, 0.06, 0.12), polar(a, 0.16, 0.11), polar(a, 0.2, 0.03), polar(a, 0.23, 0.02)], 0.016, 8); blob(bm, "gold", polar(a, 0.23, 0.025), 0.028, jit=0)
    return done(bm, True)

def hookah():
    bm = dc.new_mesh(); base = [(0, 0.13), (0.02, 0.14), (0.08, 0.15), (0.18, 0.14), (0.28, 0.07), (0.36, 0.045)]
    turned(bm, "glaze", base); hoop_(bm, "gold", 0.015, 0.14); hoop_(bm, "gold", 0.2, rad(base, 0.2)); flowers(bm, 8, 0.11, 0.152, 0.045)
    turned(bm, "gold", [(0.35, 0.05), (0.38, 0.06), (0.41, 0.035), (0.47, 0.03), (0.5, 0.055), (0.53, 0.03), (0.6, 0.025), (0.64, 0.05), (0.69, 0.022), (0.74, 0.03)], 24)
    lathe(bm, "gold", [(0.73, 0.04), (0.74, 0.13), (0.76, 0.14), (0.762, 0.13), (0.75, 0.11)], sides=40)
    turned(bm, "pot", [(0.75, 0.025), (0.79, 0.03), (0.83, 0.06), (0.87, 0.07), (0.875, 0.055), (0.86, 0.04)], 24)
    for k in range(5): blob(bm, "dark" if k % 2 else "orange", polar(k * 1.3, 0.025, 0.872), 0.02)
    turned(bm, "gold", [(0.88, 0.07), (0.92, 0.06), (0.96, 0.02), (0.99, 0.004)], 20)
    tube(bm, "gold", [(0.03, 0, 0.44), (0.06, -0.005, 0.45), (0.09, -0.01, 0.46)], 0.018, 10)
    hose = [(0.09, -0.01, 0.46), (0.22, -0.05, 0.46), (0.33, -0.12, 0.28), (0.36, -0.14, 0.08), (0.35, -0.22, 0.03), (0.24, -0.34, 0.025), (0.08, -0.36, 0.025), (-0.05, -0.28, 0.025), (-0.02, -0.19, 0.03), (0.1, -0.2, 0.045), (0.2, -0.3, 0.07), (0.16, -0.42, 0.03)]
    tube(bm, "cloth", hose, 0.016, 8)
    for p in curve(hose)[4:-2:4]: blob(bm, "gold", p, 0.0185, jit=0)
    tube(bm, "gold", [(0.16, -0.42, 0.03), (0.1, -0.5, 0.025), (0.02, -0.55, 0.025)], 0.017, 10, 0.009)
    return done(bm, True)

def book_open(bm, th, base):
    for s in (-1, 1):
        m = base @ ry(-s * th)
        dc.box(bm, Z["cloth_d"], (s * 0.125, 0, 0.018), (0.25, 0.32, 0.014), bevel=0.004, matrix=m); dc.box(bm, Z["paper"], (s * 0.125, 0, 0.042), (0.21, 0.29, 0.036), bevel=0.006, matrix=m)
        for k in range(8):
            if s > 0 and k < 4: continue                   # the right page starts with a picture
            dc.box(bm, Z["dark"], (s * 0.125, 0.1 - k * 0.028, 0.0605), (0.15 if k % 3 else 0.12, 0.007, 0.002), matrix=m)
        if s > 0:
            dc.box(bm, Z["gold"], (0.125, 0.075, 0.0605), (0.15, 0.09, 0.002), matrix=m); dc.box(bm, Z["tile"], (0.125, 0.075, 0.0615), (0.13, 0.072, 0.002), matrix=m)
            rosette(bm, "cream_tile", m @ V((0.125, 0.075, 0.0625)), m.to_3x3(), 0.032, thick=0.003)

def bookstand():
    bm = dc.new_mesh(); th = math.radians(38); H = 0.27
    for s in (-1, 1):
        m = at(0, 0, H) @ ry(-s * th)
        for y, w in (((-0.115, 0.11), (0.115, 0.11)) if s > 0 else ((0.0, 0.12),)):          # the two boards slide into each other
            dc.block(bm, Z["wood2"], (-0.13 * s, y, 0), (0.3, w, 0.024), bevel=0.008, seed=3, matrix=m)
        dc.block(bm, Z["wood2"], (0.16 * s, 0, 0), (0.3, 0.34, 0.024), bevel=0.008, seed=4, matrix=m)
        dc.block(bm, Z["wood2"], (-0.31 * s, 0, 0), (0.12, 0.34, 0.026), bevel=0.008, seed=5, matrix=m)
        for y in (-0.171, 0.171): dc.box(bm, Z["gold"], (0.16 * s, y, 0), (0.3, 0.008, 0.028), matrix=m)
        rosette(bm, "gold", m @ V((0.17 * s, 0, -0.012)), m.to_3x3() @ Matrix.Rotation(math.pi, 3, "X"), 0.09, thick=0.008)
        for y in (-0.1, 0.1): rosette(bm, "gold", m @ V((-0.31 * s, y, -0.013)), m.to_3x3() @ Matrix.Rotation(math.pi, 3, "X"), 0.04, thick=0.006)
    book_open(bm, th, at(0, 0, H))
    tube(bm, "gold", [(0, -0.12, H + 0.04), (0, -0.175, H + 0.04), (0.01, -0.18, H - 0.04)], 0.006, 6)
    tb = dc.new_mesh(); dc.tassel(tb, Z["cloth"], Z["gold"], (0, 0, 0)); dc.add(bm, tb, at(0.01, -0.18, H - 0.04))
    return done(bm, True)

def closed_book(bm, m, w, d, t, col):
    dc.box(bm, Z["paper"], (0.004, 0, t / 2), (w - 0.02, d - 0.02, t - 0.02), matrix=m)
    for h in (0.006, t - 0.006): dc.box(bm, Z[col], (0, 0, h), (w, d, 0.012), bevel=0.003, matrix=m)
    dc.box(bm, Z[col], (-w / 2 + 0.005, 0, t / 2), (0.016, d, t), bevel=0.005, matrix=m)
    for y in (-0.35, 0.35): dc.box(bm, Z["gold"], (-w / 2 + 0.004, y * d, t / 2), (0.02, 0.014, t + 0.003), bevel=0.003, matrix=m)
    for sx in (-1, 1):
        for sy in (-1, 1): dc.box(bm, Z["gold"], (sx * (w / 2 - 0.018), sy * (d / 2 - 0.018), t), (0.036, 0.036, 0.004), matrix=m)
    rosette(bm, "gold", m @ V((0, 0, t)), m.to_3x3(), min(w, d) * 0.22, thick=0.006)

def books():
    bm = dc.new_mesh(); h = 0.0
    for w, d, t, col, a in ((0.26, 0.34, 0.06, "cloth_d", 0.05), (0.24, 0.32, 0.045, "tile", -0.18), (0.22, 0.29, 0.055, "leather", 0.22), (0.18, 0.25, 0.04, "cloth", -0.1)):
        closed_book(bm, at(0, 0, h) @ rz(a + math.pi / 2), w, d, t, col); h += t + 0.003
    m = at(0.02, 0, h + 0.026) @ rz(0.5) @ ry(math.pi / 2)
    lathe(bm, "paper", [(-0.13, 0.022), (0.13, 0.022)], at=m.translation, sides=16, rot=m.to_3x3())
    ring(bm, "cloth", [(-0.015, 0.018), (-0.015, 0.025), (0.015, 0.025), (0.015, 0.018)], at=m.translation, sides=16, rot=m.to_3x3())
    closed_book(bm, at(-0.31, 0.02, 0) @ rz(0.6), 0.2, 0.27, 0.05, "tile")
    return done(bm)

def jewel(bm, p, r, z): lathe(bm, z, [(-r, 0.002), (0, r), (r * 0.45, r * 0.7), (r * 0.5, r * 0.6)], at=p, sides=8)

def jewel_box():
    bm = dc.new_mesh(); X, Y, H = 0.2, 0.13, 0.15
    hollow(bm, "wood2", rect(X, Y), rect(X - 0.018, Y - 0.018), 0.025, H, 0.07); dc.prism_z(bm, Z["cloth_d"], rect(X - 0.018, Y - 0.018), 0.06, 0.085)
    for h in (0.03, H - 0.006):
        for s in (-1, 1): dc.box(bm, Z["gold"], (0, s * Y, h), (2 * X + 0.016, 0.014, 0.016), bevel=0.004); dc.box(bm, Z["gold"], (s * X, 0, h), (0.014, 2 * Y + 0.016, 0.016), bevel=0.004)
    for sx in (-1, 1):
        for sy in (-1, 1): blob(bm, "gold", (sx * X, sy * Y, 0.022), 0.022, jit=0); dc.box(bm, Z["gold"], (sx * X, sy * Y, 0.085), (0.02, 0.02, 0.12), bevel=0.005)
    for m, w, d in ((rz(0), X, Y), (rz(math.pi / 2), Y, X), (rz(-math.pi / 2), Y, X), (rz(math.pi), X, Y)):
        f3 = m.to_3x3() @ FACE
        dc.prism(bm, Z["tile"], rect(w - 0.03, 0.04, 0, 0.088), -d - 0.006, -d + 0.01, matrix=m); rosette(bm, "cream_tile", m @ V((0, -d - 0.006, 0.088)), f3, 0.036, thick=0.008)
        for s in (-1, 1): rosette(bm, "gold", m @ V((s * (w - 0.055), -d - 0.006, 0.088)), f3, 0.02, petals=6, thick=0.006)
    lid = at(0, Y, H + 0.004) @ rx(math.radians(-108)) @ at(0, -Y, 0)
    dc.block(bm, Z["wood2"], (0, 0, 0.02), (2 * X + 0.016, 2 * Y + 0.016, 0.04), bevel=0.008, seed=2, matrix=lid); dc.block(bm, Z["wood2"], (0, 0, 0.05), (2 * X - 0.06, 2 * Y - 0.06, 0.03), bevel=0.012, seed=2, matrix=lid)
    dc.box(bm, Z["cloth_d"], (0, 0, -0.001), (2 * X - 0.04, 2 * Y - 0.04, 0.004), matrix=lid); dc.box(bm, Z["gold"], (0, 0, 0.02), (2 * X + 0.022, 2 * Y + 0.022, 0.012), matrix=lid)
    rosette(bm, "cream_tile", lid @ V((0, 0, -0.003)), lid.to_3x3() @ Matrix.Rotation(math.pi, 3, "X"), 0.07, thick=0.006); rosette(bm, "gold", lid @ V((0, 0, 0.065)), lid.to_3x3(), 0.07, thick=0.008)
    for k in range(46):                                    # coins and jewels
        p = V((rnd.uniform(-0.15, 0.15), rnd.uniform(-0.08, 0.08), 0.1)); p.z += 0.045 * max(0, 1 - (p.x / 0.17) ** 2 - (p.y / 0.11) ** 2)
        if k % 3: lathe(bm, "gold", [(-0.004, 0.018), (0.004, 0.018)], at=p, sides=12, rot=Matrix.Rotation(rnd.uniform(-0.6, 0.6), 3, "X") @ Matrix.Rotation(rnd.uniform(-0.6, 0.6), 3, "Y"))
        else: jewel(bm, p + V((0, 0, 0.014)), rnd.uniform(0.013, 0.02), rnd.choice(("cloth", "tile_lite", "teal", "leaf")))
    for p in curve([(-0.1, -0.02, 0.15), (-0.08, -0.1, 0.162), (-0.07, -0.142, 0.155), (-0.06, -0.152, 0.09), (-0.01, -0.155, 0.055), (0.04, -0.152, 0.09), (0.05, -0.142, 0.155), (0.06, -0.1, 0.162), (0.09, -0.02, 0.15)], 5): blob(bm, "paper", p, 0.0095, jit=0)
    jewel(bm, V((-0.01, -0.158, 0.035)), 0.016, "cloth")
    return done(bm)

def bottle(bm, x, y, prof, z, stop, s=1.0):
    turned(bm, z, [(h * s, r * s) for h, r in prof], 20, (x, y, 0.02)); H, r = prof[-1][0] * s + 0.02, prof[-1][1] * s
    ring(bm, "gold", [(H - 0.008, r * 0.6), (H - 0.008, r + 0.006), (H + 0.004, r + 0.006), (H + 0.004, r * 0.6)], at=(x, y, 0), sides=20)
    if stop == "drop": turned(bm, "gold", [(H, r * 0.7), (H + 0.015, r * 0.6), (H + 0.04, r * 1.5), (H + 0.085, 0.003)], 16, (x, y, 0))
    elif stop == "ball": blob(bm, "gold", (x, y, H + 0.022), 0.024, jit=0)
    else: lathe(bm, stop, [(H, r * 0.6), (H + 0.03, r * 2.0), (H + 0.07, 0.003)], at=(x, y, 0), sides=6)

def perfume_tray():
    bm = dc.new_mesh(); t = dc.new_mesh()
    lathe(t, "gold", [(0.004, 0.2), (0.008, 0.215), (0.03, 0.235), (0.033, 0.228), (0.019, 0.205), (0.018, 0.2)], sides=56)
    for k in range(28): blob(t, "gold", polar(TAU * k / 28, 0.232, 0.032), 0.009, jit=0)
    rosette(t, "copper", (0, 0, 0.0185), I3, 0.17, petals=14, thick=0.004); dc.add(bm, t, Matrix.Diagonal((1.35, 1, 1, 1)))
    for s in (-1, 1): tube(bm, "gold", [(s * 0.305, -0.07, 0.03), (s * 0.35, -0.04, 0.055), (s * 0.36, 0, 0.06), (s * 0.35, 0.04, 0.055), (s * 0.305, 0.07, 0.03)], 0.009, 8)
    tall = [(0, 0.035), (0.01, 0.042), (0.06, 0.036), (0.12, 0.022), (0.17, 0.014)]; fat = [(0, 0.03), (0.015, 0.055), (0.05, 0.062), (0.085, 0.035), (0.11, 0.016)]; tear = [(0, 0.03), (0.02, 0.048), (0.05, 0.05), (0.1, 0.02), (0.13, 0.013)]
    for x, y, prof, z, stop, s in ((-0.18, 0.04, tall, "glaze", "drop", 1.15), (-0.06, 0.09, fat, "cloth", "ball", 1.1), (0.07, 0.09, tall, "teal", "ball", 1.3), (0.19, 0.02, fat, "glaze", "drop", 1.0), (-0.08, -0.07, tear, "teal", "tile_lite", 0.9), (0.06, -0.06, tear, "cloth", "drop", 0.95)): bottle(bm, x, y, prof, z, stop, s)
    return done(bm)

def fruit_bowl():
    bm = dc.new_mesh(); turned(bm, "gold", [(0, 0.12), (0.015, 0.125), (0.035, 0.07), (0.06, 0.03), (0.09, 0.035)], 32)
    dc.flute(bm, Z["gold"], [(0.08, 0.04, 0), (0.1, 0.12, 0.03), (0.14, 0.2, 0.05), (0.18, 0.24, 0.06), (0.185, 0.23, 0.06), (0.15, 0.18, 0.0), (0.13, 0.12, 0)], 14, sides=84)
    def fruit(p, r, z):
        p = V(p); blob(bm, z, p, r, jit=0.015)
        if z != "cloth":
            leaf(bm, "leaf", p + V((0, 0, r * 0.96)), rnd.uniform(0, 6), 0.06, 0.035, 0.02, 0.02, segs=3, thick=0.003)
            return
        d = V((p.x, p.y, 0.14)).normalized(); e = d.orthogonal().normalized(); f = d.cross(e); q = p + d * r * 0.95        # pomegranate crown
        for k in range(5):
            w = e * math.cos(TAU * k / 5) + f * math.sin(TAU * k / 5)
            tube(bm, "cloth_d", [q, q + d * 0.015 + w * 0.01, q + d * 0.03 + w * 0.02], 0.009, 5, 0.002)
    for k in range(6): fruit(polar(TAU * k / 6, 0.135, 0.2), 0.062, ("orange", "cloth", "yellow")[k % 3])
    fruit((0.05, -0.03, 0.275), 0.062, "cloth"); fruit((-0.055, 0.03, 0.27), 0.058, "orange")
    for k in range(34):                                    # grapes over the rim
        t = k / 34; a = k * 2.4; w = 0.045 * (1 - t) + 0.008
        blob(bm, "glaze" if k % 4 else "tile_lite", (-0.04 + math.cos(a) * w, -0.15 - 0.12 * min(1, t * 1.6) + math.sin(a) * w * 0.6, 0.265 - 0.17 * max(0, t - 0.15) + abs(math.sin(a)) * 0.01), 0.019, jit=0)
    for a in (-1.2, -2.0): leaf(bm, "leaf", (-0.03, -0.13, 0.275), a, 0.1, 0.08, 0.03, 0.04, segs=4, thick=0.004)
    return done(bm)

def ewer():
    bm = dc.new_mesh()
    lathe(bm, "copper", soft([(0, 0.15), (0.02, 0.17), (0.05, 0.22), (0.1, 0.27), (0.12, 0.33), (0.13, 0.335), (0.125, 0.3), (0.09, 0.23), (0.06, 0.16)], 3), sides=56)
    ring(bm, "gold", [(0.12, 0.32), (0.12, 0.345), (0.138, 0.345), (0.138, 0.32)], sides=56); lathe(bm, "tile_lite", [(0.085, 0.2), (0.1, 0.24)], sides=48)
    pos = (0, 0, 0.09)
    turned(bm, "gold", [(0, 0.09), (0.02, 0.095), (0.05, 0.05)], 32, pos)
    dc.flute(bm, Z["copper"], [(h, r, 0.04 if 0.06 < h < 0.24 else 0) for h, r in soft([(0.04, 0.05), (0.09, 0.11), (0.16, 0.13), (0.22, 0.1), (0.28, 0.045)], 3)], 14, sides=84, centre=pos)
    turned(bm, "gold", [(0.27, 0.05), (0.3, 0.035), (0.4, 0.03), (0.44, 0.05), (0.45, 0.055)], 28, pos); turned(bm, "copper", [(0.45, 0.05), (0.48, 0.04), (0.51, 0.01), (0.53, 0.018), (0.55, 0.003)], 20, pos)
    tube(bm, "gold", [(0.1, 0, 0.22), (0.19, 0, 0.27), (0.2, 0, 0.38), (0.25, 0, 0.5), (0.29, 0, 0.51)], 0.028, 12, 0.012)
    tube(bm, "gold", [(-0.04, 0, 0.5), (-0.13, 0, 0.55), (-0.19, 0, 0.46), (-0.17, 0, 0.33), (-0.11, 0, 0.27)], 0.015, 10)
    return done(bm)

# ---------------------------------------------------------------- make
dc.reset_scene()
CARPETS = (("Runner", paint_runner16, lambda: carpet(0.9, 4.0), 0.9, 4.0, 0), ("Rect", paint_rect16, lambda: carpet(1.5, 2.0), 1.5, 2.0, 0),
           ("Round", paint_round16, carpet_round, 1.6, 1.6, 0), ("HalfRound", paint_half, carpet_half, 1.4, 0.7, 0.7),
           ("Stairs", paint_stairs, lambda: stair([0.0, 0.495, 0.99, 1.475], 2.07, 0.0, 3), None, None, None),           # TFD_Stairs_02A
           ("Stairs_Steep", None, lambda: stair([0.0, 0.25, 0.5, 0.75], 1.0, 0.07, 2), None, None, None))                # TFD_Stairs_01A
rugs_, rest_, small_ = [], [], []
for name, paint, make, hx, hy, dy in CARPETS:
    if paint:                                              # both stair carpets share one picture
        mat = dc.extra_material("M_Decor_RedCarpet_" + name, (1, 1, 1, 1))
        tx = mat.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = paint(); bsdf = mat.node_tree.nodes["Principled BSDF"]
        mat.node_tree.links.new(tx.outputs[0], bsdf.inputs["Base Color"]); bsdf.inputs["Roughness"].default_value = 1
    STAIR_UV.clear()
    ob = dc.make_object("RedCarpet_" + name, make(), ZONES, ATLAS, extra=mat); dc.shade(ob, 40)
    uv = ob.data.uv_layers.active.data
    for f in ob.data.polygons:
        if f.material_index != 1: continue
        for li in f.loop_indices:
            v = ob.data.vertices[ob.data.loops[li].vertex_index].co
            uv[li].uv = (min(0.999, max(0.001, (v.x + hx) / (2 * hx))), min(0.999, max(0.001, (v.y + dy + hy) / (2 * hy)))) if hx else STAIR_UV[key(v)]
    rugs_.append(ob)
for name, make, group in (
        ("Vase_Floor_Blue", vase_blue, rest_), ("Vase_Floor_Brass", vase_brass, rest_), ("Urn_Lidded", urn_lidded, rest_), ("Amphora_Stand", amphora, rest_), ("IncenseBurner_Tall", incense_tall, rest_),
        ("Pouf_Red", lambda: pouf("cloth"), rest_), ("Pouf_Blue", lambda: pouf("tile"), rest_), ("SideTable_Octagon", octagon_table, rest_), ("TrayTable_Brass", tray_table, rest_), ("Seat_Palace", seat, rest_), ("FoldingScreen", screen, rest_),
        ("JewelryBox", jewel_box, small_), ("PerfumeTray", perfume_tray, small_), ("Books", books, small_), ("FruitBowl", fruit_bowl, small_), ("Bookstand", bookstand, small_), ("EwerBasin", ewer, small_), ("Hookah", hookah, small_)):
    ob = dc.make_object(name, make(), ZONES, ATLAS); dc.shade(ob, 40); group.append(ob)
for ob in rugs_ + rest_ + small_:                          # check: every closed part faces outward, no unplanned holes
    b = bmesh.new(); b.from_mesh(ob.data); left, flipped, holes = set(b.faces), 0, 0
    while left:
        seed = left.pop(); part, todo = [seed], [seed]
        while todo:
            for e in todo.pop().edges:
                for g in e.link_faces:
                    if g in left: left.discard(g); part.append(g); todo.append(g)
        if any(len(e.link_faces) == 1 for f in part for e in f.edges): holes += 1; continue
        c = part[0].calc_center_median()
        vol = sum((f.verts[0].co - c).dot((f.verts[i].co - c).cross(f.verts[i + 1].co - c)) for f in part for i in range(1, len(f.verts) - 1))
        flipped += vol < -1e-9
    print("CHECK", ob.name, "flipped", flipped, "open", holes); b.free()
dc.export_fbx(rugs_ + rest_ + small_, OUT_FBX)
for group, tag, wide, high in ((rugs_, "Carpets", 13.0, 11.0), (rest_, "Furniture", 4.4, 4.2), (small_, "Small", 2.2, 2.4)):
    for o in list(bpy.data.objects):
        if o.name.split(".")[0] in ("Floor", "Sun", "Cam"): bpy.data.objects.remove(o)
        else: o.hide_render = o not in group
    dc.preview(group, OUT_RENDER + tag + "_blender.jpg", OUT_BLEND, row_width=wide, spacing=0.25 if group is small_ else 0.45, cam_height=high)
    bpy.context.scene.camera.data.lens = 48; bpy.context.scene.view_settings.exposure = 0.8; bpy.ops.render.render(write_still=True)   # closer and brighter
for o in bpy.data.objects: o.hide_render = False
