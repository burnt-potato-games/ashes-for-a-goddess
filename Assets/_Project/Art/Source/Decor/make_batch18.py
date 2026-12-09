# AI-assisted: Claude Code, 09.12.2026, palace decor batch 18 (curtains, braziers, candle stands, hiding spots and story props) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch18.py -- <atlas> <out.fbx> <out.blend> <render prefix>
# Pivot on the floor, front -Y (Unity +Z). Wall pieces: back at y = 0. Fire and the pack's candles are added in Unity (DecorBatch18Builder).
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
def shared(name, end):
    exec(compile(open(os.path.join(HERE, name), encoding="utf-8").read().split("# ---------------------------------------------------------------- " + end)[0], name, "exec"), globals())
shared("make_batch10.py", "build"); shared("make_batch12.py", "pieces")
dc.PALETTE.update({
    "gold": (dc.swatch("metal", 10), 0.12, 0.48), "brass": (dc.swatch("metal", 10), 0.04, 0.34), "iron": (dc.swatch("metal", 2), 0.08, 0.30),
    "wood": (dc.swatch("wood", 2), 0.08, 0.38), "wood2": (dc.swatch("wood", 1), 0.12, 0.45), "walnut": (dc.swatch("wood", 2), 0.22, 0.52),
    "curtain": (dc.swatch("cloth", 9), 0.06, 0.40), "silk_t": (dc.swatch("cloth", 10), 0.20, 0.60), "silk_r": (dc.swatch("cloth", 6), 0.30, 0.70),
    "paper": (dc.swatch("bone", 0), 0.45, 0.70), "ink": (dc.swatch("clay", 6), 0.02, 0.12), "wax": (dc.swatch("bone", 0), 0.55, 0.85),
    "coal": (dc.swatch("stone", 0), 0.0, 0.06), "bread": (dc.swatch("stone", 8), 0.45, 0.85), "cheese": (dc.swatch("bone", 6), 0.45, 0.8),
    "wine": (dc.swatch("cloth", 9), 0.0, 0.12), "hole": (dc.swatch("stone", 0), 0.0, 0.03), "dye": (dc.swatch("cloth", 9), 0.15, 0.45),
})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()}); ZONES[GLOW] = "glow"
rnd = random.Random(18)
def at_(x, y=0, z=0): return Matrix.Translation((x, y, z))
def hoop_(bm, z, h, r, t=0.011, out=0.009): ring(bm, z, [(h - t, r - 0.015), (h - t * 0.8, r + out), (h + t * 0.8, r + out), (h + t, r - 0.015)], sides=40)

def sheet(bm, z, f, nu, nv, th=0.012):
    """Closed cloth: f(u, v) gives the front surface; the back is 'th' behind it."""
    pb, pz = dc.new_part()
    P = [[V(f(i / nu, j / nv)) for i in range(nu + 1)] for j in range(nv + 1)]
    def nrm(i, j):
        du = P[j][min(i + 1, nu)] - P[j][max(i - 1, 0)]; dv = P[min(j + 1, nv)][i] - P[max(j - 1, 0)][i]
        return du.cross(dv).normalized()
    F = [[pb.verts.new(P[j][i]) for i in range(nu + 1)] for j in range(nv + 1)]
    B = [[pb.verts.new(P[j][i] - nrm(i, j) * th) for i in range(nu + 1)] for j in range(nv + 1)]
    for j in range(nv):
        for i in range(nu):
            pb.faces.new((F[j][i], F[j][i + 1], F[j + 1][i + 1], F[j + 1][i])); pb.faces.new((B[j][i], B[j + 1][i], B[j + 1][i + 1], B[j][i + 1]))
    edge = [(0, j) for j in range(nv)] + [(i, nv) for i in range(nu)] + [(nu, j) for j in range(nv, 0, -1)] + [(i, 0) for i in range(nu, 0, -1)]
    for k in range(len(edge)):
        (i0, j0), (i1, j1) = edge[k], edge[(k + 1) % len(edge)]
        pb.faces.new((F[j0][i0], B[j0][i0], B[j1][i1], F[j1][i1]))
    dc._finish_part(bm, pb, pz, Z[z])

def drape(bm, z, x0, x1, top, h, rings, seed, tie=None, side=None, trim="gold", hem=True):
    """Curtain half in the Toon pack's cloth style: small pleats under the rings that merge into a few
    soft, uneven folds lower down, leaning a little; it breaks onto the floor at the bottom.
    tie = (height, pull 0..1) gathers it toward 'side' with a soft bulge above the tie."""
    r = random.Random(seed); w = abs(x1 - x0)
    n2 = max(2.0, w / 0.32) + r.uniform(-0.3, 0.3)
    ph = [r.uniform(0, TAU) for _ in range(3)]
    def f(u, v):
        x = x0 + (x1 - x0) * u; zz = top - h * v
        t = min(1.0, v / 0.32); t = t * t * (3 - 2 * t)
        pleat = 0.05 * (0.5 - 0.5 * math.cos(TAU * rings * u)) ** 0.8
        lean = 0.5 * v
        wave = 0.55 * math.sin(TAU * n2 * u + ph[0] + lean) + 0.3 * math.sin(TAU * n2 * 1.73 * u + ph[1] - lean) + 0.15 * math.sin(TAU * n2 * 2.91 * u + ph[2])
        fold = (0.09 + 0.08 * v) * (0.5 + 0.5 * wave) ** 1.15
        y = -((1 - t) * pleat + t * fold) - 0.02
        if tie:
            th, pull = tie
            k = pull * math.exp(-((zz - th) / (h * 0.36)) ** 2) * min(1, v * 3)
            x += (side - x) * k
            y -= 0.07 * k + 0.07 * math.exp(-((zz - th - 0.3) / 0.22) ** 2) * pull * (0.6 + 0.4 * math.sin(math.pi * u))
            spread = math.exp(-((zz - th) / (h * 0.36)) ** 2)
            y -= 0.03 * spread * (0.5 - 0.5 * math.cos(TAU * 5 * u))
        b = max(0.0, (v - 0.94) / 0.06)
        y -= 0.06 * b * b * (0.6 + 0.4 * math.sin(TAU * 1.3 * u + ph[1]))                     # the hem kicks out where it meets the floor
        zz += 0.012 * b * math.sin(TAU * n2 * u + ph[0])
        return (x, y, zz)
    nu = int(max(28, min(44, w * 48)))
    def piece(zn, u0, u1, v0, v1, nv, warp=1.0):
        sheet(bm, zn, lambda u, v: f(u0 + (u1 - u0) * u, v0 + (v1 - v0) * v ** warp), max(2, round(nu * (u1 - u0))), nv, 0.018)
    hv = 0.93 if hem else 1.0
    if side is None: lo, hi = 0.0, 1.0
    else:
        e = 0.07 / w
        if abs(side - x0) < abs(side - x1): lo, hi = 0.0, 1 - e; piece(trim, 1 - e, 1.0, 0.0, hv, 24, 1.35)
        else: lo, hi = e, 1.0; piece(trim, 0.0, e, 0.0, hv, 24, 1.35)
    piece(z, lo, hi, 0.0, hv, 24, 1.35)
    if hem: piece(trim, 0.0, 1.0, hv, 0.97, 2); piece(z, 0.0, 1.0, 0.97, 1.0, 2)
    return f

