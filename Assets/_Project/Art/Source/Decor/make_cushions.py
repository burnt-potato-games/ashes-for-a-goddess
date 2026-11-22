# AI-assisted: Claude Code, 18.11.2026 (v2 19.11.2026: tufting, piping, embroidery, fuller tassels, bolster stripes and rosettes), palace decor piece 1 (floor cushions) for Merve. Reviewed by: pending.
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

def face(bm, zone, z, verts, away_from):
    """Make a face whose normal points away from the point 'away_from' (keeps loose pieces facing out)."""
    f = bm.faces.new(verts)
    f.normal_update()
    if f.normal.dot(f.calc_center_median() - away_from) < 0:
        f.normal_flip()
    f[zone] = z
    return f

def ring_faces(bm, zone, z, a, b, away_from, closed=True):
    """Quads between two vertex rings a and b (same length)."""
    n = len(a)
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        c = away_from(i) if callable(away_from) else away_from
        face(bm, zone, z, (a[i], a[j], b[j], b[i]), c)

# ---------------------------------------------------------------- square cushion (0.6 x 0.6, ~0.16 high at the puff)
SQ_HALF, SQ_SEAM, SQ_M = 0.30, 0.075, 12
SQ_BUTTONS = [(0.0, 0.0), (0.5, 0.5), (-0.5, 0.5), (0.5, -0.5), (-0.5, -0.5)]  # in grid (u, v) space

def sq_map(u, v):
    """Grid (u, v) in [-1, 1]^2 -> cushion x, y: a square with rounded, slightly pulled-in corners."""
    dx = u * math.sqrt(max(0.0, 1 - v * v / 2))
    dy = v * math.sqrt(max(0.0, 1 - u * u / 2))
    k = 0.35
    return ((1 - k) * u + k * dx) * SQ_HALF, ((1 - k) * v + k * dy) * SQ_HALF

def sq_puff(u, v):
    return max(0.0, (1 - u * u) * (1 - v * v)) ** 0.45

def sq_top(u, v):
    z = SQ_SEAM + 0.092 * sq_puff(u, v)
    for bu, bv in SQ_BUTTONS:  # button tufts pull the top down into dimples
        z -= 0.030 * math.exp(-((u - bu) ** 2 + (v - bv) ** 2) / 0.028) * sq_puff(u, v)
    return z

def sq_bottom(u, v):
    return SQ_SEAM - SQ_SEAM * min(1.0, sq_puff(u, v) * 1.6)

