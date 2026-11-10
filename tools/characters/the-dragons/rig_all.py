import sys,runpy,json
from pathlib import Path
root=Path(sys.argv[sys.argv.index('--')+1]);script=root/'tools/characters/ot-boys/rig.py'
for row in json.loads((root/'docs/validation/the-dragons/assets.json').read_text()):
 sys.argv=['blender','--',str(root/row['original']),str(root/row['runtime']),'--height',str(row['heightCm']/100)]
 runpy.run_path(str(script),run_name='__main__')
