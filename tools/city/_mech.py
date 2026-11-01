# ================= police mech warrior: detailed heavy unit. Each part's origin is its joint; Y up, forward +Z.
# Joint layout is unchanged (the game assembles these parts): hips +-0.85, thigh 2.2, shin 2.2, ankle 0.5, shoulders (+-2.1, 2.4).
import numpy as _np
M('MX_ARMOR', 0x1c1f25, metal=0.55, rough=0.36); M('MX_PLATE', 0xe8eaee, metal=0.3, rough=0.3); M('MX_JOINT', 0x2b2e35, metal=0.8, rough=0.42)
M('MX_STRIPE', 0x1652d6, metal=0.4, rough=0.3); M('MX_GUN', 0x111216, metal=0.85, rough=0.28); M('MX_HYD', 0xc9cdd3, metal=1.0, rough=0.16)
M('MX_GLASS', 0x0a1828, metal=0.9, rough=0.04); M('MX_VENT', 0x0a0b0e, metal=0.4, rough=0.6)
def _rot(p, rx=0.0, ry=0.0, rz=0.0):
    x, y, z = p
    if rx: c, s = math.cos(rx), math.sin(rx); y, z = y * c - z * s, y * s + z * c
    if rz: c, s = math.cos(rz), math.sin(rz); x, y = x * c - y * s, x * s + y * c
    if ry: c, s = math.cos(ry), math.sin(ry); x, z = x * c + z * s, -x * s + z * c
    return (x, y, z)
def _emit(m, pts, ctr):
    n = _np.cross(_np.subtract(pts[1], pts[0]), _np.subtract(pts[2], pts[0]))
    cen = _np.mean(pts, axis=0)
    if _np.dot(n, cen - _np.array(ctr)) < 0: pts = pts[::-1]
    acc(m).face([tuple(map(float, p)) for p in pts])
def bev(m, c, size, b=0.08, top=(1.0, 1.0), bot=(1.0, 1.0), shz=0.0, rx=0.0, ry=0.0, rz=0.0):
    """Chamfered box at c (w,h,d); top/bot scale x,z of the upper/lower face (taper); shz shifts the top along z."""
    hx_, hy_, hz_ = size[0] / 2, size[1] / 2, size[2] / 2; b = min(b, hx_ * 0.45, hy_ * 0.45, hz_ * 0.45)
    H = (hx_, hy_, hz_)
    def V(s, k):
        p = [s[j] * (H[j] - (0 if j == k else b)) for j in range(3)]
        t = (p[1] + hy_) / (2 * hy_); sx = bot[0] + (top[0] - bot[0]) * t; sz = bot[1] + (top[1] - bot[1]) * t
        p = (p[0] * sx, p[1], p[2] * sz + shz * (t - 0.5))
        q = _rot(p, rx, ry, rz); return (q[0] + c[0], q[1] + c[1], q[2] + c[2])
    S = [(sx, sy, sz) for sx in (-1, 1) for sy in (-1, 1) for sz in (-1, 1)]
    ctr = c
    for k in range(3):
        for sg in (-1, 1):
            cs = [s for s in S if s[k] == sg]; o = [j for j in range(3) if j != k]
            cs.sort(key=lambda s: math.atan2(s[o[1]], s[o[0]]))
            _emit(m, [V(s, k) for s in cs], ctr)
    for a in range(3):
        for bb in range(a + 1, 3):
            cax = 3 - a - bb
            for sa in (-1, 1):
                for sb in (-1, 1):
                    s1 = [0, 0, 0]; s1[a] = sa; s1[bb] = sb; s1[cax] = -1; s2 = list(s1); s2[cax] = 1
                    _emit(m, [V(tuple(s1), a), V(tuple(s2), a), V(tuple(s2), bb), V(tuple(s1), bb)], ctr)
    for s in S: _emit(m, [V(s, 0), V(s, 1), V(s, 2)], ctr)
