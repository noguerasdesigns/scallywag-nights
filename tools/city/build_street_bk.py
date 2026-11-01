"""Brickell streets (palms, planters, benches instead of the cyberpunk stalls). Streets: wet asphalt with puddles, pavements with kerbs, markings and zebra crossings,
street lights, and sidewalk props (vending machines, food stalls, holo pillars, barriers, bins,
trash, benches), plus manholes. Writes street.glb and street.json (footprints for collision,
lamp heads for light pools, manholes for steam).
Usage: python build_street.py city.json out_dir
"""
import sys, json, math, random
sys.path.insert(0, '/home/claude/cyber')
import bpy
import numpy as np
from cylib import *
import cylib
import textures as T

src, OUTDIR = sys.argv[-2], sys.argv[-1]
C = json.load(open(src))
R = random.Random(77)
BLOCK, ROAD, PITCH = 34, 18, 52
LINES = [-78, -26, 26, 78]
NEON = {'cyan': 0x00f0ff, 'magenta': 0xff2bd6, 'yellow': 0xfcee0a, 'red': 0xff3355, 'violet': 0x9d4dff, 'green': 0x39ff88, 'orange': 0xff8a1e, 'white': 0xdff6ff}


def rgb(h): return ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255)
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def neon(h):
    name = 'NEON_%06x' % h
    if name not in cylib.MATS: cylib.MATS[name] = material(name, color=lin(rgb(h)), rough=0.4, emit=lin(rgb(h)))
    return name


reset()
M = cylib.MATS
c, orm = T.asphalt(21)
M['ASPHALT'] = material('ASPHALT', color=(1, 1, 1), rough=1.0, tex=image_from_array('asphalt_c', c), rough_tex=image_from_array('asphalt_orm', orm, srgb=False))
c, orm = T.pavers(22)
M['PAVERS'] = material('PAVERS', color=(1, 1, 1), rough=1.0, tex=image_from_array('pavers_c', c), rough_tex=image_from_array('pavers_orm', orm, srgb=False))
M['KERB'] = material('KERB', color=lin(rgb(0x5a5c63)), rough=0.7)
M['MARK_W'] = material('MARK_W', color=lin(rgb(0x7d818a)), rough=0.6)
M['MARK_Y'] = material('MARK_Y', color=lin(rgb(0xa8861f)), rough=0.6)
M['PUDDLE'] = material('PUDDLE', color=lin(rgb(0x050608)), rough=0.03, metal=0.0)
M['POLE'] = material('POLE', color=lin(rgb(0x1a1c22)), metal=0.7, rough=0.4)
M['DARK'] = material('DARK', color=lin(rgb(0x0b0c10)), metal=0.3, rough=0.5)
M['STEEL'] = material('STEEL', color=lin(rgb(0x7a808c)), metal=0.8, rough=0.35)
M['CONCRETE'] = material('CONCRETE', color=lin(rgb(0x6b6d73)), rough=0.85)
M['PLASTIC_Y'] = material('PLASTIC_Y', color=lin(rgb(0xd9b21c)), rough=0.5)
M['TRASH'] = material('TRASH', color=lin(rgb(0x121318)), rough=0.3)
M['HOLO'] = material('HOLO', color=(1, 1, 1), rough=1.0, emit=(1, 1, 1))
M['PANEL'] = material('PANEL', color=lin(rgb(0x0d0e14)), metal=0.4, rough=0.35)
M['TRUNK'] = material('TRUNK', color=lin(rgb(0x9e988c)), rough=0.8)
M['CROWNSHAFT'] = material('CROWNSHAFT', color=lin(rgb(0x5f8a3a)), rough=0.6)
M['FROND'] = material('FROND', color=lin(rgb(0x2f6a33)), rough=0.65, emit=lin(rgb(0x05140a)), emit_strength=1.0)
M['SHRUB'] = material('SHRUB', color=lin(rgb(0x2c5a2c)), rough=0.8)
M['PLANTER'] = material('PLANTER', color=lin(rgb(0xd8d4ca)), rough=0.7)
M['MANHOLE'] = material('MANHOLE', color=lin(rgb(0x2a2b30)), metal=0.6, rough=0.45)

OUT = {'solids': [], 'lamps': [], 'manholes': [], 'steam': []}

