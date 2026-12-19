import http from 'node:http';
import { createReadStream } from 'node:fs';
import { stat, realpath } from 'node:fs/promises';
import { fileURLToPath, pathToFileURL } from 'node:url';
import path from 'node:path';

const ROOT = fileURLToPath(new URL('../', import.meta.url));
const MIME = { '.html':'text/html; charset=utf-8', '.js':'text/javascript; charset=utf-8',
  '.mjs':'text/javascript; charset=utf-8', '.json':'application/json', '.css':'text/css',
  '.glb':'model/gltf-binary', '.gltf':'model/gltf+json', '.bin':'application/octet-stream',
  '.wasm':'application/wasm', '.png':'image/png', '.jpg':'image/jpeg', '.jpeg':'image/jpeg',
  '.webp':'image/webp', '.svg':'image/svg+xml', '.mp3':'audio/mpeg', '.ogg':'audio/ogg',
  '.mp4':'video/mp4', '.woff2':'font/woff2', '.txt':'text/plain; charset=utf-8' };

export function createGameServer(root = ROOT) {
  return http.createServer(async (req, res) => {
    if (!['GET','HEAD'].includes(req.method)) {
      res.writeHead(405, { Allow: 'GET, HEAD' }); res.end(); return;
    }
    try {
      const pathname = decodeURIComponent(new URL(req.url, 'http://localhost').pathname);
      const segments = pathname.replaceAll('\\','/').split('/');
      if (segments.some(p => p.startsWith('.') || p === 'node_modules' || p === 'unity-reference')) {
        res.writeHead(403); res.end('Forbidden'); return;
      }
      const base = await realpath(root);
      const requested = path.resolve(base, '.' + (pathname === '/' ? '/index.html' : pathname));
      const target = await realpath(requested);
      if (!target.startsWith(base + path.sep) || path.relative(base, target).split(path.sep).some(p => p.startsWith('.') || p === 'node_modules' || p === 'unity-reference')) { res.writeHead(403); res.end('Forbidden'); return; }
      const info = await stat(target);
      if (!info.isFile()) { res.writeHead(404); res.end('Not found'); return; }
      const headers = { 'Content-Type': MIME[path.extname(target).toLowerCase()] || 'application/octet-stream',
        'X-Content-Type-Options':'nosniff', 'Cache-Control':'no-cache', 'Accept-Ranges':'bytes' };
      let start = 0, end = info.size - 1, code = 200;
      if (req.headers.range) {
        const match = /^bytes=(\d*)-(\d*)$/.exec(req.headers.range);
        if (!match || (!match[1] && !match[2])) { res.writeHead(416, { 'Content-Range':'bytes */' + info.size }); res.end(); return; }
        start = match[1] ? Number(match[1]) : Math.max(0, info.size - Number(match[2]));
        end = match[1] && match[2] ? Math.min(Number(match[2]), end) : end;
        if (start > end || start >= info.size) { res.writeHead(416, { 'Content-Range':'bytes */' + info.size }); res.end(); return; }
        code = 206; headers['Content-Range'] = 'bytes ' + start + '-' + end + '/' + info.size;
      }
      headers['Content-Length'] = Math.max(0, end - start + 1);
      res.writeHead(code, headers);
      if (req.method === 'HEAD' || info.size === 0) { res.end(); return; }
      const stream = createReadStream(target, { start, end });
      stream.on('error', () => res.destroy()); res.on('close', () => stream.destroy()); stream.pipe(res);
    } catch (error) {
      res.writeHead(error instanceof URIError ? 400 : error.code === 'ENOENT' || error.code === 'ENOTDIR' ? 404 : 500);
      res.end('Unable to serve this path');
    }
  });
}
if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) {
  const port = Number(process.env.PORT || 3000), host = process.env.HOST || '127.0.0.1';
  if (!Number.isInteger(port) || port < 1 || port > 65535) throw new Error('PORT must be 1–65535');
  const server = createGameServer();
  server.on('error', error => { console.error(error.message); process.exitCode = 1; });
  server.listen(port, host, () => console.log('Scallywag Nights ready: http://' + (host === '0.0.0.0' ? 'localhost' : host) + ':' + port + '/?layout=geographic'));
  for (const signal of ['SIGINT','SIGTERM']) process.on(signal, () => server.close());
}
