#!/usr/bin/env python3
"""Build the submerged South Beach district from overlapping OSM API 0.6 XML extracts.

Requires Shapely 2.1. Usage: python Converter/build-south-beach.py /path/to/osm-tiles
The source extracts can be reproduced using the bounding boxes in docs/SOUTH_BEACH_DATA.md.
"""
import hashlib
import json
import math
import struct
import sys
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path

from shapely import constrained_delaunay_triangles, make_valid, union_all
from shapely.geometry import LineString, Point, Polygon, box
from shapely.geometry.polygon import orient
from shapely.ops import nearest_points, polygonize

LON, LAT = -80.1320, 25.782
EAST, NORTH = 111319.49 * math.cos(math.radians(LAT)), 110779.4
STEP = 250
OUT = Path(__file__).resolve().parents[1] / "Assets/StreamingAssets/SouthBeach"


def project(lon, lat):
    return round((lon-LON)*EAST, 3), round((lat-LAT)*NORTH, 3)


def polygons(geom):
    if geom.geom_type == "Polygon" and not geom.is_empty:
        yield geom
    elif hasattr(geom, "geoms"):
        for part in geom.geoms:
            yield from polygons(part)


def lines(geom):
    if geom.geom_type == "LineString" and geom.length > 1:
        yield geom
    elif hasattr(geom, "geoms"):
        for part in geom.geoms:
            yield from lines(part)


def tiles(geom):
    x0, z0, x1, z1 = geom.bounds
    for x in range(math.floor(x0/STEP), math.floor(x1/STEP)+1):
        for z in range(math.floor(-z1/STEP), math.floor(-z0/STEP)+1):
            yield (x, z), box(x*STEP, -(z+1)*STEP, (x+1)*STEP, -z*STEP)


class Layer:
    def __init__(self):
        self.pos, self.uv, self.uv2, self.indices = [], [], [], []

    def point(self, x, y, z, u=0., v=0., seed=0., height=0.):
        index = len(self.pos)
        self.pos.append((x,y,z))
        self.uv.append((u,v))
        self.uv2.append((seed,height))
        return index

    def flat(self, geom, y):
        for area in polygons(geom):
            for face in constrained_delaunay_triangles(area).geoms:
                coords = list(orient(face, sign=-1).exterior.coords)[:3]
                self.indices += [self.point(x,y,z,x*.14,z*.14) for x,z in coords]

    def walls(self, area, height, seed):
        for ring in [area.exterior, *area.interiors]:
            pts = list(ring.coords)
            distance = 0.
            for (x,z),(u,v) in zip(pts,pts[1:]):
                length = math.hypot(u-x,v-z)
                if length < .05:
                    continue
                a = self.point(x,.01,z,distance,0,seed,height)
                b = self.point(u,.01,v,distance+length,0,seed,height)
                c = self.point(u,height,v,distance+length,height,seed,height)
                d = self.point(x,height,z,distance,height,seed,height)
                self.indices += [a,c,b,a,d,c]
                distance += length

    def trim(self, area, height):
        # Narrow non-solid cornices on the original footprint. Collision remains on the surveyed wall.
        for (x,z),(u,v) in zip(area.exterior.coords,list(area.exterior.coords)[1:]):
            length = math.hypot(u-x,v-z)
            if length < 2.4:
                continue
            dx, dz = (v-z)*.035/length, (x-u)*.035/length
            for level in (min(height*.46,3.5),height-.22):
                a = self.point(x+dx,level,z+dz)
                b = self.point(u+dx,level,v+dz)
                c = self.point(u+dx,level+.11,v+dz)
                d = self.point(x+dx,level+.11,z+dz)
                self.indices += [a,c,b,a,d,c]

    def binary(self, kind):
        yield struct.pack("<BBBII", kind, 0, 0, len(self.pos), len(self.indices))
        for data, fmt in ((self.pos,"<fff"), (self.uv,"<ff"), (self.uv2,"<ff")):
            yield b"".join(struct.pack(fmt,*values) for values in data)
        yield struct.pack(f"<{len(self.indices)}I",*self.indices)


