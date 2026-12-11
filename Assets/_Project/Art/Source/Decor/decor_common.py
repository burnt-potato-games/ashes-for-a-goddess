# AI-assisted: Claude Code, 22.11.2026, shared Blender helpers for the palace decor scripts (batches 6+), so every piece
# uses the same palette, arches, mouldings, cushions and turned parts and reads as one pack. Reviewed by: pending.
# Used by make_batchN.py:  import decor_common as dc  (the batch scripts add this folder to sys.path).
import bpy, bmesh, math, random, json
from mathutils import Vector, Matrix

ATLAS_PX = 4096.0
ROW_Y = {"crystal": 448, "veg": 384, "clay": 320, "cloth": 256, "metal": 192, "bone": 128, "wood": 64, "stone": 0}

def swatch(row, col):
    return (64 + 32 * col, ROW_Y[row])

# The pack's own swatches and shade ranges (measured from its models, 20.11.2026) plus our cloth colours.
PALETTE = {
    "wood":      (swatch("wood", 2), 0.10, 0.45),    # TFD_Chair_01A
    "wood_lite": (swatch("wood", 4), 0.18, 0.53),    # TFD_Chair_01B
    "wood_red":  (swatch("wood", 1), 0.15, 0.50),
    "stone":     (swatch("stone", 0), 0.25, 0.45),   # walls, altar, stairs, columns
    "stone_alt": (swatch("stone", 1), 0.06, 0.42),   # TFD_Chest_01A
    "gold":      (swatch("metal", 10), 0.25, 0.80),  # TFD_Box_01A
    "gold_dark": (swatch("metal", 9), 0.20, 0.70),   # TFD_Box_02A
    "brass":     (swatch("metal", 8), 0.19, 0.66),   # TFD_Table_01A top
    "iron":      (swatch("metal", 2), 0.20, 0.60),
    "steel":     (swatch("metal", 5), 0.35, 0.85),
    "leather":   (swatch("cloth", 1), 0.15, 0.55),
    "red":       (swatch("cloth", 9), 0.15, 0.50),
    "red_dark":  (swatch("cloth", 9), 0.05, 0.35),
    "red_paint": (swatch("cloth", 9), 0.40, 0.75),
    "orange":    (swatch("cloth", 5), 0.25, 0.70),
    "greyblue":  (swatch("cloth", 0), 0.45, 0.85),
    "teal":      (swatch("cloth", 10), 0.30, 0.80),
    "cream":     (swatch("cloth", 3), 0.45, 0.85),
    "rose":      (swatch("cloth", 6), 0.30, 0.75),
    "linen":     (swatch("bone", 0), 0.55, 0.95),
    "skin":      (swatch("bone", 1), 0.30, 0.80),     # drum heads
    "clay":      (swatch("clay", 1), 0.25, 0.70),
    "glow":      (swatch("bone", 6), 0.55, 0.95),    # warm wax yellow (lantern glass, candles)
}

rng = random.Random(7)

# ---------------------------------------------------------------- building parts (each in its own bmesh, then merged)
def merge(bm, pb):
    tmp = bpy.data.meshes.new("tmp")
    pb.to_mesh(tmp)
    pb.free()
    bm.from_mesh(tmp)
    bpy.data.meshes.remove(tmp)

def new_part():
    pb = bmesh.new()
    return pb, pb.faces.layers.int.new("zone")

def new_mesh():
    bm = bmesh.new()
    bm.faces.layers.int.new("zone")
    return bm

def _finish_part(bm, pb, pz, z, matrix=None):
    for f in pb.faces:
        f[pz] = z
    if matrix is not None:
        for v in pb.verts:
            v.co = matrix @ v.co
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    if all(e.is_manifold for e in pb.edges) and pb.calc_volume(signed=True) < 0:  # recalc sometimes picks the inside
        bmesh.ops.reverse_faces(pb, faces=pb.faces)
    merge(bm, pb)

