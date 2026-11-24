"""Reproduce the facade-to-approved-store survey. Requires Shapely (offline authoring only).
Reads original city meshes and world data. Writes only the placement manifest.
Building shells, geography, source businesses and music assets remain untouched.
"""
import struct,json,math,collections
from pathlib import Path
from shapely.geometry import Polygon,LineString,Point,MultiPoint
from shapely.ops import unary_union
root=Path('Assets/StreamingAssets/City');w=json.loads((root/'world.json').read_text());roof=collections.defaultdict(list);walls=[];walk=[]
for f in sorted((root/'cells').glob('*.bin')):
 if f.name.startswith('._'):continue
 b=f.read_bytes();pos=6
 for _ in range(struct.unpack_from('<H',b,4)[0]):
  kind,sub,line,nv,ni=struct.unpack_from('<BBBII',b,pos);pos+=11
  if kind in(3,4,7,9) and not line:
   pts=[struct.unpack_from('<fff',b,pos+i*12) for i in range(nv)];uv2=[struct.unpack_from('<ff',b,pos+nv*20+i*8)for i in range(nv)];ix=struct.unpack_from('<'+'I'*ni,b,pos+nv*28)
   if kind==9:
    for j in range(0,ni,6):
     ids=list(set(ix[j:j+6]));low=[pts[i] for i in ids if pts[i][1]<.2]
     if len(low)!=2:continue
     a,c=low;length=math.dist((a[0],a[2]),(c[0],c[2]));key=tuple(round(t,5)for t in uv2[ids[0]])
     if length>=8:walls.append((key,sub,(a[0],a[2]),(c[0],c[2]),length))
   else:
    for j in range(0,ni,3):
     ids=ix[j:j+3];p=[pts[i]for i in ids]
     if kind==7 and max(q[1]for q in p)-min(q[1]for q in p)>.02:continue
     poly=Polygon([(q[0],q[2])for q in p])
     if not poly.is_valid or poly.area<.02:continue
     if kind==7:roof[tuple(round(t,5)for t in uv2[ids[0]])].append(poly)
     else:walk.append(poly)
  pos+=nv*28+ni*4
print('wall candidates',len(walls),'buildings',len(roof),flush=True)
roof={key:unary_union(parts).buffer(.04)for key,parts in roof.items()};walk=unary_union(walk)
source=w['stores'];existing=MultiPoint([s['origin'] for s in source]);templates=[s for s in source if s['category'] in ['convenience','restaurant','bar','boutique','sneaker','cafeteria','barber','electronics','tattoo']]
from shapely.strtree import STRtree

def footprint(store):
 ox,oz=store['origin'];nx,nz=store['inward'];norm=math.hypot(nx,nz);nx/=norm;nz/=norm;ux,uz=nz,-nx
 return Polygon([(ox+ux*x+nx*z,oz+uz*x+nz*z)for x,z in [(-store['width']/2,0),(store['width']/2,0),(store['width']/2,store['depth']),(-store['width']/2,store['depth'])]])
existing_rooms=[footprint(store).buffer(.25) for store in source];room_index=STRtree(existing_rooms)
occupied=[];occupied_index=None;indexed_count=0;result=[];skip=collections.Counter()
for key,zone,a,b,length in sorted(walls,key=lambda x:-x[4]):
 if zone not in(1,2,3,4,5):continue
 poly=roof.get(key)
 if poly is None:continue
 ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;nx,nz=-uz,ux;mid=((a[0]+b[0])/2,(a[1]+b[1])/2)
 if not poly.contains(Point(mid[0]+nx,mid[1]+nz)):nx,nz=-nx,-nz
 # Full frontages can host several independent instances. Never occupy an existing shop's room.
 centres=[length/2]+[float(x)for x in range(5,int(length)-4,3)]
 for along in centres:
  mid=(a[0]+ux*along,a[1]+uz*along)
  if walk.distance(Point(mid[0]-nx,mid[1]-nz))>3:skip['no accessible pavement']+=1;continue
  choices=sorted(templates,key=lambda st:(st['zone']!=zone,(len(result)*7+st['seed'])%997))
  chosen=None;chosen_room=None
  for st in choices:
   width,depth=st['width'],st['depth']
   if key[1]<st['height']+.15 or along-width/2<.18 or along+width/2>length-.18:continue
   room=Polygon([(mid[0]+ux*sign*width/2+nx*z,mid[1]+uz*sign*width/2+nz*z)for sign,z in [(-1,.2),(1,.2),(1,depth),(-1,depth)]])
   if not poly.covers(room):continue
   if any(room.intersects(existing_rooms[int(i)]) for i in room_index.query(room)):continue
   if len(occupied)-indexed_count>=32:
    occupied_index=STRtree(occupied);indexed_count=len(occupied)
   if occupied_index is not None and any(room.intersects(occupied[int(i)])for i in occupied_index.query(room)):continue
   if any(room.intersects(other)for other in occupied[indexed_count:]):continue
   chosen=st;chosen_room=room;break
  if chosen is None:skip['no nonoverlapping approved template fits']+=1;continue
  store=dict(chosen);store.update(id='replica-'+str(len(result)+1),buildingId='replica-'+str(key[0]),origin=[round(mid[0],3),round(mid[1],3)],u=[round(ux,6),round(uz,6)],inward=[round(nx,6),round(nz,6)],zone=zone)
  result.append({'templateId':chosen['id'],'store':store});occupied.append(chosen_room.buffer(.25))
