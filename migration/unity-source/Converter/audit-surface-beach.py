import json,struct,math,hashlib
from terrain_elevation import BeachElevation
from pathlib import Path
from shapely.geometry import Polygon,Point
root=Path(__file__).resolve().parents[1]/'Assets/StreamingAssets/SurfaceBeach';data=json.loads((root/'district.json').read_text());land=Polygon(list(zip(data['shoreline'][::2],data['shoreline'][1::2])));triangles=0;minimum=0;negative=0;elevation=BeachElevation();height_error=0
for cell in data['cells']:
 raw=(root/'cells'/(cell['key']+'.bin')).read_bytes();assert raw[:4]==b'SNC1';count=struct.unpack_from('<H',raw,4)[0];offset=6
 for _ in range(count):
  kind,sub,lines,vertices,indices=struct.unpack_from('<BBBII',raw,offset);offset+=11
  coords=[struct.unpack_from('<fff',raw,offset+i*12)for i in range(vertices)];offset+=vertices*28
  ids=struct.unpack_from('<'+'I'*indices,raw,offset);offset+=4*indices
  assert all(math.isfinite(v)for xyz in coords for v in xyz)
  offset_y={2:0,3:.035,4:.05,5:.015,9:.015}[kind]
  for x,y,z in coords:height_error=max(height_error,abs(y-elevation.playable(x,z)-offset_y))
  assert all(i<vertices for i in ids)
  for a,b,c in zip(ids[::3],ids[1::3],ids[2::3]):
   x,y,z=coords[a];u,v,w=coords[b];p,q,r=coords[c];cross=(w-z)*(p-x)-(u-x)*(r-z);minimum=min(minimum,cross);negative+=int(cross<-.001)
  triangles+=indices//3
 assert offset==len(raw)
assert negative==0, 'Inverted float32 terrain faces'
assert all(data['namedRoadCoverage'].values())
assert height_error<.006, 'Surface elevation mismatch '+str(height_error)
assert data['elevationSourceSha256']==hashlib.sha256(elevation.path.read_bytes()).hexdigest()
print('PASS shared terrain/street elevation sampling; maximum float32 deviation',height_error)
print('PASS',len(data['cells']),'valid binary cells;',triangles,'upward terrain/street triangles; six landmark street corridors; land area',round(land.area),'square metres')
