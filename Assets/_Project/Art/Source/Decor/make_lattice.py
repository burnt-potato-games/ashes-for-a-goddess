# AI-assisted: Claude Code, 19.11.2026, palace decor piece 2 (mashrabiya lattice screens) for Merve. Reviewed by: pending.
# Builds the lattice screen set in Blender (headless) in the Toon Deserted Temples style and exports it for Unity.
#   blender -b --factory-startup --python make_lattice.py -- <atlas.png> <out.fbx> <out.blend> <render.jpg>
# The .blend is kept in Blender~/ (the ~ makes Unity skip it). Colours come from the Toon pack's atlas swatches,
# so in Unity the meshes use the pack's TFD_Atlas_1A material unchanged (same approach as make_cushions.py).
# Pieces (pivot at the bottom centre, width along X, height along Z, thickness along Y; metres):
#   LatticeScreen_Full   1.0 x 2.2   square-and-diamond lattice with real see-through holes, beads at the crossings
#   LatticeScreen_Half   1.0 x 1.1
#   LatticeScreen_Arched 1.0 x 2.2   pointed arch top, lattice clipped to the arch
#   LatticeScreen_Corner post (0.14 x 0.14 x 2.3) to join panels at a corner
# Variants: A wood (the pack's wood) with gold beads, B the pack's sandstone.
import bpy, bmesh, math, random, sys
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
ATLAS, OUT_FBX, OUT_BLEND, OUT_RENDER = args[:4]

ATLAS_PX = 4096.0
ROW_Y = {"cloth": 256, "metal": 192, "wood": 64, "stone": 0}
def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

# Same swatches and shade ranges the pack's own pieces use (20.11.2026, Merve: "use the same material for wooden or
# earthy parts"): wood = wood 2 (TFD_Chair_01A) / wood 4 (TFD_Chair_01B), stone = stone 0 (walls, altar, columns)
# and stone 1 (TFD_Chest_01A), gold = metal 10 (TFD_Box_01A).
COLOURS = {
    "wood": swatch("wood", 2),
    "wood_lite": swatch("wood", 4),
    "gold": swatch("metal", 10),
    "stone": swatch("stone", 0),
    "stone_alt": swatch("stone", 1),
}
# zone 0 = frame, 1 = lattice bars, 2 = beads / finials
VARIANTS = {
    "A": {0: ("wood", 0.10, 0.45), 1: ("wood_lite", 0.18, 0.53), 2: ("gold", 0.25, 0.80)},
    "B": {0: ("stone", 0.25, 0.45), 1: ("stone_alt", 0.06, 0.42), 2: ("stone", 0.30, 0.45)},
}

rng = random.Random(11)
DEPTH = 0.08     # frame thickness
BAR_W = 0.024    # lattice bar width (in the panel plane)
BAR_D = 0.040    # lattice bar depth
CELL = 0.17      # lattice square size

# ---------------------------------------------------------------- helpers
def box(bm, zone, zval, centre, size, bevel=0.0, rot_y=0.0):
    """Axis box (optionally turned about Y = in the panel plane) with an optional chunky bevel."""
    res = bmesh.ops.create_cube(bm, size=1.0)
    verts = res["verts"]
    for v in verts:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if rot_y:
            c, s = math.cos(rot_y), math.sin(rot_y)
            p = Vector((p.x * c + p.z * s, p.y, -p.x * s + p.z * c))
        v.co = p + Vector(centre)
    faces = list({f for v in verts for f in v.link_faces})
    if bevel > 0:
        edges = list({e for v in verts for e in v.link_edges})
        r = bmesh.ops.bevel(bm, geom=verts + edges, offset=bevel, segments=1, affect="EDGES", profile=0.5)
        faces = list({f for v in verts if v.is_valid for f in v.link_faces}) + list(r.get("faces", []))
    for f in set(faces):
        if f.is_valid:
            f[zone] = zval
    return verts

def bar(bm, zone, a, b, width=BAR_W, depth=BAR_D, zval=1):
    """Flat bar in the panel plane (X/Z) from a to b (2D points), centred on y = 0."""
    a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
    d = b - a
    length = d.length
    if length < 0.01:
        return
    angle = math.atan2(d.z, d.x)
    mid = (a + b) / 2
    box(bm, zone, zval, mid, (length + width * 0.6, depth, width), rot_y=-angle)

