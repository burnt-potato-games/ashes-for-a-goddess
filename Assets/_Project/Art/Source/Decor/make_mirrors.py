# AI-assisted: Claude Code, 21.11.2026, palace decor piece 4 (mirrors: tall tiling mirror, wall mirror, hand mirror) for Merve. Reviewed by: pending.
# Builds the mirror set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_mirrors.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it). Frames use the pack's TFD_Atlas_1A material with the
# pack's own swatches (same palette as the throne and lattice screens; Merve: different woods are fine as long as they
# look like one pack). The glass is a second material slot "M_Decor_MirrorGlass" (a reflective URP material in Unity).
# Pieces (pivot at the bottom centre, width along X, height along Z, the glass faces -Y; metres):
#   Mirror_Tall  0.80 x 2.00 m, dark wood + gold, flat sides so several stand side by side as a mirror wall
#   Mirror_Wall  0.50 x 0.70 m, lighter wood + gold, hangs on a wall (back is flat)
#   Mirror_Hand  hand mirror lying on a table, glass up (gold frame, light wood handle)
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
ROW_Y = {"metal": 192, "wood": 64, "stone": 0}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

PALETTE = {
    "wood_dark": (swatch("wood", 2), 0.10, 0.45),    # TFD_Chair_01A
    "wood_lite": (swatch("wood", 4), 0.18, 0.53),    # TFD_Chair_01B
    "gold":      (swatch("metal", 10), 0.25, 0.80),  # TFD_Box_01A
    "stone":     (swatch("stone", 0), 0.25, 0.45),   # walls, altar
}
GLASS = 9   # zone of the glass faces -> material slot 1
VARIANTS = {
    "Mirror_Tall": {0: "wood_dark", 1: "wood_lite", 2: "gold", 4: "stone"},
    "Mirror_Wall": {0: "wood_lite", 1: "wood_dark", 2: "gold", 4: "stone"},
    "Mirror_Hand": {0: "gold", 1: "wood_lite", 2: "gold", 4: "stone"},
}
rng = random.Random(41)

# ---------------------------------------------------------------- helpers (same as make_throne.py)
def merge(bm, pb):
    tmp = bpy.data.meshes.new("tmp")
    pb.to_mesh(tmp)
    pb.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)

def new_part():
    pb = bmesh.new()
    return pb, pb.faces.layers.int.new("zone")

def box(bm, z, centre, size, bevel=0.0, rot=None):
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    for v in pb.verts:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if rot is not None:
            p = rot @ p
        v.co = p + Vector(centre)
    if bevel > 0:
        bmesh.ops.bevel(pb, geom=list(pb.verts) + list(pb.edges), offset=bevel, segments=1, affect="EDGES", profile=0.5)
    for f in pb.faces:
        f[pz] = z
    merge(bm, pb)