def box(bm, z, centre, size, bevel=0.0, rot=None, matrix=None):
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    for v in pb.verts:
        p = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
        if rot is not None:
            p = rot @ p
        v.co = p + Vector(centre)
    if bevel > 0:
        bmesh.ops.bevel(pb, geom=list(pb.verts) + list(pb.edges), offset=bevel, segments=1, affect="EDGES", profile=0.5)
    _finish_part(bm, pb, pz, z, matrix)

def lathe(bm, z, centre, profile, sides=10, matrix=None, caps=True):
    """Turned part: profile = [(height, radius), ...] along local Z, then 'matrix' (rotation) and 'centre'."""
    pb, pz = new_part()
    rings = []
    for h, r in profile:
        ring = []
        for a in (2 * math.pi * i / sides for i in range(sides)):
            p = Vector((math.cos(a) * r, math.sin(a) * r, h))
            if matrix is not None:
                p = matrix @ p
            ring.append(pb.verts.new(p + Vector(centre)))
        rings.append(ring)
    for k in range(len(rings) - 1):
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((rings[k][i], rings[k][j], rings[k + 1][j], rings[k + 1][i]))
    if caps:
        pb.faces.new(list(reversed(rings[0])))
        pb.faces.new(rings[-1])
    _finish_part(bm, pb, pz, z)

def prism(bm, z, outline, y0, y1, matrix=None):
    """2D outline in the X/Z plane extruded from y0 to y1."""
    pb, pz = new_part()
    front = [pb.verts.new((x, y0, zz)) for x, zz in outline]
    back = [pb.verts.new((x, y1, zz)) for x, zz in outline]
    pb.faces.new(front); pb.faces.new(back)
    n = len(outline)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((front[i], front[j], back[j], back[i]))
    _finish_part(bm, pb, pz, z, matrix)

def prism_z(bm, z, outline_xy, z0, z1, matrix=None):
    """2D outline in the X/Y plane extruded upward from z0 to z1."""
    pb, pz = new_part()
    lo = [pb.verts.new((x, y, z0)) for x, y in outline_xy]
    hi = [pb.verts.new((x, y, z1)) for x, y in outline_xy]
    pb.faces.new(lo); pb.faces.new(hi)
    n = len(outline_xy)
    for i in range(n):
        j = (i + 1) % n
        pb.faces.new((lo[i], lo[j], hi[j], hi[i]))
    _finish_part(bm, pb, pz, z, matrix)

def bar(bm, z, a, b, y, width, depth, matrix=None):
    """Bar in the X/Z plane from 2D point a to b at depth y."""
    a3, b3 = Vector((a[0], y, a[1])), Vector((b[0], y, b[1]))
    d = b3 - a3
    if d.length < 1e-4:
        return
    rot = Matrix.Rotation(-math.atan2(d.z, d.x), 3, "Y")
    box(bm, z, (a3 + b3) / 2, (d.length + width * 0.5, depth, width), rot=rot, matrix=matrix)

def rod(bm, z, a, b, radius, sides=8):
    """Round rod between two 3D points."""
    a, b = Vector(a), Vector(b)
    d = b - a
    rot = d.to_track_quat("Z", "Y").to_matrix()
    lathe(bm, z, a, [(0, radius), (d.length, radius)], sides=sides, matrix=rot)

def band(bm, z, pts, y, width, depth, closed=True):
    seq = pts + ([pts[0]] if closed else [])
    for a, b in zip(seq[:-1], seq[1:]):
        bar(bm, z, a, b, y, width, depth)

def dome(bm, z, at, axis, r, h, sides=8):
    pb, pz = new_part()
    axis = Vector(axis).normalized()
    t1 = axis.orthogonal().normalized(); t2 = axis.cross(t1)
    at = Vector(at)
    ring = [pb.verts.new(at + (t1 * math.cos(a) + t2 * math.sin(a)) * r) for a in (2 * math.pi * i / sides for i in range(sides))]
    mid = [pb.verts.new(at + axis * h * 0.6 + (t1 * math.cos(a) + t2 * math.sin(a)) * r * 0.75) for a in (2 * math.pi * i / sides for i in range(sides))]
    tip = pb.verts.new(at + axis * h)
    for i in range(sides):
        j = (i + 1) % sides
        pb.faces.new((ring[i], ring[j], mid[j], mid[i])); pb.faces.new((mid[i], mid[j], tip))
    pb.faces.new(list(reversed(ring)))
    _finish_part(bm, pb, pz, z)

