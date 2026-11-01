"""Convert MakeHuman BVH poses (default 163-bone rig) to world-space bone deltas for the Mixamo rig used by the
Character Creator bodies and the cast. Output: web/cc/poses.json  {name: {n, tags, by, lic, q:{bone:[x,y,z,w]}, off:[x,y,z]}}
(three.js Y-up; apply as  worldTarget = q * worldRest  in hierarchy order, then lift/lower by off)."""
import bpy, os, json, glob, addon_utils, math
from mathutils import Quaternion, Vector, Matrix
addon_utils.enable('bl_ext.user_default.mpfb', default_set=True)
addon_utils.enable('io_anim_bvh', default_set=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.animationservice import AnimationService
D = '/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data/poses'
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
PH = {"gender": 0.0, "age": 0.5, "muscle": 0.5, "weight": 0.5, "proportions": 0.6, "height": 0.5, "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.33, "caucasian": 0.34, "asian": 0.33}}
def human(rig):
    info = {"phenotype": PH, "rig": rig, "proxy": "", "eyes": "", "eyebrows": "", "eyelashes": "", "tongue": "", "teeth": "", "hair": "", "targets": [], "clothes": [], "skin_mhmat": "",
            "skin_material_type": "GAMEENGINE", "eyes_material_type": "MAKESKIN", "clothes_material_type": "GAMEENGINE", "skin_material_settings": {}, "eyes_material_settings": {}, "expressions": [], "alternative_materials": {}}
    s = HumanService.get_default_deserialization_settings(); s['subdiv_levels'] = 0
    before = set(bpy.data.objects); HumanService.deserialize_from_dict(info, s)
    return next(o for o in bpy.data.objects if o not in before and o.type == 'ARMATURE')
MIX = human('mixamo')
MAP = {'Hips': 'root', 'Spine': 'spine04', 'Spine1': 'spine03', 'Spine2': 'spine01', 'Neck': 'neck01', 'Head': 'head'}
for s, S in (('Left', 'L'), ('Right', 'R')):
    MAP.update({s + 'Shoulder': 'shoulder01.' + S, s + 'Arm': 'upperarm02.' + S, s + 'ForeArm': 'lowerarm02.' + S, s + 'Hand': 'wrist.' + S,
                s + 'UpLeg': 'upperleg02.' + S, s + 'Leg': 'lowerleg02.' + S, s + 'Foot': 'foot.' + S, s + 'ToeBase': 'toe1-1.' + S})
    for f, k in (('Thumb', 1), ('Index', 2), ('Middle', 3), ('Ring', 4), ('Pinky', 5)):
        for j in (1, 2, 3): MAP['%sHand%s%d' % (s, f, j)] = 'finger%d-%d.%s' % (k, j, S)
yq = lambda q: [round(q.x, 5), round(q.z, 5), round(-q.y, 5), round(q.w, 5)]          # Blender Z-up -> three.js Y-up
yv = lambda v: [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]
def meta(d):
    m = {'tags': []}
    for f in glob.glob(d + '/*.meta'):
        for line in open(f, errors='ignore'):
            p = line.strip().split(None, 1)
            if len(p) < 2: continue
            if p[0] == 'tag': m['tags'].append(p[1].lower())
            elif p[0] in ('name', 'author', 'license'): m[p[0]] = p[1]
    return m
out = {}
names = sorted(os.listdir(D))
for name in names:
    bvh = glob.glob('%s/%s/*.bvh' % (D, name))
    if not bvh or name in ('tpose', 'benchmark'): continue
    DEF = human('default')
    try:
        AnimationService.import_bvh_file_as_pose(DEF, bvh[0])
    except Exception as e:
        print('FAIL', name, e); bpy.data.objects.remove(DEF, do_unlink=True); continue
    bpy.context.view_layer.update()
    W = DEF.matrix_world
    q = {}
    for mb, db in MAP.items():
        pb = DEF.pose.bones.get(db)
        if not pb: continue
        posed = (W @ pb.matrix).to_quaternion(); rest = (W @ pb.bone.matrix_local).to_quaternion()
        q[mb] = yq(posed @ rest.inverted())
    # ground it: whatever is lowest (feet when standing or on a chair, seat/feet/hands on the floor) touches the ground
    pts = ['foot.L', 'foot.R', 'toe1-1.L', 'toe1-1.R', 'lowerleg02.L', 'lowerleg02.R', 'upperleg01.L', 'upperleg01.R', 'root', 'wrist.L', 'wrist.R', 'head']
    lo_p = min((W @ DEF.pose.bones[n].tail).z for n in pts if n in DEF.pose.bones)
    lo_p = min(lo_p, min((W @ DEF.pose.bones[n].head).z for n in pts if n in DEF.pose.bones))
    lo_r = min(min((W @ DEF.data.bones[n].head_local).z, (W @ DEF.data.bones[n].tail_local).z) for n in ('foot.L', 'foot.R', 'toe1-1.L', 'toe1-1.R') if n in DEF.data.bones)
    root_p = W @ DEF.pose.bones['root'].head; root_r = W @ DEF.data.bones['root'].head_local
    off = Vector((root_p.x - root_r.x, root_p.y - root_r.y, (root_p.z - root_r.z) + (lo_r - lo_p)))
    m = meta(os.path.dirname(bvh[0]))
    tags = m['tags']; nm = (m.get('name') or name).replace('_', ' ')
    kind = 'sit' if any('sit' in t for t in tags) or 'sit' in name else 'stand' if any(k in name for k in ('stand', 'posing', 'fashion', 'akimbo', 'modest', 'ease', 'natural', 'shoulder', 'wine', 'curious', 'david', 'couture')) else 'action'
    out[name] = {'n': nm.title(), 'tags': tags, 'kind': kind, 'by': m.get('author', ''), 'lic': m.get('license', ''), 'q': q, 'off': yv(off)}
    print('OK', name, kind, [round(x, 3) for x in off], flush=True)
    bpy.data.objects.remove(DEF, do_unlink=True)
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and o.parent is None and o not in MIX.children]:
        if o.name.startswith('Human') and o.parent is None and not any(c is o for c in MIX.children_recursive): bpy.data.objects.remove(o, do_unlink=True)
json.dump(out, open('/home/claude/creator/web/cc/poses.json', 'w'), separators=(',', ':'))
print('poses', len(out))
