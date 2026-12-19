#!/usr/bin/env python3
"""Build chunked, source-backed metropolitan Miami reference geometry.

This is a data-stage foundation: physical land footprint, map streets, and building
plans. It does not claim surveyed elevations, verified building HEIGHT units,
operating interiors, native transport connectivity, or completed neighborhoods.
"""
import argparse,collections,gzip,hashlib,json,math,struct,time
from pathlib import Path
from pyproj import Transformer
import shapely
from shapely import constrained_delaunay_triangles,make_valid,union_all
from shapely.geometry import box,shape,Polygon,LineString,Point
from shapely.geometry.polygon import orient
from shapely.strtree import STRtree
ROOT=Path(__file__).resolve().parents[1]
CRS='+proj=tmerc +lat_0=25.765717 +lon_0=-80.219525 +k=1 +x_0=0 +y_0=0 +ellps=WGS84 +units=m +no_defs'
STEP=250

def polygons(g):
 if g.is_empty:return
 if g.geom_type=='Polygon':yield g
 elif hasattr(g,'geoms'):
  for p in g.geoms:yield from polygons(p)
def lines(g):
 if g.is_empty:return
 if g.geom_type=='LineString':yield g
 elif hasattr(g,'geoms'):
  for p in g.geoms:yield from lines(p)
def flat(coords):return [round(float(v),3)for p in coords for v in p[:2]]
def triangulate(g):
 result=[]
 for p in polygons(g):
  for face in constrained_delaunay_triangles(p).geoms:
   # Clockwise XZ order gives an upward Unity normal.
   points=list(orient(face,sign=-1).exterior.coords)[:3]
   if face.area>.002:result.extend(flat(points))
 return result
def part(p,triangles=False):
 value={'points':flat(p.exterior.coords),'holes':[{'points':flat(r.coords)}for r in p.interiors],'bounds':[round(v,3)for v in p.bounds]}
 if triangles:value['triangles']=triangulate(p)
 return value
def tiles(bounds):
 x0,z0,x1,z1=bounds
 for x in range(math.floor(x0/STEP),math.floor(x1/STEP)+1):
  for z in range(math.floor(-z1/STEP),math.floor(-z0/STEP)+1):yield (x,z),box(x*STEP,-(z+1)*STEP,(x+1)*STEP,-z*STEP)
def features(folder):
 for file in sorted(folder.glob('*.geojson')):
  for row in json.loads(file.read_text())['features']:yield row

