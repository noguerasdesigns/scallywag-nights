#!/usr/bin/env python3
"""Convert the real OSM port extract to the existing metre-based world CRS."""
import pathlib,json,xml.etree.ElementTree as ET
from pyproj import Transformer
ROOT=pathlib.Path(__file__).resolve().parents[2];OUT=ROOT/'geodata/portmiami';manifest=json.loads((ROOT/'geodata/manifest.json').read_text());transform=Transformer.from_crs('EPSG:4326',manifest['crs'],always_xy=True)
root=ET.parse(OUT/'source.osm').getroot();nodes={n.attrib['id']:(float(n.attrib['lon']),float(n.attrib['lat'])) for n in root.findall('node')}
def local(p):x,n=transform.transform(*p);return [round(x,3),round(-n,3)]
roads=[];buildings=[];coasts=[]
for way in root.findall('way'):
 tags={t.attrib['k']:t.attrib['v'] for t in way.findall('tag')};refs=[n.attrib['ref'] for n in way.findall('nd')]
 if any(r not in nodes for r in refs):continue
 gps=[nodes[r] for r in refs];feature={'id':'w'+way.attrib['id'],'tags':tags,'wgs84':gps,'points':[local(p) for p in gps]}
 if 'highway' in tags:roads.append(feature)
 if 'building' in tags:buildings.append(feature)
 if tags.get('natural')=='coastline':coasts.append(feature)
result={'crs':manifest['crs'],'units':'metre','scale':1,'source':'OpenStreetMap API','attribution':'© OpenStreetMap contributors','license':'ODbL 1.0','roads':roads,'buildingFootprints':buildings,'coastlines':coasts,'coverageNote':'PortMiami core extract; verify western bridge/causeway connections before activation.','runtimeActivated':False}
assert roads and buildings and coasts,'Required geographic layers missing';(OUT/'layout.json').write_text(json.dumps(result,separators=(',',':')))
print(json.dumps({'roads':len(roads),'buildings':len(buildings),'coastlines':len(coasts),'namedConnections':sorted(set(f['tags'].get('name','') for f in roads if any(k in f['tags'].get('name','').lower() for k in ['port','tunnel','macarthur'])))}))