def finial(bm, z, at, size):
    lathe(bm, z, at, [(0, size * 0.75), (size * 0.25, size * 0.75), (size * 0.35, size * 0.45),
                      (size * 0.9, size * 0.6), (size * 1.4, size * 0.35), (size * 1.9, size * 0.08), (size * 2.0, 0.0)], sides=8)

def arch_outline(half_w, z_bottom, spring, apex, n=8):
    """Pointed-arch panel outline (counter-clockwise seen from -Y), the motif shared by every piece."""
    rise = apex - spring
    right = [(half_w * (1 - i / n), spring + rise * math.sqrt(i / n)) for i in range(n + 1)]
    return [(-half_w, z_bottom), (half_w, z_bottom)] + right + [(-x, zz) for x, zz in reversed(right[:-1])]

def circle(r, cz=0.0, n=16, cx=0.0):
    return [(cx + math.cos(a) * r, cz + math.sin(a) * r) for a in (2 * math.pi * i / n for i in range(n))]

def cushion(bm, hx, hy, thick, matrix, z_body, z_trim, buttons=((0, 0),), m=8, piping=True):
    """Plump cushion like the floor cushions (puffy, button tufts, piping). Local Z = thickness."""
    pb, pz = new_part()
    g = [-1 + 2 * i / m for i in range(m + 1)]
    def mapxy(u, v):
        dx = u * math.sqrt(max(0.0, 1 - v * v / 2)); dy = v * math.sqrt(max(0.0, 1 - u * u / 2))
        return (0.75 * u + 0.25 * dx) * hx, (0.75 * v + 0.25 * dy) * hy
    def puff(u, v):
        return max(0.0, (1 - u * u) * (1 - v * v)) ** 0.45
    def top(u, v):
        h = thick * 0.5 + thick * 0.55 * puff(u, v)
        for bu, bv in buttons:
            h -= thick * 0.3 * math.exp(-((u - bu) ** 2 + (v - bv) ** 2) / 0.03) * puff(u, v)
        return h
    T, B = {}, {}
    for i in range(m + 1):
        for j in range(m + 1):
            x, y = mapxy(g[i], g[j])
            edge = i in (0, m) or j in (0, m)
            T[i, j] = pb.verts.new((x, y, 0.0 if edge else top(g[i], g[j])))
            B[i, j] = T[i, j] if edge else pb.verts.new((x, y, -(thick * 0.45 * min(1.0, puff(g[i], g[j]) * 1.5))))
    faces = []
    for i in range(m):
        for j in range(m):
            faces.append((pb.faces.new((T[i, j], T[i + 1, j], T[i + 1, j + 1], T[i, j + 1])), z_body))
            faces.append((pb.faces.new((B[i, j + 1], B[i + 1, j + 1], B[i + 1, j], B[i, j])), z_body))
    if piping:
        loop = [(i, 0) for i in range(m)] + [(m, j) for j in range(m)] + [(i, m) for i in range(m, 0, -1)] + [(0, j) for j in range(m, 0, -1)]
        loop = loop[::2]
        rings = []
        r = min(thick * 0.15, 0.012)
        for (i, j) in loop:
            p = T[i, j].co.copy()
            o = Vector((p.x, p.y, 0)).normalized()
            c = p + o * r * 0.6
            rings.append([pb.verts.new(c + o * r), pb.verts.new(c + Vector((0, 0, r))), pb.verts.new(c - o * r * 0.6), pb.verts.new(c - Vector((0, 0, r)))])
        for k in range(len(rings)):
            a, b = rings[k], rings[(k + 1) % len(rings)]
            for s in range(4):
                faces.append((pb.faces.new((a[s], a[(s + 1) % 4], b[(s + 1) % 4], b[s])), z_trim))
    for f, zz in faces:
        f[pz] = zz
    for v in pb.verts:
        v.co = matrix @ v.co
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)
    n = (matrix.to_3x3() @ Vector((0, 0, 1))).normalized()
    for bu, bv in buttons:
        x, y = mapxy(bu, bv)
        dome(bm, z_trim, matrix @ Vector((x, y, top(bu, bv))), n, 0.016, 0.01, sides=6)