# ---------------- ground ----------------
E = 160
quad('ASPHALT', (-E, 0, E), (E, 0, E), (E, 0, -E), (-E, 0, -E), [(-E / 8, -E / 8), (E / 8, -E / 8), (E / 8, E / 8), (-E / 8, E / 8)])
for i in range(-2, 3):
    for j in range(-2, 3):
        cx, cz = i * PITCH, j * PITCH; h = BLOCK / 2
        box('PAVERS', cx - h, cx + h, 0, 0.18, cz - h, cz + h, uvscale=4, side_mat='KERB')
        # kerb lip
        for (x0, x1, z0, z1) in ((cx - h, cx + h, cz + h - 0.3, cz + h), (cx - h, cx + h, cz - h, cz - h + 0.3), (cx + h - 0.3, cx + h, cz - h, cz + h), (cx - h, cx - h + 0.3, cz - h, cz + h)):
            box('KERB', x0, x1, 0.18, 0.19, z0, z1, sides=False)

# ---------------- markings ----------------
Y = 0.012
def strip(m, x0, x1, z0, z1):
    quad(m, (x0, Y, z1), (x1, Y, z1), (x1, Y, z0), (x0, Y, z0))

for L in LINES:
    edges = [-140] + sum([[q - 9, q + 9] for q in LINES], []) + [140]
    segs = [(edges[k], edges[k + 1]) for k in range(0, len(edges), 2)]
    for a, b in segs:
        a2, b2 = a + (3.6 if a > -140 else 0), b - (3.6 if b < 140 else 0)
        # double yellow centre line
        for o in (-0.18, 0.18):
            strip('MARK_Y', L + o - 0.06, L + o + 0.06, a2, b2); strip('MARK_Y', a2, b2, L + o - 0.06, L + o + 0.06)
        # dashed lane lines
        for o in (-4.4, 4.4):
            for s in np.arange(a2 + 1, b2 - 2, 6):
                strip('MARK_W', L + o - 0.07, L + o + 0.07, s, s + 3); strip('MARK_W', s, s + 3, L + o - 0.07, L + o + 0.07)
    # zebra crossings + stop lines at each junction
    for q in LINES:
        for side in (-1, 1):
            zc = q + side * 11.0
            for k in np.arange(-7.6, 7.7, 1.2):
                strip('MARK_W', L + k - 0.3, L + k + 0.3, zc - 1.4, zc + 1.4)      # crossing the north-south road
                strip('MARK_W', zc - 1.4, zc + 1.4, L + k - 0.3, L + k + 0.3)      # crossing the east-west road
            # stop line on the inbound half
            st = q + side * 13.0
            if side < 0: strip('MARK_W', L + 0.3, L + 8.5, st - 0.25, st + 0.25); strip('MARK_W', st - 0.25, st + 0.25, L - 8.5, L - 0.3)
            else: strip('MARK_W', L - 8.5, L - 0.3, st - 0.25, st + 0.25); strip('MARK_W', st - 0.25, st + 0.25, L + 0.3, L + 8.5)

# ---------------- puddles (mirror-like, raised a hair) ----------------
def puddle(cx, cz, r):
    n = 18; pts = []
    ph = [R.uniform(0, 6.28) for _ in range(3)]
    for k in range(n):
        a = k / n * math.tau
        rr = r * (1 + 0.25 * math.sin(a * 2 + ph[0]) + 0.15 * math.sin(a * 3 + ph[1]) + 0.1 * math.sin(a * 5 + ph[2]))
        pts.append((cx + math.cos(a) * rr * 1.4, 0.016, cz + math.sin(a) * rr))
    acc('PUDDLE').face(pts[::-1])

for k in range(150):
    L = R.choice(LINES); s = R.uniform(-135, 135)
    if any(abs(s - q) < 9 for q in LINES): continue
    o = R.uniform(-8, 8)
    if R.random() < 0.5: puddle(L + o, s, R.uniform(0.6, 2.2))
    else: puddle(s, L + o, R.uniform(0.6, 2.2))

# ---------------- manholes (steam) ----------------
for k in range(26):
    L = R.choice(LINES); s = R.uniform(-125, 125)
    if any(abs(s - q) < 14 for q in LINES): continue
    o = R.choice([-2.2, 2.2, -6.5, 6.5])
    x, z = (L + o, s) if R.random() < 0.5 else (s, L + o)
    cyl('MANHOLE', x, 0.0, z, 0.55, 0.025, seg=14)
    OUT['manholes'].append([round(x, 2), round(z, 2)])

