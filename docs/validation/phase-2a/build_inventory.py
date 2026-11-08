import json,math,csv,hashlib
from pathlib import Path
from collections import Counter,defaultdict
from shapely.geometry import shape,Polygon,Point,LineString
from shapely.strtree import STRtree
R=Path.cwd();G=R/'geodata';O=R/'docs/validation/phase-2a'
r=json.load(open(G/'brickell/runtime.json'));p=json.load(open(G/'portmiami/runtime.json'));manifest=json.load(open(G/'ground-floors/manifest.json'));entries={e['id']:e for e in manifest['entries']};review={e['id'] for e in manifest['review']};port=shape(p['land'])
stores=[s for f in ['pilot','rollout','businesses'] for s in json.load(open(G/f'walkin-stores/{f}.json'))['stores']];store={s['buildingId']:s for s in stores}
# Existing merchandising rules, explicitly not official neighborhood boundaries.
def area(x,z):
 if port.covers(Point(x,z)):return 'PortMiami (land polygon)'
 if x<2100 and z>-450:return 'Little Havana (provisional)'
 if x<2900 and z<-950:return 'Overtown (provisional)'
 if z>-50:return 'Brickell (provisional)'
 return 'Downtown (provisional)'
roads=[LineString(q['pts']) for q in r['roads'] if q.get('layer',0)==0 and q.get('highway') not in ['motorway','motorway_link','trunk','trunk_link','construction']];tree=STRtree(roads)
rows=[];no=[];mapped={};facades=['FAC_stucco','FAC_aqua','FAC_office','FAC_glass']
for f in sorted((G/'density').glob('*.json')):
 for q in json.load(open(f)).get('buildings',[]):
  mapped[q['id']]=q;e=entries[q['id']];poly=shape(q['footprint']);x,z=q['center'];s=store.get(q['id']);l=e.get('lobby')
  row=dict(family='mapped',id=q['id'],source=f.as_posix().split('/geodata/')[1],area=area(x,z),x=x,z=z,height=q['height'],footprintArea=round(poly.area,3),footprint=json.dumps(q['footprint'],separators=(',',':')),footprintKind='cached-OSM-polygon',facade=facades[q['style']],baseCategory=e['category'],categorySource=e['categorySource'],baseHeight=e['height'],configuration='preserved-business' if s else 'fitted-lobby' if l else 'base-only-no-fit',storeId=s['id'] if s else None,businessCategory=s['category'] if s else None,layout=s.get('layoutTemplate') if s else None,lobbyWidth=l['width'] if l else s['width'] if s else None,lobbyDepth=l['depth'] if l else s['depth'] if s else None)
  rows.append(row)
  if q['id'] in review:
   edges=[]
   for a,b in zip(poly.exterior.coords,list(poly.exterior.coords)[1:]):
    length=math.dist(a,b)
    if length<6:continue
    ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;mx,mz=(a[0]+b[0])/2,(a[1]+b[1])/2;nx,nz=-uz,ux
    if not poly.contains(Point(mx+nx*.2,mz+nz*.2)):nx,nz=-nx,-nz
    outside=Point(mx-nx*1.5,mz-nz*1.5);d=outside.distance(roads[int(tree.nearest(outside))]);edges.append((length,d))
   eligible=[e for e in edges if e[1]<=32];rect=list(poly.minimum_rotated_rectangle.exterior.coords);dims=[math.dist(rect[i],rect[i+1]) for i in range(4)]
   classification='short-frontage' if not edges else 'road-distance-over-32m' if not eligible else 'thin-or-shallow-envelope' if min(dims)<5.2 else 'irregular-containment-or-sampling'
   no.append(dict(id=q['id'],area=row['area'],classCode=classification,footprintArea=round(poly.area,3),minEnvelope=round(min(dims),3),maxEdge=round(max([e[0] for e in edges],default=0),3),nearestEligibleEdgeRoadMetres=round(min([e[1] for e in edges],default=0),3),streetEligibleEdges=len(eligible),cell=f.name,baseCategory=e['category'],height=q['height'],sourceReason='No contained street-facing room fits; architectural base retained, no fabricated entrance.'))
