"""Offline navigation inspection only. Never imported by the playable game."""
from pathlib import Path
import json, math, heapq, xml.etree.ElementTree as ET
from collections import defaultdict
from pyproj import Transformer

ROOT=Path(__file__).resolve().parents[2]
PROFILES=('pedestrian','road_vehicle','hover_vehicle','aerial')
DENIED={'no','private','customers','delivery','destination','permit','agricultural','forestry'}

def access_decision(tags,profile,forward=True):
    """Conservative planning eligibility, not a runtime permission or physical-clearance certificate."""
    if profile=='aerial':return False,'aerial-corridor-not-approved'
    if not tags.get('highway'):return False,'missing-highway-metadata'
    if tags.get('tunnel') in ['yes','building_passage']:return False,'unmodeled-tunnel'
    keys=['foot','access'] if profile=='pedestrian' else ['motorcar','motor_vehicle','vehicle','access']
    if any(k.endswith(':conditional') and k.split(':')[0] in keys+['oneway'] for k in tags):return False,'conditional-access-unresolved'
    direction='forward' if forward else 'backward'
    value=next((tags[k+':'+direction] if k+':'+direction in tags else tags[k] for k in keys if k in tags or k+':'+direction in tags),'yes')
    if value in DENIED:return False,'restricted:'+value
    if value not in ['yes','designated','official','permissive']:return False,'access-value-unresolved:'+value
    h=tags['highway']
    if h in ['construction','proposed']:return False,'not-open-road'
    if profile=='pedestrian':
        if h in ['motorway','motorway_link'] and tags.get('foot') not in ['yes','designated']:return False,'no-pedestrian-motorway'
        one=tags.get('oneway:foot','no')
    else:
        if h in ['footway','pedestrian','path','steps','cycleway','bridleway'] and tags.get('motor_vehicle') not in ['yes','designated']:return False,'non-motor-road'
        one=tags.get('oneway','yes' if tags.get('junction')=='roundabout' else 'no')
    if one in ['yes','1','true'] and not forward or one=='-1' and forward:return False,'one-way'
    if one not in ['yes','1','true','-1','no','0','false']:return False,'direction-unresolved'
    return True,'permissive-review' if value=='permissive' else 'source-topology-only'

