# AI-assisted: Claude Code, 22.11.2026, custom dancer outfits for Sahra and Zafir on the Quaternius Universal rig (Merve: "use blender to model them new clothes that are more fitting to their characters"). Reviewed by: pending.
#   blender -b --factory-startup --python make_outfits.py -- <quaternius base dir> <out dir> <render dir>
# For each character it imports the Quaternius base body (armature + body), builds the outfit pieces from the body
# itself (so they fit and carry the body's skin weights, i.e. they follow every Universal Animation Library clip),
# adds loose parts (sash ends, tassels, coins, bangles, veil, sheath) with bone weights, removes the skin the clothes
# hide (no poking through), and exports armature + outfit + remaining skin as one FBX for Unity.
# Looks from the GDD: Sahra (dancer disguise, "Little Ember"): ember red and gold silks, veil, anklets.
# Zafir (dancer, secretly a blade): dark indigo and old gold, cream shirt, open vest, sash with a knife sheath.
import bpy, bmesh, math, os, re, sys
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
BASE_DIR, OUT_DIR, RENDER_DIR = args[:3]

# Flat toon colours (Unity makes URP Lit materials with the same names; these are only for the Blender preview).
COLOURS = {
    "M_Dancer_Ember": (0.78, 0.2, 0.09, 1), "M_Dancer_EmberDark": (0.45, 0.08, 0.05, 1), "M_Dancer_Gold": (0.85, 0.62, 0.22, 1),
    "M_Dancer_Veil": (0.9, 0.35, 0.22, 1), "M_Dancer_Cream": (0.88, 0.8, 0.66, 1), "M_Dancer_Indigo": (0.12, 0.13, 0.32, 1),
    "M_Dancer_IndigoDark": (0.07, 0.07, 0.17, 1), "M_Dancer_Leather": (0.32, 0.2, 0.12, 1),
}

def mat(name):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = COLOURS[name]
    return m

# ---------------------------------------------------------------- body helpers
def load(fbx):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=fbx)
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    return arm, body

class Body:
    """World positions, outward directions and bone weights of the body's vertices (rest pose)."""
    def __init__(self, ob, arm):
        self.ob = ob
        names = [g.name for g in ob.vertex_groups]
        mw = ob.matrix_world
        self.pos = [mw @ v.co for v in ob.data.vertices]
        nrm = [(mw.to_3x3() @ v.normal).normalized() for v in ob.data.vertices]
        self.w = [{names[g.group]: g.weight for g in v.groups if g.weight > 0.0} for v in ob.data.vertices]
        # Twist bones (thigh_twist_01_l, upperarm_twist_01_r, ...) count as their limb for the region tests.
        self.cw = []
        for w in self.w:
            c = {}
            for g, x in w.items():
                k = re.sub(r"_twist_[0-9]+", "", g)
                c[k] = c.get(k, 0.0) + x
            total = sum(c.values()) or 1.0   # the Quaternius weights are not normalised (knee: 0.48 in total)
            self.cw.append({k: x / total for k, x in c.items()})
        # Seams split vertices (same place, different normals): weld their normals so pushed clothes never tear.
        key = lambda p: (round(p.x, 4), round(p.y, 4), round(p.z, 4))
        acc = {}
        for i, p in enumerate(self.pos):
            acc[key(p)] = acc.get(key(p), Vector()) + nrm[i]
        bones = {b.name: (arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local) for b in arm.data.bones}
        self.nrm, self.axis, self.main = [], [], []
        for i, p in enumerate(self.pos):
            n = acc[key(p)].normalized()
            axis_point, main = p.copy(), ""
            if self.w[i]:   # always outward: away from the main bone's axis
                main = max(self.w[i], key=self.w[i].get)
                h, t = bones.get(main, (p, p))
                seg = t - h
                k = 0.0 if seg.length_squared < 1e-9 else max(0.0, min(1.0, (p - h).dot(seg) / seg.length_squared))
                axis_point = h + seg * k
                radial = p - axis_point
                if radial.length > 1e-4 and n.dot(radial) < 0.0:
                    n = -n
            self.nrm.append(n)
            self.axis.append(axis_point)
            self.main.append(re.sub(r"_twist_[0-9]+", "", main))

    def bone(self, i, *names):
        return sum(self.cw[i].get(n, 0.0) for n in names)

def face_ok(body, poly, pred):
    return all(pred(i) for i in poly.vertices)

