from pathlib import Path
import json,math
from shapely.geometry import Polygon,LineString
from shapely.ops import unary_union
r=Path(__file__).resolve().parents[2];pilot=json.loads((r/'geodata/walkin-stores/pilot.json').read_text());rollout=json.loads((r/'geodata/walkin-stores/rollout.json').read_text());data={'stores':pilot['stores']+rollout['stores']+json.loads((r/'geodata/walkin-stores/businesses.json').read_text())['stores']};b={q['id']:q for f in (r/'geodata/density').glob('*.json') if f.name!='report.json' for q in json.loads(f.read_text()).get('buildings',[])};runtime=json.loads((r/'geodata/brickell/runtime.json').read_text());road=unary_union([LineString(q['pts']) for q in runtime['roads'] if q.get('name')=='Southwest 8th Street'])
for s in data['stores']:
 q=b[s['buildingId']];shape=Polygon(q['footprint']['coordinates'][0],q['footprint']['coordinates'][1:]);world=lambda x,z:(s['origin'][0]+s['u'][0]*x+s['inward'][0]*z,s['origin'][1]+s['u'][1]*x+s['inward'][1]*z);room=Polygon([world(-s['width']/2,.02),world(s['width']/2,.02),world(s['width']/2,s['depth']),world(-s['width']/2,s['depth'])]);assert shape.buffer(.001).covers(room),s['id'];assert room.distance(road)<32 if s['id'].startswith('calle-ocho') else True;assert math.dist(s['frontEdge'][0],s['frontEdge'][1])>=s['width']+.7;assert s['height']+.1<q['height'];assert 780<s['origin'][0]<1900 if s['id'].startswith('calle-ocho') else True
print('PASS:',len(data['stores']),'store rooms fit original mapped polygons, preserve footprints and remain below original roofs; Calle Ocho pilot frontage validated.')
