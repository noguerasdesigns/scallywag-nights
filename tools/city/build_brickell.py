"""Brickell, Miami — the playable city rebuilt as Brickell: slender glass condo towers with wrap-around glass balconies,
white slab edges, LED-lit crowns, blue-glass offices with white fins, low Miami-deco stucco blocks, bright retail podiums,
rooftop pools, and a Brickell skyline (plus a Brickell Key island across the bay).
Every building keeps its exact lot, tiers and heights from city.json, so gameplay, collision and doors are unchanged.
Usage: python build_brickell.py city.json out_dir      -> out_dir/city.glb (same material conventions as build_city.py)
"""
import sys, json, math, random
sys.path.insert(0, '/home/claude/cyber')
import bpy
import numpy as np
from cylib import *
import cylib
import textures as T
from textures import hexrgb, fbm, noise

src, OUTDIR = sys.argv[-2], sys.argv[-1]
C = json.load(open(src))
R = random.Random(305)
# Miami-at-night palette for LED crowns, trims and signs
NEON = {'cyan': 0x00e5ff, 'magenta': 0xff2bd6, 'pink': 0xff6fb5, 'violet': 0x9d4dff, 'blue': 0x3a7bff, 'aqua': 0x2dffd2,
        'white': 0xdff6ff, 'red': 0xff3355, 'yellow': 0xfcee0a, 'orange': 0xff8a1e, 'green': 0x39ff88}
CROWN = ['cyan', 'magenta', 'violet', 'blue', 'white', 'aqua', 'pink']


def rgb(h): return ((h >> 16 & 255) / 255, (h >> 8 & 255) / 255, (h & 255) / 255)
def lin(c): return tuple((x / 12.92) if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)


def neon(h):
    name = 'NEON_%06x' % h
    if name not in cylib.MATS:
        cylib.MATS[name] = material(name, color=lin(rgb(h)), rough=0.4, emit=lin(rgb(h)), emit_strength=1.0)
    return name


def nearest_neon(h):
    c = rgb(h); return min(NEON.values(), key=lambda v: sum((a - b) ** 2 for a, b in zip(rgb(v), c)))


LIT_WARM = [0xffc98a, 0xffb35a, 0xffe2b0, 0xfff1d6, 0xd8f4ff]