def load_tiles(directory):
    nodes, ways, relations, provenance, points_of_interest = {}, {}, {}, [], []
    for file in sorted(directory.glob("*.osm")):
        raw = file.read_bytes()
        root = ET.fromstring(raw)
        bounds = root.find("bounds")
        if bounds is None:
            raise ValueError(f"No OSM bounds in {file}")
        provenance.append({"tile":file.name,"sha256":hashlib.sha256(raw).hexdigest(),"bounds":bounds.attrib})
        for n in root.iter("node"):
            at = project(float(n.attrib["lon"]),float(n.attrib["lat"]))
            nodes[n.attrib["id"]] = at
            point_name = n.find("./tag[@k='name']")
            if point_name is not None:
                points_of_interest.append((point_name.attrib["v"],at))
        for w in root.iter("way"):
            ways[w.attrib["id"]] = ([nd.attrib["ref"] for nd in w.iter("nd")],
                                    {tag.attrib["k"]:tag.attrib["v"] for tag in w.iter("tag")})
        for r in root.iter("relation"):
            relations[r.attrib["id"]] = ([m.attrib for m in r.iter("member")],
                                         {tag.attrib["k"]:tag.attrib["v"] for tag in r.iter("tag")})
    if len(provenance) != 12:
        raise ValueError("South Beach requires the full set of 12 bounding-box tiles")
    return nodes, ways, relations, provenance, points_of_interest


def building_height(tags):
    raw = tags.get("height","")
    try:
        if "'" in raw:
            return max(2.5,float(raw.split("'")[0])*.3048), "height"
        if raw.endswith(" ft"):
            return max(2.5,float(raw[:-3])*.3048), "height"
        return max(2.5,float(raw.rstrip("m "))), "height"
    except ValueError:
        try:
            return max(2.5,float(tags["building:levels"])*3.2), "levels"
        except (KeyError,ValueError):
            return (5.5 if tags.get("building") in {"house","bungalow","garage"} else 8.), "estimated"


