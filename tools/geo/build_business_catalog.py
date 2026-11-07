"""Fit deterministic storefronts to existing geometry. Never rewrite city geography."""
from pathlib import Path
import json,math,hashlib,collections
from shapely.geometry import Polygon,Point,LineString,shape
from shapely.ops import unary_union
from shapely.strtree import STRtree
R=Path(__file__).resolve().parents[2];G=R/'geodata';out=G/'walkin-stores';catalog=json.loads((out/'catalog.json').read_text());runtime=json.loads((G/'brickell/runtime.json').read_text());raw=json.loads((G/'cache/miami_osm_overpass.json').read_text());tags={('w' if e['type']=='way' else 'r')+str(e['id']):e.get('tags',{}) for e in raw['elements'] if e['type'] in ['way','relation']};existing=[s for name in ['pilot','rollout'] for s in json.loads((out/(name+'.json')).read_text())['stores']];used={s['buildingId'] for s in existing};roads=[q for q in runtime['roads'] if q.get('layer',0)==0 and q.get('name') and q.get('highway') in ['primary','secondary','tertiary','residential','unclassified','service']];roadlines=[LineString(q['pts']) for q in roads];roadindex=STRtree(roadlines);land=shape(runtime['land']);surface=shape(runtime['roadSurface']);candidates=[];review=[]
# Area hints for merchandising only. No administrative or gang boundary is created/modified.
def area(x,z):
 if x<2100 and z>-450:return 'Little Havana'
 if x<2900 and z<-950:return 'Overtown'
 if z>-50:return 'Brickell'
 return 'Downtown'
for file in sorted((G/'density').glob('*.json')):
 for q in json.loads(file.read_text()).get('buildings',[]):
  if q['id'] in used:continue
  t=tags.get(q['osmId'],{});kind=t.get('building');poly=shape(q['footprint'])
  if kind not in ['yes','retail','commercial','office'] or t.get('name') or t.get('amenity') or t.get('shop') or poly.area<190 or q['height']<4:continue
  if not land.buffer(.01).covers(poly):continue
  ring=q['footprint']['coordinates'][0];best=None
  for a,b in zip(ring,ring[1:]):
   length=math.dist(a,b)
   if length<13:continue
   ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;mx,mz=(a[0]+b[0])/2,(a[1]+b[1])/2;nx,nz=-uz,ux
   if not poly.contains(Point(mx+nx*.2,mz+nz*.2)):nx,nz=-nx,-nz
   outside=Point(mx-nx*2,mz-nz*2);ri=int(roadindex.nearest(outside));distance=roadlines[ri].distance(outside)
   if distance>25:continue
   for width in [min(16,length-1),14,12]:
    if width>length-.8:continue
    for depth in [18,16,14]:
     room=Polygon([(mx+ux*x+nx*z,mz+uz*x+nz*z) for x,z in [(-width/2,.02),(width/2,.02),(width/2,depth),(-width/2,depth)]])
     if not poly.buffer(.001).covers(room) or room.intersection(surface).area>.05:continue
     score=distance-.015*room.area
     if best is None or score<best[0]:best=(score,dict(origin=[mx,mz],u=[ux,uz],inward=[nx,nz],width=width,depth=depth,frontEdge=[a,b],street=roads[ri]['name']))
  if not best:continue
  spec=best[1];spec.update(buildingId=q['id'],osmId=q['osmId'],cell=file.name,center=q['center'],height=3.4,neighborhood=area(*q['center']),neighborhoodStatus='Provisional merchandising area; repository contains no administrative neighborhood polygons',commercialStatus='OSM commercial building' if kind in ['retail','commercial','office'] else 'Proposed mixed-use ground floor; OSM building=yes has no occupancy classification');candidates.append(spec)
