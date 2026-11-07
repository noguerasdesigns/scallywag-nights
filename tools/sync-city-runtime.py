"""Bundle the editable city environment modules into the existing single-page game."""
from pathlib import Path
root=Path(__file__).resolve().parents[1];p=root/'index.html';s=p.read_text()
for paths,start,end in [(['tools/city-map.js'],'// Map presentation only.','// Real geographic browsing view;'),(['tools/brickell-world.js','tools/mapped-buildings.js'],'// Geographic placement adapter.','// Scallywag-only automatic')]:
 a=s.index(start);b=s.index(end,a);s=s[:a]+'\n'.join((root/path).read_text() for path in paths)+'\n'+s[b:]
p.write_text(s)
