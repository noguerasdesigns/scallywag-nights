import sys,json
from pathlib import Path
sys.dont_write_bytecode=True
R=Path(__file__).resolve().parents[3];sys.path.insert(0,str(R/'tools/navigation'));import prepare_stage3e as p
p.AREAS={'DG':{'area':'Downtown','model':'dog1','near':[2628.089,-836.1685],'bounds':[2400,-1050,2800,-650]}}
p.EXCLUDED=set(p.EXCLUDED)|{'w1077290116'}
d=p.build();out=R/'docs/validation/the-dogs/site-candidates.json';out.write_text(json.dumps(d,indent=2)+'\n');print([(q['id'],q['proposedSpawnXZ'],q['distanceToExistingSpawn'])for q in d['areas']['DG']['records']])
