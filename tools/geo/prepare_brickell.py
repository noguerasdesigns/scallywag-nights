#!/usr/bin/env python3
"""Geographic-only Brickell placement. No source asset is scaled or regenerated."""
import json,pathlib,math,collections
from pyproj import Transformer,Geod
from shapely.geometry import Polygon,LineString,Point,box,mapping
from shapely.ops import unary_union,polygonize,nearest_points
from shapely.prepared import prep
from shapely.strtree import STRtree
from osm_polygons import relation_polygons
ROOT=pathlib.Path(__file__).resolve().parents[2];GD=ROOT/'geodata';OUT=GD/'brickell';OUT.mkdir(exist_ok=True)
manifest=json.loads((GD/'manifest.json').read_text());inv=json.loads((OUT/'source-inventory.json').read_text());raw=json.loads((GD/'cache/miami_osm_overpass.json').read_text());fwd=Transformer.from_crs('EPSG:4326',manifest['crs'],always_xy=True)
def xz(lon,lat):x,n=fwd.transform(lon,lat);return (x,-n)
# A bounded reconstruction stage, not an invented administrative neighborhood boundary.
extent=box(*[0,0,1,1]);west,south=xz(-80.202,25.744);east,north=xz(-80.177,25.7732);extent=box(west,north,east,south)
coasts=[];water=[];islands=[];rivers=[]
for e in raw['elements']:
 tags=e.get('tags',{});
 if e['type']=='relation' and tags.get('natural')=='water':
  polygon=relation_polygons(e,lambda lat,lon:xz(lon,lat)).intersection(extent)
  if not polygon.is_empty:
   water.append(polygon)
   if tags.get('water')=='river':rivers.append(polygon)
 coords=[xz(p['lon'],p['lat']) for p in e.get('geometry',[]) if p]
 if len(coords)<2:continue
 line=LineString(coords)
 if tags.get('natural')=='coastline' and line.intersects(extent):
  coasts.append(line.intersection(extent))
  if len(coords)>3 and coords[0]==coords[-1]:islands.append(Polygon(coords).buffer(0).intersection(extent))
 if tags.get('natural')=='water' and len(coords)>3 and coords[0]==coords[-1]:
  poly=Polygon(coords).buffer(0)
  if poly.intersects(extent):water.append(poly.intersection(extent))
# Node coastline segments against the stage edge; select the land-side piece containing Brickell Avenue.
pieces=list(polygonize(unary_union([extent.boundary,*coasts])));anchor=Point(xz(-80.194,25.76));land=next((p for p in pieces if p.covers(anchor)),extent)
mainland=land
if islands:land=land.union(unary_union(islands)).buffer(0)
if water:land=land.difference(unary_union(water)).buffer(0)
roads=[];paths=[];lots={};seen=set();controls=[]
for file in (GD/'chunks').glob('*.json'):
 d=json.loads(file.read_text())
 for kind,target in [('roads',roads),('paths',paths)]:
  for r in d[kind]:
   if len(r['pts'])<2:continue
   key=(kind,r['id'],tuple(r['pts'][0]),tuple(r['pts'][-1]))
   if key in seen:continue
   seen.add(key);line=LineString(r['pts'])
   if line.intersects(land) and (r.get('layer',0)==0 or r.get('bridge')) and not r.get('tunnel'):target.append(r)
 for b in d['buildings']:
  if len(b['pts'])<3:continue
  poly=Polygon(b['pts'],b.get('holes',[])).buffer(0)
  if not poly.is_empty and land.covers(poly.centroid):lots[b['id']]={'data':b,'polygon':poly}
 for control in d['controls']:
  if land.covers(Point(control['x'],control['z'])):controls.append(control)