# ---------------- street lights ----------------
def street_light(x, z, yaw):
    """Pole on the kerb, arm reaching over the road (yaw = direction of the road from the pole)."""
    c, s = math.sin(yaw), math.cos(yaw)
    cyl('POLE', x, 0.18, z, 0.11, 0.6, seg=8); cyl('POLE', x, 0.78, z, 0.08, 7.0, seg=8)
    hx, hz = x + c * 2.6, z + s * 2.6
    tube('POLE', [(x, 7.6, z), (x + c * 0.6, 8.1, z + s * 0.6), (x + c * 1.8, 8.25, z + s * 1.8), (hx, 8.15, hz)], r=0.06, seg=6)
    obox('POLE', (hx, 8.05, hz), (0.5, 0.18, 1.2), math.atan2(c, s))
    obox(neon(NEON['white']), (hx, 7.95, hz), (0.3, 0.04, 1.0), math.atan2(c, s))
    obox(neon(NEON['white']), (x, 3.2, z), (0.2, 0.5, 0.2), 0)                      # small light band on the pole
    OUT['lamps'].append([round(hx, 2), 7.9, round(hz, 2)])
    OUT['solids'].append([round(x - 0.2, 2), round(x + 0.2, 2), round(z - 0.2, 2), round(z + 0.2, 2), 8])

for i in range(-2, 3):
    for j in range(-2, 3):
        cx, cz = i * PITCH, j * PITCH; e = BLOCK / 2 - 0.55
        for t in np.arange(-11, 12, 11):
            for (x, z, yaw) in ((cx + t, cz + e, 0.0), (cx + t, cz - e, math.pi), (cx + e, cz + t, math.pi / 2), (cx - e, cz + t, -math.pi / 2)):
                if abs(x) > 128 or abs(z) > 128: continue
                if (i, j) == (0, 0) and abs(t) < 1: continue
                street_light(x, z, yaw)

# ---------------- palms on the kerb between the street lights (defined below, placed after) ----------------
KERB_PALMS = []
for i in range(-2, 3):
    for j in range(-2, 3):
        cx, cz = i * PITCH, j * PITCH; e = BLOCK / 2 - 0.9
        for t in (-5.5, 5.5):
            for (x, z, yaw) in ((cx + t, cz + e, 0.0), (cx + t, cz - e, math.pi), (cx + e, cz + t, math.pi / 2), (cx - e, cz + t, -math.pi / 2)):
                if abs(x) > 128 or abs(z) > 128: continue
                KERB_PALMS.append((x, z, yaw))
# ---------------- props ----------------
def vending(x, z, yaw):
    obox('PANEL', (x, 1.0, z), (0.95, 2.0, 0.8), yaw)
    fx, fz = math.sin(yaw), math.cos(yaw)
    cols = [lin(rgb(NEON[R.choice(['cyan', 'magenta', 'yellow', 'red', 'green'])])) + (1,) for _ in range(4)]
    w, hh = 0.75, 1.3; cxp, cyp, czp = x + fx * 0.41, 1.15, z + fz * 0.41
    ax, az = math.cos(yaw), -math.sin(yaw)
    for r_ in range(5):                                       # rows of glowing drinks
        for c_ in range(4):
            u0 = -w / 2 + c_ * w / 4 + 0.02; u1 = u0 + w / 4 - 0.04; v0 = cyp - hh / 2 + r_ * hh / 5 + 0.03; v1 = v0 + hh / 5 - 0.06
            pts = [(cxp + ax * u0, v0, czp + az * u0), (cxp + ax * u1, v0, czp + az * u1), (cxp + ax * u1, v1, czp + az * u1), (cxp + ax * u0, v1, czp + az * u0)]
            acc('HOLO').face(pts, None, [cols[(r_ + c_) % 4]] * 4)
    obox(neon(NEON['white']), (x + fx * 0.41, 1.88, z + fz * 0.41), (0.8, 0.12, 0.02), yaw)
    return (0.95, 0.8)

