"""Read-only summaries of the predeclared nine-run, three-condition experiment."""
import json, statistics
from pathlib import Path
D=Path(__file__).resolve().parent
order=[('original','on','off'),('off','on','original'),('on','original','off')]
summary=[]
for round_no,conditions in enumerate(order,1):
 for condition in conditions:
  path=D/f'round-{round_no}-{condition}.json'
  if not path.exists():continue
  doc=json.loads(path.read_text());assert doc['cache']=='off' and doc['persistentWritesForwarded']==0 and doc['storageIsolation'] is True
  expected='1845f1d0460f2a9bf21c0a22a0671c6f8c7920c40a09580dbd4aa59cc3a90513' if condition=='original' else '5251f96bef52903e4b4894656fe6c853bb79066038e3ae2f969e41e47a133a41'
  assert doc['sourceSHA256']==expected
  assert doc['facadePilot']==('on' if condition=='on' else 'off')
  data=doc['rows'];assert data['visibility']=='visible'
  rows=data['rows'];assert len(rows)==18
  for row in rows:
   a=row['originalWindow'];assert a['samples']==300
   assert a['stats']['canvasPixels']==[1280,720] and a['stats']['effectScale']==1 and a['stats']['pixelRatio']==1
   dec=a['decorations']
   if condition=='on':assert dec['roots']==dec['attachedRoots']==4 and dec['duplicateRoots']==0
   elif condition=='off':assert dec['roots']==0 and dec['enabled'] is False
   else:assert dec is None
  returns=[r for r in rows if r['stop']=='brickell-return'];assert len(returns)==3
  for r in returns:
   assert r['steady']['samples']==600
   for w in [r['originalWindow'],r['steady']]:
    assert w['stats']['canvasPixels']==[1280,720] and w['stats']['pixelRatio']==1 and w['stats']['effectScale']==1
    assert len(w['frames'])==w['samples']
    assert w['p95Ms']==sorted(w['frames'])[int(.95*w['samples'])-1]
  summary.append({'round':round_no,'condition':condition,'sourceSHA256':doc['sourceSHA256'],'gcSupported':data['gcSupported'],'returns':[{'lap':r['lap'],'loadingMs':r['loading']['duration'],**{name:{k:w[k] for k in ('p50Ms','p95Ms','p99Ms','maxMs','cpuP95Ms','changes','longTasks','gcEntries','stats','decorations')} for name,w in [('originalWindow',r['originalWindow']),('steady',r['steady'])]}} for r in returns]})
comparisons=[]
for n in range(1,4):
 grouped={x['condition']:x for x in summary if x['round']==n}
 if len(grouped)!=3:continue
 for lap in range(3):
  for window in ('originalWindow','steady'):
   values={c:grouped[c]['returns'][lap][window]['p95Ms'] for c in grouped}
   comparisons.append({'round':n,'lap':lap+1,'window':window,'p95Ms':values,'onVsOriginalPct':100*(values['on']/values['original']-1),'onVsOffPct':100*(values['on']/values['off']-1)})
for run in summary:
 for ret in run['returns']:
  for key in ('originalWindow','steady'):
   w=ret[key];raw=json.loads((D/f"round-{run['round']}-{run['condition']}.json").read_text())['rows']['rows'];source=next(r for r in raw if r['lap']==ret['lap'] and r['stop']=='brickell-return')[key]
   w['over25msPct']=100*sum(t>25 for t in source['frames'])/len(source['frames'])
for run in summary:
 raw=json.loads((D/f"round-{run['round']}-{run['condition']}.json").read_text())['rows']['rows']
 for ret in run['returns']:
  source=next(r for r in raw if r['lap']==ret['lap'] and r['stop']=='brickell-return')['originalWindow']
  ret['originalWindow']['legacyIndexedP95Ms']=sorted(source['frames'])[285]
legacy=[]
for n in range(1,4):
 grouped={x['condition']:x for x in summary if x['round']==n}
 if len(grouped)!=3:continue
 for lap in range(3):
  v={c:r['returns'][lap]['originalWindow']['legacyIndexedP95Ms'] for c,r in grouped.items()}
  legacy.append({'round':n,'lap':lap+1,'p95Ms':v,'onVsOriginalPct':100*(v['on']/v['original']-1),'onVsOffPct':100*(v['on']/v['off']-1)})
failed=[c for c in comparisons if c['onVsOriginalPct']>5 or c['onVsOffPct']>5]
result={'completedRuns':len(summary),'order':order,'runs':summary,'comparisons':comparisons,'legacyIndexedPrimaryComparisons':legacy,'decision':{'recommendation':'HOLD formal acceptance; preserve pilot unchanged','guardPassed':not failed if len(summary)==9 else None,'failures':failed,'sampledFrameIntervals':len(summary)*7200,'facadeSpecificCausationEstablished':False}}
(D/'summary.json').write_text(json.dumps(result,indent=2)+'\n')
print('Completed runs:',len(summary))
for x in summary:print(x['round'],x['condition'],[(r['lap'],round(r['originalWindow']['p95Ms'],2),round(r['steady']['p95Ms'],2)) for r in x['returns']])
for c in comparisons:print(c['round'],c['lap'],c['window'],{k:round(v,2) for k,v in c['p95Ms'].items()},round(c['onVsOriginalPct'],2),round(c['onVsOffPct'],2))