def tassel(bm, zt, zn, at, out=Vector((0, 0, 0))):
    pb, pz = new_part()
    sides = 8
    at, out = Vector(at), Vector(out)
    def ring(ctr, rad, drop_odd=0.0, rad_odd=None):
        vs = []
        for i in range(sides):
            a = 2 * math.pi * i / sides
            rr = rad if (i % 2 == 0 or rad_odd is None) else rad_odd
            vs.append(pb.verts.new(ctr + Vector((math.cos(a) * rr, math.sin(a) * rr, drop_odd if i % 2 else 0.0))))
        return vs
    c1 = at + out * 0.004 + Vector((0, 0, -0.012)); c2 = at + out * 0.006 + Vector((0, 0, -0.022)); c3 = at + out * 0.012 + Vector((0, 0, -0.06))
    r0, r1, r2 = ring(at, 0.011), ring(c1, 0.009), ring(c2, 0.009)
    r3 = ring(c3, 0.02, drop_odd=0.008, rad_odd=0.015)
    top = pb.verts.new(at + Vector((0, 0, 0.012)))
    zones = []
    for i in range(sides):
        j = (i + 1) % sides
        zones += [(pb.faces.new((r0[j], r0[i], top)), zt), (pb.faces.new((r0[i], r0[j], r1[j], r1[i])), zt),
                  (pb.faces.new((r1[i], r1[j], r2[j], r2[i])), zn), (pb.faces.new((r2[i], r2[j], r3[j], r3[i])), zt)]
    hollow = pb.verts.new(c3 + Vector((0, 0, 0.01)))
    for i in range(sides):
        zones.append((pb.faces.new((r3[i], r3[(i + 1) % sides], hollow)), zt))
    for f, zz in zones:
        f[pz] = zz
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    merge(bm, pb)

def soft_slab(bm, z, centre, size, sag=0.0, m=5):
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    bmesh.ops.subdivide_edges(pb, edges=list(pb.edges), cuts=m, use_grid_fill=True)
    sx, sy, sz = size
    for v in pb.verts:
        x, y, zz = v.co.x * 2, v.co.y * 2, v.co.z * 2
        corner = (abs(x) * abs(y)) ** 3
        p = Vector((x * sx / 2 * (1 - 0.02 * corner), y * sy / 2 * (1 - 0.02 * corner), zz * sz / 2))
        if zz > 0.99:
            p.z += sag * max(0.0, (1 - x * x) * (1 - y * y)) ** 0.5
        v.co = p + Vector(centre)
    _finish_part(bm, pb, pz, z)

def transform(bm, matrix):
    for v in bm.verts:
        v.co = matrix @ v.co

def jitter(bm, amount, seed=None):
    r = random.Random(seed) if seed is not None else rng
    for v in bm.verts:
        v.co += Vector((r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(-1, 1))) * amount

def finish(bm):
    big = [f for f in bm.faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)

def add(bm, other, matrix=Matrix()):
    """Merge a finished piece (another bmesh) into bm, transformed by matrix (for dressed variants)."""
    for v in other.verts:
        v.co = matrix @ v.co
    merge(bm, other)

def floor_to_zero(bm):
    zmin = min(v.co.z for v in bm.verts)
    for v in bm.verts:
        v.co.z -= zmin

# ---------------------------------------------------------------- objects, UVs, export, preview
GLASS_ZONE = 90   # faces with zone >= 90 go to material slot 1 (glass / glow), see make_object(extra_material=...)

