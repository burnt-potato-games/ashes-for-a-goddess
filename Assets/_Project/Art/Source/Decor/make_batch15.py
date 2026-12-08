# AI-assisted: Claude Code, 08.12.2026, the carriage Sahra arrives in (decor batch 15) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch15.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Drives toward -Y (Unity +Z), pivot on the ground under the middle of the body. "Carriage_Wheel" turns round X, hub at 0; the builder adds four.
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
def shared(name, end):                                     # helpers of earlier batches, without building them
    exec(compile(open(os.path.join(HERE, name), encoding="utf-8").read().split("# ---------------------------------------------------------------- " + end)[0], name, "exec"), globals())
shared("make_batch11.py", "women"); shared("make_batch10.py", "build"); ell, limb, carve = globals()["ell"], globals()["limb"], globals()["carve"]; shared("make_batch12.py", "pieces")
dc.PALETTE.update({
    "body":    (dc.swatch("wood", 1), 0.10, 0.42),
    "wood":    (dc.swatch("wood", 2), 0.08, 0.38),
    "plank":   (dc.swatch("wood", 2), 0.22, 0.50),
    "dark":    (dc.swatch("wood", 2), 0.0, 0.08),
    "gold":    (dc.swatch("metal", 10), 0.15, 0.52),
    "cloth":   (dc.swatch("cloth", 9), 0.10, 0.42),
    "cloth2":  (dc.swatch("bone", 0), 0.30, 0.55),
    "fur_a":   (dc.swatch("stone", 1), 0.16, 0.42),
    "fur_b":   (dc.swatch("stone", 0), 0.24, 0.46),
    "hair":    (dc.swatch("wood", 2), 0.06, 0.26),
    "curtain": (dc.swatch("cloth", 9), 0.04, 0.26),
})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()}); ZONES[GLOW] = "glow"
rnd = random.Random(15)
R_BIG = 0.62
AXIS_X = Matrix.Rotation(math.pi / 2, 3, "Y")

def wheel():
    """Twelve-spoke wheel, radius 0.62, with a carved rim and gold hub; the outside is +X."""
    bm = dc.new_mesh(); R = R_BIG
    ring(bm, "wood", [(-0.04, R - 0.1), (-0.045, R - 0.05), (-0.04, R - 0.015), (0.04, R - 0.015), (0.045, R - 0.05), (0.04, R - 0.1)], sides=48, rot=AXIS_X)
    ring(bm, "iron", [(-0.036, R - 0.02), (-0.036, R), (0.036, R), (0.036, R - 0.02)], sides=48, rot=AXIS_X)
    for s in (-1, 1): ring(bm, "gold", [(s * 0.04, R - 0.062), (s * 0.052, R - 0.06), (s * 0.052, R - 0.045), (s * 0.04, R - 0.043)], sides=48, rot=AXIS_X)
    for k in range(12):
        a = TAU * k / 12; d = V((0, math.cos(a), math.sin(a)))
        dc.lathe(bm, Z["wood"], d * 0.08, [(0, 0.03), (0.06, 0.036), (0.1, 0.022), (0.2, 0.03), (0.32, 0.02), (0.38, 0.034), (0.46, 0.03)], sides=10, matrix=d.to_track_quat("Z", "Y").to_matrix())
        for s in (-1, 1): dc.dome(bm, Z["gold"], d * (R - 0.075) + V((s * 0.042, 0, 0)), (s, 0, 0), 0.014, 0.009, sides=8)
    lathe(bm, "wood", [(-0.1, 0.07), (-0.07, 0.1), (0.06, 0.11), (0.1, 0.08)], sides=24, rot=AXIS_X)
    lathe(bm, "gold", [(0.07, 0.095), (0.1, 0.1), (0.12, 0.07), (0.15, 0.055), (0.18, 0.03), (0.19, 0.0)], sides=24, rot=AXIS_X)
    return bm

