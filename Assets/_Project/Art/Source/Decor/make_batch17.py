# AI-assisted: Claude Code, 09.12.2026, palace decor batch 17 (hanging plants in their pots) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch17.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Pivot at the TOP (the ceiling plate), so a plant hangs down from where it is placed. Hanging_WallArm: pivot on the wall, back at y = 0, front -Y.
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
def shared(name, end):                                     # helpers of earlier batches, without building them
    exec(compile(open(os.path.join(HERE, name), encoding="utf-8").read().split("# ---------------------------------------------------------------- " + end)[0], name, "exec"), globals())
shared("make_batch13.py", "make"); shared("make_batch12.py", "pieces")
dc.PALETTE.update({
    "gold": (dc.swatch("metal", 10), 0.12, 0.48), "brass": (dc.swatch("metal", 10), 0.06, 0.36), "stone": (dc.swatch("stone", 0), 0.16, 0.42),
    "rope": (dc.swatch("bone", 0), 0.30, 0.55), "stem": (dc.swatch("veg", 3), 0.02, 0.10), "violet": (dc.swatch("veg", 9), 0.25, 0.55),
})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()})
rnd = random.Random(17)

# ---------------------------------------------------------------- helpers
def hoop_(bm, z, h, r, t=0.011, out=0.009): ring(bm, z, [(h - t, r - 0.015), (h - t * 0.8, r + out), (h + t * 0.8, r + out), (h + t, r - 0.015)], sides=40)

def plate(bm, h):
    """Ceiling plate and hook; returns where the chains meet."""
    lathe(bm, "gold", [(h - 0.05, 0.015), (h - 0.04, 0.03), (h - 0.02, 0.065), (h, 0.075)], sides=24)
    tube(bm, "brass", [(0, 0, h - 0.04), (0, 0, h - 0.09)], 0.009, 8, smooth=False)
    loop(bm, "brass", (0, 0, h - 0.115), 0.03, 0.008, FACE)
    return V((0, 0, h - 0.14))

def hang(bm, r, rim, h, n=3):
    top = plate(bm, h)
    for i in range(n):
        a = TAU * i / n + 0.5
        blob(bm, "gold", polar(a, r, rim), 0.02, jit=0); chain(bm, polar(a, r, rim), top, 0.095)
    blob(bm, "gold", top, 0.026, jit=0)

def mound(lv, r, h, n, size):
    """Leaves filling the top of a pot."""
    lv.core((0, 0, h), (r * 0.75, r * 0.75, r * 0.4))
    for d in sphere(n):
        if d.z < -0.1: continue
        t = V((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 0.6))); l = size * rnd.uniform(0.8, 1.2)
        lv.add((d.x * r * 0.75, d.y * r * 0.75, h + d.z * r * 0.4), d + t * 0.45, d + V((0, 0, 0.4)), l, l * 0.66)

def trail(bm, lv, a, r, rim, length, size, bloom=None, wide=1.0):
    """One vine over the rim and down; 'bloom' = (colour, size, every n-th leaf)."""
    sway, ph = rnd.uniform(0.02, 0.045), rnd.uniform(0, 6)
    pts = [polar(a, r * 0.6, rim + 0.02), polar(a, r * 0.95, rim + 0.06), polar(a, r * 1.12, rim + 0.02)]
    n = max(3, int(length / 0.055))
    for k in range(1, n + 1):
        t = k / n; pts.append(polar(a + sway / r * math.sin(ph + t * 5), r * (1.14 + 0.08 * wide * math.sin(t * 2.5)), rim - length * t))
    tube(bm, "stem", pts, 0.0055, 4, 0.002, smooth=False)
    for k, p in enumerate(pts[1:]):
        out = V((p.x, p.y, 0)).normalized(); side = V((-out.y, out.x, 0)); s = size * (1.05 - 0.5 * k / n) * rnd.uniform(0.85, 1.15)
        for sg in (-1, 1): lv.add(p, out * rnd.uniform(0.3, 0.8) + side * sg + V((0, 0, -0.55)), out + V((0, 0, 0.5)), s, s * 0.72)
        if bloom and k % bloom[2] == (int(a * 10) % bloom[2]): rosette(bm, bloom[0], p + out * 0.03, out.to_track_quat("Z", "Y").to_matrix(), bloom[1], petals=6, thick=0.012)

def trails(bm, lv, n, r, rim, lo, hi, size, bloom=None, wide=1.0):
    for i in range(n): trail(bm, lv, TAU * (i + rnd.uniform(-0.2, 0.2)) / n, r, rim, rnd.uniform(lo, hi), size, bloom, wide)

