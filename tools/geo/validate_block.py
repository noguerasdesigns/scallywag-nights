#!/usr/bin/env python3
"""Validate one representative Little Havana block from the imported data.
Finds the city block south-west of SW 8th St x SW 15th Ave by polygonising the drivable street centrelines,
then measures: projection round-trip error, planar (game) vs geodesic (WGS84 ellipsoid) lengths of every
block-edge segment and of the block perimeter, footprint areas planar vs geodesic, data completeness of the
buildings and streets on the block, and network connectivity of the four corner intersections.
Read-only by default; --output-dir DIR optionally exports the diagnostic report outside game data."""
import json, math, os, glob, collections, argparse
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument("--output-dir",help="Optional directory for diagnostic exports");args=parser.parse_args()
from pyproj import Transformer, Geod
from shapely.geometry import LineString, Polygon, Point, mapping
from shapely.ops import polygonize, unary_union
HERE = os.path.dirname(os.path.abspath(__file__)); GD = os.path.abspath(os.path.join(HERE, '..', '..', 'geodata'))
M = json.load(open(os.path.join(GD, 'manifest.json'))); NET = json.load(open(os.path.join(GD, 'network.json')))
inv = Transformer.from_crs(M['crs'], 'EPSG:4326', always_xy=True); fwd = Transformer.from_crs('EPSG:4326', M['crs'], always_xy=True)
GEOD = Geod(ellps='WGS84'); C = M['chunk_size']
def gps(x, z): lon, lat = inv.transform(x, -z); return lat, lon
feats = collections.defaultdict(list)
for f in glob.glob(os.path.join(GD, 'chunks', '*.json')):
    i, j = map(int, os.path.basename(f)[2:-5].split('_'))
    if abs(i) <= 2 and abs(j) <= 2:
        d = json.load(open(f))
        for k, v in d.items(): feats[k].extend(v)
DRIVE = {'primary', 'secondary', 'tertiary', 'residential', 'unclassified', 'trunk', 'primary_link', 'secondary_link', 'tertiary_link', 'living_street'}
lines = [LineString(r['pts']) for r in feats['roads'] if r['highway'] in DRIVE and r['layer'] == 0]
# named pedestrian streets bound blocks too (SW 15th Ave is a pedestrian street beside Domino Park between SW 8th and 9th St)
lines += [LineString(r['pts']) for r in feats['paths'] if r['highway'] == 'pedestrian' and r.get('name') and r['layer'] == 0]
polys = list(polygonize(unary_union(lines)))
probe = Point(-45, 45)                                              # south-west of the anchor intersection
block = min((p for p in polys if p.contains(probe)), key=lambda p: p.area, default=None)
assert block is not None, 'no block found'
ring = list(block.exterior.coords)
# 1. projection round trip
rt = []
for x, z in ring:
    lat, lon = gps(x, z); e, n = fwd.transform(lon, lat); rt.append(math.hypot(e - x, -n - z))
# 2. segment lengths planar vs geodesic
segs = []
for (x1, z1), (x2, z2) in zip(ring, ring[1:]):
    a = gps(x1, z1); b = gps(x2, z2); geo = GEOD.inv(a[1], a[0], b[1], b[0])[2]; pl = math.hypot(x2 - x1, z2 - z1)
    segs.append({'planar_m': round(pl, 3), 'geodesic_m': round(geo, 3), 'err_mm': round((pl - geo) * 1000, 2), 'err_ppm': round((pl - geo) / geo * 1e6, 2) if geo > 0 else 0})
per_pl = sum(s['planar_m'] for s in segs); per_geo = sum(s['geodesic_m'] for s in segs)
lonlat = [gps(x, z)[::-1] for x, z in ring]; area_geo = abs(GEOD.polygon_area_perimeter([p[0] for p in lonlat], [p[1] for p in lonlat])[0])
# 3. what is on the block
inb = [b for b in feats['buildings'] if block.buffer(1.0).contains(Point(sum(p[0] for p in b['pts']) / len(b['pts']), sum(p[1] for p in b['pts']) / len(b['pts'])))]
hsrc = collections.Counter(b['h_src'] for b in inb)
edge_roads = [r for r in feats['roads'] if r['highway'] in DRIVE and LineString(r['pts']).distance(block) < 1.0]
edge_ped = [r for r in feats['paths'] if r['highway'] == 'pedestrian' and r.get('name') and LineString(r['pts']).distance(block) < 1.0]
names = sorted({(r.get('name') or 'unnamed') + ' (' + r['highway'] + ')' for r in edge_roads + edge_ped})
rd = collections.Counter();
for r in edge_roads: rd['lanes:' + r['lanes_src']] += 1; rd['width:' + r['width_src']] += 1; rd['maxspeed:' + ('osm' if 'maxspeed' in r else 'missing')] += 1
ctrl = [c for c in feats['controls'] if block.buffer(12).contains(Point(c['x'], c['z']))]
side = [p for p in feats['paths'] if p.get('footway') == 'sidewalk' and LineString(p['pts']).distance(block) < 12]
# 4. connectivity: corner intersections of the block reach each other on the directed network
import networkx as nx
G = nx.DiGraph()
for u, v, L, layer, way in NET['edges']: G.add_edge(u, v, len=L)
corners = []
for x, z in ring[:-1]:
    best = min(NET['nodes'].items(), key=lambda kv: (kv[1][0] - x) ** 2 + (kv[1][1] - z) ** 2)
    if math.hypot(best[1][0] - x, best[1][1] - z) < 2.0 and best[0] in G and best[0] not in corners: corners.append(best[0])
