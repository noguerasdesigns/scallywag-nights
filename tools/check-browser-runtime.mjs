import { readFileSync } from 'node:fs';
import vm from 'node:vm';
import assert from 'node:assert/strict';
const html = readFileSync(new URL('../index.html', import.meta.url),'utf8');
let count=0;
for (const match of html.matchAll(/<script\b([^>]*)>([\s\S]*?)<\/script>/gi)) {
  if (/\bsrc\s*=/.test(match[1]) || /\btype\s*=\s*["'](?:application\/|importmap)/.test(match[1])) continue;
  if (/\btype\s*=\s*["']module/.test(match[1])) continue;
  new vm.Script(match[2], { filename:'index.html inline script '+(++count) });
}
assert.ok(count > 0, 'game scripts must exist');
assert.ok(html.includes('window.streetDemo'), 'playtest interface must remain available');
assert.ok(html.includes('THREE.'), 'Three.js runtime must remain present');
console.log('PASS: '+count+' browser scripts parse; original Three.js game and playtest interface retained.');
