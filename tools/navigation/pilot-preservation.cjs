// Normalize only the exact current bundle or the functionally accepted 86ffea7 bundle.
// Unknown pilot edits still fail; preservation comparisons never strip an arbitrary namespace.
const fs=require('node:fs'),assert=require('node:assert/strict'),cp=require('node:child_process');
function withoutSinglePilot(s){const marker='// Begin Phase 4A single-NPC pilot.\n',start=s.indexOf(marker);if(start<0)return s;const current=fs.readFileSync('tools/geographic-npc-pilot.js','utf8'),prior=cp.execFileSync('git',['show','86ffea7:tools/geographic-npc-pilot.js'],{encoding:'utf8'}),source=[current,prior].find(v=>s.slice(start,start+v.length)===v);assert(source,'pilot must match tested current source or accepted 86ffea7 source');assert.equal(s[start+source.length],'\n','pilot bundle boundary');return s.slice(0,start)+s.slice(start+source.length+1);}
module.exports={withoutSinglePilot};
