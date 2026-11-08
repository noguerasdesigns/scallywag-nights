"""Read-only Phase 1A checks. Run using Python with shapely, pyproj, numpy and networkx."""
from pathlib import Path
import argparse,hashlib,subprocess,sys,time
R=Path(__file__).resolve().parents[1]
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--baseline-ref',help='Explicit optional Git preservation baseline for the water validator');args=p.parse_args()
def protected():
    paths=[R/'index.html',R/'realmap.html']
    for folder in ['geodata','models','cc']:paths.extend(q for q in (R/folder).rglob('*') if q.is_file())
    return {str(q.relative_to(R)):hashlib.sha256(q.read_bytes()).hexdigest() for q in paths}
before=protected();failures=[]
checks=[['node','tools/'+name+'.cjs'] for name in ['test-geographic-entrypoints','test-geographic-loading','test-brickell-colliders','test-port-collision','test-collision','test-mapped-building-collisions','test-architecture-library','test-geographic-infill','test-map-streets','test-navigation-map','test-city-water','test-store-collision','test-ground-floors']]
checks += [[sys.executable,'tools/'+name] for name in ['test-geodata-polygons.py','geo/test_shoreline_topology.py','geo/validate_block.py','geo/validate_brickell.py','geo/validate_biscayne_water.py','geo/validate_populated_city.py','geo/validate_tower_site.py','geo/validate_scallywag_helipads.py','geo/validate_ground_floors.py','geo/validate_walkin_stores.py']]
if args.baseline_ref:
    next(c for c in checks if c[1].endswith('validate_biscayne_water.py')).extend(['--baseline-ref',args.baseline_ref])
for command in checks:
    started=time.monotonic()
    try:
        result=subprocess.run(command,cwd=R,text=True,capture_output=True,timeout=180)
        print(('PASS' if result.returncode==0 else 'FAIL'),command[1],f'{time.monotonic()-started:.1f}s',flush=True)
        if result.returncode:failures.append(command[1]);print((result.stdout+result.stderr)[-4000:],flush=True)
    except (OSError,subprocess.TimeoutExpired) as e:failures.append(command[1]);print('FAIL',command[1],str(e),flush=True)
after=protected();changed=[q for q in before.keys()|after.keys() if before.get(q)!=after.get(q)]
if changed:failures.append('protected file mutation');print('FAIL: protected files changed',changed)
else:print('PASS: protected HTML, geography, models and creator data byte-identical before/after checks.')
print(f'{len(checks)-len([f for f in failures if f!="protected file mutation"])}/{len(checks)} checks passed; '+('no failures' if not failures else 'failures: '+', '.join(failures)))
sys.exit(bool(failures))
