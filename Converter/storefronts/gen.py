# Fill every street-facing storefront gap (>= 7.5 m) in Brickell (1) and Downtown (2) with a real store cloned
# from an existing store template (StorefrontReplication format, allowLayoutVariant so width/depth fit the bay).
import json, math, random, bisect
C='Assets/StreamingAssets/City'
w=json.load(open(C+'/world.json'))
rep=json.load(open(C+'/storefront-replication.json'))['replicas']
crit=json.load(open(C+'/critical-storefronts.json'))['replicas']
g=json.load(open('Converter/storefronts/gaps.json'))
existing=[s for s in w['stores']]+[r['store'] for r in rep]+[r['store'] for r in crit]
templates=[s for s in existing if s.get('zone') in (1,2) and s['category']!='nightclub']
bycat={}
for t in templates: bycat.setdefault(t['category'],[]).append(t)
cats=sorted(bycat)
weights={c:min(len(bycat[c]),12)**.5 for c in cats}
# walls for depth rays
segs=[(z,a,b) for z,a,b,n in g['segs']]
grid={}
def key(x,z): return (int(x//40),int(z//40))
for i,(z,a,b) in enumerate(segs):
    x0,x1=sorted([a[0],b[0]]); z0,z1=sorted([a[1],b[1]])
    for gx in range(int(x0//40),int(x1//40)+1):
        for gz in range(int(z0//40),int(z1//40)+1): grid.setdefault((gx,gz),[]).append(i)
def ray(ox,oz,dx,dz,maxd=30,nest=0):
    best=maxd; seen=set()
    steps=int(maxd/20)+2
    for k in range(steps+1):
        px,pz=ox+dx*k*20,oz+dz*k*20
        for gx in range(int(px//40)-1,int(px//40)+2):
            for gz in range(int(pz//40)-1,int(pz//40)+2):
                for i in grid.get((gx,gz),()):
                    if i in seen: continue
                    seen.add(i); z,a,b=segs[i]
                    ex,ez=b[0]-a[0],b[1]-a[1]
                    den=dx*ez-dz*ex
                    if abs(den)<1e-6: continue
                    t=((a[0]-ox)*ez-(a[1]-oz)*ex)/den; s=((a[0]-ox)*dz-(a[1]-oz)*dx)/den
                    if 0.3<t<best and 0<=s<=1:
                        if nest and t<nest and abs(ex*dz-ez*dx)/math.hypot(ex,ez)>.98: continue   # a nested shell just behind the facade
                        best=t
    return best
# footway/road points for street facing
pts=[]
for p in w['paths']:
    q=p['pts']
    for i in range(0,len(q)-2,2):
        x0,z0,x1,z1=q[i],q[i+1],q[i+2],q[i+3]; L=math.hypot(x1-x0,z1-z0); m=max(1,int(L/4))
        for k in range(m+1): pts.append((x0+(x1-x0)*k/m,z0+(z1-z0)*k/m))
pts=[(x,z,None,14) for x,z in pts]
for r in w['roads']:
    if r.get('highway') in ('service','footway','path','pedestrian','steps','cycleway') or r.get('tunnel'): continue
    q=r['pts']; reach=r.get('width',7)/2+12
    for i in range(0,len(q)-2,2):
        x0,z0,x1,z1=q[i],q[i+1],q[i+2],q[i+3]; L=math.hypot(x1-x0,z1-z0); m=max(1,int(L/4))
        for k in range(m+1): pts.append((x0+(x1-x0)*k/m,z0+(z1-z0)*k/m,r.get('name') or '',reach))
pg={}
for p in pts: pg.setdefault((int(p[0]//25),int(p[1]//25)),[]).append(p)
def street_side(mx,mz,nx,nz):
    # returns +1 if footway lies along +n within 14 m, -1 if along -n, 0 if none
    best=None
    for gx in range(int(mx//25)-2,int(mx//25)+3):
        for gz in range(int(mz//25)-2,int(mz//25)+3):
            for x,z,name,reach in pg.get((gx,gz),()):
                d=math.hypot(x-mx,z-mz)
                if d<reach and (best is None or d<best[0]): best=(d,(x-mx)*nx+(z-mz)*nz)
                if name and d<30 and (street_side.name is None or d<street_side.nd): street_side.name=name; street_side.nd=d
    if best is None or abs(best[1])<0.3: return 0
    return 1 if best[1]>0 else -1
def overlap(a,b):
    rng=a['width']+a['depth']+b['width']+b['depth']
    if abs(a['origin'][0]-b['origin'][0])>rng or abs(a['origin'][1]-b['origin'][1])>rng: return False
    def frame(s):
        fx,fz=s['inward']; l=math.hypot(fx,fz); fx/=l; fz/=l; rx,rz=fz,-fx
        c=(s['origin'][0]+fx*s['depth']/2, s['origin'][1]+fz*s['depth']/2); return (fx,fz),(rx,rz),c
    af,ar,ac=frame(a); bf,br,bc=frame(b)
    dot=lambda p,q:p[0]*q[0]+p[1]*q[1]
    for ax in (af,ar,bf,br):
        r=abs(dot(ar,ax))*a['width']/2+abs(dot(af,ax))*a['depth']/2+abs(dot(br,ax))*b['width']/2+abs(dot(bf,ax))*b['depth']/2
        if abs(dot((ac[0]-bc[0],ac[1]-bc[1]),ax))>=r-.04: return False
    return True
placed=list(existing); sgrid={}
def skey(s): return (int(s['origin'][0]//60),int(s['origin'][1]//60))
for s in placed: sgrid.setdefault(skey(s),[]).append(s)
def clashes(s):
    kx,kz=skey(s)
    for gx in range(kx-1,kx+2):
        for gz in range(kz-1,kz+2):
            for o in sgrid.get((gx,gz),()):
                if overlap(s,o): return True
    return False
PRE=['Bayfront','Coral','Brickell','Flagler','Biscayne','Magic City','Riverwalk','Southside','305','Palm','Tidewater','Skyline','Midnight','Key','Vice','Neon','Biscayne Bay','Little River','Cyan','Sunset','Harbor','Metro','Gold Coast','Calle','Ocean','Brick','Miami','Bayside','Royal','New Miami']
NOUN={'restaurant':['Kitchen','Grill','Bistro','Eatery','Table'],'vr':['VR Lounge','Holo Arcade','Sim Den'],'electronics':['Electronics','Tech Hub','Circuit Shop'],'bar':['Tavern','Bar','Taproom'],'garage':['Garage','Hover Works','Auto'],'bank':['Savings','Credit Union','Bank'],'barber':['Barbershop','Cuts','Fades'],'fastfood':['Burgers','Chicken','Express'],'pawn':['Pawn','Loan & Pawn','Trade'],'boxing':['Boxing Club','Fight Gym'],'jewelry':['Jewelers','Gold & Ice','Diamonds'],'laundry':['Laundromat','Wash & Fold'],'cyberclinic':['Cyber Clinic','Augment Lab'],'clinic':['Clinic','Urgent Care','Medical'],'robotics':['Robotics','Drone Shop'],'boutique':['Boutique','Atelier','Threads'],'sneaker':['Kicks','Sneaker Vault'],'tattoo':['Ink','Tattoo'],'motorcycle':['Moto','Cycles'],'convenience':['Mart','Bodega','Quick Stop'],'bakery':['Bakery','Panaderia'],'florist':['Flowers','Florist'],'pharmacy':['Pharmacy','Rx'],'liquor':['Liquors','Spirits'],'gym':['Fitness','Gym'],'gun':['Arms','Gun Shop'],'cafeteria':['Cafecito','Cafe'],'cigar':['Cigars','Smoke Lounge']}
rnd=random.Random(2099); out=[]; n=0; skipped=dict(alley=0,shallow=0,clash=0)
for gp in sorted(g['gaps'],key=lambda q:-(q['f1']-q['f0'])):
    zone=gp['zone']; ax,az=gp['a']; ux,uz=gp['u']; f0,f1=gp['f0'],gp['f1']
    nx,nz=-uz,ux
    mid=(f0+f1)/2; mx,mz=ax+ux*mid,az+uz*mid
    street_side.name=None; street_side.nd=1e9
    side=street_side(mx,mz,nx,nz)
    if side==0:
        # set back from the street (plazas, podium forecourts): the open side is the outside; it must look onto a street
        fp=ray(mx+nx*.2,mz+nz*.2,nx,nz,60); fm=ray(mx-nx*.2,mz-nz*.2,-nx,-nz,60)
        side=1 if fp>fm else -1; open_d=max(fp,fm)
        if open_d<5: skipped['alley']+=1; continue
        ox,oz=nx*side,nz*side; seen=True   # plazas and courtyards count too: every open frontage gets a real business
        for gx in range(int(mx//25)-3,int(mx//25)+4):
            for gz in range(int(mz//25)-3,int(mz//25)+4):
                for x,z,name,reach in pg.get((gx,gz),()):
                    dx,dz=x-mx,z-mz; f=dx*ox+dz*oz; lat=abs(dx*oz-dz*ox)
                    if 2<f<min(open_d+8,55) and lat<18: seen=True; street_side.name=street_side.name or name
        if not seen: skipped['alley']+=1; continue
    ox,oz=nx*side,nz*side   # outward (toward the street)
    if ray(mx+ox*.2,mz+oz*.2,ox,oz,8)<4.5: skipped['buried']=skipped.get('buried',0)+1; continue   # another wall right in front: an inner wall, not a shopfront
    ix,iz=-ox,-oz
    span=f1-f0; nb=max(1,int(span//13)); bw=span/nb
    if bw<7.5: nb=int(span//7.5); bw=span/nb if nb else 0
    for k in range(nb):
        c=f0+bw*(k+.5); px,pz=ax+ux*c,az+uz*c
        d=min(ray(px+ix*.2+ux*(bw*.35),pz+iz*.2+uz*(bw*.35),ix,iz,30,7),ray(px+ix*.2-ux*(bw*.35),pz+iz*.2-uz*(bw*.35),ix,iz,30,7),ray(px+ix*.2,pz+iz*.2,ix,iz,30,7))
        if d<5.2: skipped['shallow']+=1; continue
        depth=round(min(16,d-.6 if d<10.5 else max(5,d/2-.3)),2); width=round(bw-.3,2)   # back-to-back shops share the building
        cat=rnd.choices(cats,weights=[weights[c] for c in cats])[0]; tpl=rnd.choice(bycat[cat])
        n+=1; sid=f'district-{zone}-{n}'
        # store tangent u is the left-to-right along the frontage seen from the street, inward points into the room
        s=dict(id=sid,name=f"{rnd.choice(PRE)} {rnd.choice(NOUN.get(cat,['Shop']))}",category=cat,buildingId=f'{sid}.b',street=street_side.name or '',
               origin=[round(px,3),round(pz,3)],u=[round(iz,6),round(-ix,6)],inward=[round(ix,6),round(iz,6)],
               width=width,depth=depth,height=round(min(tpl.get('height',3.6),4.0),2),seed=tpl['seed'],layoutVariation=tpl.get('layoutVariation',0),zone=zone)
        if math.hypot(px-3026.1,pz+201.65)<12: continue   # The Sovereign's entrance
        # crowded corners: shallower rooms, then narrower units slid along the bay away from whatever is in the way
        ok=False; base=s['origin'][:]
        for wf,shifts in [(1,[0]),(.62,[-.19,.19]),(.45,[-.27,.27,0])]:
            for sh in shifts:
                for dep in [depth,10,7,5]:
                    if dep>depth or wf*bw<4.6: continue
                    s['width']=round(wf*bw-.3,2); s['depth']=dep; s['origin']=[round(base[0]+ux*sh*bw,3),round(base[1]+uz*sh*bw,3)]
                    if not clashes(s): ok=True; break
                if ok: break
            if ok: break
        if not ok: skipped['clash']+=1; continue
        placed.append(s); sgrid.setdefault(skey(s),[]).append(s)
        out.append(dict(templateId=tpl['id'],allowLayoutVariant=True,store=s))
print('new stores',len(out),'skipped',skipped)
from collections import Counter; print(Counter(o['store']['zone'] for o in out)); print(Counter(o['store']['category'] for o in out).most_common(8))
json.dump(dict(version=1,replicas=out),open(C+'/district-storefronts.json','w'),separators=(',',':'))

