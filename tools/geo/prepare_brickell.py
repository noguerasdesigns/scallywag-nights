#!/usr/bin/env python3
"""Geographic-only Brickell placement. No source asset is scaled or regenerated."""
import json,pathlib,math,collections
from pyproj import Transformer,Geod
from shapely.geometry import Polygon,LineString,Point,box,mapping
from shapely.ops import unary_union,polygonize,nearest_points
from shapely.prepared import prep
from shapely.strtree import STRtree
ROOT=pathlib.Path(__file__).resolve().parents[2];GD=ROOT/'geodata';OUT=GD/'brickell';OUT.mkdir(exist_ok=True)
manifest=json.loads((GD/'manifest.json').read_text());inv=json.loads((OUT/'source-inventory.json').read_text());raw=json.loads((GD/'cache/miami_osm_overpass.json').read_text());fwd=Transformer.from_crs('EPSG:4326',manifest['crs'],always_xy=True)
def xz(lon,lat):x,n=fwd.transform(lon,lat);return (x,-n)
# A bounded reconstruction stage, not an invented administrative neighborhood boundary.
extent=box(*[0,0,1,1]);west,south=xz(-80.202,25.744);east,north=xz(-80.185,25.770);extent=box(west,north,east,south)
coasts=[];water=[]
for e in raw['elements']:
 tags=e.get('tags',{});coords=[xz(p['lon'],p['lat']) for p in e.get('geometry',[]) if p]
 if len(coords)<2:continue
 line=LineString(coords)
 if tags.get('natural')=='coastline' and line.intersects(extent):coasts.append(line.intersection(extent))
 if tags.get('natural')=='water' and len(coords)>3 and coords[0]==coords[-1]:
  poly=Polygon(coords).buffer(0)
  if poly.intersects(extent):water.append(poly.intersection(extent))
# Node coastline segments against the stage edge; select the land-side piece containing Brickell Avenue.
pieces=list(polygonize(unary_union([extent.boundary,*coasts])));anchor=Point(xz(-80.194,25.76));land=next((p for p in pieces if p.covers(anchor)),extent)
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
   if line.intersects(land) and r.get('layer',0)==0 and not r.get('tunnel'):target.append(r)
 for b in d['buildings']:
  if len(b['pts'])<3:continue
  poly=Polygon(b['pts']).buffer(0)
  if not poly.is_empty and land.covers(poly.centroid):lots[b['id']]={'data':b,'polygon':poly}
 for control in d['controls']:
  if land.covers(Point(control['x'],control['z'])):controls.append(control)
road_lines=unary_union([LineString(r['pts']) for r in roads]);road_surface=unary_union([LineString(r['pts']).buffer(r['width']/2,cap_style=2,join_style=2) for r in roads]);path_surface=unary_union([LineString(r['pts']).buffer(r['width']/2,cap_style=2,join_style=2) for r in paths]);sidewalks=road_surface.buffer(2).difference(road_surface).union(path_surface).intersection(land)
blocks=[p for p in polygonize(unary_union([land.boundary,road_lines])) if p.area>300 and land.covers(p.representative_point())]
print('Loaded roads/paths/lots',len(roads),len(paths),len(lots),flush=True)
road_prepared=prep(road_surface)
road_segments=[LineString(r['pts']) for r in roads];road_tree=STRtree(road_segments)
for entry in lots.values():
 entry['rect']=list(entry['polygon'].minimum_rotated_rectangle.exterior.coords);entry['road']=nearest_points(road_segments[int(road_tree.nearest(entry['polygon'].centroid))],entry['polygon'].centroid)[0];entry['fitCache']={}