def stall(x, z, yaw):
    fx, fz = math.sin(yaw), math.cos(yaw); ax, az = math.cos(yaw), -math.sin(yaw)
    obox('STEEL', (x, 0.55, z), (2.6, 1.1, 1.2), yaw)
    for sx in (-1, 1):
        cyl('POLE', x + ax * sx * 1.25 - fx * 0.5, 0.0, z + az * sx * 1.25 - fz * 0.5, 0.05, 2.6, seg=6)
    cc = NEON[R.choice(['red', 'orange', 'yellow', 'magenta'])]
    obox('PANEL', (x + fx * 0.1, 2.65, z + fz * 0.1), (3.0, 0.12, 1.9), yaw)
    obox(neon(cc), (x + fx * 1.05, 2.58, z + fz * 1.05), (3.0, 0.08, 0.06), yaw)
    for k in range(5):                                        # paper lanterns
        u = -1.2 + k * 0.6
        cbox(neon(cc), x + ax * u + fx * 0.95, 2.3, z + az * u + fz * 0.95, 0.22, 0.3, 0.22)
    place_text(neon(NEON['white']), R.choice(['RAMEN', 'NOODLES', 'BAO', 'TACOS', 'SKEWERS', 'SOBA']), (x + fx * 1.06, 2.9, z + fz * 1.06), yaw, 0.38, 0.03)
    obox('PANEL', (x + fx * 1.0, 2.9, z + fz * 1.0), (2.2, 0.55, 0.06), yaw)
    return (2.7, 1.3)

def holo_pillar(x, z, yaw):
    cyl('DARK', x, 0.18, z, 0.38, 0.3, seg=12); cyl('STEEL', x, 0.48, z, 0.2, 2.4, seg=10)
    cc = NEON[R.choice(['cyan', 'magenta', 'violet'])]
    for k in range(3): cyl(neon(cc), x, 0.9 + k * 0.6, z, 0.23, 0.08, seg=10, top=False)
    cyl(neon(cc), x, 2.88, z, 0.4, 0.05, seg=16)
    return (0.6, 0.6)

def barrier(x, z, yaw):
    obox('CONCRETE', (x, 0.45, z), (2.0, 0.9, 0.5), yaw); obox('PLASTIC_Y', (x, 0.8, z), (2.02, 0.12, 0.52), yaw)
    return (2.0, 0.5)

def bins(x, z, yaw):
    obox('STEEL', (x, 0.75, z), (1.6, 1.3, 1.0), yaw); obox('DARK', (x, 1.45, z), (1.7, 0.1, 1.1), yaw)
    for k in range(4): obox('TRASH', (x + R.uniform(-1.3, 1.3), 0.32, z + R.uniform(-0.8, 0.8)), (R.uniform(0.5, 0.8), 0.45, R.uniform(0.5, 0.7)), R.uniform(0, 3))
    return (1.7, 1.1)

def bench(x, z, yaw):
    obox('STEEL', (x, 0.45, z), (1.9, 0.08, 0.5), yaw); obox('STEEL', (x - math.sin(yaw) * 0.22, 0.75, z - math.cos(yaw) * 0.22), (1.9, 0.5, 0.06), yaw)
    for sx in (-0.8, 0.8): obox('POLE', (x + math.cos(yaw) * sx, 0.22, z - math.sin(yaw) * sx), (0.08, 0.44, 0.45), yaw)
    return (1.9, 0.6)