def cylb(m, p0, p1, r, seg=12, caps=True, r1=None):
    r1 = r if r1 is None else r1
    p0, p1 = _np.array(p0, float), _np.array(p1, float); ax = p1 - p0; L = _np.linalg.norm(ax); ax /= L
    up = _np.array([0, 1, 0]) if abs(ax[1]) < 0.9 else _np.array([1, 0, 0])
    u = _np.cross(ax, up); u /= _np.linalg.norm(u); v = _np.cross(ax, u)
    ring = lambda p, rr: [p + (u * math.cos(a) + v * math.sin(a)) * rr for a in [i / seg * math.tau for i in range(seg)]]
    A, B = ring(p0, r), ring(p1, r1); ctr = (p0 + p1) / 2
    for i in range(seg):
        j = (i + 1) % seg; _emit(m, [A[i], A[j], B[j], B[i]], ctr)
    if caps:
        if _np.dot(_np.cross(A[1] - A[0], A[2] - A[0]), -ax) < 0: acc(m).face([tuple(map(float, p)) for p in A][::-1])
        else: acc(m).face([tuple(map(float, p)) for p in A])
    if caps:
        if _np.dot(_np.cross(B[1] - B[0], B[2] - B[0]), ax) < 0: acc(m).face([tuple(map(float, p)) for p in B][::-1])
        else: acc(m).face([tuple(map(float, p)) for p in B])
def grille(m, c, w, h, axis_n, n=5):
    """thin slats on a wall facing axis_n ('+x','-x','-z','+z')"""
    for k in range(n):
        y = c[1] - h / 2 + (k + 0.5) * h / n
        if axis_n in ('+x', '-x'): bev(m, (c[0], y, c[2]), (0.05, h / n * 0.45, w), b=0.01)
        else: bev(m, (c[0], y, c[2]), (w, h / n * 0.45, 0.05), b=0.01)

# ---- pelvis (hip joints at (+-0.85, -0.2, 0)) ----
bev('MX_ARMOR', (0, 0, 0), (1.9, 0.8, 1.4), b=0.12, top=(1.08, 1.05))
bev('MX_JOINT', (0, 0.38, 0), (1.5, 0.18, 1.2), b=0.05)
bev('MX_PLATE', (0, -0.18, 0.78), (1.0, 0.85, 0.22), b=0.06, top=(1.0, 1.0), bot=(0.6, 1.0), rx=-0.22)
bev('MX_STRIPE', (0, 0.02, 0.86), (0.85, 0.12, 0.08), b=0.02, rx=-0.22)
bev('MX_ARMOR', (0, 0.0, -0.82), (1.2, 0.6, 0.3), b=0.06)
for sx in (-1, 1):
    cylb('MX_GUN', (sx * 0.32, -0.05, -0.95), (sx * 0.32, -0.12, -1.3), 0.16, seg=12, r1=0.2)
    cylb('NEON_3a7bff', (sx * 0.32, -0.12, -1.29), (sx * 0.32, -0.12, -1.31), 0.15, seg=12)
    cylb('MX_JOINT', (sx * 0.5, -0.2, 0), (sx * 1.28, -0.2, 0), 0.42, seg=18)
    cylb('MX_PLATE', (sx * 1.27, -0.2, 0), (sx * 1.33, -0.2, 0), 0.44, seg=18)
    cylb('NEON_3a7bff', (sx * 1.33, -0.2, 0), (sx * 1.35, -0.2, 0), 0.08, seg=10)
    bev('MX_PLATE', (sx * 1.47, 0.1, 0.05), (0.1, 0.75, 1.15), b=0.04, rz=sx * 0.18)
part('MECH_pelvis')
# ---- torso (origin at the waist) ----
cylb('MX_JOINT', (0, 0, 0), (0, 0.5, 0), 0.55, seg=18); cylb('MX_PLATE', (0, 0.42, 0), (0, 0.5, 0), 0.6, seg=18)
bev('MX_ARMOR', (0, 0.6, 0.05), (1.5, 0.3, 1.15), b=0.06); bev('MX_ARMOR', (0, 0.92, 0.05), (1.75, 0.32, 1.3), b=0.06)
bev('MX_ARMOR', (0, 1.75, 0), (3.0, 1.7, 2.2), b=0.2, top=(1.08, 0.95))
for sx in (-1, 1):
    bev('MX_PLATE', (sx * 0.74, 1.55, 1.1), (1.35, 1.05, 0.18), b=0.05, ry=-sx * 0.28, rx=-0.1)
    grille('MX_VENT', (sx * 1.56, 1.75, 0.0), 1.2, 0.7, '+x', 6)
    cbox('NEON_dff6ff', sx * 1.05, 2.58, 1.02, 0.28, 0.12, 0.08)                         # chest floodlights
    bev('MX_JOINT', (sx * 1.62, 2.4, 0), (0.6, 0.62, 0.9), b=0.08)
    bev('MX_ARMOR', (sx * 2.2, 2.52, 0), (1.15, 0.42, 1.5), b=0.12, rz=-sx * 0.35)          # pauldron under-layer
    bev('MX_PLATE', (sx * 2.15, 2.78, 0), (1.25, 0.5, 1.75), b=0.15, rz=-sx * 0.25)          # pauldron
    bev('NEON_ff3355' if sx > 0 else 'NEON_3a7bff', (sx * 2.12, 3.08, 0), (0.28, 0.12, 0.95), b=0.03, rz=-sx * 0.25)   # light bar
    place_text('MX_STRIPE', '07', (sx * 2.78, 2.62, 0), sx * math.pi / 2, 0.36, extrude=0.02)
    cylb('MX_JOINT', (sx * 0.7, 2.5, -1.62), (sx * 0.7, 3.65, -1.62), 0.22, seg=12)        # exhaust stacks
    cylb('NEON_3a7bff', (sx * 0.7, 3.6, -1.62), (sx * 0.7, 3.66, -1.62), 0.17, seg=12)
    bev('MX_ARMOR', (sx * 1.25, 3.02, -1.0), (0.72, 0.62, 0.95), b=0.07)                    # missile pods
    for i in range(3):
        for j in range(2): cylb('MX_VENT', (sx * 1.25 + (i - 1) * 0.2, 3.3, -1.25 + j * 0.35), (sx * 1.25 + (i - 1) * 0.2, 3.34, -1.25 + j * 0.35), 0.075, seg=8)