def garment(arm, body_ob, B, name, pred, offset, material, smooth_steps=0, shape=None, face_pred=None):
    """Copy of the body keeping only faces whose vertices all satisfy pred(i) (and face_pred(poly) if given), pushed out
    along the normals by offset(i), or moved by shape(i) (a world-space displacement) where given."""
    ob = body_ob.copy()
    ob.data = body_ob.data.copy()
    ob.name = ob.data.name = name
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    inv = ob.matrix_world.inverted().to_3x3()
    orig = bm.verts.layers.int.new("orig")
    for v in bm.verts:   # offsets first, while the indices still match the body
        v[orig] = v.index
        v.co += inv @ (shape(v.index) if shape else B.nrm[v.index] * offset(v.index))
    keep = {p.index for p in body_ob.data.polygons if face_ok(B, p, pred) and (face_pred is None or face_pred(p))}
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
    bmesh.ops.remove_doubles(bm, verts=list(bm.verts), dist=0.0005)
    for _ in range(smooth_steps):   # softens toes and creases (shoes, cloth)
        bmesh.ops.smooth_vert(bm, verts=list(bm.verts), factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    # Lip: fold every open edge back down to the skin, so no gap shows between the cloth's edge and the body.
    edges = [e for e in bm.edges if e.is_boundary]
    if edges:
        new = bmesh.ops.extrude_edge_only(bm, edges=edges)["geom"]
        for v in (g for g in new if isinstance(g, bmesh.types.BMVert)):
            i = v[orig]
            v.co = ob.matrix_world.inverted() @ (B.pos[i] - B.nrm[i] * 0.004)   # just under the skin's surface
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.materials.clear()
    ob.data.materials.append(mat(material))
    for p in ob.data.polygons:
        p.use_smooth = True
    return ob, keep

def remainder(body_ob, covered, name):
    """The body without the faces the clothes cover."""
    ob = body_ob.copy()
    ob.data = body_ob.data.copy()
    ob.name = ob.data.name = name
    bpy.context.scene.collection.objects.link(ob)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index in covered], context="FACES")
    bm.to_mesh(ob.data)
    bm.free()
    return ob

def rigged(arm, name, build, weights, material):
    """A new mesh (built into a bmesh by build(bm)) skinned with weights(world_pos) -> {bone: weight}."""
    bm = bmesh.new()
    build(bm)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = arm
    ob.matrix_parent_inverse = arm.matrix_world.inverted()
    mod = ob.modifiers.new("Armature", "ARMATURE")
    mod.object = arm
    groups = {}
    for v in me.vertices:
        for bone, w in weights(ob.matrix_world @ v.co).items():
            if bone not in groups:
                groups[bone] = ob.vertex_groups.new(name=bone)
            groups[bone].add([v.index], w, "REPLACE")
    me.materials.append(mat(material))
    for p in me.polygons:
        p.use_smooth = True
    return ob

def ring(bm, centre, axis, radius, tube, sides=12, segs=6):
    """A torus (bangles, cuffs) around 'axis' at 'centre'."""
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized(); t2 = axis.cross(t1)
    rows = []
    for i in range(sides):
        a = 2 * math.pi * i / sides
        c = Vector(centre) + (t1 * math.cos(a) + t2 * math.sin(a)) * radius
        out = (c - Vector(centre)).normalized()
        rows.append([bm.verts.new(c + (out * math.cos(b) + axis * math.sin(b)) * tube) for b in (2 * math.pi * k / segs for k in range(segs))])
    for i in range(sides):
        for k in range(segs):
            a, b = rows[i], rows[(i + 1) % sides]
            bm.faces.new((a[k], a[(k + 1) % segs], b[(k + 1) % segs], b[k]))

def disc(bm, centre, normal, r, sides=6, thick=0.003):
    n = Vector(normal).normalized()
    t1 = n.orthogonal().normalized(); t2 = n.cross(t1)
    front = [bm.verts.new(Vector(centre) + (t1 * math.cos(a) + t2 * math.sin(a)) * r + n * thick) for a in (2 * math.pi * i / sides for i in range(sides))]
    back = [bm.verts.new(Vector(centre) + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    bm.faces.new(front); bm.faces.new(list(reversed(back)))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((back[i], back[j], front[j], front[i]))

def prism(bm, a, b, r, sides=6):
    """A closed round bar from a to b (knife grip, guard)."""
    a, b = Vector(a), Vector(b)
    axis = (b - a).normalized()
    t1 = axis.orthogonal().normalized(); t2 = axis.cross(t1)
    ra = [bm.verts.new(a + (t1 * math.cos(x) + t2 * math.sin(x)) * r) for x in (2 * math.pi * i / sides for i in range(sides))]
    rb = [bm.verts.new(b + (t1 * math.cos(x) + t2 * math.sin(x)) * r) for x in (2 * math.pi * i / sides for i in range(sides))]
    bm.faces.new(list(reversed(ra))); bm.faces.new(rb)
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ra[i], ra[j], rb[j], rb[i]))

