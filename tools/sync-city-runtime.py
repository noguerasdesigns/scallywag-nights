"""Bundle the editable city environment modules into the existing single-page game."""
from pathlib import Path
root=Path(__file__).resolve().parents[1];p=root/'index.html';s=p.read_text()
for paths,start,end in [(['tools/port-world.js'],'// Port core geography preview.','// PortMiami is the operational home'),(['tools/port-police-hq.js'],'// PortMiami is the operational home','// Inventory uses existing owned weapons'),(['tools/port-collision.js'],'// Port collision surfaces','// Port core geography preview.'),(['tools/city-map.js'],'// Map presentation only.','// Real geographic browsing view;'),(['tools/brickell-world.js','tools/mapped-buildings.js','tools/city-water.js','tools/walkin-stores.js'],'// Geographic placement adapter.','// Scallywag-only automatic')]:
 a=s.index(start);b=s.index(end,a);s=s[:a]+'\n'.join((root/path).read_text() for path in paths)+'\n'+s[b:]
start=s.index('// Scallywag-only automatic');end=s.index('window.streetDemo =',start);s=s[:start]+(root/'tools/scallywag-shuttle.js').read_text()+'\n'+(root/'tools/skydeck-staff.js').read_text()+'\n'+(root/'tools/skydeck-guests.js').read_text()+'\n'+(root/'tools/character-placement.js').read_text()+'\n'+s[end:]
p.write_text(s)
