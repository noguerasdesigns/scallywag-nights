"""Read-only source search for two independent, UNAPPROVED population pockets."""
import sys
sys.dont_write_bytecode=True
import json, math, hashlib
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString, shape
from shapely.ops import unary_union
sys.path.insert(0,str(Path(__file__).resolve().parents[3]/'tools/navigation'))
from phase1c_validation import access_review
from preparation import access_decision
R=Path(__file__).resolve().parents[3]
D=R/'docs/validation/the-outlanders'
EXCLUDED={'w1060152486','w1119021874','w1060147818','w1077290135','w1060155524','w856865193','w1077290116','w1184781866','w859935412','w1036291198','w927824471'}
AREAS={'OB':{'area':'Brickell waterfront','model':'outlander1','near':[3300,850],'bounds':[2850,150,3600,1800]},'OD':{'area':'Downtown waterfront','model':'outlander2','near':[3370,-1250],'bounds':[2900,-1950,3700,-400]},'OR':{'area':'Miami River western edge','model':'outlander3','near':[1950,-1000],'bounds':[1200,-1700,2450,-250]},'ON':{'area':'Northern bay edge','model':'outlander4','near':[3420,-2400],'bounds':[3100,-2670,3800,-1900]}}
def sha(p):return hashlib.sha256((R/p).read_bytes()).hexdigest()
def build():
 raw=json.loads((R/'geodata/cache/miami_osm_overpass.json').read_text()); rt=json.loads((R/'geodata/brickell/runtime.json').read_text());pr=Transformer.from_crs('EPSG:4326',rt['crs'],always_xy=True)
 ways=[e for e in raw['elements'] if e['type']=='way' and len(e.get('geometry',[]))>1]
 def project(e):return [[x,-y] for x,y in [pr.transform(p['lon'],p['lat']) for p in e['geometry']]]
 roads=shape(rt['roadSurface']);water=shape(rt['bayWater']).union(shape(rt['riverWater']));land=shape(rt['land']);buildings=unary_union([shape(q['footprint']) for q in rt['buildingPlacements']]);crossings=[('w'+str(e['id']),LineString(project(e))) for e in ways if e.get('tags',{}).get('footway')=='crossing']
 output={}
 for slot,area in AREAS.items():
  records=[];reviewed=0;reject={};x0,z0,x1,z1=area['bounds']
  def deny(s):reject[s]=reject.get(s,0)+1
  for e in ways:
   t=e.get('tags',{});wid='w'+str(e['id'])
   if t.get('highway')!='footway' or t.get('footway') not in [None,'sidewalk']:continue
   pts=project(e)
   if not any(x0<x<x1 and z0<z<z1 for x,z in pts):continue
   reviewed+=1
   if wid in EXCLUDED:deny('existing-held-or-experimental-way');continue
   if any(k in t for k in ['bridge','tunnel','covered','indoor']) or t.get('layer','0')!='0' or t.get('level','0')!='0' or any('conditional' in k for k in t):deny('vertical-indoor-conditional');continue
   if t.get('access') not in [None,'yes','permissive'] or t.get('foot') not in [None,'yes','designated','permissive'] or t.get('oneway:foot') not in [None,'no']:deny('access-direction');continue
   for i,(a,b) in enumerate(zip(pts,pts[1:])):
    L=math.dist(a,b)
    if L<23:continue
    low=(L-20)/2/L;high=(L+20)/2/L
    A=[a[k]+(b[k]-a[k])*low for k in [0,1]];B=[a[k]+(b[k]-a[k])*high for k in [0,1]];mid=[(a[k]+b[k])/2 for k in [0,1]]
    if not (x0<mid[0]<x1 and z0<mid[1]<z1):continue
    route=LineString([A,B]);envelope=route.buffer(.955);nearCross=[w for w,l in crossings if envelope.distance(l)<1]
    metrics=dict(waterDistanceMetres=route.distance(water),bufferRadius=.955,landContains=land.covers(envelope),roadOverlapM2=envelope.intersection(roads).area,waterOverlapM2=envelope.intersection(water).area,buildingOverlapM2=envelope.intersection(buildings).area,nearCrossingWays=nearCross,roadCentrelineClearance=route.distance(roads),buildingCentrelineClearance=route.distance(buildings))
    if metrics['waterDistanceMetres']>45:deny('not-waterfront');continue
    if not metrics['landContains'] or any(metrics[k]>1e-8 for k in ['roadOverlapM2','waterOverlapM2','buildingOverlapM2']) or nearCross:deny('buffer-road-water-building-or-crossing');continue
    cellKeys=sorted({f'{math.floor(p[0]/250)}_{math.floor(p[1]/250)}.json' for p in [A,B,mid]})
    if len(cellKeys)!=1:deny('multi-cell-candidate-held');continue
    records.append(dict(id=slot+'-'+wid+'-'+str(i),slotProposal=slot,areaProposal=area['area'],areaMeaning='search-area label, not a new neighborhood polygon or ownership grant',castProposal=area['model'],osmWayId=wid,tags=t,access=access_review(t),sourceDirectionChecks={str(forward):dict(zip(['eligible','reason'],access_decision(t,'pedestrian',forward))) for forward in [True,False]},sourceSegment=dict(index=i,nodeIds=list(map(str,e['nodes'][i:i+2])),GPS=e['geometry'][i:i+2],worldXZ=[a,b],clipFractions=[low,high]),routeWorldXZ=[A,B],proposedSpawnXZ=mid,supportYObserved=None,oneWayLengthMetres=math.dist(A,B),cellKeys=cellKeys,mapEnvelope=metrics,distanceToExistingSpawn=math.dist(mid,area['near']),policyTemplate='PUBLIC_SIDEWALK_LOCAL_V1',ownerDecision=None,ownerAccessApproved=False,runtimeEligible=False,maxNPCsProposed=1,connectorApproved=False))
  records.sort(key=lambda r:r['distanceToExistingSpawn'])
  output[slot]=dict(searchBoundsXZ=area['bounds'],reviewedSidewalkWays=reviewed,rejections=reject,offlinePassingSegments=len(records),records=records[:6])
 return dict(status='PREPARATION ONLY; no access grants or NPC activation',protectedRuntime='3e7c7c4',crs=rt['crs'],excludedWays=sorted(EXCLUDED),sourceSHA256={p:sha(p) for p in ['index.html','tools/geographic-npc-pilot.js','config/pedestrian-admissions.json','geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json','models/chars/civ_m1.glb','models/chars/civ_m2.glb']},areas=output)
if __name__=='__main__':
 D.mkdir(parents=True,exist_ok=True);result=build();(D/'site-candidates.json').write_text(json.dumps(result,indent=2)+'\n')
 for slot,a in result['areas'].items():
  print(slot,a['reviewedSidewalkWays'],a['offlinePassingSegments']);print([(r['id'],round(r['distanceToExistingSpawn'],2),r['proposedSpawnXZ']) for r in a['records']])
