import json,glob,os,collections
D='/root/.config/blender/4.2/extensions/.user/user_default/mpfb/data'
items={}
for p in glob.glob(D+'/packs/*.json'):
    pk=os.path.basename(p)[:-5]
    for k,v in json.load(open(p)).items():
        v=dict(v); v['pack']=pk; items[k]=v
out=[]
for k,v in items.items():
    t=v.get('type','')
    d=os.path.join(D,{'clothes':'clothes','hair':'hair','skin':'skins','eyebrows':'eyebrows','eyelashes':'eyelashes','proxy':'proxymeshes','eyes':'eyes'}.get(t,t),k)
    nv=0
    for o in glob.glob(d+'/*.obj'):
        nv+=sum(1 for l in open(o,errors='ignore') if l.startswith('v '))
    v['dir_ok']=os.path.isdir(d); v['nv']=nv; v['name']=k; out.append(v)
json.dump(out,open('/home/claude/creator/inventory.json','w'),indent=0)
c=collections.Counter((v.get('type'),v.get('category')) for v in out)
for (t,cat),n in sorted(c.items(),key=lambda x:str(x)): print(t,'|',cat,n)
print(len(out), 'missing dirs', sum(not v['dir_ok'] for v in out))
