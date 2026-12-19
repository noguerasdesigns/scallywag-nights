#!/usr/bin/env python3
"""Build surveyed MacArthur road geometry in the ORIGINAL Miami Unity metre frame.
Horizontal data: OSM API XML. Vertical profile: explicitly fictional 2099 bridge/ramp design.
Existing mainland files are read-only; this emits a separate runtime extension manifest.
"""
import argparse,collections,hashlib,heapq,json,math,xml.etree.ElementTree as ET
from pathlib import Path
from pyproj import Transformer
from terrain_elevation import BeachElevation
CRS='+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs'
PROJECT=Transformer.from_crs('EPSG:4326',CRS,always_xy=True)
ROOT=Path(__file__).resolve().parents[1]
def main():
 p=argparse.ArgumentParser();p.add_argument('tiles',type=Path);p.add_argument('--output',type=Path,default=ROOT/'Assets/StreamingAssets/Coastal/network.json');a=p.parse_args()
 nodes={};ways={};provenance=[]
 for path in sorted(a.tiles.glob('*.osm')):
  raw=path.read_bytes();doc=ET.fromstring(raw);bounds=doc.find('bounds')
  provenance.append({'file':path.name,'sha256':hashlib.sha256(raw).hexdigest(),'bounds':bounds.attrib,'url':'https://api.openstreetmap.org/api/0.6/map?bbox='+','.join(bounds.get(k)for k in['minlon','minlat','maxlon','maxlat'])})
  for node in doc.iter('node'):nodes[node.get('id')]=PROJECT.transform(float(node.get('lon')),float(node.get('lat')))
  for way in doc.iter('way'):ways[way.get('id')]=([n.get('ref')for n in way.findall('nd')],{t.get('k'):t.get('v')for t in way.findall('tag')})
 drivable={'motorway','trunk','primary','secondary','tertiary','residential','unclassified','service','motorway_link','trunk_link','primary_link','secondary_link'}
 selected={id for id,(refs,tags)in ways.items()if tags.get('name')=='MacArthur Causeway'and tags.get('highway')in drivable and all(ref in nodes for ref in refs)}
 if len(selected)<8:raise ValueError('Incomplete MacArthur source extract')
 # Include mapped approach/PortMiami ramps which share real OSM junction nodes.
 for _ in range(2):
  junctions={n for id in selected for n in ways[id][0]}
  selected.update(id for id,(refs,tags)in ways.items()if tags.get('highway','').endswith('_link')and tags.get('highway')in drivable and any(n in junctions for n in refs)and all(n in nodes for n in refs))
 # Continue along the real western 5th Street carriageways to a terrain-level tie-in.
 # Only the first approach blocks are included, preserving the remaining local network.
 for _ in range(5):
  junctions={n for id in selected for n in ways[id][0]}
  selected.update(id for id,(refs,tags)in ways.items()if tags.get('name')=='5th Street'and tags.get('highway')in drivable and all(n in nodes for n in refs)and min(nodes[n][0]for n in refs)<8050 and any(n in junctions for n in refs))
 graph=collections.defaultdict(list);degree=collections.Counter()
 for id in selected:
  refs,_=ways[id]
  for first,last in zip(refs,refs[1:]):
   length=math.dist(nodes[first],nodes[last]);graph[first].append((last,length));graph[last].append((first,length));degree[first]+=1;degree[last]+=1
 world=json.loads((ROOT/'Assets/StreamingAssets/City/world.json').read_text());old_ids={'w'+id for id in selected}
 # Tie the expansion to the actual existing converter's .04 m roadway datum.
 # Match terminal nodes only, to avoid treating grade-separated crossings as junctions.
 terminals=[n for n,count in degree.items()if count==1];anchors={};existing=[]
 for road in world['roads']:
  if road['id'] in old_ids:continue
  for x,z in zip(road['pts'][::2],road['pts'][1::2]):existing.append((x,z))
 for n in terminals:
  x,z=nodes[n]
  if any(abs(x-u)<.08 and abs(z-v)<.08 for u,v in existing):anchors[n]=.04
 # Eastern on-land approach ends meet the separate surface terrain street datum.
 elevation=BeachElevation()
 for n in terminals:
  if nodes[n][0]>7850:anchors[n]=elevation.playable(*nodes[n])+.035
 queue=[(height,n)for n,height in anchors.items()];heapq.heapify(queue);height=dict(anchors)
 while queue:
  h,n=heapq.heappop(queue)
  if h!=height.get(n):continue
  for other,length in graph[n]:
   candidate=min(6.5,h+length*.045)
   if candidate<height.get(other,6.50001):height[other]=candidate;heapq.heappush(queue,(candidate,other))
 roads=[];max_grade=0
 for id in sorted(selected,key=int):
  refs,tags=ways[id];points=[];elevations=[]
  for first,last in zip(refs,refs[1:]):
   x,z=nodes[first];u,v=nodes[last];h=height.get(first,6.5);k=height.get(last,6.5);length=math.hypot(u-x,v-z)
   if length<.01:continue
   max_grade=max(max_grade,abs(k-h)/length);steps=max(1,math.ceil(length/8))
   for step in range(steps):
    t=step/steps;points.extend([round(x+(u-x)*t,3),round(z+(v-z)*t,3)]);elevations.append(round(h+(k-h)*t,4))
  if not points:continue
  x,z=nodes[refs[-1]];points.extend([round(x,3),round(z,3)]);elevations.append(round(height.get(refs[-1],6.5),4))
  try:lanes=int(tags.get('lanes','2').split(';')[0])
  except ValueError:lanes=2
  width=max(6.6,lanes*3.4+1.4)
  try:width=float(tags.get('width',width))
  except ValueError:pass
  width=min(25,max(6.6,width))
  oneway=1 if tags.get('oneway')in{'yes','1','true'}else -1 if tags.get('oneway')=='-1'else 0
  roads.append({'id':'coastal/w'+id,'sourceId':'w'+id,'name':tags.get('name','MacArthur approach ramp'),'highway':tags['highway'],'pts':points,'elevations':elevations,'deck':6.5,'layer':int(tags.get('layer','1')),'bridge':True,'oneway':oneway,'lanes':lanes,'width':round(width,2)})
 if max_grade>.046:raise ValueError('Bridge approach grade exceeds designed 4.5 percent')
 points=[(road['pts'][i],road['pts'][i+1])for road in roads for i in range(0,len(road['pts']),2)]
 manifest={'version':1,'crs':CRS,'unityAxes':'x east, y up, z north; 1 Unity unit = 1 metre','attribution':'© OpenStreetMap contributors, ODbL 1.0','horizontalSource':'OSM API 0.6 map extracts; compared with Miami-Dade GeoStreets','verticalSource':'Fictional 2099 elevated deck at 6.5 m, approaches limited to 4.5% grade; eastern 5th Street tie-ins follow the coarse USGS-sampled surface street terrain. Not surveyed elevation or marine clearance.','elevationSourceSha256':hashlib.sha256(elevation.path.read_bytes()).hexdigest(),'sourceWorldSha256':hashlib.sha256((ROOT/'Assets/StreamingAssets/City/world.json').read_bytes()).hexdigest(),'replaceIds':sorted(old_ids),'anchorPoints':[value for n in sorted(anchors)for value in [round(nodes[n][0],3),anchors[n],round(nodes[n][1],3)]],'bounds':[min(x for x,z in points)-25,min(z for x,z in points)-25,max(x for x,z in points)+25,max(z for x,z in points)+25],'roads':roads,'tiles':provenance,'stats':{'roads':len(roads),'matchedMainlandApproachNodes':sum(h==.04 for h in anchors.values()),'surfaceBeachApproachNodes':sum(h!=.04 for h in anchors.values()),'maxDesignedGrade':max_grade,'sampledVertices':len(points)}}
 a.output.parent.mkdir(parents=True,exist_ok=True);a.output.write_text(json.dumps(manifest,separators=(',',':'),ensure_ascii=False)+'\n');print(json.dumps(manifest['stats']),manifest['bounds'])
if __name__=='__main__':main()
