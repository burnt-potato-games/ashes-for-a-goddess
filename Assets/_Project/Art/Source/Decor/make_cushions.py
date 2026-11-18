# AI-assisted: Claude Code, 18.11.2026, palace decor piece 1 (floor cushions) for Merve. Reviewed by: pending.
# Builds the floor cushion set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_cushions.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it, so Unity never tries to import .blend files).
# Colour comes from the Toon pack's own atlas (TFD_Atlas_1A): every face is UV-mapped onto one of the
# little gradient swatches in the atlas' bottom-left palette (light at the top, dark at the bottom),
# so in Unity the meshes use the pack's TFD_Atlas_1A material and toon ramp unchanged.
import bpy, bmesh, math, random, sys
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
# Swatch columns are 32 px wide, rows 64 px tall (y measured from the atlas bottom, like Blender UVs).
ROW_Y = {"clay": 320, "cloth": 256, "metal": 192, "wood": 64}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

COLOURS = {
    "burgundy": swatch("cloth", 9),
    "greyblue": swatch("cloth", 0),
    "orange":   swatch("cloth", 5),
    "gold":     swatch("metal", 10),
    "cream":    swatch("cloth", 3),
    "rust":     swatch("cloth", 1),
}
# (body colour, trim colour, how far down the gradient the body sits: 0 = light top, 1 = dark bottom)
VARIANTS = {
    "A": ("burgundy", "gold", 0.80),   # burgundy with gold trim
    "B": ("greyblue", "cream", 0.15),  # grey-blue with cream trim
    "C": ("orange", "burgundy", 0.10), # warm orange with burgundy trim
}

rng = random.Random(7)

# ---------------------------------------------------------------- helpers
def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob

def ring_square(n, half, exponent=5.0):
    """Rounded square (superellipse) outline with n points, half-size 'half'."""
    pts = []
    for i in range(n):
        a = 2 * math.pi * (i + 0.5) / n
        c, s = math.cos(a), math.sin(a)
        x = math.copysign(abs(c) ** (2 / exponent), c) * half
        y = math.copysign(abs(s) ** (2 / exponent), s) * half
        pts.append((x, y))
    return pts

def loft(bm, rings, close_bottom=True, close_top=True):
    """rings: list of lists of Vector (same length). Returns faces with a 'zone' tag left to the caller."""
    verts = [[bm.verts.new(p) for p in r] for r in rings]
    faces = []
    n = len(rings[0])
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            faces.append(bm.faces.new((verts[k][i], verts[k][j], verts[k + 1][j], verts[k + 1][i])))
    if close_bottom:
        faces.append(bm.faces.new(list(reversed(verts[0]))))
    if close_top:
        faces.append(bm.faces.new(verts[-1]))
    return faces

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount

def triangulate_ngons(bm):
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big, quad_method="BEAUTY", ngon_method="BEAUTY")

# ---------------------------------------------------------------- square cushion (0.6 x 0.6 x 0.15)
def build_square():
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")  # 0 body, 1 trim
    half, H, n = 0.30, 0.15, 28
    outline = ring_square(n, 1.0)
    # Profile from the bottom centre round the side to the top centre: (radius factor, height).
    profile = [(0.30, 0.012), (0.62, 0.016), (0.86, 0.028), (0.97, 0.052),
               (1.00, 0.075),
               (0.97, 0.100), (0.86, 0.124), (0.62, 0.140), (0.30, 0.150)]
    rings = []
    for r, z in profile:
        ring = []
        for (x, y) in outline:
            corner = (abs(x) * abs(y)) ** 2           # 1 at the corners, 0 mid-side
            zz = 0.075 + (z - 0.075) * (1 - 0.45 * corner)  # corners are pinched thinner
            bulge = 1 + 0.04 * (1 - corner) * (1 - abs(z - 0.075) / 0.075)  # sides puff out a little
            ring.append(Vector((x * half * r * bulge, y * half * r * bulge, zz)))
        rings.append(ring)
    for f in loft(bm, rings):
        f[zone] = 0

    # Stitched seam band round the middle: a flat little tube following the side.
    band_rings = []
    for dz, out in ((-0.010, 0.000), (0.0, 0.010), (0.010, 0.000)):
        ring = []
        for (x, y) in outline:
            corner = (abs(x) * abs(y)) ** 2
            bulge = 1 + 0.04 * (1 - corner)
            ring.append(Vector((x * (half * bulge + out), y * (half * bulge + out), 0.075 + dz)))
        band_rings.append(ring)
    for f in loft(bm, band_rings, close_bottom=False, close_top=False):
        f[zone] = 1

    # Corner tassels: knot + hanging cone, pointing out of each corner.
    for sx in (-1, 1):
        for sy in (-1, 1):
            base = Vector((sx * half * 0.93, sy * half * 0.93, 0.075))
            out = Vector((sx, sy, 0)).normalized()
            add_tassel(bm, zone, base + out * 0.025, out)
    jitter(bm, 0.003)
    triangulate_ngons(bm)
    return bm

