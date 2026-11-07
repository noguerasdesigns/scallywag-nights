"""Compare raw OSM references; export only missing Brickell Key features, never renderer code."""
import json,pathlib,sys,collections,hashlib,re,subprocess,math
from shapely.geometry import Polygon,LineString
R=pathlib.Path(__file__).resolve().parents[2];G=R/'geodata';S=pathlib.Path(sys.argv[1]);A=G/'migration';A.mkdir(exist_ok=True);O=G/'supplements';O.mkdir(exist_ok=True)
old=json.loads((S/'tools/miami-data/osm.json').read_text());new=json.loads((G/'cache/miami_osm_overpass.json').read_text());generated=json.loads((S/'js/miami-geodata.js').read_text().split('export const GEO = ',1)[1].strip().rstrip(';'));ids={(e['type'],e['id']) for e in new['elements']};coast=next(e for e in new['elements'] if e['type']=='way' and e['id']==23874279);island=Polygon([(p['lon'],p['lat']) for p in coast['geometry']]);shared={n:p for e in new['elements'] for n,p in zip(e.get('nodes',[]),e.get('geometry',[]))};selected=[];shared_count=0;overlap=[]
for e in old['elements']:
 pts=e.get('geometry',[])
 if (e['type'],e['id']) in ids or len(pts)<2:continue
 if any(-80.205<=p['lon']<=-80.177 and 25.748<=p['lat']<=25.774 for p in pts) and any(-80.245<=p['lon']<=-80.185 and 25.735<=p['lat']<=25.790 for p in pts):overlap.append({'type':e['type'],'id':e['id'],'name':e.get('tags',{}).get('name'),'decision':'Older feature missing inside newer coverage: held for review, not imported.'});continue
 if not LineString([(p['lon'],p['lat']) for p in pts]).intersects(island.buffer(.00003)):continue
 e=json.loads(json.dumps(e))
 for i,n in enumerate(e.get('nodes',[])):
  if n in shared and e['geometry'][i]!=shared[n]:e['geometry'][i]=shared[n];shared_count+=1
 selected.append(e)
provenance={'repository':'https://github.com/noguerasdesigns/slop-newyork','commit':subprocess.check_output(['git','rev-parse','HEAD'],cwd=S,text=True).strip(),'osm_base':old['osm3s']['timestamp_osm_base'],'scope':'Missing Brickell Key features outside original destination coverage only','coordinateSource':'Raw WGS84 geometry; generated source world coordinates are not copied','license':'ODbL-1.0','attribution':'© OpenStreetMap contributors','sharedNodesUpdatedFromNewerSnapshot':shared_count}
(O/'brickell-key-osm.json').write_text(json.dumps({'provenance':provenance,'elements':selected},separators=(',',':')))
def counts(d):return dict(collections.Counter('building' if e.get('tags',{}).get('building') else e.get('tags',{}).get('highway') or e.get('tags',{}).get('natural') or e['type'] for e in d['elements']))
audit={'source':{**provenance,'rawElements':len(old['elements']),'rawLayers':counts(old),'generatedCounts':{k:len(generated[k]) for k in ['roads','buildings','parks','beaches','coast','waters']},'frame':generated['frame']},'destination':{'osm_base':new['osm3s']['timestamp_osm_base'],'rawElements':len(new['elements']),'rawLayers':counts(new),'crs':json.loads((G/'manifest.json').read_text())['crs'],'chunkSizeM':250},'transfer':{'count':len(selected),'layers':counts({'elements':selected}),'coastline':'Use existing newer destination coastline way w23874279; it already covers Brickell Key.','overlapReview':overlap},'rejectedSourceCode':['Pastel materials and procedural architecture','Approximate coastline closures at arbitrary world boundaries','Fixed 5m bridge height','Rounded source-world-coordinate road graph without destination OSM-node/layer semantics'],'smallestSafePath':['Keep destination CRS, importer, network, chunks and playable geographic adapter','Import only the supplementary raw WGS84 ways through that importer','Restore the existing Brickell Key shoreline polygon in the playable land builder','Keep ordinary cyberpunk geometry/materials unchanged and place unit-scale copies only where compatible lots fit','Retain unique original landmarks and a development flag for grid comparison']}
(A/'miami-source-audit.json').write_text(json.dumps(audit,indent=1))
# Immutable asset inventory: original source lots and asset material definitions, plus current geographic placement.
assets=[]
import base64,struct
for file in sorted((R/'models/cyber').glob('*')):
 if not file.is_file():continue
 b=file.read_bytes();entry={'file':str(file.relative_to(R)),'sha256':hashlib.sha256(b).hexdigest(),'bytes':len(b)}
 if file.name.endswith('.glb.txt'):
  raw=base64.b64decode(b);j=json.loads(raw[20:20+struct.unpack_from('<I',raw,12)[0]]);entry['materials']=[{'name':m.get('name'),'pbr':m.get('pbrMetallicRoughness'),'emissiveFactor':m.get('emissiveFactor'),'alphaMode':m.get('alphaMode','OPAQUE')} for m in j.get('materials',[])];entry['meshes']=[m.get('name') for m in j.get('meshes',[])]
 assets.append(entry)
(A/'cyberpunk-city-inventory.json').write_text(json.dumps({'checkpoint':'ae41d04','originalGrid':json.loads((G/'brickell/source-inventory.json').read_text()),'geographicPlacementsBeforeMigration':json.loads((G/'brickell/layout.json').read_text())['placements'],'assets':assets,'preservation':'Source geometry, dimensions, materials, shaders and lighting are protected; placement transforms only.'},indent=1))
print(json.dumps({'sourceDate':provenance['osm_base'],'destinationDate':audit['destination']['osm_base'],'transferred':len(selected),'heldOverlap':len(overlap),'sourceTypes':audit['transfer']['layers'],'assetsInventoried':len(assets)}))
