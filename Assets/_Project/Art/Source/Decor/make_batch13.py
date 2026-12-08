# AI-assisted: Claude Code, 08.12.2026, palace decor batch 13 (red roses and more potted plants) for Merve. Reviewed by: pending.
#   blender -b --factory-startup --python make_batch13.py -- <atlas> <out.fbx> <out.blend> <render.jpg>
# Roses and pots are modelled here; leaves use the Toon atlas's painted leaf. Pack plants are added in Unity (DecorBatch13Builder).
import sys, os
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
# Pots share batch 10's helpers (everything above its build section).
exec(compile(open(os.path.join(HERE, "make_batch10.py"), encoding="utf-8").read().split("# ---------------------------------------------------------------- build")[0], "make_batch10.py", "exec"))
dc.PALETTE.update({
    "petal":      (dc.swatch("cloth", 9), 0.22, 0.46),
    "petal_in":   (dc.swatch("cloth", 9), 0.06, 0.28),
    "glaze":      (dc.swatch("clay", 6), 0.06, 0.30),
    "pot_red":    (dc.swatch("clay", 2), 0.10, 0.42),
    "bark":       (dc.swatch("wood", 2), 0.06, 0.30),
})
Z.clear(); Z.update({n: i + 1 for i, n in enumerate(dc.PALETTE)})
ZONES.clear(); ZONES.update({i: n for n, i in Z.items()})
V = Vector
rnd = random.Random(13)

# ---------------------------------------------------------------- roses and leaves
def petal(bm, z, at, axis, az, r0, r1, h, width, curl):
    """Cupped petal round 'axis': from radius r0 at the bottom to r1 at the top, the lip rolled out by 'curl'."""
    pb, pz = dc.new_part()
    t1 = axis.orthogonal().normalized(); t2 = axis.cross(t1)
    M, N = 3, 2
    def pt(u, t, off):
        ww = width * (0.35 + 0.65 * math.sin(math.pi * min(1, 0.15 + t * 0.6)))
        a = az + u * ww
        r = r0 + (r1 - r0) * t ** 0.75 + curl * max(0, t - 0.6) ** 2 * 6 + off * r1
        e = h * t * (1 - 0.16 * u * u * t) - curl * max(0, t - 0.75) * 1.2
        return at + (t1 * math.cos(a) + t2 * math.sin(a)) * r + axis * e
    out = [[pb.verts.new(pt(2 * i / N - 1, k / M, 0.0)) for i in range(N + 1)] for k in range(M + 1)]
    inn = [[out[k][i] if i in (0, N) or k in (0, M) else pb.verts.new(pt(2 * i / N - 1, k / M, -0.06)) for i in range(N + 1)] for k in range(M + 1)]
    for g in (out, inn):
        for k in range(M):
            for i in range(N):
                q = (g[k][i], g[k][i + 1], g[k + 1][i + 1], g[k + 1][i])
                try: pb.faces.new(q if g is out else q[::-1])
                except ValueError: pass
    dc._finish_part(bm, pb, pz, Z[z])

def rose(bm, at, axis, r, seed=0):
    """Open rose of radius r whose middle looks along 'axis'."""
    q = random.Random(seed); at, axis = V(at), V(axis).normalized()
    s = q.uniform(0, TAU)
    dc.dome(bm, Z["petal_in"], at + axis * r * 0.2, axis, r * 0.24, r * 0.8, sides=8)
    for n, r0, r1, h, w, curl, z in ((3, 0.14, 0.26, 1.05, 1.15, 0.00, "petal_in"), (4, 0.2, 0.46, 0.98, 0.95, 0.10, "petal"),
                                     (5, 0.22, 0.68, 0.84, 0.80, 0.22, "petal"), (6, 0.2, 0.86, 0.58, 0.68, 0.32, "petal")):
        s += 0.6
        for i in range(n):
            petal(bm, z, at, axis, s + TAU * i / n + q.uniform(-0.08, 0.08), r0 * r, r1 * r, h * r * q.uniform(0.95, 1.05), w, curl * r)