def window(bm, m, x, w, z0, z1, d, lattice=True):
    """Arched window with drawn curtains; the wall is at local y = -d."""
    mm = m @ Matrix.Translation((x, 0, 0))
    dc.prism(bm, Z["gold"], ARCH(w + 0.045, z0 - 0.045, z1 + 0.06), -d - 0.03, -d + 0.02, matrix=mm)
    dc.prism(bm, Z["wood"], ARCH(w + 0.022, z0 - 0.02, z1 + 0.03), -d - 0.036, -d + 0.02, matrix=mm)
    dc.prism(bm, Z["dark"], ARCH(w, z0, z1), -d - 0.038, -d + 0.02, matrix=mm)
    spring = z0 + (z1 - z0) * 0.55
    for s in (-1, 1):                                      # curtains tied to the sides
        n = 5
        for k in range(n):
            t = k / n; u = s * w * (0.97 - 0.82 * t)
            hz = spring + (z1 - spring) * (1 - abs(u) / w) ** 0.5 - 0.015
            pin = s * w * (0.96 - 0.2 * t); tie = z0 + (z1 - z0) * 0.32
            tube(bm, "curtain", [mm @ V((u, -d - 0.045, hz)), mm @ V(((u + pin) / 2 + s * 0.005, -d - 0.052, (hz + tie) / 2)), mm @ V((pin, -d - 0.05, tie)), mm @ V((s * w * (0.95 - 0.3 * t), -d - 0.048, z0 + 0.01))], w * 0.11, 6, smooth=False)
        dc.box(bm, Z["gold"], (s * w * 0.86, -d - 0.06, z0 + (z1 - z0) * 0.32), (w * 0.34, 0.035, 0.025), matrix=mm)
    if lattice:
        for s in (-1, 1):
            for q in (0.15, 0.55): dc.rod(bm, Z["gold"], mm @ V((-s * w * 0.7, -d - 0.042, z0 + q * (z1 - z0) * 0.6)), mm @ V((s * w * 0.7, -d - 0.042, z0 + (q + 0.6) * (z1 - z0) * 0.6)), 0.007, sides=6)
    dc.block(bm, Z["gold"], (0, -d - 0.045, z0 - 0.05), (2 * w + 0.16, 0.07, 0.04), bevel=0.012, matrix=mm)

def panel(bm, m, x, w, z0, z1, d, flower_=True):
    mm = m @ Matrix.Translation((x, 0, 0)); c = (z0 + z1) / 2; h = (z1 - z0) / 2
    dc.prism(bm, Z["gold"], rect(w, h, 0, c), -d - 0.018, -d + 0.02, matrix=mm)
    dc.prism(bm, Z["tile" if flower_ else "body"], rect(w - 0.022, h - 0.022, 0, c), -d - 0.022, -d + 0.02, matrix=mm)
    if flower_: rosette(bm, "cream_tile", mm @ V((0, -d - 0.022, c)), m.to_3x3() @ FACE, min(w, h) * 0.72, petals=8, thick=0.02)

