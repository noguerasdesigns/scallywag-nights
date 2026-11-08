"""Read-only extra source-identified views, no runtime/data mutations."""
import csv,json,math
from pathlib import Path
from shapely.geometry import shape,Point,LineString
from shapely.strtree import STRtree
D=Path(__file__).resolve().parent;R=D.parents[2]
rows=list(csv.DictReader(open(R/'docs/validation/phase-2a/architecture-inventory.csv')));by={r['id']:r for r in rows};entries={e['id']:e for e in json.load(open(R/'geodata/ground-floors/manifest.json'))['entries']};polys=[shape(json.loads(r['footprint'])) for r in rows if r['family']=='mapped'];tree=STRtree(polys)
jobs=json.load(open(D/'jobs.json'))[:29]
facilities=json.load(open(D/'views.json'))[8]['row']['facilities'];lots={l['id']:l for l in json.load(open(R/'geodata/portmiami/runtime.json'))['buildingPlacements']}
for id,role in [('w436033728:0',None)]+[(f['lot']+':0',f['name'])for f in facilities]+[('w294616002:0',None),('w294615938:0',None)]:
 r=by.get(id);lot=lots.get(id.split(':')[0]);spec=entries.get(id,{}).get('lobby')
 if r:poly=shape(json.loads(r['footprint']));area=r['area']
 else:poly=shape(lot['footprint']);area='PortMiami (land polygon)'
 if not spec:
  a,b=max(zip(list(poly.exterior.coords),list(poly.exterior.coords)[1:]),key=lambda e:math.dist(*e));length=math.dist(a,b);u=[(b[0]-a[0])/length,(b[1]-a[1])/length];o=[(a[0]+b[0])/2,(a[1]+b[1])/2];v=[-u[1],u[0]]
  if not poly.contains(Point(o[0]+v[0]*.2,o[1]+v[1]*.2)):v=[-k for k in v]
  spec={'buildingId':id,'origin':o,'u':u,'inward':v,'width':length,'height':4}
 cand=[]
 for z in [-6,-4,-8,-3,-12,-18,-25,-35]:
  for x in [0,3,-3,6,-6,10,-10,16,-16]:
   wx=spec['origin'][0]+spec['u'][0]*x+spec['inward'][0]*z;wz=spec['origin'][1]+spec['u'][1]*x+spec['inward'][1]*z;pt=Point(wx,wz)
   if any(polys[int(i)].distance(pt)<.64 for i in tree.query(pt.buffer(.64))):continue
   cand.append([x,z])
 jobs.append({'id':id,'area':area,'configuration':r['configuration']if r else'original-port-clone','sourceModel':r['sourceModel']if r else'unchanged original architecture','hour':13,'spec':spec,'candidates':cand,'facilityRole':role})
D.joinpath('jobs.json').write_text(json.dumps(jobs,indent=2)+'\n');print('Total jobs',len(jobs))
