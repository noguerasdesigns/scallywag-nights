import { test } from 'node:test';
import assert from 'node:assert/strict';
import { once } from 'node:events';
import { mkdtemp, writeFile, rm, symlink } from 'node:fs/promises';
import os from 'node:os';
import path from 'node:path';
import { createGameServer } from './play-server.mjs';

test('serves game, binary ranges, HEAD and blocks private paths', async () => {
  const root = await mkdtemp(path.join(os.tmpdir(), 'scallywag-server-'));
  const server = createGameServer(root);
  try {
    await writeFile(path.join(root,'index.html'), '<html>Scallywag Nights</html>');
    await writeFile(path.join(root,'model.glb'), Buffer.from([0,1,2,3,4,5]));
    await writeFile(path.join(root,'.secret'), 'private');
    server.listen(0, '127.0.0.1'); await once(server, 'listening');
    const url = 'http://127.0.0.1:' + server.address().port;
    let r = await fetch(url); assert.equal(r.status,200); assert.match(await r.text(),/Scallywag/);
    r = await fetch(url+'/model.glb', { headers:{Range:'bytes=2-4'} });
    assert.equal(r.status,206); assert.equal(r.headers.get('content-range'),'bytes 2-4/6');
    assert.deepEqual([...new Uint8Array(await r.arrayBuffer())],[2,3,4]);
    r = await fetch(url+'/model.glb', { headers:{Range:'bytes=-2'} });
    assert.deepEqual([...new Uint8Array(await r.arrayBuffer())],[4,5]);
    r = await fetch(url+'/model.glb', { method:'HEAD' });
    assert.equal(r.headers.get('content-type'),'model/gltf-binary'); assert.equal((await r.text()).length,0);
    assert.equal((await fetch(url+'/model.glb',{headers:{Range:'bytes=99-'}})).status,416);
    assert.equal((await fetch(url+'/.secret')).status,403);
    assert.equal((await fetch(url+'/%2e%67it/config')).status,403);
    assert.equal((await fetch(url+'/missing')).status,404);
    assert.equal((await fetch(url,{method:'POST'})).status,405);
    await symlink(os.tmpdir(), path.join(root,'outside'));
    assert.equal((await fetch(url+'/outside/no-such-file')).status,404);
    await symlink(path.join(root,'.secret'), path.join(root,'alias'));
    // Hidden files must also be blocked after resolving symlinks.
    r = await fetch(url+'/alias'); assert.equal(r.status,403);
  } finally {
    server.closeAllConnections(); await new Promise(resolve => server.close(resolve));
    await rm(root,{recursive:true,force:true});
  }
});