def drop_end(bm, z="gold"): lathe(bm, z, [(-0.08, 0.004), (-0.055, 0.022), (-0.03, 0.012), (-0.012, 0.03), (0.01, 0.045)], sides=16)

# ---------------------------------------------------------------- plants
def blue_ivy(lv):
    """Blue glazed pot with gold rings; long ivy."""
    bm = dc.new_mesh(); drop_end(bm)
    lathe(bm, "glaze", [(0, 0.05), (0.02, 0.1), (0.07, 0.16), (0.14, 0.195), (0.2, 0.195), (0.25, 0.17)], sides=40)
    ring(bm, "gold", [(0.23, 0.14), (0.235, 0.185), (0.255, 0.2), (0.275, 0.19), (0.27, 0.145)], sides=40)
    for h, r in ((0.065, 0.155), (0.21, 0.193)): hoop_(bm, "gold", h, r)
    for k in range(9): m = rz(TAU * k / 9); rosette(bm, "cream_tile", m @ V((0, -0.192, 0.14)), m.to_3x3() @ FACE, 0.045, thick=0.012)
    soil(bm, disc(0.15, 20), 0.25, 0.08, 0.08); mound(lv, 0.2, 0.28, 60, 0.11); trails(bm, lv, 9, 0.19, 0.26, 0.35, 0.85, 0.1); hang(bm, 0.19, 0.265, 1.0)
    return done(bm)

def rose_basket(lv):
    """Gold basket of red roses."""
    bm = dc.new_mesh(); drop_end(bm); rows = [(0.0, 0.05), (0.04, 0.13), (0.1, 0.195), (0.17, 0.23), (0.23, 0.245)]
    lathe(bm, "soil", [(h + 0.008, r - 0.012) for h, r in rows], sides=32)
    for h, r in rows[1:]: hoop_(bm, "gold", h, r, 0.01, 0.006)
    for k in range(20): tube(bm, "gold", [polar(TAU * k / 20 + 0.16 * j * (1 if k % 2 else -1), r, h) for j, (h, r) in enumerate(rows)], 0.007, 5)
    ring(bm, "gold", [(0.215, 0.225), (0.22, 0.262), (0.24, 0.27), (0.255, 0.255), (0.25, 0.225)], sides=40)
    bush(bm, lv, (0, 0, 0.34), (0.29, 0.29, 0.2), 110, 12, 0.07, low=-0.6, rose_low=-0.05, leaf_size=0.1)
    trails(bm, lv, 10, 0.25, 0.23, 0.18, 0.42, 0.085); hang(bm, 0.262, 0.245, 1.15)
    return done(bm)

def brass_fern(lv):
    """Round copper bowl with an arching fern."""
    bm = dc.new_mesh(); drop_end(bm)
    dc.flute(bm, Z["copper"], [(0, 0.04, 0.0), (0.02, 0.11, 0.03), (0.07, 0.19, 0.05), (0.13, 0.23, 0.05), (0.18, 0.22, 0.02), (0.2, 0.2, 0.0)], 14, sides=84)
    ring(bm, "gold", [(0.185, 0.18), (0.19, 0.225), (0.21, 0.24), (0.23, 0.225), (0.22, 0.185)], sides=40); soil(bm, disc(0.19, 20), 0.21, 0.1, 0.1)
    for i in range(22):                                    # fronds: rib with pairs of leaves
        a, l = TAU * i / 22 * 5.3, rnd.uniform(0.34, 0.5) if i < 14 else rnd.uniform(0.22, 0.32); up, down = (0.2, 0.42) if i < 14 else (0.34, 0.2)
        pts = [polar(a, 0.05 + l * t, 0.22 + up * t * (2 - t) - down * t * t) for t in (k / 10 for k in range(11))]
        tube(bm, "stem", pts, 0.006, 4, 0.002, smooth=False)
        for k in range(2, 11):
            d = (pts[k] - pts[k - 1]).normalized(); side = d.cross(V((0, 0, 1))).normalized(); s = 0.11 * math.sin(math.pi * (0.2 + 0.75 * k / 11))
            for sg in (-1, 1): lv.add(pts[k], side * sg + d * 0.5, side.cross(d), s, s * 0.38)
        lv.add(pts[-1], d, V((0, 0, 1)), 0.05, 0.02)
    hang(bm, 0.232, 0.215, 1.05)
    return done(bm)

