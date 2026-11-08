"""Offline route/schema/collision-support checks; never imports or changes gameplay."""
import json,math,re,hashlib,copy,sys
sys.dont_write_bytecode=True
from pathlib import Path
from shapely.geometry import shape,Point,Polygon,LineString
from shapely.strtree import STRtree
from preparation import ROOT,PreparationGraph,access_decision

def schema_check(value,s):
    # Implements exactly the JSON Schema vocabulary used by these three schemas, not a general validator.
    if 'anyOf'in s:
        for branch in s['anyOf']:
            try:schema_check(value,branch);return
            except AssertionError:pass
        raise AssertionError('anyOf')
    types={'object':lambda v:isinstance(v,dict),'array':lambda v:isinstance(v,list),'string':lambda v:isinstance(v,str),'number':lambda v:isinstance(v,(int,float)) and not isinstance(v,bool) and math.isfinite(v),'null':lambda v:v is None,'boolean':lambda v:isinstance(v,bool)}
    if 'type'in s:assert any(types[t](value) for t in ([s['type']] if isinstance(s['type'],str) else s['type'])),'type'
    if 'const'in s:assert type(value)==type(s['const']) and value==s['const'],'const'
    if 'enum'in s:assert value in s['enum'],'enum'
    if isinstance(value,dict):
        assert all(k in value for k in s.get('required',[])),'required'
        for k,v in value.items():
            if k in s.get('properties',{}):schema_check(v,s['properties'][k])
    if isinstance(value,list):
        assert len(value)>=s.get('minItems',0) and len(value)<=s.get('maxItems',math.inf),'items count'
        for v in value:schema_check(v,s.get('items',{}))
    if 'pattern'in s:assert re.search(s['pattern'],value),'pattern'
    if 'minimum'in s:assert value>=s['minimum'],'minimum'

def boundaries(doc):
    for f in doc['features']:
        geo=shape(f['geometry']);assert geo.is_valid and not geo.is_empty
        for rings in ([f['geometry']['coordinates']] if f['geometry']['type']=='Polygon' else f['geometry']['coordinates']):
            for ring in rings:assert ring[0]==ring[-1],'unclosed ring'
        if f['properties']['ownerId'] is not None:
            assert f['properties']['approvalStatus']=='approved','unapproved ownership'
            assert f['properties']['registration'].get('reviewer'),'ownership approval reviewer required'
    for i,f in enumerate(doc['features']):
        for other in doc['features'][i+1:]:assert shape(f['geometry']).intersection(shape(other['geometry'])).area<1e-6,'ambiguous overlaps'

html=(ROOT/'index.html').read_text();assert 'const NPCS_ENABLED=false, VEHICLES_ENABLED=false;' in html;assert 'geodata/preparation/' not in html and 'navigation/preparation.py' not in html,'offline prep must not be wired into game'
for name in ['navigation-contract','legacy-locations','boundary-registration']:
    doc=json.loads((ROOT/f'geodata/preparation/{name}.json').read_text());schema=json.loads((ROOT/f'tools/navigation/schemas/{name}.schema.json').read_text());schema_check(doc,schema)
    bad=copy.deepcopy(doc);bad['runtimeEnabled']=True
    try:schema_check(bad,schema);raise RuntimeError('enabled record accepted')
    except AssertionError:pass
