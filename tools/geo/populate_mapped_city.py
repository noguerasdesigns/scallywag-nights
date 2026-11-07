"""Fill only mapped building footprints, preserving existing architecture and open space."""
import json,pathlib,math,hashlib,collections
from shapely.geometry import Polygon,LineString,Point,box,shape,mapping
from shapely.ops import unary_union,substring
from shapely.strtree import STRtree
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';out=G/'density';out.mkdir(exist_ok=True)
r=json.loads((G/'brickell/runtime.json').read_text());port=json.loads((G/'portmiami/runtime.json').read_text());port_source=json.loads((G/'portmiami/layout.json').read_text());port_ids={q['id'] for q in port['buildingPlacements']};land=shape(r['land']);roads=shape(r['roadSurface']);existing=unary_union([shape(b['footprint']) for b in r['buildingPlacements'] if not b.get('generated') and b['id'] not in port_ids]);tower=r['tower'];reserved=[box(tower['x']-25,tower['z']-40,tower['x']+65,tower['z']+60)];reserved += [box(p['x']-11,p['z']-11,p['x']+11,p['z']+11) for p in json.loads((G/'scallywag-helipads.json').read_text())['stops']]
props=json.loads((G/'brickell/street-props.json').read_text())['placements'];obstacles=unary_union([existing.buffer(.5),roads.buffer(1.4),*reserved,*[shape(p['footprint']).buffer(.3) for p in props]])
features={}
for f in sorted((G/'chunks').glob('*.json')):
 for b in json.loads(f.read_text())['buildings']:
  if len(b['pts'])>=3:features[b['id']]=b
for b in port_source['buildingFootprints']:
 tags=b.get('tags',{})
 try:height=float(str(tags.get('height','')).split()[0])
 except (ValueError,IndexError):
  try:height=float(tags.get('building:levels',3))*3.5
  except ValueError:height=10.5
 features.setdefault(b['id'],{'id':b['id'],'pts':b['points'],'h':height,'kind':tags.get('building'),'name':tags.get('name'),'port':True})
occupied=[];tree=None;pending=[];chunks=collections.defaultdict(list);report=[]
for id,b in sorted(features.items()):
 if id==tower.get('lot'):
  report.append({'id':id,'status':'private-landmark'});continue
 poly=Polygon(b['pts'],b.get('holes',[])).buffer(0)
 if not poly.intersects(land):continue
 if existing.intersects(poly) and existing.intersection(poly).area>=poly.area*.35:
  report.append({'id':id,'status':'existing-architecture'});continue
 build=poly.intersection(land).difference(obstacles)
 if tree is not None:
  hits=tree.query(build)
  if len(hits):build=build.difference(unary_union([occupied[int(i)] for i in hits]))
 if pending:build=build.difference(unary_union(pending))
 parts=list(build.geoms) if build.geom_type=='MultiPolygon' else [build] if build.geom_type=='Polygon' else []
 parts=[p for p in parts if p.area>=12 and p.minimum_clearance>.02]
 if not parts:report.append({'id':id,'status':'reserved-or-covered','reason':'Existing architecture, road, water, street prop or reserved helipad clearance.'});continue
 seed=int(hashlib.sha256(id.encode()).hexdigest()[:8],16);height=round(max(6,min(180,float(b.get('h') or 9+seed%48))),2)
 for k,p in enumerate(parts):
  c=p.centroid;q={'id':id+':'+str(k),'osmId':id,'center':[round(c.x,3),round(c.y,3)],'footprint':mapping(p),'height':height,'style':seed%4,'accent':seed%5};chunks[(math.floor(c.x/250),math.floor(c.y/250))].append(q);pending.append(p.buffer(.15))
 report.append({'id':id,'status':'generated','parts':len(parts)})
 if len(pending)>80:occupied.extend(pending);pending=[];tree=STRtree(occupied)
for (x,z),buildings in chunks.items():(out/f'{x}_{z}.json').write_text(json.dumps({'buildings':buildings},separators=(',',':')))
# Derive intersection names from shared OSM network nodes, not rounded geometric crossings.
names={x['id']:x.get('name') for x in r['roads'] if x.get('name')};net=json.loads((G/'network.json').read_text());node_names=collections.defaultdict(set)
for a,b,length,layer,way in net['edges']:
 name=names.get(way)
 if name:node_names[a].add(name);node_names[b].add(name)
junctions=[{'x':net['nodes'][id][0],'z':net['nodes'][id][1],'names':sorted(ns)} for id,ns in node_names.items() if len(ns)>1 and land.buffer(25).covers(Point(*net['nodes'][id][:2]))]
r['junctions']=junctions;r['generatedBuildingIndex']=[{'file':f'{x}_{z}.json','x':x,'z':z,'count':len(bs)} for (x,z),bs in chunks.items()]
r['generatedPortLots']=sorted({q['osmId'] for bs in chunks.values() for q in bs if q['osmId'] in port_ids})
r['buildingPlacements']=[b for b in r['buildingPlacements'] if not b.get('generated') and b['id'] not in set(r['generatedPortLots'])]+[{'id':q['id'],'center':q['center'],'footprint':q['footprint'],'generated':True} for bs in chunks.values() for q in bs]
statuses={q['id']:q['status'] for q in report}
for q in r.get('lotStatus',[]):
 if q['status']=='placeholder' and statuses.get(q['id'])=='generated':q['status']='generated-cyberpunk';q.pop('reason',None)
r['review']=[q for q in r.get('review',[]) if 'Unfilled real-world lots' not in q.get('issue','')]
from build_flight_obstacles import populate_flight_obstacles
populate_flight_obstacles(r)
(G/'brickell/runtime.json').write_text(json.dumps(r,separators=(',',':')))
# Dash geometry follows real, rendered road centerlines; original road materials remain shared.
marks=[]
for road in r['roads']:
 if road['width']<6 or road.get('highway') in ['service','pedestrian'] or road.get('tunnel'):continue
 line=LineString(road['pts'])
 for distance in range(4,int(line.length)-4,12):
  seg=substring(line,distance,min(distance+4,line.length-3));marks.append(seg.buffer(.075,cap_style=2))
paint=unary_union(marks).intersection(roads)
for cell in r['chunks']:
 p=G/'brickell/chunks'/cell['file'];d=json.loads(p.read_text());d['markings']=mapping(paint.intersection(box(cell['x']*250,cell['z']*250,(cell['x']+1)*250,(cell['z']+1)*250)));p.write_text(json.dumps(d,separators=(',',':')))
summary={'generatedBuildings':sum(map(len,chunks.values())),'chunks':len(chunks),'junctions':len(junctions),'statuses':dict(collections.Counter(q['status'] for q in report)),'lots':report,'seed':'SHA256(OSM ID), stable across reloads','scope':'Current playable land only; no invented roads, lots or parks.'};(out/'report.json').write_text(json.dumps(summary,indent=2));print({k:v for k,v in summary.items() if k!='lots'})
