"""Validate Brickell against existing OSM ids/projection, without importing old rendering."""
import json,pathlib,math,hashlib,subprocess
from shapely.geometry import shape,Point,LineString
from shapely.prepared import prep
from shapely.strtree import STRtree
from pyproj import Transformer,Geod
import networkx as nx
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';d=json.loads((G/'brickell/runtime.json').read_text());source=json.loads((G/'brickell/source-inventory.json').read_text());inv={b['n']:b for b in source['buildings']};manifest=json.loads((G/'manifest.json').read_text());fwd=Transformer.from_crs('EPSG:4326',manifest['crs'],always_xy=True);back=Transformer.from_crs(manifest['crs'],'EPSG:4326',always_xy=True)
def point(lon,lat):x,y=fwd.transform(lon,lat);return Point(x,-y)
land=prep(shape(d['land']));road=prep(shape(d['roadSurface']));assert land.covers(point(-80.1845,25.767)), 'Brickell Key omitted';assert not land.covers(point(-80.180,25.767)), 'Bay incorrectly filled';assert land.covers(point(-80.193,25.763)), 'Mainland omitted'
assert len(d['placements'])==len(inv)==35;assert {q['n'] for q in d['placements']}==set(inv)
skyline=json.loads((G/'brickell/skyline-assets.json').read_text());inv.update({q['n']:q for q in skyline['assets']});assert len(d['backgroundPlacements'])==len(skyline['assets'])==71;assert not skyline['heldParts'];assert not land.covers(point(-80.1916903,25.7703146)),'Miami River filled';assert shape(d['riverWater']).covers(point(-80.1916903,25.7703146)),'River outline missing';all_models=d['placements']+d['backgroundPlacements']+d.get('infillPlacements',[]);polys=[]
for q in all_models:
 b=inv[q['n']];assert q['scale']==1 and q['width']==b['width'] and q['depth']==b['depth'];foot=shape(q['footprint']);assert abs(foot.area-q['clearanceWidth']*q['clearanceDepth'])<.001;assert land.covers(foot) and not road.intersects(foot),'Building overlaps water/road';assert q['streetFacing']>.65;polys.append(foot)
tree=STRtree(polys)
for i,poly in enumerate(polys):
 for j in tree.query(poly):
  if int(j)>i:assert poly.intersection(polys[int(j)]).area<.001,'Buildings overlap'
assert all(q['n']!=1 and 'HOSPITAL' not in inv[q['n']]['name'] for q in d.get('infillPlacements',[]))
measured={int(m['source'].split(':')[1]):m['sourceGeometryBounds'] for m in json.loads((G/'migration/cyberpunk-city-inventory.json').read_text())['measuredOriginalModelGeometry']}
for q in all_models:
 bounds=measured[q['n']] if isinstance(q['n'],int) else inv[q['n']]['modelBounds'];lo=bounds['min'];hi=bounds['max'];assert min(lo[0]+q['clearanceWidth']/2,lo[2]+q['clearanceDepth']/2,q['clearanceWidth']/2-hi[0],q['clearanceDepth']/2-hi[2])>=-.02,'Actual model exceeds fit bounds'
assert len(d['lotStatus'])==len({q['id'] for q in d['lotStatus']});assert sum(q['status'] in {'original-building','existing-asset-instance'} for q in d['lotStatus'])==len(all_models)
names={r.get('name') for r in d['roads']}
for name in ['Brickell Avenue','South Miami Avenue','Southwest 8th Street','Southwest 7th Street','Southeast 8th Street','Southeast 12th Street','Brickell Key Drive']:assert name in names,'Missing '+name
bridges=[r for r in d['roads'] if r.get('bridge') and 'Brickell Key' in (r.get('name') or '')];assert bridges,'Missing Brickell Key bridge'
# Use the destination's node-id/layer-aware network. Never node intersections by rounded world positions.
net=json.loads((G/'network.json').read_text());graph=nx.Graph()
for u,v,length,layer,way in net['edges']:graph.add_edge(u,v,weight=length,layer=layer,way=way)
main=max(nx.connected_components(graph),key=len);target=point(-80.1845,25.767);start=min(main,key=lambda n:math.dist(net['nodes'][n][:2],d['spawn']));end=min(main,key=lambda n:math.dist(net['nodes'][n][:2],[target.x,target.y]));route=nx.shortest_path(graph,start,end,weight='weight');coords=[net['nodes'][n][:2] for n in route];assert math.dist(coords[-1],[target.x,target.y])<120;assert any(graph[a][b]['way'] in {r['id'] for r in bridges} for a,b in zip(route,route[1:])),'Route misses actual bridge';length=sum(graph[a][b]['weight'] for a,b in zip(route,route[1:]))
# Route is computed in memory: validation must not regenerate tracked geographic data.
recorded=json.loads((G/'brickell/brickell-key-route.json').read_text());assert abs(recorded['lengthM']-length)<.11,'Recorded bridge route length drifted';assert recorded['nodeIds']==route,'Recorded bridge route differs from source graph'
runtime=json.loads((G/'brickell/runtime.json').read_text());floor=shape(runtime['land']).union(shape(runtime['roadSurface'])).union(shape(runtime['sidewalkSurface'])).buffer(1e-6)
for a,b in zip(coords,coords[1:]):
 line=LineString([a,b])
 for i in range(math.ceil(line.length)+1):
  assert floor.covers(line.interpolate(min(i,line.length))), 'Missing rendered floor along Brickell Key route'
# Source models and material definitions must remain byte-identical to the pre-migration inventory.
asset_inventory=json.loads((G/'migration/cyberpunk-city-inventory.json').read_text())
for asset in asset_inventory['assets']:assert hashlib.sha256((R/asset['file']).read_bytes()).hexdigest()==asset['sha256'],asset['file']+' changed'
supp=json.loads((G/'supplements/brickell-key-osm.json').read_text());base=json.loads((G/'cache/miami_osm_overpass.json').read_text());base_ids={(e['type'],e['id']) for e in base['elements']};assert len(supp['elements'])==62 and all((e['type'],e['id'])not in base_ids for e in supp['elements'])
props=json.loads((G/'brickell/street-props.json').read_text());assert len(props['placements'])==len(props['owners']) and not props['unassigned'];assert all(q['scale']==1 and land.covers(shape(q['footprint'])) for q in props['placements']);assert hashlib.sha256((R/props['sourceAsset']).read_bytes()).hexdigest()==props['sourceSHA256']
# Projection round trip and ground-distance check, independent of the old game's world frame.
a=(-80.195,25.765);b=(-80.1845,25.767);pa=point(*a);pb=point(*b);lon,lat=back.transform(pb.x,-pb.y);assert abs(lon-b[0])<1e-9 and abs(lat-b[1])<1e-9;distance=Geod(ellps='WGS84').inv(*a,*b)[2];assert abs(pa.distance(pb)-distance)<.1
print(f'PASS: 35 originals + 71 original skyline models + {len(d["infillPlacements"])} reused model instances; no road/water/building overlaps; all named streets; Brickell Key land and actual bridge route ({length:.0f}m); {len(props["placements"])} original props; protected asset hashes; metre projection.')