print('CONVERSIONS',len(result),'districts',collections.Counter(r['store']['zone']for r in result),'types',collections.Counter(r['store']['category']for r in result),'skips',skip,flush=True)

first=['Bay', 'Harbor', 'Palm', 'Coral', 'Mariner', 'Crown', 'Ocean', 'Sable', 'Aster', 'Meridian', 'Lantern', 'Silver', 'Monarch', 'Tide', 'Nova', 'Linden', 'Jade', 'Heron', 'Stone', 'River']
second=['& Pine', '& Salt', '& Steel', 'House', 'Corner', 'Point', 'Lane', 'Terrace', 'Row', 'Square', 'Quay', 'Crest', 'Cove', 'Court', 'Grove', 'Bay', 'Shore', 'Arc', 'East', 'West', 'Landing', 'Gallery', 'Passage', 'Vista', 'Heights', 'Crossing', 'Promenade', 'Orchid', 'Garden', 'Union', 'Circle', 'Quarter', 'Point East', 'Park', 'Overlook', 'Palms', 'Arcade', 'Pavilion', 'Fountain', 'Gate']
spanish=['La Palma', 'Las Brisas', 'El Coral', 'La Luna', 'El Faro', 'La Isla', 'El Patio', 'La Esquina', 'El Jardín', 'La Perla', 'El Sol', 'La Flor', 'El Mar', 'La Estrella', 'El Puerto', 'La Calle', 'El Río', 'La Rosa', 'La Costa', 'El Alba']
extra=['del Mar', 'Azul', 'de Oro', 'del Sol', 'Tropical', 'del Sur', 'del Norte', 'Nuevo', 'Rojo', 'Clásico', 'Real', 'del Puerto', 'de la Bahía', 'Dorado', 'del Río', 'de Miami', 'Central', 'de la Palma', 'del Alba', 'de la Costa', 'de la Noche', 'del Cielo', 'del Parque', 'de las Flores', 'del Jardín', 'del Coral', 'del Barrio', 'de la Isla', 'del Faro', 'del Malecón', 'de los Sueños', 'del Sendero', 'del Paseo', 'de las Palmas', 'del Caribe', 'de la Plaza', 'de la Calle', 'del Puente', 'de las Brisas', 'de la Luna']
english={'restaurant': 'Kitchen', 'barber': 'Barbers', 'convenience': 'Market', 'electronics': 'Electronics', 'bar': 'Tavern', 'sneaker': 'Sneakers', 'tattoo': 'Tattoo', 'boutique': 'Atelier', 'cafeteria': 'Café'}
es={'restaurant': 'Cocina', 'barber': 'Barbería', 'convenience': 'Mercado', 'electronics': 'Tecnología', 'bar': 'Bar', 'sneaker': 'Calzado', 'tattoo': 'Tatuajes', 'boutique': 'Moda', 'cafeteria': 'Café'}

used_names={store['name'] for store in source};name_counts=collections.Counter()
for record in result:
 store=record['store'];category=store['category'];index=name_counts[category]
 while True:
  if store['zone']==5:name=es[category]+' '+spanish[index%len(spanish)]+' '+extra[(index//len(spanish))%len(extra)]
  else:name=first[index%len(first)]+' '+second[(index//len(first))%len(second)]+' '+english[category]
  index+=1
  if name not in used_names:break
 store['name']=name;used_names.add(name);name_counts[category]=index
Path('Assets/StreamingAssets/City/storefront-replication.json').write_text(json.dumps({'version':1,'replicas':result},ensure_ascii=False,indent=2))
