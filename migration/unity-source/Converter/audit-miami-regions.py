#!/usr/bin/env python3
"""Read-only checks for source coverage, original-frame alignment and authored seams."""
import argparse,collections,hashlib,json,math
from pathlib import Path
import shapely
from shapely.geometry import Polygon,Point,box
from shapely import union_all
from pyproj import Transformer
ROOT=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser();p.add_argument('folder',type=Path);a=p.parse_args();chart=json.loads((a.folder/'regions.json').read_text());world_path=ROOT/'Assets/StreamingAssets/City/world.json';world=json.loads(world_path.read_text());assert chart['sourceWorldSha256']==hashlib.sha256(world_path.read_bytes()).hexdigest()
project=Transformer.from_crs('EPSG:4326',chart['crs'],always_xy=True);controls=json.loads((ROOT/'ArtSource/Geography/mainland-coordinate-controls.json').read_text())['controls'];error=max(math.dist(project.transform(c['lon'],c['lat']),(c['x'],c['z']))for c in controls);assert len(controls)>=1002 and error<.002
print('PASS original source hash and',len(controls),'original frame controls; max numeric residual',error,flush=True)
def polygon(part):return Polygon(list(zip(part['points'][::2],part['points'][1::2])),[list(zip(h['points'][::2],h['points'][1::2]))for h in part.get('holes',[])])
land=union_all([polygon(v)for v in chart['land']]);shapely.prepare(land)
for name,lon,lat,expected in [('Atlantic',-80.12,25.79,False),('Biscayne Bay',-80.17,25.80,False),('Miami',-80.202,25.765,True),('Hialeah',-80.281,25.857,True),('South Miami',-80.293,25.708,True),('Miami Beach',-80.135,25.78,True)]:assert land.covers(Point(project.transform(lon,lat)))==expected,name
required={'Miami','Miami Beach','Hialeah','South Miami'};assert required.issubset({m['name']for m in chart['municipalities']})
for m in chart['municipalities']:assert union_all([polygon(v)for v in m['parts']]).buffer(.003).covers(Point(m['label'])),m['name']
print('PASS requested city labels and land/ocean/bay controls',flush=True)
masks=[box(c['x']*world.get('cellSize',250),-(c['z']+1)*world.get('cellSize',250),(c['x']+1)*world.get('cellSize',250),-c['z']*world.get('cellSize',250))for c in world['cells']];beach=json.loads((ROOT/'Assets/StreamingAssets/SurfaceBeach/district.json').read_text());ring=beach['shoreline'];masks.append(Polygon(list(zip(ring[::2],ring[1::2]))));authored=union_all(masks);shapely.prepare(authored)
assert chart['stats']['sourceRecords']=={'streets':55437,'buildings':286399};assert 54000 <= len(chart['roads']) <= 56000;assert len({r['id']for r in chart['roads']})==len(chart['roads']);assert all(r.get('trafficReady')is False for r in chart['roads']);assert all(r['highway']=='unclassified'and r['widthBasis'].startswith('2099 design estimate')for r in chart['roads'])
counts=collections.Counter();invert=collections.Counter();max_cell_overlap=0;seams=[]
for i,cell in enumerate(chart['cells']):
 path=a.folder/'cells'/(cell['key']+'.json');data=json.loads(path.read_text());assert data['key']==cell['key']and data['x']==cell['x']and data['z']==cell['z'];counts['cells']+=1
 for part in data['land']:
  g=polygon(part);assert g.is_valid
  if g.intersects(authored):
   overlap=g.intersection(authored).area;max_cell_overlap=max(max_cell_overlap,overlap)
   if overlap>.15:seams.append((cell['key'],overlap))
 for kind,values in [('road',data.get('roadTriangles',[])),*[("land",v.get('triangles',[]))for v in data['land']],*[("roof",v.get('roofTriangles',[]))for v in data['buildings']]]:
  assert len(values)%6==0 and all(math.isfinite(v)for v in values)
  for offset in range(0,len(values),6):
   x,z,u,v,b,c=values[offset:offset+6];cross=(v-z)*(b-x)-(u-x)*(c-z)
   if cross<-.002:invert[kind]+=1
   counts[kind+'Triangles']+=1
 for b in data['buildings']:
  assert b['base']==0 and b['height']==8 and b['sourceHeightUnits']=='unverified' and 'estimate'in b['heightBasis'];assert b['roofTriangles'];g=Polygon(list(zip(b['footprint'][::2],b['footprint'][1::2])),[list(zip(h['points'][::2],h['points'][1::2]))for h in b['holes']]);assert g.is_valid
  if g.intersects(authored)and g.intersection(authored).area>.1:seams.append((b['id'],g.intersection(authored).area))
  counts['buildings']+=1
 if i%1000==0:print('Audited',i,'/',len(chart['cells']),flush=True)
assert not seams,seams[:10]
assert counts['buildings']==chart['stats']['emittedBuildingPlans'] and counts['cells']==chart['stats']['cells']
print('PASS actual count-verified source records, unique roads, map-only traffic status, cell JSON and authored geometry exclusions',flush=True)
print(json.dumps({'counts':dict(counts),'maximumQuantizedAuthoredBoundaryOverlapSquareMetres':max_cell_overlap,'quantizedInvertedTriangles':dict(invert)}),flush=True)
if invert:print('NOTICE runtime must normalize XZ winding after quantization; sliver triangles may invert at .001m precision.',flush=True)
