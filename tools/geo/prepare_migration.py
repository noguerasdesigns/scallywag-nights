#!/usr/bin/env python3
"""Stage real geography separately from game assets; never invent object correspondences."""
import json,hashlib,re,pathlib
from pyproj import Transformer,Geod
from shapely.geometry import shape,LineString
ROOT=pathlib.Path(__file__).resolve().parents[2];GD=ROOT/'geodata';OUT=GD/'migration';OUT.mkdir(exist_ok=True)
manifest=json.loads((GD/'manifest.json').read_text());fwd=Transformer.from_crs('EPSG:4326',manifest['crs'],always_xy=True)
features=json.loads((GD/'block.geojson').read_text())['features'];block=next(shape(f['geometry']) for f in features if f['properties']['kind']=='block')
def project(p):x,n=fwd.transform(*p);return [round(x,3),round(-n,3)]
roads={}
for file in (GD/'chunks').glob('*.json'):
 chunk=json.loads(file.read_text())
 for road in chunk.get('roads',[])+chunk.get('paths',[]):
  if not road.get('pts'):continue
  # block is WGS84; build the same metric polygon for spatial selection.
  from shapely.geometry import Polygon
  metric=Polygon([project(p) for p in block.exterior.coords])
  if LineString(road['pts']).intersects(metric.buffer(20)):roads[road['id']]=road
stage={'section':'Little Havana validation block','status':'staged-not-activated','checkpoint':'f304ea2','crs':manifest['crs'],'units':'metre','axis':{'x':'east','z':'south','y':'up'},'scale':1,'source':manifest['source'],'block':{'wgs84':list(block.exterior.coords),'xz':[project(p) for p in block.exterior.coords]},'roads':list(roads.values()),'objectPlacements':[],'reviewRequired':['No existing building has a verified real-world address or OSM correspondence. Do not assign automatically.','Existing roads are baked into Blender city meshes alongside protected decorative geometry. Separate geographic mesh ownership before replacing road surfaces.','Traffic, pedestrian, collision and bounds code assumes a 52-metre square lattice; activate geography only through layout adapters without altering behavior.','Current OSM extent excludes PortMiami, Miami Beach and most Coral Gables/Wynwood. Expand authoritative data before enabling these sections.']}
(OUT/'little-havana-stage.json').write_text(json.dumps(stage,indent=2))
protected={}
for directory in ['models','cc','cards']:
 for p in (ROOT/directory).rglob('*'):
  if p.is_file():protected[str(p.relative_to(ROOT))]=hashlib.sha256(p.read_bytes()).hexdigest()
(OUT/'protected-assets.sha256.json').write_text(json.dumps(protected,indent=2))
assert stage['scale']==1 and stage['roads'] and not stage['objectPlacements']
print(json.dumps({'stagedRoads':len(roads),'protectedAssets':len(protected),'activated':False}))