def main():
 parser=argparse.ArgumentParser();parser.add_argument('source',type=Path);parser.add_argument('--output',type=Path,default=Path('/tmp/miami-regions'));parser.add_argument('--include-authored',action='store_true');parser.add_argument('--gzip-cells',action='store_true');a=parser.parse_args()
 source=a.source;output=a.output;output.mkdir(parents=True,exist_ok=True);(output/'cells').mkdir(exist_ok=True)
 project=Transformer.from_crs('EPSG:4326',CRS,always_xy=True)
 def projected(raw):return make_valid(shapely.transform(shape(raw),project.transform,interleaved=False))
 extent=json.loads((source/'extent.json').read_text())['bbox'];corners=[project.transform(lon,lat)for lon,lat in[(extent[0],extent[1]),(extent[0],extent[3]),(extent[2],extent[1]),(extent[2],extent[3])]];envelope=box(min(p[0]for p in corners),min(p[1]for p in corners),max(p[0]for p in corners),max(p[1]for p in corners))
 municipal_rows=json.loads((source/'county-coastal-municipalities.geojson').read_text())['features'];by_name=collections.defaultdict(list)
 for row in municipal_rows:
  geometry=projected(row['geometry']).intersection(envelope)
  if not geometry.is_empty:by_name[row['properties']['NAME']].append(geometry)
 municipalities=[];municipal_geoms=[]
 for name,parts in sorted(by_name.items()):
  g=make_valid(union_all(parts));polys=list(polygons(g));largest=max(polys,key=lambda p:p.area);label=largest.representative_point()
  municipalities.append({'name':name.title(),'sourceName':name,'label':[round(label.x,3),round(label.y,3)],'bounds':[round(v,3)for v in g.bounds],'parts':[part(p)for p in polys]});municipal_geoms.append(g)
 coastal_land=make_valid(union_all(municipal_geoms));lakes=union_all([projected(f['geometry'])for f in json.loads((source/'lakes.geojson').read_text())['features']]);land=make_valid(coastal_land.difference(lakes))
 water_files=list((source/'water').glob('*.geojson'))
 if water_files:
  water=union_all([projected(f['geometry'])for file in water_files for f in json.loads(file.read_text())['features']]);land=make_valid(land.difference(water))
 for name,lon,lat in [('Atlantic',-80.12,25.79),('Biscayne Bay',-80.17,25.80)]:
  if land.covers(Point(project.transform(lon,lat))):raise ValueError(name+' was incorrectly filled as land')
 for name,lon,lat in [('Miami urban',-80.202,25.765),('Hialeah',-80.281,25.857),('South Miami',-80.293,25.708),('Miami Beach',-80.135,25.78)]:
  if not land.covers(Point(project.transform(lon,lat))):raise ValueError(name+' expected land control failed')
 world_path=ROOT/'Assets/StreamingAssets/City/world.json';world=json.loads(world_path.read_text());authored=Polygon()
 if not a.include_authored:
  masks=[box(c['x']*world.get('cellSize',STEP),-(c['z']+1)*world.get('cellSize',STEP),(c['x']+1)*world.get('cellSize',STEP),-c['z']*world.get('cellSize',STEP))for c in world['cells']]
  beach_path=ROOT/'Assets/StreamingAssets/SurfaceBeach/district.json'
  if beach_path.exists():
   beach=json.loads(beach_path.read_text());ring=beach['shoreline'];masks.append(Polygon(list(zip(ring[::2],ring[1::2]))))
  authored=union_all(masks)
 terrain=make_valid(land.difference(authored));cells={};cell_geometry={}
 shapely.prepare(land);shapely.prepare(terrain);shapely.prepare(authored)
 print('Land area km2',round(land.area/1e6,3),'new terrain km2',round(terrain.area/1e6,3),'municipalities',len(municipalities),flush=True)
 for (x,z),tile in tiles(terrain.bounds):
  if not terrain.intersects(tile):continue
  patch=tile if terrain.covers(tile)else make_valid(terrain.intersection(tile));patches=[part(p,True)for p in polygons(patch)if p.area>.02]
  if patches:
   cell_geometry[(x,z)]=patch;cells[(x,z)]={'key':f'{x}_{z}','x':x,'z':z,'land':patches,'buildings':[],'roads':[],'roadTriangles':[]}
 print('Terrain cells',len(cells),flush=True)
 roads=[];road_geoms=[];seen=set();raw_counts=collections.Counter();building_years=collections.Counter();raw_height=collections.Counter();municipal_index=STRtree(municipal_geoms)
 for row in features(source/'streets'):
  properties=row['properties'];oid=properties['OBJECTID'];
  if oid in seen:raise ValueError('Duplicate street OBJECTID '+str(oid))
  seen.add(oid);raw_counts['streets']+=1
  if not row.get('geometry'):continue
  g=projected(row['geometry']);name=' '.join(str(properties[k]).strip()for k in ['PRE_DIR','ST_NAME','ST_TYPE','SUF_DIR']if properties.get(k)and str(properties[k]).strip())
  for index,line in enumerate(lines(g.intersection(envelope))):
   identifier=f'mdc-street/{oid}/{index}';record={'id':identifier,'name':name,'highway':'unclassified','pts':flat(line.coords),'width':7,'widthBasis':'2099 design estimate; GeoStreets has no carriageway width','trafficReady':False,'bridgeStatus':'unknown','sourceLayer':73,'sourceObjectId':oid,'municipalities':[properties.get('LMUNIC_NAME',''),properties.get('RMUNIC_NAME','')],'addressRanges':[properties.get(k)for k in ['L_ADD_FROM','L_ADD_TO','R_ADD_FROM','R_ADD_TO']]};roads.append(record)
   for key,tile in tiles(line.bounds):
    if key not in cells:continue
    for segment in lines(line.intersection(cell_geometry[key])):
     if segment.length<.1:continue
     cells[key]['roads'].append({'id':identifier,'name':name,'highway':'unclassified','pts':flat(segment.coords),'width':7,'widthBasis':'design estimate','trafficReady':False,'bridgeStatus':'unknown'})
   road_geoms.append(line)
 if raw_counts['streets']!=55437:raise ValueError('Incomplete county street extract: '+str(raw_counts['streets']))
 print('Mapped street records',raw_counts['streets'],flush=True)
 # Shared pavement geometry is clipped against actual land and authored exclusions.
 road_index=STRtree(road_geoms)
 for n,(key,cell)in enumerate(cells.items()):
  tile=box(key[0]*STEP,-(key[1]+1)*STEP,(key[0]+1)*STEP,-key[1]*STEP);candidate=road_index.query(tile.buffer(4));strokes=[road_geoms[i].buffer(3.5,cap_style='flat')for i in candidate]
  if strokes:cell['roadTriangles']=triangulate(make_valid(union_all(strokes).intersection(cell_geometry[key])))
  if n%1000==0:print('Pavement cells',n,'/',len(cells),flush=True)
 seen=set();excluded_buildings=0
 for row in features(source/'buildings'):
  properties=row['properties'];oid=properties['OBJECTID'];
  if oid in seen:raise ValueError('Duplicate building OBJECTID '+str(oid))
  seen.add(oid);raw_counts['buildings']+=1;building_years[str(properties.get('YEARUPDATE'))]+=1
  if not row.get('geometry'):continue
  geometry=projected(row['geometry'])
  # Preserve complete authored buildings, not sliced remnants of county duplicates.
  if not authored.is_empty and geometry.intersects(authored):excluded_buildings+=1;continue
  for index,p in enumerate(polygons(geometry)):
   if p.area<4 or not land.covers(p.representative_point()):continue
   p=orient(p);centre=p.centroid;key=(math.floor(centre.x/STEP),math.floor(-centre.y/STEP))
   if key not in cells:continue
   hits=municipal_index.query(centre,predicate='intersects');municipality=municipalities[int(hits[0])]['name']if len(hits)else'Metropolitan Miami';value=properties.get('HEIGHT');raw_height['positive'if value and value>0 else'missingOrZero']+=1
   record={'id':f'mdc-building/{oid}/{index}','sourceUniqueId':properties.get('UNIQUEID',''),'sourceYear':properties.get('YEARUPDATE'),'sourceType':properties.get('TYPE'),'sourceHeight':value,'sourceHeightUnits':'unverified','height':8,'heightBasis':'explicit 2099 estimate; county HEIGHT units not verified','base':0,'terrainBasis':'fictional game datum; not sampled elevation','style':int(oid)%8,'municipality':municipality,'x':round(centre.x,3),'z':round(centre.y,3),'footprint':flat(p.exterior.coords),'holes':[{'points':flat(r.coords)}for r in p.interiors],'roofTriangles':triangulate(p)};cells[key]['buildings'].append(record)
  if raw_counts['buildings']%20000==0:print('Building records',raw_counts['buildings'],'/',286399,flush=True)
 if raw_counts['buildings']!=286399:raise ValueError('Incomplete county footprint extract: '+str(raw_counts['buildings']))
 index=[];emitted_buildings=0;total_bytes=0
 for key,cell in sorted(cells.items()):
  text=(json.dumps(cell,separators=(',',':'),ensure_ascii=False)+'\n').encode();suffix='.json.gz'if a.gzip_cells else'.json';file=output/'cells'/(cell['key']+suffix)
  file.write_bytes(gzip.compress(text,mtime=0)if a.gzip_cells else text);total_bytes+=file.stat().st_size;emitted_buildings+=len(cell['buildings']);index.append({'key':cell['key'],'x':cell['x'],'z':cell['z']})
 provenance=[]
 for file in sorted(source.rglob('*.geojson')):provenance.append({'file':str(file.relative_to(source)),'sha256':hashlib.sha256(file.read_bytes()).hexdigest()})
 metadata={'version':1,'crs':CRS,'unityAxes':'x east, y up, z north; 1 unit = 1 metre','sourceWorldSha256':hashlib.sha256(world_path.read_bytes()).hexdigest(),'sourceAttribution':'Miami-Dade County, ITD GIS public map services','cellSize':STEP,'bounds':[round(v,3)for v in envelope.bounds],'cells':index,'cellEncoding':'gzip-json'if a.gzip_cells else'json','land':[part(p)for p in polygons(land)],'municipalities':municipalities,'roads':roads,'sources':{'municipalities':'https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/77','streets':'https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/73','buildings':'https://gisweb.miamidade.gov/arcgis/rest/services/MapCache/BaseMap/MapServer/7','lakes':'https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/66','water':'https://gis.miamidade.gov/arcgis/rest/services/MD_LandInformation/MapServer/69'},'stats':{'sourceRecords':dict(raw_counts),'cells':len(index),'emittedBuildingPlans':emitted_buildings,'excludedAuthoredBuildingRecords':excluded_buildings,'landAreaSquareMetres':round(land.area,1),'newTerrainAreaSquareMetres':round(terrain.area,1),'buildingUpdateYears':dict(building_years),'rawHeightAvailability':dict(raw_height),'cellFileBytes':total_bytes},'terrainBasis':'flat fictional game datum y0; no DEM applied','heightPolicy':'County HEIGHT units not established by available primary metadata; raw retained, rendering uses explicit8m estimate. Current OSM/authored city geometry takes precedence.','coverageAge':'County Buildings parent describes2005 footprints; feature YEARUPDATE retained independently. Not a current exhaustive building inventory.','authoredGeometryExcluded':not a.include_authored,'scope':'Geographic foundation only. Map/local road records are not admitted to native groundtraffic; bridge status, clearance, elevation, operating interiors, residents and route functionality remain unverified.','files':provenance}
 (output/'regions.json').write_text(json.dumps(metadata,separators=(',',':'),ensure_ascii=False)+'\n');print(json.dumps(metadata['stats']),flush=True)
if __name__=='__main__':main()
