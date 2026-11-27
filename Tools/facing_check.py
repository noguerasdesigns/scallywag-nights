"""Reports, for each skinned glTF character, whether its mesh faces the same way as its skeleton.

The skeleton's front is taken from its hips (glTF is right-handed: front = up x (right hip - left hip)).
The mesh's front is judged from the seat: skin weighted mainly to the hips bone bulges behind the hip joint
(the buttocks) on a body that faces forward. Usage: python3 facing_check.py file.glb [...]
"""
import json
import struct
import sys

import numpy as np


def load(path):
    d = open(path, "rb").read()
    n = struct.unpack("<I", d[12:16])[0]
    j = json.loads(d[20:20 + n])
    b = d[20 + n + 8:]
    return j, b


def acc(j, b, i):
    a = j["accessors"][i]
    bv = j["bufferViews"][a["bufferView"]]
    off = bv.get("byteOffset", 0) + a.get("byteOffset", 0)
    ct = {5126: np.float32, 5123: np.uint16, 5121: np.uint8, 5125: np.uint32, 5122: np.int16, 5120: np.int8}[a["componentType"]]
    k = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}[a["type"]]
    isz = np.dtype(ct).itemsize
    stride = bv.get("byteStride", k * isz)
    if stride == k * isz:
        out = np.frombuffer(b, dtype=ct, count=a["count"] * k, offset=off).reshape(a["count"], k)
    else:
        raw = np.frombuffer(b, dtype=np.uint8, count=stride * a["count"], offset=off).reshape(a["count"], stride)
        out = raw[:, :k * isz].copy().view(ct).reshape(a["count"], k)
    if a.get("normalized"):
        out = out.astype(np.float32) / np.iinfo(ct).max
    return out


def check(path):
    j, b = load(path)
    if not j.get("skins"):
        return "no skin"
    sk = j["skins"][0]
    names = [j["nodes"][i]["name"].split(":")[-1] for i in sk["joints"]]
    ib = acc(j, b, sk["inverseBindMatrices"]).reshape(-1, 4, 4).transpose(0, 2, 1)
    jp = [np.linalg.pinv(m.astype(np.float64))[:3, 3] for m in ib]

    def find(*cands):
        for c in cands:
            for i, n in enumerate(names):
                if n.lower() == c.lower():
                    return i
        return -1

    hips = find("Hips", "pelvis")
    lh, rh = find("LeftUpLeg", "LeftUpperLeg", "thigh_l"), find("RightUpLeg", "RightUpperLeg", "thigh_r")
    lf, rf = find("LeftFoot", "foot_l"), find("RightFoot", "foot_r")
    head = find("Head", "head")
    if min(hips, lh, rh, head) < 0:
        return "bones not found " + str(names[:8])
    up = jp[head] - jp[hips]
    up /= np.linalg.norm(up)
    right = jp[rh] - jp[lh]
    right -= up * np.dot(right, up)
    right /= np.linalg.norm(right)
    front = np.cross(up, right)
    seats, soles = [], []
    for m in j["meshes"]:
        for p in m["primitives"]:
            at = p["attributes"]
            if "JOINTS_0" not in at:
                continue
            P = acc(j, b, at["POSITION"]).astype(np.float64)
            J = acc(j, b, at["JOINTS_0"])
            W = acc(j, b, at["WEIGHTS_0"]).astype(np.float64)
            top = J[np.arange(len(J)), W.argmax(1)]
            sel = (top == hips) & (W.max(1) > .6)
            if sel.sum():
                seats.append(P[sel] - jp[hips])
            h = P @ up
            low = h < h.min() + .04
            for f in (lf, rf):
                if f < 0:
                    continue
                near = low & (np.abs((P - jp[f]) @ right) < .12)
                if near.sum():
                    soles.append(P[near] - jp[f])
    out = []
    seat = sole = 0.0
    if seats:
        sv = np.concatenate(seats).mean(0); seat = float(np.dot(sv - up * np.dot(sv, up), front))
        out.append(f"seat {seat:+.3f}")
    if soles:
        so = np.concatenate(soles).mean(0); sole = float(np.dot(so - up * np.dot(so, up), front))
        out.append(f"sole {sole:+.3f}")
    # backward: the seat in front of the hips and/or the feet behind the ankles
    score = seat - sole
    verdict = "BACKWARD" if score > .03 else "ok" if score < -.03 else "unsure"
    return verdict + " (" + ", ".join(out) + ")"


if __name__ == "__main__":
    for f in sys.argv[1:]:
        try:
            print(f.split("/")[-1], check(f))
        except Exception as e:  # report and carry on
            print(f.split("/")[-1], "error", e)
