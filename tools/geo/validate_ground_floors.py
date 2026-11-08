from pathlib import Path
import json
from shapely.geometry import Polygon
R=Path(__file__).resolve().parents[2];G=R/'geodata'
data=json.loads((G/'ground-floors/manifest.json').read_text());buildings={q['id']:q for f in (G/'density').glob('*.json') for q in json.loads(f.read_text()).get('buildings',[])}
assert len(data['entries'])==len(buildings)==4557
assert len(data['pilot'])==10
assert set(data['counts'])=={'residential','office','hotel','commercial','apartment','industrial'}
count=0
for entry in data['entries']:
    q=buildings[entry['id']];assert 2.7<entry['height']<q['height']
    s=entry.get('lobby')
    if not s:continue
    p=Polygon(q['footprint']['coordinates'][0],q['footprint']['coordinates'][1:]);world=lambda x,z:(s['origin'][0]+s['u'][0]*x+s['inward'][0]*z,s['origin'][1]+s['u'][1]*x+s['inward'][1]*z)
    room=Polygon([world(-s['width']/2,.02),world(s['width']/2,.02),world(s['width']/2,s['depth']),world(-s['width']/2,s['depth'])]);assert p.buffer(.001).covers(room),s['id'];assert s['height']+.1<q['height'];count+=1
print('PASS:',len(buildings),'unchanged footprint records;',count,'contained street-facing lobbies; six categories; ten pilot buildings.')