review=[];placements=[];used=set();occupied=[]
def candidate(source,entry):
 poly=entry['polygon'];rect=entry['rect'];cx,cz=poly.centroid.coords[0];width=source['width'];depth=source['depth'];best=None;key=(width,depth)
 if poly.area<width*depth:return None
 if key not in entry['fitCache']:
  fits=[];angle=math.atan2(rect[1][1]-rect[0][1],rect[1][0]-rect[0][0]);padded=poly.buffer(.2)
  for quarter in range(4):
   yaw=-angle+quarter*math.pi/2;c=math.cos(yaw);s=math.sin(yaw);foot=Polygon([(cx+c*x+s*z,cz-s*x+c*z) for x,z in [(-width/2,-depth/2),(width/2,-depth/2),(width/2,depth/2),(-width/2,depth/2)]])
   if padded.covers(foot.buffer(.4)) and not road_prepared.intersects(foot):fits.append((yaw,c,s,foot))
  entry['fitCache'][key]=fits
 for yaw,c,s,foot in entry['fitCache'][key]:
  if any(p.intersects(foot) for p in occupied):continue
  road=entry['road'];dx,dz=road.x-cx,road.y-cz;dist=math.hypot(dx,dz);door=source.get('door') or {'nx':0,'nz':1};nx,nz=c*door['nx']+s*door['nz'],-s*door['nx']+c*door['nz'];facing=(nx*dx+nz*dz)/max(dist,1)
  if facing<.65:continue
  desiredX=west+(source['cx']+135)/270*(east-west);desiredZ=north+(source['cz']+135)/270*(south-north);score=math.hypot(cx-desiredX,cz-desiredZ)+dist*2-facing*100
  result=(score,{'source':source['id'],'n':source['n'],'name':source['name'],'lot':entry['data']['id'],'x':cx,'z':cz,'yaw':yaw,'width':width,'depth':depth,'scale':1,'streetFacing':round(facing,4),'nearestRoad':[road.x,road.y],'footprint':mapping(foot)},foot)
  if best is None or score<best[0]:best=result
 return best
for source in sorted(inv['buildings'],key=lambda b:b['width']*b['depth'],reverse=True):
 options=[v for id,entry in lots.items() if id not in used for v in [candidate(source,entry)] if v]
 if not options:review.append({'source':source['id'],'reason':'No compatible OSM building lot without scale or street overlap. Original asset retained in rollback layout.'});continue
 _,placement,foot=min(options,key=lambda x:x[0]);used.add(placement['lot']);occupied.append(foot.buffer(1));placements.append(placement);print(placement['source'],placement['lot'],flush=True)
# Waterfront landmark: retain the entire original landmark at unit scale and review its fictional address.
coast=unary_union(coasts);tower_options=[]
for id,entry in lots.items():
 if id in used:continue
 poly=entry['polygon'];p=poly.centroid;foot=box(p.x-22,p.y-28,p.x+22,p.y+28)
 if poly.buffer(2).covers(foot) and not road_prepared.intersects(foot) and not any(o.intersects(foot) for o in occupied):tower_options.append((p.distance(coast),id,p))
# A fictional landmark needs a real waterfront block, not a fabricated real building identity.
waterfront=[]
for line in coasts:
 for k in range(0,int(line.length),12):
  shore=line.interpolate(k);q=Point(shore.x-25,shore.y);foot=box(q.x-22,q.y-28,q.x+22,q.y+28)
  if land.covers(foot) and not land.covers(Point(q.x+43,q.y)) and not road_prepared.intersects(foot) and not any(o.intersects(foot) for o in occupied):waterfront.append((abs(q.y),q))
if waterfront:
 _,tower_point=min(waterfront,key=lambda v:v[0]);tower_lot='waterfront-block'
else:
 if not tower_options:raise RuntimeError('No compatible waterfront block for unscaled Scallywag Towers')
 _,tower_lot,tower_point=min(tower_options,key=lambda v:v[0]);review.append({'source':'scallywag-towers','reason':'Compatible lot is inland; waterfront fit needs review.'})
tower={'source':'scallywag-towers','lot':tower_lot,'x':tower_point.x,'z':tower_point.y,'yaw':0,'scale':1,'coastDistance':tower_point.distance(coast),'secret':True}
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
result={'name':'Geographic Brickell','checkpoint':'e2e50b6','crs':manifest['crs'],'source':manifest['source'],'units':'metre','scale':1,'extent':mapping(extent),'land':mapping(land),'bounds':list(land.bounds),'roads':roads,'paths':paths,'roadSurface':mapping(road_surface),'sidewalkSurface':mapping(sidewalks),'blocks':[mapping(p) for p in blocks],'placements':placements,'tower':tower,'streetProps':prop_placements,'spawn':spawn,'review':review,'coverageNote':'Bounded Brickell core stage; extent is not an administrative district boundary. OSM widths retain existing approximation flags.'}
(OUT/'layout.json').write_text(json.dumps(result,separators=(',',':')));print(json.dumps({'roads':len(roads),'blocks':len(blocks),'buildings':len(placements),'originalBuildings':len(inv['buildings']),'lamps':len(prop_placements),'towerCoastDistanceM':round(tower['coastDistance'],1),'review':len(review)}))
