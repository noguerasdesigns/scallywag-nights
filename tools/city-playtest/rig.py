import sys,runpy
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1])
for name,height in [('bully',2.1),('blondie',1.72),('coco',1.72)]:
 source=root/('models/chars' if name=='bully' else 'models/source-upload')/(name+'.glb')
 sys.argv=['blender','--',str(source),str(root/'models/animated-skydeck'/(name+'.glb')),'--height',str(height)]
 runpy.run_path(str(root/'tools/characters/the-outlanders/rig.py'),run_name='__main__')
