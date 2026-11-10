import sys,runpy
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);script=root/'tools/characters/ot-boys/rig.py'
for id,height in [('otboy4',1.78),('otgirl2',1.72),('otgirl3',1.72)]:
 sys.argv=['blender','--',str(root/'models/source-upload'/f'{id}.glb'),str(root/'models/chars'/f'{id}.glb'),'--height',str(height)]
 runpy.run_path(str(script),run_name='__main__')
