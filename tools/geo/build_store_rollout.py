from pathlib import Path
import json,math,hashlib
from shapely.geometry import Polygon,LineString,Point
from shapely.ops import unary_union
R=Path(__file__).resolve().parents[2];G=R/'geodata';pilot=json.loads((G/'walkin-stores/pilot.json').read_text());used={s['buildingId'] for s in pilot['stores']};raw=json.loads((G/'cache/miami_osm_overpass.json').read_text());tags={('w' if e['type']=='way' else 'r')+str(e['id']):e['tags'] for e in raw['elements'] if e.get('tags',{}).get('shop') or e.get('tags',{}).get('amenity') in ['restaurant','cafe','nightclub','gym']};runtime=json.loads((G/'brickell/runtime.json').read_text());roads=unary_union([LineString(q['pts']) for q in runtime['roads'] if q.get('layer',0)==0 and q.get('highway') not in ['motorway','motorway_link','trunk','trunk_link','construction']]);stores=[];review=[]
for file in sorted((G/'density').glob('*.json')):
 for q in json.loads(file.read_text()).get('buildings',[]):
  t=tags.get(q['osmId'])
  if not t or q['id'] in used:continue
  category={'convenience':'convenience','supermarket':'convenience','clothes':'boutique','hairdresser':'barber','electronics':'electronics','tattoo':'tattoo','bakery':'restaurant'}.get(t.get('shop')) or {'restaurant':'restaurant','cafe':'restaurant','nightclub':'nightclub','gym':'gym'}.get(t.get('amenity'))
  if not category:review.append({'buildingId':q['id'],'reason':'Unsupported category requires its own layout; no generic replacement','tags':t});continue
  poly=Polygon(q['footprint']['coordinates'][0],q['footprint']['coordinates'][1:]);ring=q['footprint']['coordinates'][0];best=None
  for a,b in zip(ring,ring[1:]):
   length=math.dist(a,b)
   if length<8:continue
   ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;mx,mz=(a[0]+b[0])/2,(a[1]+b[1])/2;nx,nz=-uz,ux
   if not poly.contains(Point(mx+nx*.2,mz+nz*.2)):nx,nz=-nx,-nz
   dist=roads.distance(Point(mx-nx*2,mz-nz*2))
   if dist>25:continue
   for width in [min(14,length-1),12,10]:
    if width<10 or width>length-.8:continue
    for depth in [15,12,10]:
     corners=[(mx+ux*x+nx*z,mz+uz*x+nz*z) for x,z in [(-width/2,.02),(width/2,.02),(width/2,depth),(-width/2,depth)]]
     room=Polygon(corners)
     if poly.buffer(.01).covers(room):
      score=dist-.02*room.area
      if best is None or score<best[0]:best=(score,{'origin':[round(mx,4),round(mz,4)],'u':[ux,uz],'inward':[nx,nz],'width':width,'depth':depth,'frontEdge':[a,b]})
  if not best:review.append({'buildingId':q['id'],'reason':'No sufficiently wide, road-facing fitted room; original geometry retained','sourceName':t.get('name')});continue
  s=best[1];s.update(id='business-'+q['id'].replace(':','-'),buildingId=q['id'],osmId=q['osmId'],cell=file.name,center=q['center'],seed=int(hashlib.sha256(q['id'].encode()).hexdigest()[:8],16),category=category,name=t.get('name') or category.title()+' '+q['osmId'][1:],height=3.4);stores.append(s)
for s in stores:
 seed=s['seed'];s['width']=round(s['width']-(seed%4)*.045,4);s['depth']=round(s['depth']-((seed>>3)%4)*.15,4);s['height']=round(3.3+((seed>>6)%5)*.08,3);s['layoutVariation']=1
out={'version':1,'status':'Supported mapped commercial buildings only; unsupported categories and unfit rooms retained for review','source':'Existing destination OSM tags, road geometry and generated building footprints','stores':stores,'review':review};(G/'walkin-stores/rollout.json').write_text(json.dumps(out,separators=(',',':')));print('Supported rollout',len(stores),'review',len(review));print([(q['name'],q['category'],q['width'],q['depth']) for q in stores]);print([(q['buildingId'],q['reason']) for q in review])