src=json.load(open(G/'brickell/source-inventory.json'));original={b['n']:b for b in src['buildings']};sky=json.load(open(G/'brickell/skyline-assets.json'));assets={b['n']:b for b in sky['assets']}
for family,placements in [('original-interactive',r['placements']),('original-skyline',r['backgroundPlacements']),('reused-infill',r['infillPlacements'])]:
 for q in placements:
  asset=original.get(q['n']) or assets[q['n']];w,d=asset['width'],asset['depth'];c,s=math.cos(q['yaw']),math.sin(q['yaw']);corners=[[q['x']+c*x+s*z,q['z']-s*x+c*z] for x,z in [(-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2),(-w/2,-d/2)]]
  rows.append(dict(family=family,id=q.get('instanceId',q['source']),sourceModel=q['n'],source='brickell/runtime.json',area=area(q['x'],q['z']),x=q['x'],z=q['z'],height=asset['height'],footprintArea=round(w*d,3),footprint=json.dumps({'type':'Polygon','coordinates':[corners]},separators=(',',':')),footprintKind='rotated-authored-envelope-not-OSM-lot',facade='authored-original' if family=='original-interactive' else ('|'.join(sorted({part['mesh'] for part in asset.get('parts',[]) if part['mesh'].startswith(('SKY','FAC'))})) or 'authored-original'),baseCategory='upgradeSkylineBase' if 'parts' in asset else 'authored-original',configuration='existing-interactive-door' if family=='original-interactive' else 'shared-skyline-base-template' if 'parts' in asset else 'reused-authored-assembly-no-new-interaction'))
rows.append(dict(family='protected-landmark',id='scallywag-towers',source='brickell/runtime.json:tower + source-inventory.json:landmarks',area=area(r['tower']['x'],r['tower']['z']),x=r['tower']['x'],z=r['tower']['z'],heightReference='deck 110m; total rendered height not certified',footprintKind='protected landmark; site OSM w995059087; physical outline not inferred from lot',facade='authored-original-protected',baseCategory='authored-original-protected',configuration='Skydeck/bar/pool/lobby/helipad; do not modify'))
fields=list(dict.fromkeys(k for row in rows for k in row));
with open(O/'architecture-inventory.csv','w') as f:
 writer=csv.DictWriter(f,fieldnames=fields,lineterminator="\n");writer.writeheader();writer.writerows(rows)
(O/'no-fit-review.json').write_text(json.dumps(no,indent=2)+'\n')
summary=dict(baseline='bc02199',runtimeBaseline='4dc3b90',areaPolicy='Port land membership; otherwise existing build_business_catalog.py merchandising hints, not approved administrative or territory boundaries',totalRows=len(rows),families=dict(Counter(q['family'] for q in rows)),mappedByArea={},allPlacementFamiliesByArea={},baseCategories=manifest['counts'],noFitClasses=dict(Counter(q['classCode'] for q in no)),noFitByArea=dict(Counter(q['area'] for q in no)),noFitSamples={},categorySources=dict(Counter(e['categorySource'] for e in entries.values())),businessCategories=dict(Counter(s['category'] for s in stores)),catalogLayouts=sum(len(c['layouts']) for c in json.load(open(G/'walkin-stores/catalog.json'))['categories']),lobbySeedsByCategory={},portLotCount=len(p['buildingPlacements']),portDensitySkipLots=len(r['generatedPortLots']),tower=r['tower'],portLots=[{'id':q['id'],'center':q['center'],'footprint':q['footprint'],'width':q['width'],'depth':q['depth'],'placementStatus':'density-owned-skip' if q['id'] in r['generatedPortLots'] else 'runtime-fit-or-review-not-certified-rendered'} for q in p['buildingPlacements']])
for a in sorted(set(q['area'] for q in rows)):
 subset=[q for q in rows if q['area']==a];m=[q for q in subset if q['family']=='mapped'];summary['allPlacementFamiliesByArea'][a]=dict(Counter(q['family'] for q in subset));summary['mappedByArea'][a]=dict(count=len(m),heightRange=[min(q['height'] for q in m),max(q['height'] for q in m)] if m else None,facades=dict(Counter(q['facade'] for q in m)),configurations=dict(Counter(q['configuration'] for q in m)))
for code in summary['noFitClasses']:summary['noFitSamples'][code]=[q for q in no if q['classCode']==code][:3]
for cat in manifest['counts']:
 ls=[e for e in entries.values() if e['category']==cat and e.get('lobby')];summary['lobbySeedsByCategory'][cat]={'count':len(ls),'variants':dict(Counter(e['seed']%3 for e in ls))}
summary['sourceHashes']={f:hashlib.sha256((R/f).read_bytes()).hexdigest() for f in ['index.html','tools/ground-floors.js','tools/mapped-buildings.js','tools/walkin-stores.js','geodata/ground-floors/manifest.json']}
(O/'inventory-summary.json').write_text(json.dumps(summary,indent=2)+'\n')
print(json.dumps({k:summary[k] for k in ['totalRows','families','mappedByArea','noFitClasses','noFitByArea','categorySources','lobbySeedsByCategory']},indent=2))
