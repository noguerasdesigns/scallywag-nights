import json, struct, math, sys, os
C='Assets/StreamingAssets/City'
w=json.load(open(C+'/world.json'))
rep=json.load(open(C+'/storefront-replication.json'))['replicas']
crit=json.load(open(C+'/critical-storefronts.json'))['replicas']
stores=[s for s in w['stores']]+[r['store'] for r in rep]+[r['store'] for r in crit]+[r['store'] for r in json.load(open(C+'/district-storefronts.json'))['replicas']]
def parse(path):
    b=open(path,'rb').read(); o=4; n=struct.unpack_from('<H',b,o)[0]; o+=2; out=[]
    for _ in range(n):
        kind,sub,lines=b[o],b[o+1],b[o+2]; o+=3; nv,ni=struct.unpack_from('<II',b,o); o+=8
        p=struct.unpack_from('<%df'%(nv*3),b,o); o+=nv*12; o+=nv*8*2
        idx=struct.unpack_from('<%dI'%ni,b,o); o+=ni*4
        out.append((kind,sub,lines,p,idx))
    return out
def quads(layer):
    kind,sub,lines,p,idx=layer
    P=lambda i:(p[i*3],p[i*3+1],p[i*3+2])
    for off in range(0,len(idx)-5,6):
        u=[]
        for k in range(6):
            if idx[off+k] not in u: u.append(idx[off+k])
        bot=[i for i in u if P(i)[1]<.2]
        if len(u)!=4 or len(bot)!=2: continue
        a,b=P(bot[0]),P(bot[1])
        # wall normal from triangle
        p0,p1,p2=P(idx[off]),P(idx[off+1]),P(idx[off+2])
        e1=[p1[i]-p0[i] for i in range(3)]; e2=[p2[i]-p0[i] for i in range(3)]
        nx=e1[1]*e2[2]-e1[2]*e2[1]; nz=e1[0]*e2[1]-e1[1]*e2[0]
        yield (a,b,(nx,nz))
segs=[]
for c in w['cells']:
    path=C+'/cells/'+c['key']+'.bin'
    if not os.path.exists(path): continue
    for L in parse(path):
        if L[0]==9 and not L[2] and L[1] in (1,2):
            for a,b,n in quads(L): segs.append((L[1],a,b,n))
print('storefront wall quads in zones 1,2:',len(segs))
tot={1:0,2:0}; cov={1:0,2:0}; gaps=[]
for zone,a,b,n in segs:
    ax,az=b[0]-a[0],b[2]-a[2]; L=math.hypot(ax,az)
    if L<.01: continue
    ux,uz=ax/L,az/L; cuts=[]
    for s in stores:
        mx,mz=s['origin'];dx,dz=mx-a[0],mz-a[2]; along=dx*ux+dz*uz; offd=math.hypot(dx-ux*along,dz-uz*along)
        tx,tz=s['u']; tl=math.hypot(tx,tz) or 1
        if abs((tx*ux+tz*uz)/tl)<.99 or along+s['width']/2<0 or along-s['width']/2>L: continue
        if offd>.6:
            ix,iz=s['inward']; il=math.hypot(ix,iz); behind=((a[0]-mx)*ix+(a[2]-mz)*iz)/il
            if behind<.3 or behind>s['depth']-.05: continue
        cuts.append((max(0,along-s['width']/2),min(L,along+s['width']/2)))
    cuts.sort(); c=0; end=0; free=[]
    for x0,x1 in cuts:
        if x0>end: free.append((end,x0))
        c+=max(0,x1-max(x0,end)); end=max(end,x1)
    if end<L: free.append((end,L))
    tot[zone]+=L; cov[zone]+=c
    for f0,f1 in free:
        if f1-f0>=7: gaps.append(dict(zone=zone,a=[a[0],a[2]],u=[ux,uz],n=n,f0=f0,f1=f1,L=L))
print('length',tot,'covered',cov)
print('gaps >=7m:',len(gaps), 'total', sum(g['f1']-g['f0'] for g in gaps))
json.dump(dict(segs=[(z,[a[0],a[2]],[b[0],b[2]],n) for z,a,b,n in segs],gaps=gaps),open('Converter/storefronts/gaps_after.json','w'))