def pole(bm, x0, x1, h, y=-0.07, rings=12):
    """Wooden curtain pole with turned knob ends, wall brackets and a ring for every pleat."""
    dc.rod(bm, Z["walnut"], (x0, y, h), (x1, y, h), 0.028, sides=14)
    for x, s in ((x0, -1), (x1, 1)):
        lathe(bm, "walnut", [(0, 0.03), (0.02, 0.045), (0.05, 0.03), (0.09, 0.055), (0.13, 0.04), (0.15, 0.004)], at=(x, y, h), sides=14, rot=Matrix.Rotation(s * math.pi / 2, 3, "Y"))
        ring(bm, "gold", [(0.0, 0.03), (0.0, 0.036), (0.02, 0.036), (0.02, 0.03)], at=(x, y, h), sides=14, rot=Matrix.Rotation(s * math.pi / 2, 3, "Y"))
        bx = x - s * 0.06
        dc.block(bm, Z["walnut"], (bx, y / 2, h + 0.01), (0.04, abs(y), 0.035), bevel=0.01, seed=2)
        dc.block(bm, Z["walnut"], (bx, -0.01, h + 0.01), (0.07, 0.02, 0.12), bevel=0.01, seed=3)
    for k in range(rings + 1):
        x = x0 + 0.04 + (x1 - x0 - 0.08) * k / rings
        loop(bm, "gold", (x, y, h - 0.004), 0.038, 0.008, Matrix.Rotation(math.pi / 2, 3, "Y"))

def tie_band(bm, f, u, v, x):
    """Cloth tieback with a gold cord and one big tassel, wrapped around the gathered curtain."""
    p = V(f(u, v))
    tube(bm, "curtain", [V((x - 0.1, -0.03, p.z + 0.01)), V((x - 0.05, p.y - 0.06, p.z)), V((x + 0.04, p.y - 0.06, p.z - 0.01)), V((x + 0.1, -0.03, p.z))], 0.03, 10)
    tube(bm, "gold", [V((x - 0.1, -0.03, p.z + 0.04)), V((x - 0.05, p.y - 0.085, p.z + 0.03)), V((x + 0.04, p.y - 0.085, p.z + 0.02)), V((x + 0.1, -0.03, p.z + 0.03))], 0.008, 6)
    blob(bm, "gold", (x, p.y - 0.09, p.z - 0.02), 0.025, jit=0)
    tb = dc.new_mesh(); dc.tassel(tb, Z["gold"], Z["curtain"], (0, 0, 0)); dc.add(bm, tb, at_(x, p.y - 0.09, p.z - 0.04) @ Matrix.Scale(2.4, 4))

# ---------------------------------------------------------------- curtains
def curtain_alcove():
    """Closed curtain for an alcove; Sahra hides behind it."""
    bm = dc.new_mesh(); W, H = 0.78, 2.5
    pole(bm, -W - 0.06, W + 0.06, H + 0.04, rings=14)
    drape(bm, "curtain", -W, 0.02, H, H - 0.02, 7, 1, side=-W); drape(bm, "curtain", -0.02, W, H, H - 0.02, 7, 2, side=W)
    return done(bm)

def curtain_doorway():
    """Two halves tied back to the sides; a doorway 1.4 m wide (for the servants' passage)."""
    bm = dc.new_mesh(); W, H = 0.8, 2.5
    pole(bm, -W - 0.06, W + 0.06, H + 0.04, rings=14)
    for s, sd in ((-1, 3), (1, 4)):
        a, b = sorted((s * 0.02, s * W)); f = drape(bm, "curtain", a, b, H, H - 0.02, 7, sd, (1.05, 0.8), s * W)
        tie_band(bm, f, 0.5, (H - 1.05) / (H - 0.02), s * (W - 0.1))
    return done(bm)

