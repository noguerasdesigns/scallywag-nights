"""Compact roof bounds for low, building-aware helicopter flight profiles."""
import json,pathlib
from shapely.geometry import shape
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata'
def populate_flight_obstacles(runtime):
 originals=json.loads((G/'brickell/source-inventory.json').read_text())['buildings'];sky=json.loads((G/'brickell/skyline-assets.json').read_text())['assets'];heights={b['n']:max(b['height'],b.get('modelBounds',{}).get('max',[0,b['height'],0])[1]) for b in originals+sky};bounds=[]
 for q in runtime['placements']+runtime['backgroundPlacements']+runtime['infillPlacements']:
  x0,z0,x1,z1=shape(q['footprint']).bounds;bounds.append({'x0':x0,'z0':z0,'x1':x1,'z1':z1,'h':heights[q['n']]})
 for cell in runtime.get('generatedBuildingIndex',[]):
  for q in json.loads((G/'density'/cell['file']).read_text())['buildings']:
   x0,z0,x1,z1=shape(q['footprint']).bounds;bounds.append({'x0':x0,'z0':z0,'x1':x1,'z1':z1,'h':q['height']+.07})
 t=runtime['tower'];bounds.append({'x0':t['x']-20,'z0':t['z']-25,'x1':t['x']+22,'z1':t['z']+25,'h':111.2});runtime['flightObstacles']=bounds;return runtime
if __name__=='__main__':
 p=G/'brickell/runtime.json';r=populate_flight_obstacles(json.loads(p.read_text()));p.write_text(json.dumps(r,separators=(',',':')));print('Low-flight roof bounds:',len(r['flightObstacles']))
