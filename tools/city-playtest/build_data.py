"""Owner-approved hand-drawn territory registration and public pedestrian graph. No world geometry changes."""
import json,hashlib,math
from pathlib import Path
from pyproj import Transformer
from shapely.geometry import shape,LineString
from shapely import prepare
R=Path(__file__).resolve().parents[2]
load=lambda p:json.loads((R/p).read_text())
fit=load('docs/validation/city-playtest/territory-registration.json');s=fit['scale'];x0=fit['x0'];z0=fit['z0']
# Trace the OWNER'S colored strokes, not the obsolete labels underneath them.
rings={
 'ot-boys':[[31,32],[149,32],[175,72],[211,139],[234,210],[240,294],[244,354],[240,381],[221,329],[181,290],[128,267],[75,229],[30,186]],
 'the-dragons':[[154,30],[478,26],[486,100],[442,102],[393,104],[341,95],[275,70],[215,48],[186,65]],
 'the-dogs':[[187,69],[212,52],[274,76],[341,101],[394,105],[450,99],[480,101],[487,155],[501,209],[502,239],[490,259],[460,267],[446,289],[449,330],[455,359],[405,376],[365,381],[314,369],[253,355],[246,301],[245,246],[233,184],[210,129]],
 'ocho-kings':[[26,201],[77,243],[150,284],[191,331],[219,384],[228,428],[215,477],[228,529],[233,605],[224,647],[211,677],[175,704],[146,735],[144,766],[177,796],[183,834],[131,848],[90,877],[72,904],[25,910],[25,721],[33,638],[29,470]],
 'scallywags':[[254,358],[304,372],[360,382],[403,380],[457,359],[451,318],[448,286],[470,269],[493,273],[510,244],[520,241],[516,264],[500,294],[490,343],[490,381],[503,406],[522,422],[536,461],[532,497],[511,530],[468,548],[446,577],[434,621],[410,657],[373,697],[331,728],[329,779],[366,798],[405,832],[441,865],[442,883],[413,895],[366,899],[296,885],[240,864],[205,835],[186,801],[151,772],[143,744],[160,720],[205,686],[228,651],[239,609],[237,546],[228,499],[222,456],[233,414],[244,383]],
 'police':[[541,100],[601,34],[680,24],[741,33],[792,28],[1220,25],[1259,502],[1240,524],[1200,533],[1110,543],[1010,540],[941,527],[863,501],[804,465],[737,424],[666,381],[603,342],[557,313],[536,274],[541,213]]}
territories=[]
for id,points in rings.items():
 coords=[[round(x*s+x0,3),round(z*s+z0,3)]for x,z in points];coords.append(coords[0]);territories.append({'id':id,'sourcePixels':points,'geometry':{'type':'Polygon','coordinates':[coords]}})
(R/'config/playtest-territories.json').write_text(json.dumps({'version':1,'ownerApproval':'2026-11-10: use uploaded territory drawing for geographic gang boundaries','source':'docs/validation/city-playtest/territories-source.png','sourceSHA256':hashlib.sha256((R/'docs/validation/city-playtest/territories-source.png').read_bytes()).hexdigest(),'registration':fit,'uncertaintyMetres':15,'note':'Hand-drawn gameplay boundaries, not surveyed administrative boundaries. Land-mask fit uses existing geography; no geography modified. Original labels are superseded only in playtest mode. Outlanders have no exclusive territory.','territories':territories},indent=2)+'\n')
raw=load('geodata/cache/miami_osm_overpass.json');rt=load('geodata/brickell/runtime.json');project=Transformer.from_crs('EPSG:4326',rt['crs'],always_xy=True);land=shape(rt['land']);water=shape(rt['bayWater']).union(shape(rt['riverWater']));prepare(land)
nodes=[];index={};edges=[];ways={};denied={}
def deny(k):denied[k]=denied.get(k,0)+1
for w in raw['elements']:
 t=w.get('tags',{});h=t.get('highway');foot=t.get('foot');a=t.get('access')
 if w['type']!='way' or not w.get('geometry') or h not in ['footway','pedestrian','path','residential','living_street','service','tertiary','secondary','unclassified']:continue
 if foot in ['no','private','use_sidepath'] or (a in ['no','private','customers','delivery','destination'] and foot not in ['yes','designated']):deny('access');continue
 if any('conditional' in k for k in t) or t.get('tunnel')in ['yes','building_passage'] or t.get('bridge')=='yes' or t.get('layer','0')!='0' or t.get('level','0')!='0' or t.get('indoor')=='yes' or t.get('footway')=='crossing':deny('vertical-conditional-crossing');continue
 pts=[(x,-y)for x,y in [project.transform(p['lon'],p['lat'])for p in w['geometry']]];count=0
 for j,(A,B)in enumerate(zip(pts,pts[1:])):
  line=LineString([A,B]);L=line.length
  if L<.2 or not land.covers(line.buffer(.7)) or line.buffer(.7).intersects(water):continue
  ids=[]
  for k,p in [(j,A),(j+1,B)]:
   key=str(w['nodes'][k])
   if key not in index:index[key]=len(nodes);nodes.append([key,round(p[0],4),round(p[1],4)])
   ids.append(index[key])
  reverse=t.get('oneway:foot')=='-1';one=t.get('oneway:foot')in['yes','1','true','-1'];edges.append([ids[1]if reverse else ids[0],ids[0]if reverse else ids[1],str(w['id']),j,round(L,3),not one]);count+=1
 if count:ways[str(w['id'])]={'tags':t,'accessInterpretation':'explicit'if foot in['yes','designated']else'ordinary public pedestrian access for owner-authorized playtest; source tags unchanged'}
(R/'config/playtest-pedestrian-network.json').write_text(json.dumps({'version':1,'source':'geodata/cache/miami_osm_overpass.json','sourceSHA256':hashlib.sha256((R/'geodata/cache/miami_osm_overpass.json').read_bytes()).hexdigest(),'crs':rt['crs'],'profile':'pedestrian; runtime physical checks mandatory; roads are public pedestrian candidates, not vehicle authority','nodes':nodes,'edges':edges,'ways':ways,'excluded':denied},separators=(',',':'))+'\n')
print(len(nodes),'nodes',len(edges),'edges',len(ways),'ways; six source-drawing territories')
