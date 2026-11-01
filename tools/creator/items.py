import json,os,glob,collections,re
D='/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data'
inv=json.load(open('inventory.json'))
EXCL_CAT={'Weapon/Tool/Carried','Nails','Eyelashes'}
EXCL={'punkduck_transparent_bra','punkduck_teddy_erotic_lingerie','punkduck_french_lingerie_bra','punkduck_french_lingerie_mini_briefs',
 'punkduck_french_lingerie_stockings','punkduck_french_lingerie_suspender_belt','punkduck_french_lingerie_thong','punkduck_string_2','punkduck_string_4',
 'punkduck_string_5','punkduck_strappy_lace_thong','punkduck_babydoll','elvs_lace_panty','elvs_all_tied_up_bikini','elvs_bow_bottom_panty','elvs_bow_front_bra',
 'slayer227_spider-gwen','green_tomato_rei_ayanami','green_tomato_yoko_tsuno','culturalibre_el_chapulin_colorado','elvs_childrens_costume_wings1','learning_slave_collar_chain','culturalibre_doc_ock_glasses'}
seen=set(); items=[]
def find(name):
    for sub,at in (('clothes','Clothes'),('hair','Hair'),('eyebrows','Eyebrows')):
        m=glob.glob(f"{D}/{sub}/{name}/*.mhclo")
        if m: return m[0],at
    return None,None
extra=[{'name':os.path.basename(p),'type':'hair','category':'Hair','nv':0,'pack':'makehuman_system_assets','license':'CC0','author':'MakeHuman'} for p in glob.glob(D+'/hair/*')]
extra+=[{'name':os.path.basename(p),'type':'eyebrows','category':'Eyebrows','nv':0,'pack':'makehuman_system_assets','license':'CC0','author':'MakeHuman'} for p in glob.glob(D+'/eyebrows/*')]
for v in inv+extra:
    if v['name'] in seen: continue
    t=v.get('type'); cat=v.get('category') or ''
    if t not in ('clothes','hair','eyebrows'): continue
    if cat in EXCL_CAT or v['name'] in EXCL: continue
    m,at=find(v['name'])
    if not m: continue
    nv=v['nv'] or sum(1 for o in glob.glob(os.path.dirname(m)+'/*.obj') for l in open(o,errors='ignore') if l.startswith('v '))
    if nv>40000: continue
    seen.add(v['name']); n=v['name'].lower()
    if not cat:
        cat = 'Hat/Helmet' if 'fedora' in n else ('Shoes/Boots/Socks' if n.startswith('shoes') else cat)
    if at=='Hair' or cat=='Hair': slot='hair'
    elif at=='Eyebrows' or cat=='Eyebrows': slot='brows'
    elif cat=='Facialhair': slot='beard'
    elif cat=='Shoes/Boots/Socks': slot='legwear' if any(k in n for k in ('sock','stocking')) else 'shoes'
    elif cat=='Hat/Helmet': slot='hat'
    elif cat in('Jewelry','Accessory','Bodyparts','Gloves'): slot='acc'
    elif cat in('Pants','Skirt'): slot='bottom'
    elif cat=='Shirt/T-shirt/Sweater': slot='top'
    elif cat=='Underwear':
        slot='legwear' if any(k in n for k in('stocking','pantyhose','armsleeve')) else ('underFull' if any(k in n for k in('bodysuit','shapewear','body_suit')) else ('underTop' if re.search(r'(^|_)bra(_|$)|top|camisole',n) else 'underBottom'))
    elif any(k in n for k in ('bikini','swim','trunks')):
        slot='underBottom' if any(k in n for k in('slip','bottom','trunks')) else ('underTop' if re.search(r'(^|_)bra(_|$)|top',n) else 'underFull')
    elif any(k in n for k in ('wing','tail','horn')): slot='acc'
    else: slot='full'
    if 'dress' in n and slot=='acc': slot='full'
    female = 'female' in n or 'heroine' in n or cat in ('Skirt','Gown/Robe') or slot=='underTop' or any(k in n for k in ('dress','bikini','bra','panty','gown','skirt','swimsuit','camisole','heels','pantyhose','stocking','wolgade'))
    male = ('male' in n and 'female' not in n) or 'hero_suit' in n or 'trunks' in n or slot=='beard'
    sexes = ['f'] if female and not male else (['m'] if male and not female else ['f','m'])
    items.append(dict(name=v['name'],mhclo=m,slot=slot,cat=cat,sexes=sexes,atype=at,nv=nv,author=v.get('author',''),license=v.get('license',''),pack=v['pack'],desc=(v.get('description') or '')[:140]))
json.dump(items,open('items.json','w'),indent=0)
print(len(items), collections.Counter(i['slot'] for i in items))
print('f',sum('f' in i['sexes'] for i in items),'m',sum('m' in i['sexes'] for i in items),'verts f',sum(i['nv'] for i in items if 'f' in i['sexes']),'m',sum(i['nv'] for i in items if 'm' in i['sexes']))
print('big', sorted([(i['nv'],i['name']) for i in items])[-15:])
