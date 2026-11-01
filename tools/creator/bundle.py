"""Pack the library into few files (the artifact holds at most ~500 files): garment bundles, thumbnail atlases, a trimmed skin/eye set.
   web/cc (dev, one file per asset) -> web/dist/cc (publishable)."""
import json, os, shutil
from PIL import Image
W = '/home/claude/creator/web/cc'; O = '/home/claude/creator/web/dist/cc'
shutil.rmtree(O, ignore_errors=True); os.makedirs(O + '/b'); os.makedirs(O + '/t'); os.makedirs(O + '/skins'); os.makedirs(O + '/eyes')
cat = json.load(open(W + '/catalog.json'))
CHUNK = 1_500_000
import base64
# ---- garment bundles: one stream per sex+slot, split into ~3.5 MB files ----
nb = 0; total = 0
for sex in 'fm':
    for slot in cat['slots']:
        ids = sorted(i for i, v in cat['items'].items() if v['slot'] == slot and sex in v['sexes'] and os.path.exists('%s/%s/%s.glb' % (W, sex, i)))
        part, buf = 0, bytearray()
        def flush():
            global nb, total
            if buf:
                open('%s/b/%s_%s_%d.txt' % (O, sex, slot, part), 'wb').write(base64.b64encode(bytes(buf))); nb += 1; total += len(buf)
        for i in ids:
            d = open('%s/%s/%s.glb' % (W, sex, i), 'rb').read()
            if buf and len(buf) + len(d) > CHUNK:
                flush(); part += 1; buf = bytearray()
            while len(buf) % 8: buf.append(0)
            cat['items'][i].setdefault('loc', {})[sex] = ['b/%s_%s_%d.txt' % (sex, slot, part), len(buf), len(d)]
            buf += d
        flush()
for i, v in list(cat['items'].items()):
    v['sexes'] = [s for s in v['sexes'] if s in v.get('loc', {})]
    if not v['sexes']: del cat['items'][i]
# ---- thumbnail atlases (96 px cells, 16 x 16 per sheet) ----
cells = [(i, '%s/%s' % (W, v['th'])) for i, v in cat['items'].items() if v.get('th') and os.path.exists('%s/%s' % (W, v['th']))]
skin_keep = [k for k in cat['skins']][:40]
cells += [('skin:' + k, '%s/%s' % (W, cat['skins'][k]['th'])) for k in skin_keep]
C, N = 96, 16
for sh in range(0, len(cells), N * N):
    im = Image.new('RGB', (C * N, C * N), (27, 30, 43)); grp = cells[sh:sh + N * N]
    for j, (key, path) in enumerate(grp):
        try:
            t = Image.open(path).convert('RGB'); t.thumbnail((C, C)); x, y = (j % N) * C, (j // N) * C
            im.paste(t, (x + (C - t.width) // 2, y + (C - t.height) // 2))
        except Exception: continue
        ref = ['t/a%d.webp' % (sh // (N * N)), j % N, j // N]
        if key.startswith('skin:'): cat['skins'][key[5:]]['th'] = ref
        else: cat['items'][key]['th'] = ref
    rows = (len(grp) + N - 1) // N; im = im.crop((0, 0, C * N, C * rows))
    for key, _ in grp:
        tgt = cat['skins'][key[5:]] if key.startswith('skin:') else cat['items'][key]
        if isinstance(tgt.get('th'), list) and tgt['th'][0] == 't/a%d.webp' % (sh // (N * N)): tgt['th'] = tgt['th'][:3] + [rows]
    im.save('%s/t/a%d.webp' % (O, sh // (N * N)), 'WEBP', quality=72)
cat['atlas'] = {'cell': C, 'cols': N}; cat['baseExt'] = '.glb.txt'
for i, v in cat['items'].items():
    if isinstance(v.get('th'), str): v['th'] = ''
# ---- skins and eyes: keep a realistic set ----
for k in list(cat['skins']):
    if k not in skin_keep: del cat['skins'][k]; continue
    shutil.copy('%s/%s' % (W, cat['skins'][k]['tex']), '%s/%s' % (O, cat['skins'][k]['tex']))
EYES = [e for e in cat['eyes'] if any(w in e.lower() for w in ('brown', 'blue', 'green', 'hazel', 'grey', 'gray', 'amber', 'light', 'deep', 'ice', 'purple', 'red'))][:24]
if cat['defaults']['eyes'] not in EYES: EYES.append(cat['defaults']['eyes'])
for k in list(cat['eyes']):
    if k not in EYES: del cat['eyes'][k]; continue
    Image.open('%s/%s' % (W, cat['eyes'][k]['tex'])).resize((128, 128)).save('%s/%s' % (O, cat['eyes'][k]['tex']), 'JPEG', quality=86)
for f in ('base_f.glb', 'base_m.glb'): open('%s/%s.txt' % (O, f), 'wb').write(base64.b64encode(open('%s/%s' % (W, f), 'rb').read()))
shutil.copy(W + '/presets.json', O + '/presets.json')
json.dump(cat, open(O + '/catalog.json', 'w'), separators=(',', ':'))
files = sum(len(fs) for _, _, fs in os.walk(O)); size = sum(os.path.getsize(os.path.join(d, f)) for d, _, fs in os.walk(O) for f in fs)
print('bundles', nb, 'bundle MB', round(total / 1e6, 1), 'files', files, 'total MB', round(size / 1e6, 1), 'items', len(cat['items']), 'skins', len(cat['skins']), 'eyes', len(cat['eyes']))
