"""Persistent survey of registered shops and commercial atlas frontages. No city geometry is written.
Run with the authoring Shapely environment from the Unity project root.
"""
import collections, hashlib, json, math, struct
from pathlib import Path
from shapely.geometry import Polygon, Point
from shapely.strtree import STRtree
root=Path('Assets/StreamingAssets/City')
world=json.loads((root/'world.json').read_text())
complete={'convenience','boutique','sneaker','gun','pawn','restaurant','cafeteria','fastfood','bar','nightclub'}
def room(store):
 nx,nz=store['inward'];length=math.hypot(nx,nz);nx/=length;nz/=length;ux,uz=nz,-nx;ox,oz=store['origin'];w=store['width']/2;d=store['depth']
 return Polygon([(ox+ux*x+nx*y,oz+uz*x+nz*y)for x,y in [(-w,0),(w,0),(w,d),(-w,d)]])
stores=list(world['stores']);polygons=[room(s)for s in stores];templates={s['id']:s for s in stores};rejected=[];new=[]
for filename in ['critical-storefronts.json','storefront-replication.json']:
 p=root/filename
 if not p.exists():continue
 for placement in json.loads(p.read_text())['replicas']:
  store=placement['store'];source=templates.get(placement['templateId'])
  if source is None:rejected.append({'id':store['id'],'reason':'missing approved template'});continue
  footprint=room(store)
  if any(footprint.intersection(poly).area>.05 for poly in polygons if footprint.bounds[0]<=poly.bounds[2]and footprint.bounds[2]>=poly.bounds[0]and footprint.bounds[1]<=poly.bounds[3]and footprint.bounds[3]>=poly.bounds[1]):
   rejected.append({'id':store['id'],'reason':'overlaps existing business'});continue
  stores.append(store);polygons.append(footprint);new.append(store['id'])
records=[];index=STRtree([Point(s['origin'])for s in stores]);counts=collections.Counter();names=['BODEGA','TACOS','PAWN','BARBER'];categories=['convenience','restaurant','pawn','barber'];tiny=collections.Counter();residential=collections.Counter()
for source in stores:
 status='complete_and_functional'if source['category']in complete else'real_interior_incomplete'
 counts[status]+=1
 records.append({'id':source['id'],'name':source['name'],'category':source['category'],'zone':source['zone'],'position':source['origin'],'status':status,'registered':True,'newInstance':source['id']in new,'verification':'approved_builder_and_spatial_survey'if status=='complete_and_functional'else'approved_detailed_fitout_missing'})
for path in sorted((root/'cells').glob('*.bin')):
 if path.name.startswith('._'):continue
 data=path.read_bytes();offset=6
 for layer in range(struct.unpack_from('<H',data,4)[0]):
  kind,zone,lines,nv,ni=struct.unpack_from('<BBBII',data,offset);offset+=11
  if kind==9 and not lines:
   points=[struct.unpack_from('<fff',data,offset+i*12)for i in range(nv)];uv=[struct.unpack_from('<ff',data,offset+nv*12+i*8)for i in range(nv)];indices=struct.unpack_from('<'+'I'*ni,data,offset+nv*28)
   for q in range(0,ni,6):
    bottom=[i for i in set(indices[q:q+6])if points[i][1]<.2]
    if len(bottom)!=2:continue
    ia,ib=sorted(bottom,key=lambda i:uv[i][0]);a,b=points[ia],points[ib];u0,u1=uv[ia][0],uv[ib][0];length=math.dist((a[0],a[2]),(b[0],b[2]))
    if zone not in(0,1,2,4):residential[zone]+=1;continue
    if length<3.5 or u1-u0<.01:tiny[zone]+=1;continue
    axis=((b[0]-a[0])/length,(b[2]-a[2])/length)
    for slot in range(math.floor(u0),math.ceil(u1)):
     left,right=max(u0,slot),min(u1,slot+1);centre=slot+.5
     if not left<=centre<=right:continue # no whole commercial identity on a clipped texture fragment
     position=[a[0]+(b[0]-a[0])*(centre-u0)/(u1-u0),a[2]+(b[2]-a[2])*(centre-u0)/(u1-u0)]
     width=(right-left)/(u1-u0)*length
     if width<3.5:tiny[zone]+=1;continue
     match=None
     for i in index.query(Point(position).buffer(35)):
      store=stores[int(i)];f=store['inward'];norm=math.hypot(*f);normal=(f[0]/norm,f[1]/norm)
      if abs(axis[0]*normal[0]+axis[1]*normal[1])>.02:continue
      delta=(position[0]-store['origin'][0],position[1]-store['origin'][1]);off=abs(delta[0]*normal[0]+delta[1]*normal[1]);along=abs(delta[0]*normal[1]-delta[1]*normal[0])
      if off<.15 and along+width*.47<=store['width']/2+.12:match=store;break
     if match:
      counts['atlas_frontages_replaced_by_real_business']+=1;continue
     status='fake_interior';counts[status]+=1
     records.append({'id':f'facade/{path.stem}/{layer}/{q//6}/{slot}','name':names[slot%4],'category':categories[slot%4],'zone':zone,'position':[round(x,3)for x in position],'width':round(width,3),'tangent':[round(x,6)for x in axis],'status':status,'registered':False,'verification':'commercial_name_and_silhouette_in_ground_atlas'})
  offset+=nv*28+ni*4
manifest={'version':1,'auditComplete':False,'scope':'Registered businesses and commercial ground-atlas identities. Generated Little Havana facade signs require a separate pass.','sourceWorldSha256':hashlib.sha256((root/'world.json').read_bytes()).hexdigest(),'totals':dict(counts),'registeredBusinesses':len(stores),'originalBusinesses':len(world['stores']),'newNonoverlappingInstances':len(new),'invalidNarrowTextureMappingsByZone':dict(tiny),'noncommercialGroundBandsByZone':dict(residential),'missingDetailedPrefabCategories':sorted({r['category']for r in records if r['status']=='real_interior_incomplete'}),'rejectedPlacements':rejected,'businesses':records}
(root/'business-registry.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2))
print(json.dumps({k:v for k,v in manifest.items()if k not in['businesses','rejectedPlacements']},ensure_ascii=False,indent=2))