# Spread the first selection across cells rather than exhausting one street.
candidates.sort(key=lambda s:hashlib.sha256(s['buildingId'].encode()).hexdigest());candidates=candidates[:360]
weights={'Little Havana':['cafeteria','convenience','barber','tattoo','cigar','restaurant'],'Brickell':['jewelry','boutique','bank','cyberclinic','restaurant'],'Downtown':['electronics','robotics','pawn','vr','fastfood'],'Overtown':['barber','boxing','garage','bar','convenience']};counts=collections.Counter();stores=[];neighbors=[];needed={(c['id'],v) for c in catalog['categories'] for v in range(5)}
for i,s in enumerate(candidates):
 seed=int(hashlib.sha256(s['buildingId'].encode()).hexdigest()[:8],16);preferred=weights[s['neighborhood']];choices=sorted(needed,key=lambda t:(t[0] not in preferred,hashlib.sha256((s['buildingId']+str(t)).encode()).hexdigest()))
 if choices:cat,variant=choices[0];needed.remove((cat,variant))
 else:cat=preferred[seed%len(preferred)] if seed%4 else catalog['categories'][seed%30]['id'];variant=(seed>>8)%5
 c=next(c for c in catalog['categories'] if c['id']==cat);facade=seed
 # Neighboring buildings receive visibly different trim, portal and fascia combinations.
 usedDesign={p['facadeSeed']%12 for p in neighbors if math.dist(p['origin'],s['origin'])<45}
 for n in range(12):
  if (facade+n)%12 not in usedDesign:facade+=n;break
 name=['Neon','Cobalt','Saffron','Lucent','Prisma','Copper','Marea','Nova','Ember','Solstice','Velvet','Circuit'][seed%12]+' '+['Current','Horizon','Signal','Arc','Vista','Quarter','Tide','Pulse','Orbit','Union','Prism','Relay'][(seed>>5)%12]+' '+c['label'].split(' / ')[0]+' '+str(i+1).zfill(3)
 s.update(id='city-business-'+s['buildingId'].replace(':','-'),name=name,category=cat,seed=seed,facadeSeed=facade,layoutSeed=seed^0x71a9c35,layoutIndex=variant,layoutVersion=2,layoutTemplate=c['layouts'][variant]['id'],entrance=[s['origin'][0],.13,s['origin'][1]],doorType=c.get('door') or {'convenience':'double-slide','tattoo':'security','restaurant':'swing','boutique':'slide','barber':'slide','electronics':'segmented','nightclub':'security','gym':'double-slide'}.get(cat,'slide'),hours={'opens':0 if cat in ['convenience','laundry','vr'] else 8,'closes':24 if cat in ['bar','nightclub','convenience','laundry','vr'] else 22,'policy':'Informational; existing walk-in access remains unchanged'},assetReferences=c['fixtures'],location={'buildingId':s['buildingId'],'cell':s['cell'],'street':s['street']});stores.append(s);neighbors.append(s);counts[s['neighborhood']]+=1
legacyMetadata={}
for s in existing:
 c=next(c for c in catalog['categories'] if c['id']==s['category']);legacyMetadata[s['id']]={'neighborhood':area(*s['center']),'neighborhoodStatus':'Provisional merchandising area; no boundary polygons available','facadeSeed':s['seed'],'layoutSeed':s['seed'],'layoutTemplate':'preserved-pilot-'+s['category'],'entrance':[s['origin'][0],.13,s['origin'][1]],'doorType':{'convenience':'double-slide','tattoo':'security','restaurant':'swing','boutique':'slide','barber':'slide','electronics':'segmented','nightclub':'security','gym':'double-slide'}[s['category']],'hours':{'opens':0,'closes':24,'policy':'Existing unrestricted access preserved'},'assetReferences':c['fixtures'],'location':{'buildingId':s['buildingId'],'cell':s['cell']}}
review=[{'area':'South Beach','reason':'Outside existing playable coverage; no expansion or fabricated district boundary.'},{'scope':'All neighborhood assignments','reason':'Provisional merchandising areas, not administrative polygons. Existing map and gang boundaries are untouched.'},{'scope':'Unclassified OSM buildings','reason':'Proposed mixed-use ground floors are explicitly flagged commercialStatus; existing named businesses and classified residential/civic buildings are excluded.'}]
if needed:raise RuntimeError('Not enough suitable sites for all templates: '+str(needed))
(out/'businesses.json').write_text(json.dumps({'version':1,'checkpoint':'4e32772','source':'Existing OSM footprints and existing road surfaces; no geographic changes','stores':stores,'legacyMetadata':legacyMetadata,'review':review,'counts':dict(counts),'templates':150},separators=(',',':')));print('Generated',len(stores),'businesses',dict(counts),'all150 templates represented')