def curtain_window():
    """Drapes for a window: a soft swag with a few sagging folds and two tied sides."""
    bm = dc.new_mesh(); W, H = 0.85, 2.3
    pole(bm, -W - 0.06, W + 0.06, H + 0.04, rings=12)
    def swag(u, v):
        x = -W + 2 * W * u; s = math.sin(math.pi * u)
        sag = (0.1 + 0.3 * v) * s ** 1.2
        y = -0.1 - 0.06 * s * v - 0.055 * s * (0.5 - 0.5 * math.cos(TAU * 3 * v)) ** 0.8 - 0.015 * math.sin(TAU * 2.3 * u) * v
        return (x, y, H - 0.02 - 0.06 * v - sag)
    sheet(bm, "silk_t", swag, 40, 12, 0.016)
    sheet(bm, "gold", lambda u, v: tuple(V(swag(u, 0.92 + 0.08 * v)) + V((0, -0.01, 0))), 40, 2, 0.008)
    for s in (-1, 1):
        tail = lambda u, v, s=s: (s * (W - 0.02 - 0.18 * u), -0.1 - 0.02 * math.sin(math.pi * u) - (0.03 + 0.03 * v) * (0.5 - 0.5 * math.cos(TAU * 2.5 * u)) ** 0.8, H - 0.02 - (0.35 + 0.25 * (1 - u)) * v)
        sheet(bm, "silk_t", tail, 20, 12, 0.016)
        sheet(bm, "gold", lambda u, v, s=s: tuple(V(tail(u, 0.94 + 0.06 * v)) + V((0, -0.008, 0))), 20, 2, 0.008)
    for s, sd in ((-1, 5), (1, 6)):
        a, b = sorted((s * 0.3, s * W)); f = drape(bm, "curtain", a, b, H, H - 0.02, 5, sd, (0.95, 0.65), s * W)
        tie_band(bm, f, 0.5, (H - 0.95) / (H - 0.02), s * (W - 0.12))
    return done(bm)

# ---------------------------------------------------------------- fire
def coals(bm, h, r, n=26):
    lathe(bm, "coal", [(h - 0.03, r * 0.95), (h + 0.01, r * 0.9), (h + 0.03, 0.002)], sides=24)
    for k in range(n):
        a, d = rnd.uniform(0, TAU), r * math.sqrt(rnd.random()) * 0.8; c = polar(a, d, h + 0.02 + 0.04 * (1 - d / r))
        pb, pz = dc.new_part(); bmesh.ops.create_icosphere(pb, subdivisions=1, radius=rnd.uniform(0.025, 0.045))
        for v in pb.verts: v.co = V((v.co.x * 1.2, v.co.y, v.co.z * 0.7)) + c
        dc._finish_part(bm, pb, pz, GLOW if k % 3 else Z["coal"])

def brazier():
    bm = dc.new_mesh()
    for k in range(3):
        a = TAU * k / 3 + 0.5
        tube(bm, "iron", [polar(a, 0.1, 0.55), polar(a, 0.2, 0.42), polar(a, 0.26, 0.16), polar(a, 0.3, 0.02), polar(a, 0.36, 0.03)], 0.022, 8, 0.016)
        spiral(bm, "gold", polar(a, 0.22, 0.32), V((math.cos(a), math.sin(a), 0)), 0.05, 0.008); blob(bm, "gold", polar(a, 0.36, 0.035), 0.03, jit=0)
    ring(bm, "iron", [(0.25, 0.17), (0.25, 0.2), (0.28, 0.2), (0.28, 0.17)], sides=32)
    turned_ = [(0.5, 0.06), (0.53, 0.18), (0.6, 0.3), (0.7, 0.36), (0.74, 0.37), (0.75, 0.33), (0.67, 0.27)]
    lathe(bm, "brass", turned_, sides=48); hoop_(bm, "gold", 0.71, 0.36, 0.014, 0.012)
    for k in range(12): m = rz(TAU * k / 12); rosette(bm, "gold", m @ V((0, -0.3, 0.6)), m.to_3x3() @ Matrix.Rotation(-0.5, 3, "X") @ FACE, 0.035, petals=6, thick=0.008)
    for k in range(4): a = TAU * k / 4; tube(bm, "gold", [polar(a, 0.36, 0.73), polar(a, 0.44, 0.76), polar(a, 0.45, 0.68), polar(a, 0.4, 0.65)], 0.012, 8)
    coals(bm, 0.7, 0.3)
    return done(bm)

def fire_bowl_wall():
    bm = dc.new_mesh()
    dc.prism(bm, Z["iron"], dc.arch_outline(0.08, 0.6, 0.95, 1.08), -0.02, 0.0)
    for h in (0.66, 0.98): dc.dome(bm, Z["gold"], (0, -0.022, h), (0, -1, 0), 0.016, 0.012, sides=10)
    tube(bm, "iron", [(0, -0.02, 0.7), (0, -0.12, 0.74), (0, -0.2, 0.86), (0, -0.25, 1.0)], 0.02, 8); tube(bm, "iron", [(0, -0.02, 1.02), (0, -0.14, 1.04), (0, -0.25, 1.04)], 0.016, 8)
    spiral(bm, "gold", (0, -0.07, 0.86), V((0, -1, 0)), 0.045, 0.008)
    lathe(bm, "brass", [(0.95, 0.02), (0.98, 0.1), (1.04, 0.17), (1.09, 0.2), (1.1, 0.17), (1.06, 0.15)], at=(0, -0.27, 0), sides=36)
    ring(bm, "gold", [(1.08, 0.18), (1.08, 0.215), (1.105, 0.215), (1.105, 0.18)], at=(0, -0.27, 0), sides=36)
    pb = dc.new_mesh(); coals(pb, 1.07, 0.16, 12); dc.add(bm, pb, at_(0, -0.27, 0))
    return done(bm)

# ---------------------------------------------------------------- guard post and the king's desk
def paper(bm, x, z, w, h, a, y=-0.048, col="paper"):
    m = at_(x, y, z) @ Matrix.Rotation(a, 4, "Y")
    dc.block(bm, Z[col], (0, 0, 0), (w, 0.008, h), bevel=0.003, seed=3, matrix=m)
    for k in range(int(h / 0.035) - 1): dc.box(bm, Z["ink"], (-w * 0.05, -0.006, h / 2 - 0.04 - k * 0.032), (w * (0.7 if k % 3 else 0.45), 0.003, 0.009), matrix=m)
    dc.lathe(bm, Z["iron"], m @ V((0, -0.006, h / 2 - 0.022)), [(0, 0.014), (0.016, 0.008)], sides=10, matrix=Matrix.Rotation(math.pi / 2, 3, "X"))

