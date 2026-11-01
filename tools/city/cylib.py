"""Shared Blender helpers for the cyberpunk city kit.

Geometry is written in GAME coordinates (three.js: X right, Y up, Z toward the viewer) into
per-material accumulators, then turned into one Blender object per material (few draw calls).
Game (x, y, z) -> Blender (x, -z, y); the glTF exporter maps it straight back.
"""
import bpy, bmesh, math, random
import numpy as np
from mathutils import Vector, Matrix


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def g2b(p):
    return (p[0], -p[2], p[1])


class Acc:
    """Vertex/face accumulator for one material."""
    def __init__(self, name):
        self.name = name; self.v = []; self.f = []; self.uv = []; self.col = []; self.has_col = False

    def face(self, pts, uvs=None, cols=None):
        i0 = len(self.v)
        self.v.extend(pts)
        self.uv.extend(uvs if uvs else [(0, 0)] * len(pts))
        if cols: self.has_col = True
        self.col.extend(cols if cols else [(1, 1, 1, 1)] * len(pts))
        self.f.append(tuple(range(i0, i0 + len(pts))))


ACCS = {}


def acc(name):
    if name not in ACCS: ACCS[name] = Acc(name)
    return ACCS[name]


# ---------------- primitives (game coords) ----------------
def quad(m, a, b, c, d, uvs=None, cols=None):
    acc(m).face([a, b, c, d], uvs, cols)


def box(m, x0, x1, y0, y1, z0, z1, uvscale=None, sides=True, top=True, bottom=False, cols=None, side_mat=None):
    """Axis-aligned box. uvscale: metres per texture tile (world-scale UVs on the sides)."""
    s = uvscale
    def uvw(a, b, ya, yb):
        if not s: return [(0, 0), (1, 0), (1, 1), (0, 1)]
        return [(a / s, ya / s), (b / s, ya / s), (b / s, yb / s), (a / s, yb / s)]
    sm = side_mat or m
    if sides:
        # +Z face (front): x0->x1
        quad(sm, (x0, y0, z1), (x1, y0, z1), (x1, y1, z1), (x0, y1, z1), uvw(x0, x1, y0, y1), cols)
        quad(sm, (x1, y0, z0), (x0, y0, z0), (x0, y1, z0), (x1, y1, z0), uvw(-x1, -x0, y0, y1), cols)
        quad(sm, (x1, y0, z1), (x1, y0, z0), (x1, y1, z0), (x1, y1, z1), uvw(-z1, -z0, y0, y1), cols)
        quad(sm, (x0, y0, z0), (x0, y0, z1), (x0, y1, z1), (x0, y1, z0), uvw(z0, z1, y0, y1), cols)
    if top:
        tu = [(x0 / 8, -z1 / 8), (x1 / 8, -z1 / 8), (x1 / 8, -z0 / 8), (x0 / 8, -z0 / 8)] if s else None
        quad(m, (x0, y1, z1), (x1, y1, z1), (x1, y1, z0), (x0, y1, z0), tu, cols)
    if bottom:
        quad(m, (x0, y0, z0), (x1, y0, z0), (x1, y0, z1), (x0, y0, z1), None, cols)


def cbox(m, cx, cy, cz, w, h, d, **kw):
    box(m, cx - w / 2, cx + w / 2, cy - h / 2, cy + h / 2, cz - d / 2, cz + d / 2, **kw)


def obox(m, center, size, yaw=0.0, cols=None):
    """Oriented box rotated about Y by yaw (radians, game coords)."""
    cx, cy, cz = center; w, h, d = size
    c, s = math.cos(yaw), math.sin(yaw)
    def P(x, y, z): return (cx + x * c + z * s, cy + y, cz - x * s + z * c)
    X, Y, Z = w / 2, h / 2, d / 2
    v = {k: P(*k) for k in [(sx * X, sy * Y, sz * Z) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]}
    g = lambda sx, sy, sz: v[(sx * X, sy * Y, sz * Z)]
    quad(m, g(-1, -1, 1), g(1, -1, 1), g(1, 1, 1), g(-1, 1, 1), None, cols)
    quad(m, g(1, -1, -1), g(-1, -1, -1), g(-1, 1, -1), g(1, 1, -1), None, cols)
    quad(m, g(1, -1, 1), g(1, -1, -1), g(1, 1, -1), g(1, 1, 1), None, cols)
    quad(m, g(-1, -1, -1), g(-1, -1, 1), g(-1, 1, 1), g(-1, 1, -1), None, cols)
    quad(m, g(-1, 1, 1), g(1, 1, 1), g(1, 1, -1), g(-1, 1, -1), None, cols)
    quad(m, g(-1, -1, -1), g(1, -1, -1), g(1, -1, 1), g(-1, -1, 1), None, cols)


