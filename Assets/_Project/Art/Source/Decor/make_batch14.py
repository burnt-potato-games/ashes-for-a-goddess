# AI-assisted: Claude Code, 08.12.2026, palace decor batch 14 (things to hang on walls: tapestries, wall carpets, banners, pictures, plates) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch14.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# The pictures are painted here with numpy (Art/Textures/Decor/T_Decor_Wall_*.png). Back on the wall at y = 0, front -Y, pivot bottom centre.
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
# Carpet painter and helpers come from batch 10 (everything above its build section).
exec(compile(open(os.path.join(HERE, "make_batch10.py"), encoding="utf-8").read().split("# ---------------------------------------------------------------- build")[0], "make_batch10.py", "exec"))
dc.PALETTE.update({"frame": (dc.swatch("wood", 2), 0.08, 0.34)})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()}); ZONES[GLOW] = "glow"
TEX = os.path.normpath(os.path.join(HERE, "../../Textures/Decor"))
V = Vector
rnd = random.Random(14)

# ---------------------------------------------------------------- painting
def C(h, k=0.6): return np.array([int(h[i:i + 2], 16) / 255 * k for i in (0, 2, 4)])       # darker than it looks: the toon shader brightens
GOLD, AMBER, FIRE, RED, DEEP, NIGHT, BLUE, SEA, SAND, IVORY, SKIN, HAIR, LEAF, LEAF2 = [C(h) for h in (
    "f0c050", "f09030", "e85a20", "b82020", "701418", "182040", "2a4a80", "2f7a78", "d89a58", "f6e4b8", "c98a5c", "2a1812", "4a7a30", "2c5226")]

def ell(x, y, a, b, rot=0.0):
    c, s = math.cos(rot), math.sin(rot)
    u, v = x * c + y * s, -x * s + y * c
    return (np.hypot(u / a, v / b) - 1) * min(a, b)
def seg(x, y, a, b, r0, r1=None):
    """Limb from a to b, thickness r0 to r1."""
    d = np.array(b) - np.array(a); t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1]) / (d @ d), 0, 1)
    return np.hypot(x - a[0] - t * d[0], y - a[1] - t * d[1]) - (r0 + ((r1 if r1 is not None else r0) - r0) * t)
def boxd(x, y, a, b): return np.maximum(np.abs(x) - a, np.abs(y) - b)
def sky(p, cols):
    t = (p.Y + p.hy) / (2 * p.hy) * (len(cols) - 1); i = np.clip(t.astype(int), 0, len(cols) - 2); f = (t - i)[..., None]
    c = np.array(cols); p.img = c[i] * (1 - f) + c[i + 1] * f
def sunburst(p, x, y, R, n=16, disc_=GOLD, rays=AMBER, core=FIRE):
    r, t = np.hypot(x, y), np.arctan2(y, x)
    k = np.abs(((t * n / TAU) % 1) - 0.5) * 2; k2 = np.abs(((t * n / TAU + 0.5) % 1) - 0.5) * 2
    p.put((r - R * (1.1 + 0.75 * k ** 1.3)) * 0.6, rays); p.put((r - R * (1.1 + 0.4 * k2 ** 1.3)) * 0.6, disc_)
    for q, c in ((1.08, core), (1.0, disc_), (0.82, rays), (0.78, disc_)): p.put(r - R * q, c)
    p.flower(x, y, R * 0.55, (rays, IVORY, core), 12)
def dune(p, base, parts, col, light):
    f = base + sum(a * np.sin(p.X * w + o) for a, w, o in parts)
    p.put(p.Y - f, col)
    p.put(np.maximum(p.Y - f, f - 0.014 - p.Y), light)
    slope = sum(a * w * np.cos(p.X * w + o) for a, w, o in parts)
    p.img = p.img * np.where(p.Y < f, 1 - 0.2 * np.clip(0.5 - slope / 0.3, 0, 1), 1)[..., None]
def palm(p, x0, y0, h, s=1.0, col=LEAF, trunk=HAIR):
    x, y = p.X - x0, p.Y - y0
    bend = 0.18 * h * (np.clip(y / h, 0, 1)) ** 2
    p.put(np.maximum(np.abs(x - bend) - 0.016 * s, np.maximum(-y, y - h)), trunk)
    for k in range(9):
        a = -0.45 + k * (math.pi + 0.9) / 8; l = 0.2 * s
        u, v = (x - 0.18 * h) * math.cos(a) + (y - h) * math.sin(a), -(x - 0.18 * h) * math.sin(a) + (y - h) * math.cos(a)
        v = v + (1 if math.cos(a) > 0 else -1) * 1.6 / s * np.clip(u, 0, None) ** 2
        p.put(ell(u - l * 0.5, v, l * 0.55, 0.026 * s), col if k % 2 else col * 0.7)