contract=json.loads((ROOT/'geodata/preparation/navigation-contract.json').read_text());
for path,digest in contract['sourceHashes'].items():assert hashlib.sha256((ROOT/path).read_bytes()).hexdigest()==digest,'navigation source drift'
assert {p['id'] for p in contract['profiles']}=={'pedestrian','road_vehicle','hover_vehicle','aerial'}
locations=json.loads((ROOT/'geodata/preparation/legacy-locations.json').read_text());assert len({e['sourceId'] for e in locations['entries']})==len(locations['entries'])
for p,h in locations['sourceHashes'].items():assert hashlib.sha256((ROOT/p).read_bytes()).hexdigest()==h,'migration inventory source drift'
registration=json.loads((ROOT/'geodata/preparation/boundary-registration.json').read_text());assert registration['crs']==contract['crs'] and registration['coordinateOrder']==['x','z'];boundaries(registration);assert registration['features']==[],'no ownership polygons approved'
# Synthetic coordinates are test-only fixtures, never ownership proposals or game data.
fixture=copy.deepcopy(registration);fixture['features']=[dict(type='Feature',id='test-only',properties={'name':'Synthetic test only','ownerId':None,'approvalStatus':'pending','registration':{'sourceRef':'synthetic test fixture only','sourceAssetSHA256':'0'*64,'sourceFrame':'world-metres','controlPoints':[{'source':[0,0],'worldXZ':[0,0]},{'source':[10,0],'worldXZ':[10,0]},{'source':[0,10],'worldXZ':[0,10]}],'transform':{'kind':'identity','parameters':{}},'maxResidualMetres':0,'reviewer':None}},geometry={'type':'Polygon','coordinates':[[[0,0],[10,0],[10,10],[0,10],[0,0]],[[2,2],[2,3],[3,3],[3,2],[2,2]]]})];schema_check(fixture,json.loads((ROOT/'tools/navigation/schemas/boundary-registration.schema.json').read_text()));boundaries(fixture);assert not shape(fixture['features'][0]['geometry']).covers(Point(2.5,2.5))
bad_owner=copy.deepcopy(fixture);bad_owner['features'][0]['properties']['ownerId']='synthetic-owner'
try:boundaries(bad_owner);raise RuntimeError('unapproved owner accepted')
except AssertionError:pass
bad_overlap=copy.deepcopy(fixture);bad_overlap['features'].append(copy.deepcopy(bad_overlap['features'][0]));bad_overlap['features'][1]['id']='test-overlap'
try:boundaries(bad_overlap);raise RuntimeError('overlap accepted')
except AssertionError:pass
fixture['features'][0]['geometry']['coordinates'][0][-1]=[0,1]
try:boundaries(fixture);raise RuntimeError('unclosed boundary accepted')
except AssertionError:pass
for profile in ['road_vehicle','hover_vehicle']:
    assert access_decision({'highway':'residential','oneway':'yes'},profile,False)[0] is False
    assert access_decision({'highway':'service','access':'private'},profile)[0] is False
    assert access_decision({'highway':'footway'},profile)[0] is False
assert access_decision({'highway':'residential','oneway':'yes'},'pedestrian',False)[0]
assert not access_decision({'highway':'residential','oneway:foot':'yes'},'pedestrian',False)[0]
assert access_decision({'highway':'service','access':'private','foot':'yes'},'pedestrian')[0]
for tags in [{'highway':'service','access:conditional':'yes @ (Mo-Fr)'},{'highway':'residential','tunnel':'yes'},{'highway':'residential','foot:forward:conditional':'no @ (night)'},{}]:assert not access_decision(tags,'pedestrian')[0]
assert not access_decision({'highway':'residential'},'aerial')[0]
g=PreparationGraph();assert not g.coordinate_conflicts
route=json.loads((ROOT/'geodata/brickell/brickell-key-route.json').read_text());port=json.loads((ROOT/'geodata/portmiami/runtime.json').read_text())
out=[]
# A reachable public mainland route is the positive connectivity control. Destination-restricted island links remain held.
start_id=route['nodeIds'][0];frontier=[(start_id,0)];seen={start_id};public_goal=start_id
for n,distance in frontier:
    public_goal=n
    if distance>=600:break
    for v,length,_,_ in g.graph('pedestrian').get(n,[]):
        if v not in seen:seen.add(v);frontier.append((v,distance+length))
for name,start,end in [('public-mainland',{'nodeId':start_id},{'nodeId':public_goal}),('brickell-key',{'nodeId':route['nodeIds'][0]},{'nodeId':route['nodeIds'][-1]}),('mainland-port',g.runtime['spawn'],port['spawn'])]:
    for profile in ['pedestrian','road_vehicle','hover_vehicle','aerial']:
        result=g.route(start,end,profile);out.append({'name':name,**result})
        if name=='public-mainland' and profile=='pedestrian':assert result['status']=='topology-only'
        if name=='brickell-key' and profile=='pedestrian':assert result['status']=='pending','destination restrictions must not be silently waived'
        if result['status']=='topology-only':
            assert not result['runtimeEligible']
            for e in result['edges']:assert e['a'] in g.nodes and e['b'] in g.nodes and e['way'] in g.ways and isinstance(e['layer'],int)
