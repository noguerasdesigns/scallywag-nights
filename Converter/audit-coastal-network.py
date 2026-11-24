#!/usr/bin/env python3
"""Check numeric alignment and provenance; physical gameplay requires the Unity probes."""
import hashlib,json,math,sys
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,Point
ROOT=Path(__file__).resolve().parents[1]
chart=json.loads((ROOT/'Assets/StreamingAssets/Coastal/network.json').read_text());fixture=json.loads((ROOT/'ArtSource/Geography/mainland-coordinate-controls.json').read_text());project=Transformer.from_crs('EPSG:4326',chart['crs'],always_xy=True)
failures=[]
def check(name,condition):
 print(('PASS 'if condition else'FAIL ')+name)
 if not condition:failures.append(name)
errors=[math.dist(project.transform(c['lon'],c['lat']),(c['x'],c['z']))for c in fixture['controls']]
check('1,002 original mainland control vertices retain the same coordinate frame',len(errors)>=1002 and max(errors)<.002)
check('elevation reference hash matches',chart['elevationSourceSha256']==hashlib.sha256((ROOT/'Converter/data/south-beach-elevation.json').read_bytes()).hexdigest())
check('original city archive hash matches',chart['sourceWorldSha256']==hashlib.sha256((ROOT/'Assets/StreamingAssets/City/world.json').read_bytes()).hexdigest())
source=Path(sys.argv[1]);check('all source extract hashes match',all(hashlib.sha256((source/t['file']).read_bytes()).hexdigest()==t['sha256']for t in chart['tiles']))
check('mapped approach connections exist',len(chart['anchorPoints'])>=6)
check('road identifiers are unique',len({r['id']for r in chart['roads']})==len(chart['roads']))
check('every road has a complete physical elevation profile',all(len(r['elevations'])*2==len(r['pts'])for r in chart['roads']))
grade=0
for road in chart['roads']:
 for i in range(len(road['elevations'])-1):
  d=math.dist(road['pts'][i*2:i*2+2],road['pts'][i*2+2:i*2+4])
  if d>.01:grade=max(grade,abs(road['elevations'][i+1]-road['elevations'][i])/d)
check('constructed approach profile stays within 4.6 percent including rounding',grade<.046)
reference=json.loads((source/'miami-causeways-official.geojson').read_text());survey=[LineString([project.transform(*p)for p in f['geometry']['coordinates']])for f in reference['features']if f['properties']['ST_NAME']=='MACARTHUR']
distances=[]
for road in chart['roads']:
 if road['name']!='MacArthur Causeway':continue
 for i in range(0,len(road['pts']),2):distances.append(min(line.distance(Point(*road['pts'][i:i+2]))for line in survey))
distances.sort();p95=distances[round((len(distances)-1)*.95)]
check('OSM MacArthur path remains in the independently mapped county corridor',p95<15)
print(json.dumps({'maxNumericControlResidualMetres':max(errors),'maxDesignedGrade':grade,'countyCentrelineDistance95Metres':p95,'roadways':len(chart['roads'])}))
raise SystemExit(bool(failures))