bev('MX_ARMOR', (0, 1.92, 1.2), (0.36, 0.45, 0.3), b=0.06)                                  # centre spine plate
bev('MX_STRIPE', (0, 1.12, 1.28), (2.5, 0.17, 0.1), b=0.03)
place_text('NEON_dff6ff', 'POLICE', (0, 1.4, 1.38), 0, 0.3, extrude=0.02)
bev('MX_JOINT', (0, 2.42, 1.05), (1.3, 0.62, 0.55), b=0.08, rx=0.45)                         # canopy frame
bev('MX_GLASS', (0, 2.45, 1.16), (1.1, 0.48, 0.45), b=0.08, rx=0.45)                         # cockpit canopy
bev('NEON_00f0ff', (0, 2.16, 1.3), (1.0, 0.05, 0.05), b=0.01)
bev('MX_ARMOR', (0, 2.98, 0.42), (0.9, 0.55, 0.9), b=0.12, top=(0.82, 0.82))                 # sensor head
bev('NEON_ff3355', (0, 3.02, 0.88), (0.68, 0.1, 0.05), b=0.02)
for sx in (-1, 1): cylb('MX_JOINT', (sx * 0.45, 2.98, 0.45), (sx * 0.62, 2.98, 0.45), 0.13, seg=10)
cylb('MX_GUN', (0.3, 3.2, 0.2), (0.36, 4.3, 0.0), 0.025, seg=6); cylb('MX_GUN', (-0.25, 3.2, 0.25), (-0.28, 3.75, 0.15), 0.02, seg=6)
cbox('NEON_ff3355', 0.36, 4.32, 0.0, 0.06, 0.06, 0.06)
bev('MX_ARMOR', (0, 2.0, -1.35), (2.2, 1.6, 0.7), b=0.12)                                   # reactor pack
grille('MX_VENT', (0, 1.85, -1.71), 1.6, 0.9, '-z', 7)
part('MECH_torso')
for side, sx in (('L', 1), ('R', -1)):
    # ---- arm cannon: origin at the shoulder, hangs -Y, barrels +Z (muzzle near (0,-2.1,2.3)) ----
    cylb('MX_JOINT', (-0.42, 0, 0), (0.42, 0, 0), 0.42, seg=16)
    bev('MX_ARMOR', (0, -0.75, 0), (0.75, 1.1, 0.8), b=0.1, bot=(0.9, 0.9))
    bev('MX_PLATE', (sx * 0.43, -0.7, 0), (0.12, 0.9, 0.72), b=0.04)
    cylb('MX_JOINT', (0, -0.28, -0.46), (0, -0.8, -0.46), 0.12, seg=10); cylb('MX_HYD', (0, -0.8, -0.46), (0, -1.25, -0.44), 0.075, seg=10)
    cylb('MX_JOINT', (-0.4, -1.35, 0), (0.4, -1.35, 0), 0.36, seg=16)
    bev('MX_ARMOR', (0, -2.05, 0.45), (0.95, 0.8, 2.1), b=0.12)
    bev('MX_PLATE', (0, -1.62, 0.5), (0.8, 0.08, 1.6), b=0.03)
    bev('MX_STRIPE', (sx * 0.49, -2.05, 0.5), (0.04, 0.18, 1.6), b=0.01)
    bev('MX_JOINT', (0, -2.1, 1.48), (0.78, 0.52, 0.4), b=0.06)
    for bx in (-0.2, 0.2):
        cylb('MX_GUN', (bx, -2.1, 1.6), (bx, -2.1, 2.3), 0.12, seg=12)
        cylb('MX_GUN', (bx, -2.1, 2.12), (bx, -2.1, 2.36), 0.17, seg=12)
        cylb('MX_VENT', (bx, -2.1, 2.36), (bx, -2.1, 2.37), 0.09, seg=10)
        for zz in (1.75, 1.92): cylb('NEON_3a7bff', (bx, -2.1, zz), (bx, -2.1, zz + 0.04), 0.135, seg=12)
    cylb('MX_ARMOR', (-0.36, -2.55, 0.0), (0.36, -2.55, 0.0), 0.28, seg=14)                 # ammo drum
    cbox('NEON_dff6ff', 0, -1.6, 1.42, 0.22, 0.07, 0.05)
    part('MECH_arm' + side)
    # ---- thigh: origin at the hip, knee at -2.2 ----
    cylb('MX_JOINT', (-0.36, 0, 0), (0.36, 0, 0), 0.35, seg=14)
    bev('MX_JOINT', (0, -1.1, 0), (0.55, 1.9, 0.55), b=0.06)
    bev('MX_ARMOR', (0, -0.95, 0.1), (0.98, 1.75, 0.98), b=0.13, bot=(0.82, 0.85))
    bev('MX_PLATE', (0, -0.95, 0.58), (0.7, 1.3, 0.12), b=0.04, rx=0.05)
    bev('MX_PLATE', (sx * 0.51, -0.9, 0), (0.1, 1.2, 0.8), b=0.03)
    bev('MX_STRIPE', (0, -1.42, 0.66), (0.6, 0.12, 0.03), b=0.01)
    cylb('MX_JOINT', (0, -0.35, -0.56), (0, -1.1, -0.54), 0.14, seg=10); cylb('MX_HYD', (0, -1.1, -0.54), (0, -1.95, -0.5), 0.085, seg=10)
    part('MECH_thigh' + side)
    # ---- shin: origin at the knee, ankle at -2.2 ----
    cylb('MX_JOINT', (-0.45, 0, 0), (0.45, 0, 0), 0.4, seg=16)
    bev('MX_PLATE', (0, 0.06, 0.42), (0.62, 0.6, 0.25), b=0.06, rx=-0.3)
    bev('MX_ARMOR', (0, -1.1, -0.05), (0.88, 1.9, 0.92), b=0.13, top=(0.85, 0.85))
    bev('MX_PLATE', (0, -1.12, 0.5), (0.8, 1.6, 0.15), b=0.04, rx=0.04)
    bev('MX_STRIPE', (0, -1.32, 0.6), (0.7, 0.18, 0.03), b=0.01)
    cbox('NEON_fcee0a', sx * 0.45, -1.8, 0.3, 0.04, 0.16, 0.26)
    for px in (-0.2, 0.2): cylb('MX_HYD', (px, -0.3, -0.56), (px, -1.9, -0.62), 0.075, seg=10)
    grille('MX_VENT', (0, -1.2, -0.52), 0.55, 0.6, '-z', 5)
    cylb('MX_JOINT', (-0.35, -2.2, 0), (0.35, -2.2, 0), 0.3, seg=14)
    part('MECH_shin' + side)
    # ---- foot: origin at the ankle, sole at about -0.46 ----
    bev('MX_JOINT', (0, -0.12, 0), (0.55, 0.35, 0.6), b=0.06)
    bev('MX_ARMOR', (0, -0.3, 0.25), (1.15, 0.32, 1.5), b=0.08)
    for tx in (-0.3, 0.3):
        bev('MX_ARMOR', (tx, -0.33, 1.15), (0.5, 0.26, 0.6), b=0.06, top=(0.85, 0.9))
        bev('MX_PLATE', (tx, -0.3, 1.46), (0.45, 0.2, 0.15), b=0.04)
    bev('MX_ARMOR', (0, -0.32, -0.66), (0.6, 0.26, 0.5), b=0.06)
    bev('MX_VENT', (0, -0.43, 0.3), (1.2, 0.06, 2.3), b=0.02)
    bev('MX_PLATE', (0, -0.12, 0.65), (0.85, 0.08, 0.6), b=0.02, rx=0.15)
    part('MECH_foot' + side)
