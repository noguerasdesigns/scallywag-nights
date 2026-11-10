import sys,json
from pathlib import Path
sys.dont_write_bytecode=True
R=Path(__file__).resolve().parents[3];sys.path.insert(0,str(R/'tools/navigation'));import prepare_stage3e as p
p.AREAS={'OT':{'area':'Overtown','model':'otboy1','near':[1966.5365,-1973.9445],'bounds':[1800,-2100,2100,-1800]}}
d=p.build();out=R/'docs/validation/ot-boys/site-candidates.json';out.write_text(json.dumps(d,indent=2)+'\n');print([(q['id'],q['proposedSpawnXZ'],q['distanceToExistingSpawn'])for q in d['areas']['OT']['records']])
