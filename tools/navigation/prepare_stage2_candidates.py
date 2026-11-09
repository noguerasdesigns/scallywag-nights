"""Read cached source only; bounded Downtown candidates, never runtime admission."""
import sys
sys.dont_write_bytecode=True
import json,math,hashlib
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,shape
from shapely.ops import unary_union
from preparation import access_decision
from phase1c_validation import access_review
R=Path(__file__).resolve().parents[2]
def build():
 raw=json.loads((R/'geodata/cache/miami_osm_overpass.json').read_text());rt=json.loads((R/'geodata/brickell/runtime.json').read_text());pr=Transformer.from_crs('EPSG:4326',rt['crs'],always_xy=True)
 ways=[e for e in raw['elements'] if e['type']=='way' and len(e.get('geometry',[]))>1]
 def coords(e):return [[x,-y] for x,y in [pr.transform(p['lon'],p['lat']) for p in e['geometry']]]
 land=shape(rt['land']);roads=shape(rt['roadSurface']);water=shape(rt['bayWater']).union(shape(rt['riverWater']));buildings=unary_union([shape(q['footprint']) for q in rt['buildingPlacements']])
 crossings=[(str(e['id']),LineString(coords(e))) for e in ways if e.get('tags',{}).get('footway')=='crossing']
 records=[];reviewed=0;reject={};excluded={'1077290135','1060155524'}
 def denied(reason):reject[reason]=reject.get(reason,0)+1
 for e in ways:
  t=e.get('tags',{});wid=str(e['id'])
  if t.get('highway')!='footway' or t.get('footway')!='sidewalk':continue
  pts=coords(e)
  if not any(2200<x<3300 and -1900<z<-300 for x,z in pts):continue
  reviewed+=1
  if wid in excluded:denied('failed-electronics-or-held-robotics-way');continue
  if any(k in t for k in ['bridge','tunnel','covered','indoor']) or t.get('layer','0')!='0' or t.get('level','0')!='0' or any('conditional' in k for k in t):denied('vertical-indoor-conditional-uncertainty');continue
  if t.get('access') not in [None,'yes','permissive'] or t.get('foot') not in [None,'yes','designated','permissive'] or t.get('oneway:foot') not in [None,'no']:denied('restricted-or-one-way');continue
  for i,(a,b) in enumerate(zip(pts,pts[1:])):
   L=math.dist(a,b)
   if L<23:continue
   lo=(L-20)/2;hi=lo+20;line=LineString([a,b]);A=list(line.interpolate(lo).coords)[0];B=list(line.interpolate(hi).coords)[0];mid=list(line.interpolate((lo+hi)/2).coords)[0]
   if not (2200<mid[0]<3300 and -1900<mid[1]<-300):continue
   route=LineString([A,B]);envelope=route.buffer(.955);nearCross=[w for w,l in crossings if envelope.distance(l)<1]
   metrics=dict(radius=.955,landContains=land.covers(envelope),roadOverlapM2=envelope.intersection(roads).area,waterOverlapM2=envelope.intersection(water).area,buildingOverlapM2=envelope.intersection(buildings).area,nearCrossingWays=nearCross)
   if not metrics['landContains'] or any(metrics[k]>1e-8 for k in ['roadOverlapM2','waterOverlapM2','buildingOverlapM2']) or nearCross:denied('map-envelope-or-crossing');continue
   records.append(dict(id='downtown-'+wid+'-'+str(i),osmWayId='w'+wid,tags=t,access=access_review(t),ownerPolicyApproval=False,runtimeEligible=False,sourceSegment=dict(index=i,nodeIds=list(map(str,e['nodes'][i:i+2])),GPS=e['geometry'][i:i+2],worldXZ=[a,b],clipFractions=[lo/L,hi/L]),routeWorldXZ=[list(A),list(B)],proposedSpawnXZ=list(mid),spawnY=None,oneWayLengthMetres=route.length,sourceDirectionChecks={str(forward):dict(zip(['eligible','reason'],access_decision(t,'pedestrian',forward))) for forward in [True,False]},mapEnvelope=metrics))
 records.sort(key=lambda q:(q['osmWayId']!='w1119021874',math.dist(q['proposedSpawnXZ'],[2769.738252853452,-701.7629945690825])))
 paths=['geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json','index.html','config/pedestrian-admissions.json','models/chars/civ_m2.glb']
 return dict(status='preparation-only-no-admission',searchBoundsXZ=[2200,-1900,3300,-300],searchBoundsMeaning='QA search window, not territory or neighborhood ownership',reviewedSidewalkWays=reviewed,rejections=reject,eligibleOfflineSegmentCount=len(records),crs=rt['crs'],body=dict(radius=.6,height=1.85,skin=.015,passiveHalfWidth=.66,conservativeBufferedRadius=.955),sourceSHA256={p:hashlib.sha256((R/p).read_bytes()).hexdigest() for p in paths},records=records[:8])
if __name__=='__main__':print(json.dumps(build(),indent=2))
