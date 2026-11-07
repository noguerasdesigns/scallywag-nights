"""Validate source identity, geographic placement, scale, and continuous road access."""
import json,pathlib,math,hashlib
from shapely.geometry import shape,Point,LineString,Polygon
from shapely.ops import unary_union
import networkx as nx
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';d=json.loads((G/'brickell/runtime.json').read_text());inv=json.loads((G/'brickell/source-inventory.json').read_text());p=json.loads((G/'portmiami/runtime.json').read_text());assert len(d['placements'])==len(inv['buildings'])==35
assert {q['n'] for q in d['placements']}=={b['n'] for b in inv['buildings']}
polys=[]
for q in d['placements']:
 b=next(b for b in inv['buildings'] if b['n']==q['n']);assert q['scale']==1 and q['width']==b['width'] and q['depth']==b['depth'];foot=shape(q['footprint']);assert abs(foot.area-b['width']*b['depth'])<.001;assert all(foot.intersection(other).area<.001 for other in polys);polys.append(foot);assert q['streetFacing']>.5
surface=shape(d['roadSurface']);parts=list(surface.geoms) if surface.geom_type=='MultiPolygon' else [surface];assert any(q.buffer(.1).covers(Point(d['spawn'])) and q.buffer(.1).covers(Point(p['spawn'])) for q in parts),'Disconnected Brickell/Port road surfaces'
# Build a QA walking path along real OSM centerlines, rather than an invented shortcut.
lines=unary_union([LineString(r['pts']) for r in d['roads']]);graph=nx.Graph()
for line in lines.geoms:
 pts=list(line.coords)
 for a,b in zip(pts,pts[1:]):
  a=tuple(round(v,2) for v in a);b=tuple(round(v,2) for v in b)
  if a!=b:graph.add_edge(a,b,weight=math.dist(a,b))
# Some source chunks differ by centimetres at seams: merge only existing endpoints within 15cm.
from shapely.strtree import STRtree
nodes=list(graph);points=[Point(q) for q in nodes];tree=STRtree(points)
for i,pt in enumerate(points):
 for j in tree.query(pt.buffer(.15)):
  if i<int(j) and pt.distance(points[int(j)])<.15:graph.add_edge(nodes[i],nodes[int(j)],weight=pt.distance(points[int(j)]))
start=min(nodes,key=lambda q:math.dist(q,d['spawn']));end=min(nodes,key=lambda q:math.dist(q,p['spawn']));route=nx.shortest_path(graph,start,end,weight='weight');distance=sum(math.dist(a,b) for a,b in zip(route,route[1:]));from shapely.prepared import prep
covered=prep(surface.buffer(.15));assert all(covered.covers(Point(q)) for q in route)
(G/'brickell/connection-route.json').write_text(json.dumps({'source':'Existing OSM street centerlines','points':route,'lengthM':round(distance,1)},separators=(',',':')))
print(f'PASS: 35 identities preserved; unit scale; no building overlaps; doors face real streets; continuous OSM route to PortMiami: {distance:.0f}m.')
