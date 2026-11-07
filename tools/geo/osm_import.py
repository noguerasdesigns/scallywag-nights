#!/usr/bin/env python3
"""Scallywag Nights - real-world Miami map import (OpenStreetMap -> chunked, georeferenced game data).

Input : an Overpass API JSON export ("out body geom") cached in geo/cache/  (data (c) OpenStreetMap contributors, ODbL 1.0)
Output: geodata/manifest.json, geodata/chunks/c_<i>_<j>.json, geodata/network.json, geodata/report.json

Coordinates
  * CRS: a local Transverse Mercator centred on the anchor (k=1), so 1 game unit = 1 ground metre with < 2 ppm
    scale error inside the study area (UTM 17N would be ~320 ppm off here). The proj string is stored in the manifest.
  * Game axes: x = east (m), z = south (m) (three.js: z = -north), y = up (m). Anchor (0,0) = SW 8th St & SW 15th Ave.
  * Every feature keeps its OSM type/id (stable id "w123" / "r45" / "n67") and its original WGS84 coordinates.

Data honesty
  * Nothing is invented: geometry comes only from OSM. Where an attribute is missing (height, width, lanes, deck
    height), a clearly flagged approximation is used for rendering ("src": "approx:...") and counted in report.json.

Usage: python3 osm_import.py [cache.json] [outdir]
"""
import json, math, os, sys, collections
from pyproj import Transformer, Geod
from shapely.geometry import LineString, Polygon, Point, box
from shapely.ops import polygonize, unary_union
import networkx as nx
from osm_polygons import relation_polygons

SRC = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(__file__), 'cache', 'miami_osm_overpass.json')
OUT = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(__file__), 'geodata')
ANCHOR = (25.765547, -80.215464)          # SW 8th St (Calle Ocho) x SW 15th Ave, Little Havana (approx; refined below from OSM)
CHUNK = 250.0
PROJ = '+proj=tmerc +lat_0={:.6f} +lon_0={:.6f} +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs'
GEOD = Geod(ellps='WGS84')

raw = json.load(open(SRC))
els = list(raw['elements'])
supplements=[];known={(e['type'],e['id']) for e in els}
for filename in sys.argv[3:]:
 supplement=json.load(open(filename));added=0
 for element in supplement['elements']:
  key=(element['type'],element['id'])
  if key not in known:els.append(element);known.add(key);added+=1
 supplements.append({**supplement.get('provenance',{}),'file':os.path.basename(filename),'addedFeatures':added})

nodes_by_id = {}
for e in els:
    if e['type'] == 'node': nodes_by_id[e['id']] = e
# refine the anchor to the actual OSM intersection node of SW 8th Street and SW 15th Avenue if present
def ways_named(sub):
    return [e for e in els if e['type'] == 'way' and sub in (e.get('tags', {}).get('name', '') + '|' + e.get('tags', {}).get('alt_name', ''))]
def shared_node(a_ways, b_ways):
    for a in a_ways:
        sa = dict(zip(a.get('nodes', []), a.get('geometry', [])))
        for b in b_ways:
            for n in b.get('nodes', []):
                if n in sa: return n, sa[n]
    return None, None
anchor_src = 'fallback'
nid, g = shared_node(ways_named('Southwest 8th Street'), ways_named('Southwest 15th Avenue'))
if g: ANCHOR = (g['lat'], g['lon']); anchor_src = 'osm node n%d' % nid
proj = PROJ.format(*ANCHOR)
fwd = Transformer.from_crs('EPSG:4326', proj, always_xy=True)
inv = Transformer.from_crs(proj, 'EPSG:4326', always_xy=True)
def xz(lat, lon):
    e, n = fwd.transform(lon, lat); return (round(e, 3), round(-n, 3))

STUDY_POLYGON=Polygon([xz(25.735,-80.245),xz(25.735,-80.185),xz(25.790,-80.185),xz(25.790,-80.245)])