def wall(bm, m, half, d, door):
    """One side of the body, seen from outside (local -Y)."""
    for k in range(int(half * 2 / 0.15)):                  # planks
        n = int(half * 2 / 0.15); x = -half + (k + 0.5) * 2 * half / n
        dc.box(bm, Z["body" if k % 2 else "wood"], (x, -d + 0.005, 1.45), (2 * half / n - 0.006, 0.03, 1.16), bevel=0.006, matrix=m)
    if door:
        for x in (-0.6, 0.6): window(bm, m, x, 0.18, 1.36, 1.86, d); panel(bm, m, x, 0.2, 0.96, 1.24, d)
        dc.prism(bm, Z["gold"], ARCH(0.33, 0.9, 1.99), -d - 0.026, -d + 0.02, matrix=m)
        dc.prism(bm, Z["plank"], ARCH(0.3, 0.9, 1.95), -d - 0.034, -d + 0.02, matrix=m)
        window(bm, m, 0, 0.17, 1.38, 1.8, d + 0.02, lattice=False); panel(bm, m, 0, 0.2, 0.98, 1.22, d + 0.018, False)
        dc.dome(bm, Z["gold"], m @ V((0, -d - 0.04, 1.1)), m.to_3x3() @ V((0, -1, 0)), 0.06, 0.03, sides=14)
        dc.rod(bm, Z["gold"], m @ V((0.24, -d - 0.07, 1.25)), m @ V((0.24, -d - 0.07, 1.36)), 0.014, sides=8)
        for q in (1.25, 1.36): dc.rod(bm, Z["gold"], m @ V((0.24, -d - 0.07, q)), m @ V((0.24, -d - 0.02, q)), 0.011, sides=8)
        for q, out in ((0.6, 0.16), (0.34, 0.34)):         # folding steps
            dc.block(bm, Z["plank"], (0, -d - out, q), (0.42, 0.22, 0.045), bevel=0.012, seed=3, matrix=m)
            for s in (-1, 1): dc.rod(bm, Z["iron"], m @ V((s * 0.18, -d - out + 0.02, q)), m @ V((s * 0.18, -d - out + 0.2, q + 0.26)), 0.013, sides=8)
    else:
        window(bm, m, 0, 0.27, 1.36, 1.88, d)
        for x in (-0.36, 0, 0.36): panel(bm, m, x, 0.15, 0.96, 1.24, d)
    for z_, h in ((0.89, 0.06), (1.3, 0.035)):
        if not door: dc.box(bm, Z["gold"], (0, -d - 0.012, z_), (2 * half, 0.04, h), bevel=0.01, matrix=m)
        else:
            for s in (-1, 1): dc.box(bm, Z["gold"], (s * (half + 0.33) / 2, -d - 0.012, z_), (half - 0.33, 0.04, h), bevel=0.01, matrix=m)

def valance(bm, m, half, d, n, z_):
    """Scalloped cloth round the eaves, red and cream in turn, with tassels."""
    w = 2 * half / n
    for k in range(n):
        x = -half + (k + 0.5) * w
        pts = [(x - w / 2, z_), (x - w / 2, z_ - 0.09)] + [(x + w / 2 * math.sin(a), z_ - 0.09 - 0.1 * math.cos(a) ** 0.8) for a in (-1.2, -0.8, -0.4, 0, 0.4, 0.8, 1.2)] + [(x + w / 2, z_ - 0.09), (x + w / 2, z_)]
        dc.prism(bm, Z["cloth" if k % 2 == 0 else "cloth2"], pts[::-1], -d - 0.012 - 0.012 * (k % 2 == 0), -d + 0.01, matrix=m)
        tb = dc.new_mesh(); dc.tassel(tb, Z["gold"], Z["cloth"], (0, 0, 0)); dc.add(bm, tb, m @ Matrix.Translation((x, -d - 0.006, z_ - 0.195)) @ Matrix.Scale(0.9, 4))
    dc.box(bm, Z["gold"], (0, -d - 0.02, z_ + 0.005), (2 * half + 0.06, 0.05, 0.035), bevel=0.01, matrix=m)

