"""Read-only pilot acceptance: exact prior geometry/room/door signatures, four IDs, matched quality and bounded additions."""
import json
from pathlib import Path
D=Path(__file__).resolve().parent
before=json.loads((D/'before-views.json').read_text());after=json.loads((D/'after-views.json').read_text());ids={'w436125650:0','w255188232:0','w1179066271:0','w435374802:0'}
assert len(before)==len(after)==24
for a,b in zip(before,after):
 a,b=a['row'],b['row']
 for key in ['index','id','hour','angle','pose','canvas','quality']:assert a[key]==b[key],(key,a['index'])
 assert a['environment']==b['environment'],('lighting changed',a['index'])
 for key in ['entry','door','mappedGeometrySHA256','roomCollidersSHA256','furniturePlanSHA256','mappedCollidersSHA256','materials','collisionBoundaries']:assert a['snapshot'][key]==b['snapshot'][key],(key,a['index'])
 assert all(abs(x-y)<.1 for x,y in zip(a['camera'],b['camera'])),('camera mismatch',a['index'])
 assert b['quality']=={'pixelRatio':1,'effectScale':1}
 assert set(b['snapshot']['decorations']['ids'])==ids
for mode in ['on','off']:
 base=json.loads((D/f'before-cache-{mode}.json').read_text());new=json.loads((D/f'after-cache-{mode}.json').read_text());assert len(base['rows'])==len(new['rows'])==18
 for a,b in zip(base['rows'],new['rows']):
  assert (a['lap'],a['stop'])==(b['lap'],b['stop']);assert a['canvasPixels']==b['canvasPixels']==[1280,720];assert a['pixelRatio']==b['pixelRatio']==1;assert a['effectScale']==b['effectScale']==1
  assert set(b['decorationStats']['ids'])==ids and b['decorationStats']['roots']==4 and b['decorationStats']['attachedRoots']==4 and b['decorationStats']['duplicateRoots']==0
 for key in ['ownedBufferBytes','ownedTextures','boxes','drawObjects']:assert len({r['decorationStats'][key] for r in new['rows']})==1,('unbounded decoration ownership',key)
for filename in ['before-doors.json','before-min-doors.json','after-doors.json']:
 d=json.loads((D/filename).read_text());assert all(r['pass'] for r in d['rows']),filename
rollback=json.loads((D/'rollback.json').read_text());assert rollback['row']['snapshot']['decorations']['enabled'] is False
for key in ['entry','door','mappedGeometrySHA256','roomCollidersSHA256','furniturePlanSHA256','mappedCollidersSHA256','materials','collisionBoundaries']:assert rollback['row']['snapshot'][key]==before[0]['row']['snapshot'][key],('rollback changed original',key)
print('PASS: 24 paired normal day/night views; exact mapped geometry, base specs, materials, door/furniture/collision signatures; full quality; three matched laps in both cache modes; only four stable decoration owners; all actual-player size/door cases pass.')

print('Timing acceptance is separate: cache-off lap 2 return exceeds the proposed 5% p95 guard; see PHASE_2B_REPORT.md.')
