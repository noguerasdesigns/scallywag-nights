import json, os, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
it = {i['name']: i for i in json.load(open('items.json'))}
jobs = []
for s in 'fm':
    os.makedirs('web/cc/' + s, exist_ok=True)
    for f in os.listdir('out/' + s):
        n = f[:-4]; src = 'out/%s/%s' % (s, f); dst = 'web/cc/%s/%s' % (s, f)
        if os.path.exists(dst) and os.path.getmtime(dst) > os.path.getmtime(src): continue
        sl = it.get(n, {}).get('slot', 'acc')
        tex = 512 if sl in ('top', 'bottom', 'full', 'hair', 'underTop', 'underBottom', 'underFull') else 256
        maxv = 5000 if sl in ('full',) else 4000 if sl in ('top', 'bottom', 'hair') else 2500
        jobs.append((src, dst, tex, maxv, '0'))
def run(j):
    r = subprocess.run(['node', 'tools/pack.mjs', j[0], j[1], str(j[2]), str(j[3]), j[4]], capture_output=True, text=True)
    return j[1], r.returncode, r.stdout.strip().splitlines()[-1:] , r.stderr[-200:]
with ThreadPoolExecutor(int(sys.argv[1]) if len(sys.argv) > 1 else 1) as ex:
    for d, rc, out, err in ex.map(run, jobs):
        if rc: print('ERR', d, err)
print('packed', len(jobs))
