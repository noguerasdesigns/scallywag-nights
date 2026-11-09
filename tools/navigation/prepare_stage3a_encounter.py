"""Offline encounter-site preparation only; no actor, runtime registry or route approval."""
import sys
sys.dont_write_bytecode=True
import json,hashlib,math
from pathlib import Path
from prepare_stage2_candidates import build
R=Path(__file__).resolve().parents[2]
def prepare():
 d=build();held={'w1060152486','w1119021874','w1077290135','w1060155524','w856865193'}
 candidates=[r for r in d['records'] if r['osmWayId'] not in held]
 assert candidates,'no independent offline encounter candidates'
 route=candidates[0];a,b=route['routeWorldXZ'];L=math.dist(a,b)
 placements=[]
 for distance in [3,9,17]:
  t=distance/L;xz=[a[k]+(b[k]-a[k])*t for k in [0,1]];fraction=route['sourceSegment']['clipFractions'][0]+(route['sourceSegment']['clipFractions'][1]-route['sourceSegment']['clipFractions'][0])*t
  placements.append(dict(id='encounter-s'+str(distance),sourceDistanceFromA=distance,sourceFraction=fraction,worldXZ=xz,supportY=None,approved=False))
 paths=['index.html','config/pedestrian-admissions.json','models/chars/civ_m1.glb','models/chars/civ_m2.glb','geodata/cache/miami_osm_overpass.json','geodata/brickell/runtime.json']
 return dict(status='preparation only; route/co-occupancy/fixture implementation NOT APPROVED',sourceSearch=dict(reviewedSidewalkWays=d['reviewedSidewalkWays'],offlinePassingSegments=d['eligibleOfflineSegmentCount'],retainedIndependentCandidates=len(candidates),excludedWays=sorted(held),window=d['searchBoundsXZ'],note='QA search window, not neighborhood ownership; candidate selection uses cached original geometry'),crs=d['crs'],candidate=route,alternativeCandidates=candidates[1:],proposedFixtureModels=['civ_m1','civ_m2'],proposedTemporarySlotIds=['E_A','E_B'],productionCapUnchanged=2,productionPilotUnchanged=True,runtimeEligible=False,ownerAccessApproved=False,coOccupancyApproved=False,fixtureImplementationApproved=False,spawnProposals=placements,sourceSHA256={p:hashlib.sha256((R/p).read_bytes()).hexdigest() for p in paths})
if __name__=='__main__':print(json.dumps(prepare(),indent=2))