def add_tassel(bm, zone, at, out):
    """Knot (squashed octahedron) and a 6-sided cone hanging down and slightly outwards."""
    k = 0.022
    knot = [at + Vector((k, 0, 0)), at + Vector((0, k, 0)), at + Vector((-k, 0, 0)), at + Vector((0, -k, 0))]
    top, bot = at + Vector((0, 0, k * 0.55)), at + Vector((0, 0, -k * 0.6))
    kv = [bm.verts.new(p) for p in knot]
    tv, bv = bm.verts.new(top), bm.verts.new(bot)
    for i in range(4):
        f = bm.faces.new((kv[i], kv[(i + 1) % 4], tv)); f[zone] = 1
        f = bm.faces.new((kv[(i + 1) % 4], kv[i], bv)); f[zone] = 1
    # Fringe cone: narrow at the knot, wider at the bottom, tip-flat bottom.
    sides, length, width = 6, 0.055, 0.020
    ctr = at + out * 0.012 + Vector((0, 0, -0.012))
    up = [bm.verts.new(ctr + Vector((math.cos(a) * 0.008, math.sin(a) * 0.008, 0)))
          for a in (2 * math.pi * i / sides for i in range(sides))]
    end = ctr + out * 0.018 + Vector((0, 0, -length))
    lo = [bm.verts.new(end + Vector((math.cos(a) * width, math.sin(a) * width, 0)))
          for a in (2 * math.pi * i / sides for i in range(sides))]
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((up[i], up[j], lo[j], lo[i])); f[zone] = 1
    f = bm.faces.new(list(reversed(lo))); f[zone] = 1

# ---------------------------------------------------------------- bolster (0.7 m long, lies along X)
def build_bolster():
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    L, R, n = 0.70, 0.11, 14
    # Stations along the length: (x, radius factor, zone of the faces after this station).
    stations = [(-0.350, 0.40, 0), (-0.338, 0.78, 1), (-0.322, 0.92, 1), (-0.300, 0.96, 0),
                (-0.180, 1.00, 0), (-0.060, 1.03, 0), (0.060, 1.03, 0), (0.180, 1.00, 0),
                (0.300, 0.96, 1), (0.322, 0.92, 1), (0.338, 0.78, 0), (0.350, 0.40, 0)]
    rings = []
    for x, rf, _ in stations:
        ring = []
        for i in range(n):
            a = 2 * math.pi * i / n
            ring.append(Vector((x, math.cos(a) * R * rf, R + math.sin(a) * R * rf)))
        rings.append(ring)
    verts = [[bm.verts.new(p) for p in r] for r in rings]
    for k in range(len(rings) - 1):
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((verts[k][i], verts[k][j], verts[k + 1][j], verts[k + 1][i]))
            f[zone] = stations[k][2]
    # Gathered ends: fan into a dimple, then a gold button and a tassel.
    for k, sign in ((0, -1), (len(rings) - 1, 1)):
        cx = stations[k][0]
        dimple = bm.verts.new(Vector((cx - sign * 0.020, 0, R)))
        for i in range(n):
            j = (i + 1) % n
            f = bm.faces.new((verts[k][j], verts[k][i], dimple) if sign < 0 else (verts[k][i], verts[k][j], dimple))
            f[zone] = 0
        add_button(bm, zone, Vector((cx - sign * 0.010, 0, R)), sign)
        add_tassel(bm, zone, Vector((cx + sign * 0.012, 0, R - 0.010)), Vector((sign, 0, 0)))
    # Flatten the underside a touch so it rests on the floor.
    for v in bm.verts:
        if v.co.z < 0.012:
            v.co.z = 0.012 + (v.co.z - 0.012) * 0.3
    jitter(bm, 0.0025)
    bm.normal_update()
    return bm

def add_button(bm, zone, at, sign):
    sides, r, d = 6, 0.026, 0.016
    a0 = [bm.verts.new(at + Vector((0, math.cos(t) * r, math.sin(t) * r)))
          for t in (2 * math.pi * i / sides for i in range(sides))]
    tip = bm.verts.new(at + Vector((sign * d, 0, 0)))
    for i in range(sides):
        j = (i + 1) % sides
        f = bm.faces.new((a0[i], a0[j], tip) if sign > 0 else (a0[j], a0[i], tip)); f[zone] = 1

