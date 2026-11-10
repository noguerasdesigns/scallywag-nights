"""Before/after figure from actual per-frame measurements, never a synthetic lookup benchmark."""
import pathlib,json,statistics,html,csv,gzip
R=pathlib.Path(__file__).resolve().parents[2];D=R/'docs/validation/phase-4b-stage3d';pairs=json.loads((D/'pairs.json').read_text());moving=[p for p in pairs if p['mode']=='trace' and p['kind']=='2' and p['phase']=='moving'];assert len(moving)==3
parts=['<svg xmlns="http://www.w3.org/2000/svg" width="1100" height="690" viewBox="0 0 1100 690"><rect width="1100" height="690" fill="white"/><style>text{font-family:Arial,sans-serif;fill:#243447;font-size:13px}</style>']
def text(x,y,s,size=13):parts.append(f'<text x="{x}" y="{y}" style="font-size:{size}px">{html.escape(s)}</text>')
def line(x,y,u,v,color):parts.append(f'<line x1="{x}" y1="{y}" x2="{u}" y2="{v}" stroke="{color}"/>')
def rect(x,y,w,h,color):parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{color}"/>')
colors={'before':'#a64d79','after':'#278878'};text(35,32,'Two active pedestrians: allocation-minimized peer identity lookup',23);text(35,57,'Three matched detailed pairs · same route, models, safety checks and rendering quality',14)
for i,(v,c)in enumerate(colors.items()):rect(70+i*210,76,17,12,c);text(95+i*210,87,'Accepted baseline' if v=='before' else 'Optimized snapshot')
text(70,119,'Median of per-run mean CPU per frame (ms); categories overlap and are not summed',16)
base=330;H=185;limit=15
for k in range(0,16,3):y=base-H*k/limit;line(65,y,1060,y,'#e0e5ea');text(35,y+4,str(k))
metrics=[('broad','Collider collection'),('collision','Collision/support'),('population','Population callback'),('render','Native render CPU'),('RAF_CPU','Complete RAF work')]
limit=24
# Redraw the axes with the range required by the measured complete callback work.
rect(30,135,1040,210,'white')
for k in range(0,25,4):y=base-H*k/limit;line(65,y,1060,y,'#e0e5ea');text(35,y+4,str(k))
for j,(key,label)in enumerate(metrics):
 centre=160+j*195;text(centre-77,355,label)
 for offset,(v,color)in zip([-44,6],colors.items()):
  values=[p['metrics'][key][v]['mean'] for p in moving];med=statistics.median(values);height=H*med/limit;rect(centre+offset,base-height,40,height,color);text(centre+offset,base-height-8,f'{med:.2f}')
  for i,value in enumerate(values):parts.append(f'<circle cx="{centre+offset+9+i*10}" cy="{base-H*value/limit}" r="2.5" fill="#1c2935"/>')
text(70,402,'Moving RAF interval percentiles (ms); dots retain all three repeated runs',16)
base=595;H=165;limit=40
for k in range(0,41,10):y=base-H*k/limit;line(65,y,1060,y,'#e0e5ea');text(35,y+4,str(k))
for j,q in enumerate(['p50','p95','p99']):
 centre=270+j*300;text(centre-15,620,q)
 for offset,(v,color)in zip([-46,6],colors.items()):
  values=[p['metrics']['frame'][v][q] for p in moving];med=statistics.median(values);height=H*med/limit;rect(centre+offset,base-height,40,height,color);text(centre+offset,base-height-8,f'{med:.1f}')
  for i,value in enumerate(values):parts.append(f'<circle cx="{centre+offset+9+i*10}" cy="{base-H*value/limit}" r="2.5" fill="#1c2935"/>')
text(35,658,'All values come from two visible, walking rigs and enabled bodies. Lower-detail controls are reported separately.',13);text(35,678,'No collision queries, probe frequency, animation behavior, route permissions or renderer quality were reduced.',12);parts.append('</svg>');(D/'before-after.svg').write_text(''.join(parts))
with gzip.open(D/'frames.csv.gz','wt',newline='') as f:
 w=csv.writer(f);w.writerow(['case','variant','mode','phase','t','interval','RAF_CPU','population_CPU','broad_CPU','physical_CPU','support_CPU','render_CPU','GPU_ms','motor_calls','identity_calls','route_arrays','snapshots','global_candidates','heap_delta'])
 for p in sorted((D/'performance').glob('*.json')):
  a=json.loads(p.read_text());names=a['profileMeta']['names'];N=len(names)
  def value(r,k,col='inclusive'):
   if a['mode']=='coarse' and k not in {'raf','manager','broad','render'}:return None
   return sum(r[col][names.index(k)+i*N] for i in range(3))
  for phase in a['phases']:
   for row in phase['frames']:w.writerow([a['caseId'],a['variant'],a['mode'],phase['name'],row['t'],row['interval'],*[value(row,k) for k in ['raf','manager','broad','physical','support','render']],row.get('gpuMs'),*[value(row,k,'calls') for k in ['motor','peerBodyCalls','routeArrays','peerSnapshots','globalCandidates']],row.get('heapDelta')])
print('Wrote actual-loop comparison figure and per-frame CSV')