def carriage():
    bm = dc.new_mesh()
    HX, HY, CY = 0.65, 0.92, 0.2                           # body: half width, half length, middle
    AX_F, AX_B, RF = -1.0, 1.12, R_BIG * 0.78
    # undercarriage
    for s in (-1, 1):
        dc.block(bm, Z["wood"], (s * 0.38, 0.08, 0.76), (0.11, 3.0, 0.13), bevel=0.02, seed=1)
        for y, r in ((AX_F, RF), (AX_B, R_BIG)):
            tube(bm, "iron", [(s * 0.38, y - 0.34, 0.74), (s * 0.38, y - 0.15, r - 0.02 if r < 0.6 else r), (s * 0.38, y + 0.15, r - 0.02 if r < 0.6 else r), (s * 0.38, y + 0.34, 0.74)], 0.028, 8)
    for y, r in ((AX_F, RF), (AX_B, R_BIG)):
        dc.rod(bm, Z["iron"], (-0.9, y, r), (0.9, y, r), 0.04, sides=12); dc.block(bm, Z["wood"], (0, y, r), (1.2, 0.13, 0.12), bevel=0.02, seed=2)
    for y in (-1.3, -0.1, 1.35): dc.block(bm, Z["wood"], (0, y, 0.76), (0.9, 0.1, 0.11), bevel=0.02, seed=4)
    # pole between the two camels, and the bar their straps pull on
    tube(bm, "wood", [(0, -1.2, 0.72), (0, -2.4, 0.78), (0, -3.75, 1.0)], 0.055, 12, 0.038); blob(bm, "gold", (0, -3.77, 1.0), 0.06, jit=0)
    dc.rod(bm, Z["wood"], (-1.0, -1.95, 0.79), (1.0, -1.95, 0.79), 0.04, sides=12); blob(bm, "gold", (0, -1.95, 0.79), 0.075, jit=0)
    for s in (-1, 1):
        blob(bm, "gold", (s * 1.01, -1.95, 0.79), 0.05, jit=0)
        tube(bm, "iron", [(s * 0.35, -1.3, 0.74), (s * 0.5, -1.65, 0.75), (s * 0.6, -1.95, 0.79)], 0.02, 8)
    # body
    dc.block(bm, Z["wood"], (0, CY, 0.84), (2 * HX + 0.14, 2 * HY + 0.14, 0.09), bevel=0.025, chips=1, seed=6)
    dc.box(bm, Z["wood"], (0, CY, 1.45), (2 * HX - 0.02, 2 * HY - 0.02, 1.2))
    mid = Matrix.Translation((0, CY, 0))
    for k in range(4):
        m = mid @ rz(k * math.pi / 2); side = k % 2 == 1
        wall(bm, m, HY if side else HX, HX if side else HY, side)
        valance(bm, m, (HY if side else HX) + 0.1, (HX if side else HY) + 0.1, 11 if side else 8, 2.06)
    for sx in (-1, 1):
        for sy in (-1, 1):                                 # turned corner posts
            lathe(bm, "gold", [(0.86, 0.075), (0.93, 0.075), (0.96, 0.05), (1.0, 0.065), (1.06, 0.045), (1.3, 0.05), (1.34, 0.065), (1.38, 0.045), (1.86, 0.04), (1.9, 0.06), (1.95, 0.045), (2.02, 0.075), (2.07, 0.075)], at=(sx * HX, CY + sy * HY, 0), sides=14)
    # roof: cloth dome with gold ribs, longer than wide
    dc.block(bm, Z["wood"], (0, CY, 2.1), (2 * HX + 0.26, 2 * HY + 0.26, 0.07), bevel=0.02, seed=8)
    dome_ = dc.new_mesh()
    prof = [(2.12, 0.72), (2.2, 0.74), (2.34, 0.7), (2.5, 0.58), (2.64, 0.4), (2.75, 0.22), (2.85, 0.1), (2.92, 0.05)]
    dc.flute(dome_, Z["cloth"], [(h, r, 0.035 if 0.2 < r < 0.73 else 0.0) for h, r in prof], 16, sides=96)
    for k in range(16):
        a = TAU * (k + 0.5) / 16
        tube(dome_, "gold", [polar(a, r * 0.965, h) for h, r in prof[1:]], 0.013, 6)
    ring(dome_, "gold", [(2.12, 0.68), (2.12, 0.755), (2.16, 0.765), (2.19, 0.745), (2.19, 0.68)], sides=64)
    dc.add(bm, dome_, Matrix.Translation((0, CY, 0)) @ Matrix.Diagonal((1, 1.36, 1, 1)))
    lathe(bm, "gold", [(2.86, 0.13), (2.92, 0.14), (2.96, 0.06), (3.0, 0.1), (3.06, 0.11), (3.12, 0.05), (3.16, 0.06), (3.3, 0.01)], at=(0, CY, 0), sides=20)
    for sx in (-1, 1):
        for sy in (-1, 1): dc.add(bm, (lambda b: (lathe(b, "gold", [(0, 0.07), (0.03, 0.075), (0.05, 0.035), (0.1, 0.06), (0.15, 0.05), (0.25, 0.005)], sides=14), b)[1])(dc.new_mesh()), Matrix.Translation((sx * (HX + 0.06), CY + sy * (HY + 0.06), 2.13)))
    # driver's seat
    dc.block(bm, Z["plank"], (0, -1.08, 0.86), (1.24, 0.72, 0.07), bevel=0.02, chips=1, seed=12)
    dc.block(bm, Z["wood"], (0, -0.9, 1.02), (1.1, 0.3, 0.28), bevel=0.02, seed=13)
    for k in range(-1, 2): panel(bm, Matrix.Identity(4), k * 0.34, 0.14, 0.93, 1.12, 1.05, False)
    dc.block(bm, Z["cloth"], (0, -0.91, 1.2), (1.1, 0.36, 0.12), bevel=0.05, seed=14)
    m = Matrix.Translation((0, -1.44, 0.9)) @ Matrix.Rotation(0.45, 4, "X")
    dc.block(bm, Z["plank"], (0, 0, 0.14), (1.2, 0.05, 0.36), bevel=0.016, seed=15, matrix=m); rosette(bm, "gold", m @ V((0, -0.027, 0.14)), m.to_3x3() @ FACE, 0.12, petals=10)
    for s in (-1, 1):
        tube(bm, "gold", [(s * 0.6, -0.78, 1.46), (s * 0.6, -0.92, 1.48), (s * 0.6, -1.06, 1.36), (s * 0.6, -1.06, 1.1), (s * 0.6, -1.12, 0.9)], 0.022, 10)
        # lanterns on brackets beside the driver
        tube(bm, "iron", [(s * 0.62, -0.74, 1.62), (s * 0.78, -0.88, 1.68), (s * 0.86, -0.96, 1.86)], 0.014, 8)
        lt = dc.new_mesh(); t = lantern(lt, 0.0, 0.11, 0.18, n=5); loop(lt, "gold", (0, 0, t + 0.012), 0.02, 0.005, FACE, n=12)
        dc.add(bm, lt, Matrix.Translation((s * 0.86, -0.96, 1.84 - t)))
    # luggage at the back
    dc.block(bm, Z["plank"], (0, 1.42, 0.86), (1.2, 0.5, 0.06), bevel=0.02, seed=16)
    for s in (-1, 1): dc.rod(bm, Z["iron"], (s * 0.5, 1.62, 0.85), (s * 0.4, 1.2, 0.62), 0.02, sides=8)
    dc.block(bm, Z["body"], (-0.12, 1.4, 1.05), (0.78, 0.36, 0.32), bevel=0.03, seed=17); dc.block(bm, Z["wood"], (-0.12, 1.4, 1.24), (0.82, 0.4, 0.1), bevel=0.035, seed=18)
    for x in (-0.38, 0.14): dc.box(bm, Z["gold"], (x, 1.4, 1.08), (0.06, 0.42, 0.44), bevel=0.01)
    dc.dome(bm, Z["gold"], (-0.12, 1.6, 1.18), (0, 1, 0), 0.05, 0.03, sides=12)
    for x, h, r, z_ in ((0.46, 0.98, 0.09, "cloth"), (0.46, 1.15, 0.08, "tile")):      # rolled carpets
        dc.rod(bm, Z[z_], (x, 1.18, h), (x, 1.66, h), r, sides=18)
        for y in (1.28, 1.56): ring(bm, "cloth2", [(-0.015, r), (-0.015, r + 0.008), (0.015, r + 0.008), (0.015, r)], at=(x, y, h), sides=20, rot=FACE)
        for e in (1.176, 1.664): ring(bm, "cloth2", [(-0.003, r * 0.35), (-0.003, r * 0.6), (0.003, r * 0.6), (0.003, r * 0.35)], at=(x, e, h), sides=18, rot=FACE)
    return bm

