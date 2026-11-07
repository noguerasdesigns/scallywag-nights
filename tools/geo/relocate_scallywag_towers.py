"""Anchor the existing landmark to the mapped Aston Martin Residences site."""
import json,pathlib
from pyproj import Transformer
from shapely.geometry import Polygon,shape,box,Point
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';raw=json.loads((G/'cache/miami_osm_overpass.json').read_text());runtime=json.loads((G/'brickell/runtime.json').read_text());feature=next(e for e in raw['elements'] if e['type']=='way' and e['id']==995059087);t=Transformer.from_crs('EPSG:4326',runtime['crs'],always_xy=True)
points=[]
for p in feature['geometry']:
 x,n=t.transform(p['lon'],p['lat']);points.append((x,-n))
footprint=Polygon(points);center=footprint.centroid
# Four metres towards the river keeps the unchanged main tower clear of the northern road.
x,z=center.x,center.y+4
anchor={'source':'scallywag-towers','lot':'w995059087','x':x,'z':z,'yaw':0,'scale':1,'secret':True,'referenceName':'Aston Martin Residences','referenceAddress':'300 Biscayne Boulevard Way, Miami, FL 33131','referenceURL':'https://www.astonmartinresidences.com/location','osmId':'w995059087','siteOffsetMetres':[0,4],'note':'Existing fictional tower retained unchanged on the real site; waterfront podium extends over the river without changing coastline geometry.'}
assert footprint.covers(Point(x,z));assert not shape(runtime['roadSurface']).intersects(box(x-19,z-24,x+21,z+24))
removed=[]
for file in ['layout.json','runtime.json']:
 p=G/'brickell'/file;data=json.loads(p.read_text());old=data['tower'];data['tower']=anchor
 # Only remove ordinary duplicate instances on this landmark site, never original architecture.
 duplicates=[q for q in data.get('infillPlacements',[]) if q['lot']==anchor['lot']];removed.extend(q['instanceId'] for q in duplicates)
 data['infillPlacements']=[q for q in data.get('infillPlacements',[]) if q['lot']!=anchor['lot']]
 data['buildingPlacements']=[q for q in data.get('buildingPlacements',[]) if q['id'] not in removed and not q.get('generated')]
 for q in data.get('lotStatus',[]):
  if q['id']==anchor['lot']:q['status']='private-landmark';q['secret']=True
 p.write_text(json.dumps(data,separators=(',',':')))
(G/'scallywag-tower-site.json').write_text(json.dumps(anchor,indent=2)+'\n')
print('Scallywag Towers moved to',anchor['lot'],x,z,'; replaced ordinary duplicate:',sorted(set(removed)))
