"""Build 250m geographic floor chunks and the mainland/PortMiami connector from OSM."""
import json,math,pathlib
from pyproj import Transformer
from shapely.geometry import box,Polygon,LineString,Point,shape,mapping
from shapely.ops import unary_union,polygonize
from miami_shoreline import build_shoreline
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';out=G/'brickell';d=json.loads((out/'layout.json').read_text());p=json.loads((G/'portmiami/runtime.json').read_text());raw=json.loads((G/'cache/miami_osm_overpass.json').read_text());fwd=Transformer.from_crs('EPSG:4326',d['crs'],always_xy=True)
def xz(lon,lat):x,y=fwd.transform(lon,lat);return x,-y
w,s=xz(-80.212,25.744);e,n=xz(-80.178,25.790);extent=box(w,n,e,s);coast=[];water=[];islands=[]
for f in raw['elements']:
 t=f.get('tags',{});pts=[xz(v['lon'],v['lat']) for v in f.get('geometry',[]) if v]
 if len(pts)<2:continue
 if t.get('natural')=='coastline':
  coast.append(LineString(pts).intersection(extent))
  if len(pts)>3 and pts[0]==pts[-1]:
   polygon=Polygon(pts).buffer(0);gps=[q for q in f['geometry']];
   if any(-80.202<=q['lon']<=-80.177 and 25.744<=q['lat']<=25.7732 for q in gps):islands.append(polygon)
 if t.get('natural')=='water' and len(pts)>3 and pts[0]==pts[-1]:water.append(Polygon(pts).buffer(0).intersection(extent))
# Retain the previous road-selection envelope only for unchanged road import selection.
# Rendered land and water always come from the complete directed shoreline below.
parts=list(polygonize(unary_union([extent.boundary,*coast])));anchor=Point(xz(-80.194,25.76));main=next(q for q in parts if q.covers(anchor));main=main.difference(unary_union(water)).buffer(0);main=unary_union([main,*islands]);main=main.difference(shape(d['extent'])).union(shape(d['land']));coverage=box(*unary_union([extent,shape(p['land'])]).bounds);shoreline=build_shoreline(G,d['crs'],list(coverage.bounds));land=shoreline['land'];d['riverWater']=mapping(shoreline['river']);d['bayWater']=mapping(shoreline['bay']);d['shorelineSource']='geodata/shoreline/miami.json';roads=[];paths=[];seen=set()
for f in (G/'chunks').glob('*.json'):
 j=json.loads(f.read_text())
 for key,target in [('roads',roads),('paths',paths)]:
  for r in j[key]:
   k=(r['id'],str(r['pts']))
   if k in seen or len(r['pts'])<2 or r.get('tunnel') or (r.get('layer',0)!=0 and not r.get('bridge')):continue
   line=LineString(r['pts'])
   if not line.intersects(main) and not (r.get('bridge') and line.intersects(shape(d['extent']))):continue
   seen.add(k);target.append(r)
# Preserve the actual complete Port Boulevard bridge ways, including water crossings.
for r in p['roads']:
 if r['tags'].get('tunnel')=='yes':continue
 roads.append({**r,'pts':r['points'],'name':r['tags'].get('name',''),'highway':r['tags']['highway']})
road=unary_union([LineString(r['pts']).buffer(r['width']/2,cap_style=2,join_style=2) for r in roads]);sidewalk=road.buffer(2).difference(road).intersection(land).union(unary_union([LineString(r['pts']).buffer(r['width']/2) for r in paths]));bridge_paths=[LineString(r['pts']).buffer(r['width']/2,cap_style=2) for r in paths if r.get('bridge')];sidewalk=sidewalk.union(unary_union(bridge_paths));chunks=[];folder=out/'chunks';folder.mkdir(exist_ok=True)
for x in range(math.floor(land.bounds[0]/250),math.ceil(land.bounds[2]/250)):
 for z in range(math.floor(land.bounds[1]/250),math.ceil(land.bounds[3]/250)):
  cell=box(x*250,z*250,(x+1)*250,(z+1)*250);l=land.intersection(cell);r=road.intersection(cell)
  content={'water':mapping(cell.difference(land).difference(shape(d.get('riverWater',{'type':'GeometryCollection','geometries':[]})))),'river':mapping(shape(d.get('riverWater',{'type':'GeometryCollection','geometries':[]})).intersection(cell)),'land':mapping(l),'roads':mapping(r),'sidewalks':mapping(sidewalk.intersection(cell))};name=f'{x}_{z}.json';(folder/name).write_text(json.dumps(content,separators=(',',':')));chunks.append({'file':name,'x':x,'z':z})
d['spawn']=min(d['placements'],key=lambda q:math.dist([q['x'],q['z']],d['spawn']))['nearestRoad']
d['portBounds']=p['bounds'];d['portLand']=p['land']
d.update(land=mapping(land),roadSurface=mapping(road),sidewalkSurface=mapping(sidewalk),roads=roads,paths=paths,bounds=list(land.bounds),chunks=chunks,buildingPlacements=[{'id':q.get('instanceId',q['source']),'center':[q['x'],q['z']],'footprint':q['footprint']} for q in d['placements']+d.get('backgroundPlacements',[])+d.get('infillPlacements',[])]+p['buildingPlacements'])
d['review'] += [{'issue':'Unfilled real-world lots require additional existing building assets; no new buildings generated.'},{'issue':'Road widths inferred where OSM has no width. Bridge roadway currently uses flat walkable deck; vertical survey profile pending.'},{'issue':'Metro, distant jail and unmapped environmental props retain legacy placement pending geographic review.'}]
(out/'runtime.json').write_text(json.dumps(d,separators=(',',':')));print(len(chunks),'chunks;',len(roads),'roads; continuous OSM Port Boulevard bridge included')

# Reuse the same authoritative shoreline and surface-occlusion writer as targeted repairs.
from fix_biscayne_water import repair_runtime
repair_runtime(R)