def bead(bm, zone, at, r=0.022, zval=2):
    """Faceted bead (octahedron, a little flattened in depth) at a crossing."""
    x, z = at
    pts = [Vector((x + r, 0, z)), Vector((x, 0, z + r)), Vector((x - r, 0, z)), Vector((x, 0, z - r))]
    vs = [bm.verts.new(p) for p in pts]
    front = bm.verts.new(Vector((x, -BAR_D * 0.5 - r * 0.6, z)))
    back = bm.verts.new(Vector((x, BAR_D * 0.5 + r * 0.6, z)))
    for i in range(4):
        j = (i + 1) % 4
        for tip, order in ((front, (vs[i], vs[j], front)), (back, (vs[j], vs[i], back))):
            f = bm.faces.new(order)
            f[zone] = zval

def clip_segment(p0, p1, poly):
    """Cyrus-Beck: clip segment p0-p1 to a convex polygon (counter-clockwise list of 2D points)."""
    t0, t1 = 0.0, 1.0
    d = (p1[0] - p0[0], p1[1] - p0[1])
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        edge = (b[0] - a[0], b[1] - a[1])
        normal = (edge[1], -edge[0])  # outward for CCW polygons
        num = normal[0] * (a[0] - p0[0]) + normal[1] * (a[1] - p0[1])
        den = normal[0] * d[0] + normal[1] * d[1]
        if abs(den) < 1e-9:
            if num < 0:
                return None
            continue
        t = num / den
        if den > 0:
            t1 = min(t1, t)
        else:
            t0 = max(t0, t)
        if t0 > t1:
            return None
    return ((p0[0] + d[0] * t0, p0[1] + d[1] * t0), (p0[0] + d[0] * t1, p0[1] + d[1] * t1))

def inside(pt, poly, margin=0.0):
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[(i + 1) % n]
        edge = (b[0] - a[0], b[1] - a[1])
        ln = math.hypot(*edge)
        cross = (edge[0] * (pt[1] - a[1]) - edge[1] * (pt[0] - a[0])) / ln
        if cross < margin:
            return False
    return True