class PreparationGraph:
    def __init__(self,root=ROOT):
        self.root=root;self.runtime=json.loads((root/'geodata/brickell/runtime.json').read_text())
        net=json.loads((root/'geodata/network.json').read_text());self.nodes={k:v[:2] for k,v in net['nodes'].items()};self.ways={};self.provenance={};self.edges=[];self.coordinate_conflicts=[]
        for file in ['geodata/cache/miami_osm_overpass.json','geodata/supplements/brickell-key-osm.json']:
            for e in json.loads((root/file).read_text())['elements']:
                if e['type']=='way' and 'highway' in e.get('tags',{}):
                    key='w'+str(e['id'])
                    if key not in self.ways:self.ways[key]=e;self.provenance[key]=file
        # Existing OSM IDs/layers are authoritative; never connect roads by rounded XY proximity.
        for i,(a,b,length,layer,way) in enumerate(net['edges']):self.edges.append(dict(id='network-edge:'+str(i),a=a,b=b,length=length,layer=layer,way=way,source='geodata/network.json'))
        # Add only cached Port source segments with real OSM node references. This is an offline overlay.
        tree=ET.parse(root/'geodata/portmiami/source.osm').getroot();tr=Transformer.from_crs('EPSG:4326',self.runtime['crs'],always_xy=True)
        for e in tree.findall('node'):
            x,y=tr.transform(float(e.get('lon')),float(e.get('lat')));k=e.get('id');p=[x,-y]
            if k in self.nodes:
                if math.dist(self.nodes[k],p)>.1:self.coordinate_conflicts.append(k)
            else:self.nodes[k]=p
        existing={(e['a'],e['b'],e['way']) for e in self.edges}
        for e in tree.findall('way'):
            tags={t.get('k'):t.get('v') for t in e.findall('tag')}
            if 'highway' not in tags:continue
            k='w'+e.get('id');ids=[n.get('ref') for n in e.findall('nd')]
            if k not in self.ways:self.ways[k]={'nodes':[int(x) for x in ids],'tags':tags};self.provenance[k]='geodata/portmiami/source.osm'
            for i,(a,b) in enumerate(zip(ids,ids[1:])):
                if a not in self.nodes or b not in self.nodes:continue
                for u,v in [(a,b),(b,a)]:
                    if (u,v,k) not in existing:
                        self.edges.append(dict(id=f'port:{k}:{i}:{u}',a=u,b=v,length=math.dist(self.nodes[u],self.nodes[v]),layer=int(tags.get('layer','0')),way=k,source='geodata/portmiami/source.osm'));existing.add((u,v,k))
        self._graphs={};self.way_directions={k:set(zip(map(str,v.get('nodes',[])),map(str,v.get('nodes',[])[1:]))) for k,v in self.ways.items()}
    def graph(self,profile):
        if profile in self._graphs:return self._graphs[profile]
        assert profile in PROFILES
        graph=defaultdict(list);seen=set()
        for edge in self.edges:
            way=self.ways.get(edge['way'],{});tags=way.get('tags',{});directions_source=self.way_directions.get(edge['way'],set())
            forward=(edge['a'],edge['b']) in directions_source
            if not forward and (edge['b'],edge['a']) not in directions_source:continue
            directions=[(edge['a'],edge['b'],forward)]
            if profile=='pedestrian':directions.append((edge['b'],edge['a'],not forward))
            for a,b,f in directions:
                allowed,reason=access_decision(tags,profile,f)
                key=(a,b,edge['way'],edge['layer'])
                if allowed and key not in seen:
                    graph[a].append((b,edge['length'],edge,reason));seen.add(key)
        self._graphs[profile]=graph;return graph
    def route(self,start,end,profile,max_snap=40):
        graph=self.graph(profile)
        if not graph:return {'status':'pending','reason':'no-approved-edges','profile':profile}
        nodes=set(graph)|{b for rows in graph.values() for b,_,_,_ in rows}
        def snap(p):
            if isinstance(p,dict):
                n=p.get('nodeId')
                if n not in nodes:return None,math.inf
                incident=[e for e in self.edges if e['a']==n or e['b']==n]
                if 'layer' in p and not any(e['layer']==p['layer'] for e in incident):return None,math.inf
                return n,0
            ranked=sorted((math.dist(self.nodes[n],p),n) for n in nodes)
            if len(ranked)>1 and abs(ranked[0][0]-ranked[1][0])<.001:return None,math.inf
            return ranked[0][1],ranked[0][0]
        a,da=snap(start);b,db=snap(end)
        if a is None or b is None:return {'status':'pending','reason':'ambiguous-or-invalid-node-layer-anchor','profile':profile}
        if max(da,db)>max_snap:return {'status':'pending','reason':'anchor-too-far-from-eligible-source-node','snapMetres':[round(da,3),round(db,3)],'profile':profile}
        distance={a:0};previous={};heap=[(0,a)]
        while heap:
            cost,n=heapq.heappop(heap)
            if cost!=distance[n]:continue
            if n==b:break
            for v,length,edge,reason in graph.get(n,[]):
                d=cost+length
                if d<distance.get(v,math.inf):distance[v]=d;previous[v]=(n,edge,reason);heapq.heappush(heap,(d,v))
        if b not in distance:return {'status':'pending','reason':'disconnected-or-restricted','profile':profile}
        route=[];n=b
        while n!=a:
            p,e,reason=previous[n];route.append({**e,'a':p,'b':n,'eligibility':reason});n=p
        route.reverse();return {'status':'topology-only','runtimeEligible':False,'profile':profile,'lengthMetres':round(distance[b],3),'snapMetres':[round(da,3),round(db,3)],'nodeIds':[a]+[e['b'] for e in route],'edges':route,'points':[self.nodes[a]]+[self.nodes[e['b']] for e in route]}
