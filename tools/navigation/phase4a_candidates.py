"""Bounded offline pedestrian candidates only; never imported by the game."""
import sys
sys.dont_write_bytecode=True
import json,math,hashlib,argparse
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import LineString,Point,shape
from preparation import ROOT,access_decision
from phase1c_validation import access_review

IDS=['w1060152486','w856865193','w1077290135','w1060155524']
OUT=ROOT/'docs/validation/phase-4a-navigation/candidates.json'
def build():
 raw=json.loads((ROOT/'geodata/cache/miami_osm_overpass.json').read_text());runtime=json.loads((ROOT/'geodata/brickell/runtime.json').read_text());project=Transformer.from_crs('EPSG:4326',runtime['crs'],always_xy=True)
 source={f'w{e["id"]}':e for e in raw['elements'] if e['type']=='way'}
 previous=json.loads((ROOT/'docs/validation/phase-4a/source-admission.json').read_text())['records'];records=[]
 crossing=[]
 for e in source.values():
  if e.get('tags',{}).get('footway')=='crossing' and len(e.get('geometry',[]))>1:
   pts=[project.transform(q['lon'],q['lat']) for q in e['geometry']];crossing.append((f'w{e["id"]}',LineString([(x,-y) for x,y in pts])))
 land=shape(runtime['land']);road=shape(runtime['roadSurface']);water=shape(runtime['bayWater']).union(shape(runtime['riverWater']))
 for wid,slot in zip(IDS,previous):
  e=source[wid];t=e['tags'];ps=[project.transform(q['lon'],q['lat']) for q in e['geometry']];pts=[[x,-y] for x,y in ps];anchor=Point(slot['inspectionAnchorXZ'])
  # One source-adjacent segment only; clipped endpoints are explicit interpolation, not invented joins.
  segments=[(LineString([a,b]).distance(anchor),i,a,b) for i,(a,b) in enumerate(zip(pts,pts[1:])) if math.dist(a,b)>=6]
  _,i,a,b=min(segments);line=LineString([a,b]);length=line.length;centre=max(1,min(length-1,line.project(anchor)));lo=max(1,centre-10);hi=min(length-1,centre+10)
  if hi-lo<4:lo=1;hi=min(length-1,21)
  start=list(line.interpolate(lo).coords)[0];end=list(line.interpolate(hi).coords)[0];mid=list(line.interpolate((lo+hi)/2).coords)[0];route=LineString([start,end]);capsule=route.buffer(.615)
  records.append(dict(id=slot['pilotId'],area=slot['area'],businessId=slot['businessId'],osmWayId=wid,tags=t,access=access_review(t),runtimeEligible=False,ownerPolicyApproval=False,
    sourceSegment=dict(index=i,nodeIds=[str(e['nodes'][i]),str(e['nodes'][i+1])],worldXZ=[a,b],clipFractions=[lo/length,hi/length]),
    directionChecks={name:dict(zip(['eligible','reason'],access_decision(t,'pedestrian',forward))) for name,forward in [('forward',True),('backward',False)]},
    layer=t.get('layer','0'),level=t.get('level'),routeWorldXZ=[list(start),list(end)],oneWayLengthMetres=route.length,proposedSpawnXZ=list(mid),spawnY=None,
    spawnKind='interpolated midpoint on original OSM segment; no lateral offset',inspectionAnchorXZ=slot['inspectionAnchorXZ'],
    connector=dict(status='HELD: no source-backed entrance-to-sidewalk connection registered',approvedPoints=None,anchorDistanceMetres=LineString(pts).distance(anchor),inspectionAnchorOnRenderedRoad=road.covers(anchor),inspectionAnchorOnRenderedSidewalk=shape(runtime['sidewalkSurface']).covers(anchor)),
    mapEnvelope=dict(bodyRadiusWithSkin=.615,landContainsCapsule=land.covers(capsule),waterIntersectionSquareMetres=capsule.intersection(water).area,renderedRoadIntersectionSquareMetres=capsule.intersection(road).area,
      nearbyCrossingWays=[w for w,l in crossing if capsule.distance(l)<1],note='rendered road widths and land polygons are existing approximations; not a physical sweep'),
    sourceNodeIds=list(map(str,e['nodes']))))
 paths=['geodata/cache/miami_osm_overpass.json','geodata/network.json','geodata/brickell/runtime.json','docs/validation/phase-4a/source-admission.json']
 return dict(version=1,status='offline-validation-only',runtimeEnabled=False,sourceSHA256={p:hashlib.sha256((ROOT/p).read_bytes()).hexdigest() for p in paths},sampleSpacingMaximumMetres=.15,bodyRadius=.6,bodyHeight=1.85,records=records)

if __name__=='__main__':
 p=argparse.ArgumentParser();p.add_argument('--check',action='store_true');args=p.parse_args();d=build()
 assert len(d['records'])==4
 for r in d['records']:
  assert 0<r['oneWayLengthMetres']<=30 and not r['runtimeEligible'] and r['connector']['approvedPoints'] is None
  assert r['access']['category']=='public-assumption-only'
 for tags in [dict(highway='footway',access='private'),dict(highway='footway',foot='no'),dict(highway='footway',access='destination'),dict(highway='footway',tunnel='yes'),{'highway':'footway','foot:conditional':'yes @ (Mo-Fr)'}]:
  assert not access_decision(tags,'pedestrian')[0]
 assert access_review({'highway':'footway','foot':'yes'})['category']=='public-explicit'
 assert not access_decision({'highway':'footway','oneway:foot':'yes'},'pedestrian',False)[0]
 assert access_decision({'highway':'footway','oneway':'yes'},'pedestrian',False)[0]
 if args.check:
  assert json.loads(OUT.read_text())==d,'stale candidate evidence'
  print('PASS: four local source-adjacent segments; node identities/fractions/access preserved; <=30m; no connectors granted or runtime activation.')
 else:print(json.dumps(d,indent=2))
