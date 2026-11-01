import json, os, glob, re, sys
from PIL import Image
D = '/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data'
W = '/home/claude/creator/web/cc'
items = json.load(open('/home/claude/creator/items.json'))
os.makedirs(W + '/thumbs', exist_ok=True); os.makedirs(W + '/skins', exist_ok=True); os.makedirs(W + '/eyes', exist_ok=True)

def ranges_from(mhclo):
    out, on = [], False
    for line in open(mhclo, errors='ignore'):
        t = line.strip()
        if t.startswith('delete_verts'): on = True; continue
        if on:
            if not t or re.match(r'^[a-z_]+', t): on = False; continue
            toks = t.replace('-', ' - ').split(); i = 0
            while i < len(toks):
                a = int(toks[i])
                if i + 2 < len(toks) and toks[i + 1] == '-': out.append([a, int(toks[i + 2])]); i += 3
                else: out.append([a, a]); i += 1
    return out

def zdepth(mhclo):
    for line in open(mhclo, errors='ignore'):
        if line.startswith('z_depth'): return int(line.split()[1])
    return 50

def pretty(n):
    n = re.sub(r'^(elvs|punkduck|mindfront|toigo|culturalibre|joepal|grinsegold|matcreator|wolgade|jaldmic|v0rt3x|kwnet|marco|tiomegamanx|namuhekam|skalldyrssuppe|green_tomato|rehmanpolanski|thegreatengineer|mrgreaterthan|o4saken|callharvey3d|cutoff3d|onlytheghosts|xhado84|bobby_03|spreadcore|reizibarrientos|joachip|slayer227|mindfront|keylth|lummox|aleh|nicoleg|sonntag78|blindsaypatten|nyloseth|darthfurby|flower-angel|ken1138|reizibarrientos|sohh|naim_abbassi|trashhunter|bogdan666|titleknown|saltycowdawg|jartur69|mc|[a-z0-9]+(?=_[a-z]))_', '', n)
    n = n.replace('_', ' ').replace('-', ' ')
    n = re.sub(r'\b(female|male)\b', lambda m: '(' + m.group(1)[0].upper() + ')', n)
    return re.sub(r'\s+', ' ', n).strip().title().replace('(F)', '♀').replace('(M)', '♂')

def thumb(src, dst, size=96):
    try:
        im = Image.open(src).convert('RGB'); im.thumbnail((size, size)); im.save(dst, 'WEBP', quality=70); return True
    except Exception as e:
        return False

cat = {'items': {}, 'skins': {}, 'eyes': {}, 'slots': ['hair', 'brows', 'beard', 'hat', 'top', 'bottom', 'full', 'underTop', 'underBottom', 'underFull', 'legwear', 'shoes', 'acc'],
       'morphs': {'f': [], 'm': []}, 'defaults': {}}
for it in items:
    sx = [s for s in it['sexes'] if os.path.exists('%s/%s/%s.glb' % (W, s, it['name']))]
    if not sx: continue
    d = os.path.dirname(it['mhclo']); tp = glob.glob(d + '/*.thumb') + glob.glob(d + '/*.png')
    th = ''
    if tp and thumb(tp[0], '%s/thumbs/%s.webp' % (W, it['name'])): th = 'thumbs/%s.webp' % it['name']
    cov = {}
    for s_ in sx:
        cf = '/home/claude/creator/out/%s/%s.cov.json' % (s_, it['name'])
        if os.path.exists(cf):
            l = json.load(open(cf)); rr = []
            for v in l:
                if rr and rr[-1][1] == v - 1: rr[-1][1] = v
                else: rr.append([v, v])
            cov[s_] = rr
    cat['items'][it['name']] = {'cov': cov, 'n': pretty(it['name']), 'slot': it['slot'], 'cat': it['cat'], 'sexes': sx, 'del': ranges_from(it['mhclo']),
                                'z': zdepth(it['mhclo']), 'by': it['author'], 'lic': it['license'], 'pack': it['pack'], 'th': th}