# ---------------------------------------------------------------- camel
from mathutils.bvhtree import BVHTree

def camel(fur, turn):
    """One-humped camel in harness, head toward -Y; 'turn' swings the head sideways. Straps end at (+-0.4, 1.05, 0.79)."""
    src = dc.new_mesh()
    for c, r in (((0, 0, 1.3), (0.29, 0.72, 0.33)), ((0, -0.48, 1.27), (0.27, 0.34, 0.38)), ((0, 0.5, 1.31), (0.26, 0.36, 0.33)), ((0, 0.04, 1.62), (0.21, 0.4, 0.24)), ((0, 0.04, 1.76), (0.14, 0.24, 0.22))): ell(src, c, r)
    def sw(x, y, z):                                       # the further forward, the more it turns
        a = turn * min(1.0, max(0.0, (-0.7 - y) / 0.6)); dx, dy = x, y + 0.8
        return V((dx * math.cos(a) - dy * math.sin(a), dx * math.sin(a) + dy * math.cos(a) - 0.8, z))
    neck = curve([(0, -0.6, 1.3), (0, -0.86, 1.2), (0, -1.1, 1.26), (0, -1.28, 1.5), (0, -1.33, 1.75), (0, -1.38, 1.95)], 4)
    limb(src, [sw(*p) for p in neck], [0.235 - 0.13 * (k / (len(neck) - 1)) ** 0.75 for k in range(len(neck))])
    yaw = Matrix.Rotation(turn, 3, "Z")
    def head(c, r, pitch=0.0): ell(src, sw(*c), r, yaw @ Matrix.Rotation(pitch, 3, "X"))
    head((0, -1.45, 1.99), (0.105, 0.17, 0.115), 0.25); head((0, -1.64, 1.91), (0.076, 0.16, 0.078), 0.35); head((0, -1.77, 1.87), (0.07, 0.062, 0.06)); head((0, -1.72, 1.82), (0.052, 0.07, 0.04), 0.2)
    for sx in (-1, 1):
        head((sx * 0.07, -1.5, 2.05), (0.035, 0.05, 0.03))
        step = 0.07 if sx > 0 else -0.05
        limb(src, [(sx * 0.15, -0.48, 1.2), (sx * 0.18, -0.46, 0.95), (sx * 0.18, -0.5 - step * 0.5, 0.56), (sx * 0.18, -0.49 - step, 0.13)], [0.17, 0.115, 0.078, 0.052])
        ell(src, (sx * 0.18, -0.54 - step, 0.06), (0.1, 0.135, 0.062))
        limb(src, [(sx * 0.14, 0.52, 1.25), (sx * 0.18, 0.42, 0.95), (sx * 0.18, 0.68 + step * 0.4, 0.6), (sx * 0.18, 0.6 + step, 0.13)], [0.21, 0.135, 0.072, 0.052])
        ell(src, (sx * 0.18, 0.55 + step, 0.06), (0.1, 0.13, 0.062))
    limb(src, [(0, 0.8, 1.36), (0, 0.91, 1.2), (0, 0.93, 0.98)], [0.05, 0.035, 0.025])
    bm = dc.new_mesh()
    carve(bm, fur, src, 0.02, 9500, smooth=5)
    tree = BVHTree.FromBMesh(bm)
    def out(c, d, gap, far=0.75):
        """Point on the fur in direction d from the middle c, 'gap' above it."""
        c, d = V(c), V(d).normalized(); hit = tree.ray_cast(c + d * far, -d, far)[0]
        return (hit if hit is not None else c + d * 0.2) + d * gap
    def girth(z, c, axis, thick, gap=0.012, n=28, far=0.75):
        """Strap round a limb or the neck."""
        ax = V(axis).normalized(); a = ax.orthogonal().normalized(); b = ax.cross(a)
        ps = [out(c, a * math.cos(TAU * k / n) + b * math.sin(TAU * k / n), gap, far) for k in range(n)]
        tube(bm, z, ps + ps[:1], thick, 6, smooth=False); return ps
    # face
    for sx in (-1, 1):
        e = out(sw(0, -1.5, 2.02), yaw @ V((sx, -0.25, 0.1)), 0); dc.dome(bm, Z["dark"], e - (yaw @ V((sx * 0.004, 0, 0))), yaw @ V((sx, -0.2, 0.1)), 0.026, 0.016, sides=12)
        n = out(sw(sx * 0.02, -1.74, 1.89), yaw @ V((sx * 0.7, -1, 0.35)), -0.004); dc.dome(bm, Z["dark"], n, yaw @ V((sx * 0.7, -1, 0.35)), 0.014, 0.006, sides=8)
        pb, pz = dc.new_part(); bmesh.ops.create_icosphere(pb, subdivisions=2, radius=1)      # ears
        em = yaw @ Matrix.Rotation(sx * 0.5, 3, "Y") @ Matrix.Rotation(-0.5, 3, "X")
        for v in pb.verts: v.co = em @ V((v.co.x * 0.035, v.co.y * 0.022, v.co.z * 0.065)) + sw(sx * 0.1, -1.34, 2.1)
        dc._finish_part(bm, pb, pz, Z[fur])
    # dark wool: hump, head, throat, tail
    q = random.Random(5)
    for k in range(9):
        a = TAU * k / 9; leaf(bm, "hair", sw(math.cos(a) * 0.025, -1.37 + math.sin(a) * 0.03, 2.07), a, 0.07, 0.045, 0.05, 0.05, segs=3, thick=0.012)
    for k in range(10):
        p = neck[6 + k % 9] if len(neck) > 15 else neck[-3]; c = sw(*p); d = sw(p[0], p[1] - 0.1, p[2] - 0.05) - c
        h = out(c, d + V((q.uniform(-0.05, 0.05), 0, 0)), -0.02); tube(bm, fur, [h, h + d.normalized() * 0.02 + V((0, 0, -0.04)), h + V((0, 0, -0.085))], 0.03, 6, 0.006)
    for k in range(5): tube(bm, "hair", [(0.01 * (k - 2), 0.93, 1.0), (0.018 * (k - 2), 0.95, 0.88), (0.008 * (k - 2), 0.93, 0.74)], 0.02, 6, 0.004)
    # blanket over the back and the hump
    NY, NA = 22, 33; rows = []
    for k in range(NY + 1):
        y = -0.36 + 0.86 * k / NY; row = []
        for i in range(NA + 1):
            u = 2 * i / NA - 1; a = math.pi / 2 - u * 2.0; row.append(out((0, y, 1.3), (math.cos(a), 0, math.sin(a)), 0.022 + 0.004 * math.sin(k * 1.3 + abs(u) * 5)))
        rows.append(row)
    for rep in range(2): rows = [[(rows[max(k - 1, 0)][i] + rows[min(k + 1, NY)][i] + row[i] * 2) / 4 for i in range(NA + 1)] for k, row in enumerate(rows)]
    for zone, pick in (("gold", lambda e: e == 0), ("cloth2", lambda e: e == 2), ("tile", lambda e: e == 3), ("cloth", lambda e: e not in (0, 2, 3))):
        pb, pz = dc.new_part(); vs = [[pb.verts.new(p) for p in row] for row in rows]
        for k in range(NY):
            for i in range(NA):
                if pick(min(k, NY - 1 - k, i, NA - 1 - i)): pb.faces.new((vs[k][i], vs[k][i + 1], vs[k + 1][i + 1], vs[k + 1][i]))
        bmesh.ops.delete(pb, geom=[v for v in pb.verts if not v.link_faces], context="VERTS")
        for f in pb.faces:
            f[pz] = Z[zone]; f.normal_update()
            if f.normal.dot(f.calc_center_median() - V((0, f.calc_center_median().y, 1.25))) < 0: f.normal_flip()
        dc.merge(bm, pb)
    for i in (0, NA):
        tube(bm, "gold", [row[i] for row in rows], 0.014, 6, smooth=False)
        for k in range(1, NY, 3):
            tb = dc.new_mesh(); dc.tassel(tb, Z["cloth"], Z["gold"], (0, 0, 0)); dc.add(bm, tb, Matrix.Translation(rows[k][i] + V((0, 0, -0.02))) @ Matrix.Scale(1.7, 4))
    for k in (0, NY): tube(bm, "gold", rows[k], 0.012, 6, smooth=False)
    for sx in (-1, 1):
        for y in (-0.16, 0.07, 0.3): p = out((0, y, 1.3), (sx, 0, 0.12), 0.03); rosette(bm, "cream_tile", p, V((sx, 0, 0.12)).to_track_quat("Z", "Y").to_matrix(), 0.075, petals=8, thick=0.012)
    # harness: collar, straps to the carriage, bridle, reins
    ps = girth("leather", (0, -0.74, 1.25), (0, -1, 0.3), 0.036, 0.016, far=0.42)
    for p in ps[::4]: dc.dome(bm, Z["gold"], p + (p - V((0, -0.72, 1.25))).normalized() * 0.034, p - V((0, -0.72, 1.25)), 0.026, 0.016, sides=10)
    low = min(ps, key=lambda p: p.z); lathe(bm, "gold", [(-0.16, 0.06), (-0.15, 0.062), (-0.12, 0.045), (-0.07, 0.035), (-0.05, 0.012), (-0.03, 0.01)], at=low, sides=16); blob(bm, "gold", low + V((0, 0, -0.165)), 0.016, jit=0)
    for sx in (-1, 1):
        pts = [out((0, -0.72, 1.2), (sx, 0, 0), 0.03), out((0, -0.56, 1.19), (sx, 0, 0), 0.04), out((0, -0.42, 1.18), (sx, 0, 0), 0.04), out((0, -0.25, 1.15), (sx, 0, 0), 0.05), out((0, 0.25, 1.1), (sx, 0, 0), 0.045), V((sx * 0.38, 0.62, 0.95)), V((sx * 0.4, 1.05, 0.79))]
        tube(bm, "leather", pts, 0.018, 6); blob(bm, "gold", pts[-1], 0.028, jit=0)
    nose = girth("cloth", sw(0, -1.64, 1.91), yaw @ V((0, -1, -0.35)), 0.013, 0.006, 18); cheek = girth("cloth", sw(0, -1.4, 1.98), yaw @ V((0, -1, 0.9)), 0.013, 0.006, 20)
    for sx in (-1, 1):
        a = out(sw(0, -1.64, 1.91), yaw @ V((sx, 0, 0)), 0.01); b = out(sw(0, -1.42, 1.96), yaw @ V((sx, 0, 0)), 0.01)
        tube(bm, "cloth", [a, (a + b) / 2 + yaw @ V((sx * 0.014, 0, 0)), b], 0.012, 6)
        for p in (a, b): dc.dome(bm, Z["gold"], p, yaw @ V((sx, 0, 0)), 0.024, 0.014, sides=10)
        for k in range(2):
            tb = dc.new_mesh(); dc.tassel(tb, Z["cloth"], Z["gold"], (0, 0, 0)); dc.add(bm, tb, Matrix.Translation(b + V((0, 0.03 * k, -0.02))) @ Matrix.Scale(1.4, 4))
        tube(bm, "leather", [a, sw(sx * 0.2, -1.2, 1.62), V((sx * 0.2, -0.7, 1.62)), out((0, -0.33, 1.3), (sx * 0.4, 0, 1), 0.03)], 0.009, 5)
    return bm

dc.reset_scene()
glow = dc.extra_material("M_Decor_LanternGlow", (1, 0.75, 0.35, 1), emission=2.0)
made = []
for name, make in (("Carriage", carriage), ("Carriage_Wheel", wheel), ("Camel_A", lambda: camel("fur_a", 0.12)), ("Camel_B", lambda: camel("fur_b", -0.3))):
    ob = dc.make_object(name, done(make()), ZONES, ATLAS, extra=glow if name == "Carriage" else None)
    dc.shade(ob, 40)
    made.append(ob)
print("TRIS", {o.name: sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made})
print("SIZE", {o.name: tuple(round(x, 2) for x in o.dimensions) for o in made})
dc.export_fbx(made, OUT_FBX)
dc.preview(made, OUT_RENDER, OUT_BLEND, row_width=9.0)
print("DONE")
