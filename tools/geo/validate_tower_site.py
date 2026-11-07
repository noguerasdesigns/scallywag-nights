"""Validate the privately mapped tower's actual Miami landmark anchor."""
import json,pathlib,hashlib
from shapely.geometry import Polygon,Point,shape,box
from pyproj import Transformer
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';r=json.loads((G/'brickell/runtime.json').read_text());site=r['tower'];raw=json.loads((G/'cache/miami_osm_overpass.json').read_text());e=next(e for e in raw['elements'] if e['type']=='way' and e['id']==995059087);t=Transformer.from_crs('EPSG:4326',r['crs'],always_xy=True);pts=[]
for p in e['geometry']:
 x,n=t.transform(p['lon'],p['lat']);pts.append((x,-n))
assert site['lot']=='w995059087' and site['secret'] and site['scale']==1
assert Polygon(pts).covers(Point(site['x'],site['z']))
assert not shape(r['roadSurface']).intersects(box(site['x']-19,site['z']-24,site['x']+21,site['z']+24))
assert not any(q['lot']==site['lot'] for q in r['placements']+r['backgroundPlacements']+r['infillPlacements'])
reserved=box(site['x']-25,site['z']-40,site['x']+65,site['z']+60)
for q in r['buildingPlacements']:assert not shape(q['footprint']).intersects(reserved),'Competing building on tower site'
inventory=json.loads((G/'migration/cyberpunk-city-inventory.json').read_text());asset=next(a for a in inventory['assets'] if a['file']=='models/cyber/tower.glb.txt');assert hashlib.sha256((R/asset['file']).read_bytes()).hexdigest()==asset['sha256']
assert len(r['placements'])==35 and len(r['backgroundPlacements'])==71
print('PASS: Scallywag Towers sits inside actual Aston Martin footprint, main body clears mapped roads, private site has no duplicate buildings, original tower asset unchanged.')
