import sys,json
from pathlib import Path
sys.dont_write_bytecode=True
R=Path(__file__).resolve().parents[3];sys.path.insert(0,str(R/'tools/navigation'));import prepare_stage3e as p
p.AREAS={'OK':{'area':'Little Havana','model':'ochoking1','near':[836.4595,-14.8495],'bounds':[650,-180,1050,150]}}
d=p.build();out=R/'docs/validation/ocho-kings/site-candidates.json';out.write_text(json.dumps(d,indent=2)+'\n');print([(q['id'],q['proposedSpawnXZ'],q['distanceToExistingSpawn'])for q in d['areas']['OK']['records']])
