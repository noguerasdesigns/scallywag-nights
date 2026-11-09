"""Compare immutable inventory baseline to protected runtime; never refresh provenance or migrations."""
import sys
sys.dont_write_bytecode=True
import json,hashlib,subprocess,tempfile,re
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
def show(ref,p):return subprocess.check_output(['git','show',ref+':'+p],cwd=ROOT)
def digest(b):return hashlib.sha256(b).hexdigest()
def function(s,name):
 # Relevant functions end at a column-zero closing brace or are single-line definitions.
 start=s.index('function '+name+'(');line=s[start:s.index('\n',start)]
 if line.endswith('}'):return line
 return s[start:s.index('\n}',start)+2]
def audit():
 inventory=json.loads((ROOT/'geodata/preparation/legacy-locations.json').read_text());baseline=inventory['baseline'];current='fe46cba';rows=[]
 for p,h in inventory['sourceHashes'].items():
  a,b=show(baseline,p),show(current,p);assert digest(a)==h
  assert (ROOT/p).read_bytes()==b,'protected runtime drift'
  rows.append(dict(path=p,inventoryBaseline=baseline,inventorySHA256=h,protectedRuntime=current,protectedSHA256=digest(b),byteIdentical=a==b))
 extracted=[]
 for ref in [baseline,current]:
  with tempfile.TemporaryDirectory(prefix='scallywag-inventory-inspection-') as tmp:
   Path(tmp,'index.html').write_bytes(show(ref,'index.html'))
   extracted.append(json.loads(subprocess.check_output(['node',str(ROOT/'tools/navigation/inventory_legacy.cjs')],cwd=tmp)))
 old=show(baseline,'tools/brickell-world.js').decode();new=show(current,'tools/brickell-world.js').decode()
 funcs={name:dict(byteIdentical=function(old,name)==function(new,name),baselineSHA256=digest(function(old,name).encode()),protectedSHA256=digest(function(new,name).encode())) for name in ['geoTransform','migrateBrickellTower','migrateGeographicAnchors']}
 commits=subprocess.check_output(['git','log','--format=%h %s',baseline+'..'+current,'--','index.html','tools/brickell-world.js'],cwd=ROOT,text=True).splitlines()
 return dict(status='semantic-inspection-only',inventoryModified=False,migrationsApplied=False,sourceComparisons=rows,extractedDataIdentical=extracted[0]==extracted[1],extractedFamilies={k:extracted[0][k]==extracted[1][k] for k in extracted[0]},migrationFunctions=funcs,interveningSourceCommits=commits,interpretation='Whole-file hashes changed through surface-cache lifecycle, four passive facades and four sign depths. Extracted inventory literals and named coordinate-migration functions remain identical. This does not certify dynamic saves or approve destinations.')
if __name__=='__main__':
 d=audit();assert d['extractedDataIdentical'] and all(v['byteIdentical'] for v in d['migrationFunctions'].values());print(json.dumps(d,indent=2))
