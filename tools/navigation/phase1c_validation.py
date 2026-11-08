"""Phase 1C preparation/evidence only. No runtime imports or gameplay modifications."""
import sys
sys.dont_write_bytecode=True
import json,math,hashlib,re,argparse
from pathlib import Path
from collections import Counter
from shapely.geometry import Point,Polygon,LineString,shape
from shapely.ops import substring
from pyproj import Transformer
from preparation import ROOT,PreparationGraph,access_decision

OUT=ROOT/'geodata/preparation/phase1c'
def access_review(tags,profile='pedestrian',context=None,way=None):
    keys=['foot','access'] if profile=='pedestrian' else ['motorcar','motor_vehicle','vehicle','access']
    key=next((k for k in keys if k in tags),None);value=tags.get(key,'implicit-default')
    conditional={k:v for k,v in tags.items() if k.endswith(':conditional') and k.split(':')[0] in keys+['oneway']}
    category='conditional-held' if conditional else 'destination-only' if value=='destination' else 'restricted' if value in ['private','no','customers','delivery','permit','agricultural','forestry'] else 'permissive-review' if value=='permissive' else 'public-explicit' if value in ['yes','designated','official'] else 'public-assumption-only' if key is None else 'unknown-held'
    # An organization label never supplies authorization. No current authorization grants are shipped.
    police_tag=tags.get('access:police')=='yes' or tags.get('motor_vehicle:police')=='yes'
    authorized=bool(context and context.get('approved') is True and context.get('evidence') and way in context.get('wayIds',[]) and ((category=='destination-only' and context.get('kind')=='destination') or (category=='restricted' and context.get('kind')=='police' and police_tag)))
    return dict(category=category,sourceKey=key,sourceValue=value,conditional=conditional,policeExplicitSourceTag=police_tag,authorization='evidence-scoped-context' if authorized else 'not-granted',currentPreparationEligible=access_decision(tags,profile)[0],runtimeEligible=False)