def cyl(m, cx, y0, cz, r, h, seg=10, top=True, r2=None, cols=None, axis='y'):
    r2 = r if r2 is None else r2
    ring = [(math.cos(a), math.sin(a)) for a in [i / seg * math.tau for i in range(seg)]]
    for i in range(seg):
        (c0, s0), (c1, s1) = ring[i], ring[(i + 1) % seg]
        if axis == 'y':
            a = (cx + c0 * r, y0, cz + s0 * r); b = (cx + c1 * r, y0, cz + s1 * r)
            c = (cx + c1 * r2, y0 + h, cz + s1 * r2); d = (cx + c0 * r2, y0 + h, cz + s0 * r2)
            quad(m, b, a, d, c, [((i + 1) / seg, 0), (i / seg, 0), (i / seg, 1), ((i + 1) / seg, 1)], cols)
        elif axis == 'z':                                         # centre (cx, y0), from z=cz to cz+h... centred on cz
            z0, z1 = cz - h / 2, cz + h / 2
            a = (cx + c0 * r, y0 + s0 * r, z0); b = (cx + c1 * r, y0 + s1 * r, z0)
            c = (cx + c1 * r2, y0 + s1 * r2, z1); d = (cx + c0 * r2, y0 + s0 * r2, z1)
            quad(m, a, b, c, d, None, cols)
    if axis == 'z': return
    if top:
        acc(m).face([(cx + c * r2, y0 + h, cz + s * r2) for c, s in ring][::-1], None, [cols[0]] * seg if cols else None)


def tube(m, pts, r=0.04, seg=5, cols=None):
    """Polyline tube (cables, pipes)."""
    pts = [Vector(p) for p in pts]
    rings = []
    for i, p in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
        up = Vector((0, 1, 0)) if abs(t.y) < 0.9 else Vector((1, 0, 0))
        a = t.cross(up).normalized(); b = t.cross(a).normalized()
        rings.append([p + (a * math.cos(k / seg * math.tau) + b * math.sin(k / seg * math.tau)) * r for k in range(seg)])
    for i in range(len(rings) - 1):
        for k in range(seg):
            k2 = (k + 1) % seg
            quad(m, tuple(rings[i][k]), tuple(rings[i][k2]), tuple(rings[i + 1][k2]), tuple(rings[i + 1][k]), None, cols)


def catenary(p0, p1, sag, n=14):
    out = []
    for i in range(n + 1):
        t = i / n
        x = p0[0] + (p1[0] - p0[0]) * t; z = p0[2] + (p1[2] - p0[2]) * t
        y = p0[1] + (p1[1] - p0[1]) * t - sag * 4 * t * (1 - t)
        out.append((x, y, z))
    return out


# ---------------- text (Blender font -> mesh) ----------------
_text_cache = {}


def text_mesh(s, size=1.0, extrude=0.03, align='CENTER'):
    """Returns list of (tris as game-local verts in a plane facing +Z, centred) for string s."""
    key = (s, size, extrude, align)
    if key in _text_cache: return _text_cache[key]
    cu = bpy.data.curves.new('t', 'FONT'); cu.body = s; cu.size = size; cu.extrude = extrude
    cu.align_x = align; cu.align_y = 'CENTER'; cu.resolution_u = 2; cu.offset_y = 0
    ob = bpy.data.objects.new('t', cu); bpy.context.scene.collection.objects.link(ob)
    dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).to_mesh()
    me.calc_loop_triangles()
    tris = []
    for t in me.loop_triangles:
        tris.append([tuple(me.vertices[i].co) for i in t.vertices])
    xs = [v[0] for tr in tris for v in tr] or [0]; ys = [v[1] for tr in tris for v in tr] or [0]
    bounds = (min(xs), max(xs), min(ys), max(ys))
    ob.evaluated_get(dg).to_mesh_clear(); bpy.data.objects.remove(ob); bpy.data.curves.remove(cu)
    _text_cache[key] = (tris, bounds)
    return _text_cache[key]


