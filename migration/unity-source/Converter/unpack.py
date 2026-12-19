#!/usr/bin/env python3
"""Extract a sync archive into the current directory, overwriting files in place (never deleting)."""
import os, sys, tarfile

with tarfile.open(sys.argv[1]) as t:
    n = 0
    for m in t.getmembers():
        if not m.isfile() or m.name.startswith('/') or '..' in m.name.split('/'):
            continue
        os.makedirs(os.path.dirname(m.name) or '.', exist_ok=True)
        with t.extractfile(m) as src, open(m.name, 'wb') as dst:
            while True:
                b = src.read(1 << 20)
                if not b:
                    break
                dst.write(b)
        n += 1
print('unpacked', n)
