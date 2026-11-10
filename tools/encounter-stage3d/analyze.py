"""Reuse Stage3C per-frame analysis; compare concurrent frozen-baseline/optimized pairs."""
import pathlib,json,statistics
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3d';P=D/'performance'
source=(R/'tools/encounter-profile/analyze.py').read_text().split("if __name__=='__main__':")[0]
source=source.replace("'peerSample','compile'", "'peerSample','snapshot','compile'")
ns={'__file__':str(R/'tools/encounter-profile/analyze.py')};exec(compile(source,'stage3c-analysis','exec'),ns)
rows=[]
for path in sorted(P.glob('*.json')):
 a=json.loads(path.read_text());assert a['pass'],(path,a.get('error'));row=ns['analyze'](a);row['variant']=a['variant'];rows.append(row)
(D/'analysis.json').write_text(json.dumps(rows,indent=2)+'\n')
pairs=[]
for mode,kinds in [('trace',['0','a','b','2']),('coarse',['2'])]:
 for kind in kinds:
  for repeat in range(1,4):
   match={v:next((r for r in rows if r['case']==f'{v}-{mode}-{kind}-{repeat}'),None) for v in ['before','after']}
   if not all(match.values()):continue
   for phaseIndex in range(4):
    b,a=(match[v]['phases'][phaseIndex] for v in ['before','after']);metrics={}
    for name,fn in {'broad':lambda p:p['CPU']['broad'],'population':lambda p:p['CPU']['manager'],'render':lambda p:p['CPU']['render'],'RAF_CPU':lambda p:p['CPU']['raf'],'collision':lambda p:p['collisionCPUPerFrame'],'frame':lambda p:p['frameTiming']['interval'],'GPU':lambda p:p['frameTiming']['gpuMs']}.items():
     old,new=fn(b),fn(a)
     if old is None or new is None:metrics[name]=None;continue
     metrics[name]={'before':old,'after':new,'meanReductionPercent':100*(old['mean']-new['mean'])/old['mean'] if old['mean'] else None}
    pairs.append({'mode':mode,'kind':kind,'repeat':repeat,'phase':b['phase'],'metrics':metrics,'beforeSlowRate':b['slowIntervals']/b['frames'],'afterSlowRate':a['slowIntervals']/a['frames'],'beforeSlow':b['slowIntervals'],'afterSlow':a['slowIntervals'],'beforeFrames':b['frames'],'afterFrames':a['frames']})
(D/'pairs.json').write_text(json.dumps(pairs,indent=2)+'\n')
for pair in pairs:
 if pair['phase']!='moving':continue
 b=pair['metrics']['broad'];f=pair['metrics']['frame'];print(pair['mode'],pair['kind'],pair['repeat'],'broad',round(b['before']['mean'],3),'->',round(b['after']['mean'],3),'p95',round(f['before']['p95'],2),'->',round(f['after']['p95'],2))
