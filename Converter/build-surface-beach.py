#!/usr/bin/env python3
"""Source-backed South Beach terrain. No speculative buildings or operating shop labels.
Plan geometry is OSM; coarse elevations interpolate recorded USGS EPQS samples.
"""
import argparse,collections,hashlib,importlib.util,json,math,struct,xml.etree.ElementTree as ET
from pathlib import Path
from pyproj import Transformer
from terrain_elevation import BeachElevation
from shapely import make_valid,union_all
from shapely.geometry import LineString,Point,Polygon,box
from shapely.ops import polygonize
from shapely.strtree import STRtree
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('beach_layers',ROOT/'Converter/build-south-beach.py');layers=importlib.util.module_from_spec(spec);spec.loader.exec_module(layers)
CRS='+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs'
projection=Transformer.from_crs('EPSG:4326',CRS,always_xy=True)
def project(lon,lat):return projection.transform(lon,lat)
def main():
 parser=argparse.ArgumentParser();parser.add_argument('sources',type=Path,nargs='+');args=parser.parse_args()
 nodes={};ways={};provenance=[]
 for directory in args.sources:
  for file in sorted(directory.glob('*.osm')):
   raw=file.read_bytes();doc=ET.fromstring(raw)
   provenance.append({'file':file.name,'sha256':hashlib.sha256(raw).hexdigest(),'bounds':doc.find('bounds').attrib})
   for node in doc.iter('node'):nodes[node.get('id')]=project(float(node.get('lon')),float(node.get('lat')))
   for way in doc.iter('way'):ways[way.get('id')]=([n.get('ref')for n in way.findall('nd')],{t.get('k'):t.get('v')for t in way.findall('tag')})
 shapes={key:LineString([nodes[n]for n in refs])for key,(refs,tags)in ways.items()if len(refs)>1 and all(n in nodes for n in refs)}
 region=box(*project(-80.155,25.762),*project(-80.119,25.79975))
 coasts=[shape.intersection(region)for key,shape in shapes.items()if ways[key][1].get('natural')=='coastline']
 faces=list(polygonize(union_all([region.boundary,*coasts])))
 land=[face for face in faces if face.covers(Point(project(-80.1301,25.781)))]
 if len(land)!=1 or not 2e6<land[0].area<7e6:raise ValueError('Incomplete island shoreline')
 elevation=BeachElevation()
 land=land[0];cells=collections.defaultdict(lambda:collections.defaultdict(layers.Layer));counts=collections.Counter();roads=[];areas=[]
 lattice=[];step=elevation.spacing
 for x in range(math.floor(land.bounds[0]/step)*step,math.ceil(land.bounds[2]/step)*step,step):
  for z in range(math.floor(land.bounds[1]/step)*step,math.ceil(land.bounds[3]/step)*step,step):
   lattice.extend([Polygon([(x,z),(x+step,z),(x,z+step)]),Polygon([(x+step,z+step),(x,z+step),(x+step,z)])])
 lattice_index=STRtree(lattice)
 def surface(shape,kind,height):
  for key,tile in layers.tiles(shape):
   part=make_valid(shape.intersection(tile))
   if part.area<=.015:continue
   for index in lattice_index.query(part,predicate='intersects'):
    face=make_valid(part.intersection(lattice[index]))
    if face.area>.015:cells[key][kind].flat(face,height)
 surface(land,2,2.4)
 widths={'primary':14,'secondary':11,'tertiary':9,'residential':7,'service':4,'unclassified':6,'pedestrian':5,'living_street':6,'footway':2,'cycleway':2.5,'path':1.7}
 for key,shape in shapes.items():
  refs,tags=ways[key];kind=tags.get('highway');name=tags.get('name','')
  if kind in widths and tags.get('tunnel')not in{'yes','building_passage'} and tags.get('bridge')!='yes':
   for line in layers.lines(shape.intersection(land)):
    walking=kind in{'footway','path','cycleway','pedestrian'}
    surface(line.buffer(widths[kind]/2,cap_style='flat').intersection(land),4 if walking else 3,2.45 if walking else 2.435)
    roads.append({'id':'surface/w'+key,'name':name,'highway':kind,'pts':[round(v,3)for point in line.coords for v in point],'width':widths[kind],'elevations':[round(elevation.playable(*point)+(.05 if walking else .035),4)for point in line.coords]})
  if shape.is_ring and(tags.get('natural')=='beach' or tags.get('leisure')=='park'):
   area=make_valid(Polygon(shape)).intersection(land)
   if area.area>5:
    beach=tags.get('natural')=='beach';surface(area,9 if beach else 5,2.415);counts['beach'if beach else'park']+=1
    areas.append({'id':'w'+key,'name':name,'kind':'beach'if beach else'park','area':round(area.area,1)})
 output=ROOT/'Assets/StreamingAssets/SurfaceBeach';(output/'cells').mkdir(parents=True,exist_ok=True);index=[]
 for (x,z),parts in sorted(cells.items()):
  # Float32 world coordinates can invert sub-millimetre slivers at tile edges.
  # Cull collapsed faces and correct winding AFTER the serialization precision change.
  for layer in parts.values():
   layer.pos=[(x,elevation.playable(x,z)+y-2.4,z)for x,y,z in layer.pos]
   vertices=[struct.unpack('<fff',struct.pack('<fff',*point))for point in layer.pos];fixed=[]
   for a,b,c in zip(layer.indices[::3],layer.indices[1::3],layer.indices[2::3]):
    ax,ay,az=vertices[a];bx,by,bz=vertices[b];cx,cy,cz=vertices[c];cross=(bz-az)*(cx-ax)-(bx-ax)*(cz-az)
    if abs(cross)<.002:continue
    fixed.extend((a,b,c)if cross>0 else(a,c,b))
   layer.indices=fixed
  emit=[(kind,layer)for kind,layer in sorted(parts.items())if layer.indices];key=f'{x}_{z}'
  (output/'cells'/f'{key}.bin').write_bytes(b'SNC1'+struct.pack('<H',len(emit))+b''.join(piece for kind,layer in emit for piece in layer.binary(kind)))
  index.append({'key':key,'x':x,'z':z})
 names=['Ocean Drive','Collins Avenue','Washington Avenue','Lincoln Road','5th Street','South Pointe Drive']
 coverage={name:sum(road['name']==name for road in roads)for name in names}
 if any(coverage[name]==0 for name in names):raise ValueError('Missing landmark street: '+str(coverage))
 metadata={'version':1,'crs':CRS,'attribution':'© OpenStreetMap contributors, ODbL 1.0','verticalSource':'USGS EPQS metre samples at 150 m spacing, piecewise planar 150 m triangular interpolation; nearest-four inverse-distance fallback at missing grid corners. Not full-resolution terrain. Heights below .15 m raised to .15 m as fictional flood adaptation. Game sea datum remains separate from a tidal datum.','elevationSourceSha256':hashlib.sha256(elevation.path.read_bytes()).hexdigest(),'bounds':list(region.bounds),'cellSize':250,'cells':index,'roads':roads,'shoreline':[round(v,3)for point in land.exterior.coords for v in point],'areas':areas,'counts':dict(counts),'namedRoadCoverage':coverage,'tiles':provenance,'sourceWorldSha256':hashlib.sha256((ROOT/'Assets/StreamingAssets/City/world.json').read_bytes()).hexdigest()}
 (output/'district.json').write_text(json.dumps(metadata,separators=(',',':'))+'\n')
 print(json.dumps({'cells':len(index),'landArea':land.area,'roads':len(roads),'coverage':coverage,'areas':dict(counts)}))
if __name__=='__main__':main()