PX = 1024.0
class Leaves:
    """Leaf cards with the pack's painted leaf (no see-through parts), both sides."""
    def __init__(self): self.v, self.f, self.uv = [], [], []
    def add(self, at, d, n, l, w):
        at, d = V(at), V(d).normalized()
        s = d.cross(V(n)).normalized(); n = s.cross(d)
        prof = ((0.0, 0.0, 0.0), (0.3, 0.9, 0.06), (0.65, 0.8, 0.04), (1.0, 0.0, -0.16))
        for side in (1, -1):
            rows = []
            for t, k, up in prof:
                row = []
                for u in ((0,) if k == 0 else (-1, 0, 1)):
                    row.append(len(self.v))
                    self.v.append(at + d * l * t + s * u * k * w / 2 + n * (l * up + (abs(u) * 0.14 * w) + side * 0.0008))
                    self.uv.append(((414 + u * k * 15) / PX, 1 - (648 - 86 * t) / PX))
                rows.append(row)
            (a,), (b, c, e), (g, h, i), (j,) = rows
            for q in ((a, c, b), (a, e, c), (b, c, h, g), (c, e, i, h), (g, h, j), (h, i, j)): self.f.append(q if side > 0 else q[::-1])
    def core(self, c, R):
        pb = bmesh.new(); bmesh.ops.create_icosphere(pb, subdivisions=2, radius=1)
        o = len(self.v)
        for v in pb.verts:
            self.v.append(V(c) + V((v.co.x * R[0], v.co.y * R[1], v.co.z * R[2])) * rnd.uniform(0.92, 1.05)); self.uv.append((414 / PX, 1 - 655 / PX))
        pb.verts.index_update()
        for f in pb.faces: self.f.append(tuple(o + v.index for v in f.verts))
        pb.free()
    def join(self, ob):
        if not self.v: return
        me = bpy.data.meshes.new("leaves"); me.from_pydata([tuple(p) for p in self.v], [], self.f)
        lay = me.uv_layers.new(name=ob.data.uv_layers.active.name)
        for lp in me.loops: lay.data[lp.index].uv = self.uv[lp.vertex_index]
        me.materials.append(ob.data.materials[0])
        o2 = bpy.data.objects.new("leaves", me); bpy.context.scene.collection.objects.link(o2)
        bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True); o2.select_set(True); bpy.context.view_layer.objects.active = ob
        bpy.ops.object.join()

def sphere(n, off=0.5):
    g = math.pi * (3 - math.sqrt(5))
    for i in range(n):
        z = 1 - 2 * (i + off) / n; r = math.sqrt(1 - z * z)
        yield V((math.cos(g * i) * r, math.sin(g * i) * r, z))