reach = {}
for a in corners:
    for b in corners:
        if a != b:
            try: reach['%s->%s' % (a, b)] = round(nx.shortest_path_length(G, a, b, weight='len'), 1)
            except nx.NetworkXNoPath: reach['%s->%s' % (a, b)] = None
# long-range scale check: straight-line distances from the anchor, planar (game) vs geodesic
far = {}
for nm, (la, lo) in {'Mercy Hospital': (25.74060, -80.21200), 'Brickell City Centre': (25.76700, -80.19350), 'Downtown (Flagler x Miami Ave)': (25.77430, -80.19370), 'Bayfront Park': (25.77530, -80.18610)}.items():
    e, n = fwd.transform(lo, la); pl = math.hypot(e, n); geo = GEOD.inv(M['anchor']['lon'], M['anchor']['lat'], lo, la)[2]
    far[nm] = {'planar_m': round(pl, 3), 'geodesic_m': round(geo, 3), 'err_m': round(pl - geo, 4), 'err_ppm': round((pl - geo) / geo * 1e6, 2)}
rep = {'long_range_scale_check': far, 'block': {'probe_local': [probe.x, probe.y], 'vertices': len(ring) - 1, 'street_names': names, 'centroid_gps': gps(block.centroid.x, block.centroid.y),
                 'area_planar_m2': round(block.area, 2), 'area_geodesic_m2': round(area_geo, 2), 'area_err_ppm': round((block.area - area_geo) / area_geo * 1e6, 2),
                 'perimeter_planar_m': round(per_pl, 3), 'perimeter_geodesic_m': round(per_geo, 3), 'perimeter_err_mm': round((per_pl - per_geo) * 1000, 2)},
       'projection_roundtrip_max_mm': round(max(rt) * 1000, 6), 'segments': segs,
       'buildings_on_block': len(inb), 'building_height_sources': dict(hsrc),
       'edge_streets': len(edge_roads), 'edge_street_attr_sources': dict(rd),
       'traffic_controls_near_block': collections.Counter(c['kind'] for c in ctrl), 'sidewalk_ways_near_block': len(side),
       'corner_nodes': corners, 'corner_to_corner_shortest_path_m': reach,
       'not_verified': ['absolute positional accuracy of OSM itself (needs survey / imagery comparison: use the comparison mode with USGS imagery)',
                        'kerb lines and road widths (OSM has centrelines only; widths approximated)', 'building heights tagged in OSM are taken as-is (Miami-Dade import), not re-measured']}
if args.output_dir:
    os.makedirs(args.output_dir,exist_ok=True)
    json.dump(rep, open(os.path.join(args.output_dir, 'block_report.json'), 'w'), indent=1, default=lambda o: dict(o) if isinstance(o, collections.Counter) else str(o))
gj = {'type': 'FeatureCollection', 'features': [{'type': 'Feature', 'properties': {'kind': 'block'}, 'geometry': {'type': 'Polygon', 'coordinates': [[list(gps(x, z)[::-1]) for x, z in ring]]}}] +
      [{'type': 'Feature', 'properties': {'kind': 'building', 'id': b['id'], 'h': b['h'], 'h_src': b['h_src']}, 'geometry': {'type': 'Polygon', 'coordinates': [[list(gps(x, z)[::-1]) for x, z in b['pts'] + [b['pts'][0]]]]}} for b in inb]}
if args.output_dir:json.dump(gj, open(os.path.join(args.output_dir, 'block.geojson'), 'w'))
print(json.dumps(rep, indent=1, default=lambda o: dict(o) if isinstance(o, collections.Counter) else str(o))[:3500])
