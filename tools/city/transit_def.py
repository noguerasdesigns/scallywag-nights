"""Brickell transit layout (game coords, metres): the Metromover Brickell Loop and the Metrorail viaduct.
Writes transit.json, used by build_street_bk.py (keeps palms off the pillar spots) and by the game (track, trains, stations)."""
import json, math
PITCH, HB = 52, 17
def rounded_rect(x0, z0, x1, z1, r, step=1.5):
    """closed loop, clockwise seen from above: up the west side (z decreasing), east along the north, down the east, back along the south"""
    pts = []
    def line(a, b):
        n = max(1, int(math.dist(a, b) / step))
        for i in range(n): pts.append((a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n))
    def arc(cx, cz, a0, a1):
        n = 10
        for i in range(n): a = a0 + (a1 - a0) * i / n; pts.append((cx + math.cos(a) * r, cz + math.sin(a) * r))
    line((x0, z1 - r), (x0, z0 + r)); arc(x0 + r, z0 + r, math.pi, 1.5 * math.pi)
    line((x0 + r, z0), (x1 - r, z0)); arc(x1 - r, z0 + r, 1.5 * math.pi, 2 * math.pi)
    line((x1, z0 + r), (x1, z1 - r)); arc(x1 - r, z1 - r, 0, 0.5 * math.pi)
    line((x1 - r, z1), (x0 + r, z1)); arc(x0 + r, z1 - r, 0.5 * math.pi, math.pi)
    return [[round(x, 3), round(z, 3)] for x, z in pts]

# ---- Metromover: Brickell Loop over SW 1st Ave (x=-26), SE 8th St (z=-78), S Miami Ave (x=26), SE 13th St (z=78) ----
MX0, MX1, MZ0, MZ1 = -20.0, 32.0, -72.0, 72.0
mover = {'name': 'Metromover', 'loop': True, 'deck': 9.6, 'depth': 1.0, 'width': 2.8, 'vmax': 11.0, 'acc': 1.6, 'dwell': 7.0,
         'cars': 2, 'carLen': 9.9, 'gap': 1.2, 'path': rounded_rect(MX0, MZ0, MX1, MZ1, 8.0),
         'stations': [{'n': 'Brickell', 'p': [MX0, 0.0], 'side': [1, 0]},
                      {'n': 'Riverwalk', 'p': [MX0, -52.0], 'side': [1, 0]},
                      {'n': 'Eighth Street', 'p': [6.0, MZ0], 'side': [0, 1]},
                      {'n': 'Tenth Street Promenade', 'p': [MX1, 0.0], 'side': [1, 0]},
                      {'n': 'Financial District', 'p': [6.0, MZ1], 'side': [0, -1]}],
         'pillars': []}
for j in range(-2, 3):
    for t in (-5.5, 5.5):
        z = j * PITCH + t
        if MZ0 + 4 < z < MZ1 - 4:
            mover['pillars'].append([[MX0 + 3.9, z], [MX0, z]]); mover['pillars'].append([[MX1 + 3.9, z], [MX1, z]])
for x in (-5.5, 5.5):
    mover['pillars'].append([[x, MZ0 + 3.9], [x, MZ0]]); mover['pillars'].append([[x, MZ1 - 3.9], [x, MZ1]])
# ---- Metrorail: double-track viaduct over SW 2nd Ave (x=-78), Government Center (north) - Brickell - Vizcaya (south) ----
RX = -78.0
rail = {'name': 'Metrorail', 'loop': False, 'deck': 13.5, 'depth': 1.6, 'width': 9.4, 'vmax': 20.0, 'acc': 1.3, 'dwell': 8.0,
        'cars': 2, 'carLen': 17.5, 'gap': 1.0, 'tracks': [RX - 2.3, RX + 2.3], 'z0': -142.0, 'z1': 142.0,
        'stations': [{'n': 'Government Center', 'p': [RX, -104.0]}, {'n': 'Brickell', 'p': [RX, 0.0]}, {'n': 'Vizcaya', 'p': [RX, 104.0]}],
        'portals': []}
for j in range(-2, 3):
    for t in (-5.5, 5.5):
        rail['portals'].append(j * PITCH + t)
for z in (-136.0, 136.0): rail['portals'].append(z)
# street kiosks (elevators up to the platforms): where you board
for st in mover['stations']:
    x, z = st['p']; sx, sz = st['side']
    st['kiosk'] = [round(x + sx * 4.6 + (0 if sx else 2.6), 2), round(z + sz * 4.6 + (2.6 if sx else 0), 2)]
for st in rail['stations']:
    st['kiosk'] = [round(RX + 9.0, 2), round(st['p'][1] + 2.5, 2)]
OUT = {'mover': mover, 'rail': rail}
json.dump(OUT, open('/home/claude/cyber/outbk/transit.json', 'w'), separators=(',', ':'))
pill = [p[0] for p in mover['pillars']] + [[RX + sx * 9.9, z] for z in rail['portals'] for sx in (-1, 1)] + [st['kiosk'] for st in mover['stations'] + rail['stations']]
json.dump(pill, open('/home/claude/cyber/outbk/transit_spots.json', 'w'))
print('mover path', len(mover['path']), 'pillars', len(mover['pillars']), 'rail portals', len(rail['portals']))
