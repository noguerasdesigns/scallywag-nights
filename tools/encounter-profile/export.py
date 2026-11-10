"""Export inspectable per-frame CSV and an SVG engineering budget timeline."""
import pathlib,json,csv,gzip,html
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3c'
with gzip.open(D/'frames.csv.gz','wt',newline='') as f:
 w=csv.writer(f);w.writerow(['case','mode','phase','frame','raf_timestamp_ms','interval_ms','RAF_CPU_ms','manager_CPU_ms','render_CPU_ms','broad_CPU_ms','physical_CPU_ms','support_CPU_ms','headroom_CPU_ms','static_narrow_exclusive_ms','dynamic_CPU_ms','animation_CPU_ms','skeleton_CPU_ms','GPU_ms','motor_calls','support_calls','peerBody_calls','global_candidates','callback_delay_ms','heap_delta_bytes'])
 for p in sorted(D.glob('*.json')):
  if not p.name.startswith(('trace-','coarse-')):continue
  a=json.loads(p.read_text());names=a['profileMeta']['names'];N=len(names)
  def val(r,k,col='inclusive'):
   if a['mode']=='coarse' and k not in {'raf','game','render','submit','manager','actor','broad','animation'}:return None
   return sum(r[col][names.index(k)+i*N] for i in range(3))
  for phase in a['phases']:
   for r in phase['frames']:w.writerow([a['caseId'],a['mode'],phase['name'],r['serial'],r['t'],r['interval'],*[val(r,k) for k in ['raf','manager','render','broad','physical','support','headroom']],val(r,'static','exclusive'),*[val(r,k) for k in ['dynamic','animation','skeleton']],r.get('gpuMs'),*[val(r,k,'calls') for k in ['motor','support','peerBodyCalls','globalCandidates']],r['firstCallbackDelay'],r['heapDelta']])
a=json.loads((D/'trace-2-1.json').read_text());rows=a['phases'][1]['frames'];names=a['profileMeta']['names'];N=len(names)
def v(r,k):return sum(r['inclusive'][names.index(k)+i*N] for i in range(3))
x0=80;x1=1050;T=rows[-1]['t']-rows[0]['t'];X=lambda t:x0+(x1-x0)*t/T
parts=['<svg xmlns="http://www.w3.org/2000/svg" width="1100" height="680" viewBox="0 0 1100 680"><rect width="1100" height="680" fill="#fff"/><style>text{font-family:Arial,sans-serif;fill:#253244;font-size:13px}.grid{stroke:#e4e8ed;stroke-width:1}</style>']
def text(x,y,s,size=13):parts.append(f'<text x="{x}" y="{y}" style="font-size:{size}px">{html.escape(s)}</text>')
def line(x,y,u,z,color,width=1,dash=''):parts.append(f'<line x1="{x:.2f}" y1="{y:.2f}" x2="{u:.2f}" y2="{z:.2f}" stroke="{color}" stroke-width="{width}" stroke-dasharray="{dash}"/>')
def grid(top,h,limit,label):
 text(x0,top-15,label,16)
 for m in range(0,limit+1,5):
  y=top+h-h*m/limit;line(x0,y,x1,y,'#e4e8ed');text(40,y+4,str(m))
 for i in range(7):
  x=x0+(x1-x0)*i/6;line(x,top,x,top+h,'#eef0f4');text(x-8,top+h+19,f'{T*i/6000:.1f}')
 text(13,top+10,'ms')
text(35,32,'Two active pedestrians: main-thread work exceeds the frame budget',23)
text(35,55,'trace-2-1 · approved Downtown clip · moving workload · detailed instrumentation',14)
top,h,limit=125,170,40;grid(top,h,limit,'Measured CPU / GPU work and the following RAF interval')
series=[('Next RAF interval','#182532',[(r['t']-rows[0]['t'],rows[i+1]['interval']) for i,r in enumerate(rows[:-1])]),('Combined RAF CPU','#d95f02',[(r['t']-rows[0]['t'],v(r,'raf')) for r in rows]),('GPU elapsed','#247d64',[(r['t']-rows[0]['t'],r.get('gpuMs',0)) for r in rows])]
for j,(name,color,points)in enumerate(series):
 pts=' '.join(f'{X(t):.2f},{top+h-h*value/limit:.2f}' for t,value in points);parts.append(f'<polyline points="{pts}" fill="none" stroke="{color}" stroke-width="1.5"/>');line(80+j*260,80,105+j*260,80,color,2);text(112+j*260,84,name)
y=top+h-h*16.7/limit;line(x0,y,x1,y,'#c43c39',1,'6 4');line(860,80,885,80,'#c43c39',1,'6 4');text(892,84,'16.7 ms budget')
top,h,limit=395,185,25;grid(top,h,limit,'Disjoint components of the same main-thread CPU work')
colors=['#346c9c','#b44d79','#51a686','#c1c7cf'];labels=['Render CPU','Collider collection','Support probes','Other CPU']
for i,r in enumerate(rows):
 x=X(r['t']-rows[0]['t']);width=max(1,(X(rows[min(i+1,len(rows)-1)]['t']-rows[0]['t'])-x) if i<len(rows)-1 else 3);values=[v(r,'render'),v(r,'broad'),v(r,'support'),max(0,v(r,'raf')-v(r,'render')-v(r,'broad')-v(r,'support'))];base=0
 for value,color in zip(values,colors):
  y=top+h-h*(base+value)/limit;parts.append(f'<rect x="{x:.2f}" y="{y:.2f}" width="{width:.2f}" height="{h*value/limit:.2f}" fill="{color}"/>');base+=value
y=top+h-h*16.7/limit;line(x0,y,x1,y,'#c43c39',1,'6 4')
for i,(label,color)in enumerate(zip(labels,colors)):parts.append(f'<rect x="{80+i*235}" y="348" width="15" height="12" fill="{color}"/>');text(102+i*235,359,label)
text(420,620,'Time within moving window (seconds)',14)
text(35,650,'CPU components are measured per frame before aggregation. GPU time overlaps CPU; do not add it to CPU.',13)
text(35,669,'The detailed profiler has overhead. Three lower-detail controls are retained separately; no optimization was applied.',12)
parts.append('</svg>');(D/'frame-budget.svg').write_text(''.join(parts))
print('Exported frames.csv.gz and frame-budget.svg')
