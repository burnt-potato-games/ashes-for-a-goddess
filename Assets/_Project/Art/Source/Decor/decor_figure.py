# AI-assisted: Claude Code, 08.12.2026, posed stone figures for the statues, from the CC0 Quaternius Universal Base female. Reviewed by: pending.
import os
import bpy
from mathutils import Vector, Matrix

BASE = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../../ThirdParty/Quaternius/UniversalBaseCharacters"))
V = Vector

def _aim(arm, bone, child, d):
    """Turn a bone so that it points (to its child) along d, in the figure's space (front +Y, her right arm +X)."""
    pb = arm.pose.bones[bone]
    inv = arm.matrix_world.to_3x3().inverted()
    cur = arm.pose.bones[child].head - pb.head
    q = cur.normalized().rotation_difference((inv @ V(d)).normalized()).to_matrix().to_4x4()
    pb.matrix = Matrix.Translation(pb.head) @ q @ Matrix.Translation(-pb.head) @ pb.matrix
    bpy.context.view_layer.update()

def _turn(arm, bone, axis, angle):
    pb = arm.pose.bones[bone]
    ax = arm.matrix_world.to_3x3().inverted() @ V(axis)
    pb.matrix = Matrix.Translation(pb.head) @ Matrix.Rotation(angle, 4, ax) @ Matrix.Translation(-pb.head) @ pb.matrix
    bpy.context.view_layer.update()

def figure(aims, turns=(), hair="Hair_Long", curl=0.25):
    """Returns [(kind, [verts], [faces])] with the posed body, eyes and hair; front is -Y, feet at z = 0."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=BASE + "/Base Characters/Unity/Superhero_Female_FullBody.fbx")
    bpy.ops.import_scene.fbx(filepath=BASE + "/Hairstyles/Rigged to Head Bone/FBX (Unity)/" + hair + ".fbx")
    new = [o for o in bpy.data.objects if o not in before]
    arms = [o for o in new if o.type == "ARMATURE"]
    for a in arms:
        a.animation_data_clear()
        for b, axis, ang in turns: _turn(a, b, axis, ang)
        for b, c, d in aims: _aim(a, b, c, d)
        for s in "lr":
            for f in ("index", "middle", "ring", "pinky"):
                for k in (1, 2, 3):
                    pb = a.pose.bones["%s_0%d_%s" % (f, k, s)]
                    pb.rotation_mode = "XYZ"; pb.rotation_euler.x = curl
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get()
    flip = Matrix.Rotation(3.14159265, 4, "Z")
    out = []
    for o in new:
        if o.type != "MESH": continue
        ev = o.evaluated_get(dg); me = ev.to_mesh()
        m = flip @ ev.matrix_world
        kind = "hair" if o.name.startswith("Hair") else "brow" if o.name.startswith("Eyebrow") else "eyes" if o.name.startswith("Eyes") else "body"
        out.append((kind, [m @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons]))
        ev.to_mesh_clear()
    heads = {b.name: flip @ arms[0].matrix_world @ b.head for b in arms[0].pose.bones}
    for o in new: bpy.data.objects.remove(o)
    return out, heads
