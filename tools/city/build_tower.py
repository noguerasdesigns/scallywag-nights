"""Scallywag Towers: a curved sail-shaped glass tower (after Miami's Aston Martin Residences) on the east waterfront,
with Scallywag Tattoos in the podium, the Skydeck on top (infinity pool, giant bar, loungers, palms, glass rail),
a cantilevered helipad, a west crown fin, and the bay with a quay, pier and Proph's mega yacht LEVIATHAN.
Game coords. Writes tower.glb and tower.json (solids, spots, doors)."""
import sys, math, json, random
sys.path.insert(0, '/home/claude/cyber')
import numpy as np
from cylib import reset, material, export, box, cbox, quad, cyl, place_text, build_objects, image_from_array, acc, MATS
reset(); R = random.Random(7)
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)
def hx(h): return lin(((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255))
OUT = '/home/claude/cyber/out'
CX, CZ, DECK, TOP = 156.0, 0.0, 110.0, 128.0
# ---------- textures ----------
def win_tex():
    a = np.zeros((512, 512, 3), np.float32); e = np.zeros((512, 512, 3), np.float32)
    a[:] = (0.02, 0.035, 0.06)
    for r in range(8):
        for c in range(8):
            y0, x0 = r * 64, c * 64
            a[y0 + 4:y0 + 60, x0 + 3:x0 + 61] = (0.03, 0.06, 0.1)
            if R.random() < 0.42:
                col = np.array(R.choice([(1.0, 0.78, 0.5), (0.95, 0.85, 0.7), (0.6, 0.85, 1.0), (1.0, 0.5, 0.8)])) * R.uniform(0.35, 0.8)
                e[y0 + 8:y0 + 58, x0 + 6:x0 + 58] = col
    return image_from_array('tw_glass_c', a), image_from_array('tw_glass_e', e)
def teak():
    a = np.zeros((256, 256, 3), np.float32)
    for i in range(16):
        v = R.uniform(0.32, 0.42); a[i * 16:(i + 1) * 16] = (v, v * 0.62, v * 0.36); a[i * 16] = (0.08, 0.05, 0.03)
    a += np.random.default_rng(1).normal(0, 0.015, a.shape); return image_from_array('tw_teak', np.clip(a, 0, 1))
def water():
    yy, xx = np.mgrid[0:256, 0:256] / 256.0; c = np.zeros((256, 256, 3), np.float32)
    w = 0.5 + 0.25 * np.sin(xx * 31 + np.sin(yy * 17) * 2) + 0.25 * np.sin(yy * 27 + np.cos(xx * 13) * 2)
    c[..., 0] = 0.05 + 0.25 * w ** 3; c[..., 1] = 0.45 + 0.4 * w ** 3; c[..., 2] = 0.6 + 0.35 * w ** 2
    return image_from_array('tw_pool', np.clip(c, 0, 1))
def tiles():
    a = np.ones((128, 128, 3), np.float32) * (0.75, 0.88, 0.92); a[::16] = (0.5, 0.65, 0.7); a[:, ::16] = (0.5, 0.65, 0.7); return image_from_array('tw_tiles', a)
gc, ge = win_tex()
MATS['TW_GLASS'] = material('TW_GLASS', color=(1, 1, 1), metal=0.8, rough=0.12, tex=gc, emit=(1, 1, 1), emit_tex=ge)
MATS['TW_BAND'] = material('TW_BAND', color=hx(0xe9ecef), rough=0.35)
MATS['TW_STONE'] = material('TW_STONE', color=hx(0x24262c), rough=0.55, metal=0.2)
MATS['TW_DECK'] = material('TW_DECK', color=(1, 1, 1), rough=0.6, tex=teak())
MATS['POOL_WATER'] = material('POOL_WATER', color=(1, 1, 1), rough=0.05, tex=water(), emit=(1, 1, 1), emit_tex=water())
MATS['TW_TILE'] = material('TW_TILE', color=(1, 1, 1), rough=0.3, tex=tiles())
MATS['TW_MARBLE'] = material('TW_MARBLE', color=hx(0xf2f0ea), rough=0.18, metal=0.05)
MATS['TW_STEEL'] = material('TW_STEEL', color=hx(0x8a9099), metal=1.0, rough=0.25)
MATS['TW_RAIL'] = material('TW_RAIL', color=hx(0x9fd8ff), metal=0.3, rough=0.05, alpha=0.25)
MATS['TW_CUSHION'] = material('TW_CUSHION', color=hx(0xf4f1ea), rough=0.8)
MATS['TW_UMB'] = material('TW_UMB', color=hx(0x0f1d2e), rough=0.7)
MATS['TW_PALM'] = material('TW_PALM', color=hx(0x5a4630), rough=0.9)
MATS['TW_LEAF'] = material('TW_LEAF', color=hx(0x1f6b34), rough=0.7)
MATS['TW_PAD'] = material('TW_PAD', color=hx(0x1a1c22), rough=0.6)
MATS['TW_HULL'] = material('TW_HULL', color=hx(0xf6f7f8), rough=0.22, metal=0.1)
MATS['TW_YGLASS'] = material('TW_YGLASS', color=hx(0x0b1622), metal=0.9, rough=0.05)
MATS['TW_QUAY'] = material('TW_QUAY', color=hx(0x3a3d45), rough=0.8)
MATS['BAY_WATER'] = material('BAY_WATER', color=hx(0x0a1a2c), metal=0.6, rough=0.08)
MATS['TW_INK'] = material('TW_INK', color=hx(0x101014), rough=0.5)
MATS['TW_WOOD'] = material('TW_WOOD', color=hx(0x4a3020), rough=0.6)
for n, h in (('NEON_fcee0a', 0xfcee0a), ('NEON_00f0ff', 0x00f0ff), ('NEON_ff2bd6', 0xff2bd6), ('NEON_ffffff', 0xffffff), ('NEON_ff3355', 0xff3355), ('NEON_ffb347', 0xffb347)):
    MATS[n] = material(n, color=hx(h), emit=hx(h))
SOL = []                                                   # game solids: x0,x1,z0,z1,h,(y0)
def solid(x0, x1, z0, z1, h, y0=None):
    d = {'x0': round(x0, 2), 'x1': round(x1, 2), 'z0': round(z0, 2), 'z1': round(z1, 2), 'h': round(h, 2)}
    if y0 is not None: d['y0'] = y0
    SOL.append(d)
# ---------- the sail tower ----------
N = 56
def section(y):
    """Plan radii (rx, rz) and centre offset at height y: a leaf/sail that swells at mid height and leans east."""
    t = (y - 9) / (DECK - 9)
    rx = 11.0 * (1 + 0.08 * math.sin(t * math.pi)); rz = 15.0 * (1 + 0.06 * math.sin(t * math.pi * 0.9))
    off = 1.2 * math.sin(t * math.pi * 0.8)
    return rx, rz, off
def ring(y, grow=0.0):
    rx, rz, off = section(y); pts = []
    for k in range(N):
        a = k / N * math.tau
        sail = 1 + 0.12 * max(0, math.cos(a)) ** 3            # the east face bellies out like a sail
        pts.append((CX + off + math.cos(a) * (rx * sail + grow), y, CZ + math.sin(a) * (rz + grow)))
    return pts
FL = 3.6; ys = [9 + i * FL for i in range(int((DECK - 9) / FL) + 1)]; ys[-1] = DECK
circ = 2 * math.pi * 13
for y0, y1 in zip(ys, ys[1:]):
    a, b = ring(y0 + 0.35), ring(y1)
    for k in range(N):
        k2 = (k + 1) % N; u0, u1 = k / N * circ / 3.2, (k + 1) / N * circ / 3.2
        quad('TW_GLASS', a[k], a[k2], b[k2], b[k], [(u0, 0), (u1, 0), (u1, 1), (u0, 1)])
    # white balcony band: slab edge sticking out, wrapping the floor
    o, i_, o2 = ring(y0, 1.1), ring(y0, -0.2), ring(y0 + 0.35, 1.1)
    for k in range(N):
        k2 = (k + 1) % N
        quad('TW_BAND', o[k], o[k2], o2[k2], o2[k])
        top_o = [(p[0], y0 + 0.35, p[2]) for p in (o[k], o[k2])]; top_i = [(p[0], y0 + 0.35, p[2]) for p in (i_[k2], i_[k])]
        quad('TW_BAND', top_o[0], top_i[1], top_i[0], top_o[1])
        bot = [(p[0], y0, p[2]) for p in (o[k2], o[k], i_[k], i_[k2])]; quad('TW_BAND', *bot)
# vertical neon edge strip on the sail's east spine and the city-facing name
for y0, y1 in zip(ys, ys[1:]):
    p0, p1 = ring(y0, 1.15)[0], ring(y1, 1.15)[0]
    quad('NEON_00f0ff', (p0[0], y0, p0[2] - 0.15), (p0[0], y0, p0[2] + 0.15), (p1[0], y1, p1[2] + 0.15), (p1[0], y1, p1[2] - 0.15))
west = ring(70, 1.3)[N // 2]
place_text('NEON_fcee0a', 'SCALLYWAG', (west[0] - 0.2, 72, CZ), -math.pi / 2, 4.2, extrude=0.25, vertical=True)
place_text('NEON_fcee0a', 'SCALLYWAG TOWERS', (CX, 12.5, CZ + 20.35), 0, 1.6, extrude=0.12)
# tower body solids (stacked boxes inside the ellipse)
for fx, fz in ((0.93, 0.45), (0.7, 0.75), (0.45, 0.93)):
    solid(CX - 11 * fx, CX + 11 * fx + 1.5, CZ - 15 * fz, CZ + 15 * fz, DECK - 1.45)     # the deck slabs above carry the walkable top, leaving the pool open
# ---------- podium: Scallywag Tattoos (west, city side) + lobby ----------
box('TW_STONE', 140.5, 171.5, 0, 9, -20, 20, uvscale=6)
solid(140.5, 171.5, -20, 20, 9)
for z0, z1, word, col in ((-16, -2, 'SCALLYWAG TATTOOS', 'NEON_ff2bd6'), (3, 17, 'SKYDECK LOBBY', 'NEON_00f0ff')):
    quad('TW_GLASS', (140.45, 0.3, z1), (140.45, 0.3, z0), (140.45, 4.6, z0), (140.45, 4.6, z1), [(0, 0), (4, 0), (4, 1.3), (0, 1.3)])
    cbox('TW_BAND', 140.3, 4.9, (z0 + z1) / 2, 0.6, 0.3, z1 - z0 + 0.6)
    place_text(col, word, (140.0, 6.2, (z0 + z1) / 2), -math.pi / 2, 0.95, extrude=0.08, maxw=z1 - z0 - 1)
    quad(col, (140.42, 0.25, z1), (140.42, 0.25, z0), (140.42, 0.4, z0), (140.42, 0.4, z1))
# tattoo-shop details visible through the glass: chairs and flash art
for z in (-13, -9, -5):
    cbox('TW_INK', 141.8, 0.6, z, 1.6, 0.8, 0.7); cbox('NEON_ff2bd6', 140.62, 2.6, z, 0.02, 0.8, 1.2)
place_text('NEON_ffffff', 'INK  PIERCING  CUSTOM', (140.38, 3.9, -9), -math.pi / 2, 0.32, extrude=0.02)
# ---------- skydeck ----------
rx, rz, off = section(DECK); dcx = CX + off
DS = 1.42                                                     # the Skydeck cantilevers out: twice the floor area of the tower top
def dx_(x): return dcx + (x - dcx) * DS
def dz_(z): return CZ + (z - CZ) * DS
tower_r = ring(DECK, 0.0)
deck_r = [(dx_(p[0]), p[1], dz_(p[2])) for p in ring(DECK, 1.6)]
PX0_, PX1_, PZ0_, PZ1_ = dx_(151.0), dx_(164.5), dz_(-7.0), dz_(7.0)               # (pool rectangle, cut out of the deck boards)
def inside_deck(x, z):
    poly = [(p[0], p[2]) for p in deck_r]; c = False; j = len(poly) - 1
    for i in range(len(poly)):
        xi, zi = poly[i]; xj, zj = poly[j]
        if ((zi > z) != (zj > z)) and (x < (xj - xi) * (z - zi) / (zj - zi + 1e-9) + xi): c = not c
        j = i
    return c
T_ = 0.5
xs = [round(dcx - 16 * DS + i * T_, 3) for i in range(int(32 * DS / T_) + 2)]; zs = [round(CZ - 18 * DS + i * T_, 3) for i in range(int(36 * DS / T_) + 2)]
for x in xs:
    for z in zs:
        cx_, cz_ = x + T_ / 2, z + T_ / 2
        if PX0_ <= cx_ <= PX1_ and PZ0_ <= cz_ <= PZ1_: continue
        if not all(inside_deck(px, pz) for px, pz in ((x, z), (x + T_, z), (x, z + T_), (x + T_, z + T_))): continue
        quad('TW_DECK', (x, DECK, z + T_), (x + T_, DECK, z + T_), (x + T_, DECK, z), (x, DECK, z), [(x / 4, -(z + T_) / 4), ((x + T_) / 4, -(z + T_) / 4), ((x + T_) / 4, -z / 4), (x / 4, -z / 4)])
inset_r = [(dx_(p[0]), p[1], dz_(p[2])) for p in ring(DECK, 1.6 - 2.2 / DS)]   # solid strip under the board edge so the outline is clean
for k in range(N):
    k2 = (k + 1) % N; a, b, c, d = inset_r[k], inset_r[k2], deck_r[k2], deck_r[k]
    quad('TW_DECK', (a[0], DECK - 0.004, a[2]), (b[0], DECK - 0.004, b[2]), (c[0], DECK - 0.004, c[2]), (d[0], DECK - 0.004, d[2]), [(a[0] / 4, -a[2] / 4), (b[0] / 4, -b[2] / 4), (c[0] / 4, -c[2] / 4), (d[0] / 4, -d[2] / 4)])
for k in range(N):                                           # deck edge band (the boards above are cut round the pool)
    k2 = (k + 1) % N
    lo = [(p[0], DECK - 0.8, p[2]) for p in (deck_r[k], deck_r[k2])]
    quad('TW_BAND', lo[1], lo[0], deck_r[k], deck_r[k2])
    tl = [(p[0], DECK - 0.8, p[2]) for p in (tower_r[k], tower_r[k2])]            # soffit under the cantilever
    quad('TW_BAND', tl[0], tl[1], lo[1], lo[0])
    cbox('NEON_00f0ff', (lo[0][0] + lo[1][0]) / 2, DECK - 0.82, (lo[0][2] + lo[1][2]) / 2, 0.08, 0.02, 0.08) if k % 4 == 0 else None
    # glass railing
    t0, t1 = (deck_r[k][0], DECK + 1.15, deck_r[k][2]), (deck_r[k2][0], DECK + 1.15, deck_r[k2][2])
    quad('TW_RAIL', deck_r[k], deck_r[k2], t1, t0)
    quad('TW_STEEL', t0, t1, (t1[0], t1[1] + 0.06, t1[2]), (t0[0], t0[1] + 0.06, t0[2]))
# infinity pool on the east (bay) side: x 150..164, z -7..7, 1.3 m deep
PX0, PX1, PZ0, PZ1 = PX0_, PX1_, PZ0_, PZ1_
box('POOL_WATER', PX0, PX1, DECK - 0.12, DECK - 0.1, PZ0, PZ1, sides=False)
box('TW_TILE', PX0, PX1, DECK - 1.3, DECK - 1.28, PZ0, PZ1, sides=False)
for (a0, a1, b0, b1) in ((PX0, PX1, PZ0, PZ0), (PX0, PX1, PZ1, PZ1), (PX0, PX0, PZ0, PZ1), (PX1, PX1, PZ0, PZ1)):
    if a0 == a1: quad('TW_TILE', (a0, DECK - 1.3, b1), (a0, DECK - 1.3, b0), (a0, DECK + 0.02, b0), (a0, DECK + 0.02, b1))
    else: quad('TW_TILE', (a0, DECK - 1.3, b0), (a1, DECK - 1.3, b0), (a1, DECK + 0.02, b0), (a0, DECK + 0.02, b0))
cbox('NEON_00f0ff', PX1 + 0.05, DECK - 0.05, 0, 0.1, 0.06, PZ1 - PZ0)        # infinity edge glow
cbox('TW_DECK', (PX0 + PX1) / 2, DECK + 0.01, 0, PX1 - PX0, 0.0, 0.0)          # (keeps UV atlas consistent)
# deck solids around the pool hole, the pool floor
_X0, _X1, _Z = dx_(CX - 13), dx_(CX + 15), 17 * DS
solid(_X0, PX0, -_Z, _Z, DECK); solid(PX1, _X1, -_Z, _Z, DECK); solid(PX0, PX1, -_Z, PZ0, DECK); solid(PX0, PX1, PZ1, _Z, DECK)
solid(PX0, PX1, PZ0, PZ1, DECK - 1.3)
# giant bar on the west side: curved marble counter, glowing back bar, stools
BX = dx_(146.5)
for k in range(16):
    a0, a1 = (k / 16 - 0.5) * 2.6, ((k + 1) / 16 - 0.5) * 2.6
    p0 = (BX + math.cos(a0) * 4.2, DECK, CZ + math.sin(a0) * 6.5); p1 = (BX + math.cos(a1) * 4.2, DECK, CZ + math.sin(a1) * 6.5)
    quad('TW_INK', p0, p1, (p1[0], DECK + 1.1, p1[2]), (p0[0], DECK + 1.1, p0[2]))
    q0 = (BX + math.cos(a0) * 3.4, DECK + 1.15, CZ + math.sin(a0) * 5.7); q1 = (BX + math.cos(a1) * 3.4, DECK + 1.15, CZ + math.sin(a1) * 5.7)
    quad('TW_MARBLE', (p0[0], DECK + 1.15, p0[2]), (p1[0], DECK + 1.15, p1[2]), q1, q0)
    quad('NEON_ffb347', (p0[0] + 0.02, DECK + 0.08, p0[2]), (p1[0] + 0.02, DECK + 0.08, p1[2]), (p1[0] + 0.02, DECK + 0.16, p1[2]), (p0[0] + 0.02, DECK + 0.16, p0[2]))
    if k % 2 == 0:
        sx, sz = BX + math.cos((a0 + a1) / 2) * 5.0, CZ + math.sin((a0 + a1) / 2) * 7.3
        cyl('TW_STEEL', sx, DECK, sz, 0.05, 0.72, seg=6); cyl('TW_CUSHION', sx, DECK + 0.72, sz, 0.24, 0.08, seg=10)
cbox('TW_INK', BX - 1.2, DECK + 1.6, CZ, 0.4, 3.2, 10)                       # back bar
for row in range(3):
    cbox('TW_MARBLE', BX - 0.95, DECK + 1.2 + row * 0.7, CZ, 0.3, 0.04, 9.5)
    for b in range(22):
        col = R.choice(['NEON_fcee0a', 'NEON_ff2bd6', 'NEON_00f0ff', 'NEON_ffb347', 'NEON_ffffff'])
        cyl(col, BX - 0.95, DECK + 1.24 + row * 0.7, CZ - 4.5 + b * 0.43, 0.05, 0.32, seg=6)
place_text('NEON_ff2bd6', 'SCALLY BAR', (BX - 0.98, DECK + 3.5, CZ), math.pi / 2, 0.9, extrude=0.08)
solid(BX + 2.4, BX + 4.4, CZ - 6.2, CZ + 6.2, DECK + 1.15)
# loungers + umbrellas along the pool, palms in planters
LOUNGE = []
for side in (-1, 1):
    for i in range(6):
        x = PX0 + 1.6 + i * (PX1 - PX0 - 3.2) / 5; z = side * (PZ1 + 2.1)
        cbox('TW_STEEL', x, DECK + 0.2, z, 0.75, 0.05, 2.0); cbox('TW_CUSHION', x, DECK + 0.3, z - 0.15 * side, 0.7, 0.12, 1.6)
        # raised back rest toward the outside
        quad('TW_CUSHION', (x - 0.35, DECK + 0.36, z + side * 0.65), (x + 0.35, DECK + 0.36, z + side * 0.65), (x + 0.35, DECK + 0.95, z + side * 1.05), (x - 0.35, DECK + 0.95, z + side * 1.05))
        LOUNGE.append([round(x, 2), round(z - 0.1 * side, 2), 0 if side < 0 else math.pi])
        if i % 2 == 0:
            cyl('TW_STEEL', x + 1.7, DECK, z + side * 0.4, 0.04, 2.6, seg=6); cyl('TW_UMB', x + 1.7, DECK + 2.3, z + side * 0.4, 1.5, 0.35, seg=12, r2=0.05)
def palm(x, z, y=DECK):
    cbox('TW_STONE', x, y + 0.35, z, 1.4, 0.7, 1.4)
    pts = []
    for s in range(7):
        t = s / 6; pts.append((x + 0.4 * math.sin(t * 1.4), y + 0.7 + t * 5.5, z))
    for (a, b) in zip(pts, pts[1:]): cyl('TW_PALM', a[0], a[1], a[2], 0.16 - 0.015 * pts.index(a), b[1] - a[1], seg=7)
    top = pts[-1]
    for k in range(8):
        ang = k / 8 * math.tau; d = (math.cos(ang), math.sin(ang))
        for j in range(3):
            r0, r1 = j * 0.9, (j + 1) * 0.9; dr0, dr1 = -0.25 * j * j, -0.25 * (j + 1) ** 2
            w0, w1 = 0.35 * (1 - j / 3), 0.35 * (1 - (j + 1) / 3)
            px, pz = -d[1], d[0]
            a0 = (top[0] + d[0] * r0, top[1] + dr0 * 0.4, top[2] + d[1] * r0); a1 = (top[0] + d[0] * r1, top[1] + dr1 * 0.4, top[2] + d[1] * r1)
            quad('TW_LEAF', (a0[0] - px * w0, a0[1], a0[2] - pz * w0), (a0[0] + px * w0, a0[1], a0[2] + pz * w0), (a1[0] + px * w1, a1[1], a1[2] + pz * w1), (a1[0] - px * w1, a1[1], a1[2] - pz * w1))
for x, z in ((PX0 - 1.5, -15), (PX0 - 1.5, 15), (PX1 - 1, -17), (PX1 - 1, 17), (dx_(144), -18), (dx_(144), 18), (PX1 + 3, -6), (PX1 + 3, 6), ((PX0 + PX1) / 2, -19), ((PX0 + PX1) / 2, 19)): palm(x, z)
# LED dance floor + DJ booth on the north side of the deck
DF = (dx_(156.5) - 6, dx_(156.5) + 6, dz_(-14.6) - 2, dz_(-14.6) + 4)
for n, h in (('DANCE_0', 0x2a3a5a), ('DANCE_1', 0x23324e), ('DANCE_2', 0x2e4266), ('DANCE_3', 0x263652)):
    MATS[n] = material(n, color=hx(h), emit=hx(h))
for i in range(12):
    for j in range(6):
        x0 = DF[0] + i; z0 = DF[2] + j
        box('DANCE_%d' % ((i * 3 + j * 5) % 4), x0 + 0.04, x0 + 0.96, DECK, DECK + 0.05, z0 + 0.04, z0 + 0.96, sides=False)
box('TW_INK', DF[0] - 0.05, DF[1] + 0.05, DECK - 0.01, DECK + 0.03, DF[2] - 0.05, DF[3] + 0.05, sides=False)
cbox('TW_INK', (DF[0] + DF[1]) / 2, DECK + 0.55, DF[2] - 0.6, 3.2, 1.1, 0.9)
cbox('NEON_00f0ff', (DF[0] + DF[1]) / 2, DECK + 1.12, DF[2] - 0.6, 3.0, 0.04, 0.7)
for sx in (-2.2, 2.2): cbox('TW_INK', (DF[0] + DF[1]) / 2 + sx, DECK + 0.9, DF[2] - 0.6, 0.9, 1.8, 0.9); None
place_text('NEON_ff2bd6', 'SKYDECK', ((DF[0] + DF[1]) / 2, DECK + 1.5, DF[2] - 0.14), 0, 0.35, extrude=0.03)
solid(DF[0] - 1.2, DF[1] + 1.2, DF[2] - 1.1, DF[2] - 0.1, DECK + 1.2)
# elevator kiosk (where the leadership steps out)
EVX, EVZ = 143.0, 10.0
box('TW_RAIL', EVX - 1.5, EVX + 1.5, DECK, DECK + 3, EVZ - 1.5, EVZ + 1.5); box('TW_STEEL', EVX - 1.6, EVX + 1.6, DECK + 3, DECK + 3.2, EVZ - 1.6, EVZ + 1.6)
place_text('NEON_00f0ff', 'SKYDECK', (EVX + 1.6, DECK + 2.6, EVZ), math.pi / 2, 0.35, extrude=0.03)
# west crown fin rising above the deck (wraps the city side, open to the bay)
for k in range(N // 4, 3 * N // 4):
    _fr = [(dx_(p[0]), p[1], dz_(p[2])) for p in ring(DECK, 1.0)]; p0, p1 = _fr[k], _fr[(k + 1) % N]
    def h_at(kk): return TOP - 10 * abs((kk - N / 2) / (N / 4)) ** 1.6
    h0, h1 = h_at(k), h_at(k + 1)
    quad('TW_GLASS', p0, p1, (p1[0], h1, p1[2]), (p0[0], h0, p0[2]), [(0, 0), (1, 0), (1, (h1 - DECK) / 3.6), (0, (h0 - DECK) / 3.6)])
    quad('NEON_fcee0a', (p0[0], h0, p0[2]), (p1[0], h1, p1[2]), (p1[0], h1 + 0.3, p1[2]), (p0[0], h0 + 0.3, p0[2]))
# cantilevered helipad off the north side
HX, HZ, HY = CX + 1, dz_(CZ - 15) - 9.5, DECK + 0.5
cyl('TW_PAD', HX, HY - 0.5, HZ, 8.0, 0.5, seg=32)
for k in range(32):
    a0, a1 = k / 32 * math.tau, (k + 1) / 32 * math.tau
    quad('NEON_00f0ff', (HX + math.cos(a0) * 7.7, HY + 0.01, HZ + math.sin(a0) * 7.7), (HX + math.cos(a1) * 7.7, HY + 0.01, HZ + math.sin(a1) * 7.7), (HX + math.cos(a1) * 7.95, HY + 0.01, HZ + math.sin(a1) * 7.95), (HX + math.cos(a0) * 7.95, HY + 0.01, HZ + math.sin(a0) * 7.95))
place_text('NEON_fcee0a', 'H', (HX, HY + 0.02, HZ), 0, 6.0, extrude=0.01)
for sx in (-5, 5):                                            # struts back to the tower
    cbox('TW_STEEL', HX + sx, HY - 3, HZ + 4.5, 0.5, 6, 0.5)
cbox('TW_DECK', HX, HY - 0.25, HZ + 8.5, 4, 0.5, 4)
solid(HX - 5.7, HX + 5.7, HZ - 5.7, HZ + 5.7, HY); solid(HX - 2, HX + 2, HZ + 5.5, HZ + 10.5, HY)
# ---------- quay, pier, bay, yacht ----------
QX = 172.0
box('TW_QUAY', 139.5, QX, -0.06, 0.12, -60, 60, sides=False)
box('TW_QUAY', QX - 0.6, QX, 0.12, 0.7, -60, 60); solid(QX - 0.6, QX, -60, 60, 0.7)
for z in range(-58, 60, 6): cyl('NEON_ffb347', QX - 0.3, 0.7, z, 0.06, 0.9, seg=6)
box('BAY_WATER', QX, 420, 0.02, 0.03, -300, 300, sides=False)
box('TW_WOOD', QX, 190, 0.5, 0.75, 14, 17.5); solid(QX, 190, 14, 17.5, 0.75)
for x in range(int(QX) + 2, 190, 4): cyl('TW_WOOD', x, 0, 14.2, 0.15, 0.6, seg=6); cyl('TW_WOOD', x, 0, 17.3, 0.15, 0.6, seg=6)
# LEVIATHAN: 46 m mega yacht, bow toward -Z, moored alongside the pier
YX, YZ, YL = 199.0, -2.0, 46.0
def hull_w(t):  return 4.6 * (1 - max(0, (t - 0.62) / 0.38) ** 1.8)
secs = []
for i in range(25):
    t = i / 24; z = YZ + YL / 2 - t * YL; w = hull_w(t); keel = -1.6 + 1.0 * max(0, t - 0.75) * 4
    secs.append([(YX - w, 3.0, z), (YX - w * 0.92, 0.6, z), (YX - w * 0.5, max(keel, -1.6) + 0.2, z), (YX + w * 0.5, max(keel, -1.6) + 0.2, z), (YX + w * 0.92, 0.6, z), (YX + w, 3.0, z)])
for a, b in zip(secs, secs[1:]):
    for k in range(5): quad('TW_HULL', a[k], b[k], b[k + 1], a[k + 1])
    quad('TW_DECK', (a[0][0], 3.0, a[0][2]), (a[5][0], 3.0, a[5][2]), (b[5][0], 3.0, b[5][2]), (b[0][0], 3.0, b[0][2]))
    quad('TW_YGLASS', (a[0][0] - 0.01, 1.7, a[0][2]), (a[0][0] - 0.01, 2.1, a[0][2]), (b[0][0] - 0.01, 2.1, b[0][2]), (b[0][0] - 0.01, 1.7, b[0][2]))
    quad('TW_YGLASS', (a[5][0] + 0.01, 2.1, a[5][2]), (a[5][0] + 0.01, 1.7, a[5][2]), (b[5][0] + 0.01, 1.7, b[5][2]), (b[5][0] + 0.01, 2.1, b[5][2]))
quad('TW_HULL', *[(p[0], p[1], YZ + YL / 2) for p in (secs[0][5], secs[0][4], secs[0][1], secs[0][0])])
place_text('NEON_ffffff', 'LEVIATHAN', (YX - 4.62, 2.4, YZ + YL / 2 - 6), -math.pi / 2, 0.9, extrude=0.03)
place_text('NEON_ffffff', 'LEVIATHAN', (YX + 4.62, 2.4, YZ + YL / 2 - 6), math.pi / 2, 0.9, extrude=0.03)
# superstructure: three stepped decks
for lvl, (z0, z1, w, y0) in enumerate(((YZ - 14, YZ + 14, 3.9, 3.0), (YZ - 10, YZ + 10, 3.3, 5.9), (YZ - 6, YZ + 6, 2.6, 8.8))):
    box('TW_HULL', YX - w, YX + w, y0, y0 + 2.6, z0, z1, top=False)
    box('TW_YGLASS', YX - w - 0.02, YX + w + 0.02, y0 + 0.8, y0 + 2.1, z0 + 0.6, z1 - 0.6, top=False)
    box('TW_DECK', YX - w - 0.4, YX + w + 0.4, y0 + 2.6, y0 + 2.8, z0 - 0.6, z1 + 3.5, sides=True)
    box('TW_RAIL', YX - w - 0.4, YX + w + 0.4, y0 + 2.8, y0 + 3.7, z1 + 3.4, z1 + 3.5, top=False)
    solid(YX - w - 0.4, YX + w + 0.4, z0 - 0.6, z1 + 3.5, y0 + 2.8)
    cbox('NEON_00f0ff', YX, y0 + 2.62, z1 + 3.5, 2 * w + 0.8, 0.05, 0.06)
solid(YX - 4.4, YX + 4.4, YZ - YL / 2 + 6, YZ + YL / 2, 3.0)
# sun deck loungers and a jacuzzi on the top deck, fishing chairs on the aft swim deck
YLOUNGE = []
for i in range(3):
    x = YX - 1.6 + i * 1.6; cbox('TW_CUSHION', x, 11.85, YZ + 8.5, 0.7, 0.14, 1.9); YLOUNGE.append([round(x, 2), YZ + 8.4, 0.0])
cyl('TW_TILE', YX, 11.6, YZ - 2, 1.6, 0.6, seg=16); cyl('POOL_WATER', YX, 12.15, YZ - 2, 1.45, 0.02, seg=16)
for sx in (-1.5, 1.5): cbox('TW_CUSHION', YX + sx, 3.5, YZ + YL / 2 - 2.5, 0.8, 1.0, 0.8)
cyl('TW_STEEL', YX + 1.5, 3.0, YZ + YL / 2 - 0.3, 0.05, 1.0, seg=6)
box('TW_HULL', YX - 3, YX + 3, 0.4, 0.6, YZ + YL / 2, YZ + YL / 2 + 2.2); solid(YX - 3, YX + 3, YZ + YL / 2, YZ + YL / 2 + 2.2, 0.6)
cyl('TW_STEEL', YX, 11.6, YZ - 8, 0.12, 5, seg=8); cbox('NEON_ff3355', YX, 16.7, YZ - 8, 0.25, 0.25, 0.25)
DSPOTS = []                                                  # open deck spots for guests (not pool, bar, dance floor)
for gx in range(-18, 19, 3):
    for gz in range(-22, 23, 3):
        x, z = dcx + gx, CZ + gz
        if not inside_deck(x, z) or (PX0 - 1 < x < PX1 + 1 and PZ0 - 1 < z < PZ1 + 1) or (DF[0] - 1 < x < DF[1] + 1 and DF[2] - 2 < z < DF[3] + 1) or abs(x - BX) < 5.5 and abs(z - CZ) < 8 or abs(x - EVX) < 2.5 and abs(z - EVZ) < 2.5: continue
        DSPOTS.append([round(x, 1), round(z, 1)])
objs = build_objects('tower')
print('tower objects', len(objs), 'tris', sum(len(o.data.polygons) for o in objs))
export(OUT + '/tower.glb')
json.dump({'solids': SOL, 'deck': DECK, 'pool': [PX0, PX1, PZ0, PZ1], 'center': [CX, CZ], 'bar': [BX, CZ], 'lounge': LOUNGE, 'helipad': [HX, HY, HZ], 'elevator': [EVX, EVZ], 'deckScale': DS, 'deckSpots': DSPOTS,
           'tattooDoor': [140.4, -9], 'dance': list(DF), 'lobbyDoor': [140.4, 10], 'quay': QX, 'yacht': {'x': YX, 'z': YZ, 'len': YL, 'aft': [YX, 3.0, YZ + YL / 2 - 2.5], 'sun': YLOUNGE, 'jacuzzi': [YX, 11.6, YZ - 2]}},
          open(OUT + '/tower.json', 'w'))
