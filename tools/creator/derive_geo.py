"""Geometry-derived Scallywag closet items, re-registered as MakeHuman clothes so they follow every body slider.
   sc_fitted_cap  <- toigo_maga_hat geometry, brim flattened dead straight, plain wool (no lettering)
   sc_bushy_beard <- grinsegold_full_beard, five stacked shells that bush outward and sag lower, wispy outer layers"""
import bpy, bmesh, os, shutil, math, addon_utils, numpy as np
from mathutils import Vector
addon_utils.enable('bl_ext.user_default.mpfb', default_set=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.clothesservice import ClothesService
D = '/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data/clothes/'; TEX = '/home/claude/creator/assets_tex/'
for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
PH = {"gender": 1.0, "age": 0.5, "muscle": 0.5, "weight": 0.5, "proportions": 0.6, "height": 0.5, "cupsize": 0.5, "firmness": 0.5, "race": {"african": 0.33, "caucasian": 0.34, "asian": 0.33}}
info = {"phenotype": PH, "rig": "", "proxy": "", "eyes": "", "eyebrows": "", "eyelashes": "", "tongue": "", "teeth": "", "hair": "", "targets": [], "clothes": [], "skin_mhmat": "",
        "skin_material_type": "GAMEENGINE", "eyes_material_type": "MAKESKIN", "clothes_material_type": "GAMEENGINE", "skin_material_settings": {}, "eyes_material_settings": {}, "expressions": [], "alternative_materials": {}}
st = HumanService.get_default_deserialization_settings(); st['subdiv_levels'] = 0
body = HumanService.deserialize_from_dict(info, st)

def fitted(src):
    before = set(bpy.data.objects)
    HumanService.add_mhclo_asset(src, body, asset_type='Clothes', subdiv_levels=0, material_type='GAMEENGINE', import_subrig=False)
    o = next(x for x in bpy.data.objects if x not in before and x.type == 'MESH')
    dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    me.transform(o.matrix_world); n = bpy.data.objects.new('tmp', me); bpy.context.scene.collection.objects.link(n)
    bpy.data.objects.remove(o, do_unlink=True); return n

def register(o, name, texfile, z_depth, author, lic, alpha=False, nrm=None):
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) != 3]); bm.to_mesh(o.data); bm.free()
    for g in list(o.vertex_groups): o.vertex_groups.remove(g)
    o.vertex_groups.new(name='body').add(list(range(len(o.data.vertices))), 1.0, 'REPLACE')
    o.name = name; o.data.name = name
    d = D + name; os.makedirs(d, exist_ok=True)
    mh = ClothesService.create_mhclo_from_clothes_matching(body, o, properties_dict={'name': name, 'uuid': name})
    mh.write_mhclo(d + '/' + name + '.mhclo', also_export_mhmat=False, also_export_obj=True)
    if os.path.dirname(texfile): shutil.copy(texfile, d + '/' + os.path.basename(texfile)); texfile = os.path.basename(texfile)
    else: shutil.copy(TEX + texfile, d + '/' + texfile)
    if nrm: shutil.copy(nrm, d + '/' + os.path.basename(nrm))
    t = open(d + '/' + name + '.mhclo').read()
    t = t.replace('# author: Unknown', '# author: ' + author).replace('# license: CC0', '# license: ' + lic)
    import re; t = re.sub(r'(?m)^z_depth \d+', 'z_depth %d' % z_depth, t)
    if '\nmaterial ' not in t: t = t.replace('obj_file', 'material %s.mhmat\nobj_file' % name, 1)
    open(d + '/' + name + '.mhclo', 'w').write(t)
    open(d + '/' + name + '.mhmat', 'w').write('# MakeHuman Material definition\nname %s\ndiffuseColor 1 1 1\nspecularColor 0.1 0.1 0.1\nshininess 0.1\nopacity 1\nbackfaceCull false\n%sdiffuseTexture %s\nshader data/shaders/glsl/phong\nshaderConfig diffuse true\n%s' % (name, 'transparent true\nalphaToCoverage true\n' if alpha else '', texfile, ('normalmapTexture %s\nshaderConfig normal true\n' % os.path.basename(nrm)) if nrm else ''))
    print('REGISTERED', name, len(o.data.vertices), sorted(os.listdir(d)), flush=True)

# ================= fitted cap =================
cap = fitted(D + 'toigo_maga_hat/toigo_maga_hat.mhclo'); me = cap.data; uv = me.uv_layers.active.data
vuv = {}
for l in me.loops: vuv[l.vertex_index] = tuple(uv[l.index].uv)
brim = {i: (0 if u < 0.5 else 1) for i, (u, v) in vuv.items() if v > 0.5}           # two visor pieces (top half of the layout)
P = np.array([v.co[:] for v in me.vertices])
bi = np.array(sorted(brim)); front_y = P[bi, 1].min()
print('cap verts', len(P), 'brim', len(bi), 'brim y range', P[bi, 1].min(), P[bi, 1].max(), 'z', P[bi, 2].min(), P[bi, 2].max())
# root line of the visor = where it meets the crown; flatten: each layer becomes a plane through its centre-line profile
l0 = np.array([i for i in bi if brim[i] == 0]); l1 = np.array([i for i in bi if brim[i] == 1])
up, dn = (l0, l1) if P[l0, 2].mean() >= P[l1, 2].mean() else (l1, l0)
c = up[np.abs(P[up, 0]) < 0.012]
k, b0 = np.linalg.lstsq(np.c_[P[c, 1], np.ones(len(c))], P[c, 2], rcond=None)[0]
yb = P[c, 1].max(); zb = k * yb + b0; k *= 0.5                                       # one flat plane for the whole visor, gentle pitch
P[up, 2] = zb + k * (P[up, 1] - yb)
P[dn, 2] = zb + k * (P[dn, 1] - yb) - 0.0035                                        # underside 3.5 mm below, parallel
print('visor slope', round(float(k), 3), len(up), len(dn))
for i, v in enumerate(me.vertices): v.co = Vector(P[i])
me.update()
mat = bpy.data.materials.new('sc_fitted_cap'); me.materials.clear(); me.materials.append(mat)
register(cap, 'sc_fitted_cap', 'sc_fitted_cap_diffuse.png', 52, 'Toigo (visor flattened, plain wool by Scallywag Nights)', 'CC0')