def clay_flowers(lv):
    """Clay pot with a carved band, pink flowers spilling over."""
    bm = dc.new_mesh(); drop_end(bm, "pot_red")
    lathe(bm, "pot_red", [(0, 0.06), (0.02, 0.11), (0.1, 0.16), (0.2, 0.19)], sides=40)
    ring(bm, "pot_red", [(0.18, 0.17), (0.185, 0.212), (0.235, 0.22), (0.25, 0.205), (0.245, 0.175)], sides=40); band(bm, "clay_rim", 0.12, 0.172, 0.045, 18)
    soil(bm, disc(0.175, 20), 0.225, 0.1, 0.1); mound(lv, 0.22, 0.26, 80, 0.1); trails(bm, lv, 9, 0.2, 0.24, 0.2, 0.5, 0.08, ("pink", 0.045, 2))
    for d in sphere(24):
        if d.z > 0.1: rosette(bm, "pink" if rnd.random() < 0.75 else "cream", (d.x * 0.23, d.y * 0.23, 0.3 + d.z * 0.12), d.to_track_quat("Z", "Y").to_matrix(), 0.05, petals=6, thick=0.015)
    hang(bm, 0.208, 0.242, 1.0)
    return done(bm)

def rope_pot(lv):
    """White pot in a knotted rope net, small green vines."""
    bm = dc.new_mesh()
    lathe(bm, "cream_tile", [(0, 0.09), (0.02, 0.12), (0.1, 0.15), (0.2, 0.16), (0.24, 0.155)], sides=40)
    ring(bm, "tile", [(0.1, 0.13), (0.1, 0.155), (0.15, 0.161), (0.15, 0.13)], sides=40); ring(bm, "cream_tile", [(0.225, 0.135), (0.23, 0.165), (0.25, 0.17), (0.26, 0.158), (0.25, 0.135)], sides=40)
    soil(bm, disc(0.14, 20), 0.235, 0.07, 0.07); mound(lv, 0.17, 0.26, 50, 0.085); trails(bm, lv, 9, 0.16, 0.25, 0.25, 0.6, 0.06)
    top = plate(bm, 1.1)
    for i in range(4):
        a = TAU * i / 4
        for s in (-1, 1): tube(bm, "rope", [(0, 0, -0.06), polar(a + s * 0.1, 0.1, -0.012), polar(a + s * 0.35, 0.165, 0.1), polar(a, 0.185, 0.22)], 0.008, 6)
        tube(bm, "rope", [polar(a, 0.185, 0.22), polar(a, 0.14, 0.5), polar(a, 0.05, 0.85), top], 0.011, 6)
        for h, r in ((0.22, 0.185), (0.5, 0.14), (0.7, 0.092)): blob(bm, "rope", polar(a, r, h), 0.02, jit=0.05)
        blob(bm, "gold", polar(a, 0.116, 0.6), 0.02, jit=0)
    blob(bm, "rope", top, 0.032, jit=0.05); blob(bm, "rope", (0, 0, -0.06), 0.032, jit=0.05)
    for k in range(10): a = TAU * k / 10; tube(bm, "rope", [polar(a, 0.015, -0.07), polar(a, 0.03, -0.14), polar(a, 0.04, -0.22)], 0.008, 5, 0.003)
    return done(bm)

def tiered(lv):
    """Three pots under each other."""
    bm = dc.new_mesh(); top = plate(bm, 2.0)
    for k, (h, r, z) in enumerate(((0.0, 0.2, "glaze"), (0.62, 0.165, "pot_red"), (1.16, 0.13, "glaze"))):
        part, lp = dc.new_mesh(), Leaves()
        lathe(part, z, [(0, r * 0.3), (0.015, r * 0.6), (0.06, r * 0.88), (0.11, r), (0.15, r * 0.97)], sides=36)
        ring(part, "gold", [(0.14, r * 0.8), (0.145, r), (0.16, r + 0.018), (0.175, r + 0.008), (0.17, r * 0.8)], sides=36); drop_end(part)
        soil(part, disc(r * 0.85, 18), 0.16, r * 0.4, r * 0.4); mound(lp, r, 0.18, 40, 0.085); trails(part, lp, 9, r, 0.165, 0.15, 0.34, 0.075, ("violet", 0.04, 3) if k == 1 else None)
        if k < 2: lathe(part, "brass", [(0.15, 0.012), (0.62 if k == 0 else 0.54, 0.012)], sides=8)     # rod up to the pot above
        dc.add(bm, part, at_(0, 0, h)); lv.f += [tuple(i + len(lv.v) for i in f) for f in lp.f]; lv.v += [V(p) + V((0, 0, h)) for p in lp.v]; lv.uv += lp.uv
    for i in range(3):
        a = TAU * i / 3 + 0.5; chain(bm, polar(a, 0.14, 1.33), top, 0.095); blob(bm, "gold", polar(a, 0.14, 1.33), 0.02, jit=0)
    blob(bm, "gold", top, 0.026, jit=0)
    return done(bm)