road_lines=unary_union([LineString(r['pts']) for r in roads]);road_surface=unary_union([LineString(r['pts']).buffer(r['width']/2,cap_style=2,join_style=2) for r in roads]);path_surface=unary_union([LineString(r['pts']).buffer(r['width']/2,cap_style=2,join_style=2) for r in paths]);sidewalks=road_surface.buffer(2).difference(road_surface).union(path_surface).intersection(land)
bridge_paths=[LineString(r['pts']).buffer(r['width']/2,cap_style=2) for r in paths if r.get('bridge')]
if bridge_paths:sidewalks=sidewalks.union(unary_union(bridge_paths))
blocks=[p for p in polygonize(unary_union([land.boundary,road_lines])) if p.area>300 and land.covers(p.representative_point())]
print('Loaded roads/paths/lots',len(roads),len(paths),len(lots),flush=True)
road_prepared=prep(road_surface)
road_segments=[LineString(r['pts']) for r in roads];road_tree=STRtree(road_segments)
for entry in lots.values():
 entry['rect']=list(entry['polygon'].minimum_rotated_rectangle.exterior.coords);entry['road']=nearest_points(road_segments[int(road_tree.nearest(entry['polygon'].centroid))],entry['polygon'].centroid)[0];entry['fitCache']={}
review=[];placements=[];used=set();occupied=[];occupied_grid=collections.defaultdict(list)
def occupy(poly):
 occupied.append(poly)
 x0,z0,x1,z1=poly.bounds
 for x in range(math.floor(x0/100),math.floor(x1/100)+1):
  for z in range(math.floor(z0/100),math.floor(z1/100)+1):occupied_grid[x,z].append(poly)
def occupied_intersects(poly):
 x0,z0,x1,z1=poly.bounds
 return any(other.intersects(poly) for x in range(math.floor(x0/100),math.floor(x1/100)+1) for z in range(math.floor(z0/100),math.floor(z1/100)+1) for other in occupied_grid[x,z])
def candidate(source,entry):
 poly=entry['polygon'];rect=entry['rect'];cx,cz=poly.centroid.coords[0];width=source['width']+5.6;depth=source['depth']+5.6;best=None;key=(width,depth)
 if poly.area<width*depth:return None
 if key not in entry['fitCache']:
  fits=[];angle=math.atan2(rect[1][1]-rect[0][1],rect[1][0]-rect[0][0]);padded=poly.buffer(.2)
  for quarter in range(4):
   yaw=-angle+quarter*math.pi/2;c=math.cos(yaw);s=math.sin(yaw);foot=Polygon([(cx+c*x+s*z,cz-s*x+c*z) for x,z in [(-width/2,-depth/2),(width/2,-depth/2),(width/2,depth/2),(-width/2,depth/2)]])
   if padded.covers(foot.buffer(.4)) and land.covers(foot) and not road_prepared.intersects(foot):fits.append((yaw,c,s,foot))
  entry['fitCache'][key]=fits
 for yaw,c,s,foot in entry['fitCache'][key]:
  if occupied_intersects(foot):continue
  road=entry['road'];dx,dz=road.x-cx,road.y-cz;dist=math.hypot(dx,dz);door=source.get('door') or {'nx':0,'nz':1};nx,nz=c*door['nx']+s*door['nz'],-s*door['nx']+c*door['nz'];facing=(nx*dx+nz*dz)/max(dist,1)
  if facing<.65:continue
  desiredX=west+(source['cx']+135)/270*(east-west);desiredZ=north+(source['cz']+135)/270*(south-north);score=math.hypot(cx-desiredX,cz-desiredZ)+dist*2-facing*100
  result=(score,{'source':source['id'],'n':source['n'],'name':source['name'],'lot':entry['data']['id'],'x':cx,'z':cz,'yaw':yaw,'width':source['width'],'depth':source['depth'],'clearanceWidth':width,'clearanceDepth':depth,'scale':1,'streetFacing':round(facing,4),'nearestRoad':[road.x,road.y],'footprint':mapping(foot)},foot)
  if best is None or score<best[0]:best=result
 return best
