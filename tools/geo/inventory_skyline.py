"""Recover existing skyline assemblies from material-batched source GLB, without regenerating meshes."""
import json,pathlib,base64,struct,hashlib,collections,math
import numpy as np
R=pathlib.Path(__file__).resolve().parents[2];D=R/'geodata/brickell';encoded=(R/'models/cyber/city.glb.txt').read_bytes();raw=base64.b64decode(encoded);size=struct.unpack_from('<I',raw,12)[0];j=json.loads(raw[20:20+size]);binary=memoryview(raw)[28+size:];dt={5120:'i1',5121:'u1',5122:'<i2',5123:'<u2',5125:'<u4',5126:'<f4'}
def accessor(i):
 a=j['accessors'][i];v=j['bufferViews'][a['bufferView']];dtype=np.dtype(dt[a['componentType']]);n={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}[a['type']];out=np.ndarray((a['count'],n),dtype=dtype,buffer=binary,offset=v.get('byteOffset',0)+a.get('byteOffset',0),strides=(v.get('byteStride',dtype.itemsize*n),dtype.itemsize)).copy()
 if a.get('normalized'):out=np.maximum(out.astype(float)/np.iinfo(dtype).max,-1)
 return out
components=[];counts={};positions_by_mesh={}
for node in j['nodes']:
 name=node.get('name','')
 if not(name.startswith('SKY_')or name.startswith('NEON_')or name=='ROOF'):continue
 p=j['meshes'][node['mesh']]['primitives'][0];positions=accessor(p['attributes']['POSITION'])*np.array(node.get('scale',[1,1,1]))+np.array(node.get('translation',[0,0,0]));positions_by_mesh[name]=positions;faces=accessor(p['indices']).astype(int).reshape(-1,3);parent=list(range(len(positions)));weld={};counts[name]={'vertices':len(positions),'indices':int(faces.size)}
 def find(a):
  while parent[a]!=a:parent[a]=parent[parent[a]];a=parent[a]
  return a
 def join(a,b):
  a=find(a);b=find(b)
  if a!=b:parent[b]=a
 for i,xyz in enumerate(positions):
  key=tuple(np.round(xyz,5))
  if key in weld:join(i,weld[key])
  else:weld[key]=i
 for a,b,c in faces:join(int(a),int(b));join(int(a),int(c))
 groups=collections.defaultdict(list)
 for face in faces:groups[find(int(face[0]))].extend(int(i)for i in face)
 for ids in groups.values():
  xyz=positions[np.unique(ids)];lo=xyz.min(axis=0);hi=xyz.max(axis=0);components.append({'mesh':name,'indices':ids,'lo':lo.tolist(),'hi':hi.tolist(),'center':((lo+hi)/2).tolist()})
assets=[]
for component in [c for c in components if c['mesh'].startswith('SKY_')]:
 x,y,z=component['center'];asset=next((a for a in assets if math.hypot(a['cx']-x,a['cz']-z)<.03),None)
 if not asset:asset={'n':'skyline:'+str(len(assets)),'name':'Original skyline '+str(len(assets)),'cx':x,'cz':z,'width':0,'depth':0,'height':0,'tiers':[],'parts':[]};assets.append(asset)
 asset['width']=max(asset['width'],component['hi'][0]-component['lo'][0]);asset['depth']=max(asset['depth'],component['hi'][2]-component['lo'][2]);asset['height']=max(asset['height'],component['hi'][1]);asset['tiers'].append({'x0':component['lo'][0]-x,'x1':component['hi'][0]-x,'z0':component['lo'][2]-z,'z1':component['hi'][2]-z,'y0':component['lo'][1],'h':component['hi'][1]});asset['parts'].append({'mesh':component['mesh'],'indices':component['indices']})
original=json.loads((D/'source-inventory.json').read_text())['buildings']
def belongs_to_original(c):
 x,y,z=c['center'];return any(math.hypot(max(b['cx']-b['width']/2-x,0,x-b['cx']-b['width']/2),max(b['cz']-b['depth']/2-z,0,z-b['cz']-b['depth']/2))<3 for b in original if b['n']!=1)
held=[]
for c in components:
 if c['mesh'].startswith('SKY_')or c['hi'][1]<30 or belongs_to_original(c):continue
 def score(a):
  x,y,z=c['center'];center=math.hypot(x-a['cx'],z-a['cz']);base=min(a['tiers'],key=lambda t:t['y0']);top=a['height'];lo,hi=c['lo'],c['hi']
  # Roof/crown/beacon centers match their source tower; vertical strips match a base corner and tier height.
  if center<.1:return center
  dx=abs(abs(x-a['cx'])-a['width']/2);dz=abs(z-(a['cz']+a['depth']/2));height=abs(hi[1]-(base['h']-1));return dx+dz+height
 a=min(assets,key=score);value=score(a)
 if value<1.0:a['parts'].append({'mesh':c['mesh'],'indices':c['indices']})
 else:held.append({'mesh':c['mesh'],'center':c['center'],'reason':'Ambiguous skyline detail; source retained for review.','score':value})
for a in assets:
 points=np.concatenate([positions_by_mesh[p['mesh']][np.unique(p['indices'])] for p in a['parts']]);lo=points.min(axis=0)-[a['cx'],0,a['cz']];hi=points.max(axis=0)-[a['cx'],0,a['cz']];a['modelBounds']={'min':lo.tolist(),'max':hi.tolist(),'dimensions':(hi-lo).tolist()};a['scale']=1;a['districtHint']='Brickell Key' if a['cx']>200 and abs(a['cz'])<80 else 'Brickell skyline'
result={'sourceAsset':'models/cyber/city.glb.txt','sourceSHA256':hashlib.sha256(encoded).hexdigest(),'sourceMeshes':counts,'assets':assets,'heldParts':held};(D/'skyline-assets.json').write_text(json.dumps(result,separators=(',',':')));print(json.dumps({'existingSkylineAssets':len(assets),'parts':sum(len(a['parts'])for a in assets),'heldDetails':len(held),'keyAssets':sum(a['districtHint']=='Brickell Key'for a in assets)}))

inventory=R/'geodata/migration/cyberpunk-city-inventory.json'
if inventory.exists():
 record=json.loads(inventory.read_text());record['originalSkylineAssets']=[{k:v for k,v in a.items()if k!='parts'} for a in assets];inventory.write_text(json.dumps(record,indent=1))
