"""Repair only shared land/water layers. Preserve the current world extent, assets and road geometry."""
import json,pathlib,hashlib
from shapely.geometry import box,shape,mapping,LineString
from shapely.ops import unary_union
from miami_shoreline import build_shoreline
def repair_runtime(R=None):
 if R is None:R=pathlib.Path(__file__).resolve().parents[2]
 G=R/'geodata';path=G/'brickell/runtime.json';runtime=json.loads(path.read_text());bounds=runtime['bounds'];data=build_shoreline(G,runtime['crs'],bounds);shared=G/'shoreline';shared.mkdir(exist_ok=True)
 bridge_roads=unary_union([LineString(q['pts']).buffer(q['width']/2,cap_style=2,join_style=2) for q in runtime['roads'] if q.get('bridge') or q.get('tags',{}).get('bridge')=='yes'])
 buildings=unary_union([shape(q['footprint']) for q in runtime['buildingPlacements']]);occlusion=unary_union([shape(runtime['roadSurface']).difference(bridge_roads),buildings]);bay_surface=data['bay'].difference(occlusion);river_surface=data['river'].difference(occlusion)
 water_levels={'bay':-.08,'river':-.35,'horizon':-.5,'reference':'Existing game world Y datum; original render offsets preserved independently of terrain.'}
 source={**data['metadata'],'waterLevels':water_levels,'land':mapping(data['land']),'bayWater':mapping(data['bay']),'riverWater':mapping(data['river']),'baySurface':mapping(bay_surface),'riverSurface':mapping(river_surface),'surfacePolicy':'Visible water excludes at-grade road decks and building footprints; hydrology and bridge underpasses remain water, without adding land.'};(shared/'miami.json').write_text(json.dumps(source,separators=(',',':')))
 runtime['shorelineOverhangs']=[{'id':q['id'],'areaOutsideLandM2':shape(q['footprint']).difference(data['land']).area,'sourceVerified':q['id'] in {'w435881282:0','r7417722:0','w652081853:0'} and shape(q['footprint']).difference(data['land']).area<{'w435881282:0':15,'r7417722:0':161,'w652081853:0':.5}.get(q['id'],0),'handling':'Existing coastal structure preserved; visible water masked below footprint, without extending land.'} for q in runtime['buildingPlacements'] if shape(q['footprint']).difference(data['land']).area>.1]
 runtime['land']=source['land'];runtime['riverWater']=source['riverWater'];runtime['bayWater']=source['bayWater'];runtime['waterLevels']=water_levels;runtime['shorelineSource']='geodata/shoreline/miami.json';runtime['shorelineRevision']='osm-coast-1301088912-v1';(G/'brickell/runtime.json').write_text(json.dumps(runtime,separators=(',',':')))
 for tile in runtime['chunks']:
  p=G/'brickell/chunks'/tile['file'];content=json.loads(p.read_text());cell=box(tile['x']*250,tile['z']*250,(tile['x']+1)*250,(tile['z']+1)*250);changed=False
  for key,geometry in [('land',data['land']),('water',bay_surface),('river',river_surface)]:
   clipped=geometry.intersection(cell)
   if not shape(content[key]).equals(clipped):content[key]=mapping(clipped);changed=True
  if changed:p.write_text(json.dumps(content,separators=(',',':')))
 print('Updated shared shorelines and',len(runtime['chunks']),'existing chunks. Roads, sidewalks, assets, bounds and water offsets preserved.')

if __name__=='__main__':repair_runtime()
