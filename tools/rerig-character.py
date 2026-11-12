# Recompute a character's skin weights with Blender's bone-heat weighting.
# The game meshes are split along UV seams, and bone heat solves every loose piece on its own, so seams tear. The weights are
# therefore solved on a welded copy (one surface) and carried back to the original vertices by position.
import bpy, sys, bmesh
from mathutils import kdtree
src, dst = sys.argv[-2], sys.argv[-1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
for o in [o for o in bpy.data.objects if o.type == 'MESH' and len(o.vertex_groups) == 0]: bpy.data.objects.remove(o, do_unlink=True)
for b in arm.data.bones:
    if b.name.endswith('_End'): b.use_deform = False

# ---- inner skeleton: put every joint where the body actually is --------------------------------------------------
# The file arrives with a template skeleton dropped in at round-number positions; on this model the arm bones run along
# the outer skin and the leg bones sit 5 to 7 cm in front of the legs. Joints are re-seated from the mesh itself:
# horizontal slices give the centre line of each limb, and standard body proportions give the height of each joint.
import numpy as np
from mathutils import Vector
body = max((o for o in bpy.data.objects if o.type == 'MESH'), key=lambda o: len(o.data.vertices))
V = np.array([body.matrix_world @ v.co for v in body.data.vertices]); H = float(V[:, 2].max() - V[:, 2].min()); z0 = float(V[:, 2].min())
def slab(z, side=0, half=0.012):
    s = V[np.abs(V[:, 2] - (z0 + z)) < half]
    return s if side == 0 else s[s[:, 0] * side > -0.004]
def clusters(xs, gap=0.018):
    xs = np.sort(xs); out = [[xs[0], xs[0], 1]]
    for x in xs[1:]:
        if x - out[-1][1] > gap: out.append([x, x, 1])
        else: out[-1][1] = x; out[-1][2] += 1
    return [c for c in out if c[2] > 3]
def box_centre(s): return np.array([(s[:, 0].min() + s[:, 0].max()) / 2, (s[:, 1].min() + s[:, 1].max()) / 2])
def torso_y(z):
    s = slab(z); s = s[np.abs(s[:, 0]) < 0.06 * H]; return float((s[:, 1].min() + s[:, 1].max()) / 2) if len(s) > 4 else 0.0
def arm_centre(z, side):                               # the outermost separate piece at this height is the arm
    s = slab(z, side)
    if len(s) < 8: return None
    cl = clusters(np.abs(s[:, 0]))
    if len(cl) < 2: return None
    a, b, n = cl[-1]; t = s[(np.abs(s[:, 0]) >= a) & (np.abs(s[:, 0]) <= b)]
    return None if b - a > 0.16 * H / 1.78 else np.array([*box_centre(t), z0 + z])
def leg_centre(z, side):
    s = slab(z, side); cl = clusters(np.abs(s[:, 0])); a, b, n = cl[0]; t = s[(np.abs(s[:, 0]) >= a) & (np.abs(s[:, 0]) <= b)]
    return np.array([*box_centre(t), z0 + z])
J = {}
cy = torso_y
J['Hips'] = (0, cy(0.53 * H), z0 + 0.53 * H); J['Spine'] = (0, cy(0.585 * H), z0 + 0.585 * H); J['Spine1'] = (0, cy(0.655 * H), z0 + 0.655 * H); J['Spine2'] = (0, cy(0.725 * H), z0 + 0.725 * H)
neck_y = cy(0.80 * H) + 0.01 * H; J['Neck'] = (0, neck_y, z0 + 0.835 * H); J['Head'] = (0, neck_y - 0.004 * H, z0 + 0.885 * H); J['HeadTop_End'] = (0, neck_y - 0.004 * H, z0 + H)
for side, S in ((1, 'Left'), (-1, 'Right')):
    # arm: centres where it hangs clear of the body, then the joints at their usual heights
    pts = [c for c in (arm_centre(z, side) for z in np.arange(0.47 * H, 0.70 * H, 0.008 * H)) if c is not None]
    if len(pts) >= 6:
        P = np.array(pts); at = lambda z: np.array([np.interp(z, P[:, 2], P[:, 0]), np.interp(z, P[:, 2], P[:, 1]), z])
        elbow = at(z0 + 0.63 * H); wrist = at(max(z0 + 0.49 * H, P[:, 2].min() + 0.01)); top = P[P[:, 2] > P[:, 2].max() - 0.07 * H]
        kx = np.polyfit(top[:, 2], top[:, 0], 1); ky = np.polyfit(top[:, 2], top[:, 1], 1); zs = z0 + 0.795 * H
        sh = slab(0.795 * H, side); reach = np.abs(sh[:, 0]).max()
        shoulder = np.array([side * min(abs(np.polyval(kx, zs)), reach - 0.03 * H, 0.118 * H), np.clip(np.polyval(ky, zs), cy(0.795 * H) - 0.012 * H, cy(0.795 * H) + 0.012 * H), zs])
        low = P[P[:, 2] < wrist[2]]; tip = wrist + (wrist - elbow) / np.linalg.norm(wrist - elbow) * 0.10 * H
        J[S + 'Shoulder'] = (side * 0.022 * H, cy(0.80 * H) + 0.005 * H, z0 + 0.805 * H); J[S + 'Arm'] = tuple(shoulder); J[S + 'ForeArm'] = tuple(elbow); J[S + 'Hand'] = tuple(wrist); J[S + 'HandTip'] = tuple(tip)
    else: print('arm', S, 'is not clear of the body: keeping its joints')
    hip = np.array([side * 0.052 * H, cy(0.525 * H), z0 + 0.525 * H]); knee = leg_centre(0.275 * H, side); ank = leg_centre(0.075 * H, side); sole = slab(0.02 * H, side, 0.02 * H)
    front, back = sole[:, 1].min(), sole[:, 1].max(); L = back - front; heel_x = float(np.median(sole[sole[:, 1] > back - 0.12 * L][:, 0])); tip_x = float(np.median(sole[sole[:, 1] < front + 0.10 * L][:, 0]))   # the shoe may be turned out
    ankle = np.array([heel_x + (tip_x - heel_x) * 0.12, back - 0.27 * L, z0 + 0.055 * H]); ball = np.array([heel_x + (tip_x - heel_x) * 0.74, front + 0.28 * L, z0 + 0.02 * H])
    J[S + 'UpLeg'] = tuple(hip); J[S + 'Leg'] = tuple(knee); J[S + 'Foot'] = tuple(ankle); J[S + 'ToeBase'] = tuple(ball); J[S + 'ToeTip'] = (tip_x, front, z0 + 0.02 * H); J[S + 'FootGround_End'] = (ankle[0], ankle[1], z0)
TAIL = {'Hips': 'Spine', 'Spine': 'Spine1', 'Spine1': 'Spine2', 'Spine2': 'Neck', 'Neck': 'Head', 'Head': 'HeadTop_End'}
for S in ('Left', 'Right'): TAIL.update({S + 'Shoulder': S + 'Arm', S + 'Arm': S + 'ForeArm', S + 'ForeArm': S + 'Hand', S + 'Hand': S + 'HandTip', S + 'UpLeg': S + 'Leg', S + 'Leg': S + 'Foot', S + 'Foot': S + 'ToeBase', S + 'ToeBase': S + 'ToeTip'})
bpy.ops.object.select_all(action='DESELECT'); arm.select_set(True); bpy.context.view_layer.objects.active = arm; bpy.ops.object.mode_set(mode='EDIT')
inv = arm.matrix_world.inverted(); moved = []
for eb in arm.data.edit_bones: eb.use_connect = False
for eb in arm.data.edit_bones:
    n = eb.name.split(':')[-1].replace('mixamorig', '')
    if n not in J: continue
    old = arm.matrix_world @ eb.head; new = Vector(J[n]); moved.append((n, (new - old).length)); eb.head = inv @ new
    eb.tail = inv @ Vector(J[TAIL[n]]) if n in TAIL and TAIL[n] in J else eb.head + Vector((0, 0, 0.05))
    if (eb.tail - eb.head).length < 1e-3: eb.tail = eb.head + Vector((0, 0, 0.05))
bpy.ops.armature.calculate_roll(type='GLOBAL_POS_Y'); bpy.ops.object.mode_set(mode='OBJECT')
print('joints re-seated (metres moved):', ', '.join('%s %.3f' % (n, d) for n, d in moved))
def active(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
for m in [o for o in bpy.data.objects if o.type == 'MESH']:
    names = [g.name for g in m.vertex_groups]; keep = [[(names[g.group], g.weight) for g in v.groups] for v in m.data.vertices]
    # welded working copy
    active(m); bpy.ops.object.duplicate(); w = bpy.context.view_layer.objects.active; w.name = 'weld'
    for mod in list(w.modifiers): w.modifiers.remove(mod)
    w.vertex_groups.clear(); w.parent = None; w.matrix_world = m.matrix_world.copy()
    bm = bmesh.new(); bm.from_mesh(w.data); before = len(bm.verts); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bm.to_mesh(w.data); bm.free(); w.data.update()
    print('welded', before, '->', len(w.data.vertices))
    bpy.ops.object.select_all(action='DESELECT'); w.select_set(True); arm.select_set(True); bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO', keep_transform=True)
    got = sum(1 for v in w.data.vertices if len(v.groups) > 0); print('bone heat weighted', got, '/', len(w.data.vertices))
    active(w)
    bpy.ops.object.vertex_group_limit_total(group_select_mode='ALL', limit=4); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    wnames = [g.name for g in w.vertex_groups]; tree = kdtree.KDTree(len(w.data.vertices))
    weighted = [v for v in w.data.vertices if len(v.groups) > 0]
    tree = kdtree.KDTree(len(weighted))
    for i, v in enumerate(weighted): tree.insert(w.matrix_world @ v.co, i)
    tree.balance()
    # write back
    m.vertex_groups.clear(); groups = {}
    far = 0
    for v in m.data.vertices:
        co, i, dist = tree.find(m.matrix_world @ v.co)
        if dist > 0.02: far += 1
        for g in weighted[i].groups:
            if g.weight <= 0: continue
            nm = wnames[g.group]; vg = groups.get(nm) or groups.setdefault(nm, m.vertex_groups.new(name=nm)); vg.add([v.index], g.weight, 'REPLACE')
    print('copied back; vertices further than 2 cm from a solved one:', far)
    bpy.data.objects.remove(w, do_unlink=True)
    active(m); bpy.ops.object.vertex_group_normalize_all(group_select_mode='ALL', lock_active=False)
    if not any(md.type == 'ARMATURE' for md in m.modifiers): md = m.modifiers.new('Armature', 'ARMATURE'); md.object = arm
bpy.ops.export_scene.gltf(filepath=dst, export_format='GLB', export_skins=True, export_animations=False, export_yup=True, export_apply=False)
print('exported')
