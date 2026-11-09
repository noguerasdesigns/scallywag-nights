// Normalize only the separately audited, byte-identical pilot bundle before historical scope checks.
const fs=require('node:fs'),assert=require('node:assert/strict');
function withoutSinglePilot(s){const marker='// Begin Phase 4A single-NPC pilot.\n',start=s.indexOf(marker);if(start<0)return s;const source=fs.readFileSync('tools/geographic-npc-pilot.js','utf8');assert.equal(s.slice(start,start+source.length),source,'pilot bundle must exactly match its tested source');assert.equal(s[start+source.length],'\n','pilot bundle boundary');return s.slice(0,start)+s.slice(start+source.length+1);}
module.exports={withoutSinglePilot};