def build_square():
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")  # 0 body, 1 trim
    m = SQ_M
    g = [-1 + 2 * i / m for i in range(m + 1)]
    top, bot = {}, {}
    for i in range(m + 1):
        for j in range(m + 1):
            x, y = sq_map(g[i], g[j])
            edge = i in (0, m) or j in (0, m)
            top[i, j] = bm.verts.new((x, y, SQ_SEAM if edge else sq_top(g[i], g[j])))
            bot[i, j] = top[i, j] if edge else bm.verts.new((x, y, sq_bottom(g[i], g[j])))
    centre = Vector((0, 0, SQ_SEAM))
    for i in range(m):
        for j in range(m):
            face(bm, zone, 0, (top[i, j], top[i + 1, j], top[i + 1, j + 1], top[i, j + 1]), centre)
            face(bm, zone, 0, (bot[i, j], bot[i + 1, j], bot[i + 1, j + 1], bot[i, j + 1]), centre)

    # Raised piping cord along the seam: a 4-sided tube through every second edge vertex.
    loop = [(i, 0) for i in range(m)] + [(m, j) for j in range(m)] + \
           [(i, m) for i in range(m, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
    loop = loop[::2]
    rings, centres = [], []
    for (i, j) in loop:
        p = top[i, j].co.copy()
        out = Vector((p.x, p.y, 0)).normalized()
        c = p + out * 0.006
        r = 0.009
        rings.append([bm.verts.new(c + out * r), bm.verts.new(c + Vector((0, 0, r))),
                      bm.verts.new(c - out * r * 0.7), bm.verts.new(c - Vector((0, 0, r)))])
        centres.append(c)
    n = len(rings)
    for k in range(n):
        a, b = rings[k], rings[(k + 1) % n]
        mid = (centres[k] + centres[(k + 1) % n]) / 2
        for s in range(4):
            face(bm, zone, 1, (a[s], a[(s + 1) % 4], b[(s + 1) % 4], b[s]), mid)

    # Embroidered diamond frame on top (with four little petals at its points), slightly raised.
    def on_top(u, v, lift=0.006):
        x, y = sq_map(u, v)
        return Vector((x, y, sq_top(u, v) + lift))
    corners = [(0.66, 0.0), (0.0, 0.66), (-0.66, 0.0), (0.0, -0.66)]
    outer, inner = [], []
    for c in range(4):
        (u0, v0), (u1, v1) = corners[c], corners[(c + 1) % 4]
        for s in range(4):
            t = s / 4
            u, v = u0 + (u1 - u0) * t, v0 + (v1 - v0) * t
            outer.append(bm.verts.new(on_top(u, v)))
            inner.append(bm.verts.new(on_top(u * 0.82, v * 0.82)))
    below = Vector((0, 0, -1.0))
    ring_faces(bm, zone, 1, outer, inner, below)
    for (u, v) in corners:
        d = Vector((u, v, 0)).normalized()
        side = Vector((-d.y, d.x, 0)) * 0.10
        tip = bm.verts.new(on_top(u + d.x * 0.22, v + d.y * 0.22))
        l = bm.verts.new(on_top(u + side.x, v + side.y))
        r = bm.verts.new(on_top(u - side.x, v - side.y))
        face(bm, zone, 1, (l, r, tip), below)

    # Tuft buttons sitting in the dimples.
    for (bu, bv) in SQ_BUTTONS:
        add_dome(bm, zone, on_top(bu, bv, 0.0), Vector((0, 0, 1)), 0.020, 0.012)

    # Corner tassels.
    for (i, j) in ((0, 0), (m, 0), (m, m), (0, m)):
        p = top[i, j].co.copy()
        out = Vector((p.x, p.y, 0)).normalized()
        add_tassel(bm, zone, p + out * 0.020, out)
    jitter(bm, 0.0025)
    triangulate_ngons(bm)
    return bm

def add_dome(bm, zone, at, axis, r, h, sides=6):
    """Little faceted button: a ring and a tip along 'axis'."""
    axis = axis.normalized()
    t1 = axis.orthogonal().normalized()
    t2 = axis.cross(t1)
    ring = [bm.verts.new(at + axis * (h * 0.3) + (t1 * math.cos(a) + t2 * math.sin(a)) * r)
            for a in (2 * math.pi * s / sides for s in range(sides))]
    tip = bm.verts.new(at + axis * h)
    inside = at - axis * 0.05
    for s in range(sides):
        face(bm, zone, 1, (ring[s], ring[(s + 1) % sides], tip), inside)

def add_tassel(bm, zone, at, out):
    """Knot, a wrapped neck in the body colour, and a fringe skirt with uneven strand ends."""
    k = 0.016
    kv = [bm.verts.new(at + Vector((math.cos(a) * k, math.sin(a) * k, 0))) for a in (0, math.pi / 2, math.pi, 1.5 * math.pi)]
    tv, bv = bm.verts.new(at + Vector((0, 0, k * 0.7))), bm.verts.new(at + Vector((0, 0, -k * 0.6)))
    for i in range(4):
        face(bm, zone, 1, (kv[i], kv[(i + 1) % 4], tv), at)
        face(bm, zone, 1, (kv[(i + 1) % 4], kv[i], bv), at)
    sides = 8
    def ring(ctr, rad, drop_odd=0.0, rad_odd=None):
        vs = []
        for s in range(sides):
            a = 2 * math.pi * s / sides
            rr = rad if (s % 2 == 0 or rad_odd is None) else rad_odd
            dz = drop_odd if s % 2 else 0.0
            vs.append(bm.verts.new(ctr + Vector((math.cos(a) * rr, math.sin(a) * rr, dz))))
        return vs
    c0 = at + Vector((0, 0, -0.008))
    c1 = at + out * 0.005 + Vector((0, 0, -0.016))
    c2 = at + out * 0.008 + Vector((0, 0, -0.026))
    c3 = at + out * 0.016 + Vector((0, 0, -0.070))
    r0, r1, r2 = ring(c0, 0.007), ring(c1, 0.010), ring(c2, 0.010)
    r3 = ring(c3, 0.024, drop_odd=0.010, rad_odd=0.018)  # uneven strand ends
    ring_faces(bm, zone, 1, r0, r1, lambda i: c0 + (c1 - c0) * 0.5)
    ring_faces(bm, zone, 0, r1, r2, lambda i: c1 + (c2 - c1) * 0.5)   # wrapped neck
    ring_faces(bm, zone, 1, r2, r3, lambda i: c2 + (c3 - c2) * 0.5)
    hollow = bm.verts.new(c3 + Vector((0, 0, 0.012)))                  # skirt is a little hollow underneath
    for s in range(sides):
        face(bm, zone, 1, (r3[s], r3[(s + 1) % sides], hollow), c3 + Vector((0, 0, 0.05)))

# ---------------------------------------------------------------- bolster (0.7 m long, lies along X)
def build_bolster():
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    R, n = 0.11, 16
    # Stations along the length: (x, radius factor, zone of the band after this station).
    # End piping (bulge), then three thin woven stripes in the trim colour along the middle.
    stations = [(-0.350, 0.50, 1), (-0.343, 0.93, 1), (-0.331, 1.00, 1), (-0.319, 0.94, 0),
                (-0.240, 0.99, 0), (-0.135, 1.015, 1), (-0.120, 1.02, 0), (-0.008, 1.03, 1),
                (0.008, 1.03, 0), (0.120, 1.02, 1), (0.135, 1.015, 0), (0.240, 0.99, 0),
                (0.319, 0.94, 1), (0.331, 1.00, 1), (0.343, 0.93, 1), (0.350, 0.50, 0)]
    def circle(x, rf, wobble=None):
        vs = []
        for i in range(n):
            a = 2 * math.pi * i / n
            r = R * rf * (wobble(i) if wobble else 1.0)
            vs.append(bm.verts.new(Vector((x, math.cos(a) * r, R + math.sin(a) * r))))
        return vs
    rings = [circle(x, rf) for x, rf, _ in stations]
    for k in range(len(rings) - 1):
        x0 = stations[k][0]
        ring_faces(bm, zone, stations[k][2], rings[k], rings[k + 1], Vector((x0, 0, R)))
    # Gathered ends: a pleated ring pulled inwards, a dimple, a rosette and a tassel.
    for k, sign in ((0, -1), (len(rings) - 1, 1)):
        cx = stations[k][0]
        pleat = circle(cx + sign * 0.002, 0.30, lambda i: 1.0 if i % 2 == 0 else 0.72)
        ring_faces(bm, zone, 0, rings[k], pleat, Vector((cx - sign * 0.2, 0, R)))
        dimple = bm.verts.new(Vector((cx - sign * 0.010, 0, R)))
        for i in range(n):
            face(bm, zone, 0, (pleat[i], pleat[(i + 1) % n], dimple), Vector((cx - sign * 0.2, 0, R)))
        add_rosette(bm, zone, Vector((cx + sign * 0.004, 0, R)), sign)
        add_tassel(bm, zone, Vector((cx + sign * 0.020, 0, R - 0.020)), Vector((sign, 0, 0)))
    # Flatten the underside a touch so it rests on the floor.
    for v in bm.verts:
        if v.co.z < 0.012:
            v.co.z = 0.012 + (v.co.z - 0.012) * 0.3
    jitter(bm, 0.002)
    bm.normal_update()
    return bm

def add_rosette(bm, zone, at, sign):
    """Eight-petal rosette facing along X, with a small raised centre."""
    pts = 16
    ring = []
    for i in range(pts):
        a = 2 * math.pi * i / pts
        r = 0.038 if i % 2 == 0 else 0.024
        ring.append(bm.verts.new(at + Vector((0, math.cos(a) * r, math.sin(a) * r))))
    mid = bm.verts.new(at + Vector((sign * 0.012, 0, 0)))
    back = at - Vector((sign * 0.05, 0, 0))
    for i in range(pts):
        face(bm, zone, 1, (ring[i], ring[(i + 1) % pts], mid), back)
    add_dome(bm, zone, at + Vector((sign * 0.010, 0, 0)), Vector((sign, 0, 0)), 0.012, 0.010)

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