def bush(bm, lv, c, R, leaves, roses, size, low=-0.75, rose_low=-0.1, leaf_size=0.115):
    """Rose bush: a ball of leaves with roses looking out of it."""
    c = V(c)
    lv.core(c, [x * 0.72 for x in R])
    on = lambda d, k: c + V((d.x * R[0], d.y * R[1], d.z * R[2])) * k
    pts = [(d + V((rnd.uniform(-0.12, 0.12), rnd.uniform(-0.12, 0.12), 0))).normalized() for d in sphere(int(roses * 2 / (1 - rose_low)) + 1, 0.3) if d.z > rose_low]
    for i, d in enumerate(pts): rose(bm, on(d, 0.92), d + V((0, 0, 0.35)), size * rnd.uniform(0.85, 1.1), i)
    for layer, k in ((leaves // 2, 0.74), (int(leaves * 1.4), 0.88)):
        for d in sphere(layer):
            if d.z < low or (k > 0.8 and any((on(d, 1) - on(q, 1)).length < size * 0.8 for q in pts)): continue
            t = V((rnd.gauss(0, 1), rnd.gauss(0, 1), rnd.gauss(0, 1) - 0.2)); t = (t - d * t.dot(d)).normalized()
            l = leaf_size * rnd.uniform(0.8, 1.2)
            lv.add(on(d, k * rnd.uniform(0.94, 1.04)), d * rnd.uniform(0.2, 0.6) + t, d + V((0, 0, 0.35)), l, l * 0.66)

# ---------------------------------------------------------------- pots
def legs(bm, z, n, r, h, t, off=0.5):
    for i in range(n):
        a = TAU * (i + off) / n; d = V((math.cos(a), math.sin(a), 0))
        blob(bm, z, d * r + V((0, 0, t)), t, jit=0); dc.rod(bm, Z[z], d * r + V((0, 0, t)), d * r * 0.8 + V((0, 0, h)), t * 0.7, sides=10)

def rose_urn(lv):
    """Stone urn on a foot, for both sides of a door or a throne."""
    bm = dc.new_mesh()
    dc.block(bm, Z["stone"], (0, 0, 0.05), (0.46, 0.46, 0.1), bevel=0.025, chips=1, seed=3)
    lathe(bm, "stone_rim", [(0.09, 0.19), (0.12, 0.2), (0.15, 0.17), (0.18, 0.1), (0.26, 0.08), (0.3, 0.11), (0.32, 0.12)], sides=36)
    dc.flute(bm, Z["stone"], [(0.3, 0.1, 0.0), (0.34, 0.18, 0.05), (0.42, 0.26, 0.06), (0.52, 0.3, 0.05), (0.6, 0.3, 0.02), (0.66, 0.27, 0.0)], 16)
    ring(bm, "gold", [(0.615, 0.28), (0.62, 0.306), (0.65, 0.3), (0.655, 0.26)], sides=40)
    ring(bm, "stone_rim", [(0.65, 0.25), (0.68, 0.3), (0.71, 0.34), (0.735, 0.345), (0.745, 0.32), (0.73, 0.28), (0.65, 0.25)][:-1], sides=40)
    soil(bm, disc(0.28, 24), 0.71, 0.15, 0.15)
    bush(bm, lv, (0, 0, 0.96), (0.42, 0.42, 0.35), 190, 17, 0.085, low=-0.85)
    return done(bm)

def rose_pot(lv):
    """Red clay pot with a carved band."""
    bm = dc.new_mesh()
    lathe(bm, "pot_red", [(0, 0.15), (0.03, 0.165), (0.1, 0.18), (0.24, 0.225), (0.3, 0.235)], sides=40)
    ring(bm, "pot_red", [(0.28, 0.22), (0.285, 0.262), (0.35, 0.272), (0.365, 0.255), (0.36, 0.225), (0.3, 0.21)], sides=40)
    band(bm, "clay_rim", 0.19, 0.205, 0.05, 18)
    soil(bm, disc(0.22, 20), 0.335, 0.1, 0.1)
    bush(bm, lv, (0, 0, 0.52), (0.3, 0.3, 0.25), 110, 11, 0.07, leaf_size=0.095)
    return done(bm)

def rose_box(lv):
    """The carved stone plant box, full of roses."""
    bm = plant_flowers()
    for x in (-0.32, 0, 0.32): bush(bm, lv, (x, 0, 0.54 + (0.04 if x == 0 else 0)), (0.27, 0.23, 0.23), 80, 8, 0.07, leaf_size=0.095, rose_low=0.0)
    return done(bm)

def rose_tree(lv):
    """Little rose tree (a ball on a stem) in a square tiled planter."""
    bm = dc.new_mesh(); H = 0.22
    hollow(bm, "stone", rect(H, H), rect(H - 0.05, H - 0.05), 0.05, 0.44, 0.3)
    dc.block(bm, Z["stone_dim"], (0, 0, 0.04), (0.54, 0.54, 0.08), bevel=0.025, chips=1, seed=5)
    for k in range(4):
        m = rz(k * math.pi / 2)
        dc.block(bm, Z["stone_rim"], (0.04, -H, 0.45), (0.44, 0.11, 0.08), bevel=0.022, seed=k, matrix=m)
        dc.block(bm, Z["stone_rim"], (H, -H, 0.26), (0.08, 0.08, 0.36), bevel=0.018, seed=k, matrix=m)
        dc.prism(bm, Z["tile"], rect(0.145, 0.13, 0, 0.25), -H - 0.012, -H + 0.02, matrix=m)
        rosette(bm, "stone_rim", m @ V((0, -H - 0.012, 0.25)), m.to_3x3() @ FACE, 0.1, petals=10)
        for sx in (-1, 1):
            for sz in (-1, 1): dc.dome(bm, Z["gold"], m @ V((sx * 0.12, -H - 0.012, 0.25 + sz * 0.1)), m.to_3x3() @ V((0, -1, 0)), 0.014, 0.01, sides=8)
    soil(bm, rect(H - 0.04, H - 0.04), 0.41, 0.1, 0.1)
    lathe(bm, "bark", [(0.38, 0.042), (0.5, 0.034), (0.9, 0.028), (1.35, 0.026)], sides=12)
    bush(bm, lv, (0, 0, 1.52), (0.4, 0.4, 0.38), 220, 22, 0.085, low=-1, rose_low=-0.6)
    for i in range(16):                                        # leaves on the soil
        a = TAU * i / 16; lv.add((math.cos(a) * 0.09, math.sin(a) * 0.09, 0.42), (math.cos(a), math.sin(a), 0.45), (0, 0, 1), 0.12, 0.07)
    return done(bm)

def rose_vase(lv):
    """Small glazed vase with a bunch of roses, for tables."""
    bm = dc.new_mesh()
    lathe(bm, "glaze", [(0, 0.05), (0.015, 0.06), (0.03, 0.045), (0.06, 0.07), (0.11, 0.09), (0.15, 0.085), (0.2, 0.045), (0.24, 0.038), (0.26, 0.05), (0.265, 0.045)], sides=32)
    for h, r in ((0.028, 0.048), (0.16, 0.084), (0.215, 0.044)): ring(bm, "gold", [(h - 0.006, r - 0.01), (h - 0.005, r + 0.005), (h + 0.005, r + 0.005), (h + 0.006, r - 0.01)], sides=32)
    ring(bm, "gold", [(0.255, 0.04), (0.256, 0.053), (0.268, 0.055), (0.268, 0.04)], sides=32)
    heads = [V((0, 0, 1))] + [V((math.cos(a) * 0.62, math.sin(a) * 0.62, 0.8)) for a in (TAU * i / 5 for i in range(5))] + [V((math.cos(a), math.sin(a), 0.3)) for a in (TAU * (i + 0.5) / 6 for i in range(6))]
    for i, d in enumerate(heads):
        p = V((0, 0, 0.33)) + V((d.x * 0.125, d.y * 0.125, d.z * 0.13))
        dc.rod(bm, Z["leaf_dark"], (d.x * 0.02, d.y * 0.02, 0.2), p, 0.004, sides=5)
        rose(bm, p - d * 0.02, d, 0.055, i)
    for i in range(22):
        a = TAU * i / 22; e = 0.1 + 0.5 * (i % 3) / 2
        lv.add((math.cos(a) * 0.05, math.sin(a) * 0.05, 0.28 + 0.02 * (i % 3)), (math.cos(a), math.sin(a), e), (0, 0, 1), 0.13, 0.065)
    return done(bm)

def fern_bowl(lv):
    """Wide scalloped stone bowl on three feet."""
    bm = dc.new_mesh()
    legs(bm, "stone_dim", 3, 0.24, 0.16, 0.055, off=0.25)
    bowl(bm, 0.07, 0.42, 0.3, 14)
    soil(bm, disc(0.34, 28), 0.32, 0.2, 0.2)
    return done(bm)

def glazed_jar(lv):
    """Tall blue glazed jar with gold rings and handles."""
    bm = dc.new_mesh()
    lathe(bm, "glaze", [(0, 0.17), (0.03, 0.19), (0.06, 0.17), (0.2, 0.22), (0.4, 0.27), (0.58, 0.28), (0.7, 0.24), (0.79, 0.17), (0.86, 0.165)], sides=44)
    ring(bm, "gold", [(0.85, 0.15), (0.86, 0.19), (0.89, 0.2), (0.905, 0.185), (0.9, 0.16), (0.87, 0.145)], sides=44)
    for h, r in ((0.055, 0.172), (0.36, 0.262), (0.64, 0.266), (0.77, 0.19)): ring(bm, "gold", [(h - 0.013, r - 0.02), (h - 0.01, r + 0.011), (h + 0.01, r + 0.011), (h + 0.013, r - 0.02)], sides=44)
    for k in range(10):
        m = rz(TAU * k / 10)
        rosette(bm, "cream_tile", m @ V((0, -0.278, 0.5)), m.to_3x3() @ FACE, 0.062, petals=8, thick=0.016)
    for s in (-1, 1):
        pts = [(s * 0.17, 0, 0.83), (s * 0.28, 0, 0.84), (s * 0.325, 0, 0.77), (s * 0.3, 0, 0.67), (s * 0.24, 0, 0.64)]
        for a, b in zip(pts[:-1], pts[1:]): dc.rod(bm, Z["gold"], a, b, 0.018, sides=10); blob(bm, "gold", b, 0.0185, jit=0)
    soil(bm, disc(0.15, 24), 0.87, 0.06, 0.06)
    return done(bm)

def brass_pot(lv):
    """Round brass pot on three curved legs."""
    bm = dc.new_mesh()
    legs(bm, "gold", 3, 0.24, 0.3, 0.035, off=0.25)
    dc.flute(bm, Z["copper"], [(0.18, 0.06, 0.0), (0.2, 0.14, 0.02), (0.26, 0.22, 0.03), (0.36, 0.265, 0.03), (0.46, 0.25, 0.02), (0.52, 0.22, 0.0)], 20)
    ring(bm, "gold", [(0.5, 0.2), (0.515, 0.25), (0.54, 0.265), (0.555, 0.25), (0.545, 0.215), (0.52, 0.2)], sides=40)
    for k in range(3):                                         # ring handles
        a = TAU * (k + 0.75) / 3; d = V((math.cos(a), math.sin(a), 0))
        blob(bm, "gold", d * 0.265 + V((0, 0, 0.42)), 0.025, jit=0)
        ring(bm, "gold", [(-0.007, 0.034), (-0.007, 0.048), (0.007, 0.048), (0.007, 0.034)], at=d * 0.285 + V((0, 0, 0.375)), sides=20, rot=d.to_track_quat("Z", "Y").to_matrix())
    soil(bm, disc(0.21, 24), 0.52, 0.1, 0.1)
    return done(bm)

def flower_drum(lv):
    """Eight-sided pot with blue tiles, for the pack's red flowers."""
    bm = dc.new_mesh(); R = 0.3; ap = R * math.cos(math.pi / 8)
    lathe(bm, "stone_dim", [(0, R + 0.05), (0.05, R + 0.05), (0.07, R + 0.02)], sides=8, rot=OCT)
    lathe(bm, "stone", [(0.06, R), (0.38, R), (0.38, R - 0.06), (0.28, R - 0.06)], sides=8, rot=OCT)
    ring(bm, "stone_rim", [(0.36, R - 0.07), (0.36, R + 0.02), (0.39, R + 0.045), (0.43, R + 0.045), (0.45, R + 0.02), (0.45, R - 0.07)], sides=8, rot=OCT)
    for k in range(8):
        m = rz(k * R45)
        dc.prism(bm, Z["stone_rim"], ARCH(0.092, 0.09, 0.345), -ap - 0.014, -ap + 0.02, matrix=m)
        dc.prism(bm, Z["tile"], ARCH(0.07, 0.1, 0.315), -ap - 0.02, -ap + 0.02, matrix=m)
        rosette(bm, "cream_tile", m @ V((0, -ap - 0.02, 0.2)), m.to_3x3() @ FACE, 0.045)
    soil(bm, disc(R - 0.05, 8, off=math.pi / 8), 0.42, 0.15, 0.15)
    return done(bm)

# ---------------------------------------------------------------- make
dc.reset_scene()
made = []
for name, make in (("Plant_RoseUrn", rose_urn), ("Plant_RosePot", rose_pot), ("Plant_RoseBox", rose_box), ("Plant_RoseTree", rose_tree), ("Plant_RoseVase", rose_vase),
                   ("Plant_FernBowl", fern_bowl), ("Plant_GlazedJar", glazed_jar), ("Plant_BrassPot", brass_pot), ("Plant_FlowerDrum", flower_drum)):
    lv = Leaves()
    ob = dc.make_object(name, make(lv), ZONES, ATLAS)
    lv.join(ob)
    dc.shade(ob, 40)
    made.append(ob)
print("TRIS", {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in made})
print("SIZE", {o.name: tuple(round(x, 2) for x in o.dimensions) for o in made})
dc.export_fbx(made, OUT_FBX)
dc.preview(made, OUT_RENDER, OUT_BLEND, row_width=9.0)
print("DONE")
