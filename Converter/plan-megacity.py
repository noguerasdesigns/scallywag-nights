#!/usr/bin/env python3
"""Plan rooftop infill from the existing Unity roof mesh. No geographic data is rewritten."""
from collections import Counter, defaultdict
from functools import lru_cache
from hashlib import sha256
from math import atan2, cos, degrees, floor, hypot, radians, sin
from pathlib import Path
import json
import random
import struct

CITY = Path(__file__).resolve().parents[1] / "Assets/StreamingAssets/City"
LIMITS = {1: (100, 40, 120), 2: (85, 30, 100), 3: (48, 5, 11),
          4: (56, 25, 80), 5: (54, 3, 7), 6: (24, 10, 60)}
COMMERCE = {1: 3, 2: 3, 4: 2}
LOW_RISE_CAP = {3: 35.2, 5: 22.4}
FLOOR_HEIGHT = 3.2


def roofs(path):
    data = path.read_bytes()
    assert data[:4] == b"SNC1", path
    layers, = struct.unpack_from("<H", data, 4)
    offset = 6
    groups = defaultdict(list)
    for _ in range(layers):
        kind, zone, lines, vertices, indices = struct.unpack_from("<BBBII", data, offset)
        offset += 11
        pos, uv2, index = offset, offset + vertices * 20, offset + vertices * 28
        offset = index + indices * 4
        if kind != 7 or lines:
            continue
        for a, b, c in struct.iter_unpack("<III", data[index:offset]):
            pts = [struct.unpack_from("<fff", data, pos + i * 12) for i in (a, b, c)]
            seed, height = struct.unpack_from("<ff", data, uv2 + a * 8)
            if seed <= 0 or any(abs(p[1] - height - 0.07) > 0.004 for p in pts):
                continue
            triangle = [(p[0], p[2]) for p in pts]
            if cross(*triangle) > 0.0001 or cross(*triangle) < -0.0001:
                groups[(zone, round(height, 3), seed)].append(triangle)
    return list(groups.items())


@lru_cache(maxsize=18)
def exclusions(cell):
    path = CITY / "cells" / f"{cell}.bin"
    if not path.exists():
        return []
    data = path.read_bytes()
    layers, = struct.unpack_from("<H", data, 4)
    offset = 6
    result = []
    for _ in range(layers):
        kind, _, lines, vertices, indices = struct.unpack_from("<BBBII", data, offset)
        pos = offset + 11
        index = pos + vertices * 28
        offset = index + indices * 4
        if kind not in (0, 1, 3, 4) or lines:
            continue
        points = [(x, z) for x, _, z in struct.iter_unpack("<fff", data[pos:pos + vertices * 12])]
        for a, b, c in struct.iter_unpack("<III", data[index:offset]):
            tri = [points[a], points[b], points[c]]
            xs, zs = zip(*tri)
            result.append((min(xs), min(zs), max(xs), max(zs), tri))
    return result


def clear_ground(b, shape, cell_size):
    _, yaw, hw, hd = shape
    cx, cz = b["x"], b["z"]
    radius = hypot(hw, hd)
    c, s = cos(radians(yaw)), sin(radians(yaw))
    for x in range(floor((cx - radius) / cell_size), floor((cx + radius) / cell_size) + 1):
        for z in range(floor((-cz - radius) / cell_size), floor((-cz + radius) / cell_size) + 1):
            for left, near, right, far, tri in exclusions(f"{x}_{z}"):
                if left > cx + radius or right < cx - radius or near > cz + radius or far < cz - radius:
                    continue
                local = [[((a-cx)*c-(b-cz)*s, (a-cx)*s+(b-cz)*c) for a,b in tri]]
                if coverage(local, hw, hd) > 0.00005:
                    return False
    return True


def cross(a, b, c):
    return (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])


def inside(point, triangles):
    for triangle in triangles:
        signs = [cross(triangle[i - 1], triangle[i], point) for i in range(3)]
        if min(signs) >= -0.00001 or max(signs) <= 0.00001:
            return True
    return False


def clip(poly, axis, edge, side):
    result = []
    for i, end in enumerate(poly):
        start = poly[i - 1]
        u = (start[axis] - edge) * side
        v = (end[axis] - edge) * side
        if (u >= 0) != (v >= 0):
            t = u / (u - v)
            result.append(tuple(a + (b - a) * t for a, b in zip(start, end)))
        if v >= 0:
            result.append(end)
    return result


def coverage(triangles, hw, hd):
    area = 0
    for triangle in triangles:
        poly = triangle
        for axis, edge, side in ((0, -hw, 1), (0, hw, -1), (1, -hd, 1), (1, hd, -1)):
            if not poly:
                break
            poly = clip(poly, axis, edge, side)
        area += abs(sum(p[0] * poly[i-1][1] - p[1] * poly[i-1][0] for i, p in enumerate(poly))) / 2
    return area / (4 * hw * hd)


def fit(building, triangles):
    x, z = building["x"], building["z"]
    edges = sorted(((hypot(a[0] - b[0], a[1] - b[1]),
                     degrees(atan2(b[0] - a[0], b[1] - a[1])) % 90)
                    for tri in triangles for a, b in zip(tri, tri[1:] + tri[:1])), reverse=True)
    best = None
    seen = set()
    for angle in [0] + [angle for _, angle in edges[:8]]:
        yaw = round(angle) % 90
        if yaw in seen:
            continue
        seen.add(yaw)
        c, s = cos(radians(yaw)), sin(radians(yaw))
        local = [[((a - x) * c - (b - z) * s, (a - x) * s + (b - z) * c) for a, b in tri] for tri in triangles]
        vertices = [p for tri in local for p in tri]
        hw = min(max(p[0] for p in vertices), -min(p[0] for p in vertices), 22)
        hd = min(max(p[1] for p in vertices), -min(p[1] for p in vertices), 22)
        # Include a full one metre inset around the proposed volume in the proof.
        for factor in (0.94, 0.84, 0.73, 0.62, 0.5):
            w, d = round(hw * factor - 1, 2), round(hd * factor - 1, 2)
            if min(w, d) < 3.1 or (best and w*d <= best[0]):
                continue
            if abs(coverage(local, w + 1, d + 1) - 1) < 0.00001:
                best = (w*d, yaw, w, d)
                break
    return best


