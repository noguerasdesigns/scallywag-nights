"""Fit pilot storefronts to existing mapped polygons without changing their footprints."""
from pathlib import Path
import json,math,hashlib
from shapely.geometry import Polygon,LineString,Point
from shapely.ops import unary_union
R=Path(__file__).resolve().parents[2];d=json.loads((R/'geodata/brickell/runtime.json').read_text());roads=unary_union([LineString(q['pts']) for q in d['roads'] if q.get('name')=='Southwest 8th Street']);candidates=[]
for file in (R/'geodata/density').glob('*.json'):
 if file.name=='report.json':continue
 for q in json.loads(file.read_text()).get('buildings',[]):
  poly=Polygon(q['footprint']['coordinates'][0],q['footprint']['coordinates'][1:]);x,z=q['center']
  if not 780<x<1900 or poly.distance(roads)>32:continue
  ring=q['footprint']['coordinates'][0];best=None
  for a,b in zip(ring,ring[1:]):
   length=math.dist(a,b)
   if length<7.5:continue
   ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;mx,mz=(a[0]+b[0])/2,(a[1]+b[1])/2;nx,nz=-uz,ux
   if not poly.contains(Point(mx+nx*.2,mz+nz*.2)):nx,nz=-nx,-nz
   if roads.distance(Point(mx-nx*2,mz-nz*2))>30:continue
   for width in [min(14,length-1),10,8,7]:
    if width>length-.8:continue
    for depth in [15,12,10,8,7]:
     corners=[(mx+ux*s+nx*t,mz+uz*s+nz*t) for s,t in [(-width/2,.02),(width/2,.02),(width/2,depth),(-width/2,depth)]]
     room=Polygon(corners)
     if poly.buffer(.01).covers(room):
      score=roads.distance(Point(mx,mz))-.02*room.area
      if best is None or score<best[0]:best=(score,{'origin':[round(mx,4),round(mz,4)],'u':[ux,uz],'inward':[nx,nz],'width':width,'depth':depth,'frontEdge':[a,b]})
  if best:candidates.append((best[0],q,file.name,best[1]))
chosen=[]
for score,q,file,fit in sorted(candidates,key=lambda v:v[0]):
 if any(math.dist(q['center'],p['center'])<16 for p in chosen):continue
 chosen.append({**fit,'buildingId':q['id'],'osmId':q['osmId'],'cell':file,'center':q['center'],'seed':int(hashlib.sha256(q['id'].encode()).hexdigest()[:8],16)})
 if len(chosen)==15:break
assert len(chosen)==15,(len(chosen),len(candidates))
categories=['convenience','tattoo','restaurant','boutique','barber','electronics','nightclub','gym','convenience','tattoo','restaurant','boutique','barber','electronics','nightclub']
names=['Ocho Quick Mart','Ink Circuit','La Esquina 2099','Chrome Thread','Fade District','Volt Exchange','Club Medianoche','Iron Pulse','Calle Eight Market','Neon Needle','Café Horizonte','Prisma Boutique','Ocho Clippers','Signal Supply','Club Cobalto']
for i,p in enumerate(sorted(chosen,key=lambda p:p['origin'][0])):p.update(id='calle-ocho-'+str(i+1),category=categories[i],name=names[i],height=3.4)
for s in chosen:
 seed=s['seed'];s['width']=round(s['width']-(seed%4)*.045,4);s['depth']=round(s['depth']-((seed>>3)%4)*.15,4);s['height']=round(3.3+((seed>>6)%5)*.08,3);s['layoutVariation']=1
out={'version':1,'status':'15-store Little Havana pilot; citywide deployment disabled until enter/exit verification','source':'Existing mapped OSM building footprints and Southwest 8th Street geometry','stores':sorted(chosen,key=lambda p:p['origin'][0])}
(R/'geodata/walkin-stores/pilot.json').write_text(json.dumps(out,separators=(',',':')))
print([(p['id'],p['category'],round(p['width'],1),p['depth'],p['origin']) for p in out['stores']])
