"""Check reserved pad positions against the existing playable geography."""
import json,pathlib
from shapely.geometry import shape,box
from shapely.ops import unary_union
R=pathlib.Path(__file__).resolve().parents[2]
r=json.loads((R/'geodata/brickell/runtime.json').read_text());pads=json.loads((R/'geodata/scallywag-helipads.json').read_text())['stops']
land=shape(r['land']);obstacles=unary_union([shape(r['roadSurface']),*[shape(b['footprint']) for b in r['buildingPlacements']]])
props=json.loads((R/'geodata/brickell/street-props.json').read_text())['placements']
for p in pads:
 pad=box(p['x']-10,p['z']-10,p['x']+10,p['z']+10)
 assert land.covers(pad),p['name']+' pad crosses water'
 assert not obstacles.intersects(pad),p['name']+' pad overlaps road/building'
 assert not any(shape(q['footprint']).intersects(pad) for q in props),p['name']+' pad overlaps existing prop'
assert len({p['id'] for p in pads})==len(pads)==6
print('PASS: all six reserved 20m pads are on land and clear of existing road and building footprints.')
