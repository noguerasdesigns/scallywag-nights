"""Turn the existing cast (roster.json + looks.json) into Character Creator recipes (web/cc/presets.json)."""
import json
R = json.load(open('/home/claude/chars/roster.json')); L = json.load(open('/home/claude/chars/looks.json'))
cat = json.load(open('/home/claude/creator/web/cc/catalog.json')); IT = cat['items']
cl = lambda v: max(0.0, min(1.2, v))
def hexc(c, lift=1.0):
    c = [max(0, min(1, x * lift)) for x in c]; return '#%02x%02x%02x' % tuple(int(x * 255) for x in c)
def has(i, sex): return i in IT and sex in IT[i]['sexes']
def first(sex, *ids):
    for i in ids:
        if has(i, sex): return i
    return None
WEAR = {
    'pants':  {'m': ['punkduck_male_classic_jeans', 'elvs_jeans_straight_leg', 'elvs_male_trouser'], 'f': ['punkduck_female_tight_jeans', 'elvs_jeans_straight_leg']},
    'pantsR': {'m': ['cortu_cargo_pants', 'elvs_male_trouser'], 'f': ['cortu_cargo_pants', 'mindfront_female_trousers_1']},
    'top':    {'m': ['elvs_crude_t-shirt_male', 'elvs_male_logo_tshirt1'], 'f': ['toigo_basic_tucked_t-shirt', 'joepal_crude_t-shirt_female']},
    'tank':   {'m': ['elvs_male_tankshirt1', 'elvs_male_muscle_shirt1'], 'f': ['mindfront_tank_top_01', 'punkduck_spaghetti_strap_tank_top']},
    'shirt':  {'m': ['elvs_male_shirt_untucked_bd1', 'namuhekam_male_polo_shirt'], 'f': ['punkduck_lace_up_blouse', 'ews_striped_shirt']},
    'hoodie': {'m': ['elvs_hooded_sweat_jacket1'], 'f': ['elvs_hooded_sweat_jacket1']},
    'jacket': {'m': ['elvs_hooded_sweat_jacket1'], 'f': ['mindfront_cardigan_long_open_front']},
    'coat':   {'m': ['toigo_male_suit_tie_and_jacket', 'toigo_suit_with_dinner_jacket'], 'f': ['punkduck_winter_coat', 'toigo_female_suit']},
    'dress':  {'f': ['toigo_halter_dress_knee_length', 'toigo_shift_dress', 'mindfront_f_dress_01'], 'm': []},
    'headphones': {'m': ['punkduck_wireless_headset'], 'f': ['punkduck_wireless_headset']},
}
SHAPES = {'heavy': {'heavy': 0.35, 'belly': 0.5}, 'curvy': {'hips': 0.7, 'bust': 0.25}, 'stocky': {'belly': 0.3, 'shoulders': 0.35, 'heavy': 0.15},
          'muscular': {'muscular': 0.35, 'shoulders': 0.5}, 'slim': {'thin': 0.45}, 'old': {'older': 0.6}}
out = {}
for cid, V in R.items():
    LK = L.get(cid, {}); V = dict(V); V.update(LK.get('override', {}))
    ph = V.get('ph', {}); sex = 'f' if ph.get('gender', 0.5) < 0.5 else 'm'
    b = {'heavy': cl((ph.get('weight', .5) - .5) * 2), 'thin': cl((.5 - ph.get('weight', .5)) * 2), 'muscular': cl((ph.get('muscle', .5) - .5) * 2),
         'soft': cl((.5 - ph.get('muscle', .5)) * 1.5), 'older': cl((ph.get('age', .5) - .5) * 2.5)}
    if sex == 'f': b['bust'] = cl((ph.get('cupsize', .5) - .5) * 2.2); b['bustSmall'] = cl((.5 - ph.get('cupsize', .5)) * 2)
    for s in LK.get('shape', []):
        for k, v in SHAPES.get(s, {}).items():
            if sex == 'm' and k == 'bust': continue
            b[k] = cl(b.get(k, 0) + v)
    b = {k: round(v, 3) for k, v in b.items() if v > 0.01}
    items = []
    def add(i, col=None):
        if i and i in IT and sex in IT[i]['sexes'] and not any(x['id'] == i for x in items):
            items.append({'id': i, 'color': hexc(col, 1.25) if col else None, 'dye': bool(col)})
    wear = LK.get('wear') if LK.get('nosuit') or LK.get('wear') else None
    topc = (V.get('top') or {}).get('col'); legc = (V.get('legs') or {}).get('col')
    if wear:
        for w in wear:
            k = w['k']
            if k == 'bikini':
                add(first(sex, 'punkduck_bikini02_bra', 'punkduck_frill_bikini_top'), w.get('col')); add(first(sex, 'punkduck_bikini02_slip', 'punkduck_frill_bikini_bottom'), w.get('col')); continue
            if k == 'pants' and w.get('fit') == 'relaxed': k = 'pantsR'
            if k in WEAR: add(first(sex, *WEAR[k].get(sex, [])), w.get('col'))
    elif V.get('suit'):
        s = V['suit']
        if 'elegant' in s: add(first(sex, *(['toigo_male_suit_tie_and_jacket', 'male_elegantsuit01'] if sex == 'm' else ['toigo_female_suit', 'female_elegantsuit01'])), topc)
        elif 'worksuit' in s: add(first(sex, 'elvs_male_coveralls_1', 'male_worksuit01'), topc)
        else:
            add(first(sex, *WEAR['top'][sex]), topc)
            add(first(sex, *WEAR['pants'][sex]), legc)
    if not any(IT[x['id']]['slot'] in ('top', 'full', 'underTop', 'underFull') for x in items) and sex == 'f':
        add(first(sex, *WEAR['top'][sex]), topc)
    if not any(IT[x['id']]['slot'] in ('bottom', 'full', 'underBottom', 'underFull') for x in items):
        add(first(sex, *WEAR['pants'][sex]), legc)
    add(V.get('shoes') if has(V.get('shoes'), sex) else first(sex, 'shoes01', 'shoes02'))
    if V.get('hair'): add(V['hair'])
    if V.get('hat'): add(V['hat'], V.get('hatCol'))
    if V.get('beard'): add(first(sex, 'wdg_scruffy_beard', 'elvs_scruffy_beard1') if V['beard'].get('len', 0.01) < 0.02 else first(sex, 'grinsegold_full_beard', 'rehmanpolanski_beard_viking'))
    sm = V.get('skinMul')
    tone = hexc([1 - (1 - x) * 0.6 for x in sm]) if sm else '#ffffff'
    skin = V.get('skin') if V.get('skin') in cat['skins'] else cat['defaults']['skin'][sex]
    out[cid] = {'id': cid, 'name': V.get('name', cid), 'group': V.get('group', ''), 'sex': sex, 'height': round(0.94 + 0.12 * ph.get('height', 0.5), 3), 'body': b,
                'skin': {'tex': skin, 'tone': tone}, 'eyes': cat['defaults']['eyes'], 'hairColor': hexc(V.get('hairCol', [0.08, 0.06, 0.05]), 1.0), 'items': items}
json.dump(out, open('/home/claude/creator/web/cc/presets.json', 'w'), separators=(',', ':'))
print(len(out), json.dumps(out.get('bully'))[:400]); print(json.dumps(out.get('ofmodel'))[:500])
