#!/usr/bin/env python3
"""Locate flood works along the exterior bay edge of the existing terrain."""
from collections import Counter
from functools import lru_cache
from math import floor, hypot
from pathlib import Path
import json
import struct

CITY = Path(__file__).resolve().parents[1] / "Assets/StreamingAssets/City"
WORLD = json.loads((CITY / "world.json").read_text())
CELL = WORLD["cellSize"]


@lru_cache(maxsize=30)
def layers(x, z):
    path = CITY / "cells" / f"{x}_{z}.bin"
    if not path.exists():
        return {}
    data = path.read_bytes()
    count, = struct.unpack_from("<H", data, 4)
    offset = 6
    result = {}
    for _ in range(count):
        kind, _, lines, v, i = struct.unpack_from("<BBBII", data, offset)
        p = offset + 11
        index = p + v * 28
        offset = index + i * 4
        if lines or kind > 4:
            continue
        points = [(round(a, 3), round(b, 3)) for a, _, b in struct.iter_unpack("<fff", data[p:p + v * 12])]
        values = result.setdefault(kind, [])
        for a, b, c in struct.iter_unpack("<III", data[index:offset]):
            t = (points[a], points[b], points[c])
            xs, zs = zip(*t)
            values.append((min(xs), min(zs), max(xs), max(zs), t))
    return result


def contains(x, z, kind):
    for cx in {floor((x - .01) / CELL), floor((x + .01) / CELL)}:
        for cz in {floor((-z - .01) / CELL), floor((-z + .01) / CELL)}:
            for x0, z0, x1, z1, tri in layers(cx, cz).get(kind, ()):
                if x < x0 or x > x1 or z < z0 or z > z1:
                    continue
                signs = [(b[0] - a[0]) * (z - a[1]) - (b[1] - a[1]) * (x - a[0])
                         for a, b in zip(tri, tri[1:] + tri[:1])]
                if min(signs) >= -0.00001 or max(signs) <= 0.00001:
                    return True
    return False


def zone(x, z):
    for t in WORLD["territories"]:
        points = list(zip(t["ring"][::2], t["ring"][1::2]))
        hit = False
        for (ax, az), (bx, bz) in zip(points, points[1:] + points[:1]):
            if (az > z) != (bz > z) and x < (bx - ax) * (z - az) / (bz - az) + ax:
                hit = not hit
        if hit:
            return t["zone"]
    return 0


def segment_gap(x, z, a, b):
    dx, dz = b[0] - a[0], b[1] - a[1]
    length2 = dx * dx + dz * dz
    t = max(0, min(1, ((x - a[0]) * dx + (z - a[1]) * dz) / length2)) if length2 > 0 else 0
    return hypot(x - a[0] - dx * t, z - a[1] - dz * t)


def main():
    boundary = Counter()
    for cell in WORLD["cells"]:
        if not 11 <= cell["x"] <= 15 or not -12 <= cell["z"] <= 7:
            continue
        for _, _, _, _, points in layers(cell["x"], cell["z"]).get(2, ()):
            for a, b in zip(points, points[1:] + points[:1]):
                boundary[tuple(sorted((a, b)))] += 1

    crossings = []
    for road in WORLD["roads"]:
        if not road.get("bridge") and road.get("highway") not in ("primary", "secondary", "trunk", "motorway"):
            continue
        points = list(zip(road["pts"][::2], road["pts"][1::2]))
        clearance = (road.get("width") or 8) / 2 + (23 if road.get("bridge") else 8)
        for a, b in zip(points, points[1:]):
            if max(a[0], b[0]) > 2900 and min(a[0], b[0]) < 4000:
                crossings.append((a, b, clearance))

    output = []
    for (a, b), count in boundary.items():
        distance = hypot(b[0] - a[0], b[1] - a[1])
        if count != 1 or distance < 6:
            continue
        steps = max(1, round(distance / 20))
        for i in range(steps):
            length = distance / steps
            u = (i + 0.5) / steps
            x = a[0] + u * (b[0] - a[0])
            z = a[1] + u * (b[1] - a[1])
            if not 3000 < x < 3700 or not -1600 < z < 2780 or hypot(x - 3148, z - 541) < 155:
                continue
            nx, nz = (b[1] - a[1]) / distance, (a[0] - b[0]) / distance
            if nx < 0:
                nx, nz = -nx, -nz
            if nx < 0.26 or not contains(x + nx * 3, z + nz * 3, 0):
                continue
            land_x, land_z = x - nx * 4, z - nz * 4
            if not contains(land_x, land_z, 2) or zone(land_x, land_z) not in (1, 2, 4):
                continue
            # The face is on the wet side. Local streets, the tidal river and every
            # bridge approach are retained as exclusion gaps.
            blocked = False
            for s in (-0.47, 0, 0.47):
                qx, qz = x + s * length * -nz, z + s * length * nx
                if any(contains(qx + nx * d, qz + nz * d, k) for d in (1.0, 6.0, 10.0) for k in (1, 3, 4)):
                    blocked = True
                    break
                if any(segment_gap(qx, qz, edgeA, edgeB) < r for edgeA, edgeB, r in crossings
                       if min(edgeA[0], edgeB[0]) - r < qx < max(edgeA[0], edgeB[0]) + r
                       and min(edgeA[1], edgeB[1]) - r < qz < max(edgeA[1], edgeB[1]) + r):
                    blocked = True
                    break
            if blocked:
                continue
            output.append(dict(x=round(x, 3), z=round(z, 3), nx=round(nx, 5), nz=round(nz, 5),
                               length=round(length, 3), facility=False))

    output.sort(key=lambda p: (p["z"], p["x"]))
    choices = []
    for i, s in enumerate(output):
        x, z, nx, nz = s["x"], s["z"], s["nx"], s["nz"]
        if s["length"] < 15 or nx < 0.82:
            continue
        if all(contains(x - nx * d + nz * offset, z - nz * d - nx * offset, 2)
               and not any(contains(x - nx * d + nz * offset, z - nz * d - nx * offset, kind) for kind in (3, 4))
               for d in (2, 6, 10, 14) for offset in (-5, 0, 5)):
            choices.append((abs(z - 1100), i))
    if choices:
        output[min(choices)[1]]["facility"] = True
    (CITY / "flood-defense.json").write_text(json.dumps({"segments": output}, separators=(",", ":")) + "\n")
    print(f"{len(output)} shoreline sections, {sum(s['length'] for s in output):.0f} metres, {bool(choices)} walk-in access sites")


if __name__ == "__main__":
    main()