ROAD_DRIVE = {'motorway', 'motorway_link', 'trunk', 'trunk_link', 'primary', 'primary_link', 'secondary', 'secondary_link', 'tertiary', 'tertiary_link',
              'residential', 'unclassified', 'living_street', 'service', 'road', 'construction'}
ROAD_FOOT = {'footway', 'pedestrian', 'steps', 'path', 'cycleway', 'track', 'corridor'}
DEFAULT_LANES = {'motorway': 3, 'trunk': 3, 'primary': 2, 'secondary': 2, 'tertiary': 2, 'residential': 2, 'unclassified': 2, 'service': 1, 'living_street': 1,
                 'motorway_link': 1, 'trunk_link': 1, 'primary_link': 1, 'secondary_link': 1, 'tertiary_link': 1, 'road': 2, 'construction': 2}
STATS = collections.Counter()
MISSING = collections.defaultdict(list)

def num(v):
    try: return float(str(v).replace('m', '').replace(',', '.').split(';')[0].strip())
    except Exception: return None

def road_attrs(t, sid):
    hw = t.get('highway'); a = {'highway': hw}
    oneway = t.get('oneway'); a['oneway'] = 1 if oneway in ('yes', 'true', '1') or hw in ('motorway', 'motorway_link') or t.get('junction') == 'roundabout' else (-1 if oneway == '-1' else 0)
    lanes = num(t.get('lanes'))
    if lanes: a['lanes'] = lanes; a['lanes_src'] = 'osm'
    else: a['lanes'] = DEFAULT_LANES.get(hw, 1) * (1 if a['oneway'] else 1); a['lanes_src'] = 'approx:highway-class'; STATS['road_lanes_missing'] += 1; MISSING['lanes'].append(sid)
    w = num(t.get('width'))
    if w: a['width'] = w; a['width_src'] = 'osm'
    else: a['width'] = round(a['lanes'] * 3.3 + (0.6 if hw in ('motorway', 'trunk') else 0), 2); a['width_src'] = 'approx:lanes*3.3m'; STATS['road_width_missing'] += 1
    layer = num(t.get('layer')) or 0; bridge = t.get('bridge') not in (None, 'no'); tunnel = t.get('tunnel') not in (None, 'no')
    a['layer'] = int(layer) if layer else (1 if bridge else (-1 if tunnel else 0)); a['bridge'] = bridge; a['tunnel'] = tunnel
    # deck height: OSM rarely carries it; approximate from layer, flagged
    a['deck'] = round(a['layer'] * 6.5, 2) if a['layer'] > 0 else (round(a['layer'] * 6.0, 2) if a['layer'] < 0 else 0.0)
    a['deck_src'] = 'flat' if a['layer'] == 0 else 'approx:layer*6.5m'
    if a['layer'] != 0: STATS['elevated_ways'] += 1
    for k in ('name', 'ref', 'maxspeed', 'surface', 'sidewalk', 'turn:lanes', 'lanes:forward', 'lanes:backward', 'cycleway', 'footway'):
        if k in t: a[k] = t[k]
    if 'maxspeed' not in t and hw in ROAD_DRIVE: STATS['road_maxspeed_missing'] += 1
    return a

def bldg_height(t, sid):
    h = num(t.get('height')); mh = num(t.get('min_height')) or 0.0
    if h: return h, mh, 'osm:height'
    lv = num(t.get('building:levels'))
    if lv: STATS['bldg_height_from_levels'] += 1; return round(lv * 3.2 + (1.0 if lv > 2 else 0), 2), mh, 'approx:levels*3.2m'
    STATS['bldg_height_missing'] += 1; MISSING['height'].append(sid); return 6.0, mh, 'approx:default-6m'

chunks = collections.defaultdict(lambda: {'roads': [], 'paths': [], 'buildings': [], 'water': [], 'parks': [], 'landuse': [], 'transit': [], 'controls': []})
def ck(x, z): return (int(math.floor(x / CHUNK)), int(math.floor(z / CHUNK)))
G = nx.MultiDiGraph()

