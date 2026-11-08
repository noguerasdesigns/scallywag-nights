"""Read-only Phase 2C preservation checks; writes only the documentation summary."""
import hashlib,json,subprocess
from pathlib import Path
D=Path(__file__).resolve().parent;R=D.parents[2]
views=json.loads((D/'views.json').read_text());reload=json.loads((D/'reload-views.json').read_text());rollback=json.loads((D/'rollback-views.json').read_text());life=json.loads((D/'lifecycle.json').read_text());doors=json.loads((D/'doors.json').read_text())
keys=['entry','door','mappedGeometrySHA256','roomCollidersSHA256','furniturePlanSHA256','mappedCollidersSHA256','materials','collisionBoundaries']
base={v['row']['id']:v['row']['snapshot']for v in views[:4]}
def original(s):return {k:s[k]for k in keys}
for doc in views+reload+rollback+[life,doors]:
 assert doc['sourceSHA256']=='5251f96bef52903e4b4894656fe6c853bb79066038e3ae2f969e41e47a133a41'
 assert doc['storageIsolation'] and doc['persistentWritesForwarded']==0
for v in views+reload+rollback:
 r=v['row']
 if r['status']!='NORMAL_GAMEPLAY_FRAME':continue
 assert r['render']=={'pixels':[1280,720],'dpr':1,'effectScale':1}
 assert r['environment']['key']==str(r['hour'])+'.0clear'
 if v in reload+rollback:assert original(r['snapshot'])==original(base[r['id']]),('reload/rollback original mismatch',r['id'])
 if v in rollback:assert r['decorations']['roots']==0 and not r['decorations']['enabled']
 elif r.get('snapshot'):assert r['decorations']['roots']==4 and r['decorations']['attachedRoots']==4 and r['decorations']['duplicateRoots']==0
for r in life['rows']:
 if r['stage']=='near':assert r['room'] and original(r['snapshot'])==original(base[r['id']]);dec=r['snapshot']['decorations']
 else:assert not any(q['loaded']for q in r['rooms']);dec=r['decorations']
 assert dec['roots']==dec['attachedRoots']==4 and dec['duplicateRoots']==0 and dec['ownedBufferBytes']==2288 and dec['ownedTextures']==4
assert len(doors['rows'])==8 and all(r['pass']for r in doors['rows'])
source=json.loads((D/'source-validation.json').read_text())
for f,digest in source['hashes'].items():assert hashlib.sha256((R/f).read_bytes()).hexdigest()==digest,f
assert not subprocess.check_output(['git','diff','ddf0e81','--','index.html','realmap.html','tools','geodata','models','cc'],cwd=R)
summary={'baseline':'d2c17de','runtime':'ddf0e81','sourceAndRuntimeUnchanged':True,'normalViews':sum(v['row']['status']=='NORMAL_GAMEPLAY_FRAME'for v in views),'heldViews':[{'index':v['row']['index'],'id':v['row']['id']}for v in views if v['row']['status']!='NORMAL_GAMEPLAY_FRAME'],'doorCases':8,'doorCasesPassed':8,'lifecycleCycles':2,'reloadViews':len(reload),'rollbackViews':len(rollback),'noFitHolds':source['heldCount'],'performanceAcceptance':'HELD; no benchmark repeated','scope':'Representatives only; no citywide clearance or ownership approval'}
(D/'validation-summary.json').write_text(json.dumps(summary,indent=2)+'\n');print(json.dumps(summary,indent=2))
