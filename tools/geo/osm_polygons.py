"""Assemble OSM outer/inner way rings exactly; never close incomplete boundaries by guessing."""
from shapely.geometry import LineString,GeometryCollection
from shapely.ops import polygonize,unary_union
def relation_polygons(element,project):
 rings={'outer':[],'inner':[]}
 for member in element.get('members',[]):
  role=member.get('role') or 'outer'
  if role not in rings:continue
  points=[project(p['lat'],p['lon']) for p in member.get('geometry',[]) if p]
  if len(points)>1:rings[role].append(LineString(points))
 outer=list(polygonize(unary_union(rings['outer'])))
 if not outer:return GeometryCollection()
 result=unary_union(outer)
 inner=list(polygonize(unary_union(rings['inner'])))
 if inner:result=result.difference(unary_union(inner))
 return result.buffer(0)