def royal_palm(x, z, yaw, h=None):
    """Royal palm: smooth pale trunk, green crownshaft, a dozen arching fronds; a little up-light at the base."""
    h = h or R.uniform(8.5, 12.5); lean = R.uniform(-0.25, 0.25)
    cyl('TRUNK', x, 0.0, z, 0.34, h * 0.82, seg=10, r2=0.24)
    tx, tz = x + lean * math.cos(yaw), z + lean * math.sin(yaw)
    cyl('CROWNSHAFT', tx, h * 0.82, tz, 0.25, h * 0.14, seg=10, r2=0.22)
    top = (tx, h * 0.96, tz); nf = 10
    for k in range(nf):
        a = k / nf * math.tau + R.uniform(-0.15, 0.15); L = R.uniform(3.0, 3.8); up = R.uniform(0.35, 0.9)
        ca, sa = math.cos(a), math.sin(a); pts = []
        for i in range(7):
            u = i / 6; r_ = L * u; yy = top[1] + up * math.sin(u * math.pi * 0.6) * 1.6 - (u ** 2) * 2.3
            pts.append((top[0] + ca * r_, yy, top[2] + sa * r_))
        for i in range(6):
            w0 = 0.6 * math.sin(max(0.1, (i / 6)) * math.pi) + 0.05; w1 = 0.6 * math.sin(max(0.1, ((i + 1) / 6)) * math.pi) + 0.05
            p0, p1 = pts[i], pts[i + 1]; px, pz = -sa, ca
            quad('FROND', (p0[0] - px * w0, p0[1] - 0.05, p0[2] - pz * w0), (p1[0] - px * w1, p1[1] - 0.05, p1[2] - pz * w1), (p1[0] + px * w1, p1[1] - 0.05, p1[2] + pz * w1), (p0[0] + px * w0, p0[1] - 0.05, p0[2] + pz * w0))
            quad('FROND', (p0[0] + px * w0, p0[1] - 0.05, p0[2] + pz * w0), (p1[0] + px * w1, p1[1] - 0.05, p1[2] + pz * w1), (p1[0] - px * w1, p1[1] - 0.05, p1[2] - pz * w1), (p0[0] - px * w0, p0[1] - 0.05, p0[2] - pz * w0))
    box('PLANTER', x - 0.7, x + 0.7, 0.0, 0.12, z - 0.7, z + 0.7, bottom=False)
    cbox(neon(NEON['white']), x + 0.45, 0.14, z, 0.18, 0.06, 0.18)
    return (0.8, 0.8)


def planter(x, z, yaw):
    obox('PLANTER', (x, 0.35, z), (2.2, 0.7, 0.9), yaw)
    for k in range(5): cyl('SHRUB', x + math.cos(yaw) * R.uniform(-0.8, 0.8), 0.7, z - math.sin(yaw) * R.uniform(-0.8, 0.8), R.uniform(0.3, 0.45), R.uniform(0.35, 0.6), seg=7, r2=0.12)
    return (2.2, 0.9)


def bin_(x, z, yaw):
    cyl('STEEL', x, 0, z, 0.3, 0.95, seg=10); cyl('DARK', x, 0.95, z, 0.32, 0.06, seg=10)
    return (0.7, 0.7)

PROPS = [royal_palm, royal_palm, royal_palm, planter, bench, bin_, royal_palm, planter]
doors = [(b['door']['x'], b['door']['z']) for b in C['buildings']]
for i in range(-2, 3):
    for j in range(-2, 3):
        if (i, j) in ((0, 0), (-1, 1), (-2, -2)): continue
        cx, cz = i * PITCH, j * PITCH
        for side in range(4):
            yawf = [0.0, math.pi, math.pi / 2, -math.pi / 2][side]           # prop faces the street
            for t in np.arange(-9.5, 10, 4.75):
                if R.random() < 0.45: continue
                off = BLOCK / 2 - 2.9
                x, z = [(cx + t, cz + off), (cx + t, cz - off), (cx + off, cz + t), (cx - off, cz + t)][side]
                if any(math.hypot(x - dx, z - dz) < 3.6 for dx, dz in doors): continue
                if any((A['axis'] == 'z' and abs(x - A['x']) < 3.0 and abs(z - A['cz']) < 18) or (A['axis'] == 'x' and abs(z - A['z']) < 3.0 and abs(x - A['cx']) < 18) for A in C['alleys']): continue
                fn = R.choice(PROPS); w, d = fn(x, z, yawf)
                hw, hd = (w / 2, d / 2) if side < 2 else (d / 2, w / 2)
                OUT['solids'].append([round(x - hw, 2), round(x + hw, 2), round(z - hd, 2), round(z + hd, 2), 2.2])
doors_ = [(b['door']['x'], b['door']['z']) for b in C['buildings']]
MM_X, MM_PX = -20.0, -16.1                                                     # Metromover guideway centre line / pillar line (east side of the x=-26 avenue)
for (x, z, yaw) in KERB_PALMS:
    if abs(x - MM_PX) < 0.3: continue
    if any(math.hypot(x - dx, z - dz) < 3.0 for dx, dz in doors_): continue
    if any((A['axis'] == 'z' and abs(x - A['x']) < 3.0 and abs(z - A['cz']) < 18) or (A['axis'] == 'x' and abs(z - A['z']) < 3.0 and abs(x - A['cx']) < 18) for A in C['alleys']): continue
    royal_palm(x, z, yaw)
    OUT['solids'].append([round(x - 0.4, 2), round(x + 0.4, 2), round(z - 0.4, 2), round(z + 0.4, 2), 8])
