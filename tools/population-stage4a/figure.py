"""Native vector documentation figure from the actual repeated gameplay measurements."""
from pathlib import Path
import json,statistics,html
D=Path(__file__).resolve().parents[2]/'docs/validation/phase-4b-stage4a';rows=json.loads((D/'analysis.json').read_text())
parts=['<svg xmlns="http://www.w3.org/2000/svg" width="1100" height="700" viewBox="0 0 1100 700"><rect width="1100" height="700" fill="white"/><style>text{font-family:Arial,sans-serif;fill:#203040;font-size:13px}</style>']
def text(x,y,s,size=13):parts.append(f'<text x="{x}" y="{y}" style="font-size:{size}px">{html.escape(s)}</text>')
def rect(x,y,w,h,c):parts.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{c}"/>')
text(35,33,'Controlled B3 addition: normal geographic gameplay',23);text(35,58,'Three fresh-document pairs per condition · actual actor counts shown below · unchanged visual quality',14)
for i,(label,c)in enumerate([('Protected runtime 3e7c7c4','#657584'),('Stage 4A third-slot runtime','#16837a')]):rect(70+i*360,79,18,12,c);text(97+i*360,90,label)
conditions=[('zero','Zero',0,0),('b1','B1',1,1),('b3','B3',0,1),('pair','B1 + B3',1,2),('d2','D2 (Downtown)',1,1)]
for panel,(title,limit,base,height,selector)in enumerate([('Population callback CPU (ms/frame): median of per-run means',3,320,185,lambda r:r['CPU']['manager']['mean']),('RAF intervals above 25 ms (%): median of per-run percentages',50,600,175,lambda r:100*r['slowIntervals']/r['frames'])]):
 text(70,125 if panel==0 else 410,title,16)
 for j in range(6):
  value=limit*j/5;y=base-height*j/5;parts.append(f'<line x1="65" y1="{y}" x2="1060" y2="{y}" stroke="#e1e6e9"/>');text(27,y+4,f'{value:g}')
 for i,(cond,label,before,after)in enumerate(conditions):
  x=160+i*195
  for offset,(variant,color)in zip([-44,6],[('before','#657584'),('after','#16837a')]):
   values=[selector(r)for r in rows if r['condition']==cond and r['variant']==variant];med=statistics.median(values);h=height*med/limit;rect(x+offset,base-h,40,h,color);text(x+offset,base-height*max(values)/limit-12,f'{med:.2f}' if panel==0 else f'{med:.1f}')
   for j,value in enumerate(values):parts.append(f'<circle cx="{x+offset+9+j*10}" cy="{base-height*value/limit}" r="2.4" fill="#172b39"/>')
  text(x-55,base+23,label);text(x-55,base+41,f'{before} → {after} active')
text(35,664,'Dots retain all three repetitions. B3 and pair conditions add an actor; they are not same-count optimizations.',13);text(35,686,'Fixed view, source, quality and core chunks matched. Hidden cache residency and broader performance budgets remain held.',12);parts.append('</svg>');(D/'performance.svg').write_text(''.join(parts));print('Wrote actual-count CPU and missed-refresh figure')
