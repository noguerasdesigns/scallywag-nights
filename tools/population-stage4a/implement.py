"""Reviewed Stage4A derivation; preserve B1/D2 leaf bytes and all non-pilot runtime."""
from pathlib import Path
import json,hashlib,subprocess
R=Path(__file__).resolve().parents[2]
def old(p):return subprocess.check_output(['git','show','3e7c7c4:'+p],cwd=R).decode()
registry=json.loads(old('config/pedestrian-admissions.json'));p=json.loads((R/'docs/validation/phase-4b-stage3e/proposals.json').read_text());b=next(q for q in p if q['slotProposal']=='B3');d=next(q for q in p if q['slotProposal']=='D3')
registry['globalMaxNPCs']=3
registry['records']['B3']={'version':1,'policyVersion':'PUBLIC_SIDEWALK_LOCAL_V1','ownerDecision':'2026-11-09 Stage4A: exact B3 clip, civ_m2, midpoint and one out-and-back pedestrian approved; current admission required','scope':'one B3 pedestrian; no whole-way access, connector, crossing or other profile','wayId':b['osmWayId'],'nodeIds':b['sourceSegment']['nodeIds'],'sourceTags':b['tags'],'sourceGPS':b['sourceSegment']['GPS'],'sourceWorldXZ':b['sourceSegment']['worldXZ'],'clipFractions':b['sourceSegment']['clipFractions'],'routeWorldXZ':b['routeWorldXZ'],'spawnXZ':b['proposedSpawnXZ'],'castId':'civ_m2','layer':0,'crs':registry['records']['D2']['crs'],'maxNPCs':1,'activationRadius':80,'activationVerticalDistance':8,'spawnPlayerClearance':6,'bodyProfile':'circular-buffer-v1','invisibleIdleWarmup':True,'sourceHashes':{k:v for k,v in b['sourceSHA256'].items() if k.startswith(('geodata/','models/'))},'segmentIndex':13}
text=json.dumps(registry,indent=2)+'\n'
for id in ['B1','D2']:
 # Compare the original complete pretty-printed leaf, including key order/float spellings.
 leaf=json.dumps(json.loads(old('config/pedestrian-admissions.json'))['records'][id],indent=2);assert leaf==json.dumps(registry['records'][id],indent=2)
 def raw_leaf(document,id):
  start=document.index('\"'+id+'\": ')+len(id)+4
  _,end=json.JSONDecoder().raw_decode(document[start:]);return document[start:start+end]
 assert raw_leaf(old('config/pedestrian-admissions.json'),id)==raw_leaf(text,id)
(R/'config/pedestrian-admissions.json').write_text(text)
# D3 approval is deliberately outside the active registry and has no production import.
decision={'version':1,'policyVersion':'PUBLIC_SIDEWALK_LOCAL_V1','ownerDecision':'2026-11-09 Stage4A: independently approve exact D3 clip/model/midpoint/out-and-back access only; actor activation explicitly HELD','scope':'one future civ_m1 pedestrian on the exact clip; no whole-way access, connector, crossing, co-occupancy or other profile','wayId':d['osmWayId'],'segmentIndex':d['sourceSegment']['index'],'nodeIds':d['sourceSegment']['nodeIds'],'sourceTags':d['tags'],'sourceGPS':d['sourceSegment']['GPS'],'sourceWorldXZ':d['sourceSegment']['worldXZ'],'clipFractions':d['sourceSegment']['clipFractions'],'routeWorldXZ':d['routeWorldXZ'],'spawnXZ':d['proposedSpawnXZ'],'supportYObserved':.06,'castId':'civ_m1','crs':registry['records']['D2']['crs'],'sourceHashes':{k:v for k,v in d['sourceSHA256'].items() if k.startswith(('geodata/','models/'))},'ownerAccessApproved':True,'actorActivationApproved':False,'runtimeEligible':False}
(R/'config/pedestrian-owner-decisions.json').write_text(json.dumps({'version':1,'meaning':'owner decisions only; not a spawn/admission registry; production does not import this file','decisions':{'D3':decision}},indent=2)+'\n')
s=old('tools/geographic-npc-pilot.js');patches=[]
def patch(a,b):
 global s
 assert s.count(a)==1,(a,s.count(a));s=s.replace(a,b);patches.append({'before':a,'after':b})