def build():
    g=PreparationGraph();r=g.runtime;raw=json.loads((ROOT/'geodata/cache/miami_osm_overpass.json').read_text());tr=Transformer.from_crs('EPSG:4326',r['crs'],always_xy=True)
    def xz(lon,lat):x,y=tr.transform(lon,lat);return [x,-y]
    legacy=json.loads((ROOT/'geodata/preparation/legacy-locations.json').read_text());assert len(legacy['entries'])==158
    src=json.loads((ROOT/'geodata/brickell/source-inventory.json').read_text());placements={p['n']:p for p in r['placements']}
    def norm(s):return re.sub('[^a-z0-9]','',s.lower())
    stations=[e for e in raw['elements'] if e['type']=='node' and (e.get('tags',{}).get('railway') in ['station','halt'] or e.get('tags',{}).get('public_transport')=='station')]
    prisons=[e for e in raw['elements'] if e.get('tags',{}).get('amenity')=='prison']
    def candidate(e):
        if 'lat'in e:p=xz(e['lon'],e['lat']);kind='source-node'
        elif e.get('geometry'):
            pts=[xz(p['lon'],p['lat']) for p in e['geometry'] if p]
            if len(pts)<3:return None
            poly=Polygon(pts).buffer(0);point=poly.representative_point();p=[point.x,point.y];kind='source-footprint-representative-point-not-entrance'
        else:return None
        return dict(sourceId=('n' if e['type']=='node' else 'w' if e['type']=='way' else 'r')+str(e['id']),sourceRef='geodata/cache/miami_osm_overpass.json',name=e.get('tags',{}).get('name'),tags=e.get('tags',{}),worldXZ=p,pointKind=kind,approval='pending',applied=False)
    reviews=[]
    for e in legacy['entries']:
        review=dict(sourceId=e['sourceId'],kind=e['kind'],readiness='pending-source-or-instance-review',migrationApplied=False,approvedDestination=None,proposals=[],evidence=[e['sourceRef']])
        obs=e.get('observedIntegration') or {}
        if obs.get('kind')=='existing-rigid-building-transform':review.update(readiness='already-integrated-frame',reason='Existing rigid transform; preserve and do not transform twice.',observedWorldXZ=obs['observedXZ'])
        elif obs.get('kind')=='existing-tower-relative-translation':review.update(readiness='already-integrated-frame',reason='Existing tower-relative transform; activity identity preserved. Vertical/interaction access remains separate.')
        elif obs.get('kind')=='existing-nearest-building-road-heuristic':review.update(readiness='existing-heuristic-needs-approval',reason='Mathematically present but not an approved home/patrol/neighborhood destination.',observedWorldXZ=obs['observedXZ'])
        elif e['kind']=='metro-station':
            matches=[candidate(p) for p in stations if norm(p.get('tags',{}).get('name',''))==norm(e['legacy']['n'])];review['proposals']=[p for p in matches if p];review['reason']='Exact cached station-name matches only; mode/platform/entrance/route identity and approval still required.'
        elif e['kind']=='jail':review['proposals']=[p for p in (candidate(x) for x in prisons) if p];review['reason']='Cached prison POI context only; no entrance, interior, cell or transfer coordinates approved.'
        elif e['kind']=='pickup':
            x,y,z=e['legacy']['xyz'];owners=[b for b in src['buildings'] if abs(x-b['cx'])<=b['width']/2 and abs(z-b['cz'])<=b['depth']/2]
            if len(owners)==1:
                b=owners[0];q=placements[b['n']];c,s=math.cos(q['yaw']),math.sin(q['yaw']);dx,dz=x-b['cx'],z-b['cz'];review['proposals']=[dict(sourceId=b['id'],sourceRef='geodata/brickell/source-inventory.json + runtime.placements',worldXYZ=[q['x']+c*dx+s*dz,y,q['z']-s*dx+c*dz],pointKind='existing-source-location-rigid-transform',approval='pending',applied=False)];review['reason']='Unique authored building footprint contains original pickup; Y retained, actual roof/support and gameplay placement must be checked.'
            else:review['reason']='No unique original authored building owner; no nearest-point guess permitted.'
        elif e['kind']=='gang-hq':review.update(readiness='runtime-selected-identity-review',reason='Existing HQ door selector; chosen door/affiliation must be observed in a later approved instance inventory, not invented.')
        else:review['reason']='No verified fixed destination or instance identity. Keep pending; do not read or change user-created placements.'
        if review['proposals']:review['readiness']='source-backed-proposal-review'
        reviews.append(review)
    key=json.loads((ROOT/'geodata/brickell/brickell-key-route.json').read_text());port=json.loads((ROOT/'geodata/portmiami/runtime.json').read_text());foot=g.route(r['spawn'],port['spawn'],'pedestrian');assert foot['status']=='topology-only'
    cases=[]
    # Representative physical tests, never permission to use restricted routes.
    def case(name,points,scope):cases.append(dict(id=name,points=points,scope=scope,permission='physical-test-only-not-route-authorization',body={'radius':.6,'height':1.85,'skin':.015,'scale':1},runtimeEligible=False))
    case('brickell-key-geometry',key['points'],'existing historical physical path; destination access remains held')
    portline=LineString(foot['points']);case('mainland-public-start',list(substring(portline,0,180).coords),'representative mainland source-route section')
    target=Point(5441.94547900204,-703.2640712179274);d=portline.project(target);case('port-lot-review',list(substring(portline,max(0,d-60),min(portline.length,d+60)).coords),'actual route section nearest source lot w435882523')
    case('port-arrival',list(substring(portline,max(0,portline.length-180),portline.length).coords),'representative Port route arrival; ground-vehicle access is held')
    # Explicitly test the previously unverified source anchor connector, without making it approved.
    case('mainland-anchor-connector',[r['spawn'],foot['points'][0]],'21.496m off-network source anchor connector, approval pending')
    doors=[e for e in legacy['entries'] if e['kind']=='building-interaction']
    for e in doors[:3]:
        n=int(e['sourceId'].split(':')[1].split('/')[0]);b=next(b for b in src['buildings'] if b['n']==n);q=placements[n];door=b['door'];c,s=math.cos(q['yaw']),math.sin(q['yaw']);nx=c*door['nx']+s*door['nz'];nz=-s*door['nx']+c*door['nz'];p=e['observedIntegration']['observedXZ'];case('door-approach-'+str(n),[[p[0]+nx*4,p[1]+nz*4],[p[0]+nx*.9,p[1]+nz*.9]],'existing original door external approach only; no interior transfer invoked')
    # Source-backed new lobby approaches test the existing proximity door system with a detached probe.
    ground=json.loads((ROOT/'geodata/ground-floors/manifest.json').read_text())
    for id in ground['pilot'][:2]:
        e=next(e for e in ground['entries'] if e['id']==id);s=e['lobby'];a=[s['origin'][i]-s['inward'][i]*4 for i in [0,1]];b=[s['origin'][i]+s['inward'][i]*4 for i in [0,1]];case('lobby-'+id,[a,b],'existing fitted proximity-door lobby; physical fixture only')
    staff=(ROOT/'tools/skydeck-staff.js').read_text();match=re.search(r"route=role==='waitress'\?(\[\[.*?\]\]):",staff)
    assert match,'authored activity waypoint source changed'
    offsets=json.loads(match.group(1));activity=[[r['tower']['x']+p[0],r['tower']['z']+p[1]] for p in offsets];activity.append(activity[0])
    case('skydeck-activity-waypoint-links',activity,'straight links between existing activity waypoints, not a replacement for authored A* routes')
    tower_data=json.loads(re.search(r'id="tower-data">(.*?)</script>',(ROOT/'index.html').read_text(),re.S).group(1))
    cases[-1].update(supportKind='authored-solid-floor',feetReference=tower_data['deck'],sourceRef='tools/skydeck-staff.js:staffPathPoint',sourceSHA256=hashlib.sha256(staff.encode()).hexdigest())
    def sample(label,axis,sign):
        candidates=[(p,road['id'],i) for road in r['roads'] if not road.get('tunnel') and not road.get('layer',0) for i,p in enumerate(road['pts']) if r['bounds'][0]<=p[0]<=r['bounds'][2] and r['bounds'][1]<=p[1]<=r['bounds'][3]]
        p,way,i=min(candidates,key=lambda q:sign*q[0][axis]);return {'id':label,'worldXZ':p,'sourceRef':'geodata/brickell/runtime.json','osmWayId':way,'pointIndex':i,'status':'camera-sample-only'}
    stops=[{'id':'brickell-spawn','worldXZ':r['spawn'],'sourceRef':'runtime.spawn'},sample('west-coverage',0,1),sample('south-coverage',1,-1),{'id':'brickell-key','worldXZ':key['points'][-1],'sourceRef':'brickell-key-route.json'},sample('north-coverage',1,1),{'id':'port-spawn','worldXZ':port['spawn'],'sourceRef':'portmiami/runtime.json'},sample('east-port-coverage',0,-1),{'id':'brickell-return','worldXZ':r['spawn'],'sourceRef':'runtime.spawn'}]
    access=[]
    for way,e in g.ways.items():
        if 'Brickell Key'in e['tags'].get('name','') and e['tags'].get('bridge') or 'Port Boulevard'in e['tags'].get('name',''):
            access.append(dict(osmWayId=way,source=g.provenance[way],tags=e['tags'],pedestrian=access_review(e['tags']),vehicle=access_review(e['tags'],'road_vehicle')))
    graph_restricted=Counter(access_review(w['tags'])['category'] for w in g.ways.values())
    vertical=json.loads((ROOT/'geodata/preparation/vertical-audit.json').read_text());height_keys=['ele','height','maxheight','maxheight:physical','bridge:height','incline'];available={k:sum(k in w['tags'] for w in g.ways.values() if w['tags'].get('bridge') not in [None,'no']) for k in height_keys}
    outputs={'migration-review.json':dict(version=1,status='review-only',runtimeEnabled=False,baseline='5e71015',reviewed=len(reviews),readinessCounts=dict(Counter(e['readiness'] for e in reviews)),records=reviews),'access-review.json':dict(version=1,status='review-only',runtimeEnabled=False,authorizationGrants=[],policy='No global police override. Explicit source tags plus reviewed way-scoped evidence would be needed; none approved.',cachedCategories=dict(graph_restricted),ways=access,mainlandPortRoute=dict(status=foot['status'],lengthMetres=foot['lengthMetres'],nodeIds=foot['nodeIds'],edges=foot['edges'],points=foot['points'],runtimeEligible=False)),'physical-cases.json':dict(version=1,status='validation-only',runtimeEnabled=False,cases=cases),'traversal-stops.json':dict(version=1,status='camera-validation-only',runtimeEnabled=False,stops=stops),'vertical-review.json':dict(version=1,status='review-only',runtimeEnabled=False,bridgeWays=len(vertical['bridgeWays']),tunnelWays=len(vertical['tunnelWays']),bridgeTagAvailability=available,waterLevels=r['waterLevels'],riverBayDifferenceMetres=.27,surveyedTerrainSource=None,surveyedBridgeProfiles=None,tunnelInteriorsAdded=False,limits='Cached ele/height/maxheight tags have different meanings; none is automatically a surveyed deck/headroom profile.')}
    return json.loads(json.dumps(outputs)) # Normalize Shapely coordinate tuples to JSON arrays for reproducible comparison.