def geom_of(e): return [(p['lat'], p['lon']) for p in e.get('geometry', []) if p]
for e in els:
    t = e.get('tags', {}); typ = e['type']; sid = typ[0] + str(e['id'])
    if typ == 'node':
        hw = t.get('highway'); pt = t.get('public_transport')
        if hw in ('traffic_signals', 'stop', 'crossing', 'bus_stop', 'give_way') or pt:
            x, z = xz(e['lat'], e['lon']); kind = hw or ('transit:' + pt)
            chunks[ck(x, z)]['controls'].append({'id': sid, 'kind': kind, 'x': x, 'z': z, 'gps': [e['lat'], e['lon']], 'name': t.get('name')}); STATS['controls:' + kind] += 1
        continue
    if typ == 'way':
        g = geom_of(e)
        if len(g) < 2: continue
        P = [xz(a, b) for a, b in g]
        hw = t.get('highway')
        if hw in ROAD_DRIVE or hw in ROAD_FOOT:
            kind = 'roads' if hw in ROAD_DRIVE else 'paths'
            a = road_attrs(t, sid) if kind == 'roads' else {'highway': hw, 'footway': t.get('footway'), 'width': num(t.get('width')) or (2.0 if hw != 'steps' else 1.5),
                                                           'width_src': 'osm' if num(t.get('width')) else 'approx:2m', 'layer': int(num(t.get('layer')) or (1 if t.get('bridge') not in (None, 'no') else 0)),
                                                           'name': t.get('name')}
            if kind == 'paths' and t.get('bridge') not in (None,'no'):a['bridge']=True
            if kind == 'paths' and t.get('tunnel') not in (None,'no'):a['tunnel']=True
            if kind == 'paths': a['deck'] = round(a['layer'] * 6.5, 2) if a['layer'] > 0 else 0.0
            # split into per-chunk pieces (consecutive points in the same chunk), keep the node ids for the network
            ids = e.get('nodes', [None] * len(P)); piece = [0]
            cur = ck(*P[0])
            for i in range(1, len(P)):
                c = ck(*P[i])
                if c != cur:
                    piece.append(i); seg = list(range(piece[0], i + 1))
                    chunks[cur][kind].append({'id': sid, 'pts': [P[j] for j in seg], 'gps': [g[j] for j in seg], **a}); piece = [i]; cur = c
            seg = list(range(piece[0], len(P)))
            if len(seg) >= 2: chunks[cur][kind].append({'id': sid, 'pts': [P[j] for j in seg], 'gps': [g[j] for j in seg], **a})
            STATS[kind + ':' + hw] += 1
            if kind == 'roads':
                for i in range(len(P) - 1):
                    u, v = ids[i], ids[i + 1]; L = GEOD.inv(g[i][1], g[i][0], g[i + 1][1], g[i + 1][0])[2]
                    for nn, p, gg in ((u, P[i], g[i]), (v, P[i + 1], g[i + 1])):
                        if nn not in G: G.add_node(nn, x=p[0], z=p[1], lat=gg[0], lon=gg[1])
                    d = {'way': sid, 'len': round(L, 3), 'planar': round(math.dist(P[i], P[i + 1]), 3), 'layer': a['layer'], 'highway': hw, 'name': a.get('name')}
                    if a['oneway'] >= 0: G.add_edge(u, v, **d)
                    if a['oneway'] <= 0: G.add_edge(v, u, **d)
            continue
        closed = len(P) > 3 and P[0] == P[-1]
        if 'building' in t and closed:
            h, mh, src = bldg_height(t, sid); cx = sum(p[0] for p in P) / len(P); cz = sum(p[1] for p in P) / len(P)
            chunks[ck(cx, cz)]['buildings'].append({'id': sid, 'pts': P[:-1], 'gps0': g[0], 'h': h, 'min_h': mh, 'h_src': src, 'levels': num(t.get('building:levels')), 'kind': t.get('building'), 'name': t.get('name')})
            STATS['buildings'] += 1; continue
        nat = t.get('natural'); ww = t.get('waterway'); le = t.get('leisure'); lu = t.get('landuse'); rw = t.get('railway')
        if (nat == 'water' and closed) or ww:
            chunks[ck(*P[len(P) // 2])]['water'].append({'id': sid, 'pts': P, 'closed': closed, 'kind': ww or nat, 'name': t.get('name'), 'width': num(t.get('width'))}); STATS['water'] += 1; continue
        if nat == 'coastline':
            chunks[ck(*P[len(P) // 2])]['water'].append({'id': sid, 'pts': P, 'closed': False, 'kind': 'coastline'}); STATS['coastline'] += 1; continue
        if le and closed:
            chunks[ck(*P[0])]['parks'].append({'id': sid, 'pts': P[:-1], 'kind': le, 'name': t.get('name')}); STATS['parks'] += 1; continue
        if lu and closed:
            chunks[ck(*P[0])]['landuse'].append({'id': sid, 'pts': P[:-1], 'kind': lu, 'name': t.get('name')}); STATS['landuse'] += 1; continue
        if rw:
            a = {'kind': rw, 'name': t.get('name'), 'layer': int(num(t.get('layer')) or (1 if t.get('bridge') not in (None, 'no') else 0))}
            a['deck'] = round(a['layer'] * 6.5, 2) if a['layer'] > 0 else 0.0
            chunks[ck(*P[len(P) // 2])]['transit'].append({'id': sid, 'pts': P, 'gps': g, **a}); STATS['transit:' + rw] += 1; continue
    if typ == 'relation' and (t.get('natural')=='water' or 'building' in t):
        geometry=relation_polygons(e,xz)
        if t.get('natural')=='water':geometry=geometry.intersection(STUDY_POLYGON)
        if geometry.is_empty:STATS['incomplete_polygon_relations_held']+=1;continue
        polygons=[geometry] if geometry.geom_type=='Polygon' else list(geometry.geoms)
        for k,polygon in enumerate(polygons):
            P=list(polygon.exterior.coords);holes=[list(r.coords) for r in polygon.interiors];cx,cz=polygon.centroid.coords[0];id=sid+('.%d'%k if k else '')
            if t.get('natural')=='water':
                x0,z0,x1,z1=polygon.bounds
                for ix in range(math.floor(x0/CHUNK),math.floor(x1/CHUNK)+1):
                    for iz in range(math.floor(z0/CHUNK),math.floor(z1/CHUNK)+1):
                        clipped=polygon.intersection(box(ix*CHUNK,iz*CHUNK,(ix+1)*CHUNK,(iz+1)*CHUNK))
                        fragments=[clipped] if clipped.geom_type=='Polygon' else list(clipped.geoms) if clipped.geom_type=='MultiPolygon' else []
                        for fragment in fragments:
                            if fragment.is_empty or fragment.area<.001:continue
                            chunks[ix,iz]['water'].append({'id':id,'pts':list(fragment.exterior.coords),'holes':[list(r.coords)for r in fragment.interiors],'closed':True,'kind':t.get('water','water'),'name':t.get('name'),'geometry_src':'osm:multipolygon'})
                STATS['water']+=1
            else:
                h,mh,src=bldg_height(t,id);chunks[ck(cx,cz)]['buildings'].append({'id':id,'pts':P[:-1],'holes':holes,'h':h,'min_h':mh,'h_src':src,'kind':t.get('building'),'name':t.get('name'),'geometry_src':'osm:multipolygon'});STATS['buildings']+=1

# ---------------- network tests ----------------
und = nx.Graph(G)
comps = sorted(nx.connected_components(und), key=len, reverse=True)
scc = sorted(nx.strongly_connected_components(G), key=len, reverse=True)
# false-intersection check: edges that cross geometrically without sharing a node are fine only if their layers differ
from shapely.strtree import STRtree
segs, meta = [], []
for u, v, d in G.edges(data=True):
    if u < v or not G.has_edge(v, u):
        a, b = G.nodes[u], G.nodes[v]; segs.append(LineString([(a['x'], a['z']), (b['x'], b['z'])])); meta.append((u, v, d['layer']))
tree = STRtree(segs); same_layer_cross = 0; diff_layer_cross = 0; examples = []
for i, s in enumerate(segs):
    for j in tree.query(s):
        if j <= i: continue
        u1, v1, l1 = meta[i]; u2, v2, l2 = meta[j]
        if len({u1, v1, u2, v2}) < 4: continue
        if s.crosses(segs[j]):
            if l1 == l2: same_layer_cross += 1; examples.append([u1, v1, u2, v2]) if len(examples) < 20 else None
            else: diff_layer_cross += 1
# ---------------- write ----------------
os.makedirs(os.path.join(OUT, 'chunks'), exist_ok=True)
index = {}
for (i, j), c in chunks.items():
    fn = 'c_%d_%d.json' % (i, j); json.dump(c, open(os.path.join(OUT, 'chunks', fn), 'w'), separators=(',', ':'))
    index['%d,%d' % (i, j)] = {k: len(v) for k, v in c.items()}
net = {'nodes': {str(n): [d['x'], d['z'], d['lat'], d['lon']] for n, d in G.nodes(data=True)},
       'edges': [[str(u), str(v), d['len'], d['layer'], d['way']] for u, v, d in G.edges(data=True)]}
json.dump(net, open(os.path.join(OUT, 'network.json'), 'w'), separators=(',', ':'))
lat0, lon0, lat1, lon1 = 25.735, -80.245, 25.790, -80.185
manifest = {'name': 'Scallywag Nights - Miami real-world map', 'crs': proj, 'units': 'metre', 'axes': 'x=east, z=south (three.js z = -north), y=up',
            'anchor': {'lat': ANCHOR[0], 'lon': ANCHOR[1], 'source': anchor_src, 'label': 'SW 8th St x SW 15th Ave'},
            'bbox_wgs84': [lat0, lon0, lat1, lon1], 'bbox_local': [list(xz(lat0, lon0)), list(xz(lat1, lon1))], 'chunk_size': CHUNK, 'chunks': index,
            'source': {'name': 'OpenStreetMap via Overpass API', 'osm_base': raw.get('osm3s', {}).get('timestamp_osm_base'), 'license': 'ODbL 1.0',
                       'attribution': '© OpenStreetMap contributors', 'url': 'https://www.openstreetmap.org/copyright', 'file': os.path.basename(SRC)}}
manifest['supplements']=supplements
json.dump(manifest, open(os.path.join(OUT, 'manifest.json'), 'w'), indent=1)
nb = STATS['buildings']
report = {'counts': dict(STATS), 'buildings': nb,
          'missing': {'building_height_pct': round(100 * STATS['bldg_height_missing'] / max(1, nb), 2), 'building_height_from_levels_pct': round(100 * STATS['bldg_height_from_levels'] / max(1, nb), 2),
                      'road_width_pct': round(100 * STATS['road_width_missing'] / max(1, sum(v for k, v in STATS.items() if k.startswith('roads:'))), 2),
                      'road_lanes_pct': round(100 * STATS['road_lanes_missing'] / max(1, sum(v for k, v in STATS.items() if k.startswith('roads:'))), 2),
                      'elevated_deck_height': 'all approximated from OSM layer (6.5 m per layer); no deck elevations in OSM',
                      'sea_polygon': 'coastline ways imported as lines; open-water polygon not yet derived'},
          'network': {'nodes': G.number_of_nodes(), 'directed_edges': G.number_of_edges(), 'components': len(comps), 'largest_component_pct': round(100 * len(comps[0]) / G.number_of_nodes(), 2),
                      'strong_components': len(scc), 'largest_strong_pct': round(100 * len(scc[0]) / G.number_of_nodes(), 2),
                      'same_layer_crossings_without_shared_node': same_layer_cross, 'cross_layer_crossings (overpasses, correct)': diff_layer_cross, 'same_layer_examples': examples[:10]}}
json.dump(report, open(os.path.join(OUT, 'report.json'), 'w'), indent=1)
print(json.dumps({'anchor': manifest['anchor'], 'chunks': len(index), 'report': report}, indent=1)[:3000])