# ---------------------------------------------------------------- UVs onto the atlas swatches
def apply_uvs(ob, body, trim, body_shift):
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    zone = bm.faces.layers.int.get("zone")
    zmin = min(v.co.z for v in bm.verts)
    zmax = max(v.co.z for v in bm.verts)
    for f in bm.faces:
        is_trim = zone is not None and f[zone] == 1
        sx, sy = COLOURS[trim if is_trim else body]
        for loop in f.loops:
            h = (loop.vert.co.z - zmin) / max(1e-6, zmax - zmin)  # 0 bottom .. 1 top
            if is_trim:
                t = 0.30 + 0.55 * h                                 # metallic/cream mid-band
            else:
                t = 0.08 + h * (0.84 - 0.5 * body_shift)            # darker variants stay lower
            # Keep inside the swatch (4 px margin in u, sample the middle column).
            u = (sx + 16 + (loop.vert.co.x * 8 % 8 - 4)) / ATLAS_PX
            v = (sy + 4 + t * 56) / ATLAS_PX
            loop[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

# ---------------------------------------------------------------- scene
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0

atlas_img = bpy.data.images.load(ATLAS)
mat = bpy.data.materials.new("TFD_Atlas_1A")   # same name as the pack material; Unity remaps to it
mat.use_nodes = True
nt = mat.node_tree
for nd in list(nt.nodes):
    nt.nodes.remove(nd)
tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = atlas_img; tex.interpolation = "Linear"
# Toon-ish preview: atlas colour lit by a stepped diffuse (like the pack's ramp), emitted flat.
diff = nt.nodes.new("ShaderNodeBsdfDiffuse")
s2r = nt.nodes.new("ShaderNodeShaderToRGB")
ramp = nt.nodes.new("ShaderNodeValToRGB")
ramp.color_ramp.interpolation = "CONSTANT"
ramp.color_ramp.elements[0].position = 0.0; ramp.color_ramp.elements[0].color = (0.62, 0.58, 0.66, 1)
ramp.color_ramp.elements[1].position = 0.25; ramp.color_ramp.elements[1].color = (1.0, 0.98, 0.94, 1)
mul = nt.nodes.new("ShaderNodeMix"); mul.data_type = "RGBA"; mul.blend_type = "MULTIPLY"
mul.inputs[0].default_value = 1.0
emit = nt.nodes.new("ShaderNodeEmission")
out = nt.nodes.new("ShaderNodeOutputMaterial")
nt.links.new(diff.outputs[0], s2r.inputs[0])
nt.links.new(s2r.outputs[0], ramp.inputs[0])
nt.links.new(tex.outputs[0], mul.inputs[6])
nt.links.new(ramp.outputs[0], mul.inputs[7])
nt.links.new(mul.outputs[2], emit.inputs[0])
nt.links.new(emit.outputs[0], out.inputs[0])

objects = []
for key, (body, trim, shift) in VARIANTS.items():
    sq = new_object("Cushion_Square_" + key, build_square())
    bo = new_object("Cushion_Bolster_" + key, build_bolster())
    for ob in (sq, bo):
        ob.data.materials.append(mat)
        apply_uvs(ob, body, trim, shift)
        for p in ob.data.polygons:
            p.use_smooth = True
        objects.append(ob)

# Lay them out side by side for the render (exported each at its own origin = bottom centre).
for i, key in enumerate(VARIANTS):
    x = (i - 1) * 1.05
    bpy.data.objects["Cushion_Square_" + key].location = (x, 0.32, 0)
    bpy.data.objects["Cushion_Bolster_" + key].location = (x, -0.42, 0)

tris = {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects}
print("TRIS", tris)

# ---------------------------------------------------------------- export (each mesh at the origin)
saved = {ob.name: ob.location.copy() for ob in objects}
for ob in objects:
    ob.location = (0, 0, 0)
bpy.ops.object.select_all(action="DESELECT")
for ob in objects:
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False,
                         path_mode="STRIP", embed_textures=False)
for ob in objects:
    ob.location = saved[ob.name]

# ---------------------------------------------------------------- preview render
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=3.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)

sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 35
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.0, -3.1, 1.75)
cam.rotation_euler = (Vector((0, -0.05, 0.05)) - cam.location).to_track_quat("-Z", "Y").to_euler()
scene.camera = cam
world = bpy.data.worlds.new("W"); world.use_nodes = True
world.node_tree.nodes["Background"].inputs[0].default_value = (0.20, 0.17, 0.22, 1)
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
print("DONE", OUT_FBX, OUT_BLEND, OUT_RENDER)