def cone(bm, top, length, r, sides=8):
    """A tassel: a small cone hanging down from 'top'."""
    top = Vector(top)
    ring_v = [bm.verts.new(top + Vector((math.cos(a) * r, math.sin(a) * r, 0))) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = bm.verts.new(top - Vector((0, 0, length)))
    cap = bm.verts.new(top + Vector((0, 0, 0.01)))
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ring_v[i], ring_v[j], tip)[::-1])
        bm.faces.new((ring_v[i], ring_v[j], cap))

def panel(bm, rows):
    """Grid surface from a list of rows of points (veil, sash ends)."""
    vs = [[bm.verts.new(p) for p in row] for row in rows]
    for r in range(len(vs) - 1):
        for c in range(len(vs[r]) - 1):
            bm.faces.new((vs[r][c], vs[r][c + 1], vs[r + 1][c + 1], vs[r + 1][c]))

def nearest_weights(B, pos, k=3):
    """Skin weights at a point: blended from the nearest body vertices (for loose parts that sit on the body)."""
    best = sorted(range(len(B.pos)), key=lambda i: (B.pos[i] - pos).length_squared)[:k]
    acc = {}
    for i in best:
        for g, w in B.w[i].items():
            acc[g] = acc.get(g, 0.0) + w / k
    total = sum(acc.values()) or 1.0
    top = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
    s = sum(w for _, w in top) or 1.0
    return {g: w / s for g, w in top}

def smooth(t):
    t = max(0.0, min(1.0, t))
    return t * t * (3 - 2 * t)

