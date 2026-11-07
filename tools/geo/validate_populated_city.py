"""Verify new architecture belongs to mapped buildings and does not occupy streets or water."""
import json,pathlib
from shapely.geometry import shape,Polygon,Point,LineString
from shapely.ops import unary_union
from shapely.strtree import STRtree
from shapely.prepared import prep
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';r=json.loads((G/'brickell/runtime.json').read_text());land=shape(r['land']);roads=shape(r['roadSurface']);source={};imported_roads=[]
for p in (G/'chunks').glob('*.json'):
 data=json.loads(p.read_text());imported_roads.extend(data['roads'])
 for b in data['buildings']:
  if len(b['pts'])>=3:source[b['id']]=Polygon(b['pts'],b.get('holes',[])).buffer(0)
port=json.loads((G/'portmiami/layout.json').read_text())
for b in port['buildingFootprints']:source.setdefault(b['id'],Polygon(b['points']).buffer(0))
footprints=[];count=0
for cell in r['generatedBuildingIndex']:
 buildings=json.loads((G/'density'/cell['file']).read_text())['buildings'];assert len(buildings)==cell['count']
 for b in buildings:
  p=shape(b['footprint']);assert p.is_valid and p.area>=12
  assert p.difference(source[b['osmId']].buffer(1e-6)).area<1e-5,b['id']+' outside actual footprint'
  outside=p.difference(land.buffer(.005)).area # Projected OSM vertices are stored at millimetre precision.
  overhang=next((v for v in r.get('shorelineOverhangs',[]) if v['id']==b['id']),None)
  assert outside<1e-5 or overhang and overhang.get('sourceVerified') and outside<=overhang['areaOutsideLandM2']+.001,b['id']+' on water'
  if outside>=1e-5:
   assert p.intersection(shape(json.loads((G/'shoreline/miami.json').read_text())['baySurface'])).area<1e-5
   assert p.intersection(shape(json.loads((G/'shoreline/miami.json').read_text())['riverSurface'])).area<1e-5
  assert p.intersection(roads).area<1e-5,b['id']+' on road'
  assert 6<=b['height']<=180;footprints.append(p);count+=1
tree=STRtree(footprints)
for i,p in enumerate(footprints):
 for j in tree.query(p):
  if j>i:assert p.intersection(footprints[int(j)]).area<1e-5,'Overlapping generated buildings'
assert count==len([b for b in r['buildingPlacements'] if b.get('generated')])
assert len(r['junctions'])>0 and all(len(j['names'])>=2 for j in r['junctions'])
assert count>4000
print(f'PASS: {count} footprint-derived buildings, no road/water/building overlaps; {len(r["junctions"])} shared-node named junctions.')

road_support=prep(roads.buffer(.001));land_support=prep(land);samples=0
for road in imported_roads:
 if road.get('tunnel') or (road.get('layer',0)!=0 and not road.get('bridge')) or len(road['pts'])<2:continue
 line=LineString(road['pts'])
 for distance in range(0,int(line.length)+1,20):
  p=line.interpolate(distance)
  if land_support.covers(p):
   assert road_support.covers(p), 'Mapped road missing rendered surface: '+road['id']
   samples+=1
print(f'PASS: {samples} surface samples along imported roads are supported by rendered road geometry.')