def duty_board():
    """Guards' duty board on the wall: a carved crest, notices, a map string, a knife and a key ring."""
    bm = dc.new_mesh(); W, z0, z1 = 0.55, 0.9, 1.65
    dc.block(bm, Z["wood"], (0, -0.02, (z0 + z1) / 2), (2 * W, 0.04, z1 - z0), bevel=0.012, seed=1)
    for z in (z0, z1): dc.block(bm, Z["wood2"], (0, -0.045, z), (2 * W + 0.1, 0.06, 0.08), bevel=0.02, seed=2)
    for x in (-W, W): dc.block(bm, Z["wood2"], (x, -0.045, (z0 + z1) / 2), (0.08, 0.06, z1 - z0 + 0.04), bevel=0.02, seed=5)
    for sx in (-1, 1):
        for z in (z0, z1):
            dc.box(bm, Z["iron"], (sx * W, -0.078, z), (0.13, 0.012, 0.11), bevel=0.01)
            for d in (-0.035, 0.035): dc.dome(bm, Z["gold"], (sx * W + d, -0.084, z + d * 0.6), (0, -1, 0), 0.012, 0.009, sides=8)
    dc.prism(bm, Z["wood2"], dc.arch_outline(0.3, z1 + 0.03, z1 + 0.13, z1 + 0.3), -0.07, -0.01)
    dc.prism(bm, Z["tile"], dc.arch_outline(0.22, z1 + 0.05, z1 + 0.13, z1 + 0.25), -0.08, -0.06)
    rosette(bm, "gold", (0, -0.085, z1 + 0.14), FACE, 0.07, petals=8, thick=0.014)
    paper(bm, -0.3, 1.36, 0.3, 0.38, 0.04); paper(bm, 0.05, 1.4, 0.24, 0.3, -0.06); paper(bm, 0.32, 1.22, 0.26, 0.22, 0.1, col="cheese"); paper(bm, -0.05, 1.08, 0.22, 0.2, 0.08)
    tube(bm, "dye", [(-0.3, -0.045, 1.5), (0.05, -0.045, 1.53), (0.3, -0.05, 1.31)], 0.006, 6, smooth=False)
    m = at_(0.33, -0.05, 1.05) @ Matrix.Rotation(0.6, 4, "Y")
    dc.block(bm, Z["steel"], (0, -0.012, 0.06), (0.04, 0.012, 0.16), bevel=0.004, seed=1, matrix=m); dc.box(bm, Z["gold"], (0, -0.02, -0.025), (0.09, 0.025, 0.025), bevel=0.008, matrix=m)
    dc.block(bm, Z["leather"], (0, -0.02, -0.08), (0.035, 0.035, 0.1), bevel=0.01, seed=2, matrix=m); blob(bm, "gold", m @ V((0, -0.02, -0.14)), 0.022, jit=0)
    for x in (-0.38, -0.2): dc.rod(bm, Z["iron"], (x, -0.04, 0.97), (x, -0.12, 0.99), 0.012, sides=8); blob(bm, "iron", (x, -0.12, 0.99), 0.016, jit=0)
    loop(bm, "iron", (-0.38, -0.11, 0.92), 0.05, 0.008, Matrix.Rotation(0.2, 3, "Z"))
    for k, a in enumerate((-0.4, 0.1, 0.5)):
        mk = at_(-0.38 + 0.03 * math.sin(a), -0.11, 0.86) @ Matrix.Rotation(a, 4, "Y")
        dc.rod(bm, Z["brass"], mk @ V((0, 0, 0)), mk @ V((0, 0, -0.1)), 0.008, sides=6); dc.box(bm, Z["brass"], (0.015, 0, -0.09), (0.03, 0.01, 0.02), matrix=mk)
        loop(bm, "brass", mk @ V((0, 0, 0.012)), 0.016, 0.006, Matrix.Rotation(a, 3, "Y"))
    return done(bm)

def guard_bench():
    """Heavy guard bench with iron straps, a rolled blanket and a helmet."""
    bm = dc.new_mesh(); L, H = 0.8, 0.46
    dc.block(bm, Z["wood2"], (0, 0, H - 0.04), (2 * L, 0.4, 0.08), bevel=0.02, chips=3, seed=1)
    for sx in (-1, 1):
        x = sx * (L - 0.14)
        dc.block(bm, Z["wood"], (x, 0, (H - 0.08) / 2), (0.12, 0.34, H - 0.08), bevel=0.02, chips=2, seed=2 + sx)
        dc.box(bm, Z["iron"], (x, 0, H - 0.04), (0.06, 0.42, 0.09), bevel=0.01)
        for y in (-0.21, 0.21): dc.dome(bm, Z["gold"], (x, y * 1.03, H - 0.04), (0, y / abs(y), 0), 0.016, 0.01, sides=8)
        dc.box(bm, Z["iron"], (x, 0, 0.03), (0.15, 0.37, 0.05), bevel=0.01)
    dc.block(bm, Z["wood"], (0, 0, 0.14), (2 * L - 0.3, 0.07, 0.07), bevel=0.015, seed=7)
    tube(bm, "curtain", [(-0.55, -0.08, H + 0.08), (-0.55, 0.0, H + 0.085), (-0.55, 0.08, H + 0.08)], 0.07, 14, smooth=False)
    for y in (-0.06, 0.06): ring(bm, "leather", [(H + 0.005, 0.07), (H + 0.005, 0.076), (H + 0.02, 0.076)], at=(-0.55, y, 0), sides=3)
    for d in (-0.05, 0.05): dc.box(bm, Z["leather"], (-0.55 + d, 0, H + 0.08), (0.018, 0.17, 0.15), bevel=0.006)
    lathe(bm, "steel", [(0, 0.13), (0.03, 0.135), (0.1, 0.12), (0.16, 0.08), (0.2, 0.03), (0.215, 0.0)], at=(0.45, 0.02, H), sides=28)
    ring(bm, "gold", [(H + 0.01, 0.13), (H + 0.01, 0.142), (H + 0.04, 0.142), (H + 0.04, 0.13)], at=(0.45, 0.02, 0), sides=28)
    blob(bm, "gold", (0.45, 0.02, H + 0.22), 0.025, jit=0); dc.box(bm, Z["steel"], (0.45, -0.13, H + 0.07), (0.03, 0.02, 0.12), bevel=0.008)
    return done(bm)

