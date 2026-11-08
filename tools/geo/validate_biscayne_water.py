"""Check shoreline topology, shared floor data, unchanged coverage/roads and visible water clearance."""
import json,pathlib,subprocess,math,argparse
parser=argparse.ArgumentParser(description=__doc__);parser.add_argument("--baseline-ref",help="Optional explicit Git commit for preservation checks; current geometry checks always run");args=parser.parse_args()
from shapely.geometry import shape,Point,box,LineString
from shapely.ops import unary_union
from pyproj import Transformer
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';runtime=json.loads((G/'brickell/runtime.json').read_text());old=json.loads(subprocess.check_output(['git','show',args.baseline_ref+':geodata/brickell/runtime.json'],cwd=R)) if args.baseline_ref else None;source=json.loads((G/'shoreline/miami.json').read_text());land=shape(source['land']);bay=shape(source['bayWater']);river=shape(source['riverWater']);wet=unary_union([bay,river]);bay_surface=shape(source['baySurface']);river_surface=shape(source['riverSurface']);visible=unary_union([bay_surface,river_surface]);extent=box(*runtime['bounds']);transform=Transformer.from_crs('EPSG:4326',runtime['crs'],always_xy=True)
def point(lon,lat):x,y=transform.transform(lon,lat);return Point(x,-y)
water_controls={'Downtown-Port channel':(-80.182,25.778),'west Dodge channel':(-80.181,25.774),'river mouth':(-80.1865,25.7705),'north Dodge water':(-80.172,25.78)}
for name,gps in water_controls.items():assert wet.covers(point(*gps)) and not land.covers(point(*gps)),name
for name,gps in {'Downtown':(-80.189,25.776),'Brickell':(-80.194,25.761),'Dodge Island':(-80.170,25.774),'Watson Island':(-80.1749,25.785),'Brickell Key':(-80.1845,25.767)}.items():assert land.covers(point(*gps)),name
parts=list(land.geoms) if land.geom_type=='MultiPolygon' else [land];dodge=next(p for p in parts if p.covers(point(-80.170,25.774)));main=next(p for p in parts if p.covers(point(-80.194,25.761)));assert dodge!=main and dodge.distance(main)>20,'Dodge must be separate from mainland';assert dodge.buffer(1).difference(dodge).intersection(extent).difference(wet).area<1e-6,'Dodge shoreline surrounded by water'
assert land.is_valid and bay.is_valid and river.is_valid;assert land.intersection(wet).area<1e-6;assert extent.symmetric_difference(unary_union([land,wet])).area<1e-5;assert river.distance(bay)==0 and river.boundary.intersection(bay.boundary).length>5,'River joins Bay'
allowed={'land','riverWater','bayWater','waterLevels','shorelineSource','shorelineRevision','shorelineOverhangs'}
for key in (set(old)|set(runtime)) if old is not None else []:
 if key not in allowed:assert old.get(key)==runtime.get(key),'Protected runtime field changed: '+key
assert source['waterLevels']['bay']==-.08 and source['waterLevels']['river']==-.35 and source['waterLevels']['horizon']==-.5
assert source['bounds']==runtime['bounds'];assert source['waterLevels']==runtime['waterLevels']
if old is not None:assert runtime['bounds']==old['bounds'] and runtime['chunks']==old['chunks']
for tile in runtime['chunks']:
 path=G/'brickell/chunks'/tile['file'];d=json.loads(path.read_text());cell=box(tile['x']*250,tile['z']*250,(tile['x']+1)*250,(tile['z']+1)*250)
 for key,geo in [('land',land),('water',bay_surface),('river',river_surface)]:assert shape(d[key]).symmetric_difference(geo.intersection(cell)).area<1e-5,'Shared chunk mismatch '+tile['file']+' '+key
 if old is None:continue
 before=json.loads(subprocess.check_output(['git','show',args.baseline_ref+':geodata/brickell/chunks/'+tile['file']],cwd=R))
 for key in set(before)|set(d):
  if key not in ['land','water','river']:assert before.get(key)==d.get(key),'Nonwater tile changed '+tile['file']+' '+key
bridges=unary_union([LineString(q['pts']).buffer(q['width']/2,cap_style=2,join_style=2) for q in runtime['roads'] if q.get('bridge') or q.get('tags',{}).get('bridge')=='yes']);grade=shape(runtime['roadSurface']).difference(bridges);assert visible.intersection(grade).area<1e-5
for q in runtime['buildingPlacements']:assert visible.intersection(shape(q['footprint'])).area<1e-5,'Visible water overlaps building '+q['id']
port_bridges=[q for q in runtime['roads'] if 'Port Boulevard' in q.get('name','') and(q.get('bridge') or q.get('tags',{}).get('bridge')=='yes')];assert port_bridges and any(LineString(q['pts']).intersection(bay_surface).length>25 for q in port_bridges),'Actual Port bridge spans visible Bay water'
if args.baseline_ref:
 assert subprocess.check_output(['git','diff',args.baseline_ref,'--','tools/city-map.js','tools/city-water.js','models','geodata/density','geodata/walkin-stores'],cwd=R)==b'','Style or assets changed'
 print('PASS: preservation against explicit baseline '+args.baseline_ref)
else:print('SKIP: historical preservation diff (supply --baseline-ref COMMIT); all current geometry/elevation checks still run.')
print('PASS: accurate Bay, river mouth, Dodge separation, Watson/Brickell Key land, bridge underpass water, valid holes, shared 2D/3D chunks; buildings/at-grade roads clear; current coverage and recorded elevations consistent.')