# ---------------- Metromover: elevated guideway with pillars, a station and a parked two-car train ----------------
M['MM_CONC'] = material('MM_CONC', color=lin(rgb(0xd6d4cc)), rough=0.7)
M['MM_TRAIN'] = material('MM_TRAIN', color=lin(rgb(0xf2f2ee)), metal=0.3, rough=0.35)
M['MM_STRIPE'] = material('MM_STRIPE', color=lin(rgb(0x1d5fbf)), rough=0.4)
M['MM_WIN'] = material('MM_WIN', color=lin(rgb(0x223040)), rough=0.1, emit=lin(rgb(0xbfe6ff)), emit_strength=1.0)
GY0, GY1 = 9.6, 10.6
box('MM_CONC', MM_X - 1.4, MM_X + 1.4, GY0, GY1, -128, 128)                      # guideway beam
box('MM_CONC', MM_X - 1.4, MM_X - 1.2, GY1, GY1 + 0.45, -128, 128, bottom=False); box('MM_CONC', MM_X + 1.2, MM_X + 1.4, GY1, GY1 + 0.45, -128, 128, bottom=False)
box(neon(NEON['cyan']), MM_X - 1.42, MM_X - 1.38, GY0 + 0.05, GY0 + 0.12, -128, 128)   # light line under the beam edge
for j in range(-2, 3):
    for t in (-5.5, 5.5):
        pz = j * PITCH + t
        if abs(pz) > 126: continue
        cyl('MM_CONC', MM_PX, 0, pz, 0.38, GY0 - 0.6, seg=12)
        box('MM_CONC', MM_X - 0.6, MM_PX + 0.5, GY0 - 1.0, GY0, pz - 0.45, pz + 0.45)    # cap beam out to the guideway
        OUT['solids'].append([round(MM_PX - 0.45, 2), round(MM_PX + 0.45, 2), round(pz - 0.45, 2), round(pz + 0.45, 2), GY0])
# station over the sidewalk of the central block
box('MM_CONC', MM_X + 1.4, MM_X + 5.2, GY0, GY0 + 0.3, -12, 12)                 # platform
for zz in (-12, -6, 0, 6, 12): cyl('STEEL', MM_X + 4.9, GY0 + 0.3, zz, 0.08, 3.4, seg=6)
box('MM_CONC', MM_X - 1.8, MM_X + 5.6, GY0 + 3.7, GY0 + 3.95, -13, 13)          # canopy
box(neon(NEON['white']), MM_X - 1.8, MM_X + 5.6, GY0 + 3.66, GY0 + 3.7, -12.5, 12.5)
place_text(neon(NEON['cyan']), 'METROMOVER', (MM_X + 2.0, GY0 + 4.5, -13.2), math.pi, size=0.8, extrude=0.05)
place_text(neon(NEON['cyan']), 'BRICKELL', (MM_X + 2.0, GY0 + 4.5, 13.2), 0.0, size=0.8, extrude=0.05)
for ci, (z0_, z1_) in enumerate(((-10.5, -0.6), (0.6, 10.5))):                # two rubber-tyred cars
    box('MM_TRAIN', MM_X - 1.1, MM_X + 1.1, GY1 + 0.45, GY1 + 3.3, z0_, z1_)
    box('MM_STRIPE', MM_X - 1.12, MM_X + 1.12, GY1 + 0.9, GY1 + 1.15, z0_ + 0.1, z1_ - 0.1, top=False)
    box('MM_WIN', MM_X - 1.13, MM_X + 1.13, GY1 + 1.5, GY1 + 2.7, z0_ + 0.5, z1_ - 0.5, top=False)
    box('MM_WIN', MM_X - 0.9, MM_X + 0.9, GY1 + 1.5, GY1 + 2.7, (z0_ - 0.02) if ci == 0 else z1_ - 0.02, (z0_ + 0.02) if ci == 0 else z1_ + 0.02, top=False)
# steam from some alley vents and stalls
for A in C['alleys']:
    OUT['steam'].append([round(A['x'], 2), round(A['z'], 2)])

objs = build_objects()
print('street objects', len(objs), 'tris', sum(len(o.data.polygons) for o in objs))
export(OUTDIR + '/street.glb')
json.dump(OUT, open(OUTDIR + '/street.json', 'w'))
print('lamps', len(OUT['lamps']), 'props+poles', len(OUT['solids']))