# ---------------------------------------------------------------- Sahra
def build_sahra(B, arm, body):
    covered = set()
    LEGS = ("pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r")
    TORSO = ("spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "pelvis")
    # Fitted bodice with short sleeves (to the middle of the upper arm), up to a modest neckline.
    def bodice_pred(i):
        p = B.pos[i]
        upper = B.bone(i, *TORSO, "upperarm_l", "upperarm_r") > 0.6
        return upper and 0.93 < p.z < 1.47 and abs(p.x) < 0.27 and B.bone(i, "neck_01", "Head") < 0.3
    bodice, k1 = garment(arm, body, B, "Sahra_Bodice", bodice_pred, lambda i: 0.01, "M_Dancer_Ember", smooth_steps=3)
    covered |= k1
    # Wide hip sash over the waistline.
    sash_pred = lambda i: 0.885 < B.pos[i].z < 0.995 and B.bone(i, *LEGS, *TORSO) > 0.6
    sash, k2 = garment(arm, body, B, "Sahra_Sash", sash_pred, lambda i: 0.032, "M_Dancer_Gold")
    covered |= k2
    # Harem trousers: tight at the waist and the ankle cuff, billowing over the knee and the calf.
    def trousers_pred(i):
        return B.pos[i].z < 0.93 and B.pos[i].z > 0.085 and B.bone(i, *LEGS) > 0.5
    def trousers_shape(i):
        # Round, even billow around each leg's bone (pushing along the normals inflated the muscles into lumps when
        # the knees bend), kept smaller on the inner side so the two legs never overlap.
        p, z = B.pos[i], B.pos[i].z
        billow = smooth((0.86 - z) / 0.3) * smooth((z - 0.12) / 0.18)
        if not B.main[i].startswith(("thigh", "calf")):
            return B.nrm[i] * 0.008
        radial = p - B.axis[i]
        radial.z = 0.0
        r = radial.length
        if r < 1e-4:
            return B.nrm[i] * 0.008
        d = radial / r
        inner = d.x * (1 if B.axis[i].x > 0 else -1) < -0.3
        target = 0.08 if inner else 0.118
        new_r = r + 0.008 + billow * max(0.0, target - r)
        return d * (new_r - r)
    trousers, k3 = garment(arm, body, B, "Sahra_Trousers", trousers_pred, None, "M_Dancer_EmberDark", smooth_steps=2, shape=trousers_shape)
    covered |= k3
    # Soft slippers.
    slip_pred = lambda i: B.pos[i].z < 0.11 and B.bone(i, "foot_l", "foot_r", "ball_l", "ball_r", "calf_l", "calf_r") > 0.5
    slippers, k4 = garment(arm, body, B, "Sahra_Slippers", slip_pred, lambda i: 0.01, "M_Dancer_Gold", smooth_steps=12)
    covered |= k4
    remainder(body, covered, "Sahra_Skin")

    # Coins along the bodice hem, a sash knot with hanging ends and tassels, gold cuffs and bangles, the veil.
    hem = [i for i in range(len(B.pos)) if abs(B.pos[i].z - 0.99) < 0.012 and B.bone(i, *TORSO) > 0.6]
    def coins(bm):
        used = []
        for i in sorted(hem, key=lambda i: math.atan2(B.pos[i].y, B.pos[i].x)):
            if all((B.pos[i] - u).length > 0.045 for u in used):
                used.append(B.pos[i])
                disc(bm, B.pos[i] + B.nrm[i] * 0.045 + Vector((0, 0, -0.025)), B.nrm[i], 0.011)
    rigged(arm, "Sahra_Coins", coins, lambda p: nearest_weights(B, p), "M_Dancer_Gold")
    side = -1.0   # knot on her left hip
    hip = Vector((side * 0.17, 0.02, 0.92))
    def sash_ends(bm):
        for dx, length in ((-0.025, 0.34), (0.03, 0.28)):
            rows = []
            for r in range(7):
                t = r / 6
                z = hip.z - 0.03 - t * length
                x = hip.x + side * 0.025 * t + dx
                w = 0.028 * (1 - 0.35 * t)
                y = hip.y + 0.085 + 0.025 * t
                rows.append([Vector((x - w, y, z)), Vector((x, y + 0.006, z)), Vector((x + w, y, z))])
            panel(bm, rows)
            cone(bm, (hip.x + side * 0.025 + dx, hip.y + 0.11, hip.z - 0.03 - length), 0.07, 0.014)   # tassel
        disc(bm, Vector((hip.x, hip.y + 0.085, hip.z - 0.015)), (0, 1, 0), 0.035, sides=8, thick=0.03)   # knot
    rigged(arm, "Sahra_SashEnds", sash_ends, lambda p: {"pelvis": 1.0}, "M_Dancer_Gold")
    def jewellery(bm):
        for s in (-1, 1):
            ring(bm, (s * 0.6, -0.055, 1.418), (1, 0, 0), 0.036, 0.007)
            ring(bm, (s * 0.57, -0.055, 1.418), (1, 0, 0), 0.034, 0.005)
            ring(bm, (s * 0.111, -0.07, 0.105), (0, 0, 1), 0.05, 0.008)    # gathered trouser cuff / anklet
    rigged(arm, "Sahra_Bangles", jewellery, lambda p: {("lowerarm_l" if p.x < 0 else "lowerarm_r") if p.z > 1.2 else ("calf_l" if p.x < 0 else "calf_r"): 1.0}, "M_Dancer_Gold")
    # Veil: from the back of her buns down over the shoulders.
    def veil(bm):
        rows = []
        for r in range(9):
            t = r / 8
            z = 1.72 - t * 0.4
            y = -0.1 - 0.035 * math.sin(t * math.pi) - 0.05 * t
            half = 0.06 + 0.11 * smooth(t)
            rows.append([Vector((x, y - 0.03 * (1 - (x / half) ** 2), z)) for x in (half * (c / 3 - 1) for c in range(7))])
        panel(bm, rows)
    def veil_w(p):
        t = max(0.0, min(1.0, (1.72 - p.z) / 0.4))
        if t < 0.35:
            return {"Head": 1.0}
        if t < 0.7:
            return {"Head": 0.5, "neck_01": 0.5}
        return {"neck_01": 0.4, "spine_03": 0.6}
    rigged(arm, "Sahra_Veil", veil, veil_w, "M_Dancer_Veil")

# ---------------------------------------------------------------- Zafir
def build_zafir(B, arm, body):
    covered = set()
    LEGS = ("pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r")
    TORSO = ("spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "pelvis")
    ARMS = ("upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r")
    # Loose cream shirt with long sleeves to the wrist.
    def shirt_pred(i):
        p = B.pos[i]
        return 0.93 < p.z < 1.52 and B.bone(i, *TORSO, *ARMS) > 0.6 and B.bone(i, "hand_l", "hand_r", "neck_01", "Head") < 0.3
    def shirt_off(i):
        p = B.pos[i]
        sleeve = smooth((abs(p.x) - 0.3) / 0.3) if p.z > 1.3 else 0.0
        return 0.01 + 0.018 * sleeve
    shirt, k1 = garment(arm, body, B, "Zafir_Shirt", shirt_pred, shirt_off, "M_Dancer_Cream", smooth_steps=3)
    covered |= k1
    # Open vest over it (torso only, open at the front).
    def vest_pred(i):
        p = B.pos[i]
        open_front = p.y > 0.02 and abs(p.x) < 0.06
        return 0.9 < p.z < 1.5 and B.bone(i, *TORSO) > 0.7 and abs(p.x) < 0.22 and not open_front and B.bone(i, "neck_01") < 0.2
    vest, _ = garment(arm, body, B, "Zafir_Vest", vest_pred, lambda i: 0.032, "M_Dancer_Indigo")
    # Sirwal trousers (fuller in the seat, gathered into the boots).
    def trousers_pred(i):
        return 0.3 < B.pos[i].z < 0.96 and B.bone(i, *LEGS) > 0.5
    def trousers_off(i):
        z = B.pos[i].z
        return 0.01 + 0.045 * smooth((0.98 - z) / 0.25) * smooth((z - 0.32) / 0.2)
    trousers, k2 = garment(arm, body, B, "Zafir_Trousers", trousers_pred, trousers_off, "M_Dancer_IndigoDark")
    covered |= k2
    sash_pred = lambda i: 0.905 < B.pos[i].z < 1.03 and B.bone(i, *LEGS, *TORSO) > 0.6
    sash, k3 = garment(arm, body, B, "Zafir_Sash", sash_pred, lambda i: 0.04, "M_Dancer_Gold")
    covered |= k3
    boots_pred = lambda i: B.pos[i].z < 0.36 and B.bone(i, "calf_l", "calf_r", "foot_l", "foot_r", "ball_l", "ball_r") > 0.5
    boots, k4 = garment(arm, body, B, "Zafir_Boots", boots_pred, lambda i: 0.018, "M_Dancer_Leather", smooth_steps=6)
    covered |= k4
    wraps_pred = lambda i: 0.5 < abs(B.pos[i].x) < 0.66 and B.pos[i].z > 1.3 and B.bone(i, "lowerarm_l", "lowerarm_r") > 0.6
    wraps, _ = garment(arm, body, B, "Zafir_ArmWraps", wraps_pred, lambda i: 0.04, "M_Dancer_Leather", smooth_steps=2)
    remainder(body, covered, "Zafir_Skin")

    side = 1.0   # sash end and sheath on his right hip
    hip = Vector((side * 0.18, 0.0, 0.95))
    def sash_end(bm):
        rows = []
        for r in range(6):
            t = r / 5
            z = hip.z - t * 0.32
            x = hip.x + side * 0.03 * t
            rows.append([Vector((x - 0.03 * (1 - 0.3 * t), hip.y + 0.1, z)), Vector((x + 0.03 * (1 - 0.3 * t), hip.y + 0.11, z))])
        panel(bm, rows)
        disc(bm, Vector((hip.x, hip.y + 0.1, hip.z)), (0, 1, 0), 0.045, sides=8, thick=0.035)
    rigged(arm, "Zafir_SashEnd", sash_end, lambda p: {"pelvis": 1.0}, "M_Dancer_Gold")
    # Embroidered gold trim along the vest's open front and its hem: the vest faces at those edges, a little further out.
    def on_vest_edge(poly):
        return any((B.pos[i].y > 0.0 and abs(B.pos[i].x) < 0.1) or B.pos[i].z < 0.95 for i in poly.vertices)
    garment(arm, body, B, "Zafir_VestTrim", vest_pred, lambda i: 0.037, "M_Dancer_Gold", face_pred=on_vest_edge)
    # Small knife sheath at the left hip (empty: the knife is a separate prop Sahra can take).
    sheath_at = Vector((-0.2, 0.06, 0.86))
    def sheath(bm):
        pts = [(0, 0.0), (0.03, 0.02), (0.022, 0.2), (0.0, 0.24), (-0.022, 0.2), (-0.03, 0.02)]
        rot = Matrix.Rotation(math.radians(18), 3, "Y")
        front = [bm.verts.new(sheath_at + rot @ Vector((x, 0.012, -z))) for x, z in pts]
        back = [bm.verts.new(sheath_at + rot @ Vector((x, -0.012, -z))) for x, z in pts]
        bm.faces.new(front); bm.faces.new(list(reversed(back)))
        for i in range(len(pts)):
            j = (i + 1) % len(pts)
            bm.faces.new((back[i], back[j], front[j], front[i]))
    rigged(arm, "Zafir_Sheath", sheath, lambda p: {"pelvis": 0.6, "thigh_l": 0.4}, "M_Dancer_Leather")
    def sheath_tip(bm):
        disc(bm, sheath_at + Matrix.Rotation(math.radians(18), 3, "Y") @ Vector((0, 0.0, -0.245)), (0, 1, 0), 0.016, sides=6, thick=0.02)
        ring(bm, sheath_at + Vector((0, 0, 0.005)), (0, 0, 1), 0.035, 0.006)
    rigged(arm, "Zafir_SheathGold", sheath_tip, lambda p: {"pelvis": 0.6, "thigh_l": 0.4}, "M_Dancer_Gold")
    # The knife's hilt in the sheath (its own mesh, so the Chapter 2 variant can hide it: the sheath is empty there).
    up = Matrix.Rotation(math.radians(18), 3, "Y") @ Vector((0, 0, 1))
    def hilt(bm):
        prism(bm, sheath_at + up * 0.01, sheath_at + up * 0.1, 0.011, sides=6)                     # grip
        prism(bm, sheath_at + up * 0.012 + Vector((-0.035, 0, 0)), sheath_at + up * 0.012 + Vector((0.035, 0, 0)), 0.008, sides=6)   # guard
        ring(bm, sheath_at + up * 0.105, up, 0.012, 0.008, sides=8, segs=5)                           # pommel
    rigged(arm, "Zafir_KnifeHilt", hilt, lambda p: {"pelvis": 0.6, "thigh_l": 0.4}, "M_Dancer_Gold")

# ---------------------------------------------------------------- export + preview
def export_and_render(arm, name, style="Dancer"):
    keep = [o for o in bpy.data.objects if o.type == "MESH" and (o.name.startswith(name + "_") or o.name in ("Eyes", "Eyebrows"))]
    for o in list(bpy.data.objects):
        if o.type == "MESH" and o not in keep and o.name not in ("Eyes", "Eyebrows"):
            bpy.data.objects.remove(o, do_unlink=True)   # the original full body
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    for o in keep:
        o.select_set(True)
    path = os.path.join(OUT_DIR, "Outfit_%s_%s.fbx" % (name, style))
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"ARMATURE", "MESH"}, add_leaf_bones=False,
                             axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_anim=False,
                             mesh_smooth_type="FACE", use_armature_deform_only=False, path_mode="STRIP")
    print("EXPORT", path, [o.name for o in keep], "tris", sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in keep))
    # preview renders (rest pose): front and side
    scene = bpy.context.scene
    world = bpy.data.worlds.new("W"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.25, 0.22, 0.27, 1)
    scene.world = world
    sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN")); scene.collection.objects.link(sun)
    sun.data.energy = 3.0; sun.rotation_euler = (math.radians(55), 0, math.radians(30))
    skin = bpy.data.materials.new("SkinPreview"); skin.use_nodes = True
    skin.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.36, 0.26, 1)
    for o in bpy.data.objects:
        if o.type == "MESH" and (o.name.endswith("_Skin") or o.name in ("Eyes", "Eyebrows")):
            o.data.materials.clear(); o.data.materials.append(skin)
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam)
    cam.data.lens = 50
    scene.camera = cam
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else engines[0]
    scene.render.resolution_x, scene.render.resolution_y = 900, 1200
    scene.render.image_settings.file_format = "JPEG"
    scene.view_settings.view_transform = "Standard"
    for view, loc in (("front", (0.0, 4.2, 0.95)), ("side", (4.2, 0.0, 0.95)), ("back", (0.0, -4.2, 0.95))):
        cam.location = loc
        cam.rotation_euler = (Vector((0, 0, 0.9)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = os.path.join(RENDER_DIR, "Outfit_%s_%s_blender_%s.jpg" % (name, style, view))
        bpy.ops.render.render(write_still=True)

if __name__ == "__main__" and not globals().get("OUTFITS_AS_LIBRARY"):
    for who, fbx, builder in (("Sahra", "Superhero_Female_FullBody.fbx", build_sahra), ("Zafir", "Superhero_Male_FullBody.fbx", build_zafir)):
        arm, body = load(os.path.join(BASE_DIR, fbx))
        B = Body(body, arm)
        builder(B, arm, body)
        export_and_render(arm, who)
    print("DONE")