# ================= bushy beard =================
src = fitted(D + 'grinsegold_full_beard/grinsegold_full_beard.mhclo')
P0 = np.array([v.co[:] for v in src.data.vertices]); src.data.calc_normals_split() if hasattr(src.data, 'calc_normals_split') else None
N0 = np.array([v.normal[:] for v in src.data.vertices])
ctr = np.array([0.0, P0[:, 1].mean() + 0.06, P0[:, 2].max() - 0.02])                 # a point inside the head, behind the beard
out = P0 - ctr; out /= np.linalg.norm(out, axis=1, keepdims=True)
N0 = np.where((np.sum(N0 * out, 1) < 0)[:, None], -N0, N0)
dirv = N0 * 0.6 + out * 0.4; dirv /= np.linalg.norm(dirv, axis=1, keepdims=True)
zt, zb = P0[:, 2].max(), P0[:, 2].min(); low = (zt - P0[:, 2]) / max(1e-6, zt - zb)  # 0 at the cheeks, 1 at the chin
shells = []
for li, off in enumerate((0.0, 0.005, 0.010, 0.016, 0.022)):
    o = src.copy(); o.data = src.data.copy(); bpy.context.scene.collection.objects.link(o)
    bush = off * (0.55 + 0.9 * low)                                                    # bushier toward the chin
    P = P0 + dirv * bush[:, None]
    P[:, 2] -= (li / 4) * 0.012 * low ** 2                                           # hangs lower
    P[:, 0] *= 1 + 0.06 * (li / 4) * low                                               # and fans out a little
    for i, v in enumerate(o.data.vertices): v.co = Vector(P[i])
    uvl = o.data.uv_layers.active.data
    for l in uvl: l.uv = (l.uv[0] * 0.5 + (0.5 if li >= 2 else 0.0), l.uv[1])        # outer shells use the wispy half
    shells.append(o)
bpy.data.objects.remove(src, do_unlink=True)
for x in bpy.data.objects: x.select_set(False)
for x in shells: x.select_set(True)
bpy.context.view_layer.objects.active = shells[0]; bpy.ops.object.join(); beard = shells[0]
mat = bpy.data.materials.new('sc_bushy_beard'); beard.data.materials.clear(); beard.data.materials.append(mat)
register(beard, 'sc_bushy_beard', 'sc_bushy_beard_diffuse.png', 50, 'grinsegold (bushy layered version by Scallywag Nights)', 'CC-BY', alpha=True)

# ================= wheat work boots: biker-boot base cut down to a 6-inch work-boot shaft with a padded collar =================
import glob, tempfile
bd = D + 'sc_wheat_boots'; tex_b = bd + '/sc_wheat_boots_diffuse.png'; nrm_b = bd + '/Shoes_Biker_Boots_NRM.png'
tmp = tempfile.mkdtemp(); shutil.copy(tex_b, tmp); shutil.copy(nrm_b, tmp)
boots = fitted(bd + '/sc_wheat_boots.mhclo'); shutil.rmtree(bd)
P = np.array([v.co[:] for v in boots.data.vertices]); floor = P[:, 2].min(); top = floor + 0.165
bm = bmesh.new(); bm.from_mesh(boots.data)
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z > top + 0.012], context='VERTS')
for side in (-1, 1):                                                               # padded collar: flare the top ring
    vs = [v for v in bm.verts if (v.co.x > 0) == (side > 0)]
    if not vs: continue
    cx = sum(v.co.x for v in vs) / len(vs); cy = sum(v.co.y for v in vs if v.co.z > top - 0.03) / max(1, len([v for v in vs if v.co.z > top - 0.03]))
    for v in vs:
        if v.co.z > top - 0.03:
            t = min(1.0, (v.co.z - (top - 0.03)) / 0.04); r = 1 + 0.12 * t
            v.co.x = cx + (v.co.x - cx) * r; v.co.y = cy + (v.co.y - cy) * r
            if v.co.z > top: v.co.z = top + (v.co.z - top) * 0.3
bm.to_mesh(boots.data); bm.free()
mat = bpy.data.materials.new('sc_wheat_boots'); boots.data.materials.clear(); boots.data.materials.append(mat)
register(boots, 'sc_wheat_boots', tmp + '/sc_wheat_boots_diffuse.png', 57, 'Mindfront (6-inch wheat work-boot edit: Scallywag Nights)', 'CC-BY', nrm=tmp + '/Shoes_Biker_Boots_NRM.png')
print('DONE')