site_file=GD/'scallywag-tower-site.json'
fixed_tower=json.loads(site_file.read_text()) if site_file.exists() else None
if fixed_tower:
 used.add(fixed_tower['lot']);occupy(box(fixed_tower['x']-25,fixed_tower['z']-40,fixed_tower['x']+65,fixed_tower['z']+60))
for source in sorted(inv['buildings'],key=lambda b:b['width']*b['depth'],reverse=True):
 options=[v for id,entry in lots.items() if id not in used and mainland.covers(entry['polygon'].centroid) for v in [candidate(source,entry)] if v]
 if not options:review.append({'source':source['id'],'reason':'No compatible OSM building lot without scale or street overlap. Original asset retained in rollback layout.'});continue
 _,placement,foot=min(options,key=lambda x:x[0]);used.add(placement['lot']);occupy(foot.buffer(1));placements.append(placement);print(placement['source'],placement['lot'],flush=True)
# Waterfront landmark: retain the entire original landmark at unit scale and review its fictional address.
coast=unary_union(coasts);tower_options=[]
for id,entry in lots.items():
 if id in used:continue
 poly=entry['polygon'];p=poly.centroid;foot=box(p.x-22,p.y-28,p.x+22,p.y+28)
 if poly.buffer(2).covers(foot) and not road_prepared.intersects(foot) and not occupied_intersects(foot):tower_options.append((p.distance(coast),id,p))
# A fictional landmark needs a real waterfront block, not a fabricated real building identity.
waterfront=[]
for line in coasts:
 for k in range(0,int(line.length),12):
  shore=line.interpolate(k);q=Point(shore.x-25,shore.y);foot=box(q.x-22,q.y-28,q.x+22,q.y+28)
  if mainland.covers(foot) and not land.covers(Point(q.x+43,q.y)) and not road_prepared.intersects(foot) and not occupied_intersects(foot):waterfront.append((abs(q.y),q))
if waterfront:
 _,tower_point=min(waterfront,key=lambda v:v[0]);tower_lot='waterfront-block'
else:
 if not tower_options:raise RuntimeError('No compatible waterfront block for unscaled Scallywag Towers')
 _,tower_lot,tower_point=min(tower_options,key=lambda v:v[0]);review.append({'source':'scallywag-towers','reason':'Compatible lot is inland; waterfront fit needs review.'})
tower={'source':'scallywag-towers','lot':tower_lot,'x':tower_point.x,'z':tower_point.y,'yaw':0,'scale':1,'coastDistance':tower_point.distance(coast),'secret':True}
if fixed_tower:
 tower={**fixed_tower,'coastDistance':Point(fixed_tower['x'],fixed_tower['z']).distance(coast)};tower_point=Point(tower['x'],tower['z'])
occupy(box(tower_point.x-25,tower_point.y-40,tower_point.x+65,tower_point.y+60))
# Reuse ordinary existing architecture for compatible additional real lots. Unique landmarks are never copied.
skyline=json.loads((OUT/'skyline-assets.json').read_text())['assets'];background=[]
key_land=next((p for p in islands if p.covers(Point(xz(-80.1845,25.767)))),None)
for asset in sorted(skyline,key=lambda q:q['width']*q['depth'],reverse=True):
 asset['id']=asset['n'];options=[]
 for id,entry in lots.items():
  if id in used:continue
  if key_land is not None and (key_land.covers(entry['polygon'].centroid))!=(asset['districtHint']=='Brickell Key'):continue
  value=candidate(asset,entry)
  if value:options.append(value)
 if not options:review.append({'source':asset['id'],'reason':'No compatible unscaled real lot for original skyline model; retained in legacy layer.'});continue
 _,q,foot=min(options,key=lambda value:value[0]);q['instanceId']='original-'+asset['id'];q['sourceModel']=asset['id'];background.append(q);used.add(q['lot']);occupy(foot.buffer(1))