def apply_uvs(ob, zone_map):
    """Each connected part gets its zone's swatch with its own bottom-to-top shade, like the pack's pieces.
    zone_map: zone -> palette name. Zones >= GLASS_ZONE go to material slot 1 with planar UVs."""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.active
    zone = bm.faces.layers.int.get("zone")
    remaining = set(bm.faces)
    while remaining:
        seed = remaining.pop()
        piece, stack = {seed}, [seed]
        while stack:
            f = stack.pop()
            for e in f.edges:
                for g in e.link_faces:
                    if g in remaining:
                        remaining.discard(g); piece.add(g); stack.append(g)
        zmin = min(v.co.z for f in piece for v in f.verts)
        zmax = max(v.co.z for f in piece for v in f.verts)
        for f in piece:
            zz = f[zone]
            if zz >= GLASS_ZONE:
                f.material_index = 1
            else:
                f.material_index = 0
            name = zone_map.get(zz, "wood")
            (sx, sy), t0, t1 = PALETTE[name]
            for loop in f.loops:
                h = (loop.vert.co.z - zmin) / max(1e-6, zmax - zmin)
                t = t0 + (t1 - t0) * h
                u = (sx + 16 + ((loop.vert.co.x + loop.vert.co.y) * 9 % 8 - 4)) / ATLAS_PX
                v = (sy + 2 + t * 60) / ATLAS_PX
                loop[uv].uv = (u, v)
    bm.to_mesh(me)
    bm.free()

_mats = {}

def atlas_material(atlas_path):
    if "atlas" in _mats:
        return _mats["atlas"]
    img = bpy.data.images.load(atlas_path)
    mat = bpy.data.materials.new("TFD_Atlas_1A")   # same name as the pack material; Unity remaps to it
    mat.use_nodes = True
    nt = mat.node_tree
    for nd in list(nt.nodes):
        nt.nodes.remove(nd)
    tex = nt.nodes.new("ShaderNodeTexImage"); tex.image = img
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
    _mats["atlas"] = mat
    return mat

def extra_material(name, color, emission=0.0):
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = color
    if emission > 0:
        b.inputs["Emission Color"].default_value = color
        b.inputs["Emission Strength"].default_value = emission
    _mats[name] = m
    return m

def make_object(name, bm, zone_map, atlas_path, extra=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.data.materials.append(atlas_material(atlas_path))
    if extra is not None:
        ob.data.materials.append(extra)
    apply_uvs(ob, zone_map)
    for p in ob.data.polygons:
        p.use_smooth = False
    return ob

def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear()

def export_fbx(objects, path):
    bpy.ops.object.select_all(action="DESELECT")
    for ob in objects:
        ob.location = (0, 0, 0)
        ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, path_mode="STRIP")
    print("TRIS", {ob.name: sum(len(p.vertices) - 2 for p in ob.data.polygons) for ob in objects})
    print("SIZE", {ob.name: tuple(round(d, 2) for d in ob.dimensions) for ob in objects})

