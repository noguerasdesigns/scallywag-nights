"""Reconstruct clipped land from directed OSM coastlines, never from an incomplete stage-edge fill."""
import json,math,xml.etree.ElementTree as ET
from shapely.geometry import box,Point,LineString,Polygon,mapping
from shapely.ops import unary_union,polygonize,linemerge
from shapely.strtree import STRtree
from pyproj import Transformer
from osm_polygons import relation_polygons

def build_shoreline(geodata,crs,bounds):
 raw=json.loads((geodata/'cache/miami_osm_overpass.json').read_text());coordinates={};ways={}
 for item in raw['elements']:
  if item.get('tags',{}).get('natural')!='coastline':continue
  ids=list(map(str,item['nodes']));ways[str(item['id'])]=ids
  for key,p in zip(ids,item['geometry']):coordinates[key]=(p['lon'],p['lat'])
 for path in [geodata/'portmiami/source.osm',geodata/'supplements/downtown-coast-gap.osm']:
  xml=ET.parse(path).getroot()
  for n in xml.findall('node'):coordinates[n.get('id')]=(float(n.get('lon')),float(n.get('lat')))
  for way in xml.findall('way'):
   if any(t.get('k')=='natural' and t.get('v')=='coastline' for t in way.findall('tag')):ways[way.get('id')]=[n.get('ref') for n in way.findall('nd')]
 transform=Transformer.from_crs('EPSG:4326',crs,always_xy=True)
 def project(lon,lat):x,north=transform.transform(lon,lat);return x,-north
 extent=box(*bounds);directed=[[project(*coordinates[key]) for key in ids] for ids in ways.values()];linework=unary_union([LineString(points).intersection(extent) for points in directed]);merged=linemerge(linework)
 for line in getattr(merged,'geoms',[merged]):
  if line.is_ring:continue
  for endpoint in [line.coords[0],line.coords[-1]]:
   if extent.boundary.distance(Point(endpoint))>.001:raise ValueError('Incomplete coastline inside current coverage: '+str(endpoint))
 faces=list(polygonize(unary_union([extent.boundary,linework])));tree=STRtree(faces);land_faces=set();water_faces=set()
 # OSM land is on the left in east/north coordinates, hence the right after z=-north.
 for points in directed:
  for a,b in zip(points,points[1:]):
   length=math.dist(a,b)
   if length<.01:continue
   mid=((a[0]+b[0])/2,(a[1]+b[1])/2);eps=min(.02,length*.005);right=(mid[0]+(b[1]-a[1])/length*eps,mid[1]-(b[0]-a[0])/length*eps);left=(2*mid[0]-right[0],2*mid[1]-right[1])
   for p,classes in [(right,land_faces),(left,water_faces)]:
    point=Point(p)
    if not extent.contains(point):continue
    for index in tree.query(point):
     if faces[int(index)].contains(point):classes.add(int(index))
 if land_faces&water_faces or land_faces|water_faces!=set(range(len(faces))):raise ValueError('Ambiguous coastline faces; refusing to guess land/water')
 land=unary_union([faces[i] for i in land_faces]);water_features=[];rivers=[]
 for item in raw['elements']:
  tags=item.get('tags',{})
  if tags.get('natural')!='water':continue
  if item['type']=='relation':polygon=relation_polygons(item,lambda lat,lon:project(lon,lat))
  else:
   points=[project(p['lon'],p['lat']) for p in item.get('geometry',[]) if p]
   if len(points)<4 or points[0]!=points[-1]:continue
   polygon=Polygon(points).buffer(0)
  polygon=polygon.intersection(extent)
  if polygon.is_empty:continue
  water_features.append(polygon)
  if tags.get('water')=='river':rivers.append(polygon)
 land=land.difference(unary_union(water_features)).buffer(0);river=unary_union(rivers).difference(land).intersection(extent);bay=extent.difference(land).difference(river)
 return {'land':land,'river':river,'bay':bay,'metadata':{'source':'OpenStreetMap directed coastline ways and water multipolygon relations','attribution':'© OpenStreetMap contributors','license':'ODbL 1.0','missingWayRestored':'w1301088912','canonicalNodeCoordinates':True,'coastWays':len(ways),'landFaces':len(land_faces),'waterFaces':len(water_faces),'bounds':bounds,'crs':crs}}