SKINS = ['young_caucasian_female', 'young_caucasian_female2', 'young_caucasian_male', 'young_caucasian_male2', 'young_african_female', 'young_african_male',
         'young_asian_female', 'young_asian_male', 'middleage_caucasian_female', 'middleage_caucasian_male', 'middleage_african_female', 'middleage_african_male',
         'middleage_asian_female', 'middleage_asian_male', 'old_caucasian_female', 'old_caucasian_male', 'old_african_female', 'old_african_male', 'old_asian_female',
         'old_asian_male', 'onlytheghosts_young_eurasian_female', 'onlytheghosts_middle_aged_eurasian_female', 'onlytheghosts_old_eurasian_male',
         'cutoff3d_indian_female_enhanced', 'callharvey3d_midtoned_female', 'skalldyrssuppe_creamy_female', 'darthfurby_caucasian_female',
         'mindfront_skin_male_african_middleage', 'mindfront_aksel_skin', 'toigo_light_skin_female_freckles', 'toigo_light_skin_female_ginger',
         'toigo_light_skin_female_bronze', 'toigo_light_skin_female_bronze_with_makeup', 'toigo_light_skin_with_natural_makeup', 'toigo_light_skin_female_with_violet_makeup',
         'toigo_light_skin_male_freckles', 'toigo_light_skin_male_ginger', 'toigo_light_skin_male_bronze', 'toigo_light_skin_male_with_eyeliner',
         'ken1138_caucasian_male_tattooed_skin', 'rehmanpolanski_skin_viking_tattoos', 'nyloseth_zoeyskin', 'naim_abbassi_zombie_skin', 'sohh_female_zombie_skin',
         'spreadcore_green_alien_skin_1', 'spreadcore_gray_alien_bio_armor_skin_1', 'culturalibre_tigra_skin', 'bogdan666_elfskinsohlen', 'reizibarrientos_blue_leopard_skin']

def mhmat_tex(mm, key='diffuseTexture'):
    for line in open(mm, errors='ignore'):
        if line.strip().startswith(key):
            p = line.split(None, 1)[1].strip(); cand = [os.path.join(os.path.dirname(mm), os.path.basename(p)), os.path.join(D, p)]
            for c in cand:
                if os.path.exists(c): return c
    return None

for s in SKINS:
    mm = glob.glob('%s/skins/%s/*.mhmat' % (D, s))
    if not mm: continue
    tx = mhmat_tex(mm[0])
    if not tx: continue
    dst = '%s/skins/%s.jpg' % (W, s)
    if not os.path.exists(dst):
        im = Image.open(tx).convert('RGB'); im = im.resize((1024, 1024), Image.LANCZOS); im.save(dst, 'JPEG', quality=84, optimize=True)
    thumb(dst, '%s/skins/%s_t.webp' % (W, s), 64)
    cat['skins'][s] = {'n': pretty(s), 'tex': 'skins/%s.jpg' % s, 'th': 'skins/%s_t.webp' % s}

for mm in sorted(glob.glob(D + '/eyes/materials/*.mhmat') + glob.glob(D + '/eyes/materials/*/*.mhmat')):
    nm = os.path.basename(mm)[:-6]; tx = mhmat_tex(mm)
    if not tx or nm in cat['eyes']: continue
    dst = '%s/eyes/%s.jpg' % (W, nm)
    Image.open(tx).convert('RGB').resize((256, 256), Image.LANCZOS).save(dst, 'JPEG', quality=85)
    cat['eyes'][nm] = {'n': pretty(nm), 'tex': 'eyes/%s.jpg' % nm}
cat['defaults'] = {'skin': {'f': 'young_caucasian_female', 'm': 'young_caucasian_male'}, 'eyes': 'brown',
                   'outfit': {'f': ['female_casualsuit01', 'shoes01', 'bob02'], 'm': ['male_casualsuit02', 'shoes02', 'short02']},
                   'under': {'f': ['punkduck_sport_bra', 'punkduck_sport_briefs'], 'm': ['punkduck_sport_briefs']}}
json.dump(cat, open(W + '/catalog.json', 'w'), separators=(',', ':'))
print('items', len(cat['items']), 'skins', len(cat['skins']), 'eyes', len(cat['eyes']), 'size', os.path.getsize(W + '/catalog.json'))