if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--write-preparation',action='store_true');args=p.parse_args();data=build()
    if args.write_preparation:
        OUT.mkdir(exist_ok=True)
        for name,d in data.items():(OUT/name).write_text(json.dumps(d,indent=2)+'\n')
    else:
        for name,d in data.items():assert json.loads((OUT/name).read_text())==d,'stale preparation: '+name
    assert len(data['migration-review.json']['records'])==158
    for d in data.values():assert d['runtimeEnabled'] is False
    assert not access_review({'highway':'service','access':'private'},context={'kind':'police','approved':True,'evidence':'synthetic-only','wayIds':['test']},way='test')['authorization']=='evidence-scoped-context'
    assert access_review({'highway':'service','access':'destination'},context={'kind':'destination','approved':True,'evidence':'synthetic-only','wayIds':['test']},way='test')['authorization']=='evidence-scoped-context'
    assert access_review({'highway':'service','access':'destination'},context={'kind':'destination','approved':True,'evidence':'synthetic-only','wayIds':['other']},way='test')['authorization']=='not-granted'
    assert access_review({'highway':'service','access':'private','access:police':'yes'},context={'kind':'police','approved':True,'evidence':'synthetic-only','wayIds':['test']},way='test')['authorization']=='evidence-scoped-context'
    print(json.dumps({'pass':True,'reviewed':158,'readiness':data['migration-review.json']['readinessCounts'],'bridgeTags':data['vertical-review.json']['bridgeTagAvailability'],'physicalCases':len(data['physical-cases.json']['cases']),'traversalStops':len(data['traversal-stops.json']['stops'])},indent=2))