infill=[];lot_status=[];library=[b for b in inv['buildings'] if b['n']!=1 and 'HOSPITAL' not in b['name']]+skyline
for id,entry in sorted(lots.items(),key=lambda pair:pair[1]['polygon'].area,reverse=True):
 if id in used:lot_status.append({'id':id,'status':'original-building','footprint':mapping(entry['polygon'])});continue
 options=[]
 for source in library:
  value=candidate(source,entry)
  if value and value[2].area/entry['polygon'].area>=.12:options.append(value)
 if not options:
  lot_status.append({'id':id,'status':'placeholder','reason':'No compatible unscaled ordinary cyberpunk model with road, water, clearance and street-frontage constraints.','footprint':mapping(entry['polygon'])});continue
 if len(infill)>=240:
  lot_status.append({'id':id,'status':'placeholder','reason':'Compatible lot held at the initial verified instance budget.','footprint':mapping(entry['polygon'])});continue
 options.sort(key=lambda value:value[2].area,reverse=True);_,q,foot=options[int(id[1:])%min(4,len(options))];q['instanceId']='brickell-lot:'+id;q['sourceModel']=q['n'] if isinstance(q['n'],str) else 'building:'+str(q['n']);infill.append(q);used.add(id);occupy(foot.buffer(1));lot_status.append({'id':id,'status':'existing-asset-instance','sourceModel':q['sourceModel'],'footprint':mapping(entry['polygon'])})
spawn_line=next((r for r in roads if r.get('name')=='Brickell Avenue'),roads[0]);spawn=list(LineString(spawn_line['pts']).interpolate(.5,normalized=True).coords)[0]
# Reposition the existing lamp inventory onto real sidewalk paths, with unique anchors.
lamp_points=[]
for p in paths:
 if len(lamp_points)>=len(inv['streetProps']['lamps']):break
 line=LineString(p['pts'])
 for distance in range(0,int(line.length),24):
  if len(lamp_points)>=len(inv['streetProps']['lamps']):break
  q=line.interpolate(distance)
  if any(q.distance(o)<10 for o in lamp_points):continue
  if not land.covers(q) or any(o.buffer(.5).covers(q) for o in occupied):continue
  lamp_points.append(q)
prop_placements=[]
for i,lamp in enumerate(inv['streetProps']['lamps']):
 if i>=len(lamp_points):review.append({'source':'lamp:'+str(i),'reason':'No additional unique sidewalk anchor in this stage.'});continue
 q=lamp_points[i];prop_placements.append({'source':'lamp:'+str(i),'from':[lamp[0],lamp[2]],'to':[q.x,q.y],'scale':1})
result={'name':'Geographic Brickell','checkpoint':'e2e50b6','crs':manifest['crs'],'source':manifest['source'],'units':'metre','scale':1,'extent':mapping(extent),'land':mapping(land),'riverWater':mapping(unary_union(rivers)),'bounds':list(land.bounds),'roads':roads,'paths':paths,'roadSurface':mapping(road_surface),'sidewalkSurface':mapping(sidewalks),'blocks':[mapping(p) for p in blocks],'placements':placements,'infillPlacements':infill,'backgroundPlacements':background,'lotStatus':lot_status,'tower':tower,'streetProps':prop_placements,'spawn':spawn,'review':review,'coverageNote':'Bounded Brickell core stage; extent is not an administrative district boundary. OSM widths retain existing approximation flags.'}
(OUT/'layout.json').write_text(json.dumps(result,separators=(',',':')));print(json.dumps({'roads':len(roads),'blocks':len(blocks),'buildings':len(placements),'originalBuildings':len(inv['buildings']),'lamps':len(prop_placements),'towerCoastDistanceM':round(tower['coastDistance'],1),'originalSkyline':len(background),'infill':len(infill),'placeholderLots':sum(q['status']=='placeholder' for q in lot_status),'review':len(review)}))
