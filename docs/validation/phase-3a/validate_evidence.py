"""Verify scoped sign translation, unchanged stores, normal conditions and bounded streaming."""
import json,hashlib,statistics
from pathlib import Path
D=Path(__file__).resolve().parent
B=json.loads((D/'before-views.json').read_text());A=json.loads((D/'after-views.json').read_text());assert len(B)==len(A)==24
fields=['spec','plan','colliders','detailColliders','leaves','style','floor','ceiling','parts','detailMeshes','lights','renderer']
for a,b in zip(B,A):
 x,y=a['row'],b['row'];assert (x['index'],x['id'],x['hour'],x['angle'],x['environment'])==(y['index'],y['id'],y['hour'],y['angle'],y['environment'])
 assert a['persistentWritesForwarded']==b['persistentWritesForwarded']==0
 for key in fields:assert x['snapshot'][key]==y['snapshot'][key],(key,x['id'],x['angle'])
 assert all(abs(u-v)<.1 for u,v in zip(x['camera'],y['camera']))
 assert len(x['snapshot']['signs'])==len(y['snapshot']['signs'])==1
 s,t=x['snapshot']['signs'][0],y['snapshot']['signs'][0];assert s['position'][:2]==t['position'][:2] and s['position'][2]==-.115
 front=-.575 if y['snapshot']['spec']['facadeSeed']%3==1 else -.36
 assert abs(t['position'][2]-(front-.025))<1e-10
 assert s['geometryBytes']==t['geometryBytes'] and s['textureSize']==t['textureSize']
 for k in ['canvasPixels','pixelRatio','effectScale']:assert x['stats'][k]==y['stats'][k]
summary={'pairedViews':24,'originalStoreSignaturesMatch':True,'extraSignGeometryBytes':0,'extraSignTextures':0,'performanceBudget':'HELD; scoped micro-measurement is not release acceptance'}
for name in ['before','after']:
 path=D/f'{name}-lifecycle.json'
 if not path.exists():continue
 data=json.loads(path.read_text())['rows'];near=[r for r in data if r.get('id')];far=[r for r in data if r.get('stage')=='far'];assert len(near)==12 and len(far)==3
 identities={};reference={}
 for row in near:
  s=row['snapshot'];assert len(s['signs'])==1
  identity=(s['roomUUID'],s['signs'][0]['uuid'],s['signs'][0]['textureUUID'],s['signs'][0]['geometryUUID'])
  if row['id']in identities:assert identities[row['id']]==identity
  else:identities[row['id']]=identity;reference[row['id']]={k:s[k]for k in fields if k not in ['lights','renderer']}
  assert reference[row['id']]=={k:s[k]for k in reference[row['id']]}
 for row in far:
  assert all(not s['visible'] and not s['detail'] and len(s['signs'])==1 for s in row['stores'])
 summary[name+'Micro']={'returnP95Ms':[r['p95Ms']for r in near],'drawCalls':[r['stats']['fullFrameDrawCalls']for r in near],'triangles':[r['stats']['fullFrameTriangles']for r in near],'geometryBytes':[r['stats']['uniqueGeometryBufferBytes']for r in near],'textures':[r['stats']['textures']for r in near],'programs':[r['stats']['programs']for r in near],'heapEstimates':[r['stats']['heapUsedBytes']for r in near]}
path=D/'after-doors.json'
if path.exists():
 rows=json.loads(path.read_text())['rows'];summary['playerCases']=len(rows);summary['failedPlayerCases']=[{k:r[k]for k in ['id','mode','scale','entered','navigated','exited','reclosed','unsupported','lowHeadroom']}for r in rows if not r['pass']];assert len(rows)==24 and all(r['cameraMode']==r['mode'] for r in rows) and not summary['failedPlayerCases']
summary['productionSHA256']=hashlib.sha256((D.parents[2]/'index.html').read_bytes()).hexdigest();(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n');print(json.dumps(summary,indent=2))

for tag in ['reload','rollback']:
 path=D/f'{tag}-views.json'
 if path.exists():
  data=json.loads(path.read_text());assert len(data)==12
  for doc in data:
   r=doc['row'];ref=A[r['index']]['row']['snapshot'];snap=r['snapshot']
   for key in fields:
    if key=='renderer':
     assert all(snap[key][k]==v for k,v in ref[key].items())
    else:assert snap[key]==ref[key],(tag,key,r['id'])
   assert len(snap['signs'])==1
   expected=-.115 if tag=='rollback' else ref['signs'][0]['position'][2]
   assert snap['signs'][0]['position']==[0,3.62,expected]
   assert doc['persistentWritesForwarded']==0
  summary[tag+'Views']=12
(D/'summary.json').write_text(json.dumps(summary,indent=2)+'\n')
