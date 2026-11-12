// The city-life blocks are inlined from their sources, wired in, and switchable from the URL.
const fs=require('fs'),path=require('path'),assert=require('assert');
const root=path.join(__dirname,'..'),html=fs.readFileSync(path.join(root,'index.html'),'utf8');
for(const [tag,file] of [['GEOTRAFFIC','geo-traffic.js'],['GEOPEDS','geo-peds.js'],['PORTHQ','port-hq.js'],['UZER','uzer.js']]){const source=fs.readFileSync(path.join(__dirname,file),'utf8'),begin=html.indexOf('// '+tag+':BEGIN'),end=html.indexOf('// '+tag+':END');assert(begin>0&&end>begin,tag+' block present');assert.equal(html.slice(html.indexOf('\n',begin)+1,end),source,tag+' matches tools/'+file);new Function(source);}
for(const hook of ['GEOTRAFFIC.start(root,d);GEOPEDS.start(d);PORTHQ.start();','M2099.air(); GEOTRAFFIC.frame(now); SKYDECK_MUSIC.frame(); GEOPEDS.frame(now); PORTHQ.frame(); UZER.frame();','CC_GAME.teleportTo=TELEPORT.go;','mappedRoofAt(x,z,feet)'])assert(html.includes(hook),hook+' is wired in');
assert(html.includes("get('traffic') !== 'off'")&&html.includes("get('peds') !== 'off'"),'URL switches exist');
assert(html.includes('const NPCS_ENABLED=false, VEHICLES_ENABLED=false;'),'the old grid population stays off');
const erased=/const ERASED_CAST=new Set\((\[.*?\])\)/.exec(html);assert(erased,'erased cast listed');const ids=JSON.parse(erased[1]);assert.equal(ids.length,47);
const peds=fs.readFileSync(path.join(__dirname,'geo-peds.js'),'utf8');for(const id of ids)assert(!new RegExp("'"+id+"'").test(peds),id+' is erased and must not walk the streets');
assert(!/TELEPORT\.go|streamBrickell/.test(fs.readFileSync(path.join(__dirname,'uzer.js'),'utf8')),'Uzer never teleports');
console.log('geo city ok');