# ---------------- Brickell facade textures: one tile = 12 m x 12 m = 4 floors of 3 m ----------------
def bk_facade(style, seed, S=512):
    r = np.random.RandomState(seed); n = fbm((S, S), seed)
    col = np.zeros((S, S, 3), np.float32); em = np.zeros((S, S, 3), np.float32)
    fl = S // 4
    sky = np.linspace(0.10, 0.0, S)[:, None, None]                                  # sky reflection fading down each tile
    if style == 'condo':                                                            # floor-to-ceiling teal glass, white slab edges
        col[:] = hexrgb(0x1b4a5e) * (0.75 + 0.35 * n[..., None]) + sky
        for f in range(4):
            y = f * fl
            col[y:y + 16] = hexrgb(0xe9ebe6) * (0.85 + 0.15 * n[y:y + 16, :, None])    # slab edge
            for k in range(8):                                                       # 1.5 m glass panels
                x0, x1 = k * S // 8, (k + 1) * S // 8
                col[y + 16:y + fl, x0:x0 + 3] = hexrgb(0x9fb2bd)
                if r.rand() < 0.36:
                    c = hexrgb(LIT_WARM[r.randint(len(LIT_WARM))]) * (0.5 + 0.45 * r.rand())
                    a0 = y + 20 + (r.randint(0, 8) if r.rand() < 0.4 else 0)
                    em[a0:y + fl - 3, x0 + 4:x1 - 2] = c
                    if r.rand() < 0.45: em[a0:y + fl - 3, x0 + 4:x1 - 2] *= np.linspace(1, 0.35, x1 - 2 - x0 - 4)[None, :, None]   # curtain
                    col[a0:y + fl - 3, x0 + 4:x1 - 2] = c * 0.22
    elif style == 'office':                                                         # deep blue curtain wall, silver mullions
        col[:] = hexrgb(0x0e2740) * (0.8 + 0.3 * n[..., None]) + sky * 1.3
        for f in range(4):
            y = f * fl
            col[y:y + 22] = hexrgb(0x071526)                                         # spandrel
            col[y + 22:y + 24] = hexrgb(0x8a9bab)
            for k in range(12):
                x0, x1 = k * S // 12, (k + 1) * S // 12
                col[:, x0:x0 + 2] = hexrgb(0x8a9bab)
                if r.rand() < 0.24:
                    c = hexrgb([0xd8f4ff, 0xeaf6ff, 0xffe2b0][r.randint(3)]) * (0.45 + 0.4 * r.rand())
                    em[y + 26:y + fl - 2, x0 + 3:x1 - 1] = c
    elif style == 'aqua':                                                           # bright aqua glass with green-tint spandrels
        col[:] = hexrgb(0x2a7c86) * (0.75 + 0.35 * n[..., None]) + sky
        for f in range(4):
            y = f * fl
            col[y:y + 12] = hexrgb(0xdfe6e3)
            col[y + 12:y + 34] = hexrgb(0x1f5f66)
            for k in range(6):
                x0, x1 = k * S // 6, (k + 1) * S // 6
                col[y + 12:y + fl, x0:x0 + 3] = hexrgb(0xc8d6d6)
                if r.rand() < 0.33:
                    c = hexrgb(LIT_WARM[r.randint(len(LIT_WARM))]) * (0.5 + 0.4 * r.rand())
                    em[y + 36:y + fl - 3, x0 + 4:x1 - 2] = c; col[y + 36:y + fl - 3, x0 + 4:x1 - 2] = c * 0.2
    else:                                                                           # 'stucco' Miami deco: cream render, punched windows, pastel eyebrows
        pastel = hexrgb([0x8fe3cf, 0xf4a6c8, 0xf7d58b, 0x9fc9f2][seed % 4])
        col[:] = hexrgb(0xece4d2) * (0.85 + 0.2 * n[..., None])
        for f in range(4):
            y = f * fl
            col[y + fl - 10:y + fl] = pastel * 0.9                                   # eyebrow band
            for k in range(4):
                x0 = k * S // 4 + S // 24; x1 = x0 + S // 6; wy0 = y + fl // 4; wy1 = y + fl - 18
                col[wy0:wy1, x0:x1] = hexrgb(0x16303c)
                col[wy0:wy1, (x0 + x1) // 2 - 1:(x0 + x1) // 2 + 1] = hexrgb(0xf2efe6)
                if r.rand() < 0.42:
                    c = hexrgb(LIT_WARM[r.randint(len(LIT_WARM))]) * (0.5 + 0.4 * r.rand())
                    em[wy0 + 2:wy1 - 2, x0 + 2:x1 - 2] = c; col[wy0 + 2:wy1 - 2, x0 + 2:x1 - 2] = c * 0.25
    return np.clip(col, 0, 1), np.clip(em, 0, 1)


def bk_shopfront(seed, W=512, H=256):
    """12 m x 5.5 m retail band: tall bright storefront glass, white fascia, coloured sign strip."""
    r = np.random.RandomState(seed); n = fbm((H, W), seed + 5)
    col = np.zeros((H, W, 3), np.float32); em = np.zeros((H, W, 3), np.float32)
    col[:] = hexrgb(0xdcd8cf) * (0.85 + 0.2 * n[..., None])
    bay = W // 3
    for k in range(3):
        x0 = k * bay; gx0, gx1, gy0, gy1 = x0 + 6, x0 + bay - 6, int(H * 0.27), H - 8
        warm = hexrgb([0xffd9a0, 0xffc070, 0xfff1d6, 0xbfefff, 0xffb0d8][r.randint(5)])
        grad = np.linspace(0.45, 1.0, gy1 - gy0)[:, None, None]
        em[gy0:gy1, gx0:gx1] = warm * grad * (0.6 + 0.25 * n[gy0:gy1, gx0:gx1, None]); col[gy0:gy1, gx0:gx1] = warm * 0.25
        for mx in range(gx0, gx1, 56): col[gy0:gy1, mx:mx + 3] = hexrgb(0x2b2f36); em[gy0:gy1, mx:mx + 3] = 0
        for sy in range(gy0 + 30, gy1, 34): em[sy:sy + 3, gx0:gx1] *= 0.45                 # shelves / tables
        col[int(H * 0.12):int(H * 0.24), x0 + 4:x0 + bay - 4] = hexrgb(0xf6f4ee)          # white fascia
        em[int(H * 0.15):int(H * 0.21), x0 + 24:x0 + bay - 24] = hexrgb(NEON[['cyan', 'pink', 'aqua', 'magenta', 'white', 'orange'][r.randint(6)]]) * 0.85
    col[:, :5] = hexrgb(0xbdb8ad); col[H - 8:] = hexrgb(0x9a968e)
    return np.clip(col, 0, 1), np.clip(em, 0, 1)


reset()
M = cylib.MATS
FACS = ['condo', 'office', 'aqua', 'stucco']
for i, st in enumerate(FACS):
    c, e = bk_facade(st, 500 + i)
    nm = 'FAC_glass' if st == 'condo' else 'FAC_' + st                              # FAC_glass gets the wet/env reflections in-game
    M[nm] = material(nm, color=(1, 1, 1), metal=0.35 if st != 'stucco' else 0.0, rough=0.2 if st != 'stucco' else 0.75,
                     tex=image_from_array('bk_%s_c' % st, c), emit=(1, 1, 1), emit_tex=image_from_array('bk_%s_e' % st, e))
for i, st in enumerate(FACS):
    c, e = bk_facade(st, 700 + i)
    M['SKY_' + st] = material('SKY_' + st, color=(1, 1, 1), rough=0.6, tex=image_from_array('bksky_%s_c' % st, c * 0.7), emit=(1, 1, 1), emit_tex=image_from_array('bksky_%s_e' % st, e))
c, e = bk_shopfront(11)
M['SHOP'] = material('SHOP', color=(1, 1, 1), rough=0.35, tex=image_from_array('bkshop_c', c), emit=(1, 1, 1), emit_tex=image_from_array('bkshop_e', e))
M['SLAB'] = material('SLAB', color=lin(rgb(0xe6e6e0)), rough=0.55, emit=lin(rgb(0x3a3834)), emit_strength=1.0)                  # white concrete slab edges / fins
M['TRIM'] = material('TRIM', color=lin(rgb(0xb9bec4)), metal=0.6, rough=0.35)
M['LEDGE'] = material('LEDGE', color=lin(rgb(0xd9d6cc)), rough=0.6)
M['ROOF'] = material('ROOF', color=lin(rgb(0x8d9096)), rough=0.85)
M['DECK'] = material('DECK', color=lin(rgb(0xcfc6b4)), rough=0.7)
M['POOLW'] = material('POOLW', color=lin(rgb(0x1fb7d6)), rough=0.1, emit=lin(rgb(0x0c6f8a)), emit_strength=1.0)
M['DARK'] = material('DARK', color=lin(rgb(0x14161b)), metal=0.3, rough=0.5)
M['PANEL'] = material('PANEL', color=lin(rgb(0xf2f0ea)), rough=0.5)
M['GLASSRAIL'] = material('GLASSRAIL', color=lin(rgb(0x9fe0f0)), rough=0.08, alpha=0.32)
M['AC'] = material('AC', color=lin(rgb(0x9aa0a8)), metal=0.4, rough=0.5)

exec(open('/home/claude/cyber/_bk_helpers.py').read())                              # walls(), ring_box()

face_dirs = {(0, 1): 0.0, (0, -1): math.pi, (1, 0): math.pi / 2, (-1, 0): -math.pi / 2}
NAMES = ['BAHIA', 'SOL', 'AQUA', 'VIENTO', 'PALMERA', 'MARINA', 'CORAL', 'LUNA', 'BAYSIDE', 'BRISA', 'OCEANA', 'MAREA']
SHOPWORDS = {}
TOWERS = []


def fins(x0, x1, z0, z1, y0, y1, step=3.0, depth=0.55, w=0.22):
    for x in np.arange(x0 + step / 2, x1, step):
        box('SLAB', x - w / 2, x + w / 2, y0, y1, z1, z1 + depth); box('SLAB', x - w / 2, x + w / 2, y0, y1, z0 - depth, z0)
    for z in np.arange(z0 + step / 2, z1, step):
        box('SLAB', x1, x1 + depth, y0, y1, z - w / 2, z + w / 2); box('SLAB', x0 - depth, x0, y0, y1, z - w / 2, z + w / 2)


for b in C['buildings']:
    if b['n'] == 1: continue                                                        # The Crown & Lion stays Victorian
    tiers = b['tiers']; H = tiers[-1]['h']
    arche = 'stucco' if H <= 24 else R.choice(['condo', 'condo', 'condo', 'office', 'aqua'])
    fac = 'FAC_glass' if arche == 'condo' else 'FAC_' + arche
    led = NEON[R.choice(CROWN)]; led2 = NEON[R.choice(CROWN)]
    y = 0.0
    for t, tr in enumerate(tiers):
        x0, x1, z0, z1, h = tr['x0'], tr['x1'], tr['z0'], tr['z1'], tr['h']
        y0 = 5.5 if t == 0 else y
        if t == 0:
            walls('SHOP', x0, x1, z0, z1, 0, 5.5, 12, 5.5)
            ring_box('SLAB', x0, x1, z0, z1, 5.5, 6.1, 1.6)                          # deep white podium canopy
            ring_box(neon(NEON['white'] if arche != 'stucco' else led), x0, x1, z0, z1, 5.45, 5.55, 1.62)   # soffit light line
        walls(fac, x0, x1, z0, z1, y0, h, 12, 12, 5.5)
        if arche in ('condo', 'aqua'):                                              # wrap-around balconies every floor
            for ly in np.arange(max(y0, 6.1) + 3.0, h - 1.5, 3.0):
                ring_box('SLAB', x0, x1, z0, z1, ly, ly + 0.22, 1.25)
                ring_box('GLASSRAIL', x0, x1, z0, z1, ly + 0.22, ly + 1.2, 1.22)
                ring_box(neon(0xffe7c2), x0, x1, z0, z1, ly - 0.04, ly, 1.27)          # warm soffit light under every balcony
        elif arche == 'office':
            fins(x0, x1, z0, z1, y0 + (0.6 if t == 0 else 0), h, 3.0)
        else:                                                                       # deco eyebrows over every floor
            for ly in np.arange(y0 + 2.6, h - 0.5, 3.0): ring_box('LEDGE', x0, x1, z0, z1, ly, ly + 0.14, 0.55)
            ring_box(neon(led), x0, x1, z0, z1, h - 1.0, h - 0.85, 0.58)
        ring_box('SLAB', x0, x1, z0, z1, h, h + 0.6, 0.1, 0.22)                     # parapet
        quad('ROOF', (x0, h + 0.01, z1), (x1, h + 0.01, z1), (x1, h + 0.01, z0), (x0, h + 0.01, z0))
        y = h
    top = tiers[-1]; rx0, rx1, rz0, rz1 = top['x0'], top['x1'], top['z0'], top['z1']; ry = H + 0.01
    base = tiers[0]; bx0, bx1, bz0, bz1 = base['x0'], base['x1'], base['z0'], base['z1']
    # ---- LED crown: glass screen above the roof outlined in light, and light strips up the corners (Brickell towers glow at night) ----
    if arche != 'stucco':
        cr = 3.0 if H > 40 else 2.0
        walls('GLASSRAIL', rx0, rx1, rz0, rz1, H + 0.6, H + 0.6 + cr, 12, 12)
        ring_box(neon(led), rx0, rx1, rz0, rz1, H + 0.6 + cr - 0.14, H + 0.6 + cr, 0.06)
        ring_box(neon(led), rx0, rx1, rz0, rz1, H + 0.6, H + 0.72, 0.12)
        for ti, tr in enumerate(tiers):
            ylo = 6.2 if ti == 0 else tiers[ti - 1]['h'] + 0.6
            for cx_, cz_ in ((tr['x0'], tr['z0']), (tr['x1'], tr['z0']), (tr['x0'], tr['z1']), (tr['x1'], tr['z1'])):
                sx = 1 if cx_ == tr['x1'] else -1; sz = 1 if cz_ == tr['z1'] else -1
                box(neon(led2), cx_ + sx * 0.05 - 0.08, cx_ + sx * 0.05 + 0.08, ylo, tr['h'] - 0.2, cz_ + sz * 0.05 - 0.08, cz_ + sz * 0.05 + 0.08)
    # ---- rooftop: pool deck on condo roofs, mechanical screen on offices, aviation light everywhere ----
    rw, rd = rx1 - rx0, rz1 - rz0
    if arche in ('condo', 'aqua', 'stucco') and rw > 8 and rd > 6:
        px0, px1 = rx0 + rw * 0.2, rx1 - rw * 0.2; pz0, pz1 = rz0 + rd * 0.25, rz1 - rd * 0.25
        box('DECK', rx0 + 0.6, rx1 - 0.6, ry, ry + 0.25, rz0 + 0.6, rz1 - 0.6, bottom=False)
        box('SLAB', px0 - 0.3, px1 + 0.3, ry + 0.25, ry + 0.45, pz0 - 0.3, pz1 + 0.3, bottom=False)
        quad('POOLW', (px0, ry + 0.4, pz1), (px1, ry + 0.4, pz1), (px1, ry + 0.4, pz0), (px0, ry + 0.4, pz0))
        for k in range(int((px1 - px0) / 1.6)):                                     # loungers along the pool
            lx = px0 + 0.8 + k * 1.6
            if lx > px1 - 0.4: break
            box('PANEL', lx - 0.35, lx + 0.35, ry + 0.25, ry + 0.55, pz1 + 0.6, pz1 + 2.4, bottom=False)
    else:
        for k in range(R.randint(1, 3)):
            px, pz = R.uniform(rx0 + 2, rx1 - 2), R.uniform(rz0 + 2, rz1 - 2)
            box('AC', px - 1.2, px + 1.2, ry, ry + 1.4, pz - 0.9, pz + 0.9, bottom=False)
    mx, mz = (rx0 + rx1) / 2, (rz0 + rz1) / 2
    cyl('TRIM', mx, ry, mz, 0.1, 4.5, seg=6)
    cbox(neon(NEON['red']), mx, ry + 4.65, mz, 0.3, 0.3, 0.3)
    # ---- the shop at the door: white canopy, lit sign with the shop's name ----
    d = b['door']; nx_, nz_ = d['nx'], d['nz']; yaw = face_dirs[(round(nx_), round(nz_))]
    dc = nearest_neon(d['col']); word = b['word']
    def F(along, up, out):
        ax, az = (math.cos(yaw), -math.sin(yaw))
        return (d['x'] + ax * along + nx_ * out, up, d['z'] + az * along + nz_ * out)
    obox('PANEL', F(0, 3.6, 1.0), (4.2, 0.16, 2.0), yaw)
    obox(neon(dc), F(0, 3.5, 2.0), (4.2, 0.06, 0.06), yaw)
    obox('DARK', F(0, 4.7, 0.12), (min(8.0, 0.62 * len(word) + 1.4), 1.0, 0.16), yaw)
    place_text(neon(dc), word, F(0, 4.7, 0.23), yaw, size=0.72, extrude=0.05, maxw=7.4)
    # ---- tower name in lights near the top on tall towers ----
    if H > 34 and R.random() < 0.7:
        faces = [((0, 1), rx0, rx1, rz1), ((0, -1), rx0, rx1, rz0), ((1, 0), rz0, rz1, rx1), ((-1, 0), rz0, rz1, rx0)]
        (fx, fz), a0, a1, wpos = R.choice(faces)
        mid = ((rx0 + rx1) / 2) if fz else ((rz0 + rz1) / 2); yw = face_dirs[(fx, fz)]
        out = 1.4 if arche in ('condo', 'aqua') else 0.7
        p = (mid, H - 2.2, wpos + fz * out) if fz else (wpos + fx * out, H - 2.2, mid)
        place_text(neon(NEON['white']), R.choice(NAMES), p, yw, size=1.7, extrude=0.08, maxw=(a1 - a0) * 0.7)
    TOWERS.append({'n': b['n'], 'tiers': tiers})

# ---------------- Brickell skyline beyond the playable blocks: tall slender condos with lit crowns ----------------
def sky_tower(cx_, cz_, w_, d_, h_):
    st = 'SKY_' + R.choice(['condo', 'condo', 'office', 'aqua'])
    yb, ww, dd = 0.0, w_, d_
    for t in range(R.randint(1, 2)):
        th = h_ * (0.8 if t == 0 else 0.2)
        walls(st, cx_ - ww / 2, cx_ + ww / 2, cz_ - dd / 2, cz_ + dd / 2, yb, yb + th, 12, 12)
        quad('ROOF', (cx_ - ww / 2, yb + th, cz_ + dd / 2), (cx_ + ww / 2, yb + th, cz_ + dd / 2), (cx_ + ww / 2, yb + th, cz_ - dd / 2), (cx_ - ww / 2, yb + th, cz_ - dd / 2))
        yb += th; ww *= 0.82; dd *= 0.82
    c = neon(NEON[R.choice(CROWN)])
    ring_box(c, cx_ - ww / 0.82 / 2, cx_ + ww / 0.82 / 2, cz_ - dd / 0.82 / 2, cz_ + dd / 0.82 / 2, yb - 0.8, yb, 0.25)
    if R.random() < 0.5:                                                            # vertical light strips on two corners
        for sx in (-1, 1):
            box(c, cx_ + sx * w_ / 2 - 0.25, cx_ + sx * w_ / 2 + 0.25, 8, h_ * 0.8 - 1, cz_ + d_ / 2 - 0.25, cz_ + d_ / 2 + 0.25)
    cbox(neon(NEON['red']), cx_, yb + 1.2, cz_, 0.8, 0.8, 0.8)

for k in range(80):
    ang = k / 80 * math.tau + R.uniform(-0.03, 0.03); rad = R.uniform(185, 320)
    cx_, cz_ = math.cos(ang) * rad, math.sin(ang) * rad
    if cx_ > 120 and abs(cz_) < 300: continue                                        # Biscayne Bay east of Scallywag Towers stays open water
    if -200 < cz_ < -135: continue                                                   # Miami River
    w_, d_ = R.uniform(16, 32), R.uniform(16, 32); h_ = R.uniform(80, 200) * (1.35 if R.random() < 0.15 else 1)
    sky_tower(cx_, cz_, w_, d_, h_)
# Miami River along the north edge, with the riverwalk and two bascule bridges carrying the avenues over it
M['RIVER'] = material('RIVER', color=lin(rgb(0x0a1a2c)), metal=0.6, rough=0.08)
quad('RIVER', (-330, -0.35, -146), (165, -0.35, -146), (165, -0.35, -186), (-330, -0.35, -186))
box('SLAB', -330, 165, -0.35, 0.15, -146, -144.6, top=True)                     # riverwalk edge (city side)
box('SLAB', -330, 165, -0.35, 0.15, -187.4, -186, top=True)                     # far bank
for bx in (26, 78):
    box('ROOF', bx - 9, bx + 9, 0.0, 0.6, -186, -146)                           # bridge deck
    for sx in (-9, 9):
        box('TRIM', bx + sx - 0.15, bx + sx + 0.15, 0.6, 1.6, -186, -146)       # railings
        for zz in (-150, -182):
            box('SLAB', bx + sx - 1.2, bx + sx + 1.2, 0, 6, zz - 1.2, zz + 1.2)   # bridge tender towers
            cbox(neon(NEON['red']), bx + sx, 6.3, zz, 0.4, 0.4, 0.4)
    box(neon(NEON['white']), bx - 9.2, bx + 9.2, -0.05, 0.05, -186, -146)
# downtown Miami across the river
for k in range(18):
    sky_tower(R.uniform(-260, 110), R.uniform(-205, -250), R.uniform(16, 30), R.uniform(16, 30), R.uniform(70, 230))
# Brickell Key: a little island of towers out in the bay
cyl('DECK', 285, -0.4, -10, 42, 0.6, seg=40)
for (ix, iz, hh) in ((270, -25, 120), (295, 5, 150), (300, -35, 105), (268, 12, 135), (285, -8, 175)):
    sky_tower(ix, iz, R.uniform(14, 20), R.uniform(14, 20), hh)

objs = build_objects()
print('city objects', len(objs), 'tris', sum(len(o.data.polygons) for o in objs))
export(OUTDIR + "/city.glb", draco=False)
print('exported city')
