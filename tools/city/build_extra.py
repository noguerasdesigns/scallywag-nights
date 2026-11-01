"""Extra Blender kit: the Scallywag helicopter (HELI_*), the police mech warrior (MECH_* parts, origin at each joint)
and the detention centre (JAIL, game coords on the south edge). Writes extra.glb and extra.json."""
import sys, math, json
sys.path.insert(0, '/home/claude/cyber')
import bpy
from cylib import reset, material, export, box, cbox, quad, cyl, place_text, build_objects, acc, MATS, ACCS
reset()
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
def hx(h): return lin(((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255))
OUT = '/home/claude/cyber/out'
M = lambda n, h, **k: MATS.__setitem__(n, material(n, color=hx(h), **k))
M('HX_PAINT', 0x111216, metal=0.6, rough=0.25); M('HX_GOLD', 0xc9a03a, metal=1.0, rough=0.25); M('HX_GLASS', 0x0b1420, metal=0.9, rough=0.05)
M('HX_DARK', 0x1b1d22, metal=0.5, rough=0.5); M('HX_SEAT', 0x3a2418, rough=0.7)
M('MX_ARMOR', 0x2a3242, metal=0.75, rough=0.35); M('MX_PLATE', 0xc9ced6, metal=0.6, rough=0.3); M('MX_JOINT', 0x15171c, metal=0.8, rough=0.4)
M('MX_STRIPE', 0x0f2a8a, metal=0.4, rough=0.35); M('MX_GUN', 0x0c0d10, metal=0.8, rough=0.3)
M('JX_CONC', 0x5a5e66, rough=0.85); M('JX_STEEL', 0x8a9099, metal=1.0, rough=0.3); M('JX_FLOOR', 0x2e3138, rough=0.7); M('JX_WIRE', 0x9aa0a8, metal=1.0, rough=0.4)
M('JX_BUNK', 0x4a5160, metal=0.5, rough=0.5); M('JX_MAT', 0xc96a20, rough=0.8)
for n, h in (('NEON_fcee0a', 0xfcee0a), ('NEON_00f0ff', 0x00f0ff), ('NEON_ff3355', 0xff3355), ('NEON_3a7bff', 0x3a7bff), ('NEON_dff6ff', 0xdff6ff)):
    MATS[n] = material(n, color=hx(h), emit=hx(h))
def part(name):
    """Turn whatever is in the accumulators into one object called name (multi-material)."""
    objs = build_objects(name)
    if not objs: return None
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = name; o.data.name = name; return o
def tri_strip(m, pts_a, pts_b):
    for k in range(len(pts_a) - 1): quad(m, pts_a[k], pts_a[k + 1], pts_b[k + 1], pts_b[k])
# ================= helicopter (nose toward +Z, skids at y=0, ~14 m long) =================
secs = [(-5.8, 0.35, 1.7, 2.3), (-3.6, 0.5, 1.5, 2.6), (-1.6, 1.35, 0.55, 3.0), (0.4, 1.6, 0.45, 3.1), (2.4, 1.5, 0.5, 2.9), (3.6, 1.1, 0.75, 2.4), (4.4, 0.45, 1.2, 1.9)]
rings = []
for z, hw, y0, y1 in secs:
    prof = [(-hw, y0 + 0.2), (-hw * 0.8, y0), (hw * 0.8, y0), (hw, y0 + 0.2), (hw, (y0 + y1) / 2), (hw * 0.75, y1), (-hw * 0.75, y1), (-hw, (y0 + y1) / 2)]
    rings.append([(x, y, z) for x, y in prof])
for a, b in zip(rings, rings[1:]):
    for k in range(8):
        k2 = (k + 1) % 8; m = 'HX_PAINT'
        if a[0][2] > -1.8 and k in (3, 7) and a[0][2] < 3.0: continue            # open cabin doors both sides
        if a[0][2] >= 2.4 and k in (4, 5, 6, 3, 7): m = 'HX_GLASS'
        quad(m, a[k], a[k2], b[k2], b[k])
quad('HX_GLASS', *[rings[-1][k] for k in (3, 4, 5, 6)]); quad('HX_PAINT', *[rings[-1][k] for k in (7, 0, 1, 2)])
quad('HX_PAINT', *[rings[0][k] for k in (0, 1, 2, 3)][::-1]); quad('HX_PAINT', *[rings[0][k] for k in (3, 4, 5, 6)][::-1]); quad('HX_PAINT', *[rings[0][k] for k in (6, 7, 0, 3)][::-1])
box('HX_DARK', -1.25, 1.25, 0.55, 0.62, -1.8, 3.0, sides=False)                 # cabin floor
for z in (-1.3, 0.2, 1.7): cbox('HX_SEAT', -0.9, 0.85, z, 0.6, 0.5, 0.6); cbox('HX_SEAT', 0.9, 0.85, z, 0.6, 0.5, 0.6)
cbox('HX_GOLD', 0, 1.9, 0.4, 3.25, 0.08, 4.0)                                    # gold stripe
for s in (-1, 1):
    box('HX_DARK', s * 1.35 - 0.06, s * 1.35 + 0.06, 0.02, 0.12, -2.6, 3.4); cbox('HX_DARK', s * 1.35, 0.35, -1.5, 0.08, 0.6, 0.08); cbox('HX_DARK', s * 1.35, 0.35, 2.0, 0.08, 0.6, 0.08)
# tail boom + fin
cyl('HX_PAINT', 0, 2.0, -5.6, 0.32, 6.5, seg=10, r2=0.18, axis='z') if False else None
tb = [(0.32, 1.9, -5.8), (0.18, 2.2, -11.2)]
for k in range(10):
    a0, a1 = k / 10 * math.tau, (k + 1) / 10 * math.tau
    p = lambda r, y, z, a: (math.cos(a) * r, y + math.sin(a) * r, z)
    quad('HX_PAINT', p(*tb[0], a0), p(*tb[0], a1), p(*tb[1], a1), p(*tb[1], a0))
quad('HX_PAINT', (0.05, 2.1, -10.4), (0.05, 2.1, -11.6), (0.05, 3.9, -12.3), (0.05, 3.7, -11.4)); quad('HX_PAINT', (-0.05, 2.1, -11.6), (-0.05, 2.1, -10.4), (-0.05, 3.7, -11.4), (-0.05, 3.9, -12.3))
cbox('HX_PAINT', 0, 2.2, -10.6, 2.6, 0.08, 0.6)
place_text('HX_GOLD', 'SCALLYWAG', (1.62, 1.8, -0.4), math.pi / 2, 0.5, extrude=0.02); place_text('HX_GOLD', 'SCALLYWAG', (-1.62, 1.8, -0.4), -math.pi / 2, 0.5, extrude=0.02)
cbox('NEON_ff3355', 0, 3.95, -12.3, 0.12, 0.12, 0.12); cbox('NEON_dff6ff', 0, 0.6, 4.3, 0.35, 0.1, 0.1)
cyl('HX_DARK', 0, 3.0, 0.4, 0.35, 0.6, seg=10)
part('HELI_body')
for k in range(4):                                            # main rotor (spins about Y), origin at hub
    a = k / 4 * math.tau; c, s = math.cos(a), math.sin(a)
    quad('HX_DARK', (c * 0.3 - s * 0.22, 0, s * 0.3 + c * 0.22), (c * 7.2 - s * 0.22, 0, s * 7.2 + c * 0.22), (c * 7.2 + s * 0.22, 0, s * 7.2 - c * 0.22), (c * 0.3 + s * 0.22, 0, s * 0.3 - c * 0.22))
    quad('HX_DARK', (c * 0.3 + s * 0.22, -0.01, s * 0.3 - c * 0.22), (c * 7.2 + s * 0.22, -0.01, s * 7.2 - c * 0.22), (c * 7.2 - s * 0.22, -0.01, s * 7.2 + c * 0.22), (c * 0.3 - s * 0.22, -0.01, s * 0.3 + c * 0.22))
cyl('HX_GOLD', 0, -0.1, 0, 0.35, 0.3, seg=10)
part('HELI_rotor')
for k in range(2):                                            # tail rotor (spins about X)
    a = k * math.pi + 0.3; c, s = math.cos(a), math.sin(a)
    quad('HX_DARK', (0, c * 0.1 - s * 0.1, s * 0.1 + c * 0.1), (0, c * 1.3 - s * 0.1, s * 1.3 + c * 0.1), (0, c * 1.3 + s * 0.1, s * 1.3 - c * 0.1), (0, c * 0.1 + s * 0.1, s * 0.1 - c * 0.1))
    quad('HX_DARK', (0, c * 0.1 + s * 0.1, s * 0.1 - c * 0.1), (0, c * 1.3 + s * 0.1, s * 1.3 - c * 0.1), (0, c * 1.3 - s * 0.1, s * 1.3 + c * 0.1), (0, c * 0.1 - s * 0.1, s * 0.1 + c * 0.1))
part('HELI_tail')
exec(open('/home/claude/cyber/_mech.py').read())
# ================= detention centre on the south edge (game coords) =================
JZ0, JZ1, JX0, JX1 = -140.5, -162.0, -24.0, 24.0
box('JX_CONC', JX0, JX1, 0, 9, JZ1, JZ0 - 0.0, sides=False, top=True)
# side + back walls
box('JX_CONC', JX0, JX0 + 0.8, 0, 9, JZ1, JZ0); box('JX_CONC', JX1 - 0.8, JX1, 0, 9, JZ1, JZ0); box('JX_CONC', JX0, JX1, 0, 9, JZ1, JZ1 + 0.8)
box('JX_FLOOR', JX0, JX1, 0.02, 0.05, JZ1, JZ0, sides=False)
# upper front wall with the sign, cells open to the street behind bars on the ground floor
box('JX_CONC', JX0, JX1, 4.2, 9, JZ0 - 0.8, JZ0)
place_text('NEON_3a7bff', 'NEON DISTRICT PD', (0, 7.4, JZ0 + 0.06), 0, 1.3, extrude=0.06)
place_text('NEON_dff6ff', 'DETENTION CENTER', (0, 5.6, JZ0 + 0.06), 0, 0.9, extrude=0.05)
CELLS = []
ncell = 8; cw = (JX1 - JX0 - 1.6) / ncell
for i in range(ncell):
    x0 = JX0 + 0.8 + i * cw; x1 = x0 + cw
    box('JX_CONC', x1 - 0.2, x1, 0, 4.2, JZ0 - 4.5, JZ0)                                     # cell dividers
    box('JX_CONC', x0, x1, 0, 4.2, JZ0 - 4.7, JZ0 - 4.5)                                    # cell back wall
    for b in range(int(cw / 0.22)):                                                         # bars
        bx = x0 + 0.15 + b * 0.22
        if bx < x1 - 0.25: cyl('JX_STEEL', bx, 0, JZ0 + 0.05, 0.035, 4.2, seg=6)
    box('JX_STEEL', x0, x1, 3.9, 4.2, JZ0 - 0.05, JZ0 + 0.15); box('JX_STEEL', x0, x1, 0.0, 0.2, JZ0 - 0.05, JZ0 + 0.15)
    cbox('JX_BUNK', (x0 + x1) / 2, 0.55, JZ0 - 3.9, cw - 0.6, 0.12, 1.0); cbox('JX_MAT', (x0 + x1) / 2, 0.66, JZ0 - 3.9, cw - 0.7, 0.1, 0.9)
    cbox('NEON_dff6ff', (x0 + x1) / 2, 4.1, JZ0 - 2.4, cw * 0.5, 0.04, 0.2)
    place_text('NEON_fcee0a', 'C%d' % (i + 1), ((x0 + x1) / 2, 4.45, JZ0 + 0.06), 0, 0.3, extrude=0.02)
    CELLS.append([round((x0 + x1) / 2, 2), round(JZ0 - 2.2, 2)])
# razor wire on the roof edge, floodlights
for k in range(48):
    x = JX0 + k; cyl('JX_WIRE', x, 9, JZ0 - 0.5, 0.35, 0.05, seg=8)
for x in (JX0 + 2, 0, JX1 - 2): cbox('NEON_dff6ff', x, 8.8, JZ0 + 0.3, 1.2, 0.2, 0.3)
part('JAIL')
# ================= police warship (~90 m long, hovers; origin at its centre, nose +Z) =================
M('WX_HULL', 0x1c2230, metal=0.8, rough=0.35); M('WX_PLATE', 0x3a4252, metal=0.7, rough=0.4); M('WX_DARK', 0x0b0d12, metal=0.6, rough=0.5)
L_, W_ = 90.0, 22.0
secs_w = [(-45, 6, 3), (-38, 10, 5), (-20, 11, 6), (10, 10.5, 5.5), (30, 8, 4), (45, 2.5, 1.5)]
rw = []
for z, hw, hh in secs_w:
    rw.append([(-hw, -hh * 0.6, z), (-hw * 0.7, -hh, z), (hw * 0.7, -hh, z), (hw, -hh * 0.6, z), (hw * 0.8, hh * 0.5, z), (hw * 0.3, hh, z), (-hw * 0.3, hh, z), (-hw * 0.8, hh * 0.5, z)])
for a_, b_ in zip(rw, rw[1:]):
    for k in range(8): quad('WX_HULL' if k not in (5, 6) else 'WX_PLATE', a_[k], a_[(k + 1) % 8], b_[(k + 1) % 8], b_[k])
acc('WX_HULL').face(rw[0][::-1]); acc('WX_HULL').face(rw[-1])
cbox('WX_PLATE', 0, 7.5, -15, 8, 5, 14); cbox('WX_DARK', 0, 9.2, -10, 6, 1.2, 4); cbox('NEON_3a7bff', 0, 8.6, -8.0, 5, 0.4, 0.1)   # bridge tower
for sx in (-1, 1):
    cbox('WX_PLATE', sx * 13, -1, -25, 6, 3, 22); cyl('WX_DARK', sx * 13, -3, -36, 3.2, 0.1, seg=16)                     # engine pods
    for z in (-28, -20, -12): cyl('NEON_3a7bff', sx * 13, -2.6, z, 2.0, 0.08, seg=14)                                   # downward thruster glows
    for z in range(-40, 40, 6): cbox('NEON_ff3355' if sx < 0 else 'NEON_3a7bff', sx * 10.6, 0.0, z, 0.15, 0.4, 1.6)    # running lights
for z in (-6, 6, 18): cyl('NEON_3a7bff', 0, -5.6, z, 2.4, 0.08, seg=14)
cbox('WX_DARK', 0, -5.2, 0, 8, 0.5, 10); cbox('NEON_dff6ff', 0, -5.5, 0, 6.5, 0.1, 8.5)                                    # drop bay
place_text('NEON_dff6ff', 'CYBER POLICE', (10.4, 1.5, 0), math.pi / 2, 3.0, extrude=0.2); place_text('NEON_dff6ff', 'CYBER POLICE', (-10.4, 1.5, 0), -math.pi / 2, 3.0, extrude=0.2)
for sx in (-1, 1): cyl('WX_DARK', sx * 4, 5.5, 20, 0.8, 6, seg=8, axis='z'); cyl('WX_DARK', sx * 4, 5.5, 26, 0.35, 6, seg=8, axis='z')   # gun barrels
part('WARSHIP')
# ================= CCTV camera on a short arm (mounted at the top of a pole/wall, origin at the mount, looking +Z) =================
M('CX_BODY', 0xd8dbe0, metal=0.3, rough=0.4); M('CX_DARK', 0x15171c, metal=0.6, rough=0.4)
cyl('CX_DARK', 0, -4.2, 0, 0.07, 4.2, seg=8)                                                   # pole
cbox('CX_DARK', 0, 0, 0.35, 0.08, 0.08, 0.7)                                                   # arm
cbox('CX_BODY', 0, -0.12, 0.85, 0.22, 0.2, 0.5); cbox('CX_BODY', 0, -0.0, 0.87, 0.28, 0.04, 0.6)  # housing + sun hood
cyl('CX_DARK', 0, -0.12, 1.12, 0.07, 0.06, seg=10, axis='z'); cyl('HX_GLASS', 0, -0.12, 1.15, 0.05, 0.01, seg=10, axis='z')
part('CCTV')
cbox('NEON_ff3355', 0.08, -0.04, 1.08, 0.035, 0.035, 0.035); part('CCTV_led')
bpy.ops.object.select_all(action='DESELECT')
export(OUT + '/extra.glb')
json.dump({'cells': CELLS, 'jail': [JX0, JX1, JZ1, JZ0], 'mech': {'hip': 4.6, 'thigh': 2.2, 'shin': 2.2, 'ankle': 0.5, 'shoulderY': 2.4, 'shoulderX': 2.1, 'hipX': 0.85}},
          open(OUT + '/extra.json', 'w'))
print('extra ok', [o.name for o in bpy.data.objects])
