#!/usr/bin/env python3
"""Pack project files changed since the last sync into one archive for the Mac.

Usage: python3 Converter/pack.py [paths...]   (default: Assets ProjectSettings Packages Converter docs)
Writes /mnt/user-data/outputs/snu/sync.tar and Converter/unpack.py next to it; the Mac side runs
`python3 .sync/unpack.py .sync/sync.tar` from the project root, which writes files in place (no deletes).
"""
import os, sys, tarfile, json, hashlib

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
STATE = os.path.join(ROOT, '.sync-state.json')
OUT = '/mnt/user-data/outputs/snu'
paths = sys.argv[1:] or ['Assets', 'ProjectSettings', 'Packages', 'Converter', 'docs', 'README.md', 'MIGRATION.md', '.gitignore', '.gitattributes']
force = os.environ.get('FORCE') == '1'
state = {} if force or not os.path.exists(STATE) else json.load(open(STATE))
os.makedirs(OUT, exist_ok=True)
changed = []
for p in paths:
    full = os.path.join(ROOT, p)
    if not os.path.exists(full):
        continue
    walk = [(full, [], [os.path.basename(full)])] if os.path.isfile(full) else os.walk(full)
    for d, _, files in walk:
        for f in files:
            fp = os.path.join(d if os.path.isdir(full) else os.path.dirname(full), f)
            rel = os.path.relpath(fp, ROOT)
            st = os.stat(fp)
            key = f'{st.st_size}:{int(st.st_mtime)}'
            if state.get(rel) != key:
                changed.append(rel)
                state[rel] = key
tar = os.path.join(OUT, 'sync.tar')
with tarfile.open(tar, 'w') as t:
    for rel in changed:
        t.add(os.path.join(ROOT, rel), arcname=rel)
json.dump(state, open(STATE, 'w'))
for f in os.listdir(OUT):
    if f.startswith('part-'):
        os.remove(os.path.join(OUT, f))
data = open(tar, 'rb').read()
for k in range(0, max(1, (len(data) + (9 << 20) - 1) // (9 << 20))):
    open(os.path.join(OUT, 'part-%02d' % k), 'wb').write(data[k * (9 << 20):(k + 1) * (9 << 20)])
os.remove(tar)
open(os.path.join(OUT, 'count'), 'w').write(str(len([f for f in os.listdir(OUT) if f.startswith('part-')])))
open(os.path.join(OUT, 'unpack.py'), 'w').write(open(os.path.join(ROOT, 'Converter', 'unpack.py')).read())
print(len(changed), 'files', len(data) // 1024, 'KB', 'parts', sorted(f for f in os.listdir(OUT) if f.startswith('part-')))
for rel in changed[:40]:
    print(' ', rel)