patch('const CAP=2,slots=new Map()',"const CAP=3,AREA_LIMITS=Object.freeze({Brickell:2,Downtown:1}),slots=new Map()")
patch("register(id,adapter){if(!enabled)return false;if(ended||slots.has(id)||slots.size>=CAP)throw Error('population-stage2-slot-cap');slots.set(id,{id,adapter,phase:'dormant',lease:null,job:null,cleaned:false});return true;}","register(id,adapter,{area=null}={}){if(!enabled)return false;if(ended||slots.has(id)||slots.size>=CAP)throw Error('population-stage4a-slot-cap');if(area!==null&&(!Object.prototype.hasOwnProperty.call(AREA_LIMITS,area)||[...slots.values()].filter(v=>v.area===area).length>=AREA_LIMITS[area]))throw Error('population-stage4a-area-cap');slots.set(id,{id,area,adapter,phase:'dormant',lease:null,job:null,cleaned:false});return true;}")
patch('return {enabled,cap:CAP,registered:slots.size,admissionOwner:',"return {enabled,cap:CAP,areaLimits:AREA_LIMITS,areas:Object.fromEntries(Object.keys(AREA_LIMITS).map(area=>[area,{registered:[...slots.values()].filter(v=>v.area===area).length,active:[...slots.values()].filter(v=>v.area===area&&v.adapter.hasActor()).length,reserved:[...slots.values()].filter(v=>v.area===area&&v.lease).length}])),registered:slots.size,admissionOwner:")
patch("D2=spec.id==='D2',cx=", "D2=spec.id==='D2',CONSERVATIVE=D2||spec.bodyProfile==='circular-buffer-v1',WARM=D2||spec.invisibleIdleWarmup===true,cx=")
patch('if(buffered&&!D2)', 'if(buffered&&!CONSERVATIVE)')
patch('registry.globalMaxNPCs!==2', 'registry.globalMaxNPCs!==3')
patch('scheduler.register(spec.id,route.adapter);',"scheduler.register(spec.id,route.adapter,{area:spec.id==='D2'?'Downtown':'Brickell'});")
patch("r.root.visible=!D2;r.idleClip", "r.root.visible=!WARM;r.idleClip")
patch('if(D2){r.root.visible=false;', 'if(WARM){r.root.visible=false;')
patch('if(D2)s.exposurePending=true;', 'if(WARM)s.exposurePending=true;')
patch('if(D2&&s.exposurePending)', 'if(WARM&&s.exposurePending)')
a=s.index(' const specs=');z=s.index(';\n for(const spec of specs)',a);original=s[a:z];specs=json.loads(original[len(' const specs='):]);A,B=b['routeWorldXZ'];x,z0=b['proposedSpawnXZ'];record=registry['records']['B3'];h=hashlib.sha256(json.dumps(record,separators=(',',':'),ensure_ascii=False).encode()).hexdigest()
specs.append({'id':'B3','route':[A,B],'spawn':[x,z0],'cell':'10_1.json','cast':'civ_m2','admissionHash':h,'bounds':[min(A[0],B[0])-3,min(A[1],B[1])-3,max(A[0],B[0])+3,max(A[1],B[1])+3],'bodyProfile':'circular-buffer-v1','invisibleIdleWarmup':True})
patch(original,' const specs='+json.dumps(specs,separators=(',',':')))
(R/'tools/geographic-npc-pilot.js').write_text(s)
html=old('index.html');base=old('tools/geographic-npc-pilot.js');assert html.count(base)==1;(R/'index.html').write_text(html.replace(base,s))
(R/'tools/population-stage4a/patches.json').write_text(json.dumps(patches,indent=2)+'\n')
print('B3 record hash',h)
