// Read-only contracts for the existing entry modes and live-world map coordinates.
const fs=require('fs'),vm=require('vm'),assert=require('node:assert/strict');
const source=fs.readFileSync('tools/brickell-world.js','utf8');
const fn=source.slice(source.indexOf('function geographicLayoutRequested('),source.indexOf('function geographicWorldActive('));
for(const [search,expected]of [['',false],['?layout=geographic',true],['?layout=legacy',false],['?area=brickell',true],['?area=port',false],['?layout=legacy&area=brickell',false],['?layout=geographic&area=port',true]]){const c=vm.createContext({URLSearchParams,location:{search}});vm.runInContext(fn,c);assert.equal(c.geographicLayoutRequested(),expected,search||'/');}
const map=fs.readFileSync('tools/city-map.js','utf8'),runtime=JSON.parse(fs.readFileSync('geodata/brickell/runtime.json','utf8'));
assert(map.includes("x:P.x,z:P.z,type:'player'"),'map marker uses current world coordinates directly');
assert(map.includes('(x-view.x)*scale')&&map.includes('(z-view.z)*scale'),'both axes share world/view transform');
assert(source.includes("geodata/brickell/chunks/")&&source.includes('CC_GAME.geographicMapTiles='),'map uses playable floor chunks');
assert.equal(runtime.units,'metre');assert.equal(runtime.scale,1);
const manifest=JSON.parse(fs.readFileSync('geodata/manifest.json'));assert.equal(runtime.crs,manifest.crs);
console.log('PASS: seven actual entry-mode combinations, explicit legacy override, direct player/world map axes, shared geographic chunks and metre projection. This is a source contract, not a browser boot test.');
