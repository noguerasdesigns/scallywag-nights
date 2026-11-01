"""Character Creator asset library builder (runs under bvenv bpy).
  base <f|m>               -> lib/base_<sex>.blend + out/base_<sex>.glb (basemesh body, rig, eyes, brows, lashes, body morphs)
  items <f|m> <list.json>  -> out/<sex>/<item>.glb   (each MakeHuman asset fitted to the base, skinned, with matching morphs)
"""
import sys, os, json, time, bpy, bmesh, addon_utils
import numpy as np
addon_utils.enable('bl_ext.user_default.mpfb', default_set=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.clothesservice import ClothesService
from mathutils.bvhtree import BVHTree
from mathutils import Vector

ROOT = '/home/claude/creator'; DATA = '/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data'
mode, sex = sys.argv[-2:] if sys.argv[-2] in ('base',) else sys.argv[-3:-1]
FEM = sex == 'f'
PH = {"gender": 0.0 if FEM else 1.0, "age": 0.5, "muscle": 0.5, "weight": 0.5, "proportions": 0.6, "height": 0.5,
      "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.33, "caucasian": 0.34, "asian": 0.33}}
# body morphs: name -> (phenotype overrides, extra targets)
MORPHS = {
    'heavy':     ({'weight': 1.0}, {'stomach-pregnant-incr': 0.35, 'measure-waist-circ-incr': 0.8, 'measure-hips-circ-incr': 0.4, 'measure-upperarm-circ-incr': 0.6,
                                    'measure-thigh-circ-incr': 0.6, 'measure-calf-circ-incr': 0.4, 'head-fat-incr': 0.5, 'measure-neck-circ-incr': 0.5}),
    'thin':      ({'weight': 0.0}, {'measure-waist-circ-decr': 0.5, 'measure-upperarm-circ-decr': 0.4, 'measure-thigh-circ-decr': 0.4}),
    'muscular':  ({'muscle': 1.0}, {'torso-muscle-pectoral-incr': 0.6, 'torso-vshape-incr': 0.5, 'measure-upperarm-circ-incr': 0.5, 'neck-scale-horiz-incr': 0.4, 'measure-thigh-circ-incr': 0.3}),
    'soft':      ({'muscle': 0.0}, {}),
    'older':     ({'age': 0.8}, {}),
    'hips':      ({}, {'measure-hips-circ-incr': 1.0, 'buttocks-volume-incr': 1.0, 'hip-scale-horiz-incr': 0.5}),
    'belly':     ({}, {'stomach-pregnant-incr': 0.6, 'measure-waist-circ-incr': 0.6}),
    'shoulders': ({}, {'measure-shoulder-dist-incr': 1.0, 'torso-vshape-incr': 0.6}),
    'faceFull':  ({}, {'head-fat-incr': 1.0}),
}
if FEM:
    MORPHS['bust'] = ({'cupsize': 1.0}, {})
    MORPHS['bustSmall'] = ({'cupsize': 0.0}, {})

def human(ph, targets=(), full=True):
    info = {"phenotype": ph, "rig": "mixamo" if full else "", "proxy": "", "eyes": "low-poly.mhclo" if full else "",
            "eyebrows": ("eyebrow011" if FEM else "eyebrow002") + ".mhclo" if full else "", "eyelashes": "eyelashes02.mhclo" if full else "",
            "tongue": "", "teeth": "", "hair": "", "targets": [{'target': k, 'value': v} for k, v in targets], "clothes": [],
            "skin_mhmat": "", "skin_material_type": "GAMEENGINE", "eyes_material_type": "MAKESKIN", "clothes_material_type": "GAMEENGINE",
            "skin_material_settings": {}, "eyes_material_settings": {}, "expressions": [], "alternative_materials": {}}
    s = HumanService.get_default_deserialization_settings(); s['subdiv_levels'] = 0
    return HumanService.deserialize_from_dict(info, s)

def mixco(o):
    k = o.shape_key_add(name='__tmp', from_mix=True)
    a = np.empty(len(k.data) * 3, np.float32); k.data.foreach_get('co', a); o.shape_key_remove(k)
    return a.reshape(-1, 3)

def setco(key, co): key.data.foreach_set('co', co.astype(np.float32).ravel())

def morph_asset(asset, basemesh, mhclo=None):
    """Give a fitted asset one shape key per body morph by refitting it to the body with that morph at 1.
    Coordinates are gathered first (MPFB refits shape-keyed meshes through edit mode), keys are added last."""
    kb = basemesh.data.shape_keys.key_blocks
    if asset.data.shape_keys: asset.shape_key_clear()
    rd = lambda: (lambda a: (asset.data.vertices.foreach_get('co', a), a)[1])(np.empty(len(asset.data.vertices) * 3, np.float32))
    ClothesService.fit_clothes_to_human(asset, basemesh, mhclo, set_parent=False)
    base = rd(); cos = {}
    for m in MORPHS:
        kb[m].value = 1.0
        ClothesService.fit_clothes_to_human(asset, basemesh, mhclo, set_parent=False)
        cos[m] = rd(); kb[m].value = 0.0
    asset.data.vertices.foreach_set('co', base); asset.data.update()
    asset.shape_key_add(name='Basis', from_mix=False)
    for m in MORPHS:
        asset.shape_key_add(name=m, from_mix=False).data.foreach_set('co', cos[m])
    print('  morph', asset.name, {m: round(float(np.abs(cos[m] - base).max()), 4) for m in list(MORPHS)[:4]}, flush=True)

BODY_IDX = None
def covered(body, objs):
    """Body vertices sitting just under (or poking through) an opaque garment: hidden at runtime so skin never shows through."""
    global BODY_IDX
    me = body.data
    if BODY_IDX is None:
        gi = body.vertex_groups['body'].index
        BODY_IDX = np.array([v.index for v in me.vertices if any(g.group == gi and g.weight > 0.5 for g in v.groups)])
    co = mixco(body)
    if not hasattr(covered, 'tris'):
        lt = me.loop_triangles if len(me.loop_triangles) else (me.calc_loop_triangles(), me.loop_triangles)[1]
        tv = np.empty(len(lt) * 3, np.int32); lt.foreach_get('vertices', tv); covered.tris = tv.reshape(-1, 3)
    t = covered.tris; fn = np.cross(co[t[:, 1]] - co[t[:, 0]], co[t[:, 2]] - co[t[:, 0]])
    nr = np.zeros_like(co); np.add.at(nr, t[:, 0], fn); np.add.at(nr, t[:, 1], fn); np.add.at(nr, t[:, 2], fn)
    nr /= np.maximum(np.linalg.norm(nr, axis=1, keepdims=True), 1e-9)
    out = set()
    for o in objs:
        if any(m and (any(n.type == 'TEX_IMAGE' and n.image and n.image.depth == 32 and n.image.alpha_mode != 'NONE' and has_holes(n.image) for n in (m.node_tree.nodes if m.node_tree else []))) for m in o.data.materials):
            continue
        cv = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', cv)
        tree = BVHTree.FromPolygons([Vector(v) for v in cv.reshape(-1, 3)], [tuple(p.vertices) for p in o.data.polygons])
        for i in BODY_IDX:
            p, n = Vector(co[i]), Vector(nr[i])
            h = tree.ray_cast(p, n, 0.035)
            if h[0] is None: h = tree.ray_cast(p, -n, 0.03)
            if h[0] is not None: out.add(int(i))
    # erode one ring so openings (armholes, necklines, cuffs) keep their skin edge
    if not hasattr(covered, 'nb'):
        ev = np.empty(len(me.edges) * 2, np.int32); me.edges.foreach_get('vertices', ev); covered.nb = ev.reshape(-1, 2)
    e = covered.nb; inn = np.zeros(len(co), bool); inn[list(out)] = True
    bad = np.zeros(len(co), bool); bad[e[:, 0][~inn[e[:, 1]]]] = True; bad[e[:, 1][~inn[e[:, 0]]]] = True
    keep = inn & ~bad
    bodyset = np.zeros(len(co), bool); bodyset[BODY_IDX] = True
    return [int(i) for i in np.where(keep & bodyset)[0]]

_holes = {}
def has_holes(img):
    if img.name in _holes: return _holes[img.name]
    try:
        a = np.empty(img.size[0] * img.size[1] * 4, np.float32); img.pixels.foreach_get(a); al = a[3::4]
        r = bool((al < 0.5).mean() > 0.02 and (al > 0.5).mean() > 0.02)
    except Exception: r = False
    _holes[img.name] = r; return r

def export(objs, path, attrs=False):
    for o in bpy.data.objects: o.select_set(o in objs)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', use_selection=True, export_skins=True, export_animations=False,
                              export_morph=True, export_morph_normal=False, export_yup=True, export_image_format='AUTO',
                              export_attributes=attrs, export_apply=False)

os.makedirs(ROOT + '/out/' + sex, exist_ok=True); os.makedirs(ROOT + '/lib', exist_ok=True)

if mode == 'base':
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    deltas = {}
    for name, (po, tg) in MORPHS.items():                      # throwaway humans just to read shapes
        ph = json.loads(json.dumps(PH)); ph.update(po)
        h = human(ph, tg.items(), full=False)
        deltas[name] = mixco(h)
        for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
    H = human(PH); body = bpy.data.objects['Human']; arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    base = mixco(body)
    basis = np.empty(len(body.data.vertices) * 3, np.float32); body.data.vertices.foreach_get('co', basis); basis = basis.reshape(-1, 3)
    for name in MORPHS:
        k = body.shape_key_add(name=name, from_mix=False); setco(k, basis + (deltas[name] - base)); k.value = 0.0
        print('morph', name, 'max mm', float(np.abs(deltas[name] - base).max() * 100))
    bpy.ops.wm.save_as_mainfile(filepath=ROOT + '/lib/base_%s.blend' % sex)
    # ---- body export copy: bake macros into Basis, keep morphs, drop helper geometry ----
    assets = [o for o in bpy.data.objects if o.type == 'MESH' and o is not body]
    for a in assets: morph_asset(a, body)
    cp = body.copy(); cp.data = body.data.copy(); bpy.context.scene.collection.objects.link(cp); cp.name = 'Body'
    mk = {m: base + (deltas[m] - base) for m in MORPHS}
    cp.shape_key_clear(); cp.data.vertices.foreach_set('co', base.ravel())
    cp.shape_key_add(name='Basis', from_mix=False)
    for m in MORPHS: setco(cp.shape_key_add(name=m, from_mix=False), mk[m])
    at = cp.data.attributes.new('_BASEIDX', 'FLOAT', 'POINT'); at.data.foreach_set('value', np.arange(len(base), dtype=np.float32))
    for md in list(cp.modifiers):
        if md.type == 'MASK': cp.modifiers.remove(md)
    gi = cp.vertex_groups['body'].index
    keep = np.zeros(len(base), bool)
    for v in cp.data.vertices:
        for g in v.groups:
            if g.group == gi and g.weight > 0.5: keep[v.index] = True
    bm = bmesh.new(); bm.from_mesh(cp.data); bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in np.where(~keep)[0]], context='VERTS'); bm.to_mesh(cp.data); bm.free()
    for g in [g for g in cp.vertex_groups if not g.name.startswith('mixamorig')]: cp.vertex_groups.remove(g)
    for m in cp.data.materials: m.name = 'skin'
    body.hide_set(True)
    export([arm, cp] + assets, ROOT + '/out/base_%s.glb' % sex, attrs=True)
    print('BASE', sex, len(cp.data.vertices), os.path.getsize(ROOT + '/out/base_%s.glb' % sex))