def stars(p, n, lo, seed=2, col=IVORY):
    q = random.Random(seed)
    for _ in range(n):
        x, y = q.uniform(-p.hx, p.hx), q.uniform(lo, p.hy); r = q.uniform(0.006, 0.014)
        p.put(np.minimum(boxd(p.X - x, p.Y - y, r * 0.25, r * 1.6), boxd(p.X - x, p.Y - y, r * 1.6, r * 0.25)), col); p.put(np.hypot(p.X - x, p.Y - y) - r * 0.6, col)
def onion(p, x0, y0, r, h, col, lit):
    """Pointed dome on a drum, with a gold spike."""
    x, y = p.X - x0, (p.Y - y0) / h
    w = r * np.where(y < 0.45, 0.86 + 0.16 * np.sin(np.clip(y / 0.45, 0, 1) * math.pi * 0.8), np.clip(0.95 * (1 - np.clip((y - 0.45) / 0.55, 0, 1) ** 1.5), 0, 1))
    m = np.maximum(np.abs(x) - w, np.maximum(-y, y - 1) * h)
    p.put(m, col); p.put(np.maximum(m, np.abs(x + r * 0.35) - r * 0.16), lit)
    p.put(np.maximum(np.abs(x) - 0.006, np.maximum(p.Y - y0 - h - 0.06, y0 + h - 0.02 - p.Y)), GOLD); p.put(np.hypot(x, p.Y - y0 - h - 0.02) - 0.014, GOLD)
def window(p, x0, y0, w, h, col=GOLD):
    x, y = p.X - x0, p.Y - y0
    p.put(np.minimum(boxd(x, y - h / 2, w, h / 2), np.maximum(np.hypot(x * 1.0, (y - h) * 0.7) - w, h - y)), col)
