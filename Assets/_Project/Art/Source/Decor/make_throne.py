# AI-assisted: Claude Code, 20.11.2026, palace decor piece 3 (throne for Vashir's Throne Hall + footstool) for Merve. Reviewed by: pending.
# Builds the throne set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_throne.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it). Colours come from the Toon pack's atlas swatches,
# so in Unity the meshes use the pack's TFD_Atlas_1A material unchanged (same approach as make_cushions.py).
# Pieces (pivot at the bottom centre, width along X, height along Z, the seat faces -Y; metres):
#   Throne_A   king's throne: gold body and trim, deep red cushions, sunburst crest, on a sandstone plinth
#   Throne_B   simpler sandstone version (a lesser seat): sandstone body, grey-blue cushions, no rays on the crest
#   Footstool_A  small gold footstool with a red cushion
# Throne: plinth 0.3 m, seat 0.5 m above the plinth, total about 2.7 m, 1.3 m wide (plinth 1.9 x 1.6 m).
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
ROW_Y = {"cloth": 256, "metal": 192, "wood": 64, "stone": 0}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

COLOURS = {
    "gold": swatch("metal", 10),
    "gold_dark": swatch("metal", 9),
    "burgundy": swatch("cloth", 9),
    "rust": swatch("cloth", 1),
    "greyblue": swatch("cloth", 0),
    "darkwood": swatch("wood", 0),
    "sandstone": swatch("stone", 1),
    "sandstone_dark": swatch("stone", 2),
}
# zone: 0 body, 1 trim, 2 cushion, 3 plinth  ->  (swatch, t at the bottom, t at the top)
VARIANTS = {
    "A": {0: ("gold", 0.30, 0.80), 1: ("gold_dark", 0.35, 0.80), 2: ("burgundy", 0.10, 0.45), 3: ("sandstone_dark", 0.30, 0.70)},
    "B": {0: ("sandstone", 0.30, 0.85), 1: ("sandstone_dark", 0.30, 0.75), 2: ("greyblue", 0.20, 0.60), 3: ("sandstone_dark", 0.25, 0.60)},
}
rng = random.Random(23)

PLINTH = 0.30
SEAT_TOP = PLINTH + 0.42          # top of the seat base; the cushion brings the seat to ~0.5 m above the plinth

# ---------------------------------------------------------------- helpers
def tag(faces, zone, z):
    for f in faces:
        if f.is_valid:
            f[zone] = z