def die(bm, c, s, rot):
    m = at_(*c) @ rot.to_4x4(); dc.block(bm, Z["cream_tile"], (0, 0, 0), (s, s, s), bevel=s * 0.18, seed=1, matrix=m)
    for face, pips in ((V((0, 0, 1)), [(0, 0)]), (V((0, -1, 0)), [(-0.25, -0.25), (0.25, 0.25)]), (V((1, 0, 0)), [(-0.25, -0.25), (0, 0), (0.25, 0.25)])):
        e = face.orthogonal().normalized(); g = face.cross(e)
        for u, v in pips: dc.dome(bm, Z["ink"], m @ (face * s / 2 + (e * u + g * v) * s), m.to_3x3() @ face, s * 0.12, s * 0.03, sides=6)

def guard_meal():
    """Half-eaten meal and dice on a wooden tray (put it on the bench or a table)."""
    bm = dc.new_mesh()
    dc.block(bm, Z["wood2"], (0, 0, 0.015), (0.56, 0.38, 0.03), bevel=0.01, seed=2)
    for s in (-1, 1): dc.box(bm, Z["wood2"], (s * 0.28, 0, 0.04), (0.03, 0.38, 0.05), bevel=0.01); dc.box(bm, Z["wood2"], (0, s * 0.19, 0.035), (0.56, 0.025, 0.04), bevel=0.008)
    lathe(bm, "clay_soft", [(0.03, 0.07), (0.034, 0.11), (0.05, 0.12), (0.052, 0.1), (0.04, 0.09)], at=(-0.12, 0.03, 0), sides=28)
    bread = dc.new_mesh(); blob(bread, "bread", (0, 0, 0), 0.08, 0.55, 0.04); bmesh.ops.bisect_plane(bread, geom=list(bread.verts) + list(bread.edges) + list(bread.faces), plane_co=(0.035, 0, 0), plane_no=(1, 0, 0), clear_outer=True)
    e = [g for g in bread.edges if g.is_boundary]; bmesh.ops.contextual_create(bread, geom=e); dc.add(bm, bread, at_(-0.13, 0.03, 0.085) @ rz(0.6))
    dc.prism(bm, Z["cheese"], [(-0.05, 0.03), (0.05, 0.03), (0.0, 0.1)], -0.03, 0.03, matrix=at_(-0.06, -0.08, 0) @ rz(0.3))
    for k in range(5): blob(bm, "wine", (0.0 + 0.025 * (k % 3), -0.09 + 0.022 * (k // 3), 0.045 + 0.02 * (k // 3)), 0.016, jit=0)
    blob(bm, "dye", (-0.22, -0.11, 0.07), 0.04, jit=0.03); dc.rod(bm, Z["wood"], (-0.22, -0.11, 0.1), (-0.215, -0.11, 0.125), 0.005, sides=5)
    lathe(bm, "brass", [(0, 0.035), (0.008, 0.04), (0.09, 0.045), (0.1, 0.05), (0.1, 0.044), (0.02, 0.036)], at=(0.12, 0.09, 0.03), sides=24); lathe(bm, "wine", [(0.08, 0.04), (0.082, 0.0)], at=(0.12, 0.09, 0.03), sides=24)
    lathe(bm, "clay", [(0, 0.05), (0.02, 0.07), (0.1, 0.075), (0.15, 0.04), (0.19, 0.03), (0.21, 0.04)], at=(0.2, -0.02, 0.03), sides=24)
    tube(bm, "clay", [(0.2, 0.01, 0.21), (0.2, 0.07, 0.19), (0.2, 0.075, 0.11)], 0.01, 8)
    die(bm, (0.08, -0.1, 0.05), 0.035, Matrix.Rotation(0.3, 3, "Z")); die(bm, (0.13, -0.13, 0.05), 0.035, Matrix.Rotation(-0.7, 3, "Z"))
    for k in range(5): blob(bm, "bread", (rnd.uniform(-0.2, 0.0), rnd.uniform(-0.12, 0.12), 0.035), 0.01, jit=0.2)
    return done(bm)

def letters_set():
    """The king's letters: a pile, an open letter, a sealed one, a scroll with a ribbon, inkwell, quill and seal."""
    bm = dc.new_mesh()
    for k in range(5): dc.block(bm, Z["paper"], (0, 0, 0), (0.2, 0.26, 0.008), bevel=0.003, seed=k, matrix=at_(-0.12 + rnd.uniform(-0.01, 0.01), 0.04, 0.005 + k * 0.009) @ rz(rnd.uniform(-0.2, 0.2)))
    m = at_(0.1, -0.02, 0.004) @ rz(-0.25)
    dc.block(bm, Z["paper"], (0, 0, 0), (0.2, 0.27, 0.008), bevel=0.003, seed=9, matrix=m)
    for k in range(7): dc.box(bm, Z["ink"], (-0.01, 0.1 - k * 0.03, 0.004), (0.15 if k % 3 else 0.1, 0.01, 0.003), matrix=m)
    dc.block(bm, Z["paper"], (0, 0, 0), (0.16, 0.1, 0.014), bevel=0.004, seed=4, matrix=at_(-0.08, -0.14, 0.008) @ rz(0.4)); dc.lathe(bm, Z["dye"], (-0.08, -0.14, 0.014), [(0, 0.024), (0.008, 0.02), (0.012, 0.004)], sides=12)
    rot = Matrix.Rotation(math.pi / 2, 3, "Y") @ Matrix.Rotation(0.3, 3, "X")
    lathe(bm, "paper", [(-0.13, 0.0), (-0.13, 0.025), (0.13, 0.025), (0.13, 0.0)], at=(-0.03, 0.2, 0.025), sides=16, rot=Matrix.Rotation(0.3, 3, "Z") @ Matrix.Rotation(math.pi / 2, 3, "Y"))
    for d in (-0.15, 0.15): lathe(bm, "gold", [(d - 0.012, 0.012), (d - 0.012, 0.018), (d + 0.012, 0.018), (d + 0.012, 0.012)], at=(-0.03, 0.2, 0.025), sides=10, rot=Matrix.Rotation(0.3, 3, "Z") @ Matrix.Rotation(math.pi / 2, 3, "Y"))
    ring(bm, "dye", [(-0.012, 0.026), (-0.012, 0.03), (0.012, 0.03), (0.012, 0.026)], at=(-0.03, 0.2, 0.025), sides=16, rot=Matrix.Rotation(0.3, 3, "Z") @ Matrix.Rotation(math.pi / 2, 3, "Y"))
    lathe(bm, "ink", [(0, 0.04), (0.035, 0.045), (0.055, 0.022), (0.068, 0.026)], at=(0.24, 0.12, 0), sides=20); ring(bm, "gold", [(0.0, 0.042), (0.0, 0.05), (0.012, 0.05), (0.012, 0.042)], at=(0.24, 0.12, 0), sides=20)
    q = [V((0.24, 0.12, 0.05)), V((0.27, 0.15, 0.15)), V((0.32, 0.2, 0.27))]; tube(bm, "paper", q, 0.004, 6, smooth=False)
    for k in range(12):
        t = 0.25 + 0.7 * k / 11; p = q[1].lerp(q[2], t) if t > 0.5 else q[0].lerp(q[1], t * 2); w = 0.026 * math.sin(math.pi * t)
        dc.box(bm, Z["paper"], p, (0.006, 2 * w + 0.006, 0.014), rot=V((0.05, 0.05, 0.12)).to_track_quat("Z", "Y").to_matrix())
    lathe(bm, "gold", [(0, 0.022), (0.014, 0.018), (0.05, 0.01), (0.075, 0.018), (0.09, 0.004)], at=(-0.26, -0.12, 0), sides=14)
    return done(bm)

def kings_desk():
    """Vashir's writing desk with his letters on top."""
    bm = dc.new_mesh(); W, D, H = 0.75, 0.38, 0.76
    dc.block(bm, Z["walnut"], (0, 0, H - 0.03), (2 * W, 2 * D, 0.06), bevel=0.018, seed=1)
    for s in (-1, 1): dc.box(bm, Z["gold"], (0, s * (D + 0.004), H - 0.03), (2 * W + 0.01, 0.014, 0.035), bevel=0.005); dc.box(bm, Z["gold"], (s * (W + 0.004), 0, H - 0.03), (0.014, 2 * D + 0.01, 0.035), bevel=0.005)
    dc.block(bm, Z["walnut"], (0, 0, H - 0.13), (2 * W - 0.12, 2 * D - 0.12, 0.14), bevel=0.012, seed=2)
    for x in (-0.42, 0, 0.42):
        dc.block(bm, Z["wood2"], (x, -D + 0.05, H - 0.13), (0.34, 0.02, 0.1), bevel=0.01, seed=3); rosette(bm, "gold", (x, -D + 0.035, H - 0.13), FACE, 0.03, petals=6, thick=0.01)
    dc.prism(bm, Z["walnut"], [(-W + 0.06, H - 0.26), (0, H - 0.3), (W - 0.06, H - 0.26), (W - 0.06, H - 0.2), (-W + 0.06, H - 0.2)], -D + 0.06, -D + 0.08)
    for sx in (-1, 1):
        for sy in (-1, 1):
            at = (sx * (W - 0.08), sy * (D - 0.08), 0)
            lathe(bm, "walnut", [(0, 0.04), (0.04, 0.05), (0.1, 0.03), (0.26, 0.05), (0.4, 0.03), (0.5, 0.045), (H - 0.2, 0.045)], at=at, sides=16)
            ring(bm, "gold", [(0.24, 0.045), (0.24, 0.056), (0.28, 0.056), (0.28, 0.045)], at=at, sides=16); blob(bm, "gold", V(at) + V((0, 0, 0.02)), 0.05, 0.6, jit=0)
    for sy in (-1, 1): dc.block(bm, Z["walnut"], (0, sy * (D - 0.08), 0.16), (2 * W - 0.16, 0.04, 0.04), bevel=0.01, seed=4)
    dc.prism(bm, Z["walnut"], dc.arch_outline(W * 0.75, H, H + 0.16, H + 0.32), D - 0.1, D - 0.04)
    dc.prism(bm, Z["tile"], dc.arch_outline(W * 0.62, H + 0.02, H + 0.15, H + 0.27), D - 0.105, D - 0.1)
    rosette(bm, "gold", (0, D - 0.11, H + 0.14), FACE, 0.07, petals=8, thick=0.014)
    for x in (-0.38, -0.2, 0.2, 0.38): dc.box(bm, Z["paper"], (x, D - 0.13, H + 0.05), (0.08, 0.05, 0.1 if x < 0 else 0.07), bevel=0.004)
    lt = letters_set(); dc.add(bm, lt, at_(0.05, -0.08, H))
    return done(bm)

# ---------------------------------------------------------------- dancers' quarters
def costume_chest():
    """Open chest with silk costumes spilling out (a hiding place)."""
    bm = dc.new_mesh(); X, Y, H = 0.45, 0.28, 0.42
    hollow(bm, "wood2", rect(X, Y), rect(X - 0.03, Y - 0.03), 0.04, H, 0.1)
    for z in (0.08, H - 0.02):
        for s in (-1, 1): dc.box(bm, Z["gold"], (0, s * Y, z), (2 * X + 0.02, 0.02, 0.03), bevel=0.006); dc.box(bm, Z["gold"], (s * X, 0, z), (0.02, 2 * Y + 0.02, 0.03), bevel=0.006)
    for sx in (-1, 1):
        for sy in (-1, 1): blob(bm, "gold", (sx * X, sy * Y, 0.03), 0.03, jit=0)
    for m, w, d in ((rz(0), X, Y), (rz(math.pi), X, Y)):
        for x in (-0.25, 0, 0.25): dc.prism(bm, Z["tile"], dc.arch_outline(0.08, 0.12, 0.25, 0.34), -d - 0.008, -d + 0.01, matrix=m @ at_(x)); rosette(bm, "cream_tile", m @ V((x, -d - 0.01, 0.22)), m.to_3x3() @ FACE, 0.04, thick=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            for z in (0.12, H - 0.06): dc.box(bm, Z["gold"], (sx * (X + 0.006), sy * (Y + 0.006), z), (0.07, 0.07, 0.1), bevel=0.012)
            dc.lathe(bm, Z["gold"], (sx * (X - 0.04), sy * (Y - 0.04), 0), [(0, 0.035), (0.02, 0.045), (0.04, 0.03), (0.045, 0.0)], sides=12)
    dc.prism(bm, Z["gold"], dc.arch_outline(0.07, H - 0.16, H - 0.06, H + 0.0), -Y - 0.03, -Y - 0.008); dc.dome(bm, Z["ink"], (0, -Y - 0.032, H - 0.11), (0, -1, 0), 0.014, 0.006, sides=8)
    for k in range(9): blob(bm, "gold", (-X + 0.1 + k * (2 * X - 0.2) / 8, -Y - 0.012, 0.08), 0.011, jit=0)
    lid = at_(0, Y, H) @ rx_(-1.95) @ at_(0, -Y, 0)
    dc.block(bm, Z["wood2"], (0, 0, 0.03), (2 * X + 0.03, 2 * Y + 0.03, 0.06), bevel=0.012, seed=2, matrix=lid); dc.box(bm, Z["gold"], (0, 0, 0.05), (2 * X + 0.04, 0.03, 0.03), matrix=lid)
    for x in (-X * 0.6, X * 0.6): dc.box(bm, Z["gold"], (x, 0, 0.05), (0.04, 2 * Y + 0.05, 0.03), matrix=lid)
    rosette(bm, "gold", lid @ V((0, 0, 0.065)), lid.to_3x3() @ Matrix.Identity(3), 0.07, petals=8, thick=0.012)
    sheet(bm, "silk_r", lambda u, v: (-0.35 + 0.4 * u, -Y - 0.02 - 0.12 * v * v + 0.015 * math.sin(9 * u), H + 0.06 - (H - 0.01) * v * v + 0.03 * math.sin(6 * u + v * 4)), 18, 12, 0.008)
    sheet(bm, "silk_t", lambda u, v: (0.05 + 0.32 * u + 0.05 * v, -Y + 0.1 - (0.3 * v if v > 0.5 else 0.15 * v), H + 0.04 - 0.26 * max(0, v - 0.45) ** 1.3 + 0.02 * math.sin(8 * u)), 16, 10, 0.008)
    sheet(bm, "curtain", lambda u, v: (-X + 0.05 + (2 * X - 0.1) * u, -Y + 0.05 + (2 * Y - 0.1) * v, H - 0.02 + 0.03 * math.sin(5 * u) * math.sin(4 * v)), 14, 8, 0.01)
    for k in range(12): blob(bm, "gold", (-0.3 + 0.05 * k, -Y - 0.02 - 0.06 * math.sin(k * 0.3), H - 0.06 - 0.12 * math.sin(k * 0.26)), 0.01, jit=0)
    return done(bm)

def rx_(a): return Matrix.Rotation(a, 4, "X")

def loose_tile():
    """Floor tile lifted at one side, with a dark gap under it (a hiding place). Put it 0.04 m into the floor."""
    bm = dc.new_mesh(); S = 0.3
    hollow(bm, "stone_dim", rect(S + 0.01, S + 0.01), rect(S - 0.01, S - 0.01), 0.0, 0.04, 0.005); dc.prism_z(bm, Z["hole"], rect(S - 0.01, S - 0.01), 0.0, 0.006)
    dc.block(bm, Z["stone"], (0, 0, 0.0), (2 * S - 0.03, 2 * S - 0.03, 0.05), bevel=0.012, chips=2, seed=4, matrix=at_(0, -S + 0.02, 0.045) @ rx_(0.22) @ at_(0, S - 0.02, 0))
    rosette(bm, "stone_rim", at_(0, -S + 0.02, 0.045) @ rx_(0.22) @ V((0, S - 0.02, 0.026)), rx_(0.22).to_3x3(), 0.14, thick=0.008)
    dc.crack(bm, Z["crack"], [V((-S, 0.1, 0.042)), V((-S - 0.08, 0.13, 0.042)), V((-S - 0.15, 0.08, 0.042))], 0.012, (0, 0, 1))
    return done(bm)

# ---------------------------------------------------------------- story clues
def scarf():
    bm = dc.new_mesh()
    f = lambda u, v: (-0.5 + 1.0 * u, -0.14 + 0.28 * v + 0.12 * math.sin(3 * u), 0.008 + 0.025 * max(0, math.sin(7 * u + 1)) * math.sin(math.pi * v) + 0.012 * math.sin(11 * u) ** 2)
    sheet(bm, "silk_r", f, 40, 8, 0.012)
    for v0 in (0.0, 0.88): sheet(bm, "gold", (lambda a: lambda u, v: tuple(V(f(u, a + 0.12 * v)) + V((0, 0, 0.004))))(v0), 40, 1, 0.006)
    for s in (0, 1):
        for k in range(7): u = s; v = (k + 0.5) / 7; p = V(f(u, v)); tube(bm, "gold", [p, p + V(((-1 if s == 0 else 1) * 0.06, 0.01 * math.sin(k), -p.z + 0.004))], 0.007, 5, 0.004, smooth=False)
    for k in range(18): u = (k + 0.5) / 18; blob(bm, "gold", V(f(u, 0.12)) + V((0, 0, 0.004)), 0.006, jit=0)
    return done(bm)

def dance_shoe():
    """A dancer's slipper with a curled toe."""
    bm = dc.new_mesh(); L = 0.26
    out = [(math.cos(a) * L / 2 * (1.05 if math.cos(a) < 0 else 1.0), math.sin(a) * 0.045 * (1 - 0.3 * max(0, math.cos(a)))) for a in (TAU * k / 24 for k in range(24))]
    dc.prism_z(bm, Z["leather"], [(y, x) for x, y in out], 0.0, 0.012)
    up = dc.new_mesh(); blob(up, "silk_r", (0, 0, 0), 1.0, jit=0); bmesh.ops.bisect_plane(up, geom=list(up.verts) + list(up.edges) + list(up.faces), plane_co=(0, 0, 0), plane_no=(0, 0, -1), clear_outer=True)
    bmesh.ops.contextual_create(up, geom=[e for e in up.edges if e.is_boundary]); dc.add(bm, up, at_(0, -0.03, 0.01) @ Matrix.Diagonal((0.045, 0.1, 0.05, 1)))
    lathe(bm, "dye", [(-0.002, 0.032), (0.012, 0.035), (0.02, 0.03)], at=(0, 0.06, 0.012), sides=20)
    tube(bm, "silk_r", [(0, -0.12, 0.02), (0, -0.15, 0.04), (0, -0.155, 0.07), (0, -0.135, 0.075)], 0.014, 8, 0.004); blob(bm, "gold", (0, -0.135, 0.075), 0.012, jit=0)
    for k in range(5): blob(bm, "gold", (0.0, -0.08 + k * 0.02, 0.056 - abs(k - 2) * 0.004), 0.007, jit=0)
    return done(bm)

def guard_cup():
    """A knocked-over cup with spilt wine."""
    bm = dc.new_mesh()
    lathe(bm, "brass", [(0, 0.03), (0.005, 0.034), (0.07, 0.04), (0.085, 0.043), (0.085, 0.038), (0.012, 0.03)], at=(0.0, 0, 0.043), sides=24, rot=Matrix.Rotation(math.pi / 2, 3, "Y"))
    ring(bm, "gold", [(0.06, 0.044), (0.06, 0.05), (0.075, 0.05), (0.075, 0.044)], at=(0.0, 0, 0.043), sides=24, rot=Matrix.Rotation(math.pi / 2, 3, "Y"))
    out = [(math.cos(a) * (0.11 + 0.02 * math.sin(5 * a)), math.sin(a) * (0.07 + 0.015 * math.sin(3 * a + 1))) for a in (TAU * k / 28 for k in range(28))]
    dc.prism_z(bm, Z["wine"], [(x + 0.17, y) for x, y in out], 0.0, 0.006)
    for k in range(4): blob(bm, "wine", (0.3 + 0.03 * k, 0.02 * math.sin(k * 2), 0.003), 0.015 - 0.002 * k, 0.3, jit=0)
    return done(bm, True)

# ---------------------------------------------------------------- make
dc.reset_scene()
glow = dc.extra_material("M_Decor_LanternGlow", (1, 0.55, 0.2, 1), emission=3.0)
made = []
for name, make in (("Curtain_Alcove", curtain_alcove), ("Curtain_Doorway", curtain_doorway), ("Curtain_Window", curtain_window), ("Brazier_Standing", brazier), ("FireBowl_Wall", fire_bowl_wall),
                   ("DutyBoard_Wall", duty_board), ("GuardBench", guard_bench), ("GuardMeal", guard_meal), ("KingsDesk", kings_desk),
                   ("KingsLetters", letters_set), ("CostumeChest", costume_chest), ("LooseTile", loose_tile), ("Clue_Scarf", scarf), ("Clue_DanceShoe", dance_shoe), ("Clue_SpiltCup", guard_cup)):
    ob = dc.make_object(name, make(), ZONES, ATLAS, extra=glow); dc.shade(ob, 40); made.append(ob)
dc.export_fbx(made, OUT_FBX)
groups = ((made[:3], "Curtains", 8.0, 3.4), (made[3:9], "Fire_Guards_King", 5.0, 2.6), (made[9:], "Story", 3.0, 1.6))
for group, tag, wide, high in groups:
    for o in list(bpy.data.objects):
        if o.name.split(".")[0] in ("Floor", "Sun", "Cam"): bpy.data.objects.remove(o)
        else: o.hide_render = o not in group
    dc.preview(group, OUT_RENDER + tag + "_blender.jpg", OUT_BLEND, row_width=wide, spacing=0.3, cam_height=high)
    bpy.context.scene.camera.data.lens = 40; bpy.context.scene.camera.rotation_euler.z += 0.0; bpy.context.scene.view_settings.exposure = 0.8; bpy.ops.render.render(write_still=True)
for o in bpy.data.objects: o.hide_render = False
