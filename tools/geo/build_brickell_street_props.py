"""Relocate complete original street-prop components. No model/material generation."""
import json,pathlib,base64,struct,math,collections,hashlib
import numpy as np
from shapely.geometry import shape,LineString,Point,Polygon,box,mapping
from shapely.ops import unary_union,nearest_points
from shapely.prepared import prep
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';D=G/'brickell';layout=json.loads((D/'layout.json').read_text());runtime=json.loads((D/'runtime.json').read_text());source=json.loads((D/'source-inventory.json').read_text())['streetProps'];encoded=(R/'models/cyber/street.glb.txt').read_bytes();raw=base64.b64decode(encoded);size=struct.unpack_from('<I',raw,12)[0];gl=json.loads(raw[20:20+size]);binary=memoryview(raw)[28+size:];dtype={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'};dims={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
def accessor(index):
 a=gl['accessors'][index];v=gl['bufferViews'][a['bufferView']];dt=np.dtype(dtype[a['componentType']]);n=dims[a['type']];arr=np.ndarray((a['count'],n),dtype=dt,buffer=binary,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',dt.itemsize*n),dt.itemsize)).copy()
 if a.get('normalized'):
  arr=arr.astype(float)/np.iinfo(dt).max
  if dt.kind=='i':arr=np.maximum(arr,-1)
 return arr
owners={};anchors=[];anchor_ids=[]
for i,b in enumerate(source['solids']):
 x=(b[0]+b[1])/2;z=(b[2]+b[3])/2;id='solid:'+str(i);owners[id]={'id':id,'from':[x,z],'collider':b,'kind':'lamp' if i<len(source['lamps']) else 'street-prop','groundBounds':[b[0]-x,b[1]-x,b[2]-z,b[3]-z]};anchors.append([x,z]);anchor_ids.append(id)
for i,head in enumerate(source['lamps']):anchors.append([head[0],head[2]]);anchor_ids.append('solid:'+str(i));owners['solid:'+str(i)]['head']=head
for kind in ['manholes','steam']:
 for i,p in enumerate(source[kind]):id=kind+':'+str(i);owners[id]={'id':id,'from':p,'kind':kind,'groundBounds':[-.6,.6,-.6,.6]}
anchors=np.array(anchors);parts=[];mesh_counts={};crowns={};unassigned=[]
# The authored street GLB has one named material primitive per node, with scale/translation transforms only.
nodes=sorted([n for n in gl['nodes'] if 'mesh'in n],key=lambda n:n.get('name')!='CROWNSHAFT')
for node in nodes:
 name=node['name']
 if name in ['ASPHALT','PAVERS','KERB','MARK_Y','MARK_W']:continue
 assert not node.get('rotation') and not node.get('matrix'),'Unexpected source transform; stop rather than alter the model'
 mesh=gl['meshes'][node['mesh']];assert len(mesh['primitives'])==1;p=mesh['primitives'][0];positions=accessor(p['attributes']['POSITION']).astype(float)*np.array(node.get('scale',[1,1,1]))+np.array(node.get('translation',[0,0,0]));faces=accessor(p['indices']).astype(int).reshape(-1,3);mesh_counts[name]={'vertices':len(positions),'indices':int(faces.size)};parent=list(range(len(positions)));weld={}
 def find(a):
  while parent[a]!=a:parent[a]=parent[parent[a]];a=parent[a]
  return a
 def join(a,b):
  a=find(a);b=find(b)
  if a!=b:parent[b]=a
 for i,pos in enumerate(positions):
  key=tuple(np.round(pos,5))
  if key in weld:join(i,weld[key])
  else:weld[key]=i
 for a,b,c in faces:join(int(a),int(b));join(int(a),int(c))
 components=collections.defaultdict(list)
 for face in faces:components[find(int(face[0]))].append(face)
 buckets=collections.defaultdict(list)
 for component in components.values():
  ids=np.array(component).reshape(-1);points=positions[np.unique(ids)];center=(points.min(axis=0)+points.max(axis=0))/2
  if name=='PUDDLE':
   id='puddle:'+str(sum(q.startswith('puddle:') for q in owners));owners[id]={'id':id,'from':[float(center[0]),float(center[2])],'kind':'puddle','groundBounds':[float(points[:,0].min()-center[0]),float(points[:,0].max()-center[0]),float(points[:,2].min()-center[2]),float(points[:,2].max()-center[2])]}
  elif name=='MANHOLE':id=min((q for q in owners if q.startswith('manholes:')),key=lambda q:math.dist(owners[q]['from'],[center[0],center[2]]))
  elif name=='FROND':
   id=min(crowns,key=lambda key:float(np.min(np.sum((points-crowns[key])**2,axis=1))))
  else:
   index=int(np.argmin(np.sum((anchors-center[[0,2]])**2,axis=1)));id=anchor_ids[index]
   if name=='CROWNSHAFT':crowns[id]=np.array([center[0],points[:,1].max(),center[2]])
  if id not in owners:unassigned.append({'mesh':name,'vertices':len(ids)});continue
  buckets[id].extend(int(i) for i in ids);low=points[points[:,1]<2]
  if len(low) and name not in ['PUDDLE','MANHOLE']:
   o=owners[id];x,z=o['from'];b=o['groundBounds'];o['groundBounds']=[min(b[0],float(low[:,0].min()-x)),max(b[1],float(low[:,0].max()-x)),min(b[2],float(low[:,2].min()-z)),max(b[3],float(low[:,2].max()-z))]
 for owner,indices in buckets.items():parts.append({'mesh':name,'owner':owner,'indices':indices})
print('Source owners',len(owners),'parts',len(parts),'crowns',len(crowns),flush=True)
land=shape(layout['land']);extent=shape(layout['extent']);roads=[r for r in runtime['roads'] if LineString(r['pts']).intersects(extent) and not r.get('bridge') and not r.get('tunnel') and r.get('highway') not in ['motorway','motorway_link','trunk','trunk_link']];road_surface=shape(runtime['roadSurface']);sidewalk=shape(runtime['sidewalkSurface']);forbidden=unary_union([shape(q['footprint']) for q in layout['lotStatus']]+[box(layout['tower']['x']-25,layout['tower']['z']-40,layout['tower']['x']+65,layout['tower']['z']+60)]);land_test=prep(land);road_test=prep(road_surface);building_test=prep(forbidden);sidewalk_test=prep(sidewalk);sites=[];road_sites=[];seen=set()
for r in roads:
 line=LineString(r['pts'])
 for distance in np.arange(3,line.length,10):
  center=line.interpolate(float(distance));a=line.interpolate(max(0,float(distance)-.5));b=line.interpolate(min(line.length,float(distance)+.5));dx=b.x-a.x;dz=b.y-a.y;length=math.hypot(dx,dz)
  if length<.01:continue
  road_sites.append({'p':center,'heading':math.atan2(dx,dz),'road':r['id']})
  for side in [-1,1]:
   for margin in [1.1,1.6,2.1,2.6,3.2]:
    offset=r['width']/2+margin;q=Point(center.x+side*dz/length*offset,center.y-side*dx/length*offset);key=(round(q.x/2),round(q.y/2))
    if key in seen or not extent.covers(q) or not land_test.covers(q) or building_test.covers(q) or road_test.covers(q):continue
    seen.add(key);sites.append({'p':q,'heading':math.atan2(center.x-q.x,center.y-q.y),'road':r['id']})
occupied=collections.defaultdict(list)
def occupied_intersects(poly):
 x0,z0,x1,z1=poly.bounds
 return any(other.intersects(poly) for x in range(math.floor(x0/10),math.floor(x1/10)+1) for z in range(math.floor(z0/10),math.floor(z1/10)+1) for other in occupied[x,z])
def occupy(poly):
 x0,z0,x1,z1=poly.bounds
 for x in range(math.floor(x0/10),math.floor(x1/10)+1):
  for z in range(math.floor(z0/10),math.floor(z1/10)+1):occupied[x,z].append(poly)
inv=json.loads((D/'source-inventory.json').read_text())['buildings'];targets={q['n']:q for q in layout['placements']};placements=[];review=[]
for owner in sorted(owners.values(),key=lambda o:(o['kind']!='lamp',-((o['groundBounds'][1]-o['groundBounds'][0])*(o['groundBounds'][3]-o['groundBounds'][2])))):
 x,z=owner['from'];source_building=min(inv,key=lambda b:math.hypot(x-b['cx'],z-b['cz']));target=targets[source_building['n']];on_road=owner['kind'] in ['puddle','manholes'];candidates=road_sites if on_road else sites;old_road=min([(abs(x-r),[r,z]) for r in [-130,-78,-26,26,78,130]]+[(abs(z-r),[x,r]) for r in [-130,-78,-26,26,78,130]],key=lambda q:q[0])[1];old_heading=math.atan2(old_road[0]-x,old_road[1]-z)
 if owner['kind']=='lamp':old_heading=math.atan2(owner['head'][0]-x,owner['head'][2]-z)
 if on_road:old_heading+=math.pi/2
 found=None
 for site in sorted(candidates,key=lambda q:(q['p'].x-target['x'])**2+(q['p'].y-target['z'])**2):
  q=site['p'];yaw=site['heading']-old_heading;c=math.cos(yaw);s=math.sin(yaw);x0,x1,z0,z1=owner['groundBounds'];poly=Polygon([(q.x+c*dx+s*dz,q.y-s*dx+c*dz) for dx,dz in [(x0,z0),(x1,z0),(x1,z1),(x0,z1)]])
  if not land_test.covers(poly) or building_test.intersects(poly) or occupied_intersects(poly.buffer(.45)):continue
  if (on_road and not road_test.covers(poly)) or (not on_road and road_test.intersects(poly)):continue
  ground=.04 if on_road else .06 if sidewalk_test.covers(q) else .02;dy=ground if on_road else ground-.18;found={'id':owner['id'],'kind':owner['kind'],'from':owner['from'],'to':[q.x,q.y],'yaw':yaw,'dy':dy,'scale':1,'footprint':mapping(poly),'road':site['road']};occupy(poly.buffer(.45));break
 if found:placements.append(found)
 else:review.append({'id':owner['id'],'reason':'No clear real street-edge/road site for the complete unscaled source prop; retained in legacy layer.'})
result={'sourceAsset':'models/cyber/street.glb.txt','sourceSHA256':hashlib.sha256(encoded).hexdigest(),'sourceMeshes':mesh_counts,'owners':list(owners.values()),'parts':parts,'placements':placements,'review':review,'unassigned':unassigned,'scale':1,'attribution':'© OpenStreetMap contributors'}
(D/'street-props.json').write_text(json.dumps(result,separators=(',',':')));print(json.dumps({'sourceOwners':len(owners),'completeComponents':len(parts),'placed':len(placements),'held':len(review),'unassigned':len(unassigned),'sidewalkSites':len(sites)}))