def box(bm, zone, z, centre, size, bevel=0.0, segments=1):
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2])) + Vector(centre)
    if bevel > 0:
        edges = list({e for v in verts for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=verts + edges, offset=bevel, segments=segments, affect="EDGES", profile=0.5)
    faces = {f for v in verts if v.is_valid for f in v.link_faces}
    # bevel faces are linked to the new verts; collect everything connected
    grow = set(faces)
    for f in list(faces):
        for v in f.verts:
            grow.update(v.link_faces)
    tag(grow, zone, z)
    return grow

def prism(bm, zone, z, outline, y0, y1):
    """Extrude a 2D outline in the X/Z plane (counter-clockwise seen from -Y) from y0 (front) to y1 (back)."""
    front = [bm.verts.new((x, y0, zz)) for x, zz in outline]
    back = [bm.verts.new((x, y1, zz)) for x, zz in outline]
    faces = [bm.faces.new(list(reversed(front))), bm.faces.new(back)]
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        faces.append(bm.faces.new((front[i], front[j], back[j], back[i])))
    tag(faces, zone, z)
    return faces

def bar(bm, zone, z, a, b, y, width, depth):
    """Flat bar in the X/Z plane from a to b (2D), centred at depth y."""
    a3, b3 = Vector((a[0], y, a[1])), Vector((b[0], y, b[1]))
    d = b3 - a3
    if d.length < 1e-3:
        return
    res = bmesh.ops.create_cube(bm, size=1.0)
    ang = math.atan2(d.z, d.x)
    rot = Matrix.Rotation(-ang, 4, "Y")
    for v in res["verts"]:
        p = Vector((v.co.x * (d.length + width * 0.5), v.co.y * depth, v.co.z * width))
        v.co = rot @ p + (a3 + b3) / 2
    tag({f for v in res["verts"] for f in v.link_faces}, zone, z)

def cylinder_x(bm, zone, z, centre, radius, length, sides=12):
    """Cylinder along X (scroll ends of the armrests)."""
    res = bmesh.ops.create_cone(bm, cap_ends=True, segments=sides, radius1=radius, radius2=radius, depth=length)
    rot = Matrix.Rotation(math.radians(90), 4, "Y")
    for v in res["verts"]:
        v.co = rot @ v.co + Vector(centre)
    tag({f for v in res["verts"] for f in v.link_faces}, zone, z)

def dome(bm, zone, z, at, axis, r, h, sides=8):
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized()
    t2 = axis.cross(t1)
    ring = [bm.verts.new(Vector(at) + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    mid = [bm.verts.new(Vector(at) + axis * h * 0.6 + (t1 * math.cos(a) + t2 * math.sin(a)) * r * 0.7) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = bm.verts.new(Vector(at) + axis * h)
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ring[i], ring[j], mid[j], mid[i]))[zone] = z
        bm.faces.new((mid[i], mid[j], tip))[zone] = z
    bm.faces.new(list(reversed(ring)))[zone] = z

def pillow(bm, zone, z, size, puff, matrix, cuts=5, buttons=None, button_zone=1):
    """Puffy cushion: a subdivided box whose two big faces bulge out (thickness along local Z), placed with 'matrix'.
    Built in its own temporary bmesh (so no other part can be caught by the shaping), then merged in."""
    pb = bmesh.new()
    pz = pb.faces.layers.int.new("zone")
    bmesh.ops.create_cube(pb, size=1.0)
    bmesh.ops.subdivide_edges(pb, edges=list(pb.edges), cuts=cuts, use_grid_fill=True)
    sx, sy, sz = size
    for v in pb.verts:
        x, y, zz = v.co.x * 2, v.co.y * 2, v.co.z * 2          # -1..1
        bulge = max(0.0, (1 - x * x) * (1 - y * y)) ** 0.6
        corner = (abs(x) * abs(y)) ** 2
        p = Vector((x * sx / 2 * (1 - 0.04 * corner), y * sy / 2 * (1 - 0.04 * corner), zz * (sz / 2) * (1 - 0.35 * corner)))
        if abs(zz) > 0.99:
            p.z += math.copysign(puff * bulge, zz)
        v.co = matrix @ p
    for f in pb.faces:
        f[pz] = z
    tmp = bpy.data.meshes.new("pillow_tmp")
    pb.to_mesh(tmp)
    pb.free()
    bm.from_mesh(tmp)          # appends the cushion to the piece being built
    bpy.data.meshes.remove(tmp)
    if buttons:
        normal = (matrix.to_3x3() @ Vector((0, 0, 1))).normalized()
        for bx, byy in buttons:
            local_top = Vector((bx * sx / 2, byy * sy / 2, sz / 2 + puff * 0.55))
            dome(bm, zone, button_zone, matrix @ local_top, normal, 0.022, 0.016, sides=6)
def finial(bm, zone, z, at, size):
    x, y, zz = at
    box(bm, zone, z, (x, y, zz + size * 0.25), (size * 1.5, size * 1.5, size * 0.5), bevel=size * 0.12)
    dome(bm, zone, z, (x, y, zz + size * 0.5), (0, 0, 1), size * 0.6, size * 1.3, sides=8)

def arch_outline(half_w, z_bottom, spring, apex, n=8):
    """Pointed-arch panel outline (counter-clockwise seen from -Y)."""
    rise = apex - spring
    right = [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    pts = [(-half_w, z_bottom), (half_w, z_bottom)] + right + [(-x, zz) for x, zz in reversed(right[:-1])]
    return pts

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * amount

def finish(bm):
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0001)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

# ---------------------------------------------------------------- throne
def build_throne(rays=True, paws=True):
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    # Two-tier plinth with a front step.
    box(bm, zone, 3, (0, 0, 0.08), (1.9, 1.6, 0.16), bevel=0.03)
    box(bm, zone, 3, (0, 0.05, 0.23), (1.7, 1.35, 0.14), bevel=0.025)
    box(bm, zone, 1, (0, 0.05, PLINTH - 0.005), (1.62, 1.27, 0.02))              # thin trim line on the top tier
    # Seat base with a front apron panel.
    seat_w, seat_d = 1.0, 0.72
    box(bm, zone, 0, (0, 0.0, (PLINTH + SEAT_TOP) / 2 + 0.03), (seat_w, seat_d, SEAT_TOP - PLINTH - 0.06), bevel=0.025)
    box(bm, zone, 1, (0, -seat_d / 2 - 0.005, PLINTH + 0.24), (seat_w * 0.78, 0.03, 0.22), bevel=0.01)
    box(bm, zone, 0, (0, -seat_d / 2 - 0.02, PLINTH + 0.24), (seat_w * 0.6, 0.02, 0.14))
    box(bm, zone, 1, (0, -0.005, SEAT_TOP - 0.02), (seat_w + 0.04, seat_d + 0.04, 0.05), bevel=0.012)  # seat rim
    # Feet: lion paws at the four corners (a block plus three toes), or plain blocks.
    for sx in (-1, 1):
        for sy in (-1, 1):
            fx, fy = sx * (seat_w / 2 + 0.17), sy * (seat_d / 2 - 0.02)
            box(bm, zone, 1, (fx, fy, PLINTH + 0.05), (0.2, 0.2, 0.1), bevel=0.02)
            if paws and sy < 0:
                for t in (-1, 0, 1):
                    dome(bm, zone, 1, (fx + t * 0.055, fy - 0.1, PLINTH + 0.02), (0, -1, 0.35), 0.035, 0.05, sides=6)
    # Armrests: side panels, a padded top rail and a scroll at the front.
    for sx in (-1, 1):
        ax = sx * (seat_w / 2 + 0.11)
        box(bm, zone, 0, (ax, 0.02, PLINTH + 0.4), (0.18, seat_d + 0.04, 0.6), bevel=0.02)
        box(bm, zone, 1, (ax + sx * 0.092, 0.02, PLINTH + 0.4), (0.012, seat_d * 0.8, 0.42))   # outer trim panel
        box(bm, zone, 1, (ax, 0.04, PLINTH + 0.73), (0.24, seat_d + 0.1, 0.06), bevel=0.015)   # arm top rail
        pillow(bm, zone, 2, (0.16, seat_d * 0.85, 0.05), 0.012,
               Matrix.Translation((ax, 0.05, PLINTH + 0.785)), cuts=3)
        cylinder_x(bm, zone, 1, (ax, -seat_d / 2 - 0.05, PLINTH + 0.69), 0.1, 0.26, sides=12)  # scroll
        cylinder_x(bm, zone, 0, (ax, -seat_d / 2 - 0.05, PLINTH + 0.69), 0.065, 0.28, sides=10)  # scroll core
        dome(bm, zone, 1, (ax + sx * 0.14, -seat_d / 2 - 0.05, PLINTH + 0.69), (sx, 0, 0), 0.05, 0.03, sides=8)
        box(bm, zone, 0, (ax, -seat_d / 2 - 0.02, PLINTH + 0.33), (0.16, 0.12, 0.6), bevel=0.02)  # front post
    # Seat cushion with tufting.
    pillow(bm, zone, 2, (seat_w - 0.04, seat_d - 0.06, 0.08), 0.025,
           Matrix.Translation((0, -0.02, SEAT_TOP + 0.04)), cuts=5,
           buttons=[(0, 0), (-0.5, 0), (0.5, 0)])
    # High back: pointed-arch panel with a gold border band and a back cushion.
    back_y0, back_y1 = seat_d / 2 - 0.06, seat_d / 2 + 0.1
    half_w, spring, apex = 0.6, PLINTH + 1.5, PLINTH + 1.95
    outline = arch_outline(half_w, SEAT_TOP - 0.02, spring, apex)
    prism(bm, zone, 0, outline, back_y0, back_y1)
    inner = arch_outline(half_w - 0.07, SEAT_TOP + 0.05, spring - 0.04, apex - 0.09)
    band = inner[1:] + [inner[0]]
    for (xa, za), (xb, zb) in zip(band[:-1], band[1:]):
        bar(bm, zone, 1, (xa, za), (xb, zb), back_y0 - 0.012, 0.035, 0.03)
    bar(bm, zone, 1, inner[-1], inner[0], back_y0 - 0.012, 0.035, 0.03)
    pillow(bm, zone, 2, (0.82, 0.95, 0.09), 0.03,
           Matrix.Translation((0, back_y0 - 0.06, SEAT_TOP + 0.58)) @ Matrix.Rotation(math.radians(-80), 4, "X"),
           cuts=5, buttons=[(0, 0.35), (-0.45, -0.1), (0.45, -0.1), (0, -0.45)])
    # Shoulder finials at the spring line.
    for sx in (-1, 1):
        finial(bm, zone, 1, (sx * (half_w - 0.02), (back_y0 + back_y1) / 2, spring - 0.02), 0.08)
    # Crest: sun disc (with rays on the king's throne) on top of the arch.
    cy = (back_y0 + back_y1) / 2
    cz = apex + 0.12
    sides = 16
    disc = [(math.cos(a) * 0.15, cz + math.sin(a) * 0.15) for a in (2 * math.pi * i / sides for i in range(sides))]
    prism(bm, zone, 1, disc, cy - 0.05, cy + 0.05)
    inner_disc = [(math.cos(a) * 0.09, cz + math.sin(a) * 0.09) for a in (2 * math.pi * i / sides for i in range(sides))]
    prism(bm, zone, 0, inner_disc, cy - 0.065, cy - 0.04)
    if rays:
        n = 12
        for i in range(n):
            a = 2 * math.pi * (i + 0.5) / n
            if math.sin(a) < -0.45:
                continue  # no rays pointing down into the back
            r0, r1 = 0.15, 0.32 if i % 2 == 0 else 0.25
            w = 0.05
            p = [(math.cos(a) * r0 - math.sin(a) * w / 2, cz + math.sin(a) * r0 + math.cos(a) * w / 2),
                 (math.cos(a) * r0 + math.sin(a) * w / 2, cz + math.sin(a) * r0 - math.cos(a) * w / 2),
                 (math.cos(a) * r1, cz + math.sin(a) * r1)]
            # counter-clockwise check
            area = (p[1][0] - p[0][0]) * (p[2][1] - p[0][1]) - (p[2][0] - p[0][0]) * (p[1][1] - p[0][1])
            if area < 0:
                p = [p[1], p[0], p[2]]
            prism(bm, zone, 1, p, cy - 0.03, cy + 0.03)
    else:
        finial(bm, zone, 1, (0, cy, cz + 0.13), 0.07)
    jitter(bm, 0.002)
    finish(bm)
    return bm

def build_footstool():
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    w, d, h = 0.52, 0.34, 0.16
    box(bm, zone, 0, (0, 0, 0.06 + h / 2 - 0.03), (w, d, h - 0.06), bevel=0.02)
    box(bm, zone, 1, (0, 0, 0.06 + h - 0.03), (w + 0.03, d + 0.03, 0.035), bevel=0.01)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box(bm, zone, 1, (sx * (w / 2 - 0.05), sy * (d / 2 - 0.05), 0.035), (0.08, 0.08, 0.07), bevel=0.012)
    box(bm, zone, 1, (0, -d / 2 - 0.005, 0.12), (w * 0.7, 0.02, 0.06))
    pillow(bm, zone, 2, (w - 0.04, d - 0.04, 0.06), 0.02, Matrix.Translation((0, 0, 0.06 + h + 0.02)), cuts=4,
           buttons=[(0, 0)])
    jitter(bm, 0.0015)
    finish(bm)
    return bm

# ---------------------------------------------------------------- UVs onto the atlas swatches
def apply_uvs(ob, variant):
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    zone = bm.faces.layers.int.get("zone")
    zmax = max(v.co.z for v in bm.verts)
    for f in bm.faces:
        name, t_low, t_high = VARIANTS[variant][f[zone] if zone else 0]
        sx, sy = COLOURS[name]
        for loop in f.loops:
            hgt = loop.vert.co.z / max(1e-6, zmax)
            t = t_low + (t_high - t_low) * hgt
            u = (sx + 16 + ((loop.vert.co.x + loop.vert.co.y) * 8 % 8 - 4)) / ATLAS_PX
            v = (sy + 4 + t * 56) / ATLAS_PX
            loop[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

def new_object(name, bm):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    for p in me.polygons:
        p.use_smooth = False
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

pieces = [("Throne_A", lambda: build_throne(True, True), "A"),
          ("Throne_B", lambda: build_throne(False, False), "B"),
          ("Footstool_A", build_footstool, "A")]
objects = []
for name, make, variant in pieces:
    ob = new_object(name, make())
    ob.data.materials.append(mat)
    apply_uvs(ob, variant)
    objects.append(ob)
print("TRIS", {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects})
print("SIZE", {ob.name: tuple(round(d, 2) for d in ob.dimensions) for ob in objects})

bpy.ops.object.select_all(action="DESELECT")
for ob in objects:
    ob.location = (0, 0, 0)
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")

# ---------------------------------------------------------------- preview render
bpy.data.objects["Throne_A"].location = (-1.1, 0, 0)
bpy.data.objects["Throne_B"].location = (1.2, 0.3, 0)
bpy.data.objects["Footstool_A"].location = (-1.1, -1.25, 0)
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=6.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)
sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 32
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.4, -5.6, 2.3)
cam.rotation_euler = (Vector((0.0, 0.0, 1.15)) - cam.location).to_track_quat("-Z", "Y").to_euler()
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
print("DONE")
