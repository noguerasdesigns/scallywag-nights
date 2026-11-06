#!/usr/bin/env python3
import json,pathlib,math
from shapely.geometry import Polygon,LineString,mapping
from shapely.ops import unary_union
ROOT=pathlib.Path(__file__).resolve().parents[2];j=json.loads((ROOT/'geodata/portmiami/layout.json').read_text());land=Polygon(next(x['points'] for x in j['coastlines'] if x['id']=='w23874211'));roads=[];surfaces=[];review=[]
for r in j['roads']:
 if len(r['points'])<2:continue
 line=LineString(r['points']);tags=r['tags'];connector=tags.get('name') in ['Port Boulevard','Port Miami Tunnel','East Port Boulevard','MacArthur Causeway']
 if not land.buffer(30).intersects(line) and not connector:continue
 kind=tags['highway'];width=tags.get('width');src='osm:width'
 try:width=float(width)
 except (ValueError,TypeError):width={'motorway':14,'motorway_link':7,'trunk':12,'primary':10,'secondary':9,'tertiary':8,'residential':7,'service':5,'footway':1.8,'path':1.8,'steps':1.8,'cycleway':2.5}.get(kind,5);src='approx:road-class';review.append({'id':r['id'],'issue':'Road width inferred from class','width':width})
 roads.append({**r,'width':width,'widthSource':src})
 if tags.get('tunnel')=='yes':review.append({'id':r['id'],'issue':'Tunnel elevation/profile requires review; not rendered as a surface road.'})
 else:surfaces.append(line.buffer(width/2,cap_style=2,join_style=2))
buildings=[]
for b in j['buildingFootprints']:
 if len(b['points'])<4:continue
 poly=Polygon(b['points']);
 if not poly.is_valid:poly=poly.buffer(0)
 if poly.is_empty or not land.buffer(5).covers(poly.centroid):continue
 rect=list(poly.minimum_rotated_rectangle.exterior.coords);lengths=[math.dist(rect[i],rect[i+1]) for i in range(2)];buildings.append({'id':b['id'],'center':list(poly.centroid.coords)[0],'width':lengths[0],'depth':lengths[1],'yaw':-math.atan2(rect[1][1]-rect[0][1],rect[1][0]-rect[0][0]),'footprint':mapping(poly)})
spawnRoad=next(r for r in roads if r['tags'].get('name')=='East Port Boulevard');spawn=next(p for p in spawnRoad['points'] if land.covers(__import__('shapely').geometry.Point(p)))
out={'source':j['source'],'attribution':j['attribution'],'license':j['license'],'crs':j['crs'],'units':'metre','land':mapping(land),'roads':roads,'roadSurface':mapping(unary_union(surfaces)),'buildingPlacements':buildings,'spawn':spawn,'bounds':list(land.bounds),'review':review,'status':'Port core; connector coverage and grade-separated elevations require review','checkpoint':'275d8a3'}
(ROOT/'geodata/portmiami/runtime.json').write_text(json.dumps(out,separators=(',',':')));print('Port core:',len(roads),'roads;',len(buildings),'building lots;',len(review),'widths flagged')