def lathe(bm, z, centre, profile, sides=10, axis="Z"):
    pb, pz = new_part()
    rings = []
    for h, r in profile:
        ring = []
        for a in (2 * math.pi * i / sides for i in range(sides)):
            local = Vector((math.cos(a) * r, math.sin(a) * r, h))
            if axis == "-Z":
                local = Vector((local.x, local.y, -local.z))
            ring.append(pb.verts.new(local + Vector(centre)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
    pb.faces.new(list(reversed(rings[0])))
    pb.faces.new(rings[-1])
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def prism(bm, z, outline, y0, y1):
    pb, pz = new_part()
    front = [pb.verts.new((x, y0, zz)) for x, zz in outline]
    back = [pb.verts.new((x, y1, zz)) for x, zz in outline]
    pb.faces.new(front)
    pb.faces.new(back)
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((front[i], front[j], back[j], back[i]))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def bar(bm, z, a, b, y, width, depth):
    a3, b3 = Vector((a[0], y, a[1])), Vector((b[0], y, b[1]))
    d = b3 - a3
    if d.length < 1e-3:
        return
    rot = Matrix.Rotation(-math.atan2(d.z, d.x), 3, "Y")
    box(bm, z, (a3 + b3) / 2, (d.length + width * 0.5, depth, width), rot=rot)

def band(bm, z, pts, y, width, depth, closed=True):
    seq = pts + ([pts[0]] if closed else [])
    for a, b in zip(seq[:-1], seq[1:]):
        bar(bm, z, a, b, y, width, depth)

def dome(bm, z, at, axis, r, h, sides=8):
    pb, pz = new_part()
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized()
    t2 = axis.cross(t1)
    at = Vector(at)
    ring = [pb.verts.new(at + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    mid = [pb.verts.new(at + axis * h * 0.6 + (t1 * math.cos(a) + t2 * math.sin(a)) * r * 0.75) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = pb.verts.new(at + axis * h)
    for i in range(sides):
        j = (i + 1) % sides
        pb.faces.new((ring[i], ring[j], mid[j], mid[i]))
        pb.faces.new((mid[i], mid[j], tip))
    pb.faces.new(list(reversed(ring)))
    for f in pb.faces:
        f[pz] = z
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def finial(bm, z, at, size):
    x, y, zz = at
    lathe(bm, z, (x, y, zz), [(0, size * 0.75), (size * 0.25, size * 0.75), (size * 0.35, size * 0.45),
                              (size * 0.9, size * 0.6), (size * 1.4, size * 0.35), (size * 1.9, size * 0.08), (size * 2.0, 0.0)], sides=8)

def arch_outline(half_w, z_bottom, spring, apex, n=8):
    rise = apex - spring
    right = [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    return [(-half_w, z_bottom), (half_w, z_bottom)] + right + [(-x, zz) for x, zz in reversed(right[:-1])]

def ellipse(rx, rz, cz, n=16):
    return [(math.cos(a) * rx, cz + math.sin(a) * rz) for a in (2 * math.pi * i / n for i in range(n))]

def glass_streaks(bm, outline_bottom, outline_top, half_w, y):
    """Two thin diagonal light streaks on the glass (the toon way to say 'mirror')."""
    for dx, w in ((-0.25, 0.05), (-0.05, 0.022)):
        x0 = half_w * dx
        a = (x0 - half_w * 0.35, outline_bottom)
        b = (x0 + half_w * 0.45, outline_top)
        bar(bm, GLASS, a, b, y, w, 0.002)

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount

def finish(bm):
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

# ---------------------------------------------------------------- pieces
def build_tall():
    """0.80 x 2.00 m standing mirror; its sides are flat at x = +-0.40 so modules join into a mirror wall."""
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    W, D = 0.80, 0.12
    hw = W / 2
    spring, apex = 1.52, 1.94
    box(bm, 4, (0, 0, 0.05), (W, D + 0.04, 0.10), bevel=0.012)                       # stone foot
    box(bm, 0, (0, 0, 0.14), (W, D, 0.08), bevel=0.012)                             # bottom rail
    box(bm, 2, (0, -D / 2 - 0.004, 0.14), (W - 0.16, 0.01, 0.025))                  # gold strip
    for sx in (-1, 1):
        box(bm, 0, (sx * (hw - 0.04), 0, (0.18 + spring) / 2), (0.08, D, spring - 0.18), bevel=0.012)
        finial(bm, 2, (sx * (hw - 0.04), 0, spring), 0.045)
    outer = arch_outline(hw - 0.04, spring, spring, apex)[2:]
    band(bm, 0, outer, 0.0, 0.08, D * 0.85, closed=False)
    finial(bm, 2, (0, 0, apex + 0.03), 0.05)
    # back board, glass, gold bead moulding around the glass
    prism(bm, 1, arch_outline(hw - 0.05, 0.16, spring, apex - 0.02), 0.02, 0.05)
    glass = arch_outline(hw - 0.09, 0.19, spring - 0.04, apex - 0.1)
    prism(bm, GLASS, glass, -0.005, 0.02)
    band(bm, 2, glass, -0.012, 0.022, 0.02)
    glass_streaks(bm, 0.35, 1.45, hw - 0.09, -0.008)
    # small rosettes where the arch meets the stiles
    for sx in (-1, 1):
        dome(bm, 2, (sx * (hw - 0.04), -D / 2, spring - 0.06), (0, -1, 0), 0.025, 0.015, sides=8)
    jitter(bm, 0.0012)
    finish(bm)
    return bm

def build_wall():
    """0.50 x 0.70 m wall mirror, flat back at y = +0.025."""
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    hw, spring, apex, D = 0.25, 0.42, 0.66, 0.05
    prism(bm, 1, arch_outline(hw - 0.01, 0.0, spring, apex), 0.0, D / 2)             # back plate
    outer = arch_outline(hw - 0.03, 0.03, spring, apex - 0.02)
    band(bm, 0, outer, -0.005, 0.055, D * 0.9)
    glass = arch_outline(hw - 0.07, 0.07, spring - 0.03, apex - 0.09)
    prism(bm, GLASS, glass, -0.012, 0.0)
    band(bm, 2, glass, -0.02, 0.016, 0.014)
    glass_streaks(bm, 0.12, 0.48, hw - 0.07, -0.014)
    # crest (small layered sun) and a drop at the bottom
    cz = apex + 0.04
    prism(bm, 2, [(math.cos(a) * 0.06, cz + math.sin(a) * 0.06) for a in (2 * math.pi * i / 12 for i in range(12))], -0.02, 0.01)
    prism(bm, 0, [(math.cos(a) * 0.035, cz + math.sin(a) * 0.035) for a in (2 * math.pi * i / 12 for i in range(12))], -0.03, -0.02)
    for i in range(7):
        a = math.pi * (i + 0.5) / 7
        r0, r1, w = 0.06, (0.11 if i % 2 == 0 else 0.09), 0.025
        p = [(math.cos(a) * r0 - math.sin(a) * w / 2, cz + math.sin(a) * r0 + math.cos(a) * w / 2),
             (math.cos(a) * r0 + math.sin(a) * w / 2, cz + math.sin(a) * r0 - math.cos(a) * w / 2),
             (math.cos(a) * r1, cz + math.sin(a) * r1)]
        prism(bm, 2, p, -0.012, 0.008)
    dome(bm, 2, (0, -0.01, 0.03), (0, 0, -1), 0.03, 0.05, sides=8)
    jitter(bm, 0.0008)
    finish(bm)
    # lift so the bottom drop sits at z = 0
    zmin = min(v.co.z for v in bm.verts)
    for v in bm.verts:
        v.co.z -= zmin
    return bm

def build_hand():
    """Hand mirror lying on a table, glass up."""
    bm = bmesh.new(); bm.faces.layers.int.new("zone")
    rx, rz, cz = 0.065, 0.085, 0.2
    prism(bm, 0, ellipse(rx + 0.012, rz + 0.012, cz, 20), 0.0, 0.016)              # gold back
    band(bm, 2, ellipse(rx + 0.008, rz + 0.008, cz, 20), -0.004, 0.016, 0.016)       # gold rim
    prism(bm, GLASS, ellipse(rx, rz, cz, 20), -0.006, 0.0)
    bar(bm, GLASS, (-0.03, cz - 0.05), (0.02, cz + 0.06), -0.0075, 0.012, 0.002)
    lathe(bm, 1, (0, 0.006, cz - rz - 0.012),
          [(0, 0.012), (0.02, 0.016), (0.03, 0.011), (0.08, 0.013), (0.1, 0.017), (0.11, 0.012), (0.12, 0.0)], sides=8, axis="-Z")
    dome(bm, 2, (0, 0.006, cz - rz - 0.012), (0, 0, 1), 0.017, 0.012, sides=8)
    finish(bm)
    # lay it down: glass faces up, resting on the table
    rot = Matrix.Rotation(math.radians(-90), 4, "X")
    for v in bm.verts:
        v.co = rot @ v.co
    zmin = min(v.co.z for v in bm.verts)
    cy = sum(v.co.y for v in bm.verts) / len(bm.verts)
    for v in bm.verts:
        v.co.z -= zmin
        v.co.y -= cy
    return bm

# ---------------------------------------------------------------- UVs: frame parts on the pack palette (own shade per
# part, bottom to top), glass faces on material slot 1 with simple planar UVs.
def apply_uvs(ob, variant):
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    zone = bm.faces.layers.int.get("zone")
    xs = [v.co.x for v in bm.verts]; zs = [v.co.z for v in bm.verts]; ys = [v.co.y for v in bm.verts]
    remaining = set(bm.faces)
    while remaining:
        seed = remaining.pop()
        piece, stack = {seed}, [seed]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in remaining:
                        remaining.discard(g)
                        piece.add(g)
                        stack.append(g)
        zmin = min(v.co.z for f in piece for v in f.verts)
        zmax = max(v.co.z for f in piece for v in f.verts)
        for f in piece:
            if f[zone] == GLASS:
                f.material_index = 1
                for loop in f.loops:
                    co = loop.vert.co
                    loop[uv].uv = ((co.x - min(xs)) / max(1e-6, max(xs) - min(xs)),
                                   (co.z - min(zs)) / max(1e-6, max(zs) - min(zs)) if variant != "Mirror_Hand"
                                   else (co.y - min(ys)) / max(1e-6, max(ys) - min(ys)))
                continue
            f.material_index = 0
            (sx, sy), t0, t1 = PALETTE[VARIANTS[variant][f[zone]]]
            for loop in f.loops:
                h = (loop.vert.co.z - zmin) / max(1e-6, zmax - zmin)
                t = t0 + (t1 - t0) * h
                u = (sx + 16 + ((loop.vert.co.x + loop.vert.co.y) * 9 % 8 - 4)) / ATLAS_PX
                v = (sy + 2 + t * 60) / ATLAS_PX
                loop[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

# ---------------------------------------------------------------- scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
atlas_img = bpy.data.images.load(ATLAS)
mat = bpy.data.materials.new("TFD_Atlas_1A")   # same name as the pack material; Unity remaps to it
mat.use_nodes = True
nt = mat.node_tree
for nd in list(nt.nodes):
    nt.nodes.remove(nd)
tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = atlas_img
diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
s2r = nt.nodes.new("ShaderNodeShaderToRGB")
ramp = nt.nodes.new("ShaderNodeValToRGB")
ramp.color_ramp.interpolation = "CONSTANT"
ramp.color_ramp.elements[0].color = (0.62, 0.58, 0.66, 1)
ramp.color_ramp.elements[1].position = 0.25; ramp.color_ramp.elements[1].color = (1.0, 0.98, 0.94, 1)
mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"; mul.inputs[0].default_value = 1.0
emit = nt.nodes.new("ShaderNodeEmission")
out = nt.nodes.new("ShaderNodeOutputMaterial")
nt.links.new(diff.outputs[0], s2r.inputs[0]); nt.links.new(s2r.outputs[0], ramp.inputs[0])
nt.links.new(tex.outputs[0], mul.inputs[6]); nt.links.new(ramp.outputs[0], mul.inputs[7])
nt.links.new(mul.outputs[2], emit.inputs[0]); nt.links.new(emit.outputs[0], out.inputs[0])
glass_mat = bpy.data.materials.new("M_Decor_MirrorGlass")   # Unity remaps to the reflective URP material
glass_mat.use_nodes = True
bsdf = glass_mat.node_tree.nodes["Principled BSDF"]
bsdf.inputs["Base Color"].default_value = (0.78, 0.86, 0.92, 1)
bsdf.inputs["Metallic"].default_value = 1.0
bsdf.inputs["Roughness"].default_value = 0.05

builders = {"Mirror_Tall": build_tall, "Mirror_Wall": build_wall, "Mirror_Hand": build_hand}
objects = []
for name, make in builders.items():
    ob = new_object(name, make())
    ob.data.materials.append(mat)
    ob.data.materials.append(glass_mat)
    apply_uvs(ob, name)
    for p in ob.data.polygons:
        p.use_smooth = False
    objects.append(ob)
print("TRIS", {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects})
print("SIZE", {ob.name: tuple(round(d, 3) for d in ob.dimensions) for ob in objects})

bpy.ops.object.select_all(action="DESELECT")
for ob in objects:
    ob.location = (0, 0, 0)
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")

# ---------------------------------------------------------------- preview render: three tall modules side by side,
# a wall mirror and a hand mirror on a little stand.
tall = bpy.data.objects["Mirror_Tall"]
for i, x in enumerate((-1.9, -1.1)):
    dup = tall.copy(); dup.data = tall.data; scene.collection.objects.link(dup); dup.location = (x, 0.2, 0)
tall.location = (-0.3, 0.2, 0)
bpy.data.objects["Mirror_Wall"].location = (0.9, 0.5, 1.0)
stand_me = bpy.data.meshes.new("Stand"); bms = bmesh.new(); bmesh.ops.create_cube(bms, size=1.0)
for v in bms.verts:
    v.co = Vector((v.co.x * 0.5, v.co.y * 0.4, v.co.z * 0.75 + 0.375))
bms.to_mesh(stand_me); bms.free()
stand = bpy.data.objects.new("Stand", stand_me); scene.collection.objects.link(stand); stand.location = (1.9, -0.2, 0)
sm = bpy.data.materials.new("StandPreview"); sm.use_nodes = True
sm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.45, 0.28, 0.18, 1)
stand_me.materials.append(sm)
bpy.data.objects["Mirror_Hand"].location = (1.9, -0.2, 0.75)
bpy.data.objects["Mirror_Hand"].rotation_euler = (0, 0, math.radians(30))
wall_me = bpy.data.meshes.new("Wall")
bmw = bmesh.new(); bmesh.ops.create_grid(bmw, x_segments=1, y_segments=1, size=4.0); bmw.to_mesh(wall_me); bmw.free()
wall = bpy.data.objects.new("Wall", wall_me); scene.collection.objects.link(wall)
wall.location = (0, 0.53, 2.0); wall.rotation_euler = (math.radians(90), 0, 0)
wm = bpy.data.materials.new("WallPreview"); wm.use_nodes = True
wm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.78, 0.55, 0.38, 1)
wall_me.materials.append(wm)
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=6.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)
sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-25))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 30
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.0, -4.4, 1.6)
cam.rotation_euler = (Vector((0.0, 0.3, 1.0)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam
world = bpy.data.worlds.new("W"); world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.35, 0.32, 0.40, 1)
scene.world = world
engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else engines[0]
scene.render.resolution_x, scene.render.resolution_y = 1600, 900
scene.render.image_settings.file_format = "JPEG"
scene.render.image_settings.quality = 90
scene.view_settings.view_transform = "Standard"
scene.render.filepath = OUT_RENDER
bpy.ops.render.render(write_still=True)
bpy.ops.wm.save_as_mainfile(filepath=OUT_BLEND)
print("DONE")