def at_(x, y, z): return Matrix.Translation((x, y, z))

def wall_arm(lv):
    """Pot hanging from a curled arm on the wall."""
    pot, lp = dc.new_mesh(), Leaves(); drop_end(pot)
    lathe(pot, "pot_red", [(0, 0.05), (0.02, 0.1), (0.08, 0.145), (0.16, 0.16), (0.2, 0.15)], sides=40); ring(pot, "gold", [(0.185, 0.13), (0.19, 0.165), (0.21, 0.175), (0.225, 0.165), (0.22, 0.13)], sides=40)
    band(pot, "clay_rim", 0.11, 0.156, 0.04, 16); soil(pot, disc(0.14, 18), 0.205, 0.07, 0.07); mound(lp, 0.17, 0.235, 60, 0.095); trails(pot, lp, 11, 0.16, 0.215, 0.2, 0.55, 0.08, ("yellow", 0.035, 4), 0.5)
    for i in range(3): a = TAU * i / 3 + 0.5; chain(pot, polar(a, 0.165, 0.215), (0, 0, 0.62), 0.085)
    loop(pot, "brass", (0, 0, 0.64), 0.025, 0.007, FACE); blob(pot, "gold", (0, 0, 0.61), 0.022, jit=0)
    bm = dc.new_mesh(); Y = -0.36; o = V((0, Y, -0.665)); dc.add(bm, pot, at_(*o)); lv.v += [V(p) + o for p in lp.v]; lv.f += lp.f; lv.uv += lp.uv
    dc.prism(bm, Z["gold"], dc.arch_outline(0.06, -0.22, 0.04, 0.14), -0.02, 0.0); dc.prism(bm, Z["brass"], dc.arch_outline(0.042, -0.2, 0.03, 0.11), -0.027, 0.0)
    for h in (-0.16, 0.06): dc.dome(bm, Z["gold"], (0, -0.027, h), (0, -1, 0), 0.016, 0.012, sides=10)
    tube(bm, "brass", [(0, -0.01, 0.02), (0, -0.15, 0.05), (0, -0.3, 0.04), (0, Y, 0.0), (0, Y - 0.04, -0.01), (0, Y - 0.07, 0.03), (0, Y - 0.05, 0.06)], 0.015, 10, 0.009)
    tube(bm, "brass", [(0, -0.01, -0.17), (0, -0.1, -0.13), (0, -0.17, -0.05), (0, -0.2, 0.045)], 0.012, 8, 0.009); spiral(bm, "brass", (0, -0.075, -0.04), (0, -1, 0), 0.05, 0.008)
    blob(bm, "gold", (0, Y - 0.05, 0.06), 0.022, jit=0)
    return done(bm)

# ---------------------------------------------------------------- make
dc.reset_scene()
made = []
for name, make in (("RopePot", rope_pot), ("BlueIvy", blue_ivy), ("RoseBasket", rose_basket), ("BrassFern", brass_fern), ("ClayFlowers", clay_flowers), ("Tiered", tiered), ("WallArm", wall_arm)):
    lv = Leaves(); ob = dc.make_object("Hanging_" + name, make(lv), ZONES, ATLAS); lv.join(ob); dc.shade(ob, 40)
    if name != "WallArm":
        top = max(v.co.z for v in ob.data.vertices)
        for v in ob.data.vertices: v.co.z -= top
    ob.data.name = ob.name; made.append(ob)
bpy.context.view_layer.update()
dc.export_fbx(made, OUT_FBX)
dc.preview(made, OUT_RENDER, OUT_BLEND, row_width=9.0, cam_height=2.0)
sc = bpy.context.scene; sc.view_settings.exposure = 0.8
bpy.data.objects["Floor"].location.z = -2.1
for o in made: o.location.z = 0.0
c = sc.camera; c.data.lens = 31; c.location = (0, -6.0, -0.5); c.rotation_euler = (V((0, 0, -0.95)) - c.location).to_track_quat("-Z", "Y").to_euler()
bpy.ops.render.render(write_still=True); bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
