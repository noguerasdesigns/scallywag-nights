"""Fit architectural bases and street-facing lobbies without changing any city footprint."""
from pathlib import Path
import json, math, hashlib
from collections import Counter
from shapely.geometry import Polygon, Point, LineString
from shapely.strtree import STRtree

R=Path(__file__).resolve().parents[2]; G=R/'geodata'
runtime=json.loads((G/'brickell/runtime.json').read_text())
raw=json.loads((G/'cache/miami_osm_overpass.json').read_text())
tags={('w' if e['type']=='way' else 'r')+str(e['id']):e.get('tags',{}) for e in raw['elements']}
roads=[LineString(r['pts']) for r in runtime['roads'] if r.get('layer',0)==0 and r.get('highway') not in ['motorway','motorway_link','trunk','trunk_link','construction']]
tree=STRtree(roads)
existing={s['buildingId']:s for f in ['pilot','rollout','businesses'] for s in json.loads((G/f'walkin-stores/{f}.json').read_text())['stores']}

def category(t,q):
    b=t.get('building',''); use=t.get('building:use','')
    if b in ['industrial','warehouse','manufacture','service','garages'] or t.get('industrial'):return 'industrial','osm'
    if t.get('tourism') in ['hotel','motel'] or b=='hotel':return 'hotel','osm'
    if b in ['office','commercial'] or t.get('office'):return 'office','osm'
    if t.get('shop') or b in ['retail','supermarket','kiosk'] or t.get('amenity') in ['restaurant','cafe','bar','bank']:return 'commercial','osm'
    if b in ['apartments','residential','house','detached','terrace'] or use=='residential':return ('residential' if q['height']>24 else 'apartment'),'osm'
    if q['center'][0]>4300 and q['height']<25:return 'industrial','inferred-port-warehouse-style'
    return (['apartment','residential','office','residential'][q['style']] if q['height']>24 else 'apartment'),'inferred-existing-style'

def fit(q,H):
    poly=Polygon(q['footprint']['coordinates'][0],q['footprint']['coordinates'][1:]); ring=q['footprint']['coordinates'][0];best=None
    for a,b in zip(ring,ring[1:]):
        length=math.dist(a,b)
        if length<6:continue
        ux,uz=(b[0]-a[0])/length,(b[1]-a[1])/length;mx,mz=(a[0]+b[0])/2,(a[1]+b[1])/2;nx,nz=-uz,ux
        if not poly.contains(Point(mx+nx*.2,mz+nz*.2)):nx,nz=-nx,-nz
        p=Point(mx-nx*1.5,mz-nz*1.5);distance=p.distance(roads[int(tree.nearest(p))])
        if distance>32:continue
        for width in [min(15,length-.8),8,5.2]:
            if width<5.2 or width>length-.7:continue
            for depth in [10,8,6]:
                corners=[(mx+ux*x+nx*z,mz+uz*x+nz*z) for x,z in [(-width/2,.02),(width/2,.02),(width/2,depth),(-width/2,depth)]]
                if poly.buffer(.001).covers(Polygon(corners)):
                    score=distance-.015*width*depth
                    if best is None or score<best[0]:best=(score,dict(origin=[mx,mz],u=[ux,uz],inward=[nx,nz],width=width,depth=depth,frontEdge=[a,b]))
    return best[1] if best else None

entries=[];review=[]
for file in sorted((G/'density').glob('*.json')):
    for q in json.loads(file.read_text()).get('buildings',[]):
        seed=int(hashlib.sha256(q['id'].encode()).hexdigest()[:8],16);kind,authority=category(tags.get(q['osmId'],{}),q)
        lo,hi={'residential':(3.66,4.88),'office':(4.57,6.7),'hotel':(4.88,7.62),'commercial':(3.66,5.48),'apartment':(2.74,3.66),'industrial':(4.2,5.8)}[kind]
        height=round(min(q['height']-.5,lo+(hi-lo)*(seed%5)/4),3)
        e=dict(id=q['id'],category=kind,height=height,seed=seed,variant=seed%3,categorySource=authority,cell=file.name)
        if q['id'] in existing:e['existingStore']=existing[q['id']]['id'];e['height']=max(4,existing[q['id']]['height']+.2)
        else:
            room=fit(q,height)
            if room:
                room.update(id='lobby-'+q['id'].replace(':','-'),buildingId=q['id'],category=kind,name={'residential':'RESIDENCES','office':'OFFICE LOBBY','hotel':'HOTEL RECEPTION','commercial':'COMMERCIAL LOBBY','apartment':'RESIDENT ENTRY','industrial':'SERVICE LOBBY'}[kind],height=height-.12,facadeHeight=height+.07,seed=seed,architecturalLobby=True,doorType='security' if kind=='industrial' else 'double-slide')
                e['lobby']=room
            else:review.append(dict(id=q['id'],reason='No contained street-facing room fits; architectural base retained, no fabricated entrance.'))
        entries.append(e)
pilot=[]
for kind in ['residential','office','hotel','commercial','apartment','industrial']:
    candidates=[e for e in entries if e['category']==kind and e.get('lobby') and -650<e['lobby']['origin'][1]<1100 and 1700<e['lobby']['origin'][0]<3500]
    pilot.extend(e['id'] for e in candidates[:2])
pilot=pilot[:10]
out=dict(version=1,source='Existing OSM tags, footprints and street graph; no footprint or placement changes',entries=entries,pilot=pilot,review=review,counts=dict(Counter(e['category'] for e in entries)))
(G/'ground-floors').mkdir(exist_ok=True)
(G/'ground-floors/manifest.json').write_text(json.dumps(out,separators=(',',':'))+'\n')
print(json.dumps(dict(buildings=len(entries),lobbies=sum('lobby' in e for e in entries),preservedStores=len(existing),review=len(review),categories=out['counts'],pilot=pilot)))