def lattice(bm, zone, poly, x0, x1, z0, z1, beads=True):
    """Square grid + diamond grid through the square edges' midpoints: square cells with a diamond inside,
    so each cell has 5 real holes (4 triangles + 1 diamond). Clipped to the convex polygon 'poly'."""
    cx = (x0 + x1) / 2
    nx = int(math.ceil((x1 - x0) / CELL)) + 2
    nz = int(math.ceil((z1 - z0) / CELL)) + 2
    gx0 = cx - (nx // 2) * CELL                  # vertical bars symmetric about the centre
    lines = []
    for i in range(nx + 1):
        x = gx0 + i * CELL
        lines.append(((x, z0 - 1), (x, z1 + 1)))
    for k in range(nz + 1):
        z = z0 + CELL * 0.5 + k * CELL
        lines.append(((x0 - 1, z), (x1 + 1, z)))
    # Diagonals through the edge midpoints: x + z = const and x - z = const, every CELL.
    span = (x1 - x0) + (z1 - z0) + 2
    base = gx0 + CELL * 0.5 + z0 + CELL * 0.5   # passes through (gx0 + CELL/2, z0 + CELL/2 + ...) midpoints
    for k in range(-int(span / CELL) - 2, int(span / CELL) + 3):
        c = base + k * CELL
        lines.append(((c - (z1 + 1), z1 + 1), (c - (z0 - 1), z0 - 1)))      # x + z = c
        c2 = gx0 - z0 + k * CELL
        lines.append(((z0 - 1 + c2, z0 - 1), (z1 + 1 + c2, z1 + 1)))        # x - z = c2
    for p0, p1 in lines:
        seg = clip_segment(p0, p1, poly)
        if seg:
            bar(bm, zone, seg[0], seg[1])
    if beads:
        for i in range(nx + 1):
            for k in range(nz + 1):
                pt = (gx0 + i * CELL, z0 + CELL * 0.5 + k * CELL)
                if inside(pt, poly, 0.03):
                    bead(bm, zone, pt)

def frame_rect(bm, zone, w, h, rail_bottom=0.12, rail_top=0.08, stile=0.08):
    box(bm, zone, 0, (-(w - stile) / 2, 0, h / 2), (stile, DEPTH, h), bevel=0.012)
    box(bm, zone, 0, ((w - stile) / 2, 0, h / 2), (stile, DEPTH, h), bevel=0.012)
    box(bm, zone, 0, (0, 0, rail_bottom / 2), (w, DEPTH * 1.15, rail_bottom), bevel=0.012)
    box(bm, zone, 0, (0, 0, h - rail_top / 2), (w, DEPTH, rail_top), bevel=0.012)
    # A thin moulding rail 30 cm up, like the pack's furniture.
    box(bm, zone, 0, (0, 0, rail_bottom + 0.02), (w - 2 * stile, DEPTH * 0.8, 0.03))

def feet(bm, zone, w):
    for sx in (-1, 1):
        box(bm, zone, 0, (sx * (w / 2 - 0.06), 0, 0.03), (0.16, 0.30, 0.06), bevel=0.015)

def finial(bm, zone, at, size=0.05):
    x, z = at
    box(bm, zone, 0, (x, 0, z + size * 0.25), (size * 1.6, size * 1.6, size * 0.5), bevel=0.008)
    sides = 6
    ring = [bm.verts.new(Vector((x + math.cos(a) * size * 0.55, math.sin(a) * size * 0.55, z + size * 0.7)))
            for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = bm.verts.new(Vector((x, 0, z + size * 1.9)))
    mid = [bm.verts.new(Vector((x + math.cos(a) * size * 0.75, math.sin(a) * size * 0.75, z + size * 1.1)))
           for a in (2 * math.pi * i / sides for i in range(sides))]
    for i in range(sides):
        j = (i + 1) % sides
        bm.faces.new((ring[i], ring[j], mid[j], mid[i]))[zone] = 2
        bm.faces.new((mid[i], mid[j], tip))[zone] = 2
    bm.faces.new(list(reversed(ring)))[zone] = 2

def jitter(bm, amount):
    for v in bm.verts:
        v.co += Vector((rng.uniform(-1, 1), rng.uniform(-1, 1) * 0.3, rng.uniform(-1, 1))) * amount

def finish(bm):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

# ---------------------------------------------------------------- pieces
def build_panel(w, h, top_finials=True):
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    stile, rb, rt = 0.08, 0.12, 0.08
    frame_rect(bm, zone, w, h, rb, rt, stile)
    feet(bm, zone, w)
    x0, x1, z0, z1 = -w / 2 + stile, w / 2 - stile, rb + 0.035, h - rt
    poly = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    lattice(bm, zone, poly, x0, x1, z0, z1)
    if top_finials:
        for sx in (-1, 1):
            finial(bm, zone, (sx * (w - stile) / 2, h))
    jitter(bm, 0.002)
    finish(bm)
    return bm

def build_arched(w, h):
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    stile, rb = 0.08, 0.12
    spring = h - 0.55                      # where the arch starts
    apex = h - 0.06
    box(bm, zone, 0, (-(w - stile) / 2, 0, spring / 2), (stile, DEPTH, spring), bevel=0.012)
    box(bm, zone, 0, ((w - stile) / 2, 0, spring / 2), (stile, DEPTH, spring), bevel=0.012)
    box(bm, zone, 0, (0, 0, rb / 2), (w, DEPTH * 1.15, rb), bevel=0.012)
    box(bm, zone, 0, (0, 0, rb + 0.02), (w - 2 * stile, DEPTH * 0.8, 0.03))
    feet(bm, zone, w)
    # Pointed arch: z = spring + rise * sqrt(1 - x / half_w) is vertical at the sides and meets in a point at the top.
    def arch_pts(half_w, top, n=8):
        rise = top - spring
        return [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    outer = arch_pts(w / 2, apex + 0.06)
    inner = arch_pts(w / 2 - stile, apex - 0.02)
    # Arch band: boxes along the polyline (both halves).
    for side in (1, -1):
        for (xa, za), (xb, zb) in zip(outer[:-1], outer[1:]):
            (xi, zi), (xj, zj) = inner[outer.index((xa, za))], inner[outer.index((xb, zb))]
            a = ((xa + xi) / 2 * side, (za + zi) / 2)
            b = ((xb + xj) / 2 * side, (zb + zj) / 2)
            bar(bm, zone, a, b, width=stile * 0.95, depth=DEPTH, zval=0)
    x0, x1, z0 = -w / 2 + stile, w / 2 - stile, rb + 0.035
    poly = [(x0, z0), (x1, z0)] + [(x, z) for x, z in inner] + [(-x, z) for x, z in reversed(inner[:-1])]
    poly = [poly[0], poly[1]] + [(x1, spring)] + poly[2:]
    # make it counter-clockwise and drop duplicates
    clean = []
    for p in poly:
        if not clean or (abs(clean[-1][0] - p[0]) > 1e-4 or abs(clean[-1][1] - p[1]) > 1e-4):
            clean.append(p)
    lattice(bm, zone, clean, x0, x1, z0, apex)
    finial(bm, zone, (0, apex + 0.06), size=0.06)
    jitter(bm, 0.002)
    finish(bm)
    return bm

def build_corner(h=2.3):
    bm = bmesh.new()
    zone = bm.faces.layers.int.new("zone")
    box(bm, zone, 0, (0, 0, 0.06), (0.22, 0.22, 0.12), bevel=0.015)
    box(bm, zone, 0, (0, 0, h / 2), (0.14, 0.14, h), bevel=0.015)
    box(bm, zone, 0, (0, 0, h - 0.04), (0.20, 0.20, 0.08), bevel=0.012)
    for z in (0.35, h - 0.35):
        box(bm, zone, 2, (0, 0, z), (0.16, 0.16, 0.04), bevel=0.006)
    finial(bm, zone, (0, h), size=0.07)
    jitter(bm, 0.002)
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
            h = loop.vert.co.z / max(1e-6, zmax)
            t = t_low + (t_high - t_low) * h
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

builders = {
    "LatticeScreen_Full": lambda: build_panel(1.0, 2.2),
    "LatticeScreen_Half": lambda: build_panel(1.0, 1.1),
    "LatticeScreen_Arched": lambda: build_arched(1.0, 2.2),
    "LatticeScreen_Corner": lambda: build_corner(),
}
objects = []
for variant in VARIANTS:
    for name, make in builders.items():
        ob = new_object(name + "_" + variant, make())
        ob.data.materials.append(mat)
        apply_uvs(ob, variant)
        objects.append(ob)
print("TRIS", {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects})

# Export each at its own origin.
bpy.ops.object.select_all(action="DESELECT")
for ob in objects:
    ob.location = (0, 0, 0)
    ob.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT_FBX, use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                         mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")

# ---------------------------------------------------------------- preview render: A row in front, B row behind
layout = {"LatticeScreen_Full": -1.25, "LatticeScreen_Arched": 0.0, "LatticeScreen_Half": 1.25, "LatticeScreen_Corner": 2.15}
for ob in objects:
    base, variant = ob.name.rsplit("_", 1)
    ob.location = (layout[base], 0.0 if variant == "A" else 1.6, 0)
    if variant == "B":
        ob.location.x += 0.3
floor_me = bpy.data.meshes.new("Floor")
bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=5.0); bmf.to_mesh(floor_me); bmf.free()
floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
floor_me.materials.append(fm)
# A warm back wall so the holes read as holes.
wall_me = bpy.data.meshes.new("Wall")
bmw = bmesh.new(); bmesh.ops.create_grid(bmw, x_segments=1, y_segments=1, size=5.0); bmw.to_mesh(wall_me); bmw.free()
wall = bpy.data.objects.new("Wall", wall_me); scene.collection.objects.link(wall)
wall.location = (0, 3.4, 2.5); wall.rotation_euler = (math.radians(90), 0, 0)
wmat = bpy.data.materials.new("WallPreview"); wmat.use_nodes = True
wmat.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.75, 0.55, 0.38, 1)
wall_me.materials.append(wmat)

sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
sun.rotation_euler = (math.radians(55), math.radians(15), math.radians(25))
cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 32
cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
cam.location = (0.6, -4.6, 1.7)
cam.rotation_euler = (Vector((0.5, 0.6, 1.05)) - cam.location).to_track_quat("-Z", "Y").to_euler()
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
