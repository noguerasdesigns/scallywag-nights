import sys,pathlib
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parent/'geo'))
from osm_polygons import relation_polygons
from shapely.geometry import Point

def member(points,role='outer'):
 return {'role':role,'geometry':[{'lat':y,'lon':x}for x,y in points]}
r={'members':[member([(0,0),(10,0)]),member([(10,0),(10,10)]),member([(10,10),(0,10)]),member([(0,10),(0,0)]),member([(2,2),(3,2),(3,3),(2,3),(2,2)],'inner')]}
p=relation_polygons(r,lambda lat,lon:(lon,lat));assert p.area==99 and p.covers(Point(5,5))and not p.covers(Point(2.5,2.5));assert relation_polygons({'members':r['members'][:3]},lambda lat,lon:(lon,lat)).is_empty
print('OSM multipolygons: joined outer ways, preserved inner holes, incomplete boundaries held without guessed closure.')