def main(directory):
    nodes, ways, relations, provenance, points = load_tiles(directory)
    shapes = {key:LineString([nodes[n] for n in refs]) for key,(refs,_) in ways.items()
              if len(refs) >= 2 and all(n in nodes for n in refs)}
    # Use the main island south of the 23rd Street cut, keeping its original traced shoreline.
    region = box(*project(-80.155,25.762),*project(-80.119,25.79975))
    coast = [shape.intersection(region) for key,shape in shapes.items() if ways[key][1].get("natural")=="coastline"]
    coastal_faces = list(polygonize(union_all([region.boundary,*coast])))
    landmark_seed = Point(project(-80.1301,25.781))
    islands = [p for p in coastal_faces if p.covers(landmark_seed)]
    if len(islands) != 1 or islands[0].area < 2_000_000 or islands[0].area > 7_000_000:
        raise ValueError(f"South Beach island did not close: {[p.area for p in islands]}")
    land = islands[0]

    cells = defaultdict(lambda:defaultdict(Layer))
    def surface(geom, kind, height):
        if geom.is_empty:
            return
        for key, tile in tiles(geom):
            part = make_valid(geom.intersection(tile))
            if part.area > .015:
                cells[key][kind].flat(part,height)
    surface(land,2,0)
    surface(region.difference(land),0,-1.8)
    roads, counts = [], Counter()
    widths = {"primary":14,"secondary":11,"tertiary":9,"residential":7,"service":4,
              "unclassified":6,"pedestrian":5,"living_street":6,"footway":2,"cycleway":2.5,"path":1.7}
    buildings, excluded_ways = [], set()
    for key,(members,tags) in relations.items():
        if "building" not in tags:
            continue
        outer = [shapes[m["ref"]] for m in members if m["type"]=="way" and m["role"]=="outer" and m["ref"] in shapes]
        inner = [shapes[m["ref"]] for m in members if m["type"]=="way" and m["role"]=="inner" and m["ref"] in shapes]
        area = list(polygonize(union_all(outer)))
        if area:
            buildings.append(("r"+key,union_all(area).difference(union_all(list(polygonize(union_all(inner))))),tags))
            excluded_ways.update(m["ref"] for m in members if m["role"]=="outer")

    for key,shape in shapes.items():
        _,tags=ways[key]
        kind=tags.get("highway")
        if kind in widths and tags.get("tunnel") not in {"yes","building_passage"}:
            for stroke in lines(shape.intersection(land)):
                pedestrian = kind in {"footway","path","cycleway","pedestrian"}
                surface(stroke.buffer(widths[kind]*.5,cap_style="flat").intersection(land),
                        4 if pedestrian else 3,.051 if pedestrian else .035)
                roads.append({"id":"w"+key,"name":tags.get("name",""),"highway":kind,
                              "pts":[v for pt in stroke.coords for v in pt]})
        if not shape.is_ring:
            continue
        if "building" in tags and key not in excluded_ways and tags["building"]!="no":
            buildings.append(("w"+key,make_valid(Polygon(shape)),tags))
        if tags.get("leisure")=="park" or tags.get("natural")=="beach":
            surface(make_valid(Polygon(shape)).intersection(land),9,.013)
            counts["park/beach areas"]+=1

    for key,geom,tags in buildings:
        height, basis = building_height(tags)
        for area in polygons(make_valid(geom.intersection(land))):
            if area.area < 6:
                continue
            counts["buildings"]+=1
            counts[basis]+=1
            area = orient(area)
            # Assign the intact footprint to its centroid cell, including towers on cell edges.
            centre = area.centroid
            tile = (math.floor(centre.x/STEP),math.floor(-centre.y/STEP))
            cells[tile][6].walls(area,height,1+(int(key[1:])%997)/997)
            cells[tile][7].flat(area,height)
            cells[tile][8].trim(area,height)

    # Arrival is on the source-backed Ocean Drive centerline, a few metres north of 12th Street.
    known = Point(project(-80.12965,25.78278))
    ocean_drive = union_all([LineString(list(zip(r["pts"][::2],r["pts"][1::2])))
                            for r in roads if r["name"]=="Ocean Drive"])
    arrival = nearest_points(ocean_drive,known)[0]
    names = ["Ocean Drive","Collins Avenue","Washington Avenue","Alton Road","Lincoln Road","5th Street","23rd Street",
             "South Pointe Drive","Ocean Court"]
    catalog = {"South Pointe Park":"South Pointe Park", "Lummus Park":"Lummus Park", "Flamingo Park":"Flamingo Park",
               "The Wolfsonian - FIU":"The Wolfsonian–FIU","The Colony Hotel":"Colony Hotel",
               "The Carlyle":"The Carlyle","Versace Mansion":"Versace Mansion",
               "Hotel Breakwater South Beach":"Breakwater Hotel","Cardozo Hotel South Beach":"Cardozo Hotel"}
    named = {}
    def mark(name,x,z):
        if name in catalog and land.covers(Point(x,z)):
            label=catalog[name]
            named[label]={"name":label,"x":x,"z":z}
    for key,shape in shapes.items():
        tags=ways[key][1]
        at=shape.centroid
        mark(tags.get("name"),at.x,at.y)
    for name,(x,z) in points:
        if catalog.get(name) not in named:
            mark(name,x,z)
    if arrival.distance(known) > 120 or len(roads) < 500 or counts["buildings"] < 1200:
        raise ValueError("South Beach data failed coverage checks")
    OUT.mkdir(parents=True,exist_ok=True)
    data_dir=OUT/"cells"
    data_dir.mkdir(exist_ok=True)
    index=[]
    for (x,z),layers in sorted(cells.items()):
        key=f"{x}_{z}"
        emit=[(kind,layer) for kind,layer in sorted(layers.items()) if layer.indices]
        (data_dir/f"{key}.bin").write_bytes(b"SNC1"+struct.pack("<H",len(emit))+
           b"".join(piece for kind,layer in emit for piece in layer.binary(kind)))
        index.append({"key":key,"x":x,"z":z})
    for stale in data_dir.glob("*.bin"):
        if stale.stem not in {entry["key"] for entry in index}:
            stale.unlink()
    metadata={"attribution":"© OpenStreetMap contributors, ODbL 1.0","origin":[LON,LAT],
              "bounds":list(region.bounds),"cellSize":STEP,"cells":index,"roads":roads,
              "landmarks":list(named.values()),"shoreline":[v for point in land.exterior.coords for v in point],
              "arrival":[arrival.x,arrival.y],"counts":dict(counts),"tiles":provenance,
              "namedRoadCoverage":{name:sum(r["name"]==name for r in roads) for name in names}}
    (OUT/"district.json").write_text(json.dumps(metadata,separators=(",",":"),ensure_ascii=False)+"\n")
    print(len(index),"cells",len(roads),"road segments",dict(counts),metadata["namedRoadCoverage"],metadata["arrival"])


if __name__ == "__main__":
    main(Path(sys.argv[1]))