def preview(objects, out_jpg, blend_path, spacing=0.35, row_width=7.0, cam_height=None):
    """Lays the pieces out in rows (fronts toward -Y) and renders a toon preview, then saves the .blend."""
    scene = bpy.context.scene
    x, y, row_depth = 0.0, 0.0, 0.0
    rows = [[]]
    for ob in objects:
        w, d = ob.dimensions.x, ob.dimensions.y
        minx = min(c[0] for c in ob.bound_box); miny = min(c[1] for c in ob.bound_box)
        if x > 0 and x + w > row_width:
            y += row_depth + spacing * 2
            x, row_depth = 0.0, 0.0
            rows.append([])
        ob.location = (x - minx, y - miny, 0)
        rows[-1].append(ob)
        x += w + spacing
        row_depth = max(row_depth, d)
    xs = [o.location.x + min(c[0] for c in o.bound_box) for o in objects] + [o.location.x + max(c[0] for c in o.bound_box) for o in objects]
    cx = (min(xs) + max(xs)) / 2
    for ob in objects:
        ob.location.x -= cx
    depth = y + row_depth
    hmax = max(o.dimensions.z for o in objects)
    floor_me = bpy.data.meshes.new("Floor")
    bmf = bmesh.new(); bmesh.ops.create_grid(bmf, x_segments=1, y_segments=1, size=max(8.0, row_width + 2)); bmf.to_mesh(floor_me); bmf.free()
    floor = bpy.data.objects.new("Floor", floor_me); scene.collection.objects.link(floor)
    floor.location = (0, depth / 2, 0)
    fm = bpy.data.materials.new("FloorPreview"); fm.use_nodes = True
    fm.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.55, 0.42, 0.30, 1)
    floor_me.materials.append(fm)
    sun_data = bpy.data.lights.new("Sun", "SUN"); sun_data.energy = 3.0
    sun = bpy.data.objects.new("Sun", sun_data); scene.collection.objects.link(sun)
    sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(-30))
    cam_data = bpy.data.cameras.new("Cam"); cam_data.lens = 30
    cam = bpy.data.objects.new("Cam", cam_data); scene.collection.objects.link(cam)
    span = max(row_width, depth * 1.6)
    ch = cam_height if cam_height is not None else max(1.6, hmax * 0.9 + span * 0.25)
    cam.location = (0.0, -span * 0.85 - 1.0, ch)
    cam.rotation_euler = (Vector((0.0, depth * 0.45, hmax * 0.35)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    world = bpy.data.worlds.new("W"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.22, 0.19, 0.24, 1)
    scene.world = world
    engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    scene.render.engine = "BLENDER_EEVEE" if "BLENDER_EEVEE" in engines else engines[0]
    scene.render.resolution_x, scene.render.resolution_y = 1600, 900
    scene.render.image_settings.file_format = "JPEG"
    scene.render.image_settings.quality = 90
    scene.view_settings.view_transform = "Standard"
    scene.render.filepath = out_jpg
    bpy.ops.render.render(write_still=True)
    bpy.ops.wm.save_as_mainfile(filepath=blend_path)
    print("DONE")

# ---------------------------------------------------------------- softer, more pack-like parts (08.12.2026)
def shade(ob, angle=42):
    """Smooth shading with sharp edges above 'angle' degrees, like the pack's urns and stone."""
    for p in ob.data.polygons: p.use_smooth = True
    ob.data.set_sharp_from_angle(angle=math.radians(angle))

def block(bm, z, centre, size, bevel=0.02, chips=0, seed=0, matrix=None):
    """Hewn stone block: rounded edges and 'chips' broken corners."""
    r = random.Random(seed)
    pb, pz = new_part()
    bmesh.ops.create_cube(pb, size=1.0)
    for v in pb.verts: v.co = Vector((v.co.x * size[0], v.co.y * size[1], v.co.z * size[2]))
    bmesh.ops.bevel(pb, geom=list(pb.verts) + list(pb.edges), offset=min(bevel, min(size) * 0.45), segments=2, affect="EDGES", profile=0.5)
    chip(pb, [Vector((sx * size[0] / 2, sy * size[1] / 2, size[2] / 2 * (1 if r.random() < 0.75 else -1))) for sx in (-1, 1) for sy in (-1, 1)], min(size), chips, r)
    for v in pb.verts: v.co += Vector(centre)
    _finish_part(bm, pb, pz, z, matrix)

def chip(pb, corners, s, chips, r):
    r.shuffle(corners)
    for c in corners[:chips]:
        n = (c.normalized() * 0.6 + Vector((math.copysign(r.uniform(0.2, 1), c.x), math.copysign(r.uniform(0.2, 1), c.y), math.copysign(r.uniform(0.2, 1), c.z)))).normalized()
        far = max(v.co.dot(n) for v in pb.verts)
        cut = bmesh.ops.bisect_plane(pb, geom=list(pb.verts) + list(pb.edges) + list(pb.faces), plane_co=n * (far - s * r.uniform(0.08, 0.2)), plane_no=n, clear_outer=True)
        edges = [g for g in cut["geom_cut"] if isinstance(g, bmesh.types.BMEdge)]
        if edges: bmesh.ops.contextual_create(pb, geom=edges)

def arc_block(bm, z, r0, r1, z0, z1, a0, a1, bevel=0.02, chips=0, seed=0, n=4):
    """Curved stone of a ring, between two radii, heights and angles."""
    r = random.Random(seed)
    pb, pz = new_part()
    rows = []
    for i in range(n + 1):
        a = a0 + (a1 - a0) * i / n
        rows.append([pb.verts.new((math.cos(a) * rr, math.sin(a) * rr, h)) for rr, h in ((r0, z0), (r1, z0), (r1, z1), (r0, z1))])
    for a, b in zip(rows[:-1], rows[1:]):
        for k in range(4): pb.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
    pb.faces.new(rows[0]); pb.faces.new(rows[-1])
    bmesh.ops.recalc_face_normals(pb, faces=pb.faces)
    hard = [e for e in pb.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.6]
    bmesh.ops.bevel(pb, geom=hard, offset=bevel, segments=2, affect="EDGES", profile=0.5)
    mid = sum((v.co for v in pb.verts), Vector()) / len(pb.verts)
    for v in pb.verts: v.co -= mid
    chip(pb, [(Vector((math.cos(a) * r1, math.sin(a) * r1, z1)) - mid) for a in (a0, a1)], z1 - z0, chips, r)
    for v in pb.verts: v.co += mid
    _finish_part(bm, pb, pz, z)

def flute(bm, z, profile, lobes, sides=None, centre=(0, 0, 0), flat_y=None, phase=0.0):
    """Turned part with lobes: profile = [(height, radius, lobe depth)]. flat_y cuts the back flat (for wall pieces)."""
    sides = sides or lobes * 5
    pb, pz = new_part()
    rings = []
    for h, r, amp in profile:
        ring = []
        for i in range(sides):
            a = 2 * math.pi * i / sides
            rr = r * (1 + amp * (2 * abs(math.cos(lobes * a / 2 + phase)) - 1.3))
            p = Vector((math.cos(a) * rr, math.sin(a) * rr, h)) + Vector(centre)
            if flat_y is not None: p.y = min(p.y, flat_y)
            ring.append(pb.verts.new(p))
        rings.append(ring)
    for a, b in zip(rings[:-1], rings[1:]):
        for i in range(sides):
            j = (i + 1) % sides
            pb.faces.new((a[i], a[j], b[j], b[i]))
    for ring in (rings[0], rings[-1]):
        c = pb.verts.new(sum((v.co for v in ring), Vector()) / sides)
        for i in range(sides): pb.faces.new((ring[i], ring[(i + 1) % sides], c))
    _finish_part(bm, pb, pz, z)

def zigzag(bm, z, x0, x1, zc, h, y, depth, n, matrix=None):
    """Row of small carved triangles (the border on the pack's chests), front at y - depth."""
    w = (x1 - x0) / n
    for i in range(n):
        x = x0 + (i + 0.5) * w
        pb, pz = new_part()
        base = [pb.verts.new((x - w * 0.5, y, zc + h / 2)), pb.verts.new((x + w * 0.5, y, zc + h / 2)), pb.verts.new((x, y, zc - h / 2))]
        tip = pb.verts.new((x, y - depth, zc + h * 0.2))
        for k in range(3): pb.faces.new((base[k], base[(k + 1) % 3], tip))
        pb.faces.new(base)
        _finish_part(bm, pb, pz, z, matrix)

def crack(bm, z, pts, width, normal, seed=0):
    """Thin dark crack lying on a surface: a jagged strip through the points."""
    r = random.Random(seed)
    n = Vector(normal).normalized()
    pts = [Vector(p) for p in pts]
    pb, pz = new_part()
    L, R = [], []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(0, i - 1)]).normalized()
        s = d.cross(n).normalized() * width * (0.15 if i in (0, len(pts) - 1) else r.uniform(0.6, 1.1)) / 2
        L.append(pb.verts.new(p + s + n * 0.003)); R.append(pb.verts.new(p - s + n * 0.003))
    for i in range(len(pts) - 1):
        f = pb.faces.new((L[i], L[i + 1], R[i + 1], R[i]))
        f.normal_update()
        if f.normal.dot(n) < 0: f.normal_flip()
    for f in pb.faces: f[pz] = z
    merge(bm, pb)
