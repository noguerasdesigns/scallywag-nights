import json, os, subprocess
from concurrent.futures import ThreadPoolExecutor
it = {i['name']: i for i in json.load(open('items.json'))}
jobs = []
REDO = set(open('t/redo.txt').read().split())
for s in 'fm':
    os.makedirs('web/ccfull/' + s, exist_ok=True)
    for f in os.listdir('out/' + s):
        if not f.endswith('.glb'): continue
        n = f[:-4]; sl = it.get(n, {}).get('slot', 'acc')
        tex = 2048 if sl in ('top', 'bottom', 'full', 'underTop', 'underBottom', 'underFull', 'hair') else 1024
        jobs.append(('out/%s/%s' % (s, f), 'web/ccfull/%s/%s' % (s, f), tex))
def run(j):
    if os.path.exists(j[1]) and j[0][4:] not in REDO: return 0
    return subprocess.run(['node', 'tools/pack_full.mjs', j[0], j[1], str(j[2]), '999999', '1'], capture_output=True, text=True).returncode
with ThreadPoolExecutor(2) as ex: r = list(ex.map(run, jobs))
print('jobs', len(jobs), 'fails', sum(1 for x in r if x))
