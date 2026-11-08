"""Read-only lighting isolation evidence; never edits production files."""
import json,statistics,hashlib,subprocess
from pathlib import Path
D=Path(__file__).resolve().parent;R=D.parents[2];docs=json.loads((D/'views.json').read_text());assert len(docs)==80
rows=[d['row']for d in docs];fixed=['spec','plan','colliders','detailColliders','leaves','style','ceiling','parts','detailMeshes','signs']
result={'runtimeCommit':'fe46cba','productionLightingModified':False,'diagnosticViews':80,'decision':'HOLD: no safe production correction demonstrated','conditions':[]}
for mode in ['first','third']:
 for hour in [13,22]:
  for store in range(4):
   group=[r for r in rows if (r['mode'],r['hour'],r['store'])==(mode,hour,store)];base=next(r for r in group if r['variant']=='baseline');expected=8 if mode=='first'else 2;assert len(group)==expected
   for r in group:
    assert r['environment']==str(hour)+'.0clear' and r['quality']=={'pixels':[1280,720],'dpr':1,'effectScale':1}
    for key in fixed:assert r['sourceSnapshot'][key]==base['sourceSnapshot'][key],(key,r['index'])
    assert r['sourceSnapshot']['floor']['color']==base['sourceSnapshot']['floor']['color']
    assert all(abs(a-b)<.1 for a,b in zip(r['camera'],base['camera']))
    assert r['sourceSnapshot']['renderer']['shadowMapEnabled']is False
    assert r['renderInputs']['sun']==(0 if r['variant']=='sun-off'else(1.9 if hour==13 else .45))
    assert r['renderInputs']['hemi']==(0 if r['variant']=='hemi-off'else(1.8 if hour==13 else .78))
    if r['variant']=='floor-no-directional':assert r['shaderPatched']
    assert len(r['screenSamples'])==9 and all(p is None or p['rgba'][3]==255 for p in r['screenSamples'])
   if mode=='first':
    measures=[]
    for r in group:
     values=[.2126*p['rgba'][0]+.7152*p['rgba'][1]+.0722*p['rgba'][2]for p in r['screenSamples']if p];assert len(values)==9
     measures.append({'index':r['index'],'variant':r['variant'],'meanDisplayLuma255':statistics.mean(values),'whiteProbeCount':sum(all(c>=250 for c in p['rgba'][:3])for p in r['screenSamples']if p)})
    result['conditions'].append({'id':base['id'],'hour':hour,'mode':mode,'measures':measures,'deepSunBlocked':sum(q['sun']is not None for q in base['geometryOcclusion']if q['local'][1]>=7),'shellSunUnblocked':[q['local']for q in base['geometryOcclusion']if q['sun']is None],'shellRimUnblocked':[q['local']for q in base['geometryOcclusion']if q['rim']is None]})
for doc in docs:assert doc['sourceSHA256']=='9117d17c4089e0196a5fd4f1ef9a696b105f647c2914faab0a26dbed9109087a' and doc['persistentWritesForwarded']==0 and doc['storageIsolation']
assert not subprocess.check_output(['git','diff','fe46cba','--','index.html','realmap.html','tools','geodata','models','cc'],cwd=R)
result['productionSHA256']=hashlib.sha256((R/'index.html').read_bytes()).hexdigest();assert result['productionSHA256']==docs[0]['sourceSHA256']
p=D/'normal-lifecycle.json'
if p.exists():
 data=json.loads(p.read_text())['rows'];near=[r for r in data if r.get('id')];far=[r for r in data if r.get('stage')=='far'];assert len(near)==12 and len(far)==3
 ids={}
 for r in near:
  s=r['snapshot'];assert len(s['signs'])==1 and s['renderer']['shadowMapEnabled']is False and s['floor']['emissiveIntensity']==.13 and s['floor']['roughness']==.7
  identity=(s['roomUUID'],s['signs'][0]['uuid'],s['signs'][0]['textureUUID']);assert r['id']not in ids or ids[r['id']]==identity;ids[r['id']]=identity
 for r in far:assert all(not a['visible'] and not a['detail']and len(a['signs'])==1 for a in r['stores'])
 result['normalStreamingCycles']=3
(D/'summary.json').write_text(json.dumps(result,indent=2)+'\n');print('PASS: 80 controlled views, exact source/sign/layout/collision preservation, shader diagnostic and geometry-ray evidence. Production unchanged; correction held.')