def main():
    source = (CITY / "world.json").read_bytes()
    world = json.loads(source)
    tower = world["tower"]
    protected = [(tower["x"], tower["z"], 220)]
    for landmark in world["landmarks"]:
        protected.append((landmark["x"], landmark["z"], max(50, landmark["width"], landmark["depth"])))
    # The Port police campus also has bespoke, non-parcel facilities around its spawn.
    protected.append((*world["portSpawn"], 190))
    bins = defaultdict(list)
    for b in world["buildings"]:
        x, z, h = b["x"], b["z"], b["h"]
        if b["zone"] not in LIMITS or h < 5 or h + 8 > LOW_RISE_CAP.get(b["zone"], 193):
            continue
        if any(hypot(x - lx, z - lz) < r for lx, lz, r in protected):
            continue
        bins[f"{floor(x / world['cellSize'])}_{floor(-z / world['cellSize'])}"].append(b)
    candidates = defaultdict(list)
    held = Counter()
    for key, records in sorted(bins.items()):
        by_height = defaultdict(list)
        for (zone, height, _), triangles in roofs(CITY / "cells" / f"{key}.bin"):
            by_height[zone, height].append(triangles)
        for b in records:
            matches = [t for t in by_height[b["zone"], round(b["h"], 3)] if inside((b["x"], b["z"]), t)]
            if len(matches) != 1:
                continue
            shape = fit(b, matches[0])
            if shape and clear_ground(b, shape, world["cellSize"]):
                candidates[b["zone"]].append((b, shape, key))
            elif shape:
                held[b["zone"]] += 1

    selected = []
    selected_by_cell = Counter()
    for zone, (limit, low, high) in LIMITS.items():
        choices = []
        for b, (area, yaw, hw, hd), cell in candidates[zone]:
            rng = random.Random(b["id"])
            choices.append((area**0.4 * (rng.random() + 0.55), b, yaw, hw, hd, cell))
        placed, commerce = [], []
        for _, b, yaw, hw, hd, cell in sorted(choices, key=lambda c: -c[0]):
            if len(placed) >= limit:
                break
            if selected_by_cell[cell] >= 7 or any(hypot(b["x"] - t["x"], b["z"] - t["z"]) < hypot(hw, hd) + hypot(t["hw"], t["hd"]) + 4 for t in placed):
                continue
            rng = random.Random(b["id"])
            stories = round(low + (high - low) * rng.random() ** 1.65)
            # Leave a mix of skyline and foreground, including within high-rise districts.
            if rng.random() < 0.19:
                stories = max(7, round(stories * 0.54))
            height = max(b["h"] + (8 if zone in LOW_RISE_CAP else 14), stories * FLOOR_HEIGHT)
            height = min(height, LOW_RISE_CAP.get(zone, height))
            t = dict(id=b["id"], cell=cell, x=b["x"], z=b["z"], baseY=round(b["h"] + 0.07, 3),
                     top=round(height, 2), hw=hw, hd=hd, yaw=yaw, zone=zone, style=rng.randrange(4),
                     seed=rng.randrange(1, 1000000), commerce=0)
            if min(hw, hd) >= 12 and len(commerce) < COMMERCE.get(zone, 0) and b["h"] < 75 and all(hypot(b["x"]-a["x"], b["z"]-a["z"]) > 82 for a in commerce):
                t["commerce"] = 1 + (len(commerce) + zone) % 3
                t["top"] = round(max(b["h"] + 25, min(height, 112 if zone in (1, 2, 4) else 77)), 2)
                commerce.append(t)
            placed.append(t)
            selected_by_cell[cell] += 1
        selected.extend(placed)
        print(f"Zone {zone}: {len(candidates[zone])} buildable roofs, {len(placed)} towers, {len(commerce)} commerce decks, {held[zone]} ground overlaps held")
    # The Empire is an authored site on the west bank parcel beside the original tower.
    empire = dict(id="scallywag-empire", cell="12_-3", x=3095.0, z=540.0, baseY=0.02,
                  top=548.64, hw=10.6, hd=11.0, yaw=0, zone=1, style=1, seed=2099, commerce=4, landmark=True)
    if not clear_ground(empire, (0, 0, empire["hw"] + 0.2, empire["hd"] + 0.2), world["cellSize"]):
        raise ValueError("The Empire protected site intersects a mapped exclusion")
    if any(t["top"] + 20 >= 524 for t in selected):
        raise ValueError("A generated tower exceeds the reserved Scallywag height ranking")
    selected.append(empire)
    hashes = {key: sha256((CITY / "cells" / f"{key}.bin").read_bytes()).hexdigest()
              for key in sorted({tower["cell"] for tower in selected})}
    (CITY / "megacity.json").write_text(json.dumps(dict(worldSha256=sha256(source).hexdigest(),
        cellSha256=[dict(cell=k, hash=v) for k, v in hashes.items()], towers=selected), separators=(",", ":")) + "\n")


if __name__ == "__main__":
    main()