def place_text(m, s, origin, yaw, size, extrude=0.04, vertical=False, cols=None, maxw=None):
    """Text standing upright on a wall: origin = centre (game coords), facing direction yaw (0 = +Z)."""
    if vertical:
        chars = [ch for ch in s if ch != ' ']
        n = len(chars); step = size * 1.05
        for i, ch in enumerate(chars):
            place_text(m, ch, (origin[0], origin[1] + (n - 1) / 2 * step - i * step, origin[2]), yaw, size, extrude, False, cols)
        return
    tris, (x0, x1, y0, y1) = text_mesh(s, size, extrude)
    sc = 1.0
    if maxw and (x1 - x0) > maxw: sc = maxw / (x1 - x0)
    cxm = (x0 + x1) / 2; cym = (y0 + y1) / 2
    c, sn = math.cos(yaw), math.sin(yaw)
    A = acc(m)
    for tr in tris:
        pts = []
        for (bx, by, bz) in tr:
            lx, ly, lz = (bx - cxm) * sc, (by - cym) * sc, bz * sc       # blender text: x right, y up, z out
            pts.append((origin[0] + lx * c + lz * sn, origin[1] + ly, origin[2] - lx * sn + lz * c))
        A.face(pts, None, [cols] * 3 if cols else None)
    return (x1 - x0) * sc


# ---------------- materials ----------------
def image_from_array(name, arr, srgb=True):
    h, w = arr.shape[:2]
    img = bpy.data.images.new(name, w, h, alpha=arr.shape[2] == 4)
    px = np.ones((h, w, 4), np.float32)
    px[..., :arr.shape[2]] = arr
    img.pixels.foreach_set(px[::-1].ravel())                       # blender rows go bottom-up
    import os; os.makedirs('/tmp/cytex', exist_ok=True); path = '/tmp/cytex/%s.png' % name
    img.filepath_raw = path; img.file_format = 'PNG'; img.save()
    bpy.data.images.remove(img)
    img = bpy.data.images.load(path); img.name = name
    img.colorspace_settings.name = 'sRGB' if srgb else 'Non-Color'
    return img


def material(name, color=(0.5, 0.5, 0.5), metal=0.0, rough=0.6, emit=None, emit_strength=1.0, tex=None, emit_tex=None, rough_tex=None, normal=None, alpha=None):
    mat = bpy.data.materials.new(name); mat.use_nodes = True
    nt = mat.node_tree; bs = nt.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value = (*color, 1)
    bs.inputs['Metallic'].default_value = metal; bs.inputs['Roughness'].default_value = rough
    if tex is not None:
        n = nt.nodes.new('ShaderNodeTexImage'); n.image = tex; nt.links.new(n.outputs['Color'], bs.inputs['Base Color'])
    if rough_tex is not None:
        n = nt.nodes.new('ShaderNodeTexImage'); n.image = rough_tex
        sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(n.outputs['Color'], sep.inputs['Color'])
        nt.links.new(sep.outputs['Green'], bs.inputs['Roughness'])
        if metal > 0: nt.links.new(sep.outputs['Blue'], bs.inputs['Metallic'])
    if emit is not None or emit_tex is not None:
        bs.inputs['Emission Strength'].default_value = emit_strength
        if emit_tex is not None:
            n = nt.nodes.new('ShaderNodeTexImage'); n.image = emit_tex; nt.links.new(n.outputs['Color'], bs.inputs['Emission Color'])
        else:
            bs.inputs['Emission Color'].default_value = (*emit, 1)
    if alpha is not None:
        bs.inputs['Alpha'].default_value = alpha; mat.blend_method = 'BLEND'
    return mat


MATS = {}


def build_objects(collection_name='city'):
    """One object per material accumulator."""
    objs = []
    for name, A in ACCS.items():
        if not A.f: continue
        me = bpy.data.meshes.new(name)
        me.from_pydata([g2b(p) for p in A.v], [], A.f)
        uvl = me.uv_layers.new(name='UVMap')
        for poly in me.polygons:
            for li in poly.loop_indices:
                uvl.data[li].uv = A.uv[me.loops[li].vertex_index]
        if A.has_col:
            ca = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
            for i, c in enumerate(A.col): ca.data[i].color = c
        me.validate(); me.update()
        ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob)
        if name in MATS: me.materials.append(MATS[name])
        # shading: flat for boxes, merge doubles keeps file small
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005); bm.to_mesh(me); bm.free()
        for p in me.polygons: p.use_smooth = False
        objs.append(ob)
    ACCS.clear()
    return objs


def export(path, draco=False):
    bpy.ops.export_scene.gltf(filepath=path, export_format='GLB', export_image_format='JPEG', export_image_quality=82,
                              export_vertex_color='ACTIVE', export_yup=True, export_apply=True, export_materials='EXPORT',
                              export_draco_mesh_compression_enable=draco, export_draco_mesh_compression_level=6,
                              export_animations=False, export_lights=False, export_cameras=False)
