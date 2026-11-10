import sys,json
from pathlib import Path
sys.dont_write_bytecode=True
R=Path(__file__).resolve().parents[3];sys.path.insert(0,str(R/'tools/navigation'));import prepare_stage3e as p
p.AREAS={'DR':{'area':'Northern map edge','model':'dragon1','near':[3125.267,-2656.6575],'bounds':[2850,-2680,3350,-2450]}}
p.EXCLUDED=set(p.EXCLUDED)|{'w1077290116'}
d=p.build();out=R/'docs/validation/the-dragons/site-candidates.json';out.write_text(json.dumps(d,indent=2)+'\n');print([(q['id'],q['proposedSpawnXZ'],q['distanceToExistingSpawn'])for q in d['areas']['DR']['records']])