# Coincident distinct OSM IDs must not join; invalid/layer-ambiguous anchors are held.
assert g.route({'nodeId':'missing'},{'nodeId':route['nodeIds'][0]},'pedestrian')['status']=='pending'
assert g.route({'nodeId':route['nodeIds'][0],'layer':999},{'nodeId':route['nodeIds'][-1]},'pedestrian')['status']=='pending'
original=g.graph('pedestrian');g._graphs['pedestrian']={'test:a':[('test:b',10,{},'test')],'test:c':[('test:d',10,{},'test')]};g.nodes.update({'test:a':[0,0],'test:b':[1,0],'test:c':[1,0],'test:d':[2,0]})
assert g.route({'nodeId':'test:a'},{'nodeId':'test:d'},'pedestrian')['status']=='pending';assert g.route([1,0],[2,0],'pedestrian')['status']=='pending';g._graphs['pedestrian']=original
# Validate long-distance motion as a detached point probe at 6m/s, 50ms ticks, not an actor.
def support_probe(points):
    tiles={c['file']:c for c in g.runtime['chunks']};cache={};samples=0;crossings=0;last=None;missing=[];travel=0;max_step=0
    for a,b in zip(points,points[1:]):
        d=math.dist(a,b);n=max(1,math.ceil(d/.3));travel+=d;max_step=max(max_step,d/n)
        for i in range(n+1):
            x,z=[a[k]+(b[k]-a[k])*i/n for k in [0,1]];key=f'{math.floor(x/250)}_{math.floor(z/250)}.json'
            if last is not None and key!=last:crossings+=1
            last=key
            if key not in cache:
                assert key in tiles,'route left streamed coverage';t=json.loads((ROOT/'geodata/brickell/chunks'/key).read_text());cache[key]=shape(t['land']).union(shape(t['roads'])).union(shape(t['sidewalks'])).buffer(1e-5)
            if not cache[key].covers(Point(x,z)):missing.append([x,z])
            samples+=1
    assert max_step<=.300001 and crossings>0
    footprints=[shape(q['footprint']) for q in g.runtime['buildingPlacements']];tree=STRtree(footprints);capsule=LineString(points).buffer(.42);potential=[g.runtime['buildingPlacements'][int(i)]['id'] for i in tree.query(capsule) if capsule.intersection(footprints[int(i)]).area>1e-4]
    return {'footprintCapsuleRadiusMetres':.42,'potentialFootprintConflicts':potential,'distanceMetres':round(travel,3),'samples':samples,'maxStepMetres':round(max_step,6),'chunkTransitions':crossings,'uniqueChunks':len(cache),'unsupportedSamples':len(missing),'firstUnsupported':missing[:3]}
probes={'brickellKeyPhysicalGeometry':support_probe(route['points'])}
port_route=next(r for r in out if r['name']=='mainland-port' and r['profile']=='pedestrian')
if port_route['status']=='topology-only':
    probes['mainlandPortTopology']=support_probe(port_route['points'])
    assert probes['mainlandPortTopology']['unsupportedSamples']==0
assert probes['brickellKeyPhysicalGeometry']['unsupportedSamples']==0
summary={'schemaChecks':'PASS including negative enabled-state fixtures','boundaryChecks':'PASS closure/holes/overlap/ownership rules; registry remains empty','accessChecks':'PASS private/conditional/one-way/profile separation','sources':{'edges':len(g.edges),'metadataWays':len(g.ways),'coordinateConflicts':len(g.coordinate_conflicts)},'longDistanceProbes':probes,'routes':[dict(name=r['name'],profile=r['profile'],status=r['status'],reason=r.get('reason'),lengthMetres=r.get('lengthMetres'),snapMetres=r.get('snapMetres')) for r in out]}
print(json.dumps(summary,indent=2))
if __name__=='__main__':
    import argparse
    parser=argparse.ArgumentParser();parser.add_argument('--write-evidence',action='store_true');args=parser.parse_args()
    if args.write_evidence:
        # Explicitly preparation-only output; normal validation is read-only.
        (ROOT/'geodata/preparation/route-evidence.json').write_text(json.dumps(summary,indent=2)+'\n')