else:
    lst = json.load(open(sys.argv[-1]))
    bpy.ops.wm.open_mainfile(filepath=ROOT + '/lib/base_%s.blend' % sex)
    body = bpy.data.objects['Human']; arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    for o in [o for o in bpy.data.objects if o.type == 'MESH' and o is not body]: bpy.data.objects.remove(o, do_unlink=True)
    for it in lst:
        dst = ROOT + '/out/%s/%s.glb' % (sex, it['name'])
        if os.path.exists(dst): continue
        t = time.time()
        try:
            before = set(bpy.data.objects)
            o = HumanService.add_mhclo_asset(it['mhclo'], body, asset_type=it.get('atype', 'Clothes'), subdiv_levels=0,
                                             material_type='GAMEENGINE', import_subrig=False)
            new = [x for x in bpy.data.objects if x not in before and x.type == 'MESH']
            for x in new:
                for md in list(x.modifiers):
                    if md.type not in ('ARMATURE',): x.modifiers.remove(md)
                morph_asset(x, body)
                x.name = it['name']
            if it.get('slot') in ('top', 'bottom', 'full', 'underTop', 'underBottom', 'underFull', 'shoes', 'hat'):
                cov = covered(body, new)
                json.dump(cov, open(dst[:-4] + '.cov.json', 'w'))
            export([arm] + new, dst)
            print('OK', it['name'], len(o.data.vertices), round(time.time() - t, 1), os.path.getsize(dst), flush=True)
        except Exception as e:
            print('FAIL', it['name'], repr(e)[:200], flush=True)
        for x in [x for x in bpy.data.objects if x.type == 'MESH' and x is not body]: bpy.data.objects.remove(x, do_unlink=True)
        for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
            for d in [d for d in coll if d.users == 0]: coll.remove(d)