def red_rose(p, x0, y0, R, turn=0.0):
    x, y = p.X - x0, p.Y - y0; r, t = np.hypot(x, y), np.arctan2(y, x)
    for k, (q, c) in enumerate(((1.0, DEEP), (0.95, RED), (0.74, DEEP), (0.7, C("cc2828")), (0.52, DEEP), (0.48, RED), (0.32, DEEP), (0.28, C("cc2828")), (0.13, DEEP))):
        p.put(r - R * q * (0.93 + 0.08 * np.abs(np.cos((2.5 if k < 4 else 1.5) * t + turn + (k // 2) * 0.9))), c)
    p.img = p.img * np.where((r < R)[..., None], (1 + 0.16 * np.clip((y - x) / R, -1, 1))[..., None], 1)
def leafy(p, x0, y0, l, rot, col):
    u = lambda o: (p.X - x0 - math.cos(rot) * o, p.Y - y0 - math.sin(rot) * o)
    p.put(ell(*u(l / 2), l / 2, l * 0.22, rot), col); p.put(ell(*u(l / 2), l * 0.46, l * 0.02, rot), col * 1.5)
def frame_band(p, wide=0.17):
    e, u, L = p.edges(wide); p.frame(e, u, L, wide); return e
def plain_edge(p, cols=((0.05, DEEP), (0.065, GOLD), (0.11, RED), (0.122, GOLD))):
    e = np.minimum(p.hx - np.abs(p.X), p.hy - np.abs(p.Y)); lo = -1
    for hi, c in cols: p.band(e, lo, hi, c); lo = hi
    return e

def t_goddess():
    """The Sun Goddess lifting the sun over the dunes."""
    p = Paint(0.75, 1.15); sky(p, [AMBER, C("d86a38"), RED, DEEP, NIGHT]); stars(p, 40, 0.5)
    sunburst(p, p.X, p.Y - 0.63, 0.19)
    dune(p, -0.42, [(0.06, 4, 0.5), (0.02, 9, 1)], C("a85a30"), AMBER); palm(p, -0.5, -0.5, 0.32); palm(p, 0.45, -0.52, 0.26, 0.85)
    dune(p, -0.58, [(0.05, 5, 2.5), (0.02, 8, 0)], C("c07840"), GOLD)
    x, y = p.X, p.Y; t = np.clip((0.02 - y) / 0.9, 0, 1)
    hair = np.maximum(np.abs(x) - 0.085 - 0.05 * np.clip((0.3 - y) / 0.4, 0, 1), np.maximum(y - 0.27, -0.12 - y)); p.put(hair, HAIR)
    dress = np.maximum(np.abs(x) - (0.085 + 0.3 * t ** 1.1), np.maximum(y - 0.04, -0.86 - y))
    p.put(dress - 0.012, GOLD); p.put(dress, IVORY)
    for k in range(-4, 5): p.put(np.maximum(np.abs(x - k * (0.018 + 0.066 * t)) - 0.005, dress), C("c8a060"))
    p.put(np.maximum(np.abs(y + 0.78) - 0.045, dress), RED)
    for k in range(-5, 6): p.flower(x - k * 0.075, y + 0.78, 0.03, (GOLD, IVORY, DEEP), 6, (dress < 0).astype(float))
    p.put(np.maximum(np.abs(x) - (0.075 + 0.05 * np.clip((y - 0.02) / 0.14, 0, 1)), np.maximum(y - 0.17, -0.0 - y)), IVORY)
    p.put(seg(x, y, (0, 0.14), (0, 0.24), 0.03), SKIN)
    for s in (-1, 1):
        p.put(seg(x, y, (s * 0.1, 0.16), (s * 0.24, 0.3), 0.032, 0.026), SKIN); p.put(seg(x, y, (s * 0.24, 0.3), (s * 0.15, 0.5), 0.026, 0.02), SKIN)
        p.put(ell(x - s * 0.135, y - 0.53, 0.018, 0.04, -s * 0.2), SKIN); p.put(seg(x, y, (s * 0.175, 0.435), (s * 0.165, 0.46), 0.026), GOLD)
        p.put(seg(x, y, (s * 0.26, 0.28), (s * 0.34, 0.0), 0.022, 0.05), RED); p.put(seg(x, y, (s * 0.34, 0.0), (s * 0.42, -0.35), 0.05, 0.02), RED)
        p.put(seg(x, y, (s * 0.03, 0.15), (s * 0.1, 0.05), 0.008), GOLD)
    p.put(ell(x, y - 0.3, 0.062, 0.08), SKIN)
    p.put(np.maximum(ell(x, y - 0.33, 0.085, 0.085), -ell(x, y - 0.285, 0.056, 0.075)), HAIR)
    for s in (-1, 1): p.put(ell(x - s * 0.025, y - 0.297, 0.013, 0.005), HAIR); p.put(ell(x - s * 0.025, y - 0.318, 0.016, 0.003, s * 0.2), HAIR)
    p.put(ell(x, y - 0.258, 0.014, 0.005), RED); p.put(seg(x, y, (0, 0.292), (0.004, 0.276), 0.003), SKIN * 0.75)
    p.put(np.maximum(np.abs(y - 0.365) - 0.014, np.abs(x) - 0.072), GOLD)
    for k in range(-3, 4): p.put(seg(x, y, (k * 0.021, 0.37), (k * 0.03, 0.43 - 0.008 * abs(k)), 0.009, 0.001), GOLD)
    p.put(np.maximum(np.abs(y - 0.02) - 0.022, np.abs(x) - 0.095), GOLD); p.put(np.hypot(x, y - 0.02) - 0.016, RED)
    return p, frame_band(p)

def t_phoenix():
    """Phoenix rising out of the fire, in front of the sun."""
    p = Paint(0.75, 1.15); sky(p, [DEEP, C("30182c"), NIGHT, NIGHT]); stars(p, 60, -0.3, 5)
    x, y = p.X, p.Y
    sunburst(p, x, y - 0.42, 0.3, 24, C("c88030"), C("8a4420"), DEEP)
    for k in range(13):
        q = (k - 6) * 0.1; h = 0.3 + 0.16 * math.cos(k * 2.1)
        for s, c in ((1, RED), (0.72, FIRE), (0.45, GOLD)): p.put((np.hypot((x - q - 0.03 * np.sin(y * 14 + k)) / (0.075 * s), np.clip(y + 1.0, -0.2, None) / (h * s)) - 1 + 0.25 * np.clip((y + 1.0) / h, 0, 1)) * 0.06, c)
    for i, q in enumerate((-2, 2, -1, 1, 0)):                  # tail
        px = [q * 0.11 * t + 0.05 * q * math.sin(t * 3) for t in np.linspace(0, 1, 9)]; py = [0.12 - (0.72 - 0.05 * abs(q)) * t for t in np.linspace(0, 1, 9)]
        for a in range(8): p.put(seg(x, y, (px[a], py[a]), (px[a + 1], py[a + 1]), 0.022 + 0.003 * a), (RED, FIRE, AMBER)[(i + 1) % 3])
        p.flower(x - px[-1], y - py[-1], 0.075, (GOLD, RED, IVORY), 10)
    for s in (-1, 1):                                          # wings
        for row, (n, l0, w, cols) in enumerate(((9, 0.54, 0.05, (RED, FIRE)), (7, 0.39, 0.044, (AMBER, FIRE)), (5, 0.28, 0.042, (GOLD, AMBER)))):
            for k in range(n):
                a = -0.5 + k * (1.75 / (n - 1)); l = l0 * (0.72 + 0.28 * math.sin(math.pi * (k + 1.5) / (n + 1)))
                cx, cy = 0.07 + math.cos(a) * l / 2, 0.24 + math.sin(a) * l / 2
                p.put(ell(s * x - cx, y - cy, l / 2 + 0.008, w + 0.006, a), DEEP); p.put(ell(s * x - cx, y - cy, l / 2, w, a), cols[k % 2]); p.put(ell(s * x - cx, y - cy, l * 0.46, 0.005, a), GOLD)
    p.put(ell(x, y - 0.2, 0.105, 0.22) - 0.006, DEEP); p.put(ell(x, y - 0.2, 0.105, 0.22), FIRE)
    for k in range(6):
        for q in range(-2, 3): p.put(np.maximum(ell(x - q * 0.042 - (k % 2) * 0.021, y - 0.04 - k * 0.05, 0.022, 0.028), ell(x, y - 0.2, 0.098, 0.21)), (AMBER, GOLD)[(q + k) % 2])
    p.put(seg(x, y, (0, 0.36), (0.0, 0.48), 0.055, 0.04), FIRE); p.put(np.hypot(x, y - 0.54) - 0.065, FIRE)
    for k in range(-2, 3): p.put(seg(x, y, (k * 0.018, 0.59), (k * 0.055, 0.72 - 0.02 * abs(k)), 0.012, 0.003), GOLD); p.put(np.hypot(x - k * 0.055, y - 0.725 + 0.02 * abs(k)) - 0.014, RED)
    p.put(seg(x, y, (0.05, 0.54), (0.115, 0.515), 0.022, 0.002), GOLD); p.put(np.hypot(x - 0.028, y - 0.555) - 0.015, IVORY); p.put(np.hypot(x - 0.031, y - 0.555) - 0.008, HAIR)
    return p, frame_band(p)

def carpet(cols):
    """Hanging carpet in other colours than the floor rugs."""
    def make():
        keep = {k: globals()[k] for k in cols}; globals().update({k: np.array(v) for k, v in cols.items()})
        p = Paint(0.65, 0.95); e, u, L = p.edges(0.16)
        p.field((e > 0.22).astype(float), 0.2)
        for s in (-1, 1):
            p.medal(p.X, p.Y - s * 0.55, 0.16, 0.15, 5)
        p.medal(p.X, p.Y, 0.37, 0.46)
        p.frame(e, u, L, 0.16); globals().update(keep)
        return p, e
    return make

def t_banner_sun():
    p = Paint(0.36, 1.1); p.img[:] = RED * 0.8
    for k in range(5): p.leafs(p.X, p.Y - 0.42 + k * 0.28 + 0.14, 0.05, DEEP)
    sunburst(p, p.X, p.Y - 0.5, 0.13)
    for k, y in enumerate((0.02, -0.26, -0.54)): p.flower(p.X, p.Y - y, 0.1 - 0.012 * k, (GOLD, DEEP, AMBER), 8)
    for y in (0.17, -0.12, -0.4, -0.68): p.put((np.abs(p.X) / 0.05 + np.abs(p.Y - y) / 0.03 - 1) * 0.03, GOLD)
    return p, banner_edge(p)
def t_banner_moon():
    p = Paint(0.36, 1.1); p.img[:] = NIGHT * 1.2; stars(p, 50, -1.0, 8)
    r = np.hypot(p.X, p.Y - 0.5); p.put(np.maximum(r - 0.19, 0.16 - np.hypot(p.X - 0.07, p.Y - 0.53)), IVORY)
    p.flower(p.X - 0.07, p.Y - 0.52, 0.06, (IVORY, SEA, IVORY), 8)
    for k, y in enumerate((0.1, -0.2, -0.5)): p.flower(p.X, p.Y - y, 0.1 - 0.012 * k, (IVORY, BLUE, GOLD), 10)
    for y in (0.26, -0.05, -0.35, -0.64): p.put((np.abs(p.X) / 0.05 + np.abs(p.Y - y) / 0.03 - 1) * 0.03, GOLD)
    return p, banner_edge(p)
def point(x): return -1.1 + 0.3 * np.abs(x) / 0.36             # pointed bottom of the banners
def banner_edge(p):
    e = np.minimum(np.minimum(p.hx - np.abs(p.X), p.hy - p.Y), (p.Y - point(p.X)) * 0.77)
    for lo, hi, c in ((-1, 0.018, DEEP), (0.018, 0.05, GOLD), (0.05, 0.056, DEEP), (0.066, 0.074, GOLD)): p.band(e, lo, hi, c)
    return np.clip(e + 0.05, 0, None)

def t_desert():
    """Caravan road: dunes at sunset and the palace far away."""
    p = Paint(0.7, 0.45); sky(p, [GOLD, AMBER, C("d86048"), C("84405c"), C("3c2c58")]); x, y = p.X, p.Y
    for q, c in ((0.15, C("f4b050")), (0.12, C("f8d890"))): p.put(np.hypot(x - 0.24, y - 0.06) - q, c)
    for k in range(5): p.put(ell(x + 0.4 - k * 0.22, y - 0.28 + 0.04 * (k % 3), 0.17, 0.008), C("f09068"))
    dk = C("6a3048")
    for q, w, h in ((-0.42, 0.04, 0.1), (-0.3, 0.07, 0.07), (-0.18, 0.04, 0.12), (-0.24, 0.16, 0.03)): p.put(boxd(x - q, y + 0.05, w, h), dk)
    for q, yy, r in ((-0.42, 0.05, 0.04), (-0.3, 0.02, 0.065), (-0.18, 0.07, 0.04)): onion(p, q, yy, r, r * 1.9, dk, C("8a4450"))
    dune(p, -0.08, [(0.04, 5, 1), (0.012, 13, 0)], C("a0502c"), AMBER); dune(p, -0.18, [(0.05, 4, 3.4)], C("bc6c34"), GOLD)
    palm(p, 0.42, -0.24, 0.28); palm(p, 0.53, -0.26, 0.2, 0.8)
    for k in range(3):                                         # camels
        a, b = -0.36 + k * 0.17, -0.185 - 0.012 * k; c = HAIR
        p.put(ell(x - a, y - b - 0.05, 0.045, 0.02), c); p.put(ell(x - a, y - b - 0.068, 0.016, 0.02), c); p.put(seg(x, y, (a + 0.035, b + 0.05), (a + 0.065, b + 0.09), 0.008), c); p.put(ell(x - a - 0.073, y - b - 0.092, 0.016, 0.008), c)
        for l in (-0.032, -0.02, 0.022, 0.034): p.put(seg(x, y, (a + l, b + 0.045), (a + l, b - 0.005), 0.005), c)
    dune(p, -0.3, [(0.035, 4.5, 0.3)], C("d88c48"), C("f4c878"))
    return p, np.full_like(p.X, 0.12)

def t_palace():
    """The palace at night under a full moon."""
    p = Paint(0.4, 0.6); sky(p, [C("4a4a80"), BLUE, NIGHT, C("101430")]); stars(p, 45, 0.0, 3); x, y = p.X, p.Y
    p.put(np.hypot(x - 0.15, y - 0.33) - 0.1, C("8890b0")); p.put(np.hypot(x - 0.15, y - 0.33) - 0.085, IVORY)
    for q, r in ((-0.03, 0.016), (0.03, 0.022), (0.0, 0.012)): p.put(np.hypot(x - 0.15 - q, y - 0.33 - q * 1.3) - r, C("d8c8a0"))
    wall, lit, far = C("5c4a78"), C("7c6898"), C("3a3868")
    for q, h in ((-0.3, 0.12), (0.33, 0.06)): p.put(np.maximum(np.abs(x - q) - 0.04, y - h), far); onion(p, q, h, 0.05, 0.1, far, wall)
    p.put(np.maximum(np.abs(x) - 0.26, y + 0.02), wall); p.put(np.maximum(np.abs(x) - 0.13, y - 0.06), lit)
    onion(p, 0, 0.06, 0.12, 0.23, C("3f8088"), C("68b0b0"))
    for s in (-1, 1): p.put(np.maximum(np.abs(x - s * 0.2) - 0.035, y - 0.1), lit); onion(p, s * 0.2, 0.1, 0.045, 0.1, C("3f8088"), C("68b0b0"))
    p.put(np.maximum(np.abs(x) - 0.28, np.abs(y + 0.02) - 0.012), GOLD * 0.8)
    for q in (-0.2, -0.085, 0.0, 0.085, 0.2): window(p, q, -0.11 if abs(q) > 0.1 else -0.02, 0.016, 0.035)
    window(p, 0, -0.3, 0.055, 0.12); window(p, 0, -0.3, 0.04, 0.1, AMBER)
    for q in (-0.2, 0.2): window(p, q, -0.28, 0.025, 0.07)
    p.put(y + 0.3, C("2c3a50")); p.put(np.maximum(np.abs(x) - 0.05 - 0.25 * np.clip(-0.3 - y, 0, 1), y + 0.3), C("a08868"))
    palm(p, -0.33, -0.36, 0.3, 0.9, SEA * 0.6); palm(p, 0.27, -0.4, 0.26, 0.9, SEA * 0.6)
    for k in range(5):
        for s in (-1, 1): red_rose(p, s * (0.14 + 0.052 * k), -0.5 + 0.02 * (k % 2), 0.024, k)
    return p, np.full_like(p.X, 0.12)

def t_roses():
    """Red roses in a blue vase."""
    p = Paint(0.4, 0.5); sky(p, [C("4a2c20"), C("6c4428"), C("5a3c30"), C("2c2028")]); x, y = p.X, p.Y
    p.put(y + 0.3, C("8a2a24")); p.put(np.abs(y + 0.3) - 0.008, GOLD)
    for k in range(-4, 5): p.flower(x - k * 0.1, y + 0.4, 0.03, (GOLD, DEEP, IVORY), 6)
    p.put(ell(x - 0.05, y + 0.335, 0.2, 0.025), C("4a1412"))
    t = np.clip((y + 0.35) / 0.3, 0, 1); w = 0.06 + 0.08 * np.sin(np.clip(t * 1.25, 0, 1) * math.pi) ** 0.8 + 0.02 * (t > 0.95)
    m = np.maximum(np.abs(x) - w, np.maximum(-0.35 - y, y + 0.05)); p.put(m, BLUE); p.put(np.maximum(m, np.abs(x + w * 0.5) - 0.014), C("7098c8"))
    for q in (-0.3, -0.13, -0.065): p.put(np.maximum(m, np.abs(y - q) - 0.007), GOLD)
    for k in (-1, 0, 1): p.flower(x - k * 0.075, y + 0.215, 0.032, (IVORY, GOLD, RED), 8, (m < 0).astype(float))
    q = random.Random(4)
    for k in range(22): a = k * 0.29 - 1.6; leafy(p, math.cos(a + 1.5) * 0.15, 0.14 + math.sin(a + 1.5) * 0.13, q.uniform(0.11, 0.17), a + 1.5 + q.uniform(-0.4, 0.4), (LEAF, LEAF2)[k % 2])
    for i, (a, b, r) in enumerate(((-0.17, 0.03, 0.06), (0.17, 0.04, 0.06), (-0.19, 0.17, 0.062), (0.19, 0.18, 0.06), (-0.08, 0.29, 0.06), (0.09, 0.3, 0.058), (0.0, 0.0, 0.062), (-0.085, 0.12, 0.075), (0.09, 0.13, 0.072), (0.005, 0.21, 0.07))): red_rose(p, a, b, r, i)
    red_rose(p, 0.25, -0.33, 0.045, 2); leafy(p, 0.21, -0.335, 0.1, 3.2, LEAF)
    return p, np.full_like(p.X, 0.12)

# ---------------------------------------------------------------- models
def cloth(hx, hy, banner=False, fr=True):
    """Cloth on a gold rod: a little wavy, fringe or tassels below."""
    bm = dc.new_mesh(); pb, pz = dc.new_part()
    N, M = int(hx * 40) + 2, int(hy * 14) + 2
    low = lambda x: hy + float(point(x)) if banner else 0.0
    off = 0.0 if banner else 0.1                               # room for the fringe
    top = off + 2 * hy
    def dep(x, t): return -0.035 - 0.012 * (0.4 + 0.6 * t) * math.sin(x * 9 / hx * 0.7 + 0.8) - 0.006 * t * math.sin(x * 17 + 2)
    rows = []
    for k in range(M):
        t = k / (M - 1); row = []
        for i in range(N):
            x = -hx + 2 * hx * i / (N - 1); lo = off + low(x)
            row.append(pb.verts.new((x, dep(x, t), top + (lo - top) * t)))
        rows.append(row)
    for a, b in zip(rows[:-1], rows[1:]):
        for i in range(N - 1): pb.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    rim = [e for e in pb.edges if e.is_boundary]
    for e in rim:                                              # edges back to the wall, so it has thickness
        a, b = e.verts; loop = e.link_loops[0]
        a, b = loop.vert, loop.link_loop_next.vert
        pb.faces.new((b, a, pb.verts.new(a.co + V((0, 0.018, 0))), pb.verts.new(b.co + V((0, 0.018, 0)))))
    for f in pb.faces: f[pz] = GLOW
    dc.merge(bm, pb)
    dc.rod(bm, Z["gold"], (-hx - 0.1, -0.035, top + 0.03), (hx + 0.1, -0.035, top + 0.03), 0.018, sides=14)
    for s in (-1, 1):
        blob(bm, "gold", (s * (hx + 0.115), -0.035, top + 0.03), 0.034, jit=0); blob(bm, "gold", (s * (hx + 0.15), -0.035, top + 0.03), 0.017, jit=0)
        dc.rod(bm, Z["gold"], (s * (hx + 0.06), -0.035, top + 0.03), (s * (hx + 0.06), 0, top + 0.03), 0.011, sides=8)
        lathe(bm, "gold", [(0, 0.035), (0.008, 0.035), (0.014, 0.02)], at=(s * (hx + 0.06), 0, top + 0.03), sides=16, rot=FACE)
    n = max(4, int(hx * 2 / 0.16))
    for i in range(n + 1):                                     # loops round the rod
        x = (-1 + 2 * i / n) * (hx - 0.03)
        ring(bm, "red_dark", [(-0.022, 0.02), (-0.022, 0.026), (0.022, 0.026), (0.022, 0.02)], at=(x, -0.035, top + 0.03), sides=14, rot=Matrix.Rotation(math.pi / 2, 3, "Y"))
        dc.box(bm, Z["red_dark"], (x, -0.04, top + 0.003), (0.044, 0.008, 0.03))
    if banner:
        for x, s in ((0, 1.6), (-hx + 0.02, 1.1), (hx - 0.02, 1.1)):
            tb = dc.new_mesh(); dc.tassel(tb, Z["gold"], Z["red_dark"], (0, 0, 0)); dc.add(bm, tb, Matrix.Translation((x, dep(x, 1) + 0.005, low(x) - 0.01)) @ Matrix.Scale(s * 1.5, 4))
    else:
        for i in range(int(hx * 2 / 0.028)):
            x = -hx + 0.014 + i * 0.028; l = rnd.uniform(0.075, 0.1)
            dc.rod(bm, Z["fringe"], (x, dep(x, 1) + 0.006, off + 0.004), (x + rnd.uniform(-0.006, 0.006), dep(x, 1) + 0.006, off - l), 0.007, sides=5); blob(bm, "fringe", (x, dep(x, 1) + 0.004, off - 0.018), 0.011, jit=0)
    return bm

def band_frame(bm, z, outer, inner, y0, y1):
    """Flat frame between two outlines (same point count), front at y1."""
    pb, pz = dc.new_part(); n = len(outer)
    mk = lambda pts, y: [pb.verts.new((x, y, zz)) for x, zz in pts]
    A, B, C_, D = mk(outer, y0), mk(outer, y1), mk(inner, y1), mk(inner, y0)
    for a, b in ((A, B), (B, C_), (C_, D), (D, A)):
        for i in range(n): pb.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    dc._finish_part(bm, pb, pz, Z[z])

def picture(hx, hy, arched=False):
    """Painted panel in a carved wood and gold frame."""
    bm = dc.new_mesh(); W = 0.11; cz = hy + W
    def out(g):
        if arched: return [(x, zz) for x, zz in dc.arch_outline(hx + g, cz - hy - g, cz + hy * 0.3, cz + hy + g * 1.3, n=12)]
        return [(-hx - g, cz - hy - g), (hx + g, cz - hy - g), (hx + g, cz + hy + g), (-hx - g, cz + hy + g)]
    pb, pz = dc.new_part()
    f = pb.faces.new([pb.verts.new((x, -0.022, zz)) for x, zz in out(0.005)]); f[pz] = GLOW; f.normal_update()
    if f.normal.y > 0: f.normal_flip()
    dc.merge(bm, pb)
    band_frame(bm, "frame", out(W), out(0.0), 0.0, -0.045)
    band_frame(bm, "gold", out(W + 0.012), out(W - 0.022), 0.0, -0.058); band_frame(bm, "gold", out(0.022), out(-0.004), -0.01, -0.052)
    mid = out(0.056); n = len(mid)
    for i in range(n):                                         # gold beads along the wood
        a, b = V((mid[i][0], -0.045, mid[i][1])), V((mid[(i + 1) % n][0], -0.045, mid[(i + 1) % n][1])); k = max(1, round((b - a).length / 0.07))
        for q in range(k): dc.dome(bm, Z["gold"], a.lerp(b, q / k), (0, -1, 0), 0.016, 0.012, sides=8)
    tops = [(0, cz + hy + W * 1.25)] if arched else [(sx * (hx + W * 0.5), cz + sz * (hy + W * 0.5)) for sx in (-1, 1) for sz in (-1, 1)]
    for x, zz in tops: rosette(bm, "gold", (x, -0.055, zz), FACE, 0.085, petals=8, thick=0.03); dc.dome(bm, Z["red"], (x, -0.085, zz), (0, -1, 0), 0.02, 0.014, sides=10)
    return bm

def plates():
    """Three painted plates."""
    bm = dc.new_mesh()
    for x, h, r, a, b in ((0, 0.62, 0.27, "tile", "cream_tile"), (-0.28, 0.23, 0.2, "cream_tile", "tile"), (0.27, 0.2, 0.18, "red", "cream_tile")):
        lathe(bm, a, [(0, r * 0.6), (0.02, r * 0.75), (0.045, r), (0.052, r), (0.034, r * 0.7), (0.03, 0.01)], at=(x, 0, h), sides=40, rot=FACE)
        ring(bm, "gold", [(0.04, r * 0.985), (0.058, r * 0.985), (0.058, r * 1.025), (0.04, r * 1.025)], at=(x, 0, h), sides=40, rot=FACE)
        ring(bm, "gold", [(0.03, r * 0.66), (0.041, r * 0.66), (0.041, r * 0.7), (0.03, r * 0.7)], at=(x, 0, h), sides=40, rot=FACE)
        rosette(bm, b, (x, -0.032, h), FACE, r * 0.55, petals=10, thick=0.014)
        for k in range(12):
            t = TAU * k / 12; dc.dome(bm, Z[b], (x + math.cos(t) * r * 0.85, -0.046, h + math.sin(t) * r * 0.85), (math.cos(t) * -0.3, -1, math.sin(t) * -0.3), r * 0.075, 0.008, sides=10)
    return bm

# ---------------------------------------------------------------- make
dc.reset_scene()
BLUES = {"WINE": (0.09, 0.17, 0.33), "WINE2": (0.05, 0.09, 0.2), "INDIGO": (0.36, 0.08, 0.07), "RUST": (0.5, 0.2, 0.1)}
GREENS = {"WINE": (0.08, 0.26, 0.2), "WINE2": (0.04, 0.14, 0.12), "INDIGO": (0.3, 0.06, 0.1), "TEAL": (0.3, 0.42, 0.25)}
jobs = [("Tapestry_Goddess", t_goddess, lambda: cloth(0.75, 1.15)), ("Tapestry_Phoenix", t_phoenix, lambda: cloth(0.75, 1.15)),
        ("Carpet_Blue", carpet(BLUES), lambda: cloth(0.65, 0.95)), ("Carpet_Green", carpet(GREENS), lambda: cloth(0.65, 0.95)),
        ("Banner_Sun", t_banner_sun, lambda: cloth(0.36, 1.1, True)), ("Banner_Moon", t_banner_moon, lambda: cloth(0.36, 1.1, True)),
        ("Picture_Desert", t_desert, lambda: picture(0.7, 0.45)), ("Picture_Palace", t_palace, lambda: picture(0.4, 0.6, True)), ("Picture_Roses", t_roses, lambda: picture(0.4, 0.5)),
        ("Plates", None, plates)]
made = []
for name, paint, make in jobs:
    mat = None
    if paint:
        p, e = paint()
        mat = dc.extra_material("M_Decor_Wall_" + name, (1, 1, 1, 1))
        tx = mat.node_tree.nodes.new("ShaderNodeTexImage"); tx.image = p.save("T_Decor_Wall_" + name, e)
        mat.node_tree.links.new(tx.outputs[0], mat.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
    ob = dc.make_object("Wall_" + name, done(make()), ZONES, ATLAS, extra=mat)
    if paint:
        uv = ob.data.uv_layers.active.data
        z0 = 0.11 if name.startswith("Picture") else 0.0 if name.startswith("Banner") else 0.1
        for f in ob.data.polygons:
            if f.material_index != 1: continue
            for li in f.loop_indices:
                v = ob.data.vertices[ob.data.loops[li].vertex_index].co
                uv[li].uv = (min(0.998, max(0.002, (v.x + p.hx) / (2 * p.hx))), min(0.998, max(0.002, (v.z - z0) / (2 * p.hy))))
    low = min(v.co.z for v in ob.data.vertices)
    for v in ob.data.vertices: v.co.z -= low
    dc.shade(ob, 40)
    made.append(ob)
print("TRIS", {o.name: sum(len(f.vertices) - 2 for f in o.data.polygons) for o in made})
print("SIZE", {o.name: tuple(round(x, 2) for x in o.dimensions) for o in made})
dc.export_fbx(made, OUT_FBX)
dc.preview(made, OUT_RENDER, OUT_BLEND, row_width=14.0)
print("DONE")
